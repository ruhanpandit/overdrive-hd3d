#include "Common.hlsl"
// Natural ground: two soils in patches, rock where it is steep. VertexColor.r is occlusion, g is wear by traffic.
float3 Tri(TEXTURE2D_PARAM(t, s), float3 p, float3 k, float f) { return SAMPLE_TEXTURE2D(t, s, p.zy * f).rgb * k.x + SAMPLE_TEXTURE2D(t, s, p.xz * f).rgb * k.y + SAMPLE_TEXTURE2D(t, s, p.xy * f).rgb * k.z; }
void Ground_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float oOcclusion, out float3 oEmission)
{
    float3 P = PositionWS, N = normalize(NormalWS); float2 w = P.xz; float far = smoothstep(40, 260, length(_WorldSpaceCameraPos - P) * (1 - 0.0));
    float2 a = w * _Tiling, a2 = float2(w.y, -w.x) * _Tiling * 0.23 + 0.4; float mixA = lerp(0.35, 0.75, far);
    float4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, a); float3 c = lerp(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, a).rgb, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, a2).rgb, mixA) * _BaseColor.rgb; float3 n = UnpackN(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, a), _NormalScale);
    float2 b = w * _AltTiling, b2 = float2(-w.y, w.x) * _AltTiling * 0.27; float3 c2 = lerp(SAMPLE_TEXTURE2D(_AltMap, sampler_AltMap, b).rgb, SAMPLE_TEXTURE2D(_AltMap, sampler_AltMap, b2).rgb, mixA) * _AltColor.rgb; float3 n2 = UnpackN(SAMPLE_TEXTURE2D(_AltNormal, sampler_AltNormal, b), _NormalScale);
    float patch = Fbm(w * _PatchScale) * 0.75 + Fbm(w * _PatchScale * 7.3 + 9) * 0.25 + (dot(c2, 0.33) - dot(c, 0.33)) * 0.25; float k = smoothstep(0.62 - _AltShare * 0.5, 0.74 - _AltShare * 0.5, patch);
    c = lerp(c, c2, k); n = normalize(lerp(n, n2, k)); float3 nw = ToWorld(n, P, N, w);
    float3 bl = pow(abs(N), 4); bl /= bl.x + bl.y + bl.z; float3 r = lerp(Tri(TEXTURE2D_ARGS(_RockMap, sampler_RockMap), P, bl, _RockTiling), Tri(TEXTURE2D_ARGS(_RockMap, sampler_RockMap), P.yzx, bl.yzx, _RockTiling * 0.21), mixA) * _RockColor.rgb;
    float2 ru = abs(N.x) > abs(N.z) ? P.zy : P.xy; float3 rn = ToWorld(UnpackN(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, ru * _RockTiling), 1.3), P, N, ru);
    float steep = 1 - smoothstep(_SlopeLow, _SlopeHigh, N.y + (Fbm(w * 0.3) - 0.5) * 0.16 + (dot(r, 0.33) - 0.3) * 0.12); c = lerp(c, r, steep); nw = normalize(lerp(nw, rn, steep));
    c *= 0.82 + 0.36 * Fbm(w * 0.018 + 4); c = lerp(c, _TrackColor.rgb, saturate(VertexColor.g < 0.999 ? (1 - VertexColor.g) * _Track * (0.5 + Fbm(w * 1.3) * 0.7) : 0));
    float wet = _OD_Weather.x; c *= lerp(1, 0.5, wet * _Porosity); float hi = smoothstep(_Snowline - 90, _Snowline + 90, P.y + (Fbm(w * 0.011) - 0.5) * 260) * smoothstep(0.62, 0.8, N.y + (Fbm(w * 0.06) - 0.5) * 0.25); c = lerp(c, 0.8, hi); float hz = dot(_HazeColor.rgb, 1) > 0 ? 1 - exp(-length(_WorldSpaceCameraPos - P) / _HazeRange) : 0; c *= 1 - hz; oSmoothness = saturate(lerp(mask.a * _Smoothness, 0.75, wet * 0.8)); oBaseColor = clamp(c, 0.01, 0.9); oNormalWS = nw; oMetallic = 0; oOcclusion = lerp(mask.g, 1, steep * 0.5) * VertexColor.r; oEmission = _HazeColor.rgb * hz;
}
