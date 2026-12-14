
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;



public enum IntegratorKind : byte
{
    ImplicitMidpoint = 0,
    GaussLegendre4 = 1,
    Euler = 2,
}



public struct MassivePerturber
{
    public int BodyIndex;
    public double3 Pos;
    public double Mass;
    public double MaxDistSq;
}



public struct BodyStepParams
{
    public byte HasNonconservativeForce;
}



[BurstCompile]
public struct KerrKickDriftKickJob : IJob
{
    public int Count;
    public double CentralMass;
    public double CentralSpin;
    public double Dt;
    public IntegratorKind Integrator;
    public int MaxIterations;
    public double Tolerance;

    [ReadOnly] public NativeArray<PhaseState> Input;
    [ReadOnly] public NativeArray<BodyStepParams> BodyParams;
    [ReadOnly] public NativeArray<double4> ExternalForces;
    [ReadOnly] public NativeArray<MassivePerturber> Perturbers;
    [WriteOnly] public NativeArray<PhaseState> Output;



    public void Execute()
    {
        for (int i = 0; i < Count; i++)
        {
            BodyStepParams bp = BodyParams.IsCreated ? BodyParams[i] : default;
            double4 extForce = ExternalForces.IsCreated ? ExternalForces[i] : double4.zero;
            Output[i] = StepBody(i, Input[i], bp, extForce);
        }
    }



    private PhaseState StepBody(int bodyIndex, PhaseState s, BodyStepParams bp, double4 extForce)
    {
        double halfDt = 0.5 * Dt;

        // Half-step Kick (central dp + perturbations + nonconservative force)
        s = KickStep(bodyIndex, s, bp, extForce, halfDt);

        // Full-step Drift (central dq)
        s = DriftStep(s, Dt);

        // Half-step Kick
        s = KickStep(bodyIndex, s, bp, extForce, halfDt);

        return s;
    }



    private PhaseState KickStep(int bodyIndex, PhaseState s, BodyStepParams bp, double4 extForce, double dt)
    {
        double4 activeForce = bp.HasNonconservativeForce != 0 ? extForce : double4.zero;

        switch (Integrator)
        {
            default:
            case IntegratorKind.ImplicitMidpoint:
                {
                    double4 p0 = s.p;
                    double4 dp0 = EvalKickDp(bodyIndex, s.q, p0, s.mass, activeForce);
                    double4 pNext = p0 + dp0 * dt;

                    for (int iter = 0; iter < MaxIterations; iter++)
                    {
                        double4 pMid = 0.5 * (p0 + pNext);
                        double4 dpMid = EvalKickDp(bodyIndex, s.q, pMid, s.mass, activeForce);
                        double4 pUpdated = p0 + dpMid * dt;

                        double err = math.length(pUpdated - pNext);
                        pNext = pUpdated;
                        if (err < Tolerance)
                            break;
                    }

                    s.p = pNext;
                    return s;
                }

            case IntegratorKind.GaussLegendre4:
                {
                    const double sqrt3 = 1.7320508075688772;
                    const double c1 = 0.5 - sqrt3 / 6.0;
                    const double c2 = 0.5 + sqrt3 / 6.0;
                    const double a11 = 0.25;
                    const double a12 = 0.25 - sqrt3 / 6.0;
                    const double a21 = 0.25 + sqrt3 / 6.0;
                    const double a22 = 0.25;

                    double4 p0 = s.p;
                    double4 f0 = EvalKickDp(bodyIndex, s.q, p0, s.mass, activeForce);
                    double4 k1 = EvalKickDp(bodyIndex, s.q, p0 + f0 * (dt * c1), s.mass, activeForce);
                    double4 k2 = EvalKickDp(bodyIndex, s.q, p0 + f0 * (dt * c2), s.mass, activeForce);

                    for (int iter = 0; iter < MaxIterations; iter++)
                    {
                        double4 s1 = p0 + (k1 * a11 + k2 * a12) * dt;
                        double4 s2 = p0 + (k1 * a21 + k2 * a22) * dt;

                        double4 k1Next = EvalKickDp(bodyIndex, s.q, s1, s.mass, activeForce);
                        double4 k2Next = EvalKickDp(bodyIndex, s.q, s2, s.mass, activeForce);

                        double err = math.max(math.length(k1Next - k1), math.length(k2Next - k2));
                        k1 = k1Next;
                        k2 = k2Next;
                        if (err < Tolerance)
                            break;
                    }

                    s.p = p0 + 0.5 * dt * (k1 + k2);
                    return s;
                }

            case IntegratorKind.Euler:
                {
                    double4 p0 = s.p;
                    double4 dp0 = EvalKickDp(bodyIndex, s.q, p0, s.mass, activeForce);
                    double4 pNext = p0 + dp0 * dt;

                    s.p = pNext;
                    return s;
                }
        }
    }



    private PhaseState DriftStep(PhaseState s, double dt)
    {
        switch (Integrator)
        {
            default:
            case IntegratorKind.ImplicitMidpoint:
                {
                    double4 q0 = s.q;
                    double4 dq0 = EvalDriftDq(q0, s.p, s.mass);
                    double4 qNext = q0 + dq0 * dt;

                    for (int iter = 0; iter < MaxIterations; iter++)
                    {
                        double4 qMid = 0.5 * (q0 + qNext);
                        double4 dqMid = EvalDriftDq(qMid, s.p, s.mass);
                        double4 qUpdated = q0 + dqMid * dt;

                        double err = math.length(qUpdated - qNext);
                        qNext = qUpdated;
                        if (err < Tolerance)
                            break;
                    }

                    s.q = qNext;
                    return s;
                }

            case IntegratorKind.GaussLegendre4:
                {
                    const double sqrt3 = 1.7320508075688772;
                    const double c1 = 0.5 - sqrt3 / 6.0;
                    const double c2 = 0.5 + sqrt3 / 6.0;
                    const double a11 = 0.25;
                    const double a12 = 0.25 - sqrt3 / 6.0;
                    const double a21 = 0.25 + sqrt3 / 6.0;
                    const double a22 = 0.25;

                    double4 q0 = s.q;
                    double4 f0 = EvalDriftDq(q0, s.p, s.mass);
                    double4 k1 = EvalDriftDq(q0 + f0 * (dt * c1), s.p, s.mass);
                    double4 k2 = EvalDriftDq(q0 + f0 * (dt * c2), s.p, s.mass);

                    for (int iter = 0; iter < MaxIterations; iter++)
                    {
                        double4 s1 = q0 + (k1 * a11 + k2 * a12) * dt;
                        double4 s2 = q0 + (k1 * a21 + k2 * a22) * dt;

                        double4 k1Next = EvalDriftDq(s1, s.p, s.mass);
                        double4 k2Next = EvalDriftDq(s2, s.p, s.mass);

                        double err = math.max(math.length(k1Next - k1), math.length(k2Next - k2));
                        k1 = k1Next;
                        k2 = k2Next;
                        if (err < Tolerance)
                            break;
                    }

                    s.q = q0 + 0.5 * dt * (k1 + k2);
                    return s;
                }

            case IntegratorKind.Euler:
                {
                    double4 q0 = s.q;
                    double4 dq0 = EvalDriftDq(q0, s.p, s.mass);
                    double4 qNext = q0 + dq0 * dt;

                    s.q = qNext;
                    return s;
                }
        }
    }



    private double4 EvalKickDp(int bodyIndex, double4 q, double4 p, double mass, double4 extForce)
    {
        // Central Kerr momentum derivative (same physics as CoordinateTimeRhs.dp)
        double4 dp = EvalKerrRhs(q, p, mass).dp;

        // Pairwise massive-body perturbations with cheap r^2 cutoff
        if (Perturbers.IsCreated && Perturbers.Length > 0)
        {
            double3 pos = q.yzw;
            double3 pertAcc = double3.zero;

            for (int j = 0; j < Perturbers.Length; j++)
            {
                MassivePerturber pert = Perturbers[j];
                if (pert.BodyIndex == bodyIndex || pert.Mass <= 0.0)
                    continue;

                double3 delta = pert.Pos - pos;
                double distSq = math.lengthsq(delta);
                if (pert.MaxDistSq > 0.0 && distSq > pert.MaxDistSq)
                    continue;

                double invDist = math.rsqrt(math.max(distSq, 1e-18));
                double invDist3 = invDist * invDist * invDist;
                pertAcc += (pert.Mass * invDist3) * delta;
            }

            // Scale by mass (or 1.0 if using specific/test-particle momentum convention)
            double weight = mass > 1e-12 ? mass : 1.0;
            dp.yzw += pertAcc * weight;
        }

        // Nonconservative forces (player thrust, AI ship controls, etc.)
        dp += extForce;
        return dp;
    }



    private double4 EvalDriftDq(double4 q, double4 p, double mass)
    {
        return EvalKerrRhs(q, p, mass).dq;
    }



    private PhaseDerivatives EvalKerrRhs(double4 x, double4 p, double m)
    {
        var a = CentralSpin;
        var a2 = a * a;
        var px = x.y;
        var py = x.z;
        var pz = x.w;
        var z2 = pz * pz;

        var rho2 = px * px + py * py + z2;
        var r2MinusA2 = rho2 - a2;
        var disc = math.sqrt(math.max(0.0, r2MinusA2 * r2MinusA2 + 4.0 * a2 * z2));
        var r = math.max(math.sqrt(0.5 * (r2MinusA2 + disc)), 1e-9);

        var r2 = r * r;
        var r3 = r2 * r;
        var r4 = r2 * r2;
        var r2a2 = r2 + a2;

        var denom = r4 + a2 * z2;
        var invDenom = 1.0 / denom;
        var invDenom2 = invDenom * invDenom;

        var f = 2.0 * CentralMass * r3 * invDenom;
        var invR2a2 = 1.0 / r2a2;
        var invR2a2_2 = invR2a2 * invR2a2;

        var kx = (r * px + a * py) * invR2a2;
        var ky = (r * py - a * px) * invR2a2;
        var kz = pz / r;

        // g^{uv} p_v = eta^{uv} p_v - f * k^u * (k^v p_v)
        // Note k^t = -1, eta^{tt} = -1, eta^{ii} = +1
        var kDotP = -p.x + kx * p.y + ky * p.z + kz * p.w;
        var etaP = new double4(-p.x, p.y, p.z, p.w);
        var k4 = new double4(-1.0, kx, ky, kz);
        var dqLambda = etaP - (f * kDotP) * k4;

        var p3Sq = p.y * p.y + p.z * p.z + p.w * p.w;
        var pkSpatial = kx * p.y + ky * p.z + kz * p.w;
        var p0 = math.sqrt(math.max(1e-18, p3Sq + m * m + f * (p3Sq - pkSpatial * pkSpatial + m * m)));
        var pt = (f * pkSpatial - p0) / (1.0 + f);

        // Momentum derivative using already-computed r, r2, r3, r4, denom, invDenom2, r2a2, invR2a2, invR2a2_2
        var dr_dx = px * r3 * invDenom;
        var dr_dy = py * r3 * invDenom;
        var dr_dz = pz * r * r2a2 * invDenom;

        var df_coeff = 2.0 * CentralMass * r2 * (3.0 * a2 * z2 - r4) * invDenom2;
        var df_z_extra = 4.0 * CentralMass * a2 * r3 * pz * invDenom2;
        var df_dx = df_coeff * dr_dx;
        var df_dy = df_coeff * dr_dy;
        var df_dz = df_coeff * dr_dz - df_z_extra;

        var dkx_c = (px * r2a2 - 2.0 * r * (r * px + a * py)) * invR2a2_2;
        var dkx_dx = r * invR2a2 + dkx_c * dr_dx;
        var dkx_dy = a * invR2a2 + dkx_c * dr_dy;
        var dkx_dz = dkx_c * dr_dz;

        var dky_c = (py * r2a2 - 2.0 * r * (r * py - a * px)) * invR2a2_2;
        var dky_dx = -a * invR2a2 + dky_c * dr_dx;
        var dky_dy = r * invR2a2 + dky_c * dr_dy;
        var dky_dz = dky_c * dr_dz;

        var invR = 1.0 / r;
        var invR2 = invR * invR;
        var dkz_c = -pz * invR2;
        var dkz_dx = dkz_c * dr_dx;
        var dkz_dy = dkz_c * dr_dy;
        var dkz_dz = invR + dkz_c * dr_dz;

        var s = -pt + kx * p.y + ky * p.z + kz * p.w;
        var halfS2 = 0.5 * s * s;
        var fs = f * s;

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
