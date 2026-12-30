// Behind everything in his scene. _Kind 0: a storm over fire (looked at from the front). 1: the sea of lava (a plane, seen from above). 2: space.
Shader "Deimos/Storm" {
    Properties { _Kind ("Kind", Float) = 0  _Heat ("Heat", Range(0,2)) = 1  _Beat ("Beat", Range(0,1)) = 0  _Flash ("Fire flares up", Range(0,1)) = 0  _Rise ("How high we are", Float) = 0 }
    SubShader {
        Tags { "Queue"="Geometry+400" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float _Kind, _Heat, _Beat, _Flash, _Rise;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz - float3(4000, 0, 0); o.uv = v.texcoord.xy; return o; }
            float h2(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float n2(float2 x) { float2 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(h2(i), h2(i + float2(1,0)), f.x), lerp(h2(i + float2(0,1)), h2(i + float2(1,1)), f.x), f.y); }
            float fbm(float2 p) { float s = 0.0, a = 0.5; for (int k = 0; k < 5; k++) { s += a * n2(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 3.1; a *= 0.5; } return s; }
            float4 frag(v2f i) : SV_Target {
                float t = _Time.y; float3 hot = float3(1.0, 0.34, 0.06), storm = float3(0.10, 0.34, 0.35), o;
                if (_Kind < 0.5) {
                    float2 p = float2(i.uv.x * 5.0, i.uv.y * 3.0 + _Rise * 0.004); float a = fbm(p + float2(t * 0.02, 0.0)), b = fbm(p * 2.1 + a * 2.4 + float2(-t * 0.035, t * 0.01)), up = saturate(i.uv.y * 1.6 - 0.35);
                    o = lerp(float3(0.10, 0.028, 0.010), float3(0.010, 0.026, 0.032), up) * (0.4 + 1.5 * b); o += hot * pow(saturate(b * 1.5 - 0.35), 2.0) * (1.0 - up) * 0.55 * _Heat * (1.0 + 0.5 * _Beat);
                    o += storm * pow(saturate(a * b * 2.7 - 0.3), 2.0) * up * 0.9 + hot * 1.3 * _Flash * pow(saturate(b * 1.35 - 0.25), 2.0) * (1.3 - up);
                } else if (_Kind < 1.5) {
                    float2 p = i.w.xz * 0.16; float a = fbm(p + float2(t * 0.05, t * 0.09)), b = fbm(p * 1.7 + a * 2.0 - t * 0.06), crust = smoothstep(0.38, 0.55, b), far = saturate(i.w.z / 90.0);
                    o = lerp(hot * float3(1.0, 0.72, 0.6) * (0.75 + 1.5 * pow(1.0 - b, 3.0)) * (1.0 + 0.5 * _Beat), float3(0.030, 0.012, 0.010) + hot * 0.05, crust) * _Heat; o = lerp(o, float3(0.16, 0.042, 0.012) * _Heat, far * 0.85);
                } else {
                    float2 p = i.uv * float2(260.0, 150.0), c = floor(p), f = frac(p) - 0.5; float s = h2(c); float2 off = (float2(h2(c + 7.0), h2(c + 13.0)) - 0.5) * 0.7; float d = length(f - off);
                    o = float3(0.7, 0.9, 1.0) * step(0.93, s) * saturate(1.0 - d * 9.0) * (0.3 + 1.6 * h2(c + 3.0)); o += float3(0.012, 0.045, 0.05) * pow(fbm(i.uv * 3.5 + 2.0), 2.0) * 1.4 + hot * 0.05 * _Heat * pow(fbm(i.uv * 4.0 + 9.0), 2.0);
                }
                return float4(o, 1.0);
            }
            ENDCG
        }
    }
}
