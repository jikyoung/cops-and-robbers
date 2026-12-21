using System;
using System.IO;
using System.Collections;
using System.Globalization;
using UnityEngine;

public partial class ParkourLab {
    bool _batch354;
    static string Num(float v)=>v<0?"":v.ToString("F3",CultureInfo.InvariantCulture);
    IEnumerator EscapeChecks(string path){
        _hz=60;_settings=_follow=_firstPerson=_hide=_dual=false;
        _recordPath=null;_runs.Clear();
        var runner=new EscapePilot();
        var rows=new System.Collections.Generic.List<string>();
        rows.Add("level,gap,route,sample,hz,offset,cut_delay,result,seconds,wall_at,kick_at,kick_gap,half_second_gap,peak_gap_1.2s,climb_at,gate_at,lost_after_kick,tag_peak,boosted,caught_at,final_x,final_z");
        bool ok=true;
        for(int level=0;level<=3;level++)for(int g=0;g<3;g++)for(int way=0;way<2;way++){
            int pass=0,hit=0,climbed=0,buffed=0;
            for(int i=0;i<5;i++){
                float dx=(i-2)*.055f,delay=.095f;
                StartEscape(1,g,level);_batch354=true;
                runner.Prepare(way==1,dx,delay);
                ok&=!_started&&_touch==0&&Mathf.Abs(_near-Gaps[g])<.01f&&_left==EscapeTime;
                for(int k=0;k<11*_hz&&!_over;k++){
                    var m=runner.Read(Selected);Drive(Quaternion.Euler(0,-90,0)*m.d,m.fast,m.jump,m.vault,Dt,m.hold);
                }
                _batch354=false;
                if(_escapedGate)pass++;
                if(_caught)hit++;
                if(_atLift>=0)climbed++;
                if(_triggeredCut)buffed++;
                ok&=_ended&&_lastRun.mode=="escape10"&&(!_escapedGate||!_caught&&_players[1].slides>0)&&(!(_level<2||way==0)||!_triggeredCut);
                rows.Add(string.Join(",",level,Gaps[g],way==0?"stairs":"wall",i,_hz,dx.ToString("F3",CultureInfo.InvariantCulture),Num(delay),_lastRun.outcome,Num(EscapeTime-_left),Num(_atWall),Num(_atKick),Num(_kickLead),Num(_kickTime),Num(_bestLead),Num(_atLift),Num(_atGate),Num(_lostAfter),Num(_tagPeak),_triggeredCut?1:0,_caughtAt,Num(Selected.Position.x),Selected.Position.z.ToString("F2",CultureInfo.InvariantCulture)));
            }
            Debug.Log("354 COMPARE "+level+" "+Gaps[g]+" "+way+" exit="+pass+" caught="+hit+" up="+climbed+" boost="+buffed);
            if(level==FinalLevel&&way==1)Check(pass>=4&&buffed==5,"354 wall exit at "+Gaps[g]+" m");
            if(way==1)yield return null;
        }
        File.WriteAllLines(Path.Combine(path,"escape.csv"),rows);
        Check(ok&&rows.Count==121,"354 measured 120 and clean resets");
        var probes=new System.Collections.Generic.List<string>();
        probes.Add("role,level,gap,hz,offset,cut_delay,boosted,peak_tag,at_lip,half_second_gap,result,seconds,stage");
        _batch354=true;
        foreach(int h in new[]{30,60,120}){
            _hz=h;
            for(int g=0;g<3;g++){
                foreach(int level in new[]{0,2,3}){
                    int success=0,boost=0,up=0;
                    foreach(float dx in new[]{-.55f,-.27f,0f,.27f,.55f})foreach(float cut in new[]{.045f,.095f,.16f,.22f,.35f}){
                        StartEscape(1,g,level);
                        runner.Prepare(true,dx,cut);
                        for(int k=0;k<11*h&&!_over;k++){
                            var m=runner.Read(Selected);
                            Drive(Quaternion.Euler(0,-90,0)*m.d,true,m.jump,m.vault,Dt,m.hold);
                        }
                        if(_escapedGate)success++;
                        if(_triggeredCut)boost++;
                        if(_atLift>=0)up++;
                        probes.Add(string.Join(",",1,level,Gaps[g],h,dx.ToString("F3",CultureInfo.InvariantCulture),Num(cut),_triggeredCut?1:0,Num(_tagPeak),Num(_atLift),Num(_kickTime),_lastRun.outcome,Num(EscapeTime-_left),_caughtAt));
                        ok&=_over&&_ended&&(!(_triggeredCut&&cut>=.35f));
                    }
                    Debug.Log("354 STRESS "+level+" "+Gaps[g]+" "+h+" success="+success+" boost="+boost+" up="+up);
                }
                yield return null;
            }
        }
        var police=new System.Collections.Generic.List<string>();
        police.Add("gap,hz,thief,police,kick,climbs,result,seconds");
        int arrests=0,breakaways=0,hits=0;
        foreach(int rate in new[]{30,60,120}){
            _hz=rate;
            for(int g=0;g<3;g++)foreach(bool wall in new[]{false,true})foreach(bool chaseWall in new[]{false,true}){
                _rivalWall=wall;
                StartEscape(0,g,FinalLevel);
                runner.Prepare(chaseWall);
                for(int k=0;k<11*rate&&!_over;k++){
                    var m=runner.Read(Selected);
                    Drive(Quaternion.Euler(0,-90,0)*m.d,true,m.jump,m.vault,Dt,m.hold);
                }
                if(_caught)arrests++;
                if(_escapedGate)breakaways++;
                if(Selected.CleanKick)hits++;
                police.Add(string.Join(",",Gaps[g],rate,wall?"wall":"stairs",chaseWall?"wall":"stairs",Selected.CleanKick?1:0,Selected.climbs,_lastRun.outcome,Num(EscapeTime-_left)));
                ok&=_over&&_ended&&_lastRun.role==0&&_lastRun.gap==Gaps[g]&&_lastRun.mode=="escape10";
            }
        }
        File.WriteAllLines(Path.Combine(path,"police.csv"),police);
        Check(ok&&hits>0&&arrests>0&&breakaways>0&&police.Count==37,"354 police 36 caught="+arrests+" escaped="+breakaways+" cuts="+hits);
        _rivalWall=true;
        _batch354=false;_hz=60;
        File.WriteAllLines(Path.Combine(path,"timing.csv"),probes);
        Check(ok&&probes.Count==676,"354 steering input, 3 rates, 675 probes");
        for(int role=0;role<2;role++){
            StartEscape(role,role==0?0:1,FinalLevel);
            yield return "354-role-"+role;
            var p=Selected.Position;
            for(int i=0;i<12;i++)Drive(Vector3.zero,false,false,false,Dt);
            Check(!_started&&p==Selected.Position&&_left==EscapeTime,"354 wait "+role);
            runner.Prepare(true);
            for(int k=0;k<11*_hz&&!_over;k++){
                var m=runner.Read(Selected);
                Drive(Quaternion.Euler(0,-90,0)*m.d,true,m.jump,m.vault,Dt,m.hold);
                if(k==44||k==73||k==130)yield return "354-role-"+role+"-"+k;
            }
            Check(_over&&_ended&&_lastRun.role==role&&Selected.CleanKick&&(role==1?_escapedGate:_caught),"354 live role "+role+" "+_lastRun.outcome);
            yield return "354-role-"+role+"-end";
        }
        Start351(0,0);Check(_drill==0&&!_chase,"354 exit to old courses");
    }
}
