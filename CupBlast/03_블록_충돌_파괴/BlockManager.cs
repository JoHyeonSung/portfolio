using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using DG.Tweening;
using CupBlast;
using System;
using System.Linq;

// ================================================================
//  BlockManager
//
//  역할:
//    - NativeArray<BlockData> 소유 (BallPhysicsJob이 ReadOnly로 접근)
//    - 스테이지 로드 (LoadStage)
//    - HP 블럭 그룹 관리 (HpBlockGroup)
//    - 커튼 상태 관리 (CurtainState)
//    - GPU Instancing 렌더링
//
//  스레드 규칙:
//    - NativeArray 쓰기: 메인 스레드에서 Job.Complete() 이후에만
//    - HP / 커튼: 전부 메인 스레드 전용
// ================================================================
public partial class BlockManager : MonoBehaviour
{
    // ── Inspector ────────────────────────────────────────────────
    [Header("Rendering")]
    [SerializeField] private Mesh _blockMesh;
    [SerializeField] private Material _blockMaterial;       // GPU Instancing 활성화 필수
    [SerializeField] private Vector3 _blockMeshRotation;   // FBX 초기 회전 보정

    [Header("Normal block V variation (HSV)")]
    [Tooltip("켜면 일반 블럭 일부에 팔레트 색의 HSV V만 배율을 달리해 서로 구분되게 합니다.")]
    [SerializeField] private bool _normalBlockVisualVVariationEnabled = true;
    [Tooltip("일반 블럭 중 이 비율만 V 변형 적용 (0~1).")]
    [SerializeField, Range(0f, 1f)] private float _normalBlockVisualVVariationFraction = 0.4f;
    [Tooltip("V 배율 범위의 반폭. 예: 0.12 → 대략 0.88~1.12배.")]
    [SerializeField, Range(0.02f, 0.35f)] private float _normalBlockVisualVStrength = 0.12f;

    [Header("Stage")]
    [SerializeField] private StageData _initialStage;       // 자동 로드할 스테이지 (없으면 수동 호출)

    private StageData _currentStage;

    [SerializeField] private BallManager _ballManager;

    [Header("Layout Alignment")]
    [Tooltip("활성화하면 스테이지 로드 시 블럭 그리드를 바운스 영역 중앙으로 자동 정렬")]
    [SerializeField] private bool _alignGridToBounceBottomCenter = true;
    [Tooltip("셀 XY 크기의 기준값. 바운스 영역/그리드 비율에 따라 자동 확대/축소되며, CellScaleRatio의 기준으로 사용됨.")]
    [SerializeField] private float _baseCellSize = 1.5f;
    [Tooltip("기준 XY 크기(_baseCellSize)일 때의 블럭 Z(두께). XY 자동 스케일 비율에 정비례해 함께 변경됨.")]
    [SerializeField] private float _cellSizeZ = 1.5f;
    [Tooltip("바운스 영역 안쪽으로 적용할 패딩 (상/하/좌/우)")]
    [SerializeField] private Vector4 _boundsPadding = new Vector4(1f, 1f, 1f, 1f); // x=left, y=right, z=bottom, w=top



    // ── NativeArray (Job 공유) ────────────────────────────────────
    private NativeArray<BlockData> _blocksNative;
    public NativeArray<BlockData> BlocksNative => _blocksNative;

    // ── 그리드 역참조 테이블 ──────────────────────────────────────
    // [col, row] → NativeArray 인덱스. 비어있으면 -1.
    private int[,] _gridIndex;
    private int _gridCols;
    private int _gridRows;
    private Vector3 _gridOrigin;
    private Vector3 _cellSize;
    private Vector3 _cellGap;
    private float _railY;
    private bool _mirrorBelow;

    /// <summary>
    /// 현재 셀 XY 크기 / 기준 셀 크기 비율.
    /// 공·트레일 등 셀 크기에 비례해야 하는 요소에 사용.
    /// </summary>
    public float CellScaleRatio { get; private set; } = 1f;

    // ── 메인 스레드 전용 게임 상태 ───────────────────────────────
    private HpBlockGroup[] _hpGroups;
    private CurtainState[] _curtains;
    private bool _spatialHashDirty;                                 // 충돌 처리 중 블럭 상태 변경 시 Spatial Hash 재빌드 요청

    // ── GPU Instancing ───────────────────────────────────────────
    private Material[] _colorMaterials;
    /// <summary>[색 인덱스][V 버킷 0~8] — 0은 머티리얼 기본색, 1~8은 MPB로 HSV V 스케일.</summary>
    private Matrix4x4[][][] _colorBucketMatrices;
    private int[][] _colorBucketCounts;
    private MaterialPropertyBlock _blockInstancingMpb;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int ColorDimExtraId = Shader.PropertyToID("_ColorDimExtra");
    private static readonly int FlatSpecularColorId = Shader.PropertyToID("_FlatSpecularColor");
    private const int NormalBlockVisualVBucketCount = 9; // 인덱스 0..8
    private bool _dirtyMatrices = true;

    // ── 일반 블럭 피격 펀치 스케일 (렌더링 전용) ────────────────
    private readonly Dictionary<int, float> _blockHitPunchTimers = new();
    private readonly List<int> _blockHitPunchRemoveBuffer = new();

    // ── 메시 스케일 보정 ─────────────────────────────────────────
    private Vector3 _blockMeshInvSize;
    private Quaternion _cachedMeshRotation;

    // ── 살아있는 블럭 수 ─────────────────────────────────────────
    private int _aliveCount;
    private Transform _hpTemplateViewRoot;
    private HpTemplateViewRuntime[] _hpTemplateViews;
    private HpTemplateViewRuntime[] _hpTemplateViewsByGroupIndex;
    private Transform _curtainTemplateViewRoot;
    private CurtainTemplateViewRuntime[] _curtainTemplateViews;
    private Tween _superCupGatherTween;
    private int _suppressKilledEventDepth;
    private readonly Dictionary<TemplateMaterialKey, Material> _templateTintMaterialCache = new();
    private readonly List<Material> _templateTintMaterialInstances = new();
    [SerializeField] private float _winPopupDelaySeconds = 1f;
    private Coroutine _winPopupCoroutine;
    public bool IsWinResultPending => _winPopupCoroutine != null;

    // ═════════════════════════════════════════════════════════════
    private bool _endGame;

    // ═════════════════════════════════════════════════════════════
    //  Unity 생명주기
    // ═════════════════════════════════════════════════════════════
    void Awake()
    {
        if (_ballManager == null)
            _ballManager = FindObjectOfType<BallManager>();

        InitRendering();
        if (GameInfo.Instance != null && GameInfo.Instance.IsTest)
        {
            _initialStage = GameManager.Instance.GetCurrentStageDataProperty();
        }
        if (_initialStage != null)
            LoadStage(_initialStage);
        else
            // _initialStage 없이 시작할 때도 IsCreated = true인 빈 배열을 만들어
            // BallManager의 BlocksNative.IsCreated 가드가 올바르게 동작하게 함
            _blocksNative = new NativeArray<BlockData>(0, Allocator.Persistent);
    }

    [Header("Hit Punch Scale")]
    [SerializeField] private Vector3 _hitPunchStrength = new Vector3(0.15f, 0.15f, 0f);
    [SerializeField] private float _hitPunchDuration = 0.2f;
    [SerializeField] private int _hitPunchVibrato = 1;
    [SerializeField] private float _hitPunchElasticity = 0.5f;


    [Header("Hit HP Punch Scale")]
    [SerializeField] private Vector3 _hitHpPunchStrenghth = new Vector3(0f, 0f, 0f);
    [SerializeField] private float _hitHpPunchDuration = 0.2f;
    [SerializeField] private int _hitHpPunchVibrato = 1;
    [SerializeField] private float _hitHpPunchElasticity = 0.5f;

    [Header("Hit ColorBar Gate Punch Scale")]
    [SerializeField] private Vector3 _hitColorBarPunchStrength = new Vector3(0f, 0f, 0f);
    void Start()
    {
        // BlockParticleManager가 씬에 존재하면 자동으로 블럭 소멸 이벤트 구독
        if (BlockParticleManager.Instance != null)
            OnBlockKilled += BlockParticleManager.Instance.PlayAt;

        OnBlockKilled += HandleObjectDestroyedHaptic;

        // HP 블럭 피격 시 펀치 스케일 연출
        OnHpBlockDamaged += HandleHpBlockPunchScale;
        // 일반 블럭 다른 색 피격 시 펀치 스케일 연출
        OnBlockHitNoDamage += HandleBlockHitNoDamagePunchScale;
    }

    void OnDestroy()
    {
        _superCupGatherTween?.Kill();
        ClearSuperCupBlockVisualStates();
        StopWinPopupCoroutine();

        if (BlockParticleManager.Instance != null)
            OnBlockKilled -= BlockParticleManager.Instance.PlayAt;

        OnBlockKilled -= HandleObjectDestroyedHaptic;

        OnHpBlockDamaged -= HandleHpBlockPunchScale;
        OnBlockHitNoDamage -= HandleBlockHitNoDamagePunchScale;

        // BallBlockCollisionJob이 BlocksNative를 ReadOnly로 참조할 수 있으므로
        // Dispose 전에 BallManager의 진행 중 물리 Job을 반드시 완료한다.
        _ballManager?.CompletePendingPhysics();

        if (_blocksNative.IsCreated) _blocksNative.Dispose();

        if (_colorMaterials != null)
            foreach (var mat in _colorMaterials)
                if (mat != null) Destroy(mat);

        ClearHpTemplateViews();
        if (_hpTemplateViewRoot != null)
            Destroy(_hpTemplateViewRoot.gameObject);
        ClearTemplateTintMaterialCache();
    }

    private void HandleObjectDestroyedHaptic(Vector3 position, CellType cellType, HpBlockTemplate template, StageColorEntry colorEntry, Quaternion rotation)
    {
        InGameHapticFeedback.PlayObject();
    }

    void Update()
    {
        // _blocksNative 쓰기(스테이지 재로드) 전에 Ball 물리 Job 완료 보장
        if (_aliveCount == 0 && _initialStage != null)
            _ballManager?.CompletePendingPhysics();

        UpdateBlockHitPunchTimers(Time.deltaTime);

        if (_dirtyMatrices || _blockHitPunchTimers.Count > 0 || _superCupBlockVisualStates.Count > 0)
        {
            RebuildMatrixCache();
            _dirtyMatrices = false;
        }

        DrawBlocks();
        UpdateHpTemplateViews();
        UpdateCurtainTemplateViews();

        // 모든 블럭이 소멸된 경우에만 재로드.
        if (_aliveCount == 0 && _initialStage != null && !_endGame)
        {
            // LoadStage(_initialStage);
            // OnStageReloaded?.Invoke();
            _endGame = true;
            InGameUI.Instance?.PrepareForGameResultPopup();
            _winPopupCoroutine = StartCoroutine(ShowWinPopupAfterDelay());
        }
    }

    // ═════════════════════════════════════════════════════════════
    //  스테이지 로드
    // ═════════════════════════════════════════════════════════════
    public void LoadStage(StageData stage)
    {
        _superCupGatherTween?.Kill();
        ClearSuperCupBlockVisualStates();
        StopWinPopupCoroutine();

        _initialStage = stage;
        _endGame = false;
        _currentStage = stage;
        _ballManager?.CompletePendingPhysics();
        _ballManager?.KillAllBalls();
        _ballManager?.ApplyStagePalette(stage);

        if (_blocksNative.IsCreated) _blocksNative.Dispose();
        ClearTemplateTintMaterialCache();

        _gridCols = stage.Cols;
        _gridRows = stage.Rows;
        _gridOrigin = stage.GridOrigin;
        _cellSize = CalcAutoCellSize();
        _cellGap = Vector3.zero;
        _railY = stage.RailY;
        _mirrorBelow = stage.MirrorBelow;

        if (_alignGridToBounceBottomCenter && _ballManager != null)
            AlignGridOriginToBounceBottomCenter();

        RebuildColorMaterials(stage);

        int totalRows = _gridRows;
        int maxBlocks = _gridCols * totalRows;
        var tempBlocks = new List<BlockData>(maxBlocks);
        var hpGroupIdToIndex = new Dictionary<int, int>(stage.HpBlocks.Count);

        // 그리드 역참조 테이블 초기화 (-1 = 비어있음)
        _gridIndex = new int[_gridCols, totalRows];
        for (int c = 0; c < _gridCols; c++)
            for (int r = 0; r < totalRows; r++)
                _gridIndex[c, r] = -1;

        // ── HP 그룹 초기화 ────────────────────────────────────────
        _hpGroups = new HpBlockGroup[stage.HpBlocks.Count];
        int stageColorCount = GetColorCount(stage);
        for (int i = 0; i < stage.HpBlocks.Count; i++)
        {
            var def = stage.HpBlocks[i];
            int maxHp = def.Kind == HpBlockKind.Key ? 1 : def.MaxHp;
            bool damageAnyColor = (def.Kind == HpBlockKind.Color || def.Kind == HpBlockKind.ColorGate)
                ? def.DamageByAnyColor
                : true;
            _hpGroups[i] = new HpBlockGroup(
             def.Id,
             maxHp,
             def.Kind,
             damageAnyColor,
             def.Kind == HpBlockKind.Wood ? -1 : Mathf.Clamp(def.DamageColorIndex, 0, stageColorCount - 1)
         );
            hpGroupIdToIndex[def.Id] = i;
        }

        // ── 커튼 초기화 ───────────────────────────────────────────
        _curtains = new CurtainState[stage.Curtains.Count];
        for (int i = 0; i < stage.Curtains.Count; i++)
            _curtains[i] = new CurtainState(stage.Curtains[i]);
        var curtainGroupIdToIndex = new Dictionary<int, int>(stage.Curtains.Count);
        for (int i = 0; i < stage.Curtains.Count; i++)
            curtainGroupIdToIndex[stage.Curtains[i].Id] = i;

        // ── 셀 배치: Cells가 없으면 기본 그리드 자동 생성 ──────────
        if (stage.Cells == null || stage.Cells.Count == 0)
            GenerateDefaultCells(stage);

        foreach (var cell in stage.Cells)
        {
            int col = cell.GridPos.x;
            int row = cell.GridPos.y; // 레일 위 = 0~Rows-1

            if (col < 0 || col >= _gridCols) continue;

            // 레일 위 셀 배치 (커튼에 덮인 셀도 IsAlive=false로 배치하지 않음 — 커튼은 레이어일 뿐)
            // Stone에 의해 덮인 블럭은 처음부터 보이게 (Stone 프리팹이 시각적으로 덮음)
            bool hiddenByStone = cell.HiddenByHpGroupId >= 0
                && hpGroupIdToIndex.TryGetValue(cell.HiddenByHpGroupId, out int hiddenGrpIdx)
                && _hpGroups[hiddenGrpIdx].Kind == HpBlockKind.Stone;

            bool hiddenByQuestion = cell.HiddenByHpGroupId >= 0
                && hpGroupIdToIndex.TryGetValue(cell.HiddenByHpGroupId, out int questionGrpIdx)
                && _hpGroups[questionGrpIdx].Kind == HpBlockKind.Question;


            bool isAlive = cell.HiddenByHpGroupId < 0 || hiddenByStone;  // ← hiddenByQuestion 제거

            int idx = tempBlocks.Count;
            var blockData = BuildBlockData(cell, col, row, isAlive, stage);
            if (hiddenByStone) blockData.IsCoveredByStone = true;
            if (hiddenByQuestion) blockData.IsCoveredByQuestion = true;
            tempBlocks.Add(blockData);
            if (row >= 0 && row < totalRows)
            {
                int prevIdx = _gridIndex[col, row];
                if (prevIdx >= 0)
                {
                    // 같은 셀에 살아있는 블럭이 2개 겹치면, 뒤에 추가된 항목을 우선으로 하고
                    // 기존 항목은 비활성화해 "가려진 블럭이 맞는" 현상을 방지한다.
                    BlockData prev = tempBlocks[prevIdx];
                    if (prev.IsAlive && blockData.IsAlive)
                    {
                        prev.IsAlive = false;
                        tempBlocks[prevIdx] = prev;
                    }
                }
                _gridIndex[col, row] = idx;
            }
        }

        // ── NativeArray 구성 ──────────────────────────────────────
        _blocksNative = new NativeArray<BlockData>(tempBlocks.Count, Allocator.Persistent);
        for (int i = 0; i < tempBlocks.Count; i++)
            _blocksNative[i] = tempBlocks[i];

        _aliveCount = CountAlive();

        // GPU 행렬 버퍼 재할당
        int colorCount = GetColorCount(stage);
        for (int i = 0; i < colorCount; i++)
        {
            for (int b = 0; b < NormalBlockVisualVBucketCount; b++)
                _colorBucketMatrices[i][b] = new Matrix4x4[tempBlocks.Count];
        }

        _dirtyMatrices = true;
        // 스테이지 전환 시 BallManager의 spatial hash가 이전 레이아웃을 참조하지 않도록 강제 재구축
        _spatialHashDirty = true;
        RebuildHpTemplateViews(stage, hpGroupIdToIndex);
        RebuildCurtainTemplateViews(stage, curtainGroupIdToIndex);
    }

    private IEnumerator ShowWinPopupAfterDelay()
    {
        if (_winPopupDelaySeconds > 0f)
            yield return new WaitForSecondsRealtime(_winPopupDelaySeconds);

        GameManager.Instance?.ResetManagedTimeScale();
        InGameUI.Instance?.PrepareForGameResultPopup();
        InGameUI.Instance?.popupUI?.OpenInGameWinResultPopup();
        _winPopupCoroutine = null;
    }

    private void StopWinPopupCoroutine()
    {
        if (_winPopupCoroutine == null) return;

        StopCoroutine(_winPopupCoroutine);
        _winPopupCoroutine = null;
    }

    // ═════════════════════════════════════════════════════════════
    //  Spatial Hash 빌드 (BallManager의 FixedUpdate에서 호출)
    // ═════════════════════════════════════════════════════════════

    /// <summary>충돌 처리 중 블럭 상태가 변경되어 Spatial Hash 재빌드가 필요한지 여부.</summary>
    public bool IsSpatialHashDirty { get { bool v = _spatialHashDirty; _spatialHashDirty = false; return v; } }

    public void RebuildSpatialHash(
        ref NativeParallelMultiHashMap<int, int> map,
        int cellSize, int gridWidth)
    {
        map.Clear();

        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (!blk.IsAlive || blk.IsCoveredByStone || blk.IsCoveredByQuestion) continue;

            float3 center = (blk.Min + blk.Max) * 0.5f;
            float3 half = (blk.Max - blk.Min) * 0.5f;

            int x0 = (int)math.floor((center.x - half.x) / cellSize);
            int x1 = (int)math.floor((center.x + half.x) / cellSize);
            int y0 = (int)math.floor((center.y - half.y) / cellSize);
            int y1 = (int)math.floor((center.y + half.y) / cellSize);

            for (int cx = x0; cx <= x1; cx++)
                for (int cy = y0; cy <= y1; cy++)
                    map.Add(cx + cy * gridWidth, i);
        }
    }

    // ═════════════════════════════════════════════════════════════
    //  충돌 결과 처리 진입점 (BallManager에서 호출)
    // ═════════════════════════════════════════════════════════════

    /// <summary>
    /// 일반 블럭 충돌 처리.
    /// IsSameColor = true인 경우에만 호출됨.
    /// </summary>
    public void HandleNormalHit(int blockIndex, int ballColorIndex)
    {
        if (!IsBlockAlive(blockIndex)) return;

        BlockData blk = _blocksNative[blockIndex];

        switch (blk.Type)
        {
            case CellType.Normal:
                KillBlock(blockIndex);
                break;

            case CellType.HpCell:
                if (blk.GroupId >= 0 && blk.GroupId < _hpGroups.Length
                    && _hpGroups[blk.GroupId].Kind == HpBlockKind.Question)
                    return;

                HandleHpCellHit(blockIndex, blk, ballColorIndex);
                break;
        }
    }

    public bool IsQuestionCell(int blockIndex)
    {
        if (!_blocksNative.IsCreated || blockIndex < 0 || blockIndex >= _blocksNative.Length) return false;
        BlockData blk = _blocksNative[blockIndex];
        if (blk.Type != CellType.HpCell) return false;
        if (blk.GroupId < 0 || blk.GroupId >= _hpGroups.Length) return false;
        return _hpGroups[blk.GroupId].Kind == HpBlockKind.Question;
    }

    public void HandleQuestionCellHit(int blockIndex)
    {
        if (!IsBlockAlive(blockIndex)) return;
        BlockData blk = _blocksNative[blockIndex];
        if (blk.Type != CellType.HpCell) return;

        int groupId = blk.GroupId;
        if (groupId < 0 || groupId >= _hpGroups.Length) return;
        if (_hpGroups[groupId].Kind != HpBlockKind.Question) return;

        // 셀 개별 파괴
        blk.IsAlive = false;
        _blocksNative[blockIndex] = blk;
        _aliveCount--;
        _dirtyMatrices = true;
        _spatialHashDirty = true;

        // 그리드 역참조 해제
        int slot = RowToGridSlot(blk.GridRow);
        if (blk.GridCol >= 0 && blk.GridCol < _gridCols && slot >= 0 && slot < _gridRows)
            if (_gridIndex[blk.GridCol, slot] == blockIndex)
                _gridIndex[blk.GridCol, slot] = -1;

        // 그룹의 살아있는 셀이 남아있는지 확인
        bool anyAlive = false;
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData b = _blocksNative[i];
            if (b.Type == CellType.HpCell && b.GroupId == groupId && b.IsAlive)
            {
                anyAlive = true;
                break;
            }
        }

        // 모두 파괴되면 숨겨진 블럭 공개 + 뷰 비활성화
        if (!anyAlive)
        {
            if (_hpGroups[groupId].ViewRoot != null)
                _hpGroups[groupId].ViewRoot.gameObject.SetActive(false);

            ReleaseQuestionHold(groupId);
            OnHpBlockDestroyed?.Invoke(groupId);
        }
        else
        {
            // 펀치 스케일 연출
            OnHpBlockDamaged?.Invoke(groupId, CountAliveHpCellsInGroup(groupId), _hpGroups[groupId].MaxHp);
        }
    }
    void KillQuestionCell(int blockIndex, BlockData blk)
    {
        // 셀 개별 파괴
        blk.IsAlive = false;
        _blocksNative[blockIndex] = blk;
        _aliveCount--;
        _dirtyMatrices = true;
        _spatialHashDirty = true;

        int groupId = blk.GroupId;

        // 그룹에 살아있는 셀이 남아있는지 확인
        bool anyAlive = false;
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData b = _blocksNative[i];
            if (b.Type == CellType.HpCell && b.GroupId == groupId && b.IsAlive)
            {
                anyAlive = true;
                break;
            }
        }

        // 모두 파괴됐으면 숨겨진 블럭 공개
        if (!anyAlive)
        {
            if (_hpGroups[groupId].ViewRoot != null)
                _hpGroups[groupId].ViewRoot.gameObject.SetActive(false);

            ReleaseQuestionHold(groupId);
            OnHpBlockDestroyed?.Invoke(groupId);
        }
    }
    // ── HP 블럭 피격 ──────────────────────────────────────────────
    void HandleHpCellHit(int blockIndex, BlockData blk, int ballColorIndex)
    {
        if (blk.GroupId < 0 || blk.GroupId >= _hpGroups.Length) return;

        HpBlockGroup group = _hpGroups[blk.GroupId];
        if (!group.IsAlive) return;
        group.CurrentHp--;
        Debug.Log($"[ColorGate] groupId={blk.GroupId} hp={group.CurrentHp}/{group.MaxHp}");
        if (group.CurrentHp <= 0)
        {
            KillHpGroup(blk.GroupId);
        }
        else
        {
            if (group.Kind == HpBlockKind.Stone && group.CurrentHp == 1 && group.StoneChildA != null)
                group.StoneChildA.SetActive(false);


            if (group.Kind == HpBlockKind.ColorGate)
            {
                ShrinkColorGateAABB(blk.GroupId, group.CurrentHp, group.MaxHp);
            }
            OnHpBlockDamaged?.Invoke(blk.GroupId, group.CurrentHp, group.MaxHp);
        }
    }


    // //== ColorGate 피격 시 damagableDirType 방향 끝 셀 1개 즉시 제거 ==
    // void KillColorGateEndCell(int groupId)
    // {
    //     if (_hpGroups == null || groupId < 0 || groupId >= _hpGroups.Length) return;
    //     if (_hpGroups[groupId].Kind != HpBlockKind.ColorGate) return;

    //     DirectionType dir = GetColorGateDirection(groupId);

    //     //== 살아있는 셀만 수집 ==
    //     var cells = new System.Collections.Generic.List<(int index, int col, int row)>();
    //     for (int i = 0; i < _blocksNative.Length; i++)
    //     {
    //         BlockData blk = _blocksNative[i];
    //         if (blk.Type != CellType.HpCell || blk.GroupId != groupId || !blk.IsAlive) continue;
    //         cells.Add((i, blk.GridCol, blk.GridRow));
    //     }

    //     if (cells.Count == 0) return;
    //     cells.Sort((a, b) =>
    //     {
    //         return dir switch
    //         {
    //             DirectionType.Right => b.col.CompareTo(a.col),
    //             DirectionType.Left => a.col.CompareTo(b.col),
    //             DirectionType.Up => b.row.CompareTo(a.row),
    //             DirectionType.Down => a.row.CompareTo(b.row),
    //             _ => 0
    //         };
    //     });

    //     var (idx, col, row) = cells[0];
    //     BlockData target = _blocksNative[idx];
    //     target.IsAlive = false;
    //     _blocksNative[idx] = target;
    //     _aliveCount--;
    //     _dirtyMatrices = true;

    //     int slot = RowToGridSlot(row);
    //     if (col >= 0 && col < _gridCols && slot >= 0 && slot < _gridRows)
    //         if (_gridIndex[col, slot] == idx)
    //             _gridIndex[col, slot] = -1;

    //     _spatialHashDirty = true;
    // }


    //== ColorGate 피격 시 HP 비율만큼 방향 끝에서 AABB 축소 ==
    void ShrinkColorGateAABB(int groupId, int currentHp, int maxHp)
    {
        if (_hpGroups == null || groupId < 0 || groupId >= _hpGroups.Length) return;
        if (_hpGroups[groupId].Kind != HpBlockKind.ColorGate) return;
        if (maxHp <= 0) return;

        DirectionType dir = GetColorGateDirection(groupId);
        float ratio = (float)currentHp / maxHp; // 남은 비율

        //== 전체 셀 AABB 통합 bounds 계산 ==
        float3 totalMin = new float3(float.MaxValue, float.MaxValue, float.MaxValue);
        float3 totalMax = new float3(float.MinValue, float.MinValue, float.MinValue);

        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (blk.Type != CellType.HpCell || blk.GroupId != groupId) continue;
            totalMin = math.min(totalMin, blk.Min);
            totalMax = math.max(totalMax, blk.Max);
        }

        if (totalMin.x == float.MaxValue) return;

        //== ratio 비율만큼 dir 반대쪽에서 잘라냄 ==
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (blk.Type != CellType.HpCell || blk.GroupId != groupId) continue;

            switch (dir)
            {
                case DirectionType.Right:
                    {
                        float fullLen = totalMax.x - totalMin.x;
                        float newMaxX = totalMin.x + fullLen * ratio;
                        if (blk.Min.x >= newMaxX)
                        {
                            blk.IsAlive = false;
                            _aliveCount--;
                        }
                        else if (blk.Max.x > newMaxX)
                        {

                            blk.Max = new float3(newMaxX, blk.Max.y, blk.Max.z);
                        }
                        break;
                    }
                case DirectionType.Left:
                    {
                        float fullLen = totalMax.x - totalMin.x;
                        float newMinX = totalMax.x - fullLen * ratio;
                        if (blk.Max.x <= newMinX)
                        {
                            blk.IsAlive = false;
                            _aliveCount--;
                        }
                        else if (blk.Min.x < newMinX)
                        {
                            blk.Min = new float3(newMinX, blk.Min.y, blk.Min.z);
                        }
                        break;
                    }
                case DirectionType.Up:
                    {
                        float fullLen = totalMax.y - totalMin.y;
                        float newMaxY = totalMin.y + fullLen * ratio;
                        if (blk.Min.y >= newMaxY)
                        {
                            blk.IsAlive = false;
                            _aliveCount--;
                        }
                        else if (blk.Max.y > newMaxY)
                        {
                            blk.Max = new float3(blk.Max.x, newMaxY, blk.Max.z);
                        }
                        break;
                    }
                case DirectionType.Down:
                    {
                        float fullLen = totalMax.y - totalMin.y;
                        float newMinY = totalMax.y - fullLen * ratio;
                        if (blk.Max.y <= newMinY)
                        {
                            blk.IsAlive = false;
                            _aliveCount--;
                        }
                        else if (blk.Min.y < newMinY)
                        {
                            blk.Min = new float3(blk.Min.x, newMinY, blk.Min.z);
                        }
                        break;
                    }
            }

            _blocksNative[i] = blk;
        }

        _dirtyMatrices = true;
        _spatialHashDirty = true;
    }
    DirectionType GetColorGateDirection(int groupId)
    {
        if (_hpTemplateViews == null) return DirectionType.Right;
        for (int i = 0; i < _hpTemplateViews.Length; i++)
        {
            var view = _hpTemplateViews[i];
            if (view.GroupIndex != groupId || view.ColorBarGate == null) continue;
            return view.ColorBarGate.damagableDirType;
        }
        return DirectionType.Right;
    }
    // ── 블럭 파괴 시 커튼 카운트 감소 ────────────────────────────
    void NotifyCurtainsOnBlockKilled(BlockData blk)
    {
        if (_curtains == null) return;
        for (int ci = 0; ci < _curtains.Length; ci++)
        {
            CurtainState curtain = _curtains[ci];
            if (curtain.IsOpen) continue;
            if (blk.ColorIndex != curtain.Def.TargetColorIndex) continue;

            curtain.CurrentCount++;
            if (curtain.IsOpen)
                OpenCurtain(ci);
            else
                OnCurtainProgress?.Invoke(ci, curtain.CurrentCount, curtain.Def.RequiredCount);
        }
    }

    // ── HP 그룹 전체 제거 ─────────────────────────────────────────
    void KillHpGroup(int groupId)
    {
        HpBlockGroup group = (groupId >= 0 && groupId < _hpGroups.Length) ? _hpGroups[groupId] : null;

        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (blk.Type == CellType.HpCell && blk.GroupId == groupId && blk.IsAlive)
                KillBlock(i);
        }

        // ── ColorGate 파괴 시 펀치 스케일 후 비활성화 ──────────────
        if (group?.Kind == HpBlockKind.ColorGate && _hpTemplateViews != null ||
     group?.Kind == HpBlockKind.Color && _hpTemplateViews != null)
        {
            for (int i = 0; i < _hpTemplateViews.Length; i++)
            {
                var view = _hpTemplateViews[i];
                if (view.GroupIndex != groupId || view.Root == null) continue;

                // ColorGate는 ColorBarGate 컴포넌트 경유
                if (group.Kind == HpBlockKind.ColorGate && view.ColorBarGate != null)
                {
                    view.IsPunchScalePlaying = true;
                    view.ColorBarGate.PlayDestroyPunchScale(
                        view.Root,
                        view.BaseScale,
                        _hitHpPunchDuration,
                        () =>
                        {
                            if (view.Root != null)
                                view.Root.gameObject.SetActive(false);
                            view.IsPunchScalePlaying = false;
                        });
                }
                else if (group.Kind == HpBlockKind.Color)
                {
                    view.IsPunchScalePlaying = true;
                    HandleHpBlockColorDestroyScale(view);
                }

                break;
            }
        }

        if (ShouldEmitKilledEvent() && group != null && group.ViewRoot != null && OnBlockKilled != null)
        {
            StageColorEntry groupColorEntry =
                (group.Kind == HpBlockKind.Color || group.Kind == HpBlockKind.ColorGate)
                ? GetBlockColorEntry(group.DamageColorIndex)
                : new StageColorEntry();
            OnBlockKilled.Invoke(group.ViewRoot.position, CellType.HpCell, group.Template, groupColorEntry, group.ViewRoot.rotation);
        }

        if (group?.Kind == HpBlockKind.Box)
            RevealHiddenBlocksForHpGroup(groupId);
        if (group?.Kind == HpBlockKind.Stone)
            ReleaseStoneGravityHold(groupId);
        if (group?.Kind == HpBlockKind.Question)
            ReleaseQuestionHold(groupId);

        NotifyCurtainsOnHpGroupKilled(groupId);
        OnHpBlockDestroyed?.Invoke(groupId);
        if (group?.Kind == HpBlockKind.Key)
            OnKeyHpTemplateDestroyed?.Invoke(groupId, group.Template);
    }
    public bool IsWoodBlock(int blockIndex)
    {
        if (!IsBlockAlive(blockIndex)) return false;
        BlockData blk = _blocksNative[blockIndex];
        if (blk.Type != CellType.HpCell || blk.GroupId < 0 || blk.GroupId >= _hpGroups.Length) return false;
        return _hpGroups[blk.GroupId].Kind == HpBlockKind.Wood;
    }


    private void HandleHpBlockColorDestroyScale(HpTemplateViewRuntime view)
    {
        Transform root = view.Root;
        Vector3 baseScale = view.BaseScale;
        root.localScale = baseScale;

        Transform hp = view.HpPunchScaleTarget;
        if (hp == null)
        {
            view.IsPunchScalePlaying = false;
            return;
        }

        Vector3 originalHpScale = view.HpPunchScaleOriginalScale;
        hp.DOKill(false);

        Sequence seq = DOTween.Sequence();
        seq.Append(hp.DOScale(originalHpScale * 1.1f, _hitHpPunchDuration / 2).SetEase(Ease.Linear))
           .Append(hp.DOScale(Vector3.zero, _hitHpPunchDuration / 2).SetEase(Ease.Linear))
           .OnComplete(() =>
           {
               if (root != null)
                   root.gameObject.SetActive(false);
               hp.localScale = originalHpScale;
               view.IsPunchScalePlaying = false;
           })
           .OnKill(() =>
           {
               if (root != null)
                   root.gameObject.SetActive(false);
               hp.localScale = originalHpScale;
               view.IsPunchScalePlaying = false;
           });
    }

    // ── HP 그룹 파괴 시 커튼 카운트 감소 ─────────────────────────
    void NotifyCurtainsOnHpGroupKilled(int hpGroupId)
    {
        if (_curtains == null) return;
        for (int ci = 0; ci < _curtains.Length; ci++)
        {
            CurtainState curtain = _curtains[ci];
            if (curtain.IsOpen) continue;
            if (curtain.Def.CoveredHpGroupIds == null) continue;
            if (!curtain.Def.CoveredHpGroupIds.Contains(hpGroupId)) continue;

            curtain.CurrentCount++;
            if (curtain.IsOpen)
                OpenCurtain(ci);
            else
                OnCurtainProgress?.Invoke(ci, curtain.CurrentCount, curtain.Def.RequiredCount);
        }
    }

    // ── 커튼 해제 ─────────────────────────────────────────────────
    void OpenCurtain(int curtainId)
    {
        if (curtainId < 0 || curtainId >= _curtains.Length) return;
        CurtainState cs = _curtains[curtainId];

        // 파티클 위치 — ViewRoot가 있으면 그 위치, 없으면 CoveredCells AABB 중심
        Vector3 particlePos;
        Quaternion particleRot;
        if (cs.ViewRoot != null)
        {
            particlePos = cs.ViewRoot.position;
            particleRot = cs.ViewRoot.rotation;
        }
        else
        {
            particlePos = CalcCurtainCellsCenter(cs.Def);
            particleRot = Quaternion.identity;
        }
        if (ShouldEmitKilledEvent())
            OnBlockKilled?.Invoke(particlePos, CellType.Curtain, null, new StageColorEntry(), particleRot);

        // 커튼이 덮고 있던 숨김 블럭 공개 (IsAlive = false → true)
        // Normal 셀: CoveredCells 목록 기준
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (!blk.IsAlive && blk.Type == CellType.Normal)
            {
                if (IsCellInCurtain(blk.GridCol, blk.GridRow, curtainId))
                    ReviveHiddenBlock(i, blk);
            }
        }

        // HP 그룹 셀: CoveredHpGroupIds 목록 기준으로 IsAlive=false 셀 공개
        if (cs.Def.CoveredHpGroupIds != null)
        {
            foreach (int hpGroupId in cs.Def.CoveredHpGroupIds)
            {
                for (int i = 0; i < _blocksNative.Length; i++)
                {
                    BlockData blk = _blocksNative[i];
                    if (!blk.IsAlive && blk.Type == CellType.HpCell && blk.GroupId == hpGroupId)
                        ReviveHiddenBlock(i, blk);
                }
            }
        }

        OnCurtainOpened?.Invoke(curtainId);
    }

    // CoveredCells 좌표 기반 AABB 중심 계산
    Vector3 CalcCurtainCellsCenter(CurtainDef def)
    {
        if (def.CoveredCells == null || def.CoveredCells.Count == 0)
            return Vector3.zero;
        float3 size = new float3(_cellSize.x, _cellSize.y, _cellSize.z);
        Vector3 sum = Vector3.zero;
        foreach (var gp in def.CoveredCells)
        {
            float3 min = CalcMin(gp.x, gp.y, size);
            float3 max = CalcMax(gp.x, gp.y, size);
            sum += new Vector3((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f, (min.z + max.z) * 0.5f);
        }
        return sum / def.CoveredCells.Count;
    }

    // ═════════════════════════════════════════════════════════════
    //  중력 시스템
    // ═════════════════════════════════════════════════════════════

    // ═════════════════════════════════════════════════════════════
    //  블럭 소멸 (메인 스레드 전용)
    // ═════════════════════════════════════════════════════════════
    public void KillBlock(int index)
    {
        if (!IsBlockAlive(index)) return;

        BlockData blk = _blocksNative[index];
        blk.IsAlive = false;
        _blocksNative[index] = blk;
        bool isWood = blk.Type == CellType.HpCell
            && blk.GroupId >= 0 && blk.GroupId < _hpGroups.Length
            && _hpGroups[blk.GroupId].Kind == HpBlockKind.Wood;

        if (!isWood)
            _aliveCount--;
        _dirtyMatrices = true;
        _spatialHashDirty = true;

        if (blk.Type == CellType.Normal)
        {
            Vector3 blockCenter = new Vector3(
                (blk.Min.x + blk.Max.x) * 0.5f,
                (blk.Min.y + blk.Max.y) * 0.5f,
                (blk.Min.z + blk.Max.z) * 0.5f);
            if (ShouldEmitKilledEvent())
                OnBlockKilled?.Invoke(blockCenter, CellType.Normal, null, GetBlockColorEntry(blk.ColorIndex), Quaternion.identity);

            NotifyCurtainsOnBlockKilled(blk);
            CheckAllQuestionGroupExposure();
        }

        int col = blk.GridCol;
        int row = blk.GridRow;
        int slot = RowToGridSlot(row);
        if (col >= 0 && col < _gridCols && slot >= 0 && slot < _gridRows)
            if (_gridIndex[col, slot] == index)
                _gridIndex[col, slot] = -1;
    }

    void CheckAllQuestionGroupExposure()
    {
        if (_hpGroups == null) return;

        for (int g = 0; g < _hpGroups.Length; g++)
        {
            if (_hpGroups[g].Kind != HpBlockKind.Question) continue;
            if (!_hpGroups[g].IsAlive) continue;

            if (IsQuestionFaceExposed(g))
                TriggerQuestionGroupReveal(g);
        }
    }

    // // Question 그룹의 상하좌우 중 한 면이 완전히 비어있는지 확인
    // bool IsQuestionFaceExposed(int groupId)
    // {
    //     // 그룹 전체 범위 계산 (죽은 셀 포함)
    //     int minCol = int.MaxValue, maxCol = int.MinValue;
    //     int minRow = int.MaxValue, maxRow = int.MinValue;

    //     for (int i = 0; i < _blocksNative.Length; i++)
    //     {
    //         BlockData b = _blocksNative[i];
    //         if (b.Type != CellType.HpCell || b.GroupId != groupId) continue;
    //         if (!b.IsAlive) continue; // ← 살아있는 셀만 기준으로
    //         if (b.GridCol < minCol) minCol = b.GridCol;
    //         if (b.GridCol > maxCol) maxCol = b.GridCol;
    //         if (b.GridRow < minRow) minRow = b.GridRow;
    //         if (b.GridRow > maxRow) maxRow = b.GridRow;
    //     }
    //     if (minCol == int.MaxValue) return false;

    //     // 위쪽 면: maxRow + 1 행이 모두 비어있는지
    //     bool topExposed = true;
    //     for (int col = minCol; col <= maxCol; col++)
    //     {
    //         int idx = GetGridIndex(col, maxRow + 1);
    //         if (idx >= 0 && _blocksNative[idx].IsAlive)
    //         { topExposed = false; break; }
    //     }
    //     if (topExposed) return true;

    //     // 아래쪽 면: minRow - 1 행이 모두 비어있는지
    //     bool bottomExposed = true;
    //     for (int col = minCol; col <= maxCol; col++)
    //     {
    //         int idx = GetGridIndex(col, minRow - 1);
    //         if (idx >= 0 && _blocksNative[idx].IsAlive)
    //         { bottomExposed = false; break; }
    //     }
    //     if (bottomExposed) return true;

    //     // 왼쪽 면: minCol - 1 열이 모두 비어있는지
    //     bool leftExposed = true;
    //     for (int row = minRow; row <= maxRow; row++)
    //     {
    //         int idx = GetGridIndex(minCol - 1, row);
    //         if (idx >= 0 && _blocksNative[idx].IsAlive)
    //         { leftExposed = false; break; }
    //     }
    //     if (leftExposed) return true;

    //     // 오른쪽 면: maxCol + 1 열이 모두 비어있는지
    //     bool rightExposed = true;
    //     for (int row = minRow; row <= maxRow; row++)
    //     {
    //         int idx = GetGridIndex(maxCol + 1, row);
    //         if (idx >= 0 && _blocksNative[idx].IsAlive)
    //         { rightExposed = false; break; }
    //     }
    //     if (rightExposed) return true;

    //     return false;
    // }

    bool IsQuestionFaceExposed(int groupId)
    {
        int minCol = int.MaxValue, maxCol = int.MinValue;
        int minRow = int.MaxValue, maxRow = int.MinValue;

        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData b = _blocksNative[i];
            if (b.Type != CellType.HpCell || b.GroupId != groupId) continue;
            if (!b.IsAlive) continue;
            if (b.GridCol < minCol) minCol = b.GridCol;
            if (b.GridCol > maxCol) maxCol = b.GridCol;
            if (b.GridRow < minRow) minRow = b.GridRow;
            if (b.GridRow > maxRow) maxRow = b.GridRow;
        }

        if (minCol == int.MaxValue) return false;

        bool IsCellBlocking(int col, int row)
        {
            if (col < 0 || col >= _gridCols || row < 0 || row >= _gridRows) return false;

            // _gridIndex 기반으로 살아있는 블럭 직접 탐색
            for (int i = 0; i < _blocksNative.Length; i++)
            {
                BlockData b = _blocksNative[i];
                if (!b.IsAlive) continue;
                if (b.GridCol != col || b.GridRow != row) continue;
                // 같은 그룹의 Question 셀은 자기 자신이므로 막힘으로 보지 않음
                if (b.Type == CellType.HpCell && b.GroupId == groupId) continue;
                return true;
            }
            return false;
        }

        // 위쪽 면: maxRow + 1 행 전체가 비어있는지
        bool topExposed = true;
        for (int col = minCol; col <= maxCol; col++)
        {
            if (IsCellBlocking(col, maxRow + 1))
            { topExposed = false; break; }
        }
        if (topExposed) return true;

        // 아래쪽 면: minRow - 1 행 전체가 비어있는지
        bool bottomExposed = true;
        for (int col = minCol; col <= maxCol; col++)
        {
            if (IsCellBlocking(col, minRow - 1))
            { bottomExposed = false; break; }
        }
        if (bottomExposed) return true;

        // 왼쪽 면: minCol - 1 열 전체가 비어있는지
        bool leftExposed = true;
        for (int row = minRow; row <= maxRow; row++)
        {
            if (IsCellBlocking(minCol - 1, row))
            { leftExposed = false; break; }
        }
        if (leftExposed) return true;

        // 오른쪽 면: maxCol + 1 열 전체가 비어있는지
        bool rightExposed = true;
        for (int row = minRow; row <= maxRow; row++)
        {
            if (IsCellBlocking(maxCol + 1, row))
            { rightExposed = false; break; }
        }
        if (rightExposed) return true;

        return false;
    }
    void TriggerQuestionGroupReveal(int groupId)
    {
        // Question 셀 전부 제거
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData b = _blocksNative[i];
            if (b.Type != CellType.HpCell || b.GroupId != groupId || !b.IsAlive) continue;

            b.IsAlive = false;
            _blocksNative[i] = b;
            _aliveCount--;

            int s = RowToGridSlot(b.GridRow);
            if (b.GridCol >= 0 && b.GridCol < _gridCols && s >= 0 && s < _gridRows)
                if (_gridIndex[b.GridCol, s] == i)
                    _gridIndex[b.GridCol, s] = -1;
        }

        _dirtyMatrices = true;
        _spatialHashDirty = true;

        if (_hpGroups[groupId].ViewRoot != null)
            _hpGroups[groupId].ViewRoot.gameObject.SetActive(false);

        ReleaseQuestionHold(groupId);
        OnHpBlockDestroyed?.Invoke(groupId);
    }
    public bool IsBlockAlive(int index)
    {
        if (!_blocksNative.IsCreated) return false;
        if (index < 0 || index >= _blocksNative.Length) return false;
        return _blocksNative[index].IsAlive;
    }

    public int GridColumnCount => _gridCols;
    public int GridRowCount => _gridRows;

    public bool IsGridCellInside(int col, int row)
    {
        return col >= 0 && col < _gridCols &&
               row >= 0 && row < _gridRows;
    }

    public bool TryGetNearestGridCell(Vector3 worldPosition, out int col, out int row)
    {
        col = -1;
        row = -1;
        if (_gridCols <= 0 || _gridRows <= 0)
            return false;

        float stepX = _cellSize.x + _cellGap.x;
        float stepY = _cellSize.y + _cellGap.y;
        if (stepX <= 0.0001f || stepY <= 0.0001f)
            return false;

        col = Mathf.RoundToInt((worldPosition.x - _gridOrigin.x) / stepX);
        row = Mathf.RoundToInt((worldPosition.y - _gridOrigin.y) / stepY);
        col = Mathf.Clamp(col, 0, _gridCols - 1);
        row = Mathf.Clamp(row, 0, _gridRows - 1);
        return true;
    }

    public Vector3 GetCellCenterWorld(int col, int row)
    {
        float3 center = CalcCenter(col, row);
        return new Vector3(center.x, center.y, center.z);
    }

    public bool TryGetBlockGridPosition(int blockIndex, out int col, out int row)
    {
        col = -1;
        row = -1;
        if (!IsBlockAlive(blockIndex)) return false;

        BlockData blk = _blocksNative[blockIndex];
        col = blk.GridCol;
        row = blk.GridRow;
        return IsGridCellInside(col, row);
    }

    public int GetBlockIndexAtGrid(int col, int row)
    {
        return GetGridIndex(col, row);
    }

    public bool IsFailSafePathCellBlocked(int col, int row, int ignoreBlockIndex = -1)
    {
        if (!IsGridCellInside(col, row))
            return true;

        int blockIndex = GetGridIndex(col, row);
        if (blockIndex < 0 || blockIndex == ignoreBlockIndex)
            return false;
        if (blockIndex >= _blocksNative.Length)
            return true;

        BlockData blk = _blocksNative[blockIndex];
        return blk.IsAlive || blk.IsCoveredByStone;
    }

    public bool TryGetTopAliveBlockIndex(Ray ray, out int blockIndex)
    {
        blockIndex = -1;
        if (!_blocksNative.IsCreated) return false;

        _ballManager?.CompletePendingPhysics();

        float nearestDistance = float.MaxValue;
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (!blk.IsAlive || blk.IsCoveredByStone) continue;
            if (!TryIntersectRayAabb(ray, blk.Min, blk.Max, out float hitDistance)) continue;
            if (hitDistance >= nearestDistance) continue;

            nearestDistance = hitDistance;
            blockIndex = i;
        }

        return blockIndex >= 0;
    }

    public bool TryGetSelectableColorIndexForBlock(int blockIndex, out int colorIndex)
    {
        colorIndex = -1;
        if (!IsBlockAlive(blockIndex)) return false;

        BlockData blk = _blocksNative[blockIndex];
        if (blk.Type == CellType.Normal)
        {
            colorIndex = ClampColorIndex(blk.ColorIndex);
            return true;
        }

        if (blk.Type != CellType.HpCell || blk.GroupId < 0 || blk.GroupId >= _hpGroups.Length)
            return false;

        HpBlockGroup group = _hpGroups[blk.GroupId];
        if (!group.IsAlive) return false;

        switch (group.Kind)
        {
            case HpBlockKind.Color:
            case HpBlockKind.ColorGate:
                colorIndex = ClampColorIndex(group.DamageColorIndex);
                return true;
            default:
                colorIndex = ClampColorIndex(blk.ColorIndex);
                return true;
        }
    }

    public int ClearAllBlocksForColor(int colorIndex, bool emitKilledEvent = true)
    {
        if (!_blocksNative.IsCreated) return 0;

        _ballManager?.CompletePendingPhysics();
        if (!emitKilledEvent)
            _suppressKilledEventDepth++;

        try
        {
            int clampedColorIndex = ClampColorIndex(colorIndex);
            int clearedCount = 0;
            var clearedHpGroups = new HashSet<int>();

            for (int i = 0; i < _blocksNative.Length; i++)
            {
                BlockData blk = _blocksNative[i];
                if (!blk.IsAlive) continue;

                if (blk.Type == CellType.Normal)
                {
                    if (blk.ColorIndex != clampedColorIndex) continue;
                    KillBlock(i);
                    clearedCount++;
                    continue;
                }

                if (blk.Type != CellType.HpCell || blk.GroupId < 0 || blk.GroupId >= _hpGroups.Length)
                    continue;

                HpBlockGroup group = _hpGroups[blk.GroupId];
                if (!group.IsAlive) continue;
                if (group.Kind != HpBlockKind.Color && group.Kind != HpBlockKind.ColorGate) continue;
                if (group.DamageColorIndex != clampedColorIndex) continue;
                if (!clearedHpGroups.Add(blk.GroupId)) continue;

                clearedCount += CountAliveHpCellsInGroup(blk.GroupId);
                KillHpGroup(blk.GroupId);
            }

            return clearedCount;
        }
        finally
        {
            if (!emitKilledEvent)
                _suppressKilledEventDepth = Mathf.Max(0, _suppressKilledEventDepth - 1);
        }
    }

    // 4방향 인접 셀 중 하나라도 비어있으면 진입 가능(true).
    // 4면 모두 살아있는 블럭으로 막혀있으면 외부 진입 불가(false).
    public bool IsBlockReachable(int index)
    {
        if (!IsBlockAlive(index)) return false;
        BlockData blk = _blocksNative[index];
        int col = blk.GridCol, row = blk.GridRow;
        return GetGridIndex(col - 1, row) < 0 ||
               GetGridIndex(col + 1, row) < 0 ||
               GetGridIndex(col, row - 1) < 0 ||
               GetGridIndex(col, row + 1) < 0;
    }

    public bool CanBallDamageBlock(int blockIndex, int ballColorIndex)
    {
        if (!IsBlockAlive(blockIndex)) return false;

        BlockData blk = _blocksNative[blockIndex];
        switch (blk.Type)
        {
            case CellType.Normal:
                return ballColorIndex == blk.ColorIndex;

            case CellType.HpCell:
                if (blk.GroupId < 0 || blk.GroupId >= _hpGroups.Length) return false;
                HpBlockGroup group = _hpGroups[blk.GroupId];
                if (!group.IsAlive) return false;
                return group.Kind switch
                {
                    HpBlockKind.Color => group.DamageByAnyColor || ballColorIndex == group.DamageColorIndex,
                    HpBlockKind.ColorGate => ballColorIndex == group.DamageColorIndex,
                    HpBlockKind.Pillar => true,
                    HpBlockKind.Box => true,
                    HpBlockKind.Stone => true,
                    HpBlockKind.Key => true,
                    HpBlockKind.Wood => false,
                    HpBlockKind.Question => false,
                    _ => false,
                };

            default:
                return false;
        }
    }


    /// <summary>
    /// 공이 블럭에 충돌했으나 데미지를 주지 못했을 때 호출 (다른 색 반사).
    /// 피격 연출(펀치 스케일 등)을 트리거하기 위한 알림.
    /// </summary>
    public void NotifyBlockHitNoDamage(int blockIndex)
    {
        if (!IsBlockAlive(blockIndex)) return;
        OnBlockHitNoDamage?.Invoke(blockIndex);
    }

    public bool ShouldConsumeBallOnHit(int blockIndex)
    {
        if (!IsBlockAlive(blockIndex)) return false;

        BlockData blk = _blocksNative[blockIndex];
        return blk.Type switch
        {
            CellType.Normal => true,
            CellType.HpCell => ShouldConsumeBallOnHpCell(blk),
            _ => false,
        };
    }

    private bool ShouldEmitKilledEvent() => _suppressKilledEventDepth <= 0;

    int CountAliveHpCellsInGroup(int groupId)
    {
        int count = 0;
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (!blk.IsAlive) continue;
            if (blk.Type != CellType.HpCell || blk.GroupId != groupId) continue;
            count++;
        }
        return count;
    }

    static bool TryIntersectRayAabb(Ray ray, float3 min, float3 max, out float distance)
    {
        distance = 0f;

        float tMin = 0f;
        float tMax = float.MaxValue;

        if (!TryIntersectRayAxis(ray.origin.x, ray.direction.x, min.x, max.x, ref tMin, ref tMax)) return false;
        if (!TryIntersectRayAxis(ray.origin.y, ray.direction.y, min.y, max.y, ref tMin, ref tMax)) return false;
        if (!TryIntersectRayAxis(ray.origin.z, ray.direction.z, min.z, max.z, ref tMin, ref tMax)) return false;

        distance = tMin >= 0f ? tMin : tMax;
        return distance >= 0f;
    }

    static bool TryIntersectRayAxis(float origin, float direction, float min, float max, ref float tMin, ref float tMax)
    {
        if (Mathf.Abs(direction) < 0.000001f)
            return origin >= min && origin <= max;

        float invDir = 1f / direction;
        float t1 = (min - origin) * invDir;
        float t2 = (max - origin) * invDir;

        if (t1 > t2)
            (t1, t2) = (t2, t1);

        tMin = Mathf.Max(tMin, t1);
        tMax = Mathf.Min(tMax, t2);
        return tMin <= tMax;
    }

    // ═════════════════════════════════════════════════════════════
    //  이벤트 (연출 시스템과 디커플링)
    // ═════════════════════════════════════════════════════════════
    public System.Action<int, int, int> OnHpBlockDamaged;   // (groupId, currentHp, maxHp)
    public System.Action<int> OnHpBlockDestroyed; // (groupId)
    public System.Action<int, HpBlockTemplate> OnKeyHpTemplateDestroyed; // (groupId, keyTemplate)
    public System.Action<int, int, int> OnCurtainProgress;  // (curtainId, current, required)
    public System.Action<int> OnCurtainOpened;    // (curtainId)
    /// <summary>블럭이 소멸될 때 발생. 인자: (월드 위치, CellType, HpBlockTemplate, 색상 엔트리, 회전)
    /// HpCell이 아닌 경우 HpBlockTemplate은 null, rotation은 Quaternion.identity.</summary>
    public System.Action<Vector3, CellType, HpBlockTemplate, StageColorEntry, Quaternion> OnBlockKilled;
    /// <summary>블록이 모두 소멸되어 스테이지가 재로드될 때 발생.</summary>
    public System.Action OnStageReloaded;
    /// <summary>블럭이 공에 맞았으나 파괴되지 않았을 때 발생. 인자: (blockIndex)</summary>
    public System.Action<int> OnBlockHitNoDamage;

    /// <summary>Key HP 템플릿 파괴 이벤트 구독.</summary>
    public void RegisterOnKeyTemplateDestroyed(System.Action<int, HpBlockTemplate> callback)
    {
        if (callback == null) return;
        OnKeyHpTemplateDestroyed += callback;
    }

    /// <summary>Key HP 템플릿 파괴 이벤트 구독 해제.</summary>
    public void UnregisterOnKeyTemplateDestroyed(System.Action<int, HpBlockTemplate> callback)
    {
        if (callback == null) return;
        OnKeyHpTemplateDestroyed -= callback;
    }

    // ═════════════════════════════════════════════════════════════
    //  내부 유틸
    // ═════════════════════════════════════════════════════════════

    /// <summary>
    /// StageData.Cells가 비어있을 때 기본 그리드를 자동 생성.
    /// 에디터에서 StageData를 아직 편집하지 않아도 씬을 확인할 수 있게 해주는 폴백.
    /// </summary>
    /// <summary>
    /// StageData.Cells가 비어있을 때 레일 위 기본 그리드를 자동 생성.
    /// 미러는 LoadStage()가 MirrorBelow를 보고 별도 처리함.
    /// </summary>
    void GenerateDefaultCells(StageData stage)
    {
        stage.Cells = new System.Collections.Generic.List<CellDef>();
        int colorCount = GetColorCount(stage);

        for (int r = 0; r < stage.Rows; r++)
            for (int c = 0; c < stage.Cols; c++)
            {
                stage.Cells.Add(new CellDef
                {
                    GridPos = new UnityEngine.Vector2Int(c, r),
                    ColorIndex = UnityEngine.Random.Range(0, colorCount),
                    Type = CellType.Normal,
                    GroupId = -1,
                });
            }
    }

    void InitRendering()
    {
        RebuildColorMaterials(_initialStage);

        Vector3 meshSize = _blockMesh.bounds.size;
        _blockMeshInvSize = new Vector3(
            meshSize.x > 0f ? 1f / meshSize.x : 1f,
            meshSize.y > 0f ? 1f / meshSize.y : 1f,
            meshSize.z > 0f ? 1f / meshSize.z : 1f
        );
        _cachedMeshRotation = Quaternion.Euler(_blockMeshRotation);
    }

    void DrawBlocks()
    {
        if (_colorBucketCounts == null || _colorMaterials == null) return;
        if (_blockInstancingMpb == null) _blockInstancingMpb = new MaterialPropertyBlock();

        for (int c = 0; c < _colorBucketCounts.Length; c++)
        {
            Material mat = _colorMaterials[c];
            StageColorEntry paletteEntry = GetPaletteEntry(_currentStage, c);

            for (int b = 0; b < NormalBlockVisualVBucketCount; b++)
            {
                int cnt = _colorBucketCounts[c][b];
                if (cnt <= 0) continue;

                if (b == 0)
                {
                    Graphics.DrawMeshInstanced(
                        _blockMesh, 0, mat,
                        _colorBucketMatrices[c][b], cnt);
                }
                else
                {
                    float vMul = NormalBlockVisualBucketToVMul(b);
                    ApplyHSVVScaledBlockColors(mat, paletteEntry, vMul, _blockInstancingMpb);
                    Graphics.DrawMeshInstanced(
                        _blockMesh, 0, mat,
                        _colorBucketMatrices[c][b], cnt, _blockInstancingMpb);
                }
            }
        }
    }

    void RebuildMatrixCache()
    {
        _cachedMeshRotation = Quaternion.Euler(_blockMeshRotation);

        for (int c = 0; c < _colorBucketCounts.Length; c++)
        {
            for (int b = 0; b < NormalBlockVisualVBucketCount; b++)
                _colorBucketCounts[c][b] = 0;
        }

        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (!blk.IsAlive) continue;
            if (blk.Type == CellType.HpCell) continue; // HP는 오버레이(UI)로 구분 표시

            float3 center = (blk.Min + blk.Max) * 0.5f;
            float3 size = blk.Max - blk.Min;
            Vector3 meshLocalSize = RemapWorldSizeToMeshLocal(
                new Vector3(size.x, size.y, size.z),
                _cachedMeshRotation);
            int ci = ClampColorIndex(blk.ColorIndex);
            int vb = blk.NormalBlockVisualVBucket;
            if (vb < 0 || vb >= NormalBlockVisualVBucketCount) vb = 0;

            // 피격 펀치 스케일 반영 (렌더링 전용)
            float punchScale = 1f;
            if (_blockHitPunchTimers.TryGetValue(i, out float timer))
            {
                float t = timer / _hitPunchDuration; // 0→1 (남은 비율)
                float punch = Mathf.Sin(t * Mathf.PI) * _hitPunchStrength.x;
                punchScale = 1f + punch;
            }

            float superCupScale = 1f;
            Quaternion superCupRotation = Quaternion.identity;
            Vector3 superCupPositionOffset = Vector3.zero;
            if (_superCupBlockVisualStates.TryGetValue(i, out SuperCupBlockVisualState visualState))
            {
                superCupScale = Mathf.Max(0.0001f, visualState.ScaleMultiplier);
                superCupRotation = Quaternion.AngleAxis(visualState.RotationDegrees, Vector3.forward);
                if (visualState.ApplyPositionOffset)
                    superCupPositionOffset = new Vector3(0f, visualState.PositionYOffset, 0f);
            }

            ref int bucketCount = ref _colorBucketCounts[ci][vb];
            _colorBucketMatrices[ci][vb][bucketCount++] = Matrix4x4.TRS(
                new Vector3(center.x, center.y, center.z) + superCupPositionOffset,
                superCupRotation * _cachedMeshRotation,
                new Vector3(
                    meshLocalSize.x * _blockMeshInvSize.x * punchScale * superCupScale,
                    meshLocalSize.y * _blockMeshInvSize.y * punchScale * superCupScale,
                    meshLocalSize.z * _blockMeshInvSize.z * punchScale * superCupScale)
            );
        }
    }

    /// <summary>
    /// 월드 기준 블럭 크기(size)를 메쉬 로컬 축으로 재매핑한다.
    /// blockMeshRotation이 90도 단위일 때 CellSizeZ(월드 Z 두께)가 시각적으로 일관되게 유지된다.
    /// </summary>
    static Vector3 RemapWorldSizeToMeshLocal(Vector3 worldSize, Quaternion meshRotation)
    {
        Vector3 lx = meshRotation * Vector3.right;
        Vector3 ly = meshRotation * Vector3.up;
        Vector3 lz = meshRotation * Vector3.forward;

        int wx = DominantWorldAxisIndex(lx);
        int wy = DominantWorldAxisIndex(ly);
        int wz = DominantWorldAxisIndex(lz);

        float sx = GetAxis(worldSize, wx);
        float sy = GetAxis(worldSize, wy);
        float sz = GetAxis(worldSize, wz);
        return new Vector3(sx, sy, sz);
    }

    static int DominantWorldAxisIndex(Vector3 v)
    {
        float ax = Mathf.Abs(v.x);
        float ay = Mathf.Abs(v.y);
        float az = Mathf.Abs(v.z);
        if (ax >= ay && ax >= az) return 0;
        if (ay >= az) return 1;
        return 2;
    }

    static float GetAxis(Vector3 v, int axisIndex)
    {
        return axisIndex == 0 ? v.x : axisIndex == 1 ? v.y : v.z;
    }

    BlockData BuildBlockData(CellDef cell, int col, int row, bool isAlive, StageData stage)
    {
        float3 size = new float3(_cellSize.x, _cellSize.y, _cellSize.z);
        byte vBucket = 0;
        if (_normalBlockVisualVVariationEnabled
            && _normalBlockVisualVVariationFraction > 0f
            && cell.Type == CellType.Normal
            && isAlive
            && UnityEngine.Random.value < _normalBlockVisualVVariationFraction)
        {
            vBucket = (byte)UnityEngine.Random.Range(1, NormalBlockVisualVBucketCount);
        }

        return new BlockData
        {
            Min = CalcMin(col, row, size),
            Max = CalcMax(col, row, size),
            ColorIndex = Mathf.Clamp(cell.ColorIndex, 0, GetColorCount(stage) - 1),
            NormalBlockVisualVBucket = vBucket,
            IsAlive = isAlive,
            Type = cell.Type,
            GroupId = cell.GroupId,
            GridCol = col,
            GridRow = row,
            RevealByHpGroupId = cell.HiddenByHpGroupId,
        };
    }

    bool ShouldConsumeBallOnHpCell(BlockData blk)
    {
        if (blk.GroupId < 0 || blk.GroupId >= _hpGroups.Length) return false;
        HpBlockGroup group = _hpGroups[blk.GroupId];
        if (!group.IsAlive) return false;
        return group.Kind == HpBlockKind.Color
            || group.Kind == HpBlockKind.ColorGate;
    }
    float3 CalcMin(int col, int row, float3 size)
    {
        float3 center = CalcCenter(col, row);
        float3 half = size * 0.5f;
        return center - half;
    }

    float3 CalcMax(int col, int row, float3 size)
    {
        float3 center = CalcCenter(col, row);
        float3 half = size * 0.5f;
        return center + half;
    }

    int RowToGridSlot(int row) => row;

    float RowToWorldY(int row, float originY, float stepY) => originY + row * stepY;

    float3 CalcCenter(int col, int row)
    {
        float stepY = _cellSize.y + _cellGap.y;
        return new float3(
            _gridOrigin.x + col * (_cellSize.x + _cellGap.x),
            RowToWorldY(row, _gridOrigin.y, stepY),
            _gridOrigin.z
        );
    }

    /// <summary>
    /// 바운스 영역 크기와 그리드 열/행 수를 기반으로 셀 XY 크기를 자동 계산.
    /// 그리드 밀도에 따라 확대/축소 모두 가능하며, Z는 같은 비율로 함께 스케일한다.
    /// </summary>
    Vector3 CalcAutoCellSize()
    {
        float cellXY = _baseCellSize;
        if (_ballManager != null)
        {
            Vector3 boundsMin = _ballManager.BoundsMin;
            Vector3 boundsMax = _ballManager.BoundsMax;
            float boundsWidth = (boundsMax.x - boundsMin.x) - (_boundsPadding.x + _boundsPadding.y);
            float boundsHeight = (boundsMax.y - boundsMin.y) - (_boundsPadding.z + _boundsPadding.w);
            float cellFromWidth = _gridCols > 0 ? boundsWidth / _gridCols : _baseCellSize;
            float cellFromHeight = _gridRows > 0 ? boundsHeight / _gridRows : _baseCellSize;
            cellXY = Mathf.Min(cellFromWidth, cellFromHeight);
        }
        CellScaleRatio = _baseCellSize > 0f ? cellXY / _baseCellSize : 1f;
        float cellZ = Mathf.Max(0.0001f, _cellSizeZ * CellScaleRatio);
        return new Vector3(cellXY, cellXY, cellZ);
    }

    void AlignGridOriginToBounceBottomCenter()
    {
        Vector3 boundsMin = _ballManager.BoundsMin;
        Vector3 boundsMax = _ballManager.BoundsMax;

        // padding 적용된 영역
        float paddedMinX = boundsMin.x + _boundsPadding.x;
        float paddedMaxX = boundsMax.x - _boundsPadding.y;
        float paddedMinY = boundsMin.y + _boundsPadding.z;
        float paddedMaxY = boundsMax.y - _boundsPadding.w;

        float paddedCenterX = (paddedMinX + paddedMaxX) * 0.5f;
        float paddedCenterY = (paddedMinY + paddedMaxY) * 0.5f;

        float stepX = _cellSize.x + _cellGap.x;
        float stepY = _cellSize.y + _cellGap.y;

        // 그리드 전체 크기의 절반
        float halfGridWidth = (_gridCols - 1) * stepX * 0.5f;
        float halfGridHeight = (_gridRows - 1) * stepY * 0.5f;

        // 그리드 중앙 == padded 영역 중앙
        _gridOrigin.x = paddedCenterX - halfGridWidth;
        _gridOrigin.y = paddedCenterY - halfGridHeight;
    }

    int GetGridIndex(int col, int row)
    {
        if (_gridIndex == null) return -1;
        int totalRows = _gridRows;
        int slot = RowToGridSlot(row);
        if (col < 0 || col >= _gridCols || slot < 0 || slot >= totalRows) return -1;
        return _gridIndex[col, slot];
    }

    bool IsCellInCurtain(int col, int row, int curtainId)
    {
        if (curtainId < 0 || curtainId >= _curtains.Length) return false;
        foreach (var gp in _curtains[curtainId].Def.CoveredCells)
            if (gp.x == col && gp.y == row) return true;
        return false;
    }

    int CountAlive()
    {
        int count = 0;
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (!blk.IsAlive) continue;
            if (blk.Type == CellType.HpCell
                && blk.GroupId >= 0 && blk.GroupId < _hpGroups.Length
                && _hpGroups[blk.GroupId].Kind == HpBlockKind.Wood)
                continue;
            count++;
        }
        return count;
    }

    bool IsHpGroupAlive(int groupId)
    {
        if (_hpGroups == null || groupId < 0 || groupId >= _hpGroups.Length) return false;
        return _hpGroups[groupId].IsAlive;
    }

    void RevealHiddenBlocksForHpGroup(int hpGroupId)
    {
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (!blk.IsAlive && blk.Type == CellType.Normal && blk.RevealByHpGroupId == hpGroupId)
                ReviveHiddenBlock(i, blk);
        }
        _spatialHashDirty = true; // 새로 공개된 블럭이 즉시 충돌에 참여하도록
    }

    /// <summary>Stone 파괴 시: 이미 살아있는 아래 블럭의 RevealByHpGroupId를 해제하고 중력 트리거.</summary>
    void ReleaseStoneGravityHold(int hpGroupId)
    {
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (blk.IsAlive && blk.Type == CellType.Normal && blk.RevealByHpGroupId == hpGroupId)
            {
                blk.RevealByHpGroupId = -1;
                blk.IsCoveredByStone = false;
                _blocksNative[i] = blk;
            }
        }
        _spatialHashDirty = true; // Stone 해제된 블럭이 즉시 충돌에 참여하도록
    }

    //== 퀘스쳔 블럭 파괴시,
    void ReleaseQuestionHold(int hpGroupId)
    {
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            // IsAlive=false이고 IsCoveredByQuestion인 히든 블럭을 공개
            if (!blk.IsAlive && blk.IsCoveredByQuestion && blk.RevealByHpGroupId == hpGroupId)
            {
                blk.IsCoveredByQuestion = false;
                blk.RevealByHpGroupId = -1;
                _blocksNative[i] = blk;
                ReviveHiddenBlock(i, blk); // ← 살려내기
            }
        }
        _spatialHashDirty = true;
    }
    void ReviveHiddenBlock(int blockIndex, BlockData blk)
    {
        if (blk.IsAlive) return;

        blk.IsAlive = true;
        _blocksNative[blockIndex] = blk;
        _aliveCount++;
        _dirtyMatrices = true;

        int totalRows = _gridRows;
        int slot = RowToGridSlot(blk.GridRow);
        if (blk.GridCol >= 0 && blk.GridCol < _gridCols && slot >= 0 && slot < totalRows)
            _gridIndex[blk.GridCol, slot] = blockIndex;
    }

    int GetColorCount(StageData stage)
    {
        if (stage != null && stage.ColorPalette != null && stage.ColorPalette.Count > 0)
            return stage.ColorPalette.Count;
        return BallManager.ColorCount;
    }

    /// <summary>ColorIndex에 해당하는 블럭 색상 반환. 팔레트가 없으면 white.</summary>
    public Color GetBlockColor(int colorIndex)
    {
        if (_colorMaterials == null || _colorMaterials.Length == 0)
            return Color.white;
        int ci = Mathf.Clamp(colorIndex, 0, _colorMaterials.Length - 1);
        return _colorMaterials[ci] != null
            ? _colorMaterials[ci].GetColor("_BaseColor")
            : Color.white;
    }

    /// <summary>ColorIndex에 해당하는 StageColorEntry 반환. 팔레트가 없으면 fallback 생성.</summary>
    public StageColorEntry GetBlockColorEntry(int colorIndex)
    {
        return GetPaletteEntry(_currentStage, colorIndex);
    }

    int ClampColorIndex(int colorIndex)
    {
        if (_colorMaterials == null || _colorMaterials.Length == 0)
            return 0;
        return Mathf.Clamp(colorIndex, 0, _colorMaterials.Length - 1);
    }

    void RebuildColorMaterials(StageData stage)
    {
        if (_colorMaterials != null)
        {
            foreach (var mat in _colorMaterials)
                if (mat != null) Destroy(mat);
        }

        int colorCount = GetColorCount(stage);
        _colorMaterials = new Material[colorCount];
        _colorBucketMatrices = new Matrix4x4[colorCount][][];
        _colorBucketCounts = new int[colorCount][];

        for (int i = 0; i < colorCount; i++)
        {
            StageColorEntry entry = GetPaletteEntry(stage, i);
            Material mat = new Material(_blockMaterial);
            mat.enableInstancing = true;

            mat.SetColor("_BaseColor", entry.BlockBaseColor);
            mat.SetColor("_Color", entry.BlockBaseColor);
            if (mat.HasProperty("_ColorDimExtra")) mat.SetColor("_ColorDimExtra", entry.BlockShadeColor);
            if (mat.HasProperty("_FlatSpecularColor")) mat.SetColor("_FlatSpecularColor", entry.BlockHdrColor);

            _colorMaterials[i] = mat;
            _colorBucketCounts[i] = new int[NormalBlockVisualVBucketCount];
            _colorBucketMatrices[i] = new Matrix4x4[NormalBlockVisualVBucketCount][];
            for (int b = 0; b < NormalBlockVisualVBucketCount; b++)
                _colorBucketMatrices[i][b] = new Matrix4x4[256];
        }
    }

    /// <summary>버킷 1~8을 [1-strength, 1+strength] 구간의 V 배율로 매핑.</summary>
    float NormalBlockVisualBucketToVMul(int bucket)
    {
        if (bucket <= 0) return 1f;
        float s = _normalBlockVisualVStrength;
        float lo = 1f - s, hi = 1f + s;
        float t = (bucket - 1) / 7f;
        return Mathf.Lerp(lo, hi, t);
    }

    static Color ScaleColorHSVMulV(Color c, float vMul)
    {
        float h, s, v;
        Color.RGBToHSV(c, out h, out s, out v);
        v = Mathf.Max(1e-4f, v * vMul);
        Color o = Color.HSVToRGB(h, s, v);
        o.a = c.a;
        return o;
    }

    void ApplyHSVVScaledBlockColors(Material mat, StageColorEntry entry, float vMul, MaterialPropertyBlock mpb)
    {
        Color baseC = ScaleColorHSVMulV(entry.BlockBaseColor, vMul);
        mpb.SetColor(BaseColorId, baseC);
        mpb.SetColor(ColorId, baseC);
        if (mat.HasProperty(ColorDimExtraId))
            mpb.SetColor(ColorDimExtraId, ScaleColorHSVMulV(entry.BlockShadeColor, vMul));
        if (mat.HasProperty(FlatSpecularColorId))
            mpb.SetColor(FlatSpecularColorId, ScaleColorHSVMulV(entry.BlockHdrColor, vMul));
    }

    StageColorEntry GetPaletteEntry(StageData stage, int index)
    {
        if (stage != null && stage.ColorPalette != null && stage.ColorPalette.Count > 0)
            return stage.ColorPalette[Mathf.Clamp(index, 0, stage.ColorPalette.Count - 1)];

        int fallbackIdx = Mathf.Clamp(index, 0, BallManager.ColorCount - 1);
        return new StageColorEntry
        {
            Name = $"Fallback {fallbackIdx}",
            BallColor = BallManager.Colors[fallbackIdx],
            BlockBaseColor = BallManager.Colors[fallbackIdx],
            BlockShadeColor = Color.Lerp(BallManager.Colors[fallbackIdx], Color.black, 0.25f),
            BlockHdrColor = BallManager.Colors[fallbackIdx] * 1.4f,
        };
    }
    void RebuildHpTemplateViews(StageData stage, Dictionary<int, int> hpGroupIdToIndex)
    {
        ClearHpTemplateViews();

        if (stage == null || stage.PlacedHpTemplates == null || stage.PlacedHpTemplates.Count == 0)
            return;

        EnsureHpTemplateViewRoot();
        var runtime = new List<HpTemplateViewRuntime>(stage.PlacedHpTemplates.Count);

        for (int i = 0; i < stage.PlacedHpTemplates.Count; i++)
        {
            PlacedHpTemplateDef placed = stage.PlacedHpTemplates[i];
            if (placed == null || placed.Template == null || placed.Template.ViewPrefab == null)
                continue;
            if (!hpGroupIdToIndex.TryGetValue(placed.HpGroupId, out int groupIndex))
                continue;

            _hpGroups[groupIndex].Template = placed.Template;

            GameObject viewGo = Instantiate(placed.Template.ViewPrefab, _hpTemplateViewRoot);
            _hpGroups[groupIndex].ViewRoot = viewGo.transform;
            BaseTemplate baseTemplate = viewGo.GetComponent<BaseTemplate>();
            ApplyTemplateMaterialVariantIfNeeded(viewGo, groupIndex, stage);

            if (_hpGroups[groupIndex].Kind == HpBlockKind.Stone && viewGo.transform.childCount >= 2)
            {
                _hpGroups[groupIndex].StoneChildA = viewGo.transform.GetChild(0).gameObject;
                _hpGroups[groupIndex].StoneChildB = viewGo.transform.GetChild(1).gameObject;
            }

            Quaternion baseRotation = viewGo.transform.localRotation;
            Vector3 baseScale = viewGo.transform.localScale;
            Vector3 baseBoundsSize = CalcRendererBoundsInfo(
                viewGo,
                out Vector3 baseBoundsLocalCenter,
                out Vector3 baseBoundsLocalMin,
                out Vector3 baseBoundsLocalMax);
            int clampedTurns = Mathf.Clamp(placed.RotationQuarterTurns, 0, 3); // 추가
            Quaternion placementRotation = Quaternion.Euler(0f, 0f, -90f * clampedTurns);
            Quaternion viewOffsetRotation = Quaternion.Euler(placed.Template.ViewEulerOffset);
            Quaternion labelZeroPlacementWorldRotation = CalcLabelZeroPlacementWorldRotation(baseTemplate, viewGo.transform, baseRotation, viewOffsetRotation);

            Vector3 boundsForScale = baseBoundsSize;
            if ((clampedTurns & 1) == 1)
                boundsForScale = new Vector3(baseBoundsSize.y, baseBoundsSize.x, baseBoundsSize.z);
            ColorBarGate colorBarGateRef = null;

            if (_hpGroups[groupIndex].Kind == HpBlockKind.ColorGate)
            {
                StageColorEntry entry = GetPaletteEntry(stage, _hpGroups[groupIndex].DamageColorIndex);
                colorBarGateRef = viewGo.GetComponentInChildren<ColorBarGate>(true);
                if (colorBarGateRef != null)
                {
                    colorBarGateRef.SetBarGateMat(entry);
                    colorBarGateRef.SetDamageableDirection(clampedTurns);

                    //== HP 연동 구독 ==
                    int capturedGroupIndex = groupIndex;
                    System.Action<int, int, int> damageHandler = null;
                    System.Action<int> destroyHandler = null;

                    damageHandler = (groupId, currentHp, maxHp) =>
                    {
                        if (groupId == capturedGroupIndex)
                            colorBarGateRef.SetBarGateBlendShape(currentHp, maxHp);
                    };
                    destroyHandler = (groupId) =>
                    {
                        if (groupId == capturedGroupIndex)
                        {
                            colorBarGateRef.OnGateDestroyed();
                            OnHpBlockDamaged -= damageHandler;
                            OnHpBlockDestroyed -= destroyHandler;
                        }
                    };

                    OnHpBlockDamaged += damageHandler;
                    OnHpBlockDestroyed += destroyHandler;
                }
            }

            viewGo.name = $"HP_Template_{placed.Template.TemplateId}_{groupIndex}";
            HPTemplateBlock hpTemplateBlock = viewGo.GetComponent<HPTemplateBlock>();
            HPTemplateBlock_Old oldHpTemplateBlock = viewGo.GetComponent<HPTemplateBlock_Old>();
            Transform hpPunchScaleTarget = ResolveHpPunchScaleTarget(viewGo.transform, hpTemplateBlock, oldHpTemplateBlock);
            var viewRuntime = new HpTemplateViewRuntime
            {
                Root = viewGo.transform,
                Template = baseTemplate,
                GroupIndex = groupIndex,
                Kind = _hpGroups[groupIndex].Kind,
                PlacementRotation = placementRotation,
                ViewOffsetRotation = viewOffsetRotation,
                BaseRotation = baseRotation,
                BaseScale = baseScale,
                BaseBoundsSize = boundsForScale,
                BaseBoundsLocalCenter = baseBoundsLocalCenter,
                BaseBoundsLocalMin = baseBoundsLocalMin,
                BaseBoundsLocalMax = baseBoundsLocalMax,
                LabelZeroPlacementWorldRotation = labelZeroPlacementWorldRotation,
                Offset = placed.Template.ViewOffset,
                FitToGroupBounds = placed.Template.FitViewToGroupBounds,
                ViewScaleMultiplier = placed.Template.ViewScaleMultiplier,
                ColorBarGate = colorBarGateRef,
                HpPunchScaleTarget = hpPunchScaleTarget,
                HpPunchScaleOriginalScale = ResolveHpPunchScaleOriginalScale(hpPunchScaleTarget, hpTemplateBlock, oldHpTemplateBlock),
                OldHpTemplateBlock = oldHpTemplateBlock,
            };

            if (TryGetHpGroupBounds(groupIndex, out float3 min, out float3 max))
            {
                Vector3 groupSize = new Vector3(
                    Mathf.Max(0.0001f, max.x - min.x),
                    Mathf.Max(0.0001f, max.y - min.y),
                    Mathf.Max(0.0001f, max.z - min.z)
                );
                Quaternion finalRotation = viewRuntime.PlacementRotation * viewRuntime.ViewOffsetRotation * viewRuntime.BaseRotation;
                Vector3 fitScale = CalcHpTemplateFitScale(viewRuntime, groupSize, finalRotation);
                CacheOldHpTemplateOriginalScale(viewRuntime, CalcHpTemplateFinalScale(viewRuntime, fitScale));
            }

            runtime.Add(viewRuntime);
        }

        _hpTemplateViews = runtime.ToArray();
        _hpTemplateViewsByGroupIndex = new HpTemplateViewRuntime[_hpGroups.Length];
        for (int i = 0; i < _hpTemplateViews.Length; i++)
        {
            HpTemplateViewRuntime view = _hpTemplateViews[i];
            if (view.GroupIndex >= 0 && view.GroupIndex < _hpTemplateViewsByGroupIndex.Length)
                _hpTemplateViewsByGroupIndex[view.GroupIndex] = view;
        }
    }
    void ApplyTemplateMaterialVariantIfNeeded(GameObject viewGo, int groupIndex, StageData stage)
    {
        if (viewGo == null) return;
        if (_hpGroups == null || groupIndex < 0 || groupIndex >= _hpGroups.Length) return;

        HpBlockGroup group = _hpGroups[groupIndex];
        if (group.Kind != HpBlockKind.Color) return;

        int colorIndex = Mathf.Clamp(group.DamageColorIndex, 0, GetColorCount(stage) - 1);
        StageColorEntry entry = GetPaletteEntry(stage, colorIndex);
        var renderers = viewGo.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0) return;

        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;

            Material[] shared = r.sharedMaterials;
            if (shared == null || shared.Length == 0) continue;
            var replaced = new Material[shared.Length];

            for (int mi = 0; mi < shared.Length; mi++)
            {
                replaced[mi] = GetOrCreateTemplateTintMaterial(shared[mi], colorIndex, entry);
            }

            r.sharedMaterials = replaced;
        }
    }

    Material GetOrCreateTemplateTintMaterial(Material source, int colorIndex, StageColorEntry entry)
    {
        if (source == null) return null;

        var key = new TemplateMaterialKey(source.GetInstanceID(), colorIndex);
        if (_templateTintMaterialCache.TryGetValue(key, out Material cached) && cached != null)
            return cached;

        Material inst = new Material(source);
        if (inst.HasProperty("_BaseColor")) inst.SetColor("_BaseColor", entry.BlockBaseColor);
        if (inst.HasProperty("_Color")) inst.SetColor("_Color", entry.BlockBaseColor);
        // FlatKit StylizedSurface: Color Shaded는 모드/키워드별로 분리 슬롯을 사용한다.
        if (inst.HasProperty("_ColorDimExtra")) inst.SetColor("_ColorDimExtra", entry.BlockShadeColor);
        if (inst.HasProperty("_FlatSpecularColor")) inst.SetColor("_FlatSpecularColor", entry.BlockHdrColor);

        _templateTintMaterialCache[key] = inst;
        _templateTintMaterialInstances.Add(inst);
        return inst;
    }

    void ClearTemplateTintMaterialCache()
    {
        for (int i = 0; i < _templateTintMaterialInstances.Count; i++)
        {
            Material mat = _templateTintMaterialInstances[i];
            if (mat != null) Destroy(mat);
        }

        _templateTintMaterialInstances.Clear();
        _templateTintMaterialCache.Clear();
    }

    void ClearHpTemplateViews()
    {
        if (_hpTemplateViews != null)
        {
            for (int i = 0; i < _hpTemplateViews.Length; i++)
            {
                var view = _hpTemplateViews[i];
                if (view?.Root != null)
                    Destroy(view.Root.gameObject);
            }
        }

        _hpTemplateViews = null;
        _hpTemplateViewsByGroupIndex = null;
    }

    void EnsureHpTemplateViewRoot()
    {
        if (_hpTemplateViewRoot != null) return;

        var go = new GameObject("HpTemplateViewRoot");
        _hpTemplateViewRoot = go.transform;
        _hpTemplateViewRoot.SetParent(transform, false);
    }

    void EnsureCurtainTemplateViewRoot()
    {
        if (_curtainTemplateViewRoot != null) return;

        var go = new GameObject("CurtainTemplateViewRoot");
        _curtainTemplateViewRoot = go.transform;
        _curtainTemplateViewRoot.SetParent(transform, false);
    }

    void RebuildCurtainTemplateViews(StageData stage, Dictionary<int, int> curtainGroupIdToIndex)
    {
        ClearCurtainTemplateViews();

        if (stage == null || stage.PlacedCurtainTemplates == null || stage.PlacedCurtainTemplates.Count == 0)
            return;

        EnsureCurtainTemplateViewRoot();
        var runtime = new List<CurtainTemplateViewRuntime>(stage.PlacedCurtainTemplates.Count);

        for (int i = 0; i < stage.PlacedCurtainTemplates.Count; i++)
        {
            PlacedCurtainTemplateDef placed = stage.PlacedCurtainTemplates[i];
            if (placed == null || placed.Template == null || placed.Template.ViewPrefab == null)
                continue;
            if (!curtainGroupIdToIndex.TryGetValue(placed.CurtainGroupId, out int curtainIndex))
                continue;

            _curtains[curtainIndex].Template = placed.Template;

            GameObject viewGo = Instantiate(placed.Template.ViewPrefab, _curtainTemplateViewRoot);
            _curtains[curtainIndex].ViewRoot = viewGo.transform;
            BaseTemplate curtainBaseTemplate = viewGo.GetComponent<BaseTemplate>();
            Quaternion baseRotation = viewGo.transform.localRotation;
            Vector3 baseScale = viewGo.transform.localScale;
            Vector3 baseBoundsSize = CalcRendererBoundsInfo(viewGo, out Vector3 baseBoundsLocalCenter);
            Quaternion placementRotation = Quaternion.Euler(0f, 0f, 90f * Mathf.Clamp(placed.RotationQuarterTurns, 0, 3));
            Quaternion viewOffsetRotation = Quaternion.Euler(placed.Template.ViewEulerOffset);
            viewGo.name = $"Curtain_Template_{placed.Template.TemplateId}_{curtainIndex}";

            runtime.Add(new CurtainTemplateViewRuntime
            {
                Root = viewGo.transform,
                Template = curtainBaseTemplate,
                CurtainIndex = curtainIndex,
                PlacementRotation = placementRotation,
                ViewOffsetRotation = viewOffsetRotation,
                BaseRotation = baseRotation,
                BaseScale = baseScale,
                BaseBoundsSize = baseBoundsSize,
                BaseBoundsLocalCenter = baseBoundsLocalCenter,
                Offset = placed.Template.ViewOffset,
                FitToGroupBounds = placed.Template.FitViewToGroupBounds,
                ViewScaleMultiplier = placed.Template.ViewScaleMultiplier,
            });
        }

        _curtainTemplateViews = runtime.ToArray();
    }

    void ClearCurtainTemplateViews()
    {
        if (_curtainTemplateViews != null)
        {
            for (int i = 0; i < _curtainTemplateViews.Length; i++)
            {
                var view = _curtainTemplateViews[i];
                if (view?.Root != null)
                    Destroy(view.Root.gameObject);
            }
        }

        _curtainTemplateViews = null;
    }

    void UpdateCurtainTemplateViews()
    {
        if (_curtainTemplateViews == null || _curtainTemplateViews.Length == 0 || _curtains == null) return;

        for (int i = 0; i < _curtainTemplateViews.Length; i++)
        {
            CurtainTemplateViewRuntime view = _curtainTemplateViews[i];
            if (view?.Root == null) continue;
            if (view.CurtainIndex < 0 || view.CurtainIndex >= _curtains.Length)
            {
                SetTemplateViewActive(view, false);
                continue;
            }

            CurtainState curtain = _curtains[view.CurtainIndex];
            if (curtain.IsOpen || !TryGetCurtainGroupBounds(view.CurtainIndex, out float3 min, out float3 max))
            {
                SetTemplateViewActive(view, false);
                continue;
            }

            SetTemplateViewActive(view, true);
            if (view.Template != null)
            {
                int remainingCount = curtain.Def.RequiredCount - curtain.CurrentCount;
                if (view.LastDisplayedRemainingCount != remainingCount)
                {
                    view.LastDisplayedRemainingCount = remainingCount;
                    view.Template.SetText(remainingCount.ToString());
                }
            }
            float3 center = (min + max) * 0.5f;
            Vector3 groupSize = new Vector3(
                Mathf.Max(0.0001f, max.x - min.x),
                Mathf.Max(0.0001f, max.y - min.y),
                Mathf.Max(0.0001f, max.z - min.z)
            );
            Vector3 fitScale = view.FitToGroupBounds
                ? new Vector3(
                    groupSize.x / Mathf.Max(0.0001f, view.BaseBoundsSize.x),
                    groupSize.y / Mathf.Max(0.0001f, view.BaseBoundsSize.y),
                    1f
                )
                : Vector3.one;
            Quaternion finalRotation = view.PlacementRotation * view.ViewOffsetRotation * view.BaseRotation;
            Vector3 finalScale = new Vector3(
                view.BaseScale.x * view.ViewScaleMultiplier.x * fitScale.x,
                view.BaseScale.y * view.ViewScaleMultiplier.y * fitScale.y,
                view.BaseScale.z * view.ViewScaleMultiplier.z * fitScale.z
            );
            Vector3 offsetWorld = finalRotation * view.Offset;
            view.Root.localScale = finalScale;
            // 템플릿 Z는 월드 기준으로만 제어한다(프리팹 local rotation 영향 배제).
            Vector3 centerWorld = new Vector3(center.x, center.y, center.z) + offsetWorld;
            Vector3 centerToRoot = finalRotation * Vector3.Scale(view.BaseBoundsLocalCenter, finalScale);
            Vector3 rootWorldPos = centerWorld - centerToRoot;
            rootWorldPos.z = centerWorld.z - (groupSize.z * 0.5f);
            view.Root.SetPositionAndRotation(rootWorldPos, finalRotation);

            curtain.ViewRoot = view.Root;
        }
    }

    bool TryGetCurtainGroupBounds(int curtainIndex, out float3 min, out float3 max)
    {
        min = new float3(float.MaxValue, float.MaxValue, float.MaxValue);
        max = new float3(float.MinValue, float.MinValue, float.MinValue);

        if (curtainIndex < 0 || curtainIndex >= _curtains.Length) return false;
        CurtainDef def = _curtains[curtainIndex].Def;
        if (def.CoveredCells == null || def.CoveredCells.Count == 0) return false;

        float3 size = new float3(_cellSize.x, _cellSize.y, _cellSize.z);
        foreach (var gp in def.CoveredCells)
        {
            min = math.min(min, CalcMin(gp.x, gp.y, size));
            max = math.max(max, CalcMax(gp.x, gp.y, size));
        }
        return true;
    }
    public int RotationQuarterTurns;
    public float offSetSizeColorGate = 2f;
    private float offSetTextSize = 9f;      //== 텍스트 오프셋 ==
    void UpdateHpTemplateViews()
    {
        if (_hpTemplateViews == null || _hpTemplateViews.Length == 0 || _hpGroups == null) return;

        for (int i = 0; i < _hpTemplateViews.Length; i++)
        {
            HpTemplateViewRuntime view = _hpTemplateViews[i];
            if (view?.Root == null) continue;
            if (view.GroupIndex < 0 || view.GroupIndex >= _hpGroups.Length)
            {
                SetTemplateViewActive(view, false);
                continue;
            }

            bool isColorGate = _hpGroups[view.GroupIndex].Kind == HpBlockKind.ColorGate;
            bool isColor = _hpGroups[view.GroupIndex].Kind == HpBlockKind.Color;
            bool isQuestion = _hpGroups[view.GroupIndex].Kind == HpBlockKind.Question;
            bool isWood = _hpGroups[view.GroupIndex].Kind == HpBlockKind.Wood;

            if (!_hpGroups[view.GroupIndex].IsAlive)
            {
                if ((!view.IsPunchScalePlaying && !isColorGate) || (!view.IsPunchScalePlaying && !isColor))
                    SetTemplateViewActive(view, false);
                continue;
            }

            float3 min, max;
            if (!TryGetHpGroupBounds(view.GroupIndex, out min, out max))
            {
                SetTemplateViewActive(view, false);
                continue;
            }

            SetTemplateViewActive(view, true);
            if (view.Template != null)
            {
                int currentHp = _hpGroups[view.GroupIndex].CurrentHp;
                if (view.LastDisplayedHp != currentHp)
                {
                    view.LastDisplayedHp = currentHp;
                    view.Template.SetText(currentHp.ToString());
                }
            }

            float3 center = (min + max) * 0.5f;
            Vector3 groupSize = new Vector3(
                Mathf.Max(0.0001f, max.x - min.x),
                Mathf.Max(0.0001f, max.y - min.y),
                Mathf.Max(0.0001f, max.z - min.z)
            );

            Quaternion finalRotation = view.PlacementRotation * view.ViewOffsetRotation * view.BaseRotation;
            //== fitScale 계산 ==
            Vector3 fitScale = CalcHpTemplateFitScale(view, groupSize, finalRotation);
            Vector3 finalScale = CalcHpTemplateFinalScale(view, fitScale);
            CacheOldHpTemplateOriginalScale(view, finalScale);

            Vector3 offsetWorld = finalRotation * view.Offset;

            if (!view.IsPunchScalePlaying && isColor)
                view.Root.localScale = finalScale;

            Vector3 rootWorldPos = Vector3.one;

            if (isColor)
            {
                Vector3 centerWorld = new Vector3(center.x, center.y, center.z) + offsetWorld;
                Vector3 centerToRoot = finalRotation * Vector3.Scale(view.BaseBoundsLocalCenter, finalScale);
                rootWorldPos = centerWorld - centerToRoot;
                rootWorldPos.z = max.z - CalcHpTemplateBoundsWorldMaxZOffset(view, finalRotation, finalScale);

                int cellColCount = Mathf.RoundToInt(groupSize.x / _cellSize.x);
                int cellRowCount = Mathf.RoundToInt(groupSize.y / _cellSize.y);
                int count = Mathf.Max(cellColCount, cellRowCount);

                if (view.Template != null)
                {
                    float invX = fitScale.x > 0.0001f ? 1f / fitScale.x : 1f;
                    float invY = fitScale.y > 0.0001f ? 1f / fitScale.y : 1f;
                    view.Template.SetLabelScale(new Vector3(invX / offSetTextSize, invY / offSetTextSize, invY / offSetTextSize));
                }
            }
            else
            {
                Vector3 centerWorld = new Vector3(center.x, center.y, center.z) + offsetWorld;
                Vector3 centerToRoot = finalRotation * Vector3.Scale(view.BaseBoundsLocalCenter, finalScale);
                rootWorldPos = centerWorld - centerToRoot;
                if (isQuestion)
                    rootWorldPos.z = center.z - (groupSize.z * 0.32f);
                else if (isWood)
                    rootWorldPos.z = center.z - (groupSize.z * 0.25f);
                else
                    rootWorldPos.z = center.z - (groupSize.z * 0.5f);
            }
            view.Root.SetPositionAndRotation(rootWorldPos, finalRotation);
            ApplyLabelZeroPlacementWorldRotation(view);

            if (isColorGate && view.ColorBarGate != null)
            {
                view.ColorBarGate.SetHeaderBoundsSize(new Vector2(_cellSize.x * 2f, _cellSize.y * 2f));

                int cellColCount = Mathf.RoundToInt(groupSize.x / _cellSize.x);
                int cellRowCount = Mathf.RoundToInt(groupSize.y / _cellSize.y);
                bool horizontalGate = cellColCount >= cellRowCount;
                float barLength = horizontalGate
                    ? Mathf.Max(0.0001f, groupSize.x - (_cellSize.x * 2f))
                    : Mathf.Max(0.0001f, groupSize.y - (_cellSize.y * 2f));
                float barCrossSize = horizontalGate ? groupSize.y : groupSize.x;
                int count = horizontalGate
                    ? Mathf.Max(1, cellColCount - 2)
                    : Mathf.Max(1, cellRowCount - 2);

                view.ColorBarGate.SetBarBoundsSize(barLength, barCrossSize);
                if (!view.ColorBarGate.LidAnimating)
                    view.ColorBarGate.SetColorBarLid(count);

                Bounds headBounds = view.ColorBarGate.header_Mat.bounds;
                Vector3 targetHeadCenter = headBounds.center;
                switch (view.ColorBarGate.damagableDirType)
                {
                    case DirectionType.Left:
                        targetHeadCenter.x = max.x - headBounds.extents.x;
                        targetHeadCenter.y = center.y;
                        break;
                    case DirectionType.Right:
                        targetHeadCenter.x = min.x + headBounds.extents.x;
                        targetHeadCenter.y = center.y;
                        break;
                    case DirectionType.Up:
                        targetHeadCenter.x = center.x;
                        targetHeadCenter.y = min.y + headBounds.extents.y;
                        break;
                    case DirectionType.Down:
                        targetHeadCenter.x = center.x;
                        targetHeadCenter.y = max.y - headBounds.extents.y;
                        break;
                }


                Vector3 headCenterOffset = headBounds.center - view.ColorBarGate.transform.position;
                view.ColorBarGate.transform.position = new Vector3(
                    targetHeadCenter.x - headCenterOffset.x,
                    targetHeadCenter.y - headCenterOffset.y,
                    view.ColorBarGate.transform.position.z
                );
            }
        }
    }

    private static void SetTemplateViewActive(HpTemplateViewRuntime view, bool isActive)
    {
        if (view == null || view.Root == null) return;
        if (view.IsVisible == isActive && view.Root.gameObject.activeSelf == isActive) return;
        view.IsVisible = isActive;
        view.Root.gameObject.SetActive(isActive);
    }

    private static void SetTemplateViewActive(CurtainTemplateViewRuntime view, bool isActive)
    {
        if (view == null || view.Root == null) return;
        if (view.IsVisible == isActive && view.Root.gameObject.activeSelf == isActive) return;
        view.IsVisible = isActive;
        view.Root.gameObject.SetActive(isActive);
    }

    private static Quaternion CalcLabelZeroPlacementWorldRotation(
        BaseTemplate template,
        Transform root,
        Quaternion baseRotation,
        Quaternion viewOffsetRotation)
    {
        if (template == null || template.LabelText == null || root == null)
            return Quaternion.identity;

        Quaternion labelRotationRelativeToRoot = Quaternion.Inverse(root.rotation) * template.LabelText.transform.rotation;
        return viewOffsetRotation * baseRotation * labelRotationRelativeToRoot;
    }

    private static void ApplyLabelZeroPlacementWorldRotation(HpTemplateViewRuntime view)
    {
        if (view?.Template == null || view.Template.LabelText == null)
            return;

        view.Template.LabelText.transform.rotation = view.LabelZeroPlacementWorldRotation;
    }

    private static Vector3 CalcHpTemplateFitScale(HpTemplateViewRuntime view, Vector3 groupSize, Quaternion finalRotation)
    {
        if (view == null || !view.FitToGroupBounds)
            return Vector3.one;

        float worldXScale = groupSize.x / Mathf.Max(0.0001f, view.BaseBoundsSize.x);
        float worldYScale = groupSize.y / Mathf.Max(0.0001f, view.BaseBoundsSize.y);
        float worldZScale = view.Kind == HpBlockKind.Color
            ? groupSize.z / Mathf.Max(0.0001f, view.BaseBoundsSize.z)
            : 1f;

        return new Vector3(
            ResolveLocalAxisFitScale(finalRotation * Vector3.right, worldXScale, worldYScale, worldZScale),
            ResolveLocalAxisFitScale(finalRotation * Vector3.up, worldXScale, worldYScale, worldZScale),
            ResolveLocalAxisFitScale(finalRotation * Vector3.forward, worldXScale, worldYScale, worldZScale)
        );
    }

    private static float ResolveLocalAxisFitScale(Vector3 worldAxis, float worldXScale, float worldYScale, float worldZScale)
    {
        int axisIndex = DominantWorldAxisIndex(worldAxis);
        return axisIndex == 0 ? worldXScale : axisIndex == 1 ? worldYScale : worldZScale;
    }

    private static float CalcHpTemplateBoundsWorldMaxZOffset(
        HpTemplateViewRuntime view,
        Quaternion finalRotation,
        Vector3 finalScale)
    {
        if (view == null)
            return 0f;

        Vector3 min = view.BaseBoundsLocalMin;
        Vector3 max = view.BaseBoundsLocalMax;
        float maxZ = float.MinValue;

        AccumulateBoundsCornerWorldZ(min.x, min.y, min.z);
        AccumulateBoundsCornerWorldZ(min.x, min.y, max.z);
        AccumulateBoundsCornerWorldZ(min.x, max.y, min.z);
        AccumulateBoundsCornerWorldZ(min.x, max.y, max.z);
        AccumulateBoundsCornerWorldZ(max.x, min.y, min.z);
        AccumulateBoundsCornerWorldZ(max.x, min.y, max.z);
        AccumulateBoundsCornerWorldZ(max.x, max.y, min.z);
        AccumulateBoundsCornerWorldZ(max.x, max.y, max.z);

        return maxZ == float.MinValue ? 0f : maxZ;

        void AccumulateBoundsCornerWorldZ(float x, float y, float z)
        {
            Vector3 local = new Vector3(x, y, z);
            Vector3 offset = finalRotation * Vector3.Scale(local, finalScale);
            if (offset.z > maxZ)
                maxZ = offset.z;
        }
    }

    private static Vector3 CalcHpTemplateFinalScale(HpTemplateViewRuntime view, Vector3 fitScale)
    {
        if (view == null)
            return Vector3.one;

        return new Vector3(
            view.BaseScale.x * view.ViewScaleMultiplier.x * fitScale.x,
            view.BaseScale.y * view.ViewScaleMultiplier.y * fitScale.y,
            view.BaseScale.z * view.ViewScaleMultiplier.z * fitScale.z
        );
    }

    private static void CacheOldHpTemplateOriginalScale(HpTemplateViewRuntime view, Vector3 finalScale)
    {
        if (view == null || view.OldHpTemplateOriginalScaleInitialized)
            return;

        if (view.OldHpTemplateBlock == null)
            return;

        view.OldHpTemplateBlock.originalScale = finalScale;
        view.HpPunchScaleOriginalScale = finalScale;
        view.OldHpTemplateOriginalScaleInitialized = true;
    }

    private static Transform ResolveHpPunchScaleTarget(
        Transform root,
        HPTemplateBlock hpTemplateBlock,
        HPTemplateBlock_Old oldHpTemplateBlock)
    {
        if (hpTemplateBlock != null && hpTemplateBlock.childObj != null)
            return hpTemplateBlock.childObj;

        if (oldHpTemplateBlock != null)
            return oldHpTemplateBlock.transform;

        return root;
    }

    private static Vector3 ResolveHpPunchScaleOriginalScale(
        Transform target,
        HPTemplateBlock hpTemplateBlock,
        HPTemplateBlock_Old oldHpTemplateBlock)
    {
        if (oldHpTemplateBlock != null)
            return oldHpTemplateBlock.originalScale;

        if (hpTemplateBlock != null)
            return Vector3.one;

        return target != null ? target.localScale : Vector3.one;
    }

    //== 컬러게이트중 왼쪽 오른쪽 위쪽 아래 위치를 가져오는 함수 == 
    Vector3 GetHpGroupCellCenter(int groupIndex, HpGroupCellDirection direction)
    {
        int minCol = int.MaxValue, maxCol = int.MinValue;
        int minRow = int.MaxValue, maxRow = int.MinValue;
        int minColRow = 0, maxColRow = 0;

        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (blk.Type != CellType.HpCell || blk.GroupId != groupIndex) continue;

            if (blk.GridCol < minCol) { minCol = blk.GridCol; minColRow = blk.GridRow; }
            if (blk.GridCol > maxCol) { maxCol = blk.GridCol; maxColRow = blk.GridRow; }
            if (blk.GridRow < minRow) minRow = blk.GridRow;
            if (blk.GridRow > maxRow) maxRow = blk.GridRow;
        }

        if (minCol == int.MaxValue) return Vector3.zero;

        //== Top/Bottom은 가로 중앙 col 사용 ==
        int midCol = (minCol + maxCol) / 2;

        int col, row;
        switch (direction)
        {
            case HpGroupCellDirection.Left: col = minCol; row = minColRow; break;
            case HpGroupCellDirection.Right: col = maxCol; row = maxColRow; break;
            case HpGroupCellDirection.Bottom: col = midCol; row = minRow; break;
            case HpGroupCellDirection.Top: col = midCol; row = maxRow; break;
            default: return Vector3.zero;
        }

        float3 c = CalcCenter(col, row);
        return new Vector3(c.x, c.y, c.z);
    }

    //== 현재 점유하고 있는 Hp 블럭의 가로 세로 길이 == 
    public (int cols, int rows) GetHpGroupCellDimensions(int groupIndex)
    {
        float3 min, max;
        if (!TryGetHpGroupBounds(groupIndex, out min, out max))
            return (0, 0);

        int cols = Mathf.RoundToInt((max.x - min.x) / _cellSize.x);
        int rows = Mathf.RoundToInt((max.y - min.y) / _cellSize.y);
        return (cols, rows);
    }

    //== 칠해진 모든 셀의 가로 세로 가운트 ==
    public (int cols, int rows) GetStagePaintedDimensions()
    {
        if (_currentStage == null || _currentStage.Cells == null || _currentStage.Cells.Count == 0)
            return (0, 0);

        int minCol = int.MaxValue, maxCol = int.MinValue;
        int minRow = int.MaxValue, maxRow = int.MinValue;

        foreach (var cell in _currentStage.Cells)
        {
            if (cell.GridPos.x < minCol) minCol = cell.GridPos.x;
            if (cell.GridPos.x > maxCol) maxCol = cell.GridPos.x;
            if (cell.GridPos.y < minRow) minRow = cell.GridPos.y;
            if (cell.GridPos.y > maxRow) maxRow = cell.GridPos.y;
        }

        if (minCol == int.MaxValue) return (0, 0);
        return (maxCol - minCol + 1, maxRow - minRow + 1);
    }
    public enum HpGroupCellDirection { Left, Right, Bottom, Top }
    //== 열쇠 뷰포트에 접근 == 
    public Transform GetKeyViewRoot(int groupId)
    {
        if (_hpGroups == null || groupId < 0 || groupId >= _hpGroups.Length) return null;
        return _hpGroups[groupId].ViewRoot;
    }

    // ── 디버그 기즈모 ─────────────────────────────────────────────
    void OnDrawGizmosSelected()
    {
        if (!_blocksNative.IsCreated) return;

        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (!blk.IsAlive) continue;

            float3 c = (blk.Min + blk.Max) * 0.5f;
            float3 s = blk.Max - blk.Min;

            Gizmos.color = blk.Type switch
            {
                CellType.HpCell => new Color(1f, 0.5f, 0f, 0.5f),
                _ => new Color(1f, 1f, 1f, 0.3f),
            };
            Gizmos.DrawWireCube(new Vector3(c.x, c.y, c.z), new Vector3(s.x, s.y, s.z));
        }
    }

    private readonly struct HpCellRef
    {
        public readonly int Index;
        public readonly int Col;
        public readonly int Row;

        public HpCellRef(int index, int col, int row)
        {
            Index = index;
            Col = col;
            Row = row;
        }
    }

    private sealed class HpTemplateViewRuntime
    {
        public Transform Root;
        public BaseTemplate Template;
        public int GroupIndex;
        public HpBlockKind Kind;
        public Quaternion PlacementRotation;
        public Quaternion ViewOffsetRotation;
        public Quaternion BaseRotation;
        public Vector3 BaseScale;
        public Vector3 BaseBoundsSize;
        public Vector3 BaseBoundsLocalCenter;
        public Vector3 BaseBoundsLocalMin;
        public Vector3 BaseBoundsLocalMax;
        public Quaternion LabelZeroPlacementWorldRotation;
        public Vector3 Offset;
        public bool FitToGroupBounds;
        public Vector3 ViewScaleMultiplier;
        public ColorBarGate ColorBarGate;
        public Transform HpPunchScaleTarget;
        public Vector3 HpPunchScaleOriginalScale;
        public HPTemplateBlock_Old OldHpTemplateBlock;
        public bool IsVisible;
        public int LastDisplayedHp = int.MinValue;
        public bool IsPunchScalePlaying;
        public bool OldHpTemplateOriginalScaleInitialized;
    }

    private sealed class CurtainTemplateViewRuntime
    {
        public Transform Root;
        public BaseTemplate Template;
        public int CurtainIndex;
        public Quaternion PlacementRotation;
        public Quaternion ViewOffsetRotation;
        public Quaternion BaseRotation;
        public Vector3 BaseScale;
        public Vector3 BaseBoundsSize;
        public Vector3 BaseBoundsLocalCenter;
        public Vector3 Offset;
        public bool FitToGroupBounds;
        public Vector3 ViewScaleMultiplier;
        public bool IsVisible;
        public int LastDisplayedRemainingCount = int.MinValue;
    }

    private readonly struct TemplateMaterialKey
    {
        public readonly int SourceMaterialId;
        public readonly int ColorIndex;

        public TemplateMaterialKey(int sourceMaterialId, int colorIndex)
        {
            SourceMaterialId = sourceMaterialId;
            ColorIndex = colorIndex;
        }
    }
}

// ================================================================
//  메인 스레드 전용 런타임 상태 클래스
// ================================================================

public class HpBlockGroup
{
    public int Id;
    public int MaxHp;
    public int CurrentHp;
    public HpBlockKind Kind;
    public bool DamageByAnyColor;
    public int DamageColorIndex;
    /// <summary>이 그룹에 배치된 HpBlockTemplate. LoadStage 완료 후 설정됨.</summary>
    public HpBlockTemplate Template;
    /// <summary>씬에 배치된 ViewPrefab의 Transform. 파티클 위치/회전을 동기화하는 데 사용.</summary>
    public Transform ViewRoot;
    public bool IsAlive => CurrentHp > 0;

    // ── Stone 전용: 프리팹 자식 오브젝트 2개 (HP 상태에 따라 토글) ──
    /// <summary>Stone 프리팹의 첫 번째 자식 (HP가 2→1이 되면 비활성).</summary>
    public GameObject StoneChildA;
    /// <summary>Stone 프리팹의 두 번째 자식 (HP가 0이 되면 비활성 — KillHpGroup에서 처리).</summary>
    public GameObject StoneChildB;

    public HpBlockGroup(int id, int maxHp, HpBlockKind kind, bool damageByAnyColor, int damageColorIndex)
    {
        Id = id;
        MaxHp = maxHp;
        CurrentHp = maxHp;
        Kind = kind;
        DamageByAnyColor = damageByAnyColor;
        DamageColorIndex = damageColorIndex;
    }
}

public class CurtainState
{
    public CurtainDef Def;
    public int CurrentCount;
    public bool IsOpen => CurrentCount >= Def.RequiredCount;
    public CurtainTemplate Template;
    public Transform ViewRoot;

    public CurtainState(CurtainDef def)
    {
        Def = def;
        CurrentCount = 0;
    }
}

