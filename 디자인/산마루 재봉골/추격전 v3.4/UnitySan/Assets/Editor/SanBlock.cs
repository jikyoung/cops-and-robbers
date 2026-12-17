using UnityEngine;

public partial class CourtKit
{
    void Gateway()
    {
        const float x=-9.86f,z=7.05f,r=2.68f,y=3.24f;
        for(int i=-1;i<=1;i+=2){
            float px=x+i*(r+.55f);
            Box(px,.3f,z,1.10f,y-.3f,.98f,Russet,"아치 기둥");
            Box(px,1.07f,z,1.25f,.4f,1.17f,Curb);
            Box(px,y-.18f,z,1.29f,.26f,1.2f,Cream);
            Box(px,2.22f,z-.56f,.24f,.56f,.26f,Iron);
            Box(px,2.28f,z-.621f,.205f,.39f,.23f,0xFDD28B);
        }
        Vector3 P(float a,float rad,float depth)=>V(x+rad*Mathf.Cos(a),y+rad*Mathf.Sin(a),z+depth);
        for(int i=0;i<26;i++){
            float a=i*Mathf.PI/26,b=(i+1)*Mathf.PI/26;
            var p=P(a,r+.02f,0);var q=P(b,r+.02f,0);
            Face((p+q)/2,(q-p)/2,Vector3.back*.48f,Brick);
            Face((p+q)/2,(q-p)/2,Vector3.forward*.48f,Brick);
            for(int j=-1;j<=1;j+=2){
                var l=P(a,r,j*.5f);var h=P(b,r,j*.5f);
                if(j>0)(l,h)=(h,l);
                var hl=V(l.x,6.67f,l.z);var hh=V(h.x,6.67f,h.z);
                Triangle(l,h,hh,Brick);Triangle(l,hh,hl,Brick);
                Triangle(h,l,hl,Brick);Triangle(h,hl,hh,Brick);
                Beam(P(a,r+.02f,j*.539f),P(b,r+.02f,j*.539f),.119f,Cream);
                Beam(P(a,r+.25f,j*.529f),P(b,r+.25f,j*.529f),.29f,i%3==0?0x9F5137:0xAE6041);
            }
        }
        for(int i=-1;i<=1;i+=2){
            Box(x+i*(r+.55f),y,z,1.1f,6.67f-y,1,Brick);
            Beam(V(x,7.7f,z),V(x+i*4.08f,6.55f,z),.18f,Iron);
        }
        Box(x,6.67f,z,8.14f,.17f,1.36f,Cream);
        Box(x,6.02f,z-.57f,3.02f,.58f,.14f,Deep);
        Solid("아치",V(x,6.26f,z),V(5.4f,.83f,.95f));
    }
    void Tower(){
        const int n=48;
        Vector3 P(float a,float r,float y)=>V(-.5f+Mathf.Sin(a)*r,y,60.2f+Mathf.Cos(a)*r);
        for(int i=0;i<n;i++){
            float a=i*2*Mathf.PI/n,b=(i+1)*2*Mathf.PI/n;
            if(i%4==0)Beam(P(a,7.7f,5.91f),P(a,7.15f,10.67f),1.21f,0xB8542A);
            var p=P(a,7.8f,10.25f);var q=P(b,7.8f,10.25f);
            var u=P(a,6.15f,16.76f);var v=P(b,6.15f,16.76f);
            int shade=i%2==0?0xDD7339:0xE57D3D;
            Triangle(p,q,v,shade);Triangle(p,v,u,shade);
            Beam(p,u,.075f,0xAD492B);
            Beam(p,q,.43f,0xC75429);Beam(u,v,.38f,Amber);
            Beam(P(a,6.1f,17.8f),P(b,6.1f,17.8f),.105f,Iron);
            Beam(u,P(a,6.1f,17.8f),.089f,Iron);
            for(int j=0;j<2;j++){
                float t=j==1?.77f:.6f;
                var hole=Vector3.Lerp((p+q)*.5f,(u+v)*.5f,t);
                Bush(hole.x,hole.y,hole.z,.163f,.19f,.163f,0x523432);
            }
            if(i>8&&i<29) {
                float h=6.1f+(i-8)*.2f;
                Beam(P(a,8.58f,h),P(b,8.58f,h),1.12f,0xD88B4E);
                Beam(P(a,9.13f,h),P(a,9.13f,h+1.37f),.079f,Deep);
                Beam(P(a,9.13f,h+1.37f),P(b,9.13f,h+1.57f),.085f,Deep);
            }
        }
    }
    void Architecture(){
        Slab(-60,60,-20,84,-.19f,0xA69279,null,-1.2f);
        Slab(-46,46,50.94f,84,5.93f,0xC7BCA3);
        Box(-16,-.4f,22,3.14f,6.43f,58,0x1997153);
        Box(18.52f,-.4f,38.5f,3.20f,6.43f,25,0x1AB765B);
        // Short stepped retaining courses fill the grade below each villa.
        Tower();Gateway();
        int[] palette={Brick,0x1E5BC88,0xDED5BC,Russet,0x82AD9B};
        for(int i=0;i<7;i++){
            float z=-3.1f+i*8.56f;float y=i<2?0:i<4?1.8f:i==4?3.6f:6;
            Box(-14.59f,-.4f,z,1.02f,y+.435f,8.59f,0x1A5704B);
            Box(i<4?29.08f:17.08f,-.4f,z,.92f,(i<4?0:i==4?2.1f:6)+.435f,8.59f,0x1BE9076);
            Facade(-14.14f,z,1,3,1+(i*3+1)%3,palette[(i+1)%5],i+2,y,false);
            Facade(i<4?28.7f:16.7f,z,-1,3,2+(i*7)%3,palette[(i*2)%5],i+1,i<4?0:i==4?2.1f:6,false);
            for(int j=-1;j<=1;j+=2)Facade((j<0?23:39)*j,z,j*-1,3,3+i%4,palette[(i+3+j)%5],i+7,y,false);
        }
        Facade(-12.44f,17.36f,0,1,2,Oat,2,1.8f,false);
        for(int i=0;i<9;i++)Facade(-36+9*i,66+i%2*6,0,3,2+i%4,palette[i%5],i+2,7,false);
        Facade(-2,-18.47f,0,9,3,Brick,4,0,false);
        // Rolled fabric display and steel awning, kept clear of the running lane.
        // A load-bearing bundle is pulled out in front of the canopy.
        Box(8.72f,0,4.04f,3,1.12f,1.45f,0x7C5244);
        Solid("원단 수레",V(8.72f,.74f,4.02f),V(3,1.48f,1.48f));
        for(int i=0;i<7;i++){
            float x=7.41f+i*.43f;
            int col=i%3==1?Green:i%3==0?0xD78932:0xE2BF99;
            Beam(V(x,1.31f,3.35f),V(x,1.31f,4.69f),.33f,col);
            Bush(x,1.31f,3.34f,.175f,.175f,.077f,col);
            Bush(x,1.31f,3.27f,.06f,.06f,.022f,Ink);
        }
        Box(8.68f,2.84f,5.55f,3.57f,.54f,.14f,Green,"재봉소 간판");
        Box(8.68f,3.36f,6.76f,3.6f,.19f,2.59f,Green,"재봉소 천막");
        for(int i=0;i<10;i++){
            var x=7.06f+i*.36f;
            Stripe(x,6.76f,.358f,2.58f,i%2==0?Jade:Sea,3.558f);
            Box(x,3.34f,5.45f,.359f,.20f,.04f,i%2==0?Jade:Sea);
        }
        Stripe(8.68f,5.56f,3.56f,.14f,Pearl,3.57f);
        Arrow(8.68f,6.6f,3.56f,0,.89f,Cream);
        Stripe(8.72f,1.49f,2.79f,.12f,Amber);
        Arrow(8.72f,1.11f,0,0,.79f,Jade);
        for(int i=0;i<2;i++)Box(6.98f,0,5.69f+i*1.74f,.1f,3.4f,.1f,Iron,"차양틀");
        Box(-6.66f,2,10.79f,2.77f,1.43f,.096f,Deep);
        for(int i=0;i<11;i++)Box(-6.67f,2.07f+i*.129f,10.73f,2.64f,.101f,.06f,0x73998C);
        Box(-6.67f,3.52f,10.699f,3.08f,.51f,.18f,0x833722);
        for(int i=0;i<3;i++){
            Wire(V(-14,9.7f,19.4f+i*.5f),V(10.5f,10.45f,17.5f+i*.5f),1.19f);
            Wire(V(-14,11.4f,39+i*.26f),V(10.5f,11.33f,43+i*.3f),1.36f);
        }
        for(int i=0;i<4;i++) {
            Box(-13.68f,5.9f,27+i*.64f,.52f,.85f,.59f,i%2==1?Green:Clay);
            Box(28.1f,.48f,21+i*.66f,.71f,1.08f,.59f,i%2==1?0xD49554:0xBF6158);
        }
    }
    void Garden(){
        Persimmon(-12.3f,6.87f,18.34f,.72f);Persimmon(-12.52f,6.86f,23,1.2f);
        Persimmon(9,3.24f,14,1.05f);
        for(int i=-1;i<=1;i+=2){
            Persimmon(i*10,6,48.74f,1.07f);Persimmon(i*14,6,53,1.3f);
            for(int k=0;k<4;k++)Persimmon(i>0&&k<2?31:i*19,6,8+k*12,1.63f);
        }
        for(int k=0;k<8;k++)Pot(-13.45f,1.8f,11.2f+.7f*k,.3f,0xB5603C);
        for(int k=0;k<1;k++)Pot(-4.62f,0,7.58f,.30f-k*.03f,0xA75937);
        for(int i=0;i<5;i++)Pot(-8.84f,6,49.15f-i*.88f,.37f,0x9C5B3C);
        Persimmon(-11.9f,7.3f,34.1f,.94f);
        Persimmon(3.09f,6.15f,32.34f,.77f);
        for(int j=0;j<6;j++){
            float z=18.97f+j*1.16f;
            Box(-4.92f,.12f,z,.15f,1.62f,1.04f,0x805341);
            Box(-4.809f,.22f,z,.091f,1.42f,.89f,0x734635);
        }
        Box(-4.98f,1.84f,21.63f,.28f,.15f,6.75f,Cream);
        for(int i=0;i<300;i++){
            float a=R(-13.8f,10.2f),z=R(-2,6),s=R(.025f,.08f);
            if(Mathf.Abs(a)<4 && i%3>0)continue;
            var v=V(a,.019f,z);
            Triangle(v,v+V(-s,.01f,s*.6f),v+V(1.4f*s,0,s*.7f),i%2==0?0xDE892C:0xF1C35A);
        }
    }
}
