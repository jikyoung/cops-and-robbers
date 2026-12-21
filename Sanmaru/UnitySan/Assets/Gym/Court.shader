Shader "Training/Court" {
 SubShader {
  Tags {"RenderType"="Opaque"}
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Lambert addshadow noforwardadd
  float4 _FeetA,_FeetB;
  struct Input { float4 color : COLOR; float3 worldPos; float3 worldNormal; };
  float Foot(float3 p,float4 foot) {
    float3 delta=(p-foot.xyz)*float3(1,1.57,.79);
    return 1-.4*saturate(1-dot(delta,delta)*3.9);
  }
  float Grain(float2 st){
      float3 a=frac(float3(st.xyx)*float3(.1061,.117,.1073));
      a+=dot(a,a.yzx+33.33);
      return frac((a.x+a.y)*a.z);
  }
  float Sill(float2 a,float2 c,float2 r) {return length(max(abs(a-c)-r,0));}
  void surf(Input i,inout SurfaceOutput o) {
      float3 p=i.worldPos;
      float2 uv=p.xz+float2(.731,.991)*p.y;
      float fade=1-smoothstep(7,23,distance(_WorldSpaceCameraPos,p));
      float speck=(Grain(floor(uv*68))-.5)*.13+(Grain(floor(uv*10))-.5)*.061;
      float ao=Foot(p,_FeetA)*Foot(p,_FeetB);
      float3 paint=i.color.rgb;
      float3 n=abs(i.worldNormal);
      if(i.color.a>.0019 && i.color.a<.006 && n.y<.1) {
         float2 tile=float2(n.x>.55?p.z:p.x,p.y)*float2(3.52,8.1);
         tile.x+=frac(floor(tile.y)*.5);
         float2 fw=max(fwidth(tile),.003);
         float2 gap=abs(frac(tile)-.5);
         float2 fill=1-smoothstep(float2(.48,.457)-fw*.47,float2(.48,.457)+fw*.47,gap);
         float block=Grain(floor(tile))-.5;
         paint=lerp(paint*1.21+.11,paint*(1+block*.50),fill.x*fill.y);
         paint=lerp(paint,i.color.rgb*1.05,smoothstep(.4,1.1,fw.y));
      }
      if(i.color.a>.006 && i.color.a<.01) {
         paint*=.94+.084*Grain(floor(p.xz*3.7));
         float edge=min(abs(p.x+13.9),abs(p.x-10.5));
         float wall=length(max(abs(p.xz-float2(4.85,12.1))-float2(5.55,4.1),0));
         ao*=.68+.32*smoothstep(0,.92,min(edge,wall));
         float2 slab=p.xz*float2(.75,1.5);
         slab.x+=.5*frac(floor(slab.y)*.5)*2;
         float2 edgeMask=smoothstep(.479-fwidth(slab)*.38,.49+fwidth(slab)*.41,abs(frac(slab)-.5));
         paint*=(1-.12*max(edgeMask.x,edgeMask.y)*fade)*(1+.095*(Grain(floor(slab))-.5));
      }
      float code=i.color.a*255;
      // Weather and contact shadows around the sewing court only.
      float yard=smoothstep(-7,-3,p.x)*(1-smoothstep(5,7,p.z))*(1-smoothstep(28.6,29.1,p.x))*smoothstep(-12,-11.84,p.z);
      float2 wallUV=float2(n.x>.55?p.z:p.x,p.y);
      if(yard>0 && code>1.5 && code<2.5 && n.y>.9 && p.y<.05){
         float2 a=p.xz;
         float d=min(abs(p.z+11.67),abs(p.x-28.5));
         d=min(d,Sill(a,float2(2.95,-3.23),float2(.23,1.6)));
         d=min(d,Sill(a,float2(8.94,-3.23),float2(1.85,1.76)));
         d=min(d,Sill(a,float2(9.2,-6.575),float2(2.38,1.525)));
         d=min(d,Sill(a,float2(15.23,-4.455),float2(1.87,3.045)));
         d=min(d,Sill(a,float2(8.72,4.04),float2(1.49,.71)));
         d=min(d,Sill(a,float2(17,6),float2(.47,1)));
         d=min(d,Sill(a,float2(22.10,6),float2(.57,1)));
         float fleck=Grain(floor(a*5.1));
         float band=1-smoothstep(.09,.38,d+.12*fleck);
         float edge=1-smoothstep(0,1.24,d);
         ao*=1-yard*(.34*band+.33*edge);
         paint*=lerp(1,float3(.89,.96,1.072),yard*edge);
         paint*=1+yard*(.19*(fleck-.5)*edge-.10*abs(sin(a.x*2.1+sin(a.y*1.674))));
      }
      if(yard>0 && code>.5 && code<1.5 && n.y<.1){
          float grime=1-smoothstep(.08,.85,p.y+.24*Grain(floor(wallUV*3)));
          float rain=smoothstep(.68,.88,Grain(floor(wallUV.xx*3.7)));
          paint*=1-yard*(grime*.48+rain*.054+.071*sin(p.y*1.27+wallUV.x*.41));
      }
      if(code>2.5 && code<7.5){
          float2 a=n.y>.7?p.xz:wallUV;
          if(code<3.5) {
              float timber=a.y*54+sin(a.x*3+.41*sin(17*a.y))*2;
              paint*=.96+.078*sin(timber)*fade+Grain(floor(float2(a.x*2,timber)))*.14;
          } else if(code<4.5) {
              paint*=.945+.1*saturate(p.y);
              o.Emission=paint*.058;
          } else if(code<5.5) {
              float t=a.x-a.y*.59;
              float reflect=1-smoothstep(.34,.39,abs(frac(t*.53)-.5));
              float warm=saturate(i.color.r*2.8-.41);
              paint*=.51+.63*smoothstep(1.2,4.12,p.y)+.34*reflect;
              o.Emission=lerp(float3(.028,.084,.112)*(.24+.69*reflect),float3(.47,.182,.044),warm);
          } else if(code<6.5) {
              o.Emission=paint*.078;
          } else {
              paint*=.993+.049*sin(a.x*22)*fade;
          }
      }
      if(code>7.5 && code<10.5){
          float2 p2=n.y>.6?p.xz:wallUV;
          float2 cells=p2*float2(1.32,code<8.5?2.6:1.83);
          cells.x+=.5*frac(floor(cells.y)*.5)*2;
          float2 width=max(fwidth(cells),.0001);
          float2 uvEdge=abs(frac(cells)-.5);
          float2 seam=smoothstep(.474-width*.48,.494+width*.49,uvEdge);
          float lines=max(seam.x,seam.y);
          if(code>8.5 && code<9.5){
             float patina=Grain(floor(p2*1.41))*.11+.105*sin(p2.x*1.67+p2.y)*sin(p2.y*3.51);
             paint*=.87+patina;
          } else {
             paint*=1+(Grain(floor(cells))-.5)*.158-lines*(code<8.5?.255:.125)*(1-smoothstep(.1,.48,width.y));
             if(code<8.5 && n.y<.25) {
                float stain=1.-smoothstep(.06,.92,frac(p.y/5.6)*5.6+Grain(floor(p2*3))*.23);
                float shade=.78+.25*saturate(p.y*.3);
                paint*=shade*(1.-stain*.27);
                paint*=lerp(float3(.89,.897,1.125),float3(1.125,1.016,1.017),Grain(floor(cells)));
             }
             if(code>9.5 && p.y>5.5){
                float around=length(p.xz-float2(-1.4,-.1))-2.29;
                float d=min(min(abs(9-p.z),abs(abs(p.x)-10)),abs(around));
                float2 gate=abs(p.xz-float2(-7.68,.7));
                d=min(d,length(float2(gate.x,gate.y-1.95)));
                d=min(d,length(max(abs(float2(abs(p.x)-6.36,p.z+5.5))-float2(2.27,.30),0.)));
                ao*=.58+.42*smoothstep(0.,1.35,d);
             }
             if(code>9.5 && p.y<.055){
                float2 a=abs(p.xz-float2(0,1))-float2(10,8);
                float edge=min(length(max(a,0)),min(abs(abs(p.x)-31.8),abs(p.z+25.5)));
                edge=min(edge,min(abs(abs(p.x)-25),abs(p.z+17)));
                ao*=.60+.40*smoothstep(0,1.18,edge);
                paint*=1.-.055*sin(p.z*.67+sin(1.73*p.x));
             }
          }
      }
      float grainFade=1-smoothstep(.009,.039,max(length(ddx(uv)),length(ddy(uv))));
      float wash=.95+.05*saturate(p.y*2);
      o.Albedo=paint*(1+speck*fade*grainFade)*ao*wash;
      o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
