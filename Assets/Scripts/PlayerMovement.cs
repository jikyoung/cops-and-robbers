using CopsAndRobbers.Phase0;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Handles FPS movement, jumping, slamming, and camera look.
/// </summary>
public partial class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform _cameraPoint;
    [SerializeField] private Camera _playerCamera;
    [SerializeField] private CinemachineCamera _playerVCam;
    [SerializeField] private PlayerMovementSettings _settings;
    [SerializeField] private bool _vaultEnabled;

    private CharacterController _cc;
    private PlayerInteraction _interaction;
    private PlayerCaptureState _capture;
    private PlayerInput _playerInput;
    private PlayerNetworkBridge _networkBridge;
    private ICharacterInputSource _humanInput;
    private ICharacterInputSource _inputOverride;
    private CharacterInputFrame _inputFrame;
    private int _sampledFrame = -1;

    private Vector3 _horizontalVelocity;
    private float _verticalVelocity;
    private float _cameraPitch;
    private bool _isPlaying;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private bool _slamming;
    private bool _jumpedForParkour;
    private float _vaultDuration;
    private float _vaultTime;
    private float _nextVaultHint;
    private Vector3 _vaultOrigin;
    private VaultObstacle.Path _vaultPath;
    private VaultHands _vaultHands;

    public Ray InteractRay { get; private set; }
    public bool InputBlocked { get; set; }
    public VaultObstacle.MoveKind? AvailableParkour { get; private set; }
    public bool VaultReady => AvailableParkour.HasValue;
    public bool IsVaulting => _vaultTime > 0;
    public bool HasPlantedVaultHands => _vaultHands != null && _vaultHands.Planted;
    public float InteractRange => _settings != null ? _settings.interactRange : 5f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    internal PlayerMovementSettings SettingsForProbe => _settings;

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
        _capture = GetComponent<PlayerCaptureState>();
        _playerInput = GetComponent<PlayerInput>();
        _networkBridge = GetComponent<PlayerNetworkBridge>();
        InitializeExperienceMovement();
    }

    public void ResetAfterRoundPlacement()
    {
        if (IsVaulting) EndVault(false);
        ResetExperienceMovement();
        ResetPlaygroundMotion();
        _horizontalVelocity = Vector3.zero;
        _verticalVelocity = _coyoteTimer = _jumpBufferTimer = _cameraPitch = 0;
        _slamming = false;
        _jumpedForParkour = false;
        AvailableParkour = null;
        _nextVaultHint = 0;
        _cameraPoint.localRotation = Quaternion.identity;
    }

    public void StartPlaying()
    {
        if (_humanInput == null && _playerInput != null)
            _humanInput = new HumanCharacterInput(_playerInput);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        StartCoroutine(BlendToPlayerCamera());
    }

    /// <summary>Sets the owner's input source for subsequent frames. Null restores local human input.</summary>
    public bool TrySetInputSource(ICharacterInputSource source)
    {
        if (_networkBridge != null && (!_networkBridge.IsSpawned || !_networkBridge.IsOwner)) return false;
        _inputOverride = source;
        return true;
    }

    internal CharacterInputFrame ReadCharacterInput()
    {
        if (!_isPlaying || CompleteGameUI.BlocksInput) return default;
        if (_sampledFrame != Time.frameCount)
        {
            _sampledFrame = Time.frameCount;
            _inputFrame = (_inputOverride ?? _humanInput)?.ReadFrame() ?? default;
        }
        return _inputFrame;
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
        if (!_isPlaying || CompleteGameUI.BlocksInput) return;

        var input = ReadCharacterInput();
        HandleLook(input);
        if (!UsesExperienceMovement)
            InteractRay = new Ray(_cameraPoint.position, _cameraPoint.forward);
        if (InputBlocked)
        {
            if (IsVaulting) EndVault(false);
            AvailableParkour = null;
            _horizontalVelocity = Vector3.zero;
            ResetPlaygroundMotion();
            _verticalVelocity = 0;
            _jumpBufferTimer = 0;
            _jumpedForParkour = false;
            if (UsesExperienceMovement)
            {
                _slideTime = 0;
                SyncPlaygroundPresentation();
                if (IsLow && CanStand()) SetSlideLow(false);
                UpdateExperienceCamera();
                InteractRay = new Ray(_cameraPoint.position, _cameraPoint.forward);
            }
            return;
        }
        HandleMovement(input);
        SyncPlaygroundPresentation();
        if (UsesExperienceMovement)
        {
            UpdateExperienceCamera();
            InteractRay = new Ray(_cameraPoint.position, _cameraPoint.forward);
        }
        if (input.WasPressed(CharacterButton.Grab)) _capture?.HandleGrabInput();
    }

    private void HandleLook(CharacterInputFrame input)
    {
        if (_settings == null) return;
        if (_interaction != null && !_interaction.InputBlocked && _interaction.HeldItem != null &&
            input.IsHeld(CharacterButton.RotateItem)) return;

        var delta = input.LookDelta * (_settings.lookSensitivity * CompleteGameUI.MouseMultiplier);

        transform.Rotate(0f, delta.x, 0f);
        _cameraPitch = Mathf.Clamp(_cameraPitch - delta.y, -80f, 80f);
        _cameraPoint.localEulerAngles = new Vector3(_cameraPitch, 0f, 0f);
    }

    private void HandleMovement(CharacterInputFrame input)
    {
        if (_settings == null || (_inputOverride == null && _humanInput == null)) return;

        bool grounded = _cc.isGrounded;
        if (CompleteGameMode.Active) UpdateParkourIntent(grounded, input);
        if (MovementWorldFoundation.Active) _cc.stepOffset = grounded && !IsLow ? 0.50f : 0.035f;
        float speedMultiplier = _capture?.IsPlayerPolice == true ? 1.1f : 1f;
        float sprintSpeed = (UsesPlaygroundMovement ? Playground.SprintSpeed : _settings.sprintSpeed) * speedMultiplier;
        bool sprint = input.IsHeld(CharacterButton.Sprint);
        float speed = sprint ? sprintSpeed : (UsesPlaygroundMovement ? Playground.WalkSpeed : _settings.walkSpeed) * speedMultiplier;
        Vector3 inputDir = (transform.right * input.Move.x + transform.forward * input.Move.y).normalized;

        if (MovementWorldFoundation.CoreFun && !grounded && sprint && input.WasPressed(CharacterButton.Slide))
            _landingSlideUntil = Time.time + 0.16f;

        if (_vaultTime > 0)
        {
            if (_vaultTime <= _settings.jumpBufferTime) UpdateJumpTimers(false, input);
            MoveThroughVault();
            return;
        }

        if (UsesPlaygroundMovement && MoveOnPlaygroundWall(grounded, sprint, inputDir, input)) return;

        if (UsesExperienceMovement)
        {
            if (!IsLow && grounded && sprint && input.Move.y > 0.25f && Time.time >= _nextSlide
                && (input.WasPressed(CharacterButton.Slide) || MovementWorldFoundation.CoreFun && Time.time <= _landingSlideUntil)
                && Vector3.Dot(_horizontalVelocity, transform.forward) >= sprintSpeed * 0.76f)
                StartSlide();
            if (IsLow)
            {
                if (!UsesPlaygroundMovement || !TryJumpFromPlaygroundSlide(grounded, input))
                {
                    MoveWhileLow(grounded, inputDir);
                    return;
                }
            }
        }

        UpdateJumpTimers(grounded, input);
        if (grounded) _jumpedForParkour = false;

        bool canJump = _coyoteTimer > 0f;
        bool wantsJump = _jumpBufferTimer > 0f;

        Vector3 vaultIntent = inputDir == Vector3.zero ? transform.forward : inputDir;
        bool canVault = _vaultEnabled && (grounded || (canJump && _verticalVelocity <= 0));
        bool canGrabInAir = _vaultEnabled && _jumpedForParkour && _verticalVelocity > 0;
        bool playground = UsesPlaygroundMovement;
        bool tryParkour = playground ? canGrabInAir && !grounded && CanReachPlaygroundLedge(inputDir, input)
            : (canVault && wantsJump) || (canGrabInAir && (wantsJump || input.IsHeld(CharacterButton.Jump)));
        bool hasVault = tryParkour && (playground
            ? VaultObstacle.TryFindJumpGripPath(_cc, vaultIntent, _takeoffFeet, _ordinaryJumpClearance, out _vaultPath)
            : VaultObstacle.TryFindPath(_cc, vaultIntent, out _vaultPath));
        if (hasVault)
        {
            _vaultOrigin = transform.position;
            _vaultDuration = _vaultPath.Kind switch
            {
                VaultObstacle.MoveKind.Vault => 0.62f,
                VaultObstacle.MoveKind.Mantle => 0.88f,
                _ => 1.05f
            };
            if (UsesExperienceMovement) BeginExperienceVault(inputDir, sprintSpeed);
            if (playground) _vaultDuration = Mathf.Max(_vaultDuration, _vaultPath.Kind == VaultObstacle.MoveKind.ClimbOver ? 0.80f : 0.66f);
            _vaultDuration = SoloTuning.Apply(FeelSetting.MantleTime, _vaultDuration);
            _vaultTime = _vaultDuration;
            _jumpBufferTimer = _coyoteTimer = _verticalVelocity = 0f;
            _slamming = false;
            _jumpedForParkour = false;
            AvailableParkour = null;
            if (!UsesExperienceMovement)
                _horizontalVelocity = inputDir == Vector3.zero ? Vector3.zero : _vaultPath.Direction * _settings.walkSpeed * 0.65f;
            if (Debug.isDebugBuild) Debug.Log($"CHASE_VAULT start {_vaultPath.Kind}");
            MoveThroughVault();
            return;
        }

        if (playground)
        {
            UpdatePlaygroundGripHint(grounded, vaultIntent);
        }
        else if (!(canVault || canGrabInAir) || tryParkour) AvailableParkour = null;
        else if (Time.time >= _nextVaultHint)
        {
            AvailableParkour = VaultObstacle.TryFindPath(_cc, vaultIntent, out var hint) ? hint.Kind : null;
            _nextVaultHint = Time.time + 0.13f;
        }

        bool jumped = HandleJump(canJump, wantsJump);
        HandleSlam(grounded, input.WasPressed(CharacterButton.Slam));
        if (UsesExperienceMovement) AccelerateExperience(grounded && !(playground && jumped), inputDir, speed, sprintSpeed);
        else HandleHorizontalMovement(grounded, wantsJump, inputDir, speed);
        HandleGravity(grounded);

        _verticalVelocity = LimitFoundationRise(_verticalVelocity);
        float resolvedVertical = UsesPlaygroundMovement ? StickToPlaygroundSlope(grounded) : _verticalVelocity;
        var contacts = MoveFoundationController((_horizontalVelocity + Vector3.up * resolvedVertical) * Time.deltaTime);
        if (UsesExperienceMovement) HandleExperienceContacts(contacts, grounded);
    }

    private void MoveThroughVault()
    {
        _vaultTime = Mathf.Max(0, _vaultTime - Time.deltaTime);
        float progress = 1 - _vaultTime / _vaultDuration;
        Vector3 offset;
        if (progress < 0.20f)
        {
            offset = Vector3.Lerp(Vector3.zero, _vaultPath.Retreat, Mathf.SmoothStep(0, 1, progress / 0.20f));
        }
        else if (progress < 0.47f)
        {
            offset = Vector3.Lerp(_vaultPath.Retreat, _vaultPath.Rise, Mathf.SmoothStep(0, 1, (progress - 0.20f) / 0.27f));
        }
        else if (progress < 0.79f)
        {
            offset = Vector3.Lerp(_vaultPath.Rise, _vaultPath.Cross, Mathf.SmoothStep(0, 1, (progress - 0.47f) / 0.32f));
        }
        else
        {
            offset = Vector3.Lerp(_vaultPath.Cross, _vaultPath.Land, Mathf.SmoothStep(0, 1, (progress - 0.79f) / 0.21f));
        }
        // Keep the regular controller in the path; moving obstructions can still stop the vault.
        bool obstructed = UsesExperienceMovement ? !MoveExperienceVault(progress) : !MoveToVaultOffset(offset);
        if (obstructed || _vaultTime <= 0)
        {
            bool supported = !obstructed && (_cc.Move(Vector3.down * 0.33f) & CollisionFlags.Below) != 0;
            EndVault(supported);
            return;
        }
        if (_playerCamera == null || UsesPlaygroundMovement && PlaygroundThirdPerson) return;
        if (_vaultHands == null) _vaultHands = gameObject.AddComponent<VaultHands>();
        Vector3 grip = (_vaultPath.LeftGrip + _vaultPath.RightGrip) * 0.5f - _cameraPoint.position;
        float gripPitch = Mathf.Atan2(-grip.y, Mathf.Max(0.1f, Vector3.ProjectOnPlane(grip, Vector3.up).magnitude)) * Mathf.Rad2Deg;
        float ledgePitch = Mathf.Clamp(gripPitch - 17f, -34f, 59f);
        float lean = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.02f, 0.24f, progress)) *
            (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.62f, 0.97f, progress)));
        if (_vaultPath.Kind == VaultObstacle.MoveKind.Vault) lean *= 0.55f;
        float vaultPitch = UsesExperienceMovement
            ? _cameraPitch + Mathf.Clamp(ledgePitch - _cameraPitch, -9f, 9f) * lean
            : Mathf.Lerp(_cameraPitch, ledgePitch, lean);
        _cameraPoint.localEulerAngles = new Vector3(vaultPitch, 0, 0);
        _vaultHands.Show(_playerCamera, _vaultPath, progress, _interaction != null && _interaction.HeldItem != null);
    }

    private void EndVault(bool landed)
    {
        if (landed && CoreRound.Current?.IsPvp == true && _capture != null && _capture.IsOwner)
            _capture.ReportParkourRpc(_vaultPath.Kind);
        _vaultTime = 0;
        if (landed && UsesPlaygroundMovement) PlayVillaLanding(0.32f);
        if (landed && UsesPlaygroundMovement) _playgroundLandUntil = Time.time + 0.13f;
        _verticalVelocity = -1f;
        if (!landed)
        {
            _horizontalVelocity = Vector3.zero;
            _jumpBufferTimer = 0;
        }
        _nextVaultHint = 0;
        if (_vaultHands != null) _vaultHands.Clear();
        _cameraPoint.localEulerAngles = new Vector3(_cameraPitch, 0, 0);
        if (Debug.isDebugBuild)
        {
            Debug.Log(landed ? "CHASE_VAULT land" : "CHASE_VAULT interrupted");
        }
    }

    private void UpdateJumpTimers(bool grounded, CharacterInputFrame input)
    {
        _coyoteTimer = grounded ? _settings.coyoteTime : _coyoteTimer - Time.deltaTime;

        if (input.WasPressed(CharacterButton.Jump))
            _jumpBufferTimer = _settings.jumpBufferTime;
        else
            _jumpBufferTimer -= Time.deltaTime;
    }

    private bool HandleJump(bool canJump, bool wantsJump)
    {
        if (!canJump || !wantsJump) return false;

        _verticalVelocity = _settings.jumpForce;
        if (UsesPlaygroundMovement) StartPlaygroundJump(_verticalVelocity);
        _airParkourHeld = false;
        _ledgeRequestUntil = float.NegativeInfinity;
        _jumpedForParkour = _vaultEnabled;
        _coyoteTimer = 0f;
        _jumpBufferTimer = 0f;
        _slamming = false;
        return true;
    }

    private void HandleSlam(bool grounded, bool pressed)
    {
        if (grounded) { _slamming = false; return; }

        if (!_slamming && pressed)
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

        float fall = UsesPlaygroundMovement && _airborneRuns == 0
            ? Playground.JumpFallGravityMultiplier : _settings.fallGravityMult;
        float mult = _slamming
            ? _settings.gravityScale
            : _settings.gravityScale * (_verticalVelocity < 0f ? fall : 1f);

        _verticalVelocity += Physics.gravity.y * mult * Time.deltaTime;
        if (UsesParkourDepth && _airborneRuns > 0 && _verticalVelocity > 0)
            _verticalVelocity = Mathf.Min(_verticalVelocity, MaxRiseVelocity());
    }
}
