
using System.Linq;
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    public class LocalGravity : PhysicsRegionAware
    {
        public float Radius = 10.0f;
        public float GravityAtRadius = 10.0f;
        public override PhysicsRegion.ActivationKind ActivationKind => PhysicsRegion.ActivationKind.OnlyRegion;



        protected override void RegionInstanceFixedUpdate()
        {
            foreach (var rb in CurrentPhysicsRegion.RegionInstances.Select(ri => ri.Rigidbody).Where(rb => rb != null))
            {
                var dir = transform.position - rb.transform.position;
                var dist = dir.magnitude;

                if (dist < 1e-3) continue;

                rb.AddForce(dir * (GravityAtRadius * Radius * Radius / (dist * dist * dist)), ForceMode.Acceleration);
            }
        }
    }
}
