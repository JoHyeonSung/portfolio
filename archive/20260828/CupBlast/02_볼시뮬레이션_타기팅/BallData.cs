using Unity.Mathematics;

// ================================================================
//  셀 타입 — Job 내부에서 byte로 읽히므로 byte 기반 enum 사용
// ================================================================
public enum CellType : byte
{
    Normal = 0,    // 일반 블럭
    HpCell = 1,    // HP 블럭의 구성 셀
    Curtain = 2,    // 커튼 (열리기 전까진 벽으로 동작)
}

public enum HpBlockKind : byte
{
    Color = 0,     // 같은 색만 데미지, 공 소멸
    Pillar = 1,     // 모든 색 데미지, 공 반사
    Box = 2,     // 모든 색 데미지, 공 반사, 파괴 시 숨김 일반 블럭 공개
    Stone = 3,     // 모든 색 데미지, 공 반사, 한칸짜리 나무박스 형태
    Key = 4,     // 모든 색 데미지, HP=1 고정, 파괴 시 Key 템플릿 소멸 콜백
    ColorGate = 5,  //같은 색만 데미지, 공 소멸
    Question = 6, // 물음표 블럭
    Wood = 7 // 나무 블럭, 깨지지 않음 
}

// ================================================================
//  공 하나의 물리 상태 (Burst Job용 blittable struct)
// ================================================================
public struct BallData
{
    public float3 Position;
    public float3 Velocity;
    public float3 PrevPosition;  // Trail 셰이더용 이전 위치
    public float Radius;
    public float CollisionRadius; // 물리 충돌용 반지름 (비주얼 Radius와 분리)
    public int ColorIndex;
    public bool IsAlive;
    public int TargetCupIndex;       // 생성시 사용된 컵의 큐 인덱스
    public bool IsRailBall;
    public int RailIndex;     // CupHolderPositionList 슬롯 인덱스 (해당 슬롯 Transform 기준 상대 레일)
    public int RailSegment;   // 현재 진행 중인 레일 세그먼트 인덱스 (IsRailBall = true일 때만 유효)
    public float RailSegmentDistance;    // 현재 세그먼트 시작점으로부터 진행한 거리(슬롯 로컬 레일 기준)
    public int WallBounceCount;          // 반사 누적 카운트(벽/블럭 공용)
    public float StartDelay;              // 이 값이 0보다 크면 이동 대기 (초 단위)
    public float RailElapsedTime;         // 레일 이동 시작 후 경과 시간 (속도 램프용)
    /// <summary>스폰 시 적용한 측면/수직 오프셋. StartDelay 동안 슬롯(컨베이어)이 움직여도 레일 시작점을 따라가게 재투영할 때 사용.</summary>
    public float RailSpawnLaneOffset;
    public float RailSpawnVerticalOffset;
    /// <summary>스폰 시 속도 크기. 지연 중 방향만 슬롯에 맞게 갱신할 때 유지.</summary>
    public float RailSpawnSpeed;

    // ── 반사 바이어싱 ──────────────────────────────────────────────
    // 벽/블록 반사 시 타겟 블록 방향으로 속도를 편향.
    // -1이면 비활성 (일반 물리 반사만 적용).
    public int TargetBlockIndex;

    // ── FailSafe 강제 경로 이동 ───────────────────────────────────
    // IsFailSafeNavigating=true 이면 일반 자유공 물리 대신 waypoint 기반 경로 이동을 사용한다.
    public bool IsFailSafeNavigating;
    public bool IsFailSafeFinalApproach;
    public int FailSafeTargetBlockIndex;
    public float3 FailSafeWaypoint;
    public float FailSafeMoveSpeed;

    // ── 버스트 Free-Ball ──────────────────────────────────────────
    // 레일 끝에서 방사형으로 발사된 직후 상태.
    // BurstEaseDuration 동안 BurstInitialSpeed → BurstNormalSpeed 로 이징 감속/가속.
    public bool IsBurstFreeBall;
    public float BurstNormalSpeed;
    public float BurstInitialSpeed;
    public float BurstEaseTimer;
    public float BurstEaseDuration;
    // true=InSin (느리게 시작→빠르게 수렴), false=OutSin (빠르게 시작→느리게 수렴)
    public byte BurstEaseUseInSin;
}

// ================================================================
//  블럭 하나의 물리/상태 데이터 (Burst Job용 blittable struct)
//
//  Job은 IsAlive만 보고 충돌 처리.
//  Type / GroupId / GridCol / GridRow 는 메인 스레드 전용 로직에서 참조.
// ================================================================
public struct BlockData
{
    // ── 충돌 영역 (AABB) ─────────────────────────────────────
    public float3 Min;
    public float3 Max;

    // ── 식별 정보 ─────────────────────────────────────────────
    public int ColorIndex;
    /// <summary>일반 블럭만 사용. 0 = 팔레트 기본 V, 1~8 = BlockManager가 정한 HSV V 배율 단계.</summary>
    public byte NormalBlockVisualVBucket;
    public bool IsAlive;
    public bool IsCoveredByStone; // Stone에 덮인 블럭 — 공과 충돌하지 않음
    public bool IsCoveredByQuestion;    // Question에 덮인 블럭 - 공과 충돌하지 않음
    // ── 기믹 분류 ─────────────────────────────────────────────
    public CellType Type;       // Normal / HpCell / Curtain
    public int GroupId;    // HpCell → HpBlockGroup 인덱스
                           // Curtain → CurtainState 인덱스
                           // Normal  → -1

    // ── 그리드 좌표 (중력·커튼 해제 시 역참조용) ──────────────
    public int GridCol;
    public int GridRow;

    // ── 숨김 공개 조건 (메인 스레드 로직 전용) ─────────────────
    public int RevealByHpGroupId; // -1이면 비활성. 0 이상이면 해당 HP 그룹 파괴 시 공개.
}

// ================================================================
//  Job → 메인 스레드 충돌 결과 전달용
//  Job 내부에서 직접 GameObject를 건드릴 수 없으므로
//  결과를 NativeQueue에 쌓고 메인 스레드에서 처리.
// ================================================================
public struct CollisionResult
{
    public int BallIndex;
    public int BlockIndex;   // -1 이면 벽 충돌
    public bool IsSameColor;  // true → 제거 대상, false → 반사
    public float3 HitPoint;
    public float HitT;         // 스윕 충돌 시점 (0~1). 반사 시 위치 복원에 사용.
}

// ================================================================
//  벽 경계 (월드 좌표 AABB). BallPhysicsJob에 전달되는 읽기 전용 설정값.
// ================================================================
public struct WallBounds
{
    public float MinX;
    public float MaxX;
    public float MinY;
    public float MaxY;
    public float MinZ;
    public float MaxZ;
}
