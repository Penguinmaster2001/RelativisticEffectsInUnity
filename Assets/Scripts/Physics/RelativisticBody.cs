
using UnityEngine;



public class RelativisticBody : MonoBehaviour
{
    public PhaseState Current;
    public StateHistory<PhaseState> Trajectory = new();



    private void Start()
    {
        PushState(Current);
    }



    private void Update()
    {
        var q = Trajectory.Current.q;
        transform.position = new Vector3((float)q.y, (float)q.z, (float)q.w);
    }



    public void PushState(PhaseState state)
    {
        Trajectory.Push(state);
        Current = state;
    }
}
