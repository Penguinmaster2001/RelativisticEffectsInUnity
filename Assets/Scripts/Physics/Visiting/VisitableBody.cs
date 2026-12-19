
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;



[RequireComponent(typeof(RelativisticBody))]
public class VisitableBody : MonoBehaviour
{
    public float VisitRadius;
    public float VisitLeaveBuffer;
    public double SpeedOfLight = 1000.0;
    public Transform Basis;
    public RelativisticBody Body { get; private set; }
    public PhysicsRegion Physics;
    public List<VisitingBody> Visitors = new();

    public UnityEvent<VisitingBody, VisitableBody> VisitEvent;
    public UnityEvent<VisitingBody, VisitableBody> LeaveEvent;



    private void Start()
    {
        Body = GetComponent<RelativisticBody>();
        VisitEvent ??= new();
        LeaveEvent ??= new();

        if (!TryGetComponent(out Physics) || !Physics.TryInitialize())
        {
            Physics = null;
        }
    }



    private void FixedUpdate()
    {
        if (Physics != null)
        {
            Physics.Simulate(Body.CurrentState.dtaudt * Time.fixedTimeAsDouble);
        }
    }



    public bool WithinEnterRadius(VisitingBody body)
        => math.distance(body.OffsetFromVisiting().q.Space(), Body.CurrentState.q.Space()) < VisitRadius - VisitLeaveBuffer;



    public bool OutsideLeaveRadius(VisitingBody body)
        => math.distance(body.OffsetFromVisiting().q.Space(), Body.CurrentState.q.Space()) > VisitRadius + VisitLeaveBuffer;



    public void Visit(VisitingBody body)
    {
        if (Physics != null && body.VisitorPhysics != null)
        {
            Physics.Add(body.VisitorPhysics);
        }
        Visitors.Add(body);
        VisitEvent.Invoke(body, this);
    }



    public void Leave(VisitingBody body)
    {
        LeaveEvent.Invoke(body, this);
        Visitors.Remove(body);
        if (Physics != null && body.VisitorPhysics != null)
        {
            Physics.Remove(body.VisitorPhysics);
        }
    }
}
