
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
        var bodies = new List<RelativisticBody>(Num);

        for (int i = 0; i < Num; i++)
        {
            // TODO
        }

        return bodies;
    }




    private List<RelativisticBody> SpawnKerrBodies(in Kerr metric)
    {
        var bodies = new List<RelativisticBody>(Num);

        for (int i = 0; i < Num; i++)
        {
            var orbitParams = new KerrInitialStateGenerator.OrbitInitParams()
            {
                BodyMass = metric.Mass * Probability.Exponential(0.005f),
                RadiusR0 = metric.Mass * UnityEngine.Random.Range(10.0f, 15.0f),
                InclinationRad = UnityEngine.Random.Range(0.0f, 2.0f * Mathf.PI),
                AzimuthRad = UnityEngine.Random.Range(0.0f, 2.0f * Mathf.PI),
                SpeedScale = UnityEngine.Random.Range(1.0f, 1.05f),
                RadialSpeedOffset = UnityEngine.Random.Range(-0.01f, 0.01f),
                StartTimeT = 0.0f,
            };

            if (!KerrInitialStateGenerator.TryCreateBoundInclinedState(in metric, in orbitParams, out var state, out var reason))
            {
                print($"{reason}\n{orbitParams}");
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
