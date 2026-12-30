// The light of the world's core, on a pane just behind the pieces: everything burns except what lies in the shadow of a piece (_S: x0, x1, y; the same
// sum as CoreBurn.Shaded). _K 0..1 is the warning, _On 0..1 the burning.
Shader "Deimos/CoreLight" {
    Properties { _K ("Warning", Range(0,1)) = 0  _On ("Burning", Range(0,1)) = 0 }
    SubShader {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
        Blend One OneMinusSrcAlpha  ZWrite Off  Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float4 _S[32], _Core; float _K, _On, _Lava; int _N;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.w = mul(unity_ObjectToWorld, v).xyz - float3(4000, 0, 0); return o; }
            float4 frag(v2f i) : SV_Target {
                float2 p = i.w.xy, c = _Core.xy; float open = 1.0;
                for (int k = 0; k < _N; k++) {
                    float y = _S[k].z; if (y <= p.y + 0.02 || y >= c.y) continue; float x = p.x + (c.x - p.x) * (y - p.y) / max(c.y - p.y, 0.01), soft = 0.05 + 0.012 * (y - p.y);
                    open = min(open, 1.0 - smoothstep(_S[k].x - soft, _S[k].x + soft, x) * smoothstep(_S[k].y + soft, _S[k].y - soft, x));
                }
                float2 d = p - c; float far = length(d), a = atan2(d.x, -d.y), ray = 0.72 + 0.28 * sin(a * 31.0 + _Time.y * 2.1) * sin(a * 17.0 - _Time.y * 1.3), below = saturate((c.y - p.y) * 0.4 + 1.0) * saturate((p.y - _Lava) * 0.3);
                float lit = open * ray * exp(-far * 0.035) * below; float3 o = float3(1.0, 0.45, 0.12) * lit * (0.16 * _K + 1.05 * _On) + float3(1.0, 0.8, 0.5) * open * saturate((p.y - _Lava) * 0.3) * exp(-far * 0.5) * (_K * 0.4 + _On);
                float dark = (1.0 - open) * below * (0.18 * _K + 0.42 * _On); o += float3(0.02, 0.10, 0.10) * (1.0 - open) * below * _On; return float4(o, saturate(dark + lit * 0.35 * _On));
            }
            ENDCG
        }
    }
}
