using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Settings;
using AssetKits.ParticleImage;
using FinalFlow;

namespace Shorts
{
    public class PromotionRewardAds : GameBase
    {
        public Transform topGoldUI;
        public ParticleImage topGoldFx;
        public TextMeshProUGUI topGoldText;
        public RectTransform btnGoldRect;
        public Button btnBack;

        public Button AdBtnGroup;
        public TextMeshProUGUI rewardText;
        public GameObject ObtainCompleteGroup;

        private int rewardGold = GameInfo.PromotionRewardAdCoin;

        public override void OnCompleteSwipe()
        {
            base.OnCompleteSwipe();
            Show(false);
        }

        public void Show(bool bAsPopup = false)
        {
            gameObject.SetActive(true);
            InitBtnSetting(bAsPopup);
            ActiveBtn(true);
            SetBtn();

            rewardText.text = rewardGold.ToString();

            if(AdBtnGroup.gameObject.activeSelf == true) {
                GameInfo.Instance.SetAdPlacement(LogEventPlacement.RwBonusCoin); 
            }
        }

        private void SetBtn()
        {
            if (dcUtil.GetElapseTime(PlayerPrefs.GetString("REWARDADS", dcUtil.ToString(dcUtil.GetLocalTimeDefault()))) < GameInfo.PromotionRewardAdRegenSec)
                ActiveBtn(false);
            else
                ActiveBtn(true);
        }

        private void InitBtnSetting(bool bAsPopup)
        {
            btnBack.gameObject.SetActive(bAsPopup);
            btnBack.onClick.RemoveAllListeners();
            btnBack.onClick.AddListener(OnClose);
        }

        private void ActiveBtn(bool active)
        {
            AdBtnGroup.gameObject.SetActive(active);
            ObtainCompleteGroup.SetActive(!active);
        }

        private void GetTopUIGold()
        {
            topGoldText.text = GameInfo.Instance.Gold.ToString();
        }

        public void FirstParticleFinishedCoin(int coin)
        {
            topGoldFx.gameObject.SetActive(true);
            topGoldFx.Play();
            GameInfo.Instance.IncreaseShopGold(coin);
            ShortsUIManager.Instance.top.UpdateGold();
            GetTopUIGold();
        }

        public void OnClose()
        {
            gameObject.SetActive(false);
            ShortsUIManager.Instance.popupUIs.ClosePopupRewardAds();
        }

        /// <summary>
        /// 광고 붙이고 처리 필요
        /// </summary>
        public void OnClickReward()
        {
            GameInfo.LogEventMMP($"pop_tap_{(int)GameType.Promotion_RewardAds}");
            AdManager.Instance.ShowRewardedAd(() =>
            {
                AdManager.Instance.HideLoading();
                PlayerPrefs.SetString("REWARDADS", dcUtil.ToString(dcUtil.GetLocalTime()));
                ActiveBtn(false);
                // ShortsUIManager.Instance.ShowUIEffectCoinOverUI(EUIEffectType.Coin, btnGoldRect.GetComponent<RectTransform>(), topGoldUI, () => { FirstParticleFinishedCoin(rewardGold); }, null);
                ShortsUIManager.Instance.ShowUIEffectShopCoin(EUIEffectType.Coin, btnGoldRect.GetComponent<RectTransform>(), rewardGold, null);
                EventLog.CurrencyEarn(rewardGold, LogEventCurrencyEarnSource.RewardAd, false);
                EventLog.RewardAdComplete(GameInfo.Instance.adPlacement, LogEventRewardType.Coin, rewardGold);
            });

        }
    }
}