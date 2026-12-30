// Everything the opera house is dressed in. Kind: 0 gilded panels, 1 coffers of the vault, 2 a running gold moulding, 3 damask, 4 the velvet of the curtains,
// 5 cut glass. uv counts whole panels (0, 1), metres (2, 3), or 0..1 across and metres up (4); the red of the vertex colour is how much light gets there.
Shader "Musician/Opera" {
    Properties { _Kind ("Kind", Float) = 0  _Ground ("Ground", Color) = (0.2,0.02,0.03,1)  _Gold ("Gold", Color) = (0.85,0.55,0.2,1)  _Aspect ("Panel width / height", Float) = 1  _Sway ("Sway", Float) = 0  _Glow ("Light of its own", Float) = 0 }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float _Kind, _Aspect, _Sway, _Glow; float4 _Ground, _Gold;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float4 k : TEXCOORD3; };
            v2f vert(appdata_full v) {
                v2f o; float4 w = mul(unity_ObjectToWorld, v.vertex); float free = saturate(1.0 - v.texcoord.y / 40.0);
                w.z += _Sway * free * (sin(_Time.y * 0.7 + v.texcoord.x * 9.0 + w.y * 0.08) * 0.22 + _CathBeat * 0.12 * sin(v.texcoord.x * 40.0)); w.x += _Sway * free * sin(_Time.y * 0.5 + w.y * 0.1) * 0.18;
                o.w = w.xyz; o.pos = mul(UNITY_MATRIX_VP, w); o.n = UnityObjectToWorldNormal(v.normal); o.uv = v.texcoord.xy; o.k = v.color; return o;
            }
            float ridge(float d, float w) { return smoothstep(w, 0.0, abs(d)); }
            float scroll(float2 q, float s) { float r = length(q), a = atan2(q.y, q.x * s); return smoothstep(0.35, 1.0, cos(a + log(r + 0.012) * 4.6)) * smoothstep(0.21, 0.17, r) + smoothstep(0.035, 0.02, r); }
            float relief(float2 uv) {                                                                      // 0: the ground, up to 1: gold standing out of it
                float2 f = frac(uv) - 0.5; float o = 0.0;
                if (_Kind < 0.5) {
                    float2 p = float2(f.x * _Aspect, f.y), b = float2(_Aspect * 0.5, 0.5); float d = min(b.x - abs(p.x), b.y - abs(p.y)), r = length(p), h = smoothstep(0.075, 0.055, d) * 0.8;
                    h = max(h, smoothstep(0.022, 0.01, length(float2((frac(uv.x * _Aspect * 13.0) - 0.5) / 13.0, abs(p.y) - 0.462))));
                    h = max(h, ridge(d - 0.12, 0.014) * 0.6); h = max(h, ridge(r - 0.27, 0.028)); h = max(h, ridge(r - 0.215, 0.012) * 0.7);
                    float lyre = ridge(abs(p.x) - 0.075 - 0.045 * cos((p.y + 0.03) * 21.0), 0.02) * step(abs(p.y), 0.125) + ridge(p.y - 0.1, 0.014) * step(abs(p.x), 0.13) + ridge(p.y + 0.13, 0.02) * step(abs(p.x), 0.07) + ridge(frac(p.x * 36.0) - 0.5, 0.3) * 0.5 * step(abs(p.x), 0.05) * step(abs(p.y), 0.1);
                    h = max(h, saturate(lyre)); float x = abs(p.x) - 0.5; h = max(h, scroll(float2(x, p.y - 0.12), 1.0)); h = max(h, scroll(float2(x, p.y + 0.12), 1.0) );
                    x = abs(p.x) - 0.95; h = max(h, scroll(float2(x, p.y - 0.1), -1.0)); h = max(h, scroll(float2(x, p.y + 0.1), -1.0));
                    o = h * step(0.0, b.x - abs(p.x));
                } else if (_Kind < 1.5) {
                    float2 q = abs(f); float d = 0.5 - max(q.x, q.y), r = length(f), a = atan2(f.y, f.x); float h = smoothstep(0.09, 0.075, d) * 0.7 + ridge(d - 0.045, 0.02) * 0.3; h = max(h, ridge(d - 0.13, 0.02) * 0.55);
                    o = max(h, smoothstep(0.03, 0.0, r - 0.13 - 0.09 * abs(cos(a * 4.0))) * (0.6 + 0.4 * abs(sin(a * 4.0))));
                } else { float u = frac(uv.x * 0.8), v = uv.y; float leaf = smoothstep(0.32, 0.2, length(float2((u - 0.5) * 0.9, (v - 0.5) * 0.8 + 0.25 * (u - 0.5)))); o = max(leaf * 0.8 * (0.6 + 0.4 * abs(sin((v - 0.5 + u) * 16.0))), smoothstep(0.32, 0.42, abs(v - 0.5)) * 0.6); }
                return o;
            }
            float4 frag(v2f i, float face : VFACE) : SV_Target {
                float3 n = normalize(i.n) * (face > 0 ? 1.0 : -1.0), v = normalize(_WorldSpaceCameraPos - i.w), col, o; float spec = 0.0, open = i.k.r;
                if (_Kind > 4.5) {                                                                          // cut glass
                    float id = i.uv.x; float3 r = reflect(-v, n); float g = pow(abs(sin(dot(r, float3(17.0, 29.0, 11.0)) + id * 40.0 + _Time.y * (0.5 + id))), 14.0);
                    float3 hue = lerp(float3(1.0, 0.86, 0.62), 0.6 + 0.6 * cos(6.283 * (id * 3.0 + float3(0.0, 0.33, 0.67))), 0.3); o = float3(0.34, 0.24, 0.15) * (0.5 + 0.5 * n.y + 0.4 * id) + hue * g * (2.2 + 1.6 * _CathBeat); return float4(cathFog(o, i.w), 1.0);
                }
                if (_Kind < 2.5) {
                    float e = 0.006, h = relief(i.uv), hx = relief(i.uv + float2(e, 0.0)) - h, hy = relief(i.uv + float2(0.0, e)) - h;
                    float3 px = ddx(i.w), py = ddy(i.w); float2 ux = ddx(i.uv), uy = ddy(i.uv); float det = ux.x * uy.y - ux.y * uy.x; float3 t = normalize((px * uy.y - py * ux.y) * sign(det) + 1e-6), b = normalize((py * ux.x - px * uy.x) * sign(det) + 1e-6);
                    float far = saturate(1.0 - max(length(ux), length(uy)) * 9.0); n = normalize(n - (t * hx + b * hy) * 9.0 * far);
                    float gold = _Kind > 1.5 ? 1.0 : smoothstep(0.1, 0.35, h); col = lerp(_Ground.rgb * (0.75 + 0.4 * fbm(i.uv * 5.0)), _Gold.rgb * (0.55 + 0.5 * h), gold); spec = lerp(0.25, 1.0, gold);
                } else if (_Kind < 3.5) {                                                                  // damask: the same ornament, woven, just a little lighter
                    float2 g = i.uv / float2(3.0, 4.4); g.x += 0.5 * fmod(abs(floor(g.y)), 2.0); float2 f = frac(g) - 0.5; float r = length(f * float2(1.0, 1.25)), a = atan2(f.y, f.x);
                    float w = smoothstep(0.04, 0.0, r - 0.2 - 0.13 * cos(a * 6.0) * sin(r * 9.0)) * 0.7 + smoothstep(0.035, 0.0, abs(abs(f.x) + abs(f.y) - 0.47)); col = _Ground.rgb * (0.7 + 0.75 * saturate(w)) * (0.8 + 0.4 * fbm(i.uv * 0.4)); spec = 0.06;
                } else {                                                                                   // velvet, gold braid at the edge, a fringe at the foot
                    float edge = smoothstep(0.034, 0.028, i.uv.x), foot = smoothstep(1.5, 1.35, i.uv.y), gold = max(edge, foot); float thread = edge > foot ? 0.6 + 0.4 * sin(i.uv.y * 14.0 + i.uv.x * 260.0) : 0.55 + 0.45 * sin(i.uv.x * 900.0);
                    n = normalize(n + 0.12 * float3(fbm(i.uv * float2(60.0, 0.6)) - 0.5, fbm(i.uv * float2(7.0, 0.5) + 4.0) - 0.5, 0.0)); col = lerp(_Ground.rgb, _Gold.rgb * thread, gold); spec = 0.8 * gold;
                }
                float3 lit = cathLight(i.w, n), r = reflect(-v, n), sp = _CathMoon.rgb * pow(saturate(dot(r, _CathMoonDir.xyz)), 20.0); float rim = pow(1.0 - saturate(dot(n, v)), 2.2);
                for (int k = 0; k < 8; k++) { float3 d = _CathL[k].xyz - i.w; float l = length(d), q = saturate(1.0 - l / max(0.01, _CathL[k].w)); sp += _CathC[k].rgb * q * q * pow(saturate(dot(r, d / max(0.01, l))), 14.0); }
                o = col * lit + sp * spec * _Gold.rgb * 1.3;
                if (_Kind > 3.5) o += col * lit * rim * 2.6; else if (_Kind < 2.5) o += lerp(_CathDown.rgb, _CathUp.rgb, saturate(r.y * 0.5 + 0.5)) * _Gold.rgb * spec * 0.9;
                o = o * open + col * _Glow * i.k.g; return float4(cathFog(o, i.w), 1.0);
            }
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
