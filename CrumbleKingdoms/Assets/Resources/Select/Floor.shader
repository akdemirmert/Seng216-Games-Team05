// The floor of the select screen: worn dark slabs that only show where the fighters' light falls on them, fading into the
// mist at the foot of the ruins. Unlit: it knows the two pedestals and their colours.
Shader "Select/Floor" {
    Properties {
        _ColA ("Left", Color) = (1,0,0,1)  _ColB ("Right", Color) = (0,0,1,1)
        _LitA ("Left lit", Float) = 0  _LitB ("Right lit", Float) = 0  _HitA ("Left flash", Float) = 0  _HitB ("Right flash", Float) = 0
        _Split ("Crack", Float) = 0  _Spot ("Pedestal x", Float) = 1.7  _Dread ("Dread", Vector) = (0,0,0,0)
    }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "../Empress/EmpressCommon.cginc"
            float4 _ColA, _ColB, _Dread; float _LitA, _LitB, _HitA, _HitB, _Split, _Spot;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float3 pool(float2 p, float x, float3 col, float lit, float hit) {
                float2 d = (p - float2(x, 0.0)) * float2(1.0, 0.8); float r = length(d);
                float light = exp(-r * r * 0.42) * (0.10 + 0.55 * lit + 1.3 * hit) + exp(-d.x * d.x * 1.1) * smoothstep(0.0, 6.0, p.y) * 0.16 * lit;
                return col * light * smoothstep(0.80, 1.15, length(p - float2(x, 0.0)));          // the pedestal's own shadow
            }
            float4 frag(v2f i) : SV_Target {
                float2 p = i.w.xz;
                float3 grey = float3(0.30, 0.34, 0.44), blood = float3(0.9, 0.02, 0.05);
                float3 a = lerp(lerp(grey, _ColA.rgb, _LitA), blood, _Dread.x), b = lerp(lerp(grey, _ColB.rgb, _LitB), blood, _Dread.y);
                // slabs: staggered rows, dark joints, every slab its own shade
                float row = floor(p.y / 0.8); float2 s = float2(p.x / 1.1 + 0.5 * fmod(abs(row), 2.0), p.y / 0.8), c = float2(floor(s.x), row), f = frac(s);
                float joint = smoothstep(0.0, 0.035, min(min(f.x, 1.0 - f.x) * 1.1, min(f.y, 1.0 - f.y) * 0.8));
                float worn = 0.55 + 0.45 * fbm(p * 2.3 + hash21(c) * 9.0), shade = (0.65 + 0.35 * hash21(c)) * worn * lerp(0.35, 1.0, joint);
                float3 light = pool(p, -_Spot, a, _LitA, _HitA) + pool(p, _Spot, b, _LitB, _HitB);
                float bolt = p.x - 0.06 * p.y;
                light += float3(1.0, 0.9, 0.8) * _Split * (exp(-abs(bolt) * 2.2) * 0.30 + exp(-abs(bolt) * 14.0) * 0.5) * smoothstep(-2.5, 6.0, p.y);
                float3 col = shade * (light + float3(0.012, 0.014, 0.022));
                float far = smoothstep(3.0, 9.5, p.y);
                float3 tint = lerp(a, b, _Split > 0.01 ? smoothstep(-0.3, 0.3, p.x) : 0.0);
                return float4(lerp(col, tint * 0.030 + float3(0.002, 0.003, 0.006), far), 1.0);
            }
            ENDCG
        }
    }
}
