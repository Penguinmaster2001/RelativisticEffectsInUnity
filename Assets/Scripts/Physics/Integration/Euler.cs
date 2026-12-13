
// https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/integrator/euler.rs
public class Euler : IIntegrator
{
    public RelativisticSystem IntegratorSystem { get; set; }




    public BodyState Integrate(RelativisticBody body, float dt)
    {
        var prev = body.Trajectory.Current;
        var deriv = IntegratorSystem.Rhs(prev);
        
        return new()
        {
            Position = prev.Position + deriv.Position * dt,
            Momentum = prev.Momentum + deriv.Momentum * dt,
            AffineParam = prev.AffineParam + dt,
        };
    }
}
