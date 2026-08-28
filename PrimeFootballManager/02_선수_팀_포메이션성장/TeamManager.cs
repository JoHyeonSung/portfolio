using BF.Data;
using BigFrames;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEngine;

[Serializable]
public class ShiftInfo
{
    public int ShiftIndex;
    public int InPlayerId;
    public int OutPlayerId;

    public ShiftInfo()
    {
        ShiftIndex = 0;
        InPlayerId = 0;
        OutPlayerId = 0;
    }

    public ShiftInfo(int shiftIndex, int inPlayerId, int outPlayerId)
    {
        ShiftIndex = shiftIndex;
        InPlayerId = inPlayerId;
        OutPlayerId = outPlayerId;
    }

    public ShiftInfo Clone()
    {
        return new ShiftInfo(ShiftIndex, InPlayerId, OutPlayerId);
    }

    // IEquatable<T> 구현
    public bool Equals(ShiftInfo other)
    {
        if (other == null)
            return false;
        return this.ShiftIndex == other.ShiftIndex &&
               this.InPlayerId == other.InPlayerId &&
               this.OutPlayerId == other.OutPlayerId;
    }

    // Object의 Equals 재정의
    public override bool Equals(object obj)
    {
        return Equals(obj as ShiftInfo);
    }

    // GetHashCode 재정의 (동등성 비교와 함께 구현해야 함)
    public override int GetHashCode()
    {
        int hash = 17;
        hash = hash * 31 + ShiftIndex.GetHashCode();
        hash = hash * 31 + InPlayerId.GetHashCode();
        hash = hash * 31 + OutPlayerId.GetHashCode();
        return hash;
    }

    // == 연산자 오버로딩
    public static bool operator ==(ShiftInfo left, ShiftInfo right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left is null || right is null)
            return false;
        return left.Equals(right);
    }

    // != 연산자 오버로딩
    public static bool operator !=(ShiftInfo left, ShiftInfo right)
    {
        return !(left == right);
    }
}

[Serializable]
public class PlayerPassiveSkillInstance
{
    public int PlayerId;
    public int SkillId;
    public int StartIndex;
    public int BuffDuration;
    public bool isEnd;
}

[Serializable]
public class ActionCardInstance
{
    public int CardId;
    public int StartIndex;
    public int Duration;
    public bool isSuccess = true;
    public int targetPlayerId = 0;
}

[Serializable]
public class SetPiecePlayerList
{
    public int leftCorner;
    public int rightCorner;
    public int leftFreeKick;
    public int rightFreeKick;
    public int[] penalty = new int[5];

    public SetPiecePlayerList()
    {
        leftCorner = 0;
        rightCorner = 0;
        leftFreeKick = 0;
        rightFreeKick = 0;

        for (int i = 0; i < 5; i++)
        {
            penalty[i] = 0;
        }
    }
}

[Serializable]
public struct MatchCardData
{
    public int homeYellowCount;
    public int homeRedCount;
    public int awayYellowCount;
    public int awayRedCount;
}



public class TeamManager : MonoSingleton<TeamManager>
{
    private const int INITIAL_STAMINA = 100;

    public TeamData HomeTeamData;
    public TeamData AwayTeamData;

    public string HomeTeamName;
    public string AwayTeamName;

    public List<Player> UserPlayers = new List<Player>();
    public List<Player> OpponentPlayers = new List<Player>();
    public List<BF.Data.Player> UserPlayersData = new List<BF.Data.Player>();
    public List<BF.Data.Player> UserSubPlayersData = new List<BF.Data.Player>();
    public List<BF.Data.Player> OpponentPlayersData = new List<BF.Data.Player>();
    public List<BF.Data.Player> OpponentSubPlayersData = new List<BF.Data.Player>();

    public List<Player> UserSubstitutes = new List<Player>();
    public List<Player> OpponentSubstitutes = new List<Player>();

    public FormationType UserFormation;
    public List<FormationType> PrevFormation;
    public FormationType OpponentFormation;

    public TacticBonus UserTeamTactic;
    public TacticBonus OpponentTeamTactic;

    public List<int> UserPlayerIDs = new List<int>();
    public List<int> OpponentPlayerIDs = new List<int>();

    public List<int> UserSubsituteIds = new List<int>();
    public List<int> OpponentSubsituteIds = new List<int>();

    public List<ShiftInfo> HomeShiftInstances = new List<ShiftInfo>();
    public List<ShiftInfo> AwayShiftInstances = new List<ShiftInfo>();

    public bool isHomeStadium;

    public int homeStadium = 1;
    public int awayStadium = 1;

    public int homeYellowCount = 0;
    public int awayYellowCount = 0;

    public int userPrevRank;
    public int userCurrentRank;

    public int leagueChallengeStageId = 1;
    public int presetId = 1;

    public int friendlyNumber = 0;
    public int friendlyFeeValue = 0;

    public int cachedHomeOvr = 0;
    public int cachedAwayOvr = 0;

    public List<PlayerPassiveSkillInstance> HomeBuffs = new List<PlayerPassiveSkillInstance>();
    public List<PlayerPassiveSkillInstance> AwayBuffs = new List<PlayerPassiveSkillInstance>();

    public List<ActionCardInstance> HomeActionCards = new List<ActionCardInstance>();
    public List<ActionCardInstance> AwayActionCards = new List<ActionCardInstance>();

    private Dictionary<string, Player> UserFormationDict = new Dictionary<string, Player>();
    private Dictionary<string, Player> OpponentFormationDict = new Dictionary<string, Player>();

    public List<DeckSubstitutions> HomeSubstitutions = new List<DeckSubstitutions>();
    public List<DeckSubstitutions> AwaySubstitutions = new List<DeckSubstitutions>();

    private Player[] players;
    public Player[] Players
    {
        get
        {
            if (players == null || players.Length == 0 || players.Length != UserPlayers.Count + OpponentPlayers.Count)
            {
                List<Player> temp = new List<Player>();
                temp.AddRange(UserPlayers);
                temp.AddRange(OpponentPlayers);
                players = temp.ToArray();
            }
            return players;
        }
    }

    public List<DeckAttackPattern> homeFormationPatternPoints = new List<DeckAttackPattern>();
    public List<DeckAttackPattern> awayFormationPatternPoints = new List<DeckAttackPattern>();

    public bool UseThird
    {
        get
        {
            return HomeTeamData.HOME_COLOR == AwayTeamData.AWAY_COLOR;
        }
    }


    private Player[] _playersWithSubs;

    public Player[] PlayersWithSubs
    {
        get
        {
            if (_playersWithSubs == null || _playersWithSubs.Length == 0 || _playersWithSubs.Length != UserPlayers.Count + OpponentPlayers.Count + UserSubstitutes.Count + OpponentSubstitutes.Count
            || _playersWithSubs.Any(x => x == null))
            {
                List<Player> temp = new List<Player>();
                temp.AddRange(UserPlayers);
                temp.AddRange(OpponentPlayers);
                temp.AddRange(UserSubstitutes);
                temp.AddRange(OpponentSubstitutes);
                _playersWithSubs = temp.ToArray();
            }
            return _playersWithSubs;
        }
    }

    public SetPiecePlayerList HomeSetPiecePlayerList = new SetPiecePlayerList();
    public SetPiecePlayerList AwaySetPiecePlayerList = new SetPiecePlayerList();

    public List<int> HomeSelectActionCard = new List<int>();
    public List<int> AwaySelectActionCard = new List<int>();

    public MatchCardData matchCardData = new MatchCardData();

    public List<int> HomeCardPlayerIds = new List<int>();
    public List<int> AwayCardPlayerIds = new List<int>();

    private void Awake()
    {
        //InitPlayers();
    }

    public void ClearPlayers()
    {
        for (int i = 0; i < UserPlayers.Count; i++)
        {
            Destroy(UserPlayers[i].gameObject);
        }
        UserPlayers.Clear();
        for (int i = 0; i < OpponentPlayers.Count; i++)
        {
            Destroy(OpponentPlayers[i].gameObject);
        }
        OpponentPlayers.Clear();
        for (int i = 0; i < UserSubstitutes.Count; i++)
        {
            Destroy(UserSubstitutes[i].gameObject);
        }
        UserSubstitutes.Clear();
        for (int i = 0; i < OpponentSubstitutes.Count; i++)
        {
            Destroy(OpponentSubstitutes[i].gameObject);
        }
        OpponentSubstitutes.Clear();

        players = null;

        _playersWithSubs = null;
    }

    public void InitPlayers()
    {
        for (int i = 0; i < UserPlayers.Count; i++)
        {
            Destroy(UserPlayers[i].gameObject);
        }
        UserPlayers.Clear();
        for (int i = 0; i < OpponentPlayers.Count; i++)
        {
            Destroy(OpponentPlayers[i].gameObject);
        }
        OpponentPlayers.Clear();
        for (int i = 0; i < UserSubstitutes.Count; i++)
        {
            Destroy(UserSubstitutes[i].gameObject);
        }
        UserSubstitutes.Clear();
        for (int i = 0; i < OpponentSubstitutes.Count; i++)
        {
            Destroy(OpponentSubstitutes[i].gameObject);
        }
        OpponentSubstitutes.Clear();

        players = null;

        var userPlayerPosLists = FormationClass.GetFormationPosTypeList(FormationType._4_3_3);
        var opponentPlayerPosLists = FormationClass.GetFormationPosTypeList(FormationType._4_3_3);

        if (TurnManager.Instance.isTurnTest)
        {
            userPlayerPosLists = FormationClass.GetFormationPosTypeList(TeamManager.Instance.UserFormation);
            opponentPlayerPosLists = FormationClass.GetFormationPosTypeList(TeamManager.Instance.OpponentFormation);
        }
        else
        {
            userPlayerPosLists = FormationClass.GetFormationPosTypeList((FormationType)BF.Data.DeckPreset.deck.formation);
            opponentPlayerPosLists = FormationClass.GetFormationPosTypeList((FormationType)GameInfo.Instance.OppInfo.deck.formation);
        }

        for (int i = 0; i < UserPlayerIDs.Count; i++)
        {
            string position = FormationClass.DefaultPositionName_433[i];
            Player player = Instantiate(GameInfo.Property.playerPrefab, transform);
            player.stat.Load(UserPlayerIDs[i]);
            player.stat.LoadServerStat(UserPlayerIDs[i], false);
            player.stat.HasRed = false;
            player.stat.HasYellow = false;
            player.formationPos = userPlayerPosLists[i];
            player.transform.position = Vector3.zero;
            player.name = position;
            player.branchPos = SetBranchPos(position);
            player.condition = GetCondition(UserPlayerIDs[i], true);
            UserPlayers.Add(player);
        }

        for (int i = 0; i < OpponentPlayerIDs.Count; i++)
        {
            string position = FormationClass.DefaultPositionName_433[i];
            position += "_A";
            Player player = Instantiate(GameInfo.Property.playerPrefab, transform);
            player.stat.Load(OpponentPlayerIDs[i]);
            player.stat.LoadServerStat(OpponentPlayerIDs[i], true);
            player.stat.HasRed = false;
            player.stat.HasYellow = false;
            player.formationPos = opponentPlayerPosLists[i];
            player.transform.position = Vector3.zero;
            player.name = position;
            player.branchPos = SetBranchPos(position);
            player.condition = GetCondition(OpponentPlayerIDs[i], false);
            OpponentPlayers.Add(player);
        }

        for (int i = 0; i < UserSubsituteIds.Count; i++)
        {
            Player player = Instantiate(GameInfo.Property.playerPrefab, transform);
            player.transform.position = Vector3.zero;
            player.stat.Load(UserSubsituteIds[i]);
            player.stat.LoadServerStat(UserSubsituteIds[i], false);
            player.name = "UserSub" + i.ToString();
            player.formationPos = (PlayerPositionsInServer)PlayerList.Get(UserSubsituteIds[i]).stat.POSITION;
            player.gameObject.SetActive(false);
            player.condition = GetCondition(UserSubsituteIds[i], true);
            UserSubstitutes.Add(player);

        }

        for (int i = 0; i < OpponentSubsituteIds.Count; i++)
        {
            Player player = Instantiate(GameInfo.Property.playerPrefab, transform);
            player.transform.position = Vector3.zero;
            player.stat.Load(OpponentSubsituteIds[i]);
            player.stat.LoadServerStat(OpponentSubsituteIds[i], true);
            player.formationPos = (PlayerPositionsInServer)player.stat.POSITION;
            player.name = "OpponentSub" + i.ToString();
            player.gameObject.SetActive(false);
            player.condition = GetCondition(OpponentSubsituteIds[i], false);
            OpponentSubstitutes.Add(player);

        }

        homeYellowCount = 0;
        awayYellowCount = 0;
    }

    public PlayerCondition GetCondition(int id, bool isHome = true)
    {
        if (TurnManager.Instance.isTurnTest)
        {
            return BF.Data.PlayerCondition.Normal;
        }

        if (isHome)
        {
            return BF.Data.PlayerList.Get(id).condition;
        }
        else
        {
            LeagueOpponentInfo oppInfo = GameInfo.Instance.gameType switch
            {
                GameType.PrimeLeague => BF.Data.Arena.oppInfo,
                GameType.Friendly => BF.Data.FriendlyGame.oppInfo,
                GameType.GuildFriendly => UIManager.Instance.guildFriendlyOpponentInfo,
                GameType.GuildBossFight => UIManager.Instance.guildFriendlyOpponentInfo,
                GameType.GuildFreeMatch => UIManager.Instance.guildFriendlyOpponentInfo,
                _ => GameInfo.Instance.OppInfo,
            };

            return oppInfo.Get(id).condition;
            //if (GameInfo.Instance.gameType == GameType.PrimeLeague)
            //{
            //    return BF.Data.Arena.oppInfo.Get(id).condition;
            //}
            //else
            //{
            //    return BF.Data.League.oppInfo.Get(id).condition;
            //}
        }
    }

    public void SetUserPlayerIDByTest()
    {
        for (int i = 0; i < 11; i++)
        {
            UserPlayerIDs.Add(i + 1);
        }
    }

    public void SetOpponentPlayerIDByTest()
    {
        for (int i = 0; i < 11; i++)
        {
            OpponentPlayerIDs.Add(i + 1);
        }
    }

    public void SetUserFormationByTest()
    {
        UserFormation = FormationType._4_3_3;
    }

    public void SetOpponentFormationByTest()
    {
        OpponentFormation = FormationType._4_3_3;
    }

    public bool useThirdKit
    {
        get
        {
            if (HomeTeamData == null || AwayTeamData == null)
            {
                return false;
            }

            if (isHomeStadium)
            {
                return HomeTeamData.HOME_COLOR == AwayTeamData.AWAY_COLOR;
            }
            else
            {
                return HomeTeamData.AWAY_COLOR == AwayTeamData.HOME_COLOR;
            }
        }
    }

    /// <summary>
    /// 골 키퍼 확인하는 부분 수정 필요.
    /// </summary>
    public void SetPlayerInfo()
    {
        for (int i = 0; i < 11; i++)
        {
            var player = UserPlayers[i];
            //player.stat.Load(UserPlayerIDs[i]);

            player.InitCharacter(UserPlayerIDs[i], i == 10 ? true : false, false);
            player.playerInfo.SetUniforms(!isHomeStadium, useThirdKit, true);
            //player.SetPlayerInfo();
        }

        for (int i = 0; i < 11; i++)
        {
            var player = OpponentPlayers[i];
            player.InitCharacter(OpponentPlayerIDs[i], i == 10 ? true : false, true);
            player.playerInfo.SetUniforms(isHomeStadium, useThirdKit, false);
            //player.SetPlayerInfo();
        }

        for (int i = 0; i < UserSubsituteIds.Count; i++)
        {
            Player player = UserSubstitutes[i];
            //player.stat.Load(UserSubsituteIds[i]);
            player.InitCharacter(UserSubsituteIds[i], false, false);
            player.playerInfo.SetUniforms(!isHomeStadium, useThirdKit, true);

        }

        for (int i = 0; i < OpponentSubsituteIds.Count; i++)
        {
            Player player = OpponentSubstitutes[i];
            player.InitCharacter(OpponentSubsituteIds[i], false, true);
            player.playerInfo.SetUniforms(isHomeStadium, useThirdKit, false);

        }
    }

    public void Substitution(Player inPlayer, Player outPlayer)
    {
        outPlayer.stat = inPlayer.stat;

    }

    public void SetUserPlayer(string FormationKey, Player player)
    {
        UserFormationDict.Add(FormationKey, player);
    }

    public void SetOpponentPlayer(string FormationKey, Player player)
    {
        OpponentFormationDict.Add(FormationKey, player);
    }

    public Player GetUserPlayer(string FormationKey)
    {
        return UserFormationDict[FormationKey];
    }

    public Player GetOpponentPlayer(string FormationKey)
    {
        return OpponentFormationDict[FormationKey];
    }

    public Player GetPlayer(string FormationKey)
    {
        for (int i = 0; i < UserPlayers.Count; i++)
        {
            if (UserPlayers[i].name == FormationKey)
            {
                return UserPlayers[i];
            }
        }
        for (int i = 0; i < OpponentPlayers.Count; i++)
        {
            if (OpponentPlayers[i].name == FormationKey)
            {
                return OpponentPlayers[i];
            }
        }
        return null;
    }

    public Player GetPlayer(PlayerPositionInBranch branchPos, bool isHomePlayer)
    {
        if (isHomePlayer)
        {
            for (int i = 0; i < UserPlayers.Count; i++)
            {
                if (UserPlayers[i].branchPos == branchPos)
                {
                    return UserPlayers[i];
                }
            }
        }
        else
        {
            for (int i = 0; i < OpponentPlayers.Count; i++)
            {
                if (OpponentPlayers[i].branchPos == branchPos)
                {
                    return OpponentPlayers[i];
                }
            }
        }
        return null;
    }

    public Player GetPlayer(string FormationKey, bool isHomePlayer)
    {
        string name = FormationKey;
        if (!isHomePlayer)
        {
            if (!name.Contains("_A"))
            {
                name += "_A";
            }
        }
        else
        {
            if (name.Contains("_A"))
            {
                name = name.Replace("_A", "");
            }
        }

        return GetPlayer(name);

    }

    public int GetScoreCapByOVR()
    {
        //
        /*
        	두 팀의 차이에 따라 확률을 따로 결정			
	1~50	50~100	100~200	200~
ID	POS_1	POS_2	POS_3	POS_4
1	70	35	15	5
2	20	50	35	10
3	10	10	35	30
4	0	4	10	35
5	0	1	4	5
6	0	0	1	5
7	0	0	0	5
8	0	0	0	5
        */

        int homeOVR = GetHomeOverall();
        int awayOVR = GetAwayOverallByGameType();

        int diff = Mathf.Abs(homeOVR - awayOVR);

        int rand = UnityEngine.Random.Range(0, 100);

        if (diff <= 50)
        {
            // POS_1: 70, 20, 10, 0, 0, 0, 0, 0
            if (rand < 70)
            {
                return 1;
            }
            else if (rand < 70 + 20)
            {
                return 2;
            }
            else if (rand < 70 + 20 + 10)
            {
                return 3;
            }
            // ID 4~8은 모두 0%이므로 처리하지 않음
        }
        else if (diff <= 100)
        {
            // POS_2: 35, 50, 10, 4, 1, 0, 0, 0
            if (rand < 35)
            {
                return 1;
            }
            else if (rand < 35 + 50)
            {
                return 2;
            }
            else if (rand < 35 + 50 + 10)
            {
                return 3;
            }
            else if (rand < 35 + 50 + 10 + 4)
            {
                return 4;
            }
            else if (rand < 35 + 50 + 10 + 4 + 1)
            {
                return 5;
            }
            // ID 6~8은 모두 0%이므로 처리하지 않음
        }
        else if (diff <= 200)
        {
            // POS_3: 15, 35, 35, 10, 4, 1, 0, 0
            if (rand < 15)
            {
                return 1;
            }
            else if (rand < 15 + 35)
            {
                return 2;
            }
            else if (rand < 15 + 35 + 35)
            {
                return 3;
            }
            else if (rand < 15 + 35 + 35 + 10)
            {
                return 4;
            }
            else if (rand < 15 + 35 + 35 + 10 + 4)
            {
                return 5;
            }
            else if (rand < 15 + 35 + 35 + 10 + 4 + 1)
            {
                return 6;
            }
            // ID 7~8은 모두 0%이므로 처리하지 않음
        }
        else // diff > 200
        {
            // POS_4: 5, 10, 30, 35, 5, 5, 5, 5
            if (rand < 5)
            {
                return 1;
            }
            else if (rand < 5 + 10)
            {
                return 2;
            }
            else if (rand < 5 + 10 + 30)
            {
                return 3;
            }
            else if (rand < 5 + 10 + 30 + 35)
            {
                return 4;
            }
            else if (rand < 5 + 10 + 30 + 35 + 5)
            {
                return 5;
            }
            else if (rand < 5 + 10 + 30 + 35 + 5 + 5)
            {
                return 6;
            }
            else if (rand < 5 + 10 + 30 + 35 + 5 + 5 + 5)
            {
                return 7;
            }
            else
            {
                return 8;
            }
        }

        // 기본값 반환 (확률상 도달하지 않는 경우)
        return 1;
    }

    public int GetAwayOverallByGameType()
    {
        if (GameInfo.Instance.gameType == GameType.PrimeLeague)
        {
            return GetPrimeCupAwayOverAll();
        }
        else if (GameInfo.Instance.gameType == GameType.Friendly)
        {
            return GetFriendlyAwayOverall();
        }
        else
        {
            return GetAwayOverall();
        }
    }

    public int GetHomeOverall()
    {
        int total = 0;
        var mainPlayers = UserPlayerIDs;

        for (int i = 0; i < mainPlayers.Count; i++)
        {
            var player = PlayerList.Get(mainPlayers[i]);
            total += GetOverall(player, (FormationType)BF.Data.DeckPreset.deck.formation, i);
        }

        var subPlayers = UserSubsituteIds;

        for (int i = 0; i < subPlayers.Count; i++)
        {
            var player = PlayerList.Get(subPlayers[i]);
            total += player.GetOVRALL();
        }

        return total;
    }

    public int GetAwayOverall()
    {
        int total = 0;

        var mainPlayers = GameInfo.Instance.OppInfo.deck.main;

        for (int i = 0; i < mainPlayers.Count; i++)
        {
            total += GetOverall(mainPlayers[i], (FormationType)GameInfo.Instance.OppInfo.deck.formation, i);
        }

        var subPlayers = GameInfo.Instance.OppInfo.deck.sub;

        for (int i = 0; i < subPlayers.Count; i++)
        {
            total += subPlayers[i].GetOVRALL();
        }

        return total;
    }

    public int GetPrimeCupAwayOverAll()
    {
        int total = 0;

        var mainPlayers = BF.Data.Arena.oppInfo.deck.main;

        for (int i = 0; i < mainPlayers.Count; i++)
        {
            total += GetOverall(mainPlayers[i], (FormationType)BF.Data.Arena.oppInfo.deck.formation, i);
        }

        var subPlayers = BF.Data.Arena.oppInfo.deck.sub;

        for (int i = 0; i < subPlayers.Count; i++)
        {
            total += subPlayers[i].GetOVRALL();
        }

        return total;
    }

    public int GetFriendlyAwayOverall()
    {
        int total = 0;

        var mainPlayers = BF.Data.FriendlyGame.oppInfo.deck.main;

        for (int i = 0; i < mainPlayers.Count; i++)
        {
            total += GetOverall(mainPlayers[i], (FormationType)BF.Data.FriendlyGame.oppInfo.deck.formation, i);
        }

        var subPlayers = BF.Data.FriendlyGame.oppInfo.deck.sub;

        for (int i = 0; i < subPlayers.Count; i++)
        {
            total += subPlayers[i].GetOVRALL();
        }

        return total;
    }

    public int GetOverall(BF.Data.Player player, FormationType type, int positionIndex)
    {
        return player.GetOVRALL(FormationClass.GetPositionLists(type)[positionIndex]);
    }

    public void InitPlayerStamina()
    {
        foreach (var player in UserPlayers)
        {
            player.stamina = player.Stat(11);
        }

        foreach (var player in UserSubstitutes)
        {
            player.stamina = player.Stat(11);
        }


        foreach (var player in OpponentPlayers)
        {
            player.stamina = player.Stat(11);
        }

        foreach (var player in OpponentSubstitutes)
        {
            player.stamina = player.Stat(11);
        }
    }

    public void IncreasePlayerStamina(float value)
    {
        foreach (var player in UserPlayers)
        {
            player.stamina += value;
        }
        foreach (var player in OpponentPlayers)
        {
            player.stamina += value;
        }
    }

    public float IncreaseUserPlayerStamina(bool isFirstHalf = false)
    {
        var formationData = FormationCombatData.Get(UserFormation);
        float staminaUse = 0;
        staminaUse += formationData.STEMINA_USE;
        staminaUse += isFirstHalf ? UserTeamTactic.GetFirstHalfStaminaUse() : UserTeamTactic.GetSecondHalfStaminaUse();

        foreach (var player in UserPlayers)
        {
            player.stamina -= staminaUse;
        }
        return staminaUse;
    }

    public float IncreaseOpponentPlayerStamina(bool isFirstHalf = false)
    {
        var formationData = FormationCombatData.Get(OpponentFormation);
        float staminaUse = 0;
        staminaUse += formationData.STEMINA_USE;
        staminaUse += isFirstHalf ? OpponentTeamTactic.GetFirstHalfStaminaUse() : OpponentTeamTactic.GetSecondHalfStaminaUse();

        foreach (var player in OpponentPlayers)
        {
            player.stamina -= staminaUse;
        }
        return staminaUse;
    }

    public void IncreaseUserPlayerStamina(float value)
    {
        foreach (var player in UserPlayers)
        {
            player.stamina += value;
        }
    }

    public void RecoveryUserPlayerStamina(FormationType type)
    {
        var data = FormationCombatData.Get(type);

        foreach (var player in UserPlayers)
        {
            if (player.formationPos.IsMidfielder())
            {
                player.stamina += data.STEMINA_MID;
            }
            else if (player.formationPos.IsAttacker())
            {
                player.stamina += data.STEMINA_ATT;
            }
            else if (player.formationPos.IsDefender())
            {
                player.stamina += data.STEMINA_DEF;
            }
            else if (player.formationPos == PlayerPositionsInServer.GK)
            {
                player.stamina += data.STEMINA_GK;
            }

            player.stamina = Mathf.Clamp(player.stamina, 0, player.Stat(11));
        }
    }

    public void RecoveryPlayerStamina()
    {
        RecoveryOppPlayerStamina(OpponentFormation);
        RecoveryUserPlayerStamina(UserFormation);
    }

    public void IncreaseOpponentPlayerStamina(float value)
    {
        foreach (var player in OpponentPlayers)
        {
            player.stamina += value;
        }
    }

    public void RecoveryOppPlayerStamina(FormationType type)
    {
        var data = FormationCombatData.Get(type);
        foreach (var player in OpponentPlayers)
        {
            if (player.formationPos.IsMidfielder())
            {
                player.stamina += data.STEMINA_MID;
            }
            else if (player.formationPos.IsAttacker())
            {
                player.stamina += data.STEMINA_ATT;
            }
            else if (player.formationPos.IsDefender())
            {
                player.stamina += data.STEMINA_DEF;
            }
            else if (player.formationPos == PlayerPositionsInServer.GK)
            {
                player.stamina += data.STEMINA_GK;
            }

            player.stamina = Mathf.Clamp(player.stamina, 0, player.Stat(11));
        }
    }

    public void IncreasePlayerStamina(Player player, float value)
    {
        player.stamina += value;
    }

    public void GetPlayerByFormation(bool isAway = false)
    {

    }

    public PlayerPositionInBranch SetBranchPos(string name)
    {
        string tempName = name.Contains("_A") ? name.Substring(0, name.Length - 2) : name;
        switch (tempName)
        {
            case "ST":
                return PlayerPositionInBranch.ST;
            case "LW":
                return PlayerPositionInBranch.LW;
            case "RW":
                return PlayerPositionInBranch.RW;
            case "RCM":
                return PlayerPositionInBranch.RCM;
            case "LCM":
                return PlayerPositionInBranch.LCM;
            case "CDM":
                return PlayerPositionInBranch.CDM;
            case "RCB":
                return PlayerPositionInBranch.RCB;
            case "LCB":
                return PlayerPositionInBranch.LCB;
            case "RB":
                return PlayerPositionInBranch.RB;
            case "LB":
                return PlayerPositionInBranch.LB;
            case "GK":
                return PlayerPositionInBranch.GK;
            default:
                Debug.LogWarning($"알 수 없는 플레이어 이름: {tempName}");
                break;
        }
        return (PlayerPositionInBranch)0;
    }

    public Player GetPlayerById(int id, bool isAway = false)
    {
        if (!isAway)
        {
            for (int i = 0; i < UserPlayers.Count; i++)
            {
                if (UserPlayers[i].stat.ID == id)
                {
                    return UserPlayers[i];
                }
            }
            for (int i = 0; i < UserSubstitutes.Count; i++)
            {
                if (UserSubstitutes[i].stat.ID == id)
                {
                    return UserSubstitutes[i];
                }
            }
        }

        else
        {
            for (int i = 0; i < OpponentPlayers.Count; i++)
            {
                if (OpponentPlayers[i].stat.ID == id)
                {
                    return OpponentPlayers[i];
                }
            }
            for (int i = 0; i < OpponentSubstitutes.Count; i++)
            {
                if (OpponentSubstitutes[i].stat.ID == id)
                {
                    return OpponentSubstitutes[i];
                }
            }
        }

        Debug.LogError($"{(isAway ? "Away " : "Home ")} Player {id} Can't Find");

        return null;
    }

    public void SwapPlayerStat(Player playerA, Player playerB, bool isAway)
    {
        if (playerA == null || playerA.stat == null)
        {
            Debug.LogError("PlayerA is null");
            return;
        }

        if (playerB == null || playerB.stat == null)
        {
            Debug.LogError("PlayerB is null");
            return;
        }

#if UNITY_EDITOR
        Debug.Log(playerA.formationPos.ToString() + ", " + playerB.formationPos.ToString() + " Swap");
#endif

        PlayerStatData temp = playerA.stat;
        playerA.stat = playerB.stat;
        playerB.stat = temp;

        int tempShotTrailType = playerA.ShotTrailType;
        playerA.ShotTrailType = playerB.ShotTrailType;
        playerB.ShotTrailType = tempShotTrailType;

        int tempPassTrailType = playerA.PassTrailType;
        playerA.PassTrailType = playerB.PassTrailType;
        playerB.PassTrailType = tempPassTrailType;

        int tempHeaderTrailType = playerA.HeaderTrailType;
        playerA.HeaderTrailType = playerB.HeaderTrailType;
        playerB.HeaderTrailType = tempHeaderTrailType;

        int tempCrossTrailType = playerA.CrossTrailType;
        playerA.CrossTrailType = playerB.CrossTrailType;
        playerB.CrossTrailType = tempCrossTrailType;

        playerA.InitCharacter(playerA.stat.ID, false, isAway);
        playerB.InitCharacter(playerB.stat.ID, false, isAway);

        playerA.playerInfo.SetUniforms(isAway == isHomeStadium, useThirdKit, !isAway);
        playerB.playerInfo.SetUniforms(isAway == isHomeStadium, useThirdKit, !isAway);
    }

    #region Skill Buff

    public void InitPlayersStatBuff()
    {
        foreach (var player in PlayersWithSubs)
        {
            player.stat.InitBuffIncrement();
        }
    }

    public void AddBuff(bool isHome, int playerId, int skillId, int startIndex, int buffDuration)
    {
        var newBuff = new PlayerPassiveSkillInstance()
        {
            PlayerId = playerId,
            SkillId = skillId,
            StartIndex = startIndex,
            BuffDuration = buffDuration,
            isEnd = false
        };

        if (isHome)
        {
            HomeBuffs.Add(newBuff);
        }
        else
        {
            AwayBuffs.Add(newBuff);
        }
    }

    public void RemoveBuff(bool isHome, int playerId)
    {
        if (isHome)
        {
            HomeBuffs.RemoveAll(x => x.PlayerId == playerId);
        }
        else
        {
            AwayBuffs.RemoveAll(x => x.PlayerId == playerId);
        }
    }

    public void SetBuffEnd(bool isHome, int playerId)
    {
        (isHome ? HomeBuffs : AwayBuffs).Find(x => x.PlayerId == playerId).isEnd = true;
    }

    public bool IsContainBuff(bool isHome, int playerId)
    {
        return isHome ? HomeBuffs.Exists(x => x.PlayerId == playerId)
                      : AwayBuffs.Exists(x => x.PlayerId == playerId);
    }

    // 홈팀 또는 원정팀의 버프 리스트와 선수 리스트를 받아서 버프를 적용하는 헬퍼 메서드
    private void ApplyBuffs(int targetIndex, List<PlayerPassiveSkillInstance> buffs, List<Player> players)
    {
        foreach (var buff in buffs)
        {
            if (buff.isEnd)
                continue;

            if (targetIndex < buff.StartIndex || targetIndex >= buff.StartIndex + buff.BuffDuration)
                continue;

            if (!players.Exists(x => x.stat.ID == buff.PlayerId))
                continue;

            var skill = SkillPassiveData.Get(buff.SkillId);
            if (skill == null)
                continue;

            foreach (var player in players)
            {
                // 조건을 단일 if 문으로 통합하여 가독성을 개선
                if (skill.TargetPosition.IsALL() ||
                    (skill.TargetPosition == PlayerPositionsInServer.Attacker && player.formationPos.IsAttacker()) ||
                    (skill.TargetPosition == PlayerPositionsInServer.Midfielder && player.formationPos.IsMidfielder()) ||
                    (skill.TargetPosition == PlayerPositionsInServer.Defender && player.formationPos.IsDefender()) ||
                    (player.formationPos == skill.TargetPosition))
                {
                    player.stat.SetBuffIncrement(skill.BUFF_STAT1, skill.STAT1_INCREASE);
                    player.stat.SetBuffIncrement(skill.BUFF_STAT2, skill.STAT1_INCREASE);
                }
            }
        }
    }

    public List<int> GetBuffs(int index, bool isAway)
    {
        List<int> buffs = new List<int>();
        foreach (var buff in isAway ? AwayBuffs : HomeBuffs)
        {
            if (buff.StartIndex <= index && index < buff.StartIndex + buff.BuffDuration)
            {
                buffs.Add(buff.SkillId);
            }
        }
        return buffs;
    }

    public void ApplySkillBuff(int index)
    {
        ApplyBuffs(index, HomeBuffs, UserPlayers);
        ApplyBuffs(index, AwayBuffs, OpponentPlayers);
    }
    #endregion

    #region Card Buff

    public int homeBirthdayTargetID = 0;
    public int awayBirthdayTargetID = 0;

    public void AddCardBuff(int cardId, int startIndex, bool isSuccess = true, bool isHome = true)
    {
        int buffDuration = 0;

        int level = 0;
        if (isHome)
        {
            if (BF.Data.StrategyList.Get(cardId) != null)
            {
                level = BF.Data.StrategyList.Get(cardId).level;
            }
            else
            {
                level = 1;
            }
        }
        else
        {
            switch (GameInfo.Instance.gameType)
            {
                case GameType.GuildFriendly:
                    level = UIManager.Instance.guildFriendlyOpponentInfo.strategy.First(x => x.id == cardId).level;
                    break;
                default:
                    if (GameInfo.Instance.OppInfo.strategy.Exists(x => x.id == cardId))
                    {
                        level = GameInfo.Instance.OppInfo.strategy.First(x => x.id == cardId).level;
                    }
                    else
                    {
                        level = 1;
                    }
                    break;
            }
        }

        var data = StrategyCardData.Get(cardId);
        if (data.TYPE_UPGRADE == 0)
        {
            buffDuration = data.PARAM_BASIC_1;
        }
        else
        {
            var levelData = StrategyCardLevelData.GetUpgradeType(level, data.TYPE_UPGRADE);
            buffDuration = levelData[1];
        }



        if (cardId == 22)
        {
            if (startIndex == 0) startIndex = ChainSimulator.Instance.halfIndex - 10;
            else startIndex = ChainSimulator.Instance.totalCount - 10;
        }

        if (cardId == 24)
        {
            if (isHome) ChainSimulator.Instance.HomeAddPenalty = true;
            else ChainSimulator.Instance.AwayAddPenalty = true;
        }
        if (cardId == 25)
        {
            if (isHome) ChainSimulator.Instance.HomeAddFreeKick = true;
            else ChainSimulator.Instance.AwayAddFreeKick = true;
        }

        if (cardId == 29)
        {
            if (isHome) ChainSimulator.Instance.HomeAddProtectSkill = true;
            else ChainSimulator.Instance.AwayAddProtectSkill = true;
        }
        if (cardId == 30)
        {
            if (isHome) ChainSimulator.Instance.HomeAddCornerKickSuccessRate = true;
            else ChainSimulator.Instance.AwayAddCornerKickSuccessRate = true;
        }

        if (cardId == 31)
        {
            if (isHome) ChainSimulator.Instance.HomeAddCanonShoot = true;
            else ChainSimulator.Instance.AwayAddCanonShoot = true;
        }
        if (cardId == 32)
        {
            if (isHome) ChainSimulator.Instance.HomeAddBananaShoot = true;
            else ChainSimulator.Instance.AwayAddBananaShoot = true;
        }

        ActionCardInstance card = new ActionCardInstance()
        {
            CardId = cardId,
            StartIndex = startIndex,
            Duration = buffDuration,
            isSuccess = isSuccess
        };


        if (isHome)
        {
            HomeActionCards.Add(card);
        }
        else
        {
            AwayActionCards.Add(card);
        }
    }

    public void RemoveCardBuff(int cardId, bool isHome = true)
    {
        if (isHome)
        {
            HomeActionCards.RemoveAll(x => x.CardId == cardId);
        }
        else
        {
            AwayActionCards.RemoveAll(x => x.CardId == cardId);
        }
    }

    public bool IsContainBuff(int cardId, bool isHome = true)
    {
        return isHome ? HomeActionCards.Exists(x => x.CardId == cardId)
                      : AwayActionCards.Exists(x => x.CardId == cardId);
    }

    public void ApplyCardBuff(int targetIndex = 0)
    {
        // 카드 버프 처리
        foreach (var cardBuff in HomeActionCards)
        {
            if (cardBuff.CardId == 22 || cardBuff.CardId == 23)
            {
                if (cardBuff.CardId == 22)
                {
                    if (targetIndex >= ChainSimulator.Instance.halfIndex)
                    {
                        cardBuff.StartIndex = ChainSimulator.Instance.totalCount - 10;
                    }
                }
                else
                {
                    if (targetIndex >= ChainSimulator.Instance.halfIndex)
                    {
                        cardBuff.StartIndex = ChainSimulator.Instance.halfIndex;
                    }
                }
            }
            if (cardBuff.Duration <= 0)
                continue;

            if (targetIndex < cardBuff.StartIndex || targetIndex >= cardBuff.StartIndex + cardBuff.Duration)
            {
                continue;
            }


            var card = StrategyCardData.Get(cardBuff.CardId);
            if (card == null)
                continue;

            BF.Data.Strategy data = BF.Data.StrategyList.Get(cardBuff.CardId);

            int targetStat = 0;
            int targetStat2 = 0;
            int targetValue = 0;
            int targetValue2 = 0;


            // 업그레이드 반영 X
            if (card.TYPE_UPGRADE == 0)
            {
                targetStat = card.STAT_01;
                targetValue = card.PARAM_BASIC_2;
            }
            // 업그레이드 반영 O
            else
            {
                var levelData = StrategyCardLevelData.GetUpgradeType(data.level, card.TYPE_UPGRADE);

                switch (card.TYPE_UPGRADE)
                {
                    case 1:
                    case 2:
                    case 3:
                        if (cardBuff.isSuccess)
                        {
                            targetStat = card.STAT_01;
                            targetValue = levelData[2];
                        }
                        else
                        {
                            targetStat = 0;
                            targetValue = 0;
                        }
                        break;
                    case 4:
                        if (cardBuff.isSuccess)
                        {
                            targetStat = card.STAT_01;
                            targetStat2 = card.STAT_02;
                            targetValue = levelData[2];
                            targetValue2 = levelData[2];
                        }
                        else
                        {
                            targetStat = card.STAT_01;
                            targetStat2 = card.STAT_02;
                            targetValue = levelData[3];
                            targetValue2 = levelData[3];
                        }
                        break;
                }
            }

            foreach (var player in UserPlayers)
            {
                switch (card.POSITION)
                {
                    case 1:
                        player.stat.SetBuffIncrement(targetStat, targetValue);
                        player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        break;
                    case 2:
                        if (player.formationPos.IsAttacker())
                        {
                            player.stat.SetBuffIncrement(targetStat, targetValue);
                            player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        }
                        break;
                    case 3:
                        if (player.formationPos.IsMidfielder())
                        {
                            player.stat.SetBuffIncrement(targetStat, targetValue);
                            player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        }
                        break;
                    case 4:
                        if (player.formationPos.IsDefender())
                        {
                            player.stat.SetBuffIncrement(targetStat, targetValue);
                            player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        }
                        break;
                    case 5:
                        if (player.formationPos == PlayerPositionsInServer.GK)
                        {
                            player.stat.SetBuffIncrement(targetStat, targetValue);
                            player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        }
                        break;
                    case 6:
                        player.stat.SetBuffIncrement(targetStat, targetValue);
                        player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        break;
                }
            }

            if (card.POSITION == 8)
            {
                List<Player> bestOVRPlayer = UserPlayers.OrderByDescending(x => x.GetOVRALL()).Take(2).ToList();
                foreach (var player in bestOVRPlayer)
                {
                    player.stat.SetBuffIncrement(targetStat, targetValue);
                    player.stat.SetBuffIncrement(targetStat2, targetValue2);
                }
            }
            else if (card.POSITION == 9)
            {
                if (cardBuff.targetPlayerId == 0)
                {
                    cardBuff.targetPlayerId = homeBirthdayTargetID;
                }

                Player targetPlayer = UserPlayers.Find(x => x.stat.ID == cardBuff.targetPlayerId);
                if (targetPlayer != null)
                {
                    targetPlayer.stat.SetBuffIncrement(targetStat, targetValue);
                    targetPlayer.stat.SetBuffIncrement(targetStat2, targetValue2);
                }
            }

            foreach (var player in UserSubstitutes)
            {
                switch (card.POSITION)
                {
                    case 1:
                        player.stat.SetBuffIncrement(targetStat, targetValue);
                        player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        break;
                }
            }

            foreach (var player in OpponentPlayers)
            {
                switch (card.POSITION)
                {
                    case 7:
                        player.stat.SetBuffIncrement(targetStat, -targetValue);
                        player.stat.SetBuffIncrement(targetStat2, -targetValue2);
                        break;
                }
            }

            foreach (var player in OpponentSubstitutes)
            {
                switch (card.POSITION)
                {
                    case 7:
                        player.stat.SetBuffIncrement(targetStat, -targetValue);
                        player.stat.SetBuffIncrement(targetStat2, -targetValue2);
                        break;
                }
            }
        }

        foreach (var cardBuff in AwayActionCards)
        {
            if (cardBuff.Duration <= 0)
                continue;

            if (targetIndex < cardBuff.StartIndex || targetIndex >= cardBuff.StartIndex + cardBuff.Duration)
            {
                continue;
            }

            var card = StrategyCardData.Get(cardBuff.CardId);
            if (card == null)
                continue;

            BF.Data.Strategy data = GameInfo.Instance.OppInfo.strategy.FirstOrDefault(x => x.id == cardBuff.CardId);

            int targetStat = 0;
            int targetStat2 = 0;
            int targetValue = 0;
            int targetValue2 = 0;


            // 업그레이드 반영 X
            if (card.TYPE_UPGRADE == 0)
            {
                targetStat = card.STAT_01;
                targetValue = card.PARAM_BASIC_2;
                if (card.STAT_02 != 0)
                {
                    targetStat2 = card.STAT_02;
                    targetValue2 = card.PARAM_BASIC_2;
                }
            }
            // 업그레이드 반영 O
            else
            {
                var levelData = StrategyCardLevelData.GetUpgradeType(data.level, card.TYPE_UPGRADE);

                switch (card.TYPE_UPGRADE)
                {
                    case 1:
                    case 2:
                    case 3:
                        if (cardBuff.isSuccess)
                        {
                            targetStat = card.STAT_01;
                            targetValue = levelData[2];
                        }
                        else
                        {
                            targetStat = 0;
                            targetValue = 0;
                        }
                        break;
                    case 4:
                        if (cardBuff.isSuccess)
                        {
                            targetStat = card.STAT_01;
                            targetStat2 = card.STAT_02;
                            targetValue = levelData[2];
                            targetValue2 = levelData[2];
                        }
                        else
                        {
                            targetStat = card.STAT_01;
                            targetStat2 = card.STAT_02;
                            targetValue = levelData[3];
                            targetValue2 = levelData[3];
                        }
                        break;
                }
            }

            foreach (var player in OpponentPlayers)
            {
                switch (card.POSITION)
                {
                    case 1:
                        player.stat.SetBuffIncrement(targetStat, targetValue);
                        player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        break;
                    case 2:
                        if (player.formationPos.IsAttacker())
                        {
                            player.stat.SetBuffIncrement(targetStat, targetValue);
                            player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        }
                        break;
                    case 3:
                        if (player.formationPos.IsMidfielder())
                        {
                            player.stat.SetBuffIncrement(targetStat, targetValue);
                            player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        }
                        break;
                    case 4:
                        if (player.formationPos.IsDefender())
                        {
                            player.stat.SetBuffIncrement(targetStat, targetValue);
                            player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        }
                        break;
                    case 5:
                        if (player.formationPos == PlayerPositionsInServer.GK)
                        {
                            player.stat.SetBuffIncrement(targetStat, targetValue);
                            player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        }
                        break;
                    case 6:
                        player.stat.SetBuffIncrement(targetStat, targetValue);
                        player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        break;
                }
            }

            if (card.POSITION == 8)
            {
                List<Player> bestOVRPlayer = OpponentPlayers.OrderByDescending(x => x.GetOVRALL()).Take(2).ToList();
                foreach (var player in bestOVRPlayer)
                {
                    player.stat.SetBuffIncrement(targetStat, targetValue);
                    player.stat.SetBuffIncrement(targetStat2, targetValue2);
                }
            }
            else if (card.POSITION == 9)
            {
                if (cardBuff.targetPlayerId == 0)
                {
                    cardBuff.targetPlayerId = awayBirthdayTargetID;
                }

                Player targetPlayer = OpponentPlayers.Find(x => x.stat.ID == cardBuff.targetPlayerId);

                if (targetPlayer != null)
                {
                    targetPlayer.stat.SetBuffIncrement(targetStat, targetValue);
                    targetPlayer.stat.SetBuffIncrement(targetStat2, targetValue2);
                }
            }

            foreach (var player in OpponentSubstitutes)
            {
                switch (card.POSITION)
                {
                    case 1:
                        player.stat.SetBuffIncrement(targetStat, targetValue);
                        player.stat.SetBuffIncrement(targetStat2, targetValue2);
                        break;
                }
            }

            foreach (var player in UserPlayers)
            {
                switch (card.POSITION)
                {
                    case 7:
                        player.stat.SetBuffIncrement(targetStat, -targetValue);
                        player.stat.SetBuffIncrement(targetStat2, -targetValue2);
                        break;
                }
            }

            foreach (var player in UserSubstitutes)
            {
                switch (card.POSITION)
                {
                    case 7:
                        player.stat.SetBuffIncrement(targetStat, -targetValue);
                        player.stat.SetBuffIncrement(targetStat2, -targetValue2);
                        break;
                }
            }
        }
    }

    public List<int> GetActionCardIds(int index, bool isAway)
    {
        return isAway ? AwayActionCards.FindAll(x => x.StartIndex <= index && index < x.StartIndex + x.Duration).Select(x => x.CardId).ToList()
                      : HomeActionCards.FindAll(x => x.StartIndex <= index && index < x.StartIndex + x.Duration).Select(x => x.CardId).ToList();
    }

    #endregion

    #region Helper Methods

    public void SetPlayerCard()
    {
        HomeCardPlayerIds.Clear();
        AwayCardPlayerIds.Clear();

        // 홈 옐로우 카드 처리
        for (int i = 0; i < matchCardData.homeYellowCount; i++)
        {
            var pos = GetRandomCardPos();
            switch (pos)
            {
                case 0:
                    List<Player> homeAttackers = UserPlayers.FindAll(x => x.formationPos.IsAttacker() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (homeAttackers.Count() > 0)
                        homeAttackers.RandomPick().stat.HasYellow = true;
                    break;
                case 1:
                    List<Player> homeMidfielders = UserPlayers.FindAll(x => x.formationPos.IsMidfielder() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (homeMidfielders.Count() > 0)
                        homeMidfielders.RandomPick().stat.HasYellow = true;
                    break;
                case 2:
                    List<Player> homeDefenders = UserPlayers.FindAll(x => x.formationPos.IsDefender() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (homeDefenders.Count() > 0)
                        homeDefenders.RandomPick().stat.HasYellow = true;
                    break;
                default:
                    break;
            }
        }

        // 홈 레드 카드 처리
        for (int i = 0; i < matchCardData.homeRedCount; i++)
        {
            var pos = GetRandomCardPos();
            switch (pos)
            {
                case 0:
                    List<Player> homeAttackers = UserPlayers.FindAll(x => x.formationPos.IsAttacker() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (homeAttackers.Count() > 0)
                        homeAttackers.RandomPick().stat.HasRed = true;
                    break;
                case 1:
                    List<Player> homeMidfielders = UserPlayers.FindAll(x => x.formationPos.IsMidfielder() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (homeMidfielders.Count() > 0)
                        homeMidfielders.RandomPick().stat.HasRed = true;
                    break;
                case 2:
                    List<Player> homeDefenders = UserPlayers.FindAll(x => x.formationPos.IsDefender() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (homeDefenders.Count() > 0)
                        homeDefenders.RandomPick().stat.HasRed = true;
                    break;
                default:
                    break;
            }
        }

        // 원정 옐로우 카드 처리
        for (int i = 0; i < matchCardData.awayYellowCount; i++)
        {
            var pos = GetRandomCardPos();
            switch (pos)
            {
                case 0:
                    List<Player> awayAttackers = OpponentPlayers.FindAll(x => x.formationPos.IsAttacker() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (awayAttackers.Count() > 0)
                        awayAttackers.RandomPick().stat.HasYellow = true;
                    break;
                case 1:
                    List<Player> awayMidfielders = OpponentPlayers.FindAll(x => x.formationPos.IsMidfielder() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (awayMidfielders.Count() > 0)
                        awayMidfielders.RandomPick().stat.HasYellow = true;
                    break;
                case 2:
                    List<Player> awayDefenders = OpponentPlayers.FindAll(x => x.formationPos.IsDefender() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (awayDefenders.Count() > 0)
                        awayDefenders.RandomPick().stat.HasYellow = true;
                    break;
                default:
                    break;
            }
        }

        // 원정 레드 카드 처리
        for (int i = 0; i < matchCardData.awayRedCount; i++)
        {
            var pos = GetRandomCardPos();
            switch (pos)
            {
                case 0:
                    List<Player> awayAttackers = OpponentPlayers.FindAll(x => x.formationPos.IsAttacker() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (awayAttackers.Count() > 0)
                        awayAttackers.RandomPick().stat.HasRed = true;
                    break;
                case 1:
                    List<Player> awayMidfielders = OpponentPlayers.FindAll(x => x.formationPos.IsMidfielder() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (awayMidfielders.Count() > 0)
                        awayMidfielders.RandomPick().stat.HasRed = true;
                    break;
                case 2:
                    List<Player> awayDefenders = OpponentPlayers.FindAll(x => x.formationPos.IsDefender() && !x.stat.HasRed && !x.stat.HasYellow);
                    if (awayDefenders.Count() > 0)
                        awayDefenders.RandomPick().stat.HasRed = true;
                    break;
                default:
                    break;
            }
        }

        foreach (var player in UserPlayers)
        {
            if (player.stat.HasRed)
            {
                HomeCardPlayerIds.Add(player.stat.ID);
                var p = PlayerList.Get(player.stat.ID);
                if (p != null) p.stat.HasRed = true;
            }
            else if (player.stat.HasYellow)
            {
                HomeCardPlayerIds.Add(player.stat.ID);
                var p = PlayerList.Get(player.stat.ID);
                if (p != null) p.stat.HasYellow = true;
            }
        }

        var oppPlayers = GameInfo.Instance.gameType switch
        {
            GameType.GuildFriendly => UIManager.Instance.guildFriendlyOpponentInfo.deck.main,
            GameType.GuildBossFight => UIManager.Instance.guildFriendlyOpponentInfo.deck.main,
            GameType.GuildFreeMatch => UIManager.Instance.guildFriendlyOpponentInfo.deck.main,
            _ => GameInfo.Instance.OppInfo.deck.main,
        }; //GameInfo.Instance.gameType == GameType.PrimeLeague ? BF.Data.Arena.oppInfo.deck.main : BF.Data.League.oppInfo.deck.main;

        foreach (var player in OpponentPlayers)
        {
            if (player.stat.HasRed)
            {
                AwayCardPlayerIds.Add(player.stat.ID);
                var p = oppPlayers.First(x => x.stat.ID == player.stat.ID);
                if (p != null) p.stat.HasRed = true;
            }
            else if (player.stat.HasYellow)
            {
                AwayCardPlayerIds.Add(player.stat.ID);
                var p = oppPlayers.First(x => x.stat.ID == player.stat.ID);
                if (p != null) p.stat.HasYellow = true;
            }
        }
    }


    /// <summary>
    /// 
    /// </summary>
    /// <returns>
    /// 0 : 공격수
    /// 1 : 미드필더
    /// 2 : 수비수
    /// </returns>
    private int GetRandomCardPos()
    {
        var rand = UnityEngine.Random.Range(0, 100);
        return rand < 5 ? 0 : (rand < 25 ? 1 : 2);
    }

    List<int> homeStrategy = new List<int>();
    List<int> awayStrategy = new List<int>();

    public void SetRandomActionCard(bool isFirst)
    {
        List<int> homeSelectCardIndex = new List<int>();
        List<int> awaySelectCardIndex = new List<int>();

        if (isFirst)
        {
            homeStrategy.Clear();
            awayStrategy.Clear();

            foreach (var data in StrategyCardData.list)
            {
                for (int i = 0; i < data.STACK; i++)
                {
                    homeStrategy.Add(data.ID);
                }
            }

            foreach (var data in StrategyCardData.list)
            {
                for (int i = 0; i < data.STACK; i++)
                {
                    awayStrategy.Add(data.ID);
                }
            }
        }


        for (int i = 0; i < 2; i++)
        {
            int Temp = homeStrategy.RandomPick();
            homeSelectCardIndex.Add(Temp);
            homeStrategy.Remove(Temp);
        }


        foreach (int id in homeSelectCardIndex)
        {
            var data = StrategyCardData.Get(id);

            bool isSuccess = true;
            if (data.TYPE == 3 || data.TYPE == 4)
            {
                isSuccess = UnityEngine.Random.Range(0, 100) <= data.PARAM_BASIC_1;
            }

            if (data.TYPE != 6)
                TeamManager.Instance.AddCardBuff(id, isFirst ? 0 : ChainSimulator.Instance.halfIndex, isSuccess, true);
            else
            {
                var defaultPercentage = data.PARAM_BASIC_2;
                if (data.ID == 24)
                {
                    defaultPercentage += 8;
                    isSuccess = UnityEngine.Random.Range(0, 100) <= defaultPercentage;
                    ChainSimulator.Instance.HomeAddPenalty = true;
                }
                else if (data.ID == 25)
                {
                    isSuccess = UnityEngine.Random.Range(0, 100) <= defaultPercentage;
                    ChainSimulator.Instance.HomeAddFreeKick = true;
                }
            }
        }

        for (int i = 0; i < 2; i++)
        {
            int Temp = awayStrategy.RandomPick();
            awaySelectCardIndex.Add(Temp);
            awayStrategy.Remove(Temp);
        }


        foreach (int id in awaySelectCardIndex)
        {
            var data = StrategyCardData.Get(id);

            bool isSuccess = true;
            if (data.TYPE == 3 || data.TYPE == 4)
            {
                isSuccess = UnityEngine.Random.Range(0, 100) <= data.PARAM_BASIC_1;
            }

            if (data.TYPE != 6)
                TeamManager.Instance.AddCardBuff(id, isFirst ? 0 : ChainSimulator.Instance.halfIndex, isSuccess, false);
            else
            {
                var defaultPercentage = data.PARAM_BASIC_2;
                if (data.ID == 24)
                {
                    defaultPercentage += 8;
                    isSuccess = UnityEngine.Random.Range(0, 100) <= defaultPercentage;
                    ChainSimulator.Instance.AwayAddPenalty = true;
                }
                else if (data.ID == 25)
                {
                    isSuccess = UnityEngine.Random.Range(0, 100) <= defaultPercentage;
                    ChainSimulator.Instance.AwayAddFreeKick = true;
                }
            }
        }
    }

    #endregion

}
