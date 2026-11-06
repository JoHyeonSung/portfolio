// NoWait 빌드 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: Shorts_Backup/Assets/Shorts/Scripts/Editor/GameListAddressableBuildProcessor.cs
// 읽는 순서: 원본 백업 → 참조 제거 → 빌드 후 복원
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 1-191행
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using Shorts;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// 어드레서블 빌드 메뉴를 대체하여, 빌드 전후에 RenderTexture 참조를 제거/복원합니다.
/// 기존 "New Build" 메뉴를 상속받아 OnPrebuild / OnPostbuild 를 활용합니다.
/// 복원 시에는 원본 파일을 그대로 덮어씌워 git diff가 남지 않도록 합니다.
/// </summary>
public class GameListAddressableBuildMenu : AddressablesBuildMenuNewBuild
{
    /// <summary>
    /// 백업된 프리팹 파일 경로 (원본 경로 -> 백업 경로)
    /// </summary>
    private static Dictionary<string, string> s_BackupFiles = new Dictionary<string, string>();

    private static string BackupFolder => Path.Combine(Path.GetTempPath(), "AddressableBuildBackup");

    public override bool OnPrebuild(AddressablesDataBuilderInput input)
    {
        RemoveRenderTexturesForBuild();
        Debug.LogWarning("============== [GameListBuildProcessor] OnPrebuild COMPLETED ==============");
        return base.OnPrebuild(input);
    }

    public override bool OnPostbuild(AddressablesDataBuilderInput input, AddressablesPlayerBuildResult result)
    {
        RestoreOriginalPrefabs();
        Debug.LogWarning("============== [GameListBuildProcessor] OnPostbuild COMPLETED ==============");
        return base.OnPostbuild(input, result);
    }

    private static string GetHierarchyPath(Transform target, Transform root)
    {
        if (target == root) return "";
        string path = target.name;
        Transform current = target;
        while (current.parent != null && current.parent != root)
        {
            current = current.parent;
            path = current.name + "/" + path;
        }
        return path;
    }

    private static void RemoveRenderTexturesForBuild()
    {
        s_BackupFiles.Clear();

        // 백업 폴더 준비
        if (Directory.Exists(BackupFolder))
            Directory.Delete(BackupFolder, true);
        Directory.CreateDirectory(BackupFolder);

        string assetPath = "Assets/Res/Property/ShortsGameList.asset";
        GameList gameList = AssetDatabase.LoadAssetAtPath<GameList>(assetPath);

        if (gameList == null || gameList.list == null)
        {
            Debug.LogWarning("[GameListBuildProcessor] ShortsGameList.asset not found or has no entries.");
            return;
        }

        Debug.Log($"[GameListBuildProcessor] Found {gameList.list.Count} games in ShortsGameList. Processing RenderTextures before Addressable Build...");

        HashSet<string> processedPrefabs = new HashSet<string>();
        int removedCount = 0;

        foreach (var gameProp in gameList.list)
        {
            if (gameProp == null || gameProp.prefabRef == null || string.IsNullOrEmpty(gameProp.prefabRef.AssetGUID))
                continue;

            string prefabPath = AssetDatabase.GUIDToAssetPath(gameProp.prefabRef.AssetGUID);
            if (string.IsNullOrEmpty(prefabPath) || processedPrefabs.Contains(prefabPath))
                continue;

            processedPrefabs.Add(prefabPath);

            // 1단계: LoadAssetAtPath 호출 전에 먼저 원본 파일 백업
            // (LoadAssetAtPath가 Unity 재직렬화를 트리거할 수 있으므로 반드시 먼저 백업)
            string fullPrefabPath = Path.GetFullPath(prefabPath);
            string backupPath = Path.Combine(BackupFolder, prefabPath.Replace("/", "_"));
            File.Copy(fullPrefabPath, backupPath, true);

            // 2단계: 프리팹 로드하여 GameBase의 renderTextureCamera/Image 확인
            GameObject prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefabAsset == null)
            {
                // 로드 실패 시 백업 정리
                if (File.Exists(backupPath)) File.Delete(backupPath);
                continue;
            }

            // GameBase 컴포넌트에서 renderTextureCamera/Image 참조 확인
            var gameBase = prefabAsset.GetComponent<GameBase>();
            bool hasRenderTexture = false;
            if (gameBase != null)
            {
                if (gameBase.renderTextureCamera != null && gameBase.renderTextureCamera.targetTexture != null)
                    hasRenderTexture = true;
                if (gameBase.renderTextureImage != null && gameBase.renderTextureImage.texture != null && gameBase.renderTextureImage.texture is RenderTexture)
                    hasRenderTexture = true;
            }

            // RenderTexture가 없으면 백업으로 즉시 원본 복원 후 건너뜀
            if (!hasRenderTexture)
            {
                File.Copy(backupPath, fullPrefabPath, true);
                File.Delete(backupPath);
                continue;
            }

            // 3단계: RenderTexture가 있는 프리팹만 백업 목록에 등록
            s_BackupFiles[fullPrefabPath] = backupPath;

            // 4단계: PrefabUtility로 GameBase의 renderTextureCamera/Image에서 RenderTexture 참조 제거
            using (var editingScope = new PrefabUtility.EditPrefabContentsScope(prefabPath))
            {
                var prefabRoot = editingScope.prefabContentsRoot;
                var editGameBase = prefabRoot.GetComponent<GameBase>();

                if (editGameBase != null)
                {
                    // renderTextureCamera 처리
                    if (editGameBase.renderTextureCamera != null && editGameBase.renderTextureCamera.targetTexture != null)
                    {
                        Debug.Log($"[GameListBuildProcessor] Removing renderTextureCamera.targetTexture in {prefabPath}");
                        editGameBase.renderTextureCamera.targetTexture = null;
                        removedCount++;
                    }

                    // renderTextureImage 처리
                    if (editGameBase.renderTextureImage != null && editGameBase.renderTextureImage.texture != null && editGameBase.renderTextureImage.texture is RenderTexture)
                    {
                        Debug.Log($"[GameListBuildProcessor] Removing renderTextureImage.texture in {prefabPath}");
                        editGameBase.renderTextureImage.texture = null;
                        removedCount++;
                    }
                }
            }
        }

        if (removedCount > 0)
            Debug.Log($"[GameListBuildProcessor] Successfully removed {removedCount} RenderTexture references from {s_BackupFiles.Count} prefabs.");
        else
            Debug.Log("[GameListBuildProcessor] No RenderTexture references found to remove.");
    }

    private static void RestoreOriginalPrefabs()
    {
        if (s_BackupFiles.Count == 0)
            return;

        Debug.Log($"[GameListBuildProcessor] Restoring {s_BackupFiles.Count} original prefab files...");

        foreach (var kvp in s_BackupFiles)
        {
            string originalPath = kvp.Key;
            string backupPath = kvp.Value;

            if (File.Exists(backupPath))
            {
                // 원본 파일을 백업으로 덮어씌움 (byte-for-byte 완벽 복원)
                File.Copy(backupPath, originalPath, true);
                File.Delete(backupPath);
                Debug.Log($"[GameListBuildProcessor] Restored: {originalPath}");
            }
            else
            {
                Debug.LogWarning($"[GameListBuildProcessor] Backup not found: {backupPath}");
            }
        }

        s_BackupFiles.Clear();

        // 백업 폴더 정리
        if (Directory.Exists(BackupFolder))
            Directory.Delete(BackupFolder, true);

        // Unity에 파일이 변경되었음을 알림
        AssetDatabase.Refresh();

        Debug.Log("[GameListBuildProcessor] Prefab restore complete. No git changes left.");
    }
}
