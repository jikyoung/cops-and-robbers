using System;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class RunnerMotor
{
    static void Put(float[] a,int i,Vector3 p){a[i]=p.x;a[i+1]=p.y;a[i+2]=p.z;}
    static Vector3 Get(float[] a,int i)=>new Vector3(a[i],a[i+1],a[i+2]);
    public void Snapshot(float[] a){
        Put(a,8,Position);a[11]=Mathf.DeltaAngle(0,yaw);Put(a,12,_velocity);
        a[15]=_vertical;a[16]=grounded?1:0;a[17]=Phase;
        Put(a,18,_grip);Put(a,21,_takeoff);Put(a,24,_land);
        a[27]=_exit;a[28]=_plant;a[29]=_lean;
        a[30]=_state;Put(a,31,_lip);a[34]=_wallAge;a[35]=_stageAge;
        a[36]=Low?_lowTime:0;a[37]=_lowSpan;a[38]=Stunned?-StunLeft:_roll?1:0;a[39]=_ticAge;Put(a,40,_sideNormal);
        Put(a,43,_plantPoint);
    }
    public void Mirror(float[] a,float dt){
        // The other player's controller is inactive until the next role reset.
        if(_body.enabled)_body.enabled=false;
        float t=1-Mathf.Exp(-dt*43);
        Vector3 p=Get(a,8);
        _body.transform.position=Vector3.Distance(Position,p)>1.8f?p:Vector3.Lerp(Position,p,t);
        yaw=Mathf.LerpAngle(yaw,a[11],t);_velocity=Get(a,12);_vertical=a[15];grounded=a[16]>0;
        vaulting=a[17]>0;_vaultTime=a[17];_flightDuration=1;
        _grip=Get(a,18);_takeoff=Get(a,21);_land=Get(a,24);
        _exit=a[27];_plant=a[28];_lean=a[29];_state=(int)a[30];_lip=Get(a,31);
        _wallAge=a[34];_stageAge=a[35];_lowTime=a[36];_lowSpan=Mathf.Max(.01f,a[37]);
        _roll=a[38]>0;_heavy=Mathf.Clamp(-a[38],0,StunSpan);_ticAge=a[39];_sideNormal=Get(a,40);
        _plantPoint=Get(a,43);
        Draw(dt);
    }
}

public partial class ParkourLab
{
    const int Port=7777,Schema=603403,Bytes=46*4;
    bool _lobby,_linked,_hosting,_peerReady,_duelTest,_launchedClient;
    int _match,_pin,_binding,_netFrames;
    string _addr="",_code="",_status="";
    float _nextWrite,_timeout,_duelDeadline,_testAt,_countdown,_finishDelay;
    float _minZ;
    bool _sawSpecial,_gotCatch,_gotEscape,_sawRemote;
    readonly List<IPAddress> _private=new List<IPAddress>();
    TcpListener _listener;
    TcpClient _socket;
    IAsyncResult _opening;
    NetworkStream _stream;
    readonly float[] _send=new float[46],_recv=new float[46];
    readonly byte[] _outData=new byte[Bytes],_inData=new byte[Bytes];
    int _partial;
    Tuning[] _previous;
    static bool Local(IPAddress ip){
        if(ip.AddressFamily!=AddressFamily.InterNetwork)return false;
        var b=ip.GetAddressBytes();
        return ip.Equals(IPAddress.Loopback)||b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<32;
    }
    void Lobby(){
        Application.runInBackground=true;Grab(false);Save();_map=_settings=_hide=_extra=false;_lobby=true;
        _status="같은 공유기에 연결한 두 Mac에서 각각 실행하세요.";
        _private.Clear();_binding=0;
        try{
            foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){
                if(n.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
                foreach(var a in n.GetIPProperties().UnicastAddresses)
                    if(Local(a.Address)&&!_private.Contains(a.Address)&&!IPAddress.IsLoopback(a.Address)){if(n.Name=="en0")_private.Insert(0,a.Address);else _private.Add(a.Address);}
            }
        }catch(Exception){_status="네트워크 주소를 확인하지 못했어요.";}
        _private.Add(IPAddress.Loopback);
        _snap=true;CameraStep(0);
    }
    void Shutdown(){
        _socket?.Close();_socket=null;_stream=null;_opening=null;
        _listener?.Stop();_listener=null;_partial=0;
        if(_previous!=null){
            for(int i=0;i<2;i++)_players[i].tuning=_previous[i];
            _previous=null;
        }
        _linked=_peerReady=_hosting=false;
    }
    void Leave(string message,bool menu=true){
        bool active=_linked;
        Shutdown();_status=message;_lobby=menu;Grab(false);
        if(active){if(_hill)HillStart(_gate36,_who);else Restart(0);}
        if(_duelTest){Debug.LogError("DUEL FAIL "+message);Application.Quit(2);}
    }
    void Host(IPAddress ip){
        try{
            _pin=_duelTest?721463:UnityEngine.Random.Range(100000,1000000);
            _listener=new TcpListener(ip,Port);_listener.Start(1);_hosting=true;
            _status="친구에게 아래 주소와 방 번호를 알려주세요.";
        }catch(Exception e){Leave("방을 열 수 없어요. "+e.Message);}
    }
    void Join(){
        if(!IPAddress.TryParse(_addr.Trim(),out var ip)||!Local(ip)||_code.Length!=6||
            !int.TryParse(_code,out _pin)||_pin<100000){_status="내부 IPv4 주소와 여섯 자리 방 번호를 확인하세요.";return;}
        try{
            _socket=new TcpClient(AddressFamily.InterNetwork);
            _opening=_socket.BeginConnect(ip,Port,null,null);
            _timeout=Time.realtimeSinceStartup+6;_status="연결 중…";
        }catch(Exception e){Leave("연결 실패  "+e.Message);}
    }
    void ConnectStream(){
        _socket.NoDelay=true;_socket.SendTimeout=100;_socket.ReceiveTimeout=100;
        _stream=_socket.GetStream();_partial=0;_nextWrite=0;
        _timeout=Time.realtimeSinceStartup+5;
    }
    void NewMatch(int policeHost,int id){
        if(!_linked){
            _linked=true;_lobby=false;_listener?.Stop();_listener=null;
            _previous=new[]{_players[0].tuning,_players[1].tuning};
            for(int i=0;i<2;i++)_players[i].tuning=Tuning.Sport(i);
        }
        _match=id;_peerReady=false;_finishDelay=0;
        if(_hill){
            int role=_hosting?policeHost:1-policeHost;
            HillStart(0,role);
            _chase=true;_countdown=_duelTest?.55f:3;
            _remaining=_left=_duelTest&&id==2?2.12f:Duration;_touch=_lost=0;
            _yaw=0;_pitch=12;Reframe();
            for(int i=0;i<2;i++){
                var p=_players[i];p.Model.gameObject.SetActive(true);
                p.ResetAt(new Vector3(21.25f,5.6f,i==0?-14.4f:-8.74f));
                p.Draw(0);
            }
            _players[0].Ignore(_players[1]);
            _snap=true;Sense(0);CameraStep(0);
            Debug.Log("HILL DUEL round "+id+" role "+role);return;
        }
        StartRound(_hosting?policeHost:1-policeHost,0);
        _players[0].ResetAt(new Vector3(1.57f,0,-1.36f));
        _players[1].ResetAt(new Vector3(1.57f,0,4.3f));
        _players[0].Ignore(_players[1]);
        _countdown=_duelTest?.55f:3f;
        if(_duelTest&&id==2){
            _remaining=_left=2.12f;
            _players[0].ResetAt(new Vector3(15.89f,0,1.95f));
            _players[1].ResetAt(new Vector3(19.49f,0,.34f));
        }
        _snap=true;Sense(0);CameraStep(0);
        Debug.Log("DUEL round "+id+" role "+_who);
    }
    void WriteFrame(){
        var a=_send;
        a[0]=_hill?603600:Schema;a[1]=_pin;a[2]=_linked?_match:0;a[3]=_who;
        a[4]=_linked?_left:0;a[5]=_linked?_countdown:0;a[6]=_linked&&_over?(_caught?2:1):0;a[7]=_touch;
        if(_linked)Selected.Snapshot(a);else Array.Clear(a,8,a.Length-8);
        Buffer.BlockCopy(a,0,_outData,0,Bytes);_stream.Write(_outData,0,Bytes);
    }
    bool ReadFrame(){
        var a=_recv;Buffer.BlockCopy(_inData,0,a,0,Bytes);
        for(int i=0;i<a.Length;i++)if((float.IsNaN(a[i])||float.IsInfinity(a[i]))||i>=2&&Mathf.Abs(a[i])>1000000)return false;
        if(a[2]!=(int)a[2]||a[3]!=(int)a[3]||a[4]<0||a[4]>60||a[5]<0||a[5]>3||a[6]<0||a[6]>2)return false;
        for(int i=8;i<46;i++)if(Mathf.Abs(a[i])>(i==11?181f:100f))return false;
        if(a[0]!=(_hill?603600:Schema)||a[1]!=_pin||a[3]<0||a[3]>1)return false;
        if(_hill ? Mathf.Abs(a[8])>33||a[9]<-5||a[9]>22||Mathf.Abs(a[10])>27 :
           a[8]<-20||a[8]>33||a[9]<-5||a[9]>19||a[10]<-12||a[10]>53)return false;
        _minZ=Mathf.Min(_minZ,a[10]);_netFrames++;
        if(_hosting&&!_linked)NewMatch(0,1);
        if(!_hosting&&a[2]>(_linked?_match:0))NewMatch((int)a[3],(int)a[2]);
        if(!_linked||a[2]!=_match||a[3]==_who)return true;
        _peerReady=true;
        if(!_hosting){
            _left=a[4];_countdown=a[5];_over=a[6]>0;_caught=a[6]==2;_touch=a[7];
        }
        if(Mathf.Abs(a[14])>2)_sawRemote=true;
        if(_duelTest&&_match==2&&(_hill?a[36]>0:_hosting?a[39]>RunnerMotor.PushTime&&a[43]>0&&a[44]>0:a[36]>0&&a[38]==0))_sawSpecial=true;
        return true;
    }

    void Pump(float now){
        if(_listener!=null&&_socket==null&&_listener.Pending()){
            _socket=_listener.AcceptTcpClient();ConnectStream();
        }
        if(_opening!=null&&_opening.IsCompleted){
            _socket.EndConnect(_opening);_opening=null;ConnectStream();
        }
        if(_socket==null)return;
        if(now>=_timeout){Leave("연결 시간이 지났어요. 같은 Wi-Fi와 주소를 확인하세요.");return;}
        if(_stream==null)return;
        if(_socket.Client.Poll(0,SelectMode.SelectRead)&&_socket.Available==0){
            Leave("상대가 방을 나갔거나 연결이 끊겼어요.");return;
        }
        for(int i=0;i<10&&_socket.Available>0;i++){
            int read=_stream.Read(_inData,_partial,Math.Min(Bytes-_partial,_socket.Available));
            if(read==0){Leave("연결이 끊겼어요.");return;}
            _partial+=read;
            if(_partial<Bytes)break;
            _partial=0;
            if(!ReadFrame()){Leave(_linked?"경기 데이터가 유효하지 않아 연결을 닫았어요.":"방 번호 또는 앱 버전이 달라요.");return;}
            _timeout=now+6;
        }
        if(now>=_nextWrite&&(_linked||!_hosting)){
            WriteFrame();_nextWrite=now+.022f;
        }
    }
    void DuelMove(Vector3 wish,bool fast,bool jump,bool vault,float dt,bool held){
        if(!_peerReady||_over)return;
        int n=Mathf.Max(1,Mathf.CeilToInt(dt*120));
        if(_countdown<=0){
            _started=true;
            for(int i=0;i<n;i++)Selected.Move(wish,fast,i==0&&jump,i==0&&vault,dt/n,false,held);
        }
        Selected.Draw(dt);Opponent.Mirror(_recv,dt);
        if(_hosting&&_started)Score(dt);else Sense(dt);
        if(Selected.Position.y< -4)Leave("경기장을 이탈해 경기를 멈췄어요.");
    }
    void AutoDuel(bool host){
        _duelTest=_checking=true;Application.runInBackground=true;
        _duelDeadline=Time.realtimeSinceStartup+24;
        _testAt=Time.realtimeSinceStartup+.55f;
        Lobby();_addr="127.0.0.1";_code="721463";
        if(host)Host(IPAddress.Loopback);
    }
    void VerifyDuel(float dt){
        // Exercise the remote slide and wall animation channels after switching sides.
        bool run=_match==2&&_who==0&&Selected.Position.z>=5.61f;
        bool slide=_match==2&&_who==1&&Selected.Position.z>=3.43f&&Selected.slides==0;
        if(_hill){run=false;slide=_match==2&&Selected.Speed>5&&Selected.slides==0;}
        Drive(_match==2||_who==0?Ahead:Vector3.zero,true,run&&Selected.grounded&&Selected.ticCount==0,slide,dt,run);
        if(!_over)return;
        _finishDelay+=dt;
        if(_match==1&&_caught)_gotCatch=true;
        if(_match==1&&_hosting&&_finishDelay>.68f)NewMatch(1,2);
        if(_match==2&&!_caught)_gotEscape=true;
        if(_match==2&&_finishDelay>(_hosting?.99f:.61f)){
            bool ok=_gotEscape&&_gotCatch&&_netFrames>12&&_sawRemote&&_sawSpecial&&_who==(_hosting?1:0);
            Debug.Log("DUEL "+(ok?"PASS":"FAIL")+" packets="+_netFrames+" capture="+_gotCatch+" swap="+_who+" escape="+_gotEscape+" motion="+_sawRemote+" special="+_sawSpecial+" minZ="+_minZ);
            _duelTest=false;Shutdown();_lobby=false;Application.Quit(ok?0:2);
        }
    }
    bool LinkUpdate(){
        bool focus=Application.isFocused;
        if(focus&&!_checking&&Down(KeyCode.N)&&!_lobby&&!_linked){Lobby();return true;}
        if(!_lobby&&!_linked)return false;
        if(focus&&!_checking&&(Down(KeyCode.Escape)||Down(KeyCode.N))){Leave("",false);return true;}
        float now=Time.realtimeSinceStartup;
        if(_duelTest){
            if(now>_duelDeadline){Leave("테스트 제한 시간 초과");return true;}
            if(!_hosting&&!_launchedClient&&now>_testAt){_launchedClient=true;Join();}
        }
        if(_duelTest&&_linked&&_over&&_match==2&&(!_hosting||_finishDelay>.30f)){VerifyDuel(Time.unscaledDeltaTime);return true;}
        try{Pump(now);}catch(Exception e){Leave("방 번호와 네트워크를 확인하세요. "+e.GetType().Name);return true;}
        if(!_linked)return true;
        float dt=Mathf.Min(Time.unscaledDeltaTime,.084f);
        if(_hosting&&_peerReady)_countdown=Mathf.Max(0,_countdown-dt);
        if(_duelTest){VerifyDuel(dt);return true;}
        if(_hosting&&focus&&_over&&(Down(KeyCode.Tab)||Down(KeyCode.R))){
            NewMatch(Down(KeyCode.Tab)?1-_who:_who,_match+1);return true;
        }
        if(_over)Grab(false);
        if(focus&&Down(KeyCode.G))ToggleScreen();
        if(focus)PlayerControls(dt);else Drive(Vector3.zero,false,false,false,dt);
        return true;
    }
    void DuelPanel(){
        float x=W*.5f-326,y=H*.5f-190;
        if(_lobby){
            Panel(0,0,W,H,new Color(0,0,0,.47f),0);Panel(x,y,652,380,Navy,16);
            Text(x+30,y+18,490,45,"산마루   /   친구와 1대1",24,Light,true);
            if(Button(x+502,y+24,120,35,"Esc   나가기",false,Light))Leave("",false);
            Text(x+30,y+69,598,32,_status,16,Mint,true);
            if(_hosting){
                Text(x+30,y+125,240,33,"호스트의 내부 주소",17,Sub);
                Text(x+30,y+161,298,50,_private[_binding].ToString(),28,Light,true);
                Text(x+370,y+125,186,33,"이번 방 번호",17,Sub);
                Text(x+370,y+161,192,50,_pin.ToString(),32,Gold,true);
                Text(x+30,y+245,608,38,"호스트는 호랑이로 시작해요. 친구가 들어오면 3초 뒤 출발합니다.",17,Light,true);
            }else if(_opening==null&&_socket==null){
                Text(x+30,y+110,220,32,"방 만들기",16,Gold,true);
                if(Button(x+30,y+149,272,45,_private[_binding]+"     ›",false,Light,17))_binding=(_binding+1)%_private.Count;
                Text(x+30,y+198,271,28,"주소를 누르면 다른 연결로 바뀌어요.",14,Sub);
                if(Button(x+30,y+241,272,46,"이 주소로 방 열기",true,Gold,17))Host(_private[_binding]);
                Text(x+342,y+110,278,32,"참가하기    /    주소와 방 번호",16,Mint,true);
                var style=new GUIStyle(GUI.skin.textField){alignment=TextAnchor.MiddleLeft,fontSize=(int)(20*U)};
                _addr=GUI.TextField(Box(x+342,y+149,280,38),_addr,15,style);
                _code=GUI.TextField(Box(x+342,y+193,280,38),_code,6,style);
                if(Button(x+342,y+241,280,46,"친구 방에 참가",true,Mint,17))Join();
            }
            Text(x+30,y+316,604,33,"신뢰하는 로컬 네트워크 전용   ·   TCP 7777   ·   127.0.0.1은 이 Mac 전용",15,Sub);
            return;
        }
        Panel(18,18,667,58,Navy);
        Text(36,20,230,52,"1 : 1    /    "+_names[_who],19,Accent,true);
        Text(289,20,186,52,_seen?"거리    "+_near.ToString("0.0")+" m":"시야 이탈",18,Light,true);
        Right(468,20,195,52,_left.ToString("0.0")+" 초",22,_left<10?Gold:Light,true);
        if(!_started||_over){
            Panel(x+72,y+88,508,170,Navy,15);
            string result=!_over?(!_peerReady?"상대 기다리는 중":Mathf.CeilToInt(_countdown)+" 초 후 출발"):_caught?"호랑이 검거 성공":"까치 탈출 성공";
            Text(x+83,y+106,486,59,result,30,_over?(_caught?Gold:Mint):Light,true,TextAnchor.MiddleCenter);
            Text(x+83,y+170,486,55,!_over?"1.35 m 안에서 0.16초 유지    /    60초 도주":_hosting?"R   재경기       Tab   바꿔서 재경기":"호스트가 다음 경기를 준비 중이에요",18,Sub,true,TextAnchor.MiddleCenter);
        }
        Panel(18,H-60,841,42,Card,9);
        Text(33,H-60,815,42,"Shift  달리기     Space  점프 · 벽타기     F  넘기 · 슬라이딩 · 낙법     V   1·3인칭    B   추적    Option   보기      N   연결 종료",15,Light,true);
    }
}
