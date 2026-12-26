using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdrive.EditorTools
{
    /// <summary>
    /// The scene as the light baker sees it: the real geometry merged by material into a few hundred meshes, each with that
    /// material's average colour and glow. Baking every object by itself takes hours and looks the same after a bounce.
    /// </summary>
    public static class BakeProxy
    {
        public const int Layer = 31; public static readonly List<(Collider c, Color albedo, Color glow)> Surfaces = new List<(Collider, Color, Color)>();
        private const string Name = "Bake proxy"; private const float Cell = 400;

        public static string Make(Transform root)
        {
            Clear(); var parts = new Dictionary<(Material, int, int), (List<Vector3> p, List<Vector3> n)>(); var last = new Dictionary<Renderer, bool>(); int used = 0;
            foreach (LODGroup g in root.GetComponentsInChildren<LODGroup>())
            {
                LOD[] l = g.GetLODs(); bool big = g.size * g.transform.lossyScale.x > 1.1f; var keep = new HashSet<Renderer>(l[l.Length - 1].renderers.Where(r => r)); if (keep.Count == 0 && l.Length > 1) keep = new HashSet<Renderer>(l[l.Length - 2].renderers.Where(r => r));
                foreach (LOD x in l) foreach (Renderer r in x.renderers) if (r) last[r] = big && keep.Contains(r);
            }
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (last.TryGetValue(r, out bool ok) && !ok) continue; Mesh m = r.GetComponent<MeshFilter>().sharedMesh; if (!m) continue; used++;
                using (Mesh.MeshDataArray a = MeshUtility.AcquireReadOnlyMeshData(m))
                {
                    Mesh.MeshData d = a[0]; var v = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(v); Matrix4x4 to = r.transform.localToWorldMatrix; bool flip = to.determinant < 0; Material[] mats = r.sharedMaterials;
                    for (int s = 0; s < d.subMeshCount && s < mats.Length; s++)
                    {
                        if (!mats[s]) continue; var idx = new Unity.Collections.NativeArray<int>(d.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(idx, s);
                        for (int i = 0; i + 2 < idx.Length; i += 3)
                        {
                            Vector3 p0 = to.MultiplyPoint3x4(v[idx[i]]), p1 = to.MultiplyPoint3x4(v[idx[i + (flip ? 2 : 1)]]), p2 = to.MultiplyPoint3x4(v[idx[i + (flip ? 1 : 2)]]); Vector3 n = Vector3.Cross(p1 - p0, p2 - p0); if (n.sqrMagnitude < 1e-7f) continue; n.Normalize();
                            var key = (mats[s], Mathf.FloorToInt(p0.x / Cell), Mathf.FloorToInt(p0.z / Cell)); if (!parts.TryGetValue(key, out var k)) parts[key] = k = (new List<Vector3>(), new List<Vector3>()); k.p.Add(p0); k.p.Add(p1); k.p.Add(p2); k.n.Add(n); k.n.Add(n); k.n.Add(n);
                        }
                    }
                }
            }
            var host = new GameObject(Name); var flat = new Dictionary<Material, (Color, Color)>(); long tris = 0; var made = new List<(Mesh m, GameObject g, Material from)>(); var plain = new Material(Shader.Find("HDRP/Lit"));
            foreach (var kv in parts)
            {
                int count = kv.Value.p.Count; var m = new Mesh { indexFormat = count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(kv.Value.p); m.SetNormals(kv.Value.n); m.SetTriangles(Enumerable.Range(0, count).ToArray(), 0); m.RecalculateBounds(); tris += count / 3;
                var g = new GameObject(kv.Key.Item1.name) { layer = Layer }; g.transform.SetParent(host.transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = plain; r.receiveGI = ReceiveGI.LightProbes; GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI); made.Add((m, g, kv.Key.Item1));
            }
            const MeshColliderCookingOptions cook = MeshColliderCookingOptions.UseFastMidphase; EntityId[] ids = made.Select(x => x.m.GetEntityId()).ToArray(); System.Threading.Tasks.Parallel.For(0, ids.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, i => Physics.BakeMesh(ids[i], false, cook));
            foreach ((Mesh m, GameObject g, Material from) in made) { var c = g.AddComponent<MeshCollider>(); c.cookingOptions = cook; c.sharedMesh = m; if (!flat.TryGetValue(from, out var f)) flat[from] = f = Flat(from); Surfaces.Add((c, f.Item1, f.Item2)); }
            return $"{used} renderers became {parts.Count} meshes, {tris / 1000} k triangles, {flat.Count} materials";
        }
        public static void Clear() { Surfaces.Clear(); GameObject g = GameObject.Find(Name); if (!g) return; foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>()) Object.DestroyImmediate(f.sharedMesh); Object.DestroyImmediate(g); }

        private static (Color, Color) Flat(Material m)
        {
            Color c = Get(m, "_BaseColor", Get(m, "_Tint", Color.grey)).linear, e = Color.black, map = Average(m, "_BaseMap"), lit = Average(m, "_EmissionMap"); string s = m.shader.name; c = new Color(c.r * map.r, c.g * map.g, c.b * map.b); float wet = Shader.GetGlobalVector("_OD_Weather").x;
            if (s.EndsWith("/Room")) { bool shop = m.GetFloat("_Shop") > 0.5f; e = (shop ? new Color(1, 0.86f, 0.7f) : new Color(1, 0.78f, 0.55f)) * (m.GetFloat("_Nits") * m.GetFloat("_LitShare") * 0.6f); c = new Color(0.03f, 0.03f, 0.03f); }
            else if (s.EndsWith("/Facade")) e = lit * (m.GetFloat("_WindowNits") * m.GetFloat("_LitShare") * 0.75f); else if (s.EndsWith("/Road")) c = map * 0.6f;
            else if (m.HasProperty("_GlowColor")) { Color g = m.GetColor("_GlowColor"); e = new Color(g.r * lit.r, g.g * lit.g, g.b * lit.b); }
            c *= Mathf.Lerp(1, 0.7f, wet); return (new Color(Mathf.Clamp(c.r, 0.01f, 0.85f), Mathf.Clamp(c.g, 0.01f, 0.85f), Mathf.Clamp(c.b, 0.01f, 0.85f)), e);
        }
        private static Color Get(Material m, string p, Color or) => m.HasProperty(p) ? m.GetColor(p) : or;
        /// <summary>Linear average of a texture; white when there is none.</summary>
        private static Color Average(Material m, string p)
        {
            Texture t = m.HasProperty(p) ? m.GetTexture(p) : null; if (!t) return Color.white; RenderTexture a = RenderTexture.GetTemporary(64, 64, 0, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); Graphics.Blit(t, a); var r = new Texture2D(64, 64, TextureFormat.RGBAHalf, false, true); RenderTexture.active = a; r.ReadPixels(new Rect(0, 0, 64, 64), 0, 0); RenderTexture.active = null; RenderTexture.ReleaseTemporary(a);
            Color sum = Color.clear; foreach (Color x in r.GetPixels()) sum += x; Object.DestroyImmediate(r); return sum / 4096;
        }
    }
}
