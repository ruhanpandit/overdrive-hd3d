using System;
using System.Collections.Generic;
using Overdrive.Sim;
using UnityEngine;

namespace Overdrive.EditorTools
{
    /// <summary>Open country, shared by the outdoor tracks: soil, verges, guard rails, scattered plants and rocks, hills on the horizon, power lines.</summary>
    public static class Nature
    {
        public static float Noise(float x, float z, float metres, int octaves = 4)
        {
            float a = 0.5f, f = 1 / metres, v = 0; for (int i = 0; i < octaves; i++) { v += a * Mathf.PerlinNoise(x * f + 31.7f * i + 400, z * f + 17.3f * i + 700); a *= 0.5f; f *= 2.07f; } return v / (1 - Mathf.Pow(0.5f, octaves));
        }
        /// <summary>Sharp-topped noise for mountains, 0 to 1.</summary>
        public static float Ridge(float x, float z, float metres, int octaves = 5)
        {
            float a = 0.5f, f = 1 / metres, v = 0, w = 1; for (int i = 0; i < octaves; i++) { float n = 1 - Mathf.Abs(2 * Mathf.PerlinNoise(x * f + 11.9f * i + 300, z * f + 23.1f * i + 900) - 1); n *= n * w; w = Mathf.Clamp01(n * 1.7f); v += n * a; a *= 0.5f; f *= 2.13f; } return v;
        }
        public static Material Soil(string name, string a, Color ta, float ma, string b, Color tb, float mb, string rock, Color tr, float mr, float share, float patch = 0.03f)
        {
            Material m = Mats.Make(name, "Ground"); void T(string p, string t, string suf) => m.SetTexture(p, Mats.Tex($"Assets/Art/Textures/{t}/{t}{suf}"));
            T("_BaseMap", a, "_BC"); T("_NormalMap", a, "_N"); T("_MaskMap", a, "_M"); T("_AltMap", b, "_BC"); T("_AltNormal", b, "_N"); T("_RockMap", rock, "_BC"); T("_RockNormal", rock, "_N");
            m.SetColor("_BaseColor", ta); m.SetColor("_AltColor", tb); m.SetColor("_RockColor", tr); m.SetFloat("_Tiling", 1 / ma); m.SetFloat("_AltTiling", 1 / mb); m.SetFloat("_RockTiling", 1 / mr); m.SetFloat("_AltShare", share); m.SetFloat("_PatchScale", patch); return m;
        }
        public static Material Road(string name, string a, string b, float shoulder, string side, Color sideTint, int lanes, float wear, float dust, Color dustColor)
        {
            Material m = Mats.Make(name, "Road"); void T(string p, string t) => m.SetTexture(p, Mats.Tex("Assets/Art/Textures/" + t)); T("_BaseMap", $"{a}/{a}_BC"); T("_NormalMap", $"{a}/{a}_N"); T("_MaskMap", $"{a}/{a}_M"); T("_WornBase", $"{b}/{b}_BC"); T("_WornNormal", $"{b}/{b}_N"); T("_WornMask", $"{b}/{b}_M"); T("_LineMap", "Leaking004/Leaking004_BC");
            m.SetFloat("_Crossings", 0); m.SetColor("_BaseTint", new Color(1.55f, 1.5f, 1.45f)); m.SetFloat("_Lanes", lanes); m.SetFloat("_Wear", wear); m.SetFloat("_Rubber", 0.85f); m.SetFloat("_Tiling", 0.34f); m.SetFloat("_WornTiling", 0.3f); m.SetFloat("_Dust", dust); m.SetColor("_DustColor", dustColor); m.SetFloat("_Shoulder", shoulder); m.SetFloat("_EdgeInset", shoulder + 0.9f); if (side != null) { T("_ShoulderMap", $"{side}/{side}_BC"); T("_ShoulderNormal", $"{side}/{side}_N"); m.SetColor("_ShoulderTint", sideTint); m.SetFloat("_ShoulderTiling", 0.4f); }
            return m;
        }

        /// <summary>The ground next to the road, falling away under the terrain so the two always meet.</summary>
        public static void Verge(this TrackScene s, Material m, float drop = 1.1f, float width = 9) => s.Strip("Verge", m, new[] { new Vector2(-0.02f, -0.01f), new Vector2(1.6f, -0.04f), new Vector2(width * 0.55f, -0.22f), new Vector2(width, -drop) }, 0, false);

        /// <summary>A steel guard rail on posts, both sides.</summary>
        public static void Rail(this TrackScene s, Func<int, int, bool> where = null, float d = 0.42f, bool twin = false, Color? tint = null)
        {
            Material steel = Mats.Surface("Guard_rail" + (tint != null ? "_" + s.Def.Id : ""), "Metal009", 1.3f, true, tint ?? new Color(0.52f, 0.53f, 0.53f), 0.1f, 0.55f, 0.6f, 0.6f, 0.75f), post = Mats.Surface("Guard_post", "Metal009", 1, true, new Color(0.4f, 0.4f, 0.4f), 0.1f, 0.7f, 0.7f);
            foreach (int side in new[] { -1, 1 })
            {
                foreach (float y in twin ? new[] { 0.42f, 0.86f } : new[] { 0.45f })
                {
                    Vector2 P(float x, float h) => new Vector2(d + x, y + h); s.Strip($"Rail_{(int)(y * 100)}", steel, new[] { P(0.03f, 0), P(0, 0.03f), P(0, 0.075f), P(0.055f, 0.125f), P(0.055f, 0.185f), P(0, 0.235f), P(0, 0.28f), P(0.03f, 0.31f), P(0.034f, 0.31f), P(0.06f, 0.24f), P(0.06f, 0.07f), P(0.034f, 0) }, side, true, where == null ? null : i => where(i, side));
                }
                var k = new MeshKit(); int part = 0; float top = twin ? 1.2f : 0.8f; for (double u = 1; u < s.T.Length; u += 4)
                {
                    int i = (int)(u / s.T.Ds) % s.T.N; if (where == null || where(i, side)) { Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw) + r * side * (hw + d + 0.17f); Quaternion q = Quaternion.LookRotation(f); k.Box(p - Vector3.up * 0.4f, q, new Vector3(0.09f, 0.4f + top, 0.14f), 0.008f); k.Box(p - r * side * 0.07f + Vector3.up * (0.47f), q, new Vector3(0.07f, 0.27f, 0.1f), 0.006f); }
                    if (k.P.Count > 5000) { s.Static($"Rail_posts_{side}_{part++}", "Rail_posts", k, post, true, 0.01f); k = new MeshKit(); }
                }
                s.Static($"Rail_posts_{side}_{part}", "Rail_posts", k, post, true, 0.01f);
            }
        }

        /// <summary>Places things on the ground at random. near and far: clearance from the road. where gives the chance at a point.</summary>
        public static int Scatter(this TrackScene s, string group, GameObject[] what, int count, float near, float far, Vector2 scale, Func<Vector3, float> where = null, float sink = 0.05f, float tilt = 0.5f)
        {
            int n = 0; for (int tries = 0; tries < count * 12 && n < count; tries++)
            {
                double u = s.R(0, (float)s.T.Length); int side = s.Pick(-1, 1); float t = s.R(0, 1); float off = near + (far - near) * t * t; Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw) + r * side * (hw + off); float c = s.Clear(p); if (c < near) continue; if (where != null && !s.Chance(where(p))) continue;
                p.y = s.Height(p); Vector3 up = Vector3.Slerp(Vector3.up, s.Slope(p), tilt); float k = s.R(scale.x, scale.y); s.Put(what[s.Rnd.Next(what.Length)], group, p - up * sink * k, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, s.R(0, 360), 0), k); n++;
            }
            return n;
        }

        /// <summary>Scanned rock faces. They are open at the back, so each stands with its face to the road and its back in the hill.</summary>
        public static int Outcrops(this TrackScene s, GameObject[] what, int count, float near, float far, Vector2 scale, float depth = 1.6f, float steep = 0.965f)
        {
            int n = 0; for (int tries = 0; tries < count * 30 && n < count; tries++)
            {
                double u = s.R(0, (float)s.T.Length); int side = s.Pick(-1, 1); Vector3 road = s.At(u, 0, out _, out Vector3 r, out float hw), p = road + r * side * (hw + near + (far - near) * Mathf.Pow(s.R(0, 1), 1.6f)); if (s.Clear(p) < near) continue; p.y = s.Height(p); Vector3 up = s.Slope(p); if (up.y > steep) continue; Vector3 down = new Vector3(up.x, 0, up.z).normalized; if (Vector3.Dot(down, (road - p).normalized) < 0.25f) continue;
                float k = s.R(scale.x, scale.y); Vector3 back = p - down * depth * k * 0.55f; back.y = Mathf.Min(p.y, Mathf.Min(s.Height(back), s.Height(p + down * k))) - 0.75f * k; if (p.y - back.y > 2.2f * k) continue; s.Put(what[s.Rnd.Next(what.Length)], "Rocks", back, Quaternion.LookRotation(Quaternion.Euler(0, s.R(-22, 22), 0) * down) * Quaternion.Euler(s.R(-6, 4), 0, s.R(-6, 6)), k); n++;
            }
            return n;
        }

        /// <summary>Land from the edge of the terrain to the horizon, as rings. height gets the point and the distance from the middle.</summary>
        public static void Horizon(this TrackScene s, Material m, float from, float to, Func<float, float, float, float> height, int around = 160, int rings = 26, Vector3? centre = null)
        {
            Vector3 c = centre ?? s.Middle(); float R(int j) => from * Mathf.Pow(to / from, j / (float)rings); Vector3 P(int i, int j) { float a = i * Mathf.PI * 2 / around, r = R(j); float x = c.x + Mathf.Sin(a) * r, z = c.z + Mathf.Cos(a) * r; return new Vector3(x, height(x, z, r), z); }
            const int sector = 20; for (int b = 0; b < around; b += sector)
            {
                var k = new MeshKit(); for (int i = 0; i <= sector; i++) for (int j = 0; j <= rings; j++) { Vector3 p = P(b + i, j), ar = P(b + i + 1, j) - P(b + i - 1, j), ra = P(b + i, j + 1) - P(b + i, Mathf.Max(j - 1, 0)); Vector3 n = Vector3.Cross(ra, ar).normalized; if (n.y < 0) n = -n; k.V(p, n, new Vector2(p.x, p.z)); }
                for (int i = 0; i < sector; i++) for (int j = 0; j < rings; j++) { int o = i * (rings + 1) + j; k.Q(o, o + 1, o + rings + 2, o + rings + 1); } s.Static("Horizon_" + b, "Horizon", k, m, false);
            }
        }
        public static Vector3 Middle(this TrackScene s) { double x = 0, z = 0; foreach (Sample q in s.T.Samples) { x -= q.X; z += q.Z; } return new Vector3((float)(x / s.T.N), 0, (float)(z / s.T.N)); }

        /// <summary>Wooden poles with wires, one side of the road.</summary>
        public static void PowerLine(this TrackScene s, int side, float d, float step = 46)
        {
            var wood = new MeshKit(); var iron = new MeshKit(); var wires = new MeshKit(); Quaternion I = Quaternion.identity; wood.Tube(new[] { new Vector3(0, -1, 0), new Vector3(0, 4, 0), new Vector3(0.02f, 9.4f, 0) }, 0.15f, 12, true, 0.72f); wood.Box(new Vector3(0, 8.6f, 0.13f), I, new Vector3(2.5f, 0.13f, 0.1f), 0.012f); wood.Box(new Vector3(0, 7.7f, 0.13f), I, new Vector3(1.7f, 0.12f, 0.1f), 0.012f);
            var ends = new[] { new Vector3(-1.12f, 8.9f, 0.13f), new Vector3(0.45f, 8.9f, 0.13f), new Vector3(1.12f, 8.9f, 0.13f), new Vector3(-0.7f, 7.98f, 0.13f) }; foreach (Vector3 e in ends) iron.Tube(new[] { e - Vector3.up * 0.2f, e - Vector3.up * 0.05f, e }, 0.04f, 10, true, 0.6f);
            GameObject pole = Kit.Made("Power_pole", 0.004f, (wood, Mats.Surface("Pole_wood", "rusty_metal_04", 1.2f, true, new Color(0.42f, 0.36f, 0.31f), 0.4f, 0.5f, 0.4f, 0.4f, 0.4f, 0)), (iron, Mats.Plain("Insulator", new Color(0.35f, 0.33f, 0.3f), 0, 0.75f))); Vector3[] last = null;
            for (double u = 20; u < s.T.Length - step * 0.6; u += step)
            {
                Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw) + r * side * (hw + d); if (s.Clear(p) < d - 2) { last = null; continue; } p.y = s.Height(p); Quaternion q = Quaternion.LookRotation(f) * Quaternion.Euler(s.R(-1.5f, 1.5f), 0, s.R(-1.5f, 1.5f)); s.Put(pole, "Power", p, q); var now = new Vector3[4]; for (int i = 0; i < 4; i++) now[i] = p + q * ends[i];
                if (last != null) for (int i = 0; i < 4; i++) { var pts = new List<Vector3>(); for (int j = 0; j <= 14; j++) { float t = j / 14f; pts.Add(Vector3.Lerp(last[i], now[i], t) - Vector3.up * 4 * 0.9f * t * (1 - t)); } wires.Tube(pts, 0.012f, 4, false); } last = now;
            }
            s.Static("Power_wires", "Power", wires, Mats.Plain("Wire", new Color(0.02f, 0.02f, 0.02f), 0, 0.3f), false);
        }
        public static GameObject[] Pieces(string id, float cull, params string[] nodes) { if (nodes.Length == 0) nodes = Kit.Nodes(id); var o = new GameObject[nodes.Length]; for (int i = 0; i < o.Length; i++) o[i] = Kit.Prop(id, cull, nodes[i]); return o; }
    }
}
