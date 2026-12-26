using System.IO;
using UnityEditor;
using UnityEngine;

namespace Overdrive.EditorTools
{
    /// <summary>Import rules by file name: _BC colour, _N normal, _M mask, _E emission, _H height. Models carry no materials.</summary>
    public sealed class ArtImport : AssetPostprocessor
    {
        private bool Ours => assetPath.StartsWith("Assets/Art/");

        private void OnPreprocessTexture()
        {
            if (!Ours) return;
            var t = (TextureImporter)assetImporter;
            string n = Path.GetFileNameWithoutExtension(assetPath);
            if (assetPath.EndsWith(".hdr"))
            {
                t.textureShape = TextureImporterShape.TextureCube; t.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap; t.sRGBTexture = false; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear;
                TextureImporterPlatformSettings h = t.GetPlatformTextureSettings("Standalone"); h.overridden = true; h.maxTextureSize = 4096; h.format = TextureImporterFormat.BC6H; t.SetPlatformTextureSettings(h); return;
            }
            bool normal = n.EndsWith("_N"), mask = n.EndsWith("_M") || n.EndsWith("_H"), colour = !normal && !mask;
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = colour;
            t.mipmapEnabled = true;
            t.streamingMipmaps = assetPath.Contains("/Models/"); // everything else is not mapped by mesh UVs
            t.anisoLevel = n.StartsWith("Asphalt") ? 12 : 4;
            t.wrapMode = TextureWrapMode.Repeat;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            bool hero = n.StartsWith("Asphalt025C") || n.StartsWith("Interiors"), prop = assetPath.Contains("/Models/");
            TextureImporterPlatformSettings p = t.GetPlatformTextureSettings("Standalone");
            p.overridden = true;
            p.maxTextureSize = hero ? 4096 : prop ? 1024 : n.EndsWith("_H") ? 512 : n.EndsWith("_M") ? 1024 : 2048;
            p.format = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7;
            t.SetPlatformTextureSettings(p);
        }

        private void OnPreprocessModel()
        {
            if (!Ours) return;
            var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            m.importAnimation = false;
            m.importCameras = m.importLights = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
            m.isReadable = assetPath.Contains("/Cars/");
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.animationType = ModelImporterAnimationType.None;
            m.generateSecondaryUV = false; // BakeProxy makes its own
        }

        // Only names are needed; the builders assign the real materials.
        private void OnPreprocessMaterialDescription(UnityEditor.AssetImporters.MaterialDescription d, Material m, AnimationClip[] c) { }
    }
}
