using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

// ================================================================
//  공→타겟 직선 경로에 블록이 없는지 검사하는 유틸리티.
//  Spatial Hash 기반 DDA 그리드 순회 + 선분-AABB 교차 판정.
//  BallMoveJob / BallReflectJob 양쪽에서 사용.
// ================================================================
[BurstCompile]
public static class BallPhysicsUtil
{
    public static bool IsPathClear(
        float3 from, float3 to, int skipBlockIndex,
        NativeParallelMultiHashMap<int, int> spatialHash,
        NativeArray<BlockData> blocks,
        int cellSize, int gridWidth)
    {
        float2 start = new float2(from.x, from.y);
        float2 end   = new float2(to.x, to.y);
        float2 dir   = end - start;
        float  dist  = math.length(dir);
        if (dist < 0.001f) return true;
        dir /= dist;

        // DDA 초기화
        int cx = (int)math.floor(start.x / cellSize);
        int cy = (int)math.floor(start.y / cellSize);
        int endCx = (int)math.floor(end.x / cellSize);
        int endCy = (int)math.floor(end.y / cellSize);

        int stepX = dir.x >= 0 ? 1 : -1;
        int stepY = dir.y >= 0 ? 1 : -1;

        float tMaxX, tMaxY, tDeltaX, tDeltaY;

        if (math.abs(dir.x) > 0.0001f)
        {
            float nextBoundX = (cx + (stepX > 0 ? 1 : 0)) * cellSize;
            tMaxX  = (nextBoundX - start.x) / dir.x;
            tDeltaX = cellSize / math.abs(dir.x);
        }
        else
        {
            tMaxX   = float.MaxValue;
            tDeltaX = float.MaxValue;
        }

        if (math.abs(dir.y) > 0.0001f)
        {
            float nextBoundY = (cy + (stepY > 0 ? 1 : 0)) * cellSize;
            tMaxY  = (nextBoundY - start.y) / dir.y;
            tDeltaY = cellSize / math.abs(dir.y);
        }
        else
        {
            tMaxY   = float.MaxValue;
            tDeltaY = float.MaxValue;
        }

        // 그리드 셀 순회 (최대 스텝 제한으로 무한루프 방지)
        int maxSteps = math.abs(endCx - cx) + math.abs(endCy - cy) + 2;
        for (int s = 0; s < maxSteps; s++)
        {
            int key = cx + cy * gridWidth;
            if (spatialHash.TryGetFirstValue(key, out int bi,
                    out NativeParallelMultiHashMapIterator<int> it))
            {
                do
                {
                    if (bi == skipBlockIndex) continue;
                    BlockData blk = blocks[bi];
                    if (!blk.IsAlive) continue;

                    // 2D 선분-AABB 교차 검사
                    if (LineIntersectsAABB2D(start, dir, dist,
                            new float2(blk.Min.x, blk.Min.y),
                            new float2(blk.Max.x, blk.Max.y)))
                        return false;
                }
                while (spatialHash.TryGetNextValue(out bi, ref it));
            }

            if (cx == endCx && cy == endCy) break;

            if (tMaxX < tMaxY)
            {
                cx += stepX;
                tMaxX += tDeltaX;
            }
            else
            {
                cy += stepY;
                tMaxY += tDeltaY;
            }
        }

        return true;
    }

    static bool LineIntersectsAABB2D(float2 origin, float2 dir, float dist,
        float2 bmin, float2 bmax)
    {
        float tMin = 0f;
        float tMax = dist;

        // X축
        if (math.abs(dir.x) < 1e-6f)
        {
            if (origin.x < bmin.x || origin.x > bmax.x) return false;
        }
        else
        {
            float t1 = (bmin.x - origin.x) / dir.x;
            float t2 = (bmax.x - origin.x) / dir.x;
            if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }
            tMin = math.max(tMin, t1);
            tMax = math.min(tMax, t2);
            if (tMin > tMax) return false;
        }

        // Y축
        if (math.abs(dir.y) < 1e-6f)
        {
            if (origin.y < bmin.y || origin.y > bmax.y) return false;
        }
        else
        {
            float t1 = (bmin.y - origin.y) / dir.y;
            float t2 = (bmax.y - origin.y) / dir.y;
            if (t1 > t2) { float tmp = t1; t1 = t2; t2 = tmp; }
            tMin = math.max(tMin, t1);
            tMax = math.min(tMax, t2);
            if (tMin > tMax) return false;
        }

        return true;
    }
}

// ================================================================
//  BallMoveJob
//
//  공 이동 + 벽 반사. 블럭 충돌과 분리하여 Job 체인으로 연결.
//  IJobParallelFor: 공마다 독립적으로 병렬 처리.
//
//  PrevPosition을 매 FixedUpdate 시작 시점에 기록 → Trail 셰이더 사용.
//
//  서브스텝 없음 — 터널링은 BallBlockCollisionJob의 Sweep이 처리.
//  벽 반사는 축별 독립 clamp+reflect로 코너 반사도 정확.
// ================================================================
[BurstCompile]
public struct BallMoveJob : IJobParallelFor
{
    public NativeArray<BallData> Balls;

    [ReadOnly] public WallBounds Bounds;
    [ReadOnly] public float      FixedDeltaTime;
    [ReadOnly] public bool       EnableWallBounceJitter;
    [ReadOnly] public float      BaseWallBounceJitterRad;
    [ReadOnly] public bool       EnableAdaptiveWallJitter;
    [ReadOnly] public int        AdaptiveJitterStartBounce;
    [ReadOnly] public float      AdaptiveJitterStepRad;
    [ReadOnly] public float      AdaptiveJitterMaxExtraRad;

    // ── 반사 바이어싱 ──────────────────────────────────────────
    [ReadOnly] public NativeArray<BlockData> Blocks;
    [ReadOnly] public NativeArray<float> PerBallBias; // 공별 바이어스 강도 (컵 남은 비율 기반)

    // ── LOS(Line-of-Sight) 체크용 ─────────────────────────────
    [ReadOnly] public NativeParallelMultiHashMap<int, int> SpatialHash;
    [ReadOnly] public int SpatialCellSize;
    [ReadOnly] public int SpatialGridWidth;

    public void Execute(int i)
    {
        BallData b = Balls[i];
        if (!b.IsAlive) return;
        float collisionRadius = b.CollisionRadius > 0f ? b.CollisionRadius : b.Radius;

        // 이전 위치 기록 (Trail 셰이더용)
        b.PrevPosition = b.Position;

        // 출발 대기 중인 공은 이동 없이 delay만 차감
        if (b.StartDelay > 0f)
        {
            b.StartDelay -= FixedDeltaTime;
            Balls[i] = b;
            return;
        }

        // 레일 공은 직선 이동만, 벽 반사 없음
        if (b.IsRailBall)
        {
            b.RailElapsedTime += FixedDeltaTime;
            Balls[i] = b;
            return;
        }

        if (b.IsFailSafeNavigating)
        {
            float3 toWaypoint = b.FailSafeWaypoint - b.Position;
            toWaypoint.z = 0f;
            float distToWaypoint = math.length(toWaypoint);
            float moveSpeed = math.max(0f, b.FailSafeMoveSpeed);
            float moveDist = moveSpeed * FixedDeltaTime;

            if (distToWaypoint <= 0.0001f || moveDist >= distToWaypoint)
            {
                b.Position = b.FailSafeWaypoint;
            }
            else
            {
                float3 dir = toWaypoint / distToWaypoint;
                b.Position += dir * moveDist;
            }

            float3 failSafeVelocity = b.Position - b.PrevPosition;
            if (FixedDeltaTime > 0.0001f)
                failSafeVelocity /= FixedDeltaTime;
            failSafeVelocity.z = 0f;
            b.Velocity = failSafeVelocity;

            Balls[i] = b;
            return;
        }

        // ── 버스트 Free-Ball 이징 감쇠 ──────────────────────────
        // InitialSpeed → NormalSpeed 로 InSin/OutSin 이징 적용.
        if (b.IsBurstFreeBall && b.BurstEaseDuration > 0.0001f)
        {
            b.BurstEaseTimer += FixedDeltaTime;
            float t = math.saturate(b.BurstEaseTimer / b.BurstEaseDuration);
            float eased = b.BurstEaseUseInSin != 0
                ? 1f - math.cos(t * math.PI * 0.5f)   // InSin
                : math.sin(t * math.PI * 0.5f);       // OutSin
            float curMag = math.length(b.Velocity);
            if (curMag > 0.0001f)
            {
                float target = math.lerp(b.BurstInitialSpeed, b.BurstNormalSpeed, eased);
                b.Velocity = (b.Velocity / curMag) * target;
            }
            if (t >= 1f)
            {
                b.IsBurstFreeBall = false;
            }
        }

        // ── 이동 (서브스텝 없음) ─────────────────────────────────
        b.Position += b.Velocity * FixedDeltaTime;

        // ── 벽 반사 (AABB) ───────────────────────────────────────
        bool bounced = false;

        if (b.Position.x - collisionRadius < Bounds.MinX)
        {
            b.Position.x = Bounds.MinX + collisionRadius;
            b.Velocity.x = math.abs(b.Velocity.x);
            bounced = true;
        }
        else if (b.Position.x + collisionRadius > Bounds.MaxX)
        {
            b.Position.x = Bounds.MaxX - collisionRadius;
            b.Velocity.x = -math.abs(b.Velocity.x);
            bounced = true;
        }

        if (b.Position.y - collisionRadius < Bounds.MinY)
        {
            b.Position.y = Bounds.MinY + collisionRadius;
            b.Velocity.y = math.abs(b.Velocity.y);
            bounced = true;
        }
        else if (b.Position.y + collisionRadius > Bounds.MaxY)
        {
            b.Position.y = Bounds.MaxY - collisionRadius;
            b.Velocity.y = -math.abs(b.Velocity.y);
            bounced = true;
        }

        if (b.Position.z - collisionRadius < Bounds.MinZ)
        {
            b.Position.z = Bounds.MinZ + collisionRadius;
            b.Velocity.z = math.abs(b.Velocity.z);
            bounced = true;
        }
        else if (b.Position.z + collisionRadius > Bounds.MaxZ)
        {
            b.Position.z = Bounds.MaxZ - collisionRadius;
            b.Velocity.z = -math.abs(b.Velocity.z);
            bounced = true;
        }

        if (bounced)
        {
            b.WallBounceCount++;
            ApplyWallBounceJitter(ref b, i);

            // ── 벽 반사 바이어싱: LOS 클리어 시 직행, 막힘 시 접선 유도 ──
            float wallBias = PerBallBias[i];
            if (wallBias > 0f && b.TargetBlockIndex >= 0
                && b.TargetBlockIndex < Blocks.Length)
            {
                BlockData target = Blocks[b.TargetBlockIndex];
                if (target.IsAlive)
                {
                    float speed = math.length(b.Velocity);
                    if (speed > 0.0001f)
                    {
                        float3 targetCenter = (target.Min + target.Max) * 0.5f;
                        float3 toTarget3 = targetCenter - b.Position;
                        toTarget3.z = 0f;
                        float3 toTarget = math.normalizesafe(toTarget3);
                        float3 curDir   = b.Velocity / speed;

                        if (BallPhysicsUtil.IsPathClear(b.Position, targetCenter,
                                b.TargetBlockIndex, SpatialHash, Blocks,
                                SpatialCellSize, SpatialGridWidth))
                        {
                            // 경로 열림: 타겟으로 직행
                            b.Velocity = toTarget * speed;
                        }
                        else
                        {
                            // 경로 막힘: 벽 법선 기준 접선 유도로 우회
                            float3 wallNormal = float3.zero;
                            float cr = b.CollisionRadius > 0f ? b.CollisionRadius : b.Radius;
                            if (b.Position.x - cr <= Bounds.MinX + 0.01f)
                                wallNormal = new float3(1, 0, 0);
                            else if (b.Position.x + cr >= Bounds.MaxX - 0.01f)
                                wallNormal = new float3(-1, 0, 0);
                            else if (b.Position.y - cr <= Bounds.MinY + 0.01f)
                                wallNormal = new float3(0, 1, 0);
                            else if (b.Position.y + cr >= Bounds.MaxY - 0.01f)
                                wallNormal = new float3(0, -1, 0);

                            if (math.lengthsq(wallNormal) > 0.5f)
                            {
                                float faceDot = math.dot(toTarget, wallNormal);
                                float3 tangent = toTarget - wallNormal * faceDot;
                                float tangentLen = math.length(tangent);
                                if (tangentLen > 0.001f)
                                {
                                    tangent /= tangentLen;
                                    float3 biased = math.normalizesafe(
                                        math.lerp(curDir, tangent, math.saturate(wallBias)), curDir);
                                    b.Velocity = biased * speed;
                                }
                            }
                        }
                        b.Velocity.z = 0f;
                    }
                }
            }
        }

        Balls[i] = b;
    }

    void ApplyWallBounceJitter(ref BallData b, int index)
    {
        if (!EnableWallBounceJitter) return;

        GetJitterAbsRange(
            b.WallBounceCount,
            BaseWallBounceJitterRad,
            EnableAdaptiveWallJitter,
            AdaptiveJitterStartBounce,
            AdaptiveJitterStepRad,
            AdaptiveJitterMaxExtraRad,
            out float jitterAbsMin,
            out float jitterAbsMax);
        if (jitterAbsMax <= 0f) return;

        float2 vel2 = new float2(b.Velocity.x, b.Velocity.y);
        float speed = math.length(vel2);
        if (speed <= 0.0001f) return;

        uint seed = math.hash(new uint4(
            (uint)(index + 1) * 73856093u,
            (uint)(b.WallBounceCount + 3) * 19349663u,
            math.asuint(b.Position.x),
            math.asuint(b.Position.y)
        ));

        float signT = (seed & 0x00FFFFFFu) / 16777215f; // 0~1
        float magT = ((seed >> 8) & 0x00FFFFFFu) / 16777215f;
        float signed = signT < 0.5f ? -1f : 1f;
        float angle = math.lerp(jitterAbsMin, jitterAbsMax, magT) * signed;

        float s = math.sin(angle);
        float c = math.cos(angle);
        float2 dir = vel2 / speed;
        float2 jitteredDir = new float2(
            dir.x * c - dir.y * s,
            dir.x * s + dir.y * c
        );

        b.Velocity.x = jitteredDir.x * speed;
        b.Velocity.y = jitteredDir.y * speed;
    }

    static void GetJitterAbsRange(
        int bounceCount,
        float baseJitterRad,
        bool enableAdaptive,
        int adaptiveStartBounce,
        float adaptiveStepRad,
        float adaptiveMaxExtraRad,
        out float minAbsRad,
        out float maxAbsRad)
    {
        minAbsRad = 0f;
        maxAbsRad = math.max(0f, baseJitterRad);

        if (!enableAdaptive || bounceCount < adaptiveStartBounce)
            return;

        int over = bounceCount - adaptiveStartBounce + 1;
        float prevExtra = math.min(adaptiveMaxExtraRad, math.max(0, over - 1) * adaptiveStepRad);
        float curExtra = math.min(adaptiveMaxExtraRad, over * adaptiveStepRad);

        minAbsRad = math.max(0f, baseJitterRad + prevExtra);
        maxAbsRad = math.max(minAbsRad, baseJitterRad + curExtra);
    }

}

// ================================================================
//  BallBlockCollisionJob
//
//  공 vs 블럭 충돌 감지. MoveJob 완료 후 체인으로 실행.
//  Spatial Hash로 좁힌 후보만 정밀 검사.
//
//  스윕(Sweep) 방식: PrevPosition → Position 경로 전체를 검사해
//  고속 이동 시 블럭을 건너뛰는 터널링을 방지.
//  최초 충돌(HitT가 가장 작은 블럭)만 결과로 적재.
//
//  IJobParallelFor: 공 단위 병렬화.
//  블럭 배열은 ReadOnly → 쓰기 경합 없음.
//  결과는 NativeQueue(병렬 쓰기 가능)에 적재.
// ================================================================
[BurstCompile]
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

        if (b.IsFailSafeNavigating && b.IsFailSafeFinalApproach)
        {
            int targetBlockIndex = b.FailSafeTargetBlockIndex;
            if (targetBlockIndex < 0 || targetBlockIndex >= Blocks.Length) return;

            BlockData target = Blocks[targetBlockIndex];
            if (!target.IsAlive || target.IsCoveredByStone) return;

            if (!SweepSphereAABB(from, to, collisionRadius, target.Min, target.Max, out float failSafeT, out float3 failSafeHitPoint))
                return;

            Results.Enqueue(new CollisionResult
            {
                BallIndex = ballIdx,
                BlockIndex = targetBlockIndex,
                IsSameColor = b.ColorIndex == target.ColorIndex,
                HitPoint = failSafeHitPoint,
                HitT = failSafeT,
            });
            return;
        }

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

    // ── Sphere vs AABB 스윕 ───────────────────────────────────────
    // 구 중심이 from → to 로 직선 이동할 때 Minkowski 확장 AABB와의
    // 첫 교차 시점 t 를 반환. 교차 없으면 false.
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
}

// ================================================================
//  BallReflectJob
//
//  반사 벡터 계산 + 침투 해소 + 타겟 방향 바이어싱.
//  공당 최대 1회만 호출됨 (메인 스레드에서 중복 제거 후 전달).
//  IJobParallelFor: 각 항목이 서로 다른 BallIndex에 접근하므로 병렬 안전.
// ================================================================
[BurstCompile]
public struct BallReflectJob : IJobParallelFor
{
    [NativeDisableParallelForRestriction]
    public  NativeArray<BallData>            Balls;
    [ReadOnly] public NativeArray<BlockData> Blocks;
    [ReadOnly] public NativeArray<CollisionResult> ReflectList;
    [ReadOnly] public NativeArray<float> PerBallBias; // 공별 바이어스 강도 (컵 남은 비율 기반)

    // ── LOS(Line-of-Sight) 체크용 ─────────────────────────────
    [ReadOnly] public NativeParallelMultiHashMap<int, int> SpatialHash;
    [ReadOnly] public int SpatialCellSize;
    [ReadOnly] public int SpatialGridWidth;

    [ReadOnly] public bool EnableReflectBounceJitter;
    [ReadOnly] public float BaseReflectBounceJitterRad;
    [ReadOnly] public bool EnableAdaptiveReflectJitter;
    [ReadOnly] public int AdaptiveReflectJitterStartBounce;
    [ReadOnly] public float AdaptiveReflectJitterStepRad;
    [ReadOnly] public float AdaptiveReflectJitterMaxExtraRad;

    public void Execute(int i)
    {
        CollisionResult r = ReflectList[i];
        BallData        b = Balls[r.BallIndex];
        float collisionRadius = b.CollisionRadius > 0f ? b.CollisionRadius : b.Radius;

        BlockData blk = Blocks[r.BlockIndex];

        // ── 위치를 충돌 시점으로 복원 ──────────────────────────
        float3 travel    = b.Position - b.PrevPosition;
        float  safeT     = math.max(0f, r.HitT - 0.001f);
        b.Position       = b.PrevPosition + travel * safeT;

        // ── 법선 계산 ──────────────────────────────────────────
        float3 closest = math.clamp(b.Position, blk.Min, blk.Max);
        float3 diff    = b.Position - closest;
        float  distSq  = math.lengthsq(diff);

        float3 normal;
        if (distSq > 0.0001f)
        {
            normal = math.normalize(diff);
        }
        else
        {
            // 공 중심이 블럭 내부(극히 드문 케이스): 최소 침투 축으로 탈출
            float3 center   = (blk.Min + blk.Max) * 0.5f;
            float3 halfSize = (blk.Max - blk.Min) * 0.5f;
            float3 offset   = b.Position - center;
            float  overlapX = halfSize.x - math.abs(offset.x);
            float  overlapY = halfSize.y - math.abs(offset.y);

            if (overlapX < overlapY)
            {
                normal       = new float3(math.sign(offset.x), 0, 0);
                b.Position.x = (offset.x >= 0f ? blk.Max.x : blk.Min.x) + normal.x * (collisionRadius + 0.001f);
            }
            else
            {
                normal       = new float3(0, math.sign(offset.y), 0);
                b.Position.y = (offset.y >= 0f ? blk.Max.y : blk.Min.y) + normal.y * (collisionRadius + 0.001f);
            }

            if (math.lengthsq(normal) < 0.5f)
                normal = new float3(0, 1, 0);
        }

        // ── 반사 ───────────────────────────────────────────────
        float vDotN = math.dot(b.Velocity, normal);
        if (vDotN < 0f)
            b.Velocity -= 2f * vDotN * normal;
        b.WallBounceCount++;
        ApplyReflectBounceJitter(ref b, r.BallIndex, r.BlockIndex);

        // ── 반사 바이어싱: LOS 클리어 시 직행, 막힘 시 접선 유도 ──
        float bias = PerBallBias[r.BallIndex];
        if (bias > 0f && b.TargetBlockIndex >= 0
            && b.TargetBlockIndex < Blocks.Length)
        {
            BlockData target = Blocks[b.TargetBlockIndex];
            if (target.IsAlive)
            {
                float speed = math.length(b.Velocity);
                if (speed > 0.0001f)
                {
                    float3 targetCenter = (target.Min + target.Max) * 0.5f;
                    float3 toTarget3 = targetCenter - b.Position;
                    toTarget3.z = 0f;
                    float3 toTarget = math.normalizesafe(toTarget3);
                    float3 curDir = b.Velocity / speed;

                    if (BallPhysicsUtil.IsPathClear(b.Position, targetCenter,
                            b.TargetBlockIndex, SpatialHash, Blocks,
                            SpatialCellSize, SpatialGridWidth))
                    {
                        // 경로 열림: 타겟으로 직행
                        b.Velocity = toTarget * speed;
                    }
                    else
                    {
                        // 경로 막힘: 충돌 법선 기준 접선 유도로 우회
                        float faceDot = math.dot(toTarget, normal);
                        float3 tangent = toTarget - normal * faceDot;
                        float tangentLen = math.length(tangent);
                        if (tangentLen > 0.001f)
                        {
                            tangent /= tangentLen;
                            float3 biased = math.normalizesafe(
                                math.lerp(curDir, tangent, math.saturate(bias)), curDir);
                            b.Velocity = biased * speed;
                        }
                    }
                    b.Velocity.z = 0f;
                }
            }
        }

        // ── 반사 후 남은 이동량 적용 ───────────────────────────
        float travelDist = math.length(travel);
        float remainDist = math.min(travelDist * (1f - safeT), collisionRadius);
        float speed2     = math.length(b.Velocity);
        if (remainDist > 0f && speed2 > 0.0001f)
            b.Position += (b.Velocity / speed2) * remainDist;

        Balls[r.BallIndex] = b;
    }

    void ApplyReflectBounceJitter(ref BallData b, int ballIndex, int blockIndex)
    {
        if (!EnableReflectBounceJitter) return;

        GetReflectJitterAbsRange(
            b.WallBounceCount,
            BaseReflectBounceJitterRad,
            EnableAdaptiveReflectJitter,
            AdaptiveReflectJitterStartBounce,
            AdaptiveReflectJitterStepRad,
            AdaptiveReflectJitterMaxExtraRad,
            out float jitterAbsMin,
            out float jitterAbsMax);
        if (jitterAbsMax <= 0f) return;

        float2 vel2 = new float2(b.Velocity.x, b.Velocity.y);
        float speed = math.length(vel2);
        if (speed <= 0.0001f) return;

        uint seed = math.hash(new uint4(
            (uint)(ballIndex + 11) * 73856093u,
            (uint)(b.WallBounceCount + 17) * 19349663u,
            (uint)(blockIndex + 23) * 83492791u,
            math.asuint(b.Position.x + b.Position.y)
        ));

        float signT = (seed & 0x00FFFFFFu) / 16777215f;
        float magT = ((seed >> 7) & 0x00FFFFFFu) / 16777215f;
        float signed = signT < 0.5f ? -1f : 1f;
        float angle = math.lerp(jitterAbsMin, jitterAbsMax, magT) * signed;

        float s = math.sin(angle);
        float c = math.cos(angle);
        float2 dir = vel2 / speed;
        float2 jitteredDir = new float2(
            dir.x * c - dir.y * s,
            dir.x * s + dir.y * c
        );

        b.Velocity.x = jitteredDir.x * speed;
        b.Velocity.y = jitteredDir.y * speed;
    }

    static void GetReflectJitterAbsRange(
        int bounceCount,
        float baseJitterRad,
        bool enableAdaptive,
        int adaptiveStartBounce,
        float adaptiveStepRad,
        float adaptiveMaxExtraRad,
        out float minAbsRad,
        out float maxAbsRad)
    {
        minAbsRad = 0f;
        maxAbsRad = math.max(0f, baseJitterRad);

        if (!enableAdaptive || bounceCount < adaptiveStartBounce)
            return;

        int over = bounceCount - adaptiveStartBounce + 1;
        float prevExtra = math.min(adaptiveMaxExtraRad, math.max(0, over - 1) * adaptiveStepRad);
        float curExtra = math.min(adaptiveMaxExtraRad, over * adaptiveStepRad);

        minAbsRad = math.max(0f, baseJitterRad + prevExtra);
        maxAbsRad = math.max(minAbsRad, baseJitterRad + curExtra);
    }
}
