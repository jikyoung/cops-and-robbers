using UnityEngine;

public sealed partial class RunnerMotor
{
    // One impulse per takeoff. The counter also guards the existing ledge kick.
    public int WallLimit=>_bird?3:2;
    public int ticCount {get;private set;}
    public bool Ticking=>_ticAge>0;
    public float TicAge=>_ticAge;
    public Vector3 PlantPoint=>_plantPoint;
    public Vector3 PlantNormal=>_sideNormal;
    public const float PushTime=.14f;
    float _ticAge,_jumpHeld,_entryPace,_exitAge;
    Vector3 _tangent,_plantPoint;
    bool _ticUsed,_canAim;
    void ClearTic(){
        _ticAge=_jumpHeld=_entryPace=_exitAge=0;
        ticCount=0;CleanKick=false;_canAim=_ticUsed=false;
        _tangent=_sideNormal=_plantPoint=Vector3.zero;
    }
    void ResetFooting(){
        _spring=0;_priorFace=Vector3.zero;
        _ticAge=_jumpHeld=_exitAge=0;_canAim=_ticUsed=false;
    }
    bool FindStep(Vector3 forward){
        Vector3 s=Vector3.Cross(Vector3.up,forward);
        float shortest=1.04f;
        Vector3 along=default,normal=default,point=default;
        for(int sign=-1;sign<=1;sign+=2){
            var from=Position+Vector3.up*.2f;
            if(!Physics.Raycast(from,s*sign,out var hit,1.48f,Ground))continue;
            float approach=Vector3.Dot(hit.normal,forward);
            float dist=Vector3.Dot(Position-hit.point,hit.normal);
            if(Mathf.Abs(hit.normal.y)>.055f||approach>.23f||approach<-.64f||
               dist>=shortest||dist<.21f||hit.collider.bounds.size.y<1.7f||
               hit.collider.bounds.max.y<Position.y+.78f)continue;
            var dir=Vector3.ProjectOnPlane(forward,hit.normal).normalized;
            float stepForward=Mathf.Min(RunSpeed*1.06f,Speed)*PushTime+.04f;
            Vector3 probe=Position+dir*(stepForward-.06f)+Vector3.up*(_bird?.76f:.71f);
            if(!Physics.Raycast(probe,-hit.normal,out var ahead,1.18f,Ground)||
                Vector3.Dot(ahead.normal,hit.normal)<.96f)continue;
            if(Physics.Raycast(Position+Vector3.up*.52f,dir,stepForward+.48f,Ground))continue;
            shortest=dist;along=dir;normal=hit.normal;point=ahead.point;
        }
        if(shortest>=1.04f)return false;
        _sideNormal=normal;_tangent=along;_plantPoint=point;
        _entryPace=Mathf.Clamp(Speed,3.25f,RunSpeed*1.06f);
        _vertical=Mathf.Min(_vertical,_bird?2.35f:1.92f);
        _jumpPress=0;CleanKick=false;_ticUsed=true;_ticAge=.00001f;
        return true;
    }
    void StepFromWall(Vector3 wish,bool hold,float dt){
        if(grounded||OnWall||_kickLock>0||!_inJump){_ticAge=0;return;}
        if(!Ticking){
            if(!hold||wish.sqrMagnitude<.1f||_spring>0||_ticUsed||_jumpHeld<0){
                _jumpHeld=-1;return;
            }
            _jumpHeld+=dt;
            if(_jumpHeld<.075f||_jumpHeld>.27f||Speed<3.25f||_vertical<1.6f||!FindStep(wish))return;
        }
        PressAway(wish,dt);
        float prev=_ticAge;
        _ticAge+=dt;
        if(prev<PushTime && _ticAge>=PushTime){
            float bias=Vector3.Dot(wish,_sideNormal);
            _canAim=bias<.5f;
            float outward=(_bird?4.15f:4.85f)+Mathf.Clamp(bias,-.62f,1)*(_bird?2.05f:1.55f);
            float along=_entryPace*Mathf.Lerp(.88f,.42f,Mathf.Max(0,bias));
            if(Vector3.Dot(wish,_tangent)<-.38f)along=-_entryPace*(_bird?.74f:.52f);
            _velocity=_tangent*along+_sideNormal*outward;
            _vertical=_bird?4.58f:4.25f;
            _exitAge=.001f;_jumpPress=0;_priorFace=-_sideNormal;_spring++;kicks++;ticCount++;
            Feedback("틱택",.5f);RewardCut(bias);
        }else if(_ticAge<PushTime){
            float gap=Vector3.Dot(Position-_plantPoint,_sideNormal);
            float approach=Mathf.Clamp((.446f-gap)/Mathf.Max(PushTime-prev,.04f),-4.4f,1.4f);
            _velocity=_tangent*_entryPace+_sideNormal*approach;
        }
        if(_ticAge<PushTime+.03f)yaw=Mathf.Atan2(_tangent.x,_tangent.z)*Mathf.Rad2Deg;
        else{
            float target=Mathf.Atan2(_velocity.x,_velocity.z)*Mathf.Rad2Deg;
            yaw=Mathf.MoveTowardsAngle(yaw,target,dt*250);
        }
        if(_ticAge>=.53f)_ticAge=0;
    }
    void Redirect(Vector3 wish,float dt){
        float steer=_bird?10.4f:6.9f;
        float side=Vector3.Dot(_velocity,_sideNormal);
        float forward=Vector3.Dot(_velocity,_tangent);
        float steerOut=Vector3.Dot(wish,_sideNormal);
        // A direction held just after shoe contact should get the same initial angle
        // as one held just before. Rotate the existing horizontal momentum once.
        if(_canAim&&_exitAge<=.12f&&steerOut>.5f&&forward>0&&side>0){
            float planar=forward*forward+side*side;
            float target=Mathf.Min(Mathf.Sqrt(planar)*.835f,(_bird?4.15f:4.85f)+steerOut*(_bird?2.05f:1.55f));
            if(target>side){side=target;forward=Mathf.Sqrt(planar-side*side);}
            _canAim=false;
            _velocity=_sideNormal*side+_tangent*forward;
            RewardCut(steerOut);
            side=Vector3.Dot(_velocity,_sideNormal);forward=Vector3.Dot(_velocity,_tangent);
        }
        side=Mathf.Clamp(side+steerOut*steer*dt,-4,7.45f);
        forward=Mathf.MoveTowards(forward,Vector3.Dot(wish,_tangent)*RunSpeed,steer*dt);
        _velocity=_sideNormal*side+_tangent*forward;
    }
}
