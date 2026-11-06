using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Threading.Tasks;
using System;
using MakePizza;
using UnityEngine.Localization.Settings;
using UnityEngine.AddressableAssets;
using MiniGameUtils;
using DropAway;

namespace Shorts
{
    public class ShortsUIManager : MonoSingleton<ShortsUIManager>
    {
        [SerializeField] private RectTransform safeAreaRect;
        [SerializeField] public UILoading loading;
        [SerializeField] private RectTransform panelOverUI;
        public UITop top;
        public UITimeline timeline;
        public UITimeline prefabTimeline;
        public UIMyGame myGame;
        public UIShop shop;
        public UISetting setting;
        public UIMyGameCommon myGameCommon;
        public UIChannel channel;
        public UIChannel channel_endless;
        public UIChannel channel_stage;
        public UIPause pause;
        public RectTransform panelPopupLayer;
        public UIPopupConfirm popupConfirm;
        public UITutorialPopup popupTutorial;
        public GameObject prefabReviewPopup;
        public GameObject bannerArea;
        public Transform tutorialSwipeParent;

        public PopupUIs popupUIs;

        public UIShopPopup popupShop;
        [SerializeField] private Button btnLock;
        public bool IsActiveBtnSwipeLock() => btnLock.gameObject.activeSelf;
        public UIEffectController uiEffectController;

        public bool bNeedBannerArea => GameInfo.Instance.GetNoAdsState() == false;
        // public bool bNeedBannerArea => false;

        [SerializeField] private UIThemePropertyList themeList;
        public UIThemeProperty GetThemeProperty(CommonUIType type) => themeList.list[(int)(type - 1)];

        [SerializeField] private Transform panelNeedResourceLayer;
        [SerializeField] private List<PanelbyUIType> needResourcePanels;

        [SerializeField] private Stack<ShortsPageType> pageStack = new();

        void Start()
        {
            ApplySafeAreaPosition(safeAreaRect);
        }

        public void ApplySafeAreaPosition(RectTransform rt, float minBottomSpace = 0f)
        {
            dcUtil.ApplySafeAreaPosition(rt, bNeedBannerArea, minBottomSpace);
        }

        [Button]
        public void UpdateSafeArea()
        {
            ApplySafeAreaPosition(safeAreaRect);
        }

        public void UpdateGamebaseSafeArea()
        {
            foreach (var gameBase in MainController.Instance.GetAllGameBases())
            {
                ApplySafeAreaPosition(gameBase.uiTimeline.GetComponent<RectTransform>());
            }
        }

        public async Task ShowIntro()
        {
            await loading.ShowIntro();
        }

        public async Task ShowLoading(List<Func<Task>> tasks, bool bNeedEventLog = false)
        {
            await loading.ShowLoading(tasks, bNeedEventLog);
        }

        public async Task ShowLoading(Func<Task> task, bool bNeedEventLog = false)
        {
            await loading.ShowLoading(new List<Func<Task>> { task }, bNeedEventLog);
        }

        public void RegistLoadingTask(Func<Task> task)
        {
            loading.RegisterInitializeTask(task);
        }

        public void ShowTimeline(GameBaseProperty gameBaseProperty, ShortsModeType shortsMode)
        {
            timeline.Show(gameBaseProperty, shortsMode);
            if (bNeedBannerArea)
                ShowBannerArea();

            GameInfo.Instance.SetShortsMode(shortsMode);

            // popupTutorial.Show(MainController.Instance.currentPanel.gameBase);
        }
        public void HideTimeline()
        {
            timeline.gameObject.SetActive(false);
        }

        public void AttachTimelineToPanel(GameBase gameBase, ShortsModeType shortsMode)
        {
            var timeline = Instantiate(prefabTimeline, gameBase.transform);
            timeline.Show(gameBase.gameBaseProperty, shortsMode);
            if (bNeedBannerArea)
                ShowBannerArea();

            ApplySafeAreaPosition(timeline.GetComponent<RectTransform>(), 100);

            gameBase.uiTimeline = timeline;
            this.timeline = timeline;

            // timeline.transform.SetParent(panel, false);
        }

        public void ShowChannel(GameBaseProperty gameBaseProperty)
        {
            if(gameBaseProperty.IsStage()) {
                channel = channel_stage;
            } else {
                channel = channel_endless;
            }
            channel.Show(gameBaseProperty);
            GameInfo.Instance.SetShortsMode(ShortsModeType.Channel);
            MainController.Instance.DeactiveAllGame();
            PushPage(ShortsPageType.Channel);
        }
        public void HideChannel()
        {
            channel.gameObject.SetActive(false);
        }

        public async void ShowMyGamePage()
        {
            ShowMyGame();
            ShortsUIManager.Instance.myGameCommon.Show();
            MainController.Instance.DeactiveAllGame();
            await MainController.Instance.ReleaseAllGames();
            PushPage(ShortsPageType.MyGame);

            if(GameInfo.Instance.ShowFirstResultBanner.Value == true && GameInfo.Instance.TotalPlayCount.Value > 0)
                GameInfo.Instance.ShowFirstResultBanner.Value = false;
        }
        public void ShowMyGame()
        {
            myGame.Show();
        }
        public void HideMyGame()
        {
            myGame.gameObject.SetActive(false);
        }

        public void ShowMyGameCommon()
        {
            myGameCommon.Show();
        }
        public void HideMyGameCommon()
        {
            myGameCommon.gameObject.SetActive(false);
        }

        public void ShowShop()
        {
            shop.Show();
            PushPage(ShortsPageType.Shop);
        }
        public void HideShop()
        {
            shop.gameObject.SetActive(false);
        }
        public void ShowSetting()
        {
            setting.Show();
            PushPage(ShortsPageType.Setting);
        }
        public void HideSetting()
        {
            setting.gameObject.SetActive(false);
        }

        public void ShowBannerArea()
        {
            bannerArea.SetActive(false);
        }
        public void HideBannerArea()
        {
            bannerArea.SetActive(false);
        }

        public void ShowSwipeLockButton()
        {
            btnLock.gameObject.SetActive(GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline);
        }
        public void HideSwipeLockButton()
        {
            btnLock.gameObject.SetActive(false);
        }

        public void ShowPausePopup()
        {
            pause.Show(MainController.Instance.GetCurrentGameBaseProperty().uiType);
        }
        public void ShowPopupYesNo(CommonUIType uiType, string desc, UnityAction cbOk, UnityAction cbCancel, bool isShowHeart = false)
        {
            popupConfirm.Show(desc, uiType, UIPopupConfirmType.YesNo, cbOk, cbCancel, isShowHeart);
        }
        public void ShowPopupNotice(CommonUIType uiType, string desc, UnityAction cbOk)
        {
            popupConfirm.Show(desc, uiType, UIPopupConfirmType.Confirm, cbOk, null);
        }

        public void ShowNeedResourcePanel(CommonUIType uiType, GameType gameType, Action onRefill = null)
        {
            var panel = needResourcePanels.Find(x => x.uiType == uiType);
            if(panel != null)
            {
                panel.panel.SetActive(true);
                panel.panel.GetComponent<UIGameNeedResourcePanel>().SetOnRefill(onRefill);
                panel.panel.GetComponent<UIGameNeedResourcePanel>().Show(gameType);
            }
        }

        public void ClearPageStack()
        {
            pageStack.Clear();
        }
        public void PushPage(ShortsPageType page)
        {
            pageStack.Push(page);
        }
        public ShortsPageType PopPage()
        {
            if (pageStack.Count == 0)
                return ShortsPageType.NA;

            var page = pageStack.Pop();
            return page;
        }
        public bool HasMyGamePageInPageStack()
        {
            return pageStack.Contains(ShortsPageType.MyGame);
        }
        public void ToastMessage(string msg, Vector3 position)
        {
            var obj = ObjectManager.Instance.ActivateObject("ToastMessage", position, 1f, 1f, panelOverUI).GetComponent<ToastMsg>();
            if (obj != null)
            {
                obj.text.text = msg;
            }
        }
        public void ToastMessage(string msg)
        {
            var obj = ObjectManager.Instance.ActivateObject("ToastMessage", new Vector3(Screen.width * 0.5f, Screen.height * 0.5f), 1f, 1f, panelOverUI).GetComponent<ToastMsg>();
            if (obj != null)
            {
                obj.text.text = msg;
            }
        }

        public async Task<GameObject> InitPopupToPanel(Transform panel, AssetReferenceGameObject prefabRef)
        {
            var handle = prefabRef.InstantiateAsync(panel.transform);
            await handle.Task;
            var popup = handle.Result;
            popup.transform.localScale = Vector3.one;
            return popup;
        }

        public async Task<GameObject> InitPopupToAttendance(Transform panel, AssetReferenceGameObject prefabRef)
        {
            var handle = prefabRef.InstantiateAsync(panel.transform);
            await handle.Task;
            var popup = handle.Result;
            popup.transform.localScale = Vector3.one;
            popup.transform.SetAsFirstSibling();

            return popup;

            
        }

        public void InitPopupToShop(Transform panel, GameObject prefab)
        {
            var handle = Instantiate(prefab, panel.transform);
            handle.transform.localScale = Vector3.one;

            var shop = handle.GetComponent<UIShopPopup>();
            if (shop != null)
            {
                shop.Show();
            }
        }

        public void OpenPopupShop()
        {
            InitPopupToShop(panelOverUI, popupShop.gameObject);
        }

        public void OpenPopupOnNoCoin() {
            if(GameInfo.Instance.ShownNoCoinPopupCount % 2 == 0) {
                popupUIs.OpenUIPopupBuyBestPack();
            } else {
                OpenPopupShop();
            }
            GameInfo.Instance.ShownNoCoinPopupCount++;
        }

        #if UNITY_EDITOR
        [Button]
        #endif
        public async Task OpenPopupNoAds()
        {
            var popup = await InitPopupToPanel(panelOverUI, MainController.Instance.gameListProperty.promotionNoAds.prefabRef);
            var promotion = popup.GetComponent<PromotionNoAds>();
            if (promotion != null) {
                promotion.Show(true);
            }
        }

        #if UNITY_EDITOR
        [Button]
        #endif
        public async Task OpenPopupPremiumPack()
        {
            var popup = await InitPopupToPanel(panelOverUI, MainController.Instance.gameListProperty.promotionPremiumPack.prefabRef);
            var promotion = popup.GetComponent<PromotionPremiumPack>();
            if (promotion != null)
                promotion.Show(true);
        }

        #if UNITY_EDITOR
        [Button]
        #endif
        public async Task OpenPopupRewardAds()
        {
            var popup = await InitPopupToPanel(panelOverUI, MainController.Instance.gameListProperty.promotionRewardAds.prefabRef);
            var promotion = popup.GetComponent<PromotionRewardAds>();
            if (promotion != null)
                promotion.Show(true);
        }

        #if UNITY_EDITOR
        [Button]
        #endif
        public async Task OpenPopupAttendance()
        {
            var popup = await InitPopupToAttendance(panelOverUI, MainController.Instance.gameListProperty.promotionAttendance.prefabRef);
            var promotion = popup.GetComponent<PromotionAttendance>();
            if (promotion != null)
                promotion.Show(true);
        }

        public void ClosePromotion()
        {
            if(myGame.gameObject.activeSelf == true) {
                myGame.Show(true);
            } else
            if (GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline)
            {
                MainController.Instance.ActiveTimelineGame();
            }
            else
            {
                MainController.Instance.ActiveChannelGame();
            }
        }

        public void ShowHowToPopup(UnityAction callback)
        {
            if (GameInfo.Instance.tutorialSwipeCompleted.Value == false && GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline)
                return;


            dcUtil.Log();
            if (GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline)
                popupTutorial.Show(MainController.Instance.GetTimelineGameBase(), callback);
            else if (GameInfo.Instance.GetShortsMode() == ShortsModeType.Channel)
                popupTutorial.Show(MainController.Instance.GetChannelGameBase(), callback);

            MainController.Instance.ShowTutorialPopup();
        }

        public void HideHowToPopup()
        {
            popupTutorial.OnOK();
        }

        public void ShowUIEffect(EUIEffectType effectType, RectTransform targetRect, Transform attractor,
           UnityAction anyFinished, UnityAction firstFinished, UnityAction lastFinished)
        {
            uiEffectController.PlayParticleEffect(effectType, targetRect, attractor, anyFinished, firstFinished, lastFinished);
        }

        //== 인게임내 골드를 얻을 때 사용(누적) ==
        public void ShowUIEffectCoin(EUIEffectType effectType, RectTransform targetRect, int coin, UnityAction lastFinished, bool IsTwice)
        {
            try
            {
                uiEffectController.PlayParticleEffect(effectType, targetRect, top.imgGold.transform, top.AnyParticleFinishedCoin, () => top.FirstParticleFinishedCoin(coin, IsTwice), lastFinished);
            }
            catch (Exception e)
            {
                Debug.LogError(e);
            }
        }

        //== 상점, 프로모션에서만 사용(누적 제외) == 
        public void ShowUIEffectShopCoin(EUIEffectType effectType, RectTransform targetRect, int coin, UnityAction lastFinished)
        {
            uiEffectController.PlayParticleEffect(effectType, targetRect, top.imgGold.transform, top.AnyParticleFinishedCoin, () => top.FirstParticleFinishedShopCoin(coin), () =>
            {
                lastFinished?.Invoke();

                GameBase gameBase = MainController.Instance.GetCurrentGameBase();

                if(gameBase == null) return;

                if (gameBase.uiContinuePanel != null && gameBase.uiContinuePanel.gameObject.activeSelf)
                {
                    gameBase.uiContinuePanel.Refresh();
                }

                var itemPanels = gameBase.GetComponentsInChildren<UIGameItemPanel>(true);

                if (itemPanels.Length > 0)
                {
                    foreach (var itemPanel in itemPanels)
                    {
                        if (itemPanel.gameObject.activeSelf)
                        {
                            itemPanel.Refresh();
                        }
                    }
                }
            });
        }

        public void ShowUIEffectCoinOverUI(EUIEffectType effectType, RectTransform targetRect, Transform attractor, UnityAction firstAction, UnityAction lastFinished)
        {
            uiEffectController.PlayParticleEffect(effectType, targetRect, top.imgGold.transform, top.AnyParticleFinishedCoin, firstAction, () =>
            {
                lastFinished?.Invoke();
            });
        }

        public void ShowUIEffectHeart(RectTransform targetRect, UnityAction lastFinished)
        {
            try
            {
                uiEffectController.PlayParticleEffect(EUIEffectType.Heart, targetRect, top.imgGold.transform, null, null, lastFinished);
            }
            catch (Exception e)
            {
                Debug.LogError(e);
            }
        }
        public void ShowUIEffectTicket(RectTransform targetRect, UnityAction lastFinished)
        {
            try
            {
                uiEffectController.PlayParticleEffect(EUIEffectType.Ticket, targetRect, top.imgGold.transform, null, null, lastFinished);
            }
            catch (Exception e)
            {
                Debug.LogError(e);
            }
        }

        public void SetParentTopGold(Transform parent)
        {
            top.topGoldObj.transform.SetParent(parent, false);
        }

        public void UpdateGold()
        {
            top.UpdateGold();
        }

        #if UNITY_EDITOR
        [Button]
        #endif
        public async void ShowReviewPopup()
        {
            if(GameInfo.Instance.tutorialSwipeCompleted.Value == false && GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline) return;

            if (GameInfo.Instance.AdPoint < GameInfo.AdPointForReview)
                return;
            if (PlayerPrefs.GetInt("ShowReviewPopup", 0) == 1)
                return;
            var popup = Instantiate(prefabReviewPopup, panelPopupLayer).GetComponent<ReviewPopup.ReviewPopup>();
            if (popup != null)
            {
                MainController.Instance.SetActiveTouchInput(false);
                popup.Show();
                PlayerPrefs.SetInt("ShowReviewPopup", 1);
                while (popup.gameObject.activeSelf == true)
                {
                    await Task.Delay(100);
                }
                Destroy(popup.gameObject);
                MainController.Instance.SetActiveTouchInput(true);
            }
        }

        public void SetPanelOverUIParent(GameObject obj)
        {
            obj.transform.SetParent(panelOverUI);
        }
    }
}