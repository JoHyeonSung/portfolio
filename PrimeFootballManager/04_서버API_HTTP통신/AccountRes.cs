using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using SimpleJSON;
using BB;

namespace BF.Http {
    public class AccountRes
    {
        public static void Create(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);

            // dcUtil.Log(data);

            string userKey = json["userKey"].AsString;
            string secretKey = json["secretKey"].AsString;

            // dcUtil.Log($"{userKey}");
            // dcUtil.Log($"{secretKey}");
            
            PlayerPrefs.SetString("USERKEY", userKey);
            PlayerPrefs.SetString("SECRETKEY", secretKey);
        }

        public static void CreateBeta(int errorCode, string data) {
            var json = JSON.Parse(data);

            string userKey = json["userKey"].AsString;
            string secretKey = json["secretKey"].AsString;
            
            PlayerPrefs.SetString("USERKEY", userKey);
            PlayerPrefs.SetString("SECRETKEY", secretKey);
        }

        public static void Login(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);

            string sessionKey = json["sessionKey"].AsString;
            int reqseq = json["reqseq"].AsInt;
                    
            HttpRequest.Instance._sessionKey = sessionKey;
            HttpRequest.Instance._reqSeq = reqseq;
        }

        public static void TermsAgree(int errorCode, string data) {
            if(errorCode > 0)
                return;

            PlayerPrefs.SetInt("TERMSAGREE", 1);
            
        }

        public static void GetInfo(int errorCode, string data) {
            if(errorCode > 0)
                return;

            // dcUtil.Log(data);
            var json = JSON.Parse(data);

            BF.Data.Account.SetData(json);

            // if(json["league"] != null) {
            //     var jsonData = json["league"];
            //     BF.Data.League.SetData(jsonData);
            // }

            if(json["player"] != null) {
                var jsonData = json["player"];
                if(jsonData["list"] != null) BF.Data.PlayerList.SetData(jsonData["list"]);
                if(jsonData["maxAmount"] != null) BF.Data.PlayerList.SetDataMaxPiece(jsonData["maxAmount"]);
                if(jsonData["maxLv"] != null) BF.Data.PlayerList.maxLevel = jsonData["maxLv"].AsInt;
            }

            if(json["deck"] != null) {
                var jsonData = json["deck"];
                BF.Data.DeckPreset.SetData(jsonData);
            }

        }

        public static void GetInfos(int errorCode, string data) {
            if(errorCode > 0)
                return;

            // dcUtil.Log(data);
            var json = JSON.Parse(data);

            // if(json["shop"] != null) {
            //     BF.Data.Shop.SetData(json["shop"]);
            // }
            if(json["mission"] != null) {
                BF.Data.DailyMission.SetData(json["mission"]);
            }
            if(json["mission_guide"] != null) {
                BF.Data.GuideMission.SetData(json["mission_guide"]);
            } else {
                BF.Data.GuideMission.isDone = true;
            }
            if(json["adReward"] != null) {
                BF.Data.AdReward.SetData(json["adReward"]);
            }
            if(json["giftCount"] != null) {
                BF.Data.GiftBox.giftCount = json["giftCount"]["count"].AsInt;
            }
            if(json["getMailBox"] != null) {
                BF.Data.MailBox.SetData(json["getMailBox"]);
                // BF.Data.MailBox.newNotice = BF.Data.MailBox.list.Count > 0;
            }
            if(json["battlepass"] != null) {
                BF.Data.BattlePass.SetData(json["battlepass"]);
            }

            if(json["built"] != null) {
                BF.Data.Built.SetData(json["built"]);
            }

            // if(json["spinInfo"] != null) {
            //     BF.Data.Spin.SetData(json["spinInfo"]);
            // }

            // if(json["frontPopup"] != null) {
            //     BF.Data.ShopEventNewInfo.eventPopupId = json["frontPopup"]["popupid"].AsInt;
            // } else {
            //     BF.Data.ShopEventNewInfo.eventPopupId = 0;
            // }

            // if(json["attendance"] != null) {
            //     BF.Data.Attendance.SetData(json["attendance"]);
            // } else {
            //     BF.Data.Attendance.isAttendance = true;
            // }

        }

        public static void GetInfoStep1(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);

            if(json["shopInfo"] != null) {
                BF.Data.Shop.SetData(json["shopInfo"]);
            }

            if(json["shopPackInfo"] != null) {
                BF.Data.ShopPackages.SetData(json["shopPackInfo"]);
            }

            if(json["getExchangeStoreTable"] != null) {
                BF.Data.Shop.SetDataExchangeStore(json["getExchangeStoreTable"]);
            }
            
            if(json["battlepass"] != null) {
                BF.Data.BattlePass.SetData(json["battlepass"]);
            }

            if(json["built"] != null) {
                BF.Data.Built.SetData(json["built"]);
            }

            if(json["trainList"] != null) {
                Data.Built.SetDataTraining(json["trainList"]);
            }

            if(json["getAttackPattern"] != null) {
                if(json["getAttackPattern"]["list"] != null) {
                    BF.Data.AttackPatternList.SetData(json["getAttackPattern"]["list"]);
                }
            }

            if(json["getStrategy"] != null) {
                if(json["getStrategy"]["list"] != null) {
                    BF.Data.StrategyList.SetData(json["getStrategy"]["list"]);
                }
            }

            if(json["equipment"] != null) {
                BF.Data.EquipmentList.SetData(json["equipment"]);
            }

            if(json["inventory"] != null) {
                BF.Data.Inventory.SetData(json["inventory"]);
            }

            if(json["stadium"] != null) {
                BF.Data.StadiumList.SetData(json["stadium"]);
            }

        }

        public static void GetInfoStep2(int errorCode, string data) {
            if(errorCode > 0)
                return;

            // dcUtil.Log(data);
            var json = JSON.Parse(data);

            if(json["arena"] != null) {
                BF.Data.Arena.SetData(json["arena"]);
            }
            if(json["mainMissionList"] != null) {
                BF.Data.ArenaMissionList.SetData(json["mainMissionList"]);
            }
            if(json["trophyMission"] != null) {
                BF.Data.ArenaMissionList.SetDataTrophyMission(json["trophyMission"]);
            }
            if(json["guideMission"] != null) {
                BF.Data.GuideMission.SetData(json["guideMission"]);
            } else {
                BF.Data.GuideMission.isDone = true;
            }
            if(json["dailyMission"] != null) {
                BF.Data.DailyMission.SetData(json["dailyMission"]);
            }
            if(json["mission_league"] != null) {
                BF.Data.LeagueMission.SetData(json["mission_league"]);
            } else {
                BF.Data.LeagueMission.Clear();
            }

            if(json["mission_day7"] != null) {
                BF.Data.MissionDay7.SetData(json["mission_day7"]);
            } else {
                BF.Data.MissionDay7.Clear();
            }

            if(json["achievements"] != null) {
                BF.Data.Achievement.SetData(json["achievements"]);
            }

            if(json["spin"] != null) {
                BF.Data.Spin.SetData(json["spin"]);
            }

            if(json["adReward"] != null) {
                BF.Data.AdReward.SetData(json["adReward"]);
            }

            if(json["friend"] != null) {
                Data.FriendList.SetData(json["friend"]);
            }

            if(json["friend_mission"] != null) {
                Data.FriendList.SetDataMission(json["friend_mission"]);
            }

            if(json["leagueRewardInfo"] != null) {
                BF.Data.LeagueRewardInfoList.SetData(json["leagueRewardInfo"]);
            }

            if(json["winStreak"] != null) {
                BF.Data.Arena.winStreak.SetDataTable(json["winStreak"]);
            }

            if(json["toresult"] != null) {
                BF.Data.ToResultTicket.SetData(json["toresult"]);
            }
        }
        public static void GetTicketToResult(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);
            BF.Data.ToResultTicket.SetData(json);
        }
        
        public static void GetPrevSeasonResultInfo(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);
            BF.Data.LeagueSeasonReward.SetData(json);
            //     BF.Data.LeagueSeasonReward.isAvailable = true;
            // } else {
            //     BF.Data.LeagueSeasonReward.isAvailable = false;
            // }
        }

        public static void GetPrevSeasonResultReward(int errorCode, string data)
        {
            if (errorCode > 0)
                return;

            var json = JSON.Parse(data);
            BF.Data.Reward.SetData(json);
            BF.Data.LeagueSeasonReward.isAvailable = false;
            BF.Data.Arena.seasonReward = false;
        }
        
        public static void GetUserInfo(int errorCode, string data) {
            var json = JSON.Parse(data);
            BF.Data.RankingUserInfo.SetData(json["info"]);
        }

        public static void GetUserHistory(int errorCode, string data)
        {
            if (errorCode > 0)
                return;

            var json = JSON.Parse(data);
            BF.Data.UserHistory.SetData(json);
        }

        public static void GetSeasonRecord(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);
            BF.Data.SeasonRecord.SetData(json);
        }

        public static void UpdateThum(int errorCode, string data) {
            if(errorCode > 0)
                return;

        }


        public static void ChangeNick(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);
            PlayerPrefs.SetString("NICK", json["nick"].AsString);
            
            // BF.Data.Account.nick = json["nick"].ToString();

            // BF.Data.Account.nickChangeCount = 1;
        }

        public static void ChangeThumOnUserInfo(int errorCode, string data) {
            if(errorCode > 0)
                return;

            Data.Account.emblemChangeCount++;
            var json = JSON.Parse(data);
            var thumId = json["thum"].AsInt;
            Data.Account.emblem = thumId;
            // IngameInfo.Instance.me.emblem = thumId;
            // dcUtil.Log($"change emblem = {Data.Account.emblem}");

            Http.Account.EventLog($"CHANGE_EMBLEM_{thumId}", bUnique:true);
        }


        public static void ChangeNickOnUserInfo(int errorCode, string data) {
            if(errorCode > 0)
                return;

            Data.Account.nickChangeCount++;
            var json = JSON.Parse(data);
            var nick = json["nick"].AsString;
            PlayerPrefs.SetString("NICK", nick);
            Data.Account.nick = nick;
            // IngameInfo.Instance.me.nick = nick;

            Http.Account.EventLog($"CHANGE_NICK", bUnique:true);
        }

        public static void SetFacebookId(int errorCode, string data) {
            if(errorCode > 0) {
                return;
            }

            PlayerPrefs.SetInt("FacebookLogin", 1);
        }

        public static void GetFacebookId(int errorCode, string data) {
            if(errorCode > 0) {
                return;
            }

            var json = JSON.Parse(data);

            /*
                userKey : result[0].userKey,
				secretKey : result[0].secretKey,
				level : result[0].level,
				nick : result[0].nick,
            */

            PlayerPrefs.DeleteAll();

            string userKey = json["userKey"].AsString;
            string secretKey = json["secretKey"].AsString;
            
            PlayerPrefs.SetString("USERKEY", userKey);
            PlayerPrefs.SetString("SECRETKEY", secretKey);

            string nick = json["nick"].AsString;
            if(nick.Length > 0)
                PlayerPrefs.SetString("NICK", nick);
        }
        public static void SetAppleId(int errorCode, string data) {
            // UserDefault::getInstance()->setIntegerForKey("GAMECENTER", 1);
            if(errorCode > 0) {
                return;
            }

            BF.Data.Account.appleLogin = true;
            GameInfo.LogEvent("LOGIN_APPLE", LogEventType.Unique);
        }

        public static void GetAppleId(int errorCode, string data) {
            if(errorCode > 0) {
                return;
            }

            var json = JSON.Parse(data);

            PlayerPrefs.DeleteAll();

            string userKey = json["userKey"].AsString;
            string secretKey = json["secretKey"].AsString;
            
            PlayerPrefs.SetString("USERKEY", userKey);
            PlayerPrefs.SetString("SECRETKEY", secretKey);

            string nick = json["nick"].AsString;
            if(nick.Length > 0)
                PlayerPrefs.SetString("NICK", nick);
        }
        public static void SetGooglePlayId(int errorCode, string data) {
            if(errorCode > 0) {
                return;
            }

            BF.Data.Account.googleLogin = true;

            // dcUtil.Log(data);
            // { nick: '두철_1', nick_open: '두철' }
            // var json = JSON.Parse(data);
            GameInfo.LogEvent("LOGIN_GOOGLE", LogEventType.Unique);
        }
        public static void GetByGooglePlayId(int errorCode, string data) {
            if(errorCode > 0) {
                return;
            }

            var json = JSON.Parse(data);

            PlayerPrefs.DeleteAll();

            string userKey = json["userKey"].AsString;
            string secretKey = json["secretKey"].AsString;
            
            PlayerPrefs.SetString("USERKEY", userKey);
            PlayerPrefs.SetString("SECRETKEY", secretKey);

            string nick = json["nick"].AsString;
            if(nick.Length > 0)
                PlayerPrefs.SetString("NICK", nick);
        }

        public static void GetLoginReward(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);
            BF.Data.Reward.SetData(json);
        }

        public static void OfflineEnd(int errorCode, string data) {
            if(errorCode > 0)
                return;

            var json = JSON.Parse(data);
            if(json["reward"] == null)
                return;

            BF.Data.Reward.Clear();
            BF.Data.Reward.SetData(json);
            BF.Data.Reward.SetNextRewardList();
            var reward = BF.Data.Reward.Pop();
            if(reward == null)
                return;
            BF.Data.Account.offlineEarning = reward.num;
            // dcUtil.Log($"offlineEarning = {BF.Data.Account.offlineEarning}");
        }


    }

}
