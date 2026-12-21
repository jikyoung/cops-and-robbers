using UnityEngine;
using UnityEngine.Rendering;

// Plan origin at (38,30); +Z is the uphill side. All dimensions below in metres.
sealed partial class TailorStreet {
    const int Rust=0xAB543A, Lintel=0xDFC3A1, Loom=0x253F45, Honey=0xFAA140, Blue37=0x3D638A, Iron=0x974221;
    // Generate contact candidates with the built geometry. Invisible boundaries,
    // decorative fences and poles use Bound directly and stay out of this set.
    public readonly System.Collections.Generic.HashSet<Collider> Edges373=new System.Collections.Generic.HashSet<Collider>();
    void Block(string n,float x0,float x1,float z0,float z1,float foot,float head,int col){
        if(head<=foot||x1<=x0||z1<=z0)return;
        Edges373.Add(Mass(n,(x0+x1)/2,(z0+z1)/2,x1-x0,z1-z0,foot,head,col));
    }
    void Floor37(string n,float x0,float x1,float z0,float z1,float top,int col,float thick=.20f){
        var o=Mass(n,(x0+x1)/2,(z0+z1)/2,x1-x0,z1-z0,top-thick,top,col);
        thin36.Add(o);Edges373.Add(o);
    }
    void Fence(Vector3 a,Vector3 b,int tint=Iron,float h=.82f){
        Rail36(a,b,tint,h);
        Line(a+h*Y,b+h*Y,.058f,Metal|Honey,6);
    }
    public readonly System.Collections.Generic.HashSet<Collider> StoneTreads=new System.Collections.Generic.HashSet<Collider>();
    void Stair(float x,float z,float bottom,float yaw,float width,float length,int n,bool solid=false,int rails=0,int tint=0){
        Frame(x,bottom,z,yaw);
        float stride=length/n;
        for(int i=0;i<n;i++){
            float h=.2f*(i+1),a=i*stride;
            var tread=Mass("계단",0,a+stride*.5f,width,stride,solid?-bottom-.18f:h-.22f,h,tint!=0?tint:solid?Stone36|0xCAB296:0x626563);
            if(solid)StoneTreads.Add(tread);
            B(0,h-.063f,a-.008f,width,.06f,.024f,i%6==0?Honey:Lintel);
        }
        for(int s=-1;s<=1;s+=2){
            var a=V((width*.5f-.068f)*s,.12f,.035f);var b=a+V(0,n*.2f-.112f,length-.07f);
            if(!solid)Line(a-Y*.21f,b-Y*.21f,.115f,Loom,6);
            if(rails==2||rails==s)Fence(a,b);
        }
        Frame();
    }
    void Landing37(float x0,float x1,float z0,float z1,float y,int col=0){
        Floor37("발판",x0,x1,z0,z1,y,col==0?Grain|0xBE8654:col);
        float w=x1-x0,d=z1-z0;
        if(col==0)for(float a=x0+.21f;a<x1;a+=.245f)
            Inlay(a,y+.007f,(z0+z1)/2,.014f,d,Copper);
    }
    void ShortSpan(float left,float right,float z,float y,float width){
        Landing37(left,right,z-width*.5f,z+width*.5f,y);
        for(int s=-1;s<=1;s+=2){
            var p=V(left,y,z+s*(width*.5f-.07f));var q=V(right,y,p.z);
            Fence(p,q,0xBA4819,.94f);
            B((right+left)/2,y-.213f,p.z,right-left,.36f,.147f,Iron);
            Line(p-Y*.73f,q-Y*.73f,.071f,Iron);
            int n=Mathf.CeilToInt((right-left)/1.34f);
            for(int i=0;i<n;i++){
                var a=Vector3.Lerp(p,q,(float)i/n)-Y*.33f;var b=Vector3.Lerp(p,q,(i+1f)/n)-Y*.33f;
                Line(a,(a+b)/2-Y*.4f,.046f,Persimmon);
                Line((a+b)/2-Y*.4f,b,.046f,Persimmon);
            }
        }
    }
    void Set37(){
        group.name="창신동 봉제골 3.7.3";
        var sun=RenderSettings.sun;
        if(sun){
            sun.transform.rotation=Quaternion.LookRotation(V(6,-10,5));
            sun.color=new Color(1,.879f,.71f);sun.intensity=1.16f;
            sun.shadowStrength=.83f;sun.shadowBias=.022f;sun.shadowNormalBias=.19f;
        }
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.7f,.77f,.91f);
        RenderSettings.ambientEquatorColor=new Color(.557f,.599f,.738f);
        RenderSettings.ambientGroundColor=new Color(.67f,.51f,.44f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogColor=new Color(.945f,.798f,.70f);
        RenderSettings.fogStartDistance=19;RenderSettings.fogEndDistance=102;
        QualitySettings.shadowDistance=42;
        QualitySettings.shadows=ShadowQuality.All;
    }
    public void BuildQuarter(){
        Set37();Frame();
        Block("시장 골목",-38,38,-30,30,-1,0,Road36|0xB59583);
        // Leave a continuous return path under the dye-shop bridge.
        Block("윗골목",-38,18,14,30,-.5f,4.8f,Stone36|0xAB8A70);
        Block("윗골목",18,30.24f,15.56f,30,-.5f,4.8f,Stone36|0xAB8A70);
        Block("윗골목",30.24f,38,14,30,-.5f,4.8f,Stone36|0xAB8A70);
        Block("전망대 마당",-38,3,19,30,4.8f,7.2f,Stone36|0xB18B73);
        Block("전망대 마당",7,38,19,30,4.8f,7.2f,Stone36|0xB18B73);
        Block("전망대 마당",3,7,19,30,4.8f,7.2f,Stone36|0xBE9B78);
        Stair(5,14.55f,4.8f,0,4,4.45f,12,true,2);
        Stair(15,4,0,0,3,10,24,true);
        Stair(-19.2f,3,0,0,3,11,24,true);
        Stair(-32,2,0,0,3.7f,12,24,true,1);
        Stair(32,1,0,0,3.4f,13,24,true,-1);
        for(int s=-1;s<=1;s+=2){
            // Interrupt the riser with a second, walkable approach on the house side.
            Stair(14*s,14.2f,4.8f,0,3.2f,4.8f,12,true,1);
        }
        Frame();Flush("비탈과 가로");
        Workshop37();Flush("청실봉제");
        Dye37();Flush("쪽빛 염색");
        Tower37();Flush("실타래 전망대");
        West37();Flush("감나무길");
        East37();Flush("계단 주택");
        Market37();Flush("남문시장");
        Touch37();Beyond37();Frame();Flush("창신동 언덕");
        if(type)type.mainTexture=font.material.mainTexture;
        Physics.SyncTransforms();
    }
}
