using UnityEngine;
public partial class ParkourLab
{
    void ContactText(RunnerMotor r,ref string key,ref string msg){
        if(r.Stunned){key="높은 곳 착지";msg="바로 방향을 바꿀 수 있어요   /   속도를 살리려면 착지 직전 F";}
        else if(r.Bumped){key="셔터 충돌";msg="뒤로 물러나 다시 달리세요   /   주황 선에서 F를 눌러 몸을 먼저 낮추세요";}
        else if(r.Ticking){key="틱택";msg=_station==14?"W + A + Space 유지   /   맞은벽의 청록 턱 잡기":r.TicAge<RunnerMotor.PushTime?"한 발로 벽 딛기   /   나갈 방향을 눌러요":"벽을 밀고 도약   /   방향키로 착지 조절";}
        else if(r.RollWindow){key="F   낙법";msg="선택 동작   /   착지할 때 속도를 유지해요";}
    }
    void ImpactHud(){
        if(_map||_settings||_lobby||_chase&&_over)return;
        var r=Selected;
        if(_drill==1&&r.Ticking&&!_ended)return;
        if(!r.Stunned&&!r.Bumped&&!r.RollWindow&&!r.Rolling&&!r.Ticking)return;
        float x=W*.5f-119,y=H*.24f;
        bool hit=r.Stunned||r.Bumped;
        var c=hit?Gold:Mint;
        string title=r.Stunned?"착지    ·    속도 회복 중":r.Bumped?"셔터에 막힘   ·   뒤로 이동":r.Ticking?"틱택   ·   한 발 벽차기":r.Rolling?"낙법 성공":"F   낙법으로 속도 유지";
        Panel(x,y,238,44,Navy,10);
        Text(x,y,238,40,title,16,c,true,TextAnchor.MiddleCenter);
        if(r.Stunned)Panel(x+10,y+36,218*(1-r.StunLeft/RunnerMotor.StunSpan),4,c,2);
    }
}
