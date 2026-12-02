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
public sealed class CoreRound : NetworkBehaviour
{
    public static CoreRound Current { get; private set; }

    [SerializeField, Min(1)] private float _preparationSeconds = 60;
    [SerializeField, Min(1)] private float _huntSeconds = 300;
    [SerializeField, Min(0.1f)] private float _rescueSeconds = 1.2f;
    [SerializeField, Min(0)] private float _protectionSeconds = 3;

    public readonly NetworkVariable<RoundStatus> Status = new NetworkVariable<RoundStatus>();
    public bool IsHuntOpen => CanActAt(NetworkManager.ServerTime.Time);

    private readonly List<PlayerCaptureState> _roster = new List<PlayerCaptureState>(4);
    private readonly List<PlayerCaptureState> _detainees = new List<PlayerCaptureState>(4);
    private ChaseArena _arena;
    private PoliceNpc _police;
    private PickupItem _item;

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
        if (!IsServer) return;
        NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
        _preparationSeconds = DurationArgument("-round-preparation", _preparationSeconds);
        _huntSeconds = DurationArgument("-round-hunt", _huntSeconds);
    }

    public override void OnNetworkDespawn()
    {
        if (Current != this) return;
        if (IsServer) NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
        _roster.Clear();
        _detainees.Clear();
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
        _police = police;
        _item = item;
    }

    public bool Begin()
    {
        if (!IsServer || _arena == null || Status.Value.Phase is not (RoundPhase.Lobby or RoundPhase.Result))
            return false;

        _roster.Clear();
        _detainees.Clear();
        foreach (var client in NetworkManager.ConnectedClientsList)
        {
            if (client.PlayerObject != null && client.PlayerObject.TryGetComponent<PlayerCaptureState>(out var player))
                _roster.Add(player);
        }
        if (_roster.Count == 0) return false;
        _item.ResetForRound(ChaseArena.ItemStart);
        _police.ResetRound();
        foreach (var player in _roster) player.ResetForRound();
        SetStatus(RoundPhase.Preparation, NetworkManager.ServerTime.Time + _preparationSeconds);
        GameManager.Instance.StartGameRpc();
        return true;
    }

    private bool CanActAt(double now) => Status.Value.Phase == RoundPhase.Hunt && now < Status.Value.EndsAt;

    public bool TryDetain(PlayerCaptureState player)
    {
        return TryDetainAt(player, NetworkManager.ServerTime.Time);
    }

    private bool TryDetainAt(PlayerCaptureState player, double now)
    {
        // Reaching the server deadline closes capture, irrespective of Update order.
        if (!IsServer || !CanActAt(now) || !_roster.Contains(player) || !player.CanBeCapturedAt(now)) return false;
        _item.DropForCapture(player.OwnerClientId);
        _detainees.Add(player);
        int slot = player.GetComponent<PlayerColour>().PlayerIndex.Value;
        player.Detain(_arena.JailPosition(slot));
        if (_detainees.Count == _roster.Count) Finish(RoundWinner.Police);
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
        return player.InRound.Value && !player.Detained.Value && Status.Value.Phase == RoundPhase.Hunt &&
            Status.Value.Detained > 0 && ChaseArena.Instance != null && ChaseArena.Instance.RescueSide(player.transform.position) != 0;
    }

    private void LateUpdate()
    {
        if (IsServer && IsSpawned && Current == this) Advance(NetworkManager.ServerTime.Time);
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
            Finish(status.Active > 0 ? RoundWinner.Thieves : RoundWinner.Police);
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
            Debug.Log($"ROUND_RESCUE rescued={detainee.OwnerClientId} by={player.OwnerClientId}");
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        int index = _roster.FindIndex(player => player.OwnerClientId == clientId);
        if (index < 0) return;
        _detainees.Remove(_roster[index]);
        _roster.RemoveAt(index);
        if (Status.Value.Phase is RoundPhase.Preparation or RoundPhase.Hunt)
        {
            if (_roster.Count == _detainees.Count) Finish(RoundWinner.Police);
            else RefreshCounts();
        }
    }

    private void Finish(RoundWinner winner)
    {
        if (Status.Value.Phase is not (RoundPhase.Hunt or RoundPhase.Preparation)) return;
        foreach (var player in _roster) player.SetRescueEnd(0);
        if (_item.HeldBy.Value != ulong.MaxValue) _item.DropForCapture(_item.HeldBy.Value);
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
