using System.IO;
using Overdrive.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>1920x1080 stills from the open scene, without entering play mode.</summary>
    public static class Shots
    {
        /// <summary>views: "name u d height lookU lookD lookHeight fov" separated by ;  Places are metres round the lap and to the right.</summary>
        public static string Take(string prefix, string views, int warm = 24, int w = 1920, int h = 1080)
        {
            var info = Object.FindAnyObjectByType<TrackInfo>(); var track = new Overdrive.Sim.Track(Overdrive.Sim.Tracks.ById(info.id).Points); info.Apply();
            Vector3 At(float u, float d) { track.At(u / track.Ds, out Overdrive.Sim.Sample s); return SimSpace.Beside(s, d); }
            var go = new GameObject("ShotCamera") { hideFlags = HideFlags.HideAndDontSave }; var c = go.AddComponent<Camera>(); var hd = go.AddComponent<HDAdditionalCameraData>(); hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; c.nearClipPlane = 0.05f; c.farClipPlane = 1500;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); c.targetTexture = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); string done = "";
            Directory.CreateDirectory(Path.GetDirectoryName(prefix));
            foreach (string v in views.Split(';'))
            {
                string[] p = v.Trim().Split(' '); if (p.Length < 8) continue; float F(int i) => float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture);
                Vector3 at = At(F(1), F(2)) + Vector3.up * F(3), to = At(F(4), F(5)) + Vector3.up * F(6); go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at)); c.fieldOfView = F(7); hd.hasPersistentHistory = true;
                for (int i = 0; i < warm; i++) c.Render();
                RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; string path = $"{prefix}_{p[0]}.jpg"; File.WriteAllBytes(path, t.EncodeToJPG(92)); done += path + " ";
            }
            c.targetTexture = null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(t); return done;
        }
        public static string Open(string id) { EditorSceneManager.OpenScene($"Assets/Scenes/Tracks/{id}.unity"); return "open"; }
        public static string Stats()
        {
            long tris = 0; int n = 0; foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>()) { Mesh m = r.GetComponent<MeshFilter>().sharedMesh; if (m) for (int i = 0; i < m.subMeshCount; i++) tris += m.GetIndexCount(i) / 3; n++; }
            return $"{n} renderers, {tris / 1e6:F1} M triangles over all LODs, {Object.FindObjectsByType<Light>().Length} lights";
        }
    }
}
