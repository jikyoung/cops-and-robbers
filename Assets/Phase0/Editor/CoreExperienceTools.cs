using System;
using CopsAndRobbers.Phase0;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class ChasePrototypeTools
{
    private const string CoreExperienceScene = "Assets/Scenes/" + CoreExperienceCourse.SceneName + ".unity";

    public static void BuildCoreExperienceMac()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CoreExperienceScene) == null ||
            MovementPlayground.HasArgument("-core-regenerate")) SetUpCoreExperience();
        BuildMacScene(CoreExperienceScene, "CoreExperienceV2");
    }

    [MenuItem("Tools/Police and Thieves/Set Up Core Experience v2")]
    public static void SetUpCoreExperience()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(PlaygroundScene);
        var arena = UnityEngine.Object.FindFirstObjectByType<ChaseArena>();
        var course = arena.gameObject.AddComponent<CoreExperienceCourse>();
        var layout = DoranGroup(arena.transform, "Market chase");
        arena.transform.Find("Jail").position = new Vector3(34, 0, -5);
        var pale = Finish("Chalk ivory");
        var clay = Finish("Clay wall");
        var gold = Finish("Clay coping");
        var teal = AssetDatabase.LoadAssetAtPath<Material>(BoramaeFolder + "/Teal enamel.mat");
        var green = Finish("Garden wall");

        // The central crossing connects a north-west loop to a south-east loop.
        Trim(layout, "Shared crossing", new Vector3(0, 0.07f, -19.7f), new Vector3(56, 0.03f, 6.2f), pale);
        Trim(layout, "North west return lane", new Vector3(-9.4f, 0.07f, -0.4f), new Vector3(4, 0.03f, 32), pale);
        Trim(layout, "North west connector", new Vector3(-13.7f, 0.07f, 14), new Vector3(13, 0.03f, 4), pale);
        Trim(layout, "South east lane", new Vector3(13, 0.07f, -41), new Vector3(29, 0.03f, 6.2f), pale);
        Trim(layout, "Approach to crossing", new Vector3(0, 0.07f, -30.5f), new Vector3(7, 0.03f, 24f), pale);
        for (int i = 0; i < 12; i++)
        {
            Trim(layout, "North west loop marker", new Vector3(-26 + 2 * i, 0.095f, -19.7f),
                new Vector3(1.1f, 0.035f, 0.26f), teal);
            Trim(layout, "South east loop marker", new Vector3(4 + 2 * i, 0.095f, -19.7f),
                new Vector3(1.1f, 0.035f, 0.26f), gold);
        }

        GroundBox(layout, "Market service wall", new Vector3(12.6f, 4.3f, -11.8f),
            new Vector3(1.35f, 8.6f, 7.5f), clay);
        Trim(layout, "Service wall coping", new Vector3(12.6f, 8.65f, -11.8f),
            new Vector3(1.55f, 0.22f, 7.7f), pale);
        GroundBox(layout, "Market yard screen", new Vector3(11.5f, 3.9f, 38.5f),
            new Vector3(4.2f, 7.8f, 1.25f), clay);
        Trim(layout, "Yard screen coping", new Vector3(11.5f, 7.89f, 38.5f),
            new Vector3(4.4f, 0.25f, 1.45f), pale);
        Sign(layout, "MARKET CROSSING", new Vector3(10.8f, 6.1f, -15.62f), 0, 9, "Dark trim");

        // The rear terrace becomes a market-stall roof with a ground ramp and an adjoining lower deck.
        foreach (float z in new[] { 23.55f, 32.45f })
            Trim(layout, "Market stall roof edge", new Vector3(-12, 6.13f, z), new Vector3(7.16f, 0.42f, 0.18f), teal);
        Trim(layout, "Market stall roof facing", new Vector3(-15.54f, 5.4f, 28),
            new Vector3(0.13f, 1.12f, 9.02f), teal);

        var slideAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChaseArt/Playground Lane.prefab");
        var slide = slideAsset.transform.Find("Slide");
        if (slide != null)
        {
            var prop = UnityEngine.Object.Instantiate(slide, layout);
            prop.SetPositionAndRotation(new Vector3(-36, 0, 32), Quaternion.Euler(0, 90, 0));
            foreach (var collider in prop.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(collider);
        }
        foreach (float z in new[] { -29f, -24f, 21f, 31f })
        {
            GroundBox(layout, "Neighbourhood planter", new Vector3(-37, 0.65f, z), new Vector3(2.4f, 1.3f, 2.4f), clay);
            Trim(layout, "Planter leaves", new Vector3(-37, 1.5f, z), new Vector3(1.9f, 0.7f, 1.9f), green);
        }

        var trials = DoranGroup(layout, "Trial posts");
        var straight = DoranGroup(trials, "Straight post");
        straight.position = new Vector3(-18, 0, -25);
        var loop = DoranGroup(trials, "Route post");
        loop.position = new Vector3(0, 0, -41);
        var exits = DoranGroup(layout, "Search exits");
        foreach (var point in new[] {
            new Vector3(0, 0, -19), new Vector3(-24, 0, -19), new Vector3(24, 0, -19),
            new Vector3(24, 0, -11), new Vector3(15, 0, 5), new Vector3(0, 0, 14), new Vector3(13.2f, 4.4f, 28),
            new Vector3(0, 4.4f, 33), new Vector3(-12, 6.2f, 30), new Vector3(-22, 0, 36),
            new Vector3(0, 0, -40), new Vector3(24, 0, -40) })
            DoranGroup(exits, $"Exit {exits.childCount + 1}").position = point;
        var settings = new SerializedObject(course);
        settings.FindProperty("_straightPost").objectReferenceValue = straight;
        settings.FindProperty("_loopPost").objectReferenceValue = loop;
        var exitArray = settings.FindProperty("_searchExits");
        exitArray.arraySize = exits.childCount;
        for (int i = 0; i < exits.childCount; i++) exitArray.GetArrayElementAtIndex(i).objectReferenceValue = exits.GetChild(i);
        settings.ApplyModifiedPropertiesWithoutUndo();

        var round = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<CoreRound>());
        round.FindProperty("_preparationSeconds").floatValue = 10;
        round.FindProperty("_huntSeconds").floatValue = 75;
        round.ApplyModifiedPropertiesWithoutUndo();

        if (!EditorSceneManager.SaveScene(scene, CoreExperienceScene, saveAsCopy: true))
            throw new InvalidOperationException("Could not save the Core Experience scene");
        Debug.Log("CORE_EXPERIENCE_SETUP market crossing, two ground loops, roof and ramp access");
    }
}
