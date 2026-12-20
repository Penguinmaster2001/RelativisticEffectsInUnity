
using Unity.Mathematics;
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    // https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/equation/general_relativity.rs
    public interface IMetric
    {
        (double4x4 gCov, double4x4 gInv) FullMetric(double4 x) => (Metric(x), InverseMetric(x));
        double4x4 Metric(double4 x);
        double4x4 InverseMetric(double4 x);
        double4 MomentumDerivative(double4 x, double4 p);
    }
}
