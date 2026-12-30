// The sky of the menu: a black hole with its burning disk, the light round it bent the way gravity bends it (each ray near it
// is walked step by step), and behind everything stars and the dust of what it has already eaten. Drawn over the whole view.
Shader "Realm/Hole" {
    Properties { _Eye ("Eye, in radii of the hole", Vector) = (0,0,-20,0)  _Heat ("Heat", Float) = 1  _Flare ("Flare", Float) = 0 }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" }
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #define REACH 13.0                                                      // how far from it anything bends, in radii
            float3 _Eye, _Fwd, _Rgt, _Upw; float _Heat, _Flare;
            struct v2f { float4 pos : SV_POSITION; float2 q : TEXCOORD0; };
            v2f vert(float4 v : POSITION) {
                v2f o; o.q = v.xy * 2.0;
                #if UNITY_REVERSED_Z
                o.pos = float4(o.q, 0.000001, 1.0);
                #else
                o.pos = float4(o.q, 0.999999, 1.0);
                #endif
                if (_ProjectionParams.x < 0) o.pos.y = -o.pos.y;
                return o;
            }
            float h1(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float n3(float3 x) { float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(h1(i), h1(i + float3(1,0,0)), f.x), lerp(h1(i + float3(0,1,0)), h1(i + float3(1,1,0)), f.x), f.y), lerp(lerp(h1(i + float3(0,0,1)), h1(i + float3(1,0,1)), f.x), lerp(h1(i + float3(0,1,1)), h1(i + float3(1,1,1)), f.x), f.y), f.z); }
            float fb(float3 p) { float a = 0.5, s = 0.0; for (int k = 0; k < 5; k++) { s += a * n3(p); p = p * 2.07 + 5.3; a *= 0.5; } return s; }
            float3 layer(float3 d, float cells, float rare, float size) {
                float3 p = d * cells, i = floor(p); float r = h1(i + 3.1); if (r > rare) return 0.0;
                float3 at = i + 0.5 + 0.34 * (float3(h1(i + 7.7), h1(i + 13.3), h1(i + 29.1)) * 2.0 - 1.0); float l = length(cross(p - at, d));
                float tw = 0.7 + 0.3 * sin(_Time.y * (0.6 + 3.0 * h1(i + 41.0)) + r * 900.0); return exp(-l * l * size) * tw * lerp(float3(1.0, 0.72, 0.5), float3(0.72, 0.86, 1.0), h1(i + 51.0)) * (0.35 + 1.5 * pow(h1(i + 61.0), 5.0));
            }
            float3 sky(float3 d) {
                float3 c = lerp(float3(0.006, 0.010, 0.026), float3(0.020, 0.012, 0.034), 0.5 + 0.5 * d.y);
                float3 w = d * 2.1; float a = fb(w + 1.7 * fb(w * 1.3 + 3.0)), b = fb(d * 3.4 + float3(9.0, 2.0, 4.0)), band = exp(-pow((d.y - 0.16 * sin(atan2(d.x, d.z) * 1.6 + 0.6)) * 2.6, 2.0));
                c += band * (smoothstep(0.38, 0.95, a) * float3(0.055, 0.115, 0.16) + smoothstep(0.5, 0.95, b) * float3(0.17, 0.052, 0.02)) * 1.5; c *= 1.0 - 0.65 * band * smoothstep(0.5, 0.72, fb(d * 6.0 + 20.0));
                return c + layer(d, 46.0, 0.16, 190.0) * 1.1 + layer(d, 105.0, 0.2, 150.0) * 0.6 + layer(d, 210.0, 0.22 + 0.2 * band, 120.0) * 0.4;
            }
            float4 disk(float3 x, float3 v) {                                       // rgb, how much it hides
                float r = length(x.xz); if (r < 2.15 || r > 8.2) return 0.0;
                float a = atan2(x.z, x.x), spin = _Time.y * 1.7 / pow(r, 1.5); float2 ca = float2(cos(a + spin * 2.2), sin(a + spin * 2.2));
                float lanes = fb(float3(r * 2.7, ca * 1.4)), fine = fb(float3(r * 9.0, ca * 3.2 + 4.0)), d = smoothstep(2.15, 2.75, r) * smoothstep(8.2, 4.6, r) * smoothstep(0.22, 0.74, 0.62 * lanes + 0.46 * fine + 0.12);
                float t = saturate((r - 2.15) / 5.2); float3 hot = lerp(float3(1.0, 0.90, 0.74), float3(1.0, 0.50, 0.16), smoothstep(0.0, 0.34, t)); hot = lerp(hot, float3(0.62, 0.13, 0.035), smoothstep(0.3, 1.0, t));
                float3 tang = normalize(float3(-x.z, 0.0, x.x)); float beam = pow(saturate(1.0 + 0.55 * dot(tang, -normalize(v))), 3.0);
                return float4(hot * beam * lerp(4.6, 0.7, pow(t, 0.55)) * (0.55 + 0.9 * fine) * _Heat * (1.0 + _Flare), saturate(d * 1.15));
            }
            float4 frag(v2f i) : SV_Target {
                float3 v = normalize(_Fwd + _Rgt * i.q.x + _Upw * i.q.y), p = _Eye; float3 sum = 0.0; float left = 1.0;
                float along = dot(-p, v), near2 = dot(p, p) - along * along; float glow = along > 0.0 ? exp(-max(0.0, sqrt(max(near2, 0.0)) - 2.4) * 0.42) : 0.0;
                if (dot(p, p) > REACH * REACH) { if (along < 0.0 || near2 > REACH * REACH) return float4(sky(v) + glow * float3(0.12, 0.042, 0.013) * _Heat * (1.0 + 2.0 * _Flare), 1.0); p += v * (along - sqrt(REACH * REACH - near2)); }
                float3 h = cross(p, v); float h2 = dot(h, h); bool fell = false;
                p += v * 0.18 * h1(float3(i.pos.xy, 1.0));
                [loop] for (int k = 0; k < 96; k++) {
                    float r2 = dot(p, p); if (r2 < 1.0) { fell = true; break; } if (r2 > REACH * REACH * 1.02 && dot(p, v) > 0.0) break;
                    float r = sqrt(r2), dt = clamp(0.13 * r, 0.05, 0.9); dt = min(dt, max(0.05, abs(p.y) * 0.8 + 0.06));
                    v += -1.5 * h2 * p / (r2 * r2 * r) * (1.0 - smoothstep(REACH * 0.55, REACH, r)) * dt; float3 q = p + v * dt;
                    if (p.y * q.y < 0.0) { float3 x = lerp(p, q, p.y / (p.y - q.y)); float4 d = disk(x, v); sum += left * d.a * d.rgb; left *= 1.0 - d.a; if (left < 0.01) break; }
                    p = q;
                }
                if (!fell) sum += left * (sky(normalize(v)) + glow * float3(0.12, 0.042, 0.013) * _Heat * (1.0 + 2.0 * _Flare));
                return float4(sum, 1.0);
            }
            ENDCG
        }
    }
}
