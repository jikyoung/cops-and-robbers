using UnityEngine;

public partial class CourtKit
{
    // Build each facade in local space. A positive projection points into the alley.
    void Facade(float x,float z,int side,int bays,int floors,int color,int seed,float baseY=0,bool solid=true)
    {
        float w=bays*2.75f,h=floors*2.88f;
        void Part(float u,float y,float outwards,float a,float b,float d,int col,string tag=null)
        {
            if(side==0)Box(x+u,baseY+y,z-outwards,a,b,d,col,tag);
            else Box(x+outwards*side,baseY+y,z+u,d,b,a,col,tag);
        }
        Part(0,0,-3,w,h,6,color,solid?"다세대 주택":null);
        Part(0,.012f,.016f,w,.38f,.095f,0x877F78);
        Part(0,h-.21f,-2.84f,w+.33f,.25f,6.8f,Cream);
        Part(0,h,-2.83f,w+.06f,.54f,6.11f,seed%2==0?0x7A9991:0xA6947E);
        Part(0,h+.54f,.194f,w+.18f,.105f,.18f,Pearl);
        Part(0,h+.54f,-5.82f,w+.18f,.105f,.18f,Pearl);
        for(int j=-1;j<=1;j+=2)Part(j*w*.5f,h+.54f,-2.82f,.139f,.10f,6,Pearl);
        if(seed%2==0){
            for(int j=0;j<4;j++)Part(w*.15f+j*.47f,h+.55f,-1.28f,.421f,.19f,1.29f,0x426080);
        }else{
            Part(-w*.28f,h+.55f,-1.68f,.94f,1.18f,.88f,0x6496A8);
            Part(-w*.28f,h+1.73f,-1.68f,1.04f,.089f,.977f,Iron);
        }
        Part((seed%2==0?1:-1)*.17f*w,h+.3f,-3.62f,3.05f,2.12f,2.66f,0xD7C8AE);
        Part((seed%2==0?1:-1)*.17f*w,h+2.42f,-3.62f,3.34f,.129f,2.91f,Jade);
        int[] glass={0x456075,0x375363,0x648090,0x849FA5,0x384452};
        for(int j=0;j<floors;j++)
        {
            float y=j*2.88f;
            if(j>0) Part(0,y-.19f,.02f,w+.04f,.14f,.13f,Cream);
            for(int k=0;k<bays;k++)
            {
                float u=(k-(bays-1)*.5f)*2.75f;
                int key=k+seed*7+j*13;
                if(j==0 && k==seed%bays){
                    Part(u,0,.044f,1.92f,2.43f,.13f,Coal);
                    Part(u,.08f,.121f,1.59f,2.16f,.05f,0x385E5C);
                    Part(u,.09f,.16f,.043f,2.15f,.047f,Iron);
                    for(int i=-1;i<=1;i+=2)Part(u+i*.112f,.88f,.2f,.038f,.64f,.048f,Pearl);
                    Part(u,2.43f,.29f,2.34f,.14f,1.1f,Jade);
                    Part(u+.99f,1.5f,.1f,.51f,.32f,.1f,0x225C92);
                    continue;
                }
                float l=key%5==0?1.31f:1.91f;
                Part(u,y+.79f,.033f,l+.17f,1.53f,.099f,0xEEE1C9);
                for(int i=0;i<2;i++){
                    float v=u+(i==0?-.25f:.25f)*l;
                    Part(v,y+.88f,.095f,l*.5f-.047f,1.34f,.048f,glass[(key+i/2)%5]);
                    if(key%4==2 || key%7==1)Part(v,y+1.86f,.127f,l*.5f-.047f,.35f,.023f,0xABBCB8);
                    if(i==0 && key%4==1)Part(v-l*.118f,y+.88f,.129f,l*.225f,1.34f,.027f,0xD5C7AF);
                }
                Part(u,y+.72f,.11f,l+.29f,.091f,.33f,Curb);
                if(key%3==1 && j>0){
                    Part(u,y+.34f,.28f,2.28f,.13f,.79f,Stone);
                    for(int i=-4;i<=4;i++)Part(u+.25f*i,y+.46f,.615f,.033f,.77f,.032f,Iron);
                    for(int i=0;i<2;i++)Part(u,y+.55f+i*.68f,.615f,2.05f,.047f,.049f,Iron);
                    if(key%2==0)Part(u+.29f,y+.54f,.68f,.63f,.74f,.042f,0xF19E67);
                }
                if(key%4==3 && j>0){
                    Part(u+.42f,y+.04f,.21f,.86f,.54f,.44f,Pearl);
                    for(int i=0;i<6;i++)Part(u+.28f,y+.106f+.076f*i,.44f,.45f,.033f,.03f,0x788485);
                    Part(u+.75f,y+.39f,.445f,.14f,.06f,.03f,Sky);
                }
                if(key%4==0 || j==0){
                    int tint=key%3==1?0xBE644D:key%3==2?Jade:0x305B63;
                    Part(u,y+2.36f,.22f,l+.26f,.084f,.63f,tint);
                    Part(u,y+2.225f,.5f,l+.26f,.155f,.088f,tint);
                }
            }
        }
        for(int i=0;i<2;i++){
            float u=(i==0?-1:1)*(w*.5f-.15f);
            Part(u,.083f,.113f,.086f,h-.32f,.092f,i==0?0xB57248:Iron);
            for(int j=0;j<floors;j++)Part(u,1.4f+j*2.88f,.119f,.165f,.071f,.151f,Coal);
        }
    }
    void Wire(Vector3 p,Vector3 q,float sag)
    {
        Vector3 prev=p;
        for(int i=1;i<=10;i++){
            float f=i*.1f;
            Vector3 v=Vector3.Lerp(p,q,f)-Vector3.up*(4*sag*f*(1-f));
            Beam(prev,v,.027f,0x373D46);prev=v;
        }
    }
    void Pole(float x,float z)
    {
        Box(x,0,z,.21f,10.65f,.21f,0x959087);
        Solid("전봇대",V(x,4,z),V(.25f,8,.25f));
        for(int j=0;j<10;j++)Box(x,.18f+j*.122f,z,.221f,.122f,.221f,j%2==0?Coal:Amber);
        for(int i=0;i<2;i++){
            float y=8.42f+i*1.45f;
            Box(x,y,z,1.66f,.096f,.135f,Iron);
            for(int k=0;k<3;k++)Box(x-.64f+k*.64f,y+.086f,z,.119f,.21f,.119f,Cream);
        }
        Box(x-.23f,7.22f,z,.7f,1.06f,.54f,0x7D9092);
        Beam(V(x,4.58f,z),V(x-.98f,5.44f,z),.063f,Iron);
        Box(x-1.1f,5.43f,z,.78f,.1f,.33f,Iron);Box(x-1.1f,5.34f,z,.74f,.09f,.32f,Pearl);
    }
    void Pot(float x,float y,float z,float r,int tone)
    {
        r*=R(.75f,1.12f);
        Bush(x,y+.85f*r,z,r,.97f*r,r,tone);
        Box(x,y+1.31f*r,z,1.76f*r,.27f*r,1.76f*r,tone);
        for(int i=0;i<7;i++){
            float a=i*2.4f;
            var p=V(x+Mathf.Sin(a)*.68f*r,y+(2+i*.115f)*r,z+Mathf.Cos(a)*.68f*r);
            Beam(V(x,y+1.48f*r,z),p,r*.23f,0x496239);
            Bush(p.x,p.y,p.z,r*.57f,r*.65f,r*.58f,i%2==1?0x839E41:0x49703D);
        }
    }
    void Persimmon(float x,float y,float z,float scale)
    {
        Vector3 origin=V(x,y,z);
        Vector3 P(float a,float b,float c)=>origin+V(a,b,c)*scale;
        var fork=P(.23f,1.83f,.08f);
        Beam(origin,fork,scale*.37f,0x603D29);
        Beam(fork,P(-.29f,4.07f,0),.258f*scale,0x73462F);
        int[] tones={0xA3A933,0xD99424,0xA4A335,0xE7B437,0x7C9C3D,0xD16A25,0xC0AF37};
        for(int i=0;i<14;i++){
            float a=i*2.4f,r=i<8?1.86f:1.09f;
            float h=i<8?3.45f+R(-.35f,.42f):4.93f+R(-.43f,.27f);
            var bud=P(Mathf.Cos(a)*r,h,Mathf.Sin(a)*r);
            var joint=Vector3.Lerp(fork,bud,.62f)-V(0,.23f,0)*scale;
            Beam(fork,joint,scale*.165f,0x66402E);
            Beam(joint,bud,scale*.091f,0x593A27);
            for(int j=0;j<5;j++){
                float b=j*2.277f;
                var tuft=bud+V(.68f*Mathf.Cos(b),R(-.23f,.47f),.7f*Mathf.Sin(b))*scale;
                Bush(tuft.x,tuft.y,tuft.z,scale*.769f,scale*.636f,scale*.806f,tones[(i*3+j)%7]);
                if(j%2==0 || i<6){
                    Vector3 p=tuft-V(0,.724f,.23f)*scale;
                    float s=.137f*scale;
                    Beam(tuft,p,s*.125f,0x6C5528);
                    Bush(p.x,p.y,p.z,s*1.15f,s*.97f,s*1.16f,i%2==0?0xFF6D0C:0xF65309);
                    Bush(p.x,p.y+s*.83f,p.z,s*.65f,s*.25f,s*.72f,0x556121);
                }
            }
        }
    }
}
