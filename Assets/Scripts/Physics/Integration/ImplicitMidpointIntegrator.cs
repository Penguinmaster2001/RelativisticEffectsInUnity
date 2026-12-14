
using UnityEngine;



public sealed class ImplicitMidpointIntegrator : IHamiltonianIntegrator
{
    public int MaxIterations = 10;
    public float Tolerance = 1e-10f;



    public PhaseState Integrate(in PhaseState state, IHamiltonianSystem system, float step)
    {
        var f0 = system.Rhs(in state);
        var qNext = state.q + f0.dq * step;
        var pNext = state.p + f0.dp * step;

        for (int iter = 0; iter < MaxIterations; iter++)
        {
            var mid = state;
            mid.q = 0.5f * (state.q + qNext);
            mid.p = 0.5f * (state.p + pNext);

            var fm = system.Rhs(in mid);
            var qUpdated = state.q + fm.dq * step;
            var pUpdated = state.p + fm.dp * step;

            float errQ = (qUpdated - qNext).magnitude;
            float errP = (pUpdated - pNext).magnitude;

            qNext = qUpdated;
            pNext = pUpdated;

            if (Mathf.Max(errQ, errP) < Tolerance) break;
        }

        var result = state;
        result.q = qNext;
        result.p = pNext;
        return result;
    }
}
