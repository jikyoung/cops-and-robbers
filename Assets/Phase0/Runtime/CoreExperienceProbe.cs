#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        private IEnumerator RunCoreExperience()
        {
            var course = CoreExperienceCourse.Current;
            Check(course != null, "Core Experience scene is loaded");
            var police = FindFirstObjectByType<PoliceNpc>();
            if (course.Practice)
            {
                yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation, "practice starts");
                yield return new WaitForSeconds(0.64f);
                Check(police == null, "free movement does not deploy police");
                CaptureOverview();
                yield return TestCoreGroundLoops();
                yield return TestCoreCameraSwitch();
                yield break;
            }

            yield return WaitUntil(() => (police = FindFirstObjectByType<PoliceNpc>()) != null && police.IsSpawned,
                "server police is spawned");
            var agent = police.GetComponent<NavMeshAgent>();
            var capture = _player.GetComponent<PlayerCaptureState>();
            var item = FindFirstObjectByType<PickupItem>();
            double now = _round.NetworkManager.ServerTime.Time;
            Check(_round.Begin(), "host starts the trial");
            Debug.Log($"CORE_CASE preparation={_round.Status.Value.EndsAt - now:F2}s");
            yield return WaitUntil(() => _round.IsHuntOpen, "server begins hunt", 13);
            Debug.Log($"CORE_CASE hunt={_round.Status.Value.EndsAt - _round.NetworkManager.ServerTime.Time:F2}s");

            if (course.Straight)
            {
                yield return TestCoreStraight(police, agent, capture, course.SituationalPolice);
                yield break;
            }
            if (course.Loop)
            {
                if (MovementPlayground.HasArgument("-core-repeat"))
                {
                    PositionPolice(police, agent, new Vector3(0, 0, -43), Vector3.forward);
                    yield return TestCoreGroundLoops(police, capture);
                }
                else yield return TestCoreWallPursuit(police, agent, capture);
                yield break;
            }

            TestCoreRoofAccess(agent);
            yield return TestCoreSearch(police, agent, course.SituationalPolice);
            yield return TestCoreNoise(police, agent, item, course.SituationalPolice);
            if (!course.SituationalPolice) yield break;
            yield return TestCoreDodge(police, agent, capture);
            yield return TestCoreRoofCapture(police, agent, capture);
        }

        private IEnumerator TestCoreGroundLoops(PoliceNpc police = null, PlayerCaptureState capture = null)
        {
            var crossing = new Vector3(0, 3.4f, -19);
            var points = new[] {
                new Vector3(-18, 0, -23), new Vector3(-18, 0, 14), new Vector3(-9.4f, 0, 14),
                new Vector3(-9.4f, 0, -16.7f), crossing,
                new Vector3(25, 0, -20), new Vector3(25, 0, -41), new Vector3(0, 0, -41), crossing
            };
            int seen = 0, lost = 0, reached = 0;
            void Track(PoliceState previous, PoliceState next)
            {
                if (next == PoliceState.Found || next == PoliceState.Chase && previous is (PoliceState.Search or PoliceState.CutOff)) seen++;
                if (next is PoliceState.Search or PoliceState.CutOff) lost++;
            }
            if (police != null)
            {
                if (police.IsPursuing) seen++;
                police.State.OnValueChanged += Track;
            }

            Place(crossing, Vector3.left);
            float begin = Time.time;
            while (reached < points.Length * 2 && capture?.Detained.Value != true)
            {
                Vector3 point = points[reached % points.Length];
                Steer(Vector2.up, Sprint);
                float deadline = Time.time + 5f;
                Vector3 direction;
                do
                {
                    direction = Vector3.ProjectOnPlane(point - Position, Vector3.up);
                    if (direction.sqrMagnitude < 2.2f * 2.2f) break;
                    Look(direction.normalized);
                    yield return null;
                }
                while (Time.time < deadline && capture?.Detained.Value != true);
                if (capture?.Detained.Value == true) break;
                Check(direction.sqrMagnitude < 2.2f * 2.2f, $"ground loop reaches {point:F2} from {Position:F2}");
                reached++;
            }
            Steer(Vector2.zero);
            if (police != null)
            {
                police.State.OnValueChanged -= Track;
                Debug.Log($"CORE_CASE ground pursuit laps={reached / points.Length} waypoints={reached} seconds={Time.time - begin:F2} sightings={seen} sight_losses={lost} caught={capture.Detained.Value}");
                Check(seen > 0, "police sees the runner during the repeat loop test");
                yield break;
            }
            Debug.Log($"CORE_CASE PASS figure-eight loops={reached / points.Length} waypoints={reached} seconds={Time.time - begin:F2}");
        }

        private IEnumerator TestCoreCameraSwitch()
        {
            Place(new Vector3(26, 3.4f, -30), Vector3.forward);
            yield return new WaitForSeconds(0.45f);
            var camera = Array.Find(_player.GetComponentsInChildren<Camera>(), candidate => candidate.enabled);
            Check(camera != null, "owner camera is rendering");
            bool initial = _move.PlaygroundThirdPerson;
            Ray aim = _move.InteractRay;
            Vector3 cameraPosition = camera.transform.position;
            _move.TogglePlaygroundView();
            yield return new WaitForSeconds(0.2f);
            Check(initial != _move.PlaygroundThirdPerson && Vector3.Distance(cameraPosition, camera.transform.position) > 6
                && Vector3.Dot(aim.direction, _move.InteractRay.direction) > 0.999f
                && Vector3.Distance(aim.origin, _move.InteractRay.origin) < 0.1f, "view changes without changing gameplay aim or the actor");
            Capture("core-camera-alternate.png");
            _move.TogglePlaygroundView();
            yield return new WaitForSeconds(0.2f);
            Capture("core-camera-original.png");
            Debug.Log("CORE_CASE PASS same owner, aim and active movement during 1P/3P toggle");
        }

        private IEnumerator TestCoreStraight(PoliceNpc police, NavMeshAgent agent, PlayerCaptureState capture, bool situational)
        {
            Place(new Vector3(-18, 3.4f, -14), Vector3.forward);
            PositionPolice(police, agent, new Vector3(-18, 0, -25), Vector3.forward);
            if (_captureDirectory != null) _recorder = StartCoroutine(Record());
            float start = Time.time;
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => police.State.Value == PoliceState.Found, "straight sprint is seen");
            float found = Time.time - start;
            float firstGap = PoliceGap(police);
            yield return new WaitForSeconds(0.68f);
            float nextGap = PoliceGap(police);
            float speed = _move.PlanarSpeed;
            bool warning = false;
            float minimumGap = nextGap;
            float chaseLimit = Time.time + 4.5f;
            while (Time.time < chaseLimit && !capture.Detained.Value && Position.z < 47)
            {
                minimumGap = Mathf.Min(minimumGap, PoliceGap(police));
                if (!warning && police.State.Value == PoliceState.Windup)
                {
                    warning = true;
                    Capture("core-straight-warning.png");
                }
                yield return null;
            }
            Steer(Vector2.zero);
            bool caught = capture.Detained.Value;
            _recording = false;
            Debug.Log($"CORE_CASE straight situational={situational} found={found:F2}s chase={Time.time - start - found:F2}s gap={firstGap:F2}->{nextGap:F2}->{minimumGap:F2} speed={speed:F2} warning={warning} caught={caught} z={Position.z:F2}");
            Check(Mathf.Abs(speed - 22) < 0.5f, "thief is sprinting at the unchanged ground cap");
            if (situational)
                Check(nextGap - minimumGap > 2.0f && caught && warning && _round.Status.Value.Winner == RoundWinner.Police,
                    "new police closes on a straight sprint, warns, and wins a solo round");
            else
                Check(!caught && Position.z >= 46, "old police cannot catch the same straight sprint before its exit");
        }

        private IEnumerator TestCoreWallPursuit(PoliceNpc police, NavMeshAgent agent, PlayerCaptureState capture)
        {
            PositionPolice(police, agent, new Vector3(0, 0, -44), Vector3.forward);
            bool spotted = police.State.Value is PoliceState.Found or PoliceState.Chase;
            bool searched = false;
            float created = Time.time, firstSeen = spotted ? Time.time : 0, searchSince = 0;
            void Note(PoliceState previous, PoliceState next)
            {
                if (next == PoliceState.Found && !spotted) firstSeen = Time.time;
                spotted |= next == PoliceState.Found;
                if (next is PoliceState.Search or PoliceState.CutOff && !searched) searchSince = Time.time;
                searched |= next is PoliceState.Search or PoliceState.CutOff;
            }
            police.State.OnValueChanged += Note;
            if (_captureDirectory != null) _recorder = StartCoroutine(Record());
            yield return RunWallLine(0, true);
            Check(_runVisits == 2 && _deckLanding && spotted && !capture.Detained.Value, "spotted player links both walls and lands free");
            yield return WaitUntil(() => searched, "wall route breaks sight", 2.7f);
            Look(Vector3.forward);
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => Position.z >= 32, "runner crosses the upper terrace");
            yield return WaitUntil(() => _controller.isGrounded, "runner is grounded before sliding");
            Press(Slide);
            yield return WaitUntil(() => _move.IsSliding, "runner enters the downhill slide");
            yield return WaitUntil(() => Position.z >= 43 && Position.y <= 6.2, "slide descends the terrace exit");
            Capture("core-downhill-exit.png");
            Steer(Vector2.zero);
            police.State.OnValueChanged -= Note;
            _recording = false;
            Debug.Log($"CORE_CASE wall chase found={firstSeen - created:F2}s until_search={searchSince - firstSeen:F2}s visits={_runVisits} caught={capture.Detained.Value}");
            Check(!capture.Detained.Value, "routed runner escapes from the exposed route without detention");
        }

        private void TestCoreRoofAccess(NavMeshAgent agent)
        {
            var path = new NavMeshPath();
            foreach (var point in new[] { new Vector3(0, 4.4f, 31), new Vector3(-12, 6.2f, 28), new Vector3(-24, 4.14f, 18) })
                Check(NavMesh.SamplePosition(point, out var goal, 0.95f, agent.areaMask)
                    && agent.CalculatePath(goal.position, path) && path.status == NavMeshPathStatus.PathComplete,
                    $"ground police has a complete path to high surface {point}");
            Debug.Log("CORE_CASE PASS all three runnable high surfaces connected to ground police");
        }

        private IEnumerator TestCoreSearch(PoliceNpc police, NavMeshAgent agent, bool situational)
        {
            yield return WaitUntil(() => police.State.Value == PoliceState.Patrol, "patrol starts");
            PositionPolice(police, agent, new Vector3(7, 0, -24), new Vector3(8, 0, 5), stop: true);
            Place(new Vector3(15.7f, 3.4f, -21), Vector3.forward);
            yield return WaitUntil(() => police.State.Value == PoliceState.Chase, "runner is visible outside the service wall");
            Steer(Vector2.up, Sprint);
            yield return WaitUntil(() => police.State.Value is PoliceState.Search or PoliceState.CutOff,
                "service wall breaks sight during real running");
            Steer(Vector2.zero);
            Vector3 last = police.LastObservedPosition;
            Vector3? exit = police.SearchExit;
            PoliceState search = police.State.Value;
            Capture("core-search.png");
            yield return new WaitForSeconds(0.35f);
            Check(Vector3.Distance(last, police.LastObservedPosition) < 0.05f && police.SearchExit == exit
                && Vector3.Distance(Position - Vector3.up * 3.19f, last) > 1.5f,
                "hidden movement does not update last observation or route choice");
            if (situational) Check(search == PoliceState.CutOff && exit.HasValue, "new police selects one reachable exit from the seen heading");
            else Check(search == PoliceState.Search && !exit.HasValue, "old police checks the last seen point");
            if (exit.HasValue) Check(Vector3.Distance(agent.destination, exit.Value) < 0.8f, "the path uses the selected exit");
            Debug.Log($"CORE_CASE search state={search} observed={last:F2} exit={exit} hidden_actor={Position:F2}");
            yield return WaitUntil(() => police.State.Value == PoliceState.Released, "the trail expires without confirmed sight");
            yield return WaitUntil(() => police.State.Value == PoliceState.Patrol, "after expiry the officer patrols again");
        }

        private IEnumerator TestCoreNoise(PoliceNpc police, NavMeshAgent agent, PickupItem item, bool situational)
        {
            PositionPolice(police, agent, new Vector3(7, 0, -11.5f), Vector3.right, stop: true);
            Place(new Vector3(16.5f, 3.4f, -11.5f), Vector3.right);
            item.ResetForRound(new Vector3(20, 4.95f, -11.5f));
            yield return new WaitForSeconds(0.23f);
            _move.LookAtPointForProbe(item.transform.position);
            Press(CharacterButton.Interact);
            yield return WaitUntil(() => item.HeldBy.Value == _player.OwnerClientId, "owner picks up the tin on the server");
            Check(police.State.Value == PoliceState.Patrol, "silent control stays in patrol");
            Press(CharacterButton.Interact);
            yield return WaitUntil(() => item.HeldBy.Value == ulong.MaxValue, "existing server throw releases the tin");
            if (situational)
            {
                yield return WaitUntil(() => police.State.Value == PoliceState.Investigate, "the first physical impact starts investigation");
                Vector3 destination = agent.destination;
                Check(Vector3.Distance(destination, Position) > 3 && police.TargetClientId.Value == ulong.MaxValue,
                    "police investigates the landing point without assigning the hidden thrower");
                agent.isStopped = false;
                Vector3 before = police.transform.position;
                yield return WaitUntil(() => Vector3.Distance(before, police.transform.position) > 3,
                    "officer moves to the noise on NavMesh");
                Capture("core-tin-investigation.png");
                yield return WaitUntil(() => police.State.Value != PoliceState.Investigate, "noise investigation ends or yields to confirmed sight");
                Debug.Log($"CORE_CASE noise changed=Investigate destination={destination:F2} offset={Vector3.Distance(destination, Position):F2}");
            }
            else
            {
                yield return new WaitForSeconds(1.8f);
                Check(police.State.Value == PoliceState.Patrol, "old police ignores the same thrown tin");
                Debug.Log("CORE_CASE noise changed=false old police patrol after throw");
            }
        }

        private IEnumerator TestCoreDodge(PoliceNpc police, NavMeshAgent agent, PlayerCaptureState capture)
        {
            Place(new Vector3(-18, 3.4f, -14), Vector3.forward);
            PositionPolice(police, agent, new Vector3(-18, 0, -20), Vector3.forward);
            yield return WaitUntil(() => police.State.Value == PoliceState.Windup, "police gives a close-range grab warning");
            Steer(Vector2.right, Sprint);
            yield return WaitUntil(() => police.State.Value is PoliceState.Miss or PoliceState.Caught, "the warned grab resolves");
            Steer(Vector2.zero);
            Check(police.State.Value == PoliceState.Miss && !capture.Detained.Value, "a lateral sprint after the warning makes the officer miss");
            Capture("core-dodge.png");
            Debug.Log("CORE_CASE PASS warned grab misses a player who sprints sideways");
            yield return WaitUntil(() => police.State.Value != PoliceState.Miss, "miss has bounded recovery");
        }

        private IEnumerator TestCoreRoofCapture(PoliceNpc police, NavMeshAgent agent, PlayerCaptureState capture)
        {
            Place(new Vector3(-11.4f, 9.6f, 28), Vector3.right);
            PositionPolice(police, agent, new Vector3(-13, 0, 47.1f), Vector3.back);
            float begin = Time.time, top = police.transform.position.y;
            while (!capture.Detained.Value && Time.time - begin < 15)
            {
                yield return null;
                top = Mathf.Max(top, police.transform.position.y);
            }
            Check(capture.Detained.Value && top > 4.5f && _round.Status.Value.Winner == RoundWinner.Police,
                $"police follows the rooftop approach and captures the stopped player, y={top:F2}");
            Debug.Log($"CORE_CASE PASS roof capture seconds={Time.time - begin:F2} police_height={top:F2}");
        }

        private static void PositionPolice(PoliceNpc police, NavMeshAgent agent, Vector3 at, Vector3 facing, bool stop = false)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Check(NavMesh.SamplePosition(at, out var spawn, 1.5f, filter) && agent.Warp(spawn.position), $"police starts at {at}");
            agent.ResetPath();
            agent.isStopped = stop;
            if (!stop) agent.velocity = Vector3.zero;
            police.transform.forward = facing.normalized;
        }

        private float PoliceGap(PoliceNpc police) => Vector3.ProjectOnPlane(Position - police.transform.position, Vector3.up).magnitude;
    }
}
#endif
