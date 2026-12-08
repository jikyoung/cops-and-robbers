using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CopsAndRobbers.Phase0
{
    public sealed class Phase0Performance : MonoBehaviour
    {
        private bool _fixedTestCap;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply()
        {
            if (Application.isBatchMode) return;
            string scene = SceneManager.GetActiveScene().name;
            if (scene is not ("Multiplayer" or "Singleplayer" or "ChasePrototype" or "MainNeighborhood" or "DoranVillageA01" or "BoramaeParkB01" or MovementPlayground.SceneName or CoreExperienceCourse.SceneName or NeighborhoodExperience.SceneName or MovementWorldFoundation.SceneName or MovementWorldFoundation.CoreFunScene or CompleteGameMode.SceneName or PursuitNeighborhood.SceneName)) return;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            var pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null) pipeline = GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null)
            {
                var runtimePipeline = Instantiate(pipeline);
                runtimePipeline.renderScale = 0.75f;
                runtimePipeline.shadowDistance = 20;
                QualitySettings.renderPipeline = runtimePipeline;
            }
            foreach (var camera in Camera.allCameras)
                if (camera.TryGetComponent<UniversalAdditionalCameraData>(out var data)) data.renderPostProcessing = false;
            var budget = new GameObject("Phase 0 frame budget").AddComponent<Phase0Performance>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var args = Environment.GetCommandLineArgs();
            budget._fixedTestCap = Array.IndexOf(args, "-experience-test") >= 0 ||
                Array.IndexOf(args, "-playground-test") >= 0 ||
                (Array.IndexOf(args, "-experience-course") >= 0 && Array.IndexOf(args, "-b01-tour") >= 0);
#endif
        }

        private void OnApplicationFocus(bool focused) => Application.targetFrameRate = focused || _fixedTestCap ? 60 : 30;
    }
}
