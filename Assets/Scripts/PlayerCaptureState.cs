using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public enum RoundRole { Unassigned, Police, Thief }

[DefaultExecutionOrder(-1)]
public class PlayerCaptureState : NetworkBehaviour
{
    public readonly NetworkVariable<int> CaptureCount = new NetworkVariable<int>();
    public readonly NetworkVariable<double> StunnedUntil = new NetworkVariable<double>();
    public readonly NetworkVariable<bool> InRound = new NetworkVariable<bool>();
    public readonly NetworkVariable<bool> Detained = new NetworkVariable<bool>();
    public readonly NetworkVariable<double> RescueEndsAt = new NetworkVariable<double>();
    public readonly NetworkVariable<RoundRole> Role = new NetworkVariable<RoundRole>();
    public readonly NetworkVariable<double> GrabReadyAt = new NetworkVariable<double>();

    public bool IsPlayerPolice => Role.Value == RoundRole.Police;
    public bool CanUseItems => !BlocksActions && !IsPlayerPolice;

    public bool IsStunned => IsSpawned && NetworkManager.ServerTime.Time < StunnedUntil.Value;
    public bool BlocksActions => CoreRound.Current is { } round
        ? !InRound.Value || Detained.Value || round.Status.Value.Phase is RoundPhase.Lobby or RoundPhase.Result
            || (IsPlayerPolice && round.Status.Value.Phase == RoundPhase.Preparation)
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
        _interaction.InputBlocked = !CanUseItems;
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

    public bool CanBeCapturedAt(double now) => InRound.Value && !Detained.Value && !IsPlayerPolice && now >= _protectedUntil;

    public void ResetForRound(bool participating = true, Vector3? spawnOverride = null)
    {
        if (!IsServer) return;
        InRound.Value = participating;
        Detained.Value = false;
        CaptureCount.Value = 0;
        StunnedUntil.Value = 0;
        RescueEndsAt.Value = 0;
        GrabReadyAt.Value = 0;
        _protectedUntil = 0;
        if (participating)
            PlaceForRound(spawnOverride ?? _spawnPosition, spawnOverride.HasValue ? Quaternion.identity : _spawnRotation);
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
    public void RequestTrophyHoldRpc(bool held) => CoreRound.Current?.SetTrophyRequest(this, held);

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    public void RequestRescueRpc(bool held)
    {
        CoreRound.Current?.SetRescueRequest(this, held);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    public void SelectRoleRpc(RoundRole role) => CoreRound.Current?.TrySelectRole(this, role);

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    public void RequestGrabRpc() => CoreRound.Current?.TryPlayerGrab(this);

    internal void HandleGrabInput()
    {
        if (!IsSpawned || !IsOwner || !IsPlayerPolice || BlocksActions || CoreRound.Current?.IsPvp != true
            || NetworkManager.ServerTime.Time < GrabReadyAt.Value) return;
        RequestGrabRpc();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    public void ReportParkourRpc(VaultObstacle.MoveKind kind) => CoreRound.Current?.ReportParkour(this, kind);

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
