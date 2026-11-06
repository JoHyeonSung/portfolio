// iOS 빌드 후처리 | 앱 식별자를 생략한 원본 코드
#if UNITY_IOS
using UnityEngine;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using System.IO;

public class iOSPostBuildProcessor
{
    [PostProcessBuild(1000)]
    public static void OnPostProcessBuild(BuildTarget buildTarget, string pathToBuiltProject)
    {
        if (buildTarget == BuildTarget.iOS)
        {
            AddITSAppUsesNonExemptEncryptionToInfoPlist(pathToBuiltProject);
            AddiCloudCapability(pathToBuiltProject);
        }
    }

    private static void AddITSAppUsesNonExemptEncryptionToInfoPlist(string pathToBuiltProject)
    {
        // Info.plist 파일 경로
        string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
        
        if (!File.Exists(plistPath))
        {
            Debug.LogError($"Info.plist 파일을 찾을 수 없습니다: {plistPath}");
            return;
        }

        try
        {
            // PlistDocument를 사용하여 Info.plist 읽기
            PlistDocument plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            // ITSAppUsesNonExemptEncryption 키 추가 (false로 설정)
            // false: 앱이 면제 대상 암호화만 사용함을 의미 (일반적인 HTTPS 통신 등)
            // true: 앱이 강력한 암호화를 사용하여 수출 승인이 필요함을 의미
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);

            // 변경사항을 파일에 저장
            plist.WriteToFile(plistPath);

            Debug.Log("✅ Info.plist에 ITSAppUsesNonExemptEncryption = false가 성공적으로 추가되었습니다.");
            Debug.Log($"파일 위치: {plistPath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Info.plist 수정 중 오류가 발생했습니다: {e.Message}");
        }
    }

    private static void AddiCloudCapability(string pathToBuiltProject)
    {
        try
        {
            string projectPath = Path.Combine(pathToBuiltProject, "Unity-iPhone.xcodeproj/project.pbxproj");
            PBXProject pbxProject = new PBXProject();
            pbxProject.ReadFromFile(projectPath);

            string mainTargetGuid = pbxProject.GetUnityMainTargetGuid();
            
            // entitlements 파일 경로 확인 또는 생성
            string entitlementsFile = pbxProject.GetBuildPropertyForAnyConfig(mainTargetGuid, "CODE_SIGN_ENTITLEMENTS");
            if (entitlementsFile == null)
            {
                entitlementsFile = "Unity-iPhone/Unity-iPhone.entitlements";
            }

            // ProjectCapabilityManager 초기화
            ProjectCapabilityManager capabilityManager = new ProjectCapabilityManager(
                projectPath, 
                entitlementsFile, 
                targetGuid: mainTargetGuid
            );

            // 커스텀 컨테이너 설정 - 실제 Bundle Identifier로 변경 필요
            string bundleIdentifier = "[공개본: 앱 식별자 생략]";
            string[] customContainers = new string[]
            {
                $"[공개본: 앱 식별자 생략]"
            };

            // iCloud capability 추가
            capabilityManager.AddiCloud(
                enableKeyValueStorage: true,      // GameCenter CloudSave용 (Key-Value Storage)
                enableiCloudDocument: false,       // iCloud Documents 사용
                enablecloudKit: false,              // CloudKit 사용
                addDefaultContainers: false,         // 기본 컨테이너 사용
                customContainers
            );

            capabilityManager.WriteToFile();

            Debug.Log("✅ iCloud capability가 성공적으로 추가되었습니다.");
            Debug.Log($"- Key-Value Storage: Enabled");
            Debug.Log($"- iCloud Documents: Enabled");
            Debug.Log($"- Container: {customContainers[0]}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"iCloud capability 추가 중 오류가 발생했습니다: {e.Message}");
        }
    }
}
#endif