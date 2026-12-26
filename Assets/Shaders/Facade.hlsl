#include "Common.hlsl"
// UV0: xy in texture tiles. UV1: x seed. Vertex colour as in Surface.
void Facade_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float oOcclusion, out float3 oEmission)
{
    float2 uv = UV0.xy; float4 b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv), m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv);
    float3 nts = UnpackN(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv), 1); float3 e = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv).rgb;
    float2 mp = float2(abs(NormalWS.x) > abs(NormalWS.z) ? PositionWS.z : PositionWS.x, PositionWS.y); float3 c = b.rgb * _Tint.rgb;
    float runs = smoothstep(0.5, 0.85, Noise2(float2(mp.x * 1.7, mp.y * 0.12)) * 0.7 + Noise2(float2(mp.x * 7, mp.y * 0.4)) * 0.3); float g = saturate(runs * _Leaks + smoothstep(0.4, 0.8, Fbm(mp * 0.3)) * _Grime + smoothstep(5, 0, mp.y) * 0.3);
    float glass = saturate((m.a - 0.6) * 4); c = lerp(c, 0.035, g * 0.6 * (1 - glass)); c *= lerp(1, 0.62, _OD_Weather.x * (1 - glass) * 0.7);
    // Which windows are lit, how brightly and how warm: one roll per window, with whole floors dark or busy.
    float2 cell = floor(uv * _Cells.xy) + UV1.x * 37; float r = Hash1(cell), floor_ = Hash1(float2(cell.y, UV1.x * 91)); float on = step(1 - _LitShare * (0.4 + 1.2 * floor_), r); float2 h = Hash2(cell + 5.5);
    float lum = max(e.r, max(e.g, e.b)); float3 hue = lerp(float3(1, 0.62, 0.30), float3(0.78, 0.9, 1), step(0.72, h.x)); hue = lerp(hue, float3(1, 0.80, 0.56), step(h.x, 0.3));
    oEmission = lerp(hue * lum, e, 0.7) * lerp(0.03, 1, on) * _WindowNits * (0.25 + 1.5 * h.y * h.y);
    oBaseColor = clamp(c, 0.01, 0.85); oNormalWS = ToWorld(nts, PositionWS, NormalWS, uv); oMetallic = m.r; oSmoothness = saturate(lerp(m.a, max(m.a, 0.6), _OD_Weather.x * 0.6) * (1 - g * 0.25)); oOcclusion = m.g * VertexColor.r;
}
