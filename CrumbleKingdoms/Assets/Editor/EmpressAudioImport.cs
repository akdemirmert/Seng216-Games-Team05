using UnityEditor;
using UnityEngine;

// Her theme is two and a half minutes of music: kept compressed in memory instead of unpacked on load.
public class EmpressAudioImport : AssetPostprocessor {
    void OnPreprocessAudio() {
        if (!assetPath.Contains("/Resources/Empress/")) return;
        AudioImporter a = (AudioImporter)assetImporter;
        AudioImporterSampleSettings s = a.defaultSampleSettings;
        s.loadType = AudioClipLoadType.CompressedInMemory;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = 0.7f;
        s.preloadAudioData = true;
        a.defaultSampleSettings = s;
        a.loadInBackground = true;
    }
}
