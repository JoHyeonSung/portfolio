# PINOPLAY | 페이지 흐름과 콘텐츠 UI

[포트폴리오 홈](../../README.md) · [포트폴리오 PDF](../../documents/portfolio.pdf)

페이지 전환과 데이터 기반 콘텐츠를 공통 흐름으로 연결

**담당 범위** · 리얼위드 클라이언트 개발 · PINOPLAY와 AR 콘텐츠

**기술** · Unity · C# · UniTask · Addressables · UI 생명주기 · 셀 재사용

## 문제와 요구사항

모바일 소셜 게임의 계정·인벤토리·콘텐츠·팝업을 오가며 이전 화면으로 복귀하고, 비동기 준비가 끝난 화면을 표시해야 했습니다. 여러 목록 화면과 튜토리얼도 공통 규칙으로 연결할 필요가 있었습니다.

## 핵심 구현

URI 경로와 쿼리로 페이지를 선택하고 Addressables에서 페이지 프리팹을 준비했습니다. 페이지 생성·로딩·전환·일시정지·재개의 순서를 분리하고 이력과 팝업 결과를 관리했습니다. SNS·친구·콘텐츠 목록에는 표시 범위에 따른 셀 재사용을 적용했습니다.

## 기술적 판단

화면별 버튼에서 다음 화면을 직접 생성하는 대신 경로 해석, 리소스 준비, 페이지 생명주기의 책임을 나눴습니다. 전환 중 입력을 제어하고 이전 페이지의 정지·복귀 시점을 명시했습니다. 반복되는 목록은 전체 데이터 수보다 표시 범위를 기준으로 UI 오브젝트 수를 관리했습니다.

## 실행 흐름

1. URI·쿼리 해석
2. 프리팹 비동기 준비
3. 페이지 생성·로딩
4. 이전 페이지 정지
5. 새 페이지 재개·복귀

## 구현 결과

같은 앱 안에서 계정·콘텐츠·팝업을 이력으로 연결하고, 준비와 표시 순서를 공통 흐름으로 구성했습니다. 데이터 테이블의 조건·단계·동작을 이벤트로 전달해 튜토리얼에서 설명·포커스·이동과 콘텐츠 제어를 연결했습니다.

### 목록과 튜토리얼

세로 목록은 화면 수용 셀 수를 기준으로 여유 셀을 만들고 앞·뒤 셀을 재사용합니다. SNS, 친구 목록과 콘텐츠 목록에서 같은 컴포넌트를 사용합니다. 튜토리얼은 에디터에서 Excel을 레코드로 변환하고, 그룹·단계별 데이터에 따라 페이지·포커스·음성·콘텐츠 동작을 선택합니다.

### 제작과 콘텐츠 연결

페이지 스택은 일반 UI의 전환을 담당합니다. 별도로 구성된 Junglebeat 콘텐츠는 Additive 씬으로 진입하며, 콘텐츠 종료를 PinoPlay 화면 복귀와 연결했습니다.

## 핵심 코드

`PageResources.cs`의 원본 56-68행 발췌입니다. 전체 문맥은 아래 선정 코드에서 확인할 수 있습니다.

```csharp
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
```

## 선정 코드와 읽는 순서

1. [E1_PageNavigator.cs](E1_PageNavigator.cs) — 페이지 준비 → 생명주기 → 이력 추가 → 뒤로 가기
2. [E2_PageRouter.cs](E2_PageRouter.cs) — URI 경로 매핑 → 리소스 요청 → 파라미터 전달
3. [E3_PageResources.cs](E3_PageResources.cs) — 페이지 프리팹 캐시 → Addressables 비동기 로딩
4. [E4_ScrollContentPool.cs](E4_ScrollContentPool.cs) — 표시 범위 기반 셀 생성 → 재사용
5. [E5_TutorialDatabase.cs](E5_TutorialDatabase.cs) — Excel import → 레코드 변환 → 단계 조회
6. [E6_TutorialContents.cs](E6_TutorialContents.cs) — 이벤트 구독 → 테이블 조건 → 페이지·콘텐츠 제어

원본의 핵심 구간을 발췌한 `.cs` 읽기 자료입니다. 각 파일에 출처와 행 범위, 생략 구간을 표시했습니다.
