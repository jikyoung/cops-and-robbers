using UnityEngine;
public partial class ParkourLab
{
    const float Duration=60,TagTime=.16f;
    bool _chase,_started,_seen,_caught,_over;
    double _remaining;
    float _left,_touch,_near,_lost;
    Vector3 _sighting;
    bool _rear;
    float LookYaw=>_yaw+(_rear?180:0)+(_follow||_dual?0:_lookOffset);
    ChaseBrain _bot;
    RunnerMotor Opponent=>_players[1-_who];
    bool _roofDrill;
    static readonly Vector3 YardStart=new Vector3(.84f,0,-10.85f);
    const float ShopEntryZ=1.32f;
    bool InYardChase=>_chase&&_station==14;
    float _yardTime,_previousYardTime;
    void YardChase()=>StartRound(1,1,0,yard:true);
    void RetryRound(){
        if(InYardChase)YardChase();
        else if(_roofDrill)RoofDrill();
        else StartRound(_who);
    }
    void MarketDrill(){
        _dual=_equal=_settings=_extra=_hide=false;
        Restart(6);
    }
    void RoofDrill(){
        StartRound(1,0);_roofDrill=true;
        Selected.ResetAt(new Vector3(-6.6f,4.30f,12.63f));
        Selected.Ignore(Opponent);Selected.yaw=180;Selected.Draw(0);
        _yaw=180;_pitch=26;Reframe();_snap=true;_started=true;Sense(0);CameraStep(0);
    }
    int _lane,_serial;
    static readonly string[] Streets={"재봉소","실가게","돌계단","낮은 담","실가게 옥상"};
    void StartRound(int role,int lane=-1,int seed=-1,bool yard=false)
    {
        _who=role;_equal=_dual=_map=_settings=_extra=_hide=false;
        Restart(yard?14:0);_chase=true;
        _rear=_started=_caught=_over=false;_remaining=Duration;_left=Duration;_touch=_lost=0;
        _players[0].Model.gameObject.SetActive(true);
        _players[1].Model.gameObject.SetActive(true);
        if(lane<0)lane=_checking||_linked?0:_serial==0?1:(_lane+UnityEngine.Random.Range(1,5))%5;
        _lane=lane;
        if(yard){
            // Keep the same head start as the shop, facing along the practice wall.
            if(_yardTime>0)_previousYardTime=_yardTime;
            _yardTime=0;
            Opponent.ResetAt(YardStart-Vector3.right*5.66f);
            Opponent.yaw=90;Opponent.Draw(0);
        }else{
            if(!_checking&&!_linked)_serial++;
            float x=lane==1?19.49f:lane==2?-9.82f:lane==3?-2.82f:lane==4?24.1f:1.57f;
            float z=lane==4?-.35f:lane==1?ShopEntryZ:lane==2?1.61f:4.3f;
            _players[0].ResetAt(new Vector3(x,0,z-5.66f));
            _players[1].ResetAt(new Vector3(lane==0&&role==0?.12f:x,0,z));
        }
        _players[0].Ignore(_players[1]);
        _dualSeed=seed>=0?seed:(_checking||_linked?0:_serial);
        _bot=new ChaseBrain(role==0,lane,_dualSeed);
        _sighting=Opponent.Position;
        ApplyLevel(FinalLevel);
        Sense(0);_snap=true;CameraStep(0);
    }
    static bool Sight(Vector3 p,Vector3 q)
    {
        var up=Vector3.up*1.12f;
        return !Physics.Linecast(p+up,q+up,RunnerMotor.Ground);
    }
    void Sense(float dt)
    {
        var p=Selected.Position;var q=Opponent.Position;
        _near=Vector3.Distance(p,q);
        _seen=Sight(p,q);
        if(_seen){_lost=0;_sighting=q;}
        else _lost+=dt;
    }
    void RunRound(Vector3 wish,bool fast,bool jump,bool vault,float dt,bool held)
    {
        if(_over || _settings)return;
        if(!_started && wish.sqrMagnitude<.01f && !jump && !vault)return;
        if(EscapeDrill&&!_started){_players[0].RunningStart();_players[1].RunningStart();}
        _started=true;
        Windup355(dt);
        var me=Selected;var other=Opponent;
        float previousZ=me.Position.z;
        var move=EscapeDrill&&_who==0?_pilot.Read(other):_bot.Plan(other,me,dt);
        if(Hands&&_who==1)MakeSpace355(ref move,dt);
        int n=Mathf.Max(1,Mathf.CeilToInt(dt*120));
        for(int i=0;i<n;i++){
            me.Move(wish,fast,i==0&&jump,i==0&&vault,dt/n,false,held);
            other.Move(move.d,move.fast,i==0&&move.jump,i==0&&move.vault,dt/n,false,move.hold);
        }
        if(!_batch354){me.Draw(dt);other.Draw(dt);}
        Score(dt);
        if(!EscapeDrill&&InYardChase&&!_over&&_yardTime==0&&previousZ<ShopEntryZ&&me.Position.z>=ShopEntryZ){
            var gate=shutter.bounds;
            if(me.Position.x>=gate.min.x&&me.Position.x<=gate.max.x)
                _yardTime=Duration-_left;
        }
    }
    void Score(float dt){
        var me=Selected;var other=Opponent;
        Sense(dt);
        float before=_left;
        _remaining=System.Math.Max(0d,_remaining-(double)dt);
        _left=(float)_remaining;
        var diff=me.Position-other.Position;
        bool tag=_seen && Mathf.Abs(diff.y)<1.12f && diff.x*diff.x+diff.z*diff.z<=1.35f*1.35f;
        _touch=!Hands&&tag?_touch+dt:0;
        if(Hands?ResolveHand(dt,tag):_touch>=TagTime){_over=_caught=true;}
        else if(_left<=0)_over=true;
        // Only the host calls Score in a linked match. Guests never write a second result.
        if(EscapeDrill)TrackEscape(before-_left);
        Pursuit351(before-_left);
        if(!_linked&&(me.Position.y<-4||other.Position.y<-4)){
            if(EscapeDrill)StartEscape(_who,_gapIndex,_level);else if(InYardChase)YardChase();else StartRound(_who);
            Note("경기장 밖으로 이탈해 재시작");
        }
    }
}
