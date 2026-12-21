using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
public partial class ParkourLab {
    IEnumerator HandChecks(string path){
        EndDrill();_follow=_firstPerson=_settings=_hide=_dual=_map=false;_hz=60;
        _batch354=false;_manual355=true;_rivalWall=false;
        string records=Path.Combine(path,"hands-results.jsonl");
        File.WriteAllText(records,"");ReadRuns(records);
        var a=_players[0];var b=_players[1];
        void Place(Vector3 offset){
            a.ResetAt(new Vector3(4,0,-10.85f));a.yaw=90;a.Draw(0);
            b.ResetAt(a.Position+offset);b.yaw=90;b.Draw(0);Sense(0);
        }
        void Frame(){
            Windup355(Dt);a.Draw(Dt);b.Draw(Dt);Score(Dt);
        }
        foreach(int rate in new[]{30,60,120}){
            _hz=rate;
            string id="355 "+rate+"Hz ";
            StartEscape(0,0,FinalLevel);Place(Vector3.right*1.12f);
            for(int i=0;i<rate;i++)Frame();
            Check(!_caught&&_touch==0&&_attempts355==0,id+"standing close requires input");
            QueueHand();for(int i=0;i<rate&&!_over;i++)Frame();
            Check(_caught&&_attempts355==1&&_palmGap<=JacketRadius&&_age355>=SweepStart-.0001f,id+"hand at jacket");
            StartEscape(0,0,FinalLevel);Place(Vector3.right*1.41f);QueueHand();
            for(int i=0;i<rate*.25f;i++)Frame();
            Check(!_caught&&_miss355==1&&_cool355>.39f,id+"outside reach");
            Place(Vector3.right);
            for(int i=0;i<rate*.34f;i++){QueueHand();Frame();}
            Check(!_over&&_attempts355==1&&_cool355>0,id+"miss recovery blocks spam");
            for(int i=0;i<rate*.15f;i++)Frame();
            Check(!_over&&_attempts355==1&&_cool355==0,id+"no buffered recapture");
            QueueHand();for(int i=0;i<rate&&!_over;i++)Frame();
            Check(_caught&&_attempts355==2&&_miss355==1,id+"fresh second press");
            StartEscape(0,0,FinalLevel);Place(Vector3.right);QueueHand();Frame();
            Place(Vector3.forward);a.yaw=0;
            for(int i=0;i<rate*.3f&&!_over;i++)Frame();
            Check(!_caught&&_miss355==1,id+"sidestep escapes committed reach");
            foreach(int kind in new[]{0,1,2}){
                StartEscape(0,0,FinalLevel);
                Place(kind==0?Vector3.left:kind==1?Vector3.right+Vector3.up*1.45f:Vector3.right);
                GameObject wall=null;
                if(kind==2){
                    wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    wall.layer=8;wall.transform.position=a.Position+new Vector3(.5f,1,0);
                    wall.transform.localScale=new Vector3(.08f,2.5f,1.6f);Physics.SyncTransforms();Sense(0);
                }
                QueueHand();for(int i=0;i<rate*.3f&&!_over;i++)Frame();
                Check(!_caught&&_miss355==1&&(kind!=2||!_seen),id+"blocked "+new[]{"behind","height","solid wall"}[kind]);
                if(wall){wall.SetActive(false);Destroy(wall);Physics.SyncTransforms();}
            }
            StartEscape(0,3,FinalLevel);Tick();QueueHand();Tick();
            SwitchHands();
            var reset=_runs[_runs.Count-1];
            Check(reset.outcome=="reset"&&reset.captureRule=="hand"&&reset.gap==2.5f&&reset.reaches==1&&
                !Hands&&_left==EscapeTime&&_attempts355==0&&_cool355==0&&!_swing&&!_started&&_gapIndex==3,id+"switch + log");
            Place(Vector3.right);
            int frames=0;
            for(;frames<rate&&!_over;frames++)Frame();
            Check(_caught&&frames==Mathf.CeilToInt(TagTime*rate)&&_attempts355==0,id+"legacy dwell frames "+frames);
            SwitchHands();Check(Hands&&!_over&&_touch==0&&_level==FinalLevel&&_who==0,id+"clear A to B");
            StartEscape(0,0,FinalLevel);
            for(int i=0;i<rate*2&&!_over;i++)Tick();
            Check(!_caught&&_attempts355==0&&_miss355==0,id+"sprint no input");
            foreach(int role in new[]{0,1}){
                foreach(bool hand in new[]{false,true}){
                    _manual355=hand;
                    StartEscape(role,0,FinalLevel);
                    string tag=role+"-"+(hand?"B":"A");
                    if(rate==60&&hand)yield return "355-"+tag+"-start";
                    bool cue=false;
                    for(int i=0;i<rate*4&&!_over;i++){
                        if(role==0&&hand&&CanReach355()&&_attempts355==0){
                            if(rate==60)yield return "355-ready";
                            QueueHand();
                        }
                        Tick();
                        if(rate==60&&hand&&!cue&&_swing&&_age355>=.075f){cue=true;yield return "355-"+tag+"-reach";}
                    }
                    Check(_caught&&_ended&&_lastRun.captureRule==(hand?"hand":"auto")&&_lastRun.role==role&&
                        _attempts355==(hand?1:0),id+"straight "+tag+" seconds="+(EscapeTime-_left).ToString("F3")+" attempts="+_attempts355);
                    if(rate==60){
                        Check(Mathf.Abs(view.transform.forward.z)>.65f&&_hiddenBody<0,id+"contact side view "+tag);
                        yield return "355-"+tag+"-end";
                    }
                    if(rate==60&&hand&&role==0){_hide=true;yield return "355-touch";_hide=false;}
                }
                Check(Previous355(false)!="기록 없음"&&Previous355(true)!="기록 없음",id+"paired results "+role);
            }
            yield return null;
        }
        _hz=60;_manual355=true;
        foreach(int role in new[]{0,1}){
            foreach(bool sprint in new[]{true,false}){
                if(sprint)Start351(3,role);else StartRound(role,0,0);
                float duration=sprint?SprintSeconds:Duration;
                Check(Hands&&_left==duration&&_who==role,"355 local mode "+duration+"s role="+role);
                SwitchHands();Check(!Hands&&_left==duration&&_who==role,"355 switch auto "+duration+"s role="+role);
                SwitchHands();Place(Vector3.right);
                if(role==0)QueueHand();
                for(int k=0;k<_hz&&!_over;k++)Frame();
                Check(_caught&&_ended&&_lastRun.captureRule=="hand","355 manual "+duration+"s role="+role);
            }
        }
        var rows=new List<string>{"role,rule,gap_m,route,hz,delay_s,outcome,seconds,reaches,misses,unseen_s,result"};
        string Num355(float v)=>v.ToString("0.000",CultureInfo.InvariantCulture);
        bool ok=true;
        foreach(int role in new[]{0,1})foreach(int gap in GapOrder)foreach(bool wall in new[]{false,true}){
            foreach(bool hand in new[]{false,true}){
                _manual355=hand;_rivalWall=wall;
                StartEscape(role,gap,FinalLevel);
                var runner=new EscapePilot();runner.Prepare(wall);
                for(int k=0;k<11*_hz&&!_over;k++){
                    if(role==0&&hand&&CanReach355())QueueHand();
                    var m=runner.Read(Selected);
                    Drive(Quaternion.Euler(0,-90,0)*m.d,true,m.jump,m.vault,Dt,m.hold);
                }
                ok&=_ended&&_over&&_lastRun.gap==Gaps[gap]&&_lastRun.role==role&&_lastRun.captureRule==(hand?"hand":"auto");
                if(role==1&&wall&&hand&&Gaps[gap]==3)Check(_escapedGate,"355 magpie wall escape at 3m");
                rows.Add(string.Join(",",role==0?"tiger":"magpie",hand?"B":"A",Num355(Gaps[gap]),wall?"wall":"stairs",_hz,"0",_lastRun.outcome,Num355(EscapeTime-_left),_attempts355,_miss355,Num355(_blind),_reason355));
            }
            yield return null;
        }
        Check(ok&&rows.Count==33,"355 four gaps, both roles and both routes");
        _rivalWall=false;_manual355=true;
        foreach(float delay in new[]{.10f,.20f,.30f,.40f,.50f}){
            StartEscape(0,0,FinalLevel);
            int trigger=-1;
            for(int k=0;k<_hz*10+2&&!_over;k++){
                if(trigger<0&&CanReach355())trigger=k+Mathf.RoundToInt(delay*_hz);
                if(trigger==k)QueueHand();
                Tick();
            }
            rows.Add(string.Join(",","tiger","B","2.000","straight-one-press",_hz,Num355(delay),_lastRun.outcome,Num355(EscapeTime-_left),_attempts355,_miss355,Num355(_blind),_reason355));
        }
        bool dodged=false;
        foreach(bool resume in new[]{true,false})
        foreach(float threshold in new[]{1.60f,1.52f,1.45f,1.40f,1.35f,1.30f}){
            foreach(bool hand in new[]{false,true}){
                _manual355=hand;StartEscape(1,0,FinalLevel);
                int cut=-1;
                for(int k=0;k<_hz*4&&!_over;k++){
                    if(cut<0&&_endLead<=threshold)cut=k;
                    Drive(cut<0||resume&&k-cut>=13?Ahead:Vector3.left,true,false,false,Dt);
                    if(resume&&hand&&!dodged&&_miss355==1&&_cool355==RecoverTime)yield return "355-dodge";
                }
                dodged|=resume&&hand&&_miss355>0;
                if(!resume&&hand)Check(_caught,"355 second grab at wall "+threshold+" gap="+_endLead+" reaches="+_attempts355);
                rows.Add(string.Join(",","magpie",hand?"B":"A","2.000",(resume?"juke-at-":"into-wall-at-")+Num355(threshold)+"m",_hz,"0",_caught?"caught":"free-at-4s",Num355(EscapeTime-_left),_attempts355,_miss355,Num355(_blind),_reason355));
            }
        }
        Check(dodged,"355 real movement forces a miss");
        File.WriteAllLines(Path.Combine(path,"hands.csv"),rows);
        int count=_runs.Count;ReadRuns(records);
        Check(count==_runs.Count&&count>=rows.Count&&_storageError=="","355 persisted results "+count);
        _recordPath=null;
        Start351(0,0);Check(!Hands&&!_chase&&_attempts355==0,"355 no hand input on course");
    }
}