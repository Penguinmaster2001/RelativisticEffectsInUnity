
using System;
using UnityEngine;



/// <summary>
/// Kerr metric in Kerr-Schild coordinates
/// Mostly plus (-,+,+,+)
/// 
/// g^uv = n^uv - f k^u k^v
/// 
/// Struct to prevent boxing or v-tables or something
/// </summary>
public struct Kerr : IMetric
{
    public float Mass;
    public float Spin;



    public Kerr(float mass = 1.0f, float spin = 0.9f)
    {
        Mass = mass;
        Spin = spin;
    }



    // Minkowski contracted with covector k_u
    private readonly Vector4 NullVector(Vector4 x, float elR)
    {
        var r2a2 = elR * elR + Spin * Spin;
        return new(-1.0f, (elR * x[1] + Spin * x[2]) / r2a2, (elR * x[2] - Spin * x[1]) / r2a2, x[3] / elR);
    }



    private readonly float EllipsoidalRadius(Vector4 x)
    {
        var r2 = x[1] * x[1] + x[2] * x[2] + x[3] * x[3];
        var r2_a = r2 - Spin * Spin;
        return Mathf.Max(MathF.Sqrt((r2_a + MathF.Sqrt(r2_a * r2_a + 4.0f * Spin * Spin * x[3] * x[3])) / 2.0f), 1e-6f);
    }



    private readonly Matrix4x4 CalcFK(Vector4 x)
    {
        var elR = EllipsoidalRadius(x);
        var k = NullVector(x, elR);

        var f = 2.0f * Mass * elR * elR * elR / (elR * elR * elR * elR + Spin * Spin * x.z * x.z);

        return (f * k).Tensor(k);
    }



    public readonly (Matrix4x4, Vector4, float) NuKF(Vector4 x)
    {
        var a = Spin;
        var a2 = a * a;
        var px = x.y;
        var py = x.z;
        var pz = x.w;

        var rho2 = px * px + py * py + pz * pz;
        var r2MinusA2 = rho2 - a2;
        var disc = Mathf.Sqrt(Mathf.Max(0.0f, r2MinusA2 * r2MinusA2 + 4.0f * a2 * pz * pz));
        var r = Mathf.Max(Mathf.Sqrt(0.5f * (r2MinusA2 + disc)), 1e-6f);

        var r2 = r * r;
        var r3 = r2 * r;
        var r4 = r2 * r2;
        var denom = r4 + a2 * pz * pz;
        var f = 2.0f * Mass * r3 / denom;

        var r2PlusA2 = r2 + a2;
        var k0 = 1.0f;
        var kx = (r * px + a * py) / r2PlusA2;
        var ky = (r * py - a * px) / r2PlusA2;
        var kz = pz / r;

        // eta_uv = diag(-1, 1, 1, 1); g_uv = eta_uv + f * k_u * k_v
        var k = new Vector4(k0, kx, ky, kz);
        var g = Matrix4x4.zero;
        g.m00 = -1.0f;
        g.m11 = 1.0f;
        g.m22 = 1.0f;
        g.m33 = 1.0f;

        return (g, k, f);
    }



    public readonly (Matrix4x4, Matrix4x4) FullMetric(Vector4 x)
    {
        var (g, k, f) = NuKF(x);
        var g_inv = g;

        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                var fkukv = f * k[row] * k[col];
                g[row, col] += fkukv;
                g_inv[row, col] -= fkukv;
            }
        }

        return (g, g_inv);
    }



    public readonly Matrix4x4 Metric(Vector4 x)
    {
        var (g, k, f) = NuKF(x);

        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                g[row, col] += f * k[row] * k[col];
            }
        }

        return g;
    }



    public readonly Matrix4x4 InverseMetric(Vector4 x)
    {
        var (g, k, f) = NuKF(x);

        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                g[row, col] -= f * k[row] * k[col];
            }
        }

        return g;
    }



    public PhaseDerivatives CoordinateTimeRhs(in PhaseState state)
    {
        var x = state.q;
        var p3 = new Vector3(state.p.y, state.p.z, state.p.w);
        var m = state.mass;

        // 1. Evaluate f and spatial k = (kx, ky, kz) at x
        var r = EllipsoidalRadius(x);
        var k = NullVector(x, r); // (-1, kx, ky, kz)
        var denom = r * r * r * r + Spin * Spin * x.w * x.w;
        var f = 2.0f * Mass * r * r * r / denom;

        // 2. Solve mass shell analytically for p^0 and p_t
        var pSq = p3.sqrMagnitude;
        var pk = k.y * p3.x + k.z * p3.y + k.w * p3.z;
        var p0 = Mathf.Sqrt(pSq + m * m + f * (pSq - pk * pk + m * m));
        var pt = (f * pk - p0) / (1.0f + f);

        var p4 = new Vector4(pt, p3.x, p3.y, p3.z);

        // 3. Divide existing 4D RHS by p^0
        var gInv = InverseMetric(x);
        var dqLambda = gInv * p4;
        var dpLambda = MomentumDerivative(x, p4);

        var invP0 = 1.0f / p0;
        return new PhaseDerivatives
        {
            dq = new Vector4(1.0f, dqLambda.y * invP0, dqLambda.z * invP0, dqLambda.w * invP0),
            dp = new Vector4(0.0f, dpLambda.y * invP0, dpLambda.z * invP0, dpLambda.w * invP0),
            dtau = m * invP0
        };
    }



    public readonly Vector4 MomentumDerivative(Vector4 x, Vector4 p)
    {
        float a = Spin;
        float a2 = a * a;
        float r2 = x[1] * x[1] + x[2] * x[2] + x[3] * x[3];
        float r2_a = r2 - a2;
        float disc = MathF.Sqrt(MathF.Max(0.0f, r2_a * r2_a + 4.0f * a2 * x[3] * x[3]));
        float r = MathF.Max(MathF.Sqrt(0.5f * (r2_a + disc)), 1e-6f);

        float r2_val = r * r;
        float r3 = r2_val * r;
        float r4 = r2_val * r2_val;
        float z = x[3];
        float z2 = z * z;

        float denom = r4 + a2 * z2; // D = r^4 + a^2 z^2
        float r2a2 = r2_val + a2;
        float r2a2_2 = r2a2 * r2a2;

        float f = 2.0f * Mass * r3 / denom;

        // k^u = (-1, kx, ky, kz)
        float kx = (r * x[1] + a * x[2]) / r2a2;
        float ky = (r * x[2] - a * x[1]) / r2a2;
        float kz = z / r;

        // Derivatives of r wrt (x, y, z)
        float dr_dx = x[1] * r3 / denom;
        float dr_dy = x[2] * r3 / denom;
        float dr_dz = z * r * r2a2 / denom;

        // Derivatives of f wrt (x, y, z)
        float df_coeff = 2.0f * Mass * r2_val * (3.0f * a2 * z2 - r4) / (denom * denom);
        float df_dx = df_coeff * dr_dx;
        float df_dy = df_coeff * dr_dy;
        float df_dz = df_coeff * dr_dz - (4.0f * Mass * a2 * r3 * z) / (denom * denom);

        // Derivatives of k^x, k^y, k^z wrt (x, y, z)
        // d(kx)/da = (r*delta_ax + a*delta_ay)/r2a2 + ((x*r2a2 - 2*r*(r*x + a*y)) / r2a2^2) * dr_da
        float dkx_c = (x[1] * r2a2 - 2.0f * r * (r * x[1] + a * x[2])) / r2a2_2;
        float dkx_dx = r / r2a2 + dkx_c * dr_dx;
        float dkx_dy = a / r2a2 + dkx_c * dr_dy;
        float dkx_dz = dkx_c * dr_dz;

        float dky_c = (x[2] * r2a2 - 2.0f * r * (r * x[2] - a * x[1])) / r2a2_2;
        float dky_dx = -a / r2a2 + dky_c * dr_dx;
        float dky_dy = r / r2a2 + dky_c * dr_dy;
        float dky_dz = dky_c * dr_dz;

        float dkz_c = -z / r2_val;
        float dkz_dx = dkz_c * dr_dx;
        float dkz_dy = dkz_c * dr_dy;
        float dkz_dz = 1.0f / r + dkz_c * dr_dz;

        // S = k^u p_u (using p[0] = p_t, p[1..3] = p_x, p_y, p_z)
        float s = -p[0] + kx * p[1] + ky * p[2] + kz * p[3];
        float half_s2 = 0.5f * s * s;
        float fs = f * s;

        // dp_t / dlambda = 0 (stationary metric)
        float dp_t = 0.0f;
        float dp_x = half_s2 * df_dx + fs * (p[1] * dkx_dx + p[2] * dky_dx + p[3] * dkz_dx);
        float dp_y = half_s2 * df_dy + fs * (p[1] * dkx_dy + p[2] * dky_dy + p[3] * dkz_dy);
        float dp_z = half_s2 * df_dz + fs * (p[1] * dkx_dz + p[2] * dky_dz + p[3] * dkz_dz);

        return new Vector4(dp_t, dp_x, dp_y, dp_z);
    }
}
