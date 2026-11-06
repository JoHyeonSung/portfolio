using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


namespace Shorts
{
    public class PromotionAddNewGame : GameBase
    {
        public Button btnClose;

        public override void OnCompleteSwipe()
        {
            base.OnCompleteSwipe();
            Show(false);
        }

        public void Show(bool bAsPopup = false)
        {
            gameObject.SetActive(true);
            InitSettings(bAsPopup);
            SetPromoAddNewGameFlag();
            GameInfo.LogEventMMP($"pop_tap_{(int)GameType.Promotion_AddNewGame}");
        }

        public void InitSettings(bool bAsPopup)
        {
            btnClose.gameObject.SetActive(bAsPopup);
            btnClose.onClick.RemoveAllListeners();
            btnClose.onClick.AddListener(OnClose);
        }

        private void SetPromoAddNewGameFlag()
        {
            PlayerPrefs.SetString("ADDNEWGAME", dcUtil.ToString(dcUtil.GetLocalTime()));
        }

        public void OnClose()
        {
            gameObject.SetActive(false);
            ShortsUIManager.Instance.ClosePromotion();
        }

    }
}