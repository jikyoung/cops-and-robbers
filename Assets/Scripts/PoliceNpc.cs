using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;
using CopsAndRobbers.Phase0;

public enum PoliceState { Patrol, Chase, Windup, Grab, Miss, Caught, Waiting, Found, Search, Released, Investigate, CutOff, Suspect }

public partial class PoliceNpc : NetworkBehaviour
{
    private const float WindupClearance = 3.6f;
    private const float LungeStartup = 0.06f;
    private const float WindupTrackingFraction = 0.72f;
    private const float WindupTurnSpeed = 540f;
    private const float GrabHeight = 3f;
    private const float UphillPursuitSpeed = 12f;
    private const float SightDistance = 26f;
    private const float SightHalfAngle = 65f;
    private const float SearchSpeed = 19f;
    private const float InvestigateSpeed = 14f;

    [SerializeField, Min(0.1f)] private float _chaseSpeed = 22.5f;

    [Header("Grab tuning")]
    [SerializeField, Min(0.1f)] private float _windupRange = 4.8f;
    [SerializeField, Min(0.05f)] private float _windupSeconds = 0.22f;
    [SerializeField, Min(0.1f)] private float _lungeSpeed = 39f;
    [SerializeField, Min(0.05f)] private float _lungeSeconds = 0.22f;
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
    private ulong _suspectClient = ulong.MaxValue;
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
        _normalStoppingDistance = _agent.stoppingDistance;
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
        if (MovementWorldFoundation.Active) _agent.agentTypeID = MovementWorldFoundation.OfficerAgentType;
        _agent.enabled = IsServer;
        _legacyChase = ChaseArena.LegacyChaseFixture;
        if (_legacyChase)
        {
            // The legacy probe replays the old prototype's timings.
            _windupSeconds = 0.4f;
            _lungeSpeed = 31f;
            _lungeSeconds = 0.28f;
        }
        else
        {
            _agent.acceleration = 56;
            _agent.angularSpeed = 540;
        }
        ConfigureCoreExperience();
        if (IsServer && CoreRound.Current != null) ResetRound();
        State.OnValueChanged += ShowState;
        ShowState(State.Value, State.Value);
    }

    public override void OnNetworkDespawn() => State.OnValueChanged -= ShowState;

    public void ResetRound()
    {
        if (!IsServer || !_agent.isOnNavMesh) return;
        _agent.ResetPath();
        if (_traversing) FinishTraversal();
        TraversalPose.Value = PlaygroundAirPose.Grounded;
        _agent.Warp(_postPosition);
        GetComponent<NetworkTransform>().Teleport(_postPosition, _postRotation, transform.localScale);
        _agent.isStopped = true;
        _routeIndex = 0;
        _nextThink = _lastSeen = _lungedSeconds = 0;
        _ignoreTargetsUntil = 0;
        _suspectClient = _ledgeRunner = ulong.MaxValue;
        _hasUpperSighting = _hasDropExit = false;
        _routedObservation = null;
        _endedAtEdge = false;
        ResetCoreExperienceTrail();
        ResetWorldFoundation();
        ResetMissionPatrol();
        _heardImpact = null;
        _nextNoiseAt = 0;
        TargetClientId.Value = ulong.MaxValue;
        Enter(PoliceState.Waiting);
    }

    private void ShowState(PoliceState previous, PoliceState current)
    {
        Color color = current switch
        {
            PoliceState.Patrol => new Color(0.16f, 0.46f, 0.92f),
            PoliceState.Suspect => new Color(1f, 0.86f, 0.33f),
            PoliceState.Windup => new Color(1f, 0.62f, 0.13f),
            PoliceState.Miss => new Color(0.64f, 0.42f, 0.86f),
            PoliceState.Search or PoliceState.CutOff => new Color(0.96f, 0.53f, 0.16f),
            PoliceState.Investigate => new Color(0.88f, 0.66f, 0.23f),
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
        Vector3 target = !_situationalPolice && CoreRound.Current?.ExperienceMovement.Value == true
            ? player.GetComponent<PlayerMovement>().StandingEye : player.transform.Find("CameraPoint").position;
        Vector3 delta = target - eye;
        float sight = SoloTuning.Apply(FeelSetting.Sight, SightDistance);
        if (delta.sqrMagnitude > sight * sight) return false;
        Vector3 gaze = MovementWorldFoundation.CoreFun ? Quaternion.AngleAxis(ScanYaw, Vector3.up) * transform.forward : transform.forward;
        if (checkCone && Vector3.Angle(gaze, Vector3.ProjectOnPlane(delta, Vector3.up)) > SightHalfAngle) return false;
        if (!Physics.Raycast(eye, delta.normalized, out var hit, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
        return hit.collider.transform.IsChildOf(player.transform);
    }

    private void Update()
    {
        if (!IsSpawned || CoreRound.Current?.SoloPaused == true) return;
        AnimateGrab();
        if (!IsServer || !_agent.isOnNavMesh) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (_probeNavigationHold) return;
#endif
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
            if (State.Value == PoliceState.Found && PoliceNow < StateEnd.Value) return;
            if (State.Value == PoliceState.Released && PoliceNow < StateEnd.Value) return;
        }
        if (MovementWorldFoundation.CoreFun && (_traversing || State.Value == PoliceState.Miss) && Time.time >= _nextThink)
        {
            _nextThink = Time.time + 0.10f;
            var witnessed = CurrentTarget();
            if (witnessed != null && CanSee(witnessed, false)) Observe(witnessed);
        }
        if (_traversing)
        {
            AdvanceTraversal();
            return;
        }
        if (TraversalPose.Value == PlaygroundAirPose.Land && Time.time >= _landingPoseUntil)
            TraversalPose.Value = PlaygroundAirPose.Grounded;
        if (State.Value is PoliceState.Windup or PoliceState.Grab or PoliceState.Miss or PoliceState.Caught)
        {
            UpdateGrab();
            return;
        }
        if (Time.time < _nextThink) return;
        _nextThink = Time.time + 0.1f;
        if (MovementWorldFoundation.CoreFun) _agent.stoppingDistance = _normalStoppingDistance;
        var target = CurrentTarget();
        if (target == null || !target.GetComponent<PlayerCaptureState>().CanBeCaught)
        {
            TargetClientId.Value = ulong.MaxValue;
            target = null;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (PoliceNow < _ignoreTargetsUntil) break;
                var candidate = client.PlayerObject;
                if (candidate != null && candidate.GetComponent<PlayerCaptureState>().CanBeCaught && CanSee(candidate, true))
                {
                    if (NeighborhoodExperience.Current != null && !ConfirmNeighborhoodSighting(candidate)) return;
                    target = candidate;
                    TargetClientId.Value = candidate.OwnerClientId;
                    Observe(candidate);
                    if (round != null)
                    {
                        Enter(PoliceState.Found, 0.18f);
                        FollowVisibleTarget();
                        return;
                    }
                    break;
                }
            }
        }
        if (target != null)
        {
            bool searching = State.Value is PoliceState.Search or PoliceState.CutOff;
            bool visible = CanSee(target, _situationalPolice && searching);
            if (visible)
            {
                Observe(target);
                Vector3 approach = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up);
                if (!_agent.isStopped && approach.sqrMagnitude <= _windupRange * _windupRange && Mathf.Abs(target.transform.position.y - transform.position.y - 3) < 3.5f)
                {
                    _grabDirection = approach.sqrMagnitude > 0.01f ? approach.normalized : transform.forward;
                    _agent.isStopped = true;
                    _agent.ResetPath();
                    if (!_legacyChase) _agent.velocity = Vector3.zero;
                    transform.forward = _grabDirection;
                    Enter(PoliceState.Windup, _windupSeconds);
                    return;
                }
            }
            if (_situationalPolice && !CompleteGameMode.Active && !visible && InvestigateImpact()) return;
            if (Time.time - _lastSeen < (_situationalPolice ? CoreTrailMemory : 3))
            {
                if (_situationalPolice && !visible) SearchCoreTrail();
                else
                {
                    Enter(round != null && !visible ? PoliceState.Search : PoliceState.Chase);
                    if (visible) FollowVisibleTarget();
                    else FollowObservation(_lastSeenPosition);
                }
                return;
            }
            if (round != null)
            {
                ReleaseSearch();
                return;
            }
            TargetClientId.Value = ulong.MaxValue;
        }
        if (State.Value == PoliceState.Suspect)
        {
            _suspectClient = ulong.MaxValue;
            _agent.isStopped = false;
        }
        if (CompleteGameMode.Active && InvestigateTrophy()) return;
        if (_situationalPolice && InvestigateImpact()) return;
        bool wasPatrolling = State.Value == PoliceState.Patrol;
        Enter(PoliceState.Patrol);
        _routedObservation = null;
        if (MovementWorldFoundation.Active)
        {
            if (!wasPatrolling) _zone = -1;
            PatrolWorldZones();
            return;
        }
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

    private bool ConfirmNeighborhoodSighting(NetworkObject candidate)
    {
        const float clearExposureDistance = 7.2f;
        Vector3 offset = candidate.transform.position - transform.position;
        Vector3 facing = Vector3.ProjectOnPlane(offset, Vector3.up);
        bool immediate = facing.sqrMagnitude <= clearExposureDistance * clearExposureDistance
            && Mathf.Abs(offset.y - 3.4f) < 2.5f;
        if (immediate || _suspectClient == candidate.OwnerClientId && PoliceNow >= StateEnd.Value)
        {
            _suspectClient = ulong.MaxValue;
            _agent.isStopped = false;
            return true;
        }
        if (_suspectClient != candidate.OwnerClientId || State.Value != PoliceState.Suspect)
        {
            _suspectClient = candidate.OwnerClientId;
            _agent.ResetPath();
            _agent.isStopped = true;
            if (State.Value == PoliceState.Suspect) Enter(PoliceState.Patrol);
            float exposure = MovementWorldFoundation.CoreFun
                ? Mathf.Lerp(0.33f, 0.67f, Vector3.Angle(transform.forward, facing) / SightHalfAngle) : 0.40f;
            Enter(PoliceState.Suspect, SoloTuning.Apply(FeelSetting.Exposure, exposure));
        }
        if (facing.sqrMagnitude > 0.1f)
            transform.forward = Vector3.RotateTowards(transform.forward, facing.normalized, Mathf.PI * 0.16f, 0);
        return false;
    }

    private void Observe(NetworkObject target)
    {
        float lastSeen = _lastSeen;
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
        Vector3 observed = Physics.Raycast(feet + Vector3.up * 0.35f, Vector3.down, out var ground, 2.5f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? ground.point : feet;
        if (_situationalPolice)
        {
            if (MovementWorldFoundation.CoreFun) RememberLedge(target.OwnerClientId, feet, lastSeen);
            ObserveHeading(target, observed, lastSeen);
            if (UsesVerticalInterception) ObserveDepthFeet(feet);
        }
        _lastSeenPosition = observed;
    }

    private NavMeshQueryFilter PathFilter => new NavMeshQueryFilter { agentTypeID = _agent.agentTypeID, areaMask = _agent.areaMask };

    private void FollowObservation(Vector3 observation)
    {
        bool uphill = !_legacyChase && Physics.Raycast(transform.position + Vector3.up * 0.6f, Vector3.down,
            out var surface, 1.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && surface.normal.y < 0.96f;
        float flatSpeed = _situationalPolice && State.Value is (PoliceState.Found or PoliceState.Chase)
            ? _flatChaseSpeed : _chaseSpeed;
        _agent.speed = uphill ? (_situationalPolice ? _coreCourse.PoliceClimb : UphillPursuitSpeed) : flatSpeed;
        if (State.Value is PoliceState.Found or PoliceState.Chase)
            _agent.speed = SoloTuning.Apply(FeelSetting.Chase, _agent.speed);
        if (State.Value == PoliceState.Investigate) _agent.speed = Mathf.Min(_agent.speed, InvestigateSpeed);
        else if (State.Value is PoliceState.Search or PoliceState.CutOff && _situationalPolice)
            _agent.speed = Mathf.Min(_agent.speed, SearchSpeed);
        if (_legacyChase)
        {
            if (NavMesh.SamplePosition(observation, out var legacyGoal, 8, _agent.areaMask)) _agent.SetDestination(legacyGoal.position);
            return;
        }
        if (_routedObservation is { } routed && (observation - routed).sqrMagnitude < 0.35f && _agent.hasPath) return;
        _routedObservation = observation;
        if (NavMesh.SamplePosition(observation, out var goal, 2.4f, PathFilter)
            && _agent.CalculatePath(goal.position, _observedPath))
        {
            // A partial path ends at a reachable edge. Never steer toward the unobserved player.
            if (_observedPath.status != NavMeshPathStatus.PathInvalid && _observedPath.corners.Length > 1)
            {
                _agent.SetPath(_observedPath);
                return;
            }
        }
        if (NavMesh.SamplePosition(new Vector3(observation.x, transform.position.y, observation.z),
            out goal, 4f, PathFilter))
            _agent.SetDestination(goal.position);
    }

    private void ReleaseSearch()
    {
        ResetCoreExperienceTrail();
        _routedObservation = null;
        TargetClientId.Value = ulong.MaxValue;
        Enter(PoliceState.Released, 0.35f);
        _agent.speed = 5;
        if (_route == null || _route.Length == 0) return;
        if (ChaseArena.Instance.NearJail(transform.position))
        {
            _ignoreTargetsUntil = PoliceNow + 2;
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
        if (_situationalPolice) _agent.autoBraking = state is not (PoliceState.Found or PoliceState.Chase);
        double now = PoliceNow;
        StateStart.Value = now;
        StateEnd.Value = now + duration;
        Debug.Log($"CHASE_STATE {State.Value}->{state} target={TargetClientId.Value} role={(MarketPatrol ? "market" : "hunter")}");
        if (CompleteGameMode.Active && State.Value == PoliceState.Patrol && state != PoliceState.Patrol)
        {
            _surveyStep = -1;
            _zone = -1;
        }
        State.Value = state;
    }

    private void UpdateGrab()
    {
        double now = PoliceNow;
        if (State.Value == PoliceState.Windup)
        {
            if (now < StateEnd.Value)
            {
                var target = CurrentTarget();
                if (target == null) return;
                bool visible = CanSee(target, false);
                if (_situationalPolice && visible) Observe(target);
                Vector3 observed = _legacyChase || visible ? target.transform.position : _lastSeenPosition;
                // Give the warning time to track, then commit to a direction the player can dodge.
                if (!_legacyChase && visible && now < StateStart.Value + _windupSeconds * (_situationalPolice ? CoreWindupTrackingFraction : WindupTrackingFraction))
                {
                    Vector3 aim = Vector3.ProjectOnPlane(observed - transform.position, Vector3.up);
                    if (aim.sqrMagnitude > 0.04f)
                    {
                        _grabDirection = Vector3.RotateTowards(_grabDirection, aim.normalized,
                            WindupTurnSpeed * Mathf.Deg2Rad * Time.deltaTime, 0);
                        transform.forward = _grabDirection;
                    }
                }
                float separation = Vector3.Dot(observed - transform.position, _grabDirection);
                float advance = Mathf.Clamp(separation - WindupClearance, 0, _chaseSpeed * Time.deltaTime);
                ClipGrabTravel(ref advance);
                if (advance > 0) _agent.Move(_grabDirection * advance);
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
            // In normal play the warning is the startup. Check the entire lunge, including its first step.
            float activeFrom = _legacyChase ? Mathf.Max(0, LungeStartup - frameStart) * _lungeSpeed : 0;
            bool contact = activeFrom <= travel && target != null && InGrabReach(target, activeFrom, travel);
            if (contact && target.GetComponent<PlayerCaptureState>().TryCapture())
            {
                if (_legacyChase) _agent.Move(_grabDirection * travel);
                Enter(PoliceState.Caught, 0.35f);
                return;
            }
            _agent.Move(_grabDirection * travel);
            if (now >= StateEnd.Value || _endedAtEdge)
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
        bool physicalEdge = MovementWorldFoundation.Active && ClipWorldObstacle(transform.position, _grabDirection, ref travel);
        if (travel <= 0 || !_agent.Raycast(transform.position + _grabDirection * travel, out var edge)) return physicalEdge;
        travel = Mathf.Clamp(Vector3.Dot(edge.position - transform.position, _grabDirection) - 0.05f, 0, travel);
        return true;
    }

    private bool InGrabReach(NetworkObject target, float activeFrom, float travel)
    {
        var controller = target.GetComponent<CharacterController>();
        // Keep the same capture envelope while the owner changes locomotion posture.
        var movement = CoreRound.Current?.ExperienceMovement.Value == true ? target.GetComponent<PlayerMovement>() : null;
        Vector3 centre = target.transform.TransformPoint(movement != null ? movement.StandingCentre : controller.center);
        float radius = controller.radius * Mathf.Max(Mathf.Abs(target.transform.lossyScale.x), Mathf.Abs(target.transform.lossyScale.z));
        float height = movement != null ? movement.StandingHeight : controller.height;
        float halfSegment = Mathf.Max(0, height * Mathf.Abs(target.transform.lossyScale.y) * 0.5f - radius);
        Vector3 flat = Vector3.ProjectOnPlane(centre - transform.position, Vector3.up);
        float ahead = Vector3.Dot(flat, _grabDirection);
        float grabY = transform.position.y + GrabHeight;
        float verticalReach = halfSegment + radius * (_legacyChase ? 0.75f : 1.12f);
        if (Mathf.Abs(centre.y - grabY) > verticalReach) return false;
        // An overlapping player is already in contact even if the agent coasted slightly past them.
        float bodyReach = radius + _agent.radius;
        bool bodyContact = !_legacyChase && flat.sqrMagnitude <= bodyReach * bodyReach;
        if (!bodyContact)
        {
            if (ahead < activeFrom) return false;
            Vector3 sideways = flat - _grabDirection * ahead;
            float lateralReach = radius + (_legacyChase ? 0.2f : 0.38f);
            if (sideways.sqrMagnitude > lateralReach * lateralReach) return false;
            // Sweep from the start of the active step to the hands without moving past a NavMesh edge.
            float handStart = _legacyChase ? activeFrom + 0.9f : 0;
            float forwardGap = ahead - Mathf.Clamp(ahead, handStart, travel + 0.9f);
            float reach = radius + _grabReach;
            if (forwardGap * forwardGap + sideways.sqrMagnitude > reach * reach) return false;
        }
        if (!CanSee(target, false)) return false;
        if (_legacyChase) return true;

        // Seeing above cover does not let the hands pass through it.
        Vector3 from = transform.position + Vector3.up * GrabHeight;
        Vector3 to = new Vector3(centre.x, Mathf.Clamp(grabY, centre.y - halfSegment, centre.y + halfSegment), centre.z);
        return !Physics.Linecast(from, to, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            || hit.collider.transform.IsChildOf(target.transform);
    }

    private void AnimateGrab()
    {
        float phase = Mathf.Clamp01((float)((PoliceNow - StateStart.Value) /
            System.Math.Max(0.01, StateEnd.Value - StateStart.Value)));
        float lean = State.Value switch
        {
            PoliceState.Suspect => 8 * Mathf.Sin(phase * Mathf.PI * 0.5f),
            PoliceState.Windup => Mathf.Lerp(0, -23, phase),
            PoliceState.Grab => 50,
            PoliceState.Miss => 72 * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.26f, 1, phase)),
            PoliceState.Caught => 20 * (1 - phase),
            _ => 0
        };
        if (MovementWorldFoundation.CoreFun && TraversalPose.Value != PlaygroundAirPose.Grounded)
            lean += TraversalPose.Value switch { PlaygroundAirPose.Grip => 16f, PlaygroundAirPose.Land => 13f, PlaygroundAirPose.Rise => -9f, _ => 4f };
        _body.localRotation = Quaternion.Euler(lean, 0, State.Value == PoliceState.Miss ? -lean * 0.5f : 0);
        _body.localPosition = new Vector3(0, 2.9f - Mathf.Max(0, lean) * 0.025f, Mathf.Max(0, lean) * 0.018f);
    }
}
