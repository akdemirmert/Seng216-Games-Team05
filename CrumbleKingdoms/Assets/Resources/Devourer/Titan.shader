// The Devourer's body: skin like a window onto the night he has eaten, a rim of gold, bone and teeth lit from the hole in his
// chest. Vertex colour: r 0 body, 0.39 spike, 0.78 tooth; g how open it lies. _Mirror 1 = his picture in the water.
Shader "Devourer/Titan" {
    Properties { _Mirror ("Mirrored", Float) = 0  _Throat ("Light in the throat", Float) = 0  _Flare ("Flare", Float) = 0  _Scale ("Size", Float) = 1  _Wet ("Cut at the water", Float) = 1  _Eaten ("What shines in him", Float) = 1 }
    SubShader {
        Tags { "Queue"="Geometry+6" "RenderType"="Opaque" }
        Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HollowCommon.cginc"
            float _Mirror, _Throat, _Flare, _Scale, _Wet, _Eaten;
            struct a2v { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; float2 k : TEXCOORD3; };
            v2f vert(a2v v) {
                v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz; o.w = w; o.n = UnityObjectToWorldNormal(v.normal); o.p = v.vertex.xyz; o.k = v.color.rg;
                if (_Mirror > 0.5) { float d = w.y - _HlO.w; w.y = _HlO.w - d; w.x += (sin(d * 2.7 + _Time.y * 2.1) * 0.05 + sin(d * 7.1 - _Time.y * 3.3) * 0.02) * saturate(d * 0.5); }
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0)); return o;
            }
            float3 inside(float3 q, float3 v, float depth, float cells, float seed) {               // stars at a depth behind the skin
                float3 p = (q + v * depth) * cells + seed, c = floor(p), f = frac(p) - 0.5; float h = h31(c); float3 o = (float3(h, frac(h * 57.0), frac(h * 131.0)) - 0.5) * 0.6; float s = smoothstep(0.17, 0.0, length(f - o)) * step(0.62, frac(h * 17.0));
                return s * (0.6 + 0.4 * sin(_Time.y * 2.0 + h * 60.0)) * lerp(float3(1.0, 0.75, 0.4), float3(0.6, 0.8, 1.3), frac(h * 37.0));
            }
            float4 frag(v2f i) : SV_Target {
                clip(lerp(1.0, i.w.y - _HlO.w + 0.02, _Wet));
                float3 e = _WorldSpaceCameraPos; if (_Mirror > 0.5) e.y = 2.0 * _HlO.w - e.y;
                float3 v = normalize(e - i.w), n = normalize(i.n); if (dot(n, v) < 0.0) n = -n; float id = i.k.x, ao = i.k.y, nv = saturate(dot(n, v)); float3 q = i.p, col = hlCol();
                n = normalize(n + (float3(n3(q * 5.0), n3(q * 5.0 + 11.0), n3(q * 5.0 + 23.0)) - 0.5) * 0.22);
                float3 li = hlLight(i.w, n), c; float3 hd = normalize(_HlHalo.xyz - i.w); float3 od = _HlHole.xyz - i.w; float near = exp(-dot(od, od) / max(0.01, _HlHole.w * _HlHole.w) * 1.6);
                if (id < 0.2) {
                    float3 lv = mul((float3x3)unity_WorldToObject, -v) ; lv = normalize(lv); float neb = f3(q * 0.55 + lv * 0.9 + _Time.y * 0.02), neb2 = f3(q * 1.1 + lv * 1.6 + 5.0);
                    c = float3(0.0035, 0.0050, 0.0170) + li * float3(0.030, 0.034, 0.066) * ao;                                                        // cold dead skin
                    float open = saturate(nv * 1.3 - 0.1) * _Eaten; c += open * (pow(neb, 5.0) * col * 0.55 + pow(neb2, 4.0) * float3(0.05, 0.08, 0.42) * 0.8);      // the sky in him
                    c += open * (inside(q, lv, 0.7, 2.4, 0.0) * 2.6 + inside(q, lv, 1.6, 3.7, 4.0) * 1.5 + inside(q, lv, 0.25, 6.1, 9.0) * 0.9) * (0.8 + 0.8 * _HlState.x);
                    float3 s = q * 0.62; s += (f3(q * 0.9) - 0.5) * 1.5; float ridge = 1.0 - abs(f3(s) * 2.1 - 1.0); float vein = smoothstep(0.978, 1.0, ridge) * smoothstep(0.35, 0.7, n3(q * 0.8 + 2.0) + near * 0.5); c += vein * col * (0.35 + 0.9 * _HlState.x + 1.1 * _HlState.y + 1.6 * _Flare) * (0.4 + near * 1.6);
                } else if (id < 0.6) c = li * float3(0.36, 0.30, 0.25) * (0.5 + 0.7 * n3(q * 4.0)) * ao + pow(saturate(dot(reflect(-v, n), hd)), 18.0) * col * 0.8;
                else c = li * float3(0.95, 0.84, 0.64) * (0.55 + 0.6 * n3(q * 7.0)) * (0.35 + 0.65 * ao) + float3(0.06, 0.05, 0.036);
                float rim = pow(1.0 - nv, 3.0); c += rim * col * _HlState.z * (0.08 + 1.5 * pow(saturate(dot(n, hd) * 0.6 + 0.4), 1.6)) * (0.25 + 0.75 * ao) * (1.0 + 0.7 * _HlState.x); c += rim * float3(0.012, 0.024, 0.07);
                c += near * lerp(col, float3(0.9, 0.5, 1.2), 0.25) * (id > 0.6 ? 1.1 : 0.24) * (0.3 + 0.7 * ao) * (1.0 + 0.6 * _HlState.x);
                c += _Throat * exp(-dot(q * float3(0.9, 1.2, 0.7) - float3(0.0, 0.0, -0.55), q * float3(0.9, 1.2, 0.7) - float3(0.0, 0.0, -0.55)) * 1.5) * col * 3.2 * (id > 0.6 ? 0.3 : 1.0);
                c += _Flare * col * (0.012 + rim * 0.9);
                float low = saturate(1.0 - (i.w.y - _HlO.w) / (2.2 * _Scale)) * _Wet; c = lerp(c, col * 0.05 + float3(0.008, 0.012, 0.034), low * low * 0.75);                   // mist on the water
                if (_Mirror > 0.5) { float d = i.w.y - _HlO.w; return float4(c * 0.62, saturate(0.80 - d * 0.018)); }
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
