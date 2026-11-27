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
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-chase-rebuild-scene") >= 0) CreateScene();
        Phase0Tools.TestPickupRaycast();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/ChasePrototype.unity" },
            locationPathName = "Builds/Mac/ChasePrototypeV2Parkour.app",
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
        var movement = new SerializedObject(player.GetComponent<PlayerMovement>());
        movement.FindProperty("_vaultEnabled").boolValue = true;
        movement.ApplyModifiedPropertiesWithoutUndo();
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
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        foreach (var side in new[] { -1, 1 })
        {
            var hand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hand.name = side < 0 ? "Left hand" : "Right hand";
            hand.transform.SetParent(visual.transform, false);
            hand.transform.localPosition = new Vector3(side * 0.48f, 0.2f, 0.04f);
            hand.transform.localScale = new Vector3(0.28f, 0.23f, 0.43f);
            Object.DestroyImmediate(hand.GetComponent<Collider>());
        }
        var direction = Box(police.transform, "Grab direction", new Vector3(0, 0.12f, 3.8f), new Vector3(1.25f, 0.06f, 6.2f));
        Object.DestroyImmediate(direction.GetComponent<Collider>());
        Tint(direction, "Warning", new Color(1f, 0.67f, 0.06f));
        direction.SetActive(false);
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
        Tint(Box(geometry.transform, "Floor", new Vector3(0, -0.5f, 0), new Vector3(60, 1, 50)), "Floor", new Color(0.64f, 0.74f, 0.78f));
        Box(geometry.transform, "West wall", new Vector3(-30, 4, 0), new Vector3(1, 8, 50));
        Box(geometry.transform, "East wall", new Vector3(30, 4, 0), new Vector3(1, 8, 50));
        Box(geometry.transform, "North wall", new Vector3(0, 4, 25), new Vector3(60, 8, 1));
        Box(geometry.transform, "South wall", new Vector3(0, 4, -25), new Vector3(60, 8, 1));
        Tint(Box(geometry.transform, "Sight-blocking wall", new Vector3(0, 3.5f, 0), new Vector3(2, 7, 16)), "Cover", new Color(0.27f, 0.47f, 0.61f));
        var vault = Box(geometry.transform, "Orange vault wall", new Vector3(-12, 1.1f, -8), new Vector3(7, 2.2f, 1.05f));
        vault.AddComponent<VaultObstacle>();
        Tint(vault, "Vault", new Color(0.95f, 0.44f, 0.12f));
        var secondVault = Box(geometry.transform, "Orange vault wall east", new Vector3(18, 1.1f, -15), new Vector3(1.05f, 2.2f, 7));
        secondVault.AddComponent<VaultObstacle>();
        Tint(secondVault, "Vault", new Color(0.95f, 0.44f, 0.12f));
        Tint(Box(geometry.transform, "Cover box", new Vector3(15, 3.5f, 8), new Vector3(5, 7, 5)), "Cover", new Color(0.27f, 0.47f, 0.61f));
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

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent);
        box.transform.position = position;
        box.transform.localScale = scale;
        return box;
    }

    private static void Tint(GameObject mesh, string name, Color color)
    {
        string path = $"Assets/Settings/Chase{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            AssetDatabase.CreateAsset(material, path);
        }
        mesh.GetComponent<Renderer>().sharedMaterial = material;
    }
}
