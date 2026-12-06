using UnityEditor;
using UnityEngine;

namespace Prismbloom.EditorTools
{
    /// <summary>
    /// Forces point filtering, no compression and no mipmaps on every generated art PNG,
    /// so a clean checkout imports crisp pixel art without manual texture settings.
    /// </summary>
    public sealed class TextureImportSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/Art/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
        }
    }
}
