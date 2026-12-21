using UnityEngine;

// All four settings use the same motor and tag adjudication.
public sealed partial class RunnerMotor
{
    internal int kickLevel;
    internal bool CleanKick {get; private set;}
    internal void RunningStart(){_velocity=Vector3.right*RunSpeed;_lastWish=Vector3.right;}
    void PressAway(Vector3 wish,float dt){
        if(kickLevel<1||!playerSteering||_ticAge<=0||_ticAge>=PushTime)return;
        float bias=Vector3.Dot(wish,_sideNormal);
        if(bias>.52f&&_ticAge+dt>=.075f){
            // Advance to the push-off frame as soon as the deliberate cut arrives.
            _ticAge=PushTime-dt*.5f;
        }
    }
    void RewardCut(float bias){
        if(CleanKick||kickLevel<2||!playerSteering||bias<.52f||_entryPace<RunSpeed*.76f)return;
        CleanKick=true;
        _velocity+=_sideNormal*1.48f+_tangent*.86f;
        _vertical+=1.70f;
        Feedback("반동 점프",.55f);
    }
}

public partial class ParkourLab
{
    static readonly float[] Gaps={2,3,5,2.5f};
    static readonly int[] GapOrder={0,3,1,2};
    const float EscapeTime=10;
    const int FinalLevel=2;
    bool EscapeDrill=>_drill==4;
    int _gapIndex=1,_level=FinalLevel;
    bool _rivalWall=true,_escapedGate;
    string _caughtAt;
    float _atWall,_atKick,_atLift,_atGate,_bestLead,_kickLead,_endLead,_lostAfter;
    float _tagPeak,_kickTime;
    bool _triggeredCut;
    readonly EscapePilot _pilot=new EscapePilot();
    static float FlatGap(RunnerMotor a,RunnerMotor b){
        var d=a.Position-b.Position;d.y=0;return d.magnitude;
    }
    // Repeatable thief route for police practice. No teleportation or extra input privileges.
    sealed class EscapePilot {
        bool wall,jumped,across,second,up,side,slide;
        float take,cut;
        public void Prepare(bool chooseWall,float dx=0,float delay=.095f){
            wall=chooseWall;take=4.58f+dx;cut=delay;
            jumped=across=second=up=side=slide=false;
        }
        public ChaseBrain.InputFrame Read(RunnerMotor r){
            var p=r.Position;
            bool jump=wall&&!jumped&&p.x>=take;jumped|=jump;
            Vector3 d=Vector3.right;
            if(wall){
                across|=r.Ticking&&r.TicAge>=cut;
                if(!second&&r.climbs>0&&p.x>=10.02f)jump=second=true;
                if((across&&r.climbs==0)||second)d=Vector3.right+Vector3.forward;
            }else{
                up|=p.x>=13.8f;side|=up&&p.z>=-6.45f;
                if(up&&!side)d=Vector3.forward;
            }
            if(p.x>=18.88f)d=Vector3.forward;
            bool duck=!slide&&p.z>=3.42f;slide|=duck;
            return new ChaseBrain.InputFrame { d=d.normalized,fast=true,jump=jump,hold=jumped&&r.climbs==0,vault=duck };
        }
    }
    void ApplyLevel(int level){
        foreach(var r in _players)r.kickLevel=level;
        if(_bot!=null)_bot.reaction=level>=3?.16f:0f;
    }
    void StartEscape(int role,int index,int level){
        EndDrill();Save();
        var tuned=new[]{_players[0].tuning,_players[1].tuning};
        for(int i=0;i<2;i++)_players[i].tuning=Tuning.Sport(i);
        StartRound(role,1,0,true);
        _gapIndex=index;_level=level;_drill=4;_beforeDrill=tuned;
        _remaining=_left=EscapeTime;
        for(int i=0;i<2;i++){
            var r=_players[i];
            r.ResetAt(YardStart-Vector3.right*(i==0?Gaps[index]:0));
            r.playerSteering=i==1||role==0;
            r.yaw=90;r.Draw(0);
        }
        _players[0].Ignore(_players[1]);
        _pilot.Prepare(_rivalWall);
        _sighting=Opponent.Position;
        _escapedGate=_triggeredCut=false;_caughtAt="";_tagPeak=0;
        _atWall=_atKick=_atLift=_atGate=_bestLead=_kickLead=_kickTime=-1;
        _endLead=Gaps[index];_lostAfter=0;
        ApplyLevel(level);
        Sense(0);_snap=true;CameraStep(0);Grab(false);
    }
    void TrackEscape(float dt){
        var thief=_players[1];var p=thief.Position;
        float now=EscapeTime-_left;
        _endLead=FlatGap(_players[0],thief);
        if(thief.Ticking&&_atWall<0)_atWall=now;
        if(thief.ticCount>0&&_atKick<0){_atKick=now;_kickLead=_endLead;}
        if(thief.CleanKick)_triggeredCut=true;
        if(thief.climbs>0&&_atLift<0)_atLift=now;
        if(_atKick>=0){
            if(!_seen)_lostAfter+=dt;
            if(now-_atKick<1.2f)_bestLead=Mathf.Max(_bestLead,_endLead);
            if(_kickTime<0&&now-_atKick>=.50f)_kickTime=_endLead;
        }
        _tagPeak=Mathf.Max(_tagPeak,_touch);
        if(_caught)_caughtAt=_atWall<0?"접근":_atKick<0?"발 디딤":thief.OnWall?"턱 잡기":_atLift<0?"벽차기 직후":"하역대 이후";
        // Capture wins ties. Only crossing the real shop gate counts, not waiting out the clock.
        if(!_over&&p.z>=5.65f&&p.z<7.8f&&Mathf.Abs(p.x-19.49f)<2.06f&&thief.Low&&thief.slides>0){
            _escapedGate=true;_atGate=now;_over=true;
        }
    }
    bool EscapeKeys(float dt){
        if(Down(KeyCode.Tab)||Down(KeyCode.R)||Down(KeyCode.J)||(_who==0&&Down(KeyCode.K))||Down(KeyCode.L)){
            if(_who==0&&Down(KeyCode.K))_rivalWall=!_rivalWall;
            StartEscape(Down(KeyCode.Tab)?1-_who:_who,Down(KeyCode.J)?GapOrder[(System.Array.IndexOf(GapOrder,_gapIndex)+1)%4]:_gapIndex,
                Down(KeyCode.L)?(_level+1)%4:_level);
            return true;
        }
        if(Down(KeyCode.H))_hide=!_hide;
        if(!_ended)PlayerControls(dt);
        return true;
    }
    string EscapeRoute()=>_players[1].ticCount==0?"ground":_players[1].climbs==0?"kick":"wall";
}
