using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// All units are metres. X east, Z uphill; walkable levels 0, 5.6, 9.6.
// Collision is built alongside the vertex-colour meshes, never from their tiny details.
sealed partial class TailorStreet {
    const int Brick36=1<<24, Stone36=8<<24, Roof36=9<<24, Road36=10<<24;
    const int Slate=0x354451, Jade=0x65B29C, Tile=0xE5CDAA, Edge=0xFFC151;
    readonly List<Collider> thin36=new List<Collider>();
    public Collider[] Ledges => thin36.ToArray();
    public GameObject Village => group;
    BoxCollider Bound(string name,float x,float y,float z,float w,float h,float d,float bank=0){
        var o=new GameObject(name);o.layer=8;
        o.transform.SetParent(group.transform,false);
        o.transform.SetPositionAndRotation(origin+rot*V(x,y,z),rot*Quaternion.Euler(0,0,bank));
        var box=o.AddComponent<BoxCollider>();box.size=V(w,h,d);return box;
    }
    BoxCollider Mass(string name,float x,float z,float w,float d,float low,float top,int tint){
        B(x,(low+top)/2,z,w,top-low,d,tint);
        return Bound(name,x,(low+top)/2,z,w,top-low,d);
    }
    void Inlay(float x,float y,float z,float w,float d,int c){
        Plane(V(x,y,z),X*(w/2),-Z*(d/2),c);
    }
    void Chevron(float x,float y,float z,float yaw,int c){
        var r=Quaternion.Euler(0,yaw,0);
        var p=V(x,y+.017f,z);
        for(int i=-1;i<=1;i+=2){
            var d=r*V(.42f*i,0,-.26f);
            Plane(p+d*.5f,d*.5f,Vector3.Cross(Y,d).normalized*.061f,c|Enamel);
        }
    }
    void Steps(float x,float z,float w,float length,int n,float low=0){
        float d=length/n;
        for(int j=0;j<n;j++){
            float y=low+(j+1)*.20f, p=z+(j+.5f)*d;
            Mass("돌계단",x,p,w,d,-.24f,y,Stone36|(j%6==0?0xD7B797:0xCAB195));
            B(x,y-.036f,p-d*.5f-.014f,w,.072f,.021f,j%6==0?Edge:0xFDEBCB);
            for(int i=-1;i<=1;i+=2)Inlay(x+i*(w*.5f-.24f),y+.01f,p,.095f,d,Edge);
        }
    }
    void Rail36(Vector3 a,Vector3 b,int c,float height=.83f){
        int n=Mathf.CeilToInt(Vector3.Distance(a,b)/1.5f);
        for(int j=0;j<=n;j++){
            var p=Vector3.Lerp(a,b,(float)j/n);
            Line(p,p+Y*height,.041f,c,6);
        }
        Line(a+Y*height,b+Y*height,.053f,c,7);
        Line(a+Y*height*.54f,b+Y*height*.54f,.024f,c,5);
        var center=(a+b)*.5f+Y*height*.5f;
        var o=Bound("난간",center.x,center.y,center.z,.105f,height,(b-a).magnitude);
        o.transform.rotation=rot*Quaternion.LookRotation(b-a);
    }
    public void BuildHill(){
        group.name="산마루 3.6 · 감나무 고개";
        var sun=RenderSettings.sun;
        if(sun){
            sun.transform.rotation=Quaternion.LookRotation(V(7,-10,5));
            sun.color=new Color(1,.898f,.734f);sun.intensity=1.15f;
            sun.shadowStrength=.84f;sun.shadowBias=.018f;sun.shadowNormalBias=.18f;
        }
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.65f,.72f,.84f);
        RenderSettings.ambientEquatorColor=new Color(.539f,.56f,.662f);
        RenderSettings.ambientGroundColor=new Color(.68f,.53f,.46f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogColor=new Color(.99f,.819f,.668f);
        RenderSettings.fogStartDistance=24;RenderSettings.fogEndDistance=107;
        QualitySettings.shadowDistance=40;
        QualitySettings.shadows=ShadowQuality.All;
        Frame(); Ground36(); Flush("돌담과 순환길");
        Homes36();Flush("달동네");
        Hall36();Flush("초록시장");
        Mill36();Flush("청실공장");
        Court36();Flush("감나무집");
        Peak36();Flush("채석장");
        Valley36();Neighbours36();Flush("창신동 능선");
        ArcadeLink36();Garden36();Flush("시장 육교와 돌담");
        if(type)type.mainTexture=font.material.mainTexture;
        Physics.SyncTransforms();
    }
    void Ground36(){
        Mass("산마루 골목",0,0,64,52,-.56f,0,Road36|0xC19981);
        // Both outside streets climb 48 risers and join a continuous upper lane.
        Mass("산등성이",0,22.5f,64,7,-.34f,9.6f,Stone36|0xB79279);
        Mass("놀이마당",0,17.5f,50,3,-.34f,9.6f,Stone36|0xB79279);
        Inlay(0,9.608f,18.84f,27,5.55f,Roof36|0x4D9E91);
        for(int s=-1;s<=1;s+=2){
            float x=s*28.5f;
            Steps(x,4,7,15,48);
            Rail36(V(s*31.34f,.23f,4),V(s*31.34f,9.61f,19),Persimmon);
            // Intermediate terraces, stair to the square and narrow wall-kick throat.
            Steps(s*12.5f,-5,5,10,28);
            Mass("감나무 곁길",s*12.5f,7,5,4,-.13f,5.6f,Stone36|0xCBA37F);
            Mass("상부 석축",s*16.25f,12.5f,2.5f,7,-.13f,9.6f,Stone36|0xB89376);
            Steps(s*7.75f,9,4.5f,7,20,5.6f);
            Mass("놀이터 옆 단",s*12.5f,12.5f,5,7,-.13f,9.6f,Stone36|0xB89376);
            float high=s<0?8.56f:9.6f;
            Mass("맞은벽",s*3.39f,12.5f,4.22f,7,-.18f,high,Stone36|0xD0AC87);
            Inlay(s*3.39f,high+.008f,12.5f,4.2f,6.99f,Roof36|0x42988B);
            B(s*1.27f,high-.074f,12.5f,.03f,.15f,7,Edge);
            Inlay(s*30.65f,.011f,-9,.135f,26,Edge);
            Inlay(s*30.65f,9.616f,21,.135f,4,Edge);
            for(int j=0;j<4;j++){
                Chevron(x,0,-17+6*j,s>0?0:180,0xFCFBDB);
                Chevron(s*(3+7*j),0,-21,90,0xFCFBDB);
                Chevron(s*(3+7*j),9.6f,22.32f,-90,Light);
            }
        }
        Inlay(0,.011f,-22.05f,61.45f,.15f,Edge);
        Inlay(0,9.614f,23,61.45f,.15f,Edge);
        Mass("한옥 마당",0,1,20,16,-.23f,5.6f,Stone36|0xCCA681);
        Inlay(0,5.61f,1,20,16,Road36|0xD9BEA0);
        Mass("바위 협로",0,12.5f,2.56f,7,-.25f,5.6f,Stone36|0xAB977F);
        // Back of slot is climbable after taking the first short step.
        Mass("디딤석",0,14.55f,2.54f,2.90f,5.6f,6.68f,Roof36|0x619C92);
        Inlay(0,5.618f,7.55f,2.35f,.14f,Edge); Chevron(0,5.61f,8.56f,0,Light);
        for(int i=-1;i<=1;i+=2){
            // Side splits let a runner rejoin the ground without retracing the high road.
            for(int j=0;j<4;j++){
                float z=-12+j*6;Inlay(i*28.5f,.009f,z,3,.042f,0xB39779);
            }
        }
    }
}
