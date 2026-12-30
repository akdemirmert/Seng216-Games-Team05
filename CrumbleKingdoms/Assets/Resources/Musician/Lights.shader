// Many small lights in one mesh: candles, lamps, footlights. The vertex colour is their colour, its alpha the flicker.
Shader "Musician/Lights" {
    Properties { _Power ("Power", Float) = 1 }
    SubShader {
        Tags { "Queue"="Transparent-12" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float _Power;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 c : TEXCOORD1; };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2.0 - 1.0; o.c = v.color; return o; }
            float4 frag(v2f i) : SV_Target {
                float2 p = i.uv; float r = length(p), fl = 0.86 + 0.14 * sin(_Time.y * (7.0 + 5.0 * i.c.a) + i.c.a * 60.0) * sin(_Time.y * 3.1 + i.c.a * 23.0);
                float core = smoothstep(0.13, 0.03, length(p * float2(1.25, 0.85))), halo = pow(saturate(1.0 - r), 3.0), star = (exp(-abs(p.x) * 26.0) + exp(-abs(p.y) * 26.0)) * pow(saturate(1.0 - r), 4.0);
                return float4((i.c.rgb * (halo * 0.55 + star * 0.35) + (i.c.rgb * 0.5 + 0.5 * dot(i.c.rgb, 0.4)) * core * 2.4) * fl * _Power * (0.9 + 0.35 * _CathBeat), 0.0);
            }
            ENDCG
        }
    }
}
