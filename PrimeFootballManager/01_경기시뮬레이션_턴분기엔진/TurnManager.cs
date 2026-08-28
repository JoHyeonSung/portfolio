using UnityEngine;
using System.Linq;
using System;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.Playables;
using BF.Data;
using System.Threading.Tasks;



#if UNITY_EDITOR
using UnityEditor;
#endif

[Serializable]
public enum ETurnPlayType
{
    None = 0,
    Skip,
    OnlyGoal,
    OnlyHighlight,
    HighlightWithText,
    OnlySetPiece,
    OnlySkill,
}





[Serializable]
public class Turn
{
    public int turnID;
    public BranchBehaviour[] branches;
    public int successIndex;
    public int highlightIndex;
    public bool isAway;
    public bool isHighlight;

    public BranchBehaviour[] ShootingBranches;
    public BranchBehaviour[] Dribble80Branches;
    public BranchBehaviour[] Dribble90Branches;
    /// <summary>
    /// 드리블 브런치 Index (1부터 시작)
    /// </summary>
    public int DribbleBranch = -1;
    [HideInInspector]
    public int DribbleIndex = -1;
    /// <summary>
    /// ShootingIndex가 -1이 아니면 ShootingBranches[ShootingIndex]를 실행
    /// </summary>
    public int ShootingIndex = 0;

    // 복사 생성자
    public Turn(Turn other)
    {
        this.turnID = other.turnID;
        this.branches = other.branches;
        this.successIndex = other.successIndex;
        this.highlightIndex = other.highlightIndex;
    }

    public Turn(Turn other, int shootingIndex, int dribbleIndex, bool is80Dribble)
    {
        this.turnID = other.turnID;
        this.DribbleBranch = other.DribbleBranch;
        List<BranchBehaviour> tempBranches = new List<BranchBehaviour>();
        tempBranches.AddRange(other.branches);
        if (shootingIndex != -1 && shootingIndex != 0)
        {
            try
            {
                tempBranches.RemoveAt(tempBranches.Count - 1);
                tempBranches.Add(other.ShootingBranches[shootingIndex - 1]);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Debug.LogError("turnID : " + other.turnID + " shootingIndex : " + shootingIndex);
            }

        }

        shootingIndex = shootingIndex == -1 ? 0 : shootingIndex;

        if (dribbleIndex != -1 && dribbleIndex != 0)
        {
            try
            {
                tempBranches.RemoveAt(DribbleBranch - 1);
                if (is80Dribble)
                {
                    tempBranches.Insert(DribbleBranch - 1, other.Dribble80Branches[dribbleIndex - 1]);
                }
                else
                {
                    tempBranches.Insert(DribbleBranch - 1, other.Dribble90Branches[dribbleIndex - 1]);
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        this.branches = tempBranches.ToArray();

        this.ShootingIndex = shootingIndex;
        this.DribbleIndex = dribbleIndex;

        this.successIndex = other.successIndex;
        this.highlightIndex = other.highlightIndex;
    }

    public CHAINTYPE GetChainType()
    {
        return (CHAINTYPE)ChainData.Get(turnID).CHAIN_TYPE;
    }

    public Turn()
    {

    }
}

public class SwapPlayerLists
{
    public Player playerA;
    public Player playerB;

    public SwapPlayerLists(Player playerA, Player playerB)
    {
        this.playerA = playerA;
        this.playerB = playerB;
    }
}



[Serializable]
public class CelebrationBranch
{
    public PlayableDirector Timeline;
    public BranchBehaviour Branch;
}


public class TurnManager : MonoSingleton<TurnManager>
{
    private const float ChainDefaultTimeScale = 1.3f;
    private const float ChainFastTimeScale = 1.8f;


    public float timeScale = 1.0f;

    /// <summary>
    /// 배속용 변수
    /// </summary>
    [Header("Test")]
    public float timeScaleScale = 1.3f;
    public bool isTurnTest = false;
    /// <summary>
    /// 클러치 타임 이동용 변수
    /// </summary>
    public int goIndex = -1;

    [HideInInspector]
    private bool GetCurrencyFromBody = false;
    [HideInInspector]
    private float CurrencyFromBodyFactor = 4.0f;
    [HideInInspector]
    public bool GetCurrenyFromUI = true;

    [Header("==== Playoff Test ====")]
    [SerializeField] bool isPlayoffTest = false;
    [SerializeField] int testHomeScore = 0;
    [SerializeField] int testAwayScore = 0;

    private void Update()
    {
        if (IsOnGame)
        {
            if (Time.timeScale != timeScale * timeScaleScale)
                Time.timeScale = timeScale * timeScaleScale;
        }
        else
        {
            if (Time.timeScale != 1) Time.timeScale = 1;
        }
    }
    [Space]
    public ETurnPlayType TurnPlayType = ETurnPlayType.None;
    public List<Turn> turns = new List<Turn>();

    public bool isAway = true;
    public bool isFirstHalf = true;

    public BranchBehaviour EntryBranch;
    public BranchBehaviour[] kickOffBranches;

    public CelebrationBranch[] celebrationBranches;
    public int CelebrationIndex = -1;

    public PlayableDirector EntryTimeline;

    public Transform turnTarget;
    public Transform turnAwayTarget;
    public GameObject turnTargetUI;
    public GameObject turnAwayTargetUI;
    public SpriteRenderer turnUserTargetGrade;
    public SpriteRenderer turnOppTargetGrade;
    public RectTransform homeNameUI;
    public TextMeshProUGUI homeNameText;
    public RectTransform awayNameUI;
    public TextMeshProUGUI awayNameText;

    public GameObject skillCamera;

    public Transform EffectPrewarmObject;

    [Space]
    public GameObject fxSuccess;
    public GameObject fxTurnover;
    public GameObject fxSkillIdle;
    public GameObject fxSkillActive;
    public PlayerHUD PlayerHUD;

    [Space]

    private Player[] initPlayers;

    public float SuccessPercentage = 0.75f;

    public Camera GameCamera;
    public Camera UICamera;

    private int homeScore = 0;
    private int awayScore = 0;

    private bool isShowName = true;

    public Canvas ParentCanvas;

    private Player skillActivePlayer;

    private List<SwapPlayerLists> swapPlayerLists = new();

    private bool SkipCelebration = false;
    private bool SkipEntry = false;

    public bool IsOnNarration { get; set; }
    public bool IsOnCelebration { get; set; }
    public bool IsOnFF { get; set; }
    public bool IsOnGameSkip { get; set; } = false;

    public bool UseLastMinute { get; set; } = false;

    public bool IsAutoActionCard = false;

    public List<Sequence> uiTweens = new();

    // 메모리 해제 중복 호출 방지 플래그
    private bool isReleasingMemory = false;

    public bool isShowHomeFailInOnlyGoal = false;
    public bool isShowAwayFailInOnlyGoal = false;

    public int homeFailOnlyGoalIndex = -1;
    public int awayFailOnlyGoalIndex = -1;


    private void Awake()
    {
        initPlayers = FindObjectsOfType<Player>();
        homeNameText = homeNameUI.GetComponent<TextMeshProUGUI>();

        homeScore = 0;
        awayScore = 0;

        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        GetCurrenyFromUI = false;
        IsOnNarration = true;

        timeScaleScale = ChainDefaultTimeScale;
        IsOnFF = false;

        StartCoroutine(PrewarmEffectCoroutine());
    }

    private IEnumerator PrewarmEffectCoroutine()
    {
        fxSuccess.SetActive(true);
        fxTurnover.SetActive(true);
        fxSkillIdle.SetActive(true);
        fxSkillActive.SetActive(true);
        fxSuccess.GetComponentsInChildren<ParticleSystem>().ToList().ForEach(x => x.Simulate(2.0f, true, true, true));
        fxTurnover.GetComponentsInChildren<ParticleSystem>().ToList().ForEach(x => x.Simulate(2.0f, true, true, true));
        fxSkillIdle.GetComponentsInChildren<ParticleSystem>().ToList().ForEach(x => x.Simulate(2.0f, true, true, true));
        fxSkillActive.GetComponentsInChildren<ParticleSystem>().ToList().ForEach(x => x.Simulate(2.0f, true, true, true));
        yield return new WaitForSeconds(2.0f);
        fxSuccess.SetActive(false);
        fxTurnover.SetActive(false);
        fxSkillIdle.SetActive(false);
        fxSkillActive.SetActive(false);
    }

    public void Start()
    {
        FollowCamera.Instance.gameObject.SetActive(false);
        StadiumSetter.Instance.gameObject.SetActive(false);
    }

    public void InitScore()
    {
        homeScore = 0;
        awayScore = 0;
    }

    private void OnEnable()
    {
        UIManager.Instance.InitScores();
    }

    float maxTime = 0.2f;

    private int GetScoreInIndex(int index, bool isAway = false)
    {
        int score = 0;

        for (int i = 0; i < index; i++)
        {
            if (i < index)
            {
                if ((isAway == turns[i].isAway) && turns[i].successIndex == turns[i].branches.Length)
                {
                    score++;
                }
            }
        }

        return score;
    }

    public void GoSkip()
    {
        StartCoroutine(PlaySkip(CurrentIndex, turns.Count));
    }

    private int _lastUserId = -1;
    private int _lastOppId = -1;

    private void LateUpdate()
    {
        if (!IsOnGame) return;
        if (!isShowName)
        {
            if (homeNameUI.gameObject.activeSelf)
                homeNameUI.gameObject.SetActive(false);
            if (awayNameUI.gameObject.activeSelf)
                awayNameUI.gameObject.SetActive(false);

            return;
        }
        try
        {
            if (turnTarget != null && GameCamera != null)
            {
                turnTargetUI.transform.position = turnTarget.position;
                Vector3 worldPos = turnTarget.position + new Vector3(0, -0.5f, 0);
                Vector2 screenPoint = GameCamera.WorldToScreenPoint(worldPos);

                RectTransform canvasRect = ParentCanvas.transform as RectTransform;
                Vector2 localPoint;

                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out localPoint);

                homeNameUI.anchoredPosition = localPoint;
            }
            else if (TeamManager.Instance.UserPlayers.Count > 0)
            {
                float min = float.MaxValue;
                Player nearPlayer = TeamManager.Instance.UserPlayers[0];
                foreach (var player in TeamManager.Instance.UserPlayers)
                {
                    var distance = Vector3.Distance(Ball.Instance.transform.position, player.animator.transform.position);
                    if (min > distance)
                    {
                        min = distance;
                        nearPlayer = player;
                    }
                }


                turnTargetUI.transform.position = nearPlayer.animator.transform.position;
                int userId = nearPlayer.stat.ID;
                if (_lastUserId != userId)
                {
                    var playerInfo = PlayerList.Get(nearPlayer.stat.ID);
                    _lastUserId = userId;

                    homeNameText.text = "Lv." + playerInfo.level + " " + nearPlayer.GetPlayerName();
                    turnUserTargetGrade.sprite = GameInfo.Property.spriteProperty.GetGradeSprite(playerInfo.stat.GRADE, playerInfo.level);
                }

                if (homeNameUI.gameObject.activeSelf && GameCamera != null)
                {
                    Vector3 worldPos = nearPlayer.nameAnchor.position + new Vector3(0, -0.5f, 0);
                    Vector2 screenPoint = GameCamera.WorldToScreenPoint(worldPos);

                    RectTransform canvasRect = ParentCanvas.transform as RectTransform;
                    Vector2 localPoint;

                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out localPoint);

                    // set it
                    homeNameUI.anchoredPosition = localPoint;
                }
            }
            else
            {
                homeNameUI.gameObject.SetActive(false);
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            homeNameUI.gameObject.SetActive(false);
        }

        try
        {

            if (turnAwayTarget != null && GameCamera != null)
            {
                turnAwayTargetUI.transform.position = turnAwayTarget.position;
                Vector3 worldPos = turnAwayTarget.position + new Vector3(0, -0.5f, 0);
                Vector2 screenPoint = GameCamera.WorldToScreenPoint(worldPos);

                RectTransform canvasRect = ParentCanvas.transform as RectTransform;
                Vector2 localPoint;

                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out localPoint);

                // set it
                awayNameUI.anchoredPosition = localPoint;
            }
            else if (TeamManager.Instance.OpponentPlayers.Count > 0)
            {
                float min = float.MaxValue;
                Player nearPlayer = TeamManager.Instance.OpponentPlayers[0];
                foreach (var player in TeamManager.Instance.OpponentPlayers)
                {
                    var distance = Vector3.Distance(Ball.Instance.transform.position, player.animator.transform.position);
                    if (min > distance)
                    {
                        min = distance;
                        nearPlayer = player;
                    }
                }

                turnAwayTargetUI.transform.position = nearPlayer.animator.transform.position;
                int oppId = nearPlayer.stat.ID;
                if (_lastOppId != oppId)
                {
                    BF.Data.Player playerInfo = null;
                    if (isTurnTest)
                        playerInfo = PlayerList.Get(nearPlayer.stat.ID);
                    else
                        playerInfo = GameInfo.Instance.OppInfo.Get(nearPlayer.stat.ID);

                    _lastOppId = oppId;

                    awayNameText.text = "Lv." + playerInfo.level + " " + nearPlayer.GetPlayerName();
                    turnOppTargetGrade.sprite = GameInfo.Property.spriteProperty.GetGradeSprite(playerInfo.stat.GRADE, playerInfo.level);
                }
                if (awayNameUI.gameObject.activeSelf && GameCamera != null)
                {
                    Vector3 worldPos = nearPlayer.nameAnchor.position + new Vector3(0, -0.5f, 0);
                    Vector2 screenPoint = GameCamera.WorldToScreenPoint(worldPos);

                    RectTransform canvasRect = ParentCanvas.transform as RectTransform;
                    Vector2 localPoint;

                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out localPoint);

                    // set it
                    awayNameUI.anchoredPosition = localPoint;
                }
            }
            else
            {
                awayNameUI.gameObject.SetActive(false);
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            awayNameUI.gameObject.SetActive(false);
        }


        branchTime += Time.deltaTime;

    }
    public BranchBehaviour currentBranch;
    private float currentDuration = 0;
    private float currentCelebrationDuration = 0;
    private CelebrationBranch currentCelebrationBranch;
    private Player ScorePlayer = null;

    public bool isOnlyHomeTurn = false;
    public bool isRandomIndex = false;

    [Space]
    public float branchTime = 0f;

    public bool onlyCheckCelebration = false;

    bool isShowKickOff = false;

    public bool IsOnGame { get; set; }

    private int currentIndex;
    public int CurrentIndex => currentIndex;

    private int branchIndex = 0;
    public int BranchIndex => branchIndex;

    public int InstructionCount = 0;

    public bool IsSkip = false;

    [ContextMenu(nameof(PlayTurns))]
    public void PlayTurns()
    {
        EntryTimeline.gameObject.SetActive(false);

        StopAllCoroutines();

        GameInfo.LogEvent("InGame_Coroutine", LogEventType.Normal);

        StartCoroutine(SetPlayerCoroutine());

    }

    bool isShowTutorial = false;

    public IEnumerator SetPlayerCoroutine()
    {
        InstructionCount = 0;
        IsOnGameSkip = false;
        var players = TeamManager.Instance.Players;
        isAway = false;
        var turnIndex = 0;
        currentIndex = 0;
        currentBranch = null;
        FollowCamera.Instance.isShoot = false;
        UIManager.Instance.CurrentTurn.IngameBtns.SetActiveGameObjects(false);
        UIManager.Instance.CurrentTurn.SetManagerInstructionPageActive(false);
        UIManager.Instance.CurrentTurn.SetInstructionCountUI();
        UIManager.Instance.MyTurn.ClearShiftUI();
        UIManager.Instance.BuffUI.HideBuffUI();
        UIManager.Instance.BuffUI.SkillChainUI.gameObject.SetActive(false);
        UIManager.Instance.BuffUI.HideSkillBranchUI();
        UIManager.Instance.BuffUI.HideAfterSkillBranchUI();
        UIManager.Instance.InitScores();
        UIManager.Instance.ShowAndHideCelebrationUI(false);

        foreach (var timeline in celebrationBranches)
        {
            timeline.Timeline.gameObject.SetActive(false);
        }

        FollowCamera.Instance.gameObject.SetActive(true);
        StadiumSetter.Instance.gameObject.SetActive(true);

        InitScore();
        UIManager.Instance.InGame.InitActionCard();

        TeamManager.Instance.InitPlayerStamina();

        UIManager.Instance.InGame.objBuffList.SetActive(false);

        if (isTurnTest)
            TurnPlayType = ETurnPlayType.OnlyHighlight;
        else
        {
            switch (GameInfo.Instance.gameOption)
            {
                case GameOption.HighLight:
                    TurnPlayType = ETurnPlayType.OnlyHighlight;
                    break;
                case GameOption.TextBroadCast:
                    break;
                case GameOption.SeeOnlyGoal:
                    TurnPlayType = ETurnPlayType.OnlyGoal;
                    break;
                case GameOption.InstantResult:
                    //goIndex = turns.Count - 2;
                    //turns[turns.Count - 1].isHighlight = true;
                    TurnPlayType = ETurnPlayType.Skip;
                    break;
                default:
                    break;
            }
        }

        UseLastMinute = false;

        if (LeagueChallenge.stage != 1 && LeagueChallenge.stage != 4)
        {
            BF.Http.Account.GetTicketToResult((err, result) =>
            {
                if (err > 0)
                {
#if UNITY_EDITOR
                    Debug.LogError("[BF.Http] GetTicketToResult Error : " + err);
#endif
                    return;
                }

                UIManager.Instance.ToResultTicketTimer();
            });
        }
        else
        {
            UIManager.Instance.CurrentTurn.UpdateLastMinuteTimerText("");
        }



        // Entry Transition
        if (!isTurnTest)
        {
            switch (GameInfo.Instance.gameType)
            {
                case GameType.Regular:
                case GameType.Playoff:
                    BF.Http.League.BeginGame(GameInfo.Instance.gameType, TeamManager.Instance.presetId, (err, result) =>
                    {
                        if (err > 0)
                        {
#if UNITY_EDITOR
                            Debug.LogError("[BF.Http] BeginGame Error : " + err);
#endif
                            GameInfo.LogEvent("InGame_HttpErr_BeginGame_Regular", LogEventType.Normal);
                        }
                        else
                        {
#if UNITY_EDITOR
                            Debug.Log("[BF.Http] BeginGame Success");
#endif
                        }
                    });
                    break;
                case GameType.Friendly:
                    BF.Http.FriendlyGame.BeginGame(TeamManager.Instance.friendlyNumber, (err, result) =>
                    {
                        if (err > 0)
                        {
#if UNITY_EDITOR
                            Debug.LogError("[BF.Http] BeginGame Error : " + err);
#endif
                            GameInfo.LogEvent("InGame_HttpErr_BeginGame_Friendly", LogEventType.Normal);
                        }
                        else
                        {
#if UNITY_EDITOR
                            Debug.Log("[BF.Http] BeginGame Success");
#endif
                            UIManager.Instance.topBanner.DollarSetting();
                        }
                    });
                    break;
                case GameType.PrimeLeague:
                    BF.Http.Arena.BeginGame(TeamManager.Instance.presetId, (err, result) =>
                    {
                        if (err > 0)
                        {
#if UNITY_EDITOR
                            Debug.LogError("[BF.Http] BeginGame Arena Error : " + err);
#endif
                            GameInfo.LogEvent("InGame_HttpErr_BeginGame_Arena", LogEventType.Normal);
                        }
                        else
                        {
#if UNITY_EDITOR
                            Debug.Log("[BF.Http] BeginGame Arena Success");
#endif
                        }
                    });
                    break;
                case GameType.P2League:
                    BF.Http.P2League.BeginGame(TeamManager.Instance.presetId, (err, data) =>
                    {
                        if (err > 0)
                        {
#if UNITY_EDITOR
                            Debug.LogError("[BF.Http] BeginGame Error : " + err);
#endif
                            GameInfo.LogEvent("InGame_HttpErr_BeginGame_P2League", LogEventType.Normal);
                        }
                        else
                        {
#if UNITY_EDITOR
                            Debug.Log("[BF.Http] BeginGame Success");
#endif

                        }
                    });
                    break;
                case GameType.LeagueChallenge:
                    BF.Http.LeagueChallenge.BeginGame(TeamManager.Instance.leagueChallengeStageId, TeamManager.Instance.presetId, (err, data) =>
                    {
                        if (err > 0)
                        {
#if UNITY_EDITOR
                            Debug.LogError("[BF.Http] BeginGame Error : " + err);
#endif
                            GameInfo.LogEvent("InGame_HttpErr_BeginGame_LeagueChallenge", LogEventType.Normal);
                        }
                        else
                        {
#if UNITY_EDITOR
                            Debug.Log("[BF.Http] BeginGame Success");
#endif

                        }
                    });
                    break;
                case GameType.GuildFriendly:
                    break;
                case GameType.GuildBossFight:
                    BF.Http.GuildWar.LeaderMatchStart(TeamManager.Instance.presetId, (err, result) =>
                    {
                        if (err > 0)
                        {
#if UNITY_EDITOR
                            Debug.LogError("[BF.Http] BeginGame Error : " + err);
#endif
                        }
                        else
                        {
#if UNITY_EDITOR
                            Debug.Log("[BF.Http] BeginGame Success");
#endif
                        }

                    });
                    break;
                case GameType.GuildFreeMatch:
                    BF.Http.GuildWar.FreeMatchStart(TeamManager.Instance.presetId, (err, result) =>
                        {
                            if (err > 0)
                            {
#if UNITY_EDITOR
                                Debug.LogError("[BF.Http] BeginGame Error : " + err);
#endif
                            }
                            else
                            {
#if UNITY_EDITOR
                                Debug.Log("[BF.Http] BeginGame Success");
#endif
                            }
                        });
                    break;
            }



            SetChainTimeLists();
            isShowName = true;
            homeNameUI.gameObject.SetActive(false);
            awayNameUI.gameObject.SetActive(false);
            turnTargetUI.gameObject.SetActive(false);
            turnAwayTargetUI.gameObject.SetActive(false);
            UIManager.Instance.ShowAndHideInjuryTimeUI(false);
            UIManager.Instance.CurrentTurn.InitProgress();
            UIManager.Instance.CurrentTurn.InitButtons();

            FollowCamera.Instance.gameObject.SetActive(false);
            var branch = EntryBranch;

            yield return new WaitForEndOfFrame();

            InitBranch(branch);

            float entryDuration = branch.GetMaxDuration();

            var branchPlayers = branch.GetComponentsInChildren<Player>();

            for (int j = 0; j < players.Length; j++)
            {
                players[j].HeadLookFactor = 0f;
                players[j].ResetTrigger();
                players[j].ResetPlayerAnimator();
                players[j].animator.applyRootMotion = true;
                players[j].isDummy = false;
                var playerName = players[j].name;
                var matchingBranchPlayer = branchPlayers.FirstOrDefault(bp => bp.name == playerName);

                if (matchingBranchPlayer != null)
                {
                    if (!players[j].isDummy)
                    {
                        players[j].transform.DOKill();

                        players[j].transform.position = matchingBranchPlayer.transform.position;
                        players[j].transform.rotation = matchingBranchPlayer.transform.rotation;
                        players[j].actionList = new List<PlayerAction>();

                        foreach (var action in matchingBranchPlayer.actionList)
                        {
                            players[j].actionList.Add(action.DeepCopy());
                        }
                        players[j].InitActions();
                    }
                }
            }

            EntryTimeline.gameObject.SetActive(true);
            EntryTimeline.Play();
            GameSoundController.Instance.PlayEntryIntro();

            dcUtil.DelayCallbackUnscaledTime(0.3f, () =>
            {
                GameSoundController.Instance.PlayStartWhistle();
            });
            //float endTime = (float)EntryTimeline.duration - 2.0f;

            float endTime = Time.time + entryDuration;

            while (Time.time < endTime && !SkipEntry)
            {
                yield return new WaitForSeconds(0.05f);
            }
            SkipEntry = false;
            FollowCamera.Instance.gameObject.SetActive(true);

            UIManager.Instance.InGame.SkipEntryObject.SetActive(false);

            turnTargetUI.gameObject.SetActive(true);
            turnAwayTargetUI.gameObject.SetActive(true);

            homeNameUI.gameObject.SetActive(true);
            awayNameUI.gameObject.SetActive(true);

            EntryTimeline.Stop();
            EntryTimeline.gameObject.SetActive(false);

            for (int i = 0; i < players.Length; i++)
            {
                players[i].actionList.Clear();
                players[i].CancelActions();
                players[i].ResetPlayerAnimator();
                players[i].HeadLookFactor = 1.0f;
                players[i].animator.applyRootMotion = false;

            }
            isShowName = true;
            isShowKickOff = false;
        }

        //UIManager.Instance.CurrentTurn.gameObject.SetActive(true);
        //UIManager.Instance.MyTurn.gameObject.SetActive(true);

        isFirstHalf = true;

        for (int i = 0; i < turns.Count; i++)
        {
            #region 스탯 반영
            if (turns[i].GetChainType() != CHAINTYPE.Skill)
            {
                TeamManager.Instance.IncreaseUserPlayerStamina(isFirstHalf);
                TeamManager.Instance.IncreaseOpponentPlayerStamina(isFirstHalf);
            }

            #endregion

            isShowName = true;
            bool isFirst = true;
            bool isTurnSuccess = false;
            Turn turn = turns[i];
            branchIndex = 0;

            foreach (var tween in uiTweens)
            {
                tween.Kill();
            }

            uiTweens.Clear();


            if (isFirstHalf && turnIndex >= ChainSimulator.Instance.halfIndex && !isTurnTest)
            {
                isFirstHalf = !isFirstHalf;
                isShowKickOff = false;

                TeamManager.Instance.RecoveryPlayerStamina();

                //isAway = turn.isAway;

#if UNITY_EDITOR
                Debug.Log("후반전");
#endif
            }

            #region KickOff
            if (!isShowKickOff && !isTurnTest)
            {
                isShowKickOff = true;
                UIManager.Instance.SetKickOffTransition(isFirstHalf ? false : true);

                UIManager.Instance.ShowAndHideKickOffTransition(true);
                GameSoundController.Instance.SkipEntryIntroAndPlayKickOff(isFirstHalf);

                GameObject followTarget = new GameObject();

                FormationType type = TeamManager.Instance.UserFormation;

                //UIManager.Instance.ShowAndHideTransition(true, true);
                //Player.DelayCallback(1f, () => UIManager.Instance.ShowAndHideTransition(true, false));
                UIManager.Instance.SetCheckTime(false);
                UIManager.Instance.SetTime(isFirstHalf ? 0 : 45, 0);
                UIManager.Instance.ShowAndHideInjuryTimeUI(false);
                {
                    float defaultMaxZ = FollowCamera.Instance.maxZ;
                    var kickOffBranch = GameInfo.ChainProperty.GetFormationPreset(type);
                    //var kickOffBranch = kickOffBranches[rndKickOffIndex];
                    InitBranch(kickOffBranch, isFirstHalf ? false : true);

                    // 목소리 중계 페이지 추가한 부분입니다. -> delaycallBack부분은 시간을 맞추기 위해 사용.
                    if (GameInfo.Instance.gameOption == GameOption.TextBroadCast)
                    {
                        dcUtil.DelayCallbackUnscaledTime(0.8f, () =>
                        {
                            UIManager.Instance.ShowAndHideHighlightTransition();
                        });
                    }

                    List<Transform> restoredTarget = new List<Transform>();
                    Vector3 restoredOffset = FollowCamera.Instance.offset;
                    if (FollowCamera.Instance.targets.Count == 0)
                    {
                        FollowCamera.Instance.targets.Add(followTarget.transform);
                    }
                    else
                    {
                        restoredTarget.AddRange(FollowCamera.Instance.targets);
                        FollowCamera.Instance.targets.Clear();
                        FollowCamera.Instance.targets.Add(followTarget.transform);
                    }

                    FollowCamera.Instance.padding = kickOffBranch.BranchCameraPadding;
                    FollowCamera.Instance.shootPadding = kickOffBranch.BranchCameraShootPadding;
                    FollowCamera.Instance.offset = GameInfo.ChainProperty.FormationPresetCameraOffset;
                    FollowCamera.Instance.isShoot = false;
                    FollowCamera.Instance.maxZ = 50f;
                    FollowCamera.Instance.ZoomCameraImmediately();

                    kickOffBranch.DOKill();
                    float duration = GameInfo.ChainProperty.FormationPresetDuration;

                    Vector3 targetPos = Vector3.zero;

                    var branchPlayers = kickOffBranch.GetComponentsInChildren<Player>();
                    var branchHomePlayers = kickOffBranch.homeObject.GetComponentsInChildren<Player>();
                    var branchAwayPlayers = kickOffBranch.awayObject.GetComponentsInChildren<Player>();
                    {

                        Player branchTempTargetPlayer = null;
                        Player branchTempDeffensePlayer = null;

                        for (int j = 0; j < players.Length; j++)
                        {
                            players[j].ResetPlayerAnimator();
                            var playerName = players[j].name;
                            //var playerpos = players[j].branchPos;
                            var matchingBranchPlayer = branchPlayers.FirstOrDefault(bp =>
                            bp.name == playerName);

                            //var matchingBranchPlayer = 
                            //    isFirstHalf 
                            //    ? branchHomePlayers.FirstOrDefault(bp => bp.branchPos == playerpos)
                            //    : branchAwayPlayers.FirstOrDefault(bp => bp.branchPos == playerpos);

                            if (matchingBranchPlayer != null)
                            {
                                players[j].isDummy = matchingBranchPlayer.isDummy;

                                if (!players[j].isDummy)
                                {
                                    players[j].transform.DOKill();

                                    players[j].transform.position = matchingBranchPlayer.transform.position;
                                    players[j].transform.rotation = matchingBranchPlayer.transform.rotation;
                                    players[j].actionList.Clear();
                                    players[j].actionList = new List<PlayerAction>();

                                    //foreach (var action in matchingBranchPlayer.actionList)
                                    //{
                                    //    players[j].actionList.Add(action.DeepCopy());
                                    //}
                                    players[j].InitActions();
                                }

                                if (matchingBranchPlayer == kickOffBranch.targetPlayer)
                                {
                                    //players[j].SetActionList();
                                    //duration = players[j].actionList[players[j].actionList.Count - 1].totalDuration;
                                    followTarget.transform.position = matchingBranchPlayer.transform.position;
                                }

                                if (matchingBranchPlayer == kickOffBranch.conditionTargetPlayer)
                                {

                                }
                            }
                        }

                        targetPos = Vector3.zero;

                        GameSoundController.Instance.PlayStartWhistle();

                        #region EffectPrewarm
                        fxSuccess.gameObject.SetActive(true);
                        fxSuccess.transform.SetParent(EffectPrewarmObject);
                        fxSuccess.transform.localPosition = Vector3.zero;
                        fxSuccess.transform.localEulerAngles = new Vector3(-90, 0, 0);
                        fxSuccess.GetComponent<ParticleSystem>().Play();

                        fxSkillActive.gameObject.SetActive(true);
                        fxSkillActive.transform.SetParent(EffectPrewarmObject);
                        fxSkillActive.transform.localPosition = Vector3.zero;
                        fxSkillActive.GetComponent<ParticleSystem>().Play();

                        fxSkillIdle.gameObject.SetActive(true);
                        fxSkillIdle.transform.SetParent(EffectPrewarmObject);
                        fxSkillIdle.transform.localPosition = Vector3.zero;
                        fxSkillIdle.GetComponent<ParticleSystem>().Play();

                        fxTurnover.gameObject.SetActive(true);
                        fxTurnover.transform.SetParent(EffectPrewarmObject);
                        fxTurnover.transform.localPosition = Vector3.zero;
                        fxTurnover.GetComponent<ParticleSystem>().Play();
                        #endregion

                        var CameraMoveSeq = DOTween.Sequence();

                        CameraMoveSeq.AppendInterval(2f);

                        CameraMoveSeq.Append(followTarget.transform.DOMove(targetPos, duration).SetEase(Ease.Linear));
                        FollowCamera.Instance.MoveCameraImmediately();

                        yield return new WaitForSeconds(duration + 2f);
                        if (isFirstHalf)
                        {
                            if (!IsAutoActionCard)
                            {
                                if (!isTurnTest)
                                    UIManager.Instance.InGame.ShowActionCard();
                                while (UIManager.Instance.InGame.ActionCard.IsShowActionCard)
                                {
                                    yield return null;
                                }
                            }
                            else
                            {
                                TeamManager.Instance.SetRandomActionCard(isFirstHalf);
                            }
                        }

                        turn = turns[turnIndex];

                        branchTempTargetPlayer?.DOKill();
                        branchTempDeffensePlayer?.DOKill();
                        FollowCamera.Instance.maxZ = 20;

                        #region EffectPrewarm
                        fxSuccess.transform.SetParent(transform);
                        fxSkillActive.transform.SetParent(transform);
                        fxSkillIdle.transform.SetParent(transform);
                        fxTurnover.transform.SetParent(transform);

                        fxSuccess.gameObject.SetActive(false);
                        fxSkillActive.gameObject.SetActive(false);
                        fxSkillIdle.gameObject.SetActive(false);
                        fxTurnover.gameObject.SetActive(false);
                        #endregion

                        FollowCamera.Instance.padding = 5f;

                        kickOffBranch.homeObject.localRotation = Quaternion.identity;
                        kickOffBranch.awayObject.localRotation = Quaternion.identity;
                        kickOffBranch.Transforms.localRotation = Quaternion.identity;

                        FollowCamera.Instance.targets.Clear();

                        Destroy(followTarget);

                        if (restoredTarget.Count != 0)
                        {
                            FollowCamera.Instance.targets.AddRange(restoredTarget);
                        }
                        else
                        {
                            FollowCamera.Instance.targets.Add(Ball.Instance.transform);
                        }

                        FollowCamera.Instance.offset = restoredOffset;
                    }
                }
                Player.DelayCallback(0.5f, () =>
                {
                    UIManager.Instance.ShowAndHideKickOffTransition(false);
                });

                for (int j = 0; j < turns.Count; j++)
                {
                    if (!turns[j].isHighlight)
                        continue;

#if UNITY_EDITOR
                    Debug.Log($"[ResimulationTest] TurnManager First Highlight Is {j}");
#endif
                    break;
                }
            }
            #endregion

            if (!isTurnTest)
            {
                foreach (var instance in ChainSimulator.Instance.homeShiftInstances)
                {
                    if (instance.index < turnIndex && !instance.isPlayChange)
                    {
                        instance.outPlayerStat = instance.outPlayer.stat;

                        instance.outPlayer.stat = instance.inPlayer.stat;
                        instance.outPlayer.stamina = instance.inPlayer.stamina;
                        instance.outPlayer.skillActiveIndex = instance.inPlayer.skillActiveIndex;
                        instance.outPlayer.skillCount = instance.inPlayer.skillCount;
                        instance.outPlayer.skillSimulateCount = instance.inPlayer.skillSimulateCount;

                        bool isGK = instance.outPlayer.branchPos == PlayerPositionInBranch.GK;


#if UNITY_EDITOR
                        Debug.Log("[HomeSubs] InPlayer : " + instance.inPlayer.stat.ID + " OutPlayer : " + instance.outPlayerStat.ID);
#endif

                        instance.outPlayer.InitCharacter(instance.outPlayer.stat.ID, isGK, true);
                        instance.outPlayer.playerInfo.SetUniforms(!TeamManager.Instance.isHomeStadium, TeamManager.Instance.useThirdKit, true); ;
                        instance.inPlayer.stat = instance.outPlayerStat;
                        instance.isPlayChange = true;
                    }
                }

                foreach (var instance in ChainSimulator.Instance.awayShiftInstances)
                {
                    if (instance.index < turnIndex && !instance.isPlayChange)
                    {

                        instance.outPlayerStat = instance.outPlayer.stat;

                        instance.outPlayer.stat = instance.inPlayer.stat;
                        instance.outPlayer.stamina = instance.inPlayer.stamina;
                        instance.outPlayer.skillActiveIndex = instance.inPlayer.skillActiveIndex;
                        instance.outPlayer.skillCount = instance.inPlayer.skillCount;
                        instance.outPlayer.skillSimulateCount = instance.inPlayer.skillSimulateCount;

                        bool isGK = instance.outPlayer.branchPos == PlayerPositionInBranch.GK;


#if UNITY_EDITOR
                        Debug.Log("[AwaySubs] InPlayer : " + instance.inPlayer.stat.ID + " OutPlayer : " + instance.outPlayerStat.ID);
#endif

                        instance.outPlayer.InitCharacter(instance.outPlayer.stat.ID, isGK, true);
                        instance.outPlayer.playerInfo.SetUniforms(TeamManager.Instance.isHomeStadium, TeamManager.Instance.useThirdKit, false);
                        instance.inPlayer.stat = instance.outPlayerStat;
                        instance.isPlayChange = true;
                    }
                }

            }

            switch (TurnPlayType)
            {
                case ETurnPlayType.None:
                    break;
                case ETurnPlayType.Skip:
                    if (turnIndex < ChainSimulator.Instance.halfIndex)
                    {
                        i = ChainSimulator.Instance.halfIndex - 1;
                        turnIndex = ChainSimulator.Instance.halfIndex;

                        //homeScore = GetScoreInIndex(i, false);
                        //awayScore = GetScoreInIndex(i, true);
                        //UIManager.Instance.SetScore(homeScore, awayScore);

                        yield return PlaySkip(0, ChainSimulator.Instance.halfIndex);

                        continue;
                    }
                    else
                    {
                        i = turns.Count - 1;
                        turnIndex = turns.Count;

                        //homeScore = GetScoreInIndex(i, false);
                        //awayScore = GetScoreInIndex(i, true);
                        //UIManager.Instance.SetScore(homeScore, awayScore);

                        yield return PlaySkip(ChainSimulator.Instance.halfIndex, turns.Count);

                        continue;
                    }
                case ETurnPlayType.OnlyGoal:
                    if (turnIndex < ChainSimulator.Instance.halfIndex)
                    {
                        int tempHomeScore = GetScoreInIndex(ChainSimulator.Instance.halfIndex);
                        int tempAwayScore = GetScoreInIndex(ChainSimulator.Instance.halfIndex, true);
                        if (tempHomeScore == tempAwayScore && tempHomeScore == 0)
                        {
                            i = ChainSimulator.Instance.halfIndex - 1;
                            turnIndex = ChainSimulator.Instance.halfIndex;
                            yield return PlaySkip(0, ChainSimulator.Instance.halfIndex, true);

                            continue;
                        }
                        else
                        {
                            if (turns[i].successIndex != turns[i].branches.Length && i != awayFailOnlyGoalIndex && i != homeFailOnlyGoalIndex)
                            {
                                turnIndex++;
                                continue;
                            }
                        }
                    }
                    else
                    {
                        int tempHomeScore = GetScoreInIndex(turns.Count - 1) - GetScoreInIndex(ChainSimulator.Instance.halfIndex);
                        int tempAwayScore = GetScoreInIndex(turns.Count - 1, true) - GetScoreInIndex(ChainSimulator.Instance.halfIndex, true);
                        if (tempHomeScore == tempAwayScore && tempHomeScore == 0)
                        {
                            i = turns.Count - 1;
                            turnIndex = turns.Count;
                            yield return PlaySkip(ChainSimulator.Instance.halfIndex, turns.Count, true);

                            continue;
                        }
                        else
                        {
                            if (turns[i].successIndex != turns[i].branches.Length && i != awayFailOnlyGoalIndex && i != homeFailOnlyGoalIndex)
                            {
                                turnIndex++;
                                continue;
                            }
                        }
                    }
                    break;
                case ETurnPlayType.OnlyHighlight:
                    if (IsSkip)
                    {
                        yield return PlaySkip(turnIndex, turns.Count);

                        i = turns.Count - 1;
                        turnIndex = turns.Count;

                        continue;
                    }
                    else
                    {
                        if (!turns[i].isHighlight)
                        {
                            turnIndex++;
                            continue;
                        }
                    }

                    break;

                case ETurnPlayType.OnlySetPiece:
                    if (!turns[i].GetChainType().IsSetPiece())
                    {
                        turnIndex++;
                        continue;
                    }
                    break;
                case ETurnPlayType.OnlySkill:
                    if (turns[i].GetChainType() != CHAINTYPE.Skill)
                    {
                        turnIndex++;
                        continue;
                    }
                    break;
                case ETurnPlayType.HighlightWithText:
                    break;
                default:
                    break;
            }


#if UNITY_EDITOR
            Debug.Log($"[ResimulationTest] TurnManager StartGame At {turnIndex}");
#endif

            UIManager.Instance.ShowAndHideInjuryTimeUI(false);
            var voiceData = ChainVoiceData.Get(turn.turnID);

            turnTarget = null;
            turnAwayTarget = null;

            swapPlayerLists.Clear();

            currentIndex = turnIndex;
            if (i == homeFailOnlyGoalIndex)
            {
                isShowHomeFailInOnlyGoal = true;
            }
            if (i == awayFailOnlyGoalIndex)
            {
                isShowAwayFailInOnlyGoal = true;
            }

            isAway = isFirstHalf ? turn.isAway : !turn.isAway;

            UIManager.Instance.CurrentTurn.SetCurrentTurnAway(turn.isAway);
            if (turn.GetChainType() != CHAINTYPE.Skill && TurnPlayType != ETurnPlayType.OnlyGoal)
            {
                UIManager.Instance.MyTurn.SetMyTurnText(dcJsonTable.getLocalData("Pattern_Lang", turn.turnID.ToString()));
                UIManager.Instance.MyTurn.Show(turn.isAway);
            }

            UIManager.Instance.CurrentTurn.IngameBtns.SetActiveGameObjects(!isTurnTest);
            UIManager.Instance.CurrentTurn.SetManagerInstructionPageActive(!isTurnTest);
            if (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1 && !PlayerPrefs.HasKey("TUTOSAVE_02"))
            {
                isShowTutorial = true;
                Player.DelayCallback(2.0f, () => UIManager.Instance.tutorialController.InGameStartFF());
            }

            if (turn.GetChainType() == CHAINTYPE.Skill)
            {
                GameSoundController.Instance.PlayCrowdExciting();
            }
            if (!isTurnTest)
            {
                UIManager.Instance.SetTime(chainTimeLists[turnIndex], UnityEngine.Random.Range(0, 15));
            }
            uiTweens.Add(Player.DelayCallback(1.5f, () => UIManager.Instance.MyTurn.Hide()));


            if (!isTurnTest && turn.GetChainType() != CHAINTYPE.Skill)
            {
                bool anyShift = false;
                UIManager.Instance.MyTurn.ShiftObject.ClearShiftInstances();
                if (!turn.isAway)
                {

                    foreach (var instance in ChainSimulator.Instance.homeShiftInstances)
                    {
                        if (instance.index < turnIndex && !instance.isUIChange)
                        {
                            anyShift = true;

                            int tempIndex = instance.index;
                            if (tempIndex > ChainSimulator.Instance.halfIndex)
                            {
                                tempIndex = tempIndex - 5;
                                tempIndex -= GetSkillPatternCount(tempIndex);

                            }

                            UIManager.Instance.MyTurn.ShiftObject.AddShiftInstance(
                                instance.inPlayerStat.ID, instance.outPlayerStat.ID,
                                instance.inPlayer.formationPos, instance.outPlayer.formationPos, tempIndex, !turn.isAway);

                            instance.isUIChange = true;
                        }
                    }
                }

                else
                {
                    foreach (var instance in ChainSimulator.Instance.awayShiftInstances)
                    {
                        if (instance.index < turnIndex && !instance.isUIChange)
                        {
                            anyShift = true;

                            int tempIndex = instance.index;
                            if (tempIndex > ChainSimulator.Instance.halfIndex)
                            {
                                tempIndex = tempIndex - 5;
                                tempIndex -= GetSkillPatternCount(tempIndex);

                            }

                            UIManager.Instance.MyTurn.ShiftObject.AddShiftInstance(
                                instance.inPlayerStat.ID, instance.outPlayerStat.ID,
                                instance.inPlayer.formationPos, instance.outPlayer.formationPos, tempIndex, !turn.isAway);

                            instance.isUIChange = true;
                        }
                    }
                }

                if (anyShift)
                {
                    UIManager.Instance.MyTurn.ShiftObject.SetDataToUI();
                    UIManager.Instance.MyTurn.ShowShiftUI();
                }
                else
                {
                    UIManager.Instance.MyTurn.HideShiftUI();
                }
            }

            skillActivePlayer = null;

            if (FollowCamera.Instance.targets.Count == 0)
            {
                FollowCamera.Instance.targets.Add(Ball.Instance.transform);
            }

            bool isNotSetProgress = true;

            foreach (var branch in turn.branches)
            {
                if (TurnPlayType == ETurnPlayType.OnlyGoal && turn.GetChainType() != CHAINTYPE.Skill)
                {
                    if (turn.branches.Length > 1)
                    {
                        if ((branch != turn.branches[turn.branches.Length - 2] && branch != turn.branches[turn.branches.Length - 1]))
                        {
                            branchIndex++;
                            continue;
                        }
                    }
                }

                branchTime = 0;
                //BranchBehaviour branch = Instantiate(tempBranch);

                float padding = FollowCamera.Instance.padding;
                DOTween.To(() => padding, x => padding = x, branch.BranchCameraPadding, 1f).OnUpdate(() =>
                {
                    FollowCamera.Instance.padding = padding;
                });

                FollowCamera.Instance.shootPadding = branch.BranchCameraShootPadding;
                FollowCamera.Instance.offset = GameInfo.ChainProperty.defaultPreset.cameraOffset;

                Player branchTargetPlayer = null;
                Player branchConditionDefPlayer = null;
                Player branchConditionAttPlayer = null;

                bool isConditionSuccess = true;

                int tempIdx = -1;

                for (int k = 0; k < turn.branches.Length; k++)
                {
                    if (turn.branches[k] == branch)
                    {
                        tempIdx = k;
                    }
                }
                isConditionSuccess = tempIdx < turn.successIndex;

                var branchPlayers = branch.GetComponentsInChildren<Player>();

                if (!isTurnTest)
                {
                    UIManager.Instance.CurrentTurn.SetSuccessPercentage(
                    ChainSimulator.Instance.GetSuccessRate(turnIndex, branchIndex));
                }
                else
                {
                    UIManager.Instance.CurrentTurn.SetSuccessPercentage(100f);
                }

                if (branch == turn.branches[turn.branches.Length - 1])
                {
                    if (isConditionSuccess)
                    {
                        if (turn.isAway)
                        {
                            awayScore++;
                        }
                        else
                        {
                            homeScore++;
                        }

                        UIManager.Instance.CurrentTurn.SetResult(true, true);
                    }
                    else
                    {
                        UIManager.Instance.CurrentTurn.SetResult(false, false);
                    }
                }
                else if (branch == turn.branches[turn.branches.Length - 2])
                {
                    GameSoundController.Instance.PlayCrowdExciting();
                    UIManager.Instance.CurrentTurn.SetResult(isConditionSuccess, false, branch.SuccessType);
                }
                else
                {
                    UIManager.Instance.CurrentTurn.SetResult(isConditionSuccess, false, branch.SuccessType);
                }


                currentBranch = branch;
                branch.DOKill();
                float duration = branch.GetMaxDuration(isConditionSuccess);

                InitBranch(branch, isFirstHalf ? turn.isAway : !turn.isAway, branchIndex);

                if (branchIndex == 0)
                {
                    if (FollowCamera.Instance.targets.Count == 0)
                    {
                        FollowCamera.Instance.targets.Add(Ball.Instance.transform);
                    }
                    float tempPadding = FollowCamera.Instance.padding;

                    Vector3 defaultSkillCamPos = skillCamera.transform.position;

                    homeNameUI.gameObject.SetActive(false);
                    awayNameUI.gameObject.SetActive(false);
                    UIManager.Instance.SetCheckTime(false);
                    if (!isTurnTest)
                        UIManager.Instance.ShowBuffUI();

                    // Skill

                    if (turn.GetChainType() == CHAINTYPE.Skill)
                    {
                        FollowCamera.Instance.padding = branch.BranchCameraPadding;
                    }
                    else
                    {
                        FollowCamera.Instance.padding = tempPadding;
                    }

                    homeNameUI.gameObject.SetActive(true);
                    awayNameUI.gameObject.SetActive(!isTurnTest);
                    UIManager.Instance.CurrentTurn.HideBuffUI();
                    UIManager.Instance.SetCheckTime(true);
                }

                if (turnIndex >= 45
                        && turnIndex < ChainSimulator.Instance.halfIndex)
                {
                    UIManager.Instance.SetTime(45, 0);
                    UIManager.Instance.SetCheckTime(false);
                    UIManager.Instance.SetInjuryTime(5);

                    UIManager.Instance.ShowAndHideInjuryTimeUI(true);
                }
                if (turnIndex >= ChainSimulator.Instance.halfIndex + 45
                    && turnIndex < turns.Count)
                {
                    UIManager.Instance.SetTime(90, 0);
                    UIManager.Instance.SetCheckTime(false);
                    UIManager.Instance.SetInjuryTime(5);
                    UIManager.Instance.ShowAndHideInjuryTimeUI(true);
                }


                //if (voiceData == null)
                //    Debug.LogWarning("VoiceData is null");
                if (voiceData != null)
                {
                    uiTweens.Add(Player.DelayCallback(branch.UIFloatingTime, () =>
                    {
                        int castId = 0;
                        if (branchIndex == turn.branches.Length - 1)
                        {
                            castId = voiceData.CAST_SHOOT;
                        }
                        else
                        {
                            castId = voiceData.Casts[branchIndex];
                        }

                        GameSoundController.Instance.PlayCasterCall(castId);
                    }));

                    uiTweens.Add(Player.DelayCallback(branch.UIFloatingTime + 1.5f, () =>
                    {
                        if (!IsOnGame)
                            return;

                        int commentId = 0;

                        if (branchIndex == turn.branches.Length - 1)
                        {
                            commentId = voiceData.COMMENT_SHOOT;
                        }
                        else
                        {
                            commentId = voiceData.Comments[branchIndex];
                        }

                        GameSoundController.Instance.PlayCommentCall(commentId);
                    }));

                }
                uiTweens.Add(Player.DelayCallback(branch.UIFloatingTime, () =>
                {
                    if (!IsOnGame)
                        return;
                    if (turn.GetChainType() == CHAINTYPE.Skill)
                    {
                        UIManager.Instance.CurrentTurn.txtFormationPatternName.gameObject.SetActive(false);
                        if (branchIndex == 0)
                        {
                            UIManager.Instance.CurrentTurn.ShowAndHideCurrentTurn(true);
                            UIManager.Instance.CurrentTurn.ShowBackground(false);

                            // UIManager.Instance.CurrentTurn.SetSuccessPercentage(
                            // (int)(ChainSimulator.Instance.GetSuccessRate(turnIndex, branchIndex) * 100));

                            UIManager.Instance.BuffUI.SetSkillPercentage(
                            ChainSimulator.Instance.GetSuccessRate(turnIndex, branchIndex) * 100f);

                            UIManager.Instance.CurrentTurn.HomeTurnParent.gameObject.SetActive(false);
                            UIManager.Instance.CurrentTurn.AwayTurnParent.gameObject.SetActive(false);
                            UIManager.Instance.CurrentTurn.GoalProgressObject.gameObject.SetActive(false);

                            float padding = FollowCamera.Instance.padding;
                            float defaultPadding = padding;

                            DOTween.To(() => padding, x => padding = x, defaultPadding - 1, 0.5f).SetLoops(2, LoopType.Yoyo).OnUpdate(() =>
                            {
                                FollowCamera.Instance.padding = padding;
                            });

                            //EffectPooler.Instance.PlayEffect(skillActivePlayer.transform, 2.0f);

                            ActivePlayerEffect(fxSkillActive, branchConditionAttPlayer);
                            ActivePlayerEffect(fxSkillIdle, branchConditionAttPlayer);

                            GameSoundController.Instance.PlaySuccess();

                            PlayerHUD.SetParent(branchConditionAttPlayer.transform);
                            PlayerHUD.ShowHUD(HUDType.Skill);

                            var skill = SkillActiveData.Get(branchConditionAttPlayer.stat.S_SKILL);

                            UIManager.Instance.BuffUI.ShowSkillBranchUI(
                                branchConditionAttPlayer.stat,
                                branchConditionAttPlayer.stat.PlayerLocalizeName, turn.isAway);
                        }
                        else
                        {
                            //UIManager.Instance.CurrentTurn.SetProgress(branchIndex, isFirstHalf ? turn.isAway : !turn.isAway);
                            //UIManager.Instance.CurrentTurn.Show();
                            UIManager.Instance.BuffUI.SetSkillPercentage(
                            ChainSimulator.Instance.GetSuccessRate(turnIndex, branchIndex));

                            UIManager.Instance.BuffUI.ShowAfterSkillBranchUI(
                                dcJsonTable.getLocalData("ChainName_Lang",
                                    ChainNameData.Get(turn.turnID).CHAIN_STEP_5.ToString()),
                            turn.isAway);
                        }
                    }
                    else
                    {
                        if (branchIndex == 0 || TurnPlayType == ETurnPlayType.OnlyGoal)
                        {
                            UIManager.Instance.CurrentTurn.ShowAndHideCurrentTurn(true);
                            UIManager.Instance.CurrentTurn.ShowBackground();
                            if (isNotSetProgress)
                            {
                                UIManager.Instance.CurrentTurn.SetProgress(branchIndex, turn.branches.Length, turn.isAway);
                                isNotSetProgress = false;
                            }
                            if (turn.GetChainType() == CHAINTYPE.Formation)
                            {
                                BF.Data.DeckAttackPattern pattern = null;
                                if (turn.isAway)
                                {
                                    pattern = GameInfo.Instance.OppInfo.deck.attackpattern.Find(x => x.id == turn.turnID);
                                }
                                else
                                {
                                    var temp = BF.Data.AttackPatternList.Get(turn.turnID);
                                    pattern = new BF.Data.DeckAttackPattern();
                                    pattern.id = temp.id;
                                    pattern.level = temp.level;
                                }

                                if (pattern == null)
                                {
                                    //Debug.LogError($"{(isAway ? "Home" : "Away")} {Chain.ID} Pattern LevelData is null");
                                    pattern = new BF.Data.DeckAttackPattern();
                                    pattern.level = 1;
                                }

                                UIManager.Instance.CurrentTurn.SetFormationPattern(dcJsonTable.getLocalData("Pattern_Lang", turn.turnID.ToString()), pattern.level);
                            }
                            else if (turn.GetChainType() == CHAINTYPE.Normal)
                            {
                                UIManager.Instance.CurrentTurn.SetNormalPattern(dcJsonTable.getLocalData("Pattern_Lang", turn.turnID.ToString()));
                            }

                            UIManager.Instance.CurrentTurn.SetChainTypeProgress(turn.GetChainType());
                        }

#if UNITY_EDITOR
                        Debug.Log("BranchIndex : " + branchIndex);
#endif
                        UIManager.Instance.CurrentTurn.Show();
                    }

                }));

                float floatingTime = isConditionSuccess ? branch.UIResultFloatingTime : branch.UIResultFailedTime;

                if (!isConditionSuccess && branch.UIResultFailedTime == -1)
                {
                    floatingTime = branch.UIResultFloatingTime;
                }

                if (voiceData != null)
                {
                    uiTweens.Add(Player.DelayCallback(floatingTime, () =>
                    {
                        if (!IsOnGame) return;
                        if (branchIndex == turn.branches.Length - 1 && isConditionSuccess)
                        {
                            GameSoundController.Instance.PlayCasterCall(voiceData.Cast_Goals[turn.ShootingIndex]);
                        }
                        else if (branchIndex == turn.branches.Length - 1 && !isConditionSuccess)
                        {
                            if (voiceData.Cast_Goal_Fails[turn.ShootingIndex] != 0)
                            {
                                GameSoundController.Instance.PlayCasterCall(voiceData.Cast_Goal_Fails[turn.ShootingIndex]);
                            }
                            else
                            {
                                GameSoundController.Instance.PlayCasterCall(voiceData.Comment_Goal_Fails[turn.ShootingIndex]);
                            }
                        }
                    }));
                }

                uiTweens.Add(Player.DelayCallback(floatingTime, () =>
                {
                    if (!IsOnGame)
                        return;
                    if (turn.GetChainType() != CHAINTYPE.Skill)
                    {
                        if (isConditionSuccess)
                        {
                            if (GetCurrencyFromBody)
                            {
                                Vector2 from = Camera.main.WorldToScreenPoint(branchTargetPlayer.transform.position + Vector3.up * CurrencyFromBodyFactor);
                                UIManager.Instance.AnimationGetGold(from, 5, null, true);
                            }
                        }

                        if (branchIndex == turn.branches.Length - 1 && isConditionSuccess)
                        {
                            GameSoundController.Instance.StopLoopEffect();
                            GameSoundController.Instance.PlayCrowdCheer();
                            GameSoundController.Instance.PlayGoal();
                        }
                        else if (branchIndex == turn.branches.Length - 1 && !isConditionSuccess)
                        {
                            GameSoundController.Instance.PlayCrowdDisappoint();

                        }
                        if (!isConditionSuccess)
                        {
                            GameSoundController.Instance.StopLoopEffect();
                        }
                        //UIManager.Instance.CurrentTurn.EndCurrentProgress();
                        UIManager.Instance.CurrentTurn.Hide();
                    }
                    else
                    {
                        if (branchIndex == turn.branches.Length - 1 && isConditionSuccess)
                        {
                            GameSoundController.Instance.StopLoopEffect();
                            GameSoundController.Instance.PlayCrowdCheer();
                            GameSoundController.Instance.PlayGoal();
                        }
                        else if (branchIndex == turn.branches.Length - 1 && !isConditionSuccess)
                        {
                            GameSoundController.Instance.PlayCrowdDisappoint();
                        }
                        if (!isConditionSuccess)
                        {
                            GameSoundController.Instance.StopLoopEffect();
                        }

                        UIManager.Instance.CurrentTurn.ShowResult();
                    }

                }));


                uiTweens.Add(Player.DelayCallback(floatingTime, () =>
                {
                    if (!IsOnGame)
                        return;
                    if (turn.GetChainType() != CHAINTYPE.Skill)
                    {
                        if (isConditionSuccess)
                        {
                            if (fxSuccess != null)
                            {
                                fxSuccess.gameObject.SetActive(true);

                                //Camera.main.WorldToScreenPoint(PlayerHUD.SuccessStar.position);
                                //Vector2 from = RectTransformUtility.WorldToScreenPoint(Camera.main, branchTempTargetPlayer.transform.position + Vector3.up * 4.5f);
                                //Debug.Log("From Pos : " + from.ToString());
                                if (branch != turn.branches[turn.branches.Length - 1])
                                {
                                    if (goIndex == -1)
                                    {
                                        UIManager.Instance.CurrentTurn.ShowProgress(turn.isAway);
                                        //UIManager.Instance.AnimationGetStar(PlayerHUD.SuccessStar, 1, () =>
                                        //{
                                        //    UIManager.Instance.CurrentTurn.ShowProgress(turn.isAway);
                                        //});
                                    }
                                }

                                fxSuccess.GetComponent<ParticleSystem>().Play();
                                GameSoundController.Instance.PlayBranchSuccess(branchIndex);
                            }
                        }
                        else if (!isConditionSuccess)
                        {
                            //fxTurnover.gameObject.SetActive(true);
                            //fxTurnover.transform.SetParent(branchTargetPlayer.transform);
                            PlayerHUD.SetParent(branchTargetPlayer.transform);
                            PlayerHUD.ShowHUD(HUDType.Turnover);
                            //fxTurnover.transform.localPosition = Vector3.up;
                            //fxTurnover.GetComponent<ParticleSystem>().Play();
                            UIManager.Instance.CurrentTurn.RemoveProgress(turn.isAway);
                            GameSoundController.Instance.PlayTurnover();
                        }
                    }
                    else
                    {
                        if (isConditionSuccess)
                        {
                            if (skillActivePlayer != branchTargetPlayer)
                            {
                                fxSuccess.gameObject.SetActive(true);
                                fxSuccess.transform.SetParent(branchTargetPlayer.transform);
                                fxSuccess.transform.localPosition = Vector3.zero;
                                fxSuccess.transform.localEulerAngles = new Vector3(-90, 0, 0);
                                fxSuccess.GetComponent<ParticleSystem>().Play();
                            }
                            GameSoundController.Instance.PlayBranchSuccess(branchIndex);
                        }
                        else
                        {
                            fxSkillIdle.SetActive(false);
                            fxSkillActive.SetActive(false);

                            //fxTurnover.gameObject.SetActive(true);
                            //fxTurnover.transform.SetParent(branchTargetPlayer.transform);
                            //fxTurnover.transform.localPosition = Vector3.up;
                            //fxTurnover.GetComponent<ParticleSystem>().Play();
                            GameSoundController.Instance.PlayTurnover();
                        }
                    }
                }));

                uiTweens.Add(Player.DelayCallback(floatingTime - 0.5f, () =>
                {
                    if (!IsOnGame)
                        return;
                    UIManager.Instance.BuffUI.HideSkillBranchUI();
                    UIManager.Instance.BuffUI.HideAfterSkillBranchUI();
                }));

                uiTweens.Add(Player.DelayCallback(floatingTime + FollowCamera.Instance.endShootDuration, () =>
                {
                    if (!IsOnGame)
                        return;
                    if (turn.branches[turn.branches.Length - 1] == currentBranch)
                    {

#if UNITY_EDITOR
                        Debug.Log($"{branchIndex} Branch Clear Target At EndShootDuration" +
                            $"\nTurnID : {turn.turnID}" +
                            $"\nTurn branches.Length : {turn.branches.Length}");
#endif

                        FollowCamera.Instance.targets.Clear();
                    }
                }));


                uiTweens.Add(Player.DelayCallback(floatingTime + 1f, () =>
                {
                    if (!IsOnGame)
                        return;
                    if (turn.GetChainType() == CHAINTYPE.Skill)
                    {
                        //UIManager.Instance.BuffUI.HideSkillBranchUI();
                        //UIManager.Instance.BuffUI.HideAfterSkillBranchUI();
                        UIManager.Instance.CurrentTurn.HideResult();
                    }

                }));


                bool isSetPlayTargetPlayerNotMatch = false;
                PlayerPositionInBranch setPlayerTargetPlayerPos = PlayerPositionInBranch.None;
                PlayerPositionInBranch setPlayerRestorePlayerPos = PlayerPositionInBranch.None;

                if (turn.GetChainType() == CHAINTYPE.CornerKick
                        || turn.GetChainType() == CHAINTYPE.PenaltyKick
                        || turn.GetChainType() == CHAINTYPE.FreeKick)
                {
                    var setPlayData = SetPlayData.Get(turn.turnID);
                    if (setPlayData == null)
                    {

#if UNITY_EDITOR
                        Debug.LogError($"SetPlayData is null\nTurnID : {turn.turnID}");
#endif
                        continue;
                    }

                    var targetPos = turn.branches[0].conditionSubTargetPlayer != null ? turn.branches[0].conditionSubTargetPlayer.branchPos : turn.branches[0].conditionTargetPlayer.branchPos;

                    switch (turn.GetChainType())
                    {
                        case CHAINTYPE.CornerKick:
                            if (setPlayData.DIR_TYPE == 2)         // 오른쪽
                            {
                                if ((int)targetPos !=
                                    (turn.isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightCorner :
                                    TeamManager.Instance.HomeSetPiecePlayerList.rightCorner))
                                {
                                    setPlayerRestorePlayerPos = targetPos;
                                    setPlayerTargetPlayerPos = turn.isAway
                                        ? (PlayerPositionInBranch)TeamManager.Instance.AwaySetPiecePlayerList.rightCorner
                                        : (PlayerPositionInBranch)TeamManager.Instance.HomeSetPiecePlayerList.rightCorner;
                                    isSetPlayTargetPlayerNotMatch = true;
                                }
                            }
                            else if (setPlayData.DIR_TYPE == 1)     // 왼쪽
                            {
                                if ((int)targetPos !=
                                    (turn.isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftCorner :
                                    TeamManager.Instance.HomeSetPiecePlayerList.leftCorner))
                                {
                                    setPlayerRestorePlayerPos = targetPos;
                                    setPlayerTargetPlayerPos = turn.isAway
                                        ? (PlayerPositionInBranch)TeamManager.Instance.AwaySetPiecePlayerList.leftCorner
                                        : (PlayerPositionInBranch)TeamManager.Instance.HomeSetPiecePlayerList.leftCorner;
                                    isSetPlayTargetPlayerNotMatch = true;
                                }
                            }
                            break;
                        case CHAINTYPE.FreeKick:
                            if (setPlayData.DIR_TYPE == 2)          // 오른쪽
                            {
                                if ((int)targetPos !=
                                    (turn.isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightFreeKick
                                    : TeamManager.Instance.HomeSetPiecePlayerList.rightFreeKick))
                                {
                                    setPlayerRestorePlayerPos = targetPos;
                                    setPlayerTargetPlayerPos = turn.isAway ?
                                        (PlayerPositionInBranch)TeamManager.Instance.AwaySetPiecePlayerList.rightFreeKick :
                                        (PlayerPositionInBranch)TeamManager.Instance.HomeSetPiecePlayerList.rightFreeKick;
                                    isSetPlayTargetPlayerNotMatch = true;
                                }
                            }
                            else if (setPlayData.DIR_TYPE == 1)     // 왼쪽
                            {
                                if ((int)targetPos !=
                                    (turn.isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftFreeKick
                                    : TeamManager.Instance.HomeSetPiecePlayerList.leftFreeKick))
                                {
                                    setPlayerRestorePlayerPos = targetPos;
                                    setPlayerTargetPlayerPos = turn.isAway ?
                                        (PlayerPositionInBranch)TeamManager.Instance.AwaySetPiecePlayerList.leftFreeKick :
                                        (PlayerPositionInBranch)TeamManager.Instance.HomeSetPiecePlayerList.leftFreeKick;
                                    isSetPlayTargetPlayerNotMatch = true;
                                }
                            }
                            break;
                        case CHAINTYPE.PenaltyKick:
                            if (turn.isAway)
                            {
                                if ((int)targetPos !=
                                    TeamManager.Instance.AwaySetPiecePlayerList.penalty[0])
                                {
                                    setPlayerRestorePlayerPos = targetPos;
                                    setPlayerTargetPlayerPos = (PlayerPositionInBranch)TeamManager.Instance.AwaySetPiecePlayerList.penalty[0];
                                    isSetPlayTargetPlayerNotMatch = true;
                                }
                            }
                            else
                            {
                                if ((int)targetPos !=
                                    TeamManager.Instance.HomeSetPiecePlayerList.penalty[0])
                                {
                                    setPlayerRestorePlayerPos = targetPos;
                                    setPlayerTargetPlayerPos = (PlayerPositionInBranch)TeamManager.Instance.HomeSetPiecePlayerList.penalty[0];
                                    isSetPlayTargetPlayerNotMatch = true;
                                }
                            }
                            break;
                        default:
                            break;
                    }
                }

                foreach (var player in TeamManager.Instance.UserPlayers)
                {
                    var targetPos = player.branchPos;
                    if (!turn.isAway && isSetPlayTargetPlayerNotMatch)
                    {
                        if (setPlayerTargetPlayerPos == targetPos)
                        {
                            targetPos = setPlayerRestorePlayerPos;
                        }
                        else if (setPlayerRestorePlayerPos == targetPos)
                        {
                            targetPos = setPlayerTargetPlayerPos;
                        }
                    }

                    var matchingBranchPlayer =
                        turn.isAway ?
                        branch.AwayPlayers.FirstOrDefault(x => x.branchPos == targetPos) :
                        branch.HomePlayers.FirstOrDefault(x => x.branchPos == targetPos);
                    if (matchingBranchPlayer == null)
                    {
#if UNITY_EDITOR
                        Debug.LogError($"Matching Branch Player is null\n" +
                            $"Current Turn Id : {turn.turnID}\n" +
                            $"IsHome : {!turn.isAway}\n" +
                            $"targetPos : {targetPos}");
#endif
                    }

                    player.isDummy = matchingBranchPlayer.isDummy;
                    player.CancelActions();

                    player.ShotTrailType = 1;
                    player.PassTrailType = 1;
                    player.HeaderTrailType = 1;
                    player.CrossTrailType = 1;

                    if (isFirst)
                    {
                        player.transform.rotation = matchingBranchPlayer.transform.rotation;
                    }

                    if (!matchingBranchPlayer.isDummy)
                    {
                        player.transform.position = matchingBranchPlayer.transform.position.ResetY();
                        player.actionList.Clear();
                        player.animator.applyRootMotion = false;
                        player.ResetPlayerAnimator();
                        if (isConditionSuccess)
                            player.actionList.AddRange(matchingBranchPlayer.actionList);
                        else
                            player.actionList.AddRange(matchingBranchPlayer.failedActionList);

                        if (matchingBranchPlayer == branch.targetPlayer)
                        {
                            branchTargetPlayer = player;
                            player.SetActionList();
                            duration = player.actionList[player.actionList.Count - 1].totalDuration;
                        }

                        if (matchingBranchPlayer == branch.conditionTargetPlayer)
                        {
                            UIManager.Instance.CurrentTurn.SetCTPlayerName(true, player.GetPlayerName());
                            branchConditionAttPlayer = player;

                            if (!isTurnTest || (isTurnTest && UIManager.Instance.IsSimulateGame))
                            {
                                #region 스탯 표현

                                var statPlayer = PlayerList.Get(player.stat.ID);
                                {
                                    var chainData = ChainData.Get(turn.turnID);
                                    bool isShooting = branchIndex == chainData.CHAIN_NUM - 1;
                                    var chainInfos = ChainData.GetSimulateInfos(turn.turnID, isShooting ? turn.ShootingIndex : branchIndex, isShooting);
                                    int statIndex1 = chainInfos.attacker1Stat1;
                                    int statIndex2 = chainInfos.attacker1Stat2;

                                    if (chainData.IsSetPiece())
                                    {
                                        var infos = SetPlayData.GetSimulateInfos(turn.turnID);
                                        statIndex1 = infos.attacker1Stat1;
                                        statIndex2 = infos.attacker1Stat2;
                                    }

                                    // 슛 파워
                                    if (statIndex1 == 2 || statIndex2 == 2)
                                    {
                                        var action = player.actionList.FirstOrDefault(a => a.action == CB2PlayerActionType.shoot);
                                        if (action != null) ///&& statPlayer.Stat(2) >= 80)
                                        {
                                            if (statPlayer.Stat(2) >= 80)
                                            {
                                                bool is80 = statPlayer.Stat(2) < 90;

                                                if (is80) player.ShotTrailType = 3;
                                                else player.ShotTrailType = 4;

                                                // Player.DelayCallback(action.totalDuration - 0.15f, () =>
                                                // {
                                                //     Ball.Instance.ShowTrail(!is80, action.duration);
                                                // });
                                            }
                                        }
                                    }

                                    // 헤딩 스탯
                                    if (statIndex1 == 3 || statIndex2 == 3)
                                    {
                                        var action = player.actionList.FirstOrDefault(a => a.action == CB2PlayerActionType.jumpHeader);
                                        if (action != null && statPlayer.Stat(3) >= 80)
                                        {
                                            bool is80 = statPlayer.Stat(3) < 90;

                                            if (is80) player.HeaderTrailType = 3;
                                            else player.HeaderTrailType = 4;

                                            Player.DelayCallback(action.totalDuration - 0.35f, () =>
                                            {
                                                EffectPooler.Instance.PlayEffect(
                                                    is80 ? "fx_Heading1" : "fx_Heading2",
                                                    player.headerAnchor.transform, 1.0f);

                                                //Ball.Instance.ShowTrail(!is80, action.duration);
                                            });
                                        }
                                    }

                                    // 스피드 스탯
                                    if (statIndex1 == 4 || statIndex2 == 4)
                                    {
                                        if (statPlayer.Stat(4) >= 80)
                                        {
                                            EffectPooler.Instance.PlayEffect(
                                                statPlayer.Stat(4) >= 90 ? "fx_Speed_Stat_2" : "fx_Speed_Stat_1",
                                                player.transform, player.actionList[player.actionList.Count - 1].totalDuration);
                                        }
                                    }

                                    // 패스 스탯
                                    if (statIndex1 == 6 || statIndex2 == 6)
                                    {
                                        var action = player.actionList.FirstOrDefault(a =>
                                        a.action == CB2PlayerActionType.shortPass ||
                                        a.action == CB2PlayerActionType.headerPass ||
                                        a.action == CB2PlayerActionType.longPass ||
                                        a.action == CB2PlayerActionType.throughPass);
                                        if (action != null && statPlayer.Stat(6) >= 80)
                                        {
                                            bool is80 = statPlayer.Stat(6) < 90;

                                            if (is80) player.PassTrailType = 3;
                                            else player.PassTrailType = 4;

                                            // Player.DelayCallback(action.totalDuration - 0.15f, () =>
                                            // {
                                            //     Ball.Instance.ShowTrail(!is80, action.duration);
                                            // });
                                        }
                                    }

                                    // 크로스 스탯
                                    if (statIndex1 == 7 || statIndex2 == 7)
                                    {
                                        var action = player.actionList.FirstOrDefault(a =>
                                        a.action == CB2PlayerActionType.cross ||
                                        a.action == CB2PlayerActionType.headerCross ||
                                        a.action == CB2PlayerActionType.longPass
                                        );
                                        if (action != null && statPlayer.Stat(7) >= 80)
                                        {
                                            bool is80 = statPlayer.Stat(7) < 90;
                                            if (is80) player.CrossTrailType = 3;
                                            else player.CrossTrailType = 4;
                                            // Player.DelayCallback(action.totalDuration - 0.15f, () =>
                                            // {
                                            //     Ball.Instance.ShowTrail(!is80, action.duration);
                                            // });
                                        }
                                    }

                                    // 슈팅 스탯
                                    if (statIndex1 == 1 || statIndex2 == 1)
                                    {
                                        var action = player.actionList.FirstOrDefault(a =>
                                        a.action == CB2PlayerActionType.shoot
                                        );

                                        if (action != null)
                                        {
                                            float HUDduration = action.totalDuration - 1.5f;
                                            PlayerHUD.SetParent(player.transform);
                                            if (statPlayer.Stat((int)StatType.GoalGetter) >= 90)
                                            {
                                                Player.DelayCallback(HUDduration, () => PlayerHUD.ShowStatIcon(StatType.GoalGetter));
                                            }
                                            else if (statPlayer.Stat((int)StatType.GoalGetter) >= 80)
                                            {
                                                Player.DelayCallback(HUDduration, () => PlayerHUD.ShowStatIcon(StatType.GoalGetter, true));
                                            }
                                        }
                                    }

                                    if (statIndex1 == (int)StatType.GK || statIndex2 == (int)StatType.GK)
                                    {
                                        var action = player.actionList.FirstOrDefault(a => a.action.IsSave());
                                        if (action != null)
                                        {
                                            float HUDduration = action.totalDuration - 1.5f;
                                            PlayerHUD.SetParent(player.transform);
                                            if (statPlayer.Stat((int)StatType.GK) >= 90)
                                            {
                                                Player.DelayCallback(HUDduration, () => PlayerHUD.ShowStatIcon(StatType.GK));
                                            }
                                            else if (statPlayer.Stat((int)StatType.GK) >= 80)
                                            {
                                                Player.DelayCallback(HUDduration, () => PlayerHUD.ShowStatIcon(StatType.GK, true));
                                            }
                                        }
                                    }

                                    if (statIndex1 == (int)StatType.Defense || statIndex2 == (int)StatType.Defense)
                                    {
                                        var action = player.actionList.FirstOrDefault(a => a.action.IsTackle());
                                        if (action != null)
                                        {
                                            float HUDduration = action.totalDuration - 1.5f;
                                            PlayerHUD.SetParent(player.transform);
                                            if (statPlayer.Stat((int)StatType.Defense) >= 90)
                                            {
                                                Player.DelayCallback(HUDduration, () => PlayerHUD.ShowStatIcon(StatType.Defense));
                                            }
                                            else if (statPlayer.Stat((int)StatType.Defense) >= 80)
                                            {
                                                Player.DelayCallback(HUDduration, () => PlayerHUD.ShowStatIcon(StatType.Defense, true));
                                            }
                                        }
                                    }
                                }

                                #endregion
                            }
                        }

                        else if (matchingBranchPlayer == branch.conditionDeffensePlayer)
                        {
                            UIManager.Instance.CurrentTurn.SetCTPlayerName(false, player.GetPlayerName());
                            branchConditionDefPlayer = player;
                        }

                        // 유저 공격시
                        if (!turn.isAway && branchIndex == turn.branches.Length - 1)
                        {
                            // 성공
                            if (isConditionSuccess)
                            {
                                if (!player.actionList.Exists(x => x.action.IsAfterShotRun()))
                                {
                                    if (player.actionList.Count != 0)
                                    {
                                        if (player.actionList.Last().totalDuration < branch.UIResultFloatingTime)
                                        {
                                            PlayerAction tempAction = new PlayerAction();
                                            tempAction.action = CB2PlayerActionType.stand;
                                            tempAction.duration = branch.UIResultFloatingTime - player.actionList.Last().totalDuration;
                                            player.actionList.Add(tempAction);
                                        }
                                    }
                                    else
                                    {
                                        PlayerAction tempAction = new PlayerAction();
                                        tempAction.action = CB2PlayerActionType.stand;
                                        tempAction.duration = branch.UIResultFloatingTime;
                                        player.actionList.Add(tempAction);
                                    }
                                    player.actionList.Add(PlayerAction.GetHappyAction());
                                    player.SetActionList();
                                }
                            }
                            // 실패
                            else
                            {
                                if (matchingBranchPlayer != branch.conditionTargetPlayer)
                                {
                                    if (player.actionList.Count != 0)
                                    {
                                        if (player.actionList.Last().totalDuration < branch.UIResultFloatingTime)
                                        {
                                            PlayerAction tempAction = new PlayerAction();
                                            tempAction.action = CB2PlayerActionType.stand;
                                            tempAction.duration = branch.UIResultFloatingTime - player.actionList.Last().totalDuration;
                                            player.actionList.Add(tempAction);
                                        }
                                    }
                                    else
                                    {
                                        PlayerAction tempAction = new PlayerAction();
                                        tempAction.action = CB2PlayerActionType.stand;
                                        tempAction.duration = branch.UIResultFloatingTime;
                                        player.actionList.Add(tempAction);
                                    }
                                }

                                player.actionList.Add(PlayerAction.GetSadAction());
                                player.SetActionList();
                            }
                        }
                        // 상대 공격 시
                        else if (turn.isAway && branchIndex == turn.branches.Length - 1)
                        {
                            // 수비 실패
                            if (isConditionSuccess)
                            {
                                if (player.actionList.Count != 0)
                                {
                                    if (player.actionList.Last().totalDuration < branch.UIResultFloatingTime)
                                    {
                                        PlayerAction tempAction = new PlayerAction();
                                        tempAction.action = CB2PlayerActionType.stand;
                                        tempAction.duration = branch.UIResultFloatingTime - player.actionList.Last().totalDuration;
                                        player.actionList.Add(tempAction);
                                    }
                                }
                                else
                                {
                                    PlayerAction tempAction = new PlayerAction();
                                    tempAction.action = CB2PlayerActionType.stand;
                                    tempAction.duration = branch.UIResultFloatingTime;
                                    player.actionList.Add(tempAction);
                                }

                                if (targetPos == PlayerPositionInBranch.GK)
                                {
                                    player.actionList.Add(PlayerAction.GetKeeperSadAction());
                                }
                                else
                                {
                                    player.actionList.Add(PlayerAction.GetSadAction());
                                }

                                player.SetActionList();
                            }
                            // 수비 성공
                            else
                            {
                                if (player.actionList.Count != 0)
                                {
                                    if (player.actionList.Last().totalDuration < branch.UIResultFloatingTime)
                                    {
                                        PlayerAction tempAction = new PlayerAction();
                                        tempAction.action = CB2PlayerActionType.stand;
                                        tempAction.duration = branch.UIResultFloatingTime - player.actionList.Last().totalDuration;
                                        player.actionList.Add(tempAction);
                                    }
                                }
                                else
                                {
                                    PlayerAction tempAction = new PlayerAction();
                                    tempAction.action = CB2PlayerActionType.stand;
                                    tempAction.duration = branch.UIResultFloatingTime;
                                    player.actionList.Add(tempAction);
                                }

                                if (targetPos == PlayerPositionInBranch.GK)
                                {
                                    player.actionList.Add(PlayerAction.GetKeeperHappyAction());
                                }
                                else
                                {
                                    player.actionList.Add(PlayerAction.GetHappyAction());
                                }

                                player.SetActionList();
                            }
                        }

                        player.InitActions();
                    }
                    else
                    {
                        if (isFirst)
                            player.transform.position = matchingBranchPlayer.transform.position.ResetY();

                        if (matchingBranchPlayer.DummyTarget == null)
                        {
                            player.DummyTarget = Ball.Instance.transform;
                        }
                        else
                        {
                            player.DummyTarget =
                                TeamManager.Instance.GetPlayer(matchingBranchPlayer.DummyTarget.GetComponent<Player>().branchPos, false).transform;

                        }

                        player.ResetTrigger();
                        player.animator.SetTrigger("stand");
                    }
                }

                foreach (var player in TeamManager.Instance.OpponentPlayers)
                {
                    var targetPos = player.branchPos;
                    if (turn.isAway && isSetPlayTargetPlayerNotMatch)
                    {
                        if (setPlayerTargetPlayerPos == targetPos)
                        {
                            targetPos = setPlayerRestorePlayerPos;
                        }
                        else if (setPlayerRestorePlayerPos == targetPos)
                        {
                            targetPos = setPlayerTargetPlayerPos;
                        }
                    }

                    var matchingBranchPlayer =
                        turn.isAway ?
                        branch.HomePlayers.FirstOrDefault(x => x.branchPos == targetPos) :
                        branch.AwayPlayers.FirstOrDefault(x => x.branchPos == targetPos);
                    if (matchingBranchPlayer == null)
                    {
#if UNITY_EDITOR
                        Debug.LogError($"Matching Branch Player is null\n" +
                            $"Current Turn Id : {turn.turnID}\n" +
                            $"IsHome : {!turn.isAway}\n" +
                            $"targetPos : {targetPos}");
#endif
                    }

                    player.ShotTrailType = 1;
                    player.PassTrailType = 1;
                    player.HeaderTrailType = 1;
                    player.CrossTrailType = 1;

                    player.isDummy = matchingBranchPlayer.isDummy;
                    player.CancelActions();

                    if (isFirst)
                        player.transform.rotation = matchingBranchPlayer.transform.rotation;

                    if (!matchingBranchPlayer.isDummy)
                    {
                        player.actionList.Clear();
                        player.ResetPlayerAnimator();
                        player.transform.position = matchingBranchPlayer.transform.position.ResetY();
                        player.animator.applyRootMotion = false;
                        if (isConditionSuccess)
                            player.actionList.AddRange(matchingBranchPlayer.actionList);
                        else
                            player.actionList.AddRange(matchingBranchPlayer.failedActionList);

                        if (matchingBranchPlayer == branch.targetPlayer)
                        {
                            branchTargetPlayer = player;
                            player.SetActionList();
                            duration = player.actionList[player.actionList.Count - 1].totalDuration;
                        }

                        if (matchingBranchPlayer == branch.conditionTargetPlayer)
                        {
                            UIManager.Instance.CurrentTurn.SetCTPlayerName(true, player.GetPlayerName());
                            branchConditionAttPlayer = player;
                        }

                        else if (matchingBranchPlayer == branch.conditionDeffensePlayer)
                        {
                            UIManager.Instance.CurrentTurn.SetCTPlayerName(false, player.GetPlayerName());
                            branchConditionDefPlayer = player;
                        }


                        // 공격시
                        if (turn.isAway && branchIndex == turn.branches.Length - 1)
                        {
                            // 성공
                            if (isConditionSuccess)
                            {
                                if (!player.actionList.Exists(x => x.action.IsAfterShotRun()))
                                {
                                    if (player.actionList.Count != 0)
                                    {
                                        if (player.actionList.Last().totalDuration < branch.UIResultFloatingTime)
                                        {
                                            PlayerAction tempAction = new PlayerAction();
                                            tempAction.action = CB2PlayerActionType.stand;
                                            tempAction.duration = branch.UIResultFloatingTime - player.actionList.Last().totalDuration;
                                            player.actionList.Add(tempAction);
                                        }
                                    }
                                    else
                                    {
                                        PlayerAction tempAction = new PlayerAction();
                                        tempAction.action = CB2PlayerActionType.stand;
                                        tempAction.duration = branch.UIResultFloatingTime;
                                        player.actionList.Add(tempAction);
                                    }
                                    player.actionList.Add(PlayerAction.GetHappyAction());
                                    player.SetActionList();
                                }
                            }
                            // 실패
                            else
                            {
                                if (matchingBranchPlayer != branch.conditionTargetPlayer)
                                {
                                    if (player.actionList.Count != 0)
                                    {
                                        if (player.actionList.Last().totalDuration < branch.UIResultFloatingTime)
                                        {
                                            PlayerAction tempAction = new PlayerAction();
                                            tempAction.action = CB2PlayerActionType.stand;
                                            tempAction.duration = branch.UIResultFloatingTime - player.actionList.Last().totalDuration;
                                            player.actionList.Add(tempAction);
                                        }
                                    }
                                    else
                                    {
                                        PlayerAction tempAction = new PlayerAction();
                                        tempAction.action = CB2PlayerActionType.stand;
                                        tempAction.duration = branch.UIResultFloatingTime;
                                        player.actionList.Add(tempAction);
                                    }
                                }

                                player.actionList.Add(PlayerAction.GetSadAction());
                                player.SetActionList();
                            }
                        }
                        // 수비시
                        else if (!turn.isAway && branchIndex == turn.branches.Length - 1)
                        {
                            // 수비 실패
                            if (isConditionSuccess)
                            {
                                if (player.actionList.Count != 0)
                                {
                                    if (player.actionList.Last().totalDuration < branch.UIResultFloatingTime)
                                    {
                                        PlayerAction tempAction = new PlayerAction();
                                        tempAction.action = CB2PlayerActionType.stand;
                                        tempAction.duration = branch.UIResultFloatingTime - player.actionList.Last().totalDuration;
                                        player.actionList.Add(tempAction);
                                    }
                                }
                                else
                                {
                                    PlayerAction tempAction = new PlayerAction();
                                    tempAction.action = CB2PlayerActionType.stand;
                                    tempAction.duration = branch.UIResultFloatingTime;
                                    player.actionList.Add(tempAction);
                                }

                                if (targetPos == PlayerPositionInBranch.GK)
                                {
                                    player.actionList.Add(PlayerAction.GetKeeperSadAction());
                                }
                                else
                                {
                                    player.actionList.Add(PlayerAction.GetSadAction());
                                }

                                player.SetActionList();
                            }
                            // 수비 성공
                            else
                            {
                                if (player.actionList.Count != 0)
                                {
                                    if (player.actionList.Last().totalDuration < branch.UIResultFloatingTime)
                                    {
                                        PlayerAction tempAction = new PlayerAction();
                                        tempAction.action = CB2PlayerActionType.stand;
                                        tempAction.duration = branch.UIResultFloatingTime - player.actionList.Last().totalDuration;
                                        player.actionList.Add(tempAction);
                                    }
                                }
                                else
                                {
                                    PlayerAction tempAction = new PlayerAction();
                                    tempAction.action = CB2PlayerActionType.stand;
                                    tempAction.duration = branch.UIResultFloatingTime;
                                    player.actionList.Add(tempAction);
                                }

                                if (targetPos == PlayerPositionInBranch.GK)
                                {
                                    player.actionList.Add(PlayerAction.GetKeeperHappyAction());
                                }
                                else
                                {
                                    player.actionList.Add(PlayerAction.GetHappyAction());
                                }

                                player.SetActionList();
                            }
                        }

                        player.InitActions();
                    }
                    else
                    {
                        if (isFirst)
                            player.transform.position = matchingBranchPlayer.transform.position.ResetY();

                        if (matchingBranchPlayer.DummyTarget == null)
                        {
                            player.DummyTarget = Ball.Instance.transform;
                        }
                        else
                        {
                            player.DummyTarget =
                                TeamManager.Instance.GetPlayer(matchingBranchPlayer.DummyTarget.GetComponent<Player>().branchPos, true).transform;
                        }

                        player.ResetTrigger();
                        player.animator.SetTrigger("stand");
                    }
                }

                fxSuccess.transform.SetParent(branchTargetPlayer.transform);
                fxSuccess.transform.localPosition = Vector3.zero;
                fxSuccess.transform.localEulerAngles = new Vector3(-90, 0, 0);

                {
                    if (turn.GetChainType() == CHAINTYPE.Skill)
                    {
                        foreach (var player in turn.isAway ? TeamManager.Instance.OpponentPlayers : TeamManager.Instance.UserPlayers)
                        {
                            // 스킬 카운트 사용 변경
                            if (player.skillActiveIndex == turnIndex
                                    && player.skillCount > 0)
                            {

                                if (!player.IsSkillActive) continue;
                                SkillActiveData playerSkill = SkillActiveData.Get(player.stat.S_SKILL);

                                player.skillCount--;
                                if (branchIndex == turn.branches.Length - 1)
                                {
                                    player.ShotTrailType = 2;
                                    player.PassTrailType = 2;
                                    player.HeaderTrailType = 2;
                                    player.CrossTrailType = 2;
                                }
                                skillActivePlayer = player;

                                //skillCamera.SetActive(true);

                                //skillCamera.transform.position += players[j].transform.position;
                                UIManager.Instance.SetBuffUI(playerSkill);
                                //UIManager.Instance.CurrentTurn.ShowBuffUI();


                                //GameSoundController.Instance.PlaySuccess();
                                //yield return new WaitForSeconds(2.0f);

                                UIManager.Instance.CurrentTurn.HideBuffUI();
                                if (GameInfo.ChainProperty.IsContainSkillChain(branch))
                                {
                                    var preset = GameInfo.ChainProperty.GetSkillPreset(branch);

                                    for (int m = 0; m < player.actionList.Count; m++)
                                    {
                                        var action = player.actionList[m];
#if UNITY_EDITOR
                                        Debug.Log($"Action : {action.action}");
#endif
                                        if (action.action >= preset.skillActionType
                                            && action.action <= preset.skillActionType + 99)
                                        {
                                            if (m != 0)
                                            {
                                                var tempAction = player.actionList[m - 1];

                                                Player.DelayCallback(tempAction.totalDuration, () =>
                                                {
                                                    fxSkillIdle.SetActive(false);

                                                    //EffectPooler.Instance.PlayEffect(players[j].transform, 2.0f);

                                                });
                                            }
                                            break;
                                        }
                                    }
                                }
                                break;
                                //skillCamera.SetActive(false);
                                //skillCamera.transform.position = defaultSkillCamPos;
                            }
                        }
                    }
                    else
                    {
                        if (branchIndex == 0 && !isTurnTest)
                        {
                            int index = 0;
                            foreach (var buff in TeamManager.Instance.HomeBuffs)
                            {
                                if (buff.StartIndex <= currentIndex && buff.StartIndex + buff.BuffDuration > currentIndex)
                                {
                                    Player.DelayCallback(index * 1f, () =>
                                    {
                                        UIManager.Instance.ShowBuffPanelUI(PlayerList.Get(buff.PlayerId).stat);
                                    });
                                    index++;
                                }

                            }
                        }
                    }
                }

                if (branchIndex == 0)
                {
                    if (skillActivePlayer != null && branchConditionAttPlayer != skillActivePlayer)
                    {
                        Debug.Log($"[SwapPlayer] BeforeSwap :\n" +
                            $"targetPlayer : {branchConditionAttPlayer.stat.PlayerLocalizeName}\n" +
                            $"skillPlayer : {skillActivePlayer.stat.PlayerLocalizeName}");

                        TeamManager.Instance.SwapPlayerStat(branchConditionAttPlayer, skillActivePlayer, turn.isAway);
                        swapPlayerLists.Add(new SwapPlayerLists(branchConditionAttPlayer, skillActivePlayer));

                        Debug.Log($"[SwapPlayer] AfterSwap :\n" +
                            $"targetPlayer : {branchConditionAttPlayer.stat.PlayerLocalizeName}\n" +
                            $"skillPlayer : {skillActivePlayer.stat.PlayerLocalizeName}");
                    }
                }

                int branchNameIdx = 0;

                if (branchIndex == turn.branches.Length - 1)
                {
                    if (turn.ShootingIndex == -1)
                        branchNameIdx = ChainNameData.Get(turn.turnID).ChainShootingSteps[0];
                    else
                        branchNameIdx = ChainNameData.Get(turn.turnID).ChainShootingSteps[turn.ShootingIndex];
                }
                else
                {
                    branchNameIdx = ChainNameData.Get(turn.turnID).ChainSteps[branchIndex];
                }

                UIManager.Instance.CurrentTurn.SetCTName(
                    (turn.GetChainType().IsSetPiece() ? "" : $"{(branchIndex + 1)}. ") +
                    dcJsonTable.getLocalData("ChainName_Lang", branchNameIdx.ToString(), $"턴 ({branchNameIdx})가 없음"),
                    turn.isAway);

                currentDuration = duration;

                float startTime = Time.time;

                yield return new WaitUntil(() => IsOnGameSkip || Time.time - startTime >= duration);
                if (IsOnGameSkip)
                {
                    IsOnGameSkip = false;
                    homeScore = GetScoreInIndex(turnIndex + 1, false);
                    awayScore = GetScoreInIndex(turnIndex + 1, true);
                    UIManager.Instance.SetScore(homeScore, awayScore);

                    // --- 초기화 순서 조정 및 Kill(false) 사용으로 onComplete 콜백 방지 ---

                    // 1. 브랜치 및 대상 플레이어 DOTween 즉시 중지 (onComplete 없이)
                    currentBranch?.DOKill(false); // 현재 브랜치 (null 체크 추가)
                    branchTargetPlayer?.DOKill(false);
                    branchConditionDefPlayer?.DOKill(false);
                    branchConditionAttPlayer?.DOKill(false);

                    // 3. 공 관련 DOTween 및 시퀀스 즉시 중지 (onComplete 없이)
                    Ball.Instance.CancelSequences(); // 내부적으로 Sequence.Kill() 사용
                    Ball.Instance.StopTrail();
                    Ball.Instance.ClearTween();      // 공의 물리적 상태 등 초기화
                    Ball.Instance.DOKill(false);     // 공 자체 DOTween 즉시 중지


                    // 2. 모든 플레이어 관련 DOTween 및 시퀀스 즉시 중지 (onComplete 없이)
                    foreach (var player in TeamManager.Instance.Players)
                    {
                        player.CancelPassSequence();    // 플레이어가 시작한 공 시퀀스 포함
                        player.CancelShootSeq();
                        player.CancelDribble();         // 드리블 관련도 확실히 중지
                        player.CancelGKDivingSeq();
                        player.CancelGKDivingMoveSeq();
                        player.CancelActions();         // Sequence.Kill()은 내부적으로 false를 기본으로 할 수 있음 (DOTween 버전에 따라 확인 필요)
                        player.DOKill(false);           // 플레이어 자체 DOTween 즉시 중지
                    }


                    // 4. 브랜치 상태 초기화
                    if (currentBranch != null) // null 체크 추가
                    {
                        currentBranch.homeObject.localRotation = Quaternion.identity;
                        currentBranch.awayObject.localRotation = Quaternion.identity;
                        currentBranch.Transforms.localRotation = Quaternion.identity;
                        currentBranch.transform.localRotation = Quaternion.identity; // 브랜치 자체 회전 초기화
                    }

                    // 5. 카메라 타겟 초기화
                    FollowCamera.Instance.targets.Clear();
                    FollowCamera.Instance.isShoot = false; // 슛 카메라 상태 리셋

                    // 6. UI 트윈 및 상태 초기화
                    foreach (var tween in uiTweens)
                    {
                        tween.Kill(false); // UI 트윈 즉시 중지 (onComplete 없이)
                    }
                    uiTweens.Clear(); // 리스트 비우기
                    UIManager.Instance.CurrentTurn.SetDefault();
                    UIManager.Instance.CurrentTurn.InitProgress();
                    UIManager.Instance.BuffUI.InitSkillBranchUI();

                    branchIndex = 0; // 브랜치 인덱스 리셋

                    break; // branch 루프 탈출
                }

                isFirst = false;

                if (!isConditionSuccess)
                {
                    {
                        branchTargetPlayer?.CancelActions();
                        branchConditionAttPlayer?.CancelActions();
                        branchConditionDefPlayer?.CancelActions();

                        branch.DOKill();

                        branch.homeObject.localRotation = Quaternion.identity;
                        branch.awayObject.localRotation = Quaternion.identity;
                        branch.Transforms.localRotation = Quaternion.identity;
#if UNITY_EDITOR
                        // 에디터에서 실행 중인 경우, 프리팹의 수정이 씬 저장 시 원본에 반영되지 않도록 처리
                        //PrefabUtility.RevertPrefabInstance (branch.gameObject,InteractionMode.AutomatedAction);
#endif
                        foreach (var player in players)
                        {
                            player.CancelPassSequence();
                        }

                        if (goIndex != -1)
                        {
                            i = goIndex;
                            turnIndex = goIndex;
                            branchIndex = 0;

                            GoLastMinute();

                            isTurnSuccess = false;
                            break;
                        }

                        break;
                    }

                }

                if (branch == turn.branches[turn.branches.Length - 1])
                {
                    if (isConditionSuccess)
                    {
                        isTurnSuccess = true;

                        UIManager.Instance.SetScore(homeScore, awayScore);
                        ScorePlayer = branchConditionAttPlayer;
                    }
                    //yield return new WaitForSeconds(1f);
                }
                branchTargetPlayer?.DOKill();
                branchConditionDefPlayer?.DOKill();
                branchConditionAttPlayer?.DOKill();

                branch.homeObject.localRotation = Quaternion.identity;
                branch.awayObject.localRotation = Quaternion.identity;
                branch.Transforms.localRotation = Quaternion.identity;

                branch.transform.localRotation = Quaternion.identity;
#if UNITY_EDITOR
                // 에디터에서 실행 중인 경우, 프리팹의 수정이 씬 저장 시 원본에 반영되지 않도록 처리
                //PrefabUtility.RevertPrefabInstance (branch.gameObject,InteractionMode.AutomatedAction);
#endif

                branchIndex++;

                if (IsSkip)
                    break;

                if (goIndex != -1)
                {
                    i = goIndex;
                    turnIndex = goIndex;
                    branchIndex = 0;

                    GoLastMinute();

                    isTurnSuccess = false;
                    break;
                }

            }
            timeScale = 1f;
            UIManager.Instance.CurrentTurn.ShowAndHideCurrentTurn(false);
            UIManager.Instance.HideBuffPanel();
            FollowCamera.Instance.isShoot = false;

            // Celebration
            if (!isTurnTest && isTurnSuccess)
            {
                PlayerHUD.HideHUD();

                UIManager.Instance.InGame.OnClickInGameView();

                var targetTimeline = ChainSimulator.Instance.matchResult.chainResultTimelines.Find(x => x.time == turnIndex
                && x.type == ChainResultTimeline.TimelineType.Goal);

                int assistPlayerID = targetTimeline.subTargetPlayerId;

                UIManager.Instance.CelebrationUI.AddInfo(turnIndex, ScorePlayer.stat.ID, assistPlayerID, !turn.isAway);

                IsOnCelebration = true;
                fxSkillActive.SetActive(false);
                fxSkillIdle.SetActive(false);

                UIManager.Instance.SetCheckTime(false);
                UIManager.Instance.ShowAndHideCelebrationUI(true);
                homeNameUI.gameObject.SetActive(false);
                awayNameUI.gameObject.SetActive(false);

                UIManager.Instance.CurrentTurn.IngameBtns.SetActiveGameObjects(false);
                UIManager.Instance.CurrentTurn.SetManagerInstructionPageActive(false);
                UIManager.Instance.InGame.objBuffList.SetActive(false);

                CelebrationBranch RandomCelebration = celebrationBranches[CelebrationIndex == -1 ? UnityEngine.Random.Range(0, celebrationBranches.Length) : CelebrationIndex];

                if (CelebrationIndex == -1)
                {
                    if (ScorePlayer.stat.GRADE >= 5)         // S등급일 경우
                    {
                        // 6번부터 14번까지 (S등급의 Celebration)
                        RandomCelebration = celebrationBranches[UnityEngine.Random.Range(6, celebrationBranches.Length)];
                    }
                    else
                    {
                        // 0번부터 5번까지 (S등급 미만의 Celebration)
                        RandomCelebration = celebrationBranches[UnityEngine.Random.Range(0, 6)];
                    }
                }
                else
                {
                    RandomCelebration = celebrationBranches[CelebrationIndex];
                }

                currentCelebrationDuration = (float)RandomCelebration.Timeline.duration;
                currentCelebrationBranch = RandomCelebration;
                FollowCamera.Instance.gameObject.SetActive(false);
                var branch = RandomCelebration.Branch;

                //InitBranch(branch, isAway);

                branch.homeObject.localRotation = Quaternion.identity;
                branch.awayObject.localRotation = Quaternion.identity;
                branch.Transforms.localRotation = Quaternion.identity;

#if UNITY_EDITOR
                // 에디터에서 실행 중인 경우, 프리팹의 수정이 씬 저장 시 원본에 반영되지 않도록 처리
                //PrefabUtility.RevertPrefabInstance (branch.gameObject,InteractionMode.AutomatedAction);
#endif

                var scorerPos = ScorePlayer.branchPos;
                var strikerPos = PlayerPositionInBranch.ST;

                var branchPlayers = branch.GetComponentsInChildren<Player>();

                bool isScorerIsNotStriker = scorerPos != strikerPos;

                for (int j = 0; j < players.Length; j++)
                {
                    bool isHomeTeamPlayer = TeamManager.Instance.UserPlayers.Contains(players[j]);

                    var playerPos = players[j].branchPos;

                    if (isScorerIsNotStriker && scorerPos == playerPos)
                    {
                        playerPos = PlayerPositionInBranch.ST;
                    }

                    else if (isScorerIsNotStriker && playerPos == PlayerPositionInBranch.ST)
                    {
                        playerPos = scorerPos;
                    }

                    players[j].ResetPlayerAnimator();
                    players[j].animator.applyRootMotion = true;
                    players[j].HeadLookFactor = 0f;
                    var playerName = players[j].name;
                    Player matchingBranchPlayer = null;

                    matchingBranchPlayer = turn.isAway == isHomeTeamPlayer
                        ? branch.AwayPlayers.FirstOrDefault(x => x.branchPos == playerPos)
                        : branch.HomePlayers.FirstOrDefault(x => x.branchPos == playerPos);

                    if (matchingBranchPlayer != null)
                    {
                        if (!players[j].isDummy)
                        {
                            players[j].CancelActions();

                            players[j].transform.position = matchingBranchPlayer.transform.position;
                            players[j].transform.rotation = matchingBranchPlayer.transform.rotation;
                            players[j].actionList.Clear();

                            foreach (var action in matchingBranchPlayer.actionList)
                            {
                                players[j].actionList.Add(action.DeepCopy());
                            }
                            players[j].InitActions();
                        }
                        else
                        {
                            players[j].isDummy = false;
                            players[j].transform.position = matchingBranchPlayer.transform.position;
                            players[j].transform.rotation = matchingBranchPlayer.transform.rotation;
                            players[j].CancelActions();
                            players[j].actionList.Clear();
                        }
                    }
                }

                turnTargetUI.gameObject.SetActive(false);
                turnAwayTargetUI.gameObject.SetActive(false);

                RandomCelebration.Timeline.gameObject.SetActive(true);
                RandomCelebration.Timeline.Play();
                if (voiceData != null)
                {
                    GameSoundController.Instance.PlayCommentCall(voiceData.Comment_Goals[turn.ShootingIndex]);
                }
                float endTime = (float)RandomCelebration.Timeline.duration - 0.6f;
                while (endTime > 0 && !SkipCelebration)
                {
                    yield return new WaitForSeconds(0.1f);
                    endTime -= 0.1f;
                }
                //yield return new WaitForSeconds((float)RandomCelebration.Timeline.duration - 0.6f);
                UIManager.Instance.ShowAndHideCelebrationUI(false);
                if (goIndex == -1)
                    UIManager.Instance.ShowAndHideTransition(false, true);

                SkipCelebration = false;
                yield return new WaitForSeconds(0.4f);

                RandomCelebration.Timeline.Stop();
                RandomCelebration.Timeline.gameObject.SetActive(false);
                FollowCamera.Instance.gameObject.SetActive(true);
                UIManager.Instance.CurrentTurn.IngameBtns.SetActiveGameObjects(true);
                UIManager.Instance.CurrentTurn.SetManagerInstructionPageActive(true);
                UIManager.Instance.InGame.objBuffList.SetActive(false);
                turnTargetUI.gameObject.SetActive(true);
                turnAwayTargetUI.gameObject.SetActive(true);

                for (int j = 0; j < players.Length; j++)
                {
                    players[j].ResetPlayerAnimator();
                    players[j].animator.applyRootMotion = false;
                    players[j].HeadLookFactor = 1.0f;
                }

                RandomCelebration.Branch.homeObject.localRotation = Quaternion.identity;
                RandomCelebration.Branch.awayObject.localRotation = Quaternion.identity;
                RandomCelebration.Branch.Transforms.localRotation = Quaternion.identity;
#if UNITY_EDITOR
                // 에디터에서 실행 중인 경우, 프리팹의 수정이 씬 저장 시 원본에 반영되지 않도록 처리
                //PrefabUtility.RevertPrefabInstance (branch.gameObject,InteractionMode.AutomatedAction);
#endif

                homeNameUI.gameObject.SetActive(true);
                awayNameUI.gameObject.SetActive(true);

                UIManager.Instance.SetCheckTime(true);

                if (FollowCamera.Instance.targets.Count == 0)
                {
                    FollowCamera.Instance.targets.Add(Ball.Instance.transform);
                }

                //if (goIndex != -1)
                //{
                //    i = goIndex;
                //    turnIndex = goIndex;
                //    branchIndex = 0;

                //    GoLastMinute();

                //    isTurnSuccess = false;
                //}
                IsOnCelebration = false;
            }

            foreach (var list in swapPlayerLists)
            {
                TeamManager.Instance.SwapPlayerStat(list.playerA, list.playerB, turn.isAway);
            }

            swapPlayerLists.Clear();


            turnIndex++;
        }
        {
            foreach (var instance in ChainSimulator.Instance.homeShiftInstances)
            {
                if (instance.isPlayChange)
                {
                    instance.outPlayer.stat = instance.outPlayerStat;

                    bool isGK = instance.inPlayer.formationPos == PlayerPositionsInServer.GK;


#if UNITY_EDITOR
                    Debug.Log("[HomeSubs] InPlayer : " + instance.inPlayer.stat.ID + " OutPlayer : " + instance.outPlayer.stat.ID);
#endif

                }
            }

            foreach (var instance in ChainSimulator.Instance.awayShiftInstances)
            {
                if (instance.isPlayChange)
                {
                    instance.outPlayer.stat = instance.outPlayerStat;

                    bool isGK = instance.inPlayer.formationPos == PlayerPositionsInServer.GK;

                    // inplayer와 outplayer의 로그를 출력해줘
#if UNITY_EDITOR
                    Debug.Log("[AwaySubs] InPlayer : " + instance.inPlayer.stat.ID + " OutPlayer : " + instance.outPlayer.stat.ID);
#endif

                }
            }
        }
        if (!IsSkip)
            EndGame();

    }

    public void EndGame()
    {
        GameInfo.LogEvent("InGame_EndGame", LogEventType.Normal);
        isShowName = false;
        StopAllCoroutines();
        StopCoroutine(SetPlayerCoroutine());

        if (currentBranch != null && currentBranch.gameObject != null && currentBranch.enabled)
        {
            try
            {
                currentBranch.StopAllCoroutines();
                currentBranch = null;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[EndGame] currentBranch.StopAllCoroutines() 실패 (무시): {e.Message}");
            }
        }

        isShowHomeFailInOnlyGoal = false;
        isShowAwayFailInOnlyGoal = false;
        homeFailOnlyGoalIndex = -1;
        awayFailOnlyGoalIndex = -1;

        UIManager.Instance.SetCheckTime(false);
        fxSuccess.transform.SetParent(transform);
        //fxTurnover.transform.SetParent(transform);
        fxSkillActive.transform.SetParent(transform);
        fxSkillIdle.transform.SetParent(transform);
        PlayerHUD.SetParent(transform);
        Ball.Instance.ClearTween();
        Ball.Instance.CancelSequences();

        UIManager.Instance.CurrentTurn.OnFFComplete();

        Ball.Instance.transform.SetParent(null, true);
        for (int i = 0; i < TeamManager.Instance.Players.Length; i++)
        {
            TeamManager.Instance.Players[i].ResetPlayerAnimator();
            TeamManager.Instance.Players[i].PlayDefaultAnimation();
            TeamManager.Instance.Players[i].StopAllCoroutines();
            TeamManager.Instance.Players[i].CancelActions();
        }

        EffectPooler.Instance.StopAllEffects();
        EffectPooler.Instance.MaintenancePools();

        GameSoundController.Instance.StopLoopEffect();
        GameSoundController.Instance.PlayEndWhistle();
        FollowCamera.Instance.targets.Clear();
        Debug.Log("Game End Clear Target");

        UIManager.Instance.CurrentTurn.IngameBtns.SetActiveGameObjects(false);
        UIManager.Instance.CurrentTurn.SetManagerInstructionPageActive(false);

        UIManager.Instance.CurrentTurn.Hide();
        UIManager.Instance.CurrentTurn.ShowAndHideCurrentTurn(false);
        UIManager.Instance.playPage.matchPage.PresetIndex = 1;

        homeScore = ChainSimulator.Instance.matchResult.GetHomeScore;
        awayScore = ChainSimulator.Instance.matchResult.GetAwayScore;

        if (!isTurnTest)
        {
            if (isPlayoffTest)
            {
                homeScore = testHomeScore;
                awayScore = testAwayScore;
            }

            int winIndex = 0;
            if (homeScore > awayScore)
                winIndex = 1;
            else if (homeScore < awayScore)
                winIndex = 2;
            else
                winIndex = 3;


            string player = "";
            List<int> data = new List<int>();

            foreach (var p in TeamManager.Instance.UserPlayerIDs)
            {
                BF.Data.Player playerData = BF.Data.PlayerList.Get(p);
                int defenseSuccess = 0;
                defenseSuccess = playerData.stat.PlayerMatchResult.successInterceptCount + playerData.stat.PlayerMatchResult.successTackleCount + playerData.stat.PlayerMatchResult.successShoulderChargeCount;
                data.Add(playerData.stat.ID);
                //골넣은자.
                data.Add(playerData.stat.PlayerMatchResult.goalCount);
                data.Add(playerData.stat.PlayerMatchResult.assistCount);
                //수비 성공.
                data.Add(defenseSuccess);

                // 선수 개인기록 저장
                playerData.record.UpdateRecord(playerData.stat.PlayerMatchResult, GameInfo.Instance.gameType);

            }
            foreach (var p in TeamManager.Instance.UserSubsituteIds)
            {
                BF.Data.Player playerData = BF.Data.PlayerList.Get(p);

                int defenseSuccess = 0;
                defenseSuccess = playerData.stat.PlayerMatchResult.successInterceptCount + playerData.stat.PlayerMatchResult.successTackleCount + playerData.stat.PlayerMatchResult.successShoulderChargeCount;
                data.Add(playerData.stat.ID);
                //골 넣은자.
                data.Add(playerData.stat.PlayerMatchResult.goalCount);
                data.Add(playerData.stat.PlayerMatchResult.assistCount);
                //수비성공.
                data.Add(defenseSuccess);

                // 선수 개인기록 저장
                playerData.record.UpdateRecord(playerData.stat.PlayerMatchResult, GameInfo.Instance.gameType);
            }

            player = string.Join(",", data);

            var patternBonusList = ChainSimulator.Instance.matchResult.patternSuccessPlayerList;

            switch (GameInfo.Instance.gameType)
            {
                case GameType.Regular:
                    UIManager.Instance.PanelLoadingOn();
                    if (patternBonusList.Count == 0)
                    {
                        BF.Http.League.EndGame(winIndex, homeScore, awayScore, player, new List<int>(), new List<int>(), (error, result) =>
                        {
                            if (error > 0)
                            {
                                Debug.Log("[BF.Http] EndGame Error : " + error);
                                GameInfo.LogEvent("InGame_HttpErr_EndGame_Regular", LogEventType.Normal);
                            }
                            else
                            {
                                Debug.Log("[BF.Http] EndGame Success");
                            }
                            EndGameCallback();
                        });
                    }
                    else
                    {
                        BF.Http.League.GetPatternBonus(patternBonusList, (error, result) =>
                        {
                            if (error > 0)
                            {
                                Debug.LogError("[BF.Http] GetPatternBonus Error : " + error);
                                GameInfo.LogEvent("InGame_HttpErr_GetPatternBonus_Regular", LogEventType.Normal);
                            }
                            BF.Http.League.EndGame(winIndex, homeScore, awayScore, player, new List<int>(), new List<int>(), (error, result) =>
                            {
                                if (error > 0)
                                {
                                    Debug.Log("[BF.Http] EndGame Error : " + error);
                                    GameInfo.LogEvent("InGame_HttpErr_EndGame_Regular", LogEventType.Normal);
                                }
                                else
                                {
                                    Debug.Log("[BF.Http] EndGame Success");
                                }
                                EndGameCallback();
                            });
                        });
                    }

                    break;
                case GameType.Friendly:
                    UIManager.Instance.PanelLoadingOn();

                    BF.Http.FriendlyGame.EndGame(winIndex, UseLastMinute ? 1 : 0, (error, result) =>
                    {
                        if (error > 0)
                        {
                            Debug.Log("[BF.Http] EndGame Error : " + error);
                            GameInfo.LogEvent("InGame_HttpErr_EndGame_Friendly", LogEventType.Normal);
                        }
                        else
                        {
                            Debug.Log("[BF.Http] EndGame Success");
                        }
                        EndGameCallback();
                    });
                    break;
                case GameType.Playoff:
                    UIManager.Instance.PanelLoadingOn();

                    BF.Http.League.EndGamePlayoff(winIndex, homeScore, awayScore, (error, result) =>
                    {
                        if (error > 0)
                        {
                            Debug.Log("[BF.Http] EndGame Error : " + error);
                            GameInfo.LogEvent("InGame_HttpErr_EndGame_Playoff", LogEventType.Normal);
                        }
                        else
                        {
                            Debug.Log("[BF.Http] EndGame Success");
                        }
                        EndGameCallback();
                    });
                    break;
                case GameType.PrimeLeague:
                    UIManager.Instance.PanelLoadingOn();

                    List<PrimeOpponentInfo> opponentInfos = PrimeOpponentInfo.LoadOpponentInfo();
                    var opponent = opponentInfos.FirstOrDefault(info => info.Name == BF.Data.Arena.oppInfo.nick);
                    if (patternBonusList.Count == 0)
                    {
                        BF.Http.Arena.EndGame(winIndex, homeScore, awayScore, player, UseLastMinute ? 1 : 0, (err, result) =>
                        {

                            if (err > 0)
                            {
                                Debug.Log("[BF.Http] EndGame Arena Error : " + err);
                                GameInfo.LogEvent("InGame_HttpErr_EndGame_Arena", LogEventType.Normal);
                            }
                            else
                            {
                                SavePriemCupInfo(opponent, homeScore, awayScore);
                                Debug.Log("[BF.Http] EndGame Arena Success");
                            }
                            EndGameCallback();
                        });
                    }
                    else
                    {
                        BF.Http.Arena.GetPatternBonus(patternBonusList, (err, result) =>
                        {
                            if (err > 0)
                            {
                                Debug.Log("[BF.Http] GetPatternBonus Arena Error : " + err);
                                GameInfo.LogEvent("InGame_HttpErr_GetPatternBonus_Arena", LogEventType.Normal);
                            }
                            BF.Http.Arena.EndGame(winIndex, homeScore, awayScore, player, UseLastMinute ? 1 : 0, (err, result) =>
                            {

                                if (err > 0)
                                {
                                    Debug.Log("[BF.Http] EndGame Arena Error : " + err);
                                    GameInfo.LogEvent("InGame_HttpErr_EndGame_Arena", LogEventType.Normal);
                                }
                                else
                                {
                                    SavePriemCupInfo(opponent, homeScore, awayScore);
                                    Debug.Log("[BF.Http] EndGame Arena Success");
                                }
                                EndGameCallback();
                            });
                        });
                    }
                    break;
                case GameType.GuildFriendly:
                    UIManager.Instance.PanelLoadingOn();
                    int seq = BF.Data.GuildList.chatList.Last().seq;
                    var guildMemberseq1 = GuildList.myGuild.members.Find(member => member.nick == BF.Data.Account.nick);
                    var guildMemberseq2 = GuildList.myGuild.members.Find(member => member.nick == UIManager.Instance.guildFriendlyOpponentInfo.nick);
                    GuildFriendlyMatchInfo guildMatchInfo = new GuildFriendlyMatchInfo
                    {
                        memberSeq1 = guildMemberseq1 != null ? guildMemberseq1.seq : 0,
                        memberSeq2 = guildMemberseq2 != null ? guildMemberseq2.seq : 0,
                        score1 = homeScore,
                        score2 = awayScore,
                        nick1 = guildMemberseq1 != null ? guildMemberseq1.nick : BF.Data.Account.nick,
                        nick2 = guildMemberseq2 != null ? guildMemberseq2.nick : UIManager.Instance.guildFriendlyOpponentInfo.nick,
                        emblem1 = guildMemberseq1 != null ? guildMemberseq1.emblem : 1,
                        emblem2 = guildMemberseq2 != null ? guildMemberseq2.emblem : 1
                    };
                    BF.Http.Guild.EndFriendlyMatch(seq, guildMatchInfo, (err, result) =>
                    {
                        if (err > 0)
                        {
                            Debug.Log("[BF.Http] EndGame GuildFriendly Error : " + err);
                            GameInfo.LogEvent("InGame_HttpErr_EndGame_GuildFriendly", LogEventType.Normal);
                        }
                        else
                        {
                            Debug.Log("[BF.Http] EndGame GuildFriendly Success");
                        }
                        EndGameCallback();
                    });
                    break;

                case GameType.P2League:
                    UIManager.Instance.PanelLoadingOn();

                    BF.Http.P2League.EndGame(winIndex, homeScore, awayScore, UseLastMinute ? 1 : 0, (error, result) =>
                    {
                        if (error > 0)
                        {
                            Debug.Log("[BF.Http] EndGame Error : " + error);
                            GameInfo.LogEvent("InGame_HttpErr_EndGame_P2League", LogEventType.Normal);
                        }
                        else
                        {
                            Debug.Log("[BF.Http] EndGame Success");
                        }
                        EndGameCallback();
                    });
                    break;
                case GameType.LeagueChallenge:
                    UIManager.Instance.PanelLoadingOn();
                    if (patternBonusList.Count == 0)
                    {
                        BF.Http.LeagueChallenge.EndGame(winIndex, UseLastMinute ? 1 : 0, (error, result) =>
                        {
                            if (error > 0)
                            {
                                Debug.Log("[BF.Http] EndGame Error : " + error);
                                GameInfo.LogEvent("InGame_HttpErr_EndGame_LeagueChallenge", LogEventType.Normal);
                            }
                            else
                            {
                                Debug.Log("[BF.Http] EndGame Success");
                            }
                            EndGameCallback();

                            UIManager.Instance.playPage.leagueChallengePage.isWin = winIndex == 1;
                        });
                    }
                    else
                    {
                        BF.Http.League.GetPatternBonus(patternBonusList, (error, result) =>
                        {
                            if (error > 0)
                            {
                                Debug.LogError("[BF.Http] GetPatternBonus Error : " + error);
                                GameInfo.LogEvent("InGame_HttpErr_GetPatternBonus_LeagueChallenge", LogEventType.Normal);
                            }

                            BF.Http.LeagueChallenge.EndGame(winIndex, UseLastMinute ? 1 : 0, (error, result) =>
                            {
                                if (error > 0)
                                {
                                    Debug.Log("[BF.Http] EndGame Error : " + error);
                                    GameInfo.LogEvent("InGame_HttpErr_EndGame_LeagueChallenge", LogEventType.Normal);
                                }
                                else
                                {
                                    Debug.Log("[BF.Http] EndGame Success");
                                }
                                EndGameCallback();

                                UIManager.Instance.playPage.leagueChallengePage.isWin = winIndex == 1;
                            });
                        });
                    }
                    break;
                case GameType.GuildBossFight:
                    UIManager.Instance.PanelLoadingOn();
                    BF.Http.GuildWar.LeaderMatchEnd(winIndex, homeScore, awayScore, player, UseLastMinute ? 1 : 0, (error, result) =>
                    {
                        if (error > 0)
                        {
                            Debug.Log("[BF.Http] EndGame GuildBossFight Error : " + error);
                            GameInfo.LogEvent("InGame_HttpErr_EndGame_GuildBossFight", LogEventType.Normal);
                        }
                        else
                        {
                            Debug.Log("[BF.Http] EndGame GuildBossFight Success");
                        }
                        EndGameCallback();
                    });
                    break;
                case GameType.GuildFreeMatch:
                    UIManager.Instance.PanelLoadingOn();
                    BF.Http.GuildWar.FreeMatchEnd(winIndex, homeScore, awayScore, player, UseLastMinute ? 1 : 0, (error, result) =>
                    {
                        if (error > 0)
                        {
                            Debug.Log("[BF.Http] EndGame GuildFreeMatch Error : " + error);
                            GameInfo.LogEvent("InGame_HttpErr_EndGame_GuildFreeMatch", LogEventType.Normal);
                        }
                        else
                        {
                            Debug.Log("[BF.Http] EndGame GuildFreeMatch Success");
                        }
                        EndGameCallback();
                    });
                    break;
            }

            if (PlayerPrefs.GetInt("IsHomeStadium", 1) == 1)
            {
                PlayerPrefs.SetInt("IsHomeStadium", 0);
            }
            else
            {
                PlayerPrefs.SetInt("IsHomeStadium", 1);
            }

        }

#if UNITY_EDITOR

        foreach (var turn in turns)
        {
            if (turn.branches != null)
            {
                foreach (var branch in turn.branches)
                {
                    if (branch != null)
                    {
                        EditorUtility.ClearDirty(branch);
                    }
                    foreach (var player in branch.GetComponentsInChildren<Player>())
                    {
                        EditorUtility.ClearDirty(player);
                    }

                    EditorUtility.ClearDirty(branch.homeObject);
                    EditorUtility.ClearDirty(branch.awayObject);
                    EditorUtility.ClearDirty(branch.Transforms);
                }
            }
        }
#endif
        //if(!isTurnTest)
        //{
        //    FollowCamera.Instance.gameObject.SetActive(false);
        //    StadiumSetter.Instance.gameObject.SetActive(false);
        //}
        IsOnGame = false;
        IsSkip = false;
    }

    private void EndGameCallback()
    {
        UIManager.Instance.StopLastMinuteTImer();
        GameInfo.LogEvent("InGame_EndGameCallback", LogEventType.Normal);
        UIManager.Instance.PanelLoadingOff();
        if (GameInfo.Instance.state == GameState.Playing)
            UIManager.Instance.ShowAndHideMatchResultTransition();
    }

    private void GoLastMinute()
    {
        foreach (var p in TeamManager.Instance.Players)
        {
            if (!p.IsSkillActive)

                if (p.skillActiveIndex <= goIndex)
                {

                }
        }

        StopGame();

        homeScore = GetScoreInIndex(goIndex + 1, false);
        awayScore = GetScoreInIndex(goIndex + 1, true);

        UIManager.Instance.SetScore(homeScore, awayScore);

        isFirstHalf = goIndex < 49;
        goIndex = -1;
    }

    public void SetLastMinute()
    {
        goIndex = turns.Count - 2;
        turns[turns.Count - 1].isHighlight = true;
    }

    private void InitBranch(BranchBehaviour branch, bool isFlip = false, int branchIndex = 0)
    {
        if (isFlip)
        {
            branch.homeObject.localRotation = Quaternion.Euler(new Vector3(0f, 180f, 0f));
            branch.awayObject.localRotation = Quaternion.Euler(new Vector3(0f, 180f, 0f));
            branch.Transforms.localRotation = Quaternion.Euler(new Vector3(0f, 180f, 0f));
#if UNITY_EDITOR
            // 에디터에서 실행 중인 경우, 프리팹의 수정이 씬 저장 시 원본에 반영되지 않도록 처리
            //PrefabUtility.RevertPrefabInstance (branch.gameObject,InteractionMode.AutomatedAction);
#endif
        }
        else
        {
            branch.homeObject.localRotation = Quaternion.identity;
            branch.awayObject.localRotation = Quaternion.identity;
            branch.Transforms.localRotation = Quaternion.identity;
#if UNITY_EDITOR
            // 에디터에서 실행 중인 경우, 프리팹의 수정이 씬 저장 시 원본에 반영되지 않도록 처리
            ////PrefabUtility.RevertPrefabInstance (branch.gameObject,InteractionMode.AutomatedAction);
#endif
        }
        Ball.Instance.transform.SetParent(null);

        var curTurn = turns[CurrentIndex];

        if (TurnPlayType == ETurnPlayType.OnlyGoal)
        {
            if (branch.ballDefaultPosition == null)
            {
                Debug.LogError($"Branch {branch.name} ballDefaultPosition is null");
            }

            Ball.Instance.CancelPassSeq();
            Ball.Instance.CancelDribbleSeq();
            Ball.Instance.ClearTween();
            Ball.Instance.transform.position = branch.ballDefaultPosition.position;

            if (FollowCamera.Instance.gameObject.activeSelf)
            {
                FollowCamera.Instance.MoveCameraImmediately();
                FollowCamera.Instance.ZoomCameraImmediately();
            }

        }
        else
        {
            if (branchIndex == 0)
            {
                Ball.Instance.CancelPassSeq();
                Ball.Instance.CancelDribbleSeq();
                Ball.Instance.ClearTween();
                Ball.Instance.transform.position = branch.ballDefaultPosition.position;

                if (FollowCamera.Instance.gameObject.activeSelf)
                {
                    FollowCamera.Instance.MoveCameraImmediately();
                    FollowCamera.Instance.ZoomCameraImmediately();
                }
            }
            else
            {
                Ball.Instance.ClearTween();
            }
        }
    }

    private int GetLastHighlight()
    {
        int lastHighlight = 0;

        for (int i = CurrentIndex; i < turns.Count; i++)
        {
            if (turns[i].isHighlight)
                lastHighlight = i;
        }

        if (lastHighlight == 0)
        {
            int max = -1;
            for (int i = turns.Count - 10; i < turns.Count; i++)
            {
                if (turns[i].successIndex > max)
                    lastHighlight = i;
            }
        }

        return lastHighlight;
    }

    private void SavePriemCupInfo(PrimeOpponentInfo info, int homeScore, int awayScore)
    {
        int Result = 1;
        if (homeScore > awayScore)
        {
            PrimeOpponentInfo.SaveRecord(info.Name, info.Wins, info.Losses + Result, info.Draws, info.MyWins + Result, info.MyLosses, info.MyDraws);
            BF.Data.Arena.todayWin++;
        }
        else if (homeScore < awayScore)
        {
            PrimeOpponentInfo.SaveRecord(info.Name, info.Wins + Result, info.Losses, info.Draws, info.MyWins, info.MyLosses + Result, info.MyDraws);
            BF.Data.Arena.todayLose++;
        }
        else
        {
            PrimeOpponentInfo.SaveRecord(info.Name, info.Wins, info.Losses, info.Draws + Result, info.MyWins, info.MyLosses, info.MyDraws + Result);
            BF.Data.Arena.todayDraw++;
        }

    }

    public float GetCurrentBranchTime()
    {
        return branchTime;
    }

    public float GetCurrentBranchMaxTime()
    {
        return currentDuration;
    }

    public float GetBranchRemainTime()
    {
        if (IsOnCelebration)
        {
            return currentCelebrationDuration - (float)currentCelebrationBranch.Timeline.time;
        }
        else
        {
            return currentDuration - branchTime;
        }
    }

    float prevTimeScale = 0f;

    public bool isStopGame = false;

    public void StopGame()
    {
        prevTimeScale = timeScaleScale;
        isStopGame = true;
        timeScaleScale = 0f;
    }

    public void ResumeGame()
    {
        if (IsOnFF)
        {
            timeScaleScale = 1.8f;
        }
        else
        {
            timeScaleScale = 1.3f;
        }
        //if (prevTimeScale != 0f)
        //{
        //    timeScaleScale = prevTimeScale;
        //}
        isStopGame = false;
    }

    private void ActivePlayerEffect(GameObject fx, Player player)
    {
        if (player != null)
        {
            fx.gameObject.SetActive(true);
            fx.transform.SetParent(player.transform);
            fx.transform.localPosition = Vector3.zero;
            fx.GetComponent<ParticleSystem>().Play();
        }
    }

    public void SetSkipSelebration()
    {
        SkipCelebration = true;
    }

    public void SetSkipEntry()
    {
        SkipEntry = true;
    }


    List<int> chainTimeLists = new List<int>();

    public void SetChainTimeLists()
    {
        chainTimeLists.Clear();

        //int firstHalfCount = 0;
        //int secondHalfCount = 0;

        //for(int i=0;i<turns.Count;i++)
        //{
        //    if(i < ChainSimulator.Instance.halfIndex && turns[i].isHighlight)
        //    {
        //        firstHalfCount++;
        //    }
        //    else if(i >= ChainSimulator.Instance.halfIndex && turns[i].isHighlight)
        //    {
        //        secondHalfCount++;
        //    }
        //}

        //float firstHalfInterval = 45f / firstHalfCount;

        //float secondHalfInterval = 45f / secondHalfCount;

        //for (int i = 0; i < firstHalfCount; i++)
        //{
        //    chainTimeLists.Add(UnityEngine.Random.Range((int)(i * firstHalfInterval), (int)((i + 1) * firstHalfInterval)));
        //}

        //for (int i = 0; i < secondHalfCount; i++)
        //{
        //    chainTimeLists.Add(45 + UnityEngine.Random.Range((int)(i * secondHalfInterval), (int)((i + 1) * secondHalfInterval)));
        //}
        for (int i = 0; i < turns.Count; i++)
        {
            if (i > ChainSimulator.Instance.halfIndex)
                chainTimeLists.Add(i - ChainSimulator.Instance.halfIndex + 45);
            else
                chainTimeLists.Add(i);
        }

    }


    public int GetHomeScore()
    {
        return homeScore;
    }

    public int GetAwayScore()
    {
        return awayScore;
    }

    private const float SkipUITime = 5f;

    private float[] ScoreCountFator = { 1f, 1.5f, 2f, 3f };

    public IEnumerator PlaySkip(int startIndex, int endIndex, bool onlyGoalSkip = false)
    {
        float intervalTime = SkipUITime / (endIndex - startIndex);

        StopGame();

        int homeScore = GetScoreInIndex(startIndex, false);
        int awayScore = GetScoreInIndex(startIndex, true);
        bool isAnyScore = false;

        int scoreCount = 0;
        bool prevHome = false;

        float homeSuccessRate = 0.5f;

        int fullBranchCount = 0;
        int homeBranchCount = 0;
        int homeShootingCount = 0;
        int awayShootingCount = 0;

        for (int i = 0; i < startIndex; i++)
        {
            fullBranchCount += turns[i].successIndex;
            if (!turns[i].isAway)
                homeBranchCount += turns[i].successIndex;

            if (turns[i].successIndex >= turns[i].branches.Length - 1)
            {
                if (!turns[i].isAway)
                    homeShootingCount++;
                else
                    awayShootingCount++;
            }
        }
        if (fullBranchCount > 0)
            homeSuccessRate = (float)homeBranchCount / fullBranchCount;

        UIManager.Instance.InGame.SetScore(homeScore, awayScore);
        UIManager.Instance.InGame.InGameSkipPage.SetPrevScore(homeScore, awayScore);
        if (IsSkip)
        {
            UIManager.Instance.InGame.InGameSkipPage.SetStaticTextInHighlight();
            yield return new WaitForSecondsRealtime(1.0f);
        }
        else
        {
            UIManager.Instance.InGame.InGameSkipPage.SetStaticText(startIndex == 0);
        }
        UIManager.Instance.InGame.ShowSkipPage();
        UIManager.Instance.InGame.InGameSkipPage.SetHomeSuccessRate(homeSuccessRate, 0.1f);
        UIManager.Instance.InGame.InGameSkipPage.SetShootingCount(homeShootingCount, awayShootingCount);

        yield return new WaitForSecondsRealtime(2.5f);

        if (onlyGoalSkip)
        {
            UIManager.Instance.InGame.InGameSkipPage.NoScoreUI();

            yield return new WaitForSecondsRealtime(1f);
        }
        else
        {

            for (int i = startIndex; i < endIndex; i++)
            {
                fullBranchCount += turns[i].successIndex;
                if (!turns[i].isAway)
                    homeBranchCount += turns[i].successIndex;
                if (fullBranchCount > 0)
                    homeSuccessRate = (float)homeBranchCount / fullBranchCount;

                float guage = (i + 1 - startIndex) / (float)(endIndex - startIndex);

                UIManager.Instance.InGame.InGameSkipPage.SetFillGuage(guage, intervalTime);
                UIManager.Instance.InGame.InGameSkipPage.SetHomeSuccessRate(homeSuccessRate, intervalTime);

                if (turns[i].successIndex >= turns[i].branches.Length - 1)
                {
                    UIManager.Instance.InGame.InGameSkipPage.AddShootingCount(!turns[i].isAway);
                    //UIManager.Instance.InGame.InGameSkipPage.PlaySkipBallEffect(!turns[i].isAway);
                }

                if (turns[i].successIndex == turns[i].branches.Length)
                {
                    isAnyScore = true;
                    if (turns[i].isAway)
                    {
                        if (!prevHome) scoreCount++;
                        else scoreCount = 0;

                        UIManager.Instance.InGame.InGameSkipPage.UpdateScore(++awayScore, false, ScoreCountFator[scoreCount > 3 ? 3 : scoreCount]);

                        prevHome = false;
                    }
                    else
                    {
                        if (prevHome) scoreCount++;
                        else scoreCount = 0;

                        UIManager.Instance.InGame.InGameSkipPage.UpdateScore(++homeScore, true, ScoreCountFator[scoreCount > 3 ? 3 : scoreCount]);

                        prevHome = true;

                    }

                    InGameSkipGoalType goalType = InGameSkipGoalType.None;
                    var data = ChainData.Get(turns[i].turnID);
                    if (data.GetChainType() == CHAINTYPE.Skill)
                    {
                        goalType = InGameSkipGoalType.Skill;
                    }
                    else if (data.GetChainType() == CHAINTYPE.CornerKick)
                    {
                        goalType = InGameSkipGoalType.CornerKick;
                    }
                    else if (data.GetChainType() == CHAINTYPE.FreeKick)
                    {
                        goalType = InGameSkipGoalType.FreeKick;
                    }
                    else if (data.GetChainType() == CHAINTYPE.PenaltyKick)
                    {
                        goalType = InGameSkipGoalType.PenaltyKick;
                    }
                    else
                    {
                        goalType = InGameSkipGoalType.None;
                        var info = ChainData.GetSimulateInfos(turns[i].turnID, turns[i].ShootingIndex, true);
                        if ((info.attacker1Stat1 == (int)StatType.Jump && info.attacker1Stat2 == (int)StatType.Header)
                        || (info.attacker1Stat1 == (int)StatType.Header && info.attacker1Stat2 == (int)StatType.Jump))
                        {
                            goalType = InGameSkipGoalType.Header;
                        }
                        else if ((info.attacker1Stat1 == (int)StatType.Dribble && info.attacker1Stat2 == (int)StatType.GoalGetter)
                        || (info.attacker1Stat1 == (int)StatType.GoalGetter && info.attacker1Stat2 == (int)StatType.Dribble))
                        {
                            goalType = InGameSkipGoalType.Box;
                        }
                        else if ((info.attacker1Stat1 == (int)StatType.GoalGetter && info.attacker1Stat2 == (int)StatType.ShootingPower)
                        || (info.attacker1Stat1 == (int)StatType.ShootingPower && info.attacker1Stat2 == (int)StatType.GoalGetter))
                        {
                            goalType = InGameSkipGoalType.MiddleRange;
                        }
                    }

                    UIManager.Instance.InGame.InGameSkipPage.ShowGoalUI(i, !turns[i].isAway, ScoreCountFator[scoreCount > 3 ? 3 : scoreCount], goalType);
                    UIManager.Instance.SetScore(homeScore, awayScore);
                    yield return new WaitForSecondsRealtime(1.5f / ScoreCountFator[scoreCount > 3 ? 3 : scoreCount]);
                }
                else
                {
                    yield return new WaitForSecondsRealtime(intervalTime);
                }
            }

            if (!isAnyScore)
            {
                UIManager.Instance.InGame.InGameSkipPage.NoScoreUI();

                yield return new WaitForSecondsRealtime(1f);
            }
        }

        //UIManager.Instance.InGame.hideSkipPage();
        Debug.Log("Home Success Rate : " + homeSuccessRate);
        Debug.Log("endIndex : " + endIndex);
        Debug.Log("turns.Count : " + turns.Count);
        yield return UIManager.Instance.InGame.InGameSkipPage.ShowUICoroutine(endIndex == turns.Count);

        if (IsSkip)
        {
            EndGame();
            ResumeGame();
        }
        else
        {
            ResumeGame();

        }

        yield return new WaitForSeconds(0.5f);
    }

    public void SkipImmediately()
    {
        StopGame();

        int homeScore = GetScoreInIndex(turns.Count, false);
        int awayScore = GetScoreInIndex(turns.Count, true);
        bool isAnyScore = false;

        int scoreCount = 0;
        bool prevHome = false;

        float homeSuccessRate = 0.5f;

        int fullBranchCount = 0;
        int homeBranchCount = 0;
        int homeShootingCount = 0;
        int awayShootingCount = 0;

        UIManager.Instance.SetScore(homeScore, awayScore);

        EndGame();
        ResumeGame();
    }

    public int GetSkillPatternCount(int index)
    {
        int count = 0;
        for (int i = 0; i < index; i++)
        {
            if (turns[i].GetChainType() == CHAINTYPE.Skill)
            {
                count++;
            }
        }

        return count;
    }

    [Button]
    public void ReleaseAllTurns()
    {
        ChainManagerBehaviour.Instance.ReleaseAllTurns();
    }

    /// <summary>
    /// 게임 종료 시 모든 Turn 관련 메모리를 완전히 해제합니다. (비동기 버전)
    /// </summary>
    public async System.Threading.Tasks.Task ReleaseAllTurnMemoryAsync()
    {
        // 중복 호출 방지
        if (isReleasingMemory)
        {
#if UNITY_EDITOR
            Debug.LogWarning("ReleaseAllTurnMemory is already in progress. Skipping duplicate call.");
#endif
            return;
        }

        isReleasingMemory = true;

        try
        {
#if UNITY_EDITOR
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            Debug.Log("=== Starting async Turn memory release ===");
#endif

            // 1단계: TurnManager의 turns 리스트 클리어 (즉시 실행)
            turns.Clear();

            // 2단계: Formation 카테고리들 해제 (비동기)
            await ReleaseAllFormationCategoryAsync();

            // 3단계: 프레임 분산 가비지 컬렉션
            await PerformGradualGarbageCollection();

#if UNITY_EDITOR
            stopwatch.Stop();
            Debug.Log($"=== Formation 관련 Turn 메모리 해제 완료: {stopwatch.ElapsedMilliseconds}ms ===");
#endif
        }
        finally
        {
            isReleasingMemory = false;
        }
    }

    /// <summary>
    /// 기존 동기 버전 (하위 호환성 유지)
    /// </summary>
    public void ReleaseAllTurnMemory()
    {
        // 비동기 버전을 동기적으로 실행
        var task = ReleaseAllTurnMemoryAsync();

        // 메인 스레드에서 대기하되, 프레임 단위로 분할
        StartCoroutine(WaitForAsyncTask(task));
    }

    private System.Collections.IEnumerator WaitForAsyncTask(System.Threading.Tasks.Task task)
    {
        while (!task.IsCompleted)
        {
            yield return null; // 한 프레임 대기
        }

        if (task.Exception != null)
        {
#if UNITY_EDITOR
            Debug.LogError($"ReleaseAllTurnMemory failed: {task.Exception}");
#else
            Debug.LogError("Turn memory release failed");
#endif
        }
    }

    /// <summary>
    /// Formation 카테고리 해제 (비동기 버전)
    /// </summary>
    public async System.Threading.Tasks.Task ReleaseAllFormationCategoryAsync()
    {
#if UNITY_EDITOR
        Debug.Log("=== TurnManager: Starting async ReleaseAllFormationCategory ===");
#endif

        // ChainManagerBehaviour를 통해 Formation 카테고리들만 Release
        ChainManagerBehaviour.Instance.ReleaseAllFormationCategories();

        // 프레임 양보
        await System.Threading.Tasks.Task.Yield();

        // Formation 관련 Turn들을 비동기적으로 제거
        await RemoveFormationTurnsAsync();

#if UNITY_EDITOR
        Debug.Log("=== TurnManager: Async ReleaseAllFormationCategory completed ===");
#endif
    }

    /// <summary>
    /// Formation Turn들을 비동기적으로 제거
    /// </summary>
    private async System.Threading.Tasks.Task RemoveFormationTurnsAsync()
    {
        const int batchSize = 50; // 배치 크기
        var turnsToRemove = new List<Turn>();

        // Formation Turn들을 배치 단위로 식별
        for (int i = 0; i < ChainData.turns.Count; i += batchSize)
        {
            var batch = ChainData.turns.Skip(i).Take(batchSize);

            foreach (var turn in batch)
            {
                if (turn.GetChainType() == CHAINTYPE.Formation)
                {
                    turnsToRemove.Add(turn);
                }
            }

            // 배치 처리 후 프레임 양보
            if (i % (batchSize * 2) == 0)
            {
                await System.Threading.Tasks.Task.Yield();
            }
        }

        // 식별된 Turn들을 제거
        foreach (var turn in turnsToRemove)
        {
            ChainData.turns.Remove(turn);
        }

#if UNITY_EDITOR
        Debug.Log($"=== Removed {turnsToRemove.Count} formation turns from ChainData.turns ===");
#endif
    }

    /// <summary>
    /// 프레임 분산 가비지 컬렉션 (모바일 최적화 버전)
    /// </summary>
    private async System.Threading.Tasks.Task PerformGradualGarbageCollection()
    {
#if UNITY_EDITOR
        Debug.Log("=== Starting Unity asset cleanup ===");
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
#endif

        // Unity 에셋 정리만 수행 (내부적으로 필요한 GC 자동 처리)
        var unloadOperation = UnityEngine.Resources.UnloadUnusedAssets();
        while (!unloadOperation.isDone)
        {
            await System.Threading.Tasks.Task.Yield();
        }

#if UNITY_EDITOR
        stopwatch.Stop();
        Debug.Log($"=== Unity asset cleanup completed: {stopwatch.ElapsedMilliseconds}ms ===");
#endif
    }

    /// <summary>
    /// 경량 메모리 해제 (선택적 사용)
    /// </summary>
    public async System.Threading.Tasks.Task ReleaseAllTurnMemoryLightAsync()
    {
        if (isReleasingMemory) return;

        isReleasingMemory = true;

        try
        {
            // 캐시만 클리어 (GC는 Unity가 자동으로 처리)
            turns.Clear();
            await ReleaseAllFormationCategoryAsync();

            // 프레임 양보
            await System.Threading.Tasks.Task.Yield();

#if UNITY_EDITOR
            Debug.Log("=== Light memory release completed ===");
#endif
        }
        finally
        {
            isReleasingMemory = false;
        }
    }

    public void ReleaseAllFormationCategory()
    {
#if UNITY_EDITOR
        Debug.Log("=== TurnManager: Starting ReleaseAllFormationCategory ===");
#endif

        // ChainManagerBehaviour를 통해 Formation 카테고리들만 Release
        ChainManagerBehaviour.Instance.ReleaseAllFormationCategories();

        // Formation 관련 Turn들만 ChainData.turns에서 제거
        var formationTurns = ChainData.turns.Where(turn =>
        {
            // Turn의 ChainType이 Formation인지 확인
            return turn.GetChainType() == CHAINTYPE.Formation;
        }).ToList();

        foreach (var turn in formationTurns)
        {
            ChainData.turns.Remove(turn);
        }

        // GC 호출 제거 (상위 메서드에서 통합 처리)
        // System.GC.Collect();
        // UnityEngine.Resources.UnloadUnusedAssets();

#if UNITY_EDITOR
        Debug.Log($"=== TurnManager: ReleaseAllFormationCategory completed: Removed {formationTurns.Count} formation turns from ChainData.turns ===");
#endif
    }

#if UNITY_EDITOR
    #region Helper
    [Button]
    public void TestSkip()
    {
        IsOnGameSkip = true;
    }

    [SerializeField] private int TestCount = 10;

    [Button]
    public void Test()
    {
        StartCoroutine(TestCoroutine());
        IEnumerator TestCoroutine()
        {
            bool loadTurn = false;
            LoadTurn(() => loadTurn = true);

            while (!loadTurn)
            {
                yield return null;
            }

            TestMatchResults testResults = new TestMatchResults();
            testResults.totalMatches = TestCount;
            testResults.homeOVR = TeamManager.Instance.GetHomeOverall();
            testResults.awayOVR = TeamManager.Instance.GetPrimeCupAwayOverAll();

            for (int n = 0; n < TestCount; n++)
            {
#if UNITY_EDITOR
                UnityEditor.EditorUtility.DisplayProgressBar("TestInSimulation", $"Match {n + 1} of {TestCount}", n / (float)TestCount);
#endif
                int homeScore = 0;
                int awayScore = 0;
                ChainSimulator.Instance.CreateChains();

                ChainSimulator.Instance.SetChainToTurnManager();
                ChainSimulator.Instance.ReSimulation(0);
                Debug.Log($"[TestInSimulation] Sim1 HomeScore : {ChainSimulator.Instance.matchResult.GetHomeScore} " +
                    $"AwayScore : {ChainSimulator.Instance.matchResult.GetAwayScore}");

                int turnIndex = 0;
                bool isFirstHalf = true;
                for (int i = 0; i < turns.Count; i++)
                {
                    var turn = turns[i];
                    turnIndex = i;
                    if (isFirstHalf && turnIndex >= ChainSimulator.Instance.halfIndex && !isTurnTest)
                    {
                        Debug.Log($"[TestInSimulation] Sim2 HalfIndex : {ChainSimulator.Instance.halfIndex}");
                        ChainSimulator.Instance.ReSimulation(ChainSimulator.Instance.halfIndex);
                        Debug.Log($"[TestInSimulation] Sim2 HomeScore : {ChainSimulator.Instance.matchResult.GetHomeScore} " +
                    $"AwayScore : {ChainSimulator.Instance.matchResult.GetAwayScore}");
                        isFirstHalf = false;
                        turn = turns[i];
                    }

                    if (!turn.isHighlight)
                    {
                        continue;
                    }

                    if (turn.branches.Length == turn.successIndex)
                    {
                        if (turn.isAway)
                        {
                            awayScore++;
                        }
                        else
                        {
                            homeScore++;
                        }
                    }
                }

                // 경기 결과를 저장
                TestMatchResult matchResult = new TestMatchResult(homeScore, awayScore, n + 1);
                testResults.matches.Add(matchResult);

                Debug.Log($"[TestInSimulation] Match {n + 1} - Home: {homeScore}, Away: {awayScore}");

                if (homeScore != ChainSimulator.Instance.matchResult.GetHomeScore || awayScore != ChainSimulator.Instance.matchResult.GetAwayScore)
                {
                    Debug.LogError("[TestInSimulation] HomeScore : " + ChainSimulator.Instance.matchResult.GetHomeScore + " AwayScore : " + ChainSimulator.Instance.matchResult.GetAwayScore);
                }
            }

            // JSON 파일로 저장
            SaveTestResultsAsJson(testResults);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.ClearProgressBar();
#endif
            yield return null;
        }
    }

    private void SaveTestResultsAsJson(TestMatchResults testResults)
    {
        try
        {
            // JsonData 폴더가 없으면 생성
            string folderPath = "Assets/JsonData";
            if (!System.IO.Directory.Exists(folderPath))
            {
                System.IO.Directory.CreateDirectory(folderPath);
                Debug.Log($"Created directory: {folderPath}");
#if UNITY_EDITOR
                UnityEditor.AssetDatabase.Refresh();
#endif
            }

            // 파일명에 타임스탬프 추가
            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string fileName = $"TestResults_{timestamp}.json";
            string filePath = System.IO.Path.Combine(folderPath, fileName);

            // JSON 변환 및 저장
            string jsonData = JsonUtility.ToJson(testResults, true);
            System.IO.File.WriteAllText(filePath, jsonData);

            // 탭으로 구분된 텍스트 파일도 함께 저장
            SaveTestResultsAsTxt(testResults, folderPath, timestamp);

            Debug.Log($"Test results saved to: {filePath}");

#if UNITY_EDITOR
            UnityEditor.AssetDatabase.Refresh();
#endif
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save test results: {e.Message}");
        }
    }

    private void SaveTestResultsAsTxt(TestMatchResults testResults, string folderPath, string timestamp)
    {
        try
        {
            string fileName = $"TestResults_{timestamp}.txt";
            string filePath = System.IO.Path.Combine(folderPath, fileName);

            using (System.IO.StreamWriter writer = new System.IO.StreamWriter(filePath))
            {
                writer.WriteLine($"Test Date: {testResults.testDate}");
                writer.WriteLine($"Total Matches: {testResults.totalMatches}");
                writer.WriteLine($"Match Results (Home({testResults.homeOVR}) Away({testResults.awayOVR})):");
                writer.WriteLine("========================");

                foreach (var match in testResults.matches)
                {
                    writer.WriteLine($"{match.homeScore}\t{match.awayScore}");
                }
            }

            Debug.Log($"Test results also saved as text file: {filePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to save test results as text: {e.Message}");
        }
    }

    public async void LoadTurn(System.Action onComplete = null)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
#if UNITY_EDITOR
        Debug.Log("=== Starting Formation-specific LoadTurn ===");
#endif

        UIManager.Instance?.PanelLoadingOn();

        try
        {
            // 사용자와 상대방의 포메이션 카테고리 확인
            var userFormationCategory = BranchCategories.GetFormationCategory((int)TeamManager.Instance.UserFormation);
            var opponentFormationCategory = BranchCategories.GetFormationCategory((int)TeamManager.Instance.OpponentFormation);

            // 빠른 조기 반환: 모든 카테고리가 이미 로드된 경우
            bool userLoaded = ChainManagerBehaviour.Instance.IsCategoryLoaded(userFormationCategory);
            bool opponentLoaded = (userFormationCategory == opponentFormationCategory) ||
                                 ChainManagerBehaviour.Instance.IsCategoryLoaded(opponentFormationCategory);

            if (userLoaded && opponentLoaded)
            {
                stopwatch.Stop();
                Debug.Log($"=== All formation categories already loaded, completed in {stopwatch.ElapsedMilliseconds}ms ===");
                await LoadMissingFormationTurns();
                return;
            }

            var formationTasks = new List<Task>();

            // 필요한 카테고리만 로드
            if (!userLoaded)
            {
                formationTasks.Add(ChainManagerBehaviour.Instance.LoadCategoryAsync(userFormationCategory));
            }

            if (userFormationCategory != opponentFormationCategory && !opponentLoaded)
            {
                formationTasks.Add(ChainManagerBehaviour.Instance.LoadCategoryAsync(opponentFormationCategory));
            }

            // 병렬 로드 실행
            if (formationTasks.Count > 0)
            {
                await Task.WhenAll(formationTasks);
            }

            stopwatch.Stop();
            Debug.Log($"=== Formation-specific LoadTurn completed in {stopwatch.ElapsedMilliseconds}ms ===");
            Debug.Log($"Categories loaded: {formationTasks.Count}");
#if UNITY_EDITOR
            Debug.Log($"Loaded formation categories: User({TeamManager.Instance.UserFormation}), Opponent({TeamManager.Instance.OpponentFormation})");
#endif

            // 개별 누락 체인 확인 및 로드 (포메이션 체인만 확인)
            await LoadMissingFormationTurns();
        }
        catch (System.Exception e)
        {
#if UNITY_EDITOR
            Debug.LogError($"LoadTurn failed: {e.Message}");
#else
            // 빌드에서는 간단한 로그만 출력
            UnityEngine.Debug.LogError("LoadTurn failed");
#endif
        }
        finally
        {
            // 메모리 정리 (빌드에서만)
#if !UNITY_EDITOR
            System.GC.Collect();
#endif
            onComplete?.Invoke();
            UIManager.Instance?.PanelLoadingOff();
        }
    }

    private async System.Threading.Tasks.Task LoadMissingFormationTurns()
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
#if UNITY_EDITOR
        Debug.Log("=== Loading missing formation turns ===");
#endif

        // 포메이션 체인만 수집 (기본 체인들은 이미 Preload에서 로드됨)
        var formationChains = new HashSet<ChainData>();
        formationChains.UnionWith(ChainData.Get((FormationType)TeamManager.Instance.UserFormation));
        formationChains.UnionWith(ChainData.Get((FormationType)TeamManager.Instance.OpponentFormation));

        // 이미 로드된 턴 ID들을 HashSet으로 변환하여 빠른 검색
        var loadedTurnIds = new HashSet<int>(ChainData.turns.Select(x => x.turnID));

        // 누락된 체인들만 필터링
        var missingChains = formationChains.Where(chain => !loadedTurnIds.Contains(chain.ID)).ToList();

#if UNITY_EDITOR
        int skippedCount = formationChains.Count - missingChains.Count;
        Debug.Log($"Found {missingChains.Count} missing chains, {skippedCount} already loaded");
#endif

        if (missingChains.Count == 0)
        {
            stopwatch.Stop();
            Debug.Log($"=== No missing formation turns, completed in {stopwatch.ElapsedMilliseconds}ms ===");
            return;
        }

        // 배치 크기로 나누어 병렬 로드 (메모리 압박 방지)
        const int batchSize = 5;
        var validTurns = new List<Turn>();

        for (int i = 0; i < missingChains.Count; i += batchSize)
        {
            var batch = missingChains.Skip(i).Take(batchSize);
            var batchTasks = batch.Select(async chain =>
            {
                var turn = await ChainManagerBehaviour.Instance.GetTurnAsync(chain.ID);
                return turn;
            });

            var batchResults = await Task.WhenAll(batchTasks);
            var batchValidTurns = batchResults.Where(turn => turn != null);
            validTurns.AddRange(batchValidTurns);
        }

        ChainData.turns.AddRange(validTurns);

        stopwatch.Stop();
        Debug.Log($"=== Missing formation turns loading completed: {validTurns.Count()} loaded in {stopwatch.ElapsedMilliseconds}ms ===");
    }
    #endregion

#endif

    /// <summary>
    /// 인게임에서 사용하지 않는 포메이션 카테고리들만 선택적으로 해제
    /// </summary>
    public async System.Threading.Tasks.Task ReleaseUnusedFormationCategoriesAsync()
    {
        if (isReleasingMemory) return;

        isReleasingMemory = true;

        try
        {
#if UNITY_EDITOR
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            Debug.Log("=== Starting selective formation category release ===");
#endif

            // 인게임에서 사용 중인 포메이션들 수집
            var protectedFormations = GetInGameFormations();

#if UNITY_EDITOR
            Debug.Log($"Protected formations: {string.Join(", ", protectedFormations)}");
#endif

            // 보호해야 할 카테고리들 생성
            var protectedCategories = new HashSet<string>();
            foreach (var formation in protectedFormations)
            {
                protectedCategories.Add(BranchCategories.GetFormationCategory((int)formation));
            }

            // 기본 카테고리들도 보호 (Preload에 포함된 기본 체인들)
            protectedCategories.Add(BranchCategories.PRELOAD);

#if UNITY_EDITOR
            Debug.Log($"Protected categories: {string.Join(", ", protectedCategories)}");
#endif

            // ChainManagerBehaviour를 통해 사용하지 않는 포메이션 카테고리들만 해제
            await ChainManagerBehaviour.Instance.ReleaseUnusedFormationCategoriesAsync(protectedCategories);

            // 해제된 포메이션 관련 Turn들을 ChainData.turns에서도 제거
            await RemoveUnusedFormationTurnsAsync(protectedFormations);

            // 경량 가비지 컬렉션 (Gen 0만)
            System.GC.Collect(0, System.GCCollectionMode.Optimized);
            await System.Threading.Tasks.Task.Yield();

#if UNITY_EDITOR
            stopwatch.Stop();
            Debug.Log($"=== Selective formation category release completed in {stopwatch.ElapsedMilliseconds}ms ===");
#endif
        }
        finally
        {
            isReleasingMemory = false;
        }
    }

    /// <summary>
    /// 현재 인게임에서 사용 중인 모든 포메이션들을 반환
    /// </summary>
    private HashSet<FormationType> GetInGameFormations()
    {
        var formations = new HashSet<FormationType>();

        // 1. 현재 사용자 포메이션
        formations.Add(TeamManager.Instance.UserFormation);

        // 2. 현재 상대방 포메이션
        formations.Add(TeamManager.Instance.OpponentFormation);

        // 3. 인게임 중 변경된 이전 포메이션들 (ManagerInstructionPage를 통해 변경된 것들)
        if (TeamManager.Instance.PrevFormation != null)
        {
            foreach (var prevFormation in TeamManager.Instance.PrevFormation)
            {
                formations.Add(prevFormation);
            }
        }

        return formations;
    }

    /// <summary>
    /// 사용하지 않는 포메이션 Turn들을 ChainData.turns에서 제거
    /// </summary>
    private async System.Threading.Tasks.Task RemoveUnusedFormationTurnsAsync(HashSet<FormationType> protectedFormations)
    {
        const int batchSize = 50;
        var turnsToRemove = new List<Turn>();

        // 보호해야 할 포메이션 체인 ID들 수집
        var protectedChainIds = new HashSet<int>();
        foreach (var formation in protectedFormations)
        {
            var formationChains = ChainData.Get(formation);
            foreach (var chain in formationChains)
            {
                protectedChainIds.Add(chain.ID);
            }
        }

        // Formation 타입이면서 보호 대상이 아닌 Turn들을 배치 단위로 식별
        for (int i = 0; i < ChainData.turns.Count; i += batchSize)
        {
            var batch = ChainData.turns.Skip(i).Take(batchSize);

            foreach (var turn in batch)
            {
                if (turn.GetChainType() == CHAINTYPE.Formation && !protectedChainIds.Contains(turn.turnID))
                {
                    turnsToRemove.Add(turn);
                }
            }

            // 배치 처리 후 프레임 양보
            if (i % (batchSize * 2) == 0)
            {
                await System.Threading.Tasks.Task.Yield();
            }
        }

        // 식별된 Turn들을 제거
        foreach (var turn in turnsToRemove)
        {
            ChainData.turns.Remove(turn);
        }

#if UNITY_EDITOR
        Debug.Log($"=== Removed {turnsToRemove.Count} unused formation turns from ChainData.turns ===");
#endif
    }
}

[Serializable]
public class TestMatchResult
{
    public int homeScore;
    public int awayScore;
    public int matchIndex;

    public TestMatchResult(int homeScore, int awayScore, int matchIndex)
    {
        this.homeScore = homeScore;
        this.awayScore = awayScore;
        this.matchIndex = matchIndex;
    }
}

[Serializable]
public class TestMatchResults
{
    public List<TestMatchResult> matches = new List<TestMatchResult>();
    public int totalMatches;
    public string testDate;
    public int homeOVR;
    public int awayOVR;

    public TestMatchResults()
    {
        testDate = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    }
}
