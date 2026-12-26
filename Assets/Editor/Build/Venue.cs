using System;
using System.Collections.Generic;
using Overdrive.Game;
using Overdrive.Sim;
using UnityEngine;

namespace Overdrive.EditorTools
{
    /// <summary>What permanent circuits have: walls, catch fences, grandstands with people, floodlight masts, lattice steel.</summary>
    public static class Venue
    {
        /// <summary>A concrete wall with a painted face, along the edge.</summary>
        public static void Wall(this TrackScene s, Material m, float h = 1.05f, float d = 0.3f, float thick = 0.32f, int side = 0, Func<int, bool> where = null, string name = "Wall") =>
            s.Strip(name, m, new[] { new Vector2(d, -0.05f), new Vector2(d, h - 0.03f), new Vector2(d + 0.03f, h), new Vector2(d + thick - 0.03f, h), new Vector2(d + thick, h - 0.03f), new Vector2(d + thick, -0.3f) }, side, true, where);

        public static Material Mesh(string name, float metres, Color c)
        {
Material o = Mats.Make(name, "SurfaceCutout"); o.SetTexture("_BaseMap", Mats.Tex("Assets/Art/Trackside/Chainlink_BC")); o.SetFloat("_World", 0); o.SetVector("_Tiling", new Vector4(1 / metres, 1 / metres, 0, 0)); o.SetColor("_BaseColor", c); o.SetFloat("_Dither", 1); o.SetFloat("_Metallic", 0.5f); o.SetFloat("_Smoothness", 0.5f); o.SetFloat("_Grime", 0.2f); o.SetFloat("_Leaks", 0); return o;
        }
        /// <summary>Debris fence on curved posts, standing behind the wall.</summary>
        public static void CatchFence(this TrackScene s, int side, float d, float y0, Func<int, bool> where = null, float h = 3.6f)
        {
            s.Strip("Catch_fence", Mesh("Catch_mesh", 0.5f, new Color(0.8f, 0.8f, 0.8f)), new[] { new Vector2(d, y0), new Vector2(d, y0 + h * 0.75f), new Vector2(d - 0.5f, y0 + h) }, side, false, where);
            var k = new MeshKit(); int part = 0; Material steel = Mats.Surface("Galvanised", "Metal009", 1, true, new Color(0.5f, 0.51f, 0.52f), 0.1f, 0.4f);
            for (double u = 0; u < s.T.Length - 1; u += 4)
            {
                if (where != null && !where((int)(u / s.T.Ds) % s.T.N)) continue; Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw); r *= side; p += r * (hw + d + 0.07f); k.Tube(new[] { p, p + Vector3.up * (y0 + h * 0.75f), p - r * 0.5f + Vector3.up * (y0 + h) }, 0.045f, 6);
                Vector3 q = s.At(u + 4, 0, out _, out Vector3 r1, out float hw1); q += r1 * side * (hw1 + d + 0.04f); p -= r * 0.03f; foreach (float y in new[] { 0.6f, 1.4f, 2.2f }) k.Tube(new[] { p + Vector3.up * (y0 + y), q + Vector3.up * (y0 + y) }, 0.011f, 3, false);
                if (k.P.Count > 6000) { s.Static($"Fence_posts_{side}_{part++}", "Catch_fence", k, steel, true, 0.012f); k = new MeshKit(); }
            }
            s.Static($"Fence_posts_{side}_{part}", "Catch_fence", k, steel, true, 0.012f);
        }

        /// <summary>A square lattice boom from a to b.</summary>
        public static void Lattice(MeshKit k, Vector3 a, Vector3 b, float w, float tube, float step = 0, float taper = 1)
        {
            Vector3 f = (b - a).normalized, x = Vector3.Cross(f, Mathf.Abs(f.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, y = Vector3.Cross(x, f); Vector3[] o = { x + y, x - y, -x - y, -x + y }; float L = (b - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(L / (step > 0 ? step : w * 1.1f))); Vector3 P(int j, float t) => Vector3.Lerp(a, b, t) + o[j & 3] * (w / 2 * Mathf.Lerp(1, taper, t));
            for (int j = 0; j < 4; j++) { k.Tube(new[] { P(j, 0), P(j, 1) }, tube, 6); for (int i = 0; i < n; i++) k.Tube(new[] { P(i % 2 == 0 ? j : j + 1, (float)i / n), P(i % 2 == 0 ? j + 1 : j, (i + 1f) / n) }, tube * 0.55f, 4, false); }
        }

        private static void Paint(MeshKit k, int from, int cx, int cy) { for (int i = from; i < k.P.Count; i++) k.U[i] = new Vector2((cx + 0.5f) / 8, 1 - (cy + 0.5f) / 8); }
        /// <summary>Somebody watching. Seen from thirty metres and more.</summary>
        public static void Person(MeshKit k, Vector3 at, float yaw, bool stand, System.Random r, MeshKit far = null)
        {
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); Quaternion q = Quaternion.Euler(0, yaw + R(-24, 24), 0); float s = R(0.92f, 1.08f), hip = stand ? 0.86f : 0.45f; Vector3 T(float x, float y, float z) => at + q * new Vector3(x * s, y * s, z * s); int n = k.P.Count, legs = r.Next(8);
            if (stand) { foreach (float x in new[] { -0.1f, 0.1f }) k.Tube(new[] { T(x, 0, 0), T(x, hip, 0) }, 0.075f, 5, false); }
            else foreach (float x in new[] { -0.1f, 0.1f }) k.Tube(new[] { T(x, 0, -0.44f), T(x, 0.46f, -0.42f), T(x, 0.5f, 0) }, 0.075f, 5, false);
            Paint(k, n, legs, 5); n = k.P.Count; float lean = stand ? 0 : R(-0.12f, 0.05f); int cx = r.Next(8), cy = r.Next(5); if (far != null) { int m = far.P.Count; far.Tube(new[] { T(0, stand ? 0.1f : hip - 0.1f, stand ? 0 : -0.12f), T(0, hip + 0.58f, lean) }, 0.2f, 4, false, 0.7f); Paint(far, m, cx, cy); m = far.P.Count; far.Tube(new[] { T(0, hip + 0.56f, lean), T(0, hip + 0.86f, lean) }, 0.1f, 4, true, 0.8f); Paint(far, m, legs, 6); }
            k.Tube(new[] { T(0, hip - 0.04f, 0), T(0, hip + 0.3f, lean * 0.5f), T(0, hip + 0.5f, lean), T(0, hip + 0.6f, lean) }, 0.185f, 7, true, 0.62f);
            bool up = r.NextDouble() < 0.1; foreach (float x in new[] { -1f, 1f }) k.Tube(new[] { T(x * 0.18f, hip + 0.5f, lean), up ? T(x * 0.3f, hip + 0.75f, lean - 0.1f) : T(x * 0.26f, hip + 0.24f, lean - 0.06f), up ? T(x * 0.24f, hip + 1.05f, lean - 0.12f) : T(x * 0.1f, hip + 0.16f, lean - 0.32f) }, 0.05f, 4, false);
            Paint(k, n, cx, cy); n = k.P.Count; k.Tube(new[] { T(0, hip + 0.56f, lean), T(0, hip + 0.66f, lean - 0.01f), T(0, hip + 0.8f, lean - 0.01f) }, 0.088f, 7, true, 0.9f); Paint(k, n, r.Next(8), 6); n = k.P.Count; k.Tube(new[] { T(0, hip + 0.76f, lean + 0.015f), T(0, hip + 0.86f, lean + 0.015f) }, 0.097f, 7, true, 0.7f); Paint(k, n, r.Next(8), 7);
        }

        /// <summary>One bay of a covered stand, 12 m wide. It faces -Z; the rows climb towards +Z.</summary>
        public static GameObject Stand(int v, float full, Color seats, float glow, bool roof = true, int rows = 18)
        {
            const float W = 12, D = 0.82f, H = 0.44f, F = 1.9f; var con = new MeshKit(); var seat = new MeshKit(); var steel = new MeshKit(); var crowd = new MeshKit(); var less = new MeshKit(); var sheet = new MeshKit(); var lamp = new MeshKit(); var rnd = new System.Random(50 + v); Quaternion I = Quaternion.identity; Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; float top = F + rows * H, deep = rows * D;
            con.Face(new Vector3(W / 2, -0.4f, 0), -X * W, Y * (F + 1.35f), -Z); con.QuadM(new Vector3(-W / 2, F + 0.95f, 0), X * W, Z * 0.2f); con.QuadM(new Vector3(-W / 2, F, 0.2f), X * W, Y * 0.95f); con.QuadM(new Vector3(-W / 2, F, 0.2f), X * W, Z * 1.2f);
            for (int i = 0; i < rows; i++)
            {
                float y = F + (i + 1) * H, z = 1.4f + i * D; con.Face(new Vector3(W / 2, y - H, z), -X * W, Y * H, -Z, null, 0.5f, 0.9f); con.QuadM(new Vector3(-W / 2, y, z), X * W, Z * D, 1, 0.6f);
                for (int c = 0; c < 22; c++)
                {
                    float x = -W / 2 + 0.32f + c * 0.52f; if (c == 10 || c == 11) continue; var p = new Vector3(x, y + 0.42f, z + 0.42f); int n = seat.P.Count; seat.QuadM(p - X * 0.22f - Z * 0.02f, X * 0.44f, Z * 0.36f); seat.QuadM(p + X * 0.22f + Z * 0.32f, -X * 0.44f, Y * 0.36f + Z * 0.06f); seat.QuadM(p - X * 0.22f + Z * 0.33f, X * 0.44f, Y * 0.36f + Z * 0.06f); seat.Face(p + X * 0.22f - Z * 0.02f - Y * 0.06f, -X * 0.44f, Y * 0.06f, -Z);
                    if (rnd.NextDouble() < full * (0.75 + 0.5 * Mathf.PerlinNoise(c * 0.21f + v * 9, i * 0.3f))) Person(crowd, new Vector3(x, y, z + (rnd.NextDouble() < 0.12 ? 0.18f : 0.52f)), 0, rnd.NextDouble() < 0.12, rnd, less);
                }
            }
            var ads = new MeshKit(); for (int i = 0; i < 2; i++) { int brand = (v * 2 + i) % 7; float t = 1 - (brand + 1) / 8f; ads.Face(new Vector3(W / 2 - 0.1f - i * 6, F - 0.35f, -0.03f), -X * 5.8f, Y * 1.15f, -Z, new Rect(0, t + 0.004f, 1, 0.117f)); }
            float back = 1.4f + deep + 1.6f; con.QuadM(new Vector3(-W / 2, top, 1.4f + deep), X * W, Z * 1.6f); con.Face(new Vector3(W / 2, top, back), -X * W, Y * 2.6f, -Z, null, 0.6f); con.Face(new Vector3(-W / 2, -0.4f, back + 0.2f), X * W, Y * (top + 3), Z);
            foreach (float sx in new[] { -1f, 1f }) for (int i = 0; i < rows; i++) { float z = 1.4f + i * D; if (sx < 0) con.QuadM(new Vector3(-W / 2, -0.4f, z + D), -Z * D, Y * (F + (i + 1) * H + 0.4f)); else con.QuadM(new Vector3(W / 2, -0.4f, z), Z * D, Y * (F + (i + 1) * H + 0.4f)); }
            for (float x = -W / 2 + 0.02f; x < W / 2; x += 1.5f) steel.Tube(new[] { new Vector3(x, F + 0.95f, 0.1f), new Vector3(x, F + 1.5f, 0.1f) }, 0.02f, 5); steel.Tube(new[] { new Vector3(-W / 2, F + 1.5f, 0.1f), new Vector3(W / 2, F + 1.5f, 0.1f) }, 0.025f, 6, false);
            if (roof)
            {
                float ry = top + 5.6f, front = -1.5f, rise = 1.6f; Vector3 R(float z) => new Vector3(0, ry + rise * Mathf.InverseLerp(back, front, z), z);
                foreach (float x in new[] { -W / 2 + 0.25f }) { steel.Box(new Vector3(x, -0.4f, back + 0.5f), I, new Vector3(0.4f, ry + 1.6f, 0.5f), 0.02f); steel.Tube(new[] { new Vector3(x, ry + 1.2f, back + 0.5f), R((back + front) / 2) + X * x + Y * 0.75f, R(front) + X * x + Y * 0.1f }, 0.16f, 8, true, 0.7f); for (int i = 0; i < 9; i++) { float t = i / 9f, t2 = (i + 1) / 9f; Vector3 lo = R(Mathf.Lerp(back, front, t)) + X * x, hi = Vector3.Lerp(new Vector3(x, ry + 1.2f, back + 0.5f), R(front) + X * x + Y * 0.1f, t2) + Y * 0.3f * Mathf.Sin(t2 * 3.1f); steel.Tube(new[] { lo, hi }, 0.05f, 5, false); } steel.Tube(new[] { R(back) + X * x, R(front) + X * x }, 0.12f, 8); }
                Vector3 a = R(front), b = R(back); sheet.QuadM(b - X * W / 2 + Y * 0.12f, a - b, X * W); sheet.QuadM(a - X * W / 2 - Y * 0.02f, b - a, X * W); sheet.Face(a + X * W / 2 - Y * 0.5f - Z * 0.02f, -X * W, Y * 0.75f, -Z);
                for (int i = 0; i < 5; i++) { float z = Mathf.Lerp(back - 1, front + 1.5f, i / 4f); steel.Box(R(z) - Y * 0.2f, I, new Vector3(W, 0.16f, 0.1f), 0.01f, 1, true); }
                foreach (float z in new[] { front + 2, front + 7.5f }) foreach (float x in new[] { -3f, 3f }) { Vector3 p = R(z) + X * x - Y * 0.34f; steel.Box(p, I, new Vector3(1.3f, 0.1f, 0.2f), 0.01f, 1, true); lamp.QuadM(p + new Vector3(-0.6f, -0.012f, 0.08f), X * 1.2f, -Z * 0.16f); }
            }
            Material grey = Mats.Surface("Stand_concrete", "concrete_wall_006", 3.2f, true, new Color(0.8f, 0.8f, 0.79f), 0.6f, 0.5f, 0.4f), dark = Mats.Plain("Stand_steel", new Color(0.32f, 0.34f, 0.36f), 0.2f, 0.45f, 0.4f), plastic = Mats.Plain("Stand_seat_" + ColorUtility.ToHtmlStringRGB(seats), seats, 0, 0.5f, 0.35f), tin = Mats.Surface("Stand_roof", "CorrugatedSteel005", 2.2f, true, new Color(0.75f, 0.76f, 0.78f), 0.2f, 0.4f, 0.3f), people = Trackside.Print("Crowd", "Crowd_BC", 0.2f, 0.2f);
            var parts = new List<(MeshKit, Material)> { (con, grey), (seat, plastic), (steel, dark), (ads, Trackside.Print("Hoardings", "Hoardings_BC")) }; if (roof) { parts.Add((sheet, tin)); parts.Add((lamp, Mats.Glow("Stand_lamp_" + (int)glow, new Color(1, 0.93f, 0.82f), Mathf.Max(glow, 20)))); }
            string name = $"Stand3_{v}_{(int)(full * 100)}_{rows}_{(roof ? 1 : 0)}_{ColorUtility.ToHtmlStringRGB(seats)}_{(int)glow}"; return crowd.I.Count > 0 ? Kit.MadeTwo(name, 0.01f, 0.32f, (crowd, people), (less, people), parts.ToArray()) : Kit.Made(name, 0.01f, parts.ToArray());
        }

        /// <summary>A floodlight on a tall steel pole, facing +Z.</summary>
        public static GameObject Mast(float h, float nits, int cols = 5, int rows = 3)
        {
            var k = new MeshKit(); var g = new MeshKit(); Quaternion I = Quaternion.identity, tip = Quaternion.Euler(38, 0, 0); k.Tube(new[] { new Vector3(0, -0.5f, 0), new Vector3(0, h * 0.5f, 0), new Vector3(0, h + 1.5f, 0) }, 0.34f, 14, true, 0.5f); k.Box(new Vector3(0, -0.2f, 0), I, new Vector3(1.4f, 0.5f, 1.4f), 0.05f);
            for (int r = 0; r < rows; r++) { float y = h + r * 0.95f; k.Tube(new[] { new Vector3(-cols * 0.47f, y, 0.28f), new Vector3(cols * 0.47f, y, 0.28f) }, 0.06f, 6); for (int c = 0; c < cols; c++) { var p = new Vector3((c - (cols - 1) / 2f) * 0.92f, y, 0.55f); k.Box(p - tip * Vector3.up * 0.33f, tip, new Vector3(0.74f, 0.66f, 0.2f), 0.05f, 1, true); g.Quad(p + tip * new Vector3(0.31f, -0.27f, 0.104f), tip * new Vector3(-0.62f, 0, 0), tip * new Vector3(0, 0.54f, 0), new Rect(0, 0, 1, 1)); } }
            foreach (float x in new[] { -0.7f, 0.7f }) k.Tube(new[] { new Vector3(x, h - 0.3f, 0.2f), new Vector3(x, h + rows * 0.95f - 0.4f, 0.2f) }, 0.05f, 6); k.Box(new Vector3(0, h - 0.95f, 0.2f), I, new Vector3(cols * 0.9f, 0.06f, 0.9f), 0.01f, 1, true);
            return Kit.Made($"Mast_{(int)h}_{cols}x{rows}_{(int)nits}", 0.002f, (k, Mats.Surface("Mast_galv", "Metal009", 1.4f, true, new Color(0.45f, 0.46f, 0.47f), 0.1f, 0.4f, 0.4f)), (g, nits > 0 ? Mats.Glow("Flood_" + (int)nits, new Color(1, 0.96f, 0.9f), nits) : Mats.Plain("Flood_off", new Color(0.3f, 0.31f, 0.32f), 0.6f, 0.85f, 0.1f)));
        }
        /// <summary>Container-sized boxes, for paddocks, docks and yards. 0 is 20 feet long, 1 is 40.</summary>
        public static GameObject Container(int size, int colour)
        {
            Color[] c = { new Color(0.33f, 0.10f, 0.07f), new Color(0.08f, 0.13f, 0.23f), new Color(0.56f, 0.55f, 0.51f), new Color(0.11f, 0.20f, 0.15f), new Color(0.48f, 0.22f, 0.09f), new Color(0.27f, 0.28f, 0.29f), new Color(0.16f, 0.27f, 0.31f), new Color(0.24f, 0.13f, 0.09f) }; float L = size == 0 ? 6.06f : 12.19f, W = 2.44f, H = 2.59f; var wall = new MeshKit(); var frame = new MeshKit(); Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; const float e = 0.06f;
            // Corrugated sides as real folds, so light catches them.
            void Fold(Vector3 o, Vector3 along, Vector3 up, Vector3 n, float len) { int k = Mathf.RoundToInt(len / 0.28f); float s = len / k; for (int i = 0; i < k; i++) { float[] t = { 0, 0.26f, 0.5f, 0.76f, 1 }; float[] d = { 0, 0, -0.036f, -0.036f, 0 }; for (int j = 0; j < 4; j++) { Vector3 a = o + along * ((i + t[j]) * s) + n * d[j], b = o + along * ((i + t[j + 1]) * s) + n * d[j + 1]; wall.Face(a, b - a, up, n, new Rect((i + t[j]) * s, 0, (t[j + 1] - t[j]) * s, up.magnitude)); } } }
            Fold(new Vector3(W / 2 - 0.01f, 0.16f, L / 2 - e), -Z, Y * (H - 0.28f), X, L - 2 * e); Fold(new Vector3(-W / 2 + 0.01f, 0.16f, -L / 2 + e), Z, Y * (H - 0.28f), -X, L - 2 * e); Fold(new Vector3(-W / 2 + e, 0.16f, L / 2 - 0.02f), X, Y * (H - 0.28f), Z, W - 2 * e); wall.QuadM(new Vector3(-W / 2, H - 0.02f, -L / 2), X * W, Z * L);
            wall.Face(new Vector3(W / 2 - e, 0.14f, -L / 2 + 0.05f), -X * (W - 2 * e), Y * (H - 0.24f), -Z);
            Quaternion I = Quaternion.identity; foreach (float x in new[] { -1f, 1f }) { foreach (float z in new[] { -1f, 1f }) frame.Box(new Vector3(x * (W / 2 - 0.07f), 0, z * (L / 2 - 0.07f)), I, new Vector3(0.15f, H, 0.15f), 0.012f, 1, true); frame.Box(new Vector3(x * (W / 2 - 0.04f), 0.03f, 0), I, new Vector3(0.1f, 0.15f, L - 0.2f), 0.01f, 1, true); frame.Box(new Vector3(x * (W / 2 - 0.04f), H - 0.12f, 0), I, new Vector3(0.09f, 0.1f, L - 0.2f), 0.01f, 1, true); }
            foreach (float z in new[] { -1f, 1f }) { frame.Box(new Vector3(0, 0.03f, z * (L / 2 - 0.05f)), I, new Vector3(W - 0.2f, 0.13f, 0.1f), 0.01f, 1, true); frame.Box(new Vector3(0, H - 0.13f, z * (L / 2 - 0.05f)), I, new Vector3(W - 0.2f, 0.11f, 0.1f), 0.01f, 1, true); }
            foreach (float x in new[] { -0.85f, -0.35f, 0.35f, 0.85f }) { frame.Tube(new[] { new Vector3(x, 0.1f, -L / 2 - 0.02f), new Vector3(x, H - 0.1f, -L / 2 - 0.02f) }, 0.018f, 6); frame.Box(new Vector3(x + 0.12f, 1.05f, -L / 2 - 0.04f), I, new Vector3(0.28f, 0.04f, 0.03f), 0.006f, 1, true); } frame.Box(new Vector3(0, 0.14f, -L / 2 + 0.03f), I, new Vector3(0.03f, H - 0.26f, 0.05f), 0.004f);
            Color t0 = c[colour % c.Length]; Material side = Mats.Surface("Container_" + colour % c.Length, "blue_metal_plate", 2.4f, false, Color.Lerp(t0, Color.white, 0.12f) * 1.1f, 0.1f, 0.85f, 1.1f, 0.5f, 0.7f, 0); side.SetTexture("_BaseMap", Mats.Tex("Assets/Art/Trackside/Container_BC")); side.SetVector("_Tiling", new Vector4(1 / 12.2f, 1 / 2.6f, 0, 0)); side.SetTexture("_NormalMap", null); side.SetColor("_GrimeColor", new Color(0.13f, 0.07f, 0.045f)); Material edge = Mats.Surface("Container_edge_" + colour % c.Length, null, 1, true, t0 * 0.8f, 0.1f, 0.7f, 0.6f, 1, 0.45f, 0);
            var flat = new MeshKit(); flat.Face(new Vector3(W / 2 - 0.02f, 0.14f, L / 2), -Z * L, Y * (H - 0.2f), X); flat.Face(new Vector3(-W / 2 + 0.02f, 0.14f, -L / 2), Z * L, Y * (H - 0.2f), -X); flat.Face(new Vector3(-W / 2, 0.14f, L / 2 - 0.03f), X * W, Y * (H - 0.2f), Z); flat.Face(new Vector3(W / 2, 0.14f, -L / 2 + 0.05f), -X * W, Y * (H - 0.2f), -Z); flat.QuadM(new Vector3(-W / 2, H - 0.02f, -L / 2), X * W, Z * L);
            return Kit.MadeTwo($"Container3_{size}_{colour % c.Length}", 0.004f, 0.10f, (wall, side), (flat, side), (frame, edge));
        }
        /// <summary>A pipe that follows the road.</summary>
        public static void Pipe(this TrackScene s, int side, float d, float y, float r, Material m, Func<int, bool> where, int sides = 12, float flange = 12)
        {
            const int chunk = 40; int n = s.T.N; for (int c = 0; c * chunk < n; c++)
            {
                var k = new MeshKit(); var pts = new List<Vector3>(); void End() { if (pts.Count > 1) k.Tube(pts, r, sides, false); pts.Clear(); }
                for (int i = 0; i <= chunk && c * chunk + i <= n; i++) { int at = (c * chunk + i) % n; if (!where(at)) { End(); continue; } Sample q = s.T.Samples[at]; Vector3 p = SimSpace.Beside(q, side * (SimSpace.Half(q) + d)) + Vector3.up * y; pts.Add(p); if (flange > 0 && (int)(at * s.T.Ds / flange) != (int)((at + 1) * s.T.Ds / flange)) { Vector3 f = new Vector3(-(float)q.Tx, 0, (float)q.Tz); k.Tube(new[] { p - f * 0.06f, p + f * 0.06f }, r * 1.35f, sides); } } End(); s.Static("Pipe", "Pipes", k, m, true, 0.006f);
            }
        }
        /// <summary>A shape turned on a lathe. The profile is (radius, height), from the bottom up.</summary>
        public static void Lathe(MeshKit k, Vector3 at, IList<Vector2> o, int sides, Quaternion? turn = null)
        {
            Quaternion q = turn ?? Quaternion.identity; int row = sides + 1, b = k.P.Count; float along = 0; for (int j = 0; j < o.Count; j++) { if (j > 0) along += (o[j] - o[j - 1]).magnitude; Vector2 d = o[Mathf.Min(j + 1, o.Count - 1)] - o[Mathf.Max(j - 1, 0)]; for (int i = 0; i <= sides; i++) { float a = i * Mathf.PI * 2 / sides; var w = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); k.V(at + q * (w * o[j].x + Vector3.up * o[j].y), q * (w * d.y - Vector3.up * d.x).normalized, new Vector2(a * Mathf.Max(o[0].x, 0.3f), along)); } }
            for (int j = 0; j < o.Count - 1; j++) for (int i = 0; i < sides; i++) { int a = b + j * row + i; Vector3 n = Vector3.Cross(k.P[a + row] - k.P[a], k.P[a + row + 1] - k.P[a]); if (n.sqrMagnitude < 1e-9f) n = Vector3.Cross(k.P[a + row + 1] - k.P[a], k.P[a + 1] - k.P[a]); if (Vector3.Dot(n, k.N[a] + k.N[a + row]) > 0) k.Q(a, a + row, a + row + 1, a + 1); else k.Q(a, a + 1, a + row + 1, a + row); }
        }
    }
}
