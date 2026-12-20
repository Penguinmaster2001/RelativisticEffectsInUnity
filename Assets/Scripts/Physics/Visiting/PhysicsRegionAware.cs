
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// <para>
    /// Abstract base class for components that need to know if they're in a <see cref="PhysicsRegion"/>,
    /// and if so, which instance they are.
    /// </para>
    /// <para>
    /// Includes methods called after entering or before exiting a <see cref="PhysicsRegion"/>, and properties for
    /// accessing the current <see cref="PhysicsRegion"/> and modifying behavior.
    /// </para>
    /// </summary>
    public abstract class PhysicsRegionAware : MonoBehaviour
    {
        /// <summary>
        /// When this component should be active.
        /// </summary>
        /// <seealso cref="PhysicsRegion.ActivationKind"/>
        public abstract PhysicsRegion.ActivationKind ActivationKind { get; }

        /// <summary>
        /// The <see cref="PhysicsRegion"/> this component is currently inside,
        /// <see langword="null"/> if not inside a physics region.
        /// </summary>
        public PhysicsRegion CurrentPhysicsRegion { get; private set; } = null;
        public double SpeedOfLight => CurrentPhysicsRegion != null ? CurrentPhysicsRegion.SpeedOfLight : 1.0;

        /// <summary>
        /// <see langword="true"/> if inside a <see cref="PhysicsRegion"/>, otherwise <see langword="false"/>
        /// </summary>
        public bool InPhysicsRegion => CurrentPhysicsRegion != null;

        /// <summary>
        /// The kind of instance this component is attached to.
        /// </summary>
        /// <seealso cref="PhysicsRegion.InstanceKind"/>
        public PhysicsRegion.InstanceKind InstanceKind { get; private set; } = PhysicsRegion.InstanceKind.World;

        /// <summary>
        /// <see langword="true"/> if this instance should be active according to <see cref="ActivationKind"/> and
        /// <see cref="InstanceKind"/>, otherwise <see langword="false"/>
        /// </summary>
        public bool ShouldBeActive => ActivationKind switch
        {
            PhysicsRegion.ActivationKind.OnlyRegion => InstanceKind == PhysicsRegion.InstanceKind.Region,
            PhysicsRegion.ActivationKind.Switch =>
                (InPhysicsRegion && (InstanceKind == PhysicsRegion.InstanceKind.Region))
                || (!InPhysicsRegion && (InstanceKind == PhysicsRegion.InstanceKind.World)),
            PhysicsRegion.ActivationKind.Both => true,
            _ => false,
        };



        internal void EnterPhysicsRegion(PhysicsRegion physicsRegion, PhysicsRegion.InstanceKind instanceKind)
        {
            InstanceKind = instanceKind;
            CurrentPhysicsRegion = physicsRegion;

            if (ShouldBeActive)
            {
                OnEnterPhysicsRegion();
            }
        }



        internal void ExitPhysicsRegion()
        {
            OnExitPhysicsRegion();

            CurrentPhysicsRegion = null;
        }



        protected virtual void FixedUpdate()
        {
            if (ShouldBeActive)
            {
                switch (InstanceKind)
                {
                    case PhysicsRegion.InstanceKind.Region:
                        RegionInstanceFixedUpdate();
                        break;
                    case PhysicsRegion.InstanceKind.World:
                        WorldInstanceFixedUpdate();
                        break;
                }
            }
        }



        protected virtual void Update()
        {
            if (ShouldBeActive)
            {
                switch (InstanceKind)
                {
                    case PhysicsRegion.InstanceKind.Region:
                        RegionInstanceUpdate();
                        break;
                    case PhysicsRegion.InstanceKind.World:
                        WorldInstanceUpdate();
                        break;
                }
            }
        }



        /// <summary>
        /// Called immediately after entering physics region. In particular, members <see cref="CurrentPhysicsRegion"/>,
        /// <see cref="InPhysicsRegion"/>, <see cref="ShouldBeActive"/>, and <see cref="InstanceKind"/> are correctly set.
        /// <para>
        /// This method is called on the World instance before the Region instance.
        /// </para>
        /// <para>
        /// This method is only called if <see cref="ShouldBeActive"/> is <see langword="true"/>
        /// </para>
        /// </summary>
        protected virtual void OnEnterPhysicsRegion() { }

        /// <summary>
        /// Called immediately before exiting a physics region. In particular, members <see cref="CurrentPhysicsRegion"/>,
        /// <see cref="InPhysicsRegion"/>, <see cref="ShouldBeActive"/>, and <see cref="InstanceKind"/> remain set.
        /// 
        /// This method is called on the World instance before the Region instance.
        /// </summary>
        protected virtual void OnExitPhysicsRegion() { }



        protected virtual void RegionInstanceFixedUpdate() { }
        protected virtual void WorldInstanceFixedUpdate() { }



        protected virtual void RegionInstanceUpdate() { }
        protected virtual void WorldInstanceUpdate() { }
    }
}
