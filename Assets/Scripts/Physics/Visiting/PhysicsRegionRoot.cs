
#if UNITY_EDITOR
using UnityEditor;
#endif



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// The only root of a <see cref="PhysicsRegion"/>'s <see cref="PhysicsScene"/> if added.
    /// </summary>
    public sealed class PhysicsRegionRoot : VisitorPhysics
    {
        public override PhysicsRegion.ActivationKind ActivationKind => PhysicsRegion.ActivationKind.OnlyRegion;



        protected override void Start()
        {
            base.Start();

            TransformSync = PhysicsRegion.TransformSync.SyncWithWorld;
        }
    }



#if UNITY_EDITOR
    [CustomEditor(typeof(PhysicsRegionRoot))]
    public class PhysicsRegionRootEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawPropertiesExcluding(serializedObject, nameof(PhysicsRegionRoot.TransformSync));
            serializedObject.ApplyModifiedProperties();
        }
    }
#endif
}
