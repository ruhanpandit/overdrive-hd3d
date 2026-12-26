#include "Common.hlsl"
// Vertex colour: r occlusion, g extra grime, b variation.
void SurfaceCore(float4 UV0, float4 VertexColor, float3 P, float3 N, out float3 c, out float3 n, out float metal, out float sm, out float ao, out float3 em, out float alpha)
{
    float2 uv = UV0.xy * _Tiling.xy + _Tiling.zw; float3 an = abs(N);
    if (_World > 0.5) uv = (an.y > 0.6 ? P.xz : an.x > an.z ? float2(P.z * sign(N.x), P.y) : float2(-P.x * sign(N.z), P.y)) * _Tiling.xy;
    float4 b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv), m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv);
    float3 nts = UnpackN(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv), _NormalScale);
    float2 mp = an.y > 0.6 ? P.xz : float2(an.x > an.z ? P.z : P.x, P.y);
    c = b.rgb * _BaseColor.rgb; alpha = b.a * _BaseColor.a; metal = m.r * _Metallic; sm = m.a * _Smoothness; ao = lerp(1, m.g * VertexColor.r, _AO);
    float macro = Fbm(mp * 0.21) - 0.5; c *= 1 + macro * _Macro * 2 + (VertexColor.b - 0.5) * _Macro * step(VertexColor.b, 0.999);
    // Grime: in corners, low down, and as runs down vertical faces.
    float runs = an.y < 0.6 ? smoothstep(0.55, 0.85, Noise2(float2(mp.x * 3.1, mp.y * 0.22)) * 0.7 + Noise2(float2(mp.x * 11, mp.y * 0.6)) * 0.3) : 0;
    float g = saturate((1 - VertexColor.r) * 0.8 + smoothstep(0.45, 0.8, Fbm(mp * 0.9)) * 0.7 + (1 - VertexColor.g)) * _Grime + runs * _Leaks;
    c = lerp(c, _GrimeColor.rgb, saturate(g * 0.75)); sm *= 1 - 0.35 * saturate(g); metal *= 1 - 0.6 * saturate(g);
    // Wet: porous things darken, everything gets glossier, most on top.
    float wet = _OD_Weather.x * _WetScale * lerp(0.55, 1, saturate(N.y)) * VertexColor.r;
    c *= lerp(1, 0.55, wet * _Porosity * (1 - metal)); sm = lerp(sm, max(sm, lerp(0.62, 0.86, saturate(N.y + 0.3))), wet * 0.85); nts.xy *= lerp(1, 0.6, wet * saturate(N.y));
    c = clamp(c, 0.008, 0.9); n = ToWorld(nts, P, N, uv); em = _GlowColor.rgb * SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv).rgb; sm = saturate(sm);
}
