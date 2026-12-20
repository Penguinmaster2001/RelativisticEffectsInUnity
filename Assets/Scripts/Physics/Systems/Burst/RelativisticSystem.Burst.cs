
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using Unity.Mathematics;

namespace RelativisticEffectsInUnity
{
    public partial class RelativisticSystem : MonoBehaviour
    {
        [Header("Burst Integration")]
        public bool UseBurstSolver = true;
        public IntegratorKind BurstIntegrator = IntegratorKind.ImplicitMidpoint;
        public int BurstMaxIterations = 8;
        public double BurstTolerance = 1e-8;
        public double SofteningLength = 0.5;

        [Header("Perturbations")]
        public double PerturbationCutoffRadius = 250.0;

        private NativeArray<PhaseState> _states;
        private NativeArray<double4> _externalForces;
        private NativeArray<PhaseState> _trajectoryState;
        private NativeArray<double4> _trajectoryForces;



        private void EnsureBuffers(int count)
        {
            if (!_states.IsCreated || _states.Length < count)
            {
                _states.Dispose();
                _states = new NativeArray<PhaseState>(Mathf.Max(16, count), Allocator.Persistent);
            }

            if (!_externalForces.IsCreated || _externalForces.Length < count)
            {
                _externalForces.Dispose();
                _externalForces = new NativeArray<double4>(Mathf.Max(16, count), Allocator.Persistent);
            }
        }



        private void StepAllBodiesBurst(double dt, int count)
        {
            EnsureBuffers(count);
            for (int i = 0; i < _bodies.Count; i++)
            {
                _externalForces[i] = _bodies[i].ExternalForce;
            }
            NativeArray<PhaseState>.Copy(_bodyStates, _states, count);

            new KerrKickDriftKickJob
            {
                Count = count,
                CentralMass = _centralBody != null ? _centralBody.Mass : 0.0,
                CentralSpin = _centralBody != null ? _centralBody.Spin : 0.0,
                Dt = dt,
                Integrator = BurstIntegrator,
                MaxIterations = BurstMaxIterations,
                Tolerance = BurstTolerance,
                CutoffSq = PerturbationCutoffRadius > 0.0
                    ? PerturbationCutoffRadius * PerturbationCutoffRadius : 0.0,
                SofteningSq = SofteningLength * SofteningLength,
                MassCutoff = 10.0,
                ExternalForces = _externalForces,
                States = _states
            }.Schedule().Complete();

            NativeArray<PhaseState>.Copy(_states, _bodyStates, count);
        }



        private PhaseState[] StepBodyTrajectoryBurst(double dt, int id, int len)
        {
            if (!_trajectoryState.IsCreated || _states.Length < 1)
            {
                _trajectoryState.Dispose();
                _trajectoryState = new NativeArray<PhaseState>(1, Allocator.Persistent);
            }

            if (!_trajectoryForces.IsCreated || _trajectoryForces.Length < 1)
            {
                _trajectoryForces.Dispose();
                _trajectoryForces = new NativeArray<double4>(1, Allocator.Persistent);
            }

            NativeArray<PhaseState>.Copy(new PhaseState[] { _bodyStates[id] }, _trajectoryState, 1);

            var states = new PhaseState[len];
            var outState = new PhaseState[1];
            for (int i = 0; i < len; i++)
            {
                new KerrKickDriftKickJob
                {
                    Count = 1,
                    CentralMass = _centralBody != null ? _centralBody.Mass : 0.0,
                    CentralSpin = _centralBody != null ? _centralBody.Spin : 0.0,
                    Dt = dt,
                    Integrator = BurstIntegrator,
                    MaxIterations = BurstMaxIterations,
                    Tolerance = BurstTolerance,
                    CutoffSq = PerturbationCutoffRadius > 0.0
                        ? PerturbationCutoffRadius * PerturbationCutoffRadius : 0.0,
                    SofteningSq = SofteningLength * SofteningLength,
                    MassCutoff = 10.0,
                    ExternalForces = _trajectoryForces,
                    States = _trajectoryState
                }.Schedule().Complete();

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
