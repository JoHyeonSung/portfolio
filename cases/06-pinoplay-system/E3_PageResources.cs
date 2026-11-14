// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/RW/Scripts/Runtime/UI/PageResources.cs
// 읽는 순서: 페이지 프리팹 캐시 → Addressables 비동기 로딩
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 56-68행
        public async UniTask<BasePage> LoadPageAsync(string path)
        {
            if (!cachedPageModels.TryGetValue(path, out var loadedPage))
            {
                //if (!RwTask.IsMainThread) await RwTask.YieldMainThread();

                string loadPath = (path[0] == '/' ? path.Substring(1) : path);
                var result = await Addressables.LoadAssetAsync<GameObject>(loadPath).GetOrThrow();

                cachedPageModels[path] = loadedPage = result.GetComponent<BasePage>();
            }
            return loadedPage;
        }
