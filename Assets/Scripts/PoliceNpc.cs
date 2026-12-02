using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;
using CopsAndRobbers.Phase0;

public enum PoliceState { Patrol, Chase, Windup, Grab, Miss, Caught, Waiting, Found, Search, Released }

public class PoliceNpc : NetworkBehaviour
{
    private const float WindupClearance = 3.6f;
    private const float LungeStartup = 0.06f;
    private const float UphillPursuitSpeed = 12f;

    [SerializeField, Min(0.1f)] private float _chaseSpeed = 22.5f;

    [Header("Grab tuning")]
    [SerializeField, Min(0.1f)] private float _windupRange = 4.8f;
    [SerializeField, Min(0.05f)] private float _windupSeconds = 0.4f;
    [SerializeField, Min(0.1f)] private float _lungeSpeed = 31f;
    [SerializeField, Min(0.05f)] private float _lungeSeconds = 0.28f;
    [SerializeField, Min(0.1f)] private float _missRecoverySeconds = 1.05f;
    [SerializeField, Min(0.1f)] private float _grabReach = 1.35f;

    public NetworkVariable<PoliceState> State = new NetworkVariable<PoliceState>();
    public NetworkVariable<ulong> TargetClientId = new NetworkVariable<ulong>(ulong.MaxValue);
    public NetworkVariable<double> StateStart = new NetworkVariable<double>();
    public NetworkVariable<double> StateEnd = new NetworkVariable<double>();
    public bool IsPursuing => State.Value is PoliceState.Found or PoliceState.Chase or PoliceState.Windup or PoliceState.Grab or PoliceState.Miss or PoliceState.Caught;

    private NavMeshAgent _agent;
    private Renderer _accent;
    private Vector3[] _route;
    private int _routeIndex;
    private float _nextThink;
    private float _lastSeen;
    private Vector3 _lastSeenPosition;
    private Vector3 _grabDirection;
    private float _lungedSeconds;
    private bool _endedAtEdge;
    private bool _legacyChase;
    private NavMeshPath _observedPath;
    private Vector3? _routedObservation;
    private double _ignoreTargetsUntil;
    private Vector3 _postPosition;
    private Quaternion _postRotation;
    private Transform _body;
    private GameObject _tell;
    private MaterialPropertyBlock _tint;

    public void SetRoute(Vector3[] route) => _route = route;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _observedPath = new NavMeshPath();
        _postPosition = transform.position;
        _postRotation = transform.rotation;
        _body = transform.Find("Police body");
        _accent = _body.GetComponentInChildren<ChaseCharacterView>().Accent;
        _tell = transform.Find("Grab direction")?.gameObject;
        _tint = new MaterialPropertyBlock();
    }

    public override void OnNetworkSpawn()
    {
        _agent.enabled = IsServer;
        _legacyChase = ChaseArena.LegacyChaseFixture;
        if (!_legacyChase)
        {
            _agent.acceleration = 56;
            _agent.angularSpeed = 540;
        }
        if (IsServer && CoreRound.Current != null) ResetRound();
        State.OnValueChanged += ShowState;
        ShowState(State.Value, State.Value);
    }

    public override void OnNetworkDespawn() => State.OnValueChanged -= ShowState;

    public void ResetRound()
    {
        if (!IsServer || !_agent.isOnNavMesh) return;
        _agent.ResetPath();
        _agent.Warp(_postPosition);
        GetComponent<NetworkTransform>().Teleport(_postPosition, _postRotation, transform.localScale);
        _agent.isStopped = true;
        _routeIndex = 0;
        _nextThink = _lastSeen = _lungedSeconds = 0;
        _ignoreTargetsUntil = 0;
        _routedObservation = null;
        _endedAtEdge = false;
        TargetClientId.Value = ulong.MaxValue;
        Enter(PoliceState.Waiting);
    }

    private void ShowState(PoliceState previous, PoliceState current)
    {
        Color color = current switch
        {
            PoliceState.Patrol => new Color(0.16f, 0.46f, 0.92f),
            PoliceState.Windup => new Color(1f, 0.75f, 0.19f),
            PoliceState.Miss => new Color(0.64f, 0.42f, 0.86f),
            PoliceState.Search => new Color(0.96f, 0.53f, 0.16f),
            PoliceState.Released => new Color(0.26f, 0.75f, 0.52f),
            _ => new Color(1f, 0.29f, 0.2f)
        };
        _tint.SetColor("_BaseColor", color);
        _tint.SetColor("_Color", color);
        _accent.SetPropertyBlock(_tint);
        if (_tell != null) _tell.SetActive(current == PoliceState.Windup);
        _body.gameObject.SetActive(current != PoliceState.Waiting);
    }

    private bool CanSee(NetworkObject player, bool checkCone)
    {
        Vector3 eye = transform.position + Vector3.up * 4.8f;
        Vector3 target = player.transform.Find("CameraPoint").position;
        Vector3 delta = target - eye;
        if (delta.sqrMagnitude > 26 * 26) return false;
        if (checkCone && Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(delta, Vector3.up)) > 65) return false;
        if (!Physics.Raycast(eye, delta.normalized, out var hit, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
        return hit.collider.transform.IsChildOf(player.transform);
    }

    private void Update()
    {
        if (!IsSpawned) return;
        AnimateGrab();
        if (!IsServer || !_agent.isOnNavMesh) return;
        var round = CoreRound.Current;
        if (round != null)
        {
            if (!round.IsHuntOpen)
            {
                if (State.Value != PoliceState.Waiting) ResetRound();
                return;
            }
            if (State.Value == PoliceState.Waiting)
            {
                _agent.isStopped = false;
                Enter(PoliceState.Patrol);
            }
            if (State.Value == PoliceState.Found && NetworkManager.ServerTime.Time < StateEnd.Value) return;
            if (State.Value == PoliceState.Released && NetworkManager.ServerTime.Time < StateEnd.Value) return;
        }
        if (State.Value is PoliceState.Windup or PoliceState.Grab or PoliceState.Miss or PoliceState.Caught)
        {
            UpdateGrab();
            return;
        }
        if (Time.time < _nextThink) return;
        _nextThink = Time.time + 0.1f;
        var target = CurrentTarget();
        if (target == null || !target.GetComponent<PlayerCaptureState>().CanBeCaught)
        {
            TargetClientId.Value = ulong.MaxValue;
            target = null;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (NetworkManager.ServerTime.Time < _ignoreTargetsUntil) break;
                var candidate = client.PlayerObject;
                if (candidate != null && candidate.GetComponent<PlayerCaptureState>().CanBeCaught && CanSee(candidate, true))
                {
                    target = candidate;
                    TargetClientId.Value = candidate.OwnerClientId;
                    _lastSeen = Time.time;
                    Observe(candidate);
                    if (round != null)
                    {
                        Enter(PoliceState.Found, 0.18f);
                        FollowObservation();
                        return;
                    }
                    break;
                }
            }
        }
        if (target != null)
        {
            bool visible = CanSee(target, false);
            if (visible)
            {
                Observe(target);
                Vector3 approach = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up);
                if (!_agent.isStopped && approach.sqrMagnitude <= _windupRange * _windupRange && Mathf.Abs(target.transform.position.y - transform.position.y - 3) < 3.5f)
                {
                    _grabDirection = approach.sqrMagnitude > 0.01f ? approach.normalized : transform.forward;
                    _agent.isStopped = true;
                    _agent.ResetPath();
                    transform.forward = _grabDirection;
                    Enter(PoliceState.Windup, _windupSeconds);
                    return;
                }
            }
            if (Time.time - _lastSeen < 3)
            {
                Enter(round != null && !visible ? PoliceState.Search : PoliceState.Chase);
                FollowObservation();
                return;
            }
            if (round != null)
            {
                ReleaseSearch();
                return;
            }
            TargetClientId.Value = ulong.MaxValue;
        }
        Enter(PoliceState.Patrol);
        _routedObservation = null;
        _agent.speed = 5;
        if (_route == null || _route.Length == 0) return;
        if (_legacyChase)
        {
            if (!_agent.pathPending && _agent.remainingDistance < 1) _routeIndex = (_routeIndex + 1) % _route.Length;
            _agent.SetDestination(_route[_routeIndex]);
            return;
        }
        if (_agent.pathPending) return;
        Vector3 next = _route[_routeIndex];
        bool assigned = (_agent.destination - next).sqrMagnitude < 0.7f;
        if (assigned && _agent.remainingDistance > _agent.stoppingDistance + 0.25f && _agent.hasPath) return;
        if (assigned || (transform.position - next).sqrMagnitude < 0.7f)
            _routeIndex = (_routeIndex + 1) % _route.Length;
        _agent.SetDestination(_route[_routeIndex]);
    }

    private void Observe(NetworkObject target)
    {
        _lastSeen = Time.time;
        if (_legacyChase)
        {
            _lastSeenPosition = target.transform.position;
            return;
        }
        var controller = target.GetComponent<CharacterController>();
        Vector3 feet = target.transform.TransformPoint(controller.center)
            - Vector3.up * (controller.height * Mathf.Abs(target.transform.lossyScale.y) * 0.5f);
        // Sample the observed walking surface, not the position of the much taller player pivot.
        _lastSeenPosition = Physics.Raycast(feet + Vector3.up * 0.35f, Vector3.down, out var ground, 2.5f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? ground.point : feet;
    }

    private void FollowObservation()
    {
        bool uphill = !_legacyChase && Physics.Raycast(transform.position + Vector3.up * 0.6f, Vector3.down,
            out var surface, 1.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && surface.normal.y < 0.96f;
        _agent.speed = uphill ? UphillPursuitSpeed : _chaseSpeed;
        if (_legacyChase)
        {
            if (NavMesh.SamplePosition(_lastSeenPosition, out var legacyGoal, 8, _agent.areaMask)) _agent.SetDestination(legacyGoal.position);
            return;
        }
        if (_routedObservation is { } routed && (_lastSeenPosition - routed).sqrMagnitude < 0.35f && _agent.hasPath) return;
        _routedObservation = _lastSeenPosition;
        if (NavMesh.SamplePosition(_lastSeenPosition, out var goal, 2.4f, _agent.areaMask)
            && _agent.CalculatePath(goal.position, _observedPath))
        {
            // A partial path ends at a reachable edge. Never steer toward the unobserved player.
            if (_observedPath.status != NavMeshPathStatus.PathInvalid && _observedPath.corners.Length > 1)
            {
                _agent.SetPath(_observedPath);
                return;
            }
        }
        if (NavMesh.SamplePosition(new Vector3(_lastSeenPosition.x, transform.position.y, _lastSeenPosition.z),
            out goal, 4f, _agent.areaMask))
            _agent.SetDestination(goal.position);
    }

    private void ReleaseSearch()
    {
        _routedObservation = null;
        TargetClientId.Value = ulong.MaxValue;
        Enter(PoliceState.Released, 0.35f);
        _agent.speed = 5;
        if (_route == null || _route.Length == 0) return;
        if (ChaseArena.Instance.NearJail(transform.position))
        {
            _ignoreTargetsUntil = NetworkManager.ServerTime.Time + 2;
            _routeIndex = 0;
        }
        _agent.SetDestination(_route[_routeIndex]);
    }

    private NetworkObject CurrentTarget()
    {
        return NetworkManager.ConnectedClients.TryGetValue(TargetClientId.Value, out var client) ? client.PlayerObject : null;
    }

    private void Enter(PoliceState state, float duration = 0)
    {
        if (State.Value == state) return;
        double now = NetworkManager.ServerTime.Time;
        StateStart.Value = now;
        StateEnd.Value = now + duration;
        Debug.Log($"CHASE_STATE {State.Value}->{state} target={TargetClientId.Value}");
        State.Value = state;
    }

    private void UpdateGrab()
    {
        double now = NetworkManager.ServerTime.Time;
        if (State.Value == PoliceState.Windup)
        {
            if (now < StateEnd.Value)
            {
                var target = CurrentTarget();
                if (target == null) return;
                // Keep the announced heading and leave room in front of a stationary player.
                Vector3 observed = _legacyChase || CanSee(target, false) ? target.transform.position : _lastSeenPosition;
                float separation = Vector3.Dot(observed - transform.position, _grabDirection);
                float advance = Mathf.Clamp(separation - WindupClearance, 0, _chaseSpeed * Time.deltaTime);
                ClipGrabTravel(ref advance);
                _agent.Move(_grabDirection * advance);
            }
            else
            {
                _lungedSeconds = 0;
                _endedAtEdge = false;
                Enter(PoliceState.Grab, _lungeSeconds);
            }
            return;
        }
        if (State.Value == PoliceState.Grab)
        {
            float elapsed = (float)(now - StateStart.Value);
            float frameStart = _lungedSeconds;
            _lungedSeconds = Mathf.Clamp(elapsed, frameStart, _lungeSeconds);
            float travel = (_lungedSeconds - frameStart) * _lungeSpeed;
            if (_endedAtEdge) travel = 0;
            _endedAtEdge |= ClipGrabTravel(ref travel);

            var target = CurrentTarget();
            float activeFrom = Mathf.Max(0, LungeStartup - frameStart) * _lungeSpeed;
            // A low ledge can stop the feet before the hands become active. Test reach at the edge.
            if (!_legacyChase && _endedAtEdge && elapsed >= LungeStartup) activeFrom = travel;
            bool contact = activeFrom <= travel && target != null && InGrabReach(target, activeFrom, travel);
            _agent.Move(_grabDirection * travel);
            if (contact && target.GetComponent<PlayerCaptureState>().TryCapture())
            {
                Enter(PoliceState.Caught, 0.35f);
                return;
            }
            if (now >= StateEnd.Value || (_endedAtEdge && (_legacyChase || elapsed >= LungeStartup)))
                Enter(PoliceState.Miss, _missRecoverySeconds);
            return;
        }
        if (now < StateEnd.Value) return;
        _agent.isStopped = false;
        if (State.Value == PoliceState.Caught)
        {
            TargetClientId.Value = ulong.MaxValue;
            if (CoreRound.Current != null) ReleaseSearch();
            else Enter(PoliceState.Patrol);
        }
        else
        {
            Enter(PoliceState.Chase);
        }
    }

    private bool ClipGrabTravel(ref float travel)
    {
        if (travel <= 0 || !_agent.Raycast(transform.position + _grabDirection * travel, out var edge)) return false;
        travel = Mathf.Clamp(Vector3.Dot(edge.position - transform.position, _grabDirection) - 0.05f, 0, travel);
        return true;
    }

    private bool InGrabReach(NetworkObject target, float activeFrom, float travel)
    {
        var controller = target.GetComponent<CharacterController>();
        Vector3 centre = target.transform.TransformPoint(controller.center);
        float radius = controller.radius * Mathf.Max(Mathf.Abs(target.transform.lossyScale.x), Mathf.Abs(target.transform.lossyScale.z));
        float halfSegment = Mathf.Max(0, controller.height * Mathf.Abs(target.transform.lossyScale.y) * 0.5f - radius);
        Vector3 flat = Vector3.ProjectOnPlane(centre - transform.position, Vector3.up);
        float ahead = Vector3.Dot(flat, _grabDirection);
        float verticalReach = halfSegment + radius * (_legacyChase ? 0.75f : 1.12f);
        if (ahead < activeFrom || Mathf.Abs(centre.y - transform.position.y - 3) > verticalReach) return false;
        Vector3 sideways = flat - _grabDirection * ahead;
        if (sideways.sqrMagnitude > (radius + 0.2f) * (radius + 0.2f)) return false;
        // Sweep the narrow hand reach along the walkable part of this frame's lunge.
        float handTravel = Mathf.Clamp(ahead - 0.9f, activeFrom, travel);
        float forwardGap = ahead - handTravel - 0.9f;
        float reach = radius + _grabReach;
        return forwardGap * forwardGap + sideways.sqrMagnitude <= reach * reach && CanSee(target, false);
    }

    private void AnimateGrab()
    {
        float phase = Mathf.Clamp01((float)((NetworkManager.ServerTime.Time - StateStart.Value) /
            System.Math.Max(0.01, StateEnd.Value - StateStart.Value)));
        float lean = State.Value switch
        {
            PoliceState.Windup => Mathf.Lerp(0, -23, phase),
            PoliceState.Grab => 50,
            PoliceState.Miss => 72 * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.26f, 1, phase)),
            PoliceState.Caught => 20 * (1 - phase),
            _ => 0
        };
        _body.localRotation = Quaternion.Euler(lean, 0, State.Value == PoliceState.Miss ? -lean * 0.5f : 0);
        _body.localPosition = new Vector3(0, 2.9f - Mathf.Max(0, lean) * 0.025f, Mathf.Max(0, lean) * 0.018f);
    }
}
