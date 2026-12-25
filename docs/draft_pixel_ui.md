# Draft Pixel UI

## 전투 준비 화면 변경 (2026-12-25)

아래의 초기 배치 설명보다 이 절이 우선한다. 일반 런과 요일 던전은 Draft_VSlice를 공유한다. 저장된 씬을 재생성할 필요가 없다.

- DraftSceneController.Lobby.cs가 전술 지도, 패널, 전적 및 덱 구성을 런타임에 배치한다. 1672×941 DraftMap의 두 촛불은 DeckCandlelight의 DRAFT_TACTICAL_MAP 변형으로 처리한다. 미지원 기기는 정적 이미지로 표시한다.
- 일반 런은 전투를 위에, 런당 한 번인 보너스 던전을 아래에 표시한다. `'이번 런'` 패널은 승/패 전적, 이번 런 승/패 순서 마커, 직전 전투 결과만 간결하게 표시한다(33승 진행 막대와 `33승까지 n승` 문구 없음). Loss 아이콘·패배 수 오른쪽에는 전투 미진행 시 빈 상태를 유지하고, 전투 결과 순서에 따라 승리=초록색 별(`WinStar`), 패배=빨간색 X(`LossCross`)를 일렬로 표시한다(전투 수가 많아지면 우측 영역 안에서 자연스럽게 줄바꿈; 서버 `/me`의 `OutcomeHistory`를 `battle_run_results`+보너스 던전 `ai_challenge_attempts`에서 시간순으로 조회). Win과 Loss 픽셀 표시는 전적과 직전 결과에서 공유하며 2패 강조는 없다. 직전 전투는 `"직전 전투: [Win/Loss 아이콘]"` 형식으로 `'승리'`/`'패배'` 텍스트 없이 아이콘만 밀착 표시하고, 보너스 승리 골드는 서버가 확정한 수치(`+N GOLD`)만 아이콘 오른쪽에 표시한다. 자동 복귀와 보상 지급 규칙은 유지한다.
- 덱 구성은 유형 아이콘, 문명, 비용 분포 및 강화 별로 표시한다. 현재 덱 목록의 강화 별은 각 카드 이름 바로 오른쪽에 배치한다. 비용 열과 평균 비용은 없으며 빈 구간도 0을 표시한다. 덱, 강화, 언어, 모드가 변할 때만 목록을 갱신한다.
- 요일 던전은 전투 준비 제목 오른쪽에 초기화 시간을 표시한다. 일반 런 포기를 허용하지 않으며 이 제한은 덱 빌딩에도 적용한다.
- 매칭 시간은 경과 시간이다. 서버의 매칭 규칙은 변경하지 않는다. 뒤로가기는 설명창과 매칭 취소를 우선하며 보상 결과는 확인 버튼으로 닫는다.
- 검증 범위는 별도 사본의 EditMode 검사와 모의 화면이다. 기기 입력, 라이브 서비스, GPU 성능과 앱 빌드는 별도 확인이 필요하다.

## 초기 씬 구성 기록

The Draft lobby uses the same teal, gold, cream and PixelMenuButton sprite as
GameStart, OwnedCards, Shop and DeckBuilding. The existing scene controller and
button handlers remain the source of behavior; no server or battle rules change.

## Layout

- Header: battle preparation title, Back to Start, wallet and existing gear.
- Left: current deck, live count/summary and a larger scrolling card list.
- Right: Wins/Losses and Last Battle, then the normal battle and Gold Dungeon buttons (legacy PVP/PVE component names remain internally). The existing
  conditional Start Draft button has a separate slot and is not forced visible.
- Bottom right: the existing live status text, including save/connection errors.
- Completed runs show a dimmed reward-chest modal, then the original server receipt. The result closes only with Confirm. The reward Canvas now stretches to its Draft parent instead of the authored100×100 host (2026-10-20); see [reward chest](run_reward_chest.md). Matchmaking and reconnect handling are unchanged.

The panels use proportional anchors. The CanvasScaler uses a 1920 x 1080
reference and height matching, consistent with the wallet and other game UI.
SafeAreaFitter keeps controls inside the safe area and the backdrop full bleed.

## Apply And Customize

The first script import outside Play applies version 1. Once applied, the version
marker prevents resetting the design on every compile or game launch. A loaded
scene with unsaved edits is marked dirty, not automatically saved or closed.

To deliberately restore the layout defaults:
`Tools > Project333 > Draft > Apply Pixel Draft Layout`.
Do not use the scene-creation tools merely to restyle this scene.

Under Canvas/DraftSceneController, edit HeaderPanel, RunStatusPanel, ControlPanel
and DeckPanel before Play. RuntimeDeckListScrollView and the other missing UI
elements are materialized in edit mode. Fonts, sizes, images and layout remain
scene-authored after applying the pixel layout. Keep Apply Runtime Draft UI
Layout disabled to avoid overwriting the deck panel's authored regions.

Labels describing wins/losses, last battle, deck contents, wallet, button state
and status remain dynamic. In particular, PVP's caption still switches to its
reconnect countdown, and completed runs still control Claim Rewards visibility.
The style builder does not start a run, make a pick, contact the server or claim
any rewards. All decorative images/text ignore raycasts.

DraftSceneVisualStyleTests covers preservation of button/wallet styling and the
legacy layout defaults. Full gameplay and mobile visual checks require Unity.

## Current behavior reference (2026-10-01)

Normal battle uses human-first matchmaking and a 20-second AI fallback. Gold Dungeon shows server-owned remaining attempts out of 3 for the current run started with 3 tickets. Midnight and relogin do not reset them; a new paid run has its own three attempts. Rewards remain separate without changing run score. Both reuse the persisted 33-card deck and support a 70-second reconnect grace. Notice/confirmation/remaining-time panels use [notice_ui.md](notice_ui.md); the current mode rules live in [battle_modes.md](battle_modes.md). These runtime policies do not require resetting authored layout.


## Editable UI before Play (2026-10-23)

The shared editor coordinator now prepares the current saved UI before Play, preserving existing scene objects and attached button components. See [editable_scene_layouts.md](editable_scene_layouts.md) for the common menu, dirty-scene saving policy and the distinction between editable UI templates and live account/battle data.

## 덱 목록 글자 크기 (2026-10-24)

현재 덱 목록은 두 씬 모두32pt다. 덱 빌딩의 카드 이름·오른쪽 비용 열은 DeckListText의 크기를 상속하고, 드래프트의 RuntimeCurrentDraftDeckText 및 원본/대체 목록도32pt로 맞췄다. 저장된 씬뿐 아니라 목록 생성·스타일 재적용 기본값도 동일하다. 제목·상태·요약·버튼의 글자 크기는 유지했다. 줄바꿈에 따른 높이·스크롤 범위와 길게 누르기는 기존 목록 레이아웃을 따른다.

추후 직접 조정할 때는 덱 빌딩 DeckListText, 드래프트 RuntimeCurrentDraftDeckText의 Text > Font Size를 수정한다. 명시적인 전체 스타일 재적용 도구는32pt 기본값을 적용한다.

검증: 격리 Unity6000.3.12f1 기존 DeckListCardHoldPreviewTests/DraftSceneVisualStyleTests40/40 통과. 두 씬의 변경은 목록 FontSize와 덱 빌딩 referenceFontSize뿐이며 fileID/참조/오브젝트 수 보존을 확인했다. 새 테스트·앱 빌드·설치·휴대폰 시각 확인·서버/DB 작업은 수행하지 않았다. 첫 검증은 사본의 누락된 DraftOverlaySceneBuilder 의존성으로 컴파일이 중단됐고, 원래 파일을 사본에 포함한 뒤 통과했다. 증거: 세션 시각화 DeckListFont_20261024/{Final.xml,Final.log,font-changes.json,verification.json,before}.

2026-12-02 (CC-20261202-22, 사용자 결정): 덱 빌딩·드래프트 현재 덱의 각 줄에 보유 카드 씬 현재 런 덱과 같은 희귀도 색 막대(`RarityStrip`: 커먼 회색·언커먼 초록·레어 파랑·유니크 빨강·전설 노랑, 공용 `CardRarityColors`)를 `Nx` 수량 왼쪽에 표시한다. 드래프트 씬의 현재 덱도 `•  2x 이름` 한 덩어리 글자 대신 덱 빌딩과 같은 줄 보기(`DeckListColumnsView`, 비용 열 없음 `showCosts: false`)로 바뀌었고 막대가 글머리표를 대신한다. 덱 빌딩 현재 덱 패널은 너비 최소 460(기존 384, 화면 40% 상한 유지)이고 높이는 위 140·아래 24 여백 사이를 채운다(1920×1080 기준 700→916).
