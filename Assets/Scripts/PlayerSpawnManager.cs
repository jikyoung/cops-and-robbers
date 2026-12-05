using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Approves connections and spawns players at designated spawn points.
/// </summary>
[DefaultExecutionOrder(-10)]
public class PlayerSpawnManager : MonoBehaviour
{
    [SerializeField] private Transform[] _spawnPoints;

    private readonly Dictionary<ulong, int> _slots = new Dictionary<ulong, int>();

    private void Start()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
        NetworkManager.Singleton.ConnectionApprovalCallback += OnApprove;
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        NetworkManager.Singleton.OnServerStopped += OnServerStopped;
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.ConnectionApprovalCallback -= OnApprove;
        NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        NetworkManager.Singleton.OnServerStopped -= OnServerStopped;
    }

    // Approve up to 4 players; tell NGO we handle spawning ourselves.
    private void OnApprove(NetworkManager.ConnectionApprovalRequest req, NetworkManager.ConnectionApprovalResponse res)
    {
        if (CompleteGameMode.Active && req.ClientNetworkId != NetworkManager.ServerClientId)
        {
            res.Approved = false;
            res.Reason = "혼자 플레이하는 게임입니다.";
            return;
        }
        int slot = -1;
        for (int i = 0; i < Mathf.Min(4, _spawnPoints.Length); i++)
            if (!_slots.ContainsValue(i)) { slot = i; break; }
        res.Approved = slot >= 0;
        res.CreatePlayerObject = false;
        if (res.Approved) _slots[req.ClientNetworkId] = slot;
        else res.Reason = "플레이어 자리가 가득 찼습니다.";
    }

    // Runs on server only — instantiate the player at the next available spawn point.
    private void OnClientConnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (!_slots.TryGetValue(clientId, out int spawnIndex)) return;
        Transform spawn = _spawnPoints[spawnIndex];
        var prefab = NetworkManager.Singleton.NetworkConfig.PlayerPrefab;
        if (prefab == null) { Debug.LogError("[SpawnManager] PlayerPrefab is null on NetworkConfig!"); return; }

        var go = Instantiate(prefab, spawn.position, spawn.rotation);
        var no = go.GetComponent<NetworkObject>();
        if (no == null) { Debug.LogError("[SpawnManager] Player prefab has no NetworkObject!"); return; }

        no.SpawnAsPlayerObject(clientId, destroyWithScene: true);

        var colour = go.GetComponent<PlayerColour>();
        if (colour != null) colour.PlayerIndex.Value = spawnIndex;
        Debug.Log($"PLAYER_SLOT connected={clientId} slot={spawnIndex} occupied={_slots.Count}");
    }

    private void OnClientDisconnected(ulong clientId) => _slots.Remove(clientId);

    private void OnServerStopped(bool _) => _slots.Clear();
}
