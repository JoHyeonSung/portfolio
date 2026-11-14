// RealWith / PINOPLAY | 실제 원본 발췌
// 출처: MetaverseR/Packages/com.realwith.charactermodel/Runtime/Modules/Weighter/ModelWeighter.cs
// 읽는 순서: 파라미터로 위치·회전·스케일 보간
// 핵심 흐름의 읽기 자료이며 독립 실행 파일이 아닙니다.

// 원본 100-128행
        public bool Prepare()
        {
            if (!mTarget)
            {
                for (int i = 0, iLen = parameters.Count; i < iLen; i++)
                {
                    IWeightParameter param = parameters[i];
                    param.TargetBone = null;
                }
                return false;
            }

            bool findAll = true;
            for (int i = 0, iLen = parameters.Count; i < iLen; i++)
            {
                IWeightParameter param = parameters[i];
                if (param.TargetBone) continue;

                param.Value = Mathf.Clamp01(param.Value);
                param.TargetBone = mTarget.Find(param.TargetBonePath);

                if (!param.TargetBone)
                {
                    findAll = false;
                }
            }

            return findAll;
        }

// ... 발췌 구간 사이 원본 코드 생략 ...

// 원본 133-153행
        public void Process()
        {
            for (int i = 0; i < parameters.Count; i++)
            {
                IWeightParameter param = parameters[i];
                if (!param.TargetBone) continue;

                switch (param.Type)
                {
                    case EWeightParameterType.Position:
                        param.TargetBone.localPosition = Vector3.Lerp(param.TypeValueMin, param.TypeValueMax, param.Value);
                        break;
                    case EWeightParameterType.Rotation:
                        param.TargetBone.localRotation = Quaternion.Slerp(Quaternion.Euler(param.TypeValueMin), Quaternion.Euler(param.TypeValueMax), param.Value);
                        break;
                    case EWeightParameterType.Scale:
                        param.TargetBone.localScale = Vector3.Lerp(param.TypeValueMin, param.TypeValueMax, param.Value);
                        break;
                }
            }
        }
