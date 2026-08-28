using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Policy;
using UnityEngine;

public enum MatchResultDataType
{
    LeftOffense,     // 왼쪽 공격
    RightOffense,    // 오른쪽 공격
    CenterOffense,   // 중앙 공격
    TeamPass,
    TeamPassSuccess,
    ForwardDeffenseSuccess, // 전방 수비
    MidDeffenseSuccess,     // 중앙 수비
    BackDeffenseSuccess,    // 후방 수비
    GKDeffenseSuccess,      // 골키퍼 수비
    ForwardDeffenseCount, // 전방 수비 횟수
    MidDeffenseCount,     // 중앙 수비 횟수
    BackDeffenseCount,    // 후방 수비 횟수
    GKDeffenseCount,      // 골키퍼 수비 횟수
    Shoot,           // 슈팅
    ValidShot,       // 유효 슈팅
    CornerKick,      // 코너킥
    FreeKick,        // 프리킥
    PassSuccess,     // 패스 성공
    DefenseSuccess,  // 수비 성공
    PenaltyKick,     // 패널티킥
    GkSave           // 골키퍼 세이브
}

#region QA 데이터
#if UNITY_EDITOR
public struct BranchCalculateData
{
    /*
  [패턴 기본 정보]
{0}번째 하이라이트 ({1}분)
체인ID
분기 인덱스
분기 갯수
포메이션
공격수 (결정력, 슈팅)
서브공격수 (패스)
GK (GK, 점프)
서브수비 (수비, 속력)
공격자 스탯 : 
수비자 스탯 : 
스탯 차이 : 
현재 패턴 레벨, 증가량
현재 분기 성공확률
----------------------------------------------------------------
[우리팀 버프 디버프 항목]
경기장 : 스테미너 +30
포메이션 상성 : 수비 +1
전술 전반전 : 슈팅 +2, 스테미너 -20
전술 후반전 : 슈팅 +2, 스테미너 -20
작전카드 : 뒤끝장렬 모든 스텟 +3
... (최대4개)
패시브버프 : 마에스트로 미드필더 패스 +10
... (가변적임)
---------------------------------------------------------------
[공격1 : CB]
1. 결정력 : 87 > 100
2. 슈팅 : 87 > 100
3. 헤더 : 87 > 100
4. 속력 : 87 > 100
5. 드리블 : 87 > 100
6. 패스 : 87 > 100
7. 크로스 : 87 > 100
8. 점프 : 87 > 100
9. 수비 : 87 > 100
10. GK : 87 > 100
11. 스테미나 : 87 > 100
장비버프 1 : 크로스 +3
장비버프 2 : 크로스 +3
옐로카드 : 5 (현재 디버프 값, 없으면 0)
레드카드 : 15 (현재 디버프 값, 없으면 0)
부상 : 적용중 -5%
피로도 : 미적용 -20%
스태미너 디버프 : 20 (스태미너 상태에 따른 디버프값)
------------------------------------------

    */
    public int highlightIndex;
    public int timeMinute;
    public int chainID;
    public int branchIndex;
    public bool isAway;
    public FormationType formationType;
    public FormationType opponentFormationType;
    // STAT
    public List<int> attackerStat;
    public List<int> attackerStatValue;
    public List<int> subAttackerStat;
    public List<int> subAttackerStatValue;
    public List<int> defenderStat;
    public List<int> defenderStatValue;
    public List<int> subDefenderStat;
    public List<int> subDefenderStatValue;
    public bool demeritOff1;
    public bool demeritCorner;
    public bool demeritFreeKick;
    public int SetPlayDemeritStatValue;
    public int attackerCalculateStatValue;
    public int defenderCalculateStatValue;
    public int statDiff;
    public int patternLevel;
    public float patternLevelBonus;
    public float successRate;
    public float adJustedSuccessRate;

    // Buff / Debuff
    //public List<int> 
    public List<int> attActionCardIds;
    public List<int> attPassiveBuffIds;
    public List<int> defActionCardIds;
    public List<int> defPassiveBuffIds;
    public TacticBonus attTacticBonus;
    public TacticBonus defTacticBonus;
    public int attFormationCombatStatIndex;
    public int attFormationCombatStatValue;
    public int defFormationCombatStatIndex;
    public int defFormationCombatStatValue;
    public int stadiumId;

    public List<BranchPlayerCalculateData> attackerCalculateData;
    public List<BranchPlayerCalculateData> defenderCalculateData;

    public string GetDebugString()
    {
        string result = "";

        // [패턴 기본 정보]
        result += $"[패턴 기본 정보]\n";
        result += $"{highlightIndex}번째 하이라이트 ({UIManager.Instance.GetMinute}분)\n";
        result += $"{(isAway ? "원정팀" : "홈팀")} 공격\n";
        result += $"체인ID: {chainID}\n";
        result += $"분기 인덱스: {branchIndex+1}\n";
        result += $"홈팀 포메이션: {formationType}\n";
        result += $"원정팀 포메이션: {opponentFormationType}\n";

        // 스탯 정보
        if (attackerStat != null && attackerStat.Count >= 1)
        {
            result += $"공격수 (";
            for (int i = 0; i < attackerStat.Count-1; i++)
            {
                if(attackerStat[i] !=0)
                    result += $"{GetStatIndexString(attackerStat[i])} ({attackerStatValue[i]}) > ";
            }
            result += $"{GetStatIndexString(attackerStat[attackerStat.Count-1])} ({attackerStatValue[attackerStat.Count-1]}) )\n";
            if((demeritCorner || demeritFreeKick) && demeritOff1)
            {
                if(demeritCorner)
                    result += $"코너킥 디버프 : {GetStatIndexString(7)} (-2)\n";
                if(demeritFreeKick)
                    result += $"프리킥 디버프 : {GetStatIndexString(1)} (-2) {GetStatIndexString(2)} (-2)\n";
            }
        }
        
        if (subAttackerStat != null && subAttackerStat.Count >= 1)
        {
            result += $"서브공격수 (";
            for (int i = 0; i < subAttackerStat.Count-1; i++)
            {
                if(subAttackerStat[i] !=0)
                    result += $"{GetStatIndexString(subAttackerStat[i])} ({subAttackerStatValue[i]}) > ";
            }
            result += $"{GetStatIndexString(subAttackerStat[subAttackerStat.Count-1])} ({subAttackerStatValue[subAttackerStat.Count-1]}) )\n";
            if((demeritCorner || demeritFreeKick) && !demeritOff1)
            {
                if(demeritCorner)
                    result += $"코너킥 디버프 : {GetStatIndexString(7)} (-2)\n";
                if(demeritFreeKick)
                    result += $"프리킥 디버프 : {GetStatIndexString(1)} (-2) {GetStatIndexString(2)} (-2)\n";
            }
        }
        
        if (defenderStat != null && defenderStat.Count >= 2)
        {
            result += $"GK (";
            for (int i = 0; i < defenderStat.Count-1; i++)
            {
                if(defenderStat[i] !=0)
                    result += $"{GetStatIndexString(defenderStat[i])} ({defenderStatValue[i]}) > ";
            }
            result += $"{GetStatIndexString(defenderStat[defenderStat.Count-1])} ({defenderStatValue[defenderStat.Count-1]}) )\n";
        }
        
        if (subDefenderStat != null && subDefenderStat.Count >= 2)
        {
            result += $"서브수비 (";
            for (int i = 0; i < subDefenderStat.Count-1; i++)
            {
                if(subDefenderStat[i] !=0)
                    result += $"{GetStatIndexString(subDefenderStat[i])} ({subDefenderStatValue[i]}) > ";
            }
            result += $"{GetStatIndexString(subDefenderStat[subDefenderStat.Count-1])} ({subDefenderStatValue[subDefenderStat.Count-1]}) )\n";
        }
        
        result += $"공격자 스탯: {attackerCalculateStatValue}\n";
        result += $"수비자 스탯: {defenderCalculateStatValue}\n";
        result += $"스탯 차이: {statDiff}\n";
        result += $"현재 패턴 레벨 증가량: {patternLevelBonus}\n";
        result += $"현재 분기 성공확률: {successRate.ToString("0.##")}%\n";
        result += $"조정 성공확률: {adJustedSuccessRate.ToString("0.##")}%\n";
        result += "----------------------------------------------------------------\n";
        
        // [우리팀 버프 디버프 항목]
        result += $"[공격팀 버프 디버프 항목]\n";
        
        // if (stadiumBonusStatIndex > 0)
        //     result += $"경기장: {GetStatIndexString(stadiumBonusStatIndex)} {(stadiumBonusStatValue > 0 ? "+" : "")}{stadiumBonusStatValue}\n";
        
        if (attFormationCombatStatIndex > 0)
                result += $"포메이션 상성: {GetStatIndexString(attFormationCombatStatIndex)} {(attFormationCombatStatValue > 0 ? "+" : "")}{attFormationCombatStatValue}\n";
        
        // TODO : 전술 전후반전 수정
        if (attTacticBonus != null)
        {
            var tactic = BranchTacticBonusData.Get(attTacticBonus.FirstHalfAggressiveType);
            var tactic2 = BranchTacticBonusData.Get(attTacticBonus.FirstHalfDefensiveType);
            result += $"전술 전반전 : 슈팅 {tactic.SHOOTING + tactic2.SHOOTING} 패스 {tactic.PASS + tactic2.PASS} 수비 {tactic.DEFFENSE + tactic2.DEFFENSE} 골키퍼 {tactic.GK + tactic2.GK} 스테미너 {-(tactic.STAMINA + tactic2.STAMINA)}\n";
            var tactic3 = BranchTacticBonusData.Get(attTacticBonus.SecondHalfAggressiveType);
            var tactic4 = BranchTacticBonusData.Get(attTacticBonus.SecondHalfDefensiveType);
            result += $"전술 후반전 : 슈팅 {tactic3.SHOOTING + tactic4.SHOOTING} 패스 {tactic3.PASS + tactic4.PASS} 수비 {tactic3.DEFFENSE + tactic4.DEFFENSE} 골키퍼 {tactic3.GK + tactic4.GK} 스테미너 {-(tactic3.STAMINA + tactic4.STAMINA)}\n";
        }
        
        if (attActionCardIds != null && attActionCardIds.Count > 0)
        {
            for (int i = 0; i < attActionCardIds.Count; i++)
            {
                result += $"작전카드 : {dcJsonTable.getLocalData("Strategy_Lang", $"STRATEGY_NAME_{attActionCardIds[i]}")} {GetStatIndexString(attActionCardIds[i])}\n";
            }
        }
        
        if (attPassiveBuffIds != null && attPassiveBuffIds.Count > 0)
        {
            result += "패시브버프:\n";
            for (int i = 0; i < attPassiveBuffIds.Count; i++)
            {
                var item = SkillPassiveData.Get(attPassiveBuffIds[i]);
                if(item != null)
                {
                    result += $"  버프ID: {item.SkillLocalizeName} {item.GetServerPosName(item.BUFF_TARGET1)} {GetStatIndexString(item.BUFF_STAT1)} {(item.STAT1_INCREASE > 0 ? "+" : "")} {item.STAT1_INCREASE}\n";
                }
                
            }
        }
        result += "----------------------------------------------------------------\n";
        result += $"[수비팀 버프 디버프 항목]\n";

        if (defFormationCombatStatIndex > 0)
            result += $"포메이션 상성: {GetStatIndexString(defFormationCombatStatIndex)} {(defFormationCombatStatValue > 0 ? "+" : "")}{defFormationCombatStatValue}\n";
        if (defTacticBonus != null)
        {
            var tactic = BranchTacticBonusData.Get(defTacticBonus.FirstHalfAggressiveType);
            var tactic2 = BranchTacticBonusData.Get(defTacticBonus.FirstHalfDefensiveType);
            result += $"전술 전반전 : 슈팅 {tactic.SHOOTING + tactic2.SHOOTING} 패스 {tactic.PASS + tactic2.PASS} 수비 {tactic.DEFFENSE + tactic2.DEFFENSE} 골키퍼 {tactic.GK + tactic2.GK} 스테미너 {-(tactic.STAMINA + tactic2.STAMINA)}\n";
            var tactic3 = BranchTacticBonusData.Get(defTacticBonus.SecondHalfAggressiveType);
            var tactic4 = BranchTacticBonusData.Get(defTacticBonus.SecondHalfDefensiveType);
            result += $"전술 후반전 : 슈팅 {tactic3.SHOOTING + tactic4.SHOOTING} 패스 {tactic3.PASS + tactic4.PASS} 수비 {tactic3.DEFFENSE + tactic4.DEFFENSE} 골키퍼 {tactic3.GK + tactic4.GK} 스테미너 {-(tactic3.STAMINA + tactic4.STAMINA)}\n";
        }

        if (defActionCardIds != null && defActionCardIds.Count > 0)
        {
            for (int i = 0; i < defActionCardIds.Count; i++)
            {
                result += $"작전카드 : {dcJsonTable.getLocalData("Strategy_Lang", $"STRATEGY_NAME_{defActionCardIds[i]}")}\n";
            }
        }

        if (defPassiveBuffIds != null && defPassiveBuffIds.Count > 0)
        {
            result += "패시브버프:\n";
            for (int i = 0; i < defPassiveBuffIds.Count; i++)
            {
                var item = SkillPassiveData.Get(defPassiveBuffIds[i]);
                if(item != null)
                {
                    result += $"  버프ID: {item.SkillLocalizeName} {item.GetServerPosName(item.BUFF_TARGET1)} {GetStatIndexString(item.BUFF_STAT1)} {(item.STAT1_INCREASE > 0 ? "+" : "")} {item.STAT1_INCREASE}\n";
                }
            }
        }
        result += "----------------------------------------------------------------\n";


        
        // 공격자/수비자 상세 정보
        if (attackerCalculateData != null && attackerCalculateData.Count > 0)
        {
            for (int i = 0; i < attackerCalculateData.Count; i++)
            {
                var data = attackerCalculateData[i];
                result += $"[공격{i+1}: {data.position}]\n";
                result += $"플레이어: {data.playerName}\n";
                
                if (data.defaultStatValues != null && data.buffStatValues != null)
                {
                    for (int j = 0; j < data.defaultStatValues.Count ; j++)
                    {
                        result += $"{j+1}. {GetStatIndexString(j+1)}: {data.noUpgradeStatValues[j]} > {data.defaultStatValues[j]} > {data.defaultStatValues[j] + data.buffStatValues[j]}\n";
                    }
                }
                
                if (data.equipmentIds != null && data.equipmentIds.Count > 0)
                {
                    for (int j = 0; j < data.equipmentIds.Count; j++)
                    {
                        var item = EquipmentData.Get(data.equipmentIds[j]);
                        if(item != null)
                        {
                            result += $"장비버프 {j+1}: {GetStatIndexString(item.STAT_OPTION)} +{item.BUFF_PARAM}\n";
                        }
                    }
                }
                
                result += $"옐로카드: {(data.isHasYellowCard ? "적용중" : "0")}\n";
                result += $"레드카드: {(data.isHasRedCard ? "적용중" : "0")}\n";
                result += $"부상: {(data.isHasInjury ? "적용중 -20%" : "없음")}\n";
                result += $"피로도: {(data.isHasFatigue ? "적용중 -10%" : "없음")}\n";
                
                result += $"스태미너 디버프: {data.staminaPenalty}\n";
                result += $"스태미너: {data.stamina}\n";
                result += "------------------------------------------\n";
            }
        }
        
        if (defenderCalculateData != null && defenderCalculateData.Count > 0)
        {
            for (int i = 0; i < defenderCalculateData.Count; i++)
            {
                var data = defenderCalculateData[i];
                result += $"[수비{i+1}: {data.position}]\n";
                result += $"플레이어: {data.playerName}\n";
                
                if (data.defaultStatValues != null && data.buffStatValues != null)
                {
                    for (int j = 0; j < data.defaultStatValues.Count && j < data.buffStatValues.Count; j++)
                    {
                        result += $"{j+1}. {GetStatIndexString(j+1)}: {data.noUpgradeStatValues[j]} > {data.defaultStatValues[j]} > {data.defaultStatValues[j] + data.buffStatValues[j]}\n";
                    }
                }
                
                if (data.equipmentIds != null && data.equipmentIds.Count > 0)
                {
                    for (int j = 0; j < data.equipmentIds.Count; j++)
                    {
                        var item = EquipmentData.Get(data.equipmentIds[j]);
                        if(item != null)
                        {
                            result += $"장비버프 {j+1}: {GetStatIndexString(item.STAT_OPTION)} +{item.BUFF_PARAM}\n";
                        }
                    }
                }
                
                result += $"옐로카드: {(data.isHasYellowCard ? "적용중" : "0")}\n";
                result += $"레드카드: {(data.isHasRedCard ? "적용중" : "0")}\n";
                result += $"부상: {(data.isHasInjury ? "적용중 -20%" : "없음")}\n";
                result += $"피로도: {(data.isHasFatigue ? "적용중 -10%" : "없음")}\n";
                
                result += $"스태미너 디버프: {data.staminaPenalty}\n";
                result += $"스태미너: {data.stamina}\n";
                result += "------------------------------------------\n";
            }
        }
        
        return result;
    }

    public string GetStatIndexString(int statIndex)
    {
        return dcJsonTable.getLocalData("Team_Lang", $"STAT_{statIndex.ToString("D3")}");
    }

/// <summary>
/// 
/// </summary>
/// <param name="position"></param>
/// <param name="cardType">0 : None, 1 : Yellow, 2 : Red</param>
/// <param name="statIndex"></param>
/// <returns></returns>
    private int GetDebuffByCard(PlayerPositionsInServer position, int cardType, int statIndex)
    {
        if (position.IsAttacker())
        {
            if (statIndex != 1) return 0;

            if (cardType == 1) return -5;
            else if (cardType == 2) return -15;
        }
        else if (position.IsMidfielder())
        {
            if (statIndex != 6) return 0;
            if (cardType == 1) return -5;
            else if (cardType == 2) return -15;
        }
        else if (position.IsDefender())
        {
            if (statIndex != 9) return 0;
            if (cardType == 1) return -5;
            else if (cardType == 2) return -15;
        }

        return 0;
    }
}

public struct BranchPlayerCalculateData
{
    public PlayerPositionInBranch position;
    public string playerName;
    public List<int> noUpgradeStatValues;
    public List<int> defaultStatValues;
    public List<int> buffStatValues;

    public List<int> equipmentIds;
    public bool isHasYellowCard;
    public bool isHasRedCard;
    public bool isHasInjury;
    public bool isHasFatigue;
    public int staminaPenalty;
    public int stamina;
}
#endif
#endregion

[Serializable]
public class FormationPatternData
{
    public int patternId;
    public List<int> targetPlayerIds;
    public int successPoint;
    public int minute;
}

[Serializable]
public class MatchResult
{
    public Dictionary<MatchResultDataType, int> HomeMatchResultData = new Dictionary<MatchResultDataType, int>();
    public Dictionary<MatchResultDataType, int> AwayMatchResultData = new Dictionary<MatchResultDataType, int>();

    public List<FormationPatternData> formationPatternDatas = new List<FormationPatternData>();

    public Dictionary<int, int> subPlayerStaminaList = new Dictionary<int, int>();

    public float HomePossessionRate;
    private int homeScore;
    private int awayScore;

    public List<ChainResultTimeline> chainResultTimelines = new List<ChainResultTimeline>();

    public List<int> patternSuccessPlayerList = new List<int>();

    public MatchResult()
    {
        Init();
    }

    public void Init()
    {
        HomeMatchResultData.Clear();
        AwayMatchResultData.Clear();

        foreach (MatchResultDataType type in System.Enum.GetValues(typeof(MatchResultDataType)))
        {
            HomeMatchResultData.Add(type, 0);
            AwayMatchResultData.Add(type, 0);
        }

        chainResultTimelines.Clear();
        patternSuccessPlayerList.Clear();
        formationPatternDatas.Clear();

        homeScore = 0;
        awayScore = 0;
    }

    public void AddMatchResultData(bool isHome, MatchResultDataType type)
    {
        if (isHome)
        {
            HomeMatchResultData[type]++;
        }
        else
        {
            AwayMatchResultData[type]++;
        }
    }

    public void AddMatchResultData(bool isHome, MatchResultDataType type, int value)
    {
        if (isHome)
        {
            HomeMatchResultData[type] += value;
        }
        else
        {
            AwayMatchResultData[type] += value;
        }
    }

    public void SetMatchResultData(bool isHome, MatchResultDataType type, int value)
    {
        if (isHome)
        {
            HomeMatchResultData[type] = value;
        }
        else
        {
            AwayMatchResultData[type] = value;
        }
    }

    public static float GetPossetionRate(int totalBranchCount, int homeBranchCount, bool isAway = false)
    {
        if (totalBranchCount == 0)
            return 0;

        float homeRate = (float)homeBranchCount / totalBranchCount;
        homeRate *= 100f;

        return isAway ? 1-homeRate : homeRate;
    }

    public int GetMatchResultData(bool isHome, MatchResultDataType type)
    {
        return isHome ? HomeMatchResultData[type] : AwayMatchResultData[type];
    }

    public void InitSubPlayersStamina()
    { 
        subPlayerStaminaList.Clear();
    }


    public int SetHomeScore(int score) => homeScore = score;
    public int SetAwayScore(int score) => awayScore = score;
    public int GetHomeScore => homeScore;
    public int GetAwayScore => awayScore;
    public GameResult GetResult => homeScore > awayScore ? GameResult.Win : (homeScore == awayScore ? GameResult.Draw : GameResult.Lose);
}
