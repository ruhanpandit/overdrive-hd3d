#include "Common.hlsl"
// Sparks: a hot streak, white in the middle.
void FxGlow_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oEmission, out float oAlpha)
{
    float2 p = abs(UV0.xy - 0.5) * 2; float core = saturate(1 - p.y) * saturate(1.2 - p.x); oBaseColor = 0; oEmission = _GlowColor.rgb * VertexColor.rgb * (0.3 + core * core * 2); oAlpha = saturate(core * 2) * VertexColor.a;
}
