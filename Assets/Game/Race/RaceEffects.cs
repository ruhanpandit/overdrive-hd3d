using System.Collections.Generic;
using Overdrive.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdrive.Game
{
    /// <summary>Tyre smoke, spray, sparks, debris, heat haze, skid marks and rain. Pools are made once per race.</summary>
    public sealed class RaceEffects : MonoBehaviour
    {
        private ParticleSystem smoke, spray, mist, sparks, debris, haze, rain, dust; private Mesh skid; private TrackInfo info; private Track track;
        private const int Marks = 3000; private readonly Vector3[] sv = new Vector3[Marks * 4]; private readonly Color32[] sc = new Color32[Marks * 4]; private readonly Vector2[] su = new Vector2[Marks * 4]; private int mark; private bool skidDirty;
        private Vector3[,] lastL, lastR; private bool[,] laying; private float[] scrape, carry; private float detail = 1; private float skidFlush;
        private static Material Load(string n) => Resources.Load<Material>("Fx/" + n);

        public void Begin(TrackInfo i, Track t, int cars, QualityLevel q)
        {
            info = i; track = t; detail = q == QualityLevel.Low ? 0.45f : q == QualityLevel.Medium ? 0.7f : 1; lastL = new Vector3[cars, 4]; lastR = new Vector3[cars, 4]; laying = new bool[cars, 4]; scrape = new float[cars]; carry = new float[cars * 4];
            smoke = Make("Smoke", "Smoke", 420, 1.5f, true); Grow(smoke, 1, 3.4f); Fade(smoke, 0.05f, 0.55f); Drag(smoke, 1.6f);
            spray = Make("Spray", "Spray", 900, 0.55f, true); Grow(spray, 0.7f, 2.6f); Fade(spray, 0.04f, 0.4f); Drag(spray, 2.2f); Gravity(spray, 0.5f);
            mist = Make("Mist", "Smoke", 420, 1.3f, true); Grow(mist, 0.8f, 3.2f); Fade(mist, 0.12f, 0.34f); Drag(mist, 1.4f);
            dust = Make("Dust", "Smoke", 420, 1.8f, true); Grow(dust, 0.8f, 3.6f); Fade(dust, 0.08f, 0.4f); Drag(dust, 1.5f);
            sparks = Make("Sparks", "Spark", 500, 0.6f, false); Stretch(sparks, 0.028f, 0.5f); Gravity(sparks, 1); Bounce(sparks, 0.35f); debris = Make("Debris", "Debris", 160, 2.2f, false); Gravity(debris, 1); Bounce(debris, 0.3f); var dm = debris.main; dm.startRotation3D = true; var dr = debris.rotationOverLifetime; dr.enabled = true; dr.z = new ParticleSystem.MinMaxCurve(-9, 9);
            haze = Make("Haze", "Haze", 60, 0.35f, true); Grow(haze, 0.6f, 1.8f); Fade(haze, 0.1f, 1);
            if (i.rain > 0) Rain(i.rain);
            var g = new GameObject("Skid marks"); g.transform.SetParent(transform, false); skid = new Mesh { name = "Skids", indexFormat = IndexFormat.UInt16 }; skid.MarkDynamic(); var tri = new int[Marks * 6];
            for (int k = 0; k < Marks; k++) { int o = k * 4; su[o] = new Vector2(0, 0); su[o + 1] = new Vector2(1, 0); su[o + 2] = new Vector2(1, 1); su[o + 3] = new Vector2(0, 1); tri[k * 6] = o; tri[k * 6 + 1] = o + 3; tri[k * 6 + 2] = o + 2; tri[k * 6 + 3] = o; tri[k * 6 + 4] = o + 2; tri[k * 6 + 5] = o + 1; }
            skid.vertices = sv; skid.uv = su; skid.colors32 = sc; skid.triangles = tri; skid.bounds = new Bounds(Vector3.zero, Vector3.one * 5000); g.AddComponent<MeshFilter>().sharedMesh = skid; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Load("Skid"); r.shadowCastingMode = ShadowCastingMode.Off;
        }

        private ParticleSystem Make(string n, string mat, int max, float life, bool billboard)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World; m.startLifetime = life; m.playOnAwake = false; m.loop = true; m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Load(mat); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 2; r.minParticleSize = 0; r.normalDirection = 0.75f; r.sortMode = billboard ? ParticleSystemSortMode.Distance : ParticleSystemSortMode.None; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            if (mat == "Smoke" || mat == "Spray") { var t = p.textureSheetAnimation; t.enabled = true; t.numTilesX = t.numTilesY = 2; t.animation = ParticleSystemAnimationType.WholeSheet; t.frameOverTime = new ParticleSystem.MinMaxCurve(0); t.startFrame = new ParticleSystem.MinMaxCurve(0, 0.999f); }
            p.Play(); return p;
        }
        private static void Grow(ParticleSystem p, float a, float b) { var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, a), new Keyframe(0.35f, Mathf.Lerp(a, b, 0.6f)), new Keyframe(1, b))); }
        private static void Fade(ParticleSystem p, float rise, float peak) { var c = p.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(peak, rise), new GradientAlphaKey(peak * 0.45f, 0.5f), new GradientAlphaKey(0, 1) }); c.color = g; }
        private static void Drag(ParticleSystem p, float d) { var l = p.limitVelocityOverLifetime; l.enabled = true; l.limit = 500; l.drag = d; }
        private static void Gravity(ParticleSystem p, float g) { var m = p.main; m.gravityModifier = g; }
        private static void Stretch(ParticleSystem p, float v, float len) { var r = p.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = v; r.lengthScale = len; }
        private void Bounce(ParticleSystem p, float b) { var c = p.collision; c.enabled = true; c.type = ParticleSystemCollisionType.Planes; var g = new GameObject("Floor").transform; g.SetParent(transform, false); floors.Add(g); c.AddPlane(g); c.bounce = b; c.dampen = 0.4f; c.lifetimeLoss = 0.25f; }
        private readonly List<Transform> floors = new List<Transform>();

        private void Rain(float amount)
        {
            rain = Make("Rain", "Rain", 9000, 0.8f, false); Stretch(rain, 0.03f, 1); var m = rain.main; m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.012f); m.startColor = new Color(1, 1, 1, 0.2f); m.maxParticles = (int)(9000 * detail); var e = rain.emission; e.enabled = true; e.rateOverTime = 9500 * amount * detail;
            var s = rain.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(34, 14, 40); var v = rain.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-1.2f, 0.4f); v.y = new ParticleSystem.MinMaxCurve(-9.5f, -7.5f); v.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.8f);
        }

        /// <summary>Called every frame for each car near the camera.</summary>
        public void Car(int n, CarView view, RaceCar r, float dt, float distance)
        {
            if (dt <= 0 || distance > 130) { for (int i = 0; i < 4; i++) laying[n, i] = false; return; }
            CarState c = r.Car; float speed = Mathf.Abs((float)c.Vf), slip = (float)c.Slip, near = distance < 60 ? 1 : 0.5f; bool wet = info.wetness > 0.35f; Vector3 vel = view.Velocity; float strength = Mathf.InverseLerp(0.09f, 0.42f, slip) * Mathf.InverseLerp(6, 18, speed); float lockup = r.Input.Brake > 0.9 && speed > 14 ? 0.35f : 0, launch = r.Input.Throttle > 0.9 && speed > 0.5f && speed < 9 ? 0.5f : 0;
            for (int i = 0; i < 4; i++)
            {
                bool rear = i > 1; Vector3 p = view.WheelPoint(i); float s = Mathf.Max(strength * (rear ? 1 : 0.35f), rear ? launch : lockup);
                Mark(n, i, p, view.transform.right, rear ? 0.15f : 0.12f, wet ? s * 0.28f : s * 0.8f);
                if (!wet && s > 0.12f) Puff(smoke, n * 4 + i, 34 * s * near, dt, p + Vector3.up * 0.12f, vel * 0.28f + view.transform.right * (Mathf.Sign((float)c.Vr) * 1.2f), 0.55f + 0.5f * s, new Color(0.62f, 0.62f, 0.63f, 0.8f * s), 1.1f);
                if (wet && speed > 6)
                {
                    float w = Mathf.InverseLerp(6, 62, speed) + s * 0.6f; Vector3 back = -view.transform.forward; Puff(spray, n * 4 + i, (rear ? 62 : 26) * w * near, dt, p + back * 0.28f + Vector3.up * 0.14f, vel * 0.42f + back * 1.5f + Vector3.up * (1.6f + 2.6f * w), 0.34f + 0.34f * w, new Color(0.72f, 0.75f, 0.8f, 0.6f * w), 1.5f);
                    if (rear) Puff(mist, n * 4 + i, 15 * w * near, dt, p + back * 0.8f + Vector3.up * 0.35f, vel * 0.5f + Vector3.up * 0.9f, 0.9f + 0.6f * w, new Color(0.66f, 0.7f, 0.75f, 0.4f * w), 0.7f, false);
                }
                if (info.surface > 0 && speed > 8 && rear) { float w = Mathf.InverseLerp(8, 60, speed) * 0.6f + s; Color d = info.surface == 2 ? new Color(0.85f, 0.88f, 0.92f, 0.3f * w) : new Color(0.55f, 0.44f, 0.32f, 0.26f * w); Puff(dust, n * 4 + i, 22 * w * near, dt, p + Vector3.up * 0.15f, vel * 0.35f + Vector3.up * 0.7f, 0.7f + 0.6f * w, d, 1.2f); }
            }
            foreach (Transform f in floors) if (r.IsPlayer) f.SetPositionAndRotation(view.transform.position + Vector3.up * 0.01f, view.transform.rotation);
            if (c.Hit) scrape[n] = 0.1f; else scrape[n] -= dt;
            if (scrape[n] > 0 && speed > 7)
            {
                float side = Mathf.Sign((float)c.D); track.At(c.U, out Sample q); Vector3 at = SimSpace.Beside(q, side * (SimSpace.Half(q) - 0.02)) + Vector3.up * Random.Range(0.3f, 0.62f) + view.transform.forward * Random.Range(-1.9f, 1.9f); Sparks(at, vel * 0.55f - SimSpace.Right(q) * side * 2.2f, Mathf.CeilToInt(speed * 0.10f * near * detail), 4);
            }
            if (r.IsPlayer && c.Boosting || r.IsPlayer && launch > 0) foreach (Vector3 e in view.exhausts) Puff(haze, n, 18, dt, view.body.TransformPoint(e), vel * 0.9f - view.transform.forward * 3, 0.32f, new Color(1, 1, 1, 0.5f), 0.3f, false);
        }
        private void Puff(ParticleSystem p, int slot, float rate, float dt, Vector3 at, Vector3 v, float size, Color c, float spread, bool jitter = true)
        {
            float want = rate * detail * dt + (jitter ? Random.value * 0.999f : Random.value); int n = Mathf.Min((int)want, 5);
            for (int i = 0; i < n; i++) { var e = new ParticleSystem.EmitParams { position = at + v * (dt * i / Mathf.Max(1, n)) + Random.insideUnitSphere * 0.08f, velocity = v + Random.insideUnitSphere * spread, startSize = size * Random.Range(0.75f, 1.3f), startColor = c, rotation = Random.Range(0, 360f), applyShapeToPosition = false }; p.Emit(e, 1); }
        }
        private void Sparks(Vector3 at, Vector3 v, int n, float spread) { for (int i = 0; i < n; i++) sparks.Emit(new ParticleSystem.EmitParams { position = at, velocity = v * Random.Range(0.5f, 1.1f) + Random.insideUnitSphere * spread + Vector3.up * Random.Range(0, 2.5f), startSize = Random.Range(0.008f, 0.02f), startColor = Color.white, startLifetime = Random.Range(0.2f, 0.75f) }, 1); }

        public void Crash(Vector3 at, Vector3 v, float hit)
        {
            Sparks(at, v * 0.5f, Mathf.Min(70, (int)(hit * 6)), 5); int n = hit > 5 ? Mathf.Min(24, (int)hit) : 0;
            for (int i = 0; i < n; i++) { float g = Random.Range(0.01f, 0.05f); debris.Emit(new ParticleSystem.EmitParams { position = at + Random.insideUnitSphere * 0.3f, velocity = v * Random.Range(0.3f, 0.8f) + Random.insideUnitSphere * 3 + Vector3.up * Random.Range(1f, 4), startSize = Random.Range(0.02f, 0.075f), startColor = new Color(g, g, g * 1.05f, 1), rotation3D = Random.insideUnitSphere * 180 }, 1); }
        }

        /// <summary>Lays a quad of rubber between this frame's contact patch and the last.</summary>
        private void Mark(int n, int w, Vector3 p, Vector3 right, float half, float strength)
        {
            if (strength < 0.05f) { laying[n, w] = false; return; }
            Vector3 l = p - right * half + Vector3.up * 0.012f, r = p + right * half + Vector3.up * 0.012f; l.y = r.y = p.y + 0.018f; if (!laying[n, w]) { lastL[n, w] = l; lastR[n, w] = r; laying[n, w] = true; return; }
            float d = (l - lastL[n, w]).sqrMagnitude; if (d < 0.12f) return; if (d > 36) { lastL[n, w] = l; lastR[n, w] = r; return; }
            int o = mark * 4; mark = (mark + 1) % Marks; sv[o] = lastL[n, w]; sv[o + 1] = lastR[n, w]; sv[o + 2] = r; sv[o + 3] = l; var c = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(strength) * 235)); sc[o] = sc[o + 1] = sc[o + 2] = sc[o + 3] = c; lastL[n, w] = l; lastR[n, w] = r; skidDirty = true;
        }

        public void Tick(Transform cam, float dt)
        {
            skidFlush -= dt; if (skidDirty && skidFlush <= 0) { skid.vertices = sv; skid.colors32 = sc; skidDirty = false; skidFlush = 0.05f; }
            if (rain) rain.transform.position = cam.position + Vector3.Scale(cam.forward, new Vector3(1, 0, 1)).normalized * 14 + Vector3.up * 3.5f;
        }
        public void Pause(bool on) { foreach (ParticleSystem p in GetComponentsInChildren<ParticleSystem>()) { if (on) p.Pause(); else p.Play(); } }
        private void OnDestroy() { if (skid) Destroy(skid); }
    }
}
