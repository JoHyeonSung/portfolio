# JigSolitaire | 그룹 이동과 보드 상태

[포트폴리오 홈](../../README.md) · [상세 Notion](https://cedar-musician-64a.notion.site/JigSolitaire-40f5fa64cefe81aaa7cceab4a9e7fd29) · [포트폴리오 PDF](../../documents/portfolio.pdf)

여러 조각의 이동을 하나의 규칙으로 처리하다

**담당** · 파이널플로 클라이언트 개발 리드

**기술** · Unity · C# · 비동기 연출 · 보드 상태 관리

## 프로젝트와 담당

NoWait 안에서 이미지 조각을 맞추는 퍼즐입니다. 연결된 조각은 하나의 그룹으로 이동합니다.

**직접 담당** · 연결 그룹 구성, 드래그·배치 검증, 점유 타일 재배치와 입력 제어

## 문제와 요구사항

연결된 조각을 함께 옮기면 기준 타일만 보드 안에 있어도 다른 조각이 바깥으로 나갈 수 있습니다. 목적지의 기존 타일까지 재배치하고, 연출이 끝난 뒤 그룹과 클리어를 판정해야 했습니다.

## 핵심 구현

기준 타일의 원래 위치와 목적지로 행·열 오프셋을 구해 그룹 전체에 적용했습니다. 모든 목적지를 먼저 검사하고 유효하지 않으면 보드를 변경하기 전에 원위치로 복귀합니다. 목적지의 그룹 외 타일을 수집한 뒤 관련 슬롯을 정리하고 그룹을 배치합니다.

## 기술적 판단과 선택 이유

그룹 일부를 먼저 옮긴 뒤 나머지의 가능 여부를 검사하면 상태가 중간에 깨질 수 있습니다. 배치 검증을 먼저 끝내고, 내부 슬롯 변경과 화면 연출의 완료 시점을 나눴습니다. 밀려난 타일은 이동 반대 방향의 빈 슬롯을 우선 찾고, 없으면 맨해튼 거리로 가까운 빈 슬롯을 선택합니다.

## 실행 흐름

그룹 목적지 계산 → 전체 경계 검사 → 점유 타일 수집·슬롯 갱신 → 재배치 연출 완료 대기 → 그룹 병합·클리어 판정

## 구현 결과

그룹의 상대 배치 유지, 무효 배치 복귀, 기존 타일 재배치와 후속 판정을 한 흐름으로 연결했습니다. 이동 중 입력을 제한하고 Task.WhenAll 이후 후속 규칙을 처리합니다.



## 핵심 코드

원본 발췌 · `JigSolitaireManager.cs` 864–889행

```csharp
for (int i = 0; i < draggingGroupTiles.Count; i++)
{
    int originalGridIdx = localOriginalIndices[i];
    int originalRow = originalGridIdx / gridSize;
    int originalCol = originalGridIdx % gridSize;

    int newRow = originalRow + rowOffset;
    int newCol = originalCol + colOffset;

    // 범위 체크
    if (newRow < 0 || newRow >= gridSize || newCol < 0 || newCol >= gridSize)
    {
        validPlacement = false;
        break;
    }

    int newGridIdx = newRow * gridSize + newCol;
    newSlots.Add(newGridIdx);
}

if (!validPlacement)
{
    dcUtil.Log("유효하지 않은 배치, 원래 위치로 복귀");
    RestoreOriginalPositions(draggingGroupTiles, localOriginalIndices);
    return;
}
```

`MoveGroupToSlot` 내부의 경계 검사 구간입니다. 전체 목적지 검사 이후에 슬롯을 변경합니다. 다음 호출부는 이동 연출 완료 이후에 판정하는 순서를 보여줍니다.

원본 발췌 · `JigSolitaireManager.cs` 793–802행

```csharp
// 드래그 그룹을 타겟 슬롯으로 이동 (애니메이션 완료 대기)
await MoveGroupToSlot(localGroup, localAnchorTile, localOriginalIndices, targetSlot);

// 그룹 재감지 (MoveGroupToSlot 완료 후 실행)
DetectAndMergeGroups();

// 클리어 체크
CheckGameClear();

DebugPrintState("드롭 후");
```

## 실행 화면

2×2 스테이지의 연결 그룹에 대해 무효·유효 이동을 점검했습니다. 무효 이동은 보드를 유지했고 유효 이동 후에도 고유 타일 4개와 슬롯 인덱스 일치를 유지했습니다. 완성 이미지와 축하 효과를 실제 화면에서 확인했습니다.

### 시작 전 퍼즐 화면

![시작 전 퍼즐 화면](../../assets/tcp-jig-screen-01.png)

### 유효 이동 이후 완성 연출

![유효 이동 이후 완성 연출](../../assets/tcp-jig-screen-02.png)

## 코드 파일과 읽는 순서

1. [B1_JigSolitaireManager.cs](B1_JigSolitaireManager.cs) — 호출부 await → 그룹 전체 경계 검사 → 점유 타일 재배치 → 연출 대기

원본의 핵심 구간을 발췌한 `.cs` 읽기 자료입니다. 각 파일에 원본 경로·행 범위와 생략 구간을 표시했습니다. Unity 전체 프로젝트와 의존성은 포함되어 있지 않습니다.
