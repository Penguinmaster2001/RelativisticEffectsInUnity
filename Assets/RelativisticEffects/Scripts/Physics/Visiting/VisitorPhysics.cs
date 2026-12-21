
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    public class VisitorPhysics : PhysicsRegionAware
    {
        public override PhysicsRegion.ActivationKind ActivationKind => PhysicsRegion.ActivationKind.Both;
        public RelativisticRigidbody RelativisticBody;

        /// <summary>
        /// See <see cref="PhysicsRegion.TransformSync"/>.
        /// </summary>
        public PhysicsRegion.TransformSync TransformSync = PhysicsRegion.TransformSync.SyncWithRegion;

        /// <summary>
        /// The cloned instance (region or world).
        /// </summary>
        internal VisitorPhysics OtherInstance;

        /// <summary>
        /// If true, this will force any <see cref="PhysicsRegion"/> it's contained in to run Unity FixedUpdates.
        /// Does not affect regular Unity Updates.
        /// </summary>
        public bool Wakeful = false;



        protected virtual void Start()
        {
            if (RelativisticBody == null)
            {
                RelativisticBody = GetComponentInChildren<RelativisticRigidbody>();

                if (RelativisticBody == null)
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
                OtherInstance.RelativisticBody.ProperVelocity = RelativisticBody.ProperVelocity;   // double-precision state, no clamp
                OtherInstance.RelativisticBody.AngularVelocity = RelativisticBody.AngularVelocity;
            }
        }
    }
}
