
using UnityEngine;



public static class Probability
{
    public static float Exponential(float mean) => -Mathf.Log(Random.value) * mean;
}
