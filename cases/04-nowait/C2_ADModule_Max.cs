// NoWait 광고 콜백 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: Shorts_Backup/Assets/BigFrames/Module/AdModule/ADModule_Max.cs
// 읽는 순서: 보상/닫힘 콜백 → 재시도 → 심볼별 수익 이벤트
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 38-52행
        public void InitializeRewardedAds()
        {
            // Attach callback
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += OnRewardedAdLoadedEvent;
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += OnRewardedAdLoadFailedEvent;
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += OnRewardedAdDisplayedEvent;
            MaxSdkCallbacks.Rewarded.OnAdClickedEvent += OnRewardedAdClickedEvent;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += OnRewardedAdRevenuePaidEvent;
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += OnRewardedAdHiddenEvent;
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += OnRewardedAdFailedToDisplayEvent;
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += OnRewardedAdReceivedRewardEvent;

            // Load the first rewarded ad
            LoadRewardedAd();
        }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 116-200행
        private void LoadRewardedAd()
        {
            MaxSdk.LoadRewardedAd(rewardAdUnitId);
        }

        private void OnRewardedAdLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            // Rewarded ad is ready for you to show. MaxSdk.IsRewardedAdReady(adUnitId) now returns 'true'.

            // Reset retry attempt
            retryAttempt = 0;
        }

        private void OnRewardedAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
        {
            // Rewarded ad failed to load
            // AppLovin recommends that you retry with exponentially higher delays, up to a maximum delay (in this case 64 seconds).

            retryAttempt++;
            double retryDelay = Math.Pow(2, Math.Min(6, retryAttempt));

            if (retryAttempt > 3)
            {
                AdManager.Instance.HideLoading();
                Shorts.ShortsUIManager.Instance.ShowPopupNotice(CommonUIType.Dark2D, "Ad load failed", () =>
                {
                    retryAttempt = 0;
                });
            }
            else
            {
                dcUtil.DelayCallbackUnscaledTime((float)retryDelay, LoadRewardedAd);
            }
        }

        private void OnRewardedAdDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) { }

        private void OnRewardedAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
        {
            // Rewarded ad failed to display. AppLovin recommends that you load the next ad.
            LoadRewardedAd();
        }

        private void OnRewardedAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo) { }

        private void OnRewardedAdHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            // Rewarded ad is hidden. Pre-load the next ad
            LoadRewardedAd();
            // BigframesAdManager.bPurchaseProcess = false;
            // UIManager.Instance?.PanelLoadingOff();
        }

        private void OnRewardedAdReceivedRewardEvent(string adUnitId, MaxSdk.Reward reward, MaxSdkBase.AdInfo adInfo)
        {
            callback?.Invoke();
        }

        private void OnRewardedAdRevenuePaidEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            Debug.Log("OnRewardedAdRevenuePaidEvent: " + adUnitId + " " + adInfo.Revenue);
            SendRevenuePaidEvent(adUnitId, adInfo, FinalFlow.LogEventAdType.Reward);
        }


        public override bool IsRewardAdAvailable()
        {
            return MaxSdk.IsRewardedAdReady(rewardAdUnitId);
        }
        public override bool ShowRewardAd(System.Action cb)
        {
            callback = cb;

            if (IsRewardAdAvailable())
            {
                MaxSdk.ShowRewardedAd(rewardAdUnitId);
                return true;
            }
            else
            {
                RequestRewardAd();
            }

            return false;
        }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 350-432행
        }

        private void SendRevenuePaidEvent(string adUnitId, MaxSdkBase.AdInfo adInfo, FinalFlow.LogEventAdType adType)
        {
            // #if DEBUG
            // return;
            // #endif

            if (!(adInfo.Revenue > 0 && adInfo.Revenue <= 1))
            {
                Debug.Log("SendRevenuePaidEvent: " + adUnitId + " " + adInfo.Revenue);
                return;
            }

            double revenue = adInfo.Revenue;

            // Ad revenue paid. Use this callback to track user revenue.
            // FIXME : 테스트용 주석
#if USE_SINGULAR == true
            SingularAdData adData = new SingularAdData(
               adInfo.NetworkName,
               "USD",
               adInfo.Revenue
            );
#if DEBUG
            dcUtil.Log($"adInfo.NetworkName={adInfo.NetworkName}, USD, adInfo.Revenue={adInfo.Revenue}");
#endif
            Debug.Log("SingularSDK.AdRevenue: " + adInfo.NetworkName + " " + adInfo.Revenue);
            SingularSDK.AdRevenue(adData);
#endif

#if USE_APPSFLYER == true
            // 1. 필수 정보 추출
            string currencyCode = "USD";

            string adSourceName = adInfo.NetworkName;

            /////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
            //앱스 플라이어//
            /////////////////         
            // AdMob은 Google Mobile Ads SDK이므로 MediationNetwork.GoogleAdMob을 사용합니다.
            var logRevenue = new AFAdRevenueData(
                adSourceName,
                MediationNetwork.ApplovinMax,
                currencyCode,
                revenue
            );

            // 3. additionalParams 딕셔너리 설정 (AppsFlyer AdRevenueScheme 활용)
            Dictionary<string, string> additionalParams = new Dictionary<string, string>();

            // AppsFlyer Scheme 매핑
            additionalParams.Add(AdRevenueScheme.AD_UNIT, adUnitId);        // 미리 저장된 ID            <---[Modify]
            additionalParams.Add(AdRevenueScheme.AD_TYPE, adInfo.AdFormat);              // 미리 저장된 Format        <---[Modify]
            //additionalParams.Add(AdRevenueScheme.PLACEMENT, "level_retry");         // 설정된 Placement          <---[Modify]
            // additionalParams.Add(AdRevenueScheme.COUNTRY, RegionInfo.CurrentRegion.ToString());                // 광고 노출된 국가          <---[Modify]

            // 디버깅을 위한 AdMob 메타데이터 추가
            // additionalParams.Add("response_id", rewardedAd.GetResponseInfo().GetResponseId());
            // additionalParams.Add("precision_type", adValue.Precision.ToString());

            // 4. AppsFlyer로 전송
            AppsFlyer.logAdRevenue(logRevenue, additionalParams);
#endif

#if USE_FIREBASE == true
            // double revenue = adInfo.Revenue;
            var impressionParameters = new[] {
               new Firebase.Analytics.Parameter("ad_platform", "AppLovin"),
               new Firebase.Analytics.Parameter("ad_source", adInfo.NetworkName),
               new Firebase.Analytics.Parameter("ad_unit_name", adInfo.AdUnitIdentifier),
               new Firebase.Analytics.Parameter("ad_format", adInfo.AdFormat),
               new Firebase.Analytics.Parameter("value", revenue),
               new Firebase.Analytics.Parameter("currency", "USD"), // All AppLovin revenue is sent in USD
            };
            Firebase.Analytics.FirebaseAnalytics.LogEvent("ad_impression", impressionParameters);
#endif

            dcUtil.DelayCallbackUnscaledTime(0.1f, () => {
                FinalFlow.EventLog.TotalRevenue("USD", (double)revenue);
                FinalFlow.EventLog.AdRevenue(GameInfo.Instance.adPlacement, adType, (double)revenue, "USD");
            });

