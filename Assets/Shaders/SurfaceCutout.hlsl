#include "SurfaceCore.hlsl"
void SurfaceCutout_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float oOcclusion, out float3 oEmission, out float oAlpha, out float oAlphaClipThreshold)
{ SurfaceCore(UV0, VertexColor, PositionWS, NormalWS, oBaseColor, oNormalWS, oMetallic, oSmoothness, oOcclusion, oEmission, oAlpha); oAlphaClipThreshold = _Cutoff; }
