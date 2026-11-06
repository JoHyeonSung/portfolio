using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class StageEditorWindow : EditorWindow
{
    [SerializeField] private int _editGridCols = 20;
    [SerializeField] private int _editGridRows = 28;
    private int GridCols => _editGridCols;
    private int GridRows => _editGridRows;
    private const float CellButtonSize = 22f;

    private enum PaintType
    {
        Empty,
        Normal,
        Hp,
        Curtain,
        HiddenNormal,
        HpTemplate,
        CurtainTemplate
    }

    [System.Serializable]
    private class HpGroupSettings
    {
        public int EditorKey;
        public int MaxHp = 3;
        public HpBlockKind Kind = HpBlockKind.Color;
        public bool DamageByAnyColor = true;
        public int DamageColorIndex = 0;
    }

    [System.Serializable]
    private class CurtainGroupSettings
    {
        public int EditorKey;
        public int TargetColorIndex = 0;
        public int RequiredCount = 1;
    }

    private enum HiddenOwnerType
    {
        HpBox,
        Curtain
    }

    private struct CellState
    {
        public PaintType Type;
        public int ColorIndex;
        public int HpGroupKey;
        public int CurtainGroupKey; // >= 0이면 커튼 레이어에 덮임
        public int HiddenColorIndex;
        public int HiddenByHpGroupKey;
    }

    [SerializeField] private StageData _stageData;
    [SerializeField] private PaintType _paintType = PaintType.Normal;
    [SerializeField] private int _selectedColorIndex;

    [SerializeField] private List<HpGroupSettings> _hpGroups = new();
    [SerializeField] private int _selectedHpGroupKey = -1;
    [SerializeField] private int _nextHpGroupKey;
    [SerializeField] private List<CurtainGroupSettings> _curtainGroups = new();
    [SerializeField] private int _selectedCurtainGroupKey = -1;
    [SerializeField] private int _nextCurtainGroupKey;
    [SerializeField] private HiddenOwnerType _hiddenOwnerType = HiddenOwnerType.HpBox;
    [SerializeField] private HpBlockTemplate _selectedHpTemplate;
    [SerializeField, Range(0, 3)] private int _templateRotationQuarterTurns;
    [SerializeField] private int _templateMaxHp = 3;
    [SerializeField] private bool _templateDamageByAnyColor;
    [SerializeField] private int _templateDamageColorIndex;
    [SerializeField] private List<PlacedHpTemplateDef> _placedHpTemplates = new();
    [SerializeField] private bool _templatePlacementArmed;
    [SerializeField] private bool _templatePreviewOnHover = true;
    [SerializeField] private int _hoverGridCol = -1;
    [SerializeField] private int _hoverGridRow = -1;

    [SerializeField] private CurtainTemplate _selectedCurtainTemplate;
    [SerializeField, Range(0, 3)] private int _curtainTemplateRotationQuarterTurns;
    [SerializeField] private int _curtainTemplateTargetColorIndex;
    [SerializeField] private int _curtainTemplateRequiredCount = 1;
    [SerializeField] private List<PlacedCurtainTemplateDef> _placedCurtainTemplates = new();
    [SerializeField] private bool _curtainTemplatePlacementArmed;
    [SerializeField] private bool _curtainTemplatePreviewOnHover = true;

    // 색상 팔레트 Foldout 상태
    [SerializeField] private bool _paletteFoldout = false;

    // HP 그룹 드래그 이동
    private int _draggingHpGroupKey = -1;
    private int _dragStartCol = -1;
    private int _dragStartRow = -1;
    private bool _isDraggingHpGroup = false;

    private CellState[,] _grid;
    private Vector2 _gridScroll;

    private bool _isDraggingPaint;
    private int _lastPaintCol = -1;
    private int _lastPaintRow = -1;

    [MenuItem("CupBlast/Stage Editor")]
    public static void OpenWindow()
    {
        var window = GetWindow<StageEditorWindow>("Stage Editor");
        window.minSize = new Vector2(700f, 500f);
        window.Show();
    }

    public static void OpenWithStage(StageData stage)
    {
        var window = GetWindow<StageEditorWindow>("Stage Editor");
        window.minSize = new Vector2(700f, 500f);
        window.Show();
        if (stage != null && window._stageData != stage)
        {
            window._stageData = stage;
            window.ResetGrid();
            window.LoadFromStageData();
        }
    }

    private void OnEnable()
    {
        if (_hpGroups == null)
            _hpGroups = new List<HpGroupSettings>();

        if (_hpGroups.Count == 0)
            CreateDefaultHpGroup();
        if (_curtainGroups == null)
            _curtainGroups = new List<CurtainGroupSettings>();
        if (_curtainGroups.Count == 0)
            CreateDefaultCurtainGroup();

        ResetGrid();
        if (_stageData != null)
            LoadFromStageData();
    }

    private void OnGUI()
    {
        DrawHeader();
        DrawPaletteEditor();
        DrawBrushSettings();
        DrawGrid();
        HandleDragEnd(Event.current);
    }

    private void DrawHeader()
    {
        EditorGUILayout.LabelField($"{GridCols} x {GridRows} Stage Grid Editor", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();
        _stageData = (StageData)EditorGUILayout.ObjectField("Stage Data", _stageData, typeof(StageData), false);
        if (EditorGUI.EndChangeCheck())
        {
            ResetGrid();
            if (_stageData != null)
                LoadFromStageData();
        }

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Grid Size", GUILayout.Width(80f));
        EditorGUI.BeginChangeCheck();
        int newCols = EditorGUILayout.IntField(_editGridCols, GUILayout.Width(50f));
        EditorGUILayout.LabelField("x", GUILayout.Width(12f));
        int newRows = EditorGUILayout.IntField(_editGridRows, GUILayout.Width(50f));
        if (EditorGUI.EndChangeCheck())
        {
            _editGridCols = Mathf.Max(1, newCols);
            _editGridRows = Mathf.Max(1, newRows);
            ResetGrid();
        }
        EditorGUILayout.EndHorizontal();

        using (new EditorGUI.DisabledScope(_stageData == null))
        {
            float currentBallScaleRatio = _stageData != null ? Mathf.Max(0.1f, _stageData.BallScaleRatio) : 1f;
            EditorGUI.BeginChangeCheck();
            float newBallScaleRatio = EditorGUILayout.Slider("Ball Scale Ratio", currentBallScaleRatio, 0.2f, 2f);
            if (EditorGUI.EndChangeCheck() && _stageData != null)
            {
                Undo.RecordObject(_stageData, "Change Ball Scale Ratio");
                _stageData.BallScaleRatio = Mathf.Max(0.1f, newBallScaleRatio);
                EditorUtility.SetDirty(_stageData);
            }
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("New StageData", GUILayout.Height(24f)))
            CreateStageDataAsset();

        using (new EditorGUI.DisabledScope(_stageData == null))
        {
            if (GUILayout.Button("Load", GUILayout.Height(24f)))
                LoadFromStageData();

            if (GUILayout.Button("Save", GUILayout.Height(24f)))
                SaveToStageData();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6f);
    }

    private void DrawBrushSettings()
    {
        EditorGUILayout.LabelField("Brush", EditorStyles.boldLabel);
        _paintType = (PaintType)EditorGUILayout.EnumPopup("Paint Type", _paintType);

        int colorCount = GetColorCount();
        _selectedColorIndex = Mathf.Clamp(
            EditorGUILayout.IntSlider("Color Index", _selectedColorIndex, 0, colorCount - 1),
            0,
            colorCount - 1
        );

        if (_paintType == PaintType.Hp)
            DrawHpGroupSettings(colorCount);
        else if (_paintType == PaintType.HiddenNormal)
            DrawHiddenNormalSettings(colorCount);
        else if (_paintType == PaintType.HpTemplate)
            DrawHpTemplateSettings(colorCount);
        else if (_paintType == PaintType.CurtainTemplate)
            DrawCurtainTemplateSettings(colorCount);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Clear Grid", GUILayout.Height(22f)))
            ResetGrid();

        GUILayout.FlexibleSpace();
        string hint = (_paintType == PaintType.HpTemplate || _paintType == PaintType.CurtainTemplate)
            ? "템플릿은 클릭으로 단일 배치"
            : "좌클릭 드래그로 연속 페인팅";
        EditorGUILayout.LabelField(hint, GUILayout.Width(170f));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.LabelField("Row 0 = Rail 근처");
        EditorGUILayout.Space(6f);
    }

    private void DrawHpGroupSettings(int colorCount)
    {
        EditorGUILayout.Space(2f);
        EditorGUILayout.LabelField("HP Group", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add Group", GUILayout.Height(20f)))
            AddHpGroup();

        using (new EditorGUI.DisabledScope(GetSelectedHpGroup() == null))
        {
            if (GUILayout.Button("Remove Group", GUILayout.Height(20f)))
                RemoveSelectedHpGroup();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        for (int i = 0; i < _hpGroups.Count; i++)
        {
            HpGroupSettings group = _hpGroups[i];
            bool isSelected = _selectedHpGroupKey == group.EditorKey;
            if (GUILayout.Toggle(isSelected, $"G{group.EditorKey}", "Button", GUILayout.Width(52f)))
                _selectedHpGroupKey = group.EditorKey;
        }
        EditorGUILayout.EndHorizontal();

        HpGroupSettings selectedGroup = GetSelectedHpGroup();
        if (selectedGroup == null)
        {
            EditorGUILayout.HelpBox("HP 그룹을 하나 이상 생성해주세요.", MessageType.Info);
            return;
        }

        selectedGroup.Kind = (HpBlockKind)EditorGUILayout.EnumPopup("Kind", selectedGroup.Kind);
        if (selectedGroup.Kind == HpBlockKind.Key)
        {
            selectedGroup.MaxHp = 1;
            EditorGUILayout.IntField("Group HP", 1);
        }
        else
        {
            selectedGroup.MaxHp = Mathf.Max(1, EditorGUILayout.IntField("Group HP", selectedGroup.MaxHp));
        }

        // Box/Pillar는 항상 모든 색 데미지 → 색상 설정 숨김
        if (selectedGroup.Kind == HpBlockKind.Color)
        {
            selectedGroup.DamageByAnyColor = EditorGUILayout.Toggle("Damage By Any Color", selectedGroup.DamageByAnyColor);
            if (!selectedGroup.DamageByAnyColor)
            {
                selectedGroup.DamageColorIndex = Mathf.Clamp(
                    EditorGUILayout.IntSlider("Damage Color", selectedGroup.DamageColorIndex, 0, colorCount - 1),
                    0,
                    colorCount - 1
                );
            }
        }
    }

    private void DrawCurtainGroupSettings(int colorCount)
    {
        EditorGUILayout.Space(2f);
        EditorGUILayout.LabelField("Curtain Group", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add Group", GUILayout.Height(20f)))
            AddCurtainGroup();

        using (new EditorGUI.DisabledScope(GetSelectedCurtainGroup() == null))
        {
            if (GUILayout.Button("Remove Group", GUILayout.Height(20f)))
                RemoveSelectedCurtainGroup();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        for (int i = 0; i < _curtainGroups.Count; i++)
        {
            CurtainGroupSettings group = _curtainGroups[i];
            bool isSelected = _selectedCurtainGroupKey == group.EditorKey;
            if (GUILayout.Toggle(isSelected, $"C{group.EditorKey}", "Button", GUILayout.Width(52f)))
                _selectedCurtainGroupKey = group.EditorKey;
        }
        EditorGUILayout.EndHorizontal();

        CurtainGroupSettings selectedGroup = GetSelectedCurtainGroup();
        if (selectedGroup == null)
        {
            EditorGUILayout.HelpBox("커튼 그룹을 하나 이상 생성해주세요.", MessageType.Info);
            return;
        }

        selectedGroup.TargetColorIndex = Mathf.Clamp(
            EditorGUILayout.IntSlider("Target Color", selectedGroup.TargetColorIndex, 0, colorCount - 1),
            0,
            colorCount - 1
        );
        selectedGroup.RequiredCount = Mathf.Max(1, EditorGUILayout.IntField("Required Count", selectedGroup.RequiredCount));
    }

    private void DrawHiddenNormalSettings(int colorCount)
    {
        EditorGUILayout.Space(2f);
        EditorGUILayout.LabelField("Hidden Normal", EditorStyles.boldLabel);
        _hiddenOwnerType = (HiddenOwnerType)EditorGUILayout.EnumPopup("Reveal Owner", _hiddenOwnerType);
        _selectedColorIndex = Mathf.Clamp(
            EditorGUILayout.IntSlider("Hidden Color", _selectedColorIndex, 0, colorCount - 1),
            0,
            colorCount - 1
        );

        if (_hiddenOwnerType == HiddenOwnerType.HpBox)
        {
            if (_hpGroups.Count == 0)
                CreateDefaultHpGroup();
            DrawHpGroupSelectionOnly();
        }
        else
        {
            if (_curtainGroups.Count == 0)
                CreateDefaultCurtainGroup();
            DrawCurtainGroupSelectionOnly();
        }
    }

    private void DrawHpTemplateSettings(int colorCount)
    {
        EditorGUILayout.Space(2f);
        EditorGUILayout.LabelField("HP Template", EditorStyles.boldLabel);
        _selectedHpTemplate = (HpBlockTemplate)EditorGUILayout.ObjectField(
            "Template",
            _selectedHpTemplate,
            typeof(HpBlockTemplate),
            false
        );

        EditorGUILayout.BeginHorizontal();
        _templateRotationQuarterTurns = Mathf.Clamp(
            EditorGUILayout.IntSlider("Rotation(90)", _templateRotationQuarterTurns, 0, 3),
            0,
            3
        );
        if (GUILayout.Button("↻", GUILayout.Width(30f)))
            _templateRotationQuarterTurns = (_templateRotationQuarterTurns + 1) % 4;
        EditorGUILayout.EndHorizontal();

        bool templateIsKeyKind = _selectedHpTemplate != null && _selectedHpTemplate.Kind == HpBlockKind.Key;
        if (templateIsKeyKind)
        {
            _templateMaxHp = 1;
            EditorGUILayout.IntField("Template HP", 1);
        }
        else
        {
            _templateMaxHp = Mathf.Max(1, EditorGUILayout.IntField("Template HP", _templateMaxHp));
        }

        // Box/Pillar 템플릿은 색상 설정 불필요
        bool templateIsColorKind = _selectedHpTemplate == null || _selectedHpTemplate.Kind == HpBlockKind.Color;
        if (templateIsColorKind)
        {
            _templateDamageByAnyColor = EditorGUILayout.Toggle("Damage By Any Color", _templateDamageByAnyColor);
            if (!_templateDamageByAnyColor)
            {
                _templateDamageColorIndex = Mathf.Clamp(
                    EditorGUILayout.IntSlider("Damage Color", _templateDamageColorIndex, 0, colorCount - 1),
                    0,
                    colorCount - 1
                );
            }
        }

        _templatePreviewOnHover = EditorGUILayout.Toggle("Hover Preview", _templatePreviewOnHover);
        EditorGUILayout.BeginHorizontal();
        _templatePlacementArmed = EditorGUILayout.ToggleLeft("배치 잠금 해제(Armed)", _templatePlacementArmed, GUILayout.Width(170f));
        if (GUILayout.Button("Open Template Shape Editor", GUILayout.Height(20f)))
            HpBlockTemplateEditorWindow.Open();
        EditorGUILayout.EndHorizontal();

        if (_selectedHpTemplate == null)
            EditorGUILayout.HelpBox("템플릿을 선택한 뒤 그리드에 드래그로 배치하세요.", MessageType.Info);
        else if (!_templatePlacementArmed)
            EditorGUILayout.HelpBox("현재는 미리보기 전용입니다. 실제 배치하려면 Armed를 켜세요.", MessageType.Warning);
    }

    private void DrawCurtainTemplateSettings(int colorCount)
    {
        EditorGUILayout.Space(2f);
        EditorGUILayout.LabelField("Curtain Template", EditorStyles.boldLabel);
        _selectedCurtainTemplate = (CurtainTemplate)EditorGUILayout.ObjectField(
            "Template",
            _selectedCurtainTemplate,
            typeof(CurtainTemplate),
            false
        );

        EditorGUILayout.BeginHorizontal();
        _curtainTemplateRotationQuarterTurns = Mathf.Clamp(
            EditorGUILayout.IntSlider("Rotation(90)", _curtainTemplateRotationQuarterTurns, 0, 3),
            0,
            3
        );
        if (GUILayout.Button("↻", GUILayout.Width(30f)))
            _curtainTemplateRotationQuarterTurns = (_curtainTemplateRotationQuarterTurns + 1) % 4;
        EditorGUILayout.EndHorizontal();

        _curtainTemplateTargetColorIndex = Mathf.Clamp(
            EditorGUILayout.IntSlider("Target Color", _curtainTemplateTargetColorIndex, 0, colorCount - 1),
            0,
            colorCount - 1
        );
        _curtainTemplateRequiredCount = Mathf.Max(1, EditorGUILayout.IntField("Required Count", _curtainTemplateRequiredCount));

        _curtainTemplatePreviewOnHover = EditorGUILayout.Toggle("Hover Preview", _curtainTemplatePreviewOnHover);
        EditorGUILayout.BeginHorizontal();
        _curtainTemplatePlacementArmed = EditorGUILayout.ToggleLeft("배치 잠금 해제(Armed)", _curtainTemplatePlacementArmed, GUILayout.Width(170f));
        if (GUILayout.Button("Open Curtain Shape Editor", GUILayout.Height(20f)))
            CurtainTemplateEditorWindow.Open();
        EditorGUILayout.EndHorizontal();

        if (_selectedCurtainTemplate == null)
            EditorGUILayout.HelpBox("템플릿을 선택한 뒤 그리드에 클릭으로 배치하세요.", MessageType.Info);
        else if (!_curtainTemplatePlacementArmed)
            EditorGUILayout.HelpBox("현재는 미리보기 전용입니다. 실제 배치하려면 Armed를 켜세요.", MessageType.Warning);
    }

    private void DrawHpGroupSelectionOnly()
    {
        EditorGUILayout.BeginHorizontal();
        for (int i = 0; i < _hpGroups.Count; i++)
        {
            HpGroupSettings group = _hpGroups[i];
            bool isSelected = _selectedHpGroupKey == group.EditorKey;
            if (GUILayout.Toggle(isSelected, $"G{group.EditorKey}", "Button", GUILayout.Width(52f)))
                _selectedHpGroupKey = group.EditorKey;
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawCurtainGroupSelectionOnly()
    {
        EditorGUILayout.BeginHorizontal();
        for (int i = 0; i < _curtainGroups.Count; i++)
        {
            CurtainGroupSettings group = _curtainGroups[i];
            bool isSelected = _selectedCurtainGroupKey == group.EditorKey;
            if (GUILayout.Toggle(isSelected, $"C{group.EditorKey}", "Button", GUILayout.Width(52f)))
                _selectedCurtainGroupKey = group.EditorKey;
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawGrid()
    {
        EditorGUILayout.LabelField("Grid", EditorStyles.boldLabel);
        Event evt = Event.current;
        UpdateHoverCell(evt);

        _gridScroll = EditorGUILayout.BeginScrollView(_gridScroll);

        for (int row = GridRows - 1; row >= 0; row--)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(row.ToString("00"), GUILayout.Width(24f));

            for (int col = 0; col < GridCols; col++)
            {
                Rect rect = GUILayoutUtility.GetRect(CellButtonSize, CellButtonSize, GUILayout.Width(CellButtonSize), GUILayout.Height(CellButtonSize));
                DrawCell(rect, col, row);
                HandleCellInput(rect, col, row, evt);
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(24f);
        for (int col = 0; col < GridCols; col++)
            GUILayout.Label(col.ToString("00"), GUILayout.Width(CellButtonSize), GUILayout.Height(18f));
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndScrollView();
    }

    private void UpdateHoverCell(Event evt)
    {
        if (evt == null) return;
        if (evt.type != EventType.MouseMove && evt.type != EventType.MouseDrag) return;
        _hoverGridCol = -1;
        _hoverGridRow = -1;
    }

    private void DrawCell(Rect rect, int col, int row)
    {
        CellState cell = _grid[col, row];
        Color hiddenColor = GetHiddenCellColor(cell);
        if (hiddenColor.a > 0f)
            EditorGUI.DrawRect(rect, hiddenColor);

        bool borderOnly = IsBorderOnlyCell(cell);
        if (!borderOnly)
            EditorGUI.DrawRect(rect, GetCellColor(cell));

        GUI.Box(rect, GUIContent.none);
        if (borderOnly)
            DrawBorder(rect, GetOverlayBorderColor(cell), 2f);

        if (TryGetTemplateCellInfo(col, row, out bool isAnchor, out HpBlockTemplate template))
        {
            Color templateBorder = template != null && (template.Kind == HpBlockKind.Box || template.Kind == HpBlockKind.Stone)
                ? new Color(1f, 0.55f, 0.2f, 1f)
                : new Color(0.35f, 0.9f, 1f, 1f);
            DrawBorder(rect, templateBorder, 1.5f);
            if (isAnchor)
                EditorGUI.LabelField(rect, "T", new GUIStyle(EditorStyles.centeredGreyMiniLabel));
        }

        if (TryGetCurtainTemplateCellInfo(col, row, out bool isCurtainAnchor))
        {
            DrawBorder(rect, new Color(0.65f, 0.3f, 1f, 1f), 1.5f);
            if (isCurtainAnchor)
                EditorGUI.LabelField(rect, "CT", new GUIStyle(EditorStyles.centeredGreyMiniLabel));
        }

        if (_paintType == PaintType.HpTemplate &&
            _templatePreviewOnHover &&
            _selectedHpTemplate != null &&
            _hoverGridCol >= 0 &&
            _hoverGridRow >= 0 &&
            IsInTemplatePreview(col, row, _hoverGridCol, _hoverGridRow, out bool previewAnchor))
        {
            Color preview = _templatePlacementArmed
                ? new Color(0.2f, 0.95f, 0.35f, 0.35f)
                : new Color(1f, 0.85f, 0.1f, 0.35f);
            EditorGUI.DrawRect(rect, preview);
            DrawBorder(rect, new Color(preview.r, preview.g, preview.b, 0.95f), 1f);
            if (previewAnchor)
                EditorGUI.LabelField(rect, "P", new GUIStyle(EditorStyles.centeredGreyMiniLabel));
        }

        if (_paintType == PaintType.CurtainTemplate &&
            _curtainTemplatePreviewOnHover &&
            _selectedCurtainTemplate != null &&
            _hoverGridCol >= 0 &&
            _hoverGridRow >= 0 &&
            IsInCurtainTemplatePreview(col, row, _hoverGridCol, _hoverGridRow, out bool curtainPreviewAnchor))
        {
            Color preview = _curtainTemplatePlacementArmed
                ? new Color(0.6f, 0.2f, 1f, 0.35f)
                : new Color(1f, 0.85f, 0.1f, 0.35f);
            EditorGUI.DrawRect(rect, preview);
            DrawBorder(rect, new Color(preview.r, preview.g, preview.b, 0.95f), 1f);
            if (curtainPreviewAnchor)
                EditorGUI.LabelField(rect, "P", new GUIStyle(EditorStyles.centeredGreyMiniLabel));
        }

        // 드래그 이동 중인 HP 그룹 하이라이트
        if (_isDraggingHpGroup && _draggingHpGroupKey >= 0)
        {
            if (cell.Type == PaintType.Hp && cell.HpGroupKey == _draggingHpGroupKey)
                EditorGUI.DrawRect(rect, new Color(1f, 1f, 0f, 0.35f));
        }

        // 커튼 레이어 오버레이 (블럭 위에 보라색 반투명)
        if (cell.CurtainGroupKey >= 0)
        {
            EditorGUI.DrawRect(rect, new Color(0.55f, 0.2f, 1f, 0.45f));
            DrawBorder(rect, new Color(0.65f, 0.3f, 1f, 1f), 1.5f);
        }

        string label = cell.Type switch
        {
            PaintType.Empty => "",
            PaintType.Normal => "N",
            PaintType.Hp => $"H{cell.HpGroupKey}",
            PaintType.HiddenNormal => "HN",
            _ => ""
        };
        if (cell.CurtainGroupKey >= 0)
            label = string.IsNullOrEmpty(label) ? $"C{cell.CurtainGroupKey}" : $"{label}\nC{cell.CurtainGroupKey}";

        if (!string.IsNullOrEmpty(label))
        {
            var style = new GUIStyle(EditorStyles.miniBoldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.black },
            };
            EditorGUI.LabelField(rect, label, style);
        }
    }

    private static void DrawBorder(Rect rect, Color color, float thickness)
    {
        EditorGUI.DrawRect(new Rect(rect.xMin, rect.yMin, rect.width, thickness), color);
        EditorGUI.DrawRect(new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness), color);
        EditorGUI.DrawRect(new Rect(rect.xMin, rect.yMin, thickness, rect.height), color);
        EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height), color);
    }

    private void HandleCellInput(Rect rect, int col, int row, Event evt)
    {
        if ((evt.type == EventType.MouseMove || evt.type == EventType.MouseDrag) && rect.Contains(evt.mousePosition))
        {
            if (_hoverGridCol != col || _hoverGridRow != row)
            {
                _hoverGridCol = col;
                _hoverGridRow = row;
                Repaint();
            }
        }

        if (evt.button != 0)
            return;

        if (_paintType == PaintType.HpTemplate || _paintType == PaintType.CurtainTemplate)
        {
            if (evt.type == EventType.MouseDown && rect.Contains(evt.mousePosition))
            {
                ApplyBrush(col, row);
                evt.Use();
            }
            return;
        }

        // HP 그룹 드래그 이동 처리 (우클릭으로 구분 → Alt+좌클릭 드래그)
        if (evt.type == EventType.MouseDown && rect.Contains(evt.mousePosition) && evt.alt)
        {
            CellState cell = _grid[col, row];
            if (cell.Type == PaintType.Hp)
            {
                _isDraggingHpGroup = true;
                _draggingHpGroupKey = cell.HpGroupKey;
                _dragStartCol = col;
                _dragStartRow = row;
                evt.Use();
                return;
            }
        }

        if (_isDraggingHpGroup && evt.type == EventType.MouseDrag && rect.Contains(evt.mousePosition) && evt.alt)
        {
            // 드래그 중 hover 표시만
            evt.Use();
            return;
        }

        if (_isDraggingHpGroup && evt.type == EventType.MouseUp && rect.Contains(evt.mousePosition))
        {
            int deltaCol = col - _dragStartCol;
            int deltaRow = row - _dragStartRow;
            MoveHpGroupWithColor(_draggingHpGroupKey, deltaCol, deltaRow);
            _isDraggingHpGroup = false;
            _draggingHpGroupKey = -1;
            _dragStartCol = -1;
            _dragStartRow = -1;
            evt.Use();
            return;
        }

        if (evt.type == EventType.MouseDown && rect.Contains(evt.mousePosition))
        {
            _isDraggingPaint = true;
            _lastPaintCol = -1;
            _lastPaintRow = -1;
            TryPaintCell(col, row);
            evt.Use();
            return;
        }

        if (_isDraggingPaint && evt.type == EventType.MouseDrag && rect.Contains(evt.mousePosition))
        {
            TryPaintCell(col, row);
            evt.Use();
        }
    }

    private void HandleDragEnd(Event evt)
    {
        if (evt.type != EventType.MouseUp || evt.button != 0)
            return;

        if (_isDraggingHpGroup)
        {
            _isDraggingHpGroup = false;
            _draggingHpGroupKey = -1;
            _dragStartCol = -1;
            _dragStartRow = -1;
            Repaint();
        }

        _isDraggingPaint = false;
        _lastPaintCol = -1;
        _lastPaintRow = -1;
    }

    // ── HP 그룹 이동 ──────────────────────────────────────────────
    private void MoveHpGroupWithColor(int groupKey, int deltaCol, int deltaRow)
    {
        if (groupKey < 0) return;
        if (deltaCol == 0 && deltaRow == 0) return;

        // 원본 셀 스냅샷
        var snapshots = new List<(Vector2Int pos, CellState state)>();
        for (int c = 0; c < GridCols; c++)
            for (int r = 0; r < GridRows; r++)
                if (_grid[c, r].Type == PaintType.Hp && _grid[c, r].HpGroupKey == groupKey)
                    snapshots.Add((new Vector2Int(c, r), _grid[c, r]));

        if (snapshots.Count == 0) return;

        var newPositions = new List<Vector2Int>(snapshots.Count);
        foreach (var (pos, _) in snapshots)
        {
            int nc = pos.x + deltaCol;
            int nr = pos.y + deltaRow;
            if (nc < 0 || nc >= GridCols || nr < 0 || nr >= GridRows) return;
            newPositions.Add(new Vector2Int(nc, nr));
        }

        var oldSet = new HashSet<Vector2Int>();
        foreach (var (pos, _) in snapshots) oldSet.Add(pos);

        foreach (var np in newPositions)
        {
            if (oldSet.Contains(np)) continue;
            CellState t = _grid[np.x, np.y];
            if (t.Type != PaintType.Empty) return;
        }

        // 기존 위치 지우기
        foreach (var (pos, _) in snapshots)
        {
            var cell = _grid[pos.x, pos.y];
            cell.Type = PaintType.Empty;
            cell.HpGroupKey = -1;
            _grid[pos.x, pos.y] = cell;
        }

        // 새 위치에 쓰기
        for (int i = 0; i < snapshots.Count; i++)
        {
            var (_, state) = snapshots[i];
            var np = newPositions[i];
            _grid[np.x, np.y] = state;
        }

        Repaint();
    }

    private void TryPaintCell(int col, int row)
    {
        if (_lastPaintCol == col && _lastPaintRow == row)
            return;

        ApplyBrush(col, row);
        _lastPaintCol = col;
        _lastPaintRow = row;
    }

    private void ApplyBrush(int col, int row)
    {
        if (_paintType == PaintType.HpTemplate)
        {
            if (!_templatePlacementArmed)
                return;
            PlaceTemplateAt(col, row);
            Repaint();
            return;
        }

        if (_paintType == PaintType.CurtainTemplate)
        {
            if (!_curtainTemplatePlacementArmed)
                return;
            PlaceCurtainTemplateAt(col, row);
            Repaint();
            return;
        }

        if (_paintType != PaintType.HpTemplate && _paintType != PaintType.HiddenNormal)
            RemoveTemplateContainingCell(col, row);

        var cell = _grid[col, row];
        int colorCount = GetColorCount();

        if (_paintType == PaintType.HiddenNormal)
        {
            // HiddenNormal은 HpBox 전용 (커튼 숨김은 커튼 템플릿 레이어로 처리)
            EnsureSelectedHpGroupExists();
            cell.HiddenColorIndex = Mathf.Clamp(_selectedColorIndex, 0, colorCount - 1);
            cell.HiddenByHpGroupKey = _selectedHpGroupKey;
        }
        else if (_paintType == PaintType.Hp)
        {
            EnsureSelectedHpGroupExists();
            HpGroupSettings selectedGroup = GetSelectedHpGroup();
            bool coversBlock = selectedGroup != null
                && (selectedGroup.Kind == HpBlockKind.Box || selectedGroup.Kind == HpBlockKind.Stone);

            if (coversBlock && cell.Type == PaintType.Normal)
            {
                cell.HiddenColorIndex = cell.ColorIndex;
                cell.HiddenByHpGroupKey = _selectedHpGroupKey;
            }

            cell.Type = _paintType;
            cell.ColorIndex = Mathf.Clamp(_selectedColorIndex, 0, colorCount - 1);
            cell.HpGroupKey = _selectedHpGroupKey;
        }
        else
        {
            cell.Type = _paintType;
            cell.ColorIndex = Mathf.Clamp(_selectedColorIndex, 0, colorCount - 1);
            cell.HpGroupKey = -1;
            if (_paintType == PaintType.Empty)
            {
                cell.HiddenByHpGroupKey = -1;
                cell.CurtainGroupKey = -1;
            }
        }

        _grid[col, row] = cell;
        Repaint();
    }

    private Color GetCellColor(CellState cell)
    {
        if (cell.Type == PaintType.Empty)
            return new Color(0.22f, 0.22f, 0.22f, 1f);

        Color baseColor = GetBallPreviewColor(cell.ColorIndex);
        if (cell.Type == PaintType.Normal)
            return baseColor;

        return Color.Lerp(baseColor, Color.white, 0.35f);
    }

    private bool IsBorderOnlyCell(CellState cell)
    {
        if (cell.Type != PaintType.Hp)
            return false;

        HpGroupSettings hp = FindHpGroup(cell.HpGroupKey);
        return hp != null && (hp.Kind == HpBlockKind.Box || hp.Kind == HpBlockKind.Stone);
    }

    private Color GetOverlayBorderColor(CellState cell)
    {
        return new Color(1f, 0.6f, 0.2f, 1f);
    }

    private Color GetHiddenCellColor(CellState cell)
    {
        if (cell.HiddenByHpGroupKey < 0)
            return new Color(0f, 0f, 0f, 0f);

        Color c = GetBallPreviewColor(cell.HiddenColorIndex);
        c = Color.Lerp(c, Color.black, 0.45f);
        c.a = 0.8f;
        return c;
    }

    private void ResetGrid()
    {
        _grid = new CellState[GridCols, GridRows];
        if (_placedHpTemplates != null) _placedHpTemplates.Clear();
        else _placedHpTemplates = new List<PlacedHpTemplateDef>();
        if (_placedCurtainTemplates != null) _placedCurtainTemplates.Clear();
        else _placedCurtainTemplates = new List<PlacedCurtainTemplateDef>();
        for (int col = 0; col < GridCols; col++)
        {
            for (int row = 0; row < GridRows; row++)
            {
                _grid[col, row] = new CellState
                {
                    Type = PaintType.Empty,
                    ColorIndex = 0,
                    HpGroupKey = -1,
                    CurtainGroupKey = -1,
                    HiddenColorIndex = 0,
                    HiddenByHpGroupKey = -1,
                };
            }
        }
    }

    private void LoadFromStageData()
    {
        if (_stageData == null)
            return;

        _editGridCols = Mathf.Max(1, _stageData.Cols);
        _editGridRows = Mathf.Max(1, _stageData.Rows);
        ResetGrid();

        _hpGroups.Clear();
        _selectedHpGroupKey = -1;
        _nextHpGroupKey = 0;
        _curtainGroups.Clear();
        _selectedCurtainGroupKey = -1;
        _nextCurtainGroupKey = 0;
        _placedHpTemplates = new List<PlacedHpTemplateDef>();
        _placedCurtainTemplates = new List<PlacedCurtainTemplateDef>();

        var hpById = new Dictionary<int, HpBlockDef>();
        for (int i = 0; i < _stageData.HpBlocks.Count; i++)
        {
            HpBlockDef hpDef = _stageData.HpBlocks[i];
            int maxHp = hpDef.Kind == HpBlockKind.Key ? 1 : Mathf.Max(1, hpDef.MaxHp);
            hpById[hpDef.Id] = hpDef;
            _hpGroups.Add(new HpGroupSettings
            {
                EditorKey = hpDef.Id,
                MaxHp = maxHp,
                Kind = hpDef.Kind,
                DamageByAnyColor = hpDef.DamageByAnyColor,
                DamageColorIndex = Mathf.Clamp(hpDef.DamageColorIndex, 0, GetColorCount() - 1),
            });
            _nextHpGroupKey = Mathf.Max(_nextHpGroupKey, hpDef.Id + 1);
        }

        if (_hpGroups.Count == 0)
            CreateDefaultHpGroup();
        else
            _selectedHpGroupKey = _hpGroups[0].EditorKey;

        var curtainById = new Dictionary<int, CurtainDef>();
        for (int i = 0; i < _stageData.Curtains.Count; i++)
        {
            CurtainDef curtain = _stageData.Curtains[i];
            curtainById[curtain.Id] = curtain;
            _curtainGroups.Add(new CurtainGroupSettings
            {
                EditorKey = curtain.Id,
                TargetColorIndex = Mathf.Clamp(curtain.TargetColorIndex, 0, GetColorCount() - 1),
                RequiredCount = Mathf.Max(1, curtain.RequiredCount),
            });
            _nextCurtainGroupKey = Mathf.Max(_nextCurtainGroupKey, curtain.Id + 1);
        }

        if (_curtainGroups.Count == 0)
            CreateDefaultCurtainGroup();
        else
            _selectedCurtainGroupKey = _curtainGroups[0].EditorKey;

        if (_stageData.PlacedHpTemplates != null)
        {
            for (int i = 0; i < _stageData.PlacedHpTemplates.Count; i++)
            {
                PlacedHpTemplateDef src = _stageData.PlacedHpTemplates[i];
                if (src == null || src.Template == null) continue;
                _placedHpTemplates.Add(new PlacedHpTemplateDef
                {
                    Template = src.Template,
                    AnchorGridPos = src.AnchorGridPos,
                    RotationQuarterTurns = Mathf.Clamp(src.RotationQuarterTurns, 0, 3),
                    HpGroupId = src.HpGroupId,
                    MaxHpOverride = src.Template.Kind == HpBlockKind.Key ? 1 : Mathf.Max(1, src.MaxHpOverride),
                    DamageByAnyColor = src.DamageByAnyColor,
                    DamageColorIndex = Mathf.Clamp(src.DamageColorIndex, 0, Mathf.Max(0, GetColorCount() - 1)),
                });
            }
        }

        if (_stageData.PlacedCurtainTemplates != null)
        {
            for (int i = 0; i < _stageData.PlacedCurtainTemplates.Count; i++)
            {
                PlacedCurtainTemplateDef src = _stageData.PlacedCurtainTemplates[i];
                if (src == null || src.Template == null) continue;
                _placedCurtainTemplates.Add(new PlacedCurtainTemplateDef
                {
                    Template = src.Template,
                    AnchorGridPos = src.AnchorGridPos,
                    RotationQuarterTurns = Mathf.Clamp(src.RotationQuarterTurns, 0, 3),
                    CurtainGroupId = src.CurtainGroupId,
                    TargetColorIndex = Mathf.Clamp(src.TargetColorIndex, 0, Mathf.Max(0, GetColorCount() - 1)),
                    RequiredCount = Mathf.Max(1, src.RequiredCount),
                });
            }
        }

        for (int i = 0; i < _stageData.Cells.Count; i++)
        {
            CellDef cellDef = _stageData.Cells[i];
            int col = cellDef.GridPos.x;
            int row = cellDef.GridPos.y;
            if (col < 0 || col >= GridCols || row < 0 || row >= GridRows)
                continue;

            var cell = _grid[col, row];
            cell.ColorIndex = Mathf.Clamp(cellDef.ColorIndex, 0, GetColorCount() - 1);

            if (cellDef.Type == CellType.HpCell)
            {
                cell.Type = PaintType.Hp;
                cell.HpGroupKey = hpById.ContainsKey(cellDef.GroupId) ? cellDef.GroupId : _selectedHpGroupKey;
            }
            else
            {
                if (cellDef.HiddenByHpGroupId >= 0)
                {
                    cell.HiddenColorIndex = Mathf.Clamp(cellDef.ColorIndex, 0, GetColorCount() - 1);
                    cell.HiddenByHpGroupKey = cellDef.HiddenByHpGroupId;
                }
                else
                {
                    cell.Type = PaintType.Normal;
                }
            }

            _grid[col, row] = cell;
        }

        // 커튼 레이어: CoveredCells 기준으로 그리드 셀에 CurtainGroupKey 마킹
        if (_stageData.Curtains != null)
        {
            for (int ci = 0; ci < _stageData.Curtains.Count; ci++)
            {
                CurtainDef curtain = _stageData.Curtains[ci];
                if (curtain.CoveredCells == null) continue;
                foreach (var gp in curtain.CoveredCells)
                {
                    if (gp.x < 0 || gp.x >= GridCols || gp.y < 0 || gp.y >= GridRows) continue;
                    var cell = _grid[gp.x, gp.y];
                    cell.CurtainGroupKey = curtain.Id;
                    _grid[gp.x, gp.y] = cell;
                }
            }
        }

        Repaint();
    }

    private void SaveToStageData()
    {
        if (_stageData == null)
            return;

        Undo.RecordObject(_stageData, "Save Stage Grid");

        _stageData.Cols = GridCols;
        _stageData.Rows = GridRows;
        _stageData.MirrorBelow = false;
        _stageData.BallScaleRatio = Mathf.Max(0.1f, _stageData.BallScaleRatio);

        _stageData.Cells = new List<CellDef>(GridCols * GridRows);
        _stageData.HpBlocks = new List<HpBlockDef>();
        _stageData.Curtains = new List<CurtainDef>();
        _stageData.PlacedHpTemplates = new List<PlacedHpTemplateDef>();
        _stageData.PlacedCurtainTemplates = new List<PlacedCurtainTemplateDef>();

        var usedHpGroupKeys = CollectUsedHpGroupKeys();
        var remap = new Dictionary<int, int>();
        var usedCurtainGroupKeys = CollectUsedCurtainGroupKeys();
        var curtainRemap = new Dictionary<int, int>();
        var curtainCellsById = new Dictionary<int, List<Vector2Int>>();

        for (int i = 0; i < usedHpGroupKeys.Count; i++)
        {
            int oldKey = usedHpGroupKeys[i];
            int newId = i;
            HpGroupSettings group = FindHpGroup(oldKey);

            remap[oldKey] = newId;
            bool isBox = group != null && group.Kind != HpBlockKind.Color;
            int maxHp = group != null && group.Kind == HpBlockKind.Key
                ? 1
                : Mathf.Max(1, group != null ? group.MaxHp : 3);
            _stageData.HpBlocks.Add(new HpBlockDef
            {
                Id = newId,
                MaxHp = maxHp,
                Kind = group != null ? group.Kind : HpBlockKind.Color,
                DamageByAnyColor = isBox || (group == null || group.DamageByAnyColor),
                DamageColorIndex = group != null ? Mathf.Clamp(group.DamageColorIndex, 0, GetColorCount() - 1) : 0,
            });
        }

        for (int i = 0; i < usedCurtainGroupKeys.Count; i++)
        {
            int oldKey = usedCurtainGroupKeys[i];
            int newId = i;
            CurtainGroupSettings group = FindCurtainGroup(oldKey);
            curtainRemap[oldKey] = newId;
            curtainCellsById[newId] = new List<Vector2Int>();
            _stageData.Curtains.Add(new CurtainDef
            {
                Id = newId,
                TargetColorIndex = group != null ? Mathf.Clamp(group.TargetColorIndex, 0, GetColorCount() - 1) : 0,
                RequiredCount = group != null ? Mathf.Max(1, group.RequiredCount) : 1,
                CoveredCells = curtainCellsById[newId],
                CoveredHpGroupIds = new List<int>(),
            });
        }

        for (int i = 0; i < _placedHpTemplates.Count; i++)
        {
            PlacedHpTemplateDef placed = _placedHpTemplates[i];
            if (placed == null || placed.Template == null) continue;
            if (!remap.TryGetValue(placed.HpGroupId, out int remappedGroupId)) continue;

            _stageData.PlacedHpTemplates.Add(new PlacedHpTemplateDef
            {
                Template = placed.Template,
                AnchorGridPos = placed.AnchorGridPos,
                RotationQuarterTurns = Mathf.Clamp(placed.RotationQuarterTurns, 0, 3),
                HpGroupId = remappedGroupId,
                MaxHpOverride = placed.Template.Kind == HpBlockKind.Key ? 1 : Mathf.Max(1, placed.MaxHpOverride),
                DamageByAnyColor = placed.DamageByAnyColor,
                DamageColorIndex = Mathf.Clamp(placed.DamageColorIndex, 0, GetColorCount() - 1),
            });
        }

        for (int i = 0; i < _placedCurtainTemplates.Count; i++)
        {
            PlacedCurtainTemplateDef placed = _placedCurtainTemplates[i];
            if (placed == null || placed.Template == null) continue;
            if (!curtainRemap.TryGetValue(placed.CurtainGroupId, out int remappedCurtainId)) continue;

            _stageData.PlacedCurtainTemplates.Add(new PlacedCurtainTemplateDef
            {
                Template = placed.Template,
                AnchorGridPos = placed.AnchorGridPos,
                RotationQuarterTurns = Mathf.Clamp(placed.RotationQuarterTurns, 0, 3),
                CurtainGroupId = remappedCurtainId,
                TargetColorIndex = Mathf.Clamp(placed.TargetColorIndex, 0, GetColorCount() - 1),
                RequiredCount = Mathf.Max(1, placed.RequiredCount),
            });
        }

        for (int row = 0; row < GridRows; row++)
        {
            for (int col = 0; col < GridCols; col++)
            {
                CellState cell = _grid[col, row];
                bool hasHiddenByHp = cell.HiddenByHpGroupKey >= 0;
                if (cell.Type == PaintType.Empty && !hasHiddenByHp)
                    continue;

                // 커튼 레이어 마킹 — 이 셀이 커튼에 덮여있으면 CoveredCells에 추가
                if (cell.CurtainGroupKey >= 0 && curtainRemap.TryGetValue(cell.CurtainGroupKey, out int mappedCurtainForCell))
                {
                    if (curtainCellsById.TryGetValue(mappedCurtainForCell, out var coveredList))
                    {
                        var gp = new Vector2Int(col, row);
                        if (!coveredList.Contains(gp))
                            coveredList.Add(gp);
                    }
                }

                if (cell.Type == PaintType.Normal)
                {
                    int coveredById = cell.CurtainGroupKey >= 0 && curtainRemap.TryGetValue(cell.CurtainGroupKey, out int cid) ? cid : -1;
                    _stageData.Cells.Add(new CellDef
                    {
                        GridPos = new Vector2Int(col, row),
                        ColorIndex = Mathf.Clamp(cell.ColorIndex, 0, GetColorCount() - 1),
                        Type = CellType.Normal,
                        GroupId = -1,
                        HiddenByHpGroupId = -1,
                        CoveredByCurtainId = coveredById,
                    });
                }
                else if (cell.Type == PaintType.Hp)
                {
                    int mappedGroupId = remap.TryGetValue(cell.HpGroupKey, out int id) ? id : 0;
                    int coveredById = cell.CurtainGroupKey >= 0 && curtainRemap.TryGetValue(cell.CurtainGroupKey, out int cid) ? cid : -1;
                    _stageData.Cells.Add(new CellDef
                    {
                        GridPos = new Vector2Int(col, row),
                        ColorIndex = Mathf.Clamp(cell.ColorIndex, 0, GetColorCount() - 1),
                        Type = CellType.HpCell,
                        GroupId = mappedGroupId,
                        HiddenByHpGroupId = -1,
                        CoveredByCurtainId = coveredById,
                    });

                    // Box/Stone HP 셀 아래 숨겨진 블럭 저장
                    if (hasHiddenByHp && remap.TryGetValue(cell.HiddenByHpGroupKey, out int hiddenMapped))
                    {
                        _stageData.Cells.Add(new CellDef
                        {
                            GridPos = new Vector2Int(col, row),
                            ColorIndex = Mathf.Clamp(cell.HiddenColorIndex, 0, GetColorCount() - 1),
                            Type = CellType.Normal,
                            GroupId = -1,
                            HiddenByHpGroupId = hiddenMapped,
                            CoveredByCurtainId = -1,
                        });
                    }
                }
            }
        }

        // CoveredHpGroupIds: Hp 셀이 커튼에 덮인 경우 그룹 단위로 등록
        for (int row = 0; row < GridRows; row++)
        {
            for (int col = 0; col < GridCols; col++)
            {
                CellState cell = _grid[col, row];
                if (cell.Type != PaintType.Hp) continue;
                if (cell.CurtainGroupKey < 0) continue;
                if (!curtainRemap.TryGetValue(cell.CurtainGroupKey, out int mappedCurtain)) continue;

                CurtainDef curtainDef = _stageData.Curtains.Find(c => c.Id == mappedCurtain);
                if (curtainDef == null) continue;
                int mappedHpGroup = remap.TryGetValue(cell.HpGroupKey, out int hgid) ? hgid : -1;
                if (mappedHpGroup >= 0 && !curtainDef.CoveredHpGroupIds.Contains(mappedHpGroup))
                    curtainDef.CoveredHpGroupIds.Add(mappedHpGroup);
            }
        }

        EditorUtility.SetDirty(_stageData);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private List<int> CollectUsedHpGroupKeys()
    {
        var used = new List<int>();
        var exists = new HashSet<int>();

        for (int row = 0; row < GridRows; row++)
        {
            for (int col = 0; col < GridCols; col++)
            {
                CellState cell = _grid[col, row];
                if (cell.Type != PaintType.Hp)
                    continue;

                int key = cell.HpGroupKey;
                if (key < 0)
                    continue;

                if (exists.Add(key))
                    used.Add(key);
            }
        }

        return used;
    }

    private List<int> CollectUsedCurtainGroupKeys()
    {
        var used = new List<int>();
        var exists = new HashSet<int>();

        for (int row = 0; row < GridRows; row++)
        {
            for (int col = 0; col < GridCols; col++)
            {
                CellState cell = _grid[col, row];
                int key = cell.CurtainGroupKey;
                if (key < 0)
                    continue;

                if (exists.Add(key))
                    used.Add(key);
            }
        }

        return used;
    }

    private void AddHpGroup()
    {
        int key = _nextHpGroupKey++;
        _hpGroups.Add(new HpGroupSettings
        {
            EditorKey = key,
            MaxHp = 3,
            DamageByAnyColor = true,
            DamageColorIndex = 0,
        });
        _selectedHpGroupKey = key;
    }

    private void RemoveSelectedHpGroup()
    {
        HpGroupSettings selected = GetSelectedHpGroup();
        if (selected == null)
            return;

        int removeKey = selected.EditorKey;
        _hpGroups.Remove(selected);
        _placedHpTemplates.RemoveAll(p => p != null && p.HpGroupId == removeKey);

        for (int col = 0; col < GridCols; col++)
        {
            for (int row = 0; row < GridRows; row++)
            {
                CellState cell = _grid[col, row];
                if (cell.Type == PaintType.Hp && cell.HpGroupKey == removeKey)
                {
                    cell.Type = PaintType.Empty;
                    cell.HpGroupKey = -1;
                    _grid[col, row] = cell;
                }
            }
        }

        if (_hpGroups.Count == 0)
            CreateDefaultHpGroup();
        else
            _selectedHpGroupKey = _hpGroups[0].EditorKey;
    }

    private void CreateDefaultHpGroup()
    {
        _hpGroups.Clear();
        _nextHpGroupKey = 0;
        AddHpGroup();
    }

    private void AddCurtainGroup()
    {
        int key = _nextCurtainGroupKey++;
        _curtainGroups.Add(new CurtainGroupSettings
        {
            EditorKey = key,
            TargetColorIndex = 0,
            RequiredCount = 1,
        });
        _selectedCurtainGroupKey = key;
    }

    private void RemoveSelectedCurtainGroup()
    {
        CurtainGroupSettings selected = GetSelectedCurtainGroup();
        if (selected == null)
            return;

        int removeKey = selected.EditorKey;
        _curtainGroups.Remove(selected);
        _placedCurtainTemplates.RemoveAll(p => p != null && p.CurtainGroupId == removeKey);

        for (int col = 0; col < GridCols; col++)
        {
            for (int row = 0; row < GridRows; row++)
            {
                CellState cell = _grid[col, row];
                if (cell.CurtainGroupKey == removeKey)
                {
                    cell.CurtainGroupKey = -1;
                    _grid[col, row] = cell;
                }
            }
        }

        if (_curtainGroups.Count == 0)
            CreateDefaultCurtainGroup();
        else
            _selectedCurtainGroupKey = _curtainGroups[0].EditorKey;
    }

    private void CreateDefaultCurtainGroup()
    {
        _curtainGroups.Clear();
        _nextCurtainGroupKey = 0;
        AddCurtainGroup();
    }

    private void EnsureSelectedHpGroupExists()
    {
        if (GetSelectedHpGroup() != null)
            return;

        if (_hpGroups.Count == 0)
            AddHpGroup();
        else
            _selectedHpGroupKey = _hpGroups[0].EditorKey;
    }

    private void EnsureSelectedCurtainGroupExists()
    {
        if (GetSelectedCurtainGroup() != null)
            return;

        if (_curtainGroups.Count == 0)
            AddCurtainGroup();
        else
            _selectedCurtainGroupKey = _curtainGroups[0].EditorKey;
    }

    private HpGroupSettings GetSelectedHpGroup()
    {
        return FindHpGroup(_selectedHpGroupKey);
    }

    private CurtainGroupSettings GetSelectedCurtainGroup()
    {
        return FindCurtainGroup(_selectedCurtainGroupKey);
    }

    private HpGroupSettings FindHpGroup(int key)
    {
        for (int i = 0; i < _hpGroups.Count; i++)
        {
            if (_hpGroups[i].EditorKey == key)
                return _hpGroups[i];
        }
        return null;
    }

    private CurtainGroupSettings FindCurtainGroup(int key)
    {
        for (int i = 0; i < _curtainGroups.Count; i++)
        {
            if (_curtainGroups[i].EditorKey == key)
                return _curtainGroups[i];
        }
        return null;
    }

    private void PlaceTemplateAt(int anchorCol, int anchorRow)
    {
        if (_selectedHpTemplate == null || _selectedHpTemplate.OccupiedCells == null || _selectedHpTemplate.OccupiedCells.Count == 0)
            return;

        var rotated = new List<Vector2Int>(_selectedHpTemplate.OccupiedCells.Count);
        for (int i = 0; i < _selectedHpTemplate.OccupiedCells.Count; i++)
        {
            Vector2Int local = RotateCellOffset(_selectedHpTemplate.OccupiedCells[i], _templateRotationQuarterTurns);
            int col = anchorCol + local.x;
            int row = anchorRow + local.y;
            if (col < 0 || col >= GridCols || row < 0 || row >= GridRows)
                return;
            rotated.Add(new Vector2Int(col, row));
        }

        for (int i = 0; i < rotated.Count; i++)
        {
            Vector2Int gp = rotated[i];
            CellState occupied = _grid[gp.x, gp.y];
        }

        int hpGroupId = EnsureHpGroupForTemplate();
        HpGroupSettings group = FindHpGroup(hpGroupId);
        if (group == null) return;

        bool coversBlock = _selectedHpTemplate.Kind == HpBlockKind.Box
            || _selectedHpTemplate.Kind == HpBlockKind.Stone;

        RemoveTemplateAtAnchor(anchorCol, anchorRow);

        for (int i = 0; i < rotated.Count; i++)
        {
            Vector2Int gp = rotated[i];
            CellState cell = _grid[gp.x, gp.y];

            // Box/Stone 템플릿 배치 시 기존 Normal 블럭을 Hidden으로 보존
            int hiddenColor = -1;
            int hiddenByHpKey = -1;
            if (coversBlock && cell.Type == PaintType.Normal)
            {
                hiddenColor = cell.ColorIndex;
                hiddenByHpKey = hpGroupId;
            }

            cell.Type = PaintType.Hp;
            cell.ColorIndex = Mathf.Clamp(_templateDamageColorIndex, 0, GetColorCount() - 1);
            cell.HpGroupKey = hpGroupId;
            cell.CurtainGroupKey = -1;
            if (hiddenByHpKey >= 0)
            {
                cell.HiddenColorIndex = hiddenColor;
                cell.HiddenByHpGroupKey = hiddenByHpKey;
            }
            _grid[gp.x, gp.y] = cell;
        }

        _placedHpTemplates.Add(new PlacedHpTemplateDef
        {
            Template = _selectedHpTemplate,
            AnchorGridPos = new Vector2Int(anchorCol, anchorRow),
            RotationQuarterTurns = Mathf.Clamp(_templateRotationQuarterTurns, 0, 3),
            HpGroupId = hpGroupId,
            MaxHpOverride = _selectedHpTemplate.Kind == HpBlockKind.Key ? 1 : Mathf.Max(1, _templateMaxHp),
            DamageByAnyColor = _templateDamageByAnyColor,
            DamageColorIndex = Mathf.Clamp(_templateDamageColorIndex, 0, GetColorCount() - 1),
        });
    }

    private int EnsureHpGroupForTemplate()
    {
        int key = _nextHpGroupKey++;
        bool damageAny = _selectedHpTemplate.Kind == HpBlockKind.Color ? _templateDamageByAnyColor : true;
        int maxHp = _selectedHpTemplate.Kind == HpBlockKind.Key ? 1 : Mathf.Max(1, _templateMaxHp);
        _hpGroups.Add(new HpGroupSettings
        {
            EditorKey = key,
            MaxHp = maxHp,
            Kind = _selectedHpTemplate.Kind,
            DamageByAnyColor = damageAny,
            DamageColorIndex = Mathf.Clamp(_templateDamageColorIndex, 0, GetColorCount() - 1),
        });
        _selectedHpGroupKey = key;
        return key;
    }

    private void RemoveTemplateAtAnchor(int anchorCol, int anchorRow)
    {
        int removeIdx = -1;
        for (int i = 0; i < _placedHpTemplates.Count; i++)
        {
            PlacedHpTemplateDef placed = _placedHpTemplates[i];
            if (placed == null) continue;
            if (placed.AnchorGridPos.x == anchorCol && placed.AnchorGridPos.y == anchorRow)
            {
                removeIdx = i;
                break;
            }
        }
        if (removeIdx < 0) return;

        PlacedHpTemplateDef removed = _placedHpTemplates[removeIdx];
        _placedHpTemplates.RemoveAt(removeIdx);
        for (int col = 0; col < GridCols; col++)
        {
            for (int row = 0; row < GridRows; row++)
            {
                CellState cell = _grid[col, row];
                if (cell.Type == PaintType.Hp && cell.HpGroupKey == removed.HpGroupId)
                {
                    cell.Type = PaintType.Empty;
                    cell.HpGroupKey = -1;
                    _grid[col, row] = cell;
                }
            }
        }
    }

    private void RemoveTemplateContainingCell(int col, int row)
    {
        for (int i = 0; i < _placedHpTemplates.Count; i++)
        {
            PlacedHpTemplateDef placed = _placedHpTemplates[i];
            if (placed == null || placed.Template == null || placed.Template.OccupiedCells == null) continue;

            for (int k = 0; k < placed.Template.OccupiedCells.Count; k++)
            {
                Vector2Int offset = RotateCellOffset(placed.Template.OccupiedCells[k], placed.RotationQuarterTurns);
                int x = placed.AnchorGridPos.x + offset.x;
                int y = placed.AnchorGridPos.y + offset.y;
                if (x == col && y == row)
                {
                    RemoveTemplateAtAnchor(placed.AnchorGridPos.x, placed.AnchorGridPos.y);
                    return;
                }
            }
        }
    }

    private bool TryGetTemplateCellInfo(int col, int row, out bool isAnchor, out HpBlockTemplate template)
    {
        isAnchor = false;
        template = null;

        for (int i = 0; i < _placedHpTemplates.Count; i++)
        {
            PlacedHpTemplateDef placed = _placedHpTemplates[i];
            if (placed == null || placed.Template == null || placed.Template.OccupiedCells == null)
                continue;

            if (placed.AnchorGridPos.x == col && placed.AnchorGridPos.y == row)
                isAnchor = true;

            for (int k = 0; k < placed.Template.OccupiedCells.Count; k++)
            {
                Vector2Int offset = RotateCellOffset(placed.Template.OccupiedCells[k], placed.RotationQuarterTurns);
                int x = placed.AnchorGridPos.x + offset.x;
                int y = placed.AnchorGridPos.y + offset.y;
                if (x == col && y == row)
                {
                    template = placed.Template;
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsInTemplatePreview(int col, int row, int anchorCol, int anchorRow, out bool isAnchor)
    {
        isAnchor = (col == anchorCol && row == anchorRow);
        if (_selectedHpTemplate == null || _selectedHpTemplate.OccupiedCells == null) return false;

        for (int i = 0; i < _selectedHpTemplate.OccupiedCells.Count; i++)
        {
            Vector2Int offset = RotateCellOffset(_selectedHpTemplate.OccupiedCells[i], _templateRotationQuarterTurns);
            if (anchorCol + offset.x == col && anchorRow + offset.y == row)
                return true;
        }

        return false;
    }

    // ── CurtainTemplate 배치 ─────────────────────────────────────
    private void PlaceCurtainTemplateAt(int anchorCol, int anchorRow)
    {
        if (_selectedCurtainTemplate == null || _selectedCurtainTemplate.OccupiedCells == null || _selectedCurtainTemplate.OccupiedCells.Count == 0)
            return;

        var rotated = new List<Vector2Int>(_selectedCurtainTemplate.OccupiedCells.Count);
        for (int i = 0; i < _selectedCurtainTemplate.OccupiedCells.Count; i++)
        {
            Vector2Int local = RotateCellOffset(_selectedCurtainTemplate.OccupiedCells[i], _curtainTemplateRotationQuarterTurns);
            int col = anchorCol + local.x;
            int row = anchorRow + local.y;
            if (col < 0 || col >= GridCols || row < 0 || row >= GridRows)
                return;
            rotated.Add(new Vector2Int(col, row));
        }

        int curtainGroupId = EnsureCurtainGroupForTemplate();

        RemoveCurtainTemplateAtAnchor(anchorCol, anchorRow);

        for (int i = 0; i < rotated.Count; i++)
        {
            Vector2Int gp = rotated[i];
            CellState cell = _grid[gp.x, gp.y];
            // 커튼은 레이어 — 기존 블럭 타입(Normal/Hp)을 유지하고 CurtainGroupKey만 설정
            cell.CurtainGroupKey = curtainGroupId;
            _grid[gp.x, gp.y] = cell;
        }

        _placedCurtainTemplates.Add(new PlacedCurtainTemplateDef
        {
            Template = _selectedCurtainTemplate,
            AnchorGridPos = new Vector2Int(anchorCol, anchorRow),
            RotationQuarterTurns = Mathf.Clamp(_curtainTemplateRotationQuarterTurns, 0, 3),
            CurtainGroupId = curtainGroupId,
            TargetColorIndex = Mathf.Clamp(_curtainTemplateTargetColorIndex, 0, GetColorCount() - 1),
            RequiredCount = Mathf.Max(1, _curtainTemplateRequiredCount),
        });
    }

    private int EnsureCurtainGroupForTemplate()
    {
        int key = _nextCurtainGroupKey++;
        _curtainGroups.Add(new CurtainGroupSettings
        {
            EditorKey = key,
            TargetColorIndex = Mathf.Clamp(_curtainTemplateTargetColorIndex, 0, GetColorCount() - 1),
            RequiredCount = Mathf.Max(1, _curtainTemplateRequiredCount),
        });
        _selectedCurtainGroupKey = key;
        return key;
    }

    private void RemoveCurtainTemplateAtAnchor(int anchorCol, int anchorRow)
    {
        int removeIdx = -1;
        for (int i = 0; i < _placedCurtainTemplates.Count; i++)
        {
            PlacedCurtainTemplateDef placed = _placedCurtainTemplates[i];
            if (placed == null) continue;
            if (placed.AnchorGridPos.x == anchorCol && placed.AnchorGridPos.y == anchorRow)
            {
                removeIdx = i;
                break;
            }
        }
        if (removeIdx < 0) return;

        PlacedCurtainTemplateDef removed = _placedCurtainTemplates[removeIdx];
        _placedCurtainTemplates.RemoveAt(removeIdx);
        for (int col = 0; col < GridCols; col++)
        {
            for (int row = 0; row < GridRows; row++)
            {
                CellState cell = _grid[col, row];
                if (cell.CurtainGroupKey == removed.CurtainGroupId)
                {
                    cell.CurtainGroupKey = -1;
                    _grid[col, row] = cell;
                }
            }
        }
    }

    private bool TryGetCurtainTemplateCellInfo(int col, int row, out bool isAnchor)
    {
        isAnchor = false;

        for (int i = 0; i < _placedCurtainTemplates.Count; i++)
        {
            PlacedCurtainTemplateDef placed = _placedCurtainTemplates[i];
            if (placed == null || placed.Template == null || placed.Template.OccupiedCells == null)
                continue;

            if (placed.AnchorGridPos.x == col && placed.AnchorGridPos.y == row)
                isAnchor = true;

            for (int k = 0; k < placed.Template.OccupiedCells.Count; k++)
            {
                Vector2Int offset = RotateCellOffset(placed.Template.OccupiedCells[k], placed.RotationQuarterTurns);
                int x = placed.AnchorGridPos.x + offset.x;
                int y = placed.AnchorGridPos.y + offset.y;
                if (x == col && y == row)
                    return true;
            }
        }

        return false;
    }

    private bool IsInCurtainTemplatePreview(int col, int row, int anchorCol, int anchorRow, out bool isAnchor)
    {
        isAnchor = (col == anchorCol && row == anchorRow);
        if (_selectedCurtainTemplate == null || _selectedCurtainTemplate.OccupiedCells == null) return false;

        for (int i = 0; i < _selectedCurtainTemplate.OccupiedCells.Count; i++)
        {
            Vector2Int offset = RotateCellOffset(_selectedCurtainTemplate.OccupiedCells[i], _curtainTemplateRotationQuarterTurns);
            if (anchorCol + offset.x == col && anchorRow + offset.y == row)
                return true;
        }

        return false;
    }

    private static Vector2Int RotateCellOffset(Vector2Int input, int quarterTurns)
    {
        int t = ((quarterTurns % 4) + 4) % 4;
        return t switch
        {
            0 => input,
            1 => new Vector2Int(input.y, -input.x),
            2 => new Vector2Int(-input.x, -input.y),
            3 => new Vector2Int(-input.y, input.x),
            _ => input
        };
    }

    private void CreateStageDataAsset()
    {
        string path = EditorUtility.SaveFilePanelInProject(
            "Create StageData",
            "Stage_000",
            "asset",
            "새 스테이지 데이터를 저장할 위치를 선택하세요."
        );

        if (string.IsNullOrEmpty(path))
            return;

        var asset = CreateInstance<StageData>();
        asset.StageName = "New Stage";
        asset.Cols = GridCols;
        asset.Rows = GridRows;
        asset.MirrorBelow = false;
        asset.BallScaleRatio = 1f;
        asset.ColorPalette = StageData.CreateDefaultPalette();
        asset.Cells = new List<CellDef>();
        asset.HpBlocks = new List<HpBlockDef>();
        asset.Curtains = new List<CurtainDef>();
        asset.PlacedHpTemplates = new List<PlacedHpTemplateDef>();
        asset.PlacedCurtainTemplates = new List<PlacedCurtainTemplateDef>();

        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        _stageData = asset;
        ResetGrid();
        if (_hpGroups.Count == 0)
            CreateDefaultHpGroup();
        Selection.activeObject = asset;
    }

    private int GetColorCount()
    {
        if (_stageData == null)
            return BallManager.ColorCount;

        EnsureStagePalette();
        return Mathf.Max(1, _stageData.ColorPalette.Count);
    }

    private int GetColorCount(StageData stage)
    {
        if (stage == null) return BallManager.ColorCount;
        if (stage.ColorPalette == null || stage.ColorPalette.Count == 0) return BallManager.ColorCount;
        return stage.ColorPalette.Count;
    }

    private Color GetBallPreviewColor(int colorIndex)
    {
        if (_stageData == null)
        {
            int idxFallback = Mathf.Clamp(colorIndex, 0, BallManager.ColorCount - 1);
            return BallManager.Colors[idxFallback];
        }

        EnsureStagePalette();
        int idx = Mathf.Clamp(colorIndex, 0, _stageData.ColorPalette.Count - 1);
        return _stageData.ColorPalette[idx].BallColor;
    }

    private void EnsureStagePalette()
    {
        if (_stageData == null) return;

        if (_stageData.ColorPalette == null || _stageData.ColorPalette.Count == 0)
        {
            Undo.RecordObject(_stageData, "Initialize Stage Palette");
            _stageData.ColorPalette = StageData.CreateDefaultPalette();
            EditorUtility.SetDirty(_stageData);
        }
    }

    private void DrawPaletteEditor()
    {
        if (_stageData == null)
            return;

        EnsureStagePalette();
        EditorGUILayout.Space(4f);

        // Foldout 헤더
        _paletteFoldout = EditorGUILayout.Foldout(_paletteFoldout, "Stage Palette (ColorIndex)", true, EditorStyles.foldoutHeader);
        if (!_paletteFoldout)
            return;

        EditorGUI.indentLevel++;

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Add Color", GUILayout.Height(20f)))
        {
            Undo.RecordObject(_stageData, "Add Stage Color");
            _stageData.ColorPalette.Add(new StageColorEntry
            {
                Name = $"Color {_stageData.ColorPalette.Count}",
                BallColor = Color.white,
                BlockBaseColor = Color.white,
                BlockShadeColor = new Color(0.85f, 0.85f, 0.85f, 1f),
                BlockHdrColor = new Color(1.2f, 1.2f, 1.2f, 1f),
            });
            EditorUtility.SetDirty(_stageData);
        }

        using (new EditorGUI.DisabledScope(_stageData.ColorPalette.Count <= 1))
        {
            if (GUILayout.Button("Remove Last", GUILayout.Height(20f)))
            {
                Undo.RecordObject(_stageData, "Remove Stage Color");
                _stageData.ColorPalette.RemoveAt(_stageData.ColorPalette.Count - 1);
                _selectedColorIndex = Mathf.Clamp(_selectedColorIndex, 0, _stageData.ColorPalette.Count - 1);
                EditorUtility.SetDirty(_stageData);
            }
        }
        EditorGUILayout.EndHorizontal();

        bool paletteChanged = false;
        for (int i = 0; i < _stageData.ColorPalette.Count; i++)
        {
            StageColorEntry entry = _stageData.ColorPalette[i];
            EditorGUI.BeginChangeCheck();

            // 한 줄 컴팩트 레이아웃
            EditorGUILayout.BeginHorizontal("box");
            EditorGUILayout.LabelField($"[{i}]", GUILayout.Width(24f));
            entry.Name = EditorGUILayout.TextField(entry.Name, GUILayout.Width(70f));
            EditorGUILayout.LabelField("Ball", GUILayout.Width(28f));
            entry.BallColor = EditorGUILayout.ColorField(GUIContent.none, entry.BallColor, false, false, false, GUILayout.Width(48f));
            EditorGUILayout.LabelField("Base", GUILayout.Width(30f));
            entry.BlockBaseColor = EditorGUILayout.ColorField(GUIContent.none, entry.BlockBaseColor, false, false, false, GUILayout.Width(48f));
            EditorGUILayout.LabelField("Shade", GUILayout.Width(36f));
            entry.BlockShadeColor = EditorGUILayout.ColorField(GUIContent.none, entry.BlockShadeColor, false, false, false, GUILayout.Width(48f));
            EditorGUILayout.LabelField("HDR", GUILayout.Width(28f));
            entry.BlockHdrColor = EditorGUILayout.ColorField(GUIContent.none, entry.BlockHdrColor, true, true, true, GUILayout.Width(48f));
            EditorGUILayout.EndHorizontal();

            if (EditorGUI.EndChangeCheck())
                paletteChanged = true;
        }

        EditorGUI.indentLevel--;

        if (paletteChanged)
            EditorUtility.SetDirty(_stageData);

        EditorGUILayout.Space(6f);
    }
}

// ================================================================
//  StageData 더블클릭 → StageEditorWindow 자동 오픈
// ================================================================
[CustomEditor(typeof(StageData))]
public class StageDataEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space(6f);
        if (GUILayout.Button("Open Stage Editor"))
            StageEditorWindow.OpenWithStage((StageData)target);
    }
}

[InitializeOnLoad]
public static class StageDataDoubleClickHandler
{
    static StageDataDoubleClickHandler()
    {
        EditorApplication.projectWindowItemOnGUI += OnProjectWindowItemGUI;
    }

    private static void OnProjectWindowItemGUI(string guid, Rect selectionRect)
    {
        if (Event.current.type != EventType.MouseDown || Event.current.clickCount != 2)
            return;
        if (!selectionRect.Contains(Event.current.mousePosition))
            return;

        string path = AssetDatabase.GUIDToAssetPath(guid);
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>(path);
        if (stage == null) return;

        StageEditorWindow.OpenWithStage(stage);
        Event.current.Use();
    }
}
