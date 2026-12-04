#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        private static readonly Vector3 WallStart = new Vector3(-2.46f, 3.4f, -27);
        private static readonly Vector3 TerraceGoal = new Vector3(0, 4.4f, 28);
        private const float StraightEnd = 47f;

        [Serializable]
        private sealed class BalanceSetup
        {
            public string scene, mode, buildGuid, unity, camera, input;
            public bool headless, parkourDepth;
            public int players, frameCap, width, height;
            public float walk, sprint, top, groundAcceleration, groundBrake, airAcceleration, jumpSteering, jumpSpeed;
            public float gravity, gravityScale, fallMultiplier, wallEntrySpeed, wallAcceleration, wallSeconds, wallJumpOut, wallJumpUp;
            public float fixedDeltaSeconds, preparationSeconds, huntSeconds, initialGap, routeLimitSeconds;
            public Vector3 thiefStart, policeStart, thiefHeading, policeHeading;
            public PoliceNpc.BalanceSettings police;
        }

        [Serializable]
        private sealed class BalanceOutcome
        {
            public string outcome;
            public float seconds, firstSightSeconds = -1, firstWarningSeconds = -1, captureSeconds = -1, escapeSeconds = -1;
            public float thiefDistance, thiefMeanSpeed, thiefPeakSpeed, policeChaseMeanSpeed = -1, policeChasePeakSpeed = -1;
            public float minGap = -1, finalGap = -1, timeSampled, policeChaseTimeSampled, peakRise, peakAirGain;
            public int misses, wallVisits, reacquisitions, completedLoops;
            public bool caught, escaped, reachedGoal;
        }

        [Serializable]
        private struct BalanceSample
        {
            public float seconds, gap, thiefSpeed, policeSpeed;
            public string policeState;
            public Vector3 thief, police;
        }

        private IEnumerator RunCoreBalanceTrial()
        {
            var course = CoreExperienceCourse.Current;
            var movementSettings = MovementPlayground.Instance;
            Check(course != null && course.SituationalPolice && _round.IsServer && _round.PlaygroundMovement.Value,
                "balance trial uses the host Core v2 profile");
            var capture = _player.GetComponent<PlayerCaptureState>();
            PoliceNpc police = null;
            NavMeshAgent agent = null;
            bool normalRoute = MovementPlayground.HasArgument("-core-e01-ground-route");
            string mode = course.Practice ? (normalRoute ? "ground_route" : "wall_route") : course.Straight ? "straight" : "wall_escape";
            bool repeatLoop = MovementPlayground.HasArgument("-core-e02-repeat");
            float limit = course.Practice ? 14f : course.Straight ? 5f : repeatLoop ? 19f : 9f;
            float prep = 0, hunt = 0;
            if (!course.Practice)
            {
                Check(course.Straight || course.Loop, "balance pursuit requires fixed trial posts");
                yield return WaitUntil(() => (police = FindFirstObjectByType<PoliceNpc>()) != null && police.IsSpawned,
                    "balance police is spawned");
                agent = police.GetComponent<NavMeshAgent>();
                double prepBegin = _round.NetworkManager.ServerTime.Time;
                Check(_round.Begin(), "balance round starts");
                prep = (float)(_round.Status.Value.EndsAt - prepBegin);
            }
            else
            {
                yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation, "balance practice starts");
                Check(FindFirstObjectByType<PoliceNpc>() == null, "route timing runs without pursuit");
            }

            yield return new WaitForSeconds(0.80f);
            Place(course.Straight ? new Vector3(-18, 3.4f, -14) : WallStart, Vector3.forward);
            if (agent != null)
            {
                Vector3 post = course.Straight ? new Vector3(-18, 0, -25) : new Vector3(0, 0, -44);
                PositionPolice(police, agent, post, Vector3.forward);
            }
            yield return WaitUntil(() => _controller.isGrounded, "balance runner settles at the start");
            Vector3 thiefStart = Position;
            Vector3 policeStart = police != null ? police.transform.position : Vector3.zero;
            Vector3 policeHeading = police != null ? police.transform.forward : Vector3.zero;
            Vector3 thiefHeading = _player.transform.forward;
            var run = new BalanceOutcome();
            double started = -1;
            double seen = -1, warning = -1, caught = -1, escaped = -1;
            void NoteState(PoliceState from, PoliceState to)
            {
                if (to == PoliceState.Found && seen < 0) seen = Time.timeAsDouble;
                if (to == PoliceState.Windup && warning < 0) warning = Time.timeAsDouble;
                if (to == PoliceState.Miss) run.misses++;
                if (from is (PoliceState.Search or PoliceState.CutOff) && to == PoliceState.Chase)
                    run.reacquisitions++;
                if (to == PoliceState.Released && from is (PoliceState.Search or PoliceState.CutOff)
                    && seen >= 0 && !capture.Detained.Value && escaped < 0)
                    escaped = Time.timeAsDouble;
            }
            void NoteDetention(bool previous, bool next)
            {
                if (next && caught < 0) caught = Time.timeAsDouble;
            }
            if (police != null)
            {
                police.State.OnValueChanged += NoteState;
                capture.Detained.OnValueChanged += NoteDetention;
                double prepEnd = _round.Status.Value.EndsAt;
                yield return WaitUntil(() => _round.IsHuntOpen, "balance hunt begins", 13);
                hunt = (float)(_round.Status.Value.EndsAt - prepEnd);
            }

            started = Time.timeAsDouble;
            var baseMovement = _move.SettingsForProbe;
            run.minGap = police != null ? FlatDistance(thiefStart, policeStart) : -1;
            run.finalGap = run.minGap;
            Debug.Log("CORE_E01_SETTINGS " + JsonUtility.ToJson(new BalanceSetup
            {
                scene = SceneManager.GetActiveScene().name, mode = mode, buildGuid = Application.buildGUID,
                unity = Application.unityVersion, camera = _move.PlaygroundThirdPerson ? "third_person" : "first_person",
                input = mode == "straight" ? "forward_sprint" : normalRoute ? "ground_waypoints_sprint" : "sprint_wall_jumps",
                players = _round.NetworkManager.ConnectedClientsList.Count, headless = Application.isBatchMode,
                parkourDepth = _move.UsesParkourDepth,
                frameCap = Application.targetFrameRate, width = Screen.width, height = Screen.height,
                fixedDeltaSeconds = Time.fixedDeltaTime, preparationSeconds = prep, huntSeconds = hunt, routeLimitSeconds = limit,
                walk = movementSettings.WalkSpeed, sprint = movementSettings.SprintSpeed, top = movementSettings.TopSpeed,
                groundAcceleration = movementSettings.GroundAcceleration, groundBrake = movementSettings.GroundBrake,
                airAcceleration = movementSettings.AirAcceleration, jumpSteering = movementSettings.JumpSteering, jumpSpeed = baseMovement.jumpForce,
                gravity = Physics.gravity.y, gravityScale = baseMovement.gravityScale, fallMultiplier = movementSettings.JumpFallGravityMultiplier,
                wallEntrySpeed = movementSettings.WallEntrySpeed, wallAcceleration = movementSettings.WallAcceleration,
                wallSeconds = movementSettings.WallDuration, wallJumpOut = movementSettings.WallJumpOut, wallJumpUp = movementSettings.WallJumpUp,
                thiefStart = thiefStart, policeStart = policeStart, initialGap = run.minGap, thiefHeading = thiefHeading,
                policeHeading = policeHeading, police = police != null ? police.ReadBalanceSettings() : default
            }));
            bool stopped() => capture.Detained.Value || Time.timeAsDouble - started >= limit;
            var sampler = StartCoroutine(MeasureBalanceMotion(run, police, capture, started));
            if (_captureDirectory != null && course.Loop) _recorder = StartCoroutine(Record());
            if (course.Straight)
            {
                Steer(Vector2.up, Sprint);
                while (!stopped() && Position.z < StraightEnd) yield return null;
                run.reachedGoal = !capture.Detained.Value && Position.z >= StraightEnd;
            }
            else if (normalRoute)
            {
                foreach (Vector3 point in new[]
                {
                    new Vector3(-2.46f, 0, -19.5f), new Vector3(31.5f, 0, -19.5f),
                    new Vector3(31.5f, 0, 28), TerraceGoal
                })
                    yield return SprintToBalancePoint(point, stopped);
                run.reachedGoal = FlatDistance(Position, TerraceGoal) <= 1.2f && Position.y > Deck + 2.8f && _controller.isGrounded;
            }
            else
            {
                yield return RunWallLine(0, _captureDirectory != null && course.Loop, stopped);
                run.wallVisits = _runVisits;
                if (_deckLanding && !stopped())
                {
                    if (course.Practice)
                    {
                        yield return SprintToBalancePoint(TerraceGoal, stopped);
                        run.reachedGoal = FlatDistance(Position, TerraceGoal) <= 1.2f && Position.y > Deck + 2.8f && _controller.isGrounded;
                    }
                    else
                    {
                        Look(Vector3.forward);
                        Steer(Vector2.up, Sprint);
                        while (!stopped() && (Position.z < 32 || !_controller.isGrounded)) yield return null;
                        if (!stopped()) Press(Slide);
                        while (!stopped() && Position.z < 43) yield return null;
                        run.reachedGoal = !capture.Detained.Value && Position.z >= 43;
                        Capture("descent.png");
                        Steer(Vector2.zero);
                        if (repeatLoop && run.reachedGoal && !stopped())
                        {
                            foreach (Vector3 point in new[]
                            {
                                new Vector3(-2.6f, 0, 47), new Vector3(31.8f, 0, 47),
                                new Vector3(31.8f, 0, -20), new Vector3(-2.45f, 0, -20)
                            })
                                yield return SprintToBalancePoint(point, stopped);
                            if (!stopped()) yield return RunWallLine(0, false, stopped);
                            if (_deckLanding && !stopped()) run.completedLoops++;
                        }
                        while (run.reachedGoal && !stopped() && (!repeatLoop && escaped < 0)) yield return null;
                    }
                }
            }

            Steer(Vector2.zero);
            _recording = false;
            StopCoroutine(sampler);
            if (police != null)
            {
                police.State.OnValueChanged -= NoteState;
                capture.Detained.OnValueChanged -= NoteDetention;
            }
            run.seconds = (float)(Time.timeAsDouble - started);
            run.firstSightSeconds = TimeFromStart(seen, started);
            run.firstWarningSeconds = TimeFromStart(warning, started);
            run.captureSeconds = TimeFromStart(caught, started);
            run.escapeSeconds = TimeFromStart(escaped, started);
            run.caught = caught >= 0;
            run.escaped = escaped >= 0 && !run.caught;
            run.outcome = run.caught ? "captured" : run.escaped ? "escaped"
                : course.Practice && run.reachedGoal ? "route_complete"
                : course.Straight && run.reachedGoal ? "not_captured"
                : repeatLoop && run.completedLoops > 0 ? "repeat_complete"
                : run.seconds >= limit ? "scenario_timeout" : "route_incomplete";
            Check(run.timeSampled > 0.2f && (!run.caught || capture.CaptureCount.Value == 1),
                "balance result contains sampled movement and a consistent capture count");
            if (_move.UsesParkourDepth)
                Check(run.peakAirGain <= PlayerMovement.DepthMaxAirGain + 0.12f
                    && run.thiefPeakSpeed <= movementSettings.TopSpeed + 0.35f,
                    $"parkour remains bounded rise={run.peakAirGain:F2} speed={run.thiefPeakSpeed:F2}");
            Debug.Log("CORE_E01_OUTCOME " + JsonUtility.ToJson(run));
        }

        private IEnumerator SprintToBalancePoint(Vector3 point, Func<bool> stopped)
        {
            Steer(Vector2.up, Sprint);
            while (!stopped())
            {
                Vector3 direction = Vector3.ProjectOnPlane(point - Position, Vector3.up);
                if (direction.sqrMagnitude <= 1.2f * 1.2f) yield break;
                Look(direction.normalized);
                yield return null;
            }
        }

        private IEnumerator MeasureBalanceMotion(BalanceOutcome outcome, PoliceNpc police, PlayerCaptureState capture, double started)
        {
            Vector3 thiefPrevious = Position;
            float startY = thiefPrevious.y;
            Vector3 policePrevious = police != null ? police.transform.position : Vector3.zero;
            PoliceState priorState = police != null ? police.State.Value : PoliceState.Waiting;
            float policeChaseDistance = 0;
            float nextSample = 0;
            while (true)
            {
                Vector3 thiefPosition = Position;
                Vector3 policePosition = police != null ? police.transform.position : Vector3.zero;
                PoliceState state = police != null ? police.State.Value : PoliceState.Waiting;
                float time = (float)(Time.timeAsDouble - started);
                float step = Time.deltaTime;
                float thiefTravel = FlatDistance(thiefPosition, thiefPrevious);
                float policeTravel = FlatDistance(policePosition, policePrevious);
                // A completed capture teleports the runner to jail. Only pre-teleport samples describe pursuit.
                if (time > 0 && step > 0 && !capture.Detained.Value)
                {
                    float thiefSpeed = thiefTravel / step;
                    outcome.peakRise = Mathf.Max(outcome.peakRise, thiefPosition.y - startY);
                    if (_move.UsesParkourDepth && !float.IsNaN(_move.DepthGroundFeet))
                        outcome.peakAirGain = Mathf.Max(outcome.peakAirGain, _move.PlaygroundFeet - _move.DepthGroundFeet);
                    float policeSpeed = police != null ? policeTravel / step : -1;
                    outcome.thiefDistance += thiefTravel;
                    outcome.timeSampled += step;
                    outcome.thiefMeanSpeed = outcome.thiefDistance / outcome.timeSampled;
                    outcome.thiefPeakSpeed = Mathf.Max(outcome.thiefPeakSpeed, thiefSpeed);
                    if (police != null)
                    {
                        outcome.finalGap = FlatDistance(thiefPosition, policePosition);
                        outcome.minGap = Mathf.Min(outcome.minGap, outcome.finalGap);
                        if (state == PoliceState.Chase && priorState == PoliceState.Chase)
                        {
                            policeChaseDistance += policeTravel;
                            outcome.policeChaseTimeSampled += step;
                            outcome.policeChaseMeanSpeed = policeChaseDistance / outcome.policeChaseTimeSampled;
                            outcome.policeChasePeakSpeed = Mathf.Max(outcome.policeChasePeakSpeed, policeSpeed);
                        }
                    }
                    if (time >= nextSample)
                    {
                        nextSample += 0.20f;
                        Debug.Log("CORE_E01_SAMPLE " + JsonUtility.ToJson(new BalanceSample
                        {
                            seconds = time, gap = outcome.finalGap, thiefSpeed = thiefSpeed, policeSpeed = policeSpeed,
                            thief = thiefPosition, police = policePosition, policeState = police != null ? state.ToString() : ""
                        }));
                    }
                }
                thiefPrevious = thiefPosition;
                policePrevious = policePosition;
                priorState = state;
                yield return null;
            }
        }

        private static float FlatDistance(Vector3 first, Vector3 second) =>
            Vector3.ProjectOnPlane(first - second, Vector3.up).magnitude;

        private static float TimeFromStart(double instant, double start) =>
            instant < 0 ? -1 : Mathf.Max(0, (float)(instant - start));
    }
}
#endif
