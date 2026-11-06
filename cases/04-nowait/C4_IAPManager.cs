// NoWait 구매·복원 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: Shorts_Backup/Assets/BigFrames/Module/IAP/IAPManager.cs
// 읽는 순서: 구매 진입 → 결과·상품 콜백 → 복원
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 200-257행
    public void RestorePurchases()
    {
        // If Purchasing has not yet been set up ...
        if (!IsInitialized())
        {
            // ... report the situation and stop restoring. Consider either waiting longer, or retrying initialization.
            dcUtil.Log("RestorePurchases FAIL. Not initialized.");
            return;
        }

        // If we are running on an Apple device ... 
        if (Application.platform == RuntimePlatform.IPhonePlayer ||
            Application.platform == RuntimePlatform.OSXPlayer)
        {
            ShowLoading();

            // ... begin restoring purchases
            dcUtil.Log("RestorePurchases started ...");

            isRestorePurchase = true;
            isRestorePurchaseNothing = true;

            // Fetch the Apple store-specific subsystem.
            var apple = m_StoreExtensionProvider.GetExtension<IAppleExtensions>();
            // 구매를 복원하는 비동기 프로세스를 시작합니다. 다음 위치에서 확인 응답을 기대하십시오. 
            // 아래의 작업 < 및 프로세스이전에 구입한 복원 제품이 있는 경우 구입합니다.
            apple.RestoreTransactions((result, error) =>
            {
                // 복구의 첫 번째 단계입니다. 프로세스에 대한 응답이 더 이상 수신되지 않는 경우그때 구입하세요. 
                // 복원할 수 있는 구입이 없습니다.
                dcUtil.Log("RestorePurchases continuing: " + result + ". 추가 메시지가 없으면 복원할 수 있는 구입이 없습니다.");
                HideLoading();

                if (result == false)
                {
                    Shorts.ShortsUIManager.Instance.ShowPopupNotice(Shorts.CommonUIType.Dark2D, dcUtil.GetLocalizedString("Common", "RESTORENOTHINGEXPLAIN"), null);
                }
                else
                {
                    if (isRestorePurchaseNothing == true)
                    {
                        Shorts.ShortsUIManager.Instance.ShowPopupNotice(Shorts.CommonUIType.Dark2D, dcUtil.GetLocalizedString("Common", "RESTORENOTHINGEXPLAIN"), null);
                    }
                }
            });
        }
        // Otherwise ...
        else
        {
            // We are not running on an Apple device. No work is necessary to restore purchases.
            dcUtil.Log("구입 복원 실패. 이 플랫폼에서는 지원되지 않습니다. 현재 = " + Application.platform);
        }
    }

    /// <summary>
    /// 초기화 
    /// </summary>
    /// <param name="controller"></param>
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 325-358행
    public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
    {
        dcUtil.Log(string.Format("ProcessPurchase: PASS. Product: '{0}'", args.purchasedProduct.definition.id));
        purchasedProduct = args.purchasedProduct;

        // if(bTestPurchaseTwice == false) {
        //     bTestPurchaseTwice = true;
        //     dcUtil.DelayCallbackUnscaledTime(0.1f, ()=>ProcessPurchase(args));
        // }

#if UNITY_IOS
        if(CheckAlreadyHas(purchasedProduct) == true) {
            return PurchaseProcessingResult.Complete;
        }
#endif

#if UNITY_EDITOR
        OnCompletePurchase();
        return PurchaseProcessingResult.Complete;
#endif

        if (isRestorePurchase || onInAppPurchaseSuccess == null)
        {
            isRestorePurchaseNothing = false;
            OnCompletePurchase();
            return PurchaseProcessingResult.Complete;
        }

        isRetry = false;
        RequestCheckReceiptWithCheckServer();

        return PurchaseProcessingResult.Complete;
    }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 388-505행
    public void OnCompletePurchase()
    {
        dcUtil.Log($"{purchasedProduct.definition.id}");
        Debug.Log($"<color=green>buy product complete/color>");
        // #if UNITY_ANDROID
        //         if (args.purchasedProduct.definition.id == "gold_prereg_001") 
        //             return OnProcessPrereg();
        // #endif

        // 콜백이 NULL인 경우 재구매처리 넘어가서 처리해주기.
        if (onInAppPurchaseSuccess == null)
        {
            OnProcessPurchaseRetry();
            isRestorePurchase = true;
            isRestorePurchaseNothing = false;
            // return;
        } else {
            // Shorts.GameInfo.LogEventMMP($"iap_nowait_{purchasedProduct.definition.id.Split(".").Last()}");
        }

        if(isRestorePurchase == false) {
            Shorts.GameInfo.Instance.PayingCount.Value++;
        }

        bPurchaseProcess = false;

        // dcUtil.Log(args.purchasedProduct.receipt);

        if (onInAppPurchaseSuccess == null)
        {
            dcUtil.LogWarning($"콜백 정보가 없습니다. - {purchasedProduct.definition.id}");
        }

        if (isRestorePurchase && (Application.platform == RuntimePlatform.IPhonePlayer ||
            Application.platform == RuntimePlatform.OSXPlayer))
        {
            Shorts.ShortsUIManager.Instance.ShowPopupNotice(Shorts.CommonUIType.Dark2D, dcUtil.GetLocalizedString("Common", "RESTORESUCCESSEXPLAIN"), null);
        }

        m_StoreController.ConfirmPendingPurchase(purchasedProduct);

        processedReceiptList.Add(purchasedProduct.receipt);


        dcUtil.DelayCallbackUnscaledTime(0.1f, () =>
        {
            onInAppPurchaseSuccess?.Invoke(null);
            onInAppPurchaseSuccess = null;

            ConfirmPendingPurchase();
            Debug.Log("OnCompletePurchase complete");
        });
    }


    public void ConfirmPendingPurchase()
    {
        if (m_StoreController == null || purchasedProduct == null)
        {
            return;
        }

        try
        {
            var name = purchasedProduct.definition.id.Split(".").Last();

#if !UNITY_EDITOR
            // TODO : Singular 설치후 할 것
#if USE_SINGULAR
            SingularSDK.InAppPurchase(purchasedProduct, null);
#endif
            Shorts.GameInfo.LogEventMMP("INAPP_BUY");
#endif
            FinalFlow.EventLog.Purchase(Shorts.GameInfo.Instance.purchaseLocation, purchasedProduct.definition.id, purchasedProduct.metadata.isoCurrencyCode, (double)purchasedProduct.metadata.localizedPrice);
            FinalFlow.EventLog.TotalRevenue(purchasedProduct.metadata.isoCurrencyCode, (double)purchasedProduct.metadata.localizedPrice);

            bPurchaseProcess = false;

            Shorts.GameInfo.Instance.IsOnPurchasing = false;

            // Shorts.GameInfo.Instance.LastResultInterstitialSeconds = (int)Time.unscaledTime;
            // Shorts.GameInfo.Instance.LastResumeInterstitialSeconds = (int)Time.unscaledTime;

            if (Shorts.AdManager.Instance != null)
            {
                Shorts.AdManager.Instance.ResetAdTimers();
            }

            Debug.Log("ConfirmPendingPurchase: " + purchasedProduct.definition.id);

            ClearPurchasedProduct(0, "");
            // GameInfo.LogEvent($"IAP_{name.ToUpper()}", LogEventType.Normal);
        }
        catch (System.Exception e)
        {

        }
        finally
        {
            HideLoading();
        }
    }


    public PurchaseProcessingResult OnProcessPurchaseRetry()
    {
        HideLoading();
        dcUtil.Log($"{purchasedProduct.definition.id}");
        Debug.Log($"{purchasedProduct.definition.id}");
        if (restoreProcessCallbackList.ContainsKey(purchasedProduct.definition.id) == true)
        {
            Debug.Log("OnProcessPurchaseRetry: " + purchasedProduct.definition.id);
            // restoreProcessCallbackList[purchasedProduct.definition.id]?.Invoke();
            onInAppPurchaseSuccess = restoreProcessCallbackList[purchasedProduct.definition.id];
        }

        return PurchaseProcessingResult.Complete;
    }
