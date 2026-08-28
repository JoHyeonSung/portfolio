using System.Collections;
using System.Collections.Generic;
using Shorts;
using UnityEngine;
using UnityEngine.UI;

public class UIPromotion : GameBase
{
    public Button buttonClose;

    public void Show(bool bAsPopup = false)
    {
        gameObject.SetActive(true);
        buttonClose.gameObject.SetActive(bAsPopup);
        buttonClose.onClick.RemoveAllListeners();
        buttonClose.onClick.AddListener(OnClose);
    }
    public void OnClose() {
        gameObject.SetActive(false);
        ShortsUIManager.Instance.ClosePromotion();
    }   
}
