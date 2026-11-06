// SandBlast | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: Shorts_Backup/Assets/Games/SandBlast/Script/GridManager_Optimized.cs
// 읽는 순서: 갱신 조건 → 정착·재활성 → BFS → 텍스처 반영
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 170-195행
                // 정착 후 물리 시뮬레이션 (병렬 실행)
                // 단, 애니메이션이 방금 완료된 프레임에는 물리 처리를 건너뜀
                // 최적화: 물리가 활성화된 경우에만 실행
                if (!justCompletedFall && isPhysicsActive)
                {
                    physicsTimer += Time.deltaTime;
                    if (physicsTimer >= settlingUpdateInterval)
                    {
                        UpdatePhysics();
                        physicsTimer = 0f;
                    }
                }
                else if (justCompletedFall)
                {
                    // 다음 프레임부터 물리 처리 재개
                    justCompletedFall = false;
                }
            }

            // 텍스처 업데이트
            if (needsTextureUpdate)
            {
                UpdateTexture();
                needsTextureUpdate = false;
            }
        }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 295-323행
        private void RenderGrid()
        {
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    Color cellColor = grid[y, x] ?? emptyCellColor;

                    // Grid Y=0이 하단이므로 텍스처와 일치 (Y축 반전 불필요)
                    int pixelIndex = y * gridWidth + x;

                    pixels[pixelIndex] = cellColor;
                }
            }

            needsTextureUpdate = true;
        }

        /// <summary>
        /// 텍스처 업데이트 (배치 처리)
        /// </summary>
        private void UpdateTexture()
        {
            if (gridTexture != null && pixels != null)
            {
                gridTexture.SetPixels(pixels);
                gridTexture.Apply();
            }
        }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 680-752행
            // 위에서 아래로 처리 (중력 시뮬레이션, Y=0이 바닥)
            for (int y = 1; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    // 떨어지는 중인 셀은 물리 처리에서 제외
                    // if (hasFallingCells && fallingCellMarks[y, x])
                    //     continue;

                    if (grid[y, x] != null)
                    {
                        Color color = grid[y, x].Value;

                        // 바로 아래가 비어있는지 확인 (y-1이 아래)
                        if (grid[y - 1, x] == null)
                        {
                            grid[y, x] = null;
                            grid[y - 1, x] = color;
                            UpdateCell(x, y);
                            UpdateCell(x, y - 1);
                            moved = true;
                        }
                        // 대각선 방향 확인 (GC 최적화: 미리 생성된 배열 재사용)
                        else
                        {
                            int[] directions = Random.value < 0.5f ? diagonalDirLeft : diagonalDirRight;

                            foreach (int dir in directions)
                            {
                                int nx = x + dir;
                                if (IsValidPosition(nx, y - 1) && grid[y - 1, nx] == null)
                                {
                                    grid[y, x] = null;
                                    grid[y - 1, nx] = color;
                                    UpdateCell(x, y);
                                    UpdateCell(nx, y - 1);
                                    moved = true;
                                    break;
                                }
                            }
                        }
                    }
                }
            }

            // 움직임 추적 및 물리 비활성화 처리
            if (moved)
            {
                noMovementFrames = 0;
            }
            else
            {
                noMovementFrames++;

                // 첫 번째 움직임이 없을 때만 라인 체크 (과도한 BFS 방지)
                if (noMovementFrames == 1)
                {
                    CheckAndClearLines();
                }

                // 연속으로 움직임이 없으면 물리 비활성화
                if (noMovementFrames >= MAX_NO_MOVEMENT_FRAMES)
                {
                    isPhysicsActive = false;
                    
                    // 물리 처리 완료 후 게임 오버 체크
                    if (gameManager != null)
                    {
                        gameManager.CheckGameOverAfterPhysics();
                    }
                }
            }
        }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 759-795행
        private void CheckAndClearLines()
        {
            reusableCleared.Clear();

            // 바닥(Y=0)부터 좌측 열(x=0)의 각 셀 체크 (순차 제거)
            for (int y = 0; y < gridHeight; y++)
            {
                if (grid[y, 0] == null)
                    continue;

                Color startColor = grid[y, 0].Value;

                // BFS로 연결된 블록 찾기 (재사용 컬렉션 사용)
                FindConnectedPath(0, y, startColor);

                // 우측 끝까지 도달했는지 확인
                bool reachedRight = false;
                foreach (var cell in reusableVisited)
                {
                    if (cell.x == gridWidth - 1)
                    {
                        reachedRight = true;
                        break;
                    }
                }

                // 좌측→우측 경로가 완성되면 제거하고 즉시 종료 (하나씩만 처리)
                if (reachedRight)
                {
                    foreach (var cell in reusableVisited)
                    {
                        reusableCleared.Add(cell);
                    }

                    // 하나 찾았으면 바로 제거하고 종료 (순차 처리)
                    break;
                }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 844-899행
                afterRemoveTimer = 0f;
                needAfterRemove = true;

                // 블록 제거 후 물리 재활성화 (위의 블록들이 떨어져야 함)
                isPhysicsActive = true;
                noMovementFrames = 0;
            }
        }

        /// <summary>
        /// BFS로 같은 색으로 연결된 모든 셀 찾기
        /// GC 최적화: 재사용 가능한 컬렉션 및 Vector2Int 재사용 (결과는 reusableVisited에 저장)
        /// 8방향 탐색: 상하좌우 + 대각선
        /// </summary>
        private void FindConnectedPath(int startX, int startY, Color targetColor)
        {
            reusableVisited.Clear();
            reusableQueue.Clear();

            tempNextPos.x = startX;
            tempNextPos.y = startY;
            reusableQueue.Enqueue(tempNextPos);
            reusableVisited.Add(tempNextPos);

            while (reusableQueue.Count > 0)
            {
                Vector2Int current = reusableQueue.Dequeue();

                // 인접한 8방향 탐색 (static 배열 사용)
                foreach (var dir in Directions)
                {
                    int nx = current.x + dir.x;
                    int ny = current.y + dir.y;

                    // GC 최적화: 유효성 먼저 체크 (Vector2Int 생성 전)
                    if (!IsValidPosition(nx, ny))
                        continue;

                    // 그리드 셀이 비어있거나 다른 색이면 스킵
                    if (grid[ny, nx] == null || !ColorsEqual(grid[ny, nx].Value, targetColor))
                        continue;

                    // GC 최적화: tempNextPos 재사용
                    tempNextPos.x = nx;
                    tempNextPos.y = ny;

                    // 이미 방문한 셀이면 스킵
                    if (reusableVisited.Contains(tempNextPos))
                        continue;

                    // 방문 처리 및 큐에 추가
                    reusableVisited.Add(tempNextPos);
                    reusableQueue.Enqueue(tempNextPos);
                }
            }
        }
