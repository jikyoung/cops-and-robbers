using System.Collections;
using Unity.AI.Navigation;
using Unity.Netcode;
using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    public sealed class ChaseArena : MonoBehaviour
    {
        [SerializeField] private GameObject _policePrefab;
        [SerializeField] private GameObject _itemPrefab;
        private PoliceNpc _police;

        private void Awake()
        {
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

        private void SpawnActors()
        {
            var item = Instantiate(_itemPrefab, new Vector3(-17, 0.6f, -15), Quaternion.identity);
            item.GetComponent<NetworkObject>().Spawn();
            var police = Instantiate(_policePrefab, new Vector3(10, 0, 8), Quaternion.identity);
            _police = police.GetComponent<PoliceNpc>();
            _police.SetRoute(new[] { new Vector3(10, 0, 8), new Vector3(20, 0, -10), new Vector3(-16, 0, 12), new Vector3(-14, 0, -10) });
            police.GetComponent<NetworkObject>().Spawn();
            Debug.Log("CHASE_ARENA ready police=1 item=1 host-authoritative");
        }

        private void OnGUI()
        {
            var network = NetworkManager.Singleton;
            if (network == null || !network.IsConnectedClient) return;
            if (_police == null) _police = FindFirstObjectByType<PoliceNpc>();
            var player = network.LocalClient?.PlayerObject;
            if (player == null || _police == null) return;
            var capture = player.GetComponent<PlayerCaptureState>();
            bool targeted = _police.TargetClientId.Value == network.LocalClientId;
            string status = capture.IsStunned ? "Caught! Item dropped" : _police.State.Value switch
            {
                PoliceState.Windup when targeted => "Grab incoming! Dodge sideways",
                PoliceState.Grab when targeted => "Dodge!",
                PoliceState.Miss => "Missed! Run past while police recovers",
                PoliceState.Chase when targeted => "Police is chasing you",
                PoliceState.Patrol => "Police is patrolling",
                _ => "Stay out of sight"
            };
            GUI.Box(new Rect(15, 65, 470, 58), status + "\nSpace: jump low barriers or climb the tall orange wall");
            if (player.GetComponent<PlayerMovement>().VaultReady)
                GUI.Box(new Rect(Screen.width * 0.5f - 86, Screen.height * 0.64f, 172, 28), "SPACE   Climb");
        }

        private void OnDestroy() => GetComponent<NavMeshSurface>()?.RemoveData();
    }
}
