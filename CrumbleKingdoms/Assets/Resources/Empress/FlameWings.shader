// Both wings of the Death Empress in one quad: black fire. Curling tongues hang on a bent arm; they melt into one shape, so
// there is a single burning line round the whole of it and nothing but black inside. The mesh carries the wing space:
// the root is at (0,0), x reaches out to either side.
Shader "Empress/FlameWings" {
    Properties { _Open ("Open", Range(0,1.2)) = 1  _Flap ("Flap (rad)", Float) = 0  [HDR] _Line ("Line", Color) = (1.9,0.08,0.12,1)  _Alpha ("Alpha", Range(0,1)) = 1  _Heat ("Glow", Float) = 1 }
    SubShader {
        Tags { "Queue"="Transparent-8" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "EmpressCommon.cginc"
            float _Open, _Flap, _Alpha, _Heat; float4 _Line;
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.p = v.vertex.xy; return o; }

            float smax(float a, float b, float k) { float h = saturate(0.5 + 0.5 * (a - b) / k); return lerp(b, a, h) + k * h * (1.0 - h); }
            float2 arm(float k) { return float2(k, 0.50 * sin(k * 1.885)); }
            // One tongue of fire: > 0 inside. It sways, curls towards its tip and a wave runs out along it.
            float tongue(float2 p, float2 root, float deg, float len, float wid, float bend, float ph) {
                float t = _Time.y, sway = 0.16 * sin(t * 3.1 + ph) + 0.07 * sin(t * 5.3 + ph * 2.1), a = radians(deg) + sway * 0.35;
                len *= 0.88 + 0.16 * sin(t * 4.3 + ph * 1.7);
                float2 q = p - root, dir = float2(cos(a), sin(a));
                float s = dot(q, dir), n = dot(q, float2(-dir.y, dir.x)), u = saturate(s / len);
                n -= bend * len * pow(u, 2.1) + 0.055 * len * sin(u * 6.5 - t * 6.0 + ph) * u;
                float w = wid * pow(u + 0.10, 0.32) * pow(1.0 - u, 0.92) * 1.95;
                float over = max(-0.06 - s, s - len);
                return over > 0.0 ? -length(float2(over, n)) : w - abs(n);
            }
            // The fire as one shape: > 0 inside, about metres.
            float fire(float2 at) {
                float cs = cos(_Flap), sn = sin(_Flap);
                float2 p = float2(abs(at.x), at.y);
                p = float2(p.x * cs + p.y * sn, -p.x * sn + p.y * cs);
                float d = -9.0, o = _Open;
                for (int j = 0; j < 10; j++) {                                                        // the big ones, from straight down to the wing's tip
                    float k = j / 9.0;
                    float len = lerp(0.62, 1.02, sin(min(1.0, k * 1.15) * 1.5708)) * (j % 3 == 0 ? 1.12 : j % 3 == 1 ? 0.9 : 1.0);
                    d = smax(d, tongue(p, arm(0.06 + 0.94 * k), lerp(-88.0, 20.0, pow(k, 0.8)), len * o + 0.02, 0.125 + 0.02 * k, 0.34 + 0.12 * k, j * 1.9), 0.035);
                }
                for (int m = 0; m < 6; m++) {                                                         // small licks along the upper edge
                    float k = (m + 0.6) / 6.0;
                    d = smax(d, tongue(p, arm(k) - float2(0.0, 0.02), lerp(112.0, 58.0, k), (0.26 + 0.10 * (m % 2)) * o + 0.02, 0.075, 0.30, m * 2.7 + 5.0), 0.035);
                }
                d = smax(d, tongue(p, arm(1.0) - float2(0.0, 0.01), 40.0, 0.62 * o + 0.02, 0.12, 0.30, 3.3), 0.035);
                for (int s = 0; s < 4; s++) d = smax(d, 0.085 * saturate(o * 2.0) - segDist(p, arm(s / 4.0), arm((s + 1.0) / 4.0)), 0.05);   // the arm fills the gaps

                return d;
            }
        ENDCG
        // The light it gives off: drawn over what is behind, writes no depth.
        Pass {
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(v2f i) : SV_Target {
                float d = fire(i.p), near = saturate(0.012 / fwidth(i.p.x));                     // far away only a trace of it
                return float4(exp(-max(0.0, -d) * 10.0) * _Heat * saturate(_Open * 1.5) * lerp(0.25, 1.0, near) * _Alpha * float3(0.42, 0.003, 0.012), 0.0);
            }
            ENDCG
        }
        // The fire itself: solid black, one thin line round it. Writes depth, so nothing behind it shines through.
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(v2f i) : SV_Target {
                float unit = max(1e-5, fwidth(i.p.x)), px = fire(i.p) / unit;                      // pixels from the edge
                float inside = smoothstep(-0.6, 0.6, px) * step(0.02, _Open);
                clip(inside - 0.02);
                float wide = clamp(0.011 / unit, 0.45, 2.6);
                float ring = smoothstep(wide + 0.8, wide, px);
                return float4(_Line.rgb * ring, 1.0) * inside * _Alpha;
            }
            ENDCG
        }
    }
}
