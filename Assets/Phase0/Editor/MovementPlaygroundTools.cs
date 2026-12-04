using System;
using System.Linq;
using CopsAndRobbers.Phase0;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class ChasePrototypeTools
{
    private const string PlaygroundScene = "Assets/Scenes/" + MovementPlayground.SceneName + ".unity";
    private const string PlaygroundMeshes = "Assets/ChaseArt/MovementPlaygroundApproaches.asset";
    private const float PlaygroundDeckHeight = 4.4f;

    public static void BuildMovementPlaygroundMac()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PlaygroundScene) == null ||
            MovementPlayground.HasArgument("-playground-regenerate")) SetUpMovementPlayground();
        BuildMacScene(PlaygroundScene, "MovementPlaygroundV2Motion");
    }

    [MenuItem("Tools/Police and Thieves/Set Up Movement Playground v2")]
    public static void SetUpMovementPlayground()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(BoramaeScene);
        var arena = GameObject.Find("Box arena").transform;
        var floor = arena.Find("Floor");
        var jail = arena.Find("Jail");
        foreach (var child in arena.Cast<Transform>().ToArray())
            if (child != floor && child != jail) Object.DestroyImmediate(child.gameObject);
        float halfWidth = 52, halfDepth = 51;
        floor.SetPositionAndRotation(new Vector3(0, -0.5f, 0), Quaternion.identity);
        floor.localScale = new Vector3(halfWidth * 2, 1, halfDepth * 2);
        floor.GetComponent<Renderer>().sharedMaterial = Finish("Pavement");
        jail.position = new Vector3(36, 0, -28);
        var district = DoranGroup(arena, "Market lane movement loop");
        var course = district.gameObject.AddComponent<MovementPlayground>();
        var streets = DoranGroup(district, "Paving, route marks and boundaries");
        var houses = DoranGroup(district, "Terrace and residential walls");
        var pale = Finish("Chalk ivory");
        var clay = Finish("Clay wall");
        var teal = AssetDatabase.LoadAssetAtPath<Material>(BoramaeFolder + "/Teal enamel.mat");
        var ink = Finish("Dark trim");
        var gold = Finish("Clay coping");
        var green = Finish("Garden wall");

        AddBoundary(streets, new Vector3(-halfWidth, 11, 0), new Vector3(1, 30, 104));
        AddBoundary(streets, new Vector3(halfWidth, 11, 0), new Vector3(1, 30, 104));
        AddBoundary(streets, new Vector3(0, 11, -halfDepth), new Vector3(104, 30, 1));
        AddBoundary(streets, new Vector3(0, 11, halfDepth), new Vector3(104, 30, 1));
        Trim(streets, "Teal lane paving", new Vector3(0, 0.01f, -5), new Vector3(8.75f, 0.025f, 51), teal);
        Trim(streets, "West course paving", new Vector3(-24, 0.012f, 0), new Vector3(10, 0.03f, 73), pale);
        Trim(streets, "East ground bypass", new Vector3(25, 0.012f, 8), new Vector3(8, 0.03f, 75), pale);
        Trim(streets, "South cross lane", new Vector3(0, 0.013f, -33), new Vector3(71, 0.03f, 6), pale);
        Trim(streets, "North cross lane", new Vector3(0, 0.013f, 47), new Vector3(71, 0.03f, 5), pale);
        for (int i = -8; i <= 10; i++)
        {
            foreach (int x in new[] { -27, -21, 22, 28 })
                Trim(streets, "Ground loop dash", new Vector3(x, 0.033f, i * 4), new Vector3(0.34f, 0.025f, 1.8f), gold);
            if (i <= 4)
                Trim(streets, "Alley pacing band", new Vector3(0, 0.032f, i * 4), new Vector3(8.7f, 0.025f, 0.21f), pale);
        }
        foreach (int x in new[] { -35, 35 })
            for (int i = -3; i <= 3; i++)
                Trim(streets, "Crosswalk", new Vector3(x + i * 0.82f, 0.037f, -33), new Vector3(0.45f, 0.025f, 4.7f), pale);

        var left = PlaygroundFacade(houses, -1, -14, 19, 15f, clay, teal, pale, ink);
        var right = PlaygroundFacade(houses, 1, -10, 19, 15f, pale, teal, pale, ink);
        foreach (var (x, z) in new[] { (-4.38f, -4.6f), (4.38f, 14.0f) })
        {
            Trim(houses, "Wall jump gold band", new Vector3(x, 3.0f, z), new Vector3(0.04f, 5.35f, 0.55f), gold);
            Trim(streets, "Wall jump ground marker", new Vector3(x * 0.76f, 0.046f, z),
                new Vector3(2.05f, 0.03f, 0.38f), gold);
        }
        var walls = new SerializedObject(course).FindProperty("_runWalls");
        walls.arraySize = 2;
        walls.GetArrayElementAtIndex(0).objectReferenceValue = left;
        walls.GetArrayElementAtIndex(1).objectReferenceValue = right;
        walls.serializedObject.ApplyModifiedPropertiesWithoutUndo();

        var deck = GroundBox(houses, "Upper market terrace", new Vector3(0, PlaygroundDeckHeight * 0.5f, 27),
            new Vector3(17, PlaygroundDeckHeight, 16), pale);
        Trim(houses, "Terrace teal facing", new Vector3(0, 3.85f, 18.97f), new Vector3(17, 0.49f, 0.045f), teal);
        Trim(houses, "Terrace coping", new Vector3(0, PlaygroundDeckHeight + 0.014f, 27), new Vector3(16.6f, 0.035f, 15.8f), Finish("Court rubber"));
        var landing = GroundBox(houses, "Rear step terrace", new Vector3(-12, 3.1f, 28),
            new Vector3(7.0f, 6.2f, 9.0f), clay);

        Physics.SyncTransforms();
        SolidApproach(houses, "Police and ground bypass", new Vector3(25, 0, 28),
            deck.GetComponent<BoxCollider>(), 6.9f, pale, PlaygroundMeshes);
        SolidApproach(houses, "Rear terrace approach", new Vector3(-13, 0, 45),
            landing.GetComponent<BoxCollider>(), 5.9f, pale, PlaygroundMeshes);
        SolidApproach(houses, "Orange downhill slide", new Vector3(0, 0, 48),
            deck.GetComponent<BoxCollider>(), 8.5f, AssetDatabase.LoadAssetAtPath<Material>(BoramaeFolder + "/Orange enamel.mat"), PlaygroundMeshes);
        for (int i = 0; i < 6; i++)
        {
            float u = (i + 0.5f) / 6f;
            var mark = Trim(houses, "Slope pacing band", new Vector3(0, PlaygroundDeckHeight * u + 0.025f, 48 - 13f * u),
                new Vector3(7.8f, 0.04f, 0.17f), pale);
            mark.transform.rotation = Quaternion.Euler(18.7f, 0, 0);
        }

        GroundBox(houses, "Hand grip practice wall", new Vector3(9, 2.65f, -25), new Vector3(7.0f, 5.30f, 1.05f), clay);
        Trim(houses, "Hand grip coping", new Vector3(9, 5.32f, -25), new Vector3(7.1f, 0.13f, 1.14f), pale);
        Sign(houses, "JUMP TO GRAB", new Vector3(9, 3.45f, -25.58f), 0, 5.30f, "Blue masonry");
        GroundBox(houses, "Vault fence", new Vector3(-24, 1.27f, -5), new Vector3(7, 2.54f, 1.0f), teal);
        GroundBox(houses, "Vault planter", new Vector3(-24, 1.40f, 6.5f), new Vector3(7, 2.80f, 1.3f), clay);
        GroundBox(houses, "Mantle stoop", new Vector3(-24, 2.07f, 18), new Vector3(8.5f, 4.14f, 4.0f), pale);
        Physics.SyncTransforms();
        SolidApproach(houses, "Stoop ground access", new Vector3(-24, 0, 33),
            houses.Find("Mantle stoop").GetComponent<BoxCollider>(), 5.5f, pale, PlaygroundMeshes);
        Trim(houses, "Vault fence edge", new Vector3(-24, 2.54f, -5), new Vector3(7.1f, 0.13f, 1.1f), pale);
        Trim(houses, "Vault planter edge", new Vector3(-24, 2.80f, 6.5f), new Vector3(7.1f, 0.13f, 1.4f), pale);
        GroundBox(houses, "Upper terrace wind screen", new Vector3(5.5f, 5.36f, 31), new Vector3(3.3f, 1.92f, 0.75f), teal);
        GroundBox(houses, "Courtyard cover", new Vector3(16, 6.6f, -2), new Vector3(3.2f, 13.2f, 9.2f), clay);
        GroundBox(houses, "Camera corner wall", new Vector3(-32, 6.6f, -23), new Vector3(1.1f, 13.2f, 13.2f), teal);
        GroundBox(houses, "Camera corner return", new Vector3(-35, 6.6f, -16.4f), new Vector3(7, 13.2f, 1.0f), clay);
        GroundBox(houses, "Slide clearance bar", new Vector3(24, 4.46f, -14), new Vector3(8, 0.55f, 1.05f), gold);
        for (int side = -1; side <= 1; side += 2)
            GroundBox(houses, "Slide bar post", new Vector3(24 + side * 3.85f, 2.12f, -14), new Vector3(0.46f, 4.24f, 0.55f), teal);

        foreach (int side in new[] { -1, 1 })
        {
            foreach (int z in new[] { -38, -15, 9, 36 })
            {
                var at = new Vector3(side * 43f, 0, z);
                GroundBox(houses, "Perimeter row house", at + Vector3.up * 6.8f, new Vector3(10, 13.6f, 15), side < 0 ? clay : pale);
                Trim(houses, "Roof band", at + Vector3.up * 13.72f, new Vector3(10.5f, 0.35f, 15.5f), ink);
                for (int k = -1; k <= 1; k++)
                    PlaygroundWindow(houses, at + new Vector3(-side * 5.03f, 6.8f, k * 4.4f), side, pale, ink);
            }
            GroundBox(houses, "Low planter wall", new Vector3(side * 16, 0.6f, -30), new Vector3(7.5f, 1.2f, 2.4f), clay);
            Trim(houses, "Planted foliage", new Vector3(side * 16, 1.42f, -30), new Vector3(7.3f, 0.52f, 2.18f), green);
        }

        var spawn = GameObject.Find("Player spawn slots").transform;
        for (int i = 0; i < spawn.childCount; i++)
            spawn.GetChild(i).SetPositionAndRotation(new Vector3(-2.25f + 4.5f * (i % 2), 3.4f, -29 - 5f * (i / 2)), Quaternion.identity);

        var patrol = DoranGroup(district, "Police circuit");
        foreach (var post in new[] {
            new Vector3(21, 0, -23), new Vector3(25, 0, 12), new Vector3(25, 0, 28),
            new Vector3(3, PlaygroundDeckHeight, 27), new Vector3(0, PlaygroundDeckHeight, 33),
            new Vector3(0, 0, 47), new Vector3(-13, 0, 45), new Vector3(-12, 6.2f, 28),
            new Vector3(-23, 0, 36), new Vector3(-24, 4.14f, 18), new Vector3(-31, 0, 1),
            new Vector3(0, 0, -29), new Vector3(0, 0, 9) })
            DoranGroup(patrol, $"Post {patrol.childCount + 1}").position = post;
        var config = new SerializedObject(arena.GetComponent<ChaseArena>());
        config.FindProperty("_neighborhood").objectReferenceValue = district.gameObject;
        config.FindProperty("_patrolWaypoints").objectReferenceValue = patrol;
        config.ApplyModifiedPropertiesWithoutUndo();

        var sun = GameObject.Find("Sun").GetComponent<Light>();
        sun.transform.rotation = Quaternion.Euler(49, 132, 0);
        sun.color = new Color(1f, 0.94f, 0.83f);
        sun.intensity = 1.19f;
        Sign(streets, "WALL RUN", new Vector3(-6.1f, 6.3f, -14.1f), 0, 4.6f, "Blue masonry");
        Sign(streets, "GROUND LOOP", new Vector3(18.2f, 4.7f, -14.5f), 0, 6.8f, "Clay coping");
        Sign(streets, "PARKOUR", new Vector3(-29.6f, 4.7f, -14.5f), 0, 5.4f, "Blue masonry");
        var overview = GameObject.Find("Main Camera").transform;
        overview.position = new Vector3(-49, 48, -47);
        overview.LookAt(new Vector3(0, 2, 4));
        AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(PlaygroundMeshes));
        if (!EditorSceneManager.SaveScene(scene, PlaygroundScene, saveAsCopy: true))
            throw new InvalidOperationException("Could not save Movement Playground");
        Debug.Log("PLAYGROUND_SETUP 104x102 alley, terrace, ground loop, and police circuit");
    }

    private static Collider PlaygroundFacade(Transform parent, int side, float start, float end, float height,
        Material wall, Material teal, Material pale, Material ink)
    {
        float x = side * 5.3f;
        float z = (start + end) * 0.5f;
        float run = end - start;
        var solid = GroundBox(parent, side < 0 ? "Left running wall" : "Right running wall",
            new Vector3(x, height * 0.5f, z), new Vector3(1.6f, height, run), wall);
        float face = side * 4.47f;
        Trim(parent, "Teal running ribbon", new Vector3(face, 2.45f, z), new Vector3(0.05f, 3.55f, run), teal);
        Trim(parent, "White ribbon edge", new Vector3(side * 4.43f, 4.19f, z), new Vector3(0.05f, 0.13f, run), pale);
        Trim(parent, "Roof coping", new Vector3(x, height + 0.18f, z), new Vector3(1.76f, 0.36f, run), ink);
        for (float at = start + 1.9f; at < end - 1; at += 4.3f)
        {
            for (int floor = 0; floor < 2; floor++)
                PlaygroundWindow(parent, new Vector3(face, 7.5f + floor * 4.55f, at), side, pale, ink);
            Trim(parent, "Wall rhythm mark", new Vector3(side * 4.41f, 2.7f, at), new Vector3(0.04f, 1.25f, 0.19f), pale);
        }
        return solid.GetComponent<Collider>();
    }

    private static void PlaygroundWindow(Transform parent, Vector3 at, int side, Material pale, Material ink)
    {
        Trim(parent, "Window surround", at, new Vector3(0.16f, 2.5f, 2.65f), pale);
        Trim(parent, "Dark glazing", at + Vector3.left * (side * 0.11f), new Vector3(0.11f, 2.13f, 2.26f), ink);
        Trim(parent, "Window mullion", at + Vector3.left * (side * 0.18f), new Vector3(0.06f, 2.13f, 0.12f), pale);
        Trim(parent, "Window sill", at + new Vector3(-side * 0.13f, -1.27f, 0), new Vector3(0.38f, 0.16f, 2.82f), pale);
    }
}
