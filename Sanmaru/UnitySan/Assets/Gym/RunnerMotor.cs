using System;
using UnityEngine;

[Serializable]
public class Tuning
{
    public float speed, height, acceleration, brake, air, turn, wall=2.55f;
    public static Tuning Preset(int who)
    {
        return who==0 ?
            new Tuning{ speed=6.6f,height=1.15f,acceleration=20,brake=25,air=.44f,turn=510 } :
            new Tuning{ speed=6.1f,height=1.37f,acceleration=28,brake=32,air=.56f,turn=710 };
    }
    public static Tuning Sport(int who) => who==0 ?
        new Tuning{speed=7.3f,height=1.74f,acceleration=20,brake=21,air=.32f,turn=505} :
        new Tuning{speed=6.9f,height=2,acceleration=28,brake=34,air=.78f,turn=750,wall=3.5f};
    public Tuning Copy() => (Tuning)MemberwiseClone();
    public void Clamp()
    {
        wall=Mathf.Clamp(wall,1.5f,3.8f);speed=Mathf.Clamp(speed,3,11);height=Mathf.Clamp(height,.4f,2.6f);
        acceleration=Mathf.Clamp(acceleration,6,48);brake=Mathf.Clamp(brake,7,52);
        air=Mathf.Clamp01(air);turn=Mathf.Clamp(turn,180,1080);
    }
    public float FlatRange => speed*2*Mathf.Sqrt(2*height/RunnerMotor.Gravity);
}

public sealed partial class RunnerMotor
{
    public const int Ground=1<<8;
    public const float Gravity=19.62f;
    const float Radius=.265f;
    readonly CharacterController _body;
    readonly RunnerPose _pose;
    Vector3 _velocity,_takeoff,_release;
    float _vertical,_grace,_jumpPress,_vaultPress,_peak,_vaultTime,_flightDuration,_time;
    bool _stopping, _inJump, _timing, _recorded;
    float _startLine;
    public Tuning tuning;
    public bool playerSteering;
    Vector3 _lastWish;
    public bool grounded, vaulting, equalLaunch;
    public float RunSpeed=>equalLaunch?6.6f:tuning.speed;
    public float JumpHeight=>equalLaunch?1.74f:tuning.height;
    public float RunAccel=>equalLaunch?24f:tuning.acceleration;
    public float brakeDistance, brakeTime, drift, retention, cutAngle, airSide, airLength;
    public bool hardStop, hasStop, hasTurn, hasAir;
    public bool Braking=>_hard;
    public bool Stopping=>_stopping;
    public Vector3 stopStart,stopEnd,turnStart,turnEnd,jumpStart,jumpEnd;
    public int completedStops,completedTurns;
    bool _hard,_turning;
    float _stopTime,_turnSpeed,_turnFloor,_turnAge,_plant,_lean;
    Vector3 _turnDir,_flightDir;
    public bool Cornering=>_turning;
    public bool Jumping=>_inJump;
    public float SteeringOffset=>Vector3.Dot(Position-_takeoff,Vector3.Cross(Vector3.up,_flightDir));
    public float yaw, lastHeight,lastDistance,lastStop, time20, peakSpeed;
    public int jumps,vaults;
    public float Speed=>_velocity.magnitude;
    public Vector3 Position=>_body.transform.position;
    public float Elapsed=>_time;
    public Transform Model=>_pose.model;
    public float AirSpeed=>_vertical;
    public bool Timed=>_timing;
    public float Travel=>Position.z-_startLine;

    public RunnerMotor(Transform skin,int who,Tuning initial)
    {
        tuning=initial;_bird=who==1;
        var go=new GameObject(who==0?"Tiger controller":"Magpie controller");
        go.layer=2;
        _body=go.AddComponent<CharacterController>();
        _body.height=who==0?1.805f:1.68f;
        _body.radius=Radius;
        _body.center=Vector3.up*(_body.height*.5f);
        _body.skinWidth=.017f;
        _body.minMoveDistance=0;
        _body.slopeLimit=46;
        _body.stepOffset=.248f;
        _body.enableOverlapRecovery=true;
        _pose=new RunnerPose(skin,who==1);
    }
    public void Ignore(RunnerMotor other) => Physics.IgnoreCollision(_body,other._body,true);
    public void ResetAt(Vector3 origin)
    {
        PermitSlide(false);_body.enabled=false;ResetTricks();
        _body.transform.position=origin+Vector3.up*.018f;
        _body.enabled=true;
        _velocity=Vector3.zero;
        _body.Move(Vector3.down*.075f);
        _vertical=0;_grace=.10f;_jumpPress=_vaultPress=_time=_vaultTime=_peak=0;
        _stopping=_inJump=vaulting=_timing=_recorded=false;
        lastStop=lastHeight=lastDistance=time20=peakSpeed=0;
        yaw=0;grounded=_body.isGrounded;
        clean=chain=jumps=vaults=0;_boost=feedback=turnOut=lastVault=0;_onBeat=false;
        _hard=_turning=hasStop=hasTurn=hasAir=hardStop=false;
        brakeDistance=brakeTime=drift=retention=cutAngle=airSide=airLength=0;
        _plant=_lean=_turnAge=_stopTime=0;completedStops=completedTurns=0;
        _startLine=origin.z;
        _state=0;_spentWall=_waitRelease=false;_lastWish=Vector3.zero;climbs=kicks=0;_anchorY=origin.y;_kickLock=0;wallNotice=0;_pose.Reset();
        Draw(0);
    }
    readonly bool _bird;
    Vector3 _front,_side,_grip,_land;
    float _inset,_outset,_depth,_deckY,_exit,_steer,_boost,_entry,_inputDistance;
    bool _onBeat;
    public int clean,chain;
    public float lastVault,feedback,turnOut;
    public bool OnBeat=>_onBeat;
    public Vector3 Velocity=>_velocity;
    public Vector3 Grip=>_grip;
    public float Phase=>vaulting ? Mathf.Clamp01(_vaultTime/_flightDuration) : 0;
    public float HandError=>_pose.HandError;
    public float ViewHeight=>vaulting?Mathf.Lerp(Position.y,_takeoff.y,.59f):Position.y;
    public bool Ready=>Probe(Quaternion.Euler(0,yaw,0)*Vector3.forward,false);
    public bool InRhythm=>Speed>RunSpeed*.72f && _inputDistance>=.48f && _inputDistance<=1.13f;
    bool Clear(Vector3 feet)
    {
        return !Physics.CheckCapsule(feet+Vector3.up*(Radius+.045f),
            feet+Vector3.up*(_body.height-Radius),Radius-.005f,Ground);
    }
    bool Probe(Vector3 f,bool begin)
    {
        if(!grounded || !Physics.Raycast(Position+Vector3.up*.36f,f,out var hit,1.55f,Ground))return false;
        float incidence=-Vector3.Dot(hit.normal,f);
        if(incidence<.78f || hit.distance<.21f)return false;
        Vector3 up=Vector3.up;
        var ledge=hit.point+f*.08f;
        ledge.y=Position.y+1.58f;
        if(!Physics.Raycast(ledge,-up,out var top,1.4f,Ground) || top.normal.y<.94f || top.collider!=hit.collider)return false;
        float dy=top.point.y-Position.y;
        if(dy<.40f || dy>1.36f)return false;
        Vector3 edge=top.point-f*.08f;
        if(!Physics.Raycast(edge+f*1.14f-up*.09f,-f,out var far,1.13f,Ground) || far.collider!=hit.collider)return false;
        float width=1.14f-far.distance;
        if(width<.18f || width>.89f)return false;
        var side=Vector3.Cross(up,f);
        var palm=edge+f*(width*.50f);
        for(int k=-1;k<=1;k+=2)
            if(!Physics.Raycast(palm+side*(k*.32f)+up*.16f,-up,out var hand,.2f,Ground) || hand.collider!=hit.collider)return false;
        float approach=hit.distance;
        float exit=approach+width;
        _inputDistance=approach;
        bool timed=InRhythm;
        float duration=(timed?(_bird?.415f:.445f):.635f)+(dy-.65f)*.10f+(.08f*(approach-.72f));
        float length=exit+1.12f;
        if(timed)length=Mathf.Clamp(duration*Speed,length,exit+1.72f);
        var target=Position+f*length;
        if(!Physics.Raycast(target+up*.42f,-up,out var ground,.98f,Ground)||ground.normal.y<.9f)return false;
        if(!Clear(ground.point)||!Clear(palm+up*.1f))return false;
        if(!begin)return true;
        _onBeat=timed;
        _front=f;_side=side;_deckY=palm.y;_grip=palm;
        _inset=Mathf.Max(0,approach-.324f/incidence);
        _outset=exit+.324f/incidence;_depth=length;
        _takeoff=Position;_land=ground.point;_land.y+=.017f;
        _steer=0;_exit=0;_entry=Speed;
        _flightDuration=duration;
        // Check the whole swept route, including the descent beyond the lip.
        for(int i=0;i<=14;i++)if(!Clear(Plan(i/14f)))return false;
        yaw=Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg;
        _vertical=_grace=_vaultTime=_vaultPress=_jumpPress=_boost=0;
        grounded=false;vaulting=true;_inJump=false;_stopping=false;
        return true;
    }
    static float Ease(float v)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(v));
    Vector3 Plan(float t)
    {
        float along=t<.285f?_inset*(t/.285f):t<.685f?
            Mathf.Lerp(_inset,_outset,(t-.285f)/.40f):Mathf.Lerp(_outset,_depth,(t-.685f)/.315f);
        float lateral=_exit*Ease((t-.675f)/.325f);
        Vector3 p=_takeoff+_front*along+_side*lateral;
        p.y=Mathf.Lerp(_takeoff.y,_deckY+.075f,Ease(t/.285f));
        p.y=Mathf.Lerp(p.y,_land.y,Ease((t-.685f)/.315f));
        return p;
    }
    void Traverse(Vector3 input,float dt)
    {
        _vaultTime+=dt;
        float t=Phase;
        if(_bird && t<.64f && Mathf.Abs(Vector3.Dot(input,_side))>.42f)
            _steer=Mathf.Sign(Vector3.Dot(input,_side));
        if(t>=.64f && _steer!=0)
        {
            _exit=_steer*(_onBeat?.65f:.36f);
            var end=Plan(1);
            if(!Clear(end) || !Clear(Plan(.81f)) ||
                !Physics.Raycast(end+Vector3.up*.13f,Vector3.down,out var floor,.23f,Ground) || floor.normal.y<.9f)
                _exit=0;
            _steer=0;
        }
        Vector3 next=Plan(t);
        _body.stepOffset=0;
        _body.Move(next-Position);
        if((Position-next).sqrMagnitude>.026f)
        {
            vaulting=false;grounded=_body.isGrounded;_velocity=Vector3.zero;
            _vertical=0;chain=0;return;
        }
        if(t<1)return;
        _body.Move(Vector3.down*.07f);
        grounded=_body.isGrounded;vaulting=false;
        _vertical=0;
        if(!grounded){_velocity=Vector3.zero;chain=0;return;}
        vaults++;lastVault=_flightDuration;feedback=1.25f;
        if(_onBeat){clean++;chain++;}else chain=0;
        float carry=_onBeat?Mathf.Min(_entry,RunSpeed):Mathf.Clamp(_entry*.66f,1.8f,RunSpeed);
        turnOut=Mathf.Atan2(_exit,.91f)*Mathf.Rad2Deg;
        yaw+=turnOut;
        _velocity=Quaternion.Euler(0,turnOut,0)*_front*carry;
        if(_onBeat && !_bird)_boost=.32f;
    }
    public bool Driving=>_boost>0;

    void BeginStop(bool hard)
    {
        _release=stopStart=Position;
        _stopTime=0;_stopping=true;hardStop=hard;hasStop=false;
        _turning=false;_boost=0;
        if(hard){_hard=true;_plant=1;_jumpPress=_vaultPress=0;}
    }
    void SteerGround(Vector3 dir,float goal,float dt)
    {
        float v=Speed;
        if(v<.12f){_velocity=Vector3.MoveTowards(_velocity,dir*goal,RunAccel*dt);return;}
        float angle=Vector3.Angle(_velocity,dir);
        if(!_turning && v>RunSpeed*.42f && angle>=28){
            _turning=true;hasTurn=false;_turnAge=0;
            turnStart=Position;_turnDir=_velocity/v;
            _turnFloor=_turnSpeed=v;cutAngle=angle;drift=0;
        }
        if(angle>=144){
            if(playerSteering){_velocity=Vector3.MoveTowards(_velocity,dir*goal,dt*tuning.brake*3.2f);return;}
            // Reverse by planting the feet, never spin 180 degrees at full speed.
            _velocity=Vector3.MoveTowards(_velocity,Vector3.zero,tuning.brake*1.14f*dt);
            return;
        }
        float grip=playerSteering?Mathf.Lerp(1.48f,1.30f,Mathf.Clamp01(v/RunSpeed)):Mathf.Lerp(1.06f,.68f,Mathf.Clamp01(v/RunSpeed));
        float rotation=Mathf.Min(angle,tuning.turn*grip*dt);
        float sign=Mathf.Sign(Vector3.Cross(_velocity,dir).y);
        Vector3 heading=angle<=rotation+.001f ? dir : Quaternion.Euler(0,rotation*sign,0)*(_velocity/v);
        // Lateral load rises on a tight cut. Spread the loss over the turn.
        float loss=rotation/90f*Mathf.Lerp(.085f,.46f,Mathf.InverseLerp(0,101,angle));
        float speed=v*Mathf.Exp(-loss*(_bird?.71f:1.16f));
        if(angle<4 || v<goal*.56f || v>goal)speed=Mathf.MoveTowards(speed,goal,RunAccel*dt);
        _velocity=heading*speed;
    }
    void AdjustAir(Vector3 dir,float limit,float dt)
    {
        // Only steering input changes horizontal momentum; never alter vertical flight.
        float control=tuning.air;
        if(control<=0)return;
        float v=Speed;
        if(v<.1f || Vector3.Dot(_velocity.normalized,dir)<-.81f){
            _velocity=Vector3.MoveTowards(_velocity,dir*limit,RunAccel*control*dt);
            return;
        }
        float cap=control*(100+control*185)*Mathf.Deg2Rad;
        Vector3 aim=Vector3.RotateTowards(_velocity.normalized,dir,cap*dt,0);
        _velocity=aim*Mathf.MoveTowards(v,limit,RunAccel*control*dt);
    }
    void MeasureTurn(float dt,bool pressed)
    {
        if(!_turning)return;
        if(!pressed||!grounded){_turning=false;return;}
        _turnAge+=dt;
        drift=Mathf.Max(drift,Vector3.Dot(Position-turnStart,_turnDir));
        _turnFloor=Mathf.Min(_turnFloor,Speed);
        retention=Mathf.Min(1,_turnFloor/_turnSpeed);
        if(Speed<.15f || _turnAge>=1.1f || Vector3.Angle(_velocity,_turnDir)>=cutAngle-2f){
            _turning=false;hasTurn=true;turnEnd=Position;completedTurns++;
        }
    }
    public void Move(Vector3 input,bool fast,bool jump,bool vault,float dt,bool brakeHeld=false,bool hold=false)
    {
        feedback=Mathf.Max(0,feedback-dt);_boost=Mathf.Max(0,_boost-dt);
        _plant=Mathf.MoveTowards(_plant,0,dt*3.7f);
        _lean=Mathf.MoveTowards(_lean,0,dt*5);
        _buffer-=dt;_cool-=dt;_gateNotice-=dt;
        if(Stunned)_heavy=jump||vault||!grounded?0:Mathf.Max(0,_heavy-dt);
        if(_exitAge>0)_exitAge+=dt;
        if(grounded)ResetFooting();
        if(vault&&!grounded)_buffer=.29f;
        if(Low){LowStep(input,dt);Clock(true,dt);return;}
        if(!hold)_waitRelease=false;
        if(OnWall&&vault&&_state!=3){ReleaseWall(0,false);_velocity=-_toward*3.3f;_waitRelease=true;_buffer=0;Feedback("방향 속이기");return;}
        if(vaulting){Traverse(input,dt);Clock(input.sqrMagnitude>.01f,dt);return;}
        wallNotice-=dt;
        if(_state!=0){WallStep(input,hold,jump,dt);Clock(true,dt);return;}
        if(grounded){_spentWall=false;_anchorY=Position.y;_kickLock=0;}
        if(_kickLock>0){_kickLock-=dt;input=Vector3.zero;}
        if(brakeHeld && grounded && !_hard && Speed>.18f)BeginStop(true);
        bool blocking=grounded && (_hard||brakeHeld);
        if(blocking){input=Vector3.zero;jump=vault=false;_jumpPress=_vaultPress=0;}
        if(jump)_jumpPress=.145f;
        if(vault)_vaultPress=.17f;
        input=Vector3.ClampMagnitude(input,1);
        bool pressed=input.sqrMagnitude>.01f;
        if(grounded)_grace=.098f;
        Vector3 forward=pressed?input.normalized:Quaternion.Euler(0,yaw,0)*Vector3.forward;
        // A simultaneous cut on F steers the landing, not the approach.
        Vector3 approach=_bird && vault && Speed>RunSpeed*.65f && Vector3.Dot(_velocity.normalized,forward)>.55f
            ?_velocity.normalized:forward;
        if(pressed)
        {
            float target=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
            yaw=Mathf.MoveTowardsAngle(yaw,target,tuning.turn*dt);
        }
        if(!fast || !pressed || Vector3.Dot(forward,_front)<.85f)_boost=0;
        float goal=RunSpeed*(fast?1:.64f)+.9f*Mathf.Clamp01(_boost*5);
        if(Stunned)goal*=1-.42f*(_heavy/StunSpan);
        if(playerSteering && pressed && (grounded||(_grace>0&&!_inJump)) && Speed>.12f &&
            Vector3.Dot(_lastWish,forward)<.94f && Vector3.Dot(_velocity.normalized,forward)>-.77f){
            // Give a single key change a visible first frame, then retain the normal arc.
            _velocity=Vector3.RotateTowards(_velocity,forward*Speed,Mathf.Min(.25f,Vector3.Angle(_velocity,forward)*.005f),0);
        }
        _lastWish=pressed?forward:Vector3.zero;
        if(!grounded && !(playerSteering&&_grace>0&&!_inJump&&pressed)){
            if(pressed){if(_exitAge>0&&_exitAge<.34f)Redirect(forward,dt);else if(!Ticking||_ticAge>PushTime)AdjustAir(forward,goal,dt);}
        }else if(pressed){
            _stopping=false;
            float bank=Mathf.Clamp(Vector3.Cross(_velocity,forward).y/RunSpeed,-1,1);
            _lean=Mathf.Lerp(_lean,bank,1-Mathf.Exp(-dt*23));
            SteerGround(forward,goal,dt);
        }else{
            if(!_stopping && Speed>.18f)BeginStop(false);
            float power=tuning.brake*(_hard?(_bird?2.54f:1.88f):1f);
            _velocity=Vector3.MoveTowards(_velocity,Vector3.zero,power*dt);
        }
        if(!_inJump && _vaultPress>0 && Probe(approach,true))
        {
            Traverse(input,dt);Clock(pressed,dt);return;
        }
        if(vault&&grounded&&pressed&&Speed>=3.05f&&_cool<=0&&!jump){
            Duck(false,forward);LowStep(input,dt);Clock(true,dt);return;
        }
        if(!_inJump && _jumpPress>0 && _grace>0){
            // Take off from the planted foot when movement and jump arrive together.
            if(pressed && Speed<1.6f && Vector3.Dot(forward,_velocity)>-.2f)
                _velocity=forward*Mathf.Min(3.75f,goal*.62f);
            BeginFlight(JumpHeight);
        }
        StepFromWall(pressed?forward:Vector3.zero,hold,dt);
        bool coasting=!pressed&&_inJump&&Speed>1f;
        if(!_spentWall&&(!Ticking||_ticAge>.39f)&&
           (((pressed||coasting)&&CatchDrop(coasting?_velocity.normalized:forward,hold))||
            (hold&&pressed&&(_inJump||grounded)&&CatchFace(forward)))){
            WallStep(input,hold,false,dt);Clock(true,dt);return;
        }
        _jumpPress-=dt;_vaultPress-=dt;_grace-=dt;
        Vector3 before=Position;
        float rise;
        if(grounded){_vertical=0;rise=-.036f;}
        else {rise=(_vertical-Gravity*dt*.5f)*dt;_vertical-=Gravity*dt;}
        _body.stepOffset=grounded ? .248f : 0;
        float impact=-_vertical;
        var flags=_body.Move(_velocity*dt+Vector3.up*rise);
        GateContact(flags);
        if((flags&CollisionFlags.Above)!=0)_vertical=Mathf.Min(0,_vertical);
        grounded=(flags&CollisionFlags.Below)!=0 && _vertical<=0;
        if(!grounded && !_inJump && _vertical<=0 && rise<0)
        {
            // Small step-down snap. Keep full drops ballistic.
            if(_grace>.08f && Physics.Raycast(Position+Vector3.up*.045f,Vector3.down,out var floor,.295f,Ground))
            {
                _body.Move(Vector3.down*(floor.distance+.015f));grounded=_body.isGrounded;
            }
        }
        var actual=Position-before;actual.y=0;
        if(!vaulting && (flags&CollisionFlags.Sides)!=0 && actual.sqrMagnitude<.60f*_velocity.sqrMagnitude*dt*dt)
            _velocity=Vector3.ClampMagnitude(actual/dt,Speed);
        if(_inJump)
        {
            _peak=Mathf.Max(_peak,Position.y-_takeoff.y);
            if(grounded)
            {
                lastHeight=_peak;
                var delta=Position-_takeoff;delta.y=0;
                lastDistance=delta.magnitude;jumps++;
                airSide=SteeringOffset;airLength=Vector3.Dot(delta,_flightDir);
                hasAir=true;jumpEnd=Position;
                vaulting=false;_inJump=false;_vertical=0;
            }
        }
        if(grounded){ResetFooting();TouchDown(impact);}
        MeasureTurn(dt,pressed);
        if(_stopping)_stopTime+=dt;
        if(_stopping && Speed<.04f)
        {
            var d=Position-_release;d.y=0;lastStop=brakeDistance=d.magnitude;_stopping=false;
            stopEnd=Position;brakeTime=_stopTime;_hard=false;hasStop=true;completedStops++;
        }
        Clock(pressed,dt);
    }
    void Clock(bool pressed,float dt)
    {
        if(!_recorded && pressed) _timing=true;
        if(_timing)
        {
            _time+=dt;
            if(Position.z>=44 && Position.y>5.94f){ time20=_time;_timing=false;_recorded=true; }
        }
        peakSpeed=Mathf.Max(peakSpeed,Speed);
    }
    void BeginFlight(float height)
    {
        _grace=_vaultPress=_jumpPress=_vaultTime=_peak=0;
        _vertical=Mathf.Sqrt(2*Gravity*height);
        jumpStart=_takeoff=Position;grounded=false;chain=0;hasAir=false;
        _flightDir=Speed>.30f?_velocity.normalized:Quaternion.Euler(0,yaw,0)*Vector3.forward;
        _turning=false;_hard=false;
        _inJump=true;_stopping=false;
    }
    public void Draw(float dt)
    {
        float phase=vaulting?Mathf.Clamp01(_vaultTime/_flightDuration):0;
        _pose.Render(Position,yaw,Speed,grounded,_vertical,phase,dt,_grip,_takeoff,_land,_exit,_plant,_lean);
        if(Stunned)_pose.Stagger(Position,1-StunLeft/StunSpan);
        if(Low)_pose.LowPose(Position,LowT,_roll);
        if(Ticking)_pose.TicTac(Position,_sideNormal,_ticAge,_plantPoint);
        if(_state!=0)_pose.Wall(_lip,_wallAge,_state==3?Mathf.Clamp01(_stageAge/.32f):0,Hanging,dt,_gripRise);
    }
}
