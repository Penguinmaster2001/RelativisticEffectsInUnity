
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// <para>
    /// Updates <see cref="RelativisticObject"/>s according to the Kerr Hamiltonian, managing perturbations and
    /// external forces, visiting, future trajectory, and time keeping.
    /// 
    /// Update order:
    ///     1. Physics step
    ///     2. <see cref="RelativisticObject"/> state updates
    ///     3. Visiting updates
    /// </para>
    /// 
    /// <para>
    /// Recommended to add a <see cref="PhysicsRegionManager"/> somewhere in the scene.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(CentralBody), typeof(SimulationClockDriver))]
    public partial class RelativisticSystem : MonoBehaviour
    {
        private readonly List<RelativisticObject> _bodies = new();
        private readonly List<VisitableBody> _visitableBodies = new();
        private readonly List<VisitingBody> _visitingBodies = new();
        private PhaseState[] _bodyStates;
        public Kerr Metric => _centralBody.Metric;

        /// <summary>
        /// Loads the system with <see cref="RelativisticObjects"/> at scene load.
        /// </summary>
        public BodySpawner Spawner;

        /// <summary>
        /// Displays an estimated future trajectory of the current time sync object.
        /// </summary>
        public FutureTrajectory TrajectoryPreview;

        private CentralBody _centralBody;
        private SimulationClockDriver _clockDriver;

        private int _timeSyncId = -1;

        private PhaseState[] _prevStates;
        private readonly Dictionary<RelativisticObject, int> _bodyIndex = new();



        private void Start()
        {
            _centralBody = GetComponent<CentralBody>();
            _clockDriver = GetComponent<SimulationClockDriver>();
        }



        [ContextMenu(nameof(PrintCurrentTimeSync))]
        public void PrintCurrentTimeSync()
        {
            var current = GetTimeSyncObject();
            print($"{_timeSyncId}, {(current != null ? current.name : "None set")}");
        }



        public RelativisticObject GetTimeSyncObject()
        {
            if (_timeSyncId >= 0 && _timeSyncId < _bodies.Count)
            {
                return _bodies[_timeSyncId];
            }

            return null;
        }


        /// <summary>
        /// The timestep updates with this <see cref="RelativisticObject"/>'s proper time.
        /// <see cref="RelativisticObject.SetAsTimeSync"/> also sets this.
        /// Most common use for this is to keep a player controlled <see cref="RelativisticObject"/>
        /// behaving as one would expect.
        /// </summary>
        public void SetTimeSyncObject(RelativisticObject relativisticBody)
            => SetTimeSyncObject(_bodies.IndexOf(relativisticBody));

        public void SetTimeSyncObject(int id)
        {
            _timeSyncId = id;
        }



        public bool IsCurrentTimeSync(RelativisticObject relativisticBody)
            => _timeSyncId >= 0 && _timeSyncId < _bodies.Count && relativisticBody == _bodies[_timeSyncId];



        /// <summary>
        /// Add a <see cref="RelativisticObject"/> to this system.
        /// Removing objects is not supported.
        /// </summary>
        public void AddBody(RelativisticObject body)
        {
            body.SetCurrentSystem(this);
            DiscoverBodyKinds(body);

            if (body.TryGetComponent<InitialOrbit>(out var orbit))
            {
                body.PushInitialState(orbit.InitialState());
            }
        }



        private void UpdateVisits()
        {
            foreach (var visitor in _visitingBodies)
            {
                foreach (var visitable in _visitableBodies)
                {
                    if (!visitor.CurrentlyVisiting && visitable.WithinEnterRadius(visitor))
                    {
                        Action<VisitingBody, VisitableBody> leaveCallback = null;
                        if (IsCurrentTimeSync(visitor.SystemObject))
                        {
                            // Clock follows the host while visiting, and returns to the visitor on leave if not changed
                            var visitorId = _timeSyncId;
                            SetTimeSyncObject(visitable.Body);
                            leaveCallback = (_, _) =>
                            {
                                if (IsCurrentTimeSync(visitable.Body)) SetTimeSyncObject(visitorId);
                            };
                        }
                        visitor.Visit(visitable, leaveCallback);
                    }
                }
            }
        }



        private void DiscoverBodyKinds(RelativisticObject body)
        {
            _bodies.Add(body);

            if (body.TryGetComponent<VisitableBody>(out var visitableBody))
            {
                _visitableBodies.Add(visitableBody);
            }

            if (body.TryGetComponent<VisitingBody>(out var visitingBody))
            {
                _visitingBodies.Add(visitingBody);
            }
        }



        private void FixedUpdate()
        {
            if (_bodies.Count <= 0) return;

            if (_bodyStates == null || _bodyStates.Length != _bodies.Count)
            {
                _bodyStates = _bodies.Select(b => b.Trajectory.Current).ToArray();
            }
            else
            {
                for (int i = 0; i < _bodies.Count; i++)
                {
                    _bodyStates[i] = _bodies[i].CurrentState;
                }
            }

            _bodyIndex.Clear();
            for (int i = 0; i < _bodies.Count; i++)
            {
                _bodyIndex[_bodies[i]] = i;
            }
            
            _clockDriver.AdvanceFrame(Time.fixedDeltaTime, _timeSyncId, _bodyStates, dt => StepSubstep(dt, _bodies.Count));

            for (int i = 0; i < _bodies.Count; i++)
            {
                if (_bodyStates[i].removed != 0)
                {
                    _bodies[i].gameObject.SetActive(false);
                }
                else
                {
                    _bodies[i].PushState(_bodyStates[i]);
                    _bodies[i].ExternalForce = double4.zero;
                }
            }

            if (TrajectoryPreview != null && _timeSyncId >= 0)
            {
                TrajectoryPreview.NextUpdate--;
                if (TrajectoryPreview.NextUpdate <= 0)
                {
                    TrajectoryPreview.Trajectory = StepBodyTrajectoryBurst(TrajectoryPreview.Dt, _timeSyncId, TrajectoryPreview.Steps);
                    TrajectoryPreview.UpdateLine();
                    TrajectoryPreview.NextUpdate = TrajectoryPreview.UpdateInterval;
                }
            }

            UpdateVisits();
        }




        /// <summary>
        /// One system substep: integrate all bodies, advance each region by its host's proper time,
        /// then overwrite each visitor's state with the state mapped out of its region.
        /// </summary>
        private void StepSubstep(double dt, int count)
        {
            if (_prevStates == null || _prevStates.Length < count)
            {
                _prevStates = new PhaseState[count];
            }
            Array.Copy(_bodyStates, _prevStates, count);

            StepAllBodiesBurst(dt, count);

            foreach (var visitable in _visitableBodies)
            {
                if (!_bodyIndex.TryGetValue(visitable.Body, out var h)) continue;
                visitable.AdvanceRegion(dt, _prevStates[h], _bodyStates[h], Metric);
            }

            foreach (var visitor in _visitingBodies)
            {
                if (!visitor.CurrentlyVisiting) continue;
                if (!_bodyIndex.TryGetValue(visitor.SystemObject, out var v)) continue;
                if (!_bodyIndex.TryGetValue(visitor.CurrentHost.Body, out var h)) continue;
                _bodyStates[v] = visitor.StepState(_bodyStates[h], dt);
            }
        }
    }
}
