using UnityEngine;
using System.Collections;

public partial class ParkourLab
{
    IEnumerator ContactChecks(){
        _hide=_chase=_dual=_equal=_settings=_map=_follow=false;
        foreach(int h in new[]{30,60,120}){
            _hz=h;
            for(int i=0;i<2;i++){
                _who=i;
                foreach(float keyAt in new[]{-1f,1.03f,2.9f,3.7f,4.48f,4.69f,5.8f}){
                    Restart(7);
                    bool used=false;
                    float trigger=-1,entered=-1;
                    for(int j=0;j<h*2;j++){
                        bool press=keyAt>=0&&!used&&Selected.Position.z>=keyAt;
                        if(press){used=true;trigger=Selected.Position.z;}
                        Tick(false,false,press);
                        if(Selected.Position.z>4.74f&&entered<0)entered=Selected.Low?Selected.LowT:0;
                    }
                    bool allow=keyAt>=2.88f&&keyAt<4;
                    Check(allow?Selected.Position.z>8&&!Selected.Low:Selected.Position.z<4.75f&&Selected.Bumped,"shutter "+h+" "+i+" key "+keyAt);
                    Debug.Log("GATE "+h+" "+i+" key="+keyAt+" actual="+trigger+" enter="+entered+" z="+Selected.Position.z);
                }
                var r=Selected;string id="contact "+h+" "+i+" ";
                Restart(7);Until(4.49f);Tick(false,false,true);
                for(int j=0;j<h/3;j++)Tick();
                Check(Visible(r.Position+Vector3.up*.15f)&&Visible(r.Position+Vector3.up*1.63f)&&view.transform.position.z<r.Position.z-2f,id+"body visible on late impact");
                if(h==60&&i==1)yield return "40-Blocked";
                for(int j=0;j<h;j++)Tick(false,false,j%4==0);
                Check(r.Position.z<4.75f,id+"no mashing");
                for(int j=0;j<h*.62f;j++)Drive(Vector3.back,true,false,false,Dt);
                Until(3.45f);Tick(false,false,true);Until(8.25f);
                Check(r.Position.z>8,id+"retry");
                Restart(7);r.ResetAt(new Vector3(19.49f,0,9.94f));
                for(int j=0;j<h;j++)Drive(Vector3.back,true,false,false,Dt);
                Check(r.Position.z>5.55f&&r.Bumped,id+"back blocked");
                Restart(7);r.ResetAt(new Vector3(19.49f,0,9.94f));
                for(int j=0;j<h;j++)Drive(Vector3.back,true,false,r.Position.z<6.94f&&!r.Low&&r.slides==0,Dt);
                Check(r.Position.z<4.75f,id+"back slide");
                foreach(bool auto in new[]{false,true}){
                    _follow=auto;Restart(7);for(int j=0;j<h*2;j++)Tick();
                    Check(Visible(r.Position+Vector3.up*.15f)&&Visible(r.Position+Vector3.up*1.63f)&&r.Position.z<4.75f,id+"body visible on standing impact "+auto);
                }
                _follow=false;
                Restart(8);Until(12.32f);
                for(int j=0;j<h*2&&!r.Stunned;j++)Tick();
                Vector3 impact=r.Position;
                int frames=0;
                for(;r.Stunned&&frames<h;frames++){
                    Tick();
                    if(h==60&&i==0&&frames==8)yield return "41-Impact";
                }
                Check(Mathf.Abs(frames*Dt-RunnerMotor.StunSpan)<=.04f&&r.Position.z>impact.z+1.02f&&!r.Low&&r.rolls==0,id+"moving recovery "+frames*Dt);
                for(int j=0;j<h/3;j++)Tick();
                Check(r.Speed>3&&r.Position.z>impact.z+.6f,id+"recovers");
                Restart(8);Until(12.32f);for(int j=0;j<h*2&&r.Position.y>1.23f;j++)Tick();
                Tick(false,false,true);for(int j=0;j<h/4;j++)Tick();
                Check(!r.Stunned&&r.Rolling&&r.Speed>5,id+"roll exempts impact");
                Restart(7);r.ResetAt(new Vector3(1,0,-3));Tick(true);for(int j=0;j<h*1.1f;j++)Tick();
                Check(r.grounded&&!r.Stunned&&r.rolls==0,id+"flat jump");
                Restart(9);Until(5.61f);Tick(true,true);Until(10,true);
                Check(r.climbs==1&&r.Position.y>2.37f,id+"forward wall");
                Restart(10);Until(5.61f);Tick(true,true);
                for(int j=0;j<h*.36f;j++)Tick(false,true);
                Check(r.Ticking&&r.ticCount==1,id+"single wall step");
                if(h==60&&i==1)yield return "42-Wall";
                Tick(false,true);Check(r.kicks==1&&r.Velocity.x< -3,id+"kick off");
                Restart(11);if(h==60&&i==0)yield return "43-Canopy";
                for(int j=0;j<h*2&&r.Position.x>5.95f;j++)Tick();
                Tick(true,true);
                for(int j=0;j<h&&!r.Hanging;j++)Tick(false,true);
                Check(r.Hanging,id+"hang from canopy");
                if(h==60&&i==1)yield return "44-Catch";
                for(int j=0;j<h&&r.climbs==0;j++)Tick(false,true);
                Check(r.climbs==1&&r.Position.y>2.37f&&r.Position.x<4.2f,id+"on top");
                Restart(11);for(int j=0;j<h*1.15f;j++)Tick();
                Check(r.Position.x<3.75f&&r.Position.y<.1f,id+"clear underneath");
                yield return null;
            }
        }
    }
}
