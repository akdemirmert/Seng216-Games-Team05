// Everything is drawn into a point and comes back out of one: the change from one scene to another.
Shader "Realm/Iris" {
    Properties { _MainTex ("-", 2D) = "white" {}  _Open ("Open", Range(0,1)) = 1  _Aspect ("Width / height", Float) = 1.78 }
    SubShader {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Open, _Aspect;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float4 frag(v2f i) : SV_Target {
                float2 p = (i.uv - 0.5) * float2(_Aspect, 1.0); float r = length(p), a = atan2(p.y, p.x), R = _Open * (0.5 * length(float2(_Aspect, 1.0)) + 0.12) - 0.004;
                r += 0.014 * saturate(_Open * 1.4) * sin(a * 3.0 + _Time.y * 5.0 + r * 9.0); float shut = smoothstep(R - 0.003, R + 0.003, r), e = r - R;
                float rim = (exp(-abs(e) * 90.0) + 0.45 * exp(-max(e, 0.0) * 13.0) * step(0.0, e)) * smoothstep(0.0, 0.05, _Open) * (0.7 + 0.3 * sin(a - _Time.y * 6.0)); float3 c = float3(0.0012, 0.0012, 0.0026) + rim * float3(1.0, 0.50, 0.14);
                return float4(c, saturate(shut + rim * 0.9));
            }
            ENDCG
        }
    }
}
