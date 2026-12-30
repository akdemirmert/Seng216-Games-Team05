// Everything the cathedral is built of. Kind: 0 ashlar wall, 1 floor tiles, 2 carved stone, 3 wood, 4 metal, 5 plain.
Shader "Musician/Stone" {
    Properties { _Tint ("Tint", Color) = (0.5,0.5,0.55,1)  _Kind ("Kind", Float) = 0  _Local ("Object space", Float) = 0  [HDR] _Emit ("Glow", Color) = (0,0,0,0)  _Crack ("Cracks", Float) = 1  _Gloss ("Gloss", Float) = 0.2  _Back ("Cull", Float) = 2 }
    SubShader {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull [_Back]
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MusicianCommon.cginc"
            float4 _Tint, _Emit; float _Kind, _Local, _Crack, _Gloss;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 p : TEXCOORD2; float3 m : TEXCOORD3; };
            v2f vert(appdata_base v) {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal);
                float3 s = float3(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m01_m11_m21), length(unity_ObjectToWorld._m02_m12_m22));
                o.p = _Local > 0.5 ? v.vertex.xyz * s : o.w - _CathO.xyz; o.m = _Local > 0.5 ? v.normal : o.n; return o;
            }
            float4 frag(v2f i, float face : VFACE) : SV_Target {
                float3 n = normalize(i.n) * (face > 0 ? 1.0 : -1.0), a = abs(normalize(i.m));
                float2 uv = a.y > 0.6 ? i.p.xz : a.x > a.z ? i.p.zy : i.p.xy;
                float grime = fbm(uv * 0.7 + 3.1), fine = fbm(uv * 5.0); float3 col = _Tint.rgb; float spec = _Gloss, joint = 0.0;
                if (_Kind < 0.5) {                                                                          // ashlar
                    float2 g = uv / float2(1.5, 0.75); g.x += 0.5 * fmod(abs(floor(g.y)), 2.0); float2 c = floor(g), f = frac(g);
                    float2 e = min(f, 1.0 - f) * float2(1.5, 0.75); joint = 1.0 - smoothstep(0.015, 0.06, min(e.x, e.y));
                    col *= (0.78 + 0.4 * hash21(c)) * (0.65 + 0.6 * grime) * (0.85 + 0.3 * fine) * (1.0 - 0.7 * joint); col += _Tint.rgb * 0.25 * smoothstep(0.1, 0.03, e.y) * step(0.5, f.y);
                } else if (_Kind < 1.5) {                                                                   // chequered floor
                    float2 g = uv / 2.0, c = floor(g), f = frac(g); float2 e = min(f, 1.0 - f); joint = 1.0 - smoothstep(0.006, 0.02, min(e.x, e.y));
                    float dark = fmod(abs(c.x + c.y), 2.0); float2 q = abs(f - 0.5); float inlay = smoothstep(0.012, 0.0, abs(q.x + q.y - 0.36));
                    col *= lerp(0.8, 0.36, dark) * (0.78 + 0.35 * hash21(c)) * (0.65 + 0.6 * grime); col = lerp(col, _Tint.rgb * float3(1.1, 0.8, 0.45), inlay * 0.35); col *= 1.0 - 0.8 * joint; spec = 0.75 * (1.0 - joint) * (0.6 + 0.4 * grime);
                } else if (_Kind < 2.5) { col *= (0.7 + 0.5 * grime) * (0.85 + 0.3 * fine); }
                else if (_Kind < 3.5) { float g = fbm(float2(uv.x * 9.0, uv.y * 0.8)); col *= 0.55 + 0.8 * g; spec = 0.35; }
                else if (_Kind < 4.5) { col *= 0.8 + 0.35 * fbm(float2(uv.x * 2.0, uv.y * 0.25)); spec = 0.9; }
                float3 lit = cathLight(i.w, n), v = normalize(_WorldSpaceCameraPos - i.w), r = reflect(-v, n);
                float3 o = col * lit;
                float3 sp = _CathMoon.rgb * pow(saturate(dot(r, _CathMoonDir.xyz)), 24.0);
                for (int k = 0; k < 8; k++) { float3 d = _CathL[k].xyz - i.w; float l = length(d), q = saturate(1.0 - l / max(0.01, _CathL[k].w)); sp += _CathC[k].rgb * q * pow(saturate(dot(r, d / max(0.01, l))), 18.0); }
                o += sp * spec * (_Kind > 3.5 && _Kind < 4.5 ? _Tint.rgb * 2.0 : float3(0.5, 0.5, 0.5));
                float3 sky = lerp(_CathDown.rgb, _CathUp.rgb, saturate(r.y * 0.5 + 0.5)); o += sky * spec * pow(1.0 - saturate(dot(n, v)), 3.0) * 0.8;
                float ridge = 1.0 - abs(fbm(uv * 0.55 + fbm(uv * 0.9) * 0.8) * 2.1 - 1.0); float crack = smoothstep(0.98, 0.999, ridge) * smoothstep(0.35, 0.62, vnoise(uv * 0.17 + 5.0) * 0.6 + _CathHeat * 0.5) * _Crack;   // the fire under the stone
                o = lerp(o, o * 0.25, saturate(crack * 2.0) * saturate(_CathHeat * 3.0)); o += crack * _CathHeat * float3(3.4, 0.75, 0.12) * (0.7 + 0.8 * _CathBeat);
                o += _Emit.rgb; if (_Local < 0.5) o *= saturate(1.0 + (i.p.y + 0.35) * 0.24);            // it is dark down there
                return float4(cathFog(o, i.w), 1.0);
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
