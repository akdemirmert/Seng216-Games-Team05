// The sea standing up, seen from the side: a sheet cut to the shape of a breaking wave. uv.x from its hollow front (0) to its back (1), uv.y from the foot (0) up into the
// lip (1); uv2.x = how wide it is there. The water runs up the front, over, and falls out of the lip as foam.
Shader "Twins/Wave" {
    Properties { _Depth ("Darker", Range(0,1)) = 0 _Alpha ("Alpha", Range(0,1)) = 0.86 }
    SubShader {
        Tags { "Queue"="Transparent+60" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Depth, _Alpha;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float wide : TEXCOORD1; };
            float h2(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 43.0); }
            float n2(float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(h2(i), h2(i + float2(1,0)), f.x), lerp(h2(i + float2(0,1)), h2(i + 1.0), f.x), f.y); }
            float fbm(float2 p) { return n2(p) * 0.5 + n2(p * 2.03 + 11.0) * 0.27 + n2(p * 4.1 + 5.0) * 0.15 + n2(p * 8.3) * 0.08; }
            v2f vert(appdata_full v) {
                v2f o; float t = _Time.y; float3 p = v.vertex.xyz; float up = v.texcoord.y;
                p.x += up * 0.05 * sin(p.y * 7.0 - t * 5.0); p.y += up * 0.018 * sin(p.x * 6.0 + t * 6.0);
                o.pos = UnityObjectToClipPos(float4(p, 1.0)); o.uv = v.texcoord.xy; o.wide = v.texcoord1.x; return o;
            }
            float4 frag(v2f i) : SV_Target {
                float t = _Time.y, v = i.uv.y, front = i.uv.x * i.wide, back = (1.0 - i.uv.x) * i.wide;
                // threads of water, drawn up along the wave
                float2 q = float2(i.uv.x * (5.0 + 6.0 * i.wide), v * 5.0 - t * 1.7);
                float wob = fbm(q * float2(0.5, 0.6) + 3.0), thread = fbm(float2(q.x * 1.5 + wob * 1.6, q.y * 0.42)), line1 = 1.0 - smoothstep(0.0, 0.07, abs(thread - 0.5)), cell = fbm(q * 2.2 + 9.0);
                float thin = exp(-min(front, back) * 5.0) * 0.6 + smoothstep(0.35, 1.0, v) * 0.7;
                float3 c = lerp(float3(0.010, 0.050, 0.150), float3(0.035, 0.30, 0.50), saturate(thin + 0.35 * wob * v)); c = lerp(c, float3(0.22, 0.66, 0.78), saturate(thin - 0.62) * 0.9);
                c += float3(0.16, 0.34, 0.46) * line1 * (0.25 + 0.75 * v);
                c += float3(0.45, 0.62, 1.0) * exp(-back * 16.0) * 0.8;                                             // moonlight along its back
                // foam: the lip, a torn edge down the hollow, and where it meets the sea
                float torn = 0.05 + 0.34 * cell, lip = smoothstep(0.70, 0.98, v + 0.22 * (cell - 0.5)), edge = 1.0 - smoothstep(torn * 0.45, torn, front / lerp(0.35, 1.5, smoothstep(0.15, 0.9, v)));
                float foot = 1.0 - smoothstep(0.02, 0.10, v + 0.08 * (cell - 0.5)), crest = (1.0 - smoothstep(0.02, 0.10, back - 0.08 * cell)) * smoothstep(0.35, 0.8, v);
                float f = saturate(max(max(lip, edge), max(foot * 0.85, crest)));
                c = lerp(c, float3(0.70, 0.84, 0.98) * (0.62 + 0.62 * cell), f);
                float a = lerp(_Alpha, 0.98, f) * smoothstep(0.0, 0.035, min(front, back) + 0.03 * (cell - 0.35)) * smoothstep(-0.02, 0.05, 1.0 - v + 0.10 * (cell - 0.3)) * smoothstep(0.0, 0.10, v);   // the foot is still sea
                return float4(c * lerp(1.0, 0.55, _Depth), saturate(a));
            }
            ENDCG
        }
    }
}
