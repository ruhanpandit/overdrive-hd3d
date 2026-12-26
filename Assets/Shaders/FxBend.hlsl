#include "Common.hlsl"
// Bends what is behind it: hot air at the exhaust (_Drops 0) and rain running on the lens (_Drops 1).
void FxBend_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oEmission, out float oAlpha)
{
    float4 c = mul(UNITY_MATRIX_VP, float4(GetCameraRelativePositionWS(PositionWS), 1)); float2 uv = c.xy / c.w * 0.5 + 0.5; uv.y = 1 - uv.y; float2 off = 0; float a = 0, time = _OD_Weather.z;
    if (_Drops > 0)
    {
        float2 p = UV0.xy * float2(16, 9);
        for (int k = 0; k < 3; k++)
        {
            float s = k == 0 ? 0.55 : k == 1 ? 1.1 : 2.1; float2 q = p * s + k * 13.7, i = floor(q), f = frac(q) - 0.5; float2 h = Hash2(i + k * 71); float life = frac(time * (0.05 + 0.09 * h.x) + h.y); float2 seat = (h - 0.5) * 0.6; seat.y -= life * life * 0.25 * _Drops;
            float2 d = f - seat; d.y *= 0.82; float r = lerp(0.05, 0.17, frac(h.x * 9.3)) * step(1 - _Amount * 0.42, frac(h.y * 7.7)) * smoothstep(0, 0.04, life) * smoothstep(1, 0.75, life); float w = saturate(1 - length(d) / max(r, 1e-3)); off += d / max(r, 1e-3) * smoothstep(0, 0.4, w) * step(1e-3, r) * 0.05; a = max(a, smoothstep(0, 0.12, w) * step(1e-3, r));
        }
        off.x *= 0.5625; off = -off;
    }
    else { float2 e = UV0.xy - 0.5; a = saturate(1 - length(e) * 2) * VertexColor.a; off = (float2(Noise2(UV0.xy * 5 + time * 7), Noise2(UV0.xy * 5 - time * 6 + 9)) - 0.5) * 0.02 * a * _Amount; }
    oBaseColor = 0; oEmission = SampleCameraColor(saturate(uv + off), _Drops > 0 ? 1.5 : 0) * GetInverseCurrentExposureMultiplier() * (_Drops > 0 ? 0.92 : 1); oAlpha = a;
}
