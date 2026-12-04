#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        [Serializable]
        private sealed class NeighborhoodMetrics
        {
            public float reaction, toSprint, reversal, brakingDistance, sprintSpeed, reverseMomentum;
            public float slideEntry, slidePeak, slideDistance, kickSpeed, kickReach, warningActual, suspicionActual, roofTime;
            public float fps, p95Ms;
            public int waypoints;
            public bool evaded, covered, reacquired, roofCaught, repeatCaught;
        }

        [Serializable]
        private sealed class NeighborhoodSettings
        {
            public string scene, buildGuid, test, camera;
            public float acceleration, brake, cap, sprint, warning, police;
            public bool basic, headless;
            public int width, height;
            public Vector3 start;
        }

        private readonly NeighborhoodMetrics _neighborhoodMetrics = new();

        private IEnumerator RunNeighborhoodExperience()
        {
            var args = Environment.GetCommandLineArgs();
            int testArgument = Array.IndexOf(args, "-neighborhood-trial");
            string test = args[testArgument + 1];
            var profile = NeighborhoodExperience.Current;
            var geometry = ChaseArena.Instance.transform.Find("Floor").GetComponent<BoxCollider>().bounds.size;
            var settings = new NeighborhoodSettings
            {
                scene = gameObject.scene.name, buildGuid = Application.buildGUID, test = test,
                camera = _move.PlaygroundThirdPerson ? "third" : "first", start = Position,
                acceleration = profile.Acceleration, brake = profile.Brake, cap = profile.SpecialCap,
                sprint = MovementPlayground.Instance.SprintSpeed, warning = profile.Warning, police = CoreExperienceCourse.Current.PoliceSprint,
                basic = profile.BasicParkour, headless = Application.isBatchMode, width = Screen.width, height = Screen.height
            };
            Check(geometry.x == 160 && geometry.z == 140, "neighborhood playable envelope is 160 by 140");
            Debug.Log("NEIGHBORHOOD_SETTINGS " + JsonUtility.ToJson(settings));
            if (test is "pursuit" or "repeat") yield return TestNeighborhoodPolice(test == "repeat");
            else
            {
                yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation, "neighborhood practice starts");
                if (test == "inertia") yield return MeasureNeighborhoodInertia();
                else if (test == "slide") yield return MeasureNeighborhoodSlide();
                else if (test == "parkour") yield return TestNeighborhoodParkour();
                else if (test == "performance") yield return MeasureNeighborhoodPerformance();
                else throw new InvalidOperationException("Unknown neighborhood trial " + test);
            }
            Debug.Log("NEIGHBORHOOD_OUTCOME " + JsonUtility.ToJson(_neighborhoodMetrics));
        }

        private IEnumerator MeasureNeighborhoodInertia()
        {
            Place(new Vector3(-14, 3.4f, -57), Vector3.right);
            yield return new WaitForSeconds(0.24f);
            float started = Time.time;
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => _move.PlanarSpeed >= 0.5f, "forward input accelerates");
            _neighborhoodMetrics.reaction = Time.time - started;
            yield return WaitUntil(() => _move.PlanarSpeed >= 21.9f, "actual speed approaches 22", 1.5f);
            _neighborhoodMetrics.toSprint = Time.time - started;
            _neighborhoodMetrics.sprintSpeed = _move.PlanarSpeed;

            Vector3 previous = Position;
            started = Time.time;
            Steer(Vector2.down, Sprint);
            yield return null;
            _neighborhoodMetrics.reverseMomentum = (Position.x - previous.x) / Time.deltaTime;
            do
            {
                previous = Position;
                yield return null;
                Check(Time.time - started < 1.3f, "sprint reverses within 1.3 seconds");
            }
            while (Position.x > previous.x - 0.015f);
            _neighborhoodMetrics.reversal = Time.time - started;
            yield return WaitUntil(() => _move.PlanarSpeed >= 21.9f, "backward sprint reaches speed");
            float releasedAt = Position.x;
            Steer(Vector2.zero);
            yield return WaitUntil(() => _move.PlanarSpeed < 0.05f, "brake reaches rest");
            _neighborhoodMetrics.brakingDistance = Mathf.Abs(Position.x - releasedAt);
            Check(_neighborhoodMetrics.brakingDistance > 0.3f, "measurable braking distance");
        }

        private IEnumerator MeasureNeighborhoodSlide()
        {
            Place(new Vector3(29, 12.8f, 13f), Vector3.forward);
            yield return new WaitForSeconds(0.22f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z >= 22.8f, "reaches terrace stair lip");
            _neighborhoodMetrics.slideEntry = _move.PlanarSpeed;
            float z = Position.z;
            Press(Slide);
            yield return WaitUntil(() => _move.IsSliding, "downhill slide engages");
            while (_move.IsSliding)
            {
                _neighborhoodMetrics.slidePeak = Mathf.Max(_neighborhoodMetrics.slidePeak, _move.PlanarSpeed);
                yield return null;
            }
            _neighborhoodMetrics.slideDistance = Position.z - z;
            Steer(Vector2.zero);
            Check(_neighborhoodMetrics.slidePeak <= NeighborhoodExperience.Current.SpecialCap + 0.15f && _neighborhoodMetrics.slideDistance > 10f,
                $"downhill slide stays bounded peak={_neighborhoodMetrics.slidePeak:F2} distance={_neighborhoodMetrics.slideDistance:F2}");
        }

        private IEnumerator TestNeighborhoodParkour()
        {
            Place(new Vector3(29, 3.4f, -33), Vector3.forward);
            yield return new WaitForSeconds(0.22f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z >= -30.2f, "reaches low curb approach");
            Press(Jump);
            yield return WaitUntil(() => Position.z > -24, "ordinary jump clears low wall");
            Steer(Vector2.zero);
            yield return WaitUntil(() => _controller.isGrounded, "lands after low wall");
            Capture("neighborhood-low-wall.png");

            Place(new Vector3(29, 3.4f, -17.4f), Vector3.forward);
            yield return new WaitForSeconds(0.25f);
            Steer(Vector2.up);
            yield return WaitUntil(() => Position.z >= -15.4f, "reaches high ledge approach");
            Steer(Vector2.up, Jump);
            Press(Jump);
            yield return WaitUntil(() => _move.IsVaulting, "high ledge uses the existing grip");
            Capture("neighborhood-grip.png");
            yield return WaitUntil(() => !_move.IsVaulting && _controller.isGrounded, "ledge reaches standing surface");
            Steer(Vector2.zero);
            Check(Position.y > 7f, $"high ledge elevates the runner, at {Position:F2}");
            Capture("neighborhood-terrace.png");
            yield return null;

            Place(new Vector3(-29.18f, 3.4f, -22.2f), Vector3.forward);
            yield return new WaitForSeconds(0.22f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => _move.PlanarSpeed > 19, "villa alley kick approach");
            Press(Jump);
            yield return WaitUntil(() => !_controller.isGrounded, "becomes airborne beside villa");
            float x = Position.x;
            Press(Jump);
            yield return WaitUntil(() => _move.AirPose == PlaygroundAirPose.WallJump, "second Space gives one wall kick");
            _neighborhoodMetrics.kickSpeed = _move.PlanarSpeed;
            Capture("neighborhood-wall-kick.png");
            yield return new WaitForSeconds(0.20f);
            _neighborhoodMetrics.kickReach = Mathf.Abs(Position.x - x);
            Press(Jump);
            yield return new WaitForSeconds(0.14f);
            Check(_move.PlaygroundAirborneRuns <= 1 && !_move.PlaygroundWallRunning && _neighborhoodMetrics.kickReach > 0.45f,
                $"wall kick separates without chaining, offset={_neighborhoodMetrics.kickReach:F2}");
            Steer(Vector2.zero);

            if (!Application.isBatchMode)
            {
                Place(new Vector3(-29.65f, 3.4f, -13), Vector3.left);
                yield return new WaitForSeconds(0.44f);
                var camera = Array.Find(_player.GetComponentsInChildren<Camera>(), candidate => candidate.enabled);
                Check(camera != null && camera.transform.position.x < -28.1f && _move.PlaygroundCameraCompressed,
                    "third person closes in on the near side of the villa wall");
                Capture("neighborhood-camera-corner.png");
                var keyboard = Keyboard.current;
                bool original = _move.PlaygroundThirdPerson;
                Vector3 aim = _move.InteractRay.direction;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F2));
                yield return WaitUntil(() => _move.PlaygroundThirdPerson != original, "F2 reaches the player's input path");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.V));
                yield return WaitUntil(() => _move.PlaygroundThirdPerson == original, "V restores third person");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Check(Vector3.Dot(aim, _move.InteractRay.direction) > 0.99f, "camera toggle preserves aim");
                Place(new Vector3(0, 3.4f, -53), Vector3.forward);
                yield return new WaitForSeconds(0.65f);
                Check(!_move.PlaygroundCameraCompressed, "arm recovers in the open street");
                Capture("neighborhood-street.png");
                CaptureOverview("neighborhood-overview.png", new Vector3(-84, 152, -94), 83f);
                yield return null;
            }
        }

        private IEnumerator TestNeighborhoodPolice(bool repeat)
        {
            PoliceNpc police = null;
            yield return WaitUntil(() => (police = FindFirstObjectByType<PoliceNpc>()) != null && police.IsSpawned,
                "host spawns officer");
            var agent = police.GetComponent<NavMeshAgent>();
            var capture = _player.GetComponent<PlayerCaptureState>();
            Check(_round.Begin(), "host starts neighborhood round");
            yield return WaitUntil(() => _round.IsHuntOpen, "hunt begins", 25);
            Vector3[] patrol = ChaseArena.Instance.GetRoundPatrol();
            var path = new NavMeshPath();
            for (int i = 0; i < patrol.Length; i++)
            {
                PositionPolice(police, agent, patrol[i], Vector3.forward);
                Check(agent.CalculatePath(patrol[(i + 1) % patrol.Length], path) && path.status == NavMeshPathStatus.PathComplete,
                    $"patrol link {i + 1} has a complete path");
            }

            if (repeat)
            {
                yield return TestNeighborhoodRepeat(police, agent, capture);
                yield break;
            }

            Place(new Vector3(-30, 3.4f, -13), Vector3.forward);
            PositionPolice(police, agent, new Vector3(-16.3f, 0, -13), Vector3.left, stop: true);
            yield return new WaitForSeconds(0.32f);
            _neighborhoodMetrics.covered = police.TargetClientId.Value == ulong.MaxValue && police.State.Value != PoliceState.Suspect;
            Check(_neighborhoodMetrics.covered, "solid villa cover blocks suspicion and detection");
            Place(new Vector3(0, 3.4f, -40), Vector3.forward);
            PositionPolice(police, agent, new Vector3(0, 0, -55), Vector3.forward);
            yield return WaitUntil(() => police.State.Value == PoliceState.Suspect, "open sight enters suspicion");
            Place(new Vector3(-30, 3.4f, -13), Vector3.forward);
            yield return WaitUntil(() => police.State.Value != PoliceState.Suspect, "concealment cancels suspicion");
            Check(police.TargetClientId.Value == ulong.MaxValue, "cancelled sight has no confirmed suspect");

            Place(new Vector3(0, 3.4f, -40), Vector3.forward);
            PositionPolice(police, agent, new Vector3(0, 0, -55), Vector3.forward);
            yield return WaitUntil(() => police.State.Value == PoliceState.Suspect, "second exposure starts suspicion");
            double started = police.StateStart.Value;
            yield return WaitUntil(() => police.State.Value == PoliceState.Found, "continued exposure confirms sight");
            _neighborhoodMetrics.suspicionActual = (float)(police.StateStart.Value - started);
            Vector3 last = police.LastObservedPosition;
            Place(new Vector3(-30, 3.4f, -13), Vector3.forward);
            yield return WaitUntil(() => police.State.Value is PoliceState.CutOff or PoliceState.Search, "break sight during chase");
            Check(Vector3.Distance(last, police.LastObservedPosition) < 0.3f, "hidden movement leaves last sight unchanged");

            Place(new Vector3(0, 3.4f, -40), Vector3.forward);
            PositionPolice(police, agent, new Vector3(0, 0, -53), Vector3.forward);
            yield return WaitUntil(() => police.State.Value == PoliceState.Chase, "police actually sees runner again");
            _neighborhoodMetrics.reacquired = true;
            yield return WaitUntil(() => police.State.Value == PoliceState.Windup, "grab warning is visible");
            started = police.StateStart.Value;
            Steer(Vector2.right, Sprint);
            yield return WaitUntil(() => police.State.Value == PoliceState.Grab, "warning transitions to attempt");
            _neighborhoodMetrics.warningActual = (float)(police.StateStart.Value - started);
            yield return WaitUntil(() => police.State.Value is PoliceState.Miss or PoliceState.Caught, "grab attempt resolves");
            _neighborhoodMetrics.evaded = police.State.Value == PoliceState.Miss && !capture.Detained.Value;
            Check(_neighborhoodMetrics.evaded, "lateral sprint after the warning evades");
            Steer(Vector2.zero);
            yield return WaitUntil(() => police.State.Value != PoliceState.Miss, "miss recovery ends");
            Place(new Vector3(29, 12.8f, 18.3f), Vector3.forward);
            PositionPolice(police, agent, new Vector3(29, 0, 38.6f), Vector3.back);
            float roofStarted = Time.time, top = police.transform.position.y;
            do
            {
                yield return null;
                top = Mathf.Max(top, police.transform.position.y);
            }
            while (!capture.Detained.Value && Time.time - roofStarted < 12);
            _neighborhoodMetrics.roofCaught = capture.Detained.Value;
            _neighborhoodMetrics.roofTime = Time.time - roofStarted;
            Check(_neighborhoodMetrics.roofCaught && top > 7f, $"officer reaches stationary rooftop runner, police y={top:F2}");
        }

        private IEnumerator TestNeighborhoodRepeat(PoliceNpc police, NavMeshAgent agent, PlayerCaptureState capture)
        {
            var route = new[] { new Vector3(-33, 0, -29), new Vector3(-34, 0, -9), new Vector3(-38, 0, -6),
                new Vector3(-37.7f, 0, 21), new Vector3(-36.1f, 0, 36), new Vector3(-13, 0, 42),
                new Vector3(0, 0, 42), new Vector3(0, 0, -40), new Vector3(-27, 0, -37) };
            Place(new Vector3(-27, 3.4f, -37), Vector3.left);
            PositionPolice(police, agent, new Vector3(-18, 0, -42), Vector3.left);
            float ends = Time.time + 30;
            int visited = 0;
            while (!capture.Detained.Value && visited < route.Length * 2 && Time.time < ends)
            {
                Vector3 direction = Vector3.ProjectOnPlane(route[visited % route.Length] - Position, Vector3.up);
                if (direction.sqrMagnitude < 3.9f) visited++;
                else Look(direction.normalized);
                Steer(Vector2.up, Sprint);
                yield return null;
            }
            _neighborhoodMetrics.waypoints = visited;
            _neighborhoodMetrics.repeatCaught = capture.Detained.Value;
            Check(visited >= 2 || capture.Detained.Value, $"alley loop did not stall without police pressure ({visited} points)");
            Steer(Vector2.zero);
        }

        private IEnumerator MeasureNeighborhoodPerformance()
        {
            var route = new[] { new Vector3(0, 0, -33), new Vector3(-34, 0, -34), new Vector3(-34, 0, -10),
                new Vector3(-38, 0, -7), new Vector3(-37.7f, 0, 30), new Vector3(-35, 0, 42),
                new Vector3(0, 0, 42), new Vector3(0, 0, -48) };
            Place(new Vector3(0, 3.4f, -48), Vector3.forward);
            yield return new WaitForSeconds(0.75f);
            Steer(Vector2.up, Sprint);
            var samples = new List<float>();
            int visited = 0, focused = 0;
            float started = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - started < 30)
            {
                Vector3 direction = Vector3.ProjectOnPlane(route[visited % route.Length] - Position, Vector3.up);
                if (direction.sqrMagnitude < 4.4f) visited++;
                else Look(direction.normalized);
                yield return null;
                samples.Add(Time.unscaledDeltaTime * 1000);
                if (Application.isFocused) focused++;
            }
            _neighborhoodMetrics.fps = samples.Count / (Time.realtimeSinceStartup - started);
            samples.Sort();
            _neighborhoodMetrics.p95Ms = samples[(int)(samples.Count * 0.95)];
            _neighborhoodMetrics.waypoints = visited;
            Check(visited >= 7 && focused == samples.Count, $"performance route remained focused and moving ({visited} points, {focused}/{samples.Count})");
            Steer(Vector2.zero);
        }
    }
}
#endif
