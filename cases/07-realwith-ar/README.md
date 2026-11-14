# RealWith | 컬러링 인식과 AR 콘텐츠

[포트폴리오 홈](../../README.md) · [포트폴리오 PDF](../../documents/portfolio.pdf)

종이의 색칠 결과를 공간상의 콘텐츠에 반영

**담당 범위** · 리얼위드 클라이언트 개발 · PINOPLAY와 AR 콘텐츠

**기술** · Unity · AR Foundation · OpenCV for Unity · SIFT · RANSAC · Texture2D

## 문제와 요구사항

사용자가 색칠한 종이를 카메라로 인식한 뒤, 기울어져 촬영된 이미지에서 그림 영역을 추출하고 해당 결과를 AR 모델과 교재별 놀이에 반영해야 했습니다.

## 핵심 구현

AR Foundation의 이미지 추적으로 기준 이미지의 공간상 위치·회전을 얻었습니다. 촬영 화면과 기준 이미지의 특징점을 매칭하고 RANSAC으로 호모그래피를 구해 원근을 보정했습니다. 추출한 텍스처를 모델에 적용하고 인식 상태·카운트다운·게임 진입과 이미지 저장을 연결했습니다.

## 기술적 판단

공간 추적과 그림 추출을 역할별로 나눴습니다. 마커의 위치·회전은 AR Foundation이, 촬영된 색칠 영역의 정합과 보정은 OpenCV가 담당합니다. 두 결과를 같은 콘텐츠 흐름으로 결합해 사용자 입력이 모델의 표현으로 이어지게 했습니다.

## 실행 흐름

1. 마커 위치·회전 추적
2. 화면 캡처
3. 특징점·정합 계산
4. 원근 보정·텍스처
5. 모델 반영·놀이 진입

## 구현 결과

이미지 추적에서 캡처·보정·모델 반영·게임 진입까지 연결했습니다. 인식한 결과는 PNG로 저장해 이후 콘텐츠에서 사용할 수 있도록 구성했습니다.

### 이미지와 공간 좌표의 연결

추적된 이미지의 Transform을 콘텐츠의 공간상 위치·회전에 반영합니다. OpenCV의 평면 투영 변환은 카메라에 비스듬히 보이는 그림을 기준 이미지 영역으로 보정하는 데 사용했습니다. 촬영 시점에 추출한 색칠 결과를 3D 모델의 텍스처로 전달합니다.

### 다른 영상·이미지 콘텐츠로의 적용

같은 프로젝트의 영상 콘텐츠에서는 재생 시간과 XML 자막, 교재 진행 상태를 연결했습니다. 카메라 콘텐츠에서는 촬영 이미지에서 얼굴과 랜드마크를 검출하고 마스크 합성·이미지 저장을 처리했습니다. SDK의 결과를 사용자에게 보이는 콘텐츠 흐름에 연결한 경험입니다.

## 핵심 코드

`ColoringScript.cs`의 원본 44-61행 발췌입니다. 전체 문맥은 아래 선정 코드에서 확인할 수 있습니다.

```csharp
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
```

## 선정 코드와 읽는 순서

1. [F1_ImageTarget.cs](F1_ImageTarget.cs) — 마커 이벤트 → 위치·회전 기준 → 추적 상태에 따른 표시
2. [F2_ColoringScript.cs](F2_ColoringScript.cs) — 화면 캡처 → 보정 요청 → 모델 텍스처 반영
3. [F3_ColoringOpenCV.cs](F3_ColoringOpenCV.cs) — 특징점 매칭 → RANSAC 호모그래피 → 원근 보정
4. [F4_AR.cs](F4_AR.cs) — 인식 결과 → 게임 진입·이미지 저장

원본의 핵심 구간을 발췌한 `.cs` 읽기 자료입니다. 각 파일에 출처와 행 범위, 생략 구간을 표시했습니다.
