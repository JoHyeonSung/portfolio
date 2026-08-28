using BF.Data;
using BigFrames;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;


public static class PlayerActionExtension
{
    public static bool IsPass(this CB2PlayerActionType type)
    {
        return type >= CB2PlayerActionType.____PASS____ && type <= CB2PlayerActionType.____PASS_END____;
    }

    public static bool IsTackle(this CB2PlayerActionType type)
    {
        return (type >= CB2PlayerActionType.____TACKLE____
            && type <= CB2PlayerActionType.sliding_takle_2_success)
            || type == CB2PlayerActionType.jumpHeader
            || type == CB2PlayerActionType.defender_chase_3
            || type == CB2PlayerActionType.defender_chase_5;
    }

    public static bool IsSave(this CB2PlayerActionType type)
    {
        return type >= CB2PlayerActionType.____GOALKEEPER____ && type <= CB2PlayerActionType.gk_stand_R;
    }
}


public enum BranchSuccessType
{
    [InspectorName("기본")]
    Normal = 0,
    [InspectorName("골라인아웃")]
    LineOut = 1,
    [InspectorName("파울")]
    Foul = 2,
}

public enum BranchFailedType
{
    [InspectorName("패스를 중간에 차단함")]
    PassIntercept,
    [InspectorName("태클에 의해 공을 뺏김")]
    GetTackle,
    [InspectorName("골키퍼가 공을 쳐냄")]
    Punching,
}

[Serializable]
public class PlayerAction
{
#if UNITY_EDITOR
    [SearchableEnum]
#endif
    public CB2PlayerActionType action;
    public Transform target;
    public float duration;
    public Transform passTarget;
    public float passDuration = 1;
    [ReadOnly]
    public float totalDuration = 1;
    public PlayerAction()
    {
        passDuration = 1;
    }

    public PlayerAction DeepCopy()
    {
        return new PlayerAction
        {
            action = this.action,
            target = this.target, // Assuming target and passTarget can be shared references
            duration = this.duration,
            passTarget = this.passTarget,
            passDuration = this.passDuration,
            totalDuration = this.totalDuration
        };
    }

    public static PlayerAction happyAction;
    public static PlayerAction sadAction;
    public static PlayerAction keeperSadAction;
    public static PlayerAction keeperHappyAction;

    public static PlayerAction GetHappyAction()
    {
        if (happyAction == null)
        {
            happyAction = new PlayerAction();
            happyAction.action = CB2PlayerActionType.afterShot_happy;
            happyAction.duration = 2f;
        }
        return happyAction;
    }

    public static PlayerAction GetSadAction()
    {
        if (sadAction == null)
        {
            sadAction = new PlayerAction();
            sadAction.action = CB2PlayerActionType.afterShot_sad;
            sadAction.duration = 2f;
        }
        return sadAction;
    }

    public static PlayerAction GetKeeperSadAction()
    {
        int rand = UnityEngine.Random.Range(0, 1);
        CB2PlayerActionType actionType = CB2PlayerActionType.gk_stand_L;
        if (rand == 0)
        {
            actionType = CB2PlayerActionType.afterShot_sad_02;
        }
        else
        {
            actionType = CB2PlayerActionType.angry;
        }
        if (keeperSadAction == null)
        {
            keeperSadAction = new PlayerAction();
            keeperSadAction.action = CB2PlayerActionType.gk_stand_L;
            keeperSadAction.duration = 2f;
        }
        keeperSadAction.action = actionType;
        return keeperSadAction;
    }

    public static PlayerAction GetKeeperHappyAction()
    {
        if (happyAction == null)
        {
            happyAction = new PlayerAction();
            happyAction.action = CB2PlayerActionType.afterShot_happy_04;
            happyAction.duration = 2f;
        }
        return happyAction;
    }
}

public class BranchBehaviour : MonoBehaviour
{
    public string branchName = "";
    public string BranchAwayName = "";
    public float UIFloatingTime = 1.5f;
    public float UIResultFloatingTime = 5.0f;
    public float UIResultFailedTime = -1f;

    public float BranchCameraPadding = 5.0f;
    public float BranchCameraShootPadding = 0f;

    public BranchSuccessType SuccessType = BranchSuccessType.Normal;

    [Space]

    public Player targetPlayer;

    public Player conditionTargetPlayer;
    public Player conditionSubTargetPlayer;
    public Player conditionDeffensePlayer;
    public Player conditionSubDeffensePlayer;

    //public List<PlayerAction> targetPlayerSuccessActions;
    //public List<PlayerAction> deffensePlayerSuccessActions;
    //public List<PlayerAction> targetPlayerFailedActions;
    //public List<PlayerAction> deffensePlayerFailedActions;

    public Transform homeObject;
    public Transform awayObject;
    public Transform Transforms;

    public Transform ballDefaultPosition;

    private bool temp = false;

    public float SuccessWeight = 1f;

    private List<Player> homePlayers = new List<Player>();

    public List<Player> HomePlayers
    {
        get
        {
            if (homePlayers == null || homePlayers.Count == 0)
            {
                homePlayers = homeObject.GetComponentsInChildren<Player>().ToList();
            }
            return homePlayers;
        }
    }

    private List<Player> awayPlayers = new List<Player>();

    public List<Player> AwayPlayers
    {
        get
        {
            if (awayPlayers == null || awayPlayers.Count == 0)
            {
                awayPlayers = awayObject.GetComponentsInChildren<Player>().ToList();
            }
            return awayPlayers;
        }
    }


    public bool CalculateCondition()
    {
        // 현재는 75퍼센트의 확률로 성공 처리
        // 테스트용으로 실패만 보여줌
        temp = UnityEngine.Random.Range(0, 1f) <= (0.5f * SuccessWeight);

        return temp;
    }

    public bool CalculateCondition(CHAINTYPE type, int chainIndex, bool isAway, int branchIndex, int branchesCount, bool isFirstHalf, Player off, Player def, int AttStatIndex1, int AttStatIndex2, int DefStatIndex1, int DefStatIndex2, out float successRate, out string debugString)
    {
        debugString = "";

        debugString += $"ChainIndex : {chainIndex} BranchIndex : {branchIndex + 1}\n";

        debugString += "Attacker : " + off.name + " Defender : " + def.name + "\n";

        float attStat1 = off.Stat(AttStatIndex1);
        float attStat2 = off.Stat(AttStatIndex2);
        float defStat1 = def.Stat(DefStatIndex1);
        float defStat2 = def.Stat(DefStatIndex2);

        var staminaPenaltyAtt = off.StaminaPenalty;
        var staminaPenaltyDef = def.StaminaPenalty;

        debugString += "Attacker Stat 1 : " + attStat1 + "\n";
        debugString += "Attacker Stat 2 : " + attStat2 + "\n";
        debugString += "Deffender Stat 1 : " + defStat1 + "\n";
        debugString += "Deffender Stat 2 : " + defStat2 + "\n";

        attStat1 += staminaPenaltyAtt;
        attStat2 += staminaPenaltyAtt;
        defStat1 += staminaPenaltyDef;
        defStat2 += staminaPenaltyDef;

        debugString += "Attacker Stamina Penalty : " + staminaPenaltyAtt + "\n";
        debugString += "Deffender Stamina Penalty : " + staminaPenaltyDef + "\n";

        // 포메이션 보너스 계산
        FormationBonus attackerFormationBonus = isAway ? FormationData.GetFormationBonus(TeamManager.Instance.OpponentFormation, TeamManager.Instance.UserFormation) : FormationData.GetFormationBonus(TeamManager.Instance.UserFormation, TeamManager.Instance.OpponentFormation);

        FormationBonus defenderFormationBonus = isAway ? FormationData.GetFormationBonus(TeamManager.Instance.UserFormation, TeamManager.Instance.OpponentFormation) : FormationData.GetFormationBonus(TeamManager.Instance.OpponentFormation, TeamManager.Instance.UserFormation);

        if (DefStatIndex1 == defenderFormationBonus.deffenderBuffStatIndex)
        {
            defStat1 += defenderFormationBonus.deffenderBuffStatValue;
        }
        else if (DefStatIndex2 == defenderFormationBonus.deffenderBuffStatIndex)
        {
            defStat2 += defenderFormationBonus.deffenderBuffStatValue;
        }
        if (AttStatIndex1 == attackerFormationBonus.attackerBuffStatIndex)
        {
            attStat1 += attackerFormationBonus.attackerBuffStatValue;
        }
        else if (AttStatIndex2 == attackerFormationBonus.attackerBuffStatIndex)
        {
            attStat2 += attackerFormationBonus.attackerBuffStatValue;
        }

        // 전술 보너스
        BranchTacticBonusData attackerBonus;
        BranchTacticBonusData deffenseBonus;

        var homeTactic = TeamManager.Instance.UserTeamTactic;
        var awayTactic = TeamManager.Instance.OpponentTeamTactic;

        if ((isFirstHalf && isAway) || (!isFirstHalf && !isAway))        // Away팀 공격일때
        {
            if (isFirstHalf)
            {
                attackerBonus = BranchTacticBonusData.Get(awayTactic.FirstHalfAggressiveType);
                deffenseBonus = BranchTacticBonusData.Get(homeTactic.FirstHalfDefensiveType);
            }
            else
            {
                attackerBonus = BranchTacticBonusData.Get(awayTactic.SecondHalfAggressiveType);
                deffenseBonus = BranchTacticBonusData.Get(homeTactic.SecondHalfDefensiveType);
            }
        }

        else                                                            // Home팀 공격일때
        {
            if (isFirstHalf)
            {
                attackerBonus = BranchTacticBonusData.Get(homeTactic.FirstHalfAggressiveType);
                deffenseBonus = BranchTacticBonusData.Get(awayTactic.FirstHalfDefensiveType);
            }
            else
            {
                attackerBonus = BranchTacticBonusData.Get(homeTactic.SecondHalfAggressiveType);
                deffenseBonus = BranchTacticBonusData.Get(awayTactic.SecondHalfDefensiveType);
            }
        }

        for (int i = 0; i < attackerBonus.TacticBonusIndexList.Count; i++)
        {
            if (attackerBonus.TacticBonusIndexList[i] == AttStatIndex1)
            {
                attStat1 += attackerBonus.TacticBonusList[i];
            }
            if (attackerBonus.TacticBonusIndexList[i] == AttStatIndex2)
            {
                attStat2 += attackerBonus.TacticBonusList[i];
            }
        }

        for (int i = 0; i < deffenseBonus.TacticBonusIndexList.Count; i++)
        {
            if (deffenseBonus.TacticBonusIndexList[i] == DefStatIndex1)
            {
                defStat1 += deffenseBonus.TacticBonusList[i];
            }
            if (deffenseBonus.TacticBonusIndexList[i] == DefStatIndex2)
            {
                defStat2 += deffenseBonus.TacticBonusList[i];
            }
        }


        float AttackerStat = AttStatIndex2 == 0 ? attStat1 : (attStat1 + attStat2) / 2;
        float DeffenseStat = DefStatIndex2 == 0 ? defStat1 : (defStat1 + defStat2) / 2;

        debugString += "Attacker Stat : " + AttackerStat + "\n";
        debugString += "Deffense Stat : " + DeffenseStat + "\n";

        float attackerSuccessRate = 0;
        int statDif = (int)(AttackerStat - DeffenseStat);
        statDif = (int)Mathf.Clamp(statDif, -40, 40);
        if (type == CHAINTYPE.CornerKick ||
            type == CHAINTYPE.FreeKick || type == CHAINTYPE.PenaltyKick)
        {
            switch (type)
            {
                case CHAINTYPE.CornerKick:
                    attackerSuccessRate = DecidePatternBranch1Data.list.Find(x => x.STAT_DIF == statDif).CORNER;
                    break;
                case CHAINTYPE.FreeKick:
                    attackerSuccessRate = DecidePatternBranch1Data.list.Find(x => x.STAT_DIF == statDif).FREE;
                    break;
                case CHAINTYPE.PenaltyKick:
                    attackerSuccessRate = DecidePatternBranch1Data.list.Find(x => x.STAT_DIF == statDif).PK;
                    break;
                default:
                    break;
            }
        }
        else
        {
#if UNITY_EDITOR
            Debug.Log($"AttackerSuccessRate : {statDif} {branchesCount} {branchIndex}");
#endif
            attackerSuccessRate = DecidePatternBranchData.GetPercentage(statDif, branchesCount, branchIndex);
        }

        bool result = UnityEngine.Random.Range(0f, 100f) <= attackerSuccessRate;

        successRate = attackerSuccessRate;
        debugString += $"SuccessRate : {successRate}\n";

        //Debug.Log(debugString);

        return result;
    }

    public bool CalculateCondition(
        int ChainID,
        int ChainIndex,
        bool isAway,
        bool isFirstHalf,
        int branchIndex,
        PlayerPositionInBranch targetPos,
        PlayerPositionInBranch subTargetPos,
        PlayerPositionInBranch defensePos,
        PlayerPositionInBranch subDefensePos,
        out float successRate,
        out string debugString,
#if UNITY_EDITOR
        out BranchCalculateData branchCalculateData,
#endif
        float successRateFactor = 1f,
        int shootingIndex = -1
        )
    {
        debugString = "";
        var Chain = ChainData.Get(ChainID);
        bool isShooting = Chain.CHAIN_NUM == branchIndex + 1;
        debugString += $"ChainID : {ChainID}, ChainIndex: {ChainIndex}, CHAIN_NUM: {Chain.CHAIN_NUM}, BranchIndex : {branchIndex + 1}\n";
        debugString += "IsShooting: " + isShooting + "\n";

        var infos = ChainData.GetSimulateInfos(ChainID, isShooting ? shootingIndex : branchIndex, isShooting);

        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.CornerKick || Chain.CHAIN_TYPE == (int)CHAINTYPE.FreeKick || Chain.CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick)
        {
            debugString += "SetPiece Chain\n";
            infos = SetPlayData.GetSimulateInfos(ChainID);
            bool isSubTarget = infos.attacker2Stat1 != 0;

            var setPlayData = SetPlayData.Get(ChainID);

            switch ((CHAINTYPE)Chain.CHAIN_TYPE)
            {
                case CHAINTYPE.CornerKick:
                    if (setPlayData.DIR_TYPE == 2)           // 오른쪽
                    {
                        if (isSubTarget)
                        {
                            if ((int)subTargetPos !=
                            (isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightCorner :
                            TeamManager.Instance.HomeSetPiecePlayerList.rightCorner))
                            {
                                PlayerPositionInBranch temp = subTargetPos;
                                subTargetPos = (PlayerPositionInBranch)(isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightCorner : TeamManager.Instance.HomeSetPiecePlayerList.rightCorner);
                                if (subTargetPos == targetPos)
                                {
                                    targetPos = temp;
                                }
                            }
                        }
                        else
                        {
                            if ((int)targetPos !=
                            (isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightCorner :
                            TeamManager.Instance.HomeSetPiecePlayerList.rightCorner))
                            {
                                PlayerPositionInBranch temp = targetPos;
                                targetPos = (PlayerPositionInBranch)(isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightCorner : TeamManager.Instance.HomeSetPiecePlayerList.rightCorner);
                                if (subTargetPos == targetPos)
                                {
                                    subTargetPos = temp;
                                }
                            }
                        }

                    }
                    else if (setPlayData.DIR_TYPE == 1)      // 왼쪽
                    {
                        if (isSubTarget)
                        {
                            if ((int)subTargetPos !=
                            (isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftCorner :
                            TeamManager.Instance.HomeSetPiecePlayerList.leftCorner))
                            {
                                PlayerPositionInBranch temp = subTargetPos;
                                subTargetPos = (PlayerPositionInBranch)(isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftCorner : TeamManager.Instance.HomeSetPiecePlayerList.leftCorner);
                                if (subTargetPos == targetPos)
                                {
                                    targetPos = temp;
                                }
                            }
                        }
                        else
                        {
                            if ((int)targetPos !=
                            (isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftCorner :
                            TeamManager.Instance.HomeSetPiecePlayerList.leftCorner))
                            {
                                PlayerPositionInBranch temp = targetPos;
                                targetPos = (PlayerPositionInBranch)(isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftCorner : TeamManager.Instance.HomeSetPiecePlayerList.leftCorner);
                                if (subTargetPos == targetPos)
                                {
                                    subTargetPos = temp;
                                }
                            }
                        }
                    }
                    break;
                case CHAINTYPE.FreeKick:
                    if (setPlayData.DIR_TYPE == 2)       // 오른쪽
                    {
                        if (isSubTarget)
                        {
                            if ((int)subTargetPos !=
                            (isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightFreeKick :
                            TeamManager.Instance.HomeSetPiecePlayerList.rightFreeKick))
                            {
                                PlayerPositionInBranch temp = subTargetPos;
                                subTargetPos = (PlayerPositionInBranch)(isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightFreeKick : TeamManager.Instance.HomeSetPiecePlayerList.rightFreeKick);
                                if (subTargetPos == targetPos)
                                {
                                    targetPos = temp;
                                }
                            }
                        }
                        else
                        {
                            if ((int)targetPos !=
                            (isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightFreeKick :
                            TeamManager.Instance.HomeSetPiecePlayerList.rightFreeKick))
                            {
                                PlayerPositionInBranch temp = targetPos;
                                targetPos = (PlayerPositionInBranch)(isAway ? TeamManager.Instance.AwaySetPiecePlayerList.rightFreeKick : TeamManager.Instance.HomeSetPiecePlayerList.rightFreeKick);
                                if (subTargetPos == targetPos)
                                {
                                    subTargetPos = temp;
                                }
                            }
                        }
                    }
                    else if (setPlayData.DIR_TYPE == 1)  // 왼쪽
                    {
                        if (isSubTarget)
                        {
                            if ((int)subTargetPos !=
                            (isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftFreeKick :
                               TeamManager.Instance.HomeSetPiecePlayerList.leftFreeKick))
                            {
                                PlayerPositionInBranch temp = subTargetPos;
                                subTargetPos = (PlayerPositionInBranch)(isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftFreeKick : TeamManager.Instance.HomeSetPiecePlayerList.leftFreeKick);
                                if (subTargetPos == targetPos)
                                {
                                    targetPos = temp;
                                }
                            }
                        }
                        else
                        {
                            if ((int)targetPos !=
                            (isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftFreeKick :
                            TeamManager.Instance.HomeSetPiecePlayerList.leftFreeKick))
                            {
                                PlayerPositionInBranch temp = targetPos;
                                targetPos = (PlayerPositionInBranch)(isAway ? TeamManager.Instance.AwaySetPiecePlayerList.leftFreeKick : TeamManager.Instance.HomeSetPiecePlayerList.leftFreeKick);
                                if (subTargetPos == targetPos)
                                {
                                    subTargetPos = temp;
                                }
                            }
                        }
                    }
                    break;
                case CHAINTYPE.PenaltyKick:
                    if ((int)targetPos !=
                            (isAway ? TeamManager.Instance.AwaySetPiecePlayerList.penalty[0] :
                            TeamManager.Instance.HomeSetPiecePlayerList.penalty[0]))
                    {
                        PlayerPositionInBranch temp = targetPos;
                        targetPos = (PlayerPositionInBranch)(isAway ? TeamManager.Instance.AwaySetPiecePlayerList.penalty[0] : TeamManager.Instance.HomeSetPiecePlayerList.penalty[0]);
                        if (subTargetPos == targetPos)
                        {
                            subTargetPos = temp;
                        }
                    }
                    break;
                default:
                    break;
            }

            debugString += $"TargetPos: {targetPos}, SubTargetPos: {subTargetPos}\n";
            debugString += $"DefensePos: {defensePos}, SubDefensePos: {subDefensePos}\n";
        }


        var off1 = isAway ? TeamManager.Instance.GetPlayer(targetPos, false) : TeamManager.Instance.GetPlayer(targetPos, true);
        var off2 = isAway ? TeamManager.Instance.GetPlayer(subTargetPos, false) : TeamManager.Instance.GetPlayer(subTargetPos, true);
        var def1 = isAway ? TeamManager.Instance.GetPlayer(defensePos, true) : TeamManager.Instance.GetPlayer(defensePos, false);
        var def2 = isAway ? TeamManager.Instance.GetPlayer(subDefensePos, true) : TeamManager.Instance.GetPlayer(subDefensePos, false);

        var dataOff1PlayerId = !isAway ? ChainSimulator.Instance.homeMains[(int)targetPos - 1] : ChainSimulator.Instance.awayMains[(int)targetPos - 1];
        var dataOff2PlayerId = subTargetPos == PlayerPositionInBranch.None ? 0 : (!isAway ? ChainSimulator.Instance.homeMains[(int)subTargetPos - 1] : ChainSimulator.Instance.awayMains[(int)subTargetPos - 1]);
        var dataDef1PlayerId = !isAway ? ChainSimulator.Instance.awayMains[(int)defensePos - 1] : ChainSimulator.Instance.homeMains[(int)defensePos - 1];
        var dataDef2PlayerId = subDefensePos == PlayerPositionInBranch.None ? 0 : (!isAway ? ChainSimulator.Instance.awayMains[(int)subDefensePos - 1] : ChainSimulator.Instance.homeMains[(int)subDefensePos - 1]);

        var dataOff1 = !isAway ? (dataOff1PlayerId != 0 ? PlayerList.Get(dataOff1PlayerId) : null) : (dataOff1PlayerId != 0 ? GameInfo.Instance.OppInfo.Get(dataOff1PlayerId) : null);
        var dataOff2 = !isAway ? (dataOff2PlayerId != 0 ? PlayerList.Get(dataOff2PlayerId) : null) : (dataOff2PlayerId != 0 ? GameInfo.Instance.OppInfo.Get(dataOff2PlayerId) : null);
        var dataDef1 = !isAway ? (dataDef1PlayerId != 0 ? GameInfo.Instance.OppInfo.Get(dataDef1PlayerId) : null) : (dataDef1PlayerId != 0 ? PlayerList.Get(dataDef1PlayerId) : null);
        var dataDef2 = !isAway ? (dataDef2PlayerId != 0 ? GameInfo.Instance.OppInfo.Get(dataDef2PlayerId) : null) : (dataDef2PlayerId != 0 ? PlayerList.Get(dataDef2PlayerId) : null);

        float att1Stat1 = 0;
        float att1Stat2 = 0;
        float att2Stat1 = 0;
        float att2Stat2 = 0;
        float def1Stat1 = 0;
        float def1Stat2 = 0;
        float def2Stat1 = 0;
        float def2Stat2 = 0;

        int staminaPenaltyAtt1 = 0;
        int staminaPenaltyAtt2 = 0;
        int staminaPenaltyDef1 = 0;
        int staminaPenaltyDef2 = 0;

        // Formation bonus 계산
        FormationBonus attackerFormationBonus = isAway
            ? FormationData.GetFormationBonus(TeamManager.Instance.OpponentFormation, TeamManager.Instance.UserFormation)
            : FormationData.GetFormationBonus(TeamManager.Instance.UserFormation, TeamManager.Instance.OpponentFormation);
        FormationBonus defenderFormationBonus = isAway
            ? FormationData.GetFormationBonus(TeamManager.Instance.UserFormation, TeamManager.Instance.OpponentFormation)
            : FormationData.GetFormationBonus(TeamManager.Instance.OpponentFormation, TeamManager.Instance.UserFormation);

        // 전술 보너스 결정
        BranchTacticBonusData attackerBonus;
        BranchTacticBonusData deffenseBonus;
        var homeTactic = TeamManager.Instance.UserTeamTactic;
        var awayTactic = TeamManager.Instance.OpponentTeamTactic;
        if (isAway) // Away팀 공격
        {
            if (isFirstHalf)
            {
                attackerBonus = BranchTacticBonusData.Get(awayTactic.FirstHalfAggressiveType);
                deffenseBonus = BranchTacticBonusData.Get(homeTactic.FirstHalfDefensiveType);
            }
            else
            {
                attackerBonus = BranchTacticBonusData.Get(awayTactic.SecondHalfAggressiveType);
                deffenseBonus = BranchTacticBonusData.Get(homeTactic.SecondHalfDefensiveType);
            }
        }
        else // Home팀 공격
        {
            if (isFirstHalf)
            {
                attackerBonus = BranchTacticBonusData.Get(homeTactic.FirstHalfAggressiveType);
                deffenseBonus = BranchTacticBonusData.Get(awayTactic.FirstHalfDefensiveType);
            }
            else
            {
                attackerBonus = BranchTacticBonusData.Get(homeTactic.SecondHalfAggressiveType);
                deffenseBonus = BranchTacticBonusData.Get(awayTactic.SecondHalfDefensiveType);
            }
        }

        // 공격자1 스탯 계산 (off1)
        if (off1 != null)
        {
            att1Stat1 = off1.Stat(infos.attacker1Stat1);
            att1Stat2 = off1.Stat(infos.attacker1Stat2);
            staminaPenaltyAtt1 = off1.StaminaPenalty;
            debugString += $"Off1 Base Stat1: {att1Stat1}, Stat2: {att1Stat2}, StaminaPenalty: {staminaPenaltyAtt1}\n";

            att1Stat1 += staminaPenaltyAtt1;
            if (infos.attacker1Stat2 != 0)
                att1Stat2 += staminaPenaltyAtt1;
            debugString += $"Off1 After Stamina Stat1: {att1Stat1}, Stat2: {att1Stat2}\n";

            if (infos.attacker1Stat1 == attackerFormationBonus.attackerBuffStatIndex)
            {
                att1Stat1 += attackerFormationBonus.attackerBuffStatValue;
                debugString += $"Off1 Applied Formation Bonus on Stat1: {attackerFormationBonus.attackerBuffStatValue}\n";
            }
            if (infos.attacker1Stat2 == attackerFormationBonus.attackerBuffStatIndex)
            {
                att1Stat2 += attackerFormationBonus.attackerBuffStatValue;
                debugString += $"Off1 Applied Formation Bonus on Stat2: {attackerFormationBonus.attackerBuffStatValue}\n";
            }
            if (attackerBonus.TacticBonusPair.ContainsKey(infos.attacker1Stat1))
            {
                att1Stat1 += attackerBonus.TacticBonusPair[infos.attacker1Stat1];
                debugString += $"Off1 Applied Tactic Bonus on Stat1: {attackerBonus.TacticBonusPair[infos.attacker1Stat1]}\n";
            }
            if (attackerBonus.TacticBonusPair.ContainsKey(infos.attacker1Stat2))
            {
                att1Stat2 += attackerBonus.TacticBonusPair[infos.attacker1Stat2];
                debugString += $"Off1 Applied Tactic Bonus on Stat2: {attackerBonus.TacticBonusPair[infos.attacker1Stat2]}\n";
            }

            att1Stat1 += GetDebuffByCard(off1, infos.attacker1Stat1);
            att1Stat2 += GetDebuffByCard(off1, infos.attacker1Stat2);
        }

        // 공격자2 스탯 계산 (off2)
        if (off2 != null)
        {
            att2Stat1 = off2.Stat(infos.attacker2Stat1);
            att2Stat2 = off2.Stat(infos.attacker2Stat2);
            staminaPenaltyAtt2 = off2.StaminaPenalty;
            debugString += $"Off2 Base Stat1: {att2Stat1}, Stat2: {att2Stat2}, StaminaPenalty: {staminaPenaltyAtt2}\n";

            if (infos.attacker2Stat1 != 0)
                att2Stat1 += staminaPenaltyAtt2;
            if (infos.attacker2Stat2 != 0)
                att2Stat2 += staminaPenaltyAtt2;
            debugString += $"Off2 After Stamina Stat1: {att2Stat1}, Stat2: {att2Stat2}\n";

            if (infos.attacker2Stat1 == attackerFormationBonus.attackerBuffStatIndex)
            {
                att2Stat1 += attackerFormationBonus.attackerBuffStatValue;
                debugString += $"Off2 Applied Formation Bonus on Stat1: {attackerFormationBonus.attackerBuffStatValue}\n";
            }
            if (infos.attacker2Stat2 == attackerFormationBonus.attackerBuffStatIndex)
            {
                att2Stat2 += attackerFormationBonus.attackerBuffStatValue;
                debugString += $"Off2 Applied Formation Bonus on Stat2: {attackerFormationBonus.attackerBuffStatValue}\n";
            }
            if (attackerBonus.TacticBonusPair.ContainsKey(infos.attacker2Stat1))
            {
                att2Stat1 += attackerBonus.TacticBonusPair[infos.attacker2Stat1];
                debugString += $"Off2 Applied Tactic Bonus on Stat1: {attackerBonus.TacticBonusPair[infos.attacker2Stat1]}\n";
            }
            if (attackerBonus.TacticBonusPair.ContainsKey(infos.attacker2Stat2))
            {
                att2Stat2 += attackerBonus.TacticBonusPair[infos.attacker2Stat2];
                debugString += $"Off2 Applied Tactic Bonus on Stat2: {attackerBonus.TacticBonusPair[infos.attacker2Stat2]}\n";
            }

            att2Stat1 += GetDebuffByCard(off2, infos.attacker2Stat1);
            att2Stat2 += GetDebuffByCard(off2, infos.attacker2Stat2);
        }

        bool demeritOff1 = false;

        bool demeritCorner = false;
        bool demeritFreeKick = false;

        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.CornerKick)
        {
            var setPlayData = SetPlayData.Get(ChainID);

            if (off2 == null)
            {
                if (setPlayData.DIR_TYPE != 3 && setPlayData.DIR_TYPE == off1.stat.FOOT)
                {
                    if (infos.attacker1Stat1 == 7)
                    {
                        att1Stat1 -= 2;
                        demeritOff1 = true;
                        demeritCorner = true;
                    }
                    else if (infos.attacker1Stat2 == 7)
                    {
                        att1Stat2 -= 2;
                        demeritOff1 = true;
                        demeritCorner = true;
                    }
                }
            }
            else
            {
                if (setPlayData.DIR_TYPE != 3 && setPlayData.DIR_TYPE == off2.stat.FOOT)
                {
                    if (infos.attacker2Stat1 == 7)
                    {
                        att2Stat1 -= 2;
                        demeritOff1 = false;
                        demeritCorner = true;
                    }
                    else if (infos.attacker2Stat2 == 7)
                    {
                        att2Stat2 -= 2;
                        demeritOff1 = false;
                        demeritCorner = true;
                    }
                }
            }
        }

        else if (Chain.CHAIN_TYPE == (int)CHAINTYPE.FreeKick)
        {
            var setPlayData = SetPlayData.Get(ChainID);

            if (off2 == null)
            {
                if (setPlayData.DIR_TYPE != 3 && setPlayData.DIR_TYPE == off1.stat.FOOT)
                {
                    if (infos.attacker1Stat1 == 1 || infos.attacker1Stat1 == 2)
                    {
                        att1Stat1 -= 2;
                        demeritOff1 = true;
                        demeritFreeKick = true;
                    }
                    if (infos.attacker1Stat2 == 1 || infos.attacker1Stat2 == 2)
                    {
                        att1Stat2 -= 2;
                        demeritOff1 = true;
                        demeritFreeKick = true;
                    }
                }
            }
            else
            {
                if (setPlayData.DIR_TYPE != 3 && setPlayData.DIR_TYPE == off2.stat.FOOT)
                {
                    if (infos.attacker2Stat1 == 1 || infos.attacker2Stat1 == 2)
                    {
                        att2Stat1 -= 2;
                        demeritOff1 = false;
                        demeritFreeKick = true;
                    }
                    if (infos.attacker2Stat2 == 1 || infos.attacker2Stat2 == 2)
                    {
                        att2Stat2 -= 2;
                        demeritOff1 = false;
                        demeritFreeKick = true;
                    }
                }
            }
        }

        // 수비자1 스탯 계산 (def1)
        if (def1 != null)
        {
            def1Stat1 = def1.Stat(infos.defender1Stat1);
            def1Stat2 = def1.Stat(infos.defender1Stat2);
            staminaPenaltyDef1 = def1.StaminaPenalty;
            debugString += $"Def1 Base Stat1: {def1Stat1}, Stat2: {def1Stat2}, StaminaPenalty: {staminaPenaltyDef1}\n";

            def1Stat1 += staminaPenaltyDef1;
            if (infos.defender1Stat2 != 0)
                def1Stat2 += staminaPenaltyDef1;
            debugString += $"Def1 After Stamina Stat1: {def1Stat1}, Stat2: {def1Stat2}\n";

            if (infos.defender1Stat1 == attackerFormationBonus.deffenderBuffStatIndex)
            {
                def1Stat1 += attackerFormationBonus.deffenderBuffStatValue;
                debugString += $"Def1 Applied Formation Bonus on Stat1: {attackerFormationBonus.deffenderBuffStatValue}\n";
            }
            if (infos.defender1Stat2 == attackerFormationBonus.deffenderBuffStatIndex)
            {
                def1Stat2 += attackerFormationBonus.deffenderBuffStatValue;
                debugString += $"Def1 Applied Formation Bonus on Stat2: {attackerFormationBonus.deffenderBuffStatValue}\n";
            }
            if (deffenseBonus.TacticBonusPair.ContainsKey(infos.defender1Stat1))
            {
                def1Stat1 += deffenseBonus.TacticBonusPair[infos.defender1Stat1];
                debugString += $"Def1 Applied Tactic Bonus on Stat1: {deffenseBonus.TacticBonusPair[infos.defender1Stat1]}\n";
            }
            if (deffenseBonus.TacticBonusPair.ContainsKey(infos.defender1Stat2))
            {
                def1Stat2 += deffenseBonus.TacticBonusPair[infos.defender1Stat2];
                debugString += $"Def1 Applied Tactic Bonus on Stat2: {deffenseBonus.TacticBonusPair[infos.defender1Stat2]}\n";
            }

            def1Stat1 += GetDebuffByCard(def1, infos.defender1Stat1);
            def1Stat2 += GetDebuffByCard(def1, infos.defender1Stat2);
        }

        // 수비자2 스탯 계산 (def2)
        if (def2 != null)
        {
            def2Stat1 = def2.Stat(infos.defender2Stat1);
            def2Stat2 = def2.Stat(infos.defender2Stat2);
            staminaPenaltyDef2 = def2.StaminaPenalty;
            debugString += $"Def2 Base Stat1: {def2Stat1}, Stat2: {def2Stat2}, StaminaPenalty: {staminaPenaltyDef2}\n";

            if (infos.defender2Stat1 != 0)
                def2Stat1 += staminaPenaltyDef2;
            if (infos.defender2Stat2 != 0)
                def2Stat2 += staminaPenaltyDef2;
            debugString += $"Def2 After Stamina Stat1: {def2Stat1}, Stat2: {def2Stat2}\n";

            if (infos.defender2Stat1 == attackerFormationBonus.deffenderBuffStatIndex)
            {
                def2Stat1 += attackerFormationBonus.deffenderBuffStatValue;
                debugString += $"Def2 Applied Formation Bonus on Stat1: {attackerFormationBonus.deffenderBuffStatValue}\n";
            }
            if (infos.defender2Stat2 == attackerFormationBonus.deffenderBuffStatIndex)
            {
                def2Stat2 += attackerFormationBonus.deffenderBuffStatValue;
                debugString += $"Def2 Applied Formation Bonus on Stat2: {attackerFormationBonus.deffenderBuffStatValue}\n";
            }
            if (deffenseBonus.TacticBonusPair.ContainsKey(infos.defender2Stat1))
            {
                def2Stat1 += deffenseBonus.TacticBonusPair[infos.defender2Stat1];
                debugString += $"Def2 Applied Tactic Bonus on Stat1: {deffenseBonus.TacticBonusPair[infos.defender2Stat1]}\n";
            }
            if (deffenseBonus.TacticBonusPair.ContainsKey(infos.defender2Stat2))
            {
                def2Stat2 += deffenseBonus.TacticBonusPair[infos.defender2Stat2];
                debugString += $"Def2 Applied Tactic Bonus on Stat2: {deffenseBonus.TacticBonusPair[infos.defender2Stat2]}\n";
            }

            def2Stat1 += GetDebuffByCard(def2, infos.defender2Stat1);
            def2Stat2 += GetDebuffByCard(def2, infos.defender2Stat2);
        }

        float AttackerStat = 0;
        float DeffenseStat = 0;

        if (infos.attacker1Stat2 == 0)
        {
            AttackerStat = att1Stat1;
        }
        else
        {
            AttackerStat = (att1Stat1 + att1Stat2) / 2;
        }
        if (infos.attacker2Stat1 != 0 && infos.attacker2Stat2 == 0)
        {
            AttackerStat = (AttackerStat + att2Stat1) / 2;
        }
        else if (infos.attacker2Stat1 != 0 && infos.attacker2Stat2 != 0)
        {
            AttackerStat = (AttackerStat + ((att2Stat1 + att2Stat2) / 2)) / 2;
        }

        if (infos.defender1Stat2 == 0)
        {
            DeffenseStat = def1Stat1;
        }
        else
        {
            DeffenseStat = (def1Stat1 + def1Stat2) / 2;
        }
        if (infos.defender2Stat1 != 0 && infos.defender2Stat2 == 0)
        {
            DeffenseStat = (DeffenseStat + def2Stat1) / 2;
        }
        else if (infos.defender2Stat1 != 0 && infos.defender2Stat2 != 0)
        {
            DeffenseStat = (DeffenseStat + ((def2Stat1 + def2Stat2) / 2)) / 2;
        }

        float attackerSuccessRate = 0;
        int statDif = (int)(AttackerStat - DeffenseStat);
        statDif = (int)Mathf.Clamp(statDif, -40, 40);
        debugString += "Stat Difference (Clamped): " + statDif + "\n";
#if UNITY_EDITOR
        branchCalculateData = new BranchCalculateData();

        branchCalculateData.chainID = ChainID;
        branchCalculateData.highlightIndex = ChainIndex;
        branchCalculateData.isAway = isAway;
        branchCalculateData.branchIndex = branchIndex;
        branchCalculateData.formationType = TeamManager.Instance.UserFormation;
        branchCalculateData.opponentFormationType = TeamManager.Instance.OpponentFormation;

        branchCalculateData.demeritOff1 = demeritOff1;
        branchCalculateData.demeritCorner = demeritCorner;
        branchCalculateData.demeritFreeKick = demeritFreeKick;
        branchCalculateData.SetPlayDemeritStatValue = -2;

        branchCalculateData.attackerStat = new List<int> { infos.attacker1Stat1, infos.attacker1Stat2 };
        branchCalculateData.subAttackerStat = new List<int> { infos.attacker2Stat1, infos.attacker2Stat2 };
        branchCalculateData.defenderStat = new List<int> { infos.defender1Stat1, infos.defender1Stat2 };
        branchCalculateData.subDefenderStat = new List<int> { infos.defender2Stat1, infos.defender2Stat2 };

        branchCalculateData.attackerStatValue = new List<int> { (int)att1Stat1, (int)att1Stat2 };
        branchCalculateData.subAttackerStatValue = new List<int> { (int)att2Stat1, (int)att2Stat2 };
        branchCalculateData.defenderStatValue = new List<int> { (int)def1Stat1, (int)def1Stat2 };
        branchCalculateData.subDefenderStatValue = new List<int> { (int)def2Stat1, (int)def2Stat2 };

        branchCalculateData.attackerCalculateStatValue = (int)AttackerStat;
        branchCalculateData.defenderCalculateStatValue = (int)DeffenseStat;

        branchCalculateData.attFormationCombatStatIndex = attackerFormationBonus.attackerBuffStatIndex;
        branchCalculateData.attFormationCombatStatValue = attackerFormationBonus.attackerBuffStatValue;

        branchCalculateData.defFormationCombatStatIndex = attackerFormationBonus.deffenderBuffStatIndex;
        branchCalculateData.defFormationCombatStatValue = attackerFormationBonus.deffenderBuffStatValue;

        branchCalculateData.statDiff = (int)(AttackerStat - DeffenseStat);

        branchCalculateData.attackerCalculateData = new List<BranchPlayerCalculateData>();
        branchCalculateData.defenderCalculateData = new List<BranchPlayerCalculateData>();

        if (off1 != null)
        {
            BranchPlayerCalculateData Attacker1PlayerCalculateData = new BranchPlayerCalculateData();

            Attacker1PlayerCalculateData.position = targetPos;
            Attacker1PlayerCalculateData.playerName = off1.stat.PlayerLocalizeName;
            Attacker1PlayerCalculateData.noUpgradeStatValues = new List<int>();
            Attacker1PlayerCalculateData.defaultStatValues = new List<int>();
            Attacker1PlayerCalculateData.buffStatValues = new List<int>();
            for (int i = 0; i < 11; i++)
            {
                Attacker1PlayerCalculateData.noUpgradeStatValues.Add(off1.GetDefaultStat(i + 1));
                Attacker1PlayerCalculateData.defaultStatValues.Add(off1.Stat(i + 1) - off1.stat.GetBuffStat(i + 1));
                Attacker1PlayerCalculateData.buffStatValues.Add(off1.stat.GetBuffStat(i + 1));
            }
            Attacker1PlayerCalculateData.isHasYellowCard = dataOff1.stat.HasYellow;
            Attacker1PlayerCalculateData.isHasRedCard = dataOff1.stat.HasRed;
            Attacker1PlayerCalculateData.isHasInjury = dataOff1.condition == PlayerCondition.Injury;
            Attacker1PlayerCalculateData.isHasFatigue = dataOff1.condition == PlayerCondition.Fatigue;
            Attacker1PlayerCalculateData.equipmentIds = new List<int>();
            for (int i = 0; i < dataOff1.equipmentSlot.Length; i++)
            {
                if (dataOff1.equipmentSlot[i] != 0)
                    Attacker1PlayerCalculateData.equipmentIds.Add(dataOff1.equipmentSlot[i]);
            }
            Attacker1PlayerCalculateData.staminaPenalty = staminaPenaltyAtt1;
            Attacker1PlayerCalculateData.stamina = (int)off1.stamina;
            branchCalculateData.attackerCalculateData.Add(Attacker1PlayerCalculateData);
        }

        if (off2 != null)
        {
            BranchPlayerCalculateData Attacker2PlayerCalculateData = new BranchPlayerCalculateData();
            Attacker2PlayerCalculateData.position = subTargetPos;
            Attacker2PlayerCalculateData.playerName = off2.stat.PlayerLocalizeName;
            Attacker2PlayerCalculateData.noUpgradeStatValues = new List<int>();
            Attacker2PlayerCalculateData.defaultStatValues = new List<int>();
            Attacker2PlayerCalculateData.buffStatValues = new List<int>();
            for (int i = 0; i < 11; i++)
            {
                Attacker2PlayerCalculateData.noUpgradeStatValues.Add(off2.GetDefaultStat(i + 1));
                Attacker2PlayerCalculateData.defaultStatValues.Add(off2.Stat(i + 1) - off2.stat.GetBuffStat(i + 1));
                Attacker2PlayerCalculateData.buffStatValues.Add(off2.stat.GetBuffStat(i + 1));
            }
            Attacker2PlayerCalculateData.isHasYellowCard = dataOff2.stat.HasYellow;
            Attacker2PlayerCalculateData.isHasRedCard = dataOff2.stat.HasRed;
            Attacker2PlayerCalculateData.isHasInjury = dataOff2.condition == PlayerCondition.Injury;
            Attacker2PlayerCalculateData.isHasFatigue = dataOff2.condition == PlayerCondition.Fatigue;
            Attacker2PlayerCalculateData.equipmentIds = new List<int>();
            for (int i = 0; i < dataOff2.equipmentSlot.Length; i++)
            {
                if (dataOff2.equipmentSlot[i] != 0)
                    Attacker2PlayerCalculateData.equipmentIds.Add(dataOff2.equipmentSlot[i]);
            }
            Attacker2PlayerCalculateData.staminaPenalty = staminaPenaltyAtt2;
            Attacker2PlayerCalculateData.stamina = (int)off2.stamina;
            branchCalculateData.attackerCalculateData.Add(Attacker2PlayerCalculateData);
        }

        if (def1 != null)
        {
            BranchPlayerCalculateData Defender1PlayerCalculateData = new BranchPlayerCalculateData();
            Defender1PlayerCalculateData.position = defensePos;
            Defender1PlayerCalculateData.playerName = def1.stat.PlayerLocalizeName;
            Defender1PlayerCalculateData.noUpgradeStatValues = new List<int>();
            Defender1PlayerCalculateData.defaultStatValues = new List<int>();
            Defender1PlayerCalculateData.buffStatValues = new List<int>();
            for (int i = 0; i < 11; i++)
            {
                Defender1PlayerCalculateData.noUpgradeStatValues.Add(def1.GetDefaultStat(i + 1));
                Defender1PlayerCalculateData.defaultStatValues.Add(def1.Stat(i + 1) - def1.stat.GetBuffStat(i + 1));
                Defender1PlayerCalculateData.buffStatValues.Add(def1.stat.GetBuffStat(i + 1));
            }
            Defender1PlayerCalculateData.isHasYellowCard = dataDef1.stat.HasYellow;
            Defender1PlayerCalculateData.isHasRedCard = dataDef1.stat.HasRed;
            Defender1PlayerCalculateData.isHasInjury = dataDef1.condition == PlayerCondition.Injury;
            Defender1PlayerCalculateData.isHasFatigue = dataDef1.condition == PlayerCondition.Fatigue;
            Defender1PlayerCalculateData.equipmentIds = new List<int>();
            for (int i = 0; i < dataDef1.equipmentSlot.Length; i++)
            {
                if (dataDef1.equipmentSlot[i] != 0)
                    Defender1PlayerCalculateData.equipmentIds.Add(dataDef1.equipmentSlot[i]);
            }
            Defender1PlayerCalculateData.staminaPenalty = staminaPenaltyDef1;
            Defender1PlayerCalculateData.stamina = (int)def1.stamina;
            branchCalculateData.defenderCalculateData.Add(Defender1PlayerCalculateData);
        }

        if (def2 != null)
        {
            BranchPlayerCalculateData Defender2PlayerCalculateData = new BranchPlayerCalculateData();
            Defender2PlayerCalculateData.position = subDefensePos;
            Defender2PlayerCalculateData.playerName = def2.stat.PlayerLocalizeName;
            Defender2PlayerCalculateData.noUpgradeStatValues = new List<int>();
            Defender2PlayerCalculateData.defaultStatValues = new List<int>();
            Defender2PlayerCalculateData.buffStatValues = new List<int>();
            for (int i = 0; i < 11; i++)
            {
                Defender2PlayerCalculateData.noUpgradeStatValues.Add(def2.GetDefaultStat(i + 1));
                Defender2PlayerCalculateData.defaultStatValues.Add(def2.Stat(i + 1) - def2.stat.GetBuffStat(i + 1));
                Defender2PlayerCalculateData.buffStatValues.Add(def2.stat.GetBuffStat(i + 1));
            }
            Defender2PlayerCalculateData.isHasYellowCard = dataDef2.stat.HasYellow;
            Defender2PlayerCalculateData.isHasRedCard = dataDef2.stat.HasRed;
            Defender2PlayerCalculateData.isHasInjury = dataDef2.condition == PlayerCondition.Injury;
            Defender2PlayerCalculateData.isHasFatigue = dataDef2.condition == PlayerCondition.Fatigue;
            Defender2PlayerCalculateData.equipmentIds = new List<int>();
            for (int i = 0; i < dataDef2.equipmentSlot.Length; i++)
            {
                if (dataDef2.equipmentSlot[i] != 0)
                    Defender2PlayerCalculateData.equipmentIds.Add(dataDef2.equipmentSlot[i]);
            }
            Defender2PlayerCalculateData.staminaPenalty = staminaPenaltyDef2;
            Defender2PlayerCalculateData.stamina = (int)def2.stamina;
            branchCalculateData.defenderCalculateData.Add(Defender2PlayerCalculateData);
        }

        var stadium = StadiumData.Get(TeamManager.Instance.isHomeStadium ? TeamManager.Instance.homeStadium : TeamManager.Instance.awayStadium);
        branchCalculateData.stadiumId = (!isAway) && TeamManager.Instance.isHomeStadium ? stadium.ID : 0;
        branchCalculateData.attTacticBonus = isAway ? TeamManager.Instance.OpponentTeamTactic : TeamManager.Instance.UserTeamTactic;
        branchCalculateData.attPassiveBuffIds = TeamManager.Instance.GetBuffs(ChainIndex, isAway);
        branchCalculateData.attActionCardIds = TeamManager.Instance.GetActionCardIds(ChainIndex, isAway);
        branchCalculateData.defTacticBonus = isAway ? TeamManager.Instance.UserTeamTactic : TeamManager.Instance.OpponentTeamTactic;
        branchCalculateData.defPassiveBuffIds = TeamManager.Instance.GetBuffs(ChainIndex, !isAway);
        branchCalculateData.defActionCardIds = TeamManager.Instance.GetActionCardIds(ChainIndex, !isAway);
#endif
        debugString += "Final Attacker Stat : " + AttackerStat + "\n";
        debugString += "Final Defender Stat : " + DeffenseStat + "\n";

        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.CornerKick ||
            Chain.CHAIN_TYPE == (int)CHAINTYPE.FreeKick || Chain.CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick)
        {
            switch ((CHAINTYPE)Chain.CHAIN_TYPE)
            {
                case CHAINTYPE.CornerKick:
                    attackerSuccessRate = DecidePatternBranch1Data.list.Find(x => x.STAT_DIF == statDif).CORNER;
                    break;
                case CHAINTYPE.FreeKick:
                    attackerSuccessRate = DecidePatternBranch1Data.list.Find(x => x.STAT_DIF == statDif).FREE;
                    break;
                case CHAINTYPE.PenaltyKick:
                    attackerSuccessRate = DecidePatternBranch1Data.list.Find(x => x.STAT_DIF == statDif).PK;
                    break;
                default:
                    break;
            }
            debugString += $"Applied Setplay Branch Data for type {(CHAINTYPE)Chain.CHAIN_TYPE}, Success Rate: {attackerSuccessRate}\n";
        }
        else
        {
            //Debug.Log($"AttackerSuccessRate : {statDif} {Chain.CHAIN_NUM} {branchIndex}");
            attackerSuccessRate = DecidePatternBranchData.GetPercentage(statDif, Chain.CHAIN_NUM, branchIndex);
            debugString += $"Calculated Success Rate from Branch Data: {attackerSuccessRate}\n";
        }

        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.Formation)
        {
            BF.Data.DeckAttackPattern pattern = null;
            if (isAway)
            {
                pattern = GameInfo.Instance.OppInfo.deck.attackpattern.Find(x => x.id == Chain.ID);
            }
            else
            {
                var temp = BF.Data.AttackPatternList.Get(Chain.ID);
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

            float patternLevelBonus = PatternLevelData.SumCurrentSucessesPos(pattern.level) * 0.01f;
            debugString += $"Pattern Level Bonus: {patternLevelBonus}\n";
            attackerSuccessRate += patternLevelBonus;
#if UNITY_EDITOR
            branchCalculateData.patternLevel = pattern.level;
            branchCalculateData.patternLevelBonus = patternLevelBonus;
#endif
        }

        int demerit = 0;

        bool result = UnityEngine.Random.Range(0f, 100f) <= (attackerSuccessRate * successRateFactor) - (isShooting ? GetDemerit(isAway) : 0);

        successRate = attackerSuccessRate;
        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.ActionCard)
        {
            // 1027 캐논슛, 1026 바나나슛
            successRate = Chain.ID == 1027 ? StrategyCardData.GetSuccessRate(31) : StrategyCardData.GetSuccessRate(32);
#if UNITY_EDITOR
            result = true;
#else
            result = UnityEngine.Random.Range(0f, 100f) <= successRate;
#endif
        }

        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick && isAway == false && ChainSimulator.Instance.HomeAddPenalty)
        {
            successRate = StrategyCardData.GetSuccessRate(24);
            result = UnityEngine.Random.Range(0f, 100f) <= successRate;
            ChainSimulator.Instance.HomeAddPenalty = false;
        }
        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.CornerKick && isAway == false && ChainSimulator.Instance.HomeAddCornerKickSuccessRate)
        {
            successRate *= StrategyCardData.GetSuccessRate(30);
            result = UnityEngine.Random.Range(0f, 100f) <= successRate;
            ChainSimulator.Instance.HomeAddCornerKickSuccessRate = false;
        }
        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.FreeKick && isAway == false && ChainSimulator.Instance.HomeAddFreeKick)
        {
            successRate = StrategyCardData.GetSuccessRate(25);
            result = UnityEngine.Random.Range(0f, 100f) <= successRate;
            ChainSimulator.Instance.HomeAddFreeKick = false;
        }
        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.PenaltyKick && isAway == true && ChainSimulator.Instance.AwayAddPenalty)
        {
            successRate = StrategyCardData.GetSuccessRate(24);
            result = UnityEngine.Random.Range(0f, 100f) <= successRate;
            ChainSimulator.Instance.AwayAddPenalty = false;
        }
        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.CornerKick && isAway == true && ChainSimulator.Instance.AwayAddCornerKickSuccessRate)
        {
            successRate *= StrategyCardData.GetSuccessRate(30);
            result = UnityEngine.Random.Range(0f, 100f) <= successRate;
            ChainSimulator.Instance.AwayAddCornerKickSuccessRate = false;
        }
        if (Chain.CHAIN_TYPE == (int)CHAINTYPE.FreeKick && isAway == true && ChainSimulator.Instance.AwayAddFreeKick)
        {
            successRate = StrategyCardData.GetSuccessRate(25);
            result = UnityEngine.Random.Range(0f, 100f) <= successRate;
            ChainSimulator.Instance.AwayAddFreeKick = false;
        }

        debugString += $"Final SuccessRate : {successRate}\n";

        if (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1 && !PlayerPrefs.HasKey("TUTOCHAPTER2") && PlayerPrefs.HasKey("TUTOSAVE_02") && !TurnManager.Instance.isTurnTest
        && (ChainIndex == 5 || ChainIndex == 12 || ChainIndex == 70))
        {
            result = true;
        }
        else if (PlayerPrefs.GetInt("TUTOCONNECT", 0) == 1 && !PlayerPrefs.HasKey("TUTOCHAPTER2") && !PlayerPrefs.HasKey("TUTOSAVE_02")
        && (ChainIndex == 33))
        {
            result = true;
        }
#if UNITY_EDITOR
        branchCalculateData.successRate = successRate;
        branchCalculateData.adJustedSuccessRate = successRate * successRateFactor;
#endif

        return result;
    }

    public int GetDemerit(bool isAway)
    {
        int demerit = 0;
        int statDif = isAway ?
            (TeamManager.Instance.cachedHomeOvr - TeamManager.Instance.cachedAwayOvr) :
            (TeamManager.Instance.cachedAwayOvr - TeamManager.Instance.cachedHomeOvr);

        if (statDif >= 300)
        {
            demerit = 3;
        }
        else if (statDif >= 200)
        {
            demerit = 3;
        }
        else if (statDif >= 150)
        {
            demerit = 4;
        }
        else if (statDif >= 100)
        {
            demerit = 5;
        }
        else if (statDif >= 80)
        {
            demerit = 3;
        }
        else if (statDif >= 60)
        {
            demerit = 2;
        }
        return demerit;
    }

    private int GetOVRAway(GameType type)
    {
        return type switch
        {
            GameType.Regular => TeamManager.Instance.GetAwayOverall(),
            GameType.PrimeLeague => TeamManager.Instance.GetPrimeCupAwayOverAll(),
            GameType.Friendly => TeamManager.Instance.GetFriendlyAwayOverall(),
            _ => TeamManager.Instance.GetAwayOverall()
        };
    }

    private int GetDebuffByCard(Player player, int statIndex)
    {
        if (player.formationPos.IsAttacker())
        {
            if (statIndex != 1) return 0;

            if (player.stat.HasRed) return -15;
            else if (player.stat.HasYellow) return -5;
        }
        else if (player.formationPos.IsMidfielder())
        {
            if (statIndex != 6) return 0;
            if (player.stat.HasRed) return -15;
            else if (player.stat.HasYellow) return -5;
        }
        else if (player.formationPos.IsDefender())
        {
            if (statIndex != 9) return 0;
            if (player.stat.HasRed) return -15;
            else if (player.stat.HasYellow) return -5;
        }

        return 0;
    }



    public void SetActionList()
    {
        var players = GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            player.SetActionList();
        }
    }

    public void DestroyPlayerObject()
    {
        DestroyImmediate(homeObject.gameObject);
        DestroyImmediate(awayObject.gameObject);
    }

    public void PlayAction()
    {
        var players = GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            player.InitActions();
        }
    }

    public void SetLastPosition()
    {
        var players = GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            player.SetLastPosition();
        }
    }

    public void ResetPlayers()
    {
        var players = GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            player.actionList.Clear();
#if UNITY_EDITOR
            EditorUtility.SetDirty(player);
#endif
        }

        foreach (var player in players)
        {
            player.failedActionList.Clear();
#if UNITY_EDITOR
            EditorUtility.SetDirty(player);
#endif
        }

        var poss = Transforms.GetComponentsInChildren<Transform>();

        foreach (var t in poss)
        {
            if (t == ballDefaultPosition || t == Transforms)
                continue;
            DestroyImmediate(t.gameObject);
        }

#if UNITY_EDITOR
        EditorUtility.SetDirty(Transforms);
#endif
    }



    public float GetMaxDuration2(bool isSuccess = false)
    {
        float temp = 0;
        targetPlayer.SetActionList();
        var list = isSuccess ? targetPlayer.actionList : targetPlayer.failedActionList;

        foreach (var action in targetPlayer.actionList)
        {
            temp += action.duration;
        }
        return temp;
    }

    public float GetMaxDuration(bool isSuccess = true)
    {
        targetPlayer.SetActionList();

        var list = isSuccess ? targetPlayer.actionList : targetPlayer.failedActionList;

        return list[list.Count - 1].totalDuration;
    }

    public void DetachBallInBranch()
    {
        var players = GetComponentsInChildren<Player>();
        foreach (var player in players)
        {
            player.DetachBall();
        }
    }

    private void OnApplicationQuit()
    {
        homeObject.localRotation = Quaternion.identity;
        awayObject.localRotation = Quaternion.identity;
        Transforms.localRotation = Quaternion.identity;
    }

#if UNITY_EDITOR
    public bool IsUIFloatingIsWrong()
    {
        targetPlayer.SetActionList();
        float Duration = targetPlayer.actionList[targetPlayer.actionList.Count - 1].totalDuration;
        if (Duration < UIResultFloatingTime + 0.5f)
        {
            return true;
        }
        return false;
    }

#endif
    /*
        dribble,
        dribble_walking,
        dribble_jogging,
        dribble_running,
        shortPass,
        throughPass,
        longPass,
        running_pass,
        passAndRun,
        cross,
        headerCross,
        headerPass,
    */
    public void GetDefaultBallPosition(bool force = false)
    {
        var players = GetComponentsInChildren<Player>();
        float time = 100;
        Player firstBallGetter = players[0];
        bool isDribble = false;
        foreach (var player in players)
        {
            if (player.actionList.Count == 0)
                continue;

            for (int i = 0; i < player.actionList.Count; i++)
            {
                var action = player.actionList[i];
                if (action.action == CB2PlayerActionType.dribble ||
                    action.action == CB2PlayerActionType.dribble_walking ||
                    action.action == CB2PlayerActionType.dribble_jogging ||
                    action.action == CB2PlayerActionType.dribble_running ||
                    action.action == CB2PlayerActionType.shortPass ||
                    action.action == CB2PlayerActionType.throughPass ||
                    action.action == CB2PlayerActionType.longPass ||
                    action.action == CB2PlayerActionType.running_pass ||
                    action.action == CB2PlayerActionType.passAndRun ||
                    action.action == CB2PlayerActionType.cross ||
                    action.action == CB2PlayerActionType.headerCross ||
                    action.action == CB2PlayerActionType.headerPass)
                {
                    float prevTime = i == 0 ? 0 : player.actionList[i - 1].totalDuration;
                    if (time > prevTime)
                    {
                        time = prevTime;
                        firstBallGetter = player;
                        if (action.action == CB2PlayerActionType.dribble ||
                        action.action == CB2PlayerActionType.dribble_walking ||
                        action.action == CB2PlayerActionType.dribble_jogging ||
                        action.action == CB2PlayerActionType.dribble_running)
                        {
                            isDribble = true;
                        }
                        else
                        {
                            isDribble = false;
                        }
                    }
                    break;
                }
            }
        }

        if (force)
        {
            if (ballDefaultPosition == null)
            {
                if (isDribble)
                    ballDefaultPosition = firstBallGetter.normalDribbleAnchor;
                else
                    ballDefaultPosition = firstBallGetter.transform;
            }
            else
            {
                if (isDribble)
                    ballDefaultPosition.position = firstBallGetter.normalDribbleAnchor.position + new Vector3(0, 0.5f, 0);
                else
                    ballDefaultPosition.position = firstBallGetter.transform.position;
            }
        }
        else
        {
            if (ballDefaultPosition == null)
            {
                if (isDribble)
                    ballDefaultPosition = firstBallGetter.normalDribbleAnchor;
                else
                    ballDefaultPosition = firstBallGetter.transform;
            }
        }
    }
}

