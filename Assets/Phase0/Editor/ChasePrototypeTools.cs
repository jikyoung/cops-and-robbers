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

public static partial class ChasePrototypeTools
{
    private const string ChaseScene = "Assets/Scenes/ChasePrototype.unity";

    public static void BuildMac()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-chase-rebuild-scene") >= 0) CreateScene();
        BuildMacScene(ChaseScene, "NeighborhoodChase");
    }

    public static void BuildMainNeighborhoodMac() => BuildMacScene(MainNeighborhoodScene, "MainNeighborhoodRamps");

    private static void BuildMacScene(string scene, string appName, bool standaloneSolo = false)
    {
        Phase0Tools.TestPickupRaycast();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { scene },
            locationPathName = $"Builds/Mac/{appName}.app",
            target = BuildTarget.StandaloneOSX,
            // Keep opt-in local play checks in the exact player we hand to the tester.
            // The native release player omits the development watermark and profiler connection.
            options = standaloneSolo ? BuildOptions.None : BuildOptions.Development,
            extraScriptingDefines = standaloneSolo ? new[] { "DEVELOPMENT_BUILD" } : new string[0]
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
        DressPlayer(player);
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
        var body = new GameObject("Police body").transform;
        body.SetParent(police.transform, false);
        body.localPosition = Vector3.up * 2.9f;
        DressPolice(body);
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
        game.AddComponent<CoreRound>();

        var geometry = new GameObject("Box arena");
        Tint(Box(geometry.transform, "Floor", new Vector3(0, -0.5f, 0), new Vector3(84, 1, 70)), "Floor", new Color(0.64f, 0.74f, 0.78f));
        Box(geometry.transform, "West wall", new Vector3(-42, 4, 0), new Vector3(1, 8, 70));
        Box(geometry.transform, "East wall", new Vector3(42, 4, 0), new Vector3(1, 8, 70));
        Box(geometry.transform, "North wall", new Vector3(0, 4, 35), new Vector3(84, 8, 1));
        Box(geometry.transform, "South wall", new Vector3(0, 4, -35), new Vector3(84, 8, 1));
        Tint(Box(geometry.transform, "Sight-blocking wall", new Vector3(0, 3.5f, 0), new Vector3(2, 7, 16)), "Cover", new Color(0.27f, 0.47f, 0.61f));
        var vault = Box(geometry.transform, "Orange climb wall", new Vector3(-12, 3.25f, -8), new Vector3(7, 6.5f, 1.05f));
        Tint(vault, "Vault", new Color(0.95f, 0.44f, 0.12f));
        var jump = Box(geometry.transform, "Yellow jump barrier", new Vector3(-21, 1.1f, -9), new Vector3(5, 2.2f, 1.05f));
        Tint(jump, "Warning", new Color(1f, 0.67f, 0.06f));
        Tint(Box(geometry.transform, "Cover box", new Vector3(15, 3.5f, 8), new Vector3(5, 7, 5)), "Cover", new Color(0.27f, 0.47f, 0.61f));
        DressArena(geometry.transform);
        AddPlanter(geometry.transform);
        AddNeighborhood(geometry.transform);
        AddParkourPractice(geometry.transform);
        var surface = geometry.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        var arena = geometry.AddComponent<ChaseArena>();
        var arenaConfig = new SerializedObject(arena);
        arenaConfig.FindProperty("_policePrefab").objectReferenceValue = policePrefab;
        arenaConfig.FindProperty("_itemPrefab").objectReferenceValue = itemPrefab;
        arenaConfig.FindProperty("_jail").objectReferenceValue = AddJail(geometry.transform);
        arenaConfig.FindProperty("_neighborhood").objectReferenceValue = AddNeighborhoodChase(geometry.transform);
        arenaConfig.ApplyModifiedPropertiesWithoutUndo();
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.position = new Vector3(0, 40, -40);
        camera.transform.LookAt(Vector3.zero);
        camera.gameObject.AddComponent<AudioListener>();
        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Hard;
        light.shadowStrength = 0.60f;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
        LightNeighborhood(light);
        RenderSettings.ambientLight = Color.gray;
        EditorSceneManager.SaveScene(scene, ChaseScene);
        AssetDatabase.SaveAssets();
        Debug.Log("CHASE_SETUP box scene and isolated prefabs saved");
    }

    private static Transform AddJail(Transform arena)
    {
        const string finishes = "Assets/ChaseArt/Finishes/";
        var jail = new GameObject("Jail").transform;
        jail.SetParent(arena, false);
        jail.localPosition = new Vector3(-30, 0, 24);
        var railMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Blue masonry.mat");
        var markerMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Painted curb.mat");
        foreach (int side in new[] { -1, 1 })
        {
            var rail = Box(jail, "Jail side", jail.position + new Vector3(side * 5.5f, 1.35f, 0), new Vector3(0.45f, 2.7f, 8.5f));
            rail.GetComponent<Renderer>().sharedMaterial = railMaterial;
            var end = Box(jail, "Jail end", jail.position + new Vector3(0, 1.35f, side * 4.25f), new Vector3(11.45f, 2.7f, 0.45f));
            end.GetComponent<Renderer>().sharedMaterial = railMaterial;
            var marker = Box(jail, "Rescue pad", jail.position + new Vector3(side * 8.5f, 0.035f, 0), new Vector3(3.8f, 0.06f, 3.8f));
            marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
            Object.DestroyImmediate(marker.GetComponent<Collider>());
        }
        var approach = Box(jail, "Jail approach fence", jail.position + new Vector3(12.5f, 1.5f, 0), new Vector3(0.8f, 3, 7));
        approach.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Fence green.mat");
        return jail;
    }

    private static void AddParkourPractice(Transform arena)
    {
        const string finishes = "Assets/ChaseArt/Finishes/";
        var fence = Box(arena, "Practice fence", new Vector3(-32, 1.5f, -29), new Vector3(0.8f, 3, 6.4f));
        fence.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Fence green.mat");
        var planter = Box(arena, "Practice planter", new Vector3(-24, 1.6f, -29), new Vector3(6, 3.2f, 6.4f));
        planter.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Blue masonry.mat");
        var rim = Box(planter.transform, "Practice planter rim", new Vector3(-24, 3.06f, -29), new Vector3(1.01f, 0.065f, 1.01f));
        rim.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Chalk ivory.mat");
        Object.DestroyImmediate(rim.GetComponent<Collider>());
        var crate = Box(arena, "Practice crate", new Vector3(-18, 3.4f, -29), new Vector3(6, 6.8f, 6.4f));
        crate.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Chestnut.mat");
    }

    private static void AddNeighborhood(Transform arena)
    {
        const string finishes = "Assets/ChaseArt/Finishes/";
        var lane = arena.Find("Playground Lane");
        foreach (string name in new[] { "West house", "East house" })
        {
            var house = lane.Find(name);
            var bounds = house.GetComponentInChildren<Renderer>().bounds;
            var collider = new GameObject(name + " collision").AddComponent<BoxCollider>();
            collider.transform.SetParent(arena, false);
            collider.transform.position = bounds.center;
            collider.size = bounds.size;
        }

        var alleyCurb = Box(arena, "House alley jump curb", new Vector3(26, 0.925f, -4), new Vector3(7.6f, 1.85f, 1.65f));
        alleyCurb.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Painted curb.mat");
        var cover = Box(arena, "Playground cover", new Vector3(-29, 3.5f, 17), new Vector3(5, 7, 3));
        cover.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Blue masonry.mat");

        var wallMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Garden wall.mat");
        var south = Box(arena, "Dead-end south wall", new Vector3(36.75f, 4, 15), new Vector3(11.5f, 8, 1));
        var north = Box(arena, "Dead-end north wall", new Vector3(36.75f, 4, 23), new Vector3(11.5f, 8, 1));
        south.GetComponent<Renderer>().sharedMaterial = wallMaterial;
        north.GetComponent<Renderer>().sharedMaterial = wallMaterial;
    }

    internal static void AddPlanter(Transform arena)
    {
        var finishes = "Assets/ChaseArt/Finishes/";
        var planter = Box(arena, "Planter shortcut", new Vector3(-17, 0.925f, 5.5f), new Vector3(9, 1.85f, 2.5f));
        planter.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Blue masonry.mat");

        // The planter is the only collision shape. The trim and planting sit inside its outline.
        var rim = Box(planter.transform, "Stone rim", new Vector3(-17, 1.70f, 5.5f), new Vector3(1.002f, 0.13f, 1.004f));
        rim.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Chalk ivory.mat");
        Object.DestroyImmediate(rim.GetComponent<Collider>());
        var plants = Box(planter.transform, "Low planting", new Vector3(-17, 1.765f, 5.5f), new Vector3(0.89f, 0.103f, 0.74f));
        plants.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(finishes + "Fern jacket.mat");
        Object.DestroyImmediate(plants.GetComponent<Collider>());
    }

    private static GameObject Art(string name, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/ChaseArt/{name}.prefab");
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
    }

    internal static void DressPolice(Transform body)
    {
        var officer = Art("Officer", body);
        officer.transform.localPosition = Vector3.down * 2.9f;
    }

    internal static void DressPlayer(GameObject player)
    {
        foreach (var mesh in player.GetComponentsInChildren<MeshRenderer>(true))
            mesh.enabled = false;
        var runner = Art("Runner", player.transform);
        runner.transform.localPosition = Vector3.down;
        foreach (Transform child in runner.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = player.layer;
        var colors = new SerializedObject(player.GetComponent<PlayerColour>());
        colors.FindProperty("_headRenderer").objectReferenceValue = runner.GetComponent<ChaseCharacterView>().Accent;
        colors.ApplyModifiedPropertiesWithoutUndo();
    }

    internal static void DressArena(Transform arena)
    {
        Art("Playground Lane", arena);
        foreach (Transform part in arena)
        {
            if (part.name == "North wall") part.GetComponent<Renderer>().enabled = false;
            string finish = part.name switch
            {
                "Floor" => "Pavement",
                "Sight-blocking wall" or "Cover box" => "Blue masonry",
                "Orange climb wall" => "Clay wall",
                "Yellow jump barrier" => "Painted curb",
                _ when part.name.EndsWith(" wall") => "Garden wall",
                _ => null
            };
            if (finish != null)
                part.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"Assets/ChaseArt/Finishes/{finish}.mat");
        }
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
