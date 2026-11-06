using ICSharpCode.SharpZipLib.Zip;
using Newtonsoft.Json;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public enum CHAINTYPE
{
    None = 0,
    Normal = 1,
    CornerKick = 2,
    FreeKick = 3,
    PenaltyKick = 4,
    Skill = 5,
    Formation = 6,
    ActionCard = 7
}

public static class CHAINTYPEExtensions
{
    public static bool IsSetPiece(this CHAINTYPE type)
    {
        return type == CHAINTYPE.CornerKick || type == CHAINTYPE.FreeKick || type == CHAINTYPE.PenaltyKick;
    }

    public static bool IsActionCard(this CHAINTYPE type) => type == CHAINTYPE.ActionCard;

    public static bool IsCommon(this CHAINTYPE type) => type == CHAINTYPE.Normal || type == CHAINTYPE.Formation;
}


public enum ChainShootType
{
    ValidShootWhenFailed = 1,
    JustShootWhenFailed = 2,
}

public class SimulateChainInfos
{
    public int attacker1Stat1;
    public int attacker1Stat2;
    public int attacker2Stat1;
    public int attacker2Stat2;
    public int defender1Stat1;
    public int defender1Stat2;
    public int defender2Stat1;
    public int defender2Stat2;

    public SimulateChainInfos()
    {
        attacker1Stat1 = 0;
        attacker1Stat2 = 0;
        attacker2Stat1 = 0;
        attacker2Stat2 = 0;
        defender1Stat1 = 0;
        defender1Stat2 = 0;
        defender2Stat1 = 0;
        defender2Stat2 = 0;
    }
}



[System.Serializable]
public class ChainData : IDataBase<ChainData>, IData
{

    public static List<Turn> turns = new List<Turn>();

    public string TableName => "ChainData";
    public string KeyName => "ID";

    public int ID;

    public int FORMATION_ID;

    public int CHAIN_TYPE;
    public int CHAIN_NUM;

    public int SHOOT_TYPE_1;
    public int SHOOT_TYPE_2;
    public int SHOOT_TYPE_3;

    public int BR1_ATT_STAT1;
    public int BR1_ATT_STAT2;
    public int BR1_DEF_STAT1;
    public int BR1_DEF_STAT2;

    public int BR2_ATT_STAT1;
    public int BR2_ATT_STAT2;
    public int BR2_DEF_STAT1;
    public int BR2_DEF_STAT2;

    public int BR3_ATT_STAT1;
    public int BR3_ATT_STAT2;
    public int BR3_DEF_STAT1;
    public int BR3_DEF_STAT2;

    public int BR4_ATT_STAT1;
    public int BR4_ATT_STAT2;
    public int BR4_DEF_STAT1;
    public int BR4_DEF_STAT2;

    public int BR_S1_ATT_1_STAT1;
    public int BR_S1_ATT_1_STAT2;
    public int BR_S1_ATT_2_STAT1;
    public int BR_S1_ATT_2_STAT2;
    public int BR_S1_DEF_1_STAT1;
    public int BR_S1_DEF_1_STAT2;
    public int BR_S1_DEF_2_STAT1;
    public int BR_S1_DEF_2_STAT2;

    public int BR_S2_ATT_1_STAT1;
    public int BR_S2_ATT_1_STAT2;
    public int BR_S2_ATT_2_STAT1;
    public int BR_S2_ATT_2_STAT2;
    public int BR_S2_DEF_1_STAT1;
    public int BR_S2_DEF_1_STAT2;
    public int BR_S2_DEF_2_STAT1;
    public int BR_S2_DEF_2_STAT2;

    public int BR_S3_ATT_1_STAT1;
    public int BR_S3_ATT_1_STAT2;
    public int BR_S3_ATT_2_STAT1;
    public int BR_S3_ATT_2_STAT2;
    public int BR_S3_DEF_1_STAT1;
    public int BR_S3_DEF_1_STAT2;
    public int BR_S3_DEF_2_STAT1;
    public int BR_S3_DEF_2_STAT2;

    public bool isAwayChain = false;

    public static ChainData Get(int key)
    {
        return list.Find(x => x.ID == key);
    }

    public static List<ChainData> Get(FormationType type)
    {
        return list.FindAll(x => x.FORMATION_ID == (int)type);
    }

    public static List<ChainData> Get(CHAINTYPE type)
    {
        return list.FindAll(x => x.CHAIN_TYPE == (int)type);
    }

    public static Turn GetTurn(int key)
    {
        return turns.Find(x => x.turnID == key);
    }

    public bool IsSetPiece()
    {
        return CHAIN_TYPE == 2 || CHAIN_TYPE == 3 || CHAIN_TYPE == 4;
    }

    public bool IsSkillChain => CHAIN_TYPE == 5;

    public CHAINTYPE GetChainType()
    {
        return (CHAINTYPE)CHAIN_TYPE;
    }

    public string GetLocalizeName() => dcJsonTable.getLocalData("Pattern_Lang", $"{ID}");

    public static SimulateChainInfos GetSimulateInfos(int key, int index, bool isShooting = false)
    {
        SimulateChainInfos infos = new SimulateChainInfos();
        ChainData chain = Get(key);
        if (chain == null)
            return infos;

        if(isShooting)
        {
            switch (index)
            {
                case 0:
                    infos.attacker1Stat1 = chain.BR_S1_ATT_1_STAT1;
                    infos.attacker1Stat2 = chain.BR_S1_ATT_1_STAT2;
                    infos.attacker2Stat1 = chain.BR_S1_ATT_2_STAT1;
                    infos.attacker2Stat2 = chain.BR_S1_ATT_2_STAT2;
                    infos.defender1Stat1 = chain.BR_S1_DEF_1_STAT1;
                    infos.defender1Stat2 = chain.BR_S1_DEF_1_STAT2;
                    infos.defender2Stat1 = chain.BR_S1_DEF_2_STAT1;
                    infos.defender2Stat2 = chain.BR_S1_DEF_2_STAT2;

                    break;
                case 1:
                    infos.attacker1Stat1 = chain.BR_S2_ATT_1_STAT1;
                    infos.attacker1Stat2 = chain.BR_S2_ATT_1_STAT2;
                    infos.attacker2Stat1 = chain.BR_S2_ATT_2_STAT1;
                    infos.attacker2Stat2 = chain.BR_S2_ATT_2_STAT2;
                    infos.defender1Stat1 = chain.BR_S2_DEF_1_STAT1;
                    infos.defender1Stat2 = chain.BR_S2_DEF_1_STAT2;
                    infos.defender2Stat1 = chain.BR_S2_DEF_2_STAT1;
                    infos.defender2Stat2 = chain.BR_S2_DEF_2_STAT2;
                    break;
                case 2:
                    infos.attacker1Stat1 = chain.BR_S3_ATT_1_STAT1;
                    infos.attacker1Stat2 = chain.BR_S3_ATT_1_STAT2;
                    infos.attacker2Stat1 = chain.BR_S3_ATT_2_STAT1;
                    infos.attacker2Stat2 = chain.BR_S3_ATT_2_STAT2;
                    infos.defender1Stat1 = chain.BR_S3_DEF_1_STAT1;
                    infos.defender1Stat2 = chain.BR_S3_DEF_1_STAT2;
                    infos.defender2Stat1 = chain.BR_S3_DEF_2_STAT1;
                    infos.defender2Stat2 = chain.BR_S3_DEF_2_STAT2;
                    break;

                default:
                    break;
            }
        }
        else
        {
            switch (index)
            {
                case 0:
                    infos.attacker1Stat1 = chain.BR1_ATT_STAT1;
                    infos.attacker1Stat2 = chain.BR1_ATT_STAT2;
                    infos.defender1Stat1 = chain.BR1_DEF_STAT1;
                    infos.defender1Stat2 = chain.BR1_DEF_STAT2;
                    break;
                case 1:
                    infos.attacker1Stat1 = chain.BR2_ATT_STAT1;
                    infos.attacker1Stat2 = chain.BR2_ATT_STAT2;
                    infos.defender1Stat1 = chain.BR2_DEF_STAT1;
                    infos.defender1Stat2 = chain.BR2_DEF_STAT2;
                    break;
                case 2:
                    infos.attacker1Stat1 = chain.BR3_ATT_STAT1;
                    infos.attacker1Stat2 = chain.BR3_ATT_STAT2;
                    infos.defender1Stat1 = chain.BR3_DEF_STAT1;
                    infos.defender1Stat2 = chain.BR3_DEF_STAT2;
                    break;
                case 3:
                    infos.attacker1Stat1 = chain.BR4_ATT_STAT1;
                    infos.attacker1Stat2 = chain.BR4_ATT_STAT2;
                    infos.defender1Stat1 = chain.BR4_DEF_STAT1;
                    infos.defender1Stat2 = chain.BR4_DEF_STAT2;
                    break;
                default:
                    break;
            }
        }

        return infos;
    }

    public static void LoadTurn()
    {
        return;
        //ChainProperty.Load();
        //turns = GameInfo.ChainProperty.turns;
    }

    public static async Task LoadTurnAsync()
    {
        await Task.Run(() => LoadTurn());
    }

    /// <summary>
    /// 모든 Turn 데이터를 메모리에서 해제합니다.
    /// </summary>
    public static void ReleaseAllTurns()
    {
        turns.Clear();
        Debug.Log($"ChainData.turns cleared - {turns.Count} turns remaining");
    }

    public bool IsContainStat(int branchIndex, int shootingIndex, bool isDef, int StatIndex)
    {
        int stat1 = GetStatIndex(branchIndex, shootingIndex, isDef, true);
        int stat2 = GetStatIndex(branchIndex, shootingIndex, isDef, false);

        return stat1 == StatIndex || stat2 == StatIndex;
    }

    public int GetStatIndex(int branchIndex, int shootingIndex, bool isDef, bool isStat1)
    {
        bool isShooting = branchIndex == CHAIN_NUM-1;
        shootingIndex = shootingIndex == -1 ? 0 : shootingIndex;
        if (isShooting)
        {
            switch (shootingIndex)
            {
                case 0:
                    if(isDef)
                        return isStat1 ? BR_S1_DEF_1_STAT1 : BR_S1_DEF_1_STAT2;
                    else
                        return isStat1 ? BR_S1_ATT_1_STAT1 : BR_S1_ATT_1_STAT2;
                case 1:
                    if (isDef)
                        return isStat1 ? BR_S2_DEF_1_STAT1 : BR_S2_DEF_1_STAT2;
                    else
                        return isStat1 ? BR_S2_ATT_1_STAT1 : BR_S2_ATT_1_STAT2;
                case 2:
                    if (isDef)
                        return isStat1 ? BR_S3_DEF_1_STAT1 : BR_S3_DEF_1_STAT2;
                    else
                        return isStat1 ? BR_S3_ATT_1_STAT1 : BR_S3_ATT_1_STAT2;
            }
        }
        else
        {
            switch (branchIndex)
            {
                case 0:
                    if(isDef)
                        return isStat1 ? BR1_DEF_STAT1 : BR1_DEF_STAT2;
                    else
                        return isStat1 ? BR1_ATT_STAT1 : BR1_ATT_STAT2;
                case 1:
                    if (isDef)
                        return isStat1 ? BR2_DEF_STAT1 : BR2_DEF_STAT2;
                    else
                        return isStat1 ? BR2_ATT_STAT1 : BR2_ATT_STAT2;
                case 2:
                    if (isDef)
                        return isStat1 ? BR3_DEF_STAT1 : BR3_DEF_STAT2;
                    else
                        return isStat1 ? BR3_ATT_STAT1 : BR3_ATT_STAT2;
                case 3:
                    if (isDef)
                        return isStat1 ? BR4_DEF_STAT1 : BR4_DEF_STAT2;
                    else
                        return isStat1 ? BR4_ATT_STAT1 : BR4_ATT_STAT2;
            }
        }
        return 0;
    }

    public void LoadData(string v)
    {
        ID = int.Parse(v);
        FORMATION_ID = dcJsonTable.getInt(TableName, v, "FORMATION_ID");
        CHAIN_TYPE = dcJsonTable.getInt(TableName, v, "CHAIN_TYPE");
        CHAIN_NUM = dcJsonTable.getInt(TableName, v, "CHAIN_NUM");
        SHOOT_TYPE_1 = dcJsonTable.getInt(TableName, v, "SHOOT_TYPE_1");
        SHOOT_TYPE_2 = dcJsonTable.getInt(TableName, v, "SHOOT_TYPE_2");
        SHOOT_TYPE_3 = dcJsonTable.getInt(TableName, v, "SHOOT_TYPE_3");

        BR1_ATT_STAT1 = dcJsonTable.getInt(TableName, v, "BR1_ATT_STAT1");
        BR1_ATT_STAT2 = dcJsonTable.getInt(TableName, v, "BR1_ATT_STAT2");
        BR1_DEF_STAT1 = dcJsonTable.getInt(TableName, v, "BR1_DEF_STAT1");
        BR1_DEF_STAT2 = dcJsonTable.getInt(TableName, v, "BR1_DEF_STAT2");
        BR2_ATT_STAT1 = dcJsonTable.getInt(TableName, v, "BR2_ATT_STAT1");
        BR2_ATT_STAT2 = dcJsonTable.getInt(TableName, v, "BR2_ATT_STAT2");
        BR2_DEF_STAT1 = dcJsonTable.getInt(TableName, v, "BR2_DEF_STAT1");
        BR2_DEF_STAT2 = dcJsonTable.getInt(TableName, v, "BR2_DEF_STAT2");
        BR3_ATT_STAT1 = dcJsonTable.getInt(TableName, v, "BR3_ATT_STAT1");
        BR3_ATT_STAT2 = dcJsonTable.getInt(TableName, v, "BR3_ATT_STAT2");
        BR3_DEF_STAT1 = dcJsonTable.getInt(TableName, v, "BR3_DEF_STAT1");
        BR3_DEF_STAT2 = dcJsonTable.getInt(TableName, v, "BR3_DEF_STAT2");
        BR4_ATT_STAT1 = dcJsonTable.getInt(TableName, v, "BR4_ATT_STAT1");
        BR4_ATT_STAT2 = dcJsonTable.getInt(TableName, v, "BR4_ATT_STAT2");
        BR4_DEF_STAT1 = dcJsonTable.getInt(TableName, v, "BR4_DEF_STAT1");
        BR4_DEF_STAT2 = dcJsonTable.getInt(TableName, v, "BR4_DEF_STAT2");

        BR_S1_ATT_1_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S1_ATT_1_STAT1");
        BR_S1_ATT_1_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S1_ATT_1_STAT2");
        BR_S1_ATT_2_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S1_ATT_2_STAT1");
        BR_S1_ATT_2_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S1_ATT_2_STAT2");
        BR_S1_DEF_1_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S1_DEF_1_STAT1");
        BR_S1_DEF_1_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S1_DEF_1_STAT2");
        BR_S1_DEF_2_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S1_DEF_2_STAT1");
        BR_S1_DEF_2_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S1_DEF_2_STAT2");

        BR_S2_ATT_1_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S2_ATT_1_STAT1");
        BR_S2_ATT_1_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S2_ATT_1_STAT2");
        BR_S2_ATT_2_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S2_ATT_2_STAT1");
        BR_S2_ATT_2_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S2_ATT_2_STAT2");
        BR_S2_DEF_1_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S2_DEF_1_STAT1");
        BR_S2_DEF_1_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S2_DEF_1_STAT2");
        BR_S2_DEF_2_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S2_DEF_2_STAT1");
        BR_S2_DEF_2_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S2_DEF_2_STAT2");

        BR_S3_ATT_1_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S3_ATT_1_STAT1");
        BR_S3_ATT_1_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S3_ATT_1_STAT2");
        BR_S3_ATT_2_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S3_ATT_2_STAT1");
        BR_S3_ATT_2_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S3_ATT_2_STAT2");
        BR_S3_DEF_1_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S3_DEF_1_STAT1");
        BR_S3_DEF_1_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S3_DEF_1_STAT2");
        BR_S3_DEF_2_STAT1 = dcJsonTable.getInt(TableName, v, "BR_S3_DEF_2_STAT1");
        BR_S3_DEF_2_STAT2 = dcJsonTable.getInt(TableName, v, "BR_S3_DEF_2_STAT2");
    }
}
