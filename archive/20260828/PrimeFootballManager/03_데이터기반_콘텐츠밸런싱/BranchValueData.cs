using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BranchValueEventType
{
    Goal = 1,
    RedCard = 2,
    YellowCard = 3,
    PenaltyKick = 4,
    FreeKick = 5,
    CornerKick = 6,
}

public class BranchValueData : IDataBase<BranchValueData>, IData
{
    public string TableName => "BranchValueData";
    public string KeyName => "ID";

    public int ID;
    public int BRANCH;
    public int SHOOTING_BRANCH;
    public int CHAIN_TYPE;
    public int TEAM;        // 1 : Home, 2: Away


    public static BranchValueData Get(int key)
    {
        return list.Find(x => x.ID == key);
    }

    /*public static int GetHighlightIndex(int successIndex, CHAINTYPE type, bool ishomeTeam, int shootType)
    {
        if (successIndex == 5)
        {
            return ishomeTeam ? 28 : 27;
        }
        else if (successIndex == 4)
        {
            switch (type)
            {
                case CHAINTYPE.None:
                    break;
                case CHAINTYPE.Normal:
                    if (shootType == 1)
                    {
                        return ishomeTeam ? 19 : 13;
                    }
                    else
                    {
                        return ishomeTeam ? 16 : 9;
                    }
                case CHAINTYPE.CornerKick:
                    if (shootType == 1)
                    {
                        return ishomeTeam ? 20 : 14;
                    }
                    else
                    {
                        return ishomeTeam ? 17 : 10;
                    }
                case CHAINTYPE.FreeKick:
                    if (shootType == 1)
                    {
                        return ishomeTeam ? 21 : 15;
                    }
                    else
                    {
                        return ishomeTeam ? 18 : 11;
                    }
                case CHAINTYPE.PenaltyKick:
                    return ishomeTeam ? 23 : 22;
                case CHAINTYPE.Skill:
                    break;
                default:
                    break;
            }
        }
        else
        {
            if (successIndex == 0)
            {
                return ishomeTeam ? 2 : 1;
            }
            else if (successIndex == 1)
            {
                return ishomeTeam ? 4 : 3;
            }
            else if (successIndex == 2)
            {
                return ishomeTeam ? 6 : 5;
            }
            else if (successIndex == 3)
            {
                return ishomeTeam ? 8 : 7;
            }
        }

        return 0;
    }
    */
    public static int GetHighlightIndex(int branchCount, int successPoint, CHAINTYPE type, bool isHomeTeam)
    {
        // 0 1 Corner True
        bool isGoal = branchCount == successPoint;
        bool isShooting = (branchCount - 1) <= successPoint;
        int team = isHomeTeam ? 1 : 2;
        int ChainType = (int)type;
        int branch = successPoint + 1;

        if (isShooting)
        {
            if(isGoal)
            {
                return isHomeTeam ? 28 : 27;
            }

            if (list.Find(x => x.BRANCH == 0 && x.CHAIN_TYPE == ChainType && x.TEAM == team) == null)
            { 
                Debug.Log($"BranchValueData GetHighlightIndex Error : {branchCount}, {successPoint}, {type}, {isHomeTeam}");
            }

            return list.Find(x => x.BRANCH == 0 && x.CHAIN_TYPE == ChainType && x.TEAM == team).ID;
        }
        else
        {
            try
            {
                return list.Find(x => x.BRANCH == branch && x.CHAIN_TYPE == ChainType && x.TEAM == team).ID;

            }
            catch (Exception ex)
            {
                Debug.LogError(ex);
            }
        }
        return 0;
    }

    public void LoadData(string v)
    {
        ID = int.Parse(v);
        BRANCH = dcJsonTable.getInt(TableName, v, nameof(BRANCH));
        SHOOTING_BRANCH = dcJsonTable.getInt(TableName, v, nameof(SHOOTING_BRANCH));
        CHAIN_TYPE = dcJsonTable.getInt(TableName, v, nameof(CHAIN_TYPE));
        TEAM = dcJsonTable.getInt(TableName, v, nameof(TEAM));
    }
}
