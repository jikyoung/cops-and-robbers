#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CopsAndRobbers.Phase0
{
    public sealed class CoreRoundProbe : MonoBehaviour
    {
        [Serializable]
        private sealed class Message
        {
            public string action;
            public Vector3 position;
            public Vector3 look;
            [NonSerialized] public RoundStatus status;
            public int captures;
            public bool detained;
            public bool blocked;
            public ulong holder;
            public PoliceState police;
            public byte neighborhoodProfile;
            public bool sawRise, sawLand;
            public float officerHeight;
        }

        private const string Channel = "core-round-probe";
        private NetworkManager _network;
        private CoreRound _round;
        private PoliceNpc _police;
        private PickupItem _item;
        private PlayerCaptureState _local;
        private Keyboard _keyboard;
        private ulong _peer;
        private Message _report;
        private bool _sawRise, _sawLand;
        private float _officerHeight;

        private void LateUpdate()
        {
            if (!MovementWorldFoundation.CoreFun || _network == null || _network.IsServer || _police == null) return;
            var pose = _police.TraversalPose.Value;
            _sawRise |= pose == PlaygroundAirPose.Rise || pose == PlaygroundAirPose.Grip;
            _sawLand |= _sawRise && pose == PlaygroundAirPose.Land;
            if (_sawRise) _officerHeight = Mathf.Max(_officerHeight, _police.transform.position.y);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-round-test") >= 0)
                new GameObject("Core round integration probe").AddComponent<CoreRoundProbe>();
        }

        private IEnumerator Start()
        {
            _network = NetworkManager.Singleton;
            yield return WaitFor(() =>
            {
                _round = CoreRound.Current;
                _police = FindFirstObjectByType<PoliceNpc>();
                _item = FindFirstObjectByType<PickupItem>();
                return _round != null && _police != null && _police.IsSpawned && _item != null && _item.IsSpawned &&
                    _network.LocalClient?.PlayerObject != null;
            }, "round/network startup", 22);
            _local = _network.LocalClient.PlayerObject.GetComponent<PlayerCaptureState>();
            _keyboard = LocalNetworkProbe.PairTestInput(_local.NetworkObject);
            _network.CustomMessagingManager.RegisterNamedMessageHandler(Channel, Receive);
            if (!_network.IsServer) yield break;
            PlayerCaptureState peer = null;
            yield return WaitFor(() =>
            {
                foreach (var client in _network.ConnectedClientsList)
                {
                    if (client.ClientId == _network.LocalClientId || client.PlayerObject == null ||
                        !client.PlayerObject.IsSpawned) continue;
                    if (!client.PlayerObject.TryGetComponent(out peer)) continue;
                    _peer = client.ClientId;
                    return true;
                }
                return false;
            }, "second player's spawned character", 45);
            if (peer == null) yield break;
            yield return new WaitForSeconds(0.65f);
            if (NeighborhoodExperience.Current != null) yield return RunNeighborhoodRound(peer);
            else yield return RunRounds(peer);
        }

        private void Receive(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out string json);
            var message = JsonUtility.FromJson<Message>(json);
            reader.ReadNetworkSerializable(out message.status);
            if (_network.IsServer)
            {
                if (sender == _peer && message.action == "report") _report = message;
                return;
            }
            if (sender != NetworkManager.ServerClientId) return;
            switch (message.action)
            {
                case "place": PlaceLocal(message.position, message.look); break;
                case "interact": SetKeys(Key.E); break;
                case "walk": SetKeys(Key.W); break;
                case "sprint": SetKeys(Key.W, Key.LeftShift); break;
                case "slide": SetKeys(Key.W, Key.LeftShift, Key.C); break;
                case "jump-forward": SetKeys(Key.W, Key.Space); break;
                case "release": SetKeys(); break;
                case "quit": Application.Quit(0); break;
                case "report":
                    Send(new Message
                    {
                        action = "report", status = _round.Status.Value, detained = _local.Detained.Value,
                        captures = _local.CaptureCount.Value, position = _local.transform.position,
                        blocked = _local.GetComponent<PlayerMovement>().InputBlocked && _local.GetComponent<PlayerInteraction>().InputBlocked,
                        sawRise = _sawRise, sawLand = _sawLand, officerHeight = _officerHeight,
                        holder = _item.HeldBy.Value, police = _police.State.Value, neighborhoodProfile = _round.NeighborhoodProfile.Value
                    });
                    break;
            }
        }

        private void Send(Message message)
        {
            using var writer = new FastBufferWriter(1024, Allocator.Temp);
            writer.WriteValueSafe(JsonUtility.ToJson(message));
            // Use the same binary serializer as the NetworkVariable for exact server deadlines.
            writer.WriteNetworkSerializable(message.status);
            _network.CustomMessagingManager.SendNamedMessage(Channel, _network.IsServer ? _peer : NetworkManager.ServerClientId, writer);
        }

        private IEnumerator Report()
        {
            _report = null;
            Send(new Message { action = "report" });
            yield return WaitFor(() => _report != null, "peer status report", 3);
        }

        private void SetKeys(params Key[] keys) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));

        private void PlaceLocal(Vector3 position, Vector3 look)
        {
            var movement = _local.GetComponent<PlayerMovement>();
            movement.ResetAfterRoundPlacement();
            var controller = _local.GetComponent<CharacterController>();
            controller.enabled = false;
            _local.transform.position = position;
            controller.enabled = true;
            movement.LookAtPointForProbe(look);
            Physics.SyncTransforms();
        }

        private IEnumerator EnterRound()
        {
            SetKeys(Key.Enter);
            yield return new WaitForSeconds(0.12f);
            SetKeys();
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Preparation, "Enter starts preparation");
        }

        private IEnumerator WaitFor(Func<bool> condition, string name, float seconds = 7)
        {
            float timeout = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < timeout) yield return null;
            Require(condition(), name);
        }

        private static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("ROUND_CASE FAIL " + name);
        }

        private IEnumerator RunNeighborhoodRound(PlayerCaptureState peer)
        {
            var arena = ChaseArena.Instance;
            var agent = _police.GetComponent<NavMeshAgent>();
            Require(_round.Status.Value.Phase == RoundPhase.Lobby, "Neighborhood begins at Lobby");
            yield return EnterRound();
            yield return Report();
            Require(_report.status.Phase == RoundPhase.Preparation && _report.status.Active == 2 &&
                _report.police == PoliceState.Waiting && _report.neighborhoodProfile == _round.NeighborhoodProfile.Value,
                "owner and host agree on preparation, officer dispatch and the movement profile");
            Debug.Log("ROUND_CASE PASS Neighborhood preparation and config replicate");
            Vector3 approach = new Vector3(29, 3.4f, -17.4f);
            Send(new Message { action = "place", position = approach, look = new Vector3(29, 5.8f, -3) });
            yield return WaitFor(() => Vector3.Distance(peer.transform.position, approach) < 0.55f, "remote owner begins at high ledge");
            Send(new Message { action = "walk" });
            yield return WaitFor(() => peer.transform.position.z >= -15.4f, "owner walks into ledge reach before jumping");
            Send(new Message { action = "jump-forward" });
            yield return WaitFor(() => peer.transform.position.y > 7.4f && peer.transform.position.z > -10.15f,
                "the remote owner clears the far face of the ledge");
            Send(new Message { action = "release" });
            yield return new WaitForSeconds(0.45f);
            yield return Report();
            Require(_report.position.y > 7.4f && _report.position.z > -10.15f &&
                Vector3.Distance(_report.position, peer.transform.position) < 0.65f,
                $"both peers see the ledge landing: owner={_report.position:F2}, host={peer.transform.position:F2}");
            Debug.Log("ROUND_CASE PASS Neighborhood remote mantle and landing");

            yield return WaitFor(() => _round.IsHuntOpen, "server changes to Hunt");
            PlaceLocal(arena.RescuePosition(-1), arena.RescuePosition(1));
            bool vertical = MovementWorldFoundation.CoreFun && MovementPlayground.HasArgument("-core-fun-net");
            Vector3 captureAt = vertical ? new Vector3(29, 12.8f, -4.5f) : new Vector3(0, 3.4f, -51);
            Send(new Message { action = "place", position = captureAt, look = captureAt + Vector3.forward });
            yield return WaitFor(() => Vector3.Distance(peer.transform.position, captureAt) < 0.45f, "peer moves into the exposed road");
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Require(NavMesh.SamplePosition(vertical ? new Vector3(29, 0, -23) : captureAt - Vector3.up * 3.4f + Vector3.back * 4.4f, out var mark, 1f, filter) &&
                agent.Warp(mark.position), "officer can reach the road");
            agent.ResetPath();
            agent.isStopped = false;
            _police.transform.forward = Vector3.forward;
            yield return WaitFor(() => peer.Detained.Value, "officer physically arrests runner", vertical ? 14 : 7);
            yield return new WaitForSeconds(0.30f);
            yield return Report();
            Require(_report.detained && _report.blocked && _report.status.Equals(_round.Status.Value) &&
                _report.status.Detained == 1 && Vector3.Distance(arena.JailPosition(1), _report.position) < 0.55f,
                "the client and server see the same detention and jail position");
            if (vertical)
            {
                Require(_police.Climbs >= 2 && _report.sawRise && _report.sawLand && _report.officerHeight > 9f,
                    "remote peer sees actual officer trajectory, traversal and landing poses");
                Debug.Log($"CORE_FUN_NET climbs={_police.Climbs} peerPeak={_report.officerHeight:F2} peerRise={_report.sawRise} peerLand={_report.sawLand}");
            }
            Debug.Log("ROUND_CASE PASS Neighborhood real grab, jail and blocked controls replicate");

            foreach (int side in new[] { -1, 1 })
            {
                var path = new NavMeshPath();
                Vector3 pad = arena.RescuePosition(side) - Vector3.up * 3.4f;
                Require(NavMesh.CalculatePath(agent.transform.position, pad, filter, path) &&
                    path.status == NavMeshPathStatus.PathComplete, $"jail approach {side} remains reachable");
            }
            SetKeys(Key.E);
            yield return WaitFor(() => !peer.Detained.Value, "holding E rescues the teammate");
            SetKeys();
            yield return new WaitForSeconds(0.2f);
            yield return Report();
            Require(!_report.detained && !_report.blocked && _report.status.Equals(_round.Status.Value) && _report.status.Active == 2 &&
                Vector3.Distance(arena.ReleasePosition(-1), _report.position) < 0.55f && !peer.TryCapture(),
                "rescue, owner position and initial immunity replicate");
            Debug.Log("ROUND_CASE PASS Neighborhood two jail paths, timed rescue and protection");
            yield return WaitFor(() => peer.CanBeCaught, "rescue immunity expires", 4);
            Require(_local.TryCapture() && peer.TryCapture() && _round.Status.Value.Winner == RoundWinner.Police,
                "last server capture concludes the round");
            float replicationDeadline = Time.realtimeSinceStartup + 3f;
            do
            {
                // Query after a network tick so a report cannot overtake the server's result update.
                yield return new WaitForSeconds(0.15f);
                yield return Report();
            }
            while (!_report.status.Equals(_round.Status.Value) && Time.realtimeSinceStartup < replicationDeadline);
            Require(_report.status.Equals(_round.Status.Value), "the final result replicates");
            Debug.Log("ROUND_CASE PASS Neighborhood final winner replicates");
            Send(new Message { action = "quit" });
            Debug.Log("ROUND_SUITE PASS Neighborhood two-process round");
            Application.Quit();
        }

        private IEnumerator RunRounds(PlayerCaptureState peer)
        {
            var arena = ChaseArena.Instance;
            var agent = _police.GetComponent<NavMeshAgent>();
            bool boramae = FindFirstObjectByType<BoramaeAppearance>() != null;
            bool market = CoreExperienceCourse.Current != null;
            Require(_round.Status.Value.Phase == RoundPhase.Lobby && _police.State.Value == PoliceState.Waiting, "host starts in lobby with police at post");
            yield return EnterRound();
            double prepEnd = _round.Status.Value.EndsAt;
            var post = _police.transform.position;
            var start = _local.transform.position;
            SetKeys(Key.W);
            yield return new WaitForSeconds(0.30f);
            SetKeys();
            yield return Report();
            Require(_report.status.Phase == RoundPhase.Preparation && _report.status.Active == 2 && !_report.blocked
                && _report.police == PoliceState.Waiting && Vector3.Distance(post, _police.transform.position) < 0.1f
                && Vector3.Distance(start, _local.transform.position) > 1
                && !_local.TryCapture() && !peer.TryCapture(),
                $"preparation replication: phase={_report.status.Phase} active={_report.status.Active} blocked={_report.blocked} police={_report.police}");
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt, "Hunt starts from server clock");
            Require(_round.Status.Value.EndsAt > prepEnd && _round.Status.Value.Winner == RoundWinner.None, "Hunt has its own deadline");
            yield return WaitFor(() => _police.State.Value != PoliceState.Waiting, "police activates in Hunt");
            yield return new WaitForSeconds(0.15f);
            yield return Report();
            var hostStatus = _round.Status.Value;
            var peerStatus = _report.status;
            Require(peerStatus.Equals(hostStatus),
                $"hunt deadline and counts match: host={hostStatus.Phase}/{hostStatus.EndsAt:R}/{hostStatus.Active}/{hostStatus.Detained}, " +
                $"client={peerStatus.Phase}/{peerStatus.EndsAt:R}/{peerStatus.Active}/{peerStatus.Detained}");
            Debug.Log("ROUND_CASE PASS Lobby, Preparation, no police deployment/capture, separate Hunt timer and replication");

            Vector3 sightPost = market ? new Vector3(7, 0, -24) : boramae ? new Vector3(-55, 0, 34) : new Vector3(6, 0, 0);
            Vector3 exposed = market ? new Vector3(15.7f, 3.4f, -21) : boramae ? new Vector3(-52, 3.4f, 24) : new Vector3(6, 3.4f, -12);
            Vector3 covered = market ? new Vector3(15.7f, 3.4f, -10f) : boramae ? new Vector3(-37, 3.4f, 24) : new Vector3(-6, 3.4f, 0);
            Require(agent.Warp(sightPost), "place police for sight check");
            agent.ResetPath();
            agent.isStopped = true;
            _police.transform.forward = market ? new Vector3(8, 0, 5).normalized : Vector3.back;
            PlaceLocal(exposed, sightPost + Vector3.up * 5.8f);
            yield return WaitFor(() => _police.State.Value == PoliceState.Found, "police signals first sight");
            yield return WaitFor(() => _police.State.Value == PoliceState.Chase, "police starts pursuit");
            PlaceLocal(covered, sightPost + Vector3.up * 5.8f);
            yield return WaitFor(() => _police.State.Value == PoliceState.Search, "wall causes search");
            yield return new WaitForSeconds(0.15f);
            yield return Report();
            Require(_report.police == PoliceState.Search, $"client sees search, reported {_report.police}");
            yield return WaitFor(() => _police.State.Value == PoliceState.Released, "search expires and releases");
            yield return WaitFor(() => _police.State.Value == PoliceState.Patrol, "police returns to patrol");
            Debug.Log("ROUND_CASE PASS police Patrol, Found, Chase, Search, Released and return to Patrol");

            if (boramae)
            {
                Vector3 at = new Vector3(-8, 3.4f, 19.1f);
                Send(new Message { action = "place", position = at, look = new Vector3(-8, 7.5f, 16) });
                yield return WaitFor(() => Vector3.Distance(at, peer.transform.position) < 0.3f, "owner reaches the high-wall approach");
                Send(new Message { action = "jump-forward" });
                yield return WaitFor(() => peer.transform.position.y > 11.25f && peer.transform.position.z < 14.4f,
                    "owner high-wall mantle replicates to the host");
                Send(new Message { action = "release" });
                yield return new WaitForSeconds(0.45f);
                yield return Report();
                Require(!_report.detained && _report.position.y > 11.25f && _report.position.z < 14.4f &&
                    Vector3.Distance(_report.position, peer.transform.position) < 0.45f, "both peers agree on the high-wall landing");
                Debug.Log("ROUND_CASE PASS remote owner jumps and mantles the high wall with matching host position");
                if (_round.ExperienceMovement.Value)
                {
                    Vector3 approach = new Vector3(-54, 3.4f, 50);
                    Send(new Message { action = "place", position = approach, look = approach + new Vector3(20, 2.5f, 0) });
                    yield return WaitFor(() => Vector3.Distance(approach, peer.transform.position) < 0.45f, "owner reaches the low beam");
                    Send(new Message { action = "sprint" });
                    yield return WaitFor(() => peer.transform.position.x >= -43.7f, "owner sprints toward the low beam");
                    Send(new Message { action = "slide" });
                    var bridge = peer.GetComponent<PlayerNetworkBridge>();
                    var peerMovement = peer.GetComponent<PlayerMovement>();
                    yield return WaitFor(() => bridge.SlideLow.Value && peerMovement.IsLow, "host sees the low slide capsule");
                    Require(peer.CanBeCaught, "slide posture does not change capture eligibility");
                    yield return WaitFor(() => !bridge.SlideLow.Value && peer.transform.position.x > -30f, "host sees the slide clear the beam and returns to standing");
                    Send(new Message { action = "release" });
                    yield return new WaitForSeconds(0.35f);
                    yield return Report();
                    Require(Vector3.Distance(_report.position, peer.transform.position) < 0.65f && !peerMovement.IsLow,
                        "both peers agree on the slide exit position and standing posture");
                    Debug.Log("ROUND_CASE PASS owner slide, low capsule, clearance, and standing state replicate");
                }
            }

            PlaceLocal(market ? new Vector3(-18, 3.4f, -10) : boramae ? new Vector3(-43, 3.4f, -24) : new Vector3(-24, 3.4f, -20), Vector3.zero);
            var itemBody = _item.GetComponent<Rigidbody>();
            Vector3 grabTarget = market ? new Vector3(25, 3.4f, 8) : boramae ? new Vector3(23, 3.4f, 39) : new Vector3(6, 3.4f, -12);
            itemBody.position = grabTarget - Vector3.up * 2.8f + Vector3.forward * 3.5f;
            itemBody.linearVelocity = itemBody.angularVelocity = Vector3.zero;
            Send(new Message { action = "place", position = grabTarget, look = itemBody.position });
            yield return new WaitForSeconds(0.5f);
            Send(new Message { action = "interact" });
            yield return WaitFor(() => _item.HeldBy.Value == _peer, "peer picks up item");
            Send(new Message { action = "release" });
            Require(agent.Warp(grabTarget - Vector3.up * 3.4f + Vector3.forward * 4), "police starts within grab distance");
            _police.transform.forward = Vector3.back;
            agent.isStopped = false;
            yield return WaitFor(() => peer.Detained.Value, "actual police grab detains peer");
            Require(_round.Status.Value.Active == 1 && _round.Status.Value.Detained == 1 && _item.HeldBy.Value == ulong.MaxValue,
                "capture drops item and updates roster atomically");
            yield return new WaitForSeconds(0.55f);
            Send(new Message { action = "walk" });
            yield return new WaitForSeconds(0.25f);
            Send(new Message { action = "release" });
            yield return Report();
            Vector3 jail = arena.JailPosition(1);
            Require(_report.detained && _report.captures == 1 && _report.blocked && Vector3.Distance(jail, _report.position) < 0.5f &&
                Vector3.Distance(jail, peer.transform.position) < 0.5f && _report.holder == ulong.MaxValue, "both peers see jail transfer and blocked input");
            Debug.Log("ROUND_CASE PASS real grab, item drop, owner teleport, detention and blocked movement/interaction");

            Require(agent.Warp(market ? new Vector3(-18, 0, -14) : boramae ? new Vector3(-48, 0, 37) : new Vector3(19, 0, -20)), "move police away for rescue fixture");
            agent.isStopped = true;
            _local.RequestRescueRpc(true);
            Require(_local.RescueEndsAt.Value == 0, "rescue is rejected away from jail");
            var route = new NavMeshPath();
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 marker = arena.RescuePosition(side) - Vector3.up * 3.4f;
                var approach = market ? new Vector3(22, 0, -9) : boramae ? new Vector3(10, 0, 8) : new Vector3(-25, 0, 8);
                Require(NavMesh.CalculatePath(approach, marker, NavMesh.AllAreas, route) &&
                    route.status == NavMeshPathStatus.PathComplete, $"jail approach {side} connects to map");
            }

            var approachPad = arena.RescuePosition(1);
            PlaceLocal(approachPad + Vector3.right * 6.8f, approachPad + Vector3.up * 2.4f);
            var movement = _local.GetComponent<PlayerMovement>();
            if (market)
            {
                SetKeys(Key.W, Key.Space);
                yield return WaitFor(() => _local.transform.position.x < approachPad.x + 1.2f,
                    "running jump crosses the east rescue fence");
                SetKeys();
                PlaceLocal(approachPad, arena.RescuePosition(-1));
            }
            else
            {
                yield return WaitFor(() => movement.AvailableParkour == VaultObstacle.MoveKind.Vault, "jail approach allows vault");
                SetKeys(Key.Space);
                yield return new WaitForSeconds(0.15f);
                SetKeys();
                yield return WaitFor(() => !movement.IsVaulting && arena.RescueSide(_local.transform.position) == 1, "vault joins east rescue approach");
            }
            Debug.Log("ROUND_CASE PASS both jail approaches are connected and east fence can be crossed");

            SetKeys(Key.E);
            yield return WaitFor(() => _local.RescueEndsAt.Value > 0, "holding E starts rescue");
            SetKeys();
            yield return WaitFor(() => _local.RescueEndsAt.Value == 0, "letting go cancels rescue");
            Require(peer.Detained.Value, "short hold does not release prisoner");
            yield return null;
            SetKeys(Key.E);
            yield return WaitFor(() => _local.RescueEndsAt.Value > 0, "rescuer starts another attempt");
            var westPad = arena.RescuePosition(-1);
            PlaceLocal(westPad + Vector3.back * 5, Vector3.zero);
            yield return WaitFor(() => _local.RescueEndsAt.Value == 0, "leaving the interaction area cancels");
            SetKeys();
            Debug.Log("ROUND_CASE PASS releasing E, leaving range and off-pad requests do not rescue");

            PlaceLocal(westPad, arena.RescuePosition(1));
            yield return null;
            SetKeys(Key.E);
            yield return WaitFor(() => !peer.Detained.Value, "holding E releases teammate");
            SetKeys();
            yield return new WaitForSeconds(0.2f);
            yield return Report();
            Require(_round.Status.Value.Active == 2 && !_report.detained && !_report.blocked &&
                Vector3.Distance(arena.ReleasePosition(-1), _report.position) < 0.5f && !peer.TryCapture(),
                "release location, input unblock and protection are authoritative");
            yield return WaitFor(() => peer.CanBeCaught, "rescue protection ends after three seconds", 4);
            Debug.Log("ROUND_CASE PASS 1.2-second rescue, peer release and re-capture protection");

            Vector3 eastPad = arena.RescuePosition(1);
            Send(new Message { action = "place", position = eastPad, look = eastPad + Vector3.back * 4 });
            yield return new WaitForSeconds(0.35f);
            Vector3 nearJail = eastPad - Vector3.up * 3.4f + Vector3.back * 4;
            Require(agent.Warp(nearJail), "place police near jail for anti-camping check");
            _police.transform.forward = Vector3.forward;
            agent.isStopped = false;
            yield return WaitFor(() => peer.Detained.Value, "police can arrest near jail");
            yield return WaitFor(() => _police.State.Value == PoliceState.Released, "police disengages after a capture near jail");
            Vector3 disengagePosition = _police.transform.position;
            yield return new WaitForSeconds(0.65f);
            Require(_police.TargetClientId.Value == ulong.MaxValue && Vector3.Distance(disengagePosition, _police.transform.position) > 1.2f,
                "police starts walking away rather than staying at the jail approach");
            Debug.Log("ROUND_CASE PASS police leaves the jail approach after a nearby capture");

            SetKeys(Key.E);
            yield return WaitFor(() => _local.RescueEndsAt.Value > 0, "rescue pending before last capture");
            double ready = _local.RescueEndsAt.Value;
            Require(ready < _round.Status.Value.EndsAt, "rescue is ready strictly before Hunt deadline");
            Require(_round.ResolveBoundaryForProbe(_local, ready) && peer.Detained.Value &&
                _round.Status.Value.Winner == RoundWinner.Police, "last capture wins over same-time rescue before deadline");
            SetKeys();
            yield return new WaitForSeconds(0.25f);
            yield return Report();
            Require(_report.status.Equals(_round.Status.Value) && _report.status.Detained == 2 &&
                !_round.ResolveBoundaryForProbe(_local, ready + 1) && _round.Status.Value.Winner == RoundWinner.Police, "one final server result replicates");
            Debug.Log("ROUND_CASE PASS last capture takes precedence over same-time rescue before deadline; Police result is final");

            yield return EnterRound();
            yield return new WaitForSeconds(0.25f);
            yield return Report();
            Require(_round.Status.Value.Active == 2 && _round.Status.Value.Detained == 0 && _round.Status.Value.Winner == RoundWinner.None &&
                _local.CaptureCount.Value == 0 && _report.captures == 0 && !_report.blocked && !_report.detained &&
                Vector3.Distance(_item.transform.position, arena.RoundItemStart) < 0.6f, "restart resets players, hold, result and item");
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt, "second round Hunt");
            Require(peer.TryCapture(), "prepare exact deadline tie");
            PlaceLocal(arena.RescuePosition(1), westPad);
            yield return null;
            SetKeys(Key.E);
            yield return WaitFor(() => _local.RescueEndsAt.Value > 0, "rescue valid before exact deadline");
            double deadline = _round.Status.Value.EndsAt;
            Require(!_round.ResolveBoundaryForProbe(_local, deadline) && peer.Detained.Value &&
                _round.Status.Value.Active == 1 && _round.Status.Value.Winner == RoundWinner.Thieves,
                "exact deadline prevents both capture and ready rescue");
            SetKeys();
            Debug.Log("ROUND_CASE PASS restart clears old state and deadline wins over capture and rescue at equality");

            yield return EnterRound();
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt, "third round Hunt");
            Require(_local.TryCapture() && _round.Status.Value.Active == 1, "host jailed while peer remains active");
            Send(new Message { action = "quit" });
            yield return WaitFor(() => _round.Status.Value.Winner == RoundWinner.Police, "disconnect removes last active player");
            Require(_round.Status.Value.Detained == 1 && _round.Status.Value.Active == 0, "disconnected player is not counted");
            Debug.Log("ROUND_CASE PASS disconnected active player does not count as survivor");

            yield return EnterRound();
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt, "solo Hunt");
            Require(_round.Status.Value.Active == 1 && _local.TryCapture() && _round.Status.Value.Winner == RoundWinner.Police,
                "solo capture ends the round immediately");
            _round.SetHuntDurationForProbe(1);
            yield return EnterRound();
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt, "solo restart Hunt");
            yield return WaitFor(() => _round.Status.Value.Winner == RoundWinner.Thieves, "natural deadline completes solo survival", 4);
            Require(_round.Status.Value.Active == 1 && _round.Status.Value.Detained == 0,
                "solo survivor wins from actual server clock");
            Debug.Log("ROUND_CASE PASS solo capture, immediate restart and natural timed survival");
            Debug.Log("ROUND_SUITE PASS two-process round and solo restart");
        }
    }
}
#endif
