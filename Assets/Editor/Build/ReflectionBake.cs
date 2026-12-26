using System.Linq;
using Overdrive.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Overdrive.EditorTools
{
    /// <summary>Renders each probe of the open scene into a compressed cubemap. A few per call, so nothing times out.</summary>
    public static class ReflectionBake
    {
        public static string Run(int from = 0, int count = 100, int size = 256)
        {
            var info = Object.FindAnyObjectByType<TrackInfo>(); info.Apply(); string dir = $"{Mats.Root}/{info.id}/Probes"; Mats.Folder(dir);
            HDAdditionalReflectionData[] all = Object.FindObjectsByType<HDAdditionalReflectionData>().OrderBy(p => p.transform.GetSiblingIndex()).ToArray(); int n = 0;
            RenderTexture rt = HDRenderUtilities.CreateReflectionProbeRenderTarget(size, UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat);
            for (int i = from; i < all.Length && i < from + count; i++, n++)
            {
                HDAdditionalReflectionData p = all[i]; ProbeSettings s = p.settings; s.mode = ProbeSettings.Mode.Custom; s.cameraSettings.customRenderingSettings = true;
                s.cameraSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.Volumetrics] = true; s.cameraSettings.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.Volumetrics, false);
                HDRenderUtilities.Render(s, ProbeCapturePositionSettings.ComputeFrom(p, null), rt);
                var c = new Cubemap(size, TextureFormat.RGBAHalf, true) { name = $"Probe_{i}" };
                for (int f = 0; f < 6; f++)
                {
                    AsyncGPUReadbackRequest q = AsyncGPUReadback.Request(rt, 0, 0, size, 0, size, f, 1, TextureFormat.RGBAHalf); q.WaitForCompletion(); c.SetPixelData(q.GetData<byte>(), 0, (CubemapFace)f);
                }
                c.Apply(true); EditorUtility.CompressCubemapTexture(c, TextureFormat.BC6H, TextureCompressionQuality.Normal);
                string path = $"{dir}/Probe_{i}.asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(c, path); p.SetTexture(ProbeSettings.Mode.Custom, c); EditorUtility.SetDirty(p);
            }
            Object.DestroyImmediate(rt); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(info.gameObject.scene); EditorSceneManager.SaveScene(info.gameObject.scene); return $"{n} of {all.Length} probes";
        }
    }
}
