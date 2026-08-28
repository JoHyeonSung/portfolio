using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
using FinalFlow;
using Shorts;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace Shorts
{
    public class UITimeline : MonoBehaviour
    {
        [Header("UI Elements")]
        public Image imgIcon;
        public TextMeshProUGUI txtName;
        public Button btnIcon;
        public Button btnBackToChannel;
        public Button btnNoAds;
        public Button btnHowTo;
        public Button btnHome;

        public UIHoldButton btnLock;
        public bool IsActiveBtnSwipeLock() => btnLock.gameObject.activeSelf;

        public AssetReference guidePopupToChannel;
        public GameObject objGuidePopupToChannel = null;

        public AssetReference guideSwipeOnTimeline;

        [Header("GameBase Property")]
        [SerializeField] private GameBaseProperty gameBaseProperty;
        public GameBaseProperty GameBaseProperty => gameBaseProperty;

        private ShortsModeType shortsMode;

        public void Show(GameBaseProperty gameBaseProperty, ShortsModeType shortsMode)
        {
            gameObject.SetActive(true);
            if (gameBaseProperty != null)
                this.gameBaseProperty = gameBaseProperty;

            txtName.text = this.gameBaseProperty.GetGameName();

            LockBtnSetting(false);
            ShortsUIManager.Instance.top.Show();

            imgIcon.gameObject.SetActive(shortsMode == ShortsModeType.Timeline);
            imgIcon.sprite = this.gameBaseProperty.icon;
            btnBackToChannel.gameObject.SetActive(shortsMode == ShortsModeType.Channel);
            btnHome.gameObject.SetActive(true);
            // if(shortsMode == ShortsModeType.Channel) ShortsUIManager.Instance.HideSwipeLockButton();

            if(shortsMode == ShortsModeType.Timeline)
                ShowSwipeGuideOnTimeline();

            this.shortsMode = shortsMode;

            switch(shortsMode) {
                case ShortsModeType.Timeline: {
                        var rect = btnHome.GetComponent<RectTransform>();
                        rect.anchorMin = new Vector2(0, 0);
                        rect.anchorMax = new Vector2(0, 0);
                        rect.pivot = new Vector2(0, 0);
                        rect.anchoredPosition = new Vector2(24, 24);
                    } break;
                case ShortsModeType.Channel: {
                        var rect = btnHome.GetComponent<RectTransform>();
                        rect.anchorMin = new Vector2(0, 1);
                        rect.anchorMax = new Vector2(0, 1);
                        rect.pivot = new Vector2(0, 1);
                        btnHome.GetComponent<RectTransform>().anchoredPosition = new Vector2(30, -30);
                    } break;
            }

            // if (shortsMode == ShortsModeType.Timeline)
            //     ShortsUIManager.Instance.ClearPageStack();

            btnNoAds.gameObject.SetActive(GameInfo.Instance.GetNoAdsState() == false);

            switch (this.gameBaseProperty.noAdsPosition)
            {
                case NoAdsPositionType.Down:
                    btnNoAds.GetComponent<RectTransform>().anchoredPosition = new Vector2(30, -194f);
                    break;
                case NoAdsPositionType.Right:
                    btnNoAds.GetComponent<RectTransform>().anchoredPosition = new Vector2(194, -30f);
                    break;
                case NoAdsPositionType.Off:
                    btnNoAds.gameObject.SetActive(false);
                    break;
            }

            switch (this.gameBaseProperty.howToPositionType)
            {
                case HowToPositionType.Off:
                    btnHowTo.gameObject.SetActive(false);
                    break;
                case HowToPositionType.Default:
                    {
                        var rt = btnHowTo.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.anchorMin = new Vector2(0, 0);
                            rt.anchorMax = new Vector2(0, 0);
                            rt.pivot = new Vector2(0, 0);
                            rt.anchoredPosition = new Vector2(28, 191);
                        }
                    }
                    break;
                case HowToPositionType.LeftTop_Down:
                    {
                        var rt = btnHowTo.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.anchorMin = new Vector2(0, 1);
                            rt.anchorMax = new Vector2(0, 1);
                            rt.pivot = new Vector2(0, 1);
                            rt.anchoredPosition = new Vector2(40, -197f);
                        }
                    }
                    break;
                case HowToPositionType.LeftTop_Right:
                    {
                        var rt = btnHowTo.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.anchorMin = new Vector2(0, 1);
                            rt.anchorMax = new Vector2(0, 1);
                            rt.pivot = new Vector2(0, 1);
                            rt.anchoredPosition = new Vector2(195, -52f);
                        }
                    }
                    break;
                case HowToPositionType.RightTop_Down:
                    {
                        var rt = btnHowTo.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.anchorMin = new Vector2(1, 1);
                            rt.anchorMax = new Vector2(1, 1);
                            rt.pivot = new Vector2(1, 1);
                            rt.anchoredPosition = new Vector2(-30, -167);
                        }
                    }
                    break;
            }
        }

        public void LockBtnSetting(bool IsActive)
        {
            btnLock.gameObject.SetActive(IsActive);
            btnLock.onPressDown.RemoveAllListeners();
            btnLock.onPressDown.AddListener(() =>
            {
                MainController.Instance.TouchDown();
            });
            btnLock.onPressHold.RemoveAllListeners();
            btnLock.onPressHold.AddListener(() =>
            {
                MainController.Instance.TouchMove();
            });
            btnLock.onPressUp.RemoveAllListeners();
            btnLock.onPressUp.AddListener(() =>
            {
                MainController.Instance.TouchUp();
            });
        }

        public void ShowSwipeLockButton()
        {
            btnLock.gameObject.SetActive(GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline);
        }
        public void HideSwipeLockButton()
        {
            btnLock.gameObject.SetActive(false);
        }

        public void OnBtnHome()
        {
            // gameObject.SetActive(false);
            GameInfo.LogEventMMP("btn_tap_home");
            
            var gameBase = MainController.Instance.GetCurrentGameBase();
            if(gameBase.GetGameState() == GameState.Playing) {
                bool isUseHeart = true;
                isUseHeart &= HeartManager.Instance.GetTicketType(gameBaseProperty.type) == TicketType.Heart;
                if(HeartManager.Instance.IsInfiniteHeartActive()) isUseHeart = false;
                string desc = LocalizationSettings.StringDatabase.GetLocalizedString("Common", $"CHANNEL_QUIT");
                ShortsUIManager.Instance.ShowPopupYesNo(gameBase.gameBaseProperty.uiType, desc, () =>
                {
                    gameBase.ConfirmSwipe(() => {
                        EventLog.GameEnd(LogEventGamePlayResult.Quit); 
                        ShortsUIManager.Instance.UpdateGold();
                        ShowMyGamePage();
                        // if(GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline)
                            gameBase?.OnRetry();
                    }, null);
                    if(isUseHeart)
                    {
                        HeartManager.Instance.ConsumeHeart(gameBaseProperty.type);
                    }
                }, null, isUseHeart);
            } else {
                ShortsUIManager.Instance.UpdateGold();
                ShowMyGamePage();
            }

       
            MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
        }
        void ShowMyGamePage() {
            ShortsUIManager.Instance.ShowMyGamePage();
            var gamebase = GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline ? MainController.Instance.GetTimelineGameBase() : MainController.Instance.GetChannelGameBase();
        }
        public void OnBtnGameIcon()
        {
            // gameObject.SetActive(false);
            if (objGuidePopupToChannel != null)
            {
                PlayerPrefs.SetInt("GuidePopupToChannelShown", 1);
                HideGuidePopupToChannel();
            }
            GameInfo.LogEventMMP($"chanel_icontap_{(int)gameBaseProperty.type:D3}");
            var gameBase = MainController.Instance.GetCurrentGameBase();
            if(gameBase.GetGameState() == GameState.Playing) {
                bool isUseHeart = true;
                isUseHeart &= HeartManager.Instance.GetTicketType(gameBaseProperty.type) == TicketType.Heart;
                if(HeartManager.Instance.IsInfiniteHeartActive()) isUseHeart = false;
                string desc = LocalizationSettings.StringDatabase.GetLocalizedString("Common", $"CHANNEL_QUIT");
                ShortsUIManager.Instance.ShowPopupYesNo(gameBase.gameBaseProperty.uiType, desc, () =>
                {
                    gameBase.ConfirmSwipe(() => {
                        EventLog.GameEnd(LogEventGamePlayResult.Quit); 
                        ShowChannel();
                            ShortsUIManager.Instance.UpdateGold();
                        // if(GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline)
                            gameBase?.OnRetry();
                    }, null);
                    if(isUseHeart)
                    {
                        HeartManager.Instance.ConsumeHeart(gameBaseProperty.type);
                    }
                }, null, isUseHeart);
            } else {
                ShortsUIManager.Instance.UpdateGold();
                ShowChannel();
            }
            

            MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
        }
        
        public void OnBtnBackToChannel()
        {
            string desc = LocalizationSettings.StringDatabase.GetLocalizedString("Common", $"CHANNEL_QUIT");

            bool isUseHeart = true;
            isUseHeart &= HeartManager.Instance.GetTicketType(gameBaseProperty.type) == TicketType.Heart;
            isUseHeart &= MainController.Instance.GetChannelGameBase().GetGameState() == GameState.Playing;
            if(HeartManager.Instance.IsInfiniteHeartActive())
            {
                isUseHeart = false;
            }

            MainController.Instance?.mainSoundController.PlayEffect("btn_x");
            ShortsUIManager.Instance.ShowPopupYesNo(gameBaseProperty.uiType, desc, () =>
            {
                MainController.Instance.GetChannelGameBase().ConfirmSwipe(() => {
                    EventLog.GameEnd(LogEventGamePlayResult.Quit); 
                    MainController.Instance.DeactiveAllGame();
                    ShortsUIManager.Instance.UpdateGold();
                    ShowChannel(true);
                }, null);
                if(isUseHeart)
                {
                    HeartManager.Instance.ConsumeHeart(gameBaseProperty.type);
                }
            }, null, isUseHeart);
        }
        void ShowChannel(bool isCallByChannel = false) {

            var gamebase = isCallByChannel ? MainController.Instance.GetChannelGameBase() : MainController.Instance.GetTimelineGameBase();

            ShortsUIManager.Instance.ShowChannel(gameBaseProperty);
        }
        public void OnBtnNoAds()
        {
            // gameObject.SetActive(false);
            MainController.Instance.DeactiveAllGame();
            GameInfo.Instance.SetPurchaseLocation(FinalFlow.LogEventPurchaseLocation.PopRemoveAdsBtn);
            ShortsUIManager.Instance.popupUIs.OpenPopupNoAds();
        }

        public async Task ShowGuidePopupToChannel()
        {
            if (GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline)
            {
                int currentCount = PlayerPrefs.GetInt("GuidePopupToChannelCount", 0);
                PlayerPrefs.SetInt("GuidePopupToChannelCount", currentCount + 1);
                PlayerPrefs.Save();

                if (currentCount < 4)
                    return;

                if (objGuidePopupToChannel != null)
                    return;

                if (PlayerPrefs.GetInt("GuidePopupToChannelShown", 0) == 1)
                    return;

                if (guidePopupToChannel != null)
                {
                    var handle = guidePopupToChannel.InstantiateAsync(transform);
                    await handle.Task;
                    objGuidePopupToChannel = handle.Result;
                }
            }
        }

        public void HideGuidePopupToChannel()
        {
            if (objGuidePopupToChannel != null)
            {
                guidePopupToChannel.ReleaseInstance(objGuidePopupToChannel);
                objGuidePopupToChannel = null;
            }
        }

        public async Task ShowSwipeGuideOnTimeline() {
            if(GameInfo.Instance.tutorialSwipeCompleted.Value == false) return;
            
            if(PlayerPrefs.GetString("ShowSwipeGuideOnTimeline", "") == dcUtil.GetDate()) 
                return;
            PlayerPrefs.SetString("ShowSwipeGuideOnTimeline", dcUtil.GetDate());
            var handle = guideSwipeOnTimeline.InstantiateAsync(transform);
            await handle.Task;
            var guide = handle.Result;
            guide.SetActive(false);
            await Task.Delay(500);
            guide.SetActive(true);
            await Task.Delay(3000);
            guide.SetActive(false);
            guideSwipeOnTimeline.ReleaseInstance(guide);
            // Destroy(guide, 3.3f);
        }

        public void HideNoAdsButton()
        {
            btnNoAds.gameObject.SetActive(false);
        }

        public void HideNavigationButtons()
        {
            SetNavigationButtonsVisible(false);
        }

        public void SetNavigationButtonsVisible(bool visible, bool includeIcon = true)
        {
            float targetAlpha = visible ? 1f : 0f;
            SetButtonAlpha(btnHome, targetAlpha);
            SetButtonAlpha(btnHowTo, targetAlpha);
            if(shortsMode == ShortsModeType.Channel)
                SetButtonAlpha(btnBackToChannel, targetAlpha);
            else
                SetButtonAlpha(btnIcon, targetAlpha);
            
            // if (includeIcon && imgIcon != null)
            // {
            //     var cg = imgIcon.GetComponent<CanvasGroup>();
            //     if (cg == null) cg = imgIcon.gameObject.AddComponent<CanvasGroup>();
            //     cg.alpha = targetAlpha;
            // }
        }

        public void ShowNavigationButtonsDelayed(float delaySpan, bool includeIcon = true)
        {
            DG.Tweening.DOVirtual.DelayedCall(delaySpan, () =>
            {
                FadeInButton(btnHome);
                FadeInButton(btnHowTo);
                if(shortsMode == ShortsModeType.Channel)
                    FadeInButton(btnBackToChannel);
                else
                    FadeInButton(btnIcon);

                // if (includeIcon && imgIcon != null)
                // {
                //     FadeInObject(imgIcon.gameObject);
                // }
            }).SetUpdate(true);
        }

        private void SetButtonAlpha(Button btn, float alpha)
        {
            if (btn == null) return;
            btn.gameObject.SetActive(true);
            var cg = btn.GetComponent<CanvasGroup>();
            if (cg == null) cg = btn.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = alpha;
            cg.blocksRaycasts = alpha > 0.5f;
            btn.interactable = alpha > 0.5f;
        }

        private void FadeInButton(Button btn)
        {
            if (btn == null || !btn.gameObject.activeSelf) return;
            var cg = btn.GetComponent<CanvasGroup>();
            if (cg == null) cg = btn.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = true;
            btn.interactable = true;
            cg.DOFade(1f, 0.5f).SetUpdate(true);
        }

        private void FadeInObject(GameObject obj)
        {
            if (obj == null || !obj.activeSelf) return;
            var cg = obj.GetComponent<CanvasGroup>();
            if (cg == null) cg = obj.AddComponent<CanvasGroup>();
            cg.DOFade(1f, 0.5f).SetUpdate(true);
        }
    }
}