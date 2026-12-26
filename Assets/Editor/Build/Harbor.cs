using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>Harbor Nine: a working container port under a grey sky, an hour after rain.</summary>
    public static class Harbor
    {
        private const float Quay = -62, Sea = -2.7f; private static TrackScene s; private static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; private static readonly Quaternion I = Quaternion.identity;
        private static bool Water(float x, float z, float grow = 0) => x < Quay + grow || z > 505 - grow || (x > 292 - grow && x < 398 + grow && z > 236 - grow);
        public static string Build()
        {
            Kit.Forget(); Kit.Override = null; s = new TrackScene("harbor-nine"); s.Info.wetness = 0.38f;
            Material road = Nature.Road("Road_harbor", "Asphalt026C", "Asphalt025C", 0, null, Color.white, 4, 0.3f, 0.03f, new Color(0.3f, 0.29f, 0.27f)); road.SetFloat("_Puddles", 0.5f); road.SetColor("_BaseTint", new Color(0.85f, 0.86f, 0.88f)); road.SetFloat("_Rubber", 1.2f); s.Road(road);
            Material yard = Mats.Surface("Yard", "concrete_floor_worn_001", 6.5f, true, new Color(0.62f, 0.62f, 0.61f), 0.7f, 0.7f), tar = Mats.Surface("Yard_tar", "asphalt_02", 3.3f, true, new Color(0.85f, 0.85f, 0.85f), 0.6f, 0.6f), cap = Mats.Surface("Quay_cap", "concrete_wall_006", 3.4f, true, new Color(0.7f, 0.7f, 0.68f), 0.7f, 0.8f, 0.7f), yellow = Painted("Quay_yellow", "PaintedMetal001", 1.2f, true, new Color(0.72f, 0.46f, 0.06f), 0.2f, 0.8f, 0.5f, 0.6f, 0.8f, 0);
            s.Ground(tar, 190, 8, (x, z, c, y) => Water(x, z, -6) ? -9 : y, 0.1f);
            var sea = new MeshKit(); for (int i = -6; i < 6; i++) for (int j = -6; j < 6; j++) sea.QuadM(new Vector3(330 + i * 700, Sea, 130 + j * 700), X * 700, Z * 700); GameObject w = s.Static("Sea", "Sea", sea, SeaWater(), false);
            QuayEdge(new Vector3(Quay, 0, -420), new Vector3(Quay, 0, 505), X, cap, yellow); QuayEdge(new Vector3(292, 0, 505), new Vector3(292, 0, 236), -X, cap, yellow); QuayEdge(new Vector3(292, 0, 236), new Vector3(398, 0, 236), -Z, cap, yellow); QuayEdge(new Vector3(398, 0, 236), new Vector3(398, 0, 505), X, cap, yellow); QuayEdge(new Vector3(Quay, 0, 505), new Vector3(292, 0, 505), -Z, cap, yellow); QuayEdge(new Vector3(398, 0, 505), new Vector3(880, 0, 505), -Z, cap, yellow);
            // Concrete slabs where the lorries and stacks stand.
            var pad = new MeshKit(); void Pad(float x0, float z0, float x1, float z1) => pad.QuadM(new Vector3(x0, 0.0f, z0), X * (x1 - x0), Z * (z1 - z0)); Pad(Quay + 9, -330, -24, 440); s.Static("Pad", "Ground", pad, yard, false);
            Material wall = Mats.Surface("Port_wall", "concrete_wall_006", 2.8f, true, new Color(0.82f, 0.82f, 0.80f), 0.6f, 0.8f, 0.6f); bool Tyres(double u, int side) => s.Outside(u, side, 6) > 0.016f; foreach (int sd in new[] { -1, 1 }) s.Wall(wall, 0.95f, 0.3f, 0.34f, sd, i => !Tyres(i * s.T.Ds, sd), "Port_wall"); s.TyreWalls(Tyres); s.Chevrons(0.011f, 0.9f, 1.25f); s.Hoardings(0.25f, 0.1f, 0.75f, 0.12f, Tyres); foreach (int sd in new[] { -1, 1 }) { int q = sd; s.CatchFence(sd, 1.1f, 0, i => (i / 60 + (q > 0 ? 1 : 0)) % 3 != 0, 2.7f); }
            var taken = new List<Bounds>(); Cranes(); Ship(new Vector3(Quay - 19, Sea, 40), 236, 31); Ship(new Vector3(345, Sea, 420), 150, 23, true); Sheds(taken); Stacks(taken); Props(); Lamps(); s.Gantry(1500);
            Material hill = Nature.Soil("Harbor_land", "leafy_grass", new Color(0.55f, 0.6f, 0.48f), 5, "forest_leaves_02", new Color(0.4f, 0.45f, 0.35f), 9, "dark_rock", Color.white, 11, 0.6f);
            s.Horizon(hill, 480, 5200, (x, z, r) => { float land = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-60, 500, x + z * -0.25f + 80)), far = Mathf.InverseLerp(2300, 4200, r); return Mathf.Lerp(-14, -0.6f + Nature.Noise(x, z, 500) * 60 * Mathf.InverseLerp(700, 2600, r), land) + far * (Nature.Ridge(x, z, 1900) * 330 * Mathf.Lerp(0.5f, 1, land)); });
            Light sun = s.Daylight("kloofendal_overcast_puresky", 235, 48, 3800, 6200, 13500, 220, 6); s.Fog(1500, 8, 220, new Color(0.96f, 0.98f, 1), 0.3f, 160); s.Camera(12.4f, 0.8f, 4, 10, 2); s.Reflections(95, 40, 40); s.Probes(3, 27, 18); return s.Save();
        }
        /// <summary>Paint with the wear of the photo but not its colour.</summary>
        private static Material Painted(string name, string tex, float m, bool world, Color c, float por, float grime, float leaks, float normal, float smooth, float metal) { Material x = Mats.Surface(name, tex, m, world, c, por, grime, leaks, normal, smooth, metal); x.SetTexture("_BaseMap", null); x.SetFloat("_Macro", 0.3f); return x; }
        public static Material SeaWater() { Material m = Mats.Make("Sea", "Water"); m.SetTexture("_NormalMap", Mats.Tex("Assets/Art/Textures/Ice003/Ice003_N")); m.SetFloat("_Waves", 0.55f); m.SetFloat("_Scale", 0.06f); m.SetFloat("_Foam", 0); m.SetColor("_BaseColor", new Color(0.16f, 0.2f, 0.2f)); return m; }

        /// <summary>A quay: cap, wall down into the water, rubber fenders, bollards, a yellow kerb. inland points away from the water.</summary>
        private static void QuayEdge(Vector3 a, Vector3 b, Vector3 inland, Material cap, Material yellow)
        {
            var k = new MeshKit(); var y = new MeshKit(); var rub = new MeshKit(); Vector3 f = (b - a).normalized; float L = (b - a).magnitude; int n = Mathf.CeilToInt(L / 12); float t = L / n; Quaternion q = Quaternion.LookRotation(-inland);
            for (int i = 0; i < n; i++) { Vector3 c = a + f * ((i + 0.5f) * t); k.Box(c + inland * 6 - Y * 7, q, new Vector3(t - 0.03f, 7.06f, 12), 0.03f); y.Box(c + inland * 0.35f + Y * 0.05f, q, new Vector3(t - 0.6f, 0.24f, 0.28f), 0.03f); for (int j = 0; j < 2; j++) { Vector3 p = a + f * ((i + 0.25f + j * 0.5f) * t) - inland * 0.22f; rub.Box(p - Y * 2.9f, q, new Vector3(0.55f, 2.5f, 0.45f), 0.08f); } }
            s.Static("Quay", "Quay", k, cap, false); s.Static("Quay_kerb", "Quay", y, yellow, false); s.Static("Fenders", "Quay", rub, Mats.Plain("Rubber", new Color(0.035f, 0.035f, 0.035f), 0, 0.3f, 0.5f), false);
            var bol = new MeshKit(); bol.Tube(new[] { new Vector3(0, 0, 0), new Vector3(0, 0.3f, 0) }, 0.16f, 14, true, 0.85f); bol.Tube(new[] { new Vector3(0, 0.3f, 0), new Vector3(0, 0.36f, 0), new Vector3(0, 0.44f, 0) }, 0.25f, 14, true, 0.8f); bol.Box(Vector3.zero, I, new Vector3(0.6f, 0.05f, 0.6f), 0.01f); GameObject bollard = Kit.Made("Bollard", 0.012f, (bol, Mats.Surface("Bollard", "rusty_metal_04", 0.9f, true, new Color(0.5f, 0.45f, 0.42f), 0.2f, 0.6f))); for (float d = 8; d < L; d += 18) s.Put(bollard, "Quay", a + f * d + inland * 1.1f + Y * 0.06f, q);
        }

        private static GameObject Sts(int v)
        {
            // Ship-to-shore crane. +Z is the water. Rails 28 m apart.
            var k = new MeshKit(); var dark = new MeshKit(); var glass = new MeshKit(); const float G = 28, W = 17, H = 41; void B(Vector3 a, Vector3 b, float w, float d) { Vector3 f = b - a; k.Box(a, Quaternion.FromToRotation(Y, f.normalized) * (Mathf.Abs(f.normalized.y) > 0.9f ? I : Quaternion.identity), new Vector3(w, f.magnitude, d), 0.04f, 1, true); }
            foreach (float x in new[] { -W / 2, W / 2 })
            {
                foreach (float z in new[] { 0, G }) { B(new Vector3(x, 2.2f, z), new Vector3(x, H, z), 1.3f, 1.5f); for (int i = 0; i < 4; i++) dark.Box(new Vector3(x, 0, z) + X * ((i - 1.5f) * 1.5f), I, new Vector3(1.2f, 0.9f, 0.5f), 0.08f, 1, true); k.Box(new Vector3(x, 0.8f, z), I, new Vector3(6, 1.4f, 1.1f), 0.06f, 1, true); }
                B(new Vector3(x, 13, 0), new Vector3(x, 13, G), 1.1f, 1.6f); B(new Vector3(x, 13.4f, 0.5f), new Vector3(x, H - 1, G * 0.55f), 0.8f, 0.8f); B(new Vector3(x, H, -2), new Vector3(x, H, G + 2), 1.2f, 1.8f); B(new Vector3(x, H + 0.5f, G), new Vector3(x * 0.25f, H + 27, G - 2), 0.8f, 0.8f); B(new Vector3(x, H + 0.5f, 3), new Vector3(x * 0.25f, H + 26.5f, G - 3), 0.55f, 0.55f);
            }
            foreach (float z in new[] { 0, G }) { B(new Vector3(-W / 2, H - 1.2f, z), new Vector3(W / 2, H - 1.2f, z), 1.5f, 1.2f); B(new Vector3(-W / 2, 4, z), new Vector3(W / 2, 4, z), 1.2f, 1.0f); }
            foreach (float x in new[] { -3.2f, 3.2f }) { B(new Vector3(x, H + 1.6f, -18), new Vector3(x, H + 1.6f, G + 52), 0.9f, 2.0f); foreach (float z in new[] { G + 22f, G + 46f }) k.Tube(new[] { new Vector3(x * 0.6f, H + 27, G - 2), new Vector3(x, H + 2.4f, z) }, 0.16f, 6); k.Tube(new[] { new Vector3(x * 0.6f, H + 27, G - 2), new Vector3(x, H + 2.4f, -14) }, 0.14f, 6); for (float z = -17; z < G + 52; z += 2.4f) dark.Tube(new[] { new Vector3(x * 1.35f, H + 2.7f, z), new Vector3(x * 1.35f, H + 3.7f, z) }, 0.03f, 4); dark.Tube(new[] { new Vector3(x * 1.35f, H + 3.7f, -18), new Vector3(x * 1.35f, H + 3.7f, G + 52) }, 0.035f, 5, false); }
            for (float z = -16; z < G + 52; z += 8) B(new Vector3(-3.2f, H + 1.6f, z), new Vector3(3.2f, H + 1.6f, z), 0.5f, 0.7f); B(new Vector3(-3, H + 27, G - 2), new Vector3(3, H + 27, G - 2), 0.8f, 0.8f);
            k.Box(new Vector3(0, H + 2.6f, -10), I, new Vector3(6.5f, 4.6f, 13), 0.08f, 1, true); float tz = v == 0 ? G + 26 : v == 1 ? G + 12 : 12; dark.Box(new Vector3(0, H + 0.1f, tz), I, new Vector3(5.6f, 1.1f, 5.5f), 0.06f, 1, true); glass.Box(new Vector3(2.2f, H - 2.6f, tz + 4), I, new Vector3(2, 2.3f, 2.4f), 0.06f, 1, true); float drop = v == 0 ? 17 : v == 1 ? 27 : 30; k.Box(new Vector3(0, H - drop, tz), I, new Vector3(12, 0.45f, 0.7f), 0.05f, 1, true); foreach (float x in new[] { -2.2f, 2.2f }) foreach (float z in new[] { -0.4f, 0.4f }) dark.Tube(new[] { new Vector3(x, H, tz + z * 3), new Vector3(x * 0.8f, H - drop + 0.4f, tz + z) }, 0.03f, 4, false);
            // Stairs up one leg.
            for (int i = 0; i < 12; i++) { float y0 = 2 + i * 3.1f; bool r = i % 2 == 0; dark.Tube(new[] { new Vector3(-W / 2 - 1.3f, y0, r ? -1.4f : 1.4f), new Vector3(-W / 2 - 1.3f, y0 + 3.1f, r ? 1.4f : -1.4f) }, 0.09f, 4); dark.Box(new Vector3(-W / 2 - 1.3f, y0 + 3.05f, r ? 1.7f : -1.7f), I, new Vector3(1.1f, 0.08f, 0.9f), 0.01f, 1, true); }
            Material paint = v == 1 ? Painted("Crane_red", "PaintedMetal001", 2.6f, true, new Color(0.45f, 0.085f, 0.06f), 0.1f, 0.6f, 0.8f, 0.4f, 0.8f, 0) : Painted("Crane_blue", "PaintedMetal001", 2.6f, true, new Color(0.13f, 0.21f, 0.29f), 0.1f, 0.6f, 0.8f, 0.4f, 0.8f, 0);
            return Kit.Made("Sts_" + v, 0.003f, (k, paint), (dark, Mats.Plain("Crane_dark", new Color(0.1f, 0.1f, 0.11f), 0.3f, 0.4f, 0.5f)), (glass, Mats.Plain("Glass_plain", new Color(0.03f, 0.035f, 0.035f), 0, 0.95f, 0.1f)));
        }
        private static void Cranes()
        {
            var c = new[] { Sts(0), Sts(1), Sts(2) }; float[] z = { -92, -38, 22, 78, 190, 262, 390 }; for (int i = 0; i < z.Length; i++) s.Put(c[i % 3], "Cranes", new Vector3(Quay + 32, 0.05f, z[i]), Quaternion.LookRotation(-X)); s.Put(c[0], "Cranes", new Vector3(398 + 31, 0.02f, 440), Quaternion.LookRotation(-X));
            var rail = new MeshKit(); foreach (float x in new[] { Quay + 32, Quay + 4 }) rail.Box(new Vector3(x, 0.02f, 50), I, new Vector3(0.12f, 0.07f, 830), 0.01f); s.Static("Crane_rails", "Quay", rail, Mats.Plain("Rail_steel", new Color(0.35f, 0.33f, 0.31f), 0.9f, 0.55f, 0.5f), false);
            // Yard cranes on wheels, over the stacks.
            var k = new MeshKit(); var d = new MeshKit(); const float W = 24, H = 21; foreach (float x in new[] { -W / 2, W / 2 }) { foreach (float zz in new[] { -4.5f, 4.5f }) { k.Box(new Vector3(x, 1.6f, zz), I, new Vector3(0.8f, H - 1.6f, 0.9f), 0.04f); foreach (float o in new[] { -1f, 1f }) d.Tube(new[] { new Vector3(x - 0.3f, 0.8f, zz + o), new Vector3(x + 0.3f, 0.8f, zz + o) }, 0.8f, 18); } k.Box(new Vector3(x, 1.5f, 0), I, new Vector3(0.9f, 1.1f, 13), 0.05f, 1, true); } foreach (float zz in new[] { -4.5f, 4.5f }) k.Box(new Vector3(0, H - 0.6f, zz), I, new Vector3(W + 2, 1.7f, 1.0f), 0.05f, 1, true); d.Box(new Vector3(4, H + 1.1f, 0), I, new Vector3(5, 1.6f, 7.5f), 0.05f, 1, true); d.Box(new Vector3(4, H - 9, 0), I, new Vector3(0.7f, 0.4f, 12), 0.04f, 1, true); foreach (float zz in new[] { -2f, 2f }) d.Tube(new[] { new Vector3(4, H, zz), new Vector3(4, H - 8.7f, zz) }, 0.035f, 4, false);
            rtg = Kit.Made("Rtg", 0.004f, (k, Painted("Crane_yellow", "PaintedMetal001", 2.4f, true, new Color(0.60f, 0.38f, 0.06f), 0.1f, 0.6f, 0.8f, 0.4f, 0.8f, 0)), (d, Mats.Plain("Crane_dark", new Color(0.1f, 0.1f, 0.11f), 0.3f, 0.4f, 0.5f)));
        }
        private static GameObject rtg;

        /// <summary>A container ship lying along Z. at: middle of the hull on the waterline.</summary>
        private static void Ship(Vector3 at, float L, float B, bool small = false)
        {
            float D = small ? 7 : 12.5f; var hull = new MeshKit(); var red = new MeshKit(); var white = new MeshKit(); var glass = new MeshKit(); int n = 60; const int m = 7;
            float Half(float t, float y) { float bow = Mathf.InverseLerp(0.80f, 1f, t), stern = Mathf.InverseLerp(0.1f, 0f, t); float flare = Mathf.Lerp(1.55f, 0.85f, Mathf.Clamp01(y)); return B / 2 * (1 - Mathf.Pow(bow, flare * 1.35f) * 0.995f) * (1 - stern * stern * Mathf.Lerp(0.55f, 0.12f, Mathf.Clamp01(y))); }
            foreach (int sd in new[] { -1, 1 }) for (int part = 0; part < 2; part++) { MeshKit k = part == 0 ? red : hull; float y0 = part == 0 ? -2 : 0.9f, y1 = part == 0 ? 0.9f : D; for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) { Vector3 P(int a, int b) { float t = (float)a / n, y = Mathf.Lerp(y0, y1 + (part == 1 && t > 0.88f ? 3.2f * (t > 0.9f ? 1 : (t - 0.88f) * 50) : 0), (float)b / m); float rake = Mathf.InverseLerp(0.94f, 1, t) * Mathf.Max(0, y) * 0.55f; return at + new Vector3(sd * Half(t, y / D), y, (t - 0.5f) * L + rake); } Vector3 A = P(i, j), b0 = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1); Vector3 N = Vector3.Cross(b0 - A, d - A).normalized * 1; if (N.x * sd < 0) N = -N; float u = i * L / n; int o = k.V(A, N, new Vector2(u, A.y)); k.V(b0, N, new Vector2(u + L / n, b0.y)); k.V(c, N, new Vector2(u + L / n, c.y)); k.V(d, N, new Vector2(u, d.y)); k.Q(o, o + 1, o + 2, o + 3); } }
            hull.Face(at + new Vector3(Half(0, 0.5f), 0, -L / 2), -X * 2 * Half(0, 0.5f), Y * D, -Z); white.QuadM(at + new Vector3(-B / 2 * 0.98f, D - 0.9f, -L / 2 + 1), X * B * 0.98f, Z * L * 0.86f);
            float bz = small ? -L * 0.36f : -L * 0.26f, bh = small ? 13 : 24; Vector3 br = at + new Vector3(0, D - 1, bz); white.Box(br, I, new Vector3(B * 0.88f, bh, 11), 0.15f); white.Box(br + Y * bh, I, new Vector3(B * 1.04f, 3.1f, 8.5f), 0.12f, 1, true); glass.Box(br + Y * (bh + 1.1f), I, new Vector3(B * 1.045f, 1.15f, 8.56f), 0.02f, 1, true); for (float y = 2; y < bh - 1.5f; y += 2.9f) for (float x = -B * 0.38f; x < B * 0.4f; x += 2.3f) foreach (float z in new[] { -5.52f, 5.52f }) glass.Box(br + new Vector3(x, y, z), I, new Vector3(0.75f, 0.85f, 0.05f), 0.02f, 1, true);
            white.Box(br + new Vector3(0, bh + 3.1f, 0), I, new Vector3(1.2f, 8, 1.2f), 0.05f); hull.Box(br + new Vector3(0, 0, small ? -9 : -14), I, new Vector3(7, bh + 3, 7), 0.4f); foreach (float x in new[] { -3f, 3f }) white.Tube(new[] { br + new Vector3(x, bh + 7, 0), br + new Vector3(-x, bh + 7, 0) }, 0.1f, 5);
            s.Static("Hull", "Ship", hull, Painted("Hull_" + (small ? "green" : "blue"), "PaintedMetal001", 5, false, small ? new Color(0.06f, 0.17f, 0.13f) : new Color(0.045f, 0.075f, 0.14f), 0.1f, 0.5f, 0.9f, 0.4f, 0.75f, 0)); s.Static("Hull_red", "Ship", red, Painted("Hull_red", "PaintedMetal001", 4, false, new Color(0.30f, 0.05f, 0.035f), 0.1f, 0.9f, 0.6f, 0.5f, 0.6f, 0)); s.Static("Bridge", "Ship", white, Painted("Ship_white", "PaintedMetal001", 4, true, new Color(0.72f, 0.72f, 0.70f), 0.1f, 0.4f, 0.3f, 0.4f, 0.8f, 0)); s.Static("Bridge_glass", "Ship", glass, Mats.Plain("Glass_plain", new Color(0.03f, 0.035f, 0.035f), 0, 0.95f, 0.1f), false);
            int across = Mathf.FloorToInt((B - 1.5f) / 2.5f); for (float z = -L / 2 + 10; z < L * 0.36f; z += 13.2f) { if (Mathf.Abs(z - bz) < 14 || (z < bz && small)) continue; int high = s.Rnd.Next(small ? 1 : 3, small ? 4 : 7); for (int x = 0; x < across; x++) { int h = Mathf.Max(0, high - (s.Chance(0.25) ? s.Rnd.Next(1, 3) : 0)); for (int y = 0; y < h; y++) if (y >= h - 2 || x == 0 || x == across - 1) s.Put(Venue.Container(1, s.Rnd.Next(8)), "Ship", at + new Vector3((x - (across - 1) / 2f) * 2.5f, D - 0.4f + y * 2.6f, z + 6.5f), s.Chance(0.5) ? I : Quaternion.Euler(0, 180, 0)); } }
            foreach (float z in new[] { -0.46f, -0.3f, 0.3f, 0.44f }) { var rope = new MeshKit(); Vector3 a = at + new Vector3(Half(z + 0.5f, 1), D + (z > 0.4f ? 2 : 0), z * L), b = new Vector3(small ? 398 : Quay + 1.1f, 0.4f, at.z + z * L * 1.12f + (z > 0 ? 14 : -14)); if (small) b.z = Mathf.Min(b.z, 500); var pts = new List<Vector3>(); for (int i = 0; i <= 10; i++) { float t = i / 10f; pts.Add(Vector3.Lerp(a, b, t) - Y * 5 * t * (1 - t)); } rope.Tube(pts, 0.06f, 5, false); s.Static("Rope", "Ship", rope, Mats.Plain("Rope", new Color(0.35f, 0.31f, 0.24f), 0, 0.2f)); }
        }

        private static bool Free(List<Bounds> taken, Vector3 c, float w, float d, float road)
        {
            var b = new Bounds(c, new Vector3(w, 50, d)); foreach (Bounds o in taken) if (o.Intersects(b)) return false; if (Water(c.x - w / 2, c.z, 7) || Water(c.x + w / 2, c.z, 7) || Water(c.x, c.z + d / 2, 7)) return false;
            for (float x = -0.5f; x <= 0.5f; x += 0.25f) for (float z = -0.5f; z <= 0.5f; z += 0.25f) if (s.Clear(c + new Vector3(x * w, 0, z * d)) < road) return false; return true;
        }
        private static void Sheds(List<Bounds> taken)
        {
            Material[] tin = { Mats.Surface("Shed_grey", "corrugated_iron_02", 3.2f, true, new Color(0.78f, 0.8f, 0.82f), 0.2f, 0.6f, 0.9f), Mats.Surface("Shed_blue", "CorrugatedSteel005", 3, true, new Color(0.30f, 0.42f, 0.52f), 0.2f, 0.6f, 0.9f), Mats.Surface("Shed_cream", "CorrugatedSteel005", 3, true, new Color(0.72f, 0.68f, 0.56f), 0.2f, 0.7f, 1f) }; Material brick = Mats.Surface("Shed_brick", "red_brick", 2.4f, true, new Color(0.8f, 0.78f, 0.75f), 0.6f, 0.5f, 0.6f), roofM = Mats.Surface("Shed_roof", "CorrugatedSteel005", 3.4f, true, new Color(0.45f, 0.46f, 0.47f), 0.2f, 0.7f, 0.2f), trim = Mats.Plain("Shed_trim", new Color(0.16f, 0.17f, 0.18f), 0.2f, 0.4f, 0.4f), glass = Mats.Plain("Glass_plain", new Color(0.03f, 0.035f, 0.035f), 0, 0.95f, 0.1f); GameObject door = Kit.Prop("rollershutter_door", 0.01f), ac = Kit.Prop("exterior_aircon_unit", 0.012f);
            void Shed(Vector3 c, float w, float d, float h, bool ridgeX, int v)
            {
                taken.Add(new Bounds(c, new Vector3(w + 9, 50, d + 9))); MeshKit a = s.Bin(tin[v], c), b = s.Bin(brick, c), r = s.Bin(roofM, c), t = s.Bin(trim, c), g = s.Bin(glass, c); float up = 0.16f * (ridgeX ? d : w) / 2; Vector3 o = c + new Vector3(-w / 2, -0.3f, -d / 2); var faces = new[] { (o + X * w, -X, w, -Z), (o, Z, d, -X), (o + Z * d, X, w, Z), (o + X * w + Z * d, -Z, d, X) };
                foreach ((Vector3 p, Vector3 al, float len, Vector3 nrm) in faces)
                {
                    b.Face(p, al * len, Y * 1.6f, nrm, null, 0.6f); a.Face(p + Y * 1.6f, al * len, Y * (h - 1.6f), nrm); bool gable = ridgeX == (Mathf.Abs(al.z) > 0.5f); if (gable) { Vector3 l = p + Y * h, m = l + al * len / 2 + Y * up, e = l + al * len; int i0 = a.V(l, nrm, Vector2.zero); a.V(e, nrm, Vector2.zero); a.V(m, nrm, Vector2.zero); a.I.AddRange(new[] { i0, i0 + 1, i0 + 2 }); }
                    Quaternion q = Quaternion.LookRotation(nrm); for (float x = 6; x < len - 5; x += 11) { Vector3 at = p + al * x + Y * 0.3f; if (s.Chance(0.75)) { s.Put(door, "Sheds", at + nrm * 0.05f, q, 1.25f); t.Box(at + nrm * 0.1f + Y * 3.6f, q, new Vector3(4.6f, 0.14f, 1.4f), 0.02f, 1, true); } else { g.Box(at + Y * 1.9f, q, new Vector3(2.6f, 1.3f, 0.08f), 0.01f, 1, true); t.Box(at + Y * 1.8f, q, new Vector3(2.8f, 0.1f, 0.2f), 0.01f, 1, true); if (s.Chance(0.4)) s.Put(ac, "Sheds", at + Y * 3.6f + nrm * 0.25f, q); } g.Box(at + Y * (h - 2.4f), q, new Vector3(5.4f, 1.1f, 0.06f), 0.01f, 1, true); t.Tube(new[] { at + al * 4.6f + nrm * 0.12f, at + al * 4.6f + nrm * 0.12f + Y * (h - 0.2f) }, 0.07f, 6, false); }
                    t.Box(p + al * len / 2 + Y * (h - 0.15f), q, new Vector3(len + 0.5f, 0.3f, 0.5f), 0.03f, 1, true);
                }
                Vector3 T = c + Y * (h - 0.25f); if (ridgeX) { r.QuadM(T + new Vector3(-w / 2 - 0.4f, 0, -d / 2 - 0.4f), X * (w + 0.8f), new Vector3(0, up, d / 2 + 0.4f)); r.QuadM(T + new Vector3(w / 2 + 0.4f, 0, d / 2 + 0.4f), -X * (w + 0.8f), new Vector3(0, up, -d / 2 - 0.4f)); } else { r.QuadM(T + new Vector3(-w / 2 - 0.4f, 0, d / 2 + 0.4f), -Z * (d + 0.8f), new Vector3(w / 2 + 0.4f, up, 0)); r.QuadM(T + new Vector3(w / 2 + 0.4f, 0, -d / 2 - 0.4f), Z * (d + 0.8f), new Vector3(-w / 2 - 0.4f, up, 0)); }
            }
            int made = 0; for (int i = 0; i < 1500 && made < 20; i++) { bool lx = s.Chance(0.5); float w = lx ? s.R(38, 74) : s.R(20, 30), d = lx ? s.R(20, 30) : s.R(38, 74); var c = new Vector3(s.R(30, 850), 0, s.R(-360, 430)); float cl = s.Clear(c); if (cl > 75 || !Free(taken, c, w, d, 11)) continue; Shed(c, w, d, s.R(8, 12.5f), lx, s.Rnd.Next(3)); made++; }
        }
        private static void Stacks(List<Bounds> taken)
        {
            // Blocks of six rows, four boxes deep, with lanes for the yard cranes between.
            int cranes = 0; for (float x = -20; x < 860; x += 31) for (float z = -350; z < 480; z += 57)
                {
                    var c = new Vector3(x, 0, z); if (!Free(taken, c, 17, 51, 7.5f)) { for (int q = 0; q < 6; q++) for (int l = 0; l < 4; l++) { var p = new Vector3(x + (q - 2.5f) * 2.62f, 0.02f, z + (l - 1.5f) * 12.7f); if (!Free(taken, p, 2.6f, 12.5f, 6.5f)) continue; Pile(p, s.Rnd.Next(0, 4)); } continue; }
                    int high = s.Rnd.Next(2, 6); for (int q = 0; q < 6; q++) for (int l = 0; l < 4; l++) { int own = Mathf.Clamp(high - s.Rnd.Next(0, 3), 0, 5); bool rim = q == 0 || q == 5 || l == 0 || l == 3; Pile(new Vector3(x + (q - 2.5f) * 2.62f, 0.02f, z + (l - 1.5f) * 12.7f), own, rim ? 0 : Mathf.Max(0, high - 3)); } if (cranes < 9 && s.Chance(0.4)) { s.Put(rtg, "Cranes", new Vector3(x + 2, 0, z + s.R(-16, 16)), I); cranes++; }
                }
            void Pile(Vector3 p, int h, int from = 0) { if (s.Clear(p) > 130) return; for (int i = from; i < h; i++) { Quaternion t = s.Chance(0.5) ? I : Quaternion.Euler(0, 180, 0); if (s.Chance(0.25)) { foreach (float o in new[] { -3.07f, 3.07f }) s.Put(Venue.Container(0, s.Rnd.Next(8)), "Stacks", p + Y * (i * 2.6f) + Z * o, t); } else s.Put(Venue.Container(1, s.Rnd.Next(8)), "Stacks", p + Y * (i * 2.6f) + new Vector3(s.R(-0.03f, 0.03f), 0, s.R(-0.05f, 0.05f)), t); } }
        }
        private static void Props()
        {
            GameObject P(string id) => Kit.Prop(id, 0.012f); var things = new[] { P("Barrel_01"), P("wooden_crate_01"), P("Barrel_01"), P("plastic_crate_02"), P("hand_truck"), P("cardboard_box_01") }; GameObject gen = P("portable_generator"), util = P("utility_box_01"), buoy = P("ocean_buoy");
            for (int i = 0; i < 150; i++) { double u = s.R(0, (float)s.T.Length); int sd = s.Pick(-1, 1); Vector3 b = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw) + r * sd * (hw + s.R(2.0f, 5)); if (s.Clear(b) < 1.8f || Water(b.x, b.z, 3)) continue; if (s.Chance(0.15)) { s.Put(s.Chance(0.5) ? gen : util, "Props", b + Y * -0.06f, Quaternion.LookRotation(-r * sd)); continue; } for (int k = 0, n = s.Rnd.Next(2, 7); k < n; k++) { Vector3 q = b + f * s.R(-1.8f, 1.8f) + r * sd * s.R(0, 1.8f); s.Put(s.Pick(things), "Props", q - Y * 0.06f, Quaternion.Euler(0, s.R(0, 360), 0), s.R(0.95f, 1.1f)); } }
            foreach (Vector3 p in new[] { new Vector3(-140, Sea, 130), new Vector3(-190, Sea, 300), new Vector3(-120, Sea, 430), new Vector3(330, Sea, 560) }) s.Put(buoy, "Sea", p - Y * 0.3f, Quaternion.Euler(s.R(-6, 6), s.R(0, 360), s.R(-6, 6)), 1.4f);
            GameObject bar = Kit.Prop("concrete_road_barrier_02", 0.01f, Kit.Nodes("concrete_road_barrier_02")[0]); for (float z = -300; z < 430; z += 3.1f) if (Mathf.PerlinNoise(z * 0.03f, 5) > 0.5f) s.Put(bar, "Props", new Vector3(-27.3f, 0, z), Quaternion.Euler(0, 90 + s.R(-3, 3), 0));
        }
        private static void Lamps()
        {
            GameObject mast = Venue.Mast(28, 0, 4, 2); for (double u = 40; u < s.T.Length; u += 120) { int sd = (int)(u / 120) % 2 == 0 ? 1 : -1; for (int t = 0; t < 2; t++, sd = -sd) { Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw) + r * sd * (hw + 4.5f); if (Water(p.x, p.z, 3) || s.Clear(p) < 3.5f) continue; s.Put(mast, "Masts", p, Quaternion.LookRotation(-r * sd)); break; } }
        }
    }
}
