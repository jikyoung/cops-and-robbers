#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe : MonoBehaviour, ICharacterInputSource
    {
        private const CharacterButton Sprint = CharacterButton.Sprint;
        private const CharacterButton Jump = CharacterButton.Jump;
        private const CharacterButton Slide = CharacterButton.Slide;
        private CoreRound _round;
        private PlayerMovement _move;
        private CharacterController _controller;
        private NetworkObject _player;
        private Vector2 _direction;
        private CharacterButton _held, _pressed;
        private string _captureDirectory;
        private int _videoFrame;
        private bool _recording;
        private Coroutine _recorder;
        private string Profile => !_round.PlaygroundMovement.Value ? "a" : MovementPlayground.ThirdPerson ? "c" : "b";
        private Vector3 Position => _player.transform.position;
        private const float Deck = 4.4f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (MovementPlayground.Instance != null && MovementPlayground.HasArgument("-playground-test"))
                new GameObject("Movement Playground checks").AddComponent<MovementPlaygroundProbe>();
        }

        private IEnumerator Start()
        {
            var network = NetworkManager.Singleton;
            yield return WaitUntil(() => CoreRound.Current != null && network.LocalClient?.PlayerObject != null, "scenario boot", 25);
            _round = CoreRound.Current;
            _player = network.LocalClient.PlayerObject;
            _move = _player.GetComponent<PlayerMovement>();
            _controller = _player.GetComponent<CharacterController>();
            Check(_move.TrySetInputSource(this), "owner accepts the shared character input source");
            var args = Environment.GetCommandLineArgs();
            int captureArg = Array.IndexOf(args, "-playground-captures");
            if (captureArg >= 0 && captureArg + 1 < args.Length && !Application.isBatchMode)
            {
                _captureDirectory = args[captureArg + 1];
                Directory.CreateDirectory(_captureDirectory);
            }
            if (CompleteGameMode.Active && MovementPlayground.HasArgument("-jump-intent-test"))
            {
                yield return TestJumpIntent();
            }
            else if (CompleteGameMode.Active && MovementPlayground.HasArgument("-complete-tour"))
            {
                yield return RunCompleteTour();
            }
            else if (MovementWorldFoundation.Current != null && MovementPlayground.HasArgument("-foundation-trial"))
            {
                if (CompleteGameMode.Active && MovementPlayground.HasArgument("-complete-movement-check"))
                {
                    CompleteGameUI.Current.Accept();
                    CompleteGameUI.Current.Accept();
                }
                yield return RunWorldFoundation();
            }
            else if (NeighborhoodExperience.Current != null && MovementPlayground.HasArgument("-neighborhood-trial"))
            {
                yield return RunNeighborhoodExperience();
            }
            else if (MovementPlayground.HasArgument("-playground-network"))
            {
                yield return RunNetwork(network);
            }
            else if (MovementPlayground.HasArgument("-core-e01-trial"))
            {
                yield return RunCoreBalanceTrial();
            }
            else if (MovementPlayground.HasArgument("-core-test"))
            {
                yield return RunCoreExperience();
            }
            else if (MovementPlayground.HasArgument("-playground-pursuit"))
            {
                yield return RunPursuit();
            }
            else
            {
                yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation, "practice begins");
                yield return new WaitForSeconds(0.65f);
                if (MovementPlayground.HasArgument("-playground-performance")) yield return RunPerformance();
                else yield return RunCourse();
            }
            Debug.Log($"PLAYGROUND_SUITE PASS profile={Profile}");
            if (_captureDirectory != null) yield return new WaitForSeconds(0.65f);
            Application.Quit();
        }

        public CharacterInputFrame ReadFrame()
        {
            var frame = new CharacterInputFrame(_direction, Vector2.zero, _held | _pressed, _pressed);
            _pressed = 0;
            return frame;
        }

        private IEnumerator RunCourse()
        {
            Place(new Vector3(-2.45f, 3.4f, -24), Vector3.forward);
            yield return new WaitForSeconds(0.22f);
            Capture($"{Profile}-alley.png");
            if (Profile == "c") CaptureOverview();
            yield return null;

            Place(new Vector3(26, 3.4f, -8), Vector3.forward);
            yield return new WaitForSeconds(0.2f);
            float start = Time.time;
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z >= 22, "30-unit flat sprint");
            float sprintSpeed = _move.PlanarSpeed;
            Log($"sprint distance=30 time={Time.time - start:F3}s speed={sprintSpeed:F2}");
            Check(Mathf.Abs(sprintSpeed - (_round.PlaygroundMovement.Value ? 22 : 20)) < 0.35f, "expected sprint cap");
            Steer(Vector2.zero);

            if (_round.PlaygroundMovement.Value)
            {
                yield return TestAirSprint();
                yield return TestJumpAndGrip();
            }
            else
            {
                Place(new Vector3(-24, 3.4f, -20), Vector3.forward);
                yield return new WaitForSeconds(0.2f);
                start = Time.time;
                Steer(Vector2.up, Sprint);
                float carry = 0;
                for (int i = 0; i < 2; i++)
                {
                    yield return WaitUntil(() => _move.VaultReady, $"parkour {i + 1} gets a clear approach");
                    Press(Jump);
                    yield return WaitUntil(() => _move.IsVaulting, $"parkour {i + 1} starts");
                    yield return WaitUntil(() => !_move.IsVaulting, $"parkour {i + 1} lands");
                    carry = _move.PlanarSpeed;
                }
                Check(_controller.isGrounded && Position.z >= 8f, $"both parkour landings clear their barriers at {Position:F2}");
                Log($"two-vaults time={Time.time - start:F3}s exit-speed={carry:F2} end={Position:F2}");
                Capture($"{Profile}-parkour.png");
                yield return null;
                Steer(Vector2.zero);
            }

            int visits = 0, deckLandings = 0;
            if (_round.PlaygroundMovement.Value)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (i == 0 && _captureDirectory != null) _recorder = StartCoroutine(Record());
                    yield return RunWallLine(i * 0.12f, i == 0);
                    visits += _runVisits;
                    if (_deckLanding) deckLandings++;
                    if (_recorder != null)
                    {
                        _recording = false;
                        yield return _recorder;
                        _recorder = null;
                    }
                }
                Check(visits == 10 && deckLandings == 5, $"two wall contacts and deck landings visits={visits} deck={deckLandings}");
                Log($"wall-switch success={visits / 2}/5 deck-landings={deckLandings}/5");
            }
            else
            {
                if (_captureDirectory != null) _recorder = StartCoroutine(Record());
                yield return RunWallLine(0, true);
                Check(_runVisits == 0 && !_deckLanding, "v1 cannot initiate wall running or reach terrace on the same line");
                Log("wall-route v1 normal jump did not access terrace");
                _recording = false;
                if (_recorder != null) yield return _recorder;
                _recorder = null;
            }

            if (_captureDirectory != null) _recorder = StartCoroutine(Record());
            yield return TestSlope();
            _recording = false;
            if (_recorder != null) yield return _recorder;
            _recorder = null;
            if (_round.PlaygroundMovement.Value)
            {
                yield return TestFlatSlide();
                yield return TestSlideClearance();
                yield return TestLimits();
            }
            yield return TestBoundary();
            if (MovementPlayground.ThirdPerson) yield return TestShoulder();
        }

        private IEnumerator TestAirSprint()
        {
            float lane = CoreExperienceCourse.Current != null ? -18 : 30;
            Place(new Vector3(lane, 3.4f, -7), Vector3.forward);
            yield return new WaitForSeconds(0.19f);
            Steer(Vector2.up);
            yield return WaitUntil(() => _move.PlanarSpeed >= 10.9f, "reach walk speed before takeoff");
            float takeoff = _move.PlanarSpeed;
            Press(Jump);
            yield return WaitUntil(() => _move.AirPose == PlaygroundAirPose.Rise && Position.y > 4.5f, "clear rising jump");
            var character = _player.GetComponentInChildren<ChaseCharacterView>();
            yield return WaitUntil(() => character.VisibleAirPose == PlaygroundAirPose.Rise, "jump animation replaces gait");
            Steer(Vector2.up, Sprint);
            Capture($"{Profile}-jump-rise.png");
            bool sawFall = false;
            float peak = 0;
            while (!_controller.isGrounded)
            {
                peak = Mathf.Max(peak, _move.PlanarSpeed);
                if (!sawFall && character.VisibleAirPose == PlaygroundAirPose.Fall)
                {
                    sawFall = true;
                    Capture($"{Profile}-jump-fall.png");
                }
                yield return null;
            }
            yield return WaitUntil(() => character.VisibleAirPose == PlaygroundAirPose.Land, "ground contact blends a landing pose");
            Check(sawFall && peak <= takeoff + 0.10f,
                $"Shift does not raise takeoff speed, jump/fall/landing poses visible: {takeoff:F2}->{peak:F2}");
            yield return WaitUntil(() => _move.PlanarSpeed >= 21.8f, "Shift may accelerate after landing");
            Log($"jump Shift held in air: takeoff={takeoff:F2} air-peak={peak:F2}, ground sprint resumed");

            Place(new Vector3(29, 3.4f, 4), Vector3.forward);
            yield return new WaitForSeconds(0.2f);
            Press(Jump);
            yield return WaitUntil(() => _move.AirPose == PlaygroundAirPose.Rise, "standstill jump begins");
            Steer(Vector2.up, Sprint);
            yield return new WaitForSeconds(0.31f);
            Check(_move.PlanarSpeed is > 2f and < 5.6f, "standstill jump can steer but cannot sprint in air");
            Log($"standstill jump with Shift after launch = {_move.PlanarSpeed:F2} u/s");
            Steer(Vector2.zero);
        }

        private IEnumerator TestJumpAndGrip()
        {
            Place(new Vector3(-24, 3.4f, -20), Vector3.forward);
            yield return new WaitForSeconds(0.2f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z >= -12.2f, "approach low fence with running jump clearance");
            Press(Jump);
            yield return WaitUntil(() => !_controller.isGrounded, "low fence gets a normal jump");
            bool grabbed = false;
            float deadline = Time.time + 2.5f;
            while (Position.z < -1.9f && Time.time < deadline)
            {
                grabbed |= _move.IsVaulting;
                yield return null;
            }
            Check(Position.z >= -1.9f && !grabbed, $"jumpable fence is crossed without a grip at {Position:F2}");
            Log("low fence clears by ordinary jump");

            Place(new Vector3(9, 3.4f, -36), Vector3.forward);
            yield return new WaitForSeconds(0.22f);
            Steer(Vector2.up);
            yield return WaitUntil(() => Position.z >= -29.5f, "walk to tall hand-grip wall");
            Check(!_move.IsVaulting, "walking toward the tall wall does not start parkour");
            Press(Jump);
            yield return WaitUntil(() => _move.AirPose == PlaygroundAirPose.Rise, "tall wall starts with a normal jump");
            yield return WaitUntil(() => _move.IsVaulting && _move.AirPose == PlaygroundAirPose.Grip, "near ledge engages climbing after jump");
            var character = _player.GetComponentInChildren<ChaseCharacterView>();
            yield return WaitUntil(() => character.VisibleAirPose == PlaygroundAirPose.Grip && _move.PlaygroundGripWeight > 0.65f,
                "hands reach toward validated coping");
            if (MovementPlayground.ThirdPerson && _captureDirectory != null)
            {
                Look(Quaternion.Euler(0, -25f, 0) * Vector3.forward);
                yield return null;
                Capture($"{Profile}-jump-grip.png");
                yield return null;
                Look(Vector3.forward);
            }
            yield return WaitUntil(() => !_move.IsVaulting && _controller.isGrounded && Position.z > -22,
                "climb over the thin wall and land on the far side");
            Log($"5.3-unit wall grips and climbs over from the air; grounded far side at {Position:F2}");
            Steer(Vector2.zero);
        }

        private int _runVisits;
        private bool _deckLanding;

        private IEnumerator RunWallLine(float variance, bool capture, Func<bool> stop = null)
        {
            if (stop == null)
            {
                Place(new Vector3(-2.46f, 3.4f, -27f + variance), Vector3.forward);
                yield return new WaitForSeconds(0.19f);
            }
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z >= -14.5f || stop?.Invoke() == true, "wall entrance at sprint");
            if (stop?.Invoke() == true) yield break;
            Press(Jump);
            float start = Time.time;
            float max = 0, peak = Position.y, maxStep = 0;
            Collider previous = null;
            int pushed = 0;
            bool angled = MovementPlayground.HasArgument("-core-e02-angled");
            bool angledFrame = false;
            float timedRelease = MovementPlayground.HasArgument("-core-e02-early") ? 0.10f :
                MovementPlayground.HasArgument("-core-e02-late") ? 0.60f :
                MovementPlayground.HasArgument("-core-e02-window") || angled ? 0.34f : 0;
            _runVisits = 0;
            _deckLanding = false;
            Vector3 prior = Position;
            while (Time.time - start < 2.55f)
            {
                yield return null;
                if (stop?.Invoke() == true) yield break;
                if (angledFrame)
                {
                    Steer(Vector2.up, Sprint);
                    angledFrame = false;
                }
                max = Mathf.Max(max, _move.PlanarSpeed);
                peak = Mathf.Max(peak, Position.y);
                maxStep = Mathf.Max(maxStep, Vector3.Distance(prior, Position) / Mathf.Max(0.001f, Time.deltaTime));
                prior = Position;
                var wall = _move.PlaygroundWall;
                if (wall != null && wall != previous)
                {
                    previous = wall;
                    _runVisits++;
                    if (capture && _runVisits == 1) Capture($"{Profile}-wall.png");
                }
                if (wall != null && (pushed == 0 || _runVisits == 2 && pushed == 1) &&
                    (timedRelease > 0 ? _move.DepthWallSeconds >= timedRelease : Position.z >= (pushed == 0 ? -4.6f : 14f)))
                {
                    if (angled)
                    {
                        float side = Mathf.Sign(Vector3.Dot(_player.transform.right, _move.DepthPoseWallNormal));
                        Steer(new Vector2(0.55f * side, 1), Sprint);
                        angledFrame = true;
                    }
                    Press(Jump);
                    pushed++;
                }
                if (_controller.isGrounded && Position.z > 20f && Position.y > Deck + 2.8f)
                {
                    _deckLanding = true;
                    if (capture) Capture($"{Profile}-terrace.png");
                    break;
                }
                if (_controller.isGrounded && Position.z >= 17 && !_round.PlaygroundMovement.Value)
                {
                    if (capture) Capture("a-terrace-blocked.png");
                    yield return new WaitForSeconds(0.42f);
                    break;
                }
            }
            Check(max <= 34.1f && maxStep < 53f, $"wall speed and measured motion bounded max={max:F2} world-rate={maxStep:F2}");
            Log($"wall-trial visits={_runVisits} jumps={pushed} landing={_deckLanding} speed={max:F2} peak-y={peak:F2} time={Time.time - start:F3}s end={Position:F2} landing-carry={_move.PlanarSpeed:F2}");
            if (_deckLanding && capture)
            {
                yield return new WaitForSeconds(0.22f);
                Capture($"{Profile}-landing-sprint.png");
            }
            Steer(Vector2.zero);
        }

        private IEnumerator TestSlope()
        {
            Place(new Vector3(0, 7.8f, 28), Vector3.forward);
            yield return new WaitForSeconds(0.22f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z >= 36.2f, "reach start of physical downhill ramp");
            float entry = _move.PlanarSpeed;
            Press(Slide);
            yield return WaitUntil(() => _move.IsSliding, "slide starts at downhill entry");
            float max = entry;
            bool slideDownToBottom = false;
            float start = Time.time;
            while (Time.time - start < 1.6f && Position.z < 49)
            {
                yield return null;
                max = Mathf.Max(max, _move.PlanarSpeed);
                slideDownToBottom |= Position.z > 43f && _move.IsSliding;
                if (Position.z > 42f && Position.z < 42.5f) Capture($"{Profile}-downhill.png");
            }
            if (_round.PlaygroundMovement.Value)
                Check(slideDownToBottom && max > entry + 0.4f, $"downhill slide maintains contact and gains limited speed entry={entry:F2} max={max:F2}");
            Check(max <= 34.1f && Position.z >= 44, "downhill remains bounded and connects to ground");
            Log($"downhill slide-entry={entry:F2} peak={max:F2} low-past-43={slideDownToBottom} end={Position:F2}");
            Steer(Vector2.zero);
        }

        private IEnumerator TestFlatSlide()
        {
            float lane = CoreExperienceCourse.Current != null ? -18 : 30;
            Place(new Vector3(lane, 3.4f, -7), Vector3.forward);
            yield return new WaitForSeconds(0.2f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => _move.PlanarSpeed >= 21.95f, "flat slide reaches full sprint");
            float sprint = _move.PlanarSpeed;
            float origin = Position.z;
            Press(Slide);
            yield return WaitUntil(() => _move.IsSliding, "flat slide begins");
            float entry = _move.PlanarSpeed;
            Steer(Vector2.zero);
            if (MovementPlayground.ThirdPerson && _captureDirectory != null)
                Look(Quaternion.Euler(0, -28f, 0) * Vector3.forward);
            yield return new WaitForSeconds(0.25f);
            float sustained = _move.PlanarSpeed;
            Check(entry > sprint + 3.7f && sustained > sprint + 2f, $"slide carries momentum sprint={sprint:F2} entry={entry:F2} at-250ms={sustained:F2}");
            var character = _player.GetComponentInChildren<ChaseCharacterView>();
            Check(character.SlidePoseVisible, "slide reaches the authored extended-leg pose");
            Capture($"{Profile}-flat-slide.png");
            yield return WaitUntil(() => !_move.IsLow, "standing capsule restored after open slide");
            float distance = Position.z - origin;
            Check(distance is > 17f and < 23f, $"flat slide coasts a bounded distance with keys released ({distance:F2})");
            yield return WaitUntil(() => !character.SlidePoseVisible, "slide pose blends back to locomotion");
            Log($"flat slide sprint={sprint:F2} entry={entry:F2} at-250ms={sustained:F2} coast={distance:F2}m and standing restored");
        }

        private IEnumerator TestSlideClearance()
        {
            Place(new Vector3(24, 3.4f, -28), Vector3.forward);
            yield return new WaitForSeconds(0.20f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z >= -21.0f, "sprint to clearance bar");
            Press(Slide);
            yield return WaitUntil(() => _move.IsSliding, "slide lowers collision capsule");
            yield return WaitUntil(() => Position.z >= -15.1f && _move.IsLow, "low capsule enters beneath the beam");
            Press(Jump);
            yield return new WaitForSeconds(0.10f);
            Check(_move.IsLow && Position.y < 3.5f, "low ceiling blocks a slide jump");
            yield return WaitUntil(() => Position.z >= -11.4f, "slide crosses clearance bar");
            if (_move.IsLow)
            {
                Press(Jump);
                yield return WaitUntil(() => !_move.IsLow && Position.y > 3.75f, "slide-to-jump as soon as there is clearance");
            }
            else
            {
                // Slide duration is independent of the bar; also verify the jump transition in clear space.
                Place(new Vector3(26, 3.4f, 1), Vector3.forward);
                yield return new WaitForSeconds(0.20f);
                Steer(Vector2.up, Sprint);
                yield return WaitUntil(() => _move.PlanarSpeed >= 20, "sprint for open slide jump");
                Press(Slide);
                yield return WaitUntil(() => _move.IsSliding, "open slide starts");
                Press(Jump);
                yield return WaitUntil(() => !_move.IsLow && Position.y > 3.75f, "open slide jump clears ground");
            }
            Log("slide collision clearance, blocked overhead jump and open slide-to-jump");
            Steer(Vector2.zero);
        }

        private IEnumerator TestLimits()
        {
            Place(new Vector3(-2.5f, 3.4f, -24), Vector3.forward);
            yield return new WaitForSeconds(0.20f);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z >= -12, "left wall negative check approach");
            Press(Jump);
            yield return WaitUntil(() => _move.PlaygroundWallRunning, "left wall attaches with momentum");
            float start = Time.time;
            yield return WaitUntil(() => !_move.PlaygroundWallRunning, "wall hold expires within its duration", 1.1f);
            Check(Time.time - start < 0.98f, "wall-running stalls cannot extend time");
            bool reattached = false;
            for (float deadline = Time.time + 0.30f; Time.time < deadline && !_controller.isGrounded;)
            {
                reattached |= _move.PlaygroundWallRunning;
                yield return null;
            }
            Check(!reattached && _move.PlanarSpeed <= 34.05f, "continued same-wall input cannot reattach or accumulate speed");
            Log("wall duration expires and same wall cannot be farmed in one jump");
            Steer(Vector2.zero);
        }

        private IEnumerator TestBoundary()
        {
            Place(new Vector3(30, 3.4f, 35), Vector3.forward);
            yield return new WaitForSeconds(0.19f);
            Steer(Vector2.up, Sprint);
            yield return new WaitForSeconds(0.47f);
            Press(Jump);
            yield return new WaitForSeconds(1.15f);
            Check(Position.z is > 47 and < 50.6f && Position.y > 3, $"perimeter catches a sprint jump at {Position:F2}");
            Check(!_move.PlaygroundWallRunning, "perimeter cannot be used as a wall-run surface");
            Steer(Vector2.zero);
            Log($"jump meets solid boundary at {Position:F2}");
        }

        private IEnumerator TestShoulder()
        {
            Place(new Vector3(-28.9f, 3.4f, -22), Vector3.right);
            yield return new WaitForSeconds(0.46f);
            var camera = Array.Find(_player.GetComponentsInChildren<Camera>(), candidate => candidate.enabled);
            Check(camera != null && _move.PlaygroundCameraCompressed, "cover compresses the shoulder camera");
            Check(camera.transform.position.x > -31.4f, "camera stays on the near side of the wall");
            Capture("c-camera-corner.png");
            Vector3 from = Position;
            Steer(Vector2.up, Sprint);
            yield return new WaitForSeconds(0.33f);
            Check(Position.x > from.x + 4.4f && Mathf.Abs(Position.z - from.z) < 0.3f, "forward input follows look yaw even when arm is compressed");
            Steer(Vector2.zero);
            yield return new WaitForSeconds(0.8f);
            Check(!_move.PlaygroundCameraCompressed && camera.transform.position.x < Position.x - 6.5f,
                $"camera restores shoulder offset at actor={Position:F2} view={camera.transform.position:F2}");
            Capture("c-camera-clear.png");
            Check(Vector3.Dot(_move.InteractRay.direction, Vector3.right) > 0.99f, "actor-relative aim unchanged by third person");
            var item = FindFirstObjectByType<PickupItem>();
            var itemStart = ChaseArena.Instance.RoundItemStart;
            Place(new Vector3(itemStart.x, 3.4f, itemStart.z - 4.5f), Vector3.forward);
            _move.LookAtPointForProbe(item.transform.position);
            yield return new WaitForSeconds(0.24f);
            Press(CharacterButton.Interact);
            yield return WaitUntil(() => item.HeldBy.Value == _player.OwnerClientId, "third-person E uses the actor aim and server pickup");
            Press(CharacterButton.Interact);
            yield return WaitUntil(() => item.HeldBy.Value == ulong.MaxValue, "third-person throw releases item on server");
            Log("shoulder camera compression, solid occlusion, recovery, forward/aim direction and server item pickup/throw");
        }

        private IEnumerator RunPerformance()
        {
            var points = new[] { new Vector3(28, 0, 33), new Vector3(28, 0, 46), new Vector3(-19, 0, 46),
                new Vector3(-17.8f, 0, 36), new Vector3(-17.8f, 0, -17), new Vector3(-9, 0, -23), new Vector3(-9, 0, -35), new Vector3(26, 0, -35),
                new Vector3(26, 0, -21), new Vector3(32, 0, -19), new Vector3(32, 0, 27) };
            Place(new Vector3(28, 3.4f, 31), Vector3.forward);
            Steer(Vector2.up, Sprint);
            yield return new WaitForSeconds(3);
            var samples = new List<float>(2500);
            int reached = 0, focused = 0;
            float begin = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - begin < 30f)
            {
                Vector3 target = points[reached % points.Length];
                var direction = Vector3.ProjectOnPlane(target - Position, Vector3.up);
                if (direction.magnitude < 2.4f) reached++;
                if (direction.sqrMagnitude > 0.1f) Look(direction.normalized);
                yield return null;
                samples.Add(Time.unscaledDeltaTime * 1000);
                if (Application.isFocused) focused++;
            }
            float elapsed = Time.realtimeSinceStartup - begin;
            samples.Sort();
            Check(reached >= 12 && focused == samples.Count, $"rendered route needs focus and movement, points={reached} focus={focused}/{samples.Count}");
            Log($"perf route=30s size={Screen.width}x{Screen.height} fps={samples.Count / elapsed:F2} p95={samples[(int)(samples.Count * 0.95f)]:F2}ms waypoints={reached} focused={focused}/{samples.Count}");
        }

        private IEnumerator RunPursuit()
        {
            PoliceNpc police = null;
            yield return WaitUntil(() =>
            {
                police = FindFirstObjectByType<PoliceNpc>();
                return police != null && police.IsSpawned && police.GetComponent<NavMeshAgent>().isOnNavMesh;
            }, "NPC is spawned and seated on ground NavMesh");
            var agent = police.GetComponent<NavMeshAgent>();
            Check(_round.Begin(), "NPC round starts");
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Hunt, "NPC hunt starts");
            yield return new WaitForSeconds(0.2f);
            var path = new NavMeshPath();
            foreach (var point in new[] { new Vector3(3, Deck, 27), new Vector3(-12, 6.2f, 28), new Vector3(-24, 4.14f, 18) })
            {
                Check(NavMesh.SamplePosition(point, out var end, 1.0f, agent.areaMask) &&
                    agent.CalculatePath(end.position, path) && path.status == NavMeshPathStatus.PathComplete,
                    $"police path to terrace {point}");
                Log($"police path to terrace {point} verified");
            }

            Place(new Vector3(22, 3.4f, 7), Vector3.back);
            Check(agent.Warp(new Vector3(24, 0, -10)), "place police on ground");
            police.transform.forward = Vector3.forward;
            agent.isStopped = true;
            yield return WaitUntil(() => police.State.Value == PoliceState.Chase, "police sees runner before elusion");
            Steer(Vector2.up, Sprint);
            // Rotate into the side alley after passing the end of the cover wall.
            Look(Vector3.left);
            yield return WaitUntil(() => Position.x < 9f, "runner passes cover flank");
            Steer(Vector2.zero);
            yield return WaitUntil(() => police.State.Value == PoliceState.Search, "police loses sight behind cover");
            Check(!_player.GetComponent<PlayerCaptureState>().Detained.Value, "runner remains free after sight loss");
            Capture("npc-search.png");
            Log("NPC pursuit changes to search after actual movement behind wall");

            agent.isStopped = false;
            Place(new Vector3(2.5f, Deck + 3.4f, 27.5f), Vector3.right);
            Check(agent.Warp(new Vector3(20.5f, 1.35f, 28f)), "police can start on the terrace access route");
            police.transform.forward = Vector3.left;
            yield return WaitUntil(() => _player.GetComponent<PlayerCaptureState>().Detained.Value, "stationary terrace runner is captured", 20);
            Log("existing NPC capture resolves on upper terrace");
        }

        private IEnumerator RunNetwork(NetworkManager network)
        {
            if (network.IsServer)
            {
                yield return WaitUntil(() => network.ConnectedClientsList.Count == 2 &&
                    network.ConnectedClientsList[1].PlayerObject != null && FindFirstObjectByType<PoliceNpc>()?.IsSpawned == true,
                    "second process and server actors fully spawn", 25);
                var remote = network.ConnectedClientsList[1].PlayerObject;
                Check(_round.Begin(), "host starts both owners");
                yield return WaitUntil(() => remote.transform.position.z is > -8 and < 16 && remote.transform.position.y > 5.4f,
                    "host observes the other process rise along the wall", 18);
                yield return WaitUntil(() => remote.transform.position.z > 21 && remote.transform.position.y > Deck + 2.8f,
                    "host observes replicated client terrace position", 5);
                Check(!remote.GetComponent<PlayerMovement>().enabled, "remote input/motion runs only on its owner");
                Log($"host observed the client wall chain then terrace at {remote.transform.position:F2}");
                var remoteMovement = remote.GetComponent<PlayerMovement>();
                yield return WaitUntil(() => remoteMovement.AirPose == PlaygroundAirPose.Grip,
                    "host receives the remote hand-grip action", 8);
                yield return WaitUntil(() => remoteMovement.AirPose == PlaygroundAirPose.Grounded,
                    "host sees remote return to grounded locomotion");
                Log("host receives grip, landing and grounded presentation");
                yield return WaitUntil(() => remoteMovement.IsLow && remoteMovement.PlaygroundSlideActive,
                    "host observes actual slide posture and low capsule", 6);
                yield return WaitUntil(() => !remoteMovement.IsLow && !remoteMovement.PlaygroundSlideActive,
                    "host observes the slide exit and standing capsule");
                Log("host receives slide pose and capsule independently through the transition");
                yield return new WaitForSeconds(0.6f);
            }
            else
            {
                yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation, "client receives round and movement profile", 22);
                yield return new WaitForSeconds(0.64f);
                Check(_round.PlaygroundMovement.Value, "server selected v2 even with client v1 argument");
                yield return RunWallLine(0.08f, false);
                Check(_deckLanding && _runVisits == 2, "client owner lands on the terrace");
                yield return TestJumpAndGrip();
                yield return TestFlatSlide();
                yield return new WaitForSeconds(1);
            }
        }

        private IEnumerator Record()
        {
            if (!SystemInfo.supportsAsyncGPUReadback) yield break;
            _recording = true;
            int width = Screen.width, height = Screen.height;
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            int outstanding = 0;
            double previous = 0;
            while (_recording)
            {
                yield return new WaitForEndOfFrame();
                double now = Time.realtimeSinceStartupAsDouble;
                if (!_recording || now - previous < 0.05 || outstanding >= 3) continue;
                previous = now;
                string output = Path.Combine(_captureDirectory, $"{Profile}-{width}x{height}-{_videoFrame++:0000}-{now * 1000:0000000}.rgba");
                ScreenCapture.CaptureScreenshotIntoRenderTexture(target);
                outstanding++;
                AsyncGPUReadback.Request(target, 0, TextureFormat.RGBA32, request =>
                {
                    if (!request.hasError) File.WriteAllBytes(output, request.GetData<byte>().ToArray());
                    outstanding--;
                });
            }
            while (outstanding > 0) yield return null;
            RenderTexture.ReleaseTemporary(target);
        }

        private void Capture(string name)
        {
            if (_captureDirectory == null) return;
            ScreenCapture.CaptureScreenshot(Path.Combine(_captureDirectory, name));
        }

        private void CaptureOverview(string filename = "playground-overview.png", Vector3? position = null, float size = 63,
            Vector3? lookAt = null, bool perspective = false)
        {
            if (_captureDirectory == null) return;
            var view = new GameObject("Playground overview capture").AddComponent<Camera>();
            Vector3 origin = position ?? new Vector3(-62, 95, -64);
            Vector3 direction = lookAt.HasValue ? lookAt.Value - origin : position.HasValue ? -origin : new Vector3(62, -93, 66);
            view.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            view.orthographic = !perspective;
            if (perspective) view.fieldOfView = size;
            else view.orthographicSize = size;
            view.enabled = false;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var target = RenderTexture.GetTemporary(1280, 800, 24, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(Path.Combine(_captureDirectory, filename), image.EncodeToPNG());
            RenderTexture.active = previous;
            view.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Destroy(image);
            Destroy(view.gameObject);
        }

        private void Place(Vector3 at, Vector3 facing)
        {
            Steer(Vector2.zero);
            _move.ResetAfterRoundPlacement();
            _controller.enabled = false;
            _player.transform.position = at;
            _controller.enabled = true;
            Look(facing);
            Physics.SyncTransforms();
        }

        private void Look(Vector3 facing) =>
            _move.LookAtPointForProbe(Position + Vector3.up * 2.45f + facing * 32f);

        private void Steer(Vector2 direction, CharacterButton held = 0)
        {
            _direction = direction;
            _held = held;
            _pressed = 0;
        }

        private void Press(CharacterButton pressed) => _pressed = pressed;

        private void Log(string result) => Debug.Log($"PLAYGROUND_CASE PASS profile={Profile} {result}");

        private static IEnumerator WaitUntil(Func<bool> ready, string name, float seconds = 5)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
            Check(ready(), name);
        }

        private static void Check(bool condition, string name)
        {
            if (condition) return;
            Debug.LogError("PLAYGROUND_CASE FAIL " + name);
            Application.Quit(2);
            throw new InvalidOperationException(name);
        }
    }
}
#endif
