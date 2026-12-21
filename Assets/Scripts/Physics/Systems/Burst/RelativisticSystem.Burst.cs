
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    public partial class RelativisticSystem : MonoBehaviour
    {
        [Header("Burst Integration")]
        public IntegratorKind BurstIntegrator = IntegratorKind.ImplicitMidpoint;
        public int BurstMaxIterations = 8;
        public double BurstTolerance = 1e-8;
        public double SofteningLength = 0.5;

        [Header("Perturbations")]
        [SerializeField, Tooltip("Max distance between objects for perturbations. Does not respect the metric."), Min(0)]
        private double _perturbationCutoffRadius = 250.0;
        [SerializeField, Tooltip("Objects with mass below this value do not produce perturbations."), Min(0)]
        private double _massCutoff = 0.01;

        private NativeArray<PhaseState> _states;
        private NativeArray<double4> _externalForces;
        private NativeArray<PhaseState> _trajectoryState;
        private NativeArray<double4> _trajectoryForces;



        private void EnsureBuffers(int count)
        {
            if (!_states.IsCreated || _states.Length < count)
            {
                if (_states.IsCreated) _states.Dispose();
                _states = new NativeArray<PhaseState>(Mathf.Max(16, count), Allocator.Persistent);
            }

            if (!_externalForces.IsCreated || _externalForces.Length < count)
            {
                if (_externalForces.IsCreated) _externalForces.Dispose();
                _externalForces = new NativeArray<double4>(Mathf.Max(16, count), Allocator.Persistent);
            }
        }



        private KerrKickDriftKickJob CreateJob(
            double dt,
            int count,
            NativeArray<PhaseState> states,
            NativeArray<double4> externalForces)
            => new()
            {
                Count = count,
                CentralMass = _centralBody != null ? _centralBody.Mass : 0.0,
                CentralSpin = _centralBody != null ? _centralBody.Spin : 0.0,
                Dt = dt,
                Integrator = BurstIntegrator,
                MaxIterations = BurstMaxIterations,
                Tolerance = BurstTolerance,
                CutoffSq = _perturbationCutoffRadius > 0.0
                    ? _perturbationCutoffRadius * _perturbationCutoffRadius : 0.0,
                SofteningSq = SofteningLength * SofteningLength,
                MassCutoff = _massCutoff > 0.0 ? _massCutoff : 1e12,
                ExternalForces = externalForces,
                States = states
            };



        private void StepAllBodiesBurst(double dt, int count)
        {
            EnsureBuffers(count);
            for (int i = 0; i < _bodies.Count; i++)
            {
                _externalForces[i] = _bodies[i].ExternalForce;
            }
            NativeArray<PhaseState>.Copy(_bodyStates, _states, count);

            CreateJob(dt, count, _states, _externalForces).Run();

            NativeArray<PhaseState>.Copy(_states, _bodyStates, count);
        }



        private PhaseState[] StepBodyTrajectoryBurst(double dt, int id, int len)
        {
            if (!_trajectoryState.IsCreated || _trajectoryState.Length < 1)
            {
                if (_trajectoryState.IsCreated) _trajectoryState.Dispose();
                _trajectoryState = new NativeArray<PhaseState>(1, Allocator.Persistent);
            }

            if (!_trajectoryForces.IsCreated || _trajectoryForces.Length < 1)
            {
                if (_trajectoryForces.IsCreated) _trajectoryForces.Dispose();
                _trajectoryForces = new NativeArray<double4>(1, Allocator.Persistent);
            }

            NativeArray<PhaseState>.Copy(new PhaseState[] { _bodyStates[id] }, _trajectoryState, 1);

            var states = new PhaseState[len];
            var outState = new PhaseState[1];
            for (int i = 0; i < len; i++)
            {
                CreateJob(dt, 1, _trajectoryState, _trajectoryForces).Run();

                NativeArray<PhaseState>.Copy(_trajectoryState, outState);

                states[i] = outState[0];
            }

            return states;
        }



        private void OnDestroy() => DisposeBurstBuffers();


        private void DisposeBurstBuffers()
        {
            if (_states.IsCreated) _states.Dispose();
            if (_externalForces.IsCreated) _externalForces.Dispose();
            if (_trajectoryState.IsCreated) _trajectoryState.Dispose();
            if (_trajectoryForces.IsCreated) _trajectoryForces.Dispose();
        }
    }
}
