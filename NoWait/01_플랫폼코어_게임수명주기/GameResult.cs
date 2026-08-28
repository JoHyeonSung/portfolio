using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using FinalFlow;
using MiniGameUtils;
using TMPro;
// using UnityEditor.SceneTemplate;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace Shorts
{
    public enum EachResultType
    {
        Dark2D,
        Light2D,
        Light2D_LoveNWar,
        Dark3D,
        Dark3D_Sports,
        Light3D,
        Flat,
        Dark3D_ToonBlast,
    }

    public class GameResult : MonoBehaviour
    {
        [SerializeField] protected EachResultType eachResultType;
        [SerializeField] protected GameObject groupButtons;
        [Header("Result Buttons")]
        [SerializeField] protected Button btnRetry;
        [SerializeField] protected Button btnRetry_Alone;
        [SerializeField] protected Button btnNextStage;
        [SerializeField] protected Button btnContinue;
        [SerializeField] protected Button btnExit;

        [Header("Result Texts")]
        [SerializeField] protected TextMeshProUGUI txtScore;
        [SerializeField] protected TextMeshProUGUI txtRecord;
        [SerializeField] protected TextMeshProUGUI txtCoinAttained;
        [SerializeField] protected TextMeshProUGUI txtDailyRewardCountText;
        [SerializeField] protected TextMeshProUGUI txtCoinContinue;

        [Header("Result Images")]
        [SerializeField] protected Image imgClear;
        [SerializeField] protected TextMeshProUGUI txtWelldone;
        [SerializeField] protected Image imgGameover;

        [SerializeField] protected GameObject groupRecordBox;
        [SerializeField] protected GameObject groupCoinBox;
        [SerializeField] protected GameObject groupScore;

        [SerializeField] protected GameBase currentGameBase = null;

        [Header("Reward Panel")]
        [SerializeField] protected GameObject groupRewardPanel;
        [SerializeField] protected Button twiceRewardButton;
        [SerializeField] protected Button onceRewardButton;
        [SerializeField] protected TextMeshProUGUI twiceRewardText;
        [SerializeField] protected TextMeshProUGUI defaultRewardText;
        [SerializeField] protected GameObject dailyRewardDimmedObj_Twice;
        [SerializeField] protected TextMeshProUGUI txtDailyRewardCountText_Twice;

        public UnityEvent onTwiceReward;
        public UnityEvent onOnceReward;
        public UnityEvent onShow;
        public UnityEvent onContinue;
        public UnityEvent onRetry;
        public UnityEvent onExit;
        public UnityEvent onNextStage;
        private int multiple = 2;
        private GameResultType resultType;
        private int score;
        private int coin;
        private bool IsNotShowResult = false;
        private float GetGroupButtonPosY = 0f;

        private GamePlayType currentGamePlayType;

        private int twice = 2;
        // 개별 게임에서는 현재 플레이 타입이 타임라인인지 채널인지를 알필요없이 게임 결과만 전달할 수 있도록한다.
        public void Show(GameBase gameBase, GameResultType gameResult, int score, int coin, bool IsNotShowResult = false)
        {
            this.gameObject.SetActive(true);
            currentGameBase = gameBase;
            this.IsNotShowResult = IsNotShowResult;
            GetEachReulstPanel();

            HideAll();

            // 내비게이션 버튼들 즉시 숨김
            if (currentGameBase != null && currentGameBase.uiTimeline != null)
            {
                currentGameBase.uiTimeline.SetNavigationButtonsVisible(false);
                currentGameBase.uiTimeline.HideSwipeLockButton();
            }

            GamePlayType gamePlayType = gameBase.gameBaseProperty?.gamePlayType ?? GamePlayType.Stage;
            currentGamePlayType = gamePlayType;

            if (gameBase.gameBaseProperty.CanGetReward())
            {
                gameBase.gameBaseProperty.UpdateDailyRewardCount();
                // DailyRewardCount 업데이트 후 동기화
                GameInfo.Instance.SyncChannelGameSaveData(gameBase.gameBaseProperty.type, gameBase.gameBaseProperty);
            }
            else
            {
                coin = 0;
            }

            switch (gamePlayType)
            {
                case GamePlayType.Stage:
                case GamePlayType.StageStar:
                    {
                        if (gameResult == GameResultType.Lose || coin <= 0)
                        {
                            if (gameResult == GameResultType.Lose)
                            {
                                gameBase.gameBaseProperty.CurrentStageConsecutiveFailCount++;
                            }
                            SetAsStageType(gameBase, gameResult, score, 0, false, true);
                        }
                        else
                        {
                            if (gameResult == GameResultType.Win)
                            {
                                gameBase.gameBaseProperty.CurrentStageConsecutiveFailCount = 0;
                            }
                            SetGetCoinPanel(gameBase, gameResult, score, coin);
                        }
                        break;
                    }
                case GamePlayType.Endless:
                case GamePlayType.EndlessScore:
                    if (coin <= 0)
                        SetAsEndlessType(gameBase, gameResult, score, coin, false);
                    else
                        SetGetCoinPanel(gameBase, gameResult, score, coin);
                    break;
            }

            groupCoinBox.gameObject.SetActive(coin > 0);

            onShow?.Invoke();
            // gameBase?.uiTimeline?.ShowGuidePopupToChannel();

            // 타이머 로직 시작
            if(gameResult == GameResultType.Lose)
                ApplyDelayedShowNavigation(gameResult);
        }

        private void ApplyDelayedShowNavigation(GameResultType gameResult)
        {
            if (currentGameBase == null || currentGameBase.uiTimeline == null) return;

            if (gameResult == GameResultType.Win)
            {
                // 승리 시: 내비/아이콘 2초 지연
                currentGameBase.uiTimeline.ShowNavigationButtonsDelayed(2f, true);
            }
            else
            {
                // 패배 시: 내비 1.5초 지연 (아이콘 제외)
                currentGameBase.uiTimeline.ShowNavigationButtonsDelayed(1.5f, false);
            }
        }



        // void OnDisable()
        // {
        //     currentGameBase?.uiTimeline?.HideGuidePopupToChannel();
        // }

        private void SetAsStageType(GameBase gameBase, GameResultType gameResult, int score, int coin, bool IsTwice, bool IsReset = false)
        {
            var shortsMode = GameInfo.Instance?.GetShortsMode() ?? ShortsModeType.Channel;
            GamePlayType gamePlayType = gameBase.gameBaseProperty?.gamePlayType ?? GamePlayType.Stage;
            int gold = GameInfo.Instance?.Gold ?? 0;

            if (IsReset)
            {
                groupButtons.GetComponent<CanvasGroup>().alpha = 1f;
                groupButtons.SetActive(true);
                groupButtons.transform.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, GetGroupButtonPosY);
            }

            if(gameResult == GameResultType.Win && gameBase.IsFinalStage() == false) {
                ShowRetryButtonDelayed(btnRetry, 1f);
                btnRetry_Alone.gameObject.SetActive(false);
                btnNextStage.gameObject.SetActive(true);
            } else {
                btnRetry.gameObject.SetActive(false);
                btnRetry_Alone.gameObject.SetActive(true);
                btnNextStage.gameObject.SetActive(false);
                FinalFlow.EventLog.RetryOffer();
            }

            
            btnContinue.gameObject.SetActive(false);

            groupRewardPanel.SetActive(false);

            if (coin > 0)
            {
                groupCoinBox.SetActive(true);
                txtCoinAttained.text = coin.ToString();
                txtDailyRewardCountText.gameObject.SetActive(false);
                EventLog.CurrencyEarn(coin, LogEventCurrencyEarnSource.LevelReward, IsTwice);
            }
            else
            {
                groupCoinBox.SetActive(false);
            }

            if (btnContinue.gameObject.activeSelf == true)
            {
                txtCoinContinue.text = GameInfo.PriceContinue.ToString();
            }

            imgClear.gameObject.SetActive(gameResult == GameResultType.Win && !IsNotShowResult);
            imgGameover.gameObject.SetActive(gameResult == GameResultType.Lose && !IsNotShowResult);

            if(gameResult == GameResultType.Win)
                ApplyDelayedShowNavigation(gameResult);
        }

        private void SetAsEndlessType(GameBase gameBase, GameResultType gameResult, int score, int coin, bool IsTwice)
        {
            var shortsMode = GameInfo.Instance?.GetShortsMode() ?? ShortsModeType.Channel;
            GamePlayType gamePlayType = gameBase.gameBaseProperty?.gamePlayType ?? GamePlayType.Stage;
            int gold = GameInfo.Instance?.Gold ?? 0;

            groupButtons.GetComponent<CanvasGroup>().alpha = 1f;
            groupButtons.SetActive(true);
            groupButtons.transform.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, GetGroupButtonPosY);

            groupRewardPanel.SetActive(false);

            btnRetry.gameObject.SetActive(false);
            btnRetry_Alone.gameObject.SetActive(true);
            // btnExit.gameObject.SetActive(shortsMode == ShortsModeType.Channel);
            // btnContinue.gameObject.SetActive((gamePlayType == GamePlayType.EndlessScore || gamePlayType == GamePlayType.Endless)
            //                                  && gameResult == GameResultType.Lose && (gold >= GameInfo.PriceContinue));
            btnContinue.gameObject.SetActive(false);

            groupCoinBox.SetActive(true);
            txtCoinAttained.text = coin.ToString();

            txtWelldone.gameObject.SetActive(gamePlayType == GamePlayType.Endless);
            groupScore.gameObject.SetActive(gamePlayType == GamePlayType.EndlessScore);

            if (coin > 0)
            {
                groupCoinBox.SetActive(true);
                txtCoinAttained.text = coin.ToString();
                if (txtDailyRewardCountText != null)
                {
                    txtDailyRewardCountText.gameObject.SetActive(true);
                    txtDailyRewardCountText.text = LocalizationSettings.StringDatabase.GetLocalizedString("Common",
                     "UI_DailyGetCount", 
                     arguments: new object[] { gameBase.gameBaseProperty.DailyRewardCount, GameBaseProperty.dailyRewardMaxCount });
                }
                EventLog.CurrencyEarn(coin, LogEventCurrencyEarnSource.LevelReward, IsTwice);
            }
            else
            {
                groupCoinBox.SetActive(false);
            }

            if (groupScore.gameObject.activeSelf == true)
            {
                txtScore.text = score.ToString();
            }
            groupRecordBox.gameObject.SetActive(gameBase.BestScore > 0);
            if (groupRecordBox.gameObject.activeSelf == true)
            {
                txtRecord.text = gameBase.BestScore.ToString();
            }

            if(gameResult == GameResultType.Win)
                ApplyDelayedShowNavigation(gameResult);
        }


        //== 보상 패널 추가 ==
        private void SetGetCoinPanel(GameBase gameBase, GameResultType gameResult, int score, int coin)
        {
            this.resultType = gameResult;
            this.score = score;
            this.coin = coin;
            GamePlayType gamePlayType = currentGameBase.gameBaseProperty?.gamePlayType ?? GamePlayType.Stage;
            if (gamePlayType == GamePlayType.Stage || gamePlayType == GamePlayType.StageStar)
            {
                imgClear.gameObject.SetActive(gameResult == GameResultType.Win && !IsNotShowResult);
                imgGameover.gameObject.SetActive(gameResult == GameResultType.Lose && !IsNotShowResult);
            }
            else
            {
                txtWelldone.gameObject.SetActive(gamePlayType == GamePlayType.Endless);
                groupScore.gameObject.SetActive(gamePlayType == GamePlayType.EndlessScore);
            }
            groupButtons.GetComponent<CanvasGroup>().alpha = 0f;
            groupButtons.SetActive(false);
            groupButtons.transform.GetComponent<RectTransform>().anchoredPosition = new Vector2(1500f, GetGroupButtonPosY);
            groupRewardPanel.SetActive(true);
            groupRewardPanel.GetComponent<CanvasGroup>().alpha = 1f;
            groupRewardPanel.transform.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -694f);
            twiceRewardButton.interactable = true;
            onceRewardButton.interactable = true;

            txtScore.text = score.ToString();
            defaultRewardText.text = coin.ToString();
            twiceRewardText.text = (coin * 2).ToString();

            if(dailyRewardDimmedObj_Twice != null)
            {
                dailyRewardDimmedObj_Twice.SetActive(!GameInfo.Instance.IsAvailableDailyRewardTwice);
            }

            if (txtDailyRewardCountText_Twice != null)
            {
                txtDailyRewardCountText_Twice.gameObject.SetActive(true);
                txtDailyRewardCountText_Twice.text = LocalizationSettings.StringDatabase.GetLocalizedString("Common",
                 "UI_DailyGetCount",
                 arguments: new object[] { GameInfo.Instance.DailyRewardTwiceCount, GameInfo.Instance.DailyTwiceMaxCount });

                if(GameInfo.Instance.DailyRewardTwiceCount < GameInfo.Instance.DailyTwiceMaxCount) {
                    GameInfo.Instance.SetAdPlacement(LogEventPlacement.RwX2Coin);
                }
            }

            //== 업데이트를 나중에 돌림 == 
            // GameInfo.Instance.IncreaseGold(coin);
        }

        // == 보상패널에서 다음 스테이지 정보 업데이트와 Tween설정 == 
        private void GetStageType(bool IsTwice = false)
        {
            if (IsTwice)
                SetAsStageType(currentGameBase, resultType, score, coin * multiple, IsTwice, false);
            else
                SetAsStageType(currentGameBase, resultType, score, coin, IsTwice, false);

            Sequence seq = DOTween.Sequence().SetUpdate(true);
            groupButtons.gameObject.SetActive(true);
            twiceRewardButton.interactable = false;
            onceRewardButton.interactable = false;

            if (resultType == GameResultType.Win)
            {
                if (coin > 0)
                {
                    if (IsTwice)
                    {
                        GameInfo.Instance.IncreaseGold(coin * multiple);
                        ShortsUIManager.Instance.ShowUIEffectCoin(EUIEffectType.Coin, twiceRewardButton.transform.GetComponent<RectTransform>(), coin * multiple, () => DebugEffectCoin("GetStageType Twice"), IsTwice);
                    }
                    else
                        ShortsUIManager.Instance.ShowUIEffectCoin(EUIEffectType.Coin, onceRewardButton.transform.GetComponent<RectTransform>(), coin, () => DebugEffectCoin("GetStageType Once"), IsTwice);
                }
            }
            seq.Append(groupRewardPanel.transform.GetComponent<RectTransform>().DOAnchorPos(new Vector2(-1500f, -694), 0.4f).SetEase(Ease.Linear));
            seq.Join(groupRewardPanel.GetComponent<CanvasGroup>().DOFade(0f, 0.4f).SetEase(Ease.Linear));
            seq.Join(groupButtons.transform.GetComponent<RectTransform>().DOAnchorPos(new Vector2(0f, GetGroupButtonPosY), 0.4f).SetEase(Ease.Linear));
            seq.Join(groupButtons.GetComponent<CanvasGroup>().DOFade(1f, 0.4f).SetEase(Ease.Linear));
        }

        private void DebugEffectCoin(string debugString)
        {
            Debug.Log(debugString);
        }

        private void GetEndlessType(bool IsTwice = false)
        {
            if (IsTwice)
                SetAsEndlessType(currentGameBase, resultType, score, coin * multiple, IsTwice);
            else
                SetAsEndlessType(currentGameBase, resultType, score, coin, IsTwice);
            Sequence seq = DOTween.Sequence().SetUpdate(true);
            groupButtons.gameObject.SetActive(true);
            twiceRewardButton.interactable = false;
            onceRewardButton.interactable = false;

            if (coin > 0)
            {
                if (IsTwice)
                {
                    GameInfo.Instance.IncreaseGold(coin * multiple);
                    ShortsUIManager.Instance.ShowUIEffectCoin(EUIEffectType.Coin, twiceRewardButton.transform.GetComponent<RectTransform>(), coin * multiple, () => DebugEffectCoin("GetEndlessType Twice"), IsTwice);
                }
                else
                    ShortsUIManager.Instance.ShowUIEffectCoin(EUIEffectType.Coin, onceRewardButton.transform.GetComponent<RectTransform>(), coin, () => DebugEffectCoin("GetEndlessType Once"), IsTwice);
            }

            seq.Append(groupRewardPanel.transform.GetComponent<RectTransform>().DOAnchorPos(new Vector2(-1500f, -694), 0.4f).SetEase(Ease.Linear));
            seq.Join(groupRewardPanel.GetComponent<CanvasGroup>().DOFade(0f, 0.4f).SetEase(Ease.Linear));
            seq.Join(groupButtons.transform.GetComponent<RectTransform>().DOAnchorPos(new Vector2(0f, GetGroupButtonPosY), 0.4f).SetEase(Ease.Linear));
            seq.Join(groupButtons.GetComponent<CanvasGroup>().DOFade(1f, 0.4f).SetEase(Ease.Linear));
        }

        private void GetEachReulstPanel()
        {
            switch (eachResultType)
            {
                case EachResultType.Dark2D:
                case EachResultType.Light3D:
                case EachResultType.Flat:
                case EachResultType.Dark3D:
                case EachResultType.Light2D:
                    GetGroupButtonPosY = -430;
                    break;
                case EachResultType.Light2D_LoveNWar:
                    GetGroupButtonPosY = -600;
                    break;
                case EachResultType.Dark3D_Sports:
                    GetGroupButtonPosY = -780f;
                    break;
                case EachResultType.Dark3D_ToonBlast:
                    GetGroupButtonPosY = -559;
                    break;

            }
        }


        private void HideAll()
        {
            btnRetry.gameObject.SetActive(false);
            btnNextStage.gameObject.SetActive(false);
            btnContinue.gameObject.SetActive(false);
            btnExit.gameObject.SetActive(false);

            // txtScore.gameObject.SetActive(false);
            // txtRecord.gameObject.SetActive(false);
            // txtCoinAttained.gameObject.SetActive(false);
            // txtCoinContinue.gameObject.SetActive(false);

            imgClear.gameObject.SetActive(false);
            txtWelldone.gameObject.SetActive(false);
            imgGameover.gameObject.SetActive(false);

            groupScore.gameObject.SetActive(false);
            groupRecordBox.gameObject.SetActive(false);
            groupCoinBox.SetActive(false);
        }

        public void HideResultText()
        {
            imgClear.gameObject.SetActive(false);
            txtWelldone.gameObject.SetActive(false);
            imgGameover.gameObject.SetActive(false);
        }

        public void HideContinueButton()
        {
            btnContinue.gameObject.SetActive(false);
        }

        public void OnContinue()
        {
            this.gameObject.SetActive(false);
            onContinue?.Invoke();
        }

        public void OnNextStage()
        {
            this.gameObject.SetActive(false);
            currentGameBase?.OnNextStage();
            onNextStage?.Invoke();
            // if(currentGamePlayType == GamePlayType.Stage || currentGamePlayType == GamePlayType.StageStar)
            // {
            //     AdManager.Instance.TryShowInterstitial(() => AdManager.Instance.HideLoading());
            // }

            // GameInfo.LogEvent("first_click_next_level", LogEventType.Unique);
        }

        public void OnRetry()
        {
            if(HeartManager.Instance != null && currentGameBase != null)
            {
                var hConfig = HeartManager.Instance.GetGameConfig(currentGameBase.gameBaseProperty.type);
                if (HeartManager.Instance.IsOfflineMode && HeartManager.Instance.IsInfiniteResource(currentGameBase.gameBaseProperty.type))
                {
                    ShortsUIManager.Instance.ShowPopupNotice(currentGameBase.gameBaseProperty.uiType, LocalizationSettings.StringDatabase.GetLocalizedString("Common", $"UI_OFFLINE"), null);
                    return;
                }
                else if (HeartManager.Instance.IsOfflineMode && !HeartManager.Instance.IsInfiniteResource(currentGameBase.gameBaseProperty.type) &&
                HeartManager.Instance.GetCurrentCount(currentGameBase.gameBaseProperty.type) <= 0)
                {
                    ShortsUIManager.Instance.ShowPopupNotice(currentGameBase.gameBaseProperty.uiType, LocalizationSettings.StringDatabase.GetLocalizedString("Common", $"UI_OFFLINE"), null);
                    return;
                }
                else if (HeartManager.Instance.CanPlay(currentGameBase.gameBaseProperty.type) == false)
                {
                    if (GameInfo.Instance.IsAdProtectedByTime())
                    {
                        if (hConfig.type == TicketType.Heart && !GameInfo.Instance.IsReceivedFirstDayHeartBonus.Value)
                        {
                            ShortsUIManager.Instance.popupUIs.OpenUIPopupFirstDayHeartBonus(() => this.OnRetry());
                            return;
                        }
                        else if (hConfig.type == TicketType.Ticket && !GameInfo.Instance.IsReceivedFirstDayTicketBonus.Value)
                        {
                            ShortsUIManager.Instance.popupUIs.OpenUIPopupFirstDayTicketBonus(() => this.OnRetry());
                            return;
                        }
                    }

                    ShortsUIManager.Instance.ShowNeedResourcePanel(currentGameBase.gameBaseProperty.uiType, currentGameBase.gameBaseProperty.type);
                    return;
                }
            }

            EventLog.GameRetry(currentGameBase.gameBaseProperty.CurrentStagePlayCount); 
            FinalFlow.EventLog.RetryAccept();

            this.gameObject.SetActive(false);
            currentGameBase?.OnRetry();
            onRetry?.Invoke();
            CheckOpenUIPopupBuyLimitedHeartPack();
            // bool bAdResult = AdManager.Instance.TryShowInterstitial(() => {
            //     AdManager.Instance.HideLoading();
            //     CheckOpenUIPopupBuyLimitedHeartPack();
            // });

            // if(bAdResult == false) {
            //     CheckOpenUIPopupBuyLimitedHeartPack();
            // }
        }

        public void OnExit()
        {
            onExit?.Invoke();
            this.gameObject.SetActive(false);
            ShortsUIManager.Instance?.ShowChannel(currentGameBase.gameBaseProperty);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void CheckOpenUIPopupBuyLimitedHeartPack() {
            // 오늘만 한정 상품 팝업 호출 검사 로직
            if (currentGameBase != null &&
                (currentGamePlayType == GamePlayType.Stage || currentGamePlayType == GamePlayType.StageStar))
            {
                var property = currentGameBase.gameBaseProperty;
                if (property.CurrentStageConsecutiveFailCount >= 3 &&
                    GameInfo.Instance.CheckIn.Value >= 2 &&
                    !GameInfo.Instance.IsShownLimitedHeartPackPopup.Value)
                {
                    GameInfo.Instance.IsShownLimitedHeartPackPopup.Value = true;
                    property.CurrentStageConsecutiveFailCount = 0; // 초기화
                    GameInfo.Instance.Save();
                    ShortsUIManager.Instance.popupUIs.OpenUIPopupBuyLimitedHeartPack();
                }
            }
        }

        public void OnClickTwiceReward()
        {
            if(!GameInfo.Instance.IsAvailableDailyRewardTwice)
            {
                return;
            }

            bool result = AdManager.Instance.ShowRewardedAd(() =>
            {
                AdManager.Instance.HideLoading();
                onTwiceReward?.Invoke();
                GameInfo.LogEventMMP($"game_result_reward_ads_{(int)currentGameBase.gameBaseProperty.type:D3}");
                GamePlayType gamePlayType = currentGameBase.gameBaseProperty?.gamePlayType ?? GamePlayType.Stage;
                GameInfo.Instance.DailyRewardTwiceCount++;
                GameInfo.Instance.LastDailyRewardTwiceDate = dcUtil.GetDate_UTC();
                if (gamePlayType == GamePlayType.Stage || gamePlayType == GamePlayType.StageStar)
                    GetStageType(true);
                else
                    GetEndlessType(true);

                FinalFlow.EventLog.RewardAdComplete(GameInfo.Instance.adPlacement, FinalFlow.LogEventRewardType.Coin, coin * multiple);
            });
        }

        public void OnClickOnceReward()
        {
            if (currentGameBase != null && currentGameBase.gameBaseProperty != null)
            {
                if (currentGameBase.CurrentStageId <= currentGameBase.gameBaseProperty.protectAds)
                {
                    GrantOnceReward();
                    return;
                }

                var genre3 = currentGameBase.gameBaseProperty.genre3;
                if (genre3 == GameGenreType3.MiniGame || genre3 == GameGenreType3.Quiz)
                {
                    GrantOnceReward();
                    return;
                }
            }

            if (GameInfo.Instance.IsAdProtectedByTime())
            {
                GrantOnceReward();
                return;
            }

            GameInfo.Instance.SetAdPlacement(FinalFlow.LogEventPlacement.InterGetCoin);
            bool adResult = AdManager.Instance.ShowInterstitial(() =>
            {
                GrantOnceReward();
            });

            if (adResult == false)
            {
                GrantOnceReward();
            }
        }

        private void GrantOnceReward()
        {
            onOnceReward?.Invoke();
            GamePlayType gamePlayType = currentGameBase.gameBaseProperty?.gamePlayType ?? GamePlayType.Stage;
            if (gamePlayType == GamePlayType.Stage || gamePlayType == GamePlayType.StageStar)
                GetStageType(false);
            else
                GetEndlessType(false);

            GameInfo.Instance.IncreaseGold(coin);
        }

        private void SetButtonAlpha(Button btn, float alpha)
        {
            if (btn == null) return;
            var cg = btn.GetComponent<CanvasGroup>();
            if (cg == null) cg = btn.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = alpha;
            cg.blocksRaycasts = alpha > 0.5f;
            btn.interactable = alpha > 0.5f;
        }

        private void ShowRetryButtonDelayed(Button btn, float delay)
        {
            if (btn == null) return;
            SetButtonAlpha(btn, 0f); // 초기 알파 0
            btn.gameObject.SetActive(true);
            
            DG.Tweening.DOVirtual.DelayedCall(delay, () =>
            {
                if (btn == null) return;
                var cg = btn.GetComponent<CanvasGroup>();
                if (cg == null) cg = btn.gameObject.AddComponent<CanvasGroup>();
                cg.blocksRaycasts = true;
                btn.interactable = true;
                cg.DOFade(1f, 0.5f).SetUpdate(true);
            }).SetUpdate(true);
        }
    }
}