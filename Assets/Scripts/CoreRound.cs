using System;
using System.Collections.Generic;
using CopsAndRobbers.Phase0;
using Unity.Netcode;
using UnityEngine;

public enum RoundPhase { Lobby, Preparation, Hunt, Result }
public enum RoundWinner { None, Police, Thieves }

[Serializable]
public struct RoundStatus : INetworkSerializable, IEquatable<RoundStatus>
{
    public RoundPhase Phase;
    public RoundWinner Winner;
    public double EndsAt;
    public int Active;
    public int Detained;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Phase);
        serializer.SerializeValue(ref Winner);
        serializer.SerializeValue(ref EndsAt);
        serializer.SerializeValue(ref Active);
        serializer.SerializeValue(ref Detained);
    }

    public bool Equals(RoundStatus other) => Phase == other.Phase && Winner == other.Winner &&
        EndsAt.Equals(other.EndsAt) && Active == other.Active && Detained == other.Detained;
}

// Only the host changes the roster, phase, timer and outcome.
public sealed partial class CoreRound : NetworkBehaviour
{
    public static CoreRound Current { get; private set; }

    [SerializeField, Min(1)] private float _preparationSeconds = 60;
    [SerializeField, Min(1)] private float _huntSeconds = 300;
    [SerializeField, Min(0.1f)] private float _rescueSeconds = 1.2f;
    [SerializeField, Min(0)] private float _protectionSeconds = 3;

    public readonly NetworkVariable<RoundStatus> Status = new NetworkVariable<RoundStatus>();
    public readonly NetworkVariable<bool> ExperienceMovement = new NetworkVariable<bool>();
    public readonly NetworkVariable<bool> PlaygroundMovement = new NetworkVariable<bool>();
    public readonly NetworkVariable<bool> ParkourDepth = new NetworkVariable<bool>();
    internal readonly NetworkVariable<byte> NeighborhoodProfile = new NetworkVariable<byte>();
    public bool IsHuntOpen => CanActAt(ClockNow);
    public bool IsPvp => ChaseArena.Instance != null && ChaseArena.Instance.Pvp != null;
    internal PlayerCaptureState Officer => _officer;
    internal IReadOnlyList<PlayerCaptureState> Thieves => _roster;

    private readonly List<PlayerCaptureState> _roster = new List<PlayerCaptureState>(4);
    private readonly List<PlayerCaptureState> _detainees = new List<PlayerCaptureState>(4);
    private ChaseArena _arena;
    private PoliceNpc _police;
    private PickupItem _item;
    internal PickupItem RoundTin => _item;
    private PlayerCaptureState _officer;
    private ulong _officerClientId = ulong.MaxValue;

    // Keep the earlier chase, item and movement probes available as standalone regression fixtures.
    public static bool LegacyProbe
    {
        get
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var args = Environment.GetCommandLineArgs();
            return Array.IndexOf(args, "-chase-test") >= 0 || Array.IndexOf(args, "-phase0-stability") >= 0 ||
                Array.IndexOf(args, "-phase0-scenario") >= 0;
#else
            return false;
#endif
        }
    }

    public override void OnNetworkSpawn()
    {
        if (LegacyProbe) return;
        Current = this;
        _solo = CompleteGameMode.Active;
        if (!IsServer) return;
        ExperienceMovement.Value = ChaseArena.ExperienceRequested;
        PlaygroundMovement.Value = MovementPlayground.Instance != null && !MovementPlayground.HasArgument("-playground-v1");
        if (NeighborhoodExperience.Current != null) NeighborhoodProfile.Value = NeighborhoodExperience.RequestedProfile();
        ParkourDepth.Value = PlaygroundMovement.Value && CoreExperienceCourse.Current?.DepthRequested == true
            && NeighborhoodExperience.Current?.BasicParkour != true;
        NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
        _preparationSeconds = DurationArgument("-round-preparation", PursuitNeighborhood.Current != null ? 9 : _preparationSeconds);
        NextPreparation = _preparationSeconds;
        NextPoliceCount = PursuitNeighborhood.Current != null ? Mathf.Clamp((int)DurationArgument("-v3-officers", 2), 1, 2) : 1;
        _huntSeconds = DurationArgument("-round-hunt", _huntSeconds);
    }

    public override void OnNetworkDespawn()
    {
        if (Current != this) return;
        if (IsServer) NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
        SetPatrolOfficer(null);
        if (_solo && _police != null) _police.State.OnValueChanged -= OnSoloPoliceState;
        _roster.Clear();
        _detainees.Clear();
        _officer = null;
        _officerClientId = ulong.MaxValue;
        Current = null;
    }

    private static float DurationArgument(string name, float fallback)
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out int seconds)
            && seconds >= 1 && seconds <= 3600 ? seconds : fallback;
    }

    public void SetActors(ChaseArena arena, PoliceNpc police, PickupItem item)
    {
        if (!IsServer) return;
        _arena = arena;
        if (_solo && _police != null) _police.State.OnValueChanged -= OnSoloPoliceState;
        _police = police;
        if (_solo && _police != null) _police.State.OnValueChanged += OnSoloPoliceState;
        _item = item;
    }

    public bool Begin()
    {
        if (!IsServer || _arena == null || Status.Value.Phase is not (RoundPhase.Lobby or RoundPhase.Result))
            return false;

        if (_solo && (_police == null || NetworkManager.ConnectedClientsList.Count != 1)) return false;
        if (IsPvp && !PvpArena.HasStartingRoles(NetworkManager.ConnectedClientsList))
        {
            Debug.Log("PVP_LOBBY waiting for one police and one to three thieves");
            return false;
        }

        _roster.Clear();
        _detainees.Clear();
        _officer = null;
        _officerClientId = ulong.MaxValue;
        foreach (var client in NetworkManager.ConnectedClientsList)
        {
            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent<PlayerCaptureState>(out var player)) continue;
            if (!IsPvp || player.Role.Value == RoundRole.Thief) _roster.Add(player);
            else if (player.IsPlayerPolice) _officer = player;
            else player.ResetForRound(participating: false);
        }
        if (_roster.Count == 0) return false;
        if (_solo) ResetSolo();
        if (PursuitNeighborhood.Current != null)
        {
            _preparationSeconds = NextPreparation;
            _arena.SetMarketOfficer(this, NextPoliceCount == 2);
            Debug.Log($"PURSUIT_ROUND officers={(PatrolOfficer != null ? 2 : 1)} prep={_preparationSeconds} hunt={_huntSeconds}");
        }
        _item.ResetForRound(_arena.RoundItemStart);
        if (_police != null) _police.ResetRound();
        if (PatrolOfficer != null) PatrolOfficer.ResetRound();
        if (_officer != null)
        {
            _officerClientId = _officer.OwnerClientId;
            _officer.ResetForRound(spawnOverride: _arena.Pvp.PoliceSpawn);
            _arena.Pvp.StartMatch();
        }
        foreach (var player in _roster)
            player.ResetForRound(spawnOverride: PursuitNeighborhood.Current != null ? CompleteGameMap.HomePosition + Vector3.up * 3.4f : (Vector3?)null);
        SetStatus(RoundPhase.Preparation, ClockNow + _preparationSeconds);
        GameManager.Instance.StartGameRpc();
        return true;
    }

    private bool CanActAt(double now) => !SoloPaused && Status.Value.Phase == RoundPhase.Hunt && now < Status.Value.EndsAt;

    internal bool TrySelectRole(PlayerCaptureState player, RoundRole role)
    {
        if (!IsServer || !IsPvp || Status.Value.Phase is not (RoundPhase.Lobby or RoundPhase.Result)
            || role is not (RoundRole.Unassigned or RoundRole.Police or RoundRole.Thief)
            || !NetworkManager.ConnectedClients.TryGetValue(player.OwnerClientId, out var client)
            || client.PlayerObject != player.NetworkObject) return false;
        if (role != RoundRole.Unassigned)
        {
            int others = 0;
            foreach (var other in NetworkManager.ConnectedClientsList)
                if (other.ClientId != player.OwnerClientId && other.PlayerObject != null &&
                    other.PlayerObject.TryGetComponent<PlayerCaptureState>(out var current) && current.Role.Value == role)
                    others++;
            if (others >= (role == RoundRole.Police ? 1 : 3)) return false;
        }
        player.Role.Value = role;
        return true;
    }

    internal bool TryPlayerGrab(PlayerCaptureState player)
    {
        if (!IsServer || !IsPvp || player != _officer || !player.InRound.Value) return false;
        double now = NetworkManager.ServerTime.Time;
        if (!CanActAt(now) || now < player.GrabReadyAt.Value) return false;
        player.GrabReadyAt.Value = now + 0.95;
        Physics.SyncTransforms();
        PlayerCaptureState nearest = null;
        float best = 5.4f * 5.4f;
        foreach (var thief in _roster)
        {
            if (!thief.CanBeCapturedAt(now)) continue;
            Vector3 offset = thief.transform.position - player.transform.position;
            float distance = offset.sqrMagnitude;
            if (distance > best || Mathf.Abs(offset.y) > 2.6f || !PvpArena.Facing(player, offset, 0.68f)
                || !PvpArena.HasSight(player, thief)) continue;
            best = distance;
            nearest = thief;
        }
        return nearest != null && TryDetainAt(nearest, now);
    }

    internal void ReportParkour(PlayerCaptureState player, VaultObstacle.MoveKind kind)
    {
        if (!IsServer || !IsPvp || player.BlocksActions || (player != _officer && !_roster.Contains(player))
            || kind is not (VaultObstacle.MoveKind.Vault or VaultObstacle.MoveKind.Mantle or VaultObstacle.MoveKind.ClimbOver)) return;
        _arena.Pvp.LogParkour(player, kind);
    }

    public bool TryDetain(PlayerCaptureState player)
    {
        return TryDetainAt(player, ClockNow);
    }

    private bool TryDetainAt(PlayerCaptureState player, double now)
    {
        // Reaching the server deadline closes capture, irrespective of Update order.
        if (!IsServer || !CanActAt(now) || !_roster.Contains(player) || !player.CanBeCapturedAt(now)) return false;
        _item.DropForCapture(player.OwnerClientId);
        _detainees.Add(player);
        int slot = player.GetComponent<PlayerColour>().PlayerIndex.Value;
        if (IsPvp) _arena.Pvp.LogCapture(_officer, player, now);
        player.Detain(_arena.JailPosition(slot));
        if (_detainees.Count == _roster.Count) Finish(RoundWinner.Police, now);
        else RefreshCounts();
        return true;
    }

    public void SetRescueRequest(PlayerCaptureState player, bool held)
    {
        if (!IsServer) return;
        if (!held)
        {
            player.SetRescueEnd(0);
            return;
        }
        double now = NetworkManager.ServerTime.Time;
        if (player.RescueEndsAt.Value == 0 && CanActAt(now) && _roster.Contains(player) && CanRescue(player))
            player.SetRescueEnd(now + _rescueSeconds);
    }

    public bool CanRescue(PlayerCaptureState player)
    {
        return player.InRound.Value && !player.IsPlayerPolice && !player.Detained.Value && Status.Value.Phase == RoundPhase.Hunt &&
            Status.Value.Detained > 0 && ChaseArena.Instance != null && ChaseArena.Instance.RescueSide(player.transform.position) != 0;
    }

    private void LateUpdate()
    {
        if (IsServer && IsSpawned && Current == this && !SoloPaused && _arena?.FreeMovement != true)
            Advance(ClockNow);
    }

    private void Advance(double now)
    {
        var status = Status.Value;
        if (status.Phase == RoundPhase.Preparation)
        {
            if (now >= status.EndsAt) SetStatus(RoundPhase.Hunt, status.EndsAt + _huntSeconds);
            return;
        }
        if (status.Phase != RoundPhase.Hunt) return;

        // Police captures have already run in Update. On this pass the deadline precedes rescue.
        if (now >= status.EndsAt)
        {
            Finish(status.Active > 0 ? RoundWinner.Thieves : RoundWinner.Police, status.EndsAt);
            return;
        }
        if (_solo)
        {
            FlushSoloEscape();
            AdvanceTrophy(now);
            return;
        }
        foreach (var player in _roster)
        {
            double endsAt = player.RescueEndsAt.Value;
            if (endsAt == 0) continue;
            if (!CanRescue(player))
            {
                player.SetRescueEnd(0);
                continue;
            }
            if (now < endsAt) continue;
            player.SetRescueEnd(0);
            var detainee = _detainees[0];
            _detainees.RemoveAt(0);
            int side = _arena.RescueSide(player.transform.position);
            detainee.ReleaseFromJail(_arena.ReleasePosition(side), now + _protectionSeconds);
            RefreshCounts();
            if (IsPvp) _arena.Pvp.LogRescue(player, detainee, now);
            Debug.Log($"ROUND_RESCUE rescued={detainee.OwnerClientId} by={player.OwnerClientId}");
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        if (_officerClientId == clientId)
        {
            Finish(RoundWinner.Thieves);
            _officer = null;
            _officerClientId = ulong.MaxValue;
            return;
        }
        int index = _roster.FindIndex(player => player.OwnerClientId == clientId);
        if (index < 0) return;
        if (IsPvp) _arena.Pvp.LogDeparture(_roster[index]);
        _detainees.Remove(_roster[index]);
        _roster.RemoveAt(index);
        if (Status.Value.Phase is RoundPhase.Preparation or RoundPhase.Hunt)
        {
            if (_roster.Count == _detainees.Count) Finish(RoundWinner.Police);
            else RefreshCounts();
        }
    }

    private void Finish(RoundWinner winner, double? at = null, bool trophyReturned = false)
    {
        if (Status.Value.Phase is not (RoundPhase.Hunt or RoundPhase.Preparation)) return;
        if (_solo) FinishSolo(winner, trophyReturned, at ?? ClockNow);
        foreach (var player in _roster) player.SetRescueEnd(0);
        if (_item.HeldBy.Value != ulong.MaxValue) _item.DropForCapture(_item.HeldBy.Value);
        if (IsPvp) _arena.Pvp.EndMatch(winner);
        SetStatus(RoundPhase.Result, 0, winner);
    }

    private void RefreshCounts()
    {
        var status = Status.Value;
        status.Active = _roster.Count - _detainees.Count;
        status.Detained = _detainees.Count;
        Status.Value = status;
    }

    private void SetStatus(RoundPhase phase, double endsAt, RoundWinner winner = RoundWinner.None)
    {
        Status.Value = new RoundStatus
        {
            Phase = phase, EndsAt = endsAt, Winner = winner,
            Active = _roster.Count - _detainees.Count, Detained = _detainees.Count
        };
        Debug.Log($"ROUND_PHASE {phase} winner={winner} active={Status.Value.Active} detained={Status.Value.Detained} until={endsAt:F3}");
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Drive the same server methods at one exact timestamp, without depending on frame timing in a probe.
    internal bool ResolveBoundaryForProbe(PlayerCaptureState target, double now)
    {
        bool caught = TryDetainAt(target, now);
        Advance(now);
        return caught;
    }

    internal void SetHuntDurationForProbe(float seconds) => _huntSeconds = seconds;
#endif
}
