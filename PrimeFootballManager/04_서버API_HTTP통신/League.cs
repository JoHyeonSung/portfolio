using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace BF.Http {
    public class League
    {
        public static void BeginGame(GameType gameType, int deckId, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/beginGame";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["gameType"] = ((int)gameType).ToString(),
                ["deckId"] = (deckId).ToString(),
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.BeginGame, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        /*
            - 정규게임 종료 - 
            win : 1=win, 2=lose, 3=draw
            score : 우리편 스코어
            score_opp : 상대편 스코어
            players : 선수별 스탯(우선 빈 문자열로 설정)
        */
        public static void EndGame(int win, int score, int score_opp, string players, List<int> red, List<int> yellow, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/endGame";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["win"] = win.ToString(),
                ["score"] = score.ToString(),
                ["score_opp"] = score_opp.ToString(),
                ["players"] = players,
                ["red"] = string.Join(",", red),
                ["yellow"] = string.Join(",", yellow),
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.EndGame, LeagueRes.EndGameRegular, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void EndGamePlayoff(int win, int score, int score_opp, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/endGamePlayoff";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["win"] = win.ToString(),
                ["score"] = score.ToString(),
                ["score_opp"] = score_opp.ToString(),
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.EndGame, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void BeginGameFriendly(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/beginGameFriendly";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                // ["gameType"] = ((int)gameType).ToString(),
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.BeginGame, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void EndGameFriendly(int win, int score, int score_opp, string players, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/endGameFriendly";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["win"] = win.ToString(),
                ["score"] = score.ToString(),
                ["score_opp"] = score_opp.ToString(),
                ["players"] = players,
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.EndGame, LeagueRes.EndGameFriendly, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetPatternBonus(List<int> playerIdList, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/income";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["players"] = string.Join(",", playerIdList),
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetPatternBonus, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, true, true);
        }
        // 고급 작전카드 룰렛 한번더 돌리기
        public static void SelectStrategyCardOneMore(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/selectStrategyCardOneMore";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.SelectStrategyCardOneMore, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, true, true);
        }

        // 박스보상 획득하기
        public static void GetBoxReward(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getBoxRewardV2";

            var data = HttpRequest.MakePostData(null, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetBoxReward, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, needErrorPopup:false);
        }

        public static void GetRanking(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getRanking";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                // ["deck"] = string.Join(",", deck),
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetRanking, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }


        public static void GetUserInfo(int season, int league, int group, int number, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getUserInfo";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["season"] = season.ToString(),
                ["league"] = league.ToString(),
                ["group"] = group.ToString(),
                ["number"] = number.ToString(),
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetUserInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }

        public static void GetPlayoffTable(int season, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getPlayoffTable";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["season"] = season.ToString(),
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetPlayoffTable, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, false);
        }


        public static void GetOpponentInfoRegular(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getRegularOpponentInfoV2";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetOpponentInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetOpponentInfoFriendly(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getFriendlyOpponentInfo";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetOpponentInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetOpponentInfoPlayOff(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getPlayoffOpponentInfo";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetOpponentInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }


        public static void GetLeagueInfo(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getLeagueInfo";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetLeagueInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetPlayInfo(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getPlayInfo";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetPlayInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, true, true);
        }
        public static void GetPlayInfoPrev(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getPlayInfoPrev";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetPlayInfoPrev, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, true, true);
        }


        public static void GetPrevRanking(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getPrevRanking";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["season"] = (BF.Data.Account.season-1).ToString(),
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetPrevRanking, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }

        public static void GetPlayoffTablePrev(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getPlayoffTablePrev";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetPlayoffTable, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, false, false, false);
        }


        public static void GetHeadToHeadRecord(int season, string nick, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getHeadToHeadRecord";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["season"] = season.ToString(),
                ["nick"] = nick,
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetHeadToHeadRecord, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, false, false, false);
        }

        public static void GetLeagueRewardInfo(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getLeagueRewardInfoV2";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetLeagueRewardInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, true, true);
        }


        public static void GetSeasonReward(int league, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getSeasonReward";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["league"] = league.ToString(),
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetSeasonReward, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, true, true);
        }


        public static void GetSeasonRecord(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getSeasonRecord";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetSeasonRecord, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, false);
        }

        public static void GetVRing(int itemId, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getVRing";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["itemId"] = itemId.ToString(),
            }, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetVRing, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, false);
        }


        public static void GetTableClubValue(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getTableClubValue";

            var data = HttpRequest.MakePostData(null, false, false);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetTableClubValue, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }

        public static void GetDailyWinReward(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getDailyWinReward";

            var data = HttpRequest.MakePostData(null);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetDailyWinReward, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }


        // 오프라인 매치
        public static void GetOfflineMatch(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/getOfflineMatch";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GetOfflineMatch, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, false, true, false);
        }

        public static void GainOfflineMatch(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/league/gainOfflineMatch";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true, true);

            var callbacks = new List<HttpResponseCallback>() { LeagueRes.GainOfflineMatch, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, true, false);
        }

#if DEBUG
        public static void TestBegin(HttpResponseCallback callback) {
            BeginGame(GameType.Regular, 1, callback);
        }
        public static void TestEnd(HttpResponseCallback callback) {
            EndGame(1, 1, 0, "", new(), new(), callback);
        }
#endif
    }

}
