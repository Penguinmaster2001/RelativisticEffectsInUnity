
using Unity.Mathematics;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Mostly plus.
    /// </summary>
    public interface IMetric
    {
        /// <summary>
        /// Calculates both the Covariant and Contravariant metric tensors. In Kerr-Schild coordinates this saves
        /// some duplicated work.
        /// </summary>
        (double4x4 gCov, double4x4 gInv) FullMetric(double4 x) => (Covariant(x), Contravariant(x));

        /// <summary>
        /// Metric tensor.
        /// </summary>
        double4x4 Covariant(double4 x);

        /// <summary>
        /// Inverse metric tensor.
        /// </summary>
        double4x4 Contravariant(double4 x);

        /// <summary>
        /// Calculates partials of the Hamiltonian wrt each coordinate.
        /// </summary>
        double4 MomentumDerivative(double4 x, double4 p);
    }
}
