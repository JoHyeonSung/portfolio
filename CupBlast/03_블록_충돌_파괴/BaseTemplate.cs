using TMPro;
using UnityEngine;

/// <summary>
/// HP/Curtain Template Prefab에 붙이는 MonoBehaviour.
/// 인스펙터에서 TMP 참조를 연결해 두면, 씬 생성 후 BlockManager 등에서
/// baseTemplate.LabelText.text = "..." 식으로 바로 접근할 수 있다.
/// </summary>
public class BaseTemplate : MonoBehaviour
{
    [Tooltip("이 템플릿 프리팹 내에서 텍스트를 표시할 TMP 컴포넌트.")]
    public TextMeshPro LabelText;
    /// <summary>텍스트를 설정한다. LabelText가 null이면 무시.</summary>
    public void SetText(string value)
    {
        if (LabelText != null)
            LabelText.text = value;
    }

    public void SetLabelScale(float scaleX, float scaleY)
    {
        if (LabelText != null)
            LabelText.transform.localScale = new Vector3(LabelText.transform.localScale.x * scaleX, LabelText.transform.localScale.y * scaleY, LabelText.transform.localScale.z);
    }

    public void SetLabelScale(Vector3 scale)
    {
        if(LabelText != null)
            LabelText.transform.localScale = scale;
        
    }

    /// <summary>텍스트를 비운다.</summary>
    public void ClearText()
    {
        if (LabelText != null)
            LabelText.text = string.Empty;
    }
}
