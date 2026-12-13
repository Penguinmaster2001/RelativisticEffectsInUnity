
// https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/integrator.rs
public interface IIntegrator
{
    RelativisticSystem IntegratorSystem { get; }



    BodyState Integrate(RelativisticBody body, float dt);
}
