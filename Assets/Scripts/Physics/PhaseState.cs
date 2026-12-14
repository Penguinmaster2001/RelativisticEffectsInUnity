
using System;
using UnityEngine;



[Serializable]
public struct PhaseState
{
    public Vector4 q; // (t, x, y, z)
    public Vector4 p; // (p_t, p_x, p_y, p_z) covariant momentum
    public float t;   // global coordinate time / tracking parameter
    public float tau; // proper time accumulated by this body
    public float mass;
}

