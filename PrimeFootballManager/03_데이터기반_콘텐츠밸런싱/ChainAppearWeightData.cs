using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ChainAppearWeightType
{
    CornerKick = 1,
    FreeKick = 2,
    HomePenaltyKick = 3,
    AwayPenaltyKick = 4,
    InjuryTime = 5,
}

public class SetPieceData
{
    public int ID;
    public int NUM_RESULT;
    public int NUM;
    public int POS;

    public SetPieceData(int id, int numResult, int num, int pos)
    {
        ID = id;
        NUM_RESULT = numResult;
        NUM = num;
        POS = pos;
    }
}



public class ChainAppearWeightData : IDataBase<ChainAppearWeightData>, IData
{
    private static int leagueHomeId = 0;
    private static int leagueAwayId = 0;
    private static int primeHomeId = 0;
    private static int primeAwayId = 0;
    private static int friendlyHomeId = 0;
    private static int friendlyAwayId = 0;

    public enum SeedType
    {
        LeagueHome = 1,
        LeagueAway = 2,
        PrimeHome = 3,
        PrimeAway = 4,
        FriendlyHome = 5,
        FriendlyAway = 6,
    }

    public string TableName => "ChainAppearWeightData";
    public string KeyName => "ID";

    public int ID;
    public int NUM_1;
    public int NUM_2;
    public int NUM_3;
    public int NUM_4;
    public int NUM_5;
    public int[] NUMS = new int[5];
    public string TYPE_DES;

    public static List<SetPieceData> FreeKickDatas = new List<SetPieceData>();
    public static List<SetPieceData> CornerKickDatas = new List<SetPieceData>();

    public static int homeFreeKickId = 0;
    public static int awayFreeKickId = 0;
    public static int homeCornerKickId = 0;
    public static int awayCornerKickId = 0;

    public static ChainAppearWeightData Get(int key)
    {
        return list.Find(x => x.ID == key);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="randomValue">0- 99까지의 수</param>
    /// <param name="type"></param>
    /// <returns></returns>
    public static int GetWeightCount(int randomValue, ChainAppearWeightType type)
    {
        var data = list.Find(x => x.ID == (int)type);
        int sum = 0;
        for (int i = 0; i < data.NUMS.Length; i++)
        {
            sum += data.NUMS[i];
            if (randomValue < sum)
            {
                return i;
            }
        }
        return 0;
    }

    public void LoadData(string v)
    {
        /*
         * Freekick Data
         * ID	NUM_RESULT	NUM	POS
1	5	1	2
2	6	1	3
3	7	2	10
4	8	2	10
5	9	2	20
6	10	2	20
7	11	3	10
8	12	3	10
9	13	3	10
10	14	4	3
11	15	4	2
         * */

        /* CornerKick Data
         * ID	NUM_RESULT	NUM	POS
1	3	1	2
2	4	1	5
3	5	2	10
4	6	2	20
5	7	2	20
6	8	3	20
7	9	3	10
8	10	3	6
9	11	4	5
10	12	4	2
         * */
        FreeKickDatas.Clear();
        CornerKickDatas.Clear();

        FreeKickDatas.Add(new SetPieceData(1, 5, 1, 2));
        FreeKickDatas.Add(new SetPieceData(2, 6, 1, 3));
        FreeKickDatas.Add(new SetPieceData(3, 7, 2, 10));
        FreeKickDatas.Add(new SetPieceData(4, 8, 2, 10));
        FreeKickDatas.Add(new SetPieceData(5, 9, 2, 20));
        FreeKickDatas.Add(new SetPieceData(6, 10, 2, 20));
        FreeKickDatas.Add(new SetPieceData(7, 11, 3, 10));
        FreeKickDatas.Add(new SetPieceData(8, 12, 3, 10));
        FreeKickDatas.Add(new SetPieceData(9, 13, 3, 10));
        FreeKickDatas.Add(new SetPieceData(10, 14, 4, 3));
        FreeKickDatas.Add(new SetPieceData(11, 15, 4, 2));

        CornerKickDatas.Add(new SetPieceData(1, 3, 1, 2));
        CornerKickDatas.Add(new SetPieceData(2, 4, 1, 5));
        CornerKickDatas.Add(new SetPieceData(3, 5, 2, 10));
        CornerKickDatas.Add(new SetPieceData(4, 6, 2, 20));
        CornerKickDatas.Add(new SetPieceData(5, 7, 2, 20));
        CornerKickDatas.Add(new SetPieceData(6, 8, 3, 20));
        CornerKickDatas.Add(new SetPieceData(7, 9, 3, 10));
        CornerKickDatas.Add(new SetPieceData(8, 10, 3, 6));
        CornerKickDatas.Add(new SetPieceData(9, 11, 4, 5));
        CornerKickDatas.Add(new SetPieceData(10, 12, 4, 2));
    }

    private static System.Random randPenaltyLeagueHome = new System.Random();
    private static System.Random randPenaltyLeagueAway = new System.Random();
    private static System.Random randPenaltyPrimeHome = new System.Random();
    private static System.Random randPenaltyPrimeAway = new System.Random();
    private static System.Random randPenaltyFriendHome = new System.Random();
    private static System.Random randPenaltyFriendAway = new System.Random();

    public static void RandomizeFreeKick()
    {
        homeFreeKickId = Random.Range(1, 11);
        awayFreeKickId = Random.Range(1, 11);
    }

    public static void RandomizeCornerKick()
    {
        homeCornerKickId = Random.Range(1, 11);
        awayCornerKickId = Random.Range(1, 11);
    }

    public static void GetFreeKickCount(out int homeCount, out int awayCount)
    {
        homeCount = FreeKickDatas.Find(x => x.ID == homeFreeKickId).NUM;
        awayCount = FreeKickDatas.Find(x => x.ID == awayFreeKickId).NUM;
    }

    public static void GetCornerKickCount(out int homeCount, out int awayCount)
    {
        homeCount = CornerKickDatas.Find(x => x.ID == homeCornerKickId).NUM;
        awayCount = CornerKickDatas.Find(x => x.ID == awayCornerKickId).NUM;
    }

    public static void GetFreeKickCountForResult(out int homeCount, out int awayCount)
    {
        homeCount = FreeKickDatas.Find(x => x.ID == homeFreeKickId).NUM_RESULT;
        awayCount = FreeKickDatas.Find(x => x.ID == awayFreeKickId).NUM_RESULT;
    }

    public static void GetCornerKickCountForResult(out int homeCount, out int awayCount)
    {
        homeCount = CornerKickDatas.Find(x => x.ID == homeCornerKickId).NUM_RESULT;
        awayCount = CornerKickDatas.Find(x => x.ID == awayCornerKickId).NUM_RESULT;
    }


    public static void SetSeed()
    {
        randPenaltyLeagueHome = new System.Random(GetDeterministicHashCode(BF.Data.Account.nick) + BF.Data.Account.UserSeason);
        randPenaltyLeagueAway = new System.Random(GetDeterministicHashCode(BF.Data.Account.nick + "1") + BF.Data.Account.UserSeason);
        randPenaltyPrimeHome = new System.Random(GetDeterministicHashCode(BF.Data.Account.nick + "Prime"));
        randPenaltyPrimeAway = new System.Random(GetDeterministicHashCode(BF.Data.Account.nick + "Prime1") + 1);
        randPenaltyFriendHome = new System.Random(GetDeterministicHashCode(BF.Data.Account.nick + "Friend"));
        randPenaltyFriendAway = new System.Random(GetDeterministicHashCode(BF.Data.Account.nick + "Friend") + 1);

        SetSeasonPenaltyPos();
    }

    private static void SetSeasonPenaltyPos()
    {
        int leagueHomeId = 0;
        int leagueAwayId = 0;
        int primeHomeId = 0;
        int primeAwayId = 0;

        int leagueSeasonHomeRand = randPenaltyLeagueHome.Next(0, 100);
        if (leagueSeasonHomeRand < 5)
            leagueHomeId = 1;
        else if (leagueSeasonHomeRand < 5 + 15)
            leagueHomeId = 2;
        else if (leagueSeasonHomeRand < 5 + 15 + 30)
            leagueHomeId = 3;
        else if (leagueSeasonHomeRand < 5 + 15 + 30 + 30)
            leagueHomeId = 4;
        else if (leagueSeasonHomeRand < 5 + 15 + 30 + 30 + 15)
            leagueHomeId = 5;
        else
            leagueHomeId = 6;

        int leagueSeasonAwayRand = randPenaltyLeagueAway.Next(0, 100);
        if (leagueSeasonAwayRand < 5)
            leagueAwayId = 1;
        else if (leagueSeasonAwayRand < 5 + 15)
            leagueAwayId = 2;
        else if (leagueSeasonAwayRand < 5 + 15 + 30)
            leagueAwayId = 3;
        else if (leagueSeasonAwayRand < 5 + 15 + 30 + 30)
            leagueAwayId = 4;
        else if (leagueSeasonAwayRand < 5 + 15 + 30 + 30 + 15)
            leagueAwayId = 5;
        else
            leagueAwayId = 6;

        int primeSeasonHomeRand = randPenaltyPrimeHome.Next(0, 100);
        if (primeSeasonHomeRand < 5)
            primeHomeId = 1;
        else if (primeSeasonHomeRand < 5 + 15)
            primeHomeId = 2;
        else if (primeSeasonHomeRand < 5 + 15 + 30)
            primeHomeId = 3;
        else if (primeSeasonHomeRand < 5 + 15 + 30 + 30)
            primeHomeId = 4;
        else if (primeSeasonHomeRand < 5 + 15 + 30 + 30 + 15)
            primeHomeId = 5;
        else
            primeHomeId = 6;

        int primeSeasonAwayRand = randPenaltyPrimeAway.Next(0, 100);
        if (primeSeasonAwayRand < 5)
            primeAwayId = 1;
        else if (primeSeasonAwayRand < 5 + 15)
            primeAwayId = 2;
        else if (primeSeasonAwayRand < 5 + 15 + 30)
            primeAwayId = 3;
        else if (primeSeasonAwayRand < 5 + 15 + 30 + 30)
            primeAwayId = 4;
        else if (primeSeasonAwayRand < 5 + 15 + 30 + 30 + 15)
            primeAwayId = 5;
        else
            primeAwayId = 6;

        int friendHomeId = randPenaltyFriendHome.Next(0, 100);
        if (primeSeasonHomeRand < 5)
            primeHomeId = 1;
        else if (primeSeasonHomeRand < 5 + 15)
            primeHomeId = 2;
        else if (primeSeasonHomeRand < 5 + 15 + 30)
            primeHomeId = 3;
        else if (primeSeasonHomeRand < 5 + 15 + 30 + 30)
            primeHomeId = 4;
        else if (primeSeasonHomeRand < 5 + 15 + 30 + 30 + 15)
            primeHomeId = 5;
        else
            primeHomeId = 6;

        int friendAwayId = randPenaltyFriendAway.Next(0, 100);
        if (primeSeasonAwayRand < 5)
            primeAwayId = 1;
        else if (primeSeasonAwayRand < 5 + 15)
            primeAwayId = 2;
        else if (primeSeasonAwayRand < 5 + 15 + 30)
            primeAwayId = 3;
        else if (primeSeasonAwayRand < 5 + 15 + 30 + 30)
            primeAwayId = 4;
        else if (primeSeasonAwayRand < 5 + 15 + 30 + 30 + 15)
            primeAwayId = 5;
        else
            primeAwayId = 6;

        ChainAppearWeightData.leagueHomeId = leagueHomeId;
        ChainAppearWeightData.leagueAwayId = leagueAwayId;
        ChainAppearWeightData.primeHomeId = primeHomeId;
        ChainAppearWeightData.primeAwayId = primeAwayId;
        ChainAppearWeightData.friendlyHomeId = primeAwayId;
        ChainAppearWeightData.friendlyAwayId = primeAwayId;
    }

    private static float GetRateById(int id = 0)
    {
        switch (id)
        {
            case 1:
                return 0.07f;
            case 2:
                return 0.08f;
            case 3:
                return 0.09f;
            case 4:
                return 0.11f;
            case 5:
                return 0.12f;
            case 6:
                return 0.13f;
        }

        return 0f;
    }

    public static int GetPenaltyCountById(SeedType seed, int playCount)
    {
        int count = 0;
        int id = 0;
        System.Random random = new System.Random();
        switch (seed)
        {
            case SeedType.LeagueHome:
                id = leagueHomeId;
                random = randPenaltyLeagueHome;
                break;
            case SeedType.LeagueAway:
                id = leagueAwayId;
                random = randPenaltyLeagueAway;
                break;
            case SeedType.PrimeHome:
                id = primeHomeId;
                random = randPenaltyPrimeHome;
                break;
            case SeedType.PrimeAway:
                id = primeAwayId;
                random = randPenaltyPrimeAway;
                break;
            case SeedType.FriendlyHome:
                id = friendlyHomeId;
                random = randPenaltyFriendHome;
                break;
            case SeedType.FriendlyAway:
                id = friendlyAwayId;
                random = randPenaltyFriendAway;
                break;
            default:
                break;
        }

        float factor = GetRateById(id) * 0.5f;

        for (int i = 0; i < playCount; i++)
        {
            float temp1 = (float)random.NextDouble();
            float temp2 = (float)random.NextDouble();
            if (i == playCount - 1)
            {
                if(temp1 < factor)
                {
                    count++;
                }
                if(temp2 < factor)
                {
                    count++;
                }
            }
        }

        return count;
    }


    public static int GetDeterministicHashCode(string str)
    {
        unchecked
        {
            int hash = 23;
            foreach (char c in str)
            {
                // 매 문자마다 31을 곱해가며 누적 (고전적인 방식을 단순화한 예)
                hash = (hash * 31) + c;
            }
            return hash;
        }
    }

}
