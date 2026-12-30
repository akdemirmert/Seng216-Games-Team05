// What runs over the edge of an island and down into nothing: water, sand, lava. uv.y: 0 at the lip, 1 where it is gone.
Shader "Realm/Fall" {
    Properties { [HDR] _Color ("Colour", Color) = (1,1,1,1)  _Speed ("Speed", Float) = 1 }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color; float _Speed;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; float sway = v.texcoord.y * v.texcoord.y; float4 p = v.vertex; p.x += sway * 0.5 * sin(_Time.y * 0.9 + v.texcoord.y * 5.0); o.pos = UnityObjectToClipPos(p); o.uv = v.texcoord.xy; return o; }
            float h(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float n(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(h(i), h(i + float2(1, 0)), f.x), lerp(h(i + float2(0, 1)), h(i + float2(1, 1)), f.x), f.y); }
            float4 frag(v2f i) : SV_Target {
                float y = sqrt(i.uv.y) * 7.0 - _Time.y * _Speed, s = 0.6 * n(float2(i.uv.x * 9.0, y)) + 0.4 * n(float2(i.uv.x * 23.0, y * 1.9 + 3.0)), side = smoothstep(0.0, 0.2, i.uv.x) * smoothstep(1.0, 0.8, i.uv.x), gone = 1.0 - smoothstep(0.25, 1.0, i.uv.y);
                float a = side * gone * smoothstep(0.18 + 0.4 * i.uv.y, 0.72 + 0.2 * i.uv.y, s + 0.22 * (1.0 - i.uv.y)); return float4(_Color.rgb * (0.65 + 0.75 * s), a * _Color.a);
            }
            ENDCG
        }
    }
}
