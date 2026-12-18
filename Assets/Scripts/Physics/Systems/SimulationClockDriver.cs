
using System;
using Unity.Mathematics;
using UnityEngine;



public class SimulationClockDriver : MonoBehaviour
{
    public double BaseTimeScale = 10.0;
    public double TimeWarp = 10.0;
    public double FixedCoordDtRealtime = 0.1;
    public double MaxFixedCoordDt = 10.0;
    public double MaxCoordDtTimeWarp = 100.0;
    public double MaxTimeDilation = 50.0;
    public int MaxSubstepsPerFrame = 128;
    public double FrameStepTimeBudget = 0.5 / 60.0;
    public bool TieToPlayerClock = true;

    public double GlobalCoordTime { get; private set; }
    private double _clockAccumulator;



    public void AdvanceFrame(double realDeltaTime, int playerIndex, PhaseState[] bodies, Action<double> stepAllBodies)
    {
        _clockAccumulator += realDeltaTime * BaseTimeScale * TimeWarp;

        var fixedCoordDt = math.clamp(math.lerp(FixedCoordDtRealtime, MaxFixedCoordDt, TimeWarp / MaxCoordDtTimeWarp), 0.0, 1.0);

        var steps = 0;
        var start = Time.realtimeSinceStartupAsDouble;
        while (steps < MaxSubstepsPerFrame && Time.realtimeSinceStartupAsDouble - start < FrameStepTimeBudget)
        {
            var rate = 1.0;
            if (TieToPlayerClock
                && bodies != null
                && playerIndex >= 0
                && playerIndex < bodies.Length
                && bodies[playerIndex].removed == 0
                && bodies[playerIndex].dtaudt > 0.0)
            {
                rate = Math.Max(bodies[playerIndex].dtaudt, 1.0 / MaxTimeDilation);
            }

            var cost = fixedCoordDt * rate;
            if (_clockAccumulator < cost) break;

            stepAllBodies(fixedCoordDt);
            GlobalCoordTime += fixedCoordDt;
            _clockAccumulator -= cost;
            steps++;
        }

        if (steps == MaxSubstepsPerFrame || Time.realtimeSinceStartupAsDouble - start >= FrameStepTimeBudget)
        {
            Debug.LogWarning($"Sim can't keep up! ({_clockAccumulator} seconds behind this frame!)");

            _clockAccumulator = 0.0;
        }
    }
}
