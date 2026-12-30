// Sun, moon and corona on a quad: no light, no fog, before the clouds and behind whatever stands nearer. _Stir: two copies turn slowly against each other, so the streamers live.
Shader "Twins/Sky" {
    Properties { _MainTex ("Picture", 2D) = "white" {} [HDR] _Color ("Colour", Color) = (1,1,1,1) _Src ("Src", Float) = 5 _Dst ("Dst", Float) = 10 _Stir ("Living streamers", Float) = 0 }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend [_Src] [_Dst] ZWrite Off Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _Color; float _Stir;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float2 turn(float2 p, float a) { float s, c; sincos(a, s, c); return float2(p.x * c - p.y * s, p.x * s + p.y * c) + 0.5; }
            float4 frag(v2f i) : SV_Target {
                float4 t = tex2D(_MainTex, i.uv);
                if (_Stir > 0.0) { float2 p = i.uv - 0.5; t = 0.35 * t + 0.45 * tex2D(_MainTex, turn(p, _Time.y * 0.05 * _Stir)) + 0.45 * tex2D(_MainTex, turn(p * float2(-1.0, 1.0), _Time.y * 0.035 * _Stir + 1.3)); }
                return float4(t.rgb * _Color.rgb, saturate(t.a) * _Color.a);
            }
            ENDCG
        }
    }
}
