using System.Collections.Generic;
using CopsAndRobbers.Phase0;
using UnityEngine;

public sealed partial class CompleteGameUI
{
    private Bounds _mapFloor;
    private List<Bounds> _mapBuildings;
    private static readonly Color MapGround = new Color32(44, 67, 69, 255);
    private static readonly Color MapBuilding = new Color32(84, 110, 110, 255);

    private void DrawNavigation(Vector3 target, bool returning)
    {
        var camera = _runner.ActivePlaygroundCamera;
        if (camera == null) return;
        Color color = returning ? Mint : Gold;
        Vector3 at = _runner.transform.position;
        Vector3 flat = Vector3.ProjectOnPlane(target - at, Vector3.up);
        string label = (returning ? "아지트" : "트로피") + "  " + Mathf.RoundToInt(flat.magnitude) + " m";
        Vector3 projected = camera.WorldToViewportPoint(target + Vector3.up * 7.5f);
        Vector2 point = new(projected.x * Width, (1 - projected.y) * Height);
        var safe = Rect.MinMaxRect(67, 87, Width - 67, Height - 153);
        if (projected.z <= 0 || !safe.Contains(point))
        {
            Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
            float angle = Vector3.SignedAngle(forward, flat, Vector3.up) * Mathf.Deg2Rad;
            Vector2 direction = new(Mathf.Sin(angle), -Mathf.Cos(angle));
            float reach = Mathf.Min(safe.width * .5f / Mathf.Max(.001f, Mathf.Abs(direction.x)),
                safe.height * .5f / Mathf.Max(.001f, Mathf.Abs(direction.y)));
            point = safe.center + direction * reach;
            DrawHeading(point, angle * Mathf.Rad2Deg, color);
        }
        else Fill(point.x - 4, point.y - 4, 8, 8, color);
        Fill(point.x - 53, point.y + 10, 106, 22, Panel);
        Text(point.x - 53, point.y + 10, 106, 22, label, 14, color, true, TextAnchor.MiddleCenter);

        if (_mapBuildings == null)
        {
            var arena = ChaseArena.Instance;
            var floor = arena != null ? arena.transform.Find("Floor")?.GetComponent<Collider>() : null;
            if (floor == null) return;
            _mapFloor = floor.bounds;
            _mapBuildings = new List<Bounds>();
            foreach (var collider in arena.GetComponentsInChildren<Collider>())
            {
                var box = collider.bounds;
                if (collider != floor && collider.enabled && !collider.isTrigger && VaultObstacle.IsFixedGeometry(collider)
                    && box.size.y >= 2 && box.size.x >= 2 && box.size.z >= 2) _mapBuildings.Add(box);
            }
        }
        const float w = 142;
        float h = w * _mapFloor.size.z / _mapFloor.size.x;
        float left = Width - w - 19, top = Height - h - 19;
        Fill(left - 3, top - 3, w + 6, h + 6, Panel);
        Fill(left, top, w, h, MapGround);
        Vector2 Map(Vector3 world) => new(left + w * Mathf.InverseLerp(_mapFloor.min.x, _mapFloor.max.x, world.x),
            top + h * (1 - Mathf.InverseLerp(_mapFloor.min.z, _mapFloor.max.z, world.z)));
        foreach (Bounds box in _mapBuildings)
        {
            var lo = Map(box.min);
            var hi = Map(box.max);
            Fill(lo.x, hi.y, hi.x - lo.x, lo.y - hi.y, MapBuilding);
        }
        void Pin(Vector3 world, bool active, Color tint, string name)
        {
            Vector2 p = Map(world);
            float r = active ? 4 : 2.5f;
            Fill(p.x - r - 1, p.y - r - 1, 2*r + 2, 2*r + 2, Ink);
            Fill(p.x - r, p.y - r, 2*r, 2*r, tint);
            Text(p.x + 6, p.y - 8, 40, 17, name, 11, tint, active);
        }
        Pin(CompleteGameMap.TrophyPosition, !returning, Gold, "트로피");
        Pin(CompleteGameMap.HomePosition, returning, Mint, "집");
        DrawHeading(Map(at), _runner.transform.eulerAngles.y, White);
        Text(left + 5, top + 1, 18, 16, "N", 11, White, true);
    }

    private void DrawTinMarker(Vector3 centre)
    {
        var camera = _runner.ActivePlaygroundCamera;
        if (camera == null) return;
        var v = camera.WorldToViewportPoint(centre);
        if (v.z <= 0 || v.x <= 0 || v.x >= 1 || v.y <= 0 || v.y >= 1) return;
        float x = Width * v.x, y = Height * (1 - v.y);
        Fill(x - 12, y - 17, 24, 15, Panel);
        Text(x - 12, y - 17, 24, 15, "통", 11, Mint, true, TextAnchor.MiddleCenter);
        Fill(x - 6, y + 2, 4, 2, Mint);
        Fill(x + 2, y + 2, 4, 2, Mint);
    }

    private static void DrawHeading(Vector2 centre, float clockwise, Color color)
    {
        // Rotate the shape in HUD coordinates. RotateAroundPivot uses a different
        // pivot space when the window is scaled, separating an arrow from its label.
        float radians = clockwise * Mathf.Deg2Rad;
        Vector2 forward = new(Mathf.Sin(radians), -Mathf.Cos(radians));
        Vector2 right = new(-forward.y, forward.x);
        Vector2 tip = centre + 5 * forward;
        Fill(centre.x - 7, centre.y - 7, 14, 14, Panel);
        for (int i = 0; i < 5; i++)
        {
            Vector2 mid = tip - i * 1.65f * forward;
            Vector2 wing = i * 1.05f * right;
            Fill(mid.x + wing.x - 1, mid.y + wing.y - 1, 2.5f, 2.5f, color);
            Fill(mid.x - wing.x - 1, mid.y - wing.y - 1, 2.5f, 2.5f, color);
        }
    }
}
