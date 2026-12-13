
using System;
using UnityEngine;



[Serializable]
public struct BodyState
{
    public Vector4 Momentum;
    public Vector4 Position;
    public float AffineParam;



    public BodyState(Vector4 momentum, Vector4 position, float properTime)
    {
        Momentum = momentum;
        Position = position;
        AffineParam = properTime;
    }
}

