using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public partial class ParkourLab
{
    // 0 table–shutter, 1 opposite wall, 2 awning, 3 short chase.
    int _drill=-1, _step, _misses, _breaks;
    bool _overCart, _cartLanded, _attempt, _ended, _wasBumped, _wasGround, _occluded;
    float _clock, _blind, _longest, _hiddenFor;
    string _fault="", _storageError="";
    Vector3 _lastFault;
    Tuning[] _beforeDrill;
    const float SprintSeconds=20;
    readonly string[] _drillTitles={"재단대 · 셔터","맞은벽 · 하역대","수레 · 천막","집중 추격"};
    [Serializable] class Result351
    {
        public string utc,mode,outcome,reason,route;
        public int role,course,mistakes,losses,variant;
        public float gap;
        public string captureRule,handResult;
        public int reaches,missedReaches;
        public bool rivalWall;
        public float kickAt,halfGap,climbAt;
        public bool boosted;
        public float seconds,unseen,longest,x,y,z,missX,missY,missZ;
    }
    readonly List<Result351> _runs=new List<Result351>();
    Result351 _lastRun;
    string _recordPath;
    int _count351,_finished351,_errors351;
    float _pb351,_median351;
    int _abortFaults;
    void ReadRuns(string path){
        _recordPath=path;_runs.Clear();
        try{
            if(File.Exists(path))foreach(string line in File.ReadLines(path)){
                if(string.IsNullOrWhiteSpace(line))continue;
                try{
                    var r=JsonUtility.FromJson<Result351>(line);
                    if(r!=null&&r.mode!=null&&r.seconds>=0)_runs.Add(r);
                }catch(ArgumentException){Debug.LogWarning("351 skipped incomplete row");}
            }
        }catch(Exception e){_storageError="기록 불러오기 실패";Debug.LogWarning(e);}
        Debug.Log("351 LOADED "+_runs.Count+" "+path);
    }
    static float Median351(List<float> values){
        if(values.Count==0)return 0;
        values.Sort();int i=values.Count/2;
        return (values[i]+values[(values.Count-1)/2])*.5f;
    }
    // Last five settled attempts, trimmed by role and course. DNF never becomes a fast finish.
    void Stats351(){
        _count351=_finished351=_errors351=_abortFaults=0;_pb351=_median351=0;_lastRun=null;
        var times=new List<float>(5);
        for(int i=_runs.Count-1;i>=0;i--){
            var r=_runs[i];
            if(r.role!=_who||r.course!=_drill)continue;
            if(r.outcome=="reset"){
                if(_count351<5)_abortFaults+=r.mistakes;
                continue;
            }
            if(_lastRun==null)_lastRun=r;
            if(r.outcome=="finish"&&(_pb351==0||r.seconds<_pb351))_pb351=r.seconds;
            if(_count351>=5)continue;
            _count351++;_errors351+=r.mistakes;
            if(r.outcome=="finish"){_finished351++;times.Add(r.seconds);}
        }
        _median351=Median351(times);
    }
    void Save351(string outcome){
        if(_ended)return;
        _ended=true;
        var p=Selected.Position;
        var r=new Result351{utc=DateTime.UtcNow.ToString("o"),role=_who,course=_drill,
            mode=EscapeDrill?"escape10":_linked?(_duelTest?"duel-check":"duel60"):_drill==3?"sprint20":_drill>=0?"course":InYardChase?"yard60":"ai60",
            route=_drill==2&&_step==2?(_cartLanded?"cart-step":"cart-clear"):"",outcome=outcome,reason=_fault,mistakes=_misses,seconds=EscapeDrill?EscapeTime-_left:_chase?(_drill==3?SprintSeconds:_duelTest&&_match==2?2.12f:Duration)-_left:_clock,
            missX=_lastFault.x,missY=_lastFault.y,missZ=_lastFault.z,unseen=_blind,longest=_longest,losses=_breaks,x=p.x,y=p.y,z=p.z};
        if(_chase){
            r.captureRule=Hands?"hand":"auto";
            r.reaches=_attempts355;r.missedReaches=_miss355;r.handResult=_reason355;
            r.rivalWall=EscapeDrill&&_who==0&&_rivalWall;
        }
        if(EscapeDrill){
            r.gap=Gaps[_gapIndex];r.variant=_level;r.route=EscapeRoute();r.boosted=_triggeredCut;
            r.reason=_caughtAt;r.kickAt=_atKick;r.halfGap=_kickTime;r.climbAt=_atLift;
        }
        var line=JsonUtility.ToJson(r);
        Debug.Log("351 RESULT "+line);
        if(_recordPath!=null&&!_duelTest){
            try{File.AppendAllText(_recordPath,line+"\n");}
            catch(Exception e){_storageError="저장 실패 · 이번 실행에만 유지";Debug.LogWarning(e);}
        }
        _runs.Add(r);Stats351();Grab(false);
    }
    void EndDrill(){
        if(_attempt&&!_ended&&_drill>=0)Save351("reset");
        if(_beforeDrill!=null){
            for(int i=0;i<2;i++)_players[i].tuning=_beforeDrill[i];
            _beforeDrill=null;
        }
        _drill=-1;_clock=_blind=_longest=_hiddenFor=0;_misses=_step=_breaks=0;
        _lastFault=Vector3.zero;_fault="";_overCart=_cartLanded=false;_attempt=_ended=_wasBumped=_occluded=false;_wasGround=true;
    }
    void Start351(int course,int role){
        EndDrill();Save();
        var original=new[]{_players[0].tuning,_players[1].tuning};
        for(int i=0;i<2;i++)_players[i].tuning=Tuning.Sport(i);
        _dual=_equal=_hide=_settings=_extra=false;_who=role;
        if(course==3){
            StartRound(role,0,0);
            _players[1].ResetAt(new Vector3(1.57f,0,4.3f));
            _players[0].Ignore(_players[1]);
            _remaining=_left=SprintSeconds;
            _sighting=Opponent.Position;Sense(0);_snap=true;CameraStep(0);
        }else ShopStart(13+course);
        _beforeDrill=original;_drill=course;Stats351();Grab(false);
    }
    void Miss351(string cause){
        _fault=cause;_misses++;_lastFault=Selected.Position;
        Debug.Log("351 MISS "+_who+" "+_drill+" "+cause+" "+Selected.Position.ToString("F2"));
    }
    void CourseTick351(float dt){
        var r=Selected;var p=r.Position;
        _clock+=dt;
        bool landed=!_wasGround&&r.grounded&&!r.vaulting;
        bool low=landed&&p.y<.55f;
        if(r.Bumped&&!_wasBumped)Miss351("셔터 충돌");
        _wasBumped=r.Bumped;_wasGround=r.grounded;
        if(_drill==0){
            if(_step==0&&r.vaults>0&&p.x>1&&p.x<6&&Mathf.Abs(p.z+3.23f)<2)_step++;
            if(_step==1&&r.grounded&&p.y>1&&p.x>6.7f&&p.x<11.1f&&Mathf.Abs(p.z+3.23f)<2)_step++;
            if(_step==2&&OnDeck351(p,r.grounded))_step++;
            if(low&&_step<3&&p.x>6.6f)Miss351("수레 또는 하역대 착지 이탈");
            if(_step==3&&r.slides>0&&r.Low&&p.z>=5.65f&&p.z<8&&Mathf.Abs(p.x-19.49f)<2.15f)_step++;
        }else if(_drill==1){
            if(_step==0&&r.ticCount>0&&r.climbs>0&&p.y>2.7f&&p.x>6&&p.x<11.65f&&p.z> -7.6f&&p.z< -5.0f)_step++;
            // The tic-tac ends on a ledge grab, not an ordinary jump landing.
            if(_step==1&&r.jumpStart.y>2.6f&&OnDeck351(p,r.grounded))_step++;
            if(low&&p.x>3.6f)Miss351(_step==0?"맞은벽 잡기 실패":"하역대 착지 이탈");
        }else{
            // Early takeoffs can clear the cart and catch the canopy directly.
            if(Mathf.Abs(p.x-8.72f)<1.65f&&p.z>3.28f&&p.z<4.85f&&p.y>1.40f){
                _overCart=true;
                if(r.grounded&&p.y<1.7f){_cartLanded=true;_step=1;}
            }
            if(_overCart&&r.grounded&&Mathf.Abs(p.y-3.57f)<.12f&&Mathf.Abs(p.x-8.68f)<1.90f&&p.z>5.35f&&p.z<8.2f)_step=2;
            if(low&&p.z>1.1f){
                _overCart=_cartLanded=false;_step=0;
                Miss351("수레 또는 천막 잡기 실패");
            }
        }
        if(_step==(_drill==0?4:2))Save351("finish");
        else if(p.y< -4||_clock>=30){if(_misses==0)Miss351("미완주");Save351("timeout");}
    }
    static bool OnDeck351(Vector3 p,bool grounded){
        return grounded&&p.x>=13.25f&&p.x<18.35f&&p.z>=-7.7f&&p.z< -1.15f&&Mathf.Abs(p.y-1.73f)<.10f;
    }
    // Same unobstructed line as tag adjudication, independent of camera bearing.
    void Pursuit351(float dt){
        _attempt=true;
        if(!_seen){
            if(!_occluded)_breaks++;
            _blind+=dt;_hiddenFor+=dt;_longest=Mathf.Max(_longest,_hiddenFor);
        }else _hiddenFor=0;
        _occluded=!_seen;
        if(_over&&!_ended)Save351(_caught?"caught":EscapeDrill&&!_escapedGate?"timeout":"escaped");
    }
    bool Keys351(float dt){
        if(!_settings&&Down(KeyCode.F1)){Start351(0,_who);return true;}
        if(!_settings&&Down(KeyCode.Alpha6)){StartEscape(_who,_gapIndex,_level);return true;}
        if(_drill<0)return false;
        if(Down(KeyCode.Alpha7)||Down(KeyCode.Alpha8)||Down(KeyCode.Semicolon)||Down(KeyCode.Period)||Down(KeyCode.Comma)){
            EndDrill();return false;
        }
        if(_map&&Down(KeyCode.Escape)){_map=false;_snap=true;CameraStep(0);return true;}
        if(Down(KeyCode.Alpha5)||Down(KeyCode.Escape)){ShopStart(13);Grab(false);return true;}
        for(int c=0;c<4;c++)if(Down((KeyCode)((int)KeyCode.Alpha1+c))){Start351(c,_who);return true;}
        if(EscapeDrill)return EscapeKeys(dt);
        if(Down(KeyCode.Tab)||Down(KeyCode.R)){Start351(_drill,Down(KeyCode.Tab)?1-_who:_who);return true;}
        if(Down(KeyCode.H))_hide=!_hide;
        if(Down(KeyCode.M)&&_drill<3){
            _map=!_map;_snap=true;Grab(false);CameraStep(0);
        }
        // An overview never pauses the timer or physics mid-run.
        if(_map&&!_ended)Drive(Vector3.zero,false,false,false,dt);
        else if(!_ended)PlayerControls(dt);
        return true;
    }
}
