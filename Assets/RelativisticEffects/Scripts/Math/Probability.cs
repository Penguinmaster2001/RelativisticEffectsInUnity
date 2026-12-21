
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    public static class Probability
    {
        public static float Exponential(float mean) => -Mathf.Log(Random.value) * mean;
        public static double Exponential(double mean) => -Mathf.Log(Random.value) * mean;
    }
}
