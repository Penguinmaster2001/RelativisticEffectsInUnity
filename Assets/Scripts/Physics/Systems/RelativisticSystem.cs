
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;




public partial class RelativisticSystem : MonoBehaviour
{
    public IHamiltonianIntegrator Integrator;
    public CentralBody CentralBody;
    public List<RelativisticBody> Bodies;
    public List<VisitableBody> VisitableBodies;
    public List<VisitingBody> VisitingBodies;
    public PhaseState[] BodyStates;
    public IMetric Metric = new Flat();
    public BodySpawner Spawner;
    public SimulationClockDriver SimulationDriver;
    public FutureTrajectory futureTrajectory;

    private int _timeSyncId = -1;
    private int _visitingTimeSyncId = -1;



    public void SetTimeSyncObject(RelativisticBody relativisticBody)
        => SetTimeSyncObject(Bodies.IndexOf(relativisticBody));

    public void SetTimeSyncObject(int id)
    {
        _timeSyncId = id;
        _visitingTimeSyncId = -1;
    }



    public void AddBody(GameObject body)
    {
        if (body.TryGetComponent<RelativisticBody>(out var relativisticBody))
        {
            AddBody(relativisticBody);
        }
    }



    public void AddBody(RelativisticBody body)
    {
        Bodies.Add(body);
        body.SetCurrentSystem(this);
        DiscoverBodyKinds(body);

        if (body.TryGetComponent<InitialOrbit>(out var orbit))
        {
            body.PushInitialState(orbit.InitialState());
        }
    }



    private void UpdateVisits()
    {
        foreach (var visitor in VisitingBodies)
        {
            foreach (var visitable in VisitableBodies)
            {
                // TODO: Add config for behavior: keep current or switch to closest
                if (!visitor.CurrentlyVisiting && visitable.WithinEnterRadius(visitor))
                {
                    Action<VisitingBody, VisitableBody> leaveCallback = null;
                    if (_timeSyncId > 0 && visitor.FreeBody == Bodies[_timeSyncId])
                    {
                        SetTimeSyncObject(visitable.Body);
                        _visitingTimeSyncId = _timeSyncId;
                        leaveCallback = (_, _) =>
                        {
                            if (_visitingTimeSyncId > 0)
                            {
                                SetTimeSyncObject(_visitingTimeSyncId);
                            }
                        };
                    }
                    visitor.Visit(visitable, leaveCallback);
                }
            }
        }
    }



    private void Start()
    {
        Physics.simulationMode = SimulationMode.Script;

        Integrator ??= new ImplicitMidpointIntegrator();
        UpdateMetric();

        if (Metric is not Kerr kerr)
        {
            Debug.LogError("No central body.");
            enabled = false;
            return;
        }

        if (Spawner != null)
        {
            Bodies.AddRange(Spawner.SpawnBodies(Metric, this));
        }

        var startBodies = Bodies.ToList();
        Bodies.Clear();
        VisitableBodies.Clear();
        VisitingBodies.Clear();

        foreach (var body in startBodies)
        {
            AddBody(body);
        }

        BodyStates = Bodies.Select(b => b.Trajectory.Current).ToArray();
    }



    private void DiscoverBodyKinds(RelativisticBody body)
    {
        if (body.TryGetComponent<VisitableBody>(out var visitableBody))
        {
            VisitableBodies.Add(visitableBody);
        }

        if (body.TryGetComponent<VisitingBody>(out var visitingBody))
        {
            VisitingBodies.Add(visitingBody);
        }
    }



    private void FixedUpdate()
    {
        if (Integrator == null || Bodies == null || BodyStates == null || SimulationDriver == null) return;

        int count = Mathf.Min(Bodies.Count, BodyStates.Length);
        if (count == 0) return;

        for (int i = 0; i < count; i++)
        {
            BodyStates[i] = Bodies[i].CurrentState;
        }

        SimulationDriver.AdvanceFrame(Time.fixedDeltaTime, _timeSyncId, BodyStates, dt =>
        {
            StepAllBodiesBurst(dt, count);
            foreach (var visitableBody in VisitableBodies)
            {
                visitableBody.Simulate(dt);
            }
        });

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

        if (futureTrajectory != null)
        {
            futureTrajectory.NextUpdate--;
            if (futureTrajectory.NextUpdate <= 0)
            {
                futureTrajectory.Trajectory = StepBodyTrajectoryBurst(futureTrajectory.Dt, 0, futureTrajectory.Steps);
                futureTrajectory.UpdateLine();
                futureTrajectory.NextUpdate = futureTrajectory.UpdateInterval;
            }
        }

        UpdateVisits();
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
