using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BranchTaticType
{
    None = 0,
    FirstHalfAggressive = 1,
    FirstHalfDefensive = 2,
    SecondHalfAggressive = 3,
    SecondHalfDefensive = 4,
}

[Serializable]
public class TacticBonus
{
    public int FirstHalfAggressiveType;
    public int FirstHalfDefensiveType;
    public int SecondHalfAggressiveType;
    public int SecondHalfDefensiveType;

    public int GetBranchType(bool isFirstHalf, bool isAway)
    {
        if (isFirstHalf)
        {
            return isAway ? FirstHalfDefensiveType : FirstHalfAggressiveType;
        }
        else
        {
            return isAway ? SecondHalfDefensiveType : SecondHalfAggressiveType;
        }
    }

    public float GetFirstHalfStaminaUse()
    {
        float attackUse = BranchTacticBonusData.Get(FirstHalfAggressiveType).STAMINA;
        float defenseUse = BranchTacticBonusData.Get(FirstHalfDefensiveType).STAMINA;

        return attackUse + defenseUse;
    }

    public float GetSecondHalfStaminaUse()
    {
        float attackUse = BranchTacticBonusData.Get(SecondHalfAggressiveType).STAMINA;
        float defenseUse = BranchTacticBonusData.Get(SecondHalfDefensiveType).STAMINA;
        return attackUse + defenseUse;
    }

    public TacticBonus()
    {
        this.FirstHalfAggressiveType = 0;
        this.FirstHalfDefensiveType = 0;
        this.SecondHalfAggressiveType = 0;
        this.SecondHalfDefensiveType = 0;
    }

    public TacticBonus(int firstHalfAggressiveType, int firstHalfDefensiveType, int secondHalfAggressiveType, int secondHalfDefensiveType)
    {
        this.FirstHalfAggressiveType = firstHalfAggressiveType;
        this.FirstHalfDefensiveType = firstHalfDefensiveType;
        this.SecondHalfAggressiveType = secondHalfAggressiveType;
        this.SecondHalfDefensiveType = secondHalfDefensiveType;
    }

    public TacticBonus Clone()
    {
        return new TacticBonus(FirstHalfAggressiveType, FirstHalfDefensiveType, SecondHalfAggressiveType, SecondHalfDefensiveType);
    }

    public static bool operator ==(TacticBonus a, TacticBonus b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return false;

        return a.FirstHalfAggressiveType == b.FirstHalfAggressiveType &&
               a.FirstHalfDefensiveType == b.FirstHalfDefensiveType &&
               a.SecondHalfAggressiveType == b.SecondHalfAggressiveType &&
               a.SecondHalfDefensiveType == b.SecondHalfDefensiveType;
    }

    public static bool operator !=(TacticBonus a, TacticBonus b)
    {
        return !(a == b);
    }

    public override bool Equals(object obj)
    {
        if (obj is TacticBonus)
        {
            return this == (TacticBonus)obj;
        }
        return false;
    }

    public override int GetHashCode()
    {
        return FirstHalfAggressiveType.GetHashCode() ^
               FirstHalfDefensiveType.GetHashCode() ^
               SecondHalfAggressiveType.GetHashCode() ^
               SecondHalfDefensiveType.GetHashCode();
    }
}


public class BranchTacticBonusData : IDataBase<BranchTacticBonusData>, IData
{
    public string TableName => "BranchTacticBonusData";
    public string KeyName => "ID";

    public int ID;
    public int TYPE;
    public int NUM;
    public int SHOOTING;
    public int PASS;
    public int DEFFENSE;
    public int GK;
    public float STAMINA;

    public List<int> TacticBonusIndexList = new List<int>() {2, 6, 9, 10 };
    public List<int> TacticBonusList = new List<int>();
    public Dictionary<int, int> TacticBonusPair = new Dictionary<int, int>();

    public static BranchTacticBonusData Get(int key)
    {
        return list.Find(x => x.ID == key);
    }

    public static BranchTacticBonusData Get(bool isFirstHalf, bool isAggrssive, int grade)
    {
        int id = 0;
        id += isFirstHalf ? 0 : 6;
        id += isAggrssive ? 0 : 3;
        id += grade;

        return Get(id);
    }

    public void LoadData(string v)
    {
        ID = int.Parse(v);
        TYPE = dcJsonTable.getInt(TableName, v, "TYPE");
        NUM = dcJsonTable.getInt(TableName, v, "NUM");

        SHOOTING = dcJsonTable.getInt(TableName, v, "SHOOTING");
        PASS = dcJsonTable.getInt(TableName, v, "PASS");
        DEFFENSE = dcJsonTable.getInt(TableName, v, "DEFENSE");
        GK = dcJsonTable.getInt(TableName, v, "GK");
        STAMINA = dcJsonTable.getInt(TableName, v, "STAMINA");

        TacticBonusList.Clear();
        TacticBonusList.Add(SHOOTING);
        TacticBonusList.Add(PASS);
        TacticBonusList.Add(DEFFENSE);
        TacticBonusList.Add(GK);

        TacticBonusPair.Clear();

        TacticBonusPair.Add(2, SHOOTING);
        TacticBonusPair.Add(6, PASS);
        TacticBonusPair.Add(9, DEFFENSE);
        TacticBonusPair.Add(10, GK);
    }
}
