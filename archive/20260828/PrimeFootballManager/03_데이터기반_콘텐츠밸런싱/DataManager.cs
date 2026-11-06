using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class DataManager : MonoSingleton<DataManager>
{
    public FormationType formationType;
    [Space]
    public Material[] AsianSkinMaterials;
    public Material[] BlackSkinMaterials;
    public Material[] WhiteSkinMaterials;
    public Material[] LatinSkinMaterials;

    private void Awake()
    {


        if(PlayerPrefs.HasKey("LoadTable") == true){
            PlayerPrefs.DeleteKey("LoadTable");
            return;
        }

        InitTables();
        dcUtil.SetAllTextWithLang(gameObject);
        // Load Data
        FormationData.Load();
        PlayerStatData.Load();
        ChainAppearWeightData.Load();
        ChainData.Load();
        ChainData.LoadTurn();
        ChainNameData.Load();
        ShiftData.Load();
        //BranchWeightData.Load();
        FormationCombatData.Load();
        BranchTacticBonusData.Load();
        TeamStadiumData.Load();
        TeamData.Load();
        SkillTypeData.Load();
        SkillActiveData.Load();
        SkillPassiveData.Load();
        PositionOVRData.Load();
        ChainSeqData.Load();
        ChainVoiceData.Load();
        PlayerLevelData.Load();
        FormationTextData.Load();
        FormationPositionValue.Load();
        var penalties = ChainData.Get(CHAINTYPE.PenaltyKick);


        PlayerStatData playerStatData = new PlayerStatData();
    }


    [ContextMenu("GetFormationData")]
    public void GetFormationData()
    {
        var temp = FormationData.Get((int)formationType);

        Debug.Log(temp.Name);
        string positionString = "";
        for (int i = 0; i < temp.Positions.Count; i++)
        {
            
            positionString += temp.Positions[i] + " ";
        }
        Debug.Log(positionString);
    }

    public void GetFormationData(int a)
    {
        var temp = FormationData.Get(a);

        Debug.Log(temp.Name);
        Debug.Log(temp.Positions);
    }

    public void GetChainData(int a)
    {
        var temp = ChainData.Get(a);

        //Debug.Log(temp.CHAIN_NAME);
    }

    public void GetChainAppearWeightData(int a)
    {
        var temp = ChainAppearWeightData.Get(a);

        Debug.Log(temp.TYPE_DES);
    }


    /// <summary>
    /// 타이틀이 생기면, 옮겨주시길 바랍니다.
    /// </summary>
    public void InitTables()
    {
        dcJsonTable.loadFromFile("LanguageTable/Main_Lang", "Main_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/Ingame_Lang", "Ingame_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/Team_Lang", "Team_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/Account_Lang", "Account_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/Common_Lang", "Common_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/OS_error_Lang", "OS_error_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/Tuto_Lang", "Tuto_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/Rank_Lang", "Rank_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/Shop_Lang", "Shop_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/Skill_Lang", "Skill_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/Option_Lang", "Option_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/PlayerName_Lang", "PlayerName_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/PlayerCountry_Lang", "PlayerCountry_Lang", "NAME");
        dcJsonTable.loadFromFile("Table/Player", "Player", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/ChainName_Lang", "ChainName_Lang", "NAME");
        dcJsonTable.loadFromFile("LanguageTable/Mission_Lang", "Mission_Lang", "NAME");
    }
}
