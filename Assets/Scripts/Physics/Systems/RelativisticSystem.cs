
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



// https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/equation/general_relativity.rs
public partial class RelativisticSystem : MonoBehaviour
{
    public IHamiltonianIntegrator Integrator;
    public CentralBody CentralBody;
    public List<RelativisticBody> Bodies;
    public int PlayerInd = 0;
    public PhaseState[] BodyStates;
    private IMetric Metric = new Flat();
    public BodySpawner Spawner;
    public SimulationClockDriver SimulationDriver = new();



    private void Start()
    {
        Integrator ??= new ImplicitMidpointIntegrator();
        UpdateMetric();

        if (Metric is not Kerr kerr)
        {
            Debug.LogError("No central body.");
            enabled = false;
            return;
        }

        if (!KerrInitialStateGenerator.TryCreateBoundInclinedState(kerr, new()
        {
            BodyMass = 0.001,
            RadiusR0 = 5.0,
            SpeedScale = 1.0005
        },
            out var state, out var reason))
        {
            Debug.LogError(reason); enabled = false;
            return;
        }
        Bodies[0].PushState(state);

        if (Spawner != null)
        {
            Bodies.AddRange(Spawner.SpawnBodies(Metric));
        }

        BodyStates = Bodies.Select(b => b.Trajectory.Current).ToArray();
    }



    private void FixedUpdate()
    {
        if (Integrator == null || Bodies == null || BodyStates == null) return;

        int count = Mathf.Min(Bodies.Count, BodyStates.Length);
        if (count == 0) return;

        SimulationDriver.AdvanceFrame(Time.fixedDeltaTime, PlayerInd, BodyStates, dt => StepAllBodiesBurst(dt, count));

        for (int i = 0; i < count; i++)
        {
            if (BodyStates[i].removed != 0)
            {
                Bodies[i].gameObject.SetActive(false);
            }
            else
            {
                Bodies[i].PushState(BodyStates[i]);
            }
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
    }
}
