using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;
using Shorts;
using UnityEngine.SceneManagement;
using TMPro;
using System.Linq;
public class UILoading : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Image loading;
    [SerializeField] private TextMeshProUGUI txtLoadingMsg;
    [SerializeField] private List<GameObject> group;
    [Header("Localization")]
    private List<Func<Task>> initializeTasks = new List<Func<Task>>();
    private const string LANGUAGE_KEY = "LANGUAGE_KEY";

    public bool isInitialized = false;

    private void Awake()
    {
        // RegisterTask();
    }

    public void Show()
    {
        gameObject.SetActive(true);
        foreach (var obj in group)
            obj.SetActive(false);
    }
    public void ReadyIntro()
    {
        gameObject.SetActive(true);
        animator.enabled = false;
        foreach (var obj in group)
            obj.SetActive(false);
    }
    public async Task BeginIntro()
    {
        animator.enabled = true;

        foreach (var obj in group)
            obj.SetActive(true);

        await Task.Delay(10);

        while (animator.GetCurrentAnimatorStateInfo(0).IsName("Intro") == true && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
        {
            // dcUtil.Log(animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
            await Task.Delay(10);
        }

        dcUtil.Log("인트로 완료");
    }
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void LoadingBegin()
    {
        animator.enabled = false;
        loading.fillAmount = 0f;
        txtLoadingMsg.gameObject.SetActive(false);
    }
    public void UpdateLoading(float amount, float delay)
    {
        loading.DOKill(true);
        loading.DOFillAmount(amount, delay).SetUpdate(true).SetEase(Ease.Linear);
    }

    void CompleteLoading() {
        loading.DOKill(true);
    }

    public void NextNormalize()
    {
        this.gameObject.SetActive(true);
        animator.enabled = true;
        animator.Update(1f);
    }

    public async Task ShowIntro()
    {
        ReadyIntro();

        await Task.Delay(300);

        await BeginIntro();
    }

    public async Task ShowLoading(List<Func<Task>> tasks, bool bNeedEventLog = false)
    {
        if(bNeedEventLog == true) GameInfo.LogEvent("start_loading_00_begin");

        var currentStep = 0;
        var totalSteps = 0;
        gameObject.SetActive(true);
        LoadingBegin();
        // if (isInitialized == false)
        // {
        //     await ExecuteInitializeTasks();
        // }
        initializeTasks.Clear();
        RegisterTask();
        RegisterInitializeTasks(tasks);

        totalSteps = initializeTasks.Count;

        // 등록된 초기화 작업들 실행
        foreach (var task in initializeTasks)
        {
            currentStep++;
            if(currentStep == totalSteps && totalSteps > 1)
                txtLoadingMsg.gameObject.SetActive(true);
            float progress = (float)currentStep / (float)totalSteps;
            dcUtil.Log($"begin currentStep = {currentStep}, target progress = {progress}");
            UpdateLoading(progress, 3f);
            await task();
            dcUtil.Log($"end currentStep = {currentStep}");
            if(bNeedEventLog == true) GameInfo.LogEvent($"start_loading_{currentStep:D2}_{totalSteps:D2}_{task.Method.Name}");
            await Task.Yield();
        }

        CompleteLoading();

        await Task.Delay(100);

        if(bNeedEventLog == true) GameInfo.LogEvent($"start_loading_{totalSteps+1:D2}_end");

        if (isInitialized == false)
        {
            if (isLoginSuccess == false)
            {
                await Task.Yield();
                var msg = "";
#if UNITY_ANDROID && !UNITY_EDITOR
            msg = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "UI_Login_Failed_Android");
#elif UNITY_IOS && !UNITY_EDITOR
            msg = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "UI_Login_Failed_iOS");
#elif UNITY_EDITOR
                msg = LocalizationSettings.StringDatabase.GetLocalizedString("Common", "UI_Login_Failed_Android");
#endif
                ShortsUIManager.Instance.ShowPopupNotice(CommonUIType.Dark2D, msg, () =>
                {
                    gameObject.SetActive(false);
                });
            }

            if (isLoginSuccess == true)
            {
                gameObject.SetActive(false);
            }

            isInitialized = true;
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private async Task ExecuteInitializeTasks()
    {
        foreach (var task in initializeTasks)
        {
            await task();
        }
    }

    private void RegisterTask()
    {
        if (isInitialized == true)
            return;

        RegisterInitializeTask(InitializeLocalization);
        RegisterInitializeTask(InitializeLogin);
        RegisterInitializeTask(InitializeCloudData);
        RegisterInitializeTask(InitializeIAP);
    }

    public void RegisterInitializeTask(Func<Task> task)
    {
        initializeTasks.Add(task);
    }

    public void RegisterInitializeTasks(List<Func<Task>> tasks)
    {
        initializeTasks.AddRange(tasks);
    }

    private async Task InitializeLocalization()
    {
        if (PlayerPrefs.HasKey(LANGUAGE_KEY))
        {
            string code = PlayerPrefs.GetString(LANGUAGE_KEY);
            await SetLocalization(code);
        }
        else
        {
            await SetLocalizationBySystemLanguage();
        }
    }

    private async Task InitializeCloudData()
    {
        await Shorts.GameInfo.Instance.CheckCloudData();
    }

    private async Task InitializeIAP()
    {
        await IAPManager.Instance.InitIAPAndServices();
    }

    private bool isLoginSuccess = false;

    private async Task InitializeLogin()
    {
        bool bNeedAwait = true;
        if(GameInfo.Instance.IsInited() == true) {
            bNeedAwait = false;
        }
            
        bool success = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        var task = GooglePlayGamesManager.InitAndLogin();
        if(bNeedAwait == true) {
            success = await task;
        } else {
            success = true;
        }
#elif UNITY_IOS && !UNITY_EDITOR
        var tcs = new TaskCompletionSource<bool>();
        GameCenter.GameCenterLogin((isSuccess) =>
        {
            if (isSuccess)
            {
                Debug.Log("GameCenter Login Success");
                tcs.TrySetResult(true);
            }
            else
            {
                Debug.Log("GameCenter Login Failed");
                tcs.TrySetResult(false);
            }
        });
        if(bNeedAwait == true) {
            success = await tcs.Task;
        } else {
            success = true;
        }
#endif
#if UNITY_EDITOR
        success = true;
#endif

        isLoginSuccess = success;
    }

    private async Task SetLocalizationBySystemLanguage()
    {
        string code = Application.systemLanguage switch
        {
            SystemLanguage.Arabic => "ar",
            SystemLanguage.ChineseSimplified => "zh-Hans",
            SystemLanguage.ChineseTraditional => "zh-Hant",
            SystemLanguage.English => "en-US",
            SystemLanguage.French => "fr-FR",
            SystemLanguage.German => "de-DE",
            SystemLanguage.Hindi => "hi-IN",
            SystemLanguage.Indonesian => "id-ID",
            SystemLanguage.Italian => "it-IT",
            SystemLanguage.Japanese => "ja-JP",
            SystemLanguage.Korean => "ko-KR",
            SystemLanguage.Portuguese => "pt-PT",
            SystemLanguage.Russian => "ru-RU",
            SystemLanguage.Spanish => "es-ES",
            SystemLanguage.Turkish => "tr-TR",
            _ => "en-US"
        };

        await SetLocalization(code);
    }



    private async Task SetLocalization(string code)
    {
#if UNITY_EDITOR
        Debug.Log("로컬라이제이션 설정");
#endif
        AsyncOperationHandle<LocalizationSettings> localeOp = LocalizationSettings.InitializationOperation;

        if (!localeOp.IsDone)
        {
            localeOp.Completed += _ => SetLocalizationHandler(code);
        }
        else
        {
            SetLocalizationHandler(code);
        }

        await Task.Delay(1000);
    }

    private async void SetLocalizationHandler(string code)
    {
#if UNITY_EDITOR
        Debug.Log("로컬라이제이션 초기화 완료");
#endif
        var locale = LocalizationSettings.AvailableLocales.Locales
                    .Find(l => l.Identifier.Code == code);

        if (locale != null)
        {
            LocalizationSettings.SelectedLocale = locale;
            PlayerPrefs.SetString(LANGUAGE_KEY, code);
            PlayerPrefs.Save();
        }

        // [FontManager] 언어 세팅에 맞춰 폰트 로드
        string currentLocale = PlayerPrefs.GetString(LANGUAGE_KEY, "en");
        await FinalFlow.FontMemoryManager.Instance.ChangeLanguageFont(currentLocale);
    }

}
