// The world under his fists, as one half of a ball of radius 1 (_Side -1 or 1, cut along a jagged line through +y, where he strikes). Cracks run out from there
// as _Crack goes from 0 to 1; the rift itself is _Gap wide at +y and reaches _Reach radians round the world. What is seen through it is molten.
Shader "Deimos/World" {
    Properties { _Side ("Half", Float) = 1  _Crack ("Cracks", Range(0,1)) = 0  _Heat ("Heat", Range(0,1)) = 0  _Near ("Seen from the ground", Float) = 0  _Seed ("Seed", Float) = 0  _Gap ("Rift", Float) = 0  _Reach ("How far it runs", Float) = 0.001 }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            float _Side, _Crack, _Heat, _Seed, _Near, _Gap, _Reach;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 p : TEXCOORD1; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.w = mul(unity_ObjectToWorld, v).xyz; o.p = v.xyz; return o; }
            float h3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float n3(float3 x) {
                float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
            }
            float fbm(float3 p) { return n3(p) * 0.533 + n3(p * 2.03 + 7.1) * 0.267 + n3(p * 4.1 + 3.7) * 0.133 + n3(p * 8.3 + 1.9) * 0.067; }
            float jag0(float2 q) {
                float wide = (n3(float3(q * 5.0, 3.0)) - 0.5) * 0.16 + (n3(float3(q * 17.0, 9.0)) - 0.5) * 0.05;
                float fine = (n3(float3(q * 24.0, 3.0)) - 0.5) * 0.036 + (n3(float3(q * 95.0, 9.0)) - 0.5) * 0.017 + (n3(float3(q * 330.0, 5.0)) - 0.5) * 0.005; return lerp(wide, fine, _Near);
            }
            float jag(float3 p) { return jag0(p.yz) - jag0(float2(1.0, 0.0)); }                            // through +y, exactly
            float4 frag(v2f i, float face : VFACE) : SV_Target {
                float3 p = normalize(i.p), v = normalize(_WorldSpaceCameraPos - i.w); float far = acos(clamp(p.y, -1.0, 1.0));                  // radians from where he strikes
                float cut = (p.x - jag(p)) * _Side - _Gap * pow(saturate(1.0 - far / _Reach), 0.6); clip(cut);
                float3 hot = float3(1.0, 0.40, 0.09), white = float3(1.0, 0.85, 0.6);
                if (face < 0.0) { float m = fbm(p * 7.0 + _Time.y * 0.12); return float4(hot * (0.7 + 2.6 * m * m) + white * pow(m, 5.0) * 5.0, 1.0); }
                float3 n = normalize(mul((float3x3)unity_ObjectToWorld, p));
                float land = saturate((fbm(p * 2.6 + 11.0 + _Seed) - 0.5) * 9.0), h = fbm(p * 9.0 + 4.0); float3 c = lerp(float3(0.014, 0.055, 0.075), float3(0.09, 0.105, 0.07) * (0.5 + h), land);
                float cloud = saturate((fbm(p * float3(3.5, 7.0, 3.5) + float3(_Time.y * 0.01, 0.0, 0.0)) - 0.52) * 4.0); c = lerp(c, float3(0.42, 0.5, 0.52), cloud * 0.6 * (1.0 - _Heat));
                c = lerp(c, lerp(float3(0.050, 0.085, 0.034), float3(0.115, 0.092, 0.066), saturate((fbm(p * 42.0) - 0.47) * 6.0)) * (0.5 + 1.0 * fbm(p * 170.0)), _Near);
                float a = atan2(p.z, p.x), reach = _Crack * 3.4, k = 0.0, halo = 0.0;
                for (int j = 0; j < 9; j++) {
                    float a0 = j * 0.698 + 0.3 * sin(j * 7.0), wob = 0.85 * (n3(float3(far * 3.0, j * 3.1, 0.0)) - 0.5) + 0.3 * (n3(float3(far * 13.0, j * 5.7, 0.0)) - 0.5);
                    float da = abs(frac((a - a0 - wob) / 6.28318 + 0.5) - 0.5) * 6.28318 * max(sin(far), 0.02), len = reach * (0.45 + 0.55 * h3(float3(j, 2.0, 1.0)));
                    float wd = 0.012 + 0.03 * _Crack * saturate(1.0 - far / max(len, 0.01)), fine = wd * (1.0 - 0.8 * _Near), on = step(far, len); k = max(k, saturate(1.5 - da / fine) * on); halo += exp(-da * (16.0 + 50.0 * _Near)) * on;
                }
                float cell = abs(fbm(p * 5.5 + 2.0) * 2.0 - 1.0); k = max(k, saturate(1.0 - cell * 14.0) * saturate((reach * 0.8 - far) * 3.0) * (1.0 - _Near)); float on2 = saturate((_Reach - far) * 6.0 / max(_Reach, 0.05)), edge = exp(-cut * (26.0 + 300.0 * _Near)) * max(saturate(_Crack * 1.6 - 0.5), on2);
                float3 l = normalize(float3(-0.55, 0.65, -0.5)); float d = saturate(dot(n, l)), rim = pow(1.0 - saturate(dot(n, v)), 2.6);
                float3 o = c * (d * float3(0.95, 1.15, 1.15) + 0.10) * 1.5 + float3(0.42, 0.95, 0.92) * rim * 0.55 * (0.3 + d) * (1.0 - _Near) + hot * halo * 0.10 * (1.0 + _Heat);
                o += k * (hot * 3.4 + white * exp(-far * 2.2) * 3.0 * (1.0 - 0.8 * _Near)) + hot * edge * 3.0 + hot * exp(-far * (7.0 + 20.0 * _Near)) * _Crack * 3.0; return float4(o, 1.0);
            }
            ENDCG
        }
    }
}
