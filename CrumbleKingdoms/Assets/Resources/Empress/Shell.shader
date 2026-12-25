// The Umbral Shell: smoke-black glass, red cracks that crawl over it, a burning rim; _Hit lights it up.
Shader "Empress/Shell" {
    Properties { [HDR] _Rim ("Rim", Color) = (1.7,0.04,0.08,1)  _Alpha ("Alpha", Range(0,1)) = 1  _Hit ("Hit", Float) = 0 }
    SubShader {
        Tags { "Queue"="Transparent+6" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Back
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "EmpressCommon.cginc"
            float4 _Rim; float _Alpha, _Hit;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float3 o : TEXCOORD2; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); o.o = v.vertex.xyz; return o; }
            float4 frag(v2f i) : SV_Target {
                float3 view = normalize(_WorldSpaceCameraPos - i.w);
                float nv = saturate(dot(normalize(i.n), view)), f = pow(1.0 - nv, 3.4);
                float2 p = i.o.xy * 4.0 + i.o.z;
                float smoke = fbm(p + float2(_Time.y * 0.25, -_Time.y * 0.4));
                float crack = pow(ridge(p * 1.4 + smoke * 1.6 + _Time.y * 0.12), 22.0);
                float3 c = _Rim.rgb * (f * (0.9 + 0.6 * smoke) + crack * (0.45 + f) + _Hit * (0.08 + f));
                float a = saturate(0.5 + 0.35 * smoke + 0.3 * f);
                return float4(c, a) * _Alpha;
            }
            ENDCG
        }
    }
}
