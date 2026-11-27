using System.IO;
using CopsAndRobbers.Phase0;
using Unity.AI.Navigation;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class ChasePrototypeTools
{
    public static void BuildMac()
    {
        CreateScene();
        Phase0Tools.TestPickupRaycast();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/ChasePrototype.unity" },
            locationPathName = "Builds/Mac/ChasePrototype.app",
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.Development
        });
        Debug.Log($"CHASE_BUILD result={report.summary.result} errors={report.summary.totalErrors}");
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Chase build failed");
    }

    [MenuItem("Chase Prototype/Create box map")]
    public static void CreateScene()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        var original = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Multiplayer Controller.prefab");
        var player = Object.Instantiate(original);
        player.name = "Chase Player";
        player.AddComponent<PlayerCaptureState>();
        var playerPrefab = PrefabUtility.SaveAsPrefabAsset(player, "Assets/Prefabs/Chase Player.prefab");
        Object.DestroyImmediate(player);

        var police = new GameObject("Police");
        police.AddComponent<NetworkObject>();
        police.AddComponent<NetworkTransform>();
        var agent = police.AddComponent<NavMeshAgent>();
        agent.radius = 1;
        agent.height = 5.8f;
        agent.speed = 5;
        agent.acceleration = 40;
        agent.angularSpeed = 360;
        agent.stoppingDistance = 1.8f;
        agent.enabled = false;
        var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        visual.name = "Police body";
        visual.transform.SetParent(police.transform, false);
        visual.transform.localPosition = Vector3.up * 2.9f;
        visual.transform.localScale = new Vector3(1.8f, 2.9f, 1.8f);
        police.AddComponent<PoliceNpc>();
        var policePrefab = PrefabUtility.SaveAsPrefabAsset(police, "Assets/Prefabs/Police.prefab");
        Object.DestroyImmediate(police);
        var itemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Item.prefab");

        const string listPath = "Assets/ChaseNetworkPrefabs.asset";
        var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(listPath);
        if (list == null) { list = ScriptableObject.CreateInstance<NetworkPrefabsList>(); AssetDatabase.CreateAsset(list, listPath); }
        // These are the three registered prefabs for this isolated scene only.
        var serializedList = new SerializedObject(list);
        serializedList.FindProperty("List").ClearArray();
        serializedList.ApplyModifiedPropertiesWithoutUndo();
        foreach (var prefab in new[] { playerPrefab, policePrefab, itemPrefab }) list.Add(new NetworkPrefab { Prefab = prefab });
        EditorUtility.SetDirty(list);

        var networkRoot = new GameObject("NetworkManager");
        var transport = networkRoot.AddComponent<UnityTransport>();
        var network = networkRoot.AddComponent<NetworkManager>();
        network.NetworkConfig.NetworkTransport = transport;
        network.NetworkConfig.PlayerPrefab = playerPrefab;
        network.NetworkConfig.ConnectionApproval = true;
        network.NetworkConfig.Prefabs.NetworkPrefabsLists.Clear();
        network.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(list);

        var spawn = new GameObject("Player spawn slots").AddComponent<PlayerSpawnManager>();
        var spawnConfig = new SerializedObject(spawn);
        var points = spawnConfig.FindProperty("_spawnPoints");
        points.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            var point = new GameObject("Spawn " + i).transform;
            point.SetParent(spawn.transform);
            point.position = new Vector3(-20 + i * 4.5f, 3.4f, -18);
            point.rotation = Quaternion.Euler(0, 30, 0);
            points.GetArrayElementAtIndex(i).objectReferenceValue = point;
        }
        spawnConfig.ApplyModifiedPropertiesWithoutUndo();
        var game = new GameObject("Game state");
        game.AddComponent<NetworkObject>();
        game.AddComponent<GameManager>();

        var geometry = new GameObject("Box arena");
        Box(geometry.transform, "Floor", new Vector3(0, -0.5f, 0), new Vector3(60, 1, 50));
        Box(geometry.transform, "West wall", new Vector3(-30, 4, 0), new Vector3(1, 8, 50));
        Box(geometry.transform, "East wall", new Vector3(30, 4, 0), new Vector3(1, 8, 50));
        Box(geometry.transform, "North wall", new Vector3(0, 4, 25), new Vector3(60, 8, 1));
        Box(geometry.transform, "South wall", new Vector3(0, 4, -25), new Vector3(60, 8, 1));
        Box(geometry.transform, "Sight-blocking wall", new Vector3(0, 3.5f, 0), new Vector3(2, 7, 16));
        Box(geometry.transform, "Low jump box", new Vector3(-12, 1.2f, -8), new Vector3(5, 2.4f, 5));
        Box(geometry.transform, "Cover box", new Vector3(15, 3.5f, 8), new Vector3(5, 7, 5));
        var surface = geometry.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        var arena = geometry.AddComponent<ChaseArena>();
        var arenaConfig = new SerializedObject(arena);
        arenaConfig.FindProperty("_policePrefab").objectReferenceValue = policePrefab;
        arenaConfig.FindProperty("_itemPrefab").objectReferenceValue = itemPrefab;
        arenaConfig.ApplyModifiedPropertiesWithoutUndo();
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.position = new Vector3(0, 40, -40);
        camera.transform.LookAt(Vector3.zero);
        camera.gameObject.AddComponent<AudioListener>();
        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
        RenderSettings.ambientLight = Color.gray;
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/ChasePrototype.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("CHASE_SETUP box scene and isolated prefabs saved");
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent);
        box.transform.position = position;
        box.transform.localScale = scale;
    }
}
