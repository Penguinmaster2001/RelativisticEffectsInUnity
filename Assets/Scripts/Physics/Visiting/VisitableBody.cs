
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
    public List<VisitingBody> Visitors = new();

    public UnityEvent<VisitingBody, VisitableBody> VisitEvent;
    public UnityEvent<VisitingBody, VisitableBody> LeaveEvent;

    public PhysicsRegion Physics;



    private void Start()
    {
        Body = GetComponent<RelativisticBody>();
        VisitEvent ??= new();
        LeaveEvent ??= new();

        if (!TryGetComponent(out Physics) || !Physics.TryInitialize(Basis.gameObject))
        {
            Physics = null;
        }
    }



    private void FixedUpdate()
    {
        if (Physics != null)
        {
            Physics.Simulate((float)Body.CurrentState.dtaudt * Time.fixedDeltaTime);
        }
    }



    public bool WithinEnterRadius(VisitingBody body)
        => math.distance(body.OffsetFromVisiting().q.Space(), Body.CurrentState.q.Space()) < VisitRadius - VisitLeaveBuffer;



    public bool OutsideLeaveRadius(VisitingBody body)
        => math.distance(body.OffsetFromVisiting().q.Space(), Body.CurrentState.q.Space()) > VisitRadius + VisitLeaveBuffer;



    public void Visit(VisitingBody body)
    {
        if (Physics != null)
        {
            Physics.Add(body.FollowingObject, PhysicsRegion.TransformSync.SyncWithRegion);
        }
        Visitors.Add(body);
        VisitEvent.Invoke(body, this);
    }



    public void Leave(VisitingBody body)
    {
        if (Physics != null)
        {
            Physics.Remove(body.FollowingObject);
        }
        Visitors.Remove(body);
        LeaveEvent.Invoke(body, this);
    }
}
