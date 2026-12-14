
using Unity.Mathematics;



public interface IPerturbationForceProvider
{
    /// <summary>
    /// Computes 3D Cartesian spatial force (Fx, Fy, Fz) on body i
    /// from smaller-body Newtonian gravity and nonconservative thrust.
    /// </summary>
    double3 ComputeCartesianForce(int bodyIndex, in PhaseState state);
}
