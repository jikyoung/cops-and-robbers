using System;
using System.Linq;
using CopsAndRobbers.Phase0;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class ChasePrototypeTools
{
    private const string BoramaeScene = "Assets/Scenes/BoramaeParkB01.unity";
    private const string BoramaeFolder = "Assets/ChaseArt/BoramaeB01";
    private const string BoramaeMeshPath = BoramaeFolder + "/Geometry.asset";
    private const float DeckHeight = 8.3f;
    private const float RidgeHeight = 5.1f;

    public static void BuildBoramaeMac()
    {
        if (!System.IO.File.Exists(BoramaeScene) || Array.IndexOf(Environment.GetCommandLineArgs(), "-b01-rebuild-scene") >= 0)
            CreateBoramaePark();
        BuildMacScene(BoramaeScene, "BoramaeParkB01QuickGrab");
    }

    public static void BuildPlayerExperienceMac() => BuildMacScene(BoramaeScene, "PlayerExperienceV1");

    [MenuItem("Chase Prototype/Create Boramae Park B-01")]
    public static void CreateBoramaePark()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(BoramaeFolder)) AssetDatabase.CreateFolder("Assets/ChaseArt", "BoramaeB01");
        var scene = EditorSceneManager.OpenScene(MainNeighborhoodScene);
        var arena = GameObject.Find("Box arena").transform;
        var previousSlide = arena.Find("Playground Lane/Slide").gameObject;
        var floor = arena.Find("Floor");
        var jail = arena.Find("Jail");
        var district = DoranGroup(arena, "Boramae landscape playground");
        var blockout = DoranGroup(district, "Blockout and navigation");
        var art = DoranGroup(district, "Art sample");
        var slide = Object.Instantiate(previousSlide, art);
        foreach (var collider in slide.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(collider);

        foreach (var child in arena.Cast<Transform>().ToArray())
            if (child != floor && child != jail && child != district) Object.DestroyImmediate(child.gameObject);
        floor.position = new Vector3(-2, -0.5f, 5);
        floor.localScale = new Vector3(140, 1, 112);
        jail.position = new Vector3(50, 0, -32);

        var paper = BoramaeMaterial("Blockout", new Color32(171, 182, 187, 255));
        var grass = BoramaeMaterial("Lawn", new Color32(123, 158, 89, 255));
        var slopeGrass = BoramaeMaterial("Berm", new Color32(151, 179, 100, 255));
        var pale = BoramaeMaterial("Pale concrete", new Color32(223, 213, 185, 255));
        var stone = BoramaeMaterial("Sandstone", new Color32(184, 157, 119, 255));
        var rubber = BoramaeMaterial("Play surface", new Color32(205, 162, 98, 255));
        var teal = BoramaeMaterial("Teal enamel", new Color32(40, 136, 132, 255), 0.32f);
        var darkTeal = BoramaeMaterial("Teal fascia", new Color32(36, 88, 92, 255), 0.25f);
        var orange = BoramaeMaterial("Orange enamel", new Color32(229, 111, 43, 255), 0.35f);
        var leaf = BoramaeMaterial("Canopy", new Color32(99, 143, 84, 255));
        var lightLeaf = BoramaeMaterial("Canopy light", new Color32(132, 166, 97, 255));
        var trunk = BoramaeMaterial("Timber", new Color32(123, 99, 77, 255));
        var distantGrass = BoramaeMaterial("Distant grove", new Color32(123, 157, 117, 255));

        // The 340 x 280 reference remains in Figma. These bounds enclose its southwest implementation slice.
        AddBoundary(blockout, new Vector3(-72, 10, 5), new Vector3(1, 20, 112));
        AddBoundary(blockout, new Vector3(68, 10, 5), new Vector3(1, 20, 112));
        AddBoundary(blockout, new Vector3(-2, 10, -51), new Vector3(140, 20, 1));
        AddBoundary(blockout, new Vector3(-2, 10, 61), new Vector3(140, 20, 1));

        BoramaePaving(blockout, art, "Public promenade", new Vector3(-4, 0.027f, 39), new Vector3(126, 0.052f, 13.4f), paper, pale);
        BoramaePaving(blockout, art, "Play plaza", new Vector3(-20, 0.024f, 15.5f), new Vector3(77, 0.048f, 31), paper, rubber);
        BoramaePaving(blockout, art, "South paved walk", new Vector3(-2, 0.027f, -30.8f), new Vector3(104, 0.052f, 9.5f), paper, pale);
        BoramaePaving(blockout, art, "Eastern connection", new Vector3(54, 0.027f, -0.5f), new Vector3(9, 0.052f, 76), paper, pale);
        BoramaePaving(blockout, art, "Western woodland connection", new Vector3(-56.5f, 0.027f, 8), new Vector3(8.5f, 0.052f, 69), paper, pale);
        Trim(art, "Outer park lawn", new Vector3(-2, -0.11f, 8), new Vector3(244, 0.08f, 192), grass);

        var deck = BoramaeSolid(blockout, art, "Upper deck", new Vector3(-9.5f, DeckHeight * 0.5f, 2.5f),
            new Vector3(33, DeckHeight, 27), paper, pale, 0.54f);
        BoramaePaving(blockout, art, "Deck deckboard", new Vector3(-9.5f, DeckHeight + 0.019f, 2.5f),
            new Vector3(32.2f, 0.036f, 26.2f), paper, pale);
        AddBoramaeDeckDetails(art, teal, darkTeal, stone);
        BoramaeSolid(blockout, art, "Teal deck edge west", new Vector3(-24.9f, DeckHeight + 0.62f, -2),
            new Vector3(1.1f, 1.24f, 15), paper, teal, 0.18f);
        BoramaeSolid(blockout, art, "Teal deck edge south", new Vector3(-7, DeckHeight + 0.55f, -10.2f),
            new Vector3(16, 1.1f, 1.2f), paper, teal, 0.18f);
        var ridge = BoramaeSolid(blockout, art, "Climbable rock ledge", new Vector3(1, RidgeHeight * 0.5f, 18.1f),
            new Vector3(10, RidgeHeight, 4.2f), paper, stone, 0.28f);
        BoramaeSolid(blockout, art, "Low approach curb", new Vector3(1, 0.725f, 29.2f),
            new Vector3(8, 1.45f, 0.86f), paper, pale, 0.12f);
        Trim(art, "Rock grip highlight", new Vector3(1, 4.93f, 20.25f), new Vector3(5.6f, 0.13f, 0.12f), pale);
        Trim(art, "Teal deck grip highlight", new Vector3(1, 8.12f, 16.05f), new Vector3(5.6f, 0.13f, 0.12f), teal);

        CreateBoramaeTunnel(blockout, art, paper, orange, pale);
        BoramaeSolid(blockout, art, "West rock cover", new Vector3(-53, 3, 17), new Vector3(8, 6, 5.4f), paper, stone, 0.65f);
        BoramaeSolid(blockout, art, "Tunnel exit screen", new Vector3(-17.7f, 3.2f, 29.0f),
            new Vector3(9.1f, 6.4f, 2.9f), paper, pale, 0.38f);
        BoramaeMound(blockout, art, "Adventure hill west", new Vector3(-38, 0, -3), new Vector2(10.5f, 10.2f), 4.0f, paper, slopeGrass);
        BoramaeMound(blockout, art, "Adventure hill east", new Vector3(34, 0, -13), new Vector2(15, 12), 4.0f, paper, slopeGrass);
        BoramaeMound(null, art, "Distant north grove", new Vector3(-26, -0.12f, 93), new Vector2(44, 24), 9, paper, distantGrass);
        BoramaeMound(null, art, "Distant east grove", new Vector3(85, -0.12f, 87), new Vector2(39, 22), 12, paper, distantGrass);

        Physics.SyncTransforms();
        var deckCollider = deck.GetComponent<BoxCollider>();
        BoramaeRamp(blockout, art, "Police bypass", new Vector3(28, 0, 3.0f), deckCollider, 6.0f, paper, pale);
        BoramaeRamp(blockout, art, "Rock service ramp", new Vector3(23, 0, 18.1f), ridge.GetComponent<BoxCollider>(),
            3.5f, paper, pale);
        var stairs = SolidApproach(blockout, "Stair walk surface", new Vector3(-22, 0, -28), deckCollider, 5.8f, paper, BoramaeMeshPath);
        Object.DestroyImmediate(stairs.GetComponent<MeshRenderer>());
        AddBoramaeStairs(blockout, art, paper, pale);
        BoramaeSolid(blockout, art, "West light planter", new Vector3(-47, 0.83f, 31.5f),
            new Vector3(12, 1.66f, 4.2f), paper, pale, 0.28f);
        BoramaeSolid(blockout, art, "South light planter", new Vector3(1, 0.83f, -22.5f),
            new Vector3(15, 1.66f, 4.8f), paper, pale, 0.28f);
        RoundedVisual(art, "West planted bed", new Vector3(-47, 1.57f, 31.5f), new Vector3(11.4f, 0.24f, 3.6f), 0.07f, leaf);
        RoundedVisual(art, "South planted bed", new Vector3(1, 1.58f, -22.5f), new Vector3(14.4f, 0.28f, 4.1f), 0.08f, leaf);
        AddBoramaeSlide(blockout, slide, paper);

        AddBoramaeCanopies(art, trunk, leaf, lightLeaf);
        AddBoramaePatrol(arena, district);
        var spawn = GameObject.Find("Player spawn slots").transform;
        for (int i = 0; i < spawn.childCount; i++)
            spawn.GetChild(i).SetPositionAndRotation(new Vector3(-54 + i * 4.3f, 3.4f, 39 + (i % 2) * 4.2f), Quaternion.Euler(0, 90, 0));
        var sun = GameObject.Find("Sun").GetComponent<Light>();
        sun.transform.rotation = Quaternion.Euler(48, -130, 0);
        sun.shadowStrength = 0.67f;
        RenderSettings.ambientLight = new Color(0.62f, 0.67f, 0.72f);

        var appearance = district.gameObject.AddComponent<BoramaeAppearance>();
        var config = new SerializedObject(appearance);
        config.FindProperty("_blockout").objectReferenceValue = blockout;
        config.FindProperty("_art").objectReferenceValue = art.gameObject;
        config.FindProperty("_floor").objectReferenceValue = floor.GetComponent<Renderer>();
        config.FindProperty("_blockoutFloor").objectReferenceValue = paper;
        config.FindProperty("_artFloor").objectReferenceValue = grass;
        config.FindProperty("_sun").objectReferenceValue = sun;
        config.ApplyModifiedPropertiesWithoutUndo();
        appearance.ShowArt(true);
        AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(BoramaeMeshPath));
        if (!EditorSceneManager.SaveScene(scene, BoramaeScene))
            throw new InvalidOperationException("Could not save Boramae B-01");
        Debug.Log("B01_SETUP Figma envelope=340x280 playable slice=140x112, shared physical geometry");
    }

    private static void AddBoramaeStairs(Transform blockout, Transform art, Material paper, Material pale)
    {
        const float stepRun = 14.95f / 25;
        BoramaePaving(blockout, art, "Stairs landing", new Vector3(-22, DeckHeight * 0.5f, -12.025f),
            new Vector3(5.8f, DeckHeight, 2.05f), paper, pale);
        for (int i = 0; i < 25; i++)
        {
            float height = DeckHeight * (1 - (i + 0.5f) / 25);
            BoramaePaving(blockout, art, "Stair tread", new Vector3(-22, height * 0.5f, -13.05f - (i + 0.5f) * stepRun),
                new Vector3(5.8f, height, stepRun + 0.012f), paper, pale);
        }
    }

    private static void AddBoramaeSlide(Transform blockout, GameObject slide, Material paper)
    {
        slide.name = "Existing CC0 slide";
        slide.transform.SetPositionAndRotation(new Vector3(14.5f, 0.02f, -14.5f), Quaternion.Euler(0, 103, 0));
        slide.transform.localScale *= 0.53f;
        var collision = Object.Instantiate(slide, blockout);
        collision.name = "Slide blockout and collision";
        collision.transform.SetPositionAndRotation(slide.transform.position, slide.transform.rotation);
        foreach (var filter in collision.GetComponentsInChildren<MeshFilter>())
        {
            var source = filter.sharedMesh;
            var readable = new Mesh
            {
                name = $"B01 readable slide {source.name}", indexFormat = source.indexFormat,
                vertices = source.vertices, triangles = source.triangles
            };
            readable.RecalculateBounds();
            filter.gameObject.AddComponent<MeshCollider>().sharedMesh = SaveApproachMesh(readable, BoramaeMeshPath);
            var renderer = filter.GetComponent<Renderer>();
            renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => paper).ToArray();
        }
    }

    private static void AddBoramaePatrol(Transform arena, Transform district)
    {
        var patrol = DoranGroup(district, "Police patrol");
        foreach (var post in new (string Name, Vector3 At)[]
        {
            ("Park post", new Vector3(10, 0, 8)),
            ("Public way east", new Vector3(38, 0, 39)),
            ("Public way west", new Vector3(-52, 0, 39)),
            ("Tunnel west", new Vector3(-55, 0, 24)),
            ("Tunnel inside", new Vector3(-31, 0, 24)),
            ("Tunnel east", new Vector3(-14, 0, 22)),
            ("Rock approach", new Vector3(22, 0, 18.1f)),
            ("Rock ledge", new Vector3(1, RidgeHeight, 18.1f)),
            ("Deck ramp foot", new Vector3(30, 0, 3)),
            ("Upper deck", new Vector3(-5, DeckHeight, 5)),
            ("Deck stair exit", new Vector3(-22, 0, -30)),
            ("Play hill west", new Vector3(-38, 4, -3)),
            ("Play hill east", new Vector3(34, 4, -13)),
            ("Jail connection", new Vector3(48, 0, -23))
        })
            DoranGroup(patrol, post.Name).position = post.At;
        var data = new SerializedObject(arena.GetComponent<ChaseArena>());
        data.FindProperty("_neighborhood").objectReferenceValue = district.gameObject;
        data.FindProperty("_patrolWaypoints").objectReferenceValue = patrol;
        data.ApplyModifiedPropertiesWithoutUndo();
    }
}
