using System.Collections.Generic;
using Overdrive.Game;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>The room behind the menus: a brick workshop with softboxes over one car.</summary>
    public static class Garage
    {
        public static string Build()
        {
            Kit.Forget(); Kit.Override = null; var s = new TrackScene("garage"); s.Info.exposure = 5.2f; Quaternion I = Quaternion.identity; const float X = 8, Z = 9, H = 4.4f;
            var floor = new MeshKit(); for (int i = 0; i < 16; i++) for (int j = 0; j < 18; j++) floor.QuadM(new Vector3(-X + i, 0, -Z + j), Vector3.right, Vector3.forward); Material f = Mats.Surface("Garage_floor", "concrete_layers_02", 3.2f, true, new Color(0.40f, 0.40f, 0.41f), 0.2f, 0.45f, 0, 0.35f, 1.5f); s.Static("Floor", "Room", floor, f, false);
            Material brick = Mats.Surface("Garage_brick", "brick_wall_10", 2.4f, true, new Color(0.62f, 0.58f, 0.55f), 0.2f, 0.45f, 0.3f), plaster = Mats.Surface("Garage_plaster", "painted_plaster_wall", 3, true, new Color(0.42f, 0.43f, 0.44f), 0.2f, 0.5f, 0.4f), steel = Mats.Surface("Dark_metal", "PaintedMetal001", 1.5f, true, new Color(0.09f, 0.095f, 0.1f), 0.1f, 0.4f), roof = Mats.Surface("Garage_ceiling", "concrete_wall_006", 3, true, new Color(0.35f, 0.35f, 0.36f), 0.1f, 0.5f);
            var w = new MeshKit(); var p = new MeshKit(); Vector3 up = Vector3.up * H;
            w.QuadM(new Vector3(-X, 0, -Z), Vector3.right * (2 * X), up); w.QuadM(new Vector3(X, 0, -Z), Vector3.forward * (2 * Z), up); w.QuadM(new Vector3(-X, 0, Z), Vector3.back * (2 * Z), up); p.QuadM(new Vector3(X, 0, Z), Vector3.left * (2 * X), up);
            foreach (MeshKit k in new[] { w, p }) for (int i = 0; i < k.N.Count; i++) if (Vector3.Dot(k.N[i], new Vector3(0, 1, 0) - k.P[i]) < 0) { k.N[i] = -k.N[i]; } Flip(w); Flip(p); s.Static("Walls", "Room", w, brick, true); s.Static("Wall_plaster", "Room", p, plaster, true);
            var c = new MeshKit(); c.QuadM(new Vector3(-X, H, -Z), Vector3.right * (2 * X), Vector3.forward * (2 * Z)); Flip(c, Vector3.down); s.Static("Ceiling", "Room", c, roof, true);
            var beams = new MeshKit(); for (int i = -2; i <= 2; i++) { Vector3 b = new Vector3(0, H - 0.34f, i * 3.6f); beams.Box(b, I, new Vector3(2 * X, 0.03f, 0.22f), 0.004f, 1, true); beams.Box(b + Vector3.up * 0.3f, I, new Vector3(2 * X, 0.03f, 0.22f), 0.004f, 1, true); beams.Box(b, I, new Vector3(2 * X, 0.32f, 0.02f), 0.002f, 1, true); } foreach (float x in new[] { -X + 0.12f, X - 0.12f }) for (int i = -2; i <= 2; i++) beams.Box(new Vector3(x, 0, i * 3.6f), I, new Vector3(0.22f, H - 0.3f, 0.22f), 0.01f); s.Static("Beams", "Room", beams, steel, true);
            // Softboxes: what the car's paint shows.
            Material tube = Mats.Glow("Garage_tube", new Color(1, 0.97f, 0.92f), 3200); var led = new MeshKit(); var frame = new MeshKit();
            void Strip(Vector3 at, float len, float wide, bool alongZ, float lumens, float kelvin, bool shadow)
            {
                Vector3 size = alongZ ? new Vector3(wide, 0.05f, len) : new Vector3(len, 0.05f, wide); frame.Box(at + Vector3.up * 0.005f, I, size + new Vector3(0.06f, 0.05f, 0.06f), 0.01f); Vector3 a = at - new Vector3(size.x, 0, size.z) / 2; int o = led.P.Count; led.QuadM(a, Vector3.right * size.x, Vector3.forward * size.z); for (int i = o; i < led.P.Count; i++) led.N[i] = Vector3.down;
                foreach (float e in new[] { -0.4f, 0.4f }) { Vector3 h = at + (alongZ ? Vector3.forward : Vector3.right) * (len * e); frame.Tube(new[] { h, new Vector3(h.x, H, h.z) }, 0.006f, 5); }
                var g = new GameObject("Softbox"); g.transform.SetParent(s.Group("Lights"), false); g.transform.SetPositionAndRotation(at + Vector3.down * 0.02f, Quaternion.LookRotation(Vector3.down, alongZ ? Vector3.right : Vector3.forward)); HDAdditionalLightData d = g.AddHDLight(LightType.Rectangle); Light l = g.GetComponent<Light>(); l.areaSize = new Vector2(len, wide); if (!alongZ) l.areaSize = new Vector2(len, wide);
                if (alongZ) g.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.right); else g.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward); l.lightUnit = LightUnit.Lumen; l.intensity = LightUnitUtils.ConvertIntensity(l, lumens, LightUnit.Lumen, LightUnit.Nits); l.lightUnit = LightUnit.Nits; l.useColorTemperature = true; l.colorTemperature = kelvin; l.range = 16; d.affectsVolumetric = false; d.EnableShadows(shadow); if (shadow) { d.SetShadowResolutionOverride(true); d.SetShadowResolution(512); d.shadowUpdateMode = ShadowUpdateMode.EveryFrame; } l.lightmapBakeType = LightmapBakeType.Mixed;
            }
            Strip(new Vector3(-1.5f, 3.1f, 0), 5.4f, 0.26f, true, 5200, 5200, false); Strip(new Vector3(1.5f, 3.1f, 0), 5.4f, 0.26f, true, 5200, 5200, false); Strip(new Vector3(0, 3.35f, 0), 4.6f, 0.9f, true, 7800, 4800, true); Strip(new Vector3(0, 3.0f, -5.6f), 5, 0.2f, false, 2600, 4200, false); Strip(new Vector3(0, 3.0f, 5.2f), 5, 0.2f, false, 2600, 4200, false);
            Flip(led, Vector3.down); s.Static("Tubes", "Lights", led, tube, false); s.Static("Tube_frames", "Lights", frame, steel, false);
            // Warm wall lights over the bench and door.
            var walls = new List<Vector3>(); foreach (float z in new[] { -6.2f, -2.1f, 2.1f, 6.2f }) { walls.Add(new Vector3(-7.3f, 3.0f, z)); walls.Add(new Vector3(7.3f, 3.0f, z)); } foreach (float x in new[] { -5f, 0, 5f }) { walls.Add(new Vector3(x, 3.4f, -8.3f)); walls.Add(new Vector3(x, 3.0f, 8.3f)); }
            foreach (Vector3 q in walls) { s.Spot("Lights", q, new Vector3(q.x > 7 ? 0.28f : q.x < -7 ? -0.28f : 0, -1, q.z < -8 ? -0.28f : q.z > 8 ? 0.28f : 0), 5200, 3100, 140, 8, false, 15, 0); var sh = new MeshKit(); sh.Tube(new[] { q + Vector3.up * 0.02f, q + Vector3.up * 0.16f }, 0.12f, 18, true, 0.35f); s.Static("Shade", "Lights", sh, steel, false); }
            // Bench, cabinets, shelves.
            var wood = new MeshKit(); var metal = new MeshKit(); var red = new MeshKit(); wood.Box(new Vector3(-7.25f, 0.86f, 0), I, new Vector3(0.85f, 0.06f, 5.2f), 0.008f, 1, true); for (int i = 0; i < 4; i++) foreach (float x in new[] { -7.6f, -6.92f }) metal.Box(new Vector3(x, 0, -2.45f + i * 1.63f), I, new Vector3(0.06f, 0.86f, 0.06f), 0.006f); wood.Box(new Vector3(-7.25f, 0.2f, 0), I, new Vector3(0.7f, 0.03f, 5), 0.004f, 1, true);
            foreach (float z in new[] { -5.4f, -4.5f }) { Cabinet(red, metal, new Vector3(-7.45f, 0, z), 0.85f); } Cabinet(red, metal, new Vector3(-7.45f, 0, 4.0f), 0.85f);
            for (int i = 0; i < 4; i++) wood.Box(new Vector3(7.5f, 0.3f + i * 0.62f, 2.8f), I, new Vector3(0.6f, 0.03f, 3), 0.004f, 1, true); foreach (float z in new[] { 1.32f, 4.28f }) foreach (float x in new[] { 7.22f, 7.78f }) metal.Box(new Vector3(x, 0, z), I, new Vector3(0.05f, 2.35f, 0.05f), 0.004f);
            var pegs = new MeshKit(); pegs.Box(new Vector3(-7.96f, 1.2f, 0), I, new Vector3(0.03f, 1.1f, 4.4f), 0.004f); s.Static("Pegboard", "Props", pegs, Mats.Surface("Pegboard", "painted_plaster_wall", 2, true, new Color(0.32f, 0.3f, 0.26f), 0.1f, 0.5f));
            for (int i = 0; i < 22; i++) { float z = -2.05f + i * 0.195f, l = s.R(0.16f, 0.42f), y = 2.12f - (i % 3) * 0.05f; metal.Box(new Vector3(-7.93f, y - l, z), I, new Vector3(0.014f, l, s.R(0.012f, 0.03f)), 0.003f, 1, true); metal.Tube(new[] { new Vector3(-7.94f, y, z), new Vector3(-7.915f, y, z) }, s.R(0.016f, 0.03f), 10); }
            s.Static("Wood", "Props", wood, Mats.Surface("Bench_top", "rusty_metal_04", 1.6f, true, new Color(0.40f, 0.34f, 0.29f), 0.2f, 0.5f, 0, 0.5f, 0.7f, 0)); s.Static("Metalwork", "Props", metal, Mats.Surface("Galvanised", "Metal009", 1, true, new Color(0.5f, 0.51f, 0.52f), 0.1f, 0.4f)); s.Static("Cabinets", "Props", red, Mats.Surface("Cabinet_red", "PaintedMetal001", 1.4f, true, new Color(0.30f, 0.035f, 0.03f), 0.1f, 0.35f, 0, 0.6f, 1.3f));
            void Put(string id, Vector3 at, float yaw, params string[] n) => s.Put(Kit.Prop(id, 0.004f, n), "Props", at, Quaternion.Euler(0, yaw, 0));
            Put("cardboard_box_01", new Vector3(7.5f, 0.34f, 2.2f), 12); Put("cardboard_box_01", new Vector3(7.5f, 0.96f, 3.5f), -80); Put("plastic_crate_02", new Vector3(7.5f, 0.96f, 2.3f), 90); Put("plastic_crate_02", new Vector3(7.5f, 0.34f, 3.4f), 85); Put("plastic_crate_02", new Vector3(-7.25f, 0.24f, 1.4f), 88); Put("cardboard_box_01", new Vector3(-7.3f, 0.24f, -1.2f), 75); Put("plastic_crate_02", new Vector3(-7.2f, 0.92f, 1.9f), 80); Put("metal_trash_can", new Vector3(-6.9f, 0, 5.4f), 0, "metal_trash_can", "metal_trash_can_lid"); Put("utility_box_01", new Vector3(7.7f, 0, -2.5f), -90); Put("exterior_aircon_unit", new Vector3(4.9f, 2.9f, -8.75f), 0, "exterior_aircon_unit"); Put("cardboard_box_01", new Vector3(6.9f, 0, 6.4f), 30); Put("cardboard_box_01", new Vector3(6.2f, 0, 7.1f), 5);
            Put("rollershutter_door", new Vector3(0, 0, -Z + 0.06f), 0); GameObject t0 = Trackside.TyreStack(0); foreach (Vector3 q in new[] { new Vector3(6.9f, 0, -5.2f), new Vector3(6.3f, 0, -5.7f), new Vector3(6.95f, 0, -6.1f), new Vector3(-6.6f, 0, 6.6f), new Vector3(-7.2f, 0, 7.0f) }) s.Put(t0, "Props", q, Quaternion.Euler(0, s.R(0, 360), 0));
            var posters = new MeshKit(); foreach ((float z, int v) in new[] { (-0.6f, 7), (-1.5f, 8), (-4.0f, 1), (5.6f, 10) }) Trackside.Poster(posters, new Vector3(X - 0.015f, 1.45f, z), Quaternion.Euler(0, -90, 0), v, 0.7f); s.Static("Posters", "Props", posters, Trackside.Print("Posters", "Posters_BC", 0.5f, 0.2f), false);
            var spot = new GameObject("Spot").transform; spot.SetParent(s.Root.transform, false); spot.rotation = Quaternion.identity; var stage = s.Root.AddComponent<GarageStage>(); stage.spot = spot;
            var rp = new GameObject("Probe 0"); rp.transform.SetParent(s.Group("Reflections"), false); rp.transform.position = new Vector3(0, H / 2, 0); rp.AddComponent<ReflectionProbe>(); var hr = rp.GetComponent<HDAdditionalReflectionData>() ?? rp.AddComponent<HDAdditionalReflectionData>(); hr.mode = ProbeSettings.Mode.Custom; ref ProbeSettings rs = ref hr.settingsRaw; rs.influence.shape = InfluenceShape.Box; rs.influence.boxSize = new Vector3(2 * X, H, 2 * Z); rs.proxySettings.useInfluenceVolumeAsProxyVolume = true; rs.cameraSettings.volumes.layerMask = ~0; rs.proxySettings.capturePositionProxySpace = new Vector3(0, -1.0f, 0);
            var pv = new GameObject("Probe volume").AddComponent<ProbeVolume>(); pv.transform.SetParent(s.Root.transform, false); pv.transform.position = new Vector3(0, H / 2, 0); pv.mode = ProbeVolume.Mode.Local; pv.size = new Vector3(2 * X + 1, H + 1, 2 * Z + 1); pv.overridesSubdivLevels = true; pv.lowestSubdivLevelOverride = 0; pv.highestSubdivLevelOverride = 1;
            s.Sky(SkyType.Gradient); var g2 = s.Effect<GradientSky>(); g2.top.Override(new Color(0.02f, 0.02f, 0.022f)); g2.middle.Override(new Color(0.02f, 0.02f, 0.02f)); g2.bottom.Override(new Color(0.02f, 0.02f, 0.02f)); g2.skyIntensityMode.Override(SkyIntensityMode.Exposure); g2.exposure.Override(3f);
            s.Camera(5.2f, 0.3f, 0, 6, -4); s.Effect<Vignette>().intensity.Override(0.28f); var dof = s.Effect<DepthOfField>(); dof.focusMode.Override(DepthOfFieldMode.Manual); dof.nearFocusStart.Override(0); dof.nearFocusEnd.Override(1); dof.farFocusStart.Override(8.5f); dof.farFocusEnd.Override(22); dof.quality.Override(1); return s.Save();
        }
        private static void Cabinet(MeshKit red, MeshKit metal, Vector3 at, float w)
        {
            Quaternion I = Quaternion.identity; red.Box(at + Vector3.up * 0.1f, I, new Vector3(0.6f, 0.95f, w), 0.012f, 1, true); float y = 0.14f; foreach (float h in new[] { 0.26f, 0.2f, 0.14f, 0.12f, 0.1f }) { red.Box(at + new Vector3(0.3f, y, 0), I, new Vector3(0.024f, h - 0.012f, w - 0.05f), 0.005f, 1, true); metal.Box(at + new Vector3(0.325f, y + h - 0.045f, 0), I, new Vector3(0.022f, 0.016f, w - 0.14f), 0.004f, 1, true); y += h; } foreach (float z in new[] { -1, 1f }) metal.Tube(new[] { at + new Vector3(0.2f, 0.05f, z * (w / 2 - 0.1f) - 0.02f), at + new Vector3(0.2f, 0.05f, z * (w / 2 - 0.1f) + 0.02f) }, 0.05f, 14);
        }
        /// <summary>Makes every triangle face the way its normals point.</summary>
        private static void Flip(MeshKit k, Vector3? n = null)
        {
            if (n != null) for (int i = 0; i < k.N.Count; i++) k.N[i] = n.Value;
            for (int i = 0; i < k.I.Count; i += 3) { Vector3 a = k.P[k.I[i]], b = k.P[k.I[i + 1]], c = k.P[k.I[i + 2]]; if (Vector3.Dot(Vector3.Cross(b - a, c - a), k.N[k.I[i]]) < 0) (k.I[i + 1], k.I[i + 2]) = (k.I[i + 2], k.I[i + 1]); }
        }
    }
}
