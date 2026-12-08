#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        private IEnumerator RunCompleteTour()
        {
            var args = Environment.GetCommandLineArgs();
            string route = args[Array.IndexOf(args, "-complete-tour") + 1];
            if (route.StartsWith("district-", StringComparison.Ordinal))
            {
                yield return RunDistrictRoute(route.Substring(9));
                yield break;
            }
            if (route == "feel-flow")
            {
                yield return ProbeFeelFlow();
                yield break;
            }
            if (route == "feel-items")
            {
                yield return ProbeFeelItems();
                yield break;
            }
            if (route.StartsWith("strategy-", StringComparison.Ordinal))
            {
                yield return ObserveChaseStrategy(route.Substring("strategy-".Length));
                yield break;
            }
            var ui = CompleteGameUI.Current;
            VillaReviewAudio sound = null;
            if (_captureDirectory != null)
                _recorder = StartCoroutine(Record());

            yield return new WaitForSecondsRealtime(1.5f);
            Capture("menu.png");
            yield return null;
            ui.Accept();
            yield return new WaitForSecondsRealtime(2);
            Capture("guide.png");
            yield return null;
            ui.Accept();
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation, "menu starts round");
            yield return new WaitForSeconds(.4f);
            if (_captureDirectory != null)
            {
                yield return WaitUntil(() => _move.ActivePlaygroundCamera != null, "game audio listener ready", 8);
                sound = VillaReviewAudio.RecordListener(_move.ActivePlaygroundCamera, 165);
            }
            var frames = new List<float>();
            bool sampling = true;
            IEnumerator Sample()
            {
                while (sampling) { frames.Add(Time.unscaledDeltaTime * 1000); yield return null; }
            }
            StartCoroutine(Sample());
            Capture("preparation.png");
            if (route == "roof")
            {
                yield return WalkGround(new Vector3(0, 0, -17.8f));
                yield return TestWaterTowerRun(false);
                yield return WalkTo(new Vector3(-22.5f, 0, 39.4f), false);
                yield return WaitUntil(() => _controller.isGrounded && _move.PlaygroundFeet < 1, "land behind water tower", 5);
            }
            else
            {
                yield return WalkGround(new Vector3(-57, 0, -35));
                yield return WalkGround(new Vector3(-52, 0, 44));
            }
            yield return WalkGround(CompleteGameMap.TrophyPosition + Vector3.back * 2.9f);
            Steer(Vector2.zero);
            Look((CompleteGameMap.TrophyPosition + Vector3.up * 2 - Position).normalized);
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Hunt, "hunt begins in real time", 22);
            var capture = _player.GetComponent<PlayerCaptureState>();
            Check(_round.CanStealTrophy(capture), $"reached trophy on foot {Position:F2}");
            Steer(Vector2.zero, CharacterButton.Interact);
            Press(CharacterButton.Interact);
            yield return new WaitForSeconds(.7f);
            Capture("trophy.png");
            yield return WaitUntil(() => _round.HasTrophy, "hold E to take trophy", 4);
            Steer(Vector2.zero);
            Debug.Log($"COMPLETE_TOUR trophy route={route} at={Position:F2}");
            yield return null;
            Capture("return-objective.png");
            yield return WalkGround(new Vector3(-52, 0, 44));
            yield return WalkGround(new Vector3(-57, 0, -35));
            yield return WalkGround(CompleteGameMap.HomePosition);
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Result, "home resolves mission");
            sampling = false;
            frames.Sort();
            float total = 0;
            foreach (float frame in frames) total += frame;
            Debug.Log($"COMPLETE_TOUR route={route} outcome={_round.Outcome} score={_round.FinalScore} " +
                $"frames={frames.Count} meanFps={1000f*frames.Count/total:F1} p95ms={frames[(int)(frames.Count*.95f)]:F1} " +
                $"rendered={!Application.isBatchMode} size={Screen.width}x{Screen.height} guid={Application.buildGUID}");
            Check(_round.Outcome == SoloOutcome.TrophyReturned, "complete a trophy run with normal owner locomotion");
            yield return new WaitForSecondsRealtime(1);
            Capture("result.png");
            yield return new WaitForSecondsRealtime(2);
            ui.Back();
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Lobby, "result returns to menu");
            yield return new WaitForSecondsRealtime(.9f);
            _recording = false;
            if (_recorder != null) yield return _recorder;
            if (sound != null) sound.Finish(Path.Combine(_captureDirectory, "game-audio.wav"));
        }

        private IEnumerator WalkGround(Vector3 goal)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = MovementWorldFoundation.OfficerAgentType,
                areaMask = NavMesh.AllAreas };
            var path = new NavMeshPath();
            Check(NavMesh.SamplePosition(Position - Vector3.up * 3, out var from, 6, filter) &&
                NavMesh.SamplePosition(goal, out var to, 5, filter) &&
                NavMesh.CalculatePath(from.position, to.position, filter, path) &&
                path.status == NavMeshPathStatus.PathComplete, $"ground route exists: {Position:F2} to {goal:F2}");
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++)
            {
                if (_round.Status.Value.Phase == RoundPhase.Result) break;
                yield return WalkTo(corners[i], i < corners.Length - 1);
            }
        }

        private IEnumerator WalkTo(Vector3 destination, bool corner)
        {
            float end = Time.time + 12;
            float radius = corner ? 1.45f : .85f;
            while (Time.time < end && _round.Status.Value.Phase != RoundPhase.Result)
            {
                Vector3 delta = Vector3.ProjectOnPlane(destination - Position, Vector3.up);
                if (delta.magnitude <= radius) break;
                Look(delta.normalized);
                Steer(Vector2.up, delta.sqrMagnitude > 18 ? Sprint : 0);
                yield return null;
            }
            Steer(Vector2.zero);
            if (_round.Status.Value.Phase == RoundPhase.Result) yield break;
            Check(Time.time < end, $"walked to {destination:F2}, actual {Position:F2}");
        }
    }
}
#endif
