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
    private const string NavBatchKey = "CopsAndRobbers.Phase0.NavBatch";
    private static double _navDeadline;

    // A real Unity play-mode simulation, not a mock of NavMeshAgent.
    public static void RunNavMeshProbeBatch()
    {
        CreateNavMeshProbe();
        SessionState.SetBool(NavBatchKey, true);
        RestoreNavBatchWatch();
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    private static void RestoreNavBatchWatch()
    {
        if (!SessionState.GetBool(NavBatchKey, false)) return;
        _navDeadline = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update += WatchNavBatch;
    }

    private static void WatchNavBatch()
    {
        if (!EditorApplication.isPlaying)
        {
            if (EditorApplication.timeSinceStartup < _navDeadline) return;
        }
        else
        {
            var probe = Object.FindFirstObjectByType<NavMeshProbe>();
            if (probe != null && probe.Finished)
            {
                FinishNavBatch(probe.Passed ? 0 : 1);
                return;
            }
            if (EditorApplication.timeSinceStartup < _navDeadline) return;
        }
        Debug.LogError("PHASE0_NAV FAIL batch play-mode timeout");
        FinishNavBatch(1);
    }

    private static void FinishNavBatch(int code)
    {
        SessionState.SetBool(NavBatchKey, false);
        EditorApplication.update -= WatchNavBatch;
        EditorApplication.Exit(code);
    }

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
    public static void BuildMac()
    {
        TestPickupRaycast();
        Build(BuildTarget.StandaloneOSX, "Builds/Mac/Phase0.app");
    }

    public static void TestPickupRaycast()
    {
        var fixture = new GameObject("Phase0 interaction regression");
        fixture.transform.position = new Vector3(0, 10000, 0);
        try
        {
            var owner = new GameObject("Player root");
            owner.transform.SetParent(fixture.transform, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(owner.transform, false);
            body.transform.localPosition = Vector3.forward;
            var itemObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            itemObject.transform.SetParent(fixture.transform, false);
            itemObject.transform.localPosition = Vector3.forward * 4;
            itemObject.AddComponent<Rigidbody>().isKinematic = true;
            itemObject.AddComponent<Unity.Netcode.NetworkObject>();
            var item = itemObject.AddComponent<PickupItem>();
            var ray = new Ray(fixture.transform.position, Vector3.forward);
            Physics.SyncTransforms();
            CheckPickup(PlayerInteraction.FindPickupTarget(ray, 10, owner.transform) == item, "own collider ignored");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(fixture.transform, false);
            wall.transform.localPosition = Vector3.forward * 2.5f;
            Physics.SyncTransforms();
            CheckPickup(PlayerInteraction.FindPickupTarget(ray, 10, owner.transform) == null, "wall blocks pickup");
            wall.GetComponent<Collider>().isTrigger = true;
            Physics.SyncTransforms();
            CheckPickup(PlayerInteraction.FindPickupTarget(ray, 10, owner.transform) == item, "trigger ignored");
            itemObject.GetComponent<Collider>().enabled = false;
            var child = GameObject.CreatePrimitive(PrimitiveType.Cube);
            child.transform.SetParent(itemObject.transform, false);
            Physics.SyncTransforms();
            CheckPickup(PlayerInteraction.FindPickupTarget(ray, 10, owner.transform) == item, "child collider resolves pickup parent");
            Debug.Log("PHASE0_PICKUP_TEST PASS cases=4 (real Physics raycasts)");
        }
        finally { Object.DestroyImmediate(fixture); }
    }

    private static void CheckPickup(bool condition, string name)
    {
        if (!condition) throw new BuildFailedException("PHASE0_PICKUP_TEST FAIL " + name);
        Debug.Log("PHASE0_PICKUP_TEST PASS " + name);
    }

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
