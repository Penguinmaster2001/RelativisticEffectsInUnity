
using Unity.Mathematics;



namespace RelativisticEffectsInUnity
{
    /// <summary>Orthonormal tetrad of a host. Contravariant components, orthonormal under g.</summary>
    public struct HostFrame
    {
        public double4 U;
        public double4 e1;
        public double4 e2;
        public double4 e3;
    }



    /// <summary>
    /// Helper functions for frame transfers.
    /// </summary>
    public static class FrameTransfer
    {
        public const double MaxGamma = 50.0;

        public static double Inner(in double4x4 g, double4 a, double4 b) => math.dot(a, math.mul(g, b));



        /// <summary>
        /// u^mu from spatial covariant p_i; p_t comes from the mass shell g^{mu nu} p_mu p_nu = -m^2
        /// </summary>
        public static double4 FourVelocity(in double4x4 g, double3 pSpatial, double m)
        {
            var gi = math.inverse(g);
            var gSpatial = new double3x3(gi.c1.yzw, gi.c2.yzw, gi.c3.yzw);
            double A = gi.c0.x;
            double B = 2.0 * math.dot(gi.c0.yzw, pSpatial);
            double C = m * m + math.dot(pSpatial, math.mul(gSpatial, pSpatial));
            double pt = (-B + math.sqrt(math.max(B * B - 4.0 * A * C, 0.0))) / (2.0 * A);
            return math.mul(gi, new double4(pt, pSpatial)) / m;
        }



        /// <summary>
        /// Gram-Schmidt the zone's spatial axes against U. Column i of basis = axis i in coordinate components.
        /// </summary>
        public static HostFrame BuildFrame(in double4x4 g, double4 U, double3x3 basis)
        {
            var e = new double4[3];
            for (int i = 0; i < 3; i++)
            {
                var v = new double4(0.0, basis[i]);
                v += Inner(g, v, U) * U;
                for (int j = 0; j < i; j++) v -= Inner(g, v, e[j]) * e[j];
                e[i] = v / math.sqrt(Inner(g, v, v));
            }
            return new HostFrame { U = U, e1 = e[0], e2 = e[1], e3 = e[2] };
        }



        public static double4 Compose(in HostFrame f, double3 w)
        {
            w = ClampRelative(w);
            var gamma = 1.0 / math.sqrt(1.0 - math.lengthsq(w));
            return gamma * (f.U + w.x * f.e1 + w.y * f.e2 + w.z * f.e3);
        }



        public static double3 Relative(in double4x4 g, in HostFrame f, double4 u, out double gamma)
        {
            gamma = -Inner(g, u, f.U);
            return new double3(Inner(g, u, f.e1), Inner(g, u, f.e2), Inner(g, u, f.e3)) / gamma;
        }



        public static double3 ClampRelative(double3 w)
        {
            var max2 = 1.0 - 1.0 / (MaxGamma * MaxGamma);
            var w2 = math.lengthsq(w);
            return w2 > max2 ? w * math.sqrt(max2 / w2) : w;
        }



        // u^mu components in the host tetrad: (gamma, gamma*w). Computed directly, no division by gamma.
        public static double4 ToTetrad(in double4x4 g, in HostFrame f, double4 u) =>
            new(-Inner(g, u, f.U), Inner(g, u, f.e1), Inner(g, u, f.e2), Inner(g, u, f.e3));



        public static double4 ComposeTetrad(in HostFrame f, double4 uT) =>
            uT.x * f.U + uT.y * f.e1 + uT.z * f.e2 + uT.w * f.e3;



        /// <summary>
        /// Keeps u^i and solves g(u,u) = -1 for u^t. Picks the future-directed root (g(u, reference) &lt; 0).
        /// If both roots are future-directed (possible where g_tt &gt;= 0), picks the root closest to u.x.
        /// If no real future root exists, falls back to scaling all components. Returns false if that also fails.
        /// </summary>
        public static bool Renormalize(in double4x4 g, double4 u, double4 reference, out double4 result)
        {
            var ui = u.yzw;
            double a = g.c0.x;
            double b = 2.0 * math.dot(g.c0.yzw, ui);
            var gs = new double3x3(g.c1.yzw, g.c2.yzw, g.c3.yzw);
            double c = math.dot(ui, math.mul(gs, ui)) + 1.0;
            double disc = b * b - 4.0 * a * c;

            bool found = false;
            double best = 0.0;
            if (disc >= 0.0 && math.abs(a) > 1e-300)
            {
                double s = math.sqrt(disc);
                double r1 = (-b + s) / (2.0 * a);
                double r2 = (-b - s) / (2.0 * a);
                foreach (var r in new[] { r1, r2 })
                {
                    if (Inner(g, new double4(r, ui), reference) >= 0.0) continue;
                    if (!found || math.abs(r - u.x) < math.abs(best - u.x)) best = r;
                    found = true;
                }
            }

            if (found)
            {
                result = new double4(best, ui);
                return true;
            }

            double n = -Inner(g, u, u);
            if (n > 0.0 && Inner(g, u, reference) < 0.0)
            {
                result = u / math.sqrt(n);
                return true;
            }

            result = u;
            return false;
        }



        /// <summary>Re-orthonormalizes an existing frame against a new U. Removes boosts, keeps orientation history.</summary>
        public static HostFrame Carry(in double4x4 g, double4 U, in HostFrame old)
        {
            var e = new double4[3];
            var src = new[] { old.e1, old.e2, old.e3 };
            for (int i = 0; i < 3; i++)
            {
                var v = src[i];
                v += Inner(g, v, U) * U;
                for (int j = 0; j < i; j++) v -= Inner(g, v, e[j]) * e[j];
                e[i] = v / math.sqrt(Inner(g, v, v));
            }
            return new HostFrame { U = U, e1 = e[0], e2 = e[1], e3 = e[2] };
        }



        /// <summary>
        /// One step of parallel transport of the spatial axes along the host worldline, followed by Carry.
        /// The projection in Carry adds the Fermi-Walker term to first order, so this is Fermi-Walker transport
        /// for an accelerated host and parallel transport for a geodesic host.
        /// qMid, uMid: host position and 4-velocity at the step midpoint. dTau: host proper time of the step.
        /// </summary>
        public static HostFrame Transport(IMetric metric, in HostFrame f, double4 qMid, double4 uMid, double dTau,
                                          in double4x4 gNew, double4 UNew)
        {
            var dg = MetricDerivatives(metric, qMid);
            var gi = math.inverse(metric.Covariant(qMid));
            var moved = new HostFrame
            {
                U = f.U,
                e1 = f.e1 - dTau * ConnectionTerm(dg, gi, uMid, f.e1),
                e2 = f.e2 - dTau * ConnectionTerm(dg, gi, uMid, f.e2),
                e3 = f.e3 - dTau * ConnectionTerm(dg, gi, uMid, f.e3),
            };
            return Carry(gNew, UNew, moved);
        }



        /// <summary>dg[k] = d g / d x^k by central differences. dg[0] = 0 (stationary metric).</summary>
        public static double4x4[] MetricDerivatives(IMetric metric, double4 q)
        {
            var dg = new double4x4[4];
            double h = 1e-5 * math.max(1.0, math.length(q.yzw));
            for (int k = 1; k < 4; k++)
            {
                var dq = double4.zero;
                dq[k] = h;
                dg[k] = (metric.Covariant(q + dq) - metric.Covariant(q - dq)) / (2.0 * h);
            }
            return dg;
        }



        /// <summary>Gamma^mu_{ab} U^a e^b.</summary>
        public static double4 ConnectionTerm(double4x4[] dg, in double4x4 gInv, double4 U, double4 e)
        {
            var T = double4.zero;   // Gamma_{n a b} U^a e^b
            for (int n = 0; n < 4; n++)
            {
                double sum = 0.0;
                for (int a = 0; a < 4; a++)
                for (int b = 0; b < 4; b++)
                {
                    // dg[k][col][row] = d_k g_{row col}; g is symmetric
                    double G = dg[a][b][n] + dg[b][a][n] - dg[n][a][b];
                    sum += 0.5 * G * U[a] * e[b];
                }
                T[n] = sum;
            }
            return math.mul(gInv, T);
        }



        /// <summary>Boosts lab proper velocity u by a rest-frame velocity change d (units of c, |d| &lt; 1).</summary>
        public static double3 BoostProper(double3 u, double3 d)
        {
            var g = math.sqrt(1.0 + math.lengthsq(u));
            var w = u / g;
            var gd = 1.0 / math.sqrt(1.0 - math.lengthsq(d));
            var k = g * g / (g + 1.0);                 // (gamma - 1) / |w|^2, finite at w = 0
            return gd * (d + (k * math.dot(w, d) + g) * w);
        }



        /// <summary>Adds a lab-frame coordinate velocity change dw (units of c) to proper velocity u.</summary>
        public static double3 LabVelocityChange(double3 u, double3 dw, double maxSpeed = 1.0 - 1e-12)
        {
            var w = u / math.sqrt(1.0 + math.lengthsq(u)) + dw;
            var l2 = math.lengthsq(w);
            var max2 = maxSpeed * maxSpeed;
            if (l2 > max2) w *= math.sqrt(max2 / l2);
            return w / math.sqrt(1.0 - math.lengthsq(w));
        }
    }
}
