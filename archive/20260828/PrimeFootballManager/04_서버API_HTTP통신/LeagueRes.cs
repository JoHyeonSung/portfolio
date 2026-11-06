using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using SimpleJSON;
using System.Linq;

namespace BF.Http {
    public class LeagueRes
    {
		public static void BeginGame(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            if(json["card"] != null && Data.League.oppInfo != null) {
                int i = 0; 
                Data.League.oppInfo.yellowCardThisGame = json["card"][i++].AsInt;
                Data.League.oppInfo.redCardThisGame = json["card"][i++].AsInt;
                Data.League.oppInfo.opponentYellowCardThisGame = json["card"][i++].AsInt;
                Data.League.oppInfo.opponentRedCardThisGame = json["card"][i++].AsInt;
                // dcUtil.Log(Data.League.oppInfo.yellowCardThisGame);
                // dcUtil.Log(Data.League.oppInfo.redCardThisGame);
                // dcUtil.Log(Data.League.oppInfo.opponentYellowCardThisGame);
                // dcUtil.Log(Data.League.oppInfo.opponentRedCardThisGame);
            } else {
                if(Data.League.oppInfo != null) {
                    Data.League.oppInfo.yellowCardThisGame = 0;
                    Data.League.oppInfo.redCardThisGame = 0;
                    Data.League.oppInfo.opponentYellowCardThisGame = 0;
                    Data.League.oppInfo.opponentRedCardThisGame = 0;
                }
            }
            BF.Data.LeagueGameResult.rewardPatternBonus = 0;
        }
        public static void EndGame(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            // BF.Data.Reward.Clear();
            BF.Data.LeagueGameResult.SetData(json);
            if(json["bpInfo"] != null)
                BF.Data.BattlePass.SetData(json["bpInfo"]);
        }
        public static void EndGameRegular(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);
            if(json["win"] != null) {
                int win = json["win"].AsInt;
                if(win == 1) {
			        Data.Achievement.IncreaseCounter(Data.AchievementsType.WinRegularGame);
                }
            }
            BF.Data.DailyMission.IncreaseCounter(BF.Data.DailyMissionType.PlayRegularGame);
            BF.Data.DailyMission.UpdateMissionState();
            BF.Data.LeagueMission.IncreaseCounter(BF.Data.LeagueMissionType.PlayRegularGame);

            GameInfo.LogEvent("GAME_REGULAR", LogEventType.Normal);
            if(PlayerPrefs.GetInt("CHECK_PLAYCOUNT_REGULAR", 0) == 1) {
                var count = PlayerPrefs.GetInt("PLAYCOUNT_REGULAR", 0);
                if(count < 20) {
                    PlayerPrefs.SetInt("PLAYCOUNT_REGULAR", count+1);
                    GameInfo.LogEvent($"GAME_REGULAR_GAME_{count+1}", LogEventType.Unique);
                } else {
                    PlayerPrefs.DeleteKey("CHECK_PLAYCOUNT_REGULAR");
                    PlayerPrefs.DeleteKey("PLAYCOUNT_REGULAR");
                }
            }
        }
        public static void EndGameFriendly(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);
            if(json["win"] != null) {
                int win = json["win"].AsInt;
                if(win == 1) {
			        Data.Achievement.IncreaseCounter(Data.AchievementsType.WinFriendlyGame);
                }
            }
        }
        public static void GetPatternBonus(int errorCode, string data) {
            if(errorCode > 0) {
                BF.Data.LeagueGameResult.rewardPatternBonus = 0;
                return;
            }

			var json = JSON.Parse(data);
            BF.Data.Reward.SetDataAsset(json);
            if(json["income"] != null) {
                switch(GameInfo.Instance.gameType) {
                    case GameType.Regular:
                    case GameType.LeagueChallenge:
                        BF.Data.LeagueGameResult.rewardPatternBonus = json["income"].AsInt;
                        break;
                    case GameType.PrimeLeague:
                        BF.Data.ArenaResult.rewardPatternBonus = json["income"].AsInt;
                        break;
                    default:
                        BF.Data.LeagueGameResult.rewardPatternBonus = 0;
                        break;
                }
                // if(BF.Data.LeagueGameResult.rewardPatternBonus == 0)
                //     dcUtil.LogError("income is zero");
            }
        }
        public static void SelectStrategyCardOneMore(int errorCode, string data) {
            if(errorCode > 0) {
                return;
            }

			var json = JSON.Parse(data);
            BF.Data.Reward.SetDataAsset(json);
        }
        public static void GainClutchIncome(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.Reward.SetDataAsset(json);
            // if(json["income"] != null && json["income"].AsInt == 0)
            //     dcUtil.LogError("income is zero");

        }

        public static void GetBoxReward(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.Reward.Clear();
            BF.Data.LeagueGameResult.boxReward = true;
            BF.Data.Reward.SetBoxRewardData(json);
            BF.Data.LeagueGameResult.boxRewardTwiceKey = json["twiceKey"].AsString;
            // dcUtil.Log($"rewardTwiceKey={BF.Data.LeagueGameResult.rewardTwiceKey}");
        }

        public static void GetUserRanking(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.UserRanking.ranking.SetData(json);
        }
        public static void GetRanking(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.LeagueRanking.ranking.SetData(json);
        }

        public static void GetUserInfo(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);
            BF.Data.RankingUserInfo.SetDataGroupMember(json["info"]);
        }

        public static void GetPlayoffTable(int errorCode, string data) {
            if(errorCode > 0)
                return;

            if(data.Length == 0) {
                BF.Data.LeaguePlayoff.table.Clear();
            } else {
                var json = JSON.Parse(data);
                if(json.Childs.Count() > 0) {
                    BF.Data.LeaguePlayoff.table.SetData(json);
                } else {
                    BF.Data.LeaguePlayoff.table.Clear();
                }
            }
        }

        public static void GetOpponentInfo(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            // BF.Data.League.SetData(json);
            // oppInfoRegular.SetData(json);
			BF.Data.League.oppInfo.SetDataV2(json);
            BF.Data.League.oppInfo.SelectStrongDeck();
        }
        public static void GetLeagueInfo(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.League.SetData(json);
        }
        public static void GetLeagueRewardInfo(int errorCode, string data) {
            if(errorCode > 0)
                return;

            // dcUtil.Log(data);

			var json = JSON.Parse(data);
            BF.Data.LeagueRewardInfoList.SetData(json);
        }
        public static void GetSeasonReward(int errorCode, string data) {
            if(errorCode > 0)
                return;

            // dcUtil.Log(data);

			var json = JSON.Parse(data);
            BF.Data.LeagueSeasonReward.SetDataSeasonReward(json);
        }
        public static void GetPlayInfo(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.PlayInfoList.SetData(json);
        }
        public static void GetPlayInfoPrev(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.PlayInfoList.SetData(json);
        }


        public static void GetPrevRanking(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.LeagueRankingPrev.ranking.SetData(json);
        }



        public static void GetHeadToHeadRecord(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            var win = json["win"].AsInt;
            var lose = json["lose"].AsInt;
            var draw = json["draw"].AsInt;

            BF.Data.League.oppInfo.win = win;
            BF.Data.League.oppInfo.lose = lose;
            BF.Data.League.oppInfo.draw = draw;

            // dcUtil.Log(win);
            // dcUtil.Log(lose);
            // dcUtil.Log(draw);
        }

        public static void GetSeasonRecord(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.SeasonRecord.SetData(json);
        }

        public static void GetVRing(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            var itemId = json["id"].AsInt;
            var p = BF.Data.PlayerList.Get(itemId);
            if(p != null) {
                // p.vrings.Clear();
                // foreach(var t in json["vring"].Childs)
                //     p.vrings.Add(t.AsInt);

                for(var i = 0; i < json["vring"].Childs.Count(); ++i)
                    p.vrings[i] = json["vring"][i].AsInt;
            }
        }
        public static void GetTableClubValue(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.ClubValue.SetData(json);
        }        

        public static void GetDailyWinReward(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.Reward.SetData(json);
            BF.Data.League.todayWinRewardStep = json["step"].AsInt;
        }        

        public static void GetOfflineMatch(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.OfflineMatch.SetData(json);
            // BF.Data.SeasonRecord.SetData(json);
        }
        public static void GainOfflineMatch(int errorCode, string data) {
            if(errorCode > 0)
                return;

			var json = JSON.Parse(data);
            BF.Data.Reward.SetData(json);
            // BF.Data.SeasonRecord.SetData(json);
        }

    }

}
