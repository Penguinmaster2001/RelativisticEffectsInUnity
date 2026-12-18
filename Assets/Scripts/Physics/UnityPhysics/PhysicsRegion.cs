
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;



[RequireComponent(typeof(VisitableBody))]
public class PhysicsRegion : MonoBehaviour
{
    /// <summary>
    /// Determines how objects are synced in the physics region.
    /// </summary>
    public enum TransformSync
    {
        /// <summary>
        /// Objects outside the region are synced with objects inside
        /// </summary>
        SyncWithRegion,

        /// <summary>
        /// Objects inside the region are synced with objects inside.
        /// </summary>
        SyncWithGlobal,
    }



    public string Name;
    private Scene _scene;
    private PhysicsScene _physicsScene;
    private GameObject _rootRegion;
    private readonly Dictionary<GameObject, (TransformSync transformSync, GameObject go)> _sceneTracking = new();



    public void Simulate(float dt)
    {
        foreach (var kvp in _sceneTracking)
        {
            if (kvp.Value.transformSync == TransformSync.SyncWithGlobal)
            {
                kvp.Value.go.transform.SetPositionAndRotation(kvp.Key.transform.position, kvp.Key.transform.rotation);
            }
        }

        _physicsScene.Simulate(dt);
    }



    private void LateUpdate()
    {
        foreach (var kvp in _sceneTracking)
        {
            switch (kvp.Value.transformSync)
            {
                case TransformSync.SyncWithGlobal:
                    kvp.Value.go.transform.SetPositionAndRotation(kvp.Key.transform.position, kvp.Key.transform.rotation);
                    break;
                case TransformSync.SyncWithRegion:
                    kvp.Key.transform.SetPositionAndRotation(kvp.Value.go.transform.position, kvp.Value.go.transform.rotation);
                    break;
            }
        }
    }



    public bool TryInitialize(GameObject root)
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

        _rootRegion = Add(root, TransformSync.SyncWithGlobal);

        return true;
    }



    public GameObject Add(GameObject go, TransformSync transformSync = TransformSync.SyncWithGlobal)
    {
        var sceneInstance = Instantiate(go, new InstantiateParameters()
        {
            parent = _rootRegion != null ? _rootRegion.transform : null,
            scene = _scene,
            worldSpace = true,
        });

        Destroy(sceneInstance.GetComponent<Renderer>());
        foreach (var renderer in sceneInstance.GetComponentsInChildren<Renderer>())
        {
            Destroy(renderer);
        }

        print($"Adding {go.name}\t{go.transform.position}\t{sceneInstance.transform.position}");

        // sceneInstance.transform.SetParent(null, true);
        // SceneManager.MoveGameObjectToScene(sceneInstance, _scene);
        _sceneTracking.Add(go, (transformSync, sceneInstance));
        print($"Added {go.name}\t{go.transform.position}\t{sceneInstance.transform.position}");

        return sceneInstance;
    }



    public void Remove(GameObject go)
    {
        if (_sceneTracking.Remove(go, out var sceneInstance))
        {
            Destroy(sceneInstance.go);
        }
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
}
