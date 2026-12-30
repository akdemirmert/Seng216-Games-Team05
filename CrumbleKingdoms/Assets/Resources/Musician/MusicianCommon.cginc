// Noise and the cathedral's light, shared by the Musician's shaders. The light is a small set of globals that
// CathedralLight.cs sets every frame: an ambient pair, the moon, up to eight lamps or fires, fog, the beat.
#ifndef MUSICIAN_COMMON
#define MUSICIAN_COMMON
#include "UnityCG.cginc"
float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float2 hash22(float2 p) { float n = hash21(p); return float2(n, hash21(p + n + 3.7)); }
float vnoise(float2 p) {
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
}
float fbm(float2 p) { float a = 0.5, s = 0.0; for (int k = 0; k < 4; k++) { s += a * vnoise(p); p = p * 2.03 + float2(17.1, 9.2); a *= 0.5; } return s; }
float segDist(float2 p, float2 a, float2 b) { float2 pa = p - a, ba = b - a; float h = saturate(dot(pa, ba) / dot(ba, ba)); return length(pa - ba * h); }

float4 _CathFog, _CathUp, _CathDown, _CathMoon, _CathMoonDir, _CathO;   // fog: rgb, density
float4 _CathL[8], _CathC[8];                                           // lamps: position and range, colour
float _CathHeat, _CathBeat, _CathLow;                                  // glowing cracks 0..1, the beat, the bass

float3 cathLight(float3 w, float3 n) {
    float3 c = lerp(_CathDown.rgb, _CathUp.rgb, n.y * 0.5 + 0.5);
    c += _CathMoon.rgb * saturate(dot(n, _CathMoonDir.xyz));
    for (int k = 0; k < 8; k++) {
        float3 d = _CathL[k].xyz - w; float r = max(0.01, _CathL[k].w), l = length(d), a = saturate(1.0 - l / r);
        c += _CathC[k].rgb * a * a * (0.3 + 0.7 * saturate(dot(n, d / max(l, 0.01))));
    }
    return c;
}
float3 cathFog(float3 col, float3 w) {
    float d = length(w - _WorldSpaceCameraPos) * _CathFog.w, low = saturate(1.0 - (w.y - _CathO.y) * 0.09);
    float f = 1.0 - exp(-d * d * (1.0 + 0.9 * low));
    return lerp(col, _CathFog.rgb * (1.0 + 0.25 * _CathBeat), f);
}
#endif
