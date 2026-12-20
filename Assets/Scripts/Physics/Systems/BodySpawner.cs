
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Adds <see cref="RelativisticBodies"/> to a <see cref="RelativisticSystem"/> at scene load.
    /// </summary>
    public class BodySpawner : MonoBehaviour
    {
        public int MaxTrajectoryCreationAttemptsPerBody = 8;
        public int Num = 10;
        public GameObject BaseBody;
        public List<RelativisticObject> InitialObjects;



        internal List<RelativisticObject> SpawnBodies(in IMetric metric, RelativisticSystem system)
            => metric switch
            {
                Flat flat => SpawnFlatBodies(in flat, system),
                Kerr kerr => SpawnKerrBodies(in kerr, system),
                _ => throw new ArgumentException($"No strategy for metric of type {metric.GetType().FullName}")
            };



        private List<RelativisticObject> SpawnFlatBodies(in Flat metric, RelativisticSystem system)
        {
            return new List<RelativisticObject>(Num);
        }



        private List<RelativisticObject> SpawnKerrBodies(in Kerr metric, RelativisticSystem system)
        {
            var relativisticObjects = new List<RelativisticObject>(Num + InitialObjects.Count);
            var maxAttempts = Num * MaxTrajectoryCreationAttemptsPerBody;
            var attempts = 0;
            var i = -1;

            while (relativisticObjects.Count < Num && attempts < maxAttempts)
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

                var orbitParams = new KerrInitialStateGenerator.OrbitInitParams
                {
                    BodyMass = metric.Mass * Probability.Exponential(0.005),
                    RadiusR0 = metric.Mass * UnityEngine.Random.Range(10.0f, 40.0f),
                    InclinationRad = UnityEngine.Random.Range(0.0f, 2.0f * Mathf.PI),
                    AzimuthRad = UnityEngine.Random.Range(0.0f, 2.0f * Mathf.PI),
                    SpeedScale = UnityEngine.Random.Range(0.8f, 1.2f),
                    RadialSpeedOffset = UnityEngine.Random.Range(-0.5f, 0.5f),
                    StartTimeT = 0.0
                };

                if (!KerrInitialStateGenerator.TryCreateBoundInclinedState(in metric, in orbitParams, out _, out _))
                {
                    continue;
                }

                if (ro == null)
                {
                    var go = Instantiate(BaseBody);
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

                ro.transform.localPosition = system.transform.worldToLocalMatrix
                    * ((float)orbitParams.RadiusR0
                        * new Vector3(Mathf.Cos((float)orbitParams.AzimuthRad), 0.0f, Mathf.Sin((float)orbitParams.AzimuthRad)));

                relativisticObjects.Add(ro);
            }

            return relativisticObjects;
        }
    }
}
