using UnityEngine;

// Marks a solid obstacle that can be climbed if the top is in reach and the exit is clear.
[RequireComponent(typeof(BoxCollider))]
public sealed class VaultObstacle : MonoBehaviour
{
    private const float MinHeightRatio = 0.82f;
    private const float MaxHeightRatio = 1.15f;

    public struct Path
    {
        public Vector3 Retreat, Rise, Cross, Land;
        public Vector3 LeftGrip, RightGrip, Direction;
    }

    public static bool TryFindPath(CharacterController controller, Vector3 direction, out Path path)
    {
        path = default;
        Transform player = controller.transform;
        Vector3 scale = player.lossyScale;
        float radius = controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float height = controller.height * Mathf.Abs(scale.y);
        Vector3 feet = player.TransformPoint(controller.center) - Vector3.up * (height * 0.5f);
        Vector3 origin = feet + Vector3.up * 0.75f;
        const int layers = Physics.DefaultRaycastLayers;
        const QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore;
        RaycastHit front = default;
        float nearest = float.PositiveInfinity;
        foreach (var hit in Physics.RaycastAll(origin, direction, radius + 1.25f, layers, triggers))
        {
            if (hit.collider.transform.IsChildOf(player) || hit.distance >= nearest) continue;
            nearest = hit.distance;
            front = hit;
        }
        if (front.collider == null || !front.collider.TryGetComponent<VaultObstacle>(out _)) return false;

        Vector3 across = Vector3.ProjectOnPlane(-front.normal, Vector3.up).normalized;
        if (Vector3.Dot(across, direction) < 0.55f) return false;
        Bounds box = front.collider.bounds;
        float top = box.max.y;
        float heightRatio = (top - feet.y) / height;
        if (heightRatio < MinHeightRatio || heightRatio > MaxHeightRatio) return false;
        // Cross perpendicular to the wall so a diagonal approach still has a predictable exit.
        const float depthProbe = 3.35f;
        if (!front.collider.Raycast(new Ray(front.point + across * depthProbe, -across), out var back, depthProbe))
            return false;

        Vector3 touchdown = back.point + across * (radius + 0.4f);
        Vector3 landingRay = new Vector3(touchdown.x, top + 0.5f, touchdown.z);
        if (!Physics.Raycast(landingRay, Vector3.down, out var ground, top - feet.y + 1.15f, layers, triggers) ||
            ground.collider == front.collider || Mathf.Abs(ground.point.y - feet.y) > 0.65f ||
            Vector3.Angle(ground.normal, Vector3.up) > controller.slopeLimit) return false;

        float frontGap = Vector3.Dot(front.point - feet, across);
        path.Direction = across;
        path.Retreat = -across * Mathf.Max(0, radius + 0.12f - frontGap);
        path.Rise = path.Retreat + Vector3.up * (top - feet.y + 0.34f);
        path.Cross = new Vector3(touchdown.x - feet.x, path.Rise.y, touchdown.z - feet.z);
        path.Land = new Vector3(path.Cross.x, ground.point.y + 0.16f - feet.y, path.Cross.z);
        float sweepRadius = Mathf.Max(0.05f, radius - 0.10f);
        Vector3 lower = feet + Vector3.up * (radius + 0.10f);
        Vector3 upper = feet + Vector3.up * (height - radius);
        if (!Clear(player, lower, upper, sweepRadius, Vector3.zero, path.Retreat) ||
            !Clear(player, lower, upper, sweepRadius, path.Retreat, path.Rise) ||
            !Clear(player, lower, upper, sweepRadius, path.Rise, path.Cross) ||
            !Clear(player, lower, upper, sweepRadius, path.Cross, path.Land)) return false;

        Vector3 topEdge = new Vector3(front.point.x, top + 0.08f, front.point.z) + across * 0.28f;
        Vector3 right = Vector3.Cross(Vector3.up, across);
        path.LeftGrip = Grip(front.collider, topEdge - right * 0.44f);
        path.RightGrip = Grip(front.collider, topEdge + right * 0.44f);
        return true;
    }

    private static Vector3 Grip(Collider wall, Vector3 candidate)
        => wall.ClosestPoint(candidate) + Vector3.up * 0.08f;

    private static bool Clear(Transform player, Vector3 lower, Vector3 upper, float radius, Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        if (delta.sqrMagnitude < 0.0001f) return true;
        foreach (var hit in Physics.CapsuleCastAll(lower + from, upper + from, radius, delta.normalized, delta.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(player)) return false;
        }
        return true;
    }
}
