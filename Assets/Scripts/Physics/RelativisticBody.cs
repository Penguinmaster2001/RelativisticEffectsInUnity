
using UnityEngine;



public class RelativisticBody : MonoBehaviour
{
    public PhaseState Current;
    public StateHistory<PhaseState> Trajectory = new();




    private void Update()
    {
        transform.position = Trajectory.Current.q.Space();
    }



    public void PushState(PhaseState state)
    {
        Trajectory.Push(state);
        Current = state;
    }
}
