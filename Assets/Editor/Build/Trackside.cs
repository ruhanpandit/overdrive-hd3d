using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Overdrive.EditorTools
{
    /// <summary>What a circuit puts beside the road: printed hoardings, tyre walls, corner boards. Shared by all tracks.</summary>
    public static class Trackside
    {
        public static Material Print(string name, string tex, float porosity = 0.05f, float smooth = 0.42f)
        {
            Material m = Mats.Plain(name, Color.white, 0, smooth, 0.25f, porosity); m.SetTexture("_BaseMap", Mats.Tex("Assets/Art/Trackside/" + tex)); m.SetFloat("_World", 0); m.SetVector("_Tiling", new Vector4(1, 1, 0, 0)); return m;
        }
        /// <summary>The start banner. nits: floodlit at night, 0 by day.</summary>
        public static Material Banner(string track, float nits) { Material m = Print("Banner_" + track, "Banner_" + track + "_BC"); m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap")); m.SetColor("_GlowColor", Color.white * nits); return m; }
        /// <summary>A copy of a downloaded model's material with another colour.</summary>
        public static Material Tinted(string id, string mat, string variant, Color c, float grime = 0.4f)
        {
            Material from = Mats.Model(id, mat), m = Mats.Make(mat + variant, "Surface"); m.CopyPropertiesFromMaterial(from); m.SetColor("_BaseColor", c); m.SetFloat("_Grime", grime); return m;
        }
        /// <summary>How hard the road bends near u, positive when the given side is the outside.</summary>
        public static float Outside(this TrackScene s, double u, int side, int spread = 10)
        {
            int n = s.T.N, i = (int)(u / s.T.Ds); double k = 0; int c = 0; for (int q = -spread; q <= spread; q += 2) { k += s.T.Samples[((i + q) % n + n) % n].K; c++; } return (float)(k / c * side);
        }

        /// <summary>Banner panels on the face of the barrier, in runs. cover: share of the lap that has them.</summary>
        public static void Hoardings(this TrackScene s, float d, float y0, float h, float cover, Func<double, int, bool> skip = null, float panel = 6)
        {
            Material m = Print("Hoardings", "Hoardings_BC");
            foreach (int side in new[] { -1, 1 })
            {
                double u = s.R(4, 20); int brand = s.Rnd.Next(7);
                while (u < s.T.Length - panel)
                {
                    bool bend = s.Outside(u, side, 14) > 0.006f; if (!bend && s.Chance(1 - cover)) { u += panel * s.Rnd.Next(1, 5); continue; }
                    int run = s.Rnd.Next(3, 9); brand = (brand + s.Rnd.Next(1, 6)) % 7; int other = s.Chance(0.4) ? (brand + 3) % 7 : brand; var k = new MeshKit(); Vector3 origin = s.At(u, 0);
                    for (int i = 0; i < run && u < s.T.Length - panel; i++, u += panel)
                    {
                        if (skip != null && (skip(u, side) || skip(u + panel, side))) continue; int v = bend && i % 4 == 3 ? 7 : i % 2 == 0 ? brand : other; float t = 1 - (v + 1) / 8f; const int seg = 4;
                        for (int j = 0; j < seg; j++)
                        {
                            Vector3 P(double at, float y, out Vector3 r) { Vector3 p = s.At(at, 0, out _, out r, out float hw); return p + r * side * (hw + d) + Vector3.up * y; }
                            double g = 0.03, a0 = u + g + (panel - 2 * g) * j / seg, a1 = u + g + (panel - 2 * g) * (j + 1) / seg; Vector3 A = P(a0, y0, out Vector3 r0), B = P(a1, y0, out Vector3 r1), up = Vector3.up * h; float x0 = (float)j / seg, x1 = (float)(j + 1) / seg; if (side < 0) { } else { x0 = 1 - x0; x1 = 1 - x1; }
                            Vector3 lean = r0 * side * 0.05f; int o = k.V(A, -r0 * side, new Vector2(x0, t + 0.004f), 0.75f); k.V(A + up + lean, -r0 * side, new Vector2(x0, t + 0.121f)); k.V(B + up + lean, -r1 * side, new Vector2(x1, t + 0.121f)); k.V(B, -r1 * side, new Vector2(x1, t + 0.004f), 0.75f); if (side > 0) k.Q(o, o + 1, o + 2, o + 3); else k.Q(o, o + 3, o + 2, o + 1);
                        }
                    }
                    if (k.I.Count > 0) s.Static($"Hoarding_{(side < 0 ? "L" : "R")}{(int)u}", "Hoardings", k, m, false, 0.01f);
                }
            }
        }

        public static GameObject TyreStack(int v)
        {
            var k = new MeshKit(); const int seg = 22; const float R = 0.31f, w = 0.2f; Vector2[] p = { new Vector2(0.19f, 0.03f), new Vector2(0.2f, 0.004f), new Vector2(0.27f, 0), new Vector2(0.3f, 0.02f), new Vector2(R, 0.05f), new Vector2(R, 0.095f), new Vector2(R - 0.012f, 0.1f), new Vector2(R, 0.105f), new Vector2(R, 0.15f), new Vector2(0.3f, 0.18f), new Vector2(0.27f, w), new Vector2(0.2f, w - 0.004f), new Vector2(0.19f, 0.17f) };
            for (int t = 0; t < 5; t++)
            {
                Vector3 off = new Vector3(Mathf.Sin(t * 2.3f + v), 0, Mathf.Cos(t * 3.1f + v)) * 0.018f + Vector3.up * (t * w); int o = k.P.Count;
                for (int i = 0; i <= seg; i++) for (int j = 0; j < p.Length; j++)
                    {
                        float a = i * Mathf.PI * 2 / seg; Vector2 e = (p[Mathf.Min(j + 1, p.Length - 1)] - p[Mathf.Max(j - 1, 0)]).normalized; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); bool deep = j < 2 || j > 10 || j == 6;
                        k.V(off + dir * p[j].x + Vector3.up * p[j].y, (dir * e.y - Vector3.up * e.x).normalized, new Vector2(i * 0.5f, j * 0.1f), deep ? 0.35f : j < 4 || j > 8 ? 0.6f : 1);
                    }
                for (int i = 0; i < seg; i++) for (int j = 0; j + 1 < p.Length; j++) { int q = o + i * p.Length + j; k.Q(q, q + 1, q + p.Length + 1, q + p.Length); }
            }
            Color[] c = { new Color(0.028f, 0.028f, 0.03f), new Color(0.62f, 0.6f, 0.56f), new Color(0.42f, 0.035f, 0.03f) };
            return Kit.Made("Tyre_stack_" + v, 0.012f, (k, Mats.Surface("Tyre_stack_" + v, v == 0 ? null : "PaintedMetal001", 0.8f, true, c[v], 0.15f, 0.7f, 0, 0.6f, v == 0 ? 0.32f : 0.7f, 0)));
        }
        /// <summary>Tyre stacks on the outside of the tight bends, strapped with a belt. Say where with the same test when leaving out the barrier.</summary>
        public static void TyreWalls(this TrackScene s, Func<double, int, bool> where, float d = 0.36f, float y = 0)
        {
            var stacks = new[] { TyreStack(0), TyreStack(1), TyreStack(2) }; var belt = new MeshKit();
            foreach (int side in new[] { -1, 1 })
            {
                int i = 0; for (double u = 0; u < s.T.Length - 1; u += 0.63, i++)
                {
                    if (!where(u, side)) continue; Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw); int c = (i / 4) % 3 == 0 ? 1 : (i / 4) % 3 == 1 ? 2 : 0;
                    s.Put(stacks[c], "Tyres", p + r * side * (hw + d) + Vector3.up * y, Quaternion.Euler(0, s.R(0, 360), 0), s.R(0.97f, 1.02f)); s.Put(stacks[0], "Tyres", p + r * side * (hw + d + 0.62f) + Vector3.up * (y + 0.1f), Quaternion.Euler(0, s.R(0, 360), 0), s.R(0.97f, 1.02f));
                }
            }
        }
        /// <summary>Arrow boards that warn of a tight bend, on the outside, in a row.</summary>
        public static void Chevrons(this TrackScene s, float tight, float d, float y0)
        {
            var post = new MeshKit(); var L = new MeshKit(); var R = new MeshKit(); foreach (MeshKit f in new[] { L, R }) { bool r = f == R; f.Quad(new Vector3(0.45f, 0, 0.03f), new Vector3(-0.9f, 0, 0), new Vector3(0, 0.9f, 0), r ? new Rect(0, 0, 1, 1) : new Rect(1, 0, -1, 1)); }
            post.Box(new Vector3(0, -0.01f, 0), Quaternion.identity, new Vector3(0.94f, 0.94f, 0.04f), 0.01f, 1, true); foreach (float x in new[] { -0.3f, 0.3f }) post.Tube(new[] { new Vector3(x, -y0, -0.05f), new Vector3(x, 0.8f, -0.05f) }, 0.025f, 8);
            Material steel = Mats.Surface("Galvanised", "Metal009", 1, true, new Color(0.5f, 0.51f, 0.52f), 0.1f, 0.4f), print = Print("Chevron", "Chevron_BC", 0, 0.6f); GameObject gl = Kit.Made("Chevron_L", 0.01f, (L, print), (post, steel)), gr = Kit.Made("Chevron_R", 0.01f, (R, print), (post, steel));
            foreach (int side in new[] { -1, 1 }) for (double u = 0; u < s.T.Length - 6; u += 11) if (s.Outside(u, side) > tight) { Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); s.Put(side > 0 ? gl : gr, "Chevrons", p + r * side * (hw + d) + Vector3.up * y0, Quaternion.LookRotation((-f * 0.75f - r * side).normalized)); }
        }
        /// <summary>One sheet of a poster atlas, 4 across and 3 down.</summary>
        public static void Poster(MeshKit k, Vector3 at, Quaternion q, int v, float w = 0.6f)
        {
            float h = w * 1.33f; k.Quad(at + q * new Vector3(w / 2, 0, 0), q * new Vector3(-w, 0, 0), q * new Vector3(0, h, 0), new Rect(v % 4 / 4f, 1 - (v / 4 + 1) * 0.333f, 0.25f, 0.333f));
        }
        /// <summary>The start gantry: truss, banner and five lamps. nits: how brightly the banner is lit.</summary>
        public static void Gantry(this TrackScene s, float nits)
        {
            Vector3 c = s.At(1.5, 0, out Vector3 f, out Vector3 r, out float hw); var truss = new MeshKit(); float w = hw + 1.1f, h = 7.2f; Vector3 up = Vector3.up;
            void Beam(Vector3 a, Vector3 b, Vector3 e1, Vector3 e2) { Vector3[] o = { e1 + e2, e1 - e2, -e1 - e2, -e1 + e2 }; foreach (Vector3 k in o) truss.Tube(new[] { a + k, b + k }, 0.032f, 8); int n = Mathf.RoundToInt((b - a).magnitude / 0.9f); for (int i = 0; i < n; i++) for (int j = 0; j < 4; j++) truss.Tube(new[] { Vector3.Lerp(a, b, (float)i / n) + o[j], Vector3.Lerp(a, b, (i + 1f) / n) + o[(j + 1) % 4] }, 0.015f, 5, false); }
            foreach (int e in new[] { -1, 1 }) { Vector3 b = c + r * e * w; Beam(b, b + up * (h + 0.9f), r * 0.3f, f * 0.3f); truss.Box(b, Quaternion.LookRotation(f), new Vector3(1.1f, 0.35f, 1.1f), 0.04f); }
            Beam(c - r * w + up * (h + 0.5f), c + r * w + up * (h + 0.5f), up * 0.35f, f * 0.3f); s.Static("Gantry", "Start", truss, Mats.Surface("Truss", "Metal009", 1, true, new Color(0.62f, 0.62f, 0.63f), 0.1f, 0.3f));
            // The banner faces the cars on the grid.
            Quaternion q = Quaternion.LookRotation(-f); var face = new MeshKit(); face.Quad(new Vector3(6, 0, 0.4f), new Vector3(-12, 0, 0), new Vector3(0, 1.5f, 0), new Rect(0, 0, 1, 1)); s.Put(Kit.Made("Start_banner_" + s.Def.Id, 0.004f, (face, Trackside.Banner(s.Def.Id, nits))), "Start", c + up * (h - 0.25f), q);
            var pods = new MeshKit(); for (int i = 0; i < 5; i++) pods.Box(c - r * (4 - i * 0.62f - 2.76f) + up * (h - 1.35f) - f * 0.35f, q, new Vector3(0.44f, 1.05f, 0.22f), 0.05f, 1, true); s.Static("Start_pods", "Start", pods, Mats.Plain("Pod_black", new Color(0.02f, 0.02f, 0.02f), 0, 0.5f)); var bulbs = new GameObject("StartLights"); bulbs.transform.SetParent(s.Group("Start"), false);
            for (int i = 0; i < 5; i++) { var k = new MeshKit(); Vector3 o = c - r * (4 - i * 0.62f - 2.76f) + up * (h - 0.95f) - f * 0.47f; foreach (float y in new[] { 0.22f, -0.2f }) for (int j = 0; j < 20; j++) { float a0 = j * Mathf.PI / 10, a1 = (j + 1) * Mathf.PI / 10; int v0 = k.V(o + up * y - f * 0.03f, -f, Vector2.zero), v1 = k.V(o + up * y + (r * Mathf.Cos(a0) + up * Mathf.Sin(a0)) * 0.15f, -f, Vector2.zero), v2 = k.V(o + up * y + (r * Mathf.Cos(a1) + up * Mathf.Sin(a1)) * 0.15f, -f, Vector2.zero); k.I.AddRange(new[] { v0, v1, v2 }); } GameObject g = s.Static("StartLight_" + i, "Start", k, Mats.Plain("Lamp_off", new Color(0.09f, 0.01f, 0.01f), 0, 0.85f, 0), false); g.transform.SetParent(bulbs.transform, true); GameObjectUtility.SetStaticEditorFlags(g, 0); }
        }
    }
}
