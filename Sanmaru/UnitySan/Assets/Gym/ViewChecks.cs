using System.Collections;
using UnityEngine;

public partial class ParkourLab
{
    IEnumerator ViewChecks()
    {
        _hz=60;_recordPath=null;_runs.Clear();
        _distance=5.1f;_fov=55;_sideTarget=1;
        _firstPerson=false;_follow=false;
        for(int role=0;role<2;role++){
            Start351(0,role);
            string who=role==0?"tiger":"magpie";
            yield return "352-"+who+"-third";
            var start=Selected.Position;
            var rotation=view.transform.rotation;
            var pos=view.transform.position;
            _sideTarget=-1;
            for(int t=0;t<35;t++)CameraStep(Dt);
            Check(Vector3.Dot(view.transform.position-pos,view.transform.right)<-1&&Quaternion.Angle(rotation,view.transform.rotation)<.01f,"352 shoulder mirror "+role);
            _sideTarget=1;
            LookAround(-80,11,true,Dt);Tick();
            Check(Mathf.Abs(_basis-90)<.01f&&Mathf.Abs(LookYaw-10)<.01f&&Selected.Position.x>start.x,"352 free look heading "+role);
            for(int t=0;t<45;t++){LookAround(0,0,false,Dt);Drive(Vector3.left,true,false,false,Dt);}
            Check(Mathf.Abs(_yaw-90)<.01f&&Mathf.Abs(_lookOffset)<.01f,"352 strafe return "+role);
            for(int t=0;t<25;t++)Drive(Vector3.back,true,false,false,Dt);
            Check(Mathf.Abs(_yaw-90)<.01f,"352 reverse heading "+role);
            Start351(0,role);
            _map=true;_snap=true;CameraStep(0);
            if(role==0)yield return "352-course";
            _map=false;_snap=true;CameraStep(0);
            ToggleEyes();
            Check(EyeView&&_hiddenBody==role&&_skins[role].Length>0&&_skins[role][0].forceRenderingOff&&Vector3.Distance(start,Selected.Position)<.001f,"352 V eye no reset "+role);
            yield return "352-"+who+"-first";
            ToggleEyes();
            Check(!_firstPerson&&!_follow&&_hiddenBody<0&&!_skins[role][0].forceRenderingOff,"352 V restores body "+role);
            CameraMode();ToggleEyes();ToggleEyes();
            Check(_follow&&!_firstPerson,"352 legacy retained "+role);
            CameraMode();
            for(int mode=0;mode<2;mode++){
                if(mode==1)ToggleEyes();
                Start351(0,role);
                string label=who+(EyeView?"-first":"-third");
                bool table=false,cart=false,deck=false,turn=false,slide=false;
                int blocked=0;float maxTilt=0;
                for(int k=0;k<420&&!_ended;k++){
                    var r=Selected;var p=r.Position;
                    bool f=!table&&p.x>=1.82f;table|=f;
                    bool j=!cart&&p.x>=5.48f;cart|=j;
                    if(!deck&&r.grounded&&p.x>=10.19f&&p.y>1){j=true;deck=true;}
                    if(!turn&&p.x>=18.8f){Orbit(-90,0,true,Dt);turn=true;}
                    if(!slide&&p.z>=3.42f){slide=true;f=true;}
                    Tick(j,false,f);
                    if(k==71){
                        var q=Selected.Position;var oldStep=_step;float clock=_clock;
                        ToggleEyes();ToggleEyes();
                        Check(q==Selected.Position&&oldStep==_step&&clock==_clock&&EyeView==(mode==1),"352 toggle in motion "+label);
                    }
                    if(Physics.CheckSphere(view.transform.position,.049f,RunnerMotor.Ground))blocked++;
                    maxTilt=Mathf.Max(maxTilt,Quaternion.Angle(view.transform.rotation,Quaternion.Euler(12,turn?0:90,0)));
                    if(role==0&&(k==28||k==60||k==106||k==155||k==187||k==231||k==260))
                        yield return "352-"+label+"-"+k;
                }
                Check(_ended&&_step==4&&_misses==0,"352 course clear "+label+" "+_clock);
                Check(blocked==0&&maxTilt<.1f,"352 camera clearance "+label+" overlap="+blocked+" tilt="+maxTilt);
            }
            // First-person view uses the same tic-tac and mantle moves as the shoulder view.
            for(int c=1;c<=2;c++){
                Start351(c,role);
                int overlap=0,wait=0;
                bool jump1=false,jump2=false,across=false;
                for(int k=0;k<360&&!_ended;k++){
                    var runner=Selected;var p=runner.Position;
                    if(c==1){
                        bool j=!jump1&&p.x>=4.58f;jump1|=j;
                        if(runner.Ticking&&runner.TicAge>.095f)across=true;
                        if(!jump2&&runner.climbs>0&&p.x>=10.02f){j=true;jump2=true;}
                        Drive(across&&runner.climbs==0?Ahead+Vector3.left:Ahead,true,j,false,Dt,jump1&&runner.climbs==0);
                    }else{
                        bool j=!jump1&&p.z>=1.50f;jump1|=j;
                        if(!jump2&&runner.climbs==1&&wait++>=1){j=true;jump2=true;}
                        Tick(j,j||jump1&&runner.climbs==0||jump2);
                    }
                    if(Physics.CheckSphere(view.transform.position,.049f,RunnerMotor.Ground)){
                        if(overlap==0)Debug.Log("352 intersection "+c+" "+p+" eye="+view.transform.position);
                        overlap++;
                    }
                    if(role==1&&k==55)yield return "352-eye-climb-"+c;
                }
                Check(EyeView&&_ended&&_step==2&&_misses==0,"352 first climbs "+who+" "+c);
                Check(overlap==0,"352 first clearance "+who+" "+c+" blocked="+overlap);
            }
            Start351(0,role);
            _map=true;CameraStep(0);
            Check(_hiddenBody<0&&view.orthographic,"352 map restores "+who);
            _map=false;_snap=true;CameraStep(0);
            Check(EyeView&&_hiddenBody==role&&!view.orthographic,"352 map returns "+who);
            Start351(3,role);
            Check(EyeView&&_hiddenBody==role&&Opponent.Model.gameObject.activeSelf&&!Opponent.Model.GetComponentInChildren<Renderer>().forceRenderingOff,"352 opponent visible "+role);
            ToggleEyes();
            Start351(2,role);
            Check(Visible(Selected.Position+Vector3.up*.09f)&&Visible(Selected.Position+Vector3.up*1.55f),"352 fabric cart start "+who);
            if(role==1)yield return "352-tailor-start";
        }
        EndDrill();
    }
}
