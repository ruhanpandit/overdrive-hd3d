using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>Skybridge: a mountain motorway on concrete piers, early, with the valleys full of cloud.</summary>
    public static class Skybridge
    {
        private static TrackScene s; private static readonly Vector3 X = Vector3.right, Y = Vector3.up; private const float Edge = 1.75f;

        public static string Build()
        {
            Kit.Forget(); Kit.Override = null; s = new TrackScene("skybridge"); s.Info.wetness = 0.16f;
            Material road = Nature.Road("Road_bridge", "Asphalt025C", "asphalt_02", 0, null, Color.white, 4, 0.4f, 0.08f, new Color(0.3f, 0.29f, 0.27f)); road.SetFloat("_Puddles", 0.3f); road.SetColor("_BaseTint", new Color(1.15f, 1.15f, 1.16f)); s.Road(road);
            Material conc = Mats.Surface("Bridge_grey", "concrete_slab_wall", 5, true, new Color(1.0f, 1.02f, 1.05f), 0.6f, 0.4f, 0.55f), deck = Mats.Surface("Bridge_deck", "concrete_slab_wall", 6, true, new Color(1.0f, 1.02f, 1.05f), 0.6f, 0.45f, 0.7f), steel = Mats.Surface("Mast_galv", "Metal009", 1.4f, true, new Color(0.45f, 0.46f, 0.47f), 0.1f, 0.4f, 0.4f), dark = Mats.Plain("Joint_rubber", new Color(0.045f, 0.045f, 0.048f), 0.1f, 0.35f, 0.7f);
            s.Wall(conc, 0.92f, 0.5f, 0.42f, 0, null, "Parapet"); s.Strip("Deck_edge", deck, new[] { new Vector2(0.9f, 0.05f), new Vector2(Edge, 0.05f), new Vector2(Edge, -0.75f), new Vector2(Edge - 0.35f, -0.8f), new Vector2(-3.4f, -1.5f), new Vector2(-5.2f, -5.2f), new Vector2(-19.4f, -5.2f) }, 0, true, null, 8);
            foreach (float y in new[] { 1.22f, 1.5f }) foreach (int sd in new[] { -1, 1 }) s.Pipe(sd, 0.72f, y, 0.05f, steel, i => true, 8, 0); Fittings(steel, dark); Piers(conc); Stays(conc, steel);
            Lamps(steel); s.Hoardings(0.47f, 0.08f, 0.7f, 0.07f); s.Chevrons(0.0085f, 1.0f, 1.65f); s.Gantry(260); Valley();
            s.Daylight("kloofendal_48d_partly_cloudy_puresky", 232, 24, 52000, 4700, 13500, 230, 0.7f); s.Fog(120, -37, 14, new Color(0.97f, 0.98f, 1), 0.55f, 200); s.Camera(12.3f, 0.8f, 5, 9, 3); s.Reflections(105, 60, 34); s.Probes(3, 27, 16); return s.Save();
        }

        private static float Bend(double u, float reach) { s.At(u - reach, 0, out Vector3 a, out _, out _); s.At(u + reach, 0, out Vector3 b, out _, out _); return Vector3.Angle(a, b); }
        private static void Fittings(Material steel, Material dark)
        {
            // Rail posts, expansion joints and drains.
            var k = new MeshKit(); int part = 0; for (double u = 0; u < s.T.Length; u += 2.5) { Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); foreach (int sd in new[] { -1, 1 }) k.Box(p + r * sd * (hw + 0.72f) + Y * 0.88f, Quaternion.LookRotation(f), new Vector3(0.05f, 0.66f, 0.12f), 0.006f); if (k.P.Count > 7000) { s.Static("Rail_posts_" + part++, "Rail", k, steel, true, 0.008f); k = new MeshKit(); } } s.Static("Rail_posts_" + part, "Rail", k, steel, true, 0.008f);
            var j = new MeshKit(); var m = new MeshKit(); for (double u = 30; u < s.T.Length; u += 61) { Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); Quaternion q = Quaternion.LookRotation(f); for (float x = -hw - 0.4f; x < hw + 0.4f; x += 2) { float w = Mathf.Min(2, hw + 0.4f - x); Vector3 c = s.At(u, x + w / 2); j.Box(c - Y * 0.05f, q, new Vector3(w, 0.056f, 0.34f), 0.002f); foreach (float z in new[] { -0.2f, 0.2f }) m.Box(c + f * z - Y * 0.05f, q, new Vector3(w, 0.06f, 0.07f), 0.004f); } } s.Static("Joints", "Deck", j, dark, false, 0.004f); s.Static("Joint_steel", "Deck", m, steel, false, 0.004f);
        }
        private static void Piers(Material conc)
        {
            int part = 0; var k = new MeshKit(); for (double u = 30; u < s.T.Length; u += 61) { Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); Quaternion q = Quaternion.LookRotation(f); k.Box(p - Y * 7.0f, q, new Vector3(hw * 1.75f, 1.9f, 3.6f), 0.3f, 1, true); foreach (float d in new[] { -0.52f, 0.52f }) { float h = p.y + 82; k.Box(p + r * d * hw - Y * (7 + h), q, new Vector3(4.6f, h, 3.0f), 0.45f); } if (k.P.Count > 4000) { s.Static("Piers_" + part++, "Piers", k, conc); k = new MeshKit(); } } s.Static("Piers_" + part, "Piers", k, conc);
        }

        /// <summary>Two cable-stayed spans, where the road runs straightest.</summary>
        private static void Stays(Material conc, Material steel)
        {
            var at = new List<double>(); var rank = Enumerable.Range(0, (int)(s.T.Length / 10)).Select(i => i * 10.0).Where(u => u > 150 && u < s.T.Length - 150).OrderBy(u => Bend(u, 95) + 0.6f * Bend(u, 45)); foreach (double u in rank) { if (at.All(o => Math.Abs(o - u) > 480)) at.Add(u); if (at.Count == 3) break; }
            Material sleeve = Mats.Plain("Stay_sleeve", new Color(0.72f, 0.73f, 0.72f), 0, 0.55f, 0.5f, 0.1f, 0.2f); int n = 0; foreach (double u in at)
            {
                Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); Quaternion q = Quaternion.LookRotation(f); var k = new MeshKit(); var c = new MeshKit(); var a = new MeshKit(); const float H = 62; foreach (int sd in new[] { -1, 1 })
                {
                    Vector3 foot = p + r * sd * (hw + 4.4f), top = p + r * sd * (hw + 1.2f) + Y * H; Vector3 d = top - foot; k.Box(foot - Y * (p.y + 82), q, new Vector3(4.2f, p.y + 82, 5.2f), 0.4f, 1, true); k.Box(foot, Quaternion.LookRotation(f, d.normalized), new Vector3(3.1f, d.magnitude, 4.4f), 0.5f, 1, true); k.Box(p + r * sd * (hw + 2.2f) - Y * 4, q, new Vector3(5.6f, 3, 4.8f), 0.25f, 1, true);
                    for (int i = 1; i <= 11; i++) foreach (int e in new[] { -1, 1 }) { double w = u + e * (8 + i * 8.0); Vector3 b = s.At(w, 0, out Vector3 bf, out Vector3 br, out float bw) + br * sd * (bw + Edge + 0.15f) + Y * 0.1f, t = Vector3.Lerp(foot, top, 0.55f + i * 0.04f) + f * e * 2.1f; var cable = new List<Vector3>(); for (int z = 0; z <= 6; z++) { float x = z / 6f; cable.Add(Vector3.Lerp(b, t, x) - Y * Mathf.Sin(x * Mathf.PI) * 0.35f); } c.Tube(cable, 0.085f, 7, false); a.Tube(new[] { b - Y * 0.7f, Vector3.Lerp(b, t, 0.022f) }, 0.17f, 10); a.Box(b - Y * 0.75f, Quaternion.LookRotation(bf), new Vector3(0.7f, 0.5f, 0.9f), 0.04f, 1, true); }
                }
                foreach (float y in new[] { 17f, 55f }) k.Box(p + Y * y, q, new Vector3(2 * (hw + Mathf.Lerp(4.4f, 1.2f, y / H)), 3, 3), 0.35f, 1, true); s.Static("Tower_" + n, "Stays", k, conc); s.Static("Cables_" + n, "Stays", c, sleeve, true); s.Static("Anchors_" + n++, "Stays", a, steel, true, 0.004f);
            }
        }
        private static void Lamps(Material steel)
        {
            var k = new MeshKit(); var g = new MeshKit(); Quaternion I = Quaternion.identity; k.Box(Vector3.zero, I, new Vector3(0.5f, 0.05f, 0.5f), 0.01f); k.Tube(new[] { new Vector3(0, 0, 0), new Vector3(0, 6, 0), new Vector3(0, 10.4f, 0) }, 0.12f, 12, true, 0.6f); k.Tube(new[] { new Vector3(0, 10.3f, 0), new Vector3(0, 10.75f, 0.5f), new Vector3(0, 10.9f, 2.4f) }, 0.05f, 8); k.Box(new Vector3(0, 10.8f, 2.7f), Quaternion.Euler(-4, 0, 0), new Vector3(0.34f, 0.12f, 0.85f), 0.04f, 1, true); g.Face(new Vector3(-0.13f, 10.79f, 2.4f), X * 0.26f, Vector3.forward * 0.6f, -Y); GameObject lamp = Kit.Made("Bridge_lamp", 0.004f, (k, steel), (g, Mats.Plain("Lamp_lens", new Color(0.6f, 0.6f, 0.58f), 0, 0.85f, 0.2f)));
            for (double u = 15; u < s.T.Length; u += 40) foreach (int sd in new[] { -1, 1 }) { Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw); s.Put(lamp, "Lamp_posts", p + r * sd * (hw + 1.3f) + Y * 0.05f, Quaternion.LookRotation(-r * sd)); } GameObject box = Kit.Prop("utility_box_02", 0.012f); for (double u = 70; u < s.T.Length; u += 160) { Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw); s.Put(box, "Props", p + r * (hw + 1.32f) + Y * 0.05f, Quaternion.LookRotation(-r), 0.8f); }
        }

        /// <summary>Peaks standing out of a sea of cloud.</summary>
        private static void Valley()
        {
            Material cloud = Mats.Make("Cloud_sea", "Cloud"); cloud.SetColor("_BaseColor", new Color(0.86f, 0.87f, 0.89f)); float Billow(float x, float z, float m) => 1 - Nature.Ridge(x, z, m, 3);
            s.Horizon(cloud, 3, 7000, (x, z, r) => { float b = Billow(x, z, 420) * 0.55f + Billow(x + 700, z, 150) * 0.28f + Billow(x, z + 300, 55) * 0.11f; return -56 + b * 50 * Mathf.Lerp(1, 1.4f, Mathf.InverseLerp(400, 2500, r)); }, 320, 150);
            Material rock = Nature.Soil("Peaks", "aerial_grass_rock", new Color(0.5f, 0.55f, 0.42f), 16, "forest_leaves_02", new Color(0.30f, 0.38f, 0.26f), 19, "dark_rock", new Color(1.5f, 1.52f, 1.56f), 48, 0.6f, 0.008f); rock.SetColor("_HazeColor", new Color(0.62f, 0.78f, 1f) * 4200); rock.SetFloat("_HazeRange", 5200); rock.SetFloat("_Snowline", 330); rock.SetFloat("_SlopeLow", 0.66f); rock.SetFloat("_SlopeHigh", 0.86f);
            s.Horizon(rock, 560, 9000, (x, z, r) => { float near = Mathf.InverseLerp(560, 1000, r), far = Mathf.InverseLerp(900, 5200, r), mass = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.40f, 0.68f, Nature.Noise(x + 4000, z, 1500, 3))); return -120 + near * mass * (70 + (Nature.Ridge(x + Nature.Noise(x, z, 400) * 500, z + Nature.Noise(z, x, 400) * 500, 2100, 7) * 0.8f + Nature.Noise(x, z, 1200) * 0.35f) * Mathf.Lerp(300, 1150, far)) + near * Nature.Noise(x, z, 60) * 10; }, 640, 170);
        }
    }
}
