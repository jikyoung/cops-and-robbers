#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CopsAndRobbers.Phase0
{
    internal sealed class PvpPrototypeProbe : MonoBehaviour
    {
        private const string Channel = "pvp-playtest-probe";

        [Serializable]
        private sealed class Command
        {
            public string action;
            public Vector3 position;
            public Vector3 look;
            public RoundRole role;
            public RoundPhase phase;
            public RoundWinner winner;
            public bool detained;
            public bool blocked;
            public Vector2 move;
            public Vector2 lookDelta;
            public CharacterButton held;
            public CharacterButton pressed;
        }

        private sealed class ScriptedInput : ICharacterInputSource
        {
            private Command _command;

            public void Set(Command command) => _command = command;

            public CharacterInputFrame ReadFrame()
            {
                if (_command == null) return default;
                var frame = new CharacterInputFrame(_command.move, _command.lookDelta, _command.held, _command.pressed);
                _command.lookDelta = default;
                _command.pressed = 0;
                return frame;
            }
        }

        private int _expected;
        private NetworkManager _network;
        private CoreRound _round;
        private PlayerCaptureState _local;
        private PickupItem _item;
        private Keyboard _keyboard;
        private readonly ScriptedInput _scriptedInput = new ScriptedInput();
        private readonly Dictionary<ulong, Command> _reports = new Dictionary<ulong, Command>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-pvp-test");
            if (index < 0 || index + 1 == args.Length || !int.TryParse(args[index + 1], out int count) || count is not (2 or 4)) return;
            new GameObject("PvP integration probe").AddComponent<PvpPrototypeProbe>()._expected = count;
        }

        private IEnumerator Start()
        {
            yield return WaitFor(() => NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient &&
                NetworkManager.Singleton.LocalClient?.PlayerObject != null && CoreRound.Current != null &&
                (_item = FindFirstObjectByType<PickupItem>()) != null, "local player, item and round start", 25);
            _network = NetworkManager.Singleton;
            _round = CoreRound.Current;
            _local = _network.LocalClient.PlayerObject.GetComponent<PlayerCaptureState>();
            _keyboard = LocalNetworkProbe.PairTestInput(_local.NetworkObject);
            _network.CustomMessagingManager.RegisterNamedMessageHandler(Channel, Receive);
            if (!_network.IsServer) yield break;
            yield return WaitFor(() => _network.ConnectedClientsList.Count == _expected &&
                _network.ConnectedClientsList.All(client => client.PlayerObject != null), "all independent peers join", 30);
            yield return new WaitForSeconds(0.5f);
            yield return RunMatch();
            if (_expected == 4) Debug.Log("PVP_SUITE PASS 1v3");
            else Debug.Log("PVP_SUITE PASS 1v1");
            foreach (var client in _network.ConnectedClientsList)
                if (client.ClientId != _network.LocalClientId) Send(client.ClientId, new Command { action = "quit" });
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit(0);
        }

        private void Receive(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out string json);
            var command = JsonUtility.FromJson<Command>(json);
            if (_network.IsServer)
            {
                if (command.action == "report") _reports[sender] = command;
            }
            else if (sender == NetworkManager.ServerClientId) Perform(command);
        }

        private void Send(ulong id, Command command)
        {
            using var writer = new FastBufferWriter(1024, Allocator.Temp);
            writer.WriteValueSafe(JsonUtility.ToJson(command));
            _network.CustomMessagingManager.SendNamedMessage(Channel, id, writer);
        }

        private void Issue(PlayerCaptureState player, Command command)
        {
            if (player == _local) Perform(command);
            else Send(player.OwnerClientId, command);
        }

        private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));

        private void Perform(Command command)
        {
            switch (command.action)
            {
                case "role": _local.SelectRoleRpc(command.role); break;
                case "role-key":
                    Keys(command.role switch
                    {
                        RoundRole.Police => Key.Digit1,
                        RoundRole.Thief => Key.Digit2,
                        _ => Key.Digit0
                    });
                    break;
                case "input-script":
                    _scriptedInput.Set(command);
                    Require(_local.GetComponent<PlayerMovement>().TrySetInputSource(_scriptedInput), "owner installs scripted input");
                    break;
                case "input-human":
                    Require(_local.GetComponent<PlayerMovement>().TrySetInputSource(null), "owner restores human input");
                    break;
                case "place":
                    var controller = _local.GetComponent<CharacterController>();
                    var move = _local.GetComponent<PlayerMovement>();
                    move.ResetAfterRoundPlacement();
                    controller.enabled = false;
                    _local.transform.position = command.position;
                    move.LookAtPointForProbe(command.look);
                    _local.GetComponent<NetworkTransform>().Teleport(command.position, _local.transform.rotation, _local.transform.localScale);
                    controller.enabled = true;
                    Physics.SyncTransforms();
                    break;
                case "walk": Keys(Key.W, Key.LeftShift); break;
                case "interact": Keys(Key.E); break;
                case "aim-item": StartCoroutine(InteractWithAimedItem()); break;
                case "capture": Keys(Key.F); break;
                case "release": Keys(); break;
                case "grab-rpc": _local.RequestGrabRpc(); break;
                case "rescue-rpc": _local.RequestRescueRpc(true); break;
                case "item-rpc": _item.PickUpRpc(); break;
                case "quit": Application.Quit(0); break;
                case "report":
                    Send(NetworkManager.ServerClientId, new Command
                    {
                        action = "report", role = _local.Role.Value, position = _local.transform.position,
                        detained = _local.Detained.Value, blocked = _local.BlocksActions,
                        phase = _round.Status.Value.Phase, winner = _round.Status.Value.Winner
                    });
                    break;
            }
        }

        private IEnumerator RunMatch()
        {
            var players = _network.ConnectedClientsList.Select(client => client.PlayerObject.GetComponent<PlayerCaptureState>()).ToArray();
            // Exercise both owner configurations across the two match sizes.
            var officer = players[_expected == 2 ? 1 : 0];
            var thieves = players.Where(player => player != officer).ToArray();
            var victim = thieves[0];
            var remote = players.First(player => player != _local);
            Require(!remote.GetComponent<PlayerMovement>().TrySetInputSource(new ScriptedInput()),
                "input provider cannot be installed on a remote replica");
            Require(_round.IsPvp && FindFirstObjectByType<PoliceNpc>() == null && !_round.Begin(), "valid roles required and no NPC in PvP");
            Issue(officer, new Command { action = "role-key", role = RoundRole.Police });
            yield return WaitFor(() => officer.IsPlayerPolice, "officer role replicated");
            Issue(officer, new Command { action = "release" });
            Issue(victim, new Command { action = "role", role = RoundRole.Police });
            yield return new WaitForSeconds(0.22f);
            Require(victim.Role.Value == RoundRole.Unassigned && !_round.Begin(), "second officer rejected and thief required");
            foreach (var thief in thieves) Issue(thief, new Command { action = "role-key", role = RoundRole.Thief });
            yield return WaitFor(() => thieves.All(player => player.Role.Value == RoundRole.Thief), "thief roles replicated");
            foreach (var thief in thieves) Issue(thief, new Command { action = "release" });
            if (_expected == 4)
            {
                Issue(officer, new Command { action = "role", role = RoundRole.Thief });
                yield return new WaitForSeconds(0.22f);
                Require(officer.IsPlayerPolice, "fourth thief role rejected");
            }
            Require(_round.Begin() && _round.Status.Value.Active == _expected - 1, "only thieves count towards the round");
            yield return new WaitForSeconds(0.45f);
            Vector3 officerStart = officer.transform.position;
            Issue(officer, new Command { action = "walk" });
            Issue(officer, new Command { action = "grab-rpc" });
            yield return new WaitForSeconds(0.35f);
            Issue(officer, new Command { action = "release" });
            Require(Vector3.Distance(officer.transform.position, officerStart) < 0.4f && officer.GrabReadyAt.Value == 0,
                "officer is held and cannot grab during preparation");
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Hunt, "server begins hunt", 22);
            Issue(victim, new Command { action = "role", role = RoundRole.Unassigned });
            yield return new WaitForSeconds(0.25f);
            Require(victim.Role.Value == RoundRole.Thief, "role changes rejected during hunt");
            Debug.Log("PVP_CASE PASS role capacities, preparation lock, late role changes and human-only roster");

            if (_expected == 4) yield return CheckRoutes(thieves[1]);
            yield return Place(officer, new Vector3(90.65f, 3.4f, -16), Vector3.right);
            yield return Place(victim, new Vector3(95.35f, 3.4f, -16), Vector3.left);
            yield return new WaitForSeconds(0.22f);
            Physics.SyncTransforms();
            float wallDistance = Vector3.Distance(victim.transform.position, officer.transform.position);
            bool canSeeThroughWall = PvpArena.HasSight(officer, victim);
            Require(wallDistance < 5.4f && !canSeeThroughWall,
                $"protected opposite faces: distance={wallDistance:F2} sight={canSeeThroughWall} officer={officer.transform.position:F2} target={victim.transform.position:F2}");
            yield return PressGrab(officer);
            Require(!victim.Detained.Value, "server rejects grab through wall");
            Issue(victim, new Command { action = "grab-rpc" });
            yield return new WaitForSeconds(0.25f);
            Require(victim.GrabReadyAt.Value == 0 && !officer.Detained.Value, "thief grab RPC is rejected");
            Debug.Log("PVP_CASE PASS occluded grab and thief grab denied by server");

            yield return Place(officer, new Vector3(56, 3.4f, 39), Vector3.right);
            yield return WalkTo(officer, new Vector3(60, 3.4f, 39), Vector3.right, 4);
            var itemApproach = new Vector3(12, 3.4f, 42);
            yield return Place(officer, itemApproach, Vector3.right);
            var itemBody = _item.GetComponent<Rigidbody>();
            bool gravity = itemBody.useGravity;
            itemBody.useGravity = false;
            _item.ResetForRound(new Vector3(19, 5.82f, 42));
            yield return WaitFor(() => CanReachItem(officer), "police attempts a reachable item");
            Issue(officer, new Command { action = "item-rpc" });
            yield return new WaitForSeconds(0.25f);
            Require(_item.HeldBy.Value == ulong.MaxValue && !officer.CanUseItems && victim.CanUseItems,
                "item permission is specific to thieves");
            yield return Place(officer, new Vector3(12, 3.4f, 54), Vector3.forward);
            yield return new WaitForSeconds(0.45f);
            yield return Place(victim, itemApproach, Vector3.right);
            float aimedSince = Time.realtimeSinceStartup;
            yield return WaitFor(() =>
            {
                if (!CanReachItem(victim))
                {
                    aimedSince = Time.realtimeSinceStartup;
                    return false;
                }
                return Time.realtimeSinceStartup - aimedSince >= 1.4f;
            }, "server ray stays on the item after the owner repositioning settles");
            Issue(victim, new Command { action = "aim-item" });
            yield return WaitFor(() => _item.HeldBy.Value == victim.OwnerClientId, "thief can pick up the same item with E");
            Issue(victim, new Command { action = "release" });
            itemBody.useGravity = gravity;
            yield return Place(officer, itemApproach - Vector3.right * 4, Vector3.right);
            yield return WaitFor(() => _network.ServerTime.Time >= officer.GrabReadyAt.Value, "grab recovery");
            Require(_item.HeldBy.Value == victim.OwnerClientId, "thief is still holding the item at capture");
            yield return PressGrab(officer);
            yield return WaitFor(() => victim.Detained.Value, "normal police F detains a visible thief");
            Require(victim.CaptureCount.Value == 1 && !officer.Detained.Value && _round.Status.Value.Detained == 1 &&
                _item.HeldBy.Value == ulong.MaxValue, "server confirms jail entry and drops the held item");
            yield return CheckRemote(victim, report => report.detained && report.blocked, "victim sees detention and blocked controls");
            Debug.Log("PVP_CASE PASS independent police movement, visible F grab, item role gate and replicated detention");

            if (_expected == 4)
            {
                var rescuer = thieves[1];
                Vector3 pad = ChaseArena.Instance.RescuePosition(-1);
                yield return Place(officer, pad, Vector3.forward);
                Issue(officer, new Command { action = "rescue-rpc" });
                yield return new WaitForSeconds(0.25f);
                Require(officer.RescueEndsAt.Value == 0 && victim.Detained.Value, "police rescue RPC rejected at valid jail pad");
                yield return Place(officer, pad + Vector3.forward * 16, Vector3.forward);
                yield return Place(rescuer, pad, Vector3.forward);
                SupplyInput(rescuer, held: CharacterButton.Interact, pressed: CharacterButton.Interact);
                yield return WaitFor(() => rescuer.RescueEndsAt.Value > 0, "thief starts rescue with E");
                yield return WaitFor(() => !victim.Detained.Value, "thief holds E to release teammate");
                Issue(rescuer, new Command { action = "input-human" });
                Require(!victim.CanBeCaught && _round.Status.Value.Active == 3, "released thief remains active and protected");
                yield return CheckRemote(victim, report => !report.detained && !report.blocked, "victim sees replicated rescue");
                Debug.Log("PVP_CASE PASS 1v3 officer rescue denied, thief alternative input rescues and protection replicates");

                yield return WaitFor(() => victim.CanBeCaught, "release protection ends", 5);
                for (int i = 0; i < thieves.Length; i++)
                {
                    var player = thieves[i];
                    if (player.Detained.Value) continue;
                    var front = new Vector3(39 + i * 21, 3.4f, 39);
                    yield return Place(officer, front, Vector3.right);
                    yield return Place(player, front + Vector3.right * 4, Vector3.left);
                    yield return WaitFor(() => _network.ServerTime.Time >= officer.GrabReadyAt.Value, "grab cooldown before next thief");
                    Require(PvpArena.HasSight(officer, player) && Vector3.Distance(officer.transform.position, player.transform.position) < 5.4f,
                        $"visible in-range grab fixture for thief {player.OwnerClientId}");
                    yield return PressGrab(officer);
                    yield return WaitFor(() => player.Detained.Value, "police detains next thief");
                }
            }

            Require(_round.Status.Value.Phase == RoundPhase.Result && _round.Status.Value.Winner == RoundWinner.Police, "all thieves caught: police win");
            yield return CheckRemote(officer, report => report.winner == RoundWinner.Police, "police win replicates to remote officer");
            if (_expected == 2) yield return CheckRoleSwap(officer, victim);
            _round.SetHuntDurationForProbe(1.5f);
            Require(_round.Begin(), "same roster can start another round");
            Require(thieves.All(player => !player.Detained.Value && player.CaptureCount.Value == 0) && officer.IsPlayerPolice,
                "restart clears custody and retains roles");
            yield return WaitFor(() => _round.Status.Value.Phase == RoundPhase.Result, "real shortened timer ends round", 22);
            Require(_round.Status.Value.Winner == RoundWinner.Thieves, "thieves win a completed survival timer");
            yield return CheckRemote(thieves[^1], report => report.winner == RoundWinner.Thieves, "survival win replicates");
            Debug.Log("PVP_CASE PASS police win, role-preserving restart and thief survival win");
            if (_expected == 2)
            {
                Require(_round.Begin(), "restart for officer disconnect fixture");
                Issue(officer, new Command { action = "quit" });
                yield return WaitFor(() => _network.ConnectedClientsList.Count == 1 &&
                    _round.Status.Value.Phase == RoundPhase.Result, "police departure concludes the round");
                Require(_round.Status.Value.Winner == RoundWinner.Thieves, "thieves win when police disconnects");
                Debug.Log("PVP_CASE PASS remote officer disconnect concludes the round");
            }
        }

        private IEnumerator CheckRoleSwap(PlayerCaptureState oldOfficer, PlayerCaptureState oldThief)
        {
            yield return SwapRoles(oldOfficer, oldThief);
            Require(_round.Begin() && _round.Officer == oldThief && _round.Status.Value.Active == 1 && !oldThief.Detained.Value,
                "restart assigns the new officer and clears prior custody");

            yield return new WaitForSeconds(0.3f);
            Vector3 policePost = oldThief.transform.position;
            SupplyInput(oldThief, move: Vector2.up, held: CharacterButton.Sprint, pressed: CharacterButton.Grab);
            yield return new WaitForSeconds(0.35f);
            SupplyInput(oldThief);
            Require(Vector3.Distance(oldThief.transform.position, policePost) < 0.4f && oldThief.GrabReadyAt.Value == 0,
                "alternate input cannot move or grab in police preparation");
            yield return WaitFor(() => _round.IsHuntOpen, "swapped round starts its hunt", 22);

            yield return Place(oldThief, new Vector3(8, 3.4f, 42), Vector3.forward);
            SupplyInput(oldThief, move: Vector2.up, lookDelta: new Vector2(900, 0), held: CharacterButton.Sprint);
            yield return WaitFor(() => Vector3.Dot(oldThief.transform.forward, Vector3.right) > 0.95f &&
                oldThief.transform.position.x > 12, "scripted view and movement use the player's motor");
            SupplyInput(oldThief);
            yield return new WaitForSeconds(0.25f);

            yield return Place(oldOfficer, new Vector3(21, 3.4f, 42), Vector3.left);
            yield return Place(oldThief, new Vector3(17, 3.4f, 42), Vector3.right);
            SupplyInput(oldOfficer, pressed: CharacterButton.Grab);
            yield return new WaitForSeconds(0.25f);
            Require(!oldThief.Detained.Value && oldOfficer.GrabReadyAt.Value == 0,
                "the former police cannot grab with scripted input as thief");
            SupplyInput(oldThief, pressed: CharacterButton.Grab);
            yield return WaitFor(() => oldOfficer.Detained.Value && _round.Status.Value.Winner == RoundWinner.Police,
                "the new police's scripted grab confirms a server capture");
            yield return CheckRemote(oldOfficer, report => report.detained && report.role == RoundRole.Thief,
                "new thief sees its switched role and replicated detention");
            Issue(oldOfficer, new Command { action = "input-human" });
            Issue(oldThief, new Command { action = "input-human" });
            Debug.Log("PVP_CASE PASS role swap, restart, alternate view and move, preparation lock and server-confirmed grab");
            yield return SwapRoles(oldThief, oldOfficer);
        }

        private IEnumerator SwapRoles(PlayerCaptureState officer, PlayerCaptureState thief)
        {
            Issue(officer, new Command { action = "role-key", role = RoundRole.Unassigned });
            Issue(thief, new Command { action = "role-key", role = RoundRole.Unassigned });
            yield return WaitFor(() => officer.Role.Value == RoundRole.Unassigned && thief.Role.Value == RoundRole.Unassigned,
                "both players release roles using 0 in the result screen");
            Issue(officer, new Command { action = "role-key", role = RoundRole.Thief });
            Issue(thief, new Command { action = "role-key", role = RoundRole.Police });
            yield return WaitFor(() => officer.Role.Value == RoundRole.Thief && thief.Role.Value == RoundRole.Police,
                "result-screen 1 and 2 exchange roles");
            Issue(officer, new Command { action = "release" });
            Issue(thief, new Command { action = "release" });
        }

        private void SupplyInput(PlayerCaptureState player, Vector2 move = default, Vector2 lookDelta = default,
            CharacterButton held = 0, CharacterButton pressed = 0)
            => Issue(player, new Command
            {
                action = "input-script", move = move, lookDelta = lookDelta, held = held, pressed = pressed
            });

        private IEnumerator CheckRoutes(PlayerCaptureState thief)
        {
            var floor = GameObject.Find("Box arena/Floor").GetComponent<BoxCollider>();
            Require(Mathf.Approximately(floor.bounds.size.x, 340) && Mathf.Approximately(floor.bounds.size.z, 280), "340x280 scene footprint");
            yield return Place(thief, new Vector3(-63, 3.4f, 39), Vector3.left);
            yield return WalkTo(thief, new Vector3(-104, 3.4f, 39), Vector3.left, 38);
            Require(PvpArena.ZoneAt(thief.transform.position) == "woods", "park exits into the woods on foot");
            yield return Place(thief, new Vector3(58, 3.4f, 39), Vector3.right);
            yield return WalkTo(thief, new Vector3(119, 3.4f, 39), Vector3.right, 59);
            Require(PvpArena.ZoneAt(thief.transform.position) == "alley", "park connects to the east alley");
            yield return Place(thief, new Vector3(121, 3.4f, 45), Vector3.right);
            yield return WalkTo(thief, new Vector3(161, 3.4f, 45), Vector3.right, 38);
            yield return Place(thief, new Vector3(120, 3.4f, 39), Vector3.back);
            yield return WalkTo(thief, new Vector3(120, 3.4f, -72), Vector3.back, 106);
            Require(PvpArena.ZoneAt(thief.transform.position) == "jail", "alley reaches the jail courtyard on foot");
            yield return Place(thief, new Vector3(-8, 3.4f, 19.1f), Vector3.back);
            SupplyInput(thief, move: Vector2.up, held: CharacterButton.Jump, pressed: CharacterButton.Jump);
            yield return WaitFor(() => thief.transform.position.y > 11.25f && thief.transform.position.z < 14.4f,
                "remote thief takes the deck shortcut");
            SupplyInput(thief);
            yield return CheckRemote(thief, report => report.position.y > 11.25f &&
                Vector3.Distance(report.position, thief.transform.position) < 0.6f,
                "remote owner and host agree on scripted parkour landing");
            Issue(thief, new Command { action = "input-human" });
            Debug.Log("PVP_CASE PASS walking connections and alternate jump/parkour landing replicated to host");
        }

        private IEnumerator Place(PlayerCaptureState player, Vector3 at, Vector3 forward)
        {
            Issue(player, new Command { action = "place", position = at, look = at + Vector3.up * 2.4f + forward * 15 });
            yield return WaitFor(() => Vector3.Distance(player.transform.position, at) < 0.45f &&
                Vector3.Dot(player.transform.forward, forward) > 0.9f, $"owner {player.OwnerClientId} reaches {at}");
            yield return new WaitForSeconds(0.16f);
            Physics.SyncTransforms();
        }

        private IEnumerator WalkTo(PlayerCaptureState player, Vector3 target, Vector3 direction, float minimumTravel)
        {
            Vector3 start = player.transform.position;
            Issue(player, new Command { action = "walk" });
            yield return WaitFor(() => Vector3.Dot(player.transform.position - start, direction) >= minimumTravel &&
                Vector3.ProjectOnPlane(player.transform.position - target, Vector3.up).magnitude < 5.2f,
                $"owner input reaches {target}", 10);
            Issue(player, new Command { action = "release" });
        }

        private IEnumerator PressGrab(PlayerCaptureState officer)
        {
            double old = officer.GrabReadyAt.Value;
            Issue(officer, new Command { action = "capture" });
            yield return WaitFor(() => officer.GrabReadyAt.Value > old, "F reaches the host and starts cooldown");
            Issue(officer, new Command { action = "release" });
        }

        private bool CanReachItem(PlayerCaptureState player)
        {
            var eye = player.transform.Find("CameraPoint");
            return PlayerInteraction.FindPickupTarget(new Ray(eye.position, eye.forward), 15, player.transform) == _item;
        }

        private IEnumerator InteractWithAimedItem()
        {
            var movement = _local.GetComponent<PlayerMovement>();
            yield return WaitFor(() => PlayerInteraction.FindPickupTarget(movement.InteractRay, movement.InteractRange, _local.transform) == _item,
                "owner can aim at the item before pressing E");
            Keys(Key.E);
        }

        private IEnumerator CheckRemote(PlayerCaptureState player, Func<Command, bool> valid, string description)
        {
            if (player == _local) yield break;
            yield return new WaitForSeconds(0.2f);
            _reports.Remove(player.OwnerClientId);
            Send(player.OwnerClientId, new Command { action = "report" });
            yield return WaitFor(() => _reports.ContainsKey(player.OwnerClientId), "receive client report");
            Require(valid(_reports[player.OwnerClientId]), description);
        }

        private static IEnumerator WaitFor(Func<bool> condition, string description, float timeout = 6)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Require(condition(), description);
        }

        private static void Require(bool result, string description)
        {
            if (!result) throw new InvalidOperationException("PVP_CASE FAIL " + description);
        }
    }
}
#endif
