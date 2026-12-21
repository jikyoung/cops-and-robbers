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
      float grainFade=1-smoothstep(.009,.039,max(length(ddx(uv)),length(ddy(uv))));
      float wash=.95+.05*saturate(p.y*2);
      o.Albedo=paint*(1+speck*fade*grainFade)*ao*wash;
      o.Alpha=1;
  }
  ENDCG
 }
 Fallback "Diffuse"
}
