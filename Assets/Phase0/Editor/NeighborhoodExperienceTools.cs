using System.Linq;
using CopsAndRobbers.Phase0;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class ChasePrototypeTools
{
    private const string NeighborhoodExperienceScene = "Assets/Scenes/" + NeighborhoodExperience.SceneName + ".unity";

    public static void BuildNeighborhoodExperienceMac()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(NeighborhoodExperienceScene) == null ||
            MovementPlayground.HasArgument("-neighborhood-regenerate")) SetUpNeighborhoodExperience();
        BuildMacScene(NeighborhoodExperienceScene, NeighborhoodExperience.SceneName);
    }

    [MenuItem("Tools/Police and Thieves/Set Up Neighborhood Experience v1")]
    public static void SetUpNeighborhoodExperience()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(DoranScene);
        Transform arena = GameObject.Find("Box arena").transform;
        Transform district = arena.Find("Doran Village A-01");
        Object.DestroyImmediate(district.Find("Doran route markers").gameObject);
        foreach (Transform sign in district.Cast<Transform>().Where(child => child.GetComponent<TextMesh>() != null
            || child.name.EndsWith(" sign", System.StringComparison.Ordinal)).ToArray())
            Object.DestroyImmediate(sign.gameObject);
        Transform boundary = district.Find("Blockout boundaries");
        arena.Find("Floor").localScale = new Vector3(160, 1, 140);
        foreach (Transform wall in boundary)
        {
            if (wall.name == "North-south boundary")
                wall.position += Vector3.forward * Mathf.Sign(wall.position.z) * 10;
            else if (wall.name == "East-west boundary")
                wall.localScale += Vector3.forward * 20;
        }

        arena.gameObject.AddComponent<NeighborhoodExperience>();
        var course = new SerializedObject(arena.gameObject.AddComponent<CoreExperienceCourse>());
        var movement = new SerializedObject(arena.gameObject.AddComponent<MovementPlayground>());
        Transform alley = district.Find("Red brick alleys");
        Transform street = DoranGroup(district, "Villa parking and streets");
        AddNeighborhoodStreet(street);
        AddVillaFronts(alley);
        var park = district.Find("Children's park");
        foreach (Vector3 tree in new[] { new Vector3(-11, 1.8f, -11), new Vector3(11, 1.8f, 21) })
        {
            Trim(park, "Park tree trunk", tree + Vector3.up * 3.15f, new Vector3(0.65f, 6.3f, 0.61f), Finish("Chestnut"));
            Trim(park, "Tree crown", tree + new Vector3(0, 7.1f, 0), new Vector3(5.7f, 3.4f, 5.2f), Finish("Fence green"));
            Trim(park, "Upper tree crown", tree + new Vector3(0.7f, 8.4f, -0.3f), new Vector3(4.8f, 2.3f, 4.8f), Finish("Garden wall"));
        }

        Collider[] walls = alley.Cast<Transform>().Where(t => t.name.EndsWith("brick house", System.StringComparison.OrdinalIgnoreCase))
            .Select(t => (Collider)t.GetComponent<BoxCollider>()).ToArray();
        var runWalls = movement.FindProperty("_runWalls");
        runWalls.arraySize = walls.Length;
        for (int i = 0; i < walls.Length; i++) runWalls.GetArrayElementAtIndex(i).objectReferenceValue = walls[i];
        movement.ApplyModifiedPropertiesWithoutUndo();

        Transform patrol = district.Find("Police patrol");
        Transform parkPost = patrol.Find("Park post");
        course.FindProperty("_straightPost").objectReferenceValue = parkPost;
        course.FindProperty("_loopPost").objectReferenceValue = parkPost;
        var exits = course.FindProperty("_searchExits");
        exits.arraySize = patrol.childCount;
        for (int i = 0; i < patrol.childCount; i++) exits.GetArrayElementAtIndex(i).objectReferenceValue = patrol.GetChild(i);
        course.ApplyModifiedPropertiesWithoutUndo();

        var round = new SerializedObject(Object.FindFirstObjectByType<CoreRound>());
        round.FindProperty("_preparationSeconds").floatValue = 20;
        round.FindProperty("_huntSeconds").floatValue = 120;
        round.ApplyModifiedPropertiesWithoutUndo();
        var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(light => light.type == LightType.Directional);
        if (sun != null) sun.transform.rotation = Quaternion.Euler(46, -28, 0);

        if (!EditorSceneManager.SaveScene(scene, NeighborhoodExperienceScene, saveAsCopy: true))
            throw new System.InvalidOperationException("Could not save Neighborhood Experience v1");
        Debug.Log("NEIGHBORHOOD_EXPERIENCE_SETUP 160x140, villa lanes, playground, parking and terrace");
    }

    private static void AddNeighborhoodStreet(Transform street)
    {
        var pavement = Finish("Pavement");
        var ivory = Finish("Chalk ivory");
        var windows = Finish("Dark trim");
        var brick = Finish("Clay coping");
        var teal = Finish("Fence green");
        Trim(street, "Central street surface", new Vector3(0, 0.029f, -35), new Vector3(117, 0.04f, 10), pavement);
        Trim(street, "Northern street surface", new Vector3(0, 0.031f, 45), new Vector3(115, 0.04f, 8), pavement);
        for (int i = -3; i <= 3; i++)
            Trim(street, "Playground crossing", new Vector3(i * 1.55f, 0.063f, -35), new Vector3(0.74f, 0.025f, 7), ivory);
        for (int i = 0; i < 4; i++)
        {
            float z = 7 + 7 * i;
            Trim(street, "Parking bay line", new Vector3(-58, 0.06f, z), new Vector3(8, 0.03f, 0.16f), ivory);
        }

        AddParkedVehicle(street, new Vector3(-58, 0, 11), teal, windows, 3.8f);
        AddParkedVehicle(street, new Vector3(-58, 0, 25), ivory, windows, 4.65f);
        AddParkedVehicle(street, new Vector3(37, 0, -51), Finish("Blue masonry"), windows, 3.5f);
        AddParkedVehicle(street, new Vector3(49, 0, -51), brick, windows, 3.3f);

        GroundBox(street, "Low brick garden wall", new Vector3(-21.3f, 0.8f, -23), new Vector3(6.3f, 1.6f, 0.8f), brick);
        GroundBox(street, "West garden return", new Vector3(-19.5f, 2.57f, 12), new Vector3(0.7f, 5.14f, 6.1f), brick);
        GroundBox(street, "Laundry courtyard screen", new Vector3(-16, 2.6f, 13.2f), new Vector3(6.2f, 5.2f, 0.65f), brick);
        GroundBox(street, "Courtyard recycling box", new Vector3(-18.1f, 0.84f, 9.5f), new Vector3(1.1f, 1.68f, 1.05f), teal);
        GroundBox(street, "Courtyard utility cabinet", new Vector3(-14.55f, 1.44f, 15.9f), new Vector3(1.25f, 2.88f, 1.1f), ivory);

        foreach (Vector3 post in new[] { new Vector3(-14, 0, -39), new Vector3(17, 0, -31),
            new Vector3(-16, 0, 39), new Vector3(19, 0, 48) })
        {
            Trim(street, "Utility light pole", post + Vector3.up * 4.7f, new Vector3(0.19f, 9.4f, 0.20f), windows);
            Trim(street, "Utility light cap", post + new Vector3(0.5f, 9.36f, 0), new Vector3(1.1f, 0.19f, 0.45f), ivory);
        }
    }

    private static void AddParkedVehicle(Transform street, Vector3 at, Material paint, Material glass, float roof)
    {
        GroundBox(street, "Parked vehicle", at + new Vector3(0, 1.1f, 0), new Vector3(7.2f, 2.2f, 3.45f), paint);
        GroundBox(street, "Vehicle cabin", at + new Vector3(-0.62f, (roof + 2.1f) * 0.5f, 0),
            new Vector3(4.85f, roof - 2.1f, 3.12f), glass);
        Trim(street, "Vehicle roof", at + new Vector3(-0.62f, roof + 0.02f, 0), new Vector3(4.94f, 0.12f, 3.18f), paint);
        foreach (float x in new[] { -2.28f, 2.15f })
        foreach (float z in new[] { -1.57f, 1.57f })
            Trim(street, "Tire", at + new Vector3(x, 0.57f, z), new Vector3(1.21f, 1.11f, 0.5f), glass);
    }

    private static void AddVillaFronts(Transform alley)
    {
        var glass = Finish("Dark trim");
        var trim = Finish("Chalk ivory");
        var wall = Finish("Clay coping");
        foreach (Transform house in alley.Cast<Transform>().Where(t => t.name.EndsWith("brick house", System.StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float face = house.position.x + side * house.localScale.x * 0.5f;
                for (int floor = 0; floor < 3; floor++)
                foreach (float offset in new[] { -6.9f, -2.3f, 2.3f, 6.9f })
                {
                    var center = new Vector3(face, 2.3f + floor * 3.9f, house.position.z + offset);
                    Trim(alley, "Villa window surround", center + Vector3.right * side * 0.035f, new Vector3(0.12f, 2.2f, 2.48f), trim);
                    Trim(alley, "Villa glazing", center + Vector3.right * side * 0.11f, new Vector3(0.11f, 1.92f, 2.23f), glass);
                    Trim(alley, "Villa window mullion", center + Vector3.right * side * 0.17f, new Vector3(0.1f, 1.9f, 0.10f), trim);
                    if (floor > 0 && offset > 0)
                        Trim(alley, "Villa sill and railing", center + new Vector3(0.64f * side, -1.1f, 0),
                            new Vector3(1.35f, 0.29f, 2.68f), wall);
                }
                Trim(alley, "Villa entrance", new Vector3(face + 0.13f * side, 1.85f, house.position.z),
                    new Vector3(0.25f, 3.7f, 2.7f), glass);
                Trim(alley, "Villa rain canopy", new Vector3(face + 0.59f * side, 3.78f, house.position.z),
                    new Vector3(1.25f, 0.35f, 3.14f), trim);
            }
        }
    }
}
