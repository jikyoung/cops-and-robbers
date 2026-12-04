using UnityEngine;

public partial class PlayerMovement
{
    internal const float DepthMaxAirGain = 8.25f;
    private const float DepthLaunchWindowCenter = 0.34f;
    private const float DepthLaunchWindowEdge = 0.30f;

    private float _depthGroundFeet = float.NaN;
    private float _depthWallEntered, _depthEntryQuality, _depthPushPoseUntil;

    internal bool UsesParkourDepth => UsesPlaygroundMovement && CoreRound.Current?.ParkourDepth.Value == true;
    internal Vector3 DepthPoseWallNormal => _networkBridge != null && _networkBridge.IsSpawned && !_networkBridge.IsOwner
        ? _networkBridge.ParkourWallNormal.Value : _wallNormal;
    internal float DepthWallSeconds => Time.time - _depthWallEntered;
    internal float DepthPushQuality { get; private set; }
    internal float DepthGroundFeet => _depthGroundFeet;

    private void ResetParkourDepth()
    {
        _depthGroundFeet = float.NaN;
        _depthWallEntered = _depthEntryQuality = _depthPushPoseUntil = 0;
        DepthPushQuality = 0;
    }

    private void SetParkourTakeoff() => _depthGroundFeet = PlaygroundFeet;

    private void AttachDepthWall(Vector3 inputDirection)
    {
        if (float.IsNaN(_depthGroundFeet)) SetParkourTakeoff();
        _depthWallEntered = Time.time;
        float speedQuality = Mathf.InverseLerp(Playground.WallEntrySpeed, Playground.SprintSpeed, PlanarSpeed);
        float alignment = Mathf.InverseLerp(0.42f, 1f, Vector3.Dot(_wallDirection, inputDirection));
        _depthEntryQuality = 0.54f * speedQuality + 0.46f * alignment;
        // Settle the initial jump against the wall. A later transfer can carry more of its climb.
        float entryRiseLimit = _airborneRuns == 1 ? 5.6f : 7.1f;
        _verticalVelocity = Mathf.Min(Mathf.Clamp(_verticalVelocity, 2.8f + _depthEntryQuality, entryRiseLimit), MaxRiseVelocity());
    }

    private float ContinueDepthWall()
    {
        float lookUp = Mathf.Clamp(_cameraPoint.forward.y, -0.65f, 0.85f);
        float climb = Mathf.Lerp(0.5f, 2.3f, _depthEntryQuality) + 2.3f * lookUp;
        // Each wall rises most strongly on contact. Holding the same surface gradually gives up height.
        float remaining = Mathf.Clamp01(_wallRemaining / Playground.WallDuration);
        float target = Mathf.Lerp(-1.9f, climb, remaining);
        return Mathf.Min(Mathf.MoveTowards(_verticalVelocity, target, 9f * Time.deltaTime), MaxRiseVelocity());
    }

    private void LaunchDepthWallJump(Vector3 inputDirection)
    {
        float elapsed = Time.time - _depthWallEntered;
        float timing = 1f - Mathf.Clamp01(Mathf.Abs(elapsed - DepthLaunchWindowCenter) / DepthLaunchWindowEdge);
        DepthPushQuality = Mathf.Clamp01(0.76f * timing + 0.24f * _depthEntryQuality);
        float aimAway = Mathf.Max(0, Vector3.Dot(inputDirection, _wallNormal));
        float forwardIntent = Mathf.Clamp(Vector3.Dot(inputDirection, _wallDirection), 0.40f, 1f);
        float along = Mathf.Max(18f, PlanarSpeed * Mathf.Lerp(0.75f, 1f, DepthPushQuality)) * forwardIntent;
        float outwards = Mathf.Lerp(12.4f, Playground.WallJumpOut, DepthPushQuality) + 5.5f * aimAway;
        Vector3 launch = _wallDirection * along + _wallNormal * outwards;
        float before = PlanarSpeed;
        _horizontalVelocity = Vector3.ClampMagnitude(launch, Playground.TopSpeed);
        float pitch = Mathf.Clamp(_cameraPoint.forward.y, -0.65f, 0.85f);
        // A second wall starts above the first. Keep neutral aim low enough to land on the terrace;
        // looking up still adds lift when the runner chooses a higher route.
        float chainLift = _airborneRuns > 1 ? 4.3f : 0;
        float rise = Mathf.Max(3.8f, Mathf.Lerp(8.3f, Playground.WallJumpUp + 1.25f, DepthPushQuality)
            + 2.3f * pitch - chainLift);
        _verticalVelocity = Mathf.Min(rise, MaxRiseVelocity());
        _depthPushPoseUntil = Time.time + 0.22f;
        if (Debug.isDebugBuild && CopsAndRobbers.Phase0.MovementPlayground.HasArgument("-core-e01-trial"))
            Debug.Log($"E02_TRANSFER time_on_wall={elapsed:F3} quality={DepthPushQuality:F3} before={before:F2} after={PlanarSpeed:F2} aim_out={aimAway:F2} vertical={_verticalVelocity:F2} horizontal={_horizontalVelocity:F2}");
    }

    private float MaxRiseVelocity()
    {
        float room = Mathf.Max(0, _depthGroundFeet + DepthMaxAirGain - PlaygroundFeet);
        // Use ballistic headroom, including the frame of movement before gravity is applied.
        return Mathf.Min(Mathf.Sqrt(2f * room * -Physics.gravity.y * _settings.gravityScale),
            room / Mathf.Max(Time.deltaTime, 0.001f));
    }
}
