// FM24 로딩 | 실제 원본 발췌 (연속하지 않은 구간은 명시)
// 출처: FM24_Backup/Assets/Scripts/Chain/TurnAddressableManager.cs
// 읽는 순서: 완료 캐시 → 진행 중 Task 공유 → 로드·해제
// 문맥을 설명하는 코드 자료이며 독립 실행 파일이 아닙니다.

// 원본 59-190행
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
// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 388-510행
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
