using System.IO;
using CopsAndRobbers.Phase0;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Phase0Tools
{
    [MenuItem("Phase0/Open sample multiplayer")]
    public static void OpenSample()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene("Assets/Scenes/Multiplayer.unity");
    }

    [MenuItem("Phase0/Create NavMesh probe scene")]
    public static void CreateNavMeshProbe()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("NavMesh experiment").AddComponent<NavMeshProbe>();
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.position = new Vector3(0, 30, -18);
        camera.transform.LookAt(Vector3.zero);
        camera.orthographic = true;
        camera.orthographicSize = 16;
        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
        Directory.CreateDirectory("Assets/Phase0/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Phase0/Scenes/NavMeshProbe.unity");
        AssetDatabase.Refresh();
        Debug.Log("PHASE0_SETUP NavMesh scene created; enter Play to run two chase legs");
    }

    [MenuItem("Phase0/Build/Mac sample (Mono)")]
    public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/Mac/Phase0.app");

    [MenuItem("Phase0/Build/Windows sample (Mono)")]
    public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Phase0.exe");

    private static void Build(BuildTarget target, string output)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            throw new BuildFailedException($"Install build support for {target} first.");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Multiplayer.unity" },
            locationPathName = output,
            target = target,
            options = BuildOptions.Development
        });
        Debug.Log($"PHASE0_BUILD target={target} result={report.summary.result} errors={report.summary.totalErrors}");
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"Build failed: {report.summary.result}");
    }
}
