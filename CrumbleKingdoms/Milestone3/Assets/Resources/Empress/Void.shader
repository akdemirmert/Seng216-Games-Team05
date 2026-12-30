// What replaces the sky: black with slow red smoke, streaks that burst outwards on a hit and a darker rim.
Shader "Empress/Void" {
    Properties { _Fade ("Fade", Range(0,1)) = 0  _Red ("Red", Float) = 0.3  _Burst ("Burst", Float) = 0  _Aspect ("Aspect", Float) = 1.78  _Centre ("Centre", Vector) = (0,0,0,0) }
    SubShader {
        Tags { "Queue"="Transparent-60" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite On      // whatever lies behind it (far sea, clouds) is gone; the sea in front is drawn over it
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "EmpressCommon.cginc"
            float _Fade, _Red, _Burst, _Aspect;
            float4 _Centre;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2.0 - 1.0; return o; }
            float4 frag(v2f i) : SV_Target {
                float2 p = i.uv * float2(_Aspect, 1.0), c = p - _Centre.xy;
                float t = _Time.y;
                float2 w = float2(fbm(p * 1.3 + t * 0.05), fbm(p * 1.3 + 5.2 - t * 0.04));
                float smoke = fbm(p * 1.1 + w * 1.9 + float2(0.0, -t * 0.07));
                float s = smoothstep(0.42, 0.86, smoke);
                float r = length(c), ang = atan2(c.y, c.x);
                float3 col = float3(0.004, 0.0, 0.002) + s * float3(0.26, 0.003, 0.012) * _Red * (1.0 - 0.45 * saturate(r * 0.55));
                float rays = pow(vnoise(float2(ang * 14.0, t * 3.0)), 3.0) + 0.6 * pow(vnoise(float2(ang * 37.0 + 9.0, t * 5.0)), 4.0);
                col += rays * _Burst * float3(0.5, 0.008, 0.016) * exp(-r * 1.1);
                col += exp(-r * 2.6) * _Burst * float3(0.42, 0.01, 0.02);
                // the dark comes in as ink from the edges, not as a plain fade
                float ink = saturate((_Fade * 2.1 - 1.1) + fbm(p * 2.0 + 3.0) * 0.9 + (r * 0.35 - 0.35));
                float a = lerp(smoothstep(0.02, 0.22, ink), 1.0, smoothstep(0.75, 1.0, _Fade)) * smoothstep(0.0, 0.08, _Fade);
                clip(a - 0.3);
                return float4(col, a);
            }
            ENDCG
        }
    }
}
