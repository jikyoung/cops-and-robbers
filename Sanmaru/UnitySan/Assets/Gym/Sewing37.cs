using UnityEngine;
sealed partial class TailorStreet {
    // Thin open mullions: views through the actual atelier, with collision on framed windows.
    void Mullions(float x,float y,float z,float w,float h,int n){
        Bound("창틀",x,y,z,w,h,.095f);
        for(int j=0;j<=n;j++)B(x-w/2+w*j/n,y,z,.072f,h,.13f,Loom);
        for(int j=-1;j<=1;j++)B(x,y+j*h*.49f,z,w,.087f,.13f,Loom);
        B(x,y-.5f*h-.07f,z,w+.2f,.136f,.32f,Lintel);
        for(int j=0;j<n;j++)B(x-w/2+(j+.5f)*w/n,y+h*.371f,z,.98f*w/n,h*.19f,.03f,Glass|0x7A826C);
    }
    void MillFace(float x,float y,float z,float w,float h,int mat,int n){
        float hh=h-.32f,d=w/n;
        B(x,y+hh*.5f,z,w,hh,.32f,mat);Bound("외벽",x,y+hh*.5f,z,w,hh,.32f);
        if(n==0)return;
        B(x,y+hh-.06f,z-.16f,w,.18f,.18f,Lintel);
        for(int i=0;i<n;i++)Window(x+d*(i+.5f)-w/2,y+hh*.54f,z-.205f,d*.69f,hh*.47f,i%2==0);
    }
    void Bench37(float x,float z,float y,float w,float d,bool machine){
        Bound(machine?"재봉틀":"재단대",x,y+.445f,z,w,.89f,d);
        B(x,y+.843f,z,w,.104f,d,Grain|0xC08A57);
        for(int i=-1;i<2;i+=2)for(int k=-1;k<2;k+=2)
            B(x+(w*.5f-.11f)*i,y+.42f,z+(d*.5f-.1f)*k,.091f,.84f,.092f,Loom);
        B(x,y+.265f,z,w*.87f,.092f,d*.86f,Grain|Wood);
        if(machine){
            B(x,y+.92f,z,.99f,.045f,.57f,Light);B(x+.26f,y+1.08f,z,.21f,.37f,.29f,Slate);
            B(x,y+1.28f,z,.82f,.19f,.28f,0x314C53);
            B(x-.34f,y+1.114f,z,.052f,.2f,.054f,Metal|Cloud);
            Line(V(x+.37f,y+1.24f,z),V(x+.5f,y+1.24f,z),.136f,Ink,10);
            Line(V(x+.74f,y+.89f,z),V(x+.74f,y+1.21f,z),.096f,Cloth|Red,8);
            Bound("재봉기",x,y+1.12f,z,.86f,.47f,.32f);
        }else{
            B(x,y+.915f,z,w*.65f,.035f,d*.8f,Cloth|0xD98151);
            for(int i=0;i<3;i++)Roll(x-.51f+i*.46f,y+.462f,z-d*.33f,.153f,1.25f,Dyes[2+i]);
        }
    }
    void BoltShelf(float x,float z,float y,float yaw,int count,int rows){
        Frame(x,y,z,yaw);float w=count*.41f;
        Block("원단장",-w/2,w/2,-.44f,.41f,0,rows*.52f,0x794731);
        for(int i=0;i<rows;i++){
            B(0,i*.52f+.07f,-.39f,w,.075f,.51f,Lintel);
            for(int j=0;j<count;j++)Roll((j+.5f)*.41f-w/2,i*.52f+.304f,-.645f,.188f,.49f,Dyes[(j+i*3)%7]);
        }
        Frame();
    }
    void Lamp37(float x,float y,float z){
        Line(V(x,y,z),V(x,y-.46f,z),.019f,Ink,4);
        Line(V(x,y-.46f,z),V(x,y-.53f,z),.27f,Deep,10);
        Line(V(x,y-.54f,z),V(x,y-.615f,z),.18f,11<<24|0xFFBE66,9);
    }
    void Workshop37(){
        int brick=Brick36|0xAD5036,inside=0xDFB37E;
        // Open shutter at -6, clear rear door at +5. First floor is traversable from three sides.
        Inlay(-2,.012f,2,28,24,12<<24|0xBB9980);
        Block("배면",-16,12,13.72f,14,0,4.6f,brick);
        Block("뒷문 왼쪽",-16,3.4f,13.72f,14,4.8f,8.55f,brick);
        Block("뒷문 오른쪽",6.6f,12,13.72f,14,4.8f,8.55f,brick);
        Block("문미",3.4f,6.6f,13.72f,14,7.94f,8.55f,brick);
        for(int i=0;i<4;i++)Window(-13+i*4.05f,6.57f,13.65f,2.97f,1.61f);
        B(5,8.18f,13.55f,3.8f,.53f,.14f,Deep);Text("전 망 대    ↑",5,8.18f,13.46f,.31f,Light);
        Block("서문",-16,-15.69f,-10,-1,0,8.56f,brick);Block("서문",-16,-15.69f,2,14,0,8.56f,brick);
        Block("서문",-16,-15.69f,-1,2,3.22f,8.56f,brick);
        // East facade, mezzanine dropout sill and the bridge door.
        Block("동문",11.71f,12,-10,-8,0,8.56f,brick);Block("동문",11.71f,12,-4.83f,14,0,2.4f,brick);
        Block("옆창",11.71f,12,-8,-4.69f,3.17f,4.63f,brick);
        Block("옆창",11.71f,12,-2.65f,14,2.4f,4.63f,brick);
        Block("철교",11.71f,12,-8,-.28f,4.8f,8.59f,brick);
        Block("창턱",11.71f,12,-.28f,3.7f,4.8f,5.39f,brick);
        Block("창 위",11.71f,12,-.28f,6.3f,7.97f,8.59f,brick);
        Block("철교",11.71f,12,6.3f,14,4.8f,8.59f,brick);
        B(11.86f,5.39f,1.7f,.4f,.08f,4,Lintel);
        Frame(11.65f,8.25f,5f,90);
        B(0,0,0,2.44f,.46f,.10f,Deep);Text("염 색 집    ↑",0,0,-.067f,.304f,Light);Frame();
        Floor37("옆창 차양",12,14.4f,-5.22f,-2.62f,1.2f,Cloth|0x218D88);
        Frame(12,0,0,-90);
        // Local X points north here. Keep every pane over brick, clear of both doors.
        for(int j=0;j<3;j++)Window(1.27f+4.22f*j,1.64f,-.051f,2.46f,1.5f);
        Window(9.73f,6.47f,-.05f,3.7f,1.73f,true);
        Frame();
        MillFace(-12.45f,0,-9.84f,7.1f,4.96f,brick,2);MillFace(4.48f,0,-9.84f,14.98f,4.96f,brick,4);
        Block("셔터 상단",-9,-3,-10,-9.66f,3.57f,4.61f,Slate);
        for(int i=0;i<9;i++)B(-6,3.62f+.113f*i,-10.06f,6,.039f,.071f,0xA39785);
        B(-6,4.87f,-10.32f,7.55f,1.06f,.29f,0x26585B);Text("청  실    봉  제",-6,4.88f,-10.487f,.68f,Light);
        for(int k=-1;k<2;k+=2){
            B(-6+k*3.36f,4.88f,-10.475f,.085f,.76f,.043f,Gold);
            Pipe(-6+k*3.16f,.03f,4.21f,-10.09f,Metal|Slate);
        }
        Block("봉제실 앞벽",-16,12,-10,-9.68f,4.8f,5.62f,brick);
        Block("봉제실 보",-16,12,-10,-9.68f,8.02f,8.6f,brick);
        for(int j=0;j<6;j++){
            float x=-16+28*(j+.5f)/6;
            Mullions(x,6.82f,-9.845f,4.11f,2.43f,5);
            Block("창 사이 기둥",x-2.32f,x-2.05f,-10.11f,-9.68f,5.6f,8.51f,brick);
            Block("창 사이 기둥",x+2.05f,x+2.32f,-10.11f,-9.68f,5.6f,8.51f,brick);
            Lamp37(x,8.54f,-10.48f);
        }
        B(-2,8.55f,-10.08f,28.2f,.22f,.34f,Lintel);
        for(int i=-1;i<=1;i+=2)Pipe(-2+13.69f*i,.12f,8.65f,-10.19f,Metal|Copper);
        // Cutting hall. Roll shelves, an offset packing room and a west door to the tree.
        for(float x=-10.2f;x<-1;x+=8.12f)Bench37(x,1.93f,0,2.43f,6.12f,false);
        BoltShelf(-15.14f,-5.46f,0,-90,14,5);BoltShelf(-12.18f,13.04f,0,0,15,5);
        BoltShelf(10.96f,10.3f,0,90,12,6);BoltShelf(4.75f,-9.11f,0,180,12,4);
        Block("실 창고",-7.4f,-7.14f,6.8f,9,0,4.6f,inside);Block("창고",-7.4f,-7.14f,11.2f,14,0,4.6f,inside);
        Block("창고",-16,-12.35f,6.8f,7.11f,0,4.6f,inside);Block("창고",-9.78f,-7.4f,6.8f,7.11f,0,4.6f,inside);
        Block("포장실",1.5f,1.8f,7.5f,8.64f,0,4.6f,inside);Block("포장실",1.5f,1.8f,11.24f,14,0,4.6f,inside);
        Block("포장실",6.47f,12,7.4f,7.7f,0,4.6f,inside);
        for(int i=0;i<4;i++)for(int j=0;j<2;j++)Lamp37(-13+i*4.7f,4.6f,-5.2f+12*j);
        Stair(-4,-4,0,90,2.65f,5,12,false,2);
        Landing37(1,12,-6.2f,-1,2.4f);
        Fence(V(1,2.4f,-6.14f),V(11.65f,2.4f,-6.14f));Fence(V(1,2.4f,-1.08f),V(6.61f,2.4f,-1.08f));
        BoltShelf(3.65f,-1.75f,2.4f,0,9,3);
        Stair(8,-1,2.4f,0,2.65f,5,12,false,2);
        // Four-sided mezzanine gallery, including a real lightwell and a stair opening.
        void Deck(float l,float r,float b,float f)=>Floor37("봉제실",l,r,b,f,4.8f,12<<24|0xC2976D);
        Deck(-16,12,-10,-1.08f);Deck(-16,-15,-1.08f,5.3f);Deck(-.5f,6.54f,-1.08f,5.3f);
        Deck(9.46f,12,-1.08f,5.3f); Deck(6.54f,9.46f,4,5.30f);Deck(-16,12,5.3f,14);
        for(int s=-1;s<=1;s+=2)Fence(V(-7.75f+s*7.22f,4.8f,-1.05f),V(-7.75f+s*7.22f,4.8f,5.3f),Deep,.9f);
        for(float z=-1.05f;z<5.4f;z+=6.35f)Fence(V(-14.98f,4.8f,z),V(-.54f,4.8f,z),Deep,.87f);
        for(int j=0;j<2;j++)for(int i=0;i<4;i++){
            float x=-6.5f+4.52f*i,z=-7.69f+j*4.54f;
            Bench37(x,z,4.8f,2.33f,1.07f,true);Lamp37(x,8.56f,z);
        }
        Block("사무실",-9.13f,-8.89f,-10,-7.73f,4.8f,8.59f,inside);
        Block("사무실",-9.13f,-8.89f,-4.96f,-2.25f,4.8f,8.59f,inside);
        Block("사무실",-16,-12.9f,-2.53f,-2.25f,4.8f,8.59f,inside);
        BoltShelf(-14.79f,-5.7f,4.8f,-90,11,4);BoltShelf(-9,12.96f,4.8f,0,22,5);
        Bench37(-4.7f,9,4.8f,5,1.9f,false);
        Stair(1,4,4.8f,0,2.45f,8,20,false,2);
        B(1,8.1f,4.06f,2.9f,.53f,.14f,Ink);Text("옥 상    ↑",1,8.1f,3.97f,.33f,Light);
        // Roof with recessed opening and three northlight windows.
        void Cap(float a,float b,float c,float d)=>Floor37("공장 옥상",a,b,c,d,8.8f,Roof36|0x72B89F,.21f);
        Cap(-16,12,-10,4);Cap(-16,-.41f,4,12);Cap(2.41f,12,4,12);Cap(-.41f,2.41f,12,14);
        Cap(-16,-.41f,12,14);Cap(2.41f,12,12,14);
        for(int j=0;j<3;j++)Northlight(-9.4f+j*5.44f,-7.06f,5.4f,10.22f);
        Fence(V(-.27f,8.8f,8.8f),V(-.27f,8.8f,11.99f));Fence(V(2.28f,8.8f,4.2f),V(2.28f,8.8f,11.99f));
        Block("옥상 낮은 담",-15.95f,11.95f,-10,-9.76f,8.8f,9.15f,0xD7B593);
        for(int j=0;j<3;j++)AC(6.41f+j*1.66f,9.22f,-8.78f);
        Bound("실외기",8,9.22f,-8.7f,4.56f,.81f,.7f);
        for(float x=-13;x<10;x+=6f)B(x,8.84f,-9.64f,3,.105f,.11f,Cloud);
        Inlay(-15.63f,8.81f,10,.24f,2.91f,Edge);
    }
    void Northlight(float x,float z,float w,float d){
        float r=2.15f,L=w/2;
        var a=V(x,8.815f,z);var b=a+V(L,r,0);var k=Z*d;var c=a+X*w;
        Q(a,b,c,a,Glass|0xB5875B,true);Q(c+k,b+k,a+k,a+k,0x49707E,true);
        Line(a,c,.105f,Loom,5);Line(b-Y*r,b,.067f,Slate,6);
        Line(a+k,c+k,.081f,Deep,5);Line(b,b+k,.078f,Cloud,6);
        for(int s=-1;s<2;s+=2){
            Vector3 v=s>0?c:a;
            if(s>0)Q(v,b,b+k,v+k,Glass|0x618498);else Q(v,v+k,b+k,b,Glass|0x7092A1);
            Line(v,b,.116f,Ink,6);Line(v+k,b+k,.092f,Deep,6);Line(v,v+k,.097f,Slate,6);
            for(int i=1;i<=8;i++){
                Line(v+k*i/9f+Y*.026f,b+k*i/9f+Y*.026f,.050f,Slate,5);
                Line(v+k*i/9f+Y*.072f,b+k*i/9f+Y*.072f,.015f,Cloud,4);
            }
            for(int i=1;i<4;i++){
                var edge=Vector3.Lerp(v,b,i/4f);
                Line(edge+Y*.034f,edge+k+Y*.034f,.045f,Deep,5);
                Line(edge,edge-Y*r*(i/4f),.044f,Slate,5);
            }
            Bound("채광창",x+L+s*L*.5f,8.8f+r*.5f,z+d*.5f,Mathf.Sqrt(L*L+r*r),.105f,d,-s*Mathf.Atan2(r,L)*Mathf.Rad2Deg);
        }
        // A closed volume under the glass, with support for a runner on either slope.
        for(int i=0;i<4;i++)Bound("채광창 하부",x+L,8.8f+r*(i+.49f)/8,z+d/2,w-L*(i+.5f)/2,r*(i+.49f)/4,d);
    }
}
