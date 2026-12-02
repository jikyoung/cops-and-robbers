using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles player input for picking up, dropping, and rotating held items.
/// </summary>
public class PlayerInteraction : NetworkBehaviour
{
    [SerializeField]
    private float _rotateSensitivity = 0.15f;

    private PlayerMovement _movement;
    private PickupItem _heldItem;
    private Quaternion _heldRotation = Quaternion.identity;

    // Per-player input actions — MPPM-safe.
    private InputAction _interactAction;
    private InputAction _rotateAction;
    private PlayerCaptureState _capture;
    private bool _rescueHeld;

    public bool IsRotatingItem { get; private set; }
    public PickupItem HeldItem => _heldItem;
    public bool InputBlocked { get; set; }

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
        _capture = GetComponent<PlayerCaptureState>();

        // Right-click item rotation is not in the shared asset — bind inline.
        _rotateAction = new InputAction("RotateItem", InputActionType.Button);
        _rotateAction.AddBinding("<Mouse>/rightButton");
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            enabled = false;
            return;
        }

        var playerInput = GetComponent<PlayerInput>();
        _interactAction = playerInput.actions["Interact"];
        _interactAction.Enable();
        _rotateAction.Enable();
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner)
        {
            _rotateAction?.Disable();
        }
        _rotateAction?.Dispose();
    }

    private void Update()
    {
        RefreshHeldItem();
        if (_rescueHeld && (!_interactAction.IsPressed() || InputBlocked || CoreRound.Current?.CanRescue(_capture) != true))
        {
            _rescueHeld = false;
            _capture.RequestRescueRpc(false);
        }
        if (InputBlocked) { IsRotatingItem = false; return; }
        HandlePickup();
        HandleItemRotation();
    }

    private void HandlePickup()
    {
        if (_interactAction == null) return;
        if (!_interactAction.WasPressedThisFrame()) return;
        if (CoreRound.Current?.CanRescue(_capture) == true)
        {
            _rescueHeld = true;
            _capture.RequestRescueRpc(true);
            return;
        }
        if (Debug.isDebugBuild) Debug.Log($"PHASE0_INTERACT owner={OwnerClientId} held={_heldItem != null}");
        Interact();
    }

    public void Interact()
    {
        if (!IsSpawned || !IsOwner || InputBlocked || _capture?.BlocksActions == true) return;
        RefreshHeldItem();
        if (_heldItem != null)
            DropItem();
        else
            TryPickUp();
    }

    private void TryPickUp()
    {
        var item = FindPickupTarget(_movement.InteractRay, _movement.InteractRange, transform);
        if (item == null) return;

        item.PickUpRpc();
        RefreshHeldItem();
    }

    // Only the replicated server decision establishes possession, including automatic drops.
    private void RefreshHeldItem()
    {
        if (_heldItem != null && _heldItem.IsSpawned && _heldItem.HeldBy.Value == OwnerClientId) return;
        _heldItem = null;
        _heldRotation = Quaternion.identity;
        IsRotatingItem = false;
        if (!IsSpawned) return;
        foreach (var spawned in NetworkManager.SpawnManager.SpawnedObjectsList)
        {
            if (spawned.TryGetComponent<PickupItem>(out var item) && item.HeldBy.Value == OwnerClientId)
            {
                _heldItem = item;
                break;
            }
        }
    }

    // Ignore only this player's colliders. Other players and walls still block the ray.
    public static PickupItem FindPickupTarget(Ray ray, float range, Transform playerRoot)
    {
        var hits = Physics.RaycastAll(ray, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.collider.transform.IsChildOf(playerRoot)) continue;
            return hit.collider.GetComponentInParent<PickupItem>();
        }
        return null;
    }

    private void DropItem()
    {
        _heldItem.DropRpc();
        RefreshHeldItem();
    }

    private void HandleItemRotation()
    {
        IsRotatingItem = _heldItem != null && _rotateAction != null && _rotateAction.IsPressed();

        if (!IsRotatingItem) return;

        // TODO: wire Look delta through if needed.
        var mouseAction = GetComponent<PlayerInput>()?.actions["Look"];
        if (mouseAction == null) return;

        var delta = mouseAction.ReadValue<Vector2>() * _rotateSensitivity;

        _heldRotation = Quaternion.AngleAxis(delta.x, Vector3.up)
                      * Quaternion.AngleAxis(-delta.y, Vector3.right)
                      * _heldRotation;

        _heldItem.SetHeldRotationRpc(_heldRotation);
    }
}
