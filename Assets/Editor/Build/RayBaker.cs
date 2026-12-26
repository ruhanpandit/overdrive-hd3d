using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>
    /// Fills light probes by tracing rays against <see cref="BakeProxy"/> with physics jobs. It takes seconds, where Unity's own
    /// baker never got past preprocessing a whole city. Each hit gives the surface's glow plus its bounce of one lamp, picked
    /// at random by strength and shadow tested; later passes add the light the previous pass left near the hit.
    /// Lamps are real time in the race, so their direct light is left out here.
    /// </summary>
    public sealed class RayBaker : AdaptiveProbeVolumes.LightingBaker
    {
        private const int Batch = 4096; private const float Reach = 400, GlowCap = 150;
        private readonly int rays, passes; private readonly float cell;
        private int probes, at, pass; private NativeArray<Vector3> positions;
        private NativeArray<SphericalHarmonicsL2> result, before; private NativeArray<float> bad; private NativeArray<Vector4> occluded;
        private NativeArray<Lamp> lamps; private NativeParallelMultiHashMap<int2, int> lampCells; private NativeParallelHashMap<EntityId, int> surfaceOf; private NativeArray<float3x2> surfaces; private NativeArray<float3> sky; private NativeParallelHashMap<int3, int> near;
        private const int SkySize = 32; private const float LampCell = 40;

        public struct Lamp { public float3 at, dir, power; public float range, cosOut, cosIn; public int sun; }

        public RayBaker(float cell, int rays = 192, int passes = 2) { this.cell = cell; this.rays = rays; this.passes = passes; }

        public override ulong currentStep => (ulong)(pass * probes + at);
        public override ulong stepCount => (ulong)(passes * probes);
        public override NativeArray<SphericalHarmonicsL2> irradiance => result;
        public override NativeArray<float> validity => bad;
        public override NativeArray<Vector4> occlusion => occluded;

        public override void Initialize(bool bakeOcclusion, NativeArray<Vector3> p, NativeArray<uint> masks) => Initialize(bakeOcclusion, p);
        public override void Initialize(bool bakeOcclusion, NativeArray<Vector3> p)
        {
            probes = p.Length; at = pass = 0; positions = new NativeArray<Vector3>(p, Allocator.Persistent); result = new NativeArray<SphericalHarmonicsL2>(probes, Allocator.Persistent); before = new NativeArray<SphericalHarmonicsL2>(probes, Allocator.Persistent); bad = new NativeArray<float>(probes, Allocator.Persistent);
            if (bakeOcclusion) occluded = new NativeArray<Vector4>(probes, Allocator.Persistent);
            near = new NativeParallelHashMap<int3, int>(probes, Allocator.Persistent); for (int i = 0; i < probes; i++) near.TryAdd((int3)math.floor((float3)p[i] / cell), i);
            surfaces = new NativeArray<float3x2>(BakeProxy.Surfaces.Count, Allocator.Persistent); surfaceOf = new NativeParallelHashMap<EntityId, int>(surfaces.Length, Allocator.Persistent);
            for (int i = 0; i < surfaces.Length; i++) { (Collider c, Color a, Color e) = BakeProxy.Surfaces[i]; surfaceOf.TryAdd(c.GetEntityId(), i); surfaces[i] = new float3x2(new float3(a.r, a.g, a.b), math.min(new float3(e.r, e.g, e.b), GlowCap)); }
            GatherLamps(); sky = CaptureSky(); Physics.SyncTransforms();
        }

        private void GatherLamps()
        {
            var list = new List<Lamp>(); foreach (Light l in Object.FindObjectsByType<Light>())
            {
                if (!l.enabled || l.intensity <= 0) continue; Color c = l.color.linear * (l.useColorTemperature ? Mathf.CorrelatedColorTemperatureToRGB(l.colorTemperature) : Color.white); bool sun = l.type == LightType.Directional, spot = l.type == LightType.Spot;
                list.Add(new Lamp { at = l.transform.position, dir = l.transform.forward, power = new float3(c.r, c.g, c.b) * l.intensity, range = sun ? 1e5f : l.range, sun = sun ? 1 : 0, cosOut = spot ? math.cos(math.radians(l.spotAngle * 0.5f)) : -2, cosIn = spot ? math.cos(math.radians(l.innerSpotAngle * 0.5f)) : -1.5f });
            }
            list.Sort((x, y) => y.sun.CompareTo(x.sun)); lamps = new NativeArray<Lamp>(list.ToArray(), Allocator.Persistent); lampCells = new NativeParallelMultiHashMap<int2, int>(math.max(1, list.Count * 64), Allocator.Persistent);
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].sun == 1) continue; int2 a = (int2)math.floor((list[i].at.xz - list[i].range) / LampCell), b = (int2)math.floor((list[i].at.xz + list[i].range) / LampCell); for (int x = a.x; x <= b.x; x++) for (int y = a.y; y <= b.y; y++) lampCells.Add(new int2(x, y), i);
            }
        }

        /// <summary>The sky alone, in nits.</summary>
        private static NativeArray<float3> CaptureSky()
        {
            var o = new NativeArray<float3>(SkySize * SkySize * 6, Allocator.Persistent); RenderTexture rt = HDRenderUtilities.CreateReflectionProbeRenderTarget(SkySize, UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat);
            ProbeSettings s = ProbeSettings.NewDefault(); s.cameraSettings.culling.cullingMask = 0; s.cameraSettings.customRenderingSettings = true; foreach (FrameSettingsField f in new[] { FrameSettingsField.AtmosphericScattering, FrameSettingsField.Volumetrics }) { s.cameraSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f] = true; s.cameraSettings.renderingPathCustomFrameSettings.SetEnabled(f, false); }
            HDRenderUtilities.Render(s, new ProbeCapturePositionSettings(new Vector3(0, 60, 0), Quaternion.identity, Vector3.zero, Quaternion.identity, Matrix4x4.identity), rt);
            for (int f = 0; f < 6; f++) { AsyncGPUReadbackRequest q = AsyncGPUReadback.Request(rt, 0, 0, SkySize, 0, SkySize, f, 1, TextureFormat.RGBAFloat); q.WaitForCompletion(); NativeArray<float4> d = q.GetData<float4>(); for (int i = 0; i < d.Length; i++) o[f * d.Length + i] = d[i].xyz; }
            Object.DestroyImmediate(rt); float mean = 0; foreach (float3 c in o) mean += math.csum(c) / 3; mean /= o.Length; for (int i = 0; i < o.Length; i++) o[i] = math.clamp(o[i], 0, mean * 10); SkyMean = mean; return o;
        }
        public static float SkyMean { get; private set; }

        public override bool Step()
        {
            int n = math.min(Batch, probes - at), count = n * rays; var cast = new NativeArray<RaycastCommand>(count, Allocator.TempJob); var hit = new NativeArray<RaycastHit>(count, Allocator.TempJob); var shade = new NativeArray<float3>(count, Allocator.TempJob); var lit = new NativeArray<float3>(count, Allocator.TempJob); var cast2 = new NativeArray<RaycastCommand>(count, Allocator.TempJob); var hit2 = new NativeArray<RaycastHit>(count, Allocator.TempJob);
            var q = new QueryParameters(1 << BakeProxy.Layer, false, QueryTriggerInteraction.Ignore, true); PhysicsScene world = Physics.defaultPhysicsScene; uint seed = (uint)(pass * 7919 + 1);
            JobHandle j = new Aim { positions = positions, cast = cast, first = at, rays = rays, seed = seed, q = q, world = world }.Schedule(n, 64);
            j = RaycastCommand.ScheduleBatch(cast, hit, 256, 1, j);
            j = new Shade { cast = cast, hit = hit, shade = shade, lit = lit, cast2 = cast2, lamps = lamps, cells = lampCells, surfaceOf = surfaceOf, surfaces = surfaces, sky = sky, near = near, before = before, pass = pass, seed = seed, cell = cell, q = q, world = world }.Schedule(count, 512, j);
            j = RaycastCommand.ScheduleBatch(cast2, hit2, 256, 1, j);
            new Sum { cast = cast, hit = hit, hit2 = hit2, shade = shade, lit = lit, rays = rays, result = result.GetSubArray(at, n), bad = bad.GetSubArray(at, n) }.Schedule(n, 64, j).Complete();
            cast.Dispose(); hit.Dispose(); shade.Dispose(); lit.Dispose(); cast2.Dispose(); hit2.Dispose(); at += n; if (at >= probes) { pass++; at = 0; before.CopyFrom(result); } return true;
        }

        public override void Dispose()
        {
            positions.Dispose(); result.Dispose(); before.Dispose(); bad.Dispose(); if (occluded.IsCreated) occluded.Dispose(); near.Dispose(); surfaces.Dispose(); surfaceOf.Dispose(); lamps.Dispose(); lampCells.Dispose(); sky.Dispose();
        }

        [BurstCompile]
        private struct Aim : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Vector3> positions; [NativeDisableParallelForRestriction] public NativeArray<RaycastCommand> cast; public int first, rays; public uint seed; public QueryParameters q; public PhysicsScene world;
            public void Execute(int i)
            {
                var r = new Unity.Mathematics.Random(math.hash(new uint2((uint)(first + i), seed)) | 1); quaternion turn = r.NextQuaternionRotation(); Vector3 p = positions[first + i];
                for (int k = 0; k < rays; k++) { float z = 1 - (2 * k + 1f) / rays, s = math.sqrt(1 - z * z), a = k * 2.39996323f; cast[i * rays + k] = new RaycastCommand(world, p, math.mul(turn, new float3(s * math.cos(a), s * math.sin(a), z)), q, Reach); }
            }
        }

        [BurstCompile]
        private struct Shade : IJobParallelFor
        {
            [ReadOnly] public NativeArray<RaycastCommand> cast; [ReadOnly] public NativeArray<RaycastHit> hit; public NativeArray<float3> shade, lit; public NativeArray<RaycastCommand> cast2;
            [ReadOnly] public NativeArray<Lamp> lamps; [ReadOnly] public NativeParallelMultiHashMap<int2, int> cells; [ReadOnly] public NativeParallelHashMap<EntityId, int> surfaceOf; [ReadOnly] public NativeArray<float3x2> surfaces; [ReadOnly] public NativeArray<float3> sky; [ReadOnly] public NativeParallelHashMap<int3, int> near; [ReadOnly] public NativeArray<SphericalHarmonicsL2> before;
            public int pass; public uint seed; public float cell; public QueryParameters q; public PhysicsScene world;
            public void Execute(int i)
            {
                RaycastHit h = hit[i]; float3 d = cast[i].direction; cast2[i] = new RaycastCommand(world, new Vector3(0, -9000, 0), Vector3.down, q, 0.01f); lit[i] = 0;
                if (!surfaceOf.TryGetValue(h.colliderEntityId, out int id)) { shade[i] = Sky(d); return; }
                float3 n = h.normal, p = h.point; if (math.dot(n, d) > 0) { shade[i] = 0; return; } // the back of a wall: no light, and it counts against the probe
                float3 albedo = surfaces[id].c0, sum = surfaces[id].c1; p += n * 0.03f;
                if (pass > 0 && near.TryGetValue((int3)math.floor((p + n * cell * 0.5f) / cell), out int b)) sum += albedo * math.max(0, Eval(before[b], n));
                shade[i] = sum; var r = new Unity.Mathematics.Random(math.hash(new uint2((uint)i, seed + math.asuint(p.x))) | 1); float total = 0; int pick = -1; float3 chosen = 0;
                for (int k = 0; k < lamps.Length && lamps[k].sun == 1; k++) Try(lamps[k], k, p, n, ref r, ref total, ref pick, ref chosen);
                if (cells.TryGetFirstValue((int2)math.floor(p.xz / LampCell), out int l, out var it)) do Try(lamps[l], l, p, n, ref r, ref total, ref pick, ref chosen); while (cells.TryGetNextValue(out l, ref it));
                if (pick < 0) return; Lamp c = lamps[pick]; float3 to = c.sun == 1 ? -c.dir : c.at - p; float far = c.sun == 1 ? Reach : math.length(to) - 0.6f; if (far <= 0.05f) return;
                lit[i] = chosen * (total / math.csum(chosen)) * albedo / math.PI; cast2[i] = new RaycastCommand(world, p, math.normalize(to), new QueryParameters(q.layerMask, false, QueryTriggerInteraction.Ignore, false), far);
            }
            private static void Try(in Lamp l, int k, float3 p, float3 n, ref Unity.Mathematics.Random r, ref float total, ref int pick, ref float3 chosen) { float3 e = At(l, p, n); float w = math.csum(e); if (w <= 0) return; total += w; if (r.NextFloat() * total < w) { pick = k; chosen = e; } }
            private static float3 At(in Lamp l, float3 p, float3 n)
            {
                if (l.sun == 1) return l.power * math.max(0, -math.dot(n, l.dir)); float3 to = l.at - p; float d2 = math.lengthsq(to); if (d2 > l.range * l.range) return 0; float3 u = to / math.sqrt(d2); float cone = math.saturate((-math.dot(u, l.dir) - l.cosOut) / math.max(1e-3f, l.cosIn - l.cosOut)), edge = math.saturate(1 - math.pow(d2 / (l.range * l.range), 2));
                return l.power * (math.max(0, math.dot(n, u)) * cone * cone * edge * edge / math.max(d2, 0.25f));
            }
            private float3 Sky(float3 d)
            {
                float3 a = math.abs(d); int f; float2 uv; float m; if (a.x >= a.y && a.x >= a.z) { f = d.x > 0 ? 0 : 1; m = a.x; uv = new float2(d.x > 0 ? -d.z : d.z, -d.y); } else if (a.y >= a.z) { f = d.y > 0 ? 2 : 3; m = a.y; uv = new float2(d.x, d.y > 0 ? d.z : -d.z); } else { f = d.z > 0 ? 4 : 5; m = a.z; uv = new float2(d.z > 0 ? d.x : -d.x, -d.y); }
                int2 t = (int2)math.clamp((uv / m * 0.5f + 0.5f) * SkySize, 0, SkySize - 1); return sky[f * SkySize * SkySize + t.y * SkySize + t.x];
            }
        }

        [BurstCompile]
        private struct Sum : IJobParallelFor
        {
            [ReadOnly] public NativeArray<RaycastCommand> cast; [ReadOnly] public NativeArray<RaycastHit> hit, hit2; [ReadOnly] public NativeArray<float3> shade, lit; public int rays; public NativeArray<SphericalHarmonicsL2> result; public NativeArray<float> bad;
            public void Execute(int i)
            {
                var o = new SphericalHarmonicsL2(); int back = 0; float w = 4 * math.PI / rays; EntityId none = default;
                for (int k = i * rays; k < (i + 1) * rays; k++)
                {
                    float3 d = cast[k].direction; RaycastHit h = hit[k]; if (h.colliderEntityId != none && math.dot((float3)h.normal, d) > 0) back++;
                    Add(ref o, d, (shade[k] + (hit2[k].colliderEntityId == none ? lit[k] : 0)) * w);
                }
                result[i] = o; bad[i] = back / (float)rays;
            }
        }

        /// <summary>Adds radiance times solid angle, stored the way Unity expects: evaluating the result gives irradiance over pi.</summary>
        private static void Add(ref SphericalHarmonicsL2 o, float3 d, float3 l)
        {
            const float K0 = 0.0795774715f, K1 = 0.2387324146f * 2 / 3, K2 = 1.1936620732f / 4, K20 = 0.0994718394f / 4, K22 = 0.2984155183f / 4;
            for (int c = 0; c < 3; c++)
            {
                float v = l[c]; o[c, 0] += v * K0; o[c, 1] += v * K1 * d.y; o[c, 2] += v * K1 * d.z; o[c, 3] += v * K1 * d.x; o[c, 4] += v * K2 * d.x * d.y; o[c, 5] += v * K2 * d.y * d.z; o[c, 6] += v * K20 * (3 * d.z * d.z - 1); o[c, 7] += v * K2 * d.x * d.z; o[c, 8] += v * K22 * (d.x * d.x - d.y * d.y);
            }
        }
        private static float3 Eval(in SphericalHarmonicsL2 s, float3 n)
        {
            float3 r = 0; for (int c = 0; c < 3; c++) r[c] = s[c, 0] - s[c, 6] + s[c, 3] * n.x + s[c, 1] * n.y + s[c, 2] * n.z + s[c, 4] * n.x * n.y + s[c, 5] * n.y * n.z + 3 * s[c, 6] * n.z * n.z + s[c, 7] * n.x * n.z + s[c, 8] * (n.x * n.x - n.y * n.y); return r;
        }
        /// <summary>Largest error against known answers: an even sphere of light gives 1 everywhere; a single direction gives a cosine lobe.</summary>
        public static string SelfTest()
        {
            var even = new SphericalHarmonicsL2(); var half = new SphericalHarmonicsL2(); const int N = 20000; for (int k = 0; k < N; k++) { float z = 1 - (2 * k + 1f) / N, s = math.sqrt(1 - z * z), a = k * 2.39996323f; var d = new float3(s * math.cos(a), z, s * math.sin(a)); Add(ref even, d, 4 * math.PI / N); if (d.y > 0) Add(ref half, d, 4 * math.PI / N); }
            var dirs = new[] { Vector3.up, Vector3.down, Vector3.right }; var c = new Color[3]; half.Evaluate(dirs, c); return $"even {Eval(even, new float3(0.6f, 0.8f, 0)).x:F4} (1), half sky: up {c[0].r:F3} (1), side {c[2].r:F3} (0.5), down {c[1].r:F3} (0)";
        }
    }
}
