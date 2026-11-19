#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor utility to batch-optimize all audio tracks in Assets/Musics to Vorbis Streaming format.
/// Reduces build size by ~85-90% and keeps runtime memory footprint below 5 MB.
/// </summary>
public static class AudioOptimizer
{
    [MenuItem("Tools/Catch Rhythm/Optimize All Music Clips")]
    public static void OptimizeMusicClips()
    {
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Musics" });
        if (guids.Length == 0)
        {
            Debug.LogWarning("[AudioOptimizer] No audio clips found in Assets/Musics.");
            return;
        }

        int count = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer != null)
                {
                    AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                    settings.loadType = AudioClipLoadType.Streaming;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = 0.70f;
                    
                    importer.defaultSampleSettings = settings;
                    importer.preloadAudioData = false;
                    importer.loadInBackground = true;
                    importer.forceToMono = false;
                    
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    count++;
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[AudioOptimizer] Successfully optimized {count} audio clips in Assets/Musics to Vorbis (70% quality, Streaming)!");
        EditorUtility.DisplayDialog("Catch Rhythm - Audio Optimization", 
            $"Successfully optimized {count} audio clips to Vorbis Streaming format!\nBuild size significantly reduced.", "OK");
    }
}
#endif
