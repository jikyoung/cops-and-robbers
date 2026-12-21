using UnityEngine;
public partial class CourtKit
{
    // Reuse the vacant rear strip. No change to the pavement, perimeter or skyline.
    void SewingYard(){
        // A low tailor's trestle. One solid for the table top and a swept vault.
        const float z=-3.23f;
        Box(2.95f,.85f,z,.54f,.12f,3.54f,0xB07147);
        Solid("재단대 넘기",V(2.95f,.485f,z),V(.54f,.97f,3.54f));
        for(int i=-1;i<=1;i+=2){
            Box(2.95f,0,z+1.56f*i,.47f,.85f,.115f,Deep);
            Beam(V(2.95f,.04f,z+1.56f*i),V(2.95f,.82f,z+.3f*i),.084f,Deep);
        }
        Box(2.95f,.23f,z,.23f,.17f,3.22f,0x93583C);
        Box(2.672f,.64f,z,.044f,.32f,3.49f,Jade);
        Stripe(2.95f,z,.47f,3.49f,Amber,.978f);
        for(int i=-13;i<=13;i++)Stripe(2.82f,z+i*.12f,i%5==0?.17f:.08f,.023f,Ink,.986f);
        Stripe(1.82f,z,.18f,3.55f,Amber,.014f);
        Arrow(.91f,z,.002f,90,.83f,Jade);

        // Low bundle cart then a gap. All large visible volumes are also supports.
        Box(8.94f,0,z,3.78f,1.13f,3.58f,0x86533C,"운반 수레");
        for(int j=-1;j<=1;j+=2){
            Box(8.94f,.24f,z+j*1.8f,3.78f,.69f,.052f,0xBA7750);
            for(int i=0;i<3;i++)Box(8.94f,.4f+i*.25f,z+j*1.83f,3.78f,.035f,.017f,0x915537);
            for(int i=-1;i<=1;i+=2)Box(8.94f+i*1.46f,.01f,z+j*1.835f,.13f,1.12f,.08f,Iron);
        }
        for(int i=0;i<8;i++){
            int dye=i%3==0?Sea:i%3==1?Clay:Green;
            float at=z-1.54f+i*.44f;
            Box(7.04f,.25f,at,.05f,.73f,.417f,dye);
            Box(7.006f,.77f,at,.029f,.095f,.417f,Pearl);
        }
        Stripe(8.94f,z,3.78f,3.58f,0xE7BC87,1.138f);
        Stripe(5.48f,z,.135f,3.46f,Amber,.012f);
        Stripe(10.12f,z,.18f,3.39f,Amber,1.15f);
        Arrow(9.32f,z,1.141f,90,.84f,Deep);
        // The lighter line is a left turn, via the fabric cart, back up to the tailor.
        Stripe(8.78f,-1.58f,2.32f,.115f,Jade,1.151f);
        Arrow(8.66f,-2.46f,1.14f,0,.60f,Jade);
        Arrow(8.86f,-5.69f,2.886f,0,.58f,Amber);

        // High alternative. The tic-tac route approaches the blue lip from the south.
        Slab(6.82f,11.58f,-8.10f,-5.05f,2.86f,Brick,"염색 작업대");
        Box(9.2f,2.52f,-8.119f,4.73f,.31f,.041f,Jade);
        for(int i=0;i<3;i++){
            float x=7.69f+i*1.52f;
            Box(x,.35f,-8.123f,1.24f,1.94f,.048f,Deep);
            Box(x,.46f,-8.15f,1.08f,1.71f,.024f,i==1?0x448F82:0x496978);
            for(int k=0;k<7;k++)Box(x,.51f+k*.241f,-8.167f,1.09f,.035f,.015f,Iron);
            Box(x,2.57f,-8.15f,.13f,.24f,.032f,Pearl);
        }
        Stripe(9.2f,-6.575f,4.76f,3.05f,Roof,2.867f);
        Stripe(9.2f,-7.985f,4.66f,.175f,Cyan,2.879f);
        Arrow(9.44f,-6.22f,2.866f,90,.64f,Pearl);
        Stripe(10.02f,-6.26f,.205f,2.26f,Amber,2.88f);
        Stripe(4.58f,-10.74f,.19f,1.74f,Amber,.013f);
        Arrow(3.69f,-10.73f,.01f,90,.74f,Green);
        // A single footprint marker, followed by a diagonal line to the opposite wall.
        Box(6.02f,.61f,-11.65f,1.89f,1.34f,.039f,Deep);
        Box(6.02f,.71f,-11.623f,1.69f,1.14f,.023f,Jade);
        for(int i=0;i<3;i++){
            float x=5.75f+i*.25f;
            Beam(V(x,1,-11.595f),V(x+.23f,1.54f,-11.595f),.087f,i==0?Pearl:Amber);
        }
        for(int i=0;i<3;i++)Diagonal(6.4f+i*.68f,-10.8f+i*.782f,.36f,.49f,.109f,Cyan,.018f);
        Arrow(8.55f,-8.58f,.016f,28,.76f,Jade);

        // Join both approaches on a loading deck, then cut left to the shop.
        Slab(13.36f,17.1f,-7.5f,-1.41f,1.71f,Oat,"원단 하역대");
        Stripe(15.23f,-4.455f,3.74f,6.09f,0x3C887A,1.719f);
        for(int i=0;i<12;i++){
            float point=-7.24f+i*.50f;
            Box(13.344f,.11f,point,.03f,1.42f,.46f,i%2==0?0x739686:0x83A391);
            Stripe(13.51f,point,.23f,.444f,i%2==0?Pearl:Cyan,1.729f);
        }
        Box(13.34f,1.48f,-4.455f,.043f,.221f,6.08f,Deep);
        for(int j=0;j<2;j++){
            float at=j==0?z:-6.23f;
            Arrow(15.23f,at,1.72f,90,.92f,Cream);
            Stripe(j==0?16.97f:18.14f,at,.15f,2.18f,Amber,1.729f);
        }
        // The additional drop from the upper takeoff carries a sprinter farther.
        Box(17.67f,0,-6.22f,1.14f,1.71f,2.54f,Oat,"맞은벽 착지 확장판");
        Stripe(17.67f,-6.22f,1.14f,2.54f,0x3C887A,1.719f);
        for(int i=0;i<4;i++){
            float at=18.24f+(i+.5f)*.286f;
            float y=1.27f-i*.34f;
            Box(at,0,-7.475f,.286f,y,2.20f,i%2==0?Jade:0xAD6943,"하역 단");
            Stripe(at+.09f,-7.475f,.085f,2.16f,Pearl,y+.009f);
        }
        Arrow(19.49f,-3.53f,0,0,1.08f,Jade);
        Stripe(19.49f,-1.05f,3.81f,.12f,Jade,.01f);
        // Fence, folded bolts of cloth and spools keep the corners visually distinct.
        for(int i=0;i<6;i++){
            float x=13.42f+1.85f*i;
            Box(x,1.09f,-11.63f,1.68f,2.85f,.081f,Iron);
            Box(x,1.21f,-11.57f,1.49f,2.56f,.047f,i%2==1?0xB78F57:Sky);
            Box(x,1.23f,-11.54f,.08f,2.53f,.037f,Deep);
            Box(x,2.42f,-11.525f,1.53f,.08f,.05f,Deep);
        }
        // Painted paving seams and the end grain of the fabric cart. No raised trim in the running lane.
        for(int i=0;i<10;i++){
            float at=7.28f+i*.369f;
            Stripe(at,z,.016f,3.42f,0xC6945D,1.144f);
        }
        for(int j=0;j<2;j++){
            float side=j==0?6.795f:11.604f;
            for(int i=0;i<3;i++){
                float at=-7.48f+.92f*i;
                Box(side,1.18f,at,.048f,1.27f,.64f,Iron);
                Box(side+(j==0?-.029f:.029f),1.26f,at,.026f,1.11f,.54f,i==2?0xDBAC62:0x599C99);
            }
            Box(side,2.5f,-6.575f,.09f,.17f,3.05f,Jade);
        }
        for(int i=0;i<7;i++){
            float px=7.52f+i*.62f;
            Box(px,2.65f,-5.043f,.615f,.21f,.025f,i%2==0?Jade:Pearl);
        }
        // Thin shop signage on the existing southern façade.
        Box(9.2f,4.38f,-11.597f,5.23f,.80f,.12f,Deep);
        Box(9.2f,4.31f,-11.59f,5.24f,.075f,.12f,Amber);
        for(int i=0;i<5;i++){
            float x=7.2f+1f*i;
            Box(x,3.52f,-11.607f,.92f,.77f,.08f,i%2==0?Green:0xD47645);
            Box(x,3.56f,-11.558f,.92f,.068f,.04f,Cream);
        }
        // Staggered practice steps back up to the shared platform after a miss.
        for(int i=0;i<8;i++){
            float y=.19f*(i+1),at=-10.80f+i*.44f;
            Box(14.29f,0,at,1.86f,y,.44f,i==1?0x995738:0xB37150,"하역 발판");
            Stripe(14.29f,at+.15f,1.83f,.089f,Cream,y+.016f);
        }
        Arrow(14.29f,-7.71f,1.521f,0,.26f,Pearl);
    }
}
