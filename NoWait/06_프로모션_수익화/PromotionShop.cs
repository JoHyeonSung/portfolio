using UnityEngine;
using UnityEngine.UI;
using AssetKits.ParticleImage;
using TMPro;
namespace Shorts
{
    public class PromotionShop : GameBase
    {
        [SerializeField] private Button[] coinButtons;
        [SerializeField] private TextMeshProUGUI[] coinPrices;
        [SerializeField] private GameObject gameStartObj;
        [SerializeField] private UITimeline uiTimeLine;
        private void Awake()
        {
            for (int i = 0; i < coinButtons.Length; i++)
            {
                int capturedIndex = i;
                RectTransform capturedRect = coinButtons[i].GetComponent<RectTransform>();

                coinButtons[i].onClick.AddListener(() =>
                {
                    BuyCoin(capturedIndex + 1, capturedRect);
                });
            }
        }

        public override void OnCompleteSwipe()
        {
            base.OnCompleteSwipe();
            Show();
            GameInfo.Instance.SetPurchaseLocation(FinalFlow.LogEventPurchaseLocation.PopCoinsExplore);
        }

        public override void OnCompletePrev()
        {
            base.OnCompletePrev();

        }

        public override void OnGameStart()
        {
            base.OnGameStart();
        }

        public void OnEnable()
        {
            for (int i = 0; i < coinButtons.Length; i++)
            {
                coinPrices[i].text = IAPManager.Instance.GetProductPriceISOString("coin" + (i + 1).ToString());
            }
            SetUITimeLine(false);
            SetPlusIconActive(false);
        }

        public void OnDisable()
        {
            ShortsUIManager.Instance.top.SetIsBlock(false);
            SetPlusIconActive(true);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            SetGameStartActive(true);
            SetPromoAddShopFlag();
            ShortsUIManager.Instance.top.SetIsBlock(true);
            gameState = GameState.Ready;

            uiGameStart.ResetTimeline();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < coinButtons.Length; i++)
            {
                coinButtons[i].onClick.RemoveAllListeners();
            }
        }

        public void BuyCoin(int coinID, RectTransform buttonRect)
        {

            int localCoinID = coinID;
            RectTransform localRect = buttonRect;

#if UNITY_EDITOR
            Debug.Log($"BuyCoin 호출: coinID = {localCoinID}");
#endif

            IAPManager.Instance.BuyProductID("coin" + localCoinID.ToString(), (result) =>
            {
#if UNITY_EDITOR
                Debug.Log($"구매 완료 콜백: coinID = {localCoinID}");
#endif
                ProcessBuy(localCoinID, localRect);
            });
        }

        public void ProcessBuy(int coinID, RectTransform buttonRect)
        {
            int coinAmount = 0;
            switch (coinID)
            {
                case 1: coinAmount = 1000; break;
                case 2: coinAmount = 5000; break;
                case 3: coinAmount = 10000; break;
                case 4: coinAmount = 25000; break;
                case 5: coinAmount = 50000; break;
                case 6: coinAmount = 100000; break;
            }
            ShortsUIManager.Instance.ShowUIEffectShopCoin(EUIEffectType.Coin, buttonRect, coinAmount, null);
        }

        private void SetPromoAddShopFlag()
        {
            PlayerPrefs.SetString("PROMOTIONSHOP", dcUtil.ToString(dcUtil.GetLocalTime()));
        }

        private void SetGameStartActive(bool IsActive)
        {
            gameStartObj.SetActive(IsActive);
        }
        private void SetUITimeLine(bool IsActive)
        {
            uiTimeLine.gameObject.SetActive(IsActive);
            uiTimeline.btnLock.gameObject.SetActive(IsActive);
            if (IsActive)
            {
                uiTimeline.LockBtnSetting(true);
            }
        }

        public void SetPlusIconActive(bool IsActive)
        {
            ShortsUIManager.Instance.top.imgPlusIcon.gameObject.SetActive(IsActive);
        }

        public void OnClickStart()
        {
            uiGameStart.OnGameStart();
            uiGameStart.HideAll();
            SetUITimeLine(true);
            GameInfo.LogEventMMP("pop_tap_007");
        }

        public void OnContinue()
        {

            uiGameStart.OnContinue();
            SetUITimeLine(true);
        }
    }
}
