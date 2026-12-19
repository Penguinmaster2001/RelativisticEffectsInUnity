
using System.Collections.Generic;
using UnityEngine;



public class LocalGravity : PhysicsRegionAware
{
    public override PhysicsRegion.ActivationKind ActivationKind => PhysicsRegion.ActivationKind.Region;



    private readonly List<Rigidbody> _rigidbodies = new();



    protected override void OnEnterPhysicsRegion()
    {
        throw new System.NotImplementedException();
    }



    protected override void OnExitPhysicsRegion()
    {
        throw new System.NotImplementedException();
    }
}
