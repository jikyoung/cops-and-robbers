using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public enum PoliceState { Patrol, Chase, Windup, Grab, Miss, Caught }

public class PoliceNpc : NetworkBehaviour
{
    [Header("Grab tuning")]
    [SerializeField, Min(0.1f)] private float _windupRange = 4.8f;
    [SerializeField, Min(0.05f)] private float _windupSeconds = 0.55f;
    [SerializeField, Min(0.1f)] private float _lungeSpeed = 17f;
    [SerializeField, Min(0.05f)] private float _lungeSeconds = 0.28f;
    [SerializeField, Min(0.1f)] private float _missRecoverySeconds = 1.05f;
    [SerializeField, Min(0.1f)] private float _grabReach = 1.35f;

    public NetworkVariable<PoliceState> State = new NetworkVariable<PoliceState>();
    public NetworkVariable<ulong> TargetClientId = new NetworkVariable<ulong>(ulong.MaxValue);
    public NetworkVariable<double> StateStart = new NetworkVariable<double>();
    public NetworkVariable<double> StateEnd = new NetworkVariable<double>();
    public bool IsPursuing => State.Value != PoliceState.Patrol;

    private NavMeshAgent _agent;
    private Renderer[] _visuals;
    private Vector3[] _route;
    private int _routeIndex;
    private float _nextThink;
    private float _lastSeen;
    private Vector3 _lastSeenPosition;
    private Vector3 _grabDirection;
    private Transform _body;
    private Transform _leftHand, _rightHand;
    private GameObject _tell;
    private MaterialPropertyBlock _tint;

    public void SetRoute(Vector3[] route) => _route = route;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _body = transform.Find("Police body");
        _visuals = _body.GetComponentsInChildren<Renderer>();
        _leftHand = _body.Find("Left hand");
        _rightHand = _body.Find("Right hand");
        _tell = transform.Find("Grab direction")?.gameObject;
        _tint = new MaterialPropertyBlock();
    }

    public override void OnNetworkSpawn()
    {
        _agent.enabled = IsServer;
        State.OnValueChanged += ShowState;
        ShowState(State.Value, State.Value);
    }

    public override void OnNetworkDespawn() => State.OnValueChanged -= ShowState;

    private void ShowState(PoliceState previous, PoliceState current)
    {
        Color color = current switch
        {
            PoliceState.Patrol => new Color(0.16f, 0.46f, 0.92f),
            PoliceState.Windup => new Color(1f, 0.75f, 0.19f),
            PoliceState.Miss => new Color(0.64f, 0.42f, 0.86f),
            _ => new Color(1f, 0.29f, 0.2f)
        };
        _tint.SetColor("_BaseColor", color);
        _tint.SetColor("_Color", color);
        foreach (var visual in _visuals) visual.SetPropertyBlock(_tint);
        if (_tell != null) _tell.SetActive(current == PoliceState.Windup);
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
                var candidate = client.PlayerObject;
                if (candidate != null && candidate.GetComponent<PlayerCaptureState>().CanBeCaught && CanSee(candidate, true))
                {
                    target = candidate;
                    TargetClientId.Value = candidate.OwnerClientId;
                    _lastSeen = Time.time;
                    _lastSeenPosition = candidate.transform.position;
                    break;
                }
            }
        }
        if (target != null)
        {
            if (CanSee(target, false))
            {
                _lastSeen = Time.time;
                _lastSeenPosition = target.transform.position;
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
                Enter(PoliceState.Chase);
                _agent.speed = 12;
                if (NavMesh.SamplePosition(_lastSeenPosition, out var goal, 8, NavMesh.AllAreas)) _agent.SetDestination(goal.position);
                return;
            }
            TargetClientId.Value = ulong.MaxValue;
        }
        Enter(PoliceState.Patrol);
        _agent.speed = 5;
        if (_route == null || _route.Length == 0) return;
        if (!_agent.pathPending && _agent.remainingDistance < 1) _routeIndex = (_routeIndex + 1) % _route.Length;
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
            if (now < StateEnd.Value) return;
            Enter(PoliceState.Grab, _lungeSeconds);
        }
        if (State.Value == PoliceState.Grab)
        {
            float timeLeft = (float)(StateEnd.Value - now);
            Vector3 destination = transform.position + _grabDirection * (_lungeSpeed * Mathf.Clamp(timeLeft + Time.deltaTime, 0, Time.deltaTime));
            bool blocked = _agent.Raycast(destination, out _);
            if (!blocked) _agent.Move(destination - transform.position);

            var target = CurrentTarget();
            if (now - StateStart.Value >= 0.06 && target != null && InGrabReach(target) && target.GetComponent<PlayerCaptureState>().TryCapture())
            {
                Enter(PoliceState.Caught, 0.35f);
                return;
            }
            if (timeLeft <= 0 || blocked) Enter(PoliceState.Miss, _missRecoverySeconds);
            return;
        }
        if (now < StateEnd.Value) return;
        _agent.isStopped = false;
        if (State.Value == PoliceState.Caught)
        {
            TargetClientId.Value = ulong.MaxValue;
            Enter(PoliceState.Patrol);
        }
        else
        {
            Enter(PoliceState.Chase);
        }
    }

    private bool InGrabReach(NetworkObject target)
    {
        var controller = target.GetComponent<CharacterController>();
        Vector3 centre = target.transform.TransformPoint(controller.center);
        Vector3 hand = transform.position + _grabDirection * 0.9f + Vector3.up * 3;
        Vector3 delta = centre - hand;
        float radius = controller.radius * Mathf.Max(Mathf.Abs(target.transform.lossyScale.x), Mathf.Abs(target.transform.lossyScale.z));
        float halfSegment = Mathf.Max(0, controller.height * Mathf.Abs(target.transform.lossyScale.y) * 0.5f - radius);
        Vector3 flat = Vector3.ProjectOnPlane(centre - transform.position, Vector3.up);
        if (Vector3.Dot(flat, _grabDirection) < 0 || Mathf.Abs(delta.y) > halfSegment + radius * 0.75f) return false;
        // A narrow reach around the committed hand, not the normal navigation body.
        Vector3 sideways = flat - Vector3.Project(flat, _grabDirection);
        if (sideways.sqrMagnitude > (radius + 0.2f) * (radius + 0.2f)) return false;
        return Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude <= (radius + _grabReach) * (radius + _grabReach)
            && CanSee(target, false);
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
        if (_leftHand == null || _rightHand == null) return;
        float extend = State.Value switch
        {
            PoliceState.Windup => -0.18f * phase,
            PoliceState.Grab => 0.65f,
            PoliceState.Miss => 0.52f * (1 - phase),
            PoliceState.Caught => 0.4f * (1 - phase),
            _ => 0
        };
        _leftHand.localPosition = new Vector3(-0.48f, 0.2f + extend * 0.14f, 0.04f + extend);
        _rightHand.localPosition = new Vector3(0.48f, 0.2f + extend * 0.14f, 0.04f + extend);
    }
}
