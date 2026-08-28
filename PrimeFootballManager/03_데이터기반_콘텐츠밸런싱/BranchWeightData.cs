using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BranchWeightData : IDataBase<BranchWeightData>, IData
{
    public string TableName => "BranchWeightData";
    public string KeyName => "ID";

    public int ID;
    public float BRANCH_1;
    public float BRANCH_2;
    public float BRANCH_3;
    public float BRANCH_4;
    public float BRANCH_5;
    public float[] Branches = new float[5];

    public static BranchWeightData Get(int key)
    {
        return list.Find(x => x.ID == key);
    }

    public void LoadData(string v)
    {
        ID = int.Parse(v);
        BRANCH_1 = dcJsonTable.getFloat(TableName, v, "BRANCH_1");
        BRANCH_2 = dcJsonTable.getFloat(TableName, v, "BRANCH_2");
        BRANCH_3 = dcJsonTable.getFloat(TableName, v, "BRANCH_3");
        BRANCH_4 = dcJsonTable.getFloat(TableName, v, "BRANCH_4");
        BRANCH_5 = dcJsonTable.getFloat(TableName, v, "BRANCH_5");

        Branches[0] = BRANCH_1;
        Branches[1] = BRANCH_2;
        Branches[2] = BRANCH_3;
        Branches[3] = BRANCH_4;
        Branches[4] = BRANCH_5;
    }
}
