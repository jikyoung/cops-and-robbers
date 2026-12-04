using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CopsAndRobbers.Phase0
{
    public sealed class PvpArena : MonoBehaviour
    {
        private const float EyeAbovePlayerPivot = 2.4f;
        [SerializeField] private Vector3 _policeSpawn = new Vector3(111, 3.4f, -67);
        [SerializeField] private Vector3 _itemSpawn = new Vector3(-17, 0.6f, -15);
        public Vector3 PoliceSpawn => _policeSpawn;
        public Vector3 ItemSpawn => _itemSpawn;

        private readonly Dictionary<ulong, Activity> _activity = new Dictionary<ulong, Activity>();
        private double _nextSample;
        private double _huntStarted;
        private int _roundNumber;
        private bool _foundAnyone;

        private sealed class Activity
        {
            public string Role;
            public string Zone;
            public double ZoneSince;
            public double LastSeen;
            public double ChaseSince = -1;
            public double LastParkour = -1;
            public bool Found;
        }

        [Serializable]
        private struct PlaytestEvent
        {
            public string type;
            public int round;
            public string actor;
            public string role;
            public string target;
            public string zone;
            public int elapsedMs;
            public int durationMs;
            public string detail;
        }

        internal static bool HasStartingRoles(IReadOnlyList<NetworkClient> clients)
        {
            int police = 0;
            int thieves = 0;
            foreach (var client in clients)
            {
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent<PlayerCaptureState>(out var player)) continue;
                if (player.Role.Value == RoundRole.Police) police++;
                if (player.Role.Value == RoundRole.Thief) thieves++;
            }
            return police == 1 && thieves is >= 1 and <= 3;
        }

        private void Update()
        {
            var round = CoreRound.Current;
            if (round == null || !round.IsPvp) return;
            var network = round.NetworkManager;
            var player = network.LocalClient?.PlayerObject?.GetComponent<PlayerCaptureState>();
            var keyboard = Keyboard.current;
            if (player != null && keyboard != null && round.Status.Value.Phase is (RoundPhase.Lobby or RoundPhase.Result))
            {
                if (keyboard.digit1Key.wasPressedThisFrame) player.SelectRoleRpc(RoundRole.Police);
                if (keyboard.digit2Key.wasPressedThisFrame) player.SelectRoleRpc(RoundRole.Thief);
                if (keyboard.digit0Key.wasPressedThisFrame) player.SelectRoleRpc(RoundRole.Unassigned);
            }
            if (round.IsServer && round.IsHuntOpen) Sample(round, network.ServerTime.Time);
        }

        internal static bool Facing(PlayerCaptureState observer, Vector3 offset, float minDot)
        {
            offset.y = 0;
            return offset.sqrMagnitude < 0.01f || Vector3.Dot(observer.transform.forward, offset.normalized) >= minDot;
        }

        internal static bool HasSight(PlayerCaptureState observer, PlayerCaptureState target)
        {
            // Use replicated body positions. The owner's camera rig can be blending or animating.
            Vector3 eye = observer.transform.position + Vector3.up * EyeAbovePlayerPivot;
            Vector3 offset = target.transform.position + Vector3.up * EyeAbovePlayerPivot - eye;
            foreach (var hit in Physics.RaycastAll(eye, offset.normalized, offset.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var surface = hit.collider.transform;
                if (!surface.IsChildOf(observer.transform) && !surface.IsChildOf(target.transform)) return false;
            }
            return true;
        }

        internal void StartMatch()
        {
            _roundNumber++;
            _activity.Clear();
            _foundAnyone = false;
            _huntStarted = -1;
            _nextSample = 0;
        }

        private void Sample(CoreRound round, double now)
        {
            var police = round.Officer;
            if (police == null || now < _nextSample) return;
            if (_huntStarted < 0) _huntStarted = now;
            _nextSample = now + 0.20;
            TrackZone(police, now);
            foreach (var thief in round.Thieves)
            {
                var activity = TrackZone(thief, now);
                Vector3 offset = thief.transform.position - police.transform.position;
                bool seen = !thief.Detained.Value && offset.sqrMagnitude <= 32 * 32 && Facing(police, offset, 0.5f) && HasSight(police, thief);
                if (seen)
                {
                    if (!activity.Found)
                    {
                        Log("first_sight", now, police, thief, activity.Zone, detail: _foundAnyone ? "player" : "round");
                        _foundAnyone = activity.Found = true;
                    }
                    if (activity.ChaseSince < 0)
                    {
                        activity.ChaseSince = now;
                        Log("chase_start", now, police, thief, activity.Zone);
                    }
                    activity.LastSeen = now;
                }
                else if (activity.ChaseSince >= 0 && now - activity.LastSeen >= 1.5)
                    EndChase(thief.OwnerClientId, activity, now, "lost_sight");
            }
        }

        private Activity TrackZone(PlayerCaptureState player, double now)
        {
            ulong id = player.OwnerClientId;
            var activity = GetActivity(player);
            string zone = ZoneAt(player.transform.position);
            if (activity.Zone == zone) return activity;
            EndZone(id, activity, now);
            activity.Zone = zone;
            activity.ZoneSince = now;
            return activity;
        }

        private Activity GetActivity(PlayerCaptureState player)
        {
            if (_activity.TryGetValue(player.OwnerClientId, out var activity)) return activity;
            activity = new Activity { Role = player.Role.Value.ToString() };
            _activity.Add(player.OwnerClientId, activity);
            return activity;
        }

        internal static string ZoneAt(Vector3 position)
        {
            if (position.x > 75 && position.z < -46) return "jail";
            if (position.x > 72) return "alley";
            if (position.x < -71 || position.z > 64) return "woods";
            return position.z < -50 ? "street" : "playground";
        }

        internal void LogCapture(PlayerCaptureState officer, PlayerCaptureState thief, double now)
        {
            Log("capture", now, officer, thief, ZoneAt(thief.transform.position));
            if (_activity.TryGetValue(thief.OwnerClientId, out var activity)) EndChase(thief.OwnerClientId, activity, now, "capture");
        }

        internal void LogRescue(PlayerCaptureState rescuer, PlayerCaptureState thief, double now)
            => Log("rescue", now, rescuer, thief, ZoneAt(rescuer.transform.position));

        internal void LogDeparture(PlayerCaptureState player)
        {
            if (!_activity.Remove(player.OwnerClientId, out var activity)) return;
            double now = NetworkManager.Singleton.ServerTime.Time;
            EndChase(player.OwnerClientId, activity, now, "left");
            EndZone(player.OwnerClientId, activity, now);
        }

        internal void LogParkour(PlayerCaptureState player, VaultObstacle.MoveKind kind)
        {
            double now = NetworkManager.Singleton.ServerTime.Time;
            var activity = GetActivity(player);
            if (now - activity.LastParkour < 0.55) return;
            activity.LastParkour = now;
            Log("parkour", now, player, zone: ZoneAt(player.transform.position), detail: kind + "_owner_reported");
        }

        internal void EndMatch(RoundWinner winner)
        {
            double now = NetworkManager.Singleton.ServerTime.Time;
            foreach (var (id, activity) in _activity)
            {
                EndChase(id, activity, now, "round_end");
                EndZone(id, activity, now);
            }
            Log("round_end", now, detail: winner.ToString());
            _activity.Clear();
        }

        private void EndZone(ulong id, Activity activity, double now)
        {
            if (activity.Zone == null) return;
            Write("zone_dwell", now, id.ToString(), activity.Role, null, activity.Zone, now - activity.ZoneSince, null);
        }

        private void EndChase(ulong thief, Activity activity, double now, string detail)
        {
            if (activity.ChaseSince < 0) return;
            Write("chase_end", now, CoreRound.Current?.Officer?.OwnerClientId.ToString(), "Police", thief.ToString(), activity.Zone,
                now - activity.ChaseSince, detail);
            activity.ChaseSince = -1;
        }

        private void Log(string kind, double now, PlayerCaptureState actor = null, PlayerCaptureState target = null,
            string zone = null, string detail = null)
            => Write(kind, now, actor?.OwnerClientId.ToString(), actor?.Role.Value.ToString(), target?.OwnerClientId.ToString(), zone, 0, detail);

        private void Write(string kind, double now, string actor, string role, string target, string zone, double duration, string detail)
        {
            Debug.Log("PVP_EVENT " + JsonUtility.ToJson(new PlaytestEvent
            {
                type = kind, round = _roundNumber, actor = actor, role = role, target = target, zone = zone,
                elapsedMs = _huntStarted < 0 ? 0 : Mathf.RoundToInt((float)(now - _huntStarted) * 1000),
                durationMs = Mathf.RoundToInt((float)duration * 1000), detail = detail
            }));
        }
    }
}
