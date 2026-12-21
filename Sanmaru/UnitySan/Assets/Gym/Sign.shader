Shader "Villa/Lettering" {
 Properties { _MainTex ("Font",2D)="white"{} }
 SubShader {
 Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct V {float4 p:SV_POSITION; float2 uv:TEXCOORD0;float4 c:COLOR;};
 V vert(appdata_full a){V o;o.p=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;o.c=a.color;return o;}
 float4 frag(V i):SV_Target{clip(tex2D(_MainTex,i.uv).a-.42);return i.c;}
 ENDCG
 }
 }
}
