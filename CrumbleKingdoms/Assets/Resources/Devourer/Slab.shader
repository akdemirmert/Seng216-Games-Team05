// What is left of the two castles: wet stone with a golden lip, so that one always sees where the ground ends. _Doom: it is about to
// be eaten, the light comes out of its cracks. _Mirror: its picture in the water.
Shader "Devourer/Slab" {
    Properties { _Tint ("Tint", Color) = (0.2,0.21,0.27,1)  _Doom ("Doom", Float) = 0  _Lip ("Lip", Float) = 1  _Mirror ("Mirrored", Float) = 0  _Seed ("Seed", Float) = 0  _Top ("Top (object y)", Float) = 0  _Crack ("Cracks", Float) = 1  _Haze ("Haze", Float) = 0 }
    SubShader {
        Tags { "Queue"="Geometry+4" "RenderType"="Opaque" }
        Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HollowCommon.cginc"
            float4 _Tint; float _Doom, _Lip, _Mirror, _Seed, _Top, _Crack, _Haze;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; };
            v2f vert(appdata_base v) { v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz; o.w = w; o.n = UnityObjectToWorldNormal(v.normal); o.p = v.vertex.xyz; if (_Mirror > 0.5) { float d = w.y - _HlO.w; w.y = _HlO.w - d; w.x += sin(d * 4.0 + _Time.y * 2.0) * 0.04; } o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0)); return o; }
            float4 frag(v2f i) : SV_Target {
                clip(i.w.y - _HlO.w + 0.02);
                float3 e = _WorldSpaceCameraPos; if (_Mirror > 0.5) e.y = 2.0 * _HlO.w - e.y; float3 v = normalize(e - i.w), n = normalize(i.n), q = i.p + _Seed * 3.7, col = hlCol(); float top = smoothstep(0.75, 0.95, n.y);
                float rough = f3(q * 2.2), grain = n3(q * 13.0); float2 b = float2(q.x * 0.9, q.y * 1.9); b.x += 0.5 * fmod(floor(abs(b.y)), 2.0); float2 bf = abs(frac(b) - 0.5); float joint = smoothstep(0.43, 0.49, max(bf.x, bf.y)) * (1.0 - top);
                float3 base = _Tint.rgb * (0.45 + 0.75 * rough + 0.18 * grain) * (1.0 - 0.65 * joint); float3 c = base * hlLight(i.w, n) * 1.5;
                float3 r = reflect(-v, normalize(n + float3(rough - 0.5, 0, grain - 0.5) * 0.12)); r.y = abs(r.y); float wet = top * smoothstep(0.35, 0.6, f3(q * float3(0.8, 1.0, 0.8) + 4.0)); c = lerp(c, hlSky(r) * 0.8, wet * (0.25 + 0.6 * pow(1.0 - saturate(dot(n, v)), 3.0)));
                float3 s = q * 0.9; s += (f3(q * 1.3) - 0.5) * 1.4; float ridge = 1.0 - abs(f3(s) * 2.1 - 1.0), crack = smoothstep(0.972 - 0.2 * _Doom, 1.0, ridge) * lerp(smoothstep(0.42, 0.7, n3(q * 0.7 + 9.0)), 1.0, _Doom); c += crack * col * (_Crack * (0.16 + 0.35 * _HlState.x) + 5.0 * _Doom); c += _Doom * _Doom * col * (0.22 + 0.2 * sin(_Time.y * 34.0));
                float lip = exp(-abs(i.p.y - _Top) * 26.0) * (1.0 - top) + top * exp(-abs(i.p.z + 1.38) * 14.0) * 0.5; c += lip * _Lip * lerp(col, float3(1.0, 0.85, 0.6), 0.35) * (0.85 + 0.5 * _HlState.x);
                c += pow(1.0 - saturate(dot(n, v)), 4.0) * col * 0.25; float deep = saturate((_Top - i.p.y) * 0.35); c *= 1.0 - 0.5 * deep;
                float3 fw = i.w - _WorldSpaceCameraPos; float fd = length(fw), hz = _Haze * (1.0 - exp(-max(0.0, fd - 26.0) * 0.011)); c = lerp(c, hlSky(normalize(float3(fw.x, 0.03 * fd + max(0.0, fw.y) * 0.6, fw.z))) * 0.9, hz);
                if (_Mirror > 0.5) return float4(c * 0.6, 0.72); return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
