
using UnityEngine;
using UnityEngine.Events;



public class VisitorPhysicsManager : MonoBehaviour
{
    private Rigidbody _rb;

    public bool EventsSetInEditor = false;
    public UnityEvent<Rigidbody> RigidbodyAdd;
    public UnityEvent<Rigidbody> RigidbodyRemove;



    private void Start()
    {     
        var visitingBody = GetComponentInParent<VisitingBody>();

        if (EventsSetInEditor) return;

        if (visitingBody == null)
        {
            Debug.LogWarning("No visiting body in parents.");
            enabled = false;
        }
        else
        {
            visitingBody.VisitEvent.AddListener(OnVisit);
            visitingBody.LeaveEvent.AddListener(OnLeave);
        }
    }



    public void OnVisit(VisitingBody visiting, VisitableBody visitable)
    {
        _rb = gameObject.AddComponent<Rigidbody>();
        _rb.useGravity = false;
        _rb.mass = (float)visiting.FreeBody.Mass;
        RigidbodyAdd.Invoke(_rb);
    }



    public void OnLeave(VisitingBody visiting, VisitableBody visitable)
    {
        RigidbodyRemove.Invoke(_rb);
        Destroy(_rb);
    }
}
