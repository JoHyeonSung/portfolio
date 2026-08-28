using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DecidePatternBranchData
{
    public static float GetPercentage(int statDif, int branchCount, int branchIndex)
    {
        switch (branchCount)
        {
            case 2:
                return DecidePatternBranch2Data.list.Find(x => x.STAT_DIF == statDif).Branches[branchIndex];
            case 3:
                return DecidePatternBranch3Data.list.Find(x => x.STAT_DIF == statDif).Branches[branchIndex];
            case 4:
                return DecidePatternBranch4Data.list.Find(x => x.STAT_DIF == statDif).Branches[branchIndex];
            case 5:
                return DecidePatternBranch5Data.list.Find(x => x.STAT_DIF == statDif).Branches[branchIndex];
        }

        return 0f;
    }

    public static void Load()
    {
        DecidePatternBranch1Data.Load();
        DecidePatternBranch2Data.Load();
        DecidePatternBranch3Data.Load();
        DecidePatternBranch4Data.Load();
        DecidePatternBranch5Data.Load();
    }
}

public class DecidePatternBranch2Data : IDataBase<DecidePatternBranch2Data>, IData
{
    public string TableName => "DecidePatternBranch2Data";

    public string KeyName => "STAT_DIF";

    public int STAT_DIF;
    public float BRANCH1;
    public float BRANCH2;

    public float[] Branches;

    public void LoadData(string v)
    {

        STAT_DIF = int.Parse(v);
        BRANCH1 = dcJsonTable.getInt(TableName, v, "BRANCH1", 0) / 100f;
        BRANCH2 = dcJsonTable.getInt(TableName, v, "BRANCH2", 0) / 100f;

        Branches = new float[] { BRANCH1, BRANCH2 };
    }
}

public class DecidePatternBranch3Data : IDataBase<DecidePatternBranch3Data>, IData
{
    public string TableName => "DecidePatternBranch3Data";

    public string KeyName => "STAT_DIF";

    public int STAT_DIF;
    public float BRANCH1;
    public float BRANCH2;
    public float BRANCH3;

    public float[] Branches;

    public void LoadData(string v)
    {
        STAT_DIF = int.Parse(v);
        BRANCH1 = dcJsonTable.getInt(TableName, v, "BRANCH1", 0) / 100f;
        BRANCH2 = dcJsonTable.getInt(TableName, v, "BRANCH2", 0) / 100f;
        BRANCH3 = dcJsonTable.getInt(TableName, v, "BRANCH3", 0) / 100f;

        Branches = new float[] { BRANCH1, BRANCH2, BRANCH3 };
    }
}

public class DecidePatternBranch4Data : IDataBase<DecidePatternBranch4Data>, IData
{
    public string TableName => "DecidePatternBranch4Data";

    public string KeyName => "STAT_DIF";

    public int STAT_DIF;
    public float BRANCH1;
    public float BRANCH2;
    public float BRANCH3;
    public float BRANCH4;

    public float[] Branches;

    public void LoadData(string v)
    {
        STAT_DIF = int.Parse(v);
        BRANCH1 = dcJsonTable.getInt(TableName, v, "BRANCH1", 0) / 100f;
        BRANCH2 = dcJsonTable.getInt(TableName, v, "BRANCH2", 0) / 100f;
        BRANCH3 = dcJsonTable.getInt(TableName, v, "BRANCH3", 0) / 100f;
        BRANCH4 = dcJsonTable.getInt(TableName, v, "BRANCH4", 0) / 100f;

        Branches = new float[] { BRANCH1, BRANCH2, BRANCH3, BRANCH4 };
    }
}

public class DecidePatternBranch5Data : IDataBase<DecidePatternBranch5Data>, IData
{
    public string TableName => "DecidePatternBranch5Data";

    public string KeyName => "STAT_DIF";

    public int STAT_DIF;
    public float BRANCH1;
    public float BRANCH2;
    public float BRANCH3;
    public float BRANCH4;
    public float BRANCH5;

    public float[] Branches;

    public void LoadData(string v)
    {
        STAT_DIF = int.Parse(v);
        BRANCH1 = dcJsonTable.getInt(TableName, v, "BRANCH1", 0) / 100f;
        BRANCH2 = dcJsonTable.getInt(TableName, v, "BRANCH2", 0) / 100f;
        BRANCH3 = dcJsonTable.getInt(TableName, v, "BRANCH3", 0) / 100f;
        BRANCH4 = dcJsonTable.getInt(TableName, v, "BRANCH4", 0) / 100f;
        BRANCH5 = dcJsonTable.getInt(TableName, v, "BRANCH5", 0) / 100f;

        Branches = new float[] { BRANCH1, BRANCH2, BRANCH3, BRANCH4, BRANCH5 };
    }
}

/// <summary>
/// 1개의 Branch만 존재하는 데이터
/// 세트피스 데이터
/// </summary>
public class DecidePatternBranch1Data : IDataBase<DecidePatternBranch1Data>, IData
{
    public string TableName => "DecidePatternBranch1Data";
    public string KeyName => "STAT_DIF";
    public int STAT_DIF;
    public float FREE;
    public float CORNER;
    public float PK;
    public void LoadData(string v)
    {
        STAT_DIF = int.Parse(v);
        FREE = dcJsonTable.getInt(TableName, v, "FREE", 0) / 100f;
        CORNER = dcJsonTable.getInt(TableName, v, "CORNER", 0) / 100f;
        PK = dcJsonTable.getInt(TableName, v, "PK", 0) / 100f;
    }
}