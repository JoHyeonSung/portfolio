using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

// ================================================================
//  BlockLayoutBuilder
//
//  에디터 전용 스테이지 제작 툴.
//  그리드 패턴을 시각적으로 설계하고 StageData ScriptableObject로 저장.
//
//  런타임에는 사용되지 않음 — BlockManager.LoadStage(StageData)가 대체.
// ================================================================
public class BlockLayoutBuilder : MonoBehaviour
{
    // ── 연결 대상 ─────────────────────────────────────────────────
    [Header("Export Target")]
    [SerializeField] private StageData   _targetStage;
    [SerializeField] private BlockManager _blockManager;
    [SerializeField] private BallManager  _ballManager;

    // ── 그리드 설정 ───────────────────────────────────────────────
    [Header("Grid Settings")]
    [SerializeField] private int     _cols      = 6;
    [SerializeField] private int     _rows      = 10;
    [SerializeField] private float   _baseCellSize = 1.5f;
    [SerializeField] private float   _cellSizeZ = 1.5f; // _baseCellSize 기준 Z 두께(자동 스케일 비율에 정비례)
    [SerializeField] private Vector3 _cellGap   = new Vector3(0f, 0f, 0f);
    [SerializeField] private bool    _mirrorBelowRail = true;
    [SerializeField] private float   _railY     = 0f;

    [Header("Bounds Padding (left / right / bottom / top)")]
    [SerializeField] private Vector4 _boundsPadding = new Vector4(1f, 1f, 1f, 1f);

    // ── 커튼 편집 ─────────────────────────────────────────────────
    [Header("Curtain Definitions (exported to StageData)")]
    [SerializeField] private List<CurtainDef> _curtains = new();

    // ── HP 블럭 편집 ──────────────────────────────────────────────
    [Header("HP Block Definitions (exported to StageData)")]
    [SerializeField] private List<HpBlockDef> _hpBlocks = new();

    // ═════════════════════════════════════════════════════════════
    //  런타임: 에디터에서 "Preview in Play Mode" 버튼 전용
    // ═════════════════════════════════════════════════════════════
    public void PreviewInPlayMode()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[BlockLayoutBuilder] 플레이 모드에서만 실행 가능합니다.");
            return;
        }

        StageData temp = BuildTempStageData();
        _blockManager.LoadStage(temp);
    }

    // ═════════════════════════════════════════════════════════════
    //  에디터 전용: StageData로 내보내기
    // ═════════════════════════════════════════════════════════════
#if UNITY_EDITOR
    /// <summary>현재 설정을 _targetStage ScriptableObject에 저장.</summary>
    public void ExportToStageData()
    {
        if (_targetStage == null)
        {
            Debug.LogError("[BlockLayoutBuilder] Target Stage가 지정되지 않았습니다.");
            return;
        }

        Undo.RecordObject(_targetStage, "Export Layout to StageData");

        Vector3 cellSize = CalcAutoCellSize();
        Vector3 origin = CalcGridOrigin();

        _targetStage.Cols        = _cols;
        _targetStage.Rows        = _rows;
        _targetStage.GridOrigin  = origin;
        _targetStage.CellSize    = cellSize;
        _targetStage.CellGap     = _cellGap;
        _targetStage.MirrorBelow = _mirrorBelowRail;
        _targetStage.RailY       = _railY;
        _targetStage.HpBlocks    = new List<HpBlockDef>(_hpBlocks);
        _targetStage.Curtains    = new List<CurtainDef>(_curtains);
        _targetStage.Cells       = BuildCellDefs();

        EditorUtility.SetDirty(_targetStage);
        AssetDatabase.SaveAssets();

        Debug.Log($"[BlockLayoutBuilder] {_targetStage.name} 에 {_targetStage.Cells.Count}개 셀 내보내기 완료.");
    }
#endif

    // ═════════════════════════════════════════════════════════════
    //  셀 빌드 (공통)
    // ═════════════════════════════════════════════════════════════
    List<CellDef> BuildCellDefs()
    {
        var cells = new List<CellDef>(_cols * _rows);

        for (int r = 0; r < _rows; r++)
        for (int c = 0; c < _cols; c++)
        {
            cells.Add(new CellDef
            {
                GridPos    = new Vector2Int(c, r),
                ColorIndex = UnityEngine.Random.Range(0, BallManager.Colors.Length),
                Type       = CellType.Normal,
                GroupId    = -1,
            });
        }

        return cells;
    }

    StageData BuildTempStageData()
    {
        var temp = ScriptableObject.CreateInstance<StageData>();
        Vector3 cellSize = CalcAutoCellSize();
        Vector3 origin = CalcGridOrigin();
        temp.Cols        = _cols;
        temp.Rows        = _rows;
        temp.GridOrigin  = origin;
        temp.CellSize    = cellSize;
        temp.CellGap     = _cellGap;
        temp.MirrorBelow = _mirrorBelowRail;
        temp.RailY       = _railY;
        temp.Cells       = BuildCellDefs();
        temp.HpBlocks    = new List<HpBlockDef>(_hpBlocks);
        temp.Curtains    = new List<CurtainDef>(_curtains);
        return temp;
    }

    // ═════════════════════════════════════════════════════════════
    //  Bounds 기반 그리드 원점 계산
    // ═════════════════════════════════════════════════════════════
    Vector3 CalcAutoCellSize()
    {
        float cellXY = _baseCellSize;
        if (_ballManager != null)
        {
            Vector3 boundsMin = _ballManager.BoundsMin;
            Vector3 boundsMax = _ballManager.BoundsMax;
            float boundsWidth = (boundsMax.x - boundsMin.x) - (_boundsPadding.x + _boundsPadding.y);
            float boundsHeight = (boundsMax.y - boundsMin.y) - (_boundsPadding.z + _boundsPadding.w);
            float cellFromWidth = _cols > 0 ? boundsWidth / _cols : _baseCellSize;
            float cellFromHeight = _rows > 0 ? boundsHeight / _rows : _baseCellSize;
            cellXY = Mathf.Min(cellFromWidth, cellFromHeight);
        }

        float cellScaleRatio = _baseCellSize > 0f ? cellXY / _baseCellSize : 1f;
        float cellZ = Mathf.Max(0.0001f, _cellSizeZ * cellScaleRatio);
        return new Vector3(cellXY, cellXY, cellZ);
    }

    Vector3 CalcGridOrigin()
    {
        if (_ballManager == null)
            return Vector3.zero;

        Vector3 boundsMin = _ballManager.BoundsMin;
        Vector3 boundsMax = _ballManager.BoundsMax;

        float paddedMinX = boundsMin.x + _boundsPadding.x;
        float paddedMaxX = boundsMax.x - _boundsPadding.y;
        float paddedMinY = boundsMin.y + _boundsPadding.z;
        float paddedMaxY = boundsMax.y - _boundsPadding.w;

        float paddedCenterX = (paddedMinX + paddedMaxX) * 0.5f;
        float paddedCenterY = (paddedMinY + paddedMaxY) * 0.5f;

        Vector3 cellSize = CalcAutoCellSize();
        float stepX = cellSize.x + _cellGap.x;
        float stepY = cellSize.y + _cellGap.y;

        float halfGridWidth  = (_cols - 1) * stepX * 0.5f;
        float halfGridHeight = (_rows - 1) * stepY * 0.5f;

        return new Vector3(
            paddedCenterX - halfGridWidth,
            paddedCenterY - halfGridHeight,
            0f
        );
    }

    // ═════════════════════════════════════════════════════════════
    //  Gizmo 프리뷰
    // ═════════════════════════════════════════════════════════════
#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (Application.isPlaying) return;

        // Bounds 영역 표시
        if (_ballManager != null)
        {
            Vector3 boundsMin = _ballManager.BoundsMin;
            Vector3 boundsMax = _ballManager.BoundsMax;

            // 전체 bounds
            Gizmos.color = new Color(0f, 1f, 1f, 0.15f);
            Gizmos.DrawWireCube(
                (boundsMin + boundsMax) * 0.5f,
                boundsMax - boundsMin
            );

            // padding 적용된 영역
            float paddedMinX = boundsMin.x + _boundsPadding.x;
            float paddedMaxX = boundsMax.x - _boundsPadding.y;
            float paddedMinY = boundsMin.y + _boundsPadding.z;
            float paddedMaxY = boundsMax.y - _boundsPadding.w;

            Vector3 paddedCenter = new Vector3(
                (paddedMinX + paddedMaxX) * 0.5f,
                (paddedMinY + paddedMaxY) * 0.5f,
                (boundsMin.z + boundsMax.z) * 0.5f
            );
            Vector3 paddedSize = new Vector3(
                paddedMaxX - paddedMinX,
                paddedMaxY - paddedMinY,
                boundsMax.z - boundsMin.z
            );

            Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
            Gizmos.DrawWireCube(paddedCenter, paddedSize);
        }

        // 그리드 셀 표시
        Vector3 origin = CalcGridOrigin();
        Vector3 cellSize = CalcAutoCellSize();

        for (int r = 0; r < _rows; r++)
        for (int c = 0; c < _cols; c++)
        {
            Vector3 pos = new Vector3(
                origin.x + c * (cellSize.x + _cellGap.x),
                origin.y + r * (cellSize.y + _cellGap.y),
                origin.z
            );

            Gizmos.color = new Color(1f, 1f, 1f, 0.25f);
            Gizmos.DrawCube(pos, cellSize);
            Gizmos.color = new Color(1f, 1f, 1f, 0.6f);
            Gizmos.DrawWireCube(pos, cellSize);
        }

        // 커튼 영역 표시
        foreach (var curtain in _curtains)
        {
            Gizmos.color = new Color(0.5f, 0f, 1f, 0.3f);
            foreach (var gp in curtain.CoveredCells)
            {
                Vector3 pos = new Vector3(
                    origin.x + gp.x * (cellSize.x + _cellGap.x),
                    origin.y + gp.y * (cellSize.y + _cellGap.y),
                    origin.z
                );
                Gizmos.DrawCube(pos, cellSize);
            }
        }

        // 레일 미러 기준선
        if (_mirrorBelowRail)
        {
            Handles.color = new Color(1f, 1f, 0f, 0.4f);
            float lineLeft  = _ballManager != null ? _ballManager.BoundsMin.x : origin.x - 1f;
            float lineRight = _ballManager != null ? _ballManager.BoundsMax.x : origin.x + _cols * (cellSize.x + _cellGap.x);
            Handles.DrawLine(
                new Vector3(lineLeft,  _railY, 0f),
                new Vector3(lineRight, _railY, 0f),
                1.5f
            );
        }
    }
#endif

    // 내부 임시 구조체
    private struct PlacementTemp
    {
        public Vector2Int GridPos;
        public int ColorIndex;
        public PlacementTemp(int col, int row, int color)
        {
            GridPos    = new Vector2Int(col, row);
            ColorIndex = color;
        }
    }
}

// ================================================================
//  커스텀 에디터
// ================================================================
#if UNITY_EDITOR
[CustomEditor(typeof(BlockLayoutBuilder))]
public class BlockLayoutBuilderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        BlockLayoutBuilder builder = (BlockLayoutBuilder)target;

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("─── Editor Tools ───", EditorStyles.centeredGreyMiniLabel);

        EditorGUILayout.Space(4);

        if (GUILayout.Button("▶  Preview in Play Mode"))
            builder.PreviewInPlayMode();

        EditorGUILayout.Space(4);

        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button("💾  Export to StageData Asset"))
                builder.ExportToStageData();
        }
    }
}
#endif
