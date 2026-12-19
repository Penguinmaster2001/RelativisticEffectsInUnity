
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;



[RequireComponent(typeof(VisitableBody))]
public class PhysicsRegion : MonoBehaviour
{
    public enum ActivationKind : byte
    {
        None = 0b00,
        Region = 0b01,
        World = 0b10,
        Both = 0b11,
    }



    public enum InstanceKind : byte
    {
        World = ActivationKind.World,
        Region = ActivationKind.Region,
    }



    /// <summary>
    /// Determines which instance controls the motion of both.
    /// </summary>
    public enum TransformSync : byte
    {
        /// <summary>
        /// The region instance follows the world instance.
        /// </summary>
        SyncWithWorld = ActivationKind.World,

        /// <summary>
        /// The world instance follows the region instance.
        /// </summary>
        SyncWithRegion = ActivationKind.Region,
    }



    public string Name;
    private Scene _scene;
    private PhysicsScene _physicsScene;
    public VisitorPhysics RegionRoot;
    private VisitorPhysics _regionRootRegionInstance;
    private readonly Dictionary<VisitorPhysics, VisitorPhysics> _sceneTracking = new();


    public IReadOnlyCollection<VisitorPhysics> WorldInstances => _sceneTracking.Keys;
    public IReadOnlyCollection<VisitorPhysics> RegionInstances => _sceneTracking.Values;



    public void Simulate(float dt)
    {
        foreach (var worldInstance in WorldInstances)
        {
            worldInstance.PhysicsSync();
        }

        _physicsScene.Simulate(dt);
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
        if (string.IsNullOrWhiteSpace(Name))
        {
            Name = $"PhysicsRegion {Random.Range(int.MinValue, int.MaxValue)}";
        }

        if (!TryCreateScene())
        {
            Debug.LogWarning($"Unable to create physics region {Name}");
            return false;
        }

        _regionRootRegionInstance = Add(RegionRoot);

        return true;
    }



    public VisitorPhysics Add(VisitorPhysics vp)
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

        return regionPhysics;
    }



    public void Remove(VisitorPhysics vp)
    {
        if (_sceneTracking.Remove(vp, out var sceneInstance))
        {
            CallOnMatchingComponents<PhysicsRegionAware>(vp.gameObject, pra => pra.ExitPhysicsRegion());
            CallOnMatchingComponents<PhysicsRegionAware>(vp.gameObject, pra => pra.ExitPhysicsRegion());

            Destroy(sceneInstance.gameObject);
        }

        vp.OtherInstance = null;
    }



    private bool TryCreateScene()
    {
        var parameters = new CreateSceneParameters(LocalPhysicsMode.Physics3D);
        var scene = SceneManager.CreateScene(Name, parameters);

        if (!scene.IsValid())
        {
            Debug.LogWarning($"Unable to create scene {Name}");
            return false;
        }

        _scene = scene;
        _physicsScene = _scene.GetPhysicsScene();

        return true;
    }



    private void CallOnMatchingComponents<T>(GameObject go, Action<T> action) where T : Component
    {
        if (go.TryGetComponent<T>(out var co))
        {
            action(co);
        }

        foreach (var comp in go.GetComponentsInChildren<T>())
        {
            action(comp);
        }
    }
}
