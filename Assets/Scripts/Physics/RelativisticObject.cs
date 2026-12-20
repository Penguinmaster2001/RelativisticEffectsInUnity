
using Unity.Mathematics;
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Attach to a <see cref="GameObject"/> to have it's physics managed by a <see cref="RelativisticSystem"/>.
    /// </summary>
    public class RelativisticObject : MonoBehaviour
    {
        public RelativisticSystem CurrentSystem { get; internal set; }
        public PhaseState CurrentState { get; internal set; }
        public readonly StateHistory<PhaseState> Trajectory = new();

        public double Mass => CurrentState.mass;

        public double4 ExternalForce { get; set; } = double4.zero;



        [ContextMenu(nameof(SetAsTimeSync))]
        public void SetAsTimeSync()
        {
            CurrentSystem.SetTimeSyncObject(this);
        }



        public void SetCurrentSystem(RelativisticSystem system)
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
            transform.localPosition = CurrentState.Position3;
        }



        public void PushState(PhaseState state)
        {
            Trajectory.Push(state);
            CurrentState = state;
        }



        public void PushInitialState(PhaseState state)
        {
            Trajectory.Clear();
            PushState(state);
        }
    }
}
