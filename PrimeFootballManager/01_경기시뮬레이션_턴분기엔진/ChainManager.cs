using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Linq;

public interface IChainDataProvider
{
    ChainData GetChainData(int chainId);
    List<ChainData> GetAllChainData();
    List<ChainData> GetChainDataByType(CHAINTYPE type);
    List<ChainData> GetChainDataByFormation(int formationId);
    List<ChainData> GetChainDataByTypeAndFormation(CHAINTYPE type, int formationId);
}

public class AddressableChainDataProvider : IChainDataProvider
{
    private readonly Dictionary<int, ChainData> cachedChainData = new Dictionary<int, ChainData>();
    private readonly Dictionary<CHAINTYPE, List<ChainData>> typeCache = new Dictionary<CHAINTYPE, List<ChainData>>();
    private readonly Dictionary<int, List<ChainData>> formationCache = new Dictionary<int, List<ChainData>>();
    private readonly Dictionary<(CHAINTYPE, int), List<ChainData>> typeFormationCache = new Dictionary<(CHAINTYPE, int), List<ChainData>>();

    // 디버그용 프로퍼티들
    public int CachedChainDataCount => cachedChainData.Count;
    public int TypeCacheCount => typeCache.Count;
    public int FormationCacheCount => formationCache.Count;
    public int TypeFormationCacheCount => typeFormationCache.Count;
    public IEnumerable<int> CachedChainDataIds => cachedChainData.Keys;

    public ChainData GetChainData(int chainId)
    {
        if (cachedChainData.TryGetValue(chainId, out ChainData cachedData))
        {
            return cachedData;
        }

        var chainData = ChainData.Get(chainId);
        if (chainData != null)
        {
            cachedChainData[chainId] = chainData;
        }
        return chainData;
    }

    public List<ChainData> GetAllChainData()
    {
        return ChainData.list;
    }

    public List<ChainData> GetChainDataByType(CHAINTYPE type)
    {
        if (typeCache.TryGetValue(type, out var cachedData))
        {
            return cachedData;
        }

        var filteredData = ChainData.Get(type);
        typeCache[type] = filteredData;
        return filteredData;
    }

    public List<ChainData> GetChainDataByFormation(int formationId)
    {
        if (formationCache.TryGetValue(formationId, out var cachedData))
        {
            return cachedData;
        }

        var allData = GetAllChainData();
        var filteredData = allData.Where(x => x.FORMATION_ID == formationId).ToList();
        formationCache[formationId] = filteredData;
        return filteredData;
    }

    public List<ChainData> GetChainDataByTypeAndFormation(CHAINTYPE type, int formationId)
    {
        var key = (type, formationId);
        if (typeFormationCache.TryGetValue(key, out var cachedData))
        {
            return cachedData;
        }

        var typeData = GetChainDataByType(type);
        var filteredData = typeData.Where(x => x.FORMATION_ID == formationId).ToList();
        typeFormationCache[key] = filteredData;
        return filteredData;
    }

    public void ReleaseChainData(int chainId)
    {
        cachedChainData.Remove(chainId);

        // Clear type cache
        foreach (var typeList in typeCache.Values)
        {
            typeList.RemoveAll(x => x.ID == chainId);
        }

        // Clear formation cache
        foreach (var formationList in formationCache.Values)
        {
            formationList.RemoveAll(x => x.ID == chainId);
        }

        // Clear type-formation cache
        foreach (var typeFormationList in typeFormationCache.Values)
        {
            typeFormationList.RemoveAll(x => x.ID == chainId);
        }
    }

    public void ReleaseAllChainData()
    {
        cachedChainData.Clear();
        typeCache.Clear();
        formationCache.Clear();
        typeFormationCache.Clear();
    }
}

public class ChainManager
{
    private readonly IChainDataProvider chainDataProvider;
    private readonly TurnAddressableService turnService;
    private readonly Dictionary<int, Turn> cachedTurns = new Dictionary<int, Turn>();

    public ChainManager(IChainDataProvider chainDataProvider, TurnAddressableService turnService)
    {
        this.chainDataProvider = chainDataProvider;
        this.turnService = turnService;
    }

    // 디버그용 프로퍼티들
    public int CachedTurnsCount => cachedTurns.Count;
    public IEnumerable<int> CachedTurnIds => cachedTurns.Keys;
    public IChainDataProvider ChainDataProvider => chainDataProvider;
    public TurnAddressableService TurnService => turnService;

    public async Task<Turn> GetTurnAsync(int chainId)
    {
        // Check cache first
        if (cachedTurns.TryGetValue(chainId, out Turn cachedTurn))
        {
            return cachedTurn;
        }

        // Get chain data
        var chainData = chainDataProvider.GetChainData(chainId);
        if (chainData == null)
        {
            Debug.LogError($"ChainData not found for ID: {chainId}");
            return null;
        }

        // Get turn data from ChainProperty
        var turnData = GameInfo.ChainProperty.turnDatas.FirstOrDefault(td => td.turnID == chainId);
        if (turnData == null)
        {
            Debug.LogError($"TurnData not found for ID: {chainId}");
            return null;
        }

#if UNITY_EDITOR
        // Debug: 문제가 있는 Turn인지 확인
        if (chainId >= 129 && chainId <= 144) // 4312 포메이션 (FORMATION_ID 9)의 Turn들
        {
            Debug.Log($"=== Debugging 4312 Formation Turn {chainId} ===");
            TurnAddressableManager.Instance.DebugTurnAssetReferences(turnData);
        }
#endif

        // Create turn using the service
        var turn = await turnService.CreateTurnFromCategoryAsync(turnData, chainData);

        if (turn != null)
        {
            // Cache the turn
            cachedTurns[chainId] = turn;
#if UNITY_EDITOR
            Debug.Log($"Turn {chainId} loaded and cached successfully");
#endif
        }

        return turn;
    }

    public void ReleaseTurn(int chainId)
    {
        if (cachedTurns.TryGetValue(chainId, out Turn turn))
        {
            // With category-based loading, we don't need to release individual branches
            // as they are managed at the category level
            cachedTurns.Remove(chainId);
        }
    }

    public void ReleaseAllTurns()
    {
        cachedTurns.Clear();
        // Release all categories from the service
        turnService.ReleaseAllCategories();

        // ChainData의 static turns 리스트도 클리어
        ChainData.turns.Clear();

        // ChainDataProvider 캐시도 클리어
        if (chainDataProvider is AddressableChainDataProvider provider)
        {
            provider.ReleaseAllChainData();
        }
    }

    public void ReleaseAllFormationCategory()
    {
        Debug.Log("=== ChainManager: Starting ReleaseAllFormationCategory ===");

        // Formation 카테고리들만 Release
        var formationCategories = new string[]
        {
            BranchCategories.FORMATION_1,
            BranchCategories.FORMATION_2,
            BranchCategories.FORMATION_3,
            BranchCategories.FORMATION_4,
            BranchCategories.FORMATION_5,
            BranchCategories.FORMATION_6,
            BranchCategories.FORMATION_7,
            BranchCategories.FORMATION_8,
            BranchCategories.FORMATION_9,
            BranchCategories.FORMATION_10
        };

        foreach (var category in formationCategories)
        {
            turnService.ReleaseCategory(category);
        }

        // Formation 관련 Turn들만 캐시에서 제거
        var formationTurnIds = cachedTurns.Where(kvp =>
        {
            var turn = kvp.Value;
            return turn.GetChainType() == CHAINTYPE.Formation;
        }).Select(kvp => kvp.Key).ToList();

        foreach (var turnId in formationTurnIds)
        {
            cachedTurns.Remove(turnId);
        }

        // ChainDataProvider의 Formation 관련 캐시도 정리
        if (chainDataProvider is AddressableChainDataProvider provider)
        {
            // Formation 관련 ChainData들을 찾아서 개별적으로 해제
            var allChainData = provider.GetAllChainData();
            var formationChainIds = allChainData
                .Where(chainData => chainData.CHAIN_TYPE == (int)CHAINTYPE.Formation)
                .Select(chainData => chainData.ID)
                .ToList();

            foreach (var chainId in formationChainIds)
            {
                provider.ReleaseChainData(chainId);
            }

            Debug.Log($"=== ChainManager: Released {formationChainIds.Count} formation ChainData from provider cache ===");
        }

        Debug.Log($"=== ChainManager: ReleaseAllFormationCategory completed: Released {formationCategories.Length} formation categories, removed {formationTurnIds.Count} formation turns from cache ===");
    }

    public async Task<List<Turn>> GetTurnsByTypeAsync(CHAINTYPE type)
    {
        var chainDataList = chainDataProvider.GetChainDataByType(type);
        var turns = new List<Turn>();

        foreach (var chainData in chainDataList)
        {
            var turn = await GetTurnAsync(chainData.ID);
            if (turn != null)
            {
                turns.Add(turn);
            }
        }

        return turns;
    }

    public async Task<List<Turn>> GetTurnsByFormationAsync(int formationId)
    {
        var chainDataList = chainDataProvider.GetChainDataByFormation(formationId);
        var turns = new List<Turn>();

        foreach (var chainData in chainDataList)
        {
            var turn = await GetTurnAsync(chainData.ID);
            if (turn != null)
            {
                turns.Add(turn);
            }
        }

        return turns;
    }

    public async Task<List<Turn>> GetTurnsByTypeAndFormationAsync(CHAINTYPE type, int formationId)
    {
        var chainDataList = chainDataProvider.GetChainDataByTypeAndFormation(type, formationId);
        var turns = new List<Turn>();

        foreach (var chainData in chainDataList)
        {
            var turn = await GetTurnAsync(chainData.ID);
            if (turn != null)
            {
                turns.Add(turn);
            }
        }

        return turns;
    }

    // New method for batch loading by categories
    public async Task PreloadCategoriesAsync(string[] categories)
    {
        var tasks = categories.Select(category => turnService.LoadCategoryAsync(category));
        await Task.WhenAll(tasks);
    }

    // New method for loading all categories at once
    public async Task PreloadAllCategoriesAsync()
    {
        await turnService.LoadAllCategoriesAsync();
    }
}

// MonoBehaviour wrapper for Unity integration
public class ChainManagerBehaviour : HMonoBehaviour
{
    private static ChainManagerBehaviour instance;
    private ChainManager chainManager;
    private AddressableChainDataProvider chainDataProvider;
    private TurnAddressableService turnService;

    public static ChainManagerBehaviour Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("ChainManager");
                instance = go.AddComponent<ChainManagerBehaviour>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        chainDataProvider = new AddressableChainDataProvider();
        turnService = new TurnAddressableService();
        chainManager = new ChainManager(chainDataProvider, turnService);

        DontDestroyOnLoad(gameObject);
    }

    public Task<Turn> GetTurnAsync(int chainId)
    {
        return chainManager.GetTurnAsync(chainId);
    }

    public void ReleaseTurn(int chainId)
    {
        chainManager.ReleaseTurn(chainId);
    }

    public void ReleaseAllTurns()
    {
        chainManager.ReleaseAllTurns();
    }

    public Task<List<Turn>> GetTurnsByTypeAsync(CHAINTYPE type)
    {
        return chainManager.GetTurnsByTypeAsync(type);
    }

    public Task<List<Turn>> GetTurnsByFormationAsync(int formationId)
    {
        return chainManager.GetTurnsByFormationAsync(formationId);
    }

    public Task<List<Turn>> GetTurnsByTypeAndFormationAsync(CHAINTYPE type, int formationId)
    {
        return chainManager.GetTurnsByTypeAndFormationAsync(type, formationId);
    }

    // New category-based loading methods
    public bool IsCategoryLoaded(string category)
    {
        return turnService.IsCategoryLoaded(category);
    }

    public Task<List<BranchBehaviour>> LoadCategoryAsync(string category)
    {
        return turnService.LoadCategoryAsync(category);
    }

    public Task<Dictionary<string, List<BranchBehaviour>>> LoadAllCategoriesAsync()
    {
        return turnService.LoadAllCategoriesAsync();
    }

    public Task PreloadCategoriesAsync(string[] categories)
    {
        return chainManager.PreloadCategoriesAsync(categories);
    }

    public Task PreloadAllCategoriesAsync()
    {
        return chainManager.PreloadAllCategoriesAsync();
    }

    public void ReleaseCategory(string category)
    {
        turnService.ReleaseCategory(category);
    }

    public void ReleaseAllFormationCategories()
    {
        chainManager.ReleaseAllFormationCategory();
    }

    /// <summary>
    /// 보호된 카테고리들을 제외하고 사용하지 않는 포메이션 카테고리들만 해제
    /// </summary>
    public async Task ReleaseUnusedFormationCategoriesAsync(HashSet<string> protectedCategories)
    {
#if UNITY_EDITOR
        Debug.Log($"=== ChainManagerBehaviour: Starting selective formation category release ===");
        Debug.Log($"Protected categories: {string.Join(", ", protectedCategories)}");
#endif

        // 모든 포메이션 카테고리 목록
        var allFormationCategories = new string[]
        {
            BranchCategories.FORMATION_1,
            BranchCategories.FORMATION_2,
            BranchCategories.FORMATION_3,
            BranchCategories.FORMATION_4,
            BranchCategories.FORMATION_5,
            BranchCategories.FORMATION_6,
            BranchCategories.FORMATION_7,
            BranchCategories.FORMATION_8,
            BranchCategories.FORMATION_9,
            BranchCategories.FORMATION_10
        };

        // 해제할 카테고리들 식별 (보호 대상이 아닌 것들)
        var categoriesToRelease = allFormationCategories
            .Where(category => !protectedCategories.Contains(category))
            .ToList();

#if UNITY_EDITOR
        Debug.Log($"Categories to release: {string.Join(", ", categoriesToRelease)}");
#endif

        // 식별된 카테고리들을 해제
        foreach (var category in categoriesToRelease)
        {
            if (turnService.IsCategoryLoaded(category))
            {
                turnService.ReleaseCategory(category);
#if UNITY_EDITOR
                Debug.Log($"Released unused formation category: {category}");
#endif
            }
        }

        // Formation 관련 Turn들을 캐시에서 제거 (보호된 것들 제외)
        var protectedChainIds = new HashSet<int>();

        // 보호된 포메이션들의 체인 ID 수집
        foreach (var protectedCategory in protectedCategories)
        {
            if (protectedCategory.StartsWith("Formation_"))
            {
                if (int.TryParse(protectedCategory.Replace("Formation_", ""), out int formationId))
                {
                    var formationChains = chainDataProvider.GetChainDataByFormation(formationId);
                    foreach (var chain in formationChains)
                    {
                        protectedChainIds.Add(chain.ID);
                    }
                }
            }
        }

        // 보호되지 않은 Formation Turn들을 캐시에서 제거
        var turnsToRemove = chainManager.CachedTurnIds
            .Where(turnId =>
            {
                var chainData = chainDataProvider.GetChainData(turnId);
                return chainData != null &&
                       chainData.CHAIN_TYPE == (int)CHAINTYPE.Formation &&
                       !protectedChainIds.Contains(turnId);
            })
            .ToList();

        foreach (var turnId in turnsToRemove)
        {
            chainManager.ReleaseTurn(turnId);
        }

        // ChainDataProvider의 Formation 관련 캐시도 정리 (보호된 것들 제외)
        if (chainDataProvider is AddressableChainDataProvider provider)
        {
            var allChainData = provider.GetAllChainData();
            var chainIdsToRelease = allChainData
                .Where(chainData => chainData.CHAIN_TYPE == (int)CHAINTYPE.Formation &&
                                   !protectedChainIds.Contains(chainData.ID))
                .Select(chainData => chainData.ID)
                .ToList();

            foreach (var chainId in chainIdsToRelease)
            {
                provider.ReleaseChainData(chainId);
            }

#if UNITY_EDITOR
            Debug.Log($"Released {chainIdsToRelease.Count} unused formation ChainData from provider cache");
#endif
        }

        // 프레임 양보
        await Task.Yield();

#if UNITY_EDITOR
        Debug.Log($"=== ChainManagerBehaviour: Selective formation category release completed: Released {categoriesToRelease.Count} categories, removed {turnsToRemove.Count} turns from cache ===");
#endif
    }

    private void OnDestroy()
    {
        ReleaseAllTurns();
    }

    // 디버그용 프로퍼티들
    public ChainManager ChainManager => chainManager;
    public AddressableChainDataProvider ChainDataProvider => chainDataProvider;
    public TurnAddressableService TurnService => turnService;
}