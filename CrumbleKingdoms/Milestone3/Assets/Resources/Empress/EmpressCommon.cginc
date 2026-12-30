// Small noise helpers shared by the Empress's shaders.
#ifndef EMPRESS_COMMON
#define EMPRESS_COMMON
float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float vnoise(float2 p) {
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
}
float fbm(float2 p) {
    float a = 0.5, s = 0.0;
    for (int k = 0; k < 5; k++) { s += a * vnoise(p); p = p * 2.03 + float2(17.1, 9.2); a *= 0.5; }
    return s;
}
float ridge(float2 p) { return 1.0 - abs(vnoise(p) * 2.0 - 1.0); }
float segDist(float2 p, float2 a, float2 b) { float2 pa = p - a, ba = b - a; float h = saturate(dot(pa, ba) / dot(ba, ba)); return length(pa - ba * h); }
#endif
