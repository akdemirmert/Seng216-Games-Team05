// A sheet of music: aged paper, staves and notes drawn in ink. _Burn eats it from the corners with a glowing edge.
Shader "Musician/Paper" {
    Properties { _Burn ("Burnt", Range(0,1)) = 0  _Seed ("Seed", Float) = 0  _Tint ("Tint", Color) = (1,0.95,0.84,1)  _Glow ("Glow", Float) = 0.12  _Staves ("Staves", Float) = 5 }
    SubShader {
        Tags { "Queue"="AlphaTest+20" "RenderType"="TransparentCutout" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float _Burn, _Seed, _Glow, _Staves; float4 _Tint;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            float4 frag(v2f i) : SV_Target {
                float2 uv = i.uv; float edge = min(min(uv.x, 1 - uv.x), min(uv.y, 1 - uv.y));
                float b = fbm(uv * 4.0 + _Seed) * 0.75 + edge * 1.1; float front = b - _Burn * 1.35 + 0.02; clip(_Burn > 0.001 ? front : 1.0);
                float aa = max(fwidth(uv.y) * _Staves * 9.0, 0.001);
                float y = (uv.y - 0.06) / 0.88 * _Staves, row = floor(y), f = frac(y); float l = (f - 0.28) / 0.44 * 4.0; float ink = 0.0;
                if (l > -0.5 && l < 4.5 && uv.x > 0.07 && uv.x < 0.93 && row >= 0.0 && row < _Staves) {
                    ink = smoothstep(0.1 + aa * 5.0, 0.04, abs(frac(l + 0.5) - 0.5)) * 0.75;
                    ink = max(ink, smoothstep(0.004, 0.002, abs(frac((uv.x - 0.07) / 0.215 + 0.001) * 0.215 - 0.003)) * step(0.0, l) * step(l, 4.0)); }
                if (row >= 0.0 && row < _Staves && uv.x > 0.12 && uv.x < 0.92) {                             // notes: heads, stems, beams
                    float c = floor(uv.x / 0.052); float h = hash21(float2(c, row + _Seed)); float at = h * 5.0 - 0.5; float2 d = float2((frac(uv.x / 0.052) - 0.5) * 0.052, (l - at) * 0.44 / _Staves / 4.0 * 0.88 );
                    if (hash21(float2(c + 9.0, row * 3.0 + _Seed)) > 0.22) { ink = max(ink, smoothstep(0.0125, 0.0095, length(d * float2(1.0, 1.35)))); ink = max(ink, smoothstep(0.0032, 0.0016, abs(d.x - 0.01)) * step(at, l) * step(l, at + 3.4)); ink = max(ink, step(abs(l - at - 3.3), 0.22) * step(0.5, hash21(float2(floor(c / 2.0), row + _Seed))) * step(0.01 - 0.052 * fmod(c, 2.0) * -1.0 - 0.05, d.x) * step(d.x, 0.036)); } }
                float3 col = _Tint.rgb * (0.86 + 0.2 * fbm(uv * 6.0 + _Seed)) * (0.75 + 0.25 * smoothstep(0.0, 0.1, edge)); col = lerp(col, float3(0.035, 0.025, 0.03), ink);
                float shade = 0.62 + 0.38 * abs(normalize(i.n).z); col *= shade * (0.8 + _Glow);
                if (_Burn > 0.001) { float char1 = smoothstep(0.16, 0.0, front); col = lerp(col, float3(0.02, 0.01, 0.008), char1); col += smoothstep(0.05, 0.0, front) * float3(5.0, 1.5, 0.25) * (0.6 + 0.6 * vnoise(uv * 30.0 + _Time.y * 8.0)); }
                return float4(col, 1.0);
            }
            ENDCG
        }
    }
}
