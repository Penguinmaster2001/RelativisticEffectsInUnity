
using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;



public class IntegratorErrorBenchmark : MonoBehaviour
{
    [Header("Kerr Parameters")]
    public double CentralMass = 1.0;
    public double CentralSpin = 0.9;

    [Header("Initial Test State (q = [t, x, y, z], p = [pt, px, py, pz])")]
    public double BodyMass = 1.0;
    public double4 InitialQ = new(0.0, 12.0, 0.0, 0.0);
    public double4 InitialP = new(-0.96, 0.0, 0.31, 0.0);

    [Header("Sweep Settings")]
    public double TargetCoordTime = 50.0;
    public double ReferenceDt = 0.005;
    public double[] StepSizesToTest = { 0.02, 0.05, 0.1, 0.25, 0.5, 1.0 };
    public int MaxIterations = 12;
    public double Tolerance = 1e-10;



    [ContextMenu("Run Midpoint vs GL4 Sweep")]
    public void RunSweep()
    {
        var initial = new PhaseState
        {
            q = InitialQ,
            p = InitialP,
            mass = BodyMass
        };

        // 1. Reference trajectory using GL4 at a tiny step size
        var refResult = SimulateToTime(
            initial,
            IntegratorKind.GaussLegendre4,
            ReferenceDt,
            TargetCoordTime,
            MaxIterations,
            1e-12);

        var sb = new StringBuilder();
        sb.AppendLine("Integrator,Dt,Steps,ElapsedMs,PosErr,MaxPtDrift,MaxLzDrift");

        var integrators = new[] { IntegratorKind.ImplicitMidpoint, IntegratorKind.GaussLegendre4, IntegratorKind.Euler };

        foreach (var kind in integrators)
        {
            foreach (double dt in StepSizesToTest)
            {
                if (dt <= 0.0 || dt > TargetCoordTime)
                    continue;

                var run = SimulateToTime(
                    initial,
                    kind,
                    dt,
                    TargetCoordTime,
                    MaxIterations,
                    Tolerance);

                double posErr = math.length(run.FinalState.q.yzw - refResult.FinalState.q.yzw);

                sb.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0},{1:G6},{2},{3:F3},{4:E6},{5:E6},{6:E6}",
                    kind,
                    dt,
                    run.Steps,
                    run.ElapsedMs,
                    posErr,
                    run.MaxPtDrift,
                    run.MaxLzDrift));
            }
        }

        UnityEngine.Debug.Log($"Reference (GL4, dt={ReferenceDt}) final q={refResult.FinalState.q}\n" + sb);
    }



    private struct SimSummary
    {
        public PhaseState FinalState;
        public int Steps;
        public double ElapsedMs;
        public double MaxPtDrift;
        public double MaxLzDrift;
    }



    private SimSummary SimulateToTime(
        PhaseState startState,
        IntegratorKind kind,
        double dt,
        double targetTime,
        int maxIter,
        double tol)
    {
        // int steps = Math.Max(1, (int)Math.Round(targetTime / dt));
        // double actualDt = targetTime / steps;

        // var inputArr = new NativeArray<PhaseState>(1, Allocator.TempJob);
        // var outputArr = new NativeArray<PhaseState>(1, Allocator.TempJob);
        // var emptyParams = new NativeArray<BodyStepParams>(1, Allocator.TempJob);
        // var emptyForces = new NativeArray<double4>(1, Allocator.TempJob);
        // var emptyPert = new NativeArray<MassivePerturber>(0, Allocator.TempJob);

        // emptyParams[0] = default;
        // emptyForces[0] = double4.zero;

        // PhaseState current = startState;
        // double pt0 = current.p.x;
        // double lz0 = ComputeLz(current.q, current.p);
        // double maxPtDrift = 0.0;
        // double maxLzDrift = 0.0;

        // var sw = Stopwatch.StartNew();

        // try
        // {
        //     for (int s = 0; s < steps; s++)
        //     {
        //         inputArr[0] = current;

        //         var job = new KerrKickDriftKickJob
        //         {
        //             Count = 1,
        //             CentralMass = CentralMass,
        //             CentralSpin = CentralSpin,
        //             Dt = actualDt,
        //             Integrator = kind,
        //             MaxIterations = maxIter,
        //             Tolerance = tol,
        //             Input = inputArr,
        //             BodyParams = emptyParams,
        //             ExternalForces = emptyForces,
        //             Perturbers = emptyPert,
        //             Output = outputArr
        //         };

        //         job.Schedule().Complete();
        //         current = outputArr[0];

        //         double ptDrift = Math.Abs(current.p.x - pt0);
        //         double lzDrift = Math.Abs(ComputeLz(current.q, current.p) - lz0);
        //         if (ptDrift > maxPtDrift) maxPtDrift = ptDrift;
        //         if (lzDrift > maxLzDrift) maxLzDrift = lzDrift;
        //     }
        // }
        // finally
        // {
        //     sw.Stop();
        //     inputArr.Dispose();
        //     outputArr.Dispose();
        //     emptyParams.Dispose();
        //     emptyForces.Dispose();
        //     emptyPert.Dispose();
        // }

        // return new SimSummary
        // {
        //     FinalState = current,
        //     Steps = steps,
        //     ElapsedMs = sw.Elapsed.TotalMilliseconds,
        //     MaxPtDrift = maxPtDrift,
        //     MaxLzDrift = maxLzDrift
        // };

        return new();
    }



    private static double ComputeLz(double4 q, double4 p)
    {
        // Spatial angular momentum z-component in Cartesian coordinates
        return q.y * p.z - q.z * p.y;
    }
}
