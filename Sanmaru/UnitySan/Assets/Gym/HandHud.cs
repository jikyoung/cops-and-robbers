using UnityEngine;
public partial class ParkourLab {
    bool HudPoint355(){
        var pt=Input.mousePosition;float y=(Screen.height-pt.y)/Mathf.Max(_uiScale,.1f);
        return y<90||(pt.x<280*_uiScale&&y<395)||pt.x>(Screen.width-320*_uiScale)&&y<450;
    }
    string Previous355(bool hand){
        for(int i=_runs.Count-1;i>=0;i--){
            var r=_runs[i];
            if(r.mode!="escape10"||r.outcome=="reset"||r.role!=_who||r.variant!=_level||
                r.gap!=Gaps[_gapIndex]||r.captureRule!=(hand?"hand":"auto")||
                (_who==0&&r.rivalWall!=_rivalWall))continue;
            return (r.outcome=="caught"?"검거":r.outcome=="escaped"?"탈출":"만료")+"  "+r.seconds.ToString("F2")+"초";
        }
        return "기록 없음";
    }
    string HandTip355()=>_who==0?(Hands?"까치의 등을 향해 달리다 손이 닿을 때 좌클릭 또는 Z":"높이 차가 작은 1.35 m 안에서 0.16초 붙기"):
        Hands?"호랑이가 가까워지면 방향을 꺾어 손을 피하세요":"호랑이가 0.16초 붙기 전에 거리를 벌리세요";
    void CaptureHud355(){
        bool police=_who==0;bool hand=Hands;float y=EscapeDrill?219:_drill==3?255:InYardChase?309:228;
        float width=EscapeDrill?226:250;
        bool compare=EscapeDrill&&(!_started||_over);
        Panel(18,y,width,compare?153:78,Navy,10);
        Text(33,y+4,width-24,27,"C    검거 방식 전환",15,Sub,true);
        float bw=(width-24)/2;
        if(Button(26,y+32,bw,37,"A   자동",!hand,Mint,16)&&hand){SwitchHands();return;}
        if(Button(34+bw,y+32,bw,37,"B   손으로 잡기",hand,Gold,14)&&!hand){SwitchHands();return;}
        if(compare){
            Text(33,y+75,191,20,"같은 조건의 최근 결과",13,Sub);
            Text(33,y+96,90,23,"A  자동",15,Mint,true);Right(101,y+96,127,23,Previous355(false),15,Light,true);
            Text(33,y+120,90,23,"B  손잡기",15,Gold,true);Right(101,y+120,127,23,Previous355(true),15,Light,true);
        }
        if(_over||!_started)return;
        string cue="";
        Color tone=police?Gold:Mint;
        if(hand){
            if(_swing)cue=police?"손 뻗는 중":"손이 온다  ·  회피";
            else if(_cool355>0){cue=(police?"헛손질":"회피 기회")+"   "+_cool355.ToString("F2")+"초";tone=police?Light:Mint;}
            else if(!police&&_aiWait>0)cue="지금 방향 전환";
            else if(CanReach355())cue=police?"좌클릭  /  Z    잡기":"호랑이 접근";
            else if(_notice355>0&&_reason355!="")cue=_reason355;
            else if(Front355(Heading355(),1.92f))cue=police?"조금 더 가까이":_near<1.53f?"지금 방향 전환":"방향 전환 준비";
        }else if(_touch>0)cue=police?"검거 중":"벗어나세요";
        if(cue=="")return;
        float x=W*.5f-104,top=H*.23f;
        Panel(x-2,top-2,212,42,Navy,12);
        Panel(x,top,208,38,tone,10);
        Text(x,top,208,38,cue,17,TextInk,true,TextAnchor.MiddleCenter);
    }
}