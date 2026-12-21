using UnityEngine;
public partial class ParkourLab
{
    void RoundHud()
    {
        bool hunter=_who==0;
        if(!_settings&&(!_started||_over))PracticeKeys(83);
        Panel(18,18,743,54,Navy,12);
        Text(33,20,125,50,"산마루 추격전",18,Light,true);
        if(Button(165,27,132,36,"7   호랑이 경찰",hunter,Gold))StartRound(0);
        if(Button(305,27,132,36,"8   까치 도둑",!hunter,Mint))StartRound(1);
        if(Button(445,27,123,36,"1   자유 연습",false,Light))Restart(0);
        Text(591,23,75,42,_over?"결과":_settings?"일시 정지":_started?"남은 시간":"출발 대기",14,Sub,true);
        Right(651,18,93,52,_left.ToString("0.0")+" 초",21,_left<=10?Gold:Light,true);
        if(_settings){
            Settings();
            if(Button(W-315,592,297,31,"T    경기 복귀",false,Mint,14))_settings=false;
        }
        else if(Button(W-175,18,157,40,"T    설정 열기",false,Light))_settings=true;
        Vector3 d=Quaternion.Euler(0,-LookYaw,0)*(_sighting-Selected.Position);
        string bearing=Mathf.Abs(d.x)>Mathf.Abs(d.z)*.76f?(d.x>0?"오른쪽":"왼쪽"):(d.z<0?"뒤쪽":"앞쪽");
        string direction=!_seen?"마지막 위치  ·  "+bearing:bearing+(d.y>1.5f?" 위":d.y< -1.5f?" 아래":"");
        Panel(18,84,252,92,Navy,11);
        Text(33,90,113,29,hunter?"까치 도둑":"호랑이 경찰",17,hunter?Mint:Gold,true);
        Right(135,89,117,31,_seen?_near.ToString("0.0")+" m":"시야 이탈",17,Light,true);
        Text(33,122,214,25,direction,15,Sub,true);
        Panel(33,155,218,7,Field,3);
        float danger=_seen?Mathf.Clamp01(1-(_near-1.35f)/10):0;
        if(danger>.02f)Panel(33,155,218*danger,7,danger>.75f?Gold:Mint,3);
        if(InYardChase&&!_settings&&(_yardTime==0||Duration-_left<_yardTime+3||_over)){
            Panel(18,184,252,76,Navy,11);
            Text(33,190,132,28,"실가게 합류",16,Light,true);
            Right(161,190,91,28,_yardTime>0?_yardTime.ToString("F2")+" 초":"—",18,Mint,true);
            string comparison=_previousYardTime>0?_previousYardTime.ToString("F2")+" 초":"—";
            if(_previousYardTime>0&&_yardTime>0){
                int diff=Mathf.RoundToInt(_yardTime*100)-Mathf.RoundToInt(_previousYardTime*100);
                comparison=diff==0?"같은 기록":(Mathf.Abs(diff)*.01f).ToString("F2")+"초 "+(diff<0?"단축":"느림");
            }
            string prior=_previousYardTime>0&&_yardTime>0?"지난 "+_previousYardTime.ToString("F2")+"초":"지난 기록";
            Text(33,222,120,27,prior,15,Sub);
            Right(145,222,107,27,comparison,15,Sub);
        }
        if(_seen && !_over && !_settings){
            var marker=view.WorldToViewportPoint(Opponent.Position+Vector3.up*2.12f);
            float px=marker.x*W,py=(1-marker.y)*H;
            if(marker.z>0&&px>80&&px<W-80&&py>102&&py<H-150){
                Panel(px-40,py-23,80,26,Navy,9);
                Text(px-40,py-23,80,26,(hunter?"까치":"호랑이")+" AI",14,hunter?Mint:Gold,true,TextAnchor.MiddleCenter);
            }
        }
        if(_over){
            bool won=hunter==_caught;
            float left=W*.5f-218,top=H*.5f-90;
            Panel(left,top,436,185,Navy,16);
            Text(left,top+11,436,35,won?"승리":"패배",18,won?Mint:Gold,true,TextAnchor.MiddleCenter);
            Text(left,top+46,436,58,_caught?(Duration-_left).ToString("0.0")+"초 만에 검거":"까치 60초 생존",30,Light,true,TextAnchor.MiddleCenter);
            if(Button(left+25,top+119,189,43,"R   다시 하기",true,Mint,16))RetryRound();
            if(Button(left+222,top+119,189,43,"Tab   역할 바꾸기",false,Light,16))StartRound(1-_who,_lane);
        }
        string key=hunter?"검거":"도주";
        string msg=Hands?HandTip355():hunter?"상대를 1.35m 안에서 0.16초 따라붙으면 자동 검거":"60초 동안 거리를 벌리세요. 벽과 골목에서 시야를 끊을 수 있어요";
        var p=Selected.Position;
        if(!_started){key="Shift + W";msg=hunter?"움직이면 시작    /    까치에게 1.35m 이내로 0.16초 붙으면 자동 검거":"움직이면 시작    /    60초 동안 호랑이와 거리를 벌리세요";}
        else if(Selected.OnWall){key=Selected.WallStatus;msg="Space 유지   올라서기      A / D + Space   벽차기";}
        else if(p.z>35&&p.z<43&&p.x>5.5f){key="담장 넘기";msg="계단 위쪽에서 담장을 향해 점프한 뒤 Space를 유지하세요";}
        else if(p.z<8.2f && p.x>-.87f && p.x<6.6f){key="Space 길게";msg="벽을 향해 달리며 길게 눌러 올라가세요   /   왼쪽 낮은 담장은 F";}
        else if(p.y>1.9f&&p.x> -5&&p.x<6&&p.z>8.2f&&p.z<24){key="주황 선";msg="Space로 점프한 뒤 W + A로 왼쪽 이동    /    두 번째 선에서 앞으로 점프";}
        else if(p.x>11.5f){key="염색길";msg="봉제소와 골무마당을 잇는 길   /   중간 골목으로 꺾어 따돌려 보세요";}
        else if(p.z>41){key="골무마당";msg="오른쪽 염색길로 내려가 봉제소로 돌아가거나 계단에서 방향을 바꿔보세요";}
        else if(p.z>16.2f&&p.z<29&&p.y<.75f){key="갈림길";msg="오른쪽 계단으로 오르거나 시장 벽 옆길로 빠져나가세요";}
        if(_roofDrill&&p.y>4.1f&&p.x< -5&&p.z<14.5f){key="옥상 추격";msg="경찰이 옥상까지 올라와요   /   Option으로 뒤를 보거나 옆으로 피하세요";}
        if(p.x>16.45f){
            key=Selected.Low?(Selected.Rolling?"낙법":"슬라이딩"):Selected.OnWall?Selected.WallStatus:Streets[1];
            msg=p.y>3.66f?"착지해도 계속 이동   /   F로 낙법하면 속도 유지":p.z<6?"Shift + W로 달려 주황 선에서 F   /   오른쪽 계단에서 벽타기로 옥상 진입":
                p.z<12?"창턱 앞 F로 넘거나 오른쪽 옆문으로 이탈":"담 사이로 달려 나가 왼쪽 염색길에서 다시 합류";
        }
        if(!_started){key=Streets[_lane];msg="Shift + W로 출발   /   "+(_lane==1?"주황 선에서 F로 슬라이딩   ·   창턱에서 다시 F":_lane==4?"계단 끝에서 왼쪽으로 점프해 Space 유지":hunter?"1.35 m 이내로 0.16초 붙으면 검거":"60초 동안 도주")+"   /   R  다른 출발점";}
        if(InYardChase&&_yardTime==0&&p.z<ShopEntryZ){
            if(!_started){
                key="뒤뜰 추격";msg="Shift + W   /   직진은 계단, 지름길은 주황 선에서 Space 유지 후 벽에서 A";
            }else if(Selected.OnWall){
                key="턱 잡기";msg="올라서면 A와 Space를 떼세요   /   다음 주황 선에서 W + A + Space";
            }else if(p.x<7){
                key="맞은벽";msg="주황 선에서 Space 유지   /   벽을 디딜 때 A를 더하세요";
            }else if(p.z< -7.5f&&p.y<1.7f){
                key="계단";msg="오른쪽 벽을 따라 직진한 뒤 갈색 계단에서 왼쪽으로 꺾으세요";
            }else if(p.x<11.65f&&p.y>2.55f){
                key="지름길";msg="주황 선에서 W + A + Space로 왼쪽 대각선 점프";
            }else{
                key="실가게";msg="청록 하역대에서 왼쪽 실가게로 꺾으세요   /   셔터 앞 주황 선에서 F";
            }
        }
        if(_rear){key="뒤돌아보기";msg="이동 방향은 그대로예요. 키를 놓으면 다시 앞을 봅니다.";}
        if(_noteTime>0)msg=_note;
        float row=H-112;
        if(_started&&_near<2.65f&&_seen){key=hunter?"검거 거리":"접근 경보";msg=hunter?"놓치지 않게 한 걸음 더 붙으세요":"호랑이가 가까워요. 방향을 바꾸거나 높이를 이용하세요";}
        ContactText(Selected,ref key,ref msg);
        if(Hands&&(!_started||_near<2.65f&&_seen)){key=hunter?"좌클릭":"손 피하기";msg=HandTip355();}
        if(!_over&&!_settings){
            Panel(18,row,813,42,Navy,10);Panel(25,row+5,143,32,Accent,6);
            Text(25,row+5,143,32,key,15,TextInk,true,TextAnchor.MiddleCenter);
            Text(183,row,640,42,msg,15,Light,true);
        }
        Panel(18,H-48,957,34,Card,8);
        string retry=InYardChase?"R   재도전":"R   다른 길";
        Text(31,H-48,937,34,retry+"      Tab   교대      V   1·3인칭    B   추적    Q/E   어깨    Option   보기    X  줌      M   지도      T   설정      G   전체 화면      H   안내      Esc   해제",14,Light,true);
    }
}
