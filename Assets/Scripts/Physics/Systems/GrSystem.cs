

namespace RelativisticEffectsInUnity
{
    // https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/equation/general_relativity.rs
    using Unity.Mathematics;



    public struct GrSystem : IHamiltonianSystem
    {
        public IMetric Metric;



        public GrSystem(IMetric metric)
        {
            Metric = metric;
        }



        public PhaseDerivatives Rhs(in PhaseState state)
        {
            if (Metric is Kerr kerr) return kerr.CoordinateTimeRhs(in state);

            var g_inv = Metric.InverseMetric(state.q);

            var dq = math.mul(g_inv, state.p) / state.p[0];
            var dp = Metric.MomentumDerivative(state.q, state.p);

            return new()
            {
                dq = dq,
                dp = dp,
            };
        }




        public float Hamiltonian(in PhaseState state)
        {
            throw new System.NotImplementedException();
        }
    }
}
