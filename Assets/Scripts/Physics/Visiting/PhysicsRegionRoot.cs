
using UnityEditor;



public sealed class PhysicsRegionRoot : VisitorPhysics
{
    public override PhysicsRegion.ActivationKind ActivationKind => PhysicsRegion.ActivationKind.OnlyRegion;


    
    protected override void Start()
    {
        base.Start();

        TransformSync = PhysicsRegion.TransformSync.SyncWithWorld;
    }
}



[CustomEditor(typeof(PhysicsRegionRoot))]
public class PhysicsRegionRootEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawPropertiesExcluding(serializedObject, nameof(PhysicsRegionRoot.TransformSync), "_activationKind");

        serializedObject.ApplyModifiedProperties();
    }
}
