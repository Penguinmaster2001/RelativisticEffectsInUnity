
using UnityEngine;



// https://github.com/Penguinmaster2001/HamiltonianSolver/blob/main/hamiltonian_solver/src/equation/general_relativity.rs
public interface IMetric
{
    Matrix4x4 InverseMetric(Vector4 x);
    Vector4 MomentumDerivative(Vector4 x, Vector4 p);
}
