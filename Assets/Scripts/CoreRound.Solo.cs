using UnityEngine;
using CopsAndRobbers.Phase0;

public enum SoloOutcome { None, Survived, TrophyReturned, Captured }

public sealed partial class CoreRound
{
    [Header("Solo mission")]
    [SerializeField, Min(0.1f)] private float _trophyHoldSeconds = 2f;
    [SerializeField, Min(0.1f)] private float _trophyRadius = 5f;
    [SerializeField, Min(0.1f)] private float _homeRadius = 6f;
    [SerializeField, Min(0)] private int _survivalScore = 1000;
    [SerializeField, Min(0)] private int _trophyScore = 3000;
    [SerializeField, Min(0)] private int _captureScore = 0;

    // The dedicated solo scene admits one host player. CoreRound owns all mission and score state.
    private bool _solo, _escapedThisFrame;
    private readonly System.Collections.Generic.HashSet<PoliceNpc> _tracking = new();
    public PoliceNpc LeadOfficer => _police;
    internal bool OtherPursuitActive(PoliceNpc officer) => _tracking.Count > (_tracking.Contains(officer) ? 1 : 0);
    public PoliceNpc PatrolOfficer { get; private set; }
    public int NextPoliceCount { get; private set; } = 1;
    public float NextPreparation { get; private set; } = 20;
    public void CyclePoliceCount() { if (IsServer && PursuitNeighborhood.Current != null) NextPoliceCount = 3 - NextPoliceCount; }
    public void CyclePreparation() { if (IsServer && PursuitNeighborhood.Current != null) NextPreparation = NextPreparation == 9 ? 20 : 9; }
    internal void SetPatrolOfficer(PoliceNpc officer)
    {
        if (PatrolOfficer != null)
        {
            PatrolOfficer.State.OnValueChanged -= OnPatrolState;
            _tracking.Remove(PatrolOfficer);
        }
        PatrolOfficer = officer;
        if (officer != null) officer.State.OnValueChanged += OnPatrolState;
    }
    private double _pausedAt, _pausedSeconds, _stealEndsAt;

    public float PreparationSeconds => _preparationSeconds;
    public float HuntSeconds => _huntSeconds;
    public float TrophyHoldSeconds => _trophyHoldSeconds;
    public int SurvivalScore => _survivalScore;
    public int TrophyScore => _trophyScore;
    public int CaptureScore => _captureScore;

    public SoloOutcome Outcome { get; private set; }
    public int FinalScore { get; private set; }
    public float PlayedSeconds { get; private set; }
    public int Escapes { get; private set; }
    public bool RecoveredTrophy { get; private set; }
    public bool HasTrophy => RecoveredTrophy && Status.Value.Phase == RoundPhase.Hunt;
    public bool SoloPaused { get; private set; }
    public double ClockNow => (SoloPaused ? _pausedAt : NetworkManager.ServerTime.Time) - _pausedSeconds;
    public float TrophyHoldProgress => _stealEndsAt <= 0 ? 0 :
        Mathf.Clamp01(1f - (float)(_stealEndsAt - ClockNow) / _trophyHoldSeconds);
    public float HuntProgress => Status.Value.Phase == RoundPhase.Hunt ?
        Mathf.Clamp01(1f - (float)(Status.Value.EndsAt - ClockNow) / _huntSeconds) : 0;

    public void SetSoloPaused(bool paused)
    {
        if (!IsServer || !_solo || paused == SoloPaused ||
            Status.Value.Phase is not (RoundPhase.Preparation or RoundPhase.Hunt)) return;
        if (paused)
        {
            _pausedAt = NetworkManager.ServerTime.Time;
            _stealEndsAt = 0;
        }
        else _pausedSeconds += NetworkManager.ServerTime.Time - _pausedAt;
        SoloPaused = paused;
    }

    public void ReturnSoloToLobby()
    {
        if (!_solo || !IsServer || Status.Value.Phase == RoundPhase.Lobby) return;
        foreach (var player in _roster) player.ResetForRound(participating: false);
        _roster.Clear();
        _detainees.Clear();
        _item.ResetForRound(_arena.RoundItemStart);
        _police.ResetRound();
        if (PatrolOfficer != null) PatrolOfficer.ResetRound();
        ResetSolo();
        SetStatus(RoundPhase.Lobby, 0);
    }

    private void ResetSolo()
    {
        SoloPaused = false;
        _pausedSeconds = _pausedAt = _stealEndsAt = 0;
        _tracking.Clear();
        _escapedThisFrame = RecoveredTrophy = false;
        Outcome = SoloOutcome.None;
        FinalScore = Escapes = 0;
        PlayedSeconds = 0;
    }

    private static bool NearGroundMarker(PlayerCaptureState player, Vector3 ground, float radius)
    {
        Vector3 offset = player.transform.position - ground;
        // The existing standing player origin is 3.4 world units above pavement.
        return offset.y >= -0.5f && offset.y <= 5.2f &&
            offset.x * offset.x + offset.z * offset.z <= radius * radius;
    }

    public bool CanStealTrophy(PlayerCaptureState player) =>
        _solo && IsServer && IsHuntOpen && !RecoveredTrophy && player != null &&
        _roster.Count == 1 && player == _roster[0] && player.CanUseItems &&
        NearGroundMarker(player, CompleteGameMap.TrophyPosition, PursuitNeighborhood.Current != null ? PursuitNeighborhood.Current.TrophyRadius : _trophyRadius);

    internal void SetTrophyRequest(PlayerCaptureState player, bool held)
    {
        if (!IsServer || !_solo || _roster.Count != 1 || _roster[0] != player) return;
        if (!held) _stealEndsAt = 0;
        else if (_stealEndsAt == 0 && CanStealTrophy(player))
            _stealEndsAt = ClockNow + _trophyHoldSeconds;
    }

    private void AdvanceTrophy(double now)
    {
        var player = _roster[0];
        if (!RecoveredTrophy)
        {
            if (_stealEndsAt == 0) return;
            if (!CanStealTrophy(player)) _stealEndsAt = 0;
            else if (now >= _stealEndsAt)
            {
                _stealEndsAt = 0;
                RecoveredTrophy = true;
                var responder = _tracking.Contains(_police) && PatrolOfficer != null && !_tracking.Contains(PatrolOfficer) ? PatrolOfficer : _police;
                responder.HearTrophyAlarm(CompleteGameMap.TrophyPosition);
                Debug.Log($"SOLO_ALARM assigned={(responder == PatrolOfficer ? "market" : "hunter")}");
                Debug.Log("SOLO_TROPHY stolen");
            }
            return;
        }
        if (NearGroundMarker(player, CompleteGameMap.HomePosition, PursuitNeighborhood.Current != null ? PursuitNeighborhood.Current.HomeRadius : _homeRadius))
            Finish(RoundWinner.Thieves, now, trophyReturned: true);
    }

    private void OnSoloPoliceState(PoliceState previous, PoliceState next) => ObservePursuit(_police, next);
    private void OnPatrolState(PoliceState previous, PoliceState next) => ObservePursuit(PatrolOfficer, next);

    private void ObservePursuit(PoliceNpc officer, PoliceState next)
    {
        if (!IsHuntOpen || officer == null) return;
        if (next is PoliceState.Found or PoliceState.Chase)
            _tracking.Add(officer);
        else if (next == PoliceState.Released && _tracking.Remove(officer))
            _escapedThisFrame = true;
    }

    private void FlushSoloEscape()
    {
        if (_escapedThisFrame && _tracking.Count == 0) Escapes++;
        _escapedThisFrame = false;
    }

    private void FinishSolo(RoundWinner winner, bool trophyReturned, double now)
    {
        Outcome = winner == RoundWinner.Police ? SoloOutcome.Captured :
            trophyReturned ? SoloOutcome.TrophyReturned : SoloOutcome.Survived;
        FinalScore = Outcome switch
        {
            SoloOutcome.Captured => _captureScore,
            SoloOutcome.TrophyReturned => _trophyScore,
            _ => _survivalScore
        };
        // Preparation allows movement and counts as play. ClockNow has already excluded pauses.
        float duration = _preparationSeconds + (Status.Value.Phase == RoundPhase.Hunt ? _huntSeconds : 0);
        PlayedSeconds = Mathf.Clamp((float)(now - (Status.Value.EndsAt - duration)), 0, duration);
        _stealEndsAt = 0;
        _tracking.Clear();
        _escapedThisFrame = false;
        Debug.Log($"SOLO_RESULT {Outcome} score={FinalScore} playSeconds={PlayedSeconds:F2} escapes={Escapes} stole={RecoveredTrophy}");
    }
}
