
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
    public double SofteningLength = 0.5;

    [Header("Player & Perturbations")]
    public PlayerThrustController PlayerThrust;
    public double PerturbationCutoffRadius = 250.0;

    private NativeArray<PhaseState> _states;



    private void StepAllBodiesBurst(double dt, int count)
    {
        if (!_states.IsCreated || _states.Length < count)
        {
            DisposeBurstBuffers();
            _states = new NativeArray<PhaseState>(Mathf.Max(16, count), Allocator.Persistent);
        }
        NativeArray<PhaseState>.Copy(BodyStates, _states, count);

        new KerrKickDriftKickJob
        {
            Count = count,
            CentralMass = CentralBody != null ? CentralBody.Mass : 0.0,
            CentralSpin = CentralBody != null ? CentralBody.Spin : 0.0,
            Dt = dt,
            Integrator = BurstIntegrator,
            MaxIterations = BurstMaxIterations,
            Tolerance = BurstTolerance,
            CutoffSq = PerturbationCutoffRadius > 0.0
                ? PerturbationCutoffRadius * PerturbationCutoffRadius : 0.0,
            SofteningSq = SofteningLength * SofteningLength,
            MassCutoff = 10.0,
            PlayerIndex = PlayerThrust != null ? Bodies.IndexOf(PlayerThrust.Body) : -1,
            PlayerForce = PlayerThrust != null ? PlayerThrust.GetExternalForce4() : double4.zero,
            States = _states
        }.Schedule().Complete();

        NativeArray<PhaseState>.Copy(_states, BodyStates, count);
    }



    private void DisposeBurstBuffers() { if (_states.IsCreated) _states.Dispose(); }
    private void OnDestroy() => DisposeBurstBuffers();
}
