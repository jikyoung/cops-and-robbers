#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        // Observe the shipped controller and officer. No actor placement, sight injection or clock override.
        private IEnumerator ObserveChaseStrategy(string strategy)
        {
            PoliceNpc police = null;
            yield return WaitUntil(() => (police = FindFirstObjectByType<PoliceNpc>()) != null && police.IsSpawned, "observer sees spawned officer", 15);
            var ui = CompleteGameUI.Current;
            ui.Accept();
            yield return null;
            ui.Accept();
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation, "preparation has started");
            double start = _round.Status.Value.EndsAt - _round.PreparationSeconds;
            float Elapsed() => (float)(_round.ClockNow - start);
            void Mark(string label) => Debug.Log($"WC_MARK t={Elapsed():F2} label={label} pos={Position:F2}");
            var observer = StartCoroutine(SampleOfficer(police, start));
            void Transition(PoliceState previous, PoliceState next) =>
                Debug.Log($"WC_STATE t={Elapsed():F2} from={previous} to={next}");
            police.State.OnValueChanged += Transition;
            var hide = new Vector3(-54, 0, 52);
            Mark("spawn");
            switch (strategy)
            {
                case "hide":
                    yield return WalkGround(new Vector3(-57, 0, -35));
                    yield return WalkGround(hide);
                    Mark("wait-west");
                    break;
                case "loop":
                    var corners = new[] { new Vector3(-50, 0, -35), new Vector3(-51, 0, 44),
                        new Vector3(-12, 0, 43), new Vector3(0, 0, 35), new Vector3(0, 0, -35) };
                    int corner = 0;
                    while (_round.Status.Value.Phase != RoundPhase.Result)
                    {
                        yield return WalkGround(corners[corner % corners.Length]);
                        if (_round.Status.Value.Phase != RoundPhase.Result) Mark("corner-" + ++corner);
                    }
                    break;
                case "roof":
                case "roof-return":
                case "steal-hide":
                case "ground-return":
                    if (strategy is "roof" or "roof-return")
                    {
                        yield return WalkGround(new Vector3(0, 0, -17.8f));
                        yield return TestWaterTowerRun(false);
                        Mark("water-tower");
                        if (strategy == "roof") break;
                        yield return WalkTo(new Vector3(-22.5f, 0, 39.4f), false);
                        yield return WaitUntil(() => _controller.isGrounded && _move.PlaygroundFeet < 1, "descended", 5);
                    }
                    else
                    {
                        yield return WalkGround(new Vector3(-57, 0, -35));
                        Mark("west-road");
                        yield return WalkGround(new Vector3(-52, 0, 44));
                    }
                    yield return WalkGround(CompleteGameMap.TrophyPosition + Vector3.back * 2.9f);
                    Mark("at-post");
                    yield return WaitUntil(() => _round.IsHuntOpen, "hunt begins", 23);
                    Steer(Vector2.zero, CharacterButton.Interact);
                    Press(CharacterButton.Interact);
                    yield return WaitUntil(() => _round.HasTrophy || _round.Status.Value.Phase == RoundPhase.Result, "interaction resolves", 5);
                    Steer(Vector2.zero);
                    if (!_round.HasTrophy) break;
                    Mark("stolen");
                    yield return WalkGround(new Vector3(-52, 0, 44));
                    if (strategy == "steal-hide")
                    {
                        yield return WalkGround(hide);
                        Mark("wait-west");
                    }
                    else
                    {
                        yield return WalkGround(new Vector3(-57, 0, -35));
                        yield return WalkGround(CompleteGameMap.HomePosition);
                    }
                    break;
                default:
                    Check(false, "unknown chase strategy " + strategy);
                    break;
            }
            Steer(Vector2.zero);
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Result, "strategy resolved", 155);
            StopCoroutine(observer);
            police.State.OnValueChanged -= Transition;
            Debug.Log($"WC_RESULT strategy={strategy} elapsed={_round.PlayedSeconds:F2} outcome={_round.Outcome} escapes={_round.Escapes} stolen={_round.RecoveredTrophy}");
        }

        private IEnumerator SampleOfficer(PoliceNpc police, double start)
        {
            while (_round.Status.Value.Phase != RoundPhase.Result)
            {
                Vector3 at = police.transform.position;
                string zone = "-";
                foreach (var point in MovementWorldFoundation.Current.Zones)
                    if ((at - point.position).sqrMagnitude <= 16) { zone = point.name; break; }
                Debug.Log($"WC_SAMPLE t={_round.ClockNow-start:F2} phase={_round.Status.Value.Phase} officer={at:F2} " +
                    $"zone={zone} roof={police.SurveyStepForProbe} alarm={police.AlarmSourceForProbe.HasValue} player={Position:F2}");
                yield return new WaitForSeconds(.5f);
            }
        }
    }
}
#endif
