
using System;
using System.Collections.Generic;
using UnityEngine;



public class BodySpawner : MonoBehaviour
{
    public int Num = 10;
    public GameObject BaseBody;

    public List<RelativisticBody> SpawnBodies(in IMetric metric, RelativisticSystem system)
        => metric switch
        {
            Flat flat => SpawnFlatBodies(in flat, system),
            Kerr kerr => SpawnKerrBodies(in kerr, system),
            _ => throw new ArgumentException($"No strategy for metric of type {metric.GetType().FullName}")
        };



    private List<RelativisticBody> SpawnFlatBodies(in Flat metric, RelativisticSystem system)
    {
        return new List<RelativisticBody>(Num);
    }



    public List<RelativisticBody> SpawnKerrBodies(in Kerr metric, RelativisticSystem system)
    {
        var bodies = new List<RelativisticBody>(Num);
        var attempts = 0;
        var maxAttempts = Num * 8;

        while (bodies.Count < Num && attempts < maxAttempts)
        {
            attempts++;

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

            if (!KerrInitialStateGenerator.TryCreateBoundInclinedState(in metric, in orbitParams, out _, out var reason))
            {
                // Debug.LogWarning($"{reason}\n{orbitParams}");
                continue;
            }

            var go = Instantiate(BaseBody);
            if (!go.TryGetComponent<RelativisticBody>(out var body))
            {
                body = go.AddComponent<RelativisticBody>();
            }

            if (!go.TryGetComponent<InitialOrbit>(out var orbit))
            {
                orbit = go.AddComponent<InitialOrbit>();
            }

            orbit.SpeedScale = orbitParams.SpeedScale;
            orbit.RadialSpeedOffset = orbitParams.RadialSpeedOffset;
            orbit.Mass = orbitParams.BodyMass;

            body.transform.localPosition = system.transform.worldToLocalMatrix
                * ((float)orbitParams.RadiusR0
                    * new Vector3(Mathf.Cos((float)orbitParams.AzimuthRad), 0.0f, Mathf.Sin((float)orbitParams.AzimuthRad)));

            bodies.Add(body);
        }

        return bodies;
    }
}
