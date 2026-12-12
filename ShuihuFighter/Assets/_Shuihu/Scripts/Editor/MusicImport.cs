using UnityEditor;
using UnityEngine;

namespace Shuihu.EditorTools
{
    /// <summary>
    /// Music (Resources/Music): kept compressed in memory and decoded while playing (about 1 MB a
    /// track), loaded in the background so starting a track never stalls a frame. This is the load
    /// type Unity's WebGL docs recommend for background music (the web build re-encodes to AAC on its
    /// own and accepts no audio overrides), and on iOS it also plays in Silent Mode like the effects.
    /// </summary>
    public sealed class MusicImport : AssetPostprocessor
    {
        private const float Quality = 0.6f;

        private void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Music/")) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = false;
            importer.loadInBackground = true;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = Quality;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
        }
    }
}
