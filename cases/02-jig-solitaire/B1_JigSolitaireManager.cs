// JigSolitaire | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: Shorts_Backup/Assets/Games/JigSolitaire/Script/JigSolitaireManager.cs
// 읽는 순서: 그룹·입력 → 호출부 await → 배치 검증·재배치
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 701-813행
        public bool CanBeginDrag(PuzzleTile tile)
        {
            if (tile == null) return false;
            if (isGroupMoveInProgress) return false;
            if (isDraggingActive) return false;
            return !tile.IsAutoMoving;
        }

        /// <summary>
        /// 타일 드래그 시작
        /// </summary>
        public void OnTileBeginDrag(PuzzleTile tile)
        {
            if (!CanBeginDrag(tile)) return;
            draggingGroup = GetGroupTiles(tile);
            draggingOriginalGridIndices.Clear();
            draggingAnchorTile = tile;
            isDraggingActive = true;
            
            // 원래 그리드 인덱스 저장
            foreach (var t in draggingGroup)
            {
                draggingOriginalGridIndices.Add(t.gridIndex);
            }
            
            // 그룹 전체 드래그 상태로 설정 + 렌더링 순서 최상위로
            foreach (var t in draggingGroup)
            {
                CanvasGroup cg = t.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 0.6f;
                    cg.blocksRaycasts = false;
                }
                
                // 드래그 그룹을 최상위로 표시
                t.transform.SetAsLastSibling();
            }
            
            dcUtil.Log($"드래그 시작: 그룹 크기 = {draggingGroup.Count}");
        }

        /// <summary>
        /// 타일 드래그 중
        /// </summary>
        public void OnTileDrag(PuzzleTile tile, Vector2 delta)
        {
            if (!isDraggingActive || draggingGroup.Count == 0) return;
            // 그룹 전체 이동
            foreach (var t in draggingGroup)
            {
                t.GetComponent<RectTransform>().anchoredPosition += delta;
            }
        }

        /// <summary>
        /// 타일 드래그 종료
        /// </summary>
        public async void OnTileEndDrag(PuzzleTile tile, PointerEventData eventData)
        {
            if (!isDraggingActive || draggingGroup.Count == 0 || draggingAnchorTile == null) return;
            isDraggingActive = false;

            var localGroup = new List<PuzzleTile>(draggingGroup);
            var localOriginalIndices = new List<int>(draggingOriginalGridIndices);
            var localAnchorTile = draggingAnchorTile;

            draggingGroup.Clear();
            draggingOriginalGridIndices.Clear();
            draggingAnchorTile = null;

            // 그룹 전체 드래그 상태 해제
            foreach (var t in localGroup)
            {
                CanvasGroup cg = t.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 1.0f;
                    cg.blocksRaycasts = true;
                }
            }

            // 앵커 타일의 현재 위치에서 가장 가까운 슬롯 찾기
            int targetSlot = FindNearestSlot(localAnchorTile);
            int anchorIdx = localGroup.IndexOf(localAnchorTile);
            int anchorOriginalSlot = localOriginalIndices[anchorIdx];

            // 같은 위치면 이동하지 않음
            if (targetSlot != -1 && targetSlot != anchorOriginalSlot)
            {
                dcUtil.Log($"드롭 대상 슬롯: {targetSlot}");

                // 드래그 그룹을 타겟 슬롯으로 이동 (애니메이션 완료 대기)
                await MoveGroupToSlot(localGroup, localAnchorTile, localOriginalIndices, targetSlot);

                // 그룹 재감지 (MoveGroupToSlot 완료 후 실행)
                DetectAndMergeGroups();

                // 클리어 체크
                CheckGameClear();

                DebugPrintState("드롭 후");
            }
            else
            {
                dcUtil.Log("같은 위치 또는 유효하지 않은 위치, 원래 위치로 복귀");
                RestoreOriginalPositions(localGroup, localOriginalIndices);
            }

            isDraggingActive = false;
            draggingGroup.Clear();
            draggingOriginalGridIndices.Clear();
            draggingAnchorTile = null;
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 842-1014행
        private async Task MoveGroupToSlot( List<PuzzleTile> draggingGroupTiles, PuzzleTile localAnchorTile, List<int> localOriginalIndices, int targetSlot)
        {
            isGroupMoveInProgress = true;
            try
            {
            // 앵커 타일의 원래 gridIndex
            int anchorIdx = draggingGroupTiles.IndexOf(localAnchorTile);
            int anchorOriginalGridIndex = localOriginalIndices[anchorIdx];
            
            // 행/열 오프셋 계산 (대각선 이동 지원)
            int anchorRow = anchorOriginalGridIndex / gridSize;
            int anchorCol = anchorOriginalGridIndex % gridSize;
            int targetRow = targetSlot / gridSize;
            int targetCol = targetSlot % gridSize;
            
            int rowOffset = targetRow - anchorRow;
            int colOffset = targetCol - anchorCol;
            
            // 드래그 그룹의 새 위치 계산
            List<int> newSlots = new List<int>();
            bool validPlacement = true;
            
            for (int i = 0; i < draggingGroupTiles.Count; i++)
            {
                int originalGridIdx = localOriginalIndices[i];
                int originalRow = originalGridIdx / gridSize;
                int originalCol = originalGridIdx % gridSize;
                
                int newRow = originalRow + rowOffset;
                int newCol = originalCol + colOffset;
                
                // 범위 체크
                if (newRow < 0 || newRow >= gridSize || newCol < 0 || newCol >= gridSize)
                {
                    validPlacement = false;
                    break;
                }
                
                int newGridIdx = newRow * gridSize + newCol;
                newSlots.Add(newGridIdx);
            }
            
            if (!validPlacement)
            {
                dcUtil.Log("유효하지 않은 배치, 원래 위치로 복귀");
                RestoreOriginalPositions(draggingGroupTiles, localOriginalIndices);
                return;
            }
            
            // 새 위치에 있는 타일들 수집 (드래그 그룹 제외)
            HashSet<PuzzleTile> displacedTiles = new HashSet<PuzzleTile>();
            foreach (int slot in newSlots)
            {
                PuzzleTile occupant = gridSlots[slot];
                if (occupant != null && !draggingGroupTiles.Contains(occupant))
                {
                    displacedTiles.Add(occupant);
                }
            }
            
            // 드래그 그룹의 원래 슬롯들
            List<int> originalSlots = new List<int>(localOriginalIndices);
            
            // 1. 모든 관련 슬롯 비우기
            foreach (int slot in originalSlots)
                gridSlots[slot] = null;
            foreach (int slot in newSlots)
                gridSlots[slot] = null;
            
            // 2. 드래그 그룹을 새 위치로 배치 (형태 유지)
            for (int i = 0; i < draggingGroupTiles.Count; i++)
            {
                PlaceTileInSlot(draggingGroupTiles[i], newSlots[i]);
            }
            
            // 3. 밀려난 타일들에게 반대 오프셋 방향으로 연속 이동 (형태 유지)
            // 정규화된 이동 방향 (한 칸씩 이동)
            int stepRow = rowOffset != 0 ? (rowOffset > 0 ? -1 : 1) : 0;
            int stepCol = colOffset != 0 ? (colOffset > 0 ? -1 : 1) : 0;
            
            // 현재 빈 슬롯 목록
            HashSet<int> emptySlotSet = new HashSet<int>();
            for (int i = 0; i < gridSlots.Length; i++)
            {
                if (gridSlots[i] == null)
                    emptySlotSet.Add(i);
            }
            
            // 각 밀려난 타일에 반대 방향으로 연속 이동 적용
            List<Task> animationTasks = new();

            foreach (var tile in displacedTiles)
            {
                int tileRow = tile.gridIndex / gridSize;
                int tileCol = tile.gridIndex % gridSize;

                int destRow = tileRow + stepRow;
                int destCol = tileCol + stepCol;
                bool found = false;

                // 반대 방향으로 빈 슬롯을 찾을 때까지 연속 이동
                while (destRow >= 0 && destRow < gridSize &&
                       destCol >= 0 && destCol < gridSize)
                {
                    int destSlot = destRow * gridSize + destCol;

                    if (emptySlotSet.Contains(destSlot))
                    {
                        animationTasks.Add(PlaceTileInSlotAnimated(tile, destSlot));
                        emptySlotSet.Remove(destSlot);
                        found = true;
                        break;
                    }

                    // 같은 방향으로 한 칸 더 이동
                    destRow += stepRow;
                    destCol += stepCol;
                }

                // Fallback: 반대 방향에서 못 찾으면 가장 가까운 빈 슬롯으로 이동
                if (!found)
                {
                    int nearestSlot = FindNearestEmptySlot(tile.gridIndex, emptySlotSet);
                    if (nearestSlot != -1)
                    {
                        animationTasks.Add(PlaceTileInSlotAnimated(tile, nearestSlot));
                        emptySlotSet.Remove(nearestSlot);
                    }
                }
            }

            PlayEffectSound("click_block02");

            // 모든 애니메이션이 완료될 때까지 대기
            await Task.WhenAll(animationTasks);
            }
            finally
            {
                isGroupMoveInProgress = false;
            }
        }

        /// <summary>
        /// 특정 슬롯에서 가장 가까운 빈 슬롯 찾기
        /// </summary>
        private int FindNearestEmptySlot(int fromSlot, HashSet<int> emptySlots)
        {
            if (emptySlots.Count == 0) return -1;
            
            int fromRow = fromSlot / gridSize;
            int fromCol = fromSlot % gridSize;
            
            int nearestSlot = -1;
            float minDistance = float.MaxValue;
            
            foreach (int slot in emptySlots)
            {
                int toRow = slot / gridSize;
                int toCol = slot % gridSize;
                
                // 맨해튼 거리 사용
                float dist = Mathf.Abs(toRow - fromRow) + Mathf.Abs(toCol - fromCol);
                
                // 거리가 같으면 인덱스가 낮은 슬롯 우선
                if (dist < minDistance || (dist == minDistance && slot < nearestSlot))
                {
                    minDistance = dist;
                    nearestSlot = slot;
                }
            }
            
            return nearestSlot;
        }
