// The Death Empress's body: a hole in the world with a thin burning edge. No light reaches it.
Shader "Empress/Shadow" {
    Properties { [HDR] _Rim ("Rim", Color) = (1.15,0.03,0.06,1)  _RimPower ("Rim power", Float) = 3.6  _Base ("Base", Color) = (0.006,0.004,0.006,1) }
    SubShader {
        Tags { "Queue"="Geometry+5" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "EmpressCommon.cginc"
            float4 _Rim, _Base; float _RimPower;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            float4 frag(v2f i) : SV_Target {
                float3 view = normalize(_WorldSpaceCameraPos - i.w);
                if (unity_OrthoParams.w > 0.5) view = float3(0, 0, -1);
                float f = pow(1.0 - abs(dot(normalize(i.n), view)), _RimPower);
                float flick = 0.55 + 0.75 * fbm(i.w.xy * 3.5 + float2(0.0, -_Time.y * 1.6));
                return float4(_Base.rgb + _Rim.rgb * f * flick, 1.0);
            }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 vert(float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
            float4 frag() : SV_Target { return 0; }
            ENDCG
        }
    }
}
