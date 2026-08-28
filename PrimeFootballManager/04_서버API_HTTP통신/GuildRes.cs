using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using SimpleJSON;
using BF.Data;
using System.Linq;
using System.Threading.Tasks;

namespace BF.Http {
	public class GuildRes {

		public static void CheckError(int error) {
			if(error == 1217 || error == 1206) {
				BF.Data.Account.guildId = 0;
				GuildList.myGuild = null;
				GuildList.myMemberInfo = null;
				if (GuildList.memberList != null) GuildList.memberList.Clear();
				if (GuildList.requestList != null) GuildList.requestList.Clear();
				if (GuildList.chatList != null) GuildList.chatList.Clear();
			}
		}

		public static void Create(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			var json = JSON.Parse(data);
			if (json["info"] != null) {
				Data.GuildList.myGuild = new();
				var myGuild = GuildList.myGuild;
				myGuild.SetData(json["info"]);

				BF.Data.Account.guildId = myGuild.guildId;
			}

			// 길드생성시 달러가 소모되므로 달러 갱신이 필요함
			Reward.SetData(json);
		}

		public static void GetInfo(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			var json = JSON.Parse(data);

			GuildInfo info = null;

			if(json["memberMax"] != null) 
				Data.GuildList.memberMax = json["memberMax"].AsInt;

			if(json["guildWarActive"] != null) 
				Data.GuildWar.bActive = json["guildWarActive"].AsInt == 1;

			if(json["attendPointInfo"] != null) 
				Data.GuildList.attendPointInfo = json["attendPointInfo"].AsInt;

			if(Data.GuildList.requestJoin > 0) {
				var requestGuildId = int.Parse(fields["guildId"]);
				if(requestGuildId == Data.GuildList.requestJoin) {
					info = GuildList.requestGuild = new();
				}
			} 

			if(info == null) {
				info = GuildList.selectedGuild = new();
			}
			info.guildId = 0;

			if(json["guildId"] != null) {
				int guildId = json["guildId"].AsInt;
				if (guildId == 0) return;

				if (guildId > 0)
					BF.Data.Account.guildId = guildId;
			}

			if (json["info"] != null)
				info.SetData(json["info"]);

			if (json["member"] != null) {
				var memberArray = json["member"];
				info.members.Clear();

				foreach (var item in memberArray.Childs) {
					var member = new GuildMember();
					member.SetData(item);
					if (member.nick == BF.Data.Account.nick) {
						GuildList.myMemberInfo = member;
					}
					info.members.Add(member);
				}

				info.members = info.members
					.OrderByDescending(m => m.trophy)
					.ToList();

				for (int i = 0; i < info.members.Count; i++)
					info.members[i].rank = i + 1;
			}

			if (info.guildId == BF.Data.Account.guildId) {
				if (json["pointReward"] != null)
					info.pointReward = new();
				info.pointReward.SetData(json["pointReward"]);

				GuildList.myGuild = info;

				// MissionList.Instance.IncreaseDailyQuest(DailyQuestInfo.DAILYQUEST_ATTENDGUILD);
			}
		}

		public static void Join(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			var json = JSON.Parse(data);
			BF.Data.Account.guildId = json["guildId"].AsInt;
			if (BF.Data.Account.guildId == 0) {
				var guildId = int.Parse(fields["guildId"]);
				GuildList.requestJoin = guildId;
			}
		}

		public static void CancelRequest(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			GuildList.requestJoin = 0;
		}

		public static void Leave(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) {
				CheckError(errorCode);
				return;
			}

			// var json = JSON.Parse(data);
			BF.Data.Account.guildId = 0;
			GuildList.myGuild = null;
			GuildList.myMemberInfo = null;
			if (GuildList.memberList != null) GuildList.memberList.Clear();
			if (GuildList.requestList != null) GuildList.requestList.Clear();
			if (GuildList.chatList != null) GuildList.chatList.Clear();
		}

		public static void RecommendList(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;
			var json = JSON.Parse(data);

			if (json["result"] != null) {
				var result = json["result"].AsArray;
				if (GuildList.list == null)
					GuildList.list = new();
				var list = GuildList.list;
				list.Clear();

				foreach (JSONNode item in result) {
					var info = new GuildInfo();
					info.SetData(item);
					list.Add(info);
				}
			}

			GuildList.requestJoin = json["requestGuildId"].AsInt;
		}

		public static void SearchGuild(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			var json = JSON.Parse(data);

			if (json["result"] != null) {
				var result = json["result"].AsArray;
				if (GuildList.list == null)
					GuildList.list = new();
				var list = GuildList.list;
				list.Clear();

				foreach (JSONNode item in result) {
					var info = new GuildInfo();
					info.SetData(item);
					list.Add(info);
				}
			}

		}

		public static void GetGuildJoinList(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			var json = JSON.Parse(data);
			if (json["list"] != null) {
				var list = json["list"].AsArray;
				if(GuildList.requestList == null)
					GuildList.requestList = new();

				var requestList = GuildList.requestList;
				requestList.Clear();

				foreach (JSONNode item in list) {
					var req = new GuildMember();
					req.SetData(item);
					requestList.Add(req);
				}
			}
		}

		public static void AcceptGuildJoinRequest(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			// var json = JSON.Parse(data);
			// 별도 처리 없음
			// 길드 맴버가 추가되었으므로 팝업이 닫힌후 길드 정보를 갱신해주는것이 필요하다.
		}

		public static void RemoveGuildJoinRequest(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			// var json = JSON.Parse(data);
			// 별도 처리 없음
			var requestId = int.Parse(fields["requestId"]);
			GuildList.RemoveRequest(requestId);
		}

		public static void SetEmblem(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			var json = JSON.Parse(data);
			var emblem = json["emblem"].AsInt;
			GuildList.myGuild.emblem = emblem;
			BF.Data.Account.emblem = emblem;
		}

		public static void ChangeGuildLanguage(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			// var json = JSON.Parse(data);
			// 별도 처리 없음
			var language = fields["lang"];
			GuildList.myGuild.language = language;
		}

		public static void ChangeGuildJoinType(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			// var json = JSON.Parse(data);
			// 별도 처리 없음
			var joinType = int.Parse(fields["type"]);
			GuildList.myGuild.joinType = joinType;
		}

		public static void ChangeGuildJoinTrophy(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			// var json = JSON.Parse(data);
			// 별도 처리 없음
			var trophy = int.Parse(fields["trophy"]);
			GuildList.myGuild.joinTrophy = trophy;
		}

		public static void ChangeGuildMsg(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			// var json = JSON.Parse(data);
			// 별도 처리 없음
			var msg = fields["msg"];
			GuildList.myGuild.msg = msg;
		}

		public static void RemoveGuild(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			// var json = JSON.Parse(data);
			BF.Data.Account.guildId = 0;
			GuildList.myGuild = null;
			GuildList.myMemberInfo = null;
			if (GuildList.memberList != null) GuildList.memberList.Clear();
			if (GuildList.requestList != null) GuildList.requestList.Clear();
			if (GuildList.chatList != null) GuildList.chatList.Clear();
		}

		public static void BanishGuildMember(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			var json = JSON.Parse(data);

			int seq = json["seq"].AsInt;
			GuildList.RemoveMember(seq);
		}

		// public static void GetGuildMemberInfo(Dictionary<string, string> fields, int errorCode, string data) {
		// 	if (errorCode > 0) return;

		// 	var json = JSON.Parse(data);
		// 	if (json["info"] != null) {
		// 		GuildList.selectedMemberInfo.SetData(json["info"]);
		// 	}
		// }

		public static void SetGuildMemberAsManager(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			// var json = JSON.Parse(data);
			// 별도 처리 없음
			var memberSeq = int.Parse(fields["memberSeq"]);
			var member = GuildList.GetMemberInfo(memberSeq);
			if(member != null)
				member.role = GuildRole.SubMaster;
		}

		public static void DropGuildManager(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			// var json = JSON.Parse(data);
			// 별도 처리 없음
			var memberSeq = int.Parse(fields["memberSeq"]);
			var member = GuildList.GetMemberInfo(memberSeq);
			if(member != null)
				member.role = GuildRole.Member;
		}

		public static void SetGuildMemberAsBoss(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;

			// var json = JSON.Parse(data);
			// 별도 처리 없음
			var memberSeq = int.Parse(fields["memberSeq"]);
			var member = GuildList.GetMemberInfo(memberSeq);
			if(member != null)
				member.role = GuildRole.Master;

			if(GuildList.myMemberInfo != null) GuildList.myMemberInfo.role = GuildRole.Member;
		}

		public static void OpenGuildPointBox(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) {
				CheckError(errorCode);
				return;
			}

			var json = JSON.Parse(data);
			if (json["reward"] != null) {
				Reward.Clear();
				Reward.SetData(json);
				Reward.SetNextRewardList();
			}

			// 아래 부분은 수정 필요함
			if (json["pointReward"] != null)
				GuildList.myGuild.pointReward.SetData(json["pointReward"]);
		}

		public static void Attend(int errorCode, string data) {
			if (errorCode > 0) {
				CheckError(errorCode);
				return;
			}

			if(Data.GuildList.myGuild != null)
				Data.GuildList.myGuild.myAttendance = true;
		}

		public static void SendChat(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) {
				CheckError(errorCode);
				return;
			}

			GetChatList(fields, errorCode, data);
		}

		public static void GetChatList(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) {
				CheckError(errorCode);
				return;
			}

			var json = JSON.Parse(data);
			if (json["deletedSeq"] != null) {
				foreach (JSONNode node in json["deletedSeq"].AsArray) {
					int seq = node.AsInt;
					GuildList.RemoveChat(seq);
				}
			}

			if (json["list"] != null) {
				if (GuildList.chatList == null)
					GuildList.chatList = new();

				foreach (JSONNode chatNode in json["list"].AsArray) {
					int seq = chatNode["seq"].AsInt;
					bool alreadyExists = false;

					foreach (var tempChat in GuildList.chatList) {
						if (tempChat.seq == seq) {
							tempChat.SetData(chatNode);
							alreadyExists = true;
							break;
						}
					}

					if (alreadyExists) continue;

					var newChat = new GuildChat();
					newChat.SetData(chatNode);
					GuildList.chatList.Add(newChat);
				}

				GuildList.chatList = GuildList.chatList
					.OrderBy(chat => chat.seq)
					.ToList();
			}

			// if (json["killbox"] != null)
			// 	GuildList.myGuild.killbox.SetData(json["killbox"]);

			if (json["attendCount"] != null)
				GuildList.myGuild.attendCount = json["attendCount"].AsInt;

			// if (json["requestCount"] != null)
			// 	GuildList.myGuild.requestCount = json["requestCount"].AsInt;
		}

		public static void GetConnectMemberCount(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) return;
			var json = JSON.Parse(data);
			GuildList.myGuild.connectedCount = json["count"].AsInt;
		}

		public static void EndFriendlyMatch(Dictionary<string, string> fields, int errorCode, string data) {
			if (errorCode > 0) {
				CheckError(errorCode);
				return;
			}
			GetChatList(fields, errorCode, data);
		}

	}

}
