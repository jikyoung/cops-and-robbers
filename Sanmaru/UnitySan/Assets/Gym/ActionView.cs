using UnityEngine;

public partial class ParkourLab
{
    // Directional input uses _yaw only. Free look must never change _basis.
    bool _firstPerson, _previousFollow, _cursorReleased;
    float _sideTarget=1, _side=1, _lookOffset, _lookVertical, _rigY;
    readonly Renderer[][] _skins = new Renderer[2][];
    int _hiddenBody=-1;
    bool EyeView => _firstPerson && !_dual && !_map;
    void HideBody(int actor)
    {
        if(_hiddenBody==actor)return;
        if(_hiddenBody>=0)
            foreach(var r in _skins[_hiddenBody])if(r)r.forceRenderingOff=false;
        _hiddenBody=actor;
        if(actor<0)return;
        if(_skins[actor]==null)_skins[actor]=_players[actor].Model.GetComponentsInChildren<Renderer>(true);
        foreach(var r in _skins[actor])if(r)r.forceRenderingOff=true;
    }
    void ApplyCamera(bool first,bool follow)
    {
        _firstPerson=first;
        _follow=!first&&follow;
        _rear=false;_lookOffset=_lookVertical=0;
        if(_follow)_pitch=Mathf.Clamp(_pitch,6,52);
        _snap=true;Reframe();CameraStep(0);
    }
    void ToggleEyes()
    {
        if(_dual){Note("C로 단독 조작 후 V로 1인칭");return;}
        if(!_firstPerson)_previousFollow=_follow;
        ApplyCamera(!_firstPerson,_previousFollow);
    }
    void CameraMode()
    {
        ApplyCamera(false,!_follow);
        if(_follow)Grab(false);else if(!_dual)Grab(true);
        Note(_follow?"자동 추적   ·   우클릭 회전":"어깨 시점   ·   마우스 회전");
    }
    void LookAround(float horizontal,float vertical,bool held,float dt)
    {
        if(held){
            _lookOffset=Mathf.Clamp(_lookOffset+horizontal,-175,175);
            _lookVertical=Mathf.Clamp(_lookVertical-vertical,-75-_pitch,78-_pitch);
        }else{
            float decay=Mathf.Exp(-dt*19);
            _lookOffset*=decay;_lookVertical*=decay;
            if(Mathf.Abs(_lookOffset)<.04f)_lookOffset=0;
            if(Mathf.Abs(_lookVertical)<.04f)_lookVertical=0;
        }
    }
    void CameraInput(float dt,bool moving)
    {
        if(Down(KeyCode.V)){ToggleEyes();if(!_follow&&!_dual)Grab(true);}
        else if(Down(KeyCode.B))CameraMode();
        if(!moving)_cursorReleased=false;
        bool peek=Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt);
        if(_follow||_settings||_map||(_chase&&_over))Grab(false);
        else if((moving&&!_cursorReleased)||Input.GetMouseButtonDown(1)||peek)Grab(true);
        if(!EyeView)ZoomKeys(dt);
        bool back=Input.GetMouseButton(2)||(_follow&&peek);
        if(back!=_rear){_rear=back;_snap=true;}
        bool mouse=_follow?Input.GetMouseButton(1):(Cursor.lockState==CursorLockMode.Locked&&Time.frameCount>_mouseFrame);
        float x=mouse?Input.GetAxisRaw("Mouse X")*(_follow?2.8f:2.15f):0;
        float y=mouse?Input.GetAxisRaw("Mouse Y")*(_follow?2.4f:1.95f):0;
        if(_follow){Orbit(Axis(KeyCode.E,KeyCode.Q)*dt*145+x,y,mouse,dt);return;}
        if(!EyeView){
            if(Down(KeyCode.Q))_sideTarget=-1;
            if(Down(KeyCode.E))_sideTarget=1;
        }
        LookAround(x,y,peek,dt);
        if(!peek)Orbit(x,y,mouse,dt);
    }
    // Anchor to the motor, never to the animated skull or its roll, even on a landing.
    void ActionCamera(float dt)
    {
        var r=Selected;
        bool eye=EyeView;
        float crouch=r.Low?Mathf.SmoothStep(0,1,Mathf.Min(r.LowT*5,(1-r.LowT)*4)):0;
        float height=Mathf.Lerp(eye?(_who==0?1.65f:1.54f):1.21f,r.Rolling?.83f:.68f,crouch);
        var p=r.Position;
        float targetY=(eye?p.y:r.ViewHeight)+height;
        float smooth=_snap?1:1-Mathf.Exp(-dt*(eye?28:18));
        _rigY=Mathf.Clamp(Mathf.Lerp(_rigY,targetY,smooth),p.y+.48f,p.y+height+.20f);
        // Clamp below lintels immediately, recover upwards gradually.
        Vector3 basePoint=p+Vector3.up*.30f;
        if(Physics.SphereCast(basePoint,.14f,Vector3.up,out var ceiling,_rigY-basePoint.y,RunnerMotor.Ground))
            _rigY=Mathf.Min(_rigY,basePoint.y+Mathf.Max(0,ceiling.distance-.025f));
        var pivot=new Vector3(p.x,_rigY,p.z);
        var look=Quaternion.Euler(_pitch+_lookVertical,LookYaw,0);
        if(eye){
            HideBody(_who);view.fieldOfView=76;
            view.transform.SetPositionAndRotation(pivot,look);
        }else{
            _side=Mathf.Lerp(_side,_sideTarget,_snap?1:1-Mathf.Exp(-16*dt));
            _zoomDistance=Mathf.Lerp(_zoomDistance,_distance,_snap?1:1-Mathf.Exp(-16*dt));
            // When landing alongside a wall, take space out of the shoulder offset
            // before taking it out of the entire boom. Never rotate the input basis.
            float offset=.64f*_side;
            if(_hill && Physics.SphereCast(pivot,.207f,look*Vector3.right*Mathf.Sign(offset),out var flank,Mathf.Abs(offset)+.08f,RunnerMotor.Ground))
                offset=Mathf.Sign(offset)*Mathf.Min(Mathf.Abs(offset),Mathf.Max(0,flank.distance-.08f));
            var boom=look*new Vector3(offset,0,-_zoomDistance*.76f);
            float max=boom.magnitude;
            var dir=boom/max;
            if(Physics.SphereCast(pivot,.17f,dir,out var wall,max,RunnerMotor.Ground))
                max=Mathf.Max(0,wall.distance-.035f);
            // Collision only shortens the arm. A wall never steers the camera.
            _arm=_snap?max:Mathf.Min(max,Mathf.Lerp(_arm,max,1-Mathf.Exp(-10*dt)));
            HideBody(_arm<(_hiddenBody==_who?.88f:.68f)?_who:-1);
            view.fieldOfView=Mathf.Clamp(_fov+7,50,83);
            view.transform.SetPositionAndRotation(pivot+dir*_arm,look);
        }
        _snap=false;
    }
}
