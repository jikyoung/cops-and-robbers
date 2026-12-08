using System;
using UnityEngine;

// Apply action poses after locomotion, then restore the underlying pose before its next update.
internal sealed class RunnerPose
{
    private readonly Transform _body, _hips, _torso;
    private readonly Transform _leftArm, _leftForearm, _leftHand, _rightArm, _rightForearm, _rightHand;
    private readonly Leg _left, _right;
    private readonly Transform[] _posedBones;
    private readonly Pose[] _animationPose;
    private bool _applied;
    private Pose[] _lastShown, _transitionStart;
    private PlaygroundAirPose _shownAction;
    private float _blendAge;
    private bool _hasPreviousAction, _changingGrip;

    internal void EndActionBlend() => _hasPreviousAction = false;

    private readonly struct Leg
    {
        public readonly Transform Thigh, Calf, Ankle, Foot, Toe;

        public Leg(Transform thigh, Transform calf, Transform ankle, Transform foot, Transform toe)
        {
            Thigh = thigh;
            Calf = calf;
            Ankle = ankle;
            Foot = foot;
            Toe = toe;
        }

        public float Length => Vector3.Distance(Thigh.position, Calf.position) + Vector3.Distance(Calf.position, Ankle.position);

        public void PoseLeg(Vector3 thighDirection, Vector3 calfDirection, Vector3 toeDirection, float weight)
        {
            Point(Thigh, Calf, thighDirection, weight);
            Point(Calf, Ankle, calfDirection, weight);
            Foot.position = Vector3.Lerp(Foot.position, Ankle.position, weight);
            Point(Foot, Toe, toeDirection, weight);
        }

        public void PlaceFoot(Vector3 contact, Vector3 forward, Vector3 bend, float weight)
        {
            ReachContact(Thigh, Calf, Ankle, contact, bend, weight);
            Foot.position = Vector3.Lerp(Foot.position, Ankle.position, weight);
            Point(Foot, Toe, forward, weight);
        }
    }

    public RunnerPose(Transform rig)
    {
        var bones = rig.GetComponentsInChildren<Transform>();
        _body = Find("Body");
        _hips = Find("Hips");
        _torso = Find("Torso");
        _left = GetLeg(".L");
        _right = GetLeg(".R");
        _leftArm = Find("UpperArm.L");
        _leftForearm = Find("LowerArm.L");
        _leftHand = Find("Fist.L");
        _rightArm = Find("UpperArm.R");
        _rightForearm = Find("LowerArm.R");
        _rightHand = Find("Fist.R");
        _posedBones = new[] { _body?.parent, _body, _hips, _torso, _left.Thigh, _left.Calf, _left.Foot,
            _right.Thigh, _right.Calf, _right.Foot, _leftArm, _leftForearm, _rightArm, _rightForearm };
        _animationPose = new Pose[_posedBones.Length];

        Transform Find(string boneName) => Array.Find(bones, bone => bone.name == boneName);
        Leg GetLeg(string side) => new Leg(Find("UpperLeg" + side), Find("LowerLeg" + side), Find("LowerLeg" + side + "_end"),
            Find("Foot" + side), Find("Foot" + side + "_end"));
    }

    public void Restore()
    {
        if (!_applied) return;
        for (int i = 0; i < _posedBones.Length; i++)
            _posedBones[i].SetLocalPositionAndRotation(_animationPose[i].position, _animationPose[i].rotation);
        _applied = false;
    }

    // Two airborne actions can both have full overlay weight. Blend their displayed bone poses
    // while Restore continues to give the locomotion animator its own unmodified base.
    internal void BlendActionChange(PlaygroundAirPose action, float duration, bool softenGrip)
    {
        if (_lastShown == null)
        {
            _lastShown = new Pose[_posedBones.Length];
            _transitionStart = new Pose[_posedBones.Length];
        }
        if (!_hasPreviousAction)
        {
            _hasPreviousAction = true;
            _shownAction = action;
            _changingGrip = false;
            _blendAge = duration;
        }
        if (action != _shownAction)
        {
            Array.Copy(_lastShown, _transitionStart, _lastShown.Length);
            _changingGrip = action == PlaygroundAirPose.Grip || _shownAction == PlaygroundAirPose.Grip;
            _shownAction = action;
            _blendAge = 0;
        }
        _blendAge += Time.deltaTime;
        float weight = Mathf.SmoothStep(0, 1, Mathf.Clamp01(_blendAge / duration));
        for (int i = 0; i < _posedBones.Length; i++)
        {
            Transform bone = _posedBones[i];
            if (weight < 1)
                bone.SetLocalPositionAndRotation(Vector3.Lerp(_transitionStart[i].position, bone.localPosition, weight),
                    Quaternion.Slerp(_transitionStart[i].rotation, bone.localRotation, weight));
            if (softenGrip && _changingGrip && (_blendAge < duration || action == PlaygroundAirPose.Grip) &&
                (bone == _leftArm || bone == _rightArm || bone == _leftForearm || bone == _rightForearm))
                bone.localRotation = Quaternion.RotateTowards(_lastShown[i].rotation, bone.localRotation, 820f * Time.deltaTime);
            _lastShown[i] = new Pose(bone.localPosition, bone.localRotation);
        }
    }

    private bool SaveAnimationPose()
    {
        if (Array.Exists(_posedBones, bone => bone == null) || _left.Ankle == null || _left.Toe == null ||
            _right.Ankle == null || _right.Toe == null || _leftHand == null || _rightHand == null) return false;

        for (int i = 0; i < _posedBones.Length; i++)
            _animationPose[i] = new Pose(_posedBones[i].localPosition, _posedBones[i].localRotation);
        _applied = true;
        return true;
    }

    public bool ApplySlide(Transform actor, float weight, RaycastHit? surface)
    {
        if (!SaveAnimationPose()) return false;
        var forward = actor.forward;
        var right = actor.right;
        var up = actor.up;
        _body.position -= up * (_left.Length * 0.61f * weight);
        _hips.rotation = Quaternion.AngleAxis(-25f * weight, right) * _hips.rotation;
        _torso.rotation = Quaternion.AngleAxis(-16f * weight, up) * _torso.rotation;
        _left.PoseLeg(forward - up * 0.21f - right * 0.09f, forward - up * 0.39f - right * 0.10f, forward + up * 0.44f, weight);
        _right.PoseLeg(forward * 0.58f + up * 0.16f + right * 0.68f, -forward * 0.57f - up * 0.81f, forward + right * 0.35f, weight);
        Point(_leftArm, _leftForearm, -up * 0.8f - right * 0.53f - forward * 0.45f, weight);
        Point(_leftForearm, _leftHand, -up * 0.9f - forward * 0.29f, weight);
        Point(_rightArm, _rightForearm, right * 0.81f + forward * 0.35f - up * 0.28f, weight);
        Point(_rightForearm, _rightHand, forward * 0.65f + right * 0.3f + up * 0.35f, weight);
        AlignHeels(actor.up, surface, weight);
        return true;
    }

    public bool ApplyAir(Transform actor, PlaygroundAirPose pose, float weight, PlayerMovement movement)
    {
        if (!SaveAnimationPose()) return false;
        var forward = actor.forward;
        var right = actor.right;
        var up = actor.up;
        switch (pose)
        {
            case PlaygroundAirPose.Rise:
            case PlaygroundAirPose.Wall:
                _hips.rotation = Quaternion.AngleAxis(9f * weight, right) * _hips.rotation;
                _left.PoseLeg(forward * 0.82f - up * 0.35f, -up - forward * 0.23f, forward, weight);
                _right.PoseLeg(-up * 0.75f - forward * 0.55f, -up * 0.58f - forward * 0.78f, forward - up * 0.15f, weight);
                PoseArms(-up * 0.62f - forward * 0.58f - right * 0.22f, -up * 0.35f + forward * 0.57f,
                    forward * 0.76f - up * 0.36f + right * 0.28f, up * 0.64f + forward * 0.44f, weight);
                break;
            case PlaygroundAirPose.Fall:
            case PlaygroundAirPose.Land:
                if (pose == PlaygroundAirPose.Land) _body.position -= up * (_left.Length * 0.15f * weight);
                _hips.rotation = Quaternion.AngleAxis(12f * weight, right) * _hips.rotation;
                _left.PoseLeg(-up * 0.80f + forward * 0.51f - right * 0.15f, -up * 0.86f - forward * 0.40f, forward, weight);
                _right.PoseLeg(-up * 0.94f + forward * 0.29f + right * 0.22f, -up * 0.90f - forward * 0.29f, forward, weight);
                PoseArms(-right * 0.78f - up * 0.48f + forward * 0.19f, forward * 0.73f - up * 0.13f,
                    right * 0.79f - up * 0.48f + forward * 0.18f, forward * 0.73f - up * 0.13f, weight);
                if (pose == PlaygroundAirPose.Land) AlignHeels(up, movement?.PlaygroundSlideSurface, weight);
                break;
            case PlaygroundAirPose.Grip:
                _hips.rotation = Quaternion.AngleAxis(19f * weight, right) * _hips.rotation;
                _left.PoseLeg(forward * 0.93f - right * 0.18f, -up * 0.86f - forward * 0.31f, forward + up * 0.21f, weight);
                _right.PoseLeg(forward * 0.80f - up * 0.13f + right * 0.25f, -up * 0.70f - forward * 0.62f, forward, weight);
                PoseArms(forward * 0.89f - up * 0.2f - right * 0.18f, forward * 0.74f + up * 0.38f,
                    forward * 0.89f - up * 0.2f + right * 0.18f, forward * 0.74f + up * 0.38f, weight);
                float contact = (movement?.PlaygroundGripWeight ?? 0f) * weight;
                if (contact > 0)
                {
                    if (VillaLandingSurface.ViewWeight(actor.position) > 0.5f)
                    {
                        // Hips follow the controller while the wrists bear weight on the measured lip.
                        Vector3 bend = -up - forward * 0.50f;
                        ReachContact(_leftArm, _leftForearm, _leftHand, movement.PlaygroundLeftGrip, bend - right * 0.35f, weight * Mathf.SmoothStep(0, 1, contact));
                        ReachContact(_rightArm, _rightForearm, _rightHand, movement.PlaygroundRightGrip, bend + right * 0.35f, weight * Mathf.SmoothStep(0, 1, contact * 1.12f));
                    }
                    else
                    {
                        Reach(_leftArm, _leftForearm, _leftHand, movement.PlaygroundLeftGrip, contact);
                        Reach(_rightArm, _rightForearm, _rightHand, movement.PlaygroundRightGrip, contact);
                    }
                }
                break;
        }
        return true;
    }

    private Vector3 _palmPlant, _plantNormal;
    private float _plantTime = -1f;

    public bool ApplyDepthWall(Transform actor, Vector3 wallNormal, float stride, float weight, bool pushing, Vector3? contactPoint = null)
    {
        if (!SaveAnimationPose()) return false;
        Vector3 up = actor.up;
        Vector3 toward = -wallNormal.normalized;
        Vector3 forward = Vector3.ProjectOnPlane(actor.forward, wallNormal);
        if (forward.sqrMagnitude < 0.15f)
            forward = Vector3.Cross(up, toward) * Mathf.Sign(Vector3.Dot(actor.right, toward));
        forward.Normalize();
        bool wallOnRight = Vector3.Dot(actor.right, toward) > 0;
        float cycle = Mathf.Sin(stride * 2 * Mathf.PI);
        float lean = pushing ? -10f : 18f + 4f * cycle;
        _hips.rotation = Quaternion.AngleAxis(lean * weight * (wallOnRight ? 1 : -1), forward) * _hips.rotation;
        _torso.rotation = Quaternion.AngleAxis((pushing ? 11f : 7f) * weight, actor.right) * _torso.rotation;
        _body.position += toward * ((pushing ? -0.09f : 0.20f) * weight);
        Leg inside = wallOnRight ? _right : _left;
        Leg outside = wallOnRight ? _left : _right;
        Transform nearArm = wallOnRight ? _rightArm : _leftArm;
        Transform nearElbow = wallOnRight ? _rightForearm : _leftForearm;
        Transform nearHand = wallOnRight ? _rightHand : _leftHand;
        Transform farArm = wallOnRight ? _leftArm : _rightArm;
        Transform farElbow = wallOnRight ? _leftForearm : _rightForearm;
        Transform farHand = wallOnRight ? _leftHand : _rightHand;
        inside.PoseLeg(forward * (0.4f + 0.33f * cycle) + toward * 0.75f - up * 0.42f,
            -up * 0.55f + toward * 0.8f - forward * 0.35f, forward + up * 0.12f, weight);
        outside.PoseLeg(forward * (0.55f - 0.38f * cycle) - toward * 0.28f - up * 0.71f,
            -up * 0.7f - forward * (0.55f + 0.23f * cycle), forward, weight);
        Point(nearArm, nearElbow, toward * 0.6f + forward * 0.74f - up * 0.29f, weight);
        Point(nearElbow, nearHand, forward * 0.6f + toward * 0.64f + up * 0.2f, weight);
        Point(farArm, farElbow, -toward * 0.42f + forward * (pushing ? 0.7f : -cycle * 0.5f) - up * 0.68f, weight);
        Point(farElbow, farHand, up * 0.65f + forward * 0.62f, weight);

        if (!contactPoint.HasValue && Physics.Raycast(_hips.position, toward, out var wall, 3.2f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && Vector3.Dot(wall.normal, -toward) > 0.9f) contactPoint = wall.point;
        if (!pushing && contactPoint.HasValue)
        {
            Vector3 handGoal = ProjectToWall(nearHand.position + forward * 0.18f + up * 0.2f);
            if (VillaLandingSurface.ViewWeight(actor.position) > 0.5f)
            {
                // Hold a fixed point for the load-bearing part of a stride, then reach ahead.
                if (Time.time - _plantTime > 0.13f || Vector3.Dot(wallNormal, _plantNormal) < 0.86f ||
                    Vector3.Distance(nearArm.position, _palmPlant) > Vector3.Distance(nearArm.position, nearElbow.position) + Vector3.Distance(nearElbow.position, nearHand.position))
                {
                    _palmPlant = handGoal + forward * 0.32f;
                    _plantNormal = wallNormal;
                    _plantTime = Time.time;
                }
                handGoal = _palmPlant;
            }
            Vector3 footGoal = ProjectToWall(inside.Foot.position - forward * 0.35f * cycle);
            ReachContact(nearArm, nearElbow, nearHand, handGoal, -up, weight * 0.96f);
            float plant = Mathf.InverseLerp(0.62f, 0.06f, Mathf.Abs(cycle));
            inside.PlaceFoot(footGoal, forward + up * 0.12f, forward + up, weight * plant * 0.84f);

            Vector3 ProjectToWall(Vector3 point) =>
                point - wallNormal * (Vector3.Dot(point - contactPoint.Value, wallNormal) - 0.075f);
        }
        return true;
    }

    private static void ReachContact(Transform root, Transform joint, Transform end, Vector3 target, Vector3 bend, float weight)
    {
        float first = Vector3.Distance(root.position, joint.position);
        float second = Vector3.Distance(joint.position, end.position);
        var offset = target - root.position;
        if (offset.sqrMagnitude < 0.001f || first < 0.01f || second < 0.01f) return;
        Vector3 line = offset.normalized;
        Vector3 pole = Vector3.ProjectOnPlane(bend, line).normalized;
        if (pole.sqrMagnitude < 0.1f) return;
        float distance = Mathf.Clamp(offset.magnitude, Mathf.Abs(first - second) + 0.005f, first + second - 0.005f);
        float along = (first * first - second * second + distance * distance) / (2 * distance);
        Vector3 direction = line * along + pole * Mathf.Sqrt(Mathf.Max(0, first * first - along * along));
        Point(root, joint, direction, weight);
        Point(joint, end, root.position + line * distance - joint.position, weight);
    }

    private void AlignHeels(Vector3 up, RaycastHit? surface, float weight)
    {
        if (surface is not { } ground || ground.normal.y <= 0.7f) return;
        float heel = Mathf.Min(Vector3.Dot(_left.Foot.position - ground.point, ground.normal),
            Vector3.Dot(_right.Foot.position - ground.point, ground.normal));
        _body.parent.position -= up * (Mathf.Clamp((heel - 0.14f) / ground.normal.y, -0.4f, 1.4f) * weight);
    }

    private void PoseArms(Vector3 leftUpper, Vector3 leftLower, Vector3 rightUpper, Vector3 rightLower, float weight)
    {
        Point(_leftArm, _leftForearm, leftUpper, weight);
        Point(_leftForearm, _leftHand, leftLower, weight);
        Point(_rightArm, _rightForearm, rightUpper, weight);
        Point(_rightForearm, _rightHand, rightLower, weight);
    }

    private static void Reach(Transform arm, Transform elbow, Transform hand, Vector3 grip, float weight)
    {
        Point(arm, elbow, grip - arm.position, weight * 0.72f);
        Point(elbow, hand, grip - elbow.position, weight);
    }

    private static void Point(Transform start, Transform end, Vector3 direction, float weight)
    {
        var offset = end.position - start.position;
        start.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(offset, direction), weight) * start.rotation;
    }
}
