using UnityEngine;

public partial class CourtKit
{
    const int Brick=0x1B95D43, Russet=0x1994F40, Oat=0x1DBB38D, Cream=0xF7E4BE, Pearl=0xF9F2D9,
        Coal=0x37404B, Iron=0x375359, Jade=0x158778, Cyan=0x54E3CB, Amber=0xFFAC32,
        Road=0x294918A, Curb=0xC1BAA9, Sky=0x638B9C, Roof=0x619D88;
    void Slab(float a,float b,float start,float end,float h,int col,string label=null,float baseY=0)
    {
        Box((a+b)*.5f,baseY,(start+end)*.5f,b-a,h-baseY,end-start,col,label);
    }
    void Beam(Vector3 p,Vector3 q,float w,int color)
    {
        Vector3 d=(q-p)*.5f,m=(p+q)*.5f;
        Vector3 a=Vector3.Cross(d,Mathf.Abs(d.normalized.y)>.96f?Vector3.forward:Vector3.up).normalized*w*.5f;
        Vector3 b=Vector3.Cross(d,a).normalized*w*.5f;
        Face(m+d,a,b,color);Face(m-d,-a,b,color);Face(m+a,b,d,color);Face(m-a,-b,d,color);
        Face(m+b,d,a,color);Face(m-b,-d,a,color);
    }
    void Arrow(float x,float z,float y,float degrees,float len,int c)
    {
        var f=Quaternion.Euler(0,degrees,0)*Vector3.forward;var r=Vector3.Cross(Vector3.up,f);
        for(int i=0;i<2;i++){
            Vector3 tip=V(x,y+.018f+i*.001f,z)+f*(i*.34f*len);
            var mid=tip-f*.25f*len;
            Triangle(tip,tip+(r*.48f-f*.48f)*len,mid,c);
            Triangle(tip,mid,tip-(r*.48f+f*.48f)*len,c);
        }
    }
    void Flight(float x0,float x1,float z,float y,int n,float h,float tread=.4f)
    {
        for(int i=0;i<n;i++)
        {
            float here=y+(i+1)*h,start=z+i*tread;
            Slab(x0,x1,start,start+tread,here,i%2==0?0xC6B7A1:0xCEBFA8,"돌계단");
            Stripe((x0+x1)/2,start+.047f,x1-x0,.071f,i==0||i==n-1?Amber:Cream,here+.007f);
        }
    }
    void Ledge(float x0,float x1,float z,float end,float h,string name,int color)
    {
        float w=x1-x0,x=(x0+x1)*.5f;
        Slab(x0,x1,z,end,h-.135f,color);
        Slab(x0,x1,z,end,h,0xFFECC4,null,h-.135f);
        Solid("벽타기 "+name,V(x,h/2,(z+end)*.5f),V(w,h,end-z));
        if(name=="넘기")return;
        if(name=="계단참"){
            Box(x,1.14f,z-.11f,3.41f,.66f,.20f,Green);return;
        }
        Box(x,h-.25f,z-.018f,w,.096f,.032f,Jade);
        for(int i=-1;i<=1;i+=2){
            Box(x+i*(w/2-.24f),h-.88f,z-.02f,.085f,.69f,.05f,Cyan);
            Stripe(x+i*(w/2-.24f),z+.3f,.086f,.6f,Green,h+.009f);
        }
        for(int i=0;i<2;i++){
            var peak=V(x,h-.48f-i*.24f,z-.054f);
            Beam(peak,peak+V(-.32f,-.18f,0),.067f,Pearl);
            Beam(peak,peak+V(.32f,-.18f,0),.067f,Pearl);
        }
    }
    void ThreadShop()
    {
        // Open on the dye lane. Both exits rejoin its stair approach.
        Slab(16.5f,28.5f,-7,26,0,0x2D3C1A5,"실가게 골목",-1);
        Slab(-14,28.5f,-11.88f,-7,0,0x2B4A994,"봉제 골목 뒤뜰",-1);
        Slab(-14,28.5f,-11.88f,-11.67f,6,Brick,"남쪽 담");
        Slab(-14.2f,-14,-11.88f,-7,7,Brick,"뒤뜰 서쪽 담");
        Slab(28.5f,28.82f,-11.88f,26,11,Brick,"빌라 벽");
        Slab(16.5f,28.8f,26,26.4f,4.38f,Russet,"북쪽 담");
        Facade(22.72f,26.49f,0,4,3,0x1D9BA91,4,4.38f,false);
        Box(22.62f,4.26f,25.95f,12.23f,.135f,.3f,Cream);
        for(int k=0;k<2;k++){
            float x=18.25f+3.46f*k;
            Box(x,.21f,25.93f,2.91f,2.52f,.127f,Deep);
            for(int j=0;j<12;j++)Box(x,.28f+.203f*j,25.83f,2.68f,.177f,.09f,k==0?0x66877C:0x96503F);
            Box(x,2.91f,25.62f,3.32f,.17f,.86f,k==0?Jade:Clay);
            Box(x,2.62f,25.17f,3.33f,.32f,.091f,k==0?Green:Brick);
        }
        Box(19.99f,3.26f,25.828f,6.97f,.777f,.24f,Deep);
        Facade(20,-18.47f,0,6,3,0x1B47B62,3,0,false);
        Slab(16.52f,17.44f,5,12.56f,4.4f,Brick,"실가게 서벽");
        Slab(21.54f,22.65f,5,8,4.4f,Brick,"실가게 정면");
        Slab(21.54f,22.65f,10.75f,12.56f,4.4f,Brick,"실가게 뒷벽");
        Slab(17.44f,21.54f,5,5.31f,4.18f,Iron,"반쯤 내린 셔터",1.23f);
        // This lower contact volume blocks bodies, but never the camera or a line of sight.
        Solid("셔터 통과 판정",V(19.49f,.615f,5.155f),V(4.1f,1.23f,.31f));
        Root.transform.Find("셔터 통과 판정").gameObject.layer=9;
        Slab(17.44f,21.54f,12.12f,12.54f,.84f,Jade,"창턱");
        Slab(17.44f,21.54f,12.12f,12.54f,4.18f,Iron,"창 상인방",3.37f);
        Slab(16.5f,22.68f,4.87f,12.7f,4.5f,Roof,"실가게 지붕",4.18f);
        Box(19.59f,4.21f,4.828f,6.2f,.205f,.08f,Cream);
        Box(19.49f,.79f,12.33f,4.1f,.06f,.48f,Cream);
        for(int k=0;k<12;k++)Box(19.49f,1.26f+.152f*k,4.973f,4.1f,.133f,.053f,k==0?Amber:0x497D80);
        Box(19.49f,3.15f,4.89f,5.97f,.87f,.2f,Jade);
        for(int k=0;k<16;k++)Box(16.68f+.38f*k,2.98f,4.72f,.377f,.17f,.21f,k%2==0?Cream:Amber);
        for(int j=0;j<3;j++){
            Box(17.57f,.31f+j*.85f,8.63f,.28f,.09f,5.27f,Oat);
            for(int k=0;k<11;k++){
                float z=6.28f+.48f*k,y=.62f+.85f*j;
                int c=new int[]{Cream,Brick,Jade,Amber,Sky}[(k+j*2)%5];
                Beam(V(17.43f,y,z),V(17.82f,y,z),.38f,c);
                Bush(17.83f,y,z,.025f,.095f,.095f,Iron);
            }
        }
        Solid("실패 선반",V(17.62f,1.3f,8.63f),V(.42f,2.6f,5.27f));
        for(int k=0;k<2;k++){
            Box(17.98f+3.05f*k,.004f,8.8f,.047f,.009f,7,Cream);
            Box(17.86f+3.25f*k,1.45f,4.92f,.083f,1.27f,.063f,Cream);
        }
        Stripe(19.49f,3.45f,3.85f,.29f,Amber,.012f);
        Stripe(19.49f,6.87f,3.85f,.29f,Amber,.012f);
        Stripe(15.78f,5.62f,1.21f,.15f,Amber,.012f);
        for(int k=0;k<4;k++){
            float z=6.64f+1.41f*k;
            Arrow(15.90f,z,0,0,.56f,Jade);
            Beam(V(16.493f,1.22f,z-.33f),V(16.493f,1.47f,z),.068f,Cyan);
            Beam(V(16.493f,1.72f,z-.33f),V(16.493f,1.47f,z),.068f,Cyan);
        }
        Arrow(19.49f,3.15f,0,0,.88f,Cyan);
        Arrow(19.49f,10.7f,0,0,.92f,Amber);
        Arrow(21,9.47f,0,90,.72f,Cyan);
        // Offset stair, a low transfer deck and a roof jump across the side street.
        Flight(22.91f,25.33f,.25f,0,10,.18f);
        Ledge(22.91f,25.33f,4.25f,6.14f,1.8f,"실가게 발판",Jade);
        Ledge(25.42f,28.5f,4.25f,13.86f,4.04f,"빨랫대",Oat);
        Arrow(24.08f,5.21f,1.8f,-90,.84f,Cyan);
        Arrow(26.68f,9.34f,4.04f,-90,.88f,Cream);
        for(int i=0;i<2;i++)Stripe(18.55f+1.89f*i,17.59f,.13f,2.71f,Cream,.012f);
        Arrow(19.49f,17.69f,.004f,0,1.22f,Amber);
        Arrow(19.46f,11.47f,4.5f,0,1.01f,Cream);
        // Courtyard screen breaks line of sight, leaving a footpath to either side.
        Ledge(20.87f,24.48f,17.12f,19.64f,2.36f,"천막마당",Brick);
        Ledge(16.5f,18.22f,18.26f,19.64f,1.12f,"넘기",Jade);
        Slab(23.4f,26.06f,21.5f,26,3.85f,Oat,"염색창고");
        Box(23.16f,2.64f,17.75f,2.98f,.19f,1.59f,Green,"천막마당 지붕");
        Solid("천막마당 처마",V(23.16f,2.645f,16.95f),V(2.98f,.23f,.07f));
        for(int i=0;i<2;i++)Box(21.79f+2.76f*i,2.36f,17.87f,.079f,.36f,.08f,Iron,"천막마당 지지대");
        for(int i=0;i<6;i++)Box(21.92f+.497f*i,2.53f,16.95f,.49f,.23f,.069f,i%2==0?Cream:Green);
        Arrow(17.32f,15.1f,0,-90,.86f,Jade);
        Arrow(19.45f,22.35f,0,-90,1.32f,Jade);
        Arrow(15.92f,2.1f,0,90,1.09f,Jade);
    }
    void EastPass()
    {
        // The downhill market street connects to the start, recovery alley and finish.
        Slab(10.5f,16.5f,-7,30.2f,0,0x2B6A993,"염색길",-1);
        
        Flight(10.5f,16.5f,30.2f,0,20,.18f,.32f);
        Flight(10.5f,16.5f,36.6f,3.6f,15,.16f,.32f);
        Slab(10.5f,16.5f,41.4f,51,6,0x2DDC8A6,"염색길 입구");
        Slab(10.5f,16.5f,50.5f,50.9f,6.9f,Brick,"길 끝",6);
        Solid("동쪽 외벽",V(16.7f,5,38.5f),V(.44f,12,25));
        ThreadShop();
        Slab(10.5f,11.43f,5.55f,16.2f,4.38f,Brick,"염색집");
        Slab(10.46f,11.47f,5.53f,16.22f,4.52f,Cream,null,4.38f);
        for(int j=0;j<3;j++){
            float z=7.24f+3.55f*j;
            Box(11.49f,.18f,z,.11f,2.57f,2.71f,Deep);
            for(int t=0;t<13;t++)Box(11.56f,.23f+.18f*t,z,.055f,.15f,2.56f,0x528482);
            Box(11.83f,2.87f,z,.78f,.159f,3.46f,j%2==0?Green:Clay,"염색길 차양");
            Solid("염색길 처마",V(12.21f,2.775f,z),V(.06f,.23f,3.36f));
            for(int i=0;i<8;i++)Box(12.21f,2.66f,z-1.48f+.42f*i,.055f,.23f,.42f,i%2==0?Cream:j%2==0?Green:Clay);
        }
        Slab(10.04f,11.61f,27.36f,42.6f,7.78f,Russet);
        Slab(9.97f,11.68f,27.3f,42.66f,7.95f,Cream,null,7.78f);
        Solid("벽타기 염색길 담장",V(10.825f,3.975f,34.98f),V(1.71f,7.95f,15.36f));
        for(int s=-1;s<=1;s+=2){
            float wall=s<0?9.953f:11.697f;
            Box(wall,7.58f,39.06f,.034f,.115f,6.8f,Jade);
            for(int i=0;i<3;i++){
                float z=37.24f+2.14f*i;
                var v=V(wall+s*.015f,7.37f,z);
                Beam(v,v+V(0,-.24f,.36f),.08f,Pearl);
                Beam(v,v+V(0,-.24f,-.36f),.08f,Pearl);
            }
            Arrow(s<0?8.45f:13.33f,38.36f,4.57f,-90*s,.30f,Jade);
        }
        for(int j=0;j<6;j++){
            float z=28.74f+j*2.42f;
            for(int i=0;i<2;i++)Box(i==0?9.996f:11.65f,6.15f,z,.093f,.94f,1.64f,0x587B7B);
        }
        Box(11.03f,1.48f,27.28f,1.51f,.70f,.14f,Deep);
        for(int i=0;i<3;i++)Arrow(14.05f,25-i*7.2f,0,180,1.08f,Jade);
        Arrow(13.9f,3.93f,0,-137,1.25f,Jade);
        Arrow(11.7f,1.82f,0,-90,1.29f,Jade);
        Arrow(7.65f,1.81f,0,-90,1.29f,Jade);
        Arrow(10.48f,19.65f,0,-90,1.1f,Jade);
        Arrow(5.45f,46.6f,6,90,1.25f,Jade);
        Arrow(10.33f,46.6f,6,96,1.25f,Jade);
        Arrow(13.95f,44.1f,6,180,1.32f,Jade);
        for(int i=0;i<13;i++){
            float z=32+i*.76f,y=1.08f+i*.389f;
            Box(16.35f,y,z,.21f,.8f,.1f,Jade);
            if(i<12)Beam(V(16.35f,y+.8f,z),V(16.35f,y+1.189f,z+.76f),.068f,Jade);
        }
        for(int i=0;i<2;i++){
            float z=i==0?18.53f:4.84f;
            Wire(V(10.2f,8.34f,z),V(16.5f,8.08f,z),.63f);
            for(int k=0;k<7;k++){
                float x=10.89f+k*.86f;
                var v=V(x,8.34f-.26f*(x-10.2f)/6.3f-.63f*Mathf.Sin(Mathf.PI*(x-10.2f)/6.3f),z);
                Triangle(v,v+V(.58f,0,0),v+V(.21f,-.72f,0),k%2==0?Jade:Amber);
            }
        }
    }
    void Course()
    {
        Slab(-14,10.5f,-7,51,0,0x2B3AA99,"봉제 골목",-1);
        
        Solid("서쪽 외벽",V(-14.2f,4,22),V(.44f,8,58));
        EastPass();
        // Each route starts in the same court. Cream caps and double chevrons mark valid grips.
        Ledge(-.8f,4.4f,8,16.2f,2.4f,"주벽",Brick);
        Ledge(4.4f,10.5f,8,16.2f,3.25f,"높은 벽",Russet);
        Ledge(-5,-.8f,8,8.42f,.9f,"넘기",Brick);
        Ledge(-5,-.8f,12.25f,17.4f,1.20f,"디딤대",0x1BF8466);
        Stripe(-2.9f,7.17f,3.6f,.094f,Amber);
        Arrow(-2.9f,6.16f,0,0,.76f,Pearl);
        Arrow(-5.21f,2.44f,0,-55,1.45f,Amber);
        Arrow(-9,4.89f,0,0,1.19f,Amber);
        Arrow(1.7f,4.57f,0,0,1.38f,Jade);
        for(int i=0;i<3;i++){
            float x=i==0?1.65f:i==1?-2.9f:6.6f,h=i==0?2.4f:i==1?1.2f:3.25f;
            float extra=i==1?1.2f:0;
            Stripe(x,16.10f+extra,3.97f,.14f,Jade,h+.015f);
            Stripe(x,15.41f+extra,3.87f,.095f,Amber,h+.012f);
            Arrow(x,14.5f+extra,h,i==2?-60:0,1,Green);
        }
        // West approach. Two turns around the projecting workshop.
        Flight(-14,-5,4.4f,0,12,.15f,.32f);
        Slab(-14,-5,8.24f,20,1.8f,Curb,"아치 쉼터");
        Slab(-8.3f,-5,10.8f,14.4f,4.16f,Brick,null,1.8f);
        Slab(-8.3f,-5,10.8f,14.4f,4.30f,Cream,null,4.16f);
        Solid("벽타기 골무공방",V(-6.65f,3.05f,12.6f),V(3.3f,2.5f,3.6f));
        for(int i=0;i<2;i++){
            float x=i==0?-8.17f:-5.13f;
            Box(x,3.08f,10.766f,.09f,1.085f,.065f,Cyan);
            Stripe(x,11.17f,.09f,.74f,Jade,4.312f);
        }
        Box(-6.65f,4.075f,10.777f,3.3f,.084f,.04f,Jade);
        Arrow(-6.67f,9.73f,1.8f,0,.9f,Jade);
        Arrow(-6.63f,13.1f,4.30f,36,1.05f,Jade);
        Stripe(-6.67f,14.04f,2.91f,.096f,Amber,4.32f);
        Slab(-14,-10.8f,17.4f,25,6.88f,Oat,"굴곡",1.8f);
        Flight(-10.8f,-5,20,1.8f,12,.15f);
        Slab(-14,-5,24.8f,32.2f,3.6f,0xCABDA2,"서편 합류");
        Arrow(-10.3f,15.5f,1.8f,56,1.2f,Amber);Arrow(-7.7f,18.45f,1.8f,0,1.15f,Amber);
        Arrow(-8,28.7f,3.6f,43,1.35f,Amber);
        Slab(-14,-10.71f,27.4f,36.95f,7.18f,Brick,"동네 상점",3.6f);
        Slab(-14,-10.7f,27.36f,36.99f,7.33f,Cream,null,7.18f);
        // Low seat wall splits the long upper flight into two walking lines.
        for(int i=0;i<15;i++){
            Box(-5.41f,3.60f+i*.16f,32.40f+.4f*i,.54f,.8f,.4f,Russet,"계단 가운데 화단");
            Box(-5.41f,4.40f+i*.16f,32.40f+.4f*i,.56f,.11f,.41f,Curb);
            if(i%2==1)Bush(-5.41f,4.6f+i*.16f,32.4f+i*.4f,.36f,.33f,.42f,0x7B963B);
        }
        // A rigid canopy; below it a collision-free recovery street.
        Slab(-5,4.35f,18.8f,24,2.4f,Jade,"청록 차양",2.25f);
        for(int i=0;i<31;i++)Box(-4.91f+.301f*i,2.399f,21.4f,.044f,.012f,5.19f,0x429A88);
        for(int j=0;j<2;j++)
        {
            float z=j==0?18.8f:24;
            Box(-.325f,2.147f,z,9.38f,.155f,.044f,0x075152);
            Stripe(-.325f,z+(j==0?.085f:-.085f),9.35f,.146f,Pearl,2.42f);
            for(int i=0;i<25;i++)Box(-4.82f+.375f*i,2.147f,z,.126f,.155f,.067f,0x9BD7BE);
            Box(4.23f,0,z+(j==0?.22f:-.22f),.19f,2.25f,.19f,Iron,"차양 기둥");
        }
        Stripe(5.95f,21.39f,.18f,2.75f,Amber,.012f);
        Arrow(6.67f,21.39f,0,-90,.78f,Jade);
        for(int k=0;k<3;k++){
            float z=20.67f+.72f*k;
            Box(4.35f,2.25f,z,.04f,.146f,.52f,Amber);
            Box(4.16f,2.402f,z,.4f,.027f,.52f,Amber);
        }
        Stripe(-2.18f,23.4f,4.95f,.115f,Amber,2.418f);
        Arrow(1.47f,20.09f,2.4f,-49,1.36f,Pearl); Arrow(-.21f,21.63f,2.4f,-49,1.1f,Pearl);
        Arrow(-2.69f,22.18f,2.4f,0,1.06f,Pearl);
        for(int j=0;j<7;j++)Diagonal(1.1f+j*.45f,23.51f,.24f,.32f,.11f,0xCB7737,2.418f);
        Arrow(2,17.47f,0,90,1.18f,Amber); Arrow(-1,25.48f,0,90,1.24f,Amber);
        Arrow(2.9f,25.48f,0,90,1.22f,Amber);Arrow(7,25.16f,0,0,1.28f,Amber);
        Ledge(-5,.43f,27.2f,32.2f,3.6f,"계단참",Russet);
        // Yellow catch marks on the near side of the empty, rail-free landing.
        for(int i=0;i<2;i++){
            float x=i==0?-4.7f:.20f;
            Stripe(x,29.59f,.09f,4.38f,Green,3.612f);
            Stripe(x+(i==0?.29f:-.29f),27.42f,.62f,.11f,Green,3.614f);
        }
        Arrow(-2.15f,30.17f,3.6f,0,1.2f,Green);
        Flight(-14,.43f,32.2f,3.6f,15,.16f);
        Slab(.43f,4.1f,30.24f,38.2f,6,Brick,"작업실");
        Slab(.43f,4.1f,30.24f,38.2f,6.17f,Cream,"작업실 가장자리",6);
        Box(2.29f,.16f,30.19f,2.82f,2.24f,.1f,Deep);
        for(int i=0;i<14;i++)Box(2.29f,.28f+i*.135f,30.126f,2.67f,.114f,.058f,0x637B78);
        Box(2.29f,2.48f,30.18f,3.24f,.44f,.098f,Green,"작업실 처마");
        Box(2.29f,3.53f,30.156f,2.8f,1.48f,.12f,Cream);
        for(int i=0;i<4;i++)Box(1.33f+i*.64f,3.58f,30.074f,.59f,1.34f,.072f,0x466475);
        for(int i=0;i<3;i++)Box(.54f,3.66f+i*.59f,33.33f+i*1.72f,.12f,.71f,.12f,Iron);
        Beam(V(.55f,4.34f,33.33f),V(.55f,5.6f,36.77f),.08f,Iron);
        Arrow(2.02f,28.39f,0,90,1.36f,Amber);
        Slab(-14,4.1f,38.2f,51,6,0x2DDC8A6,"골무마당");
        Arrow(7,28.6f,0,0,1.25f,Amber);
        Flight(4.1f,10.5f,30.2f,0,20,.18f,.32f);
        Flight(4.1f,10.5f,36.6f,3.6f,15,.16f,.32f);
        Slab(4.1f,10.5f,41.4f,51,6,0x2DDC8A6,"마당 동쪽");
        Arrow(7,42,6,-52,1.17f,Amber);
        Arrow(-8,40.3f,6,50,1.17f,Amber);
        Stripe(-1.75f,44,24.5f,.20f,Pearl,6.018f);
        for(int j=0;j<64;j++)Stripe(-13.78f+j*.38f,43.79f,.38f,.21f,j%2==0?Jade:Amber,6.022f);
        for(int i=0;i<2;i++)Box(i==0?-13.7f:10.25f,6,44,.13f,5.1f,.13f,Iron,"깃대");
        for(int i=0;i<47;i++){
            float x=-13.7f+i*.51f;var v=V(x,11.1f-.925f*Mathf.Sin(Mathf.PI*i/47),44);
            Beam(v,V(x+.51f,11.1f-.925f*Mathf.Sin(Mathf.PI*(i+1)/47),44),.021f,Iron);
            Triangle(v,v+V(.42f,0,0),v+V(.23f,-.57f,0),i%3==1?Amber:i%3==2?Pearl:Sea);
        }
        Slab(-14,10.5f,50.5f,50.9f,6.9f,Brick,"마당 끝",6);
    }
    void RunLine(){
        Slab(-7.6f,1.46f,-7.50f,-6.62f,5.8f,Russet,"틱택 연습 담장");
        Box(-3.07f,5.8f,-7.06f,9.22f,.14f,1.05f,Cream);
        Stripe(-6.15f,-9.58f,.20f,4,Amber,.016f);
        Arrow(1.43f,-9.58f,0,90,.78f,Jade);
        Stripe(-.85f,-9.585f,2.45f,2.3f,Jade,.015f);
        foreach(int side in new[]{-1,1}){
            Stripe(-.85f+side*1.19f,-9.585f,.075f,2.3f,Cream,.022f);
            Stripe(-.85f,-9.585f+side*1.115f,2.45f,.07f,Cream,.022f);
        }
        Arrow(-.95f,-9.585f,.012f,90,.83f,Cream);
        for(int s=0;s<2;s++){
            float z=s==0?-7.50f:-11.67f,sign=s==0?-1:1;
            int accent=s==0?Cyan:Amber;
            Box(-3.07f,0,z+sign*.015f,9.04f,.32f,.03f,Deep);
            Box(-4.66f,.82f,z+sign*.012f,1.76f,.75f,.023f,Jade);
            Box(-4.66f,1.57f,z+sign*.014f,1.76f,.066f,.026f,accent);
            for(int i=0;i<5;i++){
                float x=-7+1.8f*i;
                if(i==1)Box(-4.66f,1.145f,z+sign*.033f,.48f,.13f,.025f,accent);
                if(i%2==0){
                    Box(x,3.67f,z+sign*.04f,2.21f,1.26f,.08f,Iron);
                    for(int j=0;j<3;j++)Box(x-.69f+j*.69f,3.756f,z+sign*.095f,.635f,1.08f,.04f,(i+j)%3==0?Oat:Sky);
                    Box(x,3.58f,z+sign*.09f,2.38f,.10f,.22f,Stone);
                }
            }
            for(int i=0;i<9;i++)Stripe(-7+i,z+sign*.55f,.6f,.11f,accent,.016f);
        }
    }
}
