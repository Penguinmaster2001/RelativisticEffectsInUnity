
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Demonstration of how physics can work differently inside a <see cref="PhysicsRegion"/>, and how to
    /// interact with other objects inside the same <see cref="PhysicsRegion"/>.
    /// </summary>
    public class LocalGravity : PhysicsRegionAware
    {
        public float Radius = 10.0f;
        public float GravityAtRadius = 10.0f;
        public override PhysicsRegion.ActivationKind ActivationKind => PhysicsRegion.ActivationKind.OnlyRegion;



        protected override void RegionInstanceFixedUpdate()
        {
            foreach (var rb in CurrentPhysicsRegion.Rigidbodies)
            {
                var dir = transform.position - rb.transform.position;
                var dist = dir.magnitude;

                if (dist < 1e-3) continue;

                rb.AddForce(dir * (GravityAtRadius * Radius * Radius / (dist * dist * dist)), ForceMode.Acceleration);
            }
        }
    }
}
