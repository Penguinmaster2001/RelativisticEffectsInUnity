
using UnityEngine;



/// <summary>
/// Flat Minkowski spacetime in rectangular coordinates
/// g_uv = diag[-1,  1,  1,  1]
/// g^uv = diag[ 1, -1, -1, -1]
/// </summary>
public class Flat : IMetric
{
    public Matrix4x4 Metric(Vector4 x)
        => new(
            new(-1.0f, 0.0f, 0.0f, 0.0f),
            new( 0.0f, 1.0f, 0.0f, 0.0f),
            new( 0.0f, 0.0f, 1.0f, 0.0f),
            new( 0.0f, 0.0f, 0.0f, 1.0f));



    public Matrix4x4 InverseMetric(Vector4 x) => Metric(x);



    public Vector4 MomentumDerivative(Vector4 x, Vector4 p) => Vector4.zero;
}
