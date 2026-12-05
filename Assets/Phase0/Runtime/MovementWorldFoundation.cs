using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    [DefaultExecutionOrder(-200)]
    public sealed class MovementWorldFoundation : MonoBehaviour
    {
        public const string SceneName = "MovementWorldFoundationV1";
        public const string CoreFunScene = "CoreFunV1";
        public static bool CoreFun { get; private set; }
        internal const int OfficerAgentType = 670514820;
        private static readonly bool Baseline = MovementPlayground.HasArgument("-foundation-baseline");
        public static MovementWorldFoundation Current { get; private set; }
        public static bool Active => Current != null && !Baseline;

        [SerializeField] private GameObject _upgrades;
        [SerializeField] private Transform[] _zones;
        [SerializeField] private Light _sun;

        internal Transform[] Zones => _zones;

        private void Awake()
        {
            Current = this;
            CoreFun = !Baseline && (gameObject.scene.name == CoreFunScene || CompleteGameMode.Active);
            _upgrades.SetActive(!Baseline);
            if (Baseline || _sun == null) return;
            _sun.color = new Color(1f, 0.94f, 0.84f);
            _sun.shadowStrength = 0.78f;
            RenderSettings.ambientLight = new Color(0.47f, 0.49f, 0.55f);
        }

        private void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            CoreFun = false;
        }
    }
}
