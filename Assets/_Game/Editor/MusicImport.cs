using UnityEditor;
using UnityEngine;

namespace Cafe.EditorTools
{
    /// <summary>Plays songs from disk. Unpacked in memory (Unity's default) each takes about 30 MB, and there are three per city.</summary>
    public sealed class MusicImport : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.Contains("Resources/Audio/Music/")) return;
            AudioImporter importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
        }
    }
}
