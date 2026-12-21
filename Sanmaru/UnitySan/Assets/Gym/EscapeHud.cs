using UnityEngine;
public partial class ParkourLab {
    static readonly string[] Changes354={"원래 동작","빠른 발 떼기","방향 반동","반동 + AI 지연"};
    void EscapeHud(){
        bool cop=_who==0;
        var c=Accent;
        var a=Selected;var p=a.Position;
        Panel(18,18,742,54,Navy,12);
        Text(35,19,284,52,"재봉골   3.5.6     /     6   검거 비교",19,Light,true);
        Text(371,19,103,52,"J    출발 간격",15,Sub,true);
        for(int i=0;i<GapOrder.Length;i++){
            int gi=GapOrder[i];
            if(Button(475+i*70,26,64,38,Gaps[gi]+" m",gi==_gapIndex,c,16)){StartEscape(_who,gi,_level);return;}
        }
        Panel(W-309,18,291,54,Navy,12);
        if(Button(W-301,26,164,38,cop?"Tab    호랑이 경찰":"Tab    까치 도둑",true,c,16)){StartEscape(1-_who,_gapIndex,_level);return;}
        if(Button(W-129,26,103,38,"R   재시작",false,c)){StartEscape(_who,_gapIndex,_level);return;}
        Panel(18,84,226,125,Navy,12);
        Text(34,91,140,27,"남은 시간",14,Sub,true);
        Right(133,91,95,27,"수평 거리",14,Sub,true);
        Text(33,115,116,37,_left.ToString("F2")+" 초",24,Light,true);
        Right(129,115,99,37,_endLead.ToString("F2")+" m",22,_touch>0?Gold:Light,true);
        Text(34,156,150,29,_seen?"시야 연결":"시야 차단",15,_seen?Sub:Mint,true);
        Right(118,156,110,29,Hands?"손 뻗기  "+_attempts355+"회":"검거  "+Mathf.Min(100,Mathf.FloorToInt(_touch/TagTime*100))+"%",15,Gold,true);
        Panel(34,188,194,6,Field,3);
        if(Hands)Panel(34,188,194*(1-_cool355/RecoverTime),6,_cool355>0?Sub:Gold,3);
        else if(_touch>0)Panel(34,188,194*Mathf.Min(1,_touch/TagTime),6,Gold,3);
        Panel(W-274,84,256,cop?92:53,Navy,10);
        if(Button(W-266,92,240,36,"L     "+_level+"    "+Changes354[_level]+(_level==FinalLevel?"   기본":""),false,c)){
            StartEscape(_who,_gapIndex,(_level+1)%4);return;
        }
        if(cop&&Button(W-266,132,240,36,"K     까치 경로     "+(_rivalWall?"맞은벽":"직진 · 계단"),false,c)){
            _rivalWall=!_rivalWall;StartEscape(_who,_gapIndex,_level);return;
        }
        if(_ended){
            float x=W/2-242,y=H-265;
            Panel(x,y,484,196,Navy,15);
            string title=_caught?cop?"검거 성공":"호랑이에게 잡혔어":_escapedGate?cop?"까치가 빠져나갔어":"셔터 탈출 성공":"시간 종료   ·   미통과";
            Text(x+22,y+15,340,42,title,25,_caught?Gold:Mint,true);
            Right(x+330,y+17,132,38,(EscapeTime-_left).ToString("F2")+" 초",20,Light,true);
            string move=_triggeredCut?"반동 성공":_atKick>=0?"일반 벽밟기":"지상 이동";
            Text(x+22,y+64,446,29,Hands?"손 뻗기  "+_attempts355+"회     헛손질  "+_miss355+"회     "+_reason355:"까치    "+move+(_caught?"    /    검거 지점    "+_caughtAt:""),17,Light,true);
            string info=_kickTime<0?"시야가 끊긴 시간    "+_blind.ToString("F2")+" 초":"벽을 찬 순간   "+_kickLead.ToString("F2")+" m     →     0.5초 뒤   "+_kickTime.ToString("F2")+" m";
            Text(x+22,y+96,448,29,info,16,Sub,true);
            if(Button(x+20,y+140,214,40,"R    같은 조건 다시",true,c,16)){StartEscape(_who,_gapIndex,_level);return;}
            if(Button(x+248,y+140,216,40,"Tab    역할 바꾸기",false,c,16)){StartEscape(1-_who,_gapIndex,_level);return;}
        }else{
            string cue;string step;Vector3 target;string pin;
            if((!cop||_rivalWall)&&a.climbs==0&&p.x<7.75f&&a.ticCount==0){
                step="01    벽밟기";target=LineB;pin="주황 선   Space";
                cue="Shift + W로 달려서 주황 선에서 Space 유지    →    오른벽을 디딜 때 A 추가";
                if(p.x>4.18f){target=LipB;pin="왼쪽 턱 잡기";cue="Space를 누른 채 W + A로 왼쪽 턱을 잡아 올라가세요";}
            }else if(a.OnWall||a.ticCount>0&&a.climbs==0&&p.y>.48f){
                step=a.CleanKick?"반동 성공":"턱 잡기";target=TakeB;pin="다음 점프";
                cue="위로 올라갈 때까지 W + A + Space 유지    →    올라선 뒤 A와 Space 떼기";
            }else if(a.climbs>0&&p.x<12.5f&&p.y>2.3f){
                step="02    하역대";target=DeckB;pin="하역대 착지";
                cue="주황 선에서 다시 Space    →    W + A로 하역대에 착지";
            }else if(p.x<13.7f){
                step=cop?"경찰 추격":"계단 우회";target=new Vector3(14.3f,.12f,-10.7f);pin="계단 입구";
                cue=cop?(_rivalWall?"Shift + W로 추격    →    주황 선에서 Space 유지, 오른벽을 디딜 때 A 추가":"Shift + W로 추격    →    계단에서 왼쪽으로 꺾어 셔터 앞을 막으세요"):"직진 후 계단에서 왼쪽으로 꺾어 하역대로 올라가세요";
            }else{
                step=cop?"앞길 차단":"03    셔터";target=Route352[3];pin="실가게 셔터";
                cue=cop?"셔터 앞을 선점하세요    ·    "+HandTip355():"하역대 끝에서 왼쪽으로 꺾기    →    실가게 셔터 바로 앞에서 F 슬라이딩";
            }
            bool straight=cop&&!_rivalWall&&p.x<13.7f&&a.ticCount==0;
            if(straight){
                step="직선 추격";
                cue=Hands?"Shift + W로 추격    →    가까이서 좌클릭 또는 Z    ·    헛손질 후 0.4초 대기":"Shift + W로 추격    →    까치에게 1.35 m 이내로 0.16초 붙으면 자동 검거";
            }
            var pt=RoutePoint(target);
            if(!straight&&view.WorldToViewportPoint(target).z>0&&pt.x>91&&pt.x<W-91&&pt.y>230&&pt.y<H-140)
                MapAnchor(target,pt.x>W*.64f?-140:140,-51,pin,true);
            Panel(18,H-126,Mathf.Min(942,W-36),64,Navy,12);
            Panel(26,H-118,145,48,c,8);
            Text(26,H-118,145,48,step,17,TextInk,true,TextAnchor.MiddleCenter);
            Text(191,H-126,758,64,cue,18,Light,true);
            if(!_started){
                Panel(18,H-181,624,46,Navy,10);
                Text(34,H-181,598,46,cop?"10초 추격    /    C  자동 · 손잡기 전환     Tab  역할 교대     K  까치 경로 변경":"10초 탈출    /    이동하면 시작    ·    잡히기 전에 실가게 셔터 아래로 통과",16,c,true);
            }
        }
        Panel(18,H-53,942,37,Navy,8);
        Text(35,H-53,910,37,"1~3    코스 연습       4    20초 추격       5    자유 연습       6    검거 비교       7 / 8    60초 경찰 / 도둑       G    전체 화면       H    안내",15,Sub,true);
        if(_storageError!="")Text(22,212,410,28,_storageError,15,Gold,true);
    }
}