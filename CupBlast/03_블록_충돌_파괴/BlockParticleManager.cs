using System;
using System.Collections.Generic;
using UnityEngine;

// ================================================================
//  BlockParticleManager
//
//  역할:
//    - 블럭 소멸 위치에 CellType/HpBlockTemplate별 파티클 이펙트 재생
//    - Object Pooling으로 GameObject 오브젝트 재사용
//    - ApplyBlockColor = true인 타입은 하위 ParticleSystemRenderer의
//      Material color 프로퍼티를 블럭 색상으로 런타임 교체
//      (인스턴스 Material 캐싱으로 원본 보호)
//    - MonoSingleton 기반 (씬 내 단일 인스턴스)
//
//  등록 방법 (Inspector):
//    - Normal / Curtain : Type만 지정 (HpTemplate 슬롯은 무시됨)
//    - HpCell           : Type = HpCell + HpTemplate 레퍼런스로 등록
//      Template가 다르면 별도 파티클 풀 사용
// ================================================================
public class BlockParticleManager : MonoSingleton<BlockParticleManager>
{
    // ── 타입별 프리팹 + 풀 설정 ──────────────────────────────────
    [Serializable]
    public class ParticleEntry
    {
        public CellType        Type;
        [Tooltip("HpCell일 때만 유효. Normal/Curtain은 비워두세요.")]
        public HpBlockTemplate HpTemplate;
        [Tooltip("파티클 이펙트 루트 GameObject 프리팹. 하위 ParticleSystem을 자동 참조합니다.")]
        public GameObject      Prefab;
        [Min(1)] public int    InitialCapacity = 0;
        [Tooltip("true면 재생 시 하위 ParticleSystemRenderer Material의 color를 블럭 색상으로 교체")]
        public bool            ApplyBlockColor;
    }

    [Header("Particle Entries (타입별 프리팹 등록)")]
    [SerializeField] private ParticleEntry[] _entries;
    [Header("Runtime Pool Fallbacks")]
    [SerializeField, Min(0)] private int _defaultNormalInitialCapacity = 24;
    [SerializeField, Min(0)] private int _defaultCurtainInitialCapacity = 8;
    [SerializeField, Min(0)] private int _defaultHpInitialCapacity = 4;
    [SerializeField, Min(1)] private int _runtimePoolExpandBatchSize = 4;

    // ── 런타임 풀 ────────────────────────────────────────────────
    private class ParticlePool
    {
        public readonly Stack<PooledParticle> Stack;
        public readonly Transform             Root;
        public readonly GameObject            Prefab;
        public readonly bool                  ApplyBlockColor;

        public ParticlePool(Stack<PooledParticle> stack, Transform root,
                            GameObject prefab, bool applyBlockColor)
        {
            Stack           = stack;
            Root            = root;
            Prefab          = prefab;
            ApplyBlockColor = applyBlockColor;
        }
    }

    // 풀링 단위 — 루트 GameObject + 하위 ParticleSystem 배열 + 인스턴스 Material 캐시
    private class PooledParticle
    {
        public readonly GameObject      Go;
        public readonly ParticleSystem[] Systems;
        // Renderer별 인스턴스 Material (원본 보호용). ApplyBlockColor = false 시 null.
        public readonly Material[]      InstanceMaterials;

        public PooledParticle(GameObject go, ParticleSystem[] systems, Material[] instanceMaterials)
        {
            Go                = go;
            Systems           = systems;
            InstanceMaterials = instanceMaterials;
        }
    }

    private struct ActiveParticleHandle
    {
        public PooledParticle Item;
        public ParticlePool Pool;

        public ActiveParticleHandle(PooledParticle item, ParticlePool pool)
        {
            Item = item;
            Pool = pool;
        }
    }

    // Normal/Curtain은 CellType만으로 룩업, HpCell은 HpBlockTemplate 인스턴스ID로 룩업
    private readonly Dictionary<CellType, ParticlePool> _nonHpPools = new();
    private readonly Dictionary<int, ParticlePool>      _hpPools    = new(); // key: Template.GetInstanceID()
    private readonly List<ActiveParticleHandle> _activeParticles = new(32);

    // ═════════════════════════════════════════════════════════════
    //  Unity 생명주기
    // ═════════════════════════════════════════════════════════════
    protected override void Awake()
    {
        base.Awake();

        if (_entries == null) return;

        foreach (var entry in _entries)
        {
            if (entry.Prefab == null) continue;

            if (entry.Type == CellType.HpCell)
            {
                if (entry.HpTemplate == null)
                {
                    Debug.LogWarning("[BlockParticleManager] HpCell 항목에 HpTemplate이 없습니다. 건너뜁니다.", this);
                    continue;
                }
                int id = entry.HpTemplate.GetInstanceID();
                if (_hpPools.ContainsKey(id)) continue;

                _hpPools[id] = BuildPool(entry, $"[ParticlePool_HpCell_{entry.HpTemplate.TemplateId}]");
            }
            else
            {
                if (_nonHpPools.ContainsKey(entry.Type)) continue;

                _nonHpPools[entry.Type] = BuildPool(entry, $"[ParticlePool_{entry.Type}]");
            }
        }
    }

    void OnDestroy()
    {
        foreach (var pool in _nonHpPools.Values) DestroyPoolMaterials(pool);
        foreach (var pool in _hpPools.Values)    DestroyPoolMaterials(pool);
    }

    private void Update()
    {
        for (int i = _activeParticles.Count - 1; i >= 0; i--)
        {
            ActiveParticleHandle handle = _activeParticles[i];
            if (!IsParticleAlive(handle.Item))
            {
                Return(handle.Item, handle.Pool);
                _activeParticles.RemoveAt(i);
            }
        }
    }

    // ═════════════════════════════════════════════════════════════
    //  Public API
    // ═════════════════════════════════════════════════════════════

    /// <summary>
    /// 지정 월드 위치에서 CellType / HpBlockTemplate에 맞는 파티클 재생.
    /// BlockManager.OnBlockKilled 콜백으로 직접 연결됨.
    /// </summary>
    public void PlayAt(Vector3 worldPosition, CellType cellType, HpBlockTemplate hpTemplate, StageColorEntry colorEntry, Quaternion rotation)
    {
        ParticlePool pool = null;

        if (cellType == CellType.HpCell)
        {
            if (hpTemplate != null)
                _hpPools.TryGetValue(hpTemplate.GetInstanceID(), out pool);
        }
        else
        {
            _nonHpPools.TryGetValue(cellType, out pool);
        }

        if (pool == null) return;

        PooledParticle item = Rent(pool);
        item.Go.transform.SetPositionAndRotation(worldPosition, rotation);

        if (pool.ApplyBlockColor && item.InstanceMaterials != null)
        {
            foreach (var mat in item.InstanceMaterials)
            {
                if (mat == null) continue;
                if (mat.HasProperty("_BaseColor"))       mat.SetColor("_BaseColor",       colorEntry.BlockBaseColor);
                if (mat.HasProperty("_Color"))           mat.SetColor("_Color",           colorEntry.BlockBaseColor);
                if (mat.HasProperty("_ColorDimExtra"))   mat.SetColor("_ColorDimExtra",   colorEntry.BlockShadeColor);
                if (mat.HasProperty("_FlatSpecularColor")) mat.SetColor("_FlatSpecularColor", colorEntry.BlockHdrColor);
            }
        }

        item.Go.SetActive(true);
        foreach (var ps in item.Systems)
            ps.Play();
        _activeParticles.Add(new ActiveParticleHandle(item, pool));
    }

    // ═════════════════════════════════════════════════════════════
    //  Pool 내부
    // ═════════════════════════════════════════════════════════════
    private ParticlePool BuildPool(ParticleEntry entry, string label)
    {
        var root  = new GameObject(label).transform;
        root.SetParent(transform);

        int initialCapacity = GetEffectiveInitialCapacity(entry);
        var stack = new Stack<PooledParticle>(initialCapacity);
        var pool  = new ParticlePool(stack, root, entry.Prefab, entry.ApplyBlockColor);

        for (int i = 0; i < initialCapacity; i++)
            stack.Push(CreateInstance(pool));

        return pool;
    }

    private PooledParticle Rent(ParticlePool pool)
    {
        if (pool.Stack.Count == 0)
            ExpandPool(pool, Mathf.Max(1, _runtimePoolExpandBatchSize));

        return pool.Stack.Pop();
    }

    private int GetEffectiveInitialCapacity(ParticleEntry entry)
    {
        if (entry == null) return 0;

        int fallbackCapacity = entry.Type switch
        {
            CellType.Normal => _defaultNormalInitialCapacity,
            CellType.Curtain => _defaultCurtainInitialCapacity,
            CellType.HpCell => _defaultHpInitialCapacity,
            _ => 0,
        };

        return Mathf.Max(0, Mathf.Max(entry.InitialCapacity, fallbackCapacity));
    }

    private void ExpandPool(ParticlePool pool, int count)
    {
        for (int i = 0; i < count; i++)
            pool.Stack.Push(CreateInstance(pool));
    }

    private void Return(PooledParticle item, ParticlePool pool)
    {
        foreach (var ps in item.Systems)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        item.Go.SetActive(false);
        item.Go.transform.SetParent(pool.Root);
        pool.Stack.Push(item);
    }

    private PooledParticle CreateInstance(ParticlePool pool)
    {
        GameObject go = Instantiate(pool.Prefab, pool.Root);
        go.SetActive(false);

        var systems = go.GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in systems)
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // ApplyBlockColor인 경우 하위 ParticleSystemRenderer의 sharedMaterial을
        // 복제해 인스턴스 Material로 교체 (원본 보호)
        Material[] instanceMaterials = null;
        if (pool.ApplyBlockColor)
        {
            var renderers = go.GetComponentsInChildren<ParticleSystemRenderer>(true);
            instanceMaterials = new Material[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].sharedMaterial == null) continue;
                instanceMaterials[i]      = new Material(renderers[i].sharedMaterial);
                renderers[i].material     = instanceMaterials[i];
            }
        }

        return new PooledParticle(go, systems, instanceMaterials);
    }

    private static bool IsParticleAlive(PooledParticle item)
    {
        foreach (var ps in item.Systems)
        {
            if (ps.IsAlive(true))
                return true;
        }

        return false;
    }

    private void DestroyPoolMaterials(ParticlePool pool)
    {
        foreach (var item in pool.Stack)
        {
            if (item.InstanceMaterials == null) continue;
            foreach (var mat in item.InstanceMaterials)
                if (mat != null) Destroy(mat);
        }
    }
}
