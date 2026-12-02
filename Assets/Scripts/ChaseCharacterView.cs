using Unity.Netcode;
using UnityEngine;

// Both peers dress the existing replicated motion locally.
public sealed class ChaseCharacterView : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private Renderer _accent;
    [SerializeField] private Transform _leftArm, _leftElbow, _leftHand;
    [SerializeField] private Transform _rightArm, _rightElbow, _rightHand;
    private static readonly int Speed = Animator.StringToHash("Speed");
    private Transform _actor;
    private PoliceNpc _police;
    private Vector3 _lastPosition;

    public Renderer Accent => _accent;

    private void Awake()
    {
        _actor = GetComponentInParent<NetworkObject>().transform;
        _police = _actor.GetComponent<PoliceNpc>();
        _lastPosition = _actor.position;
        if (!CopsAndRobbers.Phase0.ChaseArena.LegacyChaseFixture)
            transform.localScale = Vector3.Scale(transform.localScale,
                _police != null ? new Vector3(1.07f, 1, 1.05f) : new Vector3(0.96f, 1, 0.98f));
    }

    private void Update()
    {
        Vector3 delta = _actor.position - _lastPosition;
        _lastPosition = _actor.position;
        delta.y = 0;
        float speed = delta.sqrMagnitude > 9 && !CopsAndRobbers.Phase0.ChaseArena.LegacyChaseFixture
            ? 0 : delta.magnitude / Mathf.Max(Time.deltaTime, 0.001f);
        _animator.SetFloat(Speed, Mathf.Min(speed, 20), 0.12f, Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (_police == null || !_police.IsSpawned) return;
        var state = _police.State.Value;
        if (state != PoliceState.Windup && state != PoliceState.Grab && state != PoliceState.Miss && state != PoliceState.Caught) return;
        float phase = Mathf.InverseLerp(0, (float)(_police.StateEnd.Value - _police.StateStart.Value),
            (float)(_police.NetworkManager.ServerTime.Time - _police.StateStart.Value));
        float reach = state switch
        {
            PoliceState.Windup => 0.45f * phase,
            PoliceState.Miss => 1 - phase,
            PoliceState.Caught => 1 - phase,
            _ => 1
        };
        Vector3 forward = _actor.forward;
        Vector3 spread = _actor.right * (state == PoliceState.Windup ? 0.8f : 0.18f);
        PoseArm(_leftArm, _leftElbow, _leftHand, forward - spread, reach);
        PoseArm(_rightArm, _rightElbow, _rightHand, forward + spread, reach);
    }

    private static void PoseArm(Transform arm, Transform elbow, Transform hand, Vector3 direction, float reach)
    {
        arm.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(elbow.position - arm.position, direction), reach) * arm.rotation;
        elbow.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(hand.position - elbow.position, direction), reach) * elbow.rotation;
    }
}
