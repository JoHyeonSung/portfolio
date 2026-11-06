using System.Collections.Generic;
using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Serialization;
using CupBlast;


#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 레일 공 스폰 설정을 담당. 레일 경로는 CupHolderPositionList 슬롯 로컬 기준 상대 좌표.
/// BallManager와 분리하여 기획 단계에서 Inspector만으로 배치 조정 가능.
/// </summary>
public partial class BallSpawner : MonoBehaviour
{
    // ── References ───────────────────────────────────────────
    [SerializeField] private BallManager _ballManager;
    [Tooltip("레일 위 공이 없을 때 0.33배속으로 느려지는 Rail Animator")]
    [SerializeField] private List<Animator> _railAnimators = new List<Animator>();

    // ── Rail Settings ─────────────────────────────────────────
    [Header("Rail")]
    [Tooltip("레일 경로 포인트 (2개 이상), CupHolderPositionList[슬롯] 로컬 좌표. 공은 첫 포인트에서 마지막 방향으로 진행.")]
    [FormerlySerializedAs("_railPointsA")]
    [SerializeField]
    private List<Vector3> _railPoints = new List<Vector3>
    {
        new Vector3(-9f,  0.5f, 0f),
        new Vector3( 9f,  0.5f, 0f),
    };

    [Tooltip("레일 위 공의 Y축 랜덤 오프셋 범위 (±값)")]
    [SerializeField] private float _railJitter = 0.15f;

    [Tooltip("레일 공 시작 속도 (스폰 직후)")]
    [SerializeField] private float _railSpeedMin = 1f;
    [Tooltip("레일 공 최대 속도 (램프 완료 후)")]
    [SerializeField] private float _railSpeed = 35f;
    [Tooltip("시작 속도에서 최대 속도까지 도달하는 시간(초). 0이면 즉시 최대 속도.")]
    [SerializeField, Min(0f)] private float _speedRampTime = 1.5f;

    [Tooltip("레일 종료 후 공 위치에 적용할 랜덤 오프셋 범위 (각 축 ±값, 슬롯 로컬 기준)")]
    [SerializeField] private Vector3 _railExitPositionOffset = Vector3.zero;

    // ── Initial Free Balls ────────────────────────────────────
    [Header("Initial Free Balls (optional)")]
    [Tooltip("게임 시작 시 미리 배치할 자유 공 목록")]
    [SerializeField] private List<FreeBallPlacement> _initialFreeBalls = new List<FreeBallPlacement>();

    [Header("Burst Spawn")]
    [Tooltip("인스펙터 버튼으로 버스트 호출 시 한 번에 생성할 공 개수")]
    [SerializeField, Min(1)] private int _burstCountPerTrigger = 20;
    [Tooltip("버스트 전체 애니메이션 시간(초). 공 개수와 무관하게 이 시간 안에 모든 공이 스폰됨")]
    [SerializeField, Min(0f)] private float _burstTotalDuration = 0.6f;
    [Tooltip("버스트 시 레일 기본 속도에 곱할 최소 배수")]
    [SerializeField, Min(0.1f)] private float _burstSpeedMinMultiplier = 0.8f;
    [Tooltip("버스트 시 레일 기본 속도에 곱할 최대 배수")]
    [SerializeField, Min(0.1f)] private float _burstSpeedMaxMultiplier = 1.35f;
    [Tooltip("버스트 시 레일 폭으로 사용할 측면 오프셋 범위(±값)")]
    [SerializeField, Min(0f)] private float _burstLaneOffset = 0.2f;
    [Tooltip("이 세그먼트 인덱스 도달 시 Z축을 0으로 스냅")]
    [SerializeField, Min(0)] private int _burstZAlignSegment = 3;
    [Tooltip("버스트 시 컵 이동 목표: 각 슬롯(CupHolderPositionList) Transform 기준 로컬 오프셋 (월드는 TransformPoint).")]
    [SerializeField] private Vector3 _burstCupLocalOffset = Vector3.zero;

    [Tooltip("버스트 방사형 발사 각도 범위(±deg). 레일 마지막 방향 기준으로 좌우로 ±이 각도 내에서 랜덤.")]
    [SerializeField, Min(0f)] private float _burstSpreadDeg = 25f;
    [Tooltip("버스트 발사 직후 공의 최소 속도(방사형). 벽/블록에 처음 닿으면 _railSpeed로 감속된다.")]
    [SerializeField, Min(0.01f)] private float _burstEndSpeedMin = 45f;
    [Tooltip("버스트 발사 직후 공의 최대 속도(방사형). 이징 시간 동안 _railSpeed로 수렴한다.")]
    [SerializeField, Min(0.01f)] private float _burstEndSpeedMax = 70f;

    [Tooltip("버스트 이징 지속 시간 최소(초). InitialSpeed → _railSpeed 로 감쇠.")]
    [SerializeField, Min(0f)] private float _burstEaseDurationMin = 0.6f;
    [Tooltip("버스트 이징 지속 시간 최대(초). Min과 같게 두면 고정값.")]
    [SerializeField, Min(0f)] private float _burstEaseDurationMax = 0.6f;

    [Tooltip("버스트 스폰 윈도우(초). 이 시간 안에 모든 공을 그룹 단위로 분산 스폰한다.")]
    [SerializeField, Min(0f)] private float _burstSpawnWindow = 0.2f;
    [Tooltip("버스트 스폰 그룹 간격(초). 윈도우/간격 만큼의 그룹으로 나눈다.")]
    [SerializeField, Min(0.0001f)] private float _burstSpawnStepInterval = 0.05f;

    public int BurstZAlignSegment => _burstZAlignSegment;
    public float RailSpeed => _railSpeed;
    public float RailSpeedMin => _railSpeedMin;
    public float SpeedRampTime => _speedRampTime;
    public float BurstTotalDuration => _burstTotalDuration;
    public Vector3 BurstCupLocalOffset => _burstCupLocalOffset;
    public float BurstSpreadDeg => _burstSpreadDeg;
    public float BurstEndSpeedMin => _burstEndSpeedMin;
    public float BurstEndSpeedMax => _burstEndSpeedMax;
    public float BurstEaseDurationMin => _burstEaseDurationMin;
    public float BurstEaseDurationMax => _burstEaseDurationMax;
    public BallManager BallManagerRef => _ballManager;

    /// <summary>레일 마지막 포인트(월드)와 진행 방향(월드)을 슬롯 기준으로 반환.</summary>
    public bool TryGetRailEndPose(int slotIndex, out Vector3 endWorld, out Vector3 dirWorld)
    {
        endWorld = Vector3.zero;
        dirWorld = Vector3.right;
        if (!TryBuildWorldRailPointsForSlot(slotIndex)) return false;
        var pts = _railWorldScratch;
        if (pts.Count < 2) return false;
        endWorld = pts[^1];
        Vector3 d = pts[^1] - pts[^2];
        if (d.sqrMagnitude < 0.000001f) return false;
        dirWorld = d.normalized;
        return true;
    }

    /// <summary>슬롯 인덱스에 대한 버스트 목표 월드 좌표 (슬롯 로컬 기준 <see cref="BurstCupLocalOffset"/>).</summary>
    public Vector3 GetBurstWorldPosition(int slotIndex)
    {
        if (!TryGetCupSlotTransform(slotIndex, out Transform tr) || tr == null) return Vector3.zero;
        return tr.TransformPoint(_burstCupLocalOffset);
    }

    /// <summary>첫 슬롯(또는 스폰너) 기준 레일 시작점 월드 좌표 (미리보기·참조용).</summary>
    public Vector3 RailStartPoint
    {
        get
        {
            if (_railPoints == null || _railPoints.Count == 0) return Vector3.zero;
            if (CupHolderPositionList != null && CupHolderPositionList.Count > 0 && CupHolderPositionList[0] != null)
                return CupHolderPositionList[0].TransformPoint(_railPoints[0]);
            return transform.TransformPoint(_railPoints[0]);
        }
    }

    // CupHolderQueue: 활성 슬롯에 배치된 컵 목록 (인덱스 = 슬롯 인덱스, 제거된 슬롯은 null)
    public List<CupHolder> CupHolderQueue = new List<CupHolder>();
    public event Action OnCupQueueStateChanged;

    /// <summary>
    /// 다음 <see cref="TriggerColorBurst"/> 시 배정될 큐 슬롯 인덱스(첫 null 또는 리스트 끝).
    /// 버스트 레인/CupHolderPositionList 인덱스와 맞추기 위해 사용한다.
    /// </summary>
    public int PeekNextCupQueueSlotIndex()
    {
        if (CupHolderQueue == null) return 0;
        int idx = CupHolderQueue.IndexOf(null);
        if (idx >= 0) return idx;
        return CupHolderQueue.Count;
    }

    /// <summary>
    /// 해당 슬롯 인덱스에 새 버스트 컵을 배정할 수 있으면 true.
    /// 큐에 컵이 없고, 해당 인덱스로 아직 남은 공이 추적되지 않을 때(클릭~공 소멸까지 동일 인덱스 점유).
    /// </summary>
    public bool IsLaneFreeForNewBurst(int lane)
    {
        if (lane < 0) return false;
        if (CupHolderQueue == null) return true;
        while (CupHolderQueue.Count <= lane)
            CupHolderQueue.Add(null);
        if (CupHolderQueue[lane] != null)
            return false;
        if (_cupBallCounts.ContainsKey(lane))
            return false;
        return true;
    }

    // 현재 슬롯에 살아있는 컵 수
    public int ActiveCupCount { get; private set; }

    private void NotifyCupQueueStateChanged()
    {
        OnCupQueueStateChanged?.Invoke();
    }

    // 각 슬롯(컵)에 남은 ball 수 추적 (key = CupHolderQueue 인덱스)
    private readonly Dictionary<int, int> _cupBallCounts = new Dictionary<int, int>();
    // 컵별 초기 ball 수 (바이어스 비율 계산용)
    private readonly Dictionary<int, int> _cupInitialCounts = new Dictionary<int, int>();
    public List<Transform> CupHolderPositionList = new List<Transform>();
    private readonly List<Transform> _initialCupHolderPositionList = new List<Transform>();

    /// <summary>
    /// 런타임에 캐논 등으로 슬롯이 늘어날 때 <see cref="CupHolderPositionList"/> 끝에 추가합니다.
    /// 같은 Transform이 이미 있으면 false. 추가 시 Stage 버스트 레인 배열도 맞춥니다.
    /// </summary>
    public bool TryAppendCupSlot(Transform cupPosTarget)
    {
        if (cupPosTarget == null) return false;
        if (CupHolderPositionList == null) CupHolderPositionList = new List<Transform>();
        foreach (var t in CupHolderPositionList)
            if (t == cupPosTarget) return false;

        CupHolderPositionList.Add(cupPosTarget);
        var stage = GameManager.Instance != null ? GameManager.Instance.stage : null;
        stage?.OnCupHolderSlotCountChanged();
        return true;
    }

    public void CaptureInitialCupSlots()
    {
        _initialCupHolderPositionList.Clear();
        if (CupHolderPositionList == null) return;
        _initialCupHolderPositionList.AddRange(CupHolderPositionList);
    }

    public void ResetCupSlotsToInitial()
    {
        if (CupHolderPositionList == null)
            CupHolderPositionList = new List<Transform>();

        CupHolderPositionList.Clear();
        CupHolderPositionList.AddRange(_initialCupHolderPositionList);
    }

    /// <summary>슬롯별 월드 레일 경로 재사용 버퍼 (메인 스레드 전용).</summary>
    private readonly List<Vector3> _railWorldScratch = new List<Vector3>();

    // ── Runtime ───────────────────────────────────────────────
    private float _railBallSpeed = 0.33f;

    // ═════════════════════════════════════════════════════════
    void Start()
    {
        CaptureInitialCupSlots();

        // 초기 자유 공 배치
        foreach (var placement in _initialFreeBalls)
            SpawnFreeBall(placement);
    }

    void Update()
    {
        UpdateRailAnimatorSpeed();
    }

    void UpdateRailAnimatorSpeed()
    {
        if (_railAnimators == null || _ballManager == null) return;
        if (_ballManager.HasRailBall)
        {
            _railBallSpeed = 1f;
        }
        else
        {
            _railBallSpeed = Mathf.Lerp(_railBallSpeed, 0.33f, Time.deltaTime * 5f);
        }

        foreach (var animator in _railAnimators)
        {
            if (animator == null) continue;
            animator.speed = _railBallSpeed;
        }
    }

    // ═════════════════════════════════════════════════════════
    //  스폰 로직
    // ═════════════════════════════════════════════════════════

    bool TryGetCupSlotTransform(int slotIndex, out Transform tr)
    {
        tr = null;
        if (CupHolderPositionList == null || slotIndex < 0 || slotIndex >= CupHolderPositionList.Count)
            return false;
        tr = CupHolderPositionList[slotIndex];
        return tr != null;
    }

    /// <summary>
    /// CupHolderPositionList 슬롯 인덱스를 결정. railIndex &lt; 0 이면 유효 슬롯 중 랜덤.
    /// </summary>
    int ResolveSlotIndexForSpawn(int railIndex)
    {
        if (CupHolderPositionList != null && railIndex >= 0 && railIndex < CupHolderPositionList.Count
            && CupHolderPositionList[railIndex] != null)
            return railIndex;

        if (CupHolderPositionList == null || CupHolderPositionList.Count == 0)
            return -1;

        int firstValid = -1;
        for (int i = 0; i < CupHolderPositionList.Count; i++)
        {
            if (CupHolderPositionList[i] != null)
            {
                firstValid = i;
                break;
            }
        }
        if (firstValid < 0) return -1;

        if (railIndex < 0)
        {
            for (int attempt = 0; attempt < 16; attempt++)
            {
                int idx = UnityEngine.Random.Range(0, CupHolderPositionList.Count);
                if (CupHolderPositionList[idx] != null) return idx;
            }
            return firstValid;
        }

        return firstValid;
    }

    /// <summary>슬롯 Transform 기준 상대 레일을 월드 경로로 빌드한다.</summary>
    bool TryBuildWorldRailPointsForSlot(int slotIndex)
    {
        _railWorldScratch.Clear();
        if (_railPoints == null || _railPoints.Count < 2) return false;
        if (!TryGetCupSlotTransform(slotIndex, out Transform tr)) return false;

        for (int i = 0; i < _railPoints.Count; i++)
            _railWorldScratch.Add(tr.TransformPoint(_railPoints[i]));
        return true;
    }

    /// <summary>
    /// 슬롯 Transform이 움직여도, 스폰 시 저장한 측면/수직 오프셋으로 레일 시작점 기준 위치·초기 속도를 다시 계산한다.
    /// (StartDelay 대기 중 공이 첫 스폰 월드 좌표에 고정되지 않도록)
    /// </summary>
    public bool TryGetRailSpawnPoseForSlot(int slotIndex, float laneOffset, float verticalOffset, bool useBurstMotion, float speed, out float3 spawnPos, out float3 velocity)
    {
        return TryComputeRailSpawnPose(slotIndex, laneOffset, verticalOffset, useBurstMotion, speed, out spawnPos, out velocity);
    }

    bool TryComputeRailSpawnPose(int slotIndex, float laneOffset, float verticalOffset, bool useBurstMotion, float speed, out float3 spawnPos, out float3 velocity)
    {
        spawnPos = float3.zero;
        velocity = float3.zero;
        if (!TryBuildWorldRailPointsForSlot(slotIndex)) return false;

        List<Vector3> railPoints = _railWorldScratch;

        Vector3 start = railPoints[0];
        Vector3 next = railPoints[1];
        Vector3 baseDir = (next - start).normalized;
        Vector3 lateral = GetRailLateral(baseDir);

        spawnPos = new float3(
            start.x + lateral.x * laneOffset,
            start.y + verticalOffset + lateral.y * laneOffset,
            start.z + lateral.z * laneOffset
        );

        Vector3 initialDir;
        if (useBurstMotion)
        {
            float3 toFirstPoint = new float3(next.x, next.y, next.z) - spawnPos;
            initialDir = math.lengthsq(toFirstPoint) > 0.000001f
                ? new Vector3(toFirstPoint.x, toFirstPoint.y, toFirstPoint.z).normalized
                : baseDir;
        }
        else
        {
            initialDir = baseDir;
        }

        velocity = new float3(initialDir.x, initialDir.y, initialDir.z) * speed;
        return true;
    }

    public bool TryGetRailSegmentPoseForBall(int slotIndex, int segmentIndex, float laneOffset, float verticalOffset, bool useBurstMotion, out Vector3 startWorld, out Vector3 endWorld)
    {
        startWorld = Vector3.zero;
        endWorld = Vector3.zero;

        if (!TryBuildWorldRailPointsForSlot(slotIndex)) return false;
        List<Vector3> railPoints = _railWorldScratch;
        if (segmentIndex < 0 || segmentIndex + 1 >= railPoints.Count) return false;

        if (segmentIndex == 0)
        {
            float speed = _railSpeed > 0.0001f ? _railSpeed : 1f;
            if (!TryComputeRailSpawnPose(slotIndex, laneOffset, verticalOffset, useBurstMotion, speed, out float3 spawnPos, out _))
                return false;

            startWorld = new Vector3(spawnPos.x, spawnPos.y, spawnPos.z);
            endWorld = railPoints[1];
            return true;
        }

        startWorld = railPoints[segmentIndex];
        endWorld = railPoints[segmentIndex + 1];
        return true;
    }

    void SpawnRailBall(int forcedColorIndex = -1, float speedOverride = -1f, bool useBurstMotion = false, int railIndex = -1, float startDelay = 0f, int targetCupIndex = -1)
    {
        int slotIndex = ResolveSlotIndexForSpawn(railIndex);
        if (slotIndex < 0) return;

        float laneOffsetRange = useBurstMotion ? _burstLaneOffset : _railJitter;
        float laneOffset = UnityEngine.Random.Range(-laneOffsetRange, laneOffsetRange);
        float verticalOffset = useBurstMotion ? 0f : UnityEngine.Random.Range(-_railJitter, _railJitter);
        float spawnSpeed = speedOverride > 0f ? speedOverride : _railSpeed;

        if (!TryComputeRailSpawnPose(slotIndex, laneOffset, verticalOffset, useBurstMotion, spawnSpeed, out float3 spawnPos, out float3 velocity))
            return;

        int colorIndex = forcedColorIndex >= 0
            ? Mathf.Clamp(forcedColorIndex, 0, BallManager.Colors.Length - 1)
            : UnityEngine.Random.Range(0, BallManager.Colors.Length);

        _ballManager.RequestSpawnRailBall(
            spawnPos,
            velocity,
            colorIndex,
            railSegment: 0,
            railIndex: slotIndex,
            startDelay: startDelay,
            targetCupIndex: targetCupIndex,
            railLaneOffset: laneOffset,
            railVerticalOffset: verticalOffset);
    }

    Vector3 GetRailLateral(Vector3 dir)
    {
        // 2D(XY) 기준 측면 벡터를 우선 사용하고,
        // 길이가 너무 작으면 3D(XZ) 대체 벡터로 폴백한다.
        Vector3 lateral = new Vector3(-dir.y, dir.x, 0f);
        if (lateral.sqrMagnitude < 0.000001f)
            lateral = new Vector3(-dir.z, 0f, dir.x);
        return lateral.normalized;
    }

    /// <summary>
    /// BallManager에서 레일 공의 다음 세그먼트 방향을 요청.
    /// 마지막 포인트에 도달하면 false를 반환해 IsRailBall을 해제.
    /// railIndex: CupHolderPositionList 슬롯 인덱스.
    /// </summary>
    public bool TryGetNextRailSegment(float3 ballPos, int currentSegment, int railIndex, out float3 newVelocity, out int nextSegment, out float3 segmentEndPoint)
    {
        newVelocity = float3.zero;
        nextSegment = currentSegment;
        segmentEndPoint = float3.zero;

        if (!TryBuildWorldRailPointsForSlot(railIndex)) return false;
        List<Vector3> railPoints = _railWorldScratch;

        if (currentSegment + 1 >= railPoints.Count - 1)
            return false; // 마지막 세그먼트 → 레일 종료

        // 현재 세그먼트의 끝점 = 다음 세그먼트의 시작점 (꺾이는 지점)
        Vector3 junction = railPoints[currentSegment + 1];
        segmentEndPoint = new float3(junction.x, junction.y, junction.z);

        int ni = currentSegment + 2; // 다음 세그먼트의 끝 포인트
        Vector3 to = railPoints[ni];
        Vector3 dir = (to - junction).normalized;

        newVelocity = new float3(dir.x, dir.y, dir.z) * _railSpeed;
        nextSegment = currentSegment + 1;
        return true;
    }

    /// <summary>공이 현재 세그먼트의 끝 포인트를 통과했는지 확인. overshoot에 세그먼트 끝을 지난 거리를 반환.</summary>
    public bool HasPassedSegmentEnd(float3 ballPos, int segmentIndex, int railIndex, out float overshoot)
    {
        overshoot = 0f;
        if (!TryBuildWorldRailPointsForSlot(railIndex)) return false;
        List<Vector3> railPoints = _railWorldScratch;

        if (segmentIndex + 1 >= railPoints.Count) return false;

        Vector3 start = railPoints[segmentIndex];
        Vector3 end = railPoints[segmentIndex + 1];
        Vector3 dir = (end - start).normalized;
        // 공 위치를 레일 방향으로 투영해서 end를 지났는지 체크
        float proj = Vector3.Dot(new Vector3(ballPos.x, ballPos.y, ballPos.z) - start, dir);
        float segLen = (end - start).magnitude;
        if (proj >= segLen)
        {
            overshoot = proj - segLen;
            return true;
        }
        return false;
    }

    public bool IsLastRailSegment(int segmentIndex, int railIndex)
    {
        if (!TryBuildWorldRailPointsForSlot(railIndex)) return false;
        List<Vector3> railPoints = _railWorldScratch;
        if (railPoints.Count < 2) return false;
        return segmentIndex == railPoints.Count - 2;
    }

    public float GetSegmentProgress01(float3 ballPos, int segmentIndex, int railIndex)
    {
        if (!TryBuildWorldRailPointsForSlot(railIndex)) return 0f;
        List<Vector3> railPoints = _railWorldScratch;

        if (segmentIndex < 0 || segmentIndex + 1 >= railPoints.Count)
            return 0f;

        Vector3 start = railPoints[segmentIndex];
        Vector3 end = railPoints[segmentIndex + 1];
        Vector3 seg = end - start;
        float segLen = seg.magnitude;
        if (segLen < 0.0001f) return 1f;

        Vector3 dir = seg / segLen;
        float proj = Vector3.Dot(new Vector3(ballPos.x, ballPos.y, ballPos.z) - start, dir);
        return Mathf.Clamp01(proj / segLen);
    }

    public float3 GetRailSegmentDirection(int segmentIndex, int railIndex)
    {
        if (!TryBuildWorldRailPointsForSlot(railIndex)) return float3.zero;
        List<Vector3> railPoints = _railWorldScratch;

        if (segmentIndex < 0 || segmentIndex + 1 >= railPoints.Count)
            return float3.zero;

        Vector3 dir = (railPoints[segmentIndex + 1] - railPoints[segmentIndex]).normalized;
        return new float3(dir.x, dir.y, dir.z);
    }

    /// <summary>레일 종료 시 적용할 랜덤 위치 오프셋 (각 축 0~range, 슬롯 로컬 → 월드 변환).</summary>
    public Vector3 GetRailExitPositionOffset(int railIndex)
    {
        Vector3 localOffset = new Vector3(
            UnityEngine.Random.Range(-_railExitPositionOffset.x, _railExitPositionOffset.x),
            UnityEngine.Random.Range(-_railExitPositionOffset.y, _railExitPositionOffset.y),
            UnityEngine.Random.Range(-_railExitPositionOffset.z, _railExitPositionOffset.z)
        );
        if (!TryGetCupSlotTransform(railIndex, out Transform tr) || tr == null)
            return localOffset;
        return tr.TransformVector(localOffset);
    }



    void SpawnFreeBall(FreeBallPlacement p)
    {
        float angle = p.OverrideAngle
            ? p.AngleDeg * Mathf.Deg2Rad
            : UnityEngine.Random.Range(0f, Mathf.PI * 2f);

        float speed = p.Speed > 0f ? p.Speed : UnityEngine.Random.Range(2f, 4f);

        float3 pos = new float3(p.Position.x, p.Position.y, p.Position.z);
        float3 vel = new float3(
            Mathf.Cos(angle) * speed,
            Mathf.Sin(angle) * speed,
            0f
        );

        int colorIdx = p.ColorIndex >= 0 && p.ColorIndex < BallManager.Colors.Length
            ? p.ColorIndex
            : UnityEngine.Random.Range(0, BallManager.Colors.Length);

        _ballManager.RequestSpawnFreeBall(pos, vel, colorIdx);
    }



    public Vector3 HolderPosition = new Vector3(0, 0, -4.5f);
    /// <summary>슬롯에 안착한 뒤 컵 로컬 회전 (위치는 <see cref="_burstCupLocalOffset"/>과 동일 계열로 맞춤).</summary>
    private Quaternion HolderRotation = Quaternion.Euler(-71, 0, 0);

    // ═════════════════════════════════════════════════════════
    //  Gizmo (에디터 미리보기)
    // ═════════════════════════════════════════════════════════
#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (_railPoints != null && _railPoints.Count >= 2)
        {
            if (CupHolderPositionList != null && CupHolderPositionList.Count > 0)
            {
                foreach (var slot in CupHolderPositionList)
                {
                    if (slot == null) continue;
                    Handles.color = new Color(0f, 1f, 0.8f, 0.6f);
                    for (int i = 0; i < _railPoints.Count - 1; i++)
                    {
                        Vector3 a = slot.TransformPoint(_railPoints[i]);
                        Vector3 b = slot.TransformPoint(_railPoints[i + 1]);
                        Handles.DrawLine(a, b, 2f);
                    }
                    Vector3 w0 = slot.TransformPoint(_railPoints[0]);
                    Gizmos.color = Color.green;
                    Gizmos.DrawSphere(w0, 0.15f);

                    Handles.color = new Color(0f, 1f, 0.8f, 0.2f);
                    Handles.DrawSolidDisc(w0, Vector3.forward, _railJitter);
                }
            }
            else
            {
                Handles.color = new Color(0f, 1f, 0.8f, 0.6f);
                for (int i = 0; i < _railPoints.Count - 1; i++)
                {
                    Vector3 a = transform.TransformPoint(_railPoints[i]);
                    Vector3 b = transform.TransformPoint(_railPoints[i + 1]);
                    Handles.DrawLine(a, b, 2f);
                }
                Vector3 w0 = transform.TransformPoint(_railPoints[0]);
                Gizmos.color = Color.green;
                Gizmos.DrawSphere(w0, 0.15f);
                Handles.color = new Color(0f, 1f, 0.8f, 0.2f);
                Handles.DrawSolidDisc(w0, Vector3.forward, _railJitter);
            }
        }

        // 초기 자유 공 배치 위치
        foreach (var p in _initialFreeBalls)
        {
            int ci = Mathf.Clamp(p.ColorIndex, 0, BallManager.Colors.Length - 1);
            Gizmos.color = BallManager.Colors[ci];
            Gizmos.DrawSphere(p.Position, 0.25f);

            if (p.OverrideAngle)
            {
                float rad = p.AngleDeg * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
                Handles.DrawLine(p.Position, p.Position + dir * 0.8f, 1.5f);
            }
        }
    }
#endif
}

// ═══════════════════════════════════════════════════════════════
//  보조 데이터 클래스
// ═══════════════════════════════════════════════════════════════

#if UNITY_EDITOR
[CustomEditor(typeof(BallSpawner))]
public class BallSpawnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        BallSpawner spawner = (BallSpawner)target;

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("─── Burst Spawn Tools ───", EditorStyles.centeredGreyMiniLabel);

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < BallManager.Colors.Length; i++)
                {
                    GUI.backgroundColor = BallManager.Colors[i];
                    // if (GUILayout.Button($"Burst C{i}"))
                    //     spawner.TriggerColorBurst(i);
                }
                GUI.backgroundColor = Color.white;
            }
        }

        if (!Application.isPlaying)
            EditorGUILayout.HelpBox("버스트 버튼은 플레이 모드에서 활성화됩니다.", MessageType.Info);
    }
}
#endif

[System.Serializable]
public class FreeBallPlacement
{
    public Vector3 Position = Vector3.zero;
    [Tooltip("-1 이면 랜덤 색상")]
    public int ColorIndex = -1;
    [Tooltip("0 이면 랜덤 속도")]
    public float Speed = 0f;
    public float VelocityZ = 0f;

    [Header("Direction")]
    [Tooltip("false면 완전 랜덤 방향")]
    public bool OverrideAngle = false;
    [Tooltip("OverrideAngle이 true일 때 방출 각도 (Degree, 0=오른쪽)")]
    public float AngleDeg = 0f;
}
