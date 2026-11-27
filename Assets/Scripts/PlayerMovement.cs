using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Handles FPS movement, jumping, slamming, and camera look.
/// </summary>
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform _cameraPoint;
    [SerializeField] private Camera _playerCamera;
    [SerializeField] private CinemachineCamera _playerVCam;
    [SerializeField] private PlayerMovementSettings _settings;
    [SerializeField] private bool _vaultEnabled;

    private CharacterController _cc;
    private PlayerInteraction _interaction;
    private PlayerInput _playerInput;

    private InputAction _moveAction;
    private InputAction _lookAction;
    private InputAction _jumpAction;
    private InputAction _sprintAction;
    private InputAction _slamAction;

    private Vector3 _horizontalVelocity;
    private float _verticalVelocity;
    private float _cameraPitch;
    private bool _isPlaying;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private bool _slamming;
    private const float VaultDuration = 0.49f;
    private float _vaultTime;
    private Vector3 _vaultOrigin, _vaultRise, _vaultCross, _vaultLand;

    public Ray InteractRay { get; private set; }
    public bool InputBlocked { get; set; }
    public float InteractRange => _settings != null ? _settings.interactRange : 5f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Used only by the opt-in Phase 0 integration scenario, not normal player input.
    public void LookAtPointForProbe(Vector3 point)
    {
        Vector3 delta = point - _cameraPoint.position;
        transform.rotation = Quaternion.Euler(0, Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg, 0);
        _cameraPitch = Mathf.Clamp(-Mathf.Atan2(delta.y, new Vector2(delta.x, delta.z).magnitude) * Mathf.Rad2Deg, -80, 80);
        _cameraPoint.localEulerAngles = new Vector3(_cameraPitch, 0, 0);
        InteractRay = new Ray(_cameraPoint.position, _cameraPoint.forward);
    }
#endif

    private void Awake()
    {
        _cc = GetComponent<CharacterController>();
        _interaction = GetComponent<PlayerInteraction>();
        _playerInput = GetComponent<PlayerInput>();
    }

    public void StartPlaying()
    {
        EnableActions();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        StartCoroutine(BlendToPlayerCamera());
    }

    private void EnableActions()
    {
        if (_playerInput == null) return;
        _moveAction = _playerInput.actions["Move"];
        _lookAction = _playerInput.actions["Look"];
        _jumpAction = _playerInput.actions["Jump"];
        _sprintAction = _playerInput.actions["Sprint"];
        _slamAction = _playerInput.actions["Slam"];
        _moveAction?.Enable();
        _lookAction?.Enable();
        _jumpAction?.Enable();
        _sprintAction?.Enable();
        _slamAction?.Enable();
    }

    private IEnumerator BlendToPlayerCamera()
    {
        var mainCam = Camera.main;
        var brain = mainCam != null ? mainCam.GetComponent<CinemachineBrain>() : null;

        if (_playerVCam != null)
            _playerVCam.enabled = true;

        yield return null;

        if (brain != null)
        {
            float elapsed = 0f;
            while (brain.IsBlending && elapsed < 5f)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }

        if (brain != null) brain.enabled = false;
        if (mainCam != null) mainCam.enabled = false;

        if (mainCam != null && mainCam.TryGetComponent<AudioListener>(out var mainListener))
            mainListener.enabled = false;

        if (_playerCamera != null)
        {
            int fpvLayer = LayerMask.NameToLayer("FPV Cull");
            if (fpvLayer != -1)
                _playerCamera.cullingMask &= ~(1 << fpvLayer);

            _playerCamera.nearClipPlane = 0.1f;

            if (_playerCamera.TryGetComponent<UniversalAdditionalCameraData>(out var urpData))
                urpData.renderPostProcessing = false;

            _playerCamera.enabled = true;

            if (_playerCamera.TryGetComponent<AudioListener>(out var listener))
                listener.enabled = true;
        }

        _isPlaying = true;
    }

    private void Update()
    {
        if (!_isPlaying) return;

        HandleLook();
        InteractRay = new Ray(_cameraPoint.position, _cameraPoint.forward);
        if (InputBlocked)
        {
            _vaultTime = 0;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0;
            _jumpBufferTimer = 0;
            return;
        }
        HandleMovement();
    }

    private void HandleLook()
    {
        if (_lookAction == null || _settings == null) return;
        if (_interaction != null && _interaction.IsRotatingItem) return;

        var delta = _lookAction.ReadValue<Vector2>() * _settings.lookSensitivity;

        transform.Rotate(0f, delta.x, 0f);
        _cameraPitch = Mathf.Clamp(_cameraPitch - delta.y, -80f, 80f);
        _cameraPoint.localEulerAngles = new Vector3(_cameraPitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        if (_moveAction == null || _settings == null) return;

        bool grounded = _cc.isGrounded;
        float speed = (_sprintAction != null && _sprintAction.IsPressed()) ? _settings.sprintSpeed : _settings.walkSpeed;
        Vector3 inputDir = ReadMoveInput();

        if (_vaultTime > 0)
        {
            MoveThroughVault();
            return;
        }

        UpdateJumpTimers(grounded);

        bool canJump = _coyoteTimer > 0f;
        bool wantsJump = _jumpBufferTimer > 0f;

        if (_vaultEnabled && grounded && wantsJump && inputDir != Vector3.zero &&
            VaultObstacle.TryFindPath(_cc, inputDir, out _vaultRise, out _vaultCross, out _vaultLand))
        {
            _vaultOrigin = transform.position;
            _vaultTime = VaultDuration;
            _jumpBufferTimer = _coyoteTimer = _verticalVelocity = 0f;
            _horizontalVelocity = inputDir * _settings.walkSpeed * 0.65f;
            if (Debug.isDebugBuild) Debug.Log("CHASE_VAULT start");
            MoveThroughVault();
            return;
        }

        HandleJump(canJump, wantsJump);
        HandleSlam(grounded);
        HandleHorizontalMovement(grounded, wantsJump, inputDir, speed);
        HandleGravity(grounded);

        _cc.Move((_horizontalVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime);
    }

    private void MoveThroughVault()
    {
        _vaultTime = Mathf.Max(0, _vaultTime - Time.deltaTime);
        float progress = 1 - _vaultTime / VaultDuration;
        Vector3 offset;
        if (progress < 0.28f)
        {
            offset = Vector3.Lerp(Vector3.zero, _vaultRise, Mathf.SmoothStep(0, 1, progress / 0.28f));
        }
        else if (progress < 0.79f)
        {
            offset = Vector3.Lerp(_vaultRise, _vaultCross, Mathf.SmoothStep(0, 1, (progress - 0.28f) / 0.51f));
        }
        else
        {
            offset = Vector3.Lerp(_vaultCross, _vaultLand, Mathf.SmoothStep(0, 1, (progress - 0.79f) / 0.21f));
        }
        // Use the regular controller so a moving obstruction can still stop the vault.
        Vector3 next = _vaultOrigin + offset;
        _cc.Move(next - transform.position);
        if ((next - transform.position).sqrMagnitude > 0.2f)
        {
            _vaultTime = 0;
            _horizontalVelocity = Vector3.zero;
        }
    }

    private Vector3 ReadMoveInput()
    {
        var v = _moveAction.ReadValue<Vector2>();
        return (transform.right * v.x + transform.forward * v.y).normalized;
    }

    private void UpdateJumpTimers(bool grounded)
    {
        _coyoteTimer = grounded ? _settings.coyoteTime : _coyoteTimer - Time.deltaTime;

        if (_jumpAction != null && _jumpAction.WasPressedThisFrame())
            _jumpBufferTimer = _settings.jumpBufferTime;
        else
            _jumpBufferTimer -= Time.deltaTime;
    }

    private void HandleJump(bool canJump, bool wantsJump)
    {
        if (!canJump || !wantsJump) return;

        _verticalVelocity = _settings.jumpForce;
        _coyoteTimer = 0f;
        _jumpBufferTimer = 0f;
        _slamming = false;
    }

    private void HandleSlam(bool grounded)
    {
        if (grounded) { _slamming = false; return; }

        if (!_slamming && _slamAction.WasPressedThisFrame())
        {
            _verticalVelocity = -_settings.slamForce;
            _slamming = true;
        }
    }

    private void HandleHorizontalMovement(bool grounded, bool wantsJump, Vector3 inputDir, float speed)
    {
        if (grounded)
        {
            if (!wantsJump)
                _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, inputDir * speed, Time.deltaTime * 14f);
        }
        else
        {
            if (inputDir != Vector3.zero)
                _horizontalVelocity += inputDir * (speed * 3.6f * Time.deltaTime);

            _horizontalVelocity = Vector3.ClampMagnitude(_horizontalVelocity, _settings.airSpeedMax);
        }
    }

    private void HandleGravity(bool grounded)
    {
        if (grounded && _verticalVelocity < 0f) { _verticalVelocity = -1f; return; }
        if (grounded) return;

        float mult = _slamming
            ? _settings.gravityScale
            : _settings.gravityScale * (_verticalVelocity < 0f ? _settings.fallGravityMult : 1f);

        _verticalVelocity += Physics.gravity.y * mult * Time.deltaTime;
    }
}
