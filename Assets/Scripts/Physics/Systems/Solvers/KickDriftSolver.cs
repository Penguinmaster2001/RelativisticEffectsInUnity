
using Unity.Mathematics;



public static class KickDriftSolver
{
    /// <summary>
    /// Applies a momentum kick over coordinate-time interval deltaT
    /// from a 3D Cartesian force (Newtonian perturbation + thrust).
    /// double4x4 is column-major: m[col][row] (c0..c3 are columns 0..3).
    /// </summary>
    public static void ApplyKick(
        ref PhaseState state,
        in double4x4 metricCovariant,
        in double4x4 metricInverse,
        double3 forceCart,
        double deltaT)
    {
        if (math.abs(deltaT) < 1e-12 || math.lengthsq(forceCart) == 0.0) return;

        var invMass = 1.0 / math.max(state.mass, 1e-9);

        // u^u = (1/m) * g^uv * p_v
        var uContra = math.mul(metricInverse, state.p) * invMass;

        var u0 = math.abs(uContra.x) < 1e-9
            ? (uContra.x >= 0.0 ? 1e-9 : -1e-9)
            : uContra.x;

        // u_v = (1/m) * p_v (covariant 4-velocity)
        var uCo = state.p * invMass;

        var fx = forceCart.x;
        var fy = forceCart.y;
        var fz = forceCart.z;

        // Row r, Col c in double4x4 is metricCovariant[c][r]
        // g_10 = c0.y, g_11 = c1.y, g_12 = c2.y, g_13 = c3.y
        var g10 = metricCovariant.c0.y;
        var g20 = metricCovariant.c0.z;
        var g30 = metricCovariant.c0.w;

        var f_x = (metricCovariant.c1.y - g10 * uCo.y / u0) * fx
                + (metricCovariant.c2.y - g10 * uCo.z / u0) * fy
                + (metricCovariant.c3.y - g10 * uCo.w / u0) * fz;

        var f_y = (metricCovariant.c1.z - g20 * uCo.y / u0) * fx
                + (metricCovariant.c2.z - g20 * uCo.z / u0) * fy
                + (metricCovariant.c3.z - g20 * uCo.w / u0) * fz;

        var f_z = (metricCovariant.c1.w - g30 * uCo.y / u0) * fx
                + (metricCovariant.c2.w - g30 * uCo.z / u0) * fy
                + (metricCovariant.c3.w - g30 * uCo.w / u0) * fz;

        // f_0 = -(u^i * f_i) / u^0 so u^mu * f_mu = 0
        var f_0 = -(uContra.y * f_x + uContra.z * f_y + uContra.w * f_z) / u0;

        // dp_mu = f_mu * (dtau / dt) * dt = f_mu * (1 / u^0) * dt
        var scale = deltaT / u0;
        state.p += new double4(f_0, f_x, f_y, f_z) * scale;
    }



    /// <summary>
    /// Full Strang-splitting step: half-kick -> symplectic drift -> half-kick.
    /// </summary>
    public static PhaseState StepKickDriftKick(
        int bodyIndex,
        in PhaseState initialState,
        IHamiltonianSystem centralHamiltonian,
        IHamiltonianIntegrator driftIntegrator,
        IPerturbationForceProvider perturbations,
        IMetric metric,
        double dt)
    {
        var state = initialState;
        var halfDt = 0.5 * dt;

        // 1. First half-kick
        var (gCov1, gInv1) = metric.FullMetric(state.q);
        var force1 = perturbations != null
            ? perturbations.ComputeCartesianForce(bodyIndex, in state)
            : double3.zero;
        ApplyKick(ref state, in gCov1, in gInv1, force1, halfDt);

        // 2. Drift under central body geodesic Hamiltonian
        state = driftIntegrator.Integrate(in state, centralHamiltonian, dt);
        state.t = initialState.t + dt;

        // 3. Second half-kick
        var (gCov2, gInv2) = metric.FullMetric(state.q);
        var force2 = perturbations != null
            ? perturbations.ComputeCartesianForce(bodyIndex, in state)
            : double3.zero;
        ApplyKick(ref state, in gCov2, in gInv2, force2, halfDt);

        // 4. Accumulate proper time dtau = dt / u^0 (clamped >= 0)
        var invMass = 1.0f / math.max(state.mass, 1e-6f);
        var u0 = (math.mul(gInv2, state.p) * invMass).x;
        var dTau = u0 > 1e-6f ? (dt / u0) : 0.0f;
        state.tau += math.max(0.0f, dTau);

        return state;
    }
}
