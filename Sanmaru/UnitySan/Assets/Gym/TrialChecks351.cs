using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public partial class ParkourLab
{
    IEnumerator TrialChecks351(string path){
        _hz=60;_follow=false;
        string file=Path.Combine(path,"auto351-"+DateTime.UtcNow.Ticks+".jsonl");
        ReadRuns(file);
        Check(Median351(new List<float>{8,3,1,6,4})==4&&Median351(new List<float>{5,1,3,7})==4,"351 median odd even");
        for(int role=0;role<2;role++)for(int c=0;c<3;c++){
            for(int t=0;t<5;t++){
                float offset=(t-2)*.055f;
                Start351(c,role);
                Drive(Vector3.zero,false,false,false,Dt);
                Check(!_attempt&&_clock==0&&_step==0&&_misses==0&&_count351==t,"351 reset "+role+" "+c+" "+t);
                if(t==0)yield return "351-"+role+"-"+c+"-start";
                bool first=false,second=false,third=false,fourth=false,across=false;
                int turn=0;
                for(int k=0;k<60*7&&!_ended;k++){
                    var r=Selected;var p=r.Position;
                    if(c==0){
                        bool f=!first&&p.x>=1.82f+offset;
                        first|=f;
                        bool j=!second&&p.x>=5.48f;
                        second|=j;
                        if(!third&&r.grounded&&p.x>=10.19f&&p.y>1){j=true;third=true;}
                        if(turn==0&&p.x>=18.8f)turn++;
                        if(!fourth&&p.z>=3.42f){fourth=true;f=true;}
                        Drive(turn==0?Ahead:Vector3.left,true,j,f,Dt);
                    }else if(c==1){
                        bool j=!first&&p.x>=4.58f+offset;
                        first|=j;
                        if(r.Ticking&&r.TicAge>.095f)across=true;
                        if(!second&&r.climbs>0&&p.x>=10.02f){j=true;second=true;}
                        Drive(across&&r.climbs==0?Ahead+Vector3.left:Ahead,true,j,false,Dt,first&&r.climbs==0);
                    }else{
                        bool j=!first&&p.z>=1.50f+offset;
                        first|=j;
                        if(!second&&r.climbs==1&&turn++>=1){j=true;second=true;}
                        Tick(j,j||first&&r.climbs==0||second);
                    }
                    if(t==2&&role==0&&k==67)yield return "351-"+c+"-motion";
                }
                var m=Selected;
                Debug.Log("351 SAMPLE "+role+" "+c+" "+t+" offset="+offset+" step="+_step+" jumps="+m.jumps+" takeoff="+m.jumpStart.y+" climb="+m.climbs+" vault="+m.vaults+" slide="+m.slides+" pos="+m.Position.ToString("F2")+" grounded="+m.grounded);
                Check(_ended&&_lastRun!=null&&_lastRun.outcome=="finish"&&_count351==t+1,"351 finish "+role+" "+c+" "+t);
            }
            if(c==2){
                int direct=0,step=0;
                foreach(var r in _runs)if(r.role==role&&r.course==c){
                    if(r.route=="cart-clear")direct++;
                    if(r.route=="cart-step")step++;
                }
                Check(direct>=1&&step>=1,"351 both cart paths "+role+" clear="+direct+" step="+step);
            }
            Debug.Log("351 SUMMARY role="+role+" course="+c+" count="+_count351+" completed="+_finished351+" median="+_median351.ToString("F3")+" best="+_pb351.ToString("F3")+" mistakes="+_errors351);
            yield return "351-"+role+"-"+c+"-finish";
        }
        int before=_runs.Count;
        ReadRuns(file);Start351(0,0);
        Check(_runs.Count==before&&_count351==5&&_finished351==5&&_pb351>0,"351 reload after 30");
        // Negative control: miss the opposite wall by not steering, then reset.
        for(int role=0;role<2;role++){
            Start351(1,role);
            bool jump=false;
            for(int k=0;k<125;k++){bool j=!jump&&Selected.Position.x>=4.58f;jump|=j;Tick(j,jump);}
            Check(_misses>0&&_step==0&&Selected.ticCount>0,"351 deliberate miss "+role);
            int size=_runs.Count;
            Start351(1,role);
            Check(_runs.Count==size+1&&_runs[size].outcome=="reset"&&_misses==0&&_count351==5&&_clock==0,"351 reset excludes partial "+role);
        }
        Start351(0,0);
        for(int k=0;k<350;k++){
            var p0=Selected.Position;
            bool f=k>0&&p0.x>=1.82f&&Selected.vaults==0;
            if(p0.x<18.8f&&Selected.Position.z<0)Tick(Selected.jumps==0&&p0.x>=5.48f||Selected.jumps==1&&p0.x>=10.19f&&Selected.grounded,false,f);
            else Drive(Vector3.left,true,false,false,Dt);
            if(Selected.Bumped)break;
        }
        Check(!_ended&&_misses>0&&Selected.Bumped,"351 shutter penalty");
        Start351(2,0);Tick();
        for(int k=0;k<1840;k++)Drive(Vector3.zero,false,false,false,Dt);
        Check(_ended&&_lastRun.outcome=="timeout"&&_finished351==4&&_count351==5,"351 timeout once, excluded from times");
        for(int role=0;role<2;role++){
            Start351(3,role);
            Check(!_started&&_left==20&&_blind==0&&_breaks==0,"351 fresh 20 "+role);
            for(int k=0;k<1230&&!_over;k++){
                if(role==0)Drive(k<20?Ahead:Vector3.zero,true,false,false,Dt);
                else Tick();
                if(k==70)yield return "351-20-mid"+role;
            }
            Check(_over&&_ended&&_lastRun.mode=="sprint20"&&_blind<=20.01f&&(_caught||_left==0),"351 AI chase "+role+" "+_caught+" "+_blind);
            yield return "351-20-end"+role;
        }
        Start351(3,0);
        for(int k=0;k<120;k++)Drive(Vector3.zero,false,false,false,Dt);
        Check(!_started&&_left==20&&_blind==0&&_breaks==0&&_touch==0,"351 sprint reset no drift");
        StartRound(1,0,0);
        Check(_drill<0&&_left==60&&_breaks==0,"351 unchanged 60");
        for(int k=0;k<3660&&!_over;k++)Drive(k<5?Ahead:Vector3.zero,true,false,false,Dt);
        Check(_ended&&_caught&&_lastRun.mode=="ai60"&&_lastRun.seconds>0,"351 catch 60");
        // Vary only the pursuit input for the police; keep the seed, start and timer fixed.
        Start351(3,0);
        for(int k=0;k<1230&&!_over;k++){
            var delta=Opponent.Position-Selected.Position;
            delta.y=0;
            Vector3 chaseDir=Quaternion.Euler(0,-_yaw,0)*delta.normalized;
            Drive(chaseDir,true,k==14,false,Dt,k>=14&&k<50);
        }
        Check(_ended&&_lastRun.seconds<=20.001f&&_lastRun.losses>=0,"351 pursuit input variant");
        Start351(3,1);
        for(int k=0;k<1230&&!_over;k++)Tick(k==14,k>=14&&k<100);
        Check(_ended&&_lastRun.seconds<=20.001f&&_lastRun.losses>=0,"351 escape input variant");
        Start351(0,0);
        Check(_abortFaults>0&&_count351==5,"351 missed gate reset retained");
        EndDrill();_recordPath=null;
    }
}
