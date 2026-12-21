
using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Adds <see cref="RelativisticObject"/>s to a <see cref="RelativisticSystem"/> at scene load or other time.
    /// </summary>
    [RequireComponent(typeof(RelativisticSystem))]
    public class BodySpawner : MonoBehaviour
    {
        public enum ObjectChoosingStrategy
        {
            /// <summary>
            /// Instantiate each base object in order, looping around when at end.
            /// </summary>
            Ordered,

            /// <summary>
            /// Choose a base object at random, uniformly distributed.
            /// </summary>
            Random,
        }


        [Min(0), Tooltip("The maximum number of tries each object gets to create a trajectory.")]
        public int MaxTrajectoryCreationAttemptsPerBody = 8;

        [Min(0), Tooltip("The number of objects to spawn on top of InitialObjects.")]
        public int Count = 10;

        [Tooltip("GameObject that gets cloned for spawning objects.")]
        public List<GameObject> BaseObjects;

        [Tooltip("How the base objects are chosen.")]
        public ObjectChoosingStrategy ChoosingStrategy = ObjectChoosingStrategy.Ordered;

        [Tooltip("Other objects that are added to the system.")]
        public List<RelativisticObject> InitialObjects;

        [SerializeField, Tooltip("Automatically spawns objects at load if set, otherwise spawns when SpawnBodies is called.")]
        private bool _spawnAtLoad = true;



        private void Start()
        {
            if (_spawnAtLoad)
            {
                SpawnBodies();
            }
        }



        [ContextMenu(nameof(SpawnBodies))]
        public void SpawnBodies()
        {
            var rs = GetComponent<RelativisticSystem>();
            foreach (var ro in SpawnBodies(rs.Metric, rs))
            {
                rs.AddBody(ro);
            }
        }



        internal List<RelativisticObject> SpawnBodies(in IMetric metric, RelativisticSystem system)
            => metric switch
            {
                Flat flat => SpawnFlatBodies(in flat, system),
                Kerr kerr => SpawnKerrBodies(in kerr, system),
                _ => throw new ArgumentException($"No strategy for metric of type {metric.GetType().FullName}")
            };



        private List<RelativisticObject> SpawnFlatBodies(in Flat metric, RelativisticSystem system)
        {
            return new List<RelativisticObject>(Count);
        }



        private List<RelativisticObject> SpawnKerrBodies(in Kerr metric, RelativisticSystem system)
        {
            var totalCount = Count + InitialObjects.Count;
            var relativisticObjects = new List<RelativisticObject>(totalCount);
            var maxAttempts = totalCount * MaxTrajectoryCreationAttemptsPerBody;
            var attempts = 0;
            var i = -1;

            while (relativisticObjects.Count < totalCount && attempts < maxAttempts)
            {
                attempts++;
                i++;

                RelativisticObject ro = null;
                if (i < InitialObjects.Count)
                {
                    ro = InitialObjects[i];
                    if (ro.TryGetComponent<InitialOrbit>(out _))
                    {
                        relativisticObjects.Add(ro);
                        continue;
                    }
                }
                else if (BaseObjects.Count <= 0)
                {
                    break;
                }

                var M = metric.Mass;
                var u = UnityEngine.Random.value;
                var r1 = 10.0 * M; var r2 = 40.0 * M;
                var r = Math.Cbrt(r1 * r1 * r1 + u * (r2 * r2 * r2 - r1 * r1 * r1));

                var lat = Math.Asin(UnityEngine.Random.Range(-1f, 1f));
                var psi = UnityEngine.Random.Range(0f, 2f * Mathf.PI);

                var orbitParams = new KerrInitialStateGenerator.OrbitInitParams
                {
                    BodyMass = M * Probability.Exponential(0.005),
                    RadiusR0 = r,
                    AzimuthRad = UnityEngine.Random.Range(0f, 2f * Mathf.PI),
                    LatitudeRad = lat,
                    InclinationRad = Math.Acos(Math.Cos(psi) * Math.Cos(lat)),
                    MovingSouth = Math.Sin(psi) < 0.0,
                    SpeedScale = UnityEngine.Random.Range(0.8f, 1.2f),
                    RadialSpeedOffset = UnityEngine.Random.Range(-0.3f, 0.3f) * Math.Sqrt(M / r),
                    StartTimeT = 0.0
                };

                if (!KerrInitialStateGenerator.TryCreateBoundInclinedState(in metric, in orbitParams, out _, out _))
                {
                    continue;
                }

                if (ro == null)
                {
                    var go = Instantiate(NextBaseObject(i));
                    if (!go.TryGetComponent(out ro))
                    {
                        ro = go.AddComponent<RelativisticObject>();
                    }
                }

                if (!ro.TryGetComponent<InitialOrbit>(out var orbit))
                {
                    orbit = ro.gameObject.AddComponent<InitialOrbit>();
                }

                orbit.SpeedScale = orbitParams.SpeedScale;
                orbit.RadialSpeedOffset = orbitParams.RadialSpeedOffset;
                orbit.Mass = orbitParams.BodyMass;
                orbit.DesiredInclinationRad = orbitParams.InclinationRad;
                orbit.MovingSouth = orbitParams.MovingSouth;

                var pos = KerrInitialStateGenerator.Position(metric, orbitParams.RadiusR0, orbitParams.LatitudeRad, orbitParams.AzimuthRad);
                ro.transform.localPosition = (float3)pos;
                relativisticObjects.Add(ro);
            }

            return relativisticObjects;
        }



        private GameObject NextBaseObject(int i) => ChoosingStrategy switch
        {
            ObjectChoosingStrategy.Random => BaseObjects[UnityEngine.Random.Range(0, BaseObjects.Count)],
            ObjectChoosingStrategy.Ordered or _ => BaseObjects[i % BaseObjects.Count],
        };
    }
}
