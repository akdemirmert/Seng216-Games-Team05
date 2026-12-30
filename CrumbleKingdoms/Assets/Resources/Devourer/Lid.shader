// The surface of the endless water once more, only in the depth: what falls in is gone, although the water itself is drawn behind everything.
Shader "Devourer/Lid" {
    SubShader {
        Tags { "Queue"="Geometry-2" "RenderType"="Opaque" }
        Cull Off  ColorMask 0
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 vert(float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
            float4 frag() : SV_Target { return 0; }
            ENDCG
        }
    }
}
