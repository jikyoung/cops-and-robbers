using UnityEngine;
sealed partial class TailorStreet {
    void Villa37(float x,float z,float w,float d,float top,float yaw,int k,bool tile=false,float ground=0,bool tank=false,bool kickWall=false){
        int[] dyes={0xE4C48C,Brick36|0xBA6747,0xE2A283,0xA6BFB1,Brick36|0x9D513D,0xE5D3AF,0xB98A72};
        int roof=k%3==1?0x77ADA0:k%3==0?0x8DB79F:0x81BBAA;
        float h=top-ground;
        Frame(x,ground,z,yaw);
        Block("주택",-w/2,w/2,-d/2,d/2,-.23f,h-.13f,dyes[k%7]);
        Block("지붕",-w/2-.037f,w/2+.037f,-d/2-.037f,d/2+.037f,h-.13f,h,tile?Slate:(Roof36|roof));
        B(0,h-.143f,0,w+.14f,.14f,d+.14f,tile?0x584339:0xF7DEBA);
        if(h>2.6f){
            float a=-d*.5f-.06f;
            float dx=w*.27f*(k%2==0?1:-1);
            if(!kickWall){
            B(dx,1.106f,a,1.51f,2.21f,.109f,k%3==1?Deep:k%3==0?Blue37:0x7C3D25);
            B(dx,1.73f,a-.058f,1.29f,.6f,.052f,Glass|Sky);
            B(dx+.51f,1.07f,a-.10f,.062f,.26f,.052f,Light);
            B(dx-.9f,1.54f,a-.041f,.29f,.2f,.046f,0x264C92);
            Window(-dx*.78f,1.64f,a,Mathf.Min(w*.33f,2.2f),1.13f,true);
            B(dx,2.275f,a-.2f,1.86f,.097f,.56f,0x714D3D);
            Pipe(w*.466f,.01f,h-.28f,a,Metal|Copper);
            }else{
                B(0,.18f,a+.046f,w,.36f,.045f,Stone36|0xAE8561);
                B(-1.78f,1.4f,a+.052f,2.62f,.104f,.022f,Enamel|Honey);
            }
            if(h>4.98f)for(int j=-1;j<=1;j+=2)Window(w*.235f*j,h-1.39f,a,w*.32f,1.42f);
            if(k%3==0&&h>3.36f)AC(.04f,h-.68f,a);
            for(int s=-1;s<=1;s+=2){
                Frame(x,ground,z,yaw-90*s);origin+=rot*Z*(-w/2);
                Window(0,1.6f,-.08f,Mathf.Min(d*.53f,2.21f),1.28f);
                if(h>5.5f)Window(d*.18f,h-1.4f,-.08f,d*.32f,1.32f,true);
            }
            Frame(x,ground,z,yaw);
        }
        if(tile){
            float r=Mathf.Min(d*.27f,1.45f);
            for(int s=-1;s<=1;s+=2){
                var a=V(-w*.5f-.25f,h+.044f,s*(d*.5f+.31f));var b=a+X*(w+.5f);
                var mid=V(a.x,h+r,0);var tip=V(b.x,h+r,0);
                Q(a,b,tip,mid,Slate);Q(mid,tip,b,a,Slate);
                // Close both faces of both gables, including the underside of the eaves.
                var foot=V(a.x,a.y,0);var end=V(b.x,b.y,0);
                Q(a,mid,foot,a,Slate,true);Q(a,foot,mid,a,Slate,true);
                Q(b,end,tip,b,Slate,true);Q(b,tip,end,b,Slate,true);
                Line(a,mid,.077f,Slate,6);Line(b,tip,.077f,Slate,6);
                B(0,h+.008f,s*(d*.25f+.155f),w+.5f,.072f,d*.5f+.31f,0x423D3B);
                B(0,h+.043f,s*(d*.5f+.30f),w+.56f,.14f,.11f,Slate);
                for(float f=0;f<=w+.51f;f+=.23f){
                    float bend=Mathf.Pow((f/(w+.5f))-.5f,2)*.63f;
                    Line(a+X*f+Y*bend,mid+X*f,.071f,k%2==0?0x384553:0x5B5047,5,false);
                }
                float len=(mid-a).magnitude;
                var ob=Bound("기와지붕",0,h+r*.5f+.026f,s*(d*.25f+.155f),w+.5f,.125f,len);
                Edges373.Add(ob);
                ob.transform.rotation=rot*Quaternion.Euler(s*Mathf.Atan2(r-.044f,d/2+.31f)*Mathf.Rad2Deg,0,0);
            }
            Line(V(-w*.5f-.42f,h+r+.072f,0),V(w*.5f+.42f,h+r+.072f,0),.13f,Slate,7);
        }else{
            if(tank)Tank37(-w*.28f,h,d*.24f);
            if(k%2==1&&w>5)Cloth37(.09f,h-.34f,-d/2-.44f,4,0x47498C);
            if(k%3==0&&w>5)Vine36(V(-w*.274f,h-.08f,-d*.5f-.22f),2,1.91f);
        }
        Frame();
    }
    void West37(){
        // Factory roof > crossing > terraced green roofs > tower balcony.
        Floor37("수선집 옥상",-27,-17.8f,7,14,7.6f,Roof36|0x77AF98);
        Block("수선집",-27,-20.82f,7,14,0,7.39f,Brick36|0xB67353);
        for(float y=1.6f;y<7;y+=3.32f)Window(-24.06f,y,6.89f,3.52f,1.63f,true);
        Tank37(-25.3f,7.6f,8.67f);
        Block("옥상 올라가는 집",-24.3f,-17.9f,15.75f,22.67f,4.8f,8.25f,0xD7B98D);
        Inlay(-21.1f,8.262f,19.2f,6.25f,6.76f,Roof36|0x6CB39D);
        // A third through-house connects the little yard to the factory across the narrow wall-kick lane.
        Floor37("골목집",-23,-17.95f,-4.63f,2.99f,3.75f,Roof36|Jade);
        Block("골목집 서벽",-23,-22.78f,-4.63f,2.99f,0,3.55f,0xE0AA85);
        Block("동벽",-18.18f,-17.95f,-4.63f,-.85f,0,3.55f,0xE0AA85);
        Block("동벽",-18.18f,-17.95f,1.83f,2.99f,0,3.55f,0xE0AA85);
        Block("동벽 인방",-18.18f,-17.95f,-.85f,1.83f,2.72f,3.55f,0xE0AA85);
        for(float a=-4.63f;a<2.8f;a+=7.38f){
            Block("문 왼쪽",-23,-22.32f,a,a+.23f,0,3.55f,0xE0AA85);
            Block("문 오른쪽",-19.63f,-17.95f,a,a+.23f,0,3.55f,0xE0AA85);
            Block("인방",-22.32f,-19.63f,a,a+.23f,2.79f,3.55f,0xE0AA85);
        }
        B(-20.96f,3.13f,-4.82f,3.16f,.54f,.16f,Red);
        Text("산 마 루    수 선", -20.96f,3.13f,-4.92f,.312f,Light);
        BoltShelf(-18.86f,-2.64f,0,90,6,4);Lamp37(-20.9f,3.5f,-1);
        Inlay(-20.46f,.016f,-.81f,4.81f,7.33f,12<<24|0xBE916B);
        GardenTub(-18.73f,0,-5.09f,.33f);
        Inlay(-20.47f,3.76f,-.82f,4.91f,7.44f,Roof36|Jade);
        Window(-18.81f,1.61f,-4.69f,1.24f,1.37f,true);
        // Eye-readable staggered brick lips on the two opposing walls of a narrow lane.
        for(int i=0;i<4;i++){
            float h=1.26f+1.31f*i;
            float x=i%2==0?-17.61f:-16.31f,z=-3.12f+i*1.29f;
            Floor37("벽턱",x-.36f,x+.36f,z-.84f,z+.84f,h,0xD69B60);
            Inlay(x,h+.014f,z,.62f,1.04f,Honey);
        }
        Block("벽차기 상단",-17.9f,-16.1f,2,3.01f,0,6.1f,Stone36|0xC3835C);
        Floor37("벽차기 긴 턱",-17.71f,-16,4.61f,5.91f,7.35f,Grain|Wood);
        Block("돌아가는 옥상",-15.9f,-6.75f,23.68f,28,7.2f,9.19f,0xBBA988);Block("돌아가는 옥상",-15.9f,-10.85f,20.1f,23.68f,7.2f,9.19f,0xBBA988);Block("돌아가는 옥상",-7.85f,-6.75f,20.1f,23.68f,7.2f,9.19f,0xBBA988);
        Inlay(-11.32f,9.202f,25.85f,9.06f,4.16f,Roof36|0x83B49E); Inlay(-13.37f,9.202f,21.9f,4.99f,3.52f,Roof36|0x83B49E);
        // This south stair climbs from the upper path to the roof.
        Stair(-9.35f,14.18f,4.8f,0,3,8.8f,22,true,1);Block("계단참",-10.85f,-7.85f,22.98f,23.68f,7.2f,9.19f,Roof36|0x83B49E);
        Inlay(-6.99f,9.214f,24.6f,.23f,2.36f,Honey);
        Tank37(-14.7f,9.2f,26.23f);
        Villa37(-28.08f,18.27f,5.34f,5.8f,9.7f,4,4,false,4.8f,true);
        Villa37(-32.1f,25.6f,8.97f,7.07f,12.38f,-8,1,true,7.2f);
        Villa37(-22.08f,26.8f,8.31f,6.23f,11.2f,3,3,false,7.2f,true);
        Villa37(-29.02f,4.8f,3.69f,5.81f,5.7f,0,5);
        Villa37(-25.7f,.01f,4.6f,3.9f,4.27f,-4,4,true);
        Villa37(-32.61f,-3.38f,7.09f,6.98f,5.76f,8,2,true);
        Villa37(-34.94f,-12.64f,5.4f,6.6f,4.17f,-11,0,false,0,true);
        Villa37(-26.56f,-17.42f,7.7f,4.28f,3.87f,4,5,true);
        Villa37(-35.04f,8.6f,2.03f,8.1f,6.5f,0,6);
        // Persimmon yard opens to the west lane, west factory door, and market.
        var heart=V(-22.4f,.02f,-10.06f);
        Line(heart,heart+Y*.32f,2.22f,Stone36|0xC89D7B,24);
        Bound("감나무 돌담",heart.x,.184f,heart.z,3.89f,.368f,3.91f);
        Bound("감나무",heart.x,1.75f,heart.z,1.14f,3.5f,1.22f);
        Persimmon36(heart.x,.33f,heart.z,1.24f,true);
        for(int j=0;j<12;j++){
            var p=heart+Quaternion.Euler(0,j*30,0)*Z*2.23f;
            Frame(p.x,0,p.z,30*j);Mass("화단",0,0,1.17f,.34f,0,.48f,Stone36|0xC79E83);
        }
        Frame();
        for(int i=0;i<230;i++){
            var pt=heart+V(Rand(-5.6f,4.3f),-.004f,Rand(-4.2f,4.6f));
            var r=Quaternion.Euler(0,Rand(0,180),0);Plane(pt,X*.06f,-Z*.07f,i%3==0?Honey:Persimmon);
        }
        Gate37();
        Block("담",-29.7f,-22.18f,-14.43f,-14.05f,0,1.09f,Stone36|0xB89474);
        Block("담",-28.8f,-28.34f,-11,-6.17f,0,1.27f,Stone36|0xCB9977);
        Block("뜀돌",-28.6f,-26.5f,-11,-9.72f,0,.93f,Grain|0xC8975B);
        Block("보조 발판",-27.1f,-25.12f,-14.01f,-12.41f,0,2.13f,0xC28849);
    }
    void East37(){
        Block("전망대 윗집",21,31.66f,23.6f,30,7.2f,15.56f,Brick36|0xAB6047);
        Inlay(26.33f,15.578f,26.8f,10.51f,6.21f,Roof36|0x9CBC99);
        for(int j=0;j<2;j++)for(int i=0;i<3;i++)Window(22.57f+3.49f*i,8.73f+j*3.63f,23.51f,2.5f,1.63f,j==1);
        Villa37(28.27f,28.1f,4.14f,3.28f,18.51f,0,5,true,15.56f);
        Fence(V(25.39f,15.56f,23.71f),V(31.5f,15.56f,23.71f),Iron);
        Villa37(19,20.86f,5.57f,3.24f,11.6f,5,2,true,7.2f);
        Villa37(29.52f,19.84f,6.34f,6.12f,10.62f,1.3f,0,true,4.8f,false,true);
        Villa37(35,25.26f,5.2f,7.99f,13.89f,-4,1,false,7.2f,true);
        Villa37(35.86f,8.45f,3.95f,9.82f,6.31f,0,6,true);
        Villa37(35.65f,-2.22f,4.01f,6.73f,4.8f,0,0,false,0,true);
        Villa37(31.5f,-9.23f,7.12f,4.79f,4.07f,-11,4,true);
        Villa37(24.12f,-7.04f,5.61f,5.03f,3.62f,6,2,false,0,true);
        Villa37(33.6f,-16.34f,8.34f,4.31f,5.96f,0,3,false,0,true);
        Villa37(24.23f,-17.6f,8.4f,6.63f,5.41f,-8,0,true);
        Villa37(13.19f,-19.47f,6.9f,6.12f,4.08f,9,1,false,0,true);
        Stair(13.3f,-29.47f,0,0,2.4f,6.65f,20,true);
        for(int j=0;j<3;j++)Block("쪽빛길 발판",24+j*.82f,26.3f+j*.82f,-12.39f+j*.75f,-11.59f+j*.75f,0,.8f*(j+1),Wood|Grain);
    }
}
