using UnityEngine;
using UnityEngine.UI;
using System;
using TMPro;
using BF.Data;
using DG.Tweening;
using BB;
public class GameResultPage : SubPageEvent
{
    #region 변수 

    [Header("승리 패배")]

    [SerializeField] private TextMeshProUGUI txtContestResult;
    [SerializeField] private Color WinColor;
    [SerializeField] private Color DefeatColor;
    [SerializeField] private Color DrawColor;
    [Header("UI Collect")]
    [SerializeField] private Button btnAd;


    [SerializeField] private TextMeshProUGUI txtGameMode;
    [SerializeField] private TextMeshProUGUI txtGameResult;
    [SerializeField] private TextMeshProUGUI txtBallPosseision;
    [SerializeField] private TextMeshProUGUI txtShotOnGoal;
    [SerializeField] private TextMeshProUGUI txtCorners;
    [SerializeField] private TextMeshProUGUI txtFreeKick;
    [SerializeField] private TextMeshProUGUI txtPassSuccess;
    [SerializeField] private TextMeshProUGUI txtDefenseSuccess;
    [SerializeField] private TextMeshProUGUI txtSaves;
    [SerializeField] private TextMeshProUGUI txtReward;
    [SerializeField] private TextMeshProUGUI txtRanking;
    [SerializeField] private TextMeshProUGUI txtConfirm;

    [Space]
    [SerializeField] private TextMeshProUGUI myTeamNameText;
    [SerializeField] private TextMeshProUGUI otherTeamNameText;

    [SerializeField] private GameObject imgWinObj;
    [SerializeField] private GameObject imgLoseObj;
    [SerializeField] private GameObject imgDrawObj;

    [SerializeField] private RectTransform rectTrophy;
    [SerializeField] private RectTransform rectTrophyAnchor;

    [SerializeField] private CanvasGroup cgGameModeGroup;
    [SerializeField] private CanvasGroup cgContestResultGroup;
    [SerializeField] private CanvasGroup cgHomeGroup;
    [SerializeField] private CanvasGroup cgAwayGroup;
    [SerializeField] private CanvasGroup cgScoreGroup;
    [SerializeField] private CanvasGroup cgRewardGroup;
    [SerializeField] private CanvasGroup cgButtonGroup;

    [Header("Match Reward")]
    [SerializeField] private TextMeshProUGUI txtRewardSlot1;
    [SerializeField] private TextMeshProUGUI txtRewardSlot2;
    [SerializeField] private TextMeshProUGUI txtRewardSlot3;
    [SerializeField] private TextMeshProUGUI txtRewardSlot4;
    [SerializeField] private TextMeshProUGUI txtRewardSlot5;
    [SerializeField] private TextMeshProUGUI txtRewardSlot6;
    [SerializeField] private TextMeshProUGUI txtRewardSlot7;
    [SerializeField] private TextMeshProUGUI txtRewardSlot8;
    [SerializeField] private TextMeshProUGUI txtPrevRank;
    [SerializeField] private TextMeshProUGUI txtNextRank;
    [SerializeField] private GameObject[] rankingObj;
    [SerializeField] private GameObject objRewardSlot1;
    [SerializeField] private GameObject objRewardSlot2;
    [SerializeField] private GameObject objRewardSlot3;
    [SerializeField] private GameObject objRewardSlot4;
    [SerializeField] private GameObject objRewardSlot5;
    [SerializeField] private GameObject objRewardSlot6;
    [SerializeField] private GameObject objRewardSlot7;
    [SerializeField] private GameObject objRewardSlot8;

    [SerializeField] private Image imgRewardSlot1;
    [SerializeField] private Image imgRewardSlot2;
    [SerializeField] private Image imgRewardSlot3;
    [SerializeField] private Image imgRewardSlot4;
    [SerializeField] private Image imgRewardSlot5;
    [SerializeField] private Image imgRewardSlot6;
    [SerializeField] private Image imgRewardSlot8;

    [SerializeField] private GameObject patternBonusBubble;
    [SerializeField] private GameObject vipBonusBubble;
    [SerializeField] private TextMeshProUGUI txtPatternBonusBubble;
    [SerializeField] private TextMeshProUGUI txtNotReward;
    [SerializeField] private GameObject okBtn;

    [SerializeField] private MeshRenderer trophyMesh;
    [SerializeField] private Material[] materials;
    private MatchResult matchResult;

    private Sequence animSeq;

    #endregion

    #region 프로퍼티
    public MatchResult Matchresult => matchResult;
    public GameObject OkBtn => okBtn;
    #endregion


    public void Init()
    {
        TeamManager.Instance.ClearPlayers();

        // if (GameInfo.Instance.gameType == GameType.LeagueChallenge)
        // {
        //     trophyMesh.sharedMaterial = materials[1];
        // }
        // else
        // {
        //     trophyMesh.sharedMaterial = materials[0];
        // }
        objRewardSlot1.SetActive(false);
        objRewardSlot2.SetActive(false);
        objRewardSlot3.SetActive(false);
        objRewardSlot4.SetActive(false);
        objRewardSlot5.SetActive(false);
        objRewardSlot6.SetActive(false);
        objRewardSlot7.SetActive(false);
        objRewardSlot8.SetActive(false);
        if (GameInfo.Instance.gameType == GameType.PrimeLeague)
        {
            RankingObjActive(false);
            objRewardSlot1.SetActive(ArenaResult.rewardMoney != 0);
            objRewardSlot2.SetActive(ArenaResult.rewardExp != 0);
            objRewardSlot3.SetActive(ArenaResult.rewardBP != 0);
            objRewardSlot4.SetActive(matchResult.GetResult == GameResult.Win);
            objRewardSlot5.SetActive(ArenaResult.rewardPatternBonus != 0);
            objRewardSlot6.SetActive(ArenaResult.rewardGuildPoint != 0);
            objRewardSlot7.SetActive(ArenaResult.rewardCash != 0);

            imgRewardSlot1.sprite = GameInfo.Property.spriteProperty.DollarSprite[0];
            imgRewardSlot2.sprite = GameInfo.Property.spriteProperty.ExpSprite;
            imgRewardSlot3.sprite = GameInfo.Property.spriteProperty.BpSprite;
            imgRewardSlot4.sprite = GameInfo.Property.spriteProperty.TropySprite;
            imgRewardSlot5.sprite = GameInfo.Property.spriteProperty.DollarSprite[0];
            imgRewardSlot6.sprite = GameInfo.Property.spriteProperty.GoldSprite[0];


            txtNotReward.gameObject.SetActive(false);
            txtRewardSlot1.text = ArenaResult.rewardMoney.ToString();
            txtRewardSlot2.text = ArenaResult.rewardExp.ToString();
            txtRewardSlot3.text = ArenaResult.rewardBP.ToString();
            txtRewardSlot4.text = ArenaResult.obtain.ToString();
            txtRewardSlot5.text = ArenaResult.rewardPatternBonus.ToString();
            txtRewardSlot6.text = ArenaResult.rewardGuildPoint.ToString();
            txtRewardSlot7.text = ArenaResult.rewardCash.ToString();
            UIManager.Instance.playPage.mainPage.guidemission.GuideMissionIncrease(BF.Data.GuideMissionType.PlayArena);
            bool isLeagueChallengeActive = UIManager.Instance.IsLeagueChallengeStageActive(1);
            bool isArenaActive = Arena.playCountToday > 0;
            patternBonusBubble.SetActive(ArenaResult.rewardPatternBonus > 0 && (isLeagueChallengeActive || isArenaActive));

            vipBonusBubble.transform.SetParent(imgRewardSlot3.transform);
            vipBonusBubble.SetActive(GameInfo.Instance.vipFlag.HasFlag(VIPFlag.VIP));

            UserInfo.PlayCount++;
            UserInfo.AllPlayCount++;
        }
        else if (GameInfo.Instance.gameType == GameType.Friendly)
        {
            RankingObjActive(false);
            txtNotReward.gameObject.SetActive(false);
            objRewardSlot1.SetActive(FriendlyGameResult.rewardMoney != 0);
            objRewardSlot2.SetActive(false);
            objRewardSlot3.SetActive(false);
            objRewardSlot4.SetActive(false);
            objRewardSlot5.SetActive(false);
            objRewardSlot6.SetActive(false);
            objRewardSlot7.SetActive(false);
            imgRewardSlot1.sprite = GameInfo.Property.spriteProperty.DollarSprite[0];
            txtRewardSlot1.text = FriendlyGameResult.rewardMoney.ToString();

            if (GameInfo.Instance.gameType == GameType.Friendly)
                UIManager.Instance.playPage.mainPage.guidemission.GuideMissionIncrease(BF.Data.GuideMissionType.PlayFriendlyGame);
        }
        else if (GameInfo.Instance.gameType == GameType.GuildFriendly)
        {
            RankingObjActive(false);
            txtNotReward.gameObject.SetActive(true);
            objRewardSlot1.SetActive(false);
            objRewardSlot2.SetActive(false);
            objRewardSlot3.SetActive(false);
            objRewardSlot4.SetActive(false);
            objRewardSlot5.SetActive(false);
            objRewardSlot6.SetActive(false);
            objRewardSlot7.SetActive(false);
        }
        else if (GameInfo.Instance.gameType == GameType.GuildBossFight
        || GameInfo.Instance.gameType == GameType.GuildFreeMatch)
        {
            RankingObjActive(false);
            txtNotReward.gameObject.SetActive(false);

            var guildWarResult = GuildWar.gameResult;
            objRewardSlot1.SetActive(guildWarResult.rewardMoney != 0);
            objRewardSlot2.SetActive(guildWarResult.rewardExp != 0);
            objRewardSlot3.SetActive(guildWarResult.rewardCash != 0);
            objRewardSlot4.SetActive(guildWarResult.rewardBP != 0);
            objRewardSlot5.SetActive(false);
            objRewardSlot6.SetActive(false);
            objRewardSlot7.SetActive(false);
            objRewardSlot8.SetActive(guildWarResult.point != 0);

            imgRewardSlot1.sprite = GameInfo.Property.spriteProperty.DollarSprite[0];
            imgRewardSlot2.sprite = GameInfo.Property.spriteProperty.ExpSprite;
            imgRewardSlot3.sprite = GameInfo.Property.spriteProperty.GoldSprite[0];
            imgRewardSlot4.sprite = GameInfo.Property.spriteProperty.BpSprite;

            imgRewardSlot8.sprite = GameInfo.Property.spriteProperty.GuildPointIcon;
            txtRewardSlot1.text = guildWarResult.rewardMoney.ToString();
            txtRewardSlot2.text = guildWarResult.rewardExp.ToString();
            txtRewardSlot3.text = guildWarResult.rewardCash.ToString();
            txtRewardSlot4.text = guildWarResult.rewardBP.ToString();
            txtRewardSlot8.text = guildWarResult.point.ToString();
        }
        else if (GameInfo.Instance.gameType == GameType.P2League)
        {
            RankingObjActive(false);
            txtNotReward.gameObject.SetActive(false);
            objRewardSlot1.SetActive(P2LeagueInfo.gameResult.rewardMoney != 0);
            objRewardSlot2.SetActive(P2LeagueInfo.gameResult.rewardExp != 0);
            objRewardSlot3.SetActive(false);
            objRewardSlot4.SetActive(false);
            objRewardSlot5.SetActive(false);
            objRewardSlot6.SetActive(false);
            objRewardSlot7.SetActive(false);
            imgRewardSlot1.sprite = GameInfo.Property.spriteProperty.DollarSprite[0];
            imgRewardSlot2.sprite = GameInfo.Property.spriteProperty.ExpSprite;

            txtRewardSlot1.text = P2LeagueInfo.gameResult.rewardMoney.ToString();
            txtRewardSlot2.text = P2LeagueInfo.gameResult.rewardExp.ToString();
        }
        else if (GameInfo.Instance.gameType == GameType.LeagueChallenge)
        {
            RankingObjActive(false);
            txtNotReward.gameObject.SetActive(false);

            objRewardSlot1.SetActive(LeagueGameResult.rewardMoney != 0);
            objRewardSlot2.SetActive(LeagueGameResult.rewardCash != 0);
            objRewardSlot3.SetActive(LeagueGameResult.rewardExp != 0);
            objRewardSlot4.SetActive(LeagueGameResult.rewardBP > 0);
            objRewardSlot5.SetActive(LeagueGameResult.rewardPatternBonus != 0);
            objRewardSlot6.SetActive(false);
            objRewardSlot7.SetActive(false);
            patternBonusBubble.SetActive(objRewardSlot5.activeSelf);

            imgRewardSlot1.sprite = GameInfo.Property.spriteProperty.DollarSprite[0];
            imgRewardSlot2.sprite = GameInfo.Property.spriteProperty.GoldSprite[0];
            imgRewardSlot3.sprite = GameInfo.Property.spriteProperty.ExpSprite;
            imgRewardSlot4.sprite = GameInfo.Property.spriteProperty.BpSprite;
            imgRewardSlot5.sprite = GameInfo.Property.spriteProperty.DollarSprite[0];

            txtNotReward.gameObject.SetActive(false);
            txtRewardSlot1.text = LeagueGameResult.rewardMoney.ToString();
            txtRewardSlot2.text = LeagueGameResult.rewardCash.ToString();
            txtRewardSlot3.text = LeagueGameResult.rewardExp.ToString();
            txtRewardSlot4.text = LeagueGameResult.rewardBP.ToString();
            txtRewardSlot5.text = LeagueGameResult.rewardPatternBonus.ToString();

            GameInfo.Instance.vipFlag = VIPPage.GetVIPFlag();

            vipBonusBubble.transform.SetParent(imgRewardSlot4.transform);
            vipBonusBubble.SetActive(GameInfo.Instance.vipFlag.HasFlag(VIPFlag.VIP));

            UserInfo.AllPlayCount++;
        }
        else
        {
            BF.Http.League.GetRanking((err, result) =>
            {
                if ((err > 0))
                {
                    Debug.LogError("[BF.Http] GetRanking Error : " + err);
                }
                switch (GameInfo.Instance.gameType)
                {
                    case GameType.Regular:
                        {
                            RankingObjActive(true);
                            objRewardSlot1.SetActive(LeagueGameResult.rewardMoney != 0);
                            objRewardSlot2.SetActive(LeagueGameResult.rewardCash != 0);
                            objRewardSlot3.SetActive(LeagueGameResult.rewardExp != 0);
                            objRewardSlot4.SetActive(LeagueGameResult.obtainTrophy > 0);
                            objRewardSlot5.SetActive(LeagueGameResult.rewardPatternBonus != 0);
                            objRewardSlot6.SetActive(LeagueGameResult.rewardGuildPoint != 0);
                            objRewardSlot7.SetActive(false);
                            patternBonusBubble.SetActive(objRewardSlot5.activeSelf);

                            imgRewardSlot1.sprite = GameInfo.Property.spriteProperty.DollarSprite[0];
                            imgRewardSlot2.sprite = GameInfo.Property.spriteProperty.GoldSprite[0];
                            imgRewardSlot3.sprite = GameInfo.Property.spriteProperty.ExpSprite;
                            imgRewardSlot4.sprite = GameInfo.Property.spriteProperty.TropySprite;
                            imgRewardSlot5.sprite = GameInfo.Property.spriteProperty.DollarSprite[0];

                            txtNotReward.gameObject.SetActive(false);
                            txtRewardSlot1.text = LeagueGameResult.rewardMoney.ToString();
                            txtRewardSlot2.text = LeagueGameResult.rewardCash.ToString();
                            txtRewardSlot3.text = LeagueGameResult.rewardExp.ToString();
                            txtRewardSlot4.text = LeagueGameResult.obtainTrophy.ToString();
                            txtRewardSlot5.text = LeagueGameResult.rewardPatternBonus.ToString();
                            txtRewardSlot6.text = LeagueGameResult.rewardGuildPoint.ToString();
                            txtPrevRank.text = TeamManager.Instance.userPrevRank.ToString();
                            txtNextRank.text = LeagueRanking.ranking.myRank.ToString();
                            UIManager.Instance.playPage.mainPage.guidemission.GuideMissionIncrease(BF.Data.GuideMissionType.PlayRegularGame);
                            UserInfo.PlayCount++;
                            UserInfo.AllPlayCount++;
                        }
                        break;
                    default:
                        {
                            RankingObjActive(false);
                            objRewardSlot1.SetActive(LeagueGameResult.rewardCash != 0);
                            objRewardSlot2.SetActive(LeagueGameResult.rewardMoney != 0);
                            objRewardSlot3.SetActive(LeagueGameResult.rewardExp != 0);
                            objRewardSlot4.SetActive(false);
                            objRewardSlot6.SetActive(false);
                            objRewardSlot7.SetActive(false);
                            imgRewardSlot1.sprite = GameInfo.Property.spriteProperty.DollarSprite[0];
                            imgRewardSlot2.sprite = GameInfo.Property.spriteProperty.GoldSprite[0];
                            imgRewardSlot3.sprite = GameInfo.Property.spriteProperty.ExpSprite;
                            txtNotReward.gameObject.SetActive(false);
                            txtRewardSlot1.text = LeagueGameResult.rewardMoney.ToString();
                            txtRewardSlot2.text = LeagueGameResult.rewardCash.ToString();
                            txtRewardSlot3.text = LeagueGameResult.rewardExp.ToString();
                        }
                        break;
                }
            });
        }

        bool isAdBtnInteractable = GameInfo.GameResultAd <= 3 && GameInfo.Instance.gameType != GameType.Friendly && GameInfo.Instance.gameType != GameType.P2League;

        bool isAdBtnActive = GameInfo.Instance.gameType == GameType.GuildFriendly || GameInfo.Instance.gameType == GameType.GuildBossFight || GameInfo.Instance.gameType == GameType.GuildFreeMatch;

        TextInit();
        NameTextUpdate();
        OnDisableAdBtn(isAdBtnInteractable);
        OnActiveAdBtn(!isAdBtnActive);
        //WinResultGetReward();
        ShowResultAnimation();
        //GetTutoPrimeResultStart();
    }

    public void UpdateResultItem()
    {
        if (GameInfo.Instance.gameType == GameType.PrimeLeague)
        {
            dcUtil.DelayCallbackUnscaledTime(0.5f, () =>
            {
                if (ArenaResult.rewardMoney > 0)
                {
                    UIManager.Instance.topBanner.IncreaseDollar((ulong)ArenaResult.rewardMoney);
                    UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, objRewardSlot1.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                }

                if (ArenaResult.rewardExp > 0)
                    UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Exp, objRewardSlot2.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);

                if (ArenaResult.rewardPatternBonus > 0)
                {
                    UIManager.Instance.topBanner.IncreaseDollar((ulong)ArenaResult.rewardPatternBonus);
                    UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, objRewardSlot5.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                }
            });

        }
        else if (GameInfo.Instance.gameType == GameType.Friendly)
        {
            dcUtil.DelayCallbackUnscaledTime(0.5f, () =>
            {

                if (FriendlyGameResult.rewardMoney > 0)
                {
                    UIManager.Instance.topBanner.IncreaseDollar((ulong)FriendlyGameResult.rewardMoney);
                    UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, objRewardSlot1.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                }
            });
        }
        else if (GameInfo.Instance.gameType == GameType.P2League)
        {
            dcUtil.DelayCallbackUnscaledTime(0.5f, () =>
            {

                if (P2LeagueInfo.gameResult.rewardMoney > 0)
                {
                    UIManager.Instance.topBanner.IncreaseDollar((ulong)P2LeagueInfo.gameResult.rewardMoney);
                    UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, objRewardSlot1.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                }

                if (P2LeagueInfo.gameResult.rewardExp > 0)
                {
                    UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Exp, objRewardSlot2.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                }
            });
        }
        else if (GameInfo.Instance.gameType == GameType.LeagueChallenge)
        {
            dcUtil.DelayCallbackUnscaledTime(0.5f, () =>
            {
                if (UIManager.Instance.playPage.leagueChallengePage.isWin)
                {
                    if (LeagueGameResult.rewardCash > 0)
                    {
                        UIManager.Instance.topBanner.IncreaseGold((ulong)LeagueGameResult.rewardCash);
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Gold, objRewardSlot2.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                    }

                    if (LeagueGameResult.rewardMoney > 0)
                    {
                        UIManager.Instance.topBanner.IncreaseDollar((ulong)LeagueGameResult.rewardMoney);
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, objRewardSlot1.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                    }

                    if (LeagueGameResult.rewardExp > 0)
                    {
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Exp, objRewardSlot3.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                    }

                    if (LeagueGameResult.rewardPatternBonus > 0)
                    {
                        UIManager.Instance.topBanner.IncreaseDollar((ulong)LeagueGameResult.rewardPatternBonus);
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, objRewardSlot5.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                    }
                    // var data = LeagueChallengeData.Get(TeamManager.Instance.leagueChallengeStageId);
                    // if (data.REWARD_TYPE == 1)
                    // {
                    //     UIManager.Instance.topBanner.IncreaseDollar((ulong)data.REWARD);
                    //     UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, objRewardSlot1.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                    // }
                    // else if (data.REWARD_TYPE == 2)
                    // {
                    //     UIManager.Instance.topBanner.IncreaseGold((ulong)data.REWARD);
                    //     UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Gold, objRewardSlot1.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                    // }
                }
            });
        }
        else
        {
            dcUtil.DelayCallbackUnscaledTime(0.5f, () =>
            {

                if (LeagueGameResult.rewardCash > 0)
                {
                    UIManager.Instance.topBanner.IncreaseGold((ulong)LeagueGameResult.rewardCash);
                    UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Gold, objRewardSlot2.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                }

                if (LeagueGameResult.rewardMoney > 0)
                {
                    UIManager.Instance.topBanner.IncreaseDollar((ulong)LeagueGameResult.rewardMoney);
                    UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, objRewardSlot1.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                }

                if (LeagueGameResult.rewardExp > 0)
                {
                    UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Exp, objRewardSlot3.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                }

                if (LeagueGameResult.rewardPatternBonus > 0)
                {
                    UIManager.Instance.topBanner.IncreaseDollar((ulong)LeagueGameResult.rewardPatternBonus);
                    UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, objRewardSlot5.GetComponent<RectTransform>().transform.position, bUpdateTarget: true);
                }
            });
        }
    }


    /// <summary>
    /// 정규게임, 컵대회 txtGameMode 기본 모드로 설정 아래 GameMode함수 수정후 적용 해주세요.
    /// txtLeague와 txtGroup은 서버에서 정보를 받아와 채워주세요.
    /// </summary>
    private void TextInit()
    {
        ContestResult();

        GameMode();
        txtGameResult.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_RESULT_GAMERESULT");
        txtBallPosseision.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_RESULT_BALLPOSSESSION");
        txtShotOnGoal.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_RESULT_SHOTONTARGET");
        txtCorners.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_RESULT_CORNERS");
        txtFreeKick.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_RESULT_FREEKICK");
        txtPassSuccess.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_RESULT_PASSSUCCESS");
        txtDefenseSuccess.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_RESULT_DEFFENSESUCCESS");
        txtSaves.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_RESULT_SAVES");
        txtReward.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_RESULT_REWARD");
        txtRanking.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_RESULT_RANKING");
        txtConfirm.text = dcJsonTable.getLocalData("Common_Lang", "CONFIRM");
        txtPatternBonusBubble.text = dcJsonTable.getLocalData("Ingame_Lang", "UI_PATTERN_SUCCESS_BONUS");
        txtNotReward.text = dcJsonTable.getLocalData("Main_Lang", "GUILD_TITLE_74");
    }

    private void NameTextUpdate()
    {
        myTeamNameText.text = TeamManager.Instance.HomeTeamName;
        otherTeamNameText.text = TeamManager.Instance.AwayTeamName;
    }

    /// <summary>
    /// 승리 했다면 패배했다면 ->  색깔 변경시켜주기.
    /// </summary>

    private void ContestResult()
    {
        GameResult result = matchResult.GetResult;

        imgWinObj.SetActive(result == GameResult.Win);
        imgLoseObj.SetActive(result == GameResult.Lose);
        imgDrawObj.SetActive(result == GameResult.Draw);

        if (!TurnManager.Instance.isTurnTest)
            UIManager.Instance.shopPage.ShopPackage.PiggyReflectFill();

        return;
    }

    private void GameMode()
    {
        string textKey = GameInfo.Instance.gameType switch
        {
            GameType.Regular => "UI_BTN_REGULARGAME",
            GameType.Friendly => "UI_BTN_FRIENDLYMATCH",
            GameType.LeagueCup => "UI_BTN_CUPTORNAMENT",
            GameType.Playoff => "INFOTEXT_PO",
            GameType.PrimeLeague => "PRIME_LEAGUE_TITLE",
            GameType.GuildFriendly => "GUILD_TITLE_65",
            GameType.GuildBossFight => "GUILD_FIGHT_TITLE_01",
            GameType.GuildFreeMatch => "GUILD_FIGHT_TITLE_02",
            GameType.P2League => "UI_BTN_P2League",
            GameType.LeagueChallenge => "UI_LEAGUECHALLENGE_NAME",
            _ => throw new ArgumentOutOfRangeException($"정해지지 않은 gameType: {GameInfo.Instance.gameType}")
        };

        txtGameMode.text = dcJsonTable.getLocalData("Main_Lang", textKey);
    }
    private void RankingObjActive(bool isActive)
    {
        foreach (var ranking in rankingObj)
            ranking.SetActive(isActive);
    }


    private void WinResultGetReward()
    {
        if (!TurnManager.Instance.isTurnTest)
        {
            if (GameInfo.Instance.gameType == GameType.Regular || GameInfo.Instance.gameType == GameType.PrimeLeague
            || GameInfo.Instance.gameType == GameType.LeagueChallenge)
            {
                // if(matchResult.GetResult == GameResult.Win){
                BF.Http.League.GetBoxReward((err, result) =>
                {
                    if (err > 0) return;
                });
                // }
            }

        }
    }

    private void GetTutoResultStart()
    {
        UIManager.Instance.tutorialController.GetTutoResultPage();
        UIManager.Instance.tutorialController.GetTutoSecondGameResultPage();
    }

    public void GetJudgeOpenBox()
    {
        // if(GameInfo.Instance.gameType == GameType.PrimeLeague || )
    }


    public void OnClickResultOKButton()
    {
        GameSoundController.Instance.PlayClickNormal();

        if (patternBonusBubble.activeSelf) patternBonusBubble.SetActive(false);

        if (TurnManager.Instance.isTurnTest)
        {
            UIManager.Instance.MovePage(PlayPageFlow.ResultStat);
            return;
        }

        if (GameInfo.Instance.gameType == GameType.PrimeLeague || GameInfo.Instance.gameType == GameType.LeagueChallenge)
        {
            BF.Http.League.GetBoxReward((err, result) =>
            {
                if (err > 0) return;
                if (GameInfo.Instance.gameType == GameType.PrimeLeague)
                {
                    if (BF.Data.LeagueGameResult.boxReward && BF.Data.Reward.SetNextBoxReward())
                    {
                        UIManager.Instance.subPageManager.OpenOpenRewardpage();
                        return;
                    }
                }
                else if (GameInfo.Instance.gameType == GameType.LeagueChallenge)
                {
                    if (BF.Data.LeagueGameResult.boxReward && BF.Data.Reward.SetNextBoxReward())
                    {
                        UIManager.Instance.subPageManager.OpenOpenRewardpage();
                        return;
                    }
                }
            });
        }
        else
        {
            UIManager.Instance.MovePage(PlayPageFlow.ResultStat);
            GetTutoResultStat();
        }
    }

    public void OnClickGainWinStreakReward()
    {
        if (GameInfo.Instance.gameType == GameType.PrimeLeague &&
                        BF.Data.Arena.winStreak.IsComplete == false && BF.Data.Arena.winStreak.winStreak >= BF.Data.Arena.winStreak.table[BF.Data.Arena.winStreak.winStreakLevel - 1].winCount)
        {
            BF.Http.Arena.GainWinStreakReward((err, result) =>
            {
                if (err > 0)
                {
                    Debug.LogError("GainWinStreakReward Error");
                    UIManager.Instance.MovePage(PlayPageFlow.ResultStat);
                }
                else
                {
                    var subPage = UIManager.Instance.subPageManager.ShowSubPage<WinStreakRewardPage>();
                    subPage.SetCallback(() =>
                    {
                        if (BF.Data.Arena.winStreak.table[BF.Data.Arena.winStreak.winStreakLevel - 2].rewardInfo.type != BF.Data.RewardType.Gold)
                        {
                            int price = BF.Data.Shop.equipmentTable[1].price;
                            UIManager.Instance.shopPage.ShopDraft.OpenDrawPack(
                                BB.EPackType.EliteFull, BB.EFreePackType.None, price, price, true, null,
                                () =>
                                {
                                    subPage.OnClose();
                                    UIManager.Instance.MovePage(PlayPageFlow.ResultStat);
                                });
                        }
                        else
                        {
                            subPage.OnClose();
                            UIManager.Instance.MovePage(PlayPageFlow.ResultStat);
                        }
                    });
                }
            });
        }
    }

    public void EnlargeAndShrinkItems()
    {
        var seq = DOTween.Sequence();
        seq.AppendInterval(0.3f);
        seq.Append(imgRewardSlot1.transform.DOScale(Vector3.one * 1.15f, 0.6f));
        seq.Join(imgRewardSlot2.transform.DOScale(Vector3.one * 1.15f, 0.6f));
        seq.Join(imgRewardSlot3.transform.DOScale(Vector3.one * 1.15f, 0.6f));
        seq.Join(imgRewardSlot5.transform.DOScale(Vector3.one * 1.15f, 0.6f));
        seq.AppendCallback(() =>
        {
            if (GameInfo.Instance.gameType == GameType.PrimeLeague)
            {
                txtRewardSlot1.text = $"{ArenaResult.rewardMoney * 2}";
                txtRewardSlot2.text = $"{ArenaResult.rewardExp * 2}";
                txtRewardSlot3.text = $"{ArenaResult.rewardBP * 2}";
                txtRewardSlot5.text = $"{ArenaResult.rewardPatternBonus * 2}";
            }
            else
            {
                txtRewardSlot1.text = $"{BF.Data.LeagueGameResult.rewardMoney * 2}";
                txtRewardSlot2.text = $"{BF.Data.LeagueGameResult.rewardCash * 2}";
                txtRewardSlot3.text = $"{BF.Data.LeagueGameResult.rewardExp * 2}";
                txtRewardSlot5.text = $"{LeagueGameResult.rewardPatternBonus * 2}";

            }
        });
        seq.Append(imgRewardSlot1.transform.DOScale(Vector3.one * 1f, 0.3f));
        seq.Join(imgRewardSlot2.transform.DOScale(Vector3.one * 1f, 0.3f));
        seq.Join(imgRewardSlot3.transform.DOScale(Vector3.one * 1f, 0.3f));
        seq.Join(imgRewardSlot4.transform.DOScale(Vector3.one * 1f, 0.3f));
        seq.Join(imgRewardSlot5.transform.DOScale(Vector3.one * 1f, 0.3f));
        seq.AppendCallback(() =>
        {

            UIManager.Instance.topBanner.SetGold();
            UIManager.Instance.topBanner.SetDollarText();

            dcUtil.DelayCallback(0.5f, () =>
            {

                if (GameInfo.Instance.gameType == GameType.PrimeLeague)
                {
                    //money exp bp
                    if (ArenaResult.rewardMoney > 0)
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, imgRewardSlot1.transform.position);
                    if (ArenaResult.rewardExp > 0)
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Exp, imgRewardSlot2.transform.position);
                    if (ArenaResult.rewardPatternBonus > 0)
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, imgRewardSlot5.transform.position);
                }
                else
                {
                    if (BF.Data.LeagueGameResult.rewardMoney > 0)
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, imgRewardSlot1.transform.position);
                    if (BF.Data.LeagueGameResult.rewardCash > 0)
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Gold, imgRewardSlot2.transform.position);
                    if (BF.Data.LeagueGameResult.rewardExp > 0)
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Exp, imgRewardSlot3.transform.position);
                    if (LeagueGameResult.rewardPatternBonus > 0)
                        UIManager.Instance.topBanner.AnimationGet(BF.Data.RewardType.Dollar, imgRewardSlot5.transform.position);
                }


            });
        });

    }
    public void GetTutoResultStat()
    {
        UIManager.Instance.tutorialController.GetTutoResultStatPage();
        UIManager.Instance.tutorialController.GetTutoSecondGameResultStatPage();
    }

    private void OnDisableAdBtn(bool isActive)
    {
        btnAd.interactable = isActive;
    }

    private void OnActiveAdBtn(bool isActive)
    {
        btnAd.gameObject.SetActive(isActive);
    }

    public void SetMatchResult(MatchResult result) => matchResult = result;

    public void OnClickAdButton()
    {
        GameSoundController.Instance.PlayClickNormal();
        OnDisableAdBtn(false);

        string key = GameInfo.Instance.gameType switch
        {
            GameType.Regular => BF.Data.LeagueGameResult.rewardTwiceKey,
            GameType.PrimeLeague => BF.Data.ArenaResult.rewardTwiceKey,
            GameType.GuildBossFight => BF.Data.GuildWar.gameResult.rewardTwiceKey,
            GameType.GuildFreeMatch => BF.Data.GuildWar.gameResult.rewardTwiceKey,
            _ => BF.Data.LeagueGameResult.rewardTwiceKey,
        };

        UIManager.Instance.WatchAd(() =>
        {
            BF.Http.AdReward.GetTwiceReward(key, (err, data) =>
            {
                if (err > 0)
                    return;
                GameInfo.GameResultAd++;
                EnlargeAndShrinkItems();
                switch (GameInfo.Instance.gameType)
                {
                    default:
                    case GameType.Regular: GameInfo.LogEvent("IAA_2X_REGULARREWARD", LogEventType.Normal); break;
                    case GameType.PrimeLeague: GameInfo.LogEvent("IAA_2X_PRIMECUPREWARD", LogEventType.Normal); break;
                }
            });
        });
    }

    #region 연출

    private const float teamGroupAnimStartPosX = 500;
    private const float teamGroupAnimEndPosX = 340;
    private const float scoreGroupAnimStartPosY = 0;
    private const float scoreGroupAnimEndPosY = 50;
    private const float rewardGroupAnimStartPosY = 280;
    private const float rewardGroupAnimEndPosY = 330;
    private const float buttonGroupAnimStartPosY = 50;
    private const float buttonGroupAnimEndPosY = 100;
    private const float gameModeGroupAnimStartPosY = 315;
    private const float gameModeGroupAnimEndPosY = 365;
    private const float contestResultGroupAnimStartPosY = 75;
    private const float contestResultGroupAnimEndPosY = 125;

    private void ShowResultAnimation()
    {
        animSeq?.Kill();
        animSeq = DOTween.Sequence();

        cgHomeGroup.alpha = 0;
        cgAwayGroup.alpha = 0;
        cgScoreGroup.alpha = 0;
        cgRewardGroup.alpha = 0;
        cgButtonGroup.alpha = 0;
        cgGameModeGroup.alpha = 0;
        cgContestResultGroup.alpha = 0;

        cgGameModeGroup.gameObject.SetActive(false);
        cgContestResultGroup.gameObject.SetActive(false);

        rectTrophy.anchoredPosition = new Vector2(0, 0);

        cgButtonGroup.blocksRaycasts = false;

        RectTransform homeGroupRect = cgHomeGroup.GetComponent<RectTransform>();
        RectTransform awayGroupRect = cgAwayGroup.GetComponent<RectTransform>();
        RectTransform scoreGroupRect = cgScoreGroup.GetComponent<RectTransform>();
        RectTransform rewardGroupRect = cgRewardGroup.GetComponent<RectTransform>();
        RectTransform buttonGroupRect = cgButtonGroup.GetComponent<RectTransform>();
        RectTransform gameModeGroupRect = cgGameModeGroup.GetComponent<RectTransform>();
        RectTransform contestResultGroupRect = cgContestResultGroup.GetComponent<RectTransform>();

        homeGroupRect.anchoredPosition = new Vector2(-teamGroupAnimStartPosX, homeGroupRect.anchoredPosition.y);
        awayGroupRect.anchoredPosition = new Vector2(teamGroupAnimStartPosX, awayGroupRect.anchoredPosition.y);
        scoreGroupRect.anchoredPosition = new Vector2(scoreGroupRect.anchoredPosition.x, scoreGroupAnimStartPosY);
        rewardGroupRect.anchoredPosition = new Vector2(rewardGroupRect.anchoredPosition.x, rewardGroupAnimStartPosY);
        buttonGroupRect.anchoredPosition = new Vector2(buttonGroupRect.anchoredPosition.x, buttonGroupAnimStartPosY);
        gameModeGroupRect.anchoredPosition = new Vector2(gameModeGroupRect.anchoredPosition.x, gameModeGroupAnimStartPosY);
        contestResultGroupRect.anchoredPosition = new Vector2(contestResultGroupRect.anchoredPosition.x, contestResultGroupAnimStartPosY);

        float aspect = 720f / 1280f;
        float startHeight = Screen.height;
        float targetHeight = rectTrophyAnchor.rect.height;

        float startWith = startHeight * aspect;
        float targetWith = targetHeight * aspect;

        rectTrophy.sizeDelta = new Vector2(startWith, startHeight);
        animSeq.Append(rectTrophy.DOSizeDelta(new Vector2(targetWith, targetHeight), 0.5f));
        // Screen.Height - 970
        animSeq.Append(rectTrophy.DOMove(rectTrophyAnchor.position, 0.5f));

        animSeq.Append(cgGameModeGroup.DOFade(1, 0.25f));
        animSeq.Join(gameModeGroupRect.DOAnchorPosY(gameModeGroupAnimEndPosY, 0.25f));
        animSeq.JoinCallback(() =>
        {
            cgGameModeGroup.gameObject.SetActive(true);
        });
        animSeq.AppendInterval(0.75f);
        animSeq.Append(cgContestResultGroup.DOFade(1, 0.25f));
        animSeq.Join(contestResultGroupRect.DOAnchorPosY(contestResultGroupAnimEndPosY, 0.25f));
        animSeq.JoinCallback(() =>
        {
            cgContestResultGroup.gameObject.SetActive(true);
            if (matchResult.GetResult == GameResult.Win)
            {
                // Confetti 이펙트
            }
        });
        animSeq.AppendInterval(0.25f);

        animSeq.Append(cgHomeGroup.DOFade(1, 0.5f));
        animSeq.Join(cgAwayGroup.DOFade(1, 0.5f));
        animSeq.Join(homeGroupRect.DOAnchorPosX(-teamGroupAnimEndPosX, 0.5f));
        animSeq.Join(awayGroupRect.DOAnchorPosX(teamGroupAnimEndPosX, 0.5f));

        animSeq.Append(cgScoreGroup.DOFade(1, 0.5f));
        animSeq.Join(scoreGroupRect.DOAnchorPosY(scoreGroupAnimEndPosY, 0.5f));

        animSeq.Append(cgRewardGroup.DOFade(1, 0.5f));
        animSeq.Join(rewardGroupRect.DOAnchorPosY(rewardGroupAnimEndPosY, 0.5f));
        animSeq.Join(cgButtonGroup.DOFade(1, 0.5f));
        animSeq.Join(buttonGroupRect.DOAnchorPosY(buttonGroupAnimEndPosY, 0.5f));
        animSeq.AppendCallback(() =>
        {
            UpdateResultItem();
            GetTutoResultStart();


            cgButtonGroup.blocksRaycasts = true;
        });

        animSeq.Play();
        animSeq.SetUpdate(true);
    }
    #endregion
}
