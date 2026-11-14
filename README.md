# 조현성 | Unity 게임 클라이언트 개발자

게임 규칙을 구현하고, 연산과 자원의 흐름을 정리하며, 콘텐츠 제작부터 플랫폼 연동까지 연결합니다.

**총 경력 5년 7개월** · 모바일 게임 / 축구 시뮬레이션 / VR

**Contact** · [gustjddpdjwl@gmail.com](mailto:gustjddpdjwl@gmail.com)

## 먼저 보기

| 자료 | 내용 |
|---|---|
| [이력서·경력기술서](documents/resume-and-career.pdf) | 경력 요약 2쪽 + 기술 사례 7쪽 |
| [포트폴리오 PDF](documents/portfolio.pdf) | 실제 화면과 구현 흐름을 담은 대표 사례 13쪽 |
| [Notion 포트폴리오](https://cedar-musician-64a.notion.site/Unity-40f5fa64cefe8112b950fed6a696a181) | 프로젝트 소개, 담당 범위, 구현 설명과 짧은 코드 |
| [선정 코드 ZIP](downloads/selected-code.zip) | 핵심 코드 발췌 32개와 사례별 읽는 순서 |
| [Google Drive 자료](https://drive.google.com/drive/folders/1J15kSgpD9eRwf320JdgehDN9a0ssUJ7b) | PDF·코드·화면 자료 모음 |

## 대표 구현 사례

| 사례 | 해결한 문제와 구현 | 코드 진입점 |
|---|---|---|
| [Cup Blast](cases/01-cup-blast/README.md) | 이동 영역으로 충돌 후보를 좁히고 Job 의존성·결과 큐·렌더 스냅샷으로 데이터 접근 시점 분리 | [A1 · 물리와 렌더링](cases/01-cup-blast/A1_BallManager.cs) → [A2 · 후보 검사](cases/01-cup-blast/A2_BallPhysicsJob.cs) |
| [JigSolitaire / NoWait](cases/02-jig-solitaire/README.md) | 그룹 전체 배치 검증, 기존 타일 재배치, 연출 완료 이후 그룹·클리어 판정 | [B1 · 보드 상태와 이동](cases/02-jig-solitaire/B1_JigSolitaireManager.cs) |
| [SandBlast / NoWait](cases/03-sandblast/README.md) | 격자 이동·정착, 같은 색 연결 제거와 상태에 따른 물리·텍스처 갱신 | [C9 · 격자 갱신](cases/03-sandblast/C9_GridManager_Optimized.cs) |
| [NoWait 공통 시스템](cases/04-nowait/README.md) | 자원 생성·사용·해제, 광고·구매·분석 콜백, 플랫폼별 저장과 빌드 | [C1 · 자원 수명](cases/04-nowait/C1_MainController.cs) → [C3 · 게임 광고 상태](cases/04-nowait/C3_AdManager.cs) → [C2 · SDK 콜백](cases/04-nowait/C2_ADModule_Max.cs) |
| [프라임 풋볼 매니저](cases/05-prime-football-manager/README.md) | 포메이션 준비 이후 재계산, 결과·하이라이트·턴 재생 갱신과 로딩 Task 공유 | [D1 · UI 진입](cases/05-prime-football-manager/D1_ChainUICurrentTurn.cs) → [D2 · 재계산](cases/05-prime-football-manager/D2_ChainSimulator.cs) → [D3 · 로딩](cases/05-prime-football-manager/D3_TurnAddressableManager.cs) |

| [PINOPLAY 페이지 시스템](cases/06-pinoplay-system/README.md) | URI·페이지 생명주기·이력·팝업 결과, 셀 재사용과 데이터 기반 튜토리얼 | [E1 · 페이지 흐름](cases/06-pinoplay-system/E1_PageNavigator.cs) → [E4 · 목록 재사용](cases/06-pinoplay-system/E4_ScrollContentPool.cs) |
| [RealWith 컬러링 AR](cases/07-realwith-ar/README.md) | 이미지의 공간상 위치·회전 추적, 촬영 그림의 원근 보정과 모델 텍스처 반영 | [F1 · 이미지 추적](cases/07-realwith-ar/F1_ImageTarget.cs) → [F3 · 이미지 보정](cases/07-realwith-ar/F3_ColoringOpenCV.cs) |
| [PINOPLAY 아바타 구성](cases/08-pinoplay-avatar/README.md) | 파츠 준비·공통 본·Animator 연결, 서버 체형 데이터 반영 | [G1 · 아바타 갱신](cases/08-pinoplay-avatar/G1_AvatarBehaviour.cs) → [G3 · 본 연결](cases/08-pinoplay-avatar/G3_ModelMaker.cs) |

게임플레이는 **JigSolitaire → SandBlast**, 최적화는 **Cup Blast → 자원 수명**, 공통 시스템은 **NoWait → FM24 로딩** 순서로 살펴볼 수 있습니다.

## 주요 경력과 담당 범위

| 회사 | 재직 기간 | 역할과 프로젝트 |
|---|---|---|
| 파이널플로 | 2024.05 - 2026.04 | 클라이언트 개발 리드 · Cup Blast / 프라임 풋볼 매니저 / NoWait |
| 리얼위드 | 2020.03 - 2023.09 | 클라이언트 개발 리드 · PINOPLAY / The Client |

파이널플로에서는 게임플레이·최적화·리소스 관리·SDK 클라이언트 연동·제작 도구를 담당했습니다.

**직접 개발한 NoWait 게임** · DropTheNumber / JigSolitaire / JohnQuick / LoveNWar / SandBlast / Sausage_War / Solitaire

리얼위드에서는 PINOPLAY의 화면 전환·WebSocket 채팅/SNS·커스터마이징·리소스 로딩·출시와 협업 기술 가이드를 담당했습니다. The Client에서는 VR 상호작용, AI 경로 탐색·셰이더 최적화, Timeline 제작 도구와 Oculus 출시를 담당했습니다.


RealWith 상세 사례에서는 **페이지 시스템·목록 UI → 컬러링 AR → 아바타 구성** 순서로 코드와 구현 흐름을 확인할 수 있습니다.

## 기술과 적용 맥락

- **Unity / C#** · 게임 규칙, 입력과 상태 전환, 비동기 연출
- **Burst / Job System / Native Collections** · 공 이동·충돌 계산과 결과 전달
- **GPU Instancing / Texture2D** · 반복 객체 렌더링과 격자 픽셀 표현
- **Addressables / Localization / Task** · 콘텐츠 수명, 카테고리 캐시와 진행 중 요청 공유
- **AppLovin MAX / Unity IAP / Firebase** · 보상·상품·게임 상태와 분석 이벤트 연결
- **AR Foundation / OpenCV** · 이미지 위치·회전 추적, 촬영 그림 정합·원근 보정과 모델 반영
- **페이지 생명주기 / SkinnedMeshRenderer** · 화면 이력·결과 전달과 아바타 파츠·본·체형 연결
- **Editor / 플랫폼 API** · 콘텐츠 편집·검수, Google Play Games·iCloud 저장과 빌드 전후처리

## 자료 구성

```text
README.md                     포트폴리오 안내
documents/                    이력서·경력기술서, 포트폴리오, 자기소개서 PDF
cases/                        대표 사례 8개와 선정 코드 .cs 32개
assets/                       실제 실행 화면 7개
downloads/selected-code.zip   코드 발췌와 사례 설명 묶음
archive/20260828/              이전 기술별 코드 선정본
```

`cases/`는 핵심 흐름을 읽기 위한 코드 발췌본입니다. 파일에 출처와 행 범위, 불연속 구간을 표시했으며, 단독 빌드용 Unity 프로젝트는 포함하지 않습니다. 광고·결제·분석·저장 사례는 프로젝트의 클라이언트 연동을 설명합니다.

이전 기술별 선정 코드는 [보관 폴더](archive/20260828/README.md)에서 확인할 수 있습니다. 최신 설명과 코드 읽는 순서는 `cases/`를 기준으로 합니다.

업데이트: 2026-11-14

