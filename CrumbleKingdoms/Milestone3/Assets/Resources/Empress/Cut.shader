// A cut through the picture: white where it is sharp, red round it, black round that. _Grow draws it, _Thin closes it.
Shader "Empress/Cut" {
    Properties { _Grow ("Grow", Range(0,1)) = 1  _Thin ("Thin", Range(0,1)) = 1  _Seed ("Seed", Float) = 0 }
    SubShader {
        Tags { "Queue"="Transparent+60" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "EmpressCommon.cginc"
            float _Grow, _Thin, _Seed;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2.0 - 1.0; return o; }
            float4 frag(v2f i) : SV_Target {
                float x = i.uv.x, g = _Grow * 2.0 - 1.0;
                float w = pow(saturate(1.0 - x * x), 0.8) * _Thin * smoothstep(g + 0.02, g - 0.15, x);
                float y = abs(i.uv.y + (vnoise(float2(x * 30.0, _Seed)) - 0.5) * 0.10 * w);
                float black = step(y, w * 0.62), redd = step(y, w * 0.34), white = step(y, w * 0.15);
                float halo = exp(-y * 5.0 / max(w, 0.02)) * step(0.001, w) * 0.5;
                float3 c = lerp(lerp(float3(0, 0, 0), float3(2.2, 0.03, 0.08), redd), float3(3.0, 2.7, 2.7), white);
                float a = max(black, 0.0);
                return float4(c * a + (1.0 - a) * halo * float3(0.8, 0.01, 0.03), a) * smoothstep(1.0, 0.9, abs(i.uv.y));
            }
            ENDCG
        }
    }
}
