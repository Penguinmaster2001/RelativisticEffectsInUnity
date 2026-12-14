
using System.Collections.Generic;
using UnityEngine;



// https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/equation/general_relativity.rs
public class RelativisticSystem : MonoBehaviour
{
    public IHamiltonianIntegrator Integrator;
    public CentralBody CentralBody;
    public ControllableBody ControllableBody;
    public List<RelativisticBody> Bodies;
    private IMetric Metric = new Flat();
    private GrSystem grSystem;
    public BodySpawner Spawner;



    private void Start()
    {
        Integrator = new Euler();
        UpdateMetric();

        Bodies = Spawner.SpawnBodies(Metric);
    }



    private void FixedUpdate()
    {
        for (int i = 0; i < Bodies.Count; i++)
        {
            Bodies[i].PushState(KickDriftSolver.StepKickDriftKick(
                i,
                Bodies[i].Trajectory.Current,
                grSystem,
                Integrator,
                null,
                Metric,
                Time.fixedDeltaTime));
        }
    }



    [ContextMenu("UpdateMetric")]
    public void UpdateMetric()
    {
        if (CentralBody == null)
        {
            Metric = new Flat();
        }
        else
        {
            Metric = new Kerr(CentralBody.Mass, CentralBody.Spin);
        }

        grSystem = new(Metric);
    }



    public BodyDerivatives Rhs(BodyState state)
    {
        var g_inv = Metric.InverseMetric(state.Position);

        var dq = g_inv * state.Momentum;
        var dp = Metric.MomentumDerivative(state.Position, state.Momentum);

        return new(dq, dp);
    }
}
