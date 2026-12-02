#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CopsAndRobbers.Phase0
{
    public sealed class ChasePrototypeProbe : MonoBehaviour
    {
        [Serializable]
        private class Message
        {
            public string action;
            public Vector3 position;
            public Vector3 look;
            public Vector3 playerPosition;
            public bool vaultReady;
            public bool plantedHands;
            public int captures;
            public bool blocked;
            public bool held;
            public bool agentEnabled;
            public PoliceState state;
            public ulong holder;
        }
        private NetworkManager _network;
        private PoliceNpc _police;
        private PickupItem _item;
        private ulong _peer;
        private Message _report;
        private Keyboard _keyboard;
        private bool _plantedHands;
        private const string Channel = "chase-prototype-test";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-chase-test") >= 0)
                new GameObject("Police integration test").AddComponent<ChasePrototypeProbe>();
        }

        private IEnumerator Start()
        {
            yield return null;
            _network = NetworkManager.Singleton;
            while (!_network.IsListening) yield return null;
            _network.CustomMessagingManager.RegisterNamedMessageHandler(Channel, Receive);
            float deadline = Time.realtimeSinceStartup + 25;
            while (!_network.IsConnectedClient || _network.LocalClient?.PlayerObject == null || (_police = FindFirstObjectByType<PoliceNpc>()) == null)
            {
                Require(Time.realtimeSinceStartup < deadline, "startup timeout");
                yield return null;
            }
            _keyboard = LocalNetworkProbe.PairTestInput(_network.LocalClient.PlayerObject);
            _item = FindFirstObjectByType<PickupItem>();
            if (!_network.IsServer) yield break;
            while (_network.ConnectedClientsIds.Count < 2)
            {
                Require(Time.realtimeSinceStartup < deadline, "peer timeout");
                yield return null;
            }
            foreach (ulong id in _network.ConnectedClientsIds) if (id != _network.LocalClientId) _peer = id;
            yield return RunCases();
        }

        private void Receive(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out string json);
            var message = JsonUtility.FromJson<Message>(json);
            if (_network.IsServer)
            {
                if (sender == _peer && message.action == "result") _report = message;
            }
            else if (sender == NetworkManager.ServerClientId) StartCoroutine(Execute(message));
        }

        private void Send(Message message)
        {
            using var writer = new FastBufferWriter(2048, Allocator.Temp);
            writer.WriteValueSafe(JsonUtility.ToJson(message));
            _network.CustomMessagingManager.SendNamedMessage(Channel, _network.IsServer ? _peer : NetworkManager.ServerClientId, writer);
        }

        private IEnumerator Execute(Message message)
        {
            float deadline = Time.realtimeSinceStartup + 4;
            while (_network.LocalClient?.PlayerObject == null)
            {
                Require(Time.realtimeSinceStartup < deadline, "local player ready before test command");
                yield return null;
            }
            var player = _network.LocalClient.PlayerObject;
            var interaction = player.GetComponent<PlayerInteraction>();
            switch (message.action)
            {
                case "place":
                    var controller = player.GetComponent<CharacterController>();
                    controller.enabled = false;
                    player.transform.position = message.position;
                    controller.enabled = true;
                    yield return new WaitForSeconds(0.4f);
                    player.GetComponent<PlayerMovement>().LookAtPointForProbe(message.look);
                    break;
                case "pickup": interaction.Interact(); break;
                case "dodge":
                    yield return HoldKeys(0.55f, Key.D, Key.LeftShift);
                    break;
                case "approach":
                    yield return HoldKeys(0.48f, Key.W);
                    break;
                case "space-vault":
                    _plantedHands = false;
                    StartCoroutine(HoldKeys(0.12f, Key.Space));
                    yield return new WaitForSeconds(0.32f);
                    _plantedHands = player.GetComponent<PlayerMovement>().HasPlantedVaultHands;
                    break;
                case "report":
                    var capture = player.GetComponent<PlayerCaptureState>();
                    var movement = player.GetComponent<PlayerMovement>();
                    Send(new Message { action = "result", captures = capture.CaptureCount.Value, blocked = player.GetComponent<PlayerMovement>().InputBlocked && interaction.InputBlocked,
                        held = interaction.HeldItem != null, holder = _item.HeldBy.Value, state = _police.State.Value, position = _police.transform.position,
                        playerPosition = player.transform.position, agentEnabled = _police.GetComponent<NavMeshAgent>().enabled,
                        vaultReady = movement.VaultReady, plantedHands = _plantedHands });
                    break;
            }
        }

        private IEnumerator HoldKeys(float duration, params Key[] keys)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(keys));
            yield return new WaitForSeconds(duration);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
        }

        private IEnumerator WaitForState(PoliceState state, float timeout = 8)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (_police.State.Value != state && Time.realtimeSinceStartup < deadline) yield return null;
            Require(_police.State.Value == state, $"expected {state}, got {_police.State.Value}");
        }

        private IEnumerator Report()
        {
            _report = null;
            Send(new Message { action = "report" });
            float deadline = Time.realtimeSinceStartup + 3;
            while (_report == null && Time.realtimeSinceStartup < deadline) yield return null;
            Require(_report != null, "client report timeout");
        }

        private IEnumerator RunCases()
        {
            var agent = _police.GetComponent<NavMeshAgent>();
            agent.isStopped = true;
            Require(agent.Warp(new Vector3(10, 0, 8)), "patrol fixture starts on mesh");
            agent.isStopped = true;
            yield return Execute(new Message { action = "place", position = new Vector3(-24, 3.4f, -20), look = Vector3.zero });
            Send(new Message { action = "place", position = new Vector3(-24, 3.4f, -16), look = Vector3.zero });
            yield return new WaitForSeconds(0.8f);
            _police.TargetClientId.Value = ulong.MaxValue;
            _police.State.Value = PoliceState.Patrol;
            agent.isStopped = false;
            Vector3 before = _police.transform.position;
            yield return new WaitForSeconds(2);
            Require(_police.State.Value == PoliceState.Patrol && Vector3.Distance(before, _police.transform.position) > 2, "real patrol movement");
            var patrolAnimator = _police.GetComponentInChildren<Animator>();
            Require(patrolAnimator.GetFloat("Speed") > 1 && patrolAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime > 0,
                "walk animation progresses during real NavMesh patrol");
            Debug.Log("CHASE_CASE PASS NavMesh patrol moves");
            agent.isStopped = true;
            Require(agent.Warp(new Vector3(6, 0, 0)), "agent warp onto baked mesh");
            agent.isStopped = true;
            _police.transform.forward = Vector3.left;
            yield return Execute(new Message { action = "place", position = new Vector3(-24, 3.4f, -20), look = Vector3.zero });
            Send(new Message { action = "place", position = new Vector3(-6, 3.4f, 0), look = new Vector3(6, 4, 0) });
            yield return new WaitForSeconds(1);
            Require(_police.State.Value == PoliceState.Patrol, "wall blocks detection");
            Require(agent.isStopped && Vector3.Distance(_police.transform.position, new Vector3(6, 0, 0)) < 0.5f, "fixture police remains stopped after warp");
            Debug.Log("CHASE_CASE PASS wall blocks discovery");

            var itemBody = _item.GetComponent<Rigidbody>();
            var itemPosition = new Vector3(6, 0.6f, -8.5f);
            itemBody.position = itemPosition;
            itemBody.linearVelocity = Vector3.zero;
            itemBody.angularVelocity = Vector3.zero;
            Send(new Message { action = "place", position = new Vector3(6, 3.4f, -12), look = itemPosition });
            _police.transform.forward = Vector3.back;
            yield return new WaitForSeconds(1);
            Require(_police.State.Value == PoliceState.Chase && _police.TargetClientId.Value == _peer, "visible client discovered");
            Send(new Message { action = "pickup" });
            yield return new WaitForSeconds(0.6f);
            Require(_item.HeldBy.Value == _peer, "client carries item before capture");
            yield return Report();
            Require(_report.state == PoliceState.Chase && _report.held && !_report.agentEnabled && Vector3.Distance(_report.position, _police.transform.position) < 0.5f, "client chase replication and server-only agent");
            Debug.Log("CHASE_CASE PASS discovery/chase replicated; client agent disabled");

            var capture = _network.ConnectedClients[_peer].PlayerObject.GetComponent<PlayerCaptureState>();
            Require(agent.Warp(new Vector3(6, 0, -8.1f)), "windup fixture starts close");
            agent.isStopped = false;
            yield return WaitForState(PoliceState.Windup);
            Vector3 windupPosition = _police.transform.position;
            Vector3 heading = _police.transform.forward;
            yield return new WaitForSeconds(0.12f);
            yield return Report();
            Require(_report.state == PoliceState.Windup && _report.captures == 0 && _report.held, "client sees warning before capture");
            Send(new Message { action = "dodge" });
            yield return WaitForState(PoliceState.Grab);
            float dodgeWindupTravel = Vector3.Distance(windupPosition, _police.transform.position);
            Vector3 lungeStart = _police.transform.position;
            yield return new WaitForSeconds(0.09f);
            yield return Report();
            Require(_report.state == PoliceState.Grab && _report.captures == 0 && _report.held, "client sees the committed lunge");
            yield return WaitForState(PoliceState.Miss);
            yield return new WaitForSeconds(0.12f);
            yield return Report();
            Vector3 lunge = _police.transform.position - lungeStart;
            Require(_report.state == PoliceState.Miss && _report.captures == 0 && capture.CaptureCount.Value == 0 && _report.held
                && _report.playerPosition.x > 9 && lunge.magnitude > 2 && Vector3.Dot(heading, lunge.normalized) > 0.98f,
                "real sidestep makes lunge miss while keeping item");
            Vector3 recovery = _police.transform.position;
            yield return new WaitForSeconds(0.32f);
            Require(_police.State.Value == PoliceState.Miss && Vector3.Distance(recovery, _police.transform.position) < 0.15f,
                "police stays down during recovery");
            Debug.Log($"CHASE_CASE PASS replicated warning, committed lunge, injected sidestep, miss and recovery; warning travel={dodgeWindupTravel:F2}m lunge travel={lunge.magnitude:F2}m");

            agent.isStopped = true;
            Require(agent.Warp(new Vector3(6, 0, -12.5f)), "stationary grab fixture starts close");
            Send(new Message { action = "place", position = new Vector3(6, 3.4f, -17), look = new Vector3(6, 4, -9) });
            yield return new WaitForSeconds(0.55f);
            agent.isStopped = false;
            yield return WaitForState(PoliceState.Windup);
            windupPosition = _police.transform.position;
            yield return new WaitForSeconds(0.18f);
            Require(_police.State.Value == PoliceState.Windup && capture.CaptureCount.Value == 0 && _item.HeldBy.Value == _peer,
                "approach alone does not capture during warning");
            yield return WaitForState(PoliceState.Grab);
            yield return WaitForState(PoliceState.Caught);
            Require(capture.CaptureCount.Value == 1 && Vector3.Distance(windupPosition, _police.transform.position) > 0.5f
                && _item.HeldBy.Value == ulong.MaxValue, "lunge catches and drops");
            yield return new WaitForSeconds(0.2f);
            yield return Report();
            Require(_report.state == PoliceState.Caught && _report.captures == 1 && _report.blocked && !_report.held && _report.holder == ulong.MaxValue,
                "client capture/drop/input block replication");
            Debug.Log("CHASE_CASE PASS warning and actual successful grab replicate capture, drop and stun");
            yield return new WaitForSeconds(2.2f);
            yield return Report();
            Require(_report.captures == 1 && !_report.blocked, "stun ends without duplicate capture");
            Debug.Log("CHASE_CASE PASS stun recovery and capture cooldown");

            agent.isStopped = true;
            Require(agent.Warp(new Vector3(20, 0, 14)), "park police for vault check");
            agent.isStopped = true;
            var vault = new Message { action = "place", position = new Vector3(-13.8f, 3.4f, -12.5f), look = new Vector3(-11.25f, 5.8f, -7) };
            Send(vault);
            yield return new WaitForSeconds(0.8f);
            Send(new Message { action = "approach" });
            yield return new WaitForSeconds(0.9f);
            yield return Report();
            Require(_report.vaultReady && _report.playerPosition.z > -10.5f && _report.playerPosition.z < -9.6f,
                $"client walks diagonally up to wall and sees hint: {_report.playerPosition} ready={_report.vaultReady}");
            Send(new Message { action = "space-vault" });
            // Compare owner/server positions after landing and NetworkTransform interpolation.
            yield return new WaitForSeconds(1.45f);
            yield return Report();
            var peerPosition = _network.ConnectedClients[_peer].PlayerObject.transform.position;
            Require(_report.plantedHands && _report.playerPosition.z > -5.75f && Vector3.Distance(peerPosition, _report.playerPosition) < 0.45f,
                $"client vault and host replication: client={_report.playerPosition} server={peerPosition}");
            Debug.Log("CHASE_CASE PASS client presses Space at an angle after walking up, plants hands and replicates landing");

            Send(new Message { action = "place", position = new Vector3(-18, 3.4f, -16), look = Vector3.left });
            yield return new WaitForSeconds(0.35f);
            yield return Execute(new Message { action = "place", position = new Vector3(-12, 3.4f, -13.5f), look = new Vector3(-12, 5.8f, -5) });
            yield return HoldKeys(0.43f, Key.W);
            yield return new WaitForSeconds(0.3f);
            var hostMovement = _network.LocalClient.PlayerObject.GetComponent<PlayerMovement>();
            Require(hostMovement.VaultReady, "host shows hint at contact");
            StartCoroutine(HoldKeys(0.12f, Key.Space));
            yield return new WaitForSeconds(0.32f);
            Require(hostMovement.IsVaulting && hostMovement.HasPlantedVaultHands, "host hands planted during a dedicated vault");
            int captureArgument = Array.IndexOf(Environment.GetCommandLineArgs(), "-vault-screenshot");
            if (!Application.isBatchMode && captureArgument >= 0 && captureArgument + 1 < Environment.GetCommandLineArgs().Length)
                ScreenCapture.CaptureScreenshot(Environment.GetCommandLineArgs()[captureArgument + 1]);
            yield return new WaitForSeconds(1.0f);
            var hostPosition = _network.LocalClient.PlayerObject.transform.position;
            Require(hostPosition.z > -5.75f && !hostMovement.HasPlantedVaultHands, $"host vault position {hostPosition}");
            Debug.Log("CHASE_CASE PASS host Space vault plants hands then releases on landing");

            yield return Execute(new Message { action = "place", position = new Vector3(-21, 3.4f, -14.25f), look = new Vector3(-21, 5.8f, -5) });
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(0.20f);
            Require(!hostMovement.VaultReady, "low yellow barrier has no climb hint");
            Vector3 jumpStart = _network.LocalClient.PlayerObject.transform.position;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W, Key.Space));
            float jumpDeadline = Time.time + 0.62f;
            float maxY = jumpStart.y;
            while (Time.time < jumpDeadline)
            {
                Require(!hostMovement.IsVaulting && !hostMovement.HasPlantedVaultHands, "low barrier stays a regular jump");
                maxY = Mathf.Max(maxY, _network.LocalClient.PlayerObject.transform.position.y);
                yield return null;
            }
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            var jumpEnd = _network.LocalClient.PlayerObject.transform.position;
            Require(maxY > jumpStart.y + 2.2f && jumpEnd.z > -6.8f,
                $"normal jump clears yellow barrier: {jumpStart} -> {jumpEnd}; peak={maxY}");
            Debug.Log("CHASE_CASE PASS running Space jump clears low yellow barrier without a climb");

            yield return Execute(new Message { action = "place", position = new Vector3(-3.0f, 3.4f, 1), look = new Vector3(2, 5.8f, 1) });
            yield return PressParkour(hostMovement, VaultObstacle.MoveKind.ClimbOver);
            Require(_network.LocalClient.PlayerObject.transform.position.x > 2.5f, "unmarked cover wall can be crossed when the far floor is clear");
            Debug.Log("CHASE_CASE PASS unmarked cover wall supports a tall climb over");
            yield return CheckPlanterRoutes(agent);
            yield return CheckArt(agent);
            yield return CheckNeighborhood(agent);
            yield return CheckParkourSequence(agent);
            CheckParkourRejections();
            yield return CheckSprintPressure(agent);
            Debug.Log("CHASE_SUITE PASS scripted real two-process chase; manual play pending");
        }

        private IEnumerator CheckSprintPressure(NavMeshAgent agent)
        {
            agent.isStopped = true;
            Require(agent.Warp(new Vector3(10, 0, 22)), "police starts on the straight lane");
            agent.ResetPath();
            _police.transform.forward = Vector3.back;
            _police.State.Value = PoliceState.Patrol;
            _police.TargetClientId.Value = ulong.MaxValue;
            var start = new Vector3(10, 3.4f, 5);
            var host = _network.LocalClient.PlayerObject;
            yield return Execute(new Message { action = "place", position = start, look = new Vector3(10, 5.8f, 0) });
            agent.isStopped = false;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(0.65f);
            float earlyGap = _police.transform.position.z - host.transform.position.z;
            var earlyRunner = host.transform.position;
            bool wasChasing = _police.State.Value == PoliceState.Chase;
            yield return new WaitForSeconds(0.75f);
            float gap = _police.transform.position.z - host.transform.position.z;
            float speed = agent.velocity.magnitude;
            float runnerTravel = earlyRunner.z - host.transform.position.z;
            wasChasing &= _police.State.Value == PoliceState.Chase;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Debug.Log($"CHASE_BALANCE straight sprint speed={speed:F2}m/s gap={earlyGap:F2}->{gap:F2}m runnerTravel={runnerTravel:F2}m");

            agent.isStopped = true;
            agent.ResetPath();
            _police.State.Value = PoliceState.Patrol;
            _police.TargetClientId.Value = ulong.MaxValue;
            start.z = 10;
            yield return Execute(new Message { action = "place", position = start, look = new Vector3(10, 5.8f, 0) });
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W, Key.LeftShift));
            yield return new WaitForSeconds(0.25f);
            Vector3 behindRunner = new Vector3(10, 0, host.transform.position.z + 2.2f);
            Require(agent.Warp(behindRunner), "police starts the warning behind a running player");
            agent.ResetPath();
            _police.transform.forward = Vector3.back;
            _police.TargetClientId.Value = host.OwnerClientId;
            agent.isStopped = false;
            yield return WaitForState(PoliceState.Windup);
            Require(_police.TargetClientId.Value == host.OwnerClientId, "warning targets the running host");
            float warningGap = _police.transform.position.z - host.transform.position.z;
            Vector3 warningStart = _police.transform.position;
            double warningSeconds = _police.StateEnd.Value - _police.StateStart.Value;
            yield return WaitForState(PoliceState.Grab);
            float grabGap = _police.transform.position.z - host.transform.position.z;
            float warningTravel = warningStart.z - _police.transform.position.z;
            Vector3 grabStart = _police.transform.position;
            float deadline = Time.time + 0.6f;
            while (_police.State.Value == PoliceState.Grab && Time.time < deadline) yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            Debug.Log($"CHASE_BALANCE running target warning={warningSeconds:F2}s travel={warningTravel:F2}m gap={warningGap:F2}->{grabGap:F2}m lunge={Vector3.Distance(grabStart, _police.transform.position):F2}m outcome={_police.State.Value}");
            Require(wasChasing && speed > 21 && runnerTravel > 13 && gap < earlyGap - 1, "police closes the gap on a sustained sprint");
            Debug.Log("CHASE_CASE PASS straight sprint loses distance to the police");
            Require(warningTravel > 2 && _police.State.Value == PoliceState.Caught && host.GetComponent<PlayerCaptureState>().CaptureCount.Value == 1,
                "a running player who stays on the grab line is caught");
            Debug.Log("CHASE_CASE PASS the advancing warning and lunge catch a player who keeps sprinting straight");
        }

        private IEnumerator CheckPlanterRoutes(NavMeshAgent agent)
        {
            agent.isStopped = true;
            Require(agent.Warp(new Vector3(20, 0, 14)), "park police for route check");
            agent.isStopped = true;
            Vector3 start = new Vector3(-17, 0, 1);
            Vector3 exit = new Vector3(-17, 0, 10);
            var route = new NavMeshPath();
            Require(NavMesh.Raycast(start, exit, out _, NavMesh.AllAreas)
                && NavMesh.CalculatePath(start, exit, NavMesh.AllAreas, route) && route.status == NavMeshPathStatus.PathComplete
                && route.corners.Any(corner => Mathf.Abs(corner.x - start.x) > 4.5f),
                "police can route around a planter that blocks the direct path");

            var player = _network.LocalClient.PlayerObject;
            var movement = player.GetComponent<PlayerMovement>();
            yield return Execute(new Message { action = "place", position = start + Vector3.up * 3.4f, look = exit + Vector3.up * 5.8f });
            yield return HoldKeys(0.35f, Key.W);
            Require(player.transform.position.z < 4.25f && !movement.VaultReady, "walking stops at the planter with no climb hint");

            yield return Execute(new Message { action = "place", position = start + Vector3.up * 3.4f, look = exit + Vector3.up * 5.8f });
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(0.16f);
            yield return HoldKeys(0.68f, Key.W, Key.LeftShift, Key.Space);
            Require(player.transform.position.z > 8.2f && !movement.IsVaulting && !movement.HasPlantedVaultHands,
                $"regular sprint jump clears the planter: {player.transform.position}");
            Debug.Log("CHASE_CASE PASS police routes around the planter and a regular jump takes the shortcut");
        }

        private IEnumerator PressParkour(PlayerMovement movement, VaultObstacle.MoveKind kind, bool carrying = false)
        {
            yield return new WaitForSeconds(0.20f);
            Require(movement.AvailableParkour == kind, $"expected {kind} hint, got {movement.AvailableParkour}");
            var camera = movement.transform.Find("CameraPoint");
            Quaternion view = camera.localRotation;
            yield return HoldKeys(0.10f, Key.Space);
            yield return new WaitForSeconds(0.19f);
            Require(movement.IsVaulting && movement.HasPlantedVaultHands, $"{kind} plants the hands during the move");
            if (carrying)
            {
                var rig = movement.transform.Find("First-person vault hands");
                Require(rig.Find("Left palm").gameObject.activeInHierarchy && !rig.Find("Right palm").gameObject.activeSelf,
                    "carrying an item leaves one hand planted");
            }
            float deadline = Time.time + 1.25f;
            while (movement.IsVaulting && Time.time < deadline) yield return null;
            Require(!movement.IsVaulting && !movement.HasPlantedVaultHands
                && movement.GetComponent<CharacterController>().isGrounded && Quaternion.Angle(view, camera.localRotation) < 1,
                $"{kind} ends on supported ground and restores the camera");
        }

        private IEnumerator CheckParkourSequence(NavMeshAgent agent)
        {
            agent.isStopped = true;
            Require(agent.Warp(new Vector3(20, 0, 14)), "park police for parkour sequence");
            agent.isStopped = true;
            var player = _network.LocalClient.PlayerObject;
            var movement = player.GetComponent<PlayerMovement>();
            var start = new Vector3(-35, 3.4f, -29);
            var look = new Vector3(-20, 5.8f, -29);
            var itemBody = _item.GetComponent<Rigidbody>();
            itemBody.position = new Vector3(-35, 0.6f, -24.5f);
            itemBody.linearVelocity = itemBody.angularVelocity = Vector3.zero;
            yield return Execute(new Message { action = "place", position = start, look = itemBody.position });
            yield return Execute(new Message { action = "pickup" });
            yield return new WaitForSeconds(0.22f);
            Require(_item.HeldBy.Value == player.OwnerClientId, "host obtains the item via the normal interaction before parkour");
            movement.LookAtPointForProbe(look);
            yield return PressParkour(movement, VaultObstacle.MoveKind.Vault, carrying: true);
            Vector3 fenceExit = player.transform.position;
            Require(fenceExit.x > -30 && fenceExit.x < -28 && fenceExit.y < 3.6f, $"fence vault returns to floor: {fenceExit}");
            yield return PressParkour(movement, VaultObstacle.MoveKind.Mantle);
            Vector3 planterTop = player.transform.position;
            Require(planterTop.x > -26 && planterTop.x < -24 && planterTop.y > 6.2f, $"broad planter supports standing: {planterTop}");
            yield return HoldKeys(0.32f, Key.W);
            yield return PressParkour(movement, VaultObstacle.MoveKind.Mantle);
            Vector3 crateTop = player.transform.position;
            Require(crateTop.x > -20 && crateTop.x < -18 && crateTop.y > 9.8f, $"second mantle reaches crate without returning to floor: {crateTop}");
            Debug.Log($"CHASE_CASE PASS Space chains fence vault, planter mantle and crate mantle without a reset; y={fenceExit.y:F2}->{planterTop.y:F2}->{crateTop.y:F2}");
            yield return Report();
            Require(_item.HeldBy.Value == player.OwnerClientId && _report.holder == player.OwnerClientId && !_report.held,
                "parkour with an item preserves the host-approved holder on both peers");
            yield return Execute(new Message { action = "pickup" });
            yield return new WaitForSeconds(0.20f);
            Require(_item.HeldBy.Value == ulong.MaxValue, "owner can throw the item after parkour");
            Debug.Log("CHASE_CASE PASS one-handed vault preserves replicated item holder; throw after landing works");

            yield return Execute(new Message { action = "place", position = start, look = look });
            yield return new WaitForSeconds(0.20f);
            Require(movement.AvailableParkour == VaultObstacle.MoveKind.Vault, "fence is ready before a late obstruction");
            yield return HoldKeys(0.10f, Key.Space);
            yield return new WaitForSeconds(0.12f);
            Require(movement.IsVaulting, "vault starts before the obstruction enters");
            var obstruction = ParkourBlock(null, new Vector3(-30.8f, 5.5f, -29), new Vector3(1, 11, 7));
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.65f);
            bool stopped = !movement.IsVaulting && !movement.HasPlantedVaultHands && player.transform.position.x < -31;
            Destroy(obstruction.gameObject);
            Require(stopped, $"late obstruction stops controller travel before the wall: {player.transform.position}");
            yield return new WaitForSeconds(0.45f);
            Require(player.GetComponent<CharacterController>().isGrounded, "interrupted motion falls onto supporting geometry");
            Debug.Log("CHASE_CASE PASS a late obstruction interrupts parkour and the player returns to supported ground");

            yield return Execute(new Message
            {
                action = "place", position = new Vector3(-18, 3.4f, -23.7f), look = new Vector3(-18, 5.8f, -30)
            });
            yield return PressParkour(movement, VaultObstacle.MoveKind.Mantle);
            Require(player.transform.position.z < -27 && player.transform.position.y > 9.8f,
                $"head-height crate supports a mantle directly from the ground: {player.transform.position}");
            Debug.Log("CHASE_CASE PASS head-height crate can be mounted directly from the floor");
        }

        private void CheckParkourRejections()
        {
            var live = _network.LocalClient.PlayerObject.GetComponent<CharacterController>();
            var fixtures = new GameObject("Local parkour collision fixtures").transform;
            fixtures.position = new Vector3(100, 100, 100);
            var actor = new GameObject("Parkour collision probe").AddComponent<CharacterController>();
            actor.transform.SetParent(fixtures, false);
            actor.transform.localScale = live.transform.lossyScale;
            actor.center = live.center;
            actor.radius = live.radius;
            actor.height = live.height;
            actor.slopeLimit = live.slopeLimit;
            try
            {
                CheckBlocked("unsupported landing", new Vector3(0.8f, 3, 6), 0, true);
                CheckBlocked("landing blocked by a wall", new Vector3(0.8f, 3, 6), 16);
                CheckBlocked("ceiling above the ascent", new Vector3(6, 6.5f, 6), 32);
                CheckBlocked("narrow top on a deep obstacle", new Vector3(6, 3, 1.25f), 48);
                CheckBlocked("face above reach", new Vector3(2, 8.2f, 6), 64);
                CheckBlocked("movable rigidbody", new Vector3(0.8f, 3, 6), 80);
                Debug.Log("CHASE_CASE PASS parkour rejects missing footing, wall, ceiling, narrow top, excessive height and movable body");
            }
            finally
            {
                Destroy(fixtures.gameObject);
            }

            void CheckBlocked(string name, Vector3 size, float z, bool missingFarFloor = false)
            {
                Vector3 approachFloor = new Vector3(missingFarFloor ? -5.5f : 0, -0.5f, z);
                ParkourBlock(fixtures, approachFloor, new Vector3(missingFarFloor ? 10 : 24, 1, 12));
                var obstacle = ParkourBlock(fixtures, new Vector3(0, size.y * 0.5f, z), size);
                if (z == 16) ParkourBlock(fixtures, new Vector3(3, 4, z), new Vector3(1, 8, 6));
                if (z == 32) ParkourBlock(fixtures, new Vector3(-1, 7.7f, z), new Vector3(12, 1, 8));
                if (z == 80) obstacle.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                actor.transform.localPosition = new Vector3(-size.x * 0.5f - 2.2f, actor.height * actor.transform.lossyScale.y * 0.5f + 0.08f, z);
                Physics.SyncTransforms();
                Require(!VaultObstacle.TryFindPath(actor, Vector3.right, out _), $"parkour rejects {name}");
            }
        }

        private static BoxCollider ParkourBlock(Transform parent, Vector3 position, Vector3 size)
        {
            var block = new GameObject("Collision fixture").AddComponent<BoxCollider>();
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.size = size;
            return block;
        }

        private IEnumerator CheckNeighborhood(NavMeshAgent agent)
        {
            var floor = GameObject.Find("Box arena/Floor").GetComponent<Collider>().bounds.size;
            Require(Mathf.Abs(floor.x - 84) < 0.1f && Mathf.Abs(floor.z - 70) < 0.1f, "expanded arena has 84 by 70 units of ground");
            var playground = new Vector3(-24, 0, 27);
            var northLane = new Vector3(26, 0, 9);
            var route = new NavMeshPath();
            Require(NavMesh.CalculatePath(playground, northLane, NavMesh.AllAreas, route)
                && route.status == NavMeshPathStatus.PathComplete, "playground connects to the housing lane");

            var southAlley = new Vector3(26, 0, -12);
            var northAlley = new Vector3(26, 0, 4);
            Require(NavMesh.Raycast(southAlley, northAlley, out _, NavMesh.AllAreas)
                && NavMesh.CalculatePath(southAlley, northAlley, NavMesh.AllAreas, route)
                && route.status == NavMeshPathStatus.PathComplete, "alley curb blocks the direct police path");
            float routeLength = 0;
            for (int i = 1; i < route.corners.Length; i++)
                routeLength += Vector3.Distance(route.corners[i - 1], route.corners[i]);
            Require(routeLength > Vector3.Distance(southAlley, northAlley) + 10, "detour goes around a house");
            foreach (float outsideLane in new[] { 13f, 39.2f })
                Require(!NavMesh.Raycast(new Vector3(outsideLane, 0, -12), new Vector3(outsideLane, 0, 4), out _, NavMesh.AllAreas),
                    $"police has an open detour at x={outsideLane}");
            Debug.Log($"CHASE_CASE PASS expanded playground connects to both house-side routes; alley shortcut=16.0m police path={routeLength:F1}m");

            var pocket = new Vector3(38, 3, 19);
            Require(!Physics.Linecast(pocket, new Vector3(28, 3, 19))
                && Physics.Linecast(pocket, new Vector3(43, 3, 19))
                && Physics.Linecast(pocket, new Vector3(38, 3, 14))
                && Physics.Linecast(pocket, new Vector3(38, 3, 24)), "east dead end has only one opening");
            Debug.Log("CHASE_CASE PASS east pocket has one exit");

            agent.isStopped = true;
            Require(agent.Warp(new Vector3(20, 0, 14)), "park police for alley jump");
            agent.isStopped = true;
            var player = _network.LocalClient.PlayerObject;
            var start = new Vector3(26, 3.4f, -8.5f);
            var look = northAlley + Vector3.up * 5.8f;
            yield return Execute(new Message { action = "place", position = start, look = look });
            yield return HoldKeys(0.45f, Key.W);
            Require(player.transform.position.z < -5.7f, "walking stops at the alley curb");
            yield return Execute(new Message { action = "place", position = start, look = look });
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W));
            yield return new WaitForSeconds(0.16f);
            yield return HoldKeys(0.68f, Key.W, Key.LeftShift, Key.Space);
            Require(player.transform.position.z > -1 && !player.GetComponent<PlayerMovement>().IsVaulting,
                $"normal jump takes the alley shortcut: {player.transform.position}");

            Require(agent.Warp(southAlley), "police starts at the alley entrance");
            agent.ResetPath();
            _police.State.Value = PoliceState.Patrol;
            _police.transform.forward = Vector3.forward;
            _police.TargetClientId.Value = player.OwnerClientId;
            agent.isStopped = false;
            yield return WaitForState(PoliceState.Chase);
            float deadline = Time.time + 4;
            while (_police.transform.position.z < -3.1f && Time.time < deadline) yield return null;
            Vector3 policePosition = _police.transform.position;
            Require(policePosition.z >= -3.1f && Mathf.Abs(policePosition.x - southAlley.x) > 9,
                $"the chasing police gets past the curb via an outside lane: {policePosition}");
            Debug.Log($"CHASE_CASE PASS player jumps through the alley while the chasing police rounds a house via x={policePosition.x:F1}");
            agent.isStopped = true;
        }

        private IEnumerator CheckArt(NavMeshAgent agent)
        {
            var lane = GameObject.Find("Box arena/Playground Lane");
            Require(lane != null && lane.GetComponentsInChildren<Collider>().Length == 0, "decorative street has no collision");
            var local = _network.LocalClient.PlayerObject;
            var remote = _network.ConnectedClients[_peer].PlayerObject;
            var camera = local.GetComponentInChildren<Camera>();
            int ownerLayer = LayerMask.NameToLayer("FPV Cull");
            foreach (var actor in new[] { _police.gameObject, local.gameObject, remote.gameObject })
            {
                var view = actor.GetComponentInChildren<ChaseCharacterView>();
                var skin = view.GetComponentInChildren<SkinnedMeshRenderer>();
                var animator = view.GetComponentInChildren<Animator>();
                Require(animator.avatar.isValid && !animator.applyRootMotion &&
                    animator.runtimeAnimatorController.animationClips.Select(c => c.name).Distinct().OrderBy(n => n).SequenceEqual(new[] { "Idle", "Run", "Walk" }),
                    "visual actor has three locomotion clips and no root motion");
                Require(skin.bounds.size.y > 4 && skin.bounds.size.y < 8, "visual actor fits collision height: " + skin.bounds);
                Require(actor == local.gameObject ? skin.gameObject.layer == ownerLayer && (camera.cullingMask & (1 << ownerLayer)) == 0 :
                    (camera.cullingMask & (1 << skin.gameObject.layer)) != 0, "FPS camera sees police and peer only");
            }
            Debug.Log("CHASE_ART PASS decoration colliders, actor scale, clips, root motion and FPS visibility");
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-chase-art-screenshot");
            if (Application.isBatchMode || index < 0 || index + 1 >= args.Length) yield break;
            Require(agent.Warp(new Vector3(-9, 0, 13)), "police in art preview");
            agent.isStopped = true;
            _police.transform.forward = Vector3.back;
            Send(new Message { action = "place", position = new Vector3(-15, 3.4f, 12), look = new Vector3(-14, 5, -12) });
            yield return Execute(new Message { action = "place", position = new Vector3(-22, 3.4f, -0.2f), look = new Vector3(-15, 4.6f, 18) });
            yield return new WaitForSeconds(0.5f);
            ScreenCapture.CaptureScreenshot(args[index + 1]);
            yield return new WaitForSeconds(0.4f);
        }

        private static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("CHASE_CASE FAIL " + name);
        }

        private void OnDestroy()
        {
            if (_network != null && _network.CustomMessagingManager != null) _network.CustomMessagingManager.UnregisterNamedMessageHandler(Channel);
        }
    }
}
#endif
