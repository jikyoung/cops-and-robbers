#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class PursuitProbe
    {
        private IEnumerator RunNeighborhoodRamps()
        {
            yield return Prepare();
            var ramps = new (string Name, Vector3 Start, Vector3 End)[]
            {
                ("court", new Vector3(31.5f, 0, 8), new Vector3(16.15f, 7, 8)),
                ("west house", new Vector3(18.5f, 0, -24), new Vector3(18.5f, 7.735f, -8.85f)),
                ("east house", new Vector3(33.5f, 0, -24), new Vector3(33.5f, 7.735f, -8.85f)),
                ("crate", new Vector3(-18, 0, -16.2f), new Vector3(-18, 6.8f, -27.55f)),
                ("planter", new Vector3(-24, 0, -17.5f), new Vector3(-24, 3.2f, -27.55f)),
                ("terracotta", new Vector3(3.5f, 0, -11.15f), new Vector3(-10.45f, 6.5f, -8.94f)),
                ("playground terrace", new Vector3(-13.7f, 0, 17), new Vector3(-28.5f, 7, 17)),
                ("center wall", new Vector3(0, 0, 20.5f), new Vector3(0, 7, 6.45f)),
                ("yard patio", new Vector3(75.6f, 0, 1), new Vector3(66.45f, 3.2f, 1)),
                ("shed roof", new Vector3(63, 0, 28.5f), new Vector3(63, 6.7f, 11.5f))
            };
            int passed = 0;
            foreach (var ramp in ramps)
            foreach (bool sprint in new[] { false, true })
            {
                Vector3 direction = Vector3.ProjectOnPlane(ramp.End - ramp.Start, Vector3.up).normalized;
                Vector3 offset = sprint ? Vector3.Cross(Vector3.up, direction) * 0.55f : Vector3.zero;
                Place(ramp.Start + offset + Vector3.up * 3.4f, ramp.Start + offset + direction * 10 + Vector3.up * 5.8f);
                yield return new WaitForSeconds(0.2f);

                if (sprint) SetKeys(Key.W, Key.LeftShift);
                else SetKeys(Key.W);
                float time = Time.time;
                float lastProgressAt = time;
                float priorProgress = 0;
                float longestPause = 0;
                float distance = Vector3.Dot(ramp.End - ramp.Start, direction);
                while (Time.time - time < 3.2f)
                {
                    float progress = Vector3.Dot(_player.transform.position - ramp.Start, direction);
                    longestPause = Mathf.Max(longestPause, Time.time - lastProgressAt);
                    if (progress >= distance) break;
                    if (progress > priorProgress + 0.12f)
                    {
                        priorProgress = progress;
                        lastProgressAt = Time.time;
                    }
                    yield return null;
                }
                SetKeys();
                Vector3 end = _player.transform.position;
                bool completed = Vector3.Dot(end - ramp.Start, direction) >= distance &&
                    Mathf.Abs(end.y - ramp.End.y - 3.272f) < 0.35f && longestPause < 0.34f && !_movement.IsVaulting;
                if (completed) passed++;
                Debug.Log($"RAMP_CASE {(completed ? "PASS" : "FAIL")} {ramp.Name} {(sprint ? "sprint +0.55u offset" : "center walk")} " +
                    $"end={end:F3}, time={Time.time - time:F2}s, longestPause={longestPause:F2}s");
            }
            int total = ramps.Length * 2;
            Debug.Log($"RAMP_SUITE {(passed == total ? "PASS" : "FAIL")} {passed}/{total} walking and sprinting from grade to platform");
            Application.Quit(passed == total ? 0 : 1);
        }

        private IEnumerator RunMainNeighborhood()
        {
            var arena = ChaseArena.Instance;
            var route = arena.GetRoundPatrol();
            float patrolDistance = 0;
            int heights = 0;
            for (int i = 0; i < route.Length; i++)
            {
                Vector3 post = route[i];
                patrolDistance += CompletePath(post, route[(i + 1) % route.Length]);
                if (post.y > 1) heights++;
            }
            Require(heights == 10, $"existing perches and both new platforms are in the same patrol circuit: {heights}");
            var postPosition = route[0];
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 pad = arena.RescuePosition(side) - Vector3.up * 3.4f;
                Vector3 release = arena.ReleasePosition(side) - Vector3.up * 3.4f;
                CompletePath(postPosition, pad);
                CompletePath(pad, release);
            }
            Debug.Log($"NEIGHBORHOOD_CASE PASS {route.Length} patrol posts, {heights} elevated, loop={patrolDistance:F1}u, {patrolDistance / 5f:F1}s at speed 5; both rescue and release positions connected");

            yield return Prepare();
            Place(new Vector3(3, 3.4f, -25), new Vector3(54, 5.8f, -25));
            float commuteStarted = Time.time;
            yield return MoveTo(54, -25);
            Debug.Log($"NEIGHBORHOOD_RUN housing south lane 51u, run={Time.time - commuteStarted:F2}s");
            yield return MoveTo(54, -20);
            Vector3 fork = new Vector3(54, 3.4f, -20);
            Vector3 northExit = new Vector3(55, 3.4f, 31);

            float started = Time.time;
            yield return MoveTo(45.5f, -20);
            yield return MoveTo(45.5f, northExit.z);
            yield return MoveTo(northExit.x, northExit.z);
            Require(_player.transform.position.y < 3.9f, "street bypass stays at ground level");
            Debug.Log($"NEIGHBORHOOD_CASE PASS street bypass same fork to north exit, {Time.time - started:F2}s, no jump");

            Place(fork, new Vector3(53, 5.8f, 28));
            started = Time.time;
            yield return MoveTo(53, northExit.z);
            yield return MoveTo(northExit.x, northExit.z);
            Require(Physics.Linecast(new Vector3(45, 4.8f, 8), new Vector3(53, 5.8f, 8), out var screen)
                && screen.collider.name == "West sight screen", "the covered walk breaks line of sight from the street");
            Debug.Log($"NEIGHBORHOOD_CASE PASS covered walk same fork to north exit, {Time.time - started:F2}s, both exits open");

            Place(fork, new Vector3(63, 5.8f, -20));
            started = Time.time;
            yield return MoveTo(63, -20);
            _movement.LookAtPointForProbe(new Vector3(63, 5.8f, -6));
            yield return Capture("main-neighborhood-yard.png");
            yield return MoveTo(63, -12.55f);
            yield return TraverseObstacle(VaultObstacle.MoveKind.Vault, -8f, 3.2f);
            yield return MoveTo(63, -5.35f);
            yield return TraverseObstacle(VaultObstacle.MoveKind.Mantle, -2f, 6.1f);
            yield return MoveTo(63, 2.65f);
            yield return TraverseObstacle(VaultObstacle.MoveKind.Mantle, 6.1f, 9.7f);
            _movement.LookAtPointForProbe(new Vector3(52, 4.2f, 33));
            yield return Capture("main-neighborhood-shed.png");
            _movement.LookAtPointForProbe(new Vector3(63, _player.transform.position.y + 2.4f, 28));
            SetKeys(Key.W);
            yield return WaitFor(() => _player.transform.position.z > 27.5f && _player.transform.position.y < 3.9f,
                "shed ramp descends to the north street");
            SetKeys();
            var controller = _player.GetComponent<CharacterController>();
            yield return WaitFor(() => controller.isGrounded, "player lands at the bottom of the shed ramp");
            yield return new WaitForSeconds(0.24f);
            yield return MoveTo(northExit.x, northExit.z);
            Require(_player.transform.position.y < 3.9f, "roof route rejoins the same exit");
            Debug.Log($"NEIGHBORHOOD_CASE PASS continuous fence vault, patio mantle, shed mantle and ramp exit, {Time.time - started:F2}s including capture pauses");

            started = Time.time;
            yield return MoveTo(55, 37);
            yield return MoveTo(-38.5f, 37);
            yield return MoveTo(-38.5f, 24);
            Require(arena.RescueSide(_player.transform.position) == -1, "the north street actually reaches the west rescue pad");
            Debug.Log($"NEIGHBORHOOD_CASE PASS north exit to west jail pad by player input in {Time.time - started:F2}s");

            Place(new Vector3(53, 3.4f, -17), new Vector3(53, 5.8f, 5));
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt, "main map hunt starts", 65);
            PutOfficer(new Vector3(45.5f, 0, -17), Vector3.right, stopped: true);
            yield return WaitFor(() => _police.State.Value == PoliceState.Chase, "street officer sees the player before the screen");
            yield return MoveTo(53, -4);
            yield return WaitFor(() => _police.State.Value == PoliceState.Search, "covered walk switches live pursuit to search");
            yield return WaitFor(() => _police.State.Value == PoliceState.Released, "officer stops following an unobserved player");
            Debug.Log("NEIGHBORHOOD_CASE PASS entering covered walk loses an observed target and ends in search release");

            Place(new Vector3(63, 10.08f, 9), new Vector3(63, 7, 24));
            PutOfficer(new Vector3(63, 0, 28), Vector3.back);
            float pursuitStarted = Time.time;
            float highest = _police.transform.position.y;
            while (!_player.Detained.Value && Time.time - pursuitStarted < 12)
            {
                highest = Mathf.Max(highest, _police.transform.position.y);
                yield return null;
            }
            Require(_player.Detained.Value && highest >= 6.2f, $"officer climbs the solid shed ramp and catches a stationary rooftop player: y={highest:F2}");
            Debug.Log($"NEIGHBORHOOD_CASE PASS real rooftop pursuit up to y={highest:F2} and detention after {Time.time - pursuitStarted:F2}s");
            Debug.Log("NEIGHBORHOOD_SUITE PASS main map routes, patrol connectivity, search and catch");
            Application.Quit(0);
        }

        private static float CompletePath(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            Require(NavMesh.SamplePosition(from, out var start, 0.65f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(to, out var end, 0.65f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete, $"main map police route {from} to {to}");
            var corners = path.corners;
            float distance = 0;
            for (int i = 1; i < corners.Length; i++)
                distance += Vector3.Distance(corners[i - 1], corners[i]);
            return distance;
        }

        private IEnumerator MoveTo(float x, float z)
        {
            var destination = new Vector2(x, z);
            var position = _player.transform.position;
            _movement.LookAtPointForProbe(new Vector3(x, position.y + 2.4f, z));
            float Distance()
            {
                var at = _player.transform.position;
                return Vector2.Distance(destination, new Vector2(at.x, at.z));
            }

            if (Distance() > 4)
            {
                SetKeys(Key.W, Key.LeftShift);
                yield return WaitFor(() => Distance() < 3.4f, $"sprint to {destination}, started at {position}");
            }
            if (Distance() > 0.5f)
            {
                SetKeys(Key.W);
                yield return WaitFor(() => Distance() < 0.55f, $"walk to {destination}, started at {position}");
            }
            SetKeys();
            yield return new WaitForSeconds(0.18f);
            Require(Distance() < 0.9f, $"stop near {destination}: {_player.transform.position}");
        }

        private IEnumerator TraverseObstacle(VaultObstacle.MoveKind action, float minZ, float minY)
        {
            var position = _player.transform.position;
            _movement.LookAtPointForProbe(position + new Vector3(0, 2.4f, 10));
            yield return WaitFor(() => _movement.AvailableParkour == action, $"read {action} near {position}");
            SetKeys(Key.Space);
            yield return WaitFor(() => _movement.IsVaulting, $"start {action}");
            SetKeys();
            yield return WaitFor(() => !_movement.IsVaulting && _player.transform.position.z > minZ
                && _player.transform.position.y > minY, $"finish {action} past z={minZ} at y>{minY}");
        }
    }
}
#endif
