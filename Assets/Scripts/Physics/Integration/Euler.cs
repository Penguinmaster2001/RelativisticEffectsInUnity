

namespace RelativisticEffectsInUnity
{
    // https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/integrator/euler.rs
    public class Euler : IHamiltonianIntegrator
    {
        public PhaseState Integrate(in PhaseState state, IHamiltonianSystem system, double step)
        {
            var deriv = system.Rhs(state);
        
            return new()
            {
                q = state.q + deriv.dq * step,
                p = state.p + deriv.dp * step,
            };
        }
    }
}
