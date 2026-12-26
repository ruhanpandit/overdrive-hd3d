using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>Desert Run: a mountain road through red rock country, just before the sun goes.</summary>
    public static class Desert
    {
        public static string Build()
        {
            Kit.Forget(); Kit.Override = null; var s = new TrackScene("desert-run"); s.Info.night = true; s.Info.surface = 1; Color sand = new Color(0.98f, 0.90f, 0.78f);
            s.Road(Nature.Road("Road_desert", "Asphalt026C", "Asphalt025C", 4.2f, "gravelly_sand", new Color(0.96f, 0.84f, 0.70f), 4, 0.75f, 0.22f, new Color(0.42f, 0.29f, 0.19f)));
            Material soil = Nature.Soil("Soil_desert", "red_laterite_soil_stones", new Color(0.98f, 0.92f, 0.84f), 3.4f, "gravelly_sand", sand, 2.6f, "cliff_side", new Color(0.92f, 0.82f, 0.74f), 14, 0.52f);
            float Land(float x, float z, float c, float y) { float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 190, c)); float hills = Nature.Noise(x, z, 210) - 0.42f, mesa = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.56f, 0.64f, Nature.Noise(x + 900, z, 260, 3))); return y + (Nature.Noise(x, z, 38) - 0.5f) * 5 * Mathf.Clamp01(c / 30) + k * (hills * 46 + mesa * 34 * (0.8f + 0.4f * Nature.Noise(x, z, 30))); }
            s.Verge(soil); s.Ground(soil, 420, 7, Land, 0.3f); Vector3 mid = s.Middle(); s.Horizon(soil, 640, 5200, (x, z, r) => { float k = Mathf.InverseLerp(640, 2600, r); float d = Nature.Ridge(x, z, 1500) * 420 * k + Nature.Noise(x, z, 300) * 60 * k; return -26 + d + Mathf.Lerp(0, 60, k); });
            bool Tyres(double u, int side) => s.Outside(u, side, 6) > 0.0125f; s.Rail((i, side) => !Tyres(i * s.T.Ds, side)); s.TyreWalls(Tyres); s.Chevrons(0.0085f, 1.0f, 1.0f); s.Hoardings(1.35f, 0.05f, 0.85f, 0.07f, Tyres);
            float Hill(Vector3 p) => Mathf.Clamp01((1 - s.Slope(p).y) * 9 + 0.12f);
            GameObject[] cliffs = Nature.Pieces("namaqualand_cliff_01", 0.004f).Concat(Nature.Pieces("namaqualand_cliff_02", 0.004f)).Concat(Nature.Pieces("rock_face_01", 0.004f)).ToArray(), big = Nature.Pieces("namaqualand_boulder_02", 0.008f).Concat(Nature.Pieces("namaqualand_boulder_03", 0.008f)).ToArray(), small = Nature.Pieces("namaqualand_boulder_05", 0.012f).Concat(big).ToArray();
            s.Outcrops(cliffs, 170, 7, 190, new Vector2(0.9f, 2.6f)); s.Scatter("Rocks", big, 520, 4.5f, 120, new Vector2(0.6f, 1.8f), p => 0.3f + Hill(p), 0.25f); s.Scatter("Rocks", small, 2600, 1.6f, 55, new Vector2(0.12f, 0.55f), null, 0.08f);
            GameObject[] bush = Nature.Pieces("wild_rooibos_bush", 0.005f).Concat(Nature.Pieces("searsia_lucida", 0.005f).Skip(3)).ToArray(), tree = Nature.Pieces("quiver_tree_01", 0.008f).Concat(Nature.Pieces("quiver_tree_02", 0.008f)).ToArray(), tall = Nature.Pieces("searsia_lucida", 0.008f).Take(3).ToArray();
            float Green(Vector3 p) => Mathf.InverseLerp(0.42f, 0.62f, Nature.Noise(p.x, p.z, 55, 3)); s.Scatter("Plants", bush, 5200, 1.7f, 95, new Vector2(1.1f, 2.8f), p => 0.3f + Green(p)); s.Scatter("Plants", tree, 260, 5, 110, new Vector2(1.1f, 2.6f), p => 0.2f + Hill(p) * 0.6f); s.Scatter("Plants", tall, 190, 6, 120, new Vector2(0.8f, 1.5f), Green);
            s.PowerLine(1, 13); s.Gantry(260);
            // The sun stands low over the hills to the west.
            s.Daylight("qwantani_dusk_2_puresky", 300, 13, 24000, 3500, 3600, 260, 1.0f); s.Fog(1900, 20, 260, new Color(1, 0.93f, 0.86f), 0.7f, 160); s.Camera(11.6f, 0.8f, 14, 9, 2); s.Reflections(110, 40, 40); s.Probes(3, 27, 16); return s.Save();
        }
    }
}
