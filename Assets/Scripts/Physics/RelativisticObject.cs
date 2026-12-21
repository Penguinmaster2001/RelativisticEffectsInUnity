
using Unity.Mathematics;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Attach to a <see cref="GameObject"/> to have it's physics managed by a <see cref="RelativisticSystem"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class RelativisticObject : MonoBehaviour
    {
        /// <summary>
        /// <see cref="RelativisticSystem"/> managing this <see cref="RelativisticObject"/>.
        /// </summary>
        public RelativisticSystem CurrentSystem { get; internal set; }

        /// <summary>
        /// Current state, equivalent to <see cref="Trajectory.Current"/>.
        /// </summary>
        public PhaseState CurrentState => Trajectory.Current;

        /// <summary>
        /// History of previous states.
        /// </summary>
        public readonly StateHistory<PhaseState> Trajectory = new();

        public double Mass => CurrentState.mass;

        public double4 ExternalForce { get; set; } = double4.zero;



        [ContextMenu(nameof(SetAsTimeSync))]
        public void SetAsTimeSync()
        {
            CurrentSystem.SetTimeSyncObject(this);
        }



        internal void SetCurrentSystem(RelativisticSystem system)
        {
            CurrentSystem = system;
            transform.SetParent(system.transform, true);
        }



        private void Awake()
        {
            foreach (var subVP in GetComponentsInChildren<RelativisticObject>())
            {
                if (subVP == this) continue;
                Debug.LogWarning($"Any {nameof(RelativisticObject)} in children will be destroyed!");
                Destroy(subVP);
            }
        }



        private void Start()
        {
            PushState(CurrentState);
        }



        private void Update()
        {
            // Keep the visual position in sync with the state position.
            transform.localPosition = CurrentState.Position3;
        }



        public void PushState(PhaseState state)
        {
            Trajectory.Push(state);
        }



        public void PushInitialState(PhaseState state)
        {
            Trajectory.Clear();
            PushState(state);
        }
    }
}
