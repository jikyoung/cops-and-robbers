using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class ChasePrototypeTools
{
    private const string SlideWalkMeshPath = "Assets/ChaseArt/FoundationSlideWalk.asset";
    private const string FoundationScene = "Assets/Scenes/" + CopsAndRobbers.Phase0.MovementWorldFoundation.SceneName + ".unity";

    public static void BuildMovementWorldFoundationMac()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(FoundationScene) == null ||
            CopsAndRobbers.Phase0.MovementPlayground.HasArgument("-foundation-regenerate"))
            SetUpMovementWorldFoundation();
        BuildMacScene(FoundationScene, CopsAndRobbers.Phase0.MovementWorldFoundation.SceneName);
    }

    public static void UpdateFoundationSlideAndBuildMac()
    {
        var scene = EditorSceneManager.OpenScene(FoundationScene);
        AddFoundationSlideWalkSurface(GameObject.Find("Foundation playground lane").transform,
            GameObject.Find("Playground slide").GetComponentInChildren<MeshCollider>());
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.InvalidOperationException("Could not save the Foundation slide surface");
        BuildMovementWorldFoundationMac();
    }

    [MenuItem("Tools/Police and Thieves/Set Up Movement and World Foundation")]
    public static void SetUpMovementWorldFoundation()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(NeighborhoodExperienceScene);
        var arena = GameObject.Find("Box arena").transform;
        var upgrades = DoranGroup(arena, "Foundation playground lane");
        var settings = new SerializedObject(arena.gameObject.AddComponent<CopsAndRobbers.Phase0.MovementWorldFoundation>());
        settings.FindProperty("_upgrades").objectReferenceValue = upgrades.gameObject;
        foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (light.type == LightType.Directional)
            {
                settings.FindProperty("_sun").objectReferenceValue = light;
                break;
            }

        Transform zones = DoranGroup(upgrades, "Search sectors");
        foreach (var sector in new (string name, Vector3 spot)[]
        {
            ("Playground", new(0, 0, -17)), ("Villa lane", new(-36, 0, 8)),
            ("West parking", new(-57, 0, -17)), ("North square", new(-12, 0, 43)),
            ("Terrace", new(29, 9.4f, 15)), ("East lane", new(53, 0, -6)),
            ("South crossing", new(5, 0, -43))
        }) DoranGroup(zones, sector.name).position = sector.spot;
        var zoneList = settings.FindProperty("_zones");
        zoneList.arraySize = zones.childCount;
        for (int i = 0; i < zones.childCount; i++) zoneList.GetArrayElementAtIndex(i).objectReferenceValue = zones.GetChild(i);
        settings.ApplyModifiedPropertiesWithoutUndo();

        var concrete = Finish("Chalk ivory");
        var brick = Finish("Clay wall");
        var paving = Finish("Pavement");
        var iron = Finish("Dark trim");
        var green = Finish("Fence green");
        var teal = AssetDatabase.LoadAssetAtPath<Material>(BoramaeFolder + "/Teal enamel.mat");

        // A walkable raised sidewalk defines the approach to the park and the villa entrance.
        GroundBox(upgrades, "Raised sidewalk", new(-13, 0.36f, -32), new(7.4f, 0.72f, 12), paving);
        Trim(upgrades, "Sidewalk curb coping", new(-9.31f, 0.72f, -32), new(0.18f, 0.10f, 12), concrete);
        for (int i = 0; i < 5; i++)
            Trim(upgrades, "Paving joint", new(-13, 0.726f, -37 + 2.3f * i), new(7.1f, 0.015f, 0.04f), iron);
        GroundBox(upgrades, "Garden return wall", new(-17.15f, 1.36f, -28), new(0.42f, 2.72f, 4.7f), brick);
        Trim(upgrades, "Garden wall coping", new(-17.15f, 2.77f, -28), new(0.68f, 0.13f, 4.82f), concrete);
        Trim(upgrades, "Door recess", new(-17.91f, 2.47f, -17.9f), new(0.22f, 4.50f, 2.90f), iron);
        Trim(upgrades, "House entrance canopy", new(-16.75f, 4.65f, -17.9f), new(2.35f, 0.35f, 3.75f), teal);
        Trim(upgrades, "Roof eave", new(-17.65f, 12.99f, -12), new(0.93f, 0.35f, 24.4f), iron);
        for (int storey = 1; storey <= 2; storey++)
        {
            float y = 2.3f + 3.9f * storey;
            Trim(upgrades, "Balcony slab", new(-17.02f, y - 1.59f, -8.6f), new(2.05f, 0.22f, 5.6f), concrete);
            Trim(upgrades, "Balcony handrail", new(-16.01f, y - 0.55f, -8.6f), new(0.12f, 0.10f, 5.6f), iron);
            for (int i = 0; i < 9; i++)
                Trim(upgrades, "Balcony baluster", new(-16.01f, y - 1.07f, -11.3f + 0.67f * i), new(0.09f, 1.04f, 0.08f), iron);
        }
        for (int i = 0; i < 4; i++)
        {
            float z = -25.7f + i * 0.48f;
            Trim(upgrades, "Entrance tread accent", new(-15.1f, 0.051f, z), new(1.1f, 0.028f, 0.15f), green);
        }

        var movement = new SerializedObject(arena.GetComponent<CopsAndRobbers.Phase0.MovementPlayground>());
        var walls = movement.FindProperty("_runWalls");
        foreach (float z in new[] { -21f, -15f, -9f, -3f })
        {
            var panel = GroundBox(upgrades, "Villa masonry panel", new(-28.06f, 4.1f, z), new(0.14f, 8.2f, 6), brick);
            walls.InsertArrayElementAtIndex(walls.arraySize);
            walls.GetArrayElementAtIndex(walls.arraySize - 1).objectReferenceValue = panel.GetComponent<BoxCollider>();
        }
        movement.ApplyModifiedPropertiesWithoutUndo();

        // The model's own readable collider is kept. The footing closes the narrow gap beneath the ladder.
        var slide = GameObject.Find("Playground slide").transform;
        var meshes = slide.GetComponentsInChildren<MeshCollider>();
        if (meshes.Length == 0) throw new System.InvalidOperationException("Neighborhood slide has no collision mesh");
        Bounds bounds = meshes[0].bounds;
        foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        Vector3 postCentre = slide.position;
        var footing = GroundBox(upgrades, "Playground slide footing", new(postCentre.x, 0.21f, postCentre.z),
            new(Mathf.Min(bounds.size.x * 0.50f, 5.2f), 0.42f, Mathf.Min(bounds.size.z * 0.65f, 4.1f)), concrete);
        var nonWalkable = footing.AddComponent<NavMeshModifier>();
        nonWalkable.overrideArea = true;
        nonWalkable.area = 1;
        AddFoundationSlideWalkSurface(upgrades, meshes[0]);
        Debug.Log($"FOUNDATION_SETUP slideColliderMeshes={meshes.Length} bounds={bounds.size:F2} footing={footing.transform.position:F2}");

        if (!EditorSceneManager.SaveScene(scene, FoundationScene, saveAsCopy: true))
            throw new System.InvalidOperationException("Could not save the Movement and World Foundation scene");
    }

    private static void AddFoundationSlideWalkSurface(Transform upgrades, MeshCollider slide)
    {
        // Model-space profile from the ground, over the curved chute, onto the flat deck.
        // Keep the original side rails and supports solid, and leave the baked police routes alone.
        var profile = new (float z, float y)[]
        {
            (4.55f, -0.017f), (3.75f, 0.60f), (3.38f, 0.74f), (2.54f, 1.44f),
            (1.55f, 2.08f), (0.76f, 2.32f), (-0.78f, 2.32f)
        };
        var vertices = new Vector3[profile.Length * 2];
        var triangles = new int[(profile.Length - 1) * 6];
        for (int i = 0; i < profile.Length; i++)
        {
            var (z, y) = profile[i];
            vertices[i * 2] = new Vector3(-0.63f, y, z);
            vertices[i * 2 + 1] = new Vector3(0.65f, y, z);
            if (i == profile.Length - 1) break;
            int start = i * 6;
            int left = i * 2;
            triangles[start] = left;
            triangles[start + 1] = left + 1;
            triangles[start + 2] = left + 2;
            triangles[start + 3] = left + 1;
            triangles[start + 4] = left + 3;
            triangles[start + 5] = left + 2;
        }
        var mesh = new Mesh { name = "Foundation slide walking surface", vertices = vertices, triangles = triangles };
        mesh.RecalculateBounds();
        var asset = AssetDatabase.LoadAssetAtPath<Mesh>(SlideWalkMeshPath);
        if (asset == null)
        {
            AssetDatabase.CreateAsset(mesh, SlideWalkMeshPath);
            asset = mesh;
        }
        else
        {
            EditorUtility.CopySerialized(mesh, asset);
            Object.DestroyImmediate(mesh);
            AssetDatabase.SaveAssetIfDirty(asset);
        }
        var surface = upgrades.Find("Slide walking surface");
        if (surface == null) surface = DoranGroup(upgrades, "Slide walking surface");
        surface.SetPositionAndRotation(slide.transform.position, slide.transform.rotation);
        surface.localScale = slide.transform.lossyScale;
        var collider = surface.GetComponent<MeshCollider>();
        if (collider == null) collider = surface.gameObject.AddComponent<MeshCollider>();
        collider.sharedMesh = asset;
        var navigation = surface.GetComponent<NavMeshModifier>();
        if (navigation == null) navigation = surface.gameObject.AddComponent<NavMeshModifier>();
        navigation.ignoreFromBuild = true;
    }

}
