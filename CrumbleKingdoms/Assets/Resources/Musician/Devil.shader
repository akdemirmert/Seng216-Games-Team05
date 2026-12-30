// Paganini's devil: burnt hide with fire in its cracks, horn, bone, the skin of his wings. What a vertex is comes with its
// colour (r: 0 hide, 0.4 horn, 0.8 tooth, 1 wing; g: how open it lies), the pattern sticks to the body.
Shader "Musician/Devil" {
    Properties { _Show ("Shown", Float) = 1  _Foot ("Floor (world y)", Float) = 0  _Breath ("Fire in the throat", Float) = 1  _Part ("Pattern offset", Vector) = (0,0,0,0) }
    SubShader {
        Tags { "Queue"="Geometry+6" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float _Show, _Foot, _Breath; float4 _Part;
            struct a2v { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; float2 k : TEXCOORD3; };
            v2f vert(a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); o.p = v.vertex.xyz; o.k = v.color.rg; return o; }
            float n3(float3 p) { float3 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); float2 a = i.xy + i.z * 37.3, b = a + 37.3;
                return lerp(lerp(lerp(hash21(a), hash21(a + float2(1, 0)), f.x), lerp(hash21(a + float2(0, 1)), hash21(a + float2(1, 1)), f.x), f.y), lerp(lerp(hash21(b), hash21(b + float2(1, 0)), f.x), lerp(hash21(b + float2(0, 1)), hash21(b + float2(1, 1)), f.x), f.y), f.z); }
            float f3(float3 p) { return 0.52 * n3(p) + 0.27 * n3(p * 2.03 + 7.1) + 0.14 * n3(p * 4.1 + 3.3) + 0.07 * n3(p * 8.3 + 1.7); }
            float4 frag(v2f i, float face : VFACE) : SV_Target {
                float3 q = i.p + _Part.xyz, v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n) * (face > 0 ? 1.0 : -1.0); float rough = f3(q * 3.1), ao = i.k.y, id = i.k.x;
                clip(_Show * 1.3 - 0.15 - f3(q * 1.7) * 0.9 + 0.001);
                n = normalize(n + (float3(n3(q * 9.0), n3(q * 9.0 + 11.0), n3(q * 9.0 + 23.0)) - 0.5) * (id < 0.2 ? 0.34 : 0.12));
                float3 hide = lerp(float3(0.020, 0.008, 0.008), float3(0.075, 0.017, 0.013), rough), horn = float3(0.055, 0.044, 0.038) * (0.5 + rough), bone = float3(0.62, 0.53, 0.38) * (0.6 + 0.6 * rough);
                float3 base = id < 0.2 ? hide : id < 0.6 ? horn : id < 0.9 ? bone : float3(0.06, 0.012, 0.01);
                float3 fireDir = normalize(float3(-0.78, -0.05, -0.62)), backDir = normalize(float3(0.7, 0.45, 0.55)), topDir = normalize(float3(-0.1, 0.9, -0.42));
                float3 r = reflect(-v, n); float wet = pow(saturate(dot(r, fireDir)), 26.0) * 0.9 + pow(saturate(dot(r, topDir)), 34.0) * 0.35;
                float3 c = base * (float3(0.16, 0.06, 0.05) + float3(4.6, 1.35, 0.34) * pow(saturate(dot(n, fireDir) * 0.8 + 0.2), 2.2) * (0.85 + 0.35 * _CathBeat) + float3(2.6, 0.5, 0.3) * saturate(dot(n, backDir)) + float3(0.9, 0.55, 0.6) * saturate(dot(n, topDir)) + cathLight(i.w, n) * 0.22) * ao * ao;
                c += wet * float3(1.0, 0.45, 0.2) * ao * (id < 0.2 ? 0.5 : id < 0.6 ? 0.35 : 0.8);
                float f = pow(1.0 - saturate(dot(n, v)), 3.2); c += f * float3(1.5, 0.17, 0.025) * (0.3 + 0.7 * ao) * saturate(0.55 + 0.6 * n.x + 0.4 * n.y) * (id > 0.9 ? 0.0 : 1.0);
                if (id < 0.2) {                                                                              // what burns under it
                    float3 s = q * 1.25; s += (f3(q * 1.1) - 0.5) * 1.6; float ridge = 1.0 - abs(f3(s) * 2.12 - 1.0); float low = saturate(1.1 - (i.w.y - _Foot) * 0.11);
                    float crack = smoothstep(0.972, 1.0, ridge) * smoothstep(0.42, 0.62, n3(q * 0.75 + 4.0) + 0.35 * low) * (0.3 + 0.8 * low); float pulse = 0.75 + 0.5 * sin(_Time.y * 2.4 + q.y * 1.3) * 0.5 + 0.8 * _CathBeat;
                    c *= 1.0 - 0.5 * smoothstep(0.9, 0.97, ridge); c += crack * float3(3.4, 0.62, 0.06) * pulse + smoothstep(0.9, 1.0, ridge) * low * low * float3(0.12, 0.012, 0.001);
                }
                if (id > 0.9) {                                                                              // the wings: lit through from the fire behind them
                    float vein = 1.0 - abs(f3(float3(q.xy * 1.5, 2.0)) * 2.1 - 1.0); c *= 0.45; c += float3(0.13, 0.010, 0.004) * (0.3 + 1.1 * f3(q * 0.9)) * (0.8 + 0.6 * _CathBeat); c = lerp(c, float3(0.02, 0.004, 0.003), smoothstep(0.9, 0.985, vein) * 0.8);
                }
                float3 m = (q - float3(0.0, 3.93, -0.66)) / float3(0.4, 0.27, 0.46); float throat = _Part.w * _Breath * exp(-max(0.0, dot(m, m) - 0.6) * 3.2); c += throat * float3(4.2, 1.25, 0.14) * (id > 0.6 && id < 0.9 ? 0.18 : 1.0) * (0.8 + 0.4 * n3(float3(q.xy * 6.0, _Time.y * 5.0)));
                float sink = saturate(1.0 - (i.w.y - _Foot) * 0.6); c += sink * sink * float3(2.8, 0.6, 0.06);
                c += step(_Show, 0.995) * smoothstep(0.12, 0.0, _Show * 1.3 - 0.15 - f3(q * 1.7) * 0.9) * float3(5.0, 1.4, 0.2);
                return float4(c, 1.0);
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
