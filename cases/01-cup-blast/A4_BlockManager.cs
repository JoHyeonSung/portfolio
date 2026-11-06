// Cup Blast 스테이지 수명 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: CupBlast_Backup/Assets/Scripts/Common/GameSystem/BlockManager.cs
// 읽는 순서: 스테이지 전환 시 완료 대기와 데이터 재구성
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 242-290행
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
