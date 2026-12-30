// Five lines of music made of light. Kind 0: a stave bent into a ring, racing outwards. Kind 1: a ribbon of it whipping across
// the picture, its lines shaking like struck strings. Notes ride on both.
Shader "Musician/Staff" {
    Properties { _Kind ("Kind", Float) = 0  [HDR] _Color ("Colour", Color) = (0.6,0.8,1.8,1)  _Alpha ("Alpha", Float) = 1  _Run ("How far (ribbon)", Float) = 1  _Seed ("Seed", Float) = 0  _Shake ("Shake", Float) = 1  _Aspect ("Length / width", Float) = 10 }
    SubShader {
        Tags { "Queue"="Transparent-8" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float _Kind, _Alpha, _Run, _Seed, _Shake, _Aspect; float4 _Color;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            // p.x along the stave, p.y across it, both in line spaces (the lines lie at -2..2); e = one pixel
            float stave(float2 p, float e, float cell) {
                float l = abs(p.y), n = min(2.0, floor(l + 0.5)), d = abs(l - n);
                float s = smoothstep(0.05 + e, 0.05, d) + 0.3 * exp(-d * 7.0) * smoothstep(3.4, 2.0, l);
                float c = floor(p.x / cell), f = (frac(p.x / cell) - 0.5) * cell, h = hash21(float2(c, _Seed));
                if (h > 0.34) {                                                                             // a note: head, stem, sometimes a flag
                    float at = floor(h * 7.0 - 3.0) * 0.5; float2 q = float2(f, p.y - at); float2 r = float2(q.x * 0.94 + q.y * 0.34, q.y * 0.94 - q.x * 0.34);
                    s += 1.5 * smoothstep(0.56 + e, 0.5, length(r * float2(0.78, 1.15))); s += 1.3 * smoothstep(0.09 + e, 0.07, abs(q.x - 0.56)) * step(0.0, q.y) * step(q.y, 3.0);
                    if (h > 0.7) s += 1.3 * smoothstep(0.16 + e, 0.1, abs(q.y - 3.0 + (q.x - 0.56) * 0.9)) * step(0.5, q.x) * step(q.x, 1.5);
                }
                return s;
            }
            float4 frag(v2f i) : SV_Target {
                float a = _Alpha, v; float2 p;
                if (_Kind < 0.5) {
                    float2 q = i.uv * 2.0 - 1.0; float r = length(q), w = atan2(q.y, q.x); clip(1.0 - r);
                    float y = (r - 0.8) / 0.042 + _Shake * 0.35 * sin(w * 9.0 + _Time.y * 23.0 + _Seed); float e = fwidth(y);
                    p = float2((w + 3.14159) / 6.28318 * 108.0 + _Seed * 3.0, y); v = stave(p, e, 4.5);
                } else {
                    float u = i.uv.x, y = (i.uv.y - 0.5) * 11.0; y += 1.7 * sin(u * 5.2 + _Seed) + _Shake * 0.55 * sin(u * 46.0 - _Time.y * 60.0 + _Seed) * sin(u * 3.14159); float e = fwidth(y);
                    p = float2(u * 11.0 * _Aspect - _Time.y * 9.0, y); v = stave(p, e, 6.0);
                    a *= smoothstep(_Run, _Run - 0.05, u) * smoothstep(_Run - 1.05, _Run - 0.35, u); v += 1.8 * smoothstep(0.1, 0.0, abs(u - _Run + 0.03)) * smoothstep(2.6, 1.6, abs(y));
                }
                return float4(_Color.rgb * v * a, 0.0);
            }
            ENDCG
        }
    }
}
