// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/RW/Scripts/Runtime/UI/PageNavigator.cs
// 읽는 순서: 페이지 준비 → 생명주기 → 이력 추가 → 뒤로 가기
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 109-203행
        public async UniTask<T> GoAsync<T>(string uriString, EPageNavigationFlags navigationFlags = EPageNavigationFlags.LockCanvas, PageBucket bucket = null)
            where T : BasePage
        {
            SLog.Debug(TAG, $"Go('{uriString}')");
            await UniTask.Yield();

            try
            {
                bool deactiveBefPage = false;
                BasePage befPage;
                BasePage page;

                using (LPS.Take(LoadingType.UI, this, nameof(GoAsync), uriString))
                {
                    // wait for router
                    if (!await CanRouterReady())
                    {
                        Debug.LogError("Page Rounter Not Created or Over 5 Seconds.");
                    }

                    // wait for processing
                    await WaitForProcessingAsync();

                    // 새로운 페이지 생성
                    PageUri uri = new(CurrentPage?.Uri, uriString);
                    page = await router.RouteAsync(uri);

                    await UniTask.Yield(); // HACK : 메인쓰레드 보장
                    await page.OnCreate();

                    page.gameObject.SetActive(true);
                    // 프리팹 풀기
                    await UnpackSystem.UnpackAsync(page.gameObject);


                    // 이전 페이지의 팝업 페이지들을 제거한다.
                    await RemovePage(uri, navigationFlags);

                    // 현재 페이지 교체 후 history에 등록 및 활성화한다.
                    befPage = ChangeCurrentPage(page, uri, bucket, ref deactiveBefPage);

                    // async
                    await UniTask.Yield(); // HACK : 메인쓰레드 보장
                    await page.OnLoad();

                    do
                    {
                        await UniTask.Yield();
                    }
                    while (LPS.IsLoading(LoadingType.UiResource));
                    await UniTask.Yield();
                    //await UnpackSystem.UnpackAsync(page.gameObject);
                }

                //page.gameObject.SetActive(true);

                await UniTask.Yield(); // HACK : 메인쓰레드 보장
                await page.OnTransitionStart();
                await page.OnReady();

                if (befPage != null)
                {
                    await UniTask.Yield(); // HACK : 메인쓰레드 보장
                    await befPage.OnPause();
                }
                // 로드가 끝나야 이전 페이지를 감춘다.
                if (deactiveBefPage)
                {
                    befPage.gameObject.SetActive(false);
                    befPage.enabled = true;
                }

                await UniTask.Yield(); // HACK : 메인쓰레드 보장
                await page.OnResume();

                // 변경완료
                OnChangedCurrentPage?.Invoke(this, befPage, CurrentPage);

                SLog.Debug(TAG, $"Process end.");
                return (T)page;
            }
            finally
            {
                IsProcessing = false;
                //UnlockCanvas(cg);
                try
                {
                    AllowRaycastCanvas(CurrentPage);
                }
                catch (Exception ex)
                {
                    SLog.Exception(TAG, ex);
                }
            }
        }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 256-286행
        private BasePage ChangeCurrentPage(BasePage page, PageUri uri, PageBucket bucket
            , ref bool deactiveBefPage)
        {
            BasePage befPage;

            befPage = CurrentPage;

            //page.gameObject.SetActive(false);
            page.transform.SetParent(transform, false);
            page.Uri = uri;
            page.Navigator = this;
            page.Bucket = bucket;

            // 등록
            SLog.Debug(TAG, $"AddHistory('{uri.OriginalUriString}')");
            history.Add(page);

            OnChangingCurrentPage?.Invoke(this, befPage, CurrentPage);

            // 활성화
            SLog.Debug(TAG, $"Active new page");


            if (befPage != null && !page.IsPopup)
            {
                befPage.enabled = false;
                deactiveBefPage = true;
            }

            return befPage;
        }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 325-351행
        public async UniTask<BasePage> Back(int addStep = 0)
        {
            if (history.Count <= 1)
            {
                return CurrentPage;
            }

            await WaitForProcessingAsync();
            await UniTask.Yield();

            try
            {
                for (int i = 0; i <= addStep; i++)
                {
                    await BackInternal();
                }

            }
            catch (TaskCanceledException) { }
            catch (Exception e)
            {
                SLog.Error(TAG, e);
            }

            IsProcessing = false;
            return CurrentPage;
        }
