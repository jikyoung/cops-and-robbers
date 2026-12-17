using UnityEngine;
using System.Collections;

public partial class ParkourLab
{
    IEnumerator YardFilm(){
        _follow=_settings=_dual=_equal=_map=_chase=false;
        _hide=true;_distance=_zoomDistance=5.1f;_fov=55;_hz=60;
        int no=0;
        for(int v=0;v<3;v++){
            _who=v==0?0:1;Restart(13+v);
            if(v==0)_follow=true;
            else _follow=false;
            var r=Selected;
            bool first=false,second=false,started=false,turned=false,slid=false,across=false;
            for(int k=0;k<(v==0?350:204);k++){
                float x=r.Position.x,z=r.Position.z;
                if(v==0){
                    bool vault=!started&&x>=1.82f;
                    bool up=!first&&x>=5.48f;
                    if(!second&&first&&x>=10.19f&&r.grounded&&r.Position.y>1){second=true;up=true;}
                    first|=up;started|=vault;turned|=x>=18.8f;
                    bool under=!slid&&turned&&z>=3.42f;slid|=under;
                    Drive(turned?Vector3.left:Ahead,true,up,vault||under,Dt);
                }else if(v==1){
                    bool jump=!started&&x>=4.58f;
                    started|=jump;across|=r.Ticking&&r.TicAge>.095f;
                    if(!second&&r.climbs>0&&x>=10.02f){jump=true;second=true;}
                    Drive(across&&r.climbs==0?new Vector3(-1,0,1):Ahead,true,jump,false,Dt,started&&r.climbs==0);
                }else{
                    bool jump=!started&&z>=1.5f;started|=jump;
                    if(r.climbs==1&&first&&!second){jump=true;second=true;}
                    first|=r.climbs>0;
                    Drive(r.Position.z>7.25f?Vector3.zero:Ahead,true,jump,false,Dt,started&&(!first||second)&&r.climbs<2);
                }
                if(k%2==0)yield return "yard-"+(no++).ToString("D3");
                if(v==0&&r.Position.z>9.7f||v==1&&second&&r.grounded||v==2&&r.climbs==2&&r.Speed<.1f)break;
            }
            Check(v==0?r.slides==1&&r.vaults==1&&r.Position.z>8:v==1?r.climbs==1&&r.ticCount==1&&r.Position.y>1.68f:r.climbs==2&&r.Position.y>3.5f,"film "+v+" frame "+no);
        }
    }
    IEnumerator YardChecks(){
        _follow=_settings=_hide=_dual=_equal=_map=_chase=false;
        _distance=_zoomDistance=5.1f;_fov=55;
        foreach(int h in new[]{60,30,120}){
            _hz=h;
            for(_who=0;_who<2;_who++){
                string id="v34 "+_who+" "+h+" ";
                var r=Selected;bool pic=h==60;
                Restart(13);
                if(pic&&_who==0){
                    yield return "60-Course";
                    _map=true;CameraStep(0);yield return "61-Yard";_map=false;CameraStep(0);
                    _hide=true;
                    view.transform.position=new Vector3(-2.34f,14.35f,-10.45f);
                    view.transform.LookAt(new Vector3(9.58f,0,-3.64f));
                    yield return "62-Roofs";_hide=false;CameraStep(0);
                }
                bool hurdle=false,take=false,gap=false,cart=false,deck=false,stuck=false;
                for(int k=0;k<h*5&&r.Position.x<17.02f;k++){
                    float x=r.Position.x;
                    bool f=!hurdle&&x>=1.82f;
                    bool j=!take&&x>=5.48f;
                    if(!gap&&take&&x>=10.19f&&r.grounded&&r.Position.y>1){gap=true;j=true;}
                    take|=j;hurdle|=f;
                    Tick(j,false,f);
                    if(r.grounded&&r.Position.y>1&&r.Position.x<11)cart=true;
                    if(r.grounded&&r.Position.y>1.6f&&r.Position.x>13.3f)deck=true;
                    if(pic&&r.vaulting&&x<3.2f&&r.Position.x>=3.2f)yield return "63-Over"+_who;
                    if(pic&&x<12.2f&&r.Position.x>=12.2f)yield return "64-Gap"+_who;
                    stuck|=r.Stunned||r.RollWindow||r.Rolling;
                }
                Check(r.vaults==1&&cart&&gap&&deck&&!stuck,id+"table cart deck "+r.jumps+" "+cart+" "+gap+" "+deck);
                // Take a real 90 degree turn, drop from deck and continue through the shutter.
                for(int j=0;j<h&&r.Position.x<18.8f;j++)Tick();
                bool slid=false;
                for(int j=0;j<h*3&&r.Position.z<8f;j++){
                    bool duck=!slid&&r.Position.z>=3.42f;slid|=duck;
                    Drive(Vector3.left,true,false,duck,Dt);
                    stuck|=r.Stunned||r.RollWindow||r.Rolling;
                }
                Check(r.slides==1&&r.Position.z>7.9f&&!stuck&&!r.Bumped,id+"cut left and slide");
                Restart(14);
                if(pic)yield return "65-Across"+_who;
                bool jumped=false,across=false,grip=false;
                for(int k=0;k<h*3&&r.climbs==0;k++){
                    bool jump=!jumped&&r.Position.x>=4.58f;
                    jumped|=jump;
                    if(r.Ticking&&r.TicAge>.095f)across=true;
                    Drive(across?new Vector3(-1,0,1):Ahead,true,jump,false,Dt,jumped);
                    if(!grip&&r.Hanging&&pic)yield return "66-Caught"+_who;
                    grip|=r.Hanging;
                }
                if(pic)yield return "67-High"+_who;
                Check(r.ticCount==1&&r.climbs==1&&grip&&r.Position.y>2.8f&&r.Position.z> -7.5f,id+"tic to opposite ledge "+r.ticCount+" "+grip);
                for(int j=0;j<h&&r.Position.x<10.02f;j++)Tick();
                Tick(true);
                for(int j=0;j<h*1.4f&&!r.grounded;j++)Tick();
                Check(r.grounded&&Mathf.Abs(r.Position.y-1.73f)<.04f,id+"high to deck");
                Restart(14);jumped=false;
                for(int k=0;k<h*2;k++){
                    bool jump=!jumped&&r.Position.x>=4.58f;jumped|=jump;Tick(jump,jumped);
                    if(jumped&&r.grounded)break;
                }
                Check(r.grounded&&r.climbs==0&&r.ticCount==1&&r.Position.z< -8.1f,id+"straight tic no auto grab");
                if(pic){
                    int wins=0;
                    foreach(int delay in new[]{6,9,12,15,18,21,24}){
                        Restart(14);for(int k=0;k<120&&r.Position.x<4.58f;k++)Tick();
                        Tick(true,true);
                        for(int k=1;k<140&&r.climbs==0;k++){
                            Drive(k>=delay?new Vector3(-1,0,1):Ahead,true,false,false,Dt,true);
                            if(r.grounded&&r.climbs==0)break;
                        }
                        if(r.climbs==1&&r.Position.x<11.6f&&r.Position.y>2.82f)wins++;
                        Debug.Log("YARD A after "+delay+" "+_who+" grabbed="+r.climbs+" pos="+r.Position+" step="+r.ticCount);
                    }
                    Check(wins>=5,id+"steering choices "+wins);
                }
                Restart(14);r.ResetAt(new Vector3(14.29f,0,-11.35f));_yaw=0;Reframe();
                for(int k=0;k<h&&r.Position.z< -6.3f;k++)Tick();
                Check(r.grounded&&r.Position.y>1.68f,id+"recovery stairs");
                // Approach the tailor across the lane from the top of the cart.
                Restart(13);r.ResetAt(new Vector3(8.77f,1.13f,-4.56f));_yaw=0;Reframe();
                Until(-2.13f);Tick(true);
                for(int j=0;j<h*1.2f&&!r.grounded;j++)Tick();
                Check(r.grounded&&r.Position.y>1.44f&&r.Position.z>3.24f,id+"alternate tailor landing");
                Restart(15);
                Check(Visible(r.Position+Vector3.up*.09f)&&Visible(r.Position+Vector3.up*1.55f),id+"tailor start feet");
                if(pic)yield return "68-Tailor"+_who;
                Until(1.5f);Tick(true,true);
                for(int k=0;k<h*2&&r.climbs==0;k++)Tick(false,true);
                Check(r.climbs==1&&Mathf.Abs(r.Position.y-1.50f)<.05f,id+"climb fabric cart");
                Tick();Tick(true,true);
                bool held=false;
                for(int k=0;k<h*2&&r.climbs<2;k++){
                    Tick(false,true);
                    if(pic&&!held&&r.Hanging)yield return "69-TentLip"+_who;
                    held|=r.Hanging;
                }
                Check(held&&r.climbs==2&&Mathf.Abs(r.Position.y-3.57f)<.06f,id+"grab sewing roof");
                if(pic)yield return "70-Top"+_who;
                Restart(15);r.ResetAt(new Vector3(8.68f,5.55f,6.62f));
                for(int k=0;k<h;k++)Drive(Vector3.zero,false,false,false,Dt);
                Check(r.grounded&&Mathf.Abs(r.Position.y-3.567f)<.035f,id+"land on sewing roof");
                r.ResetAt(new Vector3(8.68f,0,6.62f));float top=0;
                for(int k=0;k<h;k++){Drive(Vector3.zero,false,k==0,false,Dt);top=Mathf.Max(top,r.Position.y);}
                Check(top<1.70f&&r.grounded&&r.Position.y<.08f,id+"under roof jump blocked "+top);
                foreach(float drop in new[]{1.2f,2.4f,3.25f,3.55f}){
                    Restart(7);r.ResetAt(new Vector3(-2f,drop,.2f));bool prompt=false;
                    for(int j=0;j<h;j++){Tick();prompt|=r.RollWindow||r.Stunned||r.Rolling;}
                    Check(!prompt&&r.grounded&&r.Speed>5.5f,id+"small drop "+drop);
                }
                Restart(8);Until(12.32f);
                bool promptHigh=false;
                for(int j=0;j<h*2&&!r.Stunned;j++){Tick();promptHigh|=r.RollWindow;}
                float landingSpeed=r.Speed;
                for(int j=0;j<h*.13f;j++)Drive(Vector3.right,true,false,false,Dt);
                Check(promptHigh&&landingSpeed>3&&r.Velocity.x>1.7f,id+"instant turn on roof drop "+landingSpeed);
                Tick(true);Check(!r.Stunned&&r.AirSpeed>2,id+"jump out of recovery");
            }
        }
        _hz=60;_who=0;_dual=true;Restart(13);yield return "71-Pair";
        bool vaultPair=false;
        for(int k=0;k<75;k++){
            bool f=!vaultPair&&Selected.Position.x>1.82f;vaultPair|=f;Tick(false,false,f);
        }
        Check(_players[0].vaults==1&&_players[1].vaults==1,"dual hurdle");
        Restart(14);bool wallPair=false;
        for(int k=0;k<155;k++){
            bool jump=!wallPair&&Selected.Position.x>4.58f;wallPair|=jump;
            Drive(Selected.ticCount>0||Selected.Ticking&&Selected.TicAge>.095f?new Vector3(-1,0,1):Ahead,true,jump,false,Dt,wallPair);
        }
        Check(_players[0].climbs>0&&_players[1].climbs>0,"dual opposite grab");
        _dual=false;Restart(13);
        foreach(var point in new[]{new Vector3(8.68f,3.55f,6.52f),new Vector3(23.16f,2.83f,17.6f),new Vector3(11.91f,3.029f,7.24f),new Vector3(-.2f,2.4f,20.22f)}){
            bool hit=Physics.Raycast(point+Vector3.up*.75f,Vector3.down,out var roof,.84f,RunnerMotor.Ground);
            Check(hit&&Mathf.Abs(roof.point.y-point.y)<.025f,"solid canopy "+point);
        }
        foreach(int hz in new[]{60,30,120}){
            _hz=hz;_follow=false;
            YardChase();
            Drive(Vector3.zero,false,false,false,Dt);
            Check(InYardChase&&_who==1&&!_started&&_left==Duration&&_seen&&Mathf.Abs(_near-5.66f)<.02f,"yard standby "+hz);
            if(hz==60)yield return "72-YardStart";
            float stairs=0;
            foreach(string route in new[]{"stairs","wall","retry"}){
                bool wall=route=="wall",jumped=false,across=false,second=false,up=false,side=false,slid=false;
                var r=Selected;
                for(int k=0;k<6*hz&&!_over&&r.Position.z<5.65f;k++){
                    var p=r.Position;
                    bool jump=route!="stairs"&&!jumped&&p.x>=4.58f;
                    jumped|=jump;
                    Vector3 dir=Ahead;
                    if(wall){
                        across|=r.Ticking&&r.TicAge>.095f;
                        if(!second&&r.climbs>0&&p.x>=10.02f)jump=second=true;
                        if((across&&r.climbs==0)||second)dir=Ahead+Vector3.left;
                    }else{
                        if(jumped&&r.grounded&&r.ticCount>0&&p.z> -10.74f&&p.x<13.24f)dir=Ahead+Vector3.right;
                        up|=p.x>=13.8f;
                        side|=up&&p.z>=-6.45f;
                        if(up&&!side)dir=Vector3.left;
                    }
                    if(p.x>=18.88f)dir=Vector3.left;
                    bool duck=!slid&&p.z>=3.42f;slid|=duck;
                    Drive(dir,true,jump,duck,Dt,jumped&&r.climbs==0);
                    if(hz==60&&wall&&p.x<9.1f&&r.Position.x>=9.1f)yield return "73-YardJump";
                }
                string id="yard "+hz+" "+route+" split="+_yardTime.ToString("F3")+" caught="+_caught;
                Check(_yardTime>0&&_yardTime<Duration-_left&&r.climbs==(wall?1:0)&&r.ticCount==(jumped?1:0),id);
                if(route=="stairs")stairs=_yardTime;
                if(wall)Check(_yardTime<stairs&&!_caught&&r.slides==1&&r.Position.z>=5.65f,id+" shutter");
                if(hz==60)yield return "74-Yard-"+route;
                float split=_yardTime;
                RetryRound();
                Check(InYardChase&&_previousYardTime==split&&_yardTime==0&&!_started&&_left==Duration,"yard replay "+route);
            }
        }
        _hz=60;Choose(0);
        Check(_chase&&!InYardChase&&_who==0&&_lane==1,"leave yard for police");
        Restart(14);
        Check(!_chase&&!InYardChase,"return to wall practice");
    }
}
