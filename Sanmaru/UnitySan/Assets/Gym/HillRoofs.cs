using UnityEngine;

sealed partial class TailorStreet {
    // Faces are authored in local frontage coordinates, outside = -Z.
    void Front36(float x,float z,float width,float h,int variant,float angle=0){
        Frame(x,0,z,angle);
        float sign=variant%2==0?1:-1, door=sign*width*.26f;
        int paint=variant%3==0?0x365F7E:variant%3==1?0x246C68:0x944832;
        B(door,1.08f,-.045f,1.58f,2.16f,.085f,Ink);
        B(door,1.027f,-.102f,1.43f,2.05f,.045f,paint);
        for(int j=-3;j<=3;j++)B(door+j*.194f,1,-.137f,.02f,1.98f,.022f,Metal|Sky);
        B(door,1.73f,-.157f,1.36f,.39f,.02f,Glass|0x417B88);
        B(door+.31f,.95f,-.165f,.07f,.23f,.06f,Metal|Cloud);
        B(door-.91f,1.7f,-.06f,.34f,.24f,.07f,0x28528F);
        Text((11+variant*3).ToString(),door-.91f,1.7f,-.105f,.152f,Light);
        Window(-door*.78f,1.49f,-.04f,Mathf.Min(2.45f,width*.31f),1.23f,true);
        if(h>4.1f){
            for(int i=-1;i<=1;i+=2) Window(width*.246f*i,h-1.04f,-.066f,width*.32f,1.12f);
            B(0,h-1.91f,-.083f,width,.12f,.16f,0xEBCA9C);
        }
        Pipe(width*.46f,0,h-.22f,-.11f,Metal|Copper);
        if(width>=6 && h>3.8f)AC(0,2.55f,-.18f);
        Frame(x,2.36f,z,angle);origin+=rot*X*door;
        ClothRoof(0,-.022f,2.17f,.79f,7,paint,variant%2==0?paint:Light,.19f);
        Frame();
    }
    void House36(float x,float z,float w,float d,float top,int color,int k){
        const float band=.19f;
        B(x,top*.5f-.115f,z,w,top-.17f,d,color);
        B(x,top-band*.5f,z,w+.045f,band,d+.045f,0xF4D5AE);
        Bound("달동네 옥상",x,top*.5f,z,w,top,d);
        Inlay(x,top+.009f,z,w-.17f,d-.17f,Roof36|(k%2==0?0x72BEA8:0x5DA496));
        for(int s=-1;s<=1;s+=2){
            B(x+s*(w/2-.08f),top+.023f,z,.105f,.044f,d-.1f,0xFFE6BB);
            Inlay(x+s*(w/2-.38f),top+.024f,z,.17f,2.52f,Edge);
        }
        Front36(x,z-d/2,w,top,k);
        for(int j=-1;j<=1;j+=2){
            Frame(x+j*w/2,0,z,-90*j);
            Window(0,top-1.33f,-.01f,1.9f,1.17f);
        }
        Frame();
        if(k!=2){
            float tx=x-w*.26f,tz=z-d*.366f;
            Mass("옥상 물통 받침",tx,tz,1.2f,1.22f,top,top+.25f,Slate);
            Line(V(tx,top+.25f,tz),V(tx,top+1.37f,tz),.547f,0xF7E5C7,14);
            for(int j=0;j<4;j++)Line(V(tx,top+.47f+j*.23f,tz),V(tx,top+.51f+j*.23f,tz),.56f,Cloud,14);
            Line(V(tx,top+1.372f,tz),V(tx,top+1.46f,tz),.31f,Ink,12);
            Bound("물통",tx,top+.87f,tz,1,1.24f,1);
            Rail36(V(x-w*.49f,top,z-d*.49f),V(x+w*.49f,top,z-d*.49f),Deep,.6f);
        }
        if(k==1 || k==3){
            float rz=z+d*.44f;
            for(int s=-1;s<=1;s+=2)Line(V(x+s*2.4f,top,rz),V(x+s*2.4f,top+3.07f,rz),.032f,Deep);
            Cable(V(x-2.4f,top+3.07f,rz),V(x+2.4f,top+3.07f,rz),.13f,.014f,Deep);
            for(int j=0;j<5;j++){
                float tx=x-1.88f+j*.84f;
                B(tx,top+2.65f,rz,.68f,.64f,.036f,Cloth|Dyes[j+1]);
                B(tx,top+2.41f,rz,.685f,.05f,.038f,Light);
            }
        }
    }
    void Homes36(){
        Frame();
        House36(-17.5f,-13,7,8,3.4f,Brick36|0xBA6144,1);
        House36(-8.5f,-13,8,8,4.56f,0xE3B789,3);
        House36(1.5f,-12,9,10,5.6f,Brick36|0xBA6749,2);
        // Clear transverse alley under the bridge. Low awning + pallet at the SE corner.
        House36(10.7f,-10,5,4.15f,3.65f,0xF3D195,4);
        var a=Mass("원단 차양",10.72f,-13.25f,4.32f,2.34f,2.11f,2.29f,Cloth|0x278783);thin36.Add(a);
        for(int i=0;i<9;i++)Inlay(8.8f+i*.48f,2.298f,-13.25f,.1f,2.31f,Light);
        Mass("배달 수레",10.75f,-16.05f,2.83f,1.38f,.08f,1.08f,Grain|Wood);
        for(int j=0;j<7;j++)for(int k=0;k<2;k++)Roll(9.61f+j*.381f,.43f+k*.38f,-16.83f,.175f,.35f,Dyes[(j+k)%7]);
        for(int i=-1;i<=1;i+=2)Line(V(10.75f+i*1.06f,.18f,-16.81f),V(10.75f+i*1.06f,.18f,-16.64f),.18f,Ink,10);
        // Re-entry steps from the lane to the west-most roof.
        Steps(-22.85f,-17,3.7f,6.65f,17);
        Mass("옥상 계단참",-22.85f,-9.66f,3.7f,1.38f,0,3.4f,Stone36|0xBC997B);
        for(int j=0;j<3;j++)Chevron(-1.84f-j*8,5.61f-(j==1?1.04f:j==2?2.2f:0),-13,-90,Light);
        Cable(V(-22,8,-18),V(-4,8.7f,-19),1.2f,.022f,Ink,true);
        Cable(V(-4,8.7f,-19),V(18,9,-20),1.47f,.02f,Ink);
        for(int i=0;i<3;i++){
            float x=i==0?-22:i==1?-4:18;
            Line(V(x,0,-18-i),V(x,9.32f,-18-i),.114f,0x897F76);
            Bound("전봇대",x,4.6f,-18-i,.23f,9.2f,.23f);
            B(x,8.71f,-18-i,1.21f,.084f,.075f,Ink);
        }
        Frame();
    }
    void Deck36(float x,float z,float w,float d,bool across){
        const float h=5.6f;
        var deck=Bound("나무다리",x,h-.145f,z,w,.29f,d);thin36.Add(deck);
        B(x,h-.217f,z,w,.14f,d,Deep);
        float length=across?w:d;
        int n=Mathf.CeilToInt(length/.29f);
        for(int j=0;j<n;j++){
            float p=length*((j+.5f)/n-.5f);
            B(x+(across?p:0),h-.084f,z+(across?0:p),across?length/n-.011f:w,.168f,across?d:length/n-.011f,
                Grain|(j%3==0?0xD89454:j%3==1?0xDBA16C:0xC68147));
        }
        for(int s=-1;s<2;s+=2){
            var a=across?V(x,h,z+s*(d/2-.11f)):V(x+s*(w/2-.11f),h,z);
            var b=(across?X:Z)*(length*.5f-.16f);
            Line(a-b+Y*.021f,a+b+Y*.021f,.036f,Gold,5);
            Line(a-b-Y*.32f,a+b-Y*.32f,.09f,Deep);
            if(across||s>0) Rail36(a-b,a+b,Metal|0x774333,.66f);
        }
    }
    void Hall36(){
        Frame();
        const float x=21.25f;
        Deck36(x,-3.5f,3.2f,25,false);
        Deck36(12.825f,-14.4f,13.65f,3.2f,true);
        for(int j=0;j<4;j++)Chevron(7.44f+j*3.6f,5.6f,-14.4f,-90,Light);
        for(int j=0;j<5;j++)Chevron(x,5.6f,6-j*4.3f,j==4?218:180,Light);
        Steps(x,9,7.5f,7,20,5.6f);
        // Segmented barrel vault with metal ribs; collision slabs follow each chord.
        Vector3 Arc(int j,float z){
            float t=j*Mathf.PI/14;
            return V(x+3.67f*Mathf.Cos(t),2.82f+2.37f*Mathf.Sin(t),z);
        }
        for(int i=0;i<14;i++){
            var a=Arc(i,-16);var b=Arc(i+1,-16);var v=Z*25;
            int c=i%2==0?0x80BCAB:0x99CEB7;
            Q(a,a+v,b+v,b,c);Q(b,b+v,a+v,a,0x85BBA8);
            var p=(a+b+v)*.5f;
            Bound("아케이드",p.x,p.y,p.z,(a-b).magnitude+.02f,.084f,25,Mathf.Atan2(a.y-b.y,a.x-b.x)*Mathf.Rad2Deg);
            Line(a,a+v,.037f,Deep);
            for(int j=0;j<=8;j++)Line(Arc(i,-16+j*3.125f),Arc(i+1,-16+j*3.125f),j==0?.135f:.08f,Deep);
        }
        for(int s=-1;s<=1;s+=2){
            float px=x+s*3.67f;
            for(int j=0;j<=8;j++){
                float z=-16+j*3.125f;
                Mass("시장 기둥",px,z,.183f,.19f,0,2.87f,Metal|Deep);
                Line(V(px,2.03f,z),V(px-s*.85f,3.85f,z),.058f,Ocean);
            }
            for(int j=0;j<8;j++){
                if(j==3||j==6||s<0&&j==1)continue;
                float z=-14.43f+j*3.125f;
                int fruit=j%3==0?0xED5426:j%3==1?0xFFAD26:0x8BB24F;
                Frame(px,0,z,90*s);
                Mass("좌판",0,-.62f,2.85f,1.18f,.03f,.89f,Wood|Grain);
                for(int k=-1;k<=1;k++){
                    B(k*.9f,.96f,-.66f,.86f,.17f,.91f,0xD7945C);
                    for(int l=0;l<7;l++)Orb(V(k*.9f+(l%3-1)*.24f,1.13f,-.43f-l/3*.24f),V(.127f,.12f,.13f),fruit);
                }
                ClothRoof(2.72f,.17f,2.99f,1.78f,9,j%2==0?Red:Gold,j%2==0?0xE95531:0xF9A327,.32f);Frame();
            }
        }
        B(x,2.95f,-16.09f,4.25f,.66f,.19f,Deep);
        Text("산  마  루    시  장",x,2.94f,-16.2f,.39f,Light);
        Inlay(x,.012f,-16.31f,5,.13f,Edge);
    }
}
