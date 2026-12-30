// What stands behind the two fighters on the select screen: smoke lit in each fighter's colour, shafts of light, the
// skyline of a ruined castle and, in a duel, the crack of lightning that parts the two sides.
Shader "Select/Backdrop" {
    Properties {
        _ColA ("Left", Color) = (1,0,0,1)  _ColB ("Right", Color) = (0,0,1,1)
        _LitA ("Left lit", Float) = 0  _LitB ("Right lit", Float) = 0
        _HitA ("Left flash", Float) = 0  _HitB ("Right flash", Float) = 0
        _Split ("Crack", Float) = 0  _Aspect ("Aspect", Float) = 1.78  _Dread ("Dread", Vector) = (0,0,0,0)
    }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "../Empress/EmpressCommon.cginc"
            float4 _ColA, _ColB, _Dread; float _LitA, _LitB, _HitA, _HitB, _Split, _Aspect;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }

            // Height of a broken battlement line at x: towers of different heights, crenels on top, bites out of the edge.
            float skyline(float x, float seed, float w, float lo, float hi) {
                float c = floor(x / w), f = frac(x / w), h = lerp(lo, hi, hash21(float2(c, seed)));
                float cren = step(0.5, frac(f * 5.0 + 0.25)) * 0.018;
                float ruin = step(0.62, hash21(float2(c, seed + 3.0))) * (0.5 + 0.5 * vnoise(float2(x * 38.0, seed))) * 0.10 * f;
                return h + cren - ruin;
            }

            float4 frag(v2f i) : SV_Target {
                float2 uv = i.uv; float t = _Time.y;
                float2 p = float2((uv.x - 0.5) * _Aspect, uv.y);
                // the crack: leaning, jagged, alive
                float jag = (vnoise(float2(uv.y * 9.0, floor(t * 14.0))) - 0.5) * 0.05 + (vnoise(float2(uv.y * 31.0, floor(t * 22.0) + 7.0)) - 0.5) * 0.02;
                float edge = p.x - (uv.y - 0.45) * 0.30 - jag * saturate(_Split);
                float side = smoothstep(-0.02, 0.02, edge) * saturate(_Split * 4.0);
                float lit = lerp(_LitA, _LitB, side), hit = lerp(_HitA, _HitB, side), dread = lerp(_Dread.x, _Dread.y, side);
                float3 col = lerp(_ColA.rgb, _ColB.rgb, side);
                float3 tint = lerp(float3(0.10, 0.12, 0.18), col, lit);

                float flow = t * 0.045;
                float2 q = float2(p.x * 1.6 + (side - 0.5) * 2.0 * flow, uv.y * 1.6 - flow * 0.7);
                float n = fbm(q * 1.7 + fbm(q * 1.3 + 4.0) * 1.4 + side * 11.0);
                float smoke = smoothstep(0.30, 0.95, n);
                float cx = lerp(-0.5, 0.5, side) * lerp(1.0, _Aspect / 1.78, 1.0);
                float glow = exp(-dot(float2((p.x - cx) * 1.5, uv.y - 0.58), float2((p.x - cx) * 1.5, uv.y - 0.58)) * 5.5);
                float a = atan2(p.x - cx, 1.35 - uv.y);
                float rays = pow(saturate(vnoise(float2(a * 11.0 + side * 5.0, t * 0.16))), 2.2) * smoothstep(0.0, 1.0, uv.y) * (0.35 + 0.65 * lit);

                float wisps = smoothstep(0.42, 0.86, fbm(q * 3.4 + float2(n * 2.2, -flow * 2.0)));
                float3 c = tint * (0.012 + 0.11 * smoke * (0.35 + 0.65 * lit)) + tint * glow * (0.05 + 0.30 * lit) * (0.22 + 1.15 * n) + tint * rays * 0.15 + tint * wisps * (0.015 + 0.085 * lit) * (0.4 + glow);
                c += tint * hit * (0.5 + 1.6 * glow);

                // two rows of ruins, the nearer one darker
                float far = skyline(p.x + 3.0, 2.0, 0.19, 0.58, 0.78), near = skyline(p.x + 9.0, 5.0, 0.31, 0.51, 0.66);
                float mist = 0.55 + 0.45 * vnoise(float2(p.x * 3.0 + t * 0.1, uv.y * 5.0));
                c = lerp(c, tint * 0.10 * mist + float3(0.004, 0.005, 0.009), step(uv.y, far) * 0.74 * smoothstep(0.44, 0.60, uv.y));
                c = lerp(c, tint * 0.035 * mist + float3(0.002, 0.003, 0.006), step(uv.y, near) * 0.90);
                // a window here and there still burns
                float2 cell = float2(floor((p.x + 9.0) * 24.0), floor(uv.y * 30.0)), in1 = abs(frac(float2((p.x + 9.0) * 24.0, uv.y * 30.0)) - 0.5);
                float win = step(0.93, hash21(cell)) * step(in1.x, 0.14) * step(in1.y, 0.28) * step(uv.y, near - 0.045) * step(0.50, uv.y);
                c += win * float3(1.0, 0.45, 0.12) * (0.5 + 0.5 * vnoise(float2(t * 3.0, cell.x))) * (0.3 + 0.7 * lit);

                // what the Empress hides: everything goes black and red
                float veins = pow(saturate(ridge(q * 5.0 + t * 0.3)), 9.0);
                c = lerp(c, float3(0.5, 0.0, 0.012) * (0.16 + glow * 1.3 + veins * 1.4), dread);

                float d = abs(edge) * (1.0 + 3.0 * abs(vnoise(float2(uv.y * 14.0, t * 3.0)) - 0.5));
                float core = exp(-d * 190.0) * 3.4 + exp(-d * 26.0) * 0.42 + exp(-d * 8.0) * 0.07;
                float3 bolt = lerp(lerp(_ColA.rgb, _ColB.rgb, smoothstep(-0.03, 0.03, edge)), float3(1.0, 0.96, 0.9), saturate(core * 0.5));
                c += bolt * core * saturate(_Split) * (0.8 + 0.35 * vnoise(float2(t * 17.0, 1.0)) + (_HitA + _HitB) * 1.2);

                float vig = saturate(1.08 - 1.9 * dot((uv - 0.5) * float2(1.05, 0.95), (uv - 0.5) * float2(1.05, 0.95)));
                return float4(c * vig, 1.0);
            }
            ENDCG
        }
    }
}
