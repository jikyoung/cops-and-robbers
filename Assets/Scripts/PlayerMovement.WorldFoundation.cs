using CopsAndRobbers.Phase0;
using UnityEngine;

public partial class PlayerMovement
{
    private const float SurfaceContactGrace = 0.11f;
    private const float SurfaceRideTime = 0.85f;
    private const float SurfaceRiseLimit = 5.3f;
    private float _surfaceGroundFeet, _surfaceLastContact, _surfaceTravel;
    private float _surfacePushAt, _surfaceTangentSign;
    private Vector3 _surfacePushPosition, _surfacePushNormal;
    private bool _surfacePushed;
    private Vector3 _firstWallContact;
    internal Vector3 SurfacePoint { get; private set; }
    internal int SurfaceTurns { get; private set; }

    private CollisionFlags MoveFoundationController(Vector3 displacement)
    {
        if (!MovementWorldFoundation.Active) return _cc.Move(displacement);
        float stride = Mathf.Max(0.24f, _cc.radius * Mathf.Abs(transform.lossyScale.x) * 0.44f);
        int steps = Mathf.Clamp(Mathf.CeilToInt(displacement.magnitude / stride), 1, 16);
        var contacts = CollisionFlags.None;
        Vector3 segment = displacement / steps;
        for (int i = 0; i < steps; i++)
        {
            bool canStep = _cc.isGrounded && !IsLow && segment.y <= 0 && !_wallSurface;
            Vector3 before = transform.position;
            Vector3 step = segment;
            bool solidSide = MovementWorldFoundation.CoreFun && _verticalVelocity <= 0 && !PlaygroundWallRunning &&
                ClipSteepMeshFace(ref step);
            var part = _cc.Move(step);
            if (solidSide) part |= CollisionFlags.Sides;
            if (!solidSide && canStep && (part & CollisionFlags.Sides) != 0)
            {
                Vector3 missed = Vector3.ProjectOnPlane(segment - (transform.position - before), Vector3.up);
                if (missed.sqrMagnitude > 0.0008f) part = TryFoundationStep(missed, part);
            }
            contacts |= part;
        }
        return contacts;
    }

    private bool ClipSteepMeshFace(ref Vector3 step)
    {
        Vector3 flat = Vector3.ProjectOnPlane(step, Vector3.up);
        float distance = flat.magnitude;
        if (distance < 0.0001f) return false;
        Vector3 heading = flat / distance;
        float radius = _cc.radius * Mathf.Abs(transform.lossyScale.x);
        float halfHeight = _cc.height * Mathf.Abs(transform.lossyScale.y) * 0.5f;
        Vector3 centre = transform.TransformPoint(_cc.center);
        Vector3 axis = Vector3.up * (halfHeight - radius);
        float skin = radius * 0.19f + 0.08f;
        int count = Physics.CapsuleCastNonAlloc(centre - axis + Vector3.up * 0.10f, centre + axis,
            radius * 0.81f, heading, _playgroundHits, distance + skin, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        float limit = distance;
        for (int i = 0; i < count; i++)
        {
            var hit = _playgroundHits[i];
            if (hit.collider.attachedRigidbody != null || hit.collider.transform.IsChildOf(transform)) continue;
            bool tallSide = hit.collider is MeshCollider || hit.collider is BoxCollider && hit.collider.bounds.max.y > PlaygroundFeet + 1.7f;
            if (tallSide && Mathf.Abs(hit.normal.y) < 0.5f && Vector3.Dot(heading, hit.normal) < -0.53f)
                limit = Mathf.Min(limit, Mathf.Max(0, hit.distance - skin));
        }
        if (limit >= distance) return false;
        step -= heading * (distance - limit);
        return true;
    }

    private CollisionFlags TryFoundationStep(Vector3 missed, CollisionFlags previous)
    {
        const float riseLimit = 1.55f;
        const float clearance = 0.14f;
        Vector3 heading = missed.normalized;
        float reach = _cc.radius * Mathf.Abs(transform.lossyScale.x) + 0.33f;
        Vector3 feet = transform.position;
        feet.y = PlaygroundFeet + 0.10f;
        if (!Physics.Raycast(feet + Vector3.up * 0.09f, heading, out var riser, reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || riser.collider is not BoxCollider ||
            Mathf.Abs(riser.normal.y) > 0.28f)
            return previous;
        Vector3 above = riser.point + heading * 0.22f;
        above.y = feet.y + riseLimit + clearance;
        if (!Physics.Raycast(above, Vector3.down, out var tread, riseLimit + clearance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            tread.collider != riser.collider || tread.normal.y < 0.76f) return previous;
        float rise = tread.point.y - feet.y;
        if (rise < 0.12f || rise > riseLimit) return previous;

        Vector3 before = transform.position;
        float ascent = rise + clearance + 0.10f;
        var upward = _cc.Move(Vector3.up * ascent);
        if ((upward & CollisionFlags.Above) != 0 || transform.position.y < before.y + ascent - 0.045f)
        {
            _cc.Move(Vector3.down * Mathf.Max(0, transform.position.y - before.y));
            return previous;
        }
        var along = _cc.Move(missed);
        var landing = _cc.Move(Vector3.down * (ascent + 0.11f));
        return along | landing;
    }

    private void ResetSurfaceRide()
    {
        _surfaceGroundFeet = PlaygroundFeet;
        _surfaceLastContact = _surfaceTravel = _surfacePushAt = 0;
        _surfacePushNormal = Vector3.zero;
        _surfacePushed = false;
        SurfacePoint = Vector3.zero;
        SurfaceTurns = 0;
    }

    private bool MoveOnFoundationSurface(Vector3 intent, CharacterInputFrame input)
    {
        bool holding = input.IsHeld(CharacterButton.Jump);
        if (_wallSurface == null)
        {
            if (!holding || _airborneRuns >= 2 || PlanarSpeed < 13f || PlaygroundFeet - _surfaceGroundFeet < 0.62f ||
                _surfacePushed && Time.time - _surfacePushAt < 0.23f) return false;
            Vector3 heading = _horizontalVelocity.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, heading);
            if (!FindPlaygroundWall(side, out var start) && !FindPlaygroundWall(-side, out start)) return false;
            Vector3 normal = HorizontalNormal(start);
            Vector3 projected = Vector3.ProjectOnPlane(heading, normal);
            if (projected.sqrMagnitude < 0.42f || Vector3.Dot(projected.normalized, intent) < 0.18f) return false;
            if (_surfacePushed && Vector3.Dot(_surfacePushNormal, normal) > 0.93f &&
                Mathf.Abs(Vector3.Dot(start.point - _surfacePushPosition, normal)) < 2.7f &&
                Vector3.ProjectOnPlane(start.point - _surfacePushPosition, Vector3.up).sqrMagnitude < 64f) return false;
            _wallSurface = start.collider;
            _wallNormal = normal;
            _wallDirection = projected.normalized;
            _surfaceTangentSign = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, normal), _wallDirection));
            _wallRemaining = SurfaceRideTime;
            _airborneRuns++;
            _surfaceLastContact = Time.time;
            _surfaceTravel = Mathf.Min(ProjectedSpeed(), Playground.SprintSpeed);
            _verticalVelocity = Mathf.Min(_verticalVelocity, 3.05f);
            _jumpBufferTimer = _coyoteTimer = 0;
            _jumpedForParkour = false;
            AvailableParkour = null;
        }
        else if (!holding)
        {
            bool push = Time.time - _surfaceLastContact <= SurfaceContactGrace;
            if (push) PushOffFoundationSurface();
            else _wallSurface = null;
            return push;
        }

        if (_wallRemaining <= 0)
        {
            _wallSurface = null;
            return false;
        }
        if (TryFoundationSupport(out var contact))
        {
            Vector3 next = HorizontalNormal(contact);
            if (Vector3.Dot(_wallNormal, next) < 0.70f)
            {
                SurfaceTurns++;
                _surfaceTravel *= 0.94f;
            }
            _wallSurface = contact.collider;
            _wallNormal = next;
            _wallDirection = Vector3.Cross(Vector3.up, next) * _surfaceTangentSign;
            _surfaceLastContact = Time.time;
        }
        else if (Time.time - _surfaceLastContact > SurfaceContactGrace)
        {
            _wallSurface = null;
            return false;
        }

        _wallRemaining -= Time.deltaTime;
        _horizontalVelocity = _wallDirection * _surfaceTravel;
        _verticalVelocity = LimitFoundationRise(Mathf.MoveTowards(_verticalVelocity, -1.05f, 8.5f * Time.deltaTime));
        var movement = _horizontalVelocity - _wallNormal * 2.6f + Vector3.up * _verticalVelocity;
        var contacts = MoveFoundationController(movement * Time.deltaTime);
        HandleExperienceContacts(contacts, false);
        if ((contacts & CollisionFlags.Below) != 0) _wallSurface = null;
        return true;

        float ProjectedSpeed() => Mathf.Max(11f, Vector3.Dot(_horizontalVelocity, _wallDirection));
    }

    private bool MoveOnCoreFunWall(Vector3 intent, CharacterInputFrame input)
    {
        bool held = input.IsHeld(CharacterButton.Jump);
        if (_wallSurface == null)
        {
            if (CompleteGameMode.Active && Time.time < _parkourIntentAt) return false;
            if (!held || intent == Vector3.zero || PlanarSpeed < 10.5f || _airborneRuns >= 3 ||
                PlaygroundFeet < _surfaceGroundFeet + 0.48f || Time.time - _surfacePushAt < 0.15f && _surfacePushed) return false;
            Vector3 heading = _horizontalVelocity.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, heading);
            if (!FindPlaygroundWall(side, out var hit) && !FindPlaygroundWall(-side, out hit) &&
                !FindPlaygroundWall(transform.right, out hit) && !FindPlaygroundWall(-transform.right, out hit) &&
                !FindPlaygroundWall(heading, out hit)) return false;
            Vector3 normal = HorizontalNormal(hit);
            if (_surfacePushed && Vector3.Dot(normal, _surfacePushNormal) > 0.90f &&
                Mathf.Abs(Vector3.Dot(hit.point - _surfacePushPosition, normal)) < 2.5f &&
                Vector3.ProjectOnPlane(hit.point - _surfacePushPosition, Vector3.up).sqrMagnitude < 100f) return false;
            if (_airborneRuns == 2 && Vector3.ProjectOnPlane(hit.point - _firstWallContact, Vector3.up).sqrMagnitude < 81f)
                return false;
            Vector3 tangent = Vector3.Cross(Vector3.up, normal);
            float along = Vector3.Dot(heading, tangent);
            if (Mathf.Abs(along) < 0.18f) along = Vector3.Dot(intent, tangent);
            if (Mathf.Abs(along) < 0.10f) return false;
            _surfaceTangentSign = Mathf.Sign(along);
            _wallDirection = tangent * _surfaceTangentSign;
            _wallNormal = normal;
            _wallSurface = hit.collider;
            SurfacePoint = hit.point;
            if (_airborneRuns++ == 0) _firstWallContact = hit.point;
            _surfaceTravel = Mathf.Clamp(PlanarSpeed * Mathf.Lerp(0.71f, 1f, Mathf.Abs(along)), 10, SpecialSpeedCap);
            _wallRemaining = 1.30f;
            _verticalVelocity = Mathf.Clamp(_verticalVelocity, -2, 5);
            _surfaceLastContact = Time.time;
            _jumpBufferTimer = _coyoteTimer = 0;
            _jumpedForParkour = false;
            AvailableParkour = null;
        }
        if (!held || _wallRemaining <= 0)
        {
            bool launch = !held && Time.time - _surfaceLastContact <= SurfaceContactGrace;
            LeaveCoreFunWall(intent, launch);
            if (!launch) return false;
        }
        else
        {
            if (TryFoundationSupport(out var hit))
            {
                Vector3 normal = HorizontalNormal(hit);
                if (Vector3.Dot(_wallNormal, normal) < 0.70f)
                {
                    SurfaceTurns++;
                    _surfaceTravel *= 0.94f;
                }
                _wallSurface = hit.collider;
                SurfacePoint = hit.point;
                _wallNormal = normal;
                _wallDirection = Vector3.Cross(Vector3.up, normal) * _surfaceTangentSign;
                _surfaceLastContact = Time.time;
            }
            else if (Time.time - _surfaceLastContact > SurfaceContactGrace)
            {
                LeaveCoreFunWall(intent, false);
                return false;
            }

            float drive = Vector3.Dot(intent, _wallDirection);
            float pitch = _cameraPoint.forward.y;
            // Changing direction first spends entry momentum. Looking upward exchanges speed for height.
            float requested = intent == Vector3.zero ? _surfaceTravel * 0.88f : drive * Playground.SprintSpeed;
            _surfaceTravel = Mathf.MoveTowards(_surfaceTravel, requested, (drive < 0 ? 40f : 14f) * Time.deltaTime);
            if (_surfaceTravel < 0)
            {
                _wallDirection = -_wallDirection;
                _surfaceTangentSign *= -1;
                _surfaceTravel = -_surfaceTravel;
            }
            _wallRemaining -= Time.deltaTime * Mathf.Lerp(1.45f, 0.83f, Mathf.Abs(drive));
            float lift = pitch * 9f + Mathf.Lerp(-4f, 0.7f, Mathf.Clamp01(_wallRemaining / 0.75f));
            _verticalVelocity = LimitFoundationRise(Mathf.MoveTowards(_verticalVelocity, lift, 17f * Time.deltaTime));
            _horizontalVelocity = _wallDirection * _surfaceTravel;
        }
        Vector3 contactForce = _wallSurface != null ? -_wallNormal * 2.8f : Vector3.zero;
        var contacts = MoveFoundationController((_horizontalVelocity + contactForce + Vector3.up * _verticalVelocity) * Time.deltaTime);
        HandleExperienceContacts(contacts, false);
        if ((contacts & CollisionFlags.Below) != 0) _wallSurface = null;
        return true;
    }

    private void LeaveCoreFunWall(Vector3 intent, bool launch)
    {
        _surfacePushed = true;
        _surfacePushNormal = _wallNormal;
        _surfacePushPosition = SurfacePoint;
        _surfacePushAt = Time.time;
        _wallSurface = null;
        if (!launch) return;
        Vector3 aim = intent == Vector3.zero ? Vector3.ProjectOnPlane(_cameraPoint.forward, Vector3.up).normalized : intent;
        float across = Mathf.Clamp01(Vector3.Dot(aim, _wallNormal));
        float forward = Vector3.Dot(aim, _wallDirection);
        float pitch = Mathf.Clamp(_cameraPoint.forward.y, -0.8f, 0.85f);
        float carry = _surfaceTravel * Mathf.Lerp(0.88f, 0.35f, across) + forward * 5f;
        float outward = Mathf.Lerp(7.5f, 21f, across);
        _horizontalVelocity = Vector3.ClampMagnitude(_wallDirection * carry + _wallNormal * outward, SpecialSpeedCap);
        _verticalVelocity = LimitFoundationRise(9.2f + 6f * pitch);
        StartPlaygroundJump(_verticalVelocity);
        _jumpedForParkour = true;
        _wallJumpSteerUntil = Time.time + 0.095f;
        _depthPushPoseUntil = Time.time + 0.19f;
    }

    private bool TryFoundationSupport(out RaycastHit hit)
    {
        if (FindPlaygroundWall(-_wallNormal, out hit)) return true;
        Vector3 ahead = _wallDirection * 0.65f;
        Vector3 origin = transform.TransformPoint(_cc.center) + Vector3.up * 0.20f;
        float reach = _cc.radius * Mathf.Abs(transform.lossyScale.x) + 0.90f;
        // Probe both the inside face ahead and the outside return behind the contact seam.
        return Side(origin, _wallDirection, out hit)
            || Side(origin + ahead, -_wallNormal, out hit)
            || Side(origin, (-_wallNormal - _wallDirection * 0.92f).normalized, out hit);

        bool Side(Vector3 from, Vector3 direction, out RaycastHit found) =>
            Physics.Raycast(from, direction, out found, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && Playground.CanRunOn(found.collider) && Mathf.Abs(found.normal.y) < 0.13f
            && Vector3.Dot(_wallNormal, HorizontalNormal(found)) > -0.20f;
    }

    private void PushOffFoundationSurface()
    {
        _surfacePushed = true;
        _surfacePushAt = Time.time;
        _surfacePushNormal = _wallNormal;
        _surfacePushPosition = transform.position;
        _horizontalVelocity = Vector3.ClampMagnitude(_wallDirection * _surfaceTravel * 0.94f + _wallNormal * 7f, SpecialSpeedCap);
        _verticalVelocity = LimitFoundationRise(8.2f);
        StartPlaygroundJump(_verticalVelocity);
        _wallJumpSteerUntil = Time.time + 0.15f;
        _depthPushPoseUntil = Time.time + 0.21f;
        _wallSurface = null;
        var contacts = MoveFoundationController((_horizontalVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime);
        HandleExperienceContacts(contacts, false);
    }

    private float LimitFoundationRise(float velocity)
    {
        if (!MovementWorldFoundation.Active || _airborneRuns == 0 || velocity <= 0) return velocity;
        float available = Mathf.Max(0, _surfaceGroundFeet + (MovementWorldFoundation.CoreFun ? 7.0f : SurfaceRiseLimit) - PlaygroundFeet);
        return Mathf.Min(Mathf.Min(velocity, available / Mathf.Max(Time.deltaTime, 0.001f)),
            Mathf.Sqrt(2 * available * -Physics.gravity.y * _settings.gravityScale));
    }

    private static Vector3 HorizontalNormal(RaycastHit hit) => Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
}
