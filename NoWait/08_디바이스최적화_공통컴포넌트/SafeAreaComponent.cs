using Shorts;
using UnityEngine;

public class SafeAreaComponent : MonoBehaviour
{
    void Awake()
    {
        if(ShortsUIManager.Instance != null) {
            ShortsUIManager.Instance.ApplySafeAreaPosition(transform as RectTransform);
        } else {
            dcUtil.ApplySafeAreaPosition(transform as RectTransform, false);
        }
    }
}