using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

[DefaultExecutionOrder(-1)]
public class PlayerCaptureState : NetworkBehaviour
{
    public readonly NetworkVariable<int> CaptureCount = new NetworkVariable<int>();
    public readonly NetworkVariable<double> StunnedUntil = new NetworkVariable<double>();
    public readonly NetworkVariable<bool> InRound = new NetworkVariable<bool>();
    public readonly NetworkVariable<bool> Detained = new NetworkVariable<bool>();
    public readonly NetworkVariable<double> RescueEndsAt = new NetworkVariable<double>();

    public bool IsStunned => IsSpawned && NetworkManager.ServerTime.Time < StunnedUntil.Value;
    public bool BlocksActions => CoreRound.Current is { } round
        ? !InRound.Value || Detained.Value || round.Status.Value.Phase is RoundPhase.Lobby or RoundPhase.Result
        : IsStunned;

    public bool CanBeCaught => IsSpawned && (CoreRound.Current is { } round
        ? round.IsHuntOpen && CanBeCapturedAt(NetworkManager.ServerTime.Time)
        : NetworkManager.ServerTime.Time >= StunnedUntil.Value + 3);

    private PlayerMovement _movement;
    private PlayerInteraction _interaction;
    private Vector3 _spawnPosition;
    private Quaternion _spawnRotation;
    private double _protectedUntil;

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
        _interaction = GetComponent<PlayerInteraction>();
    }

    public override void OnNetworkSpawn()
    {
        _spawnPosition = transform.position;
        _spawnRotation = transform.rotation;
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner) return;
        _movement.InputBlocked = BlocksActions;
        _interaction.InputBlocked = BlocksActions;
    }

    public bool TryCapture()
    {
        if (!IsServer || !CanBeCaught) return false;
        if (CoreRound.Current is { } round) return round.TryDetain(this);

        StunnedUntil.Value = NetworkManager.ServerTime.Time + 2;
        CaptureCount.Value++;
        foreach (var spawned in NetworkManager.SpawnManager.SpawnedObjectsList)
            if (spawned.TryGetComponent<PickupItem>(out var item)) item.DropForCapture(OwnerClientId);
        Debug.Log($"CHASE_CAPTURE player={OwnerClientId} count={CaptureCount.Value}");
        return true;
    }

    public bool CanBeCapturedAt(double now) => InRound.Value && !Detained.Value && now >= _protectedUntil;

    public void ResetForRound()
    {
        if (!IsServer) return;
        InRound.Value = true;
        Detained.Value = false;
        CaptureCount.Value = 0;
        StunnedUntil.Value = 0;
        RescueEndsAt.Value = 0;
        _protectedUntil = 0;
        PlaceForRound(_spawnPosition, _spawnRotation);
    }

    public void Detain(Vector3 position)
    {
        if (!IsServer) return;
        Detained.Value = true;
        RescueEndsAt.Value = 0;
        CaptureCount.Value++;
        PlaceForRound(position, Quaternion.Euler(0, 180, 0));
        Debug.Log($"ROUND_DETAIN player={OwnerClientId} count={CaptureCount.Value}");
    }

    public void ReleaseFromJail(Vector3 position, double protectedUntil)
    {
        if (!IsServer) return;
        _protectedUntil = protectedUntil;
        Detained.Value = false;
        PlaceForRound(position, Quaternion.Euler(0, 180, 0));
    }

    public void SetRescueEnd(double when)
    {
        if (IsServer) RescueEndsAt.Value = when;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    public void RequestRescueRpc(bool held)
    {
        CoreRound.Current?.SetRescueRequest(this, held);
    }

    private void PlaceForRound(Vector3 position, Quaternion rotation)
    {
        if (!IsOwner) transform.SetPositionAndRotation(position, rotation);
        PlaceOwnerRpc(position, rotation);
    }

    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    private void PlaceOwnerRpc(Vector3 position, Quaternion rotation)
    {
        _movement.ResetAfterRoundPlacement();
        var controller = GetComponent<CharacterController>();
        controller.enabled = false;
        GetComponent<NetworkTransform>().Teleport(position, rotation, transform.localScale);
        controller.enabled = true;
    }
}
