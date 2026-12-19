
using UnityEditor;
using UnityEngine;



public class VisitorPhysics : PhysicsRegionAware
{
    public Rigidbody Rigidbody;
    public PhysicsRegion.TransformSync TransformSync = PhysicsRegion.TransformSync.SyncWithRegion;
    internal VisitorPhysics OtherInstance;



    protected virtual void Start()
    {
        if (Rigidbody == null)
        {
            Rigidbody = GetComponentInChildren<Rigidbody>();

            if (Rigidbody == null)
            {
                Debug.LogWarning($"No Rigidbody set or found in {name}");
                Destroy(this);
            }
        }

        ActivationKind = PhysicsRegion.ActivationKind.Both;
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
        if (InstanceKind.HasFlag((PhysicsRegion.InstanceKind)TransformSync))
        {
            OtherInstance.transform.SetPositionAndRotation(transform.position, transform.rotation);
            OtherInstance.Rigidbody.linearVelocity = Rigidbody.linearVelocity;
            OtherInstance.Rigidbody.angularVelocity = Rigidbody.angularVelocity;
        }
    }
}



[CustomEditor(typeof(VisitorPhysics), editorForChildClasses: true)]
public class VisitorPhysicsEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "_activationKind");
        serializedObject.ApplyModifiedProperties();
    }
}
