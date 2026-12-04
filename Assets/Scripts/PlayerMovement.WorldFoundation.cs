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
            var part = _cc.Move(segment);
            if (canStep && (part & CollisionFlags.Sides) != 0)
            {
                Vector3 missed = Vector3.ProjectOnPlane(segment - (transform.position - before), Vector3.up);
                if (missed.sqrMagnitude > 0.0008f) part = TryFoundationStep(missed, part);
            }
            contacts |= part;
        }
        return contacts;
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
        float available = Mathf.Max(0, _surfaceGroundFeet + SurfaceRiseLimit - PlaygroundFeet);
        return Mathf.Min(Mathf.Min(velocity, available / Mathf.Max(Time.deltaTime, 0.001f)),
            Mathf.Sqrt(2 * available * -Physics.gravity.y * _settings.gravityScale));
    }

    private static Vector3 HorizontalNormal(RaycastHit hit) => Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
}
