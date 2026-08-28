using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.AddressableAssets;
using System.Threading.Tasks;
using Spine;
using Spine.Unity;
using UnityEngine.Localization.Tables;
using UnityEngine.Localization;





#if UNITY_EDITOR
using UnityEditor;
using System.Linq;
#endif

namespace Shorts
{
    [CreateAssetMenu(menuName = "FinalFlow/Base/Property/GameBaseProperty")]
    public class GameBaseProperty : ScriptableObject
    {
        [Header("게임 정보")]
        public bool isAvailable = false;
        public Sprite icon;
        public GameType type;
        public GamePlayType gamePlayType = GamePlayType.Stage;
        public GameGenreType1 genre1 = GameGenreType1.NA;
        public GameGenreType2 genre2 = GameGenreType2.NA;
        public GameGenreType3 genre3 = GameGenreType3.NA;
        public GameGenderType gender = GameGenderType.NA;
        public CommonUIType uiType = CommonUIType.Dark3D;
        public const int dailyRewardMaxCount = 3;
        public int earlyStageProtectCount = 3;

        public bool bNeedContinueButton = false;
        public bool bUseMultiTouch = false;
        public bool bSkipGameStartOnChannel = false;
        public float skipGameStartOnChannelDelay = 1f;

        [Header("어드레서블 참조")]
        public AssetReferenceGameObject prefabRef;
        public LocalizedStringTable localizationTableRef;
        public List<AssetReference> stageRefList;
        // public List<AssetRef> resourceRefList;
        public AssetReference featuredBannerRef;
        public Color featuredBannerDescColor = Color.white;


        [Header("카메라 설정")]
        public bool bUseCameraSize = false;
        public float horizontalFOVValue = 30f;
        public float orthographicSize = 10f;

        public bool bUseShadowDistance = false;
        public float maxShadowDistance = 30f;

        [Header("UI 설정")]
        public NoAdsPositionType noAdsPosition = NoAdsPositionType.Down;
        public HowToPositionType howToPositionType = HowToPositionType.Off;


        [Header("스테이지 정보")]
        public int stageCount;

        public int stageClearReward = 0;
        public int easyStageCount = 0;
        public int protectAds = 0;


        private int lastStageId
        {
            get => PlayerPrefs.GetInt($"LastStageId{(int)type}", 1);
            set => PlayerPrefs.SetInt($"LastStageId{(int)type}", value);
        }
        public int LastStageId => lastStageId;
        public void UpdateLastStage(int maxStage, int stageId)
        {
            if (lastStageId > stageId) return;
            if(maxStage >= stageId) {
                lastStageId++;
                CurrentStagePlayCount = 0;
                CurrentStageConsecutiveFailCount = 0;
            }

            // LastStageId 업데이트 후 동기화
            GameInfo.Instance.SyncChannelGameSaveData(type, this);
        }

        private int bestScore
        {
            get => PlayerPrefs.GetInt($"BestScore{(int)type}", 0);
            set => PlayerPrefs.SetInt($"BestScore{(int)type}", value);
        }
        public int BestScore => bestScore;

        public void UpdateBestScore(int score)
        {
            if (score > bestScore)
                bestScore = score;

            // BestScore 업데이트 후 동기화
            GameInfo.Instance.SyncChannelGameSaveData(type, this);
        }

        public void SetStageStar(int stage, int star)
        {
            PlayerPrefs.SetInt($"StageStar{(int)type}_{stage}", star);

            // StageStar 업데이트 후 동기화
            GameInfo.Instance.SyncChannelGameSaveData(type, this);
        }
        public int GetStageStar(int stage) {
            return PlayerPrefs.GetInt($"StageStar{(int)type}_{stage}", 0);
        }
        public int CurrentStagePlayCount
        {
            get => PlayerPrefs.GetInt($"CurrentStagePlayCount_{(int)type}", 0);
            set => PlayerPrefs.SetInt($"CurrentStagePlayCount_{(int)type}", value);
        }
        public int CurrentStageConsecutiveFailCount
        {
            get => PlayerPrefs.GetInt($"CurrentStageConsecutiveFailCount_{(int)type}", 0);
            set => PlayerPrefs.SetInt($"CurrentStageConsecutiveFailCount_{(int)type}", value);
        }
        public int PlayCount => GameInfo.Instance?.GetGamePlayPoint(type) ?? 0;
        public int LastStagePlayCount
        {
            get => PlayerPrefs.GetInt($"LastStagePlayCount_{(int)type}", 0);
            set => PlayerPrefs.SetInt($"LastStagePlayCount_{(int)type}", value);
        }
        public bool IsShowHowTo
        {
            get => PlayerPrefs.GetInt($"IsShowHowTo{(int)type}", 0) == 1;
            set => PlayerPrefs.SetInt($"IsShowHowTo{(int)type}", value == true ? 1 : 0);
        }
        public bool IsPlayed
        {
            get => PlayerPrefs.GetInt($"PlayedGame{(int)type}", 0) == 1;
            set => PlayerPrefs.SetInt($"PlayedGame{(int)type}", value == true ? 1 : 0);
        }
        public bool IsLiked
        {
            get => PlayerPrefs.GetInt($"Like{(int)type}", 0) == 1;
            set => PlayerPrefs.SetInt($"Like{(int)type}", value == true ? 1 : 0);
        }
        public bool IsStared
        {
            get => PlayerPrefs.GetInt($"Star{(int)type}", 0) == 1;
            set => PlayerPrefs.SetInt($"Star{(int)type}", value == true ? 1 : 0);
        }
        public int DailyRewardCount
        {
            get => PlayerPrefs.GetInt($"DailyRewardCount_{(int)type}", 0);
            set => PlayerPrefs.SetInt($"DailyRewardCount_{(int)type}", value);
        }
        public System.DayOfWeek LastDailyRewardDay
        {
            get => (System.DayOfWeek)PlayerPrefs.GetInt($"LastDailyRewardDay_{(int)type}", 0);
            set => PlayerPrefs.SetInt($"LastDailyRewardDay_{(int)type}", (int)value);
        }

        public bool IsChannelNeedMore
        {
            get=> PlayerPrefs.GetInt($"IsChannelNeedMore{(int)type}", 0) == 1;
            set => PlayerPrefs.SetInt($"IsChannelNeedMore{(int)type}", value == true ? 1 : 0);
        }

        public bool IsChannelInteresting
        {
            get=> PlayerPrefs.GetInt($"IsChannelInteresting{(int)type}", 0) == 1;
            set => PlayerPrefs.SetInt($"IsChannelInteresting{(int)type}", value == true ? 1 : 0);
        }

        public bool IsChannelAddUpdate
        {
            get=> PlayerPrefs.GetInt($"IsChannelAddUpdate{(int) type}", 0) == 1;
            set=> PlayerPrefs.SetInt($"IsChannelAddUpdate{(int)type}", value == true ? 1 : 0);
        }

#region Method
        public bool IsStage() => gamePlayType == GamePlayType.Stage || gamePlayType == GamePlayType.StageStar;

        public bool CanGetReward()
        {
            if (LastDailyRewardDay != dcUtil.GetDayOfWeek())
            {
                return true;
            }
            else
            {
                if (DailyRewardCount >= dailyRewardMaxCount)
                {
                    return false;
                }
                else
                {
                    return true;
                }
            }
        }

        public void UpdateDailyRewardCount()
        {
            if (LastDailyRewardDay != dcUtil.GetDayOfWeek())
            {
                DailyRewardCount = 0;
            }
            if (IsStage() == false)
            {
                DailyRewardCount++;
            }
            LastDailyRewardDay = dcUtil.GetDayOfWeek();

            // DailyRewardCount 업데이트 후 동기화
            GameInfo.Instance.SyncChannelGameSaveData(type, this);
        }

        public string GetGameName()
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString("GameName", $"GAME_NAME_{(int)type:D3}");
        }

        public string GetGameDesc()
        {
            return LocalizationSettings.StringDatabase.GetLocalizedString("GameDesc", $"GAME_DSC_{(int)type:D3}");
        }

        public string GetLeaderboardId()
        {
            switch (type)
            {
                case GameType.BlockBlastClassic:
                    return "CgkI25Xbyq0IEAIQAQ";
                case GameType.AppleGame:
                    return "CgkI25Xbyq0IEAIQAg";
                case GameType.StickmanRun:
                    return "CgkI25Xbyq0IEAIQAw";
                case GameType.CrossyRoad:
                    return "CgkI25Xbyq0IEAIQBA";
                case GameType.DropTheNumber:
                    return "CgkI25Xbyq0IEAIQBQ";
                case GameType.Solitaire:
                    return "CgkI25Xbyq0IEAIQBg";
                case GameType.WatermelonGame:
                    return "CgkI25Xbyq0IEAIQBw";
                case GameType.Cat2048:
                    return "CgkI25Xbyq0IEAIQCA";
                case GameType.SandBlast:
                    return "CgkI25Xbyq0IEAIQCQ";
                default:
                    return "";
            }
        }

#if UNITY_EDITOR
        public bool UpdateStageCount()
        {
            bool bChanged = false;
            if (stageRefList.Count > 0)
            {
                if (stageCount != stageRefList.Count)
                {
                    stageCount = stageRefList.Count;
                    bChanged = true;
                }
            }
            else
            {
                if (prefabRef == null || prefabRef.IsValid() == false) return false;

                var path = AssetDatabase.GUIDToAssetPath(prefabRef.AssetGUID);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var gameBase = instance.GetComponent<GameBase>();
                if (stageCount != gameBase.MaxStage())
                {
                    stageCount = gameBase.MaxStage();
                    bChanged = true;
                }
                Object.DestroyImmediate(instance);
            }
            return bChanged;
        }

#endif

#if UNITY_EDITOR
        public class GameBasePropertyPrefsWindow : EditorWindow
        {
            private readonly List<GameBaseProperty> selectedProperties = new List<GameBaseProperty>();
            private Vector2 scroll;

            [MenuItem("FinalFlow/Tools/Set LastStageId From Selection")]
            private static void Open()
            {
                GetWindow<GameBasePropertyPrefsWindow>("Set LastStageId");
            }

            private void OnFocus()
            {
                RefreshSelection();
            }

            private void OnSelectionChange()
            {
                RefreshSelection();
                Repaint();
            }

            private void RefreshSelection()
            {
                selectedProperties.Clear();
                selectedProperties.AddRange(Selection.objects.OfType<GameBaseProperty>());
            }

            private void OnGUI()
            {
                EditorGUILayout.HelpBox(
                    "선택된 GameBaseProperty의 MaxStage를 계산해 PlayerPrefs의 LastStageId를 갱신합니다.",
                    MessageType.Info);

                EditorGUILayout.Space(4);

                using (new EditorGUI.DisabledScope(selectedProperties.Count == 0))
                {
                    if (GUILayout.Button("선택 항목 LastStageId 업데이트"))
                    {
                        UpdatePrefsFromSelection();
                    }
                }

                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField($"선택된 항목: {selectedProperties.Count}");

                scroll = EditorGUILayout.BeginScrollView(scroll);
                foreach (var property in selectedProperties)
                {
                    if (property == null) continue;
                    EditorGUILayout.ObjectField(property, typeof(GameBaseProperty), false);
                }
                EditorGUILayout.EndScrollView();
            }

            private void UpdatePrefsFromSelection()
            {
                int updated = 0;
                int skipped = 0;

                foreach (var property in selectedProperties)
                {
                    if (property == null)
                    {
                        skipped++;
                        continue;
                    }

                    int maxStage = GetMaxStage(property);
                    if (maxStage <= 0)
                    {
                        skipped++;
                        continue;
                    }

                    PlayerPrefs.SetInt($"LastStageId{(int)property.type}", maxStage+1);
                    updated++;
                }

                PlayerPrefs.Save();
                Debug.Log($"[GameBasePropertyPrefsWindow] Updated: {updated}, Skipped: {skipped}");
            }

            private int GetMaxStage(GameBaseProperty property)
            {
                if (property.stageRefList != null && property.stageRefList.Count > 0)
                {
                    return property.stageRefList.Count;
                }

                if (property.prefabRef != null && property.prefabRef.IsValid())
                {
                    var path = AssetDatabase.GUIDToAssetPath(property.prefabRef.AssetGUID);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null)
                    {
                        return property.stageCount;
                    }

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    var gameBase = instance != null ? instance.GetComponent<GameBase>() : null;
                    int maxStage = gameBase != null ? gameBase.MaxStage() : property.stageCount;
                    if (instance != null)
                    {
                        Object.DestroyImmediate(instance);
                    }
                    return maxStage;
                }

                return property.stageCount;
            }
        }

#endif
#endregion
    }

    [System.Serializable]
    public class AssetRef
    {
        public string name;
        public AssetReferenceGameObject assetReference;
    }
}
