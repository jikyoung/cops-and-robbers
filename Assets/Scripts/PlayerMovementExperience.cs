using UnityEngine;

public partial class PlayerMovement
{
    private const float SlideDuration = 0.52f;
    private const float SlideRecovery = 0.7f;
    private const float SlideHeightRatio = 0.61f;
    private readonly Collider[] _overhead = new Collider[12];
    private CapsuleCollider _bodyCollider;
    private Vector3 _standingEye;
    private float _landingSlideUntil = float.NegativeInfinity;
    private float _slideTime, _nextSlide, _landingDip, _eyeOffset;
    private float _vaultDistance, _vaultTravelled, _vaultSegmentTravelled;
    private int _vaultSegment;
    private AudioSource _movementAudio;
    private AudioClip _landingClip, _slideClip;

    private bool UsesExperienceMovement => CoreRound.Current?.ExperienceMovement.Value == true;
    internal bool IsLow { get; private set; }
    internal bool IsSliding => _slideTime > 0;
    internal float PlanarSpeed => _horizontalVelocity.magnitude;
    internal Vector3 StandingEye => transform.TransformPoint(_standingEye);
    internal float StandingHeight { get; private set; }
    internal Vector3 StandingCentre { get; private set; }

    private void InitializeExperienceMovement()
    {
        _bodyCollider = GetComponent<CapsuleCollider>();
        _standingEye = _cameraPoint.localPosition;
        StandingHeight = _cc.height;
        StandingCentre = _cc.center;
    }

    private void ResetExperienceMovement()
    {
        _landingSlideUntil = float.NegativeInfinity;
        if (IsLow) SetSlideLow(false);
        _slideTime = _nextSlide = _landingDip = _eyeOffset = 0;
        _cameraPoint.localPosition = _standingEye;
    }

    private void AccelerateExperience(bool grounded, Vector3 direction, float speed, float sprintSpeed)
    {
        if (UsesPlaygroundMovement)
        {
            AcceleratePlayground(grounded, direction, speed);
            return;
        }
        if (grounded)
        {
            float rate = direction == Vector3.zero ? 150f
                : Vector3.Dot(direction, _horizontalVelocity) < 0 ? 420f : 108f;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, direction * speed, rate * Time.deltaTime);
            return;
        }
        if (direction == Vector3.zero) return;
        // Retain takeoff momentum, with less acceleration and no repeated mid-air boost.
        float airTarget = Mathf.Min(sprintSpeed, Mathf.Max(speed, _horizontalVelocity.magnitude));
        _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, direction * airTarget, 38f * Time.deltaTime);
    }

    private void HandleExperienceContacts(CollisionFlags contacts, bool wasGrounded)
    {
        if ((contacts & CollisionFlags.Above) != 0 && _verticalVelocity > 0) _verticalVelocity = 0;
        if (!wasGrounded && (contacts & CollisionFlags.Below) != 0 && _verticalVelocity < -8f)
        {
            if (UsesPlaygroundMovement && !IsLow) _playgroundLandUntil = Time.time + 0.15f;
            _landingDip = Mathf.Clamp(-_verticalVelocity * 0.0028f, 0.024f, 0.061f);
            PlayMovementSound(slide: false);
        }
    }

    private void BeginExperienceVault(Vector3 inputDirection, float sprintSpeed)
    {
        _vaultDistance = _vaultPath.Retreat.magnitude + Vector3.Distance(_vaultPath.Retreat, _vaultPath.Rise)
            + Vector3.Distance(_vaultPath.Rise, _vaultPath.Cross) + Vector3.Distance(_vaultPath.Cross, _vaultPath.Land);
        _vaultTravelled = _vaultSegmentTravelled = 0;
        _vaultSegment = 0;
        float carry = Mathf.Max(0, Vector3.Dot(_horizontalVelocity, _vaultPath.Direction));
        if (UsesPlaygroundMovement)
        {
            _vaultDuration *= Mathf.Lerp(1f, Playground.FastVaultDuration, Mathf.Clamp01(carry / sprintSpeed));
            if (_vaultPath.Kind != VaultObstacle.MoveKind.Vault) carry *= Playground.MantleCarry;
        }
        else
        {
            if (_vaultPath.Kind != VaultObstacle.MoveKind.Vault) carry *= 0.65f;
            _vaultDuration *= Mathf.Lerp(1f, 0.81f, Mathf.Clamp01(carry / sprintSpeed));
        }
        _horizontalVelocity = inputDirection == Vector3.zero ? Vector3.zero : _vaultPath.Direction * carry;
    }

    private bool MoveExperienceVault(float progress)
    {
        float distance = _vaultDistance * progress;
        float remaining = distance - _vaultTravelled;
        // Move through each crossed corner, retaining the exact capsule-tested polyline.
        while (remaining > 0.00001f && _vaultSegment < 4)
        {
            var from = _vaultPath.Point(_vaultSegment);
            var to = _vaultPath.Point(_vaultSegment + 1);
            float length = Vector3.Distance(from, to);
            float step = Mathf.Min(remaining, length - _vaultSegmentTravelled);
            _vaultSegmentTravelled += step;
            remaining -= step;
            if (length > 0.00001f && !MoveToVaultOffset(Vector3.Lerp(from, to, _vaultSegmentTravelled / length))) return false;
            if (_vaultSegmentTravelled < length - 0.00001f) break;
            _vaultSegment++;
            _vaultSegmentTravelled = 0;
        }
        _vaultTravelled = distance;
        return true;
    }

    private bool MoveToVaultOffset(Vector3 offset)
    {
        Vector3 next = _vaultOrigin + offset;
        _cc.Move(next - transform.position);
        return (next - transform.position).sqrMagnitude <= 0.2f;
    }

    private void StartSlide()
    {
        _landingSlideUntil = float.NegativeInfinity;
        _slideTime = UsesPlaygroundMovement ? Playground.SlideDuration : SlideDuration;
        if (UsesPlaygroundMovement) BoostPlaygroundSlide();
        AvailableParkour = null;
        _jumpBufferTimer = _coyoteTimer = 0;
        _jumpedForParkour = false;
        SetSlideLow(true);
        PlayMovementSound(slide: true);
    }

    private void MoveWhileLow(bool grounded, Vector3 direction)
    {
        // The controller can report a brief separation where the deck drops into a ramp.
        if (UsesPlaygroundMovement && !grounded && _slideTime > 0 && _verticalVelocity <= 0)
            grounded = TryPlaygroundGround(Vector3.zero, 0.50f, out _);
        if (!grounded) _slideTime = 0;
        if (_slideTime > 0)
        {
            float remainingSpeed = Mathf.MoveTowards(_horizontalVelocity.magnitude, _settings.walkSpeed * 0.86f, 23f * Time.deltaTime);
            Vector3 heading = _horizontalVelocity.normalized;
            if (direction != Vector3.zero) heading = Vector3.RotateTowards(heading, direction, 2.15f * Time.deltaTime, 0);
            if (UsesPlaygroundMovement) remainingSpeed = PlaygroundSlideSpeed(heading);
            _horizontalVelocity = heading * remainingSpeed;
            _slideTime = Mathf.Max(0, _slideTime - Time.deltaTime);
        }
        else if (grounded)
        {
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, direction * (_settings.walkSpeed * 0.65f), 110f * Time.deltaTime);
        }

        HandleGravity(grounded);
        float resolvedVertical = UsesPlaygroundMovement ? StickToPlaygroundSlope(grounded) : _verticalVelocity;
        if (CopsAndRobbers.Phase0.MovementWorldFoundation.Active) _cc.stepOffset = 0.035f;
        var contacts = MoveFoundationController((_horizontalVelocity + Vector3.up * resolvedVertical) * Time.deltaTime);
        HandleExperienceContacts(contacts, grounded);
        if ((contacts & CollisionFlags.Sides) != 0)
        {
            _slideTime = 0;
            _horizontalVelocity = Vector3.zero;
        }
        if (_slideTime <= 0 && CanStand())
        {
            SetSlideLow(false);
            _nextSlide = Time.time + (UsesPlaygroundMovement ? Playground.SlideRecovery : SlideRecovery);
        }
    }

    private bool CanStand()
    {
        Vector3 scale = transform.lossyScale;
        float radius = _cc.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float verticalScale = Mathf.Abs(scale.y);
        Vector3 lowTop = transform.TransformPoint(_cc.center) + Vector3.up * Mathf.Max(0, _cc.height * verticalScale * 0.5f - radius);
        Vector3 standingTop = transform.TransformPoint(StandingCentre) + Vector3.up * Mathf.Max(0, StandingHeight * verticalScale * 0.5f - radius);
        int hitCount = Physics.OverlapCapsuleNonAlloc(lowTop, standingTop, radius - 0.015f, _overhead,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (hitCount == _overhead.Length) return false;
        for (int i = 0; i < hitCount; i++)
            if (!_overhead[i].transform.IsChildOf(transform)) return false;
        return true;
    }

    private void SetSlideLow(bool low)
    {
        ApplySlideCapsule(low);
        if (_networkBridge != null && _networkBridge.IsSpawned && _networkBridge.IsOwner)
            _networkBridge.SlideLow.Value = low;
    }

    internal void ApplySlideCapsule(bool low)
    {
        if (IsLow == low) return;
        IsLow = low;
        float height = low ? Mathf.Max(_cc.radius * 2f, StandingHeight * SlideHeightRatio) : StandingHeight;
        Vector3 centre = StandingCentre + Vector3.down * ((StandingHeight - height) * 0.5f);
        _cc.height = height;
        _cc.center = centre;
        if (_bodyCollider != null)
        {
            _bodyCollider.height = height;
            _bodyCollider.center = centre;
        }
    }

    private void UpdateExperienceCamera()
    {
        _landingDip = Mathf.MoveTowards(_landingDip, 0, 0.34f * Time.deltaTime);
        _eyeOffset = Mathf.MoveTowards(_eyeOffset, IsLow ? 0.71f : 0, (IsLow ? 8f : 4.5f) * Time.deltaTime);
        _cameraPoint.localPosition = _standingEye - Vector3.up * (_eyeOffset + _landingDip);
    }

    private float _lastVillaLanding = -1f;
    internal string LastVillaLanding { get; private set; }

    private bool PlayVillaLanding(float intensity)
    {
        if (Application.isBatchMode || _playerCamera == null || !CopsAndRobbers.Phase0.MovementWorldFoundation.CoreFun ||
            !TryPlaygroundGround(Vector3.zero, 0.55f, out var hit) ||
            !hit.collider.TryGetComponent<VillaLandingSurface>(out var surface) || surface.LandingClip == null) return false;
        if (Time.time - _lastVillaLanding < 0.09f) return true;
        PrepareMovementAudio();
        _movementAudio.PlayOneShot(surface.LandingClip, Mathf.Lerp(0.22f, 0.65f, intensity));
        LastVillaLanding = surface.LandingClip.name;
        _lastVillaLanding = Time.time;
        _nextStep = Mathf.Max(_nextStep, Time.time + 0.16f);
        return true;
    }

    private void PrepareMovementAudio()
    {
        if (_movementAudio != null) return;
        _movementAudio = _playerCamera.gameObject.AddComponent<AudioSource>();
        _movementAudio.playOnAwake = false;
        _landingClip = MakeMovementClip("Landing", 0.095f, 0.18f);
        _slideClip = MakeMovementClip("Slide", UsesPlaygroundMovement ? 0.51f : 0.28f, 0.28f);
    }

    private void PlayMovementSound(bool slide)
    {
        if (Application.isBatchMode || _playerCamera == null) return;
        if (!slide && PlayVillaLanding(Mathf.InverseLerp(6f, 25f, -_verticalVelocity))) return;
        PrepareMovementAudio();
        float volume = slide ? 0.12f : 0.18f;
        if (UsesPlaygroundMovement) volume = slide ? 0.19f : volume * Mathf.InverseLerp(6, 22, -_verticalVelocity);
        _movementAudio.PlayOneShot(slide ? _slideClip : _landingClip, volume);
    }

    private static AudioClip MakeMovementClip(string name, float duration, float filter)
    {
        const int rate = 22050;
        var samples = new float[Mathf.RoundToInt(rate * duration)];
        var random = new System.Random(41);
        float noise = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float phase = (float)i / samples.Length;
            noise = Mathf.Lerp(noise, (float)random.NextDouble() * 2 - 1, filter);
            samples[i] = noise * Mathf.Clamp01(phase * 12) * (1 - phase) * (1 - phase);
        }
        var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (_landingClip != null) Destroy(_landingClip);
        if (_slideClip != null) Destroy(_slideClip);
        DestroyPlaygroundAudio();
    }
}
