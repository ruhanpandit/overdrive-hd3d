#include "Common.hlsl"
void Ghost_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oEmission, out float oAlpha)
{
    float f = pow(1 - saturate(abs(dot(normalize(NormalWS), normalize(ViewWS)))), 2); float near = saturate((length(PositionWS - _WorldSpaceCameraPos_Internal.xyz) - 3) / 6); oBaseColor = 0; oEmission = _GlowColor.rgb * (0.25 + f); oAlpha = saturate(0.08 + f * 0.5) * near;
}
