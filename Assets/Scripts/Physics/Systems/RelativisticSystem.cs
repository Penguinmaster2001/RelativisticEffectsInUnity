
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



// https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/equation/general_relativity.rs
public partial class RelativisticSystem : MonoBehaviour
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
        Integrator ??= new ImplicitMidpointIntegrator();
        UpdateMetric();

        if (Spawner == null)
        {
            Debug.LogError($"{nameof(RelativisticSystem)}: Spawner is not assigned.", this);
            enabled = false;
            return;
        }

        Bodies = Spawner.SpawnBodies(Metric) ?? new List<RelativisticBody>();
        BodyStates = Bodies.Select(b => b.Trajectory.Current).ToArray();
    }



    private void FixedUpdate()
    {
        if (Integrator == null || Bodies == null || BodyStates == null) return;

        int count = Mathf.Min(Bodies.Count, BodyStates.Length);
        if (count == 0) return;

        SimulationDriver.AdvanceFrame(
            Time.fixedDeltaTime,
            0,
            BodyStates,
            (dt) =>
            {
                if (UseBurstSolver)
                {
                    StepAllBodiesBurst(dt, count);
                }
                else
                {
                    for (int i = 0; i < count; i++)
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
                }
            });

        for (int i = 0; i < count; i++)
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
}
