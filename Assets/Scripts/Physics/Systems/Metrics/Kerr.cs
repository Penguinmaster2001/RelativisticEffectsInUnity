
using Unity.Mathematics;

namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Kerr metric in Kerr-Schild coordinates using double precision and Unity.Mathematics for SIMD.
    /// Signature (-, +, +, +), g^uv = eta^uv - f * k^u * k^v.
    /// </summary>
    public struct Kerr : IMetric
    {
        public double Mass;
        public double Spin;



        public Kerr(double mass = 1.0, double spin = 0.9)
        {
            Mass = mass;
            Spin = spin;
        }



        private readonly double EllipsoidalRadius(double4 x)
        {
            var a2 = Spin * Spin;
            var rho2 = x.y * x.y + x.z * x.z + x.w * x.w;
            var r2MinusA2 = rho2 - a2;
            var disc = math.sqrt(math.max(0.0, r2MinusA2 * r2MinusA2 + 4.0 * a2 * x.w * x.w));
            return math.max(math.sqrt(0.5 * (r2MinusA2 + disc)), 1e-9);
        }



        private readonly (double4x4 eta, double4 k, double f, double r) EvaluateKernel(double4 x)
        {
            var a = Spin;
            var a2 = a * a;
            var px = x.y;
            var py = x.z;
            var pz = x.w;

            var r = EllipsoidalRadius(x);
            var r2 = r * r;
            var r3 = r2 * r;
            var r4 = r2 * r2;
            var denom = r4 + a2 * pz * pz;
            var f = 2.0 * Mass * r3 / denom;

            var r2PlusA2 = r2 + a2;
            var k = new double4(
                -1.0,
                (r * px + a * py) / r2PlusA2,
                (r * py - a * px) / r2PlusA2,
                pz / r
            );

            var eta = double4x4.zero;
            eta.c0.x = -1.0;
            eta.c1.y = 1.0;
            eta.c2.z = 1.0;
            eta.c3.w = 1.0;

            return (eta, k, f, r);
        }



        private static double4x4 OuterProduct(double4 v)
            => new(v * v.x, v * v.y, v * v.z, v * v.w);



        public readonly double4x4 Metric(double4 x)
        {
            var a = Spin;
            var z = x.w;
            var w = math.lengthsq(x.yzw) - a * a;
            var r = math.sqrt(0.5 * (w + math.sqrt(w * w + 4.0 * a * a * z * z)));
            var f = 2.0 * Mass * r * r * r / (r * r * r * r + a * a * z * z);
            var l = new double4(1.0,
                                (r * x.y + a * x.z) / (r * r + a * a),
                                (r * x.z - a * x.y) / (r * r + a * a),
                                z / r);
            var eta = new double4x4(-1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
            return eta + new double4x4(f * l.x * l, f * l.y * l, f * l.z * l, f * l.w * l);
        }



        public readonly double4x4 InverseMetric(double4 x)
        {
            var (eta, k, f, _) = EvaluateKernel(x);
            return eta - f * OuterProduct(k);
        }



        public readonly (double4x4 gCov, double4x4 gInv) FullMetric(double4 x)
        {
            var (eta, k, f, _) = EvaluateKernel(x);
            var fkOuter = f * OuterProduct(k);
            return (eta + fkOuter, eta - fkOuter);
        }



        public readonly PhaseDerivatives CoordinateTimeRhs(in PhaseState state)
        {
            var x = state.q;
            var p = state.p;
            var m = state.mass;

            var a = Spin;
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

            var f = 2.0 * Mass * r3 * invDenom;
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

            var df_coeff = 2.0 * Mass * r2 * (3.0 * a2 * z2 - r4) * invDenom2;
            var df_z_extra = 4.0 * Mass * a2 * r3 * pz * invDenom2;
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



        public readonly double4 MomentumDerivative(double4 x, double4 p)
        {
            var (_, k, f, r) = EvaluateKernel(x);
            return MomentumDerivativeWithRadius(x, p, r, f, k);
        }



        private readonly double4 MomentumDerivativeWithRadius(double4 x, double4 p, double r, double f, double4 k)
        {
            var a = Spin;
            var a2 = a * a;
            var r2 = r * r;
            var r3 = r2 * r;
            var r4 = r2 * r2;
            var z = x.w;
            var z2 = z * z;

            var denom = r4 + a2 * z2;
            var invDenom = 1.0 / denom;
            var invDenom2 = invDenom * invDenom;

            var r2a2 = r2 + a2;
            var invR2a2 = 1.0 / r2a2;
            var invR2a2_2 = invR2a2 * invR2a2;

            var kx = k.y;
            var ky = k.z;
            var kz = k.w;

            // Derivatives of r wrt (x, y, z)
            var dr_dx = x.y * r3 * invDenom;
            var dr_dy = x.z * r3 * invDenom;
            var dr_dz = z * r * r2a2 * invDenom;

            // Derivatives of f wrt (x, y, z)
            var df_coeff = 2.0 * Mass * r2 * (3.0 * a2 * z2 - r4) * invDenom2;
            var df_z_extra = 4.0 * Mass * a2 * r3 * z * invDenom2;
            var df_dx = df_coeff * dr_dx;
            var df_dy = df_coeff * dr_dy;
            var df_dz = df_coeff * dr_dz - df_z_extra;

            // Derivatives of k^x, k^y, k^z wrt (x, y, z)
            var dkx_c = (x.y * r2a2 - 2.0 * r * (r * x.y + a * x.z)) * invR2a2_2;
            var dkx_dx = r * invR2a2 + dkx_c * dr_dx;
            var dkx_dy = a * invR2a2 + dkx_c * dr_dy;
            var dkx_dz = dkx_c * dr_dz;

            var dky_c = (x.z * r2a2 - 2.0 * r * (r * x.z - a * x.y)) * invR2a2_2;
            var dky_dx = -a * invR2a2 + dky_c * dr_dx;
            var dky_dy = r * invR2a2 + dky_c * dr_dy;
            var dky_dz = dky_c * dr_dz;

            var invR = 1.0 / r;
            var invR2 = invR * invR;
            var dkz_c = -z * invR2;
            var dkz_dx = dkz_c * dr_dx;
            var dkz_dy = dkz_c * dr_dy;
            var dkz_dz = invR + dkz_c * dr_dz;

            // S = k^u p_u
            var s = -p.x + kx * p.y + ky * p.z + kz * p.w;
            var halfS2 = 0.5 * s * s;
            var fs = f * s;

            var dp_x = halfS2 * df_dx + fs * (p.y * dkx_dx + p.z * dky_dx + p.w * dkz_dx);
            var dp_y = halfS2 * df_dy + fs * (p.y * dkx_dy + p.z * dky_dy + p.w * dkz_dy);
            var dp_z = halfS2 * df_dz + fs * (p.y * dkx_dz + p.z * dky_dz + p.w * dkz_dz);

            return new double4(0.0, dp_x, dp_y, dp_z);
        }
    }
}
