using System;
using System.Collections.Generic;
using Overdrive.Game;
using Overdrive.Sim;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Random = System.Random;

namespace Overdrive.EditorTools
{
    /// <summary>Everything a track scene shares. A theme fills in the place around the road.</summary>
    public sealed class TrackScene
    {
        public readonly TrackDef Def; public readonly Track T; public readonly Random Rnd; public readonly double[] Line;
        public readonly GameObject Root; public readonly string Dir; public readonly VolumeProfile Profile;
        public readonly List<Light> Lamps = new List<Light>();
        private readonly Dictionary<string, Transform> groups = new Dictionary<string, Transform>();

        public TrackScene(string id)
        {
            Def = id == "garage" ? null : Tracks.ById(id); Rnd = new Random(id.Length * 977 + id[0]); if (Def != null) { T = new Track(Def.Points); Line = T.RacingLine(); }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Dir = $"{Mats.Root}/{id}"; Mats.Folder(Dir); Mats.Folder("Assets/Scenes/Tracks");
            Root = new GameObject("Track"); var info = Root.AddComponent<TrackInfo>(); info.id = id;
            string p = $"{Dir}/Volume.asset"; AssetDatabase.DeleteAsset(p); Profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(Profile, p);
            var v = Group("Volume").gameObject.AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = Profile;
        }
        public TrackInfo Info => Root.GetComponent<TrackInfo>();
        public Transform Group(string n)
        {
            if (!groups.TryGetValue(n, out Transform t)) { t = new GameObject(n).transform; t.SetParent(Root.transform, false); groups[n] = t; }
            return t;
        }
        public C Effect<C>() where C : VolumeComponent
        {
            if (Profile.TryGet(out C c)) return c;
            c = Profile.Add<C>(true); c.name = typeof(C).Name; c.SetAllOverridesTo(false); AssetDatabase.AddObjectToAsset(c, Profile); return c;
        }

        // ------------------------------------------------ places

        public float R(float a, float b) => a + (b - a) * (float)Rnd.NextDouble();
        public bool Chance(double p) => Rnd.NextDouble() < p;
        public X Pick<X>(params X[] a) => a[Rnd.Next(a.Length)];

        /// <summary>Position, forward and right at u metres round the lap, d to the right.</summary>
        public Vector3 At(double u, double d, out Vector3 fwd, out Vector3 right, out float hw)
        {
            T.At(u / T.Ds, out Sample s); fwd = SimSpace.Tangent(s); right = SimSpace.Right(s); hw = (float)SimSpace.Half(s); return SimSpace.Beside(s, d);
        }
        public Vector3 At(double u, double d) => At(u, d, out _, out _, out _);

        /// <summary>Clear ground between a point and the nearest edge of the road, and the road's height there.</summary>
        public float Clear(Vector3 p, out float height)
        {
            double best = 1e9, h = 0; Sample[] s = T.Samples;
            for (int i = 0; i < s.Length; i += 2) { double dx = -s[i].X - p.x, dz = s[i].Z - p.z, d = Math.Sqrt(dx * dx + dz * dz) - SimSpace.Half(s[i]); if (d < best) { best = d; h = s[i].Y; } }
            height = (float)h; return (float)best;
        }
        public float Clear(Vector3 p) => Clear(p, out _);

        public GameObject Put(GameObject prefab, string group, Vector3 at, Quaternion q, float scale = 1)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, Group(group)); g.transform.SetPositionAndRotation(at, q); if (scale != 1) g.transform.localScale = Vector3.one * scale; return g;
        }
        private MeshStore store;
        /// <summary>All of a track's meshes go in one asset, which is far quicker than a file each.</summary>
        private Mesh Store(Mesh m)
        {
            if (!store) { string p = $"{Dir}/Meshes.asset"; AssetDatabase.DeleteAsset(p); store = ScriptableObject.CreateInstance<MeshStore>(); AssetDatabase.CreateAsset(store, p); }
            AssetDatabase.AddObjectToAsset(m, store); return m;
        }
        private readonly Dictionary<(Material, int, int, string), MeshKit> bins = new Dictionary<(Material, int, int, string), MeshKit>();
        /// <summary>A shared mesh for loose pieces of one material in one 90 m square, in world space.</summary>
        public MeshKit Bin(Material m, Vector3 at, string group = "Buildings")
        {
            var key = (m, Mathf.FloorToInt(at.x / 90), Mathf.FloorToInt(at.z / 90), group); if (!bins.TryGetValue(key, out MeshKit k)) bins[key] = k = new MeshKit(); return k;
        }
        public GameObject Static(string name, string group, MeshKit k, Material m, bool shadows = true, float cull = 0)
        {
            if (k.I.Count == 0) return null;
            Mesh mesh = Store(k.Build(name)); var g = new GameObject(name); g.transform.SetParent(Group(group), false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveGI = ReceiveGI.LightProbes;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            if (cull > 0) { var l = g.AddComponent<LODGroup>(); l.SetLODs(new[] { new LOD(cull, new Renderer[] { r }) }); l.RecalculateBounds(); }
            return g;
        }

        // ------------------------------------------------ road

        public void Road(Material m)
        {
            const int chunk = 48; int n = T.N; m.SetFloat("_Length", (float)T.Length);
            for (int c = 0; c * chunk < n; c++)
            {
                var k = new MeshKit(); const int cols = 12; int count = Math.Min(chunk, n - c * chunk);
                for (int i = 0; i <= count; i++)
                {
                    int at = c * chunk + i; Sample s = T.Samples[at % n]; float u = (float)(at * T.Ds); Vector3 right = SimSpace.Right(s), up = new Vector3((float)(s.Tx * s.Grade), 1, (float)(-s.Tz * s.Grade)).normalized;
                    // Heavy braking lays rubber: where the road ahead bends more than here.
                    double ahead = 0; for (int q = 4; q < 34; q += 3) ahead = Math.Max(ahead, Math.Abs(T.Samples[(at + q) % n].K)); float brake = Mathf.Clamp01((float)((ahead - Math.Abs(s.K)) * 45));
                    for (int j = 0; j <= cols; j++) { double d = SimSpace.Half(s) * (2.0 * j / cols - 1); k.V(SimSpace.Beside(s, d), up, new Vector2((float)d, u), 1, new Vector4((float)SimSpace.Half(s), (float)Line[at % n], brake * 0.6f, 0)); }
                }
                for (int i = 0; i < count; i++) for (int j = 0; j < cols; j++) { int o = i * (cols + 1) + j; k.Q(o, o + cols + 1, o + cols + 2, o + 1); }
                Static($"Road_{c}", "Road", k, m, false);
            }
        }

        /// <summary>A strip along the road. profile: (metres out from the road edge, height), from the road outwards. Both sides unless one is given.</summary>
        public void Strip(string name, Material m, Vector2[] profile, int side = 0, bool shadows = true, Func<int, bool> where = null, float jointEvery = 0)
        {
            const int chunk = 64; int n = T.N;
            foreach (int sd in side == 0 ? new[] { -1, 1 } : new[] { side })
                for (int c = 0; c * chunk < n; c++)
                {
                    var k = new MeshKit(); int count = Math.Min(chunk, n - c * chunk);
                    for (int i = 0; i < count; i++)
                    {
                        int at = c * chunk + i; if (where != null && !where(at % n)) continue;
                        Sample a = T.Samples[at % n], b = T.Samples[(at + 1) % n]; float u0 = (float)(at * T.Ds), u1 = (float)((at + 1) * T.Ds), len = 0;
                        for (int j = 0; j + 1 < profile.Length; j++)
                        {
                            Vector2 p = profile[j], q = profile[j + 1]; Vector3 A = SimSpace.Beside(a, sd * (SimSpace.Half(a) + p.x)) + Vector3.up * p.y, A2 = SimSpace.Beside(a, sd * (SimSpace.Half(a) + q.x)) + Vector3.up * q.y;
                            Vector3 B = SimSpace.Beside(b, sd * (SimSpace.Half(b) + p.x)) + Vector3.up * p.y, B2 = SimSpace.Beside(b, sd * (SimSpace.Half(b) + q.x)) + Vector3.up * q.y; Vector2 e = (q - p).normalized; Vector3 na = SimSpace.Right(a) * sd * -e.y + Vector3.up * e.x, nb = SimSpace.Right(b) * sd * -e.y + Vector3.up * e.x;
                            float l2 = len + (q - p).magnitude, ao0 = p.y < 0.05f && p.x > 0 ? 0.8f : 1; int o = k.V(A, na, new Vector2(u0, len), ao0); k.V(A2, na, new Vector2(u0, l2)); k.V(B2, nb, new Vector2(u1, l2)); k.V(B, nb, new Vector2(u1, len), ao0); k.Q(o, o + 1, o + 2, o + 3); len = l2;
                        }
                    }
                    Static($"{name}_{(sd < 0 ? "L" : "R")}{c}", name, k, m, shadows);
                }
        }

        /// <summary>Instances of a piece along the edge, end to end.</summary>
        public void Along(string group, Func<int, GameObject> piece, float step, float d, int side, float turn, Func<double, bool> where = null, float y = 0)
        {
            int i = 0; for (double u = 0; u < T.Length - step * 0.5; u += step, i++)
            {
                if (where != null && !where(u)) continue; Vector3 a = At(u, 0, out _, out Vector3 r0, out float w0), b = At(u + step, 0, out _, out Vector3 r1, out float w1);
                a += r0 * side * (w0 + d); b += r1 * side * (w1 + d); GameObject g = piece(i); if (g == null) continue; Vector3 f = b - a; f = f.sqrMagnitude < 1e-6f ? r0 : f;
                Put(g, group, (a + b) / 2 + Vector3.up * y, Quaternion.LookRotation(f) * Quaternion.Euler(0, turn, 0));
            }
        }

        // ------------------------------------------------ ground

        /// <summary>Ground around the track: it follows the road nearby and does what the theme says further off.</summary>
        public void Ground(Material m, float margin, float cell, Func<float, float, float, float, float> shape, float under = 0.12f)
        {
            Shape = shape; Under = under; float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (Sample s in T.Samples) { x0 = Mathf.Min(x0, (float)-s.X); x1 = Mathf.Max(x1, (float)-s.X); z0 = Mathf.Min(z0, (float)s.Z); z1 = Mathf.Max(z1, (float)s.Z); }
            x0 -= margin; z0 -= margin; x1 += margin; z1 += margin; int nx = Mathf.CeilToInt((x1 - x0) / cell), nz = Mathf.CeilToInt((z1 - z0) / cell); var h = new float[nx + 3, nz + 3];
            for (int i = -1; i <= nx + 1; i++) for (int j = -1; j <= nz + 1; j++) h[i + 1, j + 1] = Height(x0 + i * cell, z0 + j * cell, shape, under);
            const int block = 24;
            for (int bi = 0; bi < nx; bi += block) for (int bj = 0; bj < nz; bj += block)
                {
                    var k = new MeshKit(); int ci = Mathf.Min(block, nx - bi), cj = Mathf.Min(block, nz - bj);
                    for (int i = 0; i <= ci; i++) for (int j = 0; j <= cj; j++)
                        {
                            int a = bi + i + 1, b = bj + j + 1; var p = new Vector3(x0 + (bi + i) * cell, h[a, b], z0 + (bj + j) * cell);
                            k.V(p, new Vector3(h[a - 1, b] - h[a + 1, b], 2 * cell, h[a, b - 1] - h[a, b + 1]).normalized, new Vector2(p.x, p.z));
                        }
                    for (int i = 0; i < ci; i++) for (int j = 0; j < cj; j++) { int o = i * (cj + 1) + j; k.Q(o, o + 1, o + cj + 2, o + cj + 1); }
                    Static($"Ground_{bi / block}_{bj / block}", "Ground", k, m, false);
                }
        }
        public Func<float, float, float, float, float> Shape; public float Under = 0.12f;
        public float Height(Vector3 p) => Height(p.x, p.z, Shape, Under);
        public Vector3 Slope(Vector3 p) { const float e = 1.5f; return new Vector3(Height(p - Vector3.right * e) - Height(p + Vector3.right * e), 2 * e, Height(p - Vector3.forward * e) - Height(p + Vector3.forward * e)).normalized; }
        /// <summary>Height of the ground. shape gets x, z, clearance from the road and the road's height.</summary>
        public float Height(float x, float z, Func<float, float, float, float, float> shape, float under = 0.12f)
        {
            double sum = 0, w = 0, best = 1e9, by = 0; Sample[] s = T.Samples;
            for (int i = 0; i < s.Length; i += 3) { double dx = -s[i].X - x, dz = s[i].Z - z, q = dx * dx + dz * dz, d = Math.Sqrt(q) - SimSpace.Half(s[i]); if (d < best) { best = d; by = s[i].Y; } double k = 1 / (q * q + 1); sum += k * s[i].Y; w += k; }
            float road = (float)(sum / w), near = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(2, 26, (float)best)); float baseY = Mathf.Lerp(road, (float)by, near) - under - (best < 1 ? 0.25f : 0);
            return best < 3 ? baseY : Mathf.Lerp(shape(x, z, (float)best, baseY), baseY, near);
        }

        // ------------------------------------------------ light

        public Light Spot(string group, Vector3 at, Vector3 dir, float lumens, float kelvin, float angle, float range, bool shadows = false, float inner = 40, float volumetric = 1)
        {
            var g = new GameObject("Spot"); g.transform.SetParent(Group(group), false); g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir, Mathf.Abs(dir.normalized.y) > 0.99f ? Vector3.forward : Vector3.up)); return Setup(g, LightType.Spot, lumens, kelvin, angle, range, shadows, inner, volumetric);
        }
        public Light Point(string group, Vector3 at, float lumens, float kelvin, float range, Color? tint = null, float volumetric = 0.5f)
        {
            var g = new GameObject("Point"); g.transform.SetParent(Group(group), false); g.transform.position = at; Light l = Setup(g, LightType.Point, lumens, kelvin, 0, range, false, 0, volumetric); if (tint != null) { l.useColorTemperature = false; l.color = tint.Value; } return l;
        }
        private static Light Setup(GameObject g, LightType type, float lumens, float kelvin, float angle, float range, bool shadows, float inner, float volumetric)
        {
            HDAdditionalLightData h = g.AddHDLight(type); Light l = g.GetComponent<Light>(); l.lightUnit = LightUnit.Candela; l.spotAngle = angle; h.innerSpotPercent = inner; l.innerSpotAngle = angle * inner / 100;
            l.intensity = type == LightType.Spot ? lumens / (2 * Mathf.PI * (1 - Mathf.Cos(angle * 0.5f * Mathf.Deg2Rad))) : lumens / (4 * Mathf.PI);
            l.useColorTemperature = true; l.colorTemperature = kelvin; l.color = Color.white; l.range = range; l.lightmapBakeType = LightmapBakeType.Mixed; h.affectsVolumetric = volumetric > 0; h.volumetricDimmer = volumetric; h.fadeDistance = 260; h.volumetricFadeDistance = 140; l.shapeRadius = 0.1f;
            h.EnableShadows(shadows);
            if (shadows) { h.shadowUpdateMode = ShadowUpdateMode.OnEnable; h.alwaysDrawDynamicShadows = true; h.SetShadowResolutionOverride(true); h.SetShadowResolution(512); h.shadowFadeDistance = 80; }
            return l;
        }

        /// <summary>Reflection probes down the road. ReflectionBake fills them. Boxes are lined up with the road.</summary>
        public void Reflections(float every, float width, float height, int skip = 0)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt((float)T.Length / every), 6, 30); /* the atlas holds 32 */ float step = (float)T.Length / n;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = At(i * step, 0, out Vector3 f, out _, out float hw); var g = new GameObject("Probe " + i); g.transform.SetParent(Group("Reflections"), false); g.transform.SetPositionAndRotation(p + Vector3.up * 2.2f, Quaternion.LookRotation(f));
                var r = g.AddComponent<ReflectionProbe>(); var h = g.GetComponent<HDAdditionalReflectionData>() ?? g.AddComponent<HDAdditionalReflectionData>();
                h.mode = ProbeSettings.Mode.Custom; ref ProbeSettings s = ref h.settingsRaw; s.influence.shape = InfluenceShape.Box; s.influence.boxSize = new Vector3(2 * hw + width, height, step * 1.7f);
                s.influence.boxBlendDistancePositive = s.influence.boxBlendDistanceNegative = new Vector3(3, 6, step * 0.42f); s.proxySettings.useInfluenceVolumeAsProxyVolume = true; s.cameraSettings.culling.useOcclusionCulling = false; s.cameraSettings.volumes.layerMask = ~0; s.cameraSettings.frustum.farClipPlaneRaw = 4000;
                g.transform.position = p + Vector3.up * (height / 2 - 0.6f); s.proxySettings.capturePositionProxySpace = new Vector3(0, 2.4f - height / 2, 0);
            }
        }

        public void Probes(float minSpacing, float maxSpacing, float height)
        {
            // One box per stretch of road: probes are only worth having where cars and cameras go.
            int n = Mathf.CeilToInt((float)T.Length / 60); float step = (float)T.Length / n;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = At((i + 0.5) * step, 0, out Vector3 f, out _, out float hw); var g = new GameObject("Probe Volume " + i); g.transform.SetParent(Group("Reflections"), false); g.transform.SetPositionAndRotation(p + Vector3.up * (height / 2 - 2), Quaternion.LookRotation(new Vector3(f.x, 0, f.z)));
                var v = g.AddComponent<ProbeVolume>(); v.mode = ProbeVolume.Mode.Local; v.size = new Vector3(2 * hw + 24, height, step + 14); v.overridesSubdivLevels = false; v.fillEmptySpaces = false;
            }
        }

        /// <summary>The look of the camera, the same for all tracks. Exposure is what a photographer would set, with a little freedom.</summary>
        public void Camera(float ev, float evRange, float temperature = 0, float contrast = 0, float saturation = 0)
        {
            Info.exposure = ev; var e = Effect<Exposure>(); e.mode.Override(ExposureMode.Automatic); e.meteringMode.Override(MeteringMode.CenterWeighted); e.limitMin.Override(ev - evRange); e.limitMax.Override(ev + evRange); e.compensation.Override(-0.3f); e.adaptationSpeedDarkToLight.Override(1.6f); e.adaptationSpeedLightToDark.Override(1.0f);
            var t = Effect<Tonemapping>(); t.mode.Override(TonemappingMode.ACES); var b = Effect<Bloom>(); b.intensity.Override(0.14f); b.scatter.Override(0.68f); b.threshold.Override(0);
            var c = Effect<ColorAdjustments>(); c.contrast.Override(contrast); c.saturation.Override(saturation); var w = Effect<WhiteBalance>(); w.temperature.Override(temperature);
            var v = Effect<Vignette>(); v.intensity.Override(0.2f); v.smoothness.Override(0.45f); var g = Effect<FilmGrain>(); g.type.Override(FilmGrainLookup.Thin2); g.intensity.Override(0.16f); g.response.Override(0.8f);
            var ca = Effect<ChromaticAberration>(); ca.intensity.Override(0.035f); var mb = Effect<MotionBlur>(); mb.quality.Override(1); mb.intensity.Override(0.55f); mb.maximumVelocity.Override(180); mb.cameraMotionBlur.Override(true);
            var ao = Effect<ScreenSpaceAmbientOcclusion>(); ao.quality.Override(1); ao.intensity.Override(1.1f); ao.radius.Override(2.2f); ao.directLightingStrength.Override(0.15f);
            var cs = Effect<ContactShadows>(); cs.enable.Override(true); cs.length.Override(0.12f); cs.maxDistance.Override(60); cs.fadeDistance.Override(15); cs.quality.Override(1);
            var ssr = Effect<ScreenSpaceReflection>(); ssr.enabled.Override(true); ssr.quality.Override(1); foreach ((string f, float x) in new[] { ("m_MinSmoothness", 0.5f), ("m_SmoothnessFadeStart", 0.62f) }) ((FloatParameter)typeof(ScreenSpaceReflection).GetField(f, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(ssr)).Override(x);  ssr.reflectSky.Override(false);
            Effect<IndirectLightingController>();
        }
        public Fog Fog(float meanFreePath, float baseHeight, float top, Color albedo, float anisotropy = 0.55f, float depth = 110)
        {
            var f = Effect<Fog>(); f.enabled.Override(true); f.meanFreePath.Override(meanFreePath); f.baseHeight.Override(baseHeight); f.maximumHeight.Override(top); f.albedo.Override(albedo); f.enableVolumetricFog.Override(true); f.anisotropy.Override(anisotropy); f.depthExtent.Override(depth); Cheap(f); f.maxFogDistance.Override(4000); f.denoisingMode.Override(FogDenoisingMode.Reprojection); return f;
        }
        /// <summary>The preset levels use hundreds of depth slices (6 ms). 64 slices of 8 pixel cells look the same and take 0.2 ms.</summary>
        public static void Cheap(Fog f)
        {
            f.quality.levelAndOverride = (1, true); f.quality.overrideState = true; var mode = (VolumeParameter)typeof(Fog).GetField("m_FogControlMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(f);
            mode.overrideState = true; f.fogControlMode = FogControl.Manual; f.screenResolutionPercentage.Override(12.5f); f.volumeSliceCount.Override(64); EditorUtility.SetDirty(f);
        }
        /// <summary>An HDRI sky and a sun in the same place. turn: where the sun stands, degrees clockwise from north (the first straight). lux values are what a light meter on the ground reads.</summary>
        public Light Daylight(string sky, float turn, float height, float sunLux, float kelvin, float skyLux, float shadowRange = 240, float soft = 0.6f)
        {
            Sky(SkyType.HDRI); var h = Effect<HDRISky>(); var cube = AssetDatabase.LoadAssetAtPath<Cubemap>($"Assets/Art/Sky/{sky}.hdr"); if (!cube) throw new Exception("No sky " + sky); h.hdriSky.Override(cube); h.skyIntensityMode.Override(SkyIntensityMode.Lux); h.desiredLuxValue.Override(skyLux);
            h.rotation.Override(Mathf.Repeat(SunAt(sky) - turn, 360)); h.updateMode.Override(EnvironmentUpdateMode.OnChanged); if (sunLux <= 0) return null;
            var g = new GameObject("Sun"); g.transform.SetParent(Group("Lights"), false); g.transform.rotation = Quaternion.Euler(height, turn + 180, 0); HDAdditionalLightData d = g.AddHDLight(LightType.Directional); Light l = g.GetComponent<Light>(); l.lightUnit = LightUnit.Lux; l.intensity = sunLux; l.useColorTemperature = true; l.colorTemperature = kelvin; l.color = Color.white; l.lightmapBakeType = LightmapBakeType.Mixed;
            d.angularDiameter = soft; d.EnableShadows(true); d.shadowUpdateMode = ShadowUpdateMode.EveryFrame; d.SetShadowResolutionOverride(false); d.SetShadowResolutionLevel(1); d.affectsVolumetric = true; d.useContactShadow.useOverride = true; d.useContactShadow.@override = true; d.interactsWithSky = false;
            var c = Effect<HDShadowSettings>(); c.maxShadowDistance.Override(shadowRange); c.cascadeShadowSplitCount.Override(4); c.cascadeShadowSplit0.Override(0.045f); c.cascadeShadowSplit1.Override(0.14f); c.cascadeShadowSplit2.Override(0.38f); return l;
        }
        /// <summary>Azimuth of the sun in a sky picture when it isn't turned.</summary>
        private static float SunAt(string sky) { string j = System.IO.File.ReadAllText("tools/skies.json"); int i = j.IndexOf('"' + sky + '"'); int k = j.IndexOf("\"u\":", i) + 4; return SunZero + 360 * float.Parse(j.Substring(k, j.IndexOf(',', k) - k), System.Globalization.CultureInfo.InvariantCulture); }
        public static float SunZero = 0;
        public void Sky(SkyType type) { var v = Effect<VisualEnvironment>(); v.skyType.Override((int)type); v.skyAmbientMode.Override(SkyAmbientMode.Dynamic); }

        public string Save()
        {
            foreach (KeyValuePair<(Material, int, int, string), MeshKit> b in bins) Static($"{b.Key.Item1.name}_{b.Key.Item2}_{b.Key.Item3}", b.Key.Item4, b.Value, b.Key.Item1);
            Info.shadowLamps = Lamps.ToArray(); Info.Apply(); EditorUtility.SetDirty(Profile); AssetDatabase.SaveAssets(); string p = Def == null ? "Assets/Scenes/Garage.unity" : $"Assets/Scenes/Tracks/{Def.Id}.unity"; EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), p); return p;
        }
    }
}
