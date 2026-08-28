using BB;
using BF.Data;
using BigFrames;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Threading;

public class UIManager : MonoSingleton<UIManager>
{
    [Header("InGame")]
    public UIInGame InGame;

    [Header("MyTurn")]
    public ChainUIMyTurn MyTurn;

    [Header("CurrentTurn")]
    public ChainUICurrentTurn CurrentTurn;

    [Header("BuffUI")]
    public UISkillPanel BuffUI;

    [Header("GameStart")]
    public CanvasGroup GameStartUI;
    public RectTransform GameStartTweenTarget;
    public CanvasGroup TeamEmblemUI;
    public GameObject StartButton;
    public TextMeshProUGUI HomeTeamNameUI;
    public TextMeshProUGUI AwayTeamNameUI;
    public Image HomeTeamLogoUI;
    public Image AwayTeamLogoUI;

    [Header("TurnResult")]
    public ChainUITurnResult TurnResult;

    public TextMeshProUGUI HomeScoreUI;
    public TextMeshProUGUI AwayScoreUI;

    public TextMeshProUGUI TimeUI;
    public TextMeshProUGUI InjuryTimeUI;
    public GameObject InjuryTimeObject;

    [Header("InGame")]
    public TextMeshProUGUI HomeNameUI;
    public TextMeshProUGUI AwayNameUI;
    public Image HomeTeamInGameLogo;
    public Image AwayTeamInGameLogo;
    public GameObject TopObject;
    public GameObject ActionCard;

    [Header("NameParent")]
    public GameObject NameParent;
    [Header("Transition")]
    public GameObject TransitionA;
    public GameObject TransitionB;

    public GameObject KickOffTransition;
    public Image KickOffTransitionBGColorImage;
    public Image KickOffTransitionLogoImageS;
    public Image KickOffTransitionLogoImageR;
    public TextMeshProUGUI KickOffTransitionText;
    public GameObject TurnOverTransition;
    public GameObject MatchOverTransition;

    [Header("MatchResult")]
    public CanvasGroup MatchResultUI;
    public Image HomeTeamResultLogoUI;
    public Image AwayTeamResultLogoUI;
    public TextMeshProUGUI HomeTeamResultNameUI;
    public TextMeshProUGUI AwayTeamResultNameUI;
    public TextMeshProUGUI HomeResultScoreUI;
    public TextMeshProUGUI AwayResultScoreUI;
    public TextMeshProUGUI HomePossetionRateUI;
    public TextMeshProUGUI AwayPossetionRateUI;
    public TextMeshProUGUI HomeShotsUI;
    public TextMeshProUGUI AwayShotsUI;
    public TextMeshProUGUI HomeCornerKickUI;
    public TextMeshProUGUI AwayCornerKickUI;
    public TextMeshProUGUI HomeFreeKickUI;
    public TextMeshProUGUI AwayFreeKickUI;
    public TextMeshProUGUI HomePassSuccessUI;
    public TextMeshProUGUI AwayPassSuccessUI;
    public TextMeshProUGUI HomeDefenseSuccessUI;
    public TextMeshProUGUI AwayDefenseSuccessUI;
    public TextMeshProUGUI HomeGKSaveUI;
    public TextMeshProUGUI AwayGKSaveUI;


    [Header("MatchResultMotM")]
    public CanvasGroup MatchResultMOTM;

    [Header("MatchResultPage")]
    public GameResultPage MatchResultPage;
    [Header("MatchResultStat")]
    public ResultStatPage resultStatPage;

    [Header("Common")]
    public GameObject toGold;
    public GameObject goldObject;
    public GameObject toStar;
    public GameObject starObject;
    public Sprite[] rewardDollars;
    public GameObject effectPanel;
    public GameObject InGameEffectPanel;
    [Header("TopBanner")]
    public TopBanner topBanner;

    [Header("MainTabBottom")]
    public MainTabBottom mainTabBottom;

    [Header("PopupManager")]
    public PopupManager popupManager;

    [Header("SubPageManager")]
    public SubPageManager subPageManager;

    [Header("Shop Page")]
    public ShopPage shopPage;

    [Header("Team Page")]
    public TeamPage teamPage;

    [Header("Play Page")]
    public PlayPage playPage;

    [Header("Rank Page")]
    public RankPage rankPage;
    [Header("Built Page")]
    public Built builtPage;
    [Header("Tutorial Controller")]
    public TutorialController tutorialController;
    public StoryScene storyPage;

    [Header("Ingame UI Page")]
    public GameObject Ingame;
    public GameObject IngameResult;

    [Header(" Stat Color ")]
    public Color maxHighlightStatColor;
    public Color highlightStatColor;

    [Header(" Position Color ")]
    public Color attackColor;
    public Color midColor;
    public Color defenseColor;
    public Color gkColor;

    [Header(" Panel Loading")]
    public GameObject panelLoading;
    public GameObject panelBadWifi;
    [Space]
    [Header("Page Flow")]
    [SerializeField] private PlayPageFlow flow = PlayPageFlow.Beginning;
    [SerializeField] private GameObject curPage = null;
    [Space]
    public RectTransform canvas;
    public Camera uiCam;
    public InGameCelebrationUI CelebrationUI;

    [Space]
    [Header("일회성 팝업")]
    public PopupNotProgress notProgressPopup;

    [Header("팝업")]
    public MessagePopup msgPopup;
    public MessagePopup errMsgPopup;

    public InGameMessagePopup ingameMsgPopup;
    public PopupAttendance attendancePopup;

    public IEnumerator simulateCoroutine = null;

    public RectTransform safeArea;

    [Header("스핀 파티클")]
    public GameObject fxSpinDust;
    public GameObject fxSpinGlow;
    public GameObject fxConfetti;

    [Header("뽑기")]
    public RawImage drawRawImg;
    public bool IsSimulateGame { get; set; }

    [Header("길드전 뽑기")]
    public RawImage guildDrawImg;
    #region LastMinute Cooltime 처리
    // LastMinute 관련 상수
    public int CurrentLastMinuteCount => BF.Data.ToResultTicket.ticket.Get;
    public int CurrentLastMinuteMax => BF.Data.ToResultTicket.ticket.max;

    // LastMinute 상태 변수들
    private string lastMinuteLastResetDate;
    private DateTime? lastMinuteDepletedTime;
    private Coroutine regenCoroutine;

    /// <summary>
    /// LastMinute 아이템 사용 시도. 성공하면 true 반환
    /// </summary>
    public bool TryUseLastMinuteItem()
    {
        var ticket = BF.Data.ToResultTicket.ticket;
        if (ticket.Get <= 0)
            return false;

        CurrentTurn.UpdateLastMinuteTimerText((CurrentLastMinuteCount - 1).ToString());

        UpdateLastMinuteTimerFlow();

        return true;
    }

    // /// <summary>
    // /// 현재 남은 LastMinute 사용 가능 횟수 반환
    // /// </summary>
    // public int GetCurrentLastMinuteCount()
    // {
    //     CheckRegen();
    //     return CurrentLastMinuteCount;
    // }

    // /// <summary>
    // /// 리젠 조건 체크 (0이 되었을 때 1시간 경과 여부)
    // /// </summary>
    // private void CheckRegen()
    // {
    //     if (CurrentLastMinuteCount > 0) return;

    //     if (BF.Data.ToResultTicket.ticket.time != "")
    //     {
    //         TimeSpan elapsed = DateTime.UtcNow - DateTime.Parse(BF.Data.ToResultTicket.ticket.time);
    //         if (elapsed.TotalSeconds <= 0)
    //         {
    //             CurrentLastMinuteCount = BF.Data.ToResultTicket.ticket.regenAmount;
    //             SaveLastMinuteState();
    //             StopRegenCoroutine();
    //         }
    //     }
    // }

    // /// <summary>
    // /// 남은 리젠 타이머를 hh:mm 형식으로 반환
    // /// GC 없이 구현됨
    // /// </summary>
    // public string GetRemainingTimeString()
    // {
    //     if (CurrentLastMinuteCount > 0 || !lastMinuteDepletedTime.HasValue)
    //         return string.Empty;

    //     TimeSpan remaining = RegenTime - (DateTime.UtcNow - lastMinuteDepletedTime.Value);
    //     if (remaining.TotalSeconds <= 0)
    //         return "00:00";

    //     int minutes = (int)remaining.TotalMinutes;
    //     int seconds = remaining.Seconds;
    //     return $"{minutes:D2}:{seconds:D2}";
    // }

    // private void CheckAndResetDaily()
    // {
    //     string today = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    //     if (lastMinuteLastResetDate != today)
    //     {
    //         CurrentLastMinuteCount = MAX_LASTMINUTE_COUNT;
    //         lastMinuteDepletedTime = null;
    //         lastMinuteLastResetDate = today;
    //         CurrentTurn.UpdateLastMinuteTimerText(CurrentLastMinuteCount.ToString());
    //         // SaveLastMinuteState();
    //         // StopRegenCoroutine();
    //     }
    // }

    // /// <summary>
    // /// 필요할 때만 코루틴 시작
    // /// </summary>
    // private void StartRegenCoroutine()
    // {
    //     if (regenCoroutine != null) return;
    //     regenCoroutine = StartCoroutine(RegenTimerRoutine());
    // }

    // private void StopRegenCoroutine()
    // {
    //     if (regenCoroutine != null)
    //     {
    //         StopCoroutine(regenCoroutine);
    //         regenCoroutine = null;
    //     }

    //     // UI 업데이트 - CurrentTurn이 활성화되어 있을 때만
    //     if (CurrentTurn != null && CurrentTurn.gameObject.activeInHierarchy)
    //     {
    //         CurrentTurn.UpdateLastMinuteUI();
    //     }
    // }

    // /// <summary>
    // /// 코루틴은 남은 시간이 있을 때만 실행됨
    // /// </summary>
    // private IEnumerator RegenTimerRoutine()
    // {
    //     while (CurrentLastMinuteCount == 0 && lastMinuteDepletedTime.HasValue)
    //     {
    //         // UI 업데이트 - CurrentTurn이 활성화되어 있을 때만
    //         if (CurrentTurn != null && CurrentTurn.gameObject.activeInHierarchy)
    //         {
    //             CurrentTurn.UpdateLastMinuteTimerText(GetRemainingTimeString());
    //         }

    //         TimeSpan remaining = RegenTime - (DateTime.UtcNow - lastMinuteDepletedTime.Value);
    //         if (remaining.TotalSeconds <= 0)
    //         {
    //             // 타이머 끝! 자동 리젠 처리
    //             CurrentLastMinuteCount = MAX_LASTMINUTE_COUNT;
    //             lastMinuteDepletedTime = null;
    //             CurrentTurn.UpdateLastMinuteTimerText(CurrentLastMinuteCount.ToString());
    //             SaveLastMinuteState();

    //             // UI 업데이트
    //             if (CurrentTurn != null && CurrentTurn.gameObject.activeInHierarchy)
    //             {
    //                 CurrentTurn.UpdateLastMinuteUI();
    //             }

    //             regenCoroutine = null;
    //             yield break;
    //         }
    //         yield return new WaitForSeconds(1f);
    //     }
    // }



    /// <summary>
    /// LastMinute 시스템 초기화 (Awake에서 호출)
    /// </summary>
    private void InitializeLastMinuteSystem()
    {
        CurrentTurn.UpdateLastMinuteTimerText(CurrentLastMinuteCount.ToString());
        UpdateLastMinuteTimerFlow();
    }

    public void UpdateLastMinuteTimerFlow()
    {
        var ticket = BF.Data.ToResultTicket.ticket;
        if ((ticket.Get - 1) > 0)
        {
            // 잔여가 있으면 타이머 숨김, 수량 표시
            CurrentTurn.UpdateLastMinuteTimerText(ticket.Get.ToString());
            //StopRegenCoroutine(); // 혹시 돌고 있으면 중단
            return;
        }

        // 남은 시간이 있으면 카운트다운 (time은 “목표 시각”)
        var remain = dcUtil.GetRemainTime(ticket.time);
        if (remain < 0)
        {
            // 카운트다운 UI: 서버에 쓰던 공통 타이머 유틸 사용
            // 텍스트는 CurrentTurn.UpdateLastMinuteTimerText로 반영
            dcUtil.Timer(CurrentTurn.RemainText, ticket.time, "{0}", () =>
            {
                // 타이머 완주 → 서버 규칙상 Get가 max가 됨
                CurrentTurn.UpdateLastMinuteUI();   // 수량/버튼 갱신
            }, tag: "LastMinute");
        }
        else
        {
            // 이미 목표 시각 경과 → Get 평가 시 max
            CurrentTurn.UpdateLastMinuteUI();
        }
    }

    private Coroutine lastMinuteTimerCoroutine;
    public void ToResultTicketTimer()
    {
        if (lastMinuteTimerCoroutine != null)
        {
            StopCoroutine(lastMinuteTimerCoroutine);
        }

        var ticket = BF.Data.ToResultTicket.ticket;
        if (ticket.Get > 0)
        {
            CurrentTurn.UpdateLastMinuteUI();
            CurrentTurn.UpdateLastMinuteTimerText(ticket.Get.ToString());
            return;
        }

        var remain = dcUtil.GetRemainTime(ticket.time);
        if (remain < 0)
        {
            CurrentTurn.UpdateLastMinuteUI();
            CurrentTurn.UpdateLastMinuteTimerText(ticket.time);
            if (lastMinuteTimerCoroutine != null)
            {
                StopCoroutine(lastMinuteTimerCoroutine);
            }
            BF.Http.Account.GetTicketToResult((err, result) =>
            {
                if (err > 0)
                {
                    Debug.LogError("[BF.Http] GetTicketToResult Error : " + err);
                    return;
                }
                CurrentTurn.UpdateLastMinuteUI();
                CurrentTurn.UpdateLastMinuteTimerText(ticket.Get.ToString());
            });
        }
        else
        {
            lastMinuteTimerCoroutine = StartCoroutine(LastMinuteTimerRoutine());
        }
    }

    public void StopLastMinuteTImer()
    {
        if (lastMinuteTimerCoroutine != null)
        {
            StopCoroutine(lastMinuteTimerCoroutine);
        }
    }

    private IEnumerator LastMinuteTimerRoutine()
    {
        var ticket = BF.Data.ToResultTicket.ticket;
        var remain = dcUtil.GetRemainTime(ticket.time);
        var endTime = DateTime.Parse(ticket.time);
        CurrentTurn.UpdateLastMinuteUI();
        while (remain > 0)
        {
            CurrentTurn.UpdateLastMinuteTimerText(dcJsonTable.getLocalTimeFormat(endTime - DateTime.Now));
            yield return new WaitForSeconds(0.5f);
            remain = dcUtil.GetRemainTime(ticket.time);
        }

        ToResultTicketTimer();
    }
    #endregion

    [HideInInspector] public LeagueOpponentInfo guildFriendlyOpponentInfo;
    public void Awake()
    {
        dcUtil.ApplySafeAreaPosition(safeArea);

        // LastMinute 시스템 초기화
        InitializeLastMinuteSystem();

        // ApplyCanvasRatio(GetComponent<RectTransform>().root.gameObject);
    }

    private void Start()
    {
        Init();
    }

    public void Init()
    {

        //if (PlayerPrefs.GetInt("TUTORIAL", 0) == 1)
        //{
        //    topBanner.InitGemToZero();
        //    playPage.gameObject.SetActive(true);
        //    //playPage.mainPage.gameObject.SetActive(false);
        //    //playPage.createTeamPage.Init();

        //    UIManager.Instance.tutorialController.TutoGameStart();
        //    return;
        //}

        GameInfo.Instance.state = GameState.Ready;
        topBanner.TopInit();
        SwitchFlow();
        ShowCurrentPage();

        mainTabBottom.UpdateReddotAll();
        GameInfo.Instance.StartCheckTrainPlayer();
    }

    public void OnEnable()
    {
        GameStartUI.gameObject.SetActive(true);
    }

    public void SetProgress(float progress)
    {
        //CurrentTurn.SetProgress(progress);
    }

    public void SetMyTurnCheck(int index)
    {
        MyTurn.CheckTurn(index);
    }

    float tick = 0;
    bool checkTime = false;
    bool stopCheckTime = true;

    private void Update()
    {
        if (checkTime)
        {
            tick += Time.deltaTime;

            if (tick > 1.0f)
            {
                tick = 0;

                second++;

                if (second >= 60)
                {
                    minute++;
                    second = 0;
                }

                UpdateTime();
            }
        }
    }

    public void ShowAndHideMyTurn(bool isShow)
    {
        if (isShow)
            MyTurn.Show();
        else
            MyTurn.Hide();
    }

    public void ShowAndHideCurrentTurn(bool isShow)
    {
        if (isShow)
            CurrentTurn.Show();
        else
            CurrentTurn.Hide();
    }

    public void ShowAndHideCelebrationUI(bool isShow)
    {
        CelebrationUI.gameObject.SetActive(isShow);
    }

    public void InitScores()
    {
        HomeScoreUI.text = "0";
        AwayScoreUI.text = "0";
    }

    public void ShowAndHideTransition(bool isTransitionA, bool isShow)
    {
        if (isShow)
        {
            TransitionA.SetActive(false);
            TransitionB.SetActive(false);

            if (isTransitionA) TransitionA.SetActive(true);
            else TransitionB.SetActive(true);
        }
        else
        {
            if (isTransitionA) TransitionA.SetActive(false);
            TransitionB.SetActive(false);
        }
    }

    public void SetScore(int homeScore, int awayScore)
    {
        AwayScoreUI.text = awayScore.ToString();
        //AwayResultScoreUI.text = awayScore.ToString();
        HomeScoreUI.text = homeScore.ToString();
        //HomeResultScoreUI.text = homeScore.ToString();
    }

    int minute;
    int second;

    public void SetTime(int minute, int second)
    {
        this.minute = minute;
        this.second = second;

        TimeUI.text = string.Format("{0:D2}:{1:D2}", minute, second);
    }

    public void UpdateTime()
    {
        TimeUI.text = string.Format("{0:D2}:{1:D2}", minute, second);
    }

    public void ShowAndHideTimeUI(bool isShow = false)
    {
        TimeUI.gameObject.SetActive(isShow);
    }

    public void SetInjuryTime(int value)
    {
        InjuryTimeUI.text = "+" + value.ToString();
    }

    public void ShowAndHideInjuryTimeUI(bool isShow = false)
    {
        InjuryTimeObject.SetActive(isShow);
    }

    public void SetCheckTime(bool isCheck)
    {
        checkTime = isCheck;
    }

    public void ShowStartTransition()
    {
        GameStartUI.gameObject.SetActive(true);
        InGame.StadiumBonusObj.SetActive(TeamManager.Instance.isHomeStadium);
        InGame.SkipEntryObject.SetActive(true);
        SkipBtnObjActive();
        GameStartTweenTarget.gameObject.SetActive(true);
        GameStartTweenTarget.transform.localScale = Vector3.one;
        GameStartUI.alpha = 1f;
        TeamEmblemUI.alpha = 0f;
        SetTime(0, 0);
        UIManager.Instance.ShowAndHideInjuryTimeUI(false);
        InGame.ClearActionCard();

        skipEntry = false;

        HideStartTransition();
    }

    private void SkipBtnObjActive()
    {
        if (PlayerPrefs.GetInt("SkipTuto", 0) == 1)
            InGame.SkipBtnObj.SetActive(false);
        else
            InGame.SkipBtnObj.SetActive(true);
    }


    public void InitStartTransition()
    {
        GameStartTweenTarget.LocalScale(1f);
        GameStartUI.alpha = 1f;
        GameStartUI.gameObject.SetActive(true);
        TeamEmblemUI.gameObject.SetActive(false);
        StartButton.SetActive(true);
        TeamEmblemUI.alpha = 0f;
    }

    public void SetSkipEntry()
    {
        skipEntry = true;
        TurnManager.Instance.SetSkipEntry();
    }

    bool skipEntry = false;

    // private DOTween hideTween = null;

    public void HideStartTransition()
    {
        TeamManager.Instance.SetPlayerInfo();

        bool isHomeStadium = TeamManager.Instance.isHomeStadium;

        if (isHomeStadium)
        {
            StadiumSetter.Instance.SetStadiumByStadiumId(TeamManager.Instance.HomeTeamData.ID, TeamManager.Instance.homeStadium, dcUtil.IsNight());
            GameStartTweenTarget.GetComponent<Image>().sprite =
                GameInfo.Property.spriteProperty.GetStadiumTimeSprite(TeamManager.Instance.homeStadium);
            //GameInfo.Property.spriteProperty.StadiumSprite_Day[TeamManager.Instance.HomeTeamData.STADIUM_IMG_TYPE - 1];
        }
        else
        {
            StadiumSetter.Instance.SetStadiumByStadiumId(TeamManager.Instance.AwayTeamData.ID, TeamManager.Instance.awayStadium, dcUtil.IsNight());
            GameStartTweenTarget.GetComponent<Image>().sprite =
                GameInfo.Property.spriteProperty.GetStadiumTimeSprite(TeamManager.Instance.awayStadium);
            //GameInfo.Property.spriteProperty.StadiumSprite_Day[TeamManager.Instance.AwayTeamData.STADIUM_IMG_TYPE - 1];
        }

        bool playComplete = true;
        var hideTween = GameStartTweenTarget.DOScale(Vector3.one * 1.4f, 2f).SetEase(Ease.InQuad);
        hideTween.OnComplete(() =>
        {
            if (!playComplete)
            {

            }
            else
            {
                GameStartUI.DOFade(0f, 1f).OnComplete(() =>
                {
                    GameStartUI.gameObject.SetActive(false);
                });
                if (!TurnManager.Instance.isTurnTest)
                {
                    GameInfo.LogEvent("InGame_StartSimulation", LogEventType.Normal);
                    try
                    {
                        ChainSimulator.Instance.CreateChains();

                    }
                    catch (System.Exception e)
                    {
                        BB.FirebaseManager.Event("SimulateChainException" + e.Message);
                    }
                    GameInfo.LogEvent("InGame_EndSimulation", LogEventType.Normal);
                    ChainSimulator.Instance.SetChainToTurnManager();

                }

                Debug.Log("[UIManager] HideTween Complete");
                TurnManager.Instance.PlayTurns();

                UIManager.Instance.TopObject.SetActive(true);

                skipEntry = false;
            }

        })
        .OnUpdate(() =>
        {
            if (skipEntry)
            {
                skipEntry = false;

                playComplete = false;
                InGame.SkipEntryObject.SetActive(false);
                GameStartUI.gameObject.SetActive(false);
                if (!TurnManager.Instance.isTurnTest)
                {
                    GameInfo.LogEvent("InGame_StartSimulation", LogEventType.Normal);
                    try
                    {
                        ChainSimulator.Instance.CreateChains();

                    }
                    catch (System.Exception e)
                    {
                        BB.FirebaseManager.Event("SimulateChainException" + e.Message);
                    }
                    GameInfo.LogEvent("InGame_EndSimulation", LogEventType.Normal);
                    ChainSimulator.Instance.SetChainToTurnManager();
                }
                TeamEmblemUI.gameObject.SetActive(false);

                Debug.Log("[UIManager] HideTween Skip");
                TurnManager.Instance.PlayTurns();
                UIManager.Instance.TopObject.SetActive(true);
                SetTime(0, 0);
                UIManager.Instance.ShowAndHideInjuryTimeUI(false);
                hideTween.Kill(false);
            }
        });
        TeamEmblemUI.gameObject.SetActive(true);
        TeamEmblemUI.DOFade(1f, 0.5f);
        Player.DelayCallback(5f, () =>
        {
            TeamEmblemUI.DOFade(0f, 0.5f).OnComplete(() =>
            {
                TeamEmblemUI.gameObject.SetActive(false);
            });
        });
    }

    public void OnClickMatchStartButton()
    {
        GameInfo.Instance.state = GameState.Playing;
        TurnManager.Instance.IsOnGame = true;
        Ingame.SetActive(true);
        playPage.HidePlayPage();
        SetStartUI();
        SetStadiumUI();
        UIManager.Instance.SetTime(0, 0);
        ShowStartTransition();
        ShowAndHideTopObject(true);

        StartButton.SetActive(false);

    }

    public void SetStartUI()
    {
        var homeData = TeamManager.Instance.HomeTeamData;
        var awayData = TeamManager.Instance.AwayTeamData;

        string homeName = TeamManager.Instance.HomeTeamName;
        string awayName = TeamManager.Instance.AwayTeamName;

        HomeTeamLogoUI.sprite = homeData.EmblemSprite;
        AwayTeamLogoUI.sprite = awayData.EmblemSprite;

        HomeTeamResultLogoUI.sprite = homeData.EmblemSprite;
        AwayTeamResultLogoUI.sprite = awayData.EmblemSprite;

        HomeTeamInGameLogo.sprite = homeData.EmblemSprite;
        AwayTeamInGameLogo.sprite = awayData.EmblemSprite;

        HomeTeamNameUI.text = homeName;
        AwayTeamNameUI.text = awayName;

        HomeTeamResultNameUI.text = homeName;
        AwayTeamResultNameUI.text = awayName;

        HomeNameUI.text = homeName;
        AwayNameUI.text = awayName;
    }

    public void ShowAndHideKickOffTransition(bool isShow = false)
    {
        KickOffTransition.SetActive(isShow);
    }

    public void SetKickOffTransition(bool isAwayKickOff = false)
    {
        GameSoundController.Instance.PlayStartWhistle();

        TeamData teamData = isAwayKickOff ? TeamManager.Instance.AwayTeamData : TeamManager.Instance.HomeTeamData;

        KickOffTransitionBGColorImage.color = teamData.Color;
        KickOffTransitionLogoImageS.sprite = teamData.EmblemSprite;
        KickOffTransitionLogoImageR.sprite = teamData.EmblemSprite;
        KickOffTransitionText.text = isAwayKickOff ?
            dcJsonTable.getLocalData("Ingame_Lang", "UI_SECONDTHALF") :
            dcJsonTable.getLocalData("Ingame_Lang", "UI_FIRSTHALF");
    }

    public void SetResultUI(MatchResult result)
    {
        HomeResultScoreUI.text = result.GetHomeScore.ToString();
        AwayResultScoreUI.text = result.GetAwayScore.ToString();

        MatchResultUI.GetComponent<GameResultPage>().SetMatchResult(result);
    }

    public void SetStadiumUI()
    {
        int id = TeamManager.Instance.isHomeStadium ? TeamManager.Instance.homeStadium : TeamManager.Instance.awayStadium;
        StadiumData data = StadiumData.Get(id);
        if (!TurnManager.Instance.isTurnTest)
            InGame.stadiumBonusText.text = data.GetDescriptionColor(GameInfo.Property.colorProperty.GetStatInfoColorCode(true));
    }

    public void ShowAndHideTopObject(bool isShow)
    {
        var cg = TopObject.GetComponent<CanvasGroup>();

        if (isShow)
        {
            TopObject.SetActive(true);
            cg.alpha = 0f;
            cg.DOFade(1f, 1f);
        }
        else
        {
            cg.DOFade(0f, 1f).OnComplete(() =>
            {
                TopObject.SetActive(false);
            });
        }
    }

    public void InitTopObject()
    {
        var cg = TopObject.GetComponent<CanvasGroup>();
        cg.alpha = 1f;
        cg.gameObject.SetActive(true);
    }

    public void MatchOver()
    {
        ShowAndHideTopObject(false);
        ShowAndHideMatchResultTransition();
    }

    public void ShowAndHideMatchResultTransition()
    {
        var cg = MatchOverTransition.GetComponent<CanvasGroup>();

        ShowAndHideTopObject(false);

        cg.alpha = 0f;
        MatchOverTransition.SetActive(true);
        cg.DOFade(1f, 1f).OnComplete(() =>
        {
            FollowCamera.Instance.gameObject.SetActive(false);
            StadiumSetter.Instance.gameObject.SetActive(false);

            MatchResultUI.gameObject.SetActive(true);
            MatchResultUI.GetComponent<GameResultPage>().Init();
            GameInfo.Instance.state = GameState.GameOver;

            cg.DOFade(0f, 1f).OnComplete(() =>
            {
                MatchOverTransition.SetActive(false);
            });
        });


    }

    public void ShowAndHideHighlightTransition()
    {
        var cg = MatchOverTransition.GetComponent<CanvasGroup>();

        ShowAndHideTopObject(false);

        cg.alpha = 0f;
        MatchOverTransition.SetActive(true);
        cg.DOFade(1f, 1f).OnComplete(() =>
        {
            cg.DOFade(0f, 1f).OnComplete(() =>
            {
                MatchOverTransition.SetActive(false);
                UIManager.Instance.subPageManager.OpenTextBroadCastPage();
            });
        });
    }

    public void SimulatePlay()
    {
        if (TurnManager.Instance.IsOnGame)
        {
            UIManager.Instance.notProgressPopup.NotProgressActiveOn(NotProgressType.NotAvailableInPlay);
            return;
        }

        TurnManager.Instance.IsOnGame = true;
        TurnManager.Instance.isTurnTest = true;
        IsSimulateGame = true;

        TurnManager.Instance.TurnPlayType = ETurnPlayType.OnlyHighlight;

        GameSoundController.Instance.PlayStartGame();

        TeamManager.Instance.AwayTeamData = TeamData.Get(3);
        TeamManager.Instance.AwayTeamName = "AwayTeam";
        TeamManager.Instance.HomeTeamData = TeamData.Get(BF.Data.Account.emblem);
        TeamManager.Instance.HomeTeamName = "HomeTeam";

        TeamManager.Instance.UserPlayerIDs.Clear();
        TeamManager.Instance.OpponentPlayerIDs.Clear();

        TeamManager.Instance.UserPlayerIDs.AddRange(BF.Data.DeckPreset.deck.main);
        TeamManager.Instance.OpponentPlayerIDs.AddRange(BF.Data.DeckPreset.deck.main);

        TeamManager.Instance.isHomeStadium = true;

        TeamManager.Instance.InitPlayers();

        UIManager.Instance.Ingame.SetActive(true);
        UIManager.Instance.teamPage.gameObject.SetActive(false);
        UIManager.Instance.subPageManager.HideAllSubPage();
        UIManager.Instance.popupManager.HideAllPopup();
        UIManager.Instance.mainTabBottom.gameObject.SetActive(false);

        UIManager.Instance.GameStartUI.gameObject.SetActive(false);

        CurrentTurn.IngameBtns.SetActiveGameObjects(false);
        CurrentTurn.SetManagerInstructionPageActive(false);
        TeamEmblemUI.gameObject.SetActive(false);
        TopObject.gameObject.SetActive(false);

        TeamManager.Instance.SetPlayerInfo();

        simulateCoroutine = TurnManager.Instance.SetPlayerCoroutine();

        StartCoroutine(SimulatorCoroutine());
        IEnumerator SimulatorCoroutine()
        {
            ShowAndHideTransition(false, true);
            yield return new WaitForSeconds(0.75f);

            InGame.ShowSimulationSkipButton();

            yield return simulateCoroutine;

            ShowAndHideTransition(false, true);

            yield return new WaitForSeconds(1f);

            EndSimulate();

        }

        //UIManager.Instance.Ingame.SetActive(true);
        //UIManager.Instance.playPage
    }

    public void StopSimulateCoroutine()
    {
        if (simulateCoroutine != null)
            StopCoroutine(simulateCoroutine);
        simulateCoroutine = null;
    }

    public void EndSimulate()
    {
        UIManager.Instance.Ingame.SetActive(false);
        UIManager.Instance.teamPage.gameObject.SetActive(true);
        UIManager.Instance.subPageManager.OpenTeamPatternPage();
        UIManager.Instance.popupManager.ActivePopup<PopupPattern>();
        ShowAndHideTransition(false, false);
        InGame.HideSimulationSkipButton();
        TeamManager.Instance.ClearPlayers();
        TurnManager.Instance.isTurnTest = false;

        FollowCamera.Instance.gameObject.SetActive(false);
        StadiumSetter.Instance.gameObject.SetActive(false);

        UIManager.Instance.mainTabBottom.gameObject.SetActive(true);
        IsSimulateGame = false;
        GameSoundController.Instance.ForcePlayBGM();
    }

    public void ShowBuffUI()
    {
        CurrentTurn.ShowBuffUI();
        BuffUI.ShowBuffUI();
    }

    public void ShowBuffPanelUI(PlayerStatData stat, SkillPassiveData skill = null)
    {
        if (skill == null)
            skill = SkillPassiveData.Get(stat.P_SKILL);

        string skillName = skill.NameLocalizeKey;
        int buffStat = skill.STAT1_INCREASE;

        BuffUI.ActivateSkillBuffPanel(stat, skill.BUFF_STAT1, buffStat, skill.BUFF_STAT2);
    }

    public void SetBuffUI(SkillActiveData skill)
    {

        //string description = skill.SKILL_TYPE != (int)SkillType.BuffActive ?
        //$"{SkillData.SkillNameLocalize(skill.BUFF_STAT1)} <color=#00FF19>+{skill.STAT1_INCREASE}</color>"
        //: "";

        string skillName = skill.SkillLocalizeName;
        //string buffName = SkillData.SkillNameLocalize(skill.BUFF_STAT1);
        //int buffStat = skill.STAT1_INCREASE;

        CurrentTurn.SetBuffUI(skillName);
        //BuffUI.ActivateSkillBuffPanel(skill.BUFF_STAT1, buffStat);
    }

    public void HideBuffPanel()
    {
        CurrentTurn.HideBuffUI();
        BuffUI.HideBuffUI();
    }


    // ================== ACTIVE METHODS ==================


    public void OnClickResultStatMotmOKButton()
    {
        GameSoundController.Instance.PlayClickNormal();

        if (BF.Data.Account.bLevelUp)
        {
            BF.Data.Account.bLevelUp = false;
            subPageManager.OpenAccountLevelUpPage(() =>
            {
                MatchResultMOTM.gameObject.SetActive(false);

                OnClickResultStatMotmOKButton();
            });
            return;
        }

        if (CheckTimeOver() == true)
            return;

        MatchResultMOTM.alpha = 1f;
        bool bActionTrigger = false;
        var resultMotmPage = MatchResultMOTM.GetComponent<GameResultStatpage>();

        mainTabBottom.SetCanvasGroupRayCast(false);
        MatchResultMOTM.DOFade(0f, 1f).OnUpdate(() =>
        {
            if (!bActionTrigger && MatchResultMOTM.alpha >= 0.1)
            {
                bActionTrigger = true;
                resultMotmPage.TransitionEvent();

            }
        }).OnComplete(() =>
        {
            MatchResultMOTM.gameObject.SetActive(false);

            IngameResult.SetActive(false);

            bool goPlayOffResult = false;

            if (GameInfo.Instance.gameType == GameType.Playoff)
            {
                BF.Http.League.GetPlayoffTable(BF.Data.Account.season, (err, result) =>
                {
                    if (err > 0)
                        return;
                    if (PlayerPrefs.GetInt("PlayOffStep", 1) < BF.Data.LeaguePlayoff.table.step
                    || BF.Data.LeaguePlayoff.table.gameover == 1)
                    {
                        if (BF.Data.LeaguePlayoff.table.gameover == 1)
                        {
                            PlayerPrefs.SetInt("PlayOffStep", 1);
                        }
                        else
                        {
                            if (BF.Data.LeaguePlayoff.table.step == 4)
                            {
                                PlayerPrefs.SetInt("PlayOffStep", 1);
                            }
                            else
                            {
                                PlayerPrefs.SetInt("PlayOffStep", BF.Data.LeaguePlayoff.table.step);
                            }
                        }

                        goPlayOffResult = true;
                    }
                    ;
                });
            }

            MatchOverTransition.SetActive(false);
            MatchResultUI.gameObject.SetActive(false);
            mainTabBottom.SetCanvasGroupRayCast(true);
            if (goPlayOffResult)
            {
                MovePage(PlayPageFlow.PlayoffResult);
            }
            else
            {


                if (GameInfo.Instance.gameType == GameType.Friendly)
                {
                    MovePage(PlayPageFlow.GameStartPage);
                }
                else
                {
                    if (BF.Data.League.IsRegularComplete)
                    {
                        MovePage(PlayPageFlow.MainPage);
                    }
                    else
                    {
                        MovePage(PlayPageFlow.GameStartPage);
                    }
                }
            }

            //if (PlayerPrefs.HasKey("bFirstDefeat") || PlayerPrefs.HasKey("bSecondDefeat") || PlayerPrefs.HasKey("bThirdDefeat"))
            //{
            //    MatchResult result = MatchResultUI.GetComponent<GameResultPage>().Matchresult;
            //    subPageManager.OpenHowToStrengthPage(result);
            //}

            GameInfo.Instance.state = GameState.Ready;
            GameSoundController.Instance.PlayRandomFadePlayList();
            dcUtil.DelayCallbackUnscaledTime(2f, () =>
            {
                resultMotmPage.TransitionActiveOff(false);
            });

            TurnManager.Instance.InitScore();
            InitScores();
        });

    }


    public void OnGameMenu()
    {
        //TODO; 플로우 적용시, 지우기.
        ////////////////////////////////////////
        ///         플로우 적용시         /////
        ////////////////////////////////////////
        //playPage.gameObject.SetActive(false);
        ////////////////////////////////////////
        ////          이윗부분 지우기.     ///
        ////////////////////////////////////////

        switch (GameInfo.Instance.state)
        {
            case GameState.Playing:
                playPage.gameObject.SetActive(false);

                break;
            case GameState.GameOver:
                playPage.gameObject.SetActive(false);
                Ingame.gameObject.SetActive(true);
                IngameResult.gameObject.SetActive(true);
                break;
        }
    }


    private List<GameObject> aniGetObjList = new List<GameObject>();


    // TODO : 추후에 TopBanner에 있는 AnimationGet과 중복이므로 옮겨서 사용하기.
    public void AnimationGetGold(Vector2 from, int point = 5, System.Action callback = null, bool bUpdateTarget = false, bool bSound = true) // 2 골드 1 달러 3 ~~
    {
        GameObject obj;
        GameObject toObj;
        Vector2 to;
        // 골드
        obj = goldObject;
        toObj = toGold;
        to = toGold.transform.position;

        point = Mathf.Clamp(point, 1, 5);

        var posList = new List<int> { 0, 30, -30, 60, -60 };

        for (int i = 0; i < point; i++)
        {
            GameObject myObj = null;
            // GameObject myObj = ObjectManager.Instance.GetObject("Gold");
            myObj = ObjectManager.Instance.GetObject("Money");
            myObj.GetComponent<Image>().sprite = rewardDollars.RandomPick();


            // GameObject myObj = Instantiate(obj, effectPanel.transform);
            // float tempX = Random.Range(-40, 40);
            var tempX = posList[i];
            myObj.SetActive(true);
            myObj.transform.SetParent(effectPanel.transform);
            // myObj.transform.SetParent(panelTopMenu.transform);
            myObj.transform.localPosition = new Vector3(from.x, from.y, 0);
            myObj.transform.localScale = Vector3.one * 1.4f;
            myObj.transform.rotation = Quaternion.identity;

            // var cb = callback;
            // if(i > 0)
            //     cb = null;

            Sequence seq = DOTween.Sequence();
            from.x += UnityEngine.Random.Range(0, 1.0f) * tempX;
            seq.Append(myObj.transform.DOJump(from, 50.0f, 1, UnityEngine.Random.Range(0.3f, 0.5f)));
            seq.Append(myObj.transform.DOMove(to, 0.5f).SetEase(Ease.InCubic).SetDelay(0.25f));
            seq.AppendCallback(() =>
            {
                PlayGetItemEffect(toObj);
                DestroyGetObj(myObj);
                // 달러
                //if (bUpdateTarget)
                //    UpdateCoinWithTarget();
                //else
                //    UpdateCoin();

                //if (bSound) GameSoundController.Instance?.PlayGetDollar();

                //ShowCoinBoxFlash();
                // else if(kind == 5) {
                //     UpdateLevel();
                // } 
                // else {
                //     if(bUpdateTarget)   
                //         UpdateCoinWithTarget(); 
                //     else
                //         UpdateCoin(); 

                //     if(kind == 1) {
                //         MainUIManager.Instance.coinBoxAni.Play("Flash");
                //     }
                // }
            });
            if (i == 0)
                seq.AppendCallback(() => callback?.Invoke());
            seq.SetUpdate(true);

            aniGetObjList.Add(myObj);
        }


    }

    public void AnimationGetStar(Transform target, int point = 5, System.Action callback = null, bool bUpdateTarget = false, bool bSound = true) // 2 골드 1 달러 3 ~~
    {
        GameObject obj;
        GameObject toObj;
        Vector2 to;
        // 골드
        Vector2 from = Camera.main.WorldToScreenPoint(target.position);
        obj = starObject;
        toObj = toStar;
        to = toStar.transform.position;

        point = Mathf.Clamp(point, 1, 5);

        var posList = new List<int> { 0, 30, -30, 60, -60 };

        for (int i = 0; i < point; i++)
        {
            GameObject myObj = null;
            // GameObject myObj = ObjectManager.Instance.GetObject("Gold");
            myObj = ObjectManager.Instance.GetObject("Star");

            // GameObject myObj = Instantiate(obj, effectPanel.transform);
            // float tempX = Random.Range(-40, 40);
            var tempX = posList[i];
            myObj.SetActive(false);
            myObj.transform.SetParent(InGameEffectPanel.transform);
            var rectTrs = myObj.transform as RectTransform;
            // myObj.transform.SetParent(panelTopMenu.transform);
            myObj.transform.localPosition = new Vector3(from.x, from.y, 0);
            myObj.transform.localScale = Vector3.one;
            myObj.transform.rotation = Quaternion.identity;

            // var cb = callback;
            // if(i > 0)00
            //     cb = null;

            Sequence seq = DOTween.Sequence();
            //from.x += UnityEngine.Random.Range(0, 1.0f) * tempX;
            //seq.Append((myObj.transform as RectTransform).DOJumpAnchorPos(from, 50.0f, 1, UnityEngine.Random.Range(0.3f, 0.5f)));
            //seq.AppendInterval(1.16f);

            seq.AppendCallback(() =>
            {
                myObj.SetActive(true);
                from = Camera.main.WorldToScreenPoint(target.position);

                RectTransform rect = myObj.transform as RectTransform;

                rect.anchoredPosition = new Vector3(from.x, from.y, 0);
            }).SetDelay(1.16f);
            seq.Append(myObj.transform.DOMove(to, 0.5f).SetEase(Ease.InCubic));
            seq.AppendCallback(() =>
            {
                PlayGetItemEffect(toObj);
                DestroyGetObj(myObj);
            });
            if (i == 0)
                seq.AppendCallback(() => callback?.Invoke());

            aniGetObjList.Add(myObj);
        }
    }

    public void PlayGetItemEffect(GameObject obj)
    {
        obj.transform.DOKill(true);
        obj.transform.DOPunchScale(Vector3.one * 0.3f, 0.25f);
    }

    public void DestroyGetObj(GameObject obj)
    {
        aniGetObjList.Remove(obj);
        // Destroy(obj);
        ObjectManager.Instance.PushObject(obj.name, obj);
    }

    public void SetGauge(TextMeshProUGUI text, Image gaugeImg, int currentValue, int maxValue)
    {
        StringBuilder stringBuilder = new StringBuilder();
        stringBuilder.Append(currentValue);
        stringBuilder.Append(" / ");
        stringBuilder.Append(maxValue);
        text.text = stringBuilder.ToString();

        float amount = (float)currentValue / maxValue;

        if (float.IsNaN(amount))
            amount = 0;

        gaugeImg.fillAmount = amount;
    }

    public string MakeStatString(int statBase, int stat, int max)
    {
        if (stat >= max)
            return $"<color=#{ColorUtility.ToHtmlStringRGBA(maxHighlightStatColor)}>{stat}  ({max})  +{stat - statBase}</color>";
        else if (stat > statBase)
            return $"{stat}  ({max})  <color=#{ColorUtility.ToHtmlStringRGBA(highlightStatColor)}>+{stat - statBase}</color>";
        else
            return $"{stat}  ({max})";
    }

    public string MakeStatNotBounsString(int statBase, int stat, int max)
    {
        if (stat >= max)
            return $"<color=#{ColorUtility.ToHtmlStringRGBA(maxHighlightStatColor)}>{stat}  ({max})</color>";
        else if (stat > statBase)
            return $"{stat}  ({max})";
        else
            return $"{stat}  ({max})";
    }

    public string MakeStatNotBounsString(int statBase, int stat)
    {
        if (stat > statBase)
            return $"{stat}";
        else
            return stat.ToString();
    }

    public string MakeStatString(int statBase, int stat)
    {
        if (stat > statBase)
            return $"{stat}  <color=#{ColorUtility.ToHtmlStringRGBA(highlightStatColor)}>+{stat - statBase}</color>";
        else
            return stat.ToString();
    }

    public void ChangeSiblingIndexPopupAndPage()
    {
        int popupIndex = popupManager.transform.GetSiblingIndex();
        int subIndex = subPageManager.transform.GetSiblingIndex();

        popupManager.transform.SetSiblingIndex(subIndex);
        subPageManager.transform.SetSiblingIndex(popupIndex);
    }

    public void PositionText(TextMeshProUGUI positionText, int positionIndex)
    {
        positionText.text = GetPositionString(positionIndex);
    }

    public string GetPositionString(int positionIndex)
    {
        return positionIndex switch
        {
            1 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_ST"),
            2 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_LW"),
            3 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_RW"),
            5 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_CAM"),
            6 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_CM"),
            7 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_LM"),
            8 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_RM"),
            9 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_CDM"),
            10 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_LWB"),
            11 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_RWB"),
            13 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_LB"),
            14 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_RB"),
            16 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_CB"),
            17 => dcJsonTable.getLocalData("Team_Lang", "UI_POSITION_GK"),
            _ => string.Empty
        };
    }
    Sequence seqBadwifi = null;
    public void PanelLoadingOn(bool isBadWifi = false)
    {
        panelLoading.SetActive(true);
        panelBadWifi.SetActive(false);

        if (seqBadwifi != null)
        {
            seqBadwifi.Kill();
            seqBadwifi = null;
        }
        if (isBadWifi)
            seqBadwifi = dcUtil.DelayCallbackUnscaledTime(2f, ShowBadwifi);
    }

    private void ShowBadwifi()
    {
        panelLoading.SetActive(true);
        panelBadWifi.SetActive(true);
    }

    public void PanelLoadingOff()
    {
        panelLoading.SetActive(false);
        panelBadWifi.SetActive(false);
        if (seqBadwifi != null)
        {
            seqBadwifi.Kill();
            seqBadwifi = null;
        }
    }

    public void ShowActionCard()
    {
        ActionCard.gameObject.SetActive(true);
    }

    public static string GetRewardText(BF.Data.RewardType type)
    {
        switch (type)
        {
            case BF.Data.RewardType.Gold:
                return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_01");
            case BF.Data.RewardType.Dollar:
                return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_00");
            case BF.Data.RewardType.Ball:
                return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_02");
            // case BF.Data.RewardType.BP:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_BP");
            // case BF.Data.RewardType.Exp:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_EXP");
            // case BF.Data.RewardType.Player:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_PLAYER");
            // case BF.Data.RewardType.TacticsCard:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_TACTICS_CARD");
            // case BF.Data.RewardType.PatternCoin:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_PATTERN_COIN");
            // case BF.Data.RewardType.Pill:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_PILL");
            // case BF.Data.RewardType.Cure:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_CURE");
            // case BF.Data.RewardType.TacticsCoin:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_TACTICS_COIN");
            // case BF.Data.RewardType.Equipment:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_EQUIPMENT");
            // case BF.Data.RewardType.Stadium:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_STADIUM");
            // case BF.Data.RewardType.UpgradeStone:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_UPGRADE_STONE");
            // case BF.Data.RewardType.CardPack:
            //     return dcJsonTable.getLocalData("Main_Lang", "UI_REWARD_CARD_PACK");
            default:
                return string.Empty;
        }
    }

    public static Sprite LoadRewardSprite(BF.Data.RewardType type, int param = 0)
    {
        switch (type)
        {
            case BF.Data.RewardType.Gold: return GameInfo.Property.spriteProperty.GoldSprite[0];
            case BF.Data.RewardType.Dollar: return GameInfo.Property.spriteProperty.DollarSprite[0];
            case BF.Data.RewardType.Ball: return GameInfo.Property.spriteProperty.BallSprite[0];
            case BF.Data.RewardType.BP: return GameInfo.Property.spriteProperty.BpSprite;
            case BF.Data.RewardType.Exp: return GameInfo.Property.spriteProperty.ExpSprite;
            case BF.Data.RewardType.Player: return GameInfo.Property.spriteProperty.PlayerCard;
            case BF.Data.RewardType.TacticsCard: return GameInfo.Property.spriteProperty.ActionCards_Small[param];
            case BF.Data.RewardType.PatternCoin: return GameInfo.Property.spriteProperty.PatternCoinSprite[0];
            case BF.Data.RewardType.Pill: return GameInfo.Property.spriteProperty.PillSpirte[0];
            case BF.Data.RewardType.Cure: return GameInfo.Property.spriteProperty.CureSpirte[0];
            case BF.Data.RewardType.TacticsCoin: return GameInfo.Property.spriteProperty.ActionCoinSprite[0];
            case BF.Data.RewardType.Equipment: return GameInfo.Property.spriteProperty.EquipmentIcon[param - 1];
            case BF.Data.RewardType.Stadium: return GameInfo.Property.spriteProperty.Stadiums_Small[param];
            case BF.Data.RewardType.UpgradeStone: return GameInfo.Property.spriteProperty.UpgradeStone;
            case BF.Data.RewardType.CardPack: return GameInfo.Property.spriteProperty.CardPackSmall_Img[param - 1];
            default:
                Debug.LogWarning($"현재 추가되지않은 이미지: {type}");
                return null;
        }
    }

    public string LoadRewardText(BF.Data.RewardType type, int param = 0)
    {
        switch (type)
        {
            case BF.Data.RewardType.Gold: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_01");
            case BF.Data.RewardType.Dollar: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_00");
            case BF.Data.RewardType.Ball: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_02");
            case BF.Data.RewardType.BP: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_03");
            case BF.Data.RewardType.Exp: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_04");
            case BF.Data.RewardType.Player: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_05");
            case BF.Data.RewardType.TacticsCard: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_06");
            case BF.Data.RewardType.PatternCoin: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_07");
            case BF.Data.RewardType.Pill: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_08");
            case BF.Data.RewardType.Cure: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_09");
            case BF.Data.RewardType.TacticsCoin: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_10");
            case BF.Data.RewardType.Equipment: return dcJsonTable.getLocalData("Main_Lang", "PRIME_ICON_11");
            case BF.Data.RewardType.CardPack: return dcJsonTable.getLocalData("Shop_Lang", "UI_CARDPACK_NAME");
            default:
                Debug.LogWarning($"현재 추가되지않은 이미지: {type}");
                return null;
        }
    }


    public static bool CheckPrice(BF.Data.RewardType type, ulong price, int param = 0)
    {
        switch (type)
        {
            case BF.Data.RewardType.Gold:
                if (price > BF.Data.Account.cash)
                {
                    return false;
                }
                break;
            case BF.Data.RewardType.Dollar:
                if (price > BF.Data.Account.money)
                {
                    return false;
                }
                break;
            case BF.Data.RewardType.Ball:
                if (price > BF.Data.Account.ball)
                {

                    return false;
                }
                break;

        }


        return true;
    }

    public string GetCardPackNameText(int param)
    {
        switch (param)
        {
            case 1:
                return dcJsonTable.getLocalData("Shop_Lang", "UI_FREEPACK_NAME");
            case 2:
                return dcJsonTable.getLocalData("Shop_Lang", "UI_ELITEPACK_NAME");
            case 3:
                return dcJsonTable.getLocalData("Shop_Lang", "UI_SUPERELITEPACK_NAME");
            case 4:
                return dcJsonTable.getLocalData("Shop_Lang", "UI_GEARPACK_NAME");
            case 5:
                return dcJsonTable.getLocalData("Shop_Lang", "UI_ELITEGEARPACK_NAME");
            case 6:
                return dcJsonTable.getLocalData("Shop_Lang", "UI_ATTACKERPACK_NAME");
            case 7:
                return dcJsonTable.getLocalData("Shop_Lang", "UI_MIDFIEDERPACK_NAME");
            case 8:
                return dcJsonTable.getLocalData("Shop_Lang", "UI_DEFENDERPACK_NAME");
        }
        return null;
    }

    public static bool CheckingPrice(int type, ulong price, int param = 0)
    {
        return CheckPrice((BF.Data.RewardType)type, price, param);
    }
    public int Miniute()
    {
        return minute;
    }

    public string GetTimeText()
        => string.Format("{0:D2}:{1:D2}", minute, second);

    public int GetMinute => minute;



    public void NameParentActive(bool isON)
    {
        NameParent.SetActive(isON);
    }


    public void SetDrawPack(EFreePackType freePackType, int leftPrice, int rightPrice, System.Action callback, System.Action completeCallback)
    {

    }

    /// <summary>
    /// 서버에서 받는 티어가 1이 가장안좋은 6인 상황임 -> 고로 함수를 통해서 역순으로 가져올것.
    /// </summary>

    public int ReverseTierMapping(int tierindex)
    {
        int[] mapping = { 6, 5, 4, 3, 2, 1 };
        if (tierindex >= 1 && tierindex <= 6)
            return mapping[tierindex - 1];

        return 6;

    }

    public void RestartClient()
    {
        UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Title");
    }


    public string GetPrePrice(string input, int multipleCount)
    {
        if (string.IsNullOrEmpty(input))
        {
            return "0";
        }

        // 숫자의 시작과 끝 인덱스 찾기
        int firstNumericIndex = -1;
        int lastNumericIndex = -1;

        // 첫 번째 숫자 위치 찾기
        for (int i = 0; i < input.Length; i++)
        {
            if (char.IsDigit(input[i]) || input[i] == '.' || input[i] == ',')
            {
                if (firstNumericIndex == -1)
                    firstNumericIndex = i;
                lastNumericIndex = i;
            }
        }

        // 숫자가 없는 경우
        if (firstNumericIndex == -1)
        {
            return "0";
        }

        // 앞쪽 단위, 숫자 부분, 뒤쪽 단위 분리
        string prefixUnit = input.Substring(0, firstNumericIndex);
        string numericPart = input.Substring(firstNumericIndex, lastNumericIndex - firstNumericIndex + 1);
        string suffixUnit = input.Substring(lastNumericIndex + 1);

        // 숫자 파싱 및 계산
        if (float.TryParse(numericPart, NumberStyles.Number, CultureInfo.InvariantCulture, out float numericPrice))
        {
            float multipliedPrice = numericPrice * multipleCount;

            string formattedPrice = multipliedPrice % 1 == 0
            ? multipliedPrice.ToString("F0", CultureInfo.InvariantCulture)
            : multipliedPrice.ToString("0.##", CultureInfo.InvariantCulture);

            return prefixUnit + formattedPrice + suffixUnit;
        }
        else
        {
            return "0";
        }
    }

    public void GetThousandSeparatorPrice(TextMeshProUGUI txtPrice, TextMeshProUGUI txtPrePrice, string price, string prePrice)
    {
        txtPrice.text = price;
        txtPrePrice.text = prePrice;
    }

    public string FormatToThousandSeparator(string input, CultureInfo cultureInfo)
    {
        if (string.IsNullOrEmpty(input))
            return "0";

        int firstNumericIndex = 0;
        while (firstNumericIndex < input.Length && !char.IsDigit(input[firstNumericIndex]))
        {
            firstNumericIndex++;
        }

        string nonNumericPart = input.Substring(0, firstNumericIndex);
        string numericPart = input.Substring(firstNumericIndex);

        if (decimal.TryParse(numericPart, NumberStyles.Number, cultureInfo, out decimal numericValue))
        {
            return nonNumericPart + numericValue.ToString(cultureInfo);
        }
        else
        {
            return "0";
        }
    }

    public string FormatDateOnly(string dateTimeString)
    {
        if (DateTime.TryParse(dateTimeString, out DateTime dateTime))
        {
            return dateTime.ToString("HH:mm");
        }
        return dateTimeString;
    }


    public T GetSubPage<T>() where T : SubPageEvent
    {
        return subPageManager.GetSubPage<T>();
    }

    public void SetRemainTime(string remainTime, TextMeshProUGUI timerText, System.Action onTimeExpired = null, CancellationTokenSource token = null, string timerTag = "Timer")
    {
        var time = dcUtil.GetElapseTime(remainTime);
        if (time > 0)
        {
            timerText.gameObject.SetActive(false);
            onTimeExpired?.Invoke();
            timerText.gameObject.SetActive(true);
        }
        else
        {
            if (token == null)
                token = new CancellationTokenSource();
            dcUtil.Timer(timerText, remainTime, "{0}", () => SetRemainTime(remainTime, timerText, onTimeExpired, token, timerTag), token, tag: timerTag);
        }
    }

    public bool IsLeagueChallengeStageActive(int minChapter)
    {
        LeagueChallengeData data = LeagueChallengeData.Get(LeagueChallenge.stage);
        if (data == null)
            data = LeagueChallengeData.Get(LeagueChallenge.stage - 1);
        return data.CHAPTER > minChapter;
    }

    public bool IsLeagueChallengeStageEqual(int equalChapter)
    {
        LeagueChallengeData data = LeagueChallengeData.Get(LeagueChallenge.stage);

        if (data == null)
            data = LeagueChallengeData.Get(LeagueChallenge.stage - 1);
        return data.CHAPTER == equalChapter;
    }

    public void SetMainTabBottom(bool isActive)
    => mainTabBottom.gameObject.SetActive(isActive);

    #region Page Flow
    public void PageFlow()
    {
        SwitchFlow();
        ShowCurrentPage();
    }


    private Coroutine tapToProceedTimerCoroutine;

    public Coroutine StartTapToProceedTimer(TextMeshProUGUI txtTapToProceed, GameObject tapToProceedObj, System.Action callback, System.Func<bool> isTapToProceedFunc)
    {
        if (tapToProceedTimerCoroutine != null)
        {
            StopCoroutine(tapToProceedTimerCoroutine);
            tapToProceedTimerCoroutine = null;
        }

        tapToProceedTimerCoroutine = StartCoroutine(WaitForTapToProceed(txtTapToProceed, tapToProceedObj, callback, isTapToProceedFunc));
        return tapToProceedTimerCoroutine;
    }

    public void StopTapToProceedTimer()
    {
        if (tapToProceedTimerCoroutine != null)
        {
            StopCoroutine(tapToProceedTimerCoroutine);
            tapToProceedTimerCoroutine = null;
        }
    }

    private IEnumerator WaitForTapToProceed(TextMeshProUGUI txtTapToProceed, GameObject tapToProceedObj, System.Action callback, System.Func<bool> isTapToProceedFunc)
    {
        float time = 0;
        while (time < 5f && !isTapToProceedFunc())
        {
            time += Time.unscaledDeltaTime;
            if (txtTapToProceed != null)
                txtTapToProceed.text = dcJsonTable.getLocalFormatData("Strategy_Lang", "STRATEGY_UI_TAB", 5 - (int)time);
            yield return null;
        }

        if (tapToProceedObj != null)
            tapToProceedObj.SetActive(false);
        yield return null;
        callback?.Invoke();

        tapToProceedTimerCoroutine = null;
    }

    public void MovePage(PlayPageFlow F)
    {
        flow = F;
        ShowCurrentPage();
    }
    private void SwitchFlow()
    {
        switch (flow)
        {
            case PlayPageFlow.Beginning:
                flow = PlayPageFlow.MainPage;
                break;
            case PlayPageFlow.MainPage:
                if (playPage.mainPage.mainPageType == MainPageGameType.RegularMode)
                    flow = PlayPageFlow.RegularLeaguePage;
                else if (playPage.mainPage.mainPageType == MainPageGameType.PrimeLeagueMode)
                    flow = PlayPageFlow.PrimeLeaguePage;
                else if (playPage.mainPage.mainPageType == MainPageGameType.LeagueChallengeMode)
                    flow = PlayPageFlow.MainPage;
                else
                    flow = PlayPageFlow.SpecialMainPage;
                break;
            case PlayPageFlow.SpecialMainPage:
                SpeicalModePage();
                break;
            case PlayPageFlow.GameStartPage:
            case PlayPageFlow.FriendlyMatchPage:
                flow = PlayPageFlow.Ingame;
                break;
            case PlayPageFlow.PrimeLeagueMatchPage:
                flow = PlayPageFlow.Ingame;
                break;
            case PlayPageFlow.Ingame:
                flow = PlayPageFlow.Result;
                break;
            case PlayPageFlow.Result:
                flow = PlayPageFlow.ResultStat;
                break;
            case PlayPageFlow.ResultStat:
                flow = PlayPageFlow.GameStartPage;
                break;
        }
    }

    private void ShowCurrentPage()
    {
        if (curPage != null) curPage.gameObject.SetActive(false);
        switch (flow)
        {
            case PlayPageFlow.MainPage:
                {
                    playPage.OpenMainPage();
                    curPage = playPage.mainPage.gameObject;
                    break;
                }
            case PlayPageFlow.GameStartPage:
                {
                    playPage.OpenMatchPage();
                    curPage = playPage.matchPage.gameObject;
                    break;
                }
            case PlayPageFlow.RegularLeaguePage:
                {
                    playPage.OpenRegularPage();
                    curPage = playPage.regularLeaguePage.gameObject;
                    break;
                }
            case PlayPageFlow.RegularLeagueMatchPage:
                {
                    subPageManager.OpenRegularMatchPage();
                    curPage = subPageManager.GetSubPage<RegularLeagueMatchPage>().gameObject;
                    break;
                }
            case PlayPageFlow.Ingame:
                {
                    OnClickMatchStartButton();
                    break;
                }
            case PlayPageFlow.SpecialMainPage:
                {
                    playPage.OpenSpecialPage();
                    curPage = playPage.specialPage.gameObject;
                    break;
                }
            case PlayPageFlow.CupCompetition:
                {
                    playPage.OpenCupCompetitionPage();
                    curPage = playPage.cupCompetitionPage.gameObject;
                    break;
                }
            case PlayPageFlow.PlayoffResult:
                {
                    playPage.OpenPlayOffResultPage();
                    curPage = playPage.playoffResultPage.gameObject;
                }
                break;
            case PlayPageFlow.FriendlyMatch:
                {
                    playPage.OpenFriendlyPage();
                    curPage = playPage.friendlyMatchPage.gameObject;
                    break;
                }
            case PlayPageFlow.FriendlyMatchPage:
                {
                    playPage.OpenFriendlyMatchPage();
                    curPage = curPage = playPage.matchPage.gameObject;
                }
                break;
            case PlayPageFlow.PrimeLeaguePage:
                {
                    playPage.OpenPrimeLeaguePage();
                    curPage = playPage.primeLeaugePage.gameObject;
                    break;
                }
            case PlayPageFlow.PrimeLeagueMatchPage:
                {
                    playPage.OpenPrimeLeagueMatchPage();
                    curPage = playPage.matchPage.gameObject;
                    break;
                }
            case PlayPageFlow.P2League:
                {
                    playPage.OpenP2LeagueGamePage();
                    curPage = playPage.p2LeaguePage.gameObject;
                    break;
                }
            case PlayPageFlow.RisingStar:
                {
                    playPage.OpenRisingStarPage();
                    curPage = playPage.risingStarPage.gameObject;
                    break;
                }
            case PlayPageFlow.LeaguechallengePage:
                {
                    playPage.OpenLeagueChallengePage();
                    curPage = playPage.leagueChallengePage.gameObject;
                    break;
                }
            case PlayPageFlow.Result:
                {
                    curPage = MatchResultUI.gameObject;
                    MatchResultUI.GetComponent<GameResultPage>().Init();
                    break;
                }
            case PlayPageFlow.ResultStat:
                {
                    //ShowAndHideResultStat(true);
                    curPage = resultStatPage.gameObject;
                    resultStatPage.Init();
                    break;
                }

        }
    }

    public void SpeicalModePage()
    {
        var page = playPage.specialPage.specialGameType;
        switch (page)
        {
            case SpeicalPageGameType.CupCompetition:
                flow = PlayPageFlow.CupCompetition;
                break;
            case SpeicalPageGameType.FreindlyMatch:
                flow = PlayPageFlow.FriendlyMatch;
                break;
            case SpeicalPageGameType.P2League:
                flow = PlayPageFlow.P2League;
                break;
            case SpeicalPageGameType.RisingStar:
                flow = PlayPageFlow.RisingStar;
                break;
        }
    }

    public void OpenPopup(GameObject myPopup, System.Action callback = null)
    {
        PopUpController popup = myPopup.GetComponent<PopUpController>();
        popup.OpenPopup(callback);
    }

    public void OpenPopupMessage(string msg, System.Action callback = null)
    {
        OpenPopup(msgPopup.gameObject);
        msgPopup?.SetInfo(msg, 0, callback);
    }

    public void OpenPopupMessageError(int err, System.Action callback = null)
    {
        OpenPopup(errMsgPopup.gameObject);
        errMsgPopup?.SetInfo(err, callback);
    }

    public void OpenPopupMessageYesNo(string title, string msg, System.Action cbYes = null, System.Action cbNo = null)
    {
        OpenPopup(msgPopup.gameObject);
        msgPopup?.SetInfo(title, msg, EMessagePopupType.OKCancel, cbYes, cbNo);
    }

    public void OpenPopupMessageYesNo(string title, string msg, string txtYes, string txtNo, System.Action cbYes = null, System.Action cbNo = null)
    {
        OpenPopup(msgPopup.gameObject);
        msgPopup?.SetInfo(title, msg, txtYes, txtNo, EMessagePopupType.OKCancel, cbYes, cbNo);

    }

    public void OpenPopupMessageOnlyYes(string title, string msg, System.Action cbYes = null)
    {
        OpenPopup(msgPopup.gameObject);
        msgPopup?.SetInfo(title, msg, 0, cbYes);
    }

    public void OpenInGamePopupMessageYes(string title, string msg, bool isFF, System.Action cbYes = null)
    {
        OpenPopup(ingameMsgPopup.gameObject);
        ingameMsgPopup?.SetInfo(title, msg, EMessagePopupType.OKCancel, isFF, cbYes);
    }

    public void OpenInGamePopupMessageYesNo(string title, string msg, bool isFF, System.Action cbYes = null, System.Action cbNo = null)
    {
        //OpenPopup(ingameMsgPopup.gameObject);
        //ingameMsgPopup?.SetInfo(title, msg, EMessagePopupType.OKCancel, isFF, cbYes, cbNo);
    }

    public void OnClickAppendance()
    {
        OpenAppendancePopup();
    }

    public void OpenAppendancePopup(System.Action callback = null)
    {
        OpenPopup(attendancePopup.gameObject);
    }


    #endregion

    #region SeasonEnd Timer

    public bool CheckTimeOver()
    {
        if (TurnManager.Instance.isTurnTest)
            return false;
        return playPage.mainPage.seasonEndTimer.CheckTimeOver();
    }

    #endregion

    #region WatchAd
    public void WatchAd(System.Action cb, System.Action adCallback, bool isAD)
    {
        if (isAD)
        {
            WatchAd(() =>
            {
                cb?.Invoke();
                adCallback?.Invoke();
            });
        }
        else
        {
            cb?.Invoke();
        }
    }

    public void WatchAd(System.Action cb, System.Action cancelcb = null)
    {
        if (BigframesAdManager.Instance.IsRewardedAdReady() == true)
        {
            BigframesAdManager.bPurchaseProcess = true;
            // GameSoundController.Instance.StopBGM();
            BigframesAdManager.Instance.ShowRewardedAd(() =>
            {
                // GameSoundController.Instance.PlayBGM();
                cb?.Invoke();
            });
        }
        else
        {
            BigframesAdManager.bPurchaseProcess = false;
            string title = dcJsonTable.getLocalData("Common_Lang", "NOTICE");
            string desc = dcJsonTable.getLocalData("Main_Lang", "NO_RESPOND_AD_1");
            popupManager.OpenPopupMessage(title, desc, cancelcb);
        }
    }
    #endregion // WatchAd
}
