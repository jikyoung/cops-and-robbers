using System;
using Unity.Netcode;
using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    public sealed class MovementPlayground : MonoBehaviour
    {
        public const string SceneName = "MovementPlaygroundV2";
        public static MovementPlayground Instance { get; private set; }

        [Header("Ground and air (world units per second)")]
        [Min(0)] public float WalkSpeed = 11f;
        [Min(1)] public float SprintSpeed = 22f;
        [Min(1)] public float TopSpeed = 34f;
        [Min(1)] public float GroundAcceleration = 145f;
        [Min(1)] public float GroundBrake = 185f;
        [Min(1)] public float AirAcceleration = 58f;
        [Min(1)] public float JumpSteering = 18f;
        [Min(0)] public float AirMoveFromRest = 5.5f;
        [Min(1)] public float JumpFallGravityMultiplier = 1.58f;
        [Min(0)] public float LandingCarrySeconds = 0.36f;

        [Header("Wall chain")]
        [SerializeField] private Collider[] _runWalls;
        [Min(0)] public float WallEntrySpeed = 15f;
        [Min(0)] public float WallAcceleration = 35f;
        [Min(0)] public float WallDuration = 0.78f;
        [Min(1)] public int AirborneRuns = 3;
        [Min(0)] public float WallJumpOut = 19f;
        [Min(0)] public float WallJumpUp = 11.5f;

        [Header("Slide and parkour")]
        [Min(0)] public float SlideDuration = 0.8f;
        [Min(0)] public float SlideRecovery = 0.55f;
        [Min(0)] public float SlideFriction = 12f;
        [Min(0)] public float SlideEntryBoost = 4.5f;
        [Min(0)] public float SlideGradeForce = 57f;
        [Range(0.1f, 1)] public float FastVaultDuration = 0.63f;
        [Range(0, 1)] public float MantleCarry = 0.86f;

        public static bool ThirdPerson => CoreExperienceCourse.Current != null ? !FirstPersonRequested : ThirdPersonRequested;
        private static readonly bool FirstPersonRequested = HasArgument("-core-first");
        private static readonly bool ThirdPersonRequested = HasArgument("-playground-third");

        public static bool HasArgument(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        internal bool CanRunOn(Collider surface)
        {
            if (Array.IndexOf(_runWalls, surface) >= 0) return true;
            return MovementWorldFoundation.CoreFun && surface is BoxCollider && surface.bounds.size.y >= 3.1f &&
                surface.transform.IsChildOf(transform) && VaultObstacle.IsFixedGeometry(surface);
        }

        private void OnGUI()
        {
            if (CompleteGameUI.Current != null) return;
            var player = NetworkManager.Singleton?.LocalClient?.PlayerObject;
            if (player == null || CoreRound.Current == null) return;
            var movement = player.GetComponent<PlayerMovement>();
            bool v2 = CoreRound.Current.PlaygroundMovement.Value;
            string version = v2 ? (ThirdPerson ? "C  /  V2  /  THIRD PERSON" : "B  /  V2  /  FIRST PERSON") : "A  /  V1  /  FIRST PERSON";
            string action = movement.PlaygroundWallRunning ? "WALL RUN   /   SPACE TO PUSH OFF"
                : movement.IsSliding ? "SLIDE" : movement.IsVaulting ? "PARKOUR   /   GRIP AND CLIMB" : "SHIFT  SPRINT     C  SLIDE     SPACE  JUMP";
            if (CoreExperienceCourse.Current is { } course)
            {
                if (MovementWorldFoundation.Active && movement.PlaygroundWallRunning)
                    action = MovementWorldFoundation.CoreFun ? "AIM + RELEASE SPACE   /   HOLD ON NEXT WALL" : "WALL RIDE   /   RELEASE SPACE TO PUSH OFF";
                else if (movement.UsesParkourDepth && movement.PlaygroundWallRunning)
                {
                    float timing = movement.DepthWallSeconds;
                    action = timing is >= 0.22f and <= 0.48f
                        ? "SPACE NOW   /   A OR D TO AIM"
                        : "WALL RUN   /   LOOK UP TO CLIMB";
                }
                string view = movement.PlaygroundThirdPerson ? "THIRD PERSON" : "FIRST PERSON";
                string controls = NeighborhoodExperience.Current != null
                    ? $"V / F2   Change view  |  {view}\nSpace near a ledge to climb"
                    : $"F2   Change view  |  {view}\nTeal: wall route    Gold: ground route";
                GUI.Box(new Rect(Screen.width - 304, 14, 290, 88),
                    $"{course.ModeLabel}     {movement.PlanarSpeed:00.0} u/s\n{action}\n{controls}");
                return;
            }
            GUI.Box(new Rect(Screen.width - 304, 14, 290, 70),
                $"{version}     {movement.PlanarSpeed:00.0} u/s\n{action}\nTeal: wall chain     Gold: ground loop");
        }
    }
}
