using BF.Data;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UISkillPanel : MonoBehaviour
{

    // 한글만 감지하는 정규식
    Regex regexKorean = new Regex(@"[가-힣\s]+");

    // 영어만 감지하는 정규식
    Regex regexEnglish = new Regex(@"[a-zA-Z\s]+");

    [SerializeField]

    public RectTransform BuffUI;
    public TextMeshProUGUI BuffNameUI;
    public TextMeshProUGUI BuffDescriptionUI;
    public GameObject skillBuffPanel; // 우측 상단에 위치하는 스킬 버프 패널
    public TextMeshProUGUI skillBuffPanelText; // 스킬 버프 텍스트
    public UIBuffPrefab BuffPrefab;
    public Transform BuffContainer;
    public RectTransform PassiveText;

    [Space]
    public GameObject SkillChainUI;
    public GameObject HomeSkillChainBG;
    public GameObject AwaySkillChainBG;
    public TextMeshProUGUI SkillChainNameUI;
    public TextMeshProUGUI SkillChainPlayerNameUI;
    public TextMeshProUGUI SkillChainPercentageUI;
    public Image SkillPlayerUniform;
    public Image SkillPlayerThumbnail;

    [Header("AfterSkill")]
    public GameObject AfterSkillChainUI;
    public GameObject HomeAfterSkillChainBG;
    public GameObject AwayAfterSkillChainBG;
    public TextMeshProUGUI AfterSkillChainPercentageUI;
    public TextMeshProUGUI txtAfterSkillChainName;

    private float SkillChainPercentage = 70;

    public List<UIBuffPrefab> BuffPrefabList = new();

    public void Awake()
    {
        SkillChainUI.SetActive(false);
        AfterSkillChainUI.SetActive(false);
    }

    public void SetBuffUI(string buffName, string buffDescription)
    {
        BuffUI.gameObject.SetActive(true);
        BuffNameUI.text = buffName;
        BuffDescriptionUI.text = buffDescription;
    }

    private int stack = 0;

    public void ShowBuffUI()
    {
        for (int i = 0; i < BuffPrefabList.Count; i++)
        {
            Destroy(BuffPrefabList[i].gameObject);
        }

        BuffPrefabList.Clear();

        stack = 0;

        BuffContainer.gameObject.SetActive(true);
    }

    public void HideBuffUI()
    {
        BuffContainer.gameObject.SetActive(false);
        HidePassiveText();
    }

    //[ContextMenu("Test")]
    //public void Test()
    //{
    //    ActivateSkillBuffPanel(tempName, tempIndex, tempValue, null);
    //}
    public void ActivateSkillBuffPanel(PlayerStatData stat, int skillBuffIndex, int statBuff, int skillBuff2Index = 0)
    {
        var buffInstance = Instantiate(BuffPrefab, BuffContainer);
        buffInstance.gameObject.SetActive(true);
        buffInstance.CanvasGroup.alpha = 0;
        string localizeName = SkillNameLocalize(skillBuffIndex, skillBuff2Index);

        int stringDivideIndex = 0;

        if (regexKorean.IsMatch(stat.PlayerLocalizeName))
        {
            stringDivideIndex = 5;
        }
        else if (regexEnglish.IsMatch(stat.PlayerLocalizeName))
        {
            stringDivideIndex = 10;
        }
        else
        {
            stringDivideIndex = 10;
        }

        string tempName = stat.PlayerLocalizeName;

        if (stat.PlayerLocalizeName.Length > stringDivideIndex)
        {
            tempName = tempName.Substring(0, stringDivideIndex);
            tempName += "...";
        }
        buffInstance.PlayerName.text = tempName;

        buffInstance.BuffDescription.text = $"{localizeName} <color=#66FF99>+{statBuff}</color>";

        //buffInstance.BuffValue.text = $"+{statBuff}";

        buffInstance.rectTransform.anchoredPosition = new Vector2(-450, 0);

        int uniformType = TeamManager.Instance.isHomeStadium ? 0 : (TeamManager.Instance.useThirdKit ? 2 : 1);

        // buffInstance.PlayerThumbnail.sprite = GameInfo.Property.spriteProperty.PlayerSprites[stat.ID - 1];
        GameInfo.Property.spriteProperty.GetPlayerSpriteMiddle(buffInstance.PlayerThumbnail, stat.ID);
        buffInstance.PlayerUniform.sprite = 
        GameInfo.Property.spriteProperty.GetUniformSpriteByType(
            TeamManager.Instance.HomeTeamData.ID - 1,
            stat.POSITION == (int)PlayerPositionsInServer.GK,
            uniformType);
        //GameInfo.Property.spriteProperty.TeamUniforms[BF.Data.Account.emblem - 1];

        buffInstance.GlowObject.color = new Color(1, 1, 1, 0);

        //for (int i = 0; i < BuffPrefabList.Count; i++)
        //{
        //    BuffPrefabList[i].rectTransform.DOAnchorPosY((i * 150f) - 200f + 150f, 0.2f);
        //    if (i >= 2)
        //    {
        //        BuffPrefabList[i].CanvasGroup.DOFade(0, 0.3f);
        //    }
        //}
        ShowPassiveText();

        if (stack < 3)
        {
            buffInstance.rectTransform.DOAnchorPosX(0, 0.3f).OnComplete(() =>
            {
                buffInstance.rectTransform.DOAnchorPosY(360 - 160f * stack, 0.3f).OnComplete(() =>
                {
                    stack++;
                    buffInstance.GlowObject.gameObject.SetActive(true);
                    buffInstance.GlowObject.color = new Color(1, 1, 1, 0);
                    buffInstance.GlowObject.DOFade(1.0f, 0.2f).SetLoops(2, LoopType.Yoyo);
                });
            });

            buffInstance.CanvasGroup.DOFade(1.0f, 0.3f);
        }
        else
        {
            for (int i = 0; i < BuffPrefabList.Count; i++)
            {
                var prefab = BuffPrefabList[i];
                prefab.rectTransform.DOAnchorPosY(160f, 0.3f).SetRelative();
                if (i < BuffPrefabList.Count - 2)
                {
                    prefab.CanvasGroup.DOFade(0, 0.3f);
                }
            }
            Sequence sequence = DOTween.Sequence();
            sequence.AppendInterval(0.3f);
            sequence.Append(buffInstance.rectTransform.DOAnchorPosX(0, 0.3f));
            sequence.Join(buffInstance.CanvasGroup.DOFade(1.0f, 0.3f));
            sequence.Append(buffInstance.GlowObject.DOFade(1.0f, 0.2f).SetLoops(2, LoopType.Yoyo));
            //sequence.AppendCallback(() =>
            //{
            //    buffInstance.rectTransform.DOAnchorPosX(0, 0.3f).OnComplete(() =>
            //    {
            //        buffInstance.rectTransform.DOAnchorPosY(300 - 150f * stack, 0.3f).OnComplete(() =>
            //        {
            //            buffInstance.GlowObject.DOFade(1.0f, 0.2f).SetLoops(2, LoopType.Yoyo);
            //        });
            //    });
            //});

            stack++;
        }
        BuffPrefabList.Add(buffInstance);
    }

    public void ShowPassiveText()
    {
        return;
        // PassiveText.gameObject.SetActive(true);
        // var cg = PassiveText.GetComponent<CanvasGroup>();
        // cg.DOKill();
        // cg.alpha = 0;
        // cg.DOFade(1f, 0.5f);
        // PassiveText.anchoredPosition = new Vector2(-450, PassiveText.anchoredPosition.y);
        // PassiveText.DOAnchorPosX(0, 0.5f);
    }

    public void HidePassiveText()
    {
        return;
        // PassiveText.anchoredPosition = new Vector2(0, PassiveText.anchoredPosition.y);
        // var cg = PassiveText.GetComponent<CanvasGroup>();
        // cg.alpha = 1;
        // PassiveText.DOAnchorPosX(-450, 0.5f);
        // cg.DOFade(0f, 0.5f).OnComplete(() =>
        // {
        //     PassiveText.gameObject.SetActive(false);
        // });
    }

    // 스킬 발동 중 표시 패널 비활성화
    public void DeactivateSkillBuffPanel()
    {
        // 패널 애니메이션 (축소 효과)
        BuffContainer.gameObject.SetActive(false);
        foreach (var prefab in BuffPrefabList)
        {
            Destroy(prefab.gameObject);
        }

        BuffPrefabList.Clear();
    }

    public void SetSkillPercentage(float percentage)
    {
        SkillChainPercentage = percentage;
    }

    public void ShowSkillBranchUI(PlayerStatData stat, string skillName, bool isAway = false)
    {
        float startValue = -SkillChainPercentage + 10;
        HomeSkillChainBG.SetActive(!isAway);
        AwaySkillChainBG.SetActive(isAway);

        SkillChainUI.gameObject.SetActive(true);

        BF.Data.Player player = !isAway ? PlayerList.Get(stat.ID) : GameInfo.Instance.OppInfo.Get(stat.ID);

        int rankupIndex = player.levelTable.RankUpIndex(player.stat.GRADE);

        SkillChainNameUI.text = stat.PlayerSkillLocalizeNameByGrade(rankupIndex);
        SkillChainPlayerNameUI.text = stat.PlayerLocalizeName;

        int TeamId = !isAway ? TeamManager.Instance.HomeTeamData.ID - 1 : TeamManager.Instance.AwayTeamData.ID - 1;

        int uniformType = !isAway == TeamManager.Instance.isHomeStadium ? 0 : (TeamManager.Instance.useThirdKit ? 2 : 1);

        //InPlayerThumb.sprite = GameInfo.Property.spriteProperty.PlayerSprites[InPlayerId - 1];
        ////InPlayerUniform.sprite = GameInfo.Property.spriteProperty.TeamUniforms[TeamId];
        //InPlayerUniform.sprite = GameInfo.Property.spriteProperty.GetUniformSpriteByType(TeamId, false, uniformType);


        SkillPlayerUniform.sprite = GameInfo.Property.spriteProperty.GetUniformSpriteByType(TeamId, false, uniformType);
        //GameInfo.Property.spriteProperty.GetUniformSprite(BF.Data.Account.emblem - 1, false, BF.Data.League.oppInfo.emblem - 1, isAway,
        //TeamManager.Instance.HomeTeamData.HOME_COLOR == TeamManager.Instance.AwayTeamData.AWAY_COLOR);
        //if(isAway)
        //{
        //    SkillPlayerUniform.sprite = GameInfo.Property.spriteProperty.TeamUniforms[BF.Data.League.oppInfo.emblem - 1];
        //}
        //else
        //{
        //    SkillPlayerUniform.sprite = GameInfo.Property.spriteProperty.TeamUniforms[BF.Data.Account.emblem - 1];
        //}
        // SkillPlayerThumbnail.sprite = GameInfo.Property.spriteProperty.PlayerSprites[stat.ID - 1];
        GameInfo.Property.spriteProperty.GetPlayerSpriteMiddle(SkillPlayerThumbnail, stat.ID);

        DOTween.To(() => startValue, x => startValue = x, SkillChainPercentage, 1f)
            .OnUpdate(() =>
            {
                SkillChainPercentageUI.text = $"{startValue.ToString("0.##")}%";;
            });
    }

    public void InitSkillBranchUI()
    {
        SkillChainUI.GetComponent<Animator>().ResetTrigger("Hide");
        SkillChainUI.gameObject.SetActive(false);

        var cg = AfterSkillChainUI.GetComponent<CanvasGroup>();
        cg.alpha = 0;
        AfterSkillChainUI.SetActive(false);
    }

    public void HideSkillBranchUI()
    {
        SkillChainUI.GetComponent<Animator>().SetTrigger("Hide");
        Player.DelayCallback(0.5f, () =>
        {
            SkillChainUI.gameObject.SetActive(false);
        });
    }

    public void ShowAfterSkillBranchUI(string branchName, bool isAway = false)
    {
        float startValue = 0;

        HomeAfterSkillChainBG.SetActive(!isAway);
        AwayAfterSkillChainBG.SetActive(isAway);

        AfterSkillChainUI.SetActive(true);
        txtAfterSkillChainName.text = branchName;
        var cg = AfterSkillChainUI.GetComponent<CanvasGroup>();
        cg.alpha = 0;
        cg.DOFade(1f, 0.5f);

        DOTween.To(() => startValue, x => startValue = x, SkillChainPercentage, 0.5f)
            .OnUpdate(() =>
            {
                AfterSkillChainPercentageUI.text = $"{startValue.ToString("0.##")}%";
            });
    }

    public void HideAfterSkillBranchUI()
    {
        var cg = AfterSkillChainUI.GetComponent<CanvasGroup>();
        cg.alpha = 1;
        cg.DOFade(0f, 0.5f).OnComplete(() =>
        {
            AfterSkillChainUI.SetActive(false);
        });
    }

    public static string SkillNameLocalize(int skillIndex, int skillIndex2 = 0)
    {
        if (skillIndex2 == 0)
        {
            return dcJsonTable.getLocalData("Team_Lang", $"STAT_{skillIndex.ToString("000")}");
        }
        else
        {
            return dcJsonTable.getLocalData("Team_Lang", $"STAT_{skillIndex.ToString("000")}") + ", "
            + dcJsonTable.getLocalData("Team_Lang", $"STAT_{skillIndex2.ToString("000")}");
        }
    }
}
