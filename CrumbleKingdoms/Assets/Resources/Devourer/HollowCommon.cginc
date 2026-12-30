// The Devourer's light and sky: noise, the starry night over the endless water, and the few globals Hollow.cs sets every frame.
#ifndef HOLLOW_COMMON
#define HOLLOW_COMMON
#include "UnityCG.cginc"
float4 _HlO;          // xyz: where the place lies, w: height of the water (world)
float4 _HlHole;       // the hole in his chest: position, how far its light reaches
float4 _HlHalo;       // the swallowed sun behind his head: position, radius
float4 _HlState;      // beat 0..1, fury 0..1 (gold to blood), strength of the light, hunger 0..1 (everything streams into the hole)
float4 _HlRings[10];  // waves running over the water: x, z, age, strength

float h21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float2 h22(float2 p) { float n = h21(p); return float2(n, h21(p + n + 3.7)); }
float h31(float3 p) { return h21(p.xy + p.z * float2(37.3, 17.9)); }
float vn(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f); return lerp(lerp(h21(i), h21(i + float2(1, 0)), f.x), lerp(h21(i + float2(0, 1)), h21(i + float2(1, 1)), f.x), f.y); }
float fbm(float2 p) { float a = 0.5, s = 0.0; for (int k = 0; k < 4; k++) { s += a * vn(p); p = p * 2.03 + float2(17.1, 9.2); a *= 0.5; } return s; }
float n3(float3 p) { float3 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(h31(i), h31(i + float3(1, 0, 0)), f.x), lerp(h31(i + float3(0, 1, 0)), h31(i + float3(1, 1, 0)), f.x), f.y), lerp(lerp(h31(i + float3(0, 0, 1)), h31(i + float3(1, 0, 1)), f.x), lerp(h31(i + float3(0, 1, 1)), h31(i + float3(1, 1, 1)), f.x), f.y), f.z); }
float f3(float3 p) { return 0.54 * n3(p) + 0.28 * n3(p * 2.03 + 7.1) + 0.18 * n3(p * 4.1 + 3.3); }

float3 hlCol() { return lerp(float3(1.0, 0.60, 0.20), float3(1.25, 0.17, 0.05), _HlState.y); }

float3 hlStars(float2 p, float dens, float size, float seed) {
    float2 g = floor(p), f = frac(p) - 0.5; float h = h21(g + seed); float2 o = (h22(g + seed * 2.1) - 0.5) * 0.7; float r = length(f - o), tw = 0.65 + 0.35 * sin(_Time.y * (0.8 + 3.0 * frac(h * 71.0)) + h * 40.0);
    float on = step(1.0 - dens, h), big = step(0.985, frac(h * 913.0)); float s = smoothstep(size * (1.0 + big), 0.0, r); s *= s; float2 a = abs(f - o); s += big * saturate(0.012 / (a.x * 40.0 + a.y * 900.0 + 0.02) - 0.02) + big * saturate(0.012 / (a.y * 40.0 + a.x * 900.0 + 0.02) - 0.02);
    return on * s * tw * lerp(float3(1.0, 0.82, 0.55), float3(0.65, 0.8, 1.25), frac(h * 37.0));
}

// The night, by direction. Below the horizon the caller passes the mirrored direction.
float3 hlSky(float3 d) {
    float fury = _HlState.y, t = _Time.y, y = saturate(d.y); float2 p = d.xy / (abs(d.z) + 0.3); float3 col = hlCol();
    float3 c = lerp(float3(0.016, 0.024, 0.074), float3(0.002, 0.003, 0.012), pow(saturate(y * 1.5), 0.6)); c = lerp(c, c.brg * float3(1.6, 0.4, 0.5), fury * 0.7);
    float2 q = float2(p.x * 0.88 + p.y * 0.47, p.y * 0.88 - p.x * 0.47 - 0.62); float w = fbm(p * 2.1 + t * 0.012), band = exp(-pow((q.y + (w - 0.5) * 0.62) * 2.7, 2.0)), dust = fbm(p * 4.3 + w * 2.2 - t * 0.02), lane = smoothstep(0.45, 0.72, fbm(p * 6.1 + 3.0 + w));
    c += band * dust * dust * (1.0 - 0.75 * lane) * col * 0.46 + band * dust * lerp(float3(0.05, 0.02, 0.12), float3(0.12, 0.0, 0.02), fury);
    c += pow(fbm(p * 1.6 + float2(9.0, t * 0.01)), 3.0) * lerp(float3(0.03, 0.11, 0.2), float3(0.2, 0.02, 0.04), fury) * 0.9;
    float thr = 0.0; [unroll] for (int k = 0; k < 6; k++) { float s = k * 1.618, x0 = -1.5 + 0.6 * k + 0.16 * sin(s * 7.0); float x = p.x - x0 - 0.13 * sin(p.y * (2.1 + 0.3 * k) + s * 3.0) * p.y - 0.03 * sin(p.y * 9.0 + s * 5.0), wd = 0.0035 * (1.0 + 2.0 * exp(-p.y * 7.0)); thr += pow(wd * wd / (x * x + wd * wd), 1.35) * exp(-p.y * (0.9 + 0.35 * frac(s * 3.1))) * (0.7 + 0.3 * sin(t * 0.7 + p.y * 14.0 - s * 4.0)); }
    c += thr * col * (1.1 + 0.9 * _HlState.x);                                              // roots of light, rising out of the horizon
    c += (hlStars(p * 26.0, 0.16, 0.13, 1.0) * 0.5 + hlStars(p * 13.0, 0.09, 0.1, 5.0) * 1.2 + band * hlStars(p * 44.0, 0.3, 0.16, 9.0) * 0.5) * saturate(y * 9.0) * (1.0 + 0.4 * _HlState.x);
    c += exp(-y * 9.0) * col * (0.055 + 0.05 * _HlState.x) + exp(-y * 40.0) * col * 0.30;
    return c;
}

// What falls on a thing standing in this place.
float3 hlLight(float3 w, float3 n) {
    float3 col = hlCol(), c = lerp(float3(0.010, 0.012, 0.030), float3(0.030, 0.042, 0.105), n.y * 0.5 + 0.5) * 1.5;
    float3 a = _HlHalo.xyz - w; float la = length(a); c += col * 0.85 * _HlState.z * saturate(dot(n, a / la) * 0.85 + 0.15) * (1.0 + 0.3 * _HlState.x);
    float3 b = _HlHole.xyz - w; float lb = length(b), r = max(0.01, _HlHole.w), k = saturate(1.0 - lb / (r * 3.0)); c += lerp(col, float3(0.8, 0.55, 1.2), 0.2) * 1.3 * k * k * (0.35 + 0.65 * saturate(dot(n, b / lb)));
    c += float3(0.055, 0.075, 0.15) * saturate(dot(n, normalize(float3(-0.5, 0.45, -0.75))));   // a cold fill from where we stand
    return c;
}
#endif
