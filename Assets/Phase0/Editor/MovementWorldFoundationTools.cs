using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class ChasePrototypeTools
{
    private const string SlideWalkMeshPath = "Assets/ChaseArt/FoundationSlideWalk.asset";
    private const string FoundationScene = "Assets/Scenes/" + CopsAndRobbers.Phase0.MovementWorldFoundation.SceneName + ".unity";

    public static void BuildCompleteGameMac()
    {
        const string path = "Assets/Scenes/" + CompleteGameMode.SceneName + ".unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/CoreFunV1.unity");
            if (!EditorSceneManager.SaveScene(scene, path, saveAsCopy: true))
                throw new System.InvalidOperationException("Could not create the solo scene");
        }
        BuildSoloApp(path, "CompleteGameMVP", "Doran Chase", "com.jikyoung.copsandrobbers.solo");
    }

    private static void BuildSoloApp(string path, string appName, string title, string identifier)
    {
        var target = UnityEditor.Build.NamedBuildTarget.Standalone;
        string previousName = PlayerSettings.productName;
        string previousId = PlayerSettings.GetApplicationIdentifier(target);
        int width = PlayerSettings.defaultScreenWidth;
        int height = PlayerSettings.defaultScreenHeight;
        bool resizable = PlayerSettings.resizableWindow;
        try
        {
            PlayerSettings.productName = title;
            PlayerSettings.SetApplicationIdentifier(target, identifier);
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            BuildMacScene(path, appName, standaloneSolo: true);
        }
        finally
        {
            PlayerSettings.productName = previousName;
            PlayerSettings.SetApplicationIdentifier(target, previousId);
            PlayerSettings.defaultScreenWidth = width;
            PlayerSettings.defaultScreenHeight = height;
            PlayerSettings.resizableWindow = resizable;
            AssetDatabase.SaveAssets();
        }
    }

    public static void BuildCoreFunMac()
    {
        const string scenePath = "Assets/Scenes/CoreFunV1.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null ||
            CopsAndRobbers.Phase0.MovementPlayground.HasArgument("-core-fun-regenerate"))
        {
            var scene = EditorSceneManager.OpenScene(FoundationScene);
            Transform upgrades = GameObject.Find("Foundation playground lane").transform;
            var route = DoranGroup(upgrades, "Villa parkour approach");
            var brick = Finish("Clay wall");
            var trim = Finish("Chalk ivory");
            var teal = Finish("Fence green");
            GroundBox(route, "Delivery crate", new(-7f, 1.15f, -17.8f), new(4.2f, 2.3f, 6f), Finish("Chestnut"));
            GroundBox(route, "Villa entrance porch", new(-11.2f, 3f, -17.8f), new(4.2f, 6f, 7f), brick);
            GroundBox(route, "Porch roof", new(-15.7f, 4.85f, -17.8f), new(4.8f, 9.7f, 7.2f), teal);
            Trim(route, "Porch fascia", new(-11.2f, 5.89f, -21.32f), new(4.22f, 0.2f, 0.08f), trim);
            GroundBox(route, "Courtyard service bay", new(-38, 3.35f, -17.8f), new(4.0f, 6.7f, 12.0f), teal);
            Trim(route, "Service bay lip", new(-38, 6.64f, -17.8f), new(4.06f, 0.13f, 12.02f), trim);
            for (int i = 0; i < 4; i++)
                Trim(route, "Crate plank", new(-8.55f + 1.03f * i, 1.15f, -20.82f), new(0.055f, 2.12f, 0.055f), Finish("Dark trim"));
            for (int i = 0; i < 3; i++)
            {
                float z = -21.6f + 3.7f * i;
                Trim(route, "Service door", new(-35.97f, 2.70f, z), new(0.08f, 4.94f, 3.12f), Finish("Dark trim"));
                Trim(route, "Door grip rail", new(-35.88f, 2.4f, z + 0.85f), new(0.12f, 0.19f, 0.5f), trim);
            }
            // Keep the east passage open and widen the landing into the west courtyard.
            var baffle = GameObject.Find("Alley baffle").transform;
            baffle.position = new Vector3(-32.9f, 3f, 3f);
            baffle.localScale = new Vector3(4.8f, 6f, 8f);
            AddRooftopDistrict(route);
            DressFirstVilla(route);
            foreach (Transform part in GameObject.Find("Children's park").transform)
            {
                if (part.name is "Tree crown" or "Upper tree crown")
                {
                    part.position += Vector3.up * 3.5f;
                    part.gameObject.AddComponent<BoxCollider>();
                }
                if (part.name == "Park tree trunk")
                {
                    part.position += Vector3.up * 1.75f;
                    part.localScale += Vector3.up * 3.5f;
                    part.gameObject.AddComponent<BoxCollider>();
                }
            }
            // Solid outer stringers keep a sideways sprint below the lip. Leave the central chute open.
            var slide = GameObject.Find("Playground slide").GetComponentInChildren<MeshCollider>().transform;
            foreach (float side in new[] { -0.71f, 0.73f })
            {
                var cheek = GroundBox(route, "Slide deck side", slide.TransformPoint(new Vector3(side, 1.13f, -0.06f)),
                    Vector3.Scale(slide.lossyScale, new Vector3(0.12f, 2.26f, 1.52f)), teal);
                cheek.transform.rotation = slide.rotation;
                // The outer ladder tubes project beyond the chute. Close their flank, keeping the entry open.
                float ladderSide = side < 0 ? -1.24f : 1.27f;
                var guard = GroundBox(route, "Ladder landing side panel", slide.TransformPoint(new Vector3(ladderSide, 0.91f, 0.79f)),
                    Vector3.Scale(slide.lossyScale, new Vector3(0.16f, 1.82f, 2.24f)), teal);
                guard.transform.rotation = slide.rotation;
                for (int i = 0; i < 5; i++)
                {
                    float z = 1.03f + i * 0.64f;
                    float height = Mathf.Lerp(2.7f, 0.72f, i / 4f);
                    var outside = GroundBox(route, "Chute side support", slide.TransformPoint(new Vector3(side, height * 0.5f, z)),
                        Vector3.Scale(slide.lossyScale, new Vector3(0.14f, height, 0.66f)), teal);
                    outside.transform.rotation = slide.rotation;
                }
            }
            if (!EditorSceneManager.SaveScene(scene, scenePath, saveAsCopy: true))
                throw new System.InvalidOperationException("Could not save Core Fun scene");
        }
        BuildMacScene(scenePath, "CoreFunAlley");
    }

    private static void AddRooftopDistrict(Transform route)
    {
        var district = DoranGroup(route, "Waterworks and swallow court");
        var terracotta = Finish("Clay wall");
        var cream = Finish("Chalk ivory");
        var ink = Finish("Dark trim");
        var yellow = Finish("Painted curb");
        var blue = Finish("Blue masonry");

        // Each front is a full-height solid with a flat, clear landing behind the painted lip.
        RoofWing("Laundry drying deck", 15.2f, 6.4f, 15.0f, 16.6f, terracotta);
        RoofWing("Boiler gallery", 21.6f, 6.4f, 16.4f, 20.4f, terracotta);
        RoofWing("Water tower building", 29.8f, 10.0f, 18.0f, 24.2f, terracotta);

        // The tank sits to one side so a runner arriving from below can see the landing.
        GroundBox(district, "Tank plinth", new(-27.2f, 24.7f, 30.7f), new(5.2f, 1.0f, 5.2f), ink);
        var tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tank.name = "Roof water tank";
        tank.transform.SetParent(district, false);
        tank.transform.position = new(-27.2f, 27.5f, 30.7f);
        tank.transform.localScale = new(4.6f, 2.3f, 4.6f);
        tank.GetComponent<Renderer>().sharedMaterial = Finish("Fence green");
        foreach (float y in new[] { 26.0f, 28.4f, 29.8f })
        {
            var hoop = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hoop.name = "Tank steel hoop";
            hoop.transform.SetParent(district, false);
            hoop.transform.position = new(-27.2f, y, 30.7f);
            hoop.transform.localScale = new(4.7f, 0.085f, 4.7f);
            hoop.GetComponent<Renderer>().sharedMaterial = cream;
            Object.DestroyImmediate(hoop.GetComponent<Collider>());
        }

        // A second silhouette across the alley. The workshop steps up from its original northern roof.
        GroundBox(district, "Workshop upper landing", new(-47, 8.3f, -10.4f), new(12.4f, 16.6f, 6.4f), blue);
        GroundBox(district, "Swallow workshop", new(-48.2f, 10.3f, -20.0f), new(14.0f, 20.6f, 12.8f), blue);
        Trim(district, "Workshop coping", new(-48.2f, 20.49f, -20), new(14.16f, 0.22f, 12.96f), cream);
        for (int i = 0; i < 4; i++)
        {
            float z = -24.3f + 2.8f * i;
            Trim(district, "Workshop clerestory", new(-41.17f, 17.9f, z), new(0.12f, 3.1f, 2.42f), ink);
            Trim(district, "Workshop glazing bar", new(-41.08f, 17.7f, z), new(0.12f, 0.14f, 2.4f), cream);
        }
        AddWorkshopMural(district);

        foreach (var step in new[] { new Vector3(-4.88f, 2.3f, -17.8f), new(-9.08f, 6f, -17.8f), new(-13.28f, 9.7f, -17.8f) })
            Trim(district, "Porch grip paint", step - Vector3.up * 0.17f, new(0.09f, 0.30f, 4.1f), yellow);
        Trim(district, "Facing wall grip paint", new(-35.97f, 6.52f, -17.8f), new(0.10f, 0.31f, 7f), yellow);
        // Mark takeoff and reception of the existing six-unit gap. The center lane stays level.
        foreach (float z in new[] { -0.38f, 6.38f })
            Trim(district, "Roof gap edge paint", new(-23, 13.028f, z), new(5.2f, 0.055f, 0.42f), yellow);

        void RoofWing(string name, float z, float length, float width, float roof, Material wall)
        {
            GroundBox(district, name, new(-23, roof * 0.5f, z), new(width, roof, length), wall);
            float front = z - length * 0.5f;
            float east = -23 + width * 0.5f;
            Trim(district, "Cornice", new(-23, roof - 0.24f, z), new(width + 0.12f, 0.36f, length + 0.14f), cream);
            Trim(district, "Landing grip paint", new(-23, roof - 0.20f, front - 0.095f), new(5.2f, 0.4f, 0.10f), yellow);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                var arrow = Trim(district, "Roof direction chevron", new(-23 + side * 0.55f, roof + 0.024f, front + 2.7f), new(0.28f, 0.048f, 1.65f), yellow);
                arrow.transform.rotation = Quaternion.Euler(0, -side * 40f, 0);
            }
            for (float y = 3.6f; y < roof - 1.5f; y += 4.4f)
            {
                Trim(district, "Recessed factory windows", new(east + 0.04f, y, z), new(0.1f, 2.5f, length - 1.4f), ink);
                for (float offset = -length * 0.5f + 2.1f; offset < length * 0.5f - 0.6f; offset += 2.1f)
                    Trim(district, "Window mullion", new(east + 0.12f, y, z + offset), new(0.12f, 2.5f, 0.14f), cream);
            }
        }
    }

    private static void AddWorkshopMural(Transform district)
    {
        const string path = "Assets/ChaseArt/SwallowGable.mat";
        var paint = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (paint == null)
        {
            paint = new Material(Finish("Chalk ivory"));
            paint.name = "Swallow gable";
            paint.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ChaseArt/SwallowGable.png");
            paint.color = Color.white;
            AssetDatabase.CreateAsset(paint, path);
        }
        var mural = GameObject.CreatePrimitive(PrimitiveType.Quad);
        mural.name = "Swallow gable painting";
        mural.transform.SetParent(district, false);
        mural.transform.position = new(-48.2f, 13.3f, -26.54f);
        mural.transform.localScale = new(13.2f, 13.2f, 1);
        mural.GetComponent<Renderer>().sharedMaterial = paint;
        Object.DestroyImmediate(mural.GetComponent<Collider>());
    }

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
