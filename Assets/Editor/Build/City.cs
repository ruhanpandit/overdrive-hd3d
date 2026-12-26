using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>Neon City: closed avenues of an old downtown, at night, after hours of rain.</summary>
    public static class City
    {
        private static TrackScene s;
        private const string Apt = "modular_urban_apartments_facade", Fac = "modular_factory_facade";
        private const float Walk = 6.2f;
        private static readonly List<(Vector3 a, Vector3 b, float depth)> taken = new List<(Vector3, Vector3, float)>();
        private static readonly List<MeshKit> towers = new List<MeshKit>(); private static Material[] towerMats; private static Vector2[] towerTile;
        private static MeshKit roofs, ledges, dark;

        [MenuItem("Overdrive/Build Neon City")]
        public static string Build()
        {
            Kit.Forget(); taken.Clear(); signs.Clear(); boards.Clear(); blades.Clear(); s = new TrackScene("neon-city"); s.Info.night = true; s.Info.wetness = 1; s.Info.rain = 0.55f;
            Kit.Override = Materials; roofs = new MeshKit(); ledges = new MeshKit(); dark = new MeshKit();
            towerMats = new[] { Mats.Facade("Facade002", new Vector2(16, 10), 0.9f, 26, 0.3f, 0.2f), Mats.Facade("Facade009", new Vector2(8, 20), 0.75f, 34, 0.2f, 0.1f), Mats.Facade("Facade013", new Vector2(32, 32), 0.42f, 20), Mats.Facade("Facade017", new Vector2(12, 12), 0.45f, 24),
                Mats.Facade("Facade018B", new Vector2(6, 6), 0.36f, 15, 0.6f, 0.7f), Mats.Facade("Facade019B", new Vector2(6, 6), 0.36f, 16, 0.6f, 0.7f), Mats.Facade("Facade020B", new Vector2(6, 6), 0.36f, 15, 0.6f, 0.7f), Mats.Facade("Facade023A", new Vector2(8, 8), 0.4f, 15, 0.4f, 0.2f) };
            towerTile = new[] { new Vector2(28, 36), new Vector2(36, 72), new Vector2(100, 112), new Vector2(42, 43), new Vector2(24, 21), new Vector2(24, 21), new Vector2(24, 21), new Vector2(30, 29) };
            towers.Clear(); foreach (Material _ in towerMats) towers.Add(new MeshKit());

            Road(); Streets(); Skyline(); Lamps(); Furniture(); Start();
            for (int i = 0; i < towers.Count; i++) s.Static("Towers_" + i, "Towers", towers[i], towerMats[i], false);
            s.Static("Roofs", "Towers", roofs, Mats.Surface("Roof_felt", "concrete_layers_02", 4, true, new Color(0.35f, 0.35f, 0.36f)), false);
            s.Static("Ledges", "Towers", ledges, Mats.Surface("Ledge_stone", "concrete_wall_006", 3, true, new Color(0.62f, 0.6f, 0.57f), 0.6f, 0.6f, 0.8f), false);
            s.Static("Dark_metal", "Towers", dark, Mats.Surface("Dark_metal", "PaintedMetal001", 1.5f, true, new Color(0.09f, 0.095f, 0.1f), 0.1f, 0.4f), false);
            Light_();
            Kit.Override = null; return s.Save();
        }

        private static Material Materials(string name, string variant)
        {
            if (name == Apt + "_glass" || name.StartsWith(Fac + "_windows_glass") || name == Fac + "_glass") { Material m = Mats.Make("Room_flat", "Room"); m.SetTexture("_InteriorMap", Mats.Tex("Assets/Art/Interiors/Interiors_BC")); m.SetVector("_RoomSize", new Vector4(3, 3, 4.5f, 1)); m.SetFloat("_LitShare", 0.42f); m.SetFloat("_Nits", 11); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; return m; }
            if (name.StartsWith("concrete_road_barrier_02") && variant.Length > 1) return Trackside.Tinted("concrete_road_barrier_02", name, variant, variant == "_pale" ? new Color(1, 0.98f, 0.94f) : variant == "_dark" ? new Color(0.52f, 0.51f, 0.5f) : new Color(1.35f, 1.33f, 1.28f), variant == "_dark" ? 0.75f : 0.4f);
            if (variant.Length > 1 && (name == Apt + "_plaster" || name == Fac + "_brick")) return Wall(variant);
            return null;
        }
        private static Material Wall(string v)
        {
            switch (v)
            {
                case "_red": return Mats.Surface("Wall_red", "red_brick", 2.2f, true, new Color(0.8f, 0.74f, 0.7f), 0.7f, 0.5f, 0.6f);
                case "_brown": return Mats.Surface("Wall_brown", "brick_wall_10", 2.4f, true, new Color(0.62f, 0.52f, 0.46f), 0.7f, 0.6f, 0.7f);
                case "_cream": return Mats.Surface("Wall_cream", "painted_plaster_wall", 3, true, new Color(0.74f, 0.69f, 0.58f), 0.5f, 0.6f, 0.9f);
                case "_grey": return Mats.Surface("Wall_grey", "concrete_wall_006", 3, true, new Color(0.7f, 0.7f, 0.7f), 0.6f, 0.6f, 0.9f);
                default: return Mats.Surface("Wall_green", "painted_plaster_wall", 3, true, new Color(0.36f, 0.42f, 0.37f), 0.5f, 0.6f, 0.9f);
            }
        }

        // ------------------------------------------------ road and pavement
        private static bool Tyres(double u, int side) => s.Outside(u, side, 6) > 0.0135f;

        private static void Road()
        {
            Material m = Mats.Make("Road_city", "Road"); void T(string p, string t) => m.SetTexture(p, Mats.Tex("Assets/Art/Textures/" + t));
            T("_BaseMap", "Asphalt025C/Asphalt025C_BC"); T("_NormalMap", "Asphalt025C/Asphalt025C_N"); T("_MaskMap", "Asphalt025C/Asphalt025C_M"); T("_WornBase", "Asphalt026C/Asphalt026C_BC"); T("_WornNormal", "Asphalt026C/Asphalt026C_N"); T("_WornMask", "Asphalt026C/Asphalt026C_M"); T("_LineMap", "Leaking004/Leaking004_BC");
            m.SetFloat("_Lanes", 8); m.SetFloat("_Crossings", 187); m.SetFloat("_Puddles", 0.5f); m.SetFloat("_Wear", 0.55f); m.SetFloat("_Rubber", 0.4f); m.SetFloat("_Tiling", 0.34f); m.SetFloat("_WornTiling", 0.3f); m.SetFloat("_EdgeInset", 0.6f); s.Road(m);
            Material kerb = Mats.Surface("Kerb_granite", "granite_tile", 1.6f, true, new Color(0.62f, 0.62f, 0.62f), 0.4f, 0.6f), slab = Mats.Surface("Pavement", "concrete_pavement", 2.4f, true, new Color(0.72f, 0.7f, 0.68f), 0.6f, 0.7f);
            s.Strip("Gutter", Mats.Surface("Gutter", "concrete_layers_02", 2, true, new Color(0.5f, 0.5f, 0.5f), 0.7f, 0.8f), new[] { new Vector2(-0.02f, 0.004f), new Vector2(0.62f, 0.004f) }, 0, false);
            s.Strip("Kerb", kerb, new[] { new Vector2(0.62f, 0), new Vector2(0.62f, 0.13f), new Vector2(0.65f, 0.15f), new Vector2(0.92f, 0.15f) }, 0, false);
            s.Strip("Pavement", slab, new[] { new Vector2(0.92f, 0.15f), new Vector2(3.2f, 0.17f), new Vector2(Walk + 0.4f, 0.2f), new Vector2(Walk + 3, 0.2f) }, 0, false);
            GameObject[] bar = { Kit.Prop("concrete_road_barrier_02", 0.008f), Kit.Piece("concrete_road_barrier_02", 0.008f, "_pale", true), Kit.Piece("concrete_road_barrier_02", 0.008f, "_dark", true), Kit.Piece("concrete_road_barrier_02", 0.008f, "_white", true) }; GameObject bar2 = Kit.Prop("concrete_road_barrier", 0.008f);
            foreach (int side in new[] { -1, 1 }) s.Along("Barriers", i => { if ((i / 37) % 5 == 3) return bar2; int h = (i * 7919 + side * 31) % 23; bool white = (i / 26 + side) % 6 == 0; return white && i % 2 == 0 ? bar[3] : h < 10 ? bar[0] : h < 16 ? bar[1] : bar[2]; }, 1.575f, 0.32f, side, 90, u => !Tyres(u, side));
            foreach (int side in new[] { -1, 1 }) s.Along("Barriers", i => bar[i % 3], 1.575f, 1.5f, side, 90, u => Tyres(u, side), 0.15f);
            s.TyreWalls(Tyres); s.Hoardings(-0.03f, 0.1f, 0.78f, 0.16f, Tyres); s.Chevrons(0.012f, 0.75f, 1.35f);
            GameObject lid = Kit.Prop("water_manhole_cover", 0.006f); for (double u = 25; u < s.T.Length - 20; u += s.R(26, 60)) s.Put(lid, "Covers", s.At(u, s.R(-11, 11)) + Vector3.up * 0.003f, Quaternion.Euler(0, s.R(0, 360), 0));
            // Debris fence behind the outside of the bends.
            Material mesh = Mats.Model("modular_chainlink_fence", "modular_chainlink_fence_wire", true); mesh.SetVector("_Tiling", new Vector4(0.52f, 0.52f, 0, 0)); Material post = Mats.Surface("Galvanised", "Metal009", 1, true, new Color(0.5f, 0.51f, 0.52f), 0.1f, 0.4f);
            foreach (int side in new[] { -1, 1 })
            {
                bool Outside(int i) { double k = 0; for (int q = -12; q <= 12; q += 4) k += s.T.Samples[(i + q + s.T.N) % s.T.N].K; return k / 7 * side > 0.0045; }
                s.Strip("Fence", mesh, new[] { new Vector2(0.62f, 1.05f), new Vector2(0.62f, 3.6f), new Vector2(0.35f, 4.05f) }, side, false, Outside);
                var k2 = new MeshKit(); for (int i = 0; i < s.T.N; i += 2) if (Outside(i)) { Vector3 p = s.At(i * s.T.Ds, 0, out _, out Vector3 r, out float hw) + r * side * (hw + 0.66f); k2.Tube(new[] { p, p + Vector3.up * 3.6f, p + Vector3.up * 4.05f - r * side * 0.28f }, 0.03f, 8); }
                s.Static("FencePosts" + side, "Fence", k2, post);
            }
            Material ground = Mats.Surface("City_ground", "concrete_layers_02", 5, true, new Color(0.42f, 0.42f, 0.42f), 0.7f, 0.8f); s.Ground(ground, 170, 8, (x, z, d, h) => h + 0.05f);
        }

        // ------------------------------------------------ buildings along the street

        private static void Streets()
        {
            foreach (int side in new[] { -1, 1 })
            {
                double u = side > 0 ? 6 : 14; Vector3 last = Vector3.positiveInfinity; int guard = 0;
                while (u < s.T.Length - 14 && guard++ < 900)
                {
                    int n = s.Rnd.Next(4, 10); bool placed = false; float gap = s.Chance(0.16) ? s.R(9, 13) : s.Chance(0.2) ? 3 : 0.05f;
                    for (; n >= 2 && !placed; n--)
                    {
                        float w = n * 3; Vector3 a = s.At(u, 0, out _, out Vector3 ra, out float ha); a += ra * side * (ha + Walk + 0.6f); if ((a - last).magnitude < gap && last.x < 1e8f) break;
                        double u1 = u; Vector3 b = a; for (int q = 0; q < 200 && (b - a).magnitude < w; q++) { u1 += 0.5; b = s.At(u1, 0, out _, out Vector3 rb, out float hb); b += rb * side * (hb + Walk + 0.6f); }
                        Vector3 f = (b - a); f.y = 0; f.Normalize(); b = a + f * w; Vector3 outN = Vector3.Cross(Vector3.up, f) * (side > 0 ? 1 : -1); // away from the road
                        float depth = 14; if (Vector3.Dot(outN, ra * side) < 0) outN = -outN;
                        bool ok = true; for (int q = 0; q <= 4 && ok; q++) { Vector3 p = Vector3.Lerp(a, b, q / 4f); ok = s.Clear(p) > Walk - 0.9f && s.Clear(p + outN * depth) > Walk - 0.9f && s.Clear(p + outN * depth * 0.5f) > Walk - 0.9f; }
                        if (!ok) continue; if (Overlaps(a, b, outN, depth)) continue;
                        s.Clear((a + b) / 2, out float ground); a.y = b.y = ground + 0.18f; Building(a, b, -outN, n, depth, side); taken.Add((a, b, depth)); last = b; u = u1; placed = true;
                    }
                    if (!placed) u += 3;
                }
            }
        }
        private static bool Overlaps(Vector3 a, Vector3 b, Vector3 back, float depth)
        {
            foreach ((Vector3 c, Vector3 d, float dep) in taken) { Vector3 m = (c + d) / 2; for (int i = 0; i <= 3; i++) for (int j = 0; j <= 2; j++) { Vector3 p = Vector3.Lerp(a, b, i / 3f) + back * depth * j / 2f; Vector3 f = (d - c).normalized, o = p - c; float x = Vector3.Dot(o, f), l = (d - c).magnitude; Vector3 n = Vector3.Cross(Vector3.up, f); float z = Vector3.Dot(o, n); if (x > 0.2f && x < l - 0.2f && Mathf.Abs(z) < dep - 0.2f && Mathf.Abs(z) > 0.05f) return true; } }
            return false;
        }

        /// <summary>a to b is the street front; n faces the road.</summary>
        private static void Building(Vector3 a, Vector3 b, Vector3 n, int bays, float depth, int side)
        {
            if (Vector3.Dot(Vector3.Cross(Vector3.up, n), b - a) > 0) (a, b) = (b, a); // a is on the left as seen from the street
            Vector3 r = (b - a).normalized; Quaternion q = Quaternion.LookRotation(n); float w = bays * 3; double kind = s.Rnd.NextDouble(); float shopH = 3.9f; int floors = s.Rnd.Next(2, 6);
            // Ground floor.
            string wall = s.Pick("_red", "_brown", "_cream", "_grey", "_green"); Vector3 Bay(float i) => a + r * (i * 3 + 1.5f);
            for (int i = 0; i < bays;)
            {
                bool two = i + 1 < bays; if (two && s.Chance(0.82)) { Shop(a + r * (i * 3 + 3), q, n, wall); i += 2; continue; }
                if (s.Chance(0.5)) { Shutter(Bay(i), q, n, wall); i++; continue; }
                Ground(Bay(i), q, wall, shopH); i++;
            }
            float y = shopH;
            if (kind < 0.52) { Panels(Apt, a, r, q, bays, floors, y, wall); y += floors * 3; }
            else if (kind < 0.72) { Panels(Fac, a, r, q, bays, floors, y, wall == "_cream" || wall == "_green" ? "_red" : wall); y += floors * 3; }
            else { int t = s.Rnd.Next(towers.Count); float h = s.R(18, 46); Tower(t, a + Vector3.up * y, r, -n, w, depth, h, s.R(0, 9)); y += h; }
            // Sides and back of the masonry, roof, parapet and plant.
            MeshKit k = s.Bin(Wall(wall), a); Vector3 up = Vector3.up * (kind < 0.72 ? y : shopH);
            k.QuadM(b, -n * depth, up, 0.6f); k.QuadM(a - n * depth, n * depth, up, 0.6f); k.QuadM(b - n * depth, -r * w, up, 0.6f);
            roofs.QuadM(a + Vector3.up * y, r * w, -n * depth); Vector3 c = (a + b) / 2 + Vector3.up * y;
            ledges.Box(c + n * -0.14f, q, new Vector3(w + 0.1f, 0.9f, 0.3f), 0.04f); ledges.Box(c - n * (depth - 0.15f), q, new Vector3(w, 0.9f, 0.3f), 0.03f); foreach (int e in new[] { -1, 1 }) ledges.Box(c + r * e * (w / 2 - 0.15f) - n * depth / 2, q, new Vector3(0.3f, 0.9f, depth), 0.03f);
            ledges.Box((a + b) / 2 + Vector3.up * (shopH - 0.2f) + n * 0.06f, q, new Vector3(w, 0.22f, 0.24f), 0.03f);
            for (int i = 0; i < 3; i++) dark.Box(c + r * s.R(-w / 2 + 2, w / 2 - 2) - n * s.R(3, depth - 2), q, new Vector3(s.R(1.2f, 3), s.R(1, 2.4f), s.R(1.2f, 2.4f)), 0.04f);
            if (s.Chance(0.4) && kind < 0.72) { int v = Fresh(8, 5, blades); Blade(a + r * s.R(1, w - 1) + n * 0.1f + Vector3.up * (shopH + s.R(1.2f, 2.2f)), n, r, v); }
            if (kind >= 0.72 && s.Chance(0.5) || kind < 0.72 && floors <= 3 && s.Chance(0.35)) Billboard((a + b) / 2 + Vector3.up * (kind < 0.72 ? y + 1.4f : shopH + s.R(5, 9)) + n * (kind < 0.72 ? -1 : 0.25f), n, r, Mathf.Min(w - 1, 10), kind < 0.72);
            if (kind < 0.52 && floors >= 3 && bays >= 4 && s.Chance(0.55)) FireEscape(a + r * (3 * s.Rnd.Next(1, bays - 1)) + n * 0.05f + Vector3.up * shopH, q, floors);
        }

        private static readonly string[] aptWin = { "window_centered_large_02", "window_centered_small_02", "window_centered_double_02", "window_centered_large_01", "window_centered_small_01", "window_centered_double_01" };
        private static readonly string[] facWin = { "window_centered_large_02", "window_centered_medium_02", "window_centered_double_02", "window_centered_large_01", "window_centered_medium_01", "window_centered_double_01" };
        private static void Panels(string id, Vector3 a, Vector3 r, Quaternion q, int bays, int floors, float y, string wall)
        {
            string[] set = id == Apt ? aptWin : facWin; string main = s.Pick(set), alt = s.Pick(set); GameObject blank = Kit.Piece(id, 0.01f, wall, false, "wall_standard_standard_01"), crown = Kit.Piece(id, 0.006f, wall, false, "crown_standard_standard_01"), cornice = Kit.Piece(id, 0.004f, wall, false, id == Apt ? "cornice_standard_standard_01" : "cornice01_standard_standard_01");
            for (int f = 0; f < floors; f++) for (int i = 0; i < bays; i++)
                {
                    Vector3 p = a + r * (i * 3 + 3) + Vector3.up * (y + f * 3); string w = (i % 3 == 1) ? alt : main; if (s.Chance(0.04)) { s.Put(blank, "Buildings", p, q); continue; }
                    s.Put(Kit.Piece(id, 0.006f, wall, false, "wall_" + w), "Buildings", p, q); s.Put(Kit.Piece(id, 0.008f, "", false, w), "Buildings", p, q);
                    if (f % 2 == 0) s.Put(cornice, "Buildings", p, q);
                    if (s.Chance(0.10)) s.Put(Kit.Prop("exterior_aircon_unit", 0.02f, "exterior_aircon_unit"), "Props", p + q * new Vector3(s.R(1.0f, 2.0f), 0.1f, 0.25f), q);
                }
            for (int i = 0; i < bays; i++) s.Put(crown, "Buildings", a + r * (i * 3 + 3) + Vector3.up * (y + floors * 3 - 0.35f), q);
        }

        private static void Ground(Vector3 p, Quaternion q, string wall, float h)
        {
            Vector3 Q = p;
            string d = s.Pick("door_centered_large_01", "door_centered_small_01"); Vector3 corner = p - q * new Vector3(1.5f, 0, 0); s.Put(Kit.Piece(Apt, 0.006f, wall, false, "wall_" + d), "Buildings", corner, q); s.Put(Kit.Piece(Apt, 0.008f, "", false, d), "Buildings", corner, q);
            MeshKit k = s.Bin(Wall(wall), Q); k.QuadM(p + q * new Vector3(1.5f, 3, 0), q * new Vector3(-3, 0, 0), Vector3.up * (h - 3)); 
            s.Point("Shop lights", p + q * new Vector3(0, 2.7f, 0.5f), 700, 3000, 6);
        }

        private static void Shutter(Vector3 p, Quaternion q, Vector3 n, string wall)
        {
            Vector3 Q = p;
            MeshKit k = s.Bin(Wall(wall), Q); void B(float x0, float x1, float y0, float y1) => k.QuadM(p + q * new Vector3(-x0, y0, 0), q * new Vector3(x0 - x1, 0, 0), Vector3.up * (y1 - y0));
            B(-1.5f, -1.05f, 0, 3.9f); B(1.05f, 1.5f, 0, 3.9f); B(-1.05f, 1.05f, 2.4f, 3.9f); 
            s.Put(Kit.Prop("rollershutter_window_01", 0.01f, s.Chance(0.6) ? "rollershutter_window_01_graffiti" : "rollershutter_window_01"), "Buildings", p + Vector3.up * 0.5f, q);
            if (s.Chance(0.6)) { MeshKit pk = s.Bin(Trackside.Print("Posters", "Posters_BC", 0.5f, 0.2f), Q, "Posters"); int v = s.Rnd.Next(12), n2 = s.Rnd.Next(2, 6); for (int i = 0; i < n2; i++) Trackside.Poster(pk, p + q * new Vector3(-1.27f + 2.54f * (i % 2) + s.R(-0.02f, 0.02f), 0.6f + i / 2 * 0.86f, 0.012f + i * 0.002f), q * Quaternion.Euler(0, 0, s.R(-2.5f, 2.5f)), s.Chance(0.5) ? v : s.Rnd.Next(12), 0.42f); }
            MeshKit base_ = s.Bin(Wall(wall), Q); base_.Box(p + q * new Vector3(0, 0, -0.05f), q, new Vector3(2.1f, 0.55f, 0.25f), 0.02f); 
        }

        /// <summary>A 6 m shop unit: stall riser, framed glass, recessed door, fascia with a lit sign, sometimes an awning.</summary>
        private static void Shop(Vector3 c, Quaternion q, Vector3 n, string wall)
        {
            Vector3 Q = c;
            int v = s.Rnd.Next(4); var frame = new MeshKit(); var glass = new MeshKit(); var stone = new MeshKit(); Quaternion I = Quaternion.identity;
            stone.Box(new Vector3(-2.88f, 0, -0.1f), I, new Vector3(0.24f, 3.9f, 0.4f), 0.015f); stone.Box(new Vector3(2.88f, 0, -0.1f), I, new Vector3(0.24f, 3.9f, 0.4f), 0.015f); stone.Box(new Vector3(0, 3.62f, -0.12f), I, new Vector3(5.6f, 0.28f, 0.34f), 0.015f);
            float dx = v == 0 ? 0 : v == 1 ? 1.9f : v == 2 ? -1.9f : 1.9f; // door
            void Pane(float x0, float x1, float y0)
            {
                glass.Quad(new Vector3(x1, y0, -0.06f), new Vector3(x0 - x1, 0, 0), new Vector3(0, 2.85f - y0, 0), new Rect(0, 0, 1, 1)); int m = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 1.4f));
                for (int i = 0; i <= m; i++) frame.Box(new Vector3(Mathf.Lerp(x0, x1, i / (float)m), y0, -0.05f), I, new Vector3(0.055f, 2.85f - y0, 0.09f), 0.006f);
                frame.Box(new Vector3((x0 + x1) / 2, 2.35f, -0.05f), I, new Vector3(x1 - x0, 0.05f, 0.08f), 0.006f); frame.Box(new Vector3((x0 + x1) / 2, y0 - 0.04f, -0.05f), I, new Vector3(x1 - x0, 0.07f, 0.12f), 0.006f); if (y0 > 0.2f) stone.Box(new Vector3((x0 + x1) / 2, 0, -0.06f), I, new Vector3(x1 - x0, y0 - 0.04f, 0.16f), 0.01f);
            }
            float riser = v == 3 ? 0.12f : 0.5f; if (dx - 0.55f > -2.7f) Pane(-2.76f, dx - 0.55f, riser); if (dx + 0.55f < 2.7f) Pane(dx + 0.55f, 2.76f, riser);
            glass.Quad(new Vector3(dx + 0.5f, 0.12f, -0.3f), new Vector3(-1, 0, 0), new Vector3(0, 2.7f, 0), new Rect(0, 0, 1, 1)); foreach (float x in new[] { -0.52f, 0.52f }) frame.Box(new Vector3(dx + x, 0, -0.2f), I, new Vector3(0.06f, 2.85f, 0.32f), 0.006f); frame.Box(new Vector3(dx, 0, -0.29f), I, new Vector3(1, 0.14f, 0.06f), 0.006f); frame.Box(new Vector3(dx, 1.0f, -0.27f), I, new Vector3(1, 0.05f, 0.05f), 0.005f); frame.Tube(new[] { new Vector3(dx - 0.36f, 0.85f, -0.2f), new Vector3(dx - 0.36f, 1.5f, -0.2f) }, 0.014f, 8);
            frame.Box(new Vector3(0, 2.85f, -0.03f), I, new Vector3(5.52f, 0.8f, 0.12f), 0.01f);
            Material room = Mats.Make("Room_shop", "Room"); room.SetTexture("_InteriorMap", Mats.Tex("Assets/Art/Interiors/Interiors_BC")); room.SetVector("_RoomSize", new Vector4(5.6f, 3, 6, 0)); room.SetFloat("_LitShare", 0.8f); room.SetFloat("_Nits", 13); room.SetFloat("_Shop", 1); room.SetFloat("_Dirt", 0.25f); room.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            Color[] cols = { new Color(0.03f, 0.03f, 0.032f), new Color(0.05f, 0.09f, 0.07f), new Color(0.2f, 0.05f, 0.04f), new Color(0.32f, 0.32f, 0.33f) };
            s.Put(Kit.Made("Shop_" + v, 0.008f, (frame, Mats.Plain("Shopframe_" + v, cols[v], v == 3 ? 0.8f : 0, 0.55f, 0.35f)), (glass, room), (stone, Mats.Surface("Shop_stone", "granite_tile", 1.2f, true, new Color(0.4f, 0.4f, 0.41f), 0.3f, 0.5f))), "Buildings", c, q);
            MeshKit top = s.Bin(Wall(wall), Q); top.QuadM(c + q * new Vector3(2.8f, 2.85f, -0.13f), q * new Vector3(-5.6f, 0, 0), Vector3.up * 1.05f); 
            // Sign.
            int sign = Fresh(32, 14, signs); var face = new MeshKit(); var u = new Rect(sign % 4 / 4f, 1 - (sign / 4 + 1) / 8f, 0.25f, 0.125f); float sw = 3.0f, sh = 0.75f; face.Quad(new Vector3(sw / 2, 0, 0.13f), new Vector3(-sw, 0, 0), new Vector3(0, sh, 0), u);
            var box = new MeshKit(); box.Box(Vector3.zero, I, new Vector3(sw + 0.08f, sh + 0.05f, 0.24f), 0.02f); float off = s.R(-1, 1); s.Put(Kit.Made("Sign_" + sign, 0.008f, (face, Mats.Sign("Signs_H", "SignsH", 62)), (box, Mats.Plain("Sign_case", new Color(0.12f, 0.12f, 0.12f), 0.6f, 0.4f, 0.5f))), "Signs", c + q * new Vector3(off, 2.88f, 0.12f), q);
            if (s.Chance(0.35)) Awning(c, q, s.Rnd.Next(3));
            if (s.Chance(0.45)) return;
            Light l = s.Spot("Shop lights", c + q * new Vector3(0, 2.7f, 0.1f), q * new Vector3(0, -0.75f, 1), 4200, s.Pick(2900, 3400, 4300, 5600), 130, 14, false, 10, 0.3f); l.name = "Shop";
        }
        private static readonly Queue<int> signs = new Queue<int>(), boards = new Queue<int>(), blades = new Queue<int>();
        /// <summary>A random number that was not among the last few drawn from the same queue.</summary>
        private static int Fresh(int n, int apart, Queue<int> q) { int v; do v = s.Rnd.Next(n); while (q.Contains(v)); q.Enqueue(v); if (q.Count > apart) q.Dequeue(); return v; }
        private static void Awning(Vector3 c, Quaternion q, int v)
        {
            var cloth = new MeshKit(); var fr = new MeshKit(); float w = 5.5f, d = 1.25f; cloth.QuadM(new Vector3(w / 2, 2.35f, d), new Vector3(-w, 0, 0), new Vector3(0, 0.55f, -d)); cloth.QuadM(new Vector3(w / 2, 2.08f, d), new Vector3(-w, 0, 0), new Vector3(0, 0.27f, 0)); cloth.QuadM(new Vector3(-w / 2, 2.35f, d), new Vector3(w, 0, 0), new Vector3(0, 0.55f, -d));
            foreach (float x in new[] { -w / 2 + 0.05f, w / 2 - 0.05f }) fr.Tube(new[] { new Vector3(x, 2.33f, d), new Vector3(x, 2.4f, 0.05f) }, 0.016f, 6);
            Color[] col = { new Color(0.24f, 0.05f, 0.04f), new Color(0.04f, 0.12f, 0.09f), new Color(0.38f, 0.35f, 0.29f) }; s.Put(Kit.Made("Awning_" + v, 0.01f, (cloth, Mats.Plain("Awning_" + v, col[v], 0, 0.35f, 0.7f, 0.5f)), (fr, Mats.Plain("Awning_frame", new Color(0.4f, 0.4f, 0.4f), 0.9f, 0.5f))), "Props", c, q);
        }
        private static void Blade(Vector3 p, Vector3 n, Vector3 r, int v)
        {
            var face = new MeshKit(); var u = new Rect(v / 8f, 0, 0.125f, 1); float w = 0.95f, h = 3.8f; face.Quad(new Vector3(0.13f, 0, 0.25f), new Vector3(0, 0, w), new Vector3(0, h, 0), u); face.Quad(new Vector3(-0.13f, 0, 0.25f + w), new Vector3(0, 0, -w), new Vector3(0, h, 0), u);
            var box = new MeshKit(); box.Box(new Vector3(0, -0.03f, 0.25f + w / 2), Quaternion.identity, new Vector3(0.24f, h + 0.06f, w + 0.06f), 0.02f, 1, true); foreach (float y in new[] { 0.4f, h - 0.4f }) box.Tube(new[] { new Vector3(0, y, -0.05f), new Vector3(0, y, 0.3f) }, 0.03f, 8);
            s.Put(Kit.Made("Blade_" + v, 0.006f, (face, Mats.Sign("Signs_V", "SignsV", 70)), (box, Mats.Plain("Sign_case", new Color(0.12f, 0.12f, 0.12f), 0.6f, 0.4f, 0.5f))), "Signs", p, Quaternion.LookRotation(n));
            Color[] c = { new Color(1, 0.3f, 0.25f), new Color(1, 0.9f, 0.85f), new Color(0.45f, 0.7f, 1), new Color(1, 0.8f, 0.3f), new Color(1, 0.35f, 0.3f), new Color(1, 0.72f, 0.4f), new Color(0.35f, 0.9f, 0.6f), new Color(0.4f, 0.6f, 1) }; s.Point("Sign lights", p + n * 1.6f + Vector3.up * 1.2f, 1500, 5000, 12, c[v]);
        }
        private static void Billboard(Vector3 p, Vector3 n, Vector3 r, float w, bool roof)
        {
            int v = Fresh(8, 5, boards); var face = new MeshKit(); var u = new Rect(v % 2 * 0.5f, 1 - (v / 2 + 1) / 4f, 0.5f, 0.25f); w = 10; float h = 5; face.Quad(new Vector3(w / 2, 0, 0.16f), new Vector3(-w, 0, 0), new Vector3(0, h, 0), u);
            var fr = new MeshKit(); fr.Box(new Vector3(0, -0.1f, 0), Quaternion.identity, new Vector3(w + 0.3f, h + 0.2f, 0.28f), 0.03f, 1, true); for (int i = 0; i < 5; i++) { float x = -w / 2 + 1 + i * (w - 2) / 4; fr.Tube(new[] { new Vector3(x, -1.5f, -0.1f), new Vector3(x, h * 0.6f, -0.1f) }, 0.07f, 8); fr.Tube(new[] { new Vector3(x, -1.5f, -2), new Vector3(x, h * 0.6f, -0.1f) }, 0.05f, 8); }
            s.Put(Kit.Made("Billboard_" + v, 0.004f, (face, Mats.Sign("Billboards", "Billboards", 38)), (fr, Mats.Plain("Billboard_frame", new Color(0.18f, 0.18f, 0.18f), 0.8f, 0.4f, 0.6f))), "Signs", p, Quaternion.LookRotation(n)); s.Point("Sign lights", p + n * 5 + Vector3.up * 2, 5000, 5600, 26);
        }
        private static void FireEscape(Vector3 p, Quaternion q, int floors)
        {
            GameObject pf = Kit.Piece("modular_fire_escape", 0.008f, "", false, "modular_fire_escape_platform_middle"), rail = Kit.Piece("modular_fire_escape", 0.008f, "", false, "modular_fire_escape_railing_middle"), st = Kit.Piece("modular_fire_escape", 0.008f, "", false, "modular_fire_escape_stairs");
            for (int f = 0; f < floors; f++) { Vector3 at = p + Vector3.up * (f * 3 + 0.35f) + q * new Vector3(0, 0, 0.72f); s.Put(pf, "Props", at, q); s.Put(rail, "Props", at, q); if (f + 1 < floors) { GameObject g = s.Put(st, "Props", at, q); g.transform.localScale = new Vector3(1, 3f / 4.01f, 1); } }
        }

        // ------------------------------------------------ further back

        private static void Tower(int t, Vector3 a, Vector3 r, Vector3 back, float w, float d, float h, float seed)
        {
            MeshKit k = towers[t]; Vector2 tile = towerTile[t]; float ox = Mathf.Floor(seed * 7) / 6f; Vector4 sd = new Vector4(seed, 0, 0, 0); void F(Vector3 o, Vector3 dir, float len) { k.Quad(o, dir * len, Vector3.up * h, new Rect(ox, 0, Mathf.Max(1, Mathf.Round(len / tile.x * 12)) / 12f, h / tile.y), 0.8f, 1, sd); }
            F(a, r, w); F(a + r * w, back, d); F(a + r * w + back * d, -r, w); F(a + back * d, -back, d);
        }
        private static void Skyline()
        {
            float cell = 34; Bounds b = new Bounds(s.At(0, 0), Vector3.zero); foreach (Sim.Sample p in s.T.Samples) b.Encapsulate(Game.SimSpace.Centre(p)); b.Expand(520);
            for (float x = b.min.x; x < b.max.x; x += cell) for (float z = b.min.z; z < b.max.z; z += cell)
                {
                    var p = new Vector3(x + s.R(-5, 5), 0, z + s.R(-5, 5)); float c = s.Clear(p, out float g), w = s.R(17, 27), d = s.R(17, 27); if (c < Walk + 16 + Mathf.Max(w, d) * 0.75f || s.Chance(0.1)) continue;
                    float far = Mathf.InverseLerp(30, 160, c); float h = s.R(16, 46) + (s.Chance(0.3) ? s.R(20, 95) : 0) * (0.5f + 0.5f * far); Quaternion q = Quaternion.Euler(0, s.Pick(0, 0, 8, -6), 0); Vector3 r = q * Vector3.right, back = q * Vector3.forward, a = p - r * w / 2 - back * d / 2 + Vector3.up * (g - 1); int t = s.Rnd.Next(towers.Count); Tower(t, a, r, back, w, d, h, s.R(0, 30));
                    roofs.QuadM(a + Vector3.up * h, r * w, back * d); Vector3 top = a + r * w / 2 + back * d / 2 + Vector3.up * h; ledges.Box(top - back * d / 2, q, new Vector3(w + 0.4f, 1.1f, 0.5f), 0.05f); ledges.Box(top + back * d / 2, q, new Vector3(w + 0.4f, 1.1f, 0.5f), 0.05f); ledges.Box(top - r * w / 2, q, new Vector3(0.5f, 1.1f, d), 0.05f); ledges.Box(top + r * w / 2, q, new Vector3(0.5f, 1.1f, d), 0.05f);
                    dark.Box(top + r * s.R(-4, 4), q, new Vector3(s.R(4, 8), s.R(2.5f, 5), s.R(4, 8)), 0.05f); if (h > 70) { dark.Tube(new[] { top, top + Vector3.up * s.R(8, 18) }, 0.14f, 6, true, 0.3f); beacons.Box(top + Vector3.up * 5.2f, q, new Vector3(0.5f, 0.5f, 0.5f), 0.1f); }
                }
            s.Static("Beacons", "Towers", beacons, Mats.Glow("Beacon", new Color(1, 0.06f, 0.03f), 2500), false); beacons = new MeshKit();
        }
        private static MeshKit beacons = new MeshKit();

        // ------------------------------------------------ street things

        private static void Lamps()
        {
            var pole = new MeshKit(); var head = new MeshKit(); var lens = new MeshKit(); Quaternion I = Quaternion.identity;
            pole.Box(new Vector3(0, 0, 0), I, new Vector3(0.42f, 0.05f, 0.42f), 0.01f); pole.Tube(new[] { new Vector3(0, 0, 0), new Vector3(0, 1.3f, 0) }, 0.115f, 14); pole.Tube(new[] { new Vector3(0, 1.3f, 0), new Vector3(0, 5, 0), new Vector3(0, 9.2f, 0) }, 0.085f, 14, true, 0.7f); pole.Box(new Vector3(0, 0.5f, 0.1f), I, new Vector3(0.11f, 0.55f, 0.05f), 0.01f);
            var arm = new List<Vector3>(); for (int i = 0; i <= 10; i++) { float t = i / 10f; arm.Add(new Vector3(0, 9.0f + 0.75f * Mathf.Sin(t * 1.5f), 2.6f * t)); } pole.Tube(arm, 0.045f, 10); head.Box(new Vector3(0, 9.7f, 2.9f), Quaternion.Euler(-4, 0, 0), new Vector3(0.3f, 0.1f, 0.82f), 0.035f, 1, true); lens.Quad(new Vector3(-0.11f, 9.69f, 2.6f), new Vector3(0.22f, 0, 0), new Vector3(0, 0, 0.6f), new Rect(0, 0, 1, 1)); lens.Quad(new Vector3(-0.11f, 9.69f, 3.2f), new Vector3(0.22f, 0, 0), new Vector3(0, 0, -0.6f), new Rect(0, 0, 1, 1));
            GameObject lamp = Kit.Made("Street_mast", 0.006f, (pole, Mats.Surface("Mast_steel", "Metal009", 1, true, new Color(0.34f, 0.35f, 0.36f), 0.1f, 0.5f, 0.3f)), (head, Mats.Plain("Mast_head", new Color(0.16f, 0.16f, 0.17f), 0.5f, 0.45f)), (lens, Mats.Glow("Mast_lens", new Color(1, 0.8f, 0.58f), 5000)));
            int k = 0; for (double u = 4; u < s.T.Length - 10; u += 13, k++)
            {
                int side = k % 2 == 0 ? 1 : -1; Vector3 p = s.At(u, 0, out _, out Vector3 r, out float hw) + r * side * (hw + 1.35f) + Vector3.up * 0.15f; s.Put(lamp, "Lamps", p, Quaternion.LookRotation(-r * side)); bool dead = s.Chance(0.05); if (dead) continue;
                Light l = s.Spot("Lamps", p + Vector3.up * 9.6f - r * side * 2.9f, Vector3.down - r * side * 0.12f, s.R(46000, 54000), (k / 9) % 3 == 0 ? s.R(2700, 3100) : s.R(3700, 4300), 168, 50, false, 62, 0.8f); s.Lamps.Add(l);
            }
        }
        private static void Furniture()
        {
            GameObject P(string id, params string[] n) => Kit.Prop(id, 0.014f, n);
            var small = new[] { P("trashbag"), P("cardboard_box_01"), P("plastic_crate_02"), P("metal_trash_can", "metal_trash_can", "metal_trash_can_lid") }; var fixedThings = new[] { P("fire_hydrant", "fire_hydrant_aged"), P("utility_box_01"), P("utility_box_02"), P("planter_box_01"), P("korean_public_payphone_01") };
            foreach (int side in new[] { -1, 1 })
                for (double u = 9; u < s.T.Length - 8; u += s.R(3.5f, 9))
                {
                    Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw); Vector3 outw = r * side; Vector3 at = p + outw * (hw + s.R(1.5f, 2.2f)) + Vector3.up * 0.16f; if (s.Clear(at) < 1.2f) continue; Quaternion q = Quaternion.LookRotation(-outw);
                    if (s.Chance(0.42)) s.Put(s.Pick(fixedThings), "Props", at, q);
                    else for (int i = 0, n = s.Rnd.Next(1, 5); i < n; i++) s.Put(s.Pick(small), "Props", p + outw * (hw + Walk - s.R(0.1f, 0.9f)) + f * s.R(-1.4f, 1.4f) + Vector3.up * 0.2f, Quaternion.Euler(0, s.R(0, 360), 0), s.R(0.9f, 1.1f));
                }
            // Wires and span lights across the avenue.
            var wire = new MeshKit(); for (double u = 40; u < s.T.Length; u += s.R(38, 75)) { Vector3 a = s.At(u, 0, out _, out Vector3 r, out float hw), b = a + r * (hw + Walk) + Vector3.up * s.R(8, 11); a += -r * (hw + Walk) + Vector3.up * s.R(8, 11); var pts = new List<Vector3>(); for (int i = 0; i <= 18; i++) { float t = i / 18f; pts.Add(Vector3.Lerp(a, b, t) - Vector3.up * 4 * 1.1f * t * (1 - t)); } wire.Tube(pts, 0.014f, 4, false); }
            s.Static("Wires", "Props", wire, Mats.Plain("Wire", new Color(0.02f, 0.02f, 0.02f), 0, 0.3f), false);
            GameObject car = Kit.Prop("covered_car", 0.012f); for (int i = 0; i < 26; i++) { double u = s.R(30, (float)s.T.Length - 30); int side = s.Pick(-1, 1); Vector3 p = s.At(u, 0, out Vector3 f, out Vector3 r, out float hw) + r * side * (hw + 3.1f) + Vector3.up * 0.17f; if (s.Clear(p) > 2.6f) s.Put(car, "Props", p, Quaternion.LookRotation(f * s.Pick(-1, 1))); }
        }

        private static void Start()
        {
            Vector3 c = s.At(1.5, 0, out Vector3 f, out Vector3 r, out float hw); var truss = new MeshKit(); float w = hw + 1.1f, h = 7.2f; Vector3 up = Vector3.up;
            void Beam(Vector3 a, Vector3 b, Vector3 e1, Vector3 e2) { Vector3[] o = { e1 + e2, e1 - e2, -e1 - e2, -e1 + e2 }; foreach (Vector3 k in o) truss.Tube(new[] { a + k, b + k }, 0.032f, 8); int n = Mathf.RoundToInt((b - a).magnitude / 0.9f); for (int i = 0; i < n; i++) for (int j = 0; j < 4; j++) truss.Tube(new[] { Vector3.Lerp(a, b, (float)i / n) + o[j], Vector3.Lerp(a, b, (i + 1f) / n) + o[(j + 1) % 4] }, 0.015f, 5, false); }
            foreach (int e in new[] { -1, 1 }) { Vector3 b = c + r * e * w; Beam(b, b + up * (h + 0.9f), r * 0.3f, f * 0.3f); truss.Box(b, Quaternion.LookRotation(f), new Vector3(1.1f, 0.35f, 1.1f), 0.04f); }
            Beam(c - r * w + up * (h + 0.5f), c + r * w + up * (h + 0.5f), up * 0.35f, f * 0.3f); s.Static("Gantry", "Start", truss, Mats.Surface("Truss", "Metal009", 1, true, new Color(0.62f, 0.62f, 0.63f), 0.1f, 0.3f));
            // The banner faces the cars on the grid.
            Quaternion q = Quaternion.LookRotation(-f); var face = new MeshKit(); face.Quad(new Vector3(6, 0, 0.4f), new Vector3(-12, 0, 0), new Vector3(0, 1.5f, 0), new Rect(0, 0, 1, 1)); s.Put(Kit.Made("Start_banner_" + s.Def.Id, 0.004f, (face, Trackside.Banner(s.Def.Id, 14))), "Start", c + up * (h - 0.25f), q);
            var pods = new MeshKit(); for (int i = 0; i < 5; i++) pods.Box(c - r * (4 - i * 0.62f - 2.76f) + up * (h - 1.35f) - f * 0.35f, q, new Vector3(0.44f, 1.05f, 0.22f), 0.05f, 1, true); s.Static("Start_pods", "Start", pods, Mats.Plain("Pod_black", new Color(0.02f, 0.02f, 0.02f), 0, 0.5f)); var bulbs = new GameObject("StartLights"); bulbs.transform.SetParent(s.Group("Start"), false);
            for (int i = 0; i < 5; i++) { var k = new MeshKit(); Vector3 o = c - r * (4 - i * 0.62f - 2.76f) + up * (h - 0.95f) - f * 0.47f; foreach (float y in new[] { 0.22f, -0.2f }) for (int j = 0; j < 20; j++) { float a0 = j * Mathf.PI / 10, a1 = (j + 1) * Mathf.PI / 10; int v0 = k.V(o + up * y - f * 0.03f, -f, Vector2.zero), v1 = k.V(o + up * y + (r * Mathf.Cos(a0) + up * Mathf.Sin(a0)) * 0.15f, -f, Vector2.zero), v2 = k.V(o + up * y + (r * Mathf.Cos(a1) + up * Mathf.Sin(a1)) * 0.15f, -f, Vector2.zero); k.I.AddRange(new[] { v0, v1, v2 }); } GameObject g = s.Static("StartLight_" + i, "Start", k, Mats.Plain("Lamp_off", new Color(0.09f, 0.01f, 0.01f), 0, 0.85f, 0), false); g.transform.SetParent(bulbs.transform, true); GameObjectUtility.SetStaticEditorFlags(g, 0); }
        }

        private static void Light_()
        {
            s.Sky(SkyType.Gradient); var g = s.Effect<GradientSky>(); g.top.Override(new Color(0.010f, 0.012f, 0.018f)); g.middle.Override(new Color(0.055f, 0.042f, 0.034f)); g.bottom.Override(new Color(0.03f, 0.024f, 0.02f)); g.gradientDiffusion.Override(2.2f); g.skyIntensityMode.Override(SkyIntensityMode.Exposure); g.exposure.Override(4.0f);
            s.Fog(210, 2, 70, new Color(0.86f, 0.9f, 1f)); s.Camera(1.8f, 0.6f, -6, 2, -4); s.Reflections(52, 18, 34); s.Probes(3, 27, 18);
        }
    }
}
