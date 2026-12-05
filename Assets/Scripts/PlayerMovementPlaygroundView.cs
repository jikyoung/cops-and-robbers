using CopsAndRobbers.Phase0;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

public partial class PlayerMovement
{
    private const float ShoulderArm = 9f;
    private const float CameraRadius = 0.48f;
    private float _cameraArm = ShoulderArm;
    private float _cameraRoll, _slideCameraBlend, _airCameraBlend;
    private bool _playgroundViewCreated;
    private AudioSource _wind;
    private AudioClip _windClip, _stepClip;
    private float _nextStep, _wallFraming;
    private bool _showingWallHand;
    private float _gripLook, _gripPullback;

    private void LateUpdate()
    {
        if (!_isPlaying || !UsesPlaygroundMovement || _playerCamera == null) return;

        if (!_playgroundViewCreated) CreatePlaygroundView();
        _playerCamera.transform.SetPositionAndRotation(_cameraPoint.position, _cameraPoint.rotation);
        bool neighborhood = NeighborhoodExperience.Current != null;
        float speedEffect = Mathf.InverseLerp(Playground.WalkSpeed + 3, SpecialSpeedCap, PlanarSpeed);
        _slideCameraBlend = Mathf.MoveTowards(_slideCameraBlend, IsSliding ? 1f : 0f, Time.deltaTime * 6f);
        bool framingAir = !IsLow && AirPose is PlaygroundAirPose.Rise or PlaygroundAirPose.Fall or PlaygroundAirPose.Grip;
        _airCameraBlend = Mathf.MoveTowards(_airCameraBlend, framingAir ? 1f : 0f, Time.deltaTime * 6f);
        float roll = neighborhood ? 0 : PlaygroundWallRunning ? Vector3.Dot(transform.right, _wallNormal) * 4f : -2.2f * _slideCameraBlend;
        float villa = VillaLandingSurface.ViewWeight(transform.position);
        float side = Vector3.Dot(transform.right, _wallNormal);
        float wallTarget = PlaygroundWallRunning ? side * villa : 0;
        _wallFraming = Mathf.Lerp(_wallFraming, wallTarget, 1f - Mathf.Exp(-11f * Time.deltaTime));
        roll += 1.7f * _wallFraming;
        _cameraRoll = Mathf.Lerp(_cameraRoll, roll, 1 - Mathf.Exp(-10f * Time.deltaTime));
        _playerCamera.fieldOfView = Mathf.Lerp(_playerCamera.fieldOfView, 70f + (neighborhood ? 5f : 9f) * speedEffect + (neighborhood ? 1.4f : 3.3f) * _slideCameraBlend,
            1 - Mathf.Exp(-8f * Time.deltaTime));

        var keyboard = Keyboard.current;
        bool f2 = keyboard?.f2Key.wasPressedThisFrame == true;
        bool alternate = neighborhood && keyboard?.vKey.wasPressedThisFrame == true;
        if (!CompleteGameUI.BlocksInput && CoreExperienceCourse.Current != null && (f2 || alternate))
        {
            TogglePlaygroundView();
            CompleteGameUI.Current?.RememberCamera(PlaygroundThirdPerson);
            if (neighborhood && MovementPlayground.HasArgument("-neighborhood-key-trace"))
                Debug.Log($"NEIGHBORHOOD_CAMERA key={(f2 ? "F2" : "V")} view={(PlaygroundThirdPerson ? "third" : "first")} focus={Application.isFocused}");
        }
        if (PlaygroundThirdPerson) PlaceShoulderCamera();
        else _playerCamera.cullingMask &= ~(1 << LayerMask.NameToLayer("FPV Cull"));
        if (!PlaygroundThirdPerson && villa > 0f)
        {
            Vector3 toLip = (PlaygroundLeftGrip + PlaygroundRightGrip) * 0.5f - _cameraPoint.position;
            float bearing = Vector3.Dot(Vector3.ProjectOnPlane(toLip, Vector3.up).normalized, transform.forward);
            float grip = IsVaulting ? PlaygroundGripWeight * Mathf.Clamp01(bearing * 2f) * villa : 0;
            float below = -Vector3.Dot(toLip, _cameraPoint.up);
            float ahead = Vector3.Dot(toLip, _cameraPoint.forward);
            // Frame the lip in the lower third, and give pitch back as the actor passes it.
            float pitch = Mathf.Clamp(Mathf.Atan2(below, Mathf.Max(0.1f, ahead)) * Mathf.Rad2Deg - 19f, 0f, 32f);
            _gripLook = Mathf.Lerp(_gripLook, pitch * grip, 1f - Mathf.Exp(-20f * Time.deltaTime));
            _gripPullback = Mathf.Lerp(_gripPullback, 1.15f * grip, 1f - Mathf.Exp(-18f * Time.deltaTime));
            Vector3 back = -transform.forward;
            if (_gripPullback > 0.02f)
            {
                int hits = Physics.SphereCastNonAlloc(_cameraPoint.position, 0.23f, back, _playgroundHits, _gripPullback,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float distance = hits == _playgroundHits.Length ? 0 : _gripPullback;
                for (int i = 0; i < hits; i++)
                    if (!_playgroundHits[i].transform.IsChildOf(transform))
                        distance = Mathf.Min(distance, Mathf.Max(0, _playgroundHits[i].distance - 0.06f));
                _playerCamera.transform.position += back * distance;
            }
            _playerCamera.transform.rotation *= Quaternion.Euler(_gripLook, 0, 0);
        }
        else _gripLook = _gripPullback = 0;
        _playerCamera.transform.rotation *= Quaternion.Euler(0, 0, _cameraRoll);
        if (!PlaygroundThirdPerson && IsVaulting && villa > 0 && _vaultHands != null)
            _vaultHands.Show(_playerCamera, _vaultPath, 1f - _vaultTime / _vaultDuration, _interaction != null && _interaction.HeldItem != null);
        if (!PlaygroundThirdPerson && PlaygroundWallRunning && villa > 0.5f && _wallSurface != null)
        {
            _vaultHands ??= GetComponent<VaultHands>() ?? gameObject.AddComponent<VaultHands>();
            _showingWallHand = _vaultHands.ShowWall(_playerCamera, _wallSurface, _wallNormal,
                _wallDirection, side < 0, _interaction != null && _interaction.HeldItem != null);
        }
        else if (_showingWallHand)
        {
            if (!IsVaulting || PlaygroundThirdPerson) _vaultHands.Clear();
            _showingWallHand = false;
        }
        if (!Application.isBatchMode) UpdatePlaygroundSound(speedEffect);
    }

    internal Camera ActivePlaygroundCamera => _playgroundViewCreated ? _playerCamera : null;

    private void CreatePlaygroundView()
    {
        // Keep the networked camera point as the actor's gameplay aim and item anchor.
        var view = new GameObject("Local Playground view");
        view.transform.SetParent(transform, false);
        var camera = view.AddComponent<Camera>();
        camera.CopyFrom(_playerCamera);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        _playerCamera.enabled = false;
        if (_playerCamera.TryGetComponent<AudioListener>(out var listener)) listener.enabled = false;
        view.AddComponent<AudioListener>();
        _playerCamera = camera;
        _playgroundViewCreated = true;
    }

    internal void TogglePlaygroundView()
    {
        _invertPlaygroundView = !_invertPlaygroundView;
        _cameraArm = ShoulderArm;
    }

    private void PlaceShoulderCamera()
    {
        Vector3 eye = _cameraPoint.position;
        Vector3 forward = _cameraPoint.forward;
        bool neighborhood = NeighborhoodExperience.Current != null;
        Vector3 desiredOffset = -forward * ((neighborhood ? 6.35f : 8.25f) + 0.55f * _slideCameraBlend + (neighborhood ? 1.4f : 2.65f) * _airCameraBlend)
            + transform.right * (1.05f + 0.85f * _slideCameraBlend + 0.65f * _airCameraBlend)
            + Vector3.up * (1.60f + 0.7f * _slideCameraBlend + 0.25f * _airCameraBlend);
        // Bias the shoulder away from the contact plane so the next ledge stays visible.
        desiredOffset += transform.right * (_wallFraming * 1.65f) + Vector3.up * (Mathf.Abs(_wallFraming) * 0.36f);
        Vector3 direction = desiredOffset.normalized;
        float target = desiredOffset.magnitude;
        int count = Physics.SphereCastNonAlloc(eye, CameraRadius, direction, _playgroundHits, target,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            var hit = _playgroundHits[i];
            if (hit.transform.IsChildOf(transform)) continue;
            target = Mathf.Min(target, Mathf.Max(0, hit.distance - 0.12f));
        }
        if (count == _playgroundHits.Length) target = 0;
        _cameraArm = Mathf.Min(target, Mathf.MoveTowards(_cameraArm, target, Time.deltaTime * 24f));
        int ownLayer = 1 << LayerMask.NameToLayer("FPV Cull");
        bool bodyVisible = _cameraArm >= (neighborhood ? 3.1f : 4.3f);
        _playerCamera.cullingMask = bodyVisible ? _playerCamera.cullingMask | ownLayer : _playerCamera.cullingMask & ~ownLayer;
        // Fall back to the actor's eye in very tight spaces. World aim remains actor-relative.
        if (_cameraArm < (neighborhood ? 0.65f : 4.3f)) return;

        Vector3 position = eye + direction * _cameraArm;
        Vector3 aim = eye + forward * Mathf.Lerp(40f, 23f, _airCameraBlend);
        count = Physics.RaycastNonAlloc(eye, forward, _playgroundHits, InteractRange,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float nearest = InteractRange;
        for (int i = 0; i < count; i++)
        {
            var hit = _playgroundHits[i];
            if (hit.transform.IsChildOf(transform) || hit.distance >= nearest) continue;
            nearest = hit.distance;
            aim = hit.point;
        }
        // Very close masonry is a valid interaction target but a poor point for camera convergence.
        float villa = VillaLandingSurface.ViewWeight(transform.position);
        float clearance = Vector3.Distance(eye, aim);
        if (villa > 0 && clearance < 9f)
            aim += forward * ((9f - clearance) * villa);
        _playerCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim - position, Vector3.up));
    }

    private void UpdatePlaygroundSound(float speedEffect)
    {
        if (Application.isFocused && _wind == null)
        {
            _wind = _playerCamera.gameObject.AddComponent<AudioSource>();
            _wind.playOnAwake = false;
            _wind.loop = true;
            _wind.spatialBlend = 0;
            _wind.volume = 0;
            _windClip = MakeWindClip();
            _stepClip = MakeMovementClip("Footstep", 0.09f, 0.29f);
            _wind.clip = _windClip;
            _wind.Play();
        }
        if (_wind == null) return;
        _wind.volume = Mathf.MoveTowards(_wind.volume, Application.isFocused ? 0.085f * speedEffect * speedEffect : 0, Time.deltaTime * 0.18f);
        if (!_cc.isGrounded || IsLow || IsVaulting || PlanarSpeed < 3 || Time.time < _nextStep || !Application.isFocused) return;
        _nextStep = Time.time + Mathf.Lerp(0.54f, 0.27f, Mathf.InverseLerp(5, Playground.SprintSpeed, PlanarSpeed));
        _wind.PlayOneShot(_stepClip, 0.09f + speedEffect * 0.05f);
    }

    private static AudioClip MakeWindClip()
    {
        const int rate = 22050;
        var samples = new float[rate * 2];
        var random = new System.Random(17);
        float low = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            low = Mathf.Lerp(low, (float)random.NextDouble() * 2 - 1, 0.047f);
            float seam = Mathf.Clamp01(Mathf.Min(i, samples.Length - 1 - i) / 250f);
            samples[i] = low * seam;
        }
        var clip = AudioClip.Create("Speed wind", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void DestroyPlaygroundAudio()
    {
        if (_windClip != null) Destroy(_windClip);
        if (_stepClip != null) Destroy(_stepClip);
    }
}
