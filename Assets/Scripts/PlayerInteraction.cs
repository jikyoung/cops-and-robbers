using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Handles player input for picking up, dropping, and rotating held items.
/// </summary>
[DefaultExecutionOrder(1)]
public class PlayerInteraction : NetworkBehaviour
{
    [SerializeField]
    private float _rotateSensitivity = 0.15f;

    private PlayerMovement _movement;
    private PickupItem _heldItem;
    private Quaternion _heldRotation = Quaternion.identity;

    private PlayerCaptureState _capture;
    private bool _rescueHeld;
    private bool _trophyHeld;

    public PickupItem HeldItem => _heldItem;
    public bool InputBlocked { get; set; }

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
        _capture = GetComponent<PlayerCaptureState>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) enabled = false;
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner) return;
        var input = _movement.ReadCharacterInput();
        RefreshHeldItem();
        if (_trophyHeld && (!input.IsHeld(CharacterButton.Interact) || InputBlocked || CoreRound.Current?.CanStealTrophy(_capture) != true))
        {
            _trophyHeld = false;
            _capture.RequestTrophyHoldRpc(false);
        }
        if (_rescueHeld && (!input.IsHeld(CharacterButton.Interact) || InputBlocked || CoreRound.Current?.CanRescue(_capture) != true))
        {
            _rescueHeld = false;
            _capture.RequestRescueRpc(false);
        }
        if (InputBlocked) return;
        if (input.WasPressed(CharacterButton.Interact)) HandleInteract();
        if (input.IsHeld(CharacterButton.RotateItem) && _heldItem != null) RotateItem(input.LookDelta);
    }

    private void HandleInteract()
    {
        if (CoreRound.Current?.CanStealTrophy(_capture) == true)
        {
            _trophyHeld = true;
            _capture.RequestTrophyHoldRpc(true);
            return;
        }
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
        if (!IsSpawned || !IsOwner || InputBlocked || _capture?.CanUseItems == false) return;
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
        var direct = FirstSolid(ray, range, playerRoot);
        var hitItem = direct != null ? direct.GetComponentInParent<PickupItem>() : null;
        if (hitItem != null || !CompleteGameMode.Active) return hitItem;
        var tin = CoreRound.Current?.RoundTin;
        if (tin == null || !tin.IsSpawned || tin.HeldBy.Value != ulong.MaxValue) return null;

        Vector3 centre = tin.GetComponent<Collider>().bounds.center;
        Vector3 offset = centre - ray.origin;
        float distance = offset.magnitude;
        if (distance < 0.01f || distance > Mathf.Min(12f, range)) return null;
        var movement = playerRoot.GetComponent<PlayerMovement>();
        var camera = movement != null ? movement.ActivePlaygroundCamera : null;
        var view = camera != null ? camera.ViewportPointToRay(new Vector3(0.5f, 0.5f)) : ray;
        Vector3 flat = Vector3.ProjectOnPlane(offset, Vector3.up);
        bool atFeet = flat.sqrMagnitude < 3.6f * 3.6f && Vector3.Dot(flat, playerRoot.forward) >= 0;
        if (!atFeet && Vector3.Angle(view.direction, centre - view.origin) > 13f) return null;
        var visible = FirstSolid(new Ray(ray.origin, offset / distance), distance + 0.1f, playerRoot);
        return visible != null && visible.GetComponentInParent<PickupItem>() == tin ? tin : null;
    }

    private static Collider FirstSolid(Ray ray, float range, Transform playerRoot)
    {
        var hits = Physics.RaycastAll(ray, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.collider.transform.IsChildOf(playerRoot)) continue;
            return hit.collider;
        }
        return null;
    }

    private void DropItem()
    {
        _heldItem.DropRpc();
        RefreshHeldItem();
    }

    private void RotateItem(Vector2 lookDelta)
    {
        var delta = lookDelta * _rotateSensitivity;

        _heldRotation = Quaternion.AngleAxis(delta.x, Vector3.up)
                      * Quaternion.AngleAxis(-delta.y, Vector3.right)
                      * _heldRotation;

        _heldItem.SetHeldRotationRpc(_heldRotation);
    }
}
