#include "SurfaceCore.hlsl"
void Surface_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float oOcclusion, out float3 oEmission)
{ float a; SurfaceCore(UV0, VertexColor, PositionWS, NormalWS, oBaseColor, oNormalWS, oMetallic, oSmoothness, oOcclusion, oEmission, a); }
