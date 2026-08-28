using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Shorts;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using AssetKits.ParticleImage;
using UnityEngine.Localization.Settings;
using FinalFlow;

public class PromotionAttendance : GameBase
{
    [Header("출석 UI")]
    [SerializeField] private GameObject[] daySlots;  
    [SerializeField] private GameObject[] checkMarks; 
    [SerializeField] private Animator[] dayAnim;

    [Header("보상")]
    private int[] dailyRewards = new int[] { 50, 50, 50, 50, 50, 100, 200 };

    [SerializeField] private Button btnClose;

    [SerializeField] private Sprite[] bgSprites;
    [SerializeField] private Color[] bgColors;

    [Header("상단 UI")]
    [SerializeField] private GameObject topGoldUI;
    [SerializeField] private Transform goldIcon;
    [SerializeField] private ParticleImage goldEffect;
    [SerializeField] private TextMeshProUGUI txtGold;



    private bool IsChannel = false;

    public override void OnTouchMove(BF.TouchInfo touchInfo)
    {
        base.OnTouchMove(touchInfo);
        InitTopSet(false);
    }

    public override void OnCompleteSwipe()
    {
        base.OnCompleteSwipe();
        Show(false, false);
    }

    public void Show(bool bAsPopup = false, bool TopUI = false)
    {
        gameObject.SetActive(true);

        MainController.Instance?.ShowLoading();
        StartCoroutine(ServerTimeManager.Instance.FetchServerTime((success) =>
        {
            MainController.Instance?.HideLoading();
            if (success)
            {
                UpdateAttendanceUI();
                InitSettings(bAsPopup);
                InitTopSet(TopUI);
                SetIsTimeLine(TopUI);
                GetTopUIGold();
                OnDaySlotClick();
            }
            else
            {
                string notConnectMsg = LocalizationSettings.StringDatabase.GetLocalizedString(
                      "Common",
                      "UI_OFFLINE");
                ShortsUIManager.Instance.ToastMessage(notConnectMsg, new Vector3(Screen.width * 0.5f, Screen.height * 0.5f));
                DisableAttendance();
                InitSettings(bAsPopup);
                InitTopSet(TopUI);
                SetIsTimeLine(TopUI);
                GetTopUIGold();
            }
        }));
    }

    public void InitSettings(bool bAsPopup)
    {
        btnClose.gameObject.SetActive(bAsPopup);
        btnClose.onClick.RemoveAllListeners();
        btnClose.onClick.AddListener(OnClose);
    }

    private void InitTopSet(bool IsActive)
    {
        topGoldUI.gameObject.SetActive(IsActive);
    }

    private void SetIsTimeLine(bool IsSet)
    {
        IsChannel = IsSet;
    }

    /// <summary>
    /// 인터넷 연결 없을 때 출석 기능 비활성화
    /// </summary>
    private void DisableAttendance()
    {
        for (int i = 0; i < daySlots.Length; i++)
        {
            Button btn = daySlots[i].GetComponent<Button>();
            if (btn != null)
                btn.interactable = false;
        }
    }

    private void UpdateAttendanceUI()
    {
        string lastDate = GameInfo.Instance?.attendanceDate.Value;
        string today = ServerTimeManager.Instance.GetServerDate();

        if (string.IsNullOrEmpty(today))
        {
            DisableAttendance();
            return;
        }

        int currentAttendanceCount = GameInfo.Instance.attendanceCount.Value;

        bool isAttendedToday = lastDate == today;

        if (!isAttendedToday && !string.IsNullOrEmpty(lastDate))
        {
            if (DateTime.TryParseExact(lastDate, "yyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime lastDateTime) &&
                DateTime.TryParseExact(today, "yyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime todayDateTime))
            {
                if ((todayDateTime - lastDateTime).Days > 1)
                {
                    currentAttendanceCount = 0;
                    GameInfo.Instance.attendanceCount.Value = 0;
                    SaveToCloud();
                }
            }
            else
            {
#if UNITY_EDITOR
                Debug.LogError($"날짜 파싱 실패 - lastDate: {lastDate}, today: {today}");
#endif
            }

            if (currentAttendanceCount >= daySlots.Length)
            {
                currentAttendanceCount = 0;
                GameInfo.Instance.attendanceCount.Value = 0;
                SaveToCloud();
            }
        }

        for (int i = 0; i < daySlots.Length; i++)
        {
            if (checkMarks != null && i < checkMarks.Length)
            {
                checkMarks[i].SetActive(i < currentAttendanceCount);
            }

            Image slotImage = daySlots[i].GetComponent<Image>();
            if (slotImage != null)
            {
                bool canReceiveToday = (i == currentAttendanceCount) && !isAttendedToday;
                bool isTodaySlot = isAttendedToday ? (i == currentAttendanceCount - 1) : (i == currentAttendanceCount);
                bool isSeventhDay = i == daySlots.Length - 1;

                if (bgSprites != null && bgSprites.Length >= 3)
                {
                    if (isTodaySlot)
                        slotImage.sprite = bgSprites[1];
                    else if (isSeventhDay)
                        slotImage.sprite = bgSprites[2];
                    else
                        slotImage.sprite = bgSprites[0];
                }

                if (bgColors != null && bgColors.Length >= 2)
                {
                    Color targetColor = isTodaySlot ? bgColors[1] : bgColors[0];
                    slotImage.GetComponent<Outline>().effectColor = targetColor;
                    slotImage.GetComponent<Shadow>().effectColor = targetColor;
                }

                slotImage.GetComponent<Button>().interactable = canReceiveToday;
            }
        }

        HideSeventhCheckMark();
    }

    private void UpdateGetRewardUI()
    {
        string lastDate = GameInfo.Instance.attendanceDate.Value;
        string today = ServerTimeManager.Instance.GetServerDate();

        if (string.IsNullOrEmpty(today))
            return;

        int currentAttendanceCount = GameInfo.Instance.attendanceCount.Value;

        bool isAttendedToday = lastDate == today;

        if (!isAttendedToday && !string.IsNullOrEmpty(lastDate))
        {
            if (DateTime.TryParseExact(lastDate, "yyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime lastDateTime) &&
                DateTime.TryParseExact(today, "yyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime todayDateTime))
            {
                if ((todayDateTime - lastDateTime).Days > 1)
                {
                    currentAttendanceCount = 0;
                    GameInfo.Instance.attendanceCount.Value = 0;
                    SaveToCloud();
                }
            }
            else
            {
#if UNITY_EDITOR
                Debug.LogError($"날짜 파싱 실패 - lastDate: {lastDate}, today: {today}");
#endif
            }

            if (currentAttendanceCount >= daySlots.Length)
            {
                currentAttendanceCount = 0;
                GameInfo.Instance.attendanceCount.Value = 0;
                SaveToCloud();
            }
        }

        for (int i = 0; i < daySlots.Length; i++)
        {
            if (checkMarks != null && i < checkMarks.Length)
            {
                checkMarks[i].SetActive(i < currentAttendanceCount);
            }
        }
    }

    private void OnDaySlotClick()
    {
        string lastDate = GameInfo.Instance.attendanceDate.Value;
        string today = ServerTimeManager.Instance.GetServerDate();
        if (string.IsNullOrEmpty(today))
        {
#if UNITY_EDITOR
            Debug.Log("인터넷 연결을 확인해주세요!");
#endif
            return;
        }

        if (lastDate == today)
        {
#if UNITY_EDITOR
            Debug.Log("오늘 이미 출석했습니다!");
#endif
            return;
        }

        GameInfo.LogEventMMP($"pop_tap_{(int)GameType.Promotion_Attendance}");
        DoAttendance();
    }

    private void DoAttendance()
    {
        string today = ServerTimeManager.Instance.GetServerDate();
        if (string.IsNullOrEmpty(today))
            return;

        int currentAttendanceCount = GameInfo.Instance.attendanceCount.Value;


        currentAttendanceCount++;


        if (currentAttendanceCount >= daySlots.Length)
        {
            currentAttendanceCount = daySlots.Length;
        }

        GameInfo.Instance.attendanceDate.Value = today;
        GameInfo.Instance.attendanceCount.Value = currentAttendanceCount;


        SaveToCloud();
        GiveAttendanceReward(currentAttendanceCount);
        UpdateGetRewardUI();
        PlayAttendanceEffect(currentAttendanceCount - 1);
        HideSeventhCheckMark();
    }

    private void GiveAttendanceReward(int day)
    {
        if (dailyRewards == null || day > dailyRewards.Length)
            return;

        int reward = dailyRewards[day - 1];

        if (IsChannel)
        {
            if (day == daySlots.Length)
            {
                ShortsUIManager.Instance.ShowUIEffectCoinOverUI(
                    EUIEffectType.Coin,
                    daySlots[day - 1].GetComponent<RectTransform>(),
                    goldIcon,
                    () =>
                    {
                        FirstParticleFinishedCoin(reward);
                    },
                    null
                );
            }
            else
            {
                ShortsUIManager.Instance.ShowUIEffectCoinOverUI(
                    EUIEffectType.Coin,
                    daySlots[day - 1].GetComponent<RectTransform>(),
                    goldIcon,
                    () => { FirstParticleFinishedCoin(reward); },
                    null
                );
            }
        }
        else
        {
            ShortsUIManager.Instance.ShowUIEffectShopCoin(EUIEffectType.Coin, daySlots[day - 1].GetComponent<RectTransform>(), reward, null);
        }

#if UNITY_EDITOR
        Debug.Log($"{day}일차 보상: {reward}");
#endif
    }

    private void HideSeventhCheckMark()
    {
        if (checkMarks != null && checkMarks.Length > 0)
        {
            checkMarks[daySlots.Length - 1].SetActive(false);
        }
    }

    private void PlayAttendanceEffect(int slotIndex)
    {
        if (checkMarks == null || slotIndex >= checkMarks.Length)
            return;

        checkMarks[slotIndex].SetActive(true);
    }

    /// <summary>
    /// 클라우드에 저장
    /// </summary>
    private void SaveToCloud()
    {

        GameInfo.Instance?.Save();
#if UNITY_EDITOR
        Debug.Log("[PromotionAttendance] 클라우드 저장 완료");
#endif
    }

    [ContextMenu("출석 데이터 초기화")]
    private void ResetAttendance()
    {
        GameInfo.Instance.attendanceDate.Value = "";
        GameInfo.Instance.attendanceCount.Value = 0;

        SaveToCloud();
        UpdateAttendanceUI();
#if UNITY_EDITOR
        Debug.Log("출석 데이터 초기화 완료");
#endif
    }

    // 오늘 출석 가능한지 체크
    public bool CanAttendToday()
    {
        if (!ServerTimeManager.Instance.IsTimeValid())
            return false;

        string lastDate = GameInfo.Instance.attendanceDate.Value;
        string today = ServerTimeManager.Instance.GetServerDate();
        return lastDate != today;
    }

    public void FirstParticleFinishedCoin(int coin)
    {
        goldEffect.gameObject.SetActive(true);
        goldEffect.Play();
        GameInfo.Instance.IncreaseShopGold(coin);
        ShortsUIManager.Instance.top.UpdateGold();
        GetTopUIGold();
        EventLog.CurrencyEarn(coin, LogEventCurrencyEarnSource.Attendance, false);
    }

    private void GetTopUIGold()
    {
        txtGold.text = GameInfo.Instance.Gold.ToString();
    }

    public void OnClose()
    {
        gameObject.SetActive(false);
        ShortsUIManager.Instance.popupUIs.ClosePopupPremiumPack();
        // Destroy(gameObject);
        //ShortsUIManager.Instance.ClosePromotion();
    }

    public void OnClickGoToShop()
    {
        if (ShortsUIManager.Instance.shop.gameObject.activeSelf)
            return;
        MainController.Instance?.mainSoundController.PlayEffect("btn_normal");
        ShortsUIManager.Instance.OpenPopupShop();
    }
}