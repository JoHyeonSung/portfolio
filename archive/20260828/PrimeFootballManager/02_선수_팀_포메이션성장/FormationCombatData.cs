using Newtonsoft.Json;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FormationCombatData : IDataBase<FormationCombatData>, IData
{
    /* "ID": "1",
      "NAME": "433",
      "UNLOCK_LV": "1",
      "STEMINA_USE": "1",
      "STEMINA_GK": "20",
      "STEMINA_DEF": "20",
      "STEMINA_MID": "20",
      "STEMINA_ATT": "20",
      "STRONG_1": "3",
      "STRONG_2": "4",
      "STRONG_3": "6",
      "STRONG_4": "10",
      "BUFF_STAT": "4",
      "BUFF_POINT": "2",
      "WEAK_1": "2",
      "WEAK_2": "7",
      "WEAK_3": "8",
      "WEAK_4": "5",
      "DEBUFF_STAT": "9",
      "DEBUFF_POINT": "2"
     * */

    public int ID;
    public string NAME;
    public int UNLOCK_LV;
    public float STEMINA_USE;
    public int STEMINA_GK;
    public int STEMINA_DEF;
    public int STEMINA_MID;
    public int STEMINA_ATT;
    public int STRONG_1;
    public int STRONG_2;
    public int STRONG_3;
    public int STRONG_4;
    public int BUFF_STAT;
    public int BUFF_POINT;
    public int WEAK_1;
    public int WEAK_2;
    public int WEAK_3;
    public int WEAK_4;
    public int DEBUFF_STAT;
    public int DEBUFF_POINT;

    public List<int> StrongList = new List<int>();
    public List<int> WeakList = new List<int>();


    public string TableName => "FormationCombatData";
    public string KeyName => "ID";

    public static FormationCombatData Get(int key)
    {
        return list.Find(x => x.ID == key);
    }

    public static FormationCombatData Get(FormationType type)
    {
        return list.Find(list => list.ID == (int)type);
    }

    public (int stat, int point) GetDeBuffStat(FormationType oppType)
    {
        foreach (var week in WeakList)
        {
            if (week == (int)oppType)
            {
                return (DEBUFF_STAT, DEBUFF_POINT);
            }
        }

        return (-1, -1);
    }

    public (int stat, int point) GetBuffStat(FormationType oppType)
    {
        foreach (var strong in StrongList)
        {
            if (strong == (int)oppType)
            {
                return (BUFF_STAT, BUFF_POINT);
            }
        }
        foreach (var weak in WeakList)
        {
            if (weak == (int)oppType)
            {
                return (DEBUFF_STAT, -DEBUFF_POINT);
            }
        }

        return (-1, -1);
    }

    public void LoadData(string v)
    {
        ID = int.Parse(v);
        NAME = dcJsonTable.getString(TableName, v, "NAME", "");
        UNLOCK_LV = dcJsonTable.getInt(TableName, v, "UNLOCK_LV", 0);
        STEMINA_USE = dcJsonTable.getInt(TableName, v, "STEMINA_USE", 0);
        STEMINA_GK = dcJsonTable.getInt(TableName, v, "STEMINA_GK", 0);
        STEMINA_DEF = dcJsonTable.getInt(TableName, v, "STEMINA_DEF", 0);
        STEMINA_MID = dcJsonTable.getInt(TableName, v, "STEMINA_MID", 0);
        STEMINA_ATT = dcJsonTable.getInt(TableName, v, "STEMINA_ATT", 0);
        STRONG_1 = dcJsonTable.getInt(TableName, v, "STRONG_1", 0);
        STRONG_2 = dcJsonTable.getInt(TableName, v, "STRONG_2", 0);
        STRONG_3 = dcJsonTable.getInt(TableName, v, "STRONG_3", 0);
        STRONG_4 = dcJsonTable.getInt(TableName, v, "STRONG_4", 0);
        BUFF_STAT = dcJsonTable.getInt(TableName, v, "BUFF_STAT", 0);
        BUFF_POINT = dcJsonTable.getInt(TableName, v, "BUFF_POINT", 0);
        WEAK_1 = dcJsonTable.getInt(TableName, v, "WEAK_1", 0);
        WEAK_2 = dcJsonTable.getInt(TableName, v, "WEAK_2", 0);
        WEAK_3 = dcJsonTable.getInt(TableName, v, "WEAK_3", 0);
        WEAK_4 = dcJsonTable.getInt(TableName, v, "WEAK_4", 0);
        DEBUFF_STAT = dcJsonTable.getInt(TableName, v, "DEBUFF_STAT", 0);
        DEBUFF_POINT = dcJsonTable.getInt(TableName, v, "DEBUFF_POINT", 0);

        StrongList.Clear();
        StrongList.Add(STRONG_1);
        StrongList.Add(STRONG_2);
        StrongList.Add(STRONG_3);
        StrongList.Add(STRONG_4);

        WeakList.Clear();
        WeakList.Add(WEAK_1);
        WeakList.Add(WEAK_2);
        WeakList.Add(WEAK_3);
        WeakList.Add(WEAK_4);
    }
}
