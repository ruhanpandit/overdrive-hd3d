#include "Common.hlsl"
void CarGlass_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float3 oEmission, out float oAlpha)
{
    float2 p = UV0.xy; float3 N = normalize(NormalWS), T, B; Frame(PositionWS, N, p, T, B); float3 bd = Beads(p, 0.6 * _Drops); float sm = SAMPLE_TEXTURE2D(_SmudgeMap, sampler_SmudgeMap, p * 1.3).r * _Smudges;
    float nv = saturate(dot(N, normalize(ViewWS))); oNormalWS = normalize(N + (T * bd.x + B * bd.y) * 0.9); oBaseColor = lerp(_BaseColor.rgb, 0.16, sm * 0.3 + bd.z * 0.12); oMetallic = 0; oSmoothness = saturate(_Smoothness - sm * 0.18);
    oAlpha = saturate(lerp(_Alpha, 1, pow(1 - nv, 4) * 0.7) + bd.z * 0.18 + sm * 0.06); oEmission = _GlowColor.rgb;
}
