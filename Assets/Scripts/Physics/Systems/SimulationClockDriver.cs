
using System;
using UnityEngine;



public class SimulationClockDriver
{
    public float BaseTimeScale = 15.0f;      // sim-time units per real second at 1x warp
    public float TimeWarp = 20.0f;            // player-controlled warp multiplier
    public float FixedCoordDt = 0.1f;       // fixed symplectic step in global coordinate t
    public float MaxTimeDilation = 50.0f;    // clamps u^0 so dtau/dt -> 0 won't freeze the frame
    public int MaxSubstepsPerFrame = 64;     // safety cap for Unity frame budget
    public bool TieToPlayerClock = false;     // toggle between player tau and global t

    public float GlobalCoordTime { get; private set; }
    private float _clockAccumulator;



    public void AdvanceFrame(float realDeltaTime, int playerIndex, PhaseState[] bodies, Action<float> stepAllBodies)
    {
        float targetStep = realDeltaTime * BaseTimeScale * TimeWarp;
        _clockAccumulator += targetStep;

        int steps = 0;
        while (_clockAccumulator >= 1e-6f && steps < MaxSubstepsPerFrame)
        {
            if (TieToPlayerClock)
            {
                float u0Player = bodies[playerIndex].p[0] / bodies[playerIndex].mass;
                float clampedU0 = Mathf.Clamp(u0Player, 1.0f, MaxTimeDilation);
                float dTauThisStep = FixedCoordDt / clampedU0;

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

        // Prevent runaway backlog if MaxSubstepsPerFrame was hit
        if (steps == MaxSubstepsPerFrame)
        {
            _clockAccumulator = 0.0f;
        }
    }
}
