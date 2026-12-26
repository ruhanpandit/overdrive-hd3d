using System.Reflection;
using Overdrive.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Overdrive.EditorTools
{
    /// <summary>Bakes the open track's Adaptive Probe Volumes. Start returns at once; poll Status, then call Finish.</summary>
    public static class ProbeBake
    {
        public static string Start(float spacing = 4, int rays = 192, int passes = 2, bool again = false)
        {
            Scene scene = SceneManager.GetActiveScene(); string id = Object.FindAnyObjectByType<TrackInfo>().id, dir = $"{Mats.Root}/{id}", guid = AssetDatabase.AssetPathToGUID(scene.path);
            var ls = new LightingSettings { name = id, bakedGI = true, realtimeGI = false, lightmapper = LightingSettings.Lightmapper.UnityComputeGPU, mixedBakeMode = MixedLightingMode.IndirectOnly };
            AssetDatabase.DeleteAsset(dir + "/Lighting.lighting"); AssetDatabase.CreateAsset(ls, dir + "/Lighting.lighting"); Lightmapping.lightingSettings = ls;
            ProbeVolumeBakingSet set = SetOf(scene);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ProbeVolumeBakingSet>(); typeof(ProbeVolumeBakingSet).GetMethod("SetDefaults", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(set, null);
                AssetDatabase.CreateAsset(set, dir + "/Probes.asset"); set.TryAddScene(guid);
            }
            set.minDistanceBetweenProbes = spacing; set.simplificationLevels = 2; set.minRendererVolumeSize = 2; EditorUtility.SetDirty(set); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene);
            TrackInfo info = Object.FindAnyObjectByType<TrackInfo>(); info.Apply(); string proxy = BakeProxy.Make(info.transform);
            AdaptiveProbeVolumes.SetLightingBakerOverride(new RayBaker(spacing, rays, passes)); ProbeReferenceVolume.instance.SetActiveBakingSet(set); t0 = EditorApplication.timeSinceStartup;
            if (AdaptiveProbeVolumes.BakeAsync()) return "started: " + proxy;
            if (again) return "did not start"; Finish(); AssetDatabase.DeleteAsset(dir + "/Probes.asset"); return Start(spacing, rays, passes, true); // a set left from an earlier build of the scene can refuse
        }
        /// <summary>The package keeps this lookup internal.</summary>
        private static ProbeVolumeBakingSet SetOf(Scene scene)
        {
            foreach (MethodInfo m in typeof(ProbeVolumeBakingSet).GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
                if (m.Name == "GetBakingSetForScene" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(Scene)) return (ProbeVolumeBakingSet)m.Invoke(null, new object[] { scene });
            throw new System.MissingMethodException("GetBakingSetForScene");
        }
        private static double t0;
        public static string Status() => AdaptiveProbeVolumes.isRunning ? $"running {EditorApplication.timeSinceStartup - t0:F0} s" : "idle";
        public static string Finish() { AdaptiveProbeVolumes.SetLightingBakerOverride(null); BakeProxy.Clear(); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); ProbeVolumeBakingSet s = SetOf(SceneManager.GetActiveScene()); return s != null && s.HasBakedData() ? "baked" : "no data"; }
    }
}
