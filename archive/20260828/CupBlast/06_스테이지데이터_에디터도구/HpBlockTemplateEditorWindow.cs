using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class HpBlockTemplateEditorWindow : EditorWindow
{
    private enum PaintLayer { Occupied, Damageable, Erase }

    // ── 그리드 상수 ───────────────────────────────────────────────
    private const int   GridSize  = 29;             // -14 ~ +14
    private const int   Center    = GridSize / 2;   // 14
    private const float CellPx    = 22f;            // 셀 한 칸 픽셀
    private const float RowLabelW = 30f;            // 행 번호 영역 너비
    private const float ColLabelH = 18f;            // 열 번호 영역 높이

    // ── 색상 ─────────────────────────────────────────────────────
    private static readonly Color ColOccupied   = new Color(0.20f, 0.78f, 1.00f, 0.85f);
    private static readonly Color ColDamageable = new Color(1.00f, 0.55f, 0.20f, 0.95f);
    private static readonly Color ColEmpty      = new Color(0.20f, 0.20f, 0.20f, 1.00f);
    private static readonly Color ColGrid       = new Color(0.50f, 0.50f, 0.50f, 0.50f);
    private static readonly Color ColAxis       = new Color(1.00f, 0.85f, 0.30f, 0.85f);

    // ── 상태 ─────────────────────────────────────────────────────
    [SerializeField] private HpBlockTemplate _template;
    [SerializeField] private PaintLayer      _paintLayer = PaintLayer.Occupied;
    [SerializeField] private Vector2         _scroll;

    private bool _isDragging;
    private int  _lastCol = -1;
    private int  _lastRow = -1;

    private float GridPxW => GridSize * CellPx;
    private float GridPxH => GridSize * CellPx;

    // ─────────────────────────────────────────────────────────────
    [MenuItem("CupBlast/HP Template Editor")]
    public static void Open()
    {
        var w = GetWindow<HpBlockTemplateEditorWindow>("HP Template Editor");
        w.minSize = new Vector2(500f, 560f);
        w.Show();
    }

    public static void OpenWithTemplate(HpBlockTemplate template)
    {
        var w = GetWindow<HpBlockTemplateEditorWindow>("HP Template Editor");
        w.minSize = new Vector2(500f, 560f);
        w.Show();
        if (template != null) w._template = template;
    }

    // ─────────────────────────────────────────────────────────────
    //  OnGUI
    // ─────────────────────────────────────────────────────────────
    private void OnGUI()
    {
        DrawHeader();
        if (_template == null)
        {
            EditorGUILayout.HelpBox("템플릿을 선택하세요.", MessageType.Info);
            return;
        }
        DrawLegend();

        // 헤더 영역 끝 Y
        float headerBottom = GUILayoutUtility.GetLastRect().yMax + 4f;
        float availH = position.height - headerBottom - 40f;
        availH = Mathf.Max(availH, 120f);

        DrawGridArea(headerBottom, availH);

        // 푸터
        GUILayout.Space(availH + 8f);
        EditorGUILayout.HelpBox(
            "Anchor = (0,0).  범위: -14 ~ +14.  노란선 = 0축.\n" +
            "Damageable은 Occupied에 자동 포함됩니다.",
            MessageType.None);

        // 드래그 종료
        if (Event.current.type == EventType.MouseUp && Event.current.button == 0)
        {
            _isDragging = false;
            _lastCol = -1; _lastRow = -1;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  헤더
    // ─────────────────────────────────────────────────────────────
    private void DrawHeader()
    {
        EditorGUILayout.LabelField("HP Block Template Shape Editor", EditorStyles.boldLabel);
        _template   = (HpBlockTemplate)EditorGUILayout.ObjectField(
                        "Template", _template, typeof(HpBlockTemplate), false);
        _paintLayer = (PaintLayer)EditorGUILayout.EnumPopup("Paint Layer", _paintLayer);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Clear Occupied",   GUILayout.Height(22f))) ClearList(_template?.OccupiedCells);
        if (GUILayout.Button("Clear Damageable", GUILayout.Height(22f))) ClearList(_template?.DamageableCells);
        if (GUILayout.Button("Reset Single",     GUILayout.Height(22f)) && _template != null)
        {
            Undo.RecordObject(_template, "Reset HP Template Shape");
            _template.OccupiedCells   = new List<Vector2Int> { Vector2Int.zero };
            _template.DamageableCells = new List<Vector2Int> { Vector2Int.zero };
            EditorUtility.SetDirty(_template);
        }
        EditorGUILayout.EndHorizontal();
    }

    // ─────────────────────────────────────────────────────────────
    //  범례
    // ─────────────────────────────────────────────────────────────
    private void DrawLegend()
    {
        EditorGUILayout.Space(3f);
        EditorGUILayout.BeginHorizontal("box");
        LegendItem(ColOccupied,   "Occupied");
        LegendItem(ColDamageable, "Damageable");
        LegendItem(ColEmpty,      "Empty");
        LegendItem(ColAxis,       "Axis(0)");
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(2f);
    }

    private void LegendItem(Color c, string label)
    {
        Rect r = GUILayoutUtility.GetRect(13f, 13f, GUILayout.Width(13f), GUILayout.Height(13f));
        EditorGUI.DrawRect(r, c);
        GUILayout.Label(label, EditorStyles.miniLabel, GUILayout.Width(68f));
    }

    // ─────────────────────────────────────────────────────────────
    //  그리드 영역
    // ─────────────────────────────────────────────────────────────
    private void DrawGridArea(float top, float availH)
    {
        // 스크롤뷰 외부 Rect
        var scrollViewRect = new Rect(0, top, position.width, availH);

        // 스크롤 내용 크기 = 열라벨 + 그리드
        float contentW = RowLabelW + GridPxW + 2f;
        float contentH = ColLabelH + GridPxH + 2f;

        _scroll = GUI.BeginScrollView(scrollViewRect, _scroll,
            new Rect(0, 0, contentW, contentH), false, false);

        Event evt = Event.current;

        // ── 열 번호 (상단 행) ─────────────────────────────────────
        var colStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 8 };
        for (int col = 0; col < GridSize; col++)
        {
            int coord = col - Center;
            colStyle.normal.textColor = coord == 0 ? ColAxis : new Color(0.72f, 0.72f, 0.72f);
            float x = RowLabelW + col * CellPx;
            GUI.Label(new Rect(x, 0, CellPx, ColLabelH), coord.ToString(), colStyle);
        }

        // ── 행 번호 + 셀 ─────────────────────────────────────────
        var rowStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight, fontSize = 8 };
        for (int row = 0; row < GridSize; row++)
        {
            int coord = Center - row;   // row 0 → +14, row 28 → -14
            float y = ColLabelH + row * CellPx;

            // 행 번호
            rowStyle.normal.textColor = coord == 0 ? ColAxis : new Color(0.72f, 0.72f, 0.72f);
            GUI.Label(new Rect(0, y, RowLabelW - 2f, CellPx), coord.ToString("+#;-#;0"), rowStyle);

            // 셀들
            for (int col = 0; col < GridSize; col++)
            {
                float x = RowLabelW + col * CellPx;
                var cellRect = new Rect(x, y, CellPx, CellPx);
                DrawCell(cellRect, col, row);
                HandleCellInput(cellRect, col, row, evt);
            }
        }

        // ── 격자선 ───────────────────────────────────────────────
        // 세로선 (GridSize+1 개)
        for (int col = 0; col <= GridSize; col++)
        {
            float x = RowLabelW + col * CellPx;
            int coord = col - Center;
            Color lc = coord == 0 ? ColAxis : ColGrid;
            EditorGUI.DrawRect(new Rect(x, ColLabelH, 1f, GridPxH), lc);
        }
        // 가로선 (GridSize+1 개)
        for (int row = 0; row <= GridSize; row++)
        {
            float y = ColLabelH + row * CellPx;
            int coord = Center - row;
            Color lc = coord == 0 ? ColAxis : ColGrid;
            EditorGUI.DrawRect(new Rect(RowLabelW, y, GridPxW, 1f), lc);
        }

        GUI.EndScrollView();
    }

    // ── 셀 배경
    private void DrawCell(Rect rect, int col, int row)
    {
        Vector2Int offset = new Vector2Int(col - Center, Center - row);
        bool occupied   = Contains(_template.OccupiedCells,   offset);
        bool damageable = Contains(_template.DamageableCells, offset);

        Color bg = occupied ? ColOccupied : ColEmpty;
        if (offset == Vector2Int.zero) bg = Color.Lerp(bg, Color.white, 0.18f);
        EditorGUI.DrawRect(rect, bg);

        if (damageable)
        {
            float t = 2f;
            EditorGUI.DrawRect(new Rect(rect.x,        rect.y,        rect.width, t),      ColDamageable);
            EditorGUI.DrawRect(new Rect(rect.x,        rect.yMax - t, rect.width, t),      ColDamageable);
            EditorGUI.DrawRect(new Rect(rect.x,        rect.y,        t, rect.height),     ColDamageable);
            EditorGUI.DrawRect(new Rect(rect.xMax - t, rect.y,        t, rect.height),     ColDamageable);
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  입력
    // ─────────────────────────────────────────────────────────────
    private void HandleCellInput(Rect rect, int col, int row, Event evt)
    {
        if (evt.button != 0 || _template == null) return;

        if (evt.type == EventType.MouseDown && rect.Contains(evt.mousePosition))
        {
            _isDragging = true;
            _lastCol = -1; _lastRow = -1;
            TryPaintCell(col, row);
            evt.Use();
            return;
        }
        if (_isDragging && evt.type == EventType.MouseDrag && rect.Contains(evt.mousePosition))
        {
            TryPaintCell(col, row);
            evt.Use();
        }
    }

    private void TryPaintCell(int col, int row)
    {
        if (_lastCol == col && _lastRow == row) return;
        _lastCol = col; _lastRow = row;

        Vector2Int offset = new Vector2Int(col - Center, Center - row);
        Undo.RecordObject(_template, "Paint HP Template Cell");

        switch (_paintLayer)
        {
            case PaintLayer.Occupied:
                AddUnique(_template.OccupiedCells, offset); break;
            case PaintLayer.Damageable:
                AddUnique(_template.DamageableCells, offset);
                AddUnique(_template.OccupiedCells,   offset); break;
            case PaintLayer.Erase:
                Remove(_template.OccupiedCells,   offset);
                Remove(_template.DamageableCells, offset); break;
        }

        EditorUtility.SetDirty(_template);
        Repaint();
    }

    // ─────────────────────────────────────────────────────────────
    //  유틸
    // ─────────────────────────────────────────────────────────────
    private static bool Contains(List<Vector2Int> list, Vector2Int v)
    {
        if (list == null) return false;
        foreach (var item in list) if (item == v) return true;
        return false;
    }
    private static void AddUnique(List<Vector2Int> list, Vector2Int v)
    {
        if (list == null || Contains(list, v)) return;
        list.Add(v);
    }
    private static void Remove(List<Vector2Int> list, Vector2Int v)
    {
        if (list == null) return;
        for (int i = list.Count - 1; i >= 0; i--)
            if (list[i] == v) list.RemoveAt(i);
    }
    private void ClearList(List<Vector2Int> list)
    {
        if (_template == null || list == null) return;
        Undo.RecordObject(_template, "Clear HP Template Layer");
        list.Clear();
        EditorUtility.SetDirty(_template);
    }
}

// ────────────────────────────────────────────────────────────────
[CustomEditor(typeof(HpBlockTemplate))]
public class HpBlockTemplateEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space(6f);
        if (GUILayout.Button("Open Shape Editor"))
            HpBlockTemplateEditorWindow.OpenWithTemplate((HpBlockTemplate)target);
    }
}

// ────────────────────────────────────────────────────────────────
[InitializeOnLoad]
public static class HpBlockTemplateDoubleClickHandler
{
    static HpBlockTemplateDoubleClickHandler()
    {
        EditorApplication.projectWindowItemOnGUI += OnProjectWindowItemGUI;
    }

    private static void OnProjectWindowItemGUI(string guid, Rect selectionRect)
    {
        if (Event.current.type != EventType.MouseDown || Event.current.clickCount != 2) return;
        if (!selectionRect.Contains(Event.current.mousePosition)) return;

        string path = AssetDatabase.GUIDToAssetPath(guid);
        var template = AssetDatabase.LoadAssetAtPath<HpBlockTemplate>(path);
        if (template == null) return;

        HpBlockTemplateEditorWindow.OpenWithTemplate(template);
        Event.current.Use();
    }
}
