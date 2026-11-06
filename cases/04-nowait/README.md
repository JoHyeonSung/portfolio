# NoWait | 자원 수명과 공통 서비스

[포트폴리오 홈](../../README.md) · [상세 Notion](https://cedar-musician-64a.notion.site/NoWait-40f5fa64cefe818d8d37d381b6cde4d7) · [포트폴리오 PDF](../../documents/portfolio.pdf)

게임 전환부터 광고·결제·저장까지 연결하다

**담당** · 파이널플로 클라이언트 개발 리드

**기술** · Addressables · Localization · RenderTexture · MAX · Unity IAP · Firebase · 플랫폼별 저장

## 프로젝트와 담당

여러 미니게임을 스와이프로 전환하는 모바일 게임 플랫폼입니다.

**직접 담당** · 게임 전환·자원 수명, 광고·구매·분석 클라이언트 연동, 진행도 저장과 빌드

## 문제와 요구사항

여러 미니게임을 한 앱에서 실행하려면 다음 콘텐츠를 준비하고 사용이 끝난 자원을 정리해야 합니다. 광고·구매·저장도 개별 게임의 진행과 화면 상태에 연결되어야 했습니다.

## 핵심 구현

프리팹 생성 이후 현지화 테이블·표시 텍스트와 RenderTexture를 준비했습니다. 사용이 끝나면 입력 리스너와 패널 참조를 분리해 해제 큐로 넘기고, UI 텍스처·카메라 출력·프리팹 인스턴스·현지화 테이블을 종류별로 정리했습니다.

## 기술적 판단과 선택 이유

사용 종료와 실제 자원 해제를 구분하고, 프리팹 하나를 없애는 것으로 끝내지 않았습니다. 화면·카메라·언어 자원의 참조와 해제 책임을 각각 다뤘습니다.

## 실행 흐름

프리팹 생성 → 현지화·화면 출력 준비 → 게임 사용 → 입력·패널 분리 → 해제 큐 → 자원별 정리

## 구현 결과

콘텐츠의 생성·사용·종료·해제 흐름과 광고·상품·진행 데이터의 반영 경로를 구성했습니다. 개별 게임 구현과 앱 공통 시스템을 함께 담당했습니다.

### 광고·결제·분석

| 연결 지점 | 구현 내용 |
|---|---|
| 광고 보상 | 광고 닫힘과 보상 수신 콜백을 구분하고 보상 수신에 게임 보상을 연결 |
| 광고 상태 | 준비 확인, 실패 재시도·안내, 다음 광고 요청과 BGM·로딩 UI·진행 상태 연결 |
| 구매·복원 | Unity IAP의 상품·구매 결과 콜백, iOS 복원과 상품 ID별 복원 콜백 연결 |
| 분석 문맥 | 게임 ID·장르·레벨·재화·과금 여부를 공통 이벤트 파라미터로 추가 |
| 수익 이벤트 | 광고 형식·네트워크·통화·금액, 상품·통화·가격을 빌드 심볼에 맞는 전송 경로에 연결 |

### 저장과 빌드

공통 상태와 게임별 진행도·하트·티켓을 JSON으로 직렬화하고 게임 ID에 맞게 복원했습니다. Android에서는 인증 이후 Google Play Games Saved Games를 호출하고, iOS에서는 네이티브 브리지를 통해 iCloud 저장·조회·동기화를 연결했습니다. 에디터에서는 로컬 파일을 사용합니다.

Addressables 빌드 전 프리팹 원본을 백업하고 RenderTexture 참조를 제거한 뒤 후처리에서 복원하도록 구성했습니다. iOS 빌드 후에는 Info.plist, entitlements와 iCloud Key-Value Storage 설정을 반영했습니다.

### 직접 개발한 게임

DropTheNumber · JigSolitaire · JohnQuick · LoveNWar · SandBlast · Sausage_War · Solitaire. 이 페이지는 이들 게임을 받치는 공통 클라이언트 시스템을 설명합니다.

## 핵심 코드

원본 발췌 · `ADModule_Max.cs` 161–172행

```csharp
private void OnRewardedAdHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
{
    // Rewarded ad is hidden. Pre-load the next ad
    LoadRewardedAd();
    // BigframesAdManager.bPurchaseProcess = false;
    // UIManager.Instance?.PanelLoadingOff();
}

private void OnRewardedAdReceivedRewardEvent(string adUnitId, MaxSdk.Reward reward, MaxSdkBase.AdInfo adInfo)
{
    callback?.Invoke();
}
```

닫힘에서는 다음 광고를 준비하고 보상 수신에서는 보상 콜백을 실행합니다.

원본 발췌 · `MainController.cs` 713–722행

```csharp
public void PushDestroyTarget(GamePanel gamePanel)
{
    if (gamePanel.gameBase != null)
    {
        touchInput.RemoveListener(gamePanel.gameBase.gameObject);
        releaseTargets.Enqueue(gamePanel.gameBase);
        // var prevGameBase = gamePanel.gameBase;
        gamePanel.gameBase = null;
    }
}
```

## 실행 화면

아래는 NoWait의 실제 홈 화면입니다. 광고·결제·플랫폼 저장 설명은 프로젝트의 클라이언트 구현을 기준으로 구성했습니다.

### 여러 미니게임으로 진입하는 NoWait 홈

![여러 미니게임으로 진입하는 NoWait 홈](../../assets/shorts-home-screen.png)

## 코드 파일과 읽는 순서

1. [C1_MainController.cs](C1_MainController.cs) — 생성·현지화 준비 → 사용 종료 → 종류별 해제
2. [C3_AdManager.cs](C3_AdManager.cs) — 게임의 광고 요청과 UI·BGM 상태
3. [C2_ADModule_Max.cs](C2_ADModule_Max.cs) — SDK의 닫힘·보상·수익 콜백
4. [C4_IAPManager.cs](C4_IAPManager.cs) — 구매 결과 → 게임 콜백 → iOS 복원
5. [C5_EventLog.cs](C5_EventLog.cs) — 공통 분석 파라미터와 일회·일별 조건
6. [C6_ShortsGameSaveSerializer.cs](C6_ShortsGameSaveSerializer.cs) — 진행도 수집·직렬화·게임별 복원
7. [C7_CloudSaveManager.cs](C7_CloudSaveManager.cs) — Android·iOS·Editor 저장 분기
8. [C8_GameListAddressableBuildProcessor.cs](C8_GameListAddressableBuildProcessor.cs) — 빌드 전 참조 정리와 원본 복원
9. [C10_iOSPostBuildProcessor.cs](C10_iOSPostBuildProcessor.cs) — iOS 빌드 후 설정 반영

원본의 핵심 구간을 발췌한 `.cs` 읽기 자료입니다. 각 파일에 원본 경로·행 범위와 생략 구간을 표시했습니다. Unity 전체 프로젝트와 의존성은 포함되어 있지 않습니다.
