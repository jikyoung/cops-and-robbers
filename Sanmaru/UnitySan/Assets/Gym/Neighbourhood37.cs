using UnityEngine;
sealed partial class TailorStreet {
    void Touch37(){
        Frame();
        // Painted edge lines and tactile paving, in the same places as the shutter and stairs.
        Inlay(-6,.018f,-10.19f,5.95f,.20f,0x8C674F);
        for(int s=-1;s<2;s+=2){
            float x=-6+s*2.71f;
            Inlay(x,.021f,-11.43f,.084f,2.53f,Honey);
            B(x,.49f,-10.064f,.194f,.97f,.21f,Loom);
            for(int i=0;i<3;i++)B(x,.21f+i*.265f,-10.073f,.20f,.146f,.22f,Honey);
        }
        for(int k=0;k<26;k++)Inlay(-8.85f+k*.226f,.027f,-10.2f,.041f,.18f,Ink);
        for(int j=0;j<8;j++)Inlay(-8.26f+.642f*j,.022f,-21,.357f,.09f,0xCEB59C);
        for(int j=0;j<6;j++){
            var p=V(-3.44f-j*1.03f,4.032f,-10.18f);
            B(p.x,p.y,p.z,1.026f,.09f,.31f,Light);
            Line(p,p+V(.12f,-.57f,-1.17f),.045f,Loom,6);
        }
        for(int j=0;j<36;j++){
            var p=V(-9.11f+j*.178f,4.07f,-10.16f);
            var q=p+V(0,-.61f,-1.31f);
            Line(p,q,.113f,j%2==0?Slate:0x546370,6);
            Line(q-X*.1f,q+X*.1f,.068f,0x9D5E3E,6);
        }
        var cap=Bound("셔터 지붕",-6,3.77f,-10.81f,6.38f,.186f,1.44f);
        cap.transform.rotation=Quaternion.Euler(-25,0,0);thin36.Add(cap);
        Inlay(14.26f,1.214f,-3.94f,.20f,2.36f,Honey);Inlay(11.84f,2.414f,-3.85f,.17f,1.88f,Honey);
        Chevron(13.3f,1.202f,-3.94f,-90,Light);
        Frame(12.09f,4.7f,-3.85f,-90);
        B(0,0,0,2.27f,.29f,.122f,Deep);Text("분 류 대",0,0,-.076f,.21f,Light);
        Frame();
        ClothCart(-10.92f,-12.58f,-22,3);ClothCart(-1.21f,-11.26f,14,1);
        for(int i=0;i<5;i++){
            GardenTub(-15.19f+i*.69f,0,-10.71f,Rand(.196f,.35f));
            GardenTub(8.38f+i*.62f,0,-10.67f,Rand(.18f,.35f));
        }
        BoltShelf(-12.27f,-9.18f,0,180,10,4);BoltShelf(-1.36f,-9.11f,0,180,7,4);
        // Stop solid shelves short of the side door.
        B(-4.02f,3.94f,-4.08f,.048f,1.33f,.076f,Ink);
        B(-4.02f,3.26f,-4.08f,.114f,.6f,2.64f,Ocean);
        Frame(-4.09f,3.26f,-4.08f,90);Text("2층   봉제실",0,0,-.013f,.324f,Light);Frame();

        Inlay(7.95f,2.415f,-2.03f,2.43f,.086f,Honey);Chevron(7.95f,2.41f,-2.53f,0,Honey);
        Chevron(-5.61f,.02f,-4,90,Light);Chevron(5,4.814f,11.86f,0,Light);
        Inlay(1,4.817f,3.53f,2.26f,.08f,Honey);Chevron(1,4.814f,2.87f,0,Honey);
        Inlay(-21.87f,7.618f,13.81f,2.78f,.18f,Honey);Inlay(-18.1f,8.267f,21.19f,.184f,2.06f,Honey);
        Fence(V(-15.91f,8.8f,-9.88f),V(-15.91f,8.8f,-4.52f),Deep,.56f);
        Fence(V(11.92f,8.8f,-8.76f),V(11.92f,8.8f,-1.81f),Deep,.56f);
        Fence(V(-13.1f,8.8f,13.92f),V(-7.93f,8.8f,13.92f),Iron,.69f);
        Fence(V(21.43f,15.56f,29.56f),V(26.21f,15.56f,29.56f));
        Fence(V(19.1f,8.8f,-1.9f),V(22.1f,8.8f,-1.9f),Deep,.68f);
        for(int j=0;j<7;j++){
            GardenTub(-14.94f+j*.74f,8.81f,-9.24f,Rand(.195f,.34f));
            GardenTub(21.49f+j*.681f,15.57f,29.16f,Rand(.21f,.39f));
        }
        Frame(29.34f,8.8f,5.24f,90);
        for(int i=0;i<5;i++)GardenTub(i*.94f,0,0,Rand(.25f,.378f));
        Frame();
        // A guarded edge on the raised path, with open approaches to both sets of steps.
        Fence(V(-7.72f,7.2f,19.12f),V(2.75f,7.2f,19.12f),Deep,.71f);
        Fence(V(7.32f,7.2f,19.12f),V(12.16f,7.2f,19.12f),Deep,.71f);
        Fence(V(-30.17f,4.8f,14.11f),V(-26.93f,4.8f,14.11f),Deep,.73f);
        Window(-21.1f,6.45f,15.69f,3.47f,1.22f,true);
        for(int i=0;i<2;i++)Window(-14.73f+i*2.58f,8.21f,20.04f,1.75f,.9f,i==1);
        Vine36(V(-20.88f,8.1f,15.49f),2.31f,1.89f);
        Vine36(V(-13.85f,9.09f,19.88f),1.46f,1.45f);
        B(23.44f,8.41f,-2.16f,7.32f,.155f,.257f,Light);
        Fence(V(22.12f,8.8f,-1.9f),V(28.83f,8.8f,-1.9f),Deep,.68f);
        B(24.61f,6.39f,-2.33f,3.84f,2.11f,.18f,Ink);
        Window(24.61f,6.39f,-2.45f,3.62f,1.98f);
        Cloth37(24.63f,7.51f,-2.88f,3,0xE8C08F);
        for(int j=0;j<4;j++){
            float x=3.49f+j*1.95f;
            BoltShelf(x,12.81f,0,0,4,4);
        }
        B(-2,3.68f,13.62f,6.37f,.71f,.14f,Deep);Text("청실봉제     ·     원단 창고",-2,3.68f,13.53f,.37f,Light);
        Flush("작업대와 지붕 정원");
        // Autumn trees break up the long views between neighbouring walls.
        Autumn37(-29.82f,0,-7.58f,1.03f);Autumn37(-27.87f,0,10.24f,.93f);
        Autumn37(-25.81f,4.8f,15.14f,.75f);Autumn37(-16.8f,7.2f,24.11f,.89f);
        Autumn37(-4.86f,7.2f,21.14f,.63f);Autumn37(11.97f,7.2f,23.83f,.96f);
        Autumn37(30.8f,0,-5.96f,.936f);Autumn37(29.92f,4.8f,21.39f,.73f);
        Autumn37(34.55f,0,-10.48f,1.04f);Autumn37(8.81f,0,-21.31f,.68f);
        Autumn37(20.63f,0,-13.06f,.68f);Autumn37(-27.99f,0,-21.24f,.77f);
        Autumn37(-13.21f,0,-15.31f,.71f);
        Flush("감나무 골목");
    }
}
