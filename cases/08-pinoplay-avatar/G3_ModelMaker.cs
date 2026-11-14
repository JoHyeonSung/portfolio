// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Packages/com.realwith.charactermodel/Runtime/Modules/Concat/ModelMaker.cs
// 읽는 순서: 공통 본 구성 → 렌더러 본 인덱스 연결 → Animator 적용
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 84-151행
        public async UniTask Build()
        {
            // 본생성
            using var bones = (from md in models
                               from bone in md.bones
                               group bone by bone.path into g
                               select g.First()).OrderBy(bone => bone.path).ToPList();

            var path2bone = new Dictionary<string, Transform>();
            newBones = new Transform[bones.Count];

            //-----------------------------------
            await UniTask.Yield();

            CreateNewBones(bones, path2bone, newBones, out newRootBone);

            mResult = new Model(transform);

            using var renderers = PList.Take<SkinnedMeshRenderer>();
            for (int i = 0, iLen = models.Count; i < iLen; i++)
            {
                var model = models[i];

                for (int j = 0, jLen = model.renderers.Length; j < jLen; j++)
                {
                    var rend = model.renderers[j];
                    var mesh = model.meshes[j];

                    // 랜더러 생성
                    var newRend = GameObject.Instantiate(rend.gameObject, transform).GetComponent<SkinnedMeshRenderer>();
                    newRend.name = rend.gameObject.name;
                    newRend.transform.ResetLocal();
                    renderers.Add(newRend);

                    // 본 매치
                    var rendBones = rend.bones;
                    var newRendBones = new Transform[rendBones.Length];
                    for (int k = 0, kLen = rendBones.Length; k < kLen; k++)
                    {
                        var rendBone = rendBones[k];
                        if (rendBone && path2bone.TryGetValue(rendBone.Path(model.transform), out var newBone))
                        {
                            newRendBones[k] = newBone;
                        }
                    }
                    newRend.bones = newRendBones;

                    if (rend.rootBone)
                    {
                        var rootBone = path2bone.Get(rend.rootBone.Path(model.transform));
                        newRend.rootBone = rootBone;
                    }
                }
            }

            var rootAnim = root.transform.GetComponent<Animator>();
            if (rootAnim)
            {
                ApplyAnimator(rootAnim);
            }
            else
            {
                Debug.LogError($"Maybe '{root}' is not have avatar or animator");
            }

            mResult.Init();
            mResult.CollectBoneData();
        }
