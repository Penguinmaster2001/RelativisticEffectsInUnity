
// https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/equation/general_relativity.rs
public class RelativisticSystem
{
    public IMetric Metric;



    public BodyDerivatives Rhs(BodyState state)
    {
        var g_inv = Metric.InverseMetric(state.Position);

        var dq = g_inv * state.Momentum;
        var dp = Metric.MomentumDerivative(state.Position, state.Momentum);

        return new(dq, dp);
    }
}
