using UnityEngine;
sealed partial class TailorStreet {
    // Distant houses around the playable lots. No decoration here is relied on for collision.
    void Border37(float h,int k,float w,float d){
        int[] colors={0xE5B977,Brick36|0xBD6753,0x90AC9C,0xD8AF92,Brick36|0x9C5C50};
        B(0,h*.5f-3.5f,0,w,h+7,d,colors[k%5]); B(0,h-.07f,0,w+.18f,.19f,d+.24f,0xDBBC96);
        for(int j=-1;j<=1;j++){
            float u=j*w*.31f;
            for(int i=0;i<2;i++){
                float y=h-1.42f-i*2.85f;
                Face(u,y,-d/2-.02f,1.45f,1.32f,Ink);
                Face(u,y,-d/2-.04f,1.37f,1.24f,Glass|0x43677C);
                B(u,y,-d/2-.05f,.057f,1.24f,.04f,Slate);
                B(u,y-.67f,-d/2-.11f,1.57f,.12f,.23f,Lintel);
            }
        }
        if(k%5==0||k%5==3){
            B(0,h+.03f,0,w,.052f,d,Roof36|(k%5==3?0x7AAA99:0xAC9078));
            B(0,h+.12f,-d/2,w,.18f,.135f,Light);
            B(.24f*w,h+1.16f,.14f*d,w*.37f,2.3f,d*.49f,colors[(k+2)%5]);
            B(.24f*w,h+2.34f,.14f*d,w*.41f,.154f,d*.55f,k%5==3?Slate:0xA73F32);
            B(.24f*w,h+1.1f,-.11f*d,1.26f,2.26f,.07f,Ocean);
            Line(V(-1.8f,h,1.05f),V(-1.8f,h+1.15f,1.05f),.58f,Light,12);
            Line(V(-1.8f,h+1.15f,1.05f),V(-1.8f,h+1.26f,1.05f),.35f,Loom,12);
            for(int m=0;m<6;m++)Orb(V(w*.37f-m*.37f,h+.24f,-d*.42f),V(.23f,.31f,.23f),m%3==0?Red:Olive,4);
            return;
        }
        int mat=k%7==0?0x8A4F3A:k%7==5?0x5A7576:k%7==6?0x544C46:0x3D414C;
        float rise=Rand(1,1.83f);
        for(int s=-1;s<=1;s+=2){
            Vector3 a=V(-w*.5f-.24f,h+.04f,s*(d*.5f+.27f)), b=a+X*(w+.48f);
            Vector3 c=V(-w*.5f+.32f,h+rise,0), e=V(w*.5f-.32f,h+rise,0);
            if(s>0)Q(a,b,e,c,mat);else Q(a,c,e,b,mat);
            Q(a,c,V(a.x,h,0),a,Slate,true);Q(a,V(a.x,h,0),c,a,Slate,true);
            Q(b,e,V(b.x,h,0),b,Slate,true);Q(b,V(b.x,h,0),e,b,Slate,true);
            for(float f=0;f<1;f+=.20f/w){
                var u=Vector3.Lerp(a,b,f);var v=Vector3.Lerp(c,e,f);
                Line(u+Y*.044f,v+Y*.038f,.055f,Rand(0,1)>.6f?0x786455:mat,4,false);
            }
            for(int j=1;j<9;j++)Line(Vector3.Lerp(a,c,.11f*j)+Y*.052f,Vector3.Lerp(b,e,.11f*j)+Y*.052f,.022f,Ink,4,false);
            Line(a,b,.109f,0x56443E,6);
        }
        Line(V(-w*.52f,h+rise,0),V(w*.52f,h+rise,0),.11f,Slate,7);
        if(k%2==0){B(1.44f,h+rise-.41f,1,.71f,1.68f,.59f,Brick36|0x9F644C);B(1.44f,h+rise+.42f,1,.89f,.16f,.76f,Cloud);}
    }
    void BorderLots37(){
        for(int s=-1;s<=1;s+=2){
            Bound("옆길",37.99f*s,12,0,.18f,30,67);
            for(int j=0;j<10;j++){
                float z=-26.75f+j*6.12f+Rand(-.44f,.44f),y=z<0?0:z*.32f;
                Frame((42.38f+Rand(0,1.25f))*s,0,z,s*90+Rand(-15,15));Border37(y+Rand(3.7f,8.77f),j+5+s,Rand(5.41f,6.62f),7.54f);
                Frame();if((j+s+1)%3!=2)Persimmon36(38.87f*s,y+1.85f,z-.96f,Rand(.63f,1.13f),false);
            }
            Flush("비탈집");
        }
        for(int j=-5;j<=5;j++){
            Frame(j*7.29f+Rand(-.57f,.57f),0,-34.69f+Rand(-1,.25f),180+Rand(-17,17));Border37(Rand(2.03f,4.29f),j+6,Rand(6.7f,7.74f),6.94f);
            Frame();if(j%2==0)Persimmon36(j*7.25f-1.8f,0,-31.91f,Rand(.67f,1.11f),false);
        }
        Flush("시장 외곽");
    }
    void GardenTub(float x,float y,float z,float r){
        var p=V(x,y,z);
        Line(p,p+Y*r*1.25f,r,Grain|0x8D4E35,9);
        Line(p+Y*r,p+Y*r*1.28f,r*1.13f,0xB96542,9);
        Line(p+Y*r*1.28f,p+Y*r*1.32f,r*.87f,0x452D23,9);
        Leaves(p+Y*r*1.81f,r*1.33f,r,r*1.46f,26);
        for(int j=0;j<5;j++)Orb(p+V(Rand(-1,1),Rand(1.9f,2.72f),Rand(-1,1))*r,Vector3.one*r*.36f,j%2==0?Red:Honey,4);
    }
    void ClothCart(float x,float z,float turn,int shade){
        Frame(x,0,z,turn);
        for(int s=-1;s<=1;s+=2)for(int t=-1;t<=1;t+=2){
            var p=V(s*.93f,.17f,t*.52f);
            Line(p,p+Z*.122f,.17f,Ink,9);Line(p-Z*.014f,p+Z*.127f,.091f,Cloud,8);
            B(p.x,.59f,p.z,.1f,.72f,.094f,0x6A4835);
        }
        B(0,.371f,0,2.53f,.14f,1.21f,Wood|Grain);
        for(int j=0;j<3;j++)B(0,.5f+.16f*j,0,2.41f,.145f,1.13f,(j==1?0x976143:0xDCA371)|Grain);
        for(int j=0;j<2;j++)for(int i=0;i<5-j;i++)Roll(-.9f+j*.213f+.445f*i,1.106f+.352f*j,-.613f,.211f,1.21f,Dyes[(i+shade+j)%7]);
        Bound("원단수레",0,.517f,0,2.48f,.96f,1.18f);
        Bound("겹원단",0,1.3f,0,2.04f,.64f,1.16f);
        Frame();
    }
    void Autumn37(float x,float y,float z,float scale){
        Persimmon36(x,y,z,scale,false);
        Bound("골목 나무",x-.23f*scale,y+1.48f*scale,z,.82f*scale,2.96f*scale,.81f*scale);
        for(int i=0;i<82;i++){
            float a=Rand(-2.25f,2.25f)*scale,b=Rand(-2.24f,2.24f)*scale;
            var p=V(x+a,y+.017f,z+b);
            var r=Quaternion.Euler(0,Rand(0,177),0);
            Plane(p,r*X*Rand(.038f,.11f),r*(-Z)*.054f,i%3==0?Honey:0xB05232);
        }
    }
}
