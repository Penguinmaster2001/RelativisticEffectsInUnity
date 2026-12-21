
using System;
using System.Globalization;
using System.IO;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Writes the energy of the time-sync object to a CSV file once per N fixed updates.
    /// The file goes to <see cref="Application.persistentDataPath"/>. Use it with a single unperturbed body.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnergyDriftLogger : MonoBehaviour
    {
        [SerializeField, Tooltip("System to log. Found automatically if empty.")]
        private RelativisticSystem _system;

        [SerializeField, Tooltip("Text added to the file name, for example the integrator name.")]
        private string _label = "run";

        [SerializeField, Min(1), Tooltip("Log one row every N fixed updates.")]
        private int _everyNthFixedUpdate = 10;

        private SimulationClockDriver _clock;
        private StreamWriter _writer;
        private int _counter;
        private double _baseline = double.NaN;
        private RelativisticObject _lastSync;



        private void OnEnable()
        {
            if (_system == null) _system = FindAnyObjectByType<RelativisticSystem>();
            if (_system == null) { enabled = false; return; }
            _clock = _system.GetComponent<SimulationClockDriver>();

            var name = $"drift_{_label}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            var path = Path.Combine(Application.persistentDataPath, name);
            _writer = new StreamWriter(path);
            _writer.WriteLine("t,tau,energy,rel_error,integrator,warp");
            Debug.Log($"Energy log: {path}");
        }



        private void FixedUpdate()
        {
            if (_writer == null || ++_counter % _everyNthFixedUpdate != 0) return;

            var sync = _system.GetTimeSyncObject();
            if (sync == null) return;
            if (sync != _lastSync)
            {
                _lastSync = sync;
                _baseline = double.NaN;
            }

            var s = sync.CurrentState;
            if (s.mass <= 0.0) return;

            var energy = -s.p.x / s.mass;
            if (double.IsNaN(_baseline)) _baseline = energy;
            var error = (energy - _baseline) / Math.Abs(_baseline);
            var warp = _clock != null ? _clock.TimeWarp : 0.0;

            _writer.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "{0:G17},{1:G17},{2:G17},{3:E6},{4},{5:G6}",
                s.t, s.tau, energy, error, _system.BurstIntegrator, warp));
        }



        private void OnDisable()
        {
            _writer?.Dispose();
            _writer = null;
        }
    }
}
