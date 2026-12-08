using CopsAndRobbers.Phase0;
using UnityEngine;
using UnityEngine.AI;

public partial class PoliceNpc
{
    private readonly RaycastHit[] _worldObstacleHits = new RaycastHit[24];
    private float[] _zoneVisited, _zoneBlockedUntil;
    private int _zone = -1;
    private float _zoneProgressAt, _zoneDistance;
    private Vector3 _worldLastPosition, _zoneGoal, _zoneCheckpoint;
    private float _zoneDeadline;
    internal int WorldReroutes { get; private set; }
    private bool _worldSampled;
    private float _worldBlockAt = float.NegativeInfinity;

    internal bool MarketPatrol { get; set; }
    private Transform[] PatrolBlocks => PursuitNeighborhood.Current != null
        ? PursuitNeighborhood.Current.Blocks(MarketPatrol, CoreRound.Current?.PatrolOfficer != null)
        : MovementWorldFoundation.Current.Zones;

    private void ResetWorldFoundation()
    {
        if (!MovementWorldFoundation.Active) return;
        int count = PatrolBlocks.Length;
        _zoneVisited = new float[count];
        System.Array.Fill(_zoneVisited, -180f);
        _zoneBlockedUntil = new float[count];
        _zone = -1;
        WorldReroutes = 0;
        _worldSampled = false;
        _worldBlockAt = float.NegativeInfinity;
    }

    private void LateUpdate()
    {
        if (!MovementWorldFoundation.Active || !IsSpawned || !IsServer || !_agent.isOnNavMesh || _traversing) return;
        Vector3 position = transform.position;
        Vector3 delta = Vector3.ProjectOnPlane(position - _worldLastPosition, Vector3.up);
        float distance = delta.magnitude;
        // Round placement and network teleports do not represent a travelled segment.
        if (_worldSampled && distance > 0.025f && distance < Mathf.Max(3f, _lungeSpeed * Time.deltaTime * 1.30f) &&
            ClipWorldObstacle(_worldLastPosition, delta / distance, ref distance))
        {
            Vector3 safe = _worldLastPosition + delta.normalized * distance;
            _agent.nextPosition = safe;
            transform.position = safe;
            _worldBlockAt = Time.time;
            _routedObservation = null;
        }
        _worldLastPosition = transform.position;
        _worldSampled = true;
    }

    private bool ClipWorldObstacle(Vector3 from, Vector3 heading, ref float distance)
    {
        if (distance <= 0) return false;
        float radius = Mathf.Max(0.35f, _agent.radius);
        Vector3 bottom = from + Vector3.up * (radius + 0.78f);
        Vector3 top = from + Vector3.up * Mathf.Max(radius + 0.78f, _agent.height - radius - 0.36f);
        const float skin = 0.11f;
        int count = Physics.CapsuleCastNonAlloc(bottom, top, radius, heading, _worldObstacleHits, distance + skin,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float limit = distance;
        for (int i = 0; i < count; i++)
        {
            var hit = _worldObstacleHits[i];
            if (hit.normal.y > 0.62f || !hit.collider.transform.IsChildOf(ChaseArena.Instance.transform)) continue;
            limit = Mathf.Min(limit, Mathf.Max(0, hit.distance - skin));
        }
        if (limit >= distance) return false;
        distance = limit;
        return true;
    }

    private void PatrolWorldZones()
    {
        if (CompleteGameMode.Active && (CheckDeliveryCrossing() || PatrolSurveyRoof())) return;
        var zones = PatrolBlocks;
        if (_zoneVisited == null) ResetWorldFoundation();
        _agent.speed = SoloTuning.Apply(FeelSetting.Patrol, 7f);
        _agent.isStopped = false;
        if (_zone >= 0 && _agent.pathPending) return;
        if (_zone >= 0)
        {
            float distance = _agent.remainingDistance;
            bool arrived = Vector3.Distance(transform.position, _zoneGoal) <= _agent.stoppingDistance + 0.45f;
            if (arrived)
            {
                _zoneVisited[_zone] = Time.time;
                Debug.Log($"FOUNDATION_ZONE visited={zones[_zone].name} at={transform.position:F2} role={(MarketPatrol ? "market" : "hunter")}");
            }
            else
            {
                bool moved = MovementWorldFoundation.CoreFun && (transform.position - _zoneCheckpoint).sqrMagnitude > 0.55f * 0.55f;
                if (distance + 0.45f < _zoneDistance || moved)
                {
                    _zoneProgressAt = Time.time;
                    _zoneDistance = distance;
                    _zoneCheckpoint = transform.position;
                }
                float stalled = Time.time - _zoneProgressAt;
                bool obstructed = Time.time - _worldBlockAt < 0.22f && stalled > 0.65f;
                if (_agent.hasPath && _agent.pathStatus == NavMeshPathStatus.PathComplete &&
                    stalled < 2.1f && !obstructed && (!MovementWorldFoundation.CoreFun || Time.time < _zoneDeadline)) return;
                _zoneBlockedUntil[_zone] = Time.time + 9f;
                WorldReroutes++;
                Debug.Log($"FOUNDATION_ZONE reroute={zones[_zone].name} path={_agent.pathStatus} at={transform.position:F2} stalled={stalled:F2}");
            }
            _zone = -1;
        }

        int selected = -1;
        float best = float.NegativeInfinity;
        for (int i = 0; i < zones.Length; i++)
        {
            if (Time.time < _zoneBlockedUntil[i] || !TryCorePath(zones[i].position, out var destination)) continue;
            float path = 0;
            Vector3 previous = transform.position;
            foreach (Vector3 corner in _observedPath.corners)
            {
                path += Vector3.Distance(previous, corner);
                previous = corner;
            }
            if (path < 3f) continue;
            float score = Mathf.Min(150f, Time.time - _zoneVisited[i]) - path * 0.18f;
            if (PursuitNeighborhood.Current != null)
            {
                // Arrival history drives exploration. Early dispatch covers the public crossings.
                if (CoreRound.Current.HuntProgress < .33f && _zoneVisited[i] < 0 && i % 3 == 0) score += 12;
            }
            else if (CompleteGameMode.Active) score += PatrolPriority(zones[i].name);
            if (score <= best) continue;
            selected = i;
            best = score;
        }
        if (selected < 0 || !TryCorePath(zones[selected].position, out _zoneGoal))
        {
            if (CompleteGameMode.Active) WalkOffSurveyRoof();
            return;
        }
        _zone = selected;
        _zoneDistance = float.PositiveInfinity;
        _zoneCheckpoint = transform.position;
        _zoneDeadline = Time.time + CurrentDepthPathLength() / _agent.speed + 7f;
        _zoneProgressAt = Time.time;
        _agent.ResetPath();
        _agent.SetPath(_observedPath);
        Debug.Log($"FOUNDATION_ZONE next={zones[_zone].name}");
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private bool _probeNavigationHold;
    internal void HoldWorldNavigationForProbe(bool hold)
    {
        _probeNavigationHold = hold;
        _worldSampled = false;
    }

    internal void StartWorldGrabForProbe(Vector3 direction)
    {
        _worldSampled = false;
        _grabDirection = direction;
        _agent.isStopped = true;
        _agent.ResetPath();
        _lungedSeconds = 0;
        _endedAtEdge = false;
        Enter(PoliceState.Grab, _lungeSeconds);
    }
#endif

    private Vector3? FindWorldSearchZone()
    {
        if (!MovementWorldFoundation.Active || _observedHeading == Vector3.zero) return null;
        Vector3? selected = null;
        float best = float.NegativeInfinity;
        foreach (var zone in PatrolBlocks)
        {
            Vector3 offset = Vector3.ProjectOnPlane(zone.position - _lastSeenPosition, Vector3.up);
            float forward = Vector3.Dot(offset, _observedHeading);
            if (forward < 2f || offset.sqrMagnitude > 25f * 25f ||
                !TryCorePath(zone.position, out var destination)) continue;
            float score = forward - offset.magnitude - Vector3.Distance(destination, transform.position) * 0.25f;
            if (score <= best) continue;
            selected = destination;
            best = score;
        }
        return selected;
    }
}
