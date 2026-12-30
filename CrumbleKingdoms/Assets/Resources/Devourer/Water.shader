// Endless shallow water, as still as a mirror: the sky stands in it, the halo lays a road of light on it, and waves (_HlRings) run over it.
Shader "Devourer/Water" {
    SubShader {
        Tags { "Queue"="Geometry-30" "RenderType"="Opaque" }
        Cull Off ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HollowCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.w = mul(unity_ObjectToWorld, v).xyz; return o; }
            float road(float3 r, float3 l, float tight) { float3 d = normalize(float3(r.x, r.y * 0.32 + l.y * 0.68, r.z)); return pow(saturate(dot(d, l)), tight); }
            float4 frag(v2f i) : SV_Target {
                float3 w = i.w, e = w - _WorldSpaceCameraPos; float far = length(e); float3 v = e / far; float2 p = w.xz - _HlO.xz; float t = _Time.y;
                float2 g = float2(vn(p * float2(0.55, 1.4) + t * 0.35), vn(p * float2(0.55, 1.4) + 31.0 - t * 0.3)) - 0.5; g += (float2(vn(p * 2.3 - t * 0.6), vn(p * 2.3 + 17.0 + t * 0.5)) - 0.5) * 0.5; g *= 0.055 / (1.0 + far * 0.012);
                float crest = 0.0; [unroll] for (int k = 0; k < 10; k++) { float4 q = _HlRings[k]; if (q.w <= 0.0) continue; float2 d = p - q.xy; float l = length(d * float2(1.0, 1.0)), f = l - q.z * 15.0, a = exp(-f * f * 0.9) * q.w * exp(-q.z * 1.5); g += d / max(l, 0.1) * a * 0.5 * cos(f * 2.2); crest += a * (0.6 + 0.4 * vn(p * 3.0 + t)); }
                float3 n = normalize(float3(g.x, 1.0, g.y)), r = reflect(v, n); r.y = abs(r.y) + 0.002; float3 col = hlCol();
                float fr = 0.34 + 0.66 * pow(1.0 - saturate(-v.y), 3.0); float3 c = hlSky(r) * fr * 0.9 + float3(0.002, 0.004, 0.010);
                float3 lh = normalize(_HlHalo.xyz - w), lo = normalize(_HlHole.xyz - w); c += col * _HlState.z * (road(r, lh, 900.0) * 2.4 + road(r, lh, 90.0) * 0.34 + road(r, lh, 14.0) * 0.06) * (1.0 + 0.5 * _HlState.x); c += lerp(col, float3(0.8, 0.5, 1.2), 0.3) * road(r, lo, 260.0) * 0.8 * _HlState.z;
                c += crest * crest * col * 1.5 + crest * float3(0.05, 0.07, 0.12);
                float glint = smoothstep(0.86, 0.98, vn(p * float2(1.6, 5.0) + float2(t * 0.5, 0.0))) * exp(-far * 0.03); c += glint * col * 0.12;
                float k2 = 1.0 - exp(-far * 0.0055); c = lerp(c, hlSky(normalize(float3(v.x, 0.012, v.z))), k2 * k2);
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
