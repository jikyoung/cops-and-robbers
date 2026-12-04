using System;
using CopsAndRobbers.Phase0;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class ChasePrototypeTools
{
    private const string PvpScene = "Assets/Scenes/PvpPrototypeV01.unity";

    public static void BuildPvpMac()
    {
        if (!System.IO.File.Exists(PvpScene)) CreatePvpPrototype();
        BuildMacScene(PvpScene, "PvpPrototypeV01");
    }

    public static void BuildPvpWindows()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            throw new BuildFailedException("Install the Windows Build Support module for this Unity editor.");
        if (!System.IO.File.Exists(PvpScene)) CreatePvpPrototype();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { PvpScene },
            locationPathName = "Builds/Windows/PvpPrototypeV01.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("PvP Windows build failed");
    }

    [MenuItem("Chase Prototype/Create PvP Prototype v0.1")]
    public static void CreatePvpPrototype()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(BoramaeScene);
        var arena = GameObject.Find("Box arena").transform;
        var floor = arena.Find("Floor");
        floor.position = new Vector3(0, -0.5f, 0);
        floor.localScale = new Vector3(340, 1, 280);
        var landscape = arena.Find("Boramae landscape playground");
        var ground = landscape.Find("Blockout and navigation");
        var art = landscape.Find("Art sample");
        for (int i = ground.childCount - 1; i >= 0; i--)
            if (ground.GetChild(i).name == "Airborne boundary") Object.DestroyImmediate(ground.GetChild(i).gameObject);
        Object.DestroyImmediate(art.Find("Distant north grove").gameObject);
        Object.DestroyImmediate(art.Find("Distant east grove").gameObject);

        var extension = DoranGroup(arena, "PvP playtest connections");
        AddBoundary(extension, new Vector3(-170, 16, 0), new Vector3(1, 32, 280));
        AddBoundary(extension, new Vector3(170, 16, 0), new Vector3(1, 32, 280));
        AddBoundary(extension, new Vector3(0, 16, -140), new Vector3(340, 32, 1));
        AddBoundary(extension, new Vector3(0, 16, 140), new Vector3(340, 32, 1));

        Material paving = PvpMaterial("Pale concrete");
        Material stone = PvpMaterial("Sandstone");
        Material lawn = PvpMaterial("Berm");
        Material green = PvpMaterial("Canopy light");
        Material timber = PvpMaterial("Timber");
        Material roof = PvpMaterial("Teal enamel");
        void Road(string name, float x, float z, float width, float depth)
            => GroundBox(extension, name, new Vector3(x, 0.025f, z), new Vector3(width, 0.05f, depth), paving);
        Road("West promenade extension", -101, 39, 75, 9);
        Road("East promenade extension", 98, 39, 79, 9);
        Road("West woods path", -121, 10, 10, 195);
        Road("North woodland loop", -34, 101, 176, 10);
        Road("East alley spine", 120, 15, 12, 168);
        Road("Jail south connector", -7, -75, 258, 10);
        Road("Park to jail connector", 52, -58, 11, 56);
        Road("Jail courtyard", 111, -89, 37, 35);
        Road("South woodland path", -72, -47, 10, 73);

        var woods = DoranGroup(extension, "Woodland cover");
        for (int i = 0; i < 23; i++)
        {
            float x = -151 + i % 5 * 15 + (i / 5 % 2 == 0 ? 0 : 4);
            float z = -54 + i / 5 * 29 + i % 3 * 5;
            if (Mathf.Abs(x + 121) < 7 || Mathf.Abs(z - 39) < 7) continue;
            GroundBox(woods, "Tree trunk", new Vector3(x, 4, z), new Vector3(2.6f, 8, 2.6f), timber);
            Trim(woods, "Tree crown", new Vector3(x, 9, z), new Vector3(7, 5, 7), green);
        }
        GroundBox(woods, "Thick woodland hedge", new Vector3(-103, 3.4f, 57), new Vector3(14, 6.8f, 5), lawn);
        GroundBox(woods, "Woodland blind bend", new Vector3(-89, 3.8f, -2), new Vector3(4.5f, 7.6f, 19), stone);
        GroundBox(woods, "Woodland footbridge mound", new Vector3(-68, 1.9f, 76), new Vector3(18, 3.8f, 14), lawn);
        GroundBox(woods, "North low crossing wall", new Vector3(9, 2.1f, 94), new Vector3(10, 4.2f, 1), stone);
        GroundBox(woods, "Northern stand of trees", new Vector3(37, 4, 80), new Vector3(17, 8, 9), lawn);

        var alley = DoranGroup(extension, "Alley and building");
        GroundBox(alley, "West alley building", new Vector3(96, 4.3f, 16), new Vector3(27, 8.6f, 29), stone);
        GroundBox(alley, "Roof approach platform", new Vector3(96, 2.3f, 33), new Vector3(8, 4.6f, 5), roof);
        GroundBox(alley, "South alley cover wall", new Vector3(93, 3.4f, -16), new Vector3(1.2f, 6.8f, 19), stone);
        GroundBox(alley, "East alley service wing", new Vector3(146, 4.5f, -14), new Vector3(26, 9, 21), stone);
        GroundBox(alley, "Shelter roof", new Vector3(145, 8.5f, 39), new Vector3(26, 1.2f, 21), roof);
        for (int side = -1; side <= 1; side += 2)
            GroundBox(alley, "Shelter side", new Vector3(145, 4, 39 + side * 9.9f), new Vector3(26, 8, 1.2f), stone);
        GroundBox(alley, "Inside shelter cover", new Vector3(145, 2.8f, 39), new Vector3(4, 5.6f, 7), timber);
        GroundBox(alley, "North alley service yard", new Vector3(101, 3.2f, 70), new Vector3(17, 6.4f, 13), stone);
        GroundBox(extension, "South lane screen", new Vector3(21, 3.3f, -67), new Vector3(5, 6.6f, 20), stone);
        GroundBox(extension, "Jail approach screen", new Vector3(89, 3.15f, -91), new Vector3(2, 6.3f, 13), stone);
        GroundBox(extension, "Station exterior cover", new Vector3(139, 4.5f, -103), new Vector3(20, 9, 15), roof);
        arena.Find("Jail").position = new Vector3(111, 0, -89);
        arena.gameObject.AddComponent<PvpArena>();

        if (!EditorSceneManager.SaveScene(scene, PvpScene)) throw new InvalidOperationException("Could not save PvP scene.");
        Debug.Log("PVP_MAP 340x280 playground woods alley shelter jail");
    }

    private static Material PvpMaterial(string name) => AssetDatabase.LoadAssetAtPath<Material>(BoramaeFolder + "/" + name + ".mat");
}
