
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using Unity.Mathematics;



public partial class RelativisticSystem : MonoBehaviour
{
    [Header("Burst Integration")]
    public bool UseBurstSolver = true;
    public IntegratorKind BurstIntegrator = IntegratorKind.ImplicitMidpoint;
    public int BurstMaxIterations = 8;
    public double BurstTolerance = 1e-8;

    private NativeArray<PhaseState> _burstInput;
    private NativeArray<PhaseState> _burstOutput;
    private NativeArray<BodyStepParams> _burstBodyParams;
    private NativeArray<double4> _burstExternalForces;
    private NativeArray<MassivePerturber> _burstPerturbers;
    private int _allocatedBodyCapacity;



    private void EnsureBurstBuffers(int bodyCount)
    {
        if (_allocatedBodyCapacity >= bodyCount && _burstInput.IsCreated && _burstOutput.IsCreated)
            return;

        DisposeBurstBuffers();

        int capacity = Mathf.Max(16, bodyCount);
        _burstInput = new NativeArray<PhaseState>(capacity, Allocator.Persistent);
        _burstOutput = new NativeArray<PhaseState>(capacity, Allocator.Persistent);
        _burstBodyParams = new NativeArray<BodyStepParams>(capacity, Allocator.Persistent);
        _burstExternalForces = new NativeArray<double4>(capacity, Allocator.Persistent);
        _allocatedBodyCapacity = capacity;
    }



    private void RebuildPerturberBuffer(List<RelativisticBody> bodies)
    {
        if (_burstPerturbers.IsCreated)
        {
            _burstPerturbers.Dispose();
        }

        // Collect only bodies with positive mass as perturbers
        int perturberCount = 0;
        for (int i = 0; i < bodies.Count; i++)
        {
            if (bodies[i].Trajectory.Current.mass > 0.0)
                perturberCount++;
        }

        _burstPerturbers = new NativeArray<MassivePerturber>(
            Mathf.Max(1, perturberCount),
            Allocator.TempJob);

        int idx = 0;
        for (int i = 0; i < bodies.Count; i++)
        {
            PhaseState st = bodies[i].Trajectory.Current;
            if (st.mass <= 0.0) continue;

            _burstPerturbers[idx++] = new MassivePerturber
            {
                BodyIndex = i,
                Pos = st.q.yzw,
                Mass = st.mass,
                MaxDistSq = 0.0 // Set e.g. 1e6 if you want an r^2 cutoff
            };
        }
    }



    private void DisposeBurstBuffers()
    {
        if (_burstInput.IsCreated) _burstInput.Dispose();
        if (_burstOutput.IsCreated) _burstOutput.Dispose();
        if (_burstBodyParams.IsCreated) _burstBodyParams.Dispose();
        if (_burstExternalForces.IsCreated) _burstExternalForces.Dispose();
        if (_burstPerturbers.IsCreated) _burstPerturbers.Dispose();
        _allocatedBodyCapacity = 0;
    }



    private void OnDestroy()
    {
        DisposeBurstBuffers();
    }



    private void StepAllBodiesBurst(double dt, int count)
    {
        EnsureBurstBuffers(count);
        RebuildPerturberBuffer(Bodies);

        double mass = 0.0;
        double spin = 0.0;
        if (CentralBody != null)
        {
            mass = CentralBody.Mass;
            spin = CentralBody.Spin;
        }

        for (int i = 0; i < count; i++)
        {
            PhaseState current = Bodies[i].Trajectory.Current;
            _burstInput[i] = current;

            // Example: flag controllable/player body if you have one
            byte hasForce = (ControllableBody != null && Bodies[i] == ControllableBody.GetComponent<RelativisticBody>())
                ? (byte)1
                : (byte)0;

            _burstBodyParams[i] = new BodyStepParams { HasNonconservativeForce = hasForce };
            _burstExternalForces[i] = double4.zero; // Populate thrust/steering vector here when wired up
        }

        // Slice arrays to active 'count' so capacity padding doesn't affect execution
        var job = new KerrKickDriftKickJob
        {
            Count = count,
            CentralMass = mass,
            CentralSpin = spin,
            Dt = dt,
            Integrator = BurstIntegrator,
            MaxIterations = BurstMaxIterations,
            Tolerance = BurstTolerance,
            Input = _burstInput,
            BodyParams = _burstBodyParams,
            ExternalForces = _burstExternalForces,
            Perturbers = _burstPerturbers,
            Output = _burstOutput
        };

        JobHandle handle = job.Schedule();
        handle.Complete();

        for (int i = 0; i < count; i++)
        {
            BodyStates[i] = _burstOutput[i];
        }

        if (_burstPerturbers.IsCreated)
        {
            _burstPerturbers.Dispose();
        }
    }
}
