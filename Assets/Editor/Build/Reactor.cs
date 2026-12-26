using System;
using System.Collections.Generic;
using System.Linq;
using Overdrive.Game;
using Overdrive.Sim;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>Reactor Loop: the service tunnels of an underground power station, with a turbine hall at the start and the reactor pool half way round.</summary>
    public static class Reactor
    {
        private static TrackScene s; private static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; private static readonly Quaternion I = Quaternion.identity; private const float Side = 17, Tall = 17.5f;
        private static bool Hall(double u) => u < 196 || u > 1760 || (u > 852 && u < 1146); private static bool HallAt(int i) => Hall(i * s.T.Ds);
        private static readonly Vector2[] Bore = { new Vector2(0.62f, 0.95f), new Vector2(1.75f, 0.95f), new Vector2(1.75f, 5.4f), new Vector2(-2.2f, 8.4f), new Vector2(-19.5f, 9.0f) };

        public static string Build()
        {
            Kit.Forget(); Kit.Override = null; s = new TrackScene("reactor-loop"); s.Info.night = true; s.Info.covered = new[] { new Vector2Int(0, s.T.N) }; s.Info.wetness = 0.22f;
            Material road = Nature.Road("Road_reactor", "Asphalt026C", "asphalt_02", 0, null, Color.white, 4, 0.55f, 0.1f, new Color(0.2f, 0.18f, 0.16f)); road.SetFloat("_Puddles", 0.42f); road.SetColor("_BaseTint", new Color(1.1f, 1.1f, 1.1f)); s.Road(road);
            Material conc = Mats.Surface("Bore_concrete", "concrete_wall_006", 3.6f, true, new Color(0.78f, 0.77f, 0.75f), 0.6f, 0.75f, 1.1f), slab = Mats.Surface("Bore_panel", "concrete_panels", 4.2f, true, new Color(0.8f, 0.79f, 0.77f), 0.6f, 0.7f, 0.9f), floor = Mats.Surface("Hall_floor", "concrete_floor_worn_001", 3.4f, true, new Color(0.75f, 0.75f, 0.74f), 0.4f, 0.6f), yellow = Mats.Plain("Safety_yellow", new Color(0.62f, 0.42f, 0.04f), 0, 0.5f, 0.6f, 0.2f), steel = Mats.Plain("Hall_steel", new Color(0.2f, 0.23f, 0.24f), 0.2f, 0.45f, 0.6f), roof = Mats.Surface("Hall_roof", "CorrugatedSteel005", 3, true, new Color(0.42f, 0.43f, 0.44f), 0.1f, 0.6f, 0.2f);
            s.Wall(conc, 0.95f, 0.3f, 0.34f, 0, null, "Kerb_wall"); s.Strip("Kerb_band", yellow, new[] { new Vector2(0.296f, 0.78f), new Vector2(0.296f, 0.92f) }, 0, false);
            s.Strip("Bore", conc, Bore.Take(3).ToArray(), 0, false, i => !HallAt(i)); s.Strip("Bore_roof", slab, Bore.Skip(2).ToArray(), 0, false, i => !HallAt(i));
            s.Strip("Hall_floor", floor, new[] { new Vector2(0.6f, 0.02f), new Vector2(Side, 0.02f) }, 0, false, HallAt); s.Strip("Hall_wall", slab, new[] { new Vector2(Side, 0), new Vector2(Side, Tall) }, 0, false, HallAt); s.Strip("Hall_roof", roof, new[] { new Vector2(Side, Tall), new Vector2(-19.5f, Tall + 1.6f) }, 0, false, HallAt);
            foreach (double u in new[] { 196.0, 852.0, 1146.0, 1760.0 }) Portal(u, conc, yellow); Ribs(conc); Halls(steel, yellow); Pipes(); Lights(steel); Pool(floor, yellow, steel); Turbines(yellow); Props(); s.Chevrons(0.012f, 0.95f, 1.2f); s.Gantry(60);
            s.Sky(SkyType.Gradient); var g = s.Effect<GradientSky>(); g.top.Override(new Color(0.01f, 0.01f, 0.01f)); g.middle.Override(new Color(0.01f, 0.01f, 0.01f)); g.bottom.Override(new Color(0.01f, 0.01f, 0.01f)); g.skyIntensityMode.Override(SkyIntensityMode.Exposure); g.exposure.Override(0);
            s.Fog(230, -14, 60, new Color(0.95f, 0.95f, 0.95f), 0.4f, 120); s.Camera(5.2f, 0.7f, -4, 8, -4); s.Reflections(66, 4, 17); s.Probes(2, 18, 13); return s.Save();
        }

        /// <summary>The end wall of a hall, with the tunnel's mouth in it.</summary>
        private static void Portal(double u, Material m, Material band)
        {
            bool ahead = Hall(u + 4); Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); if (!ahead) { } var k = new MeshKit(); var y = new MeshKit(); Vector3 n = ahead ? f : -f; const float t = 0.9f; float top = Tall + 1.7f;
            foreach (int sd in new[] { -1, 1 })
            {
                k.Face(p + r * sd * (hw + 1.75f), r * sd * (Side - 1.75f), Y * top, n); var o = new List<Vector2> { new Vector2(hw + 1.75f, 5.4f), new Vector2(hw - 2.2f, 8.4f), new Vector2(0, 9.0f) };
                for (int i = 0; i < 2; i++) { Vector3 a = p + r * sd * o[i].x + Y * o[i].y, b = p + r * sd * o[i + 1].x + Y * o[i + 1].y, a1 = p + r * sd * o[i].x + Y * top, b1 = p + r * sd * o[i + 1].x + Y * top; int v = k.V(a, n, new Vector2(o[i].x, o[i].y)); k.V(b, n, Vector2.zero); k.V(b1, n, Vector2.zero); k.V(a1, n, Vector2.zero); k.Q(v, v + 1, v + 2, v + 3); }
                // A raised frame round the opening, striped by wear.
                var ring = new List<Vector3> { p + r * sd * (hw + 1.9f) + n * 0.1f, p + r * sd * (hw + 1.9f) + Y * 5.5f + n * 0.1f, p + r * sd * (hw - 2.2f) + Y * 8.6f + n * 0.1f, p + Y * 9.2f + n * 0.1f }; for (int i = 0; i < 3; i++) { Vector3 d = ring[i + 1] - ring[i]; Quaternion q = Quaternion.LookRotation(n, d.normalized); y.Box(ring[i], q, new Vector3(0.34f, d.magnitude + 0.1f, 0.3f), 0.03f, 1, true); }
            }
            s.Static("Portal", "Portals", k, m, true); s.Static("Portal_frame", "Portals", y, band, true);
        }

        private static void Ribs(Material m)
        {
            int part = 0; var k = new MeshKit(); for (double u = 200; u < 1756; u += 7.5) { if (Hall(u)) continue; Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); foreach (int sd in new[] { -1, 1 }) { Vector3 P(float x, float y) => p + r * sd * (hw + x) + Y * y; var o = new[] { P(1.72f, 0.95f), P(1.72f, 5.36f), P(-2.2f, 8.34f), P(-hw, 8.95f) }; for (int i = 0; i < 3; i++) { Vector3 d = o[i + 1] - o[i]; k.Box(o[i], Quaternion.LookRotation(f, d.normalized), new Vector3(0.5f, d.magnitude + 0.12f, 0.55f), 0.05f, 1, true); } } if (k.P.Count > 5000) { s.Static("Ribs_" + part++, "Bore", k, m, true, 0.004f); k = new MeshKit(); } } s.Static("Ribs_" + part, "Bore", k, m, true, 0.004f);
        }

        private static void Halls(Material steel, Material yellow)
        {
            var k = new MeshKit(); var y = new MeshKit(); int part = 0; for (double u = 4; u < s.T.Length; u += 9)
            {
                if (!Hall(u - 1) || !Hall(u + 1)) continue; Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); Quaternion q = Quaternion.LookRotation(f);
                foreach (int sd in new[] { -1, 1 }) { Vector3 c = p + r * sd * (hw + Side - 0.35f); foreach (float w in new[] { -0.26f, 0.26f }) k.Box(c + r * w, q, new Vector3(0.05f, Tall, 0.46f), 0.006f); k.Box(c, q, new Vector3(0.5f, Tall, 0.04f), 0.006f); k.Box(c - r * sd * 0.6f + Y * 11.4f, q, new Vector3(0.8f, 0.5f, 0.3f), 0.03f, 1, true); y.Box(c - r * sd * 0.35f, q, new Vector3(0.08f, 1.5f, 0.55f), 0.01f); }
                Venue.Lattice(k, p - r * (hw + Side) + Y * (Tall - 0.9f), p + r * (hw + Side) + Y * (Tall - 0.9f), 1.25f, 0.06f, 1.7f); if (k.P.Count > 9000) { s.Static("Hall_steel_" + part++, "Halls", k, steel, true); k = new MeshKit(); }
            }
            s.Static("Hall_steel_" + part, "Halls", k, steel, true); s.Static("Hall_yellow", "Halls", y, yellow, false); foreach (int sd in new[] { -1, 1 }) s.Strip("Crane_beam", steel, new[] { new Vector2(Side - 1.4f, 11.9f), new Vector2(Side - 1.4f, 12.7f), new Vector2(Side - 0.9f, 12.7f), new Vector2(Side - 0.9f, 11.9f), new Vector2(Side - 1.4f, 11.9f) }, sd, true, HallAt);
            // Travelling cranes across the halls.
            var c1 = new MeshKit(); var hook = new MeshKit(); float W = 2 * (17 + Side) - 2.6f; foreach (float z in new[] { -1.5f, 1.5f }) c1.Box(new Vector3(0, 12.8f, z), I, new Vector3(W, 1.5f, 0.7f), 0.03f, 1, true); foreach (float x in new[] { -W / 2, W / 2 }) c1.Box(new Vector3(x, 12.75f, 0), I, new Vector3(0.9f, 0.9f, 5.2f), 0.04f, 1, true); hook.Box(new Vector3(9, 14.2f, 0), I, new Vector3(2.6f, 1.2f, 3.6f), 0.05f, 1, true); foreach (float z in new[] { -0.2f, 0.2f }) hook.Tube(new[] { new Vector3(9, 14, z), new Vector3(9, 9.6f, z) }, 0.02f, 4, false); hook.Box(new Vector3(9, 9, 0), I, new Vector3(0.6f, 0.8f, 0.35f), 0.08f, 1, true); hook.Tube(new[] { new Vector3(9, 9, 0), new Vector3(9, 8.7f, 0), new Vector3(9.18f, 8.5f, 0), new Vector3(9, 8.3f, 0), new Vector3(8.82f, 8.45f, 0) }, 0.07f, 8); for (float x = -W / 2; x < W / 2; x += 2) hook.Tube(new[] { new Vector3(x, 14.3f, 1.9f), new Vector3(x, 15.3f, 1.9f) }, 0.025f, 4); hook.Tube(new[] { new Vector3(-W / 2, 15.3f, 1.9f), new Vector3(W / 2, 15.3f, 1.9f) }, 0.025f, 5);
            GameObject crane = Kit.Made("Hall_crane", 0.004f, (c1, Mats.Plain("Crane_paint", new Color(0.55f, 0.36f, 0.05f), 0, 0.45f, 0.7f, 0.1f, 0.4f)), (hook, Mats.Plain("Crane_dark", new Color(0.1f, 0.1f, 0.11f), 0.3f, 0.4f, 0.5f))); foreach (double u in new[] { 96.0, 1846, 905, 1090 }) { Vector3 p = s.At(u, 0, out Vector3 f, out _, out _); s.Put(crane, "Halls", p, Quaternion.LookRotation(f)); }
            // Control rooms look out over the halls.
            var room = new MeshKit(); var frame = new MeshKit(); foreach ((double u, int sd) in new[] { (60.0, 1), (1890.0, 1), (1000.0, 1), (150.0, -1) }) { Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); Vector3 w = r * sd, o = p + w * (hw + Side - 1.6f) + Y * 5; Quaternion q = Quaternion.LookRotation(-w); room.Face(o - f * 9 + Y * 0.9f, f * 18, Y * 2.2f, -w); frame.Box(o + w * 0.8f - Y * 0.1f, q, new Vector3(18.6f, 0.95f, 1.7f), 0.04f, 1, true); frame.Box(o + w * 0.8f + Y * 3.1f, q, new Vector3(18.6f, 0.4f, 1.7f), 0.04f, 1, true); for (int i = 0; i <= 6; i++) frame.Box(o - f * (9 - i * 3) + Y * 0.85f, q, new Vector3(i % 6 == 0 ? 0.5f : 0.12f, 2.3f, 0.18f), 0.01f); foreach (float e in new[] { -7f, 7f }) frame.Box(o + f * e + w * 0.8f - Y * 5, q, new Vector3(0.4f, 5, 0.4f), 0.03f); }
            Material glass = Mats.Make("Control_room", "Room"); glass.SetTexture("_InteriorMap", Mats.Tex("Assets/Art/Interiors/Interiors_BC")); glass.SetVector("_RoomSize", new Vector4(3, 2.2f, 4, 0)); glass.SetFloat("_LitShare", 1); glass.SetFloat("_Nits", 220); s.Static("Control_rooms", "Halls", room, glass, false); s.Static("Control_frames", "Halls", frame, steel, true);
        }

        /// <summary>A pipe that follows the road.</summary>
        private static void Pipe(int side, float d, float y, float r, Material m, Func<int, bool> where, int sides = 12, float flange = 12)
        {
            const int chunk = 40; int n = s.T.N; for (int c = 0; c * chunk < n; c++)
            {
                var k = new MeshKit(); var pts = new List<Vector3>(); void End() { if (pts.Count > 1) k.Tube(pts, r, sides, false); pts.Clear(); }
                for (int i = 0; i <= chunk && c * chunk + i <= n; i++) { int at = (c * chunk + i) % n; if (!where(at)) { End(); continue; } Sample q = s.T.Samples[at]; Vector3 p = SimSpace.Beside(q, side * (q.W + d)) + Y * y; pts.Add(p); if (flange > 0 && (int)(at * s.T.Ds / flange) != (int)((at + 1) * s.T.Ds / flange)) { Vector3 f = new Vector3(-(float)q.Tx, 0, (float)q.Tz); k.Tube(new[] { p - f * 0.06f, p + f * 0.06f }, r * 1.35f, sides); } } End(); s.Static("Pipe", "Pipes", k, m, true, 0.006f);
            }
        }
        private static void Pipes()
        {
            Material galv = Mats.Surface("Pipe_galv", "Metal009", 0.9f, true, new Color(0.5f, 0.5f, 0.5f), 0.1f, 0.6f, 0.4f), red = Mats.Plain("Pipe_red", new Color(0.32f, 0.045f, 0.035f), 0, 0.5f, 0.6f, 0.1f, 0.3f), green = Mats.Plain("Pipe_green", new Color(0.12f, 0.22f, 0.16f), 0, 0.45f, 0.6f, 0.1f, 0.3f), lag = Mats.Surface("Pipe_lagging", "Metal009", 0.7f, true, new Color(0.72f, 0.72f, 0.70f), 0.1f, 0.5f, 0.3f, 0.7f, 0.8f), rust = Mats.Surface("Pipe_rust", "rusty_metal_04", 1.1f, true, new Color(0.7f, 0.62f, 0.56f), 0.3f, 0.5f), cable = Mats.Plain("Cable", new Color(0.035f, 0.035f, 0.04f), 0, 0.35f, 0.4f);
            bool T(int i) => !HallAt(i); Pipe(1, 1.32f, 4.55f, 0.24f, lag, T, 14); Pipe(1, 1.5f, 3.95f, 0.13f, red, T); Pipe(1, 1.55f, 3.6f, 0.09f, green, T, 10, 6); Pipe(-1, 1.4f, 4.4f, 0.16f, rust, T); Pipe(-1, 1.5f, 3.98f, 0.11f, galv, T, 10); Pipe(-1, -3.4f, 7.7f, 0.42f, lag, T, 18, 9); Pipe(1, -4.6f, 8.0f, 0.2f, red, T, 12); Pipe(1, Side - 0.75f, 8.8f, 0.4f, lag, HallAt, 16, 9); Pipe(-1, Side - 0.7f, 9.4f, 0.28f, rust, HallAt, 14, 9); Pipe(-1, Side - 0.6f, 4.0f, 0.12f, red, HallAt, 10, 9);
            foreach (float o in new[] { -0.12f, 0, 0.12f, 0.22f }) Pipe(-1, 1.45f + o, 2.98f, 0.035f, cable, T, 6, 0); s.Strip("Cable_tray", galv, new[] { new Vector2(1.72f, 2.92f), new Vector2(1.18f, 2.92f), new Vector2(1.18f, 3.02f) }, -1, false, T);
        }

        private static void Lights(Material steel)
        {
            // Strip lights where the wall meets the roof; sodium further down, where the older part is.
            GameObject tube = Tube("Strip_white", new Color(1, 0.95f, 0.86f), 7000, steel), sod = Tube("Strip_sodium", new Color(1, 0.55f, 0.17f), 5200, steel); int k = 0;
            for (double u = 203; u < 1754; u += 7.5, k++)
            {
                if (Hall(u)) continue; bool old = u > 560 && u < 1420; Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); if (s.Chance(0.06)) continue;
                foreach (int sd in new[] { -1, 1 }) { Vector3 at = p + r * sd * (hw - 0.6f) + Y * 7.0f; s.Put(old ? sod : tube, "Lamps", at, Quaternion.LookRotation(f, (-r * sd * 0.6f + Y * 0.8f).normalized)); }
                if (k % 2 == 0) { int sd = k % 4 == 0 ? 1 : -1; Light l = s.Spot("Lamps", p + r * sd * (hw - 1.0f) + Y * 6.8f, (-r * sd * 0.62f - Y).normalized, s.R(21000, 25000), old ? s.R(2000, 2200) : s.R(3900, 4400), 160, 34, false, 50, 0.6f); s.Lamps.Add(l); }
            }
            var bell = new MeshKit(); var lens = new MeshKit(); bell.Tube(new[] { new Vector3(0, 0, 0), new Vector3(0, 0.25f, 0), new Vector3(0, 0.5f, 0) }, 0.36f, 18, false, 0.4f); bell.Tube(new[] { new Vector3(0, 0.5f, 0), new Vector3(0, 0.85f, 0) }, 0.13f, 12); lens.Tube(new[] { new Vector3(0, 0.05f, 0), new Vector3(0, 0.06f, 0) }, 0.31f, 18); GameObject bay = Kit.Made("High_bay", 0.003f, (bell, steel), (lens, Mats.Glow("High_bay", new Color(1, 0.9f, 0.76f), 24000)));
            for (double u = 9; u < s.T.Length; u += 18) { if (!Hall(u)) continue; Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw); foreach (float d in new[] { -0.72f, 0f, 0.72f }) { Vector3 at = p + r * d * (hw + 8) + Y * (Tall - 2.6f); s.Put(bay, "Lamps", at, I); if (d == 0) continue; Light l = s.Spot("Lamps", at, Vector3.down, 62000, u > 800 && u < 1200 ? 3000 : 4000, 128, 34, false, 45, 0.6f); s.Lamps.Add(l); } }
        }
        private static GameObject Tube(string name, Color c, float nits, Material steel) { var b = new MeshKit(); var g = new MeshKit(); b.Box(new Vector3(0, 0, 0), I, new Vector3(0.24f, 0.09f, 1.65f), 0.02f, 1, true); foreach (float x in new[] { -0.055f, 0.055f }) g.Tube(new[] { new Vector3(x, -0.03f, -0.76f), new Vector3(x, -0.03f, 0.76f) }, 0.022f, 8); foreach (float z in new[] { -0.8f, 0.8f }) b.Box(new Vector3(0, -0.06f, z), I, new Vector3(0.2f, 0.07f, 0.05f), 0.01f, 1, true); return Kit.Made(name, 0.004f, (b, steel), (g, Mats.Glow(name, c, nits))); }

        /// <summary>The reactor pool: clear water over racks that glow blue.</summary>
        private static void Pool(Material floor, Material yellow, Material steel)
        {
            Vector3 p = s.At(1000, 0, out Vector3 f, out Vector3 r, out float hw); Vector3 w = -r, c = p + w * (hw + 9.6f); Quaternion q = Quaternion.LookRotation(w); const float L = 26, D = 9; var curb = new MeshKit(); var tile = new MeshKit(); var glow = new MeshKit(); var rack = new MeshKit(); var rail = new MeshKit(); var water = new MeshKit();
            Vector3 P(float x, float y, float z) => c + q * new Vector3(x, y, z); foreach (float e in new[] { -1f, 1f }) { curb.Box(P(0, 0, e * D / 2), q, new Vector3(L + 0.8f, 1.15f, 0.4f), 0.03f); curb.Box(P(e * L / 2, 0, 0), q, new Vector3(0.4f, 1.15f, D), 0.03f); tile.Face(P(-L / 2, -7, e * D / 2), q * X * L, Y * 7.9f, q * Z * -e); tile.Face(P(e * L / 2, -7, -D / 2), q * Z * D, Y * 7.9f, q * X * -e); }
            tile.Face(P(-L / 2, -7, -D / 2), q * X * L, q * Z * D, Y); for (int x = 0; x < 11; x++) for (int z = 0; z < 4; z++) { Vector3 o = P(-L / 2 + 3 + x * 2, -7, -D / 2 + 1.6f + z * 2); rack.Box(o, q, new Vector3(1.5f, 3.4f, 1.5f), 0.05f); if (x > 1 && x < 9) for (int a = 0; a < 9; a++) glow.Tube(new[] { o + q * new Vector3((a % 3 - 1) * 0.45f, 3.38f, (a / 3 - 1) * 0.45f), o + q * new Vector3((a % 3 - 1) * 0.45f, 3.6f, (a / 3 - 1) * 0.45f) }, 0.14f, 10); }
            water.QuadM(P(-L / 2, 0.55f, -D / 2), q * X * L, q * Z * D); foreach (float y in new[] { 1.75f, 2.25f }) foreach (float e in new[] { -1f, 1f }) rail.Tube(new[] { P(-L / 2 - 0.2f, y, e * (D / 2 + 0.05f)), P(L / 2 + 0.2f, y, e * (D / 2 + 0.05f)) }, 0.024f, 6); for (float x = -L / 2; x <= L / 2 + 0.1f; x += 2) foreach (float e in new[] { -1f, 1f }) rail.Tube(new[] { P(x, 1.1f, e * (D / 2 + 0.05f)), P(x, 2.27f, e * (D / 2 + 0.05f)) }, 0.024f, 6);
            // The bridge that carries the fuel handling mast.
            foreach (float x in new[] { -4.4f, -2.8f }) curb.Box(P(x, 1.2f, 0), q, new Vector3(0.25f, 0.5f, D + 1), 0.02f, 1, true); rack.Box(P(-3.6f, 1.7f, 1), q, new Vector3(1.4f, 2.1f, 1.4f), 0.05f, 1, true); rack.Tube(new[] { P(-3.6f, 7.4f, 1), P(-3.6f, -2.6f, 1) }, 0.16f, 12);
            s.Static("Pool_curb", "Pool", curb, floor); s.Static("Pool_tile", "Pool", tile, Mats.Surface("Pool_steel", "concrete_tiles_02", 2, true, new Color(0.75f, 0.8f, 0.85f), 0, 0.1f), false); s.Static("Pool_racks", "Pool", rack, steel, false); s.Static("Pool_rail", "Pool", rail, yellow); s.Static("Pool_glow", "Pool", glow, Mats.Glow("Cherenkov", new Color(0.1f, 0.42f, 1f), 1500), false);
            Material surf = Mats.Make("Pool_water", "CarGlass"); surf.SetColor("_BaseColor", new Color(0.01f, 0.03f, 0.05f)); surf.SetFloat("_Alpha", 0.16f); surf.SetFloat("_Smudges", 0); surf.SetFloat("_Smoothness", 0.98f); s.Static("Pool_water", "Pool", water, surf, false);
            foreach (float x in new[] { -8f, -2.6f, 2.6f, 8f }) s.Point("Pool", P(x, -1.6f, 0), 30000, 6500, 22, new Color(0.12f, 0.45f, 1f), 1);
        }

        private static void Turbines(Material yellow)
        {
            // Generator sets on plinths: ribbed casings, end shields, a steam pipe over the top.
            var body = new MeshKit(); var grey = new MeshKit(); var plinth = new MeshKit(); void Ring(float z0, float z1, float r) => body.Tube(new[] { new Vector3(0, 3, z0), new Vector3(0, 3, z1) }, r, 28); Ring(-7, -2.4f, 1.75f); Ring(-2.2f, 2.6f, 2.1f); Ring(2.8f, 4.4f, 1.3f); Ring(4.4f, 7, 1.6f); for (float z = -6.7f; z < 6.9f; z += 0.62f) { float r = z < -2.4f ? 1.75f : z < 2.6f ? 2.1f : z < 4.4f ? 1.3f : 1.6f; grey.Tube(new[] { new Vector3(0, 3, z - 0.05f), new Vector3(0, 3, z + 0.05f) }, r + 0.09f, 28); }
            grey.Tube(new[] { new Vector3(0, 3, 7), new Vector3(0, 3, 9.2f) }, 0.4f, 16); grey.Box(new Vector3(0, 0.9f, 9), I, new Vector3(1.8f, 2.9f, 1.6f), 0.08f); grey.Tube(new[] { new Vector3(-1.2f, 0.8f, -4), new Vector3(-2.2f, 3, -4), new Vector3(-1.9f, 5.4f, -4), new Vector3(0, 6.1f, -4), new Vector3(1.9f, 5.4f, -4), new Vector3(2.2f, 3, -4), new Vector3(1.4f, 0.8f, -4) }, 0.36f, 14); plinth.Box(Vector3.zero, I, new Vector3(5.4f, 0.95f, 21), 0.06f); foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -5.5f, 0f, 5.5f }) grey.Box(new Vector3(x * 1.3f, 0.9f, z), I, new Vector3(0.5f, 1.4f, 1.2f), 0.04f); foreach (float z in new[] { -9.8f, 9.8f }) foreach (float x in new[] { -2.4f, 2.4f }) grey.Tube(new[] { new Vector3(x, 0.9f, z), new Vector3(x, 2, z) }, 0.025f, 6);
            GameObject set = Kit.Made("Generator_set", 0.005f, (body, Mats.Plain("Generator_paint", new Color(0.16f, 0.27f, 0.29f), 0, 0.55f, 0.6f, 0.1f, 0.35f)), (grey, Mats.Plain("Generator_grey", new Color(0.3f, 0.31f, 0.32f), 0.4f, 0.5f, 0.6f)), (plinth, Mats.Surface("Hall_floor", "concrete_floor_worn_001", 3.4f, true, new Color(0.75f, 0.75f, 0.74f), 0.4f, 0.6f)));
            foreach (double u in new[] { 26.0, 58, 90, 122, 160, 1800, 1834, 1868, 1902, 1934, 876, 940, 1064, 1120 }) { int sd = u > 800 && u < 1200 ? 1 : -1; Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw) + r * sd * (hw + 8.2f); s.Put(set, "Turbines", p, Quaternion.LookRotation(f)); }
        }
        private static void Props()
        {
            GameObject P(string id) => Kit.Prop(id, 0.012f); var things = new[] { P("Barrel_01"), P("wooden_crate_01"), P("hand_truck"), P("utility_box_01"), P("cardboard_box_01"), P("Barrel_01") }; GameObject u1 = P("utility_box_02"), gen = P("portable_generator"), duct = Kit.Prop("security_camera_01", 0.012f);
            for (int i = 0; i < 170; i++) { double u = s.R(0, (float)s.T.Length); bool h = Hall(u); int sd = s.Pick(-1, 1); Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); if (h) { bool taken = u > 970 && u < 1030 && sd < 0; if (taken) continue; Vector3 b = p + r * sd * (hw + s.R(12.8f, 15.6f)); for (int k = 0, n = s.Rnd.Next(1, 5); k < n; k++) s.Put(s.Pick(things), "Props", b + f * s.R(-1.6f, 1.6f) + r * sd * s.R(-0.6f, 0.6f) + Y * 0.02f, Quaternion.Euler(0, s.R(0, 360), 0)); if (s.Chance(0.15)) s.Put(gen, "Props", b + f * 3.5f, Quaternion.LookRotation(-r * sd)); } else if (s.Chance(0.5)) s.Put(s.Chance(0.6) ? u1 : duct, "Props", p + r * sd * (hw + (1.45f)) + Y * 0.95f, Quaternion.LookRotation(-r * sd), 0.7f); }
        }
    }
}
