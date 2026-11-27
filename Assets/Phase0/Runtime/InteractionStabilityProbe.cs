#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CopsAndRobbers.Phase0
{
    // Explicit opt-in only. Exercises real RPCs in two processes, never normal gameplay.
    public sealed class InteractionStabilityProbe : MonoBehaviour
    {
        [Serializable]
        private class Command
        {
            public string action;
            public ulong item;
            public Vector3 position;
            public Vector3 look;
            public double at;
            public ulong holder;
            public bool held;
        }

        private NetworkManager _network;
        private PickupItem _item;
        private ulong _peer;
        private Command _report;
        private const string Channel = "interaction-stability";
        private static readonly Vector3 Centre = new Vector3(0, 100.5f, 4);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Mode() != null) new GameObject("Interaction stability test").AddComponent<InteractionStabilityProbe>();
        }

        private static string Mode()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-phase0-stability");
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }

        private IEnumerator Start()
        {
            yield return null;
            _network = NetworkManager.Singleton;
            while (!_network.IsListening) yield return null;
            _network.CustomMessagingManager.RegisterNamedMessageHandler(Channel, Receive);
            float deadline = Time.realtimeSinceStartup + 25;
            while (!_network.IsConnectedClient || _network.LocalClient?.PlayerObject == null)
            {
                Require(Time.realtimeSinceStartup < deadline, "connection timeout");
                yield return null;
            }
            if (Mode() == "reconnect")
            {
                yield return new WaitForSeconds(1);
                Require(_network.LocalClient.PlayerObject.GetComponent<PlayerColour>().PlayerIndex.Value == 1, "reused slot is 1");
                Debug.Log("STABILITY_RECONNECT PASS spawned slot=1");
                _network.Shutdown();
                yield return new WaitForSeconds(0.5f);
                Application.Quit();
                yield break;
            }
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Opt-in test floor";
            floor.transform.position = new Vector3(0, 99, 0);
            floor.transform.localScale = new Vector3(120, 2, 120);
            if (!_network.IsServer) yield break;
            while (_network.ConnectedClientsIds.Count < 2)
            {
                Require(Time.realtimeSinceStartup < deadline, "peer timeout");
                yield return null;
            }
            foreach (ulong id in _network.ConnectedClientsIds) if (id != _network.LocalClientId) _peer = id;
            _item = FindFirstObjectByType<PickupItem>();
            Require(_item != null, "scene item exists");
            yield return new WaitForSeconds(2);
            yield return RunCases();
        }

        private void Receive(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out string json);
            var command = JsonUtility.FromJson<Command>(json);
            if (_network.IsServer)
            {
                if (sender == _peer && command.action == "report-state") _report = command;
                return;
            }
            if (sender == NetworkManager.ServerClientId) StartCoroutine(Execute(command));
        }

        private void Send(Command command)
        {
            using var writer = new FastBufferWriter(2048, Allocator.Temp);
            writer.WriteValueSafe(JsonUtility.ToJson(command));
            _network.CustomMessagingManager.SendNamedMessage(Channel, _network.IsServer ? _peer : NetworkManager.ServerClientId, writer);
        }

        private IEnumerator Execute(Command command)
        {
            while (_network.ServerTime.Time < command.at) yield return null;
            var player = _network.LocalClient.PlayerObject;
            var movement = player.GetComponent<PlayerMovement>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var item = _network.SpawnManager.SpawnedObjects[command.item].GetComponent<PickupItem>();
            switch (command.action)
            {
                case "prepare":
                    var controller = player.GetComponent<CharacterController>();
                    controller.enabled = false;
                    player.transform.position = command.position;
                    controller.enabled = true;
                    // The scaled capsule first settles onto the fixture floor; aim afterwards.
                    yield return new WaitForSeconds(0.35f);
                    movement.LookAtPointForProbe(command.look);
                    Physics.SyncTransforms();
                    if (Vector3.Distance(movement.InteractRay.origin, item.transform.position) < movement.InteractRange)
                        Require(PlayerInteraction.FindPickupTarget(movement.InteractRay, movement.InteractRange, player.transform) == item, "fixture target visible before request");
                    break;
                case "interact": interaction.Interact(); break;
                case "press-e":
                    var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                    yield return null;
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    break;
                // Forged receive metadata must be overwritten by NGO with the true sender.
                case "raw-pickup": item.PickUpRpc(new RpcParams { Receive = new RpcReceiveParams { SenderClientId = command.holder } }); break;
                case "raw-drop": item.DropRpc(new RpcParams { Receive = new RpcReceiveParams { SenderClientId = command.holder } }); break;
                case "raw-rotate": item.SetHeldRotationRpc(Quaternion.Euler(0, 120, 0), new RpcParams { Receive = new RpcReceiveParams { SenderClientId = command.holder } }); break;
                case "report": Send(new Command { action = "report-state", holder = item.HeldBy.Value, held = interaction.HeldItem == item }); break;
                case "quit":
                    _network.Shutdown();
                    yield return new WaitForSeconds(0.5f);
                    Application.Quit();
                    break;
            }
        }

        private Command NewCommand(string action) => new Command { action = action, item = _item.NetworkObjectId };

        private void Client(string action) => Send(NewCommand(action));

        private void Act(ulong actor, string action)
        {
            var command = NewCommand(action);
            command.holder = _item.HeldBy.Value;
            if (actor == _network.LocalClientId) StartCoroutine(Execute(command));
            else Send(command);
        }

        private void ResetItem()
        {
            _item.transform.SetPositionAndRotation(Centre, Quaternion.identity);
            _item.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            _item.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        private IEnumerator Prepare(bool far = false)
        {
            ResetItem();
            var command = NewCommand("prepare");
            command.position = new Vector3(far ? 40 : 4, 100.05f, 0);
            command.look = Centre;
            Send(command);
            command.position = new Vector3(-4, 100.05f, 0);
            yield return Execute(command);
            yield return new WaitForSeconds(0.8f);
        }

        private IEnumerator Verify(ulong holder, string name)
        {
            yield return new WaitForSeconds(0.6f);
            Require(_item.HeldBy.Value == holder, name + " server holder");
            Require((_network.LocalClient.PlayerObject.GetComponent<PlayerInteraction>().HeldItem == _item) == (holder == _network.LocalClientId), name + " host cache");
            _report = null;
            Client("report");
            float deadline = Time.realtimeSinceStartup + 3;
            while (_report == null && Time.realtimeSinceStartup < deadline) yield return null;
            Require(_report != null && _report.holder == holder && _report.held == (holder == _peer), name + " client replication/cache");
            Debug.Log("STABILITY_CASE PASS " + name);
        }

        private IEnumerator RunCases()
        {
            yield return Prepare(true);
            Client("raw-pickup");
            yield return Verify(ulong.MaxValue, "out-of-range and forged sender rejected");

            yield return Prepare();
            var peerCamera = _network.ConnectedClients[_peer].PlayerObject.transform.Find("CameraPoint");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = Vector3.Lerp(peerCamera.position, Centre, 0.5f);
            wall.transform.localScale = Vector3.one;
            Physics.SyncTransforms();
            Client("interact");
            yield return Verify(ulong.MaxValue, "occluded pickup rejected without optimistic cache");
            Destroy(wall);
            yield return Prepare();

            var race = NewCommand("interact");
            race.at = _network.ServerTime.Time + 1;
            Send(race);
            StartCoroutine(Execute(race));
            yield return new WaitForSeconds(1.5f);
            ulong winner = _item.HeldBy.Value;
            Require(winner == _peer || winner == _network.LocalClientId, "race has one winner");
            yield return Verify(winner, "simultaneous pickup single winner");
            ulong loser = winner == _peer ? _network.LocalClientId : _peer;
            Quaternion before = _item.transform.rotation;
            Act(loser, "raw-drop");
            Act(loser, "raw-rotate");
            Act(loser, "raw-pickup");
            yield return Verify(winner, "non-holder drop/rotation/pickup rejected");
            Require(Quaternion.Angle(before, _item.transform.rotation) < 1, "non-holder rotation unchanged");

            var camera = _network.ConnectedClients[winner].PlayerObject.transform.Find("CameraPoint");
            var jam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            jam.transform.position = camera.position + camera.forward * 0.9f;
            jam.transform.localScale = Vector3.one * 0.3f;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.8f);
            yield return Verify(ulong.MaxValue, "real wall auto-drop clears both caches");
            Destroy(jam);
            yield return Prepare();
            Client("press-e");
            yield return Verify(_peer, "E input binding reacquires after automatic drop (injected keyboard)");
            Client("press-e");
            yield return Verify(ulong.MaxValue, "E input binding throws (injected keyboard)");
            yield return Prepare();
            Client("interact");
            yield return Verify(_peer, "reacquire after throw");
            Client("quit");
            yield return new WaitForSeconds(2);
            Require(!_network.ConnectedClients.ContainsKey(_peer) && _item.HeldBy.Value == ulong.MaxValue, "disconnect drops held item");
            Debug.Log("STABILITY_CASE PASS holder disconnect releases item");
            Debug.Log("STABILITY_SUITE PASS real two-process RPC/physics; scripted, not physical E or manual feel");
        }

        private static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("STABILITY_CASE FAIL " + name);
        }

        private void OnDestroy()
        {
            if (_network != null && _network.CustomMessagingManager != null)
                _network.CustomMessagingManager.UnregisterNamedMessageHandler(Channel);
        }
    }
}
#endif
