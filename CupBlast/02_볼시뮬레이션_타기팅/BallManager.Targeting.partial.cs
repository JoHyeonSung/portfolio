using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

public partial class BallManager
{
    // 타겟 탐색은 색상별 캐시로 분리해 O(공 x 전체블럭) 비용을 낮춘다.
    private void EnsureTargetColorCaches()
    {
        int colorCount = Mathf.Max(1, ColorCount);
        if (_aliveBlockIndicesByColor != null && _aliveBlockIndicesByColor.Length == colorCount)
            return;

        _aliveBlockIndicesByColor = new List<int>[colorCount];
        _aliveBlockCentersByColor = new List<float3>[colorCount];
        for (int i = 0; i < colorCount; i++)
        {
            _aliveBlockIndicesByColor[i] = new List<int>(64);
            _aliveBlockCentersByColor[i] = new List<float3>(64);
        }
    }

    private void EnsureReflectBufferCapacity(int requiredLength)
    {
        requiredLength = Mathf.Max(1, requiredLength);
        if (_reflectNativeBuffer.IsCreated && _reflectNativeBuffer.Length >= requiredLength)
            return;

        if (_reflectNativeBuffer.IsCreated)
            _reflectNativeBuffer.Dispose();

        int newLength = Mathf.Max(requiredLength, Mathf.Max(64, MaxBalls));
        _reflectNativeBuffer = new NativeArray<CollisionResult>(newLength, Allocator.Persistent);
    }

    private void BuildAliveBlockColorCache(NativeArray<BlockData> blocks)
    {
        EnsureTargetColorCaches();
        int colorCount = ColorCount;
        for (int ci = 0; ci < colorCount; ci++)
        {
            _aliveBlockIndicesByColor[ci].Clear();
            _aliveBlockCentersByColor[ci].Clear();
        }

        for (int bi = 0; bi < blocks.Length; bi++)
        {
            BlockData blk = blocks[bi];
            if (!blk.IsAlive || blk.IsCoveredByStone) continue;
            if (!_blockManager.IsBlockReachable(bi)) continue;

            int ci = ClampColorIndex(blk.ColorIndex);
            _aliveBlockIndicesByColor[ci].Add(bi);
            _aliveBlockCentersByColor[ci].Add((blk.Min + blk.Max) * 0.5f);
        }
    }

    private float CalculateBlockScarcity(NativeArray<BlockData> blocks)
    {
        int aliveReachableCount = 0;
        for (int bi = 0; bi < blocks.Length; bi++)
        {
            BlockData blk = blocks[bi];
            if (!blk.IsAlive || blk.IsCoveredByStone) continue;
            if (!_blockManager.IsBlockReachable(bi)) continue;
            aliveReachableCount++;
        }

        if (blocks.Length <= 0) return 0f;
        return 1f - math.saturate((float)aliveReachableCount / blocks.Length);
    }

    private void AssignTargetForBall(int ballIndex, NativeArray<BlockData> blocks, float blockScarcity)
    {
        BallData b = _balls[ballIndex];
        if (!b.IsAlive || b.IsRailBall)
        {
            _perBallBias[ballIndex] = 0f;
            return;
        }

        if (b.TargetCupIndex < 0)
        {
            _perBallBias[ballIndex] = 0f;
            b.TargetBlockIndex = -1;
            _balls[ballIndex] = b;
            return;
        }

        float remainRatio = _ballSpawner.GetCupRemainingRatio(b.TargetCupIndex);
        float cupDepletion = 1f - remainRatio;
        float desiredBias = _reflectBiasStrength * math.max(blockScarcity, cupDepletion);
        bool keepBurstSpread = b.TargetCupIndex >= 0 && b.WallBounceCount < _burstBiasStartBounce;
        _perBallBias[ballIndex] = keepBurstSpread ? 0f : desiredBias;

        if (b.TargetBlockIndex >= 0 && b.TargetBlockIndex < blocks.Length)
        {
            BlockData cur = blocks[b.TargetBlockIndex];
            if (cur.IsAlive && !cur.IsCoveredByStone && cur.ColorIndex == b.ColorIndex
                && _blockManager.IsBlockReachable(b.TargetBlockIndex))
            {
                _balls[ballIndex] = b;
                return;
            }
        }

        int colorIndex = ClampColorIndex(b.ColorIndex);
        List<int> blockIndices = _aliveBlockIndicesByColor[colorIndex];
        List<float3> centers = _aliveBlockCentersByColor[colorIndex];

        float bestDistSq = float.MaxValue;
        int bestIdx = -1;
        for (int k = 0; k < blockIndices.Count; k++)
        {
            float distSq = math.lengthsq(centers[k] - b.Position);
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                bestIdx = blockIndices[k];
            }
        }

        b.TargetBlockIndex = bestIdx;
        _balls[ballIndex] = b;
    }

    // ═════════════════════════════════════════════════════════════
    //  타겟 할당 — 반사 바이어싱용
    //  색상별 블록 캐시를 먼저 만들어 불필요한 색상 비교를 줄인다.
    // ═════════════════════════════════════════════════════════════
    private void AssignTargets()
    {
        if (_reflectBiasStrength <= 0f) return;
        var blocks = _blockManager.BlocksNative;
        if (!blocks.IsCreated || blocks.Length == 0) return;

        BuildAliveBlockColorCache(blocks);
        float blockScarcity = CalculateBlockScarcity(blocks);

        for (int i = 0; i < MaxBalls; i++)
            AssignTargetForBall(i, blocks, blockScarcity);
    }
}
