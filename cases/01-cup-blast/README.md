# Cup Blast | 대량 물리와 제작 도구

[포트폴리오 홈](../../README.md) · [상세 Notion](https://cedar-musician-64a.notion.site/Cup-Blast-40f5fa64cefe81bbbdcbfd26d7e61c24) · [포트폴리오 PDF](../../documents/portfolio.pdf)

계산 대상을 줄이고 데이터 접근 시점을 나누다

**담당** · 파이널플로 클라이언트 개발 리드

**기술** · Unity · C# · Burst · Job System · Native Collections · GPU Instancing

## 프로젝트와 담당

컵에서 공을 발사해 같은 색 블록을 파괴하는 물리 퍼즐입니다.

**직접 담당** · 공 이동·충돌, 상태 반영과 렌더링, 스테이지 제작 도구

## 문제와 요구사항

많은 공이 이동하는 동안 블록의 체력과 생존 상태도 바뀝니다. 충돌 검사 대상을 줄이는 것과 함께, 병렬 연산이 읽는 데이터와 게임 규칙이 수정하는 데이터의 접근 시점을 관리해야 했습니다.

## 핵심 구현

공의 이전 위치와 현재 위치를 둘러싼 영역을 충돌 반경만큼 확장해 공간 해시에서 블록 후보를 구했습니다. 후보 AABB를 확장한 뒤 선분 교차 시점 중 가장 이른 HitT를 선택했습니다. 이동 Job의 핸들을 충돌 Job의 의존성으로 전달하고, 결과는 NativeQueue의 ParallelWriter에 기록했습니다.

## 기술적 판단과 선택 이유

모든 블록과의 비교를 병렬화하는 데서 끝내지 않고 비교 대상부터 줄였습니다. 수치 연산은 Job에, 블록 체력·파괴 등 게임 규칙은 완료 이후 메인 스레드에 두어 상태 변경의 책임을 나눴습니다.

## 실행 흐름

이전 Job 완료 → 충돌 결과·게임 규칙 반영 → 필요 시 공간 해시 갱신 → 이동 Job → 충돌 Job → 결과 큐 → 다음 상태 반영

## 구현 결과

충돌 후보 조회, 병렬 계산, 상태 변경, 화면 표시의 접근 시점을 분리했습니다. 렌더링은 완료된 물리 상태의 스냅샷을 사용하고 스테이지 데이터 재구성 전에는 진행 중인 연산을 완료합니다.

### 렌더링과 스테이지 제작

공·궤적의 변환 행렬을 색상별 배열에 모아 DrawMeshInstanced로 출력합니다. 렌더 스냅샷의 이전·현재 위치를 보간해 물리 갱신과 화면 표시를 연결했습니다.

스테이지 도구에서는 그리드·템플릿 배치, 미리보기와 Undo, StageData 저장을 연결했습니다. 저장한 데이터를 런타임 블록 생성에 사용해 편집과 실행이 같은 데이터를 기준으로 이어지게 했습니다.

## 핵심 코드

원본 발췌 · `BallManager.cs` 281–293행

```csharp
JobHandle moveHandle = moveJob.Schedule(MaxBalls, 32);

var collisionJob = new BallBlockCollisionJob
{
    Balls = _balls,
    Blocks = _blockManager.BlocksNative,
    SpatialHash = _spatialHash,
    CellSize = spatialCellSize,
    GridWidth = spatialGridWidth,
    Results = _collisionResults.AsParallelWriter(),
};
_physicsJobHandle = collisionJob.Schedule(MaxBalls, 16, moveHandle);
_hasPhysicsInFlight = true;
```

이동 완료를 충돌 Job의 선행 조건으로 전달합니다. `moveJob` 초기화 부분은 위 발췌 이전에 위치합니다.

원본 발췌 · `BallManager.cs` 923–939행

```csharp
void CompletePhysicsForMainThreadWrites()
{
    if (_isShuttingDown) return;
    if (!_hasPhysicsInFlight) return;
    if (!_balls.IsCreated || !_renderSnapshot.IsCreated || !_collisionResults.IsCreated) return;

    _physicsJobHandle.Complete();
    _hasPhysicsInFlight = false;

    ProcessCollisionResults();
    if (++_targetAssignCounter >= _targetAssignInterval)
    {
        _targetAssignCounter = 0;
        AssignTargets();
    }
    CopyRenderSnapshot();
}
```

## 실행 화면

실제 Unity 에디터에서 컵 처리 이후 공 생성·이동과 블록 상태 변화를 확인했습니다. 아래 두 화면은 같은 실행 점검에서 확보한 발사 전과 진행 중 장면입니다.

### 발사 전 스테이지

![발사 전 스테이지](../../assets/tcp-cup-ingame-01.png)

### 공 이동과 블록 파괴 진행 중

![공 이동과 블록 파괴 진행 중](../../assets/tcp-cup-physics-screen.png)

## 코드 파일과 읽는 순서

1. [A1_BallManager.cs](A1_BallManager.cs) — Job 의존성 → 완료 후 규칙 반영 → 스냅샷 렌더링
2. [A2_BallPhysicsJob.cs](A2_BallPhysicsJob.cs) — 이동 영역 조회 → 후보 검사 → 최초 충돌
3. [A3_StageEditorWindow.cs](A3_StageEditorWindow.cs) — 그리드 입력·Undo → StageData 저장
4. [A4_BlockManager.cs](A4_BlockManager.cs) — 스테이지 전환 전 연산 완료와 데이터 재구성

원본의 핵심 구간을 발췌한 `.cs` 읽기 자료입니다. 각 파일에 원본 경로·행 범위와 생략 구간을 표시했습니다. Unity 전체 프로젝트와 의존성은 포함되어 있지 않습니다.
