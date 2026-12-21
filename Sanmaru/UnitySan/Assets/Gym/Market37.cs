using UnityEngine;
sealed partial class TailorStreet {
    void Gate37(){
        Frame(-20.09f,0,-14.52f,0);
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
    
    void Stall37(float x,float z,int k,float a){
        Frame(x,0,z,a);
        int dye=k%3==1?0xBF3F28:k%3==2?0x287D72:0xDA8E25;
        // An awning has a load-bearing surface for vaults from the carts.
        Frame(x,2.62f,z,a);
        ClothRoof(0,1.72f,5.2f,3.56f,11,dye,Light,.27f);
        var awn=Bound("시장 차양",0,-.222f,-.06f,5.21f,.165f,3.55f);
        awn.transform.rotation=rot*Quaternion.Euler(-4.34f,0,0);thin36.Add(awn);
        Frame(x,0,z,a);
        for(int s=-1;s<=1;s+=2)for(int i=-1;i<=1;i+=2)Mass("가판 기둥",s*2.42f,i*1.46f,.093f,.087f,0,2.5f,Loom);
        Block("진열대",-2.17f,2.17f,-1.46f,.55f,.01f,.93f,Grain|0x9C6441);
        for(int j=0;j<10;j++)for(int i=0;i<2;i++){
            float u=-1.83f+.399f*j;
            Roll(u,.99f+i*.31f,-1.39f,.173f,1.59f,Dyes[(k+i*3+j)%7]);
        }
        Bound("원단 꾸러미",0,1.17f,-.51f,4.01f,.49f,1.83f);
        Lamp37(.3f,2.53f,-1.39f);
        Frame();
    }
    void Market37(){
        Stall37(-12.7f,-18.43f,0,-119);Stall37(-13.19f,-24.3f,1,-81);
        Stall37(1,-19.01f,2,84);Stall37(4.8f,-23.25f,3,23);
        Villa37(-19.1f,-22.44f,6.49f,7.8f,4.4f,3,2,false,0,true);
        Villa37(-27.56f,-25.46f,7.49f,6.58f,5.84f,-8,5,false,0,true);
        Villa37(-35.46f,-25.24f,5.02f,8.5f,6.29f,6,1,true);
        Villa37(33.34f,-25.08f,7.56f,8.54f,4.41f,-5,4,true);
        Villa37(22.28f,-26.97f,8.7f,5,4.59f,4,2,false,0,true);
        // Mobile stock pile at the shophouse. Run, vault, jump onto the metal canopy.
        Block("운반수레",1.41f,4.62f,-15.88f,-14.38f,.06f,1.04f,Grain|Wood);
        for(int k=0;k<7;k++)Roll(1.76f+k*.414f,.78f,-15.97f,.185f,1.31f,Dyes[k%6]);
        for(int s=-1;s<2;s+=2){
            Line(V(3+1.16f*s,.229f,-15.91f),V(3+1.16f*s,.229f,-16.04f),.22f,Loom,10);
        }
        Floor37("청록 차양",.11f,6.25f,-13.95f,-10.08f,2.43f,Metal|0x458C7C);
        for(int j=0;j<27;j++)B(.21f+j*.228f,2.436f,-12.02f,.026f,.042f,3.81f,0x9CBEA5);
        for(int j=0;j<2;j++)Block("차양 받침",.28f+j*5.6f,.4f+j*5.6f,-13.81f,-13.67f,0,2.27f,Loom);
        Vine36(V(-14,7.99f,-10.216f),2.6f,3.26f);Vine36(V(10.38f,8.53f,-10.23f),2.14f,3.1f);
        for(int i=-1;i<=1;i+=2){
            float x=-6+10.34f*i;
            Line(V(x,0,-17.57f),V(x,8.07f,-17.57f),.116f,Slate,9);
            B(x,7.49f,-17.57f,1.34f,.1f,.12f,Loom);
            Bound("전신주",x,4,-17.57f,.24f,8,.24f);
        }
        Cable(V(-16.34f,7.61f,-17.57f),V(4.34f,7.61f,-17.57f),1.24f,.022f,Ink,true);
        Cable(V(4.34f,7.97f,-17.57f),V(21.3f,8.23f,-2),1.83f,.022f,Ink);
        Frame();
    }
    void Beyond37(){
        // Off-map buildings close the skyline like a continuous neighbourhood.
        Frame();
        Block("후면 비탈",-38,38,30,32,0,7.2f,Stone36|0xBA9670);
        Bound("산마루 뒤",0,12,31.77f,80,28,.5f);
        Bound("남문 뒤",0,12,-29.92f,80,28,.28f);
        BorderLots37();
        for(int j=-12;j<=12;j++){
            float h=Rand(2.6f,5.19f),x=j*3.64f;
            var pt=V(x,9.5f,35.85f+Rand(-.36f,.54f));
            Orb(pt,V(4.7f,h,5.07f),j%2==0?0x968577:0x897B74,8);
            Orb(pt+V(-.6f,2,2),V(4.5f,h,6),0xB49D86,7);
            if(j%4!=1)Persimmon36(x,8.55f+h*.49f,33.8f,Rand(.69f,1.06f),false);
        }
        for(int s=-1;s<=1;s+=2)for(int j=0;j<4;j++){
            if(s<0&&(j==1||j==2))continue;
            var pt=V(4+(s<0?8.17f:12.06f)*s+1.02f*s*j,7.12f,19.71f+3.21f*j);
            Orb(pt,V(2.3f,2.01f+j*.74f,2.26f),j%2==0?0xAC8A78:0x90786E,7);
            Bound("화강암",pt.x,pt.y+1,pt.z,2.9f,2.08f+j*.73f,2.8f);
            if(j==2)Persimmon36(pt.x,9.07f,pt.z,1.06f,false);
        }
        Flush("채석장");
        // Second tier of roofs continues beyond the map edge.
        for(int j=-6;j<=6;j++){
            Frame(j*7.25f+Rand(-.5f,.6f),0,-42.1f+Rand(-.5f,.3f),Rand(-18,18));Border37(Rand(2.8f,5.2f),j+8,7.36f,7.64f);
        }
        Frame();Flush("남문 너머");
        for(int j=0;j<86;j++){
            float a=j*2.39996f;
            float x=Mathf.Cos(a)*Rand(58,94),z=Mathf.Sin(a)*Rand(55,80);
            if(z< -22)z-=30;
            float y=Rand(7,19)+z*.108f;
            if(z>16){
                Orb(V(x,-5,z-1),V(17,Rand(21,32),15),j%2==0?0x6B7569:0x476A6F,9);
                if(j%5!=0)continue;
            }
            float width=Rand(6,11),depth=Rand(6,12);
            B(x,(y-10)*.5f,z,width,y+10,depth,j%3==0?0xCDA58D:j%3==1?0x98ACB2:0xC69D93);
            for(float t=2;t<y;t+=3){
                B(x,t,z,width+.06f,.89f,depth+.06f,0x5A6E70);
                B(x,t-.53f,z,width+.18f,.17f,depth+.18f,Cloud);
            }
            B(x,y,z,4,1.53f,5,0x9F988B);
        }
        B(0,-3.51f,0,180,3,185,0x907468);
    }
}
