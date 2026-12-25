// Flat black, or (with _Push) the same shape pushed a hair sideways in the line's colour and drawn first, without depth:
// eight pushed copies behind the black one leave a single line round the whole figure and none inside it.
Shader "Empress/Silhouette" {
    Properties { [HDR] _Color ("Color", Color) = (0,0,0,1)  _Push ("Push (x, y, width in metres)", Vector) = (0,0,0,0)  [Enum(Off,0,On,1)] _Depth ("Write depth", Float) = 1 }
    SubShader {
        Tags { "Queue"="Geometry+5" "RenderType"="Opaque" }
        Cull Off
        ZWrite [_Depth]
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color, _Push;
            float4 vert(float4 v : POSITION) : SV_POSITION {
                float4 p = UnityObjectToClipPos(v);
                float px = max(0.7 * max(1.0, _ScreenParams.y / 1080.0), _Push.z * abs(UNITY_MATRIX_P._m11) * _ScreenParams.y * 0.5 / max(0.01, p.w));
                p.xy += _Push.xy * px * 2.0 / _ScreenParams.xy * p.w;
                return p;
            }
            float4 frag() : SV_Target { return float4(_Color.rgb, 1.0); }
            ENDCG
        }
    }
}
