#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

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
                case "report":
                    var capture = player.GetComponent<PlayerCaptureState>();
                    Send(new Message { action = "result", captures = capture.CaptureCount.Value, blocked = player.GetComponent<PlayerMovement>().InputBlocked && interaction.InputBlocked,
                        held = interaction.HeldItem != null, holder = _item.HeldBy.Value, state = _police.State.Value, position = _police.transform.position,
                        agentEnabled = _police.GetComponent<NavMeshAgent>().enabled });
                    break;
            }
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

            _item.transform.position = new Vector3(6, 0.6f, -9);
            _item.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            Send(new Message { action = "place", position = new Vector3(6, 3.4f, -12), look = _item.transform.position });
            _police.transform.forward = Vector3.back;
            yield return new WaitForSeconds(1);
            Require(_police.State.Value == PoliceState.Chase && _police.TargetClientId.Value == _peer, "visible client discovered");
            Send(new Message { action = "pickup" });
            yield return new WaitForSeconds(0.6f);
            Require(_item.HeldBy.Value == _peer, "client carries item before capture");
            yield return Report();
            Require(_report.state == PoliceState.Chase && _report.held && !_report.agentEnabled && Vector3.Distance(_report.position, _police.transform.position) < 0.5f, "client chase replication and server-only agent");
            Debug.Log("CHASE_CASE PASS discovery/chase replicated; client agent disabled");

            before = _police.transform.position;
            agent.isStopped = false;
            var capture = _network.ConnectedClients[_peer].PlayerObject.GetComponent<PlayerCaptureState>();
            float deadline = Time.realtimeSinceStartup + 15;
            while (capture.CaptureCount.Value == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Require(capture.CaptureCount.Value == 1 && Vector3.Distance(before, _police.transform.position) > 5 && _item.HeldBy.Value == ulong.MaxValue, "real pursuit contact captures and drops");
            yield return new WaitForSeconds(0.35f);
            yield return Report();
            Require(_report.captures == 1 && _report.blocked && !_report.held && _report.holder == ulong.MaxValue, "client capture/drop/input block replication");
            Debug.Log("CHASE_CASE PASS real pursuit/contact capture/drop/stun on both processes");
            yield return new WaitForSeconds(2.2f);
            yield return Report();
            Require(_report.captures == 1 && !_report.blocked, "stun ends without duplicate capture");
            Debug.Log("CHASE_CASE PASS stun recovery and capture cooldown");
            Debug.Log("CHASE_SUITE PASS scripted real two-process police prototype; manual chase feel unverified");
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
