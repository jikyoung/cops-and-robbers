using UnityEngine;
using System.Collections.Generic;
sealed partial class TailorStreet {
    static Vector3 Spiral(float angle,float r,float y){
        float t=angle*Mathf.Deg2Rad;
        return V(4-r*Mathf.Sin(t),y,24.6f-r*Mathf.Cos(t));
    }
    // Separate smooth support under the treads. Each strand is a closed sloping ribbon,
    // so running underneath the same XY footprint never touches the floor above it.
    void Tower37(){
        Frame();
        const int orange=0xEB611D,pumpkin=0xFF8D21;
        var center=V(4,7.2f,24.6f);
        Line(center+Y*8.08f,center+Y*8.4f,3.98f,orange,56);
        Line(center+Y*8.404f,center+Y*8.419f,3.83f,Stone36|0xE8BB8C,56);
        Line(center+Y*7.88f,center+Y*8.08f,3.66f,Loom,48);
        for(int i=0;i<36;i++){
            float a=i*10;
            var bot=Spiral(a,3.38f,7.2f);
            Line(bot+Y*((i%9==1||i%9==2||i%9==7||i%9==8)?2.82f:0),bot+Y*8.21f,i%3==0?.19f:.105f,i%3==0?orange:pumpkin,8);
            if(i%3==0)Bound("주황 기둥",bot.x,11.28f,bot.z,.4f,8.16f,.4f);
            else if(i%9!=1&&i%9!=2&&i%9!=8&&i%9!=7){
                Bound("격자",bot.x,11.28f,bot.z,.21f,8.16f,.21f);
            }

        }
        for(int j=0;j<3;j++){
            float y=10.02f+j*2.54f;
            Line(V(4,y,24.6f),V(4,y+.17f,24.6f),3.65f,orange,48);
            Line(V(4,y+.18f,24.6f),V(4,y+.26f,24.6f),3.54f,Honey,48);
        }
        Line(center,center+Y*8,.83f,0xAC3917,24);
        Bound("기둥",4,11.26f,24.6f,1.48f,8.12f,1.48f);
        var vv=new List<Vector3>();var tt=new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            int k=vv.Count;vv.Add(a);vv.Add(b);vv.Add(c);vv.Add(d);
            tt.Add(k);tt.Add(k+1);tt.Add(k+2);tt.Add(k);tt.Add(k+2);tt.Add(k+3);
        }
        void Solid(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float thick){
            if(Vector3.Cross(b-a,c-a).y<0){var f=b;b=d;d=f;}
            var p=Y*thick;Quad(a,b,c,d);Quad(d-p,c-p,b-p,a-p);
            Quad(a,a-p,b-p,b);Quad(b,b-p,c-p,c);Quad(c,c-p,d-p,d);Quad(d,d-p,a-p,a);
        }
        void Railing(float a,float b,float h,float j,float r,int shade){
            var x=Spiral(a,r,h);var z=Spiral(b,r,j);
            Line(x-Y*.04f,x+Y*.88f,.043f,shade,6);
            Line(z,z+Y*.88f,.04f,shade,6);
            Line(x+Y*.46f,z+Y*.46f,.03f,shade,5);
            Line(x+Y*.88f,z+Y*.88f,.055f,Honey,7);
            var m=(x+z)*.5f+Y*.42f;
            var o=Bound("전망대 난간",m.x,m.y,m.z,.09f,.86f,Vector3.Distance(x,z)+.016f);
            o.transform.rotation=Quaternion.LookRotation(z-x);
        }
        // Ring top and drum with a pass-through at street level.
        for(int j=0;j<48;j++){
            float a=j*7.5f,b=a+7.5f;
            var p=Spiral(a,3.99f,15.6f);var q=Spiral(b,3.99f,15.6f);
            var v=V(4,15.6f,24.6f);
            Solid(p,q,(v+q)*.5f,v,.49f);
            if((a<210||a>=270)&&(a<337&&a>=15))Railing(a,b,15.6f,15.6f,3.88f,Iron);
        }
        void Sector(float start,float end,float y0,float y1,int count){
            for(int j=0;j<count;j++){
                float a=Mathf.Lerp(start,end,j/(float)count),b=Mathf.Lerp(start,end,(j+1f)/count);
                float h=Mathf.Lerp(y0,y1,j/(float)count),k=Mathf.Lerp(y0,y1,(j+1f)/count);
                Solid(Spiral(a,3.77f,h),Spiral(a,6.19f,h),Spiral(b,6.19f,k),Spiral(b,3.77f,k),.188f);
                Vector3 x=Spiral(a,3.77f,k),z=Spiral(a,6.19f,k),u=Spiral(b,6.19f,k),v=Spiral(b,3.77f,k);
                Q(x,z,u,v,j%3==0?0xCF9671:0xF2BB82);Q(x,v,u,z,Iron);
                Q(x,x-Y*(k-h+.05f),z-Y*(k-h+.05f),z,orange);
                Q(z,u,u-Y*.245f,z-Y*.245f,Iron);Q(z,z-Y*.245f,u-Y*.245f,u,orange);
                Line(z-Y*.21f,u-Y*.21f,.052f,Iron);
                Line(x+Y*.011f,z+Y*.011f,.025f,Gold,5);
                if(a<77.99f||a>=101.99f)Railing(a,b,h,k,6.16f,orange);
                if(a<341.99f&&a>=.01f)Railing(a,b,h,k,3.79f,Iron);
            }
        }
        Sector(0,78,7.2f,9.4f,11);Sector(78,102,9.4f,9.4f,4);
        Sector(102,260,9.4f,12.8f,22);Sector(260,342,12.8f,15.6f,15);
        Sector(342,376,15.6f,15.6f,6);
        Mesh mesh=new Mesh{name="나선 계단 바닥"};mesh.SetVertices(vv);mesh.SetTriangles(tt,0);mesh.RecalculateBounds();
        var ramp=new GameObject("전망대 나선");ramp.transform.SetParent(group.transform,false);
        ramp.layer=8;ramp.AddComponent<MeshCollider>().sharedMesh=mesh;
        Landing37(-5.1f,-1.95f,23.35f,25.85f,9.4f);
        for(int s=-1;s<2;s+=2)Fence(V(-5.06f,9.4f,24.6f+1.2f*s),V(-2.08f,9.4f,24.6f+1.2f*s),orange);
        // The stair is already above a runner's head where the east footbridge begins.
        Landing37(5.75f,10.7f,25.65f,28.15f,15.6f);
        Fence(V(6.01f,15.6f,28.1f),V(10.69f,15.6f,28.1f),Iron);
        Fence(V(8,15.6f,25.72f),V(10.69f,15.6f,25.72f),Iron);
        ShortSpan(10.7f,21,26.9f,15.6f,2.5f);
        Chevron(4.3f,7.2f,19.58f,-90,Light);Chevron(6.05f,15.63f,26.75f,90,Light);
        for(int a=30;a<340;a+=57){
            float y=a<78?7.2f+2.2f*a/78:a<102?9.4f:a<260?9.4f+(a-102)*3.4f/158:12.8f+(a-260)*2.8f/82;
            var p=Spiral(a,5,y);
            Line(p-Y*.27f,Spiral(a,3.38f,y-1.31f),.095f,Iron,6);
        }
        B(4,9.54f,21.13f,3.2f,.59f,.11f,Loom);Text("산 마 루    전 망 대",4,9.54f,21.05f,.29f,Light);
    }
}
