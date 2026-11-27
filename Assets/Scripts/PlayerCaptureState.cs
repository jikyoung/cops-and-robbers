using Unity.Netcode;
using UnityEngine;

// Prototype consequence: drop and a short stun, then resume. No jail/round rules yet.
public class PlayerCaptureState : NetworkBehaviour
{
    public NetworkVariable<int> CaptureCount = new NetworkVariable<int>();
    public NetworkVariable<double> StunnedUntil = new NetworkVariable<double>();
    public bool IsStunned => IsSpawned && NetworkManager.ServerTime.Time < StunnedUntil.Value;
    public bool CanBeCaught => IsSpawned && NetworkManager.ServerTime.Time >= StunnedUntil.Value + 3;

    private PlayerMovement _movement;
    private PlayerInteraction _interaction;

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
        _interaction = GetComponent<PlayerInteraction>();
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner) return;
        _movement.InputBlocked = IsStunned;
        _interaction.InputBlocked = IsStunned;
    }

    // Police contact calls this today; a future grab animation can call the same decision.
    public bool TryCapture()
    {
        if (!IsServer || !CanBeCaught) return false;
        StunnedUntil.Value = NetworkManager.ServerTime.Time + 2;
        CaptureCount.Value++;
        foreach (var spawned in NetworkManager.SpawnManager.SpawnedObjectsList)
            if (spawned.TryGetComponent<PickupItem>(out var item)) item.DropForCapture(OwnerClientId);
        Debug.Log($"CHASE_CAPTURE player={OwnerClientId} count={CaptureCount.Value}");
        return true;
    }
}
