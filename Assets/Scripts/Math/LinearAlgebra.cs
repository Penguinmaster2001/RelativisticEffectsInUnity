
using Unity.Mathematics;
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    public static class LinearAlgebra
    {
        public static Matrix4x4 Tensor(this Vector4 v, Vector4 u)
        {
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
    }
}
