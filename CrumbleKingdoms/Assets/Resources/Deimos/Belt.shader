// Dust and embers of the broken world, streaming past in a band (a quad; its edges fade out).
Shader "Deimos/Belt" {
    Properties { _Seed ("Seed", Float) = 0  _Speed ("Speed", Float) = 1  _Alpha ("Alpha", Float) = 1  _Long ("Length by height", Float) = 10  _Hot ("Glow", Float) = 1 }
    SubShader {
        Tags { "Queue"="Transparent-30" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha  ZWrite Off  Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Seed, _Speed, _Alpha, _Long, _Hot;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float h2(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float n2(float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(h2(i), h2(i + float2(1,0)), f.x), lerp(h2(i + float2(0,1)), h2(i + float2(1,1)), f.x), f.y); }
            float fbm(float2 p) { float s = 0.0, a = 0.5; for (int k = 0; k < 4; k++) { s += a * n2(p); p = p * 2.03 + float2(17.1, 9.2); a *= 0.5; } return s; }
            float4 frag(v2f i) : SV_Target {
                float t = _Time.y * _Speed * 0.12; float2 p = float2(i.uv.x * _Long + t + _Seed, i.uv.y * 1.7 + _Seed); float w = fbm(p * 0.8 + float2(0.0, t * 0.3)), d = fbm(p * float2(1.3, 2.6) + w * 1.6);
                float y = i.uv.y + (w - 0.47) * 0.42, band = smoothstep(0.02, 0.42, y) * smoothstep(0.98, 0.52, y) * smoothstep(0.0, 0.14, i.uv.x) * smoothstep(1.0, 0.86, i.uv.x) * smoothstep(0.0, 0.1, i.uv.y) * smoothstep(1.0, 0.9, i.uv.y);
                float a = band * saturate(d * 1.9 - 0.45), glow = pow(saturate(1.0 - y * 1.25), 2.0) * _Hot; float3 c = lerp(float3(0.035, 0.05, 0.06), float3(0.95, 0.27, 0.05), saturate(glow * d * 1.7)) * (0.5 + 1.1 * d);
                return float4(c * a * _Alpha, a * _Alpha * 0.8);
            }
            ENDCG
        }
    }
}
