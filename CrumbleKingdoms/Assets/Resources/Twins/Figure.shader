// The Twins and the woman of the eclipse. The picture carries colour (alpha: what shines); vertex colour: r = how open it lies, g = how much it hangs loose,
// b = what it is (0 skin, 1 cloth, 2 metal, 3 hair, 4 light, 5 night, 6 the player's colour, 7 eye), a = light of its own.
Shader "Twins/Figure" {
    Properties {
        _MainTex ("Picture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Team ("Player", Color) = (1,1,1,1)
        _Corona ("Black sun behind her", Float) = 0
        _Size ("Metres per metre of hers", Float) = 1
        _Loose ("How far loose things swing", Float) = 0.02
        _Lag ("Left behind when she moves", Vector) = (0,0,0,0)
        _Shine ("Embroidery", Float) = 0.35
        _Show ("There", Range(0,1)) = 1
    }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex; float4 _BaseColor, _Team, _Lag, _MainLightPosition, _MainLightColor; float _Corona, _Size, _Loose, _Shine, _Show;
        struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float3 p : TEXCOORD3; float4 c : COLOR; };
        float h3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float n3(float3 x) {
            float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(h3(i), h3(i + float3(1,0,0)), f.x), lerp(h3(i + float3(0,1,0)), h3(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(h3(i + float3(0,0,1)), h3(i + float3(1,0,1)), f.x), lerp(h3(i + float3(0,1,1)), h3(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        v2f vert(appdata_full v) {
            v2f o; float3 w = mul(unity_ObjectToWorld, v.vertex).xyz, q = w / _Size; float t = _Time.y, g = v.color.g;
            w += g * _Loose * float3(sin(t * 1.3 - q.y * 3.1 + q.z * 2.0) + 0.5 * sin(t * 2.1 - q.y * 6.0 + q.x * 4.0), 0.35 * sin(t * 1.7 + q.x * 4.0), sin(t * 1.1 - q.y * 2.7 + q.x * 3.0)) + g * _Lag.xyz;
            o.w = w; o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0)); o.n = UnityObjectToWorldNormal(v.normal); o.uv = v.texcoord.xy; o.p = q; o.c = v.color; return o;
        }
        // Where she is not (yet): the hem of a gown that stops being cloth, and all of her while she comes. Returns how close to the edge it is.
        float there(v2f i) {
            float n = n3(i.p * 15.0) * 0.7 + n3(i.p * 34.0) * 0.3, down = i.uv.y > 0.622 && i.c.b * 255.0 < 100.0 && i.c.b * 255.0 > 70.0 ? saturate(((1.0 - i.uv.y) / 0.376 - 0.52) / 0.46) : 0.0;
            float gone = max(_Corona * down, 1.0 - _Show) * 1.08, left = n - gone + 0.04; clip(gone > 0.0 ? left : 1.0); return gone > 0.0 ? saturate(1.0 - left * 13.0) : 0.0;
        }
        ENDCG
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target {
                float edge = there(i); int id = (int)(i.c.b * 255.0 / 16.0); float ao = i.c.r, em = i.c.a; float4 t = tex2D(_MainTex, i.uv); float3 c = t.rgb * (id == 6 ? _Team.rgb : 1.0);
                float3 v = normalize(_WorldSpaceCameraPos - i.w), n = normalize(i.n), l = normalize(_MainLightPosition.xyz), h = normalize(l + v); if (dot(n, v) < 0.0) n = -n;
                float d = dot(n, l), nv = saturate(dot(n, v)), nh = saturate(dot(n, h)), up = 0.5 + 0.5 * n.y; float3 sun = _MainLightColor.rgb, o;
                float open = id == 0 ? 0.62 + 0.38 * ao : 0.35 + 0.65 * ao, wrap = id == 0 ? 0.45 : 0.2, lit = saturate((d + wrap) / (1.0 + wrap)); lit = lit * lit * (3.0 - 2.0 * lit);
                float3 sky = lerp(float3(0.30, 0.28, 0.30), float3(0.46, 0.49, 0.56), up), soft = id == 0 ? lerp(float3(1.0, 0.62, 0.5), 1.0, saturate(lit * 1.6 + 0.25)) : 1.0;
                o = c * (lit * sun * 0.88 * soft + sky * (id == 0 ? float3(1.12, 1.0, 0.95) : 1.0)) * open;
                if (id == 0) o += sun * (0.05 * pow(nh, 12.0) + 0.10 * pow(1.0 - nv, 3.0) * up) * ao;
                else if (id == 2) { float3 r = reflect(-v, n); float k = smoothstep(-0.25, 0.35, r.y) * (0.75 + 0.25 * sin(r.x * 5.0 + r.z * 3.0)); o = c * (0.22 + 1.15 * k + 0.35 * lit) * open * lerp(0.55, 1.0, saturate(dot(sun, 0.4))) + (c + 0.25) * sun * pow(nh, 40.0) * 1.5; }
                else if (id == 3) o += (c + 0.06) * sun * (0.55 * pow(nh, 22.0) + 0.25 * pow(nh, 6.0)) * ao;
                else if (id == 4) o = c * (0.9 + 2.6 * em);
                else if (id == 7) o = c * (0.5 + 0.55 * saturate(d * 0.5 + 0.6)) + pow(nh, 160.0) * sun * 0.8;
                else o += (c * 0.35 + 0.02) * sun * pow(nh, 10.0) * 0.5 * ao;
                float twinkle = 0.55 + 0.45 * sin(_Time.y * 3.0 + n3(i.p * 40.0) * 20.0); o += t.rgb * t.a * _Shine * (id == 7 ? 2.2 : 0.35 + 0.8 * pow(nh, 8.0) + twinkle * 0.5) + c * em * (id == 4 ? 0.0 : 1.5);
                o *= _BaseColor.rgb;
                float rim = pow(1.0 - nv, id == 3 ? 3.0 : 4.5); o += _Corona * rim * (id == 0 ? 0.3 : id == 3 ? 0.3 : 0.8) * float3(1.55, 0.72, 0.24) * (0.45 + 0.75 * up) * (0.5 + 0.5 * ao);
                o += edge * float3(3.4, 1.5, 0.45); return float4(o, 1.0);
            }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target { there(i); return 0; }
            ENDCG
        }
        Pass {
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target { there(i); return 0; }
            ENDCG
        }
    }
}
