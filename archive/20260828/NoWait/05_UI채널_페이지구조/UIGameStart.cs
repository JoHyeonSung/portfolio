using Shorts;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine.Localization.Settings;

public class UIGameStart : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Button btnGameStart;
    public Button GetBtnGameStart() => btnGameStart;
    [SerializeField] private Button btnReStart;
    [SerializeField] private GameObject objGameStart;
    [SerializeField] private Transform ringFx;
    [SerializeField] private TextMeshProUGUI txtFx;
    private Vector2 initRighPos = new Vector2(0, -282f);
    private float offSet = 61f;
    bool IsFxActive = false;
    UnityEvent onGameStart = new();
    UnityEvent onContinue = new();

    [Header("Fx Settings")]
    [SerializeField] private Animator fxAnim;
    [Header("Swipe Settings")]
    [SerializeField] private float swipeThreshold = 150f;

    [Header("Need Resource Settings")]
    [SerializeField] private GameObject objHeart;
    [SerializeField] private List<GameObject> resourceTypeIcons;
    [SerializeField] private List<GameObject> resourceCountObjects;
    [SerializeField] private List<GameObject> resourceInfiniteObjects;
    [SerializeField] private List<TextMeshProUGUI> resourceCountTexts;
    [SerializeField] private TextMeshProUGUI resourceRemainTimeText;
    [SerializeField] private List<GameObject> resourceRefillAnimationObjects;
    [SerializeField] private RectTransform useTicketRect;
    [SerializeField] private CanvasGroup useTicketCanvasGroup;
    private int _resourceCount = 0;

    private Vector2 pointerDownPos;
    public bool IsStateContinue => btnReStart.gameObject.activeSelf;

    private bool isOnStartGame = false;

    private GameBase _gameBase;
    public void SetGameBase(GameBase gameBase) => _gameBase = gameBase;

    #region Channel Tuto
    public void OnPointerDown(PointerEventData eventData)
    {
        pointerDownPos = eventData.position;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (IsFxActive)
            return;
        if (GameInfo.Instance.GetShortsMode() != ShortsModeType.Channel)
            return;
        Vector2 pointerUpPos = eventData.position;
        float swipeDistanceY = pointerUpPos.y - pointerDownPos.y;

        if (Mathf.Abs(swipeDistanceY) > swipeThreshold)
        {
            SwipeVertical(swipeDistanceY > 0);
        }
    }

    public void SwipeVertical(bool isSwipeUp)
    {
#if UNITY_EDITOR
        Debug.Log(isSwipeUp ? "위로 스와이프" : "아래로 스와이프");
#endif
        ResetFxRing(true);

        var target = MainController.Instance.panelChannelGame.gameBase.uiTimeline.btnBackToChannel;
        var targetNewPos = new Vector2(target.transform.position.x + offSet, target.transform.position.y + offSet);
        Sequence seq = DOTween.Sequence();
        float duration = 0.45f;
        seq.Append(ringFx.transform.DOMove(targetNewPos, duration).SetEase(Ease.Linear));
        seq.Join(ringFx.GetComponent<CanvasGroup>().DOFade(1f, duration).SetEase(Ease.Linear));

        seq.Append(ringFx.transform.DOScale(0.5f, duration).SetEase(Ease.Linear));
        seq.Join(txtFx.transform.DOScale(0.9f, duration)).SetEase(Ease.Linear);
        seq.Append(ringFx.transform.DOScale(1.3f, duration).SetEase(Ease.Linear));
        seq.Join(txtFx.transform.DOScale(1f, duration)).SetEase(Ease.Linear);

        seq.Append(ringFx.transform.DOScale(0.5f, duration).SetEase(Ease.Linear));
        seq.Join(txtFx.transform.DOScale(0.9f, duration)).SetEase(Ease.Linear);
        seq.Append(ringFx.transform.DOScale(1.3f, duration).SetEase(Ease.Linear));
        seq.Join(txtFx.transform.DOScale(1f, duration)).SetEase(Ease.Linear);

        seq.OnComplete(() =>
        {
            RingFxActive(false);
            SetIsFxFlag(false);
        });
    }

    public void ResetFxRing(bool IsInit = false)
    {
        ringFx.transform.localPosition = initRighPos;
        ringFx.localScale = Vector3.one;
        ringFx.GetComponent<CanvasGroup>().alpha = 0;
        txtFx.transform.localScale = Vector3.one;
        if (IsInit)
        {
            SetIsFxFlag(true);
            RingFxActive(true);
        }
        else
        {
            SetIsFxFlag(false);
            RingFxActive(false);
        }
    }

    private void RingFxActive(bool isActive)
    {
        ringFx.gameObject.SetActive(isActive);
        txtFx.gameObject.SetActive(isActive);
    }

    private void SetIsFxFlag(bool IsSet)
    {
        IsFxActive = IsSet;
    }
    #endregion

    #region Timeline Tuto

    public void TimeLineTuto()
    {

        //== 튜토리얼 == 
        if (Shorts.GameInfo.Instance.tutorialSwipeCompleted.Value == false)
            return;

        //== 타임라인 == 
        if (GameInfo.Instance.GetShortsMode() != ShortsModeType.Timeline)
            return;

        //== 2틀이 지나면 삭제 ==
        int attendanceDay = PlayerPrefs.GetInt("AttendanceDay", 1);
        if (attendanceDay > 2)
        {
            return;
        }

        TimeLineStart();
    }

    private void TimeLineStart()
    {
        TimeLineReset(true);

    }

    private void TimeLineReset(bool IsReset = false)
    {
        fxAnim.gameObject.SetActive(IsReset);
    }

    public void ResetTimeline()
    {
        btnGameStart.gameObject.SetActive(true);
        objGameStart.gameObject.SetActive(false);
        btnReStart.gameObject.SetActive(false);

    }

    public void TutoGameStart()
    {
        var gameBase = MainController.Instance?.GetTimelineGameBase();
        if (gameBase != null)
        {
            gameBase?.uiTimeline?.ShowSwipeLockButton();
        }
        HideAll();
        objGameStart.SetActive(true);
        ResetFxRing(false);
        dcUtil.DelayCallbackUnscaledTime(0.5f, () =>
        {
            gameObject.SetActive(false);
            MainController.Instance?.OnGameStart();
            onGameStart?.Invoke();
        });
    }
    #endregion

    public void HideAll()
    {
        btnGameStart.gameObject.SetActive(false);
        btnReStart.gameObject.SetActive(false);
        objGameStart.SetActive(false);
    }

    private void OnEnable()
    {
        if (HeartManager.Instance != null)
        {
            HeartManager.Instance.OnHeartChanged += HandleResourceCountChanged;
            HeartManager.Instance.OnTicketChanged += HandleResourceCountChanged;
            HeartManager.Instance.OnInfiniteHeartActivated += HandleInfiniteActivated;
            HeartManager.Instance.OnInfiniteHeartExpired += HandleInfiniteExpired;
            HeartManager.Instance.OnInfiniteTicketActivated += HandleInfiniteActivated;
            HeartManager.Instance.OnInfiniteTicketExpired += HandleInfiniteExpired;

            SetupResourceUI();
        }
    }

    private void OnDisable()
    {
        if (HeartManager.Instance != null)
        {
            HeartManager.Instance.OnHeartChanged -= HandleResourceCountChanged;
            HeartManager.Instance.OnTicketChanged -= HandleResourceCountChanged;
            HeartManager.Instance.OnInfiniteHeartActivated -= HandleInfiniteActivated;
            HeartManager.Instance.OnInfiniteHeartExpired -= HandleInfiniteExpired;
            HeartManager.Instance.OnInfiniteTicketActivated -= HandleInfiniteActivated;
            HeartManager.Instance.OnInfiniteTicketExpired -= HandleInfiniteExpired;
        }
    }

    public void Show(UnityAction callback, bool bSkipGameStart, float skipDelay)
    {
        if (bSkipGameStart == true)
        {
            gameObject.SetActive(false);
            dcUtil.DelayCallbackUnscaledTime(skipDelay, () => callback?.Invoke());
        }
        else
        {
            gameObject.SetActive(true);
            HideAll();
            btnGameStart.gameObject.SetActive(true);
            onGameStart.RemoveAllListeners();
            onGameStart.AddListener(callback);
        }

        resourceRefillAnimationObjects.SetActiveTargets(false);

        SetupResourceUI();
    }

    public void ShowContinue(UnityAction callback)
    {
        gameObject.SetActive(true);
        HideAll();
        btnReStart.gameObject.SetActive(true);
        onContinue.RemoveAllListeners();
        onContinue.AddListener(callback);
        Time.timeScale = 0f;
    }

    public void ShowResourceRefillAnimation()
    {
        resourceRefillAnimationObjects.SetActiveTargets(true);
        var gameType = _gameBase.gameBaseProperty.type;
        var config = HeartManager.Instance.GetGameConfig(gameType);
        int idx = config.type == TicketType.Heart ? 0 : 1;
        resourceTypeIcons.SetActiveTargetOnly(idx);
        _resourceCount = HeartManager.Instance.GetCurrentCount(gameType);
        resourceCountTexts[idx].text = _resourceCount.ToString();
    }

    public void RefreshResource()
    {
        SetupResourceUI();
    }

    private void SetupResourceUI()
    {
        if (_gameBase == null || HeartManager.Instance == null)
        {
            objHeart.SetActive(false);
            return;
        }

        var gameType = _gameBase.gameBaseProperty.type;
        var config = HeartManager.Instance.GetGameConfig(gameType);

        if (!config.HasResource)
        {
            objHeart.SetActive(false);
            return;
        }

        objHeart.SetActive(true);
        int idx = config.type == TicketType.Heart ? 0 : 1;
        resourceTypeIcons.SetActiveTargetOnly(idx);
        resourceCountTexts[idx].text = HeartManager.Instance.GetCurrentCount(gameType).ToString();

        bool isInfinite = config.type == TicketType.Heart
            ? HeartManager.Instance.IsInfiniteHeartActive()
            : HeartManager.Instance.IsInfiniteTicketActive();

        resourceInfiniteObjects.SetActiveTargets(isInfinite);
        resourceCountObjects.SetActiveTargets(!isInfinite);

        if (isInfinite)
        {
            _remainTime = config.type == TicketType.Heart
                ? HeartManager.Instance.GetInfiniteHeartRemaining()
                : HeartManager.Instance.GetInfiniteTicketRemaining();
            resourceRemainTimeText.gameObject.SetActive(true);
            resourceRemainTimeText.text = HeartManager.Instance.GetInfiniteRemainingText(gameType);
        }
        else
        {
            if (HeartManager.Instance.IsResourceFull(gameType))
            {
                _remainTime = TimeSpan.Zero;
                resourceRemainTimeText.gameObject.SetActive(false);
            }
            else
            {
                TimeSpan regenRemaining = HeartManager.Instance.GetRegenRemaining(gameType);
                
                if (HeartManager.Instance.IsOfflineMode || regenRemaining.TotalSeconds > 0)
                {
                    _remainTime = regenRemaining;
                    resourceRemainTimeText.gameObject.SetActive(true);
                    resourceRemainTimeText.text = HeartManager.Instance.GetRegenRemainingText(gameType);
                }
                else
                {
                    _remainTime = TimeSpan.Zero;
                    resourceRemainTimeText.gameObject.SetActive(false);
                }
            }
        }

        _lastRemainSeconds = (int)_remainTime.TotalSeconds;
    }

    private void HandleResourceCountChanged(GameType changedType, int _)
    {
        if (_gameBase == null) return;
        if (changedType != _gameBase.gameBaseProperty.type) return;
        SetupResourceUI();
    }

    private void HandleInfiniteActivated(TimeSpan _) => SetupResourceUI();
    private void HandleInfiniteExpired() => SetupResourceUI();

    public void OnClickGameStart()
    {
        if(isOnStartGame == true) return;
        isOnStartGame = true;
        var config = HeartManager.Instance.GetGameConfig(_gameBase.gameBaseProperty.type);
        if (config.HasResource)
        {
            if (HeartManager.Instance.IsOfflineMode && HeartManager.Instance.IsInfiniteResource(_gameBase.gameBaseProperty.type))
            {
                ShortsUIManager.Instance.ShowPopupNotice(_gameBase.gameBaseProperty.uiType, LocalizationSettings.StringDatabase.GetLocalizedString("Common", $"UI_OFFLINE"), null);
                isOnStartGame = false;
            }
            else if (HeartManager.Instance.IsOfflineMode && !HeartManager.Instance.IsInfiniteResource(_gameBase.gameBaseProperty.type) &&
            HeartManager.Instance.GetCurrentCount(_gameBase.gameBaseProperty.type) <= 0)
            {
                ShortsUIManager.Instance.ShowPopupNotice(_gameBase.gameBaseProperty.uiType, LocalizationSettings.StringDatabase.GetLocalizedString("Common", $"UI_OFFLINE"), null);
                isOnStartGame = false;
            }
            else
            {
                OnGameStart();
            }
        }
        else
        {
            OnGameStart();
        }
    }

    public void OnGameStart()
    {
        // 재화 체크 및 티켓 소모
        if (_gameBase != null && HeartManager.Instance != null)
        {
            var gameType = _gameBase.gameBaseProperty.type;
            var config = HeartManager.Instance.GetGameConfig(gameType);
            if (config.HasResource)
            {
                if (!HeartManager.Instance.CanPlay(gameType))
                {
                    if (GameInfo.Instance.IsAdProtectedByTime())
                    {
                        if (config.type == TicketType.Heart && !GameInfo.Instance.IsReceivedFirstDayHeartBonus.Value)
                        {
                            isOnStartGame = false;
                            ShortsUIManager.Instance.popupUIs.OpenUIPopupFirstDayHeartBonus(() => OnClickGameStart());
                            return;
                        }
                        else if (config.type == TicketType.Ticket && !GameInfo.Instance.IsReceivedFirstDayTicketBonus.Value)
                        {
                            isOnStartGame = false;
                            ShortsUIManager.Instance.popupUIs.OpenUIPopupFirstDayTicketBonus(() => OnClickGameStart());
                            return;
                        }
                    }

                    ShortsUIManager.Instance.ShowNeedResourcePanel(_gameBase.gameBaseProperty.uiType, gameType, () => 
                    {
                        OnClickGameStart();
                    });
                    Debug.LogWarning($"[UIGameStart] 재화가 부족하여 게임을 시작할 수 없습니다. ({config.type})");
                    isOnStartGame = false;
                    return;
                }
                // 티켓 타입은 게임 시작 시 소모 (하트 타입은 OnGameOver Lose 시 소모)
                if (config.type == TicketType.Ticket)
                {
                    HeartManager.Instance.ConsumeTicket(gameType, config);
                    UseTicketSequence();
                    dcUtil.DelayCallbackUnscaledTime(totalDuration, () => OnGameStartCallback());
                    return;
                }
            }
        }

        OnGameStartCallback();
    }

    [Header("Use Ticket Anim Settings")]
    [SerializeField] private float moveDistance = 250f;
    [SerializeField] private float totalDuration = 1f;

    [SerializeField] private float fadeInDuration = 0.2f;
    [SerializeField] private float holdDuration = 0.6f;
    [SerializeField] private float fadeOutDuration = 0.2f;

    [SerializeField] private float punchScaleStrength = 0.35f;
    [SerializeField] private float punchScaleDuration = 0.35f;
    [SerializeField] private int punchVibrato = 8;

    private Sequence _useTicketSequence;

    [ContextMenu("UseTicketSequence")]
    private void UseTicketSequence()
    {
        useTicketRect.anchoredPosition = new Vector2(0, 50);
        useTicketRect.localScale = Vector3.zero;
        useTicketCanvasGroup.alpha = 0;

        useTicketRect.gameObject.SetActive(true);

        _useTicketSequence?.Kill();
        _useTicketSequence = DOTween.Sequence();
        _useTicketSequence.SetUpdate(true);
        _useTicketSequence.Append(useTicketCanvasGroup
        .DOFade(1f, fadeInDuration)
        .SetEase(Ease.OutQuad));
        _useTicketSequence.Join(useTicketRect
            .DOScale(1.2f, fadeInDuration * 0.6f)
            .SetEase(Ease.OutQuad));

        // 1.2 -> 1 복귀
        _useTicketSequence.Append(useTicketRect
            .DOScale(1f, fadeInDuration * 0.4f)
            .SetEase(Ease.InQuad));

        // 이동은 전체 구간이므로 Insert로
        _useTicketSequence.Insert(0f, useTicketRect
            .DOAnchorPosY(moveDistance, totalDuration)
            .SetEase(Ease.OutCubic));

        // Hold 후 Fade Out
        _useTicketSequence.Insert(fadeInDuration + holdDuration, useTicketCanvasGroup
            .DOFade(0f, fadeOutDuration)
            .SetEase(Ease.InQuad));
        // 완료 후 위치 복구 (재사용 시 필요)
        _useTicketSequence.OnComplete(() =>
        {
            useTicketRect.anchoredPosition = new Vector2(0, 50);
            useTicketRect.localScale = Vector3.one;
            useTicketCanvasGroup.alpha = 0;
        });

        _useTicketSequence.Play();

    }

    private void OnGameStartCallback()
    {
        var gameBase = MainController.Instance?.GetTimelineGameBase();
        if (gameBase != null)
        {
            gameBase.PlayEffectSound("common_start");
            gameBase?.uiTimeline?.ShowSwipeLockButton();

            // AdManager.Instance.CheckAndResetOneGameTimer(gameBase?.gameBaseProperty.type ?? GameType.NA);

            // if (GameInfo.Instance.GetShortsMode() == ShortsModeType.Timeline && GameInfo.Instance.IsTutorial == false)
            // {
            //     AdManager.Instance.TryShowInterstitial(() => AdManager.Instance.HideLoading());
            // }
        }
        HideAll();
        objGameStart.SetActive(true);
        ResetFxRing(false);
        dcUtil.DelayCallbackUnscaledTime(0.5f, () =>
        {
            isOnStartGame = false;
            gameObject.SetActive(false);
            MainController.Instance?.OnGameStart();
            onGameStart?.Invoke();
        });
    }

    public void OnContinue()
    {
        var gameBase = MainController.Instance?.GetTimelineGameBase();
        if (gameBase != null)
        {
            gameBase.PlayEffectSound("common_start");
        }
        Time.timeScale = 1f;
        gameObject.SetActive(false);
        btnReStart.gameObject.SetActive(false);
        MainController.Instance?.OnGameStart();
        onContinue?.Invoke();
    }

    #region Unity Event

    private TimeSpan _remainTime;
    private int _lastRemainSeconds = -1;

    private void Update()
    {
        if (_gameBase == null || HeartManager.Instance == null) return;

        var gameType = _gameBase.gameBaseProperty.type;
        var config = HeartManager.Instance.GetGameConfig(gameType);
        if (!config.HasResource) return;

        bool isInfinite = HeartManager.Instance.IsInfiniteResource(gameType);

        TimeSpan newRemaining = isInfinite
            ? (config.type == TicketType.Heart
                ? HeartManager.Instance.GetInfiniteHeartRemaining()
                : HeartManager.Instance.GetInfiniteTicketRemaining())
            : HeartManager.Instance.GetRegenRemaining(gameType);

        int newSeconds = (int)newRemaining.TotalSeconds;
        if (newSeconds == _lastRemainSeconds) return;

        _lastRemainSeconds = newSeconds;
        _remainTime = newRemaining;

        if (HeartManager.Instance.IsOfflineMode || newSeconds > 0)
        {
            resourceRemainTimeText.gameObject.SetActive(true);
            resourceRemainTimeText.text = isInfinite
                ? HeartManager.Instance.GetInfiniteRemainingText(gameType)
                : HeartManager.Instance.GetRegenRemainingText(gameType);
        }
        else
        {
            // 타이머 만료 → 전체 재초기화 (무한 만료 포함)
            SetupResourceUI();
        }
    }
    #endregion

}