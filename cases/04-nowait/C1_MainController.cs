// NoWait 자원 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: Shorts_Backup/Assets/Shorts/Scripts/MainController.cs
// 읽는 순서: 생성·현지화 → 입력·패널 정리 → 자원별 해제
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 444-489행
            var sectionStopwatch = System.Diagnostics.Stopwatch.StartNew();

            var handle = gameBaseProperty.prefabRef.InstantiateAsync(gamePanel.transform);
            await handle.Task;
            // gamePanel.panelLoading.transform.SetAsLastSibling();
            var gameBase = handle.Result;
            sectionStopwatch.Stop();
            dcUtil.Log($"[{gameBaseProperty.GetGameName()}] - 프리팹 로딩시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");

            sectionStopwatch.Restart();
            if (gameBaseProperty.localizationTableRef.IsEmpty == false)
            {
                var _preloadHandle = LocalizationSettings.StringDatabase.PreloadTables(gameBaseProperty.localizationTableRef.TableReference);
                await _preloadHandle.Task;
            }


            sectionStopwatch.Stop();
            dcUtil.Log($"[{gameBaseProperty.GetGameName()}] - 로컬라이제이션 테이블 로딩시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");

            await PreloadAllTextsAsync(gameBase.gameObject);
            gameBase.transform.localScale = Vector3.one;
            if (gameListProperty.bPreloadTimelineNextGame == true)
            {
                if (gamePanel != currentPanel)
                    gameBase.SetActive(false);
            }
            gamePanel.gameBase = gameBase.GetComponent<GameBase>();
            gamePanel.gameBase.gameBaseProperty = gameBaseProperty;
            gamePanel.gameBase.InitRenderTexture((int)screenWidth, (int)screenHeight);
            gamePanel.gameBase.SetScale3DGroup();
            gamePanel.gameBase.ApplySafeArea();
            if (gamePanel.gameBase.group3DObjs != null)
            {
                gamePanel.gameBase.stageParent = gamePanel.stageObjs;
                gamePanel.gameBase.group3DObjs.transform.SetParent(gamePanel.stageObjs.transform);
                gamePanel.gameBase.group3DObjs.transform.LocalScale(1f);
                gamePanel.gameBase.group3DObjs.transform.localPosition = Vector3.zero;
            }


            int stageId = Mathf.Clamp(gamePanel.gameBase.LastStageId, 1, gamePanel.gameBase.MaxStage());

            sectionStopwatch.Restart();
            await gamePanel.gameBase.OnStageInit(stageId);
            if (gamePanel.gameBase.gameLight != null) gamePanel.gameBase.gameLight.gameObject.SetActive(false);
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 712-768행
        Queue<GameBase> releaseTargets = new();
        public void PushDestroyTarget(GamePanel gamePanel)
        {
            if (gamePanel.gameBase != null)
            {
                touchInput.RemoveListener(gamePanel.gameBase.gameObject);
                releaseTargets.Enqueue(gamePanel.gameBase);
                // var prevGameBase = gamePanel.gameBase;
                gamePanel.gameBase = null;
            }
        }
        public async Task DestroyGame()
        {
            if (releaseTargets.Count == 0) return;

            var sectionStopwatch = System.Diagnostics.Stopwatch.StartNew();
            while (releaseTargets.TryDequeue(out var prevGameBase))
            {
                sectionStopwatch.Restart();
                if (prevGameBase.gameBaseProperty != null)
                {
                    if (prevGameBase.renderTextureImage != null && prevGameBase.renderTextureImage.texture != null)
                    {
                        prevGameBase.renderTextureImage.texture = null;
                    }
                    if (prevGameBase.renderTextureCamera != null && prevGameBase.renderTextureCamera.targetTexture != null)
                    {
                        prevGameBase.renderTextureCamera.targetTexture.Release();
                        prevGameBase.renderTextureCamera.targetTexture = null;
                    }
                    prevGameBase.gameBaseProperty.prefabRef.ReleaseInstance(prevGameBase.gameObject);
                    if (prevGameBase.gameBaseProperty.localizationTableRef.IsEmpty == false)
                    {
                        LocalizationSettings.StringDatabase.ReleaseTable(prevGameBase.gameBaseProperty.localizationTableRef.TableReference);
                    }
                }
                else
                {
                    Destroy(prevGameBase.gameObject);
                }
                // gamePanel.gameBase = null;

                sectionStopwatch.Stop();
                var name = prevGameBase.gameBaseProperty?.GetGameName() ?? "프로모션";
                dcUtil.Log($"[{name}] - 제거 시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");
            }

            sectionStopwatch.Restart();
            System.GC.Collect();
            UnityEngine.Resources.UnloadUnusedAssets();
            sectionStopwatch.Stop();
            dcUtil.Log($"[GC] - 시간: {sectionStopwatch.ElapsedMilliseconds}ms ({sectionStopwatch.Elapsed.TotalSeconds:F2}s)");

            // GC로 인한 버퍼링 현상을 피하기위해 딜레이를 추가함.
            await Task.Delay(100);
            // await Task.Yield();
        }
