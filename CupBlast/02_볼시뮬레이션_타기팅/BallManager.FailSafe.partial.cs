using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public partial class BallManager
{
    private sealed class FailSafeRouteState
    {
        public int CupIndex;
        public int TargetBlockIndex;
        public int CurrentWaypointIndex;
        public float Speed;
        public readonly List<float3> Waypoints = new List<float3>(16);
    }

    private static readonly Vector2Int[] FailSafeDirections =
    {
        new Vector2Int(1, 0),
        new Vector2Int(-1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(0, -1),
    };

    private readonly Dictionary<int, int> _singleCupBallCounts = new Dictionary<int, int>();
    private readonly Dictionary<int, int> _singleCupRepresentativeBallIndex = new Dictionary<int, int>();
    private readonly Dictionary<int, float> _singleCupTimers = new Dictionary<int, float>();
    private readonly Dictionary<int, int> _singleCupPrevBreakableCounts = new Dictionary<int, int>();
    private readonly List<int> _singleCupRemoveKeys = new List<int>();
    private List<int>[] _failSafeBreakableBlockIndicesByColor;
    private bool _failSafeBreakableCacheDirty = true;

    private readonly Dictionary<int, FailSafeRouteState> _failSafeRoutesByBallIndex = new Dictionary<int, FailSafeRouteState>();
    private readonly Dictionary<int, int> _failSafeActiveBallByCup = new Dictionary<int, int>();
    private readonly List<int> _failSafeActiveBallKeys = new List<int>(8);
    private readonly List<Vector2Int> _failSafeApproachCells = new List<Vector2Int>(4);
    private readonly List<int> _failSafePathScratch = new List<int>(64);
    private readonly List<int> _failSafeBestPathScratch = new List<int>(64);
    private readonly List<int> _failSafeOpenSet = new List<int>(128);
    private readonly Dictionary<int, int> _failSafeOpenSetPositions = new Dictionary<int, int>(128);
    private readonly Dictionary<int, int> _failSafeOpenSetInsertOrders = new Dictionary<int, int>(128);
    private readonly Dictionary<int, int> _failSafeCameFrom = new Dictionary<int, int>();
    private readonly Dictionary<int, int> _failSafeGScore = new Dictionary<int, int>();
    private readonly HashSet<int> _failSafeClosedSet = new HashSet<int>();
    private readonly Queue<int> _failSafeGridQueue = new Queue<int>();
    private readonly HashSet<int> _failSafeVisitedCells = new HashSet<int>();
    private int _failSafeNextOpenSetInsertOrder;

    private void ProcessSingleBallFailSafe(float deltaTime)
    {
        if (!_enableSingleBallFailSafe) return;
        if (_singleBallFailSafeSeconds <= 0f) return;
        if (!_blockManager.BlocksNative.IsCreated || _blockManager.BlocksNative.Length == 0) return;

        _singleCupBallCounts.Clear();
        _singleCupRepresentativeBallIndex.Clear();

        for (int i = 0; i < MaxBalls; i++)
        {
            BallData b = _balls[i];
            if (!b.IsAlive) continue;
            if (b.TargetCupIndex < 0) continue;

            int cupIndex = b.TargetCupIndex;
            if (_singleCupBallCounts.TryGetValue(cupIndex, out int count))
            {
                _singleCupBallCounts[cupIndex] = count + 1;
            }
            else
            {
                _singleCupBallCounts[cupIndex] = 1;
                _singleCupRepresentativeBallIndex[cupIndex] = i;
            }
        }

        _singleCupRemoveKeys.Clear();
        foreach (var kv in _singleCupTimers)
        {
            if (!_singleCupBallCounts.ContainsKey(kv.Key))
                _singleCupRemoveKeys.Add(kv.Key);
        }
        for (int i = 0; i < _singleCupRemoveKeys.Count; i++)
        {
            int cupIndex = _singleCupRemoveKeys[i];
            _singleCupTimers.Remove(cupIndex);
            _singleCupPrevBreakableCounts.Remove(cupIndex);
        }

        _singleCupRemoveKeys.Clear();
        foreach (var kv in _singleCupPrevBreakableCounts)
        {
            if (!_singleCupBallCounts.ContainsKey(kv.Key))
                _singleCupRemoveKeys.Add(kv.Key);
        }
        for (int i = 0; i < _singleCupRemoveKeys.Count; i++)
            _singleCupPrevBreakableCounts.Remove(_singleCupRemoveKeys[i]);

        RebuildFailSafeBreakableBlockCacheIfDirty();

        foreach (var kv in _singleCupBallCounts)
        {
            int cupIndex = kv.Key;
            if (_failSafeActiveBallByCup.ContainsKey(cupIndex))
                continue;

            if (!_singleCupRepresentativeBallIndex.TryGetValue(cupIndex, out int ballIndex) || ballIndex < 0)
                continue;
            if (!_balls[ballIndex].IsAlive)
                continue;

            BallData ball = _balls[ballIndex];
            if (!TryFindFailSafeTargetBlock(ball, out int targetBlockIndex, out int breakableCount))
            {
                ResetSingleCupFailSafeProgress(cupIndex);
                continue;
            }

            if (!_singleCupPrevBreakableCounts.TryGetValue(cupIndex, out int prevBreakableCount))
            {
                _singleCupPrevBreakableCounts[cupIndex] = breakableCount;
                _singleCupTimers[cupIndex] = 0f;
                continue;
            }

            float elapsed = _singleCupTimers.TryGetValue(cupIndex, out float prevElapsed) ? prevElapsed : 0f;
            if (breakableCount < prevBreakableCount)
                elapsed = 0f;
            else
                elapsed += deltaTime;

            _singleCupPrevBreakableCounts[cupIndex] = breakableCount;
            _singleCupTimers[cupIndex] = elapsed;

            if (elapsed < _singleBallFailSafeSeconds)
                continue;

            if (!TryStartFailSafeNavigation(ballIndex, cupIndex, targetBlockIndex))
                continue;

            break;
        }
    }

    private void UpdateFailSafeNavigations()
    {
        if (_failSafeRoutesByBallIndex.Count == 0)
            return;

        _failSafeActiveBallKeys.Clear();
        foreach (var kv in _failSafeRoutesByBallIndex)
            _failSafeActiveBallKeys.Add(kv.Key);

        for (int i = 0; i < _failSafeActiveBallKeys.Count; i++)
        {
            int ballIndex = _failSafeActiveBallKeys[i];
            if (!_failSafeRoutesByBallIndex.TryGetValue(ballIndex, out FailSafeRouteState route))
                continue;

            if (!TryApplyFailSafeNavigation(ballIndex, route))
                continue;
        }
    }

    private bool TryApplyFailSafeNavigation(int ballIndex, FailSafeRouteState route)
    {
        if (ballIndex < 0 || ballIndex >= MaxBalls)
        {
            ClearFailSafeNavigation(ballIndex, false);
            return false;
        }

        BallData ball = _balls[ballIndex];
        if (!ball.IsAlive)
        {
            ClearFailSafeNavigation(ballIndex, false);
            return false;
        }

        if (!IsFailSafeTargetStillValid(ball, route))
        {
            ClearFailSafeNavigation(ballIndex, true);
            return false;
        }

        if (route.CurrentWaypointIndex < 0 || route.CurrentWaypointIndex >= route.Waypoints.Count)
        {
            ClearFailSafeNavigation(ballIndex, true);
            return false;
        }

        const float waypointReachEpsilonSq = 0.0004f;
        while (route.CurrentWaypointIndex < route.Waypoints.Count - 1)
        {
            float3 delta = route.Waypoints[route.CurrentWaypointIndex] - ball.Position;
            delta.z = 0f;
            if (math.lengthsq(delta) > waypointReachEpsilonSq)
                break;

            route.CurrentWaypointIndex++;
        }

        ball.IsFailSafeNavigating = true;
        ball.IsFailSafeFinalApproach = route.CurrentWaypointIndex == route.Waypoints.Count - 1;
        ball.FailSafeTargetBlockIndex = route.TargetBlockIndex;
        ball.FailSafeWaypoint = route.Waypoints[route.CurrentWaypointIndex];
        ball.FailSafeMoveSpeed = route.Speed;
        ball.TargetBlockIndex = route.TargetBlockIndex;
        _balls[ballIndex] = ball;
        return true;
    }

    private bool TryStartFailSafeNavigation(int ballIndex, int cupIndex, int targetBlockIndex)
    {
        if (ballIndex < 0 || ballIndex >= MaxBalls)
            return false;
        if (_failSafeRoutesByBallIndex.ContainsKey(ballIndex))
            return true;
        if (_failSafeActiveBallByCup.ContainsKey(cupIndex))
            return false;

        BallData ball = _balls[ballIndex];
        if (!ball.IsAlive || ball.TargetCupIndex < 0)
            return false;

        if (!_blockManager.TryGetNearestGridCell(new Vector3(ball.Position.x, ball.Position.y, ball.Position.z), out int snappedCol, out int snappedRow))
            return false;

        if (!TryFindNearestOpenGridCell(snappedCol, snappedRow, out int startCol, out int startRow))
            return false;

        var route = new FailSafeRouteState
        {
            CupIndex = cupIndex,
            TargetBlockIndex = targetBlockIndex,
            CurrentWaypointIndex = 0,
            Speed = ResolveFailSafeNavigationSpeed(ball),
        };

        if (!TryBuildFailSafeWaypoints(ball, startCol, startRow, targetBlockIndex, route.Waypoints))
            return false;

        _failSafeRoutesByBallIndex[ballIndex] = route;
        _failSafeActiveBallByCup[cupIndex] = ballIndex;
        return TryApplyFailSafeNavigation(ballIndex, route);
    }

    private bool TryBuildFailSafeWaypoints(in BallData ball, int startCol, int startRow, int targetBlockIndex, List<float3> resultWaypoints)
    {
        resultWaypoints.Clear();

        if (!_blockManager.TryGetBlockGridPosition(targetBlockIndex, out int targetCol, out int targetRow))
            return false;

        _failSafeApproachCells.Clear();
        for (int i = 0; i < FailSafeDirections.Length; i++)
        {
            int nextCol = targetCol + FailSafeDirections[i].x;
            int nextRow = targetRow + FailSafeDirections[i].y;
            if (!_blockManager.IsGridCellInside(nextCol, nextRow))
                continue;
            if (_blockManager.GetBlockIndexAtGrid(nextCol, nextRow) >= 0)
                continue;

            _failSafeApproachCells.Add(new Vector2Int(nextCol, nextRow));
        }

        if (_failSafeApproachCells.Count == 0)
            return false;

        _failSafeBestPathScratch.Clear();
        int bestPathLength = int.MaxValue;

        for (int i = 0; i < _failSafeApproachCells.Count; i++)
        {
            Vector2Int approach = _failSafeApproachCells[i];
            if (!TryBuildFailSafePath(startCol, startRow, approach.x, approach.y))
                continue;
            if (_failSafePathScratch.Count >= bestPathLength)
                continue;

            bestPathLength = _failSafePathScratch.Count;
            _failSafeBestPathScratch.Clear();
            _failSafeBestPathScratch.AddRange(_failSafePathScratch);
        }

        if (_failSafeBestPathScratch.Count == 0)
            return false;

        float waypointZ = ball.Position.z;
        for (int i = 0; i < _failSafeBestPathScratch.Count; i++)
        {
            UnflattenFailSafeCell(_failSafeBestPathScratch[i], _blockManager.GridColumnCount, out int col, out int row);
            Vector3 cellCenter = _blockManager.GetCellCenterWorld(col, row);
            resultWaypoints.Add(new float3(cellCenter.x, cellCenter.y, waypointZ));
        }

        BlockData targetBlock = _blockManager.BlocksNative[targetBlockIndex];
        float3 targetCenter = (targetBlock.Min + targetBlock.Max) * 0.5f;
        resultWaypoints.Add(new float3(targetCenter.x, targetCenter.y, waypointZ));
        return true;
    }

    private bool TryBuildFailSafePath(int startCol, int startRow, int goalCol, int goalRow)
    {
        _failSafePathScratch.Clear();

        if (!_blockManager.IsGridCellInside(startCol, startRow) || !_blockManager.IsGridCellInside(goalCol, goalRow))
            return false;
        if (_blockManager.IsFailSafePathCellBlocked(startCol, startRow))
            return false;
        if (_blockManager.IsFailSafePathCellBlocked(goalCol, goalRow))
            return false;

        int width = _blockManager.GridColumnCount;
        int start = FlattenFailSafeCell(startCol, startRow, width);
        int goal = FlattenFailSafeCell(goalCol, goalRow, width);

        _failSafeOpenSet.Clear();
        _failSafeOpenSetPositions.Clear();
        _failSafeOpenSetInsertOrders.Clear();
        _failSafeClosedSet.Clear();
        _failSafeCameFrom.Clear();
        _failSafeGScore.Clear();
        _failSafeNextOpenSetInsertOrder = 0;

        _failSafeCameFrom[start] = -1;
        _failSafeGScore[start] = 0;
        PushFailSafeOpenSet(start);

        while (_failSafeOpenSet.Count > 0)
        {
            int current = PopBestFailSafeOpenSet(goal, width);
            if (current == goal)
            {
                ReconstructFailSafePath(goal);
                return true;
            }

            _failSafeClosedSet.Add(current);

            UnflattenFailSafeCell(current, width, out int currentCol, out int currentRow);
            int currentG = _failSafeGScore[current];

            for (int i = 0; i < FailSafeDirections.Length; i++)
            {
                int nextCol = currentCol + FailSafeDirections[i].x;
                int nextRow = currentRow + FailSafeDirections[i].y;
                if (!_blockManager.IsGridCellInside(nextCol, nextRow))
                    continue;
                if (_blockManager.IsFailSafePathCellBlocked(nextCol, nextRow))
                    continue;

                int next = FlattenFailSafeCell(nextCol, nextRow, width);
                if (_failSafeClosedSet.Contains(next))
                    continue;

                int tentativeG = currentG + 1;
                if (_failSafeGScore.TryGetValue(next, out int bestKnownG) && tentativeG >= bestKnownG)
                    continue;

                _failSafeCameFrom[next] = current;
                _failSafeGScore[next] = tentativeG;
                if (_failSafeOpenSetPositions.ContainsKey(next))
                {
                    UpdateFailSafeOpenSetPriority(next, goal, width);
                }
                else
                {
                    PushFailSafeOpenSet(next, goal, width);
                }
            }
        }

        return false;
    }

    private void PushFailSafeOpenSet(int cell, int goal = -1, int width = 0)
    {
        _failSafeOpenSet.Add(cell);
        int index = _failSafeOpenSet.Count - 1;
        _failSafeOpenSetPositions[cell] = index;
        _failSafeOpenSetInsertOrders[cell] = _failSafeNextOpenSetInsertOrder++;
        HeapifyUpFailSafeOpenSet(index, goal, width);
    }

    private int PopBestFailSafeOpenSet(int goal, int width)
    {
        int bestCell = _failSafeOpenSet[0];
        int lastIndex = _failSafeOpenSet.Count - 1;
        int lastCell = _failSafeOpenSet[lastIndex];

        _failSafeOpenSet.RemoveAt(lastIndex);
        _failSafeOpenSetPositions.Remove(bestCell);
        _failSafeOpenSetInsertOrders.Remove(bestCell);

        if (_failSafeOpenSet.Count > 0)
        {
            _failSafeOpenSet[0] = lastCell;
            _failSafeOpenSetPositions[lastCell] = 0;
            HeapifyDownFailSafeOpenSet(0, goal, width);
        }

        return bestCell;
    }

    private void UpdateFailSafeOpenSetPriority(int cell, int goal, int width)
    {
        if (!_failSafeOpenSetPositions.TryGetValue(cell, out int index))
            return;

        HeapifyUpFailSafeOpenSet(index, goal, width);
    }

    private void HeapifyUpFailSafeOpenSet(int index, int goal, int width)
    {
        while (index > 0)
        {
            int parentIndex = (index - 1) / 2;
            if (CompareFailSafeOpenSetCells(_failSafeOpenSet[index], _failSafeOpenSet[parentIndex], goal, width) >= 0)
                break;

            SwapFailSafeOpenSetEntries(index, parentIndex);
            index = parentIndex;
        }
    }

    private void HeapifyDownFailSafeOpenSet(int index, int goal, int width)
    {
        while (true)
        {
            int leftChild = index * 2 + 1;
            if (leftChild >= _failSafeOpenSet.Count)
                return;

            int rightChild = leftChild + 1;
            int bestChild = leftChild;

            if (rightChild < _failSafeOpenSet.Count &&
                CompareFailSafeOpenSetCells(_failSafeOpenSet[rightChild], _failSafeOpenSet[leftChild], goal, width) < 0)
            {
                bestChild = rightChild;
            }

            if (CompareFailSafeOpenSetCells(_failSafeOpenSet[bestChild], _failSafeOpenSet[index], goal, width) >= 0)
                return;

            SwapFailSafeOpenSetEntries(index, bestChild);
            index = bestChild;
        }
    }

    private int CompareFailSafeOpenSetCells(int lhs, int rhs, int goal, int width)
    {
        int lhsCost = _failSafeGScore[lhs] + EstimateFailSafeHeuristic(lhs, goal, width);
        int rhsCost = _failSafeGScore[rhs] + EstimateFailSafeHeuristic(rhs, goal, width);
        if (lhsCost != rhsCost)
            return lhsCost.CompareTo(rhsCost);

        return _failSafeOpenSetInsertOrders[lhs].CompareTo(_failSafeOpenSetInsertOrders[rhs]);
    }

    private void SwapFailSafeOpenSetEntries(int lhsIndex, int rhsIndex)
    {
        int lhsCell = _failSafeOpenSet[lhsIndex];
        int rhsCell = _failSafeOpenSet[rhsIndex];

        _failSafeOpenSet[lhsIndex] = rhsCell;
        _failSafeOpenSet[rhsIndex] = lhsCell;
        _failSafeOpenSetPositions[lhsCell] = rhsIndex;
        _failSafeOpenSetPositions[rhsCell] = lhsIndex;
    }

    private void ReconstructFailSafePath(int goal)
    {
        _failSafePathScratch.Clear();
        int current = goal;
        while (current >= 0)
        {
            _failSafePathScratch.Add(current);
            current = _failSafeCameFrom.TryGetValue(current, out int parent) ? parent : -1;
        }

        _failSafePathScratch.Reverse();
    }

    private bool TryFindNearestOpenGridCell(int startCol, int startRow, out int resultCol, out int resultRow)
    {
        resultCol = startCol;
        resultRow = startRow;

        if (!_blockManager.IsGridCellInside(startCol, startRow))
            return false;
        if (!_blockManager.IsFailSafePathCellBlocked(startCol, startRow))
            return true;

        int width = _blockManager.GridColumnCount;
        _failSafeGridQueue.Clear();
        _failSafeVisitedCells.Clear();

        int start = FlattenFailSafeCell(startCol, startRow, width);
        _failSafeGridQueue.Enqueue(start);
        _failSafeVisitedCells.Add(start);

        while (_failSafeGridQueue.Count > 0)
        {
            int current = _failSafeGridQueue.Dequeue();
            UnflattenFailSafeCell(current, width, out int currentCol, out int currentRow);

            for (int i = 0; i < FailSafeDirections.Length; i++)
            {
                int nextCol = currentCol + FailSafeDirections[i].x;
                int nextRow = currentRow + FailSafeDirections[i].y;
                if (!_blockManager.IsGridCellInside(nextCol, nextRow))
                    continue;

                int next = FlattenFailSafeCell(nextCol, nextRow, width);
                if (!_failSafeVisitedCells.Add(next))
                    continue;

                if (!_blockManager.IsFailSafePathCellBlocked(nextCol, nextRow))
                {
                    resultCol = nextCol;
                    resultRow = nextRow;
                    return true;
                }

                _failSafeGridQueue.Enqueue(next);
            }
        }

        return false;
    }

    private bool IsFailSafeTargetStillValid(in BallData ball, FailSafeRouteState route)
    {
        return _blockManager.IsBlockAlive(route.TargetBlockIndex) &&
               _blockManager.CanBallDamageBlock(route.TargetBlockIndex, ball.ColorIndex) &&
               _blockManager.IsBlockReachable(route.TargetBlockIndex);
    }

    private void ClearFailSafeNavigation(int ballIndex, bool resetCupProgress)
    {
        int cupIndex = -1;
        if (_failSafeRoutesByBallIndex.TryGetValue(ballIndex, out FailSafeRouteState route))
        {
            cupIndex = route.CupIndex;
            _failSafeRoutesByBallIndex.Remove(ballIndex);

            if (_failSafeActiveBallByCup.TryGetValue(route.CupIndex, out int activeBallIndex) && activeBallIndex == ballIndex)
                _failSafeActiveBallByCup.Remove(route.CupIndex);
        }
        else if (ballIndex >= 0 && ballIndex < MaxBalls)
        {
            cupIndex = _balls[ballIndex].TargetCupIndex;
        }

        if (ballIndex >= 0 && ballIndex < MaxBalls)
        {
            BallData ball = _balls[ballIndex];
            ClearFailSafeFlags(ref ball);
            _balls[ballIndex] = ball;
        }

        if (resetCupProgress && cupIndex >= 0)
            ResetSingleCupFailSafeProgress(cupIndex);
    }

    private void HandleFailSafeCollisionResolved(int ballIndex, int cupIndex)
    {
        ClearFailSafeNavigation(ballIndex, false);
        if (cupIndex >= 0)
            ResetSingleCupFailSafeProgress(cupIndex);
    }

    private void ResetSingleCupFailSafeProgress(int cupIndex)
    {
        _singleCupTimers.Remove(cupIndex);
        _singleCupPrevBreakableCounts.Remove(cupIndex);
    }

    private float ResolveFailSafeNavigationSpeed(in BallData ball)
    {
        float currentSpeed = math.length(ball.Velocity);
        float railSpeed = _ballSpawner != null ? _ballSpawner.RailSpeed : 0f;
        float burstMaxSpeed = _ballSpawner != null ? _ballSpawner.BurstEndSpeedMax : 0f;
        return Mathf.Max(currentSpeed, railSpeed, burstMaxSpeed);
    }

    private void ClearFailSafeFlags(ref BallData ball)
    {
        if (ball.IsFailSafeNavigating && ball.FailSafeMoveSpeed > 0.0001f)
        {
            float3 velocityDir = math.normalizesafe(ball.Velocity, float3.zero);
            if (math.lengthsq(velocityDir) < 0.000001f)
            {
                float3 fallbackDir = ball.Position - ball.PrevPosition;
                fallbackDir.z = 0f;
                velocityDir = math.normalizesafe(fallbackDir, new float3(1f, 0f, 0f));
            }

            // Fail-safe 종료 직전의 짧은 스냅 이동량이 다음 자유공 속도로 남지 않도록 복구한다.
            ball.Velocity = velocityDir * ball.FailSafeMoveSpeed;
            ball.Velocity.z = 0f;
        }

        ball.IsFailSafeNavigating = false;
        ball.IsFailSafeFinalApproach = false;
        ball.TargetBlockIndex = -1;
        ball.FailSafeTargetBlockIndex = -1;
        ball.FailSafeWaypoint = ball.Position;
        ball.FailSafeMoveSpeed = 0f;
    }

    private bool TryFindFailSafeTargetBlock(in BallData ball, out int blockIndex, out int breakableCount)
    {
        blockIndex = -1;
        int colorIndex = ClampColorIndex(ball.ColorIndex);
        if (_failSafeBreakableBlockIndicesByColor == null ||
            colorIndex < 0 ||
            colorIndex >= _failSafeBreakableBlockIndicesByColor.Length)
        {
            breakableCount = 0;
            return false;
        }

        List<int> candidates = _failSafeBreakableBlockIndicesByColor[colorIndex];
        breakableCount = candidates != null ? candidates.Count : 0;
        if (breakableCount == 0)
            return false;

        var blocks = _blockManager.BlocksNative;
        float bestDistSq = float.MaxValue;

        for (int i = 0; i < candidates.Count; i++)
        {
            int candidateIndex = candidates[i];
            BlockData blk = blocks[candidateIndex];
            if (!blk.IsAlive) continue;

            float3 center = (blk.Min + blk.Max) * 0.5f;
            float distSq = math.lengthsq(center - ball.Position);
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                blockIndex = candidateIndex;
            }
        }

        return blockIndex >= 0;
    }

    private void RebuildFailSafeBreakableBlockCacheIfDirty()
    {
        if (!_failSafeBreakableCacheDirty)
            return;

        EnsureFailSafeColorCaches();
        for (int colorIndex = 0; colorIndex < _failSafeBreakableBlockIndicesByColor.Length; colorIndex++)
            _failSafeBreakableBlockIndicesByColor[colorIndex].Clear();

        var blocks = _blockManager.BlocksNative;
        for (int blockIndex = 0; blockIndex < blocks.Length; blockIndex++)
        {
            BlockData blk = blocks[blockIndex];
            if (!blk.IsAlive || blk.IsCoveredByStone) continue;
            if (!_blockManager.IsBlockReachable(blockIndex)) continue;

            for (int colorIndex = 0; colorIndex < _failSafeBreakableBlockIndicesByColor.Length; colorIndex++)
            {
                if (_blockManager.CanBallDamageBlock(blockIndex, colorIndex))
                    _failSafeBreakableBlockIndicesByColor[colorIndex].Add(blockIndex);
            }
        }

        _failSafeBreakableCacheDirty = false;
    }

    private void EnsureFailSafeColorCaches()
    {
        int colorCount = Mathf.Max(1, ColorCount);
        if (_failSafeBreakableBlockIndicesByColor != null &&
            _failSafeBreakableBlockIndicesByColor.Length == colorCount)
            return;

        _failSafeBreakableBlockIndicesByColor = new List<int>[colorCount];
        for (int i = 0; i < colorCount; i++)
            _failSafeBreakableBlockIndicesByColor[i] = new List<int>(64);
        _failSafeBreakableCacheDirty = true;
    }

    private void MarkFailSafeBreakableCacheDirty()
    {
        _failSafeBreakableCacheDirty = true;
    }

    private static int FlattenFailSafeCell(int col, int row, int width)
    {
        return row * width + col;
    }

    private static void UnflattenFailSafeCell(int flatIndex, int width, out int col, out int row)
    {
        col = flatIndex % width;
        row = flatIndex / width;
    }

    private static int EstimateFailSafeHeuristic(int current, int goal, int width)
    {
        UnflattenFailSafeCell(current, width, out int currentCol, out int currentRow);
        UnflattenFailSafeCell(goal, width, out int goalCol, out int goalRow);
        return Mathf.Abs(goalCol - currentCol) + Mathf.Abs(goalRow - currentRow);
    }
}
