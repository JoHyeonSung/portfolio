// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/Junglebeat/JB_Blue/Script/Coloring/ColoringScript.cs
// 읽는 순서: 화면 캡처 → 보정 요청 → 모델 텍스처 반영
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 44-77행
    IEnumerator ImageProcessing(System.Action<Texture2D> CallBack)
    {
        imageTarget.arContent.SetActive(false);
        canvas.SetActive(false);
        imageTarget.arContent.SetActive(false);

        bool isActiveDebugCanvas = debugCanvas.activeSelf;
        if (isActiveDebugCanvas)
            debugCanvas.SetActive(false);
        yield return new WaitForEndOfFrame();

#if !UNITY_EDITOR
        capTexture.ReadPixels(new UnityEngine.Rect(0,0,Screen.width, Screen.height), 0, 0);
        capTexture.Apply();
#endif
        viewL.texture = capTexture;


        findTexture = imageTarget.coloringOpenCV.UpdateTexture(capTexture, referenceTexture); ;

        imageTarget.arContent.SetActive(true);
        /*
         * 2021-05-02
         * Debug용 코드*/
        canvas.SetActive(true);
        //viewL.texture = capTexture;
        viewR.texture = findTexture;
        target.material.mainTexture = findTexture;
        imageTarget.arContent.SetActive(true);
        if (isActiveDebugCanvas)
            debugCanvas.SetActive(true);
        if (CallBack != null)
            CallBack(findTexture);
    }
