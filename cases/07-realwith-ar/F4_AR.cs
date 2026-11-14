// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/Junglebeat/JB_Blue/Script/GameScene/AR.cs
// 읽는 순서: 인식 결과 → 게임 진입·이미지 저장
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 1059-1117행
    private void SettingARBook(Texture2D tex)
    {
        if (tex == null && !isSkipTexTest)
        {
            StopSFXSound();

            countImageNum = 1;
            if (spCountImgage.enabled) spCountImgage.enabled = false;

            CancelInvoke("ARStartGame");
            showPopup.Show("이미지를 불러오는데 실패하였습니다.\n다시 시도해주세요.");
            return;
        }
        gameObject.SetActive(true);
        GameManager.Instance.arSaveTextrue[ibookCount] = tex;


        isView = true;
        PlayBGM("AR_" + ((int)(GameManager.Instance.currentApp) + 1) + "_BG");

        //AR인식후 게임시작시 textrue 저장\
        ani[ibookCount].gameObject.SetActive(true);
        //gameObject.SetActive(false);

        //해당 이미지 저장된 사실 로컬에 저장
        JunglebeatManager.SetString("SaveARGame" + (ibookCount + 1), "SaveTexture");
        SaveTexture(tex, "SaveARGame" + (ibookCount + 1));

        if (ibookCount.Equals(0))
        {
            Book1Game();
        }
        else if (ibookCount.Equals(1))
        {
            Book3Game();
        }
        else if (ibookCount.Equals(2))
        {
            Book5Game();
        }
        else if (ibookCount.Equals(3))
        {
            Book8Game();
        }

        uiCam.SetActive(false);
        goARCam.SetActive(false);

        goBook[ibookCount].SetActive(true);
        goRegion_Capture[ibookCount].SetActive(false);
        if (ibookCount == 3)
            goRegion_Capture[ibookCount + 1].SetActive(false);
        //Image_track[ibookCount].gameObject.SetActive(false);

        countImageNum = 1;
        if (spCountImgage.enabled) spCountImgage.enabled = false;

        CancelInvoke("ARStartGame");
    }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 1791-1804행
    private void SaveTexture(Texture2D texture, string name)
    {
        byte[] bytes = texture.EncodeToPNG();
        var dirPath = Application.persistentDataPath + "/ARTexture/";
        if (!System.IO.Directory.Exists(dirPath))
        {
            System.IO.Directory.CreateDirectory(dirPath);
        }
        System.IO.File.WriteAllBytes(dirPath + "/" + name + ".png", bytes);
        Debug.Log(bytes.Length / 1024 + "Kb was saved as: " + dirPath);
#if UNITY_EDITOR
        UnityEditor.AssetDatabase.Refresh();
#endif
    }
