using CopsAndRobbers.Phase0;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

/// <summary>
/// Networked item that can be picked up, held, and dropped by players.
/// </summary>
public class PickupItem : NetworkBehaviour
{
    [SerializeField]
    private float _holdDistance = 3f;

    // Must clear the holder's world-scale capsule radius (~1.6 m at scale 3.19).
    [SerializeField]
    private float _minHoldDistance = 1.8f;

    // Drop the item automatically if it is jammed at minimum distance for this long.
    [SerializeField]
    private float _stuckDropTime = 0.5f;

    public NetworkVariable<ulong> HeldBy = new NetworkVariable<ulong>(
        ulong.MaxValue,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    private Rigidbody _rb;
    private Collider _col;
    private Quaternion _heldRotation = Quaternion.identity;
    private Transform _holderCamPoint;

    // Root of the holding player — used to exclude the holder from surface raycasts.
    private GameObject _holderRoot;

    private float _currentDist;
    private float _distVelocity;
    private float _stuckTimer;
    private PoliceNpc _noiseListener;
    private float _impactUntil;
    private AudioSource _impactSource;
    private AudioClip _impactClip;

    internal void SetNoiseListener(PoliceNpc police) => _noiseListener = police;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _col = GetComponent<Collider>();
        _currentDist = _holdDistance;
    }

    public override void OnNetworkSpawn()
    {
        HeldBy.OnValueChanged += OnHeldByChanged;
        OnHeldByChanged(ulong.MaxValue, HeldBy.Value);
        if (CoreExperienceCourse.Current != null && !Application.isBatchMode) CreateTinAudio();
    }

    public override void OnNetworkDespawn()
    {
        HeldBy.OnValueChanged -= OnHeldByChanged;
        if (_impactClip != null) Destroy(_impactClip);
        if (_impactSource != null) Destroy(_impactSource);
    }

    private void OnHeldByChanged(ulong previous, ulong current)
    {
        bool held = current != ulong.MaxValue;

        _col.enabled = !held;
        if (held) _impactUntil = 0;

        if (held && !_rb.isKinematic)
        {
            // Clear velocities before making kinematic — Unity 6 blocks writes on kinematic bodies.
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        // NetworkTransform replicates server physics; clients must not simulate a second body.
        _rb.isKinematic = held || !IsServer;
        _rb.interpolation = held ? RigidbodyInterpolation.None
                                 : RigidbodyInterpolation.Interpolate;
    }

    private void LateUpdate()
    {
        if (!IsServer || HeldBy.Value == ulong.MaxValue) return;

        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(HeldBy.Value, out var client)
            || client.PlayerObject == null)
        {
            Release(false);
            return;
        }

        var camPoint = _holderCamPoint != null ? _holderCamPoint : client.PlayerObject.transform;
        var origin = camPoint.position;
        var forward = camPoint.forward;

        // RaycastAll so we can skip hits on the holder's own body before checking geometry.
        float rawTarget = _holdDistance;
        var hits = Physics.RaycastAll(origin, forward, _holdDistance);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var h in hits)
        {
            if (_holderRoot != null && h.collider.transform.IsChildOf(_holderRoot.transform))
                continue;

            rawTarget = Mathf.Max(h.distance - 0.15f, _minHoldDistance);
            break;
        }

        // Auto-drop when jammed at minimum distance — item is stuck against geometry.
        if (rawTarget <= _minHoldDistance + 0.01f)
        {
            _stuckTimer += Time.deltaTime;
            if (_stuckTimer >= _stuckDropTime)
            {
                Release(false);
                return;
            }
        }
        else
        {
            _stuckTimer = 0f;
        }

        // Shrink quickly when approaching a surface, expand slowly when clearing one.
        float smoothTime = rawTarget < _currentDist ? 0.04f : 0.3f;
        _currentDist = Mathf.SmoothDamp(_currentDist, rawTarget, ref _distVelocity, smoothTime);

        transform.position = origin + forward * _currentDist;
        transform.rotation = client.PlayerObject.transform.rotation * _heldRotation;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void SetHeldRotationRpc(Quaternion rotation, RpcParams rpcParams = default)
    {
        if (HeldBy.Value == ulong.MaxValue || HeldBy.Value != rpcParams.Receive.SenderClientId || HolderBlocked()) return;
        float magnitude = Quaternion.Dot(rotation, rotation);
        if (float.IsNaN(magnitude) || float.IsInfinity(magnitude) || magnitude < 0.0001f) return;
        _heldRotation = rotation.normalized;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void PickUpRpc(RpcParams rpcParams = default)
    {
        if (HeldBy.Value != ulong.MaxValue) return;
        ulong clientId = rpcParams.Receive.SenderClientId;
        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client)
            || client.PlayerObject == null) return;

        // A player may hold one item. Validate range and occlusion against the server's view.
        foreach (var spawned in NetworkManager.SpawnManager.SpawnedObjectsList)
            if (spawned.TryGetComponent<PickupItem>(out var other) && other.HeldBy.Value == clientId) return;
        var player = client.PlayerObject;
        if (player.TryGetComponent<PlayerCaptureState>(out var capture) && !capture.CanUseItems) return;
        var cameraPoint = player.transform.Find("CameraPoint");
        var movement = player.GetComponent<PlayerMovement>();
        if (cameraPoint == null || movement == null) return;
        var ray = new Ray(cameraPoint.position, cameraPoint.forward);
        if (PlayerInteraction.FindPickupTarget(ray, movement.InteractRange + 0.25f, player.transform) != this)
        {
            if (Debug.isDebugBuild && CoreRound.Current?.IsPvp == true)
                Debug.Log($"PVP_ITEM_AIM rejected actor={clientId} eye={ray.origin:F2} forward={ray.direction:F2} item={transform.position:F2}");
            return;
        }

        _holderCamPoint = cameraPoint;
        _holderRoot = client.PlayerObject.gameObject;
        _currentDist = _holdDistance;
        _distVelocity = 0f;
        _stuckTimer = 0f;
        HeldBy.Value = clientId;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void DropRpc(RpcParams rpcParams = default)
    {
        if (HeldBy.Value == ulong.MaxValue || HeldBy.Value != rpcParams.Receive.SenderClientId || HolderBlocked()) return;
        Release(true);
    }

    private bool HolderBlocked()
    {
        return NetworkManager.ConnectedClients.TryGetValue(HeldBy.Value, out var holder)
            && holder.PlayerObject != null && holder.PlayerObject.TryGetComponent<PlayerCaptureState>(out var capture)
            && !capture.CanUseItems;
    }

    public void ResetForRound(Vector3 position)
    {
        if (!IsServer) return;
        if (HeldBy.Value != ulong.MaxValue) Release(false);
        _impactUntil = 0;
        _rb.position = position;
        _rb.rotation = Quaternion.identity;
        _rb.linearVelocity = _rb.angularVelocity = Vector3.zero;
        GetComponent<NetworkTransform>().Teleport(position, Quaternion.identity, transform.localScale);
    }

    private void Release(bool throwItem)
    {
        Vector3 throwDir = _holderCamPoint != null ? _holderCamPoint.forward : Vector3.forward;

        _holderCamPoint = null;
        _holderRoot = null;
        _heldRotation = Quaternion.identity;
        _stuckTimer = 0f;
        HeldBy.Value = ulong.MaxValue;
        if (!throwItem) return;
        _rb.AddForce(throwDir * 4f, ForceMode.Impulse);
        if (_noiseListener != null) _impactUntil = Time.time + 2.5f;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsServer || _impactUntil <= Time.time || collision.relativeVelocity.sqrMagnitude < 4f
            || collision.contactCount == 0 || collision.collider.attachedRigidbody != null
            || collision.collider.GetComponentInParent<NetworkObject>() != null) return;
        _impactUntil = 0;
        Vector3 hit = collision.GetContact(0).point;
        Debug.Log($"CORE_TIN impact={hit:F2}");
        _noiseListener.HearImpact(hit);
        CoreRound.Current?.PatrolOfficer?.HearImpact(hit);
        PlayTinImpactRpc();
    }

    [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
    private void PlayTinImpactRpc()
    {
        if (_impactSource != null) _impactSource.PlayOneShot(_impactClip, 0.58f);
    }

    private void CreateTinAudio()
    {
        const int rate = 22050;
        var samples = new float[rate / 5];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float phase = 2 * Mathf.PI * t;
            float attack = Mathf.Clamp01(t * 650f);
            samples[i] = attack * Mathf.Exp(-t * 29f) * (0.33f * Mathf.Sin(phase * 674f)
                + 0.22f * Mathf.Sin(phase * 1119f) + 0.11f * Mathf.Sin(phase * 1792f));
        }
        _impactClip = AudioClip.Create("Tin impact", samples.Length, 1, rate, false);
        _impactClip.SetData(samples, 0);
        _impactSource = gameObject.AddComponent<AudioSource>();
        _impactSource.spatialBlend = 1;
        _impactSource.minDistance = 2.5f;
        _impactSource.maxDistance = 32f;
        _impactSource.playOnAwake = false;
    }

    public void DropForCapture(ulong playerId)
    {
        if (IsServer && HeldBy.Value == playerId) Release(false);
    }
}
