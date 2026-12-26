#include "Common.hlsl"
// UV0: x metres right of the centre, y metres along. UV1: x half width, y racing line offset, z bank of rubber (braking), w kerb or shoulder mask.
void Road_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS,
    out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float oOcclusion, out float3 oEmission)
{
    float d = UV0.x, u = UV0.y, hw = UV1.x; float2 w = PositionWS.xz;
    // Two scales of the same photo hide the repeat.
    float2 uvA = w * _Tiling, uvB = float2(w.y, -w.x) * _Tiling * 0.37 + 0.31;
    float mixAB = smoothstep(0.35, 0.65, Fbm(w * 0.11));
    float4 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvA), a2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvB);
    float4 na = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvA); float4 ma = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uvA);
    float3 base = lerp(a.rgb, a2.rgb, mixAB * 0.6);
    float2 uvW = w * _WornTiling; float crack = smoothstep(0.62 - _Wear * 0.3, 0.72 - _Wear * 0.2, Fbm(w * 0.045 + 11.3));
    float4 wb = SAMPLE_TEXTURE2D(_WornBase, sampler_WornBase, uvW), wm = SAMPLE_TEXTURE2D(_WornMask, sampler_WornMask, uvW), wn = SAMPLE_TEXTURE2D(_WornNormal, sampler_WornNormal, uvW);
    base = lerp(base, wb.rgb, crack);
    float3 nts = normalize(lerp(UnpackN(na, _NormalScale), UnpackN(wn, _NormalScale * 1.2), crack));
    float ao = lerp(ma.g, wm.g, crack), sm = lerp(ma.a, wm.a, crack);
    base *= _BaseTint.rgb;

    // Repair patches with sealed seams, laid along the road.
    float2 cell = float2(floor(d / 3.1), floor(u / 14)); float2 h = Hash2(cell + 3); float2 f = float2(frac(d / 3.1) * 3.1, frac(u / 14) * 14);
    float2 size = float2(1.2 + h.x * 1.8, 2 + h.y * 9); float patch = step(0.80, Hash1(cell + 9.7)); float2 e = min(f - 0.04, size - f); float in_ = min(e.x, e.y);
    float body = patch * step(0, in_), seam = patch * smoothstep(0.05, 0.02, abs(in_ + (Noise2(w * 3) - 0.5) * 0.04));
    base *= lerp(1, 0.68 + 0.25 * h.y, body); base = lerp(base, 0.018, seam * 0.85); sm = lerp(sm, 0.5, seam);

    // Rubber on the driven line, and oil spots.
    float line_ = exp(-pow((d - UV1.y) / 2.2, 2)); float streak = 0.55 + 0.45 * Noise2(float2(d * 5, u * 0.05)); float rubber = saturate(line_ * streak * (_Rubber + UV1.z)); base *= lerp(1, 0.5, rubber); sm = lerp(sm, 0.42, rubber * 0.6);
    base *= lerp(1, 0.6, smoothstep(0.74, 0.95, Noise2(w * 0.9 + 40)) * saturate(0.25 + _Wear * 0.7));

    // Paint. Width in metres, worn away by the photo mask and by tyres.
    float px = fwidth(d); float edge = smoothstep(0.075 + px, 0.075 - px, abs(abs(d) - (hw - _EdgeInset)));
    float lane = 0; float lw = 2 * (hw - _EdgeInset) / max(_Lanes, 1); float q = (d + hw - _EdgeInset) / lw; float near_ = abs(frac(q + 0.5) - 0.5) * lw; float inner = step(0.5, q) * step(q, _Lanes - 0.5);
    lane = smoothstep(0.06 + px, 0.06 - px, near_) * inner * step(frac(u / 9), 0.34);
    // Start line, and a painted slot for each place on the grid: rows 9 m apart, 8 m back, 3 m either side.
    float back = _Length - u; float start = step(back, 0.0) + step(u, 0.5); start = max(start, step(u, 1.4) * step(0.7, u) * step(0.5, frac(d * 0.5)) + step(u, 2.1) * step(1.4, u) * step(frac(d * 0.5), 0.5));
    float row = floor((back - 5.2) / 9); float rb = back - 5.2 - row * 9; float sd = (frac(row * 0.5) < 0.25 ? 1 : -1) * 3; float gx = abs(d - sd);
    float slot = step(0, row) * step(row, 7) * max(step(rb, 0.14) * step(gx, 1.5), step(rb, 1.2) * step(abs(gx - 1.43), 0.07));
    lane = max(lane * step(2.2, u) * step(75, back + 0.0) , max(start, slot));
    if (_Crossings > 0) { float near2 = abs(u - round(u / _Crossings) * _Crossings) ; float zebra = step(near2, 1.6) * step(frac(d / 1.1), 0.5) * step(abs(d), hw - 1); float stop_ = step(abs(near2 - 3.1), 0.16) * step(abs(d), hw - 1); lane = u > 60 && back > 60 ? max(lane * step(3.4, near2), max(zebra, stop_)) : lane; }
    float worn = SAMPLE_TEXTURE2D(_LineMap, sampler_LineMap, w * 0.45).r; worn = saturate(0.5 + worn * 0.9 - _Wear * 0.75 * smoothstep(0.3, 0.75, Fbm(w * 0.35)) - rubber * 0.35 - 0.35 * smoothstep(0.6, 0.8, Noise2(w * 7)));
    float paint = saturate(max(edge, lane) * worn) * _Lines; base = lerp(base, _LineColor.rgb * (0.7 + 0.3 * a.r / 0.2 * 0.2), paint * 0.95); sm = lerp(sm, 0.48, paint); nts.xy *= 1 - paint * 0.6;

    // Dirt gathers at the edges.
    float side = smoothstep(1.6, 0.0, hw - abs(d)) * (0.4 + 0.6 * Fbm(w * 0.8)); base = lerp(base, _DustColor.rgb * 0.5, saturate(side * 0.35 + _Dust * smoothstep(0.35, 0.8, Fbm(w * 0.25) + side * 0.5)));

    // Loose ground creeps over the outer metres.
    if (_Shoulder > 0)
    {
        float in2 = hw - abs(d); float n1 = Fbm(float2(u * 0.09, sign(d) * 7)) - 0.5, n2 = Fbm(w * 0.55) - 0.5; float lim = _Shoulder * (1 + n1 * 1.1) + n2 * 1.5; float2 us = w * _ShoulderTiling; float4 sb = SAMPLE_TEXTURE2D(_ShoulderMap, sampler_ShoulderMap, us); float4 s2 = SAMPLE_TEXTURE2D(_ShoulderMap, sampler_ShoulderMap, float2(w.y, -w.x) * _ShoulderTiling * 0.41);
        float3 sc = lerp(sb.rgb, s2.rgb, 0.4) * _ShoulderTint.rgb; float hgt = dot(sb.rgb, 0.33); float k = smoothstep(-0.35, 0.35, lim - in2 + (hgt - 0.3) * 1.2); float veil = saturate(smoothstep(2.6, 0, in2 - lim) * (0.25 + 0.5 * Fbm(w * 1.7 + 3)) + _Dust * smoothstep(0.5, 0.85, Fbm(float2(d * 0.5, u * 0.06)) + 0.15 * n2));
        // Two ruts where cars have cut the corner.
        base = lerp(base, sc, saturate(k + veil * 0.7)); sm = lerp(sm, 0.16, saturate(k + veil * 0.6)); nts = normalize(lerp(nts, UnpackN(SAMPLE_TEXTURE2D(_ShoulderNormal, sampler_ShoulderNormal, us), 1.2), k)); paint *= 1 - k; crack *= 1 - k;
    }

    sm *= lerp(0.6, 1, _OD_Weather.x); // dry stone is duller than the photo's mask says

    // Water. A thin film everywhere, puddles where the ground dips and along the gutters.
    float wet = _OD_Weather.x; float height = a.r; float dip = Fbm(w * 0.075 + 5.1) * 0.75 + Fbm(w * 0.5) * 0.25 + smoothstep(2.2, 0.2, hw - abs(d)) * 0.13 - crack * -0.05;
    float puddle = smoothstep(0.70 - _Puddles * 0.24, 0.78 - _Puddles * 0.2, dip + (0.5 - ma.b) * 0.05) * wet; puddle *= 1 - rubber * 0.35;
    float film = wet * saturate(0.55 + 0.45 * Fbm(w * 0.6));
    base *= lerp(1, lerp(0.42, 0.72, paint), film * 0.85); base = lerp(base, base * 0.7, puddle);
    sm = lerp(sm, 0.86, film * 0.9); sm = lerp(sm, 0.965, puddle);
    nts.xy *= lerp(1, 0.45, film); nts.xy *= 1 - puddle; nts.xy += Ripples(w, _OD_Weather.z) * 0.10 * _OD_Weather.y * saturate(puddle + film * 0.15) * saturate(1.5 - px * 60);
    nts = normalize(float3(nts.xy, max(nts.z, 0.05)));

    oBaseColor = clamp(base, 0.012, 0.85); oNormalWS = ToWorld(nts, PositionWS, NormalWS, w); oMetallic = 0; oSmoothness = saturate(sm); oOcclusion = lerp(ao, 1, puddle) * VertexColor.r; oEmission = 0;
}
