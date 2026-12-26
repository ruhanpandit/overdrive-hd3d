using System;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>Overdrive Oval: a superspeedway on race night, under floodlights.</summary>
    public static class Oval
    {
        public static string Build()
        {
            Kit.Forget(); Kit.Override = null; var s = new TrackScene("overdrive-oval"); s.Info.night = true; int outer = Mean(s) > 0 ? 1 : -1, inner = -outer; Quaternion I = Quaternion.identity;
            Material road = Nature.Road("Road_oval", "asphalt_track", "asphalt_track", 0, null, Color.white, 2, -0.6f, 0.02f, new Color(0.2f, 0.2f, 0.19f)); road.SetFloat("_Rubber", 1.1f); road.SetFloat("_Tiling", 0.8f); road.SetColor("_BaseTint", new Color(1.3f, 1.34f, 1.36f)); s.Road(road);
            Material turf = Nature.Soil("Turf_oval", "leafy_grass", new Color(0.62f, 0.72f, 0.5f), 2.4f, "aerial_grass_rock", new Color(0.7f, 0.74f, 0.6f), 7, "gravel_floor_04", Color.white, 3, 0.35f, 0.05f); s.Ground(turf, 170, 10, (x, z, c, y) => y + (c > 60 ? (Nature.Noise(x, z, 60) - 0.4f) * 3 : 0), 0.08f);
            Material apron = Mats.Surface("Apron_oval", "asphalt_02", 3.1f, true, new Color(0.8f, 0.8f, 0.8f), 0.6f, 0.5f), white = Mats.Surface("Wall_white", "painted_plaster_wall", 2.6f, true, new Color(0.86f, 0.86f, 0.84f), 0.3f, 0.7f, 0.6f), grey = Mats.Surface("Wall_grey", "concrete_wall_006", 3, true, new Color(0.85f, 0.85f, 0.83f), 0.6f, 0.6f, 0.5f);
            s.Wall(white, 1.05f, 0.25f, 0.4f, outer); s.Strip("Wall_top", Mats.Plain("Wall_band", new Color(0.32f, 0.03f, 0.03f), 0, 0.5f, 0.45f, 0.1f, 0.4f), new[] { new Vector2(0.246f, 0.86f), new Vector2(0.246f, 1.0f) }, outer, false); s.CatchFence(outer, 0.62f, 1.0f, null, 4.6f);
            s.Strip("Apron", apron, new[] { new Vector2(-0.02f, -0.005f), new Vector2(7, 0.02f), new Vector2(8, -0.3f) }, inner, false); s.Wall(grey, 0.95f, 0.3f, 0.3f, inner, i => Pit(s, i * s.T.Ds)); s.Rail((i, sd) => sd == inner && !Pit(s, i * s.T.Ds), 0.4f, true); s.Strip("Concourse", apron, new[] { new Vector2(0.6f, 0.02f), new Vector2(9, 0.05f), new Vector2(40, -0.1f) }, outer, false);
            s.Hoardings(0.2f, 0.06f, 0.78f, 0.5f, (u, sd) => sd != outer);
            // Stands most of the way round, higher on the start straight.
            var red = new Color(0.36f, 0.05f, 0.05f); var blue = new Color(0.07f, 0.12f, 0.24f); var a = new[] { Venue.Stand(0, 0.72f, red, 5000), Venue.Stand(1, 0.62f, red, 5000), Venue.Stand(2, 0.8f, red, 5000) }; var b = new[] { Venue.Stand(3, 0.5f, blue, 5000, true, 14), Venue.Stand(4, 0.38f, blue, 5000, true, 14) }; int gap = 0;
            s.Along("Stands", i => { if (gap > 0) { gap--; return null; } if (i % 9 == 8) { gap = s.Rnd.Next(1, 3); return null; } double u = i * 12.35; bool main = u < 330 || u > s.T.Length - 330; if (i % 2 == 0) { Vector3 p = s.At(u + 6, 0, out _, out Vector3 r, out float hw) + r * outer * (hw + 13); s.Spot("Lights", p + Vector3.up * (main ? 16.2f : 14.4f), (r * outer * 0.45f - Vector3.up).normalized, 150000, 4300, 150, 34, false, 30, 0); } return main ? s.Pick(a) : s.Pick(b); }, 12.35f, 8.5f, outer, outer > 0 ? 90 : -90);
            GameObject mast = Venue.Mast(27, 60000), low = Venue.Mast(19, 60000, 4, 2); int k = 0;
            for (double u = 20; u < s.T.Length - 20; u += 46, k++)
            {
                Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); Vector3 w = r * inner, at = p + w * (hw + 11.5f); s.Put(low, "Masts", at, Quaternion.LookRotation(-w)); Light l = s.Spot("Lights", at + Vector3.up * 20.5f - w * 0.6f, (-w * (hw + 6) - Vector3.up * 20).normalized, 3400000, s.R(4900, 5500), 118, 95, false, 45, 0.35f); s.Lamps.Add(l);
                if (k % 2 == 0) { Vector3 o = p - w * (hw + 29); s.Put(mast, "Masts", o, Quaternion.LookRotation(w)); s.Spot("Lights", o + Vector3.up * 29 + w * 1.4f, (w * (hw + 32) - Vector3.up * 27).normalized, 5000000, s.R(4900, 5500), 104, 130, false, 45, 0.35f); }
            }
            Infield(s, inner, apron); s.Gantry(420); Skyline(s);
            s.Daylight("qwantani_night_puresky", 200, 40, 0, 4000, 0.7f); s.Fog(900, 4, 90, new Color(0.93f, 0.96f, 1), 0.55f, 160); s.Camera(5.3f, 0.6f, -16, 4, 0); s.Reflections(90, 26, 34); s.Probes(3, 27, 16); return s.Save();
        }
        private static float Mean(TrackScene s) { double k = 0; foreach (var q in s.T.Samples) k += q.K; return (float)k; }
        private static bool Pit(TrackScene s, double u) => u < 260 || u > s.T.Length - 260;

        private static void Infield(TrackScene s, int inner, Material apron)
        {
            // Garages and hospitality along the start straight, trucks and tents behind, a big screen in each turn.
            Material wall = Mats.Surface("Pit_wall", "concrete_panels", 4, true, new Color(0.9f, 0.9f, 0.89f), 0.4f, 0.4f, 0.4f), glass = Mats.Plain("Glass_plain", new Color(0.03f, 0.035f, 0.035f), 0, 0.95f, 0.1f), frame = Mats.Plain("Stand_steel", new Color(0.32f, 0.34f, 0.36f), 0.2f, 0.45f, 0.4f); Quaternion I = Quaternion.identity; Vector3 X = Vector3.right, Y = Vector3.up, Z = Vector3.forward;
            var w = new MeshKit(); var g = new MeshKit(); var f = new MeshKit(); var lit = new MeshKit(); var door = new MeshKit(); const float W = 8, H = 4.2f, D = 12;
            w.Box(new Vector3(-W / 2, 0, D / 2), I, new Vector3(0.35f, H, D), 0.02f); w.Box(new Vector3(0, H, D / 2 - 0.6f), I, new Vector3(W, 0.45f, D + 1.4f), 0.03f, 1, true); w.Box(new Vector3(0, H + 3.4f, D / 2 - 0.3f), I, new Vector3(W, 0.35f, D + 2), 0.03f, 1, true); g.Face(new Vector3(W / 2, H + 0.45f, 1.4f), -X * W, Y * 2.95f, -Z); for (int i = 0; i < 4; i++) f.Box(new Vector3(-W / 2 + i * 2, H + 0.45f, 1.36f), I, new Vector3(0.07f, 2.95f, 0.09f), 0.008f);
            for (float x = -W / 2; x < W / 2; x += 1) f.Tube(new[] { new Vector3(x, H + 0.45f, -1.15f), new Vector3(x, H + 1.5f, -1.15f) }, 0.018f, 5); foreach (float y in new[] { 0.8f, 1.5f }) f.Tube(new[] { new Vector3(-W / 2, H + y, -1.15f), new Vector3(W / 2, H + y, -1.15f) }, 0.022f, 5, false); door.Face(new Vector3(W / 2, 0, D - 1), -X * W, Y * H, -Z); door.QuadM(new Vector3(-W / 2, 0.02f, 0), X * W, Z * D); foreach (float z in new[] { 3f, 8f }) lit.QuadM(new Vector3(-2.4f, H - 0.03f, z), X * 4.8f, -Z * 0.3f); lit.QuadM(new Vector3(-3, H + 3.37f, 3.4f), X * 6, -Z * 0.4f);
            GameObject bay = Kit.Made("Pit_bay2", 0.008f, (w, wall), (g, glass), (f, frame), (door, Mats.Surface("Pit_floor", "concrete_floor_worn_001", 3, true, Color.white, 0.3f, 0.3f)), (lit, Mats.Glow("Pit_lamp", new Color(1, 0.96f, 0.9f), 6000)));
            s.Along("Pits", i => bay, 8.05f, 27, inner, inner > 0 ? 90 : -90, u => u < 190 || u > s.T.Length - 210); s.Strip("Pit_lane", apron, new[] { new Vector2(8, 0.03f), new Vector2(42, 0.04f), new Vector2(44, -0.2f) }, inner, false, i => Pit(s, i * s.T.Ds));
            for (double u = 6; u < s.T.Length; u += s.R(9, 16)) if (u < 200 || u > s.T.Length - 215) { Vector3 p = s.At(u, 0, out Vector3 t, out Vector3 r, out float hw) + r * inner * (hw + s.R(46, 60)); s.Put(Venue.Container(1, s.Rnd.Next(8)), "Paddock", p, Quaternion.LookRotation(r) * Quaternion.Euler(0, s.R(-3, 3), 0)); s.Point("Lights", s.At(u, 0) + r * inner * (hw + 31) + Vector3.up * 3.4f, 42000, 4300, 24, null, 0); }
            for (int e = 0; e < 5; e++)
            {
                double u = s.T.Length * (0.16 + 0.17 * e); Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw) + r * inner * (hw + 24); var post = new MeshKit(); var face = new MeshKit(); foreach (float x in new[] { -5f, 5f }) Venue.Lattice(post, new Vector3(x, -0.3f, -0.7f), new Vector3(x, 13, -0.7f), 0.8f, 0.05f, 1.2f); post.Box(new Vector3(0, 6, -0.1f), I, new Vector3(13, 7.4f, 0.5f), 0.05f, 1, true); face.Quad(new Vector3(6.3f, 8.9f, 0.17f), new Vector3(-12.6f, 0, 0), new Vector3(0, 1.58f, 0), new Rect(0, 0, 1, 1));
                s.Put(Kit.Made("Screen_oval", 0.004f, (post, frame), (face, Trackside.Banner(s.Def.Id, 420))), "Screens", p, Quaternion.LookRotation(-r * inner));
            }
            GameObject gen = Kit.Prop("portable_generator", 0.012f), flood = Kit.Prop("flood_lights", 0.012f); for (int i = 0; i < 40; i++) { double u = s.R(0, (float)s.T.Length); if (Pit(s, u)) continue; Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw) + r * inner * (hw + s.R(9.5f, 14)); s.Put(s.Chance(0.5) ? gen : flood, "Paddock", p, Quaternion.LookRotation(-r * inner)); }
        }
        /// <summary>The town beyond the car parks: only its lights show.</summary>
        private static void Skyline(TrackScene s)
        {
            Vector3 c = s.Middle(); var k = new MeshKit(); var dark = new MeshKit(); for (int i = 0; i < 900; i++) { float a = s.R(0, Mathf.PI * 2), d = s.R(750, 2100); k.Box(c + new Vector3(Mathf.Sin(a) * d, s.R(4, 16) + (s.Chance(0.12) ? s.R(10, 60) : 0), Mathf.Cos(a) * d), Quaternion.Euler(0, a * Mathf.Rad2Deg, 0), Vector3.one * s.R(0.5f, 1.3f), 0.05f, 1, true); }
            s.Static("Town_lights", "Horizon", k, Mats.Glow("Town_light", new Color(1, 0.72f, 0.4f), 3500), false); Material hill = Nature.Soil("Night_land", "leafy_grass", new Color(0.4f, 0.45f, 0.35f), 5, "aerial_grass_rock", new Color(0.4f, 0.42f, 0.35f), 9, "dark_rock", Color.white, 9, 0.4f); s.Horizon(hill, 330, 4200, (x, z, r) => -1.5f + Nature.Noise(x, z, 700) * 170 * Mathf.InverseLerp(900, 3800, r));
        }
    }
}
