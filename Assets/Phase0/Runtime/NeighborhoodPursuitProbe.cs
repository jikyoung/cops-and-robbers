#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        private bool DistrictPlaying => _round.Status.Value.Phase != RoundPhase.Result;
        private static Vector3 Street(float x, float z) => new Vector3(x, 0, z);

        // District tours supply the same movement, jump and interact inputs as the owner.
        // The observation code reads police positions solely to measure coverage after the round.
        private IEnumerator RunDistrictRoute(string route)
        {
            var map = PursuitNeighborhood.Current;
            Check(map != null, "district scene contains its route and mission markers");
            var ui = CompleteGameUI.Current;
            VillaReviewAudio audio = null;
            if (_captureDirectory != null)
            {
                _recorder = StartCoroutine(Record());
                yield return new WaitForSecondsRealtime(1.3f);
                Capture("menu.png");
                CaptureOverview("map-overview.png", new Vector3(70,385,-115), 158, Street(70,10));
                yield return null;
            }
            ui.Accept();
            if (_captureDirectory != null) { yield return new WaitForSecondsRealtime(1); Capture("guide.png"); }
            yield return null;
            ui.Accept();
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation && _move.ActivePlaygroundCamera != null, "enter district on foot", 12);
            if (route == "dual-rules") { yield return CheckDistrictRules(); yield break; }

            float start = Time.time, first = -1, stolen = -1, pursued = 0, dispatch = -1, roofTime = 0;
            int warnings = 0, episodes = 0;
            float direct = 0, directAfterTheft = 0;
            bool observing = true;
            var active = new HashSet<PoliceNpc>();
            var primary = _round.LeadOfficer;
            var partner = _round.PatrolOfficer;
            var zones = map.AllBlocks;
            var visits = new int[zones.Length];
            var last = new float[zones.Length];
            var gaps = new float[zones.Length];
            var frames = new List<float>();
            void Report(PoliceNpc officer, PoliceState state)
            {
                if (state == PoliceState.Found || state == PoliceState.Chase)
                {
                    if (active.Count == 0) episodes++;
                    if (first < 0) first = Time.time - start;
                    active.Add(officer);
                }
                if (state == PoliceState.Released) active.Remove(officer);
                if (state == PoliceState.Windup) warnings++;
            }
            void Hunter(PoliceState old, PoliceState state) => Report(primary,state);
            void Market(PoliceState old, PoliceState state) => Report(partner,state);
            primary.State.OnValueChanged += Hunter;
            if (partner != null) partner.State.OnValueChanged += Market;
            bool Near(PoliceNpc officer, Vector3 point) => officer != null && Vector3.Distance(officer.transform.position, point) < 18;
            IEnumerator Observe()
            {
                float next = 0;
                while (observing && DistrictPlaying)
                {
                    frames.Add(Time.unscaledDeltaTime * 1000);
                    if (active.Count > 0) pursued += Time.deltaTime;
                    if (primary.IsPursuing || partner != null && partner.IsPursuing)
                    {
                        direct += Time.deltaTime;
                        if (_round.HasTrophy) directAfterTheft += Time.deltaTime;
                    }
                    if (_controller.isGrounded && _move.PlaygroundFeet > 5.5f) roofTime += Time.deltaTime;
                    float t = Time.time - start;
                    if (_round.IsHuntOpen)
                    {
                        if (dispatch < 0)
                        {
                            dispatch = Vector3.ProjectOnPlane(map.Trophy - Position,Vector3.up).magnitude;
                            Debug.Log($"DIST_DISPATCH t={t:F2} distance={dispatch:F1} at={Position:F2}");
                        }
                        if (stolen < 0 && _round.RecoveredTrophy) stolen = t;
                        if (t >= next)
                        {
                            next = t + .4f;
                            for (int i=0; i<zones.Length; i++)
                            {
                                if (!Near(primary,zones[i].position) && !Near(partner,zones[i].position)) continue;
                                float hunt = t - _round.PreparationSeconds;
                                gaps[i] = Mathf.Max(gaps[i], hunt-last[i]);
                                last[i] = hunt;
                                visits[i]++;
                            }
                        }
                    }
                    yield return null;
                }
            }
            var observer = StartCoroutine(Observe());
            if (_captureDirectory != null)
            {
                audio = VillaReviewAudio.RecordListener(_move.ActivePlaygroundCamera, 166);
                Capture("preparation.png");
            }
            if (MovementPlayground.HasArgument("-v3-late-entry")) yield return new WaitForSeconds(6);
            bool alternatePosts = MovementPlayground.HasArgument("-v3-start-b");
            bool north = MovementPlayground.HasArgument("-v3-north-approach");
            if (route == "hide")
                yield return WalkGround(Street(-72,-120));
            else if (route == "roof-wait")
            {
                yield return WalkGround(map.MarketRoof[0].position);
                yield return WalkTo(map.MarketRoof[1].position,false);
                if (DistrictPlaying) Check(_move.PlaygroundFeet > 5.5f, "wait on the first market roof");
            }
            else if (route == "straight" || route == "loop")
            {
                yield return WalkGround(Street(146,-76));
                if (DistrictPlaying) yield return WalkGround(Street(146,62));
                if (DistrictPlaying) yield return WalkGround(Street(146,99));
                if (route == "straight" && DistrictPlaying)
                {
                    if (first < 0) yield return WalkGround(Street(173,100));
                    Steer(Vector2.zero);
                    while (first < 0 && DistrictPlaying) yield return null;
                    if (DistrictPlaying) { Look(Vector3.back); Steer(Vector2.up,Sprint); }
                    while (DistrictPlaying && Position.z > -104) yield return null;
                }
                else
                {
                    var path = new[]{Street(146,62),Street(190,62),Street(190,96),Street(146,99)};
                    for (int i=0; DistrictPlaying; i++) yield return WalkGround(path[i % path.Length]);
                }
            }
            else
            {
                bool roofIn = route == "roof-in";
                if (roofIn) yield return DistrictRoofCross(true);
                else if (north)
                {
                    yield return WalkGround(Street(-46,72));
                    if (DistrictPlaying) yield return WalkGround(Street(-41,114));
                    if (DistrictPlaying) yield return WalkGround(Street(146,114));
                }
                else
                {
                    yield return WalkGround(Street(-42,-76));
                    if (DistrictPlaying) yield return WalkGround(Street(146,-76));
                    if (DistrictPlaying) yield return WalkGround(Street(192,-68));
                    if (DistrictPlaying) yield return WalkGround(Street(192,101));
                }
                if (DistrictPlaying) yield return WalkGround(map.Trophy + Vector3.back*2.5f);
                if (DistrictPlaying)
                {
                    while (!_round.IsHuntOpen && DistrictPlaying) yield return null;
                    Look(map.Trophy + Vector3.up*2 - Position);
                    Steer(Vector2.zero,CharacterButton.Interact);
                    Press(CharacterButton.Interact);
                    yield return new WaitForSeconds(.5f);
                    Capture("take-trophy.png");
                    yield return WaitUntil(() => _round.HasTrophy || !DistrictPlaying, "trophy held or runner detained", 5);
                    Steer(Vector2.zero);
                    if (_round.HasTrophy) { if (stolen < 0) stolen = Time.time-start; Capture("return-objective.png"); }
                }
                if (DistrictPlaying && route == "roof") yield return DistrictRoofCross(false);
                else if (DistrictPlaying && MovementPlayground.HasArgument("-v3-return-south"))
                {
                    yield return WalkGround(Street(146,62));
                    if (DistrictPlaying) yield return WalkGround(Street(146,-76));
                    if (DistrictPlaying) yield return WalkGround(Street(-42,-76));
                }
                else if (DistrictPlaying)
                {
                    yield return WalkGround(Street(146,114));
                    if (DistrictPlaying) yield return WalkGround(Street(-42,114));
                    if (DistrictPlaying) yield return WalkGround(Street(-46,68));
                }
                if (DistrictPlaying) yield return WalkGround(map.Home);
            }
            Steer(Vector2.zero);
            yield return WaitUntil(() => !DistrictPlaying, "district round resolved in normal time", 148);
            observing = false;
            yield return observer;
            primary.State.OnValueChanged -= Hunter;
            if (partner != null) partner.State.OnValueChanged -= Market;
            frames.Sort();
            float total = 0; foreach (float ms in frames) total += ms;
            for (int i=0; i<zones.Length; i++)
            {
                float gap = Mathf.Max(gaps[i],_round.PlayedSeconds-_round.PreparationSeconds-last[i]);
                Debug.Log($"DIST_ZONE name={zones[i].name} samples={visits[i]} gap={gap:F1}");
            }
            float returned = _round.Outcome == SoloOutcome.TrophyReturned ? _round.PlayedSeconds-stolen : -1;
            Debug.Log($"DIST_RESULT route={route} cops={(partner == null ? 1 : 2)} prep={_round.PreparationSeconds:F0} start={(alternatePosts?"B":"A")} entry={(north?"north":"south")} outcome={_round.Outcome} score={_round.FinalScore} elapsed={_round.PlayedSeconds:F2} first={first:F2} chases={episodes} pursuing={pursued:F2} direct={direct:F2} afterTheft={directAfterTheft:F2} warnings={warnings} escapes={_round.Escapes} theft={stolen:F2} return={returned:F2} dispatch={dispatch:F1} roof={roofTime:F1} fps={1000*frames.Count/total:F1} p95={frames[(int)(frames.Count*.95f)]:F1} rendered={!Application.isBatchMode} size={Screen.width}x{Screen.height} guid={Application.buildGUID}");
            yield return new WaitForSecondsRealtime(.7f);
            Capture("result.png");
            if (_captureDirectory != null) yield return new WaitForSecondsRealtime(1.4f);
            ui.Back();
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Lobby,"back to main menu");
            _recording = false;
            if (_recorder != null) yield return _recorder;
            if (audio != null) audio.Finish(Path.Combine(_captureDirectory,"game-audio.wav"));
        }

        private IEnumerator DistrictRoofCross(bool northward)
        {
            var roof = PursuitNeighborhood.Current.MarketRoof;
            int start = northward ? 0 : roof.Length-1, direction = northward ? 1 : -1;
            yield return WalkGround(roof[start].position);
            if (!DistrictPlaying) yield break;
            int previous = start+direction;
            yield return WalkTo(roof[previous].position,false);
            if (!DistrictPlaying) yield break;
            Check(_move.PlaygroundFeet >= roof[previous].position.y-.7f, "came up the physical service stairs");
            Capture("market-roofs.png");
            for (int i=previous+direction; i>0 && i<roof.Length-1 && DistrictPlaying; i+=direction)
            {
                var from = roof[previous].position;
                var target = roof[i].position;
                Vector3 axis = Vector3.ProjectOnPlane(target-from,Vector3.up).normalized;
                bool jumped = false, landed = false;
                float until = Time.time+5;
                while (Time.time < until && DistrictPlaying)
                {
                    Vector3 delta = Vector3.ProjectOnPlane(target-Position,Vector3.up);
                    if (delta.magnitude < 2f && landed) break;
                    Look(delta.normalized);
                    Steer(Vector2.up,Sprint);
                    if (!jumped && _controller.isGrounded && Vector3.Dot(Position-from,axis) > 6f)
                    {
                        Press(Jump);
                        jumped = true;
                    }
                    if (jumped && _controller.isGrounded && _move.PlaygroundFeet > target.y-.65f && delta.magnitude < 7f)
                        landed = true;
                    yield return null;
                }
                if (!DistrictPlaying) yield break;
                Check(landed,$"normal jump landed on roof {i} at {Position:F2}");
                previous = i;
            }
            if (DistrictPlaying) yield return WalkTo(roof[northward?roof.Length-1:0].position,false);
        }

        private IEnumerator CheckDistrictRules()
        {
            var lead = _round.LeadOfficer;
            var other = _round.PatrolOfficer;
            Check(other != null && lead != other,"two distinct network officers");
            yield return WaitUntil(() => _round.IsHuntOpen,"open controlled round",25);
            lead.State.Value = PoliceState.Chase;
            other.State.Value = PoliceState.Chase;
            lead.State.Value = PoliceState.Released;
            yield return null;
            yield return null;
            Check(_round.Escapes == 0,"one outstanding pursuit prevents escape credit");
            other.State.Value = PoliceState.Released;
            yield return null;
            yield return null;
            Check(_round.Escapes == 1,"the last officer's release awards a single escape");
            var capture = _player.GetComponent<PlayerCaptureState>();
            bool first = _round.TryDetain(capture), second = _round.TryDetain(capture);
            Check(first && !second && _round.Outcome == SoloOutcome.Captured && _round.FinalScore == 0,"simultaneous detention resolves once");
            yield return WaitUntil(() => CompleteGameUI.Current.ScreenPage == CompleteGameUI.Page.Result, "result page observes server capture");
            _round.CyclePoliceCount();
            CompleteGameUI.Current.Accept();
            yield return WaitUntil(() => _round.Status.Value.Phase == RoundPhase.Preparation,"restart in single officer mode");
            Check(_round.PatrolOfficer == null && _round.Escapes == 0 && !_round.RecoveredTrophy,"restarting removes the second officer and clears round evidence");
            _round.SetSoloPaused(true);
            double time = _round.ClockNow;
            yield return new WaitForSecondsRealtime(.4f);
            Check(Math.Abs(_round.ClockNow-time) < .002,"server clock pauses");
            _round.SetSoloPaused(false);
            _round.ReturnSoloToLobby();
            Debug.Log("DIST_DUAL_RULES passed");
        }
    }
}
#endif
