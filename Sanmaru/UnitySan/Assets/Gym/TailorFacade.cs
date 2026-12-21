using UnityEngine;
sealed partial class TailorStreet {
    void Window(float x,float y,float z,float w,float h,bool planted=false){
        B(x,y,z,w+.18f,h+.18f,.09f,Ink);
        for(int i=-1;i<=1;i+=2){
            float u=x+i*(w*.25f+.008f);
            B(u,y,z-.06f,w*.50f-.02f,h,.065f,Metal|0xBAC0AF);
            Face(u,y,z-.103f,w*.5f-.083f,h-.09f,Glass|(Rand(0,1)<.22f?0xBD8858:0x325565));
            if(Rand(0,1)>.62f){
                for(int k=0;k<8;k++)Face(u,y+h*(.424f-k*.046f),z-.115f,w*.50f-.105f,.044f,Cloth|0xB0B69E);
            }else Face(u,y+.25f*h,z-.111f,w*.49f,.041f,Ink);
        }
        B(x,y-h*.5f-.086f,z-.09f,w+.32f,.107f,.295f,Cloud);
        for(int i=0;i<3;i++)
            B(x,y-h*.5f+.094f+i*.154f,z-.252f,w+.21f,.031f,.036f,Metal|Ink);
        for(int i=-2;i<=2;i++)
            B(x+w*.25f*i,y-h*.5f+.156f,z-.256f,.03f,.56f,.037f,Metal|Ink);
        if(planted){
            B(x,y-h*.5f+.051f,z-.169f,w*.77f,.163f,.216f,Red);
            Leaves(V(x,y-h*.5f+.196f,z-.196f),w*.376f,.24f,.22f,25);
        }
    }
    void Leaves(Vector3 basePt,float w,float h,float d,int n){
        int[] palette={0x244D4D,0x29664C,0x417A45,0x7E9F47,0xB5BB54,0xD68A2A};
        for(int j=0;j<n;j++){
            float u=Rand(-1,1),v=Rand(-1,1),q=Rand(-1,1);
            var pt=basePt+V(u*w,v*h*(1-.58f*u*u),q*d);
            float size=Rand(.082f,.165f)*Mathf.Clamp(h*2.3f,.85f,2.15f);
            var r=Quaternion.Euler(Rand(-56,33),Rand(-65,65),Rand(-70,70));
            var a=r*X*size;var b=r*Y*size*.57f;
            int idx=Mathf.Clamp((int)(2.3f+v*1.65f+Rand(-1.6f,1.5f)),0,5);
            Q(pt-a,pt+b,pt+a,pt-b,palette[idx]);
            Q(pt-a,pt-b,pt+a,pt+b,palette[idx]);
        }
    }
    void AC(float x,float y,float z){
        B(x,y,z,1.27f,.807f,.398f,Metal|0xE7DFCB);
        for(int i=-1;i<=1;i+=2){
            B(x+i*.474f,y-.452f,z,.063f,.078f,.52f,Ink);
            Line(V(x+i*.474f,y-.46f,z-.21f),V(x+i*.474f,y-.859f,z+.168f),.028f,Ink,4);
        }
        Disk(x-.193f,y,z-.205f,.327f,.327f,Deep);
        Disk(x-.193f,y,z-.212f,.26f,.26f,0x506362);
        for(int k=-5;k<=5;k++){
            float a=k*.055f,len=Mathf.Sqrt(.104f-a*a);
            Face(x-.193f,y+a,z-.216f,len*2,.019f,Cloud);
            if(k%2==0)Face(x-.193f+a,y,z-.221f,.017f,len*2,Cloud);
        }
        Disk(x-.193f,y,z-.229f,.083f,.083f,Cloud);
        for(int j=0;j<7;j++)Face(x+.37f,y-.236f+j*.052f,z-.21f,.285f,.019f,Deep);
        Face(x+.372f,y+.249f,z-.212f,.31f,.087f,Ocean);
        Line(V(x+.64f,y-.21f,z),V(x+.86f,y-.27f,z),.035f,Cloud);
        Line(V(x+.86f,y-.27f,z),V(x+.86f,y+1.4f,z+.056f),.036f,Cloud);
    }
    void Pipe(float x,float y,float len,float z,int c){
        Line(V(x,y,z),V(x,y+len,z),.063f,c,9);
        for(float k=.22f;k<len;k+=1.28f)Line(V(x,y+k,z),V(x,y+k+.064f,z),.079f,Ink,9);
    }
    // A painted magpie carries a strand of red thread across the east gable.
    void Emblem(){
        const int night=0x162F41,white=0xFFF1D1;
        Disk(0,0,-.024f,2.97f,2.97f,Enamel|white,0,72);
        Disk(0,0,-.029f,2.82f,2.82f,Enamel|0xED8836,0,72);
        void Tri(float z,int c,float x,float y,float a,float b,float u,float v){
            var p=V(x,y,z);var q=V(a,b,z);var r=V(u,v,z);
            Q(p,q,r,p,c|Enamel,true);Q(r,q,p,r,c|Enamel,true);
        }
        Tri(-.041f,night,-.35f,.2f,-2.86f,1.47f,-2.63f,.84f);
        Tri(-.042f,night,-.14f,0,-2.95f,.9f,-2.67f,.43f);
        Disk(-.13f,.1f,-.047f,1.31f,.843f,Enamel|night,-12);
        Disk(.12f,-.178f,-.052f,.886f,.617f,Enamel|white,-33);
        Disk(.839f,.586f,-.059f,.684f,.647f,Enamel|night,12);
        Tri(-.06f,night,1.31f,.87f,2.151f,.51f,1.265f,.421f);
        Disk(1.153f,.753f,-.063f,.112f,.112f,Enamel|white);
        Disk(1.192f,.753f,-.066f,.061f,.061f,Enamel|night);
        Disk(-.351f,.404f,-.063f,.91f,.547f,Enamel|Ocean,31);
        Tri(-.066f,night,.23f,.38f,-1.82f,2.41f,-1.35f,.31f);
        for(int k=0;k<4;k++)
            Disk(-1.05f+k*.25f,1.08f+k*.011f,-.069f-k*.003f,.19f,1.29f-k*.13f,Enamel|(k==3?white:k==1?Ocean:night),32-k*5);
        Disk(-.407f,.61f,-.088f,.79f,.268f,Enamel|white,-40);
        Disk(-.6f,.31f,-.092f,.82f,.151f,Enamel|night,-28);
        Text("산 마 루",0,-1.46f,-.106f,.735f,white);
        Text("실 과   원 단",0,-2.086f,-.106f,.317f,night);
        Vector3 start=V(1.791f,.552f,-.11f);
        for(int i=1;i<=30;i++){
            float t=i/30f;var end=V(1.79f+.59f*Mathf.Sin(t*6.28f)+t*2.65f,.55f-2.09f*t+.54f*Mathf.Sin(t*4.44f),-.121f);
            Line(start,end,.041f,Enamel|0xBE2333,6,false);start=end;
        }
    }
    void East(){
        Frame(28.035f,6.33f,-3.7f,90);
        Disk(0,0,-.005f,3.08f,3.08f,Deep,0,72);Emblem();
        Frame(28.5f,0,-3.7f,90);
        B(.39f,10.88f,-.04f,15.05f,.194f,.31f,Cloud);
        for(int s=-1;s<=1;s+=2){
            for(int k=0;k<3;k++){
                float wy=4.32f+2.48f*k;
                B(s*5.16f,wy,-.261f,2.59f,1.95f,.542f,0x954D38);
                Window(s*5.16f,wy,-.555f,2.15f,1.57f,k!=1);
                if(k==1)AC(s*3.32f,5.94f,-.33f);
            }
            Pipe(s*6.78f,.02f,10.8f,-.083f,Copper);
            Pipe(s*6.96f,.04f,10.8f,-.08f,Cloud);
        }
        for(int j=-1;j<=1;j++){
            Frame(28.5f,0,-3.7f-j*4.56f,90);
            int tone=j==0?Ocean:j<0?0xA44332:0x264B63;
            B(0,1.35f,-.045f,4.49f,2.69f,.08f,Deep);
            for(int line=0;line<16;line++)B(0,.136f+line*.153f,-.115f,4.19f,.132f,.07f,Metal|(j==1?0x5E8280:0x638180));
            B(0,2.857f,-.147f,4.48f,.745f,.22f,tone);
            Text(j==0?"삼 화   직 물":j<0?"동 대 문   수 선":"한 빛   상 사",0,2.866f,-.277f,.425f,Light);
            ClothRoof(2.49f,-.129f,4.29f,.694f,13,tone,Light,.19f);
        }
        Frame(28.5f,0,-3.7f,90);
        for(int j=0;j<3;j++)Line(V(-7.83f,10.35f+j*.086f,-.162f),V(8.1f,10.35f+j*.086f,-.162f),.025f,Ink,6);
        Frame();
    }

    void South(){
        Frame(12.3f,0,-11.67f,180);
        B(0,5.965f,-.06f,31.7f,.137f,.24f,Cloud);
        B(0,.23f,-.025f,31.7f,.46f,.06f,0x7F5441);
        for(int i=0;i<5;i++)Pipe(-11.63f+i*6f,.02f,5.88f,-.105f,Metal|Copper);
        for(int i=0;i<6;i++){
            Frame(13.42f+1.85f*i,0,-11.48f,180);
            Window(0,2.51f,0,1.51f,2.62f,i%3==1);
        }
        Frame(18.045f,0,-11.67f,180);
        ClothRoof(4.24f,-.104f,11.28f,.69f,29,Ocean,Light,.25f);
        for(int i=0;i<3;i++){
            B(i*3.68f-3.71f,6.185f,.32f,2.97f,.317f,.674f,Ink);
            Leaves(V(i*3.68f-3.71f,6.26f,-.037f),1.54f,.52f,.36f,66);
        }
        Frame(2.5f,0,-11.67f,180);
        Window(0,2.61f,-.066f,2.9f,2.65f,true);
        AC(2.94f,3.86f,-.25f);
        AC(-3.11f,3.86f,-.25f);
        Pipe(1.88f,0,5.92f,-.139f,Cloud);
        B(0,4.54f,-.104f,3.41f,.78f,.182f,Red);
        Text("복  자  양  장  점",0,4.535f,-.201f,.429f,Light);
        ClothRoof(4.07f,-.12f,3.38f,.776f,13,Red,Light,.227f);
        Frame(4.61f,4.492f,-10.99f,90);
        for(int i=-1;i<=1;i+=2)B(.491f,i*1.24f,0,.341f,.085f,.113f,Ink);
        B(0,0,0,.988f,2.994f,.171f,Deep);
        Face(0,0,-.091f,.912f,2.897f,Enamel|Red);
        Face(0,.784f,-.098f,.841f,1.24f,Enamel|Light);
        Text("복\n자",0,.79f,-.114f,.548f,Red);
        Text("양\n장\n점",0,-.621f,-.104f,.46f,Light);
        Frame(9.07f,0,-11.48f,180);
        for(int j=0;j<4;j++){
            float u=(j-1.5f)*1.37f;
            B(u,1.7f,0,1.36f,3.25f,.1f,Grain|0x764636);
            Face(u,2.02f,-.059f,1.257f,2.47f,Glass|0x456269);
            for(int k=-2;k<=2;k++)B(u+k*.245f,2.52f,-.069f,.035f,1.52f,.03f,Cloud);
            B(u,1.758f,-.066f,1.33f,.044f,.03f,Wood);
            Face(u,.419f,-.073f,1.246f,.561f,Enamel|Ocean);
        }
        Frame(7.206f,0,4.04f,90);
        for(int i=-1;i<=1;i+=2){
            B(0,.56f+i*.48f,-.019f,1.48f,.119f,.056f,Metal|Deep);
            B(i*.614f,.57f,-.039f,.076f,1.092f,.075f,Metal|Deep);
            for(int k=-1;k<=1;k+=2)Disk(i*.614f,.56f+k*.48f,-.082f,.029f,.029f,Gold);
        }
        for(int k=-2;k<=2;k++)Face(0,.56f+k*.183f,-.014f,1.47f,.172f,Grain|0xB77545);
        Frame(8.72f,0,3.3f);
        for(int k=-2;k<=2;k++)B(k*.589f,.593f,-.009f,.572f,1,.051f,Grain|(k%2==0?Wood:0xC78756));
        for(int i=-1;i<=1;i+=2){
            B(0,.572f+.488f*i,-.051f,3.03f,.113f,.087f,Metal|Deep);
            B(i*1.218f,.575f,-.068f,.102f,1.14f,.093f,Metal|Deep);
            for(int k=-1;k<=1;k+=2)Disk(i*1.218f,.57f+.493f*k,-.118f,.037f,.037f,Gold);
        }
        Face(0,.58f,-.075f,1.38f,.451f,Cloth|Light);
        Text("산 마 루  상 회",0,.58f,-.09f,.199f,Deep);
        Frame();
    }
    void Wires(){
        Frame();
        var pole=V(7.39f,7.22f,8.18f);
        var other=V(18.39f,7.38f,-11.81f);
        foreach(var pt in new[]{pole,other}){
            Line(pt-Y*3.56f,pt+Y*.25f,.085f,Metal|0x574D45);
            Line(pt-X*.41f,pt+X*.41f,.044f,Metal|Ink,5);
        }
        Cable(pole,V(10.81f,6.1f,-11.71f),.93f,.019f,Ink,true);
        Cable(pole+Y*.206f,V(28.33f,10.48f,-9.767f),.77f,.016f,Black);
        Cable(pole-X*.313f,V(28.33f,10.31f,-9.88f),1.066f,.015f,Black);
        Cable(other,V(28.44f,9.31f,3.27f),1.32f,.022f,Black,true);
        for(int k=0;k<3;k++)Cable(other-X*(k*.15f),V(1.83f,5.93f,-11.513f),.69f+k*.213f,.023f,Ink);
    }
    void Paving(){
        Frame();
        foreach(var loc in new[]{V(3.8f,.002f,-7.48f),V(12.56f,.002f,-.425f),V(22.53f,.002f,-1.62f)}){
            Line(loc,loc+Y*.006f,.401f,0x706254,28);
            Line(loc+Y*.007f,loc+Y*.012f,.355f,0x443C35,28);
            Line(loc+Y*.013f,loc+Y*.016f,.308f,0x706254,28);
            for(int i=-3;i<=3;i++)B(loc.x+i*.07f,.022f,loc.z,.034f,.007f,.49f-i*i*.029f,0x443C35);
        }
        for(int i=0;i<4;i++){
            float x=2.53f+i*6.18f;
            B(x,.002f,-10.72f,1.21f,.009f,.54f,0x856F64);
            for(int j=-7;j<=7;j++)B(x+j*.076f,.011f,-10.72f,.047f,.008f,.441f,Ink);
        }
        for(int i=0;i<102;i++){
            var center=i<30?V(7.22f,0,2.22f):i<66?V(14.28f,0,-9.06f):V(20.52f,0,2.62f);
            var pos=center+V(Rand(-2.1f,2.1f),Rand(.019f,.03f),Rand(-1.28f,1.28f));
            var a=Quaternion.AngleAxis(Rand(-173,180),Y)*X*Rand(.047f,.101f);
            var b=Vector3.Cross(a,Y)*.62f;
            Q(pos-a,pos+b,pos+a+Y*.022f,pos-b,i%3==0?Gold:i%3==1?Copper:0xD2892C);
        }
    }
}
