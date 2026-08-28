using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BF;
using DG.Tweening;
using FinalFlow;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

namespace Shorts
{
    public class UIMyGame : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private GameObject prefab_comingsoon;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform panelList;
        [SerializeField] private List<BtnMyGame> myGameList;
        [SerializeField] private List<BtnMyGame> myGameRecommendList;

        [SerializeField] private TextMeshProUGUI txtTotalScore;

        [SerializeField] private PanelFeatured panelFeatured;
        [SerializeField] private List<PanelCategoryGame> panelCategoryGames;
        [SerializeField] private AssetReference featuredTutorialRef;
        [SerializeField] private TextMeshProUGUI txtFeaturedTutorialDesc;
        private GameObject featuredTutorialObject;
        [SerializeField] private Button btnNoAds;

        List<int> categoryGameIds = new();
        List<int> featuredList = new();

        public async Task Show(bool bNeedForceUpdate = false)
        {
            bool bRefreshed = gameObject.activeSelf && !bNeedForceUpdate;

            if(bRefreshed == true) {
                scrollRect.verticalNormalizedPosition = 1f;
                return;
            }
            
            gameObject.SetActive(true);

            txtTotalScore.text = GameInfo.Instance.TotalScore.ToString();

            InitNoAds();
            InitFeatured();
            InitCategoryGames();
            InitList();
            InitRecommendList();

            // ShortsUIManager.Instance.channel.SetAsFromHome(true);

            scrollRect.verticalNormalizedPosition = 1f;

            MainController.Instance.mainSoundController.PlayBGM();

            InitFeatureTutorial();

            CheckPopups();
        }

        public async void CheckPopups()
        {
            if (GameInfo.Instance.CheckIn.Value <= 0) return;

            // 10000점 돌파 축하 패키지 체크 로직 (최초 1회)
            if (GameInfo.Instance.TotalScore >= 10000 && 
                !GameInfo.Instance.IsShownBuyTotalScorePack10000Popup.Value)
            {
                GameInfo.Instance.IsShownBuyTotalScorePack10000Popup.Value = true;
                GameInfo.Instance.Save();
                ShortsUIManager.Instance.popupUIs.OpenUIPopupBuyTotalScorePack();
                return; // 다른 팝업 노출 방지
            }

            // 4000점 돌파 선물 & 보유효과 독려 팝업 체크 로직
            if (GameInfo.Instance.TotalScore >= 4000)
            {
                // 1. 선물 팝업 체크 (최초 1회)
                if (!GameInfo.Instance.IsShownGiftTotalScorePopup.Value)
                {
                    GameInfo.Instance.IsShownGiftTotalScorePopup.Value = true;
                    GameInfo.Instance.Save();
                    ShortsUIManager.Instance.popupUIs.OpenUIPopupGiftTotalScore();
                    return; // 하나만 노출
                }

                // 2. 보유효과 독려 팝업 체크 
                // 선물 팝업을 본 적 있고, 현재 무한 하트 효과가 끝난 상태 + 아직 독려 팝업을 보지 않았을 때
                if (!GameInfo.Instance.IsShownBuyTotalScorePackPopup.Value &&
                    !HeartManager.Instance.IsInfiniteHeartActive())
                {
                    GameInfo.Instance.IsShownBuyTotalScorePackPopup.Value = true;
                    GameInfo.Instance.Save();
                    ShortsUIManager.Instance.popupUIs.OpenUIPopupBuyHeartPack1();
                    return;
                }
            }

            string todayDate = dcUtil.GetDate();
            int todayInterstitialCount = GameInfo.Instance.TodayInterstitialCount;

            // 격일 노출 체크 함수 (yyMMdd 포맷)
            bool IsEveryOtherDay(string lastDateStr)
            {
                if (string.IsNullOrEmpty(lastDateStr)) return true;
                if (lastDateStr == todayDate) return false;

                try
                {
                    DateTime lastDate = DateTime.ParseExact(lastDateStr, "yyMMdd", null);
                    DateTime today = DateTime.ParseExact(todayDate, "yyMMdd", null);
                    return (today - lastDate).TotalDays >= 2;
                }
                catch (Exception e)
                {
                    dcUtil.LogError($"Date parse error: {e.Message}");
                    return true;
                }
            }

            // 1. 광고 제거 팝업
            bool canShowNoAds = !GameInfo.Instance.PurchaseNoAds &&
                                GameInfo.Instance.CheckIn.Value % 2 == 1 &&
                                todayInterstitialCount >= 1 &&
                                GameInfo.Instance.LastNoAdsPopupShowDate.Value != todayDate;
                                // IsEveryOtherDay(GameInfo.Instance.LastNoAdsPopupShowDate.Value);

            if (canShowNoAds)
            {
                GameInfo.Instance.LastNoAdsPopupShowDate.Value = todayDate;
                GameInfo.Instance.Save();
                GameInfo.Instance.SetPurchaseLocation(FinalFlow.LogEventPurchaseLocation.PopRemoveAdsOption);
                await ShortsUIManager.Instance.popupUIs.OpenPopupNoAds();
                return; // 하나만 노출
            }

            // 2. 프리미엄 팩 팝업
            bool isAlreadyPremium = PlayerPrefs.GetInt("PREMIUMPACK", 0) == 1 || GameInfo.Instance.GetNoAdsState();
            bool canShowPremium = GameInfo.Instance.CheckIn.Value % 2 == 0 &&
                                 !isAlreadyPremium &&
                                 todayInterstitialCount >= 3 &&
                                 GameInfo.Instance.LastPremiumPackPopupShowDate.Value != todayDate;
                                //  IsEveryOtherDay(GameInfo.Instance.LastPremiumPackPopupShowDate.Value);

            if (canShowPremium)
            {
                GameInfo.Instance.LastPremiumPackPopupShowDate.Value = todayDate;
                GameInfo.Instance.Save();
                await ShortsUIManager.Instance.popupUIs.OpenPopupPremiumPack();
                return;
            }
        }

        public void CheckLimitedHeartPopup()
        {
            if (GameInfo.Instance.IsBuyLimitedHeartPack.Value) return;

            string todayDate = dcUtil.GetDate();
            string lastDate = GameInfo.Instance.LastLimitedHeartPopupShowDate.Value;

            bool IsEveryOtherDay(string lastDateStr)
            {
                if (string.IsNullOrEmpty(lastDateStr)) return true;
                if (lastDateStr == todayDate) return false;

                try
                {
                    DateTime parsedLastDate = DateTime.ParseExact(lastDateStr, "yyMMdd", null);
                    DateTime today = DateTime.ParseExact(todayDate, "yyMMdd", null);
                    return (today - parsedLastDate).TotalDays >= 2;
                }
                catch (Exception e)
                {
                    dcUtil.LogError($"Date parse error: {e.Message}");
                    return true;
                }
            }
            
            if (IsEveryOtherDay(lastDate))
            {
                GameInfo.Instance.LastLimitedHeartPopupShowDate.Value = todayDate;
                GameInfo.Instance.Save();
                ShortsUIManager.Instance.popupUIs.OpenUIPopupBuyLimitedHeart();
            }
        }

        void OnDisable() {
            ReleaseFeaturedTutorial();
        //     MainController.Instance.mainSoundController.StopBGM();
        }

        public void InitNoAds() {
            bool bCondition = GameInfo.Instance.GetNoAdsState() == false && GameInfo.Instance.AdPoint >= GameInfo.AdPointForBanner;
            btnNoAds.gameObject.SetActive(bCondition);
        }

        public void InitFeatured() {
            if(GameInfo.Instance.CheckIn.Value == 1) {
                var data = MainController.Instance.gameListProperty.beginList.Get(1);
                if(data != null) {
                    featuredList.Add(data.ID);
                }
            } else {
                string code = GameInfo.Instance.GetLocale();

                if(featuredList.Count == 0) {
                    var data = MainController.Instance.gameListProperty.featuredGameData.GetDataByCode(code);
                    if(data != null) {
                        featuredList.Add(data.Game1);
                        featuredList.Add(data.Game2);
                        featuredList.Add(data.Game3);
                        featuredList.Add(data.Game4);
                        featuredList.Add(data.Game5);
                    } else {
                        dcUtil.LogError($"피쳐드 테이블이 존재하지 않습니다 - {code}");
                    }
                }    
            }
            
            // 게임 베이스 프로퍼티를 가져와서 초기화를 해준다.
            // var gameId = featuredList.First();
            var gameId = featuredList.RandomSlice();
            var firstGame = MainController.Instance.availableGameList.Find(x=>(int)x.type == gameId);
            panelFeatured.Init(firstGame);
        }

        public void InitCategoryGames() {
            categoryGameIds.Clear();
            // 게임 베이스 프로퍼티를 가져와서 초기화를 해준다.
            foreach(var panel in panelCategoryGames) {
                panel.Init();
                categoryGameIds.AddRange(panel.categoryIds);
            }
        }

        public void InitList()
        {
            var remainGameList = MainController.Instance.availableGameList.Where(gbp => !categoryGameIds.Any(id => id == (int)gbp.type)).ToList();
            var list = remainGameList.FindAll(x => x.icon != null)
                        .OrderByDescending(x => x.IsLiked).OrderByDescending(x => x.IsStared).ToList();
            var maxCount = list.Count;
            for (var i = 0; i < myGameList.Count; ++i)
            {
                myGameList[i].gameObject.SetActive(false);
            }

            for (var i = 0; i < maxCount; ++i)
            {
                BtnMyGame btn = null;
                var property = list[i];
                // if(property.IsPlayed == false) continue;

                if (myGameList.Count > i)
                {
                    btn = myGameList[i];
                }
                else
                {
                    var obj = Instantiate(prefab, panelList.transform);
                    btn = obj.GetComponent<BtnMyGame>();
                    myGameList.Add(btn);
                }
                if (btn != null)
                {
                    btn.gameObject.SetActive(true);
                    btn.Init(property);
                }
            }

            // 빈자리는 커밍순으로 채워준다. 버튼 스크립트는 붙어있지만 초기화는 호출하지 않는다.
            // var remainCount = 4 - (maxCount % 4);
            // var remainCount = 1;
            // if (remainCount < 4)
            // {
            //     for (var i = 0; i < remainCount; ++i)
            //     {
            //         var obj = Instantiate(prefab_comingsoon, panelList.transform);
            //         var btn = obj.GetComponent<BtnMyGame>();
            //         myGameList.Add(btn);
            //     }
            // }
        }

        public void InitRecommendList() {
            List<GameBaseProperty> recommendList = new();
            for (var i = 0; i < 3; ++i)
            {
                BtnMyGame btn = myGameRecommendList[i];
                // var property = MainController.Instance.availableGameList[i];

                if (btn != null)
                {
                    btn.gameObject.SetActive(true);
                    // btn.Init(property);
                    var property = btn.InitRecommendGame(recommendList);
                    if(property != null) recommendList.Add(property);
                }
            }
        }

        public async Task InitFeatureTutorial() {
            if(GameInfo.Instance.TotalPlayCount.Value > 0) return;
            
            if(GameInfo.Instance.tutorialFeaturedCompleted.Value == true) return;

            GameInfo.Instance.tutorialFeaturedCompleted.Value = true;
            
            scrollRect.vertical = false;
            txtFeaturedTutorialDesc.gameObject.SetActive(true);
            var handle = featuredTutorialRef.InstantiateAsync(transform.parent);
            featuredTutorialObject = await handle.Task;
            var canvasGroup = featuredTutorialObject.GetComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.DOFade(1f, 0.3f).SetDelay(0.3f);
            featuredTutorialObject.transform.position = panelFeatured.transform.position;
            await Task.Delay(5000);
            scrollRect.vertical = true;
            txtFeaturedTutorialDesc.gameObject.SetActive(false);
            if(featuredTutorialObject != null && panelFeatured.btnStartFeatured.interactable == true) {
                featuredTutorialRef.ReleaseInstance(featuredTutorialObject);
                featuredTutorialObject = null;
                await panelFeatured.StartFeaturedGame();
            }

            // await MainController.Instance.GetChannelGameBase().OnGameStart();
        }

        public void ReleaseFeaturedTutorial() {
            if(featuredTutorialObject != null) {
                featuredTutorialRef.ReleaseInstance(featuredTutorialObject);
                featuredTutorialObject = null;
            }
        }



        public void OnRanking()
        {
            MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
            GameInfo.LogEventMMP("btn_tap_rank");
            EventLog.BtnMainRank();

#if !UNITY_EDITOR
            string leaderboardId = "CgkI25Xbyq0IEAIQCg";

            LeaderBoardManager.ShowLeaderboard(leaderboardId);
#endif
        }
        public async void OnMission()
        {
            MainController.Instance?.mainSoundController.PlayEffect("btn_normal");

            GameInfo.LogEventMMP("btn_tap_attendance");
            EventLog.BtnMainAttendance();

            await ShortsUIManager.Instance.popupUIs.OpenPopupAttendance();
        }

        public void OnBtnNoAds()
        {
            // gameObject.SetActive(false);
            // MainController.Instance.DeactiveAllGame();
            GameInfo.Instance.SetPurchaseLocation(FinalFlow.LogEventPurchaseLocation.PopRemoveAdsBtn);
            ShortsUIManager.Instance.popupUIs.OpenPopupNoAds();
        }
    }
}