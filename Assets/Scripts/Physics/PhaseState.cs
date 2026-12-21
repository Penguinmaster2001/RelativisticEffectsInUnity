
using System;
using Unity.Mathematics;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    [Serializable]
    public struct PhaseState
    {
        /// <summary>
        /// (t, x, y, z)
        /// </summary>
        public double4 q;

        /// <summary>
        /// (p_t, p_x, p_y, p_z) covariant momentum
        /// </summary>
        public double4 p;

        /// <summary>
        /// global coordinate time / tracking parameter
        /// </summary>
        public double t;

        /// <summary>
        /// proper time accumulated by this body
        /// </summary>
        public double tau;

        /// <summary>
        /// Mass in geometric units.
        /// </summary>
        public double mass;
        public double dtaudt;

        /// <summary>
        /// Set to 0 to step in <see cref="RelativisticSystem.StepAllBodiesBurst"/> 
        /// </summary>
        public byte removed;


        
        public readonly Vector3 Position3 => q.SpaceF();



        public override readonly string ToString()
            => $"PhaseState(q: {q}, p: {p}, t: {t}, tau: {tau}, mass: {mass})";
    }
}
