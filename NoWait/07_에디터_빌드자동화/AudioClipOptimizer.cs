using UnityEngine;
using UnityEditor;
using System.Linq;

public class AudioClipOptimizer : EditorWindow
{
    [MenuItem("Tools/Audio/Optimize AudioClip Loading Settings")]
    public static void ShowWindow()
    {
        GetWindow<AudioClipOptimizer>("Audio Optimizer");
    }

    private void OnGUI()
    {
        GUILayout.Label("AudioClip Cold Start Optimizer", EditorStyles.boldLabel);
        GUILayout.Label("Changes loadInBackground and PreloadAudioData\nbased on file length.");
        
        if (GUILayout.Button("Optimize All Audio Clips in Project"))
        {
            OptimizeAllAudioClips();
        }
    }

    private static void OptimizeAllAudioClips()
    {
        string[] guids = AssetDatabase.FindAssets("t:AudioClip");
        int count = 0;
        int total = guids.Length;

        try
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                
                // Exclude packages
                if (path.StartsWith("Packages/")) continue;

                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer != null)
                {
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip == null) continue;

                    bool changed = false;

                    // Enable Load In Background for all
                    if (!importer.loadInBackground)
                    {
                        importer.loadInBackground = true;
                        changed = true;
                    }

                    // Get Default Sample Settings
                    AudioImporterSampleSettings defaultSettings = importer.defaultSampleSettings;

                    // Logic based on length
                    // Short sounds (SFX): DecompressOnLoad, Preload
                    // Medium sounds: CompressedInMemory, LoadInBackground
                    // Long sounds (BGM): Streaming, LoadInBackground
                    
                    if (clip.length > 5.0f) // Long clip (e.g., BGM or long ambient loop)
                    {
                        if (defaultSettings.preloadAudioData)
                        {
                            defaultSettings.preloadAudioData = false; // Don't block main thread
                            changed = true;
                        }

                        if (defaultSettings.loadType != AudioClipLoadType.Streaming)
                        {
                            defaultSettings.loadType = AudioClipLoadType.Streaming;
                            changed = true;
                        }
                    }
                    else if (clip.length > 1.0f) // Medium clip
                    {
                        if (defaultSettings.loadType != AudioClipLoadType.CompressedInMemory)
                        {
                            defaultSettings.loadType = AudioClipLoadType.CompressedInMemory;
                            changed = true;
                        }
                    }
                    else // Short clip
                    {
                        if (defaultSettings.loadType != AudioClipLoadType.DecompressOnLoad)
                        {
                            defaultSettings.loadType = AudioClipLoadType.DecompressOnLoad;
                            changed = true;
                        }
                        
                        // It's okay to preload short sounds, but since we have `loadInBackground = true`, 
                        // it won't block the main thread as badly. Still, for extreme optimization, 
                        // we leave preloadAudioData as is (usually true for short SFX).
                    }

                    if (changed)
                    {
                        importer.defaultSampleSettings = defaultSettings;
                        EditorUtility.SetDirty(importer);
                        importer.SaveAndReimport();
                        count++;
                    }
                }

                EditorUtility.DisplayProgressBar("Optimizing Audio", $"Processing {path}", (float)count / total);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log($"Optimized {count} AudioClips for Cold Start.");
    }
}
