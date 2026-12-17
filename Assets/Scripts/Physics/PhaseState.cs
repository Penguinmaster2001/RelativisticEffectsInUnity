
using System;
using Unity.Mathematics;



[Serializable]
public struct PhaseState
{
    public double4 q; // (t, x, y, z)
    public double4 p; // (p_t, p_x, p_y, p_z) covariant momentum
    public double t;   // global coordinate time / tracking parameter
    public double tau; // proper time accumulated by this body
    public double mass;
    public double dtaudt;
    public byte removed;


    public override readonly string ToString()
        => $"PhaseState(q: {q}, p: {p}, t: {t}, tau: {tau}, mass: {mass})";
}
