using UnityEngine;

public sealed partial class RunnerMotor
{
    float _lowTime,_lowSpan,_cool,_buffer,_heavy;
    bool _roll;
    public const float StunSpan=.26f;
    public const float HardDrop=3.60f;
    public float StunLeft=>Mathf.Max(0,_heavy);
    public bool Stunned=>_heavy>0;
    // A low ledge or a normal jump never asks for a roll. Check the landing surface
    // instead of using the jump apex as the fall height.
    public bool RollWindow {
        get {
            if(grounded||Low||OnWall||vaulting||_vertical> -7f||Position.y>_anchorY-1.12f)return false;
            float d=Mathf.Clamp(-_vertical*.29f+.34f,2.45f,4.6f);
            Vector3 aim=Position+Vector3.up*.12f;
            if(!Physics.Raycast(aim,Vector3.down,out var land,d,Ground))return false;
            float t=(Mathf.Sqrt(_vertical*_vertical+2*Gravity*Mathf.Max(0,land.distance-.12f))+_vertical)/Gravity;
            if(Physics.Raycast(aim+_velocity*t,Vector3.down,out var next,d,Ground))land=next;
            return _anchorY-land.point.y>=HardDrop;
        }
    }
    public bool Bumped=>_gateNotice>0;
    float _gateNotice;
    Collider _gate;
    Collider[] _awnings;
    bool _gateOpen;
    public void SetContacts(Collider gate,params Collider[] awnings){_gate=gate;_awnings=awnings;}
    void PermitSlide(bool allow){
        if(_gateOpen==allow||_gate==null)return;
        Physics.IgnoreCollision(_body,_gate,allow);_gateOpen=allow;
    }
    // Open only this runner's collision pair when the shoulders are down.
    // A late or expiring slide hits the sill, even with forward held.
    void SlideGate(){
        if(_gate==null)return;
        Bounds b=_gate.bounds;
        var p=Position;
        float near=Mathf.Max(b.min.z-p.z,p.z-b.max.z);
        if(near>1.1f||p.x<b.min.x-Radius||p.x>b.max.x+Radius||p.y>1.2f){PermitSlide(false);return;}
        if(_gateOpen)return;
        float speed=Mathf.Abs(_velocity.z);
        if(_roll||speed<2.8f||_lowSpan-_lowTime<.095f||near<=Radius+.018f||
           (b.center.z-p.z)*_velocity.z<=0||Mathf.Abs(p.x-b.center.x)>b.extents.x-Radius)return;
        float crossing=(near+b.size.z+Radius+.07f)/speed;
        if(crossing*1.09f+.025f<_lowTime-_lowSpan*.31f)PermitSlide(true);
    }
    void GateContact(CollisionFlags flags){
        if(_gate==null||_gateOpen||(flags&CollisionFlags.Sides)==0)return;
        var b=_gate.bounds;var p=Position;
        if(p.y>1.23f||p.x<b.min.x||p.x>b.max.x||
           Mathf.Abs(p.z-b.center.z)>b.extents.z+Radius+.06f)return;
        _gateNotice=.82f;
        _velocity.z=0;_vaultPress=0;
        if(Low){_lowTime=0;ResizeBody(FullHeight);_cool=.36f;}
    }

    Vector3 _sideNormal,_priorFace;
    int _spring;
    public int slides,rolls,shifts;
    public float SlideSpan=>_bird?.79f:.87f;
    public float SlideMetres {get;private set;}
    public bool Low=>_lowTime>0;
    public bool Rolling=>Low&&_roll;
    public float LowT=>Low?Mathf.Clamp01(1-_lowTime/_lowSpan):0;
    public float FullHeight=>_bird?1.68f:1.805f;
    void ResizeBody(float height){
        _body.height=height;_body.center=Vector3.up*(height*.5f);
    }
    void ResetTricks(){
        _lowTime=_lowSpan=_cool=_buffer=_heavy=_ticAge=0;
        ClearTic();SlideMetres=0;_gateNotice=0;_roll=false;_spring=slides=rolls=shifts=0;
        _priorFace=Vector3.zero;ResizeBody(FullHeight);
    }
    void Duck(bool roll,Vector3 axis){
        _roll=roll;_lowTime=_lowSpan=roll?.46f:SlideSpan;
        _jumpPress=_vaultPress=_buffer=_boost=0;
        _ticAge=0;_cool=roll?.95f:_bird?.94f:1.06f;_stopping=_turning=_hard=false;
        ResizeBody(roll?1.08f:.91f);
        if(roll)rolls++;else{slides++;SlideMetres=0;}
        _velocity=axis*(roll?Mathf.Max(RunSpeed*.75f,Speed):Mathf.Max(Speed,RunSpeed)*(_bird?1.095f:1.08f));
        Feedback(roll?"낙법":"슬라이딩",_lowTime);
    }
    void LowStep(Vector3 input,float dt){
        _lowTime-=dt;
        SlideGate();
        var dir=input.sqrMagnitude>.02f?input.normalized:Vector3.zero;
        if(_lowTime<=0){
            var u=Vector3.up;
            if(!Physics.CheckCapsule(Position+u*(Radius+.055f),Position+u*(FullHeight-Radius),Radius-.01f,Ground)){
                PermitSlide(false);ResizeBody(FullHeight);_lowTime=0;_grace=.08f;return;
            }
            _lowTime=.08f;_roll=false;_velocity=dir*2.7f;
        }
        if(dir!=Vector3.zero && Speed>.05f)
            _velocity=Vector3.RotateTowards(_velocity,dir*Speed,dt*(_bird?2.38f:1.68f),0);
        if(Speed>.1f)yaw=Mathf.Atan2(_velocity.x,_velocity.z)*Mathf.Rad2Deg;
        _velocity*=Mathf.Exp(-dt*(_roll?.11f:.63f));
        _vertical=grounded?-2.2f:_vertical-Gravity*dt;
        var start=Position;
        var flags=_body.Move((_velocity+Vector3.up*_vertical)*dt);
        if(!_roll)SlideMetres+=Vector3.ProjectOnPlane(Position-start,Vector3.up).magnitude;
        GateContact(flags);
        grounded=(flags&CollisionFlags.Below)!=0;
        if(grounded)_vertical=0;
    }
    void TouchDown(float impact){
        if(impact<10.8f||_anchorY-Position.y<HardDrop)return;
        if(_buffer>0)Duck(true,Speed>.1f?_velocity.normalized:Quaternion.Euler(0,yaw,0)*Vector3.forward);
        else{
            _velocity*=.58f;_heavy=StunSpan;
            _boost=_buffer=0;chain=0;_hard=_turning=_stopping=false;
            Feedback("높은 곳에서 착지",StunSpan);
        }
    }
    void Shimmy(float side,float dt){
        var along=Vector3.Cross(Vector3.up,_toward)*side;
        Vector3 step=along*(dt*1.96f),next=_lip+step;
        if(!Physics.Raycast(next+along*.35f+Vector3.up*.16f+_toward*.13f,Vector3.down,out var h,.25f,Ground)||
           Mathf.Abs(h.point.y-next.y)>.045f || !Clear(_stand+step))return;
        _lip+=step;_stand+=step;_hang+=step;shifts++;
    }
}
