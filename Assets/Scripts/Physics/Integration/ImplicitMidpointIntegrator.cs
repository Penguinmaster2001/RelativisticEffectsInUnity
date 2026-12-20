
using Unity.Mathematics;

namespace RelativisticEffectsInUnity
{
    public sealed class ImplicitMidpointIntegrator : IHamiltonianIntegrator
    {
        public int MaxIterations = 10;
        public double Tolerance = 1e-11;

    

        public PhaseState Integrate(in PhaseState state, IHamiltonianSystem system, double step)
        {
            var f0 = system.Rhs(in state);
            var qNext = state.q + f0.dq * step;
            var pNext = state.p + f0.dp * step;

            for (var iter = 0; iter < MaxIterations; iter++)
            {
                var mid = state;
                mid.q = 0.5 * (state.q + qNext);
                mid.p = 0.5 * (state.p + pNext);

                var fm = system.Rhs(in mid);
                var qUpdated = state.q + fm.dq * step;
                var pUpdated = state.p + fm.dp * step;

                var errQ = math.length(qUpdated - qNext);
                var errP = math.length(pUpdated - pNext);

                qNext = qUpdated;
                pNext = pUpdated;

                if (math.max(errQ, errP) < Tolerance)
                    break;
            }

            var result = state;
            result.q = qNext;
            result.p = pNext;
            return result;
        }
    }
}
