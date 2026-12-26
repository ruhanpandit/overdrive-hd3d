#include "Common.hlsl"
// The top of a layer of cloud: bright, with no hard shading and soft relief.
void Cloud_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float oOcclusion, out float3 oEmission)
{
    float2 w = PositionWS.xz + _OD_Weather.z * 0.6; float e = 6; float a = Fbm(w * 0.021), b = Fbm((w + float2(e, 0)) * 0.021), c = Fbm((w + float2(0, e)) * 0.021);
    oNormalWS = normalize(NormalWS * 0.55 + float3(0, 0.45, 0) + float3(a - b, 0, a - c) * 1.6); oBaseColor = _BaseColor.rgb * lerp(0.86, 1, saturate(a * 1.3)); oMetallic = 0; oSmoothness = 0; oOcclusion = lerp(0.8, 1, saturate((PositionWS.y + 58) / 34)); oEmission = 0;
}
