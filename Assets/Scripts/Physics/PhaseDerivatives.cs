
using System;
using Unity.Mathematics;




namespace RelativisticEffectsInUnity
{
    [Serializable]
    public struct PhaseDerivatives
    {
        public double4 dq;
        public double4 dp;
        public double dt;
        public double dtau;
    }
}
