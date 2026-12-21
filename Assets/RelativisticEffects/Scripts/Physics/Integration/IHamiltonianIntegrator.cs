

namespace RelativisticEffectsInUnity
{
    // https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/integrator.rs
    public interface IHamiltonianIntegrator
    {
        PhaseState Integrate(in PhaseState state, IHamiltonianSystem system, double step);
    }
}
