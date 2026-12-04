using System.Linq;
using CopsAndRobbers.Phase0;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class ChasePrototypeTools
{
    private const string DoranScene = "Assets/Scenes/DoranVillageA01.unity";
    private const string DoranApproaches = "Assets/ChaseArt/DoranVillageA01Approaches.asset";
    private const float DoranFirstWallHeight = 4.7f;
    private const float DoranRoofHeight = 9.4f;
    private const float DoranStairFoot = 38.5f;

    public static void BuildDoranVillageMac()
    {
        if (!System.IO.File.Exists(DoranScene) ||
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-doran-rebuild-scene") >= 0)
            CreateDoranVillage();
        BuildMacScene(DoranScene, "DoranVillageA01Parkour");
    }

    [MenuItem("Chase Prototype/Create Doran Village A-01 test scene")]
    public static void CreateDoranVillage()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(MainNeighborhoodScene);
        var arena = GameObject.Find("Box arena").transform;
        var jail = arena.Find("Jail");
        var floor = arena.Find("Floor");
        var layout = DoranGroup(arena, "Doran Village A-01");
        var park = DoranGroup(layout, "Children's park");
        var slide = Object.Instantiate(arena.Find("Playground Lane").Find("Slide").gameObject, park);
        slide.name = "Playground slide";
        slide.transform.SetPositionAndRotation(new Vector3(10.5f, 0.06f, -7), Quaternion.Euler(0, -32, 0));
        var slideMeshes = slide.GetComponentsInChildren<MeshFilter>().Where(filter => filter.sharedMesh != null).ToArray();
        float slideLeft = slideMeshes.Min(filter => filter.GetComponent<MeshRenderer>().bounds.min.x);
        slide.transform.position += Vector3.right * Mathf.Max(0, 4.25f - slideLeft);
        foreach (var filter in slideMeshes)
        {
            var source = filter.sharedMesh;
            // The original model is not CPU-readable in a player. Bake the same shape locally for runtime navigation.
            var colliderMesh = new Mesh
            {
                name = $"Slide collision ({source.name})",
                indexFormat = source.indexFormat,
                vertices = source.vertices,
                triangles = source.triangles
            };
            colliderMesh.RecalculateBounds();
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = SaveApproachMesh(colliderMesh, DoranApproaches);
        }

        foreach (var child in arena.Cast<Transform>().ToArray())
            if (child != floor && child != jail && child != layout) Object.DestroyImmediate(child.gameObject);
        floor.position = new Vector3(0, -0.5f, 0);
        floor.localScale = new Vector3(160, 1, 120);
        jail.position = new Vector3(44, 0, 42);

        AddDoranBoundary(layout);
        AddDoranPark(park, slide.transform.position.x);
        AddDoranAlley(DoranGroup(layout, "Red brick alleys"));
        AddDoranRooftops(DoranGroup(layout, "Rooftops and terrace"));
        AddDoranRoutes(layout);
        AddDoranPatrol(arena, layout);

        var spawn = GameObject.Find("Player spawn slots").transform;
        for (int i = 0; i < spawn.childCount; i++)
        {
            var slot = spawn.GetChild(i);
            slot.SetPositionAndRotation(new Vector3(i * 4.3f, 3.4f, -43), Quaternion.identity);
        }

        Sign(layout, "DORAN VILLAGE  /  A-01", new Vector3(0, 5, -38), 0, 20, "Dark trim");
        Sign(layout, "ALLEY", new Vector3(-34, 4.1f, -27), 0, 9, "Fence green");
        Sign(layout, "PARK", new Vector3(0, 4.5f, -29), 0, 10, "Chestnut");
        Sign(layout, "ROOFTOPS  /  SPACE", new Vector3(29, 3.45f, -11.34f), 0, 9, "Blue masonry");
        Sign(layout, "NORTH SQUARE", new Vector3(0, 4.4f, 44), 0, 15, "Dark trim");

        AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(DoranApproaches));
        if (!EditorSceneManager.SaveScene(scene, DoranScene))
            throw new System.InvalidOperationException("Could not save Doran Village A-01");
        Debug.Log("DORAN_SETUP floor=160x120 scene=DoranVillageA01");
    }

    private static void AddDoranBoundary(Transform layout)
    {
        var edge = DoranGroup(layout, "Blockout boundaries");
        var neutral = Finish("Garden wall");
        foreach (int side in new[] { -1, 1 })
        {
            GroundBox(edge, "East-west boundary", new Vector3(side * 80, 8, 0), new Vector3(1, 16, 120), neutral);
            GroundBox(edge, "North-south boundary", new Vector3(0, 8, side * 60), new Vector3(160, 16, 1), neutral);
        }
        foreach (float z in new[] { -33f, 4f, 43f })
        {
            GroundBox(edge, "West edge volume", new Vector3(-68, 7, z), new Vector3(14, 14, 20), neutral);
            GroundBox(edge, "East edge volume", new Vector3(69, 7, z - 6), new Vector3(13, 14, 20), neutral);
        }
        Trim(layout, "South square", new Vector3(0, 0.025f, -43), new Vector3(71, 0.05f, 12), Finish("Chalk ivory"));
        Trim(layout, "North square", new Vector3(0, 0.025f, 42), new Vector3(82, 0.05f, 12), Finish("Chalk ivory"));
    }

    private static void AddDoranPark(Transform park, float slideX)
    {
        var green = Finish("Court rubber");
        var brick = Finish("Clay wall");
        var trim = Finish("Painted curb");
        Trim(park, "Park surface", new Vector3(0, 0.024f, -1), new Vector3(33, 0.045f, 69), green);
        GroundBox(park, "West park planter", new Vector3(-10.5f, 0.9f, -9), new Vector3(7, 1.8f, 9), brick);
        GroundBox(park, "East park planter", new Vector3(11, 0.9f, 19), new Vector3(8, 1.8f, 8), brick);
        GroundBox(park, "Low playground platform", new Vector3(slideX, 0.65f, -11), new Vector3(7, 1.3f, 7), trim);
        GroundBox(park, "Playground screen", new Vector3(-13, 2.9f, 19), new Vector3(1.4f, 5.8f, 11), Finish("Blue masonry"));
        GroundBox(park, "Sandbox", new Vector3(-10.5f, 0.32f, 5), new Vector3(7, 0.64f, 7), Finish("Ochre canvas"));
        foreach (float z in new[] { -23f, 26f })
            GroundBox(park, "Park bench", new Vector3(8, 0.82f, z), new Vector3(2.3f, 1.64f, 6), Finish("Chestnut"));
    }

    private static void AddDoranAlley(Transform alley)
    {
        var brick = Finish("Clay wall");
        var coping = Finish("Clay coping");
        foreach (float z in new[] { -12f, 18f })
        {
            var home = GroundBox(alley, "Brick house", new Vector3(-23, 6.5f, z), new Vector3(10, 13, 24), brick);
            Trim(alley, "Brick house cornice", home.transform.position + new Vector3(0, 6.46f, 0),
                new Vector3(10.14f, 0.09f, 24.12f), coping);
        }
        foreach (float z in new[] { -15f, 20f })
            GroundBox(alley, "Facing brick house", new Vector3(-47, 6.5f, z), new Vector3(12, 13, 23), coping);
        GroundBox(alley, "Alley baffle", new Vector3(-32, 3.55f, 3), new Vector3(3.0f, 7.1f, 8), Finish("Garden wall"));
        GroundBox(alley, "Pocket screen", new Vector3(-45.5f, 2.6f, 2), new Vector3(1.3f, 5.2f, 6), brick);
        GroundBox(alley, "Pocket planter", new Vector3(-42.5f, 0.9f, 12), new Vector3(2.4f, 1.8f, 6), Finish("Blue masonry"));
    }

    private static void AddDoranRooftops(Transform rooftops)
    {
        var blue = Finish("Blue masonry");
        var edge = Finish("Cloud blue");
        var clay = Finish("Clay wall");
        GroundBox(rooftops, "Low yard curb", new Vector3(29, 0.725f, -26), new Vector3(9, 1.45f, 0.8f), Finish("Painted curb"));
        var firstWall = GroundBox(rooftops, "First climb wall", new Vector3(29, DoranFirstWallHeight * 0.5f, -9.1f),
            new Vector3(11, DoranFirstWallHeight, 4.2f), blue);
        Trim(rooftops, "Brick rooftop", new Vector3(29, DoranRoofHeight * 0.5f, 0), new Vector3(12, DoranRoofHeight, 14), clay);
        Trim(rooftops, "Roof terrace", new Vector3(29, DoranRoofHeight * 0.5f, 15), new Vector3(12, DoranRoofHeight, 16), Finish("Pavement"));
        var deck = GroundBox(rooftops, "Connected roof and terrace collision", new Vector3(29, DoranRoofHeight * 0.5f, 8),
            new Vector3(12, DoranRoofHeight, 30), blue);
        deck.GetComponent<Renderer>().enabled = false;
        GroundBox(rooftops, "Side yard crate", new Vector3(41.5f, 0.825f, -24), new Vector3(4.7f, 1.65f, 4.5f), Finish("Chestnut"));
        Trim(rooftops, "First wall lip", new Vector3(29, DoranFirstWallHeight - 0.1f, -11.24f), new Vector3(11, 0.16f, 0.08f), edge);
        Trim(rooftops, "Roof lip", new Vector3(29, DoranRoofHeight - 0.1f, -7.04f), new Vector3(12, 0.16f, 0.08f), edge);
        Trim(rooftops, "Rooftop stripe", new Vector3(29, DoranRoofHeight + 0.032f, 8), new Vector3(1.45f, 0.04f, 28), edge);
        // Step-shaped visuals sit on a single walkable surface with a flush top landing.
        const float stairLandingEdge = 25.05f;
        const int steps = 29;
        const float tread = (DoranStairFoot - stairLandingEdge) / steps;
        Trim(rooftops, "Stair top landing", new Vector3(29, DoranRoofHeight * 0.5f, 24.025f),
            new Vector3(5.7f, DoranRoofHeight, 2.05f), blue);
        for (int i = 0; i < steps; i++)
        {
            float stepCentre = i + 0.5f;
            float height = DoranRoofHeight * (1 - stepCentre / steps);
            Trim(rooftops, "Terrace stair tread", new Vector3(29, height * 0.5f, stairLandingEdge + stepCentre * tread),
                new Vector3(5.7f, height, tread + 0.01f), blue);
        }
        Physics.SyncTransforms();
        var terraceCollider = deck.GetComponent<BoxCollider>();
        var stairSurface = SolidApproach(rooftops, "Terrace stairs collision", new Vector3(29, 0, DoranStairFoot), terraceCollider,
            5.7f, blue, DoranApproaches);
        stairSurface.GetComponent<MeshRenderer>().enabled = false;
        SolidApproach(rooftops, "First wall east ramp", new Vector3(46, 0, -9.1f), firstWall.GetComponent<BoxCollider>(),
            3.8f, blue, DoranApproaches);
        SolidApproach(rooftops, "Terrace police ramp", new Vector3(51, 0, 15), terraceCollider,
            6, blue, DoranApproaches);
    }

    private static void AddDoranRoutes(Transform layout)
    {
        var routes = DoranGroup(layout, "Doran route markers");
        var start = new Vector3(0, 0, -43);
        var finish = new Vector3(0, 0, 42);
        AddDoranRoute(routes, "Park", Finish("Painted curb"), start, finish);
        AddDoranRoute(routes, "Alley", Finish("Fence green"), start,
            new Vector3(-34, 0, -36), new Vector3(-34, 0, -8), new Vector3(-37.6f, 0, -7.5f),
            new Vector3(-37.6f, 0, 34), finish);
        AddDoranRoute(routes, "Rooftops south", Finish("Cloud blue"), start, new Vector3(29, 0, -38), new Vector3(29, 0, -26));
        AddDoranRoute(routes, "Rooftops north", Finish("Cloud blue"), new Vector3(29, 0, DoranStairFoot), new Vector3(29, 0, 42), finish);
        Trim(routes, "Shared start", start + Vector3.up * 0.097f, new Vector3(5.2f, 0.03f, 1.2f), Finish("Dark trim"));
        Trim(routes, "Shared finish", finish + Vector3.up * 0.097f, new Vector3(6, 0.03f, 1.2f), Finish("Dark trim"));
    }

    private static void AddDoranRoute(Transform routes, string routeName, Material colour, params Vector3[] points)
    {
        var route = DoranGroup(routes, routeName);
        for (int i = 0; i < points.Length; i++)
        {
            DoranGroup(route, $"Point {i + 1}").position = points[i];
            if (i == 0) continue;
            var delta = points[i] - points[i - 1];
            var strip = Trim(route, "Route stripe", (points[i] + points[i - 1]) * 0.5f + Vector3.up * 0.07f,
                new Vector3(1.45f, 0.021f, delta.magnitude), colour);
            strip.transform.rotation = Quaternion.LookRotation(delta);
        }
    }

    private static void AddDoranPatrol(Transform arena, Transform layout)
    {
        var patrol = DoranGroup(layout, "Police patrol");
        var route = new (string Name, Vector3 At)[]
        {
            ("Park post", new Vector3(10, 0, 8)),
            ("Park crossing", new Vector3(0, 0, 24)),
            ("North square", new Vector3(0, 0, 42)),
            ("Jail street", new Vector3(45, 0, 48)),
            ("Terrace ramp entry", new Vector3(51, 0, 15)),
            ("Terrace", new Vector3(29, DoranRoofHeight, 15)),
            ("Rooftop", new Vector3(29, DoranRoofHeight, 0)),
            ("First wall", new Vector3(29, DoranFirstWallHeight, -9.1f)),
            ("Yard exit", new Vector3(48, 0, -34)),
            ("South square", new Vector3(0, 0, -43)),
            ("Alley mouth", new Vector3(-34, 0, -29)),
            ("Alley bend", new Vector3(-37.6f, 0, -8)),
            ("Hiding pocket", new Vector3(-43, 0, 2)),
            ("North alley mouth", new Vector3(-36, 0, 34)),
            ("West park entry", new Vector3(-11, 0, -1.5f))
        };
        foreach (var post in route)
            DoranGroup(patrol, post.Name).position = post.At;

        var data = new SerializedObject(arena.GetComponent<ChaseArena>());
        data.FindProperty("_neighborhood").objectReferenceValue = layout.gameObject;
        data.FindProperty("_patrolWaypoints").objectReferenceValue = patrol;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform DoranGroup(Transform parent, string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }
}
