// The giant at the organ: skin, cloth, satin, linen, hair, wood by the vertex colour (r * 16: what it is, g: how open it lies),
// in the cathedral's own light. The organ's glow behind him runs along his edges.
Shader "Musician/Figure" {
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Back
        CGINCLUDE
        #include "MusicianCommon.cginc"
        // long hair moves a little
        float3 sway(float3 p, float id) { float k = step(abs(id - 3.0), 0.5) * saturate(-p.y * 0.22); p.x += k * 0.22 * sin(_Time.y * 1.7 + p.y * 0.8 + p.x); p.z += k * 0.12 * sin(_Time.y * 1.3 + p.y * 0.7); return p; }
        ENDCG
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            struct a2v { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; float2 k : TEXCOORD3; };
            v2f vert(a2v v) { v2f o; o.k = float2(v.color.r * 255.0 / 16.0, v.color.g); float4 q = float4(sway(v.vertex.xyz, o.k.x), 1.0); o.pos = UnityObjectToClipPos(q); o.w = mul(unity_ObjectToWorld, q).xyz; o.n = UnityObjectToWorldNormal(v.normal); o.p = v.vertex.xyz; return o; }
            float4 frag(v2f i) : SV_Target {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.w), r = reflect(-v, n); float id = floor(i.k.x + 0.5), ao = i.k.y, nv = saturate(dot(n, v));
                float3 base = float3(0.030, 0.030, 0.040); float gloss = 0.12, tight = 10.0, edge = 0.5;                                              // the coat: black wool
                if (id < 1.5) { base = float3(0.60, 0.60, 0.64); gloss = 0.16; tight = 14.0; edge = 0.35; }                                          // skin
                else if (id < 2.5) base = float3(0.8, 0.8, 0.85);
                else if (id < 3.5) { base = float3(0.016, 0.015, 0.020); gloss = 0.7; tight = 22.0; edge = 0.6; }                                     // hair
                else if (id < 4.5) base *= 0.85 + 0.3 * vnoise(i.p.xy * 9.0 + i.p.z * 7.0);
                else if (id < 5.5) { base = float3(0.036, 0.034, 0.048); gloss = 0.6; tight = 16.0; }                                                // satin
                else if (id < 6.5) { base = float3(0.62, 0.62, 0.66); gloss = 0.05; }                                                                // linen
                else if (id < 7.5) { base = float3(0.13, 0.066, 0.036) * (0.7 + 0.6 * fbm(float2(i.p.x * 0.8 + i.p.y * 5.0, i.p.z * 4.0))); gloss = 0.35; tight = 30.0; }
                else if (id < 8.5) { base = float3(0.55, 0.38, 0.14); gloss = 1.2; tight = 24.0; }
                else base = float3(0.11, 0.016, 0.022);                                                                                               // the cushion
                float3 o = base * cathLight(i.w, n) * lerp(ao * ao, 1.0, 0.12);
                if (id < 1.5) o *= lerp(float3(0.62, 0.60, 0.78), 1.0, smoothstep(0.35, 0.95, ao));                                                   // hollow and cold under the brow and the cheekbones
                float3 sp = _CathMoon.rgb * pow(saturate(dot(r, _CathMoonDir.xyz)), tight), back = 0;
                for (int k = 0; k < 8; k++) {
                    float3 d = _CathL[k].xyz - i.w; float l = max(0.01, length(d)), q = saturate(1.0 - l / max(0.01, _CathL[k].w)); d /= l;
                    sp += _CathC[k].rgb * q * pow(saturate(dot(r, d)), tight); back += _CathC[k].rgb * q * saturate(-dot(v, d) + 0.25);
                }
                o += sp * gloss * ao * (id > 7.5 && id < 8.5 ? base * 2.0 : float3(0.5, 0.5, 0.5));
                o += (back * 0.35 + _CathUp.rgb * 0.5) * pow(1.0 - nv, 3.0) * edge * (0.25 + 0.75 * ao) * (0.8 + 0.5 * _CathBeat);
                return float4(cathFog(o, i.w), 1.0);
            }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 v : POSITION, float4 c : COLOR) : SV_POSITION { return UnityObjectToClipPos(float4(sway(v.xyz, c.r * 255.0 / 16.0), 1.0)); }
            float4 frag() : SV_Target { return 0; }
            ENDCG
        }
    }
}
