// A sheet of flame on a quad (feet at v = 0). _Power 0..1 how high it stands, _Wide how many tongues side by side, _Dark black smoke over it.
Shader "Musician/Fire" {
    Properties { _Power ("Power", Float) = 1  _Seed ("Seed", Float) = 0  _Wide ("Tongues", Float) = 1  [HDR] _Hot ("Hot", Color) = (1.9,0.72,0.13,1)  [HDR] _Cold ("Edge", Color) = (0.9,0.07,0.008,1)  _Dark ("Smoke", Float) = 0.5 }
    SubShader {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float _Power, _Seed, _Wide, _Dark; float4 _Hot, _Cold;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float4 frag(v2f i) : SV_Target {
                float t = _Time.y, pow1 = saturate(_Power) * (1.0 + 0.16 * _CathBeat); float2 p = float2((i.uv.x - 0.5) * _Wide, i.uv.y / max(0.05, pow1));
                float2 q = float2(p.x * 2.6 + _Seed, p.y * 1.5 * pow1 - t * 1.35); q.x += (fbm(q * 1.2 + 4.0) - 0.45) * 1.3 * p.y;
                float n = fbm(q * 1.5), n2 = fbm(q * 3.4 + float2(0, -t * 1.1));
                float side = _Wide < 1.6 ? 1.0 - pow(abs(i.uv.x - 0.5) * 2.0, 1.6) * (0.9 + 0.5 * p.y) : smoothstep(0.0, 0.12, min(i.uv.x, 1.0 - i.uv.x)) * (0.75 + 0.45 * vnoise(float2(p.x * 1.3 + _Seed, t * 0.8)));
                float f = side * 1.15 - p.y * 1.25 + (n - 0.42) * 1.7 + (n2 - 0.45) * 0.6; float foot = _Wide > 6.0 ? 0.0 : 0.2 * pow(abs(i.uv.x - 0.5) * 2.0, 2.0); f -= smoothstep(0.24, 0.0, i.uv.y - foot + (n - 0.5) * 0.3) * 1.7; f -= smoothstep(0.66, 1.0, i.uv.y) * 1.4; f = _Power < 0.02 ? -1.0 : f;
                float body = smoothstep(0.02, 0.34, f), core = smoothstep(0.32, 0.95, f);
                float smoke = _Dark * smoothstep(-0.55, 0.15, f) * (1.0 - body) * smoothstep(0.1, 0.5, p.y) * smoothstep(1.0, 0.75, i.uv.y) * side;
                float3 c = lerp(_Cold.rgb, _Hot.rgb, core) * body; c += float3(0.75, 0.55, 0.3) * pow(core, 3.0);
                return float4(c * saturate(_Power * 3.0), saturate(body * 0.72 + smoke * 0.6) * saturate(_Power * 3.0));
            }
            ENDCG
        }
    }
}
