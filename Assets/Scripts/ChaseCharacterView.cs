using Unity.Netcode;
using UnityEngine;

// Both peers dress the existing replicated motion locally.
public sealed class ChaseCharacterView : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private Renderer _accent;
    [SerializeField] private Transform _leftArm, _leftElbow, _leftHand;
    [SerializeField] private Transform _rightArm, _rightElbow, _rightHand;
    private static readonly int Speed = Animator.StringToHash("Speed");
    private Transform _actor;
    private PoliceNpc _police;
    private PlayerMovement _movement;
    private Vector3 _lastPosition, _slideHeading;
    private Vector3 _standingScale;
    private Quaternion _standingRotation;
    private float _lowBlend, _slideBlend, _airBlend;
    private RunnerPose _runnerPose;
    private Transform _officerHead;
    private Quaternion _headAnimation;
    private float _officerLookYaw;
    private bool _headAdjusted;
    private Vector3 _wallPoseHeading, _wallPoseNormal;
    private float _wallStride, _wallDirectionBlend;
    private PlaygroundAirPose _lastAirPose;
    internal PlaygroundAirPose VisibleAirPose { get; private set; }
    internal bool SlidePoseVisible { get; private set; }

    public Renderer Accent => _accent;

    private void Awake()
    {
        _actor = GetComponentInParent<NetworkObject>().transform;
        _police = _actor.GetComponent<PoliceNpc>();
        _movement = _actor.GetComponent<PlayerMovement>();
        if (_police != null && CopsAndRobbers.Phase0.NeighborhoodExperience.Current != null)
            _officerHead = System.Array.Find(_animator.GetComponentsInChildren<Transform>(), bone => bone.name == "Head");
        _lastPosition = _actor.position;
        if (!CopsAndRobbers.Phase0.ChaseArena.LegacyChaseFixture)
            transform.localScale = Vector3.Scale(transform.localScale,
                _police != null ? new Vector3(1.07f, 1, 1.05f) : new Vector3(0.96f, 1, 0.98f));
        _standingScale = transform.localScale;
        _standingRotation = transform.localRotation;
    }

    private void Update()
    {
        _runnerPose?.Restore();
        if (_headAdjusted)
        {
            _officerHead.localRotation = _headAnimation;
            _headAdjusted = false;
        }
        Vector3 delta = _actor.position - _lastPosition;
        _lastPosition = _actor.position;
        delta.y = 0;
        float speed = delta.sqrMagnitude > 9 && !CopsAndRobbers.Phase0.ChaseArena.LegacyChaseFixture
            ? 0 : delta.magnitude / Mathf.Max(Time.deltaTime, 0.001f);
        bool sliding = _movement != null && _movement.PlaygroundSlideActive;
        bool wasBlendingSlide = _slideBlend > 0;
        if (sliding && speed > 1f) _slideHeading = delta.normalized;
        _slideBlend = Mathf.MoveTowards(_slideBlend, sliding ? 1f : 0f, Time.deltaTime * (sliding ? 12f : 8f));
        var airPose = _movement != null && _movement.UsesPlaygroundMovement && !_movement.IsLow
            ? _movement.AirPose : _police != null && _police.IsSpawned ? _police.TraversalPose.Value : PlaygroundAirPose.Grounded;
        bool inAction = airPose != PlaygroundAirPose.Grounded;
        if (_movement != null && (_movement.UsesParkourDepth || _movement.NeighborhoodBasicParkour))
        {
            bool onWall = airPose is PlaygroundAirPose.Wall or PlaygroundAirPose.WallJump;
            var normal = _movement.DepthPoseWallNormal;
            if (onWall && normal.sqrMagnitude > 0.5f) _wallPoseNormal = normal;
            if (onWall && speed > 1)
                _wallPoseHeading = Vector3.Slerp(_wallPoseHeading.sqrMagnitude > 0 ? _wallPoseHeading : _actor.forward,
                    delta.normalized, 1 - Mathf.Exp(-16f * Time.deltaTime));
            if (airPose == PlaygroundAirPose.Wall)
                _wallStride = Mathf.Repeat(_wallStride + speed * Time.deltaTime / 8f, 1);
            _wallDirectionBlend = Mathf.MoveTowards(_wallDirectionBlend, onWall ? 1f : 0f, Time.deltaTime * (onWall ? 9f : 7f));
            float cadence = Mathf.Lerp(0.8f, 1.14f, Mathf.InverseLerp(5f, 22f, speed));
            _animator.speed = Mathf.Lerp(_animator.speed, cadence, 1 - Mathf.Exp(-12f * Time.deltaTime));
        }
        if (inAction) _lastAirPose = airPose;
        _airBlend = Mathf.MoveTowards(_airBlend, inAction ? 1f : 0f, Time.deltaTime * (inAction ? 15f : 9f));
        bool returningToStride = CompleteGameMode.Active && _movement != null &&
            airPose is PlaygroundAirPose.Land or PlaygroundAirPose.Grounded;
        float overlay = returningToStride ? _slideBlend : Mathf.Max(_slideBlend, _airBlend);
        _animator.SetFloat(Speed, Mathf.Min(speed, 20) * (1 - overlay), 0.12f, Time.deltaTime);
        bool crouching = _movement != null && _movement.IsLow && !sliding;
        if (crouching || _lowBlend > 0 || sliding || wasBlendingSlide || _wallDirectionBlend > 0 || _movement?.UsesParkourDepth == true || _movement?.NeighborhoodBasicParkour == true)
        {
            _lowBlend = Mathf.MoveTowards(_lowBlend, crouching ? 1f : 0f, Time.deltaTime * 9f);
            transform.localScale = Vector3.Scale(_standingScale, new Vector3(1, 1 - _lowBlend * 0.38f, 1));
            float yaw = _slideHeading.sqrMagnitude > 0.1f ? Vector3.SignedAngle(_actor.forward, _slideHeading, _actor.up) : 0;
            float wallYaw = _wallPoseHeading.sqrMagnitude > 0.1f
                ? Mathf.Clamp(Vector3.SignedAngle(_actor.forward, _wallPoseHeading, _actor.up), -80f, 80f) : 0;
            transform.localRotation = Quaternion.Euler(_lowBlend * -12f, yaw * _slideBlend + wallYaw * _wallDirectionBlend, 0)
                * _standingRotation;
        }
    }

    private void LateUpdate()
    {
        SlidePoseVisible = false;
        VisibleAirPose = PlaygroundAirPose.Grounded;
        if (_slideBlend > 0 && _slideBlend >= _airBlend)
        {
            _runnerPose ??= new RunnerPose(_animator.transform);
            SlidePoseVisible = _runnerPose.ApplySlide(transform, _slideBlend, _movement.PlaygroundSlideSurface) && _slideBlend >= 0.85f;
        }
        else if (_airBlend > 0)
        {
            _runnerPose ??= new RunnerPose(_animator.transform);
            bool wallPose = _movement != null && (_movement.UsesParkourDepth || _movement.NeighborhoodBasicParkour) && _wallPoseNormal.sqrMagnitude > 0.5f &&
                _lastAirPose is (PlaygroundAirPose.Wall or PlaygroundAirPose.WallJump);
            bool applied = wallPose
                ? _runnerPose.ApplyDepthWall(transform, _wallPoseNormal, _wallStride, _airBlend, _lastAirPose == PlaygroundAirPose.WallJump,
                    _movement.PlaygroundWallRunning && CopsAndRobbers.Phase0.MovementWorldFoundation.CoreFun ? _movement.SurfacePoint : null)
                : _runnerPose.ApplyAir(transform, _lastAirPose, _airBlend, _movement);
            if (applied && CompleteGameMode.Active && _movement != null)
                _runnerPose.BlendActionChange(_lastAirPose, SoloTuning.Apply(FeelSetting.PoseBlend, 0.10f),
                    PursuitNeighborhood.Current != null && SoloTuning.UseB);
            if (applied && _airBlend >= 0.85f) VisibleAirPose = _lastAirPose;
        }
        if (_airBlend <= 0) _runnerPose?.EndActionBlend();
        if (_police == null || !_police.IsSpawned) return;
        var state = _police.State.Value;
        if (_officerHead != null)
        {
            float scan = state is PoliceState.Search or PoliceState.CutOff ? 24f : state == PoliceState.Patrol ? 12f : 0;
            float fraction = (float)(_police.NetworkManager.ServerTime.Time - _police.StateStart.Value);
            _officerLookYaw = Mathf.MoveTowards(_officerLookYaw, CopsAndRobbers.Phase0.MovementWorldFoundation.CoreFun ? _police.ScanYaw : scan * Mathf.Sin(fraction * 4.3f), 160f * Time.deltaTime);
            _headAnimation = _officerHead.localRotation;
            _officerHead.rotation = Quaternion.AngleAxis(_officerLookYaw, _actor.up) * _officerHead.rotation;
            _headAdjusted = true;
        }
        if (state != PoliceState.Windup && state != PoliceState.Grab && state != PoliceState.Miss && state != PoliceState.Caught) return;
        float phase = Mathf.InverseLerp(0, (float)(_police.StateEnd.Value - _police.StateStart.Value),
            (float)(_police.NetworkManager.ServerTime.Time - _police.StateStart.Value));
        float reach = state switch
        {
            PoliceState.Windup => 0.45f * phase,
            PoliceState.Miss => 1 - phase,
            PoliceState.Caught => 1 - phase,
            _ => 1
        };
        Vector3 forward = _actor.forward;
        Vector3 spread = _actor.right * (state == PoliceState.Windup ? 0.8f : 0.18f);
        PoseArm(_leftArm, _leftElbow, _leftHand, forward - spread, reach);
        PoseArm(_rightArm, _rightElbow, _rightHand, forward + spread, reach);
    }

    private static void PoseArm(Transform arm, Transform elbow, Transform hand, Vector3 direction, float reach)
    {
        arm.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(elbow.position - arm.position, direction), reach) * arm.rotation;
        elbow.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(hand.position - elbow.position, direction), reach) * elbow.rotation;
    }
}
