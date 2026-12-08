using Unity.Netcode;
using UnityEngine;

public static class VaultObstacle
{
    public enum MoveKind { Vault, ClimbOver, Mantle }

    public struct Path
    {
        public MoveKind Kind;
        public Vector3 Retreat, Rise, Cross, Land;
        public Vector3 LeftGrip, RightGrip, Direction;

        public Vector3 Point(int segment) => segment switch
        {
            0 => Vector3.zero,
            1 => Retreat,
            2 => Rise,
            3 => Cross,
            _ => Land
        };
    }

    private const float MinHeightRatio = 0.36f;
    private const float LowHeightRatio = 0.62f;
    private const float MaxHeightRatio = 1.15f;
    private const float MaxCrossDepth = 3.35f;
    private const float LandingLift = 0.16f;
    private const float RiseClearance = 0.34f;
    private const int Layers = Physics.DefaultRaycastLayers;
    private const QueryTriggerInteraction Triggers = QueryTriggerInteraction.Ignore;

    public static bool TryFindPath(CharacterController controller, Vector3 direction, out Path path) =>
        TryFindPath(controller, direction, null, 0, out path);

    internal static bool TryFindJumpGripPath(CharacterController controller, Vector3 direction, float takeoffFeet,
        float jumpClearance, out Path path) =>
        TryFindPath(controller, direction, takeoffFeet, jumpClearance, out path);

    private static bool TryFindPath(CharacterController controller, Vector3 direction, float? takeoffFeet,
        float jumpClearance, out Path path)
    {
        path = default;
        Transform player = controller.transform;
        Vector3 scale = player.lossyScale;
        float radius = controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float height = controller.height * Mathf.Abs(scale.y);
        Vector3 feet = player.TransformPoint(controller.center) - Vector3.up * (height * 0.5f);
        Vector3 origin = feet + Vector3.up * 0.75f;
        RaycastHit front = default;
        float nearest = float.PositiveInfinity;
        float reach = radius + (takeoffFeet.HasValue ? 0.72f : 1.25f);
        foreach (var hit in Physics.RaycastAll(origin, direction, reach, Layers, Triggers))
        {
            if (hit.collider.transform.IsChildOf(player) || hit.distance >= nearest) continue;
            nearest = hit.distance;
            front = hit;
        }
        if (!IsFixedGeometry(front.collider) || Mathf.Abs(front.normal.y) > 0.25f) return false;

        Vector3 across = Vector3.ProjectOnPlane(-front.normal, Vector3.up).normalized;
        if (Vector3.Dot(across, direction) < 0.55f) return false;

        float maxReachHeight = height * (takeoffFeet.HasValue ? 0.91f : MaxHeightRatio);
        float minReachHeight = height * (takeoffFeet.HasValue ? 0.20f : MinHeightRatio);
        float probeY = feet.y + maxReachHeight + 0.45f;
        if (!TrySurface(front.collider, front.point + across * 0.25f, probeY, height, out var lip)) return false;
        if (takeoffFeet.HasValue && Vector3.Angle(lip.normal, Vector3.up) > controller.slopeLimit) return false;
        float rise = lip.point.y - feet.y;
        if (rise < minReachHeight || rise > maxReachHeight) return false;
        // A deliberate second press may catch a just-jumpable high lip when the runner
        // is too close for the full arc. Waist-low obstacles still clear with an ordinary jump.
        float clearance = CompleteGameMode.Active ? Mathf.Min(jumpClearance, height * 0.50f) : jumpClearance;
        if (takeoffFeet.HasValue && lip.point.y <= takeoffFeet.Value + clearance) return false;

        float landingReference = takeoffFeet ?? feet.y;
        bool low = !takeoffFeet.HasValue && rise < height * LowHeightRatio;
        bool canCross = front.collider.Raycast(new Ray(front.point + across * MaxCrossDepth, -across), out var back, MaxCrossDepth)
            && Vector3.Dot(back.normal, across) > 0.5f;
        Vector3 right = Vector3.Cross(Vector3.up, across);

        // Low narrow obstacles favor crossing. A broad top can support a climb and another move from there.
        if (low && canCross && TryFarLanding(front.collider, back.point, landingReference, lip.point.y, across, right, radius, controller.slopeLimit, out var ground)
            && TryBuildPath(controller, feet, height, radius, front, lip.point, ground, across, MoveKind.Vault, out path))
            return true;

        Vector3 stand = front.point + across * (radius + 0.24f);
        if (TrySurface(front.collider, stand, probeY, height, out var top)
            && Mathf.Abs(top.point.y - lip.point.y) <= 0.18f
            && HasSupport(front.collider, top.point, across, right, radius, controller.slopeLimit)
            && TryBuildPath(controller, feet, height, radius, front, lip.point, top.point, across, MoveKind.Mantle, out path))
            return true;

        return !low && canCross && TryFarLanding(front.collider, back.point, landingReference, lip.point.y, across, right, radius, controller.slopeLimit, out ground)
            && TryBuildPath(controller, feet, height, radius, front, lip.point, ground, across, MoveKind.ClimbOver, out path);
    }

    internal static bool IsFixedGeometry(Collider collider)
    {
        return collider != null && collider.attachedRigidbody == null && collider is not CharacterController
            && collider.GetComponentInParent<NetworkObject>() == null;
    }

    private static bool TrySurface(Collider collider, Vector3 at, float startY, float distance, out RaycastHit hit)
    {
        return collider.Raycast(new Ray(new Vector3(at.x, startY, at.z), Vector3.down), out hit, distance);
    }

    private static bool HasSupport(Collider surface, Vector3 centre, Vector3 forward, Vector3 right, float radius, float slope)
    {
        float edge = radius * 0.82f;
        return Supports(surface, centre, 0, 0, slope)
            && Supports(surface, centre, forward.x * edge, forward.z * edge, slope)
            && Supports(surface, centre, -forward.x * edge, -forward.z * edge, slope)
            && Supports(surface, centre, right.x * edge, right.z * edge, slope)
            && Supports(surface, centre, -right.x * edge, -right.z * edge, slope);
    }

    private static bool Supports(Collider surface, Vector3 centre, float x, float z, float slope)
    {
        return TrySurface(surface, centre + new Vector3(x, 0, z), centre.y + 0.20f, 0.40f, out var hit)
            && Vector3.Angle(hit.normal, Vector3.up) <= slope;
    }

    private static bool TryFarLanding(Collider obstacle, Vector3 back, float feetY, float topY, Vector3 across,
        Vector3 right, float radius, float slope, out Vector3 landing)
    {
        landing = default;
        Vector3 at = back + across * (radius + 0.40f);
        var origin = new Vector3(at.x, topY + 0.5f, at.z);
        if (!Physics.Raycast(origin, Vector3.down, out var ground, topY - feetY + 1.15f, Layers, Triggers)
            || ground.collider == obstacle || !IsFixedGeometry(ground.collider)
            || Mathf.Abs(ground.point.y - feetY) > 0.65f
            || !HasSupport(ground.collider, ground.point, across, right, radius, slope)) return false;
        landing = ground.point;
        return true;
    }

    private static bool TryBuildPath(CharacterController controller, Vector3 feet, float height, float radius,
        RaycastHit front, Vector3 lip, Vector3 landing, Vector3 across, MoveKind kind, out Path path)
    {
        path = default;
        float frontGap = Vector3.Dot(front.point - feet, across);
        Vector3 retreat = -across * Mathf.Max(0, radius + 0.12f - frontGap);
        float clearY = Mathf.Max(lip.y, landing.y) - feet.y + RiseClearance;
        Vector3 rise = retreat + Vector3.up * clearY;
        Vector3 cross = new Vector3(landing.x - feet.x, clearY, landing.z - feet.z);
        Vector3 land = new Vector3(cross.x, landing.y + LandingLift - feet.y, cross.z);
        float sweepRadius = Mathf.Max(0.05f, radius - 0.08f);
        Vector3 lower = feet + Vector3.up * (radius + 0.08f);
        Vector3 upper = feet + Vector3.up * (height - radius);
        Transform player = controller.transform;
        if (!Clear(player, lower, upper, sweepRadius, Vector3.zero, retreat) ||
            !Clear(player, lower, upper, sweepRadius, retreat, rise) ||
            !Clear(player, lower, upper, sweepRadius, rise, cross) ||
            !Clear(player, lower, upper, sweepRadius, cross, land)) return false;

        Vector3 edge = lip + Vector3.up * 0.08f;
        Vector3 right = Vector3.Cross(Vector3.up, across);
        path = new Path
        {
            Kind = kind, Direction = across, Retreat = retreat, Rise = rise, Cross = cross, Land = land,
            LeftGrip = Grip(front.collider, edge - right * 0.44f),
            RightGrip = Grip(front.collider, edge + right * 0.44f)
        };
        return true;
    }

    private static Vector3 Grip(Collider wall, Vector3 candidate)
        => wall.ClosestPoint(candidate) + Vector3.up * 0.08f;

    private static bool Clear(Transform player, Vector3 lower, Vector3 upper, float radius, Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        if (delta.sqrMagnitude >= 0.0001f)
        {
            foreach (var hit in Physics.CapsuleCastAll(lower + from, upper + from, radius, delta.normalized, delta.magnitude, Layers, Triggers))
            {
                if (!hit.collider.transform.IsChildOf(player)) return false;
            }
        }
        foreach (var collider in Physics.OverlapCapsule(lower + to, upper + to, radius, Layers, Triggers))
        {
            if (!collider.transform.IsChildOf(player)) return false;
        }
        return true;
    }
}
