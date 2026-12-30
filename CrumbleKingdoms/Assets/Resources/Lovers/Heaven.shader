// The skies of the Lovers. _Kind 0: a night over the castle, a light behind the clouds (_Glow). 1: the galaxy they dance on (a plane, added to what is behind it; _Ring: a ring running out over it).
// 2: space in rose and violet, stars. 3: a soft round light (added).
Shader "Lovers/Heaven" {
    Properties { _Kind ("Kind", Float) = 0  _Long ("Width by height", Float) = 1.78  _Glow ("Light", Range(0,2)) = 0  _Beat ("Beat", Range(0,1)) = 0  _Fade ("There", Range(0,1)) = 1  _Ring ("Ring: how far, how strong", Vector) = (0,0,0,0)  _Shift ("Drift", Vector) = (0,0,0,0)  _Src ("Src", Float) = 1  _Dst ("Dst", Float) = 0  _Color ("Colour", Color) = (1,1,1,1) }
    SubShader {
        Tags { "Queue"="Geometry+400" "RenderType"="Opaque" }
        Cull Off ZWrite Off
        Blend [_Src] [_Dst]
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float _Kind, _Long, _Glow, _Beat, _Fade; float4 _Ring, _Shift, _Color;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float h2(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float n2(float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(h2(i), h2(i + float2(1,0)), f.x), lerp(h2(i + float2(0,1)), h2(i + float2(1,1)), f.x), f.y); }
            float fbm(float2 p) { float s = 0.0, a = 0.5; for (int k = 0; k < 5; k++) { s += a * n2(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 3.1; a *= 0.5; } return s; }
            float stars(float2 p, float share, float size) {
                float2 c = floor(p), f = frac(p) - 0.5; float s = h2(c); float2 off = (float2(h2(c + 7.0), h2(c + 13.0)) - 0.5) * 0.7; float d = length(f - off);
                return step(1.0 - share, s) * saturate(1.0 - d / size) * (0.35 + 1.4 * h2(c + 3.0)) * (0.7 + 0.3 * sin(_Time.y * (1.0 + 4.0 * h2(c + 5.0)) + s * 90.0));
            }
            float4 frag(v2f i) : SV_Target {
                float t = _Time.y; float3 o = 0.0; float2 q = (i.uv - 0.5) * float2(_Long, 1.0);
                if (_Kind < 0.5) {
                    o = lerp(float3(0.030, 0.036, 0.105), float3(0.006, 0.009, 0.036), saturate(i.uv.y * 1.3)); o += float3(0.75, 0.82, 1.0) * stars(i.uv * float2(_Long, 1.0) * 70.0, 0.10, 0.10);
                    float a = fbm(q * 4.0 + float2(t * 0.012, 0.0)), c = smoothstep(0.42, 0.75, fbm(q * 5.0 + a * 1.6 + float2(-t * 0.02, 3.0))); float d = length(q - float2(0.0, 0.12)), open = _Glow * exp(-d * d * 9.0);
                    o = lerp(o, float3(0.020, 0.024, 0.060) + float3(0.10, 0.12, 0.24) * pow(a, 2.0), c * 0.85); o += float3(1.0, 0.86, 0.92) * open * (0.35 + 0.9 * (1.0 - c)) * 0.75;
                } else if (_Kind < 1.5) {
                    float2 p = (i.uv - 0.5) * 2.0; float r = length(p), a = atan2(p.y, p.x), w = a - t * 0.05 + 3.4 * log(r + 0.06);
                    float arm = pow(0.5 + 0.5 * cos(2.0 * w), 2.6), cloud = fbm(float2(cos(w), sin(w)) * 2.2 + r * 5.0), dust = fbm(p * 9.0 + 4.0);
                    float dens = arm * (0.35 + 1.1 * cloud) * exp(-r * 1.9) * (0.55 + 0.9 * dust); float3 c = lerp(float3(1.0, 0.72, 0.80), float3(0.34, 0.38, 1.0), smoothstep(0.05, 0.6, r));
                    o = c * dens * 1.25 + float3(1.0, 0.80, 0.66) * 0.9 * exp(-r * r * 26.0); float co = cos(-t * 0.05), si = sin(-t * 0.05); float2 pr = float2(p.x * co - p.y * si, p.x * si + p.y * co);
                    o += float3(0.85, 0.9, 1.0) * (stars(pr * 34.0, 0.30, 0.13) + 0.6 * stars(pr * 62.0 + 9.0, 0.34, 0.16)) * (0.25 + 1.6 * dens + arm * 0.5) * (1.0 + _Beat);
                    o += lerp(float3(1.0, 0.6, 0.75), float3(0.6, 0.75, 1.0), saturate(_Ring.x * 1.4)) * _Ring.y * exp(-pow((r - _Ring.x) * 26.0, 2.0)); o *= smoothstep(1.0, 0.45, r) * _Fade;
                } else if (_Kind < 2.5) {
                    float2 p = q + _Shift.xy; float a = fbm(p * 2.2 + 5.0), b = fbm(p * 3.1 + a * 1.9 + float2(t * 0.006, 0.0)), c = fbm(p * 1.4 + 11.0);
                    o = float3(0.010, 0.010, 0.036); o += float3(0.42, 0.16, 0.58) * pow(saturate(b * 1.55 - 0.42), 2.0) * 0.62; o += float3(0.95, 0.36, 0.50) * pow(saturate(a * b * 2.6 - 0.50), 2.0) * 0.55; o += float3(0.10, 0.26, 0.72) * pow(saturate(c * 1.5 - 0.45), 2.0) * 0.6;
                    o += float3(0.8, 0.87, 1.0) * (stars(p * 46.0, 0.10, 0.075) * 1.5 + stars(p * 95.0 + 3.0, 0.16, 0.12) * 0.6); o *= _Fade * (1.0 + 0.12 * _Beat); o += float3(1.0, 0.9, 0.95) * _Glow;
                } else { float d = length(i.uv - 0.5) * 2.0; o = _Color.rgb * _Color.a * pow(saturate(1.0 - d), 2.0) * _Fade; }
                return float4(max(o, 0.0), 1.0);
            }
            ENDCG
        }
    }
}
