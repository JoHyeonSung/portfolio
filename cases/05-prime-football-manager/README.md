# 프라임 풋볼 매니저 | 전술 변경 이후 경기 흐름

[포트폴리오 홈](../../README.md) · [상세 Notion](https://cedar-musician-64a.notion.site/40f5fa64cefe81d9aac9f39810f58464) · [포트폴리오 PDF](../../documents/portfolio.pdf)

바뀐 선택을 계산과 재생에 함께 반영하다

**담당** · 파이널플로 클라이언트 개발 리드

**기술** · Unity · C# · 경기 시뮬레이션 · Addressables · Task 공유

## 프로젝트와 담당

포메이션·선수 교체 등 감독의 선택을 경기 계산과 하이라이트 재생에 반영하는 축구 시뮬레이션입니다.

**직접 담당** · 경기 시뮬레이션·전술 변경 반영, 자원 로딩과 경기 콘텐츠 검수 도구

## 문제와 요구사항

경기 중 포메이션·교체·강도 설정이 바뀌면 이후 경기 계산뿐 아니라 결과·하이라이트·턴 재생도 맞춰야 합니다. 계산만 새로 수행하면 표시되는 경기와 내부 상태가 달라질 수 있습니다.

## 핵심 구현

포메이션 변경 시 필요한 Turn 데이터 로드를 기다린 뒤 변경 인덱스를 기준으로 ReSimulation을 실행합니다. 재계산에서는 스태미너 저장, 경기 계산, 이후 하이라이트 정리, 교체·스킬 처리와 상태 복원, 결과·턴 데이터 갱신을 연결했습니다.

## 기술적 판단과 선택 이유

선택 변경의 기준 시점을 인덱스로 전달하고, 필요한 자원 준비가 끝난 뒤 계산하도록 순서를 정했습니다. 계산 결과뿐 아니라 재생에 사용하는 데이터까지 같은 흐름에서 갱신하도록 구성했습니다.

## 실행 흐름

전술·포메이션 변경 → 필요 Turn 데이터 준비 → 기준 인덱스 이후 재계산 → 결과·하이라이트·턴 갱신 → 전환 UI 정리 → 경기 재개

## 구현 결과

사용자의 경기 중 선택을 후속 계산과 재생에 반영하는 경로를 구성했습니다. ID·브랜치 수·참조 검사와 경기·선수 결과 조회 도구도 제작해 콘텐츠 검수에 사용하도록 했습니다.

### 필요한 자원만 준비하는 로딩

완료된 카테고리는 캐시를 재사용하고, 로딩 중인 카테고리는 동일 Task를 기다립니다. 사용자·상대 포메이션에 필요한 카테고리를 선택하고 카테고리 내부 자원을 배치로 로드합니다. 해제 시 핸들과 관련 턴 캐시를 함께 정리합니다.

## 핵심 코드

`OnClickGoIndex` 내부의 자원 준비와 재계산 호출 구간입니다.

원본 발췌 · `ChainUICurrentTurn.cs` 1363–1372행

```csharp
if (managerInstructionPage != null && managerInstructionPage.HasFormationChanged())
{
    // 포메이션이 변경된 경우 새로운 포메이션의 Turn 데이터 로드
    FormationType newFormation = managerInstructionPage.GetChangedFormation();
    Debug.Log($"[Instruction] Loading new formation turns for: {newFormation}");
    await managerInstructionPage.LoadNewFormationTurnsAsync(newFormation);
}

// 모든 변경사항(포메이션, 교체, 강도)에 대해 ReSimulation 실행
ChainSimulator.Instance.ReSimulation(index);
```

재계산 이후 전환 UI를 정리하고 경기를 재개하는 타이머 콜백입니다.

원본 발췌 · `ChainUICurrentTurn.cs` 1374–1385행

```csharp
InGameTimer.Instance.AddTimer(duration + 0.1f,
            onComplete: () =>
            {
                InstructionTransition.SetActive(false);
                UIManager.Instance.ShowAndHideTransition(false, true);
                TurnManager.Instance.ResumeGame();
                Debug.Log("[Instruction] OnClickGoIndex completed");
            },
            onUpdate: (remainingTime) =>
            {
                InstructionLoadingBar.fillAmount = 1 - (remainingTime / duration);
            });
```

완료 캐시와 진행 중 Task를 구분하는 메서드 전체입니다.

원본 발췌 · `TurnAddressableManager.cs` 73–106행

```csharp
public async Task<List<BranchBehaviour>> LoadCategoryAsync(string category)
    {
        // Check if category is already cached
        if (categoryCache.TryGetValue(category, out List<BranchBehaviour> cachedBranches))
        {
#if UNITY_EDITOR
            UnityEngine.Debug.Log($"Category '{category}' already loaded from cache with {cachedBranches.Count} branches");
#endif
            return cachedBranches;
        }

        // Check if category is currently loading
        if (loadingTasks.TryGetValue(category, out Task<List<BranchBehaviour>> loadingTask))
        {
#if UNITY_EDITOR
            UnityEngine.Debug.Log($"Category '{category}' is currently loading, waiting for completion");
#endif
            return await loadingTask;
        }

        // Create and cache the loading task
        var task = LoadCategoryInternalAsync(category);
        loadingTasks[category] = task;

        try
        {
            var result = await task;
            return result;
        }
        finally
        {
            loadingTasks.Remove(category);
        }
    }
```

## 코드 파일과 읽는 순서

1. [D1_ChainUICurrentTurn.cs](D1_ChainUICurrentTurn.cs) — 포메이션 준비 await → ReSimulation 호출 → 경기 재개
2. [D2_ChainSimulator.cs](D2_ChainSimulator.cs) — 재계산 중 상태 저장·복원과 결과·턴 갱신
3. [D3_TurnAddressableManager.cs](D3_TurnAddressableManager.cs) — 완료 캐시 → 진행 중 Task 공유 → 로드·해제

원본의 핵심 구간을 발췌한 `.cs` 읽기 자료입니다. 각 파일에 원본 경로·행 범위와 생략 구간을 표시했습니다. Unity 전체 프로젝트와 의존성은 포함되어 있지 않습니다.
