
using Unity.Mathematics;



public struct HostFrame
{
    public double4 U;
    public double4 e1;
    public double4 e2;
    public double4 e3;
}   // contravariant, orthonormal under g



public static class FrameTransfer
{
    public const double MaxGamma = 50.0;
    static double Dot(in double4x4 g, double4 a, double4 b) => math.dot(a, math.mul(g, b));



    // u^mu from spatial covariant p_i; p_t comes from the mass shell g^{mu nu} p_mu p_nu = -m^2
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



    // Gram-Schmidt the zone's spatial axes against U. basis[i] = axis i in coordinate components.
    public static HostFrame BuildFrame(in double4x4 g, double4 U, double3x3 basis)
    {
        var e = new double4[3];
        for (int i = 0; i < 3; i++)
        {
            var v = new double4(0.0, basis[i]);
            v += Dot(g, v, U) * U;                                   // remove the U component (U.U = -1)
            for (int j = 0; j < i; j++) v -= Dot(g, v, e[j]) * e[j];
            e[i] = v / math.sqrt(Dot(g, v, v));
        }
        return new HostFrame { U = U, e1 = e[0], e2 = e[1], e3 = e[2] };
    }



    public static double4 Compose(in HostFrame f, double3 w)
    {
        var w2 = math.min(math.lengthsq(w), 1.0 - 1.0 / (MaxGamma * MaxGamma));
        var s = math.sqrt(w2 / math.max(math.lengthsq(w), 1e-30));   // rescale w if clamped
        w *= math.min(s, 1.0);
        var gamma = 1.0 / math.sqrt(1.0 - math.lengthsq(w));
        return gamma * (f.U + w.x * f.e1 + w.y * f.e2 + w.z * f.e3);
    }



    public static double3 Relative(in double4x4 g, in HostFrame f, double4 u, out double gamma)
    {
        gamma = -Dot(g, u, f.U);
        return new double3(Dot(g, u, f.e1), Dot(g, u, f.e2), Dot(g, u, f.e3)) / gamma;
    }



    public static double3 ClampRelative(double3 w)
    {
        var max2 = 1.0 - 1.0 / (MaxGamma * MaxGamma);
        var w2 = math.lengthsq(w);
        return w2 > max2 ? w * math.sqrt(max2 / w2) : w;
    }

    

    // u^mu components in the host tetrad: (gamma, gamma*w)
    public static double4 ToTetrad(in double4x4 g, in HostFrame f, double4 u)
    {
        var w = Relative(g, f, u, out var gamma);
        return new double4(gamma, gamma * w);
    }



    public static double4 ComposeTetrad(in HostFrame f, double4 uT) =>
        uT.x * f.U + uT.y * f.e1 + uT.z * f.e2 + uT.w * f.e3;
}
