using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>Glasshouse: a road through the long iron-and-glass houses of a botanic garden, on a bright morning.</summary>
    public static class Glasshouse
    {
        private static TrackScene s; private static readonly Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward; private static readonly Quaternion I = Quaternion.identity; private const float Bed = 14;
        private static readonly Vector2[] Vault = { new Vector2(Bed, 1.1f), new Vector2(Bed, 7.5f), new Vector2(Bed - 1.6f, 11.4f), new Vector2(Bed - 5.6f, 15.0f), new Vector2(Bed - 12, 17.6f), new Vector2(-8, 19.6f), new Vector2(-19.4f, 20.4f) };
        private static bool In(double u) => !(u > 545 && u < 700) && !(u > 1490 && u < 1650) && !(u > 2150 && u < 2260); private static bool InAt(int i) => In(i * s.T.Ds);

        public static string Build()
        {
            Kit.Forget(); Kit.Override = null; s = new TrackScene("glasshouse"); s.Info.wetness = 0.12f;
            Material road = Nature.Road("Road_garden", "asphalt_track", "Asphalt026C", 0, null, Color.white, 2, 0.32f, 0.10f, new Color(0.24f, 0.2f, 0.14f)); road.SetFloat("_Tiling", 0.7f); road.SetFloat("_Puddles", 0.2f); road.SetColor("_BaseTint", new Color(1.22f, 1.25f, 1.28f)); s.Road(road);
            Material soil = Nature.Soil("Soil_garden", "forest_leaves_02", new Color(0.62f, 0.64f, 0.6f), 2.2f, "leafy_grass", new Color(0.62f, 0.72f, 0.5f), 2.4f, "dark_rock", Color.white, 4, 0.38f, 0.09f), lawn = Nature.Soil("Lawn_garden", "leafy_grass", new Color(0.62f, 0.76f, 0.48f), 2.4f, "aerial_grass_rock", new Color(0.72f, 0.8f, 0.58f), 7, "dark_rock", Color.white, 6, 0.3f, 0.02f);
            s.Ground(lawn, 330, 8, (x, z, c, y) => y + (Nature.Noise(x, z, 130) - 0.45f) * 16 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(25, 170, c)), 0.35f); s.Strip("Beds", soil, new[] { new Vector2(0.5f, 0.32f), new Vector2(3, 0.42f), new Vector2(8, 0.5f), new Vector2(Bed + 0.2f, 0.4f) }, 0, false); s.Strip("Bank", lawn, new[] { new Vector2(Bed, 0.35f), new Vector2(Bed + 2, 0.05f), new Vector2(Bed + 8, -0.7f) }, 0, false, i => true);
            Material stone = Mats.Surface("Garden_stone", "granite_tile", 1.6f, true, new Color(0.82f, 0.8f, 0.76f), 0.5f, 0.7f, 0.7f), iron = Mats.Plain("Garden_iron", new Color(0.72f, 0.75f, 0.72f), 0, 0.5f, 0.5f, 0.1f, 0.5f), dark = Mats.Plain("Garden_dark", new Color(0.055f, 0.1f, 0.075f), 0, 0.5f, 0.4f, 0.1f, 0.2f), brick = Mats.Surface("Garden_brick", "red_brick", 2.2f, true, new Color(0.85f, 0.8f, 0.76f), 0.6f, 0.6f, 0.5f);
            s.Wall(stone, 0.72f, 0.24f, 0.36f, 0, null, "Bed_wall"); s.Pipe(1, 0.42f, 1.02f, 0.03f, dark, i => true, 8, 0); s.Pipe(-1, 0.42f, 1.02f, 0.03f, dark, i => true, 8, 0); s.Pipe(1, 0.42f, 0.86f, 0.018f, dark, i => true, 6, 0); s.Pipe(-1, 0.42f, 0.86f, 0.018f, dark, i => true, 6, 0); Posts(dark);
            s.Strip("Plinth", brick, new[] { new Vector2(Bed - 0.2f, 0.2f), new Vector2(Bed - 0.2f, 1.1f), new Vector2(Bed + 0.25f, 1.1f), new Vector2(Bed + 0.25f, -0.8f) }, 0, true, InAt); House(iron); s.Chevrons(0.011f, 0.9f, 1.15f); s.Hoardings(0.2f, 0.06f, 0.6f, 0.05f);
            Plants(); Garden(iron); s.Gantry(2200); Material hill = Nature.Soil("Garden_land", "leafy_grass", new Color(0.5f, 0.6f, 0.42f), 5, "forest_leaves_02", new Color(0.42f, 0.5f, 0.3f), 9, "dark_rock", Color.white, 11, 0.6f); s.Horizon(hill, 560, 5000, (x, z, r) => { float k = Mathf.InverseLerp(560, 3800, r); return -9 + (Nature.Noise(x, z, 420) - 0.2f) * 70 * Mathf.InverseLerp(560, 1500, r) + Nature.Noise(x, z, 1300) * 260 * k; });
            s.Daylight("kloofendal_43d_clear_puresky", 118, 41, 62000, 5400, 15000, 190, 0.6f); s.Fog(1500, 0, 160, new Color(0.95f, 0.98f, 1), 0.55f, 160); s.Camera(12.1f, 0.9f, 6, 8, 4); s.Reflections(85, 26, 22); s.Probes(3, 27, 18); return s.Save();
        }
        private static void Posts(Material m) { int part = 0; var k = new MeshKit(); for (double u = 0; u < s.T.Length; u += 2.4) { Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw); foreach (int sd in new[] { -1, 1 }) k.Tube(new[] { p + r * sd * (hw + 0.42f) + Y * 0.7f, p + r * sd * (hw + 0.42f) + Y * 1.04f }, 0.02f, 5, false); if (k.P.Count > 5000) { s.Static("Posts_" + part++, "Posts", k, m, true, 0.012f); k = new MeshKit(); } } s.Static("Posts_" + part, "Posts", k, m, true, 0.012f); }

        /// <summary>Iron ribs, glazing bars and panes over the road and its beds.</summary>
        private static void House(Material iron)
        {
            Material pane = Mats.Make("Garden_pane", "CarGlass"); pane.SetColor("_BaseColor", new Color(0.32f, 0.42f, 0.38f)); pane.SetFloat("_Alpha", 0.085f); pane.SetFloat("_Smoothness", 0.96f); pane.SetFloat("_Smudges", 0.5f); pane.SetTexture("_SmudgeMap", Mats.Tex("Assets/Art/Textures/Leaking004/Leaking004_BC")); s.Strip("Panes", pane, Vault, 0, false, InAt);
            foreach (int sd in new[] { -1, 1 }) for (int j = 0; j < Vault.Length - 1; j++) { s.Pipe(sd, Vault[j].x, Vault[j].y, j == 1 || j == 0 ? 0.09f : 0.06f, iron, InAt, 6, 0); Vector2 m = (Vault[j] + Vault[j + 1]) / 2; s.Pipe(sd, m.x, m.y, 0.03f, iron, InAt, 4, 0); }
            int part = 0; var k = new MeshKit(); int n = 0; for (double u = 1; u < s.T.Length - 1; u += 1.75, n++)
            {
                if (!In(u)) continue; Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); bool rib = n % 4 == 0; Vector3 P(int sd, Vector2 v) => p + r * sd * (v.x < -19 ? 0 : hw + v.x) + Y * v.y;
                foreach (int sd in new[] { -1, 1 })
                {
                    var o = Vault.Select(v => P(sd, v)).ToList(); if (!rib) { k.Tube(o, 0.022f, 4, false); continue; } k.Tube(o, 0.12f, 8, false); var inner = Vault.Select((v, i) => P(sd, new Vector2(v.x < -19 ? v.x : v.x - (i < 2 ? 0.55f : 0.35f), v.y - (i < 2 ? 0 : 0.5f)))).ToList(); k.Tube(inner, 0.075f, 6, false);
                    for (int i = 1; i < o.Count; i++) for (int q = 0; q < 2; q++) { float a = q / 2f, b = (q + 1) / 2f; k.Tube(new[] { Vector3.Lerp(o[i - 1], o[i], a), Vector3.Lerp(inner[i - 1], inner[i], b) }, 0.03f, 4, false); } k.Tube(new[] { P(sd, new Vector2(Bed - 0.27f, 0.3f)), P(sd, new Vector2(Bed - 0.27f, 7.5f)) }, 0.13f, 10, true); k.Box(P(sd, new Vector2(Bed - 0.27f, 7.3f)), Quaternion.LookRotation(f), new Vector3(0.45f, 0.3f, 0.45f), 0.05f, 1, true);
                }
                if (k.P.Count > 16000) { s.Static("House_" + part++, "House", k, iron, true); k = new MeshKit(); }
            }
            s.Static("House_" + part, "House", k, iron, true);
            // Glazed ends where the road leaves a house.
            var bars = new MeshKit(); foreach (double u in new[] { 545.0, 700, 1490, 1650, 2150, 2260 }) { Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); foreach (int sd in new[] { -1, 1 }) { for (float x = 0; x <= hw + Bed; x += 1.7f) { float over = x - hw, top = 0; for (int j = 0; j < Vault.Length - 1; j++) { Vector2 a = Vault[j + 1], b = Vault[j]; float ax = a.x < -19 ? -hw : a.x; if (over >= ax && over <= b.x && b.x > ax) top = Mathf.Max(top, Mathf.Lerp(a.y, b.y, (over - ax) / (b.x - ax))); } if (over > Bed - 0.1f) top = 7.5f; float from = over > 1 ? 0.4f : 8.6f; if (top > from) bars.Tube(new[] { p + r * sd * x + Y * from, p + r * sd * x + Y * top }, 0.05f, 5, false); } bars.Tube(new[] { p + Y * 8.6f, p + r * sd * (hw + 1) + Y * 8.6f }, 0.16f, 8); bars.Tube(new[] { p + r * sd * (hw + 1), p + r * sd * (hw + 1) + Y * 16.4f }, 0.16f, 8); foreach (float y in new[] { 3.2f, 6.2f }) bars.Tube(new[] { p + r * sd * (hw + 1) + Y * y, p + r * sd * (hw + Bed) + Y * y }, 0.05f, 5); } } s.Static("House_ends", "House", bars, iron, true);
        }

        private static void Plants()
        {
            GameObject[] fern = Nature.Pieces("fern_02", 0.006f), cal = Nature.Pieces("calathea_orbifolia_01", 0.008f), ant = Nature.Pieces("anthurium_botany_01", 0.008f), small = Nature.Pieces("shrub_03", 0.012f).Concat(Nature.Pieces("shrub_04", 0.012f)).ToArray(), bush = Nature.Pieces("searsia_lucida", 0.006f), rock = Nature.Pieces("namaqualand_boulder_05", 0.008f).Concat(Nature.Pieces("namaqualand_boulder_02", 0.008f)).ToArray(), quiver = Nature.Pieces("quiver_tree_01", 0.004f).Concat(Nature.Pieces("quiver_tree_02", 0.004f)).ToArray();
            var pach = "abcd".Select(c => Kit.Piece("pachira_aquatica_01", 0.004f, "", true, "pachira_aquatica_01_bark_" + c, "pachira_aquatica_01_leaves_" + c)).ToArray(); GameObject tree = Kit.Prop("jacaranda_tree", 0.003f);
            // Each house has its own climate: rainforest, then arid, then a mixed walk.
            bool Dry(double u) => u > 1100 && u < 1490; void Row(GameObject[] what, string g, int count, float a, float b, Vector2 size, Func<double, bool> where, float sink = 0.03f) { for (int n = 0, t = 0; n < count && t < count * 6; t++) { double u = s.R(0, (float)s.T.Length); if (!where(u)) continue; int sd = s.Pick(-1, 1); float d = s.R(a, b); if (Mathf.PerlinNoise((float)u * 0.05f + a * 3, sd * 7 + what.Length) < 0.33f) continue; Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw) + r * sd * (hw + d); if (s.Clear(p) < a - 0.6f) continue; float k = s.R(size.x, size.y), y = d < 3 ? Mathf.Lerp(0.32f, 0.42f, (d - 0.5f) / 2.5f) : d < 8 ? 0.45f : 0.46f; s.Put(s.Pick(what), g, p + Y * (y - sink * k), Quaternion.Euler(s.R(-4, 4), s.R(0, 360), s.R(-4, 4)), k); n++; } }
            bool Wet(double u) => !Dry(u); bool WetIn(double u) => Wet(u) && In(u); Row(fern, "Plants", 5200, 1.0f, 12.5f, new Vector2(1.5f, 3.2f), Wet); Row(cal, "Plants", 2400, 1.0f, 7, new Vector2(1.9f, 3.4f), WetIn); Row(ant, "Plants", 2200, 1.0f, 9, new Vector2(1.2f, 2.2f), WetIn); Row(small, "Plants", 2600, 0.9f, 9, new Vector2(1.4f, 2.6f), u => true); Row(bush, "Plants", 1500, 3, 12.5f, new Vector2(0.9f, 2.0f), u => true, 0.08f); Row(pach, "Plants", 900, 3.5f, 11.5f, new Vector2(2.0f, 5.5f), WetIn, 0.01f); Row(rock, "Plants", 420, 1.6f, 12, new Vector2(0.4f, 1.3f), u => true, 0.12f); Row(quiver, "Plants", 190, 2.5f, 11.5f, new Vector2(1.0f, 2.6f), Dry);
            for (double u = 14; u < s.T.Length - 10; u += s.R(24, 44)) { if (Dry(u)) continue; int sd = s.Pick(-1, 1); bool inside = In(u); Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw) + r * sd * (hw + 9.2f); if (s.Clear(p) < 8) continue; s.Put(tree, "Trees", p + Y * 0.3f, Quaternion.Euler(0, s.R(0, 360), 0), inside ? s.R(0.48f, 0.66f) : s.R(0.7f, 0.95f)); }
            s.Scatter("Trees", new[] { tree }, 170, 24, 150, new Vector2(0.65f, 1.15f), null, 0.1f, 0.1f); s.Scatter("Trees", Nature.Pieces("searsia_lucida", 0.006f), 500, 17, 90, new Vector2(1.2f, 2.6f), p => Mathf.InverseLerp(0.4f, 0.6f, Nature.Noise(p.x, p.z, 60, 3)), 0.1f, 0.3f);
        }
        private static void Garden(Material iron)
        {
            string[] seat = Kit.Nodes("modular_street_seating"); GameObject planter = Kit.Prop("planter_box_01", 0.01f), util = Kit.Prop("utility_box_02", 0.01f); for (double u = 20; u < s.T.Length; u += s.R(18, 34)) { int sd = s.Pick(-1, 1); Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw) + r * sd * (hw + 1.6f); s.Put(s.Chance(0.8) ? planter : util, "Garden", p + Y * 0.36f, Quaternion.LookRotation(-r * sd)); }
            // Lamps on iron posts among the beds.
            var post = new MeshKit(); var globe = new MeshKit(); post.Tube(new[] { new Vector3(0, 0, 0), new Vector3(0, 0.5f, 0) }, 0.12f, 12, true, 0.8f); post.Tube(new[] { new Vector3(0, 0.5f, 0), new Vector3(0, 3.6f, 0) }, 0.05f, 10); post.Tube(new[] { new Vector3(0, 3.6f, 0), new Vector3(0, 3.72f, 0) }, 0.12f, 12); globe.Tube(new[] { new Vector3(0, 3.72f, 0), new Vector3(0, 3.8f, 0), new Vector3(0, 3.95f, 0), new Vector3(0, 4.1f, 0), new Vector3(0, 4.18f, 0) }, 0.19f, 16, true, 0.75f);
            GameObject lamp = Kit.Made("Garden_lamp", 0.006f, (post, Mats.Plain("Garden_dark", new Color(0.055f, 0.1f, 0.075f), 0, 0.5f, 0.4f, 0.1f, 0.2f)), (globe, Mats.Plain("Opal", new Color(0.8f, 0.8f, 0.78f), 0, 0.8f, 0.1f))); for (double u = 12; u < s.T.Length; u += 22) foreach (int sd in new[] { -1, 1 }) s.Put(lamp, "Garden", s.At(u, 0, out _, out Vector3 r, out float hw) + r * sd * (hw + 1.15f) + Y * 0.33f, I);
        }
    }
}
