using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace BF.Http {
    public class Account
    {
        public static void CheckVersion(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + "/checkVersion";
            // dcUtil.Log(uri);
        
            var data = HttpRequest.MakePostData(null, false, false);
            
            var callbacks = new List<HttpResponseCallback>() { callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        // public static void GetServerAddress(HttpResponseCallback callback);
        public static void Create(string nick, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/create";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["nick"] = nick
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.Create, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void Login(HttpResponseCallback callback) {
            var userKey = PlayerPrefs.GetString("USERKEY", "");
            var secretKey = PlayerPrefs.GetString("SECRETKEY", "");
            
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/login";
        //     string data = "userKey=";
        //     data += userKey;
        //     data += "&secretKey=";
        //     data += secretKey;
        //     data += "&platform=";
        // #if (CC_TARGET_PLATFORM == CC_PLATFORM_IOS)
        //     data += "IOS";
        // #elif (CC_TARGET_PLATFORM == CC_PLATFORM_ANDROID)
        //     data += "ANDROID";
        // #endif

            // var data = new Dictionary<string, string>() {
            //     ["userKey"] = userKey,
            //     ["secretKey"] = secretKey,
            // };

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["userKey"] = userKey,
                ["secretKey"] = secretKey,
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.Login, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void TermsAgree(HttpResponseCallback callback) {
            var userKey = PlayerPrefs.GetString("USERKEY", "");
            var secretKey = PlayerPrefs.GetString("SECRETKEY", "");
            
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/termsagree";
            // string data = "userKey=";
            // data += userKey;
            // data += "&secretKey=";
            // data += secretKey;

            var data = new Dictionary<string, string>() {
                ["userKey"] = userKey,
                ["secretKey"] = secretKey,
            };

            var callbacks = new List<HttpResponseCallback>() { AccountRes.TermsAgree, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetInfo(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/infoV2";
            
            var data = HttpRequest.MakePostData(null, true, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetInfoStep1(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getInfoStep1";
            
            var data = HttpRequest.MakePostData(null, true, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetInfoStep1, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetInfoStep2(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getInfoStep2";
            
            var data = HttpRequest.MakePostData(null, true, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetInfoStep2, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetTicketToResult(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getTicketToResultInfo";
            
            var data = HttpRequest.MakePostData(null, true, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetTicketToResult, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        
        public static void GetPrevSeasonResultInfo(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getSeasonResultInfo";
            
            var data = HttpRequest.MakePostData(null, true, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetPrevSeasonResultInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetPrevSeasonResultReward(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getSeasonResultReward";
            
            var data = HttpRequest.MakePostData(null, true, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetPrevSeasonResultReward, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        
        public static void GetUserInfo(string nick, HttpResponseCallback callback)
        {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getUserInfo";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>
            {
                ["nick"] = nick
            }, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetUserInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetUserHistory(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getUserHistory";

            var data = HttpRequest.MakePostData(null, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetUserHistory, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetSeasonRecord(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getSeasonRecord";

            var data = HttpRequest.MakePostData(null, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetSeasonRecord, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        // 썸네일 설정하기
        public static void UpdateThum(int thumId, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/updateThum";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["thumId"] = thumId.ToString()
            }, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.UpdateThum, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void ChangeNick(string newNick, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/changeNick";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["newNick"] = newNick
            }, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.ChangeNick, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void ChangeThumOnUserInfo(int thumId, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/changeEmblemOnUserInfo";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["thumId"] = thumId.ToString()
            }, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.ChangeThumOnUserInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void ChangeNickOnUserInfo(string newNick, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/changeNickOnUserInfo";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["newNick"] = newNick
            }, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.ChangeNickOnUserInfo, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void SetFacebookId(string token, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/setFacebookId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token
            }, true, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.SetFacebookId, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetFacebookId(string token, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getFacebookId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetFacebookId, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void CreateWithFacebookId(string token, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/createWithFacebookId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetFacebookId, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void CheckFacebookId(string token, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/checkFacebookId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void SetAppleId(string token, string name, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/setAppleId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token,
                // ["name"] = name
            }, true, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.SetAppleId, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetAppleId(string token, string name, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getAppleId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token,
                // ["name"] = name
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetAppleId, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void CheckAppleId(string token, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/checkAppleId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void CreateWithAppleId(string token, string name, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/createWithAppleId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token,
                // ["name"] = name
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetAppleId, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void SetGoogleId(string token, HttpResponseCallback callback) {
            // dcUtil.Log(token);
            var sessionKey = PlayerPrefs.GetString("SESSIONKEY", "");
            
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/setGoogleId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token
            }, true, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.SetGooglePlayId, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void GetGoogleId(string token, HttpResponseCallback callback) {
            // dcUtil.Log(token);
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getGoogleId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetByGooglePlayId, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void CheckGoogleId(string token, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/checkGoogleId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        public static void CreateWithGoogleId(string token, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/createWithGoogleId";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["token"] = token
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.GetByGooglePlayId, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }

        public static void DeleteAccount(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/deleteAccount";
            
            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                // ["token"] = token
            }, true);

            var callbacks = new List<HttpResponseCallback>() { callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }


        public static void OfflineBegin(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/offlineBegin";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, false, false, false, true);
        }
        public static void OfflineEnd(HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/offlineEnd";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
            }, true);

            var callbacks = new List<HttpResponseCallback>() { AccountRes.OfflineEnd, callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks);
        }
        // type = 1:두번째경기, 2:세번째경기, 3:포메이션, 4:튜토리얼완료
        public static void GetTutoReward(int type, HttpResponseCallback callback) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/getTutoReward";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["type"] = type.ToString()
            }, true);

            var callbacks = new List<HttpResponseCallback>() { callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, true, false);
        }

        public static void EventLog(string eventName, HttpResponseCallback callback = null, bool bWithSession = true, bool bSendUser = false, bool bUnique = false) {
            if(bUnique == true) {
                string eventLogName = $"EVENTLOG_{eventName}";
                if(PlayerPrefs.GetInt(eventLogName, 0) == 1) {
                    callback?.Invoke(0, null);
                    return;
                }

                PlayerPrefs.SetInt(eventLogName, 1);
            }

            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/event_log";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["name"] = eventName,
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, false, false, false);

            if(bSendUser) EventLogUser(eventName, callback, bWithSession);
        }
        public static void EventLogUser(string eventName, HttpResponseCallback callback = null, bool bWithSession = true) {
            eventName = eventName + "_USER";
            if(PlayerPrefs.GetString(eventName, "") == dcUtil.GetDate_UTC())
                return;

            PlayerPrefs.SetString(eventName, dcUtil.GetDate_UTC());

            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/account/event_log";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["name"] = eventName,
            }, false, false);

            var callbacks = new List<HttpResponseCallback>() { callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, false, false, false);
        }

        public static void Report(string nick, HttpResponseCallback callback = null) {
            string uri = HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + "/user_report/userReport";

            var data = HttpRequest.MakePostData(new Dictionary<string, string>{
                ["nick"] = nick
            }, true, false);

            var callbacks = new List<HttpResponseCallback>() { callback };
            HttpRequest.sendHttpPostRequest(uri, data, callbacks, false, needErrorPopup:false);
        }

        public static void TestReport(HttpResponseCallback callback = null) {
            Report("TEAMmbzi82", callback);
        }

    }

}
