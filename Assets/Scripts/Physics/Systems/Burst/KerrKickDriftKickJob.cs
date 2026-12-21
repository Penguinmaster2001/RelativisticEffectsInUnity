
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Runs a split step.
    /// 
    /// 1. Kick half step (Update momentum with perturbations and external forces)
    /// 2. drift full step (Update position)
    /// 3. Kick half step
    /// 
    /// The perturbations are a Newtonian gravitation between objects added to momenta.
    /// </summary>
    [BurstCompile]
    public struct KerrKickDriftKickJob : IJob
    {
        public int Count;
        public double CentralMass, CentralSpin, Dt, Tolerance;
        public double CutoffSq, SofteningSq, MassCutoff;
        public IntegratorKind Integrator;
        public int MaxIterations;

        public NativeArray<PhaseState> States;

        /// <summary>
        /// Four force per body.
        /// </summary>
        public NativeArray<double4> ExternalForces;



        public void Execute()
        {
            for (int i = 0; i < Count; i++) Kick(i, 0.5 * Dt);
            for (int i = 0; i < Count; i++) Drift(i);
            for (int i = 0; i < Count; i++) Kick(i, 0.5 * Dt);
            for (int i = 0; i < Count; i++) Finish(i);
        }



        private void Kick(int i, double h)
        {
            var s = States[i];
            if (s.removed != 0) return;

            var acc = double3.zero;
            for (int j = 0; j < Count; j++)
            {
                var o = States[j];
                if (j == i || o.removed != 0 || o.mass <= MassCutoff) continue;
                var d = o.q.yzw - s.q.yzw;
                var r2 = math.lengthsq(d);
                if (CutoffSq > 0.0 && r2 > CutoffSq) continue;
                var inv = math.rsqrt(r2 + SofteningSq);      // Plummer softening
                acc += o.mass * inv * inv * inv * d;
            }

            var weight = s.mass > 1e-12 ? s.mass : 1.0;
            s.p.yzw += h * weight * acc;
            s.p += h * ExternalForces[i];
            States[i] = s;
        }



        private void Drift(int i)
        {
            var s = States[i];
            if (s.removed != 0) return;

            double4 q0 = s.q, p0 = s.p, q1, p1;
            var m = s.mass;
            var h = Dt;
            var pScale = math.max(math.cmax(math.abs(p0)), 1e-30);   // relative tolerance on p
            double dtau;
            var f0 = EvalKerrRhs(q0, p0, m);

            if (Integrator == IntegratorKind.GaussLegendre4)
            {
                const double r36 = 0.28867513459481287;   // sqrt(3)/6
                double c1 = 0.5 - r36, c2 = 0.5 + r36;
                var k1 = EvalKerrRhs(q0 + f0.dq * (h * c1), p0 + f0.dp * (h * c1), m);
                var k2 = EvalKerrRhs(q0 + f0.dq * (h * c2), p0 + f0.dp * (h * c2), m);
                for (int it = 0; it < MaxIterations; it++)
                {
                    var n1 = EvalKerrRhs(q0 + h * (0.25 * k1.dq + (0.25 - r36) * k2.dq),
                                         p0 + h * (0.25 * k1.dp + (0.25 - r36) * k2.dp), m);
                    var n2 = EvalKerrRhs(q0 + h * ((0.25 + r36) * k1.dq + 0.25 * k2.dq),
                                         p0 + h * ((0.25 + r36) * k1.dp + 0.25 * k2.dp), m);
                    var err = h * math.max(
                        math.max(math.cmax(math.abs(n1.dq - k1.dq)), math.cmax(math.abs(n2.dq - k2.dq))),
                        math.max(math.cmax(math.abs(n1.dp - k1.dp)), math.cmax(math.abs(n2.dp - k2.dp))) / pScale);
                    k1 = n1; k2 = n2;
                    if (err < Tolerance) break;
                }
                q1 = q0 + 0.5 * h * (k1.dq + k2.dq);
                p1 = p0 + 0.5 * h * (k1.dp + k2.dp);
                dtau = 0.5 * (k1.dtau + k2.dtau);
            }
            else
            {
                q1 = q0 + f0.dq * h;
                p1 = p0 + f0.dp * h;
                dtau = f0.dtau;
                if (Integrator == IntegratorKind.ImplicitMidpoint)
                {
                    for (int it = 0; it < MaxIterations; it++)
                    {
                        var d = EvalKerrRhs(0.5 * (q0 + q1), 0.5 * (p0 + p1), m);
                        double4 qn = q0 + d.dq * h, pn = p0 + d.dp * h;
                        var err = math.max(math.cmax(math.abs(qn - q1)),
                                           math.cmax(math.abs(pn - p1)) / pScale);
                        q1 = qn; p1 = pn; dtau = d.dtau;
                        if (err < Tolerance) break;
                    }
                }
            }

            s.q = q1;
            s.p = p1;
            s.t += h;
            s.tau += dtau * h;
            States[i] = s;
        }



        private void Finish(int i)
        {
            var s = States[i];
            if (s.removed != 0) return;

            var a = CentralSpin;
            var w = math.lengthsq(s.q.yzw) - a * a;
            var r = math.sqrt(0.5 * (w + math.sqrt(w * w + 4.0 * a * a * s.q.w * s.q.w)));
            var rPlus = CentralMass + math.sqrt(math.max(0.0, CentralMass * CentralMass - a * a));

            if (CentralMass > 0.0 && !(r > rPlus))
            {
                s.removed = 1;
            }
            else
            {
                var d = EvalKerrRhs(s.q, s.p, s.mass, out double pt);
                s.p.x = pt;          // mass-shell p_t after the last kick
                s.dtaudt = d.dtau;
            }
            States[i] = s;
        }



        private PhaseDerivatives EvalKerrRhs(double4 x, double4 p, double m) => EvalKerrRhs(x, p, m, out _);
        private PhaseDerivatives EvalKerrRhs(double4 x, double4 p, double m, out double pt)
        {
            var a = CentralSpin;
            var a2 = a * a;
            var px = x.y; var py = x.z; var pz = x.w;
            var z2 = pz * pz;
            var r2MinusA2 = px * px + py * py + z2 - a2;
            var disc = math.sqrt(math.max(0.0, r2MinusA2 * r2MinusA2 + 4.0 * a2 * z2));
            var r = math.max(math.sqrt(0.5 * (r2MinusA2 + disc)), 1e-9);
            var r2 = r * r; var r3 = r2 * r; var r4 = r2 * r2;
            var r2a2 = r2 + a2;
            var invDenom = 1.0 / (r4 + a2 * z2);
            var invDenom2 = invDenom * invDenom;
            var f = 2.0 * CentralMass * r3 * invDenom;
            var invR2a2 = 1.0 / r2a2;
            var invR2a2_2 = invR2a2 * invR2a2;
            var kx = (r * px + a * py) * invR2a2;
            var ky = (r * py - a * px) * invR2a2;
            var kz = pz / r;

            var p3Sq = p.y * p.y + p.z * p.z + p.w * p.w;
            var pkSpatial = kx * p.y + ky * p.z + kz * p.w;
            var p0 = math.sqrt(math.max(1e-18, p3Sq + m * m + f * (p3Sq - pkSpatial * pkSpatial + m * m)));
            pt = (f * pkSpatial - p0) / (1.0 + f);

            var kDotP = -pt + pkSpatial;
            var dqLambda = new double4(-pt, p.y, p.z, p.w) - f * kDotP * new double4(-1.0, kx, ky, kz);

            var dr_dx = px * r3 * invDenom;
            var dr_dy = py * r3 * invDenom;
            var dr_dz = pz * r * r2a2 * invDenom;
            var df_coeff = 2.0 * CentralMass * r2 * (3.0 * a2 * z2 - r4) * invDenom2;
            var df_dx = df_coeff * dr_dx;
            var df_dy = df_coeff * dr_dy;
            var df_dz = df_coeff * dr_dz - 4.0 * CentralMass * a2 * r3 * pz * invDenom2;
            var dkx_c = (px * r2a2 - 2.0 * r * (r * px + a * py)) * invR2a2_2;
            var dkx_dx = r * invR2a2 + dkx_c * dr_dx;
            var dkx_dy = a * invR2a2 + dkx_c * dr_dy;
            var dkx_dz = dkx_c * dr_dz;
            var dky_c = (py * r2a2 - 2.0 * r * (r * py - a * px)) * invR2a2_2;
            var dky_dx = -a * invR2a2 + dky_c * dr_dx;
            var dky_dy = r * invR2a2 + dky_c * dr_dy;
            var dky_dz = dky_c * dr_dz;
            var invR = 1.0 / r;
            var dkz_c = -pz * invR * invR;
            var dkz_dx = dkz_c * dr_dx;
            var dkz_dy = dkz_c * dr_dy;
            var dkz_dz = invR + dkz_c * dr_dz;

            var halfS2 = 0.5 * kDotP * kDotP;
            var fs = f * kDotP;
            var dp_x = halfS2 * df_dx + fs * (p.y * dkx_dx + p.z * dky_dx + p.w * dkz_dx);
            var dp_y = halfS2 * df_dy + fs * (p.y * dkx_dy + p.z * dky_dy + p.w * dkz_dy);
            var dp_z = halfS2 * df_dz + fs * (p.y * dkx_dz + p.z * dky_dz + p.w * dkz_dz);

            var invP0 = 1.0 / p0;
            return new PhaseDerivatives
            {
                dq = new double4(1.0, dqLambda.y * invP0, dqLambda.z * invP0, dqLambda.w * invP0),
                dp = new double4(0.0, dp_x * invP0, dp_y * invP0, dp_z * invP0),
                dt = 1.0,
                dtau = m * invP0
            };
        }
    }
}
