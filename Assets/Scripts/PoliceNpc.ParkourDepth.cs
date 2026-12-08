using CopsAndRobbers.Phase0;
using UnityEngine;
using UnityEngine.AI;

public partial class PoliceNpc
{
    private const float DepthTrailMemory = 6.2f;
    private Vector3 _seenFeet;
    private float _seenAirClearance;
    private Vector3? _depthRouteGoal;
    private bool _depthRouteLostSight;
    private float _nextDepthPlan, _depthSweepSince, _depthLastMotion;

    private float CoreTrailMemory => SoloTuning.Apply(FeelSetting.Search,
        _depthRouteGoal.HasValue ? DepthTrailMemory : MovementWorldFoundation.CoreFun ? 5.6f : TrailMemory);

    private void ResetDepthRoute()
    {
        _depthRouteGoal = null;
        _depthRouteLostSight = false;
        _seenAirClearance = 0;
        _nextDepthPlan = 0;
        _depthSweepSince = 0;
        _depthLastMotion = float.NegativeInfinity;
    }

    private void ObserveDepthFeet(Vector3 feet)
    {
        _seenFeet = feet;
        if (_observedSpeed > 5f) _depthLastMotion = Time.time;
        _seenAirClearance = Physics.Raycast(feet + Vector3.up * 0.18f, Vector3.down, out var floor, 9,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? feet.y - floor.point.y : 0;
        if (!_depthRouteLostSight) return;
        Debug.Log($"E02_POLICE reacquired at={transform.position:F2} seen={feet:F2}");
        ResetDepthRoute();
        _routedObservation = null;
        _nextDepthPlan = Time.time + 1.4f;
    }

    private bool FollowDepthWhileVisible()
    {
        if (_depthRouteGoal is { } knownGoal)
        {
            // Follow a visible change of direction instead of committing to a stale interception.
            var ahead = Vector3.ProjectOnPlane(knownGoal - _seenFeet, Vector3.up);
            float heightDifference = _seenFeet.y - transform.position.y;
            bool close = heightDifference < 1.8f &&
                Vector3.ProjectOnPlane(_seenFeet - transform.position, Vector3.up).sqrMagnitude < 7.2f * 7.2f;
            bool continuing = Time.time - _depthLastMotion < 0.42f && Vector3.Dot(ahead, _observedHeading) > 0;
            if (!close && continuing)
            {
                FollowObservation(knownGoal);
                return true;
            }
            _depthRouteGoal = null;
            _routedObservation = null;
            _nextDepthPlan = Time.time + 0.75f;
        }
        if (_seenAirClearance < 1.45f || _observedSpeed < 17f || Time.time < _nextDepthPlan) return false;

        _nextDepthPlan = Time.time + 0.45f;
        if (!TryDepthRoute(out Vector3 destination, out float pathLength)) return false;
        _depthRouteGoal = destination;
        _routedObservation = null;
        Debug.Log($"E02_POLICE approach observed={_seenFeet:F2} heading={_observedHeading:F2} air={_seenAirClearance:F2} goal={destination:F2} path={pathLength:F2}");
        FollowObservation(destination);
        return true;
    }

    private bool FollowDepthWhileHidden()
    {
        if (_depthRouteGoal is not { } goal) return false;
        if (!_depthRouteLostSight)
        {
            _depthRouteLostSight = true;
            Debug.Log($"E02_POLICE occluded observed={_seenFeet:F2} goal={goal:F2} memory={DepthTrailMemory:F1}");
        }
        Enter(PoliceState.CutOff);
        FollowObservation(goal);
        if (!_agent.pathPending && FlatOffset(transform.position, goal).sqrMagnitude < 2.2f * 2.2f)
        {
            if (_depthSweepSince <= 0) _depthSweepSince = Time.time;
            // Sweep the expected exit from the route heading, even if the runner never arrives.
            float yaw = Mathf.PingPong((Time.time - _depthSweepSince) * 190f + 75f, 150f) - 75f;
            Vector3 facing = Quaternion.AngleAxis(yaw, Vector3.up) * _observedHeading;
            transform.forward = Vector3.RotateTowards(transform.forward, facing, 540f * Mathf.Deg2Rad * Time.deltaTime, 0);
        }
        return true;
    }

    private bool TryDepthRoute(out Vector3 destination, out float pathLength)
    {
        destination = default;
        pathLength = 0;
        float best = float.PositiveInfinity;
        float roofForward = 0;
        Vector3 roof = Vector3.zero;
        foreach (Transform exit in _coreCourse.SearchExits)
        {
            Vector3 offset = FlatOffset(exit.position, _seenFeet);
            float forward = Vector3.Dot(_observedHeading, offset);
            float side = (offset - _observedHeading * forward).magnitude;
            if (exit.position.y < 3.5f || forward < 6f || forward > 46f || side > 15f ||
                !TryCorePath(exit.position, out var point)) continue;
            float length = CurrentDepthPathLength();
            if (length > 118f) continue;
            float score = side * 1.8f + Mathf.Abs(forward - 25f) * 0.30f + length * 0.15f;
            if (score >= best) continue;
            best = score;
            roof = point;
            roofForward = forward;
            destination = point;
            pathLength = length;
        }
        if (roofForward == 0) return false;

        // A descending exit ahead of the roof can be reached by the ground route. Require a complete NavMesh path.
        float roofLength = pathLength;
        float exitScore = float.PositiveInfinity;
        foreach (Vector3 post in _route ?? System.Array.Empty<Vector3>())
        {
            Vector3 offset = FlatOffset(post, _seenFeet);
            float forward = Vector3.Dot(_observedHeading, offset);
            float afterRoof = forward - roofForward;
            float side = (offset - _observedHeading * forward).magnitude;
            if (afterRoof < 6f || afterRoof > 22f || side > 10f || post.y > roof.y - 1.8f ||
                !TryCorePath(post, out var point)) continue;
            float length = CurrentDepthPathLength();
            if (length > roofLength + 15f) continue;
            float score = length + side * 1.6f;
            if (score >= exitScore) continue;
            exitScore = score;
            destination = point;
            pathLength = length;
        }
        return true;
    }

    private float CurrentDepthPathLength()
    {
        Vector3 previous = transform.position;
        float length = 0;
        foreach (Vector3 corner in _observedPath.corners)
        {
            length += Vector3.Distance(previous, corner);
            previous = corner;
        }
        return length;
    }

    private static Vector3 FlatOffset(Vector3 first, Vector3 second) =>
        Vector3.ProjectOnPlane(first - second, Vector3.up);
}
