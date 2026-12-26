using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Overdrive.Sim;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Overdrive.Game
{
    /// <summary>
    /// Draws one car. The simulation decides where it is; suspension, roll, pitch, wheels, lamps and dents here are only for the eye.
    /// Wheels are ordered front left, front right, rear left, rear right.
    /// </summary>
    public sealed class CarView : MonoBehaviour
    {
        public string id;
        public Transform body, steeringWheel;
        public Transform[] steer = new Transform[4], spin = new Transform[4];
        public float frontRadius, rearRadius, frontZ, rearZ;
        public Vector3 eye, bonnet;
        public Light headlight, tailLight;
        public Renderer[] bodyParts;
        public Vector3[] exhausts;

        [NonSerialized] public float Kick;
        public Vector3 Velocity { get; private set; }
        public Vector3 WheelPoint(int i) => steer[i].position + transform.up * -(i < 2 ? frontRadius : rearRadius);
        public float LateralG { get; private set; }
        public float LongG { get; private set; }

        private readonly Dictionary<string, Material> own = new Dictionary<string, Material>();
        private float pitch, pitchV, roll, rollV, heave, heaveV, lastV, steerAngle, hand, brakeHeat, brakeLamp, accel;
        private readonly float[] turn = new float[4], load = new float[4];
        private Quaternion wheelRest; private Vector3 bodyRest; private Vector3[] wheelRest4;
        private static readonly int Glow = Shader.PropertyToID("_GlowColor"), Base = Shader.PropertyToID("_BaseColor"), Flake = Shader.PropertyToID("_FlakeColor"), Dirt = Shader.PropertyToID("_Dirt"), Drops = Shader.PropertyToID("_Drops"), Scratches = Shader.PropertyToID("_Scratches");

        /// <summary>Gives this car its own copies of the materials that change while driving.</summary>
        public void Setup(Color? paint, float wet, float dirt, bool lampsOn, bool player, bool ghost = false)
        {
            string[] unique = { "Paint", "Paint2", "LampRed", "LampWhite", "Disc", "LensRed", "Glass", "DashCluster", "DashCentre" };
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                Material[] m = r.sharedMaterials; bool any = false;
                for (int i = 0; i < m.Length; i++)
                {
                    if (!m[i]) continue; string n = m[i].name.Substring(m[i].name.LastIndexOf('_') + 1);
                    if (Array.IndexOf(unique, n) < 0) continue;
                    if (!own.TryGetValue(n, out Material c)) own[n] = c = new Material(m[i]); m[i] = c; any = true;
                }
                if (any) r.sharedMaterials = m;
            }
            if (paint is Color p && own.TryGetValue("Paint", out Material pm)) { pm.SetColor(Base, p); pm.SetColor(Flake, Color.Lerp(p, Color.white, 0.45f)); }
            foreach (string n in new[] { "Paint", "Paint2" }) if (own.TryGetValue(n, out Material q)) { q.SetFloat(Drops, wet); q.SetFloat(Dirt, dirt); }
            if (own.TryGetValue("Glass", out Material g)) g.SetFloat(Drops, wet);
            if (own.TryGetValue("LampWhite", out Material w)) w.SetColor(Glow, new Color(1, 0.97f, 0.92f) * (lampsOn ? 9000 : 900));
            foreach (string n in new[] { "DashCluster", "DashCentre" }) if (own.TryGetValue(n, out Material d)) d.SetColor(Glow, Color.white * Mathf.Clamp(2.6f * Mathf.Pow(2, Exposure - 1.8f), 1.2f, 600));
            if (headlight) { headlight.enabled = lampsOn; if (!player) headlight.shadows = LightShadows.None; }
            if (tailLight) tailLight.enabled = lampsOn;
            if (!ghost) { Under(); Prepare(); } night = lampsOn; Remember();
        }
        /// <summary>Light can't reach under a car: a soft dark patch on the ground, which no shadow map gives.</summary>
        private void Under()
        {
            Bounds b = default; bool any = false; foreach (Renderer r in bodyParts) if (r) { var f = r.GetComponent<MeshFilter>(); if (!f) continue; if (any) b.Encapsulate(f.sharedMesh.bounds); else { b = f.sharedMesh.bounds; any = true; } }
            float len = Mathf.Max(2.2f, Mathf.Max(b.extents.x, b.extents.z)), wide = 1.02f; var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.name = "Under"; g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(0, 0.014f, 0);
            g.transform.localRotation = Quaternion.Euler(90, 0, 0); g.transform.localScale = new Vector3(wide * 2 + 0.5f, len * 2 + 0.5f, 1); var m = g.GetComponent<MeshRenderer>(); m.sharedMaterial = Resources.Load<Material>("Fx/Under"); m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; m.receiveShadows = false;
        }
        /// <summary>EV100 of the scene, so that screens and cabin lights suit it.</summary>
        public static float Exposure = 1.8f;
        private bool night;
        private void Remember()
        {
            if (wheelRest4 != null) return;
            bodyRest = body.localPosition; wheelRest4 = new Vector3[4]; for (int i = 0; i < 4; i++) wheelRest4[i] = steer[i].localPosition; if (steeringWheel) wheelRest = steeringWheel.localRotation;
        }
        private void OnDestroy() { foreach (Material m in own.Values) Destroy(m); if (panels != null) foreach (Panel p in panels) if (p.Own) Destroy(p.Own); }

        /// <summary>k is how far we are between the last two simulation steps.</summary>
        public void Pose(RaceCar r, Track track, float k, float dt)
        {
            double u = r.Pu, du = r.Car.U - r.Pu; if (Math.Abs(du) > track.N * 0.5) du -= Math.Sign(du) * track.N;
            double yaw = r.PYaw + Math.IEEERemainder(r.Car.Yaw - r.PYaw, 2 * Math.PI) * k;
            Pose(r.Px + (r.Car.X - r.Px) * k, r.Pz + (r.Car.Z - r.Pz) * k, yaw, u + du * k, (float)r.Car.Vf, (float)r.Car.Vr, (float)-r.Car.YawRate, (float)r.Input.Steer, (float)r.Input.Brake, r.Car.Boosting, track, dt);
        }

        public void Pose(double x, double z, double yaw, double u, float vf, float vr, float yawRate, float wheel, float brake, bool boosting, Track track, float dt)
        {
            Remember(); track.At(u, out Sample s);
            var normal = new Vector3((float)(s.Tx * s.Grade), 1, (float)(-s.Tz * s.Grade)).normalized; Vector3 f = Vector3.ProjectOnPlane(SimSpace.Forward(yaw), normal).normalized;
            Vector3 at = SimSpace.Point(x, s.Y, z); Quaternion q = Quaternion.LookRotation(f, normal); Vector3 right = q * Vector3.right;
            transform.SetPositionAndRotation(at, q); Velocity = f * vf + right * vr;
            if (dt <= 0) return;

            float a = Mathf.Clamp((vf - lastV) / dt, -45, 35); lastV = vf; accel = Mathf.Lerp(accel, a, 1 - Mathf.Exp(-14 * dt)); float lat = vf * yawRate; LateralG = lat / 9.81f; LongG = accel / 9.81f;
            // Springs: nose dives under braking, the body leans out of the corner.
            float speed = Mathf.Abs(vf), rough = Mathf.Clamp01(speed / 50);
            Spring(ref pitch, ref pitchV, Mathf.Clamp(-accel * 0.060f, -1.4f, 2.0f), 95, 13, dt); Spring(ref roll, ref rollV, Mathf.Clamp(lat * 0.085f, -2.6f, 2.6f), 80, 12, dt);
            Spring(ref heave, ref heaveV, (Mathf.PerlinNoise(at.x * 0.35f, at.z * 0.35f) - 0.5f) * 0.022f * rough - speed * 0.00016f - Kick * 0.02f, 160, 15, dt); Kick = 0;
            body.localPosition = bodyRest + Vector3.up * heave; body.localRotation = Quaternion.Euler(pitch, 0, roll);

            // The front wheels point where the axle is really going, plus a little slip: that is what makes a driver countersteer.
            float front = Mathf.Atan2(vr + yawRate * frontZ, Mathf.Max(speed, 4)) * Mathf.Rad2Deg + wheel * (speed < 6 ? 24 : 3.5f); steerAngle = Mathf.Lerp(steerAngle, Mathf.Clamp(front, -34, 34), 1 - Mathf.Exp(-16 * dt));
            for (int i = 0; i < 4; i++)
            {
                bool fr = i < 2; float sideOf = i % 2 == 0 ? -1 : 1, radius = fr ? frontRadius : rearRadius; Vector3 p = at + q * new Vector3(wheelRest4[i].x, 0, wheelRest4[i].z);
                float bump = (Mathf.PerlinNoise(p.x * 1.7f + 50, p.z * 1.7f) - 0.45f) * 0.014f * rough; load[i] = Mathf.Lerp(load[i], Mathf.Clamp(1 + (fr ? -1 : 1) * accel * 0.012f - sideOf * lat * 0.016f, 0.2f, 1.9f), 1 - Mathf.Exp(-12 * dt));
                // A loaded tyre sits a few millimetres lower, so its footprint is flat on the road.
                steer[i].localPosition = wheelRest4[i] + Vector3.up * (Mathf.Max(0, bump) - 0.004f - 0.007f * load[i]);
                steer[i].localRotation = Quaternion.Euler(0, fr ? steerAngle : 0, 0) * Quaternion.Euler(0, 0, sideOf * (fr ? 1.4f : 1.0f));
                float roll_ = vf / radius * Mathf.Rad2Deg; if (fr && brake > 0.9f && speed > 3) roll_ *= 0.82f; if (!fr && boosting) roll_ *= 1.06f;
                turn[i] = Mathf.Repeat(turn[i] + roll_ * dt, 360); spin[i].localRotation = Quaternion.Euler(turn[i], 0, 0);
            }
            if (steeringWheel) { hand = Mathf.Lerp(hand, Mathf.Clamp(steerAngle * 5.5f + wheel * 25, -170, 170), 1 - Mathf.Exp(-12 * dt)); steeringWheel.localRotation = wheelRest * Quaternion.Euler(0, 0, hand); }

            // Brakes: lamps react at once, discs heat and cool slowly.
            brakeHeat = Mathf.Clamp01(brakeHeat + (brake > 0.1f ? brake * speed / 78 * 1.15f * dt : 0) - brakeHeat * 0.42f * dt); brakeLamp = Mathf.MoveTowards(brakeLamp, brake > 0.05f ? 1 : 0, dt * 14);
            if (own.TryGetValue("Disc", out Material disc)) { float h = Mathf.Max(0, brakeHeat - 0.18f) / 0.82f; disc.SetColor(Glow, new Color(1, 0.16f + 0.22f * h, 0.02f + 0.03f * h) * (h * h * 420)); }
            if (own.TryGetValue("LampRed", out Material red)) red.SetColor(Glow, new Color(1, 0.035f, 0.012f) * Mathf.Lerp(night ? 260 : 60, 3400, brakeLamp));
            if (own.TryGetValue("LensRed", out Material lens)) lens.SetColor(Glow, new Color(1, 0.02f, 0.01f) * Mathf.Lerp(night ? 7 : 1, 90, brakeLamp));
            if (tailLight && tailLight.enabled) tailLight.intensity = Mathf.Lerp(1.4f, 11, brakeLamp);
        }
        /// <summary>Parked, with the front wheels turned.</summary>
        public void Rest(float degrees) { Remember(); for (int i = 0; i < 4; i++) { steer[i].localPosition = wheelRest4[i] - Vector3.up * 0.011f; steer[i].localRotation = Quaternion.Euler(0, i < 2 ? degrees : 0, 0); } }
        private static void Spring(ref float x, ref float v, float target, float k, float c, float dt)
        {
            for (float left = Mathf.Min(dt, 0.1f); left > 0; left -= 0.008f) { float h = Mathf.Min(left, 0.008f); v += ((target - x) * k - v * c) * h; x += v * h; }
        }

        // ------------------------------------------------ dents

        // A car has about 125 000 vertices. Bending them takes 20 to 40 ms, so a worker does it and the results go to the GPU one part per frame.
        private sealed class Source { public Vector3[] V, N; public int[] T; }
        private sealed class Panel { public MeshFilter F; public Source From; public Mesh Own; public Vector3[] V, N; public bool[] Touched; public Matrix4x4 To, Back; public volatile bool Changed; }
        private struct Hit { public Vector3 Dir, At; public float Depth, Seed; }
        private static readonly Dictionary<Mesh, Source> sources = new Dictionary<Mesh, Source>();
        private Panel[] panels; private readonly List<Hit> hits = new List<Hit>(); private Task work; private int upload = -1;
        /// <summary>Reads the meshes while the race loads, not at the first crash.</summary>
        private void Prepare()
        {
            var l = new List<Panel>();
            foreach (Renderer r in bodyParts)
            {
                var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh || !f.sharedMesh.isReadable) continue; Mesh m = f.sharedMesh;
                if (!sources.TryGetValue(m, out Source src)) sources[m] = src = new Source { V = m.vertices, N = m.normals, T = m.triangles };
                Matrix4x4 to = transform.worldToLocalMatrix * f.transform.localToWorldMatrix; l.Add(new Panel { F = f, From = src, To = to, Back = to.inverse });
            }
            panels = l.ToArray();
        }
        private void Update()
        {
            if (work != null) { if (!work.IsCompleted) return; if (work.IsFaulted) Debug.LogException(work.Exception); work = null; upload = 0; }
            if (upload >= 0)
            {
                while (upload < panels.Length && !panels[upload].Changed) upload++;
                if (upload == panels.Length) { upload = -1; return; }
                Panel p = panels[upload++]; p.Changed = false; if (!p.Own) { p.Own = Instantiate(p.F.sharedMesh); p.F.sharedMesh = p.Own; }
                p.Own.SetVertices(p.V); p.Own.SetNormals(p.N); return;
            }
            if (hits.Count == 0) return;
            if (panels == null) Prepare(); Hit[] now = hits.ToArray(); hits.Clear(); Panel[] all = panels; work = Task.Run(() => { foreach (Panel p in all) Bend(p, now); });
        }
        private static void Bend(Panel q, Hit[] now)
        {
            Vector3[] from = q.V ?? q.From.V, v = null; const float reach = 0.75f;
            foreach (Hit h in now)
                for (int i = 0; i < from.Length; i++)
                {
                    Vector3 p = q.To.MultiplyPoint3x4((v ?? from)[i]); float d = (p - h.At).magnitude; if (d > reach) continue; float w = 1 - d / reach; w *= w;
                    if (v == null) { if (q.V == null) { q.V = (Vector3[])q.From.V.Clone(); q.N = (Vector3[])q.From.N.Clone(); q.Touched = new bool[from.Length]; } v = q.V; }
                    float crease = Mathf.PerlinNoise(p.y * 9 + h.Seed, (p.x + p.z) * 9) - 0.5f; p -= h.Dir * (h.Depth * w * (0.75f + crease)); p += new Vector3(crease, -crease * 0.6f, crease * 0.5f) * (h.Depth * w * 0.35f); v[i] = q.Back.MultiplyPoint3x4(p); q.Touched[i] = true;
                }
            if (v == null) return;
            bool[] hit = q.Touched; Vector3[] n = q.N; int[] t = q.From.T; for (int i = 0; i < n.Length; i++) if (hit[i]) n[i] = Vector3.zero;
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2]; if (!hit[a] && !hit[b] && !hit[c]) continue; Vector3 x = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                if (hit[a]) n[a] += x; if (hit[b]) n[b] += x; if (hit[c]) n[c] += x;
            }
            for (int i = 0; i < n.Length; i++) if (hit[i]) { float m = n[i].magnitude; n[i] = m > 1e-12f ? n[i] / m : q.From.N[i]; }
            q.Changed = true;
        }
        private Damage shown;
        public void ShowDamage(in Damage d)
        {
            void Zone(double now, double was, Vector3 dir) { if (now - was > 0.02) Dent(dir, (float)(now - was)); }
            Zone(d.Front, shown.Front, Vector3.forward); Zone(d.Rear, shown.Rear, Vector3.back); Zone(d.Left, shown.Left, Vector3.left); Zone(d.Right, shown.Right, Vector3.right); shown = d;
            float worst = (float)Math.Max(Math.Max(d.Front, d.Rear), Math.Max(d.Left, d.Right)); if (own.TryGetValue("Paint", out Material p)) p.SetFloat(Scratches, worst);
        }
        private void Dent(Vector3 dir, float amount)
        {
            bool endOn = Mathf.Abs(dir.z) > 0.5f; Vector3 c = endOn ? new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.35f, 0.7f), dir.z * 2.25f) : new Vector3(dir.x * 1.1f, Random.Range(0.4f, 0.75f), Random.Range(-1.6f, 1.4f)); hits.Add(new Hit { Dir = dir, At = c, Depth = Mathf.Min(0.16f, 0.05f + amount * 0.22f), Seed = Random.value * 50 });
        }
    }
}
