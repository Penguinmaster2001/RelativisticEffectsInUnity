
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

    public bool CurrentlyVisiting => Visiting != null;

    public bool AutoLeave = true;

    public UnityEvent<VisitingBody, VisitableBody> VisitEvent;
    public UnityEvent<VisitingBody, VisitableBody> LeaveEvent;



    private void Start()
    {
        FreeBody = GetComponent<RelativisticBody>();
        VisitEvent ??= new();
        LeaveEvent ??= new();
    }



    private void FixedUpdate()
    {
        if (AutoLeave && CurrentlyVisiting && Visiting.OutsideLeaveRadius(this))
        {
            Leave();
        }
    }



    public void Visit(VisitableBody body)
    {
        if (AutoLeave && body.OutsideLeaveRadius(this)) return;
        Leave();

        Visiting = body;
        FreeBody.CurrentSystem = Visiting.Body.CurrentSystem;
        FollowingObject.transform.SetParent(Visiting.Basis, true);

        Visiting.Visit(this);
        VisitEvent.Invoke(this, body);
        print($"Visiting {Visiting.name}");
    }



    public PhaseState OffsetFromVisiting()
    {
        if (CurrentlyVisiting)
        {
            var systemQ = FreeBody.CurrentSystem.transform.worldToLocalMatrix * FollowingObject.transform.position;
            var prevState = FreeBody.CurrentState;
            prevState.q = new(prevState.q[0], systemQ.x, systemQ.y, systemQ.z);
            prevState.p = prevState.mass * Visiting.Body.CurrentState.p / Visiting.Body.Mass; // TODO: Carry relative velocity over
            return new()
            {
                q = new(prevState.q[0], systemQ.x, systemQ.y, systemQ.z),
                p = prevState.mass * Visiting.Body.CurrentState.p / Visiting.Body.Mass, // TODO: Carry relative velocity over
                tau = prevState.tau,
                dtaudt = Visiting.Body.CurrentState.dtaudt,
                mass = prevState.mass,
                removed = 0,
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
}
