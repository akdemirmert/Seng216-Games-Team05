// Cold mist lying in the orchestra pit, lit from inside; uv 0..1 over the whole sheet.
Shader "Musician/Mist" {
    Properties { _Deep ("In the hollows", Color) = (0.008,0.02,0.07,1)  [HDR] _Light ("Lit", Color) = (0.05,0.16,0.42,1)  _Alpha ("Alpha", Float) = 1 }
    SubShader {
        Tags { "Queue"="Transparent-14" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float4 _Deep, _Light; float _Alpha;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float4 frag(v2f i) : SV_Target {
                float2 p = i.w.xz * float2(0.075, 0.11), d = float2(_Time.y * 0.035, _Time.y * 0.02); float a = fbm(p + d), b = fbm(p * 1.9 - d * 1.7 + a * 1.4), h = smoothstep(0.25, 0.8, b * 0.65 + a * 0.4);
                float3 c = lerp(_Deep.rgb, _Light.rgb, h * h) * (0.8 + 0.5 * _CathBeat) + _Light.rgb * 0.5 * pow(h, 6.0);
                return float4(c, _Alpha * lerp(smoothstep(0.1, 0.7, h), 1.0, smoothstep(0.4, 0.97, _Alpha)) * smoothstep(0.0, 0.06, i.uv.x) * smoothstep(1.0, 0.94, i.uv.x));
            }
            ENDCG
        }
    }
}
