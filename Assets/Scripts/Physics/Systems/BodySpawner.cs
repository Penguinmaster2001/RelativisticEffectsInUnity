
using System;
using System.Collections.Generic;
using UnityEngine;



public class BodySpawner : MonoBehaviour
{
    public int Num = 10;
    public GameObject BaseBody;

    public List<RelativisticBody> SpawnBodies(in IMetric metric)
        => metric switch
        {
            Flat flat => SpawnFlatBodies(in flat),
            Kerr kerr => SpawnKerrBodies(in kerr),
            _ => throw new ArgumentException($"No strategy for metric of type {metric.GetType().FullName}")
        };



    private List<RelativisticBody> SpawnFlatBodies(in Flat metric)
    {
        return new List<RelativisticBody>(Num);
    }



    public List<RelativisticBody> SpawnKerrBodies(in Kerr metric)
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
                RadiusR0 = metric.Mass * UnityEngine.Random.Range(15.0f, 40.0f),
                InclinationRad = UnityEngine.Random.Range(0.0f, Mathf.PI * 0.5f),
                AzimuthRad = UnityEngine.Random.Range(0.0f, 2.0f * Mathf.PI),
                SpeedScale = 1.0, //UnityEngine.Random.Range(0.8f, 0.9f),
                RadialSpeedOffset = UnityEngine.Random.Range(-0.005f, 0.005f),
                StartTimeT = 0.0
            };

            if (!KerrInitialStateGenerator.TryCreateBoundInclinedState(in metric, in orbitParams, out var state, out var reason))
            {
                Debug.LogWarning($"{reason}\n{orbitParams}");
                continue;
            }

            var go = Instantiate(BaseBody);
            if (!go.TryGetComponent<RelativisticBody>(out var body))
            {
                body = go.AddComponent<RelativisticBody>();
            }

            body.PushState(state);
            bodies.Add(body);
        }

        return bodies;
    }
}
