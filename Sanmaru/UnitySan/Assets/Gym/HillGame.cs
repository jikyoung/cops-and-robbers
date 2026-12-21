using System;
using UnityEngine;

public partial class ParkourLab {
    bool _hill;
    int _gate36;
    static readonly Vector3[] Entry36={
        new Vector3(20.9f,5.6f,-14.4f),new Vector3(-27.5f,0,-21),
        new Vector3(21.25f,9.6f,18.5f),new Vector3(0,5.6f,-11.3f),
        new Vector3(-28.5f,0,-5.43f),new Vector3(21.25f,0,-20.45f),
        new Vector3(.61f,5.6f,4.4f)
    };
    static readonly float[] Faces36={-90,90,180,0,90,0,0};
    static readonly string[] Spots36={"시장 지붕","외곽 순환길","채석장 놀이터","감나무 마당","청실 봉제","시장 아래","맞은벽"};
    static readonly string[] Hints36={
        "나무다리로 직진    /    민트 옥상 끝에서 Space로 건너뛰기",
        "노란 선을 따라 시장 지나 왼쪽 계단으로    /    놀이터 뒤로 한 바퀴",
        "정면 돌계단으로 내려가 지붕 끝에서 오른쪽으로",
        "감나무 오른편을 지나 맞은벽 또는 주황 난간 계단으로",
        "유리 다리 아래 공방 통과    /    오른쪽은 달동네, 왼쪽은 마당",
        "매대 사이로 달려 왼쪽 골목으로    /    계단으로 마당 복귀",
        "앞으로 달리다 주황 선에서 Space 유지    /    오른벽을 디딜 때 A"
    };
    void EnterHill(string[] args,int test){
        _hill=true;_checking=test>=0;_follow=_firstPerson=_dual=_map=false;
        var old=shutter.transform.parent.gameObject;
        var city=new TailorStreet(old.GetComponent<MeshRenderer>().sharedMaterial,signPaint);
        old.SetActive(false);runLane.SetActive(false);
        city.BuildHill();
        shutter=null;
        foreach(var player in _players)player.SetContacts(null,city.Ledges);
        HillStart(0,1);
        Debug.Log("HILL READY 3.6 Tiger + Magpie / "+city.Village.GetComponentsInChildren<Collider>().Length+" colliders");
        int perf=Array.IndexOf(args,"-hillBench");
        if(perf>=0){_checking=true;SetPacing(true);StartCoroutine(HillBench());}
        else if(test>=0)StartCoroutine(HillVerify(args[test+1]));
        else if(Array.IndexOf(args,"-duelTestHost")>=0||Array.IndexOf(args,"-duelTestGuest")>=0)AutoDuel(Array.IndexOf(args,"-duelTestHost")>=0);
    }
    void HillStart(int index,int role){
        _gate36=index;_who=role;_chase=_started=_caught=_rear=_over=_map=_settings=false;
        _cursorReleased=false;_lookOffset=_lookVertical=_noteTime=0;
        ClearHands();ApplyLevel(FinalLevel);
        _yaw=Faces36[index];_pitch=_firstPerson?4:index==0?16:12;
        _snap=true;Reframe();HideBody(-1);
        for(int i=0;i<2;i++){
            var p=_players[i];
            p.playerSteering=i==role;
            p.Model.gameObject.SetActive(i==role);
            p.ResetAt(Entry36[index]);p.yaw=_yaw;p.Draw(0);
        }
        _players[0].Ignore(_players[1]);CameraStep(0);
    }
    void HillInput(){
        if(_map&&Down(KeyCode.N))HillMap(false);
        if(LinkUpdate()||_checking||!Application.isFocused)return;
        if(Down(KeyCode.Escape)){
            if(_map){HillMap(false);return;}
            if(Cursor.lockState==CursorLockMode.Locked){Grab(false);_cursorReleased=true;return;}
            if(!Application.isEditor)Application.Quit();
            return;
        }
        if(Down(KeyCode.H)){_hide=!_hide;if(_map)HillCamera();}
        if(Down(KeyCode.G))ToggleScreen();
        if(Down(KeyCode.M)){HillMap(!_map);return;}
        int next=_gate36;
        bool reset=Down(KeyCode.R)||Down(KeyCode.Tab);
        for(int i=0;i<Entry36.Length;i++)if(Down((KeyCode)((int)KeyCode.Alpha1+i))){next=i;reset=true;}
        if(reset){
            if(_map)HillMap(false);
            HillStart(next,Down(KeyCode.Tab)?1-_who:_who);return;
        }
        if(_map)return;
        float dt=Mathf.Min(Time.deltaTime,.077f);
        _noteTime-=dt;
        PlayerControls(dt);
        if(Selected.Position.y< -1f)HillStart(_gate36,_who);
    }
    bool _beforeMap36;
    void HillMap(bool on){
        _map=on;_snap=true;
        RenderSettings.fog=!on;
        QualitySettings.shadowDistance=on?122:40;
        if(on){Grab(false);_beforeMap36=_hide;_hide=false;}else _hide=_beforeMap36;
        CameraStep(0);
    }
    void HillCamera(){
        view.orthographic=true;
        view.orthographicSize=_hide?Mathf.Max(22.25f,36.1f/view.aspect):Mathf.Max(29.2f,38.35f/view.aspect);
        var q=Quaternion.Euler(_hide?31:53,0,0);
        view.transform.SetPositionAndRotation(new Vector3(0,_hide?5.92f:5,.5f)+q*Vector3.back*88,q);
    }
    Vector2 HillPixel(Vector3 pt){
        var p=view.WorldToViewportPoint(pt);
        return new Vector2(p.x*W,(1-p.y)*H);
    }
    void HillPath(Vector3 a,Vector3 b,Color col,float width=5){
        Vector2 p=HillPixel(a),v=HillPixel(b)-p;
        var matrix=GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg,p*U);
        Panel(p.x-1,p.y-width/2-1,v.magnitude+2,width+2,Navy,2);
        Panel(p.x,p.y-width/2,v.magnitude,width,col,2);
        GUI.matrix=matrix;
    }
    void HillLabel(Vector3 pos,string label){
        var p=HillPixel(pos);
        Panel(p.x-58,p.y-15,116,30,Navy,6);
        Text(p.x-58,p.y-15,116,30,label,14,Light,true,TextAnchor.MiddleCenter);
    }
    void HillOverlay(){
        if(_lobby||_linked){DuelPanel();return;}
        if(_map){
            var corners=new[]{new Vector3(-28.5f,0,-21),new Vector3(28.5f,0,-21),new Vector3(28.5f,0,4),new Vector3(28.5f,9.6f,19),new Vector3(28.5f,9.6f,22.4f),new Vector3(-28.5f,9.6f,22.4f),new Vector3(-28.5f,9.6f,19),new Vector3(-28.5f,0,4)};
            for(int k=0;k<corners.Length;k++)HillPath(corners[k],corners[(k+1)%corners.Length],Gold);
            var bend=new Vector3(21.25f,5.6f,-14.4f);
            HillPath(Entry36[2],new Vector3(21.25f,5.6f,9),Mint);
            HillPath(new Vector3(21.25f,5.6f,9),bend,Mint);
            HillPath(bend,new Vector3(1,5.6f,-14.4f),Mint);
            HillPath(new Vector3(1,5.6f,-14.4f),new Vector3(-3,5.6f,-14.4f),Mint);
            HillPath(new Vector3(-4.5f,4.56f,-14.4f),new Vector3(-12.5f,4.56f,-14.4f),Mint);
            HillPath(new Vector3(-14,3.4f,-14.4f),new Vector3(-19,3.4f,-14.4f),Mint);
            HillLabel(new Vector3(-5,6,0),"4   감나무 마당");
            HillLabel(new Vector3(-19,5,1),"5   청실 봉제");
            HillLabel(new Vector3(0,10,18),"3   놀이터");
            HillLabel(new Vector3(16,5,0),"6   시장 아래");
            HillLabel(new Vector3(16,5,-10),"1   지붕 다리");
            HillLabel(new Vector3(-9,4,-10.1f),"달동네 옥상");
            HillLabel(new Vector3(-4,7,11),"7   맞은벽");
            var mark=HillPixel(Selected.Position);
            Panel(mark.x-10,mark.y-10,20,20,Light,10);Panel(mark.x-7,mark.y-7,14,14,Color.red,7);
            Panel(18,19,191,182,Navy);
            Text(34,28,169,30,"감나무 고개   3.6",20,Light,true);
            Text(34,63,160,26,"1   지붕 연결로",16,Mint,true);
            Text(34,93,165,26,"2   외곽 순환길",16,Gold,true);
            Text(34,124,162,25,"H   조감도",15,Light);
            Text(34,155,162,25,"M   달리기로 복귀",15,Light);
            return;
        }
        Panel(20,19,325,53,Navy);
        Panel(20,19,5,53,Accent,3);
        Text(38,21,151,48,"감나무 고개   3.6",18,Light,true);
        Text(190,21,155,48,_gate36+1+"   "+Spots36[_gate36],16,Accent,true);
        Panel(W-277,19,257,53,Navy);
        Text(W-260,21,140,48,"Tab   "+_names[_who],16,Accent,true);
        Right(W-132,21,94,48,_fpsText,15,Light,true);
        if(Selected.Speed<.3f){
            Panel(20,H-118,641,98,Navy,11);
            Text(37,H-111,608,27,Hints36[_gate36],17,Accent,true);
            Text(37,H-79,614,23,"1  다리    2  외곽    3  놀이터    4  마당    5  공장    6  시장    7  맞은벽",15,Light,true);
            Text(37,H-51,610,24,"Shift  달리기    Space  점프·매달리기    F  넘기    G  전체 화면    N  1대1",14,Sub);
        }
        Panel(W-291,H-60,271,40,Navy);
        Text(W-276,H-60,255,40,"M  지도     R  재시작     H  숨기기",15,Light,true);
        if(_noteTime>0)Text(W/2-200,85,400,32,_note,17,Light,true,TextAnchor.MiddleCenter);
        ImpactHud();
    }
}
