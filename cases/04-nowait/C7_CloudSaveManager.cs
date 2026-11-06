// NoWait 플랫폼 저장 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: Shorts_Backup/Assets/BigFrames/Module/Cloud/CloudSaveManager.cs
// 읽는 순서: 플랫폼 분기와 인증 이후 저장 호출
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 1-276행
using System;
using System.Text;
using UnityEngine;
using Newtonsoft.Json;
using System.IO;
using System.Threading.Tasks;
#if UNITY_EDITOR
using UnityEditor;
#endif





// Google Play Services
#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using GooglePlayGames.BasicApi.SavedGame;
#endif

// Apple iCloud (Unity-iOS plugin 필요할 수 있음)
#if UNITY_IOS
using UnityEngine.iOS;
#endif

public static class CloudSaveManager
{
    
    private const string SaveFileName = "save.json";

    // -------------------------
    // PUBLIC API
    // -------------------------

    public static void Save(string json)
    {
        Debug.Log($"json length - {json.Length}");
        // string json = JsonConvert.SerializeObject(data, Formatting.Indented);

#if UNITY_ANDROID && !UNITY_EDITOR
        SaveToGooglePlay(json);
#elif UNITY_IOS && !UNITY_EDITOR
        SaveToiCloud(json);
#else
        SaveLocal(json);
#endif
    }

    public static void Load(Action<string> onLoaded)
    {
        Debug.Log("begin");
#if UNITY_ANDROID && !UNITY_EDITOR
        LoadFromGooglePlay(json =>
        {
            onLoaded(json);
        });
#elif UNITY_IOS && !UNITY_EDITOR
        LoadFromiCloud(json =>
        {
            Debug.Log($"Load data length = {json.Length}");
            onLoaded(json);
        });
#else
        string json = LoadLocal();
        onLoaded(json);
#endif
    }

    public static async Task<bool> DeleteData() {
#if UNITY_ANDROID && !UNITY_EDITOR
        return await DeleteFromGooglePlay();
#elif UNITY_IOS && !UNITY_EDITOR    
        DeleteDataFromiCloud();
        return true;
#else
        DeleteLocal();
        return true;
#endif
    }

    // -------------------------
    // GOOGLE PLAY (Android)
    // -------------------------
#if UNITY_ANDROID && !UNITY_EDITOR
    private static async Task SaveToGooglePlay(string json)
    {
        try {
            if(await GooglePlayGamesManager.InitAndLogin() == false) {
                Debug.LogError("fail to login gpgs");
                return;
            }

            var data = Encoding.UTF8.GetBytes(json);

            PlayGamesPlatform.Instance.SavedGame.OpenWithAutomaticConflictResolution(
                SaveFileName,
                DataSource.ReadCacheOrNetwork,
                ConflictResolutionStrategy.UseLongestPlaytime,
                (status, metadata) =>
                {
                    if (status == SavedGameRequestStatus.Success)
                    {
                        var update = new SavedGameMetadataUpdate.Builder().Build();
                        PlayGamesPlatform.Instance.SavedGame.CommitUpdate(
                            metadata,
                            update,
                            data,
                            (st2, md2) => { Debug.Log("Google Play Save OK"); });
                    }
                });
        } catch(Exception e) {
            Debug.Log(e);
        }
    }

    private static async Task LoadFromGooglePlay(Action<string> callback)
    {
        if(await GooglePlayGamesManager.InitAndLogin() == false) {
            Debug.LogError("fail to login gpgs");
            callback("");
            return;
        }

        PlayGamesPlatform.Instance.SavedGame.OpenWithAutomaticConflictResolution(
            SaveFileName,
            DataSource.ReadCacheOrNetwork,
            ConflictResolutionStrategy.UseLongestPlaytime,
            (status, metadata) =>
            {
                if (status == SavedGameRequestStatus.Success)
                {
                    PlayGamesPlatform.Instance.SavedGame.ReadBinaryData(metadata,
                        (st2, bytes) =>
                        {
                            string json = Encoding.UTF8.GetString(bytes);
                            callback(json);
                        });
                } else {
                    Debug.LogError("Fail to load data");
                    callback("");
                }
            });
    }

    
    private static async Task<bool> DeleteFromGooglePlay()
    {
        if(await GooglePlayGamesManager.InitAndLogin() == false) {
            Debug.LogError("fail to login gpgs");
            return false;
        }

        var tcs = new TaskCompletionSource<bool>();

        ISavedGameClient savedGame = PlayGamesPlatform.Instance.SavedGame;

        savedGame.OpenWithAutomaticConflictResolution(
            SaveFileName,
            DataSource.ReadCacheOrNetwork,
            ConflictResolutionStrategy.UseLongestPlaytime,
            (status, game) =>
            {
                if (status != SavedGameRequestStatus.Success)
                {
                    Debug.LogError("[GPGS] Delete open failed");
                    // callback?.Invoke(false);
                    tcs.SetResult(false);
                    return;
                }

                savedGame.Delete(game);
                Debug.Log("[GPGS] Delete result = " + true);
                // callback?.Invoke(true);
                tcs.SetResult(true);
            });

        await tcs.Task;

        return tcs.Task.Result;
    }
#endif

    // -------------------------
    // APPLE iCloud (iOS)
    // -------------------------
#if UNITY_IOS && !UNITY_EDITOR
    private static void SaveToiCloud(string json)
    {
        var bytes = Encoding.UTF8.GetBytes(json);
        File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath, SaveFileName), bytes);

        // iCloud 저장 (Unity iCloud plugin 필요)
        iOSNativePlugin.SetiCloudData(SaveFileName, json);
        iOSNativePlugin.ForceSynciCloudData();
        Debug.Log("iCloud Save OK");
    }

    private static void LoadFromiCloud(Action<string> callback)
    {
        string json = iOSNativePlugin.GetiCloudData(SaveFileName);
        callback(json);
    }

    private static void DeleteDataFromiCloud()
    {
        iOSNativePlugin.DeleteiCloudData();
    }
#endif


#if UNITY_EDITOR
    // -------------------------
    // LOCAL STORAGE (PC / Editor / Fallback)
    // -------------------------
    
    private static string GetLocalPath()
    {
        // 각 OS별로 안전한 쓰기 권한이 있는 경로를 반환합니다.
        return Path.Combine(Application.persistentDataPath, SaveFileName);
    }

    private static void SaveLocal(string json)
    {
        try
        {
            string path = GetLocalPath();
            File.WriteAllText(path, json, Encoding.UTF8);
            dcUtil.Log($"Local Save Success: {path}");
            dcUtil.Log(json);
        }
        catch (Exception e)
        {
            dcUtil.LogError($"Local Save Failed: {e.Message}");
        }
    }

    private static string LoadLocal()
    {
        try
        {
            string path = GetLocalPath();
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                dcUtil.Log("Local Load Success");
                return json;
            }
            else
            {
                dcUtil.Log("Local Save File not found.");
                return string.Empty;
            }
        }
        catch (Exception e)
        {
            dcUtil.LogError($"Local Load Failed: {e.Message}");
            return string.Empty;
        }
    }


    [MenuItem("FinalFlow/LocalCloud/Delete Local Data")]
    private static void DeleteLocal()
    {
        string path = GetLocalPath();
        if (File.Exists(path))
        {
            File.Delete(path);
            dcUtil.Log("Local Save File Deleted");
        }

        PlayerPrefs.DeleteAll();
    }
#endif
}
