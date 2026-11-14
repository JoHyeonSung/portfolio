// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Packages/com.realwith.charactermodel/Runtime/CharacterModel.cs
// 읽는 순서: 파트 로드 → 루트 선택 → 본 구성 → Animator 재연결
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 152-248행
        public async UniTask CreateParts()
        {
            if (IsProcessing) return;
            IsProcessing = true;

            try
            {
                await UniTask.SwitchToMainThread();

                transform.DestroyChildrenImmediate();

                if (Parts.Count == 0) return;

                // 엔티티 데이터 로드
                var comp = new RequestCompletion();
                var parts = Parts.GetCulledParts().ToPList();
                foreach (var part in parts)
                {
                    await part.Load(comp);
                }
                while (!comp.IsComplete)
                {
                    await UniTask.Delay(10);
                }

                // 파츠 입력
                string classId = null;
                Prebuilder.Clear();
                Prebuilder.transform = transform;

                const string HAIR_PREFIX = "Hair_";
                string targetHairId = HAIR_PREFIX + Parts.HairId;
                Prebuilder.rendererFilter = (mesh) =>
                {
                    string name = mesh.name;
                    if (name.StartsWith(HAIR_PREFIX))
                    {
                        // 완전히 같을 때
                        if (name == targetHairId) return true;

                        // 시작부분이 같으면서 hair_id 의 뒷자리가 -나 _로 시작할 때
                        if (name.StartsWith(targetHairId) && name.Length > targetHairId.Length && name[targetHairId.Length] == '_')
                        {
                            return true;
                        }

                        return false;
                    }
                    return true;
                };

                // swap root parts
                var rootParts = parts.Where(v => v.Model != null && v.CanRoot && v.Model.GetComponent<Animator>() != null).FirstOrDefault();

                // HACK : 리소스 수정 전 들어간 임시 코드다.
                rootParts = parts.Where(v => v.Model != null && v.CanRoot && v.Model.name.StartsWith("Models6_")).FirstOrDefault();

                if (rootParts == null)
                {
                    throw new ArgumentNullException("Not found model animator");
                }
                if (parts[0] != rootParts)
                {
                    parts.Remove(rootParts);
                    parts.Insert(0, rootParts);
                }

                foreach (var part in parts)
                {
                    if (part.Model != null)
                    {
                        Prebuilder.AddModel(part.Model);

                        if (classId == null)
                        {
                            classId = part.ClassId;
                        }
                    }
                }

                await Prebuilder.Build();

                //---------------------------------------------------------
                await UniTask.SwitchToMainThread();

                // 애니메이터 최적화
                var anim = transform.GetComponent<Animator>();
                if (anim)
                {
                    anim.Rebind();
                }
            }
            finally
            {
                IsProcessing = false;
            }
        }
