// NoWait 분석 문맥 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: Shorts_Backup/Assets/BigFrames/Module/EventLog/EventLog.cs
// 읽는 순서: 공통 파라미터 → 일회·일별 조건
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 1-98행
using UnityEngine;
using System.Collections.Generic;
using Shorts;
#if USE_FB == true
using Facebook.Unity;
#endif
#if USE_GA == true
using GameAnalyticsSDK;
#endif
#if USE_FIREBASE == true
using Firebase;
using Firebase.Extensions;
using Firebase.Analytics;
using Unity.VisualScripting;
using System.Text;


#endif
#if USE_SINGULAR == true
using Singular;
#endif


namespace FinalFlow {

    public partial class EventLog : MonoBehaviour
    {
        static Firebase.Analytics.Parameter[] MakeCommonParams(List<Firebase.Analytics.Parameter> customParams) {
            List<Firebase.Analytics.Parameter> parameters = new();

            var lastPlayedGame = MainController.Instance.availableGameList.Find(x => (int)x.type == Shorts.GameInfo.Instance.LastPlayGameId.Value);
            if(lastPlayedGame != null) {
                parameters.Add(new("game_id", (int)lastPlayedGame.type));
                parameters.Add(new("game_name", lastPlayedGame.GetGameName()));
                parameters.Add(new("game_type", lastPlayedGame.genre3.ToString()));
                if(lastPlayedGame.IsStage() == true) {
                    int lastPlayStage = Shorts.GameInfo.Instance.LastPlayStageId;
                    if(lastPlayStage <= 0) {
                        lastPlayStage = lastPlayedGame.LastStageId;
                    }
                    parameters.Add(new("game_level", lastPlayStage));
                }
            }
            parameters.Add(new("coin_balance", Shorts.GameInfo.Instance.gold.Value));
            parameters.Add(new("heart_balance", HeartManager.Instance.GetHeartCount()));
            parameters.Add(new("ticket_balance", HeartManager.Instance.GetTicketCount()));
            parameters.Add(new("total_score", Shorts.GameInfo.Instance.totalScore.Value));
            parameters.Add(new("paying_user", GetPayingUserValue()));

            if(customParams != null)
                parameters.AddRange(customParams);
            return parameters.ToArray();
        }

        public static void LogEvent(string name, LogEventType type, List<Firebase.Analytics.Parameter> customParams)
        {
            switch (type)
            {
                case LogEventType.Unique:
                    {
                        string eventLogName = $"EVENTLOG_{name}";
                        if (PlayerPrefs.GetInt(eventLogName, 0) == 1)
                        {
                            return;
                        }

                        PlayerPrefs.SetInt(eventLogName, 1);
                    }
                    break;
                case LogEventType.DailyUnique:
                    {
                        string eventLogName = $"EVENTLOG_{name}";
                        if (PlayerPrefs.GetString(eventLogName, "") == dcUtil.GetDate_UTC())
                            return;

                        PlayerPrefs.SetString(eventLogName, dcUtil.GetDate_UTC());
                    }
                    break;
            }
    #if DEBUG
            dcUtil.Log(name);
    #endif
    #if !DEBUG || TEST_EVENTLOG
    #if USE_FIREBASE
            var parameters = MakeCommonParams(customParams);
        // #if DEBUG
        //     string debugString = "";
        //     foreach(var param in parameters) {
        //         debugString += $"{param.Name}: {param.Value}, ";
        //     }
        //     dcUtil.Log(name, debugString);
        // #endif
            BB.FirebaseManager.EventWithParams(name, parameters);
    #endif
    #endif
        }
    }
}
