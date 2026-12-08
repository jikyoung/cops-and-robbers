using CopsAndRobbers.Phase0;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public partial class PoliceNpc
{
    // The agent plans on walkable ground. Between two supports the server sweeps the
    // same rise/cross/land segments as a player vault, using the officer's own dimensions.
    internal readonly NetworkVariable<PlaygroundAirPose> TraversalPose = new();
    private VaultObstacle.Path _traversal;
    private Vector3 _traversalStart;
    private int _traversalSegment, _lastSegment;
    private float _arcHeight;
    private bool _traversing, _returning;
    private float _planAfter, _landingPoseUntil, _normalStoppingDistance;
    internal int Climbs { get; private set; }
    internal int Drops { get; private set; }
    internal int Hops { get; private set; }

    private ulong _ledgeRunner = ulong.MaxValue;
    private Vector3 _upperSighting, _dropExit;
    private float _upperSeenAt, _exitSeenAt, _guardUntil, _guardAgainAt;
    private bool _hasUpperSighting, _hasDropExit;
    private int _matchingDrops;

    private void RememberLedge(ulong runner, Vector3 feet, float previousSeen)
    {
        if (_ledgeRunner != runner || Time.time - previousSeen > 6f)
        {
            _ledgeRunner = runner;
            _hasUpperSighting = _hasDropExit = false;
            _matchingDrops = 0;
            _guardUntil = _guardAgainAt = 0;
        }
        if (!WorldRay(feet + Vector3.up * 0.38f, Vector3.down, 0.95f, out var floor)) return;
        Vector3 supported = floor.point;
        if (_hasUpperSighting && Time.time - _upperSeenAt < 4f && _upperSighting.y - supported.y > 2.6f &&
            FlatOffset(supported, _upperSighting).sqrMagnitude < 17f * 17f)
        {
            _matchingDrops = _hasDropExit && Time.time - _exitSeenAt < 14f && FlatOffset(supported, _dropExit).sqrMagnitude < 8f * 8f
                ? _matchingDrops + 1 : 1;
            _dropExit = supported;
            _exitSeenAt = Time.time;
            _hasDropExit = true;
            _hasUpperSighting = false;
        }
        if (!_hasUpperSighting || supported.y >= _upperSighting.y - 0.42f || Time.time - _upperSeenAt > 4f)
        {
            _upperSighting = supported;
            _upperSeenAt = Time.time;
            _hasUpperSighting = true;
        }
    }

    private bool GuardObservedDrop()
    {
        if (!_hasDropExit || _matchingDrops < 1 || Time.time - _exitSeenAt > 12f ||
            Mathf.Abs(transform.position.y - _dropExit.y) > 2.5f ||
            FlatOffset(_lastSeenPosition, _dropExit).sqrMagnitude > 14f * 14f) return false;
        if (Time.time >= _guardUntil)
        {
            if (Time.time < _guardAgainAt || _lastSeenPosition.y < _dropExit.y + 2.5f || !TryCorePath(_dropExit, out _)) return false;
            _guardUntil = Time.time + 2.15f;
            _guardAgainAt = _guardUntil + 2.0f;
            if (Debug.isDebugBuild) Debug.Log($"CORE_FUN_INTERCEPT witnessedDrops={_matchingDrops} exit={_dropExit:F2}");
        }
        FollowObservation(_dropExit);
        if (FlatOffset(transform.position, _dropExit).sqrMagnitude < 5.5f)
        {
            Vector3 facing = FlatOffset(_lastSeenPosition, transform.position);
            if (facing.sqrMagnitude > 0.4f) transform.forward = Vector3.RotateTowards(transform.forward, facing.normalized, 0.68f, 0);
        }
        return true;
    }

    private bool TryTraverseToward(Vector3 observed)
    {
        if (!MovementWorldFoundation.CoreFun || Time.time < _planAfter) return false;
        Vector3 feet = transform.position;
        Vector3 flat = FlatOffset(observed, feet);
        if (flat.sqrMagnitude < 0.64f) return false;
        Vector3 heading = flat.normalized;
        float reach = Mathf.Min(flat.magnitude + 0.9f, 24f);
        if (!PlanAscent(feet, heading, reach, out var launch, out var land, out float lip) &&
            !PlanDescent(feet, heading, reach, observed.y, out launch, out land, out lip)) return false;

        float distance = FlatOffset(launch, feet).magnitude;
        if (distance > 0.55f)
        {
            if (!TryCorePath(launch, out _)) return false;
            _agent.isStopped = false;
            _agent.stoppingDistance = 0.16f;
            _agent.speed = State.Value switch
            {
                PoliceState.Patrol => SoloTuning.Apply(FeelSetting.Patrol, 7f),
                PoliceState.Search or PoliceState.CutOff => SearchSpeed,
                PoliceState.Chase or PoliceState.Found => SoloTuning.Apply(FeelSetting.Chase, _flatChaseSpeed),
                _ => _flatChaseSpeed
            };
            _agent.SetPath(_observedPath);
            _routedObservation = null;
            return true;
        }

        float peak = Mathf.Max(lip, feet.y, land.y) + (land.y < feet.y - 1f ? 0.52f : 0.85f);
        Vector3 rise = Vector3.up * (peak - feet.y);
        Vector3 cross = new Vector3(land.x - feet.x, rise.y, land.z - feet.z);
        _traversal = new VaultObstacle.Path { Direction = heading, Rise = rise, Cross = cross, Land = land - feet };
        _traversalStart = feet;
        bool jump = lip <= feet.y + 1.9f;
        _arcHeight = jump ? Mathf.Max(2.25f, Mathf.Abs(land.y - feet.y) * 0.50f + 1.5f) : 0;
        _lastSegment = jump ? 12 : 4;
        if (!TraversalIsClear())
        {
            if (!jump) return false;
            // The edge can require a hand-supported vault before the fall.
            _arcHeight = 0;
            _lastSegment = 4;
            if (!TraversalIsClear()) return false;
        }
        _traversalSegment = _arcHeight > 0 ? 1 : 2;
        _traversing = true;
        _returning = false;
        _agent.isStopped = true;
        _agent.ResetPath();
        _agent.velocity = Vector3.zero;
        _agent.updatePosition = _agent.updateRotation = false;
        transform.forward = heading;
        _worldSampled = false;
        TraversalPose.Value = PlaygroundAirPose.Rise;
        if (Debug.isDebugBuild) Debug.Log($"CORE_FUN_TRAVERSE start={feet:F2} land={land:F2} lip={lip:F2}");
        return true;
    }

    private bool PlanAscent(Vector3 feet, Vector3 heading, float reach, out Vector3 launch, out Vector3 land, out float lip)
    {
        launch = land = default;
        lip = 0;
        if (!WorldRay(feet + Vector3.up * 0.80f, heading, reach, out var face) || Mathf.Abs(face.normal.y) > 0.30f)
            return false;
        Vector3 across = -Vector3.ProjectOnPlane(face.normal, Vector3.up).normalized;
        if (Vector3.Dot(across, heading) < 0.46f) return false;
        float maxRise = _agent.height * 1.28f;
        Vector3 above = face.point + across * 0.24f;
        above.y = feet.y + maxRise + 0.15f;
        if (!face.collider.Raycast(new Ray(above, Vector3.down), out var top, maxRise + 0.2f) ||
            top.normal.y < 0.73f || top.point.y < feet.y + 0.85f) return false;
        lip = top.point.y;
        launch = face.point - across * (_agent.radius + 0.62f);
        launch.y = feet.y;
        if (!SampleFoot(launch, out launch) || Mathf.Abs(launch.y - feet.y) > 0.65f) return false;
        // A broad roof supports a mantle. Across a narrow fence seek a real far-side landing.
        for (float inset = _agent.radius + 0.48f; inset <= 6.8f; inset += 0.68f)
        {
            Vector3 probe = face.point + across * inset;
            probe.y = lip + 0.38f;
            if (!WorldRay(probe, Vector3.down, lip - feet.y + 1.5f, out var ground) ||
                ground.normal.y < 0.73f || !SampleFoot(ground.point, out land)) continue;
            if (Vector3.Dot(land - face.point, across) < _agent.radius + 0.12f) continue;
            if (ground.collider == face.collider && Mathf.Abs(land.y - lip) < 0.42f) return true;
            if (ground.collider != face.collider && land.y < lip - 0.45f &&
                !WorldRay(land + Vector3.up * 0.7f, -across, _agent.radius + 0.1f, out _)) return true;
        }
        return false;
    }

    private bool PlanDescent(Vector3 feet, Vector3 heading, float reach, float observedY,
        out Vector3 launch, out Vector3 land, out float lip)
    {
        launch = land = default;
        lip = feet.y;
        if (!_agent.Raycast(feet + heading * reach, out var edge) || Mathf.Abs(edge.position.y - feet.y) > 1.4f) return false;
        // The NavMesh edge is inset from the physical edge by the baked agent radius.
        launch = edge.position - heading * 0.28f;
        if (!SampleFoot(launch, out launch)) return false;
        for (float gap = 3.0f; gap <= 11f; gap += 0.72f)
        {
            Vector3 origin = edge.position + heading * gap + Vector3.up * 4.35f;
            if (!WorldRay(origin, Vector3.down, 18.5f, out var ground) || ground.normal.y < 0.73f ||
                !SampleFoot(ground.point, out land)) continue;
            float drop = launch.y - land.y;
            if (drop > 1.1f && observedY < launch.y - 0.8f && land.y >= observedY - 1.25f) return true;
            Vector3 middle = (launch + land) * 0.5f;
            middle.y = launch.y + 0.32f;
            // Small drops between roofs still require a real gap and a swept landing.
            if (drop > -3.8f && drop <= 1.1f && Mathf.Abs(observedY - land.y) < 1.8f &&
                !WorldRay(middle, Vector3.down, 0.9f, out _)) return true;
        }
        return false;
    }

    private bool WorldRay(Vector3 origin, Vector3 direction, float reach, out RaycastHit nearest)
    {
        nearest = default;
        int count = Physics.RaycastNonAlloc(origin, direction, _worldObstacleHits, reach,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float best = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = _worldObstacleHits[i];
            if (hit.distance >= best || !hit.collider.transform.IsChildOf(ChaseArena.Instance.transform)) continue;
            nearest = hit;
            best = hit.distance;
        }
        return best < float.PositiveInfinity;
    }

    private bool SampleFoot(Vector3 support, out Vector3 foot)
    {
        foot = default;
        if (!NavMesh.SamplePosition(support, out var hit, 1.05f, PathFilter) ||
            Mathf.Abs(hit.position.y - support.y) > 0.48f || FlatOffset(hit.position, support).sqrMagnitude > 0.8f) return false;
        foot = hit.position;
        return true;
    }

    private bool ClearTraversal(Vector3 from, Vector3 to)
    {
        Vector3 delta = to - from;
        if (delta.sqrMagnitude < 0.000001f) return true;
        float radius = _agent.radius - 0.04f;
        Vector3 bottom = from + Vector3.up * (_agent.radius + 0.12f);
        Vector3 top = from + Vector3.up * (_agent.height - _agent.radius);
        int count = Physics.CapsuleCastNonAlloc(bottom, top, radius, delta.normalized, _worldObstacleHits,
            delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (count == _worldObstacleHits.Length) return false;
        for (int i = 0; i < count; i++)
            if (_worldObstacleHits[i].collider.transform.IsChildOf(ChaseArena.Instance.transform)) return false;
        return true;
    }

    private Vector3 TraversalPoint(int index)
    {
        if (_arcHeight <= 0) return _traversalStart + _traversal.Point(index);
        float t = (float)index / _lastSegment;
        return _traversalStart + _traversal.Land * t + Vector3.up * (4f * _arcHeight * t * (1f - t));
    }

    private bool TraversalIsClear()
    {
        for (int i = 1; i <= _lastSegment; i++)
            if (!ClearTraversal(TraversalPoint(i - 1), TraversalPoint(i))) return false;
        return true;
    }

    private void AdvanceTraversal()
    {
        float remaining = 15.5f * Time.deltaTime;
        while (remaining > 0.0001f)
        {
            Vector3 goal = TraversalPoint(_traversalSegment);
            Vector3 from = transform.position;
            Vector3 next = Vector3.MoveTowards(from, goal, remaining);
            if (!ClearTraversal(from, next))
            {
                if (!_returning)
                {
                    _returning = true;
                    _traversalSegment--;
                }
                return;
            }
            transform.position = next;
            remaining -= Vector3.Distance(from, next);
            if ((next - goal).sqrMagnitude > 0.00001f) break;
            if (_returning ? _traversalSegment == 0 : _traversalSegment == _lastSegment)
            {
                // Rebind only at the already occupied physical landing, also on separate NavMesh islands.
                if (!SampleFoot(next, out var foot) || (foot - next).sqrMagnitude > 0.16f || !_agent.Warp(foot))
                {
                    _returning = true;
                    _traversalSegment = Mathf.Max(0, _traversalSegment - 1);
                    return;
                }
                if (!_returning)
                {
                    if (_traversal.Land.y > 2.6f) Climbs++;
                    else if (_traversal.Land.y < -1f) Drops++;
                    else Hops++;
                }
                FinishTraversal();
                return;
            }
            _traversalSegment += _returning ? -1 : 1;
            TraversalPose.Value = TraversalPoint(_traversalSegment).y < next.y - 0.01f ? PlaygroundAirPose.Fall :
                _arcHeight == 0 && _traversal.Land.y > 2.6f ? PlaygroundAirPose.Grip : PlaygroundAirPose.Rise;
        }
    }

    private void FinishTraversal()
    {
        _traversing = false;
        _agent.updatePosition = _agent.updateRotation = true;
        _agent.isStopped = false;
        _agent.stoppingDistance = _normalStoppingDistance;
        _routedObservation = null;
        _worldSampled = false;
        _planAfter = Time.time + 0.14f;
        TraversalPose.Value = PlaygroundAirPose.Land;
        _landingPoseUntil = Time.time + 0.16f;
    }
}
