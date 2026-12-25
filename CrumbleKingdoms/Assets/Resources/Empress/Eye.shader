// The sky torn open from top to bottom, and something far too big looking through the tear: you only ever see a part of its
// red iris and the black slit. Ragged edges redrawn nine times a second, flat steps of red like ink, white only where it
// was cut. The quad is twice as tall as it is wide. Premultiplied: the glow adds, the tear covers.
Shader "Empress/Eye" {
    Properties {
        _Open ("Open", Range(0,1)) = 1
        _Look ("Look", Vector) = (0,0,0,0)
        _Pupil ("Pupil width", Range(0,1)) = 0.3
        _Side ("Side", Float) = 1
        _Seed ("Seed", Float) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
        _Glow ("Glow", Float) = 1
        _Blood ("Cracks", Range(0,1)) = 0
    }
    SubShader {
        Tags { "Queue"="Transparent-50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "EmpressCommon.cginc"
            float _Open, _Pupil, _Side, _Seed, _Alpha, _Glow, _Blood;
            float4 _Look;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2.0 - 1.0; return o; }

            float tooth(float y, float s, float fr) { return pow(saturate(vnoise(float2(y * 7.0 + s, fr * 0.13)) - 0.35), 1.5) * 0.11 + (vnoise(float2(y * 26.0 + s * 3.0, fr)) - 0.5) * 0.022; }

            float4 frag(v2f i) : SV_Target {
                float y = i.uv.y, fr = floor(_Time.y * 9.0) * 3.7 + _Seed;
                float bend = 0.07 * sin(y * 2.2 + _Seed) + 0.05 * (vnoise(float2(y * 2.5 + _Seed, 0.0)) - 0.5);
                float x = i.uv.x * 0.5 * _Side - bend * 0.6;
                float prof = pow(saturate(1.0 - pow(abs(y), 1.9)), 1.15), W = 0.15 * _Open;
                float L = (W + tooth(y, _Seed + 3.0, fr) * _Open) * prof, R = (W * 0.85 + tooth(y, _Seed + 9.0, fr) * _Open) * prof;
                float hair = 0.0035 * saturate(1.0 - abs(y)) * step(0.001, _Open);                    // never less than a cut
                float m = min(x + L + hair, R + hair - x);
                float inside = step(0.0, m);

                // what looks through
                float2 c = float2(_Look.x * 0.07, _Look.y * 0.16 + 0.02), q = float2(x - c.x, (y - c.y) * 0.62);
                float r = length(q), k = r / 0.235;
                float2 d = q / max(r, 1e-4);
                float fib = vnoise(float2(d.x * 11.0 + _Seed, d.y * 11.0 + r * 5.0)) * 0.55 + vnoise(float2(d.x * 27.0, d.y * 27.0 + r * 11.0)) * 0.45;
                float steps = floor(saturate(fib * 1.25 - 0.12 + 0.35 * (1.0 - k)) * 4.0) / 3.0;       // flat steps, like ink
                float3 iris = lerp(float3(0.10, 0.0, 0.004), float3(1.05, 0.008, 0.025), steps) * (0.75 + 0.3 * _Glow);
                float3 flesh = float3(0.085, 0.0, 0.006) * (0.5 + 1.2 * step(0.5, fbm(float2(x * 9.0, y * 5.0 + _Seed))))
                             + float3(0.55, 0.0, 0.012) * pow(ridge(float2(x * 7.0 + fbm(float2(x, y) * 4.0) * 2.0, y * 6.0 + _Seed)), 20.0);
                float3 col = lerp(iris, flesh, step(0.95, k));
                col *= 1.0 - step(0.90, k) * step(k, 1.06);
                float h = 0.24, w = lerp(0.006, 0.07, _Pupil);
                float slit = abs(q.x) / max(1e-4, w * pow(saturate(1.0 - abs(q.y / h)), 0.6)), on = step(abs(q.y), h);
                col = lerp(col, float3(1.6, 1.45, 1.45), step(slit, 1.0 + 0.011 / w) * on);            // a white hairline round the slit
                col = lerp(col, float3(0.0, 0.0, 0.0), step(slit, 1.0) * on);
                col *= 0.1 + 0.9 * smoothstep(0.0, 0.055, m);

                // the cut itself, the light that leaks out, the cracks that run from it
                float edge = abs(m), outside = max(0.0, -m), alive = step(0.001, prof) * step(0.001, _Open);
                float lineW = 0.0042 + 0.0030 * vnoise(float2(y * 14.0, fr));
                float cut = smoothstep(lineW + 0.0025, lineW, edge) * alive;
                float glow = (exp(-outside * 18.0) * 0.5 + exp(-outside * 6.0) * 0.13) * (1.0 - inside) * sqrt(prof) * _Glow * step(0.001, _Open);
                float crack = smoothstep(0.955, 0.985, ridge(float2(x * 6.0 + fbm(float2(x, y) * 5.0 + _Seed) * 1.6, y * 4.5 + _Seed * 2.0))) * exp(-outside * 9.0) * prof * (1.0 - inside) * _Open * (0.35 + _Blood);
                float3 o = col * inside + glow * float3(0.75, 0.006, 0.02) + crack * float3(1.5, 0.03, 0.06) * _Glow;
                o = lerp(o, float3(2.0, 1.6, 1.6), cut);
                o += exp(-abs(edge - 0.012) * 130.0) * alive * float3(1.0, 0.0, 0.02) * _Glow;
                float a = saturate(inside + cut + glow * 0.3 + crack);
                float border = smoothstep(1.0, 0.80, abs(i.uv.x));                                     // never show the quad's border
                return float4(o, a) * _Alpha * border;
            }
            ENDCG
        }
    }
}
