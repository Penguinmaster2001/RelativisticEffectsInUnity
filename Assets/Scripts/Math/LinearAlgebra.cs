
using Unity.Mathematics;
using UnityEngine;



public static class LinearAlgebra
{
    public static Matrix4x4 Tensor(this Vector4 v, Vector4 u)
    {
        // I don't know if this is the transpose or not tbh
        // This is only used in the Kerr metric where a vector is tensored with itself so
        // it doesn't matter.
        return new(
            new(v[0]*u[0], v[0]*u[1], v[0]*u[2], v[0]*u[3]),
            new(v[1]*u[0], v[1]*u[1], v[1]*u[2], v[1]*u[3]),
            new(v[2]*u[0], v[2]*u[1], v[2]*u[2], v[2]*u[3]),
            new(v[3]*u[0], v[3]*u[1], v[3]*u[2], v[3]*u[3]));
    }



    public static Vector3 Space(this Vector4 v)
        => new(v[1], v[2], v[3]);



    public static double3 Space(this double4 v)
        => new(v[1], v[2], v[3]);



    public static Vector3 SpaceF(this double4 v)
        => new((float)v[1], (float)v[2], (float)v[3]);


    
    public static double4 ToDouble4(this Vector3 v, double t = 0.0)
        => new(t, v.x, v.y, v.z);



    public static Matrix4x4 Subtract(this Matrix4x4 m, Matrix4x4 n)
        => new(
            m.GetColumn(0) - n.GetColumn(0),
            m.GetColumn(1) - n.GetColumn(1),
            m.GetColumn(2) - n.GetColumn(2),
            m.GetColumn(3) - n.GetColumn(3));



    public static Matrix4x4 Add(this Matrix4x4 m, Matrix4x4 n)
        => new(
            m.GetColumn(0) + n.GetColumn(0),
            m.GetColumn(1) + n.GetColumn(1),
            m.GetColumn(2) + n.GetColumn(2),
            m.GetColumn(3) + n.GetColumn(3));



    public static Matrix4x4 MinkowskiMetric
        => new(
            new(-1.0f, 0.0f, 0.0f, 0.0f),
            new( 0.0f, 1.0f, 0.0f, 0.0f),
            new( 0.0f, 0.0f, 1.0f, 0.0f),
            new( 0.0f, 0.0f, 0.0f, 1.0f));
}
