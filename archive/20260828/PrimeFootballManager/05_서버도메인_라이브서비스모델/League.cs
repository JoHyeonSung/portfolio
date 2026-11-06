using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using SimpleJSON;

namespace BF.Data {
    public class League
    {
		public static int season = 0;
		public static int league = 6;
		public static int league_group = 1;
		public static int win = 0;
		public static int lose = 0;
		public static int draw = 0;
		public static int point = 0;
		public static int playCount = 0;
		public static int playCountRegularToday = 0;
		public static int playCountRegularTodayMax = 6;
		public static int playCountRegularMax = 32;

		public static int todayWin = 0;
		public static int todayWinRewardStep = 0;
		public static List<LeagueDailyWinReward> todayWinRewardInfo = new();

		public static bool IsRegularComplete => playCountRegularToday >= playCountRegularTodayMax;
		public static int UserSeason => season - BF.Data.Account.firstSeason + 1;


        public static GameType gameType = GameType.Regular;

		public static int po_round = 0;
		public static int po_win = 0;
		public static int po_lose = 0;
		public static int po_max = 0;
		public static bool po_gameover = true;

		public static int salalyCabMain = 25;
		public static int salalyCabSub = 25;
		public static int SalalyCabMain => salalyCabMain + Data.Built.GetSalaryBonus() + Account.lvSalaryBonus;
		public static int SalalyCabSub => salalyCabSub + Data.Built.GetSubSalaryBonus();

		public static int salalyCabMainPrimeCup = 25;
		public static int salalyCabSubPrimeCup = 25;
		public static int SalalyCabMainPrimeCup => salalyCabMainPrimeCup + Data.Built.GetSalaryBonus() + Account.lvSalaryBonus;
		public static int SalalyCabSubPrimeCup => salalyCabSubPrimeCup + Data.Built.GetSubSalaryBonus();

		public static int SalalyCabMainP2League = 999;
		public static int SalalyCabSubP2League = 999;

		public static string timeEnd;

		public static int days = 1;

		public static LeagueOpponentInfo oppInfo = new LeagueOpponentInfo();

        public static void SetData(JSONNode json) {
			season = json["season"].AsInt;
			var jsonInfo = json["info"];
			if(jsonInfo != null) {
				league = jsonInfo["league"].AsInt;
				league_group = jsonInfo["league_group"].AsInt;
				win = jsonInfo["win"].AsInt;
				lose = jsonInfo["lose"].AsInt;
				draw = jsonInfo["draw"].AsInt;
				point = jsonInfo["point"].AsInt;
				playCount = jsonInfo["playCount"].AsInt;
				playCountRegularToday = jsonInfo["playCountRegularToday"].AsInt;

				todayWin = jsonInfo["todayWin"].AsInt;
				todayWinRewardStep = jsonInfo["todayWinRewardStep"].AsInt;

				days = jsonInfo["days"].AsInt;
			}

			
			if(string.IsNullOrEmpty(timeEnd) == true) {
				timeEnd = dcUtil.ToLocalTime(json["endTime"].AsString);
			}

// #if DEBUG
// 			if(dcUtil.GetElapseTime(timeEnd) < dcUtil.GetElapseTime(Account.seasonEndTime)) {
// 				timeEnd = Account.seasonEndTime;
// 				LeaguePlayoff.table.gameover = 1;
// 			}
// #endif

			if(json["gameType"] != null) {
				gameType = (GameType)json["gameType"].AsInt;
			}

			if(json["maxRegular"] != null) playCountRegularTodayMax = json["maxRegular"].AsInt;
			if(json["maxRegularTotal"] != null) playCountRegularMax = json["maxRegularTotal"].AsInt;

			if(json["tableDailyReward"] != null) {
				todayWinRewardInfo.Clear();
				foreach(JSONNode t in json["tableDailyReward"].AsArray) {
					var info = new LeagueDailyWinReward();
					info.winCount = t[0].AsInt;
					info.num = t[1].AsInt;
					info.type = (RewardType)t[2].AsInt;
					todayWinRewardInfo.Add(info);
				}
			}

			// PrintInfo();
        }

		public static void PrintInfo() {
			dcUtil.Log(@$"season={season}, league={league}, group={league_group}, gameType={gameType}, isPlayoffDay={BF.Data.LeaguePlayoff.isPlayoffDay} ");
			dcUtil.Log(@$"salalyCabMain={salalyCabMain}, salalyCabSub={salalyCabSub}");
			dcUtil.Log(@$"win={win}, lose={lose}, point={point}");
			dcUtil.Log(@$"playCount={playCount}, playCountRegularToday=({playCountRegularToday}/{playCountRegularTodayMax})");
		}

    }

	public class LeagueDailyWinReward {
		public int winCount;
		public RewardType type;
		public int num;
		public int param;
	}
}
