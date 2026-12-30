// A composer who is not really there: a sculpture of coloured light (r of the vertex colour * 16: what a surface is, g: how open it
// lies), brighter along his edges, faint staves running over him, gone at the foot.
Shader "Musician/Ghost" {
    Properties { [HDR] _Color ("Edge", Color) = (0.6,0.9,2,1)  _Fill ("Fill", Color) = (0.02,0.04,0.1,1)  _Show ("Shown", Float) = 1  _Foot ("Foot (world y)", Float) = 0  _Tall ("Height", Float) = 8 }
    SubShader {
        Tags { "Queue"="Transparent-15" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass { ZWrite On ColorMask 0 }
        Pass {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float4 _Color, _Fill; float _Show, _Foot, _Tall;
            struct a2v { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 k : TEXCOORD2; };
            v2f vert(a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); o.k = float2(v.color.r * 255.0 / 16.0, v.color.g); return o; }
            float4 frag(v2f i) : SV_Target {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.w); float f = 1.0 - abs(dot(n, v)), h = (i.w.y - _Foot) / _Tall;
                float id = floor(i.k.x + 0.5), ao = i.k.y, low = smoothstep(0.04, 0.22, h + 0.06 * fbm(i.w.xy * 0.6 + _Time.y * 0.2));
                float tone = id < 1.5 ? 0.80 : id < 2.5 ? 1.25 : id < 3.5 ? 0.34 : id < 4.5 ? 0.13 : id < 5.5 ? 0.24 : id < 6.5 ? 1.0 : id < 7.5 ? 0.36 : id < 8.5 ? 0.85 : id < 9.5 ? 0.05 : id < 10.5 ? 1.0 : 0.28;
                float shine = id > 2.5 && id < 3.5 ? 0.35 : id > 4.5 && id < 5.5 ? 0.25 : id > 6.5 && id < 8.5 ? 0.4 : 0.06;
                float3 key = normalize(float3(-0.55, 0.62, -0.56)), hv = normalize(key + v); float lit = saturate(dot(n, key) * 0.75 + 0.25), under = saturate(-n.y * 0.5 + 0.35) * 0.18;
                float stave = smoothstep(0.1, 0.03, abs(frac(i.w.y * 1.1 + 0.15 * sin(i.w.x * 0.5 + _Time.y * 2.0)) - 0.5)) * step(frac(i.w.y * 0.16), 0.55);
                float appear = smoothstep(0.0, 0.3, _Show * 1.4 - fbm(i.w.xy * 0.8) * 0.9 - 0.02);
                float a = appear * low, form = tone * (lit * lit * 0.95 + under + 0.05) * lerp(ao * ao, 1.0, 0.1) + shine * pow(saturate(dot(n, hv)), 24.0) * ao;
                float3 tint = lerp(_Color.rgb, dot(_Color.rgb, 0.45) * float3(1.0, 0.97, 0.93), 0.62 * saturate(form * 1.3)) * (_Color.r > _Color.g * 4.0 && tone < 0.4 ? 0.62 : 1.0);     // red needs more help than blue and gold to show a form
                float3 c = _Fill.rgb + (tint * form * 0.95 + _Color.rgb * (pow(f, 3.2) * (0.35 + 0.65 * ao) * 0.75 + stave * 0.03)) * (0.85 + 0.35 * _CathBeat);
                c += _Color.rgb * 1.6 * smoothstep(0.2, 0.0, abs(appear - 0.5)) * step(_Show, 0.99);
                return float4(c * a, a * 0.92);
            }
            ENDCG
        }
    }
}
