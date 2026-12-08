using System.Collections;
using System;
using Unity.AI.Navigation;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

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
        [SerializeField] private Transform _patrolWaypoints;
        private PoliceNpc _police;
        public static bool ExperienceRequested => MovementPlayground.Instance != null || SceneManager.GetActiveScene().name == "BoramaeParkB01"
            && Array.IndexOf(Environment.GetCommandLineArgs(), "-player-experience") >= 0;
        private bool _experienceCourse;
        public bool FreeMovement { get; private set; }
        public PvpArena Pvp { get; private set; }
        private CoreExperienceCourse _coreCourse;
        public Vector3 RoundItemStart => PursuitNeighborhood.Current != null ? PursuitNeighborhood.Current.Tin : Pvp != null ? Pvp.ItemSpawn
            : _coreCourse != null ? _coreCourse.ItemStart
            : MovementPlayground.Instance != null ? new Vector3(25, 1, 13) : ItemStart;

        private void Awake()
        {
            Instance = this;
            Pvp = GetComponent<PvpArena>();
            _coreCourse = GetComponent<CoreExperienceCourse>();
            ConfigureTrialSpawns();
            _experienceCourse = gameObject.scene.name == "BoramaeParkB01"
                && Array.IndexOf(Environment.GetCommandLineArgs(), "-experience-course") >= 0;
            bool playground = gameObject.scene.name == MovementPlayground.SceneName;
            FreeMovement = _experienceCourse && MovementPlayground.HasArgument("-experience-free")
                || playground && !MovementPlayground.HasArgument("-playground-npc")
                || _coreCourse != null && _coreCourse.Practice;
            if (_experienceCourse) AddLowBeam();
            if (CoreRound.LegacyProbe || _coreCourse?.Practice == true) _jail.gameObject.SetActive(false);
            if (LegacyChaseFixture) _neighborhood.SetActive(false);
            Physics.SyncTransforms();
            if (Pvp == null)
            {
                var surface = GetComponent<NavMeshSurface>();
                if (MovementWorldFoundation.Active) surface.agentTypeID = MovementWorldFoundation.OfficerAgentType;
                surface.BuildNavMesh();
            }
        }

        private void ConfigureTrialSpawns()
        {
            if (_coreCourse == null || !_coreCourse.Straight && !_coreCourse.Loop) return;
            Transform slots = GameObject.Find("Player spawn slots").transform;
            Vector3 first = _coreCourse.Straight ? new Vector3(-18, 3.4f, -14) : new Vector3(-2.45f, 3.4f, -29);
            for (int i = 0; i < slots.childCount; i++)
                slots.GetChild(i).SetPositionAndRotation(first + Vector3.right * (i * 4.4f), Quaternion.identity);
        }

        private IEnumerator Start()
        {
            while (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening) yield return null;
            if (NetworkManager.Singleton.IsServer) SpawnActors();
            if (FreeMovement)
            {
                var network = NetworkManager.Singleton;
                if (network.IsServer)
                {
                    while (network.LocalClient?.PlayerObject == null || GameManager.Instance?.IsSpawned != true) yield return null;
                    CoreRound.Current?.Begin();
                }
                yield break;
            }
            if (Pvp != null || Application.isBatchMode) yield break;
            while (_police == null || !_police.IsSpawned)
            {
                _police = FindFirstObjectByType<PoliceNpc>();
                yield return null;
            }
            gameObject.AddComponent<ChaseAudio>().Follow(_police);
        }

        private void Update()
        {
            if (CompleteGameMode.Active) return;
            var round = CoreRound.Current;
            if (round != null && round.IsServer && Keyboard.current?.enterKey.wasPressedThisFrame == true)
                round.Begin();
        }

        private void SpawnActors()
        {
            var item = Instantiate(_itemPrefab, RoundItemStart, Quaternion.identity).GetComponent<PickupItem>();
            item.NetworkObject.Spawn();
            var round = CoreRound.Current;
            if (Pvp != null || FreeMovement)
            {
                round.SetActors(this, null, item);
                Debug.Log(FreeMovement ? "CHASE_ARENA ready free movement, police=0" : "CHASE_ARENA ready human-pvp item=1 host-authoritative");
                return;
            }
            var city = PursuitNeighborhood.Current;
            var post = city != null ? city.Post(false).position : _coreCourse?.PolicePost ?? (MovementPlayground.Instance != null ? GetRoundPatrol()[0] : new Vector3(10, 0, 8));
            if (city != null && MovementPlayground.HasArgument("-v3-start-b")) post = city.Blocks(false, true)[2].position;
            var police = Instantiate(_policePrefab, post, city != null ? Quaternion.Euler(0, 118, 0) : Quaternion.identity);
            _police = police.GetComponent<PoliceNpc>();
            _police.SetRoute(!LegacyChaseFixture && round != null ? GetRoundPatrol() : new[]
            {
                new Vector3(10, 0, 8), new Vector3(26, 0, 9), new Vector3(39.2f, 0, -15),
                new Vector3(13, 0, -23), new Vector3(-24, 0, -11),
                round == null ? new Vector3(-29, 0, 26) : new Vector3(-11, 0, 24),
                new Vector3(12, 0, 26)
            });
            police.GetComponent<NetworkObject>().Spawn();
            if (_coreCourse != null) item.SetNoiseListener(_police);
            round?.SetActors(this, _police, item);
            Debug.Log("CHASE_ARENA ready police=1 item=1 host-authoritative");
        }

        internal void SetMarketOfficer(CoreRound round, bool enabled)
        {
            var city = PursuitNeighborhood.Current;
            if (city == null || !round.IsServer) return;
            var old = round.PatrolOfficer;
            if ((old != null) == enabled) return;
            if (!enabled)
            {
                round.SetPatrolOfficer(null);
                old.NetworkObject.Despawn();
                return;
            }
            var post = MovementPlayground.HasArgument("-v3-start-b") ? city.Blocks(true, true)[3] : city.Post(true);
            var officer = Instantiate(_policePrefab, post.position, Quaternion.Euler(0, -32, 0)).GetComponent<PoliceNpc>();
            officer.MarketPatrol = true;
            officer.SetRoute(GetRoundPatrol());
            officer.NetworkObject.Spawn();
            round.SetPatrolOfficer(officer);
            if (!Application.isBatchMode) officer.gameObject.AddComponent<ChaseAudio>().Follow(officer);
        }

        private void AddLowBeam()
        {
            // Small comparison obstacle beside the promenade, shared by both movement profiles.
            var art = transform.Find("Boramae landscape playground/Art sample");
            var floor = transform.Find("Floor").GetComponent<Renderer>().sharedMaterial;
            var orange = art?.Find("Orange tunnel shell")?.GetComponent<Renderer>()?.sharedMaterial ?? floor;
            var teal = art?.Find("Teal deck edge west")?.GetComponent<Renderer>()?.sharedMaterial ?? floor;
            BeamPart("Low beam", new Vector3(-34, 4.55f, 50), new Vector3(1.2f, 0.7f, 9.2f), orange);
            for (int side = -1; side <= 1; side += 2)
                BeamPart("Low beam support", new Vector3(-34, 2.1f, 50 + side * 4.4f),
                    new Vector3(1.2f, 4.2f, 0.55f), teal);
        }

        private void BeamPart(string name, Vector3 position, Vector3 size, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(transform);
            part.transform.position = position;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        internal Vector3[] GetRoundPatrol()
        {
            if (_patrolWaypoints == null) return ElevatedPatrol;
            var route = new Vector3[_patrolWaypoints.childCount];
            for (int i = 0; i < route.Length; i++) route[i] = _patrolWaypoints.GetChild(i).position;
            return route;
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
            if (CompleteGameUI.Current != null) return;
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsConnectedClient) return;
            var player = network.LocalClient?.PlayerObject;
            if (player == null) return;
            var capture = player.GetComponent<PlayerCaptureState>();
            var round = CoreRound.Current;
            if (_experienceCourse)
            {
                bool improved = round?.ExperienceMovement.Value == true;
                string version = improved ? "PLAYER EXPERIENCE v1" : "BASELINE MOVEMENT";
                string controls = improved ? "Shift + W, then C: slide     Space: parkour" : "Shift: sprint     Space: parkour";
                GUI.Box(new Rect(Screen.width - 355, 15, 340, 52), version + "\n" + controls);
            }
            if (Pvp == null && !FreeMovement)
            {
                if (_police == null) _police = FindFirstObjectByType<PoliceNpc>();
                if (_police == null) return;
            }
            if (Pvp != null && round == null) return;
            if (FreeMovement)
                GUI.Box(new Rect(15, 35, 295, 48), NeighborhoodExperience.Current != null
                    ? "FREE MOVEMENT\nExplore the park and villa alleys"
                    : MovementPlayground.Instance != null ? "FREE MOVEMENT\nTeal alley: jump beside a wall at a sprint"
                    : "FREE MOVEMENT\nLow beam: north of the promenade");
            else if (round != null && !DrawRound(round, capture)) return;

            bool targeted = _police != null && _police.TargetClientId.Value == network.LocalClientId;
            string status = FreeMovement ? "" : Pvp != null ? PvpHint(capture, round) : capture.IsStunned ? "Caught! Item dropped" : _police.State.Value switch
            {
                PoliceState.Suspect => "SUSPICIOUS  /  Break line of sight",
                PoliceState.Found when targeted => "Spotted in the officer's line of sight",
                PoliceState.Found => "The officer spotted a teammate",
                PoliceState.Windup when targeted => "Grab incoming! Break sight or time your dodge",
                PoliceState.Grab when targeted => "Dodge!",
                PoliceState.Miss when targeted && _coreCourse != null => "You dodged! Use the opening",
                PoliceState.Miss => "Missed! Run past while police recovers",
                PoliceState.Investigate => "Police heard the thrown tin",
                PoliceState.CutOff => "Sight broken. Police is checking a likely exit",
                PoliceState.Chase when targeted => "Police is chasing you",
                PoliceState.Search => "Sight broken. Police is checking the last place seen",
                PoliceState.Released => "Trail lost. Police is returning to patrol",
                PoliceState.Patrol => "Police is patrolling",
                PoliceState.Waiting => "Police has not been dispatched",
                _ => "Stay out of sight"
            };
            if (!FreeMovement && (round == null || round.Status.Value.Phase == RoundPhase.Hunt))
                GUI.Box(new Rect(15, round == null ? 65 : 122, 470, 46), status);
            if (_coreCourse != null && !FreeMovement && NeighborhoodExperience.Current == null)
                GUI.Label(new Rect(19, 171, 450, 25), "E   Pick up or throw the noise tin");
            var parkour = player.GetComponent<PlayerMovement>().AvailableParkour;
            if (parkour.HasValue)
            {
                string action = parkour.Value switch
                {
                    VaultObstacle.MoveKind.Vault => "Vault",
                    VaultObstacle.MoveKind.Mantle => "Climb up",
                    _ => "Climb over"
                };
                bool jumpGrip = round?.PlaygroundMovement.Value == true;
                GUI.Box(new Rect(Screen.width * 0.5f - 112, Screen.height * 0.64f, 224, 28),
                    jumpGrip ? "SPACE   Jump to grab" : "SPACE   " + action);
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
                RoundPhase.Preparation when player.IsPlayerPolice => "Hold at the station until Hunt starts.",
                RoundPhase.Preparation => "Find a hiding place. Police has not been dispatched.",
                _ => "Survive until time runs out"
            };
            if (round.IsPvp && status.Phase is (RoundPhase.Lobby or RoundPhase.Result))
            {
                int police = 0;
                int thieves = 0;
                foreach (var candidate in FindObjectsByType<PlayerCaptureState>(FindObjectsSortMode.None))
                {
                    if (!candidate.IsSpawned) continue;
                    if (candidate.IsPlayerPolice) police++;
                    if (candidate.Role.Value == RoundRole.Thief) thieves++;
                }
                GUI.Box(new Rect(15, 122, 470, 70), $"Your role: {player.Role.Value}    Police {police}/1    Thieves {thieves}/3\n1 Police     2 Thief     0 Unassign\nOne officer and at least one thief to begin.");
            }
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

        private static string PvpHint(PlayerCaptureState player, CoreRound round)
        {
            if (!player.IsPlayerPolice) return "THIEF    E Item / rescue    SPACE Parkour";
            double left = player.GrabReadyAt.Value - round.NetworkManager.ServerTime.Time;
            return left > 0 ? $"POLICE    Grab recharges in {left:0.0}s" : "POLICE    F Grab near a visible thief";
        }
    }
}
