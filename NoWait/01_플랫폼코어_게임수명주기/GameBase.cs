using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using MiniGameUtils;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Events;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;
using UnityEngine.Localization.Settings;
using FinalFlow;
namespace Shorts
{
    public partial class GameBase : HMonoBehaviour
    {
        #region Virtual Method
        public virtual int MaxStage() { return gameBaseProperty?.stageRefList.Count ?? 1; }
        public virtual GameState GetGameState() { return gameState; }
        public bool IsOnGameStart = false;


        public virtual async Task OnStageInit(int stage)
        {
            stage = Mathf.Clamp(stage, 1, MaxStage());

            currentStageId = stage;
            IsOnGameStart = false;
            gameState = GameState.Ready;
            uiGameResult?.Hide();
            var bSkipGameStart = GameInfo.Instance.GetShortsMode() == ShortsModeType.Channel && gameBaseProperty.bSkipGameStartOnChannel;
            uiGameStart?.SetGameBase(this);
            uiGameStart?.Show(CheckHowTo(OnGameStart), bSkipGameStart, gameBaseProperty.skipGameStartOnChannelDelay);
            uiTimeline?.HideSwipeLockButton();
            btnHowTo?.Init(this);
            UpdateSoundDisc();

            bShowContinue = false;

            var itemPanels = GetComponentsInChildren<UIGameItemPanel>(true);
            foreach (var itemPanel in itemPanels)
            {
                itemPanel.SetIsCoinUse(true);
            }

            // CloudSave 데이터 로드 및 적용
            LoadChannelGameSaveData();

            // if((GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline) || 
            //     gameBaseProperty.bSkipGameStartOnChannel == false) {
            //     MainController.Instance?.mainSoundController.PlayBGM();
            // }

        }

        /// <summary>
        /// CloudSave에서 게임 데이터 로드 및 PlayerPrefs 반영
        /// </summary>
        private void LoadChannelGameSaveData()
        {
            if (gameBaseProperty == null || gameBaseProperty.type == GameType.NA)
                return;

            GameInfo.Instance.GetOrCreateChannelGameSaveData(gameBaseProperty.type);
        }
        public virtual void OnGameStart()
        {
            if (gameObject.activeSelf == false) return;

            MainController.Instance?.mainSoundController?.StopBGM();
            IsOnGameStart = true;
            Time.timeScale = 1f;
            gameState = GameState.Playing;
            MainController.Instance?.OnGameStart();
            uiTimeline?.ShowSwipeLockButton();
            UpdateTimelinePoint();

            if (currentStageId == LastStageId) {
                gameBaseProperty.CurrentStagePlayCount++;
                gameBaseProperty.LastStagePlayCount++;
            }

            Input.multiTouchEnabled = gameBaseProperty.bUseMultiTouch;

            GameInfo.Instance.LastPlayGameId.Value = (int)gameBaseProperty.type;
            Shorts.GameInfo.Instance.LastPlayStageId = currentStageId;

            dcUtil.Log($"CurrentStagePlayCount = {gameBaseProperty.CurrentStagePlayCount}");

            // GameInfo.LogEvent($"game_{(int)gameBaseProperty.type:D3}_try", LogEventType.Unique);
            GameInfo.LogEventMMP($"game_{(int)gameBaseProperty.type:D3}_play");
            if (GameInfo.Instance.TotalPlayCount.Value == 1) GameInfo.LogEventMMP("first_game_play");

            LogEventGamePlayEntryType logEventGamePlayEntryType = LogEventGamePlayEntryType.Retry;
            if (currentStageId == LastStageId && gameBaseProperty.LastStagePlayCount == 1) {
                logEventGamePlayEntryType = LogEventGamePlayEntryType.FirstPlay;
            }
            EventLog.GameStart(GameInfo.Instance.gamePlayLocation, logEventGamePlayEntryType);
        }

        protected virtual void Update()
        {
            if (IsOnGameStart == true && gameState == GameState.Playing)
            {
                AdManager.Instance.timerOneGame += Time.deltaTime;
            }
        }

        public virtual void OnGameResume()
        {
            Time.timeScale = 1f;
            if (GetGameState() == GameState.Playing)
            {
                uiTimeline?.ShowSwipeLockButton();
            }
        }

        public virtual void OnEnable()
        {
            // if(GetGameState() != GameState.Ready || (uiGameStart != null && uiGameStart.gameObject.activeSelf == false)) {
            //     MainController.Instance.mainSoundController.StopBGM();
            // }
            if (group3DObjs != null)
            {
                group3DObjs.SetActive(true);
            }
        }
        public virtual void OnDisable()
        {
            if (group3DObjs != null)
            {
                group3DObjs.SetActive(false);
            }
        }

        public virtual void OnDestroy()
        {
            dcUtil.Log($"[GameBase.OnDestroy] - {gameBaseProperty?.GetGameName() ?? ""}");
            if (group3DObjs != null)
            {
                Destroy(group3DObjs);
                group3DObjs = null;
            }
            ReleaseStage();
        }

        public virtual async Task OnRetry()
        {
            bRetry = true;
            await OnStageInit(currentStageId);

            //MainController.Instance?.ShowInterstitialPage();
        }

        public virtual async Task OnNextStage()
        {
            bRetry = false;
            await OnStageInit(currentStageId + 1);

            System.GC.Collect();
            UnityEngine.Resources.UnloadUnusedAssets();
        }

        public virtual void OnSwipeBegin() { }
        public virtual void OnSwipeCancel()
        {
            var isStateContinue = uiGameStart?.IsStateContinue ?? false;
            if (isStateContinue == true)
                return;

            Time.timeScale = 1f;
        }

        public virtual void ConfirmSwipe(UnityAction cbOk, UnityAction cbCancel)
        {
            cbOk?.Invoke();
        }

        public virtual void OnCompletePrev()
        {
            if (GetGameState() == GameState.Playing)
            {
                uiGameStart?.ShowContinue(OnGameResume);
                uiTimeline?.HideSwipeLockButton();
            }
        }

        public virtual void OnCompleteSwipe()
        {
            if (this.gameBaseProperty != null)
                this.gameBaseProperty.IsPlayed = true;

            //MainController.Instance?.ShowInterstitialPage();

            ShortsUIManager.Instance.ShowReviewPopup();
            // uiGameStart?.TimeLineTuto();
        }

        public bool IsCommonSound(string key)
        {
            return MainController.Instance?.mainSoundController.HasSound(key) == true;
        }

        public virtual async Task ShowContinuePanel(int priceContinue = 100, string eventName = "")
        {
            bShowContinue = true;
            
            await ShortsUIManager.Instance.popupUIs.OpenPanelCheerUp();

            if (uiContinuePanel != null)
            {
                uiContinuePanel.Show(priceContinue, OnClickContinue, OnClickContinueCancel, eventName);
            }
        }

        public virtual void OnClickContinue()
        {
            if (uiContinuePanel != null)
            {
                uiContinuePanel.gameObject.SetActive(false);
            }
        }

        public virtual void OnClickContinueCancel()
        {
            if (uiContinuePanel != null)
            {
                uiContinuePanel.gameObject.SetActive(false);
            }
            onContinueCancel?.Invoke();
        }


        public virtual void OnTouchDown(BF.TouchInfo touchInfo) { }
        public virtual void OnTouchMove(BF.TouchInfo touchInfo) { }
        public virtual void OnTouchUp(BF.TouchInfo touchInfo) { }
        public virtual void OnMultiTouchDistance(float distance) { }
        public virtual void OnMultiTouchEnded() { }
        #endregion
    }

    public partial class GameBase : HMonoBehaviour
    {
        #region Public 
        public GameBaseProperty gameBaseProperty;
        public GameSoundController gameSoundController;

        public Camera renderTextureCamera;
        public RawImage renderTextureImage;
        public UIGameStart uiGameStart;
        public GameResult uiGameResult;
        public UIGameContinuePanel uiContinuePanel;
        public Light gameLight;
        public GameObject group3DObjs;
        public RectTransform safeArea;
        public BtnHowTo btnHowTo;

        public GameObject stageParent;

        public GameState gameState = GameState.Ready;

        public UITimeline uiTimeline;
        public SkeletonDataAsset tutorialSkeletonGraphic;
        private int currentStageId = 1;
        public int CurrentStageId => currentStageId;

        public int LastStageId => gameBaseProperty?.LastStageId ?? 1;

        public int BestScore => gameBaseProperty?.BestScore ?? 0;

        public bool bShowContinue = false;
        public GameResultType GameResultType => gameResultType;

        #endregion

        #region Private 
        bool bStageLoaded = false;
        AsyncOperationHandle stageHandle;
        bool bRetry = false;
        private GameResultType gameResultType;


        private Action onContinueCancel;
        private Action onContinue;
        List<string> tutoDesc_List = new List<string>();
        #endregion

        #region Method
        public bool IsActiveGame() => MainController.Instance.currentPanel.gameBase == this;
        public int GetGold() => GameInfo.Instance.Gold;
        public bool UseGold(int amount)
        {
            if (GameInfo.Instance.DecreaseGold(amount) == false)
                return false;

            ShortsUIManager.Instance.top.UpdateGold();
            return true;
        }

        public int GetStagetClearRewardValue() => gameBaseProperty.stageClearReward;

        public bool IsActiveBtnSwipeLock() => uiTimeline?.btnLock.gameObject.activeSelf ?? false;

        public void UpdateBestScore(int score)
        {
            gameBaseProperty.UpdateBestScore(score);
            string leaderboardId = GetLeaderboardId();
            if (leaderboardId != "")
            {
#if !UNITY_EDITOR && UNITY_ANDROID
                GooglePlayGames.PlayGamesPlatform.Instance.ReportScore(score, leaderboardId, (bool success) =>
                {
                    if (success)
                    {
                        dcUtil.Log("Success to report score. leaderboardId: " + leaderboardId);
                    }
                });
#elif !UNITY_EDITOR && UNITY_IOS
                GameCenter.ReportScore(score, leaderboardId);
#endif
            }
            SyncChannelGameSaveData();
        }

        public void UpdateLastStage()
        {
            gameBaseProperty.UpdateLastStage(MaxStage(), currentStageId);
            SyncChannelGameSaveData();
        }

        /// <summary>
        /// 현재 게임 데이터를 ChannelGameSaveData로 동기화
        /// </summary>
        private void SyncChannelGameSaveData()
        {
            if (gameBaseProperty == null || gameBaseProperty.type == GameType.NA)
                return;

            GameInfo.Instance.SyncChannelGameSaveData(gameBaseProperty.type, gameBaseProperty);
        }
        public bool IsFinalStage() => MaxStage() <= currentStageId;
        public bool IsLastStage => LastStageId != MaxStage() && currentStageId == LastStageId;
        public string GetGameName() => gameBaseProperty?.GetGameName() ?? "";
        public string GetLocalizeString(string TableName, string key) => LocalizationSettings.StringDatabase.GetLocalizedString(TableName, key);
        public string GetLocalizeString(string key) => LocalizationSettings.StringDatabase.GetLocalizedString(gameBaseProperty.localizationTableRef.TableReference, key);
        public string GetLocalizeString(string TableName, string key, params object[] args) => LocalizationSettings.StringDatabase.GetLocalizedString(TableName, key, args);
        public string GetLocalizeString(string key, params object[] args) => LocalizationSettings.StringDatabase.GetLocalizedString(gameBaseProperty.localizationTableRef.TableReference, key, args);
        public void PlayEffectSound(string key, float volume = 1.0f, bool immediately = false)
        {
            if (string.IsNullOrEmpty(key))
                return;

            if (GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline && IsActiveGame() == false) return;

            if (IsCommonSound(key))
            {
                MainController.Instance?.mainSoundController.PlayEffect(key, volume, immediately);
            }
            else
            {
                gameSoundController?.PlayEffect(key, volume, immediately);
            }
        }
        public void StopEffectSound(string key)
        {
            if (IsCommonSound(key))
            {
                MainController.Instance?.mainSoundController.StopEffect();
            }
            else
            {
                gameSoundController?.StopEffect();
            }
        }

        public void PlayEffectSoundInterval(string key, float volume = 1.0f, bool immediately = false)
        {
            if (string.IsNullOrEmpty(key))
                return;

            if (GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline && IsActiveGame() == false) return;

            if (gameSoundController != null && gameSoundController.HasSound(key))
            {
                gameSoundController.PlayEffect(key, volume, immediately);
            }
            else if (IsCommonSound(key))
            {
                MainController.Instance?.mainSoundController.PlayEffect(key, volume, immediately);
            }
        }

        public void PlayLoopEffectSound(string key, float volume = 1.0f, bool immediately = false) =>
            gameSoundController?.PlayLoopEffect(key, volume, immediately);

        public void StopLoofEffectSound() =>
            gameSoundController?.StopLoopEffect();


        UnityAction CheckHowTo(UnityAction callback)
        {
            if (this.tutorialSkeletonGraphic != null && gameBaseProperty.IsShowHowTo == false)
            {
                return () =>
                {
                    if (GameInfo.Instance.IsTutorial == true)
                    {
                        callback?.Invoke();
                        return;
                    }

                    if (gameBaseProperty.IsShowHowTo == true)
                    {
                        callback?.Invoke();
                        return;
                    }

                    Time.timeScale = 0f;
                    ShortsUIManager.Instance.ShowHowToPopup(callback);
                    gameBaseProperty.IsShowHowTo = true;
                };
            }
            else
            {
                return callback;
            }
        }

        public void OnGameover(GameResultType gameResult, int score, int coin = 0, bool IsNotShowResult = false)
        {
            if (gameState != GameState.Playing) return;

            gameState = GameState.GameOver;

            switch(gameResult) {
                case GameResultType.Win:    EventLog.GameEnd(LogEventGamePlayResult.Win); break;
                case GameResultType.Lose:    EventLog.GameEnd(LogEventGamePlayResult.Lose); break;
            }

            if (coin > 0)
            {
                if (CurrentStageId < LastStageId)
                {
                    if (gameBaseProperty.gamePlayType == GamePlayType.StageStar)
                    {
                        if (gameBaseProperty.GetStageStar(CurrentStageId) == 3)
                        {
                            coin = 0;
                        }
                    }
                    else if (gameBaseProperty.gamePlayType == GamePlayType.EndlessScore)
                    {
                        // 
                    }
                    else
                    {
                        coin = 0;
                    }
                } else {
                    if(gameBaseProperty.IsStage() == true && gameBaseProperty.easyStageCount > 0 && CurrentStageId <= gameBaseProperty.easyStageCount) {
                        coin = GameInfo.EasyStageReward;
                    }
                }
            }

            if (uiContinuePanel != null && gameBaseProperty.bNeedContinueButton && !bShowContinue &&
            (gameBaseProperty.IsStage() || gameBaseProperty.gamePlayType == GamePlayType.EndlessScore)
             && gameResult == GameResultType.Lose)
            {
                ShowContinuePanel();
                onContinueCancel = () =>
                {
                    OnGameover(gameResult, score, coin, IsNotShowResult);
                };
                gameState = GameState.Playing;

                return;
            }

            // 하트 타입 게임: Lose 시 하트 1개 소모
            if (gameResult == GameResultType.Lose
                && HeartManager.Instance != null
                && gameBaseProperty != null)
            {
                var hConfig = HeartManager.Instance.GetGameConfig(gameBaseProperty.type);
                if (hConfig.type == TicketType.Heart)
                {
                    HeartManager.Instance.ConsumeHeart(gameBaseProperty.type);
                }
            }

            IsOnGameStart = false;

            gameResultType = gameResult;
            if (!(gameBaseProperty.IsStage() == true && CurrentStageId <= AdManager.Instance.GetEarlyStageProtect(gameBaseProperty.type) && gameResult == GameResultType.Win))
            {
                AdManager.Instance.OnGameResult(gameResult);
            }
            else
            {
                AdManager.Instance.ResetFailCount();
            }


            onContinueCancel = null;

            if (uiGameResult != null)
            {
                uiGameResult.Show(this, gameResult, score, coin, IsNotShowResult);
            }

            GameInfo.Instance.IncreaseAdPoint(gameBaseProperty.type.GetAdPoint());

            GameInfo.Instance.Save();

            switch (gameBaseProperty.gamePlayType)
            {
                case GamePlayType.Stage:
                case GamePlayType.StageStar:
                    {
                        if (gameResult == GameResultType.Win)
                        {
                            if (gameBaseProperty.gamePlayType == GamePlayType.StageStar)
                            {
                                gameBaseProperty.SetStageStar(currentStageId, score);
                            }
                            UpdateLastStage();
                            PlayEffectSound("common_win");
                            // GameInfo.LogEvent($"game_{(int)gameBaseProperty.type:D3}_clear", LogEventType.Unique);
                        }
                        else
                        {
                            PlayEffectSound("common_fail");
                            // GameInfo.LogEvent($"game_{(int)gameBaseProperty.type:D3}_fail", LogEventType.Unique);
                        }
                    }
                    break;
                case GamePlayType.EndlessScore:
                    {
                        UpdateBestScore(score);
                        PlayEffectSound("common_fail");
                        // GameInfo.LogEvent($"game_{(int)gameBaseProperty.type:D3}_clear", LogEventType.Unique);
                    }
                    break;
            }

            GameInfo.Instance.Save();
        }
        public void InitRenderTexture(int width, int height)
        {
            if (renderTextureCamera != null)
            {
                var renderSizeRate = 0.9f;
                if (GameInfo.Instance.deviceTier == DeviceTier.Low)
                {
                    renderSizeRate = 0.85f;
                    Debug.Log($"[QualityManager] Device Tier Detected: {GameInfo.Instance.deviceTier}. renderSizeRate: {renderSizeRate}");
                }
                width = (int)(width * renderSizeRate);
                height = (int)(height * renderSizeRate);
                var desc = new RenderTextureDescriptor(width, height)
                {
                    colorFormat = RenderTextureFormat.ARGB32,
                    depthBufferBits = 24,
                    msaaSamples = 1,
                    sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear,
                    useMipMap = false,
                    autoGenerateMips = false,
                    dimension = UnityEngine.Rendering.TextureDimension.Tex2D,
                    volumeDepth = 1,
                    enableRandomWrite = false
                };
                renderTextureCamera.targetTexture = new RenderTexture(desc);
                // renderTextureCamera.targetTexture = new RenderTexture(width, height, 24);
                renderTextureImage.texture = renderTextureCamera.targetTexture;
                renderTextureImage.rectTransform.anchorMin = new Vector2(0, 0); // 부모 전체로 스트레치
                renderTextureImage.rectTransform.anchorMax = new Vector2(1, 1);

                if (renderTextureCamera.orthographic == true)
                {
                    // 높이기준으로 기준해상도와 비교해서 비율을 맞춰준다.
                    var max = Mathf.Max(Screen.height, 2688);
                    var min = Mathf.Min(Screen.height, 2688);
                    var rate = (float)min / (float)max;
                    renderTextureCamera.orthographicSize *= rate;
                }

                // 오프셋 제거
                renderTextureImage.rectTransform.offsetMin = Vector2.zero;
                renderTextureImage.rectTransform.offsetMax = Vector2.zero;

                if (gameBaseProperty != null && gameBaseProperty.bUseCameraSize == true)
                {
                    if (renderTextureCamera.orthographic == false)
                    {
                        float horizontalFov = gameBaseProperty.horizontalFOVValue;
                        float aspect = renderTextureCamera.aspect;
                        float screenRatio = (float)Screen.height / (float)Screen.width;
                        if (screenRatio >= 2.16f)
                        {
                            float verticalFov = 2f * Mathf.Atan(Mathf.Tan(horizontalFov * Mathf.Deg2Rad / 2f) / aspect) * Mathf.Rad2Deg;

                            renderTextureCamera.fieldOfView = verticalFov;
                        }
                    }
                    else
                    {
                        renderTextureCamera.orthographicSize = gameBaseProperty.orthographicSize;
                    }
                }
            }
        }

        public void SetScale3DGroup()
        {
            if (group3DObjs != null)
            {
                group3DObjs.transform.localScale = Vector3.one * (2688f / (float)Screen.height);
            }
        }

        public void SetShadowMaxDistance()
        {
            if (gameBaseProperty != null && gameBaseProperty.bUseShadowDistance)
            {
                MainController.Instance?.SetShadow(this);
            }
        }

        public void ApplySafeArea()
        {
            if (safeArea != null)
            {
                ShortsUIManager.Instance.ApplySafeAreaPosition(safeArea);
            }
            else
            {
                if (uiGameStart != null)
                {
                    ShortsUIManager.Instance.ApplySafeAreaPosition(uiGameStart.GetComponent<RectTransform>());
                }
            }
        }

        public async Task<AsyncOperationHandle<T>> LoadStage<T>(int stage)
        {
            var totalStopwatch = System.Diagnostics.Stopwatch.StartNew();
            // 로드된 스테이지가 있다면 해제를 먼저 한다.
            if (bStageLoaded == true && bRetry == false)
                ReleaseStage();
            int index = (stage - 1) % gameBaseProperty.stageRefList.Count;
            var handle = Addressables.LoadAssetAsync<T>(gameBaseProperty.stageRefList[index]);
            await handle.Task;
            stageHandle = handle;
            bStageLoaded = true;
            totalStopwatch.Stop();
            dcUtil.Log($"[GameBase] 스테이지 로드 완료 - {gameBaseProperty.GetGameName()} - {stage} - 로딩시간: {totalStopwatch.ElapsedMilliseconds}ms ({totalStopwatch.Elapsed.TotalSeconds:F2}s)");
            return handle;
        }
        public async void ReleaseStage()
        {
            if (bStageLoaded == false) return;
            Addressables.Release(stageHandle);
            bStageLoaded = false;
            dcUtil.Log($"[GameBase] 스테이지 핸들 해제완료 - {gameBaseProperty.GetGameName()} - {currentStageId}");
        }


        void UpdateTimelinePoint()
        {
            if (gameBaseProperty != null)
            {
                GameInfo.Instance.IncreaseGamePlayPoint(gameBaseProperty.type);
                GameInfo.Instance.IncreaseGenrePoint(gameBaseProperty.genre1);
                GameInfo.Instance.IncreaseGenderPoint(gameBaseProperty.gender);
                GameInfo.Instance.TotalPlayCount.Value++;
                SyncChannelGameSaveData();
                GameInfo.Instance.Save();
            }
        }

        void UpdateSoundDisc()
        {
            if (gameSoundController == null)
                return;
            gameSoundController.GetSoundDisc();
        }

        //== 튜토리얼 스켈레톤 데이터 업데이트 ==
        //== 각 게임에서 호출하는 형태 == 
        //== 튜토리얼 언어데이터 중간 이름 넣어주기 == 
        public void UpdateSkeletonGraphicData(string titleMiddleName = null)
        {
            if (tutorialSkeletonGraphic == null)
                return;
            ShortsUIManager.Instance.popupTutorial.SetSkeletonGraphicData(tutorialSkeletonGraphic);
            UpdateTutorialDescText(titleMiddleName);
        }

        void UpdateTutorialDescText(string titleMiddleName = null)
        {
            if (tutoDesc_List.Count > 0)
                tutoDesc_List.Clear();
            if (titleMiddleName == null || titleMiddleName == "")
                return;
            int Animcount = ShortsUIManager.Instance.popupTutorial.GetSkeletonGraphicCount();

            if (Animcount > 0)
            {
                for (int i = 0; i < Animcount; i++)
                {
                    string index = (i + 1).ToString("D2");
                    string key = $"TUTO_{titleMiddleName}_{index}";
                    string txt = LocalizationSettings.StringDatabase.GetLocalizedString(
                           "Tutorial", key);
                    tutoDesc_List.Add(txt);
                }
            }
            ShortsUIManager.Instance.popupTutorial.SetDescList(tutoDesc_List);
        }

        public string GetTutorialMiddleName()
        {
            return $"{gameBaseProperty.type.ToString()}";
        }

        public string GetLeaderboardId()
        {
            switch (gameBaseProperty.type)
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

        #endregion
    }
}
