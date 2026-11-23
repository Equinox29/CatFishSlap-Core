using UnityEditor;

namespace CatFishSlap.Editor
{
    // PVFX Foundry sheets are sliced at runtime from their manifests, so keep them uncompressed,
    // unmipped and edge-clamped. This only touches Assets/Resources/VisualEffects/PVFX.
    public sealed class PvfxTextureImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/Resources/VisualEffects/PVFX/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = UnityEngine.FilterMode.Bilinear;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
        }
    }
}
