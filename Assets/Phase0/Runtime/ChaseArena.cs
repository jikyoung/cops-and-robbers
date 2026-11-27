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
            if (!NetworkManager.Singleton.IsServer) yield break;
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
            string status = capture.IsStunned ? "CAUGHT! Dropped item. 2-second prototype stun." :
                _police.TargetClientId.Value == network.LocalClientId ? "POLICE CHASING YOU - Shift to sprint, use cover!" : "Police patrolling / searching";
            GUI.Box(new Rect(15, 65, 650, 75), status + $"\nCaught: {capture.CaptureCount.Value} | Blue: patrol, Red: chase\nWASD / Shift / Space / E | No jail or victory rules yet");
        }

        private void OnDestroy() => GetComponent<NavMeshSurface>()?.RemoveData();
    }
}
