using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Settings;

namespace Shorts
{
    public class PromotionNoAds : GameBase
    {

        public Button buttonBuy;
        public TextMeshProUGUI Buy_Text;
        public Button buttonClose;
        [Header("TopUI")]
        public GameObject topGoldUI;
        public TextMeshProUGUI topUIGold_Text;
        [Header("Multilple")]
        public TextMeshProUGUI multiple_Text;
        private int multiple = 40;
        private bool IsChannel = false;

        public override void OnCompleteSwipe()
        {
            base.OnCompleteSwipe();
            Show(false);
            GameInfo.Instance.SetPurchaseLocation(FinalFlow.LogEventPurchaseLocation.PopRemoveAdsExplore);
        }

        public void Show(bool bAsPopup = false)
        {
            gameObject.SetActive(true);
            Init(bAsPopup);
        }

        private void Init(bool bAsPopup)
        {
            InitBtnSetting(bAsPopup);
            GetMultipleText();
            GetPriceText();
            GetTopUI();
            InitTopSet(false);
            ClickBuyNoAds();
        }

        private void InitTopSet(bool IsActive)
        {
            topGoldUI.gameObject.SetActive(IsActive);
        }

        public void OnClose()
        {
            gameObject.SetActive(false);
            ShortsUIManager.Instance.popupUIs.ClosePopupNoAds();
            // ShortsUIManager.Instance.ClosePromotion();
        }

        // public void OnClickBuy()
        // {
        //     var msg = dcUtil.GetLocalizedString("Common", "PURCHASE_DESC");
        //     var uiType = CommonUIType.Dark2D;
        //     ShortsUIManager.Instance.ShowPopupYesNo(uiType, msg, () =>
        //     {
        //         buttonBuy.interactable = false;
        //         MainController.Instance.OnBuyNoAds();
        //         ShortsUIManager.Instance.ShowPopupNotice(uiType, dcUtil.GetLocalizedString("Common", "PURCHASE_SUCCESS"), null);
        //     }, () =>
        //     {
        //         ShortsUIManager.Instance.ShowPopupNotice(uiType, dcUtil.GetLocalizedString("Common", "CANCEL_IT"), null);
        //     });
        // }

        private void InitBtnSetting(bool bAsPopup)
        {
            buttonClose.gameObject.SetActive(bAsPopup);
            buttonClose.onClick.RemoveAllListeners();
            buttonClose.onClick.AddListener(OnClose);
        }

        private void GetPriceText()
        {
            Buy_Text.text = IAPManager.Instance.GetProductPriceISOString("remove_ads");
        }

        private void GetMultipleText()
        {
            multiple_Text.text = LocalizationSettings.StringDatabase.GetLocalizedString(
                               "Common",
                               "UI_MULTIPLE_01",
                               arguments: new object[] { multiple });
        }

        private void GetTopUI()
        {
            topUIGold_Text.text = GameInfo.Instance.Gold.ToString();
        }

        private void ClickBuyNoAds()
        {
            buttonBuy.gameObject.SetActive(true);
            if (GameInfo.Instance.PurchaseNoAds || PlayerPrefs.GetInt("PREMIUMPACK", 0) == 1)
                buttonBuy.interactable = false;
            else
                buttonBuy.interactable = true;
        }

        private void ClickBuyShowPopup()
        {
            var desc = LocalizationSettings.StringDatabase.GetLocalizedString(
                               "Common",
                               "UI_NOADS_02");
            ShortsUIManager.Instance.ShowPopupNotice(CommonUIType.Dark3D, desc, null);
        }

        #region Button Events
        public void OnClickBuyNoAds()
        {
            var msg = dcUtil.GetLocalizedString("Common", "PURCHASE_DESC");
            var uiType = CommonUIType.Dark2D;
            
            GameInfo.LogEventMMP($"pop_tap_{(int)GameType.Promotion_NoAds}");
            ShortsUIManager.Instance.ShowPopupYesNo(uiType, msg, () =>
            {
                IAPManager.Instance.BuyProductID("remove_ads", (result) =>
                {
                    buttonBuy.interactable = false;
                    MainController.Instance.OnBuyNoAds();
                    GameInfo.Instance.PurchaseNoAds = true;
                    ClickBuyNoAds();
                    ClickBuyShowPopup();
                });
            }, () =>
            {
                ShortsUIManager.Instance.ShowPopupNotice(uiType, dcUtil.GetLocalizedString("Common", "CANCEL_IT"), null);
            });
        }
        #endregion
    }
}