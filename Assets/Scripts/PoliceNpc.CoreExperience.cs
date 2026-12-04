using CopsAndRobbers.Phase0;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public partial class PoliceNpc
{
    private const float TrailMemory = 3.5f;
    private const float CoreWindupTrackingFraction = 0.25f;
    private const float InvestigationSeconds = 3.2f;
    private CoreExperienceCourse _coreCourse;
    private bool _situationalPolice;
    private float _flatChaseSpeed;
    private ulong _observedClient = ulong.MaxValue;
    private Vector3 _observedHeading;
    private float _observedSpeed;
    private Vector3? _searchExit;
    private bool _choseSearchExit;
    private Vector3? _heardImpact;
    private float _heardUntil, _nextNoiseAt;

    private bool UsesVerticalInterception => CoreRound.Current?.ParkourDepth.Value == true || NeighborhoodExperience.Current != null;
    internal Vector3 LastObservedPosition => _lastSeenPosition;
    internal Vector3? SearchExit => _searchExit;

    private void ConfigureCoreExperience()
    {
        _coreCourse = CoreExperienceCourse.Current;
        _situationalPolice = _coreCourse != null && _coreCourse.SituationalPolice;
        if (!_situationalPolice) return;
        _chaseSpeed = _coreCourse.PoliceSprint;
        _flatChaseSpeed = _coreCourse.FlatChaseSpeed;
        if (IsServer && _flatChaseSpeed != _chaseSpeed)
            Debug.Log($"CORE_POLICE flat_chase={_flatChaseSpeed:F2} windup_speed_limit={_chaseSpeed:F2}");
        _windupSeconds = NeighborhoodExperience.Current?.Warning ?? 0.30f;
        _agent.acceleration = 92f;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    [System.Serializable]
    internal struct BalanceSettings
    {
        public float flatChase, climb, acceleration, turnRate, sightDistance, sightHalfAngle, hearingDistance;
        public float trailSeconds, searchSpeed, investigateSpeed, investigationSeconds;
        public float warningSeconds, warningTurnFraction, warningSpeedLimit, warningRange, warningClearance, warningTurnRate;
        public float lungeSpeed, lungeSeconds, missRecoverySeconds, grabReach;
    }

    internal BalanceSettings ReadBalanceSettings() => new BalanceSettings
    {
        flatChase = _flatChaseSpeed, climb = _coreCourse.PoliceClimb,
        acceleration = _agent.acceleration, turnRate = _agent.angularSpeed, sightDistance = SightDistance,
        sightHalfAngle = SightHalfAngle, hearingDistance = _coreCourse.HearingDistance,
        trailSeconds = TrailMemory, searchSpeed = SearchSpeed, investigateSpeed = InvestigateSpeed,
        investigationSeconds = InvestigationSeconds, warningSeconds = _windupSeconds,
        warningTurnFraction = CoreWindupTrackingFraction, warningSpeedLimit = _chaseSpeed, warningRange = _windupRange,
        warningClearance = WindupClearance, warningTurnRate = WindupTurnSpeed, lungeSpeed = _lungeSpeed,
        lungeSeconds = _lungeSeconds, missRecoverySeconds = _missRecoverySeconds, grabReach = _grabReach
    };
#endif

    private void ResetCoreExperienceTrail()
    {
        ResetDepthRoute();
        _observedClient = ulong.MaxValue;
        _observedHeading = Vector3.zero;
        _observedSpeed = 0;
        _searchExit = null;
        _choseSearchExit = false;
    }

    private void ObserveHeading(NetworkObject target, Vector3 ground, float lastSeen)
    {
        float sampleTime = Time.time - lastSeen;
        _observedSpeed = 0;
        bool newTarget = _observedClient != target.OwnerClientId;
        if (newTarget && _depthRouteGoal.HasValue) ResetDepthRoute();
        if (newTarget || sampleTime > 0.36f)
            _observedHeading = Vector3.zero;
        else
        {
            Vector3 step = Vector3.ProjectOnPlane(ground - _lastSeenPosition, Vector3.up);
            if (step.sqrMagnitude > 0.05f && step.sqrMagnitude < 36f)
            {
                _observedHeading = step.normalized;
                _observedSpeed = step.magnitude / Mathf.Max(0.016f, sampleTime);
            }
        }
        _observedClient = target.OwnerClientId;
        _choseSearchExit = false;
        _searchExit = null;
        _heardImpact = null;
    }

    private Vector3? FindSearchExit()
    {
        if (_observedHeading == Vector3.zero) return null;
        Vector3? best = null;
        float bestScore = 2f;
        foreach (Transform exit in _coreCourse.SearchExits)
        {
            Vector3 offset = exit.position - _lastSeenPosition;
            Vector3 flat = Vector3.ProjectOnPlane(offset, Vector3.up);
            float forward = Vector3.Dot(flat, _observedHeading);
            if (forward < 2.5f || flat.sqrMagnitude > 19f * 19f || Mathf.Abs(offset.y) > 5f) continue;
            if (!TryCorePath(exit.position, out Vector3 destination)) continue;
            float pathLength = 0;
            Vector3 previous = transform.position;
            foreach (Vector3 corner in _observedPath.corners)
            {
                pathLength += Vector3.Distance(previous, corner);
                previous = corner;
            }
            if (pathLength > 46f) continue;
            float side = (flat - _observedHeading * forward).magnitude;
            float score = forward - 1.15f * side - 0.22f * pathLength - 0.45f * Mathf.Abs(offset.y);
            if (score <= bestScore) continue;
            bestScore = score;
            best = destination;
        }
        return best;
    }

    private bool TryCorePath(Vector3 point, out Vector3 destination)
    {
        destination = point;
        if (!NavMesh.SamplePosition(point, out var sample, 2.2f, PathFilter)
            || !_agent.CalculatePath(sample.position, _observedPath)
            || _observedPath.status != NavMeshPathStatus.PathComplete) return false;
        destination = sample.position;
        return true;
    }

    private void FollowVisibleTarget()
    {
        if (UsesVerticalInterception && FollowDepthWhileVisible()) return;
        Vector3 goal = _lastSeenPosition;
        if (_situationalPolice && _observedSpeed > 5f &&
            NavMesh.SamplePosition(goal + _observedHeading * Mathf.Min(4.2f, _observedSpeed * 0.19f), out var lead, 0.85f, PathFilter) &&
            !_agent.Raycast(lead.position, out _))
            goal = lead.position;
        FollowObservation(goal);
    }

    private void SearchCoreTrail()
    {
        if (UsesVerticalInterception && FollowDepthWhileHidden()) return;
        if (!_choseSearchExit)
        {
            _searchExit = FindSearchExit() ?? FindWorldSearchZone();
            _choseSearchExit = true;
            _routedObservation = null;
            if (_searchExit is { } exit)
                Debug.Log($"CORE_POLICE cutoff observed={_lastSeenPosition:F2} heading={_observedHeading:F2} exit={exit:F2}");
        }
        if (MovementWorldFoundation.Active && Time.time - _worldBlockAt < 0.25f)
            _searchExit = FindWorldSearchZone() ?? _searchExit;
        Enter(_searchExit.HasValue ? PoliceState.CutOff : PoliceState.Search);
        FollowObservation(_searchExit ?? _lastSeenPosition);
    }

    internal void HearImpact(Vector3 point)
    {
        if (!_situationalPolice || !IsServer || !_agent.isOnNavMesh || CoreRound.Current?.IsHuntOpen != true
            || Time.time < _nextNoiseAt || IsPursuing) return;
        Vector3 ear = transform.position + Vector3.up * 3.7f;
        Vector3 sound = point + Vector3.up * 0.25f;
        float radius = _coreCourse.HearingDistance;
        if ((sound - ear).sqrMagnitude > radius * radius) return;
        if (Physics.Linecast(ear, sound, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            radius *= 0.72f;
        if ((sound - ear).sqrMagnitude > radius * radius || !TryCorePath(point, out var destination)) return;
        _heardImpact = destination;
        _heardUntil = Time.time + InvestigationSeconds;
        _nextNoiseAt = Time.time + 2.5f;
    }

    private bool InvestigateImpact()
    {
        if (!_heardImpact.HasValue) return false;
        if (Time.time >= _heardUntil)
        {
            _heardImpact = null;
            _routedObservation = null;
            return false;
        }
        TargetClientId.Value = ulong.MaxValue;
        ResetCoreExperienceTrail();
        if (State.Value != PoliceState.Investigate)
            Debug.Log($"CORE_POLICE investigate impact={_heardImpact.Value:F2}");
        Enter(PoliceState.Investigate);
        FollowObservation(_heardImpact.Value);
        return true;
    }
}
