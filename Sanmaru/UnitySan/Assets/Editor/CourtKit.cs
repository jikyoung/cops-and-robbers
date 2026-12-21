using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Metre-scale static training yard, front facing +Z. Only the solids receive colliders.
public partial class CourtKit
{
    public readonly GameObject Root=new GameObject("산마루 재봉골");
    readonly List<Vector3> _pos=new List<Vector3>();
    readonly List<Vector3> _normals=new List<Vector3>();
    readonly List<Color32> _paint=new List<Color32>();
    readonly List<int> _tris=new List<int>();
    readonly System.Random _rng=new System.Random(68);
    const int Chalk=0xFFF6DC,Green=0x1B847E,Sea=0x2FA99A,Deep=0x19445B,Ink=0x183342,Stone=0xDFCDB0,
        Sun=0xFFB834,Clay=0xD56444,Dark=0x4F595F,Track=0xCC6148,Pale=0x9AD8BC;
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Color32 C(int hex)
    {
        var srgb=new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255);
        return ((Color)srgb).linear;
    }
    float R(float a,float b)=>Mathf.Lerp(a,b,(float)_rng.NextDouble());
    void Face(Vector3 p,Vector3 a,Vector3 b,int color)
    {
        int k=_pos.Count;
        _pos.Add(p-a-b);_pos.Add(p+a-b);_pos.Add(p+a+b);_pos.Add(p-a+b);
        var normal=Vector3.Cross(a,b).normalized;
        Color32 col=C(color);col.a=(byte)(color>>24 & 255);
        for(int i=0;i<4;i++){_normals.Add(normal);_paint.Add(col);}
        _tris.Add(k);_tris.Add(k+1);_tris.Add(k+2);_tris.Add(k);_tris.Add(k+2);_tris.Add(k+3);
    }
    void Solid(string name,Vector3 center,Vector3 size)
    {
        var go=new GameObject(name);go.transform.parent=Root.transform;
        go.layer=8;go.transform.position=center;go.AddComponent<BoxCollider>().size=size;
    }
    void Box(float x,float y,float z,float width,float height,float depth,int col,string solid=null)
    {
        Vector3 c=V(x,y+height*.5f,z),a=Vector3.right*width*.5f,b=Vector3.up*height*.5f,d=Vector3.forward*depth*.5f;
        Face(c+d,a,b,col);Face(c-d,-a,b,col);Face(c+b,a,-d,col);Face(c-b,a,d,col);Face(c+a,-d,b,col);Face(c-a,d,b,col);
        if(solid!=null)Solid(solid,c,V(width,height,depth));
    }
    void Stripe(float x,float z,float width,float depth,int col,float y=.009f)
        => Face(V(x,y,z),V(width*.5f,0,0),V(0,0,-depth*.5f),col);
    void Diagonal(float x,float z,float dx,float dz,float w,int col,float y=.012f)
        => Face(V(x,y,z),V(dx,0,dz)*.5f,V(dz,0,-dx).normalized*(w*.5f),col);
    void Triangle(Vector3 a,Vector3 b,Vector3 c,int color)
    {
        var n=Vector3.Cross(b-a,c-a).normalized;
        int k=_pos.Count;_pos.Add(a);_pos.Add(b);_pos.Add(c);
        var col=C(color);
        for(int i=0;i<3;i++){_normals.Add(n);_paint.Add(col);_tris.Add(k+i);}
    }
    void Bush(float x,float y,float z,float w,float h,float d,int color)
    {
        int n=9;float off=R(0,3);
        Vector3 Point(int i,int j){
            float a=2*Mathf.PI*i/n+off+j*.19f,b=-1.57f+j*.628f;
            return V(x+Mathf.Cos(b)*Mathf.Cos(a)*w,y+Mathf.Sin(b)*h,z+Mathf.Cos(b)*Mathf.Sin(a)*d);
        }
        for(int i=0;i<n;i++) for(int j=0;j<5;j++)
        {
            Vector3 a=Point(i,j),b=Point(i,j+1),c=Point(i+1,j+1),e=Point(i+1,j);
            Triangle(a,b,c,color);Triangle(a,c,e,color);
        }
    }
    void Rail(float x0,float z0,float x1,float z1,float y,bool collide)
    {
        float dx=x1-x0,dz=z1-z0,len=Mathf.Abs(dx+dz);
        int count=Mathf.CeilToInt(len/1.9f);
        for(int i=0;i<=count;i++)
            Box(x0+dx*i/count,y,z0+dz*i/count,.081f,.98f,.081f,Deep);
        for(int i=0;i<3;i++)
            Box(x0+dx*.5f,y+.25f+.34f*i,z0+dz*.5f,Mathf.Abs(dx)+.092f,.061f,Mathf.Abs(dz)+.092f,i==2?Green:Deep);
        if(collide)Solid("Railing",V(x0+dx*.5f,y+.49f,z0+dz*.5f),V(Mathf.Abs(dx)+.081f,.98f,Mathf.Abs(dz)+.081f));
    }
    public Mesh Create(bool lane=false)
    {
        if(lane)RunLine();else{Course();Architecture();Garden();SewingYard();}
        Mesh mesh=new Mesh{name="Sanmaru",indexFormat=IndexFormat.UInt32};
        mesh.SetVertices(_pos);mesh.SetNormals(_normals);mesh.SetColors(_paint);mesh.SetTriangles(_tris,0); mesh.RecalculateBounds();
        Debug.Log("Park mesh "+_tris.Count/3+" triangles. Solids: "+Root.transform.childCount);
        return mesh;
    }
}
