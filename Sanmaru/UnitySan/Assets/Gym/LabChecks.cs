using System;
using System.Collections;
using System.IO;
using UnityEngine;

public partial class ParkourLab
{
    int _hz=60, _fails;
    static readonly Vector3 Ahead=Vector3.forward;
    void Check(bool test,string message)
    {
        if(!test)_fails++;
        Debug.Log((test?"PASS ":"FAIL ")+message+"   "+Selected.Position.ToString("F2"));
    }
    float Dt=>1f/_hz;
    void Tick(bool jump=false,bool hold=false,bool vault=false){Drive(Ahead,true,jump,vault,Dt,hold);}
    void Until(float z,bool hold=false){
        for(int k=0;k<_hz*4&&Selected.Position.z<z;k++)Tick(false,hold);
    }
    void Steer(float x,float z,int frames=240){
        for(int k=0;k<frames;k++){
            var p=Selected.Position;
            var v=new Vector3(x-p.x,0,z-p.z);
            if(v.magnitude<.22f)return;
            Drive(v.normalized,true,false,false,Dt);
        }
    }
    void CrossCanopy(){
        Until(17.78f);
        for(int j=0;j<_hz&&Selected.Position.z<22.94f && Selected.Position.x>-1.50f;j++)
            Drive(Ahead+Vector3.left,true,false,false,Dt);
        Until(23.15f);
    }
    bool Visible(Vector3 pt){
        var v=view.WorldToViewportPoint(pt);
        return v.z>0&&v.x>.012f&&v.x<.988f&&v.y>.065f&&v.y<.90f &&
            !Physics.Linecast(view.transform.position,pt,RunnerMotor.Ground);
    }
    IEnumerator ScriptedRun()
    {
        yield return null;yield return null;
        Check(_station==0&&!_dual&&_who==0,"street start");
        yield return "01-Start";
        _map=true;CameraStep(0);yield return "02-Map";_map=false;
        foreach(int hz in new[]{60,30,120}){
            _hz=hz;
            for(int i=0;i<2;i++){
                _follow=true;_dual=false;_equal=false;_who=i;
                string id=i+"-"+hz+"Hz ";
                var r=Selected;
                bool pics=hz==60;
                Restart(0);
                Until(5.6f);Tick(true,true);
                for(int k=0;k<2*hz && !r.Hanging;k++)Tick(false,true);
                Check(r.Hanging,id+"hold grip "+r.HandError);
                if(pics){
                    yield return "03-Hang"+i;
                    _hide=true;yield return "11-Climb"+i;_hide=false;
                }
                Until(13.5f,true);Check(r.climbs==1&&r.grounded&&Mathf.Abs(r.Position.y-2.4f)<.06f,id+"2.40 climb");
                Until(15.44f);
                if(pics&&i==0)yield return "04-Launch";
                Tick(true);CrossCanopy();
                Check(r.grounded&&Mathf.Abs(r.Position.y-2.4f)<.08f&&r.Position.x<-.55f,id+"awning diagonal");
                if(pics){
                    bool clear=true;
                    foreach(float x in new[]{-4.55f,.2f})foreach(float z in new[]{27.5f,31.86f})clear&=Visible(new Vector3(x,3.69f,z));
                    Check(clear&&Visible(r.Position+Vector3.up*.15f),id+"view from takeoff");
                    yield return "05-Awning"+i;
                }
                Until(23.44f);
                Tick(true);Until(30);
                Check(r.grounded&&Mathf.Abs(r.Position.y-3.6f)<.08f,id+"landing");
                Until(44.36f);Check(_finish[i]>0 && _paths[i]==3,id+"finish via wall "+_finish[i]);
                if(pics&&i==0)yield return "06-Court";
                Restart(0);Until(5.6f);Tick(true,true);Until(15.44f,true);Tick(true);Until(23.5f);Tick(true);Until(29.63f);
                for(int j=0;j<hz*.35f;j++)Tick();
                Check(_paths[i]==4 && r.Position.y<.12f,id+"straight overshoot");
                _follow=false;Steer(6.8f,28.6f);Until(44.4f);
                Check(_finish[i]>0&&_paths[i]==4,id+"overshoot detour");_follow=true;
                Restart(0);Check(!r.OnWall&&r.climbs==0&&_finish[i]==0&&r.grounded,id+"restart");
                Until(5.55f);Tick(true);
                for(int j=0;j<hz;j++)Tick();
                Check(r.climbs==0&&r.Position.z<8,id+"tap stays jump");
                Restart(0);Tick(true,true);Until(12,true);Check(r.climbs==1,id+"early hold");
                Restart(0);Until(5.68f);Tick(true,true);
                for(int j=0;j<2*hz&&!r.Hanging;j++)Tick(false,true);
                for(int j=0;j<hz*.16f;j++)Drive(Vector3.left,true,false,false,Dt,true);
                Check(r.kicks==1 && r.Position.x<1.20f && !r.grounded,id+"push left");
                Restart(0);Until(5.85f);Tick(true,true);
                for(int j=0;j<2*hz&&!r.Hanging;j++)Tick(false,true);
                for(int j=0;j<hz*1.56f;j++)Drive(Vector3.zero,false,false,false,Dt);
                Check(!r.OnWall&&r.grounded&&r.Position.y<.09f&&r.climbs==0,id+"release and drop");
                Restart(4);Until(5.90f);Tick(true,true);
                for(int j=0;j<hz*1.22f;j++)Tick(false,true);
                Check(r.climbs==1&&r.Position.y>3.19f,id+"3.25 high wall");
                if(i==1){
                    Until(14.54f);
                    for(int j=0;j<hz && r.Position.z<15.43f;j++)Drive(Ahead+Vector3.left,true,false,false,Dt);
                    Drive(Ahead+Vector3.left,true,true,false,Dt);
                    for(int j=0;j<2*hz&&r.Position.z<22.95f&&r.Position.x>-1.45f;j++)
                        Drive(Ahead+Vector3.left,true,false,false,Dt);
                    Until(23.45f);
                    Check(r.grounded&&Mathf.Abs(r.Position.y-2.4f)<.08f&&r.Position.x<-.55f,id+"high wall to awning");
                    Tick(true);Until(44.35f);Check(_finish[i]>0&&_paths[i]==3,id+"high wall to court");
                }
                Restart(4);r.tuning.wall=3.55f;Until(5.8f);Tick(true,true);Until(11,true);
                Check(r.climbs==1,id+"limit override");r.tuning=Tuning.Sport(i);
                _follow=false;
                Restart(1);Until(13.95f);if(pics&&i==0)yield return "07-Arch";
                Steer(-7.68f,16.66f);Until(28);Steer(-3.77f,31.24f);Until(44.4f);
                Check(_finish[i]>0&&r.jumps==0&&_paths[i]==1,id+"walk via arch "+_finish[i]);
                Restart(2);Until(7.18f);Tick(false,false,true);Until(8.15f);if(pics)yield return "13-Vault"+i;Until(10.49f);
                Check(r.vaults==1,id+"vault");
                Tick(true,true);Until(16.33f,true);
                Check(r.grounded&&Mathf.Abs(r.Position.y-1.2f)<.11f,id+"vault deck");
                Tick(true);Until(23.55f);Tick(true);Until(44.4f);
                Check(_finish[i]>0,id+"finish vault lane "+_finish[i]);
                if(!pics)continue;
                for(int gap=0;gap<2;gap++){
                    Restart(0);Until(5.85f);Tick(true,true);Until(15.45f,true);
                    if(gap==1){Tick(true);Until(23.74f);}
                    for(int j=0;j<52;j++)Tick();
                    Check(r.Position.y<.10f&&_paths[i]==4,id+"miss gap "+gap);
                    if(i==0)yield return "08-Fall"+gap;
                    Check(Visible(r.Position+Vector3.up*.25f),id+"feet visible on fall "+gap);
                    Steer(6.9f,25.65f);Until(44.4f);
                    Check(_finish[i]>0 && _paths[i]==4,id+"recover "+gap+" "+_finish[i]);
                }
                Restart(0);Steer(1.55f,2.2f);Steer(-8.35f,4.2f);Steer(-9.78f,14.9f);Steer(-7.45f,16.7f);Until(44.3f);
                Check(_finish[i]>0&&r.jumps==0,id+"from main fork to arch "+_finish[i]);
            }
        }
        _hz=60;_follow=true;_who=0;Restart(0);Pair();ToggleEqual();
        Until(5.62f);Tick(true,true);Until(15.48f,true);Tick(true);CrossCanopy();Until(23.48f);
        yield return "09-Compare";_hide=true;yield return "12-Tandem";_hide=false;Tick(true);Until(44.5f);
        Check(_finish[0]>0&&_finish[1]>0,"both finish on matched settings");
        Pair();Choose(1);Check(_who==1&&!_dual&&_finish[1]==0&&!_players[0].Model.gameObject.activeSelf,"switch to magpie");
        ToggleEqual();_settings=true;yield return "10-Settings";
    }
    IEnumerator Verify(string path)
    {
        bool ridesOnly=Array.IndexOf(Environment.GetCommandLineArgs(),"-rideOnly")>=0;
        bool reel=Array.IndexOf(Environment.GetCommandLineArgs(),"-motionReel")>=0;
        bool yardOnly=Array.IndexOf(Environment.GetCommandLineArgs(),"-yardOnly")>=0;
        bool yardFilm=Array.IndexOf(Environment.GetCommandLineArgs(),"-yardFilm")>=0;
        bool only351=Array.IndexOf(Environment.GetCommandLineArgs(),"-only351")>=0;
        bool viewOnly=Array.IndexOf(Environment.GetCommandLineArgs(),"-viewOnly")>=0;
        bool routeOnly=Array.IndexOf(Environment.GetCommandLineArgs(),"-routeOnly")>=0;
        bool escapeOnly=Array.IndexOf(Environment.GetCommandLineArgs(),"-escapeOnly")>=0;
        bool handsOnly=Array.IndexOf(Environment.GetCommandLineArgs(),"-handsOnly")>=0;
        bool stitchOnly=Array.IndexOf(Environment.GetCommandLineArgs(),"-stitchOnly")>=0;
        foreach(var cases in stitchOnly?new IEnumerator[]{StitchChecks()}:handsOnly?new IEnumerator[]{HandChecks(path)}:escapeOnly?new IEnumerator[]{EscapeChecks(path)}:routeOnly?new IEnumerator[]{RouteChecks()}:viewOnly?new IEnumerator[]{ViewChecks()}:only351?new IEnumerator[]{TrialChecks351(path)}:yardFilm?new IEnumerator[]{YardFilm()}:yardOnly?new IEnumerator[]{YardChecks()}:reel?new IEnumerator[]{MovementPreview()}:ridesOnly?new IEnumerator[]{RideChecks()}:new IEnumerator[]{ScriptedRun(),Extras(),CornerCases(),V3Checks(),ContactChecks(),RideChecks(),YardChecks(),TrialChecks351(path),ViewChecks(),RouteChecks(),EscapeChecks(path),HandChecks(path),StitchChecks()})
        while(true)
        {
            bool more=false;
            try{more=cases.MoveNext();}
            catch(Exception e){Debug.LogException(e);_fails++;}
            if(!more)break;
            if(cases.Current is string name)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);tex.Apply();
                File.WriteAllBytes(Path.Combine(path,name+".png"),tex.EncodeToPNG());Destroy(tex);
                Debug.Log("Captured "+name);yield return null;
            }
            else yield return null;
        }
        Debug.Log("TRAINING CHECKS failures="+_fails);
        Application.Quit(_fails==0?0:3);
    }
}
