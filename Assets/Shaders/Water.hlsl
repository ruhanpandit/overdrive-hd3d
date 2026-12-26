#include "Common.hlsl"
// Harbour water: crossing trains of small waves over a slow swell.
float2 Slope(float2 p, float t) { float2 s = 0; float a = 1, f = 1; for (int i = 0; i < 5; i++) { float an = i * 1.9 + 0.4; float2 d = float2(cos(an), sin(an)); float ph = dot(p, d) * f + t * (0.8 + i * 0.35) + Noise2(p * f * 0.21 + i * 9) * 5; s += d * cos(ph) * a * f; a *= 0.52; f *= 1.83; } return s; }
void Water_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float oOcclusion, out float3 oEmission)
{
    float2 w = PositionWS.xz; float t = _OD_Weather.z; float dist = length(_WorldSpaceCameraPos - PositionWS); float calm = 0.35 + 0.9 * Fbm(w * 0.012 + t * 0.01);
    float2 s = Slope(w * 0.55, t) * 0.055 * calm; s += (UnpackN(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, w * _Scale + t * 0.012), 1).xy + UnpackN(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, float2(w.y, -w.x) * _Scale * 2.3 - t * 0.017), 1).xy) * 0.10 * calm; s *= _Waves * 2 * saturate(60 / (dist + 20) + 0.25);
    oNormalWS = normalize(float3(-s.x, 1, -s.y)); float foam = _Foam * smoothstep(0.62, 0.8, Fbm(w * 0.8 + t * 0.06) + s.x * 2) * (1 - VertexColor.g); oBaseColor = lerp(_BaseColor.rgb * (0.8 + 0.5 * Fbm(w * 0.03)), 0.55, saturate(foam)); oMetallic = 0; oSmoothness = lerp(lerp(0.955, 0.86, saturate(dist / 500)), 0.3, saturate(foam)); oOcclusion = 1; oEmission = 0;
}
