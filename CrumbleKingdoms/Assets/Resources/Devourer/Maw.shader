// The inside of his mouth, close by: long stained teeth, wet flesh. It brings its own light: _Glow comes up out of his throat behind
// us, _Out is what shines in from outside between the teeth. Vertex colour: r 0 flesh, 0.39 spike, 0.78 tooth; g how open it lies.
Shader "Devourer/Maw" {
    Properties { _Glow ("From the throat", Float) = 0.2  _Out ("From outside", Float) = 0.3 }
    SubShader {
        Tags { "Queue"="Geometry+40" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HollowCommon.cginc"
            float _Glow, _Out;
            struct a2v { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 c : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; float2 k : TEXCOORD3; };
            v2f vert(a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.c = mul(UNITY_MATRIX_MV, v.vertex).xyz; o.n = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal)); o.p = v.vertex.xyz; o.k = v.color.rg; return o; }
            float4 frag(v2f i) : SV_Target {
                float3 v = normalize(-i.c), n = normalize(i.n), q = i.p; if (dot(n, v) < 0.0) n = -n; float id = i.k.x, ao = i.k.y; bool tooth = id > 0.6;
                float3 bump = float3(n3(q * 9.0), n3(q * 9.0 + 11.0), n3(q * 9.0 + 23.0)) - 0.5; n = normalize(n + bump * (tooth ? 0.12 : 0.75));
                float root = saturate(1.0 - ao * 1.25), line0 = n3(float3(q.x * 34.0, q.y * 3.0, q.z * 34.0)), stain = f3(q * float3(5.0, 2.2, 5.0));
                float3 ivory = lerp(float3(0.52, 0.46, 0.35), float3(0.21, 0.15, 0.085), smoothstep(0.38, 0.72, stain)) * (0.6 + 0.55 * line0); ivory = lerp(ivory, float3(0.085, 0.016, 0.012), saturate(root * 1.35)); ivory *= lerp(0.35, 1.0, smoothstep(1.02, 0.45, abs(q.y)));
                float3 flesh = lerp(float3(0.030, 0.005, 0.010), float3(0.115, 0.016, 0.020), f3(q * 4.0)); float3 base = tooth ? ivory : flesh;
                float3 L = normalize(float3(0.18, -0.42, 0.9)), hv = normalize(L + v), O = normalize(float3(-0.15, 0.35, -0.92)); float nl = saturate(dot(n, L));
                float3 warm = float3(1.0, 0.66, 0.40), c = base * (warm * nl * _Glow * 2.2 + float3(0.035, 0.042, 0.07)) * (0.25 + 0.75 * ao);
                float gloss = tooth ? 140.0 : 60.0; c += pow(saturate(dot(n, hv)), gloss) * warm * _Glow * (tooth ? 1.3 : 0.7) * ao; c += pow(saturate(dot(n, normalize(float3(0.4, 0.7, 0.55)))), gloss) * float3(0.25, 0.32, 0.5) * 0.35 * ao;      // wet
                float nv = saturate(dot(n, v)), rim = pow(1.0 - nv, 2.6); c += rim * _Out * lerp(float3(1.1, 0.62, 0.22), float3(1.0, 0.85, 0.6), 0.3) * (0.35 + 0.65 * saturate(dot(n, O) + 0.6)) * (tooth ? 1.0 : 0.35);
                if (tooth) c += _Out * 0.10 * ivory * float3(1.6, 0.8, 0.35);                             // light through the thin of the tooth
                float near = smoothstep(0.35, 1.3, length(i.c)); return float4(c * near, 1.0);
            }
            ENDCG
        }
    }
}
