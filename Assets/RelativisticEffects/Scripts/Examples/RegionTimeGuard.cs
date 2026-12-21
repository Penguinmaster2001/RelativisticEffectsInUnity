
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Keeps a physics region near a target time rate and reports bad unit settings.
    /// Add it to the same object as a <see cref="VisitableBody"/>.
    /// </summary>
    /// <remarks>
    /// Region seconds per real second = BaseTimeScale * TimeWarp * s / c_R, where s is the system scale
    /// and c_R is <see cref="VisitableBody.SpeedOfLight"/>. A rate far below 1 looks like slow motion.
    /// A rate far above 1 looks like fast forward and can exceed the PhysX step limit.
    /// </remarks>
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(VisitableBody))]
    [DisallowMultipleComponent]
    public class RegionTimeGuard : MonoBehaviour
    {
        [SerializeField, Tooltip("Clock to read. Found automatically if empty.")]
        private SimulationClockDriver _clock;

        [SerializeField, Min(0.01f), Tooltip("Wanted region seconds per real second.")]
        private float _targetRate = 1f;

        [SerializeField, Min(1.01f), Tooltip("Warn when the rate differs from the target by more than this factor.")]
        private float _tolerance = 2f;

        [SerializeField, Tooltip("Set TimeWarp to 1 while a visitor is inside, and restore it on exit.")]
        private bool _lockWarpWhileVisited = true;

        private VisitableBody _host;
        private double _savedWarp = 1.0;
        private bool _locked;



        private void Start()
        {
            _host = GetComponent<VisitableBody>();
            if (_clock == null) _clock = FindAnyObjectByType<SimulationClockDriver>();
            if (_clock == null) { enabled = false; return; }

            _host.VisitEvent.AddListener(OnVisit);
            _host.LeaveEvent.AddListener(OnLeave);
            Report("Start");
        }



        private void OnVisit(VisitingBody visitor, VisitableBody host)
        {
            if (_lockWarpWhileVisited && !_locked)
            {
                _savedWarp = _clock.TimeWarp;
                _clock.TimeWarp = 1.0;
                _locked = true;
            }
            Report("Visit");
        }



        private void OnLeave(VisitingBody visitor, VisitableBody host)
        {
            if (_locked && _host.Visitors.Count <= 1)
            {
                _clock.TimeWarp = _savedWarp;
                _locked = false;
            }
        }



        private void Update()
        {
            // Hold the warp at 1 while locked, in case another script changes it.
            if (_locked && _clock.TimeWarp != 1.0) _clock.TimeWarp = 1.0;
        }



        private void Report(string when)
        {
            var system = FindAnyObjectByType<RelativisticSystem>();
            var scale = system != null ? system.transform.lossyScale.x : 1f;
            var rate = _host.RegionSecondsPerRealSecond(_clock);
            if (rate <= 0.0) return;

            var off = rate / _targetRate;
            if (off <= _tolerance && off >= 1.0 / _tolerance) return;

            var speedForTarget = _clock.BaseTimeScale * _clock.TimeWarp * scale / _targetRate;
            var scaleForTarget = _targetRate * _host.SpeedOfLight / (_clock.BaseTimeScale * _clock.TimeWarp);
            Debug.LogWarning(
                $"[{when}] {name}: region runs at {rate:G3} region s per real s (target {_targetRate:G3}). " +
                $"Set SpeedOfLight to {speedForTarget:G4} or the system scale to {scaleForTarget:G4}.", this);
        }



        private void OnDestroy()
        {
            if (_host == null) return;
            _host.VisitEvent.RemoveListener(OnVisit);
            _host.LeaveEvent.RemoveListener(OnLeave);
        }
    }
}