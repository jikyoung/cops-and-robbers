using UnityEngine;

public partial class ParkourLab
{
    // Visual markers only. Existing course gates and collision meshes are authoritative.
    static readonly Vector3[] Route352={
        new Vector3(2.95f,1.00f,-3.23f),new Vector3(8.94f,1.16f,-3.23f),
        new Vector3(15.23f,1.76f,-3.23f),new Vector3(19.49f,1.26f,4.93f)
    };
    static readonly string[] Steps352={"1   재단대    F","2   수레    Space","3   하역대    Space","4   셔터    F"};
    static readonly Vector3 Corner352=new Vector3(19.49f,.08f,-3.23f);
    Vector2 RoutePoint(Vector3 p){
        var v=view.WorldToViewportPoint(p);
        return new Vector2(v.x*W,(1-v.y)*H);
    }
    void Trace352(Vector3 from, Vector3 to){
        int n=Mathf.CeilToInt(Vector3.Distance(from,to)/.47f);
        for(int j=0;j<=n;j++){
            var pt=RoutePoint(Vector3.Lerp(from,to,(float)j/n));
            Panel(pt.x-5,pt.y-5,10,10,Navy,5);Panel(pt.x-3,pt.y-3,6,6,Gold,3);
        }
    }
    void Pin352(float x,float y,string label,bool active,float drop=37){
        var c=active?Gold:Light;
        const float w=156;
        Panel(x-2,y-drop,4,drop,Navy,2);
        Panel(x-1,y-drop,2,drop,c,1);
        Panel(x-7,y-7,14,14,Navy,7);Panel(x-4,y-4,8,8,c,4);
        Panel(x-w/2-2,y-drop-35,w+4,39,Navy,10);
        Panel(x-w/2,y-drop-33,w,35,active?Gold:Card,8);
        Text(x-w/2,y-drop-33,w,35,label,16,active?TextInk:Light,true,TextAnchor.MiddleCenter);
    }
    void Map352(){
        var start=new Vector3(-1.79f,0,-3.23f);
        Trace352(start,Corner352);Trace352(Corner352,Route352[3]);
        for(int i=0;i<4;i++){
            var pt=RoutePoint(Route352[i]);Pin352(pt.x,pt.y,Steps352[i],i==_step,54);
        }
        var turn=RoutePoint(Corner352);
        Panel(turn.x-2,turn.y,4,32,Navy,2);
        Panel(turn.x-83,turn.y+28,166,36,Navy,9);
        Text(turn.x-83,turn.y+28,166,36,"↑   왼쪽으로 꺾기",16,Light,true,TextAnchor.MiddleCenter);
        var a=RoutePoint(Selected.Position);
        Panel(a.x-10,a.y-10,20,20,Navy,10);Panel(a.x-7,a.y-7,14,14,Mint,7);
        Panel(a.x-48,a.y+18,96,32,Navy,8);
        Text(a.x-48,a.y+18,96,32,"내 위치",15,Mint,true,TextAnchor.MiddleCenter);
        Panel(24,24,502,52,Navy,12);
        Text(24,24,502,52,"1번 코스    /    재단대에서 실가게까지      M   돌아가기",18,Light,true,TextAnchor.MiddleCenter);
        Panel(W/2-362,H-86,724,54,Navy,12);
        Text(W/2-362,H-86,724,54,_attempt&&!_ended?"기록 측정 중    ·    M으로 복귀하거나 R로 다시 시작하세요":"수레와 하역대에 각각 착지하세요. 하역대 끝에서 내려와 왼쪽 셔터로 달리세요.",17,Light,true,TextAnchor.MiddleCenter);
    }
    // Preview the next move while crossing the current obstacle. This never awards a gate.
    int GuideStage352(){
        var r=Selected;var p=r.Position;
        if(_step==0&&r.vaulting)return 1;
        if(!r.grounded&&Mathf.Abs(p.z+3.23f)<2){
            if(_step==1&&p.x>=7.3f&&p.y>1)return 2;
            if(_step==2&&p.x>=13.25f&&p.y>1.65f)return 3;
        }
        return _step;
    }
    void Next352(){
        if(_ended||_step>3)return;
        var p=Selected.Position;
        int step=GuideStage352();
        bool corner=step==3&&p.x<18.45f&&p.z< -1;
        if(step==3&&Selected.Low)return;
        Vector3 goal=corner?Corner352:Route352[step];
        var loc=view.transform.InverseTransformPoint(goal);
        var at=RoutePoint(goal);
        string title=corner?"←   끝에서 왼쪽":Steps352[step];
        float line=step==0?1.82f-p.x:step==1?5.48f-p.x:step==2?10.12f-p.x:3.45f-p.z;
        bool lane=step==3?Mathf.Abs(p.x-19.49f)<2.1f:Mathf.Abs(p.z+3.23f)<2;
        bool cue=lane&&!corner&&line<1.6f&&line>-.47f;
        if(cue||corner){
            // Stay visible even when a first-person player can no longer see the floor stripe.
            float x=W/2-160,y=H*.235f;
            Panel(x-2,y-2,324,42,Navy,11);
            Panel(x,y,320,38,Gold,9);
            Text(x,y,320,38,corner?"하역대 끝에서  ←  왼쪽":title+"   ·   주황 선",17,TextInk,true,TextAnchor.MiddleCenter);
            return;
        }
        bool behind=loc.z<.20f;
        if(behind||at.x<110||at.x>W-110){
            bool left=loc.x<0;
            float x=left?26:W-220;
            Panel(x,H*.46f,194,40,Navy,9);
            Text(x,H*.46f,194,40,(left?"←   ":"")+title+(left?"":"   →"),17,Gold,true,TextAnchor.MiddleCenter);
        }else if(at.y>130&&at.y<H-100){
            float drop=Mathf.Clamp(141-loc.z*4,70,118);
            Pin352(at.x,at.y,title,true,Mathf.Min(at.y-123,drop));
        }
        if(!_attempt){
            float x=W/2-288,y=H-166;
            Panel(x,y,576,43,Navy,12);
            Text(x,y,576,43,"재단대   →   수레   →   하역대   →   왼쪽 셔터       M   경로 지도",17,Light,true,TextAnchor.MiddleCenter);
        }
    }
    void ViewHud352(){
        float x=W-319,y=H-114;
        Panel(x,y,301,97,Navy,11);
        string mode=EyeView?"1인칭":_follow?"자동 추적":"어깨 시점";
        Text(x+14,y+6,108,35,mode,17,Gold,true);
        if(Button(x+127,y+8,162,32,EyeView?"V    3인칭으로":"V    1인칭으로",false,Light,15)){ToggleEyes();if(!_follow)Grab(true);}
        Text(x+14,y+40,280,26,_follow?"우클릭 회전    ·    Option 뒤 보기":EyeView?"마우스 회전    ·    Option 둘러보기":"Q/E  어깨 전환    ·    Option 둘러보기",14,Light,true);
        Text(x+14,y+65,280,24,_follow?"B   어깨 시점으로": "B   자동 추적     ·     Esc   마우스 해제",14,Sub);
    }
}
