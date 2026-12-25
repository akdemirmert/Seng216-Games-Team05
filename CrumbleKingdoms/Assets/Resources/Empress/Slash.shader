// A shock wave that is cut to pieces: arcs of a ring with ragged ends, thick in the middle. Additive.
Shader "Empress/Slash" {
    Properties { [HDR] _Color ("Color", Color) = (3,0.2,0.25,1)  _Alpha ("Alpha", Range(0,1)) = 1  _Seed ("Seed", Float) = 0  _Count ("Pieces", Float) = 9  _Thick ("Thickness", Float) = 0.10 }
    SubShader {
        Tags { "Queue"="Transparent+22" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "EmpressCommon.cginc"
            float4 _Color; float _Alpha, _Seed, _Count, _Thick;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2.0 - 1.0; return o; }
            float4 frag(v2f i) : SV_Target {
                float2 p = i.uv; float r = length(p);
                float turn = frac(atan2(p.y, p.x) / 6.2831853 + 1.0 + _Seed * 0.137);
                float c = turn * _Count, id = floor(c), f = frac(c);
                float h = hash21(float2(id, _Seed)), h2 = hash21(float2(id + 7.0, _Seed));
                float len = 0.3 + 0.62 * h;                                           // how much of its cell a piece fills
                float u = (f - 0.5) / (0.5 * len);
                float body = saturate(1.0 - u * u);
                float rr = 0.92 - 0.14 * h2 - 0.05 * (1.0 - body);                    // each piece flies at its own distance, ends trailing
                float w = _Thick * body * (0.5 + 0.8 * h);
                float d = r - rr;                                                     // sharp on the outside, a fading tail inside
                float blade = d > 0.0 ? smoothstep(0.012, 0.0, d) : exp(d / max(w * 0.42, 1e-3));
                blade *= step(1e-3, body) * step(0.34, h2 + h * 0.5);
                float core = exp(-abs(d) * 120.0) * body;
                float3 col = _Color.rgb * blade + float3(1.8, 0.75, 0.8) * core;
                return float4(col * _Alpha * smoothstep(1.0, 0.96, r), 0.0);
            }
            ENDCG
        }
    }
}
