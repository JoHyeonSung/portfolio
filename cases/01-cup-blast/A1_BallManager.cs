// Cup Blast 물리 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: CupBlast_Backup/Assets/Scripts/Common/GameSystem/BallManager.cs
// 읽는 순서: Job 의존성 → 완료·상태 반영 → 스냅샷과 인스턴싱
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 232-261행
    void FixedUpdate()
    {
        if (_isShuttingDown) return;

        // BlocksNative가 준비되지 않았으면 스킵 (LoadStage 전)
        if (!_blockManager.BlocksNative.IsCreated) return;

        // N-1 프레임에 스케줄한 Job을 여기서 완료하고 결과 처리
        CompletePhysicsForMainThreadWrites();

        bool spatialHashDirty = !_spatialHashInitialized || _blockManager.IsSpatialHashDirty;
        if (spatialHashDirty)
            MarkFailSafeBreakableCacheDirty();

        // 레일 공 경로 처리 (메인 스레드)
        ProcessRailBalls();
        UpdateFailSafeNavigations();
        ProcessSingleBallFailSafe(Time.fixedDeltaTime);

        // Spatial Hash 갱신 — 블록 상태가 변경된 경우만 재구축
        int spatialCellSize = Mathf.Max(1, _spatialCellSize);
        int spatialGridWidth = ResolveSpatialGridWidth(spatialCellSize);
        _cachedSpatialCellSize = spatialCellSize;
        _cachedSpatialGridWidth = spatialGridWidth;
        if (spatialHashDirty)
        {
            EnsureSpatialHashCapacity(Mathf.Max(_spatialHashCapacity, _blockManager.BlocksNative.Length * 4));
            _blockManager.RebuildSpatialHash(ref _spatialHash, spatialCellSize, spatialGridWidth);
            _spatialHashInitialized = true;
        }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 281-294행
        JobHandle moveHandle = moveJob.Schedule(MaxBalls, 32);

        var collisionJob = new BallBlockCollisionJob
        {
            Balls = _balls,
            Blocks = _blockManager.BlocksNative,
            SpatialHash = _spatialHash,
            CellSize = spatialCellSize,
            GridWidth = spatialGridWidth,
            Results = _collisionResults.AsParallelWriter(),
        };
        _physicsJobHandle = collisionJob.Schedule(MaxBalls, 16, moveHandle);
        _hasPhysicsInFlight = true;
    }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 307-337행
        // 렌더는 물리 스냅샷으로만 수행 (Job 실행 중 _balls 직접 접근 금지)
        float alpha = Time.fixedDeltaTime > 0f
            ? Mathf.Clamp01(Time.time % Time.fixedDeltaTime / Time.fixedDeltaTime)
            : 1f;
        Mesh activeTrailMesh = _trailMesh != null ? _trailMesh : _runtimeTrailMesh;
        bool canRenderTrail = _enableSimpleTrail
                              && _trailOpacity > 0.0001f
                              && activeTrailMesh != null
                              && _trailMaterial != null;

        int colorCount = ColorCount;
        for (int c = 0; c < colorCount; c++)
        {
            _colorCounts[c] = 0;
            if (canRenderTrail)
                _trailColorCounts[c] = 0;
        }

        for (int i = 0; i < MaxBalls; i++)
        {
            BallData b = _renderSnapshot[i];
            if (!b.IsAlive) continue;

            float3 renderPos = math.lerp(b.PrevPosition, b.Position, alpha);
            int ci = ClampColorIndex(b.ColorIndex);

            _colorMatrices[ci][_colorCounts[ci]++] = Matrix4x4.TRS(
                new Vector3(renderPos.x, renderPos.y, renderPos.z),
                Quaternion.identity,
                Vector3.one * (b.Radius * 2f * _ballMeshNormalize)
            );
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 363-381행
        for (int c = 0; c < colorCount; c++)
        {
            if (_colorCounts[c] <= 0) continue;
            Graphics.DrawMeshInstanced(
                _ballMesh, 0, _colorMaterials[c],
                _colorMatrices[c], _colorCounts[c]
            );
        }

        if (!canRenderTrail) return;

        for (int c = 0; c < colorCount; c++)
        {
            if (_trailColorMaterials[c] == null || _trailColorCounts[c] <= 0) continue;
            Graphics.DrawMeshInstanced(
                activeTrailMesh, 0, _trailColorMaterials[c],
                _trailColorMatrices[c], _trailColorCounts[c]
            );
        }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 923-950행
    void CompletePhysicsForMainThreadWrites()
    {
        if (_isShuttingDown) return;
        if (!_hasPhysicsInFlight) return;
        if (!_balls.IsCreated || !_renderSnapshot.IsCreated || !_collisionResults.IsCreated) return;

        _physicsJobHandle.Complete();
        _hasPhysicsInFlight = false;

        ProcessCollisionResults();
        if (++_targetAssignCounter >= _targetAssignInterval)
        {
            _targetAssignCounter = 0;
            AssignTargets();
        }
        CopyRenderSnapshot();
    }


    /// <summary>
    /// BlockManager 등 외부 시스템이 BlocksNative를 쓰기 전에 호출.
    /// 진행 중인 물리 Job을 안전하게 완료하고 충돌 결과를 반영한다.
    /// </summary>
    public void CompletePendingPhysics()
    {
        if (_isShuttingDown) return;
        CompletePhysicsForMainThreadWrites();
    }
