using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

// ================================================================
//  BallManager
//
//  역할:
//    - 공 전체 생명주기 관리 (NativeArray<BallData>)
//    - Job 스케줄링: BallMoveJob → BallBlockCollisionJob (체인)
//    - 충돌 결과를 메인 스레드에서 처리 (HP/커튼/중력은 BlockManager에 위임)
//    - GPU Instancing 렌더링 + 보간
//
//  스레드 규칙:
//    - FixedUpdate: Job 체인 완료 후 충돌 결과 처리
//    - Update:      보간 렌더링만
// ================================================================
public partial class BallManager : MonoBehaviour
{
    private enum TrailOpacityMode
    {
        AlphaOnly,
        ColorAndAlpha,
    }

    private static readonly Color[] DefaultColors = new Color[]
    {
        new Color(1f,   0.27f, 0.4f),
        new Color(0f,   0.8f,  1f),
        new Color(1f,   0.8f,  0f),
        new Color(0.27f,1f,   0.53f),
    };

    private static Color[] _runtimeBallColors = (Color[])DefaultColors.Clone();

    // ── Inspector ─────────────────────────────────────────────────
    [Header("References")]
    [SerializeField] private BlockManager _blockManager;
    [SerializeField] private BallSpawner _ballSpawner;
    [SerializeField] private Mesh _ballMesh;
    [SerializeField] private Material _ballMaterial;  // GPU Instancing 활성화 필수
    [SerializeField] private Mesh _trailMesh;
    [SerializeField] private Material _trailMaterial;

    private const int MaxBalls = 800;

    [Header("Spawn Settings")]
    [SerializeField] private float _ballRadius = 0.6f;
    [SerializeField, Range(0.1f, 1.5f)] private float _collisionRadiusScale = 0.85f;

    [Header("Simple Trail")]
    [SerializeField] private bool _enableSimpleTrail = true;
    [SerializeField, Range(0f, 1f)] private float _trailOpacity = 1f;
    [SerializeField] private TrailOpacityMode _trailOpacityMode = TrailOpacityMode.AlphaOnly;
    [SerializeField, Min(0f)] private float _trailMinSpeed = 0.2f;
    [SerializeField, Min(0.01f)] private float _trailLength = 2.5f;
    [SerializeField, Min(0.01f)] private float _trailWidth = 1.5f;
    [Tooltip("공 진행방향 정렬 후 추가로 적용할 로컬 회전(Euler). 텍스처 방향 보정용.")]
    [SerializeField] private Vector3 _trailLocalEuler = new Vector3(180, 180, 0);

    [Header("Wall Bounds")]
    [SerializeField] private Vector3 _boundsMin = new Vector3(-19, -18.3f, -1);
    [SerializeField] private Vector3 _boundsMax = new Vector3(19, 31.7f, 1);

    [Header("Spatial Hash")]
    [SerializeField, Min(1)] private int _spatialCellSize = 2;
    [SerializeField] private bool _autoSpatialGridWidth = true;
    [SerializeField, Min(0)] private int _spatialGridPaddingCells = 2;
    [SerializeField, Min(1)] private int _spatialGridWidth = 20;
    [SerializeField, Min(128)] private int _spatialHashCapacity = 1024;

    [Header("Reflect Bias")]
    [Tooltip("반사 시 타겟 블록 방향으로 편향하는 강도 (0=비활성, 0.15~0.3 권장).")]
    [SerializeField, Range(0f, 1f)] private float _reflectBiasStrength = 0.8f;
    [Tooltip("버스트 레일 탈출 후 이 반사 횟수 전까지는 타겟 바이어스를 잠가 초기 확산을 유지합니다.")]
    [SerializeField, Min(0)] private int _burstBiasStartBounce = 2;
    [Tooltip("타겟 할당 간격 (FixedUpdate 프레임 수). 값이 클수록 타겟 재탐색 빈도가 줄어듭니다.")]
    [SerializeField, Min(1)] private int _targetAssignInterval = 5;

    [Header("Wall Bounce Jitter")]
    [SerializeField] private bool _enableWallBounceJitter = true;
    [SerializeField, Min(0f)] private float _wallBounceJitterDeg = 3f;
    [SerializeField] private bool _enableAdaptiveWallJitter = true;
    [SerializeField, Min(1)] private int _adaptiveJitterStartBounce = 4;
    [SerializeField, Min(0f)] private float _adaptiveJitterStepDeg = 5f;
    [SerializeField, Min(0f)] private float _adaptiveJitterMaxExtraDeg = 15f;

    [Header("Performance")]
    [Tooltip("프레임당 ProcessPostReflectOverlaps에서 처리할 최대 반사 공 수.\n버스트 시 메인스레드 스파이크를 제한합니다.")]
    [SerializeField, Min(1)] private int _maxPostReflectChecks = 16;

    [Header("Fail Safe")]
    [Tooltip("컵에 공 1개만 오래 남아 진행이 막힐 때, 도달 가능한 타겟 블럭과 공을 강제 제거합니다.")]
    [SerializeField] private bool _enableSingleBallFailSafe = true;
    [SerializeField, Min(0.1f)] private float _singleBallFailSafeSeconds = 5f;
    // ── 색상 ──────────────────────────────────────────────────────
    public static Color[] Colors => _runtimeBallColors;
    public static int ColorCount => _runtimeBallColors != null && _runtimeBallColors.Length > 0 ? _runtimeBallColors.Length : 1;

    public bool HasRailBall => _railBallCount > 0;

    // ── NativeArray (물리 데이터) ──────────────────────────────────
    private NativeArray<BallData> _balls;
    private NativeArray<BallData> _renderSnapshot;

    // ── GPU Instancing ────────────────────────────────────────────
    private Material[] _colorMaterials;
    private Matrix4x4[][] _colorMatrices;
    private int[] _colorCounts;
    private Material[] _trailColorMaterials;
    private Matrix4x4[][] _trailColorMatrices;
    private int[] _trailColorCounts;
    private float _ballMeshNormalize;
    private float _stageBallScaleRatio = 1f;
    private Mesh _runtimeTrailMesh;

    // ── Job 핸들 ──────────────────────────────────────────────────
    private JobHandle _physicsJobHandle; // MoveJob → CollisionJob 체인
    private bool _hasPhysicsInFlight;
    private bool _isShuttingDown;

    // ── 충돌 결과 큐 ──────────────────────────────────────────────
    private NativeQueue<CollisionResult> _collisionResults;

    // ── 보간 렌더링용 이전 위치 ───────────────────────────────────
    // BallData.PrevPosition에 저장하므로 별도 NativeArray 불필요

    // ── 활성 공 수 / 슬롯 탐색 ───────────────────────────────────
    private int _railBallCount;
    private int _nextSlot;

    // ── 충돌 처리 임시 버퍼 (GC 방지 재사용) ──────────────────────
    private readonly HashSet<int> _processedBalls = new HashSet<int>();
    private readonly List<CollisionResult> _reflectList = new List<CollisionResult>(64);
    private readonly HashSet<int> _processedOverlapBlocks = new HashSet<int>(); // PostReflectOverlap 중복 방지
    // ── Spatial Hash 캐시 (ProcessPostReflectOverlaps에서 재사용) ─
    private int _cachedSpatialCellSize = 1;
    private int _cachedSpatialGridWidth = 20;
    private bool _spatialHashInitialized = false; // 최초 빌드 여부

    // ── 타겟 할당 스로틀 ─────────────────────────────────────────
    private int _targetAssignCounter = 0;

    // ── Per-ball 바이어스 강도 (컵별 남은 비율 기반) ─────────────
    private NativeArray<float> _perBallBias;
    private NativeArray<CollisionResult> _reflectNativeBuffer;

    // ── Spatial Hash (BlockManager 공유) ─────────────────────────
    private NativeParallelMultiHashMap<int, int> _spatialHash;
    private List<int>[] _aliveBlockIndicesByColor;
    private List<float3>[] _aliveBlockCentersByColor;

    // ═════════════════════════════════════════════════════════════
    void Awake()
    {
        _balls = new NativeArray<BallData>(MaxBalls, Allocator.Persistent);
        _renderSnapshot = new NativeArray<BallData>(MaxBalls, Allocator.Persistent);
        _perBallBias = new NativeArray<float>(MaxBalls, Allocator.Persistent);
        _collisionResults = new NativeQueue<CollisionResult>(Allocator.Persistent);
        _reflectNativeBuffer = new NativeArray<CollisionResult>(Mathf.Max(64, MaxBalls), Allocator.Persistent);
        _spatialHash = new NativeParallelMultiHashMap<int, int>(
            Mathf.Max(128, _spatialHashCapacity), Allocator.Persistent);
        _runtimeTrailMesh = CreateDefaultTrailMesh();

        RebuildColorRenderingResources();
        EnsureTargetColorCaches();

        Vector3 meshSize = _ballMesh.bounds.size;
        float maxExtent = Mathf.Max(meshSize.x, Mathf.Max(meshSize.y, meshSize.z));
        _ballMeshNormalize = maxExtent > 0f ? 1f / maxExtent : 1f;
    }

    void OnDestroy()
    {
        _isShuttingDown = true;

        if (_hasPhysicsInFlight)
            _physicsJobHandle.Complete();

        _hasPhysicsInFlight = false;

        if (_balls.IsCreated) _balls.Dispose();
        if (_renderSnapshot.IsCreated) _renderSnapshot.Dispose();
        if (_perBallBias.IsCreated) _perBallBias.Dispose();
        if (_collisionResults.IsCreated) _collisionResults.Dispose();
        if (_reflectNativeBuffer.IsCreated) _reflectNativeBuffer.Dispose();
        if (_spatialHash.IsCreated) _spatialHash.Dispose();

        if (_colorMaterials != null)
            foreach (var mat in _colorMaterials)
                if (mat != null) Destroy(mat);

        if (_trailColorMaterials != null)
            foreach (var mat in _trailColorMaterials)
                if (mat != null) Destroy(mat);

        if (_runtimeTrailMesh != null)
            Destroy(_runtimeTrailMesh);
    }

    void OnValidate()
    {
        _trailOpacity = Mathf.Clamp01(_trailOpacity);
        RefreshTrailMaterialColors();
    }

    public void ApplyStagePalette(StageData stage)
    {
        _stageBallScaleRatio = stage != null ? Mathf.Max(0.1f, stage.BallScaleRatio) : 1f;

        if (stage == null || stage.ColorPalette == null || stage.ColorPalette.Count == 0)
        {
            _runtimeBallColors = (Color[])DefaultColors.Clone();
        }
        else
        {
            _runtimeBallColors = new Color[stage.ColorPalette.Count];
            for (int i = 0; i < stage.ColorPalette.Count; i++)
                _runtimeBallColors[i] = stage.ColorPalette[i].BallColor;
        }

        RebuildColorRenderingResources();
        EnsureTargetColorCaches();
        MarkFailSafeBreakableCacheDirty();
    }

    // ═════════════════════════════════════════════════════════════
    //  FIXED UPDATE — Job 체인 + 충돌 결과 처리
    // ═════════════════════════════════════════════════════════════
    void FixedUpdate()
    {
        if (_isShuttingDown) return;

        // BlocksNative가 준비되지 않았으면 스킵 (LoadStage 전)
        if (!_blockManager.BlocksNative.IsCreated) return;

        // N-1 프레임에 스케줄한 Job을 여기서 완료하고 결과 처리
        CompletePhysicsForMainThreadWrites();

        bool spatialHashDirty = !_spatialHashInitialized || _blockManager.IsSpatialHashDirty;
        if (spatialHashDirty)
            MarkFailSafeBreakableCacheDirty();

        // 레일 공 경로 처리 (메인 스레드)
        ProcessRailBalls();
        UpdateFailSafeNavigations();
        ProcessSingleBallFailSafe(Time.fixedDeltaTime);

        // Spatial Hash 갱신 — 블록 상태가 변경된 경우만 재구축
        int spatialCellSize = Mathf.Max(1, _spatialCellSize);
        int spatialGridWidth = ResolveSpatialGridWidth(spatialCellSize);
        _cachedSpatialCellSize = spatialCellSize;
        _cachedSpatialGridWidth = spatialGridWidth;
        if (spatialHashDirty)
        {
            EnsureSpatialHashCapacity(Mathf.Max(_spatialHashCapacity, _blockManager.BlocksNative.Length * 4));
            _blockManager.RebuildSpatialHash(ref _spatialHash, spatialCellSize, spatialGridWidth);
            _spatialHashInitialized = true;
        }

        // ── Job 체인: MoveJob → CollisionJob 순서 의존성으로 연결 ──
        var moveJob = new BallMoveJob
        {
            Balls = _balls,
            Bounds = GetWallBounds(),
            FixedDeltaTime = Time.fixedDeltaTime,
            EnableWallBounceJitter = _enableWallBounceJitter,
            BaseWallBounceJitterRad = _wallBounceJitterDeg * Mathf.Deg2Rad,
            EnableAdaptiveWallJitter = _enableAdaptiveWallJitter,
            AdaptiveJitterStartBounce = Mathf.Max(1, _adaptiveJitterStartBounce),
            AdaptiveJitterStepRad = _adaptiveJitterStepDeg * Mathf.Deg2Rad,
            AdaptiveJitterMaxExtraRad = _adaptiveJitterMaxExtraDeg * Mathf.Deg2Rad,
            Blocks = _blockManager.BlocksNative,
            PerBallBias = _perBallBias,
            SpatialHash = _spatialHash,
            SpatialCellSize = spatialCellSize,
            SpatialGridWidth = spatialGridWidth,
        };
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
    }

    // ═════════════════════════════════════════════════════════════
    //  UPDATE — 보간 렌더링
    // ═════════════════════════════════════════════════════════════
    void Update()
    {
        if (_isShuttingDown || !_renderSnapshot.IsCreated) return;

        // Runtime inspector changes do not reliably rebuild the instanced trail materials,
        // so keep the small trail material set in sync before drawing.
        RefreshTrailMaterialColors();

        // 렌더는 물리 스냅샷으로만 수행 (Job 실행 중 _balls 직접 접근 금지)
        float alpha = Time.fixedDeltaTime > 0f
            ? Mathf.Clamp01(Time.time % Time.fixedDeltaTime / Time.fixedDeltaTime)
            : 1f;
        Mesh activeTrailMesh = _trailMesh != null ? _trailMesh : _runtimeTrailMesh;
        bool canRenderTrail = _enableSimpleTrail
                              && _trailOpacity > 0.0001f
                              && activeTrailMesh != null
                              && _trailMaterial != null;

        int colorCount = ColorCount;
        for (int c = 0; c < colorCount; c++)
        {
            _colorCounts[c] = 0;
            if (canRenderTrail)
                _trailColorCounts[c] = 0;
        }

        for (int i = 0; i < MaxBalls; i++)
        {
            BallData b = _renderSnapshot[i];
            if (!b.IsAlive) continue;

            float3 renderPos = math.lerp(b.PrevPosition, b.Position, alpha);
            int ci = ClampColorIndex(b.ColorIndex);

            _colorMatrices[ci][_colorCounts[ci]++] = Matrix4x4.TRS(
                new Vector3(renderPos.x, renderPos.y, renderPos.z),
                Quaternion.identity,
                Vector3.one * (b.Radius * 2f * _ballMeshNormalize)
            );

            if (!canRenderTrail) continue;
            if (b.IsRailBall && b.TargetCupIndex >= 0) continue; // Burst 레일 구간에서는 트레일 숨김

            float speed = math.length(b.Velocity);
            if (speed < _trailMinSpeed) continue;

            float3 dir = math.normalizesafe(b.Velocity, new float3(1f, 0f, 0f));
            Vector3 dirVec = new Vector3(dir.x, dir.y, 0f);
            if (dirVec.sqrMagnitude < 0.000001f)
                dirVec = Vector3.right;
            dirVec.Normalize();
            float scaledTrailLength = _trailLength * _stageBallScaleRatio;
            float scaledTrailWidth = _trailWidth * _stageBallScaleRatio;
            Vector3 trailCenter = new Vector3(renderPos.x, renderPos.y, renderPos.z) - dirVec * (scaledTrailLength * 0.5f);
            float trailAngleDeg = Mathf.Atan2(dirVec.y, dirVec.x) * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.AngleAxis(trailAngleDeg, Vector3.forward) * Quaternion.Euler(_trailLocalEuler);

            _trailColorMatrices[ci][_trailColorCounts[ci]++] = Matrix4x4.TRS(
                trailCenter,
                rot,
                new Vector3(scaledTrailLength, scaledTrailWidth, scaledTrailWidth)
            );
        }

        for (int c = 0; c < colorCount; c++)
        {
            if (_colorCounts[c] <= 0) continue;
            Graphics.DrawMeshInstanced(
                _ballMesh, 0, _colorMaterials[c],
                _colorMatrices[c], _colorCounts[c]
            );
        }

        if (!canRenderTrail) return;

        for (int c = 0; c < colorCount; c++)
        {
            if (_trailColorMaterials[c] == null || _trailColorCounts[c] <= 0) continue;
            Graphics.DrawMeshInstanced(
                activeTrailMesh, 0, _trailColorMaterials[c],
                _trailColorMatrices[c], _trailColorCounts[c]
            );
        }
    }

    // ═════════════════════════════════════════════════════════════
    //  충돌 결과 처리 (메인 스레드)
    // ═════════════════════════════════════════════════════════════
    void ProcessCollisionResults()
    {
        if (_isShuttingDown) return;
        if (!_collisionResults.IsCreated || !_balls.IsCreated) return;
        if (_blockManager == null || !_blockManager.BlocksNative.IsCreated) return;

        _processedBalls.Clear();
        _reflectList.Clear();
        bool needsImmediateTargetRefresh = false; // ← 추가

        while (_collisionResults.TryDequeue(out CollisionResult result))
        {
            if (!_processedBalls.Add(result.BallIndex)) continue;
            if (!_balls[result.BallIndex].IsAlive) continue;
            if (!_blockManager.IsBlockAlive(result.BlockIndex)) continue;

            BallData hitBall = _balls[result.BallIndex];
            bool isFailSafeFinalHit = hitBall.IsFailSafeNavigating &&
                                      hitBall.IsFailSafeFinalApproach &&
                                      hitBall.FailSafeTargetBlockIndex == result.BlockIndex;
            bool canDamage = _blockManager.CanBallDamageBlock(result.BlockIndex, hitBall.ColorIndex);
            if (canDamage)
            {
                bool consumeBall = _blockManager.ShouldConsumeBallOnHit(result.BlockIndex);
                _blockManager.HandleNormalHit(result.BlockIndex, hitBall.ColorIndex);

                if (consumeBall)
                    KillBall(result.BallIndex);
                else
                    _reflectList.Add(result);
            }
            else
            {
                _blockManager.NotifyBlockHitNoDamage(result.BlockIndex);
                _reflectList.Add(result);

                if (_blockManager.IsWoodBlock(result.BlockIndex))
                {
                    BallData b = _balls[result.BallIndex];
                    b.TargetBlockIndex = -1;
                    _balls[result.BallIndex] = b;
                    needsImmediateTargetRefresh = true;
                }
            }

            if (isFailSafeFinalHit)
                HandleFailSafeCollisionResolved(result.BallIndex, hitBall.TargetCupIndex);
        }

        // 반사 Job
        int reflectCount = _reflectList.Count;
        if (reflectCount > 0)
        {
            EnsureReflectBufferCapacity(reflectCount);
            for (int i = 0; i < reflectCount; i++)
                _reflectNativeBuffer[i] = _reflectList[i];

            var reflectJob = new BallReflectJob
            {
                Balls = _balls,
                Blocks = _blockManager.BlocksNative,
                ReflectList = _reflectNativeBuffer.GetSubArray(0, reflectCount),
                PerBallBias = _perBallBias,
                SpatialHash = _spatialHash,
                SpatialCellSize = _cachedSpatialCellSize,
                SpatialGridWidth = _cachedSpatialGridWidth,
                EnableReflectBounceJitter = _enableWallBounceJitter,
                BaseReflectBounceJitterRad = _wallBounceJitterDeg * Mathf.Deg2Rad,
                EnableAdaptiveReflectJitter = _enableAdaptiveWallJitter,
                AdaptiveReflectJitterStartBounce = Mathf.Max(1, _adaptiveJitterStartBounce),
                AdaptiveReflectJitterStepRad = _adaptiveJitterStepDeg * Mathf.Deg2Rad,
                AdaptiveReflectJitterMaxExtraRad = _adaptiveJitterMaxExtraDeg * Mathf.Deg2Rad,
            };
            reflectJob.Schedule(reflectCount, 8).Complete();

            ProcessPostReflectOverlaps();
        }

        // ← 추가: Wood 충돌 후 즉시 타겟 재할당
        if (needsImmediateTargetRefresh)
        {
            AssignTargets();
            _targetAssignCounter = 0;
        }
    }

    void ProcessPostReflectOverlaps()
    {
        var blocks = _blockManager.BlocksNative;
        if (!blocks.IsCreated || blocks.Length == 0) return;
        if (!_spatialHash.IsCreated) return;

        // 버스트 스파이크 방지: 프레임당 처리 수를 _maxPostReflectChecks로 제한
        int overlapLimit = Mathf.Min(_reflectList.Count, _maxPostReflectChecks);
        for (int ri = 0; ri < overlapLimit; ri++)
        {
            int ballIdx = _reflectList[ri].BallIndex;
            BallData b = _balls[ballIdx];
            if (!b.IsAlive) continue;
            float collisionRadius = b.CollisionRadius > 0f ? b.CollisionRadius : b.Radius;

            // SpatialHash로 인접 셀만 조회 — O(blocks) 브루트포스 → O(셀당 평균 블럭 수)
            int bestBlockIdx = -1;
            float bestDistSq = float.MaxValue;
            int skipBlockIdx = _reflectList[ri].BlockIndex;
            float3 velDir = math.normalizesafe(b.Velocity, float3.zero);

            _processedOverlapBlocks.Clear();
            int ox0 = (int)math.floor((b.Position.x - collisionRadius) / _cachedSpatialCellSize);
            int ox1 = (int)math.floor((b.Position.x + collisionRadius) / _cachedSpatialCellSize);
            int oy0 = (int)math.floor((b.Position.y - collisionRadius) / _cachedSpatialCellSize);
            int oy1 = (int)math.floor((b.Position.y + collisionRadius) / _cachedSpatialCellSize);

            for (int cx = ox0; cx <= ox1; cx++)
            {
                for (int cy = oy0; cy <= oy1; cy++)
                {
                    int key = cx + cy * _cachedSpatialGridWidth;
                    if (!_spatialHash.TryGetFirstValue(key, out int bi,
                            out NativeParallelMultiHashMapIterator<int> it)) continue;
                    do
                    {
                        if (bi == skipBlockIdx || !_processedOverlapBlocks.Add(bi)) continue;

                        BlockData blk = blocks[bi];
                        if (!blk.IsAlive || blk.IsCoveredByStone) continue;

                        // 반사 후 2차 검사에서는 "진행 방향 앞쪽" 블럭만 후보로 인정.
                        // 고속/밀집 상황에서 뒤쪽(가려진) 블럭이 잘못 선택되는 것을 방지한다.
                        if (math.lengthsq(velDir) > 0.000001f)
                        {
                            float3 blockCenter = (blk.Min + blk.Max) * 0.5f;
                            if (math.dot(velDir, blockCenter - b.Position) <= 0f)
                                continue;
                        }

                        float3 closest = math.clamp(b.Position, blk.Min, blk.Max);
                        float distSq = math.lengthsq(b.Position - closest);
                        if (distSq < collisionRadius * collisionRadius && distSq < bestDistSq)
                        {
                            bestDistSq = distSq;
                            bestBlockIdx = bi;
                        }
                    }
                    while (_spatialHash.TryGetNextValue(out bi, ref it));
                }
            }

            if (bestBlockIdx < 0) continue;
            if (!_blockManager.IsBlockAlive(bestBlockIdx)) continue;

            // 공을 블럭 밖으로 밀어내고 속도를 반사 (관통 방지)
            BlockData bestBlk = blocks[bestBlockIdx];
            float3 closestPt = math.clamp(b.Position, bestBlk.Min, bestBlk.Max);
            float3 diff = b.Position - closestPt;
            float3 normal;
            if (math.lengthsq(diff) > 0.0001f)
            {
                normal = math.normalize(diff);
                b.Position = closestPt + normal * (collisionRadius + 0.001f);
            }
            else
            {
                // 공 중심이 블럭 내부: 최소 침투 축으로 탈출
                float3 center = (bestBlk.Min + bestBlk.Max) * 0.5f;
                float3 halfSize = (bestBlk.Max - bestBlk.Min) * 0.5f;
                float3 offset = b.Position - center;
                float overlapX = halfSize.x - math.abs(offset.x);
                float overlapY = halfSize.y - math.abs(offset.y);
                if (overlapX < overlapY)
                {
                    normal = new float3(math.sign(offset.x), 0, 0);
                    b.Position.x = (offset.x >= 0f ? bestBlk.Max.x : bestBlk.Min.x) + normal.x * (collisionRadius + 0.001f);
                }
                else
                {
                    normal = new float3(0, math.sign(offset.y), 0);
                    b.Position.y = (offset.y >= 0f ? bestBlk.Max.y : bestBlk.Min.y) + normal.y * (collisionRadius + 0.001f);
                }
                if (math.lengthsq(normal) < 0.5f)
                    normal = new float3(0, 1, 0);
            }

            float vDotN = math.dot(b.Velocity, normal);
            if (vDotN < 0f)
                b.Velocity -= 2f * vDotN * normal;

            // PostReflectOverlap는 "관통/겹침 방지용 물리 보정"만 수행한다.
            // 실제 데미지/파괴 판정은 1차 Sweep 충돌(Job 결과)에서만 처리해
            // 고속/밀집 상황에서 의도치 않은 중간 블럭 파괴를 방지한다.
            _balls[ballIdx] = b;
        }
    }

    // ═════════════════════════════════════════════════════════════
    //  레일 공 처리 (메인 스레드)
    // ═════════════════════════════════════════════════════════════
    void ProcessRailBalls()
    {
        float rampTime = _ballSpawner.SpeedRampTime;
        float speedMin = _ballSpawner.RailSpeedMin;
        float speedMax = _ballSpawner.RailSpeed;
        float dt = Time.fixedDeltaTime;
        bool needsImmediateTargetRefresh = false;

        for (int i = 0; i < MaxBalls; i++)
        {
            BallData b = _balls[i];
            if (!b.IsAlive || !b.IsRailBall) continue;

            // StartDelay 동안은 이동하지 않지만, 슬롯(컨베이어)이 움직이면 레일 시작 월드 좌표도 바뀐다.
            // 스폰 시점 좌표에 남지 않도록 매 프레임 스폰 공식으로 위치·방향을 맞춘다.
            if (b.StartDelay > 0.0001f && b.RailSegment == 0)
            {
                float speed = b.RailSpawnSpeed > 0.0001f ? b.RailSpawnSpeed : _ballSpawner.RailSpeed;
                bool useBurstDir = b.TargetCupIndex >= 0;
                if (_ballSpawner.TryGetRailSpawnPoseForSlot(
                        b.RailIndex,
                        b.RailSpawnLaneOffset,
                        b.RailSpawnVerticalOffset,
                        useBurstDir,
                        speed,
                        out float3 pos,
                        out float3 vel))
                {
                    b.Position = pos;
                    b.PrevPosition = pos;
                    b.Velocity = vel;
                    b.RailSegmentDistance = 0f;
                }
                _balls[i] = b;
                continue;
            }

            // 시간 기반 속도 램프: SpeedRampTime 동안 Min → Max로 선형 증가
            float rampT = rampTime > 0f ? Mathf.Clamp01(b.RailElapsedTime / rampTime) : 1f;
            float targetSpeed = Mathf.Lerp(speedMin, speedMax, rampT);
            bool useBurstDirOnFirstSegment = b.TargetCupIndex >= 0;
            float remainingDistance = targetSpeed * dt;
            float3 fallbackDir = math.normalizesafe(b.Velocity, new float3(1f, 0f, 0f));
            bool finishedRail = false;

            while (!finishedRail)
            {
                if (!_ballSpawner.TryGetRailSegmentPoseForBall(
                        b.RailIndex,
                        b.RailSegment,
                        b.RailSpawnLaneOffset,
                        b.RailSpawnVerticalOffset,
                        useBurstDirOnFirstSegment,
                        out Vector3 segStart,
                        out Vector3 segEnd))
                {
                    b.IsRailBall = false;
                    _railBallCount--;
                    finishedRail = true;
                    break;
                }

                Vector3 seg = segEnd - segStart;
                float segLen = seg.magnitude;
                if (segLen < 0.0001f)
                {
                    b.RailSegment++;
                    b.RailSegmentDistance = 0f;
                    continue;
                }

                Vector3 dir = seg / segLen;
                fallbackDir = new float3(dir.x, dir.y, dir.z);

                float distanceOnSegment = Mathf.Clamp(b.RailSegmentDistance, 0f, segLen);
                float distanceToEnd = segLen - distanceOnSegment;

                if (remainingDistance < distanceToEnd)
                {
                    distanceOnSegment += remainingDistance;
                    float t = distanceOnSegment / segLen;
                    Vector3 pos = Vector3.LerpUnclamped(segStart, segEnd, t);

                    b.RailSegmentDistance = distanceOnSegment;
                    b.Position = new float3(pos.x, pos.y, pos.z);
                    b.Velocity = fallbackDir * targetSpeed;

                    if (b.RailSegment >= _ballSpawner.BurstZAlignSegment)
                    {
                        b.Position.z = 0f;
                        b.Velocity.z = 0f;
                    }

                    break;
                }

                remainingDistance -= distanceToEnd;
                b.RailSegment++;
                b.RailSegmentDistance = 0f;

                if (!_ballSpawner.TryGetRailSegmentPoseForBall(
                        b.RailIndex,
                        b.RailSegment,
                        b.RailSpawnLaneOffset,
                        b.RailSpawnVerticalOffset,
                        useBurstDirOnFirstSegment,
                        out _,
                        out _))
                {
                    Vector3 exitPos = segEnd + dir * remainingDistance;
                    Vector3 exitOffset = _ballSpawner.GetRailExitPositionOffset(b.RailIndex);
                    exitPos += exitOffset;
                    b.Position = new float3(exitPos.x, exitPos.y, exitPos.z);

                    if (b.TargetCupIndex >= 0)
                    {
                        float initialSpeed = _ballSpawner.ResolveBurstExitSpeed();
                        float3 spreadDir = _ballSpawner.ApplyBurstSpreadDirection(fallbackDir);
                        spreadDir = math.normalizesafe(spreadDir, fallbackDir);
                        b.Velocity = spreadDir * initialSpeed;
                        b.IsBurstFreeBall = true;
                        b.BurstNormalSpeed = speedMax;
                        b.BurstInitialSpeed = initialSpeed;
                        float dMin = _ballSpawner.BurstEaseDurationMin;
                        float dMax = _ballSpawner.BurstEaseDurationMax;
                        b.BurstEaseDuration = Mathf.Max(0.0001f, UnityEngine.Random.Range(Mathf.Min(dMin, dMax), Mathf.Max(dMin, dMax)));
                        b.BurstEaseTimer = 0f;
                        b.BurstEaseUseInSin = UnityEngine.Random.value < 0.5f ? (byte)1 : (byte)0;
                        b.TargetBlockIndex = -1;
                        needsImmediateTargetRefresh = true;
                    }
                    else
                    {
                        b.Velocity = fallbackDir * targetSpeed;
                    }

                    b.IsRailBall = false;
                    _railBallCount--;
                    finishedRail = true;
                }
            }

            _balls[i] = b;
        }

        if (needsImmediateTargetRefresh)
        {
            AssignTargets();
            _targetAssignCounter = 0;
        }
    }

    // ═════════════════════════════════════════════════════════════
    //  스폰 API (BallSpawner에서 호출)
    // ═════════════════════════════════════════════════════════════
    public void RequestSpawnRailBall(
        float3 position,
        float3 velocity,
        int colorIndex,
        int railSegment = 0,
        int railIndex = 0,
        float startDelay = 0f,
        int targetCupIndex = -1,
        float railLaneOffset = 0f,
        float railVerticalOffset = 0f)
    {
        CompletePhysicsForMainThreadWrites();

        int slot = FindFreeSlot();
        if (slot < 0) return;

        float visualRadius = _ballRadius * _stageBallScaleRatio;
        float collisionRadius = Mathf.Max(0.01f, visualRadius * _collisionRadiusScale);
        float spawnSpeed = math.length(velocity);
        _balls[slot] = new BallData
        {
            Position = position,
            PrevPosition = position,
            Velocity = velocity,
            Radius = visualRadius,
            CollisionRadius = collisionRadius,
            ColorIndex = ClampColorIndex(colorIndex),
            IsAlive = true,
            IsRailBall = true,
            RailIndex = railIndex,
            RailSegment = railSegment,
            RailSegmentDistance = 0f,
            WallBounceCount = 0,
            StartDelay = Mathf.Max(0f, startDelay),
            TargetCupIndex = targetCupIndex,
            TargetBlockIndex = -1,
            FailSafeTargetBlockIndex = -1,
            RailSpawnLaneOffset = railLaneOffset,
            RailSpawnVerticalOffset = railVerticalOffset,
            RailSpawnSpeed = spawnSpeed,
        };
        _railBallCount++;
        CopyRenderSnapshot();
    }

    public void RequestSpawnFreeBall(float3 position, float3 velocity, int colorIndex)
    {
        RequestSpawnFreeBall(position, velocity, colorIndex, false, 0f);
    }

    public void RequestSpawnFreeBall(float3 position, float3 velocity, int colorIndex, bool isBurstFreeBall, float burstNormalSpeed, int targetCupIndex)
    {
        RequestSpawnFreeBallInternal(position, velocity, colorIndex, isBurstFreeBall, burstNormalSpeed, targetCupIndex);
    }

    public void RequestSpawnFreeBall(float3 position, float3 velocity, int colorIndex, bool isBurstFreeBall, float burstNormalSpeed)
    {
        RequestSpawnFreeBallInternal(position, velocity, colorIndex, isBurstFreeBall, burstNormalSpeed, -1);
    }

    void RequestSpawnFreeBallInternal(float3 position, float3 velocity, int colorIndex, bool isBurstFreeBall, float burstNormalSpeed, int targetCupIndex)
    {
        CompletePhysicsForMainThreadWrites();

        int slot = FindFreeSlot();
        if (slot < 0) return;

        float visualRadius = _ballRadius * _stageBallScaleRatio;
        float collisionRadius = Mathf.Max(0.01f, visualRadius * _collisionRadiusScale);
        _balls[slot] = new BallData
        {
            Position = position,
            PrevPosition = position,
            Velocity = velocity,
            Radius = visualRadius,
            CollisionRadius = collisionRadius,
            ColorIndex = ClampColorIndex(colorIndex),
            IsAlive = true,
            IsRailBall = false,
            WallBounceCount = 0,
            TargetCupIndex = targetCupIndex,
            TargetBlockIndex = -1,
            FailSafeTargetBlockIndex = -1,
            IsBurstFreeBall = isBurstFreeBall,
            BurstNormalSpeed = burstNormalSpeed,
        };
        CopyRenderSnapshot();
    }

    public Mesh GetBallMesh()
    {
        return _ballMesh;
    }

    public Material CreateRuntimeBallMaterialInstance(int colorIndex)
    {
        if (_ballMaterial == null) return null;

        int clampedColorIndex = ClampColorIndex(colorIndex);
        Material mat = new Material(_ballMaterial);
        Color color = Colors[clampedColorIndex];
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.enableInstancing = true;
        return mat;
    }

    // ═════════════════════════════════════════════════════════════
    //  내부 유틸
    // ═════════════════════════════════════════════════════════════
    void KillBall(int index)
    {
        ClearFailSafeNavigation(index, false);

        BallData b = _balls[index];
        if (b.IsRailBall) _railBallCount--;
        b.IsAlive = false;
        _balls[index] = b;

        int cupIndex = b.TargetCupIndex;
        if (cupIndex >= 0)
            _ballSpawner.NotifyBallRemoved(cupIndex);
    }

    public int KillBallsByTargetCupIndices(HashSet<int> targetCupIndices)
    {
        if (targetCupIndices == null || targetCupIndices.Count == 0)
            return 0;

        CompletePendingPhysics();

        int killed = 0;
        for (int i = 0; i < MaxBalls; i++)
        {
            BallData b = _balls[i];
            if (!b.IsAlive) continue;
            if (b.TargetCupIndex < 0 || !targetCupIndices.Contains(b.TargetCupIndex)) continue;

            ClearFailSafeNavigation(i, false);
            if (b.IsRailBall) _railBallCount--;
            b.IsAlive = false;
            _balls[i] = b;
            killed++;
        }

        if (killed > 0)
            CopyRenderSnapshot();

        return killed;
    }


    //스테이지 전환시, isAlive 공들 전부 삭제
    public void KillAllBalls()
    {
        CompletePendingPhysics();
        for (int i = 0; i < MaxBalls; i++)
        {
            BallData b = _balls[i];
            if (!b.IsAlive) continue;
            ClearFailSafeNavigation(i, false);
            if (b.IsRailBall) _railBallCount--;
            b.IsAlive = false;
            _balls[i] = b;
            if (b.TargetCupIndex >= 0)
                _ballSpawner.NotifyBallRemoved(b.TargetCupIndex);
        }
        CopyRenderSnapshot();
    }

    int FindFreeSlot()
    {
        for (int i = 0; i < MaxBalls; i++)
        {
            int idx = (_nextSlot + i) % MaxBalls;
            if (!_balls[idx].IsAlive)
            {
                _nextSlot = (idx + 1) % MaxBalls;
                return idx;
            }
        }
        return -1;
    }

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


    /// <summary>
    /// BlockManager 등 외부 시스템이 BlocksNative를 쓰기 전에 호출.
    /// 진행 중인 물리 Job을 안전하게 완료하고 충돌 결과를 반영한다.
    /// </summary>
    public void CompletePendingPhysics()
    {
        if (_isShuttingDown) return;
        CompletePhysicsForMainThreadWrites();
    }

    public bool HasPendingRailStartDelayAtSegmentZero(int railIndex)
    {
        if (!_renderSnapshot.IsCreated) return false;

        for (int i = 0; i < MaxBalls; i++)
        {
            BallData b = _renderSnapshot[i];
            if (!b.IsAlive || !b.IsRailBall) continue;
            if (b.RailIndex != railIndex) continue;
            if (b.RailSegment != 0) continue;
            if (b.StartDelay > 0.0001f) return true;
        }

        return false;
    }

    void CopyRenderSnapshot()
    {
        if (!_balls.IsCreated || !_renderSnapshot.IsCreated) return;
        NativeArray<BallData>.Copy(_balls, _renderSnapshot, _balls.Length);
    }

    int ResolveSpatialGridWidth(int cellSize)
    {
        if (!_autoSpatialGridWidth)
            return Mathf.Max(1, _spatialGridWidth);

        float width = Mathf.Abs(_boundsMax.x - _boundsMin.x);
        int cellsAcross = Mathf.Max(1, Mathf.CeilToInt(width / cellSize));
        return cellsAcross + _spatialGridPaddingCells * 2;
    }

    void EnsureSpatialHashCapacity(int requiredCapacity)
    {
        if (!_spatialHash.IsCreated) return;

        int clamped = Mathf.Max(128, requiredCapacity);
        if (_spatialHash.Capacity < clamped)
            _spatialHash.Capacity = clamped;
    }

    WallBounds GetWallBounds() => new WallBounds
    {
        MinX = _boundsMin.x,
        MaxX = _boundsMax.x,
        MinY = _boundsMin.y,
        MaxY = _boundsMax.y,
        MinZ = _boundsMin.z,
        MaxZ = _boundsMax.z,
    };

    public Vector3 BoundsMin => _boundsMin;
    public Vector3 BoundsMax => _boundsMax;

    public static int ClampColorIndex(int colorIndex)
    {
        return Mathf.Clamp(colorIndex, 0, ColorCount - 1);
    }

    private void RebuildColorRenderingResources()
    {
        if (_colorMaterials != null)
        {
            foreach (var mat in _colorMaterials)
                if (mat != null) Destroy(mat);
        }

        if (_trailColorMaterials != null)
        {
            foreach (var mat in _trailColorMaterials)
                if (mat != null) Destroy(mat);
        }

        int colorCount = ColorCount;
        _colorMaterials = new Material[colorCount];
        _colorMatrices = new Matrix4x4[colorCount][];
        _colorCounts = new int[colorCount];
        _trailColorMaterials = new Material[colorCount];
        _trailColorMatrices = new Matrix4x4[colorCount][];
        _trailColorCounts = new int[colorCount];

        for (int i = 0; i < colorCount; i++)
        {
            Color c = Colors[i];
            _colorMaterials[i] = new Material(_ballMaterial);
            _colorMaterials[i].SetColor("_BaseColor", c);
            _colorMaterials[i].SetColor("_Color", c);
            _colorMaterials[i].enableInstancing = true;
            _colorMatrices[i] = new Matrix4x4[MaxBalls];

            if (_trailMaterial != null)
            {
                _trailColorMaterials[i] = new Material(_trailMaterial);
                _trailColorMaterials[i].enableInstancing = true;
                ApplyTrailMaterialColor(_trailColorMaterials[i], c);
            }

            _trailColorMatrices[i] = new Matrix4x4[MaxBalls];
        }
    }

    private void RefreshTrailMaterialColors()
    {
        if (_trailColorMaterials == null) return;

        int colorCount = Mathf.Min(ColorCount, _trailColorMaterials.Length);
        for (int i = 0; i < colorCount; i++)
        {
            Material trailMat = _trailColorMaterials[i];
            if (trailMat == null) continue;

            ApplyTrailMaterialColor(trailMat, Color.white);
        }
    }

    private void ApplyTrailMaterialColor(Material material, Color color)
    {
        if (material == null) return;

        float opacity = Mathf.Clamp01(_trailOpacity);
        if (_trailOpacityMode == TrailOpacityMode.ColorAndAlpha)
        {
            color.r *= opacity;
            color.g *= opacity;
            color.b *= opacity;
            color.a *= opacity;
        }
        else
        {
            color.a = opacity;
        }

        material.color = color;
        material.SetColor("_BaseColor", color);
        material.SetColor("_Color", color);
    }

    Mesh CreateDefaultTrailMesh()
    {
        // 로컬 +X가 진행 방향인 단순 삼각형.
        // 텍스처 방향이 다르면 _trailLocalEuler로 보정.
        var mesh = new Mesh
        {
            name = "Runtime_TrailTriangle"
        };

        mesh.vertices = new[]
        {
            new Vector3( 0.5f,  0f, 0f), // tip
            new Vector3(-0.5f,  0.5f, 0f),
            new Vector3(-0.5f, -0.5f, 0f),
        };

        mesh.uv = new[]
        {
            new Vector2(1f, 0.5f),
            new Vector2(0f, 1f),
            new Vector2(0f, 0f),
        };

        mesh.triangles = new[] { 0, 1, 2 };
        mesh.normals = new[]
        {
            Vector3.forward,
            Vector3.forward,
            Vector3.forward,
        };
        mesh.RecalculateBounds();
        return mesh;
    }


    // ── 디버그 기즈모 ─────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(
            (_boundsMin + _boundsMax) * 0.5f,
            _boundsMax - _boundsMin
        );
    }
}
