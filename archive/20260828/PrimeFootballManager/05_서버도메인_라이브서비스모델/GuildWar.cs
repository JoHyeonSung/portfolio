using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using SimpleJSON;
using Unity.Collections;
using System;
using UnityEngine.Rendering;
using System.Security.Policy;

namespace BF.Data {
    public enum GuildWarRole {
        Leader = 1,
        Member,
    }
    public enum GuildWarMatchType {
        Leader = 1,
        Free,
    }

    public enum GuildWarSeasonState {
        OffSeason = 1,
        InSeason = 2,
        EndSeason = 3,
    }

    public enum GuildWarRewardBoxType {
        Win = 1,
        Lose = 2,
    }

    public enum GuildWarPrevResultState {
        NotPlayed = 0,
        Played,
    }

    public class GuildWar {
        public static bool bActive = false;
        // 시즌정보
        public static GuildWarSeason seasonInfo = null;

        // 길드전 매칭 정보
        public static GuildWarMatch matchInfo = null;
        public static bool bFailMatch = false;

        // 지난 시즌 결과
        public static GuildWarSeasonResult seasonResult = null;
        // 길드전 전적 리스트
        public static List<GuildWarMatchRecord> matchRecords = null;

        // 길드전 맴버
        public static List<GuildWarMember> members = null;
    
        // 대장전 및 자유대전 리스트
        public static List<GuildWarBattleRecord> battleRecords = null;

        // 길드전 랭킹
        public static List<GuildWarRank> ranking = null;

        // 길드전 보상테이블
        public static List<GuildWarRewardTable> rewardTable = null;
        // 티어 테이블
        public static List<GuildWarTierTable> tierTable = null;

        public static LeagueOpponentInfo oppInfo = null;
        public static GuildWarGameResult gameResult = null;

        public static GuildWarPrevResultState GetPrevResultState() => matchInfo == null ? GuildWarPrevResultState.NotPlayed : GuildWarPrevResultState.Played;

        public static void Clear() {
            bActive = false;
            bFailMatch = false;
            seasonInfo = null;
            matchInfo = null;
            seasonResult = null;
            matchRecords = null;
            members = null;
            battleRecords = null;
            ranking = null;
            rewardTable = null;
            tierTable = null;
            oppInfo = null;
            gameResult = null;
        }

        public static void SetMatchRecord(JSONNode json) {
			if(json["list"] != null) {
				if(Data.GuildWar.battleRecords == null) 
					Data.GuildWar.battleRecords = new();
				else
					Data.GuildWar.battleRecords.Clear();

                bool needRecord = false;
				foreach(var child in json["list"].Childs) {
					var info = new GuildWarBattleRecord();
					info.SetData(child);
					Data.GuildWar.battleRecords.Add(info);
                    if(info.type == GuildWarMatchType.Leader)
                        needRecord = true;
				}

                if(needRecord) {
                    for(var seq = 0; seq < 5; ++seq) {
                        var list = Data.GuildWar.battleRecords.Where(x=>x.seq == seq+1).OrderBy(x=>x.day).ToList();
                        foreach(var info in list) {
                            switch(info.win) {
                                case 1: list.ForEach(x=>{
                                        if(x.day >= info.day) x.info.win++;
                                    });
                                    break;
                                case 2: list.ForEach(x=>{
                                        if(x.day >= info.day) x.info.lose++;
                                    });
                                    break;
                                case 3: list.ForEach(x=>{
                                        if(x.day >= info.day) x.info.draw++;
                                    });
                                    break;
                            }
                        }
                    }
                }
			}
		}

        public static int CalculateTier(int trophy) {
            int tier = 1;
            if(tierTable != null) {
                GuildWarTierTable table = null;
                foreach(var t in tierTable) {
                    if(t.trophy < trophy) {
                        table = t;
                    } else {
                        break;
                    }
                }
                if(table != null) {
                    tier = table.tier;
                }
            }
            return tier;
        }
    }

    public class GuildWarSeason {
        public int season;

        public string startAt;
        public string endAt;

        public string registStartAt;
        public string day1StartAt;
        public string day2StartAt;
        public string day3StartAt;

        public GuildWarSeasonState state = GuildWarSeasonState.OffSeason;
        public int day = 1;

        public bool bRegister = false;
        
        public void SetData(JSONNode json) {
            season = json["season"].AsInt;
            startAt = dcUtil.ToLocalTime(json["startAt"].AsString);
            endAt = dcUtil.ToLocalTime(json["endAt"].AsString);
            registStartAt = dcUtil.ToLocalTime(json["registStartAt"].AsString);
            day1StartAt = dcUtil.ToLocalTime(json["day1StartAt"].AsString);
            day2StartAt = dcUtil.ToLocalTime(json["day2StartAt"].AsString);
            day3StartAt = dcUtil.ToLocalTime(json["day3StartAt"].AsString);
            state = (GuildWarSeasonState)json["state"].AsInt;
            day = json["day"].AsInt;
        }
    }

    public class GuildWarMember : GuildMember {
        public int win = 0;
        public int lose = 0;
        public int draw = 0;
        public int score = 0;

        public override void SetData(JSONNode json) {
            base.SetData(json);
            this.win = json["win"].AsInt;
            this.lose = json["lose"].AsInt;
            this.draw = json["draw"].AsInt;
        }
    };


    public class GuildWarTeam : GuildInfo {
        // 시즌에 획득한 길드 포인트
        public int tier = 1;
        public int seasonPoint = 0;
        public override void SetData(JSONNode json) {
            this.name = json["name"].AsString;
            this.emblem = json["emblem"].AsInt;
            this.guildId = json["guildId"].AsInt;
            this.memberCount = json["memberCount"].AsInt;
            if(json["totalTrophy"] != null) this.totalTrophy = json["totalTrophy"].AsInt;
            if(json["trophy"] != null) this.totalTrophy = json["trophy"].AsInt;
            this.tier = json["tier"].AsInt;
            this.seasonPoint = json["point"].AsInt;
            tier = GuildWar.CalculateTier(totalTrophy);
        }
    }

    public class GuildWarMatch {
        public GuildWarTeam info = new();
        public GuildWarTeam oppInfo = null;
        // 
        public int win = 0;

        public GuildWarRole role = 0;

        public int leaderSeq = 0;
        public int leaderPlayCount = 0;
        public int leaderPlayCountMax = 0;
        public int freePlayCount = 0;
        public int freePlayCountMax = 0;

        public virtual void SetData(JSONNode json) {
            if(json["matchInfo"] != null) {
                info.SetData(json["matchInfo"]);
                if(json["matchInfo"]["oppInfo"] != null) {
                    if(oppInfo == null)
                        oppInfo = new();
                    oppInfo.SetData(json["matchInfo"]["oppInfo"]);
                } else {
                    oppInfo = null;
                }
            }
            win = json["win"].AsInt;
        }
    }

    public class GuildWarMatchRecord : GuildWarMatch {
        public int season;
        public int winPoint = 0;
        public string time;
        
        public override void SetData(JSONNode json) {
            if(oppInfo == null)
                oppInfo = new();
            var i = 0;
            season = json[i++].AsInt;
            info.guildId = json[i++].AsInt;
            oppInfo.guildId = json[i++].AsInt;
            info.name = json[i++].AsString;
            oppInfo.name = json[i++].AsString;
            info.emblem = json[i++].AsInt;
            oppInfo.emblem = json[i++].AsInt;
            win = json[i++].AsInt;
            info.seasonPoint = json[i++].AsInt;
            oppInfo.seasonPoint = json[i++].AsInt;
            winPoint = json[i++].AsInt;
            info.totalTrophy = json[i++].AsInt;
            oppInfo.totalTrophy = json[i++].AsInt;
            time = dcUtil.ToLocalTime(json[i++].AsString);
        }
    }


    public class GuildWarBattleRecord {
        public int season;
        public GuildWarMatchType type;
        // 경기결과 (0=결과없음, 1=승리, 2=패배, 3=무승부)
        // 0일떄 지나간 날짜의 경기면 기권으로 표시된다.
        public int win;
        public int point;
        public int day;
        // 대장전 순서
        public int seq;
        // 대장전일경우 info에 들어있는 win, lose, draw를 전적으로 연결해준다.
        public GuildWarMember info = new();
        public GuildWarMember oppInfo = new();
        
        public void SetData(JSONNode json) {
            info.nick = json["memberNick"].AsString;
            info.level = json["level"].AsInt;
            info.emblem = json["emblem"].AsInt;
            info.score = json["score"].AsInt;
            info.trophy = json["trophy"].AsInt;
            info.role = (GuildRole)json["position"].AsInt;

            oppInfo.nick = json["oppMemberNick"].AsString;
            oppInfo.level = json["oppLevel"].AsInt;
            oppInfo.emblem = json["oppEmblem"].AsInt;
            oppInfo.score = json["oppScore"].AsInt;
            oppInfo.trophy = json["oppTrophy"].AsInt;
            oppInfo.role = (GuildRole)json["oppPosition"].AsInt;

            season = json["season"].AsInt;
            type = (GuildWarMatchType)json["type"].AsInt;
            win = json["win"].AsInt;
            point = json["point"].AsInt;
            day = json["day"].AsInt;
            seq = json["seq"].AsInt;
        }
    }

    public class GuildWarSeasonResult {
        public int season;
        public GuildWarTeam info = new();
        public GuildWarTeam oppInfo = new();
        public int rankPoint;
        public int win;
        public int rank;
        public int prevRank = 0;
        public int tier = 1;
        public int giftbox;
        public int giftId = 0;
        public int giftGained = 0;
        public string date;

        public List<GuildWarRewardRecord> rewardList;
        
        public void SetData(JSONNode json) {
			if(json["record"] != null) {
                season = json["record"]["season"].AsInt;

                info.guildId = json["record"]["guildId"].AsInt;
                info.name = json["record"]["name"].AsString;
                info.emblem = json["record"]["emblem"].AsInt;
                info.seasonPoint = json["record"]["point"].AsInt;
                info.totalTrophy = json["record"]["trophy"].AsInt;
                // info.tier = json["record"]["tier"].AsInt;
                info.tier = GuildWar.CalculateTier(info.totalTrophy);

                oppInfo.guildId = json["record"]["oppGuildId"].AsInt;
                oppInfo.name = json["record"]["oppName"].AsString;
                oppInfo.emblem = json["record"]["oppEmblem"].AsInt;
                oppInfo.seasonPoint = json["record"]["oppPoint"].AsInt;
                oppInfo.totalTrophy = json["record"]["oppTrophy"].AsInt;
                oppInfo.tier = GuildWar.CalculateTier(oppInfo.totalTrophy);

                win = json["record"]["win"].AsInt;
                rankPoint = json["record"]["winPoint"].AsInt;
                rank = json["record"]["ranking"].AsInt;
                prevRank = json["record"]["prevRanking"].AsInt;
                giftbox = json["record"]["giftbox"].AsInt;
                date = dcUtil.ToLocalTime(json["record"]["time"].AsString);
            }
            if(json["rewardList"] != null) {
                if(rewardList == null) 
					rewardList = new();
                else
					rewardList.Clear();
				foreach(var child in json["rewardList"].Childs) {
					var info = new GuildWarRewardRecord();
					info.SetData(child);
                     info.SetGift(win, giftbox);
					rewardList.Add(info);
				}
            }

            giftId = json["giftId"].AsInt;
            giftGained = json["giftGained"].AsInt;

        }
    }

    // 지난 보상 획득 정보
    public class GuildWarRewardRecord {
        public GuildWarMember member = new();
        public RewardInfo reward = null;
        public int giftId = 0;
        public void SetData(JSONNode json) {
            member.seq = json["memberSeq"].AsInt;
            member.nick = json["nick"].AsString;
            member.level = json["level"].AsInt;
            member.emblem = json["emblem"].AsInt;
            giftId = json["giftId"].AsInt;
        }
        public void SetGift(int win, int boxId) {
            if(GuildWar.rewardTable == null) 
                return;
            var table = GuildWar.rewardTable.Find(x=>x.boxType == (GuildWarRewardBoxType)win && x.boxId == boxId && x.id == giftId);
            if(table != null) {
                reward = table.reward;
            }
        }
    }

    // 티어 테이블
    public class GuildWarTierTable {
        // 보상상자 아이디
        public int boxId;

        // 길드전 티어
        public int tier;
        // 트로피 범위
        public int trophy;

        // 길드전 최종 승리 보상 랭크포인트
        public int rankPoint;

        // 대장전 경기 승리 포인트
        public int leaderPoint;
        // 일반경기 승리 포인트
        public int freePoint;

        public void SetData(JSONNode json) {
            var i = 0; 
            tier = json[i++].AsInt;
            trophy = json[i++].AsInt;
            boxId = json[i++].AsInt;
            rankPoint = json[i++].AsInt;
            leaderPoint = json[i++].AsInt;
            freePoint = json[i++].AsInt;
        }
    }

    // 보상 테이블
    public class GuildWarRewardTable {
        // 승리/패배 보상 상자 타입
        public GuildWarRewardBoxType boxType;
        // 보상상자 아이디
        public int boxId;

        // 보상 아이디
        public int id;
        // 보상 내용
        public RewardInfo reward = new();

        // 보상 분배 수량
        public int number;
        public void SetData(JSONNode json) {
            var i = 0; 
            id = json[i++].AsInt;
            reward.type = (RewardType)json[i++].AsInt;
            reward.param = json[i++].AsInt;
            reward.num = json[i++].AsInt;
            number = json[i++].AsInt;
        }
    }

    // 길드전 랭킹 정보
    public class GuildWarRank {
        public int rank;
        public int guildId;
        public string name;
        public int emblem;
        public int tier;
        public int trophy;
        public int point;
        public void SetData(JSONNode json) {
            int i = 0;
            rank = json[i++].AsInt;
            guildId = json[i++].AsInt;
            point = json[i++].AsInt;
            name = json[i++].AsString;
            emblem = json[i++].AsInt;
            trophy = json[i++].AsInt;
            tier = GuildWar.CalculateTier(trophy);
        }
    }

}
