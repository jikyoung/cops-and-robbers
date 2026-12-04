#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using Unity.AI.Navigation;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class PursuitProbe : MonoBehaviour
    {
        private CoreRound _round;
        private PoliceNpc _police;
        private NavMeshAgent _agent;
        private PlayerCaptureState _player;
        private PlayerMovement _movement;
        private Keyboard _keyboard;
        private string _captureDirectory;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-pursuit-test") >= 0 || Array.IndexOf(args, "-neighborhood-test") >= 0 ||
                Array.IndexOf(args, "-ramp-test") >= 0 || Array.IndexOf(args, "-doran-test") >= 0 ||
                Array.IndexOf(args, "-b01-test") >= 0 || Array.IndexOf(args, "-b01-tour") >= 0 ||
                Array.IndexOf(args, "-experience-test") >= 0)
                new GameObject("Neighborhood pursuit probe").AddComponent<PursuitProbe>();
        }

        private IEnumerator Start()
        {
            var network = NetworkManager.Singleton;
            yield return WaitFor(() =>
            {
                _round = CoreRound.Current;
                _police = FindFirstObjectByType<PoliceNpc>();
                return _round != null && _police != null && _police.IsSpawned && network.LocalClient?.PlayerObject != null;
            }, "host starts", 25);
            if (!network.IsServer) yield break;
            _agent = _police.GetComponent<NavMeshAgent>();
            _player = network.LocalClient.PlayerObject.GetComponent<PlayerCaptureState>();
            _movement = _player.GetComponent<PlayerMovement>();
            var args = Environment.GetCommandLineArgs();
            bool experience = Array.IndexOf(args, "-experience-test") >= 0;
            if (experience) InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _keyboard = LocalNetworkProbe.PairTestInput(_player.NetworkObject);
            if (experience)
            {
                int captures = Array.IndexOf(args, "-experience-captures");
                if (captures >= 0 && captures + 1 < args.Length) _captureDirectory = args[captures + 1];
                yield return RunPlayerExperience();
                yield break;
            }
            if (Array.IndexOf(args, "-b01-tour") >= 0)
            {
                yield return MeasureBoramaeTour();
                yield break;
            }
            if (Array.IndexOf(args, "-b01-test") >= 0)
            {
                int captureArgumentIndex = Array.IndexOf(args, "-b01-captures");
                if (captureArgumentIndex >= 0 && captureArgumentIndex + 1 < args.Length)
                    _captureDirectory = args[captureArgumentIndex + 1];
                yield return RunBoramaePark();
                yield break;
            }
            if (Array.IndexOf(args, "-ramp-test") >= 0)
            {
                yield return RunNeighborhoodRamps();
                yield break;
            }

            bool doran = Array.IndexOf(args, "-doran-test") >= 0;
            bool mainMap = Array.IndexOf(args, "-neighborhood-test") >= 0;
            string captureArgument = doran ? "-doran-captures" : mainMap ? "-neighborhood-captures" : "-pursuit-captures";
            int captureIndex = Array.IndexOf(args, captureArgument);
            if (captureIndex >= 0 && captureIndex + 1 < args.Length) _captureDirectory = args[captureIndex + 1];
            if (doran)
            {
                yield return RunDoranVillage();
                yield break;
            }
            if (mainMap)
            {
                yield return RunMainNeighborhood();
                yield break;
            }

            AuditPaths();
            yield return CheckTerraceRamp();

            yield return Prepare();
            Place(new Vector3(-22.3f, 3.4f, 7.4f), new Vector3(-37.5f, 4.2f, 16.5f));
            yield return new WaitForSeconds(0.3f);
            yield return Capture("neighborhood-playground.png");
            Place(new Vector3(15, 10.31f, 8), new Vector3(23, 5, 8));
            float roofWait = Time.time;
            yield return WaitFor(() => _player.Detained.Value, "undirected patrol exposes the stationary court rooftop", 25);
            Debug.Log($"PURSUIT_CASE PASS normal patrol caught stationary player on court top after {Time.time - roofWait:F2}s");

            yield return Prepare();
            Place(new Vector3(-12.7f, 3.4f, -29), new Vector3(-20, 6, -29));
            yield return WaitFor(() => _movement.AvailableParkour == VaultObstacle.MoveKind.Mantle, "clean crate front remains climbable");
            float climbStart = Time.time;
            SetKeys(Key.Space);
            yield return new WaitForSeconds(0.13f);
            SetKeys();
            yield return WaitFor(() => !_movement.IsVaulting && _player.transform.position.y > 9.8f, "player climbs crate");
            float climbDuration = Time.time - climbStart;
            yield return Hunt();
            PutOfficer(new Vector3(-18, 0, -15.8f), Vector3.back);
            _police.TargetClientId.Value = ulong.MaxValue;
            _movement.LookAtPointForProbe(new Vector3(-17.8f, 4.8f, -16f));
            float pursueStart = Time.time;
            Vector3 prior = _police.transform.position;
            float maxStep = 0;
            bool filmed = false;
            while (!_player.Detained.Value && Time.time - pursueStart < 12)
            {
                Vector3 current = _police.transform.position;
                maxStep = Mathf.Max(maxStep, Vector3.Distance(current, prior));
                prior = current;
                if (!filmed && current.y > 4)
                {
                    filmed = true;
                    if (!Application.isBatchMode && _captureDirectory != null)
                        ScreenCapture.CaptureScreenshot(Path.Combine(_captureDirectory, "neighborhood-rooftop-pursuit.png"));
                }
                yield return null;
            }
            Require(_player.Detained.Value && filmed && maxStep < 2.3f && Time.time - pursueStart > climbDuration + 0.3f,
                $"physical climb and slower police access: detained={_player.Detained.Value} climbed={filmed} maxStep={maxStep:F2}");
            Debug.Log($"PURSUIT_CASE PASS player mantle={climbDuration:F2}s; officer ramp and capture={Time.time - pursueStart:F2}s; maxFrameMove={maxStep:F2}m");

            yield return Prepare();
            yield return Hunt();
            PutOfficer(new Vector3(-17, 0, 1), Vector3.forward);
            Place(new Vector3(-17, 5.22f, 5.5f), new Vector3(-17, 4.8f, 1));
            yield return WaitFor(() => _player.Detained.Value, "low planter is within legal grab reach", 10);
            Debug.Log("PURSUIT_CASE PASS stationary low planter perch can be tagged from the reachable edge");

            yield return Prepare();
            yield return Hunt();
            PutOfficer(new Vector3(10, 0, 22), Vector3.back);
            Place(new Vector3(10, 3.4f, 5), new Vector3(10, 5.8f, -20));
            SetKeys(Key.W, Key.LeftShift);
            yield return new WaitForSeconds(0.65f);
            float gapBefore = _police.transform.position.z - _player.transform.position.z;
            yield return new WaitForSeconds(0.75f);
            float gapAfter = _police.transform.position.z - _player.transform.position.z;
            float speed = _agent.velocity.magnitude;
            SetKeys();
            Require(gapBefore - gapAfter > 1 && speed > 21, $"straight sprint closes at speed: {gapBefore:F2}->{gapAfter:F2}, speed={speed:F2}");
            Debug.Log($"PURSUIT_CASE PASS straight runner gap={gapBefore:F2}->{gapAfter:F2}m, police={speed:F2}m/s");

            yield return Prepare();
            yield return Hunt();
            PutOfficer(new Vector3(26, 0, -12), Vector3.forward);
            Place(new Vector3(26, 3.4f, 4), new Vector3(26, 5.8f, -12));
            float turnUntil = Time.time + 7;
            while (Time.time < turnUntil && _police.transform.position.z < -2)
                yield return null;
            Require(_police.transform.position.z >= -2 && Mathf.Abs(_police.transform.position.x - 26) > 8,
                $"police rounds housing rather than crossing curb: {_police.transform.position}");
            Debug.Log($"PURSUIT_CASE PASS live alley corner and curb detour xpos={_police.transform.position.x:F1}");

            yield return Prepare();
            yield return Hunt();
            PutOfficer(new Vector3(6, 0, -8), Vector3.back);
            Place(new Vector3(6, 3.4f, -12), new Vector3(6, 5.8f, -7));
            yield return WaitFor(() => _police.State.Value == PoliceState.Windup, "grab warning");
            yield return new WaitForSeconds(0.23f);
            SetKeys(Key.D, Key.LeftShift);
            yield return WaitFor(() => _police.State.Value == PoliceState.Miss || _player.Detained.Value, "lunge completes");
            SetKeys();
            Require(_player.Detained.Value, "a sidestep after the warning is too late to escape this nearby grab");
            Debug.Log("PURSUIT_CASE PASS close-range grab beats a 230ms sidestep from rest");

            yield return Prepare();
            yield return Hunt();
            PutOfficer(new Vector3(6, 0, 0), Vector3.back, stopped: true);
            Place(new Vector3(6, 3.4f, -12), new Vector3(6, 5.8f, 0));
            yield return WaitFor(() => _police.State.Value == PoliceState.Chase, "target is observed");
            Place(new Vector3(-6, 3.4f, 0), Vector3.right);
            yield return WaitFor(() => _police.State.Value == PoliceState.Search, "high wall breaks sight");
            Vector3 seenGoal = _agent.destination;
            Place(new Vector3(-12, 3.4f, 3), Vector3.right);
            yield return new WaitForSeconds(0.35f);
            Require(!_player.Detained.Value && Vector3.Distance(seenGoal, _agent.destination) < 0.5f,
                "moving behind a solid wall does not update police destination");
            yield return WaitFor(() => _police.State.Value == PoliceState.Released, "search eventually finishes");
            Debug.Log("PURSUIT_CASE PASS sight loss uses last observed footing and search releases without hidden tracking");
            Debug.Log("PURSUIT_SUITE PASS neighborhood routes, normal patrol, chase pressure and reactive grab");
        }

        private IEnumerator CheckTerraceRamp()
        {
            Vector3 sideA = new Vector3(-21, 0.6f, 14.8f);
            Vector3 sideB = new Vector3(-21, 0.6f, 19.2f);
            bool solid = Physics.Linecast(sideA, sideB, out var sideHit) && sideHit.collider.name == "Playground terrace ramp";
            bool blocksUnderpass = NavMesh.Raycast(sideA - Vector3.up * 0.6f, sideB - Vector3.up * 0.6f, out _, _agent.areaMask);

            const float lane = 18.02f;
            yield return Prepare();
            Place(new Vector3(-13.7f, 3.4f, lane), new Vector3(-38, 5.8f, lane));
            SetKeys(Key.W);
            float walkDeadline = Time.time + 3.4f;
            while (_player.transform.position.x > -28.2f && Time.time < walkDeadline)
                yield return null;
            SetKeys();
            Vector3 walkEnd = _player.transform.position;
            bool walked = !_movement.IsVaulting && walkEnd.x <= -28.2f && walkEnd.y > 9.9f;
            Debug.Log($"TERRACE_RAMP solid={solid} navBlocksUnderpass={blocksUnderpass} walkEnd={walkEnd:F3} walked={walked}");
            Require(solid && blocksUnderpass && walked, "terrace has a solid ramp and a walkable landing without Space");

            yield return Hunt();
            Place(new Vector3(-29.3f, 10.31f, 17), new Vector3(-18, 6.8f, 17));
            PutOfficer(new Vector3(-13.6f, 0, 17), Vector3.left);
            float highest = 0;
            float officerDeadline = Time.time + 9f;
            while (!_player.Detained.Value && Time.time < officerDeadline)
            {
                Vector3 foot = _police.transform.position;
                highest = Mathf.Max(highest, foot.y);
                if (foot.x < -17 && foot.x > -24 && Mathf.Abs(foot.z - 17) < 1.25f)
                {
                    var above = foot + Vector3.up * 1.4f;
                    Require(!Physics.CheckSphere(above, 0.16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
                        $"officer torso clears the ramp at {foot:F3}");
                }
                yield return null;
            }
            Require(highest > 6.5f && _player.Detained.Value, $"officer reaches terrace from the ramp before capture: y={highest:F2}");
            Debug.Log($"PURSUIT_CASE PASS terrace walking without Space; officer travels on solid ramp to y={highest:F2}");
        }

        private void AuditPaths()
        {
            var surface = ChaseArena.Instance.GetComponent<NavMeshSurface>();
            var district = GameObject.Find("Neighborhood chase");
            _agent.enabled = false;
            district.SetActive(false);
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            int baseline = CountPaths("baseline");
            district.SetActive(true);
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            _agent.enabled = true;
            int improved = CountPaths("improved");
            Require(baseline < ChaseArena.ElevatedPatrol.Length && improved == ChaseArena.ElevatedPatrol.Length,
                $"all elevated posts are reachable after changes: {baseline}->{improved}");
            Require(Physics.Linecast(new Vector3(-18, 10, -31), new Vector3(-18, 10, -37), out var border) &&
                border.collider.name == "Airborne boundary", "roof-to-map-edge jump hits the continuous boundary");
            Require(district.transform.Find("Playground lane finishes").GetComponentsInChildren<Collider>().Length == 0,
                "decorative additions do not change physics");
            Debug.Log($"PURSUIT_CASE PASS elevated complete paths {baseline}->{improved}; decoration and high perimeter verified");
        }

        private static int CountPaths(string label)
        {
            var route = new NavMeshPath();
            int paths = 0;
            foreach (Vector3 post in ChaseArena.ElevatedPatrol)
            {
                bool connected = NavMesh.SamplePosition(post, out var landing, 0.75f, NavMesh.AllAreas)
                    && NavMesh.CalculatePath(new Vector3(10, 0, 8), landing.position, NavMesh.AllAreas, route)
                    && route.status == NavMeshPathStatus.PathComplete;
                if (connected) paths++;
                Debug.Log($"PURSUIT_PATH {label} {post} complete={connected}");
            }
            return paths;
        }

        private IEnumerator Prepare()
        {
            SetKeys();
            if (_round.Status.Value.Phase == RoundPhase.Hunt)
                _round.ResolveBoundaryForProbe(_player, _round.Status.Value.EndsAt);
            Require(_round.Begin(), "start next round");
            yield return new WaitForSeconds(0.24f);
        }

        private IEnumerator Hunt()
        {
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt &&
                _police.State.Value != PoliceState.Waiting, "round starts hunt", 8);
        }

        private void PutOfficer(Vector3 at, Vector3 forward, bool stopped = false)
        {
            Require(NavMesh.SamplePosition(at, out var foot, 1.4f, _agent.areaMask) && _agent.Warp(foot.position), $"fixture police starts on ground at {at}");
            _agent.ResetPath();
            _police.transform.forward = forward;
            _agent.isStopped = stopped;
        }

        private void Place(Vector3 at, Vector3 look)
        {
            _movement.ResetAfterRoundPlacement();
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = at;
            controller.enabled = true;
            _movement.LookAtPointForProbe(look);
            Physics.SyncTransforms();
        }

        private IEnumerator Capture(string filename)
        {
            if (Application.isBatchMode || _captureDirectory == null) yield break;
            ScreenCapture.CaptureScreenshot(Path.Combine(_captureDirectory, filename));
            yield return new WaitForSeconds(0.2f);
        }

        private void SetKeys(params Key[] keys) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));

        private static IEnumerator WaitFor(Func<bool> ready, string name, float timeout = 6)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
            Require(ready(), name);
        }

        private static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("PURSUIT_CASE FAIL " + name);
        }
    }
}
#endif
