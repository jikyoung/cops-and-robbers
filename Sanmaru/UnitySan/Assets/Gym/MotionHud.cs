using UnityEngine;
public partial class ParkourLab
{
    readonly string[] _pathsKo={"진입","돌계단","담장","벽타기","골목 복귀"};
    void CardFor(int i,float y){
        var p=_players[i];Color c=i==0?Gold:Mint;
        Panel(18,y,222,108,Navy,11);
        Text(33,y+6,119,28,_names[i],17,c,true);
        Right(135,y+6,90,28,p.Speed.ToString("0.0")+" m/s",16,Light,true);
        if(_station>=13){
            Text(33,y+37,121,26,"손 짚기  /  점프",14,Sub);
            Right(129,y+37,96,26,p.vaults+"  /  "+p.jumps,15,c,true);
            Text(33,y+69,122,25,"틱택  /  오르기",14,Sub);
            Right(125,y+69,100,25,p.ticCount+"  /  "+p.climbs,16,c,true);
            return;
        }
        if(_station==7){
            Text(33,y+37,121,26,"슬라이딩 시간",14,Sub);
            Right(129,y+37,96,26,p.SlideSpan.ToString("0.0")+" 초",15,c,true);
            Text(33,y+69,120,25,p.Low?"미끄러진 거리":"최근 슬라이딩",14,Sub);
            Right(125,y+69,100,25,p.slides==0?"—":p.SlideMetres.ToString("0.00")+" m",16,c,true);
            return;
        }
        if(_station==12||_station==10){
            Text(33,y+37,121,26,"밀어내는 힘",14,Sub);
            Right(129,y+37,96,26,i==0?"강함":"표준",15,c,true);
            Text(33,y+69,107,25,"틱택 성공",14,Sub);
            Right(125,y+69,100,25,p.ticCount+" 회",16,c,true);
            return;
        }
        Text(33,y+37,121,26,"기본 벽타기",14,Sub);
        Right(129,y+37,96,26,p.Limit.ToString("0.00")+" m",15,c,true);
        Text(33,y+69,107,25,_finish[i]>0?"완주 · "+_pathsKo[_paths[i]]:_pathsKo[_paths[i]],15,_finish[i]>0?Mint:Sub,true);
        Right(125,y+69,100,25,(_finish[i]>0?_finish[i]:p.Elapsed).ToString("0.00")+" 초",16,Light,true);
    }
    void PracticeKeys(float top)
    {
        if(Button(W-318,top+172,145,36,",    재단대 코스",_station==13,Mint,14))ShopStart(13);
        if(Button(W-165,top+172,147,36,".   맞은벽 잡기",!_chase&&_station==14,Gold,14))ShopStart(14);
        if(Button(W-318,top+215,145,36,"재봉소 천막",_station==15,Mint,14))ShopStart(15);
        if(Button(W-165,top+215,147,36,";    뒤뜰 추격",InYardChase,Gold,14))YardChase();
        if(Button(W-318,top+43,145,36,"L    실가게",!_chase&&_station==7,Mint,14))ShopStart(7);
        if(Button(W-165,top+43,147,36,"O    낙법",!_chase&&_station==8,Gold,14))ShopStart(8);
        if(Button(W-318,top+86,145,36,"벽타기",!_chase&&_station==9,Mint,14))ShopStart(9);
        if(Button(W-165,top+86,147,36,"실가게 틱택",!_chase&&_station==10,Mint,14))ShopStart(10);
        if(Button(W-318,top+129,145,36,"차양 잡기",!_chase&&_station==11,Mint,14))ShopStart(11);
        if(Button(W-165,top+129,147,36,"/    틱택 골목",!_chase&&_station==12,Mint,14))ShopStart(12);
        if(Button(W-318,top,145,36,"9    염색길 담장",!_chase&&_station==6,Mint,14))MarketDrill();
        if(Button(W-165,top,147,36,"0    옥상 추격",_roofDrill,Gold,14))RoofDrill();
    }
    void SliceHud()
    {
        if(_chase&&!_map){RoundHud();return;}
        if(_map){
            if(!_chase&&(_station==13||_station==14)){
                Panel(19,19,310,194,Navy,10);Text(39,31,264,33,"재봉소 뒤뜰",22,Light,true);
                Text(39,73,274,29,"주황 선    넘기 · 점프",16,Gold,true);
                Text(39,104,274,29,"청록 점선    틱택 후 맞은벽 잡기",16,Mint,true);
                Text(39,135,274,29,"수레에서 왼쪽    재봉소 천막",16,Light,true);
                Text(39,168,274,29,"M    계속 달리기",15,Sub,true);
            }else{
            Panel(19,19,298,194,Navy,10); Text(39,31,245,33,"봉제소  →  골무마당",22,Light,true);
            Text(39,73,245,29,"왼쪽    주황색 계단길",16,Gold,true);
            Text(39,104,245,29,"가운데    벽 · 차양 · 계단참",16,Mint,true);
            Text(39,135,245,29,"오른쪽    염색길 · 실가게",16,Light,true);
            Text(39,168,245,29,"M    계속 달리기",15,Sub,true);
            }
            for(int i=0;i<2;i++)if(_dual||i==_who||(_chase&&_seen)){
                Vector3 pos=view.WorldToScreenPoint(_players[i].Position);
                Panel(pos.x/U-8,H-pos.y/U-8,16,16,i==0?Gold:Mint,8);
            }
            return;
        }
        Panel(18,18,743,54,Navy,12);
        Text(32,18,144,54,"재봉골  3.5.1",19,Light,true);
        for(int i=0;i<_tracks.Length;i++)if(Button(167+98*i,28,91,34,(i+1)+"  "+_tracks[i],i==_station,Mint,14))Restart(i);
        float offset=H>653 && !_dual?Mathf.Min(235,H-424):0;
        if(!_settings){
            PracticeKeys(126);
            if(Button(W-318,83,145,36,"7    경찰 추격",false,Gold,15))StartRound(0);
            if(Button(W-165,83,147,36,"8    도둑 도주",false,Mint,15))StartRound(1);
        }
        if(_dual){CardFor(0,84);CardFor(1,198);}else CardFor(_who,84+offset);
        float row=_dual?315:202+offset;
        if(Button(18,row,222,33,_dual?"C    함께 달리는 중":"C    나란히 비교하기",_dual,Mint,14))Pair();
        if(Button(18,row+39,222,33,_equal?"Z    같은 출발 조건":"Z    캐릭터별 능력치",_equal,Light,14))ToggleEqual();
        if(_best[_who]>0 && _station==0){
            Panel(18,row+80,222,33,Card,8);Text(30,row+80,195,33,"이 캐릭터 최고 기록     "+_best[_who].ToString("0.00")+"초",14,Light,true);
        }
        if(_settings){
            Settings();
            if(Button(W-315,592,297,31,"T    설정 접기",false,Light,14))_settings=false;
        }
        else if(Button(W-175,18,157,40,"T    설정 열기",false,Light))_settings=true;
        var r=Selected;var p=r.Position;
        string key="Shift + W",msg="왼쪽 계단   /   앞쪽 벽은 W + Space 길게   /   주황 선에서 F 넘기";
        if(_finish[_who]>0){key="골무마당 도착";msg="R   다시 달리기      Tab   캐릭터 바꾸기      1    처음부터";}
        else if(r.OnWall){key=r.WallStatus;msg="Space 유지   올라서기      A / D + Space   옆으로 차기      S + Space   뒤로 차기";}
        else if(r.wallNotice>0 && r.WallStatus!="벽타기 성공"){key=r.WallStatus.Contains("높이 초과")?"높이 초과":r.WallStatus;msg=key=="높이 초과"?"왼쪽 낮은 벽으로 이동하거나 Tab으로 까치 선택   /   T   높이 조절":"W + Space 유지   벽타기      T   높이 조절";}
        else if(p.y<.95f && p.z>16.2f && p.z<30.65f){key="계단 복귀";msg=p.x<4.2f?"주황 화살표를 따라 오른쪽 골목으로 빠져나가세요":"앞쪽 계단을 따라 깃발까지 올라가세요";}
        else if(p.z>=35&&p.z<43&&p.x>5.5f&&p.y<7.75f){key="담장 넘기";msg="계단 위쪽에서 담장을 향해 점프하고 Space 유지   /   옆으로 건너기";}
        else if(p.y>7.75f&&p.x>9.9f){key="담장 위";msg="앞으로 계속 달려 반대편 계단으로 내려가세요";}
        else if(p.z>=27){key="골무마당";msg="계단 너머 삼각 깃발 아래 흰 선을 통과하세요";}
        else if(p.x>11.4f){key="염색길";msg="청록 화살표를 따라 내려가 왼쪽으로 꺾으면 봉제소로 돌아와요";}
        else if(p.x < -4.9f && p.x>-8.4f && p.z>=7.3f && p.z<14.6f){key="골무공방";msg=p.y>3.9f?"오른쪽 앞 청록 차양으로 점프하거나 계단으로 내려가세요":"공방 앞에서 W + Space를 길게 눌러 옥상으로 올라가세요";}
        else if(p.x < -5 && p.z<26){key="돌계단";msg="아치 뒤에서 오른쪽으로 꺾고 주황 화살표를 따라가세요";}
        else if(p.y>1.3f && p.x>4.1f && p.z>8 && p.z<18){key="W + A";msg="주황 선 직전부터 W + A로 달려 왼쪽 대각선으로 점프하세요";}
        else if(p.z>16.2f && p.z<24.12f && p.x>-.51f){key="W + A";msg="왼쪽 대각선으로 이동한 뒤 주황 선에서 W + Space로 건너세요";}
        else if(p.y>1 && p.z>=8.5f){key="Shift + Space";msg=p.z<18?(p.x<-.7f?"주황 선에서 앞으로 점프해 청록 차양으로 건너세요":"주황 선에서 점프한 뒤 공중에서 W + A로 왼쪽으로 이동"):"주황 선에서 점프해 아이보리색 계단참에 착지하세요";}
        else if(p.x<-.9f && p.z<12.25f){key="Shift + F";msg="주황 선에서 F로 담장 넘기   /   평지에서 Space로 다음 단 오르기";}
        else if(p.x>4.4f){key="3.25 m";msg="달리다 점프하고 Space를 유지하면 호랑이도 손을 걸 수 있어요";}
        else if(p.z>2.45f){key="W + Space";msg="벽을 향해 달리면서 Space 길게   /   매달렸을 때 A 또는 D로 벽차기";}
        if(p.x>16.45f&&!r.OnWall){
            key="산마루 실가게";msg=p.y>3.75f?"착지 직전 F로 속도 유지   /   그냥 내려와도 이동 가능":
                p.z<7?"Shift + W로 달려 주황 선에서 F   /   Tab 교대   /   C 나란히 비교":
                p.z<12?"창턱 앞에서 F로 넘거나 오른쪽 옆문으로 이탈":"천막 위로 올라서거나 왼쪽으로 꺾어 염색길로 합류";
        }
        if(r.Low||r.Ticking){
            key=r.Ticking?"틱택":r.Rolling?"낙법":"슬라이딩";
            msg=r.Ticking?"방향키로 착지 조절":"이동 방향을 유지해 속도를 이어가세요";
        }
        if(r.Hanging){key="매달리기";msg="Space 떼고 A / D   옆 이동     Space 유지   오르기     F   밀고 떨어지기";}
        if(!r.OnWall&&!r.Ticking&&!r.Low&&!r.Stunned){
            if((_station==13||_station==14)&&p.z<-.55f){
                key="재단대 코스";
                msg=p.x<3?"Shift + W   /   주황 선에서 F로 재단대 넘기":p.x<7.06f?"다음 주황 선에서 Space로 수레 위에 올라가요":
                    p.x<11.65f?"직진 점프는 하역대   /   왼쪽 청록 화살표는 재봉소 천막":"하역대 끝에서 왼쪽 실가게로   /   셔터 앞 주황 선에서 F";
                if(p.z< -7.5f&&p.x<12){
                    key="맞은벽 잡기";
                    msg=p.x<6?"Shift + W   /   주황 선에서 Space 유지   /   벽을 디디면 A 추가":"벽을 향해 A + Space 유지   /   실패해도 옆 계단으로 올라가요";
                }else if(p.y>2.55f&&p.z< -5f){
                    key="염색 작업대";msg="주황 선에서 W + A + Space로 왼쪽 대각선 점프   /   실가게로 직행";
                }else if(p.y<.15f&&p.x>7&&p.x<13.36f){
                    key="복귀";msg="앞쪽 하역대를 향해 점프하며 Space를 유지하세요";
                }
            }
            if((_station==15||(_station==13||_station==14)&&p.x>6.7f&&p.x<10.61f&&p.z>-.56f)&&p.z<8){
                key="재봉소 천막";msg=p.y>3.3f?"재봉소 지붕 도착   /   앞쪽 담장으로 이어 달려요":
                  p.y>1.1f?"천막 쪽으로 W + Space 유지   /   손으로 끝을 잡고 올라가요":"W로 접근해 주황 선에서 Space 유지   /   수레 위에서 한 번 더 점프";
            }
            if(_station==12){key="틱택 골목";msg=r.ticCount>0?"R 다시   /   Tab 교대   /   C 두 캐릭터 동시에":"Shift + W로 직진   /   주황 선에서 Space 길게   /   짧게 누르면 일반 점프";}
            if(_station==9&&p.z<10.5f){key="벽타기";msg=r.climbs>0?"성공   /   Enter로 틱택 연습":"W로 벽을 향해 달리다 점프   /   Space를 계속 누르면 올라가요";}
            if(_station==10&&p.z<14.5f){key="실가게 틱택";msg=r.ticCount>0?"성공   /   Enter로 청록 차양 잡기 연습":"Shift + W로 직진   /   주황 선에서 Space를 길게 눌러 벽을 딛고 왼쪽으로 뛰기";}
            if(_station==11&&p.x>2.45f){key="차양 잡기";msg=r.climbs>0?"성공   /   다음은 차양 위에서 흰 계단참으로 점프":"Shift + W로 직진   /   주황 선에서 Space를 길게 눌러 모서리를 잡으세요";}
        }
        if(_noteTime>0)msg=_note;
        ContactText(r,ref key,ref msg);
        float bar=p.y<.95f&&p.z>16.15f&&p.z<28.1f&&p.x<4.9f&& !_dual?85:H-114;
        Panel(18,bar,808,48,Navy,10);Panel(26,bar+8,153,32,Mint,6);
        Text(26,bar+8,153,32,key,key.Length>13?12:15,TextInk,true,TextAnchor.MiddleCenter);
        Text(195,bar+6,615,36,msg,15,Light,true);
        Panel(18,H-57,882,38,Card,8);
        Text(32,H-57,868,38,"R  구간 재시작     Tab  교대     M  지도     T  조절     Option  뒤 보기     X  줌     B  "+(_follow?"추적":"자유")+"     G  전체 화면     H  안내     Esc  해제",14,Light,true);
    }
}
