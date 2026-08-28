using System.Collections;
using System.Collections.Generic;
using BF.Data;
using UnityEngine;
using UnityEngine.Networking;

namespace BF.Http {
    public class Guild
    {
        // 길드 정보 가져오기
        // - guildId : 원하는 길드 아이디를 입력하면 길드 정보를 가져온다. 
        //              0을 입력하면 길드에 가입되어있을경우 내 길드를 가져온다. 
        public static void GetInfo(int guildId, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/getInfo"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["guildId"] = guildId.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.GetInfo }
            );
        }

        // 길드 생성하기
        // - language : 국가코드를 입력해준다.
        // - joinType : 1(자유가입), 2(수락필요함) 
        // - joinTrophy : 트로피 제한. 실제 제한을 둘 트로피 수를 입력한다.
        public static void CreateGuild(string name, string language, string msg, int emblem, int joinType, int joinTrophy, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/create"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["name"] = name,
                    ["lang"] = language,
                    ["msg"] = msg,
                    ["emblem"] = emblem.ToString(),
                    ["joinType"] = joinType.ToString(),
                    ["joinTrophy"] = joinTrophy.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.Create }
            );
        }

        // 길드 가입하기
        // - 해당하는 길드가 자동가입이면 바로 가입이 되고, 수락타입이면 대기상태가 된다.
        public static void JoinGuild(int guildId, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/join"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["guildId"] = guildId.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.Join }
            );
        }

        // 길드 가입요청 취소하기
        // - guildId : 가입요청을 보낸 길드아이디를 입력하면 요청이 취소된다.
        public static void CancelGuildJoinRequest(int guildId, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/cancelRequest"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["guildId"] = guildId.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.CancelRequest }
            );
        }

        // 길드 탈퇴
        public static void LeaveGuild(HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/leave"),
                HttpRequest.MakePostData(new Dictionary<string, string>{ }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.Leave }
            );
        }

        // 길드 추천리스트 가져오기(10개씩 가져온다)
        // - guildId : 페이징용으로 사용되는 길드 아이디 
        //              0이 들어오면 최근 생성된 길드 10개를 가져오고
        //              길드아이디를 입력하면 그 다음 길드부터 10개를 가져온다.(이전 리스트의 마지막 길드 아이디를 입력해야함)
        public static void RecommendList(int guildId, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/recommendList"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    // ["language"] = language.ToString(),
                    ["guildId"] = guildId.ToString(),
                    ["loop"] = "0",
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.RecommendList }
            );
        }

        // 길드 검색
        // - 검색조건 입력방법은 options에 아래 검색조건을 키 + 밸류로 추가한다.
        // - language : 국가코드 입력 
        // - trophyFrom : 최소 트로피 범위
        // - trophyTo : 최대 트로피 범위
        // - memberFrom : 최소 맴버수 범위
        // - memberTo : 최대 맴버수 범위
        // - guildId : 페이징용(0이면 최신 길드부터 검색한다. 그 다음 리스트를 가져오려면 마지막 가져온 리스트의 마지막 길드 아이디를 입력한다.)
        // - name : 특정 길드 이름 검색
        public static void SearchGuild(Dictionary<string, string> options, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/searchGuild"),
                HttpRequest.MakePostData(options, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.SearchGuild }
            );
        }

        // 길드마스터 - 길드 가입요청 가져오기
        // - seq : 값을 지정하면 그 다음 리스트를 가져온다.
        public static void GetGuildJoinList(int? seq, HttpResponseCallback callback) {
            var data = new Dictionary<string, string>();
            if (seq.HasValue)
                data["seq"] = seq.Value.ToString();

            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/getGuildJoinList"),
                HttpRequest.MakePostData(data, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.GetGuildJoinList }
            );
        }

        // 길드마스터 - 가입요청 수락
        public static void AcceptGuildJoinRequest(int requestId, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/acceptGuildJoinRequest"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["requestId"] = requestId.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.AcceptGuildJoinRequest }
            );
        }

        // 길드마스터 - 가입요청 삭제
        public static void RemoveGuildJoinRequest(int requestId, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/removeGuildJoinRequest"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["requestId"] = requestId.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.RemoveGuildJoinRequest }
            );
        }

        // 길드마스터 - 엠블럼 교체
        public static void SetEmblem(int emblem, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/setEmblem"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["emblem"] = emblem.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.SetEmblem }
            );
        }

        // 길드마스터 - 길드 언어 변경
        public static void ChangeGuildLanguage(string language, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/changeGuildLanguage"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["lang"] = language
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.ChangeGuildLanguage }
            );
        }

        // 길드마스터 - 가입형태 변경
        // - type : 1(자동수락), 2(수동수락)
        public static void ChangeGuildJoinType(int type, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/changeGuildJoinType"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["type"] = type.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.ChangeGuildJoinType }
            );
        }

        // 길드마스터 - 트로피 조건 변경
        public static void ChangeGuildJoinTrophy(int trophy, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/changeGuildJoinTrophy"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["trophy"] = trophy.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.ChangeGuildJoinTrophy }
            );
        }

        // 길드마스터 - 길드 메세지 변경
        public static void ChangeGuildMsg(string msg, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/changeGuildMsg"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["msg"] = msg
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.ChangeGuildMsg }
            );
        }

        // 길드마스터 - 길드 삭제
        // - 길드에 맴버가 나 빼고 모두 나간 상태여야한다.
        public static void RemoveGuild(HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/removeGuild"),
                HttpRequest.MakePostData(new Dictionary<string, string>{ }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.RemoveGuild }
            );
        }

        // 길드마스터 - 길드 맴버 쫓아내기
        public static void BanishGuildMember(int memberSeq, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/banishGuildMember"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["memberSeq"] = memberSeq.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.BanishGuildMember }
            );
        }

        // public static void GetGuildMemberInfo(int memberSeq, HttpResponseCallback callback) {
        //     HttpRequest.sendHttpPostRequest(
        //         HttpRequest.MakeURI("/Guild/getGuildMemberInfo"),
        //         HttpRequest.MakePostData(new Dictionary<string, string>{
        //             ["memberSeq"] = memberSeq.ToString()
        //         }, true),
        //         new List<HttpResponseCallback>() { callback },
        //         new List<HttpResponseCallbackWithField>() { GuildRes.GetGuildMemberInfo }
        //     );
        // }

        // 길드마스터 - 부길드마스터 임명하기
        public static void SetGuildMemberAsManager(int memberSeq, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/setGuildMemberAsManager"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["memberSeq"] = memberSeq.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.SetGuildMemberAsManager }
            );
        }

        // 길드마스터 - 부길드마스터 박탈하기
        public static void DropGuildManager(int memberSeq, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/dropGuildManager"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["memberSeq"] = memberSeq.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.DropGuildManager }
            );
        }

        // 길드마스터 - 길드맴버를 길드마스터로 임명한다. 나는 그냥 맴버로 전환된다.
        public static void SetGuildMemberAsBoss(int memberSeq, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/setGuildMemberAsBoss"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["memberSeq"] = memberSeq.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.SetGuildMemberAsBoss }
            );
        }

        // 포인트보상을 획득한다.
        // - 입력값없이 현재 획득가능한 단계의 보상이 획득된다.
        public static void OpenGuildPointReward(HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/openGuildPointBox"),
                HttpRequest.MakePostData(new Dictionary<string, string>{ }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.OpenGuildPointBox }
            );
        }

        // 길드 출석
        public static void Attend(HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/attend"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                }, true),
                new List<HttpResponseCallback>() { GuildRes.Attend, callback }
            );
        }

        // 길드 채팅 전송
        // - lastSeq : 내가 가져온 채팅 리스트의 최신 seq를 입력한다.
        public static void SendChat(string msg, int lastSeq, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/sendChat"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["msg"] = msg,
                    ["lastSeq"] = lastSeq.ToString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.SendChat }
            );
        }

        // 채팅 리스트를 가져온다.(최대 20개)
        // - from, to : 채팅메세지의 seq 번호를 넘긴다. 0이면 전부 가져오기로 사용한다. 단, 한번에 가져오는 갯수는 20개로 제한되어있다.
        //		0, 0 이면 최신 메세지 20건을 가져온다.
        //		0, 50 이면 50번 이하로 20개를 가져온다.
        //		50, 0 이면 50번 이상으로 20개를 가져온다.
        // - checkListJson : 일단 "[]" 으로 지정
        public static void GetChatList(int from, int to, string checkListJson, HttpResponseCallback callback, bool needLoading = false) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/getChatList"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["from"] = from.ToString(),
                    ["to"] = to.ToString(),
                    ["checkList"] = checkListJson
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.GetChatList },
                needLoading, needLoading, needLoading, !needLoading
            );
        }

        // 접속중인 맴버수를 가져온다.
        public static void GetConnectMemberCount(HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/getConnectMemberCount"),
                HttpRequest.MakePostData(new Dictionary<string, string>{ }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.GetConnectMemberCount }
            );
        }

        // 길드 친선전 종료시 결과를 전송한다.
        // - seq : 마지막 채팅 메세지의 seq
        // - GuildFriendlyMatchInfo : 길드결과를 채워서 넣는다.
        public static void EndFriendlyMatch(int seq, GuildFriendlyMatchInfo matchInfo, HttpResponseCallback callback) {
            HttpRequest.sendHttpPostRequest(
                HttpRequest.MakeURI("/Guild/endFriendlyMatch"),
                HttpRequest.MakePostData(new Dictionary<string, string>{
                    ["seq"] = seq.ToString(),
                    ["matchInfo"] = matchInfo.ToJsonString()
                }, true),
                new List<HttpResponseCallback>() { callback },
                new List<HttpResponseCallbackWithField>() { GuildRes.EndFriendlyMatch }
            );
        }


    }

}
