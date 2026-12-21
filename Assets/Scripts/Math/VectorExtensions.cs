
using Unity.Mathematics;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    public static class VectorExtensions
    {
        public static Vector3 Space(this Vector4 v)
            => new(v[1], v[2], v[3]);



        public static double3 Space(this double4 v)
            => new(v[1], v[2], v[3]);



        public static Vector3 SpaceF(this double4 v)
            => new((float)v[1], (float)v[2], (float)v[3]);


    
        public static double4 ToDouble4(this Vector3 v, double t = 0.0)
            => new(t, v.x, v.y, v.z);


    
        public static double3 ToDouble3(this Vector3 v)
            => new(v.x, v.y, v.z);
    }
}
