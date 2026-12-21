using UnityEngine;

public partial class ParkourLab
{
    static readonly Color Navy=new Color(.006f,.021f,.039f,.967f),Card=new Color(.018f,.052f,.084f,.986f),
        Field=new Color(.042f,.091f,.127f,1), Light=new Color(.97f,.98f,.978f),
        Sub=new Color(.684f,.782f,.814f), Gold=new Color(1,.704f,.233f),
        Mint=new Color(.321f,.921f,.804f), TextInk=new Color(.029f,.102f,.142f);
    Color Accent=>_who==0?Gold:Mint;
    GUIStyle _type;
    float U=>_uiScale;
    float W=>Screen.width/U;
    float H=>Screen.height/U;
    Rect Box(float x,float y,float w,float h)=>new Rect(x*U,y*U,w*U,h*U);
    void Panel(float x,float y,float w,float h,Color color,float radius=9)
    {
        if(Event.current.type!=EventType.Repaint)return;
        GUI.DrawTexture(Box(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius*U);
    }
    void Text(float x,float y,float w,float h,string s,float size,Color color,bool bold=false,TextAnchor ta=TextAnchor.MiddleLeft)
    {
        if(Event.current.type!=EventType.Repaint)return;
        _type.fontSize=Mathf.RoundToInt(size*U);
        _type.normal.textColor=color;
        _type.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
        _type.alignment=ta;
        GUI.Label(Box(x,y,w,h),s,_type);
    }
    void Right(float x,float y,float w,float h,string s,float size,Color c,bool bold=false)
        =>Text(x,y,w,h,s,size,c,bold,TextAnchor.MiddleRight);
    bool Button(float x,float y,float w,float h,string label,bool on,Color tint,float size=15)
    {
        var rect=Box(x,y,w,h);
        bool hover=rect.Contains(Event.current.mousePosition);
        Panel(x,y,w,h,on?tint:hover?new Color(.082f,.153f,.185f):Field,7);
        Text(x,y,w,h,label,size,on?TextInk:Light,true,TextAnchor.MiddleCenter);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    const float Rail=257;
    static Rect SliderTarget(float x,float y)=>new Rect(x-6,y+22,Rail+12,25);
    static float RailValue(float pointer,float origin,float low,float high,float step)
    {
        float u=Mathf.Clamp01((pointer-origin)/Rail);
        return Mathf.Clamp(Mathf.Round(Mathf.Lerp(low,high,u)/step)*step,low,high);
    }
    void Slider(float x,float y,string name,string unit,ref float v,float low,float high,float step,string format)
    {
        const float width=Rail;
        var hit=SliderTarget(x,y);
        var rect=Box(hit.x,hit.y,hit.width,hit.height);
        int id=GUIUtility.GetControlID(FocusType.Passive,rect);
        var evt=Event.current;
        var kind=evt.GetTypeForControl(id);
        if(kind==EventType.MouseDown && evt.button==0 && rect.Contains(evt.mousePosition)) GUIUtility.hotControl=id;
        bool hot=GUIUtility.hotControl==id;
        if(hot && (kind==EventType.MouseDown || kind==EventType.MouseDrag))
        {
            v=RailValue(evt.mousePosition.x/U,x,low,high,step);
            Changed();evt.Use();
        }
        if(hot && kind==EventType.MouseUp){GUIUtility.hotControl=0;evt.Use();}
        Text(x,y,width,21,name,15,Light,true);
        Right(x,y,width,21,v.ToString(format)+" "+unit,16,Accent,true);
        Panel(x,y+32,width,5,Field,2.5f);
        float len=Mathf.InverseLerp(low,high,v)*width;
        if(len>0)Panel(x,y+32,len,5,Accent,2.5f);
        float r=hot||rect.Contains(evt.mousePosition)?8.5f:7;
        Panel(x+len-r,y+34.5f-r,r*2,r*2,Accent,r);
        Panel(x+len-2.5f,y+32,5,5,TextInk,2.5f);
    }
    void Settings()
    {
        float x=W-315,y=18;
        Panel(x,y,297,564,Navy,15);
        Text(x+19,y+13,180,28,"캐릭터 설정",20,Light,true);
        Right(x+153,y+13,124,28,_wasChanged?"저장 중":"자동 저장",13,Sub);
        if(Button(x+18,y+55,126,37,_names[0],_who==0,Gold))Choose(0);
        if(Button(x+152,y+55,126,37,_names[1],_who==1,Mint))Choose(1);
        if(_chase)Text(x+19,y+103,260,34,"추격 일시 정지     T    경기 복귀",15,Mint,true);
        else if(Button(x+18,y+103,260,34,_dual?"C    나란히 달리기 켜짐":"C    나란히 달리기",_dual,PaleBlue,14))Pair();
        if(Button(x+18,y+152,126,32,_extra?"Y   이동 · 점프":"이동 · 점프",!_extra,Light,14))_extra=false;
        if(Button(x+152,y+152,126,32,_extra?"조향 · 시점":"Y   조향 · 시점",_extra,Light,14))_extra=true;
        Tuning profile=Active;
        float a=x+20,b=y+200;
        if(!_extra)
        {
            if(Selected.equalLaunch){
                Panel(a,b+1,Rail,151,Card,9);
                Text(a+12,b+9,236,32,"같은 출발 조건",16,Mint,true);
                Text(a+12,b+44,236,26,"속도 6.6 m/s    가속 24 m/s²",15,Light);
                Text(a+12,b+74,236,26,"점프 높이 1.74 m",15,Light);
                if(Button(a+10,b+107,236,33,"Z   캐릭터별 설정으로 전환",false,Light,14))ToggleEqual();
            }else{
            Slider(a,b,"최고 속도   -  =","m/s",ref profile.speed,3,11,.1f,"0.0");
            Slider(a,b+56,"점프 높이   [  ]","m",ref profile.height,.40f,2.60f,.01f,"0.00");
            Slider(a,b+112,"가속도   U  I","m/s²",ref profile.acceleration,6,48,1,"0");
            }
            Slider(a,b+168,"제동력   J  K","m/s²",ref profile.brake,7,52,1,"0");
        }
        else
        {
            Slider(a,b,"회전 속도   -  =","°/s",ref profile.turn,180,1080,10,"0");
            Slider(a,b+56,"공중 제어   [  ]","",ref profile.air,0,1,.05f,"0%");
            Slider(a,b+112,"카메라 거리   U  I","m",ref _distance,3.2f,8.4f,.1f,"0.0");
            Slider(a,b+168,"수직 시야각   J  K","°",ref _fov,43,76,1,"0");
        }
        if(!_equal)Slider(a,y+437,"기본 벽타기 높이","m",ref profile.wall,1.5f,3.8f,.05f,"0.00");
        else Text(a,y+428,258,34,"벽타기 2.55 m   ·   Z로 개별 설정",14,Mint,true);
        if(Button(x+18,y+510,103,35,"기본값 복원",false,Light,14))Defaults();
        if(Button(x+129,y+510,149,35,"P   "+(_who==0?"까치":"호랑이")+"에게 복사",false,Light,14))Copy();
    }
    static readonly Color PaleBlue=new Color(.689f,.85f,.93f);
    void OnGUI()
    {
        PresentScene();ZoomEvent();
        if(_hide || Selected==null)return;
        if(_type==null)
        {
            _type=new GUIStyle(GUI.skin.label){padding=new RectOffset(0,0,0,0),wordWrap=false};
            _type.font=Font.CreateDynamicFontFromOSFont(new[]{"Apple SD Gothic Neo","AppleSDGothicNeo-Regular","Arial Unicode MS","Arial"},20);
        }
        _uiScale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        if(_hill){HillOverlay();return;}
        if(_drill==0&&!_map&&!_settings&&!_lobby&&!_linked&&!_ended){TailorHud();ImpactHud();return;}
        if(!_map)DisplayStats();
        if(EyeView&&!_settings&&!_lobby&&!_ended){
            Panel(W/2-3,H/2-3,6,6,Navy,3);
            Panel(W/2-2,H/2-2,4,4,Light,2);
        }
        if(_lobby||_linked){DuelPanel();ImpactHud();return;}
        if(_chase&&!_settings&&!_map)CaptureHud355();
        if(EscapeDrill){EscapeHud();return;}
        if(_drill>=0){TrialHud351();ImpactHud();return;}
        SliceHud();ZoomHint();ImpactHud();
        if(!_settings&&!_map&&(!_chase||!_started||_over)&&Button(W-318,388,300,36,"F1    3.5.6  코스 기록 · 집중 추격",false,Mint,15)){Start351(0,_who);return;}
        if(_chase&&!_map&&!_settings)
            Text(35,InYardChase?264:186,245,34,"이탈  "+_breaks+"회    "+_blind.ToString("F2")+" 초",16,Light,true);
        if(!_settings&&!_map&&(!_chase||!_started||_over)&&Button(W-317,18,135,40,"N   친구와 1대1",false,Mint,15))Lobby();
    }
}
