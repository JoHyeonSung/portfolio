using BigFrames;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChainUICurrentTurn : MonoBehaviour
{
    private const float DefaultTimeScale = 1.3f;
    private const float FastTimeScale = 1.8f;

    public RectTransform TweenTarget;

    [Space]
    public RectTransform ChainNameObject;
    public RectTransform ChainPercentageObject;
    public GameObject objChainProgress;



    [Header("InGame Btns")]
    [SerializeField] private GameObject objBtnFFActive;
    [SerializeField] private GameObject objBtnFFCooltime;
    [SerializeField] private GameObject objBtnLastMinuteActive;
    [SerializeField] private GameObject objBtnLastMinuteCooltime;
    [SerializeField] private GameObject objBtnManagerInstructionPageDeactive;
    [SerializeField] private Button btnFF;
    [SerializeField] private Button btnLastMinute;
    [SerializeField] private Button btnSetting;
    [SerializeField] private TextMeshProUGUI txtFFColltime;
    [SerializeField] private TextMeshProUGUI txtFFTitle_Text;
    [SerializeField] private TextMeshProUGUI txtLastMinuteCooltime;
    [SerializeField] private TextMeshProUGUI txtLastMinuteTitle_Text;
    [SerializeField] private TextMeshProUGUI txtFFRemainTime;
    [SerializeField] private TextMeshProUGUI txtInstructionCount;

    [Header("Button Active")]
    public CanvasGroup[] IngameBtns;
    public Button[] btnlist;
    [Header("LastMinute")]
    public GameObject LastminuteTransition;
    public Image LastminuteLoadingBar;

    [Header("Instruction")]
    public GameObject InstructionTransition;
    public Image InstructionLoadingBar;

    [Space]
    [Header("Progress")]
    public RectTransform HomeTurnParent;
    public RectTransform AwayTurnParent;
    public RectTransform[] HomeProgressTargets;
    public RectTransform[] AwayProgressTargets;
    public RectTransform HomeProgressContainer;
    public RectTransform HomeProgressFillContainer;
    public RectTransform HomeProgressBarRect;
    public RectTransform HomeProgressStarBarRect;
    public RectTransform HomeProgressBarEffect;
    public GameObject HomeProgressBeatEffect;
    public CanvasGroup HomePrevGoalEffect;
    public RectTransform AwayProgressContainer;
    public RectTransform AwayProgressFillContainer;
    public RectTransform AwayProgressBarRect;
    public RectTransform AwayProgressStarBarRect;
    public RectTransform AwayProgressBarEffect;
    public GameObject AwayProgressBeatEffect;
    public CanvasGroup AwayPrevGoalEffect;
    public RectTransform GoalProgressObject;
    public GameObject GoalGlowEffect;
    public GameObject GoalWaveEffect;
    public CanvasGroup CurrencyObject;
    public TextMeshProUGUI CurrencyText;
    [Space]
    public Image ProgressBackgroundObject;
    public Color HomeProgressBackgroundColor;
    public Color AwayProgressBackgroundColor;
    [Space]
    public TextMeshProUGUI txtFormationPatternName;


    [Header("BranchName")]
    public TextMeshProUGUI BranchSuccessPercentageUI;
    public TextMeshProUGUI BranchNameUI;

    // [Space]
    // public Image BranchHomePlayerProfile;
    // public Image BranchAwayPlayerProfile;
    // public TextMeshProUGUI BranchHomePlayerName;
    // public TextMeshProUGUI BranchAwayPlayerName;

    [Space]
    [Header("Result")]
    public RectTransform ResultObject;
    public GameObject ResultGoalObject;
    public GameObject ResultSuccessObject;
    public GameObject ResultFoulObject;
    public GameObject ResultLineoutObject;
    public GameObject ResultFailedObject;

    [Space]
    [Header("BuffUI")]
    public RectTransform BuffUI;
    public TextMeshProUGUI BuffNameUI;
    public TextMeshProUGUI BuffSuccessRateUI;
    public GameObject skillBuffPanel; // 우측 상단에 위치하는 스킬 버프 패널
    public TextMeshProUGUI skillBuffPanelText; // 스킬 버프 텍스트


    // [Space]
    // public Sprite[] HomePlayerSprites;
    // public Sprite[] AwayPlayerSprites;


    private CanvasGroup canvasGroup;
    private Vector2 originalPosition;

    private Vector2 resultOriginalPos;
    private Vector2 chainPercentageOriginalPos;
    private Vector2 chainNameOriginalPos;

    private float chainSuccessPercentage;

    private bool resultIsGoal;
    private bool resultIsSuccess;
    private BranchSuccessType resultBranchSuccessType;

    private float showHideDuration = 0.1f;

    private Color homeProgressTargetOriginalColor;
    private Color awayProgressTargetOriginalColor;

    private bool isFF = false;
    private bool isLastMinute = false;

    public Button BtnFF => btnFF;
    public Button BtnLastMinute => btnLastMinute;

    public Button BtnSetting => btnSetting;

    public static int MaxFFCount = 5;
    public int CurrentFFCount = 5;

    public int patternProgressCount = 0;
    #region 프로퍼티
    public TextMeshProUGUI TxtFFTitle_Text => txtFFTitle_Text;
    public TextMeshProUGUI TxtLastMinuteTitle_Text => txtLastMinuteTitle_Text;
    #endregion
    private void Awake()
    {
        canvasGroup = TweenTarget.GetComponent<CanvasGroup>();
        originalPosition = TweenTarget.anchoredPosition;
        //TweenTarget.anchoredPosition = new Vector2(originalPosition.x, originalPosition.y - 100);
        chainPercentageOriginalPos = ChainPercentageObject.anchoredPosition;
        chainNameOriginalPos = ChainNameObject.anchoredPosition;
        resultOriginalPos = ResultObject.anchoredPosition;

        ChainNameObject.gameObject.SetActive(false);
        ChainPercentageObject.gameObject.SetActive(false);
        ResultObject.gameObject.SetActive(false);

        CurrentFFCount = MaxFFCount;

        //homeProgressTargetOriginalColor = HomeProgressTarget.GetComponent<Image>().color;
        //awayProgressTargetOriginalColor = AwayProgressTarget.GetComponent<Image>().color;

        gameObject.SetActive(false);
    }

    private void Update()
    {
        //if ((HomeChaseTarget != null))
        //{
        //    HomeChaseUI.anchoredPosition = RectTransformUtility.WorldToScreenPoint(Camera.main, HomeChaseTarget.transform.position + new Vector3(0, 2, 0));
        //}

        //if(AwayChaseTarget != null)
        //{
        //    AwayChaseUI.anchoredPosition = RectTransformUtility.WorldToScreenPoint(Camera.main, AwayChaseTarget.transform.position + new Vector3(0, 2, 0));
        //}

    }

    //private int currentProgressIndex = 0;
    private bool isCurrentProgressAway = false;

    public void RemoveProgress(bool isAway)
    {
        if (GameInfo.Instance.gameOption == GameOption.SeeOnlyGoal)
        {
            HomeTurnParent.gameObject.SetActive(false);
            AwayTurnParent.gameObject.SetActive(false);
        }
        else
        {
            HomeTurnParent.gameObject.SetActive(!isAway);
            AwayTurnParent.gameObject.SetActive(isAway);
            HomeProgressBarEffect.gameObject.SetActive(false);
            AwayProgressBarEffect.gameObject.SetActive(false);
            HomeProgressBarEffect.DOKill();
            AwayProgressBarEffect.DOKill();
            HomeProgressBeatEffect.SetActive(false);
            AwayProgressBeatEffect.SetActive(false);
            GoalGlowEffect.SetActive(false);
            GoalWaveEffect.SetActive(false);

            AwayPrevGoalEffect.DOFade(0f, 0.3f).OnComplete(() => AwayPrevGoalEffect.gameObject.SetActive(false));
            HomePrevGoalEffect.DOFade(0f, 0.3f).OnComplete(() => HomePrevGoalEffect.gameObject.SetActive(false)); ;

            var progressTargets = isAway ? AwayProgressTargets : HomeProgressTargets;
            var rectTarget = isAway ? AwayProgressBarRect : HomeProgressBarRect;

            var starRectTarget = isAway ? AwayProgressStarBarRect : HomeProgressStarBarRect;

            rectTarget.DOAnchorPosX(0, 1f);
            starRectTarget.DOAnchorPosX(0, 1f);

            if (progressIndex != 0)
            {
                GoalProgressObject.DOAnchorPosX(GetBallPos(0, branchCount), 1f).OnUpdate(() =>
                {
                    for (int i = 0; i < progressTargets.Length; i++)
                    {
                        if (GoalProgressObject.position.x - 0.1f <= progressTargets[i].position.x)
                        {
                            //progressTargets[i].GetComponent<Animator>().SetBool("Off", true);
                        }
                    }
                });
            }

            progressIndex = 0;
        }

    }

    /// <summary>
    /// 초기화용용
    /// </summary>
    public void InitProgress()
    {
        HomeTurnParent.gameObject.SetActive(false);
        AwayTurnParent.gameObject.SetActive(false);
        if (GameInfo.Instance.gameOption != GameOption.SeeOnlyGoal)
        {
            HomeProgressBarEffect.gameObject.SetActive(false);
            AwayProgressBarEffect.gameObject.SetActive(false);
            HomeProgressBarEffect.DOKill();
            AwayProgressBarEffect.DOKill();
            HomeProgressBeatEffect.SetActive(false);
            AwayProgressBeatEffect.SetActive(false);
            GoalGlowEffect.SetActive(false);
            GoalWaveEffect.SetActive(false);

            AwayPrevGoalEffect.gameObject.SetActive(false);
            HomePrevGoalEffect.gameObject.SetActive(false);

            var progressTargets = AwayProgressTargets;

            AwayProgressBarRect.anchoredPosition = AwayProgressBarRect.anchoredPosition.SetX(0);
            HomeProgressBarRect.anchoredPosition = HomeProgressBarRect.anchoredPosition.SetX(0);

            HomeProgressStarBarRect.anchoredPosition = HomeProgressStarBarRect.anchoredPosition.SetX(0);
            AwayProgressStarBarRect.anchoredPosition = AwayProgressStarBarRect.anchoredPosition.SetX(0);

            GoalProgressObject.anchoredPosition = GoalProgressObject.anchoredPosition.SetX(GetBallPos(0, branchCount));

            if (progressIndex != 0)
            {
                for (int i = 0; i < progressTargets.Length; i++)
                {
                    if (GoalProgressObject.position.x - 0.1f <= progressTargets[i].position.x)
                    {
                        progressTargets[i].GetComponent<Animator>().SetBool("Off", true);
                    }
                }
            }

            progressTargets = HomeProgressTargets;

            if (progressIndex != 0)
            {
                for (int i = 0; i < progressTargets.Length; i++)
                {
                    if (GoalProgressObject.position.x - 0.1f <= progressTargets[i].position.x)
                    {
                        //progressTargets[i].GetComponent<Animator>().SetBool("Off", true);
                    }
                }
            }

            progressIndex = 0;
        }
    }

    int progressIndex = 0;
    int branchCount = 0;

    public void ShowProgress(bool isAway = false)
    {
        if (GameInfo.Instance.gameOption == GameOption.SeeOnlyGoal)
        {
            HomeTurnParent.gameObject.SetActive(false);
            AwayTurnParent.gameObject.SetActive(false);
            GoalProgressObject.gameObject.SetActive(false);
        }
        else
        {
            HomeTurnParent.gameObject.SetActive(!isAway);
            AwayTurnParent.gameObject.SetActive(isAway);
            //if (!isAway) UIManager.Instance.tutorialController.GetTutoIngameInsertSecondPattern();
            var progressTargets = isAway ? AwayProgressTargets : HomeProgressTargets;
            var rectTarget = isAway ? AwayProgressBarRect : HomeProgressBarRect;
            var StarRectTarget = isAway ? AwayProgressStarBarRect : HomeProgressStarBarRect;

            GoalProgressObject.gameObject.SetActive(true);

            if (progressIndex <= branchCount)
            {
                progressTargets[progressIndex].gameObject.SetActive(true);
                StarRectTarget.anchoredPosition = new Vector2(100 + 200 * progressIndex, 0);
                StarRectTarget.GetComponent<CanvasGroup>().alpha = 0;
                //StarRectTarget.GetComponent<CanvasGroup>().DOFade(1.0f, 0.3f)
                //    .OnComplete(()=>
                {
                    rectTarget.DOAnchorPosX(100 - 10 + 200 * progressIndex, 0.4f);
                    GoalProgressObject.DOKill();
                    GoalProgressObject.localScale = Vector3.one;
                    GoalProgressObject.DOAnchorPosX(GetBallPos(progressIndex, branchCount), 0.4f)
                        .OnComplete(() => GoalProgressObject.DOScale(1.15f, 0.5f).SetLoops(-1, LoopType.Yoyo));
                    progressTargets[progressIndex].gameObject.SetActive(false);
                    if (progressIndex == branchCount - 3)
                    {
                        if (!isAway)
                        {
                            HomeProgressBarEffect.gameObject.SetActive(true);
                            HomeProgressBarEffect.DOKill();

                            HomeProgressBarEffect.anchoredPosition = new Vector2(0, 0);
                            HomeProgressBarEffect.DOAnchorPosX(900 + 256, 1f).SetLoops(-1, LoopType.Restart);
                        }
                        else
                        {
                            AwayProgressBarEffect.gameObject.SetActive(true);
                            AwayProgressBarEffect.DOKill();

                            AwayProgressBarEffect.anchoredPosition = new Vector2(0, 0);
                            AwayProgressBarEffect.DOAnchorPosX(900 + 256, 1f).SetLoops(-1, LoopType.Restart);
                        }
                    }
                    else if (progressIndex == branchCount - 2)
                    {
                        if (!isAway)
                        {
                            HomeProgressBeatEffect.SetActive(true);
                        }
                        else
                        {
                            AwayProgressBeatEffect.SetActive(true);
                        }

                        GoalGlowEffect.SetActive(true);
                    }
                    else if (progressIndex == branchCount - 1)
                    {

                        HomePrevGoalEffect.alpha = 0;
                        AwayPrevGoalEffect.alpha = 0;

                        if (!isAway)
                        {
                            HomePrevGoalEffect.gameObject.SetActive(true);
                            HomePrevGoalEffect.DOFade(1.0f, 0.3f);
                            GoalWaveEffect.SetActive(true);
                        }
                        else
                        {
                            AwayPrevGoalEffect.gameObject.SetActive(true);
                            AwayPrevGoalEffect.DOFade(1.0f, 0.3f);
                            GoalWaveEffect.SetActive(true);
                        }
                    }
                    progressIndex++;
                    if (progressIndex < progressTargets.Length)
                    {
                        UIManager.Instance.toStar = progressTargets[progressIndex].gameObject;
                    }
                }//);
                 //rectTarget.DOSizeDelta(defaultSize, 0.5f);


            }
        }
    }

    public int GetBallPos(int index, int branchCount)
    {
        int startPos = branchCount * (-100) + 100;
        int interval = 200;

        return startPos + interval * index;
    }

    public int DefaultChainPos = 30;
    public int SetPieceChainPos = 107;

    public void SetChainTypeProgress(CHAINTYPE type)
    {
        txtFormationPatternName.gameObject.SetActive(type == CHAINTYPE.Formation || type == CHAINTYPE.Normal);

        if (type.IsSetPiece() || type.IsActionCard())
        {
            objChainProgress.SetActive(false);
            ChainNameObject.SetY(SetPieceChainPos);
            ChainPercentageObject.SetY(SetPieceChainPos);
            ChainNameObject.Scale(1.5f);
        }
        else
        {
            // if (!isCurrentProgressAway && PlayerPrefs.HasKey("TUTOCONNECT")
            //     && !TurnManager.Instance.isTurnTest)
            // {
            //     dcUtil.DelayCallbackUnscaledTime(0.5f, () =>
            //     {
            //         UIManager.Instance.tutorialController.GetTutoIngameInsertPattern();
            //     });
            // }

            objChainProgress.SetActive(true);
            ChainNameObject.SetY(DefaultChainPos);
            ChainNameObject.Scale(1.0f);
            ChainPercentageObject.SetY(DefaultChainPos);
        }
    }

    public void SetFormationPattern(string name, int level)
    {
        txtFormationPatternName.text = "LV" + level.ToString() + " " + name;
    }

    public void SetNormalPattern(string name)
    {
        txtFormationPatternName.text = name;
    }

    public void SetProgress(int index, int branchCount, bool isAway = false)
    {
        this.branchCount = branchCount;
        if (GameInfo.Instance.gameOption == GameOption.SeeOnlyGoal)
        {
            HomeTurnParent.gameObject.SetActive(false);
            AwayTurnParent.gameObject.SetActive(false);
            GoalProgressObject.gameObject.SetActive(false);
        }
        else
        {
            HomeTurnParent.gameObject.SetActive(!isAway);
            AwayTurnParent.gameObject.SetActive(isAway);
            GoalProgressObject.gameObject.SetActive(true);

            if (GoalProgressObject.transform.localScale != Vector3.one)
            {
                GoalProgressObject.transform.localScale = Vector3.one;
            }

            var prevGoalEffect = isAway ? AwayPrevGoalEffect : HomePrevGoalEffect;
            var progressContainer = isAway ? AwayProgressContainer : HomeProgressContainer;
            var progressFillContainer = isAway ? AwayProgressFillContainer : HomeProgressFillContainer;

            prevGoalEffect.GetComponent<RectTransform>().anchoredPosition = new Vector2((branchCount - 1) * 100, 0);
            progressContainer.sizeDelta = new Vector2(-100 + 200 * branchCount, 100);
            progressFillContainer.sizeDelta = new Vector2(-100 + 200 * branchCount, 100);


            var progressTargets = isAway ? AwayProgressTargets : HomeProgressTargets;
            var rectTarget = isAway ? AwayProgressBarRect : HomeProgressBarRect;

            var StarRectTarget = isAway ? AwayProgressStarBarRect : HomeProgressStarBarRect;

            progressTargets[4].anchoredPosition = new Vector2((branchCount - 1) * 100, 50);
            GoalWaveEffect.GetComponent<RectTransform>().anchoredPosition = new Vector2((branchCount - 1) * 100, 0);

            GoalProgressObject.gameObject.SetActive(true);


            for (int i = 0; i < progressTargets.Length; i++)
            {
                progressTargets[i].gameObject.SetActive(false);
            }

            if (index == 0)
            {
                HomeProgressBeatEffect.SetActive(false);
                AwayProgressBeatEffect.SetActive(false);
                HomeProgressBarEffect.gameObject.SetActive(false);
                AwayProgressBarEffect.gameObject.SetActive(false);
                HomePrevGoalEffect.gameObject.SetActive(false);
                AwayPrevGoalEffect.gameObject.SetActive(false);
                GoalGlowEffect.SetActive(false);
                GoalWaveEffect.SetActive(false);

                progressTargets.SetActiveGameObjects(false);
                GoalProgressObject.anchoredPosition = new Vector2(GetBallPos(index, branchCount), -160);
                GoalProgressObject.DOScale(1.15f, 0.5f).SetLoops(-1, LoopType.Yoyo);

                rectTarget.anchoredPosition = new Vector2(0, 0);
                StarRectTarget.anchoredPosition = new Vector2(0, 0);

                progressIndex = 1;
                UIManager.Instance.toStar = progressTargets[1].gameObject;
            }
            else
            {
                if (index == 0)
                {
                    for (int i = 0; i < index; i++)
                    {
                        progressTargets[i].gameObject.SetActive(true);
                    }
                    GoalProgressObject.anchoredPosition = progressTargets[index].anchoredPosition;
                    GoalProgressObject.DOScale(1.1f, 0.5f).SetLoops(-1, LoopType.Yoyo);
                    rectTarget.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 220 * index);
                    progressIndex = index;
                    UIManager.Instance.toStar = progressTargets[index].gameObject;
                }
                else if (index == branchCount - 2)
                {
                    progressIndex = index;

                    progressTargets[progressIndex].gameObject.SetActive(true);
                    StarRectTarget.anchoredPosition = new Vector2(100 + 200 * progressIndex, 0);
                    StarRectTarget.GetComponent<CanvasGroup>().alpha = 0;
                    rectTarget.SetX(100 - 10 + 200 * progressIndex);

                    GoalProgressObject.DOKill();
                    GoalProgressObject.localScale = Vector3.one;
                    GoalProgressObject.DOAnchorPosX(GetBallPos(progressIndex, branchCount), 0.4f)
                        .OnComplete(() => GoalProgressObject.DOScale(1.15f, 0.5f).SetLoops(-1, LoopType.Yoyo));
                    progressTargets[progressIndex].gameObject.SetActive(false);
                    HomePrevGoalEffect.alpha = 0;
                    AwayPrevGoalEffect.alpha = 0;

                    if (!isAway)
                    {
                        HomePrevGoalEffect.gameObject.SetActive(false);
                    }
                    else
                    {
                        AwayPrevGoalEffect.gameObject.SetActive(false);
                    }

                    progressIndex++;
                }
                else
                {
                    progressIndex = index;

                    progressTargets[progressIndex].gameObject.SetActive(true);
                    StarRectTarget.anchoredPosition = new Vector2(100 + 200 * progressIndex, 0);
                    StarRectTarget.GetComponent<CanvasGroup>().alpha = 0;
                    rectTarget.SetX(100 - 10 + 200 * progressIndex);

                    GoalProgressObject.DOKill();
                    GoalProgressObject.localScale = Vector3.one;
                    GoalProgressObject.DOAnchorPosX(GetBallPos(progressIndex, branchCount), 0.4f)
                        .OnComplete(() => GoalProgressObject.DOScale(1.15f, 0.5f).SetLoops(-1, LoopType.Yoyo));
                    progressTargets[progressIndex].gameObject.SetActive(false);
                    HomePrevGoalEffect.alpha = 0;
                    AwayPrevGoalEffect.alpha = 0;

                    if (!isAway)
                    {
                        HomePrevGoalEffect.gameObject.SetActive(true);
                        HomePrevGoalEffect.DOFade(1.0f, 0.3f);
                        GoalWaveEffect.SetActive(true);
                    }
                    else
                    {
                        AwayPrevGoalEffect.gameObject.SetActive(true);
                        AwayPrevGoalEffect.DOFade(1.0f, 0.3f);
                        GoalWaveEffect.SetActive(true);
                    }

                    progressIndex++;
                }

            }
            //UIManager.Instance.tutorialController.TutorialSecondGameStart();
            //UIManager.Instance.tutorialController.SetThirdGameOverTutorial();

            //UIManager.Instance.AnimationGetStar(from, 1, null, true);
            return;
            //currentProgressIndex = index;
            //isCurrentProgressAway = isAway;
        }


        //if (PlayerPrefs.HasKey("TUTOCONNECT") && !TurnManager.Instance.isTurnTest){
        //    dcUtil.DelayCallbackUnscaledTime(0.5f, () => {
        //        if (!isAway && HomeTurnParent.gameObject.activeSelf && objChainProgress.activeSelf
        //        && !BuffUI.gameObject.activeSelf && !UIManager.Instance.MyTurn.HomeObject.activeSelf)
        //                UIManager.Instance.tutorialController.GetTutoIngameInsertPattern();
        //        else if(!UIManager.Instance.MyTurn.HomeObject.activeSelf){
        //            if (myTeamProgressCount >= 1)
        //                UIManager.Instance.tutorialController.GetTutoIngameInsertSecondPattern();
        //        }
        //    });
        //}




        //ClearCheck();


        //int checkIndex = 0;
        //foreach (var check in isAway ? AwayTurnChecks : HomeTurnChecks)
        //{
        //    if (checkIndex != index)
        //    {
        //        check.DOSizeDelta(new Vector2(100, 100), 0.5f);

        //        if (checkIndex < index)
        //        {
        //            check.GetChild(0).gameObject.SetActive(true);
        //        }
        //        else if (checkIndex != 4)
        //        {
        //            check.GetChild(0).gameObject.SetActive(false);
        //        }
        //    }
        //    else if (checkIndex == index)
        //    {
        //        check.DOSizeDelta(new Vector2(130, 130), 0.5f).SetLoops(-1, LoopType.Yoyo);
        //        if (index != 4)
        //        {
        //            RectTransform progressTarget = isAway ? AwayProgressTarget : HomeProgressTarget;

        //            progressTarget.SetParent(check);
        //            progressTarget.anchoredPosition = Vector2.zero;
        //            progressTarget.gameObject.SetActive(true);

        //            progressTarget.GetComponent<Image>().DOKill();
        //            progressTarget.GetComponent<Image>().color = isAway ? awayProgressTargetOriginalColor : homeProgressTargetOriginalColor;
        //            progressTarget.GetComponent<Image>().DOColor(isAway ? AwayProgressTargetBlinkColor : HomeProgressTargetBlinkColor, 0.5f).SetLoops(-1, LoopType.Yoyo);
        //        }
        //    }
        //    checkIndex++;
        //}
        //if (isAway ? AwayTurnParent : HomeTurnParent != null)
        //{
        //    LayoutRebuilder.ForceRebuildLayoutImmediate(isAway ? AwayTurnParent : HomeTurnParent);
        //}
        //BranchSuccessPercentageUI.text = "0%";
    }


    public void ClearCheck()
    {
        return;
        //int index = 0;
        //foreach (var check in HomeTurnChecks)
        //{
        //    check.DOKill();
        //    if (index == HomeTurnChecks.Length - 1) break;
        //    check.sizeDelta = new Vector2(100, 100);
        //    check.GetChild(0).gameObject.SetActive(false);
        //    index++;
        //}
        //index = 0;
        //foreach (var check in AwayTurnChecks)
        //{
        //    check.DOKill();
        //    if (index == AwayTurnChecks.Length - 1) break;
        //    check.sizeDelta = new Vector2(100, 100);
        //    check.GetChild(0).gameObject.SetActive(false);
        //    index++;
        //}
    }

    public void SetCTPlayerName(bool isAway, string playerName)
    {
        // if (isAway)
        // {
        //     BranchAwayPlayerName.text = playerName;
        //     BranchAwayPlayerProfile.sprite = AwayPlayerSprites[UnityEngine.Random.Range(0, AwayPlayerSprites.Length)];
        // }
        // else
        // {
        //     BranchHomePlayerName.text = playerName;
        //     BranchHomePlayerProfile.sprite = HomePlayerSprites[UnityEngine.Random.Range(0, HomePlayerSprites.Length)];
        // }
    }

    public void SetCurrentTurnAway(bool isAway)
    {
        isCurrentProgressAway = isAway;
    }

    public void SetCTName(string turnName, bool isAway = false)
    {
        BranchNameUI.text = turnName;
    }

    public void SetSuccessPercentage(float percentage)
    {
        chainSuccessPercentage = percentage;
    }

    public void SetResult(bool isSuccess, bool isGoal, BranchSuccessType type = BranchSuccessType.Normal)
    {
        resultIsSuccess = isSuccess;
        resultIsGoal = isGoal;
        resultBranchSuccessType = type;
    }

    public void SetInstructionCountUI()
    {
        txtInstructionCount.text = $"{TurnManager.Instance.InstructionCount} / {2}";
        if (TurnManager.Instance.InstructionCount == 2)
        {
            objBtnManagerInstructionPageDeactive.SetActive(true);
        }
        else
        {
            objBtnManagerInstructionPageDeactive.SetActive(false);
        }
    }

    public void Show()
    {
        ShowAndHide(true);
    }

    public void Hide()
    {
        ShowAndHide(false);
    }

    public void ShowAndHideCurrentTurn(bool isShow)
    {
        if (canvasGroup == null)
            canvasGroup = TweenTarget.GetComponent<CanvasGroup>();

        if (isShow)
        {
            gameObject.SetActive(true);

            ProgressBackgroundObject.color = !isCurrentProgressAway ? HomeProgressBackgroundColor : AwayProgressBackgroundColor;

            canvasGroup.DOKill(false);

            canvasGroup.alpha = 0f;
            canvasGroup.DOFade(1f, 0.2f);

            // if (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1 && patternProgressCount >= 1
            //     && !TurnManager.Instance.isTurnTest)
            //     UIManager.Instance.tutorialController.GetTutoIngameInsertSecondPattern();

            ClearCheck();
        }
        else
        {
            canvasGroup.alpha = 1f;
            canvasGroup.DOFade(0f, 0.2f).OnComplete(() => gameObject.SetActive(false));
        }
    }

    public void ShowBackground(bool isShow = true)
    {
        ProgressBackgroundObject.gameObject.SetActive(isShow);
    }

    Sequence showSeq = null;

    /// <summary>
    /// 초기화용
    /// </summary>
    public void SetDefault()
    {
        showSeq?.Kill();

        ResultObject.anchoredPosition = resultOriginalPos;
        ResultGoalObject.SetActive(false);
        ResultSuccessObject.SetActive(false);
        ResultFailedObject.SetActive(false);
        ResultFoulObject.SetActive(false);
        ResultLineoutObject.SetActive(false);

        ResultObject.gameObject.SetActive(false);

        HomeTurnParent.gameObject.SetActive(false);
        AwayTurnParent.gameObject.SetActive(false);

        Vector2 hidePos = new Vector2(chainPercentageOriginalPos.x, chainPercentageOriginalPos.y - 150f);
        ChainPercentageObject.GetComponent<CanvasGroup>().DOKill();
        ChainPercentageObject.GetComponent<CanvasGroup>().alpha = 0f;
        ChainPercentageObject.gameObject.SetActive(false);

        ChainNameObject.GetComponent<CanvasGroup>().DOKill();
        ChainNameObject.GetComponent<CanvasGroup>().alpha = 0f;
    }

    private void ShowAndHide(bool isShow)
    {
        if (canvasGroup == null)
            canvasGroup = TweenTarget.GetComponent<CanvasGroup>();


        if (isShow)
        {
            showSeq?.Kill(false);
            ShowChainNameUI();
            ShowSuccessPercentage();
            //showSeq.AppendCallback(() => ShowChainNameUI());
            ////showSeq.AppendInterval(0.25f);
            ////showSeq.AppendCallback(()=>ShowPlayerUI());
            //showSeq.AppendCallback(() => ShowSuccessPercentage());
        }
        else
        {
            showSeq = DOTween.Sequence();
            //showSeq.AppendCallback(() => HideSuccessPercentage());
            //showSeq.AppendInterval(0.5f);
            showSeq.AppendCallback(() =>
            {
                ShowResult(resultIsSuccess, resultIsGoal, resultBranchSuccessType);
                EndCurrentProgress();
            });
            showSeq.AppendInterval(0.5f);
            showSeq.AppendCallback(() =>
            {
                if (TurnManager.Instance.GetCurrenyFromUI && resultIsSuccess)
                {
                    UIManager.Instance.AnimationGetGold(ResultObject.position);
                }
            });
            showSeq.AppendInterval(0.5f);
            showSeq.AppendCallback(() =>
            {
                HideChainNameUI();
            });

            //showSeq.AppendInterval(0.3f);
            showSeq.AppendCallback(() =>
            {
                HideResult();
                HideSuccessPercentage();
            });
        }
    }

    public void EndCurrentProgress()
    {
        if (GameInfo.Instance.gameOption == GameOption.SeeOnlyGoal)
        {
            HomeTurnParent.gameObject.SetActive(false);
            AwayTurnParent.gameObject.SetActive(false);
        }
        else
        {
            HomeTurnParent.gameObject.SetActive(!isCurrentProgressAway);
            AwayTurnParent.gameObject.SetActive(isCurrentProgressAway);
            if (isCurrentProgressAway ? AwayTurnParent : HomeTurnParent != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(isCurrentProgressAway ? AwayTurnParent : HomeTurnParent);
            }
        }
        //AwayProgressTarget.gameObject.SetActive(false);
        //HomeProgressTarget.gameObject.SetActive(false);

        //var check = isCurrentProgressAway ? AwayTurnChecks[currentProgressIndex] : HomeTurnChecks[currentProgressIndex];

        //if (currentProgressIndex != 4)
        //    check.GetChild(0).gameObject.SetActive(true);


        //progressTarget.gameObject.SetActive(false);

        //check.DOKill();

        //check.sizeDelta = new Vector2(130, 130);

        //check.DOSizeDelta(new Vector2(100, 100), 0.5f);

    }

    public void ShowResult()
    {
        ShowResult(resultIsSuccess, resultIsGoal, resultBranchSuccessType);
        if (resultBranchSuccessType == BranchSuccessType.LineOut || resultBranchSuccessType == BranchSuccessType.Foul)
        {
            GameSoundController.Instance.PlayCrowdDisappoint();
        }
    }

    public void ShowResult(bool isSuccess, bool isGoal, BranchSuccessType type = BranchSuccessType.Normal)
    {
        //ResultObject.anchoredPosition.SetY(resultOriginalPos.y - 150f);
        //ResultObject.GetComponent<CanvasGroup>().alpha = 0;

        ResultGoalObject.SetActive(false);
        ResultSuccessObject.SetActive(false);
        ResultFailedObject.SetActive(false);
        ResultFoulObject.SetActive(false);
        ResultLineoutObject.SetActive(false);

        ResultObject.gameObject.SetActive(true);

        if (isSuccess)
        {
            if (isGoal)
                ResultGoalObject.SetActive(true);
            else
            {
                switch (type)
                {
                    case BranchSuccessType.Normal:
                        ResultSuccessObject.SetActive(true);
                        break;
                    case BranchSuccessType.LineOut:
                        ResultLineoutObject.SetActive(true);
                        break;
                    case BranchSuccessType.Foul:
                        ResultFoulObject.SetActive(true);
                        break;
                    default:
                        break;
                }
            }
        }
        else
        {
            ResultFailedObject.SetActive(true);
        }

        if (isSuccess && !isCurrentProgressAway)
        {
            // HACK : 커런시 Off
            //CurrencyObject.gameObject.SetActive(true);
            //CurrencyObject.alpha = 0;
            //var rect = CurrencyObject.GetComponent<RectTransform>();
            //rect.anchoredPosition = new Vector2(450, -50);
            //rect.DOAnchorPosY(100, 0.4f).SetRelative();
            //CurrencyObject.DOFade(1.0f, 0.2f);
            //CurrencyText.text = "0";

            //int maxValue = 500;
            //// CurrencyText.text 를 DoTween.To 로 maxValue까지 0.5초간 증가시키기
            //DOTween.To(() => 0, x => CurrencyText.text = x.ToString(), maxValue, 0.3f).SetEase(Ease.Linear);
            //Player.DelayCallback(0.8f, () =>
            //{
            //    //rect.DOAnchorPosY(100, 0.2f);
            //    //CurrencyObject.DOFade(0f, 0.2f).OnComplete(() => CurrencyObject.gameObject.SetActive(false));
            //    CurrencyObject.gameObject.SetActive(false);
            //});
        }

        //ResultObject.GetComponent<CanvasGroup>().DOFade(1.0f, showHideDuration);
        //ResultObject.DOAnchorPosY(resultOriginalPos.y, showHideDuration);
    }

    public void HideResult()
    {
        ResultObject.anchoredPosition = resultOriginalPos;
        ResultGoalObject.SetActive(false);
        ResultSuccessObject.SetActive(false);
        ResultFailedObject.SetActive(false);
        ResultFoulObject.SetActive(false);
        ResultLineoutObject.SetActive(false);

        ResultObject.gameObject.SetActive(false);
        //ResultObject.GetComponent<CanvasGroup>().alpha = 1;

        //ResultObject.GetComponent<CanvasGroup>().DOFade(0f, showHideDuration).OnComplete(() =>
        //{

        //});
        //ResultObject.DOAnchorPosY(resultOriginalPos.y - 150f, showHideDuration);
    }

    private void ShowSuccessPercentage()
    {
        float startValue = 0;
        BranchSuccessPercentageUI.text = $"{startValue.ToString("0.##")}%";

        ChainPercentageObject.GetComponent<CanvasGroup>().DOKill();

        ChainPercentageObject.gameObject.SetActive(true);

        ChainPercentageObject.GetComponent<CanvasGroup>().alpha = 0f;
        ChainPercentageObject.GetComponent<CanvasGroup>().DOFade(1.0f, showHideDuration);
        DOTween.To(() => startValue, x => startValue = x, chainSuccessPercentage, 0.5f)
            .OnUpdate(() =>
            {
                BranchSuccessPercentageUI.text = $"{startValue.ToString("0.##")}%";
            });
    }

    private void HideSuccessPercentage()
    {
        Vector2 hidePos = new Vector2(chainPercentageOriginalPos.x, chainPercentageOriginalPos.y - 150f);
        ChainPercentageObject.GetComponent<CanvasGroup>().DOFade(0f, 0.5f).OnComplete(() =>
        {
            ChainPercentageObject.gameObject.SetActive(false);
        });
        //ChainPercentageObject.DOAnchorPos(hidePos, showHideDuration);
    }

    private void ShowPlayerUI()
    {
        // BranchHomePlayerProfile.gameObject.SetActive(true);
        // BranchAwayPlayerProfile.gameObject.SetActive(true);

        // BranchHomePlayerProfile.rectTransform.anchoredPosition = new Vector2(-150f, 0);
        // BranchAwayPlayerProfile.rectTransform.anchoredPosition = new Vector2(150f, 0);
        // BranchHomePlayerProfile.GetComponent<CanvasGroup>().alpha = 0;
        // BranchAwayPlayerProfile.GetComponent<CanvasGroup>().alpha = 0;

        // BranchHomePlayerProfile.rectTransform.DOAnchorPosX(150f, showHideDuration);
        // BranchAwayPlayerProfile.rectTransform.DOAnchorPosX(-150f, showHideDuration);
        // BranchHomePlayerProfile.GetComponent<CanvasGroup>().DOFade(1.0f, 0.5f);
        // BranchAwayPlayerProfile.GetComponent<CanvasGroup>().DOFade(1.0f, showHideDuration);
    }

    private void HidePlayerUI()
    {
        // BranchHomePlayerProfile.rectTransform.DOAnchorPosX(-150f, showHideDuration);
        // BranchAwayPlayerProfile.rectTransform.DOAnchorPosX(150f, showHideDuration);
        // BranchHomePlayerProfile.GetComponent<CanvasGroup>().DOFade(0f, showHideDuration).OnComplete(() => BranchHomePlayerProfile.gameObject.SetActive(false));
        // BranchAwayPlayerProfile.GetComponent<CanvasGroup>().DOFade(0f, showHideDuration).OnComplete(() => BranchAwayPlayerProfile.gameObject.SetActive(false));
    }

    private void ShowChainNameUI()
    {
        ChainNameObject.gameObject.SetActive(true);
        //ChainNameObject.anchoredPosition.SetY(chainNameOriginalPos.y - 150f);
        ChainNameObject.GetComponent<CanvasGroup>().alpha = 0;

        ChainNameObject.GetComponent<CanvasGroup>().DOFade(1.0f, showHideDuration);
        //ChainNameObject.DOAnchorPos(chainNameOriginalPos, showHideDuration);
    }

    private void HideChainNameUI()
    {
        ChainNameObject.GetComponent<CanvasGroup>().DOFade(0f, showHideDuration);
        //ChainNameObject.DOAnchorPosY(chainNameOriginalPos.y - 150f, showHideDuration).OnComplete(()=> ChainNameObject.gameObject.SetActive(false));
    }

    public void SetBuffUI(string buffName)
    {
        BuffUI.gameObject.SetActive(true);
        BuffNameUI.text = buffName;
    }

    public void ShowBuffUI()
    {
        BuffUI.gameObject.SetActive(true);

        float startValue = 0;
        BuffSuccessRateUI.text = $"{startValue.ToString("0.##")}%";

        // DoTween을 사용하여 텍스트 애니메이션
        BuffUI.GetComponent<CanvasGroup>().alpha = 0f;
        BuffUI.GetComponent<CanvasGroup>().DOFade(1.0f, 0.5f);
        DOTween.To(() => startValue, x => startValue = x, chainSuccessPercentage, 0.5f)
            .OnUpdate(() =>
            {
                BuffSuccessRateUI.text = $"{startValue.ToString("0.##")}%";
            });
    }

    public void HideBuffUI()
    {
        BuffUI.GetComponent<CanvasGroup>().alpha = 1f;
        BuffUI.GetComponent<CanvasGroup>().DOFade(0f, showHideDuration).OnComplete(() =>
        {
            BuffUI.gameObject.SetActive(false);
        });
    }

    public string testSkillName;
    public int testStatBuff;

    [ContextMenu("ActivateSkillBuffPanel")]
    public void TestActivateSkillBuffPanel()
    {
        ActivateSkillBuffPanel(testSkillName, testStatBuff);
    }

    public void ActivateSkillBuffPanel(string skillName, int statBuff)
    {
        // 패널 텍스트 설정
        skillBuffPanelText.text = $"{skillName} +{statBuff}";

        // 패널 애니메이션 (등장 효과)
        skillBuffPanel.SetActive(true);
        skillBuffPanel.transform.DOScale(Vector3.one, 0.5f).From(Vector3.zero).SetEase(Ease.OutBack);
    }

    public void SetIngameButtonAlpha(float fadeValue)
    {
        for (int i = 0; i < IngameBtns.Length; i++)
        {
            IngameBtns[i].alpha = fadeValue;
        }
    }

    public void SetIngameButtonInteractable()
    {
        btnFF.interactable = false;
        btnLastMinute.interactable = false;
        btnSetting.interactable = false;
    }


    // 스킬 발동 중 표시 패널 비활성화
    public void DeactivateSkillBuffPanel()
    {
        // 패널 애니메이션 (축소 효과)
        skillBuffPanel.transform.DOScale(Vector3.zero, 0.5f).SetEase(Ease.InBack).OnComplete(() => skillBuffPanel.SetActive(false));
    }

    private bool isFFCoolTime = false;
    private bool isLastMinuteCoolTime = false;

    public void InitButtons()
    {
        int currentLastMinuteCount = BF.Data.ToResultTicket.ticket.Get;
        isLastMinuteCoolTime = currentLastMinuteCount == 0;

        if (TurnManager.Instance.TurnPlayType == ETurnPlayType.Skip)
        {
            if (isFFCoolTime)
            {
                objBtnFFActive.SetActive(false);
                btnFF.interactable = false;
            }
            else
            {
                if (!isFF)
                {
                    objBtnFFActive.SetActive(false);
                    objBtnFFCooltime.SetActive(true);
                    txtFFRemainTime.gameObject.SetActive(false);
                    txtFFColltime.gameObject.SetActive(false);
                    btnFF.interactable = false;
                }
            }

            if (isLastMinuteCoolTime)
            {
                objBtnLastMinuteActive.SetActive(false);
                btnLastMinute.interactable = false;
            }
            else
            {
                isLastMinute = false;
                objBtnLastMinuteActive.SetActive(false);
                objBtnLastMinuteCooltime.SetActive(true);
                txtLastMinuteCooltime.gameObject.SetActive(true);
                btnLastMinute.interactable = false;
            }
        }
        else
        {
            if (!isFFCoolTime && !isFF)
            {
                isFF = false;
                objBtnFFActive.SetActive(false);
                objBtnFFCooltime.SetActive(false);
                txtFFColltime.gameObject.SetActive(false);
                txtFFRemainTime.gameObject.SetActive(false);
                btnFF.interactable = true;
            }

            if (!isLastMinuteCoolTime)
            {
                isLastMinute = false;
                objBtnLastMinuteActive.SetActive(false);
                objBtnLastMinuteCooltime.SetActive(false);
                txtLastMinuteCooltime.gameObject.SetActive(true);
                btnLastMinute.interactable = currentLastMinuteCount > 0;
            }
        }

        SetManagerInstructionPageActive(false);
        objBtnManagerInstructionPageDeactive.SetActive(TurnManager.Instance.TurnPlayType != ETurnPlayType.OnlyHighlight);
    }

    public void SetManagerInstructionPageActive(bool isActive = false)
    {
        IngameBtns[0].gameObject.SetActive(GameInfo.Instance.gameOption != GameOption.SeeOnlyGoal && isActive);
    }

    private const int FFRunningTime = 1;
    private const int FFCoolTime = 10;

    public void OnClickFFButton()
    {
        if (isFF || isFFCoolTime)
        {
            UIManager.Instance.notProgressPopup.NotProgressActiveOn(NotProgressType.AlreadyUse);
        }
        else if (TurnManager.Instance.TurnPlayType == ETurnPlayType.Skip)
        {
            UIManager.Instance.notProgressPopup.NotProgressActiveOn(NotProgressType.WarningInSkip);
        }
        else
        {
            UIManager.Instance.OpenInGamePopupMessageYes(
                dcJsonTable.getLocalData("Ingame_Lang", "UI_SPEED_UP_01"),
                dcJsonTable.getLocalData("Ingame_Lang", "UI_SPEED_UP_02"),
                true,
            cbYes: () =>
            {
                OnClickFFButtonYes();

                UIManager.Instance.playPage.mainPage.guidemission.GuideMissionIncrease(BF.Data.GuideMissionType.UseSpeedUp);
            });
        }
    }

    public void OnClickFFButtonYes()
    {
        objBtnFFActive.SetActive(true);
        isFF = true;
        isFFCoolTime = false;
    
        TurnManager.Instance.timeScaleScale = FastTimeScale;
        TurnManager.Instance.IsOnFF = true;
        TurnManager.Instance.IsOnNarration = false;
    }

    public void OnFFComplete()
    {
        if (!isFF) return;

        TurnManager.Instance.timeScaleScale = DefaultTimeScale;
        TurnManager.Instance.IsOnNarration = true;
        TurnManager.Instance.IsOnFF = false;

        isFF = false;
        objBtnFFActive.SetActive(false);

        if (CurrentFFCount <= 0)
        {
            btnFF.interactable = false;
            txtFFColltime.gameObject.SetActive(true);
            objBtnFFCooltime.SetActive(true);

            isFFCoolTime = true;

            InGameTimer.Instance.AddTimer(FFCoolTime * 60f,
            onComplete: () =>
            {
                if (TurnManager.Instance.TurnPlayType == ETurnPlayType.Skip)
                {
                    btnFF.interactable = false;
                    isFF = false;
                    objBtnFFActive.SetActive(false);
                    objBtnFFCooltime.SetActive(true);
                    txtFFColltime.gameObject.SetActive(false);
                    isFFCoolTime = false;
                    CurrentFFCount = MaxFFCount;
                }
                else
                {
                    btnFF.interactable = true;
                    isFF = false;
                    objBtnFFActive.SetActive(false);
                    objBtnFFCooltime.SetActive(false);
                    txtFFColltime.gameObject.SetActive(false);
                    isFFCoolTime = false;
                    CurrentFFCount = MaxFFCount;
                }
            },
            onUpdate: (remainingTime) => txtFFColltime.text = dcJsonTable.getLocalTimeFormat(remainingTime));
        }

    }

    private float duration = 0f;

    public void OnClickLastMinute()
    {
        GameSoundController.Instance.PlayClickNormal();

        int currentCount = BF.Data.ToResultTicket.ticket.Get;

        if (isLastMinute || isLastMinuteCoolTime)
        {
            UIManager.Instance.notProgressPopup.NotProgressActiveOn(NotProgressType.NotAvailable);
        }
        else if (TurnManager.Instance.TurnPlayType == ETurnPlayType.Skip)
        {
            UIManager.Instance.notProgressPopup.NotProgressActiveOn(NotProgressType.WarningInSkip);
        }
        else if (currentCount <= 0)
        {
            UIManager.Instance.notProgressPopup.NotProgressActiveOn(NotProgressType.NotAvailable);
        }
        else
        {
            UIManager.Instance.OpenInGamePopupMessageYes(
                dcJsonTable.getLocalData("Ingame_Lang", "UI_LAST_MINUTE_02"),
                dcJsonTable.getLocalData("Ingame_Lang", "UI_LAST_MINUTE_03"),
                false,
            cbYes: () =>
            {
                LastMinuteOkRelease();
            });
        }
    }

    public void LastMinuteOkRelease()
    {
        // UIManager를 통해 LastMinute 아이템 사용
        if (!UIManager.Instance.TryUseLastMinuteItem())
        {
            // 사용 실패 시 처리
            return;
        }

        TurnManager.Instance.UseLastMinute = true;

        UIManager.Instance.TopObject.SetActive(false);

        TurnManager.Instance.StopGame();
        LastminuteTransition.SetActive(true);
        LastminuteLoadingBar.fillAmount = 0f;
        LastminuteLoadingBar.DOFillAmount(1f, 3f).OnComplete(() =>
        {
            TurnManager.Instance.SkipImmediately();

            LastminuteTransition.SetActive(false);
            btnLastMinute.interactable = false;
            UIManager.Instance.playPage.mainPage.guidemission.GuideMissionIncrease(BF.Data.GuideMissionType.UseEndMatchInstantly);

            // UI 업데이트
            UpdateLastMinuteUI();
        }).SetUpdate(true);
    }

    public async void OnClickGoIndex(int index)
    {
        Debug.Log("[Instruction] OnClickGoIndex started");
        InstructionTransition.SetActive(true);
        TurnManager.Instance.IsOnGameSkip = true;
        InstructionLoadingBar.fillAmount = 0f;

        if (duration < 3f)
        {
            duration = 3f;
        }

        // 포메이션 변경이 있었는지 정확히 확인하고 새로운 Turn 데이터 로드
        var managerInstructionPage = UIManager.Instance.subPageManager.GetComponent<SubPageManager>()
            .GetComponentInChildren<ManagerInstructionPage>(true);

        if (managerInstructionPage != null && managerInstructionPage.HasFormationChanged())
        {
            // 포메이션이 변경된 경우 새로운 포메이션의 Turn 데이터 로드
            FormationType newFormation = managerInstructionPage.GetChangedFormation();
            Debug.Log($"[Instruction] Loading new formation turns for: {newFormation}");
            await managerInstructionPage.LoadNewFormationTurnsAsync(newFormation);
        }

        // 모든 변경사항(포메이션, 교체, 강도)에 대해 ReSimulation 실행
        ChainSimulator.Instance.ReSimulation(index);

        InGameTimer.Instance.AddTimer(duration + 0.1f,
                    onComplete: () =>
                    {
                        InstructionTransition.SetActive(false);
                        UIManager.Instance.ShowAndHideTransition(false, true);
                        TurnManager.Instance.ResumeGame();
                        Debug.Log("[Instruction] OnClickGoIndex completed");
                    },
                    onUpdate: (remainingTime) =>
                    {
                        InstructionLoadingBar.fillAmount = 1 - (remainingTime / duration);
                    });
    }

    private void OnCompleteLastMinute()
    {
        // 이 메서드는 더 이상 사용되지 않음. UIManager에서 자동으로 처리됨.
        // UIManager의 RegenTimerRoutine이 자동으로 리젠을 처리합니다.
        UpdateLastMinuteUI();
    }

    #region UI 업데이트 메서드들 (UIManager에서 호출됨)

    /// <summary>
    /// LastMinute UI 상태 업데이트 (UIManager에서 호출)
    /// </summary>
    public void UpdateLastMinuteUI()
    {
        int currentCount = BF.Data.ToResultTicket.ticket.Get;

        if (TurnManager.Instance.TurnPlayType == ETurnPlayType.Skip)
        {
            btnLastMinute.interactable = false;
            isLastMinute = false;
            objBtnLastMinuteActive.SetActive(false);
            objBtnLastMinuteCooltime.SetActive(true);
            txtLastMinuteCooltime.gameObject.SetActive(true);
            isLastMinuteCoolTime = currentCount == 0;
        }
        else
        {
            btnLastMinute.interactable = currentCount > 0;
            isLastMinute = false;
            objBtnLastMinuteActive.SetActive(false);
            objBtnLastMinuteCooltime.SetActive(currentCount == 0);
            txtLastMinuteCooltime.gameObject.SetActive(true);
            isLastMinuteCoolTime = currentCount == 0;
        }
    }

    /// <summary>
    /// LastMinute 타이머 텍스트 업데이트 (UIManager에서 호출)
    /// </summary>
    public void UpdateLastMinuteTimerText(string timeText)
    {
        if (txtLastMinuteCooltime != null)
        {
            txtLastMinuteCooltime.text = timeText;
        }
    }

    public TextMeshProUGUI RemainText => txtLastMinuteCooltime;

    #endregion

    public void OnClickSettingButton()
    {
        GameSoundController.Instance.PlayClickNormal();
        UIManager.Instance.subPageManager.OpenSettingPage();
    }

    public void OnClickManagerInstructionPage()
    {
        GameSoundController.Instance.PlayClickNormal();
        if (TurnManager.Instance.TurnPlayType == ETurnPlayType.Skip)
        {
            UIManager.Instance.notProgressPopup.NotProgressActiveOn(NotProgressType.WarningInSkip);
        }
        else if (TurnManager.Instance.TurnPlayType == ETurnPlayType.OnlyGoal)
        {
            UIManager.Instance.notProgressPopup.NotProgressActiveOn(NotProgressType.WarningInOnlyGoal);
        }
        else if (TurnManager.Instance.InstructionCount >= 2)
        {
            UIManager.Instance.notProgressPopup.NotProgressActiveOn(NotProgressType.OverInstruction);
        }
        else
        {

            UIManager.Instance.subPageManager.OpenManagerInstructionPage();
        }
    }

}

