using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using Shorts;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;
using UnityEngine.UI;

public class TutorialSwipe : MonoBehaviour
{
    [SerializeField] List<TutorialSwipePanel> tutorialObjects = new List<TutorialSwipePanel>();
    TutorialSwipePanel curentTutorialObject;

    public UnityAction onTutorialComplete;
    UITimeline lastTimeline;

    int step = 0;
    private Sequence confirmBtnSequence;
    private Sequence arrowSequence;
    public Transform tutoEndConfirm_Btn;
    public Transform tutoArrow_Img;
    public void InitTutorial()
    {
        step = 0;
        ShowTutorial(step);
        MainController.Instance.AddEventOnCompleteSwipe(OnCompleteSwipe);
    }

    public void ShowTutorial(int step)
    {
        for (int i = 0; i < tutorialObjects.Count; i++)
        {
            if (i == step)
            {
                tutorialObjects[i].gameObject.SetActive(true);
                curentTutorialObject = tutorialObjects[i];
                ShowBoxTween(tutorialObjects[i]);
            }
            else
            {
                tutorialObjects[i].gameObject.SetActive(false);
            }
        }

        switch (step)
        {
            case 0:
                OnTutorial1();
                break;
            case 1:
                OnTutorial2();
                break;
            case 2:
                OnTutorial3();
                break;
            case 3:
                OnTutorial4();
                break;
            default:
                break;
        }

        FinalFlow.EventLog.TutoExplore(step+1);
    }

    private void ShowBoxTween(TutorialSwipePanel panel)
    {
        var box = panel.transformBox;
        box.localScale = Vector3.one;
        Sequence seq = DOTween.Sequence().SetUpdate(true);
        seq.SetDelay(0.1f);
        seq.Append(box.DOScale(1.08f, 0.2f).SetEase(Ease.OutQuad));
        seq.Append(box.DOScale(1f, 0.2f).SetEase(Ease.InOutQuad));
    }

    bool OnCheckPrev()
    {
        return step == 0;
    }
    bool OnCheckNext()
    {
        return step == 1;
    }
    void OnCompleteSwipe()
    {
        step++;
        ShowTutorial(step);
        if (step >= tutorialObjects.Count)
        {
            //EndTutorial();
        }
    }

    public void OnTutorial1()
    {
        dcUtil.Log();
        GameInfo.LogEventMMP("tuto_001");
        MainController.Instance.SetLockSwipePrev(true);
        MainController.Instance.currentPanel.gameBase?.uiGameStart.gameObject.SetActive(false);
        MainController.Instance.nextPanel.gameBase?.uiGameStart.gameObject.SetActive(false);
        // FinalFlow.EventLog.TutoExplore(1);
    }
    public void OnTutorial2()
    {
        dcUtil.Log();
        GameInfo.LogEventMMP("tuto_002");
        MainController.Instance.SetLockSwipeNext(true);
        MainController.Instance.SetLockSwipePrev(false);
        MainController.Instance.currentPanel.gameBase?.uiGameStart.gameObject.SetActive(false);
        MainController.Instance.nextPanel.gameBase?.uiGameStart.gameObject.SetActive(false);
        // MainController.Instance.currentPanel.gameBase.uiGameStart.gameObject.SetActive(false);
        // FinalFlow.EventLog.TutoExplore(2);
    }
    public void OnTutorial3()
    {
        dcUtil.Log();
        GameInfo.LogEventMMP("tuto_003");
        MainController.Instance.SetLockSwipeNext(true);
        MainController.Instance.SetLockSwipePrev(true);
        MainController.Instance.currentPanel.gameBase.uiGameStart.gameObject.SetActive(true);
        MainController.Instance.nextPanel.gameBase.uiGameStart.gameObject.SetActive(true);
        Vector3 gamestartPos = MainController.Instance.currentPanel.gameBase.uiGameStart.GetBtnGameStart().transform.position;
        gamestartPos = gamestartPos + new Vector3(100, -170, 0);
        curentTutorialObject.skeletonFinger.transform.position = gamestartPos;
        // FinalFlow.EventLog.TutoExplore(3);
    }
    public void OnTutorial3ClickStartButton()
    {
        dcUtil.Log();
        curentTutorialObject.gameObject.SetActive(false);
        MainController.Instance.currentPanel.gameBase.uiGameStart.OnGameStart();
        dcUtil.DelayCallbackUnscaledTime(0.3f, () => OnCompleteSwipe());
    }
    public void OnTutorial4()
    {
        dcUtil.Log();
        GameInfo.LogEventMMP("tuto_004");
        MainController.Instance.SetLockSwipePrev(false);
        MainController.Instance.SetLockSwipeNext(false);
        ShortsUIManager.Instance.HideHowToPopup();

        lastTimeline = MainController.Instance.currentPanel.gameBase?.uiTimeline;
        lastTimeline.btnLock.transform.SetParent(transform);
        lastTimeline.btnLock.transform.SetAsFirstSibling();

        tutoArrow_Img.transform.SetParent(lastTimeline.btnLock.transform);
        tutoArrow_Img.gameObject.SetActive(true);
        tutoArrow_Img.GetComponent<RectTransform>().anchoredPosition = new Vector2(-300f, 0f);

        curentTutorialObject.transformHand.transform.position = lastTimeline.btnLock.transform.position + Vector3.left * 50f;
        lastTimeline.btnLock.GetComponent<UIHoldButton>().enabled = false;
        lastTimeline.btnLock.GetComponent<Button>().enabled = false;
        StartConfirmButtonAnimation();
        StartArrowAnimation();
        // FinalFlow.EventLog.TutoExplore(4);
    }

    public void OnTutorial5()
    {
        dcUtil.Log();
        // GameInfo.LogEventMMP("tuto_005");
        MainController.Instance.SetLockSwipeNext(true);
        MainController.Instance.SetLockSwipePrev(false);
        ShortsUIManager.Instance.HideHowToPopup();
        lastTimeline.btnLock.gameObject.SetActive(false);

        // MainController.Instance.currentPanel.gameBase.uiGameStart.gameObject.SetActive(false);
        // MainController.Instance.nextPanel.gameBase.uiGameStart.gameObject.SetActive(false);
    }

    public void EndTutorial()
    {
        dcUtil.Log();
        GameInfo.LogEventMMP("tuto_005");
        gameObject.SetActive(false);
        MainController.Instance.SetLockSwipePrev(false);
        MainController.Instance.SetLockSwipeNext(false);
        MainController.Instance.RemoveEventOnCompleteSwipe(OnCompleteSwipe);
        if (lastTimeline != null)
        {
            lastTimeline.btnLock.GetComponent<UIHoldButton>().enabled = true;
            lastTimeline.btnLock.GetComponent<Button>().enabled = true;
            lastTimeline.btnLock.transform.SetParent(lastTimeline.transform);
            lastTimeline.btnLock.gameObject.SetActive(true);
            tutoArrow_Img.transform.SetParent(transform);
            tutoArrow_Img.gameObject.SetActive(false);
        }

        MainController.Instance.currentPanel.gameBase.uiGameStart.TutoGameStart();
        StopConfirmButtonAnimation();
        StopArrowAnimation();
        onTutorialComplete?.Invoke();
    }


    //== 확인버튼 트윈 애니메이션==
    private void StartConfirmButtonAnimation()
    {
        if (tutoEndConfirm_Btn == null) return;

        StopConfirmButtonAnimation();

        tutoEndConfirm_Btn.localScale = Vector3.one;

        confirmBtnSequence = DOTween.Sequence().SetUpdate(true);
        confirmBtnSequence.Append(tutoEndConfirm_Btn.DOScale(1.1f, 0.6f).SetEase(Ease.InOutSine));
        confirmBtnSequence.Append(tutoEndConfirm_Btn.DOScale(1f, 0.6f).SetEase(Ease.InOutSine));
        confirmBtnSequence.SetLoops(-1);
    }

    private void StopConfirmButtonAnimation()
    {
        if (confirmBtnSequence != null)
        {
            confirmBtnSequence.Kill();
            confirmBtnSequence = null;
        }

        if (tutoEndConfirm_Btn != null)
        {
            tutoEndConfirm_Btn.DOKill();
            tutoEndConfirm_Btn.localScale = Vector3.one;
        }
    }

    //== 화살표 애니메이션 == 
    private void StartArrowAnimation()
    {
        if (tutoArrow_Img == null) return;

        StopArrowAnimation();

        RectTransform arrowRect = tutoArrow_Img.GetComponent<RectTransform>();
        Vector2 startPos = new Vector2(-230f, 0f);
        arrowRect.anchoredPosition = startPos;
        tutoArrow_Img.gameObject.SetActive(true);

        arrowSequence = DOTween.Sequence().SetUpdate(true);
        arrowSequence.Append(arrowRect.DOAnchorPosX(-200f, 0.5f).SetEase(Ease.InOutSine));
        arrowSequence.SetLoops(-1, LoopType.Yoyo); 
    }

    private void StopArrowAnimation()
    {
        if (arrowSequence != null)
        {
            arrowSequence.Kill();
            arrowSequence = null;
        }

        if (tutoArrow_Img != null)
        {
            tutoArrow_Img.DOKill();
            RectTransform arrowRect = tutoArrow_Img.GetComponent<RectTransform>();
            if (arrowRect != null)
            {
                arrowRect.anchoredPosition = new Vector2(-230f, 0f);
            }
            tutoArrow_Img.gameObject.SetActive(false);
        }
    }
}