
using System;
using Unity.Mathematics;



[Serializable]
public struct PhaseDerivatives
{
    public double4 dq;
    public double4 dp;
    public double dt;
    public double dtau;
}