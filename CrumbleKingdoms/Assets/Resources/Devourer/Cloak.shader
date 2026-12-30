// The child's rags. The more he has eaten, the more of it shows through the cloth: stars, dust, the light of things that are gone.
Shader "Devourer/Cloak" {
    Properties { _Color ("Cloth", Color) = (0.10,0.085,0.08,1)  _Eaten ("Eaten", Float) = 0  _Ragged ("Ragged below (object y)", Float) = -99 }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HollowCommon.cginc"
            float4 _Color; float _Eaten, _Ragged; float4 _MainLightPosition, _MainLightColor;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); o.p = v.vertex.xyz; return o; }
            float4 frag(v2f i) : SV_Target {
                float a = atan2(i.p.x, i.p.z); clip(i.p.y - _Ragged - 0.10 * vn(float2(a * 5.0, 1.0)) - 0.05 * vn(float2(a * 17.0, 4.0)));
                float3 v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n); if (dot(n, v) < 0.0) n = -n; float weave = 0.82 + 0.18 * sin(i.p.y * 190.0) * sin(a * 60.0), dirt = fbm(i.p.xy * 7.0 + i.p.z * 5.0);
                float3 c = _Color.rgb * weave * (0.6 + 0.7 * dirt) * (0.38 + 0.8 * saturate(dot(n, _MainLightPosition.xyz)) * _MainLightColor.rgb * 0.7 + 0.12 * n.y);
                float3 od = _HlHole.xyz - i.w; float ol = length(od), ok = saturate(1.0 - ol / (max(0.01, _HlHole.w) * 3.0)); c += _Color.rgb * weave * float3(9.0, 5.2, 2.0) * ok * ok * (0.25 + 0.75 * saturate(dot(n, od / max(ol, 0.01))));
                float2 s = i.pos.xy / _ScreenParams.y; float neb = fbm(s * 9.0 + _Time.y * 0.05), in0 = saturate(_Eaten * 1.5 - 0.15 + (neb - 0.5) * 1.1) * _Eaten; float nv = saturate(dot(n, v));
                float3 sky = float3(0.005, 0.007, 0.026) + pow(neb, 4.0) * float3(1.0, 0.45, 0.14) * 0.5 + hlStars(s * 46.0, 0.22, 0.24, 2.0) * 3.0 + hlStars(s * 90.0, 0.2, 0.26, 6.0) * 1.6; c = lerp(c, sky, in0 * 0.92);
                c += pow(1.0 - nv, 3.0) * lerp(float3(0.07, 0.06, 0.06), float3(0.95, 0.5, 0.16), _Eaten) * (0.35 + 0.65 * _Eaten); return float4(c, 1.0);
            }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 vert(float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
            float4 frag() : SV_Target { return 0; }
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
