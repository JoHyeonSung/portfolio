using CupBlast;
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public partial class BallSpawner
{
    public void TriggerColorBurst(int colorIndex)
    {
        // 기존 인스펙터 버튼 호환용 엔트리 포인트.
        // cup 컨텍스트가 없어 기본 동작은 비활성 상태로 둔다.
    }

    public void TriggerColorBurst(CupHolder cup, int colorIndex, int ballCount)
    {
        TriggerColorBurst(cup, colorIndex, ballCount, 0, null);
    }

    public void TriggerColorBurst(CupHolder cup, int colorIndex, int ballCount, int railIndex)
    {
        TriggerColorBurst(cup, colorIndex, ballCount, railIndex, null);
    }

    public void TriggerColorBurst(CupHolder cup, int colorIndex, int ballCount, int railIndex, Action onBurstSpawnFinished)
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[BallSpawner] Color Burst는 플레이 모드에서만 동작합니다.");
            return;
        }

        InGameHapticFeedback.PlayObject();

        int cupIndex = ResolveCupQueueIndexForBurst(railIndex, cup);
        ActiveCupCount++;
        NotifyCupQueueStateChanged();

        int clampedColor = Mathf.Clamp(colorIndex, 0, BallManager.Colors.Length - 1);
        int count = Mathf.Max(1, ballCount);
        float burstTotalDuration = Mathf.Max(0f, _burstTotalDuration);

        _cupBallCounts[cupIndex] = count;
        _cupInitialCounts[cupIndex] = count;

        float window = Mathf.Max(0f, _burstSpawnWindow);
        float step = Mathf.Max(0.0001f, _burstSpawnStepInterval);
        int groupCount = window <= 0.0001f ? 1 : Mathf.Max(1, Mathf.FloorToInt(window / step) + 1);
        if (groupCount > count) groupCount = count;
        int perGroup = count / groupCount;
        int remainder = count - perGroup * groupCount;

        int spawned = 0;
        for (int g = 0; g < groupCount; g++)
        {
            int inThisGroup = perGroup + (g < remainder ? 1 : 0);
            float delay = g * step;
            for (int k = 0; k < inThisGroup; k++)
            {
                SpawnRailBall(
                    forcedColorIndex: clampedColor,
                    speedOverride: _railSpeed,
                    useBurstMotion: true,
                    railIndex: railIndex,
                    startDelay: delay,
                    targetCupIndex: cupIndex
                );
                spawned++;
            }
        }

        if (cup != null)
            StartCoroutine(ConsumeBurstVisualBallsByRailSpawn(cup, 17, Mathf.Max(0f, _burstSpawnWindow)));

        StartCoroutine(MoveCupToHolderSlotAfterLastSpawn(cup, cupIndex, count, burstTotalDuration, onBurstSpawnFinished));
    }

    /// <summary>레일 종료 시점에 적용할 랜덤 "필드 진입 속도". 벽/블록 첫 충돌 시 _railSpeed로 정규화된다.</summary>
    public float ResolveBurstExitSpeed()
    {
        float minV = Mathf.Min(_burstEndSpeedMin, _burstEndSpeedMax);
        float maxV = Mathf.Max(_burstEndSpeedMin, _burstEndSpeedMax);
        return UnityEngine.Random.Range(minV, maxV);
    }

    /// <summary>레일 마지막 방향 기준 ±spreadDeg 범위 내 랜덤 회전(XY 평면).</summary>
    public float3 ApplyBurstSpreadDirection(float3 dirIn)
    {
        float spreadRad = Mathf.Max(0f, _burstSpreadDeg) * Mathf.Deg2Rad;
        if (spreadRad <= 0.0001f) return dirIn;
        float angle = UnityEngine.Random.Range(-spreadRad, spreadRad);
        float c = Mathf.Cos(angle);
        float s = Mathf.Sin(angle);
        return new float3(
            dirIn.x * c - dirIn.y * s,
            dirIn.x * s + dirIn.y * c,
            0f);
    }

    private IEnumerator ConsumeBurstVisualBallsByRailSpawn(CupHolder cup, int ballCount, float totalDuration)
    {
        if (cup == null) yield break;

        int consumeCount = Mathf.Max(0, ballCount);
        if (consumeCount <= 0) yield break;

        float step = consumeCount > 0 ? Mathf.Max(0f, totalDuration) / consumeCount : 0f;
        for (int i = 0; i < consumeCount; i++)
        {
            if (step > 0f)
                yield return new WaitForSeconds(step);
            cup.ConsumeBurstVisualBall();
        }
    }

    private IEnumerator MoveCupToHolderSlotAfterLastSpawn(CupHolder cup, int cupIndex, int ballCount, float totalDuration, Action onBurstSpawnFinished)
    {
        _ = ballCount;

        float waitSeconds = Mathf.Max(0f, totalDuration);
        if (waitSeconds > 0f)
            yield return new WaitForSeconds(waitSeconds);

        if (cup != null && CupHolderPositionList != null && cupIndex >= 0 && cupIndex < CupHolderPositionList.Count)
        {
            Transform slot = CupHolderPositionList[cupIndex];
            if (slot != null)
            {
                cup.transform.SetParent(slot, false);
                // Stage 버스트 이동 목표(BurstCupLocalOffset)와 동일 로컬 위치로 안착 (구 HolderPosition 고정값과 불일치 방지)
                cup.transform.SetLocalPositionAndRotation(HolderPosition, HolderRotation);
                cup.CupCountTextActive(true);
            }
        }

        onBurstSpawnFinished?.Invoke();
    }

    /// <summary>
    /// Stage 등에서 넘긴 railIndex(버스트 레인)와 동일 슬롯에 컵을 두기 위해 큐 인덱스를 맞춘다.
    /// railIndex &lt; 0 이거나 슬롯이 이미 차 있으면 기존처럼 첫 null(또는 끝 추가)을 사용한다.
    /// </summary>
    private int ResolveCupQueueIndexForBurst(int railIndex, CupHolder cup)
    {
        if (CupHolderQueue == null)
            CupHolderQueue = new List<CupHolder>();

        if (railIndex >= 0 && CupHolderPositionList != null && railIndex < CupHolderPositionList.Count)
        {
            while (CupHolderQueue.Count <= railIndex)
                CupHolderQueue.Add(null);

            if (CupHolderQueue[railIndex] == null)
            {
                CupHolderQueue[railIndex] = cup;
                return railIndex;
            }

            Debug.LogWarning(
                $"[BallSpawner] railIndex {railIndex} queue slot already occupied; using first free slot.",
                this);
        }

        int cupIndex = CupHolderQueue.IndexOf(null);
        if (cupIndex < 0)
        {
            cupIndex = CupHolderQueue.Count;
            CupHolderQueue.Add(cup);
        }
        else
        {
            CupHolderQueue[cupIndex] = cup;
        }

        return cupIndex;
    }

    public float GetCupRemainingRatio(int cupIndex)
    {
        if (!_cupInitialCounts.TryGetValue(cupIndex, out int initial) || initial <= 0) return 1f;
        if (!_cupBallCounts.TryGetValue(cupIndex, out int remaining)) return 0f;
        return Mathf.Clamp01((float)remaining / initial);
    }

    public void NotifyBallRemoved(int cupIndex)
    {
        if (cupIndex < 0 || !_cupBallCounts.ContainsKey(cupIndex)) return;

        _cupBallCounts[cupIndex]--;
        CupHolder currentCup = cupIndex < CupHolderQueue.Count ? CupHolderQueue[cupIndex] : null;
        currentCup?.DecreaseCupCount();

        if (_cupBallCounts[cupIndex] > 0) return;

        _cupBallCounts.Remove(cupIndex);
        _cupInitialCounts.Remove(cupIndex);
        ActiveCupCount--;
        if (cupIndex < CupHolderQueue.Count)
        {
            CupHolderQueue[cupIndex] = null;
        }
        NotifyCupQueueStateChanged();

        currentCup?.PlayDepletedAnimationAndDestroy();
        GameManager.Instance?.stage?.OccurDangerousEnviroment();
    }

    public bool TryRemoveCupAtQueueIndex(int cupIndex, bool destroyCup, out CupHolder removedCup)
    {
        removedCup = null;

        if (cupIndex < 0 || CupHolderQueue == null || cupIndex >= CupHolderQueue.Count)
            return false;

        removedCup = CupHolderQueue[cupIndex];
        if (removedCup == null)
            return false;

        CupHolderQueue[cupIndex] = null;
        _cupBallCounts.Remove(cupIndex);
        _cupInitialCounts.Remove(cupIndex);
        ActiveCupCount = Mathf.Max(0, ActiveCupCount - 1);
        NotifyCupQueueStateChanged();

        if (destroyCup)
            UnityEngine.Object.Destroy(removedCup.gameObject);

        return true;
    }

    public bool HasPendingRailStartDelayAtSegmentZero(int railIndex)
    {
        if (_ballManager == null) return false;
        return _ballManager.HasPendingRailStartDelayAtSegmentZero(railIndex);
    }
}
