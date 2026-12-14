
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



// https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/equation/general_relativity.rs
public class RelativisticSystem : MonoBehaviour
{
    public IHamiltonianIntegrator Integrator;
    public CentralBody CentralBody;
    public ControllableBody ControllableBody;
    public List<RelativisticBody> Bodies;
    public PhaseState[] BodyStates;
    private IMetric Metric = new Flat();
    private GrSystem grSystem;
    public BodySpawner Spawner;
    public SimulationClockDriver SimulationDriver = new();



    private void Start()
    {
        Integrator = new GaussLegendre4Integrator();
        UpdateMetric();

        Bodies = Spawner.SpawnBodies(Metric);
        BodyStates = Bodies.Select(b => b.Trajectory.Current).ToArray();
    }



    private void FixedUpdate()
    {
        SimulationDriver.AdvanceFrame(
            Time.fixedDeltaTime,
            0,
            BodyStates,
            (dt) =>
        {
            for (int i = 0; i < Bodies.Count; i++)
            {
                BodyStates[i] = KickDriftSolver.StepKickDriftKick(
                    i,
                    Bodies[i].Trajectory.Current,
                    grSystem,
                    Integrator,
                    null,
                    Metric,
                    dt);
            }
        });

        for (int i = 0; i < Bodies.Count; i++)
        {
            Bodies[i].PushState(BodyStates[i]);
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
