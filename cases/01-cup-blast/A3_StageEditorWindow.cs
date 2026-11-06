// Cup Blast 제작 도구 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: CupBlast_Backup/Assets/Scripts/Common/GameSystem/Editor/StageEditorWindow.cs
// 읽는 순서: 도구 진입 → 편집·저장 관련 호출 관계 확인
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 142-150행
    private void OnGUI()
    {
        DrawHeader();
        DrawPaletteEditor();
        DrawBrushSettings();
        DrawGrid();
        HandleDragEnd(Event.current);
    }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 644-720행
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

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 1079-1110행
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
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 1230-1261행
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
