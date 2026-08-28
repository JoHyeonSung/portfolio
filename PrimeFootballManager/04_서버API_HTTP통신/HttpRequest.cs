using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
// using Socket.Newtonsoft.Json.Linq;
using SimpleJSON;
using Unity.Loading;
using System.Runtime.Serialization.Json;
using UnityEngine.SceneManagement;

namespace BF.Http {

    public delegate void HttpResponseCallback(int errorCode, string data);
    public delegate void HttpResponseCallbackWithField(Dictionary<string, string> fields, int errorCode, string data);

    [System.Serializable]
    public class HttpRequestInfo {
        public enum State {
            Wait,
            Processing,
            Retry,
            Done,
        }
        public string uri;
        public Dictionary<string, string> data = new();
        public List<HttpResponseCallbackWithField> callbacksWithField = new();
        public List<HttpResponseCallback> callbacks = new();
        public HttpResponseCallback cbs;
        public bool needRetry = false;
        public bool needErrorPopup = false;
        public bool needErrorCallback = false;
        public int retryCount = 0;
        public State state = State.Wait;
        public void SetState(State s) {
            #if UNITY_EDITOR
            dcUtil.Log($"{state} -> {s}");
            #endif
            state = s;
        }
    }

    public partial class HttpRequest : MonoSingleton<HttpRequest>
    {
        public List<HttpRequestInfo> httpReqList = new();

        public static int _serviceState = 1;

        const float RetryInterval = 10f;
        const int RetryMaxCount = 3;


        public static void ShowLoading(bool bSetBadWifi = true) {
 
            UIManager.Instance?.PanelLoadingOn(bSetBadWifi);
        }


        public static void HideLoading() {
            UIManager.Instance?.PanelLoadingOff();
        }
        public static void ShowErrorPopup(int err, System.Action cbOk = null) {
            var sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if(sceneName == "SimulationTestScene")
            {
                if(err == 100)
                {
                    UIManager.Instance.OpenPopupMessageError(err, cbOk);
                }
                else if(err == 105 || err == 112) {
                    UIManager.Instance?.popupManager.OpenPopupMessage(err, () => { 
                        UIManager.Instance.PanelLoadingOn();
                        UIManager.Instance.RestartClient();
                        cbOk?.Invoke();
                    });
                    return;
                } else {
                    UIManager.Instance.popupManager.OpenPopupMessage(err, cbOk);
                    return; 
                }
            } 
            else if(sceneName == "Title")
            {
                // var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                var title = GameObject.Find("Canvas")?.GetComponent<Title>();
                // if(err == 105 || err == 112) {
                //     UIManager.Instance?.popupManager.OpenPopupMessage(err, () => { 
                //         UIManager.Instance.PanelLoadingOn();
                //         UIManager.Instance.RestartClient();
                //         cbOk?.Invoke();
                //     });
                //     return;
                // } else {
                if(title != null && err != 112) {
                    title.OpenPopupMessage(err, cbOk);
                    return; 
                }
                // }
            } 

            // if(Instance != null) {
            //     if(err == 105 || err == 112) {    // 세션만료
            //         Instance?.OpenPopupMessage(dcJsonTable.getLocalData("OS_error_Lang", err.ToString()), () =>
            //         {
            //             Instance?.ShowLoading();
            //             NetworkManager.Instance?.RestartClient();
            //         }, false);
            //     }
            //     else if (err == 1101)
            //     {
            //         HttpRequest.HideLoading();
            //         HttpRequest.Instance.builtObject.btnBuildAndBall.OnOpenPopupNotEnough();
            //         HttpRequest.Instance.OpenPopupMessageYesNo01("OS_error_Lang", "1101", () => HttpRequest.Instance.MoveToShopClosePopUp(3));

            //     }
            //     else {
            //         Instance?.OpenPopupMessage(dcJsonTable.getLocalData("OS_error_Lang", err.ToString()), cbOk, false);
            //     }
            // } 
            // else if(BB.CreateTeamManager.Instance != null) {
            //     if(err == 105 || err == 112) {    // 세션만료
            //         BB.CreateTeamManager.Instance.OpenPopupMessage(dcJsonTable.getLocalData("OS_error_Lang", err.ToString()), ()=>{
            //             BB.CreateTeamManager.Instance?.ShowLoading();
            //             NetworkManager.Instance?.RestartClient();
            //         }, false);
            //     } else {
            //         BB.CreateTeamManager.Instance.OpenPopupMessage(dcJsonTable.getLocalData("OS_error_Lang", err.ToString()), cbOk, false);
            //         if(err == 1105 || err == 1107) {
            //             BF.Http.Account.EventLog("TUTO_1_STEP_009", bUnique:true);
            //         }
            //     }
            // }
        }


        public static void sendHttpPostRequest(string uri, Dictionary<string, string> data, List<HttpResponseCallback> callbacks, bool needRetry = true, bool showLoading = true, bool needErrorPopup = true, bool bImmediately = false, bool needErrorCallback = true, bool bRetry = false) {
            sendHttpPostRequest(uri, data, callbacks, null, needRetry, showLoading, needErrorPopup, bImmediately, needErrorCallback, bRetry);
        }
        public static void sendHttpPostRequest(string uri, Dictionary<string, string> data, List<HttpResponseCallbackWithField> callbacksWithField, bool needRetry = true, bool showLoading = true, bool needErrorPopup = true, bool bImmediately = false, bool needErrorCallback = true, bool bRetry = false) {
            sendHttpPostRequest(uri, data, null, callbacksWithField, needRetry, showLoading, needErrorPopup, bImmediately, needErrorCallback, bRetry);
        }
        public static void sendHttpPostRequest(string uri, Dictionary<string, string> data, List<HttpResponseCallback> callbacks, List<HttpResponseCallbackWithField> callbacksWithField, bool needRetry = true, bool showLoading = true, bool needErrorPopup = true, bool bImmediately = false, bool needErrorCallback = true, bool bRetry = false) {
            if(showLoading == true)
                HttpRequest.ShowLoading();

            // dcUtil.Log(uri);

            if(bImmediately == true) {
                var info = new HttpRequestInfo();
                info.uri = uri;
                info.data = data;
                info.callbacks = callbacks;
                info.callbacksWithField = callbacksWithField;
                // info.cbs += callbacks[0];
                info.needRetry = false;
                info.needErrorPopup = false;
                info.needErrorCallback = false;
                info.retryCount = 0;

                HttpRequest.Instance.StartCoroutine(PostRequest(info));
            } else {
                var info = new HttpRequestInfo();
                info.uri = uri;
                info.data = data;
                info.callbacks = callbacks;
                info.callbacksWithField = callbacksWithField;
                // info.cbs += callbacks[0];
                info.needRetry = needRetry;
                info.needErrorPopup = needErrorPopup;
                info.needErrorCallback = needErrorCallback;
                info.retryCount = 0;

                if(bRetry == true) {
                    HttpRequest.Instance.httpReqList.Insert(0, info);
                } else {
                    HttpRequest.Instance.httpReqList.Add(info);
                }
                HttpRequest.Instance.StartUpdateRoutine();
            }
        }

        public static IEnumerator PostRequest(HttpRequestInfo info) {
            // CCLOG("sendHttpPostRequest - %s", url.c_str());

            // dcUtil.Log($"Start PostRequest - {uri}");

            WWWForm form = new WWWForm();

            foreach(var d in info.data) {
                form.AddField(d.Key, d.Value);
            }

            info.SetState(HttpRequestInfo.State.Processing);
        
            var request = UnityWebRequest.Post(info.uri, form);
            #if UNITY_EDITOR
            dcUtil.Log($"Send WebRequest - {info.uri}, tryCount={info.retryCount}, needRetry={info.needRetry}, needErrorPopup={info.needErrorPopup}, needErrorCallback={info.needErrorCallback}, data={info.data}");
            #endif
            request.timeout = 10;
            yield return request.SendWebRequest();


            var result = request.result;

            int maxTryCount = RetryMaxCount;
            if(info.needRetry == false) {
                maxTryCount = 1;
            }

#if DEBUG
            if(GameInfo.Property != null && GameInfo.Property.IsDev() == true && GameInfo.Property.testBadNetwork == true && dcUtil.RandomResult_0_1(GameInfo.Property.testBadNetworkRate)) {
                #if UNITY_EDITOR
                dcUtil.Log("testBadNetwork");
                #endif
                result = UnityWebRequest.Result.ConnectionError;
            }   
#endif
            if(result != UnityWebRequest.Result.Success) {
                #if UNITY_EDITOR
                dcUtil.Log($"Post fail ({result}) - {info.uri} - {request.error} - {request.downloadHandler.text}, try:{info.retryCount}");
                #endif

                if(result == UnityWebRequest.Result.ConnectionError || result == UnityWebRequest.Result.DataProcessingError) {      // 네트웍 환경이 안좋을때 에러 팝업을 보여주고 재시도를 하도록 유도한다.
                    HttpRequest.ShowLoading(true);
                    if(info.retryCount == maxTryCount) {
                        // 네트웍 오류로 인한 에러 팝업을 보여줄때는 개별 프로토콜의 에러팝업 설정과 상관없이 무조건 보여지고 재시도가 진행되어야한다.
                        // if(info.needErrorPopup == true) {
                            dcUtil.DelayCallbackUnscaledTime(0.1f, ()=>{
                                HttpRequest.HideLoading();
                                // Time.timeScale = 0f;
                                HttpRequest.ShowErrorPopup(100, ()=>{
                                    // Time.timeScale = 1f;
                                    // if(info.needRetry) {
                                        HttpRequest.ShowLoading();
                                        info.retryCount = 0;
                                        info.SetState(HttpRequestInfo.State.Wait);
                                        // HttpRequest.sendHttpPostRequest(info.uri, info.data, info.callbacks, info.callbacksWithField, info.needRetry, true, info.needErrorPopup, false, info.needErrorCallback, true);
                                    // }
                                });
                            });
                        // } else {
                        //     info.SetState(HttpRequestInfo.State.Done);
                        // }
                    } 
                    else {
                        info.SetState(HttpRequestInfo.State.Retry);
                    //     HttpRequest.ShowLoading();
                    }
                }

                // else if(result == UnityWebRequest.Result.ProtocolError) {
                else {          // 서버에서 에러를 받은 경우의 처리. 혹은 그외의 에러일때 처리.

                    try {
                        // 100번 에러인 경우 5번까지 내부적으로 시도한후 팝업을 보여준다.
                        // 나머지 에러는 바로 팝업이 보여지도록 한다.
                        // 익셉션으로 빠지는 경우에는 팝업이 바로 나온다.
                        int error = int.Parse(request.downloadHandler.text);
                        // error = 100;
                        if(error == 100) {
                            if(info.retryCount == maxTryCount) {
                                if(info.needErrorPopup == true) {
                                    dcUtil.DelayCallbackUnscaledTime(0.1f, ()=>{
                                        HttpRequest.HideLoading();
                                        HttpRequest.ShowErrorPopup(error, ()=>{
                                            info.SetState(HttpRequestInfo.State.Done);
                                        });
                                    });
                                } else {
                                    info.SetState(HttpRequestInfo.State.Done);
                                }
                            } else {
                                info.SetState(HttpRequestInfo.State.Retry);
                            }
                        } else if(error == 105) {
                            dcUtil.DelayCallbackUnscaledTime(0.1f, ()=>{
                                HttpRequest.HideLoading();
                                HttpRequest.ShowErrorPopup(error, () => {
                                    // info.state = HttpRequestInfo.State.Done;
                                });
                            });
                            // HttpRequest.Instance.PopFront(info, true);
                            // HttpRequest.Instance.PopFront(info, info.needRetry == true && info.retryCount < 6);
                        } else {
                            // dcUtil.Log(5);
                            if(info.needErrorPopup == true) {
                                dcUtil.DelayCallbackUnscaledTime(0.1f, ()=>{
                                        HttpRequest.HideLoading();
                                    // 인게임 중에는 팝업을 보여주지 않는다.
                                    // if(GameController.Instance == null || (GameController.Instance && GameController.Instance.IsPlaying == false)) {
                                        HttpRequest.ShowErrorPopup(error, ()=>{
                                            // info.state = HttpRequestInfo.State.Done;
                                            // 네트웍 에러가 아닌경우에는 재시도하지 않는다.
                                            // HttpRequest.Instance.StartCoroutine(PostRequest(uri, data, callbacks, 1));
                                        });
                                    // }
                                    if(info.needErrorCallback == true) {
                                        if(info.callbacksWithField != null) {
                                            foreach(var callback in info.callbacksWithField) {
                                                if(callback != null) {
                                                    callback(info.data, error, null);
                                                }
                                            }
                                        }
                                        if(info.callbacks != null) {
                                            foreach(var callback in info.callbacks) {
                                                if(callback != null) {
                                                    callback(error, null);
                                                }
                                            }
                                        }
                                    }
                                });
                            } else {
                                if(info.needErrorCallback == true) {
                                    if(info.callbacksWithField != null) {
                                        foreach(var callback in info.callbacksWithField) {
                                            if(callback != null) {
                                                callback(info.data, error, null);
                                            }
                                        }
                                    }
                                    if(info.callbacks != null) {
                                        foreach(var callback in info.callbacks) {
                                            if(callback != null) {
                                                callback(error, null);
                                            }
                                        }
                                    }
                                }
                            }
                            info.SetState(HttpRequestInfo.State.Done);
                            // HttpRequest.Instance.PopFront(info, true);
                            // HttpRequest.Instance.PopFront(info, info.needRetry == true && info.retryCount < RetryMaxCount);
                        }
                        
                    } catch(Exception e) {
                        dcUtil.LogError(e);
                    }
                }
                
            } else {
                var text = request.downloadHandler.text;

                #if UNITY_EDITOR
                dcUtil.Log($"Post Success {info.uri} - {request.downloadHandler.text} - {text}");
                #endif
                try {

                    // 결과가 성공일때
                    // HttpRequest.HideLoading();

                    var json = JSON.Parse(text);
                    // json = null;
                    if(json == null) {
                        dcUtil.LogError($"json == null error");
                    } else {
                        #if UNITY_EDITOR
                        dcUtil.Log($"json parse success");
                        #endif

                        var err = CheckServerState(json);

                        var jsonText = request.downloadHandler.text;
                        dcUtil.DelayCallbackUnscaledTime(0f, ()=>{
                            if(info.callbacksWithField != null) {
                                foreach(var callback in info.callbacksWithField) {
                                    if(callback != null) {
                                        callback(info.data, err, jsonText);
                                    }
                                }
                            }
                            if(info.callbacks != null) {
                                foreach(var callback in info.callbacks) {
                                    if(callback != null) {
                                        callback(err, jsonText);
                                    }
                                }
                            }
                            // info.state = HttpRequestInfo.State.Done;
                        });
                        info.SetState(HttpRequestInfo.State.Done);
                        // HttpRequest.Instance.PopFront(info, true);
                        // HttpRequest.Instance.PopFront(info, info.needRetry == true && info.retryCount < RetryMaxCount);
                    }
                    

                    
                } catch(Exception e) {
                    #if DEBUG
                    dcUtil.LogError($"error - {e}");
                    #endif

                    // 파싱 에러인 경우에는 무시한다.
                }
                
            }

            request.Dispose();
        }

        public static Dictionary<string, string> MakePostData(Dictionary<string, string> list, bool useSession = true, bool useReqSeq = true) {
            // string data = "";
            
            string version = HttpRequest.Instance._version;
        // #if UNITY_IOS
        //     version += "_IOS";
        // #elif UNITY_ANDROID
        //     version += "_AD";
        // #endif
            
            Dictionary<string, string> args = null;
            if(list != null)
                args = list.ToDictionary(k=>k.Key, v=>v.Value);
            else
                args = new Dictionary<string, string>();
                
            args["version"] = version;
            // string res_version = dc::format("%d", RES_DOCU->getLocalVer());
            // args.insert(std::make_pair("res_version", res_version));
            string language = dcJsonTable.getLocalCode();
            args["language"] = language;
        #if UNITY_IOS
            args["platform"] = "IOS";
        #elif UNITY_ANDROID
        #if USE_ONESTORE
            args["platform"] = "ONESTORE";
        #else
            args["platform"] = "ANDROID";
        #endif
        #endif

            if(useSession == true) {
                args["sessionKey"] = HttpRequest.Instance._sessionKey;
            }

            if(useReqSeq == true) {
                args["reqseq"] = HttpRequest.Instance._reqSeq.ToString();
                HttpRequest.Instance._reqSeq++;
            }
            
            // foreach(var arg in args) {
            //     string key = arg.Key;
            //     string value = arg.Value;
                
            //     if(data.Length > 0) {
            //         data += "&";
            //     }
            //     data += key;
            //     data += "=";
            //     data += value;
            // }
            
            // return data;
            return args;
        }

        public static int CheckServerState(JSONNode json) {
            if(json["maintenance"] != null) {
                var maintenance = json["maintenance"];
                _serviceState = maintenance["state"].AsInt;
                if(_serviceState != 1) {
                    HttpRequest.Instance?.StartCheckServerState();
                }
                return 0;
            } else if(json["userBlock"] != null) {
                var userBlock = json["userBlock"];
                _serviceState = 2;
                #if UNITY_EDITOR
                dcUtil.Log(userBlock);
                dcUtil.Log(userBlock["CSCode"].AsString);
                #endif
                PlayerPrefs.SetString("CSCode", userBlock["CSCode"].AsString);
                if(_serviceState != 1) {
                    HttpRequest.Instance?.StartCheckServerState();
                }
                return 10000;
            } else {
                _serviceState = 1;
                return 0;
            }
        }

        public void StartCheckServerState() {
            var scene = SceneManager.GetActiveScene();
            if(scene.name != "Title")
                StartCoroutine(RunCheckServerState());
        }
        public IEnumerator RunCheckServerState() {
            if(BF.Http.HttpRequest._serviceState != 1) {
                HttpRequest.ShowErrorPopup(107, ()=>{
                    BF.Http.HttpRequest._serviceState = 1;
                    // DOTween.KillAll();
                    ShowLoading();
                    UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Title");
                });
            }

            return null;
        }

        public void ClearList() {
            httpReqList.Clear();
            retryCoolTime = 0f;
        }

        void PopFront(HttpRequestInfo info, bool needRemove) {
            if(info.needRetry == true && info.retryCount < RetryMaxCount) {
                info.SetState(HttpRequestInfo.State.Retry);
            } else {
                info.SetState(HttpRequestInfo.State.Done);
            }
            

            // if(httpReqList.Count > 0 && needRemove == true) {
            //     // httpReqList.RemoveAt(0);
            //     info.SetState(HttpRequestInfo.State.Done);
            // }
            retryCoolTime = 0f;
        }

        float retryCoolTime = 0f;

        // void Update() {
        //     if(retryCoolTime > 0f) {
        //         retryCoolTime -= Time.unscaledDeltaTime;
        //         return;
        //     }

        //     if(httpReqList.Count > 0) {
        //         var req = httpReqList[0];
        //         dcUtil.Log(req.uri);
        //         retryCoolTime = RetryInterval;
        //         req.retryCount++;
        //         if(req.needRetry == false)
        //             httpReqList.RemoveAt(0);
        //         else if(req.retryCount >= RetryMaxCount)
        //             httpReqList.RemoveAt(0);

        //         HttpRequest.Instance.StartCoroutine(PostRequest(req.uri, req.data, req.callbacks, req.callbacksWithField, req.retryCount, req.needRetry, req.needErrorPopup, req.needErrorCallback));
        //     }
        // }

        Coroutine updateRoutine = null;
        static Coroutine requestRoutine = null;
        void StartUpdateRoutine() {
            if(updateRoutine != null)
                return;
            updateRoutine = HttpRequest.Instance.StartCoroutine(UpdateRoutine());
        }

        IEnumerator UpdateRoutine() {
            #if UNITY_EDITOR
            dcUtil.Log("begin");
            #endif
            retryCoolTime = 0f;
            while(httpReqList.Count > 0) {
                var req = httpReqList[0];
                switch(req.state) {
                    case HttpRequestInfo.State.Done:
                        httpReqList.RemoveAt(0);    
                        continue;
                    case HttpRequestInfo.State.Wait:
                        break;
                    case HttpRequestInfo.State.Retry:
                        yield return new WaitForSecondsRealtime(RetryInterval);
                        break;
                    case HttpRequestInfo.State.Processing:
                        yield return new WaitForSecondsRealtime(0.1f);
                        continue;
                }
                
                #if UNITY_EDITOR
                dcUtil.Log(req.uri);
                #endif
                retryCoolTime = RetryInterval;
                req.retryCount++;

                requestRoutine = HttpRequest.Instance.StartCoroutine(PostRequest(req));
                if(httpReqList.Count > 0)
                    yield return new WaitForSecondsRealtime(0.1f);
            }
            updateRoutine = null;
            HideLoading();
            #if UNITY_EDITOR
            dcUtil.Log("end");
            #endif
        }
    }
}
