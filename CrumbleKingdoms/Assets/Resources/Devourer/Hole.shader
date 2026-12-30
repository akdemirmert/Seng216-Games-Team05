// The hole he is hungry with: nothing in the middle, light torn into a spiral round it. _Open 0..1, _Pull: how hard it draws.
Shader "Devourer/Hole" {
    Properties { _Open ("Open", Float) = 1  _Pull ("Pull", Float) = 0  _Mirror ("Mirrored", Float) = 0  _Violet ("Violet", Float) = 0.35 }
    SubShader {
        Tags { "Queue"="Geometry+8" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HollowCommon.cginc"
            float _Open, _Pull, _Mirror, _Violet;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz; if (_Mirror > 0.5) w.y = 2.0 * _HlO.w - w.y; o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0)); o.uv = (v.texcoord.xy - 0.5) * 2.0; return o; }
            float4 frag(v2f i) : SV_Target {
                float r = length(i.uv) / max(0.02, _Open), a = atan2(i.uv.y, i.uv.x), t = _Time.y * (1.0 + 1.5 * _Pull); if (r > 1.0) return 0;
                float tw = a + 3.2 * log(r + 0.12) + t * 1.7; float arm = fbm(float2(cos(tw), sin(tw)) * 2.2 + r * 3.0 - t * 0.4), arm2 = pow(0.5 + 0.5 * sin(tw * 3.0 + arm * 5.0), 2.0);
                float core = smoothstep(0.36, 0.30, r), edge = exp(-pow((r - 0.37) * 17.0, 2.0)), disk = smoothstep(0.31, 0.42, r) * smoothstep(1.0, 0.42, r); float3 col = lerp(hlCol(), float3(0.62, 0.34, 1.25), _Violet * smoothstep(0.4, 0.95, r));
                float3 c = col * disk * (0.35 + 1.7 * arm * arm2) * (1.5 + 1.2 * _HlState.x + 1.8 * _Pull) + edge * float3(1.9, 1.5, 1.0) * (1.2 + _HlState.x); float al = saturate(core + disk * 0.75 * smoothstep(1.0, 0.75, r)); return float4(c * (1.0 - core), al) * (_Mirror > 0.5 ? 0.5 : 1.0);
            }
            ENDCG
        }
    }
}
