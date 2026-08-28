using System.Collections.Generic;
using CupBlast;
using DG.Tweening;
using Unity.Mathematics;
using UnityEngine;

public partial class BlockManager
{
    private readonly List<int> _blockHitPunchKeysBuffer = new();

    // ── HP 블럭 피격 펀치 스케일 ─────────────────────────────────
    // HandleHpBlockPunchScale 수정
    private void HandleHpBlockPunchScale(int groupId, int currentHp, int maxHp)
    {
        if (_hpTemplateViewsByGroupIndex == null) return;
        if (groupId < 0 || groupId >= _hpTemplateViewsByGroupIndex.Length) return;

        HpTemplateViewRuntime view = _hpTemplateViewsByGroupIndex[groupId];
        if (view?.Root == null) return;

        bool isColor = view.Kind == HpBlockKind.Color;

        view.Root.DOKill();
        view.IsPunchScalePlaying = true;

        Vector3 punchStrength = isColor
            ? _hitHpPunchStrenghth
            : _hitPunchStrength;

        float punchDuration = isColor ? _hitHpPunchDuration : _hitPunchDuration;
        int punchVibrato = isColor ? _hitHpPunchVibrato : _hitPunchVibrato;
        float punchElasticity = isColor ? _hitHpPunchElasticity : _hitPunchElasticity;

        if (isColor)
        {
            Transform hp = view.HpPunchScaleTarget;
            if (hp == null)
            {
                view.IsPunchScalePlaying = false;
                return;
            }

            Vector3 originalScale = view.HpPunchScaleOriginalScale;
            hp.DOKill(false);

            Sequence seq = DOTween.Sequence().SetUpdate(true);
            seq.Append(hp.DOScale(originalScale * 1.1f, punchDuration).SetEase(Ease.Linear))
               .Append(hp.DOScale(originalScale, punchDuration).SetEase(Ease.Linear))
               .OnComplete(() =>
               {
                   hp.localScale = originalScale;
                   view.IsPunchScalePlaying = false;
               })
               .OnKill(() =>
               {
                   hp.localScale = originalScale;
                   view.IsPunchScalePlaying = false;
               });
        }
        else
        {
            view.Root.localScale = view.BaseScale;
            view.Root.DOPunchScale(
                punchStrength,
                punchDuration,
                punchVibrato,
                punchElasticity
            ).OnComplete(() =>
            {
                view.Root.localScale = view.BaseScale;
                view.IsPunchScalePlaying = false;
            });
        }
    }


    private Vector3 GetLocalBoundsCenter(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0) return Vector3.zero;
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return root.InverseTransformPoint(b.center);
    }
    // ── 블럭 비파괴 피격 펀치 스케일 ─────────────────────────────
    private void HandleBlockHitNoDamagePunchScale(int blockIndex)
    {
        if (!IsBlockAlive(blockIndex)) return;

        BlockData blk = _blocksNative[blockIndex];

        if (blk.Type == CellType.HpCell)
        {
            HandleHpBlockPunchScale(blk.GroupId, 0, 0);
            return;
        }

        _blockHitPunchTimers[blockIndex] = _hitPunchDuration;
    }

    private void UpdateBlockHitPunchTimers(float dt)
    {
        if (_blockHitPunchTimers.Count == 0) return;

        _blockHitPunchKeysBuffer.Clear();
        foreach (var pair in _blockHitPunchTimers)
            _blockHitPunchKeysBuffer.Add(pair.Key);

        _blockHitPunchRemoveBuffer.Clear();
        for (int i = 0; i < _blockHitPunchKeysBuffer.Count; i++)
        {
            int key = _blockHitPunchKeysBuffer[i];
            float remaining = _blockHitPunchTimers[key] - dt;
            if (remaining <= 0f)
                _blockHitPunchRemoveBuffer.Add(key);
            else
                _blockHitPunchTimers[key] = remaining;
        }

        for (int i = 0; i < _blockHitPunchRemoveBuffer.Count; i++)
            _blockHitPunchTimers.Remove(_blockHitPunchRemoveBuffer[i]);
    }

    private static Vector3 CalcRendererBoundsInfo(GameObject root, out Vector3 localCenter)
    {
        return CalcRendererBoundsInfo(root, out localCenter, out _, out _);
    }

    private static Vector3 CalcRendererBoundsInfo(GameObject root, out Vector3 localCenter, out Vector3 localMin, out Vector3 localMax)
    {
        localCenter = Vector3.zero;
        localMin = Vector3.zero;
        localMax = Vector3.zero;
        if (root == null) return Vector3.one;
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0) return Vector3.one;

        Bounds b = renderers[0].bounds;
        Bounds localBounds = new Bounds(root.transform.InverseTransformPoint(b.center), Vector3.zero);
        EncapsulateWorldBoundsAsRootLocal(root.transform, b, ref localBounds);

        for (int i = 1; i < renderers.Length; i++)
        {
            b.Encapsulate(renderers[i].bounds);
            EncapsulateWorldBoundsAsRootLocal(root.transform, renderers[i].bounds, ref localBounds);
        }

        localCenter = root.transform.InverseTransformPoint(b.center);
        localMin = localBounds.min;
        localMax = localBounds.max;

        Vector3 s = b.size;
        return new Vector3(
            Mathf.Max(0.0001f, s.x),
            Mathf.Max(0.0001f, s.y),
            Mathf.Max(0.0001f, s.z)
        );
    }

    private static void EncapsulateWorldBoundsAsRootLocal(Transform root, Bounds bounds, ref Bounds localBounds)
    {
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;

        localBounds.Encapsulate(root.InverseTransformPoint(new Vector3(min.x, min.y, min.z)));
        localBounds.Encapsulate(root.InverseTransformPoint(new Vector3(min.x, min.y, max.z)));
        localBounds.Encapsulate(root.InverseTransformPoint(new Vector3(min.x, max.y, min.z)));
        localBounds.Encapsulate(root.InverseTransformPoint(new Vector3(min.x, max.y, max.z)));
        localBounds.Encapsulate(root.InverseTransformPoint(new Vector3(max.x, min.y, min.z)));
        localBounds.Encapsulate(root.InverseTransformPoint(new Vector3(max.x, min.y, max.z)));
        localBounds.Encapsulate(root.InverseTransformPoint(new Vector3(max.x, max.y, min.z)));
        localBounds.Encapsulate(root.InverseTransformPoint(new Vector3(max.x, max.y, max.z)));
    }

    private bool TryGetHpGroupBounds(int groupId, out float3 min, out float3 max)
    {
        min = new float3(float.MaxValue, float.MaxValue, float.MaxValue);
        max = new float3(float.MinValue, float.MinValue, float.MinValue);

        bool found = false;
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (!blk.IsAlive) continue;
            if (blk.Type != CellType.HpCell) continue;
            if (blk.GroupId != groupId) continue;

            min = math.min(min, blk.Min);
            max = math.max(max, blk.Max);
            found = true;
        }

        return found;
    }

    bool TryGetHpGroupBoundsAll(int groupIndex, out float3 min, out float3 max)
    {
        min = new float3(float.MaxValue, float.MaxValue, float.MaxValue);
        max = new float3(float.MinValue, float.MinValue, float.MinValue);

        bool found = false;
        float3 size = new float3(_cellSize.x, _cellSize.y, _cellSize.z);
        for (int i = 0; i < _blocksNative.Length; i++)
        {
            BlockData blk = _blocksNative[i];
            if (blk.Type != CellType.HpCell || blk.GroupId != groupIndex) continue;
            min = math.min(min, CalcMin(blk.GridCol, blk.GridRow, size));
            max = math.max(max, CalcMax(blk.GridCol, blk.GridRow, size));
            found = true;
        }
        return found;
    }
}
