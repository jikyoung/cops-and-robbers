#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace CopsAndRobbers.Phase0
{
    public sealed partial class MovementPlaygroundProbe
    {
        private IEnumerator TestMissionPolice(string test)
        {
            PoliceNpc police = null;
            yield return WaitUntil(() => (police = FindFirstObjectByType<PoliceNpc>()) != null && police.IsSpawned, "solo officer spawns");
            var agent = police.GetComponent<NavMeshAgent>();
            Check(CompleteGameMode.Active && _round.Begin(), "new solo scene starts a police round");
            Place(new Vector3(67, 3.4f, -59), Vector3.back);
            yield return WaitUntil(() => _round.IsHuntOpen, "solo hunt opens", 26);
            if (test == "mission-patrol")
            {
                var visits = new HashSet<string>();
                bool early = false, middle = false, late = false, rooftop = false;
                float peak = 0;
                while (_round.IsHuntOpen)
                {
                    Vector3 point = police.transform.position;
                    peak = Mathf.Max(peak, point.y);
                    foreach (Transform zone in MovementWorldFoundation.Current.Zones)
                    {
                        if ((point - zone.position).sqrMagnitude > 4f * 4f) continue;
                        visits.Add(zone.name);
                        float progress = _round.HuntProgress;
                        early |= progress < 1f / 3f && (zone.name is "Playground" or "South crossing" or "North square");
                        middle |= progress is >= 1f / 3f and < 2f / 3f && (zone.name is "Villa lane" or "West parking" or "East lane");
                    }
                    if (police.SurveyStepForProbe >= 0 && _round.HuntProgress >= 2f / 3f)
                    {
                        late = true;
                        rooftop |= point.y >= 12.8f;
                    }
                    yield return null;
                }
                Debug.Log($"SOLO_PATROL_TEST early={early} middle={middle} late={late} onVillaRoof={rooftop} peak={peak:F2} visits={string.Join(",", visits)}");
                Check(early && middle && late && rooftop && visits.Count >= 4, "ground sectors and late rooftop inspected without sighting");
                yield break;
            }
            PositionPolice(police, agent, new Vector3(0, 0, -55), Vector3.forward);
            Place(new Vector3(0, 3.4f, -38), Vector3.forward);
            yield return WaitUntil(() => police.State.Value == PoliceState.Found, "officer sights runner");
            Vector3 seen = police.LastObservedPosition;
            police.HearTrophyAlarm(CompleteGameMap.TrophyPosition);
            Check(police.TargetClientId.Value == _player.OwnerClientId && police.State.Value == PoliceState.Found,
                "alarm leaves the witnessed chase in progress");
            Place(new Vector3(67, 3.4f, -59), Vector3.back);
            yield return WaitUntil(() => police.State.Value == PoliceState.Released, "lost trail released", 10);
            yield return WaitUntil(() => police.State.Value == PoliceState.Investigate, "queued alarm investigated");
            Check(police.TargetClientId.Value == ulong.MaxValue && _round.Escapes == 1, "one genuine escape before source investigation");
            Place(new Vector3(-70, 3.4f, 61), Vector3.left);
            yield return WaitUntil(() => Vector3.Distance(police.transform.position, CompleteGameMap.TrophyPosition) < 3.4f,
                "police reached original alarm position while hidden runner moved", 24);
            Check((police.LastObservedPosition - seen).sqrMagnitude < 0.5f && police.AlarmSourceForProbe == CompleteGameMap.TrophyPosition,
                "alarm never updates the visual observation or follows the runner");
            Debug.Log($"SOLO_ALARM_TEST source={police.AlarmSourceForProbe} lastSight={seen:F2} reached={police.transform.position:F2} escapes={_round.Escapes}");
        }
    }
}
#endif
