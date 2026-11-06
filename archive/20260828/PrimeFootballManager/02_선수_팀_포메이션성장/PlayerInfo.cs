//===============================================================================================
//===============================================================================================

using BigFrames;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public enum SkinType
{
    Asian = 1,
    Black = 2,
    White = 3,
    Latin = 4,
}

[Serializable]
public class Skin
{ 
    public List<GameObject> list = new List<GameObject>();

    public void SetActive(bool isActive)
    {
        for(int i=0; i<list.Count; i++)
        {
            list[i].SetActive(isActive);
        }
    }

    public void SetMaterial(Material material, int materialIndex = 0)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].GetComponent<Renderer>() != null)
            {
                if(materialIndex == 0)
                {
                    list[i].GetComponent<Renderer>().material = material;
                }
                else
                {
                    list[i].GetComponent<Renderer>().SetMaterial(materialIndex, material);
                }
                continue;
            }
            else if (list[i].GetComponent<SkinnedMeshRenderer>() != null)
            {
                if(materialIndex == 0)
                {
                    list[i].GetComponent<SkinnedMeshRenderer>().material = material;
                }
                else
                {
                    list[i].GetComponent<SkinnedMeshRenderer>().SetMaterial(materialIndex, material);
                }
                continue;
            }
            else
                Debug.Log("No Renderer");
        }
    }
}


public class PlayerInfo : MonoBehaviour
{
    public static PlayerInfo InitHeight(int height)
    {
        return Instantiate(GameInfo.Property.playerBases[height - 1]);
    }

    const string TAG = nameof(PlayerInfo);

    [Header("New")]
    public SkinnedMeshRenderer NormalHands;
    public SkinnedMeshRenderer Arms;
    public SkinnedMeshRenderer Ears;
    public SkinnedMeshRenderer[] AsianHeads;
    public SkinnedMeshRenderer[] BlackHeads;
    public SkinnedMeshRenderer[] WhiteHeads;
    public SkinnedMeshRenderer[] LatinHeads;
    public SkinnedMeshRenderer[] Uniforms;
    public SkinnedMeshRenderer Legs;
    public SkinnedMeshRenderer Shoes;

    public SkinnedMeshRenderer GK_Arms;
    public GameObject GK_Hands;

    public GameObject[] Hairs;
    public GameObject[] Beards;

    public SkinnedMeshRenderer LogoRenderer;

    [Header("Old")]
    public List<Skin> AsianSkins = new List<Skin>();
    public List<Skin> BlackSkins = new List<Skin>();
    public List<Skin> WhiteSkins = new List<Skin>();
    public List<Skin> LatinSkins = new List<Skin>();

    public Skin HeadSkin;
    public Skin LegSkin;
    public Skin HandSkin;
    public Skin NeckSkin;
    public Skin ArmSkin;
    public Skin GKSkin;

    //public List<GameObject> Hairs = new List<GameObject>();
    //public List<GameObject> Beards = new List<GameObject>();
    //public List<GameObject> Glasses = new List<GameObject>();

    public TextMeshPro BackNumberText;


    private SkinnedMeshRenderer faceRenderer;
    private Material faceMaterial;
    private MeshRenderer hairRenderer;
    private MeshRenderer beardRenderer;

    public bool isGK;

    ///////////////////////////////////////////////////////////////////////////////////////
    //
    //                    UNITY LIFECYCLE
    //
    ///////////////////////////////////////////////////////////////////////////////////////


    ///////////////////////////////////////////////////////////////////////////////////////
    //
    //                    ACTIVE METHODS
    //
    ///////////////////////////////////////////////////////////////////////////////////////

    public void SetSkin(PlayerStatData stat)
    {
        int raceId = stat.TYPE_RACE;
        int skinId = stat.TYPE_SKIN;
        int faceId = stat.TYPE_FACE;
        int hairId = stat.TYPE_HAIR;
        int beardId = stat.TYPE_BEARD;
        int glassId = stat.TYPE_GLASS;
        int shoesId = stat.TYPE_SHOES;
        int socksId = stat.TYPE_SOCKS;


        foreach (var head in AsianHeads)
        {
            head.gameObject.SetActive(false);
        }
        foreach (var head in BlackHeads)
        {
            head.gameObject.SetActive(false);
        }
        foreach (var head in WhiteHeads)
        {
            head.gameObject.SetActive(false);
        }
        foreach (var head in LatinHeads)
        {
            head.gameObject.SetActive(false);
        }

        switch (raceId)
        {
            case 1:
                faceRenderer = BlackHeads[skinId-1];
                switch (skinId)
                {
                    case 1: faceRenderer.material = GameInfo.Property.faceBlackMats1[faceId - 1]; break;
                    case 2: faceRenderer.material = GameInfo.Property.faceBlackMats2[faceId - 1]; break;
                    case 3: faceRenderer.material = GameInfo.Property.faceBalckMats3[faceId - 1]; break;
                }
                break;
            case 2:
                faceRenderer = WhiteHeads[skinId-1];
                switch (skinId)
                {
                    case 1: faceRenderer.material = GameInfo.Property.faceWhiteMats1[faceId - 1]; break;
                    case 2: faceRenderer.material = GameInfo.Property.faceWhiteMats2[faceId - 1]; break;
                    case 3: faceRenderer.material = GameInfo.Property.faceWhiteMats3[faceId - 1]; break;
                    case 4: faceRenderer.material = GameInfo.Property.faceWhiteMats4[faceId - 1]; break;

                }
                break;
            case 3:
                faceRenderer = AsianHeads[skinId-1];
                switch (skinId)
                {
                    case 1: faceRenderer.material = GameInfo.Property.faceAsianMats1[faceId - 1]; break;
                    case 2: faceRenderer.material = GameInfo.Property.faceAsianMats2[faceId - 1]; break;
                }

                break;
            case 4:
                faceRenderer = LatinHeads[skinId-1];
                switch (skinId)
                {
                    case 1: faceRenderer.material = GameInfo.Property.faceLatinMats1[faceId - 1]; break;
                    case 2: faceRenderer.material = GameInfo.Property.faceLatinMats2[faceId - 1]; break;
                }

                break;
            default:
                break;
        }

        faceMaterial = faceRenderer.material;
        faceRenderer.gameObject.SetActive(true);

        Hairs.SetActiveTargets(false);
        Beards.SetActiveTargets(false);

        if (hairId != 0 )
        {
            Hairs.SetActiveTargetOnly(hairId - 1);
            hairRenderer = Hairs[hairId - 1].GetComponent<MeshRenderer>();
            hairRenderer.material = faceMaterial;
        }

        if(beardId != 0)
        {
            Beards.SetActiveTargetOnly(beardId - 1);
            beardRenderer = Beards[beardId - 1].GetComponent<MeshRenderer>();
            beardRenderer.material = faceMaterial;
        }

        Arms.gameObject.SetActive(!isGK);
        NormalHands.gameObject.SetActive(!isGK);

        Uniforms[1].gameObject.SetActive(!isGK);

        GK_Arms.gameObject.SetActive(isGK);
        GK_Hands.SetActive(isGK);

        NormalHands.material = faceMaterial;
        Arms.material = faceMaterial;

        for(int i=0; i<Legs.materials.Length; i++)
        {
            Legs.SetMaterial(i, faceMaterial);
        }
        Ears.material = faceMaterial;

        BackNumberText.text = stat.BACK_NUM.ToString();

        SetSocks(socksId);
        SetShoes(shoesId);
    }

    public void SetUniforms(bool isAway = false, bool useThirdKit = false, bool isUserTeam = true)
    {
        int teamID = isUserTeam ? TeamManager.Instance.HomeTeamData.ID : TeamManager.Instance.AwayTeamData.ID;
        for (int i=0; i<Uniforms.Length; i++)
        {
            if(isGK)
            {
                Material mat = isAway ? GameInfo.Property.TestAwayGKUniformMat : GameInfo.Property.TestHomeGKUniformMat;
                GK_Arms.material = mat;
                Uniforms[0].material = mat;
            }
            else
            {
                int index = ((teamID - 1) * 3);
                if (isAway && useThirdKit)
                    index += 2;
                else if (isAway)
                    index++;

                Uniforms[i].material = GameInfo.Property.teamUniforms[index];
            }   
        }
    }


    public void SetUniforms(int emblemID)
    {
        int teamID = emblemID;
        for (int i = 0; i < Uniforms.Length; i++)
        {
            if (isGK)
            {
                Material mat = GameInfo.Property.TestHomeGKUniformMat;
                GK_Arms.material = mat;
                Uniforms[0].material = mat;
            }
            else
            {
                int index = (teamID * 3);
                Uniforms[i].material = GameInfo.Property.teamUniforms[index];
            }
        }
    }


    public void SetUniforms(int emblemID, bool isAway = false, bool useThirdKit = false)
    {
        for (int i = 0; i < Uniforms.Length; i++)
        {
            if (isGK)
            {
                Material mat = isAway ? GameInfo.Property.TestAwayGKUniformMat : GameInfo.Property.TestHomeGKUniformMat;
                GK_Arms.material = mat;
                Uniforms[0].material = mat;
            }
            else
            {
                int index = (emblemID * 3); 
                if (isAway && useThirdKit)
                    index += 2;
                else if (isAway)
                    index++;

                Uniforms[i].material = GameInfo.Property.teamUniforms[index];
            }
        }
    }

    public void SetSocks(int socksId)
    {
        for(int i=0; i<socksId; i++)
        {
            Legs.SetMaterial(3-i, GameInfo.Property.SocksMaterial);
        }
    }

    public void SetShoes(int shoesId)
    {
        Shoes.SetMaterial(0, GameInfo.Property.shoesMats[shoesId - 1]);
    }

    public void SetEtcs(int hairIndex, int GlassIndex, int BeardIndex)
    {
        //if (hairIndex == 0)
        //    Hairs.SetActiveTargets(false);
        //if(GlassIndex == 0)
        //    Glasses.SetActiveTargets(false);
        //if (BeardIndex == 0)
        //    Beards.SetActiveTargets(false);

        //Hairs.SetActiveTargetOnly(hairIndex-1);
        //Glasses.SetActiveTargetOnly(GlassIndex-1);
        //Beards.SetActiveTargetOnly(BeardIndex-1);
    }

    public void SetBackNumber(int backNumber)
    {
        BackNumberText.text = backNumber.ToString();
    }

    public void SetLogo(int logoIndex)
    {
        LogoRenderer.material = GameInfo.Property.teamLogoMaterials[logoIndex];
    }



    ///////////////////////////////////////////////////////////////////////////////////////
    //
    //                    HELPER
    //
    ///////////////////////////////////////////////////////////////////////////////////////

}

