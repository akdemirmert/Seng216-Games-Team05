// The polished boards of the stage. They mirror a picture of the hall (_Hall, taken once from the front: _Frame is its middle and half its size, _Wall how far away it hangs).
Shader "Musician/Boards" {
    Properties { _Hall ("Hall", 2D) = "black" {}  _Frame ("Middle, half size", Vector) = (0,30,64,32)  _Wall ("z of the wall", Float) = 100  _Tint ("Wood", Color) = (0.16,0.065,0.03,1) }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            sampler2D _Hall; float4 _Frame, _Tint; float _Wall;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float4 frag(v2f i) : SV_Target {
                float2 g = float2(i.w.x / 1.1, i.w.z / 9.0); float c = floor(g.x); g.y += hash21(float2(c, 3.0)); float2 id = float2(c, floor(g.y)), f = frac(g);
                float wood = fbm(float2(i.w.x * 7.0, i.w.z * 0.35) + id * 7.0), joint = smoothstep(0.03, 0.0, min(f.x, 1.0 - f.x)) + smoothstep(0.004, 0.0, min(f.y, 1.0 - f.y));
                float3 col = _Tint.rgb * (0.6 + 0.5 * hash21(id + 5.0)) * (0.6 + 0.8 * wood) * (1.0 - 0.7 * saturate(joint)), n = normalize(float3((hash21(id) - 0.5) * 0.012, 1.0, (wood - 0.5) * 0.02));
                float3 e = normalize(i.w - _WorldSpaceCameraPos), r = reflect(e, n); float t = (_Wall - i.w.z) / max(0.05, r.z); float2 q = (i.w + r * t).xy; q.y = i.w.y + (q.y - i.w.y) * 3.2 + 2.0; float2 h = (q - _Frame.xy) / _Frame.zw * 0.5 + 0.5; float blur = saturate(t / 90.0) * 3.2;
                float3 m = 0.0; for (int k = -2; k <= 2; k++) m += tex2Dlod(_Hall, float4(h + float2(0.0, k * 0.009 * blur), 0.0, blur)).rgb * (k == 0 ? 0.3 : abs(k) == 1 ? 0.22 : 0.13);
                m *= step(0.0, h.y) * smoothstep(0.0, 0.3, h.x) * smoothstep(1.0, 0.7, h.x) * smoothstep(1.0, 0.8, h.y); float fres = 0.16 + 0.95 * pow(1.0 - saturate(dot(-e, n)), 3.0);
                float3 o = col * cathLight(i.w, float3(0.0, 1.0, 0.0)) + m * fres * (1.0 - 0.5 * saturate(joint)) * (1.05 + 0.3 * _CathBeat) * (0.8 + 0.4 * vnoise(float2(h.x * 30.0, _Time.y * 2.0 + h.y * 9.0))); return float4(cathFog(o, i.w), 1.0);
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
