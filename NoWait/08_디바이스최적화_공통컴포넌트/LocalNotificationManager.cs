using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization.Settings;
#if UNITY_IOS
using Unity.Notifications.iOS;
#elif UNITY_ANDROID
using Unity.Notifications.Android;
#endif

namespace BB
{
    public class LocalNotification : MonoSingleton<LocalNotification>
    {
        private void Awake()
        {
            StartCoroutine(WaitForLocalizationAndSetNotification());
        }

        private IEnumerator WaitForLocalizationAndSetNotification()
        {
            // Localization 초기화 대기
            yield return LocalizationSettings.InitializationOperation;

            // 초기화 완료 후 알림 설정
            SetNotification();
        }

        public static bool AllowNotificationState
        {
            get
            {
                return PlayerPrefs.GetInt("NotificationState", 1) == 1;
            }
            set
            {
                PlayerPrefs.SetInt("NotificationState", value == true ? 1 : 0);
            }
        }
        public static bool AllowNightNotificationState
        {
            get
            {
                return PlayerPrefs.GetInt("AllowNightNotificationState", 1) == 1;
            }
            set
            {
                PlayerPrefs.SetInt("AllowNightNotificationState", value == true ? 1 : 0);
            }
        }

        public static bool IsNightNotiTime(System.DateTime time)
        {
            return time.Hour >= 0 || time.Hour <= 8;
        }

        // 앱 첫 실행 시간 저장 (UNIX timestamp)
        public static long FirstLaunchTimestamp
        {
            get
            {
                return long.Parse(PlayerPrefs.GetString("FirstLaunchTimestamp", "0"));
            }
            set
            {
                PlayerPrefs.SetString("FirstLaunchTimestamp", value.ToString());
            }
        }

        // 로컬푸시 설정 함수
        // - 앱 실행 시 호출되어 로컬푸시를 등록해준다.
        public static void SetNotification()
        {
            if (AllowNotificationState == false) return;

            // 첫 실행 시간 기록 (한 번만)
            if (FirstLaunchTimestamp == 0)
            {
                FirstLaunchTimestamp = System.DateTimeOffset.Now.ToUnixTimeSeconds();
            }

            // 매 실행마다 미래 알림 재등록
            SetFirstLaunchNotifications();
        }

        // 앱 첫 실행 시 d1, d3, d7, d10, d14, d28 알림 등록 (미래 날짜만)
        public static void SetFirstLaunchNotifications()
        {
            int[] notificationDays = { 1, 3, 7, 10, 14, 28 };
            string[] messageKeys = { "UI_LocalPush_Type_1", "UI_LocalPush_Type_2", "UI_LocalPush_Type_3" };

            // 첫 실행 날짜 계산
            System.DateTime firstLaunchDate = System.DateTimeOffset.FromUnixTimeSeconds(FirstLaunchTimestamp).LocalDateTime.Date;

            // 기존 알림 삭제 (재등록 전)
            CancelAllLocalNotifications();

            for (int i = 0; i < notificationDays.Length; i++)
            {
                int day = notificationDays[i];

                // 알림 시간 계산: 첫 실행일 기준 day일 후 오후 2시
                var notificationTime = firstLaunchDate.AddDays(day).AddHours(14);

                // 미래 시간만 등록
                if (notificationTime > System.DateTime.Now)
                {
                    // 랜덤으로 메시지 키 선택
                    string randomMessageKey = messageKeys[Random.Range(0, messageKeys.Length)];
                    string msg = LocalizationSettings.StringDatabase.GetLocalizedString("Common", randomMessageKey);

                    // 알림 등록 (각 일자별로 고유 ID 부여)
                    string notificationId = "_firstlaunch_d" + day;
                    BB.LocalNotification.AddNotification(notificationId, Application.productName, msg, notificationTime);
                }
            }
        }

        public void SetSampleNotificiation()
        {
            string[] messageKeys = { "UI_LocalPush_Type_1", "UI_LocalPush_Type_2", "UI_LocalPush_Type_3" };
            string randomMessageKey = messageKeys[Random.Range(0, messageKeys.Length)];
            string msg = LocalizationSettings.StringDatabase.GetLocalizedString("Common", randomMessageKey);

            AddNotification("_sample", "Sample Notification", msg, System.DateTime.Now.AddMinutes(10));
        }

        public static void AddNotification(string id, string title, string explain, System.DateTime time)
        {
            if (AllowNightNotificationState == false && IsNightNotiTime(time) == true)
            {
                return;
            }
#if UNITY_IOS
            var timeTrigger = new iOSNotificationTimeIntervalTrigger() {
                TimeInterval = time - System.DateTime.Now,
                Repeats = false
            };

            var noti = new iOSNotification() {
                Identifier = id,
                Title = title,
                Body = explain,
                ShowInForeground = false,
                ForegroundPresentationOption = (Unity.Notifications.iOS.PresentationOption.Alert | Unity.Notifications.iOS.PresentationOption.Sound),
                CategoryIdentifier = "category_a",
                ThreadIdentifier = "thread1",
                Trigger = timeTrigger
            };

            iOSNotificationCenter.ScheduleNotification(noti);
#elif UNITY_ANDROID
            var notification = new AndroidNotification();
            notification.Title = title;
            notification.Text = explain;
            notification.FireTime = time;

            notification.ShowInForeground = false;

            AndroidNotificationCenter.SendNotification(notification, "NoWait_NOTI");
#endif
        }

        public static void CancelAllLocalNotifications()
        {
#if UNITY_IOS
            Unity.Notifications.iOS.iOSNotificationCenter.RemoveAllScheduledNotifications();
#elif UNITY_ANDROID
            Unity.Notifications.Android.AndroidNotificationCenter.CancelAllNotifications();
#endif
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause)
            {
                SetNotification();
                //SetSampleNotificiation();
            }
        }

    }
}
