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
    private float _nextStep;

    private void LateUpdate()
    {
        if (!_isPlaying || !UsesPlaygroundMovement || _playerCamera == null) return;

        if (!_playgroundViewCreated) CreatePlaygroundView();
        _playerCamera.transform.SetPositionAndRotation(_cameraPoint.position, _cameraPoint.rotation);
        float speedEffect = Mathf.InverseLerp(Playground.WalkSpeed + 3, Playground.TopSpeed, PlanarSpeed);
        _slideCameraBlend = Mathf.MoveTowards(_slideCameraBlend, IsSliding ? 1f : 0f, Time.deltaTime * 6f);
        bool framingAir = !IsLow && AirPose is PlaygroundAirPose.Rise or PlaygroundAirPose.Fall or PlaygroundAirPose.Grip;
        _airCameraBlend = Mathf.MoveTowards(_airCameraBlend, framingAir ? 1f : 0f, Time.deltaTime * 6f);
        float roll = PlaygroundWallRunning ? Vector3.Dot(transform.right, _wallNormal) * 4f : -2.2f * _slideCameraBlend;
        _cameraRoll = Mathf.Lerp(_cameraRoll, roll, 1 - Mathf.Exp(-10f * Time.deltaTime));
        _playerCamera.fieldOfView = Mathf.Lerp(_playerCamera.fieldOfView, 70f + 9f * speedEffect + 3.3f * _slideCameraBlend,
            1 - Mathf.Exp(-8f * Time.deltaTime));

        if (CoreExperienceCourse.Current != null && Keyboard.current?.f2Key.wasPressedThisFrame == true)
            TogglePlaygroundView();
        if (PlaygroundThirdPerson) PlaceShoulderCamera();
        else _playerCamera.cullingMask &= ~(1 << LayerMask.NameToLayer("FPV Cull"));
        _playerCamera.transform.rotation *= Quaternion.Euler(0, 0, _cameraRoll);
        if (!Application.isBatchMode) UpdatePlaygroundSound(speedEffect);
    }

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
        Vector3 desiredOffset = -forward * (8.25f + 0.55f * _slideCameraBlend + 2.65f * _airCameraBlend)
            + transform.right * (1.05f + 0.85f * _slideCameraBlend + 0.65f * _airCameraBlend)
            + Vector3.up * (1.60f + 0.7f * _slideCameraBlend + 0.25f * _airCameraBlend);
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
        bool bodyVisible = _cameraArm >= 4.3f;
        _playerCamera.cullingMask = bodyVisible ? _playerCamera.cullingMask | ownLayer : _playerCamera.cullingMask & ~ownLayer;
        // Fall back to the actor's eye in very tight spaces. World aim remains actor-relative.
        if (!bodyVisible) return;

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
