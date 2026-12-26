#include "Common.hlsl"
// Glass with a real room behind it: the room is traced as a box, and a photographed panorama is projected onto its walls.
// _RoomSize.w is 0 when the pivot is the middle of the pane and 1 when it is the corner. Atlas: 4 x 8 cells, shops first, then rooms.
float3 Panorama(float cell, float3 dir, float3 dx, float3 dy)
{
    float r2 = max(dot(dir.xz, dir.xz), 1e-4), r3 = max(dot(dir, dir), 1e-4), r1 = sqrt(r2);
    float2 uv = float2(atan2(dir.x, dir.z) * 0.28647890 + 0.5, asin(clamp(dir.y / sqrt(r3), -1, 1)) * 0.57295780 + 0.5);
    float2 gx = float2((dir.z * dx.x - dir.x * dx.z) / r2 * 0.28647890, (r2 * dx.y - dir.y * dot(dir.xz, dx.xz)) / (r3 * r1) * 0.57295780), gy = float2((dir.z * dy.x - dir.x * dy.z) / r2 * 0.28647890, (r2 * dy.y - dir.y * dot(dir.xz, dy.xz)) / (r3 * r1) * 0.57295780);
    float2 g = float2(length(float2(gx.x, gy.x)), length(float2(gx.y, gy.y))); float2 inset = clamp(g, 0.002, 0.06); uv = clamp(uv, inset, 1 - inset);
    float2 s = float2(0.25, 0.125), o = float2(fmod(cell, 4), 7 - floor(cell / 4)); return SAMPLE_TEXTURE2D_GRAD(_InteriorMap, sampler_InteriorMap, (uv + o) * s, min(abs(gx), 0.1) * s, min(abs(gy), 0.1) * s).rgb;
}
void Room_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float oOcclusion, out float3 oEmission)
{
    float3 N = normalize(NormalWS); N.y = 0; N = normalize(N + float3(1e-5, 0, 0)); float3 T = float3(N.z, 0, -N.x);
    float3 O = GetAbsolutePositionWS(SHADERGRAPH_OBJECT_POSITION); float3 R = _RoomSize.xyz; float W = _RoomSize.x; R.x *= _Shop > 0.5 ? 2.6 : 1; /* a shop is wider than its window */ float2 h = Hash2(floor(O.xz * 3.1) + floor(O.y * 1.7)), h2 = Hash2(h * 91.7 + 4), h3 = Hash2(h * 37.3 + 9);
    R.z *= _Shop > 0.5 ? 0.8 : 0.75 + 0.6 * h3.x; float3 rel = PositionWS - O; float3 p = float3(dot(rel, T) + R.x * 0.5 * (1 - _RoomSize.w), rel.y, 0.02); float3 V = -normalize(ViewWS); float3 d = float3(dot(V, T), V.y, max(-dot(V, N), 0.02)); d.x *= _Shop > 0.5 ? 0.42 : 0.7; d = normalize(d); /* less sideways parallax: no smeared side walls */
    p.xy = clamp(p.xy, 0.01, R.xy - 0.01);
    float3 t3 = float3(((d.x > 0 ? R.x : 0) - p.x) / (abs(d.x) < 1e-4 ? 1e-4 : d.x), ((d.y > 0 ? R.y : 0) - p.y) / (abs(d.y) < 1e-4 ? 1e-4 : d.y), (R.z - p.z) / d.z);
    float3 q = p + d * min(t3.x, min(t3.y, t3.z)); float3 dir = q - float3(R.x * 0.5, 1.45, R.z * 0.1); float flip = _Shop > 0.5 || h2.x < 0.5 ? 1 : -1; dir.x *= flip;
    float cell = floor(h2.y * 15.99) + (_Shop > 0.5 ? 0 : 16); float3 dx = ddx(q), dy = ddy(q); dx.x *= flip; dy.x *= flip; float3 c = Panorama(cell, dir, dx, dy) * 5;
    float3 tint = lerp(float3(1, 0.84, 0.64), float3(0.9, 0.97, 1), smoothstep(0.55, 0.8, h.y)); float on = step(1 - _LitShare, h.x), dim = 0.3 + 1.0 * h3.y * h3.y; float3 room = c * tint * dim;
    // Blinds, net curtains and drapes in homes; posters and stickers on some shop glass.
    float2 w = float2((p.x - 0.5 * (R.x - W)) / W, p.y / R.y); float home = _Shop < 0.5; float drop = home * step(0.5, h3.x) * (0.15 + 0.6 * frac(h2.x * 7)); float blind = step(1 - drop, w.y); float slat = 0.75 + 0.25 * sin(p.y * 120) * saturate(1 - fwidth(p.y) * 30);
    float open = lerp(0.14, 0.34, frac(h2.y * 9)); float edge = abs(w.x - 0.5) + 0.012 * sin(p.y * 3 + h.x * 30); float drape = home * step(0.45, frac(h.y * 5)) * smoothstep(open, open + 0.02, edge); float fold = 0.65 + 0.35 * sin(p.x * 46 + sin(p.y * 1.3) * 0.8 + h.x * 40); float cloth = max(blind, drape);
    float3 fabric = lerp(float3(0.75, 0.68, 0.56), lerp(float3(0.5, 0.2, 0.14), float3(0.25, 0.32, 0.4), h2.x), step(0.6, h2.y)); room = lerp(room, tint * dim * fabric * (blind > 0 ? slat * 0.42 : fold * 0.5), cloth);
    float net = home * (1 - cloth) * step(0.6, frac(h2.x * 11)); room = lerp(room, dot(room, 0.333) * 0.5 + tint * dim * 0.12 * (0.85 + 0.15 * fold), net * 0.6);
    float dirt = _Dirt * smoothstep(0.4, 0.9, Fbm(p.xy * 1.7 + h * 40)); float3 off = home ? 0.006 : 0.03;
    oEmission = room * _Nits * (1 - dirt * 0.4) * lerp(off, 1, on); oBaseColor = _GlassColor.rgb + cloth * fabric * 0.10 + dirt * 0.03; oNormalWS = normalize(NormalWS + (Noise2(p.xy * 0.9 + h * 9) - 0.5) * 0.012 * T); oMetallic = 0; oSmoothness = 0.96 - dirt * 0.25; oOcclusion = VertexColor.r;
}
