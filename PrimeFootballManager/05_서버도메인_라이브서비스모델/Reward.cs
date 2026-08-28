using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SimpleJSON;

namespace BF.Data {
	// 보상타입
	public enum RewardType
	{
		None = 0,

		Dollar = 1,
		Gold,
		Ball,

		BP,
		Exp,
		Player,
		TacticsCard,
		PatternCoin,
		Cure,
		Pill,
		TacticsCoin,
		Equipment,
		CardPack,
		UpgradeStone,
		Stadium,
		EquipmentPack,
		FriendlyTicket,
		GuildAttendance,
		GuildPoint,
		LastMinuteTicket,
	}
	// 획득된 보상 정보
	public class RewardInfo {
		//보상타입
		public RewardType type = RewardType.None;
		// 수량
		public int num;
		// 추가 파라메터
		public int param;

		public RewardInfo(){}
		public RewardInfo(RewardType t, int n, int p){
			type = t;
			num = n;
			param = p;
		}

		public int refund_piece = 0;
		public int refund_type = 0;
		public int refund_value = 0;

		public override string ToString() {
			return $"RewardInfo : type={type}, num={num}, param={param}";
		}
		public void PrintInfo() {
			dcUtil.Log(ToString());
		}
	}
    public class Reward
    {
		public static int chestId = 1;
		
        public static List<RewardInfo> list = new List<RewardInfo>();

		// 챕터에서 보상으로 여러 상자의 결과를 받을경우 저장해놓고 하나씩 여는 형태로 사용한다.
        public static List<(List<RewardInfo>, int)> lists = new List<(List<RewardInfo>, int)>();

		public static List<(List<RewardInfo>, int)> boxRewardList = new List<(List<RewardInfo>, int)>();

		public static bool bReachMoneyLimit = false;
		public static bool bReachBallLimit = false;

		public static void Clear() {
			chestId = 0;
			list.Clear();
			lists.Clear();
		}


		public static RewardInfo Get(int type, int param) {
			foreach(var info in list) {
				if((int)info.type == type && info.param == param) {
					return info;
				}
			}
			return null;
		}

		public static RewardInfo Pop() {
			if(list.Count == 0)
				return null;
			var reward = list[0];
			list.RemoveAt(0);
			return reward;
		}

		public static void PushReward(JSONNode token, List<RewardInfo> rewardList) {
			var jreward = token["reward"];
			if(jreward != null) {
				var type = (int)jreward["type"].AsInt;
				var value = (int)jreward["value"].AsInt;
				var param = (int)jreward["param"].AsInt;

				var reward = new RewardInfo();
				reward.type = (RewardType)type;
				reward.num = value;
				reward.param = param;
				rewardList.Add(reward);

				switch((RewardType)type) {
					case RewardType.Cure:
					case RewardType.Pill:
						BF.Data.Inventory.AddNum((RewardType)type, value);
						break;
					case RewardType.Stadium:
						BF.Data.StadiumList.Add(param, value, true);
						break;
				}
			}
			var jresult = token["result"];
			if(jresult != null) {
				if(jresult["money"] != null)
					BF.Data.Account.money = (ulong)jresult["money"].AsLong;
				if(jresult["cash"] != null)
					BF.Data.Account.cash = (ulong)jresult["cash"].AsLong;
				if(jresult["ball"] != null)
					BF.Data.Account.ball = (ulong)jresult["ball"].AsLong;
				if(jresult["pcoin"] != null)
					BF.Data.Account.pcoin = (ulong)jresult["pcoin"].AsLong;
				if(jresult["scoin"] != null)
					BF.Data.Account.scoin = (ulong)jresult["scoin"].AsLong;
				if(jresult["upgradeStone"] != null)
					BF.Data.Account.upgradeStone = (ulong)jresult["upgradeStone"].AsLong;
				if(jresult["bp"] != null)
					BF.Data.BattlePass.SetDataOnReward(jresult);
				// if(jresult["stadium"] != null) {
				// 	var id = jresult["stadium"]["id"].AsInt;
				// 	var season = jresult["stadium"]["season"].AsInt;
				// 	Data.StadiumList.Add(id, season);
				// }

			}
		}

		public static void PushPlayerReward(JSONNode token, List<RewardInfo> rewardList) {
			var itemId = token["itemId"].AsInt;
			var piece = token["piece"].AsInt;
			// var itemId = token["itemId"].AsInt;
			var refund_piece = token["refund_piece"].AsInt;
			var refund_type = token["refund_type"].AsInt;
			var refund_value = token["refund_value"].AsInt;

			var fixedPiece = piece;

			var reward = new RewardInfo();
			reward.type = RewardType.Player;
			reward.num = piece;
			reward.param = itemId;
			if(refund_piece > 0) {
				reward.refund_piece = refund_piece;
				reward.refund_type = refund_type;
				reward.refund_value = refund_value;
				fixedPiece -= refund_piece;
			}
			rewardList.Add(reward);
			PlayerList.IncreaseExp(itemId, fixedPiece);
		}
		public static void PushPlayerReward(int itemId, int exp, List<RewardInfo> rewardList) {
			var reward = new RewardInfo();
			reward.type = RewardType.Player;
			reward.num = exp;
			reward.param = itemId;
			rewardList.Add(reward);
			PlayerList.IncreaseExp(itemId, exp);
		}


		public static void PushEquipmentReward(JSONNode token, List<RewardInfo> rewardList) {
			var reward = new RewardInfo();
			
			var jsonReward = token["reward"];
			var itemId = jsonReward["param"].AsInt;
			var count = jsonReward["value"].AsInt;

			reward.type = RewardType.Equipment;
			reward.num = count;
			reward.param = itemId;

			var jsonResult = token["result"];
			if(jsonResult != null) {
				var refund_piece = jsonResult["refund_piece"].AsInt;
				var refund_type = jsonResult["refund_type"].AsInt;
				var refund_value = jsonResult["refund_value"].AsInt;
				
				if(refund_piece > 0) {
					count = jsonResult["count"].AsInt;
					reward.refund_piece = refund_piece;
					reward.refund_type = refund_type;
					reward.refund_value = refund_value;
				}
			}
			if(count > 0)
				BF.Data.EquipmentList.Add(itemId, count, true);
			BF.Data.Achievement.IncreaseEquipmentSummon(itemId);
			
			rewardList.Add(reward);
		}


		public static void SetData(JSONNode json) {
			// var jsonresult = json["result"] ?? json["reward"];
			var jsonresult = json["result"];
			if(jsonresult == null)
				jsonresult = json["reward"];
			if(jsonresult == null)
				jsonresult = json;
			if(jsonresult == null)
				return;

			if(true) {
				List<RewardInfo> tempList = new();
                InsertDataToList(jsonresult, tempList, out int chestId);
                if (tempList.Count > 0)
					lists.Add((tempList, chestId));
			}

			if(jsonresult["chestId"] != null) {
				Reward.chestId = jsonresult["chestId"].AsInt;
			} else {
				Reward.chestId = 0;
			}
			SetDataAsset(json);
        }

		public static void SetBoxRewardData(JSONNode json) {
			// var jsonresult = json["result"] ?? json["reward"];
			var jsonresult = json["result"];
			if(jsonresult == null)
				jsonresult = json["reward"];
			if(jsonresult == null)
				jsonresult = json;
			if(jsonresult == null)
				return;

			if(true) {
				List<RewardInfo> tempList = new List<RewardInfo>();
				int chestId = 0;
				InsertDataToList(jsonresult, tempList, out chestId);
				if(tempList.Count > 0)
					boxRewardList.Add((tempList, chestId));
			}

			if(jsonresult["chestId"] != null) {
				Reward.chestId = jsonresult["chestId"].AsInt;
			} else {
				Reward.chestId = 0;
			}
			SetDataAsset(json);
        }

		public static void SetDataAsset(JSONNode json) {
			if(json["asset"] != null) {
				if(json["asset"]["money"] != null) {
					BF.Data.Account.money = (ulong)json["asset"]["money"].AsLong;
					// bReachMoneyLimit = BF.Data.Account.money >= Account.moneyLimit && PlayerPrefs.GetInt("REACH_DOLLAR_LIMIT", 0) == 0;

					// dcUtil.Log($"money = {BF.Data.Account.money}");
				}
				if(json["asset"]["cash"] != null) {
					BF.Data.Account.cash = (ulong)json["asset"]["cash"].AsLong;
					// dcUtil.Log($"cash = {BF.Data.Account.cash}");
				}

				int prevLevel = BF.Data.Account.level;
				if(json["asset"]["exp"] != null)
					BF.Data.Account.exp = json["asset"]["exp"].AsInt;
				if(json["asset"]["maxExp"] != null)
					BF.Data.Account.maxExp = json["asset"]["maxExp"].AsInt;
				if(json["asset"]["level"] != null)
					BF.Data.Account.level = json["asset"]["level"].AsInt;

				if(prevLevel < BF.Data.Account.level) {
					BF.Data.Account.OnLevelUp(json);
				} 

				if(json["asset"]["ball"] != null) {
					BF.Data.Account.ball = (ulong)json["asset"]["ball"].AsLong;
					// bReachBallLimit = BF.Data.Account.ball >= Account.ballLimit && PlayerPrefs.GetInt("REACH_BALL_LIMIT", 0) == 0;
				}
				
				if(json["asset"]["pcoin"] != null)
					BF.Data.Account.pcoin = (ulong)json["asset"]["pcoin"].AsLong;
				if(json["asset"]["scoin"] != null)
					BF.Data.Account.scoin = (ulong)json["asset"]["scoin"].AsLong;
				if(json["asset"]["upgradeStone"] != null)
					BF.Data.Account.upgradeStone = (ulong)json["asset"]["upgradeStone"].AsLong;
					
				if(json["asset"]["cure"] != null)
					BF.Data.Inventory.SetNum(RewardType.Cure, json["asset"]["cure"].AsInt);
				if(json["asset"]["pill"] != null)
					BF.Data.Inventory.SetNum(RewardType.Pill, json["asset"]["pill"].AsInt);

			}
		}



		public static void InsertDataToList(JSONNode json, List<RewardInfo> rewardList, out int chestId) {
			chestId = 0;
			var jsonresult = json;
			if(jsonresult == null)
				return;

			var list = new List<string>() {"money", "cash", "ball", "cure", "pill", "pcoin", "scoin", "player", "equipment", "stadium", "upgradeStone", "bp"};
			foreach(var name in list) {
				switch(name) {
					default: {
						foreach(var token in jsonresult[name].Childs) {
							PushReward(token, rewardList);
						}
					} break;
					case "player": {
						foreach(var token in jsonresult[name].Childs) {
							PushPlayerReward(token, rewardList);
						}
					} break;
					case "equipment": {
						foreach(var token in jsonresult[name].Childs) {
							PushEquipmentReward(token, rewardList);
						}
					} break;
				}
			}

			if(jsonresult["chestId"] != null) {
				chestId = jsonresult["chestId"].AsInt;
			} else {
				chestId = 0;
			}

			if(jsonresult["elitepack_stack"] != null) {
				Data.Shop.playerEliteStack = jsonresult["elitepack_stack"].AsInt;
			}
			if(jsonresult["equipment_stack"] != null) {
				Data.Shop.equipmentEliteStack = jsonresult["equipment_stack"].AsInt;
			}
        }

		public static void SetDataPlayerReward(JSONNode json) {
			var jsonresult = json["result"];
			if(jsonresult == null)
				jsonresult = json["reward"];
			if(jsonresult == null)
				jsonresult = json;
			if(jsonresult == null)
				return;

			lists.Clear();
			var subList = new List<RewardInfo>();
			int boxId = 0;
			foreach(var jsonchild in jsonresult.Childs) {
				PushPlayerReward(jsonchild.AsInt, 1, subList);
			}
			lists.Add((subList, boxId));

			SetNextRewardList();
			// PrintInfo();
        }

		public static void SetDataRewardList(JSONNode json) {
			var jsonresult = json["result"];
			if(jsonresult == null)
				jsonresult = json["reward"];
			if(jsonresult == null)
				jsonresult = json;
			if(jsonresult == null)
				return;

			lists.Clear();
			foreach(var jsonchild in jsonresult.Childs) {
				var subList = new List<RewardInfo>();
				int boxId = 0;
				InsertDataToList(jsonchild, subList, out boxId);
				lists.Add((subList, boxId));
			}

			// SetNextRewardList();
			// PrintInfo();
        }

		public static void InsertDataRewardList(JSONNode json) {
			var jsonresult = json["result"];
			if(jsonresult == null)
				jsonresult = json["reward"];
			if(jsonresult == null)
				jsonresult = json;
			if(jsonresult == null)
				return;
			var subList = new List<RewardInfo>();
			int boxId = 0;
			if(jsonresult["money"] != null) {
				foreach(var token in jsonresult["money"].Childs) {
					var jreward = token["reward"];
					if(jreward != null) {
						var type = (int)jreward["type"].AsInt;
						var value = (int)jreward["value"].AsInt;

						// var info = Get(type, 0);
						// if(info != null) {
						// 	info.num += value;
						// 	// continue;
						// } else {
							var reward = new RewardInfo();
							reward.type = (RewardType)type;
							reward.num = value;
							subList.Add(reward);
						// }
					}
					var jresult = token["result"];
					if(jresult != null) {
						if(jresult["money"] != null)
							BF.Data.Account.money = (ulong)jresult["money"].AsLong;
						if(jresult["cash"] != null)
							BF.Data.Account.cash = (ulong)jresult["cash"].AsLong;
					}
				}
			}
			if(jsonresult["cash"] != null) {
				foreach(var token in jsonresult["cash"].Childs) {
					var jreward = token["reward"];
					if(jreward != null) {
						var type = (int)jreward["type"].AsInt;
						var value = (int)jreward["value"].AsInt;

						// var info = Get(type, 0);
						// if(info != null) {
						// 	info.num += value;
						// 	// continue;
						// } else {
							var reward = new RewardInfo();
							reward.type = (RewardType)type;
							reward.num = value;
							subList.Add(reward);
						// }
					}
					var jresult = token["result"];
					if(jresult != null) {
						if(jresult["money"] != null)
							BF.Data.Account.money = (ulong)jresult["money"].AsLong;
						if(jresult["cash"] != null)
							BF.Data.Account.cash = (ulong)jresult["cash"].AsLong;
					}
				}
			}

			if(jsonresult["chestId"] != null) {
				boxId = jsonresult["chestId"].AsInt;
			} else {
				boxId = 0;
			}
			if(json["asset"] != null) {
				if(json["asset"]["money"] != null)
					BF.Data.Account.money = (ulong)json["asset"]["money"].AsLong;
				if(json["asset"]["cash"] != null)
					BF.Data.Account.cash = (ulong)json["asset"]["cash"].AsLong;
			}
			lists.Insert(0, (subList, boxId));
			// lists.Add((subList, boxId));
			// PrintInfo();
        }

		public static bool SetNextRewardList() {
			list.Clear();
			if(lists.Count > 0) {
				list.AddRange(lists[0].Item1);
				chestId = lists[0].Item2;
				lists.RemoveAt(0);
			}
			return list.Count > 0;
		}
		public static bool SetNextBoxReward() {
			list.Clear();
			if(boxRewardList.Count > 0) {
				list.AddRange(boxRewardList[0].Item1);
				chestId = boxRewardList[0].Item2;
				boxRewardList.RemoveAt(0);
			}
			return list.Count > 0;
		}

        public static void PrintInfo() {
			dcUtil.Log($"Reward");
			foreach(var info in list) {
				dcUtil.Log($"{info.type} - {info.num}, {info.param}");
			}
			dcUtil.Log($"Asset - gem({BF.Data.Account.cash}), gold({BF.Data.Account.money})");
			foreach(var l in lists) {
				foreach(var info in l.Item1) {
					dcUtil.Log($"{info.type} - {info.num}, {info.param}");
				}
				dcUtil.Log($"boxId : {l.Item2}");
			}
		}
    }
}

/*
	"result": [
		{
			"reward": {
				"type": 5,
				"value": 2000
			},
			"result": {
				"money": 1917500
			}
		}
	],
*/