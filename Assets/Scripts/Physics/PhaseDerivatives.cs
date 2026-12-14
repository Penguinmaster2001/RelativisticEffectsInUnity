
using System;
using UnityEngine;



[Serializable]
public struct PhaseDerivatives
{
    public Vector4 dq;
    public Vector4 dp;
    public float dt;
    public float dtau;
}