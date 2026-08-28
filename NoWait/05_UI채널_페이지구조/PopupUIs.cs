using System.Collections;
using System.Collections.Generic;
using Shorts;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using MiniGameUtils;
using UnityEngine.AddressableAssets;
using System.Threading.Tasks;

namespace Shorts
{
    public class PopupUIs : HMonoBehaviour
    {
        [Header("UI Popups")]
        public Image imageBG;

        [Header("Addressable Popups")]
        public AssetReferenceGameObject refPopupBuyBestPack;
        public AssetReferenceGameObject refPopupBuyHeartPack1;
        public AssetReferenceGameObject refPopupBuyLimitedHeart;
        public AssetReferenceGameObject refPopupBuyLimitedHeartPack;
        public AssetReferenceGameObject refPopupBuyTotalScorePack;
        public AssetReferenceGameObject refPopupGiftTotalScore;
        public AssetReferenceGameObject refPopupConfirmBig;
        public AssetReferenceGameObject refPopupFirstDayHeartBonus;
        public AssetReferenceGameObject refPopupFirstDayTicketBonus;

        [Header("Popup Parent Layer")]
        public Transform panelPopupLayer;

        // 생성된 인스턴스 캐시
        [SerializeField] private UIPopupBuyBestPack instPopupBuyBestPack;
        [SerializeField] private UIPopupBuyHeartPack1 instPopupBuyHeartPack1;
        [SerializeField] private UIPopupBuyLimitedHeart instPopupBuyLimitedHeart;
        [SerializeField] private UIPopupBuyLimitedHeartPack instPopupBuyLimitedHeartPack;
        [SerializeField] private UIPopupBuyTotalScorePack instPopupBuyTotalScorePack;
        [SerializeField] private UIPopupGiftTotalScore instPopupBuyGiftTotalScore;

        [SerializeField] private UIPopupFirstDayHeartBonus instPopupFirstDayHeartBonus;
        [SerializeField] private UIPopupFirstDayTicketBonus instPopupFirstDayTicketBonus;

        [SerializeField] private PromotionNoAds instPopupNoAds;
        [SerializeField] private PromotionRewardAds instPopupRewardAds;
        [SerializeField] private PromotionPremiumPack instPopupPremiumPack;
        [SerializeField] private PromotionAttendance instPopupAttendance;

        [SerializeField] private UIPopupConfirm instPopupConfirmBig;

        [Header("Panel")]
        [SerializeField] private PanelCheerUp panelCheerUp;


        HashSet<PopupBase> activePopups = new();

        private Stack<PopupBase> popupStacks = new();

        public int PopupCount => popupStacks.Count;
        public bool HasPopup => popupStacks.Count > 0;


        public void PushPopup(PopupBase popup)
        {
            if (!popupStacks.Contains(popup))
            {
                popupStacks.Push(popup);
                popup.transform.SetAsLastSibling();
                UpdateBG();
            }
        }

        public void PopPopup(PopupBase popup)
        {
            if (popupStacks.Count > 0 && popupStacks.Peek() == popup)
            {
                popupStacks.Pop();
            }
            else
            {
                // 예외
            }

            UpdateBG();
            StackRefresh();
#if UNITY_EDITOR
            Debug.Log($"현재 팝업 개수 - {popupStacks.Count}");
#endif // UNITY_EDITOR
        }

        public void StackRefresh()
        {
            if (popupStacks.Count > 0)
            {
                foreach (var popup in popupStacks)
                {
                    popup.RefreshUI();
                }
            }
        }

        public PopupBase GetTopPopup()
        {
            return popupStacks.Count > 0 ? popupStacks.Peek() : null;
        }

        public bool CloseTopPopup()
        {
            if (popupStacks.Count > 0)
            {
                var topPopup = popupStacks.Peek();
                topPopup.Hide();
                return true;
            }
            return false;
        }

        public void CloseAllPopups()
        {
            while (popupStacks.Count > 0)
            {
                var popup = popupStacks.Pop();
                popup.gameObject.SetActive(false);
            }
            UpdateBG();
        }

        public void UpdateBG()
        {
            imageBG.enabled = popupStacks.Count > 0;
        }

        public void SetBG(bool active, PopupBase popup)
        {
            if (active)
            {
                activePopups.Add(popup);
            }
            else
            {
                activePopups.Remove(popup);
            }
            imageBG.enabled = activePopups.Count > 0;
        }


#if UNITY_EDITOR
        [Button]
#endif
        public async void OpenUIPopupBuyBestPack()
        {
            if (instPopupBuyBestPack == null && refPopupBuyBestPack.RuntimeKeyIsValid())
            {
                var handle = refPopupBuyBestPack.InstantiateAsync(panelPopupLayer);
                await handle.Task;
                instPopupBuyBestPack = handle.Result.GetComponent<UIPopupBuyBestPack>();
            }
            if (instPopupBuyBestPack != null) instPopupBuyBestPack.Show(this);
        }

#if UNITY_EDITOR
        [Button]
#endif
        public async void OpenUIPopupBuyHeartPack1()
        {
            if (instPopupBuyHeartPack1 == null && refPopupBuyHeartPack1.RuntimeKeyIsValid())
            {
                var handle = refPopupBuyHeartPack1.InstantiateAsync(panelPopupLayer);
                await handle.Task;
                instPopupBuyHeartPack1 = handle.Result.GetComponent<UIPopupBuyHeartPack1>();
            }
            if (instPopupBuyHeartPack1 != null) instPopupBuyHeartPack1.Show(this);
        }

#if UNITY_EDITOR
        [Button]
#endif
        public async void OpenUIPopupBuyLimitedHeart()
        {
            if (instPopupBuyLimitedHeart == null && refPopupBuyLimitedHeart.RuntimeKeyIsValid())
            {
                var handle = refPopupBuyLimitedHeart.InstantiateAsync(panelPopupLayer);
                await handle.Task;
                instPopupBuyLimitedHeart = handle.Result.GetComponent<UIPopupBuyLimitedHeart>();
            }
            if (instPopupBuyLimitedHeart != null) instPopupBuyLimitedHeart.Show(this);
        }

#if UNITY_EDITOR
        [Button]
#endif
        public async void OpenUIPopupBuyLimitedHeartPack()
        {
            if (instPopupBuyLimitedHeartPack == null && refPopupBuyLimitedHeartPack.RuntimeKeyIsValid())
            {
                var handle = refPopupBuyLimitedHeartPack.InstantiateAsync(panelPopupLayer);
                await handle.Task;
                instPopupBuyLimitedHeartPack = handle.Result.GetComponent<UIPopupBuyLimitedHeartPack>();
            }
            if (instPopupBuyLimitedHeartPack != null) instPopupBuyLimitedHeartPack.Show(this);
        }

#if UNITY_EDITOR
        [Button]
#endif
        public async void OpenUIPopupBuyTotalScorePack()
        {
            if (instPopupBuyTotalScorePack == null && refPopupBuyTotalScorePack.RuntimeKeyIsValid())
            {
                var handle = refPopupBuyTotalScorePack.InstantiateAsync(panelPopupLayer);
                await handle.Task;
                instPopupBuyTotalScorePack = handle.Result.GetComponent<UIPopupBuyTotalScorePack>();
            }
            if (instPopupBuyTotalScorePack != null) instPopupBuyTotalScorePack.Show(this);
        }

#if UNITY_EDITOR
        [Button]
#endif
        public async void OpenUIPopupGiftTotalScore()
        {
            if (instPopupBuyGiftTotalScore == null && refPopupGiftTotalScore.RuntimeKeyIsValid())
            {
                var handle = refPopupGiftTotalScore.InstantiateAsync(panelPopupLayer);
                await handle.Task;
                instPopupBuyGiftTotalScore = handle.Result.GetComponent<UIPopupGiftTotalScore>();
            }
            if (instPopupBuyGiftTotalScore != null) instPopupBuyGiftTotalScore.Show(this);
        }

#if UNITY_EDITOR
        [Button]
#endif
        public async void OpenUIPopupFirstDayHeartBonus(UnityAction cbOk = null)
        {
            if (instPopupFirstDayHeartBonus == null && refPopupFirstDayHeartBonus.RuntimeKeyIsValid())
            {
                var handle = refPopupFirstDayHeartBonus.InstantiateAsync(panelPopupLayer);
                await handle.Task;
                instPopupFirstDayHeartBonus = handle.Result.GetComponent<UIPopupFirstDayHeartBonus>();
            }
            if (instPopupFirstDayHeartBonus != null)
            {
                if (cbOk != null) instPopupFirstDayHeartBonus.onOK.AddListener(cbOk);
                instPopupFirstDayHeartBonus.Show(this);
            }
        }

#if UNITY_EDITOR
        [Button]
#endif
        public async void OpenUIPopupFirstDayTicketBonus(UnityAction cbOk = null)
        {
            if (instPopupFirstDayTicketBonus == null && refPopupFirstDayTicketBonus.RuntimeKeyIsValid())
            {
                var handle = refPopupFirstDayTicketBonus.InstantiateAsync(panelPopupLayer);
                await handle.Task;
                instPopupFirstDayTicketBonus = handle.Result.GetComponent<UIPopupFirstDayTicketBonus>();
            }
            if (instPopupFirstDayTicketBonus != null)
            {
                if (cbOk != null) instPopupFirstDayTicketBonus.onOK.AddListener(cbOk);
                instPopupFirstDayTicketBonus.Show(this);
            }
        }

        public void ReleaseAllPopups()
        {
            if (instPopupBuyBestPack != null) { refPopupBuyBestPack.ReleaseInstance(instPopupBuyBestPack.gameObject); instPopupBuyBestPack = null; }
            if (instPopupBuyHeartPack1 != null) { refPopupBuyHeartPack1.ReleaseInstance(instPopupBuyHeartPack1.gameObject); instPopupBuyHeartPack1 = null; }
            if (instPopupBuyLimitedHeart != null) { refPopupBuyLimitedHeart.ReleaseInstance(instPopupBuyLimitedHeart.gameObject); instPopupBuyLimitedHeart = null; }
            if (instPopupBuyLimitedHeartPack != null) { refPopupBuyLimitedHeartPack.ReleaseInstance(instPopupBuyLimitedHeartPack.gameObject); instPopupBuyLimitedHeartPack = null; }
            if (instPopupBuyTotalScorePack != null) { refPopupBuyTotalScorePack.ReleaseInstance(instPopupBuyTotalScorePack.gameObject); instPopupBuyTotalScorePack = null; }
            if (instPopupBuyGiftTotalScore != null) { refPopupGiftTotalScore.ReleaseInstance(instPopupBuyGiftTotalScore.gameObject); instPopupBuyGiftTotalScore = null; }
            if (instPopupFirstDayHeartBonus != null) { refPopupFirstDayHeartBonus.ReleaseInstance(instPopupFirstDayHeartBonus.gameObject); instPopupFirstDayHeartBonus = null; }
            if (instPopupFirstDayTicketBonus != null) { refPopupFirstDayTicketBonus.ReleaseInstance(instPopupFirstDayTicketBonus.gameObject); instPopupFirstDayTicketBonus = null; }
        }


        public async Task<GameObject> InitPopupToPanel(Transform panel, AssetReferenceGameObject prefabRef)
        {
            var handle = prefabRef.InstantiateAsync(panel.transform);
            await handle.Task;
            var popup = handle.Result;
            popup.transform.localScale = Vector3.one;
            return popup;
        }

        #if UNITY_EDITOR
        [Button]
        #endif
        public async Task OpenPopupNoAds()
        {
            var popup = await InitPopupToPanel(panelPopupLayer, MainController.Instance.gameListProperty.promotionNoAds.prefabRef);
            var promotion = popup.GetComponent<PromotionNoAds>();
            if (promotion != null) {
                instPopupNoAds = promotion;
                promotion.Show(true);
            }
        }
        public void ClosePopupNoAds() {
            if(instPopupNoAds != null) {
                MainController.Instance.gameListProperty.promotionNoAds.prefabRef.ReleaseInstance(instPopupNoAds.gameObject);
                instPopupNoAds = null;
            }
        }

        #if UNITY_EDITOR
        [Button]
        #endif
        public async Task OpenPopupPremiumPack()
        {
            var popup = await InitPopupToPanel(panelPopupLayer, MainController.Instance.gameListProperty.promotionPremiumPack.prefabRef);
            var promotion = popup.GetComponent<PromotionPremiumPack>();
            if (promotion != null) {
                instPopupPremiumPack = promotion;
                promotion.Show(true);
            }
        }
        public void ClosePopupPremiumPack() {
            if(instPopupPremiumPack != null) {
                MainController.Instance.gameListProperty.promotionPremiumPack.prefabRef.ReleaseInstance(instPopupPremiumPack.gameObject);
                instPopupPremiumPack = null;
            }
        }

        #if UNITY_EDITOR
        [Button]
        #endif
        public async Task OpenPopupRewardAds()
        {
            var popup = await InitPopupToPanel(panelPopupLayer, MainController.Instance.gameListProperty.promotionRewardAds.prefabRef);
            var promotion = popup.GetComponent<PromotionRewardAds>();
            if (promotion != null) {
                instPopupRewardAds = promotion;
                promotion.Show(true);
            }
        }
        public void ClosePopupRewardAds() {
            if(instPopupRewardAds != null) {
                MainController.Instance.gameListProperty.promotionRewardAds.prefabRef.ReleaseInstance(instPopupRewardAds.gameObject);
                instPopupRewardAds = null;
            }
        }

        #if UNITY_EDITOR
        [Button]
        #endif
        public async Task OpenPopupAttendance()
        {
            var popup = await InitPopupToPanel(panelPopupLayer, MainController.Instance.gameListProperty.promotionAttendance.prefabRef);
            var promotion = popup.GetComponent<PromotionAttendance>();
            if (promotion != null) {
                instPopupAttendance = promotion;
                promotion.Show(true);
            }
        }
        public void ClosePopupAttendance() {
            if(instPopupAttendance != null) {
                MainController.Instance.gameListProperty.promotionAttendance.prefabRef.ReleaseInstance(instPopupAttendance.gameObject);
                instPopupAttendance = null;
            }
        }

        public async void OpenUIPopupConfirmBigDescription(string desc, CommonUIType uiType, UIPopupConfirmType popupType, UnityAction cbOk) {
            if (instPopupConfirmBig == null && refPopupConfirmBig.RuntimeKeyIsValid())
            {
                var handle = refPopupConfirmBig.InstantiateAsync(panelPopupLayer);
                await handle.Task;
                instPopupConfirmBig = handle.Result.GetComponent<UIPopupConfirm>();
            }
            if (instPopupConfirmBig != null) instPopupConfirmBig.ShowConfirmDescription(desc, uiType, ()=>{
                cbOk?.Invoke();
                if (instPopupConfirmBig != null) {
                    refPopupConfirmBig.ReleaseInstance(instPopupConfirmBig.gameObject);
                    instPopupConfirmBig = null;
                }
            });
        }


#if UNITY_EDITOR
        [Button]
#endif
        public async Task OpenPanelCheerUp()
        {
            if (panelCheerUp != null)
            {
                await panelCheerUp.Show();
            }
        }
    }
}
