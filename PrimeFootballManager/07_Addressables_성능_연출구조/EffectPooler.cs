using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class EffectPrefab
{
    public string effectName;    // 이펙트 이름
    public GameObject prefab;    // 해당 이펙트의 프리팹
}

public class EffectPooler : MonoBehaviour
{
    public static EffectPooler Instance;

    // 생성할 이펙트 프리팹들의 리스트
    public List<EffectPrefab> effectPrefabs;

    // 초기 풀 사이즈
    public int initialPoolSize = 10;

    // 이펙트 이름별 오브젝트 풀을 저장하는 딕셔너리
    private Dictionary<string, List<GameObject>> pools;

    // 활성화된 이펙트 오브젝트와 해당 코루틴을 매핑하는 딕셔너리
    private Dictionary<GameObject, Coroutine> activeEffectCoroutines;

    private void Awake()
    {
        Instance = this;

        // 딕셔너리 초기화
        pools = new Dictionary<string, List<GameObject>>();
        activeEffectCoroutines = new Dictionary<GameObject, Coroutine>();

        // 각 이펙트별로 풀 생성 및 초기화
        foreach (EffectPrefab effectPrefab in effectPrefabs)
        {
            List<GameObject> pool = new List<GameObject>();

            for (int i = 0; i < initialPoolSize; i++)
            {
                GameObject obj = Instantiate(effectPrefab.prefab, transform);
                obj.SetActive(false);
                pool.Add(obj);
            }

            pools.Add(effectPrefab.effectName, pool);
        }
    }

    // 효과 재생 메서드: 이펙트 이름, 부모 Transform, 지속 시간을 매개변수로 받음
    public void PlayEffect(string effectName, Transform parent, float duration)
    {
        GameObject obj = GetPooledObject(effectName);

        if (obj != null)
        {
            // 부모 설정 및 위치 초기화
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = Vector3.zero;
            obj.transform.localPosition += new Vector3(0, 0.9f, 0);

            // 오브젝트 활성화
            obj.SetActive(true);

            // 일정 시간이 지난 후 오브젝트를 풀로 반환하는 코루틴 시작
            Coroutine returnCoroutine = StartCoroutine(ReturnToPoolAfter(effectName, obj, duration));
            
            // 활성화된 이펙트 코루틴을 딕셔너리에 저장
            activeEffectCoroutines[obj] = returnCoroutine;
        }
        else
        {
            Debug.LogWarning("해당 이펙트가 존재하지 않습니다: " + effectName);
        }
    }

    // 특정 이펙트 타입의 풀에서 사용 가능한 오브젝트 가져오기
    private GameObject GetPooledObject(string effectName)
    {
        if (pools.ContainsKey(effectName))
        {
            List<GameObject> pool = pools[effectName];

            // 파괴된 오브젝트들을 풀에서 제거
            CleanupDestroyedObjects(pool);

            // 사용 가능한 오브젝트 찾기
            foreach (GameObject obj in pool)
            {
                if (obj != null && !obj.activeInHierarchy)
                {
                    return obj;
                }
            }

            // 사용 가능한 오브젝트가 없으면 새로운 오브젝트 생성
            EffectPrefab effectPrefab = effectPrefabs.Find(e => e.effectName == effectName);
            if (effectPrefab != null)
            {
                GameObject newObj = Instantiate(effectPrefab.prefab, transform);
                newObj.SetActive(false);
                pool.Add(newObj);
                return newObj;
            }
        }

        return null;
    }

    /// <summary>
    /// 풀에서 파괴된 오브젝트들을 제거
    /// </summary>
    /// <param name="pool">정리할 풀</param>
    private void CleanupDestroyedObjects(List<GameObject> pool)
    {
        // 역순으로 순회하면서 파괴된 오브젝트들 제거
        for (int i = pool.Count - 1; i >= 0; i--)
        {
            if (pool[i] == null)
            {
                pool.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// 특정 이펙트 풀을 최소 사이즈로 보충
    /// </summary>
    /// <param name="effectName">이펙트 이름</param>
    /// <param name="minSize">최소 풀 사이즈 (기본값: initialPoolSize)</param>
    public void RefillPool(string effectName, int minSize = -1)
    {
        if (minSize == -1) minSize = initialPoolSize;

        if (pools.ContainsKey(effectName))
        {
            List<GameObject> pool = pools[effectName];
            
            // 파괴된 오브젝트들 정리
            CleanupDestroyedObjects(pool);

            // 최소 사이즈만큼 풀 보충
            EffectPrefab effectPrefab = effectPrefabs.Find(e => e.effectName == effectName);
            if (effectPrefab != null)
            {
                int currentValidCount = pool.Count;
                int needToCreate = minSize - currentValidCount;

                for (int i = 0; i < needToCreate; i++)
                {
                    GameObject newObj = Instantiate(effectPrefab.prefab, transform);
                    newObj.SetActive(false);
                    pool.Add(newObj);
                }

                if (needToCreate > 0)
                {
                    Debug.Log($"이펙트 풀 보충 완료: {effectName}, 생성된 오브젝트 수: {needToCreate}");
                }
            }
        }
    }

    /// <summary>
    /// 모든 이펙트 풀을 정리하고 보충
    /// </summary>
    public void RefillAllPools()
    {
        foreach (EffectPrefab effectPrefab in effectPrefabs)
        {
            RefillPool(effectPrefab.effectName);
        }
    }

    /// <summary>
    /// 활성화된 이펙트 코루틴에서 파괴된 오브젝트들을 제거
    /// </summary>
    public void CleanupActiveEffects()
    {
        List<GameObject> destroyedObjects = new List<GameObject>();
        
        foreach (var kvp in activeEffectCoroutines)
        {
            if (kvp.Key == null)
            {
                destroyedObjects.Add(kvp.Key);
            }
        }

        foreach (GameObject destroyedObj in destroyedObjects)
        {
            if (activeEffectCoroutines.ContainsKey(destroyedObj))
            {
                // 코루틴은 이미 오브젝트와 함께 파괴되었으므로 딕셔너리에서만 제거
                activeEffectCoroutines.Remove(destroyedObj);
            }
        }

        if (destroyedObjects.Count > 0)
        {
            Debug.Log($"파괴된 이펙트 오브젝트 {destroyedObjects.Count}개를 활성화 목록에서 제거했습니다.");
        }
    }

    /// <summary>
    /// 전체 풀 시스템을 정리하고 보충하는 메서드
    /// (씬 전환 후나 대량의 오브젝트 파괴 후에 호출하면 좋음)
    /// </summary>
    public void MaintenancePools()
    {
        CleanupActiveEffects();
        RefillAllPools();
    }

    // 일정 시간이 지난 후 오브젝트를 풀로 반환하는 코루틴
    private IEnumerator ReturnToPoolAfter(string effectName, GameObject obj, float duration)
    {
        yield return new WaitForSecondsRealtime(duration);

        // 부모가 파괴되면서 이펙트 오브젝트도 함께 파괴될 수 있으므로 null 체크
        if (obj != null)
        {
            // 오브젝트 비활성화 및 부모 해제
            obj.SetActive(false);
            obj.transform.SetParent(transform);
        }
        else
        {
            Debug.LogWarning($"이펙트 오브젝트가 파괴되었습니다: {effectName}");
        }

        // 딕셔너리에서 완료된 코루틴 제거
        if (activeEffectCoroutines.ContainsKey(obj))
        {
            activeEffectCoroutines.Remove(obj);
        }
    }

    /// <summary>
    /// 특정 이펙트 오브젝트의 코루틴을 중단하고 풀로 반환
    /// </summary>
    /// <param name="effectObj">중단할 이펙트 오브젝트</param>
    public void StopEffect(GameObject effectObj)
    {
        if (effectObj != null && activeEffectCoroutines.ContainsKey(effectObj))
        {
            // 코루틴 중단
            StopCoroutine(activeEffectCoroutines[effectObj]);
            activeEffectCoroutines.Remove(effectObj);

            // 오브젝트를 풀로 반환
            effectObj.SetActive(false);
            effectObj.transform.SetParent(transform);
        }
    }

    /// <summary>
    /// 특정 부모에 속한 모든 이펙트들을 중단
    /// </summary>
    /// <param name="parent">부모 Transform</param>
    public void StopEffectsOnParent(Transform parent)
    {
        if (parent == null) return;

        // 해당 부모의 자식인 모든 이펙트 오브젝트 찾기
        List<GameObject> effectsToStop = new List<GameObject>();
        
        foreach (var kvp in activeEffectCoroutines)
        {
            GameObject effectObj = kvp.Key;
            if (effectObj != null && effectObj.transform.parent == parent)
            {
                effectsToStop.Add(effectObj);
            }
        }

        // 찾은 이펙트들 중단
        foreach (GameObject effectObj in effectsToStop)
        {
            StopEffect(effectObj);
        }
    }

    /// <summary>
    /// 모든 활성화된 이펙트들을 중단
    /// </summary>
    public void StopAllEffects()
    {
        List<GameObject> allEffects = new List<GameObject>(activeEffectCoroutines.Keys);
        
        foreach (GameObject effectObj in allEffects)
        {
            StopEffect(effectObj);
        }
    }
}
