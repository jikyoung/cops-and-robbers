using UnityEngine;
sealed partial class TailorStreet {
    // Low-poly volume with paired strips. Keep the palette under the sun warm.
    void Orb(Vector3 p,Vector3 r,int col,int count=6){
        Vector3 Pt(int i,float h,float s){
            float a=i*Mathf.PI*2/count+h*.53f;
            return p+V(Mathf.Sin(a)*r.x*s,h*r.y,Mathf.Cos(a)*r.z*s);
        }
        var u=p+Y*r.y;var l=p-Y*r.y;
        for(int j=0;j<count;j++){
            var a=Pt(j,.4f,.91f);var b=Pt(j+1,.4f,.91f);var c=Pt(j,-.48f,.85f);var d=Pt(j+1,-.48f,.85f);
            Q(a,b,u,u,col,true);Q(c,d,b,a,col);Q(l,d,c,l,col,true);
        }
    }
    void Persimmon36(float x,float y,float z,float scale,bool hero){
        var p=V(x,y,z);
        int[] colors={0xA64424,0xCF4921,0xEA6425,0xFF922E,0xF9B637,0xFBD261};
        var heart=p+V(-.47f,2.12f,.06f)*scale;
        Line(p,heart,.41f*scale,Grain|0x623C31,10);
        Line(heart,heart+V(.33f,2.17f,0)*scale,.28f*scale,Grain|0x734127);
        int rays=hero?14:7;
        for(int j=0;j<rays;j++){
            float t=j*2.39996f;
            var outwards=V(Mathf.Sin(t),0,Mathf.Cos(t));
            var joint=heart+(outwards*Rand(.56f,1.23f)+Y*Rand(.64f,1.39f))*scale;
            var tip=p+(outwards*Rand(1.65f,3.53f)+Y*(4.18f+j%4*.57f))*scale;
            Line(heart,joint,scale*.197f,0x59382C,6);
            Line(joint,tip,.103f*scale,0x754333,6);
            for(int b=0;b<(hero?9:5);b++){
                var c=tip+V(Rand(-1,1),Rand(-.44f,.75f),Rand(-1,1))*scale;
                if(b<3)Line(joint,c,.054f*scale,0x6A3524,5);
                Orb(c,V(Rand(.48f,.99f),Rand(.36f,.7f),Rand(.43f,.95f))*scale,colors[(int)Rand(0,5.95f)]);
                if(!hero)continue;
                for(int i=0;i<29;i++){
                    var e=c+V(Rand(-1,1),Rand(-.59f,.64f),Rand(-1,1));
                    var f=Quaternion.Euler(Rand(0,170),Rand(0,180),Rand(0,90));
                    var a=f*X*.134f;var v=f*Y*.075f;
                    int dye=colors[(int)Rand(0,5.99f)]|Enamel;
                    Q(e-a,e+v,e+a,e-v,dye);Q(e-a,e-v,e+a,e+v,dye);
                }
                var fruit=c-Y*Rand(.43f,.86f);
                Line(fruit,c,.016f,Olive,4);
                Orb(fruit,V(.127f,.112f,.13f),0xFF6810|Enamel,7);
                Orb(fruit+Y*.102f,V(.071f,.04f,.07f),Olive);
            }
        }
    }
    void Gate36(){
        Frame(-7.68f,5.61f,.7f,90);
        for(int s=-1;s<=1;s+=2){
            Mass("솟을대문",s*1.95f,0,.32f,1.01f,0,3.15f,Grain|0x603824);
            B(s*1.95f,.27f,0,.56f,.54f,1.1f,Stone36|Cloud);
            B(s*1.95f,2.64f,0,.62f,.27f,1.37f,Grain|Wood);
            for(int j=0;j<42;j++){
                float u=(j-20.5f)*.166f,e=u*u*.038f;
                var a=V(u,3.94f+e,0);var b=V(u,3.16f+e,s*1.18f);var c=V(u,3.05f+e,s*1.76f);
                Line(a,b,.114f,Slate,8);Line(b,c,.114f,Slate,8);
                Line(c-Y*.16f,b-Y*.16f,.073f,Grain|Copper,7);
            }
        }
        B(0,2.92f,0,5.94f,.36f,1.27f,Grain|0x713726);
        B(0,3.98f,0,7.02f,.21f,.23f,Slate);
        Bound("기와",0,3.42f,0,6.8f,1.22f,2.98f);
        Frame();
    }
    void Court36(){
        Frame();Gate36();
        var p=V(-1.4f,5.61f,-.1f);
        Line(p,p+Y*.31f,2.08f,0x855739,24);
        for(int j=0;j<20;j++){
            float a=j*Mathf.PI/10;
            var dir=V(Mathf.Sin(a),0,Mathf.Cos(a));
            Frame(p.x+dir.x*2.16f,p.y,p.z+dir.z*2.16f,18*j);
            Mass("돌의자",0,0,.68f,.44f,0,.51f,Stone36|(j%2==0?0xCEA986:0xBC9074));
        }
        Frame();Bound("감나무 밑동",p.x,p.y+1.45f,p.z,1.1f,2.9f,1.08f);
        Bound("흙",p.x,p.y+.15f,p.z,3.1f,.3f,3.1f);
        Persimmon36(p.x,p.y+.29f,p.z,1,true);
        for(int i=0;i<245;i++){
            var a=V(Rand(-7,7),5.627f+Rand(0,.007f),Rand(-6,6));
            var leaf=Quaternion.Euler(0,Rand(0,180),0);
            var u=leaf*X*.093f;var v=leaf*Z*.055f;
            Q(a-u,a+v,a+u,a-v,i%3==0?Gold:0xD96728);
        }
        // Two parapets for a vault into the open court. There is a clear path down the middle.
        for(int s=-1;s<=1;s+=2){
            float x=s*6.36f;
            Mass("한옥 낮은 담",x,-5.5f,4.54f,.59f,5.6f,6.51f,Stone36|0xD3996E);
            B(x,6.462f,-5.5f,4.61f,.147f,.65f,Slate);
            Inlay(x,6.542f,-5.5f,1.2f,.17f,Edge);
        }
        // A narrow apron for sideways exits from the mill and market.
        for(int s=-1;s<2;s+=2){
            Mass("가로길",16.25f*s,6.85f,2.5f,3.7f,5.31f,5.6f,Grain|Wood);
        }
    }
    void Mill36(){
        Frame();
        Mass("원단길 공장",-21.25f,3.55f,7.5f,10.9f,.02f,5.6f,Brick36|0xB35C43);
        Inlay(-21.25f,5.61f,3.55f,7.5f,10.9f,Roof36|0x88ADA2);
        Steps(-21.25f,9,7.5f,7,20,5.6f);
        // Ground tunnel leads UNDER the enclosed passage with exits on both sides.
        Mass("통로 바닥",-21.25f,-4.67f,7.5f,5.54f,3.13f,3.5f,Slate);
        Mass("원단길 옥상",-21.25f,-4.67f,7.5f,5.54f,5.39f,5.6f,Roof36|0x648D8A);
        for(int i=0;i<=5;i++){
            float x=-24.88f+i*1.45f;
            B(x,4.46f,-7.4f,.113f,1.91f,.12f,Deep);
            if(i<5)B(x+.718f,4.44f,-7.34f,1.38f,1.86f,.061f,Glass|0x4F8896);
            if(i==0||i==5)Mass("공장 문설주",x,-7.2f,.23f,.5f,0,3.13f,Brick36|Copper);
        }
        Bound("유리창",-21.25f,4.46f,-7.35f,7.5f,1.94f,.12f);
        for(int i=0;i<4;i++){
            B(-23.83f+i*.57f,4.38f,-7.52f,.54f,2.3f+.22f*i,.045f,Cloth|(i%2==0?0x424F8B:Light));
        }
        B(-20.05f,3.38f,-7.54f,3.32f,.63f,.11f,0x823529);
        Text("청 실   봉 제",-20.05f,3.4f,-7.61f,.42f,Light);
        B(-21.25f,1.53f,-1.928f,7.27f,2.99f,.044f,0x865343);
        for(int k=0;k<4;k++){
            B(-21.25f,.25f+k*.68f,-2.24f,7.3f,.062f,.54f,Grain|Wood);
            for(int i=0;i<20;i++)Roll(-24.45f+i*.34f,.46f+k*.68f,-2.57f,.16f,.46f,Dyes[(k+i)%7]);
        }
        Bound("진열대",-21.25f,1.4f,-2.35f,7.21f,2.8f,.83f);
        Mass("재단대",-21.25f,-3.51f,3.33f,.86f,0,.89f,Grain|0x9F5B38);
        B(-21.25f,.864f,-3.51f,3.4f,.094f,.9f,Light);
        // Three deep blue sawtooth monitors on the western workshop.
        Mass("방직동",-22.05f,4.1f,5.9f,8.67f,5.6f,8.48f,Brick36|0xB85D3B);
        for(int j=0;j<3;j++){
            float x=-25+1.968f*j;
            var a=V(x,8.48f,-.235f);var b=a+V(1.968f,1.4f,0);var f=a+X*1.968f;var h=Z*8.67f;
            Q(a,a+h,b+h,b,Slate);
            Q(a,b,f,f,Glass|0x2F587C,true);Q(f+h,b+h,a+h,f+h,Slate,true);
            Q(f,b,b+h,f+h,Deep);
            Line(a,b,.087f,Light);Line(b,b+h,.063f,Light);
            Mass("채광창",x+1.48f,4.1f,.94f,8.64f,8.48f,9.53f,Deep);
            Window(x+.984f,7.12f,-.298f,1.33f,1.27f);
        }
        Frame(-25,0,3.54f,90);
        for(int j=-1;j<=1;j++)for(int y=0;y<2;y++)Window(j*3.3f,1.48f+y*2.65f,-.04f,2.45f,1.44f,true);
        Frame();
        Line(V(-24.7f,5.60f,-7),V(-24.7f,8.87f,-7),.042f,Deep);
        Line(V(-9.9f,5.6f,-4),V(-9.9f,8.87f,-4),.042f,Deep);
        Cable(V(-24.7f,8.86f,-7),V(-9.9f,8.86f,-4),.6f,.019f,Ink,true);
    }
}
