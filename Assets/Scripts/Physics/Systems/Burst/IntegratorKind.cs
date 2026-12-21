namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Geodesics through spacetime have a Hamiltonian formulation, which means there are
    /// conserved values along the geodesic. Symplectic integrators have bounded error on that value
    /// meaning they are stable over long integration times and large time deltas, but are not necessarily more accurate
    /// in the short term.
    /// 
    /// Higher order methods are more accurate at a given time delta.
    /// </summary>
    public enum IntegratorKind : byte
    {
        /// <summary>
        /// Second order symplectic
        /// </summary>
        ImplicitMidpoint = 0,

        /// <summary>
        /// Fourth order symplectic. The kick-drift is second order so this has no
        /// accuracy advantage over <see cref="ImplicitMidpoint"/> but costs more compute per step.
        /// </summary>
        GaussLegendre4 = 1,

        /// <summary>
        /// First order forward Euler, not symplectic, unstable over long timescales.
        /// May be several times cheaper than other integrators.
        /// </summary>
        Euler = 2
    }
}
