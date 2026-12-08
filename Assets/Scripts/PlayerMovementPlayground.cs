using CopsAndRobbers.Phase0;
using UnityEngine;

internal enum PlaygroundAirPose : byte { Grounded, Rise, Fall, Land, Grip, Wall, WallJump }

public partial class PlayerMovement
{
    private MovementPlayground Playground => MovementPlayground.Instance;
    internal bool UsesPlaygroundMovement => Playground != null && CoreRound.Current?.PlaygroundMovement.Value == true;
    internal bool NeighborhoodBasicParkour => UsesPlaygroundMovement && NeighborhoodExperience.Current?.BasicParkour == true;
    private bool UsesWallPushPose => UsesParkourDepth || NeighborhoodBasicParkour;
    private float SpecialSpeedCap => NeighborhoodExperience.Current?.SpecialCap ?? Playground.TopSpeed;
    private bool _invertPlaygroundView;
    public bool PlaygroundThirdPerson => MovementPlayground.ThirdPerson != _invertPlaygroundView;
    private Collider _wallSurface, _previousWallSurface;
    private Vector3 _wallNormal, _wallDirection;
    private float _wallRemaining, _wallJumpSteerUntil, _carryUntil;
    private float _takeoffFeet, _ordinaryJumpClearance, _playgroundLandUntil;
    private PlaygroundAirPose _playgroundAirPose;
    private int _airborneRuns;
    private readonly RaycastHit[] _playgroundHits = new RaycastHit[16];

    internal bool PlaygroundSlideActive => UsesPlaygroundMovement &&
        (_networkBridge != null && _networkBridge.IsSpawned && !_networkBridge.IsOwner
            ? _networkBridge.PlaygroundSlideActive.Value : IsSliding);

    internal PlaygroundAirPose AirPose => _networkBridge != null && _networkBridge.IsSpawned && !_networkBridge.IsOwner
        ? _networkBridge.AirPose.Value : _playgroundAirPose;

    internal float PlaygroundFeet => transform.TransformPoint(StandingCentre).y - StandingHeight * Mathf.Abs(transform.lossyScale.y) * 0.5f;

    internal float PlaygroundGripWeight
    {
        get
        {
            if (!IsVaulting) return 0;
            float progress = 1f - _vaultTime / _vaultDuration;
            return Mathf.InverseLerp(0.02f, 0.20f, progress) * (1f - Mathf.InverseLerp(0.51f, 0.82f, progress));
        }
    }

    internal Vector3 PlaygroundLeftGrip => _vaultPath.LeftGrip;
    internal Vector3 PlaygroundRightGrip => _vaultPath.RightGrip;

    private void SyncPlaygroundPresentation()
    {
        if (!UsesPlaygroundMovement) return;
        _playgroundAirPose = InputBlocked ? PlaygroundAirPose.Grounded
            : IsVaulting ? PlaygroundAirPose.Grip
            : PlaygroundWallRunning ? PlaygroundAirPose.Wall
            : UsesWallPushPose && !_cc.isGrounded && Time.time < _depthPushPoseUntil ? PlaygroundAirPose.WallJump
            : !_cc.isGrounded ? (_verticalVelocity > 1f ? PlaygroundAirPose.Rise : PlaygroundAirPose.Fall)
            : Time.time < _playgroundLandUntil ? PlaygroundAirPose.Land : PlaygroundAirPose.Grounded;

        if (_networkBridge != null && _networkBridge.IsSpawned && _networkBridge.IsOwner)
        {
            _networkBridge.PlaygroundSlideActive.Value = IsSliding;
            _networkBridge.AirPose.Value = _playgroundAirPose;
            if (UsesWallPushPose)
                _networkBridge.ParkourWallNormal.Value = _playgroundAirPose is PlaygroundAirPose.Wall or PlaygroundAirPose.WallJump
                    ? _wallNormal : Vector3.zero;
        }
    }

    private void StartPlaygroundJump(float verticalSpeed)
    {
        _takeoffFeet = PlaygroundFeet;
        // Add the opening controller step to the ballistic apex when choosing jumpable obstacles.
        _ordinaryJumpClearance = verticalSpeed * verticalSpeed / (2f * -Physics.gravity.y * _settings.gravityScale) + 0.18f;
        _playgroundLandUntil = 0;
    }

    private bool _airParkourHeld;
    private float _ledgeRequestUntil = float.NegativeInfinity;

    private void UpdateParkourIntent(bool grounded, CharacterInputFrame input)
    {
        if (grounded) _ledgeRequestUntil = float.NegativeInfinity;
        if (grounded || !input.IsHeld(CharacterButton.Jump)) _airParkourHeld = false;
        if (!grounded && input.WasPressed(CharacterButton.Jump) && (_jumpedForParkour || _airborneRuns > 0))
        {
            _airParkourHeld = true;
            _ledgeRequestUntil = Time.time + 0.18f;
        }
    }

    private bool CanReachPlaygroundLedge(Vector3 direction, CharacterInputFrame input) =>
        !_slamming && Time.time >= _wallJumpSteerUntil && PlaygroundFeet > _takeoffFeet + 0.45f &&
        (CompleteGameMode.Active ? direction.sqrMagnitude > 0.01f && (_airParkourHeld || Time.time <= _ledgeRequestUntil) :
            direction != Vector3.zero || input.IsHeld(CharacterButton.Jump) || input.WasPressed(CharacterButton.Jump));

    private void UpdatePlaygroundGripHint(bool grounded, Vector3 direction)
    {
        if (!grounded || !_vaultEnabled)
        {
            AvailableParkour = null;
            return;
        }
        if (Time.time < _nextVaultHint) return;
        // Preview only reachable grips above the height an ordinary jump can clear.
        float feet = PlaygroundFeet;
        float force = _settings.jumpForce;
        float apex = force * force / (2f * -Physics.gravity.y * _settings.gravityScale);
        AvailableParkour = VaultObstacle.TryFindJumpGripPath(_cc, direction, feet, apex + 0.18f, out var hint) ? hint.Kind : null;
        _nextVaultHint = Time.time + 0.14f;
    }

    internal bool PlaygroundWallRunning => _wallSurface != null;
    internal int PlaygroundAirborneRuns => _airborneRuns;
    internal Collider PlaygroundWall => _wallSurface;
    internal bool PlaygroundCameraCompressed => _cameraArm < 6.5f;

    private void ResetPlaygroundMotion()
    {
        _airParkourHeld = false;
        _ledgeRequestUntil = float.NegativeInfinity;
        _wallSurface = _previousWallSurface = null;
        _airborneRuns = 0;
        _wallRemaining = _wallJumpSteerUntil = _carryUntil = _playgroundLandUntil = 0;
        _playgroundAirPose = PlaygroundAirPose.Grounded;
        ResetParkourDepth();
        if (MovementWorldFoundation.Active) ResetSurfaceRide();
        if (UsesPlaygroundMovement && _networkBridge != null && _networkBridge.IsSpawned && _networkBridge.IsOwner)
        {
            _networkBridge.AirPose.Value = PlaygroundAirPose.Grounded;
            _networkBridge.PlaygroundSlideActive.Value = false;
            if (UsesWallPushPose) _networkBridge.ParkourWallNormal.Value = Vector3.zero;
        }
    }

    private void AcceleratePlayground(bool grounded, Vector3 direction, float speed)
    {
        float current = PlanarSpeed;
        if (grounded)
        {
            bool coasting = Time.time < _carryUntil && inputAlongVelocity();
            float target = coasting ? Mathf.Max(speed, current - 14f * Time.deltaTime) : speed;
            var neighborhood = NeighborhoodExperience.Current;
            float acceleration = neighborhood?.Acceleration ?? Playground.GroundAcceleration;
            float brake = neighborhood?.Brake ?? Playground.GroundBrake;
            acceleration = SoloTuning.Apply(FeelSetting.Acceleration, acceleration);
            brake = SoloTuning.Apply(FeelSetting.Brake, brake);
            float reversal = neighborhood == null ? 330f : acceleration + brake;
            float force = direction == Vector3.zero ? brake
                : Vector3.Dot(direction, _horizontalVelocity) < 0 ? reversal : acceleration;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, direction * target, force * Time.deltaTime);
            return;
        }

        if (Time.time < _wallJumpSteerUntil) return;
        if (direction == Vector3.zero)
        {
            if (UsesParkourDepth && _airborneRuns > 0)
                _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, Vector3.zero, 14f * Time.deltaTime);
            return;
        }
        float airTarget = Mathf.Min(SpecialSpeedCap, Mathf.Max(Playground.AirMoveFromRest, current));
        float steering = SoloTuning.Apply(FeelSetting.AirSteering,
            _airborneRuns > 0 ? Playground.AirAcceleration : Playground.JumpSteering);
        _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, direction * airTarget, steering * Time.deltaTime);

        bool inputAlongVelocity() => current > speed && Vector3.Dot(direction, _horizontalVelocity) > current * 0.82f;
    }

    private bool MoveOnPlaygroundWall(bool grounded, bool sprint, Vector3 inputDirection, CharacterInputFrame input)
    {
        if (grounded)
        {
            if (UsesParkourDepth) SetParkourTakeoff();
            if (MovementWorldFoundation.Active) ResetSurfaceRide();
            if (_airborneRuns > 0) _carryUntil = Time.time + Playground.LandingCarrySeconds;
            _wallSurface = _previousWallSurface = null;
            _airborneRuns = 0;
            return false;
        }

        if (MovementWorldFoundation.CoreFun && !_slamming && !IsLow && (sprint || _wallSurface != null))
            return MoveOnCoreFunWall(inputDirection, input);

        if (!sprint || inputDirection == Vector3.zero || _slamming || IsLow)
        {
            _wallSurface = null;
            return false;
        }

        if (MovementWorldFoundation.Active)
            return MoveOnFoundationSurface(inputDirection, input);

        if (NeighborhoodBasicParkour)
            return TryNeighborhoodWallKick(inputDirection, input);

        if (_wallSurface == null)
        {
            if (_airborneRuns >= Playground.AirborneRuns || PlanarSpeed < Playground.WallEntrySpeed ||
                !TryAttachToPlaygroundWall(inputDirection)) return false;
            _airborneRuns++;
            _previousWallSurface = _wallSurface;
            _wallRemaining = Playground.WallDuration;
            _jumpBufferTimer = _coyoteTimer = 0;
            _jumpedForParkour = false;
            AvailableParkour = null;
            if (UsesParkourDepth) AttachDepthWall(inputDirection);
            else _verticalVelocity = _airborneRuns == 1 ? 2.5f : 0.8f;
            return RunAlongPlaygroundWall();
        }

        if (input.WasPressed(CharacterButton.Jump))
        {
            if (UsesParkourDepth) LaunchDepthWallJump(inputDirection);
            else
            {
                Vector3 launch = _wallDirection * Mathf.Max(Playground.SprintSpeed, PlanarSpeed) + _wallNormal * Playground.WallJumpOut;
                _horizontalVelocity = Vector3.ClampMagnitude(launch, Playground.TopSpeed);
                _verticalVelocity = Playground.WallJumpUp;
            }
            StartPlaygroundJump(_verticalVelocity);
            _jumpedForParkour = true;
            _wallJumpSteerUntil = Time.time + 0.20f;
            _wallSurface = null;
            var contacts = _cc.Move((_horizontalVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime);
            HandleExperienceContacts(contacts, false);
            return true;
        }

        if (_wallRemaining > 0 && Vector3.Dot(inputDirection, _wallDirection) >= 0.30f &&
            FindPlaygroundWall(-_wallNormal, out var support) && support.collider == _wallSurface)
            return RunAlongPlaygroundWall();

        _wallSurface = null;
        return false;
    }

    private bool TryNeighborhoodWallKick(Vector3 direction, CharacterInputFrame input)
    {
        if (_airborneRuns > 0 || PlanarSpeed < 11f || !input.WasPressed(CharacterButton.Jump)
            || !TryAttachToPlaygroundWall(direction)) return false;
        _airborneRuns = 1;
        _wallSurface = null;
        AvailableParkour = null;
        _jumpBufferTimer = _coyoteTimer = 0;
        _jumpedForParkour = true;
        float forwardSpeed = Mathf.Min(PlanarSpeed, Playground.SprintSpeed) * 0.92f;
        _horizontalVelocity = Vector3.ClampMagnitude(_wallDirection * forwardSpeed + _wallNormal * 8f, SpecialSpeedCap);
        _verticalVelocity = 8.8f;
        StartPlaygroundJump(_verticalVelocity);
        _wallJumpSteerUntil = Time.time + 0.15f;
        _depthPushPoseUntil = Time.time + 0.20f;
        var contacts = _cc.Move((_horizontalVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime);
        HandleExperienceContacts(contacts, false);
        return true;
    }

    private bool TryAttachToPlaygroundWall(Vector3 inputDirection)
    {
        if (Time.time + 0.14f < _wallJumpSteerUntil) return false;
        Vector3 heading = _horizontalVelocity.normalized;
        Vector3 right = Vector3.Cross(Vector3.up, heading);
        // Use the running heading and the character's sides so the second wall is reachable during a push-off.
        if (TrySide(right) || TrySide(-right)) return true;
        return TrySide(transform.right) || TrySide(-transform.right);

        bool TrySide(Vector3 side)
        {
            if (!FindPlaygroundWall(side, out var hit) || hit.collider == _previousWallSurface) return false;
            Vector3 direction = Vector3.ProjectOnPlane(heading, hit.normal);
            if (direction.sqrMagnitude < 0.36f || Vector3.Dot(direction.normalized, inputDirection) < 0.42f) return false;
            _wallDirection = direction.normalized;
            _wallNormal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            _wallSurface = hit.collider;
            return true;
        }
    }

    private bool FindPlaygroundWall(Vector3 direction, out RaycastHit hit)
    {
        float reach = _cc.radius * Mathf.Abs(transform.lossyScale.x) + 0.72f;
        Vector3 origin = transform.TransformPoint(_cc.center) + Vector3.up * 0.2f;
        if (RideableFace(origin, out hit)) return true;
        // A transfer can meet the upper edge with the skimming foot while the chest is already above it.
        return MovementWorldFoundation.CoreFun &&
            RideableFace(origin - Vector3.up * (_cc.height * transform.lossyScale.y * 0.32f), out hit);

        bool RideableFace(Vector3 from, out RaycastHit contact) =>
            Physics.Raycast(from, direction, out contact, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && Playground.CanRunOn(contact.collider) && Mathf.Abs(contact.normal.y) < 0.12f;
    }

    private bool RunAlongPlaygroundWall()
    {
        _wallRemaining -= Time.deltaTime;
        float speed = Mathf.MoveTowards(Mathf.Max(PlanarSpeed, Playground.SprintSpeed * 1.10f),
            Playground.TopSpeed, Playground.WallAcceleration * Time.deltaTime);
        _horizontalVelocity = _wallDirection * speed;
        _verticalVelocity = UsesParkourDepth ? ContinueDepthWall() : Mathf.MoveTowards(_verticalVelocity, -4.5f, 8f * Time.deltaTime);
        Vector3 planarStep = _horizontalVelocity - _wallNormal * 4f;
        if (UsesParkourDepth) planarStep = Vector3.ClampMagnitude(planarStep, Playground.TopSpeed);
        var step = (planarStep + Vector3.up * _verticalVelocity) * Time.deltaTime;
        var contacts = _cc.Move(step);
        HandleExperienceContacts(contacts, false);
        if ((contacts & CollisionFlags.Below) != 0)
        {
            _wallSurface = null;
            _carryUntil = Time.time + Playground.LandingCarrySeconds;
        }
        return true;
    }

    private void BoostPlaygroundSlide()
    {
        float ceiling = Mathf.Min(SpecialSpeedCap, Playground.SprintSpeed + Playground.SlideEntryBoost);
        float speed = PlanarSpeed;
        if (!NeighborhoodBasicParkour && speed < ceiling)
            _horizontalVelocity = _horizontalVelocity.normalized * Mathf.Min(ceiling, speed + Playground.SlideEntryBoost);
    }

    private float PlaygroundSlideSpeed(Vector3 heading)
    {
        float grade = TryPlaygroundGround(Vector3.zero, 0.85f, out var beneath) ? Vector3.Dot(heading, beneath.normal) : 0;
        float progress = 1f - _slideTime / Mathf.Max(0.01f, Playground.SlideDuration);
        float drag = Playground.SlideFriction * Mathf.Lerp(0.32f, 1f, Mathf.SmoothStep(0, 1, progress));
        return Mathf.Clamp(PlanarSpeed + (grade * Playground.SlideGradeForce - drag) * Time.deltaTime,
            Playground.WalkSpeed * 0.72f, SpecialSpeedCap);
    }

    internal RaycastHit? PlaygroundSlideSurface =>
        TryPlaygroundGround(Vector3.zero, 1.25f, out var ground) ? ground : null;

    private bool TryPlaygroundGround(Vector3 ahead, float extra, out RaycastHit ground)
    {
        float below = _cc.height * Mathf.Abs(transform.lossyScale.y) * 0.5f + extra;
        return Physics.Raycast(transform.TransformPoint(_cc.center) + ahead, Vector3.down, out ground, below,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    private float StickToPlaygroundSlope(bool grounded)
    {
        if (!grounded || _verticalVelocity > 0 || PlanarSpeed < 0.1f) return _verticalVelocity;
        float result = _verticalVelocity;
        Vector3 ahead = _horizontalVelocity.normalized * Mathf.Min(1f, PlanarSpeed * Time.deltaTime + 0.32f);
        if (TryPlaygroundGround(Vector3.zero, 0.85f, out var beneath)) UseSlope(beneath.normal);
        if (TryPlaygroundGround(ahead, 0.85f, out var next)) UseSlope(next.normal);
        return result;

        void UseSlope(Vector3 normal)
        {
            if (normal.y < 0.7f) return;
            float descent = -Vector3.Dot(_horizontalVelocity, normal) / normal.y;
            result = Mathf.Min(result, descent - 1.5f);
        }
    }

    private bool TryJumpFromPlaygroundSlide(bool grounded, CharacterInputFrame input)
    {
        if (!grounded || !input.WasPressed(CharacterButton.Jump) || !CanStand()) return false;
        SetSlideLow(false);
        _slideTime = 0;
        _nextSlide = Time.time + Playground.SlideRecovery;
        _carryUntil = Time.time + Playground.LandingCarrySeconds;
        return true;
    }
}
