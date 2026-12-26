#include "Common.hlsl"
// UV0: metres on the body. Vertex colour r: baked occlusion.
void CarPaint_float(float4 UV0, float4 UV1, float4 VertexColor, float3 PositionWS, float3 NormalWS, float3 ViewWS, out float3 oBaseColor, out float3 oNormalWS, out float oMetallic, out float oSmoothness, out float oOcclusion, out float3 oEmission, out float oCoatMask)
{
    float2 p = UV0.xy; float3 N = normalize(NormalWS); float3 V = normalize(ViewWS); float ao = VertexColor.r;
    float px = max(length(ddx(p)), length(ddy(p))); float nv = saturate(dot(N, V));
    // Flake: tiny tilted mirrors, faded out before they alias.
    float2 fc = floor(p * 1400); float2 fh = Hash2(fc) - 0.5; float fade = saturate(1 - px * 700); float spark = step(0.86, Hash1(fc + 3.3)) * fade * _Flakes;
    float3 c = lerp(_BaseColor.rgb, _FlakeColor.rgb, saturate(_Flakes * 0.35 * pow(nv, 2) + spark * 0.6)); float3 n = N; float3 T, B; Frame(PositionWS, N, p, T, B);
    n = normalize(n + (T * fh.x + B * fh.y) * 0.35 * fade * _Flakes);
    float metal = _Metallic, sm = _Smoothness, coat = 1;
    // Carbon weave under lacquer.
    float2 wv = p * 250; float tw = step(0.5, frac((floor(wv.x) + floor(wv.y)) * 0.25)); float strand = tw > 0.5 ? frac(wv.x) - 0.5 : frac(wv.y) - 0.5; float cf = saturate(1 - px * 260);
    c = lerp(c, lerp(0.014, lerp(0.010, 0.032, tw), cf), _Carbon); n = normalize(lerp(n, normalize(N + (tw > 0.5 ? T : B) * strand * 0.9 * cf), _Carbon)); metal = lerp(metal, 0, _Carbon); sm = lerp(sm, 0.55, _Carbon);
    // Very slight orange peel keeps reflections from looking computed.
    float2 op = float2(Noise2(p * 420) - 0.5, Noise2(p * 420 + 9) - 0.5) * 0.010 * saturate(1 - px * 250);
    float low = saturate(1 - (N.y * 0.5 + 0.5)); float dirt = saturate((_Dirt * (0.35 + 1.4 * low) * (0.4 + 1.1 * Fbm(p * 5)) + (1 - ao) * _Dirt * 0.8) * (0.8 + 0.4 * Noise2(p * 60)));
    float scr = SAMPLE_TEXTURE2D(_ScratchMap, sampler_ScratchMap, p * 1.6).r * _Scratches; c = lerp(c, 0.28, saturate(scr) * 0.7); coat *= 1 - saturate(scr); sm = lerp(sm, 0.35, saturate(scr));
    c = lerp(c, _DirtColor.rgb, dirt * 0.85); metal *= 1 - dirt; sm = lerp(sm, 0.25, dirt); coat *= 1 - dirt * 0.9;
    float3 bd = Beads(p, 0.55 * _Drops) * saturate(N.y * 1.5 + 0.55); n = normalize(n + T * (op.x + bd.x * 0.7) + B * (op.y + bd.y * 0.7)); sm = lerp(sm, 0.9, bd.z * 0.6);
    c = lerp(c, c * 0.8, _Drops * 0.5);
    oBaseColor = clamp(c, 0.006, 0.88); oNormalWS = n; oMetallic = metal; oSmoothness = saturate(sm); oOcclusion = ao; oEmission = 0; oCoatMask = saturate(coat);
}
