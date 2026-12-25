// A pentagram that can draw itself: two rings, a star, runes between the rings. Additive.
Shader "Empress/Pentagram" {
    Properties { [HDR] _Color ("Color", Color) = (2,0.1,0.15,1)  _Draw ("Drawn", Range(0,1)) = 1  _Alpha ("Alpha", Range(0,1)) = 1  _Seed ("Seed", Float) = 0  _Broken ("Broken", Range(0,1)) = 0 }
    SubShader {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "EmpressCommon.cginc"
            float4 _Color; float _Draw, _Alpha, _Seed, _Broken;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2.0 - 1.0; return o; }
            float ln(float d, float w) { return smoothstep(w, w * 0.25, d) + 0.55 * exp(-d * 26.0); }
            float2 tip(int k) { float a = 1.5707963 + k * 2.5132741; return 0.80 * float2(cos(a), sin(a)); }   // every second point of the five
            float4 frag(v2f i) : SV_Target {
                float2 p = i.uv; float r = length(p);
                float turn = frac(atan2(p.x, p.y) / 6.2831853 + 1.0);
                float ringOn = step(turn, saturate(_Draw * 1.6));
                float crack = step(_Broken * 0.75, hash21(float2(floor(turn * 48.0), _Seed)));
                float v = (ln(abs(r - 0.94), 0.016) + ln(abs(r - 0.80), 0.010)) * ringOn * crack;
                float prog = saturate(_Draw * 1.5 - 0.35) * 5.0;
                for (int k = 0; k < 5; k++) {
                    float g = saturate(prog - k);
                    if (g > 0.0) { float2 a = tip(k), b = tip(k + 1); v += ln(segDist(p, a, lerp(a, b, g)), 0.013) * step(r, 0.82); }
                }
                // runes: little strokes in twenty cells between the rings
                float cell = turn * 20.0, id = floor(cell); float2 q = float2(frac(cell) - 0.5, (r - 0.87) / 0.14);
                float n1 = hash21(float2(id, _Seed + 1.0)), n2 = hash21(float2(id, _Seed + 2.0)), n3 = hash21(float2(id, _Seed + 3.0));
                float rune = min(segDist(q, float2(-0.22, n1 - 0.5), float2(0.22, n2 - 0.5)), segDist(q, float2(n3 * 0.4 - 0.2, -0.32), float2(n1 * 0.4 - 0.2, 0.32)));
                v += smoothstep(0.075, 0.03, rune) * step(abs(q.y), 0.42) * ringOn * step(0.12, n2) * 0.9;
                v *= 0.82 + 0.18 * vnoise(float2(_Time.y * 11.0, r * 6.0));
                return float4(_Color.rgb * v * _Alpha * smoothstep(1.0, 0.97, r), 0.0);
            }
            ENDCG
        }
    }
}
