
using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;



[RequireComponent(typeof(RelativisticBody))]
public class VisitingBody : MonoBehaviour
{
    /// <summary>
    /// Body this visiting body is currently under the influence of
    /// </summary>
    public VisitableBody Visiting;

    /// <summary>
    /// Placeholder body for when this visiting body is not under the influence of any other body
    /// </summary>
    public RelativisticBody FreeBody { get; private set; }

    /// <summary>
    /// The <see cref="GameObject"/> that this <see cref="VisitingBody"/> manages
    /// </summary>
    public GameObject FollowingObject;

    public bool CurrentlyVisiting => Visiting != null;
    private Action<VisitingBody, VisitableBody> _leaveCallback = null;

    public bool AutoLeave = true;

    public UnityEvent<VisitingBody, VisitableBody> VisitEvent;
    public UnityEvent<VisitingBody, VisitableBody> LeaveEvent;

    public VisitorPhysics VisitorPhysics { get; private set; } = null;
    private RelativisticRigidbody Rrb => VisitorPhysics == null ? null : VisitorPhysics.Rigidbody;



    private void Start()
    {
        FreeBody = GetComponent<RelativisticBody>();
        VisitEvent ??= new();
        LeaveEvent ??= new();

        var vp = GetComponentInChildren<VisitorPhysics>();
        if (vp != null && vp.isActiveAndEnabled)
        {
            VisitorPhysics = vp;

            if (VisitorPhysics.Rigidbody != null)
            {
                VisitorPhysics.Rigidbody.Mass = FreeBody.Mass;
            }
        }
    }



    private void FixedUpdate()
    {
        if (AutoLeave && CurrentlyVisiting && Visiting.OutsideLeaveRadius(this))
        {
            Leave();
        }

        if (CurrentlyVisiting)
        {
            FreeBody.PushState(OffsetFromVisiting());
        }
    }



    public void Visit(VisitableBody body, Action<VisitingBody, VisitableBody> leaveCallback = null)
    {
        if (AutoLeave && body.OutsideLeaveRadius(this)) return;
        Leave();

        Visiting = body;
        FreeBody.CurrentSystem = Visiting.Body.CurrentSystem;

        var frame = HostFrameNow(out var gH, Visiting.Body.CurrentState);
        var vis = FreeBody.CurrentState;
        var uVis = FrameTransfer.FourVelocity(gH, vis.p.yzw, vis.mass);
        if (Rrb != null)
        {
            Rrb.ApplySpeedLimit();
            Rrb.FourVelocity = FrameTransfer.ToTetrad(gH, frame, uVis);
        }
        Visiting.Visit(this);
        VisitEvent.Invoke(this, body);

        _leaveCallback = leaveCallback;
    }



    public PhaseState OffsetFromVisiting()
    {
        if (CurrentlyVisiting)
        {
            var systemQ = (double3)(float3)FreeBody.CurrentSystem.transform.InverseTransformPoint(FollowingObject.transform.position);
            var frame = HostFrameNow(out var gH);
            var host = Visiting.Body.CurrentState;
            var uT = Rrb != null ? Rrb.FourVelocity : new double4(1.0, 0.0, 0.0, 0.0);
            var u = FrameTransfer.ComposeTetrad(frame, uT);
            var q = new double4(host.q.x, systemQ);
            var m = FreeBody.Mass;
            var prev = FreeBody.CurrentState;
            var dt = math.max(0.0, host.q.x - prev.q.x);

            return new PhaseState
            {
                q = q,
                p = m * math.mul(gH, u),
                tau = prev.tau + dt / u.x,
                dtaudt = 1.0 / u.x,
                mass = m,
                removed = 0
            };
        }

        return FreeBody.CurrentState;
    }



    public void Leave()
    {
        if (CurrentlyVisiting)
        {
            FreeBody.PushState(OffsetFromVisiting());
            FollowingObject.transform.SetParent(FreeBody.transform);
            FollowingObject.transform.localPosition = Vector3.zero;
            var visiting = Visiting;
            Visiting = null;

            visiting.Leave(this);
            LeaveEvent.Invoke(this, visiting);
            _leaveCallback?.Invoke(this, visiting);
            _leaveCallback = null;
        }
    }



    private HostFrame HostFrameNow(out double4x4 g, PhaseState? host = null)
    {
        var notNullHost = host != null ? host.Value : Visiting.Body.CurrentState;
        g = FreeBody.CurrentSystem.Metric.Metric(notNullHost.q);
        var U = FrameTransfer.FourVelocity(g, notNullHost.p.yzw, notNullHost.mass);
        return FrameTransfer.BuildFrame(g, U, double3x3.identity);
    }
}
