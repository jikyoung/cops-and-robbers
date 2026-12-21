using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Static surface trim on the existing tailor's yard. All pieces share the court material.
// Local axes: +X along shop front, +Y up, -Z out of the wall.
sealed partial class TailorStreet {
    const int Ink=0x233340,Deep=0x163E49,Ocean=0x166A70,Teal=0x239890,Light=0xFAE9C2,
        Red=0xBB4636,Persimmon=0xFA6B2A,Gold=0xFFB949,Wood=0xA56640,Copper=0x99563F,
        Sage=0x66855B,Sky=0x72B8BF,Cloud=0xE2D3BB,Black=0x192432,Olive=0x7B994A;
    const int Grain=3<<24,Metal=4<<24,Glass=5<<24,Enamel=6<<24,Cloth=7<<24;
    static readonly int[] Dyes={0x2A9992,0xE3684C,0xEBB45A,0xF5D8AB,0x357084,0x9F3C45,0x7BA9A0};
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    readonly List<Vector3> vertices=new List<Vector3>(), normals=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<int> indices=new List<int>();
    readonly GameObject group=new GameObject("청실홍실 · 산마루 원단길");
    readonly System.Random rng=new System.Random(356);
    readonly Material material,type;
    readonly Font font;
    float Rand(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
    Vector3 origin;
    Quaternion rot=Quaternion.identity;
    void Frame(float x=0,float y=0,float z=0,float angle=0){
        origin=V(x,y,z);rot=Quaternion.Euler(0,angle,0);
    }
    public TailorStreet(Material mat,Material letters){
        material=mat;
        font=Font.CreateDynamicFontFromOSFont(new[]{"Apple SD Gothic Neo","AppleSDGothicNeo-Bold","Arial Unicode MS"},96);
        if(font&&letters)type=new Material(letters){mainTexture=font.material.mainTexture};
    }
    Color32 Tint(int c){
        Color32 t=((Color)new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255)).linear;
        t.a=(byte)(c>>24);return t;
    }
    void Text(string words,float x,float y,float z,float size,int color,bool bold=true){
        if(!type)return;
        var go=new GameObject(words);go.transform.parent=group.transform;
        go.transform.SetPositionAndRotation(origin+rot*V(x,y,z),rot);
        var tm=go.AddComponent<TextMesh>();tm.font=font;tm.fontSize=96;tm.characterSize=size*10/96;
        tm.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;
        var c=Tint(color);c.a=255;tm.color=c;tm.text=words;
        var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=type;r.shadowCastingMode=ShadowCastingMode.Off;
    }
    void Q(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int dye,bool tri=false){
        int k=vertices.Count;
        var n=rot*Vector3.Cross(b-a,c-a).normalized;var t=Tint(dye);
        void Add(Vector3 v){vertices.Add(origin+rot*v);normals.Add(n);colors.Add(t);}
        Add(a);Add(b);Add(c);indices.Add(k);indices.Add(k+1);indices.Add(k+2);
        if(tri)return;
        Add(d);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
    }
    void Plane(Vector3 p,Vector3 a,Vector3 b,int c)=>Q(p-a-b,p+a-b,p+a+b,p-a+b,c);
    void B(float x,float y,float z,float w,float h,float d,int c){
        var p=V(x,y,z);var a=X*w*.5f;var b=Y*h*.5f;var t=Z*d*.5f;
        Plane(p-t,-a,b,c);Plane(p+t,a,b,c);
        Plane(p+b,a,-t,c);Plane(p-b,a,t,c);
        Plane(p+a,-t,b,c);Plane(p-a,t,b,c);
    }
    void Face(float x,float y,float z,float w,float h,int c)=>Plane(V(x,y,z),-X*(w*.5f),Y*(h*.5f),c);
    void Line(Vector3 a,Vector3 b,float r,int c,int n=7,bool cap=true){
        Vector3 f=(b-a).normalized;
        var e=Vector3.Cross(f,Mathf.Abs(f.y)>.91f?X:Y).normalized*r;var v=Vector3.Cross(f,e);var last=e;
        for(int j=1;j<=n;j++){
            float h=6.283185f*j/n;
            var d=e*Mathf.Cos(h)+v*Mathf.Sin(h);
            Q(a+last,a+d,b+d,b+last,c);
            if(cap){Q(b,b+last,b+d,b,c,true);Q(a,a+d,a+last,a,c,true);}
            last=d;
        }
    }
    void Disk(float x,float y,float z,float w,float h,int c,float angle=0,int n=28){
        var p=V(x,y,z);var q=Quaternion.Euler(0,0,angle);var a=q*X*w;var b=q*Y*h;
        Vector3 last=a;
        for(int j=1;j<=n;j++){
            float k=6.283185f*j/n;var t=a*Mathf.Cos(k)-b*Mathf.Sin(k);
            Q(p,p+last,p+t,p,c,true);last=t;
        }
    }
    void Cable(Vector3 a,Vector3 b,float sag,float r,int c,bool flags=false){
        Vector3 P(float t)=>Vector3.Lerp(a,b,t)-Y*(4*t*(1-t)*sag);
        for(int i=0;i<20;i++){
            var p=P(i/20f);var q=P((i+1)/20f);
            Line(p,q,r,c,5,false);
            if(!flags||i<2||i>17||i%2==0)continue;
            var t=(q-p).normalized*.16f;
            var hook=(p+q)*.5f;
            var v=hook-Y*Rand(.34f,.53f)+V(.07f,0,.05f);
            var dye=Dyes[(i/2)%7]|Cloth;
            Q(hook-t,hook+t,v,hook,dye,true);Q(hook+t,hook-t,v,hook,dye,true);
            Line(hook-t,hook+t,.014f,Light,4,false);
        }
    }
    void Flush(string name){
        if(vertices.Count==0)return;
        var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
        m.SetVertices(vertices);m.SetNormals(normals);m.SetColors(colors);m.SetTriangles(indices,0);m.RecalculateBounds();
        Debug.Log("STITCH "+name+" triangles="+indices.Count/3);
        m.UploadMeshData(true);
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.parent=group.transform;
        go.GetComponent<MeshFilter>().sharedMesh=m;go.GetComponent<MeshRenderer>().sharedMaterial=material;
        vertices.Clear();indices.Clear();normals.Clear();colors.Clear();
    }
    public void Build(){
        var sun=RenderSettings.sun;
        if(sun){
            sun.transform.rotation=Quaternion.LookRotation(V(7,-10,10));
            sun.intensity=1.22f;sun.color=new Color(1,.913f,.78f);
            sun.shadowStrength=.84f;sun.shadowBias=.018f;sun.shadowNormalBias=.18f;
        }
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.63f,.716f,.83f);
        RenderSettings.ambientEquatorColor=new Color(.55f,.578f,.687f);
        RenderSettings.ambientGroundColor=new Color(.61f,.51f,.45f);
        RenderSettings.fogColor=new Color(.99f,.795f,.61f);
        RenderSettings.fogStartDistance=22;RenderSettings.fogEndDistance=104;
        QualitySettings.shadowDistance=31;
        QualitySettings.shadows=ShadowQuality.All;
        Workbench();FabricCart();DyeHouse();Finish();Flush("원단길 · 재단대와 가게");
        East();South();Flush("붉은 벽돌 연립");
        Wires();Paving();Flush("배선과 포장");
        if(type)type.mainTexture=font.material.mainTexture;
    }
}
