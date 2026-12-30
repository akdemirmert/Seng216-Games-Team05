// The sun he swallowed, worn as a broken halo: a double ring with a gap, marks like a clock's, long uneven rays.
Shader "Devourer/Halo" {
    Properties { _Mirror ("Mirrored", Float) = 0  _Alpha ("Alpha", Float) = 1  _Broken ("Broken", Float) = 1  _Power ("Power", Float) = 1 }
    SubShader {
        Tags { "Queue"="Geometry+2" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One One
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HollowCommon.cginc"
            float _Mirror, _Alpha, _Broken, _Power;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float y : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz; o.y = w.y - _HlO.w; if (_Mirror > 0.5) { w.y = _HlO.w - o.y; } o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0)); o.uv = (v.texcoord.xy - 0.5) * 2.0; return o; }
            float4 frag(v2f i) : SV_Target {
                if (_Mirror > 0.5) { clip(i.y); i.uv.x += 0.012 * sin(i.y * 5.0 + _Time.y * 2.4); }
                float2 p = i.uv * 1.9; float r = length(p), a = atan2(p.y, p.x), t = _Time.y; float3 col = hlCol();
                float gap = smoothstep(0.05, 0.16, abs(frac((a + 2.35) / 6.2832 + 0.5) - 0.5) * 2.0) * smoothstep(0.015, 0.05, abs(frac((a - 0.62) / 6.2832 + 0.5) - 0.5) * 2.0); gap = lerp(1.0, gap, _Broken);
                float ring = 0.0016 / (abs(r - 0.62) * abs(r - 0.62) + 0.0007) * 0.5 + 0.0005 / (abs(r - 0.50) * abs(r - 0.50) + 0.00022) * 0.30; ring *= gap;
                float tick = smoothstep(0.46, 0.5, abs(frac(a / 6.2832 * 48.0 + t * 0.04) - 0.5)) * smoothstep(0.045, 0.03, abs(r - 0.56)) * 1.3 * gap;
                float id = floor((a / 6.2832 + 0.5) * 22.0), f = frac((a / 6.2832 + 0.5) * 22.0) - 0.5, L = 0.10 + 0.26 * h21(float2(id, 3.0)); float ray = smoothstep(0.34 * (1.0 - saturate((r - 0.66) / L)), 0.0, abs(f)) * step(0.66, r) * step(r, 0.66 + L) * gap * 1.1;
                float beam = pow(0.5 + 0.5 * sin(a * 9.0 + t * 0.25 + 1.5 * sin(a * 4.0 - t * 0.13)), 6.0) * exp(-max(0.0, r - 0.6) * 3.6) * step(0.6, r) * 0.28; float glow = exp(-abs(r - 0.6) * 5.5) * 0.28 + exp(-r * 2.4) * 0.10;
                float flick = 0.9 + 0.1 * sin(t * 11.0 + a * 3.0); float s = (ring + tick + ray) * flick + beam + glow; s *= smoothstep(1.85, 1.15, r);
                float3 c = s * col * 0.85 + pow(saturate(ring * 0.4), 3.0) * float3(0.8, 0.62, 0.36); return float4(c * _Alpha * _Power * (1.0 + 0.45 * _HlState.x) * (_Mirror > 0.5 ? 0.45 : 1.0), 1.0);
            }
            ENDCG
        }
    }
}
