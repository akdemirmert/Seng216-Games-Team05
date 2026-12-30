// The night over the cathedral: stars, torn clouds, a huge moon (_Moon: x, y, radius, power on the quad, in units of its height).
Shader "Musician/Night" {
    Properties { _Moon ("Moon", Vector) = (0,0.2,0.12,1)  _Aspect ("Aspect", Float) = 1.78  _Red ("Fire below", Float) = 0  _Alpha ("Alpha", Float) = 1  _Blood ("Blood moon", Float) = 0 }
    SubShader {
        Tags { "Queue"="Geometry-20" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float4 _Moon; float _Aspect, _Red, _Blood;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy - 0.5; return o; }
            float4 frag(v2f i) : SV_Target {
                float2 p = i.uv * float2(_Aspect, 1.0); float t = _Time.y, up = saturate(i.uv.y + 0.5);
                float3 col = lerp(float3(0.035, 0.05, 0.12), float3(0.006, 0.009, 0.03), up); float2 sw = p * 1.6 + float2(fbm(p * 2.2 + t * 0.12), fbm(p * 2.2 - t * 0.1 + 7.0)) * 1.4; col = lerp(col, float3(0.02, 0.004, 0.006), _Red * 0.9); col += _Red * (lerp(float3(0.62, 0.09, 0.008), float3(0.05, 0.002, 0.004), smoothstep(0.1, 0.62, up)) * (0.5 + 0.9 * fbm(sw)) + float3(0.5, 0.03, 0.01) * pow(saturate(fbm(sw * 1.3 + 3.0) * 1.5 - 0.45), 2.0));
                float2 g = p * 46.0, c = floor(g); float h = hash21(c); float star = step(0.955, h) * smoothstep(0.14, 0.0, length(frac(g) - 0.5 - (hash22(c) - 0.5) * 0.6)) * (0.6 + 0.4 * sin(t * 3.0 + h * 90.0)); 
                float2 d = p - _Moon.xy; float r = length(d) / max(0.001, _Moon.z); float disc = smoothstep(1.0, 0.975, r);
                float sea = fbm(d / _Moon.z * 1.7 + 7.0); float3 mc = lerp(float3(1.0, 0.98, 0.9), float3(0.55, 0.6, 0.72), smoothstep(0.4, 0.72, sea)) * (1.05 - 0.35 * r * r); mc = lerp(mc, mc * float3(1.5, 0.22, 0.12), _Blood);
                float3 halo = lerp(float3(0.45, 0.55, 0.95), float3(1.2, 0.16, 0.06), _Blood);
                col += star * (1.0 - disc) * 0.9; col = lerp(col, mc * 1.9 * _Moon.w, disc); col += halo * _Moon.w * (exp(-max(0.0, r - 1.0) * 1.5) * 0.5 * (1.0 - disc) + exp(-r * 0.32) * 0.14);
                float2 q = p * float2(1.3, 3.2) + float2(t * 0.025, 0.0); float cl = smoothstep(0.5, 0.85, fbm(q + fbm(q * 1.7) * 0.7)); float rim = saturate(1.6 - r * 0.22) * _Moon.w;
                col = lerp(col, float3(0.02, 0.026, 0.055) + halo * 0.16 * rim + _Red * float3(0.5, 0.07, 0.01) * (1.0 - up), cl * (0.8 - 0.72 * saturate(1.5 - r)));
                return float4(col * (1.0 + 0.2 * _CathBeat), 1.0);
            }
            ENDCG
        }
    }
}
