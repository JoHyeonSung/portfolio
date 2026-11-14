# PINOPLAY | 아바타 파츠와 체형 구성

[포트폴리오 홈](../../README.md) · [포트폴리오 PDF](../../documents/portfolio.pdf)

사용자의 선택과 서버 데이터를 하나의 모델에 연결

**담당 범위** · 리얼위드 클라이언트 개발 · PINOPLAY와 AR 콘텐츠

**기술** · Unity · C# · UniRx · UniTask · SkinnedMeshRenderer · Quaternion

## 문제와 요구사항

아바타의 파츠·본·애니메이션이 서로 연결된 상태에서 외형과 체형을 변경해야 했습니다. 파츠 준비가 끝나는 시점과 서버에서 받은 체형 파라미터를 모델에 적용하는 순서도 함께 관리해야 했습니다.

## 핵심 구현

아바타 파츠의 로딩 상태를 확인한 뒤 CharacterModel의 파츠 집합을 구성했습니다. 파츠별 본 경로를 공통 본 구조에 연결하고 렌더러·Animator를 재구성했습니다. 이후 체형 값을 받아 대상 본의 위치·회전·스케일을 보간했습니다.

## 기술적 판단

외형 파츠의 구성과 체형 파라미터 적용을 나눴습니다. 모델이 준비된 후 체형을 반영하고 준비 중 데이터가 다시 바뀌면 변경 상태를 확인해 갱신합니다. 파츠마다 가진 본 참조는 경로를 기준으로 공통 구조에 연결했습니다.

## 실행 흐름

1. 파츠 로딩 상태 확인
2. 파트 집합 구성
3. 공통 본·렌더러 연결
4. Animator 재연결
5. 체형 파라미터 반영

## 구현 결과

파츠 변경, 공통 본·애니메이션 연결, 체형 파라미터 적용을 한 갱신 흐름으로 구성했습니다. 계정 생성과 실제 공간의 아바타가 같은 모델 구성 경로를 사용하도록 연결했습니다.

### 체형의 표현

위치·스케일은 최소·최대 Vector3 사이를 보간하고, 회전은 Quaternion.Slerp로 적용합니다. 체형 데이터를 본 경로·타입·범위와 분리해 여러 파라미터가 같은 처리 구조를 사용하도록 구성했습니다.

### 적용 흐름

계정 생성에서는 선택한 파츠로 모델을 갱신하고, 공간의 AvatarBehaviour에서는 서버 인스턴스의 파츠·체형 값을 준비해 같은 생성 경로에 전달합니다.

## 핵심 코드

`ModelWeighter.cs`의 원본 133-150행 발췌입니다. 전체 문맥은 아래 선정 코드에서 확인할 수 있습니다.

```csharp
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
```

## 선정 코드와 읽는 순서

1. [G1_AvatarBehaviour.cs](G1_AvatarBehaviour.cs) — 파츠 상태 준비 → 모델 생성 → 체형 파라미터 반영
2. [G2_CharacterModel.cs](G2_CharacterModel.cs) — 파트 로드 → 루트 선택 → 본 구성 → Animator 재연결
3. [G3_ModelMaker.cs](G3_ModelMaker.cs) — 공통 본 구성 → 렌더러 본 인덱스 연결 → Animator 적용
4. [G4_ModelWeighter.cs](G4_ModelWeighter.cs) — 파라미터로 위치·회전·스케일 보간

원본의 핵심 구간을 발췌한 `.cs` 읽기 자료입니다. 각 파일에 출처와 행 범위, 생략 구간을 표시했습니다.
