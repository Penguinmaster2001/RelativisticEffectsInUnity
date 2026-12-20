
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace RelativisticEffectsInUnity
{
    [RequireComponent(typeof(VisitableBody))]
    public class PhysicsRegion : MonoBehaviour
    {
        public enum ActivationKind
        {
            OnlyRegion,
            Switch,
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
        private string _name = string.Empty;

        /// <summary>PhysX step in region seconds.</summary>
        [SerializeField]
        private double _unityPhysicsTimeStep = 1.0 / 90.0;

        /// <summary>Most PhysX steps per call to <see cref="Simulate"/>. Excess region time is dropped.</summary>
        [SerializeField]
        private int _maxStepsPerFrame = 8;

        /// <summary>Total region time dropped because of <see cref="_maxStepsPerFrame"/>, in region seconds.</summary>
        public double DroppedRegionTime { get; private set; }

        private Scene _scene;
        private PhysicsScene _physicsScene;
        private double _accumulatedRegionTime = 0.0;
        private int _wakefulCount = 0;

        private VisitableBody _visitableBody;
        public double SpeedOfLight => _visitableBody.SpeedOfLight;
        public VisitorPhysics RegionRoot;
        private VisitorPhysics _regionRootRegionInstance;

        /// <summary>Region-scene instance of <see cref="RegionRoot"/>. Origin of region-local positions.</summary>
        public VisitorPhysics RegionRootInstance => _regionRootRegionInstance;
        private readonly Dictionary<VisitorPhysics, VisitorPhysics> _sceneTracking = new();


        public IReadOnlyCollection<VisitorPhysics> WorldInstances => _sceneTracking.Keys;
        public IReadOnlyCollection<VisitorPhysics> RegionInstances => _sceneTracking.Values;
        public IEnumerable<RelativisticRigidbody> Rigidbodies => RegionInstances
            .Select(i => i.Rigidbody)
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
            if (string.IsNullOrWhiteSpace(_name))
            {
                _name = $"PhysicsRegion {Random.Range(int.MinValue, int.MaxValue)}";
            }

            if (!TryCreateScene())
            {
                Debug.LogWarning($"Unable to create physics region {_name}");
                return false;
            }

            _regionRootRegionInstance = Add(RegionRoot);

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
            var scene = SceneManager.CreateScene(_name, parameters);

            if (!scene.IsValid())
            {
                Debug.LogWarning($"Unable to create scene {_name}");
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
