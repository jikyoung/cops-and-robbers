using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CopsAndRobbers.Phase0
{
    // Loopback by default. PvP can explicitly bind IPv4 for a LAN playtest.
    public sealed class LocalNetworkProbe : MonoBehaviour
    {
        private string _role;
        private bool _pvp;
        private NetworkManager _network;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            string scene = SceneManager.GetActiveScene().name;
            bool pvp = scene == "PvpPrototypeV01";
            bool chaseMap = CompleteGameMode.Active || pvp || scene is "ChasePrototype" or "MainNeighborhood" or "DoranVillageA01" or "BoramaeParkB01" or MovementPlayground.SceneName or CoreExperienceCourse.SceneName or NeighborhoodExperience.SceneName or MovementWorldFoundation.SceneName or MovementWorldFoundation.CoreFunScene;
            string role = Argument("-phase0-role");
            if (CompleteGameMode.Active) role = "host";
            if (role == null && chaseMap) role = "host";
            if (role != "host" && role != "client") return;
            if (!chaseMap && scene != "Multiplayer") return;

            foreach (var lobby in FindObjectsByType<LobbyController>(FindObjectsSortMode.None))
                lobby.enabled = false;
            // The upstream pause UI accesses Vivox even in solo. Exclude it from this cloud-free probe.
            foreach (var pause in FindObjectsByType<PauseUI>(FindObjectsSortMode.None))
                pause.enabled = false;
            var probe = new GameObject("Phase 0 loopback probe").AddComponent<LocalNetworkProbe>();
            probe._role = role;
            probe._pvp = pvp;
        }

        private static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private IEnumerator Start()
        {
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            if (Application.isBatchMode) Application.targetFrameRate = 60;
            // Let upstream PlayerSpawnManager.Start register its approval callbacks first.
            yield return null;
            _network = NetworkManager.Singleton;
            if (_network == null) { StartupFailure("NetworkManager를 찾을 수 없습니다."); yield break; }
            ushort port = 7777;
            string portArgument = Argument("-phase0-port");
            if (portArgument != null && (!ushort.TryParse(portArgument, out port) || port == 0))
            {
                Debug.LogError("PHASE0_NET FAIL invalid port");
                yield break;
            }
            // Other prototype windows may already own the usual port. A private solo host
            // has no remote peers and can let the OS assign a port without disturbing them.
            if (CompleteGameMode.Active && portArgument == null)
            {
                try
                {
                    using var check = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                    check.Bind(new IPEndPoint(IPAddress.Loopback, port));
                }
                catch (SocketException error) when (error.SocketErrorCode == SocketError.AddressAlreadyInUse)
                {
                    port = 0;
                    Debug.Log("SOLO_HOST default port in use; binding an ephemeral loopback port");
                }
            }
            bool listenLan = _pvp && _role == "host" && Array.IndexOf(Environment.GetCommandLineArgs(), "-pvp-lan") >= 0;
            string address = _pvp && _role == "client" ? Argument("-pvp-address") ?? "127.0.0.1" : "127.0.0.1";
            if (!IPAddress.TryParse(address, out var target) || target.AddressFamily != AddressFamily.InterNetwork)
            {
                Debug.LogError("PHASE0_NET FAIL expected an IPv4 address");
                yield break;
            }
            string bindAddress = listenLan ? "0.0.0.0" : "127.0.0.1";
            _network.GetComponent<UnityTransport>().SetConnectionData(target.ToString(), port, bindAddress);
            _network.OnClientConnectedCallback += Connected;
            _network.OnClientDisconnectCallback += Disconnected;
            bool started = _role == "host" ? _network.StartHost() : _network.StartClient();
            Debug.Log($"PHASE0_NET start role={_role} port={port} accepted={started}");
            if (_pvp) Debug.Log($"PVP_TRANSPORT role={_role} address={target} bind={bindAddress} port={port}");
            if (!started)
            {
                StartupFailure("로컬 게임을 열 수 없습니다. 다른 게임 창을 닫고 다시 실행해 주세요.");
                yield break;
            }

            float deadline = Time.realtimeSinceStartup + 20;
            while (!_network.IsConnectedClient || GameManager.Instance == null || !GameManager.Instance.IsSpawned)
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    StartupFailure("플레이어를 준비하지 못했습니다. 게임을 다시 실행해 주세요.");
                    yield break;
                }
                yield return null;
            }
            var lobbyUI = FindFirstObjectByType<LobbyUI>();
            if (lobbyUI != null) lobbyUI.gameObject.SetActive(false);
            if (_network.IsServer && CoreRound.Current == null) GameManager.Instance.StartGameRpc();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!_network.IsServer && Argument("-phase0-scenario") == "interaction")
                StartCoroutine(RunInteractionScenario());
            if (Argument("-phase0-scenario") == "movement")
                StartCoroutine(RunMovementSample());
#endif
            if (CompleteGameMode.Active) yield break;
            int lastFrame = Time.frameCount;
            float lastTime = Time.realtimeSinceStartup;
            while (_network != null && _network.IsListening)
            {
                Debug.Log($"PHASE0_VIEW cameras={Camera.allCamerasCount} splashFinished={UnityEngine.Rendering.SplashScreen.isFinished} frame={Time.frameCount}");
                float now = Time.realtimeSinceStartup;
                if (now - lastTime > 1)
                    Debug.Log($"PHASE0_FRAME fps={(Time.frameCount - lastFrame) / (now - lastTime):F1} focused={Application.isFocused} size={Screen.width}x{Screen.height} cap={Application.targetFrameRate}");
                lastFrame = Time.frameCount;
                lastTime = now;
                var localPlayer = _network.LocalClient?.PlayerObject;
                var movement = localPlayer != null ? localPlayer.GetComponent<PlayerMovement>() : null;
                if (movement != null)
                {
                    var ray = movement.InteractRay;
                    string hitName = Physics.Raycast(ray, out var hit, movement.InteractRange) ? hit.collider.name : "none";
                    Debug.Log($"PHASE0_RAY origin={ray.origin:F3} forward={ray.direction:F3} hit={hitName}");
                }
                foreach (var bridge in FindObjectsByType<PlayerNetworkBridge>(FindObjectsSortMode.None))
                    Debug.Log($"PHASE0_NET player id={bridge.NetworkObjectId} owner={bridge.OwnerClientId} position={bridge.transform.position:F3}");
                foreach (var item in FindObjectsByType<PickupItem>(FindObjectsSortMode.None))
                    Debug.Log($"PHASE0_NET item id={item.NetworkObjectId} holder={item.HeldBy.Value} position={item.transform.position:F3}");
                yield return new WaitForSeconds(2);
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Only opt-in probes use these devices. Physical input can otherwise steer the rendered host.
        internal static Keyboard PairTestInput(NetworkObject player)
        {
            var input = player.GetComponent<PlayerInput>();
            var keyboard = InputSystem.AddDevice<Keyboard>("Chase test keyboard");
            var mouse = InputSystem.AddDevice<Mouse>("Chase test mouse");
            input.neverAutoSwitchControlSchemes = true;
            input.SwitchCurrentControlScheme("Keyboard&Mouse", keyboard, mouse);
            return keyboard;
        }

        private IEnumerator RunMovementSample()
        {
            if (Application.isBatchMode) { Debug.LogError("MOVEMENT_SAMPLE FAIL rendering required"); yield break; }
            yield return new WaitForSeconds(5);
            var player = _network.LocalClient.PlayerObject;
            var keyboard = PairTestInput(player);
            var samples = new List<float>();
            var before = player.transform.position;
            float travelled = 0;
            int focusedFrames = 0;
            float start = Time.realtimeSinceStartup;
            int previousPhase = -1;
            int seconds = ChaseArena.Instance != null ? 45 : 20;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                int phase = (int)(Time.realtimeSinceStartup - start) % 2;
                if (phase != previousPhase)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(phase == 0 ? Key.W : Key.S));
                    previousPhase = phase;
                }
                yield return null;
                samples.Add(Time.unscaledDeltaTime * 1000);
                if (Application.isFocused) focusedFrames++;
                travelled += Vector3.ProjectOnPlane(player.transform.position - before, Vector3.up).magnitude;
                before = player.transform.position;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            float total = 0;
            foreach (float ms in samples) total += ms;
            samples.Sort();
            Debug.Log($"MOVEMENT_SAMPLE frames={samples.Count} meanFps={1000 * samples.Count / total:F1} p95ms={samples[(int)(samples.Count * 0.95f)]:F1} travelled={travelled:F1}m focusedFrames={focusedFrames} size={Screen.width}x{Screen.height} (injected W/S, rendered, not manual feel)");
        }

        private IEnumerator RunInteractionScenario()
        {
            yield return new WaitForSeconds(2);
            var player = _network.LocalClient.PlayerObject;
            var movement = player.GetComponent<PlayerMovement>();
            var interaction = player.GetComponent<PlayerInteraction>();
            var controller = player.GetComponent<CharacterController>();
            var item = FindFirstObjectByType<PickupItem>();
            if (item == null) { Debug.LogError("PHASE0_SCENARIO FAIL no item"); yield break; }
            var before = player.transform.position;
            var direction = Vector3.ProjectOnPlane(item.transform.position - before, Vector3.up).normalized;
            float timer = 0;
            while (timer < 1.5f)
            {
                controller.Move(direction * 4 * Time.deltaTime);
                timer += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(1);
            float distance = Vector3.ProjectOnPlane(player.transform.position - before, Vector3.up).magnitude;
            if (distance < 1) { Debug.LogError("PHASE0_SCENARIO FAIL movement blocked"); yield break; }
            Debug.Log($"PHASE0_SCENARIO movement={distance:F2} (scripted CharacterController movement)");
            int step = 0;
            foreach (bool pickup in new[] { true, false, true, false })
            {
                if (pickup)
                {
                    movement.LookAtPointForProbe(item.transform.position);
                    Physics.SyncTransforms();
                    // Let owner-authoritative CameraPoint reach the server before validation.
                    yield return new WaitForSeconds(0.3f);
                    if (PlayerInteraction.FindPickupTarget(movement.InteractRay, movement.InteractRange, player.transform) != item)
                    {
                        Debug.LogError("PHASE0_SCENARIO FAIL item occluded or out of range");
                        yield break;
                    }
                }
                interaction.Interact();
                ulong expected = pickup ? _network.LocalClientId : ulong.MaxValue;
                float deadline = Time.realtimeSinceStartup + 5;
                while (item.HeldBy.Value != expected && Time.realtimeSinceStartup < deadline) yield return null;
                if (item.HeldBy.Value != expected)
                {
                    Debug.LogError($"PHASE0_SCENARIO FAIL step={step} expected holder={expected} actual={item.HeldBy.Value}");
                    yield break;
                }
                Debug.Log($"PHASE0_SCENARIO step={++step} holder={expected} PASS");
                yield return new WaitForSeconds(3);
            }
            Debug.Log("PHASE0_SCENARIO PASS movement/pickup/throw/reacquire (scripted integration, not manual feel)");
        }
#endif

        private static void StartupFailure(string message)
        {
            if (CompleteGameMode.Active) CompleteGameMode.StartupError = message;
            Debug.LogError("PHASE0_NET FAIL " + message);
        }

        private void Connected(ulong clientId) => Debug.Log($"PHASE0_NET connected id={clientId} role={_role}");
        private void Disconnected(ulong clientId) => Debug.Log($"PHASE0_NET disconnected id={clientId} role={_role}");

        private void OnGUI()
        {
            if (CompleteGameMode.Active) return;
            string controls = CoreRound.Current == null ? $"Phase 0 loopback: {_role}" : "Cops and Robbers";
            GUI.Label(new Rect(15, 12, 800, 24), $"{controls}    WASD / Shift / Space / E");
            GUI.Label(new Rect(Screen.width / 2f - 5, Screen.height / 2f - 10, 20, 20), "+");
        }

        private void OnDestroy()
        {
            if (_network == null) return;
            _network.OnClientConnectedCallback -= Connected;
            _network.OnClientDisconnectCallback -= Disconnected;
        }
    }
}
