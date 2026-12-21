using System;
using UnityEngine;

public partial class ParkourLab : MonoBehaviour
{
    public Transform tiger,magpie;
    public Camera view;
    public GameObject runLane;
    public Collider shutter,canopy,tailorAwning;
    public Material signPaint;
    void Sign(string label,float x,float y,float z,float size,Font font,Material paint)
    {
        var o=new GameObject(label);
        o.transform.position=new Vector3(x,y,z);
        var t=o.AddComponent<TextMesh>();
        t.font=font;t.fontSize=84;t.characterSize=size*10/84;
        t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;
        t.fontStyle=FontStyle.Bold;t.text=label;
        var renderer=o.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=paint;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    void Signs()
    {
        var f=Font.CreateDynamicFontFromOSFont(new[]{"Apple SD Gothic Neo","AppleSDGothicNeo-Regular","Arial Unicode MS"},84);
        if(!f || !signPaint)return;
        var p=new Material(signPaint);
        Sign("산 마 루 길",-9.86f,6.33f,6.36f,.379f,f,p);
        Sign("옷 수 선     ·     단 추 상 회",19.99f,3.65f,25.677f,.45f,f,p);
        Sign("산 마 루  실 가 게",19.49f,3.57f,4.77f,.442f,f,p);
        Sign("재 봉 소",8.68f,3.118f,5.456f,.377f,f,p);
        Sign("염 색 길",11.02f,1.82f,27.202f,.273f,f,p);
        Sign("골 무 공 방",-6.67f,3.783f,10.59f,.336f,f,p);
        Sign("2.4 m",.34f,1.282f,7.954f,.292f,f,p);
        Sign("3.25 m",5.47f,1.725f,7.954f,.266f,f,p);
        Sign("복귀 계단   →",-2.26f,1.5f,26.958f,.335f,f,p);
        Sign("계단   →",2.31f,2.72f,30.101f,.277f,f,p);
        var label=new GameObject("뒤뜰 염색 공방");
        label.transform.SetPositionAndRotation(new Vector3(9.2f,4.78f,-11.52f),Quaternion.Euler(0,180,0));
        var sign=label.AddComponent<TextMesh>();sign.font=f;sign.fontSize=84;sign.characterSize=.047f;
        sign.anchor=TextAnchor.MiddleCenter;sign.text="산마루   염색 공방";
        label.GetComponent<MeshRenderer>().sharedMaterial=p;
        p.mainTexture=f.material.mainTexture;
    }
    readonly string[] _tracks={"봉제소","계단","손 짚기","차양","벽 높이","복귀"};
    readonly Vector3[] _starts={new Vector3(1.57f,0,0),new Vector3(-9.79f,0,0),
        new Vector3(-2.85f,0,0),new Vector3(1.57f,2.4f,10.2f),new Vector3(5.8f,0,.0f),new Vector3(1,0,24.8f)};
    readonly string[] _names={"호랑이 경찰","까치 도둑"};
    bool _map;
    readonly int[] _paths=new int[2];
    readonly float[] _finish=new float[2],_best=new float[2];
    readonly RunnerMotor[] _players=new RunnerMotor[2];
    int _who,_station;
    float _distance=5.1f,_fov=55,_yaw,_pitch=14,_dirty,_uiScale;
    float _speedTick,_heightTick,_accelTick,_brakeTick;
    bool _dual,_checking,_hide,_snap,_settings=false,_extra,_wasChanged;
    string _note="";
    float _noteTime;
    Vector3 _focus,_stick;
    float _basis,_hold,_yawRate,_exitGrace;
    bool _follow=true,_equal=false;

    void Reframe()
    {
        _lastHorizontal=_lastVertical=0;_stick=Vector3.zero;_basis=_yaw;_hold=_yawRate=_exitGrace=0;
    }
    void Orbit(float horizontal,float vertical,bool mouse,float dt)
    {
        if(!mouse && horizontal==0)return;
        _yaw+=horizontal;
        _pitch=Mathf.Clamp(_pitch-vertical,_follow?6:-68,_follow?52:78);
        _hold=.82f;_yawRate=0;
        if(!mouse || !_follow)_basis=_yaw;
    }
    void FollowTravel(float dt)
    {
        _hold=Mathf.Max(0,_hold-dt);
        if(!_follow || _hold>0 || Selected.vaulting || Selected.Speed<1.1f || !Selected.grounded)
        {
            _yawRate=0;return;
        }
        Vector3 v=Selected.Velocity;
        // Keep W+A/D diagonal on screen. Using current velocity here also
        // turns the camera during the brief deceleration after releasing A/D.
        float face=_stick.z>0 ? _basis : Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
        if(_stick.z==0 && Mathf.Abs(_stick.x)>.99f)face=_basis+90f*Mathf.Sign(_stick.x);
        float gap=Mathf.DeltaAngle(_yaw,face);
        if(Mathf.Abs(gap)<.65f){_yawRate=0;return;}
        _yaw=Mathf.SmoothDampAngle(_yaw,face,ref _yawRate,.144f,364,dt);
    }
    // Lock the input frame while a direction is held, or a lateral key would
    // steer in circles as the chase camera swings into place.
    void Drive(Vector3 stick,bool sprint,bool jump,bool vault,float dt,bool held=false)
    {
        _exitGrace=Mathf.Max(0,_exitGrace-dt);
        if(!_follow || stick!=_stick)
        {
            float desired=_yaw;
            if(_follow && _hold<=0 && stick==Vector3.forward && _stick.z==0 && Mathf.Abs(_stick.x)>.9f && Selected.Speed>1){
                // Rejoin a completed side turn even when the camera is still catching up.
                float target=_basis+90*Mathf.Sign(_stick.x);
                float motion=Mathf.Atan2(Selected.Velocity.x,Selected.Velocity.z)*Mathf.Rad2Deg;
                if(Mathf.Abs(Mathf.DeltaAngle(motion,target))<34)desired=target;
            }
            _basis=(_exitGrace>0 && stick==Vector3.forward)?Selected.yaw:desired;
            _stick=stick;
        }
        int before=Selected.vaults;
        Vector3 wish=Quaternion.Euler(0,_basis,0)*stick;
        Simulate(wish,sprint,jump,vault,dt,held);
        if(Selected.vaults>before && Mathf.Abs(Selected.turnOut)>1 && _follow)
        {
            _basis=Selected.yaw-Mathf.Atan2(stick.x,stick.z)*Mathf.Rad2Deg;
            _exitGrace=.43f;
        }
    }
    RunnerMotor Selected=>_players[_who];
    Tuning Active=>Selected.tuning;
    const string Prefix="sanmaru.chase.v371.";
    void Start()
    {
        var args=Environment.GetCommandLineArgs();
        int id=Array.IndexOf(args,"-checkTrack");
        int trial=Array.IndexOf(args,"-trackBench");
        _profileRun=trial>=0 && trial+1<args.Length;
        _checking=_profileRun || (id>=0 && id+1<args.Length);
        ConfigureDisplay(_profileRun && Array.IndexOf(args,"-compareNative")>=0);
        for(int i=0;i<2;i++)
        {
            var tune=Tuning.Sport(i);
            if(!_checking && PlayerPrefs.HasKey(Prefix+i))
            {
                JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Prefix+i),tune);tune.Clamp();
            }
            _players[i]=new RunnerMotor(i==0?tiger:magpie,i,tune);
            _players[i].SetContacts(shutter,canopy,tailorAwning);
        }
        if(!_checking)
        {
            _distance=Mathf.Clamp(PlayerPrefs.GetFloat(Prefix+"distance",5.1f),3.2f,8.4f);
            _fov=Mathf.Clamp(PlayerPrefs.GetFloat(Prefix+"fov",55),43,76);
        }
        int hillTest=Array.IndexOf(args,"-hillCheck");
        if(!_checking && Array.IndexOf(args,"-legacy356")<0){
            EnterHill(args,hillTest>=0&&hillTest+1<args.Length?hillTest:-1);return;
        }
        Signs();DressCourt();_dual=false;_follow=false;Restart(0);
        bool autoLink=Array.IndexOf(args,"-duelTestHost")>=0||Array.IndexOf(args,"-duelTestGuest")>=0;
        if(!_checking&&!autoLink){
            ReadRuns(System.IO.Path.Combine(Application.persistentDataPath,"runs-356.jsonl"));
            _manual355=true;_rivalWall=false;Start351(0,0);
            Debug.Log("V356 READY station="+_station+" runner="+_who+" course="+_drill+" filter="+_manual355+" map=Tailor");
        }
        if(Array.IndexOf(args,"-duelTestHost")>=0||Array.IndexOf(args,"-duelTestGuest")>=0)AutoDuel(Array.IndexOf(args,"-duelTestHost")>=0);
        else if(_profileRun)StartCoroutine(ProfileTrack(args[trial+1],args));
        else if(_checking)StartCoroutine(Verify(args[id+1]));
    }
    void Save()
    {
        if(!_wasChanged || _checking || _linked || _drill>=0)return;
        for(int i=0;i<2;i++)PlayerPrefs.SetString(Prefix+i,JsonUtility.ToJson(_players[i].tuning));
        PlayerPrefs.SetFloat(Prefix+"distance",_distance);PlayerPrefs.SetFloat(Prefix+"fov",_fov);
        PlayerPrefs.Save();_wasChanged=false;
    }
    void OnApplicationQuit(){Shutdown();EndDrill();Save();}
    void OnApplicationFocus(bool focused)
    {
        if(_checking)return;
        SetPacing(focused);
        if(!focused){Grab(false);Save();}
    }
    void Changed()
    {
        Active.Clamp();_dirty=.48f;_wasChanged=true;
    }
    void Note(string msg){_note=msg;_noteTime=1.65f;}
    void Restart(int n)
    {
        EndDrill();ClearHands();
        ApplyLevel(FinalLevel);
        _roofDrill=_rear=_chase=false;_lookOffset=_lookVertical=0;_cursorReleased=false;
        _map=false;
        runLane.SetActive(n==12);
        bool yard=n==13||n==14;
        _station=n;_yaw=n==12||yard?90:n==6||n==11?-90:0;_pitch=_follow?(n==8?31:n==15?26:yard?19:14):n==15?(_firstPerson?7:20):12;_snap=true;Reframe();_noteTime=0;
        for(int i=0;i<2;i++){
            _paths[i]=0;_finish[i]=0;
            _players[i].playerSteering=i==_who||_dual;
            _players[i].equalLaunch=_equal;
            float lane=n==4?.59f:n==2?.77f:1.02f;
            _players[i].Model.gameObject.SetActive(_dual||i==_who);
            Vector3 start=n==13?new Vector3(-1.79f,0,-3.23f):n==14?YardStart:
                n==15?new Vector3(8.68f,0,.51f):n==12?new Vector3(-9.4f,0,_dual?-9.585f:-10.85f):n==9?new Vector3(1.59f,0,3.3f):n==10?new Vector3(15.89f,0,1.95f):
                n==11?new Vector3(8.69f,0,21.42f):n==7?new Vector3(19.49f,0,.34f):n==8?new Vector3(19.49f,4.5f,9.38f):n==6?new Vector3(14.35f,4.56f,38.43f):_starts[n];
            Vector3 offset=n==13?Vector3.forward*.86f:n==14?Vector3.right*.61f:n==15?Vector3.right*.61f:n==12?(Vector3.forward*1.22f+Vector3.right*.54f):n==6||n==11?Vector3.forward*.42f:n==10?Vector3.forward*.63f:Vector3.right*lane;
            _players[i].ResetAt(start+offset*(_dual?(i==0?-1:1):0));
            if(n==6||n==11||n==12||yard){_players[i].yaw=_yaw;_players[i].Draw(0);}
        }
        _players[0].Ignore(_players[1]);
        CameraStep(0);
    }
    void ShopStart(int n){_settings=_extra=_hide=false;Restart(n);}
    void Choose(int who){
        if(_who==who)return;
        if(_chase){StartRound(who,_lane);return;}
        _who=who;
        if(!_dual)Restart(_station);
        Note(_names[_who]+(_dual?" 설정":"  ·  같은 구간에서 출발"));
    }
    void ToggleEqual(){
        _equal=!_equal;Restart(_station);
        Note(_equal?"같은 속도 · 점프 · 벽 높이":"캐릭터별 설정 적용");
    }
    void Pair(){
        _dual=!_dual;Restart(_station);
        Note(_dual?"같은 키로 둘이 함께 출발":_names[_who]+" 단독 조작");
    }
    void Copy()
    {
        _players[1-_who].tuning=Active.Copy();Changed();
        Note(_names[1-_who]+"에게 설정 복사");
    }
    void Defaults()
    {
        Selected.tuning=Tuning.Sport(_who);Changed();Note(_names[_who]+" 기본값 복원");
    }
    int _lastHorizontal,_lastVertical;
    static int ReadDirection(KeyCode positive,KeyCode altPos,KeyCode negative,KeyCode altNeg,ref int last)
    {
        bool plus=Down(positive)||Down(altPos),minus=Down(negative)||Down(altNeg);
        if(plus!=minus)last=plus?1:-1;
        bool p=plus||Input.GetKey(positive)||Input.GetKey(altPos);
        bool n=minus||Input.GetKey(negative)||Input.GetKey(altNeg);
        if(!p||!n)last=p?1:n?-1:0;
        return last;
    }
    static bool Down(KeyCode key)=>Input.GetKeyDown(key);
    static int Axis(KeyCode a,KeyCode b)=>(Input.GetKey(a)?1:0)-(Input.GetKey(b)?1:0);
    int Repeat(KeyCode more,KeyCode less,ref float t)
    {
        int direction=Axis(more,less);t-=Time.unscaledDeltaTime;
        if(Down(more)||Down(less)){t=.31f;return Down(more)?1:-1;}
        if(direction==0 || t>0)return 0;
        t=.083f;return direction;
    }
    float _arm;
    int _mouseFrame;
    void Grab(bool use)
    {
        if(_checking)return;
        if(use== (Cursor.lockState==CursorLockMode.Locked))return;
        Cursor.lockState=use?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!use;_mouseFrame=Time.frameCount+1;
    }
    void PlayerControls(float dt)
    {
        bool moving=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.D)||
            Input.GetKey(KeyCode.UpArrow)||Input.GetKey(KeyCode.DownArrow)||Input.GetKey(KeyCode.RightArrow)||Input.GetKey(KeyCode.LeftArrow);
        // No attack on a menu click. During mouse look the pointer is locked to the game.
        bool clicked=Input.GetMouseButtonDown(0)&&(_started||moving)&&
            (Cursor.lockState==CursorLockMode.Locked||_hide||!HudPoint355());
        CameraInput(dt,moving);
        if(clicked||Down(KeyCode.Z)&&(_started||moving))QueueHand();
        float dx=ReadDirection(KeyCode.D,KeyCode.RightArrow,KeyCode.A,KeyCode.LeftArrow,ref _lastHorizontal);
        float dz=ReadDirection(KeyCode.W,KeyCode.UpArrow,KeyCode.S,KeyCode.DownArrow,ref _lastVertical);
        Drive(new Vector3(dx,0,dz),Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift),Down(KeyCode.Space),Down(KeyCode.F),dt,Input.GetKey(KeyCode.Space));
    }
    void Update()
    {
        RefreshSize();
        UpdateCounter();
        if(_hill){HillInput();return;}
        if(!_checking&&_drill>=0&&Application.isFocused&&Down(KeyCode.N))ShopStart(13);
        if(LinkUpdate())return;
        if(_checking || !Application.isFocused)return;
        if(Down(KeyCode.G))ToggleScreen();
        float dt=Mathf.Min(Time.deltaTime,.077f);
        _noteTime-=dt;
        if(_wasChanged && (_dirty-=dt)<=0)Save();
        if(_drill>=0&&Down(KeyCode.Escape)&&Cursor.lockState==CursorLockMode.Locked){
            Grab(false);_cursorReleased=true;return;
        }
        if(Down(KeyCode.C)&&_chase&&!_settings&&!_map){SwitchHands();return;}
        if(Keys351(dt))return;
        if(Down(KeyCode.Escape))
        {
            if(Cursor.lockState==CursorLockMode.Locked){Grab(false);_settings=true;_hide=false;return;}
            if(_settings){_settings=false;_extra=false;}
            else if(_map){_map=false;_snap=true;CameraStep(0);return;}
            else if(!Application.isEditor)Application.Quit();
        }
        if(Down(KeyCode.Return)||Down(KeyCode.KeypadEnter))ShopStart(!_chase&&_station>=9&&_station<12?_station+1:9);
        if(Down(KeyCode.Slash))ShopStart(12);
        if(Down(KeyCode.Comma))ShopStart(13);
        if(Down(KeyCode.Period))ShopStart(14);
        if(Down(KeyCode.Semicolon))YardChase();
        if(Down(KeyCode.BackQuote))ShopStart(15);
        if(Down(KeyCode.L)||Down(KeyCode.O))ShopStart(Down(KeyCode.L)?7:8);
        if(Down(KeyCode.Alpha9))MarketDrill();
        if(Down(KeyCode.Alpha0))RoofDrill();
        if(Down(KeyCode.Alpha7))StartRound(0);
        if(Down(KeyCode.Alpha8))StartRound(1);
        if(Down(KeyCode.M)){_map=!_map;_snap=true;CameraStep(0);}
        if(Down(KeyCode.H))_hide=!_hide;
        if(Down(KeyCode.T)){_hide=false;_settings=!_settings;}
        if(Down(KeyCode.Tab))Choose(1-_who);
        if(Down(KeyCode.Y)){_hide=false;_settings=true;_extra=!_extra;}
        if(Down(KeyCode.P))Copy();
        if(Down(KeyCode.C)&&!_chase)Pair();
        if(Down(KeyCode.R)){if(_chase)RetryRound();else Restart(_station);}
        if(Down(KeyCode.Backspace))Defaults();
        if(Down(KeyCode.Z)&&!_chase)ToggleEqual();
        for(int i=0;i<_tracks.Length;i++)if(Down((KeyCode)((int)KeyCode.Alpha1+i)))Restart(i);
        if(_map||_settings)Grab(false);
        if(_map)return;
        int change=Repeat(KeyCode.Equals,KeyCode.Minus,ref _speedTick);
        int jumpChange=Repeat(KeyCode.RightBracket,KeyCode.LeftBracket,ref _heightTick);
        int accel=Repeat(KeyCode.I,KeyCode.U,ref _accelTick);
        int brake=Repeat(KeyCode.K,KeyCode.J,ref _brakeTick);
        if(change!=0 || jumpChange!=0 || accel!=0 || brake!=0)
        {
            if(_extra && _settings && !_hide)
            {
                Active.turn+=change*10;Active.air+=jumpChange*.05f;
                _distance=Mathf.Clamp(_distance+accel*.1f,3.2f,8.4f);
                _fov=Mathf.Clamp(_fov+brake,43,76);Changed();
            }
            else
            {
                if(_equal && (change!=0||jumpChange!=0||accel!=0)){
                    Note("Z   개인 설정으로 전환한 뒤 조절하세요");
                    change=jumpChange=accel=0;
                }
                Active.speed+=change*.2f;Active.height+=jumpChange*.05f;
                Active.acceleration+=accel;Active.brake+=brake;Changed();
                Note(accel!=0||brake!=0?
                    "가속 "+Active.acceleration.ToString("0")+"    제동 "+Active.brake.ToString("0")+" m/s²":
                    "최고 "+Active.speed.ToString("0.0")+" m/s    점프 "+Active.height.ToString("0.00")+" m");
            }
        }
        if(_settings)return;
        PlayerControls(dt);
    }
    void Simulate(Vector3 dir,bool sprint,bool jump,bool vault,float dt,bool held=false)
    {
        Vector3 wish=Vector3.ClampMagnitude(dir,1);
        if(_linked){DuelMove(wish,sprint,jump,vault,dt,held);FollowTravel(dt);CameraStep(dt);return;}
        if(_chase){
            RunRound(wish,sprint,jump,vault,dt,held);
            FollowTravel(dt);CameraStep(dt);return;
        }
        if(_drill>=0){
            if(_ended)return;
            if(wish.sqrMagnitude>.01f||jump||vault)_attempt=true;
        }
        int count=Mathf.Max(1,Mathf.CeilToInt(dt*120));
        for(int k=0;k<count;k++)
        {
            for(int i=0;i<2;i++)
            {
                bool live=_dual||i==_who;
                _players[i].Move(live?wish:Vector3.zero,live&&sprint,live&&jump&&k==0,live&&vault&&k==0,dt/count,false,live&&held);
            }
        }
        if(_drill>=0&&_attempt)CourseTick351(dt);
        foreach(var p in _players)
        {
            if(p.Position.y<-4){if(_hill)HillStart(_gate36,_who);else Restart(_station); Note("출발선 복귀");return;}
            if(p.Model.gameObject.activeSelf)p.Draw(dt);
        }
        for(int i=0;i<2;i++){
            if(!_dual&&i!=_who)continue;
            var runner=_players[i];var pt=runner.Position;
            if(pt.y<.6f && pt.z>16.2f && pt.z<30.5f)_paths[i]=4;
            if(_hill)continue;
            if(_paths[i]!=4){
                if(pt.x < -5 && pt.z>6 && _paths[i]==0)_paths[i]=1;
                if(runner.vaults>0)_paths[i]=2;
                if(runner.climbs>0)_paths[i]=3;
            }
            if(_finish[i]==0 && pt.z>=44 && pt.y>=5.94f && runner.Elapsed>0){
                _finish[i]=runner.Elapsed;
                if(_station==0&&(_best[i]==0||_finish[i]<_best[i]))_best[i]=_finish[i];
            }
        }
        FollowTravel(dt);
        CameraStep(dt);
    }
    void CameraStep(float dt)
    {
        var a=_players[0].Position;var b=_players[1].Position;
        Shader.SetGlobalVector("_FeetA",_chase||_dual||_who==0?a:Vector3.down*40);Shader.SetGlobalVector("_FeetB",_chase||_dual||_who==1?b:Vector3.down*40);
        view.orthographic=_map;
        if(_hill&&_map){HideBody(-1);HillCamera();return;}
        if(EscapeDrill&&_caught&&!_map&&ContactView355(a,b))return;
        if(_map||_dual||_follow)HideBody(-1);
        else {ActionCamera(dt);return;}
        if(_map){
            if(_drill==1||_drill==2){
                view.orthographicSize=_drill==1?6.5f:5.45f;
                var center=_drill==1?new Vector3(8.15f,32,-8.57f):new Vector3(8.68f,32,3.78f);
                view.transform.SetPositionAndRotation(center,Quaternion.Euler(90,0,0));return;
            }
            if(!_chase&&(_station==13||_station==14)){
                if(_drill==0){
                    view.orthographicSize=11.85f;
                    view.transform.SetPositionAndRotation(new Vector3(9.3f,32,-1.42f),Quaternion.Euler(90,0,0));return;
                }
                view.orthographicSize=12.35f;
                view.transform.SetPositionAndRotation(new Vector3(10.72f,32,-2.95f),Quaternion.Euler(90,0,0));return;
            }
            view.orthographicSize=32.7f;
            view.transform.SetPositionAndRotation(new Vector3(6.6f,45,19.6f),Quaternion.Euler(90,0,0));return;
        }
        a.y=_players[0].ViewHeight;b.y=_players[1].ViewHeight;
        Vector3 ground=_dual?(a+b)*.5f:_who==0?a:b;
        float gap=_dual?Mathf.Max(0,(a-b).magnitude-2):0;
        float gapView=Mathf.InverseLerp(9.3f,14.6f,ground.z)*Mathf.InverseLerp(31,26,ground.z)*Mathf.InverseLerp(1,2.20f,ground.y);
        float elevation=Mathf.Clamp(_pitch-5.4f*(1-Mathf.InverseLerp(0,7,ground.z))+gapView*15.5f+Mathf.Min(15,gap*1.8f),6,56);
        if(!_follow)elevation=Mathf.Clamp(_pitch+gapView*5,-14,55);
        _zoomDistance=_snap?_distance:Mathf.Lerp(_zoomDistance,_distance,1-Mathf.Exp(-dt*16));
        float distance=_zoomDistance+.84f+gap*.72f;
        var heading=Quaternion.Euler(0,LookYaw,0);
        float side=!_hide && _settings?Mathf.Min(1.1f,distance*.193f):0;
        if(!_follow&&_chase&&!_rear&&!Selected.Low&&!Selected.OnWall&&!_settings)side=.64f;
        Vector3 origin=ground+Vector3.up*(1.13f+gap*.05f);
        var lead=heading*new Vector3(side,0,Selected.OnWall?0:.91f);
        if(Physics.Linecast(origin,origin+lead,RunnerMotor.Ground))lead=Vector3.zero;
        // The chest-height ray fits under the shutter even when the player
        // cannot. Keep the target on the runner's side until the slide clears.
        bool approachingGate=false;
        if(shutter!=null && ground.y<1.18f){
            var gate=shutter.bounds;
            float gapZ=gate.center.z-origin.z;
            if(Mathf.Abs(origin.x-gate.center.x)<gate.extents.x+.25f&&
               Mathf.Abs(gapZ)<2.6f && gapZ*lead.z>0){
                float pad=gate.extents.z+.27f;
                float scale=Mathf.Clamp01((Mathf.Abs(gapZ)-pad)/Mathf.Max(.01f,Mathf.Abs(lead.z)));
                approachingGate=scale<1;
                lead*=scale;
            }
        }
        Vector3 focus=origin+lead;
        if(_snap)_focus=focus;
        _focus=Vector3.Lerp(_focus,focus,1-Mathf.Exp(-dt*(_follow?18:32)));
        if(approachingGate&&Mathf.Abs(_focus.z-ground.z)>Mathf.Abs(lead.z))_focus.z=focus.z;
        // The short awning must never end up between the eye and the runner.
        if(ground.y<.85f && ground.z>16.1f && ground.z<28.1f && ground.x<4.9f) {
            elevation=6.5f;_focus.y=ground.y+1.03f;distance=Mathf.Clamp(4.5f+(_zoomDistance-5.1f)*.57f,3.46f,5.5f);
        }
        // When the player faces across the narrow stairway keep the lip in frame.
        // Pull closer to the actor instead of arcing over their head.
        float cross=ground.z>34.0f && ground.z<43.5f && ground.x>5 && ground.x<16.42f?
            Mathf.InverseLerp(.60f,.96f,Mathf.Abs((heading*Vector3.forward).x))*Mathf.InverseLerp(7.9f,5.2f,ground.y):0;
        elevation=Mathf.Lerp(elevation,Mathf.Min(7,elevation),cross);
        if(Selected.Low){
            float weight=Mathf.SmoothStep(0,1,Mathf.Min(Selected.LowT*4.65f,(1-Selected.LowT)*3.25f));
            float low=Selected.Rolling?.84f:.72f;
            _focus.y=Mathf.Lerp(_focus.y,ground.y+low,weight);
            elevation=Mathf.Lerp(elevation,Selected.Rolling?12:6.3f,weight);
            distance=Mathf.Lerp(distance,Mathf.Min(distance,4.81f),weight);
        }
        var look=Quaternion.Euler(elevation,LookYaw,0);
        var dir=look*Vector3.back;
        if(Physics.SphereCast(_focus,.13f,dir,out var hit,distance,RunnerMotor.Ground)){
            float best=hit.distance,ang=elevation;
            for(int j=1;!Selected.Low&&_follow&&j<=6 && cross<.02f && !(ground.y<.85f && ground.z>16.1f && ground.z<28.1f && ground.x<4.9f) && elevation+7*j<=65;j++){
                var vector=Quaternion.Euler(elevation+7*j,LookYaw,0)*Vector3.back;
                float d=Physics.SphereCast(_focus,.13f,vector,out var h,distance,RunnerMotor.Ground)?h.distance:distance;
                if(d>best+.22f){best=d;ang=elevation+7*j;}
                if(best>=distance-.05f)break;
            }
            distance=Mathf.Clamp(best-.08f,.52f,distance);
            look=Quaternion.Euler(ang,LookYaw,0);dir=look*Vector3.back;
        }
        float fov=Mathf.Lerp(_fov,Mathf.Max(_fov,85),cross*Mathf.InverseLerp(5,2.96f,distance));
        if(!_follow)fov=Mathf.Lerp(fov,Mathf.Max(fov,76),Mathf.InverseLerp(4.12f,2.55f,distance));
        view.fieldOfView=_follow||_snap?fov:Mathf.Lerp(view.fieldOfView,fov,1-Mathf.Exp(-dt*14));
        _arm=_snap||_arm<=0||_follow||Selected.Bumped&&approachingGate?distance:Mathf.Min(distance,_arm+dt*9.6f);
        view.transform.SetPositionAndRotation(_focus+dir*_arm,look);_snap=false;
    }
}
