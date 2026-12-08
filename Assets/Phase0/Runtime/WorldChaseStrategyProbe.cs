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
                case "straight":
                    // Let the officer see the runner on the public north-south road.
                    // The start and escape direction are fixed independently of the officer.
                    yield return WalkGround(new Vector3(0, 0, 33));
                    yield return WaitUntil(() => police.State.Value is PoliceState.Found or PoliceState.Chase ||
                        _round.Status.Value.Phase == RoundPhase.Result, "road encounter", 145);
                    Mark("straight-start");
                    Look(Vector3.back);
                    Steer(Vector2.up, Sprint);
                    while (_round.Status.Value.Phase != RoundPhase.Result && Position.z > -40) yield return null;
                    Mark("straight-end");
                    break;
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
                        yield return TestWaterTowerRun(false, strategy == "roof");
                        if (strategy == "roof")
                        {
                            var top = GameObject.Find("Water tower building").GetComponent<Collider>();
                            float stable = 0;
                            float until = Time.time + 5;
                            Vector3 centre = top.bounds.center;
                            while (Time.time < until && stable < .6f)
                            {
                                Vector3 delta = Vector3.ProjectOnPlane(centre - Position, Vector3.up);
                                if (delta.sqrMagnitude > .8f) { Look(delta); Steer(Vector2.up); }
                                else Steer(Vector2.zero);
                                stable = OnTower() && _move.PlanarSpeed < .5f ? stable + Time.deltaTime : 0;
                                yield return null;
                            }
                            Check(stable >= .6f, "come to rest on the water tower roof");
                            Mark("stationary-on-roof");
                            Steer(Vector2.zero);
                            float minFeet = _move.PlaygroundFeet, maxFeet = minFeet;
                            while (_round.Status.Value.Phase != RoundPhase.Result)
                            {
                                Check(OnTower(), "remain supported on the tower until the round resolves");
                                minFeet = Mathf.Min(minFeet, _move.PlaygroundFeet);
                                maxFeet = Mathf.Max(maxFeet, _move.PlaygroundFeet);
                                yield return null;
                            }
                            Debug.Log($"WC_ROOF_WAIT minFeet={minFeet:F2} maxFeet={maxFeet:F2} top={top.bounds.max.y:F2}");
                            break;
                            bool OnTower() => Mathf.Abs(_move.PlaygroundFeet - top.bounds.max.y) < .35f &&
                                Physics.Raycast(new Vector3(Position.x, _move.PlaygroundFeet + .35f, Position.z),
                                    Vector3.down, out var floor, .8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.collider == top;
                        }
                        Mark("water-tower");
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
