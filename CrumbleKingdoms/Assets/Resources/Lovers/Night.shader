// The cloth the Lovers wear when they are one: a night sky one can put on. uv: x = round the body, y = 0 at the waist .. 1 at the hem (cloth only: _Cloth = 1); uv2 = where the point
// lies when nothing moves, so that the stars stay where they were sewn.
Shader "Lovers/Night" {
    Properties {
        _Top ("Above", Color) = (0.05,0.07,0.24,1)
        _Hem ("Below", Color) = (0.3,0.24,0.62,1)
        _Silver ("Thread", Color) = (0.82,0.9,1,1)
        _Stars ("Stars", Float) = 1
        _Cloth ("Has a hem", Float) = 0
        _Height ("Height of a part", Float) = 1
        _Glow ("Light of its own", Float) = 0
        _BaseColor ("Tint", Color) = (1,1,1,1)
    }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _Top, _Hem, _Silver, _BaseColor, _MainLightPosition, _MainLightColor; float _Stars, _Cloth, _Height, _Glow;
        struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float3 r : TEXCOORD3; };
        struct a2v { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float3 rest : TEXCOORD1; };
        v2f vert(a2v v) {
            v2f o; o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1.0)); o.n = UnityObjectToWorldNormal(v.normal); o.uv = v.uv; o.r = _Cloth > 0.5 ? v.rest : v.vertex.xyz * 1.7 + 3.1; return o;
        }
        float h1(float3 p) { p = frac(p * float3(0.1031, 0.11369, 0.13787)); p += dot(p, p.yzx + 19.19); return frac((p.x + p.y) * p.z); }
        float n3(float3 x) {
            float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(h1(i), h1(i + float3(1,0,0)), f.x), lerp(h1(i + float3(0,1,0)), h1(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(h1(i + float3(0,0,1)), h1(i + float3(1,0,1)), f.x), lerp(h1(i + float3(0,1,1)), h1(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        float stars(float3 p, float cell, float size) {                  // one star in some of the cells, each with its own twinkle
            p *= cell; float3 i = floor(p), f = frac(p) - 0.5; float a = h1(i), b = h1(i + 7.7), c = h1(i + 13.1); if (a < 0.72) return 0.0;
            float d = length(f - (float3(b, c, frac(a * 57.0)) - 0.5) * 0.6); return smoothstep(size, size * 0.25, d) * (0.45 + 0.55 * sin(_Time.y * (1.0 + 3.0 * b) + c * 40.0));
        }
        ENDCG
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target {
                float k = _Cloth > 0.5 ? saturate(i.uv.y) : saturate(1.0 - i.r.y / 1.7 / max(_Height, 0.01)); float3 v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n); float back = dot(n, v) < 0.0; if (back > 0.5) n = -n;
                float3 l = normalize(_MainLightPosition.xyz), sun = _MainLightColor.rgb; float d = saturate(dot(n, l) * 0.8 + 0.2), nv = saturate(dot(n, v)), nh = saturate(dot(n, normalize(l + v)));
                float cloud = n3(i.r * 4.0) * 0.65 + n3(i.r * 9.0) * 0.35; float3 c = lerp(_Top.rgb, _Hem.rgb, _Cloth > 0.5 ? smoothstep(0.1, 1.0, k) : 0.0); c *= 0.75 + 0.6 * cloud; c += _Hem.rgb * 0.35 * smoothstep(0.55, 0.85, cloud);
                float silk = pow(nh, 14.0) * 0.24 + pow(nh, 60.0) * 0.4;
                float3 o = c * (0.42 + 0.85 * d * sun + _Glow) + silk * lerp(_Silver.rgb, _Hem.rgb, 0.35) * sun * 0.6;
                float s = stars(i.r, 9.0, 0.16) + 0.8 * stars(i.r + 4.3, 17.0, 0.2) + 1.2 * stars(i.r + 9.1, 5.0, 0.085); o += s * _Stars * (back > 0.5 ? 0.35 : 1.0) * _Silver.rgb * 1.6;
                if (_Cloth > 0.5) {                                       // embroidery: a silver hem, a thin line above it, arches
                    float u = i.uv.x * 8.0, arch = abs(k - (0.72 + 0.13 * (1.0 - pow(abs(frac(u) * 2.0 - 1.0), 2.2)))), line_ = smoothstep(0.972, 0.978, k) + smoothstep(0.0045, 0.0025, abs(k - 0.952)) + 0.8 * smoothstep(0.0055, 0.003, arch) * step(k, 0.95);
                    o = lerp(o, _Silver.rgb * (0.35 + 0.8 * d + 0.35), saturate(line_));
                }
                o += pow(1.0 - nv, 3.0) * _Hem.rgb * 0.9 * (0.5 + 0.5 * n.y) * (back > 0.5 ? 0.3 : 1.0); if (back > 0.5) o *= 0.55; return float4(o * _BaseColor.rgb, 1.0);
            }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target { return 0; }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target { return 0; }
            ENDCG
        }
    }
}
