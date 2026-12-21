
using System;
using Unity.Mathematics;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    public class SimulationClockDriver : MonoBehaviour
    {
        [Tooltip("d coordinate time / d real time at TimeWarp = 1, negative values reverse motion.")]
        public double BaseTimeScale = 10.0;

        [Tooltip("Time scale on top of BaseTimeScale. Use this for speeding up or slowing down time while playing. Negative values reverse motion, zero pauses the simulation.")]
        public double TimeWarp = 1.0;

        [Min(0), Tooltip("Timestep when TimeWarp = 1.0")]
        public double FixedCoordDtRealtime = 0.1;

        [Min(0), Tooltip("Timestep when TimeWarp = MaxCoordDtTimeWarp")]
        public double MaxFixedCoordDt = 10.0;

        [Min(0), Tooltip("Scale for the slope of CoordDt, does not limit TimeWarp")]
        public double MaxCoordDtTimeWarp = 100.0;

        [Min(0), Tooltip("Maximum time dilation for bodies. Time dilation can become large when the time sync body is near an event horizon or moving extremely fast.")]
        public double MaxTimeDilation = 50.0;

        [Min(0), Tooltip("Max time spent on physics per frame.")]
        public double FrameStepTimeBudget = 0.5 / 60.0;

        [Tooltip("If the coord time should be updated in sync with the sync object's proper time")]
        public bool SyncTime = true;

        public double GlobalCoordTime { get; private set; }
        private double _clockAccumulator;



        internal void AdvanceFrame(double realDeltaTime, int timeSyncIndex, PhaseState[] bodies, Action<double> stepAllBodies)
        {
            _clockAccumulator += realDeltaTime * BaseTimeScale * TimeWarp;

            var fixedCoordDt = math.lerp(FixedCoordDtRealtime, MaxFixedCoordDt, math.clamp((TimeWarp - 1.0) / (MaxCoordDtTimeWarp - 1.0), 0.0, 1.0));

            var start = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - start < FrameStepTimeBudget)
            {
                var rate = 1.0;
                if (SyncTime
                    && bodies != null
                    && timeSyncIndex >= 0
                    && timeSyncIndex < bodies.Length
                    && bodies[timeSyncIndex].removed == 0
                    && bodies[timeSyncIndex].dtaudt > 0.0)
                {
                    rate = Math.Max(bodies[timeSyncIndex].dtaudt, 1.0 / MaxTimeDilation);
                }

                var cost = fixedCoordDt * rate;
                if (_clockAccumulator < cost) break;

                stepAllBodies(fixedCoordDt);
                GlobalCoordTime += fixedCoordDt;
                _clockAccumulator -= cost;
            }

            if (Time.realtimeSinceStartupAsDouble - start > FrameStepTimeBudget)
            {
                Debug.LogWarning($"Sim can't keep up! ({_clockAccumulator} seconds behind this frame!)");
                _clockAccumulator = 0.0;
            }
        }
    }
}
