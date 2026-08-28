using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class UIStackNavigator : HMonoBehaviour
{
    public static UIStackNavigator Instance { get; private set; }

    private readonly Stack<UIPage> history = new();
    private UIPage current;

    public bool isLock;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Update()
    {
#if UNITY_EDITOR || UNITY_ANDROID
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (UIManager.Instance.tutorialController.gameObject.activeSelf)
                return;

            if (isLock)
                return;
            Back();
    #if UNITY_EDITOR
            Debug.Log("<color=orange>[UIStackNavigator]</color> ESC 입력으로 Back() 호출됨");
    #endif
        }
#endif
    }

    /// <summary>
    /// 페이지가 열릴 때 호출됩니다.
    /// </summary>
    public void RegisterPage(UIPage page)
    {
        if (current == page)
            return;

        // 중복된 페이지가 이미 스택에 있다면, 그 이후 모두 제거
        if (history.Contains(page))
        {
            while (history.Count > 0 && history.Peek() != page)
            {
                history.Pop();
            }
            history.Pop(); // 자기 자신도 제거
        }

        if (current != null && current != page)
        {
            history.Push(current);
        }

        current = page;
    }

    /// <summary>
    /// 페이지가 닫힐 때 호출됩니다.
    /// 현재 페이지가 자기 자신이라면 pop 처리합니다.
    /// </summary>
    public void UnregisterIfTop(UIPage page)
    {
        if (current == page)
        {
            current = history.Count > 0 ? history.Pop() : null;
        }
    }

    /// <summary>
    /// 마지막 페이지를 닫고, 그 전 페이지로 이동 요청을 전달합니다.
    /// </summary>
    public void Back()
    {
        if (history.Count == 0)
        {
            Debug.LogWarning("Navigator: 되돌아갈 페이지가 없습니다.");
            return;
        }

        var pageToClose = current;
        current = history.Pop();

        pageToClose?.RequestDisable(); // 인스펙터에서 연결된 OnClose() 호출
    }

    /// <summary>
    /// 스택을 완전히 초기화합니다.
    /// </summary>
    public void Clear()
    {
        history.Clear();
        current = null;
    }

    /// <summary>
    /// 현재 표시 중인 페이지를 반환합니다.
    /// </summary>
    public UIPage PeekCurrent() => current;
}
