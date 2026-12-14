
using System;



public class SimulationClockDriver
{
    public double BaseTimeScale = 10.0;
    public double TimeWarp = 5000.0;
    public double FixedCoordDt = 5.0;
    public double MaxTimeDilation = 50.0;
    public int MaxSubstepsPerFrame = 128;
    public bool TieToPlayerClock = false;

    public double GlobalCoordTime { get; private set; }
    private double _clockAccumulator;



    public void AdvanceFrame(double realDeltaTime, int playerIndex, PhaseState[] bodies, Action<double> stepAllBodies)
    {
        var targetStep = realDeltaTime * BaseTimeScale * TimeWarp;
        _clockAccumulator += targetStep;

        var steps = 0;
        while (_clockAccumulator >= 1e-9 && steps < MaxSubstepsPerFrame)
        {
            if (TieToPlayerClock && bodies != null && playerIndex >= 0 && playerIndex < bodies.Length)
            {
                var player = bodies[playerIndex];
                var u0Player = player.mass > 1e-9 ? player.p.x / player.mass : 1.0;
                var clampedU0 = Math.Clamp(u0Player, 1.0, MaxTimeDilation);
                var dTauThisStep = FixedCoordDt / clampedU0;

                if (_clockAccumulator < dTauThisStep) break;

                stepAllBodies(FixedCoordDt);
                GlobalCoordTime += FixedCoordDt;
                _clockAccumulator -= dTauThisStep;
            }
            else
            {
                if (_clockAccumulator < FixedCoordDt) break;

                stepAllBodies(FixedCoordDt);
                GlobalCoordTime += FixedCoordDt;
                _clockAccumulator -= FixedCoordDt;
            }

            steps++;
        }

        if (steps == MaxSubstepsPerFrame)
        {
            _clockAccumulator = 0.0;
        }
    }
}
