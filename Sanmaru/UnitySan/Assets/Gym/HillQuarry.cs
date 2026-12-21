using UnityEngine;
sealed partial class TailorStreet {
    void Peak36(){
        Frame();
        var p=V(3.5f,9.61f,18.9f);
        Line(p,p+Y*.43f,2.14f,Persimmon,32);
        Bound("실타래 놀이대",p.x,p.y+2.75f,p.z,3.55f,5.5f,3.55f);
        Line(p+Y*.44f,p+Y*5.33f,1.68f,0xB74819,32);
        for(int j=0;j<40;j++){
            float a=j*Mathf.PI/20;
            var q=p+V(Mathf.Sin(a),0,Mathf.Cos(a))*1.9f;
            Line(q+Y*.38f,q+Y*5.52f,j%5==0?.119f:.039f,j%5==0?Persimmon:0xFFAC39,5);
        }
        for(int j=0;j<4;j++)Line(p+Y*(j*1.58f+.63f),p+Y*(j*1.58f+.79f),2.04f,0xFF8321,32);
        Line(p+Y*5.51f,p+Y*5.84f,2.35f,0xFE761F,32);
        Line(p+Y*5.84f,p+Y*5.92f,2.19f,Edge,32);
        // Bent tubular slide curves toward the quarry steps.
        Vector3 Chute(float t)=>p+V(1.6f+3.4f*Mathf.Sin(t*1.9f),4.14f-3.57f*Mathf.SmoothStep(0,1,t),.47f-3.82f*t*t);
        for(int j=0;j<16;j++){
            Vector3 a=Chute(j/16f),b=Chute((j+1)/16f);
            Line(a,b,.557f,Metal|0xB3C4C9,12);
            Line(a,Vector3.Lerp(a,b,.24f),.583f,Metal|0x718A99,12);
            if(j%2==0)Bound("미끄럼틀",a.x,a.y,a.z,1.04f,1.1f,1.03f);
        }
        Line(Chute(1),Chute(1)-Z*.061f,.483f,Ink,14);
        for(int s=-1;s<=1;s+=2){
            Rail36(V(s*9.96f,5.8f,9.12f),V(s*9.96f,9.64f,16),Persimmon);
            Rail36(V(s*11,9.6f,16.23f),V(s*15,9.6f,16.23f),Persimmon);
        }
        for(int i=0;i<4;i++){
            Mass("놀이 원목",-12+i*1.41f,18.2f,1.12f,1.68f,9.6f,10.15f+(i%3)*.24f,Grain|Wood);
        }
        Cable(V(-13,13.4f,19),V(-5.8f,13.4f,19),.64f,.017f,Deep,true);
        for(int j=0;j<2;j++){
            float x=-13+j*7.2f;
            Line(V(x,9.6f,19),V(x,13.45f,19),.085f,Gold);
            Bound("놀이 기둥",x,11.5f,19,.17f,3.8f,.17f);
        }
    }
    void Valley36(){
        Frame();
        // Cliffs and retaining edges enclose only the far side of the walking loop.
        Mass("고갯길 돌담",0,-25.73f,64,.55f,-.4f,1.32f,Stone36|0x998173);
        B(0,1.31f,-25.73f,64,.13f,.61f,Cloud);
        Bound("남쪽 경계",0,10,-26.15f,66,24,.34f);
        Bound("뒤 절벽",0,11.5f,26,66,24,.5f);
        for(int s=-1;s<=1;s+=2){
            Bound("담 바깥",32.05f*s,10,0,.2f,26,54);
            Mass("옹벽",s*31.88f,-10.8f,.28f,29.6f,0,1.38f,Stone36|0xAB8B73);
            for(int j=0;j<9;j++){
                float z=-22+j*5.7f, floor=Mathf.Clamp((z-4)*.64f,0,9.6f);
                int[] col={Brick36|0xB0593B,0xE8B873,0xE8D2B0,Brick36|0x984434,0xB8D2C0};
                int k=(j+(s>0?1:3))%5;
                float h=floor+(j%3==1?8.5f:5.53f);
                if(j==2||j==5||j==8){
                    Persimmon36(34*s,floor,z,1.12f,false);
                    B(s*35,floor-1,z,5.5f,2,5.6f,Stone36|Copper);continue;
                }
                B(35.7f*s,(h-2)*.5f,z,6.7f,h+2,5.54f,col[k]);
                B(35.7f*s,h,z,6.91f,.18f,5.7f,Cloud);
                Frame(s*32.35f,floor,z,s*90);
                for(int i=0;i<2;i++)Window(0,1.45f+i*2.74f,-.065f,2.6f,1.24f,i==1);
                Pipe(2.3f,0,h-floor,-.14f,Metal|Copper);
                if(j%2==0)AC(-1.71f,2.55f,-.14f);
                Frame();
            }
        }
        for(int j=-9;j<=9;j++){
            var p=V(j*3.94f,10,31+Rand(-1,1));
            float h=Rand(5,12);
            Orb(p,V(Rand(4,7),h,6.2f),j%2==0?0xAA9480:0x99877F,8);
            Orb(p+V(1,-2,-1),V(3.1f,h*.78f,4.4f),0xBDAB99);
            if(j%2==0)Persimmon36(p.x,9.5f+h*.75f,28,.85f,false);
        }
        for(int j=0;j<13;j++){
            float x=-36+j*6,h=Rand(2,7.7f);
            B(x,h*.5f-1,-33,5.76f,h+2,8,j%2==0?Brick36|0xB46043:0xF0C399);
            B(x,h,-33,6,.2f,8,Roof36|Jade);
            if(j%3==0)Persimmon36(x,0,-28,1,false);
            Frame(x,0,-29,180);Window(0,h-1.35f,-.08f,2.2f,1.32f);Frame();
        }
        Flush("동네 이웃");
        // Layered skyline, reduced detail outside the play envelope.
        for(int j=0;j<90;j++){
            float t=j*2.39996f;float x=Mathf.Sin(t)*Rand(55,81),z=Mathf.Cos(t)*Rand(49,69);
            float h=Rand(6,23)+z*.24f;
            B(x,(h-13)*.5f,z,Rand(5,12),h+13,Rand(6,12),j%3==0?0xB68778:j%3==1?0xCDB7AC:0x9BA8AA);
            B(x,h,z,4,1.4f,5,0xB8AC96);
        }
    }
}
