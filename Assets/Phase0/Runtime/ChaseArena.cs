using System.Collections;
using System;
using Unity.AI.Navigation;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CopsAndRobbers.Phase0
{
    public sealed class ChaseArena : MonoBehaviour
    {
        public static ChaseArena Instance { get; private set; }
        public static readonly Vector3 ItemStart = new Vector3(-17, 0.6f, -15);
        public static readonly bool LegacyChaseFixture = Array.IndexOf(Environment.GetCommandLineArgs(), "-chase-test") >= 0;
        internal static readonly Vector3[] ElevatedPatrol =
        {
            new Vector3(15, 7, 8), new Vector3(18.5f, 7.735f, -4), new Vector3(33.5f, 7.735f, -4),
            new Vector3(-18, 6.8f, -29), new Vector3(-24, 3.2f, -29), new Vector3(-12, 6.5f, -8),
            new Vector3(-29, 7, 17), new Vector3(0, 7, 5)
        };

        [SerializeField] private GameObject _policePrefab;
        [SerializeField] private GameObject _itemPrefab;
        [SerializeField] private Transform _jail;
        [SerializeField] private GameObject _neighborhood;
        private PoliceNpc _police;

        private void Awake()
        {
            Instance = this;
            if (CoreRound.LegacyProbe) _jail.gameObject.SetActive(false);
            if (LegacyChaseFixture) _neighborhood.SetActive(false);
            Physics.SyncTransforms();
            GetComponent<NavMeshSurface>().BuildNavMesh();
        }

        private IEnumerator Start()
        {
            while (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) yield return null;
            if (NetworkManager.Singleton.IsServer) SpawnActors();
            if (Application.isBatchMode) yield break;
            while (_police == null || !_police.IsSpawned)
            {
                _police = FindFirstObjectByType<PoliceNpc>();
                yield return null;
            }
            gameObject.AddComponent<ChaseAudio>().Follow(_police);
        }

        private void Update()
        {
            var round = CoreRound.Current;
            if (round != null && round.IsServer && Keyboard.current?.enterKey.wasPressedThisFrame == true)
                round.Begin();
        }

        private void SpawnActors()
        {
            var item = Instantiate(_itemPrefab, ItemStart, Quaternion.identity).GetComponent<PickupItem>();
            item.NetworkObject.Spawn();
            var police = Instantiate(_policePrefab, new Vector3(10, 0, 8), Quaternion.identity);
            _police = police.GetComponent<PoliceNpc>();
            var round = CoreRound.Current;
            _police.SetRoute(!LegacyChaseFixture && round != null ? ElevatedPatrol : new[]
            {
                new Vector3(10, 0, 8), new Vector3(26, 0, 9), new Vector3(39.2f, 0, -15),
                new Vector3(13, 0, -23), new Vector3(-24, 0, -11),
                round == null ? new Vector3(-29, 0, 26) : new Vector3(-11, 0, 24),
                new Vector3(12, 0, 26)
            });
            police.GetComponent<NetworkObject>().Spawn();
            round?.SetActors(this, _police, item);
            Debug.Log("CHASE_ARENA ready police=1 item=1 host-authoritative");
        }

        public Vector3 JailPosition(int slot)
        {
            return _jail.position + new Vector3(slot % 2 == 0 ? -2.5f : 2.5f, 3.4f, slot < 2 ? -1.85f : 1.85f);
        }

        public Vector3 RescuePosition(int side) => _jail.position + new Vector3(side * 8.5f, 3.4f, 0);
        public Vector3 ReleasePosition(int side) => RescuePosition(side) + Vector3.forward * 4f;

        public int RescueSide(Vector3 position)
        {
            const float rangeSquared = 2.45f * 2.45f;
            if ((position - RescuePosition(-1)).sqrMagnitude <= rangeSquared) return -1;
            return (position - RescuePosition(1)).sqrMagnitude <= rangeSquared ? 1 : 0;
        }

        public bool NearJail(Vector3 position)
        {
            Vector3 distance = position - _jail.position;
            return Mathf.Abs(distance.x) < 12 && Mathf.Abs(distance.z) < 9;
        }

        private void OnGUI()
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsConnectedClient) return;
            if (_police == null) _police = FindFirstObjectByType<PoliceNpc>();
            var player = network.LocalClient?.PlayerObject;
            if (player == null || _police == null) return;
            var capture = player.GetComponent<PlayerCaptureState>();
            var round = CoreRound.Current;
            if (round != null && !DrawRound(round, capture)) return;

            bool targeted = _police.TargetClientId.Value == network.LocalClientId;
            string status = capture.IsStunned ? "Caught! Item dropped" : _police.State.Value switch
            {
                PoliceState.Found when targeted => "Spotted in the officer's line of sight",
                PoliceState.Found => "The officer spotted a teammate",
                PoliceState.Windup when targeted => "Grab incoming! Dodge sideways",
                PoliceState.Grab when targeted => "Dodge!",
                PoliceState.Miss => "Missed! Run past while police recovers",
                PoliceState.Chase when targeted => "Police is chasing you",
                PoliceState.Search => "Sight broken. Police is checking the last place seen",
                PoliceState.Released => "Trail lost. Police is returning to patrol",
                PoliceState.Patrol => "Police is patrolling",
                PoliceState.Waiting => "Police has not been dispatched",
                _ => "Stay out of sight"
            };
            if (round == null || round.Status.Value.Phase == RoundPhase.Hunt)
                GUI.Box(new Rect(15, round == null ? 65 : 122, 470, 46), status);
            var parkour = player.GetComponent<PlayerMovement>().AvailableParkour;
            if (parkour.HasValue)
            {
                string action = parkour.Value switch
                {
                    VaultObstacle.MoveKind.Vault => "Vault",
                    VaultObstacle.MoveKind.Mantle => "Climb up",
                    _ => "Climb over"
                };
                GUI.Box(new Rect(Screen.width * 0.5f - 86, Screen.height * 0.64f, 172, 28), "SPACE   " + action);
            }
        }

        private static bool DrawRound(CoreRound round, PlayerCaptureState player)
        {
            var status = round.Status.Value;
            double now = round.NetworkManager.ServerTime.Time;
            int seconds = Mathf.CeilToInt((float)System.Math.Max(0, status.EndsAt - now));
            string heading = status.Phase switch
            {
                RoundPhase.Lobby => "LOBBY",
                RoundPhase.Preparation => $"HIDE   {seconds / 60:00}:{seconds % 60:00}",
                RoundPhase.Hunt => $"HUNT   {seconds / 60:00}:{seconds % 60:00}",
                _ => status.Winner == RoundWinner.Police ? "POLICE WIN" : "THIEVES WIN"
            };
            string message = status.Phase switch
            {
                RoundPhase.Lobby or RoundPhase.Result => round.IsServer ? "ENTER   Start next round" : "Waiting for host",
                _ when !player.InRound.Value => "Join the next round",
                _ when player.Detained.Value => "Jailed. A teammate can hold E at either side of the jail.",
                RoundPhase.Preparation => "Find a hiding place. Police has not been dispatched.",
                _ => "Survive until time runs out"
            };
            GUI.Box(new Rect(15, 35, 470, 82), $"{heading}\nActive: {status.Active}    Jailed: {status.Detained}\n{message}");
            if (status.Phase is RoundPhase.Lobby or RoundPhase.Result || !player.InRound.Value || player.Detained.Value) return false;
            if (round.CanRescue(player))
            {
                double left = player.RescueEndsAt.Value - now;
                string rescue = player.RescueEndsAt.Value > 0 ? $"RESCUING   {System.Math.Max(0, left):0.0}s" : "HOLD E   Rescue teammate";
                GUI.Box(new Rect(Screen.width * 0.5f - 118, Screen.height * 0.75f, 236, 28), rescue);
            }
            return true;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            GetComponent<NavMeshSurface>()?.RemoveData();
        }
    }
}
