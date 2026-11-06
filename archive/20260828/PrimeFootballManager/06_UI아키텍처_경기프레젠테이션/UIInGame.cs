using System.Collections;
using System.Collections.Generic;
using System.Xml.Linq;
using BigFrames;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIInGame : MonoBehaviour
{
    public InGameActionCard ActionCard;
    public GameObject SkipEntryObject;
    public GameObject StadiumBonusObj;
    public GameObject SkipBtnObj;
    public InGameSkipPage InGameSkipPage;
    public GameObject SimulationSkipButton;
    public GameObject BackGround;
    public GameObject buffInfoBtn;
    public GameObject objBuffList;

    [SerializeField] private Transform[] homeActionCardPivots;
    [SerializeField] private Transform[] awayActionCardPivots;

    [Header("=====> 경기장 <=====")]
    public TextMeshProUGUI stadiumBonusText;
    public TextMeshProUGUI simulationSkipText;

    [Header("TUTORIAL")]
    public GameObject objTutorialInGameDesc;

    private void Awake()
    {
        ActionCard.gameObject.SetActive(false);
        InGameSkipPage.gameObject.SetActive(false);
        SkipEntryObject.SetActive(false);
    }

    public void InitActionCard()
    {
        ActionCard.Init();
    }

    public void ShowActionCard()
    {
        ActionCard.gameObject.SetActive(true);
        ActionCard.OpenActionCard();
    }

    public void SetScore(int homeScore, int awayScore)
    {
        InGameSkipPage.UpdateScore(homeScore, awayScore);
    }

    public void ShowBuffListPage()
    {
        GameSoundController.Instance.PlayClickNormal();
        UIManager.Instance.subPageManager.OpenBuffListPage();
    }

    public void ShowSkipPage()
    {
        InGameSkipPage.gameObject.SetActive(true);
        InGameSkipPage.Initialize();
        InGameSkipPage.SetTeamUI();
        InGameSkipPage.ShowUI();
    }

    public void hideSkipPage()
    {
        InGameSkipPage.gameObject.SetActive(false);
    }

    public void ShowSimulationSkipButton()
    {
        SimulationSkipButton.SetActive(true);
        simulationSkipText.text = dcJsonTable.getLocalData("Common_Lang", "BACK");
    }

    public void HideSimulationSkipButton()
    {
        SimulationSkipButton.SetActive(false);
    }

    bool isSkiped = false;

    public void OnClickSimulationSkipButton()
    {
        if (!TurnManager.Instance.IsOnGame)
            return;
        HideSimulationSkipButton();
        if (!isSkiped)
            StartCoroutine(SkipBtnCoroutine());
    }

    public void ShowTutorialInGameDesc()
    {
        objTutorialInGameDesc.SetActive(true);
    }

    public void HideTutorialInGameDesc()
    {
        objTutorialInGameDesc.SetActive(false);
    }

    IEnumerator SkipBtnCoroutine()
    {
        isSkiped = true;

        UIManager.Instance.StopSimulateCoroutine();
        TurnManager.Instance.EndGame();

        UIManager.Instance.ShowAndHideTransition(false, true);

        yield return new WaitForSeconds(1f);

        UIManager.Instance.EndSimulate();
        isSkiped = false;
    }

    public void HideActionCard()
    {
        ActionCard.gameObject.SetActive(false);
    }

    public void SkipEntryUI()
    {
        GameSoundController.Instance.PlayClickNormal();
        SkipEntryObject.SetActive(false);
        UIManager.Instance.SetSkipEntry();
    }

    public void SetActionCard(InGameActionCardInstance[] instances)
    {
        for (int i = 0; i < instances.Length; i++)
        {
            Sequence seq = DOTween.Sequence();
            if (!instances[i].isSuccess)
            {
                instances[i].ShowEffect_FailedOff();
            }
            else
            {
                instances[i].ShowEffect_Off();
                LayoutRebuilder.ForceRebuildLayoutImmediate(homeActionCardPivots[i].parent as RectTransform);

                RectTransform target = homeActionCardPivots[homeActionCardTargetIndex] as RectTransform;
                target.localScale = Vector3.one;

                var rect = instances[i].transform as RectTransform;
                rect.localScale = Vector3.one;
                target.GetComponent<Image>().sprite = GameInfo.Property.spriteProperty.ActionCards_Small[instances[i].id - 1];
                target.gameObject.SetActive(true);

                seq.Append(rect.DOMove(target.position, 0.3f).SetEase(Ease.InOutQuad));
                seq.Join(rect.DOScale(0.1f, 0.3f).SetEase(Ease.InOutQuad));
                seq.AppendCallback(() =>
                {
                    rect.gameObject.SetActive(false);
                    target.GetComponent<Image>().color = new Color(1, 1, 1, 1);
                    GameSoundController.Instance.PlayInGameActionCard_Icon();
                });
                seq.Append(target.DOScale(1.1f, 0.2f).SetEase(Ease.InOutQuad).SetLoops(2, LoopType.Yoyo));
                seq.SetUpdate(true);
                seq.Play();

                homeActionCardTargetIndex++;
            }
        }
    }

    public void SetAwayActionCard(int[] ids)
    {
        int index = 0;
        for (index = 0; index < ids.Length; index++)
        {
            awayActionCardPivots[index].gameObject.SetActive(true);
            awayActionCardPivots[index].GetComponent<Image>().sprite = GameInfo.Property.spriteProperty.ActionCards_Small[ids[index] - 1];
            awayActionCardPivots[index].GetComponent<Image>().color = new Color(1, 1, 1, 1);
        }

        for (int i = index; i < awayActionCardPivots.Length; i++)
        {
            awayActionCardPivots[i].gameObject.SetActive(false);
        }
    }

    public void SetLuxuryActionCard(InGameActionCardLuxury selectedCard)
    {
        var rect = selectedCard.transform as RectTransform;
        rect.localScale = Vector3.one;
        RectTransform target = homeActionCardPivots[homeActionCardTargetIndex] as RectTransform;
        Sequence seq = DOTween.Sequence();
        rect.GetComponent<CanvasGroup>().alpha = 1;
        target.GetComponent<Image>().sprite = GameInfo.Property.spriteProperty.ActionCards_Small[selectedCard.GetID - 1];
        target.gameObject.SetActive(true);
        seq.Append(rect.DOMove(target.position, 0.3f).SetEase(Ease.InOutQuad));
        seq.Join(rect.DOScale(0.1f, 0.3f).SetEase(Ease.InOutQuad));
        seq.AppendCallback(() =>
        {
            Destroy(rect.gameObject);
            target.GetComponent<Image>().color = new Color(1, 1, 1, 1);
            GameSoundController.Instance.PlayInGameActionCard_Icon();
        });
        seq.Append(target.DOScale(1.1f, 0.2f).SetEase(Ease.InOutQuad).SetLoops(2, LoopType.Yoyo));
        seq.SetUpdate(true);
        seq.Play();
    }

    public void SetAwayLuxuryActionCard(int id)
    {
        RectTransform target = null;
        for (int i = 0; i < awayActionCardPivots.Length; i++)
        {
            if (!awayActionCardPivots[i].gameObject.activeSelf)
            {
                target = awayActionCardPivots[i] as RectTransform;
                break;
            }
        }
        if (target == null)
        {
            Debug.LogError("No empty pivot found");
            return;
        }
        target.GetComponent<Image>().sprite = GameInfo.Property.spriteProperty.ActionCards_Small[id - 1];
        target.GetComponent<Image>().color = new Color(1, 1, 1, 1);
        target.gameObject.SetActive(true);
    }

    public void ClearActionCard()
    {
        foreach (var pivot in homeActionCardPivots)
        {
            pivot.GetComponent<Image>().sprite = null;
            pivot.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        }
        foreach (var pivot in awayActionCardPivots)
        {
            pivot.GetComponent<Image>().sprite = null;
            pivot.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        }

        isShowHomeActionCardDescs = false;
        isShowAwayActionCardDescs = false;
        homeActionCardTargetIndex = 0;
        awayActionCardTargetIndex = 0;
        objHomeActionCardDescs.SetActive(false);
        objAwayActionCardDescs.SetActive(false);
    }

    public void OnClickTest()
    {
#if UNITY_EDITOR
        Debug.Log(ChainSimulator.Instance.branchCalculateDatas[TurnManager.Instance.CurrentIndex][TurnManager.Instance.BranchIndex].GetDebugString());
#endif
    }

    [Header("Action Card Description")]

    private bool isShowHomeActionCardDescs = false;
    private bool isShowAwayActionCardDescs = false;
    private int homeActionCardTargetIndex = 0;
    private int awayActionCardTargetIndex = 0;

    [SerializeField] private GameObject objHomeActionCardDescs;
    [SerializeField] private GameObject objAwayActionCardDescs;
    [SerializeField] private TMPGroup txtHomeActionCardDescs;
    [SerializeField] private TMPGroup txtAwayActionCardDescs;

    public void OnClickHomeActionCards()
    {
        if (isShowAwayActionCardDescs)
        {
            objAwayActionCardDescs.SetActive(false);
            isShowAwayActionCardDescs = false;
        }
        if (isShowHomeActionCardDescs)
        {
            objHomeActionCardDescs.SetActive(false);
            isShowHomeActionCardDescs = false;
            return;
        }

        if (TurnManager.Instance.IsOnCelebration)
            return;

        objHomeActionCardDescs.SetActive(true);
        isShowHomeActionCardDescs = true;

        var cards = TeamManager.Instance.HomeActionCards;
        string desc = "";
        foreach (var card in cards)
        {
            
            if (!card.isSuccess)
                continue;
            BF.Data.Strategy data = BF.Data.StrategyList.Get(card.CardId);

            var cardData = StrategyCardData.Get(card.CardId);
            List<int> currentLevelData = StrategyCardLevelData.GetUpgradeType(data.level, cardData.TYPE_UPGRADE);
            desc += "<b>" + dcJsonTable.getLocalData("Strategy_Lang", $"STRATEGY_NAME_{card.CardId}") + "</b>" + "\n";
            desc += cardData.GetDescription(card.CardId, currentLevelData, true);
            desc += "\n";
        }
        txtHomeActionCardDescs.text = desc;
        Debug.Log(desc);
    }

    public void OnClickAwayActionCards()
    {
        if (isShowHomeActionCardDescs)
        {
            objHomeActionCardDescs.SetActive(false);
            isShowHomeActionCardDescs = false;
        }
        if (isShowAwayActionCardDescs)
        {
            objAwayActionCardDescs.SetActive(false);
            isShowAwayActionCardDescs = false;
            return;
        }
        if (TurnManager.Instance.IsOnCelebration)
            return;

        objAwayActionCardDescs.SetActive(true);
        isShowAwayActionCardDescs = true;

        var cards = TeamManager.Instance.AwayActionCards;
        string desc = "";
        foreach (var card in cards)
        {
            if (!card.isSuccess)
                continue;
            BF.Data.Strategy data = BF.Data.StrategyList.Get(card.CardId);

            var cardData = StrategyCardData.Get(card.CardId);
            List<int> currentLevelData = StrategyCardLevelData.GetUpgradeType(data.level, cardData.TYPE_UPGRADE);
            desc += "<b>" + dcJsonTable.getLocalData("Strategy_Lang", $"STRATEGY_NAME_{card.CardId}") + "</b>" + "\n";
            desc += cardData.GetDescription(card.CardId, currentLevelData, false);
            desc += "\n";
        }
        txtAwayActionCardDescs.text = desc;
        Debug.Log(desc);
    }

    public void OnClickInGameView()
    {
        if (isShowAwayActionCardDescs)
        {
            objAwayActionCardDescs.SetActive(false);
            isShowAwayActionCardDescs = false;
        }
        if (isShowHomeActionCardDescs)
        {
            objHomeActionCardDescs.SetActive(false);
            isShowHomeActionCardDescs = false;
        }
    }
}
