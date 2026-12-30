// Rock torn out of the world: dark and layered where it has cooled, molten in its cracks and wherever it was broken off (from _Cool down). Lit by one far sun.
Shader "Deimos/Torn" {
    Properties { _Tint ("Rock", Color) = (0.3,0.3,0.32,1)  _Cool ("Cold above this height", Float) = 0  _Deep ("Molten this far below", Float) = 10  _Heat ("Heat", Float) = 1  _Local ("Object space", Float) = 0  _Grain ("Size of the pattern", Float) = 1  _Sun ("Sun", Vector) = (-0.55,0.65,-0.5,1) }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float4 _Tint, _Sun; float _Cool, _Deep, _Heat, _Local, _Grain;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; };
            v2f vert(appdata_base v) {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal);
                float3 s = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22)); o.p = _Local > 0.5 ? v.vertex.xyz * s : o.w; return o;
            }
            float h3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float n3(float3 x) {
                float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float fbm(float3 p) { return n3(p) * 0.55 + n3(p * 2.03 + 7.1) * 0.28 + n3(p * 4.1 + 3.7) * 0.17; }
            float4 frag(v2f i) : SV_Target {
                float3 v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n); n *= dot(n, v) < 0.0 ? -1.0 : 1.0; float3 q = i.p * _Grain, hot = float3(1.0, 0.36, 0.07);
                float big = fbm(q * 0.32), fine = fbm(q * 1.7 + 5.0), layer = q.y * 1.1 + big * 3.0, f = abs(frac(layer) - 0.5) * 2.0;
                float3 c = _Tint.rgb * (0.42 + 0.95 * big) * (0.7 + 0.6 * fine) * (0.72 + 0.4 * h3(floor(layer).xxx + 3.0)) * (0.72 + 0.28 * smoothstep(0.0, 0.16, f));
                float deep = saturate((_Cool - i.w.y) / _Deep), sun = saturate(dot(n, normalize(_Sun.xyz)));
                float3 o = c * (sun * float3(1.35, 1.45, 1.5) + float3(0.15, 0.17, 0.21) + hot * (0.55 * saturate(-n.y) + 0.25 * deep) * _Heat);
                float3 s = q * 0.26; s += (fbm(q * 0.55 + 2.0) - 0.5) * 1.5; float ridge = 1.0 - abs(fbm(s) * 2.0 - 1.0), wide = lerp(0.985, 0.90, deep), crack = smoothstep(wide, 1.0, ridge) * saturate(deep * 3.0 + 0.1), halo = smoothstep(wide - 0.14, 1.0, ridge) * deep;
                float pulse = 0.85 + 0.15 * sin(_Time.y * 1.3 + big * 9.0); o = lerp(o, o * 0.35, crack); o += (crack * (hot * 3.0 + float3(1.0, 0.75, 0.4) * crack * crack * 2.4) + halo * hot * 0.22 + hot * pow(deep, 3.0) * (0.10 + 0.9 * pow(fine, 3.0))) * _Heat * pulse;
                o += float3(0.35, 0.75, 0.75) * pow(1.0 - saturate(dot(n, v)), 3.0) * 0.16 * (0.3 + sun); return float4(o, 1.0);
            }
            ENDCG
        }
    }
}
