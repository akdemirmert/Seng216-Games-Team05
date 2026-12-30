// Light as a weapon. _Kind: 0 the line something is about to fly along, 1 a pillar, 2 a lance (head at u = 1), 3 a ring on the ground,
// 4 a scream (arcs running to u = 1), 5 a slash, 6 a soft spot, 7 a wave that breaks towards u = 1. _K: how far along it is (0..1).
Shader "Devourer/Ray" {
    Properties { _Kind ("Kind", Float) = 0  _K ("K", Float) = 1  _Alpha ("Alpha", Float) = 1  [HDR] _Color ("Color", Color) = (1,0.7,0.3,1)  _Aspect ("Length / width", Float) = 1  _Seed ("Seed", Float) = 0 }
    SubShader {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One One
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HollowCommon.cginc"
            float _Kind, _K, _Alpha, _Aspect, _Seed; float4 _Color;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float4 frag(v2f i) : SV_Target {
                float2 u = i.uv; float t = _Time.y, y = abs(u.y - 0.5) * 2.0, s = 0.0, hot = 0.0;
                if (_Kind < 0.5) { float d = u.x * _Aspect, dash = smoothstep(0.25, 0.4, abs(frac(d * 0.7 - t * 3.5) - 0.5)); float edge = smoothstep(0.06, 0.0, abs(y - lerp(0.9, 0.16, _K))) ; s = edge * (0.5 + 0.7 * dash) + exp(-y * y * 9.0) * 0.16 * (0.4 + _K) + smoothstep(0.05, 0.0, y) * _K * 0.8; s *= smoothstep(0.0, 0.05, u.x) * smoothstep(1.0, 0.95, u.x); }
                else if (_Kind < 1.5) { y = abs(u.x - 0.5) * 2.0; float w = max(0.015, _K * 0.42), n = vn(float2(u.y * 9.0 - t * 5.0 + _Seed, u.x * 3.0)), k = y / w + (n - 0.5) * 0.45; s = smoothstep(1.0, 0.1, k) * 1.5 + exp(-y * 5.5) * 0.30 * saturate(_K * 2.0); hot = smoothstep(0.55, 0.0, k); float up = smoothstep(1.0, 0.45, u.y); s *= up * (0.8 + 0.4 * n) * smoothstep(1.0, 0.35, y); hot *= up; s += exp(-u.y * 30.0) * pow(saturate(1.0 - y), 2.0) * 1.6 * _K; }
                else if (_Kind < 2.5) { float w = pow(saturate(u.x / 0.86), 1.6) * smoothstep(0.93, 0.80, u.x) * 0.8 + 0.02, k = y / w, n = vn(float2(u.x * _Aspect * 1.5 - t * 14.0 + _Seed, u.y * 4.0)); s = smoothstep(1.0, 0.0, k) * u.x * (0.55 + 0.7 * n); hot = smoothstep(0.45, 0.0, k) * smoothstep(0.35, 1.0, u.x); s += exp(-length(float2((u.x - 0.84) * _Aspect, (u.y - 0.5) * 2.0)) * 3.6) * 1.2; float ed = smoothstep(1.0, 0.5, y) * smoothstep(1.0, 0.90, u.x); s *= ed; hot *= ed; }
                else if (_Kind < 3.5) { float2 p = (u - 0.5) * 2.0; float r = length(p), a = atan2(p.y, p.x), l = lerp(0.95, 0.1, _K); s = exp(-pow((r - 0.86) * 24.0, 2.0)) * 0.9 + exp(-pow((r - l) * 18.0, 2.0)) * 0.9 + step(r, 0.86) * 0.10 * (0.5 + 1.5 * _K); s += smoothstep(0.42, 0.5, abs(frac(a / 6.2832 * 16.0 + t * 0.4) - 0.5)) * smoothstep(0.06, 0.0, abs(r - 0.77)) * 0.8; s *= smoothstep(1.0, 0.94, r); }
                else if (_Kind < 4.5) { float2 p = float2(u.x, (u.y - 0.5) * 1.5); float r = length(p), a = abs(atan2(p.y, p.x)), w = frac(r * 5.0 - t * 4.5 + 0.15 * vn(float2(a * 9.0, t * 6.0))); s = (exp(-w * 5.0) + 0.25) * smoothstep(0.62, 0.42, a + 0.05 * sin(r * 40.0)) * smoothstep(0.0, 0.08, r) * smoothstep(_K, _K - 0.2, r) * 0.8; hot = exp(-w * 11.0) * s; }
                else if (_Kind < 5.5) { float2 p = float2((u.x - 0.5) * 2.0, u.y * 1.6 - 0.5); float arc = length(p - float2(0.0, -0.55)) - 1.05, along = saturate((p.x + 1.0) * 0.5), w = 0.22 * sin(along * 3.1416) * smoothstep(_K - 0.05, _K - 0.6, abs(along - 0.5) * 0.2); float k = abs(arc + 0.1) / max(0.002, w); s = smoothstep(1.0, 0.0, k) * smoothstep(_K + 0.02, _K - 0.12, along) * smoothstep(_K - 0.95, _K - 0.35, along); hot = smoothstep(0.4, 0.0, k) * s; s *= 1.6; }
                else if (_Kind > 6.5) { float f = saturate(u.x / 0.78), top = 0.86 * pow(f, 1.9) * smoothstep(0.86, 0.76, u.x), n = vn(float2(u.x * 11.0 - t * 7.0 + _Seed, u.y * 6.0)); top *= 0.88 + 0.2 * n; float below = smoothstep(top, top - 0.10, u.y); s = below * (0.10 + 0.55 * f * f) * (0.4 + 1.0 * n) * (0.3 + 0.9 * saturate(u.y / max(0.02, top))) + exp(-abs(u.y - top) * 20.0) * f * f * 1.4 * smoothstep(0.92, 0.80, u.x) + exp(-abs(u.x - 0.79) * 30.0) * smoothstep(0.80, 0.2, u.y) * 0.8; hot = below * smoothstep(0.70, 0.79, u.x) * smoothstep(0.84, 0.79, u.x) * 0.45; s *= smoothstep(0.0, 0.2, u.x); }
                else { float r = length((u - 0.5) * 2.0); s = pow(saturate(1.0 - r), 2.2) * 1.2; hot = pow(saturate(1.0 - r * 1.8), 3.0); }
                return float4((s * _Color.rgb + hot * float3(1.6, 1.4, 1.15)) * _Alpha, 1.0);
            }
            ENDCG
        }
    }
}
