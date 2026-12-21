using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using UnityEngine;

public partial class ParkourLab
{
    // Render one real frame per Update. Do not use LabChecks.Walk, which advances
    // multiple simulation steps before the monitor can present a single frame.
    bool _stitchBench;
    void RunYardBench(float dt){
        if(_lap<0||_lapAge>=5.65f||_ended){
            if(_lap>=0)Debug.Log("YARD BENCH role="+_lap+" step="+_step+" misses="+_misses+" done="+_ended);
            _lap=(_lap+1)%2;_lapAge=0;_mark=0;_follow=false;
            Start351(0,_lap);
        }
        _lapAge+=dt;
        var p=Selected.Position;
        bool f=_mark==0&&p.x>=1.82f;if(f)_mark=1;
        bool j=_mark==1&&p.x>=5.48f;if(j)_mark=2;
        if(_mark==2&&Selected.grounded&&p.x>=10.19f&&p.y>1){j=true;_mark=3;}
        if(_mark==3&&p.x>=18.8f){Orbit(-90,0,true,dt);_mark=4;}
        if(_mark==4&&p.z>=3.42f){_mark=5;f=true;}
        Drive(Ahead,true,j,f,dt);
    }
    bool _longRun;
    int _lap=-1,_mark;
    float _lapAge;
    void DrivePerformanceRoute(float dt)
    {
        if(_stitchBench){RunYardBench(dt);return;}
        if(_lap<0 || _lapAge>=7.65f){
            _lap=(_lap+1)%3;_lapAge=0;_mark=0;
            _follow=false;StartRound(_lap==1?1:0,_lap==2?1:0,_lap+1);
        }
        _lapAge+=dt;
        float z=Selected.Position.z;
        bool press=false,hold=false,vault=false;
        if(_lap==2){
            RunZoom(Vector2.zero,true,Mathf.Sin(_lapAge*3.7f)*.78f,false,dt);
            if(_mark==0&&z>3.62f||_mark==1&&z>11.13f){vault=true;_mark++;}
            Drive(z<21?Ahead:Vector3.left,true,false,vault,dt);return;
        }
        if(_lap==1 && z>=5.67f && _mark==0){press=true;_mark=2;}
        if(_lap==1&&z>14&&z<15)_rear=true;else _rear=false;
        if(_lap!=1 && z>=5.64f && _mark==0){press=true;_mark=2;}
        if(_mark==2&&z<10.33f)hold=true;
        if(z>=15.47f&&_mark==2){press=true;_mark++;}
        if(z>=23.53f&&_mark==3){press=true;_mark++;}

        Drive(_lap!=2&&z>=17.78f&&z<22.91f&&Selected.Position.x>-1.5f?Ahead+Vector3.left:Ahead,true,press,vault,dt,hold||press);
    }
    IEnumerator RecordRun(string folder,string label)
    {
        _dual=false;_who=0;_equal=true;for(int i=0;i<2;i++)_players[i].tuning=Tuning.Sport(i);
        _settings=false;_distance=5.1f;_fov=55;StartRound(0);
        _lap=-1;
        double end=Time.realtimeSinceStartupAsDouble+2.5;
        do
        {
            DrivePerformanceRoute(Mathf.Min(Time.unscaledDeltaTime,.077f));
            yield return null;
        }while(Time.realtimeSinceStartupAsDouble<end);
        var monitor=Screen.mainWindowDisplayInfo;
        Debug.Log($"M1 START {label} display={monitor.width}x{monitor.height} surface={Screen.width}x{Screen.height} render={view.pixelWidth}x{view.pixelHeight} fullscreen={Screen.fullScreen} mode={Screen.fullScreenMode} scale={(_scene!=null)} gpu={SystemInfo.graphicsDeviceName} target={Application.targetFrameRate} vsync={QualitySettings.vSyncCount}");
        int focused=0,slow=0,longFrames=0;
        var samples=new List<double>(2400);
        var courses=new List<int>(2400);
        _lap=-1;
        double last=Time.realtimeSinceStartupAsDouble, start=last;
        int changed=0,initialWidth=Screen.width,initialHeight=Screen.height;
        do
        {
            DrivePerformanceRoute(Mathf.Min(Time.unscaledDeltaTime,.077f));
            yield return null;
            double now=Time.realtimeSinceStartupAsDouble;
            double ms=(now-last)*1000;last=now;
            if(ms>20)slow++;
            if(ms>33.34)longFrames++;
            if(Application.isFocused)focused++;
            if(Screen.width!=initialWidth||Screen.height!=initialHeight)changed++;
            samples.Add(ms);courses.Add(_lap);
        }while(last-start<(_longRun?43.0:21.5));
        double elapsed=last-start;
        int n=samples.Count;
        using(var output=new StreamWriter(Path.Combine(folder,label+".csv")))
        {
            output.WriteLine("frame,course,elapsed_ms");
            for(int k=0;k<n;k++)output.WriteLine((k+1)+","+(courses[k]+1)+","+samples[k].ToString("F4",CultureInfo.InvariantCulture));
        }
        samples.Sort();
        double P(double q)=>samples[Math.Max(0,(int)Math.Ceiling(n*q)-1)];
        Debug.Log(FormattableString.Invariant($"M1 RESULT {label} elapsed={elapsed:F2} frames={n} focus={focused} resized={changed} fps={n/elapsed:F2} p50={P(.50):F2} p95={P(.95):F2} p99={P(.99):F2} max={P(1):F2} over20={slow} over33={longFrames}"));
        Check(_fps>0 && _fpsText.Contains("FPS") && _costText.Contains("ms"),"FPS readout "+label);
        Check(!_pixelError && (_reference || (_sceneWidth<=1920 && _sceneHeight<=1080 && view.pixelWidth==_sceneWidth && view.pixelHeight==_sceneHeight)),"render cap "+label);
        Check(changed==0,"constant output "+label);
        if(!_reference && Screen.fullScreen && monitor.width==3840 && monitor.height==2160)
            Check(_sceneWidth==1920 && _sceneHeight==1080,"1080p on external 4K");
        if(!_reference)
        {
            StartRound(0);
            for(int i=0;i<55;i++){Simulate(Ahead,true,false,false,1/60f);yield return null;}
            yield return new WaitForEndOfFrame();
            var picture=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,label+".png"),picture.EncodeToPNG());
            Destroy(picture);
            yield return null;
        }
    }
    IEnumerator ProfileTrack(string folder,string[] args)
    {
        _stitchBench=Array.IndexOf(args,"-stitchBench")>=0;
        _longRun=Array.IndexOf(args,"-longRun")>=0;
        Directory.CreateDirectory(folder);
        for(int i=0;i<10;i++)yield return null;
        if(Array.IndexOf(args,"-compareNative")>=0)
        {
            yield return RecordRun(folder,"native");
            ConfigureDisplay(false);
        }
        bool swap=Array.IndexOf(args,"-testScreen")>=0;
        if(swap && !Screen.fullScreen)
        {
            ToggleScreen();yield return new WaitForSecondsRealtime(2.1f);
        }
        yield return RecordRun(folder,"m1");
        if(swap)
        {
            Check(Screen.fullScreen,"fullscreen enabled");
            if(Screen.fullScreen){ToggleScreen();yield return new WaitForSecondsRealtime(2.1f);}
            Check(!Screen.fullScreen && !_pixelError && _sceneWidth<=1920 && _sceneHeight<=1080,"window restored");
        }
        Debug.Log("M1 END failures="+_fails);
        Application.Quit(_fails==0?0:3);
    }
}
