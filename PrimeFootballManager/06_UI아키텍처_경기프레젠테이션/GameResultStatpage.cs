using BF.Data;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class GameResultStatpage : SubPageEvent
{
    #region 변수
    [Header("팀변경")]
    [SerializeField] private bool bTeamMain;
    [SerializeField] private GameObject MainTeamPage;
    [SerializeField] private GameObject SubTeamPage;
    [SerializeField] private List<LineUpCharacterBox> MainPlayerList;
    [SerializeField] private List<LineUpCharacterBox> SubPlayerList;

    [Header("Formation")]
    [SerializeField] private List<GameObject> formationInfos;

    [Header("Transition NextTeam")]
    [SerializeField] private GameObject transition_OppTeam;
    [SerializeField] private Image OppTeamColor;
    [SerializeField] private Image[] OppEmblem;
    [SerializeField] private TextMeshProUGUI txtNextGame;
    [Header("Transition Title")]
    [SerializeField] private GameObject transition_Title;


    #endregion
    #region 프로퍼티

    public GameObject Transition_Opp => transition_OppTeam;
    public GameObject Transition_Title => transition_Title;
    #endregion

    private void Start()
    {
        dcUtil.SetAllTextWithLang(gameObject);

    }

    public void OnEnable()
    {
     
            bTeamMain = true;
            ShowTeampage(MainTeamPage, SubTeamPage);
            InitMainTeam();
            Debug.Log("Main Team Selected");
       
    }

    private void ShowTeampage(GameObject teamPageToShow, GameObject teamPageToHide)
    {
        teamPageToShow.SetActive(true);
        teamPageToHide.SetActive(false);
        InitMainTeam();
    }

    private void InitMainTeam()
    {
        foreach (var player in MainPlayerList)
        {
            player.InitCardChracter();
        }

        FormationType currentType = (FormationType)BF.Data.DeckPreset.deck.formation;
        var players = TeamManager.Instance.UserPlayers;




        for (int i = 0; i < players.Count; i++)
        {
            var player = players[i];
            var target = MainPlayerList[i];
            RectTransform rect = MainPlayerList[i].transform as RectTransform;
            var level = PlayerList.Get(player.stat.ID).level;

            rect.anchoredPosition = formationInfos[(int)(currentType - 1)].transform.GetChild(i).GetComponent<RectTransform>().anchoredPosition;
            target.SetCardCharacterInResult(player.stat.PlayerLocalizeName, player.stat.ID, Account.emblem - 1, player.MatchRating, player.formationPos, player.stat.GRADE, level, player.goalCount > 0, false);
      
    
        }
    }

    private void InitSubTeam()
    {
        InitMainTeam();

        FormationType currentType = (FormationType)BF.Data.DeckPreset.deck.formation;
        var subs = TeamManager.Instance.UserSubstitutes;

        for (int i = 0; i < subs.Count; i++)
        {
            var player = subs[i];
            if(!ChainSimulator.Instance.homeShiftInstances.Contains(ChainSimulator.Instance.homeShiftInstances.Find(x => x.inPlayer == player)))
            {
                continue;
            }

            int index = ChainSimulator.Instance.homeShiftInstances.FindIndex(x => x.inPlayer == player);
            var temp = ChainSimulator.Instance.homeShiftInstances[index];
            int subIndex = TeamManager.Instance.UserPlayers.FindIndex(x => x == temp.outPlayer);

            var target = MainPlayerList[subIndex];
            RectTransform rect = MainPlayerList[subIndex].transform as RectTransform;

            rect.anchoredPosition = formationInfos[(int)(currentType - 1)].transform.GetChild(subIndex).GetComponent<RectTransform>().anchoredPosition;
            var level = PlayerList.Get(player.stat.ID).level;

            target.SetCardCharacterInResult(player.stat.PlayerLocalizeName,
                player.stat.ID,
                Account.emblem - 1,
                player.MatchRating,
                player.formationPos,
                player.stat.GRADE,
                level,
                player.goalCount > 0,
                false);


        }
    }


    public void TransitionEvent()
    {

        switch (GameInfo.Instance.gameType)
        {
            case GameType.Regular:
                BF.Http.League.GetOpponentInfoRegular(RegularGameTransition);
                break;
            case GameType.Friendly:
                BF.Http.League.GetOpponentInfoFriendly(FriendlyTransition);
                break;
            case GameType.Playoff:
                if (BF.Data.LeaguePlayoff.table.gameover != 1)
                    BF.Http.League.GetOpponentInfoPlayOff(PlayOffTransition);
                else
                    PlayOffTransition();
                break;
        }

    }



    public void RegularGameTransition(int err, string data)
    {
        if (err > 0)
            return;

        if (BF.Data.League.IsRegularComplete){
            transition_Title.SetActive(true);
            transition_OppTeam.SetActive(false);

        }
        else{
            OppTeamSetting();
            transition_Title.SetActive(false);
            transition_OppTeam.SetActive(true);

        }
    }

    public void FriendlyTransition(int err, string data)
    {
        if (err > 0)
            return;

        OppTeamSetting();
        transition_OppTeam.SetActive(true);
        transition_Title.SetActive(false);


    }

    private void PlayOffTransition(int err, string data)
    {
        if (err > 0)
            return;

        OppTeamSetting();
        transition_OppTeam.SetActive(true);
        transition_Title.SetActive(false);
    }

    private void PlayOffTransition()
    {
        transition_Title.SetActive(true);
        transition_OppTeam.SetActive(false);
    }



    private void OppTeamSetting()
    {
        TeamManager.Instance.AwayTeamData = TeamData.Get(GameInfo.Instance.OppInfo.emblem);
        TeamManager.Instance.AwayTeamName = GameInfo.Instance.OppInfo.nick;
        OppTeamColor.color = TeamManager.Instance.AwayTeamData.Color;
        foreach(var opp in OppEmblem)
            opp.sprite = TeamManager.Instance.AwayTeamData.EmblemSprite;
        txtNextGame.text = dcJsonTable.getLocalData("Main_Lang", "INFOTEXT_NEXTGAME");
     
    }
    public void TransitionActiveOff(bool isActive)
    {
        transition_OppTeam.SetActive(isActive);
        transition_Title.SetActive(isActive);
    }

    #region 버튼 이벤트

    public void OnSwitchTeam()
    {
        GameSoundController.Instance.PlayClickNormal();
        bTeamMain = !bTeamMain;

        if (bTeamMain)
        {
            //ShowTeampage(MainTeamPage, SubTeamPage);
            InitMainTeam();
            Debug.Log("Main Team Selected");
        }
        else
        {
            //ShowTeampage(SubTeamPage, MainTeamPage);
            InitSubTeam();
            Debug.Log("Sub Team Selected");
        }
    }
    #endregion
}
