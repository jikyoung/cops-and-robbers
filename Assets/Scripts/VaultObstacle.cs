using UnityEngine;

// Attach only to low, solid obstacles meant to be crossed with the jump button.
[RequireComponent(typeof(BoxCollider))]
public sealed class VaultObstacle : MonoBehaviour
{
    public static bool TryFindPath(CharacterController controller, Vector3 direction,
        out Vector3 rise, out Vector3 cross, out Vector3 land)
    {
        rise = cross = land = default;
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
        // Rays can hit the player's other capsule, so select the first non-player surface.
        foreach (var hit in Physics.RaycastAll(origin, direction, radius + 2.1f, layers, triggers))
        {
            if (hit.collider.transform.IsChildOf(player) || hit.distance >= nearest) continue;
            nearest = hit.distance;
            front = hit;
        }
        if (front.collider == null || !front.collider.TryGetComponent<VaultObstacle>(out _) ||
            Vector3.Dot(-front.normal, direction) < 0.65f) return false;

        Bounds box = front.collider.bounds;
        float top = box.max.y;
        if (top - feet.y < 0.7f || top - feet.y > 2.8f) return false;
        float backProbe = Vector3.Distance(origin, box.center) + box.extents.magnitude + 0.5f;
        if (!front.collider.Raycast(new Ray(origin + direction * backProbe, -direction), out var back, backProbe))
            return false;
        if (Vector3.Distance(front.point, back.point) > 3.2f) return false;
        Vector3 touchdown = back.point + direction * (radius + 0.35f);
        Vector3 landingRay = new Vector3(touchdown.x, top + 0.35f, touchdown.z);
        if (!Physics.Raycast(landingRay, Vector3.down, out var ground, top - feet.y + 1.15f, layers, triggers) ||
            ground.collider == front.collider || Mathf.Abs(ground.point.y - feet.y) > 0.65f ||
            Vector3.Angle(ground.normal, Vector3.up) > controller.slopeLimit) return false;

        rise = Vector3.up * (top - feet.y + 0.32f);
        cross = new Vector3(touchdown.x - feet.x, rise.y, touchdown.z - feet.z);
        land = new Vector3(cross.x, ground.point.y + 0.14f - feet.y, cross.z);
        float sweepRadius = Mathf.Max(0.05f, radius - 0.06f);
        Vector3 lower = feet + Vector3.up * (radius + 0.06f);
        Vector3 upper = feet + Vector3.up * (height - radius);
        return Clear(player, lower, upper, sweepRadius, rise) &&
            Clear(player, lower + rise, upper + rise, sweepRadius, cross - rise) &&
            Clear(player, lower + cross, upper + cross, sweepRadius, land - cross);
    }

    private static bool Clear(Transform player, Vector3 lower, Vector3 upper, float radius, Vector3 delta)
    {
        foreach (var hit in Physics.CapsuleCastAll(lower, upper, radius, delta.normalized, delta.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(player)) return false;
        }
        return true;
    }
}
