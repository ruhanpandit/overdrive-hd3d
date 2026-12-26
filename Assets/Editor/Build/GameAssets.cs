using System.Collections.Generic;
using System.IO;
using System.Linq;
using Overdrive.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UIElements;

namespace Overdrive.EditorTools
{
    /// <summary>Makes what the game loads by name: effect materials, the UI panel and the list of scenes.</summary>
    public static class GameAssets
    {
        public static string Run()
        {
            Mats.Folder("Assets/Resources/Fx"); Material M(string n, string shader) { string p = $"Assets/Resources/Fx/{n}.mat"; var s = Shader.Find("Overdrive/" + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } else m.shader = s; if (m.HasProperty("_EnableBlendModePreserveSpecularLighting")) { m.SetFloat("_EnableBlendModePreserveSpecularLighting", 0); HDMaterial.ValidateMaterial(m); } EditorUtility.SetDirty(m); return m; }
            Texture2D T(string n) => Mats.Tex("Assets/Art/Fx/" + n + "_BC"); Material Lit(string n, string tex, Color c, float smooth, float soft, float round) { Material m = M(n, "FxLit"); m.SetTexture("_BaseMap", tex == null ? null : T(tex)); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Soft", soft); m.SetFloat("_Round", round); return m; }
            Lit("Smoke", "Smoke", new Color(0.86f, 0.86f, 0.87f, 0.8f), 0, 0.5f, 1); Lit("Under", "Under", new Color(0.004f, 0.004f, 0.004f, 0.94f), 0, 0, 0).renderQueue = 2952; Lit("Spray", "Spray", new Color(0.36f, 0.37f, 0.39f, 0.62f), 0, 0.3f, 1); Lit("Rain", null, new Color(0.8f, 0.84f, 0.9f, 0.35f), 0, 0, 1); Lit("Skid", "Skid", new Color(0.035f, 0.035f, 0.036f, 0.85f), 0.42f, 0, 0).renderQueue = 2951; Lit("Debris", null, Color.white, 0.5f, 0, 0);
            M("Spark", "FxGlow").SetColor("_GlowColor", new Color(1, 0.42f, 0.1f) * 900); Material h = M("Haze", "FxBend"); h.SetFloat("_Drops", 0); h.SetFloat("_Amount", 1); Material l = M("LensRain", "FxBend"); l.SetFloat("_Drops", 1); l.SetFloat("_Amount", 0.35f); l.renderQueue = 3090; M("Ghost", "Ghost").SetColor("_GlowColor", new Color(0.65f, 0.82f, 1) * 6);
            const string tss = "Assets/Resources/Ui/Theme.tss"; if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Resources/Ui/Panel.asset"); if (!panel) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, "Assets/Resources/Ui/Panel.asset"); }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss); panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1920, 1080); panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; panel.match = 1; EditorUtility.SetDirty(panel); Scenes(); AssetDatabase.SaveAssets(); return "fx, ui, " + EditorBuildSettings.scenes.Length + " scenes";
        }
        public static void Scenes()
        {
            var l = new List<EditorBuildSettingsScene>(); foreach (string p in new[] { "Assets/Scenes/Garage.unity" }.Concat(Sim.Tracks.All.Select(t => $"Assets/Scenes/Tracks/{t.Id}.unity"))) if (File.Exists(p)) l.Add(new EditorBuildSettingsScene(p, true)); EditorBuildSettings.scenes = l.ToArray();
        }
    }
}
