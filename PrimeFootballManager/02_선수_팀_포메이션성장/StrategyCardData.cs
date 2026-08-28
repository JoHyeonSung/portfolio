using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StrategyCardData : IDataBase<StrategyCardData>, IData
{
    public string TableName => "StrategyCardData";

    public string KeyName => "ID";

    public int ID;
    /// <summary>
    /// 1 : S , 2 : A, 3 : B, 4 : C
    /// </summary>
    public int GRADE;
    public int STACK;
    /// <summary>
    /// 0 : 없음 1 : 계정레벨 2 : 챕터 3 : 트로피 4 : 골드구매 5 : 패턴코인구매
    /// </summary>
    public int UNLOCK_TYPE;
    public int UNLOCK_PARAM;
    public int TYPE;
    public int TYPE_UPGRADE;
    public int PARAM_BASIC_1;
    public int PARAM_BASIC_2;
    /// <summary>
    /// 해당되는 포지션 0 없음 1. 전체 2. 공격수 3. 미드 4. 수비 (GK제외) 5. GK 6.선발전체 7.상대전체 8.선발ovr 2명 9.선발 1명 랜덤
    /// </summary>
    public int POSITION;
    public int STAT_01;
    public int STAT_02;
    public int POS;

    public string GetTitle() =>
                dcJsonTable.getLocalData("Strategy_Lang", $"STRATEGY_NAME_{ID}");

    public static StrategyCardData Get(int id)
        => list.Find(x => x.ID == id);

    public string GetDescription(int id, List<int> upgradeList, bool isHome = true)
    {
        switch (TYPE)
        {
            case 1:
                return dcJsonTable.getLocalFormatData("Strategy_Lang", $"STRATEGY_DESC_{id}", upgradeList[1], upgradeList[2]);
            case 2:
                return dcJsonTable.getLocalFormatData("Strategy_Lang", $"STRATEGY_DESC_{id}", upgradeList[1], upgradeList[2]);
            case 3:
                return dcJsonTable.getLocalFormatData("Strategy_Lang", $"STRATEGY_DESC_{id}", upgradeList[1], upgradeList[2], PARAM_BASIC_1);
            case 4:
                return dcJsonTable.getLocalFormatData("Strategy_Lang", $"STRATEGY_DESC_{id}", upgradeList[1], upgradeList[2], upgradeList[3], PARAM_BASIC_1);
            case 5:
                if (ID == 34)
                {
                    string targetName = dcJsonTable.getLocalData("Player", $"PLAYER_{(isHome ? TeamManager.Instance.homeBirthdayTargetID : TeamManager.Instance.awayBirthdayTargetID)}", "NAME");
                    return dcJsonTable.getLocalFormatData("Strategy_Lang", $"STRATEGY_DESC_{id}", PARAM_BASIC_2, PARAM_BASIC_1, targetName);
                }
                else
                {
                    return dcJsonTable.getLocalFormatData("Strategy_Lang", $"STRATEGY_DESC_{id}", PARAM_BASIC_1, PARAM_BASIC_2);
                }
            case 6:
                return dcJsonTable.getLocalFormatData("Strategy_Lang", $"STRATEGY_DESC_{id}", PARAM_BASIC_2);
            default:
                return string.Empty;
        }
    }

    public void LoadData(string v)
    {
        ID = int.Parse(v);

        GRADE = dcJsonTable.getInt(TableName, v, nameof(GRADE));
        STACK = dcJsonTable.getInt(TableName, v, nameof(STACK));

        TYPE = dcJsonTable.getInt(TableName, v, nameof(TYPE));
        TYPE_UPGRADE = dcJsonTable.getInt(TableName, v, nameof(TYPE_UPGRADE));

        PARAM_BASIC_1 = dcJsonTable.getInt(TableName, v, nameof(PARAM_BASIC_1));
        PARAM_BASIC_2 = dcJsonTable.getInt(TableName, v, nameof(PARAM_BASIC_2));

        POSITION = dcJsonTable.getInt(TableName, v, nameof(POSITION));

        STAT_01 = dcJsonTable.getInt(TableName, v, nameof(STAT_01));
        STAT_02 = dcJsonTable.getInt(TableName, v, nameof(STAT_02));

        POS = dcJsonTable.getInt(TableName, v, nameof(POS));

        UNLOCK_TYPE = dcJsonTable.getInt(TableName, v, nameof(UNLOCK_TYPE));
        UNLOCK_PARAM = dcJsonTable.getInt(TableName, v, nameof(UNLOCK_PARAM));
    }

    public static int GetSuccessRate(int id)
    {
        var data = Get(id);
        switch (id)
        {
            case 24:
                return data.PARAM_BASIC_2;
            case 25:
                return data.PARAM_BASIC_2;
            case 30:
                return data.PARAM_BASIC_2;
            case 31:
                return data.PARAM_BASIC_2;
            case 32:
                return data.PARAM_BASIC_2;
        }

        return data.PARAM_BASIC_2;
    }
}