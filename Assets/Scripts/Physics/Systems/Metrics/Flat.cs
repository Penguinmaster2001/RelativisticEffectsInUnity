
using Unity.Mathematics;

namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Flat Minkowski spacetime in rectangular coordinates
    /// g_uv = diag[-1,  1,  1,  1]
    /// g^uv = diag[ 1, -1, -1, -1]
    /// </summary>
    public class Flat : IMetric
    {
        public double4x4 Metric(double4 x)
            => new(
                new(-1.0f, 0.0f, 0.0f, 0.0f),
                new( 0.0f, 1.0f, 0.0f, 0.0f),
                new( 0.0f, 0.0f, 1.0f, 0.0f),
                new( 0.0f, 0.0f, 0.0f, 1.0f));



        public double4x4 InverseMetric(double4 x) => Metric(x);



        public double4 MomentumDerivative(double4 x, double4 p) => double4.zero;
    }
}
