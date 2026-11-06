using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using BF;
using System;
using Unity.VisualScripting;
using System.Linq;
using UnityEngine.EventSystems;
using System.Runtime.InteropServices.WindowsRuntime;
using UnityEngine.AddressableAssets;
using System.Threading;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering;
using System.Threading.Tasks;
using UnityEngine.Events;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Components;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using FinalFlow;

namespace Shorts
{
    public partial class MainController : MonoSingleton<MainController>
    {
        public CanvasScaler canvasScaler;
        public RectTransform rootCanvas;
        public RectTransform panelGame;
        public GamePanel panelChannelGame;
        public float screenWidth;
        public float screenHeight;

        public Light mainLight;

        [SerializeField] private UniversalRenderPipelineAsset runtimeURPAsset;

        public TouchInput touchInput;

        public GameList gameListProperty;
        public GameSoundController mainSoundController;

        public QualityAutoManager qualityManager;

        [SerializeField] private GameObject loadingObj;

        DG.Tweening.Sequence seqSwipe = null;

        [SerializeField] private int gameListIndex = 0;
        public List<GameBaseProperty> gameList;
        public List<GameBaseProperty> availableGameList;
        public List<GamePanel> panels;

        public GamePanel prevPanel;
        public GamePanel currentPanel;
        public GamePanel nextPanel;

        float DragLength = 0f;
        float FastDragLength = 0f;
        float FastDragTime = 0.25f;

        bool swipeLock = false;

        bool bPause = false;

        bool bInited = false;

        bool bShowTutorialPopup = false;

        [SerializeField] List<GameBaseProperty> promotionList = new();
        [SerializeField] int gameCount = 0;

        GamePanel updatedPanel = null;

        [SerializeField] DateTime timeInterstitial;

        [Header("튜토리얼")]
        public AssetReference tutorialSwipePrefab;
        private bool bLockSwipePrev = false;
        private bool bLockSwipeNext = false;

        public void SetLockSwipePrev(bool bLock)
        {
            bLockSwipePrev = bLock;
        }
        public void SetLockSwipeNext(bool bLock)
        {
            bLockSwipeNext = bLock;
        }

        private UnityEvent onCompleteSwipe = new();

        public void AddEventOnCompleteSwipe(UnityAction callback)
        {
            onCompleteSwipe.AddListener(callback);
        }
        public void RemoveEventOnCompleteSwipe(UnityAction callback)
        {
            onCompleteSwipe.RemoveListener(callback);
        }

        public GameBaseProperty GetCurrentGameBaseProperty() => GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline ? GetTimelineGameBaseProperty() : GetChannelGameBaseProperty();
        public GameBaseProperty GetChannelGameBaseProperty() => panelChannelGame.gameBase?.gameBaseProperty;
        public GameBaseProperty GetTimelineGameBaseProperty() => currentPanel.gameBase?.gameBaseProperty;

        public GameBase GetTimelineGameBase() => currentPanel.gameBase;
        public GameBase GetChannelGameBase() => panelChannelGame.gameBase;

        public GameBase GetCurrentGameBase() => GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline ? GetTimelineGameBase() : GetChannelGameBase();

        public GameBase[] GetAllGameBases()
        {
            List<GameBase> gameBases = new();
            if (currentPanel.gameBase != null)
                gameBases.Add(currentPanel.gameBase);
            if (nextPanel.gameBase != null)
                gameBases.Add(nextPanel.gameBase);
            if (prevPanel.gameBase != null)
                gameBases.Add(prevPanel.gameBase);
            return gameBases.ToArray();
        }

        public bool IsPlaying()
        {
            if (GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline)
            {
                if (currentPanel == null || currentPanel.gameBase == null) return false;
                if (ShortsUIManager.Instance.timeline == null) return false;
                return currentPanel.gameBase.gameState == GameState.Playing && ShortsUIManager.Instance.timeline.gameObject.activeSelf == true;
            }
            else
            {
                if (panelChannelGame == null || panelChannelGame.gameBase == null) return false;
                if (ShortsUIManager.Instance.timeline == null) return false;
                return panelChannelGame.gameBase.gameState == GameState.Playing && ShortsUIManager.Instance.timeline.gameObject.activeSelf == true;
            }
        }

        public void ShowLoading()
        {
            loadingObj.SetActive(true);
        }

        public void HideLoading()
        {
            loadingObj.SetActive(false);
        }

        public bool IsLoading()
        {
            return loadingObj.activeSelf == true;
        }

        void Awake()
        {
            GameInfo.LogEvent("start_loading_00_0_awake");

            Application.targetFrameRate = 60;
            dcUtil.Log($"Screen.width={Screen.width}, Screen.height={Screen.height}");

            bInited = false;
        }
        async void Start()
        {
            GameInfo.LogEvent("start_loading_00_1_start");

            await InitWithIntro();
        }

        async Task InitWithIntro()
        {
            timeInterstitial = dcUtil.GetLocalTimeAfter(gameListProperty.intervalInterstitial);

            InitGraphics();

            mainSoundController.GetSoundDisc();

            await Addressables.InitializeAsync().Task;

            List<Func<Task>> tasks = new();

            tasks.Add(LoadCommonAsset);
            tasks.Add(InitMain);


            // await ShortsUIManager.Instance.ShowIntro();
            ShortsUIManager.Instance.loading.NextNormalize();
            if (SceneManager.GetSceneByName("Loading").isLoaded == true)
            {
                SceneManager.UnloadSceneAsync("Loading");
            }

            await ShortsUIManager.Instance.ShowLoading(tasks, true);

            GameInfo.Instance.AppOpenTimeSeconds = (int)Time.time;

            GameInfo.Instance.CheckInGame();

            if (gameListProperty.appStartType == AppStartType.HomeFirst)
            {
                ShortsUIManager.Instance.ShowMyGamePage();
                GameInfo.LogEvent("start_home");
            }
            else
            {
                await ShowTutorialSwipe();
            }

            if (GameInfo.Instance.AdPoint > 40)
            {
                AdManager.Instance?.ShowBanner();
            }

        }

        async Task LoadCommonAsset()
        {
            await Addressables.LoadAssetsAsync<UnityEngine.Object>(
                "Common"
                , obj =>
                {
                    Debug.Log($"[Addressables.LoadAssetsAsync] Common Label Loaded: {obj.name}");
                }).Task;
        }

        async Task ShowTutorialSwipe()
        {
            if (Shorts.GameInfo.Instance.tutorialSwipeCompleted.Value == true)
                return;

            var handle = tutorialSwipePrefab.InstantiateAsync(ShortsUIManager.Instance.tutorialSwipeParent);
            handle.Completed += handle =>
            {
                GameInfo.Instance.IsTutorial = true;
                var tutorialSwipe = handle.Result.GetComponent<TutorialSwipe>();
                tutorialSwipe.InitTutorial();
                tutorialSwipe.onTutorialComplete += () =>
                {
                    tutorialSwipePrefab.ReleaseInstance(handle.Result);
                    Shorts.GameInfo.Instance.tutorialSwipeCompleted.Value = true;
                    GameInfo.Instance.IsTutorial = false;
                    GameInfo.Instance.Save();
                };
            };
            await handle.Task;
        }

        void InitGraphics()
        {
            qualityManager.SetQuality();

            runtimeURPAsset = qualityManager.runtimeURPAsset;

            dcUtil.Log($"랜더파이프라인 어셋 생성 = {QualitySettings.renderPipeline.name}");
        }

        public async Task InitMain()
        {
            // await PreloadShaders("ShaderVariants");

            touchInput.AddListener(gameObject);

            MakeAvailableGameList();
            // MakeTimelineList();
            MakeTimelineListWithGame3();

            screenWidth = rootCanvas.sizeDelta.x;
            screenHeight = rootCanvas.sizeDelta.y;

            dcUtil.Log($"screenWidth={screenWidth}, screenHeight={screenHeight}");

            DragLength = screenHeight * 0.25f;
            // FastDragLength = screenHeight * 0.01f;
            FastDragLength = 0.1f;
            FastDragTime = 1f;

            prevPanel.transform.localPosition = new Vector3(0, screenHeight * 1, 0);
            currentPanel.transform.localPosition = new Vector3(0, 0, 0);
            nextPanel.transform.localPosition = new Vector3(0, screenHeight * -1, 0);

            panels.Add(prevPanel);
            panels.Add(currentPanel);
            panels.Add(nextPanel);

            if (gameListProperty.appStartType == AppStartType.Timeline)
            {
                await Task.WhenAll(
                    InitGameToPanel(currentPanel, 0),
                    InitGameToPanel(nextPanel, 1)
                );

                OnCompleteSwipe();

                UpdateLight(currentPanel);


                GameInfo.Instance.SetShortsMode(ShortsModeType.Timeline);
            }

            bInited = true;
        }

        public async Task PreloadShaders(string address)
        {
            // 1. 어드레서블로 셰이더 변체 컬렉션 로드
            AsyncOperationHandle<ShaderVariantCollection> handle = Addressables.LoadAssetAsync<ShaderVariantCollection>(address);
            await handle.Task;

            if (handle.Status == AsyncOperationStatus.Succeeded)
            {
                ShaderVariantCollection collection = handle.Result;

                // 2. WarmUp 실행 (실제 GPU 컴파일 발생)
                // 이 호출 동안 잠시 프레임이 멈출 수 있으므로 로딩 바가 있는 곳에서 실행하세요.
                collection.WarmUp();

                Debug.Log("모든 셰이더가 성공적으로 GPU에 구워졌습니다.");
            }
        }

        // public async Task InitGameToPanel(GamePanel gamePanel) {
        //     dcUtil.Log($"-- 타임라인 게임로드 시작 --");

        //     var totalStopwatch = System.Diagnostics.Stopwatch.StartNew();

        //     GameType prevGameType = GameType.NA;
        //     if(gamePanel.transform.childCount > 0) {
        //         prevGameType = gamePanel.gameBase?.gameBaseProperty?.type ?? GameType.NA;
        //         // Destroy(gamePanel.gameBase.gameObject);
        //         PushDestroyTarget(gamePanel);
        //     }
        //     // sectionStopwatch.Stop();
        //     // dcUtil.Log($"이전게임 제거시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");


        //     if(gameCount > 0 && gameCount % 5 == 0) {
        //         await InitPopupToPanel(gamePanel);
        //         return;
        //     }

        //     if(gameList.Count == 0) {
        //         // MakeBeginList();
        //         MakeTimelineList();
        //     }

        //     while(gameList.Count > 0) {
        //         var gameBaseProperty = gameList[0];
        //         gameList.RemoveAt(0);
        //         if(gameList.Count > 1 && gameBaseProperty.type == prevGameType)
        //             continue;


        //         var sectionStopwatch = System.Diagnostics.Stopwatch.StartNew();
        //         var handle = gameBaseProperty.prefabRef.InstantiateAsync(gamePanel.transform);
        //         await handle.Task;
        //         var gameBase = handle.Result;

        //         sectionStopwatch.Stop();
        //         dcUtil.Log($"[{gameBaseProperty.GetGameName()}] - 프리팹 로딩시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");

        //         // dcUtil.Log($"InitGameToPanel = {gameBaseProperty.name}");

        //         // gameBase.transform.localPosition = Vector3.zero;
        //         gameBase.transform.localScale = Vector3.one;
        //         if(gamePanel != currentPanel)
        //             gameBase.SetActive(false);
        //         gamePanel.gameBase = gameBase.GetComponent<GameBase>();
        //         gamePanel.gameBase.gameBaseProperty = gameBaseProperty;
        //         gamePanel.gameBase.InitRenderTexture((int)screenWidth, (int)screenHeight);
        //         gamePanel.gameBase.SetScale3DGroup();

        //         sectionStopwatch.Restart();
        //         await gamePanel.gameBase.OnStageInit(gamePanel.gameBase.LastStageId);
        //         if(gamePanel.gameBase.gameLight != null) gamePanel.gameBase.gameLight.gameObject.SetActive(false);
        //         // if(gamePanel == currentPanel)
        //         //     ShortsUIManager.Instance.timeline.Show(gamePanel.gameBase);

        //         ShortsUIManager.Instance.AttachTimelineToPanel(gamePanel.gameBase, ShortsModeType.Timeline);


        //         var name = gameBaseProperty?.GetGameName() ?? "프로모션";

        //         sectionStopwatch.Stop();
        //         dcUtil.Log($"[{name}] - 초기화 시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");

        //         totalStopwatch.Stop();
        //         dcUtil.Log($"[{name}] - 총로딩시간: {totalStopwatch.ElapsedMilliseconds}ms ({totalStopwatch.Elapsed.TotalSeconds:F2}s)");

        //         break;
        //     }

        //     gameCount++;

        //     await DestroyGame();
        // }

        public async Task InitGameToPanel(GamePanel gamePanel, int index)
        {
            dcUtil.Log($"-- 타임라인 게임로드 시작 --");

            // gamePanel.panelLoading.SetActive(true);

            gamePanel.bLoaded = false;

            var totalStopwatch = System.Diagnostics.Stopwatch.StartNew();

            GameType prevGameType = GameType.NA;
            if (gamePanel.transform.childCount > 0)
            {
                prevGameType = gamePanel.gameBase?.gameBaseProperty?.type ?? GameType.NA;
                // Destroy(gamePanel.gameBase.gameObject);
                PushDestroyTarget(gamePanel);
            }

            if (index < 0)
            {
                await DestroyGame();
                return;
            }

            index %= gameList.Count;
            var gameBaseProperty = gameList[index];
            if (gameBaseProperty.type >= GameType.Promotion_Page && gameBaseProperty.type <= GameType.Promotion_End)
            {
                var promotionProperty = await TryGetPromotionProperty(gamePanel, gameBaseProperty, index);
                if (promotionProperty == null)
                {

                    gameList.RemoveAt(index);
                    await InitGameToPanel(gamePanel, index);
                    return;
                }

                gameCount = 0;
                await InitPopupToPanel(gamePanel, promotionProperty, index);
                return;
            }

            // // 일반 게임 카운트 증가
            // gameCount++;

            var sectionStopwatch = System.Diagnostics.Stopwatch.StartNew();

            var handle = gameBaseProperty.prefabRef.InstantiateAsync(gamePanel.transform);
            await handle.Task;
            // gamePanel.panelLoading.transform.SetAsLastSibling();
            var gameBase = handle.Result;
            sectionStopwatch.Stop();
            dcUtil.Log($"[{gameBaseProperty.GetGameName()}] - 프리팹 로딩시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");

            sectionStopwatch.Restart();
            if (gameBaseProperty.localizationTableRef.IsEmpty == false)
            {
                var _preloadHandle = LocalizationSettings.StringDatabase.PreloadTables(gameBaseProperty.localizationTableRef.TableReference);
                await _preloadHandle.Task;
            }


            sectionStopwatch.Stop();
            dcUtil.Log($"[{gameBaseProperty.GetGameName()}] - 로컬라이제이션 테이블 로딩시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");

            await PreloadAllTextsAsync(gameBase.gameObject);
            gameBase.transform.localScale = Vector3.one;
            if (gameListProperty.bPreloadTimelineNextGame == true)
            {
                if (gamePanel != currentPanel)
                    gameBase.SetActive(false);
            }
            gamePanel.gameBase = gameBase.GetComponent<GameBase>();
            gamePanel.gameBase.gameBaseProperty = gameBaseProperty;
            gamePanel.gameBase.InitRenderTexture((int)screenWidth, (int)screenHeight);
            gamePanel.gameBase.SetScale3DGroup();
            gamePanel.gameBase.ApplySafeArea();
            if (gamePanel.gameBase.group3DObjs != null)
            {
                gamePanel.gameBase.stageParent = gamePanel.stageObjs;
                gamePanel.gameBase.group3DObjs.transform.SetParent(gamePanel.stageObjs.transform);
                gamePanel.gameBase.group3DObjs.transform.LocalScale(1f);
                gamePanel.gameBase.group3DObjs.transform.localPosition = Vector3.zero;
            }


            int stageId = Mathf.Clamp(gamePanel.gameBase.LastStageId, 1, gamePanel.gameBase.MaxStage());

            sectionStopwatch.Restart();
            await gamePanel.gameBase.OnStageInit(stageId);
            if (gamePanel.gameBase.gameLight != null) gamePanel.gameBase.gameLight.gameObject.SetActive(false);

            ShortsUIManager.Instance.AttachTimelineToPanel(gamePanel.gameBase, ShortsModeType.Timeline);


            var name = gameBaseProperty?.GetGameName() ?? "프로모션";

            sectionStopwatch.Stop();
            dcUtil.Log($"[{name}] - 초기화 시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");

            totalStopwatch.Stop();
            dcUtil.Log($"[{name}] - 총로딩시간: {totalStopwatch.ElapsedMilliseconds}ms ({totalStopwatch.Elapsed.TotalSeconds:F2}s)");

            // gamePanel.panelLoading.SetActive(false);

            // await Task.Delay(2000);

            await DestroyGame();
            // await Task.Delay(10);

            gamePanel.bLoaded = true;

        }


        public async Task InitChannelGameToPanel(GameBaseProperty gameBaseProperty, int stageId)
        {
            var totalStopwatch = System.Diagnostics.Stopwatch.StartNew();
            // await Task.Delay(10);

            if (panelChannelGame.gameBase != null) panelChannelGame.gameObject.SetActive(false);
            panelChannelGame.gameObject.SetActive(true);
            panelGame.gameObject.SetActive(false);

            // 제거를 먼저하고 새로운 게임을 생성한다.
            PushDestroyTarget(panelChannelGame);
            await DestroyGame();

            var gamePanel = panelChannelGame;

            gamePanel.bLoaded = false;

            var handle = gameBaseProperty.prefabRef.InstantiateAsync(gamePanel.transform);
            await handle.Task;

            var gameBase = handle.Result;
            var sectionStopwatch = System.Diagnostics.Stopwatch.StartNew();

            if (gameBaseProperty.localizationTableRef.IsEmpty == false)
            {
                var localizationHandle = LocalizationSettings.StringDatabase.PreloadTables(gameBaseProperty.localizationTableRef.TableReference);
                await localizationHandle.Task;
            }
            await PreloadAllTextsAsync(gameBase.gameObject);
            sectionStopwatch.Stop();
            dcUtil.Log($"[{gameBaseProperty.GetGameName()}] - 로컬라이제이션 테이블 로딩시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");

            // gameBase.transform.localPosition = Vector3.zero;
            gameBase.transform.localScale = Vector3.one;
            gamePanel.gameBase = gameBase.GetComponent<GameBase>();
            gamePanel.gameBase.gameBaseProperty = gameBaseProperty;
            gamePanel.gameBase.InitRenderTexture((int)screenWidth, (int)screenHeight);
            gamePanel.gameBase.SetScale3DGroup();
            gamePanel.gameBase.ApplySafeArea();
            if (gamePanel.gameBase.group3DObjs != null)
            {
                gamePanel.gameBase.stageParent = gamePanel.stageObjs;
                gamePanel.gameBase.group3DObjs.transform.SetParent(gamePanel.stageObjs.transform);
                gamePanel.gameBase.group3DObjs.transform.LocalScale(1f);
                gamePanel.gameBase.group3DObjs.transform.localPosition = Vector3.zero;
            }

            await gamePanel.gameBase.OnStageInit(stageId);
            if (gamePanel.gameBase.gameLight != null)
            {
                gamePanel.gameBase.gameLight.gameObject.SetActive(false);
                UpdateLight(gamePanel);
            }

            ShortsUIManager.Instance.AttachTimelineToPanel(gamePanel.gameBase, ShortsModeType.Channel);

            touchInput.AddListener(gamePanel.gameBase.gameObject);
            Time.timeScale = 1f;
            Input.multiTouchEnabled = gamePanel.gameBase.gameBaseProperty.bUseMultiTouch;


            gamePanel.bLoaded = true;

            totalStopwatch.Stop();
            dcUtil.Log($"채널 게임로드 - {gameBaseProperty.GetGameName()} - 로딩시간: {totalStopwatch.ElapsedMilliseconds}ms ({totalStopwatch.Elapsed.TotalSeconds:F2}s)");

            // await DestroyGame();

        }

        private async Task PreloadAllTextsAsync(GameObject gamePanel)
        {
            var localizedTexts = gamePanel.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true);
            foreach (var tmpText in localizedTexts)
            {
                var localizeEvent = tmpText.GetComponent<LocalizeStringEvent>();
                if (localizeEvent != null && localizeEvent.StringReference.IsEmpty == false)
                {
                    // LocalizedString에서 텍스트 가져오기
                    var stringOp = localizeEvent.StringReference.GetLocalizedStringAsync();
                    await stringOp.Task;

                    // 수동으로 텍스트 설정
                    tmpText.text = stringOp.Result;
                }
            }
        }

        // public async Task InitPopupToPanel(GamePanel gamePanel) {
        //     if(promotionList.Count == 0)
        //         promotionList.AddRange(gameListProperty.promotionList);


        //     // var prefabRef = promotionList.RandomSlice();
        //     // var handle = prefabRef.InstantiateAsync(gamePanel.transform);
        //     // await handle.Task;
        //     // var gameBase = handle.Result;
        //     // Addressables.Release(handle);

        //     var prefab = promotionList.RandomSlice();
        //     var gameBase = Instantiate(prefab, gamePanel.transform);
        //     gameBase.transform.localScale = Vector3.one;
        //     gamePanel.gameBase = gameBase.GetComponent<GameBase>();
        //     gameCount++;

        // }

        public GameBaseProperty GetPromotionProperty()
        {
            // 1. 금일 출석체크를 안한 경우 
            string today = dcUtil.GetDate_UTC();
            string lastAttendanceDate = GameInfo.Instance?.attendanceDate?.Value ?? "";
            if (lastAttendanceDate != today)
            {
                promotionList.Add(gameListProperty.promotionAttendance);
            }
            if (promotionList.Count == 0)
            {
                // 2. 광고제거
                if (GameInfo.Instance.GetNoAdsState() == false && PlayerPrefs.GetInt("PREMIUMPACK", 0) == 0)
                {
                    promotionList.Add(gameListProperty.promotionNoAds);
                }
                // 3. 프리미엄팩
                if (PlayerPrefs.GetInt("PREMIUMPACK", 0) == 0 && GameInfo.Instance.GetNoAdsState() == false)
                {
                    promotionList.Add(gameListProperty.promotionPremiumPack);
                }
                // 4. 리워드 광고
                if (dcUtil.GetElapseTime(PlayerPrefs.GetString("REWARDADS", dcUtil.ToString(dcUtil.GetLocalTimeDefault()))) >= GameInfo.PromotionRewardAdRegenSec)
                {
                    promotionList.Add(gameListProperty.promotionRewardAds);
                }

                // 5. 새로운 게임 
                if (dcUtil.GetElapseTime(PlayerPrefs.GetString("ADDNEWGAME", dcUtil.ToString(dcUtil.GetLocalTimeDefault()))) >= 7200)
                    promotionList.Add(gameListProperty.promotionAddNewGame);

                // // 6. 상점 프로모션
                if (dcUtil.GetElapseTime(PlayerPrefs.GetString("PROMOTIONSHOP", dcUtil.ToString(dcUtil.GetLocalTimeDefault()))) >= 7200)
                    promotionList.Add(gameListProperty.promotionShop);
            }

            if (promotionList.Count > 0)
            {
                var property = promotionList[0];
                promotionList.RemoveAt(0);
                return property;
            }
            else
            {
                // 전부 조건에 해당하지 않을경우 null 리턴하고 게임이 나오도록 처리
                return null;
            }
        }

        private async Task<GameBaseProperty> TryGetPromotionProperty(GamePanel gamePanel, GameBaseProperty gameBaseProperty, int index)
        {
            if (gameBaseProperty.type == GameType.Promotion_Page)
            {
                var promotionProperty = GetPromotionProperty();
                if (promotionProperty != null)
                {
                    gameList[index] = promotionProperty;
                }
                return promotionProperty;
            }
            return gameBaseProperty;
        }

        public async Task InitPopupToPanel(GamePanel gamePanel, GameBaseProperty gameBaseProperty, int index)
        {
            var handle = gameBaseProperty.prefabRef.InstantiateAsync(gamePanel.transform);
            await handle.Task;
            var gameBase = handle.Result;
            gameBase.transform.localScale = Vector3.one;
            gamePanel.gameBase = gameBase.GetComponent<GameBase>();

            gamePanel.bLoaded = true;
        }

        //== 프리미엄팩과 noAds팩을 삭제
        private void RemovePurchasedPromotions()
        {
            if (GameInfo.Instance.GetNoAdsState() == true || PlayerPrefs.GetInt("PREMIUMPACK", 0) == 1)
            {

                gameList.RemoveAll(g =>
                    g.type == GameType.Promotion_NoAds ||
                    g.type == GameType.Promotion_PremiumPack
                );

                promotionList.RemoveAll(g =>
                    g.type == GameType.Promotion_NoAds ||
                    g.type == GameType.Promotion_PremiumPack
                );
            }
        }
        Queue<GameBase> releaseTargets = new();
        public void PushDestroyTarget(GamePanel gamePanel)
        {
            if (gamePanel.gameBase != null)
            {
                touchInput.RemoveListener(gamePanel.gameBase.gameObject);
                releaseTargets.Enqueue(gamePanel.gameBase);
                // var prevGameBase = gamePanel.gameBase;
                gamePanel.gameBase = null;
            }
        }
        public async Task DestroyGame()
        {
            if (releaseTargets.Count == 0) return;

            var sectionStopwatch = System.Diagnostics.Stopwatch.StartNew();
            while (releaseTargets.TryDequeue(out var prevGameBase))
            {
                sectionStopwatch.Restart();
                if (prevGameBase.gameBaseProperty != null)
                {
                    if (prevGameBase.renderTextureImage != null && prevGameBase.renderTextureImage.texture != null)
                    {
                        prevGameBase.renderTextureImage.texture = null;
                    }
                    if (prevGameBase.renderTextureCamera != null && prevGameBase.renderTextureCamera.targetTexture != null)
                    {
                        prevGameBase.renderTextureCamera.targetTexture.Release();
                        prevGameBase.renderTextureCamera.targetTexture = null;
                    }
                    prevGameBase.gameBaseProperty.prefabRef.ReleaseInstance(prevGameBase.gameObject);
                    if (prevGameBase.gameBaseProperty.localizationTableRef.IsEmpty == false)
                    {
                        LocalizationSettings.StringDatabase.ReleaseTable(prevGameBase.gameBaseProperty.localizationTableRef.TableReference);
                    }
                }
                else
                {
                    Destroy(prevGameBase.gameObject);
                }
                // gamePanel.gameBase = null;

                sectionStopwatch.Stop();
                var name = prevGameBase.gameBaseProperty?.GetGameName() ?? "프로모션";
                dcUtil.Log($"[{name}] - 제거 시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");
            }

            sectionStopwatch.Restart();
            System.GC.Collect();
            UnityEngine.Resources.UnloadUnusedAssets();
            sectionStopwatch.Stop();
            dcUtil.Log($"[GC] - 시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");

            // GC로 인한 버퍼링 현상을 피하기위해 딜레이를 추가함.
            await Task.Delay(100);
            // await Task.Yield();
        }

        public async Task ReleaseAllGames()
        {
            foreach (var panel in panels)
            {
                PushDestroyTarget(panel);
            }
            PushDestroyTarget(panelChannelGame);

            foreach(var panel in panels) {
                panel.gameBase = null;
                panel.bLoaded = false;
            }

            await DestroyGame();
        }

        public void DeactiveAllGame()
        {
            touchInput.RemoveAllListener();
            // touchInput.AddListener(gameObject);

            // foreach(var panel in panels) {
            //     if(panel.gameBase != null && panel.gameBase.group3DObjs != null)
            //         panel.gameBase.group3DObjs.SetActive(false);
            // }
            panelGame.gameObject.SetActive(false);

            // if(panelChannelGame.gameBase != null && panelChannelGame.gameBase.group3DObjs != null)
            //     panelChannelGame.gameBase.group3DObjs.gameObject.SetActive(false);
            panelChannelGame.gameBase?.gameObject.SetActive(false);
            panelChannelGame.gameObject.SetActive(false);
        }
        public async Task ActiveTimelineGame()
        {
            GameInfo.Instance.SetShortsMode(ShortsModeType.Timeline);
            panelGame.gameObject.SetActive(true);

            await MainController.Instance.LoadGameToTimelineCurrent();

            touchInput.AddListener(currentPanel.gameBase.gameObject);
            // DestroyGame(panelChannelGame);
            // currentPanel.gameBase.OnCompletePrev();
            SetSwipeActive(true);
            UpdateLight(currentPanel);

            ShortsUIManager.Instance.ClearPageStack();

            PushDestroyTarget(panelChannelGame);
            DestroyGame();

            // 게임상태가 오버라이드된 게임의 경우 상황에 따라 값이 다를수 있기때문에 gameState에 직접 접근해서 값을 확인한다.
            if (currentPanel.gameBase.gameState != GameState.Ready)
                MainController.Instance?.mainSoundController?.StopBGM();
        }
        public void ActiveChannelGame()
        {
            GameInfo.Instance.SetShortsMode(ShortsModeType.Channel);
            panelChannelGame.gameObject.SetActive(true);
            if (panelChannelGame.gameBase != null)
                touchInput.AddListener(panelChannelGame.gameBase.gameObject);
        }

        public void UpdateLight(GamePanel gamePanel)
        {
            // return;
            if (mainLight != null && gamePanel.gameBase != null && gamePanel.gameBase.gameLight != null)
            {
                var light = gamePanel.gameBase.gameLight;
                var duration = 0.1f;
                mainLight.DOKill();
                mainLight.DOColor(light.color, duration).SetUpdate(true);
                mainLight.DOIntensity(light.intensity, duration).SetUpdate(true);
                // mainLight.transform.DORotateQuaternion(light.transform.localRotation, duration).SetUpdate(true);
                mainLight.transform.DORotateQuaternion(light.transform.rotation, duration).SetUpdate(true);

                mainLight.shadows = light.shadows;
                mainLight.DOShadowStrength(light.shadowStrength, duration).SetUpdate(true);
                mainLight.shadowNearPlane = light.shadowNearPlane;
                SetShadow(gamePanel.gameBase);

                updatedPanel = gamePanel;
            }
        }

        public void SetShadow(GameBase gameBase)
        {
            if (gameBase.gameBaseProperty.bUseShadowDistance)
            {
                runtimeURPAsset.shadowDistance = gameBase.gameBaseProperty.maxShadowDistance;
            }
        }

        public virtual void OnCompleteSwipe()
        {
            if (currentPanel != null)
            {
                GameBase gameBase = currentPanel.gameBase;
                if (gameBase != null)
                {
                    swipeLock = false;

                    gameBase.gameObject.SetActive(true);

                    Time.timeScale = 1f;
                    bTouchBegin = false;
                    if (gameBase.gameBaseProperty != null)
                        Input.multiTouchEnabled = gameBase.gameBaseProperty.bUseMultiTouch;

                    gameBase.OnCompleteSwipe();

                    onCompleteSwipe?.Invoke();

                    dcUtil.Log("[스와이프 이슈 확인] - 완료");

                    this.seqSwipe = null;

                    // if(GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline) {
                    //     if(gameBase.GetGameState() == GameState.Ready) {
                    //         mainSoundController.PlayBGM();
                    //     }
                    // }

                    // UpdateLight(currentPanel);
                }
            }
            if (prevPanel != null && prevPanel.gameBase != null)
            {
                prevPanel.gameBase.gameObject.SetActive(false);
                touchInput.RemoveListener(prevPanel.gameBase.gameObject);
                // if (prevPanel.gameBase.GetGameState() == GameState.GameOver && currentPanel.gameBase.gameBaseProperty != null)
                // {
                //     AdManager.Instance.TryShowInterstitial(prevPanel.gameBase.gameBaseProperty.type, () => AdManager.Instance.HideLoading());
                // }
            }
            if (nextPanel != null && nextPanel.gameBase != null)
            {
                nextPanel.gameBase.gameObject.SetActive(false);
                touchInput.RemoveListener(nextPanel.gameBase.gameObject);
                // if (nextPanel.gameBase.GetGameState() == GameState.GameOver && currentPanel.gameBase.gameBaseProperty != null)
                // {
                //     AdManager.Instance.TryShowInterstitial(nextPanel.gameBase.gameBaseProperty.type, () => AdManager.Instance.HideLoading());
                // }
            }
        }

        public void OnReleaseLock()
        {
            if (swipeLock == true)
            {
                swipeLock = false;
                // btnLock.SetActive(false);
                touchInput.RemoveListener(currentPanel.gameBase.gameObject);
                // btnLock.image.Alpha(0.5f);
            }
            else
            {
                swipeLock = true;
                touchInput.AddListener(currentPanel.gameBase.gameObject);
                // btnLock.image.Alpha(1);
            }
        }

        public async void OnNext()
        {
            dcUtil.Log("[스와이프 이슈 확인]");
            if (bLockSwipeNext == true)
            {
                ResetPosition();
                return;
            }

            if (this.gameListProperty.bPreloadTimelineNextGame == false)
            {
                ShowLoading();
                currentPanel.gameBase?.uiGameStart?.gameObject.SetActive(false);
                await InitGameToPanel(nextPanel, gameListIndex + 1);
                HideLoading();
            }

            DG.Tweening.Sequence seq = DOTween.Sequence();
            seq.Append(prevPanel.transform.DOLocalMoveY(screenHeight * 2, 0.3f));
            seq.Join(currentPanel.transform.DOLocalMoveY(screenHeight * 1, 0.3f));
            seq.Join(nextPanel.transform.DOLocalMoveY(screenHeight * 0, 0.3f));
            seq.AppendCallback(async () => await OnCompleteNext());
            seq.SetUpdate(true);

            seqSwipe = seq;

            UpdateLight(nextPanel);

            if (this.gameListProperty.bPreloadTimelineNextGame == true)
            {
                if (nextPanel.bLoaded == false)
                {
                    var targetPanel = nextPanel;
                    dcUtil.LogWarning($"다음 패널 로딩이 완료되지 않았습니다. - {targetPanel.gameBase?.GetGameName() ?? ""}");
                    ShowLoading();
                    currentPanel.gameBase?.uiGameStart?.gameObject.SetActive(false);
                    seq.Pause();

                    while (targetPanel.bLoaded == false)
                    {
                        await Task.Delay(10);
                    }

                    UpdateLight(targetPanel);

                    HideLoading();

                    dcUtil.LogWarning("스와이프 재진행");
                    seq.Play();
                }
            }
        }
        public async Task LoadGameToTimelineCurrent()
        {
            bool needLoadPrev = (gameListIndex > 0 && prevPanel.bLoaded == false && gameListProperty.bPreloadTimelineNextGame == true);
            if (currentPanel.bLoaded == false || nextPanel.bLoaded == false || needLoadPrev)
            {
                ShowLoading();
                if (currentPanel.bLoaded == false)
                    await InitGameToPanel(currentPanel, gameListIndex);
                if (nextPanel.bLoaded == false && gameListProperty.bPreloadTimelineNextGame == true)
                    await InitGameToPanel(nextPanel, gameListIndex + 1);
                if (needLoadPrev)
                    await InitGameToPanel(prevPanel, gameListIndex - 1);

                // OnCompleteSwipe();
                // UpdateLight(currentPanel);

                HideLoading();

                await ShowTutorialSwipe();
            }
        }
        public async Task OnCompleteNext()
        {
            dcUtil.LogWarning("시작");

            touchInput.RemoveListener(currentPanel.gameBase.gameObject);

            var temp = prevPanel;
            prevPanel = currentPanel;
            currentPanel = nextPanel;
            nextPanel = temp;
            nextPanel.transform.localPosition = new Vector3(0, screenHeight * -1, 0);
            OnCompleteSwipe();

            var retryTargetPanel = prevPanel;
            retryTargetPanel.bLoaded = false;

            gameListIndex++;
            if (gameListIndex + 1 >= gameList.Count)
                // MakeTimelineList();
                MakeTimelineListWithGame3();

            RemovePurchasedPromotions();

            if (this.gameListProperty.bPreloadTimelineNextGame == true)
            {
                await InitGameToPanel(nextPanel, gameListIndex + 1);

                nextPanel.bLoaded = true;
                nextPanel.gameBase?.gameObject.SetActive(true);
            }

            dcUtil.LogWarning("OnRetry() 시작");
            // prevPanel.bLoaded = false;
            try
            {
                await retryTargetPanel.gameBase?.OnRetry();
            }
            catch (Exception e)
            {
                dcUtil.LogError($"이전패널 초기화 에러 - {retryTargetPanel?.gameBase?.GetGameName()}");
            }
            dcUtil.LogWarning("OnRetry() 완료");

            retryTargetPanel.bLoaded = true;
            // HideLoading();
            dcUtil.LogWarning("게임 로드 완료");

            // if(seqSwipe != null) {
            //     dcUtil.LogWarning("스와이프 재진행");
            //     seqSwipe.Play();
            //     seqSwipe = null;
            // }

            dcUtil.LogWarning("종료");
        }

        public async void OnPrev()
        {
            dcUtil.Log("[스와이프 이슈 확인]");
            if (bLockSwipePrev == true || gameListIndex == 0)
            {
                ResetPosition();
                return;
            }

            if (this.gameListProperty.bPreloadTimelineNextGame == false)
            {
                ShowLoading();
                currentPanel.gameBase?.uiGameStart?.gameObject.SetActive(false);
                await InitGameToPanel(prevPanel, gameListIndex - 1);
                HideLoading();
            }

            DG.Tweening.Sequence seq = DOTween.Sequence();
            seq.Append(prevPanel.transform.DOLocalMoveY(screenHeight * 0, 0.3f));
            seq.Join(currentPanel.transform.DOLocalMoveY(screenHeight * -1, 0.3f));
            seq.Join(nextPanel.transform.DOLocalMoveY(screenHeight * -2, 0.3f));
            seq.AppendCallback(async () => await OnCompletePrev());
            seq.SetUpdate(true);

            seqSwipe = seq;

            // prevPanel.transform.DOLocalMoveY(screenHeight * 0, 0.3f).SetUpdate(true);
            // currentPanel.transform.DOLocalMoveY(screenHeight * -1, 0.3f).SetUpdate(true);
            // nextPanel.transform.DOLocalMoveY(screenHeight * -2, 0.3f).OnComplete(async () => await OnCompletePrev()).SetUpdate(true);
            UpdateLight(prevPanel);

            if (this.gameListProperty.bPreloadTimelineNextGame == true)
            {
                if (prevPanel.bLoaded == false)
                {
                    var targetPanel = prevPanel;
                    dcUtil.LogWarning($"다음 패널 로딩이 완료되지 않았습니다. - {targetPanel.gameBase?.GetGameName() ?? ""}");
                    ShowLoading();
                    currentPanel.gameBase?.uiGameStart?.gameObject.SetActive(false);
                    seq.Pause();

                    while (targetPanel.bLoaded == false)
                    {
                        await Task.Delay(10);
                    }

                    UpdateLight(targetPanel);

                    HideLoading();

                    dcUtil.LogWarning("스와이프 재진행");
                    seq.Play();
                }
            }
        }
        public async Task OnCompletePrev()
        {
            dcUtil.LogWarning("시작");

            touchInput.RemoveListener(currentPanel.gameBase.gameObject);

            var temp = nextPanel;
            nextPanel = currentPanel;
            currentPanel = prevPanel;
            prevPanel = temp;
            prevPanel.transform.localPosition = new Vector3(0, screenHeight * 1, 0);
            OnCompleteSwipe();
            // currentPanel.gameBase?.OnCompletePrev();

            var retryTargetPanel = nextPanel;
            retryTargetPanel.bLoaded = false;

            gameListIndex--;
            if (this.gameListProperty.bPreloadTimelineNextGame == true)
            {
                await InitGameToPanel(prevPanel, gameListIndex - 1);

                prevPanel.bLoaded = true;
                // HideLoading();
                prevPanel.gameBase?.gameObject.SetActive(true);
                dcUtil.LogWarning("게임 로드 완료");
            }

            dcUtil.LogWarning("OnRetry() 시작");
            // nextPanel.bLoaded = false;
            try
            {
                await retryTargetPanel.gameBase?.OnRetry();
            }
            catch (Exception e)
            {
                dcUtil.LogError($"이전패널 초기화 에러 - {retryTargetPanel?.gameBase?.GetGameName()}");
            }
            dcUtil.LogWarning("OnRetry() 완료");

            retryTargetPanel.bLoaded = true;

            // if(seqSwipe != null) {
            //     dcUtil.LogWarning("스와이프 재진행");
            //     seqSwipe.Play();
            //     seqSwipe = null;
            // }

            dcUtil.LogWarning("종료");
        }

        public void SetPanelPos(float offsetY)
        {
            prevPanel.transform.localPosition = new Vector3(0, screenHeight * 1 + offsetY, 0);
            currentPanel.transform.localPosition = new Vector3(0, 0 + offsetY, 0);
            nextPanel.transform.localPosition = new Vector3(0, screenHeight * -1 + offsetY, 0);

            // 프리로드시에만 다음 게임을 미리 보여준다.
            if (gameListProperty.bPreloadTimelineNextGame == true)
            {
                nextPanel.gameBase?.gameObject.SetActive(offsetY > 0f);
                prevPanel.gameBase?.gameObject.SetActive(offsetY < 0f);
            }
        }

        public void ResetPosition()
        {
            prevPanel.transform.DOLocalMoveY(screenHeight * 1, 0.1f).SetUpdate(true);
            currentPanel.transform.DOLocalMoveY(0, 0.1f).OnComplete(() =>
            {
                // Time.timeScale = 1f;
                this.currentPanel.gameBase.OnSwipeCancel();
            }).SetUpdate(true);
            nextPanel.transform.DOLocalMoveY(screenHeight * -1, 0.1f).SetUpdate(true);

            nextPanel.gameBase?.gameObject.SetActive(false);
            prevPanel.gameBase?.gameObject.SetActive(false);

            if (currentPanel.gameBase != null && swipeLock == true)
                touchInput.AddListener(currentPanel.gameBase.gameObject);

            bTouchBegin = false;
        }

        Vector3 touchBeginPos;
        Vector3 touchLastPos;
        DateTime touchBeginTime;
        public void OnTouchDown(BF.TouchInfo info)
        {
            if (GameInfo.Instance.GetShortsMode() != ShortsModeType.Timeline) return;
            if (currentPanel?.gameBase?.IsActiveBtnSwipeLock() ?? false) return;

            if (EventSystem.current?.currentSelectedGameObject != null)
                return;

            TouchDown();
        }
        public void OnTouchMove(BF.TouchInfo info)
        {
            if (GameInfo.Instance.GetShortsMode() != ShortsModeType.Timeline) return;
            if (currentPanel?.gameBase?.IsActiveBtnSwipeLock() ?? false) return;

            TouchMove();
        }
        public void OnTouchUp(BF.TouchInfo info)
        {
            if (GameInfo.Instance.GetShortsMode() != ShortsModeType.Timeline) return;
            if (currentPanel?.gameBase?.IsActiveBtnSwipeLock() ?? false) return;

            TouchUp();
        }

        bool bTouchBegin = false;
        float prevTouchDownTimeScale = 1f;
        public void TouchDown()
        {
            if (bPause == true) return;
            if (GameInfo.Instance.GetShortsMode() != ShortsModeType.Timeline) return;
            if (bShowTutorialPopup == true) return;
            if (GameInfo.Instance.isOnRewardAd || GameInfo.Instance.isOnInterstitial) return;
            if (IsLoading() == true) return;

            touchBeginPos = Input.mousePosition;
            touchBeginTime = DateTime.Now;
            bTouchBegin = true;

            prevTouchDownTimeScale = Time.timeScale;

            if (Time.timeScale > 0f)
            {
                Time.timeScale = 0f;
                this.currentPanel?.gameBase?.OnSwipeBegin();
            }
        }
        public void TouchMove()
        {
            if (bPause == true) return;
            if (GameInfo.Instance.GetShortsMode() != ShortsModeType.Timeline) return;
            if (GameInfo.Instance.isOnRewardAd || GameInfo.Instance.isOnInterstitial) return;

            if (bTouchBegin == false) return;
            // if(Time.timeScale > 0f) {
            //     Time.timeScale = 0f;
            //     this.currentPanel.gameBase.OnSwipeBegin();
            // }
            if (bShowTutorialPopup == true) return;

            var fixedPos = Input.mousePosition - touchBeginPos;
            SetPanelPos(fixedPos.y);
            // dcUtil.Log(fixedPos);
            UpdateNextPanelOnSwipe();
        }
        public void TouchUp()
        {
            if (bPause == true) return;
            if (GameInfo.Instance.GetShortsMode() != ShortsModeType.Timeline) return;
            if (GameInfo.Instance.isOnRewardAd || GameInfo.Instance.isOnInterstitial) return;

            if (bTouchBegin == false) return;
            touchLastPos = Input.mousePosition;
            ConfirmSwipe();
            bTouchBegin = false;
        }

        public void SetSwipeActive(bool active)
        {
            if (active)
            {
                touchInput.AddListener(gameObject);
            }
            else
            {
                touchInput.RemoveListener(gameObject);
            }
        }

        public void ConfirmSwipe()
        {
            var vec = touchLastPos - touchBeginPos;
            var length = vec.magnitude;
            var dir = vec.normalized;
            if (length < FastDragLength)
            {
                Time.timeScale = prevTouchDownTimeScale;
                // ResetPosition();
                return;
            }

            if (seqSwipe != null)
            {
                Time.timeScale = prevTouchDownTimeScale;
                return;
            }

            if (GameInfo.Instance.IsTutorial == false && GetCurrentGameBase().GetGameState() == GameState.Playing)
            {
                bool isUseHeart = true;
                isUseHeart &= HeartManager.Instance.GetTicketType(GetCurrentGameBase().gameBaseProperty.type) == TicketType.Heart;
                if (HeartManager.Instance.IsInfiniteHeartActive()) isUseHeart = false;
                ShortsUIManager.Instance.ShowPopupYesNo(GetCurrentGameBase().gameBaseProperty.uiType, dcUtil.GetLocalizedString("Common", "UI_SWIPE_NEXTGAME_DESC"), () =>
                {
                    GetCurrentGameBase().ConfirmSwipe(() =>
                    {
                        EventLog.GameEnd(LogEventGamePlayResult.Quit); 
                        OnFastSwipeType();
                    }, () =>
                    {
                        ResetPosition();
                    });
                    if (isUseHeart)
                    {
                        HeartManager.Instance.ConsumeHeart(GetCurrentGameBase().gameBaseProperty.type);
                    }
                }, () =>
                {
                    ResetPosition();
                }, isUseHeart);
            }
            else
            {
                CheckSwipe();
            }
        }

        public void CheckSwipe()
        {
            dcUtil.LogWarning($"[스와이프 이슈 확인] - {touchBeginTime}, {dcUtil.GetElapseTime(touchBeginTime)}");
            if (dcUtil.GetElapseTime(touchBeginTime) <= FastDragTime)
            {
                OnFastSwipeType();
            }
            else
            {
                OnSlowSwipeType();
            }
        }

        public void OnFastSwipeType()
        {
            var vec = touchLastPos - touchBeginPos;
            var length = vec.magnitude;
            var dir = vec.normalized;
            if (length > FastDragLength)
            {
                if (dir.y > 0)
                {
                    OnNext();
                }
                else
                {
                    OnPrev();
                }
            }
            else
            {
                dcUtil.LogWarning($"[스와이프 이슈 확인] length = {length} <= {FastDragLength}, {Input.mousePosition.x},{Input.mousePosition.y},{Input.mousePosition.z} - {touchBeginPos.x},{touchBeginPos.y},{touchBeginPos.z}");
                ResetPosition();
            }
        }
        public void OnSlowSwipeType()
        {
            var vec = touchLastPos - touchBeginPos;
            var length = vec.magnitude;
            var dir = vec.normalized;
            if (length > DragLength)
            {
                if (dir.y > 0)
                {
                    OnNext();
                }
                else
                {
                    OnPrev();
                }
            }
            else
            {
                ResetPosition();
            }
        }

        public void UpdateNextPanelOnSwipe()
        {
            var vec = Input.mousePosition - touchBeginPos;
            var length = vec.magnitude;
            var dir = vec.normalized;
            if (length > DragLength)
            {
                if (dir.y > 0)
                {
                    // OnNext();
                    if (updatedPanel != nextPanel && Mathf.Abs(nextPanel.transform.localPosition.y) < Screen.height * 0.5f)
                    {
                        UpdateLight(nextPanel);
                        updatedPanel = nextPanel;
                    }
                    else if (updatedPanel != currentPanel && Mathf.Abs(currentPanel.transform.localPosition.y) < Screen.height * 0.5f)
                    {
                        UpdateLight(currentPanel);
                        updatedPanel = currentPanel;
                    }
                }
                else
                {
                    if (updatedPanel != prevPanel && Mathf.Abs(prevPanel.transform.localPosition.y) < Screen.height * 0.5f)
                    {
                        UpdateLight(prevPanel);
                        updatedPanel = prevPanel;
                    }
                    else if (updatedPanel != currentPanel && Mathf.Abs(currentPanel.transform.localPosition.y) < Screen.height * 0.5f)
                    {
                        UpdateLight(currentPanel);
                        updatedPanel = currentPanel;
                    }
                }
            }
        }

        public void ShowTutorialPopup()
        {
            bShowTutorialPopup = true;
        }

        public void HideTutorialPopup()
        {
            bShowTutorialPopup = false;
        }

        public void OnGameStart()
        {
            // ShortsUIManager.Instance.ShowSwipeLockButton();
            if (GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline)
            {
                GameBase gameBase = currentPanel.gameBase;
                if (gameBase != null)
                {
                    touchInput.AddListener(gameBase.gameObject);
                }
            }
        }

        void OnApplicationPause(bool pause)
        {
            if (bInited == false) return;

            if (pause)
            {
                if (IsPlaying() == true && !GameInfo.Instance.IsOnPurchasing && !GameInfo.Instance.isOnRewardAd && !GameInfo.Instance.isOnInterstitial)
                {
                    Pause();
                }
            }
            // else
            // {
            //     if (!GameInfo.Instance.IsOnPurchasing && !GameInfo.Instance.isOnInterstitial && !GameInfo.Instance.isOnRewardAd)
            //     {
            //         AdManager.Instance.ShowResumeInterstitial(null);
            //     }
            // }
        }

        public void OnResume()
        {
            Time.timeScale = 1f;
            bPause = false;
            touchInput.gameObject.SetActive(true);
        }

        public void Pause()
        {
            ShortsUIManager.Instance?.ShowPausePopup();
            Time.timeScale = 0f;
            bPause = true;
            touchInput.gameObject.SetActive(false);
        }

        public void SetActiveTouchInput(bool active)
        {
            touchInput.gameObject.SetActive(active);
        }

        public bool GetPauseFlag()
        {
            return bPause;
        }
    }

    #region 타임라인 리스트
    public partial class MainController : MonoSingleton<MainController>
    {
        void MakeAvailableGameList()
        {
            availableGameList = new();
            // foreach (var game in gameListProperty.list)
            // {
            //     if (game != null && game.prefabRef != null)
            //         availableGameList.Add(game);
            // }

            foreach (var row in gameListProperty.beginList.rows)
            {
                var game = gameListProperty.list.Find(x => (int)x.type == row.ID);
                if (game != null && game.prefabRef != null)
                    availableGameList.Add(game);
            }

            foreach (var game in gameListProperty.list)
            {
                if (availableGameList.Contains(game) == true) continue;

                if (game != null && game.prefabRef != null)
                    availableGameList.Add(game);
            }



            // var beginList = gameListProperty.beginList.rows.Select(x=>x.ID).ToList();

            // // var beginList = gameListProperty.beginList.rows.ToList();
            // availableGameList.Sort((a,b)=>beginList.Contains((int)a.type) == false ? beginList.Count : beginList.FindIndex(x=>x==(int)a.type) - beginList.FindIndex(x=>x==(int)b.type));
        }
        // 타임라인 처음 시작할 때의 게임 리스트 생성
        void MakeBeginList()
        {
            List<GameType> list = null;
            if (gameListProperty.bTestList)
            {
                list = gameListProperty.testList;
            }
            else
            {
                list = new();
                foreach (var row in gameListProperty.beginList.rows)
                {
                    var game = availableGameList.Find(x => x.type == (GameType)row.ID);
                    if (game != null)
                    {
                        list.Add(game.type);
                    }
                }
            }

            int currentCount = gameList.Count(x => x.type < GameType.Promotion_Page || x.type > GameType.Promotion_End);

            foreach (var v in list)
            {
                var game = availableGameList.Find(x => x.type == v);
                if (game != null && game.prefabRef != null)
                {
                    if (currentCount > 0 && currentCount % 6 == 0)
                    {
                        gameList.Add(gameListProperty.promotionPage);
                    }

                    gameList.Add(game);
                    currentCount++;
                }
            }
        }
        /** 타임라인 모드에서 사용할 게임리스트 생성
            1	취향 저격	내가 많이 하는 것에 맞추다.	2개	가장 점수가 높은 게임 순으로 2개를 가져온다.
            2	취향 저격	나의 성별에 맞춘다	2개	나의 성별에 맞는 게임중 랜덤으로 2개를 가져온다.
            3	탐색	내가 많이 하는 장르에 맞추다 1	2개	장르중 점수가 높은 장르 2개를 랜덤으로 가져온다.
            4	탐색	내가 많이 하는 장르에 맞추다 2	2개	장르중 점수가 차등인 장르 2개를 랜덤으로 가져온다.
            5	탐색	완전 랜덤의 게임을 만나다	2개	모든 게임에서 완전 랜덤으로 2개를 가져온다.
            6	탐색	새로운 게임을 만나게 한다.	2개	플레이이력이 없는 게임을 2개 랜덤으로 가져온다. 더 이상 없을 경우 다음 조건으로 간다.
            7	채워주기	다양성을 느끼게 한다.	2개	5번에 해당이 없을 경우, 하위 점수의 게임 10개에서 2개를 랜덤하게 가져온다.
         */
        void MakeTimelineList()
        {
            if (Shorts.GameInfo.Instance.tutorialSwipeCompleted.Value == false || gameListProperty.bTestList == true)
            {
                MakeBeginList();
                return;
            }


            // List<GameBaseProperty> tempGameList = availableGameList.ToList();
            List<GameBaseProperty> newList = new();
            int currentCount = gameList.Count(x => x.type < GameType.Promotion_Page || x.type > GameType.Promotion_End);

            // 1. 내가 많이 하는 것에 맞추다. 2개
            List<(GameBaseProperty game, int count)> gamePointList = availableGameList.Where(x => x.prefabRef != null && x.icon != null).Select(x => (x, GameInfo.Instance.GetGamePlayPoint(x.type))).ToList();
            if (gamePointList.Count > 0)
            {
                gamePointList.Sort((a, b) => b.count.CompareTo(a.count));
                newList.AddRange(gamePointList.Select(x => x.game).Take(2));
                gamePointList.RemoveRange(0, 2);
            }

            dcUtil.Log($"1. 내가 많이 하는 것에 맞추다. 2개\n{String.Join("\n", newList.Select(x => x.type.ToString()).ToList())}\n");

            // Top6 를 추가한다.
            for (var i = 0; i < 6; ++i)
            {
                if (gameListProperty.beginList.rows.Count() < i)
                    break;
                var gameID = gameListProperty.beginList.rows[i].ID;
                var game = availableGameList.Find(x => x.type == (GameType)gameID);
                if (game != null && newList.Contains(game) == false)
                    newList.Add(game);
            }
            dcUtil.Log($"New - Top6를 추가한다.\n{String.Join("\n", newList.Select(x => x.type.ToString()).ToList())}\n");

            // 2. 나의 성별에 맞춘다 3개
            var genderType = GameInfo.Instance.GetGenderType();
            // if(genderType != GameGenderType.NA) {
            var genderGameList = gamePointList.Where(x => x.game.gender == genderType || x.game.gender == GameGenderType.NA).ToList();
            genderGameList.Shuffle();
            var takeList = genderGameList.Select(x => x.game).Take(3);
            newList.AddRange(takeList);
            // }

            dcUtil.Log($"2. 나의 성별에 맞춘다 2개 - {genderType}\n{String.Join("\n", newList.Select(x => x.type.ToString()).ToList())}\n");

            // 3. 내가 많이 하는 장르에 맞추다 1 2개
            // 4. 내가 많이 하는 장르에 맞추다 2 2개
            var genreNames = Enum.GetValues(typeof(GameGenreType1));
            List<(GameGenreType1 genre, int count)> genrePointList = new();
            foreach (GameGenreType1 x in genreNames)
            {
                if (x == GameGenreType1.NA) continue;
                genrePointList.Add(((GameGenreType1)x, GameInfo.Instance.GetGenrePoint((GameGenreType1)x)));
            }
            genrePointList.Sort((a, b) => b.count.CompareTo(a.count));
            GameGenreType1 genreTop1 = GameGenreType1.NA, genreTop2 = GameGenreType1.NA;
            // 내가 좋아하는 장르 1,2 를 뽑는다.
            if (genrePointList.Count > 0) genreTop1 = genrePointList[0].genre;
            if (genrePointList.Count > 1) genreTop2 = genrePointList[1].genre;

            dcUtil.Log($"내 장르 - {genreTop1}, {genreTop2}");

            var genreList1 = gamePointList.Where(x => newList.Contains(x.game) == false && x.game.genre1 == genreTop1).Select(x => x.game).ToList();
            var genreList2 = gamePointList.Where(x => newList.Contains(x.game) == false && x.game.genre1 == genreTop2).Select(x => x.game).ToList();

            for (int i = 0; i < 1; i++)
            {
                if (genreList1.Count == 0)
                    break;
                newList.Add(genreList1.RandomSlice());
            }
            dcUtil.Log($"3. 내가 많이 하는 장르에 맞추다 1 2개\n{String.Join("\n", newList.Select(x => x.type.ToString()).ToList())}\n");
            for (int i = 0; i < 1; i++)
            {
                if (genreList2.Count == 0)
                    break;
                newList.Add(genreList2.RandomSlice());
            }
            dcUtil.Log($"4. 내가 많이 하는 장르에 맞추다 2 2개\n{String.Join("\n", newList.Select(x => x.type.ToString()).ToList())}\n");

            // 6	점수순	점수 순서대로 노출	?	나머지 게임 중 점수순으로 리스팅
            gamePointList.Sort((a, b) => b.count - a.count);
            var notExistList = gamePointList.Where(x => newList.Contains(x.game) == false).Select(x => x.game).ToList();
            newList.AddRange(notExistList);

            dcUtil.Log($"6. 나머지 게임 중 점수순으로 리스팅\n{String.Join("\n", newList.Select(x => x.type.ToString()).ToList())}\n");

            // 7	게임순	최초 게임순서대로 나머지 게임을 리스팅한다.	?	나머지 게임 중 게임순서대로 리스팅
            gamePointList.Sort((a, b) => a.game.type - b.game.type);
            notExistList = gamePointList.Where(x => newList.Contains(x.game) == false).Select(x => x.game).ToList();
            newList.AddRange(notExistList);

            dcUtil.Log($"7. 나머지 게임 중 게임순서대로 리스팅\n{String.Join("\n", newList.Select(x => x.type.ToString()).ToList())}\n");



            // 5. 완전 랜덤의 게임을 만나다 2개
            // var notExistList = gamePointList.Where(x => newList.Contains(x.game) == false).Select(x => x.game).ToList();
            // for (int i = 0; i < 1; i++)
            // {
            //     if (notExistList.Count == 0)
            //         break;
            //     newList.Add(notExistList.RandomSlice());
            // }
            // dcUtil.Log($"5. 완전 랜덤의 게임을 만나다 2개\n{String.Join("\n", newList.Select(x => x.type.ToString()).ToList())}\n");

            // 6. 새로운 게임을 만나게 한다. 2개
            // 7. 다양성을 느끼게 한다. 2개
            // var newGameList = notExistList.Where(x => GameInfo.Instance.GetGamePlayPoint(x.type) == 0).ToList();
            // if (newGameList.Count > 0)
            // {
            //     for (int i = 0; i < 5; i++)
            //     {
            //         if (newGameList.Count == 0)
            //             break;
            //         newList.Add(newGameList.RandomSlice());
            //     }
            //     dcUtil.Log($"6. 새로운 게임을 만나게 한다. 2개\n{String.Join("\n", newList.Select(x => x.type.ToString()).ToList())}\n");
            // }
            // else
            // {
            //     gamePointList.Sort((a, b) => a.count - b.count);
            //     newList.AddRange(gamePointList.Where(x => newList.Contains(x.game) == false).Select(x => x.game).Take(3));
            //     dcUtil.Log($"7. 다양성을 느끼게 한다. 2개\n{String.Join("\n", newList.Select(x => x.type.ToString()).ToList())}\n");
            // }

            foreach (var type in newList)
            {

                if (currentCount > 0 && currentCount % 6 == 0)
                {
                    gameList.Add(gameListProperty.promotionPage);
                }

                gameList.Add(type);
                currentCount++;
            }

            while (gameList.Count > 100)
            {
                gameList.RemoveAt(0);
                gameListIndex--;
            }


            // dcUtil.Log($"\n{String.Join("\n", gameList.Select(x=>x.ToString()).ToList())}");
        }

        void MakeBeginListWithGame3()
        {
            List<GameType> list = null;
            if (gameListProperty.bTestList)
            {
                list = gameListProperty.testList;
            }
            else
            {
                list = new();
                foreach (var row in gameListProperty.timelineGame3List.rows)
                {
                    var arr = new int[] { row.game_1, row.game_2, row.game_3 };
                    foreach (var id in arr)
                    {
                        var game = availableGameList.Find(x => x.type == (GameType)id);
                        if (game != null)
                        {
                            list.Add(game.type);
                        }
                    }
                }
            }

            int currentCount = gameList.Count(x => x.type < GameType.Promotion_Page || x.type > GameType.Promotion_End);

            foreach (var v in list)
            {
                var game = availableGameList.Find(x => x.type == v);
                if (game != null && game.prefabRef != null)
                {
                    if (currentCount > 0 && currentCount % 6 == 0)
                    {
                        gameList.Add(gameListProperty.promotionPage);
                    }

                    gameList.Add(game);
                    currentCount++;
                }
            }
        }

        void MakeTimelineListWithGame3()
        {
            if (Shorts.GameInfo.Instance.tutorialSwipeCompleted.Value == false || gameListProperty.bTestList == true)
            {
                // MakeBeginList();
                MakeBeginListWithGame3();
                return;
            }


            // 최근플레이, 많이플레이, 추천 게임을 뽑아서 앞쪽으로 추가해주고 나머지를 순서대로해서 리스트를 채워준다.
            List<GameBaseProperty> excetionList = new();

            GameBaseProperty recentlyGame = null;
            GameBaseProperty playALotGame = null;

            // 최근플레이 게임을 뽑아서 추가해준다.
            if (GameInfo.Instance.LastPlayGameId.Value > 0)
            {
                recentlyGame = MainController.Instance.availableGameList.Find(x => (int)x.type == GameInfo.Instance.LastPlayGameId.Value);
                excetionList.Add(recentlyGame);
            }

            if (true)
            { // GameListType.PlayALot
                var list = MainController.Instance.availableGameList.Where(x => x.PlayCount > 0).OrderByDescending(x => x.PlayCount).ToList();
                foreach (var p in list)
                {
                    if (excetionList.Contains(p) == true) continue;
                    playALotGame = p;
                    break;
                }
            }

            if (true)
            {  // game3 리스트를 이용해 타임라인 리스트를 만들어준다.
                List<GameType> newList = new();
                var list = gameListProperty.timelineGame3List.rows.ToList();
                if (recentlyGame != null)
                {
                    var data = list.Find(x => x.game_1 == (int)recentlyGame.type || x.game_2 == (int)recentlyGame.type || x.game_3 == (int)recentlyGame.type);
                    if (data != null)
                    {
                        newList.Add((GameType)data.game_1);
                        newList.Add((GameType)data.game_2);
                        newList.Add((GameType)data.game_3);
                        list.Remove(data);
                    }
                }
                if (playALotGame != null)
                {
                    var data = list.Find(x => x.game_1 == (int)playALotGame.type || x.game_2 == (int)playALotGame.type || x.game_3 == (int)playALotGame.type);
                    if (data != null)
                    {
                        newList.Add((GameType)data.game_1);
                        newList.Add((GameType)data.game_2);
                        newList.Add((GameType)data.game_3);
                        list.Remove(data);
                    }
                }

                foreach (var data in list)
                {
                    newList.Add((GameType)data.game_1);
                    newList.Add((GameType)data.game_2);
                    newList.Add((GameType)data.game_3);
                }

                int currentCount = gameList.Count(x => x.type < GameType.Promotion_Page || x.type > GameType.Promotion_End);

                foreach (var v in newList)
                {
                    var game = availableGameList.Find(x => x.type == v);
                    if (game != null && game.prefabRef != null)
                    {
                        if (currentCount > 0 && currentCount % 6 == 0)
                        {
                            gameList.Add(gameListProperty.promotionPage);
                        }

                        gameList.Add(game);
                        currentCount++;
                    }
                }
            }
        }

        public async Task ShowInterstitialPage()
        {
            if (GameInfo.Instance.GetNoAdsState() == true) return;

            var remainTime = dcUtil.GetRemainTime(timeInterstitial);
            // dcUtil.Log($"remainTime = {remainTime}");
            if (remainTime > 0) return;
            gameListProperty.promotionInterstitial.prefabRef.InstantiateAsync(ShortsUIManager.Instance.transform);
            timeInterstitial = dcUtil.GetLocalTimeAfter(gameListProperty.intervalInterstitial);
        }
        public void HideInterstitialPage(GameBase gameBase)
        {
            gameListProperty.promotionInterstitial.prefabRef.ReleaseInstance(gameBase.gameObject);
        }

    }   // class MainController
    #endregion


    #region 상점 관련
    public partial class MainController : MonoSingleton<MainController>
    {

        public void OnBuyNoAds()
        {
            GameInfo.Instance.PurchaseNoAds = true;
            ShortsUIManager.Instance.UpdateSafeArea();
            ShortsUIManager.Instance.HideBannerArea();
            GameInfo.Instance.Save();

            foreach (var gamePanel in panels)
            {
                if (gamePanel.gameBase == null) continue;
                gamePanel.gameBase.ApplySafeArea();
                if (gamePanel.gameBase.uiTimeline != null)
                {
                    ShortsUIManager.Instance.ApplySafeAreaPosition(gamePanel.gameBase.uiTimeline.GetComponent<RectTransform>());
                    gamePanel.gameBase.uiTimeline.HideNoAdsButton();
                }
            }
        }

    }   // class MainController
    #endregion

}
