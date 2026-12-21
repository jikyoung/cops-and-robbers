using System.Collections;
using UnityEngine;
public partial class ParkourLab
{
    IEnumerator V3Checks()
    {
        _hz=60;_follow=false;Restart(0);
        for(int k=0;k<23;k++)Tick();
        for(int k=0;k<25;k++)Drive(Vector3.right,true,false,false,Dt);
        Check(Mathf.Abs(_yaw)<.01f && Selected.Velocity.x>5,"free strafe");
        for(int k=0;k<35;k++)Drive(Vector3.back,true,false,false,Dt);
        Check(Mathf.Abs(_yaw)<.01f&&Selected.Velocity.z< -4,"free reverse");
        Restart(0);Orbit(90,0,true,Dt);for(int k=0;k<23;k++)Tick();
        Check(Selected.Velocity.x>5 && Mathf.Abs(_yaw-90)<.01f,"free 90");
        Orbit(180,0,true,Dt);for(int k=0;k<50;k++)Tick();
        Check(Selected.Velocity.x< -5 && Mathf.Abs(_yaw-270)<.01f,"free 180");
        _rear=true;_snap=true;Tick();
        Check(Selected.Velocity.x< -5&&view.transform.forward.x>.7f,"free rear");
        CameraMode();Check(_follow,"camera B auto");CameraMode();Check(!_follow,"camera B free");
        _rear=false;Restart(0);
        _dual=_equal=_hide=_settings=false;
        for(int i=0;i<2;i++){
            _who=i;Restart(7);RunnerMotor r=Selected;
            if(i==0)yield return "25-Store";
            Until(4.06f);for(int j=0;j<21;j++)Tick();
            Check(r.Position.z<4.95f,"gate blocks standing "+i);
            Restart(7);Until(3.65f);Tick(false,false,true);Until(5.45f);
            Check(r.Low&&r.slides==1,"slide "+i);
            if(i==0)yield return "26-Slide";
            Until(11.22f);Check(!r.Low&&r.Position.z>=11,"slide clears "+i);
            Tick(false,false,true);Until(12.33f);
            if(i==1)yield return "27-Window";
            Until(14.44f);Check(r.vaults==1&&r.Position.z>14,"window "+i);
            Restart(8);Until(12.12f);
            if(i==1)yield return "28-Roof";
            for(int j=0;j<69&&r.Position.y>1.25f;j++)Tick();
            Tick(false,false,true);for(int j=0;j<18;j++)Tick();
            Check(r.rolls==1&&r.Speed>5,"roll "+i);
            if(i==1)yield return "30-Roll";
            Restart(8);Until(12.12f);
            for(int j=0;j<80&&!r.grounded||j<10;j++)Tick();
            Check(r.rolls==0&&r.Speed<5&&r.Position.y<.15f,"roll missed "+i);
            Restart(7);r.ResetAt(new Vector3(24.1f,0,.05f));Until(5.47f);
            for(int j=0;j<80&&r.climbs==0;j++)Drive(Vector3.left,true,j==0,false,Dt,true);
            Check(r.climbs==1&&r.Position.y>4.3f,"store roof ascent "+i);
            Restart(7);r.ResetAt(new Vector3(23.64f,0,7.43f));
            for(int j=0;j<50&&!r.OnWall;j++)Drive(Vector3.left,true,j==0,false,Dt,true);
            for(int j=0;j<10;j++)Drive(Vector3.left,true,false,false,Dt,true);
            for(int j=0;j<80&&r.climbs==0;j++)Drive(Vector3.right,true,false,false,Dt,true);
            Check(r.kicks==1&&r.climbs==1,"chain "+i);
            Restart(7);r.ResetAt(new Vector3(15.98f,0,3.1f));Until(5.95f);Tick(true,true);
            for(int j=0;j<24;j++)Tick(false,true);
            Check(r.Ticking&&r.ticCount==1,"tic tac "+i);
            if(i==1)yield return "29-Side";
            Tick(false,true);Check(r.kicks==1&&r.Velocity.x<0,"side launch "+i);
            Restart(0);Until(5.75f);Tick(true,true);
            for(int j=0;j<50&&!r.Hanging;j++)Tick(false,true);
            float before=r.Position.x;
            for(int j=0;j<20;j++)Drive(Vector3.left,true,false,false,Dt);
            Check(r.Hanging&&before-r.Position.x>.44f,"shimmy "+i);
            Tick(false,false,true);Check(!r.OnWall&&r.Velocity.z<0,"fake out "+i);
        }
        for(int lane=0;lane<5;lane++){
            StartRound(0,lane,lane+1);
            if(lane==1){
                Check(Visible(Selected.Position+Vector3.up*.08f)&&Visible(Opponent.Position+Vector3.up*1.4f),"sprint start feet and target");
                yield return "31-Start";
            }
            Tick();var r=Opponent;var prev=r.Position;int idle=0,worst=0;float far=0,peak=0;
            for(int j=1;j<=60*60&&!_over;j++){
                Drive(Vector3.zero,false,false,false,Dt);
                far=Mathf.Max(far,r.Position.z);peak=Mathf.Max(peak,r.Position.y);
                if(j%30==0){idle=(r.Position-prev).magnitude<.58f?idle+1:0;prev=r.Position;worst=Mathf.Max(idle,worst);}
                if(j%120==0||j==53||j==100)Debug.Log("V3LANE "+lane+" "+j+" "+_bot.Link+" "+r.Position+" moves="+_bot.choices+" fix="+_bot.redirects);
                if(j==195&&lane==4)Check(r.climbs>0&&peak>4.3f,"AI climbs shop roof");
                if(j==252&&lane==4)Check(r.rolls>0&&r.Position.z>16,"AI roof drop "+r.Position);
                if(j==165&&lane==1)Check(r.slides>0&&r.Position.z>12,"AI traverses shop");
                if(j%360==0)yield return null;
            }
            Check(worst<6&&far>14&&_bot.choices>6,"AI runner "+lane+" stall "+worst+" range "+far);
            StartRound(1,lane,11+lane);
            for(int j=0;j<310&&!_over;j++)Drive(Vector3.zero,true,j==0,false,Dt);
            Check(_caught,"AI catches stationary "+lane+" "+Opponent.Position);
        }
        StartRound(1,1,7);Until(3.72f);Tick(false,false,true);Until(11.17f);Tick(false,false,true);Until(14.65f);
        for(int j=0;j<350&&!_over;j++)Drive(Vector3.zero,true,false,false,Dt);
        Check(_caught&&Opponent.slides>0,"AI follows store "+Opponent.Position+" "+_bot.Link);
        foreach(int rate in new[]{60,30,120}){
        _hz=rate;
        StartRound(1,4,15);Until(5.47f);
        for(int j=0;j<rate*2&&Selected.climbs==0;j++)Drive(Vector3.left,true,j==0,false,Dt,true);
        for(int j=0;j<rate*4&&!_over;j++)Drive(Vector3.zero,true,false,false,Dt);
        Check(_caught&&Opponent.Position.y>4.3f,"police tags at roof edge "+rate+" "+Opponent.Position);
        StartRound(1,4,15);Until(5.47f);
        for(int j=0;j<rate*2&&Selected.climbs==0;j++)Drive(Vector3.left,true,j==0,false,Dt,true);
        Steer(19.56f,8.75f,rate*2);
        for(int j=0;j<rate*8&&!_over;j++){Drive(Vector3.zero,true,false,false,Dt);if(j%(rate/6)==0)Debug.Log("LOFT "+rate+" "+j+" "+Selected.Position+" "+Opponent.Position+" "+_bot.Link);}
        Check(_caught&&Opponent.climbs>0,"police reaches shop roof "+rate+" "+Opponent.Position);
        }
        _hz=60;
        _who=1;Restart(7);_map=true;CameraStep(0);yield return "32-Map";_map=false;
        Restart(7);Until(3.72f);Tick(false,false,true);Until(8.9f);Steer(24.05f,9.36f);
        Check(Selected.Position.x>22.88f,"shop side door");
        Lobby();Check(_private.Count>0&&!_linked&&_socket==null&&_listener==null,"LAN lobby idle interfaces "+(_private.Count-1));Leave("",false);
        _who=0;Restart(7);_hide=true;Until(3.68f);Tick(false,false,true);Until(5.46f);
        yield return "33-Slide";Until(8.36f);yield return "35-Interior";
        _who=1;Restart(7);Selected.ResetAt(new Vector3(15.98f,0,3.1f));Until(5.95f);Tick(true,true);
        for(int j=0;j<25;j++)Tick(false,true);
        yield return "34-Run";
        yield return null;
    }
}
