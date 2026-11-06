using System.Collections.Generic;
using CupBlast;
using UnityEditor;
using UnityEngine;

public class CurtainTemplateEditorWindow : EditorWindow
{
    private enum PaintLayer { Occupied, Damageable, Erase }

    // ── 그리드 상수 ───────────────────────────────────────────────
    private const int GridSize = 29;
    private const int Center = GridSize / 2;
    private const float CellPx = 22f;
    private const float RowLabelW = 30f;
    private const float ColLabelH = 18f;

    // ── 색상 ─────────────────────────────────────────────────────
    private static readonly Color ColOccupied = new Color(0.20f, 0.78f, 1.00f, 0.85f);
    private static readonly Color ColDamageable = new Color(1.00f, 0.55f, 0.20f, 0.95f);
    private static readonly Color ColEmpty = new Color(0.20f, 0.20f, 0.20f, 1.00f);
    private static readonly Color ColGrid = new Color(0.50f, 0.50f, 0.50f, 0.50f);
    private static readonly Color ColAxis = new Color(1.00f, 0.85f, 0.30f, 0.85f);

    // ── 상태 ─────────────────────────────────────────────────────
    [SerializeField] private CurtainTemplate _template;
    [SerializeField] private PaintLayer _paintLayer = PaintLayer.Occupied;
    [SerializeField] private Vector2 _scroll;

    private bool _isDragging;
    private int _lastCol = -1;
    private int _lastRow = -1;

    private float GridPxW => GridSize * CellPx;
    private float GridPxH => GridSize * CellPx;

    // ─────────────────────────────────────────────────────────────
    [MenuItem("CupBlast/Curtain Template Editor")]
    public static void Open()
    {
        var w = GetWindow<CurtainTemplateEditorWindow>("Curtain Template Editor");
        w.minSize = new Vector2(500f, 560f);
        w.Show();
    }

    public static void OpenWithTemplate(CurtainTemplate template)
    {
        var w = GetWindow<CurtainTemplateEditorWindow>("Curtain Template Editor");
        w.minSize = new Vector2(500f, 560f);
        w.Show();
        if (template != null) w._template = template;
    }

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

        float headerBottom = GUILayoutUtility.GetLastRect().yMax + 4f;
        float availH = Mathf.Max(position.height - headerBottom - 40f, 120f);

        DrawGridArea(headerBottom, availH);

        GUILayout.Space(availH + 8f);
        EditorGUILayout.HelpBox(
            "Anchor = (0,0).  범위: -14 ~ +14.  노란선 = 0축.\n" +
            "Damageable은 Occupied에 자동 포함됩니다.",
            MessageType.None);

        if (Event.current.type == EventType.MouseUp && Event.current.button == 0)
        {
            _isDragging = false;
            _lastCol = -1; _lastRow = -1;
        }
    }

    // ─────────────────────────────────────────────────────────────
    private void DrawHeader()
    {
        EditorGUILayout.LabelField("Curtain Template Shape Editor", EditorStyles.boldLabel);
        _template = (CurtainTemplate)EditorGUILayout.ObjectField(
                        "Template", _template, typeof(CurtainTemplate), false);
        _paintLayer = (PaintLayer)EditorGUILayout.EnumPopup("Paint Layer", _paintLayer);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Clear Occupied", GUILayout.Height(22f))) ClearList(_template?.OccupiedCells);
        if (GUILayout.Button("Clear Damageable", GUILayout.Height(22f))) ClearList(_template?.DamageableCells);
        if (GUILayout.Button("Reset Single", GUILayout.Height(22f)) && _template != null)
        {
            Undo.RecordObject(_template, "Reset Curtain Template Shape");
            _template.OccupiedCells = new List<Vector2Int> { Vector2Int.zero };
            _template.DamageableCells = new List<Vector2Int> { Vector2Int.zero };
            EditorUtility.SetDirty(_template);
        }
        EditorGUILayout.EndHorizontal();
    }

    // ─────────────────────────────────────────────────────────────
    private void DrawLegend()
    {
        EditorGUILayout.Space(3f);
        EditorGUILayout.BeginHorizontal("box");
        LegendItem(ColOccupied, "Occupied");
        LegendItem(ColDamageable, "Damageable");
        LegendItem(ColEmpty, "Empty");
        LegendItem(ColAxis, "Axis(0)");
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
    private void DrawGridArea(float top, float availH)
    {
        var scrollViewRect = new Rect(0, top, position.width, availH);
        float contentW = RowLabelW + GridPxW + 2f;
        float contentH = ColLabelH + GridPxH + 2f;

        _scroll = GUI.BeginScrollView(scrollViewRect, _scroll,
            new Rect(0, 0, contentW, contentH), false, false);

        Event evt = Event.current;

        var colStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 8 };
        for (int col = 0; col < GridSize; col++)
        {
            int coord = col - Center;
            colStyle.normal.textColor = coord == 0 ? ColAxis : new Color(0.72f, 0.72f, 0.72f);
            GUI.Label(new Rect(RowLabelW + col * CellPx, 0, CellPx, ColLabelH), coord.ToString(), colStyle);
        }

        var rowStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight, fontSize = 8 };
        for (int row = 0; row < GridSize; row++)
        {
            int coord = Center - row;
            float y = ColLabelH + row * CellPx;

            rowStyle.normal.textColor = coord == 0 ? ColAxis : new Color(0.72f, 0.72f, 0.72f);
            GUI.Label(new Rect(0, y, RowLabelW - 2f, CellPx), coord.ToString("+#;-#;0"), rowStyle);

            for (int col = 0; col < GridSize; col++)
            {
                float x = RowLabelW + col * CellPx;
                var cellRect = new Rect(x, y, CellPx, CellPx);
                DrawCell(cellRect, col, row);
                HandleCellInput(cellRect, col, row, evt);
            }
        }

        for (int col = 0; col <= GridSize; col++)
        {
            float x = RowLabelW + col * CellPx;
            Color lc = (col - Center) == 0 ? ColAxis : ColGrid;
            EditorGUI.DrawRect(new Rect(x, ColLabelH, 1f, GridPxH), lc);
        }
        for (int row = 0; row <= GridSize; row++)
        {
            float y = ColLabelH + row * CellPx;
            Color lc = (Center - row) == 0 ? ColAxis : ColGrid;
            EditorGUI.DrawRect(new Rect(RowLabelW, y, GridPxW, 1f), lc);
        }

        GUI.EndScrollView();
    }

    private void DrawCell(Rect rect, int col, int row)
    {
        Vector2Int offset = new Vector2Int(col - Center, Center - row);
        bool occupied = Contains(_template.OccupiedCells, offset);
        bool damageable = Contains(_template.DamageableCells, offset);

        Color bg = occupied ? ColOccupied : ColEmpty;
        if (offset == Vector2Int.zero) bg = Color.Lerp(bg, Color.white, 0.18f);
        EditorGUI.DrawRect(rect, bg);

        if (damageable)
        {
            float t = 2f;
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, t), ColDamageable);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - t, rect.width, t), ColDamageable);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, t, rect.height), ColDamageable);
            EditorGUI.DrawRect(new Rect(rect.xMax - t, rect.y, t, rect.height), ColDamageable);
        }
    }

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
        Undo.RecordObject(_template, "Paint Curtain Template Cell");

        switch (_paintLayer)
        {
            case PaintLayer.Occupied:
                AddUnique(_template.OccupiedCells, offset); break;
            case PaintLayer.Damageable:
                AddUnique(_template.DamageableCells, offset);
                AddUnique(_template.OccupiedCells, offset); break;
            case PaintLayer.Erase:
                Remove(_template.OccupiedCells, offset);
                Remove(_template.DamageableCells, offset); break;
        }

        EditorUtility.SetDirty(_template);
        Repaint();
    }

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
        Undo.RecordObject(_template, "Clear Curtain Template Layer");
        list.Clear();
        EditorUtility.SetDirty(_template);
    }
}

// ────────────────────────────────────────────────────────────────
[CustomEditor(typeof(CurtainTemplate))]
public class CurtainTemplateEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space(6f);
        if (GUILayout.Button("Open Shape Editor"))
            CurtainTemplateEditorWindow.OpenWithTemplate((CurtainTemplate)target);
    }
}

// ────────────────────────────────────────────────────────────────
[InitializeOnLoad]
public static class CurtainTemplateDoubleClickHandler
{
    static CurtainTemplateDoubleClickHandler()
    {
        EditorApplication.projectWindowItemOnGUI += OnProjectWindowItemGUI;
    }

    private static void OnProjectWindowItemGUI(string guid, Rect selectionRect)
    {
        if (Event.current.type != EventType.MouseDown || Event.current.clickCount != 2) return;
        if (!selectionRect.Contains(Event.current.mousePosition)) return;

        string path = AssetDatabase.GUIDToAssetPath(guid);
        var template = AssetDatabase.LoadAssetAtPath<CurtainTemplate>(path);
        if (template == null) return;

        CurtainTemplateEditorWindow.OpenWithTemplate(template);
        Event.current.Use();
    }
}