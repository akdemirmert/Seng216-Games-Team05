// Stained glass, lit from behind. Kind 0: a lancet (two lights under a small rose). Kind 1: a rose window. _Break 0..1 knocks the panes out.
Shader "Musician/Glass" {
    Properties { _Kind ("Kind", Float) = 0  _Seed ("Seed", Float) = 0  _Break ("Broken", Float) = 0  _Power ("Light", Float) = 1  _Fire ("Fire behind", Float) = 0  _Aspect ("Height / width", Float) = 3 }
    SubShader {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float _Kind, _Seed, _Break, _Power, _Fire, _Aspect;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float3 jewel(float h) { h = frac(h); return h < 0.3 ? float3(0.05, 0.16, 0.95) : h < 0.55 ? float3(0.85, 0.03, 0.09) : h < 0.72 ? float3(0.95, 0.5, 0.06) : h < 0.86 ? float3(0.06, 0.55, 0.35) : float3(0.5, 0.1, 0.85); }
            float lancet(float2 p, float w, float spring) {                                                // > 0 inside a pointed arch: half width w, springing at y = spring
                if (p.y < spring) return min(w - abs(p.x), p.y); float r = w * 2.0; return r - length(float2(abs(p.x) + w, p.y - spring)); }
            float3 cells(float2 p, float scale, out float lead, out float id) {                              // small panes
                float2 g = p * scale, c = floor(g), f = frac(g); float d1 = 9.0, d2 = 9.0; float2 best = 0;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 o = float2(x, y), q = o + 0.15 + 0.7 * hash22(c + o + _Seed) - f; float d = dot(q, q); if (d < d1) { d2 = d1; d1 = d; best = c + o; } else if (d < d2) d2 = d; }
                lead = smoothstep(0.05, 0.11, sqrt(d2) - sqrt(d1)); id = hash21(best + _Seed * 1.7); return jewel(id * 3.1 + _Seed * 0.13); }
            float4 frag(v2f i) : SV_Target {
                float3 col = 0; float lead = 1.0, id = 0.0, inside; float2 p;
                if (_Kind < 0.5) {
                    p = float2(i.uv.x - 0.5, i.uv.y * _Aspect); float spring = _Aspect - 0.5 * 1.7321; inside = lancet(p, 0.5, spring); clip(inside);
                    float2 q = float2(abs(p.x) - 0.25, p.y); float sub = lancet(q, 0.215, spring - 0.12); float2 ro = p - float2(0, spring + 0.42); float rr = 0.2 - length(ro);
                    float frame = max(sub, rr); col = cells(p + float2(0, _Seed), 7.0, lead, id);
                    if (rr > 0.0) { float a = atan2(ro.y, ro.x); float pet = floor((a + 3.1416) * 1.2732); col = length(ro) < 0.06 ? float3(1, 0.75, 0.3) : jewel(pet * 0.37 + _Seed); id = hash21(float2(pet, _Seed)); lead = smoothstep(0.0, 0.015, abs(sin(a * 4.0)) * length(ro)) * smoothstep(0.0, 0.012, abs(length(ro) - 0.06)); }
                    float fig = smoothstep(0.1, 0.06, length((q - float2(0, spring * 0.62)) * float2(1, 1))) + smoothstep(0.13, 0.1, abs(q.x) + max(0.0, abs(q.y - spring * 0.36) - 0.42) * 0.7);   // a saint in each light
                    col = lerp(col, float3(1.0, 0.72, 0.32) * (0.55 + 0.6 * id), saturate(fig) * 0.75); lead *= smoothstep(0.0, 0.02, frame); lead *= smoothstep(0.0, 0.012, abs(frac(p.y * 1.6) - 0.5) );
                } else {
                    p = i.uv - 0.5; float r = length(p) * 2.0, a = atan2(p.y, p.x); inside = 1.0 - r; clip(inside);
                    float n = r < 0.34 ? 8.0 : r < 0.68 ? 16.0 : 24.0, ring = r < 0.12 ? 0.0 : r < 0.34 ? 1.0 : r < 0.68 ? 2.0 : 3.0; float s = a / 6.2832 * n + 0.5 * fmod(ring, 2.0), k = floor(s), f = frac(s) - 0.5;
                    id = hash21(float2(fmod(k + 96.0, n), ring + _Seed)); col = ring < 0.5 ? float3(1.0, 0.8, 0.35) : jewel(fmod(k + 96.0, 2.0) * 0.3 + ring * 0.27 + _Seed * 0.1) * (0.8 + 0.5 * id);
                    float edge = min(abs(r - 0.12), min(abs(r - 0.34), abs(r - 0.68))); lead = smoothstep(0.012, 0.026, edge) * smoothstep(0.02, 0.045, (0.5 - abs(f)) * r * 6.2832 / n * 1.6); lead *= smoothstep(0.0, 0.05, inside);
                    float2 c = float2(f * r * 6.2832 / n, (r - (ring < 1.5 ? 0.24 : ring < 2.5 ? 0.53 : 0.85)) * 0.9); float orb = length(c); col = lerp(col, jewel(ring * 0.41 + 0.2), smoothstep(0.09, 0.07, orb) * step(0.5, ring)); lead *= step(ring, 0.5) + step(0.5, ring) * smoothstep(0.0, 0.012, abs(orb - 0.08));
                }
                float glow = (0.5 + 0.35 * vnoise(i.uv * 7.0 + _Time.y * 0.1) + 0.5 * _CathBeat) * _Power;
                float3 behind = lerp(float3(0.10, 0.17, 0.42), float3(2.6, 0.62, 0.1), _Fire) * (0.6 + 0.5 * fbm(i.uv * 3.0 + float2(0, -_Time.y * 0.9 * _Fire)));
                float3 light = lerp(float3(0.62, 0.72, 1.05), float3(1.9, 0.75, 0.3), _Fire);
                float gone = step(hash21(float2(id * 91.0, _Seed + 2.0)) * 0.999 + 0.001, _Break);
                float3 o = lerp(col * light * glow * 1.7, behind, gone) * lead + 0.004;
                return float4(lerp(o, cathFog(o, i.w), 0.55), 1.0);
            }
            ENDCG
        }
    }
}
