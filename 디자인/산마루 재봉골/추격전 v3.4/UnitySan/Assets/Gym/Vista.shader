Shader "Villa/Autumn" {
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct V { float4 p:SV_POSITION; float3 d:TEXCOORD0; };
 V vert(float4 pos:POSITION){V o;o.p=UnityObjectToClipPos(pos);o.d=pos.xyz;return o;}
 float4 frag(V i):SV_Target{
 float3 d=normalize(i.d);
 float3 c=lerp(float3(.83,.89,.95),float3(.14,.50,.86),smoothstep(-.09,.44,d.y));
 float haze=pow(max(0,dot(d,normalize(float3(-.32,.39,.9)))),10);
 return float4(c+float3(.36,.22,.09)*haze,1);
 }
 ENDCG
 }
 }
}
