
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// <para>
    /// Creates a <see cref="PhysicsScene"/> to step unity physics at a rate that can depend on the proper time of
    /// the <see cref="VisitableBody"/>. This allows for simulating joints and collisions within the region while
    /// the motion of the region as a whole is managed by a <see cref="RelativisticSystem"/>. Non-inertial forces
    /// like tidal forces and rotational forces are not transferred to objects inside the region, other forces
    /// like perturbations or external forces are also not transferred, the region is assumed to be inertial and
    /// self contained.
    /// </para>
    /// <para>
    /// When a <see cref="VisitorPhysics"/> visits the <see cref="VisitableBody"/>, it is cloned,
    /// creating a world instance and a region instance. The region instance is stripped of common visual / audio
    /// components like <see cref="MeshRenderer"/>, and moved to the <see cref="PhysicsScene"/>.
    /// </para>
    /// <para>
    /// Components that inherit <see cref="PhysicsRegionAware"/> are then updated according to their configurations.
    /// </para>
    /// <para>
    /// When a visitor leaves, the region instance is destroyed after the messages and <see cref="PhysicsRegionAware"/>
    /// methods are called.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(VisitableBody))]
    public class PhysicsRegion : MonoBehaviour
    {
        /// <summary>
        /// When each instance is active.
        /// </summary>
        public enum ActivationKind
        {
            /// <summary>
            /// Only the region instance is active.
            /// </summary>
            OnlyRegion,

            /// <summary>
            /// Only the world instance is active while outside a region, and only the region instance is active
            /// inside a region.
            /// </summary>
            Switch,

            /// <summary>
            /// Both instances are always active (note the region instance only exists while inside a region).
            /// </summary>
            Both,
        }



        public enum InstanceKind
        {
            World,
            Region,
        }



        /// <summary>
        /// Determines which instance controls the motion of both.
        /// </summary>
        public enum TransformSync
        {
            /// <summary>
            /// The region instance follows the world instance.
            /// </summary>
            SyncWithWorld,

            /// <summary>
            /// The world instance follows the region instance.
            /// </summary>
            SyncWithRegion,
        }



        /// <summary>
        /// Name for this <see cref="PhysicsRegion"/>'s <see cref="PhysicsScene"/>. Must be unique. Leave blank for a random name.
        /// </summary>
        [SerializeField]
        private string _sceneName = string.Empty;

        /// <summary>PhysX step in region seconds.</summary>
        [SerializeField]
        [Min(0), Tooltip("Max physics steps per simulate call.")]
        private double _unityPhysicsTimeStep = 1.0 / 90.0;

        /// <summary>Most PhysX steps per call to <see cref="Simulate"/>. Excess region time is dropped.</summary>
        [SerializeField]
        [Min(0), Tooltip("Max physics steps per simulate call.")]
        private int _maxStepsPerFrame = 8;

        /// <summary>Total region time dropped because of <see cref="_maxStepsPerFrame"/>, in region seconds.</summary>
        public double DroppedRegionTime { get; private set; }

        private Scene _scene;
        private PhysicsScene _physicsScene;
        private double _accumulatedRegionTime = 0.0;
        private int _wakefulCount = 0;

        private VisitableBody _visitableBody;

        /// <summary>
        /// Speed of light in the region.
        /// </summary>
        public double SpeedOfLight => _visitableBody.SpeedOfLight;
        public VisitorPhysics RegionRootWorldInstance;
        private VisitorPhysics _regionRootRegionInstance;

        /// <summary>Region-scene instance of <see cref="RegionRootWorldInstance"/>. Origin of region-local positions.</summary>
        public VisitorPhysics RegionRootInstance => _regionRootRegionInstance;
        private readonly Dictionary<VisitorPhysics, VisitorPhysics> _sceneTracking = new();


        public IReadOnlyCollection<VisitorPhysics> WorldInstances => _sceneTracking.Keys;
        public IReadOnlyCollection<VisitorPhysics> RegionInstances => _sceneTracking.Values;
        
        /// <summary>
        /// All the rigidbodies in the system.
        /// </summary>
        public IEnumerable<RelativisticRigidbody> Rigidbodies => RegionInstances
            .Select(i => i.RelativisticBody)
            .Where(rrb => rrb != null);



        private void Start()
        {
            _visitableBody = GetComponent<VisitableBody>();
        }



        /// <summary>
        /// Advances the region by <paramref name="regionDt"/> region seconds (host proper time divided by
        /// the region time scale). Runs at most <see cref="_maxStepsPerFrame"/> PhysX steps.
        /// </summary>
        public void Simulate(double regionDt)
        {
            if (_wakefulCount <= 0) return;
            _accumulatedRegionTime += regionDt;

            foreach (var worldInstance in WorldInstances)
            {
                worldInstance.PhysicsSync();
            }

            var steps = 0;
            while (_accumulatedRegionTime >= _unityPhysicsTimeStep && steps < _maxStepsPerFrame)
            {
                foreach (var rrb in Rigidbodies)
                {
                    rrb.PreStep(_unityPhysicsTimeStep);
                }

                _physicsScene.Simulate((float)_unityPhysicsTimeStep);

                foreach (var rrb in Rigidbodies)
                {
                    rrb.PostStep();
                }

                _accumulatedRegionTime -= _unityPhysicsTimeStep;
                steps++;
            }

            if (_accumulatedRegionTime >= _unityPhysicsTimeStep)
            {
                DroppedRegionTime += _accumulatedRegionTime;
                _accumulatedRegionTime = 0.0;
            }
        }



        private void LateUpdate()
        {
            foreach (var kvp in _sceneTracking)
            {
                switch (kvp.Value.TransformSync)
                {
                    case TransformSync.SyncWithWorld:
                        kvp.Key.Sync();
                        break;
                    case TransformSync.SyncWithRegion:
                        kvp.Value.Sync();
                        break;
                }
            }
        }



        internal bool TryInitialize()
        {
            if (string.IsNullOrWhiteSpace(_sceneName))
            {
                _sceneName = $"PhysicsRegion {Random.Range(int.MinValue, int.MaxValue)}";
            }

            if (!TryCreateScene())
            {
                Debug.LogWarning($"Unable to create physics region {_sceneName}");
                return false;
            }

            _regionRootRegionInstance = Add(RegionRootWorldInstance);

            return true;
        }



        internal VisitorPhysics Add(VisitorPhysics vp)
        {
            var regionInstance = Instantiate(vp.gameObject, new InstantiateParameters()
            {
                parent = _regionRootRegionInstance != null ? _regionRootRegionInstance.transform : null,
                scene = _scene,
                worldSpace = true,
            });
            var regionPhysics = regionInstance.GetComponent<VisitorPhysics>();
            _sceneTracking.Add(vp, regionPhysics);

            CallOnMatchingComponents<Renderer>(regionInstance, Destroy);
            CallOnMatchingComponents<AudioListener>(regionInstance, Destroy);
             // Destroy UniversalAdditionalCameraData before Camera
            CallOnMatchingComponents<UniversalAdditionalCameraData>(regionInstance, Destroy);
            CallOnMatchingComponents<Camera>(regionInstance, Destroy);

            vp.OtherInstance = regionPhysics;
            regionPhysics.OtherInstance = vp;

            CallOnMatchingComponents<PhysicsRegionAware>(vp.gameObject, pra => pra.EnterPhysicsRegion(this, InstanceKind.World));
            CallOnMatchingComponents<PhysicsRegionAware>(regionInstance, pra => pra.EnterPhysicsRegion(this, InstanceKind.Region));

            if (vp.Wakeful)
            {
                _wakefulCount++;
            }

            return regionPhysics;
        }



        internal void Remove(VisitorPhysics vp)
        {
            if (!_sceneTracking.Remove(vp, out var sceneInstance)) return;

            CallOnMatchingComponents<PhysicsRegionAware>(vp.gameObject, pra => pra.ExitPhysicsRegion());
            CallOnMatchingComponents<PhysicsRegionAware>(sceneInstance.gameObject, pra => pra.ExitPhysicsRegion());

            Destroy(sceneInstance.gameObject);

            vp.OtherInstance = null;

            if (vp.Wakeful)
            {
                _wakefulCount--;
            }
        }



        private bool TryCreateScene()
        {
            var parameters = new CreateSceneParameters(LocalPhysicsMode.Physics3D);
            var scene = SceneManager.CreateScene(_sceneName, parameters);

            if (!scene.IsValid())
            {
                Debug.LogWarning($"Unable to create scene {_sceneName}");
                return false;
            }

            _scene = scene;
            _physicsScene = _scene.GetPhysicsScene();

            return true;
        }



        private void CallOnMatchingComponents<T>(GameObject go, Action<T> action) where T : Component
        {
            foreach (var comp in go.GetComponentsInChildren<T>())
            {
                action(comp);
            }
        }



        private void OnDestroy()
        {
            SceneManager.UnloadSceneAsync(_scene);
        }
    }
}
