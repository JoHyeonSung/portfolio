# SandBlast | 상태에 따른 격자 갱신

[포트폴리오 홈](../../README.md) · [상세 Notion](https://cedar-musician-64a.notion.site/SandBlast-40f5fa64cefe8193ba57d6d58b921895) · [포트폴리오 PDF](../../documents/portfolio.pdf)

정착한 뒤에는 계산을 멈추다

**담당** · 파이널플로 클라이언트 개발 리드

**기술** · Unity · C# · 격자 시뮬레이션 · BFS · Texture2D

## 프로젝트와 담당

NoWait 안의 모래 퍼즐입니다. 놓은 블록이 모래 셀로 쌓이며 같은 색이 좌우로 연결되면 제거됩니다.

**직접 담당** · 격자 이동·정착 제어, 연결 판정과 제거, 픽셀 표현

## 문제와 요구사항

모래의 낙하·대각 이동과 같은 색 연결 판정을 계속 수행하면 이미 정착한 상태에도 계산이 반복됩니다. 셀 상태, 판정과 화면 갱신의 실행 조건을 함께 관리해야 했습니다.

## 핵심 구현

일정 간격으로 격자 물리를 갱신하며 이동이 없는 프레임을 추적했습니다. 정착하면 물리 갱신을 멈추고 배치·제거 시 다시 활성화했습니다. 같은 색 셀은 재사용 큐와 방문 집합을 이용한 8방향 BFS로 탐색해 좌우 연결 여부를 확인합니다.

## 기술적 판단과 선택 이유

갱신 함수를 빠르게 만드는 것에 더해 실행이 필요한 상태 자체를 구분했습니다. 셀 표현은 격자와 같은 크기의 픽셀 버퍼로 관리하고, 변경 플래그가 있을 때 SetPixels·Apply를 호출합니다.

## 실행 흐름

블록 배치·제거 → 물리 활성화·셀 이동 → 정착 감지·연결 판정 → 변경 텍스처 반영 → 정착 후 중단 → 변화 시 재활성

## 구현 결과

상태 변화에 따라 물리·판정·텍스처 갱신을 연결했습니다. 방향 배열과 탐색 컬렉션을 재사용해 반복 탐색의 임시 자료 생성을 줄이는 구조를 구성했습니다.

### 표현 단위

1셀을 1픽셀로 표현하고 Point 필터로 확대합니다. 셀의 색상 변경은 CPU 픽셀 배열에 반영하며, 텍스처 갱신 시 전체 버퍼를 적용합니다.

## 핵심 코드

`UpdatePhysics` 내부에서 셀 이동 여부를 처리하는 분기입니다.

원본 발췌 · `GridManager_Optimized.cs` 725–751행

```csharp
// 움직임 추적 및 물리 비활성화 처리
if (moved)
{
    noMovementFrames = 0;
}
else
{
    noMovementFrames++;

    // 첫 번째 움직임이 없을 때만 라인 체크 (과도한 BFS 방지)
    if (noMovementFrames == 1)
    {
        CheckAndClearLines();
    }

    // 연속으로 움직임이 없으면 물리 비활성화
    if (noMovementFrames >= MAX_NO_MOVEMENT_FRAMES)
    {
        isPhysicsActive = false;

        // 물리 처리 완료 후 게임 오버 체크
        if (gameManager != null)
        {
            gameManager.CheckGameOverAfterPhysics();
        }
    }
}
```

`Update` 내부에서는 변경 플래그가 있을 때만 텍스처를 반영합니다.

원본 발췌 · `GridManager_Optimized.cs` 189–194행

```csharp
// 텍스처 업데이트
if (needsTextureUpdate)
{
    UpdateTexture();
    needsTextureUpdate = false;
}
```

## 실행 화면

블록을 놓아 모래가 쌓인 장면과 연결 제거·점수 효과가 나타나는 장면입니다. 사용자가 직접 캡처한 서로 다른 플레이 시점의 화면으로, 셀의 누적 형태와 제거 효과를 보여줍니다.

### 블록 배치 후 모래가 쌓인 상태

![블록 배치 후 모래가 쌓인 상태](../../assets/sand-placed-screen.png)

### 연결 제거와 점수 효과

![연결 제거와 점수 효과](../../assets/sand-clearing-screen.png)

## 코드 파일과 읽는 순서

1. [C9_GridManager_Optimized.cs](C9_GridManager_Optimized.cs) — 갱신 조건 → 셀 이동 → 정착 감지 → 연결 탐색·텍스처 반영

원본의 핵심 구간을 발췌한 `.cs` 읽기 자료입니다. 각 파일에 원본 경로·행 범위와 생략 구간을 표시했습니다. Unity 전체 프로젝트와 의존성은 포함되어 있지 않습니다.
