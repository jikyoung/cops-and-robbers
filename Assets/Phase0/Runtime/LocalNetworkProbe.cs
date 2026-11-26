using System;
using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CopsAndRobbers.Phase0
{
    // Opt-in loopback test. Never opens a LAN/WAN listener or initializes UGS.
    public sealed class LocalNetworkProbe : MonoBehaviour
    {
        private string _role;
        private NetworkManager _network;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            string role = Argument("-phase0-role");
            if (role != "host" && role != "client") return;
            if (SceneManager.GetActiveScene().name != "Multiplayer") return;

            foreach (var lobby in FindObjectsByType<LobbyController>(FindObjectsSortMode.None))
                lobby.enabled = false;
            // The upstream pause UI accesses Vivox even in solo. Exclude it from this cloud-free probe.
            foreach (var pause in FindObjectsByType<PauseUI>(FindObjectsSortMode.None))
                pause.enabled = false;
            var probe = new GameObject("Phase 0 loopback probe").AddComponent<LocalNetworkProbe>();
            probe._role = role;
        }

        private static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private IEnumerator Start()
        {
            // Let upstream PlayerSpawnManager.Start register its approval callbacks first.
            yield return null;
            _network = NetworkManager.Singleton;
            if (_network == null) { Debug.LogError("PHASE0_NET FAIL no NetworkManager"); yield break; }
            ushort port = 7777;
            string portArgument = Argument("-phase0-port");
            if (portArgument != null && (!ushort.TryParse(portArgument, out port) || port == 0))
            {
                Debug.LogError("PHASE0_NET FAIL invalid port");
                yield break;
            }
            _network.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", port, "127.0.0.1");
            _network.OnClientConnectedCallback += Connected;
            _network.OnClientDisconnectCallback += Disconnected;
            bool started = _role == "host" ? _network.StartHost() : _network.StartClient();
            Debug.Log($"PHASE0_NET start role={_role} port={port} accepted={started}");
            if (!started) yield break;

            float deadline = Time.realtimeSinceStartup + 20;
            while (!_network.IsConnectedClient || GameManager.Instance == null || !GameManager.Instance.IsSpawned)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Debug.LogError("PHASE0_NET FAIL connection or scene spawn timed out");
                    yield break;
                }
                yield return null;
            }
            var lobbyUI = FindFirstObjectByType<LobbyUI>();
            if (lobbyUI != null) lobbyUI.gameObject.SetActive(false);
            if (_network.IsServer) GameManager.Instance.StartGameRpc();
            while (_network != null && _network.IsListening)
            {
                foreach (var bridge in FindObjectsByType<PlayerNetworkBridge>(FindObjectsSortMode.None))
                    Debug.Log($"PHASE0_NET player id={bridge.NetworkObjectId} owner={bridge.OwnerClientId} position={bridge.transform.position:F3}");
                foreach (var item in FindObjectsByType<PickupItem>(FindObjectsSortMode.None))
                    Debug.Log($"PHASE0_NET item id={item.NetworkObjectId} holder={item.HeldBy.Value} position={item.transform.position:F3}");
                yield return new WaitForSeconds(2);
            }
        }

        private void Connected(ulong clientId) => Debug.Log($"PHASE0_NET connected id={clientId} role={_role}");
        private void Disconnected(ulong clientId) => Debug.Log($"PHASE0_NET disconnected id={clientId} role={_role}");

        private void OnGUI()
        {
            GUI.Label(new Rect(15, 15, 800, 40), $"Phase 0 loopback: {_role} | WASD / Shift / Space / E | Cmd+Tab to switch client");
        }

        private void OnDestroy()
        {
            if (_network == null) return;
            _network.OnClientConnectedCallback -= Connected;
            _network.OnClientDisconnectCallback -= Disconnected;
        }
    }
}
