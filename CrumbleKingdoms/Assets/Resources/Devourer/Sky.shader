// The night over the endless water (a wall far behind everything; only the direction counts).
Shader "Devourer/Sky" {
    SubShader {
        Tags { "Queue"="Geometry-40" "RenderType"="Opaque" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HollowCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.w = mul(unity_ObjectToWorld, v).xyz; return o; }
            float4 frag(v2f i) : SV_Target { float3 d = normalize(i.w - _WorldSpaceCameraPos); d.y = abs(d.y); return float4(hlSky(d), 1.0); }
            ENDCG
        }
    }
}
