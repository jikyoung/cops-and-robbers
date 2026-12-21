using System;
using UnityEngine;

public partial class ParkourLab {
    bool _hill;
    int _gate36;
    static readonly Vector3[] Entry36={
        new Vector3(-6,0,-24.5f),new Vector3(-6,0,-6.6f),new Vector3(8,4.8f,5.25f),
        new Vector3(-13.65f,8.8f,3.65f),new Vector3(5,4.8f,13.92f),new Vector3(4,15.6f,24.6f),
        new Vector3(-10.4f,9.2f,24.65f),new Vector3(14.93f,0,-12.5f),new Vector3(-21,0,-5.92f),new Vector3(26.95f,0,14.34f),
        new Vector3(17.62f,0,9.23f),new Vector3(2.79f,15.6f,19.14f),
        new Vector3(35.65f,7.51f,7.16f),new Vector3(-23.91f,.368f,-9.88f)
    };
    static readonly float[] Faces36={0,49,90,0,0,180,90,0,-150,-90,-90,135,180,180};
    static readonly string[] Spots36={"남문시장","재단실","봉제실","공장 옥상","전망대 입구","정상","서쪽 옥상","철교 아래","감나무 마당","벽차기","계단 옆","낙하 잡기","주택 옥상","돌담"};
    static string SpotKey(int i)=>i==12?"-":i==13?"=":i==10?"[":i==11?"]":((i+1)%10).ToString();
    string Guide37(){
        var p=Selected.Position; float x=p.x,y=p.y,z=p.z;
        if(_gate36>=12&&(p-Entry36[_gate36]).sqrMagnitude<.5f)return "W + Space 동시에   /   매달리면 Space로 올라가거나 F로 놓기";
        if(x>16.47f&&x<19.1f&&z>6&&z<12.4f&&y<1)return "계단 옆면으로 W + Space 유지   /   양손을 짚고 올라서기";
        if(x>1&&x<6&&z>18&&z<21.6f&&y>15.3f)return "W + Space 동시 입력   /   옥상 끝을 잡으면 Space로 올라가기";
        if(x>17.6f&&x<30.4f&&z>=13&&z<15.57f&&y<4.7f)return "흰 화살표로 나가기   /   주황 선에서 Space 유지 + 양쪽 벽 번갈아 차기";
        if(z>18.5f&&x>-5.6f&&x<11){
            if(y>15.32f)return "정상에서 동쪽 철교로 건너가면 염색집 옥상까지 내려갈 수 있어요";
            if(y<7.6f&&x>3&&z<21)return "표지판 앞에서 왼쪽으로 꺾어 주황색 나선계단을 따라가세요";
            return "나선계단을 한 바퀴 돌아 난간이 끝나는 곳에서 안쪽으로";
        }
        if(z>18.5f&&x<-5.6f)return "민트색 옥상 끝에서 주황색 전망대 중간 발판으로 달려서 점프";
        if(z>=13.6f&&y<7.55f)return "전망대 표지판 쪽 돌계단을 올라 왼쪽으로";
        if(z>=10&&x>18&&y>8.45f)return "윗집 계단과 철교는 전망대 정상으로, 아래쪽은 염색집으로";
        if(x<-16.2f&&y<4.8f)return "공장 옆문으로 들어가거나 감나무 옆 골목 계단을 따라 윗길로";
        if(x>18.7f&&y>3.7f)return "창가 계단을 올라 옥상으로   /   짧은 철교를 건너 봉제실로";
        if(x>11.7f&&x<16&&z>-5.33f&&z< -2.5f)return "공장 쪽으로 돌아 Space를 길게 눌러 차양으로   /   놓았다 다시 눌러 옆창으로";
        if(x>12&&y<4.6f)return "철교 아래로 직진하면 전망대 방향   /   바깥 철계단은 염색집으로";
        if(y>=8.46f&&x>=-16.3f)return "서쪽 옥상 주황 선에서 Shift + Space로 건너뛰기   /   북쪽은 전망대";
        if(x<-17.7f&&z>6&&y>6)return "북쪽 옥상 끝에서 건너뛴 뒤 오른쪽 지붕으로   /   주황 선이 도약 지점";
        if(y>=4.53f)return "뒷문은 전망대, 안쪽 계단은 옥상, 동쪽 철교는 염색집으로";
        if(z<-10)return "정면 청실봉제 셔터 안으로 달려 들어가 오른쪽 계단을 올라요";
        if(y>=2.15f)return "중층에서 왼쪽으로 돌아 계단을 한 번 더 오르면 봉제실이에요";
        return "재단실 중앙 계단을 두 번 올라 봉제실로   /   양옆은 골목으로";
    }
    void EnterHill(string[] args,int test){
        _hill=true;_checking=test>=0;_follow=_firstPerson=_dual=_map=false;
        var old=shutter.transform.parent.gameObject;
        var city=new TailorStreet(old.GetComponent<MeshRenderer>().sharedMaterial,signPaint);
        old.SetActive(false);runLane.SetActive(false);
        city.BuildQuarter();view.farClipPlane=200;
        shutter=null;
        var decks=city.Ledges;
        city.Edges373.UnionWith(decks);
        foreach(var player in _players){
            player.SetContacts(null,decks);
            player.GripSurfaces=city.Edges373;
            player.StoneTreads=city.StoneTreads;
        }
        HillStart(Array.IndexOf(args,"-startEdge")>=0?12:Array.IndexOf(args,"-startGrip")>=0?10:Array.IndexOf(args,"-startWall")>=0?9:0,1);
        Debug.Log("HILL READY 3.7.3 Tiger + Magpie / "+city.Village.GetComponentsInChildren<Collider>().Length+" colliders");
        int perf=Array.IndexOf(args,"-hillBench");
        if(perf>=0){_checking=true;SetPacing(true);StartCoroutine(HillBench());}
        else if(test>=0)StartCoroutine(HillVerify(args[test+1]));
        else if(Array.IndexOf(args,"-duelTestHost")>=0||Array.IndexOf(args,"-duelTestGuest")>=0)AutoDuel(Array.IndexOf(args,"-duelTestHost")>=0);
    }
    void HillStart(int index,int role){
        _gate36=index;_who=role;_chase=_started=_caught=_rear=_over=_map=_settings=false;
        _cursorReleased=false;_lookOffset=_lookVertical=_noteTime=0;
        ClearHands();ApplyLevel(FinalLevel);
        _yaw=Faces36[index];_pitch=_firstPerson?4:(index==5||index==11)?37:index>=12?21:index==10?14:index==0?5:index==4?1:11;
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
        for(int i=0;i<Entry36.Length;i++)if(Down(i==12?KeyCode.Minus:i==13?KeyCode.Equals:i==10?KeyCode.LeftBracket:i==11?KeyCode.RightBracket:(KeyCode)((int)KeyCode.Alpha0+(i+1)%10))){next=i;reset=true;}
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
        QualitySettings.shadowDistance=on?146:42;
        if(on){Grab(false);_beforeMap36=_hide;_hide=false;}else _hide=_beforeMap36;
        CameraStep(0);
    }
    void HillCamera(){
        view.orthographic=true;
        view.orthographicSize=_hide?Mathf.Max(26.4f,36.95f/view.aspect):Mathf.Max(35.75f,43f/view.aspect);
        var q=Quaternion.Euler(_hide?33:58,0,0);
        view.transform.SetPositionAndRotation(new Vector3(0,_hide?7.24f:6.75f,0)+q*Vector3.back*88,q);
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
            var path=new[]{Entry36[0],new Vector3(-6,0,-4),new Vector3(1,2.4f,-4),
                new Vector3(8,2.4f,-4),Entry36[2],new Vector3(5,4.8f,8),Entry36[4],new Vector3(5,7.2f,19.6f)};
            for(int j=1;j<path.Length;j++)HillPath(path[j-1],path[j],Mint,4);
            var p=path[path.Length-1];
            for(int j=1;j<=24;j++){
                float a=j*Mathf.PI/12; var q=new Vector3(4-5*Mathf.Sin(a),7.2f+j*.35f,24.6f-5*Mathf.Cos(a));
                HillPath(p,q,Mint,3);p=q;
            }
            HillPath(p,Entry36[5],Mint,3);
            var cut=new[]{Entry36[7],new Vector3(15,0,4),new Vector3(15,4.8f,14.45f),Entry36[4]};
            for(int j=1;j<cut.Length;j++)HillPath(cut[j-1],cut[j],Gold,4);
            HillPath(new Vector3(4,15.6f,26.9f),new Vector3(22.68f,15.6f,26.9f),Gold,4);
            HillPath(new Vector3(22.68f,15.6f,26.9f),new Vector3(22.68f,8.8f,9),Gold,4);
            HillPath(new Vector3(-14,8.8f,10),new Vector3(-21,7.6f,10),Mint,4);
            HillPath(new Vector3(-21,7.6f,10),new Vector3(-21,8.25f,21.5f),Mint,4);
            HillPath(new Vector3(-21,8.25f,21.5f),new Vector3(-11,9.2f,24.6f),Mint,4);
            HillPath(Entry36[6],new Vector3(-1,9.4f,24.6f),Mint,4);
            for(int i=0;i<10;i++)HillLabel(Entry36[i]+(i==4?Vector3.left*5:i==0?Vector3.left*7:i==5?Vector3.left*4:i==6?Vector3.left*5:i==7?Vector3.right*4:Vector3.left*2.5f),((i+1)%10)+"  "+Spots36[i]);
            HillLabel(new Vector3(25,8.8f,4),"쪽빛 염색집");
            var mark=HillPixel(Selected.Position);
            Panel(mark.x-10,mark.y-10,20,20,Light,10);Panel(mark.x-7,mark.y-7,14,14,Color.red,7);
            Panel(18,19,191,182,Navy);
            Text(34,28,169,30,"창신동 봉제골 3.7.3",17,Light,true);
            Text(34,63,160,26,"공장 안 · 옥상",16,Mint,true);
            Text(34,93,165,26,"골목 · 동쪽 철교",16,Gold,true);
            Text(34,124,162,25,"H   조감도",15,Light);
            Text(34,155,162,25,"M   달리기로 복귀",15,Light);
            return;
        }
        Panel(20,19,325,53,Navy);
        Panel(20,19,5,53,Accent,3);
        Text(36,21,159,48,"창신동 봉제골 3.7.3",16,Light,true);
        Text(198,21,145,48,SpotKey(_gate36)+"   "+Spots36[_gate36],16,Accent,true);
        Panel(W-277,19,257,53,Navy);
        Text(W-260,21,140,48,"Tab   "+_names[_who],16,Accent,true);
        Right(W-132,21,94,48,_fpsText,15,Light,true);
        var p371=Selected.Position;
        bool shaft=p371.x>25.15f&&p371.x<29.9f&&p371.z>13&&p371.z<16.95f&&(p371.y<4.72f||Selected.RunningWall);
        if(Selected.Hanging&&!shaft){
            Panel(W/2-191,80,382,39,Navy,9);
            Text(W/2-184,80,368,39,"가장자리 잡기    ·    Space 올라가기    F 놓기",16,Gold,true,TextAnchor.MiddleCenter);
        }
        if(shaft){
            string prompt=Selected.Hanging?"Space 유지    ·    턱 잡고 올라서기":Selected.RunningWall?(p371.y>4.73f?"한 번 더 반대로 차면 옥상   ·   놓으면 윗길":"지금 반대쪽으로!    ·    Space 유지"):"Space 유지   ·   0번 시점 D → A → D    /    한 번 더 A는 옥상";
            Panel(W/2-263,80,526,39,Navy,9);
            Text(W/2-256,80,512,39,prompt,16,Gold,true,TextAnchor.MiddleCenter);
        }
        if(Selected.Speed<.3f&&!Selected.OnWall){
            Panel(20,H-155,499,33,Navy,8);
            Text(37,H-153,457,29,"[ 계단 옆면      ] 전망대 낙하       − 주택 옥상      = 돌담",14,Gold,true);
            Panel(20,H-118,641,98,Navy,11);
            Text(37,H-111,608,27,Guide37(),17,Accent,true);
            Text(37,H-79,624,23,"1 시장   2 재단실   3 봉제실   4 옥상   5 전망대   6 정상   7 서쪽   8 철교   9 마당   0 벽차기",13,Light,true);
            Text(37,H-51,610,24,"WASD  이동    Shift  달리기    Space  점프·매달리기    F  넘기    G  전체 화면    N  1대1",14,Sub);
        }
        Panel(W-291,H-60,271,40,Navy);
        Text(W-276,H-60,255,40,"M  지도     R  재시작     H  숨기기",15,Light,true);
        if(_noteTime>0)Text(W/2-200,85,400,32,_note,17,Light,true,TextAnchor.MiddleCenter);
        ImpactHud();
    }
}
