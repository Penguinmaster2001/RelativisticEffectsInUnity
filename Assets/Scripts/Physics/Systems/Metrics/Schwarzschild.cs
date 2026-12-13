
using System;
using UnityEngine;



// https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/equation/schwarzschild.rs
public class Schwarzschild : IMetric
{
    public float sRadius = 1.0f;



    public Matrix4x4 InverseMetric(Vector4 x)
    {
        var r = x[1];
        var theta = x[2];

        var f = 1.0f - sRadius / r;
        var r2 = r * r;
        var sin_theta = MathF.Sin(theta);
        var sin2 = sin_theta * sin_theta;

        // Each vector is a column, so this looks like the transpose
        return new(
            new(1.0f / f, 0.0f  , 0.0f      , 0.0f),
            new(0.0f    , -f    , 0.0f      , 0.0f),
            new(0.0f    , 0.0f  , -1.0f / r2, 0.0f),
            new(0.0f    , 0.0f  , 0.0f      , -1.0f / (r2 * sin2)));
    }



    public Vector4 MomentumDerivative(Vector4 x, Vector4 p)
    {
        throw new NotImplementedException();
    }
}
