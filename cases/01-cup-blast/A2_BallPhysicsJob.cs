// Cup Blast 충돌 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: CupBlast_Backup/Assets/Scripts/Common/GameSystem/BallPhysicsJob.cs
// 읽는 순서: 이동 영역 후보 조회 → 확장 AABB 선분 검사 → 최초 HitT
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 445-464행
public struct BallBlockCollisionJob : IJobParallelFor
{
    [ReadOnly] public NativeArray<BallData>  Balls;
    [ReadOnly] public NativeArray<BlockData> Blocks;
    [ReadOnly] public NativeParallelMultiHashMap<int, int> SpatialHash;
    [ReadOnly] public int CellSize;
    [ReadOnly] public int GridWidth;

    public NativeQueue<CollisionResult>.ParallelWriter Results;

    public void Execute(int ballIdx)
    {
        BallData b = Balls[ballIdx];
        if (!b.IsAlive || b.IsRailBall) return;
        if (b.IsFailSafeNavigating && !b.IsFailSafeFinalApproach) return;

        float3 from = b.PrevPosition;
        float3 to   = b.Position;
        float collisionRadius = b.CollisionRadius > 0f ? b.CollisionRadius : b.Radius;

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 487-540행
        // 스윕 AABB: PrevPosition ~ Position 전체 범위로 셀 탐색
        float3 sweepMin = math.min(from, to) - collisionRadius;
        float3 sweepMax = math.max(from, to) + collisionRadius;

        int x0 = (int)math.floor(sweepMin.x / CellSize);
        int x1 = (int)math.floor(sweepMax.x / CellSize);
        int y0 = (int)math.floor(sweepMin.y / CellSize);
        int y1 = (int)math.floor(sweepMax.y / CellSize);

        float  bestT        = float.MaxValue;
        int    bestBlockIdx = -1;
        float3 bestHitPoint = float3.zero;

        for (int cx = x0; cx <= x1; cx++)
        for (int cy = y0; cy <= y1; cy++)
        {
            int cellKey = cx + cy * GridWidth;

            if (!SpatialHash.TryGetFirstValue(cellKey, out int blockIdx, out var it))
                continue;

            do
            {
                BlockData blk = Blocks[blockIdx];
                if (!blk.IsAlive || blk.IsCoveredByStone) continue;

                // 스윕: 구가 AABB를 지나가는 최초 시점 t (0~1) 계산
                float  t;
                float3 hitPoint;
                if (!SweepSphereAABB(from, to, collisionRadius, blk.Min, blk.Max, out t, out hitPoint))
                    continue;

                if (t < bestT)
                {
                    bestT        = t;
                    bestBlockIdx = blockIdx;
                    bestHitPoint = hitPoint;
                }

            } while (SpatialHash.TryGetNextValue(out blockIdx, ref it));
        }

        if (bestBlockIdx < 0) return;

        BlockData best = Blocks[bestBlockIdx];
        Results.Enqueue(new CollisionResult
        {
            BallIndex   = ballIdx,
            BlockIndex  = bestBlockIdx,
            IsSameColor = b.ColorIndex == best.ColorIndex,
            HitPoint    = bestHitPoint,
            HitT        = bestT,
        });
    }
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 545-592행
    static bool SweepSphereAABB(
        float3 from, float3 to, float radius,
        float3 bMin, float3 bMax,
        out float t, out float3 hitPoint)
    {
        // Minkowski 합: AABB를 radius 만큼 확장
        float3 eMin = bMin - radius;
        float3 eMax = bMax + radius;

        float3 dir = to - from;
        float  tMin = 0f;
        float  tMax = 1f;

        // X축
        if (math.abs(dir.x) < 1e-6f)
        {
            if (from.x < eMin.x || from.x > eMax.x) { t = 0f; hitPoint = float3.zero; return false; }
        }
        else
        {
            float t1 = (eMin.x - from.x) / dir.x;
            float t2 = (eMax.x - from.x) / dir.x;
            if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }
            tMin = math.max(tMin, t1);
            tMax = math.min(tMax, t2);
            if (tMin > tMax) { t = 0f; hitPoint = float3.zero; return false; }
        }

        // Y축
        if (math.abs(dir.y) < 1e-6f)
        {
            if (from.y < eMin.y || from.y > eMax.y) { t = 0f; hitPoint = float3.zero; return false; }
        }
        else
        {
            float t1 = (eMin.y - from.y) / dir.y;
            float t2 = (eMax.y - from.y) / dir.y;
            if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }
            tMin = math.max(tMin, t1);
            tMax = math.min(tMax, t2);
            if (tMin > tMax) { t = 0f; hitPoint = float3.zero; return false; }
        }

        t = math.clamp(tMin, 0f, 1f);
        float3 centerAtHit = from + dir * t;
        hitPoint = math.clamp(centerAtHit, bMin, bMax);
        return true;
    }
