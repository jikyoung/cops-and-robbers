Shader "Alley/Clay"
{
    Properties { _MainTex ("Base", 2D) = "white" {}  _Cut ("Cutout", Range(0,1)) = 0 }
    SubShader
    {
        Tags {"RenderType"="Opaque" "Queue"="Geometry"}
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Lambert addshadow noforwardadd
        sampler2D _MainTex;
        half _Cut;
        struct Input { float2 uv_MainTex; };
        // Narrow UV islands on the characters can touch unrelated atlas regions at steep angles.
        float2 limitFootprint(float2 d)
        {
            return d * min(.70, .00115*rsqrt(max(1e-10,dot(d,d))));
        }
        void surf(Input i, inout SurfaceOutput o)
        {
            float2 uv=i.uv_MainTex;
            half4 tex=tex2Dgrad(_MainTex,uv,limitFootprint(ddx(uv)),limitFootprint(ddy(uv)));
            clip(tex.a - _Cut);
            o.Albedo=tex.rgb; o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
