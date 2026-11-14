// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/RW/Scripts/Runtime/UI/PageRouter.cs
// 읽는 순서: URI 경로 매핑 → 리소스 요청 → 파라미터 전달
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 125-191행
        public async UniTask<BasePage> RouteAsync(PageUri uri)
        {
            SLog.Debug(TAG, $"Route({uri.AbsoluteUri})");
            while (resources == null) await UniTask.Delay(1);

            //await RwTask.FixMainThread();

            if (uri.Host.IsNullOrWhiteSpace() || appHostUri.Contains(uri.Host))
            {
                for (int i = 0, iLen = routeMapper.Count; i < iLen; i++)
                {
                    var mapper = routeMapper[i];
                    if (mapper != null)
                    {
                        uri = mapper(uri);
                    }
                }

                // 페이지 모델 찾기
                BasePage loadedPage;
                if (dictRouteMap.TryGetValue(uri.Path, out var route))
                {
                    SLog.Debug(TAG, $"Load from mapping");
                    loadedPage = await resources.LoadPageAsync(route);
                }
                else
                {
                    SLog.Debug(TAG, $"Load from addressable");
                    loadedPage = await resources.LoadPageAsync(uri.Path);
                }
                if (loadedPage == null)
                {
                    throw new KeyNotFoundException($"Not found page in PageResources. (uri={uri})");
                }

                // 페이지 삽입
                var pageObject = Instantiate(loadedPage.gameObject, tempSpace);
                pageObject.SetActive(false);
                var newPage = pageObject.GetComponent<BasePage>();
                if (newPage == null)
                {
                    throw new InvalidCastException("Not found PageView in loadedPage. (uri={uriString})");
                }

                // 쿼리 삽입
                if (uri.HasQuery)
                {
                    foreach (var pair in uri.QueryDict)
                    {
                        newPage.AddParameter(pair.Key, pair.Value);
                    }
                }

                // 새로운 페이지 전달
                SLog.Debug(TAG, $"RouteOk Page");
                return newPage;
            }
            // 외부 uri일 경우 해당 웹페이지를 뛰운다.
            else
            {
                SLog.Debug(TAG, $"Open url " + uri.AbsoluteUri);
                //TODO : webkit을 이용하여 띄우도록한다.
                //Application.OpenURL(uri.AbsoluteUri);
                //return null;
                throw new KeyNotFoundException($"Not found page({uri.OriginalUriString})");
            }
        }
