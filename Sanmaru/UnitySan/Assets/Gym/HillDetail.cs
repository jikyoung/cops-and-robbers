using UnityEngine;
sealed partial class TailorStreet {
    // Ground and rooftop routes only intersect where they meet the two stair heads.
    void ArcadeLink36(){
        Frame();
        Mass("시장 육교 발판",18.575f,6.85f,2.15f,3.7f,5.31f,5.6f,Grain|Wood);
        for(int j=0;j<14;j++){
            B(15.166f+j*.332f,5.609f,6.85f,.315f,.018f,3.68f,Grain|(j%3==0?0xD39762:0xBC8051));
        }
        Rail36(V(15,5.61f,5.08f),V(19.6f,5.61f,5.08f),Deep,.74f);
        Chevron(17,5.62f,6.85f,-90,Light);
        for(int s=-1;s<=1;s+=2){
            // Bent steel trusses carry the span over the alley, clear of the cart.
            float z=-14.4f+s*1.37f;
            B(12,5.19f,z,12,.17f,.18f,Deep);
            for(int i=0;i<8;i++){
                float x=6+i*1.5f;
                Line(V(x,5.14f,z),V(x+.75f,4.73f,z),.047f,Ink);
                Line(V(x+.75f,4.73f,z),V(x+1.5f,5.14f,z),.047f,Ink);
            }
            B(12,4.73f,z,12,.094f,.105f,Deep);
            Line(V(6,3.5f,z),V(7.5f,4.75f,z),.11f,Deep);
            Line(V(17.58f,2.78f,z),V(16,4.75f,z),.11f,Deep);
        }
        for(int i=0;i<5;i++){
            float z=-15.55f+i*5.7f;
            B(21.25f,5.206f,z,3.11f,.32f,.18f,Ink);
        }

        for(int j=0;j<4;j++){
            float z=-11.3f+j*5.4f;
            Cable(V(17.7f,3.1f,z),V(24.8f,3.1f,z),.49f,.013f,Deep,true);
        }
    }
    // Leaves and painted street numbers unify the different levels of the neighbourhood.
    void Vine36(Vector3 start, float span, float length){
        int[] fall={0xAF332D,0xC9471C,0xF07621,0xF6A62A,0xB04129,0xBC5646,0xF0A83A};
        for(int j=0;j<7;j++){
            var a=start+X*((j-3)*span/6);
            float h=length*Rand(.22f,1.06f);
            var b=a+V(Rand(-.25f,.25f),-h,-.073f);
            Line(a,b,.016f,0x70472F,4,false);
            for(int k=0;k<17;k++){
                var q=Vector3.Lerp(a,b,k/17f)+V(Rand(-.145f,.145f),Rand(-.1f,.1f),Rand(-.06f,.018f));
                var rot=Quaternion.Euler(Rand(-47,60),Rand(-40,40),Rand(-98,98));
                var u=rot*X*Rand(.07f,.163f);var v=rot*Y*.093f;
                int c=fall[(int)Rand(0,6.99f)];
                Q(q-u,q+v,q+u,q-v,c);Q(q-u,q-v,q+u,q+v,c);
            }
        }
    }
    void Garden36(){
        Frame();
        // The retaining walls stay flat within reach of both palms.
        for(int s=-1;s<=1;s+=2){
            float x=3.4f*s,y=s>0?9.6f:8.56f;
            B(x,y-.204f,8.957f,4.18f,.21f,.14f,Slate);
            B(x,y-.061f,8.93f,4.22f,.106f,.17f,Light);
            Vine36(V(4.65f*s,y-.04f,8.815f),1.17f,1.73f);
            for(int j=0;j<3;j++){
                var p=V(s*(2.48f+j*.37f),6.46f+j*.32f,8.961f);
                Plane(p,V(-.107f,-s*.093f,0),V(-s*.04f,.051f,0),0xBB5927);
            }
            B(12.52f*s,9.48f,8.98f,5,.19f,.16f,Slate);
            Vine36(V(12.28f*s,9.53f,8.84f),2.8f,2.55f);
            Frame(s*10,0,-2,-90*s);
            B(0,5.44f,-.062f,5.8f,.23f,.163f,Slate);
            Vine36(V(-1.14f*s,5.62f,-.165f),2.9f,2.42f);
            Frame();
            // Pottery against the walls either side of the Korean gate.
            float z=.7f+3.16f*s;
            for(int k=0;k<2;k++){
                var p=V(-7.6f+k*.54f,5.62f,z);
                Line(p,p+Y*.49f,.246f,0x96432A,10);
                Line(p+Y*.47f,p+Y*.55f,.276f,0xB25331,10);
                Leaves(p+Y*.58f,.31f,.36f,.32f,54);
            }
            Bound("대문 화분",-7.33f,5.89f,z,1.01f,.56f,.5f);
            // Short walls with masonry coping, a lighter strip for the vault point.
            for(int j=0;j<24;j++){
                var a=V(s*6.36f+(j-11.5f)*.189f,6.504f,-5.856f);
                Line(a,a+Z*.713f,.073f,Slate,6);
            }
        }
        B(-7.63f,8.44f,-3.17f,1.52f,.55f,.115f,0x533726);
        Text("감 나 무 집",-7.63f,8.44f,-3.24f,.21f,Light);
        B(-7.63f,9.19f,-3.12f,.137f,1.07f,.112f,0x533726);
        B(-7.63f,9.7f,-2.78f,.16f,.18f,.96f,0x533726);
        Frame();
        // Landing rails and a pair of rain drains are outside the jump lines.
        for(int j=0;j<3;j++){
            float x=j==0?4.92f:j==1?-11.47f:-16.11f;
            Vine36(V(x,j==0?5.58f:j==1?4.53f:3.43f,-17.27f),1.39f,1.61f);
        }
        Frame(-25.04f,0,2.85f,90);
        Vine36(V(-1.7f,8.41f,-.19f),2.9f,2.61f);Frame();
        for(int s=-1;s<=1;s+=2){
            float x=28.5f*s;
            for(int i=0;i<3;i++){
                float z=-17+i*9;
                int color=s>0?0x126F6C:0x8B4433;
                Inlay(x,.018f,z,1.59f,1.44f,color);
                Chevron(x,.022f,z,s>0?0:180,Light);
            }
        }
        for(int i=-1;i<=1;i+=2){
            var a=V(28.49f*i,.012f,-21);
            Inlay(a.x,.019f,a.z,1.59f,1.59f,0xA94E27);
            Chevron(a.x,.02f,a.z,i==1?0:90,Light);
            Inlay(a.x,9.623f,22.35f,1.59f,1.59f,0xA94E27);
            Chevron(a.x,9.625f,22.35f,i==1?-90:180,Light);
        }
        Frame();
    }
    // A second tier of hillside houses closes distant white holes without adding collisions.
    void Neighbours36(){
        Frame();
        B(0,-7.2f,0,175,2,175,0x786254);
        for(int i=-1;i<=1;i+=2){
            for(int j=0;j<11;j++){
                float z=-38.15f+j*7.29f;float x=i*(42.84f+Rand(-1,1));
                float h=Rand(5,13)+Mathf.Max(0,.349f*z);
                Frame(x,0,z,i*90);Backdrop36(h,j+1);
            }
        }
        for(int j=-5;j<=5;j++){
            Frame(7.6f*j,0,-42.6f+Rand(-1,1),180);Backdrop36(Rand(5,10),j+6);
        }
        Frame();
    }
    void Backdrop36(float height,int k){
        int[] colors={0xEFCE8E,0xBC6949,0x8DB1A4,0xF7C084,0xAD6652};
        float h=height;
        B(0,h*.5f-3.5f,0,7.12f,h+7,8,colors[k%5]);
        B(0,h-.085f,0,7.28f,.24f,8.23f,Cloud);
        B(0,h+.05f,0,6.97f,.05f,7.94f,k%2==0?Jade:Slate);
        for(int i=0;i<2;i++)for(int j=-1;j<=1;j++){
            float x=j*2.2f,y=h-1.53f-3.05f*i;
            Face(x,y,-4.03f,1.53f,1.39f,0x414D58);
            Face(x,y,-4.04f,1.4f,1.26f,i==0?0x5B798A:0x75645C);
            Face(x,y,-4.05f,.074f,1.26f,Cloud);
            B(x,y-.67f,-4.11f,1.8f,.094f,.28f,Light);
        }
        B(k%2==0?2:-2,h+.82f,.2f,2.35f,1.72f,3.5f,colors[k%5]);
        if(k%3==1)Line(V(0,h,1),V(0,h+1.38f,1),.59f,Light,10);
    }
}
