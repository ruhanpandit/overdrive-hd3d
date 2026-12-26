#ifndef OVERDRIVE_COMMON
#define OVERDRIVE_COMMON
// Set for the whole scene by Weather.cs: x wetness 0..1, y rain 0..1, z time, w unused.
float4 _OD_Weather;

float Hash1(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float2 Hash2(float2 p) { float n = Hash1(p); return float2(n, Hash1(p + n + 17.1)); }
float Noise2(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash1(i), Hash1(i + float2(1, 0)), f.x), lerp(Hash1(i + float2(0, 1)), Hash1(i + 1), f.x), f.y);
}
float Fbm(float2 p) { return Noise2(p) * 0.5 + Noise2(p * 2.13 + 7.7) * 0.27 + Noise2(p * 4.31 + 3.1) * 0.15 + Noise2(p * 8.7 + 1.3) * 0.08; }

float3 UnpackN(float4 t, float scale)
{
    float3 n; n.xy = (t.ag * float2(t.r, 1)) * 2 - 1; // DXT5nm and BC5
    n.xy *= scale; n.z = sqrt(saturate(1 - dot(n.xy, n.xy))); return n;
}

// Tangent frame from the uv gradient, so meshes need no tangents.
void Frame(float3 p, float3 n, float2 uv, out float3 t, out float3 b)
{
    float3 dx = ddx(p), dy = ddy(p); float2 ux = ddx(uv), uy = ddy(uv);
    float3 c1 = cross(dy, n), c2 = cross(n, dx);
    t = c1 * ux.x + c2 * uy.x; b = c1 * ux.y + c2 * uy.y;
    float m = max(dot(t, t), dot(b, b)); float inv = rsqrt(max(m, 1e-20)); t *= inv; b *= inv;
}
float3 ToWorld(float3 nts, float3 p, float3 n, float2 uv) { float3 t, b; Frame(p, n, uv, t, b); return normalize(t * nts.x + b * nts.y + n * nts.z); }

// Rings from raindrops on standing water. Returns a slope.
float2 Ripples(float2 p, float time)
{
    float2 s = 0;
    for (int k = 0; k < 2; k++)
    {
        float2 q = p * (k == 0 ? 4.5 : 7.1) + k * 3.7, i = floor(q), f = frac(q) - 0.5;
        float2 h = Hash2(i); float t = frac(time * (0.9 + h.x * 0.5) + h.y); float2 d = f - (h - 0.5) * 0.5; float r = length(d);
        float w = sin((r - t * 0.45) * 55) * smoothstep(0.09, 0, abs(r - t * 0.45)) * (1 - t);
        s += d / max(r, 1e-3) * w;
    }
    return s;
}

// Beads of water. xy slope, z cover.
float3 Beads(float2 p, float amount)
{
    float3 o = 0;
    for (int k = 0; k < 2; k++)
    {
        float2 q = p * (k == 0 ? 95.0 : 210.0), i = floor(q), f = frac(q) - 0.5; float2 h = Hash2(i + k * 31);
        float size = lerp(0.12, 0.42, frac(h.x * 7.3)) * step(1 - amount, frac(h.y * 5.1 + h.x));
        float2 d = f - (h - 0.5) * 0.35; float r = length(d) / max(size, 1e-3);
        float in_ = saturate(1 - r); o.xy += d / max(size, 1e-3) * smoothstep(0, 0.35, in_) * step(r, 1); o.z = max(o.z, smoothstep(0, 0.25, in_));
    }
    float px = max(fwidth(p.x), fwidth(p.y)) * 95; return o * saturate(1.4 - px * 1.6);
}
#endif
