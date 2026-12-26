using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>Rebuilds the HDRP quality tiers and the player settings. Safe to run again.</summary>
    public static class ProjectSetup
    {
        private static readonly string[] tiers = { "Low", "Medium", "High", "Ultra" };
        private const string Folder = "Assets/Settings/Tiers";

        [MenuItem("Overdrive/Set up project")]
        public static string Run()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Settings", "Tiers");
            var assets = new HDRenderPipelineAsset[4];
            for (int i = 0; i < 4; i++)
            {
                string path = $"{Folder}/HDRP {tiers[i]}.asset";
                if (AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(path) == null) AssetDatabase.CopyAsset("Assets/Settings/HDRP High Fidelity.asset", path);
                assets[i] = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(path);
                Configure(assets[i], i);
            }
            Quality(assets);
            Player();
            AssetDatabase.SaveAssets();
            return missing.Length == 0 ? "ok" : "missing: " + missing;
        }

        private static string missing = "";
        private static void Set(SerializedObject o, string name, object v)
        {
            SerializedProperty p = o.FindProperty("m_RenderPipelineSettings." + name);
            if (p == null) { missing += name + " "; return; }
            switch (p.propertyType)
            {
                case SerializedPropertyType.Boolean: p.boolValue = (bool)v; break;
                case SerializedPropertyType.Float: p.floatValue = Convert.ToSingle(v); break;
                default: p.intValue = Convert.ToInt32(v); break;
            }
        }

        private static void Configure(HDRenderPipelineAsset a, int q)
        {
            var o = new SerializedObject(a);
            void S(string n, object v) => Set(o, n, v);
            S("supportSSR", true); S("supportSSRTransparent", false); S("supportSSAO", true); S("supportSSGI", q == 3);
            S("supportSubsurfaceScattering", false); S("supportVolumetrics", true); S("supportVolumetricClouds", false); S("supportLightLayers", false);
            S("supportWater", false); S("supportDistortion", true); S("supportTransparentBackface", false); S("supportTransparentDepthPrepass", false); S("supportTransparentDepthPostpass", false);
            S("supportCustomPass", true); S("supportVariableRateShading", false); S("supportedLitShaderMode", (int)RenderPipelineSettings.SupportedLitShaderMode.DeferredOnly);
            S("colorBufferFormat", (int)RenderPipelineSettings.ColorBufferFormat.R11G11B10); S("supportDecals", true); S("supportMotionVectors", true);
            S("supportScreenSpaceLensFlare", true); S("supportDataDrivenLensFlare", true); S("supportDitheringCrossFade", true); S("supportTerrainHole", false);
            S("lightProbeSystem", 1); S("probeVolumeMemoryBudget", 512); S("probeVolumeSHBands", 1); S("supportRayTracing", false);
            S("supportShadowMask", true); S("supportHighQualityLineRendering", false); S("supportComputeThickness", false);
            S("lightLoopSettings.skyReflectionSize", q >= 2 ? 512 : 256); S("lightLoopSettings.maxPunctualLightsOnScreen", 512); S("lightLoopSettings.maxAreaLightsOnScreen", 16);
            S("lightLoopSettings.maxDirectionalLightsOnScreen", 2); S("lightLoopSettings.maxCubeReflectionOnScreen", 32); S("lightLoopSettings.reflectionProbeTexCacheSize", (8192 << 16) | 4096); S("lightLoopSettings.maxPlanarReflectionOnScreen", 1);
            S("lightLoopSettings.maxDecalsOnScreen", 512); S("lightLoopSettings.maxLightsPerClusterCell", 24);
            S("lightLoopSettings.maxLocalVolumetricFogSize", 32); S("lightLoopSettings.maxLocalVolumetricFogOnScreen", 16);
            int atlas = q == 0 ? 1024 : q == 3 ? 4096 : 2048;
            S("hdShadowInitParams.punctualLightShadowAtlas.shadowAtlasResolution", atlas); S("hdShadowInitParams.cachedPunctualLightShadowAtlas", q == 0 ? 2048 : 4096);
            S("hdShadowInitParams.areaLightShadowAtlas.shadowAtlasResolution", 512); S("hdShadowInitParams.cachedAreaLightShadowAtlas", 512);
            S("hdShadowInitParams.punctualShadowFilteringQuality", q == 0 ? 0 : 1); S("hdShadowInitParams.directionalShadowFilteringQuality", q == 0 ? 0 : 1); S("hdShadowInitParams.maxShadowRequests", 128);
            S("hdShadowInitParams.supportContactShadows", true); S("hdShadowInitParams.supportScreenSpaceShadows", false);
            S("decalSettings.drawDistance", q == 0 ? 60 : 140); S("decalSettings.atlasWidth", 2048); S("decalSettings.atlasHeight", 2048); S("decalSettings.perChannelMask", true);
            S("lowresTransparentSettings.enabled", true);
            S("dynamicResolutionSettings.enabled", true); S("dynamicResolutionSettings.minPercentage", 50); S("dynamicResolutionSettings.maxPercentage", 100);
            S("dynamicResolutionSettings.dynResType", 1); S("dynamicResolutionSettings.upsampleFilter", 4);
            S("dynamicResolutionSettings.useMipBias", true); S("dynamicResolutionSettings.forceResolution", false);
            SerializedProperty d = o.FindProperty("m_RenderPipelineSettings.dynamicResolutionSettings");
            foreach (SerializedProperty c in d) if (c.depth == d.depth + 1 && c.name.IndexOf("dlss", StringComparison.OrdinalIgnoreCase) >= 0 && c.propertyType == SerializedPropertyType.Boolean && c.name.StartsWith("enable")) c.boolValue = true;
            // DLSS first, then FSR 2 for other cards.
            d = o.FindProperty("m_RenderPipelineSettings.dynamicResolutionSettings"); SerializedProperty up = d.FindPropertyRelative("advancedUpscalerNames"); up.arraySize = 2; up.GetArrayElementAtIndex(0).stringValue = "DLSS"; up.GetArrayElementAtIndex(1).stringValue = "FSR2";
            d.FindPropertyRelative("DLSSUseOptimalSettings").boolValue = true; d.FindPropertyRelative("FSR2UseOptimalSettings").boolValue = true;
            o.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
        }

        private static void Quality(HDRenderPipelineAsset[] assets)
        {
            var o = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            SerializedProperty list = o.FindProperty("m_QualitySettings");
            while (list.arraySize < 4) list.InsertArrayElementAtIndex(list.arraySize - 1);
            while (list.arraySize > 4) list.DeleteArrayElementAtIndex(list.arraySize - 1);
            for (int i = 0; i < 4; i++)
            {
                SerializedProperty q = list.GetArrayElementAtIndex(i);
                q.FindPropertyRelative("name").stringValue = tiers[i];
                q.FindPropertyRelative("customRenderPipeline").objectReferenceValue = assets[i];
                q.FindPropertyRelative("lodBias").floatValue = new[] { 0.7f, 0.85f, 1f, 2.2f }[i];
                q.FindPropertyRelative("vSyncCount").intValue = 1;
                q.FindPropertyRelative("globalTextureMipmapLimit").intValue = i == 0 ? 1 : 0;
                q.FindPropertyRelative("anisotropicTextures").intValue = 1;
                q.FindPropertyRelative("streamingMipmapsActive").boolValue = true;
                q.FindPropertyRelative("streamingMipmapsMemoryBudget").floatValue = new[] { 700, 1100, 1700, 2300 }[i];
            }
            o.FindProperty("m_CurrentQuality").intValue = 2;
            o.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = assets[2];
            QualitySettings.SetQualityLevel(2, true);
        }

        private static void Player()
        {
            PlayerSettings.companyName = "M.O.N.C.H. Studios";
            PlayerSettings.enableFrameTimingStats = true;
            PlayerSettings.productName = "Overdrive";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12 });
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.runInBackground = true;
            PlayerSettings.gcIncremental = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        }
    }
}
