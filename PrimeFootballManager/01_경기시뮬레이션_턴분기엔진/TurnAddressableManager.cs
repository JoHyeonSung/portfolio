using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using System.Diagnostics;
using System.Drawing.Design;

public static class BranchCategories 
{
    public const string FORMATION_1 = "Formation_1";
    public const string FORMATION_2 = "Formation_2"; 
    public const string FORMATION_3 = "Formation_3";
    public const string FORMATION_4 = "Formation_4";
    public const string FORMATION_5 = "Formation_5";
    public const string FORMATION_6 = "Formation_6";
    public const string FORMATION_7 = "Formation_7";
    public const string FORMATION_8 = "Formation_8";
    public const string FORMATION_9 = "Formation_9";
    public const string FORMATION_10 = "Formation_10";
    public const string NORMAL = "Normal";
    public const string FREE_KICK = "FreeKick";
    public const string PENALTY_KICK = "PenaltyKick";
    public const string CORNER_KICK = "CornerKick";
    public const string SKILL = "Skill";
    public const string PRELOAD = "Preload";
    
    public static string[] AllCategories => new[] {
        FORMATION_1, FORMATION_2, FORMATION_3, FORMATION_4, FORMATION_5,
        FORMATION_6, FORMATION_7, FORMATION_8, FORMATION_9, FORMATION_10,
        NORMAL, FREE_KICK, PENALTY_KICK, CORNER_KICK, SKILL, PRELOAD
    };
    
    public static string GetFormationCategory(int formationId)
    {
        return $"Formation_{formationId}";
    }
    
    public static string GetChainTypeCategory(CHAINTYPE chainType)
    {
        return chainType switch
        {
            CHAINTYPE.Normal => NORMAL,
            CHAINTYPE.FreeKick => FREE_KICK,
            CHAINTYPE.PenaltyKick => PENALTY_KICK,
            CHAINTYPE.CornerKick => CORNER_KICK,
            CHAINTYPE.Skill => SKILL,
            _ => throw new System.ArgumentException($"Unknown chain type: {chainType}")
        };
    }
}

// Core logic class that can be tested
public class TurnAddressableService
{
    private readonly Dictionary<string, List<BranchBehaviour>> categoryCache = new Dictionary<string, List<BranchBehaviour>>();
    private readonly Dictionary<string, Task<List<BranchBehaviour>>> loadingTasks = new Dictionary<string, Task<List<BranchBehaviour>>>();
    private readonly Dictionary<string, BranchBehaviour> assetRefToBranch = new Dictionary<string, BranchBehaviour>();
    
    // Track loaded handles for proper release
    private readonly Dictionary<string, List<AsyncOperationHandle<GameObject>>> categoryHandles = new Dictionary<string, List<AsyncOperationHandle<GameObject>>>();
    private readonly Dictionary<string, AsyncOperationHandle<GameObject>> assetRefHandles = new Dictionary<string, AsyncOperationHandle<GameObject>>();
    
    // AssetReference와 카테고리 간의 매핑 추적
    private readonly Dictionary<string, string> assetRefToCategory = new Dictionary<string, string>();

    public bool IsCategoryLoaded(string category)
    {
        return categoryCache.ContainsKey(category);
    }

    public async Task<List<BranchBehaviour>> LoadCategoryAsync(string category)
    {
        // Check if category is already cached
        if (categoryCache.TryGetValue(category, out List<BranchBehaviour> cachedBranches))
        {
#if UNITY_EDITOR
            UnityEngine.Debug.Log($"Category '{category}' already loaded from cache with {cachedBranches.Count} branches");
#endif
            return cachedBranches;
        }

        // Check if category is currently loading
        if (loadingTasks.TryGetValue(category, out Task<List<BranchBehaviour>> loadingTask))
        {
#if UNITY_EDITOR
            UnityEngine.Debug.Log($"Category '{category}' is currently loading, waiting for completion");
#endif
            return await loadingTask;
        }

        // Create and cache the loading task
        var task = LoadCategoryInternalAsync(category);
        loadingTasks[category] = task;

        try
        {
            var result = await task;
            return result;
        }
        finally
        {
            loadingTasks.Remove(category);
        }
    }

    private async Task<List<BranchBehaviour>> LoadCategoryInternalAsync(string category)
    {
#if UNITY_EDITOR
        var stopwatch = Stopwatch.StartNew();
#endif
        
        try
        {
            // Load all GameObjects in the category using label
            var locationHandle = Addressables.LoadResourceLocationsAsync(category);
            var locations = await locationHandle.Task;
            
            if (locations.Count == 0)
            {
#if UNITY_EDITOR
                UnityEngine.Debug.LogWarning($"No assets found for category: {category}");
#endif
                return new List<BranchBehaviour>();
            }

            // 배치 크기로 나누어 로드 (메모리 압박 방지)
            const int batchSize = 10;
            var allGameObjects = new List<GameObject>();
            var allHandles = new List<AsyncOperationHandle<GameObject>>();
            
            for (int i = 0; i < locations.Count; i += batchSize)
            {
                var batch = locations.Skip(i).Take(batchSize);
                var batchTasks = batch.Select(location => 
                    Addressables.LoadAssetAsync<GameObject>(location)).ToArray();
                
                var batchGameObjects = await Task.WhenAll(batchTasks.Select(task => task.Task));
                
                allGameObjects.AddRange(batchGameObjects);
                allHandles.AddRange(batchTasks);
            }
            
            var gameObjects = allGameObjects.ToArray();
            var loadTasks = allHandles;
            
            // Store handles for later release
            var handlesList = loadTasks.ToList();
            categoryHandles[category] = handlesList;
            
            var branches = new List<BranchBehaviour>(gameObjects.Length);
            
            // 더 효율적인 컴포넌트 검색
            for (int i = 0; i < gameObjects.Length; i++)
            {
                var gameObject = gameObjects[i];
                if (gameObject != null)
                {
                    var branchBehaviour = gameObject.GetComponent<BranchBehaviour>();
                    if (branchBehaviour != null)
                    {
                        branches.Add(branchBehaviour);
                        assetRefToBranch[gameObject.name] = branchBehaviour;
                    }
#if UNITY_EDITOR
                    else
                    {
                        UnityEngine.Debug.LogWarning($"GameObject {gameObject.name} in category {category} does not have BranchBehaviour component");
                    }
#endif
                }
            }

            categoryCache[category] = branches;
            
#if UNITY_EDITOR
            stopwatch.Stop();
            UnityEngine.Debug.Log($"Category '{category}' loaded: {branches.Count} branches in {stopwatch.ElapsedMilliseconds}ms");
#endif
            
            return branches;
        }
        catch (System.Exception e)
        {
#if UNITY_EDITOR
            UnityEngine.Debug.LogError($"Failed to load category {category}: {e.Message}");
#else
            UnityEngine.Debug.LogError($"Failed to load category {category}");
#endif
            return new List<BranchBehaviour>();
        }
    }

    public async Task<Dictionary<string, List<BranchBehaviour>>> LoadAllCategoriesAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        
        // Load all categories in parallel
        var loadTasks = BranchCategories.AllCategories
            .ToDictionary(category => category, LoadCategoryAsync);
            
        var results = await Task.WhenAll(loadTasks.Values);
        
        // Combine results into dictionary
        var categoryBranches = BranchCategories.AllCategories
            .Zip(results, (category, branches) => new { category, branches })
            .ToDictionary(x => x.category, x => x.branches);
            
        stopwatch.Stop();
        
#if UNITY_EDITOR
        UnityEngine.Debug.Log($"All categories loaded in {stopwatch.ElapsedMilliseconds}ms");
#endif
        
        return categoryBranches;
    }

    public async Task<Turn> CreateTurnFromCategoryAsync(TurnData turnData, ChainData chainData)
    {
        var stopwatch = Stopwatch.StartNew();
        var turn = new Turn();
        
        if (turnData != null && chainData != null)
        {
            turn.turnID = turnData.turnID;
            turn.ShootingIndex = 0;

            // Determine category based on chain data
            string category = GetCategoryForChain(chainData);
            

            // Map AssetReferences to actual branches
#if UNITY_EDITOR
            UnityEngine.Debug.Log($"[Turn {turnData.turnID}] Mapping {turnData.branchReferences.Length} main branches:");
#endif
            turn.branches = await MapAssetReferencesToBranches(turnData.branchAddresses, category);
            
#if UNITY_EDITOR
            // 로드된 Branch들의 상세 정보 출력
            for (int i = 0; i < turn.branches.Length; i++)
            {
                if (turn.branches[i] != null)
                {
                    UnityEngine.Debug.Log($"[Turn {turnData.turnID}] Branch[{i}]: {turn.branches[i].name} (GameObject: {turn.branches[i].gameObject.name})");
                }
                else
                {
                    UnityEngine.Debug.LogError($"[Turn {turnData.turnID}] Branch[{i}]: NULL!");
                }
            }
#endif
            
            if (turnData.shootingBranchReferences != null && turnData.shootingBranchReferences.Length > 0)
            {
#if UNITY_EDITOR
                UnityEngine.Debug.Log($"[Turn {turnData.turnID}] Mapping {turnData.shootingBranchReferences.Length} shooting branches:");
#endif
                turn.ShootingBranches = await MapAssetReferencesToBranches(turnData.shootingBranchAddresses, category);
            }
            else
            {
                turn.ShootingBranches = new BranchBehaviour[0];
            }

            if (turnData.dribble80BranchReferences != null && turnData.dribble80BranchReferences.Length > 0)
            {
#if UNITY_EDITOR
                UnityEngine.Debug.Log($"[Turn {turnData.turnID}] Mapping {turnData.dribble80BranchReferences.Length} dribble80 branches:");
#endif
                turn.Dribble80Branches = await MapAssetReferencesToBranches(turnData.dribble80BranchAddresses, category);
            }
            else
            {
                turn.Dribble80Branches = new BranchBehaviour[0];
            }

            if (turnData.dribble90BranchReferences != null && turnData.dribble90BranchReferences.Length > 0)
            {
#if UNITY_EDITOR
                UnityEngine.Debug.Log($"[Turn {turnData.turnID}] Mapping {turnData.dribble90BranchReferences.Length} dribble90 branches:");
#endif
                turn.Dribble90Branches = await MapAssetReferencesToBranches(turnData.dribble90BranchAddresses, category);
            }
            else
            {
                turn.Dribble90Branches = new BranchBehaviour[0];
            }
        }

        stopwatch.Stop();
        
#if UNITY_EDITOR
        UnityEngine.Debug.Log($"=== CreateTurnFromCategoryAsync for turn {turnData?.turnID} completed in {stopwatch.ElapsedMilliseconds}ms ===");
#endif
        
        return turn;
    }

    private async Task<BranchBehaviour[]> MapAssetReferencesToBranches(string[] assetReferences, string category)
    {
        var branches = new BranchBehaviour[assetReferences.Length];
        
        for (int i = 0; i < assetReferences.Length; i++)
        {
            var assetRef = assetReferences[i];
            
            // Try to find in cache first
            if (assetRefToBranch.TryGetValue(assetRef, out BranchBehaviour cachedBranch))
            {
                branches[i] = cachedBranch;
#if UNITY_EDITOR
                UnityEngine.Debug.Log($"[MapAssetRef] Index {i}: Using cached branch {cachedBranch.name}");
#endif
                continue;
            }

            // AssetReference로 직접 로드 (GUID 기반이므로 정확함)
            try
            {
                var handle = Addressables.LoadAssetAsync<GameObject>(assetRef);
                var gameObject = await handle.Task;
                
                // Store handle for later release
                assetRefHandles[assetRef] = handle;
                
                // AssetReference와 카테고리 매핑 저장
                assetRefToCategory[assetRef] = category;
                
                if (gameObject != null)
                {
                    var branchBehaviour = gameObject.GetComponent<BranchBehaviour>();
                    if (branchBehaviour != null)
                    {
                        branches[i] = branchBehaviour;
                        assetRefToBranch[assetRef] = branchBehaviour;
                        
#if UNITY_EDITOR
                        // 상세한 디버그 정보 출력 (에디터에서만)
                        var locations = await Addressables.LoadResourceLocationsAsync(assetRef).Task;
                        string assetPath = locations.Count > 0 ? locations[0].InternalId : "Unknown";
                        
                        UnityEngine.Debug.Log($"[MapAssetRef] Index {i}: Loaded {branchBehaviour.name} for category {category}");
                        UnityEngine.Debug.Log($"[MapAssetRef] Index {i}: GUID {assetRef} → Path: {assetPath}");
                        
                        // 경로에 "New" 폴더가 포함되어 있는지 확인
                        if (assetPath.Contains("_New/"))
                        {
                            UnityEngine.Debug.LogWarning($"[MapAssetRef] Index {i}: ⚠️ Loading from NEW folder: {assetPath}");
                        }
                        else
                        {
                            UnityEngine.Debug.Log($"[MapAssetRef] Index {i}: ✅ Loading from original folder: {assetPath}");
                        }
#endif
                    }
                    else
                    {
                        UnityEngine.Debug.LogError($"[MapAssetRef] Index {i}: GameObject {gameObject.name} does not have BranchBehaviour component");
                    }
                }
                else
                {
                    UnityEngine.Debug.LogError($"[MapAssetRef] Index {i}: Failed to load GameObject for GUID {assetRef}");
                }
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"[MapAssetRef] Index {i}: Failed to load AssetReference {assetRef}: {e.Message}");
            }
        }
        
        return branches;
    }

    private string GetCategoryForChain(ChainData chainData)
    {
        if (chainData.CHAIN_TYPE == (int)CHAINTYPE.Formation)
        {
            return BranchCategories.GetFormationCategory(chainData.FORMATION_ID);
        }
        else
        {
            return "Preload";
        }
    }

    public void ReleaseCategory(string category)
    {
#if UNITY_EDITOR
        UnityEngine.Debug.Log($"=== Starting ReleaseCategory: {category} ===");
#endif
        
        if (categoryCache.TryGetValue(category, out var branches))
        {
            // Release all handles for this category
            if (categoryHandles.TryGetValue(category, out var handles))
            {
                foreach (var handle in handles)
                {
                    if (handle.IsValid())
                    {
#if UNITY_EDITOR
                        UnityEngine.Debug.Log($"Releasing category handle for {category}: {handle.Result?.name}");
#endif
                        Addressables.Release(handle);
                    }
                }
                categoryHandles.Remove(category);
            }
            
            categoryCache.Remove(category);
#if UNITY_EDITOR
            UnityEngine.Debug.Log($"Released category cache: {category} with {branches.Count} branches");
#endif
        }
        
        // 해당 카테고리와 관련된 AssetReference 핸들들도 해제
        var assetRefsToRemove = new List<string>();
        
        foreach (var kvp in assetRefHandles.ToList())
        {
            var assetRef = kvp.Key;
            var handle = kvp.Value;
            
            // AssetReference가 해당 카테고리에 속하는지 확인
            if (IsAssetReferenceInCategory(assetRef, category))
            {
                if (handle.IsValid())
                {
#if UNITY_EDITOR
                    UnityEngine.Debug.Log($"Releasing asset reference handle for {category}: {handle.Result?.name} (GUID: {assetRef})");
#endif
                    Addressables.Release(handle);
                }
                assetRefsToRemove.Add(assetRef);
            }
        }
        
        // 캐시에서 제거
        foreach (var assetRef in assetRefsToRemove)
        {
            assetRefHandles.Remove(assetRef);
            assetRefToBranch.Remove(assetRef);
            assetRefToCategory.Remove(assetRef);
        }
        
#if UNITY_EDITOR
        UnityEngine.Debug.Log($"=== ReleaseCategory completed: {category}, removed {assetRefsToRemove.Count} asset references ===");
#endif
    }
    
    /// <summary>
    /// AssetReference가 특정 카테고리에 속하는지 확인
    /// </summary>
    private bool IsAssetReferenceInCategory(string assetRef, string category)
    {
        // 직접 매핑된 카테고리 정보 확인 (가장 정확함)
        if (assetRefToCategory.TryGetValue(assetRef, out var mappedCategory))
        {
            return mappedCategory == category;
        }
        
        // 캐시된 브랜치 정보를 활용하여 확인 (fallback)
        if (assetRefToBranch.TryGetValue(assetRef, out var branch))
        {
            // 브랜치가 해당 카테고리에 속하는지 확인
            if (categoryCache.TryGetValue(category, out var categoryBranches))
            {
                return categoryBranches.Contains(branch);
            }
        }
        
        return false;
    }

    public void ReleaseAllCategories()
    {
#if UNITY_EDITOR
        UnityEngine.Debug.Log($"Starting ReleaseAllCategories - {categoryCache.Count} categories, {assetRefHandles.Count} asset ref handles");
#endif
        
        // Release all category handles
        foreach (var category in categoryCache.Keys.ToList())
        {
            ReleaseCategory(category);
        }
        
        // Release all asset reference handles
        foreach (var kvp in assetRefHandles.ToList())
        {
            if (kvp.Value.IsValid())
            {
#if UNITY_EDITOR
                UnityEngine.Debug.Log($"Releasing asset reference handle: {kvp.Value.Result?.name}");
#endif
                Addressables.Release(kvp.Value);
            }
        }
        
        // Clear all caches
        assetRefToBranch.Clear();
        assetRefHandles.Clear();
        assetRefToCategory.Clear();
        
#if UNITY_EDITOR
        UnityEngine.Debug.Log("ReleaseAllCategories completed");
#endif
        
        // Force garbage collection to help with memory cleanup
        System.GC.Collect();
        
        // Unload unused assets
        UnityEngine.Resources.UnloadUnusedAssets();
    }

#if UNITY_EDITOR
    /// <summary>
    /// GUID와 파일 경로 매핑을 디버그하기 위한 유틸리티 메서드 (에디터 전용)
    /// </summary>
    public void DebugAssetReference(AssetReference assetRef)
    {
        try
        {
            var locations = UnityEngine.AddressableAssets.Addressables.LoadResourceLocationsAsync(assetRef);
            locations.Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    foreach (var location in handle.Result)
                    {
                        UnityEngine.Debug.Log($"[DebugAssetRef] GUID: {assetRef.AssetGUID}");
                        UnityEngine.Debug.Log($"[DebugAssetRef] Primary Key: {location.PrimaryKey}");
                        UnityEngine.Debug.Log($"[DebugAssetRef] Internal ID: {location.InternalId}");
                        UnityEngine.Debug.Log($"[DebugAssetRef] Provider Type: {location.ResourceType}");
                    }
                }
                else
                {
                    UnityEngine.Debug.LogError($"[DebugAssetRef] Failed to load locations for GUID: {assetRef.AssetGUID}");
                }
            };
        }
        catch (System.Exception e)
        {
            UnityEngine.Debug.LogError($"[DebugAssetRef] Error: {e.Message}");
        }
    }

    /// <summary>
    /// 특정 턴의 모든 AssetReference를 디버그 (에디터 전용)
    /// </summary>
    public void DebugTurnAssetReferences(TurnData turnData)
    {
        UnityEngine.Debug.Log($"=== Debugging Turn {turnData.turnID} AssetReferences ===");
        
        for (int i = 0; i < turnData.branchReferences.Length; i++)
        {
            UnityEngine.Debug.Log($"[Turn {turnData.turnID}] Branch[{i}] GUID: {turnData.branchReferences[i].AssetGUID}");
            DebugAssetReference(turnData.branchReferences[i]);
        }
    }
#endif
}

// MonoBehaviour wrapper for Unity integration
public class TurnAddressableManager : MonoBehaviour
{
    private static TurnAddressableManager instance;
    private TurnAddressableService service;

    public static TurnAddressableManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("TurnAddressableManager");
                instance = go.AddComponent<TurnAddressableManager>();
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
        service = new TurnAddressableService();
        DontDestroyOnLoad(gameObject);
    }

    public bool IsCategoryLoaded(string category)
    {
        return service.IsCategoryLoaded(category);
    }

    public Task<List<BranchBehaviour>> LoadCategoryAsync(string category)
    {
        return service.LoadCategoryAsync(category);
    }

    public Task<Dictionary<string, List<BranchBehaviour>>> LoadAllCategoriesAsync()
    {
        return service.LoadAllCategoriesAsync();
    }

    public Task<Turn> CreateTurnFromCategoryAsync(TurnData turnData, ChainData chainData)
    {
        return service.CreateTurnFromCategoryAsync(turnData, chainData);
    }

    public void ReleaseCategory(string category)
    {
        service.ReleaseCategory(category);
    }

    public void ReleaseAllCategories()
    {
        service.ReleaseAllCategories();
    }

#if UNITY_EDITOR
    public void DebugAssetReference(AssetReference assetRef)
    {
        service.DebugAssetReference(assetRef);
    }

    public void DebugTurnAssetReferences(TurnData turnData)
    {
        service.DebugTurnAssetReferences(turnData);
    }
#endif

    private void OnDestroy()
    {
        ReleaseAllCategories();
    }
}

[System.Serializable]
public class TurnData
{
    public int turnID;
    public AssetReference[] branchReferences;
    public AssetReference[] shootingBranchReferences;
    public AssetReference[] dribble80BranchReferences;
    public AssetReference[] dribble90BranchReferences;

    public string[] branchAddresses;
    public string[] shootingBranchAddresses;
    public string[] dribble80BranchAddresses;
    public string[] dribble90BranchAddresses;

        // 기존 AssetReference에서 string 주소로 변환하는 메서드
#if UNITY_EDITOR
    public async void ConvertAssetReferencesToAddresses()
    {
        if (branchReferences != null && branchReferences.Length > 0)
        {
            List<string> addresses = new List<string>();
            for (int i = 0; i < branchReferences.Length; i++)
            {
                addresses.Add(branchReferences[i].editorAsset.name);
            }
            branchAddresses = addresses.ToArray();
        }
        if (shootingBranchReferences != null && shootingBranchReferences.Length > 0)
        {
            List<string> addresses = new List<string>();
            for (int i = 0; i < shootingBranchReferences.Length; i++)
            {
                addresses.Add(shootingBranchReferences[i].editorAsset.name);
            }
            shootingBranchAddresses = addresses.ToArray();
        }
        if (dribble80BranchReferences != null && dribble80BranchReferences.Length > 0)
        {
            List<string> addresses = new List<string>();
            for (int i = 0; i < dribble80BranchReferences.Length; i++)
            {
                addresses.Add(dribble80BranchReferences[i].editorAsset.name);
            }
            dribble80BranchAddresses = addresses.ToArray();
        }
        if (dribble90BranchReferences != null && dribble90BranchReferences.Length > 0)
        {
            List<string> addresses = new List<string>();
            for (int i = 0; i < dribble90BranchReferences.Length; i++)
            {
                addresses.Add(dribble90BranchReferences[i].editorAsset.name);
            }
            dribble90BranchAddresses = addresses.ToArray();
        }
    }
    #endif
} 