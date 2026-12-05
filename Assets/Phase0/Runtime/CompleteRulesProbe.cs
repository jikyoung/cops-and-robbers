#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CopsAndRobbers.Phase0
{
    public sealed class CompleteRulesProbe : MonoBehaviour
    {
        private CoreRound _round;
        private PlayerCaptureState _player;
        private PoliceNpc _police;
        private Keyboard _keyboard;
        private CompleteGameUI _ui;
        private int _results;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (CompleteGameMode.Active && MovementPlayground.HasArgument("-complete-rules-test"))
                new GameObject("Solo round integration probe").AddComponent<CompleteRulesProbe>();
        }

        private IEnumerator Start()
        {
            yield return Wait(() =>
            {
                _round = CoreRound.Current;
                _ui = CompleteGameUI.Current;
                _police = FindFirstObjectByType<PoliceNpc>();
                return _round != null && _round.IsServer && _ui != null && _police != null && _police.IsSpawned &&
                    NetworkManager.Singleton.LocalClient?.PlayerObject != null;
            }, "UI and loopback host ready", 25);
            _player = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerCaptureState>();
            _keyboard = LocalNetworkProbe.PairTestInput(_player.NetworkObject);
            _round.Status.OnValueChanged += CountResult;
            // Rule fixtures isolate simultaneous outcomes from the independent navigation and chase probes.
            _police.HoldWorldNavigationForProbe(true);
            Check(_ui.ScreenPage == CompleteGameUI.Page.Main, "standalone launch opens main");
            _ui.Accept();
            Check(_ui.ScreenPage == CompleteGameUI.Page.Guide, "solo opens controls and goals");
            _ui.Accept();
            yield return Wait(() => _round.Status.Value.Phase == RoundPhase.Preparation, "preparation begins");
            Place(CompleteGameMap.TrophyPosition);
            _player.RequestTrophyHoldRpc(true);
            Check(!_round.CanStealTrophy(_player) && !_player.TryCapture(), "preparation prohibits theft and arrest");
            yield return Hunt();

            _ui.Back();
            yield return Wait(() => _round.SoloPaused, "pause suspends round");
            double paused = _round.ClockNow;
            yield return new WaitForSecondsRealtime(0.42f);
            Check(Math.Abs(_round.ClockNow - paused) < 0.01, "paused host round clock is fixed");
            _ui.Back();
            yield return Wait(() => !_round.SoloPaused, "resume");
            Check(Math.Abs(_round.ClockNow - paused) < 0.24, "resume excludes paused time");

            Place(CompleteGameMap.TrophyPosition);
            yield return null;
            SetKeys(Key.E);
            yield return Wait(() => _round.TrophyHoldProgress > 0.12f, "paired E reaches hold handler");
            SetKeys();
            yield return Wait(() => _round.TrophyHoldProgress == 0, "releasing E cancels");
            Check(!_round.RecoveredTrophy, "short hold is insufficient");
            yield return null;
            SetKeys(Key.E);
            yield return Wait(() => _round.TrophyHoldProgress > 0.12f, "start second hold");
            Place(CompleteGameMap.HomePosition);
            yield return Wait(() => _round.TrophyHoldProgress == 0, "leaving station cancels");
            _player.RequestTrophyHoldRpc(true);
            Check(!_round.CanStealTrophy(_player) && _round.TrophyHoldProgress == 0, "server rejects off-site request");
            SetKeys();
            yield return null;
            yield return Steal();
            var movement = _player.GetComponent<PlayerMovement>();
            Vector3 beforeJump = _player.transform.position;
            SetKeys(Key.Space, Key.W);
            yield return Wait(() => _player.transform.position.y > beforeJump.y + 0.8f, "carrier can jump");
            SetKeys();
            Check(_round.HasTrophy && !movement.InputBlocked, "movement and possession persist in air");

            Place(CompleteGameMap.HomePosition);
            Check(_round.ResolveBoundaryForProbe(_player, _round.ClockNow), "valid capture before same-frame home check");
            yield return Result(SoloOutcome.Captured, 0, 1);
            Check(_player.Detained.Value && _round.Escapes == 0, "capture is not an escape");
            Check(!_round.ResolveBoundaryForProbe(_player, _round.ClockNow + 2), "completed outcome rejects later capture");
            Check(_results == 1 && _round.Outcome == SoloOutcome.Captured, "no duplicate result");

            yield return Restart();
            yield return Steal();
            Place(CompleteGameMap.HomePosition);
            Check(!_round.ResolveBoundaryForProbe(_player, _round.Status.Value.EndsAt), "exact deadline rejects capture");
            yield return Result(SoloOutcome.Survived, 1000, 2);
            Check(_round.RecoveredTrophy && !_round.HasTrophy, "deadline beats return at equality");

            yield return Restart();
            yield return Steal();
            Place(CompleteGameMap.HomePosition);
            yield return Result(SoloOutcome.TrophyReturned, 3000, 3);
            Check(!_player.TryCapture() && _results == 3, "completed mission rejects capture");
            _round.SetHuntDurationForProbe(1);
            yield return Restart();
            yield return Result(SoloOutcome.Survived, 1000, 4);
            Check(!_round.RecoveredTrophy && Math.Abs(_round.PlayedSeconds - (_round.PreparationSeconds + 1)) < 0.01f,
                "natural deadline uses active preparation plus hunt time");

            _round.SetHuntDurationForProbe(18);
            yield return Restart();
            Place(new Vector3(0, 0, -39));
            var agent = _police.GetComponent<NavMeshAgent>();
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Check(NavMesh.SamplePosition(new Vector3(0, 0, -55), out var nearby, 1.5f, filter) &&
                agent.Warp(nearby.position), "open street has police footing");
            _police.transform.forward = Vector3.forward;
            _police.HoldWorldNavigationForProbe(false);
            yield return Wait(() => _police.State.Value == PoliceState.Found, "officer visually detects thief");
            yield return Wait(() => _police.State.Value == PoliceState.Windup, "visible grab warning");
            yield return Result(SoloOutcome.Captured, 0, 5);
            Check(_player.Detained.Value && _round.Escapes == 0 && _player.CaptureCount.Value == 1,
                "actual police arrest yields one capture and no escape");

            _ui.Back();
            yield return Wait(() => _ui.ScreenPage == CompleteGameUI.Page.Main &&
                _round.Status.Value.Phase == RoundPhase.Lobby, "result returns to menu");
            Check(_round.Outcome == SoloOutcome.None && !_player.InRound.Value, "lobby clears abandoned mission state");
            Debug.Log("COMPLETE_RULES PASS five rounds, observed police capture, paired interaction, server arbitration, pause, restarts and menu");
            Application.Quit(0);
        }

        private void CountResult(RoundStatus before, RoundStatus after)
        {
            if (after.Phase == RoundPhase.Result) _results++;
        }

        private IEnumerator Hunt() => Wait(() => _round.Status.Value.Phase == RoundPhase.Hunt, "hunt opens", 24);

        private IEnumerator Restart()
        {
            _ui.Accept();
            yield return Wait(() => _round.Status.Value.Phase == RoundPhase.Preparation, "replay begins");
            Check(!_round.RecoveredTrophy && !_round.HasTrophy && _round.Escapes == 0 && _round.FinalScore == 0 &&
                _round.Outcome == SoloOutcome.None && _round.TrophyHoldProgress == 0 && !_player.Detained.Value &&
                _player.CaptureCount.Value == 0, "replay clears mission, detention, escape and score");
            yield return Hunt();
        }

        private IEnumerator Result(SoloOutcome outcome, int score, int resultCount)
        {
            yield return Wait(() => _ui.ScreenPage == CompleteGameUI.Page.Result, "result screen");
            Check(_round.Outcome == outcome && _round.FinalScore == score && _results == resultCount,
                $"single result {outcome} score={score}");
        }

        private IEnumerator Steal()
        {
            Place(CompleteGameMap.TrophyPosition);
            SetKeys();
            yield return new WaitForSeconds(0.15f);
            Check(_round.CanStealTrophy(_player), "standing at trophy");
            double pressed = _round.ClockNow;
            SetKeys(Key.E);
            yield return Wait(() => _round.HasTrophy, "two-second E secures trophy", 4);
            Check(_round.ClockNow - pressed >= 1.99, "server observes full hold");
            SetKeys();
            yield return null;
        }

        private void Place(Vector3 ground)
        {
            var movement = _player.GetComponent<PlayerMovement>();
            movement.ResetAfterRoundPlacement();
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = ground + Vector3.up * 3.4f;
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        private void SetKeys(params Key[] keys) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));

        private static IEnumerator Wait(Func<bool> condition, string label, float timeout = 5)
        {
            float until = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
            Check(condition(), label);
        }

        private static void Check(bool success, string label)
        {
            if (success) { Debug.Log("SOLO_CASE PASS " + label); return; }
            Debug.LogError("COMPLETE_RULES FAIL " + label);
            Application.Quit(1);
            throw new InvalidOperationException(label);
        }
    }
}
#endif
