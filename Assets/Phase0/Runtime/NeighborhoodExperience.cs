using System;
using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    public sealed class NeighborhoodExperience : MonoBehaviour
    {
        public const string SceneName = "NeighborhoodExperienceV1";
        public static NeighborhoodExperience Current { get; private set; }
        private static readonly float[] Accelerations = { 90, 145, 50 };
        private static readonly float[] Brakes = { 120, 185, 70 };
        private static readonly float[] Caps = { 26, 24, 34 };
        private const byte LegacyMotion = 16;
        private const byte ShortWarning = 32;

        private byte Profile => CoreRound.Current?.NeighborhoodProfile.Value ?? 0;
        internal bool BasicParkour => (Profile & LegacyMotion) == 0;
        internal float Acceleration => Accelerations[(Profile & 3)];
        internal float Brake => Brakes[(Profile & 3)];
        internal float SpecialCap => Caps[(Profile >> 2) & 3];
        internal float Warning => (Profile & ShortWarning) != 0 ? 0.30f : 0.48f;

        internal static byte RequestedProfile()
        {
            string[] args = Environment.GetCommandLineArgs();
            int warning = MovementPlayground.HasArgument("-neighborhood-warning-short") ? ShortWarning : 0;
            if (MovementPlayground.HasArgument("-neighborhood-e02"))
                return (byte)(LegacyMotion | warning | 1 | (2 << 2));
            int Find(string flag, string[] options)
            {
                int index = Array.IndexOf(args, flag);
                return index >= 0 && index + 1 < args.Length ? Mathf.Max(0, Array.IndexOf(options, args[index + 1])) : 0;
            }
            int motion = Find("-neighborhood-inertia", new[] { "90", "145", "50" });
            int cap = Find("-neighborhood-cap", new[] { "26", "24", "34" });
            return (byte)(motion | (cap << 2) | warning);
        }

        private void Awake() => Current = this;

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
