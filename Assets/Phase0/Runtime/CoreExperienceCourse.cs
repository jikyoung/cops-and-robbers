using System;
using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    public sealed class CoreExperienceCourse : MonoBehaviour
    {
        public const string SceneName = "CoreExperienceV2";
        public static CoreExperienceCourse Current { get; private set; }
        private static readonly bool PracticeRequested = MovementPlayground.HasArgument("-core-practice");
        private static readonly bool StraightRequested = MovementPlayground.HasArgument("-core-straight");
        private static readonly bool LoopRequested = MovementPlayground.HasArgument("-core-loop");

        [SerializeField, Min(1)] private float _policeSprint = 29f;
        [SerializeField, Min(1)] private float _policeClimb = 15f;
        [SerializeField, Min(1)] private float _hearingDistance = 27f;
        [SerializeField] private Transform _straightPost;
        [SerializeField] private Transform _loopPost;
        [SerializeField] private Transform[] _searchExits;

        public bool Practice => PracticeRequested;
        public bool Straight => StraightRequested;
        public bool Loop => LoopRequested;
        internal bool DepthRequested => !MovementPlayground.HasArgument("-core-e01-depth");
        public bool SituationalPolice => !MovementPlayground.HasArgument("-core-legacy-police");
        public float PoliceSprint => _policeSprint;
        internal float FlatChaseSpeed
        {
            get
            {
                var args = Environment.GetCommandLineArgs();
                int index = Array.IndexOf(args, "-core-police-flat-speed");
                return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out int speed)
                    && speed is (26 or 29) ? speed : _policeSprint;
            }
        }
        public float PoliceClimb => _policeClimb;
        public float HearingDistance => _hearingDistance;
        public Vector3? PolicePost => CompleteGameMode.Active ? CompleteGameMap.TrophyPosition + new Vector3(6, 0, 2)
            : Straight ? _straightPost.position : Loop ? _loopPost.position : null;
        public Transform[] SearchExits => _searchExits;
        public Vector3 ItemStart => Straight ? new Vector3(-29, 1, -34) : new Vector3(2.5f, 1, -22);
        public string ModeLabel => Practice ? "FREE MOVEMENT" : MovementWorldFoundation.Current != null ? "PLAYGROUND LANE"
            : NeighborhoodExperience.Current != null ? "DORAN NEIGHBORHOOD"
            : Straight ? "STRAIGHT CHASE" : Loop ? "ROUTE CHASE" : "MARKET CHASE";

        private void Awake() => Current = this;

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
