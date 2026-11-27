using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public enum PoliceState { Patrol, Chase }

public class PoliceNpc : NetworkBehaviour
{
    public NetworkVariable<PoliceState> State = new NetworkVariable<PoliceState>();
    public NetworkVariable<ulong> TargetClientId = new NetworkVariable<ulong>(ulong.MaxValue);
    private NavMeshAgent _agent;
    private Renderer _visual;
    private Vector3[] _route;
    private int _routeIndex;
    private float _nextThink;
    private float _lastSeen;
    private Vector3 _lastSeenPosition;

    public void SetRoute(Vector3[] route) => _route = route;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _visual = GetComponentInChildren<Renderer>();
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
        _visual.material.color = current == PoliceState.Chase ? new Color(1, 0.22f, 0.12f) : new Color(0.1f, 0.4f, 1);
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
        if (!IsServer || !_agent.isOnNavMesh || Time.time < _nextThink) return;
        _nextThink = Time.time + 0.1f;
        NetworkObject target = null;
        if (TargetClientId.Value != ulong.MaxValue && NetworkManager.ConnectedClients.TryGetValue(TargetClientId.Value, out var known))
            target = known.PlayerObject;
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
                Vector3 contactPoint = transform.position + Vector3.up * 3;
                var controller = target.GetComponent<CharacterController>();
                Vector3 centre = target.transform.TransformPoint(controller.center);
                float radius = controller.radius * Mathf.Max(Mathf.Abs(target.transform.lossyScale.x), Mathf.Abs(target.transform.lossyScale.z));
                float halfSegment = Mathf.Max(0, controller.height * Mathf.Abs(target.transform.lossyScale.y) * 0.5f - radius);
                Vector3 capsuleAxis = new Vector3(centre.x, Mathf.Clamp(contactPoint.y, centre.y - halfSegment, centre.y + halfSegment), centre.z);
                float contactDistance = Vector3.Distance(contactPoint, capsuleAxis);
                if (contactDistance <= radius + _agent.radius &&
                    target.GetComponent<PlayerCaptureState>().TryCapture())
                {
                    Debug.Log($"CHASE_CONTACT police={transform.position:F2} player={target.transform.position:F2} distance={contactDistance:F2} limit={radius + _agent.radius:F2}");
                    TargetClientId.Value = ulong.MaxValue;
                    State.Value = PoliceState.Patrol;
                    return;
                }
            }
            if (Time.time - _lastSeen < 3)
            {
                State.Value = PoliceState.Chase;
                _agent.speed = 12;
                if (NavMesh.SamplePosition(_lastSeenPosition, out var goal, 8, NavMesh.AllAreas)) _agent.SetDestination(goal.position);
                return;
            }
            TargetClientId.Value = ulong.MaxValue;
        }
        State.Value = PoliceState.Patrol;
        _agent.speed = 5;
        if (_route == null || _route.Length == 0) return;
        if (!_agent.pathPending && _agent.remainingDistance < 1) _routeIndex = (_routeIndex + 1) % _route.Length;
        _agent.SetDestination(_route[_routeIndex]);
    }
}
