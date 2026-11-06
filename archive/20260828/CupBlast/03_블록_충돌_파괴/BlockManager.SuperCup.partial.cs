using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Unity.Mathematics;
using UnityEngine;

public partial class BlockManager
{
    private const float SuperCupRandomValueMinMultiplier = 0.8f;
    private const float SuperCupRandomValueMaxMultiplier = 1.2f;

    [Header("Super Cup Gather")]
    [Tooltip("청크가 흡입되기 전에 블록들이 먼저 상승/회전/확대되는 준비 연출 시간. 실제 블록별 적용값은 이 기준의 0.8~1.2배로 랜덤 적용된다.")]
    [SerializeField] private float _superCupPrepareDuration = 0.16f;
    [Tooltip("준비 연출 동안 블록 높이 대비 얼마나 위로 들어 올릴지 비율로 지정.")]
    [SerializeField] private float _superCupPrepareLiftRatio = 0.35f;
    [Tooltip("준비 연출이 끝났을 때 블록 스케일이 얼마나 커질지 배율로 지정.")]
    [SerializeField] private float _superCupPrepareScaleMultiplier = 1.12f;
    [Tooltip("준비 연출 동안 블록이 회전할 총 각도(도 단위). 실제 블록별 적용값은 이 기준의 0.8~1.2배로 랜덤 적용된다.")]
    [SerializeField] private float _superCupPrepareRotationDegrees = 90f;
    [Tooltip("준비 연출의 상승/회전/확대 보간 방식.")]
    [SerializeField] private Ease _superCupPrepareEase = Ease.OutQuad;

    /// <summary>
    /// 슈퍼컵 연출 동안 렌더링에만 적용되는 블록별 임시 오프셋/스케일/회전 상태.
    /// </summary>
    private readonly Dictionary<int, SuperCupBlockVisualState> _superCupBlockVisualStates = new();

    /// <summary>
    /// 슈퍼컵 선택 색상에 해당하는 살아있는 블럭들을 지정 좌표로 모으는 연출을 재생한다.
    /// 연출 완료 후 onComplete에서 실제 제거/후처리를 이어서 호출한다.
    /// </summary>
    public bool TryPlaySuperCupGatherForColor(
        int colorIndex,
        Vector3 targetWorldPosition,
        float duration,
        float delayPerBlock,
        float delayPerChunk,
        int maxBlocksPerChunk,
        Ease ease,
        Ease zEase,
        Action onComplete = null,
        bool ignoreTimeScale = true)
    {
        if (!_blocksNative.IsCreated || _blocksNative.Length == 0)
            return false;

        int clampedColorIndex = ClampColorIndex(colorIndex);
        var entries = CollectSuperCupGatherEntries(clampedColorIndex);
        if (entries.Count == 0)
            return false;

        _ballManager?.CompletePendingPhysics();
        _superCupGatherTween?.Kill();
        ClearSuperCupBlockVisualStates();

        if (duration <= 0f)
        {
            ApplySuperCupGatherProgress(entries, targetWorldPosition, 1f, zEase);
            onComplete?.Invoke();
            return true;
        }

        float clampedDelayPerBlock = Mathf.Max(0f, delayPerBlock);
        float clampedDelayPerChunk = Mathf.Max(0f, delayPerChunk);
        float prepareDuration = Mathf.Max(0f, _superCupPrepareDuration);
        float prepareScaleMultiplier = Mathf.Max(1f, _superCupPrepareScaleMultiplier);
        var chunks = BuildSuperCupGatherChunks(entries, Mathf.Max(1, maxBlocksPerChunk));
        if (chunks.Count == 0)
            return false;

        bool completed = false;

        Sequence sequence = DOTween.Sequence()
            .SetEase(ease)
            .SetUpdate(ignoreTimeScale)
            .OnComplete(() =>
            {
                completed = true;
                _superCupGatherTween = null;
                ClearSuperCupBlockVisualStates();
                onComplete?.Invoke();
            })
            .OnKill(() =>
            {
                _superCupGatherTween = null;
                if (!completed)
                    ClearSuperCupBlockVisualStates();
            });

        for (int chunkIndex = 0; chunkIndex < chunks.Count; chunkIndex++)
        {
            SuperCupGatherChunk chunk = chunks[chunkIndex];
            float chunkStartDelay = chunkIndex * clampedDelayPerChunk;

            for (int blockOrder = 0; blockOrder < chunk.Entries.Count; blockOrder++)
            {
                SuperCupGatherBlockEntry entry = chunk.Entries[blockOrder];
                float liftHeight = GetSuperCupPrepareLiftHeight(entry);
                Vector3 liftedStartCenter = entry.StartCenter + (Vector3.up * liftHeight);
                float blockPrepareDuration = GetSuperCupRandomizedValue(entry.BlockIndex, chunkIndex, prepareDuration, 0x1A2B3C4Du);
                float blockPrepareRotation = GetSuperCupRandomizedValue(entry.BlockIndex, chunkIndex, _superCupPrepareRotationDegrees, 0x2B3C4D5Eu);
                float blockMoveDuration = GetSuperCupRandomizedValue(entry.BlockIndex, chunkIndex, duration, 0x3C4D5E6Fu);

                if (blockPrepareDuration > 0f)
                {
                    sequence.Insert(chunkStartDelay,
                        DOVirtual.Float(0f, 1f, blockPrepareDuration, progress =>
                        {
                            UpdateSuperCupPrepareState(entry.BlockIndex, liftHeight, prepareScaleMultiplier, blockPrepareRotation, progress);
                        }).SetEase(_superCupPrepareEase));
                }
                else
                {
                    sequence.InsertCallback(chunkStartDelay, () =>
                    {
                        UpdateSuperCupPrepareState(entry.BlockIndex, liftHeight, prepareScaleMultiplier, blockPrepareRotation, 1f);
                    });
                }

                float gatherStartDelay = chunkStartDelay + GetSuperCupGatherRandomDelay(entry.BlockIndex, chunkIndex, clampedDelayPerBlock);
                sequence.InsertCallback(gatherStartDelay, () =>
                {
                    StartSuperCupGatherVisualState(entry.BlockIndex, prepareScaleMultiplier, blockPrepareRotation);
                });
                sequence.Insert(gatherStartDelay,
                    DOVirtual.Float(0f, 1f, blockMoveDuration, progress =>
                    {
                        ApplySuperCupGatherProgress(entry, targetWorldPosition, liftedStartCenter, progress, zEase);
                    }).SetEase(ease));
            }
        }

        _superCupGatherTween = sequence;
        return true;
    }

    /// <summary>
    /// 선택한 색상에 해당하는 현재 생존 블록들을 슈퍼컵 연출용 엔트리로 수집한다.
    /// </summary>
    private List<SuperCupGatherBlockEntry> CollectSuperCupGatherEntries(int colorIndex)
    {
        var entries = new List<SuperCupGatherBlockEntry>();

        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (!blk.IsAlive) continue;
            if (!ShouldGatherBlockForSuperCupColor(blk, colorIndex)) continue;

            float3 center = (blk.Min + blk.Max) * 0.5f;
            float3 half = (blk.Max - blk.Min) * 0.5f;
            entries.Add(new SuperCupGatherBlockEntry(
                i,
                new Vector3(center.x, center.y, center.z),
                new Vector3(half.x, half.y, half.z),
                blk.GridCol,
                blk.GridRow));
        }

        return entries;
    }

    /// <summary>
    /// 일반 컬러 블록과 컬러 기반 HP 블록 중 슈퍼컵 대상인지 판정한다.
    /// </summary>
    private bool ShouldGatherBlockForSuperCupColor(BlockData blk, int colorIndex)
    {
        if (blk.Type == CellType.Normal)
            return ClampColorIndex(blk.ColorIndex) == colorIndex;

        if (blk.Type != CellType.HpCell || blk.GroupId < 0 || blk.GroupId >= _hpGroups.Length)
            return false;

        HpBlockGroup group = _hpGroups[blk.GroupId];
        if (!group.IsAlive) return false;
        if (group.Kind != HpBlockKind.Color && group.Kind != HpBlockKind.ColorGate)
            return false;

        return ClampColorIndex(group.DamageColorIndex) == colorIndex;
    }

    /// <summary>
    /// 같은 색상으로 수집된 전체 블록을 row/col 순으로 정렬한 뒤 최대 개수 기준으로 청크를 분할한다.
    /// 연결 여부와 무관하게 같은 청크에 묶일 수 있다.
    /// </summary>
    private List<SuperCupGatherChunk> BuildSuperCupGatherChunks(List<SuperCupGatherBlockEntry> entries, int maxBlocksPerChunk)
    {
        var chunks = new List<SuperCupGatherChunk>();
        if (entries == null || entries.Count == 0)
            return chunks;

        int chunkLimit = maxBlocksPerChunk > 0 ? maxBlocksPerChunk : int.MaxValue;
        var orderedEntries = entries
            .OrderBy(entry => entry.GridRow)
            .ToList();

        for (int offset = 0; offset < orderedEntries.Count; offset += chunkLimit)
        {
            int remaining = orderedEntries.Count - offset;
            int count = Mathf.Min(chunkLimit, remaining);
            var chunkEntries = new List<SuperCupGatherBlockEntry>(count);
            for (int i = 0; i < count; i++)
                chunkEntries.Add(orderedEntries[offset + i]);

            chunks.Add(new SuperCupGatherChunk(chunkEntries));
        }

        return chunks;
    }

    /// <summary>
    /// 준비 연출에서 사용할 Y 상승량을 블록 실제 높이 기준으로 계산한다.
    /// </summary>
    private float GetSuperCupPrepareLiftHeight(SuperCupGatherBlockEntry entry)
    {
        float blockHeight = Mathf.Max(0f, entry.HalfExtents.y * 2f);
        return blockHeight * Mathf.Max(0f, _superCupPrepareLiftRatio);
    }

    /// <summary>
    /// 청크 내부 블록들이 동시에 준비된 뒤, 흡입 시작은 살짝 흩어지도록 고정 랜덤 지연을 만든다.
    /// </summary>
    private static float GetSuperCupGatherRandomDelay(int blockIndex, int chunkIndex, float maxDelay)
    {
        if (maxDelay <= 0f)
            return 0f;

        return GetSuperCupStableRandom01(blockIndex, chunkIndex, 0x4D5E6F70u) * maxDelay;
    }

    /// <summary>
    /// 기준값에 대해 블록별로 0.8~1.2배 범위의 고정 랜덤 배율을 적용한다.
    /// </summary>
    private static float GetSuperCupRandomizedValue(int blockIndex, int chunkIndex, float baseValue, uint salt)
    {
        if (baseValue == 0f)
            return 0f;

        float multiplier = Mathf.Lerp(
            SuperCupRandomValueMinMultiplier,
            SuperCupRandomValueMaxMultiplier,
            GetSuperCupStableRandom01(blockIndex, chunkIndex, salt));
        return baseValue * multiplier;
    }

    /// <summary>
    /// 블록 인덱스와 청크 인덱스를 기반으로 재생마다 동일한 0~1 랜덤 값을 만든다.
    /// </summary>
    private static float GetSuperCupStableRandom01(int blockIndex, int chunkIndex, uint salt)
    {
        uint hash = ((uint)(blockIndex + 1) * 747796405u) ^ ((uint)(chunkIndex + 1) * 2891336453u) ^ salt;
        hash = (hash ^ (hash >> 16)) * 2246822519u;
        hash ^= hash >> 13;
        return (hash & 0x00FFFFFFu) / 16777215f;
    }

    /// <summary>
    /// 준비 연출 동안 렌더 오버레이 상태를 갱신한다.
    /// 실제 블록 데이터 위치는 아직 움직이지 않는다.
    /// </summary>
    private void UpdateSuperCupPrepareState(int blockIndex, float liftHeight, float scaleMultiplier, float rotationDegrees, float progress)
    {
        if (!IsBlockAlive(blockIndex))
        {
            _superCupBlockVisualStates.Remove(blockIndex);
            return;
        }

        float clampedProgress = Mathf.Clamp01(progress);
        SuperCupBlockVisualState state = GetOrCreateSuperCupBlockVisualState(blockIndex);
        state.ApplyPositionOffset = true;
        state.PositionYOffset = liftHeight * clampedProgress;
        state.ScaleMultiplier = Mathf.LerpUnclamped(1f, scaleMultiplier, clampedProgress);
        state.RotationDegrees = rotationDegrees * clampedProgress;
        _dirtyMatrices = true;
    }

    /// <summary>
    /// 실제 흡입 이동이 시작되는 시점의 렌더 상태를 고정한다.
    /// </summary>
    private void StartSuperCupGatherVisualState(int blockIndex, float scaleMultiplier, float rotationDegrees)
    {
        if (!IsBlockAlive(blockIndex))
        {
            _superCupBlockVisualStates.Remove(blockIndex);
            return;
        }

        SuperCupBlockVisualState state = GetOrCreateSuperCupBlockVisualState(blockIndex);
        state.ApplyPositionOffset = false;
        state.PositionYOffset = 0f;
        state.ScaleMultiplier = scaleMultiplier;
        state.RotationDegrees = rotationDegrees;
        _dirtyMatrices = true;
    }

    /// <summary>
    /// 블록 인덱스 기준 렌더 상태를 가져오거나 새로 만든다.
    /// </summary>
    private SuperCupBlockVisualState GetOrCreateSuperCupBlockVisualState(int blockIndex)
    {
        if (_superCupBlockVisualStates.TryGetValue(blockIndex, out SuperCupBlockVisualState state))
            return state;

        state = new SuperCupBlockVisualState();
        _superCupBlockVisualStates[blockIndex] = state;
        return state;
    }

    /// <summary>
    /// 슈퍼컵 연출 종료 또는 중단 시 임시 렌더 상태를 비운다.
    /// </summary>
    private void ClearSuperCupBlockVisualStates()
    {
        if (_superCupBlockVisualStates.Count == 0)
            return;

        _superCupBlockVisualStates.Clear();
        _dirtyMatrices = true;
    }

    /// <summary>
    /// 여러 블록 엔트리에 동일한 흡입 진행률을 적용한다.
    /// </summary>
    private void ApplySuperCupGatherProgress(List<SuperCupGatherBlockEntry> entries, Vector3 targetWorldPosition, float progress, Ease zEase)
    {
        float clampedProgress = Mathf.Clamp01(progress);

        for (int i = 0; i < entries.Count; i++)
            ApplySuperCupGatherProgress(entries[i], targetWorldPosition, clampedProgress, zEase);
    }

    /// <summary>
    /// 시작 중심점을 엔트리 원본 위치로 사용하는 기본 오버로드.
    /// </summary>
    private void ApplySuperCupGatherProgress(SuperCupGatherBlockEntry entry, Vector3 targetWorldPosition, float progress, Ease zEase)
    {
        ApplySuperCupGatherProgress(entry, targetWorldPosition, entry.StartCenter, progress, zEase);
    }

    /// <summary>
    /// 블록 충돌용 실제 AABB를 시작 지점에서 타깃까지 보간해 이동시킨다.
    /// </summary>
    private void ApplySuperCupGatherProgress(SuperCupGatherBlockEntry entry, Vector3 targetWorldPosition, Vector3 startCenterWorldPosition, float progress, Ease zEase)
    {
        if (entry.BlockIndex < 0 || entry.BlockIndex >= _blocksNative.Length)
            return;

        BlockData blk = _blocksNative[entry.BlockIndex];
        if (!blk.IsAlive)
            return;

        float clampedProgress = Mathf.Clamp01(progress);
        float3 target = new float3(targetWorldPosition.x, targetWorldPosition.y, targetWorldPosition.z);
        float3 startCenter = new float3(startCenterWorldPosition.x, startCenterWorldPosition.y, startCenterWorldPosition.z);
        float3 half = new float3(entry.HalfExtents.x, entry.HalfExtents.y, entry.HalfExtents.z);
        float zProgress = Mathf.Clamp01(DOVirtual.EasedValue(0f, 1f, clampedProgress, zEase));
        float3 center = new float3(
            Mathf.Lerp(startCenter.x, target.x, clampedProgress),
            Mathf.Lerp(startCenter.y, target.y, clampedProgress),
            Mathf.Lerp(startCenter.z, target.z, zProgress));
        blk.Min = center - half;
        blk.Max = center + half;
        _blocksNative[entry.BlockIndex] = blk;

        _dirtyMatrices = true;
        _spatialHashDirty = true;
    }

    /// <summary>
    /// 슈퍼컵 연출에 필요한 블록의 초기 월드 중심과 그리드 좌표를 담는다.
    /// </summary>
    private readonly struct SuperCupGatherBlockEntry
    {
        /// <summary>Native block 배열 인덱스.</summary>
        public readonly int BlockIndex;
        /// <summary>흡입 시작 전 블록 중심의 월드 좌표.</summary>
        public readonly Vector3 StartCenter;
        /// <summary>AABB 유지용 절반 크기.</summary>
        public readonly Vector3 HalfExtents;
        /// <summary>청크 정렬용 그리드 열 좌표.</summary>
        public readonly int GridCol;
        /// <summary>청크 정렬용 그리드 행 좌표.</summary>
        public readonly int GridRow;

        public SuperCupGatherBlockEntry(int blockIndex, Vector3 startCenter, Vector3 halfExtents, int gridCol, int gridRow)
        {
            BlockIndex = blockIndex;
            StartCenter = startCenter;
            HalfExtents = halfExtents;
            GridCol = gridCol;
            GridRow = gridRow;
        }
    }

    /// <summary>
    /// 같은 색상 전체 수집 결과에서 분리된 한 번의 슈퍼컵 처리 단위.
    /// </summary>
    private readonly struct SuperCupGatherChunk
    {
        /// <summary>이 청크에 포함된 블록들.</summary>
        public readonly List<SuperCupGatherBlockEntry> Entries;
        /// <summary>청크 정렬용 최소 행 값.</summary>
        public readonly int MinRow;
        /// <summary>같은 행일 때 정렬용 최소 열 값.</summary>
        public readonly int MinCol;

        public SuperCupGatherChunk(List<SuperCupGatherBlockEntry> entries)
        {
            Entries = entries;
            MinRow = int.MaxValue;
            MinCol = int.MaxValue;

            for (int i = 0; i < entries.Count; i++)
            {
                SuperCupGatherBlockEntry entry = entries[i];
                if (entry.GridRow < MinRow)
                {
                    MinRow = entry.GridRow;
                    MinCol = entry.GridCol;
                    continue;
                }

                if (entry.GridRow == MinRow && entry.GridCol < MinCol)
                    MinCol = entry.GridCol;
            }

            if (MinRow == int.MaxValue)
                MinRow = 0;
            if (MinCol == int.MaxValue)
                MinCol = 0;
        }
    }

    /// <summary>
    /// GPU instancing 렌더링에만 얹는 슈퍼컵 임시 연출 상태.
    /// </summary>
    private sealed class SuperCupBlockVisualState
    {
        /// <summary>준비 연출 중 적용할 Y 오프셋.</summary>
        public float PositionYOffset;
        /// <summary>렌더링 시 적용할 스케일 배율.</summary>
        public float ScaleMultiplier = 1f;
        /// <summary>렌더링 시 적용할 Z축 회전 각도.</summary>
        public float RotationDegrees;
        /// <summary>준비 연출 단계면 위치 오프셋을 적용하고, 흡입 단계면 실제 블록 위치를 따른다.</summary>
        public bool ApplyPositionOffset = true;
    }
}
