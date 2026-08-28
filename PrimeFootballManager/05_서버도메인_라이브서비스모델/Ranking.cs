using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SimpleJSON;
using System;
using BB;

namespace BF.Data {
	public class RankingUserInfo {
		public static string nick;
		public static int level;
		public static int emblem;
		public static List<int> badge = new(){12,0,0,0,0};

		public static int league;
		public static double value;
		public static string createdTime;

		public string country;

		public static int playCount = 0;
        public static int win = 0;
        public static int lose = 0;
        public static int draw = 0;
        public static int gf = 0;
        public static int ga = 0;
        public static int gd = 0;

		public static List<int> main = new List<int>{0,0,0,0,0};
		public static List<int> sub = new List<int>{0,0,0,0,0};

		public static List<int> league_1st = new List<int>{0,0,0,0,0,0};
		public static List<int> league_2nd = new List<int>{0,0,0,0,0,0};
		public static List<int> league_top_score = new List<int>{0,0,0,0,0,0};
		public static List<int> league_top_3point = new List<int>{0,0,0,0,0,0};
		public static List<int> league_top_defense = new List<int>{0,0,0,0,0,0};

		public static void Clear() {
			nick = "";
		}
		
		public static void SetData(JSONNode json) {
			int i = 0;
			nick = json[i++].AsString;
			level = json[i++].AsInt;
			emblem = json[i++].AsInt;

			league = json[i++].AsInt;
			value = json[i++].AsDouble;
			createdTime = json[i++].AsString;

			playCount = json[i++].AsInt;
			win = json[i++].AsInt;
			lose = json[i++].AsInt;

			for(int j = 0; j < main.Count; ++j)
				main[j] = json[i++].AsInt;
			for(int j = 0; j < sub.Count; ++j)
				sub[j] = json[i++].AsInt;

			badge = dcUtil.SplitToInt(json[i++].AsString);
			if(badge.Count == 0)
				badge = new(){12,0,0,0,0};

			// for(int j = 0; j < league_1st.Count; ++j)
			// 	league_1st[j] = json[i++].AsInt;
			// for(int j = 0; j < league_2nd.Count; ++j)
			// 	league_2nd[j] = json[i++].AsInt;
			// for(int j = 0; j < league_top_score.Count; ++j)
			// 	league_top_score[j] = json[i++].AsInt;
			// for(int j = 0; j < league_top_3point.Count; ++j)
			// 	league_top_3point[j] = json[i++].AsInt;
			// for(int j = 0; j < league_top_defense.Count; ++j)
			// 	league_top_defense[j] = json[i++].AsInt;

			// badge.Clear();
			// badge.Add(json[i++].AsInt);
			// badge.Add(json[i++].AsInt);
			// badge.Add(json[i++].AsInt);
			// badge.Add(json[i++].AsInt);
		}

		public static void SetDataGroupMember(JSONNode json) {
			int i = 0;
			nick = json[i++].AsString;
			level = json[i++].AsInt;
			emblem = json[i++].AsInt;

			for(int j = 0; j < main.Count; ++j)
				main[j] = json[i++].AsInt;
			for(int j = 0; j < sub.Count; ++j)
				sub[j] = json[i++].AsInt;

			badge = dcUtil.SplitToInt(json[i++].AsString);
			if(badge.Count == 0)
				badge = new(){12,0,0,0,0};

			// for(int j = 0; j < league_1st.Count; ++j)
			// 	league_1st[j] = json[i++].AsInt;
			// for(int j = 0; j < league_2nd.Count; ++j)
			// 	league_2nd[j] = json[i++].AsInt;

			// badge.Clear();
			// badge.Add(json[i++].AsInt);
			// badge.Add(json[i++].AsInt);
			// badge.Add(json[i++].AsInt);
			// badge.Add(json[i++].AsInt);
		}
	}
	// 리그 랭킹
	public class LeagueRanking {
		public static Ranking ranking = new Ranking();
	}
	public class LeagueRankingPrev {
		public static Ranking ranking = new Ranking();
	}
	public class UserRanking {
		public static Ranking ranking = new Ranking();
	}
	public class WeekRanking {
		public static Ranking ranking = new Ranking();
	}
	public class ArenaRanking {
		public static Ranking ranking = new Ranking();
	}
	public class ArenaRankingPrev {
		public static Ranking ranking = new Ranking();
	}
	public class ArenaCountryRanking {
		public static Ranking ranking = new Ranking();
	}
	public class ArenaCountryRankingPrev {
		public static Ranking ranking = new Ranking();
	}
	public class ArenaTierRanking {
		public static Ranking ranking = new Ranking();
	}

	// 리그랭킹 1등 보상 정보
	public class League1stRankRewardInfo {
		public int user_lv_grade;	// 리그 등급
        // public int reward_grade;	// 보상 등급
        public RewardType type;			// 보상 타입
        public int num;				// 보상 수량
	}

	// 랭킹 정보
	public class RankingInfo {
		// 랭크
		public int rank = 0;
		// 닉네임
		public string nick;
		// 레벨
		public int level;
		// 썸네일
		public int emblem;

		public Int64 point;
		public int win;
		public int lose;
		public int draw;

		public int gf;
		public int ga;
		public int gd;

		public int league;

		public int number; 	// 리그 그룹내 넘버

		public int tier; 	// 리그 그룹내 넘버

		public List<int> badge;

		public string country;

		public void SetData(JSONNode json) {
			var i = 0;
			point = json[i++].AsLong;
			rank = json[i++].AsInt;
			nick = (string)json[i++].AsString;
			level = (int)json[i++].AsInt;
			emblem = json[i++].AsInt;
			league = json[i++].AsInt;
			var badgeData = json[i++].AsString;
			if(badgeData.Length > 0) {
				badge = dcUtil.SplitToInt(badgeData);
			} else {
				badge = new(){12,0,0,0,0};
			}
			tier = json[i++].AsInt;
			country = json[i++].AsString;

			// dcUtil.Log($"RankingInfo {rank} = {point}, {nick}, {level}, {emblem}, {league}, {badge[0]}, {badge[1]}, {badge[2]}, {badge[3]}, {tier}, {country}");
		}

	}
	// 랭킹 보상 정보
	public class RankingRewardInfo {
		// 보상을 획득할 수 있는 등수
		public int rankFrom;
		public int rankTo;
		// 보상의 타입
		public RewardType type;
		// 보상 수량
		public int num;
	}
    public class Ranking
    {
		// 100위까지의 랭킹 리스트
        public List<RankingInfo> list = new List<RankingInfo>();
		// 내 랭킹
		public RankingInfo myRankInfo = new RankingInfo();
		public int myRank = 0;
		public int league = 0;
		public int group = 0;
		public int promotionRanking = 0;

        public static LeagueOpponentInfo rankingUserInfo;
		public static string nextUpdateTime = dcUtil.GetLocalTime();

		public void ClearList() {
			list.Clear();
			myRankInfo = null;
		}

		public int GetRankWithNick(string nick) {
			try {
				return list.Find(x=>x.nick == nick).rank;
			} catch(System.Exception e) {
				return 0;
			}
		}

        public void SetData(JSONNode json) {
			list.Clear();
			if(json["list"] != null) {
				var jsonList = json["list"];
				int i = 1;
				foreach(var el in jsonList.Childs) {
					var info = new RankingInfo();
					if(el["rank"] != null)
						info.rank = el["rank"].AsInt;
					else if(el["ranking"] != null)
						info.rank = el["ranking"].AsInt;
					else
						info.rank = i;
					info.point = (int)el["point"].AsInt;
					info.win = (int)el["win"].AsInt;
					info.lose = (int)el["lose"].AsInt;
					info.draw = (int)el["draw"].AsInt;
					info.gf = (int)el["gf"].AsInt;
					info.ga = (int)el["ga"].AsInt;
					info.gd = (int)el["gd"].AsInt;
					info.nick = (string)el["nick"].AsString;
					info.level = (int)el["lv"].AsInt;
					info.emblem = el["emblem"].AsInt;
					info.league = el["league"].AsInt;
					info.number = el["number"].AsInt;
					info.country = el["country"].AsString;
					if(el["badge"] != null) {
						info.badge = new List<int>();
						var badges = el["badge"].AsString.Split(",");
						foreach(var b in badges)
							info.badge.Add(int.Parse(b));
					} else {
						info.badge = new(){12,0,0,0,0};
					}
					if(info.league == 0) info.league = BF.Data.League.league;
					list.Add(info);
					i++;

					if(info.nick == Account.nick) {
						myRankInfo = info;
					}
				}
				
			}
			myRank = json["myRank"].AsInt;
			if(json["league"] != null) league = json["league"].AsInt;
			if(json["group"] != null) group = json["group"].AsInt;

			promotionRanking = json["promotionRank"].AsInt;

            // PrintInfo();
        }


		public void SetDataUserRanking(JSONNode json) {
			// list.Clear();
			if(json["list"] != null) {
				var jsonList = json["list"];
				foreach(var el in jsonList.Childs) {
					var info = new RankingInfo();
					info.SetData(el);
					if(list.Find(x=>x.rank == info.rank) != null)
						continue;
					list.Add(info);
				}
				// dcUtil.Log($"ranking count = {list.Count}");
				list.Sort((a,b)=>a.rank-b.rank);
			}

			var findMyRank = list.Find(x=>x.nick == BF.Data.Account.nick);
			if(findMyRank != null) {
				myRankInfo = findMyRank;
			} 
			// else {
			// 	myRankInfo = null;
			// }
        }


		public void SetDataP2Ranking(JSONNode json) {
			if(json["list"] != null) {
				list.Clear();
				var jsonList = json["list"];
				foreach(var el in jsonList.Childs) {
					var i = 0;
					var info = new RankingInfo();
					info.number = el[i++].AsInt;
					info.point = el[i++].AsInt;
					info.rank = el[i++].AsInt;
					info.nick = el[i++].AsString;
					info.emblem = el[i++].AsInt;
					info.country = el[i++].AsString;
					list.Add(info);
				}
				// dcUtil.Log($"ranking count = {list.Count}");
				// list.Sort((a,b)=>a.rank-b.rank);
			}

			var findMyRank = list.Find(x=>x.nick == BF.Data.Account.nick);
			if(findMyRank != null) {
				myRankInfo = findMyRank;
			} 
			// else {
			// 	myRankInfo = null;
			// }
        }

		public void SetDataMyRank(JSONNode json) {
			if(json["myRank"] != null) {
				myRankInfo = new RankingInfo();
				myRankInfo.SetData(json["myRank"]);
			} else {
				myRankInfo = null;
			}
		}

        public static bool GetDateTime()
        {
            if (dcUtil.GetElapseTime(nextUpdateTime) > 0){
                nextUpdateTime = dcUtil.GetLocalTimeAfter(60);
                return true;
            }
            else{
                return false;
            }
        }

        public void PrintInfo() {
			dcUtil.Log($"Ranking");
			// foreach(var info in rewardList) {
			// 	dcUtil.Log($"{info.rankFrom} ~ {info.rankTo}, {info.type}, {info.num}");
			// }

			foreach(var info in list) {
				dcUtil.Log($"{info.rank} : {info.point}, {info.nick}, {info.level}, {info.win}, {info.lose}, {info.draw}, {info.gf}, {info.ga}, {info.gd}, {info.country}");
			}

			// dcUtil.Log($"myRank - {myRank.rank} : {myRank.point}, {myRank.nick}, {myRank.level}");
		}
    }

	
}
