using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

public class ServerTimeManager : MonoBehaviour
{
    private static ServerTimeManager _instance;
    public static ServerTimeManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("ServerTimeManager");
                _instance = go.AddComponent<ServerTimeManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    private DateTime serverTime;
    private float lastUpdateTime;
    private bool isTimeValid = false;

    /// <summary>
    /// 구글의 서버 시간을 가져온다 Utc 기준 => 한국 기준 + 9
    /// </summary>
    /// <param name="onComplete"></param>
    /// <returns></returns>
    public IEnumerator FetchServerTime(Action<bool> onComplete)
    {
        UnityWebRequest request = UnityWebRequest.Head("https://www.google.com");
        request.timeout = 5;

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            string dateHeader = request.GetResponseHeader("date");
            if (!string.IsNullOrEmpty(dateHeader))
            {
                if (DateTime.TryParse(dateHeader, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal, out DateTime parsedTime))
                {
                    serverTime = parsedTime;
                    lastUpdateTime = Time.realtimeSinceStartup;
                    isTimeValid = true;
                    onComplete?.Invoke(true);
                }
                else
                {
                    isTimeValid = false;
                    onComplete?.Invoke(false);
                }
            }
            else
            {
                isTimeValid = false;
                onComplete?.Invoke(false);
            }
        }
        else
        {

            isTimeValid = false;
            onComplete?.Invoke(false);
        }

        request.Dispose();
    }

    /// <summary>
    /// 구글에서 가져온 서버 시간 리턴함수
    /// </summary>
    /// <returns></returns>
    public DateTime GetCurrentServerTime()
    {
        if (!isTimeValid)
            return DateTime.MinValue;

        float elapsedTime = Time.realtimeSinceStartup - lastUpdateTime;
        return serverTime.AddSeconds(elapsedTime);
    }


    /// <summary>
    /// 년 월 일만 파싱 
    /// </summary>
    /// <returns></returns>
    public string GetServerDate()
    {
        if (!isTimeValid)
            return string.Empty;

        return GetCurrentServerTime().ToString("yyMMdd");
    }


    /// <summary>
    /// 한국시간 기준으로 가져오고싶다면=> UTC + 9
    /// </summary>
    /// <returns></returns>
    public DateTime GetCurrentServerTimeKST()
    {
        if (!isTimeValid)
            return DateTime.MinValue;

        return GetCurrentServerTime().AddHours(9);
    }

    public bool IsTimeValid() => isTimeValid;

#if UNITY_EDITOR
    /// <summary>
    /// 에디터 디버그 전용. 서버 시간 유효 상태를 강제로 설정한다.
    /// true 설정 시 현재 UTC 기기 시각을 서버 시간으로 주입한다.
    /// </summary>
    public void Editor_SetTimeValid(bool valid)
    {
        isTimeValid = valid;
        if (valid)
        {
            serverTime    = DateTime.UtcNow;
            lastUpdateTime = UnityEngine.Time.realtimeSinceStartup;
        }
    }
#endif
}