
using System.Text;
using Unity.Mathematics;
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



    private void OnDestroy()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < Trajectory.HistoryLength; i += 2)
        {
            var s = Trajectory[i];
            sb.AppendLine($"r: {math.length(s.q.Space())}, p[0]: {s.p[0]}, cross(q.yzw, p.yzw): {math.cross(s.q.yzw, s.p.yzw)}, q[0]: {s.q[0]}");
        }

        print(sb);
    }
}
