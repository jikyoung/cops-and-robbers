using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CopsAndRobbers.Phase0
{
    public sealed class Phase0Performance : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Apply()
        {
            if (Application.isBatchMode) return;
            string scene = SceneManager.GetActiveScene().name;
            if (scene != "Multiplayer" && scene != "Singleplayer" && scene != "ChasePrototype") return;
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
            new GameObject("Phase 0 frame budget").AddComponent<Phase0Performance>();
        }

        private void OnApplicationFocus(bool focused) => Application.targetFrameRate = focused ? 60 : 30;
    }
}
