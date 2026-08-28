// 파일명: BuildVersionProcessor.cs (반드시 Editor 폴더에 위치해야 함)
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

public class BuildVersionProcessor : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        string version = PlayerSettings.bundleVersion;
        string build = "";

        #if UNITY_ANDROID
        build = PlayerSettings.Android.bundleVersionCode.ToString();
        #elif UNITY_IOS
        build = PlayerSettings.iOS.buildNumber;
        #endif

        string fullVersion = $"{version} ({build})";
        
        // Resources 폴더에 버전 정보를 텍스트로 저장
        string path = "Assets/Resources/version.txt";
        File.WriteAllText(path, fullVersion);
        AssetDatabase.Refresh();
    }
}
#endif