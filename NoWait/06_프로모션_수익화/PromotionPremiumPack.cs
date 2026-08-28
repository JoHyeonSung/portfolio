using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Settings;
using AssetKits.ParticleImage;
using BF;
namespace Shorts
{
    public class PromotionPremiumPack : GameBase
    {

        [Header("TopUI")]
        public GameObject topGoldUI;
        public Transform goldIcon;
        public TextMeshProUGUI txtTopGold;
        public ParticleImage goldEffect;
        [Header("Middle UI")]
        public RectTransform chestIcon;
        private int premiumCoin = 8000;
        [Header("Button")]
        public Button btnBuy;
        public Button btnClose;
        public TextMeshProUGUI txtBuy;

        public override void OnTouchMove(TouchInfo touchInfo)
        {
            base.OnTouchMove(touchInfo);

        }

        public override void OnCompleteSwipe()
        {
            base.OnCompleteSwipe();
            Show(false);
            GameInfo.Instance.SetPurchaseLocation(FinalFlow.LogEventPurchaseLocation.PopPremiumAdsExplore);
        }

        public void Show(bool AsPopup = false)
        {
            gameObject.SetActive(true);
            InitBtnSetting(AsPopup);
            SetTopGold(false);
            SetIsBtn();
            GetTopUIGold();
            GetPriceText();
            if(AsPopup == true) {
                GameInfo.Instance.SetPurchaseLocation(FinalFlow.LogEventPurchaseLocation.PopPremiumAdsOption);
            }
        }

        private void SetIsBtn()
        {
            btnBuy.gameObject.SetActive(true);
            if (PlayerPrefs.GetInt("PREMIUMPACK", 0) == 1 || GameInfo.Instance.GetNoAdsState() == true)
                btnBuy.interactable = false;
            else
                btnBuy.interactable = true;
        }

        public void SetTopGold(bool IsActive)
        {
            topGoldUI.gameObject.SetActive(IsActive);
        }

        public void GetPriceText()
        {
            txtBuy.text = IAPManager.Instance.GetProductPriceISOString("premium_pack");
        }


        private void GetTopUIGold()
        {
            txtTopGold.text = GameInfo.Instance.Gold.ToString();
        }

        private void InitBtnSetting(bool bAsPopup)
        {
            btnClose.gameObject.SetActive(bAsPopup);
            btnClose.onClick.RemoveAllListeners();
            btnClose.onClick.AddListener(OnClose);
        }


        public void OnClose()
        {
            gameObject.SetActive(false);
            ShortsUIManager.Instance.popupUIs.ClosePopupPremiumPack();
        }

        private void ClickBuyShowPopup()
        {
            var desc = LocalizationSettings.StringDatabase.GetLocalizedString(
                               "Common",
                               "UI_NOADS_02");
            ShortsUIManager.Instance.ShowPopupNotice(CommonUIType.Dark3D, desc, null);
        }
        public void FirstParticleFinishedCoin(int coin)
        {
            goldEffect.gameObject.SetActive(true);
            goldEffect.Play();
            GameInfo.Instance.IncreaseShopGold(coin);
            ShortsUIManager.Instance.top.UpdateGold();
            GetTopUIGold();
        }

        #region Button Events
        public void OnClickPremiumPack()
        {

            var msg = dcUtil.GetLocalizedString("Common", "PURCHASE_DESC");
            var uiType = CommonUIType.Dark2D;
            GameInfo.LogEventMMP($"pop_tap_{(int)GameType.Promotion_PremiumPack}");
            ShortsUIManager.Instance.ShowPopupYesNo(uiType, msg, () =>
            {
                IAPManager.Instance.BuyProductID("premium_pack", (result) =>
                {
                    btnBuy.interactable = false;
                    MainController.Instance.OnBuyNoAds();
                    PlayerPrefs.SetInt("PREMIUMPACK", 1);
                    ClickBuyShowPopup();
                    //ShortsUIManager.Instance.ShowUIEffectCoinOverUI(EUIEffectType.Coin, chestIcon.GetComponent<RectTransform>(), goldIcon, () => { FirstParticleFinishedCoin(premiumCoin); }, null);
                    ShortsUIManager.Instance.ShowUIEffectShopCoin(EUIEffectType.Coin, chestIcon.GetComponent<RectTransform>(), premiumCoin, null);
                });
            }, () =>
            {
                ShortsUIManager.Instance.ShowPopupNotice(uiType, dcUtil.GetLocalizedString("Common", "CANCEL_IT"), null);
            });
        }
        #endregion
    }
}