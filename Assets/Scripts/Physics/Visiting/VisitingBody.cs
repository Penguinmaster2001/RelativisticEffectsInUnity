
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
    /// The gameobject that this Visitingbody manages
    /// </summary>
    public GameObject FollowingObject;

    public double ZoneLightSpeed = 1.0;

    public bool CurrentlyVisiting => Visiting != null;

    public bool AutoLeave = true;

    public UnityEvent<VisitingBody, VisitableBody> VisitEvent;
    public UnityEvent<VisitingBody, VisitableBody> LeaveEvent;

    public VisitorPhysics VisitorPhysics { get; private set; } = null;



    private void Start()
    {
        FreeBody = GetComponent<RelativisticBody>();
        VisitEvent ??= new();
        LeaveEvent ??= new();

        var vp = GetComponentInChildren<VisitorPhysics>();
        if (vp != null && vp.isActiveAndEnabled)
        {
            VisitorPhysics = vp;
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



    public void Visit(VisitableBody body)
    {
        if (AutoLeave && body.OutsideLeaveRadius(this)) return;
        Leave();

        Visiting = body;
        FreeBody.CurrentSystem = Visiting.Body.CurrentSystem;

        var frame = HostFrameNow(out var gH);
        var vis = FreeBody.CurrentState;
        var uVis = FrameTransfer.FourVelocity(gH, vis.p.yzw, vis.mass);
        var w = FrameTransfer.Relative(gH, frame, uVis, out _);
        if (VisitorPhysics != null && VisitorPhysics.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.linearVelocity = (float3)(w * ZoneLightSpeed);
        }

        Visiting.Visit(this);
        VisitEvent.Invoke(this, body);
        print($"Visiting {Visiting.name}");
    }



    public PhaseState OffsetFromVisiting()
    {
        if (CurrentlyVisiting)
        {
            var systemQ = new double4(FreeBody.CurrentSystem.transform.worldToLocalMatrix * FollowingObject.transform.position).xyz;
            var frame = HostFrameNow(out var gH);
            var host = Visiting.Body.CurrentState;
            var w = double3.zero;

            if (VisitorPhysics != null && VisitorPhysics.TryGetComponent<Rigidbody>(out var rb))
            {
                w = (double3)(float3)rb.linearVelocity / ZoneLightSpeed;
            }

            var u = FrameTransfer.Compose(frame, w);
            var q = new double4(host.q.x, systemQ);
            var m = FreeBody.CurrentState.mass;
            return new PhaseState
            {
                q = q,
                p = m * math.mul(gH, u),
                tau = FreeBody.CurrentState.tau,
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
            print($"Leaving {Visiting.name}");
            print($"{FollowingObject.transform.position}\t{FollowingObject.transform.localPosition}\t{OffsetFromVisiting()}");
            FreeBody.PushState(OffsetFromVisiting());
            FollowingObject.transform.SetParent(FreeBody.transform);
            FollowingObject.transform.localPosition = Vector3.zero;
            var visiting = Visiting;
            Visiting = null;

            visiting.Leave(this);
            LeaveEvent.Invoke(this, visiting);
            print($"{FollowingObject.transform.position}\t{FollowingObject.transform.localPosition}\t{OffsetFromVisiting()}");
            print($"Left {visiting.name}");
        }
    }



    private HostFrame HostFrameNow(out double4x4 g)
    {
        var host = Visiting.Body.CurrentState;
        g = FreeBody.CurrentSystem.Metric.Metric(host.q);
        var U = FrameTransfer.FourVelocity(g, host.p.yzw, host.mass);
        return FrameTransfer.BuildFrame(g, U, double3x3.identity);
    }
}
