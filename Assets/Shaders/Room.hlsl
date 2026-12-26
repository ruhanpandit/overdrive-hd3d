#include "Common.hlsl"
// Glass with a room behind it, traced as a box. One room per object, centred on its pivot, so depth is right from any angle.
void Room_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float oOcclusion, out float3 oEmission)
{
    float3 N = normalize(NormalWS); N.y = 0; N = normalize(N + float3(1e-5, 0, 0)); float3 T = float3(N.z, 0, -N.x);
    float3 O = GetAbsolutePositionWS(SHADERGRAPH_OBJECT_POSITION); float3 R = _RoomSize.xyz; float2 h = Hash2(floor(O.xz * 3.1) + floor(O.y * 1.7)), h2 = Hash2(h * 91.7 + 4), h3 = Hash2(h * 37.3 + 9);
    float3 rel = PositionWS - O; float3 p = float3(dot(rel, T) + R.x * 0.5 * (1 - _RoomSize.w), rel.y, 0.02); float3 V = -normalize(ViewWS); float3 d = float3(dot(V, T), V.y, max(-dot(V, N), 0.02));
    p.xy = clamp(p.xy, 0.01, R.xy - 0.01);
    float3 t3 = float3(((d.x > 0 ? R.x : 0) - p.x) / (abs(d.x) < 1e-4 ? 1e-4 : d.x), ((d.y > 0 ? R.y : 0) - p.y) / (abs(d.y) < 1e-4 ? 1e-4 : d.y), (R.z - p.z) / d.z);
    float t = min(t3.x, min(t3.y, t3.z)); float3 q = p + d * t; float3 lamp = float3(R.x * 0.5, R.y - 0.25, R.z * 0.45); float3 L = lamp - q; float fall = 1 / (0.6 + dot(L, L) * 0.35);
    float3 wall = lerp(float3(0.62, 0.56, 0.46), lerp(float3(0.55, 0.6, 0.62), float3(0.6, 0.42, 0.34), h3.x), h3.y); float3 c;
    if (t == t3.z)
    {
        c = wall; float2 g = q.xy;
        float2 pic = abs(g - float2(R.x * (0.3 + 0.4 * h2.x), 1.7)) - float2(0.35 + 0.3 * h2.y, 0.28); c = max(pic.x, pic.y) < 0 ? float3(h.y, h2.x, h3.x) * 0.35 + 0.05 : c;
        c = lerp(c, float3(0.05, 0.035, 0.03), step(g.y, 0.75 + 0.25 * h2.y) * step(abs(g.x - R.x * h3.y), 0.8) * (1 - _Shop));
        // Shelves of stock.
        float2 sc = float2(g.x / 0.16, g.y / 0.42); float2 id = floor(sc), f = frac(sc); float high = 0.45 + 0.5 * Hash1(id + h * 53); float3 item = lerp(float3(Hash1(id + 1), Hash1(id + 2), Hash1(id + 3)), wall, 0.35); item = lerp(dot(item, 0.333), item, 0.6) * 0.45;
        float stock = step(f.y, high) * step(0.08, f.x) * step(0.12, Hash1(id + 7)); float3 shelf = lerp(float3(0.10, 0.09, 0.08), item, stock); shelf = f.y > 0.95 ? 0.22 : shelf; c = lerp(c, shelf, _Shop * step(g.y, 2.4));
    }
    else if (t == t3.y) c = d.y > 0 ? 0.7 : lerp(float3(0.20, 0.13, 0.08), float3(0.32, 0.32, 0.30), _Shop);
    else { c = wall * 0.8; float2 g = q.zy; float2 id = floor(float2(g.x / 0.2, g.y / 0.42)); c = lerp(c, float3(Hash1(id + 11), Hash1(id + 12), Hash1(id + 13)) * 0.5 + 0.06, _Shop * step(g.y, 2.2) * step(0.2, Hash1(id + 5))); }
    // Free-standing things in front: two flat layers, a counter and a person or plant.
    for (int k = 0; k < 2; k++)
    {
        float z = R.z * (0.35 + 0.3 * k); float3 s = p + d * ((z - p.z) / d.z); if (s.x < 0 || s.x > R.x || s.y < 0) continue; float2 r = Hash2(h * 13 + k * 3.7);
        float hgt = lerp(0.8, 1.15, r.x) * step(abs(s.x - R.x * r.y), 0.45 + 0.6 * _Shop); float2 b = float2(s.x - R.x * frac(r.x * 7), s.y); float man = min(length(b - float2(0, 1.62)) - 0.11, max(abs(b.x) - 0.21 + 0.05 * abs(b.y - 1.1), abs(b.y - 0.78) - 0.72)) * step(0.55, frac(r.y * 5) + _Shop * 0.2) + step(frac(r.y * 5) + _Shop * 0.2, 0.55);
        if (s.y < hgt || man < 0) { float3 l2 = lamp - s; c = man < 0 ? float3(r.x, r.y, 0.4) * 0.16 + 0.03 : float3(0.2, 0.14, 0.1) * (0.4 + r.x); fall = 0.55 / (0.6 + dot(l2, l2) * 0.35); break; }
    }
    float fitting = t == t3.y && d.y > 0 ? smoothstep(0.32, 0.26, max(abs(q.x - lamp.x) * lerp(1, 0.25, _Shop), abs(q.z - lamp.z))) : 0;
    float3 tint = lerp(float3(1, 0.70, 0.42), float3(0.86, 0.94, 1), step(0.7, h.y + _Shop * 0.25)); float on = step(1 - _LitShare, h.x); float dim = 0.35 + 0.9 * h2.x;
    float3 room = (c * fall * 3 + fitting * 9) * tint * dim;
    // Blinds and curtains.
    float2 w = float2(p.x / R.x, p.y / R.y); float drop = h3.x > 0.45 && _Shop < 0.5 ? h3.y * 0.75 : 0; float blind = step(1 - drop, w.y - 0.02); float slat = 0.7 + 0.3 * sin(p.y * 120 * saturate(1 - fwidth(p.y) * 30));
    float side = _Shop < 0.5 ? step(abs(w.x - 0.5), 0.5) * smoothstep(0.24, 0.27, abs(w.x - 0.5)) * step(0.4, h2.y) : 0; float cloth = max(blind, side);
    room = lerp(room, tint * dim * lerp(0.35, 0.22 * slat, blind) * float3(1, 0.92, 0.8), cloth);
    float3 dark = float3(0.02, 0.022, 0.026) + cloth * 0.12; float dirt = _Dirt * smoothstep(0.4, 0.9, Fbm(p.xy * 1.7 + h * 40));
    oEmission = room * on * _Nits * (1 - dirt * 0.4) + c * 0.004 * _Nits * (1 - on) * (1 - cloth); oBaseColor = lerp(_GlassColor.rgb, dark, 0.5) + dirt * 0.03; oNormalWS = normalize(NormalWS + (Noise2(p.xy * 0.9 + h * 9) - 0.5) * 0.012 * T); oMetallic = 0; oSmoothness = 0.96 - dirt * 0.25; oOcclusion = VertexColor.r;
}
