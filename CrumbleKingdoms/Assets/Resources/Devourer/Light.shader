// The last light in the sky, sun or moon. _Held: how much of its glow the hand round it shuts away.
Shader "Devourer/Light" {
    Properties { _Moon ("Moon", Float) = 1  _Held ("Held", Float) = 0 }
    SubShader {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HollowCommon.cginc"
            float _Moon, _Held;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = (v.texcoord.xy - 0.5) * 2.0; return o; }
            float4 frag(v2f i) : SV_Target {
                float2 p = i.uv / 0.31; float r = length(p), t = _Time.y, a = atan2(p.y, p.x);
                float mask = smoothstep(1.0, 0.985, r);
                float h = sqrt(saturate(1.0 - r * r)); float2 s = p / (0.35 + 0.65 * h); float sea = fbm(s * 1.9 + 7.0), fine = fbm(s * 7.0 + 2.0), crater = 0.0;
                [unroll] for (int j = 0; j < 7; j++) { float2 c2 = (h22(float2(j * 3.1, 8.0)) - 0.5) * 1.4; float cr = 0.07 + 0.13 * h21(float2(j, 4.0)), l = length(s * 0.8 - c2) / cr; crater += smoothstep(1.0, 0.86, l) * -0.16 + exp(-pow((l - 1.0) * 7.0, 2.0)) * 0.22; }
                float3 moon = lerp(float3(1.0, 0.93, 0.76), float3(0.50, 0.46, 0.42), smoothstep(0.4, 0.68, sea)) * (0.75 + 0.5 * fine + crater) * (0.6 + 0.5 * h) * 1.25;
                float cell = fbm(s * 3.2 + fbm(s * 5.0 + t * 0.15) * 1.6 + t * 0.06); float3 sun = lerp(float3(0.80, 0.09, 0.006), float3(1.15, 0.36, 0.045), pow(h, 0.7)) * (0.45 + 1.05 * cell) + pow(cell, 5.0) * float3(2.4, 1.2, 0.35); float3 c3 = lerp(sun, moon, _Moon) * mask; float left = 1.0 - 0.85 * _Held;
                float3 gl = lerp(float3(1.3, 0.55, 0.14), float3(0.75, 0.62, 0.42), _Moon); c3 += gl * (exp(-max(0.0, r - 1.0) * 3.4) * 0.5 * smoothstep(0.97, 1.03, r) + exp(-r * 1.3) * 0.16) * left * smoothstep(3.2, 2.2, r) * (0.95 + 0.05 * sin(t * 3.0 + a * 4.0));
                c3 += mask * _Held * float3(0.35, 0.18, 0.06); return float4(c3, mask);
            }
            ENDCG
        }
    }
}
