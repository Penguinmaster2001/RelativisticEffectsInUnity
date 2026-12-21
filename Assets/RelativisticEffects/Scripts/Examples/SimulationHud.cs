
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Unity.Mathematics;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Heads-up display for demonstrations. Shows frame rate, body count, clock values and the energy
    /// error of the time-sync object.
    /// </summary>
    /// <remarks>
    /// The energy error is meaningful only for a body that feels no perturbation or external force.
    /// To disable perturbation sources, set the system's mass cutoff above every body mass.
    /// Keyboard shortcuts use the legacy <see cref="Input"/> class.
    /// </remarks>
    [DisallowMultipleComponent]
    public class SimulationHud : MonoBehaviour
    {
        [SerializeField, Tooltip("System to display. Found automatically if empty.")]
        private RelativisticSystem _system;

        [SerializeField, Tooltip("Optional first line, for example the name of the demo.")]
        private string _title = string.Empty;

        [SerializeField, Min(12), Tooltip("Font size in pixels at 1080p. The size scales with screen height.")]
        private int _fontSize = 26;

        [SerializeField, Min(0.05f), Tooltip("Seconds between text updates.")]
        private float _refreshInterval = 0.25f;

        [SerializeField, Tooltip("Enable the keyboard shortcuts that the help line lists.")]
        private bool _enableKeys = true;

        [SerializeField, Min(1), Tooltip("Largest time warp that the keys can set.")]
        private double _maxWarp = 1024.0;

        private const double MinWarp = 1.0 / 64.0;
        private readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private SimulationClockDriver _clock;
        private RelativisticObject[] _objects = new RelativisticObject[0];
        private float _nextObjectScan;
        private RelativisticObject _lastSync;
        private double _baselineEnergy = double.NaN;
        private double _pausedWarp = 1.0;
        private bool _visible = true;

        private int _frames;
        private float _elapsed;
        private float _worstDt;
        private string _text = string.Empty;
        private readonly StringBuilder _builder = new();
        private const string Help = "H hide    [ ] time warp    P pause    I integrator    T next sync body    R reset energy";

        private GUIStyle _textStyle;
        private GUIStyle _boxStyle;
        private Texture2D _boxTexture;
        private int _styleSize;



        private void Awake()
        {
            if (_system == null) _system = FindAnyObjectByType<RelativisticSystem>();
            if (_system != null) _clock = _system.GetComponent<SimulationClockDriver>();
        }



        private void Update()
        {
            if (_system == null) return;

            var dt = Time.unscaledDeltaTime;
            _frames++;
            _elapsed += dt;
            _worstDt = Mathf.Max(_worstDt, dt);

            if (_enableKeys) HandleKeys();

            if (_elapsed >= _refreshInterval)
            {
                Refresh();
                _frames = 0;
                _elapsed = 0f;
                _worstDt = 0f;
            }
        }



        private void HandleKeys()
        {
            if (Input.GetKeyDown(KeyCode.H)) _visible = !_visible;
            if (Input.GetKeyDown(KeyCode.R)) _baselineEnergy = double.NaN;
            if (Input.GetKeyDown(KeyCode.T)) CycleSyncObject();

            if (Input.GetKeyDown(KeyCode.I))
            {
                var count = System.Enum.GetValues(typeof(IntegratorKind)).Length;
                _system.BurstIntegrator = (IntegratorKind)(((int)_system.BurstIntegrator + 1) % count);
                _baselineEnergy = double.NaN;
            }

            if (_clock == null) return;

            if (Input.GetKeyDown(KeyCode.LeftBracket))
                _clock.TimeWarp = math.max(_clock.TimeWarp * 0.5, MinWarp);
            if (Input.GetKeyDown(KeyCode.RightBracket))
                _clock.TimeWarp = math.min(_clock.TimeWarp * 2.0, _maxWarp);

            if (Input.GetKeyDown(KeyCode.P))
            {
                if (_clock.TimeWarp > 0.0)
                {
                    _pausedWarp = _clock.TimeWarp;
                    _clock.TimeWarp = 0.0;
                }
                else
                {
                    _clock.TimeWarp = _pausedWarp;
                }
            }
        }



        private void CycleSyncObject()
        {
            var active = new List<RelativisticObject>();
            foreach (var o in _objects)
            {
                if (o != null && o.CurrentSystem == _system && o.gameObject.activeInHierarchy) active.Add(o);
            }
            if (active.Count == 0) return;

            active.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var index = active.IndexOf(_system.GetTimeSyncObject());
            _system.SetTimeSyncObject(active[(index + 1) % active.Count]);
        }



        private void Refresh()
        {
            if (Time.unscaledTime >= _nextObjectScan)
            {
                _objects = FindObjectsByType<RelativisticObject>(FindObjectsInactive.Include);
                _nextObjectScan = Time.unscaledTime + 1f;
            }

            var total = 0;
            var active = 0;
            foreach (var o in _objects)
            {
                if (o == null || o.CurrentSystem != _system) continue;
                total++;
                if (o.gameObject.activeInHierarchy) active++;
            }

            var fps = _elapsed > 0f ? _frames / _elapsed : 0f;
            var avgMs = _frames > 0 ? 1000f * _elapsed / _frames : 0f;

            _builder.Clear();
            if (!string.IsNullOrEmpty(_title)) _builder.AppendLine(_title);
            _builder.AppendFormat(Invariant, "{0:F0} FPS   {1:F1} ms (worst {2:F1})   bodies {3} of {4}\n",
                fps, avgMs, 1000f * _worstDt, active, total);

            var warp = _clock != null ? _clock.TimeWarp : 0.0;
            var coordTime = _clock != null ? _clock.GlobalCoordTime : 0.0;
            _builder.AppendFormat(Invariant, "{0}   warp x{1:G4}   t = {2:F1}\n",
                _system.BurstIntegrator, warp, coordTime);

            var sync = _system.GetTimeSyncObject();
            if (sync != _lastSync)
            {
                _lastSync = sync;
                _baselineEnergy = double.NaN;
            }

            if (sync == null)
            {
                _builder.Append("Sync body: none");
            }
            else
            {
                var s = sync.CurrentState;
                _builder.AppendFormat(Invariant, "Sync: {0}   tau = {1:F1}   dtau/dt = {2:F3}\n",
                    sync.name, s.tau, s.dtaudt);

                var energy = s.mass > 0.0 ? -s.p.x / s.mass : double.NaN;
                if (double.IsNaN(_baselineEnergy)) _baselineEnergy = energy;
                var drift = math.abs(_baselineEnergy) > 0.0
                    ? (energy - _baselineEnergy) / math.abs(_baselineEnergy)
                    : 0.0;

                var kerr = _system.Metric;
                if (kerr.Mass > 0.0)
                {
                    var r = EllipsoidalRadius(s.q.yzw, kerr.Spin);
                    var rPlus = kerr.Mass + math.sqrt(math.max(0.0, kerr.Mass * kerr.Mass - kerr.Spin * kerr.Spin));
                    _builder.AppendFormat(Invariant, "r = {0:F2} M   horizon = {1:F2} M   dE/E0 = {2:E2}",
                        r / kerr.Mass, rPlus / kerr.Mass, drift);
                }
            }

            _text = _builder.ToString();
        }



        /// <summary>Radius of the oblate spheroid through x, in Kerr-Schild coordinates.</summary>
        private static double EllipsoidalRadius(double3 x, double spin)
        {
            var w = math.lengthsq(x) - spin * spin;
            return math.sqrt(0.5 * (w + math.sqrt(w * w + 4.0 * spin * spin * x.z * x.z)));
        }



        private void EnsureStyles()
        {
            var size = Mathf.Max(12, Mathf.RoundToInt(_fontSize * Screen.height / 1080f));
            if (_textStyle != null && size == _styleSize) return;

            _styleSize = size;
            if (_boxTexture == null)
            {
                _boxTexture = new Texture2D(1, 1);
                _boxTexture.SetPixel(0, 0, new Color(0.06f, 0.06f, 0.06f, 1f));
                _boxTexture.Apply();
            }

            _boxStyle = new GUIStyle { normal = { background = _boxTexture } };
            _textStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                wordWrap = false,
                normal = { textColor = Color.white },
            };
        }



        private void OnGUI()
        {
            if (!_visible || string.IsNullOrEmpty(_text)) return;
            EnsureStyles();

            DrawPanel(_text, true);
            DrawPanel(Help, false);
        }



        private void DrawPanel(string text, bool top)
        {
            var content = new GUIContent(text);
            var size = _textStyle.CalcSize(content);
            var pad = _textStyle.fontSize * 0.5f;
            var y = top ? pad : Screen.height - size.y - 3f * pad;
            var box = new Rect(pad, y, size.x + 2f * pad, size.y + 2f * pad);

            GUI.Box(box, GUIContent.none, _boxStyle);
            GUI.Label(new Rect(box.x + pad, box.y + pad, size.x, size.y), content, _textStyle);
        }



        private void OnDestroy()
        {
            if (_boxTexture != null) Destroy(_boxTexture);
        }
    }
}
