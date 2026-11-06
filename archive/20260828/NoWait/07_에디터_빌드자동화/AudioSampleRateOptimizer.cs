using UnityEngine;
using UnityEditor;
using System.IO;

public class AudioSampleRateOptimizer : EditorWindow
{
    private DefaultAsset targetFolder;
    private AudioSampleRateSetting sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
    private uint customSampleRate = 44100;

    // 이미지의 드롭다운 리스트와 동일한 옵션 구성
    private readonly string[] sampleRateLabels = { 
        "8,000 Hz", "11,025 Hz", "22,050 Hz", "44,100 Hz", "48,000 Hz", "96,000 Hz", "192,000 Hz" 
    };
    private readonly int[] sampleRateValues = { 
        8000, 11025, 22050, 44100, 48000, 96000, 192000 
    };

    [MenuItem("Tools/Audio/Batch Sample Rate Optimizer")]
    public static void ShowWindow()
    {
        GetWindow<AudioSampleRateOptimizer>("Audio Rate Optimizer");
    }

    private void OnGUI()
    {
        GUILayout.Label("Batch Audio Sample Rate Optimizer", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // 1. 폴더 설정
        targetFolder = (DefaultAsset)EditorGUILayout.ObjectField("Target Folder", targetFolder, typeof(DefaultAsset), false);
        
        if (targetFolder != null)
        {
            string path = AssetDatabase.GetAssetPath(targetFolder);
            if (!Directory.Exists(path))
            {
                EditorGUILayout.HelpBox("폴더 에셋을 선택해 주세요.", MessageType.Warning);
                targetFolder = null;
            }
        }

        EditorGUILayout.Space();

        // 2. 설정 모드 선택
        sampleRateSetting = (AudioSampleRateSetting)EditorGUILayout.EnumPopup("Sample Rate Setting", sampleRateSetting);

        // 3. 샘플레이트 드롭다운 선택 (이미지 옵션 반영)
        GUI.enabled = (sampleRateSetting == AudioSampleRateSetting.OverrideSampleRate);
        customSampleRate = (uint)EditorGUILayout.IntPopup("Sample Rate", (int)customSampleRate, sampleRateLabels, sampleRateValues);
        GUI.enabled = true;

        EditorGUILayout.Space();

        // 4. 실행 버튼
        if (GUILayout.Button("Apply to All Audio in Folder", GUILayout.Height(30)))
        {
            if (targetFolder == null)
            {
                EditorUtility.DisplayDialog("Error", "대상 폴더를 지정해 주세요.", "OK");
                return;
            }
            ApplySettings();
        }
    }

    private void ApplySettings()
    {
        string folderPath = AssetDatabase.GetAssetPath(targetFolder);
        string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { folderPath });
        
        int count = 0;
        float total = guids.Length;

        try
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;

                if (importer != null)
                {
                    AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                    bool changed = false;

                    if (settings.sampleRateSetting != sampleRateSetting)
                    {
                        settings.sampleRateSetting = sampleRateSetting;
                        changed = true;
                    }

                    if (sampleRateSetting == AudioSampleRateSetting.OverrideSampleRate && settings.sampleRateOverride != customSampleRate)
                    {
                        settings.sampleRateOverride = customSampleRate;
                        changed = true;
                    }

                    if (changed)
                    {
                        importer.defaultSampleSettings = settings;
                        EditorUtility.SetDirty(importer);
                        importer.SaveAndReimport();
                        count++;
                    }
                }
                EditorUtility.DisplayProgressBar("Optimizing Audio", $"Processing: {Path.GetFileName(path)}", count / total);
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log($"<b>Success!</b> {count}개의 파일이 {customSampleRate}Hz로 재설정되었습니다.");
    }
}