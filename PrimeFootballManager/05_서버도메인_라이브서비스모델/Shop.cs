using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SimpleJSON;

namespace BF.Data {

	// 젬 상품 정보
	public class GoldInfo {
		public virtual string name => dcJsonTable.getLocalData("Shop_Lang", $"INFOTEXT_GOLD_{itemId:D2}");
		public int itemId;
		public int num;			// 수량
		public int num_before;			// 보너스 적용 전수량
		public int bonus_rate;	// 보너스 수량의 비율(20이면 20%)
		public string priceStr;	// 가격
		public int price;
	}
	public class DollarInfo : GoldInfo {
		public override string name => dcJsonTable.getLocalData("Shop_Lang", $"INFOTEXT_DALLAR_{itemId:D2}");
	}

    // 데일리 스페셜 정보
    public class DailySpecialInfo {
		// 상품의 타입
		public RewardType type = 0;
		// 상품의 아이디
		public int num = 0;
		// 구매한 횟수
		public int count = 0;
		// 최대 구매 가능 횟수
		public int maxCount = 5;
		// 구매가격(젬)
		public int price = 0;
		public RewardType priceType = 0;
	}

	// 상점의 보물상자 정보
	public class ShopBoxInfo {
		// 상자 아이디
		public int boxId = 0;
		public int price = 0;			// 가격

		public int rewardAmount1 = 0;	// 획득하는 카드 수량
		public int rewardAmount2 = 0;	// 획득하는 카드 수량

		public bool onoff = true;

		public string timeBegin;
		public string timeEnd;

	}

	public class DraftInfo {
		public int slotId = 0;
		public int buyCount = 0;
		public int buyMax = 0;
		public int itemId = 0;
		public int priceType = 0;
		public int price = 0;
		public int isNew = 0;

		public bool IsAvailable() {
			// var p = PlayerList.Get(itemId);
			// if(p != null) {
			// 	p.IsMaxLv
			// }
			return buyCount < buyMax;
		}
			
	}

	public class ExchangeStoreInfo {
		public int slotId = 0;			// 슬롯 아이디
		public int slotBuy = 0;			// 구매한 횟수

		public int type = 0;			// 지급 상품 정보
		public int num = 0;
		public int param = 0;

		public int priceType = 0;		// 지불 금액 정보
		public int price = 0;
		public int priceParam = 0;

		public int buyType = 0;			// 구매가능횟수의 타입 -  1. 일일 구매 가능, 2. 주간 구매 가능, 3. 월간 구매 가능
		public int buyMaxNum = 0;		// 최대 구매 가능 횟수

		public int adRefresh = 0;		// 광고보고 초기화한 횟수

		public bool IsAvailableAdRefresh() => adRefresh == 0;
	}

    public class Shop
    {
		// 드래프트
		public static List<DraftInfo> draftTable = new List<DraftInfo>();
		public static string draftRegenTime;
		public static int draftRefresh = 0;
		public static int draftLeagueFrom = 0;
		public static int draftLeagueTo = 0;

		// 슈퍼드래프트
		// public static List<DraftInfo> superDraftTable = new List<DraftInfo>();
		// public static string superDraftTimeBegin;
		// public static string superDraftTimeEnd;
		// public static int superDraftLeagueFrom = 0;
		// public static int superDraftLeagueTo = 0;
		// public static bool superDraftAvailable = false;
		
		// 교환소
		public static List<ExchangeStoreInfo> exchangestoreTable = new ();
		public static string exchangestoreRegenTime;
		public static int exchangestoreRefresh = 0;

		// 선수팩 
		public static List<ShopBoxInfo> playerPackTable = new ();
		public static List<ShopBoxInfo> equipmentTable = new () {new ShopBoxInfo(), new ShopBoxInfo()};
		public static Ticket freePlayerPackTicket = new();
		public static Ticket freePlayerPackTicketAD = new();
		public static Ticket freeEquipmentTicket = new();
		public static Ticket freeEquipmentTicketAD = new();
		public static int playerEliteStack = 0;
		public static int playerEliteStackMax = 0;
		public static int equipmentEliteStack = 0;
		public static int equipmentEliteStackMax = 0;
		// public static int hatStack = 0;
		// public static int hatStackMax = 0;

		// - [ ] 젬
		public static List<GoldInfo> goldTable = new List<GoldInfo>();
		public static string goldAdRemainTime = "";
		public static bool doubleGoldOnce = false;

		// - [ ] 골드
		public static List<DollarInfo> dollarTable = new List<DollarInfo>();
		// - [ ] 스타터팩
		// public static StarterPackInfo staterPackInfo = new StarterPackInfo();
		// public static BasketBallPackInfo basketballPackInfo = new BasketBallPackInfo();

		// - [ ] 데일리스페셜
		public const int dailySpecialCount = 3;
		public static List<DailySpecialInfo> dailySpecialTable = new List<DailySpecialInfo>();

		// 데일리스페셜 종료시간
		public static string dailySpecialEndTime = ""; 
		public static bool newDailySpecial = false;

		// 리프레시 카운트(0이면 광고로 리프레시할 수 있다.)
		public static int dailyRefresh = 0;

		public static int freeChestPrice = 0;


		// 구매자 무료 선물 정보(타입, 파람, 넘)
		public static List<(int, int, int)> payingUserGiftInfo = new List<(int, int, int)>();


		public static bool IsAvailableGoldAd() {
			return dcUtil.GetElapseTime(BF.Data.Shop.goldAdRemainTime) > 0 || BF.Data.Shop.goldAdRemainTime == "";
		}


        public static void SetData(JSONNode json) {
			// if(json["superdraft"] != null) {
			// 	superDraftTable.Clear();
			// 	var list = json["superdraft"]["list"];
			// 	for(int i = 0; i < list.Count; ++i) {
			// 		var info = new DraftInfo();
			// 		info.slotId = i+1;
			// 		info.itemId = list[i][0].AsInt;
			// 		info.slotBuy = list[i][1].AsInt;
			// 		info.priceType = list[i][2].AsInt;
			// 		info.price = list[i][3].AsInt;
			// 		info.isNew = list[i][4].AsInt;
			// 		// dcUtil.Log(info.slotId);
			// 		superDraftTable.Add(info);
			// 	}
			// 	superDraftTimeBegin = dcUtil.ToLocalTime(json["superdraft"]["timeBegin"]);
			// 	superDraftTimeEnd = dcUtil.ToLocalTime(json["superdraft"]["timeEnd"]);

			// 	// dcUtil
			// 	superDraftAvailable = true;

			// 	// superDraftLeagueFrom = json["superdraft"]["timeEnd"].AsInt;
			// 	// superDraftLeagueTo = json["superdraft"]["timeEnd"].AsInt;
			// } else {
			// 	superDraftAvailable = false;
			// }
			if(json["draft"] != null) {
				draftTable.Clear();
				var list = json["draft"]["list"];
				for(int i = 0; i < list.Count; ++i) {
					var info = new DraftInfo();
					info.slotId = i+1;
					info.itemId = list[i][0].AsInt;
					info.buyCount = list[i][1].AsInt;
					info.buyMax = list[i][2].AsInt;
					// info.priceType = list[i][2].AsInt;
					info.price = list[i][3].AsInt;
					// dcUtil.Log(info.slotId);
					draftTable.Add(info);
				}
				draftRegenTime = dcUtil.ToLocalTime(json["draft"]["time"]);
				draftRefresh = json["draft"]["re"].AsInt;

				switch(League.league) {
					case 1:case 2:case 3:	draftLeagueFrom = 1; draftLeagueTo = 3; break;
					case 4:case 5:			draftLeagueFrom = 4; draftLeagueTo = 5; break;
					case 6:					draftLeagueFrom = 6; draftLeagueTo = 6; break;
				}
			}
			if(json["playerpackV2"] != null) {
				playerPackTable.Clear();
				var jsonCardPack = json["playerpackV2"]["cardPack"];
				for(int i = 0; i < jsonCardPack.Count; ++i) {
					var info = new ShopBoxInfo();
					info.boxId = jsonCardPack[i][0].AsInt;
					info.price = jsonCardPack[i][1].AsInt;
					info.rewardAmount1 = jsonCardPack[i][2].AsInt + jsonCardPack[i][3].AsInt;
					playerPackTable.Add(info);
				}
				equipmentTable.Clear();
				var jsonEquipPack = json["playerpackV2"]["equipPack"];
				for(int i = 0; i < jsonEquipPack.Count; ++i) {
					var info = new ShopBoxInfo();
					info.boxId = jsonEquipPack[i][0].AsInt;
					info.price = jsonEquipPack[i][1].AsInt;
					info.rewardAmount1 = jsonCardPack[i][2].AsInt + jsonCardPack[i][3].AsInt;
					equipmentTable.Add(info);
				}
				if(json["playerpackV2"]["info"] != null) {
					var jsonInfo = json["playerpackV2"]["info"];
					if(jsonInfo["ticket"] != null) {
						var ticketCount = jsonInfo["ticket"]["ticket"].AsInt;
						var ticketTime = dcUtil.ToLocalTime(jsonInfo["ticket"]["ticketTimer"].AsString);
						var ticketMax = jsonInfo["ticket"]["ticketMax"].AsInt;
						var ticketRegenMinute = jsonInfo["ticket"]["ticketRegenMinute"].AsInt;
						freePlayerPackTicket.Init(ticketCount, ticketMax, ticketTime, ticketRegenMinute, ticketMax, 1, TicketTimerBeginType.WhenTicketIsZero, TicketFillType.ReachTimeFillOnce);
						// freePlayerPackTicket.PrintInfo();
					}
					if(jsonInfo["freePackAd"] != null) {
						var ticketCount = 0;
						var ticketTime = dcUtil.ToLocalTime(jsonInfo["freePackAd"].AsString);
						var ticketMax = 1;
						var ticketRegenMinute = 1440;
						freePlayerPackTicketAD.Init(ticketCount, ticketMax, ticketTime, ticketRegenMinute, ticketMax, 1, TicketTimerBeginType.WhenTicketIsZero, TicketFillType.ReachTimeFillOnce);
						// freePlayerPackTicketAD.PrintInfo();
					}
					if(jsonInfo["equipmentFree"] != null) {
						var ticketCount = 0;
						var ticketTime = dcUtil.ToLocalTime(jsonInfo["equipmentFree"].AsString);
						var ticketMax = 1;
						var ticketRegenMinute = 1440;
						freeEquipmentTicket.Init(ticketCount, ticketMax, ticketTime, ticketRegenMinute, ticketMax, 1, TicketTimerBeginType.WhenTicketIsZero, TicketFillType.ReachTimeFillOnce);
						// freeEquipmentTicket.PrintInfo();
					}
					if(jsonInfo["equipmentAd"] != null) {
						var ticketCount = 0;
						var ticketTime = dcUtil.ToLocalTime(jsonInfo["equipmentAd"].AsString);
						var ticketMax = 1;
						var ticketRegenMinute = 1440;
						freeEquipmentTicketAD.Init(ticketCount, ticketMax, ticketTime, ticketRegenMinute, ticketMax, 1, TicketTimerBeginType.WhenTicketIsZero, TicketFillType.ReachTimeFillOnce);
						// freeEquipmentTicketAD.PrintInfo();
					}
					playerEliteStack = jsonInfo["elitepack_stack"].AsInt;
					playerEliteStackMax = jsonInfo["elitepack_stackmax"].AsInt;
					equipmentEliteStack = jsonInfo["equipment_stack"].AsInt;
					equipmentEliteStackMax = jsonInfo["equipment_stackmax"].AsInt;
					if(jsonInfo["event"] != null) {
						for(var i = 0; i < jsonInfo["event"].Count; ++i) {
							var id = jsonInfo["event"][i][0].AsInt;
							var onoff = jsonInfo["event"][i][1].AsInt == 1;
							var timeBegin = dcUtil.ToLocalTime(jsonInfo["event"][i][2].AsString);
							var timeEnd = dcUtil.ToLocalTime(jsonInfo["event"][i][3].AsString);
							var info = playerPackTable.Find(x=>x.boxId == id);
							if(info != null) {
								info.onoff = onoff;
								info.timeBegin = timeBegin;
								info.timeEnd = timeEnd;
							}
						}
					}
				}
			}

			if(json["freeChestInfo"] != null) {
				freeChestPrice = json["freeChestInfo"]["PRICE"].AsInt;
			}
			if(json["tableGold"] != null) {
				goldTable.Clear();
				int itemId = 1;
				foreach(var token in json["tableGold"].Childs) {
					var info = new GoldInfo();
					info.itemId = itemId++;
					info.num = (int)token["NUM"].AsInt;
					info.num_before = (int)token["NUM_BEFORE"].AsInt;
					info.bonus_rate = (int)token["BONUS_RATE"].AsInt;
					info.priceStr = (string)token["PRICE"].AsString;
					goldTable.Add(info);
				}
			}
			if(json["tableGoldAd"] != null) {
				if(goldTable.Count > 0) {
					var info = goldTable[0];
					var token = json["tableGoldAd"];
					info.num = (int)token["NUM"].AsInt;
					try {
						goldAdRemainTime = dcUtil.ToLocalTime(token["time"]);
					} catch(Exception e) {
						goldAdRemainTime = "";
					}
					// gemTable.Add(info);
				}
			}
			doubleGoldOnce = json["doubleGoldOnce"].AsInt == 1;
			if(json["tableDollar"] != null) {
				dollarTable.Clear();
				int itemId = 1;
				foreach(var token in json["tableDollar"].Childs) {
					var info = new DollarInfo();
					info.itemId = itemId++;
					info.num = (int)token[$"NUM"].AsInt;
					info.num_before = (int)token["NUM_BEFORE"].AsInt;
					info.bonus_rate = (int)token[$"BONUS_RATE"].AsInt;
					info.priceStr = (string)token[$"PRICE"].AsString;
					int.TryParse(token[$"PRICE"].AsString, out info.price);
					dollarTable.Add(info);
				}
			}


			// PrintInfo();
        }

		public static void SetDataExchangeStore(JSONNode json) {
			if(json["list"] != null) {
				exchangestoreTable.Clear();
				var list = json["list"];
				for(int i = 0; i < list.Count; ++i) {
					var info = new ExchangeStoreInfo();
					int index = 0;
					info.slotId = list[i][index++].AsInt;
					info.type = list[i][index++].AsInt;
					info.param = list[i][index++].AsInt;
					info.num = list[i][index++].AsInt;
					info.priceType = list[i][index++].AsInt;
					info.priceParam = list[i][index++].AsInt;
					info.price = list[i][index++].AsInt;
					info.buyType = list[i][index++].AsInt;
					info.buyMaxNum = list[i][index++].AsInt;
					info.slotBuy = list[i][index++].AsInt;
					info.adRefresh = list[i][index++].AsInt;
					exchangestoreTable.Add(info);
				}
				// foreach(var info in exchangestoreTable) {
				// 	dcUtil.Log($"ExchangeStore - [{info.slotId} - {info.type}, {info.param}, {info.num} - {info.priceType}, {info.priceParam}, {info.price} - {info.buyType}, {info.buyMaxNum}, {info.slotBuy}, {info.adRefresh}]");
				// }
			}
			if(json["endTime"] != null) {
				exchangestoreRegenTime = dcUtil.ToLocalTime(json["endTime"]);
				// dcUtil.Log($"ExchangeStore - exchangestoreRegenTime = {exchangestoreRegenTime}");
			}
		}

		public static void SetDataDailySpecial(JSONNode json) {
			var jsonDailySpecial = json;
            if(jsonDailySpecial != null) {
				dailySpecialTable.Clear();
				for(int i = 0; i < Shop.dailySpecialCount; ++i) {
					var info = new DailySpecialInfo();
					info.type = (RewardType)(int)jsonDailySpecial[$"TYPE_{i+1}"].AsInt;
					info.num = (int)jsonDailySpecial[$"NUM_{i+1}"].AsInt;
					info.count = (int)jsonDailySpecial[$"COUNT_{i+1}"].AsInt;
					info.price = (int)jsonDailySpecial[$"PRICE_{i+1}"].AsInt;
					info.priceType = (RewardType)(int)jsonDailySpecial[$"PRICETYPE_{i+1}"].AsInt;
					dailySpecialTable.Add(info);
				}
				dailySpecialEndTime = (string)dcUtil.ToLocalTime(jsonDailySpecial["timeEnd"].AsString);
				newDailySpecial = jsonDailySpecial["newList"].AsBool;
				dailyRefresh = jsonDailySpecial["refresh"].AsInt;
			}
		}

		public static void PrintInfo() {
			dcUtil.Log("playerpackV2");
			foreach(var info in playerPackTable) {
				dcUtil.Log($"[playerpackV2] playerPackTable - {info.boxId} - {info.price}, {info.onoff}, {info.timeBegin}, {info.timeEnd}");
			}
			foreach(var info in equipmentTable) {
				dcUtil.Log($"[playerpackV2] equipmentTable - {info.boxId} - {info.price}");
			}
			freePlayerPackTicket.PrintInfo();
			freePlayerPackTicketAD.PrintInfo();
			freeEquipmentTicket.PrintInfo();
			freeEquipmentTicketAD.PrintInfo();
			dcUtil.Log($"[playerpackV2] playerEliteStack - {playerEliteStack} / {playerEliteStackMax}");
			dcUtil.Log($"[playerpackV2] equipmentEliteStack - {equipmentEliteStack} / {equipmentEliteStackMax}");

			// foreach(var info in superDraftTable) {
			// 	dcUtil.Log($"superdraft - {info.slotId} - {info.itemId}");
			// }
			foreach(var info in draftTable) {
				dcUtil.Log($"draft - {info.slotId} - {info.itemId}");
			}
			foreach(var info in exchangestoreTable) {
				dcUtil.Log($"exchangestoreTable - {info.slotId} - {info.type}, {info.num}, {info.param}, {info.priceType}, {info.price}");
			}
			// foreach(var info in playerPackTable) {
			// 	dcUtil.Log($"playerPackTable - {info.boxId} - {info.price}, {info.rewardAmount1}, {info.rewardAmount2}, {info.pack1}, {info.pack2}, {info.pack3}, {info.pack4}, {info.pack5}");
			// }
			dcUtil.Log($"tableGold");
			foreach(var info in goldTable) {
				dcUtil.Log($"{info.name}, {info.num}, {info.num_before}, {info.bonus_rate}, {info.priceStr}");
			}
			dcUtil.Log($"doubleGoldOnce - {doubleGoldOnce}");
			dcUtil.Log($"tableDollar");
			foreach(var info in dollarTable) {
				dcUtil.Log($"{info.name}, {info.num}, {info.num_before}, {info.bonus_rate}, {info.priceStr}");
			}
		}

		public static void UpdateDraftInfo(int slot, int price, int buyCount) {
			var info = draftTable.Find(x=>x.slotId == slot);
			if(info != null) {
				info.price = price;
				info.buyCount = buyCount;
			}
		}
		public static ExchangeStoreInfo GetExchangeStoreInfo(int id) {
			return exchangestoreTable.Find(x=>x.slotId == id);
		}
		public static void SetAsRefreshedExchangeStore(int id) {
			var info = exchangestoreTable.Find(x=>x.slotId == id);
			if(info != null) {
				info.adRefresh = 1;
				info.slotBuy = 0;
			}
		}
    }
}
