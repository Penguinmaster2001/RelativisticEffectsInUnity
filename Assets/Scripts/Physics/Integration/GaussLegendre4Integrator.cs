
using UnityEngine;



public sealed class GaussLegendre4Integrator : IHamiltonianIntegrator
{
    public int MaxIterations = 12;
    public float Tolerance = 1e-10f;

    private const float Sqrt3 = 1.7320508f;
    private const float C1 = 0.5f - Sqrt3 / 6.0f;
    private const float C2 = 0.5f + Sqrt3 / 6.0f;
    private const float A11 = 0.25f;
    private const float A12 = 0.25f - Sqrt3 / 6.0f;
    private const float A21 = 0.25f + Sqrt3 / 6.0f;
    private const float A22 = 0.25f;

    public PhaseState Integrate(in PhaseState state, IHamiltonianSystem system, float step)
    {
        PhaseDerivatives f0 = system.Rhs(in state);

        PhaseState s1 = state;
        s1.q = state.q + f0.dq * (step * C1);
        s1.p = state.p + f0.dp * (step * C1);
        PhaseDerivatives k1 = system.Rhs(in s1);

        PhaseState s2 = state;
        s2.q = state.q + f0.dq * (step * C2);
        s2.p = state.p + f0.dp * (step * C2);
        PhaseDerivatives k2 = system.Rhs(in s2);

        for (int iter = 0; iter < MaxIterations; iter++)
        {
            PhaseState n1 = state;
            n1.q = state.q + (k1.dq * A11 + k2.dq * A12) * step;
            n1.p = state.p + (k1.dp * A11 + k2.dp * A12) * step;
            PhaseDerivatives k1Next = system.Rhs(in n1);

            PhaseState n2 = state;
            n2.q = state.q + (k1.dq * A21 + k2.dq * A22) * step;
            n2.p = state.p + (k1.dp * A21 + k2.dp * A22) * step;
            PhaseDerivatives k2Next = system.Rhs(in n2);

            float diff = Mathf.Max(
                Mathf.Max((k1Next.dq - k1.dq).magnitude, (k1Next.dp - k1.dp).magnitude),
                Mathf.Max((k2Next.dq - k2.dq).magnitude, (k2Next.dp - k2.dp).magnitude)
            );

            k1 = k1Next;
            k2 = k2Next;

            if (diff < Tolerance)
                break;
        }

        PhaseState result = state;
        result.q = state.q + 0.5f * (k1.dq + k2.dq) * step;
        result.p = state.p + 0.5f * (k1.dp + k2.dp) * step;
        return result;
    }
}
