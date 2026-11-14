// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Assets/RW/Scripts/Runtime/Stage/Behaviour/AvatarBehaviour.cs
// 읽는 순서: 파츠 상태 준비 → 모델 생성 → 체형 파라미터 반영
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 104-214행
        private async UniTask RefreshInternal()
        {
            await UniTask.SwitchToMainThread();

            if (model == null)
            {
                SLog.ErrorCtx(gameObject, "Not found model");
            }
        LOAD:
            try
            {
                var avatarItem = item as AvatarInstance;

                SetStatus(2);
                lock (this)
                {
                    isDirty = false;
                }

                model.Parts.Clear();

                lock (avatarItem.Parts)
                {
                    var list = avatarItem.Parts;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var item = list[i];
                        if (item != null && item.IsLoaded)
                        {
                            model.Parts.Add(item, true);
                        }
                        else
                        {
                            isDirty = true;
                        }
                    }
                }

                SetStatus(3);
                if (isDirty)
                {
                    await UniTask.Yield();
                    goto LOAD;
                }

                await model.CreateParts();
                if (isDirty)
                {
                    await UniTask.Yield();
                    goto LOAD;
                }

                if(model.WeightValues == null || model.WeightValues.Length < avatarItem.Weights.Value.Count)
                {
                    model.WeightValues = new float[avatarItem.Weights.Value.Count];
                }
                for (int i = 0; i < model.WeightValues.Length && i < avatarItem.Weights.Value.Count; i++)
                {
                    model.WeightValues[i] = avatarItem.Weights.Value[i];
                }
                await model.PrepareWeighterDefault();

                if (isDirty)
                {
                    await UniTask.Yield();
                    goto LOAD;
                }

                await model.UpdateWeights();
                if (isDirty)
                {
                    await UniTask.Yield();
                    goto LOAD;
                }

#if UNITY_EDITOR
                using (var rends = model.GetComponentsInChildrenList<Renderer>(true))
                {
                    if (rends.Count == 0)
                    {

                    }
                    foreach (var rend in rends)
                    {
                        var mats = rend.sharedMaterials;
                        for (int i = 0, iLen = mats.Length; i < iLen; i++)
                        {
                            var mat = mats[i];
                            var foundshader = Shader.Find(mat.shader.name);
                            if (foundshader != null)
                            {
                                mat.shader = foundshader;
                            }
                        }
                    }
                }
#endif
                SetStatus(0);

                await UserManager.main.ActiveUser.RwaApp.User.UploadPhotoAsync(CharacterCaptureSystem.main.Capture(ItemManager.main.CurrentAvatarBehaviour.gameObject, null));
            }
            catch (NullReferenceException e)
            {
                SLog.Exception(TAG, e);
            }
            catch (Exception e)
            {
                SLog.Exception(TAG, e);
                goto LOAD;
            }
        }
