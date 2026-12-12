using UnityEditor;
using UnityEngine;

namespace Shuihu.EditorTools
{
    /// <summary>
    /// Select-screen art (Resources/Portraits, baked by <see cref="PortraitBaker"/>) is drawn flat by
    /// the menus: keep the exact baked size, no mipmaps, clamped edges, alpha as transparency.
    /// </summary>
    public sealed class PortraitImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Portraits/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
