# Gemini 작업 요청 — 33OR3 상점 개선 6단계

상점에서 등불·촛불이 은은하게 일렁이고, 구매나 광고 보상이 확정되면 해당 상품의 작은 아이콘이 상단 보유 재화로 날아가도록 구현해 줘. 새 상품 패널과 버튼은 이미 완성됐어. 이번 작업은 움직임과 지급 연출에 집중해.

## 0. 현재 작업과 디자인 보존

- 활성 프로젝트는 `C:\Project_333`이야. 옛 프로토타입은 건드리지 마. `AGENTS.md`, `PROGRESS.md` 상단, `docs/conversation_decisions.md`의 작업 선호와 보류 사항, `docs/agent_collaboration.md`, `docs/shop_card_packs.md`, `docs/account_operation_retries.md`, `docs/rewarded_ads.md`, `docs/editable_scene_layouts.md`를 확인해.
- `git branch --show-current`, `git log -n 5 --oneline`, `git status --short`, `git diff --stat`을 확인해. 다른 쓰기 작업자가 없을 때 `PROGRESS.md`에 새 `AG-YYYYMMDD-NN`을 예약해. 같은 checkout에 동시 쓰기 금지. 이전 AG-20261227-02는 예약 해제된 작업이야. 남은 코드와 테스트가 있는지 먼저 검색하고 중복 구현하지 마.
- 미커밋·미추적 변경을 모두 보존해. reset, clean, stash, checkout --, git add ., 커밋·푸시·배포·서버 재시작·실결제·실제 광고 시청 금지. 원본 Unity Editor를 실행하거나 저장하지 마.
- **CDX-20261227-02에서 확정한 호두나무 상품 패널 `MerchantPanel`, 청록 구매 버튼 `MerchantBuy`, 녹색 광고 버튼 `MerchantAd`, 얇은 황동 구분선, 9슬라이스, 글꼴·문구·크기·배치와 상품 그림을 유지해.** 예전 단색 스타일이나 화려한 금장으로 되돌리지 마. 상품 패널·버튼에 광택, 점멸, 금색 테두리, 새 장식을 추가하지 마. `Shop_VSlice.unity`, 상점 생성기, 원본 PNG와 임포트 설정은 그대로 두고 런타임에서 연결해.
- 수량 선택·취소·뒤로가기, 구매 중 잠금, 가격 검증과 자동 복구, 한·영 표시, 광고 일일 한도·잔여 횟수와 쿨다운 제거를 그대로 유지해. 상단 수량은 일반팩만, 개봉 버튼 숫자 배지는 희귀도 포함 전체 미개봉 팩만 표시해. 0개면 배지를 숨기고 보유 시 금색 테두리를 추가하지 마. 서버·DB·경제 규칙·요일 던전·시작 화면·튜토리얼 동작은 바꾸지 마.

## 1. 배경 광원

- `Assets/Project333/Runtime/Presentation/Shop/ShopSceneController.VisualTheme.cs`의 `BackgroundLightsImage`와 `Project333/UI/Shop/ShopBackgroundLights`를 재사용해. 배경 그림은 고정하고 등불과 촛불 영역만 작은 폭으로 천천히 불규칙하게 일렁이도록 해. 동시에 같은 밝기로 깜빡이지 않도록 위상과 속도를 달리해. 화면 전체 밝기나 UI 색을 흔들지 마.
- 반복적으로 시각 트리를 만들거나, 공용 머티리얼·원본 리소스를 변경하지 마. 필요한 경우 상점 전용 인스턴스만 쓰고 해제해. 이미지가 누락된 경우에도 기존 구매와 화면 표시가 정상이어야 해.

## 2. 서버 확정 시점에만 연출 연결

- 작업 중심은 `ShopSceneController`의 partial 파일이야. 기존 `Update`, `OnDisable`, `OnDestroy`에서 전용 메서드를 호출해. 같은 메시지 메서드를 중복 선언하지 마. `AccountWalletView.GeneralPackIcon`은 이미 있어. 티켓과 별 아이콘은 기존 `_ticketIcon`, `_stardustIcon`의 읽기 전용 접근자가 필요할 때만 추가해. 지갑 레이아웃 자체를 수정하지 마.
- `ConfirmOrder`, `TryPurchase`, 탭, 광고 표시 시작, SDK의 보상 콜백만으로 재생하지 마. 구매는 현재 요청·계정·세션·서버 확인과 기존 상태 반영이 끝난 다음 성공 응답의 값으로만 연출해. `EndRequest`가 UI를 갱신하므로 갱신된 목적지가 배치된 뒤 좌표를 구해.
- 티켓은 `ShopSceneController.cs`의 `PurchaseTickets`에서 `ApplyPurchaseTicketResponse` 후 `ResolvedTicketCount`만큼 `TicketArtworkImage`에서 상단 티켓으로 이동해.
- 일반팩은 `PurchasePacks`의 `IsInventoryPurchase` 성공 분기에서 `ResolvedPackCount`만큼 `CardPackArtworkImage`에서 상단 **일반팩 아이콘**으로 이동해. 개봉 버튼이나 수량 배지는 도착점으로 쓰지 마. 과거 즉시 개봉 영수증은 제외해.
- 별의 조각은 `ShopSceneController.Stardust.cs`의 `PurchaseStardust`에서 `ApplyPurchaseStardustResponse` 후 `ResolvedStardustCount`만큼 `StardustArtworkImage`에서 상단 노란 별의 조각으로 이동해.
- 광고는 `RewardedTicketController.cs`에서 이 상점 방문 중 직접 표시한 시도의 ID를 추적해. 표시 실패 시 지우고 `HandleAdResolved`에서 현재 상점·서버·계정·세션·시도 ID가 모두 일치하며 서버가 `granted`로 확정하고 실제 지급량이 양수일 때만 `RewardedArtworkImage`에서 상단 티켓으로 이동해. 앱이 광고 화면에서 정상 복귀하는 경우를 놓치지 마. 이전 방문의 미지급 건이 뒤늦게 복구되면 잔액 동기화만 유지해.
- 구매 요청 ID·광고 시도 ID별로 한 번만 재생해. 거절, 실패, 취소, 보류, 중복 콜백, 복원, 언어 전환, UI 새로고침, 시작 화면 광고, 튜토리얼에서는 재생 금지. 기존 서버 확정 경로 외에 수량·보유 재화·요청 키를 변경하지 마.

## 3. 움직임과 수명 관리

- 상품 이미지 중심에서 작은 아이콘이 나타나 상단 대상 이미지의 **실제 중심**까지 부드러운 포물선으로 이동해. 피벗을 중심으로 간주하지 마. 서로 다른 Canvas의 좌표를 연출 레이어의 로컬 좌표로 변환해. 해상도별 하드코딩 금지.
- 1개 구매는 아이콘 1개, 복수 구매는 최대 3개만 약간씩 시차를 둬. 실제 획득량은 전체 연출에 `+N` 한 번만 표시해. 차감되는 골드는 날리지 마. 전체 길이는 약 0.6~0.9초로 맞추고 도착 시 해당 아이콘만 작게 강조한 뒤 원래 스케일로 복원해.
- 입력을 가로채지 않게 설정하고 수량 선택창·설정·오류창 아래에서만 그려. 연출 때문에 기존 버튼을 잠그거나 결제 응답을 지연시키지 마. 빠른 연속 구매, 화면 이탈, 비활성화·파괴, 계정·세션·서버 변경 때 남은 아이콘과 확대 상태를 정리해. 새 상점 화면에 이전 연출이 나타나면 안 돼. 60fps 기준 소수의 아이콘과 라벨을 재사용하고 매 프레임 할당, 리소스 로드, 강제 레이아웃 갱신을 피해야 해.

## 4. 검증과 보고

- 수정 파일과 메타만 `C:\After333Validation`에 동기화하고 그 사본에서만 Unity 배치 테스트와 GPU 캡처를 진행해. `ShopCardPackIntegrationTests`, `ShopEditableLayoutTests`, `AccountWalletViewTests`, `CardPackOpeningSceneTests`, `RewardedTicketStatusTests`, `RewardedAdServiceRegistryTests`, `TutorialRuntimeIsolationTests`와 연출 전용 검사를 포함해.
- 모의 결과로 단건·다건·최대 허용 수량, 광고 지급·거절·복구, 같은 ID 중복, 빠른 연속 구매, 이탈 및 계정 전환을 검사해. 실제 지급과 화면 표시의 중복 여부도 확인해. 한·영, 4:3·16:9·20:9에서 정지 화면과 출발·이동·도착 후 상태를 비교하고 배경만 움직이는 장면도 확인해.
- 검토 기준 시점에 `CardPackOpeningSceneTests.ShopScene_WalletStaysLeftOfOpenCardPacksButton_EvenAfterHeaderLayoutUpdate`는 저장 씬·테스트의 오른쪽 여백 130과 런타임 150 차이로 실패했어. 착수 전 다시 확인해. 기존 실패와 신규 회귀를 구분하고, 이번 연출 작업에서 임의로 버튼 위치나 테스트 기대값을 바꾸지 마. 이동 좌표는 실제 상단 아이콘 위치를 사용해.
- `git diff --check`, 신규 파일의 `.meta` 및 검증 사본 일치를 확인해. 기존 상점 씬 공백 경고는 별도로 표시해. `PROGRESS.md`에 구현·격리 검증·미검증을 나눠 기록하고 예약을 해제해. 변경 파일, 테스트 결과, 캡처 경로, 미확인 사항을 한국어로 보고해.
