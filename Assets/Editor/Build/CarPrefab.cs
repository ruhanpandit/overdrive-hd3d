using System;
using System.Collections.Generic;
using System.Linq;
using Overdrive.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>Turns a car FBX from Blender into Assets/Resources/Cars/(id).prefab.</summary>
    public static class CarPrefab
    {
        private struct Look { public Color Paint, Flake, Paint2; public float Metal, Smooth, Flakes; public Color Caliper, Accent, Rim; public float Eye; }
        private static readonly Dictionary<string, Look> looks = new Dictionary<string, Look>
        {
            ["zenra"] = new Look { Paint = new Color(0.52f, 0.54f, 0.56f), Flake = new Color(0.85f, 0.87f, 0.9f), Paint2 = new Color(0.02f, 0.02f, 0.022f), Metal = 0.75f, Smooth = 0.62f, Flakes = 0.5f, Caliper = new Color(0.75f, 0.42f, 0.02f), Accent = new Color(0.45f, 0.03f, 0.025f), Rim = new Color(0.13f, 0.13f, 0.135f) },
            ["quinque"] = new Look { Paint = new Color(0.30f, 0.012f, 0.014f), Flake = new Color(0.75f, 0.12f, 0.08f), Paint2 = new Color(0.02f, 0.02f, 0.02f), Metal = 0.5f, Smooth = 0.64f, Flakes = 0.4f, Caliper = new Color(0.03f, 0.03f, 0.03f), Accent = new Color(0.38f, 0.24f, 0.13f), Rim = new Color(0.42f, 0.42f, 0.43f) },
            ["retura"] = new Look { Paint = new Color(0.62f, 0.64f, 0.63f), Flake = new Color(0.9f, 0.92f, 0.95f), Paint2 = new Color(0.02f, 0.022f, 0.026f), Metal = 0.1f, Smooth = 0.7f, Flakes = 0.2f, Caliper = new Color(0.05f, 0.25f, 0.42f), Accent = new Color(0.13f, 0.14f, 0.15f), Rim = new Color(0.10f, 0.10f, 0.11f) },
            ["goliath"] = new Look { Paint = new Color(0.035f, 0.075f, 0.055f), Flake = new Color(0.2f, 0.4f, 0.28f), Paint2 = new Color(0.02f, 0.02f, 0.02f), Metal = 0.45f, Smooth = 0.6f, Flakes = 0.35f, Caliper = new Color(0.45f, 0.03f, 0.02f), Accent = new Color(0.42f, 0.25f, 0.12f), Rim = new Color(0.30f, 0.29f, 0.27f) },
        };

        public static Material Mat(string id, string slot)
        {
            Look k = looks.TryGetValue(id, out Look l) ? l : looks["zenra"]; string n = $"{id}_{slot}"; Color dark = new Color(0.018f, 0.018f, 0.019f);
            Material P(Color c, float metal, float smooth, float grime = 0.12f) { Material m = Mats.Plain(n, c, metal, smooth, grime, 0); m.SetFloat("_World", 0); m.SetColor("_GlowColor", Color.black); return m; }
            Material Paint(Color c, Color f, float metal, float smooth, float flakes, float carbon = 0) { Material m = Mats.Make(n, "CarPaint"); m.SetColor("_BaseColor", c); m.SetColor("_FlakeColor", f); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Flakes", flakes); m.SetFloat("_Carbon", carbon); m.SetFloat("_Dirt", 0.12f); Texture2D s = Mats.Tex("Assets/Art/Textures/Leaking004/Leaking004_BC"); if (s) m.SetTexture("_ScratchMap", s); return m; }
            Material Glass(Color c, float alpha, float smudge) { Material m = Mats.Make(n, "CarGlass"); m.SetColor("_BaseColor", c); m.SetFloat("_Alpha", alpha); m.SetFloat("_Smudges", smudge); return m; }
            Material G(Color c, float nits, Color b) { Material m = P(b, 0, 0.8f, 0); m.SetColor("_GlowColor", c * nits); return m; }
            switch (slot)
            {
                case "Paint": return Paint(k.Paint, k.Flake, k.Metal, k.Smooth, k.Flakes); case "Paint2": return Paint(k.Paint2, k.Paint2 * 3, 0.1f, 0.7f, 0.1f); case "Carbon": return Paint(dark, dark, 0, 0.55f, 0, 1);
                case "Glass": return Glass(new Color(0.012f, 0.016f, 0.016f), 0.42f, 0.2f); case "Lens": return Glass(new Color(0.03f, 0.03f, 0.032f), 0.12f, 0.12f); case "LensRed": return Glass(new Color(0.16f, 0.003f, 0.004f), 0.72f, 0.12f);
                case "Frit": return P(new Color(0.012f, 0.012f, 0.012f), 0, 0.9f); case "Gap": return P(new Color(0.012f, 0.012f, 0.012f), 0, 0.12f); case "Trim": return P(dark, 0, 0.32f, 0.2f); case "Mesh": return P(dark, 0.2f, 0.42f, 0.2f);
                case "Chrome": return P(new Color(0.75f, 0.75f, 0.76f), 1, 0.9f, 0.05f); case "Reflector": return P(new Color(0.8f, 0.8f, 0.8f), 1, 0.86f, 0); case "Metal": return P(new Color(0.45f, 0.45f, 0.46f), 1, 0.62f, 0.15f); case "Mirror": return P(new Color(0.8f, 0.82f, 0.84f), 1, 0.985f, 0);
                case "LampWhite": return G(new Color(1, 0.97f, 0.92f), 900, new Color(0.7f, 0.7f, 0.7f)); case "LampRed": return G(new Color(1, 0.035f, 0.012f), 60, new Color(0.3f, 0.01f, 0.01f)); case "LampAmber": return G(new Color(1, 0.45f, 0.05f), 20, new Color(0.4f, 0.2f, 0.02f));
                case "Tyre": return P(new Color(0.022f, 0.022f, 0.023f), 0, 0.28f, 0.45f); case "TyreText": return P(new Color(0.05f, 0.05f, 0.05f), 0, 0.3f, 0.45f); case "Rim": return Paint(k.Rim, k.Rim * 1.6f, 0.85f, 0.66f, 0.1f); case "RimLip": return P(new Color(0.55f, 0.55f, 0.56f), 1, 0.8f, 0.25f);
                case "Disc": return P(new Color(0.30f, 0.29f, 0.28f), 0.85f, 0.55f, 0.15f); case "Caliper": return Paint(k.Caliper, k.Caliper, 0, 0.6f, 0); case "Leather": return P(new Color(0.03f, 0.03f, 0.031f), 0, 0.42f, 0.05f); case "Alcantara": return P(new Color(0.035f, 0.035f, 0.037f), 0, 0.12f, 0.05f);
                case "Stitch": case "Belt": return P(k.Accent, 0, 0.3f, 0.05f); case "Carpet": return P(new Color(0.02f, 0.02f, 0.021f), 0, 0.05f, 0.1f); case "ScreenCluster": case "ScreenCentre": return P(new Color(0.01f, 0.01f, 0.011f), 0, 0.85f, 0);
                case "Plate": return P(new Color(0.7f, 0.7f, 0.66f), 0, 0.55f, 0.35f); default: return P(new Color(0.1f, 0.1f, 0.1f), 0, 0.4f);
            }
        }

        /// <summary>A lit picture laid just in front of a dashboard screen, found by its material.</summary>
        private static Renderer Display(MeshFilter f, string slot, Transform body)
        {
            Material[] m = f.GetComponent<MeshRenderer>().sharedMaterials; int sub = Array.FindIndex(m, x => x.name == slot); if (sub < 0) return null; Vector3[] p = f.sharedMesh.vertices, n = f.sharedMesh.normals; Matrix4x4 to = f.transform.localToWorldMatrix; Vector3 face = Vector3.zero; var pts = new List<Vector3>();
            foreach (int i in f.sharedMesh.GetIndices(sub).Distinct()) { Vector3 w = to.MultiplyVector(n[i]).normalized; if (w.z < -0.8f) { face += w; pts.Add(to.MultiplyPoint3x4(p[i])); } } if (pts.Count < 3) return null; face.Normalize(); Vector3 up = Vector3.Cross(Vector3.left, face).normalized; if (up.y < 0) up = -up; Vector3 c = Vector3.zero; foreach (Vector3 q in pts) c += q; c /= pts.Count; float w0 = pts.Max(q => Mathf.Abs(q.x - c.x)) * 0.985f, h0 = pts.Max(q => Mathf.Abs(Vector3.Dot(q - c, up))) * 0.97f;
            var k = new MeshKit(); k.Quad(new Vector3(-w0, 0, 0) - up * h0, new Vector3(w0 * 2, 0, 0), up * (h0 * 2), new Rect(0, 0, 1, 1)); Mats.Folder("Assets/Generated/Cars"); Mesh mesh = Kit.SaveMesh(k.Build("Display"), $"Assets/Generated/Cars/{f.transform.root.name}_{slot}.asset"); var g = new GameObject(slot); g.transform.SetParent(body, false); g.transform.localPosition = c + face * 0.002f; g.AddComponent<MeshFilter>().sharedMesh = mesh;
            Material o = Mats.Plain("Display_" + slot.Replace("Screen", "Dash"), new Color(0.01f, 0.01f, 0.011f), 0, 0.85f, 0, 0); o.SetFloat("_World", 0); o.SetVector("_Tiling", new Vector4(1, 1, 0, 0)); o.SetTexture("_EmissionMap", Mats.Tex($"Assets/Art/Cars/{slot}_BC")); o.SetColor("_GlowColor", Color.white * 3); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = o; r.shadowCastingMode = ShadowCastingMode.Off; return r;
        }

        [MenuItem("Overdrive/Build cars")]
        public static string All() => string.Join(" ", Sim.Cars.All.Where(c => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Cars/{c.Id}.fbx")).Select(c => Build(c.Id)));

        public static string Build(string id)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Cars/{id}.fbx"); if (!src) return "no " + id;
            MeshFilter[] all = src.GetComponentsInChildren<MeshFilter>(true); var root = new GameObject(id); var v = root.AddComponent<CarView>(); v.id = id;
            Transform Node(string n, Transform parent, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(parent, false); t.localPosition = at; return t; }
            v.body = Node("Body", root.transform, Vector3.zero); var lods = new[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>(), new List<Renderer>() }; var parts = new List<Renderer>();
            void Copy(MeshFilter f, Transform parent, Vector3 at, Quaternion rot, Vector3 scale)
            {
                int lod = f.name[f.name.Length - 1] - '0'; var g = new GameObject(f.name); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = rot; g.transform.localScale = scale; g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = f.GetComponent<MeshRenderer>().sharedMaterials.Select(m => Mat(id, m.name)).ToArray();
                bool inside = f.name.StartsWith("Interior") || f.name.StartsWith("Steering") || f.name.StartsWith("Liner") || f.name.StartsWith("Glass") || f.name.StartsWith("Lights"); r.shadowCastingMode = inside ? ShadowCastingMode.Off : ShadowCastingMode.On; r.motionVectorGenerationMode = MotionVectorGenerationMode.Object; lods[lod].Add(r); if (f.name.StartsWith("Body") || f.name.StartsWith("Trim") || f.name.StartsWith("Dark") || f.name.StartsWith("Lights")) if (lod < 3) parts.Add(r);
            }
            foreach (string axle in new[] { "front", "rear" })
            {
                bool front = axle == "front"; MeshFilter w0 = all.First(f => f.name == $"Wheel_{axle}_LOD0"); Vector3 hub = w0.transform.position; float radius = w0.sharedMesh.bounds.extents.y; int o = front ? 0 : 2; if (front) { v.frontRadius = hub.y; v.frontZ = hub.z; } else { v.rearRadius = hub.y; v.rearZ = hub.z; }
                foreach (int side in new[] { -1, 1 })
                {
                    int i = o + (side < 0 ? 0 : 1); Transform st = v.steer[i] = Node($"Steer_{i}", root.transform, new Vector3(hub.x * side, hub.y, hub.z)), sp = v.spin[i] = Node("Spin", st, Vector3.zero);
                    foreach (MeshFilter f in all.Where(x => x.name.StartsWith($"Wheel_{axle}"))) Copy(f, sp, Vector3.zero, (side < 0 ? Quaternion.Euler(0, 180, 0) : Quaternion.identity) * f.transform.rotation, Vector3.one);
                    foreach (MeshFilter f in all.Where(x => x.name.StartsWith($"Caliper_{axle}"))) Copy(f, st, Vector3.zero, f.transform.rotation, new Vector3(side, 1, 1));
                }
            }
            foreach (MeshFilter f in all)
            {
                if (f.name.StartsWith("Wheel") || f.name.StartsWith("Caliper")) continue;
                if (f.name.StartsWith("Steering")) { if (!v.steeringWheel) { v.steeringWheel = Node("SteeringWheel", v.body, f.transform.position); v.steeringWheel.localRotation = Quaternion.LookRotation(f.transform.rotation * Vector3.back, f.transform.rotation * Vector3.up); } Copy(f, v.steeringWheel, Vector3.zero, Quaternion.Inverse(v.steeringWheel.localRotation) * f.transform.rotation, Vector3.one); continue; }
                Copy(f, v.body, f.transform.position, f.transform.rotation, Vector3.one);
            }
            foreach (MeshFilter f in all.Where(x => x.name == "Interior_LOD0")) foreach (string slot in new[] { "ScreenCluster", "ScreenCentre" }) { Renderer r = Display(f, slot, v.body); if (r) { lods[0].Add(r); } }
            var lg = root.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(0.30f, lods[0].ToArray()), new LOD(0.11f, lods[1].ToArray()), new LOD(0.035f, lods[2].ToArray()), new LOD(0.006f, lods[3].ToArray()) }); lg.RecalculateBounds(); v.bodyParts = parts.ToArray();
            Bounds lampB = all.First(f => f.name == "Lights_LOD0").sharedMesh.bounds, bodyB = all.First(f => f.name == "Body_LOD0").sharedMesh.bounds; Vector3 sw = v.steeringWheel ? v.steeringWheel.localPosition : new Vector3(-0.37f, 0.7f, 0.4f);
            v.eye = new Vector3(sw.x, sw.y + 0.275f, sw.z - 0.56f); v.bonnet = id == "quinque" ? new Vector3(0, 0.93f, 1.88f) : id == "retura" ? new Vector3(0, 0.96f, 1.12f) : id == "goliath" ? new Vector3(0, 1.42f, 1.36f) : new Vector3(0, 1.02f, 0.62f); v.exhausts = new[] { new Vector3(-0.09f, 0.45f, -bodyB.extents.z), new Vector3(0.09f, 0.45f, -bodyB.extents.z) };
            Light L(string n, Vector3 at, Quaternion q, float cd, float angle, float range, Color c, float vol)
            {
                var g = new GameObject(n); g.transform.SetParent(v.body, false); g.transform.localPosition = at; g.transform.localRotation = q; HDAdditionalLightData h = g.AddHDLight(LightType.Spot); Light l = g.GetComponent<Light>(); l.lightUnit = LightUnit.Candela; l.spotAngle = angle; l.innerSpotAngle = angle * 0.35f; l.intensity = cd; l.color = c; l.useColorTemperature = false; l.range = range; h.affectsVolumetric = vol > 0; h.volumetricDimmer = vol; h.fadeDistance = 160; h.EnableShadows(false); l.lightmapBakeType = LightmapBakeType.Realtime; return l;
            }
            v.headlight = L("Headlight", new Vector3(0, 0.62f, bodyB.extents.z + 0.06f), Quaternion.Euler(3.2f, 0, 0), 14000, 62, 70, new Color(1, 0.96f, 0.9f), 0.03f); v.tailLight = L("TailLight", new Vector3(0, 0.76f, -bodyB.extents.z - 0.05f), Quaternion.Euler(18, 180, 0), 3, 150, 9, new Color(1, 0.05f, 0.02f), 0.12f);
            Mats.Folder("Assets/Resources/Cars"); PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Resources/Cars/{id}.prefab"); UnityEngine.Object.DestroyImmediate(root); AssetDatabase.SaveAssets(); return $"{id}: eye {v.eye}";
        }
    }
}
