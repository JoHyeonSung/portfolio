using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;

public class SetPlayData : IDataBase<SetPlayData>, IData
{
    public string TableName => "SetplayData";
    public string KeyName => "ID";

    public int ID;
    public int FOOT_TYPE;
    public int FOOT_DEMERIT;
    public int CHAIN_TYPE;
    public int SHOOT_TYPE;
    public int DIR_TYPE;
    public int ATT1_STAT1;
    public int ATT1_STAT2;
    public int ATT2_POS;
    public int ATT2_STAT1;
    public int ATT2_STAT2;
    public int DEF1_STAT1;
    public int DEF1_STAT2;
    public int DEF2_POS;
    public int DEF2_STAT1;
    public int DEF2_STAT2;

    public static SetPlayData Get(int ID)
    {
        return list.FirstOrDefault(x => x.ID == ID);
    }

    public static SimulateChainInfos GetSimulateInfos(int ID)
    {
        SetPlayData data = Get(ID);
        if (data == null)
            return null;
        SimulateChainInfos infos = new SimulateChainInfos();
        
        infos.attacker1Stat1 = data.ATT1_STAT1;
        infos.attacker1Stat2 = data.ATT1_STAT2;
        infos.defender1Stat1 = data.DEF1_STAT1;
        infos.defender1Stat2 = data.DEF1_STAT2;
        infos.attacker2Stat1 = data.ATT2_STAT1;
        infos.attacker2Stat2 = data.ATT2_STAT2;
        infos.defender2Stat1 = data.DEF2_STAT1;
        infos.defender2Stat2 = data.DEF2_STAT2;

        return infos;
    }

    public void LoadData(string v)
    {
        ID = int.Parse(v);
        FOOT_TYPE = dcJsonTable.getInt(TableName, v, "FOOT_TYPE");
        FOOT_DEMERIT = dcJsonTable.getInt(TableName, v, "FOOT_DEMERIT");
        CHAIN_TYPE = dcJsonTable.getInt(TableName, v, "CHAIN_TYPE");
        SHOOT_TYPE = dcJsonTable.getInt(TableName, v, "SHOOT_TYPE");
        DIR_TYPE = dcJsonTable.getInt(TableName, v, "DIR_TYPE");
        ATT1_STAT1 = dcJsonTable.getInt(TableName, v, "ATT1_STAT1");
        ATT1_STAT2 = dcJsonTable.getInt(TableName, v, "ATT1_STAT2");
        ATT2_POS = dcJsonTable.getInt(TableName, v, "ATT2_POS");
        ATT2_STAT1 = dcJsonTable.getInt(TableName, v, "ATT2_STAT1");
        ATT2_STAT2 = dcJsonTable.getInt(TableName, v, "ATT2_STAT2");
        DEF1_STAT1 = dcJsonTable.getInt(TableName, v, "DEF1_STAT1");
        DEF1_STAT2 = dcJsonTable.getInt(TableName, v, "DEF1_STAT2");
        DEF2_POS = dcJsonTable.getInt(TableName, v, "DEF2_POS");
        DEF2_STAT1 = dcJsonTable.getInt(TableName, v, "DEF2_STAT1");
        DEF2_STAT2 = dcJsonTable.getInt(TableName, v, "DEF2_STAT2");
    }
}