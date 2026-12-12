using System.Linq;
using UnityEditor;

namespace Shuihu.EditorTools
{
    /// <summary>
    /// WebGL-only texture overrides: the web player is downloaded on every first visit, so textures are
    /// capped and crunch-compressed there (the camera never gets close enough to need 2K–4K maps).
    /// Other platforms keep their full-resolution import settings.
    /// </summary>
    public static class WebTextures
    {
        private const string Root = "Assets/_Shuihu";
        private const string Platform = "WebGL";
        private const int CrunchQuality = 50;
        private static readonly string[] Characters = { "wusong", "linchong", "luzhishen", "likui", "husanniang", "yanqing" };

        public static int Apply()
        {
            int changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                int max = MaxSizeFor(path);
                var current = importer.GetPlatformTextureSettings(Platform);
                if (current.overridden && current.maxTextureSize == max && current.crunchedCompression) continue;
                importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = Platform,
                    overridden = true,
                    maxTextureSize = max,
                    format = TextureImporterFormat.Automatic,
                    textureCompression = TextureImporterCompression.Compressed,
                    crunchedCompression = true,
                    compressionQuality = CrunchQuality,
                });
                importer.SaveAndReimport();
                changed++;
            }
            return changed;
        }

        private static int MaxSizeFor(string path)
        {
            string p = path.ToLowerInvariant();
            if (p.Contains("/resources/stage/") && p.Contains("backdrop")) return 2048;
            if (p.Contains("/resources/branding/icon")) return 256;
            if (p.Contains("/resources/portraits/")) return p.Contains("_full") ? 1024 : 512;
            if (p.Contains("/resources/branding/") || p.Contains("/resources/stage/")) return 1024;
            if (Characters.Any(c => p.Contains("/art/textures/" + c + "/"))) return 1024;
            return 512; // props: drum, weapon rack, boulder, notice board, spear, staff, axe
        }
    }
}
