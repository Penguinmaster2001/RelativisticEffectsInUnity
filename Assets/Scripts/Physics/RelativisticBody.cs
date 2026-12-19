
using UnityEngine;



public class RelativisticBody : MonoBehaviour
{
    public RelativisticSystem CurrentSystem;
    public PhaseState CurrentState;
    public StateHistory<PhaseState> Trajectory = new();

    public double Mass => CurrentState.mass;



    public void SetCurrentSystem(RelativisticSystem system)
    {
        CurrentSystem = system;
        transform.SetParent(system.transform, true);
    }



    private void Awake()
    {
        foreach (var subVP in GetComponentsInChildren<RelativisticBody>())
        {
            if (subVP == this) return;
            Debug.LogWarning($"Any RelativisticBody in children will be destroyed!");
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
