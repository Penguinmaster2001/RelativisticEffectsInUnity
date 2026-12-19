
using UnityEngine;



public class VisitorPhysics : PhysicsRegionAware
{
    public override PhysicsRegion.ActivationKind ActivationKind => PhysicsRegion.ActivationKind.Both;
    public RelativisticRigidbody Rigidbody;
    public PhysicsRegion.TransformSync TransformSync = PhysicsRegion.TransformSync.SyncWithRegion;
    internal VisitorPhysics OtherInstance;



    protected virtual void Start()
    {
        if (Rigidbody == null)
        {
            Rigidbody = GetComponentInChildren<RelativisticRigidbody>();

            if (Rigidbody == null)
            {
                Debug.LogWarning($"No {nameof(RelativisticRigidbody)} set or found in {name}");
                Destroy(this);
            }
        }
    }



    internal void PhysicsSync()
    {
        if (TransformSync == PhysicsRegion.TransformSync.SyncWithWorld
            && InstanceKind == PhysicsRegion.InstanceKind.World)
        {
            Sync();
        }
    }



    internal void Sync()
    {
        if (((InstanceKind == PhysicsRegion.InstanceKind.World) && (TransformSync == PhysicsRegion.TransformSync.SyncWithWorld))
        || ((InstanceKind == PhysicsRegion.InstanceKind.Region) && (TransformSync == PhysicsRegion.TransformSync.SyncWithRegion)))
        {
            OtherInstance.transform.SetPositionAndRotation(transform.position, transform.rotation);
            OtherInstance.Rigidbody.RelativeVelocity = Rigidbody.RelativeVelocity;
            OtherInstance.Rigidbody.AngularVelocity = Rigidbody.AngularVelocity;
        }
    }
}
