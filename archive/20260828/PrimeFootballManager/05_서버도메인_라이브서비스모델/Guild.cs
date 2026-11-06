using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using SimpleJSON;
using Unity.Collections;
using System;
using Unity.VisualScripting;

namespace BF.Data {
    public enum GuildJoinStatus {
        NotJoined,    // 미가입
        Requested,    // 요청 보냄
        Joined        // 가입 중
    }


    public enum GuildChatType {
        TYPE_MYMSG = 0,
        TYPE_MSG = 1,
        TYPE_FRIENDLYMATCH_RESULT = 4,
        TYPE_ATTENDANCE = 5,
        TYPE_GUILDWAR_POINT = 6,
        TYPE_GUILDWAR_RESULT = 7,
        TYPE_GUILDWAR_PENALTY = 8,
    }

    public enum GuildRole {
        Master = 1,
        SubMaster,
        Member
    }

    public class GuildInfo {
        public int guildId;
        public string name = "";
        public int emblem = 1;
        public string language;
        public string msg;

        public int joinType;
        public int joinTrophy;

        public int memberCount;
        public int totalTrophy;

        public string createdTime;

        public int activity = 3;

        public List<GuildMember> members = new();
        public GuildPointInfo pointReward;

        public int connectedCount = 0;
        public int attendCount = 0;
        public bool myAttendance = false;            // 내 출석상태
        public bool changedName = false;
        public bool changedMsg = false;


        public virtual void SetData(JSONNode json) {
            this.name = json["name"].AsString;
            this.emblem = json["emblem"].AsInt;
            this.guildId = json["guildId"].AsInt;
            this.language = json["language"].AsString;
            this.msg = json["msg"].AsString;
            this.joinType = json["joinType"].AsInt;
            this.joinTrophy = json["joinTrophy"].AsInt;
            this.memberCount = json["memberCount"].AsInt;
            this.totalTrophy = json["totalTrophy"].AsInt;
            this.createdTime = dcUtil.ToLocalTime(json["createdTime"].AsString);
            if(json["myAttendance"] != null) myAttendance = json["myAttendance"].AsInt == 1;
        }
    }


    public class GuildMember {
        public int seq = 0;
        public int rank = 0;
        public string nick;
        public int level = 0;
        public int emblem;
        public GuildRole role = GuildRole.Member;
        public int trophy = 0;
        public int point = 0;

        public virtual void SetData(JSONNode json) {
            this.seq = json["seq"].AsInt;
            this.nick = json["nick"].AsString;
            this.level = json["level"].AsInt;
            this.emblem = json["emblem"].AsInt;
            this.role = (GuildRole)json["position"].AsInt;
            this.trophy = json["trophy"].AsInt;
            this.point = json["point"].AsInt;
        }
    };

    public class GuildPointReward {
        public int id;
        public RewardType type;
        public int param;
        public int amount;
        public int point;
    }

    public class GuildPointInfo {
        public int myPoint = 0;
        public int myRewardLevel = 0;
        public List<GuildPointReward> rewardLevelPoint = new();
        public string remainTime;

        public void SetData(JSONNode json) {
            this.myPoint = json["point"].AsInt;
            this.myRewardLevel = json["rewardLevel"].AsInt;
            this.remainTime = dcUtil.ToLocalTime(json["remainTime"].AsString);
            if (json["rewardLevelPoint"] != null) {
                this.rewardLevelPoint.Clear();
                foreach (var v in json["rewardLevelPoint"].Childs) {
                    try {
                        var info = new GuildPointReward();
                        this.rewardLevelPoint.Add(info);
                        var i = 0;
                        info.id = v[i++].AsInt;
                        info.type = (RewardType)v[i++].AsInt;
                        info.param = v[i++].AsInt;
                        info.amount = v[i++].AsInt;
                        info.point = v[i++].AsInt;
                    } catch(Exception e) {
                        dcUtil.LogWarning($"길드 포인트보상 오류 - {e}");
                    }
                }
            }
        }
    };

    public class GuildChat {

        // void setData(rapidjson::Value& data);
        // string getPosition();

        public GuildChatType type = GuildChatType.TYPE_MSG;
        public int seq = 0;
        public string msg;
        public string time;
        public GuildMember member;
        public GuildFriendlyMatchInfo matchInfo = null;

        public void SetData(JSONNode json) {
            this.type = (GuildChatType)json["type"].AsInt;
            this.seq = json["seq"].AsInt;
            this.msg = json["msg"].AsString;
            this.time = dcUtil.ToLocalTime(json["time"].AsString);
            var memberSeq = json["memberSeq"].AsInt;
            var memberInfo = GuildList.myGuild.members.Find(x => x.seq == memberSeq);
            if (memberInfo != null) {
                member = memberInfo;
            }
            else {
                member = new();
                member.nick = json["nick"].AsString;
                member.emblem = json["emblem"].AsInt;
            }
            if(json["matchInfo"] != null) {
                if(matchInfo == null)
                    matchInfo = new();
                matchInfo.SetData(json["matchInfo"]);
            }
        }
    };

    public class GuildFriendlyMatchInfo {
        public int memberSeq1;
        public int memberSeq2;
        public int score1;
        public int score2;
        public string nick1;
        public string nick2;
        public int emblem1;
        public int emblem2;

        public int point;
        public int win;

        public void SetData(JSONNode jsonNode) {
            var json = JSON.Parse(jsonNode.AsString);
            this.memberSeq1 = json["memberSeq1"].AsInt;
            this.memberSeq2 = json["memberSeq2"].AsInt;
            this.score1 = json["score1"].AsInt;
            this.score2 = json["score2"].AsInt;
            this.nick1 = json["nick1"].AsString;
            this.nick2 = json["nick2"].AsString;
            this.emblem1 = json["emblem1"].AsInt;
            this.emblem2 = json["emblem2"].AsInt;
            if(json["point"] != null) this.point = json["point"].AsInt;
            if(json["win"] != null) this.win = json["win"].AsInt;
            if(json["name"] != null) this.nick2 = json["name"].AsString;
        }

        public string ToJsonString() {
            return JsonUtility.ToJson(this).ToString();
        }

    }

    public class GuildList {
        public static GuildJoinStatus GuildJoinStatus() {
            if (Data.Account.guildId > 0 && myGuild != null) {
                return Data.GuildJoinStatus.Joined;
            }
            else if (requestJoin > 0) {
                return Data.GuildJoinStatus.Requested;
            }
            else {
                return Data.GuildJoinStatus.NotJoined;
            }
        }

        public static int memberMax = 30;
        public static int attendPointInfo = 5;

        public static List<GuildInfo> list;        // 길드 추천을 통해 가져온 길드 리스트
        public static GuildInfo myGuild = null;            // 길드 가입상태일경우 여기에 내 길드 정보가 채워진다.
        public static GuildMember myMemberInfo = null;            // 길드 가입상태일경우 여기에 내 길드 정보가 채워진다.
        public static GuildMember selectedMemberInfo = null;            // 길드 가입상태일경우 여기에 내 길드 정보가 채워진다.
        public static List<GuildMember> memberList = new();     // 
        public static GuildInfo selectedGuild = null;      // 타 길드의 정보를 확인할때 여기로 정보가 채워진다.

        public static List<GuildChat> chatList;     // 길드 가입 상태일경우 채팅창에 들어갔을때 채팅 리스트가 채워진다.
        public static List<GuildMember> requestList;    // 길드장일 경우 길드가입요청 리스트

        public static int requestJoin = 0;      //내가 보낸 길드가입 요청이 있는가? 있으면 길드 아이디가 채워짐.
        public static GuildInfo requestGuild = null;      // 내가 가입요청을 보낸 길드의 정보. GetInfo를 통해 가져와야한다.

        // 길드 상태 가져오기
        public static GuildInfo Get(int guildId) {
            if (list == null) return null;

            foreach (var info in list) {
                if (info.guildId == guildId)
                    return info;
            }
            return null;
        }

        public static void Remove(int guildId) {
            if (list == null) return;

            for (int i = 0; i < list.Count; i++) {
                if (list[i].guildId == guildId) {
                    list.RemoveAt(i);
                    break;
                }
            }
        }

        public static void RemoveRequest(int seq) {
            if (requestList == null) return;

            for (int i = 0; i < requestList.Count; i++) {
                if (requestList[i].seq == seq) {
                    requestList.RemoveAt(i);
                    break;
                }
            }
        }

        public static GuildMember GetMemberInfo(int seq) {
            if (myGuild == null || myGuild.members == null) return null;

            foreach (var member in myGuild.members) {
                if (member.seq == seq)
                    return member;
            }
            return null;
        }

        public static void RemoveMember(int seq) {
            if (myGuild == null || myGuild.members == null) return;

            for (int i = 0; i < myGuild.members.Count; i++) {
                if (myGuild.members[i].seq == seq) {
                    myGuild.members.RemoveAt(i);
                    break;
                }
            }
        }

        public static int GetEarlyChatseq() {
            if (chatList == null) return 0;

            if (chatList.Count == 0)
                return 0;

            return chatList[0].seq;
        }

        public static int GetLastChatseq() {
            if (chatList == null) return 0;

            if (chatList.Count == 0)
                return 0;

            return chatList[chatList.Count - 1].seq;
        }

        public static void RemoveChat(int seq) {
            if (chatList == null) return;

            for (int i = 0; i < chatList.Count; i++) {
                if (chatList[i].seq == seq) {
                    chatList.RemoveAt(i);
                    break;
                }
            }
        }


    };

}
