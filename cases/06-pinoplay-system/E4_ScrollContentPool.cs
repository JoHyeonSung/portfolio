// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/RW/Scripts/Runtime/UI/Utils/ScrollContentPool.cs
// 읽는 순서: 표시 범위 기반 셀 생성 → 재사용
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 75-147행
        public async UniTask InitVertical(Func<Element, int, UniTask> callback, Element prefab, int totalCnt)
        {
            EnsureAwake();

            VerticalLayoutGroup layoutGroup = (VerticalLayoutGroup)m_LayoutGroup;
            layoutGroup.childForceExpandHeight = false;

            // Clear if already inited.
            if (m_IsInited)
            {
                m_IsInited = false;

                m_HeadIdx = m_TailIdx = 0;
                m_ScrollRect.velocity = Vector2.zero;

                m_LayoutGroup.padding.left = m_OriginPadding.left;
                m_LayoutGroup.padding.right = m_OriginPadding.right;
                m_LayoutGroup.padding.top = m_OriginPadding.top;
                m_LayoutGroup.padding.bottom = m_OriginPadding.bottom;

                if (m_Type == EScrollDirection.Vertical)
                {
                    m_Content.anchoredPosition = new Vector2(m_Content.anchoredPosition.x, 0f);
                    m_PrevYPos = 0f;
                }
                else
                {
                    throw new NotImplementedException();
                }
            }

            // Destroy prev objs.
            await DestroyPool();

            // The action that will be invoked when scrolled.
            m_Callback = callback;

            // Destroy ContentSizeFitter.
            DestroyImmediate(GetComponentInChildren<ContentSizeFitter>());

            // Init scroll rect type.
            m_ScrollRect.movementType = ScrollRect.MovementType.Clamped;

            // Get object size.
            m_ViewSize = new Vector2(GetComponent<RectTransform>().rect.width, GetComponent<RectTransform>().rect.height);
            m_PrefabSize = new Vector2(prefab.GetComponent<RectTransform>().rect.width, prefab.GetComponent<RectTransform>().rect.height);

            // Get spacing and padding.
            m_SpacingY = m_LinearSpacing = layoutGroup.spacing;
            m_ViewColumnCount = 1;

            // Set content size.
            m_TotalCnt = totalCnt;
            m_Content.sizeDelta = new Vector2(m_Content.sizeDelta.x
                , m_TotalCnt * m_PrefabSize.y + (m_TotalCnt - 1) * m_SpacingY
                + layoutGroup.padding.top + layoutGroup.padding.bottom);

            using var loading = LPS.Take(LoadingType.UI, this, nameof(InitGrid));

            // Instantiate items.
            m_ViewCount = (int)Mathf.Ceil(m_ViewSize.y / (m_PrefabSize.y + m_SpacingY));
            for (int i = 0; i < m_ViewCount * 5; i++)
            {
                if (m_TailIdx < m_TotalCnt)
                {
                    var item = prefab.Clone(m_Content.GetComponentOrAdd<Element>());
                    Pool.AddLast(item);
                    await m_Callback(item, m_TailIdx++);
                }
            }

            m_IsInited = true;
        }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 156-241행
        public async UniTask InitGrid(Func<Element, int, UniTask> callback, Element prefab, int totalCnt)
        {
            EnsureAwake();
            GridLayoutGroup2 layoutGroup = (GridLayoutGroup2)m_LayoutGroup;

            // Clear if already inited.
            if (m_IsInited)
            {
                m_IsInited = false;

                m_HeadIdx = m_TailIdx = 0;
                m_ScrollRect.velocity = Vector2.zero;

                m_LayoutGroup.padding.left = m_OriginPadding.left;
                m_LayoutGroup.padding.right = m_OriginPadding.right;
                m_LayoutGroup.padding.top = m_OriginPadding.top;
                m_LayoutGroup.padding.bottom = m_OriginPadding.bottom;

                if (m_Type == EScrollDirection.Vertical)
                {
                    m_Content.anchoredPosition = new Vector2(m_Content.anchoredPosition.x, 0f);
                    m_PrevYPos = 0f;
                }
                else
                {
                    throw new NotImplementedException();
                }
            }

            // Destroy prev objs.
            await DestroyPool();

            // The action that will be invoked when scrolled.
            m_Callback = callback;

            // Destroy ContentSizeFitter.
            DestroyImmediate(GetComponentInChildren<ContentSizeFitter>());

            // Init layoutgroup constraint.
            layoutGroup.constraint = GridLayoutGroup2.Constraint.Flexible;

            // Init scroll rect type.
            m_ScrollRect.movementType = ScrollRect.MovementType.Clamped;

            // Get object size.
            m_ViewSize = new Vector2(GetComponent<RectTransform>().rect.width, GetComponent<RectTransform>().rect.height);
            m_PrefabSize = new Vector2(prefab.GetComponent<RectTransform>().rect.width, prefab.GetComponent<RectTransform>().rect.height);

            // Get spacing and padding.
            m_SpacingX = layoutGroup.spacing.x;
            m_SpacingY = layoutGroup.spacing.y;

            // Get view count considering spacing and padding.
            m_TotalCnt = totalCnt;
            var isVertical = m_Type == EScrollDirection.Vertical;
            m_ViewColumnCount = (int)((m_ViewSize.x + m_SpacingX - layoutGroup.padding.left
                - layoutGroup.padding.right)
                / (m_PrefabSize.x + m_SpacingX));
            m_ViewRawCount = (int)((m_ViewSize.y + m_SpacingY - layoutGroup.padding.top - layoutGroup.padding.bottom)
                / (m_PrefabSize.y + m_SpacingY));
            m_ViewCount = m_ViewColumnCount * m_ViewRawCount;

            // Set content size.
            int totalRawCount = m_TotalCnt / m_ViewColumnCount;
            int totalmargin = m_TotalCnt % m_ViewColumnCount;
            totalRawCount += totalmargin > 0 ? 1 : 0;
            m_Content.sizeDelta = new Vector2(m_Content.sizeDelta.x
                , totalRawCount * m_PrefabSize.y + (totalRawCount - 1) * m_SpacingY
                + layoutGroup.padding.top + layoutGroup.padding.bottom);

            using var loading = LPS.Take(LoadingType.UI, this, nameof(InitGrid));

            // Instantiate items.
            for (int i = 0; i < m_ViewCount * 3; i++)
            {
                if (m_TailIdx < m_TotalCnt)
                {
                    var item = prefab.Clone(m_Content.GetComponentOrAdd<Element>());
                    Pool.AddLast(item);

                    await m_Callback(item, m_TailIdx++);
                }
            }

            m_IsInited = true;
        }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 256-346행
        private void Update()
        {
            if (m_IsInited && !m_IsProcessing)
            {
                // Vertical scroll
                if (m_Type == EScrollDirection.Vertical)
                {
                    var currYPos = m_Content.anchoredPosition.y;

                    // When the user scrolls up.
                    if (currYPos < m_Content.rect.height - m_ViewSize.y
                        && currYPos > m_PrevYPos + m_PrefabSize.y + m_SpacingY)
                    {
                        m_IsProcessing = true;

                        // For fast case enough to scroll 2 or more.
                        var factor = (int)((currYPos - m_PrevYPos) / (m_PrefabSize.y + m_SpacingY));

                        // Update the previous y pos.
                        m_PrevYPos = m_PrevYPos + (m_PrefabSize.y + m_SpacingY) * factor;

                        // Add padding.
                        m_LayoutGroup.padding.top += (int)(m_PrefabSize.y + m_SpacingY) * factor;

                        for (int i = 0; i < m_ViewColumnCount * factor; i++)
                        {
                            if (Pool.Count > 0)
                            {
                                // Update hierarchy.
                                Pool.First.Value.transform.SetAsLastSibling();

                                if (m_TailIdx < m_TotalCnt)
                                {
                                    Pool.First.Value.SetActive(true);
                                    m_Callback(Pool.First.Value, m_TailIdx);
                                }
                                else
                                {
                                    Pool.First.Value.SetActive(false);
                                }

                                // Sort pool.
                                Pool.AddLast(Pool.First.Value);
                                Pool.RemoveFirst();

                                m_TailIdx++;
                                m_HeadIdx++;
                            }
                        }

                        m_IsProcessing = false;
                    }

                    // When the user scrolls down.
                    if (currYPos > 0 && currYPos < m_PrevYPos)
                    {
                        m_IsProcessing = true;

                        // For fast case enough to scroll 2 or more.
                        var factor = (int)((m_PrevYPos - currYPos) / (m_PrefabSize.y + m_SpacingY)) + 1;

                        // Update the previous y pos.
                        m_PrevYPos = m_PrevYPos - (m_PrefabSize.y + m_SpacingY) * factor;

                        // Add padding.
                        m_LayoutGroup.padding.top -= (int)(m_PrefabSize.y + m_SpacingY) * factor;

                        for (int i = 0; i < m_ViewColumnCount * factor; i++)
                        {
                            if (Pool.Count > 0)
                            {
                                // Update hierarchy.
                                Pool.Last.Value.SetActive(true);
                                Pool.Last.Value.transform.SetAsFirstSibling();
                                m_Callback(Pool.Last.Value, --m_HeadIdx);

                                // Sort pool.
                                Pool.AddFirst(Pool.Last.Value);
                                Pool.RemoveLast();

                                m_TailIdx--;
                            }
                        }

                        m_IsProcessing = false;
                    }

                    LayoutRebuilder.MarkLayoutForRebuild(m_Content);
                }
            }
        }
