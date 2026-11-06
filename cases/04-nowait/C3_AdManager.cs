// NoWait 광고 상태 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: Shorts_Backup/Assets/BigFrames/Module/AdModule/AdManager.cs
// 읽는 순서: 게임 요청 → 준비 확인 → UI·BGM·상태 연결
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 155-232행
            if (!adModule.IsRewardAdAvailable())
            {
                adModule.RequestRewardAd();
            }
        }
        public bool IsRewardedAdReady()
        {
            return adModule.IsRewardAdAvailable();
        }
        public void ClearRewardAd()
        {
            adModule.ClearRewardAd();
        }
        public bool ShowRewardedAd(System.Action cb)
        {
            if (IsRewardedAdReady() == false)
            {
                string msg = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "UI_Failed_Ads");
                Shorts.ShortsUIManager.Instance.ShowPopupNotice(CommonUIType.Dark2D, msg, null);
                return false;
            }

            ShowLoading();

            DOVirtual.DelayedCall(0.5f, () =>
            {
                MainController.Instance.mainSoundController.PauseBGM();
                GameInfo.Instance.isOnRewardAd = true;
                bool result = adModule.ShowRewardAd(() =>
                {
                    dcUtil.DelayCallbackUnscaledTime(0.1f, () =>
                    {
                        cb?.Invoke();
                        // GameInfo.Instance.LastResultInterstitialSeconds = (int)Time.unscaledTime;
                        // GameInfo.Instance.LastResumeInterstitialSeconds = (int)Time.unscaledTime;
                        ResetAdTimers();

                        GameInfo.Instance.isOnRewardAd = false;
                    });
                });
                if (result == false)
                {
                    GameInfo.Instance.isOnRewardAd = false;
                    string msg = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "UI_Failed_Ads");
                    Shorts.ShortsUIManager.Instance.ShowPopupNotice(CommonUIType.Dark2D, msg, null);
                    HideLoading();
                }
            });

            // if(BF.Data.Account.IsSkipRewardAds == true) {
            //     BF.Http.AdReward.WatchAd((err, result)=>{
            //         if(err > 0) return;
            //         cb?.Invoke();
            //     });
            //     return true;
            // }

            // // GameSoundController.Instance.StopBGM();
            // GameSoundController.Instance.OnMusicOff();
            // BigframesAdManager.bPurchaseProcess = true;
            // Time.timeScale = 0;

            return true;
        }

        #endregion


        #region Interstitial Methods

        private void InitializeInterstitial()
        {
            if (GetNoAdsState() == true) return;
            LoadInterstitial();
        }

        private void LoadInterstitial()
        {
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 330-390행

            if (IsInterstitialReady() == false)
                return false;

            ShowLoading();
            GameInfo.Instance.isOnInterstitial = true;


            DOVirtual.DelayedCall(0.5f, () =>
            {
                MainController.Instance.mainSoundController.PauseBGM();
                // GameSoundController.Instance.OnMusicOff();
                // BigframesAdManager.bPurchaseProcess = true;
                // Time.timeScale = 0;
                bool result = adModule.ShowInterstitial(() =>
                {
                    HideLoading();
                    ResetAdTimers();
                    // if (isResultInter)
                    // {
                    //     //GameInfo.Instance.LastResultInterstitialSeconds = (int)Time.unscaledTime;
                    //     ResetAdTimers();
                    // }
                    // else
                    // {
                    //     GameInfo.Instance.LastResumeInterstitialSeconds = (int)Time.unscaledTime;
                    //     if (GameInfo.Instance.LastResultInterstitialSeconds - (int)Time.unscaledTime < 30)
                    //     {
                    //         GameInfo.Instance.LastResultInterstitialSeconds = (int)Time.unscaledTime + 30;
                    //     }
                    // }
                    GameInfo.Instance.IncreaseInterstitialCount();
                    cb?.Invoke();
                    GameInfo.Instance.isOnInterstitial = false;
                    // GameInfo.Instance.AdsViewCount.Value++;
                    // DropAway.GameInfo.LogEventMMP("af_ad_view");
                });

                if (result == false)
                {
                    HideLoading();
                    GameInfo.Instance.isOnInterstitial = false;
                }
            });


            return true;
        }

        /// <summary>
        /// 재도전 체크: 게임마다 부여된 재도전 체크 타입의 조건이 만족될 경우 true를 반환한다.
        /// 결과화면에서 스테이지 게임의 '다음레벨', 무한게임의 '다시하기' 시 중간광고 노출에 사용.
        /// </summary>
        public bool CheckRetry(GameType gameType)
        {
            if (adPlayCheck == null) return false;

            var retryType = adPlayCheck.GetRetryType(gameType);
            if (retryType == CheckRetryType.None) return false;

            if(timerAll < AdIntervalThreshold) return false;
