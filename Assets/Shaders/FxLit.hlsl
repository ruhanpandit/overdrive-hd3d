#include "Common.hlsl"
// Smoke, spray, rain and rubber. Lit by the street lamps like everything else; fades where it meets a surface.
float FxDepth(float3 positionWS) { float4 c = mul(UNITY_MATRIX_VP, float4(GetCameraRelativePositionWS(positionWS), 1)); float2 uv = c.xy / c.w * 0.5 + 0.5; uv.y = 1 - uv.y; return LinearEyeDepth(LoadCameraDepth(uint2(saturate(uv) * (_ScreenSize.xy - 1))), _ZBufferParams) - c.w; }
void FxLit_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float3 oEmission, out float oAlpha)
{
    float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, UV0.xy); float3 V = normalize(ViewWS); oBaseColor = _BaseColor.rgb * VertexColor.rgb * t.rgb; oMetallic = 0; oSmoothness = _Smoothness;
    oNormalWS = _Round > 0 ? normalize(V * 0.45 + float3(0, 0.75, 0)) : normalize(NormalWS); float soft = _Soft > 0 ? saturate(FxDepth(PositionWS) / _Soft) : 1; float close = _Soft > 0 ? saturate((length(PositionWS - _WorldSpaceCameraPos_Internal.xyz) - 0.8) / 1.6) : 1;
    oAlpha = saturate(t.a * VertexColor.a * _BaseColor.a) * soft * close; oEmission = _GlowColor.rgb * VertexColor.rgb * t.a;
}
