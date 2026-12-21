using UnityEngine;
public partial class ParkourLab
{
    float _zoomDistance=5.1f, _returnDistance=5.1f, _zoomTip;
    int _lastWheel=-1;
    void RunZoom(Vector2 wheel, bool sprint, float keys, bool quick, float dt)
    {
        float amount=wheel.y;
        // On macOS Shift can rotate a vertical scroll into the horizontal axis.
        if(sprint && Mathf.Abs(wheel.x)>Mathf.Abs(amount))amount=wheel.x;
        if(Mathf.Abs(amount)<.001f && keys==0 && !quick)return;
        if(quick){
            if(_distance<=3.55f)_distance=Mathf.Max(4.7f,_returnDistance);
            else{_returnDistance=_distance;_distance=3.35f;}
        }else _distance=Mathf.Clamp(_distance-.30f*Mathf.Clamp(amount,-4,4)-keys*4.7f*dt,3.2f,8.4f);
        _zoomTip=.89f;
        if(!_checking)Changed();
    }
    void ZoomKeys(float dt){
        _zoomTip-=dt;
        bool fast=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        var step=Input.mouseScrollDelta;
        if(step.sqrMagnitude>.000001f)_lastWheel=Time.frameCount;
        RunZoom(step,fast,Axis(KeyCode.Period,KeyCode.Comma),Down(KeyCode.X),dt);
    }
    void ZoomEvent(){
        if(EyeView||_checking||_map||!Application.isFocused||Event.current.type!=EventType.ScrollWheel||_lastWheel==Time.frameCount)return;
        _lastWheel=Time.frameCount;
        RunZoom(-Event.current.delta/3f,Event.current.shift||Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift),0,false,0);
    }
    void ZoomHint(){
        if(_zoomTip<=0||_map)return;
        float x=(W-150)/2;
        Panel(x,88,150,34,Navy,11);
        Text(x,88,150,34,"카메라   "+_distance.ToString("0.0")+" m",15,Mint,true,TextAnchor.MiddleCenter);
    }
}
