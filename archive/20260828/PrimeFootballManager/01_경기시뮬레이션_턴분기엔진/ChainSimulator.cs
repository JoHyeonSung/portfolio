using BF.Data;
using BigFrames;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using UnityEngine;

[Serializable]
public class ShiftInstance
{
    public int index;
    public PlayerPositionsInServer pos = PlayerPositionsInServer.LWB_RWB;
    public Player inPlayer;
    public Player outPlayer;

    public PlayerStatData inPlayerStat;
    public PlayerStatData outPlayerStat;

    public float outPlayerStamina;
    public int outPlayerSkillActiveIndex;
    public int outPlayerSkillCount;
    public int outPlayerSkillSimulateCount;

    public bool isSimulateChange = false;
    public bool isPlayChange = false;
    public bool isUIChange = false;
}

[Serializable]
public struct ChainResultTimeline
{
    public enum TimelineType
    {
        Goal,
        Shift,
        CornerKick,
        FreeKick,
        PenaltyKick
    }

    public TimelineType type;
    public int time;
    /// <summary>
    /// 앞에 나오는 선수 이름 
    /// 교체시 : 들어가는 선수
    /// 골 : 골을 넣은 선수
    /// </summary>
    public int targetPlayerId;

    /// <summary>
    /// 뒤에 나오는 선수 이름
    /// 교체일 경우: 나가는 선수
    /// 골일 경우: 어시스트 선수
    /// </summary>
    public int subTargetPlayerId;
    public bool isHome;

    public ChainResultTimeline(TimelineType type, int time, int targetPlayerId, int subTargetPlayerId, bool isHome)
    {
        this.type = type;
        this.time = time;
        this.targetPlayerId = targetPlayerId;
        this.subTargetPlayerId = subTargetPlayerId;
        this.isHome = isHome;

        if (!isHome && type == TimelineType.Goal)
        {
#if UNITY_EDITOR
            Debug.Log($"[ChainTimeline] AwayGoal PlayerId : {targetPlayerId}");
#endif
        }
    }

}

public static class TimelineExtensions
{
    public static string ToDebugString(this ChainResultTimeline timeline)
    {
        return $"time : {timeline.time}\n" +
            $"type : {timeline.type}\n" +
            $"targetPlayerId : {timeline.targetPlayerId}\n" +
            $"subTargetPlayerId : {timeline.subTargetPlayerId}\n" +
            $"isHome : {timeline.isHome}";
    }
}


public class ChainStaminaInstance
{
    public int Index;
    public float HomeStamina;
    public float AwayStamina;
}

public class PatternRatingMap
{
    public List<PatternRating> patternRatings = new List<PatternRating>();
}

public class PatternRating
{
    public int[] playerIds = new int[20];
    public float[] ratings = new float[20];
}

public class SimulationChainInstance
{
    public int ChainId;
    public int SuccessPoint;
    public bool IsAway;
    public int DribbleIndex = -1;
    public int ShootingIndex = -1;
    public bool isDribble80 = true;
}

[Serializable]
public class RestoreStamina
{
    public Player player;
    public float stamina;
}


public class ChainSimulator : MonoSingleton<ChainSimulator>
{
    private const int MAX_NORMAL_PATTERN_COUNT = 25;
    private const int MAX_FORMATION_PATTERN_COUNT = 25;
    private const int MIN_NORMAL_PATTERN_COUNT = 20;
    private const int HALF_CHAIN_COUNT = 50;

    private const bool isDebug = false;

    List<ChainData> chains = new List<ChainData>();
#if UNITY_EDITOR
    public List<List<BranchCalculateData>> branchCalculateDatas = new List<List<BranchCalculateData>>();
#endif
    private List<int> chainSuccessPoint = new List<int>();
    private List<int> chainHighlightPoint = new List<int>();
    private List<bool> chainIsAwayLists = new List<bool>();
    public List<int> chainHighlightIndex = new List<int>();
    private List<List<float>> chainSuccessRates = new List<List<float>>();

    private List<ChainResultTimeline> resultTimelines = new List<ChainResultTimeline>();

    List<SimulationChainInstance> chainInstances = new List<SimulationChainInstance>();

    public int halfIndex = 0;
    public int totalCount => chains.Count;

    public int FirstInjuryIndex
    {
        get
        {
            //return QuaterChains[0].Count + QuaterChains[1].Count + firstSkillCount;
            return 5;
        }
    }

    public int SecondInjuryIndex
    {
        get
        {
            //return chains.Count - secondInjuryChains.Count;
            return 5;
        }
    }

    public int FirstHalfCount { get { return 50 + firstSkillCount; } }//return QuaterChains[0].Count + QuaterChains[1].Count + firstInjuryChains.Count + firstSkillCount; } }

    private int firstSkillCount = 0;
    private int secondSkillCount = 0;


    [SerializeField] private int homeScore = 0;
    [SerializeField] private int awayScore = 0;

    public MatchResult matchResult = new MatchResult();

    public List<int> homeMains = new List<int>();
    public List<int> awayMains = new List<int>();
    public List<int> homeSubs = new List<int>();
    public List<int> awaySubs = new List<int>();

    #region 고급 작전 카드
    public bool HomeAddFreeKick = false;
    public int HomeAddFreeKickSuccessRateIndex = 0;
    public bool HomeAddPenalty = false;
    public int HomeAddPenaltySuccessRateIndex = 0;
    public bool AwayAddFreeKick = false;
    public int AwayAddFreeKickSuccessRateIndex = 0;
    public bool AwayAddPenalty = false;
    public int AwayAddPenaltySuccessRateIndex = 0;

    public bool HomeAddCornerKickSuccessRate = false;
    public bool AwayAddCornerKickSuccessRate = false;

    public bool HomeAddCanonShoot = false;
    public bool AwayAddCanonShoot = false;
    public bool HomeAddBananaShoot = false;
    public bool AwayAddBananaShoot = false;

    public bool HomeAddProtectSkill = false;
    public bool AwayAddProtectSkill = false;
    #endregion

    [ContextMenu("CreateChains")]
    public void CreateChains()
    {
        chains.Clear();

        matchResult.Init();

        chainHighlightIndex.Clear();
        chainHighlightPoint.Clear();
        chainSuccessPoint.Clear();

        chainSuccessRates.Clear();

        chainInstances.Clear();

        resultTimelines.Clear();

        firstSkillCount = 0;
        secondSkillCount = 0;
        halfIndex = 50;

        homeMains.Clear();
        awayMains.Clear();
        homeSubs.Clear();
        awaySubs.Clear();

        HomeAddFreeKick = false;
        HomeAddPenalty = false;
        AwayAddFreeKick = false;
        AwayAddPenalty = false;

#if UNITY_EDITOR
        branchCalculateDatas.Clear();
#endif

        TeamManager.Instance.HomeBuffs.Clear();
        TeamManager.Instance.AwayBuffs.Clear();

        homeMains.AddRange(TeamManager.Instance.UserPlayerIDs);
        awayMains.AddRange(TeamManager.Instance.OpponentPlayerIDs);
        homeSubs.AddRange(TeamManager.Instance.UserSubsituteIds);
        awaySubs.AddRange(TeamManager.Instance.OpponentSubsituteIds);

        var formation = TeamManager.Instance.UserFormation;
        var formationData = FormationCombatData.Get(formation);
        #region 체인생성

        ChainAppearWeightData.RandomizeFreeKick();
        ChainAppearWeightData.RandomizeCornerKick();
        ChainAppearWeightData.SetSeed();

        // 재현 가능한 결과를 위한 시드 설정 (디버깅 시 유용)
        if (isDebug)
        {
            UnityEngine.Random.InitState(System.DateTime.Now.Millisecond);
            SimulateLog($"[ChainSimulator] Random seed initialized: {System.DateTime.Now.Millisecond}");
        }

        // New Chain Create
        chains.Clear();
        // NormalChain And SetPieceChain Create
        int rndNormalCount = UnityEngine.Random.Range(MIN_NORMAL_PATTERN_COUNT, MAX_NORMAL_PATTERN_COUNT + 1);

        // MAX_NORMAL_COUNT - rndNormalCount 만큼의 SetPiece Chain 을 생성
        // SetPiece Chain 은 ChainType의 CornerKick, FreeKick, PenaltyKick 세개의 타입으로 이루어져있음
        // SetPiece Chain 의 각 타입당 개수도 랜덤으로 생성
        int SetPieceCount = 0;
        List<ChainData> setPieceChains = new List<ChainData>();

        // HomePenalty
        int homePenaltyCount = 0;
        int awayPenaltyCount = 0;
        int homeCornerKickCount = 0;
        int awayCornerKickCount = 0;
        int homeFreeKickCount = 0;
        int awayFreeKickCount = 0;

        HomeAddFreeKick = false;
        HomeAddPenalty = false;
        AwayAddFreeKick = false;
        AwayAddPenalty = false;
        HomeAddCornerKickSuccessRate = false;
        AwayAddCornerKickSuccessRate = false;
        HomeAddCanonShoot = false;
        AwayAddCanonShoot = false;
        HomeAddBananaShoot = false;
        AwayAddBananaShoot = false;
        HomeAddProtectSkill = false;
        AwayAddProtectSkill = false;

        switch (GameInfo.Instance.gameType)
        {
            case GameType.PrimeLeague:
                homePenaltyCount = ChainAppearWeightData.GetPenaltyCountById(ChainAppearWeightData.SeedType.PrimeHome, BF.Data.Arena.playCountToday);
                awayPenaltyCount = ChainAppearWeightData.GetPenaltyCountById(ChainAppearWeightData.SeedType.PrimeAway, BF.Data.Arena.playCountToday);
                break;
            case GameType.Friendly:
                homePenaltyCount = ChainAppearWeightData.GetPenaltyCountById(ChainAppearWeightData.SeedType.FriendlyHome, BF.Data.FriendlyGame.playCount);
                awayPenaltyCount = ChainAppearWeightData.GetPenaltyCountById(ChainAppearWeightData.SeedType.FriendlyAway, BF.Data.FriendlyGame.playCount);
                break;
            default:
                homePenaltyCount = ChainAppearWeightData.GetPenaltyCountById(ChainAppearWeightData.SeedType.LeagueHome, BF.Data.League.playCount);
                awayPenaltyCount = ChainAppearWeightData.GetPenaltyCountById(ChainAppearWeightData.SeedType.LeagueAway, BF.Data.League.playCount);
                break;
        }

        ChainAppearWeightData.GetCornerKickCount(out homeCornerKickCount, out awayCornerKickCount);
        ChainAppearWeightData.GetFreeKickCount(out homeFreeKickCount, out awayFreeKickCount);

        setPieceChains.AddRange(ChainData.Get(CHAINTYPE.PenaltyKick).RandomPick(homePenaltyCount));
        setPieceChains.AddRange(ChainData.Get(CHAINTYPE.CornerKick).RandomPick(homeCornerKickCount));
        setPieceChains.AddRange(ChainData.Get(CHAINTYPE.FreeKick).RandomPick(homeFreeKickCount));

        SetPieceCount = setPieceChains.Count;

        chains.AddRange(setPieceChains);

        chains.AddRange(ChainData.Get(CHAINTYPE.Normal).RandomPick(MAX_NORMAL_PATTERN_COUNT - SetPieceCount));

        var homeFormationChains = ChainData.Get(TeamManager.Instance.UserFormation);
        for (int i = 0; i < TeamManager.Instance.homeFormationPatternPoints.Count; i++)
        {
            var pattern = TeamManager.Instance.homeFormationPatternPoints[i];
            for (int j = 0; j < pattern.point; j++)
            {
                chains.Add(homeFormationChains[i]);
            }
        }

        chainIsAwayLists.Clear();

        for (int i = 0; i < chains.Count; i++)
        {
            chainIsAwayLists.Add(false);
        }

        int halfCount = chainIsAwayLists.Count;

        rndNormalCount = UnityEngine.Random.Range(MIN_NORMAL_PATTERN_COUNT, MAX_NORMAL_PATTERN_COUNT + 1);

        // MAX_NORMAL_COUNT - rndNormalCount 만큼의 SetPiece Chain 을 생성
        // SetPiece Chain 은 ChainType의 CornerKick, FreeKick, PenaltyKick 세개의 타입으로 이루어져있음
        // SetPiece Chain 의 각 타입당 개수도 랜덤으로 생성
        SetPieceCount = 0;
        setPieceChains.Clear();

        setPieceChains.AddRange(ChainData.Get(CHAINTYPE.PenaltyKick).RandomPick(awayPenaltyCount));
        setPieceChains.AddRange(ChainData.Get(CHAINTYPE.CornerKick).RandomPick(awayCornerKickCount));
        setPieceChains.AddRange(ChainData.Get(CHAINTYPE.FreeKick).RandomPick(awayFreeKickCount));

        SetPieceCount = setPieceChains.Count;

        chains.AddRange(setPieceChains);

        chains.AddRange(ChainData.Get(CHAINTYPE.Normal).RandomPick(MAX_NORMAL_PATTERN_COUNT - SetPieceCount));

        var awayFomrationChains = ChainData.Get(TeamManager.Instance.OpponentFormation);
        for (int i = 0; i < TeamManager.Instance.awayFormationPatternPoints.Count; i++)
        {
            var pattern = TeamManager.Instance.awayFormationPatternPoints[i];
            for (int j = 0; j < pattern.point; j++)
            {
                chains.Add(awayFomrationChains[i]);
            }
        }

        for (int i = 0; i < chains.Count - halfCount; i++)
        {
            chainIsAwayLists.Add(true);
        }

        // 수정된 ShuffleWith 사용 (UnityEngine.Random, 올바른 Fisher-Yates)
        chains.ShuffleWith(chainIsAwayLists);

        SimulateSkill();

        if (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1 && !PlayerPrefs.HasKey("TUTOCHAPTER2") && PlayerPrefs.HasKey("TUTOSAVE_02") && !TurnManager.Instance.isTurnTest)
        {
            // HACK : 튜토리얼 시 고정
            chainIsAwayLists[5] = false;
            chainIsAwayLists[12] = true;
            chainIsAwayLists[70] = false;
            chains[5] = ChainData.Get(313);
            chains[12] = ChainData.Get(325);
            chains[70] = ChainData.Get(333);
        }
        else if (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1 && !PlayerPrefs.HasKey("TUTOCHAPTER2") && !PlayerPrefs.HasKey("TUTOSAVE_02") && !TurnManager.Instance.isTurnTest)
        {
            // HACK : 튜토리얼 시 고정
            chainIsAwayLists[33] = false;
            chains[33] = ChainData.Get(327);
        }

        #endregion

        string debugString = "";
        // Debug Chains
        int debugIndex = 0;
        List<string> BranchStrings;
        SaveStamina();
        ChainSimulate(out BranchStrings);

        SetSubPlayerStamina();

        RestoreShift();

        chainHighlightPoint.Clear();
        ChainSimulateActiveSkill();
        RestoreStamina();
        GetHighlight(15);
        SetMatchResult();

        #region debug

        foreach (var chain in chains)
        {
            debugString += $"{(chainHighlightIndex.Contains(debugIndex) ? "(H)" : "(D)")} ChainID : {chain.ID} {debugIndex}  {(CHAINTYPE)chain.CHAIN_TYPE} SuccessIdx : {chainSuccessPoint[debugIndex]}\n";

            if (chainHighlightIndex.Contains(debugIndex))
            {
                //debugString += BranchStrings[index] + '\n';
            }

            debugIndex++;
            if (debugIndex == 22)
            {
                debugString += "============Quater===========\n";
            }

            if (debugIndex == 45)
            {
                debugString += "============Injury===========\n";
            }

            if (debugIndex == 50)
            {
                debugString += "============Half===========\n";
            }

            if (debugIndex == 72)
            {
                debugString += "============Quater===========\n";
            }

            if (debugIndex == 95)
            {
                debugString += "============Injury===========\n";
            }

            if (debugIndex == 100)
            {
                debugString += "============End===========\n";
            }
        }

        #endregion



#if UNITY_EDITOR
        SimulateLog(debugString);
#endif
    }

    [Button]
    public void Resiumation()
    {
        ReSimulation(0);
    }

    public void ReSimulation(int index)
    {
        int homeChainCount = 0;
        int awayChainCount = 0;

        int homeFormPatternCount = 0;
        int homeNormalPatternCount = 0;
        int homeCornerKickPatternCount = 0;
        int homeFreeKickPatternCount = 0;
        int homePenaltyKickPatternCount = 0;

        int awayFormPatternCount = 0;
        int awayNormalPatternCount = 0;
        int awayCornerKickPatternCount = 0;
        int awayFreeKickPatternCount = 0;
        int awayPenaltyKickPatternCount = 0;

        int homeCanonShootPatternCount = 0;
        int homeBananaShootPatternCount = 0;
        int awayCanonShootPatternCount = 0;
        int awayBananaShootPatternCount = 0;

        Dictionary<int, int> homePrevFormationPatterns = new Dictionary<int, int>();
        Dictionary<int, int> awayPrevFormationPatterns = new Dictionary<int, int>();

        bool isFormationChange = true;

        if (TeamManager.Instance.PrevFormation.Count == 0)
        {
            isFormationChange = false;
            for (int i = index; i < chains.Count; i++)
            {
                if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Formation && !chainInstances[i].IsAway)
                {
                    if (!homePrevFormationPatterns.ContainsKey(chains[i].ID))
                        homePrevFormationPatterns[chains[i].ID] = 0;
                    homePrevFormationPatterns[chains[i].ID]++;
                }
            }
        }

        // 아웨이 팀 포메이션 패턴 카운팅
        for (int i = index; i < chains.Count; i++)
        {
            if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Formation && chainInstances[i].IsAway)
            {
                if (!awayPrevFormationPatterns.ContainsKey(chains[i].ID))
                    awayPrevFormationPatterns[chains[i].ID] = 0;
                awayPrevFormationPatterns[chains[i].ID]++;
            }
        }

        for (int i = index; i < chains.Count; i++)
        {
            if (chainInstances[i].IsAway)
            {
                if (chains[i].CHAIN_TYPE != (int)CHAINTYPE.Skill) awayChainCount++;
                if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Normal) awayNormalPatternCount++;
                else if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.CornerKick) awayCornerKickPatternCount++;
                else if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.FreeKick) awayFreeKickPatternCount++;
                else if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick) awayPenaltyKickPatternCount++;
                else if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Formation) awayFormPatternCount++;
                else if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.ActionCard)
                {
                    if (chains[i].ID == 1027) awayCanonShootPatternCount++;
                    else if (chains[i].ID == 1026) awayBananaShootPatternCount++;
                }
            }
            else
            {
                if (chains[i].CHAIN_TYPE != (int)CHAINTYPE.Skill) homeChainCount++;
                if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Normal) homeNormalPatternCount++;
                else if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.CornerKick) homeCornerKickPatternCount++;
                else if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.FreeKick) homeFreeKickPatternCount++;
                else if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick) homePenaltyKickPatternCount++;
                else if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Formation) homeFormPatternCount++;
                else if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.ActionCard)
                {
                    if (chains[i].ID == 1027) homeCanonShootPatternCount++;
                    else if (chains[i].ID == 1026) homeBananaShootPatternCount++;
                }
            }
        }

        if (index == 0)
        {
            if (HomeAddFreeKick)
            {
                homeFreeKickPatternCount++;
                homeNormalPatternCount--;
            }
            if (HomeAddPenalty)
            {
                if (homePenaltyKickPatternCount == 0)
                {
                    homePenaltyKickPatternCount++;
                    homeNormalPatternCount--;
                }
            }
            if (AwayAddFreeKick)
            {
                awayFreeKickPatternCount++;
                awayNormalPatternCount--;
            }
            if (AwayAddPenalty)
            {
                if (awayPenaltyKickPatternCount == 0)
                {
                    awayPenaltyKickPatternCount++;
                    awayNormalPatternCount--;
                }
            }
        }

        firstSkillCount = 0;
        for (int i = index; i < halfIndex; i++)
        {
            if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Skill)
            {
                firstSkillCount++;
            }
        }

        halfIndex -= firstSkillCount;

        #region 체인생성
        // 체인생성
        List<ChainData> tempChains = new List<ChainData>();
        List<bool> tempAwayList = new List<bool>();
        chains.RemoveRange(index, chains.Count - index);
        chainIsAwayLists.RemoveRange(index, chainIsAwayLists.Count - index);
        if (index == 0)
        {
            tempChains.AddRange(ChainData.Get(CHAINTYPE.Normal).RandomPick(homeNormalPatternCount - (HomeAddCanonShoot ? 1 : 0) - (HomeAddBananaShoot ? 1 : 0)));
        }
        else
        {
            tempChains.AddRange(ChainData.Get(CHAINTYPE.Normal).RandomPick(homeNormalPatternCount));
        }
        tempChains.AddRange(ChainData.Get(CHAINTYPE.CornerKick).RandomPick(homeCornerKickPatternCount));
        tempChains.AddRange(ChainData.Get(CHAINTYPE.FreeKick).RandomPick(homeFreeKickPatternCount));
        tempChains.AddRange(ChainData.Get(CHAINTYPE.PenaltyKick).RandomPick(homePenaltyKickPatternCount));
        if (isFormationChange)
        {
            var homeFormationChains = ChainData.Get(TeamManager.Instance.UserFormation);

            int defaultPoint = homeFormPatternCount / homeFormationChains.Count;
            int remainPoint = homeFormPatternCount % homeFormationChains.Count;

            // homeFormPatternCount 만큼 homeFormationChains에서 순차적으로 뽑아서 추가
            for (int i = 0; i < homeFormationChains.Count; i++)
            {
                tempChains.AddRange(Enumerable.Repeat(homeFormationChains[i], defaultPoint + (i < remainPoint ? 1 : 0)));
            }
        }
        else
        {
            var homeFormationChains = ChainData.Get(TeamManager.Instance.UserFormation);

            foreach (var pattern in homePrevFormationPatterns)
            {
                var chain = homeFormationChains.Find(x => x.ID == pattern.Key);
                tempChains.AddRange(Enumerable.Repeat(chain, pattern.Value));
            }
        }
        if (index == 0)
        {
            if (HomeAddCanonShoot)
            {
                tempChains.Add(ChainData.Get(1027));
            }
            if (HomeAddBananaShoot)
            {
                tempChains.Add(ChainData.Get(1026));
            }
        }

        tempAwayList.AddRange(Enumerable.Repeat(false, homeChainCount));

        tempChains.AddRange(ChainData.Get(CHAINTYPE.Normal).RandomPick(awayNormalPatternCount - (AwayAddCanonShoot ? 1 : 0) - (AwayAddBananaShoot ? 1 : 0)));
        tempChains.AddRange(ChainData.Get(CHAINTYPE.CornerKick).RandomPick(awayCornerKickPatternCount));
        tempChains.AddRange(ChainData.Get(CHAINTYPE.FreeKick).RandomPick(awayFreeKickPatternCount));
        tempChains.AddRange(ChainData.Get(CHAINTYPE.PenaltyKick).RandomPick(awayPenaltyKickPatternCount));

        {
            var awayFormationChains = ChainData.Get(TeamManager.Instance.OpponentFormation);

            foreach (var pattern in awayPrevFormationPatterns)
            {
                var chain = awayFormationChains.Find(x => x.ID == pattern.Key);
                tempChains.AddRange(Enumerable.Repeat(chain, pattern.Value));
            }
        }
        if (index == 0)
        {
            if (AwayAddCanonShoot)
            {
                tempChains.Add(ChainData.Get(1027));
            }
            if (AwayAddBananaShoot)
            {
                tempChains.Add(ChainData.Get(1026));
            }
        }

        tempAwayList.AddRange(Enumerable.Repeat(true, awayChainCount));

        tempChains.ShuffleWith(tempAwayList);

        chains.AddRange(tempChains);
        chainIsAwayLists.AddRange(tempAwayList);

#if UNITY_EDITOR
        for (int i = 0; i < chains.Count; i++)
        {
            if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.ActionCard)
            {
                Debug.Log($"ActionCardPattern Index : {i} {chains[i].ID}");
            }
        }
#endif

        if (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1 && !PlayerPrefs.HasKey("TUTOCHAPTER2") && PlayerPrefs.HasKey("TUTOSAVE_02") && !TurnManager.Instance.isTurnTest)
        {
            // HACK : 튜토리얼 시 고정
            chainIsAwayLists[5] = false;
            chainIsAwayLists[12] = true;
            chainIsAwayLists[70] = false;
            chains[5] = ChainData.Get(313);
            chains[12] = ChainData.Get(325);
            chains[70] = ChainData.Get(333);
        }
        else if (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1 && !PlayerPrefs.HasKey("TUTOCHAPTER2") && !PlayerPrefs.HasKey("TUTOSAVE_02") && !TurnManager.Instance.isTurnTest)
        {
            // HACK : 튜토리얼 시 고정
            chainIsAwayLists[33] = false;
            chains[33] = ChainData.Get(327);
        }

        #endregion

        #region 스킬시뮬레이션
        // 스킬시뮬레이션

        activeIndices.RemoveAll(x => x >= index);

        foreach (var player in TeamManager.Instance.UserPlayers)
        {
            if (player.skillActiveIndex >= index)
            {
                var skillId = player.stat.S_SKILL;
                SetPlayerSkillIndex(player, skillId);
            }
        }

        foreach (var player in TeamManager.Instance.OpponentPlayers)
        {
            if (player.skillActiveIndex >= index)
            {
                var skillId = player.stat.S_SKILL;
                SetPlayerSkillIndex(player, skillId, true);
            }
        }
        #endregion

        #region 체인 시뮬레이션
        // 체인 시뮬레이션
        List<string> debugString = new List<string>();
        SaveStamina();

        ChainSimulate(out debugString, index);
        int deleteCount = chainHighlightIndex.Count(x => x >= index);
        chainHighlightIndex.RemoveAll((x) => x >= index);
        chainHighlightPoint.Clear();

        SetSubPlayerStamina();

        RestoreShift(index);
        ChainSimulateActiveSkill(index);
        RestoreStamina();
        GetHighlight(deleteCount, index);
        SetMatchResult(index);
        SetChainToTurnManager(index);
        #endregion
    }

    private void CalculatePlayerRating()
    {
        foreach (var player in TeamManager.Instance.UserPlayers)
        {
            player.goalCount = 0;
        }
        foreach (var player in TeamManager.Instance.OpponentPlayers)
        {
            player.goalCount = 0;
        }

        for (int i = 0; i < chains.Count; i++)
        {
            Turn currentTurn = ChainData.GetTurn(chains[i].ID);
            int successPoint = chainSuccessPoint[i];
            bool isAway = chainIsAwayLists[i];

            if (currentTurn == null)
            {
#if UNITY_EDITOR
                Debug.LogError($"Chain ID : {chains[i].ID} Turn is null");
#endif
            }

            if (currentTurn.branches == null || currentTurn.branches.Length == 0 || currentTurn.branches.Length < successPoint)
            {
#if UNITY_EDITOR
                Debug.LogError($"Chain ID : {chains[i].ID} Branches is null or 0");
#endif
            }

            if (successPoint == currentTurn.branches.Length)
            {
                var branch = currentTurn.branches[currentTurn.branches.Length - 1];

                string attackerName = branch.conditionTargetPlayer.name;
                string defenderName = branch.conditionDeffensePlayer.name;

                if (isAway)
                {
                    attackerName += "_A";
                    defenderName = defenderName.Replace("_A", "");
                }
                SimulateLog($"Chain ID : {currentTurn.turnID}, attacker : {attackerName}, defender : {defenderName}");

                Player targetPlayer = TeamManager.Instance.GetPlayer(attackerName);
                Player defensePlayer = TeamManager.Instance.GetPlayer(defenderName);

                //targetPlayer.goalCount++;
            }
        }
    }

    List<ChainStaminaInstance> staminaMaps = new();

    public void ChainSimulate(out List<string> debugString, int startIndex = 0)
    {
        debugString = new List<string>();

        int index = startIndex;
        bool firstHalf = true;

        if (startIndex == 0)
        {
            chainSuccessPoint.Clear();
            chainSuccessRates.Clear();
            staminaMaps.Clear();
            TeamManager.Instance.InitPlayerStamina();
            SimulateHomeShift(true);
            SimulateAwayShift(true);

            chainInstances.Clear();

#if UNITY_EDITOR
            branchCalculateDatas.Clear();
#endif
        }
        else
        {
            // Remove existing simulation data from the substitution point onwards
            if (chainSuccessPoint.Count > startIndex)
            {
                chainSuccessPoint.RemoveRange(startIndex, chainSuccessPoint.Count - startIndex);
            }
            if (chainSuccessRates.Count > startIndex)
            {
                chainSuccessRates.RemoveRange(startIndex, chainSuccessRates.Count - startIndex);
            }
            if (staminaMaps.Count > startIndex)
            {
                staminaMaps.RemoveRange(startIndex, staminaMaps.Count - startIndex);
            }
            if (chainInstances.Count > startIndex)
            {
                chainInstances.RemoveRange(startIndex, chainInstances.Count - startIndex);
            }

            // float InitHomeStamina = 0;
            // float InitAwayStamina = 0;

            // for (int i = 0; i < staminaMaps.Count; i++)
            // {
            //     InitHomeStamina += staminaMaps[i].HomeStamina;
            //     InitAwayStamina += staminaMaps[i].AwayStamina;
            // }

            // TeamManager.Instance.InitPlayerStamina();

            // TeamManager.Instance.IncreaseUserPlayerStamina(InitHomeStamina);
            // TeamManager.Instance.IncreaseOpponentPlayerStamina(InitAwayStamina);

            SimulateHomeShift(true, startIndex);
            SimulateAwayShift(true, startIndex);

#if UNITY_EDITOR
            branchCalculateDatas.RemoveRange(startIndex, branchCalculateDatas.Count - startIndex);
#endif
        }

        restoreStaminaMap.Clear();

        DataHomeShift(startIndex);
        DataAwayShift(startIndex);

        if (startIndex >= halfIndex)
        {
            firstHalf = false;
        }

        for (int i = startIndex; i < chains.Count; i++)
        {
            if (i == HALF_CHAIN_COUNT)
            {
                TeamManager.Instance.RecoveryUserPlayerStamina(TeamManager.Instance.UserFormation);

                TeamManager.Instance.RecoveryOppPlayerStamina(TeamManager.Instance.OpponentFormation);

                firstHalf = false;

            }

            bool isShift = CheckShift(i);
            CheckDataShift(i);

            TeamManager.Instance.InitPlayersStatBuff();

            SaveStaminaMap(i);

            SetStatIncreasementBySkill(i);
            SetStatIncreasementByActionCard(i);

            var chain = chains[i];
            bool isAway = chainIsAwayLists[i];
            List<float> rates = new List<float>();

#if UNITY_EDITOR
            List<BranchCalculateData> branchCalculateDataList = new List<BranchCalculateData>();
#endif
            var turn = ChainData.GetTurn(chain.ID);

            var ChainInstance = new SimulationChainInstance();

            int successPoint = 0;

            string debugTacticStaminaString = "";

            string chainDebugString = "";

            ChainStaminaInstance staminaMap = new();

            turn.ShootingIndex = 0;

            float userFormationStaminaUse = FormationCombatData.Get(TeamManager.Instance.UserFormation).STEMINA_USE;

            float opponentFormationStaminaUse = FormationCombatData.Get(TeamManager.Instance.OpponentFormation).STEMINA_USE;

            float userTaticStaminaUse = 0;
            float opponentTaticStaminaUse = 0;

            userTaticStaminaUse = TeamManager.Instance.IncreaseUserPlayerStamina(firstHalf);
            opponentTaticStaminaUse = TeamManager.Instance.IncreaseOpponentPlayerStamina(firstHalf);

            staminaMap.Index = index;
            staminaMap.HomeStamina -= userFormationStaminaUse + userTaticStaminaUse;
            staminaMap.AwayStamina -= opponentFormationStaminaUse + opponentTaticStaminaUse;

            staminaMaps.Add(staminaMap);

            if (turn.GetChainType() == CHAINTYPE.Formation || turn.GetChainType() == CHAINTYPE.Normal)
            {

                for (int j = 0; j < turn.branches.Length; j++)
                {
                    var branch = turn.branches[j];
                    if (branch == null)
                    {
#if UNITY_EDITOR
                        Debug.LogError($"Chain ID : {chain.ID} 의 {j + 1}번째 Branch가 없습니다.");
#endif
                    }

                    // turn.branches.Length가 1인건 세트피스밖에 없기때문에 세트피스 제외 조건 추가
                    if (turn.branches.Length != 1 && j == turn.branches.Length - 1)
                    {
                        // 0 - 0, 1 - [0,1], 2 - [0,1,2]
                        int randShootingIndex = UnityEngine.Random.Range(0, turn.ShootingBranches.Length + 1);
                        if (randShootingIndex != 0)
                        {
                            branch = turn.ShootingBranches[randShootingIndex - 1];
                            turn.ShootingIndex = randShootingIndex;
                        }
                    }

                    SimulateLog($"Chain ID : {turn.turnID}, attacker : {branch.conditionTargetPlayer.branchPos}, defender : {branch.conditionDeffensePlayer}");

                    Player targetPlayer = TeamManager.Instance.GetPlayer(branch.conditionTargetPlayer.branchPos, !isAway);
                    Player defensePlayer = TeamManager.Instance.GetPlayer(branch.conditionDeffensePlayer.branchPos, isAway);

                    if (targetPlayer != null && defensePlayer != null)
                    {

                        // 인덱스 설정
                        int attStatIndex1 = chain.GetStatIndex(j, turn.ShootingIndex, false, true);
                        int attStatIndex2 = chain.GetStatIndex(j, turn.ShootingIndex, false, false);
                        int defStatIndex1 = chain.GetStatIndex(j, turn.ShootingIndex, true, true);
                        int defStatIndex2 = chain.GetStatIndex(j, turn.ShootingIndex, true, false);

                        // 현재 분기가 드리블 분기이고 우리팀 공격일때
                        if (j == turn.DribbleBranch - 1 && turn.isAway == false)
                        {
                            // 드리블 스탯만 분기판단일때
                            if (attStatIndex1 == 5 && attStatIndex2 == 0)
                            {
                                // 드리블 스탯이 80 이상일때
                                if (targetPlayer.Stat(5) >= 80 && targetPlayer.Stat(5) < 90)
                                {
                                    turn.DribbleIndex = UnityEngine.Random.Range(0, turn.Dribble80Branches.Length + 1);
                                    ChainInstance.isDribble80 = true;
                                }
                                else if (targetPlayer.Stat(5) >= 90)
                                {
                                    turn.DribbleIndex = UnityEngine.Random.Range(0, turn.Dribble90Branches.Length + 1);
                                    ChainInstance.isDribble80 = false;
                                }
                            }
                        }

                        //bool condition = branch.CalculateCondition(
                        //    (CHAINTYPE)chain.CHAIN_TYPE,
                        //    i, isAway, j, turn.branches.Length,
                        //    firstHalf, targetPlayer, defensePlayer, 
                        //    attStatIndex1, attStatIndex2, 
                        //    defStatIndex1, defStatIndex2, 
                        //    out float successRate, 
                        //    out string tempChainDebugString);

                        bool condition = branch.CalculateCondition
                        (
                        ChainID: chain.ID,
                        ChainIndex: i,
                        isAway: isAway,
                        isFirstHalf: firstHalf,
                        branchIndex: j,
                        targetPos: branch.conditionTargetPlayer.branchPos,
                        subTargetPos: branch.conditionSubTargetPlayer ?? PlayerPositionInBranch.None,
                        defensePos: branch.conditionDeffensePlayer.branchPos,
                        subDefensePos: branch.conditionSubDeffensePlayer ?? PlayerPositionInBranch.None,
                        out float successRate,
                        out string tempChainDebugString,
#if UNITY_EDITOR
                        out BranchCalculateData branchCalculateData,
#endif
                        successRateFactor: (j == turn.branches.Length - 1) ? GetSuccessRateFactor(i, !isAway) : 1f,
                        shootingIndex: turn.ShootingIndex
                        );

                        if (condition == false && isAway == false)
                        {
                            targetPlayer.stat.PlayerMatchResult.failCount++;
                        }


                        chainDebugString += tempChainDebugString;
                        chainDebugString += '\n';
                        rates.Add(successRate);
#if UNITY_EDITOR
                        branchCalculateDataList.Add(branchCalculateData);
#endif

                        if (condition)
                            targetPlayer.MatchRating += UnityEngine.Random.Range(0.1f, 0.2f);
                        else
                            defensePlayer.MatchRating += UnityEngine.Random.Range(0.1f, 0.2f);

                        if (condition)
                        {
                            successPoint++;
                        }
                        else
                        {
                            break;
                        }
                    }
                }
            }
            else                                // SetPiece 처리
            {
                var branch = turn.branches[0];

                Player targetPlayer = TeamManager.Instance.GetPlayer(branch.conditionTargetPlayer.branchPos, !isAway);
                Player defensePlayer = TeamManager.Instance.GetPlayer(branch.conditionDeffensePlayer.branchPos, isAway);

                //Player targetPlayer = TeamManager.Instance.UserPlayers.FirstOrDefault(p => p.name == branch.conditionTargetPlayer.name);
                //Player defensePlayer = TeamManager.Instance.OpponentPlayers.FirstOrDefault(p => p.name == branch.conditionDeffensePlayer.name);

                //TeamManager.Instance.IncreasePlayerStamina(targetPlayer, -chain.STEMINA_USE);
                //TeamManager.Instance.IncreasePlayerStamina(defensePlayer, -chain.STEMINA_USE);

                if (targetPlayer != null && defensePlayer != null)
                {
                    var targetPos = turn.branches[0].conditionTargetPlayer.branchPos;
                    var subTargetPos = turn.branches[0].conditionSubTargetPlayer ?? PlayerPositionInBranch.None;
                    var defensePos = turn.branches[0].conditionDeffensePlayer.branchPos;
                    var subDefensePos = turn.branches[0].conditionSubDeffensePlayer ?? PlayerPositionInBranch.None;

                    bool condition = branch.CalculateCondition
                        (
                        ChainID: chain.ID,
                        ChainIndex: i,
                        isAway: isAway,
                        isFirstHalf: firstHalf,
                        branchIndex: 0,
                        targetPos: turn.branches[0].conditionTargetPlayer.branchPos,
                        subTargetPos: turn.branches[0].conditionSubTargetPlayer ?? PlayerPositionInBranch.None,
                        defensePos: turn.branches[0].conditionDeffensePlayer.branchPos,
                        subDefensePos: turn.branches[0].conditionSubDeffensePlayer ?? PlayerPositionInBranch.None,
                        out float successRate,
                        out string tempChainDebugString,
#if UNITY_EDITOR
                        out BranchCalculateData branchCalculateData,
#endif
                        successRateFactor: GetSuccessRateFactor(i, !isAway),
                        shootingIndex: turn.ShootingIndex
                        );


                    chainDebugString += tempChainDebugString;
                    chainDebugString += '\n';
                    rates.Add(successRate);
#if UNITY_EDITOR
                    branchCalculateDataList.Add(branchCalculateData);
#endif

                    if (condition)
                        targetPlayer.MatchRating += UnityEngine.Random.Range(0.1f, 0.2f);
                    else
                        defensePlayer.MatchRating += UnityEngine.Random.Range(0.1f, 0.2f);

                    if (condition)
                    {
                        successPoint++;
                    }
                }
            }

#if UNITY_EDITOR
            branchCalculateDatas.Add(branchCalculateDataList);
#endif


            #region Debug
            string Debug_ChainStaminaUseString = $"Chain Simulate {index}\n";

            debugTacticStaminaString += $"User : {userTaticStaminaUse} Opponent : {opponentTaticStaminaUse}\n";

            Debug_ChainStaminaUseString += $"UserStaminaUses \n";
            Debug_ChainStaminaUseString += $"User : {userFormationStaminaUse} Opponent : {opponentFormationStaminaUse} \n";
            Debug_ChainStaminaUseString += $"PlayerStaminaUses \n";

            foreach (var player in TeamManager.Instance.UserPlayers)
            {
                Debug_ChainStaminaUseString += $"{player.name} : {player.stamina} ";
            }
            Debug_ChainStaminaUseString += "\n";
            Debug_ChainStaminaUseString += $"OpponentStaminaUses \n";
            foreach (var player in TeamManager.Instance.OpponentPlayers)
            {
                Debug_ChainStaminaUseString += $"{player.name} : {player.stamina} ";
            }
            Debug_ChainStaminaUseString += "\n";

            Debug_ChainStaminaUseString += debugTacticStaminaString;

            SimulateLog(Debug_ChainStaminaUseString);

            SimulateLog(chainDebugString);

            debugString.Add(Debug_ChainStaminaUseString);
            #endregion

            ChainInstance.ChainId = chain.ID;
            ChainInstance.SuccessPoint = successPoint;
            ChainInstance.IsAway = isAway;
            ChainInstance.ShootingIndex = turn.ShootingIndex;
            ChainInstance.DribbleIndex = turn.DribbleIndex;

            turn.ShootingIndex = 0;
            turn.DribbleIndex = 0;

            //turn.successIndex = successPoint;

            chainSuccessPoint.Add(successPoint);
            chainSuccessRates.Add(rates);
            chainInstances.Add(ChainInstance);
            index++;
        }
    }

    public float GetSuccessRate(int turnIndex, int branchIndex)
    {
        if (TurnManager.Instance.isTurnTest
            || chainSuccessRates.Count <= turnIndex
            || chainSuccessRates[turnIndex] == null
            || chainSuccessRates[turnIndex].Count <= branchIndex)
            return 0;
        return chainSuccessRates[turnIndex][branchIndex];
    }


    public void SetChainToTurnManager(int startIndex = 0)
    {
        if (startIndex == 0)
            TurnManager.Instance.turns.Clear();
        else
            TurnManager.Instance.turns.RemoveRange(startIndex, TurnManager.Instance.turns.Count - startIndex);

        for (int i = 0; i < chains.Count; i++)
        {
            if (chains[i].ID != chainInstances[i].ChainId)
            {
#if UNITY_EDITOR
                Debug.LogError($"{i} Index의 Chain ID : {chains[i].ID} 와 ChainInstance ID : {chainInstances[i].ChainId} 가 다릅니다.");
#endif
                break;
            }
        }

        for (int i = 0; i < chains.Count; i++)
        {
            if (i < startIndex)
                continue;

            var chain = chains[i];
            var turn = ChainData.GetTurn(chain.ID);
            if (turn != null)
            {
                // Shooting Index 와 DribbleIndex , isDribble80 을 Log로 출력
                //Debug.Log($"[SetChainToTurnManager] {i} {turn.turnID} {chainInstances[i].ShootingIndex} {chainInstances[i].DribbleIndex} {chainInstances[i].isDribble80}");
                var newTurn = new Turn(turn, chainInstances[i].ShootingIndex, chainInstances[i].DribbleIndex, chainInstances[i].isDribble80);
                newTurn.successIndex = chainInstances[i].SuccessPoint;
                newTurn.isAway = chainInstances[i].IsAway;
                newTurn.isHighlight = chainHighlightIndex.Contains(i);
                if (chainHighlightIndex.Contains(i))
                {
                    newTurn.highlightIndex = i;
                }
                TurnManager.Instance.turns.Add(newTurn);
            }
        }

        if (!TurnManager.Instance.isShowHomeFailInOnlyGoal)
        {
            List<int> tempIndexList = new List<int>();
            for (int i = startIndex; i < TurnManager.Instance.turns.Count; i++)
            {
                var chain = chains[i];
                var chainInstance = chainInstances[i];
                if (chainInstance.IsAway || chainInstance.SuccessPoint != chain.CHAIN_NUM - 1 || chain.IsSkillChain)
                {
                    continue;
                }

                tempIndexList.Add(i);
            }

            if (tempIndexList.Count > 0)
            {
                int randomIndex = tempIndexList.RandomPick();
                TurnManager.Instance.homeFailOnlyGoalIndex = randomIndex;
            }
        }

        if (!TurnManager.Instance.isShowAwayFailInOnlyGoal)
        {
            List<int> tempIndexList = new List<int>();
            for (int i = startIndex; i < TurnManager.Instance.turns.Count; i++)
            {
                var chain = chains[i];
                var chainInstance = chainInstances[i];
                if (!chainInstance.IsAway || chainInstance.SuccessPoint != chain.CHAIN_NUM - 1 || chain.IsSkillChain)
                {
                    continue;
                }

                tempIndexList.Add(i);
            }

            if (tempIndexList.Count > 0)
            {
                int randomIndex = tempIndexList.RandomPick();
                TurnManager.Instance.awayFailOnlyGoalIndex = randomIndex;
            }
        }
    }

    public List<ShiftInstance> homeShiftInstances = new List<ShiftInstance>();
    public List<ShiftInstance> awayShiftInstances = new List<ShiftInstance>();

    // 교체 시뮬레이션
    public void SimulateHomeShift(bool isClear = false, int clearIndex = 0)
    {
        if (isClear)
        {
            homeShiftInstances.RemoveAll(x => x.index >= clearIndex);
        }


        for (int i = 0; i < TeamManager.Instance.HomeShiftInstances.Count; i++)
        {
            var shiftInfo = TeamManager.Instance.HomeShiftInstances[i];
            if (shiftInfo.ShiftIndex < clearIndex) continue;
            ShiftInstance shiftInstance = new ShiftInstance();
            shiftInstance.index = shiftInfo.ShiftIndex;
            shiftInstance.inPlayer = TeamManager.Instance.GetPlayerById(shiftInfo.InPlayerId);
            shiftInstance.outPlayer = TeamManager.Instance.GetPlayerById(shiftInfo.OutPlayerId);

            homeShiftInstances.Add(shiftInstance);
        }
    }

    public void SimulateAwayShift(bool isClear = false, int clearIndex = 0)
    {
        if (isClear)
        {
            // awayShiftInstances에서 index가 clearIndex보다 큰 ShiftInstance를 제거
            awayShiftInstances.RemoveAll(x => x.index >= clearIndex);
        }

        for (int i = 0; i < TeamManager.Instance.AwayShiftInstances.Count; i++)
        {
            var shiftInfo = TeamManager.Instance.AwayShiftInstances[i];
            if (shiftInfo.ShiftIndex < clearIndex) continue;
            ShiftInstance shiftInstance = new ShiftInstance();
            shiftInstance.index = shiftInfo.ShiftIndex;
            shiftInstance.inPlayer = TeamManager.Instance.GetPlayerById(shiftInfo.InPlayerId, true);
            shiftInstance.outPlayer = TeamManager.Instance.GetPlayerById(shiftInfo.OutPlayerId, true);

            awayShiftInstances.Add(shiftInstance);
        }
    }

    public bool CheckShift(int index)
    {
        bool isShift = false;
        for (int i = 0; i < homeShiftInstances.Count; i++)
        {
            if (homeShiftInstances[i].index <= index)
            {
                var target = homeShiftInstances[i];

                if (target.isSimulateChange)
                    continue;

                var inPlayer = homeShiftInstances[i].inPlayer;
                var outPlayer = homeShiftInstances[i].outPlayer;

                target.pos = outPlayer.formationPos;
                target.inPlayerStat = inPlayer.stat;
                target.outPlayerStat = outPlayer.stat;
                target.outPlayerStamina = outPlayer.stamina;
                target.outPlayerSkillActiveIndex = outPlayer.skillActiveIndex;
                target.outPlayerSkillCount = outPlayer.skillCount;
                target.outPlayerSkillSimulateCount = outPlayer.skillSimulateCount;

                outPlayer.stat = inPlayer.stat;
                outPlayer.stamina = inPlayer.stamina;
                outPlayer.skillActiveIndex = inPlayer.skillActiveIndex;
                outPlayer.skillCount = inPlayer.skillCount;
                outPlayer.skillSimulateCount = inPlayer.skillSimulateCount;

                SimulateLog($"[Sim.Shift] (Home) ({index}) OutPlayer {outPlayer.name} InPlayer {inPlayer.name}");

                target.isSimulateChange = true;
                isShift = true;
            }
        }

        for (int i = 0; i < awayShiftInstances.Count; i++)
        {
            if (awayShiftInstances[i].index <= index)
            {
                var target = awayShiftInstances[i];

                if (target.isSimulateChange)
                    continue;

                var inPlayer = awayShiftInstances[i].inPlayer;
                var outPlayer = awayShiftInstances[i].outPlayer;

                target.pos = outPlayer.formationPos;
                target.inPlayerStat = inPlayer.stat;
                target.outPlayerStat = outPlayer.stat;
                target.outPlayerStamina = outPlayer.stamina;
                target.outPlayerSkillActiveIndex = outPlayer.skillActiveIndex;
                target.outPlayerSkillCount = outPlayer.skillCount;
                target.outPlayerSkillSimulateCount = outPlayer.skillSimulateCount;

                outPlayer.stat = inPlayer.stat;
                outPlayer.stamina = inPlayer.stamina;
                outPlayer.skillActiveIndex = inPlayer.skillActiveIndex;
                outPlayer.skillCount = inPlayer.skillCount;
                outPlayer.skillSimulateCount = inPlayer.skillSimulateCount;

                SimulateLog($"[Sim.Shift] (Away) ({index}) OutPlayer {outPlayer.name} InPlayer {inPlayer.name}");

                target.isSimulateChange = true;
                isShift = true;
            }
        }

        return isShift;
    }
    /*
    homeMains.Clear();
    awayMains.Clear();
    homeSubs.Clear();
    awaySubs.Clear();
    */

    #region Data Player Shift
    public void DataHomeShift(int index)
    {
        for (int i = 0; i < TeamManager.Instance.HomeSubstitutions.Count; i++)
        {
            var shiftInfo = TeamManager.Instance.HomeSubstitutions[i];
            int targetIndex = shiftInfo.substitutionTime > 45 ? shiftInfo.substitutionTime + 5 : shiftInfo.substitutionTime;
            if (targetIndex < index)
            {
                var tempPlayer = homeMains[shiftInfo.mainSlot];
                homeMains[shiftInfo.mainSlot] = homeSubs[shiftInfo.subSlot];
                homeSubs[shiftInfo.subSlot] = tempPlayer;
            }
        }
    }

    public void DataAwayShift(int index)
    {
        for (int i = 0; i < TeamManager.Instance.AwaySubstitutions.Count; i++)
        {
            var shiftInfo = TeamManager.Instance.AwaySubstitutions[i];
            int targetIndex = shiftInfo.substitutionTime > 45 ? shiftInfo.substitutionTime + 5 : shiftInfo.substitutionTime;
            if (targetIndex < index)
            {
                var tempPlayer = awayMains[shiftInfo.mainSlot];
                awayMains[shiftInfo.mainSlot] = awaySubs[shiftInfo.subSlot];
                awaySubs[shiftInfo.subSlot] = tempPlayer;
            }
        }
    }

    public void CheckDataShift(int index)
    {
        for (int i = 0; i < TeamManager.Instance.HomeSubstitutions.Count; i++)
        {
            var subs = TeamManager.Instance.HomeSubstitutions[i];
            var targetIndex = subs.substitutionTime > 45 ? subs.substitutionTime + 5 : subs.substitutionTime;
            if (targetIndex < index)
                continue;
            if (targetIndex == index)
            {
                var tempPlayer = homeMains[subs.mainSlot];
                homeMains[subs.mainSlot] = homeSubs[subs.subSlot];
                homeSubs[subs.subSlot] = tempPlayer;
            }
        }

        for (int i = 0; i < TeamManager.Instance.AwaySubstitutions.Count; i++)
        {
            var subs = TeamManager.Instance.AwaySubstitutions[i];
            var targetIndex = subs.substitutionTime > 45 ? subs.substitutionTime + 5 : subs.substitutionTime;
            if (targetIndex < index)
                continue;
            if (targetIndex == index)
            {
                var tempPlayer = awayMains[subs.mainSlot];
                awayMains[subs.mainSlot] = awaySubs[subs.subSlot];
                awaySubs[subs.subSlot] = tempPlayer;
            }
        }
    }

    public void RestoreDataShift()
    {
        homeMains.Clear();
        homeSubs.Clear();
        awayMains.Clear();
        awaySubs.Clear();

        homeMains.AddRange(TeamManager.Instance.UserPlayerIDs);
        homeSubs.AddRange(TeamManager.Instance.UserSubsituteIds);
        awayMains.AddRange(TeamManager.Instance.OpponentPlayerIDs);
        awaySubs.AddRange(TeamManager.Instance.OpponentSubsituteIds);
    }

    #endregion

    List<RestoreStamina> restoreStaminas = new List<RestoreStamina>();
    Dictionary<int, List<RestoreStamina>> restoreStaminaMap = new Dictionary<int, List<RestoreStamina>>();

    public void SaveStamina()
    {
        restoreStaminas.Clear();

        foreach (var player in TeamManager.Instance.PlayersWithSubs)
        {
            restoreStaminas.Add(new RestoreStamina()
            {
                player = player,
                stamina = player.stamina
            });
        }
    }

    public void SaveStaminaMap(int index)
    {
        List<RestoreStamina> restoreStaminas = new List<RestoreStamina>();

        if (restoreStaminaMap.ContainsKey(index))
        {
            restoreStaminaMap[index].Clear();
            restoreStaminas = restoreStaminaMap[index];
        }

        foreach (var player in TeamManager.Instance.PlayersWithSubs)
        {
            restoreStaminas.Add(new RestoreStamina()
            {
                player = player,
                stamina = player.stamina
            });
        }

        restoreStaminaMap[index] = restoreStaminas; // Add → 대입으로 변경
    }

    public void GetStaminaFromMap(int index, Player player)
    {
        if (restoreStaminaMap.ContainsKey(index))
        {
            var restoreStamina = restoreStaminaMap[index].Find(x => x.player == player);
            if (restoreStamina != null)
            {
                player.stamina = restoreStamina.stamina;
            }
        }
        else
        {
#if UNITY_EDITOR
            Debug.LogError($"Stamina map does not contain index {index}");
#endif
        }
    }

    public void SetSubPlayerStamina()
    {
        matchResult.InitSubPlayersStamina();
        for (int i = 0; i < TeamManager.Instance.HomeShiftInstances.Count; i++)
        {
            var instance = TeamManager.Instance.HomeShiftInstances[i];
            var target = TeamManager.Instance.GetPlayerById(instance.InPlayerId);
            if (target != null)
            {
                matchResult.subPlayerStaminaList[instance.InPlayerId] = target.StaminaPenalty;
            }
        }
    }

    public void RestoreStamina()
    {
        foreach (var item in restoreStaminas)
        {
            item.player.stamina = item.stamina;
        }
    }

    public void RestoreShift(int index = 0)
    {
        for (int i = 0; i < homeShiftInstances.Count; i++)
        {
            var instance = homeShiftInstances[i];
            if (instance.index < index)
                continue;
            instance.outPlayer.stat = instance.outPlayerStat;
            instance.outPlayer.stamina = instance.outPlayerStamina;
            instance.outPlayer.skillActiveIndex = instance.outPlayerSkillActiveIndex;
            instance.outPlayer.skillCount = instance.outPlayerSkillCount;
            instance.outPlayer.skillSimulateCount = instance.outPlayerSkillSimulateCount;

        }
        for (int i = 0; i < awayShiftInstances.Count; i++)
        {
            var instance = awayShiftInstances[i];
            if (instance.index < index)
                continue;
            instance.outPlayer.stat = instance.outPlayerStat;
            instance.outPlayer.stamina = instance.outPlayerStamina;
            instance.outPlayer.skillActiveIndex = instance.outPlayerSkillActiveIndex;
            instance.outPlayer.skillCount = instance.outPlayerSkillCount;
            instance.outPlayer.skillSimulateCount = instance.outPlayerSkillSimulateCount;

        }
    }
    List<int> passiveSkillIndicies = new List<int>();
    List<int> activeSkillIndicies = new List<int>();

    List<int> activeIndices = new();

    // 스킬 시뮬레이션
    public void SimulateSkill()
    {
        var userPlayers = TeamManager.Instance.UserPlayers;
        var opponentPlayers = TeamManager.Instance.OpponentPlayers;
        var userSubstitutes = TeamManager.Instance.UserSubstitutes;
        var opponentSubstitutes = TeamManager.Instance.OpponentSubstitutes;

        activeIndices.Clear();

        foreach (var player in userPlayers)
        {
            var skillId = player.stat.S_SKILL;
            SetPlayerSkillIndex(player, skillId);
        }

        foreach (var player in opponentPlayers)
        {
            var skillId = player.stat.S_SKILL;
            SetPlayerSkillIndex(player, skillId, true);
        }
    }

    private void SetPlayerSkillIndex(Player player, int skillId, bool isAway = false)
    {
        if (skillId == 0)
            return;

        if (isAway)
        {
            if (TeamManager.Instance.OpponentSubsituteIds.Contains(player.stat.ID))
            {
                player.skillActiveIndex = 999;
                return;
            }
        }
        else
        {
            if (TeamManager.Instance.UserSubsituteIds.Contains(player.stat.ID))
            {
                player.skillActiveIndex = 999;
                return;
            }
        }
        if ((PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1 && !PlayerPrefs.HasKey("TUTOCHAPTER2") && PlayerPrefs.HasKey("TUTOSAVE_02") && !TurnManager.Instance.isTurnTest)
        || (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1 && !PlayerPrefs.HasKey("TUTOCHAPTER2") && !PlayerPrefs.HasKey("TUTOSAVE_02") && !TurnManager.Instance.isTurnTest))
        {
            player.skillActiveIndex = -1;
            player.skillCount = 0;
            player.skillSimulateCount = 0;
            return;
        }

        if (player.IsSkillActive)
        {
            if (player.stat.POSITION != (int)player.formationPos)
            {
                player.skillActiveIndex = 999;
                return;
            }

            var skill = SkillActiveData.Get(skillId);
            int skillIndex = skill.SKILL_CONDITION >= 45 ? skill.SKILL_CONDITION + 5 : skill.SKILL_CONDITION;

            while (activeIndices.Contains(skillIndex))
            {
                skillIndex++;
            }

            activeIndices.Add(skillIndex);

            player.skillActiveIndex = skillIndex;
            player.skillCount = 1;
            player.skillSimulateCount = 1;

        }
        else
        {
            if (player.stat.POSITION != (int)player.formationPos)
            {
                player.skillActiveIndex = 999;
                return;
            }

            var skill = SkillPassiveData.Get(skillId);
            int skillIndex = skill.SKILL_CONDITION >= 45 ? skill.SKILL_CONDITION + 5 : skill.SKILL_CONDITION;

            player.skillActiveIndex = skillIndex;
            player.skillCount = skill.BUFF_TIME;
            player.skillSimulateCount = skill.BUFF_TIME;
        }
    }

    public void ChainSimulateActiveSkill(int index = 0)
    {
        var userPlayers = TeamManager.Instance.UserPlayers.OrderBy(x => x.skillActiveIndex).ToList();
        var oppoPlayers = TeamManager.Instance.OpponentPlayers.OrderBy(x => x.skillActiveIndex).ToList();

        var userSubPlayers = TeamManager.Instance.UserSubstitutes;
        var oppoSubPlayers = TeamManager.Instance.OpponentSubstitutes;

        for (int i = 0; i < activeIndices.Count; i++)
        {
            for (int j = 0; j < homeShiftInstances.Count; j++)
            {
                if (homeShiftInstances[j].index >= activeIndices[i] && homeShiftInstances[j].index >= halfIndex)
                {
                    homeShiftInstances[j].index++;
                }
            }

            for (int j = 0; j < awayShiftInstances.Count; j++)
            {
                if (awayShiftInstances[j].index >= activeIndices[i] && awayShiftInstances[j].index >= halfIndex)
                {
                    awayShiftInstances[j].index++;
                }
            }
        }

        firstSkillCount = 0;

        for (int i = 0; i < userPlayers.Count; i++)
        {
            var player = userPlayers[i];
            if (!player.IsSkillActive)
                continue;
            var skill = SkillActiveData.Get(player.stat.S_SKILL);
            if (skill != null && player.skillSimulateCount > 0)
            {
                if (homeShiftInstances.Find(x => x.outPlayer == player) != null)
                {
                    var tempIndex = homeShiftInstances.Find(x => x.outPlayer == player).index;
                    if (player.skillActiveIndex >= tempIndex)
                    {
                        player.skillActiveIndex = 999;
                        player.skillCount = 0;
                        player.skillSimulateCount = 0;
                        continue;
                    }
                }

                if (player.skillActiveIndex < index)
                {
                    continue;
                }

                var chain = ChainData.Get(skill.ACTIVE_CHAIN_ID);
                var turn = ChainData.GetTurn(chain.ID);

                if (turn == null)
                {
#if UNITY_EDITOR
                    Debug.Log($"[InActiveSimulate] ChainID : {chain.ID}");
#endif
                }

                var dataPlayer = BF.Data.PlayerList.Get(player.stat.ID);

                player.skillSimulateCount--;
                SimulateLog($"[ActiveSkill] AddChain at {player.skillActiveIndex}");
                SimulationChainInstance instance = new SimulationChainInstance();
                instance.IsAway = false;

                chains.Insert(player.skillActiveIndex, chain);
                chainSuccessRates.Insert(player.skillActiveIndex, new List<float>());
                chainIsAwayLists.Insert(player.skillActiveIndex, false);
#if UNITY_EDITOR

                List<BranchCalculateData> branchCalculateDataList = new List<BranchCalculateData>();
                branchCalculateDatas.Insert(player.skillActiveIndex, branchCalculateDataList);

#endif
                if (turn.branches.Length == 1)
                {
                    float rand = UnityEngine.Random.Range(0f, 1f);
                    var successRate = skill.GetActiveSuccessRate(dataPlayer.levelTable.RankUpIndex(dataPlayer.stat.GRADE));
                    int increaseIndex = rand < successRate ? 1 : 0;

                    chainSuccessPoint.Insert(player.skillActiveIndex, increaseIndex);

                    instance.SuccessPoint = increaseIndex;

                    chainSuccessRates[player.skillActiveIndex].Add(successRate);
#if UNITY_EDITOR
                    BranchCalculateData branchCalculateData = new BranchCalculateData();
                    branchCalculateData.chainID = chain.ID;
                    branchCalculateData.isAway = false;
                    branchCalculateDataList.Add(branchCalculateData);
#endif
                }
                else
                {
                    float rand1 = UnityEngine.Random.Range(0f, 1f);
                    float rand2 = UnityEngine.Random.Range(0f, 1f);
                    var tempSuccessRate = skill.GetActiveSuccessRate(dataPlayer.levelTable.RankUpIndex(dataPlayer.stat.GRADE));
                    int increaseIndex = rand1 < tempSuccessRate ? 1 : 0;
                    int increaseIndex2 = 0;

                    chainSuccessRates[player.skillActiveIndex].Add(tempSuccessRate);
#if UNITY_EDITOR
                    BranchCalculateData branchCalculateData = new BranchCalculateData();
                    branchCalculateData.chainID = chain.ID;
                    branchCalculateData.isAway = false;
                    branchCalculateDataList.Add(branchCalculateData);

#endif

                    if (increaseIndex == 1)
                    {
                        // 스탯비교로 변경

                        var branch = turn.branches[1];
                        var targetPlayer = TeamManager.Instance.GetPlayer(branch.conditionTargetPlayer.branchPos, true);
                        var subTargetPlayer = branch.conditionSubTargetPlayer != null ? TeamManager.Instance.GetPlayer(branch.conditionSubTargetPlayer.branchPos, true) : null;
                        var defensePlayer = TeamManager.Instance.GetPlayer(branch.conditionDeffensePlayer.branchPos, false);
                        var subDefensePlayer = branch.conditionSubDeffensePlayer != null ? TeamManager.Instance.GetPlayer(branch.conditionSubDeffensePlayer.branchPos, false) : null;

                        GetStaminaFromMap(player.skillActiveIndex, targetPlayer);
                        GetStaminaFromMap(player.skillActiveIndex, defensePlayer);

                        if (subTargetPlayer != null)
                        {
                            GetStaminaFromMap(player.skillActiveIndex, subTargetPlayer);
                        }
                        if (subDefensePlayer != null)
                        {
                            GetStaminaFromMap(player.skillActiveIndex, subDefensePlayer);
                        }

                        if (targetPlayer == null || defensePlayer == null)
                        {
#if UNITY_EDITOR
                            Debug.LogError($"TargetPlayer Or DefensePlayer Is Null");
#endif
                            increaseIndex2 = 0;
                        }
                        else
                        {
                            bool condition = branch.CalculateCondition
                            (
                            ChainID: chain.ID,
                            ChainIndex: i,
                            isAway: false,
                            isFirstHalf: player.skillActiveIndex > halfIndex + firstSkillCount,
                            branchIndex: 1,
                            targetPos: branch.conditionTargetPlayer.branchPos,
                            subTargetPos: branch.conditionSubTargetPlayer ?? PlayerPositionInBranch.None,
                            defensePos: branch.conditionDeffensePlayer.branchPos,
                            subDefensePos: branch.conditionSubDeffensePlayer ?? PlayerPositionInBranch.None,
                            out float successRate,
                            out string tempChainDebugString,
#if UNITY_EDITOR
                            out BranchCalculateData tempBranchCalculateData,
#endif
                            successRateFactor: GetSuccessRateFactor(index, true),
                            shootingIndex: turn.ShootingIndex
                            );

                            increaseIndex2 = condition ? 1 : 0;

                            chainSuccessRates[player.skillActiveIndex].Add(successRate);

#if UNITY_EDITOR
                            branchCalculateDataList.Add(tempBranchCalculateData);
#endif
                        }
                    }

                    chainSuccessPoint.Insert(player.skillActiveIndex, increaseIndex + increaseIndex2);

                    instance.SuccessPoint = increaseIndex + increaseIndex2;
                }

                // 상대편이 스킬 방어 보유중일시
                if (AwayAddProtectSkill)
                {
                    instance.SuccessPoint = chain.CHAIN_NUM - 1;
                    AwayAddProtectSkill = false;
                }

                if (player.skillActiveIndex < halfIndex + firstSkillCount)
                {
                    firstSkillCount++;
                }
                instance.ChainId = chain.ID;

                chainInstances.Insert(player.skillActiveIndex, instance);
            }
        }

        for (int i = 0; i < oppoPlayers.Count; i++)
        {
            var player = oppoPlayers[i];
            if (!player.IsSkillActive)
                continue;
            var skill = SkillActiveData.Get(player.stat.S_SKILL);
            if (skill != null && player.skillSimulateCount > 0)
            {
                if (awayShiftInstances.Find(x => x.outPlayer == player) != null)
                {
                    var tempIndex = awayShiftInstances.Find(x => x.outPlayer == player).index;
                    if (player.skillActiveIndex >= tempIndex)
                    {
                        player.skillActiveIndex = 999;
                        player.skillCount = 0;
                        player.skillSimulateCount = 0;
                        continue;
                    }
                }

                if (player.skillActiveIndex < index)
                {
                    continue;
                }

                var chain = ChainData.Get(skill.ACTIVE_CHAIN_ID);
                var turn = ChainData.GetTurn(chain.ID);

                if (turn == null)
                {
#if UNITY_EDITOR
                    Debug.Log($"[InActiveSimulate] ChainID : {chain.ID}");
#endif
                }

                var dataPlayer = GameInfo.Instance.OppInfo.Get(player.stat.ID);

                player.skillSimulateCount--;
                SimulateLog($"[ActiveSkill] AddChain at {player.skillActiveIndex}");
                SimulationChainInstance instance = new SimulationChainInstance();
                instance.IsAway = true;

                chains.Insert(player.skillActiveIndex, chain);
                chainSuccessRates.Insert(player.skillActiveIndex, new List<float>());
                chainIsAwayLists.Insert(player.skillActiveIndex, true);

                for (int j = 0; j < userPlayers.Count; j++)
                {
                    if (userPlayers[j].skillCount >= 1 && userPlayers[j].IsSkillActive && userPlayers[j].skillActiveIndex >= player.skillActiveIndex)
                    {
                        userPlayers[j].skillActiveIndex++;
                    }
                }
#if UNITY_EDITOR

                List<BranchCalculateData> branchCalculateDataList = new List<BranchCalculateData>();
                branchCalculateDatas.Insert(player.skillActiveIndex, branchCalculateDataList);

#endif
                if (turn.branches.Length == 1)
                {
                    float rand = UnityEngine.Random.Range(0f, 1f);
                    var successRate = skill.GetActiveSuccessRate(dataPlayer.levelTable.RankUpIndex(dataPlayer.stat.GRADE));
                    int increaseIndex = rand < successRate ? 1 : 0;

                    chainSuccessPoint.Insert(player.skillActiveIndex, increaseIndex);

                    instance.SuccessPoint = increaseIndex;

                    chainSuccessRates[player.skillActiveIndex].Add(successRate);
#if UNITY_EDITOR
                    BranchCalculateData branchCalculateData = new BranchCalculateData();
                    branchCalculateData.chainID = chain.ID;
                    branchCalculateData.isAway = true;
                    branchCalculateDataList.Add(branchCalculateData);
#endif
                }
                else
                {
                    float rand1 = UnityEngine.Random.Range(0f, 1f);
                    float rand2 = UnityEngine.Random.Range(0f, 1f);
                    var tempSuccessRate = skill.GetActiveSuccessRate(dataPlayer.levelTable.RankUpIndex(dataPlayer.stat.GRADE));
                    int increaseIndex = rand1 < tempSuccessRate ? 1 : 0;
                    int increaseIndex2 = 0;

                    chainSuccessRates[player.skillActiveIndex].Add(tempSuccessRate);
#if UNITY_EDITOR
                    BranchCalculateData branchCalculateData = new BranchCalculateData();
                    branchCalculateData.chainID = chain.ID;
                    branchCalculateData.isAway = true;
                    branchCalculateDataList.Add(branchCalculateData);

#endif

                    if (increaseIndex == 1)
                    {
                        // 스탯비교로 변경

                        var branch = turn.branches[1];
                        var targetPlayer = TeamManager.Instance.GetPlayer(branch.conditionTargetPlayer.branchPos, false);
                        var subTargetPlayer = branch.conditionSubTargetPlayer != null ? TeamManager.Instance.GetPlayer(branch.conditionSubTargetPlayer.branchPos, false) : null;
                        var defensePlayer = TeamManager.Instance.GetPlayer(branch.conditionDeffensePlayer.branchPos, true);
                        var subDefensePlayer = branch.conditionSubDeffensePlayer != null ? TeamManager.Instance.GetPlayer(branch.conditionSubDeffensePlayer.branchPos, true) : null;

                        GetStaminaFromMap(player.skillActiveIndex, targetPlayer);
                        GetStaminaFromMap(player.skillActiveIndex, defensePlayer);

                        if (subTargetPlayer != null)
                        {
                            GetStaminaFromMap(player.skillActiveIndex, subTargetPlayer);
                        }
                        if (subDefensePlayer != null)
                        {
                            GetStaminaFromMap(player.skillActiveIndex, subDefensePlayer);
                        }

                        if (targetPlayer == null || defensePlayer == null)
                        {
#if UNITY_EDITOR
                            Debug.LogError($"TargetPlayer Or DefensePlayer Is Null");
#endif
                            increaseIndex2 = 0;
                        }
                        else
                        {
                            bool condition = branch.CalculateCondition
                            (
                            ChainID: chain.ID,
                            ChainIndex: i,
                            isAway: true,
                            isFirstHalf: player.skillActiveIndex > halfIndex + firstSkillCount,
                            branchIndex: 1,
                            targetPos: branch.conditionTargetPlayer.branchPos,
                            subTargetPos: branch.conditionSubTargetPlayer ?? PlayerPositionInBranch.None,
                            defensePos: branch.conditionDeffensePlayer.branchPos,
                            subDefensePos: branch.conditionSubDeffensePlayer ?? PlayerPositionInBranch.None,
                            out float successRate,
                            out string tempChainDebugString,
#if UNITY_EDITOR
                            out BranchCalculateData tempBranchCalculateData,
#endif
                            successRateFactor: GetSuccessRateFactor(index, false),
                            shootingIndex: turn.ShootingIndex
                            );

                            increaseIndex2 = condition ? 1 : 0;

                            chainSuccessRates[player.skillActiveIndex].Add(successRate);

#if UNITY_EDITOR
                            branchCalculateDataList.Add(tempBranchCalculateData);
#endif
                        }
                    }

                    chainSuccessPoint.Insert(player.skillActiveIndex, increaseIndex + increaseIndex2);

                    instance.SuccessPoint = increaseIndex + increaseIndex2;
                }

                // 우리편이 스킬 방어 보유중일시
                if (HomeAddProtectSkill)
                {
                    instance.SuccessPoint = chain.CHAIN_NUM - 1;
                    HomeAddProtectSkill = false;
                }

                if (player.skillActiveIndex < halfIndex + firstSkillCount)
                {
                    firstSkillCount++;
                }
                instance.ChainId = chain.ID;

                chainInstances.Insert(player.skillActiveIndex, instance);
            }
        }
        halfIndex += firstSkillCount;
    }

    public void SetStatIncreasementBySkill(int index)
    {
        for (int i = 0; i < TeamManager.Instance.UserPlayers.Count; i++)
        {
            var player = TeamManager.Instance.UserPlayers[i];
            if (!player.HasSkill) continue;
            if (index < player.skillActiveIndex || index > player.skillActiveIndex + player.skillSimulateCount)
            {
                //if (TeamManager.Instance.IsContainBuff(true, player.stat.ID))
                //{
                //    TeamManager.Instance.SetBuffEnd(true, player.stat.ID);
                //}
                continue;
            }
            if (!player.IsSkillActive)
            {
                // TeamManager.instance.homebuffs에 player가 소속되어있지 않을경우
                if (!TeamManager.Instance.IsContainBuff(true, player.stat.ID) &&
                    !TeamManager.Instance.UserSubsituteIds.Contains(player.stat.ID))
                {
                    var skill = SkillPassiveData.Get(player.stat.P_SKILL);
                    var dataPlayer = BF.Data.PlayerList.Get(player.stat.ID);

                    TeamManager.Instance.AddBuff(true, player.stat.ID, player.stat.P_SKILL, index, skill.GetBuffTime(dataPlayer.levelTable.RankUpIndex(dataPlayer.stat.GRADE)));
                }
            }
        }

        for (int i = 0; i < TeamManager.Instance.OpponentPlayers.Count; i++)
        {
            var player = TeamManager.Instance.OpponentPlayers[i];
            if (!player.HasSkill) continue;
            if (index < player.skillActiveIndex || index > player.skillActiveIndex + player.skillSimulateCount)
            {
                //if (TeamManager.Instance.IsContainBuff(false, player.stat.ID))
                //{
                //    TeamManager.Instance.SetBuffEnd(false, player.stat.ID);
                //}
                continue;
            }
            if (!player.IsSkillActive)
            {
                // TeamManager.instance.homebuffs에 player가 소속되어있지 않을경우
                if (!TeamManager.Instance.IsContainBuff(false, player.stat.ID) &&
                    !TeamManager.Instance.OpponentSubsituteIds.Contains(player.stat.ID))
                {
                    var skill = SkillPassiveData.Get(player.stat.P_SKILL);
                    var dataPlayer = GameInfo.Instance.OppInfo.Get(player.stat.ID);

                    TeamManager.Instance.AddBuff(false, player.stat.ID, player.stat.P_SKILL, index, skill.GetBuffTime(dataPlayer.levelTable.RankUpIndex(dataPlayer.stat.GRADE)));
                }
            }
        }

        TeamManager.Instance.ApplySkillBuff(index);
    }

    public void SetStatIncreasementByActionCard(int index)
    {
        TeamManager.Instance.ApplyCardBuff(index);
    }


    public void ChainSimulateAfterSkill()
    {
        //var userPlayers = TeamManager.Instance.UserPlayers;
        //var oppoPlayers = TeamManager.Instance.OpponentPlayers;

        //SimulateLog("Skill Simulate");

        //for (int i = 0; i < chainHighlightIndex.Count; i++)
        //{
        //    var idx = chainHighlightIndex[i];

        //    for (int j = 0; j < userPlayers.Count; j++)
        //    {
        //        if (userPlayers[j].IsSkillActive) continue;
        //        var skill = SkillPassiveData.Get(userPlayers[j].stat.S_SKILL);
        //        if (userPlayers[j].skillSimulateCount > 0 && IsHilightSkillIndex((SkillType)skill.SKILL_TYPE, true, chainIsAwayLists[idx])) // 스킬을 사용할 수 있을때
        //        {
        //            userPlayers[j].stat.SetBuffIncrement(skill.BUFF_STAT1, skill.STAT1_INCREASE);
        //            userPlayers[j].stat.SetBuffIncrement(skill.BUFF_STAT2, skill.STAT2_INCREASE);

        //            userPlayers[j].skillSimulateCount--;
        //        }
        //    }
        //    for (int j = 0; j < oppoPlayers.Count; j++)
        //    {
        //        if (oppoPlayers[j].IsSkillActive) continue;
        //        var skill = SkillPassiveData.Get(oppoPlayers[j].stat.S_SKILL);
        //        if (oppoPlayers[j].skillSimulateCount > 0 && IsHilightSkillIndex((SkillType)skill.SKILL_TYPE, true, chainIsAwayLists[idx])) // 스킬을 사용할 수 있을때
        //        {
        //            oppoPlayers[j].stat.SetBuffIncrement(skill.BUFF_STAT1, skill.STAT1_INCREASE);
        //            oppoPlayers[j].stat.SetBuffIncrement(skill.BUFF_STAT2, skill.STAT2_INCREASE);

        //            oppoPlayers[j].skillSimulateCount--;
        //        }
        //    }

        //    if (chainHighlightPoint[idx] == 27 || chainHighlightPoint[idx] == 28)
        //    {
        //        continue;
        //    }

        //    bool firstHalf = idx < QuaterChains[0].Count + QuaterChains[1].Count + firstInjuryChains.Count - 3;
        //    bool isAway = chainIsAwayLists[idx];
        //    var turn = ChainData.GetTurn(chains[idx].ID);

        //    var weight = BranchWeightData.Get(chains[idx].BRANCH_SUCCESS_VALUE_ID);

        //    var successPoint = 0;

        //    List<float> rates = new();

        //    string debugString = "";

        //    if (staminaMaps[idx].branchStaminaMaps.Count < turn.branches.Length)
        //    {
        //        int tempCount = staminaMaps[idx].branchStaminaMaps.Count;
        //        for (int j = 0; j < turn.branches.Length - tempCount; j++)
        //        {
        //            BranchStaminaMap temp = new();
        //            temp.TargetPlayerStamina = staminaMaps[idx].branchStaminaMaps[staminaMaps[idx].branchStaminaMaps.Count - 1].TargetPlayerStamina;
        //            temp.DefensePlayerStamina = staminaMaps[idx].branchStaminaMaps[staminaMaps[idx].branchStaminaMaps.Count - 1].DefensePlayerStamina;
        //            staminaMaps[idx].branchStaminaMaps.Add(temp);
        //        }
        //    }

        //    for (int j = 0; j < turn.branches.Length; j++)
        //    {
        //        var branch = turn.branches[j];

        //        branch.SuccessWeight = weight.Branches[j];

        //        SimulateLog($"Chain ID : {turn.turnID}, Branch ID : {j}");

        //        string attackerName = branch.conditionTargetPlayer.name;
        //        string defenderName = branch.conditionDeffensePlayer.name;

        //        if (isAway)
        //        {
        //            attackerName += "_A";
        //            defenderName = defenderName.Replace("_A", "");
        //        }
        //        SimulateLog($"Chain ID : {turn.turnID}, attacker : {attackerName}, defender : {defenderName}");

        //        Player targetPlayer = TeamManager.Instance.GetPlayer(attackerName);
        //        Player defensePlayer = TeamManager.Instance.GetPlayer(defenderName);

        //        targetPlayer.stamina = staminaMaps[idx].branchStaminaMaps[j].TargetPlayerStamina;
        //        defensePlayer.stamina = staminaMaps[idx].branchStaminaMaps[j].DefensePlayerStamina;

        //        int attStatIndex1 = GetStatIndex(chains[idx], j, "ATT_STAT1");
        //        int attStatIndex2 = GetStatIndex(chains[idx], j, "ATT_STAT2");
        //        int defStatIndex1 = GetStatIndex(chains[idx], j, "DEF_STAT1");
        //        int defStatIndex2 = GetStatIndex(chains[idx], j, "DEF_STAT2");

        //        float successRate = 0;
        //        string tempChainDebugString = "";

        //        bool isSuccess = branch.CalculateCondition(idx, isAway, j, firstHalf, targetPlayer, defensePlayer, attStatIndex1, attStatIndex2, defStatIndex1, defStatIndex2, out successRate, out tempChainDebugString);

        //        rates.Add(successRate);

        //        if (isSuccess)
        //        {
        //            successPoint++;
        //        }
        //        else
        //        {
        //            break;
        //        }

        //        debugString += tempChainDebugString;
        //        debugString += '\n';
        //    }

        //    chainSuccessPoint[idx] = successPoint;
        //    chainSuccessRates[idx] = rates;

        //    SimulateLog(debugString);
        //}
    }

    public void SetMatchResult(int index = 0)
    {
        homeScore = 0;
        awayScore = 0;

        List<ChainResultTimeline> result = new List<ChainResultTimeline>();

        matchResult.Init();

        List<BF.Data.Player> homePlayers = new List<BF.Data.Player>();
        List<BF.Data.Player> homeSubs = new List<BF.Data.Player>();
        List<BF.Data.Player> awayPlayers = new List<BF.Data.Player>();
        List<BF.Data.Player> awaySubs = new List<BF.Data.Player>();

        homePlayers.AddRange(TeamManager.Instance.UserPlayersData);
        homeSubs.AddRange(TeamManager.Instance.UserSubPlayersData);
        // homePlayers.AddRange(PlayerList.GetMainTeam());
        // homeSubs.AddRange(PlayerList.GetSubTeam());

        awayPlayers.AddRange(TeamManager.Instance.OpponentPlayersData);
        awaySubs.AddRange(TeamManager.Instance.OpponentSubPlayersData);

        homePlayers.ForEach(x => x.stat.InitPlayerMatchResult());
        homeSubs.ForEach(x => x.stat.InitPlayerMatchResult());
        awayPlayers.ForEach(x => x.stat.InitPlayerMatchResult());
        awaySubs.ForEach(x => x.stat.InitPlayerMatchResult());
        int skillCount = 0;

        ChainAppearWeightData.GetCornerKickCountForResult(out int homeCornerCount, out int awayCornerCount);
        ChainAppearWeightData.GetFreeKickCountForResult(out int homeFreeKickCount, out int awayFreeKickCount);

        matchResult.AddMatchResultData(true, MatchResultDataType.CornerKick, homeCornerCount);
        matchResult.AddMatchResultData(false, MatchResultDataType.CornerKick, awayCornerCount);
        matchResult.AddMatchResultData(true, MatchResultDataType.FreeKick, homeFreeKickCount);
        matchResult.AddMatchResultData(false, MatchResultDataType.FreeKick, awayFreeKickCount);

        homePlayers.ForEach(x => x.stat.MatchRating = 0);
        homeSubs.ForEach(x => x.stat.MatchRating = 0);

        int adjustHomeScore = 0;
        int adjustAwayScore = 0;

        int scoreCap = TeamManager.Instance.GetScoreCapByOVR();

        for (int i = 0; i < chains.Count; i++)
        {
            var chain = chains[i];
            var turn = ChainData.GetTurn(chain.ID);
            var chainInstance = chainInstances[i];

            if (chainInstance.SuccessPoint > chain.CHAIN_NUM)
            {
#if UNITY_EDITOR
                Debug.LogError("SuccessPoint is Invalid");
#endif
            }

            if (chainInstance.SuccessPoint >= chain.CHAIN_NUM)
            {
                if (chainInstance.IsAway)
                {
                    adjustAwayScore++;
                }
                else
                {
                    adjustHomeScore++;
                }
            }
        }

        int adjustScore = Math.Abs(adjustHomeScore - adjustAwayScore);

        bool isHomeWin = adjustHomeScore > adjustAwayScore;
        bool isAwayWin = adjustAwayScore > adjustHomeScore;



        if (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1
        && !PlayerPrefs.HasKey("TUTOCHAPTER2")
        && PlayerPrefs.HasKey("TUTOSAVE_02")
        && !TurnManager.Instance.isTurnTest)
        {
            chainHighlightIndex.RemoveAll(x => x >= index);

            for (int i = index; i < chains.Count; i++)
            {
                var chain = chains[i];
                var chainInstance = chainInstances[i];
                if (chainInstance.SuccessPoint == chain.CHAIN_NUM)
                {
                    chainInstance.SuccessPoint = chain.CHAIN_NUM - 1;
                }
            }
            if (index == 0)
            {
                int a = 5;
                int b = 12;
                int c = 70;

                for (int i = 0; i < activeIndices.Count; i++)
                {
                    int temp = activeIndices[i];
                    if (a > temp)
                    {
                        a++;
                    }
                    if (b > temp)
                    {
                        b++;
                    }
                    if (c > temp)
                    {
                        c++;
                    }
                }

                var chain = chains[a];
                var chainInstance = chainInstances[a];
                chainInstance.IsAway = false;
                chainInstance.SuccessPoint = chain.CHAIN_NUM;

                chain = chains[b];
                chainInstance = chainInstances[b];
                chainInstance.IsAway = true;
                chainInstance.SuccessPoint = chain.CHAIN_NUM;

                // HACK : 튜토 첫 하이라이트 고정
                chainHighlightIndex.Add(a);     // 패널티킥
                chainHighlightIndex.Add(b);    // 프리킥

                chain = chains[c];
                chainInstance = chainInstances[c];
                chainInstance.IsAway = false;
                chainInstance.SuccessPoint = chain.CHAIN_NUM;

                chainHighlightIndex.Add(c);     // 일반
            }
        }
        else if (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1
        && !PlayerPrefs.HasKey("TUTOCHAPTER2")
        && !PlayerPrefs.HasKey("TUTOSAVE_02")
        && !TurnManager.Instance.isTurnTest)
        {
            for (int i = index; i < chains.Count; i++)
            {
                var chain = chains[i];
                var chainInstance = chainInstances[i];
                if (chainInstance.SuccessPoint == chain.CHAIN_NUM)
                {
                    chainInstance.SuccessPoint = chain.CHAIN_NUM - 1;
                }
            }
            if (index == 0)
            {
                int a = 33;

                for (int i = 0; i < activeIndices.Count; i++)
                {
                    int temp = activeIndices[i];
                    if (a > temp)
                    {
                        a++;
                    }
                }

                var chain = chains[a];
                var chainInstance = chainInstances[a];
                chainInstance.SuccessPoint = chain.CHAIN_NUM;
                chainInstance.IsAway = false;

                // HACK : 튜토 첫 하이라이트 고정
                chainHighlightIndex.Add(a);
            }
        }
        else
        {
            if (Math.Abs(adjustHomeScore - adjustAwayScore) > scoreCap)
            {
                int originalHomeScore = adjustHomeScore;
                int originalAwayScore = adjustAwayScore;
                int goalDiff = Math.Abs(adjustHomeScore - adjustAwayScore);
                int goalsToCancel = goalDiff - scoreCap;
                int canceledGoals = 0;

                // 뒤에서부터 순회하면서 승리팀의 골을 취소
                for (int i = chains.Count - 1; i >= index && goalsToCancel > 0; i--)
                {
                    var chain = chains[i];
                    var chainInstance = chainInstances[i];
                    var isAway = chainInstance.IsAway;

                    if ((isAway && isHomeWin) || (!isAway && isAwayWin)) continue;

                    // 골이고 승리팀의 골이면 취소
                    if (chainInstance.SuccessPoint >= chain.CHAIN_NUM)
                    {
                        chainInstance.SuccessPoint = chain.CHAIN_NUM - 1;
                        goalsToCancel--;
                        canceledGoals++;

                        // 점수 다시 계산
                        if (isHomeWin)
                        {
                            adjustHomeScore--;
                        }
                        else
                        {
                            adjustAwayScore--;
                        }
                    }
                }

#if UNITY_EDITOR
                Debug.Log($"[AdjustScore] ScoreCap: {scoreCap} | Original: {originalHomeScore}-{originalAwayScore} | Adjusted: {adjustHomeScore}-{adjustAwayScore} | Canceled Goals: {canceledGoals}");
#endif
            }
            else
            {
#if UNITY_EDITOR
                Debug.Log($"[AdjustScore] ScoreCap: {scoreCap} | Score: {adjustHomeScore}-{adjustAwayScore} | No adjustment needed");
#endif
            }
        }



        for (int i = 0; i < chains.Count; i++)
        {
            var chain = chains[i];

            skillCount += chain.CHAIN_TYPE == (int)CHAINTYPE.Skill ? 1 : 0;

            var turn = ChainData.GetTurn(chain.ID);
            var chainInstance = chainInstances[i];
            bool isHome = !chainInstance.IsAway;
            if (chain.CHAIN_TYPE != (int)CHAINTYPE.Skill)
            {
                foreach (var sub in TeamManager.Instance.HomeSubstitutions)
                {
                    if (i - skillCount == sub.substitutionTime)
                    {
                        // Swap home Player with sub
                        result.Add(
                            new ChainResultTimeline(
                                ChainResultTimeline.TimelineType.Shift,
                                sub.substitutionTime,
                                homeSubs[sub.subSlot].stat.ID,
                                homePlayers[sub.mainSlot].stat.ID,
                                true));
                        var tempPlayer = homePlayers[sub.mainSlot];
                        homePlayers[sub.mainSlot] = homeSubs[sub.subSlot];
                        homeSubs[sub.subSlot] = tempPlayer;

                    }
                }

                foreach (var sub in TeamManager.Instance.AwaySubstitutions)
                {
                    if (i - skillCount == sub.substitutionTime)
                    {
                        result.Add(
                            new ChainResultTimeline(
                                ChainResultTimeline.TimelineType.Shift,
                                sub.substitutionTime,
                                awaySubs[sub.subSlot].stat.ID,
                                awayPlayers[sub.mainSlot].stat.ID,
                                false));
                        // Swap away Player with sub
                        var tempPlayer = awayPlayers[sub.mainSlot];
                        awayPlayers[sub.mainSlot] = awaySubs[sub.subSlot];
                        awaySubs[sub.subSlot] = tempPlayer;
                    }
                }
            }



            if (chain.CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick)
            {
                matchResult.AddMatchResultData(isHome, MatchResultDataType.PenaltyKick);
            }

            if (isHome && chain.CHAIN_TYPE == (int)CHAINTYPE.Formation)
            {
                matchResult.formationPatternDatas.Add(new FormationPatternData()
                {
                    patternId = chain.ID,
                    targetPlayerIds = new List<int>(),
                    successPoint = chainInstance.SuccessPoint,
                    minute = i
                });
            }

            for (int j = 0; j < turn.branches.Length; j++)
            {
                var branch = turn.branches[j];
                bool condition = chainInstance.SuccessPoint > j;

                // branch가 마지막이고 슈팅 분기가 있을 경우
                if (j == turn.branches.Length - 1 && chainInstance.ShootingIndex != -1 && chainInstance.ShootingIndex != 0)
                {
                    branch = turn.ShootingBranches[chainInstance.ShootingIndex - 1];
                }

                // j가 turn.DribbleBranch - 1과 같고 DribbleIndex가 -1과 0이 아닐경우
                if (j == turn.DribbleBranch - 1 && chainInstance.DribbleIndex != -1 && chainInstance.DribbleIndex != 0)
                {
                    if (chainInstance.isDribble80)
                    {
                        branch = turn.Dribble80Branches[chainInstance.DribbleIndex - 1];
                    }
                    else
                    {
                        branch = turn.Dribble90Branches[chainInstance.DribbleIndex - 1];
                    }
                }

                int attackerIndex = (int)branch.conditionTargetPlayer.branchPos - 1;
                int defenderIndex = (int)branch.conditionDeffensePlayer.branchPos - 1;

                int assisterIndex = -1;

                if (turn.GetChainType().IsSetPiece())
                {
                    bool isSwapSetPlayer = false;

                    PlayerPositionInBranch setPlayerTargetPlayerPos = PlayerPositionInBranch.None;
                    PlayerPositionInBranch setPlayerRestorePlayerPos = PlayerPositionInBranch.None;

                    attackerIndex = turn.branches[0].conditionSubTargetPlayer != null ?
                        (int)turn.branches[0].conditionSubTargetPlayer.branchPos - 1 :
                        (int)turn.branches[0].conditionTargetPlayer.branchPos - 1;

                    if (turn.branches[0].conditionSubTargetPlayer != null)
                    {
                        assisterIndex = (int)turn.branches[0].conditionTargetPlayer.branchPos - 1;
                    }

                    var setPlayData = SetPlayData.Get(turn.turnID);

                    switch (turn.GetChainType())
                    {
                        case CHAINTYPE.CornerKick:
                            if (setPlayData.DIR_TYPE == 2)         // 오른쪽
                            {
                                if (attackerIndex !=
                                    (turn.isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightCorner - 1 :
                                    TeamManager.Instance.HomeSetPiecePlayerList.rightCorner - 1))
                                {
                                    setPlayerRestorePlayerPos = (PlayerPositionInBranch)(attackerIndex + 1);
                                    setPlayerTargetPlayerPos = turn.isAway
                                        ? (PlayerPositionInBranch)TeamManager.Instance.AwaySetPiecePlayerList.rightCorner
                                        : (PlayerPositionInBranch)TeamManager.Instance.HomeSetPiecePlayerList.rightCorner;
                                    isSwapSetPlayer = true;
                                }
                            }
                            else if (setPlayData.DIR_TYPE == 1)     // 왼쪽
                            {
                                if (attackerIndex !=
                                    (turn.isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftCorner - 1 :
                                    TeamManager.Instance.HomeSetPiecePlayerList.leftCorner - 1))
                                {
                                    setPlayerRestorePlayerPos = (PlayerPositionInBranch)(attackerIndex + 1);
                                    setPlayerTargetPlayerPos = turn.isAway
                                        ? (PlayerPositionInBranch)TeamManager.Instance.AwaySetPiecePlayerList.leftCorner
                                        : (PlayerPositionInBranch)TeamManager.Instance.HomeSetPiecePlayerList.leftCorner;
                                    isSwapSetPlayer = true;
                                }
                            }
                            break;
                        case CHAINTYPE.FreeKick:
                            if (setPlayData.DIR_TYPE == 2)          // 오른쪽
                            {
                                if (attackerIndex !=
                                    (turn.isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightFreeKick - 1
                                    : TeamManager.Instance.HomeSetPiecePlayerList.rightFreeKick - 1))
                                {
                                    setPlayerRestorePlayerPos = (PlayerPositionInBranch)(attackerIndex + 1);
                                    setPlayerTargetPlayerPos = turn.isAway ?
                                        (PlayerPositionInBranch)TeamManager.Instance.AwaySetPiecePlayerList.rightFreeKick :
                                        (PlayerPositionInBranch)TeamManager.Instance.HomeSetPiecePlayerList.rightFreeKick;
                                    isSwapSetPlayer = true;
                                }
                            }
                            else if (setPlayData.DIR_TYPE == 1)     // 왼쪽
                            {
                                if (attackerIndex !=
                                    (turn.isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftFreeKick - 1
                                    : TeamManager.Instance.HomeSetPiecePlayerList.leftFreeKick - 1))
                                {
                                    setPlayerRestorePlayerPos = (PlayerPositionInBranch)(attackerIndex + 1);
                                    setPlayerTargetPlayerPos = turn.isAway ?
                                        (PlayerPositionInBranch)TeamManager.Instance.AwaySetPiecePlayerList.leftFreeKick :
                                        (PlayerPositionInBranch)TeamManager.Instance.HomeSetPiecePlayerList.leftFreeKick;
                                    isSwapSetPlayer = true;
                                }
                            }
                            break;
                        case CHAINTYPE.PenaltyKick:
                            if (turn.isAway)
                            {
                                if (attackerIndex !=
                                    TeamManager.Instance.AwaySetPiecePlayerList.penalty[0] - 1)
                                {
                                    setPlayerRestorePlayerPos = (PlayerPositionInBranch)(attackerIndex + 1);
                                    setPlayerTargetPlayerPos = (PlayerPositionInBranch)TeamManager.Instance.AwaySetPiecePlayerList.penalty[0];
                                    isSwapSetPlayer = true;
                                }
                            }
                            else
                            {
                                if (attackerIndex !=
                                    TeamManager.Instance.HomeSetPiecePlayerList.penalty[0] - 1)
                                {
                                    setPlayerRestorePlayerPos = (PlayerPositionInBranch)(attackerIndex + 1);
                                    setPlayerTargetPlayerPos = (PlayerPositionInBranch)TeamManager.Instance.HomeSetPiecePlayerList.penalty[0];
                                    isSwapSetPlayer = true;
                                }
                            }
                            break;
                        default:
                            break;
                    }

                    if (isSwapSetPlayer)
                    {
                        if (attackerIndex == (int)setPlayerTargetPlayerPos - 1)
                        {
                            attackerIndex = (int)setPlayerRestorePlayerPos - 1;
                        }
                        else if (attackerIndex == (int)setPlayerRestorePlayerPos - 1)
                        {
                            attackerIndex = (int)setPlayerTargetPlayerPos - 1;
                        }

                        if (assisterIndex == (int)setPlayerTargetPlayerPos - 1)
                        {
                            assisterIndex = (int)setPlayerRestorePlayerPos - 1;
                        }
                        else if (assisterIndex == (int)setPlayerRestorePlayerPos - 1)
                        {
                            assisterIndex = (int)setPlayerTargetPlayerPos - 1;
                        }
                    }
                }

                BF.Data.Player targetPlayer = isHome ? homePlayers[attackerIndex] : awayPlayers[attackerIndex];
                BF.Data.Player defensePlayer = isHome ? awayPlayers[defenderIndex] : homePlayers[defenderIndex];

                if (isHome && !condition)
                {
                    targetPlayer.stat.PlayerMatchResult.failCount++;
                }

                if (isHome && chain.CHAIN_TYPE == (int)CHAINTYPE.Formation)
                {
                    matchResult.formationPatternDatas[matchResult.formationPatternDatas.Count - 1].targetPlayerIds.Add(targetPlayer.stat.ID);
                }

                if (chainInstance.SuccessPoint < j)
                {
                    continue;
                }

                if (isHome && condition)
                {
                    matchResult.patternSuccessPlayerList.Add(targetPlayer.stat.ID);
                }

                //var targetPlayer = TeamManager.Instance.GetPlayer(branch.conditionTargetPlayer.branchPos, isHome);
                //var defensePlayer = TeamManager.Instance.GetPlayer(branch.conditionDeffensePlayer.branchPos, !isHome);

                // 슈팅분기일 경우
                // assist와 골을 넣은 사람을 기록

                BF.Data.Player assistPlayer = null;

                if (chain.CHAIN_TYPE == (int)CHAINTYPE.CornerKick)
                {
                    result.Add(
                        new ChainResultTimeline(
                            ChainResultTimeline.TimelineType.CornerKick,
                            i,
                            targetPlayer.stat.ID,
                            0,
                            isHome));
                }

                if (chain.CHAIN_TYPE == (int)CHAINTYPE.FreeKick)
                {
                    result.Add(
                        new ChainResultTimeline(
                            ChainResultTimeline.TimelineType.FreeKick,
                            i,
                            targetPlayer.stat.ID,
                            0,
                            isHome));
                    targetPlayer.stat.PlayerMatchResult.freeKickCount++;
                }

                if (chain.CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick)
                {
                    result.Add(
                        new ChainResultTimeline(
                            ChainResultTimeline.TimelineType.PenaltyKick,
                            i,
                            targetPlayer.stat.ID,
                            0,
                            isHome));
                }

                if (j == turn.branches.Length - 1 && chainInstance.SuccessPoint >= turn.branches.Length)
                {

                    if (!turn.GetChainType().IsSetPiece())
                    {
                        targetPlayer.stat.PlayerMatchResult.goalCount++;

                        if (isHome)
                        {

                            if (branch.conditionSubTargetPlayer != null)
                            {
                                assisterIndex = (int)branch.conditionSubTargetPlayer.branchPos - 1;
                            }

                            if (assisterIndex != -1)
                            {
                                assistPlayer = homePlayers[assisterIndex];
                                assistPlayer.stat.PlayerMatchResult.assistCount++;
                            }
                        }

                        else
                        {
                            if (branch.conditionSubTargetPlayer != null)
                            {
                                assisterIndex = (int)branch.conditionSubTargetPlayer.branchPos - 1;
                            }

                            if (assisterIndex != -1)
                            {
                                assistPlayer = awayPlayers[assisterIndex];
                                assistPlayer.stat.PlayerMatchResult.assistCount++;
                            }
                        }
                    }
                    else
                    {
                        if (assisterIndex != -1)
                        {
                            if (isHome)
                            {
                                assistPlayer = homePlayers[assisterIndex];
                            }
                            else
                            {
                                assistPlayer = awayPlayers[assisterIndex];
                            }
                            assistPlayer.stat.PlayerMatchResult.goalCount++;
                            targetPlayer.stat.PlayerMatchResult.assistCount++;
                        }
                        else
                        {
                            targetPlayer.stat.PlayerMatchResult.goalCount++;
                        }

                    }


                    if (chain.CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick)
                    {
                        if (assisterIndex != -1)
                        {
                            targetPlayer.stat.PlayerMatchResult.successPKCount++;
                        }
                    }
                    else if (chain.CHAIN_TYPE == (int)CHAINTYPE.FreeKick)
                    {
                        if (assisterIndex != -1)
                        {
                            assistPlayer.stat.PlayerMatchResult.successFreeKickCount++;
                        }
                    }

                    if (turn.GetChainType().IsSetPiece())
                    {
                        if (assistPlayer != null)
                        {
                            result.Add(
                                new ChainResultTimeline(
                                    ChainResultTimeline.TimelineType.Goal,
                                    i,
                                    assistPlayer.stat.ID,
                                    targetPlayer.stat.ID,
                                    isHome));
                        }
                        else
                        {
                            result.Add(
                        new ChainResultTimeline(
                            ChainResultTimeline.TimelineType.Goal,
                            i,
                            targetPlayer.stat.ID,
                            0,
                            isHome));
                        }
                    }
                    else
                    {
                        result.Add(
                        new ChainResultTimeline(
                            ChainResultTimeline.TimelineType.Goal,
                            i,
                            targetPlayer.stat.ID,
                            assistPlayer == null ? 0 : assistPlayer.stat.ID,
                            isHome));

                    }

                }

                #region 선수 개인 결과 기록
                RecordPlayerMatchResult(chain, chainInstance, j, targetPlayer, defensePlayer, isHome, condition);
                RecordPositionBasedResult(attackerIndex, defenderIndex, isHome, condition);
                if (j == turn.branches.Length - 1)
                {
                    if (((CHAINTYPE)chain.CHAIN_TYPE).IsSetPiece() && assistPlayer == null)
                    {
                        RecordShootingResult(chain, chainInstance, turn, j, targetPlayer, defensePlayer, isHome, condition);
                    }
                    else if (((CHAINTYPE)chain.CHAIN_TYPE).IsSetPiece() && assistPlayer != null)
                    {
                        RecordShootingResult(chain, chainInstance, turn, j, assistPlayer, defensePlayer, isHome, condition);
                    }
                    else if (!((CHAINTYPE)chain.CHAIN_TYPE).IsSetPiece())
                    {
                        RecordShootingResult(chain, chainInstance, turn, j, targetPlayer, defensePlayer, isHome, condition);
                    }
                }
                #endregion



                // if ((PlayerPositionInBranch)(attackerIndex + 1) == PlayerPositionInBranch.LW)
                // {
                //     matchResult.AddMatchResultData(isHome, MatchResultDataType.LeftOffense);
                // }
                // else if ((PlayerPositionInBranch)(attackerIndex + 1) == PlayerPositionInBranch.ST)
                // {
                //     matchResult.AddMatchResultData(isHome, MatchResultDataType.CenterOffense);
                // }
                // else if ((PlayerPositionInBranch)(attackerIndex + 1) == PlayerPositionInBranch.RW)
                // {
                //     matchResult.AddMatchResultData(isHome, MatchResultDataType.RightOffense);
                // }

                // if (defensePlayer != null)
                // {
                //     if (((PlayerPositionInBranch)(defenderIndex + 1)).IsAttacker())
                //     {
                //         matchResult.AddMatchResultData(!isHome, MatchResultDataType.ForwardDeffenseCount);
                //         if (condition) matchResult.AddMatchResultData(!isHome, MatchResultDataType.ForwardDeffenseSuccess);
                //     }
                //     else if (((PlayerPositionInBranch)(defenderIndex + 1)).IsMidfielder())
                //     {
                //         matchResult.AddMatchResultData(!isHome, MatchResultDataType.MidDeffenseCount);
                //         if (condition) matchResult.AddMatchResultData(!isHome, MatchResultDataType.MidDeffenseSuccess);
                //     }
                //     else if (((PlayerPositionInBranch)(defenderIndex + 1)).IsDefender())
                //     {
                //         matchResult.AddMatchResultData(!isHome, MatchResultDataType.BackDeffenseCount);
                //         if (condition) matchResult.AddMatchResultData(!isHome, MatchResultDataType.BackDeffenseSuccess);
                //     }
                //     if (((PlayerPositionInBranch)(defenderIndex + 1)) == PlayerPositionInBranch.GK)
                //     {
                //         matchResult.AddMatchResultData(!isHome, MatchResultDataType.GKDeffenseCount);
                //         if (condition) matchResult.AddMatchResultData(!isHome, MatchResultDataType.GKDeffenseSuccess);
                //     }
                // }

                // // 대신 RecordShootingResult 메소드에서만 처리
                // RecordShootingResult(chain, chainInstance, turn, j, targetPlayer, defensePlayer, isHome, condition);
            }
        }


#if UNITY_EDITOR
        Debug.Log($"[ChainSimulator] Final scores - Home: {homeScore}, Away: {awayScore}");
#endif

        matchResult.SetHomeScore(homeScore);
        matchResult.SetAwayScore(awayScore);


        int totalBranchCount = chainSuccessPoint.Sum();
        int homeBranchCount = chainSuccessPoint
            .Select((value, index) => new { value, index })
            .Where(item => !chainInstances[item.index].IsAway)
            .Sum(item => item.value);

        int totalHomeBranchCount = 0;
        for (int i = 0; i < chains.Count; i++)
        {
            if (!chainInstances[i].IsAway)
            {
                totalHomeBranchCount += chains[i].CHAIN_NUM;
            }
        }

        matchResult.HomePossessionRate = MatchResult.GetPossetionRate(totalBranchCount, homeBranchCount);

        #region Player Match Rating

        float defaultValue = 5.0f;

        if (homeScore > awayScore)
            defaultValue = 6.2f;
        else if (homeScore < awayScore)
            defaultValue = 4.8f;
        else
            defaultValue = 5.2f;

        List<BF.Data.Player> homePlayerWithSubs = new List<BF.Data.Player>();

        foreach (var id in TeamManager.Instance.UserPlayerIDs)
        {
            homePlayerWithSubs.Add(PlayerList.Get(id));
        }

        foreach (var id in TeamManager.Instance.UserSubsituteIds)
        {
            homePlayerWithSubs.Add(PlayerList.Get(id));
        }

        for (int i = 0; i < homePlayerWithSubs.Count; i++)
        {
            var p = homePlayerWithSubs[i];
            var pos = PlayerPositionInBranch.None;
            if (p.stat.HasYellow) p.stat.PlayerMatchResult.yellowCardCount = 1;
            if (p.stat.HasRed) p.stat.PlayerMatchResult.redCardCount = 1;
            if (TeamManager.Instance.UserPlayerIDs.Contains(p.stat.ID))
            {
                pos = (PlayerPositionInBranch)(TeamManager.Instance.UserPlayerIDs.IndexOf(p.stat.ID) + 1);
            }

            else if (TeamManager.Instance.UserSubsituteIds.Contains(p.stat.ID))
            {
                var sub = TeamManager.Instance.HomeSubstitutions.Find(x => x.subSlot == TeamManager.Instance.UserSubsituteIds.IndexOf(p.stat.ID));
                if (sub != null)
                    pos = (PlayerPositionInBranch)(sub.mainSlot + 1);
            }

            p.stat.MatchRating = defaultValue;
            p.stat.MatchRating += GetGoalRating(homeScore, p.stat.PlayerMatchResult.goalCount, p.stat.PlayerMatchResult.assistCount, pos);
            p.stat.MatchRating += GetPenaltyRating(awayScore, 0, pos);
            p.stat.MatchRating += GetPenaltyRating(p.stat.HasYellow ? 1 : 0, 1, pos);
            p.stat.MatchRating += GetPenaltyRating(p.stat.HasRed ? 1 : 0, 2, pos);
            p.stat.MatchRating += GetPatternSuccessRating(homeBranchCount * 100 / totalHomeBranchCount, pos);

            int defenceCount = 0;
            if (pos == PlayerPositionInBranch.GK)
            {
                defenceCount = p.stat.PlayerMatchResult.gkSaveCount;
            }
            else
            {
                defenceCount = p.stat.PlayerMatchResult.successInterceptCount +
                               p.stat.PlayerMatchResult.successShoulderChargeCount +
                               p.stat.PlayerMatchResult.successTackleCount;
            }

            p.stat.MatchRating += GetDefenceRating(defenceCount, pos);

            // 헤트트릭
            if (p.stat.PlayerMatchResult.goalCount >= 3)
            {
                p.stat.MatchRating += 0.4f;
            }

            // 무실점
            if (awayScore == 0 && pos == PlayerPositionInBranch.GK)
            {
                p.stat.MatchRating += 0.8f;
            }
            // 1실점
            else if (awayScore == 1 && pos == PlayerPositionInBranch.GK)
            {
                p.stat.MatchRating += 0.4f;
            }

            p.stat.PlayerMatchResult.SetMassageData(pos);
        }

        var momPlayer = homePlayerWithSubs.Aggregate((max, cur) => max.stat.MatchRating > cur.stat.MatchRating ? max : cur);
        momPlayer.stat.MatchRating += 0.4f;

        homePlayerWithSubs.ForEach(player => player.stat.MatchRating = Mathf.Clamp(player.stat.MatchRating, 0, 9.9f));

        #endregion

        matchResult.chainResultTimelines.AddRange(result);
        UIManager.Instance.SetResultUI(matchResult);
        UIManager.Instance.resultStatPage.ResultPlayerpage.InitPlayerStat(matchResult);

        #region Debug

        for (int i = 0; i < chains.Count; i++)
        {
            var chain = chains[i];
            var turn = ChainData.GetTurn(chain.ID);
            var chainInstance = chainInstances[i];
            bool isHome = !chainInstance.IsAway;
            string log = $"Index : {i}, Chain ID : {chain.ID}, Chain Type : {chain.CHAIN_TYPE}, IsAway : {chainInstance.IsAway}, SuccessPoint : {chainInstance.SuccessPoint}, ShootingIndex : {chainInstance.ShootingIndex}, DribbleIndex : {chainInstance.DribbleIndex}, isDribble80 : {chainInstance.isDribble80}\n";
            for (int j = 0; j < turn.branches.Length; j++)
            {
                var branch = turn.branches[j];
                bool condition = chainInstance.SuccessPoint > j;
                log += $"Branch ID : {j}, Condition : {condition}\n";
            }

            if (turn.branches.Length < chainInstance.SuccessPoint)
            {
                log += $"TurnIndex : {i}, SuccessPoint Is Over\n";
            }

            //Debug.Log(log);
        }

#if UNITY_EDITOR
        int homeShiftCount = 0;
        int awayShiftCount = 0;
        for (int i = 0; i < matchResult.chainResultTimelines.Count; i++)
        {
            var timeline = matchResult.chainResultTimelines[i];

            if (timeline.type != ChainResultTimeline.TimelineType.Shift)
            {
                continue;
            }

            if (timeline.isHome)
            {
                homeShiftCount++;
            }
            else
            {
                awayShiftCount++;
            }
        }

        if (homeShiftCount > 5)
        {
#if UNITY_EDITOR
            Debug.LogError("Home Shift Count Is Over 5");
#endif
        }
        if (awayShiftCount > 5)
        {
#if UNITY_EDITOR
            Debug.LogError("Away Shift Count Is Over 5");
#endif
        }
#endif
        #endregion
    }

    #region Player Rating Helper
    public float GetGoalRating(int goalCount, int playerGoalCount, int playerAssistCount, PlayerPositionInBranch pos)
    {
        if (pos == PlayerPositionInBranch.None) return 0;
        int clampGoalCount = Mathf.Clamp(playerGoalCount, 0, 3);
        int clampAssistCount = Mathf.Clamp(playerAssistCount, 0, 3);
        int clampCount = Mathf.Clamp(goalCount - playerGoalCount - playerAssistCount, 0, 3);

        float returnValue = 0;
        returnValue += clampGoalCount * 0.8f;
        returnValue += clampAssistCount * 0.4f;
        returnValue += clampCount * 0.2f;

        return returnValue;
    }

    public float GetDefenceRating(int deffenseCount, PlayerPositionInBranch pos)
    {
        /*
         * 수비 성공 횟수	획득점수_공격수	획득점수_미드필더	획득점수_수비수	획득점수_GK
1	0.2	0.4	1	0.4
2	0.3	0.6	1.2	0.6
3	0.4	0.8	1.4	0.8
4	0.6	1	1.5	1.2
5	0.8	1.2	1.6	1.5
         * */
        if (pos == PlayerPositionInBranch.None) return 0;
        int clampCount = Mathf.Clamp(deffenseCount, 0, 5);
        switch (clampCount)
        {
            case 1:
                if (pos.IsAttacker()) return 0.2f;
                if (pos.IsMidfielder()) return 0.4f;
                if (pos.IsDefender()) return 1f;
                if (pos == PlayerPositionInBranch.GK) return 0.4f;
                break;
            case 2:
                if (pos.IsAttacker()) return 0.3f;
                if (pos.IsMidfielder()) return 0.6f;
                if (pos.IsDefender()) return 1.2f;
                if (pos == PlayerPositionInBranch.GK) return 0.6f;
                break;
            case 3:
                if (pos.IsAttacker()) return 0.4f;
                if (pos.IsMidfielder()) return 0.8f;
                if (pos.IsDefender()) return 1.4f;
                if (pos == PlayerPositionInBranch.GK) return 0.8f;
                break;
            case 4:
                if (pos.IsAttacker()) return 0.6f;
                if (pos.IsMidfielder()) return 1f;
                if (pos.IsDefender()) return 1.5f;
                if (pos == PlayerPositionInBranch.GK) return 1.2f;
                break;
            case 5:
                if (pos.IsAttacker()) return 0.8f;
                if (pos.IsMidfielder()) return 1.2f;
                if (pos.IsDefender()) return 1.6f;
                if (pos == PlayerPositionInBranch.GK) return 1.5f;
                break;
            default:
                break;
        }
        return 0;
    }

    public float GetPatternSuccessRating(int successRate, PlayerPositionInBranch pos)
    {
        /*
         * 성공률 (이상)	성공률 (미만)	획득점수_공격수	획득점수_미드필더	획득점수_수비수	획득점수_GK
0	10	0.1	0.5	0.1	0.4
10	20	0.2	0.6	0.2	0.5
20	30	0.3	0.7	0.3	0.6
30	40	0.4	0.8	0.4	0.8
40	50	0.5	1	0.5	1
50	100	0.6	1.2	0.6	1.2
         * */
        if (pos == PlayerPositionInBranch.None) return 0;
        int index = 0;
        if (successRate >= 0 && successRate < 10) index = 0;
        else if (successRate >= 10 && successRate < 20) index = 1;
        else if (successRate >= 20 && successRate < 30) index = 2;
        else if (successRate >= 30 && successRate < 40) index = 3;
        else if (successRate >= 40 && successRate < 50) index = 4;
        else if (successRate >= 50 && successRate <= 100) index = 5;
        if (pos == PlayerPositionInBranch.None) return 0;
        switch (index)
        {
            case 0:
                if (pos.IsAttacker()) return 0.1f;
                if (pos.IsMidfielder()) return 0.5f;
                if (pos.IsDefender()) return 0.1f;
                if (pos == PlayerPositionInBranch.GK) return 0.4f;
                break;
            case 1:
                if (pos.IsAttacker()) return 0.2f;
                if (pos.IsMidfielder()) return 0.6f;
                if (pos.IsDefender()) return 0.2f;
                if (pos == PlayerPositionInBranch.GK) return 0.5f;
                break;
            case 2:
                if (pos.IsAttacker()) return 0.3f;
                if (pos.IsMidfielder()) return 0.7f;
                if (pos.IsDefender()) return 0.3f;
                if (pos == PlayerPositionInBranch.GK) return 0.6f;
                break;
            case 3:
                if (pos.IsAttacker()) return 0.4f;
                if (pos.IsMidfielder()) return 0.8f;
                if (pos.IsDefender()) return 0.4f;
                if (pos == PlayerPositionInBranch.GK) return 0.8f;
                break;
            case 4:
                if (pos.IsAttacker()) return 0.5f;
                if (pos.IsMidfielder()) return 1f;
                if (pos.IsDefender()) return 0.5f;
                if (pos == PlayerPositionInBranch.GK) return 1f;
                break;
            case 5:
                if (pos.IsAttacker()) return 0.6f;
                if (pos.IsMidfielder()) return 1.2f;
                if (pos.IsDefender()) return 0.6f;
                if (pos == PlayerPositionInBranch.GK) return 1.2f;
                break;
            default:
                break;
        }
        return 0;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="type">0:실점 1:옐로카드 2:레드카드</param>
    /// <param name="pos"></param>
    /// <returns></returns>
    public float GetPenaltyRating(int count, int type, PlayerPositionInBranch pos)
    {
        /*
        이벤트	획득점수_공격수	획득점수_미드필더	획득점수_수비수	획득점수_GK	최대 횟수
실점	    -0.2	-0.4	-0.6	-0.6	3
옐로카드	-0.4	-0.4	-0.4	-0.4	1
레드카드	-1  	-1  	-1  	-1	    1
         */
        if (pos == PlayerPositionInBranch.None) return 0;
        int clampCount = 0;
        if (type == 0)
        {
            clampCount = Mathf.Clamp(count, 0, 3);
        }
        else
        {
            clampCount = Mathf.Clamp(count, 0, 1);
        }

        switch (type)
        {
            case 0: // 실점
                if (pos.IsAttacker()) return -0.2f * clampCount;
                if (pos.IsMidfielder()) return -0.4f * clampCount;
                if (pos.IsDefender()) return -0.6f * clampCount;
                if (pos == PlayerPositionInBranch.GK) return -0.6f * clampCount;
                break;
            case 1: // 옐로카드
                if (pos.IsAttacker()) return -0.4f * clampCount;
                if (pos.IsMidfielder()) return -0.4f * clampCount;
                if (pos.IsDefender()) return -0.4f * clampCount;
                if (pos == PlayerPositionInBranch.GK) return -0.4f * clampCount;
                break;
            case 2: // 레드카드
                if (pos.IsAttacker()) return -1f * clampCount;
                if (pos.IsMidfielder()) return -1f * clampCount;
                if (pos.IsDefender()) return -1f * clampCount;
                if (pos == PlayerPositionInBranch.GK) return -1f * clampCount;
                break;
            default:
                break;
        }
        return 0;
    }
    #endregion


    public bool IsHilightSkillIndex(SkillType skillType, bool isUserPlayer = true, bool isAwayAttack = false)
    {
        if (isAwayAttack && isUserPlayer && skillType == SkillType.BuffDefensive)
        {
            return true;
        }
        else if (isAwayAttack && !isUserPlayer && skillType == SkillType.BuffAggressive)
        {
            return true;
        }
        else if (!isAwayAttack && isUserPlayer && skillType == SkillType.BuffAggressive)
        {
            return true;
        }
        else if (!isAwayAttack && !isUserPlayer && skillType == SkillType.BuffDefensive)
        {
            return true;
        }
        return false;
    }

    public List<int> GetHighlightIndices(int highlightMaxCount = 3)
    {
        List<int> highlightIndices = new List<int>();

        // 1. chainHighlightPoint에서 값이 28인 인덱스를 수집
        for (int i = 0; i < chainHighlightPoint.Count; i++)
        {
            if (chainHighlightPoint[i] == 28)
            {
                highlightIndices.Add(i);
            }
        }

        // 2. 수집된 인덱스의 개수가 3개 미만이면, 나머지 값들 중 가장 높은 값을 가진 인덱스를 추가
        if (highlightIndices.Count < highlightMaxCount)
        {
            List<int> remainingIndexes = new List<int>();
            for (int i = 0; i < chainHighlightPoint.Count; i++)
            {
                if (chainHighlightPoint[i] != 28)
                {
                    remainingIndexes.Add(i);
                }
            }

            // 나머지 값들 중 가장 높은 값을 가진 인덱스를 추가
            remainingIndexes.Sort((a, b) => chainHighlightPoint[b].CompareTo(chainHighlightPoint[a]));
            int neededCount = highlightMaxCount - highlightIndices.Count;
            for (int i = 0; i < neededCount && i < remainingIndexes.Count; i++)
            {
                highlightIndices.Add(remainingIndexes[i]);
            }
        }

        highlightIndices.Sort();

        return highlightIndices;
    }

    public List<int> GetHighlightIndices(List<int> highlightPoints, int highlightMaxCount = 3, int startIndex = 0)
    {
        List<int> highlightIndices = new List<int>();

        // 1. chainHighlightPoint에서 값이 28인 인덱스를 수집
        for (int i = 0; i < highlightPoints.Count; i++)
        {
            if (highlightPoints[i] == 28 || highlightPoints[i] == 27)
            {
                highlightIndices.Add(i + startIndex);
            }
        }

        // 2. 수집된 인덱스의 개수가 3개 미만이면, 나머지 값들 중 가장 높은 값을 가진 인덱스를 추가
        if (highlightIndices.Count < highlightMaxCount)
        {
            List<int> remainingIndexes = new List<int>();
            for (int i = 0; i < highlightPoints.Count; i++)
            {
                if (highlightPoints[i] != 28 && highlightPoints[i] != 27)
                {
                    remainingIndexes.Add(i);
                }
            }

            //Debug.Log("Remaining Indexes\n" + string.Join("\n", remainingIndexes));
            //// remainingIndex의 highlighPoint값을 로그로 
            //string log = "";
            //for (int i = 0; i < remainingIndexes.Count; i++)
            //{
            //    log += $"Index : {remainingIndexes[i] + startIndex}, HighlightPoint : {highlightPoints[remainingIndexes[i]]}\n";
            //}

            //Debug.Log(log);


            // 나머지 값들 중 가장 높은 값을 가진 인덱스를 추가
            remainingIndexes.Sort((a, b) => highlightPoints[b].CompareTo(highlightPoints[a]));
            int neededCount = highlightMaxCount - highlightIndices.Count;
            for (int i = 0; i < neededCount && i < remainingIndexes.Count; i++)
            {
                highlightIndices.Add(remainingIndexes[i] + startIndex);
            }
        }

        highlightIndices.Sort();

        SimulateLog("Highlight Indices : " + string.Join(",", highlightIndices));

        return highlightIndices;
    }

    private void GetHighlight(int count, int Index = 0)
    {
        List<bool> QuaterHighlight = new List<bool>();
        List<int> indices = new List<int>();

        for (int i = 0; i < 4; i++)
        {
            QuaterHighlight.Add(false);
        }

        int Quater1 = 22;
        int Quater2 = halfIndex;
        int Quater3 = halfIndex + 22;
        int Quater4 = chains.Count;

        int setPieceCount = 0;

        List<int> ints = new List<int>();
        ints.Add(Quater1);
        ints.Add(Quater2);
        ints.Add(Quater3);
        ints.Add(Quater4);


        for (int i = 0; i < 4; i++)
        {
            int startIndex = i == 0 ? 0 : ints[i - 1];
            int endIndex = ints[i];
            if (startIndex < Index)
                continue;
            if (IsExsistInGoal(startIndex, endIndex, out int index) && !indices.Contains(index))
            {
                if (index < Index)
                    continue;
                QuaterHighlight[i] = true;

                indices.Add(index);
                continue;
            }
            else if (IsExsistInSkill(startIndex, endIndex, out index) && !indices.Contains(index))
            {
                if (index < Index)
                    continue;
                QuaterHighlight[i] = true;
                indices.Add(index);
                continue;
            }
            else if (IsExsistInSetPiece(startIndex, endIndex, out index) && !indices.Contains(index))
            {
                if (index < Index)
                    continue;
                QuaterHighlight[i] = true;
                indices.Add(index);
                continue;
            }
            else if (IsExsistInHighFormationPattern(startIndex, endIndex, out index) && !indices.Contains(index))
            {
                if (index < Index)
                    continue;
                QuaterHighlight[i] = true;
                indices.Add(index);
                continue;
            }
            else if (IsExsistInHighNormalPattern(startIndex, endIndex, out index) && !indices.Contains(index))
            {
                if (index < Index)
                    continue;
                QuaterHighlight[i] = true;
                indices.Add(index);
                continue;
            }

            QuaterHighlight[i] = false;
        }

        for (int i = 0; i < indices.Count; i++)
        {
            if (chains[indices[i]].CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick ||
                chains[indices[i]].CHAIN_TYPE == (int)CHAINTYPE.FreeKick ||
                chains[indices[i]].CHAIN_TYPE == (int)CHAINTYPE.CornerKick)
            {
                setPieceCount++;
            }
        }

        int quaterCount = indices.Count;

        int goalCount = GetPatternGoal(indices, Index);
        if (goalCount > 0)
        {
#if UNITY_EDITOR
            Debug.Log($"{indices[indices.Count - 1]} is Last Goal");
#endif
        }
        GetPatternSkill(indices, Index);
        GetPatternSetPiece(indices, 3 - setPieceCount, Index);

        GetPatternByValue(indices, false, 3, 4, Index);    //고가치 포메이션 패턴
        GetPatternByValue(indices, true, 2, 2, Index);     //중가치 포메이션,공통 패턴
        GetPatternByValue(indices, true, 1, 2, Index);     //저가치 포메이션 패턴

        GetPatternByValue(indices, false, 3, 4, Index);    //고가치 포메이션 패턴
        GetPatternByValue(indices, true, 2, 2, Index);     //중가치 포메이션,공통 패턴
        GetPatternByValue(indices, true, 1, 2, Index);     //저가치 포메이션 패턴

        GetPatternByValue(indices, false, 3, 4, Index);    //고가치 포메이션 패턴
        GetPatternByValue(indices, true, 2, 2, Index);     //중가치 포메이션,공통 패턴
        GetPatternByValue(indices, true, 1, 2, Index);     //저가치 포메이션 패턴

        int getCount = quaterCount + goalCount > count ? quaterCount + goalCount : count;

        var tempList = indices.Take(goalCount > count ? goalCount : count);

        chainHighlightIndex.AddRange(indices.Take(getCount > count ? getCount : count));
    }

    private bool IsExsistInGoal(int startIndex, int endIndex, out int index)
    {
        index = -1;

        for (int i = startIndex; i < endIndex; i++)
        {
            if (chainInstances[i].SuccessPoint == chains[i].CHAIN_NUM)
            {
                index = i;
                return true;
            }
        }
        return false;
    }

    private bool IsExsistInSkill(int startIndex, int endIndex, out int index)
    {
        index = -1;
        for (int i = startIndex; i < endIndex; i++)
        {
            if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Skill)
            {
                index = i;
                return true;
            }
        }
        return false;
    }

    private bool IsExsistInSetPiece(int startIndex, int endIndex, out int index)
    {
        index = -1;
        for (int i = startIndex; i < endIndex; i++)
        {
            if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.CornerKick || chains[i].CHAIN_TYPE == (int)CHAINTYPE.FreeKick || chains[i].CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick)
            {
                index = i;
                return true;
            }
        }
        return false;
    }

    private bool IsExsistInHighFormationPattern(int startIndex, int endIndex, out int index)
    {
        index = -1;
        for (int i = startIndex; i < endIndex; i++)
        {
            if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Formation && GetPatternValue(chains[i].CHAIN_NUM, chainInstances[i].SuccessPoint) == 3)
            {
                index = i;
                return true;
            }
        }
        return false;
    }

    private bool IsExsistInHighNormalPattern(int startIndex, int endIndex, out int index)
    {
        index = -1;
        for (int i = startIndex; i < endIndex; i++)
        {
            if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Normal && GetPatternValue(chains[i].CHAIN_NUM, chainInstances[i].SuccessPoint) == 2)
            {
                index = i;
                return true;
            }
        }
        return false;
    }

    private int GetPatternGoal(List<int> indicies, int startIndex = 0)
    {
        int goalCount = 0;
        for (int i = startIndex; i < chains.Count; i++)
        {
            if (chainInstances[i].SuccessPoint == chains[i].CHAIN_NUM)
            {
                if (indicies.Contains(i) == false)
                {
                    indicies.Add(i);
                    goalCount++;
                }
            }

            if (chainInstances[i].SuccessPoint > chains[i].CHAIN_NUM)
            {
#if UNITY_EDITOR
                Debug.LogError($"[ChainSimulator] Goal at {i} - SuccessPoint: {chainInstances[i].SuccessPoint}, CHAIN_NUM: {chains[i].CHAIN_NUM}");
#endif
            }
        }
        return goalCount;
    }

    private void GetPatternSkill(List<int> indicies, int startIndex = 0)
    {
        for (int i = startIndex; i < chains.Count; i++)
        {
            if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.Skill)
            {
                if (indicies.Contains(i) == false)
                {
                    indicies.Add(i);
                }
            }
        }
    }

    private void GetPatternSetPiece(List<int> indices, int count, int startIndex = 0)
    {
        int checkCount = 0;
        for (int i = startIndex; i < chains.Count; i++)
        {
            if (chains[i].CHAIN_TYPE == (int)CHAINTYPE.CornerKick || chains[i].CHAIN_TYPE == (int)CHAINTYPE.FreeKick || chains[i].CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick)
            {
                if (indices.Contains(i) == false)
                {
                    indices.Add(i);
                    checkCount++;
                }
            }
            if (checkCount == count) break;
        }
    }

    private int GetScore(int index, bool isHome)
    {
        int score = 0;
        for (int i = 0; i < index; i++)
        {
            if (chainInstances[i].SuccessPoint == chains[i].CHAIN_NUM && chainInstances[i].IsAway == !isHome)
            {
                score++;
            }
        }
        return score;
    }

    private float GetSuccessRateFactor(int index, bool isHome)
    {
        int score = GetScore(index, isHome);

        if (score == 5) return 0.8f;
        else if (score == 6) return 0.6f;
        else if (score == 7) return 0.5f;
        else if (score >= 8) return 0.4f;
        else return 1f;

        // switch (score)
        // {
        //     case 5:
        //         return 0.8f;
        //     case 6:
        //         return 0.6f;
        //     case 7:
        //         return 0.5f;
        //     case 8:
        //         return 0.4f;
        //     default:
        //         return 1f;
        // }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="indices"></param>
    /// <param name="isTotal">포메이션 공통 모두인지 아닌지 (아니면 포메이션만)</param>
    /// <param name="value"></param>
    /// <param name="count"></param>
    private void GetPatternByValue(List<int> indices, bool isTotal, int value, int count, int startIndex = 0)
    {

        switch (value)
        {
            case 1:
                {
                    // 1. chains에서 각 요소와 인덱스를 함께 저장합니다.
                    var highChainWithIndex = chains
                        .Select((x, index) => new { Item = x, Index = index })
                        .Where(x =>
                            x.Index >= startIndex &&
                            !indices.Contains(x.Index) &&
                            x.Item.CHAIN_TYPE == (int)CHAINTYPE.Formation &&
                            GetPatternValue(x.Item.CHAIN_NUM, chainInstances[x.Index].SuccessPoint) == 3)
                        .ToList();

                    // 2. RandomPickWithoutOverlap 메서드를 이용해 임의 선택 (여기서 T는 익명 타입)
                    var selectedHighChain = highChainWithIndex.RandomPickWithoutOverlap(count);

                    // 중복된 인덱스가 있는지 그룹으로 확인 후 Debug 출력
                    var duplicateIndices = selectedHighChain
                        .GroupBy(x => x.Index)
                        .Where(g => g.Count() > 1)
                        .Select(g => g.Key)
                        .ToList();

                    if (duplicateIndices.Any())
                    {
#if UNITY_EDITOR
                        Debug.Log("중복된 Index가 발견됨: " + string.Join(", ", duplicateIndices));
#endif
                    }

                    // 3. 선택된 각 요소의 인덱스를 indices에 추가
                    selectedHighChain.ForEach(x => indices.Add(x.Index));
                }
                break;
            case 2:
                {
                    // 1. chains에서 각 요소와 인덱스를 함께 저장합니다.
                    var midChainWithIndex = chains
                        .Select((x, index) => new { Item = x, Index = index })
                        .Where(x =>
                            x.Index >= startIndex &&
                            !indices.Contains(x.Index) &&
                            (isTotal ? ((CHAINTYPE)x.Item.CHAIN_TYPE).IsCommon() : (x.Item.CHAIN_TYPE == (int)CHAINTYPE.Formation)) &&
                            GetPatternValue(x.Item.CHAIN_NUM, chainInstances[x.Index].SuccessPoint) == 2)
                        .ToList();

                    // 2. RandomPickWithoutOverlap 메서드를 이용해 임의 선택 (여기서 T는 익명 타입)
                    var selectedMidChain = midChainWithIndex.RandomPickWithoutOverlap(count);

                    // 중복된 인덱스가 있는지 그룹으로 확인 후 Debug 출력
                    var duplicateIndices = selectedMidChain
                        .GroupBy(x => x.Index)
                        .Where(g => g.Count() > 1)
                        .Select(g => g.Key)
                        .ToList();

                    if (duplicateIndices.Any())
                    {
#if UNITY_EDITOR
                        Debug.Log("중복된 Index가 발견됨: " + string.Join(", ", duplicateIndices));
#endif
                    }

                    // 3. 선택된 각 요소의 인덱스를 indices에 추가
                    selectedMidChain.ForEach(x => indices.Add(x.Index));
                }
                break;
            case 3:
                {
                    // 1. chains에서 각 요소와 인덱스를 함께 저장합니다.
                    var lowChainWithIndex = chains
                        .Select((x, index) => new { Item = x, Index = index })
                        .Where(x =>
                            x.Index >= startIndex &&
                            !indices.Contains(x.Index) &&
                            (isTotal ? ((CHAINTYPE)x.Item.CHAIN_TYPE).IsCommon() : (x.Item.CHAIN_TYPE == (int)CHAINTYPE.Formation)) &&
                            GetPatternValue(x.Item.CHAIN_NUM, chainInstances[x.Index].SuccessPoint) == 1)
                        .ToList();
                    // 2. RandomPickWithoutOverlap 메서드를 이용해 임의 선택 (여기서 T는 익명 타입)
                    var selectedLowChain = lowChainWithIndex.RandomPickWithoutOverlap(count);
                    // 중복된 인덱스가 있는지 그룹으로 확인 후 Debug 출력
                    var duplicateIndices = selectedLowChain
                        .GroupBy(x => x.Index)
                        .Where(g => g.Count() > 1)
                        .Select(g => g.Key)
                        .ToList();
                    if (duplicateIndices.Any())
                    {
#if UNITY_EDITOR
                        Debug.Log("중복된 Index가 발견됨: " + string.Join(", ", duplicateIndices));
#endif
                    }
                    // 3. 선택된 각 요소의 인덱스를 indices에 추가
                    selectedLowChain.ForEach(x => indices.Add(x.Index));
                }
                break;
            default:
                break;
        }

    }

    /// <summary>
    /// 패턴을 계산한다.
    /// 3이면 HIGH, 2이면 MID, 1이면 LOW
    /// </summary>
    /// <param name="branchNum"></param>
    /// <param name="successPoint"></param>
    /// <returns></returns>
    private int GetPatternValue(int branchNum, int successPoint)
    {
        if (branchNum == 3)
        {
            if (successPoint >= 2) return 3;
            else if (successPoint == 1) return 2;
            else return 1;
        }

        if (branchNum == 4)
        {
            if (successPoint >= 3) return 3;
            else if (successPoint >= 2) return 2;
            else return 1;
        }

        if (branchNum == 5)
        {
            if (successPoint >= 4) return 3;
            else if (successPoint >= 2) return 2;
            else return 1;
        }

        return 0;
    }


    #region Timeline
    /// <summary>
    /// 타임라인 이벤트를 추가한다.
    /// </summary>
    /// <param name="type">이벤트 유형 (Goal, Shift, CornerKick, FreeKick, PenaltyKick)</param>
    /// <param name="time">현재 체인 인덱스 또는 경기 시간</param>
    /// <param name="targetPlayerId">
    ///   - 교체일 경우: 들어가는 선수 ID  
    ///   - 골일 경우: 골을 넣은 선수 ID
    /// </param>
    /// <param name="subTargetPlayerId">
    ///   - 교체일 경우: 나가는 선수 ID  
    ///   - 골일 경우: 어시스트 선수 ID
    /// </param>
    public void AddTimelineEvent(ChainResultTimeline.TimelineType type, int time, int targetPlayerId, int subTargetPlayerId, bool isHome)
    {
        ChainResultTimeline timelineEvent = new ChainResultTimeline(type, time, targetPlayerId, subTargetPlayerId, isHome);
        resultTimelines.Add(timelineEvent);
#if UNITY_EDITOR
        Debug.Log($"[Timeline] 이벤트 추가: {type} / 시간: {time} / 대상: {targetPlayerId} / 서브대상: {subTargetPlayerId}");
#endif
    }

    #endregion

    public void SimulateLog(string value)
    {
        if (isDebug)
        {
#if UNITY_EDITOR
            Debug.Log(value);
#endif
        }
    }

    private void RecordPlayerMatchResult(ChainData chain, SimulationChainInstance chainInstance, int j,
            BF.Data.Player targetPlayer, BF.Data.Player defensePlayer, bool isHome, bool condition)
    {
        var turn = ChainData.GetTurn(chain.ID);
        var branch = turn.branches[j];

        if (chain.IsContainStat(j, chainInstance.ShootingIndex, false, (int)StatType.Pass))
        {
            RecordPassResult(targetPlayer, defensePlayer, isHome, condition);
        }

        if (chain.CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick)
        {
            targetPlayer.stat.PlayerMatchResult.pkCount++;
        }

        if (chain.IsContainStat(j, chainInstance.ShootingIndex, false, (int)StatType.Dribble))
        {
            RecordDribbleResult(targetPlayer, condition);
        }

        if (!condition)
        {
            RecordDefenseResult(branch, defensePlayer, turn, chain, chainInstance, j);
        }
        else
        {
            RecordAttackResult(branch, defensePlayer);
        }
    }

    private void RecordPassResult(BF.Data.Player targetPlayer, BF.Data.Player defensePlayer, bool isHome, bool condition)
    {
        targetPlayer.stat.PlayerMatchResult.passCount++;
        defensePlayer.stat.PlayerMatchResult.interceptCount++;
        matchResult.AddMatchResultData(isHome, MatchResultDataType.TeamPass);

        if (!condition)
        {
            defensePlayer.stat.PlayerMatchResult.successInterceptCount++;
            return;
        }

        targetPlayer.stat.PlayerMatchResult.successPassCount++;
        matchResult.AddMatchResultData(isHome, MatchResultDataType.TeamPassSuccess);
    }

    private void RecordDribbleResult(BF.Data.Player targetPlayer, bool condition)
    {
        targetPlayer.stat.PlayerMatchResult.dribbleCount++;
        if (condition)
        {
            targetPlayer.stat.PlayerMatchResult.successDribbleCount++;
        }
    }

    private void RecordDefenseResult(BranchBehaviour branch, BF.Data.Player defensePlayer, Turn turn, ChainData chain, SimulationChainInstance chainInstance, int j)
    {
        if (branch.conditionDeffensePlayer.failedActionList.Any(p =>
            p.action >= CB2PlayerActionType.tackle &&
            p.action < CB2PlayerActionType.____GET_PASS____))
        {
            defensePlayer.stat.PlayerMatchResult.tackleCount++;
            defensePlayer.stat.PlayerMatchResult.successTackleCount++;
        }

        if (branch.conditionDeffensePlayer.failedActionList.Any(p =>
            p.action >= CB2PlayerActionType.bodycheck_run_L &&
            p.action <= CB2PlayerActionType.bodycheck_run_R_NoBall))
        {
            defensePlayer.stat.PlayerMatchResult.shoulderChargeCount++;
            defensePlayer.stat.PlayerMatchResult.successShoulderChargeCount++;
        }

        if (j == turn.branches.Length - 1)
        {
            bool isValidShot = DetermineValidShot(chain, chainInstance);
            defensePlayer.stat.PlayerMatchResult.gkDeffenseCount++;
            if (isValidShot)
                defensePlayer.stat.PlayerMatchResult.gkSaveCount++;
        }
    }

    private void RecordAttackResult(BranchBehaviour branch, BF.Data.Player defensePlayer)
    {
        if (branch.conditionDeffensePlayer.actionList.Any(p =>
            p.action >= CB2PlayerActionType.tackle &&
            p.action < CB2PlayerActionType.____GET_PASS____))
        {
            defensePlayer.stat.PlayerMatchResult.tackleCount++;
        }

        if (branch.conditionDeffensePlayer.actionList.Any(p =>
            p.action >= CB2PlayerActionType.bodycheck_run_L &&
            p.action <= CB2PlayerActionType.bodycheck_run_R_NoBall))
        {
            defensePlayer.stat.PlayerMatchResult.shoulderChargeCount++;
        }
    }

    private void RecordPositionBasedResult(int attackerIndex, int defenderIndex, bool isHome, bool condition)
    {
        RecordAttackerPosition(attackerIndex, isHome);
        // defensePlayer 매개변수 사용 없이 직접 포지션만 처리
        RecordDefenderPositionByIndex(defenderIndex, isHome, condition);
    }

    private void RecordDefenderPositionByIndex(int defenderIndex, bool isHome, bool condition)
    {
        var position = (PlayerPositionInBranch)(defenderIndex + 1);
        if (position.IsAttacker())
        {
            RecordDefenseType(isHome, condition, MatchResultDataType.ForwardDeffenseCount, MatchResultDataType.ForwardDeffenseSuccess);
        }
        else if (position.IsMidfielder())
        {
            RecordDefenseType(isHome, condition, MatchResultDataType.MidDeffenseCount, MatchResultDataType.MidDeffenseSuccess);
        }
        else if (position.IsDefender())
        {
            RecordDefenseType(isHome, condition, MatchResultDataType.BackDeffenseCount, MatchResultDataType.BackDeffenseSuccess);
        }
        else if (position == PlayerPositionInBranch.GK)
        {
            RecordDefenseType(isHome, condition, MatchResultDataType.GKDeffenseCount, MatchResultDataType.GKDeffenseSuccess);
        }
    }

    private void RecordAttackerPosition(int attackerIndex, bool isHome)
    {
        var position = (PlayerPositionInBranch)(attackerIndex + 1);
        switch (position)
        {
            case PlayerPositionInBranch.LW:
                matchResult.AddMatchResultData(isHome, MatchResultDataType.LeftOffense);
                break;
            case PlayerPositionInBranch.ST:
                matchResult.AddMatchResultData(isHome, MatchResultDataType.CenterOffense);
                break;
            case PlayerPositionInBranch.RW:
                matchResult.AddMatchResultData(isHome, MatchResultDataType.RightOffense);
                break;
        }
    }

    private void RecordDefenseType(bool isHome, bool condition, MatchResultDataType countType, MatchResultDataType successType)
    {
        matchResult.AddMatchResultData(!isHome, countType);
        if (condition)
        {
            matchResult.AddMatchResultData(!isHome, successType);
        }
    }

    private void RecordShootingResult(ChainData chain, SimulationChainInstance chainInstance, Turn turn, int j,
            BF.Data.Player targetPlayer, BF.Data.Player defensePlayer, bool isHome, bool condition)
    {
        if (j == turn.branches.Length - 1)
        {
            targetPlayer.stat.PlayerMatchResult.shootCount++;
        }

        if (chainInstance.SuccessPoint == turn.branches.Length)
        {
            RecordGoal(isHome, targetPlayer, defensePlayer, chain);
        }
        else if (chainInstance.SuccessPoint == turn.branches.Length - 1)
        {
            RecordShot(targetPlayer, defensePlayer, chain, chainInstance, isHome);
        }


    }

    private void RecordGoal(bool isHome, BF.Data.Player targetPlayer, BF.Data.Player defensePlayer, ChainData chain)
    {
        if (isHome)
        {
            homeScore++;
        }
        else
        {
            awayScore++;
        }

        matchResult.AddMatchResultData(isHome, MatchResultDataType.Shoot, 1);
        matchResult.AddMatchResultData(isHome, MatchResultDataType.ValidShot, 1);

        if (chain.CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick)
        {
            targetPlayer.stat.PlayerMatchResult.successPKCount++;
            defensePlayer.stat.PlayerMatchResult.penaltyDefenseCount++;
        }
        else if (chain.CHAIN_TYPE == (int)CHAINTYPE.FreeKick)
        {
            var setPieceData = SetPlayData.GetSimulateInfos(chain.ID);
            if (setPieceData.attacker2Stat1 == 0)
            {
                targetPlayer.stat.PlayerMatchResult.freeKickCount++;
                targetPlayer.stat.PlayerMatchResult.successFreeKickCount++;
                defensePlayer.stat.PlayerMatchResult.freeKickDefenseCount++;
            }

        }
        else if (chain.CHAIN_TYPE == (int)CHAINTYPE.CornerKick)
        {
            targetPlayer.stat.PlayerMatchResult.cornerKickCount++;
            targetPlayer.stat.PlayerMatchResult.successCornerKickCount++;
        }

        targetPlayer.stat.PlayerMatchResult.validShotCount++;
    }

    private void RecordShot(BF.Data.Player targetPlayer, BF.Data.Player defensePlayer, ChainData chain, SimulationChainInstance chainInstance, bool isHome)
    {
        matchResult.AddMatchResultData(isHome, MatchResultDataType.Shoot, 1);

        bool isValidShot = DetermineValidShot(chain, chainInstance);
        if (isValidShot)
        {
            matchResult.AddMatchResultData(isHome, MatchResultDataType.ValidShot, 1);
            targetPlayer.stat.PlayerMatchResult.validShotCount++;
            matchResult.AddMatchResultData(!isHome, MatchResultDataType.GkSave, 1);
        }

        if (chain.CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick)
        {
            defensePlayer.stat.PlayerMatchResult.penaltyDefenseCount++;
            defensePlayer.stat.PlayerMatchResult.penaltySuccessDefenseCount++;
        }
        else if (chain.CHAIN_TYPE == (int)CHAINTYPE.FreeKick)
        {
            var setPieceData = SetPlayData.GetSimulateInfos(chain.ID);
            if (setPieceData.attacker2Stat1 == 0)
            {
                targetPlayer.stat.PlayerMatchResult.freeKickCount++;
                defensePlayer.stat.PlayerMatchResult.freeKickDefenseCount++;
                defensePlayer.stat.PlayerMatchResult.freeKickSuccessDefenseCount++;
            }
        }
        else if (chain.CHAIN_TYPE == (int)CHAINTYPE.CornerKick)
        {
            targetPlayer.stat.PlayerMatchResult.cornerKickCount++;
        }
    }

    private bool DetermineValidShot(ChainData chain, SimulationChainInstance chainInstance)
    {
        bool isValidShot = chain.SHOOT_TYPE_1 == 1;

        if (chainInstance.ShootingIndex != -1 && chainInstance.ShootingIndex != 0)
        {
            if (chainInstance.ShootingIndex == 2)
            {
                isValidShot = chain.SHOOT_TYPE_2 == 1;
            }
            else if (chainInstance.ShootingIndex == 3)
            {
                isValidShot = chain.SHOOT_TYPE_3 == 1;
            }
        }

        return isValidShot;
    }

    [ContextMenu("TestShuffle")]
    public void TestShuffleComparison()
    {
        // 테스트용 리스트 준비
        List<int> testList1 = new List<int> { 1, 2, 3, 4, 5 };
        List<bool> testList2 = new List<bool> { true, false, true, false, true };

        List<int> originalList1 = new List<int>(testList1);
        List<bool> originalList2 = new List<bool>(testList2);

#if UNITY_EDITOR
        Debug.Log("=== 원본 리스트 ===");
        Debug.Log($"List1: [{string.Join(", ", testList1)}]");
        Debug.Log($"List2: [{string.Join(", ", testList2)}]");
#endif

        // ShuffleWith 테스트 (UnityEngine.Random 시드 설정)
        UnityEngine.Random.InitState(12345);
        List<int> shuffleWithList1 = new List<int>(originalList1);
        List<bool> shuffleWithList2 = new List<bool>(originalList2);
        shuffleWithList1.ShuffleWith(shuffleWithList2);

#if UNITY_EDITOR
        Debug.Log("=== ShuffleWith 결과 ===");
        Debug.Log($"List1: [{string.Join(", ", shuffleWithList1)}]");
        Debug.Log($"List2: [{string.Join(", ", shuffleWithList2)}]");
#endif

        // ShuffleLists 테스트 (System.Random은 시드를 미리 설정할 수 없으므로 여러 번 테스트)
        List<int> shuffleListsList1 = new List<int>(originalList1);
        List<bool> shuffleListsList2 = new List<bool>(originalList2);
        ExtentionsList.ShuffleLists(shuffleListsList1, shuffleListsList2);

#if UNITY_EDITOR
        Debug.Log("=== ShuffleLists 결과 ===");
        Debug.Log($"List1: [{string.Join(", ", shuffleListsList1)}]");
        Debug.Log($"List2: [{string.Join(", ", shuffleListsList2)}]");
#endif

        // 동기화 검증
        bool isShuffleWithSynced = true;
        bool isShuffleListsSynced = true;

        for (int i = 0; i < originalList1.Count; i++)
        {
            // ShuffleWith 동기화 검증
            int originalIndex1 = originalList1.IndexOf(shuffleWithList1[i]);
            bool originalBool1 = originalList2[originalIndex1];
            if (originalBool1 != shuffleWithList2[i])
            {
                isShuffleWithSynced = false;
#if UNITY_EDITOR
                Debug.LogError($"ShuffleWith 동기화 오류: index {i}, expected {originalBool1}, got {shuffleWithList2[i]}");
#endif
            }

            // ShuffleLists 동기화 검증
            int originalIndex2 = originalList1.IndexOf(shuffleListsList1[i]);
            bool originalBool2 = originalList2[originalIndex2];
            if (originalBool2 != shuffleListsList2[i])
            {
                isShuffleListsSynced = false;
#if UNITY_EDITOR
                Debug.LogError($"ShuffleLists 동기화 오류: index {i}, expected {originalBool2}, got {shuffleListsList2[i]}");
#endif
            }
        }

#if UNITY_EDITOR
        Debug.Log($"ShuffleWith 동기화 상태: {(isShuffleWithSynced ? "OK" : "FAILED")}");
        Debug.Log($"ShuffleLists 동기화 상태: {(isShuffleListsSynced ? "OK" : "FAILED")}");
#endif
    }

    [ContextMenu("TestShuffleMultiple")]
    public void TestShuffleMultiple()
    {
#if UNITY_EDITOR
        Debug.Log("=== 여러 번 테스트 (동일 시드) ===");
#endif

        for (int test = 0; test < 3; test++)
        {
#if UNITY_EDITOR
            Debug.Log($"\n--- 테스트 #{test + 1} ---");
#endif

            // 동일한 시드로 테스트
            UnityEngine.Random.InitState(12345);
            List<int> list1 = new List<int> { 1, 2, 3, 4, 5, 6 };
            List<bool> list2 = new List<bool> { true, false, true, false, true, false };

            List<int> originalList1 = new List<int>(list1);
            List<bool> originalList2 = new List<bool>(list2);

            list1.ShuffleWith(list2);

#if UNITY_EDITOR
            Debug.Log($"ShuffleWith 결과 #{test + 1}:");
            Debug.Log($"  List1: [{string.Join(", ", list1)}]");
            Debug.Log($"  List2: [{string.Join(", ", list2)}]");
#endif

            // 동기화 확인
            bool synced = true;
            for (int i = 0; i < originalList1.Count; i++)
            {
                int originalIndex = originalList1.IndexOf(list1[i]);
                if (originalList2[originalIndex] != list2[i])
                {
                    synced = false;
                    break;
                }
            }
#if UNITY_EDITOR
            Debug.Log($"  동기화: {(synced ? "OK" : "FAILED")}");
#endif
        }
    }

    [ContextMenu("TestLargeList")]
    public void TestLargeListShuffle()
    {
#if UNITY_EDITOR
        Debug.Log("=== 큰 리스트 테스트 (성능 및 정확성) ===");
#endif

        // 큰 리스트 생성 (체인 시뮬레이션과 유사한 크기)
        int size = 100;
        List<int> chains = new List<int>();
        List<bool> isAwayList = new List<bool>();

        for (int i = 0; i < size; i++)
        {
            chains.Add(i);
            isAwayList.Add(i % 2 == 0); // 짝수는 home, 홀수는 away
        }

        List<int> originalChains = new List<int>(chains);
        List<bool> originalIsAway = new List<bool>(isAwayList);

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        chains.ShuffleWith(isAwayList);
        stopwatch.Stop();

#if UNITY_EDITOR
        Debug.Log($"크기 {size} 리스트 셔플 시간: {stopwatch.ElapsedMilliseconds}ms");
#endif

        // 동기화 검증
        bool isValid = true;
        int homeCount = 0;
        int awayCount = 0;

        for (int i = 0; i < size; i++)
        {
            int originalIndex = originalChains.IndexOf(chains[i]);
            if (originalIsAway[originalIndex] != isAwayList[i])
            {
                isValid = false;
#if UNITY_EDITOR
                Debug.LogError($"동기화 오류 at index {i}");
#endif
                break;
            }

            if (isAwayList[i]) awayCount++;
            else homeCount++;
        }

#if UNITY_EDITOR
        Debug.Log($"대용량 테스트 결과:");
        Debug.Log($"  동기화 상태: {(isValid ? "OK" : "FAILED")}");
        Debug.Log($"  Home 체인: {homeCount}, Away 체인: {awayCount}");
        Debug.Log($"  첫 10개: [{string.Join(", ", chains.Take(10))}]");
        Debug.Log($"  Away 여부: [{string.Join(", ", isAwayList.Take(10))}]");
#endif
    }
}
