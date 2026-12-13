
using System;
using UnityEngine;



[Serializable]
public struct BodyDerivatives
{
    public Vector4 Momentum;
    public Vector4 Position;



    public BodyDerivatives(Vector4 momentum, Vector4 position)
    {
        Momentum = momentum;
        Position = position;
    }
}
