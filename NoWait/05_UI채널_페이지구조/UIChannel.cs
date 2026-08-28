using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Remoting.Channels;
using System.Threading.Tasks;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace Shorts
{
    public class UIChannel : MonoBehaviour
    {
        [SerializeField] private GameObject prefabBtnStage;

        [SerializeField] private Image imgIcon;
        [SerializeField] private TextMeshProUGUI txtName;
        [SerializeField] private Toggle toggleLike;
        [SerializeField] private Toggle toggleStar;
        [SerializeField] private TextMeshProUGUI txtNeedMoreStages;

        [Header("진행도")]
        [SerializeField] private GameObject groupProgress;
        [SerializeField] private Image imgProgress;
        [SerializeField] private TextMeshProUGUI txtProgress;

        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform panelStageList;
        [SerializeField] private PanelEndless panelEndless;
        [SerializeField] private List<Button> btnMoreList;
        [SerializeField] private List<BtnChannelStage> stagesList;
        [SerializeField] private GameObject currentStageArrow;

        [Header("스테이지 페이지")]
        [SerializeField] private GameObject groupPage;
        [SerializeField] private TextMeshProUGUI txtPage;
        [SerializeField] private GameObject groupPageDesc;
        [SerializeField] private TextMeshProUGUI txtPageDesc;
        [SerializeField] private Button btnPrevPage;
        [SerializeField] private Button btnNextPage;
        public int curPage = 0;
        public int lastPage = 0;
        public int maxPage = 0;

        [SerializeField] private PanelFeatured panelFeatured;



        [SerializeField] private GameBaseProperty gameBaseProperty;

        [SerializeField] private bool isFromHome = false;
        [SerializeField] private Texture2D ShortsIcon;
        private const int FEEDBACK_NEED_MORE = 1;
        private const int FEEDBACK_INTERESTING = 2;
        private const int FEEDBACK_ADD_UPDATE = 3;
        public void SetAsFromHome(bool bFromHome)
        {
            isFromHome = bFromHome;
        }


        public void Show(GameBaseProperty gameBaseProperty)
        {
            MainController.Instance.mainSoundController.PlayBGM();

            this.gameBaseProperty = gameBaseProperty;
            gameObject.SetActive(true);
            txtName.text = gameBaseProperty.GetGameName();
            imgIcon.sprite = gameBaseProperty.icon;

            if(panelFeatured != null) {
                panelFeatured.Init(gameBaseProperty);
            }

            toggleLike.SetIsOnWithoutNotify(gameBaseProperty.IsLiked);
            toggleStar.SetIsOnWithoutNotify(gameBaseProperty.IsStared);

            ShortsUIManager.Instance.top.Show();

            UpdateProgress();

            if(panelStageList != null) panelStageList.gameObject?.SetActive(false);
            if(panelEndless != null) panelEndless.gameObject?.SetActive(false);

            currentStageArrow?.SetActive(false);

            curPage = 0;

            switch (gameBaseProperty.gamePlayType)
            {
                case GamePlayType.StageStar:
                case GamePlayType.Stage: ShowAsStageMode(gameBaseProperty); break;
                case GamePlayType.EndlessScore: ShowAsEndlessScoreMode(gameBaseProperty); break;
                case GamePlayType.Endless: ShowAsEndlessMode(gameBaseProperty); break;
            }

            GameInfo.Instance.SetShortsMode(ShortsModeType.Channel);
            scrollRect.verticalNormalizedPosition = 1f;
        }

        public async void ShowAsStageMode(GameBaseProperty gameBaseProperty)
        {
            panelStageList.gameObject.SetActive(true);
            
            txtNeedMoreStages.text = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "FEEDBACK_MSG1");

            UpdateFeedbackButtons(btnMoreList);

            switch(MainController.Instance.gameListProperty.stageListType) {
                case StageListType.Full:
                    ShowStageListAsFullList(gameBaseProperty);
                    break;
                case StageListType.Page:
                    ShowStageListAsPageMode(gameBaseProperty);
                    break;
            }

            
        }

        public async void ShowStageListAsFullList(GameBaseProperty gameBaseProperty) {
            groupPage.SetActive(false);
            groupPageDesc.SetActive(false);

            var maxStage = gameBaseProperty.stageCount;
            for (var i = 0; i < stagesList.Count; ++i)
            {
                stagesList[i].gameObject.SetActive(i < maxStage);
            }

            BtnChannelStage currentStageBtn = null;

            for (var i = 0; i < maxStage; ++i)
            {
                BtnChannelStage btn = null;
                if (stagesList.Count > i)
                {
                    stagesList[i].gameObject.SetActive(true);
                    btn = stagesList[i];
                }
                else
                {
                    var obj = Instantiate(prefabBtnStage, panelStageList.transform);
                    btn = obj.GetComponent<BtnChannelStage>();
                    stagesList.Add(btn);
                }
                if (btn != null)
                {
                    btn.Init(gameBaseProperty, i + 1);
                }

                if (i + 1 == gameBaseProperty.LastStageId)
                {
                    currentStageBtn = btn;
                    currentStageArrow.SetActive(true);
                    currentStageArrow.transform.SetParent(currentStageBtn.transform);
                    currentStageArrow.transform.localScale = Vector3.one;
                    currentStageArrow.transform.localPosition = Vector3.zero;
                }
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);

            await Task.Yield();

            if (currentStageBtn != null)
            {
                dcUtil.SetScrollPos(scrollRect, currentStageBtn.gameObject);
            }
        }
        public async void ShowStageListAsPageMode(GameBaseProperty gameBaseProperty) {
            var maxStage = gameBaseProperty.stageCount;
            var stageCountPerPage = MainController.Instance.gameListProperty.stageCountPerPage;
            if(curPage == 0) {
                curPage = Mathf.CeilToInt((float)gameBaseProperty.LastStageId / (float)stageCountPerPage);
                maxPage = Mathf.CeilToInt((float)maxStage / (float)stageCountPerPage);
                lastPage = Mathf.CeilToInt((float)gameBaseProperty.LastStageId / (float)stageCountPerPage);
            }
            var stageCount = (curPage < maxPage) ? stageCountPerPage : (maxStage % stageCountPerPage);
            var stageBegin = (curPage-1) * stageCountPerPage + 1;
            var stageEnd = stageBegin + stageCount - 1;

            groupPage.SetActive(maxPage > 1 && lastPage > 1);
            groupPageDesc.SetActive(lastPage < maxPage);
            txtPageDesc.text = dcUtil.GetLocalizedStringFormat("Common", "CHANNEL_PAGE_DESC", stageCountPerPage*lastPage);

            UpdatePage();

            for (var i = 0; i < stagesList.Count; ++i)
            {
                stagesList[i].gameObject.SetActive(i < stageCount);
            }

            BtnChannelStage currentStageBtn = null;

            for (var i = 0; i < stageCount; ++i)
            {
                int stageId = stageBegin + i;
                BtnChannelStage btn = null;
                if (stagesList.Count > i)
                {
                    stagesList[i].gameObject.SetActive(true);
                    btn = stagesList[i];
                }
                else
                {
                    var obj = Instantiate(prefabBtnStage, panelStageList.transform);
                    btn = obj.GetComponent<BtnChannelStage>();
                    stagesList.Add(btn);
                }
                if (btn != null)
                {
                    btn.Init(gameBaseProperty, stageId);
                }

                if (stageId == gameBaseProperty.LastStageId)
                {
                    currentStageBtn = btn;
                    currentStageArrow.SetActive(true);
                    currentStageArrow.transform.SetParent(currentStageBtn.transform);
                    currentStageArrow.transform.localScale = Vector3.one;
                    currentStageArrow.transform.localPosition = Vector3.zero;
                }
            }

            if(currentStageBtn == null) {
                currentStageArrow.SetActive(false);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);

            // await Task.Yield();

            // if (currentStageBtn != null)
            // {
            //     dcUtil.SetScrollPos(scrollRect, currentStageBtn.gameObject);
            // }
        }
        void UpdatePage() {
            txtPage.text = $"{curPage} / {lastPage}";
            btnPrevPage.interactable = curPage > 1;
            btnNextPage.interactable = lastPage > curPage;
        }
        public void OnMovePrevPage() {
            curPage--;
            ShowStageListAsPageMode(gameBaseProperty);
        }
        public void OnMoveNextPage() {
            curPage++;
            ShowStageListAsPageMode(gameBaseProperty);
        }

        public void ShowAsEndlessScoreMode(GameBaseProperty gameBaseProperty)
        {
            panelEndless.gameObject.SetActive(true);
            txtNeedMoreStages.text = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "FEEDBACK_MSG4");
            panelEndless.Init(gameBaseProperty, async () => await OnEndlessGameStart());

            UpdateFeedbackButtons(btnMoreList);
        }

        public void ShowAsEndlessMode(GameBaseProperty gameBaseProperty)
        {
            ShowAsEndlessScoreMode(gameBaseProperty);
        }

        private void UpdateFeedbackButtons(List<Button> buttonList)
        {
            bool IsNeedMoreStage = !gameBaseProperty.IsChannelNeedMore;
            bool IsInteresting = !gameBaseProperty.IsChannelInteresting;
            bool IsAddUpdate = !gameBaseProperty.IsChannelAddUpdate;
            buttonList[0].interactable = IsNeedMoreStage;
            buttonList[1].interactable = IsInteresting;
            buttonList[2].interactable = IsAddUpdate;
        }

        public void ShowFeedBackButton(GamePlayType playType)
        {
            switch (playType)
            {
                case GamePlayType.Stage:
                case GamePlayType.StageStar:
                    UpdateFeedbackButtons(btnMoreList);
                    break;
            }
        }

        public void OnBtnHome()
        {
            MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
            gameObject.SetActive(false);
            GameInfo.LogEventMMP("btn_tap_home");
            ShortsUIManager.Instance.ShowMyGamePage();
        }
        public void OnBtnBack()
        {
            MainController.Instance?.mainSoundController.PlayEffect("btn_x");
            gameObject.SetActive(false);
            if (ShortsUIManager.Instance.HasMyGamePageInPageStack())
            {
                ShortsUIManager.Instance.ShowMyGamePage();
            }
            else
            {
                MainController.Instance.ActiveTimelineGame();
                SetAsFromHome(false);
                // MainController.Instance.mainSoundController.StopBGM();
            }
        }
        public async Task OnStageGameStart(int stageId)
        {
            await ShortsUIManager.Instance.ShowLoading(()=>MainController.Instance.InitChannelGameToPanel(gameBaseProperty, stageId));
            ShortsUIManager.Instance.HideChannel();
            await MainController.Instance.DestroyGame();
        }
        public async Task OnEndlessGameStart()
        {
            await ShortsUIManager.Instance.ShowLoading(()=>MainController.Instance.InitChannelGameToPanel(gameBaseProperty, 1));
            ShortsUIManager.Instance.HideChannel();
        }

        public void OnLike(bool flag)
        {
            MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
            gameBaseProperty.IsLiked = flag;
            var pos = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f);
            var msg = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "UI_LIKE");
            ShortsUIManager.Instance.ToastMessage(msg, pos);
            GameInfo.LogEventMMP($"game_like_{(int)gameBaseProperty.type:D3}");
            if(flag == true)
                FinalFlow.EventLog.FeedbackLike();


            // IsLiked 업데이트 후 동기화
            GameInfo.Instance.SyncChannelGameSaveData(gameBaseProperty.type, gameBaseProperty);
        }
        public void OnStar(bool flag)
        {
            MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
            gameBaseProperty.IsStared = flag;
            var pos = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f);
            var msg = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "UI_FAVORITES");
            ShortsUIManager.Instance.ToastMessage(msg, pos);
            GameInfo.LogEventMMP($"game_bookmark_{(int)gameBaseProperty.type:D3}");
            if(flag == true)
                FinalFlow.EventLog.FeedbackBookmark();

            // IsStared 업데이트 후 동기화
            GameInfo.Instance.SyncChannelGameSaveData(gameBaseProperty.type, gameBaseProperty);
        }

        public void OnFeedback(int index)
        {
            PlayFeedbackSound();
            ShowFeedbackThankYouMessage();
            SetFeedbackProperty(index);
            UpdateFeedbackButtons(btnMoreList);
            LogFeedbackEvent(index);
        }

        private void PlayFeedbackSound()
        {
            MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
        }

        private void ShowFeedbackThankYouMessage()
        {
            var buttonPosition = EventSystem.current?.currentSelectedGameObject?.transform.position ?? Vector3.zero;
            var message = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "THANKYOU");
            ShortsUIManager.Instance.ToastMessage(message, buttonPosition);
        }

        private void SetFeedbackProperty(int feedbackIndex)
        {
            switch (feedbackIndex)
            {
                case FEEDBACK_NEED_MORE:
                    gameBaseProperty.IsChannelNeedMore = true;
                    break;
                case FEEDBACK_INTERESTING:
                    gameBaseProperty.IsChannelInteresting = true;
                    break;
                case FEEDBACK_ADD_UPDATE:
                    gameBaseProperty.IsChannelAddUpdate = true;
                    break;
            }
        }

        private void LogFeedbackEvent(int feedbackIndex)
        {
            GameInfo.LogEventMMP($"game_{(int)gameBaseProperty.type:D3}_feedback_{feedbackIndex:D3}");
        }

        public void OnShare()
        {

            MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
            string msg = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "UI_SHARE");
            string googleMarketUrl = "https://play.google.com/store/apps/details?id=com.finalflow.NoWait";
            string iosMarketUrl = "https://apps.apple.com/us/app/no-wait-games/id6752763621";
#if UNITY_IOS
    // iOS용 공유
        new NativeShare()
             .SetSubject("NoWaits!")
             .SetText($"{iosMarketUrl}\n\n{msg}")
             .Share();
        
#elif UNITY_ANDROID
            new NativeShare()
             .SetSubject("NoWaits")
             .SetText($"{msg}\n\n{googleMarketUrl}")
             .Share();

#else
    // 에디터나 다른 플랫폼
    Debug.Log("공유는 모바일에서만 동작합니다.");
#endif
            GameInfo.LogEventMMP($"game_share_{(int)gameBaseProperty.type:D3}");
            FinalFlow.EventLog.FeedbackShare();
        }

        public void OnRanking()
        {
            string leaderboardId = gameBaseProperty.GetLeaderboardId();
            if (string.IsNullOrEmpty(leaderboardId))
            {
                return;
            }

            LeaderBoardManager.ShowLeaderboard(leaderboardId);
        }

        public void UpdateProgress() {
            if(gameBaseProperty.gamePlayType == GamePlayType.Stage || gameBaseProperty.gamePlayType == GamePlayType.StageStar) {
                groupProgress.SetActive(true);
                imgProgress.fillAmount = (float)(gameBaseProperty.LastStageId-1) / (float)gameBaseProperty.stageCount;
                switch(MainController.Instance.gameListProperty.stageListType) {
                    case StageListType.Full:
                        txtProgress.text = $"{gameBaseProperty.LastStageId-1} / {gameBaseProperty.stageCount}";
                        break;
                    case StageListType.Page:
                        txtProgress.text = dcUtil.GetLocalizedString("Common", "PROGRESS");
                        break;
                }
            } else {
                groupProgress.SetActive(false);
            }
        }
    }
}