using UnityEngine;
sealed partial class TailorStreet {
    void Cloth37(float x,float y,float z,int n,int dye){
        float width=n*1.09f;
        for(int i=-1;i<=1;i+=2)Line(V(x+i*width*.5f,y-.37f,z+.55f),V(x+i*width*.5f,y+.11f,z),.034f,Loom);
        Line(V(x-width*.5f,y,z),V(x+width*.5f,y,z),.025f,Loom);
        for(int i=0;i<n;i++){
            var a=V(x-width*.5f+i*1.09f+.096f,y,z);
            float len=Rand(.92f,1.94f);
            int c=Cloth|(i%3==0?Light:i%3==1?dye:0xB8CBC6);
            Vector3 F(float u,float v)=>a+V(u*.91f+v*.108f,-v*len,-Mathf.Sin(19*u)*.068f-.24f*v+.061f*Mathf.Cos(7*v));
            for(int j=0;j<10;j++)for(int k=0;k<4;k++){
                float u=j*.1f,v=k*.25f;
                Q(F(u,v),F(u+.1f,v),F(u+.1f,v+.25f),F(u,v+.25f),c);
                Q(F(u,v),F(u,v+.25f),F(u+.1f,v+.25f),F(u+.1f,v),c);
            }
        }
    }
    void Tank37(float x,float top,float z){
        Block("저수조",x-.74f,x+.74f,z-.74f,z+.74f,top,top+.24f,Loom);
        Line(V(x,top+.24f,z),V(x,top+1.96f,z),.737f,Light,20);
        for(int j=0;j<5;j++)Line(V(x,top+.44f+j*.31f,z),V(x,top+.484f+j*.31f,z),.75f,0xD1BEA3,18);
        Line(V(x,top+1.94f,z),V(x,top+2.07f,z),.39f,Deep,12);
        Bound("물탱크",x,top+1.16f,z,1.4f,1.79f,1.4f);
        Pipe(x+.777f,top,1.8f,z,Metal|Slate);
    }
    void Dye37(){
        ShortSpan(12,19,5,4.8f,2.6f);
        Stair(17.35f,-8,0,0,2.7f,10,24,false,2,Grain|0x926642);
        Landing37(16,19,2,3.7f,4.8f);Fence(V(16.06f,4.8f,2),V(16.06f,4.8f,3.68f));
        // Two-storey through-house. Street and bridge both have a second exit.
        Floor37("염색집 2층",19,30,-2,12.72f,4.8f,Grain|0xBC9269);
        Floor37("뒷문 문턱",19,24.81f,12.72f,13,4.8f,Grain|0xBC9269);
        Floor37("염색집 옥상",19,25.31f,-2,13,8.8f,Roof36|0x84BEA8);
        Floor37("염색집 옥상",25.31f,28.34f,-2,2,8.8f,Roof36|0x84BEA8);
        Floor37("염색집 옥상",28.34f,30,-2,13,8.8f,Roof36|0x84BEA8);
        Floor37("염색집 옥상",25.31f,28.34f,10,13,8.8f,Roof36|0x84BEA8);
        Stair(26.83f,2,4.8f,0,2.82f,8,20,false,2);
        Stair(22.68f,10,8.8f,0,2.75f,13.6f,34,false,2);
        Tank37(20.58f,8.8f,3.6f);
        for(int i=0;i<2;i++){
            float y=i*4.8f,hi=i==0?4.6f:8.6f;
            Block("쪽빛",19,19.3f,-2,i==0?3.6f:1.56f,y,hi,Blue37);
            Block("쪽빛",19,19.3f,6.42f,13,y,hi,Blue37);
            Block("쪽빛",19,19.3f,1.56f,6.42f,y+3.22f,hi,Blue37);
            Block("쪽빛",29.71f,30,-2,13,y,hi,Blue37);
            Block("쪽빛",19,21.38f,12.72f,13,y,hi,Blue37);
            if(i==0)Block("쪽빛 뒷벽",24.81f,30,12.72f,13,0,8.6f,Blue37);
            if(i==0)Block("쪽빛",21.38f,24.81f,12.72f,13,y,hi,Blue37);
            Block("쪽빛",19,23,-2,-1.72f,y,hi,Blue37);
            Block("쪽빛",26.4f,30,-2,-1.72f,y,hi,Blue37);
            if(i==1)Block("쪽빛",23,26.4f,-2,-1.72f,y,hi,Blue37);
            Window(21,y+1.68f,-2.09f,2.68f,1.76f);
            Window(28.2f,y+1.68f,-2.09f,2.41f,1.76f);
            B(24.5f,hi-.18f,-2.11f,11.18f,.19f,.32f,0x244C79);
            Cloth37(21,y+2.99f,-2.83f,3,0x304A81);
            Cloth37(28.26f,y+3.21f,-2.83f,3,0x353979);
            BoltShelf(20.39f,10.1f,y,-90,11,4);
            Lamp37(24,hi,3);Lamp37(24,hi,9);
            Frame(30,y,5.45f,-90);
            for(int j=-1;j<=1;j++)Window(j*4.22f,1.84f,-.051f,2.7f,1.59f,j==0);
            Frame();
        }
        B(24.66f,3.75f,-2.34f,4.03f,.81f,.27f,Loom);
        Text("쪽 빛   염 색",24.66f,3.75f,-2.51f,.49f,Light);
        Block("세척대",26,28.2f,5.15f,9.63f,0,.82f,0x62858A);
        for(int i=0;i<3;i++){
            var q=V(27.1f,.82f,5.92f+i*1.44f);Line(q,q+Y*.12f,.71f,Light,16);
            Line(q+Y*.12f,q+Y*.14f,.56f,0x183968,16);
        }
        for(float x=20;x<30;x+=3)B(x,8.78f,-2.02f,2.99f,.17f,.14f,Cloud);
        BoltShelf(21.7f,.5f,4.8f,180,8,4);
        Inlay(23,4.82f,11.7f,2.28f,.15f,Honey);
        Floor37("뒷문 다리",21.37f,24.82f,13,15.56f,4.8f,Stone36|0xC4A989);
        for(int i=0;i<6;i++)Chevron(28.4f-i*1.86f,0,13.53f,-90,Light);
        for(int i=0;i<3;i++){
            bool blue=i==1;
            float y=1.32f+1.47f*i, z=blue?13.018f:15.542f;
            B(26.95f,y,z,2.72f,.117f,.031f,Enamel|Honey);
            for(int s=-1;s<=1;s+=2)B(26.95f+s*1.31f,y+.16f,z,.102f,.23f,.031f,Enamel|Honey);
        }
        Inlay(26.95f,4.813f,15.74f,2.65f,.19f,Enamel|Honey);
        B(22.99f,4.47f,13.97f,3.12f,.25f,.135f,Loom);
        Frame(24.84f,3.47f,13.97f,-90);
        B(0,0,0,1.68f,.52f,.12f,Deep);Text("골 목    ↑",0,0,-.074f,.31f,Light);
        Line(X*.63f+Y*.23f,X*.63f+Y*1.14f,.023f,Loom,6);
        Line(-X*.63f+Y*.23f,-X*.63f+Y*1.14f,.023f,Loom,6);
        Frame();
    }
}
