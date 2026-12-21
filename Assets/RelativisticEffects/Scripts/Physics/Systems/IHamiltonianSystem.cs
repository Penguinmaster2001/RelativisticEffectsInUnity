

namespace RelativisticEffectsInUnity
{
    public interface IHamiltonianSystem
    {
        PhaseDerivatives Rhs(in PhaseState state);
        float Hamiltonian(in PhaseState state);
    }
}
