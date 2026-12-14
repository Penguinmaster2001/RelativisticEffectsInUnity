
using System;
using UnityEngine;



public static class KickDriftSolver
{
    /// <summary>
    /// Applies a momentum kick over coordinate-time interval deltaT
    /// from a 3D Cartesian force (Newtonian perturbation + thrust).
    /// </summary>
    public static void ApplyKick(
        ref PhaseState state,
        in Matrix4x4 metricCovariant, // g_uv
        in Matrix4x4 metricInverse,   // g^uv
        Vector3 forceCart,
        float deltaT)
    {
        if (Mathf.Approximately(deltaT, 0.0f) || forceCart.sqrMagnitude == 0.0f) return;

        float invMass = 1.0f / Mathf.Max(state.mass, 1e-6f);

        // u^u = (1/m) * g^uv * p_v
        Vector4 uContra = metricInverse * state.p * invMass;

        // Avoid division by zero near horizon/degenerate u^0
        float u0 = Mathf.Abs(uContra.x) < 1e-6f
            ? (uContra.x >= 0.0f ? 1e-6f : -1e-6f)
            : uContra.x;

        // u_v = (1/m) * p_v (covariant 4-velocity)
        Vector4 uCo = state.p * invMass;

        // f_i = (g_ij - (g_i0 * u_j) / u^0) * F^j
        float fx = forceCart.x;
        float fy = forceCart.y;
        float fz = forceCart.z;

        float f_x = (metricCovariant.m11 - metricCovariant.m10 * uCo.y / u0) * fx
                  + (metricCovariant.m12 - metricCovariant.m10 * uCo.z / u0) * fy
                  + (metricCovariant.m13 - metricCovariant.m10 * uCo.w / u0) * fz;

        float f_y = (metricCovariant.m21 - metricCovariant.m20 * uCo.y / u0) * fx
                  + (metricCovariant.m22 - metricCovariant.m20 * uCo.z / u0) * fy
                  + (metricCovariant.m23 - metricCovariant.m20 * uCo.w / u0) * fz;

        float f_z = (metricCovariant.m31 - metricCovariant.m30 * uCo.y / u0) * fx
                  + (metricCovariant.m32 - metricCovariant.m30 * uCo.z / u0) * fy
                  + (metricCovariant.m33 - metricCovariant.m30 * uCo.w / u0) * fz;

        // f_0 = -(u^i * f_i) / u^0 so u^mu * f_mu = 0
        float f_0 = -(uContra.y * f_x + uContra.z * f_y + uContra.w * f_z) / u0;

        // dp_mu = f_mu * (dtau / dt) * dt = f_mu * (1 / u^0) * dt
        float scale = deltaT / u0;
        state.p += new Vector4(f_0, f_x, f_y, f_z) * scale;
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
        float dt)
    {
        var state = initialState;
        var halfDt = 0.5f * dt;

        // 1. First half-kick
        var (gCov1, gInv1) = metric.FullMetric(state.q);
        var force1 = perturbations != null
            ? perturbations.ComputeCartesianForce(bodyIndex, in state)
            : Vector3.zero;
        ApplyKick(ref state, in gCov1, in gInv1, force1, halfDt);

        // 2. Drift under central body geodesic Hamiltonian
        state = driftIntegrator.Integrate(in state, centralHamiltonian, dt);
        state.t = initialState.t + dt;

        // 3. Second half-kick
        var (gCov2, gInv2) = metric.FullMetric(state.q);
        var force2 = perturbations != null
            ? perturbations.ComputeCartesianForce(bodyIndex, in state)
            : Vector3.zero;
        ApplyKick(ref state, in gCov2, in gInv2, force2, halfDt);

        // 4. Accumulate proper time dtau = dt / u^0 (clamped >= 0)
        var invMass = 1.0f / Mathf.Max(state.mass, 1e-6f);
        var u0 = (gInv2 * state.p * invMass).x;
        var dTau = u0 > 1e-6f ? (dt / u0) : 0.0f;
        state.tau += Mathf.Max(0.0f, dTau);

        return state;
    }
}
