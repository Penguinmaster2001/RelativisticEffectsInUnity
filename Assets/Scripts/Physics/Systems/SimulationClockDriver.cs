
using System;
using UnityEngine;



public class SimulationClockDriver
{
    public double BaseTimeScale = 10.0;
    public double TimeWarp = 10.0;
    public double FixedCoordDt = 0.5;
    public double MaxTimeDilation = 50.0;
    public int MaxSubstepsPerFrame = 128;
    public bool TieToPlayerClock = true;

    public double GlobalCoordTime { get; private set; }
    private double _clockAccumulator;



    public void AdvanceFrame(double realDeltaTime, int playerIndex, PhaseState[] bodies, Action<double> stepAllBodies)
    {
        _clockAccumulator += realDeltaTime * BaseTimeScale * TimeWarp;

        var steps = 0;
        while (steps < MaxSubstepsPerFrame)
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
                Debug.Log($"Tie to player clock. Rate: {rate}");
            }

            var cost = FixedCoordDt * rate;
            if (_clockAccumulator < cost) break;

            stepAllBodies(FixedCoordDt);
            GlobalCoordTime += FixedCoordDt;
            _clockAccumulator -= cost;
            steps++;
        }

        if (steps == MaxSubstepsPerFrame)
        {
            _clockAccumulator = 0.0;
        }
    }
}
