using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Bridges PlayerMovement with NGO ownership and game state events.
/// </summary>
public class PlayerNetworkBridge : NetworkBehaviour
{
    public readonly NetworkVariable<bool> SlideLow = new NetworkVariable<bool>(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public readonly NetworkVariable<bool> PlaygroundSlideActive = new NetworkVariable<bool>(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    internal readonly NetworkVariable<PlaygroundAirPose> AirPose = new NetworkVariable<PlaygroundAirPose>(
        PlaygroundAirPose.Grounded, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    internal readonly NetworkVariable<Vector3> ParkourWallNormal = new NetworkVariable<Vector3>(
        Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    private PlayerMovement _movement;

    private void Awake() => _movement = GetComponent<PlayerMovement>();

    /// <summary>
    /// Handling logic for not allowing the player to roam in the menu state.
    /// </summary>
    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
        {
            // Remote players must be on Default layer so other FPS cameras can see them.
            int defaultLayer = LayerMask.NameToLayer("Default");
            foreach (var t in GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = defaultLayer;

            var pi = GetComponent<PlayerInput>();
            if (pi != null) pi.enabled = false;

            _movement.enabled = false;
            SlideLow.OnValueChanged += OnSlidePoseChanged;
            _movement.ApplySlideCapsule(SlideLow.Value && CoreRound.Current?.ExperienceMovement.Value == true);
            return;
        }

        GameManager.OnGameStarted += _movement.StartPlaying;

        // Already playing (e.g. reconnect or late spawn).
        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState.Value == GameState.Playing)
            _movement.StartPlaying();
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner)
        {
            SlideLow.OnValueChanged -= OnSlidePoseChanged;
            _movement.ApplySlideCapsule(false);
            return;
        }
        GameManager.OnGameStarted -= _movement.StartPlaying;
    }

    private void OnSlidePoseChanged(bool previous, bool current)
        => _movement.ApplySlideCapsule(current && CoreRound.Current?.ExperienceMovement.Value == true);
}
