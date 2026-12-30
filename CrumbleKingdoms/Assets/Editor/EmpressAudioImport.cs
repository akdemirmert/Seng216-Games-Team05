using UnityEditor;
using UnityEngine;

// The songs of the Empress, the Musician, the Devourer, the Twins, the Professor and the Lovers are minutes of music: kept compressed in memory instead of unpacked on load.
public class EmpressAudioImport : AssetPostprocessor {
    void OnPreprocessAudio() {
        if (!assetPath.Contains("/Resources/Empress/") && !assetPath.Contains("/Resources/Musician/") && !assetPath.Contains("/Resources/Devourer/") && !assetPath.Contains("/Resources/Twins/") && !assetPath.Contains("/Resources/Professor/") && !assetPath.Contains("/Resources/Lovers/")) return;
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
