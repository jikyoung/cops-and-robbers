using System;
using UnityEngine;

public partial class ParkourLab
{
    // Fullscreen uses Unity's display scaler. Oversized non-Retina windows
    // still get a capped scene target without forcing a resize.
    const int MaxSceneWidth=1920,MaxSceneHeight=1080;
    RenderTexture _scene;
    bool _profileRun,_reference,_pixelError,_screenRequested;
    int _outputWidth,_outputHeight,_sceneWidth,_sceneHeight;
    int _windowWidth=1280,_windowHeight=720;
    double _fpsStart;
    int _fpsFrames;
    float _fps;
    string _fpsText="— FPS",_costText="",_sizeText="";
    static Vector2Int FitScene(int width,int height)
    {
        float s=Mathf.Min(1f,Mathf.Min(MaxSceneWidth/(float)Mathf.Max(1,width),MaxSceneHeight/(float)Mathf.Max(1,height)));
        return new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(s*width),1,MaxSceneWidth),
            Mathf.Clamp(Mathf.RoundToInt(s*height),1,MaxSceneHeight));
    }
    void ConfigureDisplay(bool reference)
    {
        _reference=reference;
        _outputWidth=_outputHeight=0;
        QualitySettings.shadowDistance=reference?48:24;
        QualitySettings.shadows=reference?ShadowQuality.All:ShadowQuality.HardOnly;
        QualitySettings.shadowResolution=ShadowResolution.High;
        QualitySettings.shadowCascades=reference?2:0;
        QualitySettings.antiAliasing=reference?4:0;
        QualitySettings.skinWeights=SkinWeights.FourBones;
        view.allowHDR=reference;
        view.allowMSAA=reference;
        SetPacing(Application.isFocused);
        RefreshSize();
    }
    void SetPacing(bool focused)
    {
        bool active=focused||_checking;
        double hz=Screen.currentResolution.refreshRateRatio.value;
        // A single display sync at 60 Hz avoids a second, competing frame timer.
        QualitySettings.vSyncCount=active && !_reference && hz>=59 && hz<=61?1:0;
        Application.targetFrameRate=active?60:10;
        ClearCounter();
    }
    void ToggleScreen()
    {
        if(Application.isEditor)return;
        if(Screen.fullScreen)
            Screen.SetResolution(_windowWidth,_windowHeight,FullScreenMode.Windowed);
        else
        {
            _windowWidth=Screen.width;_windowHeight=Screen.height;
            var monitor=Screen.mainWindowDisplayInfo;
            var size=FitScene(monitor.width,monitor.height);
            Screen.SetResolution(size.x,size.y,FullScreenMode.FullScreenWindow);
        }
    }
    void ReleaseScene()
    {
        if(_scene==null)return;
        if(view!=null)view.targetTexture=null;
        _scene.Release();Destroy(_scene);_scene=null;
    }
    void OnDestroy()=>ReleaseScene();
    void RefreshSize()
    {
        int w=Screen.width,h=Screen.height;
        if(w<1 || h<1 || (w==_outputWidth && h==_outputHeight))return;
        _outputWidth=w;_outputHeight=h;
        var size=_reference?new Vector2Int(w,h):FitScene(w,h);
        bool offscreen=!_reference && (w>size.x || h>size.y);
        if(!Screen.fullScreen || !offscreen)_screenRequested=false;
        else if(!Application.isEditor && !_screenRequested)
        {
            // A fullscreen launch or a macOS fullscreen shortcut may bypass G.
            // Request once per transition. Keep the texture fallback if macOS declines.
            _screenRequested=true;
            Screen.SetResolution(size.x,size.y,FullScreenMode.FullScreenWindow);
        }
        if(_scene && (!offscreen || size.x!=_scene.width || size.y!=_scene.height))ReleaseScene();
        if(offscreen && !_scene)
        {
            _scene=new RenderTexture(size.x,size.y,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){
                name="Training scene",useMipMap=false,autoGenerateMips=false,
                antiAliasing=1,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            if(!_scene.Create())
            {
                ReleaseScene();_pixelError=true;
                Debug.LogWarning("Unable to create a reduced render target. Using the display buffer.");
            }
            else view.targetTexture=_scene;
        }
        if(_scene)view.aspect=(float)size.x/size.y;
        else view.ResetAspect();
        _sceneWidth=_scene?_scene.width:w;
        _sceneHeight=_scene?_scene.height:h;
        _sizeText="3D  "+_sceneWidth+" × "+_sceneHeight;
        ClearCounter();
        Debug.Log("LAB DISPLAY output="+w+"x"+h+" scene="+_sceneWidth+"x"+_sceneHeight+
            " scaled="+(_scene!=null)+" mode="+Screen.fullScreenMode+" vsync="+QualitySettings.vSyncCount);
    }
    void ClearCounter()
    {
        _fpsStart=-1;_fpsFrames=0;_fps=0;
        _fpsText="— FPS";_costText="";
    }
    void UpdateCounter()
    {
        double now=Time.realtimeSinceStartupAsDouble;
        // Don't charge a partial frame (startup or resolution change) to the next sample.
        if(_fpsStart<0){_fpsStart=now;return;}
        double span=now-_fpsStart;
        _fpsFrames++;
        if(span<.4)return;
        _fps=(float)(_fpsFrames/span);
        _fpsText=_fps.ToString("0.0")+" FPS";
        _costText=(1000.0*span/_fpsFrames).ToString("0.0")+" ms";
        _fpsFrames=0;_fpsStart=now;
    }
    void PresentScene()
    {
        if(_scene && Event.current.type==EventType.Repaint)
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),_scene,ScaleMode.StretchToFill,false);
    }
    void DisplayStats()
    {
        Panel(773,18,181,54,Navy,12);
        if(_checking && !_profileRun)
            Text(786,21,157,26,"동작 검사 중",15,Light,true);
        else
        {
            Text(786,21,92,26,_fpsText,16,_fps>=55?Mint:_fps>0?Gold:Light,true);
            Right(870,22,71,24,_costText,13,Light);
        }
        Text(786,46,159,20,_sizeText,13,Sub);
        if(_settings && Button(W-315,631,297,36,Screen.fullScreen?"G    창 모드":"G    전체 화면",false,Light,14))ToggleScreen();
    }
}
