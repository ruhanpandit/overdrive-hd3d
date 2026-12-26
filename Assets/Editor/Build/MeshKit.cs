using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overdrive.EditorTools
{
    /// <summary>Collects vertices for a static mesh. UV0 is in metres or tiles, colour is (occlusion, cleanliness, variation).</summary>
    public sealed class MeshKit
    {
        public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Vector2> U = new List<Vector2>();
        public readonly List<Vector4> U1 = new List<Vector4>();
        public readonly List<Color32> C = new List<Color32>();
        public readonly List<int> I = new List<int>();

        public int V(Vector3 p, Vector3 n, Vector2 u, float ao = 1, Vector4 u1 = default)
        {
            P.Add(p); N.Add(n); U.Add(u); U1.Add(u1);
            C.Add(new Color32((byte)(Mathf.Clamp01(ao) * 255), 255, 255, 255));
            return P.Count - 1;
        }
        /// <summary>a, b, c, d in clockwise order as seen from the front.</summary>
        public void Q(int a, int b, int c, int d) { I.Add(a); I.Add(b); I.Add(c); I.Add(a); I.Add(c); I.Add(d); }

        /// <summary>A flat quad. o is the lower left corner seen from the front; r goes right, u goes up.</summary>
        public void Quad(Vector3 o, Vector3 r, Vector3 u, Rect uv, float ao0 = 1, float ao1 = 1, Vector4 u1 = default)
        {
            Vector3 n = Vector3.Cross(u, r).normalized;
            int a = V(o, n, new Vector2(uv.xMin, uv.yMin), ao0, u1), b = V(o + u, n, new Vector2(uv.xMin, uv.yMax), ao1, u1);
            int c = V(o + r + u, n, new Vector2(uv.xMax, uv.yMax), ao1, u1), d = V(o + r, n, new Vector2(uv.xMax, uv.yMin), ao0, u1);
            Q(a, b, c, d);
        }
        public void QuadM(Vector3 o, Vector3 r, Vector3 u, float ao0 = 1, float ao1 = 1) => Quad(o, r, u, new Rect(0, 0, r.magnitude, u.magnitude), ao0, ao1);

        /// <summary>A flat quad that faces n, whichever way r was given.</summary>
        public void Face(Vector3 o, Vector3 r, Vector3 u, Vector3 n, Rect? uv = null, float ao0 = 1, float ao1 = 1) { if (Vector3.Dot(Vector3.Cross(u, r), n) < 0) { o += r; r = -r; } if (uv == null) QuadM(o, r, u, ao0, ao1); else Quad(o, r, u, uv.Value, ao0, ao1); }

        /// <summary>A box from its base centre, with chamfered vertical and top edges. No bottom.</summary>
        public void Box(Vector3 at, Quaternion q, Vector3 size, float bevel = 0.01f, float ao = 1, bool bottom = false)
        {
            float x = size.x / 2, z = size.z / 2, y = size.y, b = Mathf.Min(bevel, Mathf.Min(x, Mathf.Min(z, y)) * 0.9f);
            Vector3 L(float a, float c, float d) => at + q * new Vector3(a, c, d);
            void F(Vector3 o, Vector3 r, Vector3 u) => Quad(o, r, u, new Rect(0, 0, r.magnitude, u.magnitude), ao * 0.75f, ao);
            F(L(x - b, 0, z), q * new Vector3(-2 * (x - b), 0, 0), q * new Vector3(0, y - b, 0));
            F(L(-x + b, 0, -z), q * new Vector3(2 * (x - b), 0, 0), q * new Vector3(0, y - b, 0));
            F(L(x, 0, -z + b), q * new Vector3(0, 0, 2 * (z - b)), q * new Vector3(0, y - b, 0));
            F(L(-x, 0, z - b), q * new Vector3(0, 0, -2 * (z - b)), q * new Vector3(0, y - b, 0));
            F(L(-x + b, y, -z + b), q * new Vector3(2 * (x - b), 0, 0), q * new Vector3(0, 0, 2 * (z - b)));
            if (bottom) F(L(-x, 0, z), q * new Vector3(2 * x, 0, 0), q * new Vector3(0, 0, -2 * z));
            if (b <= 0) return;
            // Chamfers.
            Vector3 up = q * new Vector3(0, y - b, 0);
            F(L(x, 0, z - b), q * new Vector3(-b, 0, b), up); F(L(-x + b, 0, z), q * new Vector3(-b, 0, -b), up);
            F(L(-x, 0, -z + b), q * new Vector3(b, 0, -b), up); F(L(x - b, 0, -z), q * new Vector3(b, 0, b), up);
            F(L(x - b, y - b, z), q * new Vector3(-2 * (x - b), 0, 0), q * new Vector3(0, b, -b)); F(L(-x + b, y - b, -z), q * new Vector3(2 * (x - b), 0, 0), q * new Vector3(0, b, b));
            F(L(x, y - b, -z + b), q * new Vector3(0, 0, 2 * (z - b)), q * new Vector3(-b, b, 0)); F(L(-x, y - b, z - b), q * new Vector3(0, 0, -2 * (z - b)), q * new Vector3(b, b, 0));
        }

        /// <summary>A round tube through the points.</summary>
        public void Tube(IList<Vector3> pts, float r, int sides = 8, bool caps = true, float taper = 1)
        {
            int start = P.Count; float len = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 t = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 a = Vector3.Cross(Mathf.Abs(t.y) > 0.95f ? Vector3.forward : Vector3.up, t).normalized, b = Vector3.Cross(t, a);
                if (i > 0) len += (pts[i] - pts[i - 1]).magnitude;
                float rr = r * Mathf.Lerp(1, taper, (float)i / (pts.Count - 1));
                for (int k = 0; k <= sides; k++)
                {
                    float w = 2 * Mathf.PI * k / sides; Vector3 n = a * Mathf.Cos(w) + b * Mathf.Sin(w);
                    V(pts[i] + n * rr, n, new Vector2(k * 2 * Mathf.PI * r / sides, len));
                }
            }
            for (int i = 0; i < pts.Count - 1; i++) for (int k = 0; k < sides; k++) { int o = start + i * (sides + 1) + k; Q(o, o + sides + 1, o + sides + 2, o + 1); }
            if (!caps) return;
            for (int e = 0; e < 2; e++)
            {
                int i = e == 0 ? 0 : pts.Count - 1; Vector3 n = (e == 0 ? pts[0] - pts[1] : pts[i] - pts[i - 1]).normalized; int c = V(pts[i], n, Vector2.zero), first = P.Count;
                for (int k = 0; k <= sides; k++) V(P[start + i * (sides + 1) + k], n, Vector2.zero);
                for (int k = 0; k < sides; k++) { I.Add(c); I.Add(first + (e == 0 ? k : k + 1)); I.Add(first + (e == 0 ? k + 1 : k)); }
            }
        }

        public Mesh Build(string name)
        {
            // Every triangle faces the way its normals do.
            for (int i = 0; i < I.Count; i += 3)
            {
                int a = I[i], b = I[i + 1], c = I[i + 2];
                if (Vector3.Dot(Vector3.Cross(P[b] - P[a], P[c] - P[a]), N[a] + N[b] + N[c]) < 0) { I[i + 1] = c; I[i + 2] = b; }
            }
            var m = new Mesh { name = name, indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(P); m.SetNormals(N); m.SetUVs(0, U); if (U1.Exists(v => v != Vector4.zero)) m.SetUVs(3, U1); m.SetColors(C); m.SetTriangles(I, 0);
            m.RecalculateBounds(); m.UploadMeshData(false);
            return m;
        }
    }

    /// <summary>Creates and reuses materials, in Assets/Generated/Materials.</summary>
    public static class Mats
    {
        public const string Root = "Assets/Generated";
        public static void Folder(string path)
        {
            string[] s = path.Split('/'); string at = s[0];
            for (int i = 1; i < s.Length; i++) { if (!AssetDatabase.IsValidFolder(at + "/" + s[i])) AssetDatabase.CreateFolder(at, s[i]); at += "/" + s[i]; }
        }
        public static Texture2D Tex(string path)
        {
            foreach (string e in new[] { ".png", ".jpg" }) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path + e); if (t) return t; }
            return null;
        }
        public static Material Make(string name, string shader)
        {
            Folder(Root + "/Materials"); string path = $"{Root}/Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); var s = Shader.Find("Overdrive/" + shader) ?? Shader.Find(shader);
            if (s == null) throw new System.Exception("No shader " + shader);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } else m.shader = s;
            m.enableInstancing = true; EditorUtility.SetDirty(m);
            return m;
        }
        private static Material Maps(Material m, string stem)
        {
            void T(string p, string suf) { Texture2D t = Tex(stem + suf); if (t) m.SetTexture(p, t); }
            T("_BaseMap", "_BC"); T("_NormalMap", "_N"); T("_MaskMap", "_M"); if (m.HasProperty("_EmissionMap")) T("_EmissionMap", "_E");
            return m;
        }
        /// <summary>A tiling surface. metres: how much one copy of the photo covers.</summary>
        public static Material Surface(string name, string tex, float metres, bool world = true, Color? tint = null, float porosity = 0.6f, float grime = 0.35f, float leaks = 0, float normal = 1, float smooth = 1, float metal = 1)
        {
            Material m = Make(name, "Surface"); if (tex != null) Maps(m, $"Assets/Art/Textures/{tex}/{tex}");
            m.SetVector("_Tiling", new Vector4(1 / metres, 1 / metres, 0, 0)); m.SetFloat("_World", world ? 1 : 0); m.SetColor("_BaseColor", tint ?? Color.white);
            m.SetFloat("_Porosity", porosity); m.SetFloat("_Grime", grime); m.SetFloat("_Leaks", leaks); m.SetFloat("_NormalScale", normal); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            return m;
        }
        /// <summary>A plain material: no photo, but still grime, wetness and variation.</summary>
        public static Material Plain(string name, Color c, float metal, float smooth, float grime = 0.3f, float porosity = 0.1f, float leaks = 0) =>
            Surface(name, null, 1, true, c, porosity, grime, leaks, 1, smooth, metal);
        public static Material Glow(string name, Color c, float nits)
        {
            Material m = Plain(name, new Color(0.7f, 0.7f, 0.7f), 0, 0.6f, 0); m.SetColor("_GlowColor", c.linear * nits); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; return m;
        }
        public static Material Sign(string name, string atlas, float nits)
        {
            Material m = Plain(name, Color.white, 0, 0.55f, 0.25f); Maps(m, "Assets/Art/Signs/" + atlas); m.SetFloat("_World", 0); m.SetVector("_Tiling", new Vector4(1, 1, 0, 0));
            m.SetColor("_GlowColor", Color.white * nits); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; return m;
        }
        public static Material Facade(string tex, Vector2 cells, float lit, float nits, float grime = 0.4f, float leaks = 0.4f, string name = null, Color? tint = null)
        {
            Material m = Maps(Make(name ?? tex, "Facade"), $"Assets/Art/Textures/{tex}/{tex}"); m.SetVector("_Cells", cells); m.SetTexture("_InteriorMap", Tex("Assets/Art/Interiors/Interiors_BC")); m.SetFloat("_LitShare", lit); m.SetFloat("_WindowNits", nits); m.SetFloat("_Grime", grime); m.SetFloat("_Leaks", leaks);
            m.SetColor("_Tint", tint ?? Color.white); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; return m;
        }
        public static Material Model(string id, string mat, bool cutout = false)
        {
            string stem = $"Assets/Art/Models/{id}/{mat}"; Material m = Maps(Make(mat, cutout ? "SurfaceCutout" : "Surface"), stem);
            m.SetFloat("_World", 0); m.SetVector("_Tiling", new Vector4(1, 1, 0, 0)); m.SetFloat("_Porosity", 0.4f); m.SetFloat("_Grime", 0.2f); m.SetFloat("_Macro", 0.18f); m.SetFloat("_Leaks", 0.15f);
            return m;
        }
    }
}
