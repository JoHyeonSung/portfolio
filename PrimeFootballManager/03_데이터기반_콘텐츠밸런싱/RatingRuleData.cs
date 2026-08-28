using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RatingRuleData : IDataBase<RatingRuleData>, IData
{
    public enum RatingRuleType
    {
        Goal_Total = 1,
        Goal_Player,
        Assist_Player,
        PassOrDribble_Player,
        Deffense_Player,
        YellowCard_Player,
        LoseGoal_Total
    }

    public string TableName => "RatingRuleData";

    public string KeyName => "ID";

    public int ID;
    public int TYPE;
    public float ATT_MIN;
    public float ATT_MAX;
    public float MID_MIN;
    public float MID_MAX;
    public float DEF_MIN;
    public float DEF_MAX;
    public float GK_MIN;
    public float GK_MAX;

    public static RatingRuleData Get(int key)
    {
        return list.Find(x => x.ID == key);
    }

    public static float GetRating(int key, int ratingType)
    {
        RatingRuleData data = Get(key);
        if (data == null)
            return 0;
        switch ((RatingRuleType)ratingType)
        {
            case RatingRuleType.Goal_Total:
                return Random.Range(data.ATT_MIN, data.ATT_MAX);
            case RatingRuleType.Goal_Player:
                return Random.Range(data.ATT_MIN, data.ATT_MAX);
            case RatingRuleType.Assist_Player:
                return Random.Range(data.MID_MIN, data.MID_MAX);
            case RatingRuleType.PassOrDribble_Player:
                return Random.Range(data.MID_MIN, data.MID_MAX);
            case RatingRuleType.Deffense_Player:
                return Random.Range(data.DEF_MIN, data.DEF_MAX);
            case RatingRuleType.YellowCard_Player:
                return Random.Range(data.DEF_MIN, data.DEF_MAX);
            case RatingRuleType.LoseGoal_Total:
                return Random.Range(data.GK_MIN, data.GK_MAX);
        }
        return 0;
    }

    public void LoadData(string v)
    {
        ID = int.Parse(v);
        TYPE = dcJsonTable.getInt(TableName, v, "TYPE", 0);
        ATT_MIN = dcJsonTable.getFloat(TableName, v, "ATT_MIN", 0);
        ATT_MAX = dcJsonTable.getFloat(TableName, v, "ATT_MAX", 0);
        MID_MIN = dcJsonTable.getFloat(TableName, v, "MID_MIN", 0);
        MID_MAX = dcJsonTable.getFloat(TableName, v, "MID_MAX", 0);
        DEF_MIN = dcJsonTable.getFloat(TableName, v, "DEF_MIN", 0);
        DEF_MAX = dcJsonTable.getFloat(TableName, v, "DEF_MAX", 0);
        GK_MIN = dcJsonTable.getFloat(TableName, v, "GK_MIN", 0);
        GK_MAX = dcJsonTable.getFloat(TableName, v, "GK_MAX", 0);
    }
}
