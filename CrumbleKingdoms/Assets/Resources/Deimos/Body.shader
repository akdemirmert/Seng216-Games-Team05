// Deimos: burnt skin, a singed mane, iron, leather. Vertex colour: r = what it is (0 skin, 1 hair, 2 iron, 3 leather, 4 eyes and teeth), g = how open
// it lies. He is cracked like a statue, and what is in the cracks is what the earth has in it: round _Zone, and all over him as his fury grows.
Shader "Deimos/Body" {
    Properties {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Fury ("Fury", Range(0,1)) = 0
        _Zone ("Cracks (object space, w = radius)", Vector) = (0,0,0,0)
        _Rim ("Light behind him", Float) = 0.35
        _Fire ("Light from below", Float) = 0
        _Seed ("Seed", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float4 _BaseColor, _Zone, _MainLightPosition, _MainLightColor; float _Fury, _Rim, _Fire, _Seed;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; float4 c : COLOR; };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); o.p = v.vertex.xyz; o.c = v.color; return o; }
            float h3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float n3(float3 x) {
                float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float fbm(float3 p) { return n3(p) * 0.533 + n3(p * 2.03 + 7.1) * 0.267 + n3(p * 4.1 + 3.7) * 0.133 + n3(p * 8.3 + 1.9) * 0.067; }
            float4 frag(v2f i) : SV_Target {
                float id = round(i.c.r * 255.0 / 50.0), ao = i.c.g; float3 v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n); if (dot(n, v) < 0.0) n = -n;
                float3 p = i.p + _Seed; float a = fbm(p * 1.3), b = fbm(p * 4.3 + 5.0); float3 storm = float3(0.42, 0.95, 0.92), c, glow = 0; float gloss = 0.12, tight = 20.0;
                if (id < 0.5) {
                    c = float3(0.35, 0.18, 0.11) * (0.55 + 0.8 * a) * (0.8 + 0.4 * b); c *= 1.0 - 0.45 * saturate((fbm(p * 0.8 + 11.0) - 0.5) * 4.0);
                    float vein = abs(fbm(p * float3(1.05, 0.75, 1.05) + 3.0) * 2.0 - 1.0), zone = saturate(1.25 - length(i.p - _Zone.xyz) / max(_Zone.w, 0.01)) * step(0.01, _Zone.w); zone = max(zone, saturate(_Fury * 1.7 - 0.15 - fbm(p * 0.6 + 21.0)));
                    float beat = 0.8 + 0.2 * sin(_Time.y * (3.0 + 5.0 * _Fury) + a * 9.0); c = lerp(c, float3(0.03, 0.026, 0.03), saturate(1.0 - vein * 4.5) * zone * 0.85); glow = lerp(float3(1.5, 0.3, 0.03), float3(2.0, 0.95, 0.25), pow(saturate(1.0 - vein * 26.0), 2.0)) * pow(saturate(1.0 - vein * 13.0), 1.4) * zone * (0.9 + 1.3 * _Fury) * beat;
                } else if (id < 1.5) { c = float3(0.058, 0.047, 0.046) * (0.6 + 0.9 * b); gloss = 0.35; }
                else if (id < 2.5) { float r = saturate((a - 0.45) * 4.0); c = lerp(float3(0.25, 0.27, 0.28), float3(0.17, 0.27, 0.24), r) * (0.6 + 0.8 * b); gloss = 0.9; tight = 36.0; }
                else if (id < 3.5) { c = float3(0.075, 0.046, 0.036) * (0.5 + 1.0 * a) * (0.75 + 0.5 * b); gloss = 0.1; }
                else { c = 0.4; glow = float3(1.5, 0.95, 0.5) * (1.0 + 1.6 * _Fury); }
                float3 l = normalize(_MainLightPosition.xyz); float d = saturate(dot(n, l) * 0.85 + 0.15), nv = saturate(dot(n, v)); float3 h = normalize(l + v);
                float3 o = c * _BaseColor.rgb * (d * _MainLightColor.rgb * 0.95 + float3(0.34, 0.38, 0.42) + 0.14 * n.y) * (0.3 + 0.7 * ao) + _MainLightColor.rgb * pow(saturate(dot(n, h)), tight) * gloss * 0.45 * ao;
                float up = saturate(0.35 - 0.65 * n.y); o += c * float3(5.2, 2.2, 0.6) * up * _Fire + float3(1.0, 0.42, 0.12) * up * pow(1.0 - nv, 2.0) * _Fire * 0.5;
                o += storm * pow(1.0 - nv, 3.2) * _Rim * (0.4 + 0.6 * saturate(0.4 + 0.6 * n.y)) * (0.4 + 0.6 * ao) + glow; return float4(o, 1.0);
            }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 vert(float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
            float4 frag() : SV_Target { return 0; }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 vert(float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
            float4 frag() : SV_Target { return 0; }
            ENDCG
        }
    }
}
