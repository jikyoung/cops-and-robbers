using CopsAndRobbers.Phase0;
using UnityEngine;

public partial class PoliceNpc
{
    // Survey route over the public villa steps and back. Every disconnected support is reached
    // with the same swept ascent, gap and descent checks as a chase.
    private static readonly Vector3[] RoofSurvey =
    {
        new(0, 0, -17.8f), new(-23, 13, -17.8f), new(-23, 13, -2),
        new(-23, 13, 8), new(-23, 24.2f, 28)
    };
    private int _surveyStep = -1, _surveyDirection;
    private float _nextSurvey, _surveyDeadline;
    private Vector3? _alarmPoint;
    private float _alarmStarted, _alarmArrived;
    private int _alarmExit = -1;
    private float _alarmExitDeadline;
    internal bool InspectingAlarmExits => _alarmExit >= 0 && SoloTuning.ExitExperiment;
    // West lane and north crossing are public exits relative to the alarm pedestal.
    private static readonly Vector3[] AlarmExitOffsets = { new(-26, 0, 2), new(24, 0, -6) };
    private double PoliceNow => CoreRound.Current?.ClockNow ?? NetworkManager.ServerTime.Time;

    private void ResetMissionPatrol()
    {
        _alarmPoint = null;
        _alarmExit = -1;
        _alarmStarted = _alarmArrived = -1;
        _surveyStep = -1;
        _nextSurvey = 0;
    }

    private float PatrolPriority(string zone)
    {
        float progress = CoreRound.Current.HuntProgress;
        if (progress < 1f / 3f)
            return zone is "Playground" or "South crossing" or "North square" ? 110f : 0;
        if (progress < 2f / 3f)
            return zone is "Villa lane" or "West parking" or "East lane" ? 125f : 0;
        // After the roof inspection old visit times dominate. Check the other accessible
        // terrace too, alongside the least recently searched areas.
        return zone == "Terrace" ? 19f : 0;
    }

    public void HearTrophyAlarm(Vector3 source)
    {
        if (!CompleteGameMode.Active || !IsServer || CoreRound.Current?.IsHuntOpen != true) return;
        _alarmPoint = source;
        _alarmExit = -1;
        _alarmStarted = _alarmArrived = -1;
        _heardImpact = null;
        CompleteGameMap.SoundAlarm();
        Debug.Log($"SOLO_ALARM heard source={source:F2} state={State.Value}");
    }

    private bool InvestigateTrophy()
    {
        if (!_alarmPoint.HasValue) return false;
        Vector3 source = _alarmPoint.Value;
        if (_alarmExit >= 0)
        {
            if (SoloTuning.ExitExperiment && Time.time < _alarmExitDeadline && _alarmExit < AlarmExitOffsets.Length)
            {
                Vector3 exit = source + AlarmExitOffsets[_alarmExit];
                if ((transform.position - exit).sqrMagnitude > 3f * 3f && TryCorePath(exit, out var destination))
                {
                    Enter(PoliceState.Investigate);
                    _agent.isStopped = false;
                    FollowObservation(destination);
                    return true;
                }
                Debug.Log($"SOLO_ALARM exit={_alarmExit} observedFrom={transform.position:F2} waypoint={exit:F2}");
                _alarmExit++;
                _routedObservation = null;
                return true;
            }
            _alarmPoint = null;
            _alarmExit = -1;
            _routedObservation = null;
            return false;
        }
        if (State.Value != PoliceState.Investigate || _alarmStarted < 0)
        {
            Debug.Log($"SOLO_ALARM investigate source={source:F2} at={transform.position:F2}");
            _routedObservation = null;
            _alarmStarted = Time.time;
            _alarmArrived = -1;
        }
        Enter(PoliceState.Investigate);
        _agent.isStopped = false;
        if ((transform.position - source).sqrMagnitude < 3.4f * 3.4f)
        {
            if (_alarmArrived < 0)
            {
                _alarmArrived = Time.time;
                Debug.Log($"SOLO_ALARM reached source={source:F2} at={transform.position:F2}");
            }
            if (Time.time - _alarmArrived < (SoloTuning.ExitExperiment ? .65f : 2.4f)) return true;
            if (SoloTuning.ExitExperiment)
            {
                _alarmExit = 0;
                _alarmExitDeadline = Time.time + 16f;
                _routedObservation = null;
                Debug.Log($"SOLO_ALARM inspect-exits source={source:F2}");
                return true;
            }
        }
        else if (Time.time - _alarmStarted < 30)
        {
            if (!TryCorePath(source, out _) && WalkOffSurveyRoof()) return true;
            FollowObservation(source);
            return true;
        }
        _alarmPoint = null;
        _routedObservation = null;
        return false;
    }

    private bool PatrolSurveyRoof()
    {
        if (CoreRound.Current.HuntProgress < 2f / 3f || Time.time < _nextSurvey)
            return false;
        if (_surveyStep < 0)
        {
            _surveyDirection = 1;
            ChooseSurveyStep(0);
            _zone = -1;
        }
        Vector3 waypoint = RoofSurvey[_surveyStep];
        if ((transform.position - waypoint).sqrMagnitude < 2.25f * 2.25f)
        {
            if (_surveyStep == RoofSurvey.Length - 1)
            {
                _surveyDirection = -1;
                Debug.Log($"SOLO_ROOF inspected at={transform.position:F2}");
            }
            else if (_surveyDirection < 0 && _surveyStep == 0)
            {
                FinishSurvey(34);
                return false;
            }
            ChooseSurveyStep(_surveyStep + _surveyDirection);
            waypoint = RoofSurvey[_surveyStep];
        }
        if (Time.time > _surveyDeadline)
        {
            Debug.Log($"SOLO_ROOF reroute step={_surveyStep} at={transform.position:F2}");
            FinishSurvey(12);
            return false;
        }
        // The trip to the entrance starts from the street network. The remaining
        // waypoints may lie on separate NavMesh islands.
        if (!WalkToSurveyPoint(waypoint) && _surveyStep == 0)
            WalkOffSurveyRoof();
        return true;
    }

    private bool WalkToSurveyPoint(Vector3 waypoint)
    {
        if (TryCorePath(waypoint, out _))
        {
            _agent.speed = State.Value == PoliceState.Patrol ? SoloTuning.Apply(FeelSetting.Patrol, 7) : InvestigateSpeed;
            _agent.isStopped = false;
            if (!_agent.hasPath || (_agent.destination - waypoint).sqrMagnitude > 1f)
                _agent.SetPath(_observedPath);
            return true;
        }
        return TryTraverseToward(waypoint);
    }

    // A sighting can interrupt a survey on an isolated roof. Lead the officer back
    // down the same stepped surfaces before resuming an unreachable ground assignment.
    private bool WalkOffSurveyRoof()
    {
        Vector3 at = transform.position;
        if (at.y < 1.4f) return false;
        bool onVilla = at.x is < -3f and > -34f;
        Vector3 exit;
        if (onVilla && at.z > 12f) exit = new Vector3(-23, 13, 8);
        else if (onVilla && at.z >= 5f) exit = new Vector3(-23, 13, -2);
        else if (onVilla && at.z < 4f && Mathf.Abs(at.z + 17.8f) > 1.8f && at.y > 11)
            exit = new Vector3(-23, 13, -17.8f);
        else if (onVilla) exit = RoofSurvey[0];
        else exit = new Vector3(at.x < 0 ? -58 : 51, 0, at.z);
        return WalkToSurveyPoint(exit);
    }

    private void ChooseSurveyStep(int step)
    {
        _surveyStep = step;
        _surveyDeadline = Time.time + (step == 0 ? 23 : 12);
    }

    private void FinishSurvey(float cooldown)
    {
        _surveyStep = -1;
        _nextSurvey = Time.time + cooldown;
        _zone = -1;
        _agent.ResetPath();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    internal Vector3? AlarmSourceForProbe => _alarmPoint;
    internal int SurveyStepForProbe => _surveyStep;
#endif
}
