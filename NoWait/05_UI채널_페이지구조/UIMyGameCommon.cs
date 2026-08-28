using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BF;
using DG.Tweening;
using UnityEngine.AddressableAssets;
using System.Threading.Tasks;
using FinalFlow;

namespace Shorts
{
    public class UIMyGameCommon : MonoBehaviour
    {
        [SerializeField] private Color colorTextOn;
        [SerializeField] private Color colorTextOff;

        [SerializeField] private List<BtnCommonBottom> btnList;

        [SerializeField] private Button btnTimeline;
        [SerializeField] private GameObject objTimeline;        // 활성/비활성을 위한 오브젝트


        public AssetReference guidePopupToTimeline;
        public GameObject objGuidePopupToTimeline = null;

        public void Show()
        {
            gameObject.SetActive(true);
            btnList[0].toggle.isOn = true;
            UpdateButtons();
            ShowGuidePopupToTimeline();

            objTimeline.SetActive(GameInfo.Instance.deviceTier == DeviceTier.Medium);

            ShortsUIManager.Instance.top.Show();
        }

        public async Task ShowGuidePopupToTimeline()
        {
            if(GameInfo.Instance.deviceTier != DeviceTier.Medium) return;
            
            if (PlayerPrefs.GetInt("GuidePopupToTimelineCount", 0) == 1)
                return;
            
            if (objGuidePopupToTimeline != null)
                return;

            // PlayerPrefs.SetInt("GuidePopupToTimelineCount", 1);

            if (guidePopupToTimeline != null)
            {
                var handle = guidePopupToTimeline.InstantiateAsync(transform);
                await handle.Task;
                objGuidePopupToTimeline = handle.Result;
                // objGuidePopupToTimeline.transform.position = 
                // btnTimeline.
            }
        }
        public void HideGuidePopupToTimeline()
        {
            if (objGuidePopupToTimeline != null)
            {
                PlayerPrefs.SetInt("GuidePopupToTimelineCount", 1);
                guidePopupToTimeline.ReleaseInstance(objGuidePopupToTimeline);
                objGuidePopupToTimeline = null;
            }
        }

        void OnDisable() {
            ShortsUIManager.Instance.popupUIs.ReleaseAllPopups();
        }

        // 타임라인으로 이동
        public void OnBtnBack()
        {
            MainController.Instance?.mainSoundController.PlayEffect("btn_x");
            MoveToTimeline();
            EventLog.BtnGnb(1);
        }

        public async void MoveToTimeline() {

            // MainController.Instance.mainSoundController.StopBGM();

            MainController.Instance.DeactiveAllGame();
            await MainController.Instance.ActiveTimelineGame();

            gameObject.SetActive(false);
            ShortsUIManager.Instance.HideMyGame();
            ShortsUIManager.Instance.HideShop();
            ShortsUIManager.Instance.HideSetting();
            // GameInfo.Instance.SetShortsMode(ShortsModeType.Timeline);

            // await MainController.Instance.LoadGameToTimelineCurrent();

            HideGuidePopupToTimeline();

            GameInfo.Instance.gamePlayLocation = FinalFlow.LogEventGamePlayLocation.Explore;
        }

        public void OnMyGame(bool flag)
        {
            if (flag)
            {
                MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
                ShortsUIManager.Instance.ShowMyGame();
                ShortsUIManager.Instance.HideShop();
                ShortsUIManager.Instance.HideSetting();
                GameInfo.LogEventMMP("btn_tap_game");
                EventLog.BtnGnb(2);
            }
            UpdateButtons();
        }
        public void OnShop(bool flag)
        {
            if (flag)
            {
                MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
                ShortsUIManager.Instance.ShowShop();
                ShortsUIManager.Instance.HideMyGame();
                ShortsUIManager.Instance.HideSetting();
                GameInfo.LogEventMMP("btn_tap_shop");
                EventLog.BtnGnb(3);
            }
            UpdateButtons();
        }
        public void OnSetting(bool flag)
        {
            if (flag)
            {
                MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
                ShortsUIManager.Instance.ShowSetting();
                ShortsUIManager.Instance.HideShop();
                ShortsUIManager.Instance.HideMyGame();
                EventLog.BtnGnb(4);
            }
            UpdateButtons();
        }

        public void OnClickResetCloudData()
        {
            return;
            StartCoroutine(ResetCloudDataCoroutine());
            IEnumerator ResetCloudDataCoroutine()
            {
                yield return new WaitForSeconds(0.5f);
                var task = GameInfo.Instance.DeleteDataAsync();
                while (task.IsCompleted == false)
                {
                    yield return null;
                }

                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
                );
            }
        }

        void UpdateButtons()
        {
            foreach (var btn in btnList)
            {
                var scale = btn.toggle.isOn ? 1.1f : 1f;
                btn.icon.transform.DOKill();
                btn.icon.transform.DOScale(scale, 0.2f).SetUpdate(true);
                btn.text.color = btn.toggle.isOn ? colorTextOn : colorTextOff;
            }
        }
    }
}