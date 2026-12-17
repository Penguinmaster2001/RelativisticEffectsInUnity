
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;



[RequireComponent(typeof(RelativisticBody))]
public class VisitableBody : MonoBehaviour
{
    public float VisitRadius;
    public float VisitLeaveBuffer;
    public Transform Basis;
    public RelativisticBody Body { get; private set; }
    public HashSet<VisitingBody> Visitors = new();

    public UnityEvent<VisitingBody, VisitableBody> VisitEvent;
    public UnityEvent<VisitingBody, VisitableBody> LeaveEvent;



    private void Start()
    {
        Body = GetComponent<RelativisticBody>();
        VisitEvent ??= new();
        LeaveEvent ??= new();
    }



    public bool WithinEnterRadius(VisitingBody body)
        => math.distance(body.OffsetFromVisiting().q.Space(), Body.CurrentState.q.Space()) < VisitRadius - VisitLeaveBuffer;



    public bool OutsideLeaveRadius(VisitingBody body)
        => math.distance(body.OffsetFromVisiting().q.Space(), Body.CurrentState.q.Space()) > VisitRadius + VisitLeaveBuffer;
    


    public void Visit(VisitingBody body)
    {
        Visitors.Add(body);
        VisitEvent.Invoke(body, this);
    }
    


    public void Leave(VisitingBody body)
    {
        Visitors.Remove(body);
        LeaveEvent.Invoke(body, this);
    }
}
