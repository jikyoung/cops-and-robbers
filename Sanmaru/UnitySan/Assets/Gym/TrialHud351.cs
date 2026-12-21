using UnityEngine;

public partial class ParkourLab
{
    static string Seconds351(float s)=>s>0?s.ToString("F2")+"초":"—";
    readonly string[][] _guide351={
        new[]{"정면의 나무 재단대 앞 주황 선에서 F로 넘기","바닥 주황 선에서 Space로 앞쪽 나무 수레에 착지","수레 끝 주황 선에서 Space로 청록 하역대에 착지","끝에서 왼쪽으로 꺾고 셔터 앞 주황 선에서 F로 슬라이딩"},
        new[]{"주황 선에서 Space 유지 → 벽을 디딜 때 A","W로 직진 후 끝에서 Space로 하역대에 착지"},
        new[]{"첫 주황 선에서 Space를 길게 눌러 수레 오르기","앞으로 달리며 Space를 다시 길게 눌러 천막 잡기"}
    };
    void TrialHud351(){
        if(_map&&_drill<3){if(_drill==0)Map352();else Map353();return;}
        bool extraGuide=(_drill==1||_drill==2)&&!_ended;
        var cue=extraGuide?ReadCue():Cue353.Wall;
        if(_drill==0)Next352();
        if(extraGuide)Next353(cue);
        ViewHud352();
        bool chase=_drill==3, police=_who==0;
        var tone=Accent;
        Panel(18,18,742,54,Navy,12);
        Text(35,18,155,54,"재봉골  3.5.4",20,Light,true);
        for(int i=0;i<4;i++){
            if(Button(178+144*i,27,136,36,(i+1)+"  "+_drillTitles[i],_drill==i,i==3?Gold:Mint,15)){
                Start351(i,_who);return;
            }
        }
        if(Button(W-314,18,145,54,"Tab   "+_names[_who],true,tone)){Start351(_drill,1-_who);return;}
        if(Button(W-159,18,141,54,"5   자유 연습",false,Light)){ShopStart(13);return;}
        float x=18;
        Panel(x,86,258,155,Navy,12);
        Text(x+16,94,218,26,chase?"20초  /  AI 상대":_drillTitles[_drill]+"    /    개인 기록",15,tone,true);
        Text(x+15,117,180,55,(chase?_left:_clock).ToString("F2")+" 초",31,Light,true);
        Right(x+144,125,97,40,_ended?"결과":_attempt?"진행 중":"출발 대기",15,tone,true);
        Panel(x+16,173,226,4,Field,2);
        int n=chase?1:_guide351[_drill].Length;
        float ratio=chase?1-_left/SprintSeconds:(float)_step/n;
        if(ratio>0)Panel(x+16,173,226*ratio,4,tone,2);
        Text(x+16,183,230,24,chase?(_seen?"상대 거리   "+_near.ToString("F1")+" m":"시야 이탈 중"):
            "통과   "+_step+" / "+n+"       실수   "+_misses+"회",16,Light,true);
        string reminder=chase?"시야 이탈   "+_breaks+"회  ·  "+_blind.ToString("F2")+"초":_fault!=""?_fault:"기본 능력치   ·   30초 제한";
        Text(x+16,207,234,24,reminder,14,_fault==""?Sub:Gold);
        if(!_attempt||_ended){
            float y=86,b=W-278;
            Panel(b,y,260,160,Navy,12);
            Text(b+16,y+9,223,26,chase?"직전 추격  /  "+_names[_who]:"최근 5회  /  "+_names[_who],16,tone,true);
            string[] labels=chase?new[]{"결과","추격 시간","시야 이탈","최장 이탈"}:new[]{"완주 / 시도","완주 중앙값","개인 최고","재시작 포함 실수"};
            var r=_lastRun;
            string[] data=chase?new[]{r==null?"—":r.outcome=="caught"?"검거":"생존",r==null?"—":Seconds351(r.seconds),r==null?"—":r.losses+"회",r==null?"—":Seconds351(r.longest)}:
                new[]{_finished351+" / "+_count351,Seconds351(_median351),Seconds351(_pb351),(_errors351+_abortFaults)+"회"};
            for(int j=0;j<4;j++){
                Text(b+16,y+39+j*28,116,27,labels[j],15,Sub);
                Right(b+121,y+39+j*28,121,27,data[j],16,Light,true);
            }
            if(Button(b,y+169,126,38,"7   경찰 60초",false,Gold,14)){EndDrill();StartRound(0);return;}
            if(Button(b+134,y+169,126,38,"8   도둑 60초",false,Mint,14)){EndDrill();StartRound(1);return;}
        }
        if(chase&&_seen&&!_ended){
            var point=view.WorldToViewportPoint(Opponent.Position+Vector3.up*2.15f);
            if(point.z>0&&point.y>.2f&&point.y<.85f&&point.x>.06f&&point.x<.94f){
                float px=point.x*W-43,py=(1-point.y)*H-21;
                Panel(px,py,86,25,Navy,7);Text(px,py,86,25,police?"까치 AI":"호랑이 AI",14,police?Mint:Gold,true,TextAnchor.MiddleCenter);
            }
        }
        if(_ended){
            float xx=W/2-198,yy=H*.48f-73;
            Panel(xx,yy,396,162,Navy,15);
            string title=chase?(_caught?"호랑이 검거":"까치 생존"):_step!=n?"미완주":_drill!=2?"코스 완주":_cartLanded?"수레 착지":"수레 뛰어넘기";
            string detail=chase?"시야 이탈 "+_breaks+"회  ·  합계 "+_blind.ToString("F2")+"초":"실수 "+_misses+"회   /   완주 중앙값 "+Seconds351(_median351);
            Text(xx,yy+12,396,43,title+"     "+Seconds351(chase?SprintSeconds-_left:_clock),25,tone,true,TextAnchor.MiddleCenter);
            Text(xx,yy+55,396,32,detail,16,Light,true,TextAnchor.MiddleCenter);
            if(Button(xx+20,yy+102,172,41,"R    다시 달리기",true,tone)){Start351(_drill,_who);return;}
            if(Button(xx+204,yy+102,172,41,"Tab    역할 교대",false,Light)){Start351(_drill,1-_who);return;}
        }
        string help=chase?(police?"1.35m 안에서 0.16초 붙으면 검거":"담장과 모퉁이를 이용해 20초 동안 도주"):
            _step==n?"다른 코스에 도전하거나 기록을 줄여 보세요":
            _drill==2&&_overCart&&!_cartLanded?"Space를 유지해 천막 끝을 잡으세요":_guide351[_drill][_step];
        if(_drill==0&&!_ended)help=_guide351[0][GuideStage352()];
        if(_drill==0&&_step==3&&Selected.Position.x>=18.45f)
            help="실가게 셔터 바로 앞 주황 선에서 F로 슬라이딩";
        if(_drill==0&&!_ended&&_step<3&&Selected.grounded&&Selected.Position.y<.55f&&
            Selected.Position.x>(_step==0?3.5f:_step==1?7.3f:11.25f))help="발판을 놓쳤어요. R로 출발선에서 다시 시도하세요.";
        if(extraGuide)help=Tip353(cue);
        if(_storageError!="")help=_storageError;
        Panel(18,H-114,761,54,Navy,11);
        Panel(26,H-106,147,38,tone,7);
        Text(26,H-106,147,38,_ended?"기록 확인":!_attempt?"Shift + W":chase?"집중 추격":"다음 동작",16,TextInk,true,TextAnchor.MiddleCenter);
        Text(190,H-114,560,54,help,18,Light,true);
        Panel(18,H-53,916,36,Navy,8);
        Text(32,H-52,892,34,"R  재시작      Tab  교대      1~3  코스      4  20초 추격      5  자유    6  벽차기    N  1대1      "+(_drill<3?"M  경로 지도":"X  3인칭 줌")+"      G  전체 화면      H  안내",14,Sub,true);
    }
}
