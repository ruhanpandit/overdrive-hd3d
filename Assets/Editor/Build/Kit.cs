using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Overdrive.EditorTools
{
    /// <summary>Prefabs for downloaded and built pieces, each with LODs.</summary>
    public static class Kit
    {
        private static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, GameObject> files = new Dictionary<string, GameObject>();
        public static Func<string, string, Material> Override;
        public static void Forget() { cache.Clear(); files.Clear(); }

        private static GameObject File(string id)
        {
            if (!files.TryGetValue(id, out GameObject g) || !g) files[id] = g = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Models/{id}/{id}.fbx");
            if (!g) throw new Exception("No model " + id);
            return g;
        }
        public static string[] Nodes(string id) => File(id).GetComponentsInChildren<MeshFilter>(true).Select(f => f.name).Where(n => n.EndsWith("_LOD0")).Select(n => n.Substring(0, n.Length - 5)).ToArray();

        /// <summary>One or more nodes of a model as a prefab. With several nodes their places relative to the first are kept when together is set.</summary>
        public static GameObject Piece(string id, float cull, string variant, bool together, params string[] nodes)
        {
            string key = id + "/" + string.Join("+", nodes) + variant;
            if (cache.TryGetValue(key, out GameObject hit) && hit) return hit;
            GameObject src = File(id); if (nodes.Length == 0) nodes = Nodes(id);
            MeshFilter[] all = src.GetComponentsInChildren<MeshFilter>(true);
            var root = new GameObject(nodes[0] + variant); var lods = new List<Renderer>[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() }; Vector3 origin = Vector3.zero; bool first = true;
            foreach (string n in nodes)
                for (int l = 0; l < 3; l++)
                {
                    MeshFilter f = all.FirstOrDefault(x => x.name == n + "_LOD" + l);
                    if (!f) { if (l == 0) throw new Exception($"No node {n} in {id}"); continue; }
                    if (first) { origin = f.transform.position; first = false; }
                    var g = new GameObject(f.name); g.transform.SetParent(root.transform, false); g.transform.localPosition = together ? f.transform.position - origin : Vector3.zero; g.transform.localRotation = f.transform.rotation; g.transform.localScale = f.transform.lossyScale;
                    g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; var r = g.AddComponent<MeshRenderer>();
                    r.sharedMaterials = f.GetComponent<MeshRenderer>().sharedMaterials.Select(m => Mat(id, m.name, variant)).ToArray();
                    lods[l].Add(r);
                }
            for (int l = 1; l < 3; l++) if (lods[l].Count < lods[0].Count) foreach (Renderer r in lods[l - 1]) if (!lods[l].Any(x => x.name.StartsWith(r.name.Substring(0, r.name.Length - 1)))) lods[l].Add(r);
            Finish(root, lods, cull); return cache[key] = Save(root, key);
        }
        public static GameObject Prop(string id, float cull = 0.012f, params string[] nodes) => Piece(id, cull, "", true, nodes);

        private static void Finish(GameObject root, List<Renderer>[] lods, float cull)
        {
            var g = root.AddComponent<LODGroup>(); g.fadeMode = LODFadeMode.None;
            g.SetLODs(new[] { new LOD(0.22f, lods[0].ToArray()), new LOD(0.07f, lods[1].ToArray()), new LOD(cull, lods[2].ToArray()) }); g.RecalculateBounds();
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic);
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = ReceiveGI.LightProbes;
        }
        private static GameObject Save(GameObject root, string key)
        {
            Mats.Folder(Mats.Root + "/Prefabs"); string path = $"{Mats.Root}/Prefabs/{key.Replace('/', '_').Replace('+', '_')}"; if (path.Length > 120) path = path.Substring(0, 110) + Mathf.Abs(key.GetHashCode());
            GameObject p = PrefabUtility.SaveAsPrefabAsset(root, path + ".prefab"); UnityEngine.Object.DestroyImmediate(root); return p;
        }

        /// <summary>Materials that Poly Haven marks as cut out are leaves.</summary>
        private static bool Leafy(string id, string name)
        {
            if (name.EndsWith("_cards")) return true; string f = $"Assets/Art/Models/{id}/materials.json"; if (!System.IO.File.Exists(f)) return false; string j = System.IO.File.ReadAllText(f); int i = j.IndexOf($"\"{name}\": {{"); if (i < 0) return false; string part = j.Substring(i, Mathf.Min(90, j.Length - i)); return part.Contains("MASK") || part.Contains("BLEND");
        }
        private static readonly string[] cut = { "modular_chainlink_fence_wire" };
        private static Material Mat(string id, string name, string variant)
        {
            Material o = Override?.Invoke(name, variant); if (o) return o;
            if (name.EndsWith("_glass")) return Mats.Plain("Glass_plain", new Color(0.03f, 0.035f, 0.035f), 0, 0.95f, 0.1f);
            if (name.EndsWith("_bulb")) return Mats.Glow("Bulb_warm", new Color(1, 0.8f, 0.55f), 6000);
            bool shell = name.StartsWith("drone_rock") || name.StartsWith("rock_face") || name == "mountainside"; Material x = Mats.Model(id, name, cut.Contains(name) || shell || Leafy(id, name)); if (shell) x.SetFloat("_Cutoff", 0); if (Leafy(id, name)) { x.SetFloat("_Thin", name.EndsWith("_cards") ? 0.6f : 0.35f); x.SetFloat("_Cutoff", 0.45f); x.SetFloat("_Leaks", 0); x.SetFloat("_Grime", 0.08f); x.SetFloat("_Smoothness", 0.75f); } return x;
        }

        /// <summary>A prefab from generated meshes, all at one level of detail.</summary>
        /// <summary>As Made, with one part that has a cheaper mesh once the piece is smaller than swap of the screen's height.</summary>
        public static GameObject MadeTwo(string name, float cull, float swap, (MeshKit mesh, Material mat) near, (MeshKit mesh, Material mat) far, params (MeshKit mesh, Material mat)[] parts)
        {
            if (cache.TryGetValue("made/" + name, out GameObject hit) && hit) return hit; var all = new List<(MeshKit, Material)>(parts) { near, far }; GameObject p = Made(name, cull, all.ToArray()); string path = AssetDatabase.GetAssetPath(p); GameObject root = PrefabUtility.LoadPrefabContents(path);
            Renderer[] rs = root.GetComponentsInChildren<Renderer>(); int n = rs.Length; var a = rs.Take(n - 1).ToArray(); var b = rs.Take(n - 2).Append(rs[n - 1]).ToArray(); root.GetComponent<LODGroup>().SetLODs(new[] { new LOD(swap, a), new LOD(cull, b) }); PrefabUtility.SaveAsPrefabAsset(root, path); PrefabUtility.UnloadPrefabContents(root); return cache["made/" + name] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        public static GameObject Made(string name, float cull, params (MeshKit mesh, Material mat)[] parts)
        {
            if (cache.TryGetValue("made/" + name, out GameObject hit) && hit) return hit;
            Mats.Folder(Mats.Root + "/Meshes"); var root = new GameObject(name); var rs = new List<Renderer>(); int k = 0;
            foreach ((MeshKit mesh, Material mat) in parts)
            {
                if (mesh.I.Count == 0) continue; string n = name + "_" + k++; Mesh m = SaveMesh(mesh.Build(n), $"{Mats.Root}/Meshes/{n}.asset");
                var g = new GameObject(n); g.transform.SetParent(root.transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; rs.Add(r);
            }
            var lg = root.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(cull, rs.ToArray()) }); lg.RecalculateBounds();
            foreach (Renderer r in rs) { GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic); ((MeshRenderer)r).receiveGI = ReceiveGI.LightProbes; }
            return cache["made/" + name] = Save(root, "made_" + name);
        }
        public static Mesh SaveMesh(Mesh m, string path)
        {
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old) { EditorUtility.CopySerialized(m, old); UnityEngine.Object.DestroyImmediate(m); EditorUtility.SetDirty(old); return old; }
            AssetDatabase.CreateAsset(m, path); return m;
        }
    }
}
