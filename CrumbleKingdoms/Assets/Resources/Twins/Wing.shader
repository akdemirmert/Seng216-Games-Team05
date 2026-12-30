// The wings of the woman of the eclipse, all of fire. Every feather knows where it grows and where it points when the wing is folded and when it is open, so one number opens it.
// vertex: x = along, y = across (its outline), z = the same from -1 to 1; uv0 = root open, root folded; uv1 = angle open, angle folded, length, width; uv2 = depth, rank, layer, seed.
Shader "Twins/Wing" {
    Properties {
        [HDR] _Hot ("Heart of the fire", Color) = (3.0,1.9,0.55,1)
        [HDR] _Edge ("Fire", Color) = (2.2,0.82,0.10,1)
        _Deep ("Where it cools", Color) = (0.66,0.16,0.02,1)
        _Metal ("Coverts", Color) = (0.95,0.66,0.24,1)
        _Sun ("Black sun (world), its radius", Vector) = (0,0,0,1)
        _Open ("Open", Float) = 1
        _Show ("There", Range(0,1)) = 1
        _Flare ("Flares up", Float) = 0
        _Fire ("1 = the flames on the feathers (a second layer, see-through)", Float) = 0
        _Dst ("Blend: 0 = solid, 10 = flames", Float) = 0
        _Solid ("Writes depth", Float) = 1
    }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _Hot, _Edge, _Deep, _Metal, _Sun, _MainLightPosition; float _Open, _Show, _Flare, _Fire;
        struct appdata { float4 vertex : POSITION; float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };
        struct v2f { float4 pos : SV_POSITION; float4 f : TEXCOORD0; float3 w : TEXCOORD1; float3 p : TEXCOORD2; float2 s : TEXCOORD3; float3 n : TEXCOORD4; };
        float h3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float n3(float3 x) {
            float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        v2f vert(appdata v) {
            v2f o; float a = v.vertex.x, t = _Time.y, rank = v.uv2.y, k = saturate(_Open * 1.5 - rank * 0.5); k = k * k * (3.0 - 2.0 * k);
            float ang = lerp(v.uv1.y, v.uv1.x, k) + 0.022 * sin(t * 1.5 - rank * 5.0 + v.uv2.w * 3.0) * k, c, s; sincos(ang, s, c);
            float2 d = float2(c, s), q = float2(-s, c); float grow = _Fire * k, len = v.uv1.z * lerp(0.82, 1.0, k) * (1.0 + grow * (0.55 + 0.35 * _Flare)), wide = v.uv1.w * (1.0 + 2.1 * grow);
            float bow = -0.09 * a * a * len + (0.035 + 0.02 * _Fire) * a * a * v.uv1.z * sin(t * 5.2 - a * 5.0 + v.uv2.w * 40.0) * k;
            float2 at = lerp(v.uv0.zw, v.uv0.xy, k) + d * len * a + q * (wide * v.vertex.y + bow); at.y += grow * 0.22 * a * a * len;       // fire bends upwards
            float3 p = float3(at, v.uv2.x - 0.10 * a * a * len * rank - 0.02 * _Fire);
            o.w = mul(unity_ObjectToWorld, float4(p, 1.0)).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.w, 1.0)); o.p = p; o.f = float4(a, v.vertex.z, v.uv2.z, v.uv2.w); o.s = float2(rank, len / max(v.uv1.w, 0.001)); if (_Fire * v.uv2.z > 1.5) o.pos = 0.0;
            o.n = normalize(mul((float3x3)unity_ObjectToWorld, float3(q * v.vertex.z * 0.75 + d * 0.25, -1.0))); return o;
        }
        float there(v2f i) { float n = n3(i.p * 15.0) * 0.7 + n3(i.p * 34.0) * 0.3, gone = (1.0 - _Show) * 1.08, left = n - gone + 0.04; clip(gone > 0.0 ? left : 1.0); return gone > 0.0 ? saturate(1.0 - left * 13.0) : 0.0; }
        ENDCG
        Pass {
            Blend One [_Dst]
            ZWrite [_Solid]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target {
                float gone = there(i), a = i.f.x, e = abs(i.f.y), layer = i.f.z, plate = saturate(layer - 1.0), t = _Time.y, seed = i.f.w * 31.0;
                if (_Fire > 0.5) {                                                         // the flames that stand on the long feathers
                    float n = n3(float3(a * i.s.y * 0.34 - t * 3.1, i.f.y * 1.5 + seed, t * 0.9)) * 0.62 + n3(float3(a * i.s.y * 0.8 - t * 5.2, i.f.y * 3.2 - seed, t * 1.4)) * 0.38;
                    float k = smoothstep(0.42, 0.92, n + (1.0 - a) * 0.62 - e * e * 0.60 + 0.16 * _Flare) * smoothstep(0.22, 0.62, a) * smoothstep(1.0, 0.8, a) * (1.0 - e * e);
                    float3 c = (lerp(_Deep.rgb, _Edge.rgb, smoothstep(0.0, 0.55, k)) + _Hot.rgb * k * k * k * 0.5) * k * (0.48 + 0.3 * _Flare);
                    return float4(c * _Show, k * 0.22 * _Show);
                }
                float barb = 0.5 + 0.5 * sin((a * i.s.y - e * 0.9) * 13.0), under = smoothstep(0.02, 0.5, a), rib = 1.0 - smoothstep(0.0, 0.09, e), aa = fwidth(e) * 1.5 + 0.02;
                float3 v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n), l = normalize(_MainLightPosition.xyz), h = normalize(l + v);
                // the long feathers burn: fire runs along them from the root, their tips come apart in tongues
                float f = n3(float3(a * i.s.y * 0.42 - t * 2.3, i.f.y * 1.2 + seed, t * 0.5)) * 0.64 + n3(float3(a * i.s.y * 1.1 - t * 4.0, i.f.y * 2.8 - seed, t * 0.8)) * 0.36;
                if (layer < 1.5) clip((1.0 - a) * 1.5 + f * 0.95 - e * 0.5 * a - 0.30);
                float heat = -0.02 + 0.95 * f + 0.26 * rib * (1.0 - 0.6 * a) - 0.24 * e + 0.10 * barb + 0.16 * a + 0.2 * _Flare;
                float3 o = lerp(_Deep.rgb, _Edge.rgb, smoothstep(0.24, 0.68, heat)); o = lerp(o, _Hot.rgb, smoothstep(0.66, 1.05, heat)) * (0.35 + 0.65 * under) * (0.8 + 0.2 * barb);
                float line_ = smoothstep(0.80 - aa, 0.97, e);
                // the black sun shines through whatever is near it
                float d = length(i.w.xy - _Sun.xy) / max(_Sun.w, 0.01); o += _Edge.rgb * 0.22 * exp(-max(d - 0.85, 0.0) * 1.5) * _Sun.z * (0.3 + 0.7 * under);
                // the coverts: plates of gold and silver with the fire between them
                float nh = saturate(dot(n, h)), lit = saturate(dot(n, l) * 0.6 + 0.4); float3 r = reflect(-v, n);
                float3 m = _Metal.rgb * (0.12 + 0.60 * lit + 0.42 * smoothstep(-0.1, 0.7, r.y)) * (0.2 + 0.8 * under) * (0.86 + 0.14 * barb) + (_Metal.rgb + 0.2) * pow(nh, 30.0) * 0.8 + _Edge.rgb * (line_ * 0.45 + 0.75 * f * f);
                o = lerp(o, m, plate * 0.8);
                return float4(o + gone * float3(3.4, 1.5, 0.45), 1.0);
            }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target { there(i); return 0; }
            ENDCG
        }
    }
}
