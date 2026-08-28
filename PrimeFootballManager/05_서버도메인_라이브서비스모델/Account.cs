using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SimpleJSON;

namespace BF.Data {
    public class Account
    {
        // 닉네임
        public static string nick;

        public static int nickChangeCount = 0;
        public static int emblemChangeCount = 0;

        // 게임머니(0 ~ 18,446,744,073,709,551,615)
        public static ulong money;
        public static ulong moneyLimit = 100000000;
        // 젬
        public static ulong cash;
        public static ulong ball;
        public static ulong ballLimit = 50000000;

        // 패턴코인
        public static ulong pcoin;
        public static ulong pcoinLimit = 3000000;
        // 전술코인
        public static ulong scoin;
        public static ulong scoinLimit = 3000000;
        // 성장석
        public static ulong upgradeStone;
        public static int upgradeStonePrice = 200;

        // 유저레벨
        public static int level;
        // 현재 경험치
        public static int exp;
        // 레벨업에 필요한 경험치
        public static int maxExp;

        public static float dollarRewardMultiply = 1;
        public static float lvCoinStoreMul = 1;

        public static int lvSalaryBonus = 0;
        public static int prevLvSalaryBonus = 0;
        public static int GetLvSalaryBonus() => lvSalaryBonus;

        public static int lvupRewardDollar = 0;

        public static bool bLevelUp = false;

        public static int purchaseCount = 0;

        // 유저 썸네일
        public static int emblem;
        public static List<int> badge = new(){12,0,0,0,0};

        // 계정 연동 로그인 상태
        public static bool facebookLogin = false;    
        public static bool appleLogin = false;    
        public static bool googleLogin = false;    

        public static string CSCode;

        public static ulong teamValue = 0;
        public static string beginDate = "";

        public static int firstSeason = 0;
        public static int season = 1;
        public static int UserSeason => season - firstSeason + 1;
        // 시즌 종료시간
        public static string seasonEndTime = "";
        public static string todayEndTime = "";

        public static int loginDay = 0;         

        // 국가코드
        public static string countryCode = "-";


        public static int offlineEarning = 0;

        public static int skipRewardAds = 0;
        public const int skipRewardAdsNumber = 0x123456;
        public static bool IsSkipRewardAds => skipRewardAdsNumber == skipRewardAds;
        public static bool IsSkipInterstitial { get; private set; }

        public static int code_state = 0;

        internal static int guildId = 0;

        public static bool IsConnectAnyPlatform => facebookLogin || appleLogin || googleLogin;

        public static void UpdateSkipRewardAds() {
            if((GameInfo.Property != null && GameInfo.Property.testSkipAd) || BattlePass.buyBattlepass == BattlePassType.PREMIUM || BattlePass.buyBattlepass == BattlePassType.DIA)
                skipRewardAds = skipRewardAdsNumber;
            else
                skipRewardAds = 0;

            // #if UNITY_EDITOR
            //     skipRewardAds = skipRewardAdsNumber;
            // #endif
        }

        public static void UpdateSkipInterstitial(int purchaseCount)
        {
            IsSkipInterstitial = purchaseCount > 0;
        }

        public static void OnLevelUp(JSONNode json) {
            bLevelUp = true;

			if(json["multi"] != null) {
				dollarRewardMultiply = json["multi"].AsInt / 10f;
			} 
			if(json["store"] != null) {
				lvCoinStoreMul = json["store"].AsInt;
			} 
			if(json["salary"] != null) {
				prevLvSalaryBonus = lvSalaryBonus;
				lvSalaryBonus = json["salary"].AsInt;
			} 
            if (json["lvupReward"] != null) {
				lvupRewardDollar = json["lvupReward"].AsInt;
			} else {
				lvupRewardDollar = 0;
			}

            Data.StrategyList.UpdateUnlock();

            // Data.Achievement.IncreaseCounter(Data.AchievementsType.ReachUserLevel, level);
        }

        public static bool UseMoney(ulong cost) {
            if(cost > money)
                return false;

            money -= cost;
            if(BF.Data.Reward.bReachMoneyLimit && money < moneyLimit) {
                BF.Data.Reward.bReachMoneyLimit = false;
                dcUtil.Log("bReachMoneyLimit = false");
            }
            return true;
        }
        public static bool UseBall(ulong cost) {
            if(cost > ball)
                return false;

            ball -= cost;
            if(BF.Data.Reward.bReachBallLimit && ball < ballLimit) {
                BF.Data.Reward.bReachBallLimit = false;
                dcUtil.Log("bReachBallLimit = false");
            }
            return true;
        }

		public static void IncreasePurchaseCount() {
			purchaseCount++;
			// isAvailable = purchaseCount >= level;
		}
        
        public static void SetData(JSONNode json) {
            nick = json["nick"].AsString;
            
            money = (ulong)json["money"].AsLong;
            cash = (ulong)json["cash"].AsLong;
            ball = (ulong)json["ball"].AsLong;
            pcoin = (ulong)json["pcoin"].AsLong;
            scoin = (ulong)json["scoin"].AsLong;
            upgradeStone = (ulong)json["upgradeStone"].AsLong;
            upgradeStonePrice = json["stonePrice"].AsInt;

            level = json["level"].AsInt;
            exp = json["exp"].AsInt;
            maxExp = json["maxExp"].AsInt;
            dollarRewardMultiply = json["multi"].AsInt / 10f;
            lvCoinStoreMul = json["store"].AsInt;
            lvSalaryBonus = json["salaryBonus"].AsInt;
            if(maxExp == 0)
                exp = 0;

            purchaseCount = json["payingUser"].AsInt;
            UpdateSkipInterstitial(purchaseCount);

            emblem = json["profileThum"].AsInt;
            CSCode = json["CSCode"].AsString;
            PlayerPrefs.SetString("CSCode", CSCode);
            // prize = (ulong)json["prize"].AsLong;
            countryCode = json["country_code"].AsString;
            if(json["seasonInfo"] != null) {
                season = json["seasonInfo"]["season"].AsInt;
            }
            seasonEndTime = dcUtil.ToLocalTime(json["endTime"].AsString);
            if(json["todayEnd"] != null) todayEndTime = dcUtil.ToLocalTime(json["todayEnd"].AsString);

            // tutorial_reward = json["tutorial_reward"].AsInt;

            nickChangeCount = json["nick_change"].AsInt;
            emblemChangeCount = json["emblem_change"].AsInt;

            firstSeason = json["firstSeason"].AsInt;
            loginDay = json["loginDay"].AsInt;
            code_state = json["code_state"].AsInt;

            badge = dcUtil.SplitToInt(json["badge"].AsString);
            if(badge.Count == 0)
                badge = new(){12,0,0,0,0};

            StadiumList.stadiumId = Mathf.Clamp(json["stadium"].AsInt, 1, int.MaxValue);

            guildId = json["guildId"].AsInt;

            // seasonEndTime = "2024-11-18 14:00:30";
			// seasonEndTime = "2024-02-21 10:33:30";

            // if(json["loginReward"] != null) {
            //     BF.Data.LoginReward.SetData(json["loginReward"]);
            // }

            facebookLogin = json["facebookLogin"].AsInt == 1;
            appleLogin = json["appleLogin"].AsInt == 1;
            googleLogin = json["googleLogin"].AsInt == 1;

            // if(facebookLogin) {
            //     PlayerPrefs.SetInt("FacebookLogin", 1);
            // }
            // if(json["appleId"].AsString.Length > 0) {
            //     PlayerPrefs.SetInt("AppleLogin", 1);
            // }
            // if(json["googleId"].AsString.Length > 0) {
            //     PlayerPrefs.SetInt("GoogleLogin", 1);
            // }

            if(json["frontPopup"] != null) {
                BF.Data.NoticeInfo.SetData(json["frontPopup"]);
            }
            
            if(json["skipRewardAds"] != null && json["skipRewardAds"].AsInt > 0) {
                skipRewardAds = skipRewardAdsNumber;
            } else {
                UpdateSkipRewardAds();
            }

            // dcUtil.Log($"purchaseCount = {purchaseCount}");
            dcUtil.Log(nick);
            dcUtil.Log($"coin - {money}");
            dcUtil.Log($"gem - {cash}");
            dcUtil.Log($"ball - {ball}");
            dcUtil.Log($"pcoin - {pcoin}");
            dcUtil.Log($"scoin - {scoin}");
            dcUtil.Log($"upgradeStone - {upgradeStone}");
            dcUtil.Log($"level - {level}");
            dcUtil.Log($"exp - {exp}");
            dcUtil.Log($"maxExp - {maxExp}");
            dcUtil.Log($"profileThum - {emblem}");
            dcUtil.Log($"CSCode - {CSCode}");
            dcUtil.Log($"countryCode - {countryCode}");
            dcUtil.Log($"seasonEndTime - {seasonEndTime}");
        }
    }
}
