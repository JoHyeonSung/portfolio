using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
[AddComponentMenu("UI/UI Page")]
public class UIPage : HMonoBehaviour
{
    [HideInInspector] public string pageId;

    [Tooltip("이 페이지가 켜질 때 히스토리에 등록할지 여부입니다.")]
    public bool AutoPushToHistory = true;

    [Tooltip("꺼질 때, 현재 히스토리의 마지막 페이지가 자신이라면 pop 합니다.")]
    public bool AutoPopOnDisable = true;

    [Tooltip("Navigator에서 Back()을 호출했을 때 실행할 이벤트입니다. Inspector에서 OnClose 등 연결 가능.")]
    public UnityEvent OnRequestDisable;

    public UnityEvent OnPageEnter;
    public UnityEvent OnPageExit;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(pageId) || !UnityEditor.AssetDatabase.Contains(this))
        {
            pageId = System.Guid.NewGuid().ToString();
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif

    private void OnEnable()
    {
        if (AutoPushToHistory)
        {
            UIStackNavigator.Instance.RegisterPage(this);
            OnPageEnter?.Invoke();
        }
    }

    private void OnDisable()
    {
        if (AutoPopOnDisable)
        {
            UIStackNavigator.Instance.UnregisterIfTop(this);
            OnPageExit?.Invoke();
        }
    }

    public void RequestDisable()
    {
        OnRequestDisable?.Invoke();
    }
}
