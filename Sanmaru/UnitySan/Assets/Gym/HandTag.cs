using UnityEngine;

public sealed partial class RunnerPose {
    // A shoulder or the edge of the jacket is a target. A hat, shoe or a swinging hand is not.
    Vector3 Jacket(Vector3 from){
        Vector3 l=_bones[8].position,r=_bones[32].position;
        Vector3 s=(l+r)*.5f;
        var d=r-l;
        var nearest=l+d*Mathf.Clamp01(Vector3.Dot(from-l,d)/Mathf.Max(.001f,d.sqrMagnitude));
        var waist=Vector3.Lerp(s,_bones[0].position,.70f);
        var v=waist-s;
        var center=s+v*Mathf.Clamp01(Vector3.Dot(from-s,v)/Mathf.Max(.001f,v.sqrMagnitude));
        return (from-nearest).sqrMagnitude<(from-center).sqrMagnitude?nearest:center;
    }
    internal float ReachJacket(RunnerPose other,Vector3 heading,int side,float w,bool aim,out Vector3 palm,out bool blocked){
        int arm=side>0?32:8;
        var u=Vector3.up;var right=Vector3.Cross(u,heading);
        var torso=_bones[1];
        // Keep the feet on the original running animation. Lean into the reach with the spine and clavicle.
        var turn=Quaternion.AngleAxis(-side*29*w,u);
        torso.rotation=Quaternion.AngleAxis(33*w,right)*turn*torso.rotation;
        _bones[4].rotation=Quaternion.AngleAxis(-23*w,right)*Quaternion.AngleAxis(side*19*w,u)*_bones[4].rotation;
        var shoulder=_bones[arm].position;
        var distance=aim?Vector3.Distance(shoulder,other.Jacket(shoulder)):.99f;
        float span=Vector3.Distance(shoulder,_bones[arm+1].position)+Vector3.Distance(_bones[arm+1].position,_bones[arm+2].position);
        float lean=Mathf.Clamp(distance-span-.235f,0,.34f);
        var push=(heading-u*.31f)*(lean*w);
        if(!Physics.Linecast(shoulder,shoulder+push,RunnerMotor.Ground)){
            _bones[0].position+=push;
            for(int leg=55;leg<=60;leg+=5){
                var foot=_bones[leg+2];var q=foot.rotation;
                Reach(leg,foot.position-push,_bones[leg+1].position-_bones[leg].position+model.forward*.28f,1);
                foot.rotation=q;
            }
        }
        var origin=_bones[arm].position;
        var target=aim?other.Jacket(origin):origin+heading*.90f-u*.055f;
        // A thrown hand cannot sweep from one shoulder across to the far side.
        // Keep its target on the chosen side, and measure against the actual jacket below.
        var contact=target;
        if(aim){
            float lateral=Vector3.Dot(right*side,target-model.position);
            target+=right*side*(Mathf.Clamp(lateral,0,.26f)-lateral);
        }
        if(aim)target+=u*.078f;
        var vector=target-origin;
        var forward=vector.sqrMagnitude>.0001f?vector.normalized:heading;
        var wrist=target-forward*.13f;
        Reach(arm,wrist,right*side*.64f-u*.85f-heading*.22f,w);
        var hand=_bones[arm+2];
        var normal=Vector3.ProjectOnPlane(u+right*side*.35f,forward);
        var orientation=Quaternion.LookRotation(forward,normal.sqrMagnitude>.00001f?normal.normalized:right);
        hand.rotation=Quaternion.Slerp(hand.rotation,orientation*_palmLocal[side>0?1:0],w);
        palm=hand.position+forward*.13f;
        blocked=Physics.Linecast(origin,palm,RunnerMotor.Ground)||Physics.Linecast(palm,contact,RunnerMotor.Ground);
        return Vector3.Distance(palm,contact);
    }
}

public sealed partial class RunnerMotor {
    internal bool HandFree=>!OnWall&&!vaulting&&!Low&&!Stunned;
    internal float ReachFor(RunnerMotor thief,Vector3 heading,int side,float weight,bool aim,out Vector3 palm,out bool blocked)
        =>_pose.ReachJacket(thief._pose,heading,side,weight,aim,out palm,out blocked);
}

public partial class ParkourLab {
    // C switches only the local rule. Existing LAN packets and host scoring remain unchanged.
    const float SweepStart=.115f,SweepEnd=.245f,RecoverTime=.40f,HandRange=1.35f;
    const float JacketRadius=.165f;
    bool _manual355,_swing,_strikeQueued;
    bool Hands=>_manual355&&_chase&&!_linked&&!_lobby;
    float _aimSide;
    float _age355,_cool355,_notice355,_aiWait,_palmGap;
    int _side355,_attempts355,_miss355,_dualSeed;
    string _reason355="";
    Vector3 _heading355,_hand355;
    bool _palmBlocked;
    void ClearHands(){
        _swing=_strikeQueued=false;
        _attempts355=_miss355=0;
        _stepBack355=_age355=_cool355=_notice355=_aiWait=0;
        _reason355="";_palmGap=99;_palmBlocked=false;
    }
    void SwitchHands(){
        if(!_chase||_linked||_lobby||_settings||_map)return;
        int role=_who;int course=_drill;bool yard=InYardChase;
        EndDrill();
        _manual355=!_manual355;
        if(course==4)StartEscape(role,_gapIndex,_level);
        else if(course==3)Start351(3,role);
        else if(_roofDrill)RoofDrill();
        else StartRound(role,_lane,_dualSeed,yard);
    }
    bool Front355(Vector3 facing,float range){
        var a=_players[0];var b=_players[1];
        Vector3 d=b.Position-a.Position;
        if(!_seen||Mathf.Abs(d.y)>=1.12f)return false;
        d.y=0;
        return d.sqrMagnitude<=range*range&&Vector3.Dot(facing,d)>.56f*d.magnitude;
    }
    Vector3 Heading355()=>Quaternion.Euler(0,_players[0].yaw,0)*Vector3.forward;
    // Freeze the very same scored pose. If no clear side view fits the alley, keep the player's camera.
    bool ContactView355(Vector3 a,Vector3 b){
        var d=b-a;d.y=0;
        var f=d.sqrMagnitude>.01f?d.normalized:Heading355();
        var mid=(a+b)*.5f+Vector3.up*.47f;
        var side=Vector3.Cross(Vector3.up,f)*(Hands?_side355:-1);
        for(int i=0;i<6;i++){
            var v=side*((i&1)==0?1:-1)+f*(i<2?-.34f:i<4?.14f:.55f);
            var eye=mid+v.normalized*2.93f+Vector3.up*1.47f;
            if(Physics.CheckSphere(eye,.25f,RunnerMotor.Ground)||
                Physics.Linecast(eye,a+Vector3.up*1.28f,RunnerMotor.Ground)||
                Physics.Linecast(eye,b+Vector3.up*1.25f,RunnerMotor.Ground)||
                Physics.Linecast(eye,Hands?_hand355:mid,RunnerMotor.Ground))continue;
            HideBody(-1);view.fieldOfView=61;
            view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(mid-eye));
            return true;
        }
        return false;
    }
    // Give the cue during approach so that a press now can reach the jacket in the active frames.
    // Score always tests the current position and never the prediction.
    bool CanReach355(){
        var a=_players[0];var b=_players[1];
        var d=b.Position-a.Position;d.y=0;
        float closing=Vector3.Dot(a.Velocity-b.Velocity,d.normalized);
        return a.HandFree&&Front355(Heading355(),HandRange+Mathf.Clamp(closing*.17f,0,.08f));
    }
    float _stepBack355;
    Vector3 _away355;
    void MakeSpace355(ref ChaseBrain.InputFrame move,float dt){
        var a=_players[0];var b=_players[1];
        if(!Hands||_who!=1||!_seen||!a.grounded||!a.HandFree||b.Speed>1.1f){_stepBack355=0;return;}
        // The runners ignore one another's capsules. After a miss the bot can end up
        // inside a stationary player at a wall. Walk back into the alley, then turn and try again.
        if(_near<.39f&&_stepBack355<=0&&!_swing){
            _away355=-Heading355();
            if(Physics.Raycast(a.Position+Vector3.up,_away355,.83f,RunnerMotor.Ground))
                _away355=Vector3.Cross(Vector3.up,_away355);
            _stepBack355=.22f;
        }
        if(_stepBack355<=0)return;
        _stepBack355-=dt;
        move=new ChaseBrain.InputFrame{d=_away355};
    }
    void QueueHand(){
        if(!Hands||_over||_who!=0||_swing||_cool355>0||_settings||_map)return;
        if(!_players[0].HandFree){_notice355=.3f;_reason355="동작 중";return;}
        _strikeQueued=true;
    }
    void Windup355(float dt){
        if(!Hands)return;
        _cool355=Mathf.Max(0,_cool355-dt);_notice355=Mathf.Max(0,_notice355-dt);
        if(_swing||_cool355>0)return;
        var a=_players[0];
        var heading=Heading355();
        if(_who==1){
            // The opponent uses only visible positions. It commits to the same windup and recovery.
            _aiWait=_stepBack355<=0&&a.HandFree&&Front355(heading,1.42f)?_aiWait+dt:0;
            if(_aiWait<.08f)return;
        }else if(!_strikeQueued)return;
        _strikeQueued=false;_aiWait=0;
        if(!a.HandFree)return;
        _heading355=heading;
        _side355=Vector3.Dot(Vector3.Cross(Vector3.up,heading),_players[1].Position-a.Position)<.01f?-1:1;
        _aimSide=Mathf.Clamp(Vector3.Dot(Vector3.Cross(Vector3.up,heading),_players[1].Position-a.Position),-.25f,.25f);
        _attempts355++;_age355=_notice355=0;_swing=true;_reason355="";
    }
    bool ResolveHand(float dt,bool inRange){
        if(!_swing&&(_cool355<=.19f||_attempts355==0))return false;
        var a=_players[0];var b=_players[1];
        float before=_age355;_age355+=dt;
        bool facing=Front355(_heading355,HandRange+.24f)&&Vector3.Dot(_heading355,Heading355())>.4f;
        // Commit on press. A cut across the alley can take the runner beyond the hand.
        float offset=Vector3.Dot(Vector3.Cross(Vector3.up,_heading355),b.Position-a.Position);
        facing&=Mathf.Abs(offset-_aimSide)<=.33f;
        bool live=_swing&&_age355+.0001f>=SweepStart&&before<SweepEnd;
        float w=_swing?Mathf.SmoothStep(0,1,_age355/SweepStart):Mathf.SmoothStep(0,1,(_cool355-.19f)/.21f);
        if(a.HandFree)_palmGap=a.ReachFor(b,_heading355,_side355,w,facing,out _hand355,out _palmBlocked);
        if(!_swing)return false;
        if(live&&a.HandFree&&inRange&&facing&&!_palmBlocked&&_palmGap<=JacketRadius){
            _swing=false;_reason355="옷깃 접촉";return true;
        }
        if(_age355>=SweepEnd||!a.HandFree){
            _reason355=!a.HandFree?"동작 전환":!_seen?"가려짐":Mathf.Abs(a.Position.y-b.Position.y)>=1.12f?"높이 차이":
                FlatGap(a,b)>HandRange?"거리 부족":!facing?"방향 이탈":_palmBlocked?"장애물":"손끝 빗나감";
            _miss355++;_swing=false;_cool355=RecoverTime;_notice355=.65f;
        }
        return false;
    }
}