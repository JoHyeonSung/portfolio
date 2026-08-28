using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum SkillType
{
    None = 0,
    BuffAggressive = 1,
    BuffDefensive = 2,
    BuffActive = 3,
}


public class SkillData : IDataBase<SkillData>, IData
{
    public string TableName => "SkillData";
    public string KeyName => "ID";

    public int ID;
    public string SKILL_NAME;
    public int SKILL_TYPE;
    public int SKILL_CONDITION;
    public int SKILL_COUNT;
    public int ACTIVE_CHAIN_ID;
    public float ACTIVE_SUCCESS_RATE;
    public int BUFF_TIME;
    public int W_VALUE_ID;
    public string BUFF_STAT1;
    public int BUFF_TARGET1;
    public int STAT1_INCREASE;
    public string BUFF_STAT2;
    public int BUFF_TARGET2;
    public int STAT2_INCREASE;
    public string DES;
    /*
    public static SkillData Get(int key)
    {
        return list.Find(x => x.ID == key);
    }
    */

    public static bool IsPassive(int ID)
    {
        var data = list.Find(x => x.ID == ID);
        if (data.SKILL_TYPE == (int)SkillType.BuffAggressive || data.SKILL_TYPE == (int)SkillType.BuffDefensive)
        {
            return true;
        }
        return false;
    }

    public static string SkillNameLocalize(string skillName)
    {
        switch (skillName)
        {
            case "STAT_1": return "골 결정력";
            case "STAT_2": return "슛 파워";
            case "STAT_3": return "헤더";
            case "STAT_4": return "속력";
            case "STAT_5": return "드리블";
            case "STAT_6": return "패스";
            case "STAT_7": return "크로스";
            case "STAT_8": return "점프";
            case "STAT_9": return "수비";
            case "STAT_10": return "GK";

            default:
                return "";
        }
    }

    public void LoadData(string v)
    {
        ID = int.Parse(v);
        SKILL_NAME = dcJsonTable.getString(TableName, v, "SKILL_NAME", "");
        SKILL_TYPE = dcJsonTable.getInt(TableName, v, "SKILL_TYPE");
        SKILL_CONDITION = dcJsonTable.getInt(TableName, v, "SKILL_CONDITION");
        SKILL_COUNT = dcJsonTable.getInt(TableName, v, "SKILL_COUNT");
        ACTIVE_CHAIN_ID = dcJsonTable.getInt(TableName, v, "ACTIVE_CHAIN_ID");
        ACTIVE_SUCCESS_RATE = dcJsonTable.getFloat(TableName, v, "ACTIVE_SUCCESS_RATE");
        BUFF_TIME = dcJsonTable.getInt(TableName, v, "BUFF_TIME");
        W_VALUE_ID = dcJsonTable.getInt(TableName, v, "W_VALUE_ID");
        BUFF_STAT1 = dcJsonTable.getString(TableName, v, "BUFF_STAT1", "");
        BUFF_TARGET1 = dcJsonTable.getInt(TableName, v, "BUFF_TARGET1");
        STAT1_INCREASE = dcJsonTable.getInt(TableName, v, "STAT1_INCREASE");
        BUFF_STAT2 = dcJsonTable.getString(TableName, v, "BUFF_STAT2", "");
        BUFF_TARGET2 = dcJsonTable.getInt(TableName, v, "BUFF_TARGET2");
        STAT2_INCREASE = dcJsonTable.getInt(TableName, v, "STAT2_INCREASE");
        DES = dcJsonTable.getString(TableName, v, "DES", "");

    }

    public bool isBuffActive => SKILL_TYPE == (int)SkillType.BuffActive;
    public bool isBuffAggressive => SKILL_TYPE == (int)SkillType.BuffAggressive;
    public bool isBuffDefensive => SKILL_TYPE == (int)SkillType.BuffDefensive;
}