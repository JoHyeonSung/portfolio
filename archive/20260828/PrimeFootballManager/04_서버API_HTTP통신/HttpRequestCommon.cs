using System.Runtime.CompilerServices;
using System.Globalization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using SimpleJSON;
using DG.Tweening;
using System.Net;

namespace BF.Http
{
    public partial class HttpRequest : MonoSingleton<HttpRequest>
    {
        public NetworkProperty networkProperty;
        
        public static readonly string PROTOCOL_PREFIX = "/vkdlsjfvmffhdn"; 
    
        // 웹서버의 주소
        public string _addrGameServer;

        public string _nick => PlayerPrefs.GetString("NICK", "");
        // 유저키 웹서버에 로그인할때 사용됨
        public string _userKey => PlayerPrefs.GetString("USERKEY", "");
        // 외부에 공개되지 않지만 유저가 로그인할때 사용되는 키
        public string _secretKey => PlayerPrefs.GetString("SECRETKEY", "");
        // public string _sessionKey => PlayerPrefs.GetString("SESSIONKEY", "");
        // 세션키 유저가 로그인하면 발급되는 키, 웹서버를 이용할떄는 세션키가 있어야만 한다.
        public string _sessionKey = "";

        public int _reqSeq = 0;

        // 클라이언트 버전(로그인할때 버전 체크시 사용된다.)
        public string _version => Application.version;

        // 디버깅용
        public bool _useFixedAddress = false;

        public static string MakeURI(string protocol) => HttpRequest.Instance._addrGameServer + HttpRequest.PROTOCOL_PREFIX + protocol;


        void Awake() {
        // void Start() {
            // dcUtil.Log(1);
            if(_instance != null) {
                // dcUtil.Log(2);
                Destroy(gameObject);
                // dcUtil.Log(3);
                return;
            }
            // dcUtil.Log(4);
            DontDestroyOnLoad(gameObject);
            // dcUtil.Log(5);

            if(networkProperty != null) {
                _addrGameServer = networkProperty.address.gameServerAddress;
                dcUtil.Log($"network address - {_addrGameServer}");
            }
        }

        public void RestartClient() {
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Title");
        }


        System.DateTime pauseTime;
        private void OnApplicationPause(bool pause)
        {
            if(_sessionKey == "")
                return;

            if (BigframesAdManager.bPurchaseProcess == true)
                return;

            bool bCheckOffline = (!UIManager.Instance?.playPage.mainPage.HasAnyPlayerPrefsKey() ?? false) && (!UIManager.Instance?.playPage.mainPage.HasAnyPlayerBuiltKey() ?? false);

            if (pause)
            {
                dcUtil.Log("pause = true");

                pauseTime = System.DateTime.Now;
               
                if(bCheckOffline) {
                    if(PlayerPrefs.GetInt("OfflineBegin", 0) == 0) {
                        BF.Http.Account.OfflineBegin(null);
                        PlayerPrefs.SetInt("OfflineBegin", 1);
                    }
                }
            
                BB.LocalNotification.SetNotification();
            }
            else
            {
                dcUtil.Log("pause = false");

                // float restartTime = 70f;
                float restartTime = 3600f;
                float offlineTime = 60f;

                float sec = (float)((System.DateTime.Now - pauseTime).TotalMilliseconds / 1000f);
                // if(sec >= 1) {
                if(sec >= restartTime) {
                    DOTween.KillAll();
                    SceneManager.LoadScene("Title");
                } else if(sec >= offlineTime) {
                    // MainUIManager.Instance?.ShowOfflineEarning();
                    if(bCheckOffline) {
                        UIManager.Instance.playPage.mainPage.CheckOfflineEarning();
                    }
                } else {
                    if(bCheckOffline) {
                        PlayerPrefs.DeleteKey("OfflineBegin");
                    }
                }

                BB.LocalNotification.CancelAllLocalNotifications();
            }
        }

    }
}