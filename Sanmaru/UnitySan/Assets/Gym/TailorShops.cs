using UnityEngine;
sealed partial class TailorStreet {
    void Workbench(){
        // The original 0.97 m solid stays in charge of the hand plant.
        Frame(2.95f,0,-3.23f,90);
        B(0,.51f,0,3.36f,.08f,.28f,Grain|Wood);
        for(int j=0;j<3;j++){
            float x=(j-1)*1.08f;
            B(x,.67f,-.1f,1.05f,.228f,.27f,Grain|(j==1?0xBB7046:0xCD8954));
            B(x,.687f,-.25f,.21f,.054f,.033f,Metal|Ink);
            for(int i=-1;i<=1;i+=2)B(x+i*.432f,.67f,-.242f,.028f,.027f,.014f,Gold);
        }
        for(int i=-1;i<=1;i+=2){
            float x=1.66f*i;
            B(x,.425f,-.20f,.075f,.83f,.066f,Deep);
            B(x,.075f,0,.16f,.13f,.49f,Metal|Ink);
            Line(V(x,.11f,-.17f),V(x-i*.47f,.54f,-.175f),.038f,Ocean,5);
            B(x,.894f,-.274f,.19f,.14f,.054f,Metal|Gold);
            Disk(x,.89f,-.304f,.019f,.019f,Deep);
        }
        for(int k=0;k<7;k++){
            float x=-1.26f+k*.42f;
            for(int j=0;j<3;j++)
                B(x,.222f+j*.082f,0,.384f,.077f,.37f,Cloth|Dyes[(j*2+k)%7]);
            B(x,.33f,-.19f,.061f,.24f,.019f,Light);
        }
        B(0,.842f,-.24f,3.14f,.029f,.065f,Metal|Light);
        for(int j=-15;j<=15;j++)Face(j*.09f,.91f,-.277f,.011f,j%5==0?.085f:.039f,Light);
    }
    void Roll(float x,float y,float z,float r,float len,int c){
        var p=V(x,y,z);Line(p,p+Z*len,r,c|Cloth,12);
        Disk(x,y,z-.006f,r*.85f,r*.85f,Light,0,14);
        Disk(x,y,z-.011f,r*.80f,r*.80f,c,0,14);
        Disk(x,y,z-.016f,r*.39f,r*.39f,Cloud,0,12);
        Disk(x,y,z-.021f,r*.26f,r*.26f,Ink,0,12);
    }
    void FabricCart(){
        Frame(8.94f,0,-3.23f,90);
        for(int s=-1;s<=1;s+=2){
            B(0,.15f,s*1.91f,3.58f,.27f,.06f,Metal|Ink);
            for(int k=0;k<9;k++){
                float x=(k-4)*.37f;
                if(s<0){
                    Roll(x,.49f,-1.948f,.169f,.16f,Dyes[(k+4)%7]);
                    Roll(x,.847f,-1.951f,.169f,.16f,Dyes[k%7]);
                }
                B(x,1.043f,1.91f*s,.366f,.08f,.052f,Wood|Grain);
            }
            for(int j=-1;j<=1;j+=2){
                B(1.665f*j,.676f,1.941f*s,.085f,.89f,.05f,Deep);
                B(1.18f*j,.67f,1.96f*s,.064f,.92f,.025f,Light);
                B(1.18f*j,.64f,1.976f*s,.077f,.071f,.019f,Metal|Ink);
                B(1.18f*j,1.149f,.1f,.064f,.006f,3.68f,Cloud);
                Line(V(j*1.52f,.18f,1.95f*s),V(j*1.52f,.18f,1.99f*s),.165f,Black,12);
                Disk(j*1.52f,.18f,-2.001f,.071f,.071f,Cloud,0,12);
            }
            B(s*1.824f,.67f,0,.05f,.09f,3.72f,Metal|Deep);
        }
        B(0,.28f,-1.977f,3.54f,.067f,.051f,Wood|Grain);
        B(0,.69f,-1.981f,.84f,.204f,.031f,Deep);
        Text("산마루   원단",0,.697f,-2.003f,.134f,Light);
    }
    // Canvas panels have an actual pitch, a bound seam and a rounded valance.
    void ClothRoof(float y,float z,float w,float depth,int n,int a,int b,float fall=.28f){
        for(int i=0;i<n;i++){
            float x=-w*.5f+w*(i+.5f)/n,r=w*.5f/n;
            int c=(i%2==0?a:b)|Cloth;
            var p=V(x,y-fall*.5f,z-depth*.5f);var f=V(0,fall,depth)*.5f;
            Plane(p,-X*r,f,c);Plane(p-Y*.019f,X*r,f,c);
            B(x,y-fall-.083f,z-depth,2*r,.177f,.035f,c);
            Disk(x,y-fall-.163f,z-depth-.021f,r,.083f,c,0,14);
        }
        B(0,y-fall-.011f,z-depth-.025f,w,.035f,.019f,Light);
        for(int i=-1;i<2;i+=2){
            float x=(w*.5f-.07f)*i;
            Line(V(x,y-.73f,z),V(x,y-fall-.03f,z-depth),.027f,Ink);
            Line(V(x,y,z),V(x,y-fall-.03f,z-depth),.034f,Ink);
        }
    }
    void DyeHouse(){
        // Three old frames on the end of the dye room become a glass display and open shelves.
        Frame(6.82f,0,-6.575f,90);
        B(0,.225f,-.05f,2.97f,.19f,.088f,Deep);
        for(int j=-1;j<=1;j++){
            float x=j*.92f;
            B(x,1.35f,-.09f,.84f,1.745f,.063f,Grain|Wood);
            Face(x,1.35f,-.126f,.757f,1.641f,Glass|0x335961);
            for(int k=0;k<4;k++){
                float h=.645f+k*.321f;
                for(int i=0;i<3;i++)Roll(x+(i-1)*.244f,h+.039f,-.148f,.109f,.04f,Dyes[(k+i+j+7)%7]);
                B(x,h-.089f,-.139f,.779f,.025f,.062f,Grain|Cloud);
            }
            for(int i=-1;i<=1;i+=2)B(x+i*.184f,2.02f,-.132f,.012f,.277f,.02f,Wood);
        }
        B(0,2.468f,-.115f,3,.438f,.104f,Deep);
        B(0,2.265f,-.17f,3,.037f,.012f,Gold);
        Text("청  실  홍  실",0,2.454f,-.181f,.293f,Light);
        ClothRoof(2.805f,-.06f,3.05f,.445f,11,Red,Light,.074f);
        Frame(9.2f,0,-5.05f);
        for(int i=0;i<3;i++){
            float x=(i-1)*1.53f;
            B(x,1.32f,-.056f,1.455f,2.12f,.06f,Grain|0x72483A);
            Face(x,1.355f,-.094f,1.32f,1.869f,Glass|0x28515E);
            for(int j=0;j<6;j++){
                float ax=x+(j-2.5f)*.212f,h=Rand(.88f,1.48f);
                Line(V(ax,.452f,-.108f),V(ax,h,-.108f),.099f,Cloth|Dyes[(i+j)%7],9);
            }
            for(int j=-1;j<=1;j++)B(x+j*.455f,1.28f,-.18f,.035f,1.98f,.04f,Deep);
            B(x,1.746f,-.142f,1.37f,.042f,.077f,Deep);
        }
        Frame(8.68f,0,5.46f);
        for(int k=0;k<3;k++){
            float x=(k-1)*1.11f;
            B(x,1.47f,.12f,1.1f,2.71f,.072f,Grain|0x784738);
            Face(x,1.53f,.078f,1,2.45f,Glass|0x37535C);
            for(int j=-1;j<2;j++)B(x+.32f*j,2.22f,.047f,.025f,1.08f,.025f,Cloud);
            B(x,1.84f,.058f,1.04f,.05f,.06f,Wood);
        }
        Frame(19.49f,0,5f);
        B(-2.49f,1.41f,-.087f,.76f,2.77f,.14f,Deep);
        B(2.53f,1.41f,-.087f,.76f,2.77f,.14f,Deep);
        for(int k=-1;k<=1;k+=2){
            float x=2.49f*k;
            Face(x,1.75f,-.164f,.63f,1.994f,Enamel|(k<0?Red:Ocean));
            Text(k<0?"명\n주\n실":"뜨\n개\n실",x,1.74f,-.181f,.348f,Light);
            B(2.083f*k,1.48f,-.106f,.075f,2.96f,.112f,Metal|Cloud);
            B(k*2.49f,.51f,-.16f,.68f,.337f,.059f,Metal|Ink);
            for(int j=0;j<5;j++)Face(k*2.49f,.405f+j*.046f,-.195f,.559f,.016f,Sky);
        }
        for(int k=0;k<3;k++){
            var p=V((k-1)*2.23f,4.055f,-.10f);
            Line(p,p+V(0,.18f,-.68f),.028f,Ink);
            Line(p+V(0,.07f,-.68f),p+V(0,.18f,-.68f),.124f,Ink,12);
            Disk(p.x,4.115f,-.816f,.082f,.038f,Enamel|Gold);
        }
        B(0,1.342f,-.114f,4.055f,.132f,.064f,Gold);
        for(int k=-8;k<=8;k++)Face(k*.232f,1.342f,-.15f,.076f,.116f,Ink);
        for(int i=0;i<2;i++)B((2*i-1)*1.126f,1.96f,-.089f,.27f,.089f,.042f,Metal|Ink);
        Face(0,2.021f,-.14f,1.43f,.422f,Enamel|Deep);
        Text("영 업 중",0,2.026f,-.151f,.267f,Light);
    }
    void Finish(){
        Frame(13.36f,0,-4.455f,90);
        for(int j=0;j<12;j++){
            float x=(j-5.5f)*.5f;
            B(x,1.52f,-.064f,.105f,.073f,.037f,Metal|Gold);
            for(int k=0;k<3;k++)Face(x,.47f+k*.34f,-.055f,.282f,.039f,Deep);
        }
        Frame(15.24f,0,-1.41f);
        for(int j=-3;j<=3;j++){
            B(j*.51f,.79f,-.012f,.476f,1.54f,.027f,Grain|(j%2==0?Wood:0xB17448));
        }
        Frame();
    }
}
