
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;



[BurstCompile]
public struct KerrMidpointStepJob : IJobParallelFor
{
    public double Mass;
    public double Spin;
    public double Step;
    public double Tolerance;
    public int MaxIterations;

    [ReadOnly]
    public NativeArray<PhaseState> InputStates;
    
    [WriteOnly]
    public NativeArray<PhaseState> OutputStates;



    public void Execute(int index)
    {
        PhaseState state = InputStates[index];
        PhaseDerivatives f0 = EvaluateRhs(in state, Mass, Spin);

        double4 qNext = state.q + f0.dq * Step;
        double4 pNext = state.p + f0.dp * Step;

        for (int iter = 0; iter < MaxIterations; iter++)
        {
            PhaseState mid = state;
            mid.q = 0.5 * (state.q + qNext);
            mid.p = 0.5 * (state.p + pNext);

            PhaseDerivatives fm = EvaluateRhs(in mid, Mass, Spin);
            double4 qUpdated = state.q + fm.dq * Step;
            double4 pUpdated = state.p + fm.dp * Step;

            double errQ = math.length(qUpdated - qNext);
            double errP = math.length(pUpdated - pNext);

            qNext = qUpdated;
            pNext = pUpdated;

            if (math.max(errQ, errP) < Tolerance)
                break;
        }

        PhaseState result = state;
        result.q = qNext;
        result.p = pNext;
        OutputStates[index] = result;
    }



    private static PhaseDerivatives EvaluateRhs(in PhaseState state, double mass, double spin)
    {
        double4 x = state.q;
        double4 p = state.p;
        double m = state.mass;

        double a = spin;
        double a2 = a * a;
        double px = x.y;
        double py = x.z;
        double pz = x.w;
        double z2 = pz * pz;

        double rho2 = px * px + py * py + z2;
        double r2MinusA2 = rho2 - a2;
        double disc = math.sqrt(math.max(0.0, r2MinusA2 * r2MinusA2 + 4.0 * a2 * z2));
        double r = math.max(math.sqrt(0.5 * (r2MinusA2 + disc)), 1e-9);

        double r2 = r * r;
        double r3 = r2 * r;
        double r4 = r2 * r2;
        double r2a2 = r2 + a2;

        double denom = r4 + a2 * z2;
        double invDenom = 1.0 / denom;
        double invDenom2 = invDenom * invDenom;

        double f = 2.0 * mass * r3 * invDenom;
        double invR2a2 = 1.0 / r2a2;
        double invR2a2_2 = invR2a2 * invR2a2;

        double kx = (r * px + a * py) * invR2a2;
        double ky = (r * py - a * px) * invR2a2;
        double kz = pz / r;

        double kDotP = -p.x + kx * p.y + ky * p.z + kz * p.w;
        double4 etaP = new double4(-p.x, p.y, p.z, p.w);
        double4 k4 = new double4(-1.0, kx, ky, kz);
        double4 dqLambda = etaP - (f * kDotP) * k4;

        double p3Sq = p.y * p.y + p.z * p.z + p.w * p.w;
        double pkSpatial = kx * p.y + ky * p.z + kz * p.w;
        double p0 = math.sqrt(math.max(1e-18, p3Sq + m * m + f * (p3Sq - pkSpatial * pkSpatial + m * m)));
        double pt = (f * pkSpatial - p0) / (1.0 + f);

        double dr_dx = px * r3 * invDenom;
        double dr_dy = py * r3 * invDenom;
        double dr_dz = pz * r * r2a2 * invDenom;

        double df_coeff = 2.0 * mass * r2 * (3.0 * a2 * z2 - r4) * invDenom2;
        double df_z_extra = 4.0 * mass * a2 * r3 * pz * invDenom2;
        double df_dx = df_coeff * dr_dx;
        double df_dy = df_coeff * dr_dy;
        double df_dz = df_coeff * dr_dz - df_z_extra;

        double dkx_c = (px * r2a2 - 2.0 * r * (r * px + a * py)) * invR2a2_2;
        double dkx_dx = r * invR2a2 + dkx_c * dr_dx;
        double dkx_dy = a * invR2a2 + dkx_c * dr_dy;
        double dkx_dz = dkx_c * dr_dz;

        double dky_c = (py * r2a2 - 2.0 * r * (r * py - a * px)) * invR2a2_2;
        double dky_dx = -a * invR2a2 + dky_c * dr_dx;
        double dky_dy = r * invR2a2 + dky_c * dr_dy;
        double dky_dz = dky_c * dr_dz;

        double invR = 1.0 / r;
        double invR2 = invR * invR;
        double dkz_c = -pz * invR2;
        double dkz_dx = dkz_c * dr_dx;
        double dkz_dy = dkz_c * dr_dy;
        double dkz_dz = invR + dkz_c * dr_dz;

        double s = -pt + kx * p.y + ky * p.z + kz * p.w;
        double halfS2 = 0.5 * s * s;
        double fs = f * s;

        double dp_x = halfS2 * df_dx + fs * (p.y * dkx_dx + p.z * dky_dx + p.w * dkz_dx);
        double dp_y = halfS2 * df_dy + fs * (p.y * dkx_dy + p.z * dky_dy + p.w * dkz_dy);
        double dp_z = halfS2 * df_dz + fs * (p.y * dkx_dz + p.z * dky_dz + p.w * dkz_dz);

        double invP0 = 1.0 / p0;
        return new PhaseDerivatives
        {
            dq = new double4(1.0, dqLambda.y * invP0, dqLambda.z * invP0, dqLambda.w * invP0),
            dp = new double4(0.0, dp_x * invP0, dp_y * invP0, dp_z * invP0),
            dt = 1.0,
            dtau = m * invP0
        };
    }
}
