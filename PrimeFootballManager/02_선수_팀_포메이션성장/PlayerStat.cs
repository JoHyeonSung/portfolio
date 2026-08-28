using UnityEngine;
using System.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;

[System.Serializable]
public class PlayerStatData
{
    public static Dictionary<int, PlayerStatData> playerStats = new Dictionary<int, PlayerStatData>();

    private string playerLocalizeName = "";

    public string PlayerLocalizeName
    {
        get
        {
            if (playerLocalizeName == "")
            {
                playerLocalizeName = dcJsonTable.getLocalData("Player", NameLocalize);
            }
            return playerLocalizeName;
        }
    }
    public string PlayerSkillLocalizeName => dcJsonTable.getLocalData("Skill_Lang", SkillNameKey);

    public string PlayerSkillLocalizeNameByGrade(int grade)
    {
        if (grade == 0)
            return PlayerSkillLocalizeName;
        return dcJsonTable.getLocalData("Skill_Lang", $"{SkillNameKey}_{(grade + 1)}");
    }
    public Player player = null;

    public int ID;
    public int SEASON;
    public int GRADE;
    public int SALARY_CAP;
    public int POSITION;
    public int POSITION_DEFAULT;
    public int FOOT;
    public int A_SKILL;
    public int P_SKILL;
    public int OVERALL;
    public int STAT_1;
    public int STAT_1_MAX;
    public int STAT_2;
    public int STAT_2_MAX;
    public int STAT_3;
    public int STAT_3_MAX;
    public int STAT_4;
    public int STAT_4_MAX;
    public int STAT_5;
    public int STAT_5_MAX;
    public int STAT_6;
    public int STAT_6_MAX;
    public int STAT_7;
    public int STAT_7_MAX;
    public int STAT_8;
    public int STAT_8_MAX;
    public int STAT_9;
    public int STAT_9_MAX;
    public int STAT_10;
    public int STAT_10_MAX;
    public int STAT_11;
    public int PRICE;
    public int HEIGHT;
    public int WEIGHT;
    public int AGE;
    public int NATIONALITY;
    public int BACK_NUM;
    public int TYPE_HEIGHT;
    public int TYPE_RACE;
    public int TYPE_SKIN;
    public int TYPE_HEAD;
    public int TYPE_FACE;
    public int TYPE_MOUSE;
    public int TYPE_HAIR;
    public int TYPE_BEARD;
    public int TYPE_GLASS;
    public int TYPE_SHOES;
    public int TYPE_SOCKS;

    public string TableName => "PlayerStat";

    public string KeyName => "ID";

    public int Stat_1 => (player != null ? (int)(STAT_1 * player.ConditionFactor()) : STAT_1) + (player != null ? player.statIncrement_1 : 0) + (player != null ? player.serverStatIncrement_1 : 0);
    public int Stat_2 => (player != null ? (int)(STAT_2 * player.ConditionFactor()) : STAT_2) + (player != null ? player.statIncrement_2 : 0) + (player != null ? player.serverStatIncrement_2 : 0);
    public int Stat_3 => (player != null ? (int)(STAT_3 * player.ConditionFactor()) : STAT_3) + (player != null ? player.statIncrement_3 : 0) + (player != null ? player.serverStatIncrement_3 : 0);
    public int Stat_4 => (player != null ? (int)(STAT_4 * player.ConditionFactor()) : STAT_4) + (player != null ? player.statIncrement_4 : 0) + (player != null ? player.serverStatIncrement_4 : 0);
    public int Stat_5 => (player != null ? (int)(STAT_5 * player.ConditionFactor()) : STAT_5) + (player != null ? player.statIncrement_5 : 0) + (player != null ? player.serverStatIncrement_5 : 0);
    public int Stat_6 => (player != null ? (int)(STAT_6 * player.ConditionFactor()) : STAT_6) + (player != null ? player.statIncrement_6 : 0) + (player != null ? player.serverStatIncrement_6 : 0);
    public int Stat_7 => (player != null ? (int)(STAT_7 * player.ConditionFactor()) : STAT_7) + (player != null ? player.statIncrement_7 : 0) + (player != null ? player.serverStatIncrement_7 : 0);
    public int Stat_8 => (player != null ? (int)(STAT_8 * player.ConditionFactor()) : STAT_8) + (player != null ? player.statIncrement_8 : 0) + (player != null ? player.serverStatIncrement_8 : 0);
    public int Stat_9 => (player != null ? (int)(STAT_9 * player.ConditionFactor()) : STAT_9) + (player != null ? player.statIncrement_9 : 0) + (player != null ? player.serverStatIncrement_9 : 0);
    public int Stat_10 => (player != null ? (int)(STAT_10 * player.ConditionFactor()) : STAT_10) + (player != null ? player.statIncrement_10 : 0) + (player != null ? player.serverStatIncrement_10 : 0);
    public int Stat_11 => (player != null ? (int)(STAT_11 * player.ConditionFactor()) : STAT_11) + (player != null ? player.statIncrement_11 : 0) + (player != null ? player.serverStatIncrement_11 : 0);

    public bool HasYellow = false;
    public bool HasRed = false;

    public int UseStamina = 0;

    public int S_SKILL => A_SKILL == 0 ? P_SKILL : A_SKILL;

    public PlayerMatchResult PlayerMatchResult = new PlayerMatchResult();

    public bool IsSkillActice => A_SKILL != 0;
    public bool HasSkill => A_SKILL != 0 || P_SKILL != 0;

    public string SkillNameKey => "ID_SKILL_" + (IsSkillActice ? "ACTIVE" : "PASSIVE") + "_"
        + S_SKILL.ToString("D3");
    //ID_SKILL_ACTIVE_009

    public string NameLocalize => "PLAYER_" + ID;

    public float MatchRating { get => PlayerMatchResult.matchRating; set => PlayerMatchResult.matchRating = value; }

    public static void Load()
    {
        string TableName = "PlayerStat";
        string KeyName = "ID";
        dcJsonTable.loadFromFile($"Table/{TableName}", TableName, KeyName);
    }

    public static string GetPlayerLocalizeName(int id)
    {
        return dcJsonTable.getLocalData("Player", "PLAYER_" + id);
    }


    public static async Task LoadAsync(SynchronizationContext unityContext)
    {
        await Task.Run(() =>
        {
            // 파일에서 데이터를 읽어오는 무거운 작업 처리
            string tableName = "PlayerStat";
            string keyName = "ID";

            // 실제 파일 로딩을 수행하는 부분

            // 메인 스레드에서 Unity API에 접근하여 데이터를 처리하도록 전달
            unityContext.Post(_ =>
            {
                Debug.Log($"{tableName} Load Start at {Time.time}");

                dcJsonTable.loadFromFile($"Table/{tableName}", tableName, keyName);


                Debug.Log($"{tableName} Load Done.");
            }, null);
        });
    }

    /// <summary>
    /// 플레이어 썸네일, 현재는 Property 에 있는 임시 Thumbnail 을 사용한다.
    /// </summary>
    public Sprite PlayerThumb => GameInfo.Property.playerTempThumb;

    public static int GetBuffIndex(string buffName)
    {
        switch (buffName)
        {
            case "STAT_1": return 1;
            case "STAT_2": return 2;
            case "STAT_3": return 3;
            case "STAT_4": return 4;
            case "STAT_5": return 5;
            case "STAT_6": return 6;
            case "STAT_7": return 7;
            case "STAT_8": return 8;
            case "STAT_9": return 9;
            case "STAT_10": return 10;
            case "STAT_11": return 11;

            default:
                break;
        }
        return 0;
    }

    public void SetBuffIncrement(string buffName, int value)
    {
        switch (buffName)
        {
            case "STAT_1": player.statIncrement_1 = value; break;
            case "STAT_2": player.statIncrement_2 = value; break;
            case "STAT_3": player.statIncrement_3 = value; break;
            case "STAT_4": player.statIncrement_4 = value; break;
            case "STAT_5": player.statIncrement_5 = value; break;
            case "STAT_6": player.statIncrement_6 = value; break;
            case "STAT_7": player.statIncrement_7 = value; break;
            case "STAT_8": player.statIncrement_8 = value; break;
            case "STAT_9": player.statIncrement_9 = value; break;
            case "STAT_10": player.statIncrement_10 = value; break;
            case "STAT_11": player.statIncrement_11 = value; break;
            case "STAT_12":
                {
                    // 전체 increment
                    player.statIncrement_1 = value;
                    player.statIncrement_2 = value;
                    player.statIncrement_3 = value;
                    player.statIncrement_4 = value;
                    player.statIncrement_5 = value;
                    player.statIncrement_6 = value;
                    player.statIncrement_7 = value;
                    player.statIncrement_8 = value;
                    player.statIncrement_9 = value;
                    player.statIncrement_10 = value;
                    player.statIncrement_11 = value;
                }
                break;
            default:
                break;
        }
    }

    public int GetBuffStat(int index)
    {
        switch (index)
        {
            case 1: return player.statIncrement_1;
            case 2: return player.statIncrement_2;
            case 3: return player.statIncrement_3;
            case 4: return player.statIncrement_4;
            case 5: return player.statIncrement_5;
            case 6: return player.statIncrement_6;
            case 7: return player.statIncrement_7;
            case 8: return player.statIncrement_8;
            case 9: return player.statIncrement_9;
            case 10: return player.statIncrement_10;
            case 11: return player.statIncrement_11;
            default:
                return 0;
        }
    }

    public void SetBuffIncrement(int index, int value)
    {
        switch (index)
        {
            case 1: player.statIncrement_1 += value; break;
            case 2: player.statIncrement_2 += value; break;
            case 3: player.statIncrement_3 += value; break;
            case 4: player.statIncrement_4 += value; break;
            case 5: player.statIncrement_5 += value; break;
            case 6: player.statIncrement_6 += value; break;
            case 7: player.statIncrement_7 += value; break;
            case 8: player.statIncrement_8 += value; break;
            case 9: player.statIncrement_9 += value; break;
            case 10: player.statIncrement_10 += value; break;
            case 11: player.statIncrement_11 += value; break;
            case 12: // 전체 increment
                player.statIncrement_1 += value;
                player.statIncrement_2 += value;
                player.statIncrement_3 += value;
                player.statIncrement_4 += value;
                player.statIncrement_5 += value;
                player.statIncrement_6 += value;
                player.statIncrement_7 += value;
                player.statIncrement_8 += value;
                player.statIncrement_9 += value;
                player.statIncrement_10 += value;
                break;
            default:
                break;
        }
    }

    public void InitBuffIncrement()
    {
        player.statIncrement_1 = 0;
        player.statIncrement_2 = 0;
        player.statIncrement_3 = 0;
        player.statIncrement_4 = 0;
        player.statIncrement_5 = 0;
        player.statIncrement_6 = 0;
        player.statIncrement_7 = 0;
        player.statIncrement_8 = 0;
        player.statIncrement_9 = 0;
        player.statIncrement_10 = 0;
        player.statIncrement_11 = 0;
    }

    public void InitPlayerMatchResult()
    {
        PlayerMatchResult.Reset();
    }

    public void LoadServerStat(int id, bool isAway)
    {
        if (id == 0)
            return;

        if (TurnManager.Instance.isTurnTest)
            return;

        BF.Data.LeagueOpponentInfo oppInfo = GameInfo.Instance.OppInfo;

        if (isAway && oppInfo == null)
            return;

        BF.Data.Player playerData = isAway ? oppInfo.Get(id) : BF.Data.PlayerList.Get(id);

        //Assert.IsNotNull(playerData, $"{id} 아이디값이 잘못됐습니다");

        int staminaBuff = 0;
        if (isAway)
        {
            staminaBuff = oppInfo.staminaBuff;

            if (oppInfo.home != BF.Data.HomeAway.Home)
            {
                staminaBuff += oppInfo.stadiumBonus.GetStaminaBonus(playerData.stat.POSITION_DEFAULT);
            }
        }
        else
        {
            if (oppInfo.home == BF.Data.HomeAway.Home)
            {
                staminaBuff = playerData.GetStatBuff(11);
            }
            else
            {
                staminaBuff = BF.Data.Built.GetStaminaBonus();
            }
        }

        player.serverStatIncrement_1 = playerData.GetStatBuff(1);
        player.serverStatIncrement_2 = playerData.GetStatBuff(2);
        player.serverStatIncrement_3 = playerData.GetStatBuff(3);
        player.serverStatIncrement_4 = playerData.GetStatBuff(4);
        player.serverStatIncrement_5 = playerData.GetStatBuff(5);
        player.serverStatIncrement_6 = playerData.GetStatBuff(6);
        player.serverStatIncrement_7 = playerData.GetStatBuff(7);
        player.serverStatIncrement_8 = playerData.GetStatBuff(8);
        player.serverStatIncrement_9 = playerData.GetStatBuff(9);
        player.serverStatIncrement_10 = playerData.GetStatBuff(10);
        player.serverStatIncrement_11 = staminaBuff;
#if UNITY_EDITOR
        var logBuilder = new System.Text.StringBuilder();
        logBuilder.AppendLine($"Player Stat Log - {(isAway ? "Away" : "Home")}");
        logBuilder.AppendLine($"Player Name: {playerData.stat.PlayerLocalizeName}");
        logBuilder.AppendLine("Detailed Stat Breakdown:");

        for (int i = 1; i <= 11; i++)
        {
            int incrementStat = playerData.GetIncrementStat(i);
            int equipStat = playerData.GetEquipStat(i);
            int stadiumStat = playerData.stadiumBonus?.GetMainStatBonus(playerData, i) ?? 0;

            int staminaStat = (i != 11) ? 0 : (isAway
                ? (oppInfo.staminaBuff + (oppInfo.home == BF.Data.HomeAway.Home
                ? oppInfo.stadiumBonus.GetStaminaBonus(playerData.stat.POSITION_DEFAULT) : 0))
                : (BF.Data.Built.GetStaminaBonus() +
                (playerData.stadiumBonus?.GetStaminaBonus(playerData.stat.POSITION_DEFAULT) ?? 0)));

            logBuilder.AppendLine($"Stat {i}:");
            logBuilder.AppendLine($"Increment Stat: {incrementStat}");
            logBuilder.AppendLine($"Equipment Stat: {equipStat}");
            logBuilder.AppendLine($"Stadium Stat: {stadiumStat}");
            logBuilder.AppendLine($"Stamina Stat: {staminaStat}");
        }

        dcUtil.Log(logBuilder.ToString());
#endif // UNITY_EDITOR
    }

    public void Load(int _ID)
    {
        if (dcJsonTable.getTableSize(TableName) == 0)
            Load();

        ID = _ID;
        SEASON = dcJsonTable.getInt(TableName, ID.ToString(), nameof(SEASON));
        GRADE = dcJsonTable.getInt(TableName, ID.ToString(), nameof(GRADE));
        SALARY_CAP = dcJsonTable.getInt(TableName, ID.ToString(), nameof(SALARY_CAP));
        POSITION = dcJsonTable.getInt(TableName, ID.ToString(), nameof(POSITION));
        POSITION_DEFAULT = dcJsonTable.getInt(TableName, ID.ToString(), nameof(POSITION_DEFAULT));
        FOOT = dcJsonTable.getInt(TableName, ID.ToString(), nameof(FOOT));
        A_SKILL = dcJsonTable.getInt(TableName, ID.ToString(), nameof(A_SKILL));
        P_SKILL = dcJsonTable.getInt(TableName, ID.ToString(), nameof(P_SKILL));
        OVERALL = dcJsonTable.getInt(TableName, ID.ToString(), nameof(OVERALL));
        STAT_1 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_1));
        STAT_1_MAX = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_1_MAX));
        STAT_2 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_2));
        STAT_2_MAX = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_2_MAX));
        STAT_3 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_3));
        STAT_3_MAX = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_3_MAX));
        STAT_4 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_4));
        STAT_4_MAX = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_4_MAX));
        STAT_5 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_5));
        STAT_5_MAX = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_5_MAX));
        STAT_6 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_6));
        STAT_6_MAX = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_6_MAX));
        STAT_7 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_7));
        STAT_7_MAX = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_7_MAX));
        STAT_8 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_8));
        STAT_8_MAX = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_8_MAX));
        STAT_9 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_9));
        STAT_9_MAX = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_9_MAX));
        STAT_10 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_10));
        STAT_10_MAX = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_10_MAX));
        STAT_11 = dcJsonTable.getInt(TableName, ID.ToString(), nameof(STAT_11));
        PRICE = dcJsonTable.getInt(TableName, ID.ToString(), nameof(PRICE));
        HEIGHT = dcJsonTable.getInt(TableName, ID.ToString(), nameof(HEIGHT));
        WEIGHT = dcJsonTable.getInt(TableName, ID.ToString(), nameof(WEIGHT));
        AGE = dcJsonTable.getInt(TableName, ID.ToString(), nameof(AGE));
        NATIONALITY = dcJsonTable.getInt(TableName, ID.ToString(), nameof(NATIONALITY));
        BACK_NUM = dcJsonTable.getInt(TableName, ID.ToString(), nameof(BACK_NUM));
        TYPE_HEIGHT = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_HEIGHT));
        TYPE_RACE = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_RACE));
        TYPE_SKIN = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_SKIN));
        TYPE_HEAD = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_HEAD));
        TYPE_FACE = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_FACE));
        TYPE_MOUSE = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_MOUSE));
        TYPE_HAIR = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_HAIR));
        TYPE_BEARD = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_BEARD));
        TYPE_GLASS = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_GLASS));
        TYPE_SHOES = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_SHOES));
        TYPE_SOCKS = dcJsonTable.getInt(TableName, ID.ToString(), nameof(TYPE_SOCKS));

        if (!playerStats.ContainsKey(_ID))
        {
            playerStats.Add(_ID, this);
        }
    }
}
