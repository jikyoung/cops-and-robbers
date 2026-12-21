using UnityEngine;
using System.Collections;
public partial class ParkourLab
{
    IEnumerator Extras()
    {
        _settings=_extra=_dual=_equal=false; _hz=60; _follow=false;
        for(int i=0;i<2;i++){
            _who=i;_distance=5.1f;_fov=55;
            Restart(1);var r=Selected;
            Steer(-9.43f,9.18f); Steer(-6.66f,9.05f);
            for(int n=0;n<32;n++)Drive(Vector3.zero,false,false,false,Dt);
            Tick(true,true);Until(12.47f,true);
            Check(r.climbs==1&&r.grounded&&r.Position.y>4.25f,"workshop "+i);
            if(i==1){_zoomTip=0;yield return "14-Workshop";}
            Restart(0);
            Until(2.1f);float before=_zoomDistance;
            RunZoom(new Vector2(3,0),true,0,false,Dt);
            for(int n=0;n<14;n++)Tick();
            Check(r.Speed>6&&_zoomDistance<before-.74f,"shift horizontal scroll "+i);
            RunZoom(new Vector2(0,-3),true,0,false,Dt);
            for(int n=0;n<11;n++)Tick();
            Check(_zoomDistance>4.93f&&r.Speed>6,"sprint scroll out "+i);
            Tick(true,true);RunZoom(Vector2.zero,true,0,true,Dt);
            for(int n=0;n<14;n++)Tick(false,true);
            Check(_zoomDistance<3.51f && !r.grounded,"zoom airborne "+i);
            RunZoom(Vector2.zero,true,0,true,Dt);Until(14,true);
            Check(r.climbs==1 && _zoomDistance>5,"zoom restore on climb "+i);
            Restart(5);Steer(7.08f,27.78f);Until(45.83f);
            Steer(13.72f,45.87f);
            if(i==0){_zoomTip=0;_yaw=180;_snap=true;CameraStep(0);yield return "15-Market";_yaw=0;Reframe();}
            Steer(14,23,350);Check(r.Position.y<.1f && r.Position.z<24,"downhill "+i);
            Steer(14,1.34f,350);Steer(2.5f,1.5f);
            Check(Vector3.Distance(r.Position,new Vector3(2.5f,0,1.5f))<.5f,"full loop "+i);
        }
        _follow=true;_zoomTip=0;
        StartRound(0);Drive(Vector3.zero,true,false,false,Dt);
        Check(_chase&&!_started&&_left==60&&Opponent.Model.gameObject.activeSelf,"chase standby");
        yield return "16-Ready";
        _settings=true;Tick();Check(!_started,"settings pause");_settings=false;
        Tick();var prior=Opponent.Position;int stagnant=0,worst=0;float far=0;
        for(int k=0;k<3650&&!_over;k++){
            Drive(Vector3.zero,false,false,false,Dt);
            var pos=Opponent.Position;far=Mathf.Max(far,pos.z);
            if(k%120==0)Debug.Log("ESCAPE "+(k/60)+" "+_bot.Link+" "+pos+" "+Opponent.climbs+" climbs, "+_bot.redirects+" fixes");
            if(k%30==0){stagnant=(pos-prior).magnitude<.64f?stagnant+1:0;worst=Mathf.Max(worst,stagnant);prior=pos;}
            if(k==40)yield return "17-Escape";
            if(k%300==0)yield return null;
        }
        Check(far>42&&Opponent.climbs>0,"AI crosses course");
        Check(worst<6,"no extended AI stall "+worst);
        Check(_over&&!_caught&&_left==0,"sixty seconds");
        StartRound(1);
        yield return "18-Run";
        Tick();
        for(int k=0;k<250&&!_over;k++)Drive(Vector3.zero,false,false,false,Dt);
        Check(_over&&_caught&&_left>56,"AI tag stationary");
        yield return "19-Tag";
        StartRound(1);
        Until(5.74f);Tick(true,true);Until(13,true);
        for(int k=0;k<500&&!_over;k++)Drive(Vector3.zero,false,false,false,Dt);
        Check(_over&&_caught&&Opponent.climbs>0,"AI climbs to catch "+_bot.Link+" "+Opponent.Position);
        StartRound(0);Opponent.ResetAt(new Vector3(1.58f,0,-.66f));_players[0].Ignore(_players[1]);
        _started=true;
        for(int k=0;k<7;k++)Drive(Vector3.zero,false,false,false,Dt);
        Check(!_over,"brief touch");
        for(int k=0;k<6;k++)Drive(Vector3.zero,false,false,false,Dt);
        Check(_over&&_caught,"player tags");
        StartRound(1);_players[0].ResetAt(new Vector3(-8.54f,1.8f,12));_players[1].ResetAt(new Vector3(-4.56f,0,12));
        Sense(0);Check(!_seen,"opaque workshop");
        StartRound(0);Until(5.65f);Tick(true,true);Until(15.45f,true);Tick(true);CrossCanopy();Until(23.44f);Tick(true);Until(39);
        Debug.Log("FOLLOW "+_left+" "+_near+" "+Opponent.Position+" "+_bot.Link);
        yield return "20-Hunt";
        StartRound(1);
        _rear=true;_snap=true;CameraStep(0);
        var gaze=view.transform.forward;var pos0=Selected.Position;Tick();
        Check(gaze.z<-.65f&&Selected.Velocity.z>0&&Vector3.Distance(pos0,Selected.Position)>.001f,"look back while moving");
        _rear=false;_snap=true;Tick();Check(view.transform.forward.z>.7f,"front restored");
        for(int rp=0;rp<3;rp++){
            int hz=rp==0?60:rp==1?30:120;
            _hz=hz;StartRound(1);_follow=false;
            float separation=99;var escape=new ChaseBrain(true);int stopped=0;int longest=0;
            Vector3 last=Opponent.Position;
            for(int t=0;t<60*hz&&!_over;t++){
                var mov=escape.Plan(Selected,Opponent,Dt);
                Simulate(mov.d,mov.fast,mov.jump,mov.vault,Dt,mov.hold);
                if(t==hz*5)separation=_near;
                if(t%(hz*2)==0)Debug.Log("CHASE "+hz+" "+(t/hz)+" T="+Opponent.Position+" "+_bot.Link+" M="+Selected.Position+" "+escape.Link+" "+_near.ToString("F2"));
                if(t%(hz/2)==0){stopped=(Opponent.Position-last).magnitude<.6f?stopped+1:0;longest=Mathf.Max(stopped,longest);last=Opponent.Position;}
                if(t%(hz*6)==0)yield return null;
            }
            Check((_caught&&_left>54)||separation<8.8f,"AI follows canopy "+hz+" separation "+separation);
            Check(_over && longest<7 && Opponent.climbs>0,"chase live "+hz+" stall "+longest+" caught "+_caught+" t "+(60-_left));
        }
        _follow=true;_hz=60;StartRound(0);
        Restart(0);Check(!_chase&&_who==0&&!Opponent.Model.gameObject.activeSelf,"back to solo");
    }
}
