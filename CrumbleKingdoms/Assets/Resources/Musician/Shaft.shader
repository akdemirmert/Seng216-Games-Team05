// A shaft of light falling through a window: an additive quad, bright at the top, dust in it.
Shader "Musician/Shaft" {
    Properties { [HDR] _Color ("Colour", Color) = (0.4,0.5,0.9,1)  _Seed ("Seed", Float) = 0 }
    SubShader {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float4 _Color; float _Seed;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float4 frag(v2f i) : SV_Target {
                float x = abs(i.uv.x - 0.5) * 2.0, e = smoothstep(1.0, 0.25, x) * smoothstep(0.0, 0.45, i.uv.y) * smoothstep(1.0, 0.9, i.uv.y);
                float rays = 0.55 + 0.6 * vnoise(float2(i.uv.x * 9.0 + _Seed, _Time.y * 0.25)) * (0.6 + 0.4 * vnoise(float2(i.uv.x * 23.0, _Seed)));
                float dust = 0.8 + 0.5 * fbm(i.uv * float2(3.0, 5.0) + float2(_Time.y * 0.05, -_Time.y * 0.03));
                return float4(_Color.rgb * e * rays * dust * (0.8 + 0.5 * _CathBeat), 0.0);
            }
            ENDCG
        }
    }
}
