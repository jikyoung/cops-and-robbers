using System.Collections.Generic;
using System.Linq;
using CopsAndRobbers.Phase0;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static partial class ChasePrototypeTools
{
    private const string MainNeighborhoodScene = "Assets/Scenes/MainNeighborhood.unity";
    private const string MainRampMeshPath = "Assets/ChaseArt/MainNeighborhoodApproaches.asset";

    [MenuItem("Chase Prototype/Build main neighborhood scene")]
    public static void CreateMainNeighborhood()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ChaseScene);
        var arena = GameObject.Find("Box arena").transform;
        AuditBaseline(arena);

        var floor = arena.Find("Floor");
        floor.position = new Vector3(10, -0.5f, 6);
        floor.localScale = new Vector3(136, 1, 112);

        foreach (string name in new[] { "West wall", "East wall", "North wall", "South wall" })
            Object.DestroyImmediate(arena.Find(name).gameObject);
        var originalDistrict = arena.Find("Neighborhood chase");
        var oldBoundaries = new List<GameObject>();
        foreach (Transform child in originalDistrict)
            if (child.name == "Airborne boundary") oldBoundaries.Add(child.gameObject);
        foreach (var boundary in oldBoundaries) Object.DestroyImmediate(boundary);
        ReplaceOriginalApproaches(arena, originalDistrict);

        var blockout = new GameObject("Main neighborhood blockout").transform;
        blockout.SetParent(arena, false);
        AddMainStreets(blockout);
        AddBackyards(blockout);
        AddLandmarks(blockout);
        SetMainPatrol(arena);

        // The preserved backdrop in the small map now sits inside bounds, behind a solid garden wall.
        var parkFinishes = originalDistrict.Find("Playground lane finishes");
        var backdrop = parkFinishes.Find("House beyond the garden wall");
        backdrop.gameObject.SetActive(false);
        GroundBox(blockout, "Playground garden wall", new Vector3(-42, 6.25f, 17),
            new Vector3(1, 12.5f, 19.5f), Finish("Clay wall"));
        var parkAccess = parkFinishes.Find("Garden gate");
        parkAccess.gameObject.SetActive(false);
        foreach (Transform part in parkFinishes)
            if (part.name is "Gate panels" or "Gate handle") part.gameObject.SetActive(false);

        AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(MainRampMeshPath));
        if (!EditorSceneManager.SaveScene(scene, MainNeighborhoodScene))
            throw new System.InvalidOperationException("Could not save the main neighborhood scene");
        Debug.Log("NEIGHBORHOOD_SETUP saved MainNeighborhood with the original chase scene preserved");
    }

    private static void AddMainStreets(Transform parent)
    {
        var wall = Finish("Garden wall");
        GroundBox(parent, "West boundary", new Vector3(-58, 10, 6), new Vector3(1, 20, 112), wall);
        GroundBox(parent, "East boundary", new Vector3(78, 10, 6), new Vector3(1, 20, 112), wall);
        GroundBox(parent, "South boundary", new Vector3(10, 10, -50), new Vector3(136, 20, 1), wall);
        GroundBox(parent, "North boundary", new Vector3(10, 10, 62), new Vector3(136, 20, 1), wall);
        var road = Finish("Dark trim");
        Trim(parent, "South lane pavement", new Vector3(9, 0.025f, -20), new Vector3(103, 0.05f, 8), road);
        Trim(parent, "East lane pavement", new Vector3(45.5f, 0.025f, 2), new Vector3(5.5f, 0.05f, 45), road);
        Trim(parent, "North street pavement", new Vector3(9, 0.025f, 37), new Vector3(123, 0.05f, 9), road);
        var brick = Finish("Clay wall");
        GroundBox(parent, "West residences", new Vector3(-53, 7, -8), new Vector3(9, 14, 35), brick);
        GroundBox(parent, "South residences west", new Vector3(-27, 7, -43), new Vector3(35, 14, 12), brick);
        GroundBox(parent, "South residences east", new Vector3(32, 7, -43), new Vector3(53, 14, 12), brick);
        GroundBox(parent, "School site", new Vector3(49, 7, 52), new Vector3(47, 14, 16), Finish("Blue masonry"));
        GroundBox(parent, "Shop site", new Vector3(-25, 7, 52), new Vector3(50, 14, 16), Finish("Chestnut"));
    }

    private static void AddBackyards(Transform parent)
    {
        var yard = new GameObject("Backyards").transform;
        yard.SetParent(parent, false);
        var hedge = Finish("Fence green");
        var blue = Finish("Blue masonry");
        var clay = Finish("Clay wall");
        var marker = Finish("Painted curb");
        Trim(yard, "Covered passage paving", new Vector3(53, 0.045f, 3), new Vector3(4.4f, 0.04f, 29), Finish("Pavement"));
        GroundBox(yard, "West sight screen", new Vector3(49.5f, 5.75f, 3), new Vector3(1.8f, 11.5f, 28), hedge);
        GroundBox(yard, "East sight screen", new Vector3(56.5f, 5.75f, 7), new Vector3(1.5f, 11.5f, 18), hedge);
        GroundBox(yard, "Yard fence", new Vector3(63, 1.5f, -10), new Vector3(9, 3, 0.8f), hedge);
        var patio = GroundBox(yard, "Yard patio", new Vector3(63, 1.6f, 1), new Vector3(10, 3.2f, 8), blue);
        var shed = GroundBox(yard, "Shed roof", new Vector3(63, 3.35f, 9), new Vector3(10, 6.7f, 8), clay);
        Trim(yard, "Patio climb edge", new Vector3(63, 3.1f, -3.04f), new Vector3(10, 0.18f, 0.08f), marker);
        Trim(yard, "Shed climb edge", new Vector3(63, 6.6f, 4.96f), new Vector3(10, 0.18f, 0.08f), marker);
        Physics.SyncTransforms();
        SolidApproach(yard, "Patio east ramp", new Vector3(75, 0, 1), patio.GetComponent<BoxCollider>(), 5.2f, Finish("Pavement"));
        SolidApproach(yard, "Shed north ramp", new Vector3(63, 0, 27), shed.GetComponent<BoxCollider>(), 5.5f, Finish("Pavement"));
    }

    private static void ReplaceOriginalApproaches(Transform arena, Transform district)
    {
        foreach (var (name, platform, foot, width) in new (string, Transform, Vector3, float)[]
        {
            ("Court service ramp", arena.Find("Cover box"), new Vector3(30, 0, 8), 4.4f),
            ("West house roof access", arena.Find("West house collision"), new Vector3(18.5f, 0, -22.5f), 4.2f),
            ("East house roof access", arena.Find("East house collision"), new Vector3(33.5f, 0, -22.5f), 4.2f),
            ("Crate loading ramp", arena.Find("Practice crate"), new Vector3(-18, 0, -16.6f), 4.2f),
            ("Raised planter steps", arena.Find("Practice planter"), new Vector3(-24, 0, -18.6f), 4.2f),
            ("Terracotta wall access", district.Find("Terracotta wall coping"), new Vector3(2.5f, 0, -11), 2.8f),
            ("Center wall access", district.Find("Center wall landing"), new Vector3(0, 0, 19.2f), 3.2f)
        })
        {
            var oldRamp = district.Find(name);
            var material = oldRamp.GetComponent<Renderer>().sharedMaterial;
            Object.DestroyImmediate(oldRamp.gameObject);
            SolidApproach(district, name, foot, platform.GetComponent<BoxCollider>(), width, material);
        }
    }

    private static GameObject SolidApproach(Transform parent, string name, Vector3 foot, BoxCollider platform, float width,
        Material material, string meshAssetPath = MainRampMeshPath)
    {
        // Level the capsule before it can hit the platform face and overlap the deck at its exact height.
        const float landingBeforeEdge = 2.05f;
        const float deckOverlap = 0.42f;
        Bounds bounds = platform.bounds;
        Vector3 edge = bounds.ClosestPoint(new Vector3(foot.x, bounds.max.y, foot.z));
        var span = Vector3.ProjectOnPlane(edge - foot, Vector3.up);
        var rise = new Vector3(landingBeforeEdge - span.magnitude, bounds.max.y - foot.y, 0);
        var mesh = SaveApproachMesh(BuildApproachMesh(name, rise, -span.magnitude - deckOverlap, width), meshAssetPath);
        var ramp = new GameObject(name);
        ramp.transform.SetParent(parent, false);
        ramp.transform.SetPositionAndRotation(foot, Quaternion.FromToRotation(Vector3.left, span));
        ramp.AddComponent<MeshFilter>().sharedMesh = mesh;
        ramp.AddComponent<MeshRenderer>().sharedMaterial = material;
        ramp.AddComponent<MeshCollider>().sharedMesh = mesh;
        return ramp;
    }

    private static Mesh SaveApproachMesh(Mesh mesh, string path)
    {
        if (AssetDatabase.LoadMainAssetAtPath(path) == null)
            AssetDatabase.CreateAsset(new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(path) }, path);

        var existing = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>()
            .FirstOrDefault(candidate => candidate.name == mesh.name);
        if (existing == null)
        {
            AssetDatabase.AddObjectToAsset(mesh, path);
            return mesh;
        }

        EditorUtility.CopySerialized(mesh, existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }

    private static void AddLandmarks(Transform parent)
    {
        Sign(parent, "PLAYGROUND", new Vector3(-33, 4.3f, 2), 0, 12, "Blue masonry");
        Sign(parent, "HOMES / BACKYARDS  >", new Vector3(5, 4.3f, -15), 0, 17, "Blue masonry");
        Sign(parent, "STREET", new Vector3(45.5f, 4.3f, -15), 0, 7, "Blue masonry");
        Sign(parent, "COVERED WALK", new Vector3(53, 4.3f, -15), 0, 8, "Fence green");
        Sign(parent, "BACKYARD  /  SPACE", new Vector3(63, 3.7f, -10.5f), 0, 8.5f, "Clay wall");
        Sign(parent, "<  JAIL", new Vector3(55, 4.3f, 33), 0, 8, "Blue masonry");
        Sign(parent, "JAIL", new Vector3(-30, 4.25f, 23.8f), 180, 9, "Blue masonry");
        Sign(parent, "SHOPS", new Vector3(-25, 6, 43.93f), 0, 10, "Chestnut");
        Sign(parent, "SCHOOL", new Vector3(49, 6, 43.93f), 0, 10, "Blue masonry");
    }

    private static void Sign(Transform parent, string label, Vector3 centre, float yaw, float width, string finish)
    {
        var panel = Trim(parent, label + " sign", centre, new Vector3(width, 1.5f, 0.2f), Finish(finish));
        panel.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var text = new GameObject(label).AddComponent<TextMesh>();
        text.transform.SetParent(parent, false);
        text.transform.SetPositionAndRotation(centre - panel.transform.forward * 0.112f, panel.transform.rotation);
        text.text = label;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 72;
        text.characterSize = 0.075f;
        text.color = Color.white;
    }

    private static void SetMainPatrol(Transform arena)
    {
        var route = new GameObject("Main map patrol").transform;
        route.SetParent(arena, false);
        foreach (var (name, position) in new (string, Vector3)[]
        {
            ("Police post", new Vector3(10, 0, 8)),
            ("Court platform", new Vector3(15, 7, 8)),
            ("West roof", new Vector3(18.5f, 7.735f, -4)),
            ("East roof", new Vector3(33.5f, 7.735f, -4)),
            ("Housing corner", new Vector3(42, 0, -20)),
            ("Backyard junction", new Vector3(55, 0, -17)),
            ("Covered walk", new Vector3(53, 0, 9)),
            ("East yard", new Vector3(72, 0, 17)),
            ("Yard patio", new Vector3(63, 3.2f, 1)),
            ("Shed roof", new Vector3(63, 6.7f, 9)),
            ("North street", new Vector3(40, 0, 37)),
            ("North passage", new Vector3(12, 0, 52)),
            ("Jail street", new Vector3(-24, 0, 36)),
            ("Jail west approach", new Vector3(-38.5f, 0, 28)),
            ("West lane", new Vector3(-47, 0, 15)),
            ("Playground terrace", new Vector3(-29, 7, 17)),
            ("Playground lane", new Vector3(-33, 0, 2)),
            ("Terracotta wall", new Vector3(-12, 6.5f, -8)),
            ("Raised planter", new Vector3(-24, 3.2f, -29)),
            ("Crate", new Vector3(-18, 6.8f, -29)),
            ("Central wall", new Vector3(0, 7, 5))
        })
        {
            var point = new GameObject(name).transform;
            point.SetParent(route, false);
            point.position = position;
        }
        var arenaConfig = new SerializedObject(arena.GetComponent<ChaseArena>());
        arenaConfig.FindProperty("_patrolWaypoints").objectReferenceValue = route;
        arenaConfig.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AuditBaseline(Transform arena)
    {
        var surface = arena.GetComponent<NavMeshSurface>();
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        var route = new[]
        {
            new Vector3(15, 7, 8), new Vector3(18.5f, 7.735f, -4), new Vector3(33.5f, 7.735f, -4),
            new Vector3(-18, 6.8f, -29), new Vector3(-24, 3.2f, -29), new Vector3(-12, 6.5f, -8),
            new Vector3(-29, 7, 17), new Vector3(0, 7, 5)
        };
        var path = new NavMeshPath();
        float patrolLength = 0;
        for (int i = 0; i < route.Length; i++)
        {
            if (!NavMesh.CalculatePath(route[i], route[(i + 1) % route.Length], NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
                throw new System.InvalidOperationException($"Original patrol segment {i + 1} is disconnected");
            var corners = path.corners;
            for (int corner = 1; corner < corners.Length; corner++)
                patrolLength += Vector3.Distance(corners[corner - 1], corners[corner]);
        }
        var floor = arena.Find("Floor");
        Debug.Log($"NEIGHBORHOOD_BASELINE floor={floor.localScale.x}x{floor.localScale.z} patrol={patrolLength:F1} units, {route.Length} posts, {patrolLength / 5f:F1}s at speed 5");
        surface.RemoveData();
    }
}
