# Antigravity를 위한 최근 개발 인계

갱신: **2026-12-09 KST**. 사용자가 10-24에 공통 에이전트 문서를 요청한 뒤 진행한 개발을 현재 소스 기준으로 묶었다. 이전 채팅이나 다른 에이전트 메모리 없이 읽을 수 있는 시작점이다. 작업 규칙은 [AGENTS.md](../AGENTS.md)(Claude Code는 [CLAUDE.md](../CLAUDE.md) 경유), 전체 기능·우선순위는 [PROGRESS.md](../PROGRESS.md)가 기준이다. 이 문서가 새 기능 구현·배포 지시는 아니다.

## 처음 읽는 순서

1. `C:/Project_333`를 연다. `Documents/New project`는 옛 프로토타입이다.
2. 루트 `AGENTS.md`(Claude Code는 `CLAUDE.md` 포함) → `PROGRESS.md` → [작업 선호·보류 사항](conversation_decisions.md#작업-선호와-보류-사항--이어서-작업할-때-먼저-읽기) → 이 문서를 읽는다.
3. `git branch --show-current`, `git log -1 --oneline`, `git status --short`, `git diff --stat`, `git worktree list`로 실제 checkout을 확인한다. 현재 작업 기준 커밋은 `main`의 **85ab1ec**(2026-11-08, `캡스톤디자인전시회.ver`)이며 이후 11-09~12-04 작업의 미커밋 변경이 있다. 과거 기록의 `41641a3`(10-26)과 `99b4c50`(10-24)은 당시 시점 기준이다.
4. 최초 인계 시점(10-26) 기준 미커밋 자산 2건은 과거 기록이며, 현재 checkout에는 그 이후 누적된 사용자·에이전트 미커밋 변경이 있으므로 항상 실제 `git status --short`를 다시 확인하고 기존 변경을 보존한다.
5. 새 작업 범위를 PROGRESS 예약표(`AG-`/`CDX-`/`CC-YYYYMMDD-NN`)에 남긴 뒤 해당 기능 문서·소스·테스트만 읽는다. 같은 checkout은 한 번에 한 에이전트만 쓴다. 여러 도구가 병렬로 구현하려면 [협업 절차](agent_collaboration.md)를 따라 별도 worktree를 준비한다. 등록된 과거 detached worktree를 새 활성 프로젝트로 추정하거나 정리하지 않는다.

Unity **6000.3.12f1**, uGUI, 서버 ASP.NET Core/.NET8, PostgreSQL18, HTTP/WSS 서버 권위 구조는 그대로다. 새 도구가 `AGENTS.md`를 자동으로 읽었다고 가정하지 말고 읽은 파일과 적용할 규칙을 첫 응답에서 확인한다.

## 2026-12-19 전투 표시 손질 · 다음 후보 (`CC-20261219-17`·`-18`, 소스 완료·격리 검증·앱 재빌드 필요)

- **버려진 드로우 카드(`-17`)**: 손패가 가득 차 버려지는 카드를 내 것도 상대 것처럼 화면 중앙 위쪽(세로 0.66)에 표시한다. "내 턴" 표시에 가려지던 문제를 고쳤다. 카드는 30% 크게(293×390) 보이고, 동시에 뜨면 나란히 놓는다. 코드: `Hand/HandFullDiscardView.cs`.
- **스탯 막대 정렬(`-18`)**: 소환물 스탯 막대가 손패 카드 위에 그려지던 문제를 고쳤다. 정렬 값 4950→1150(`TileTextView.OccupantStatSortingOrder`). 소환물(250)·상대 카드 공개(1000)보다 위, 손패(1200 이상)보다 아래다. 공격·마법 효과(4905~4910)는 이제 스탯 막대 위에 그려진다.
- **다음 후보(분석만, 2026-12-19)**:
  1. 상대 자원 칸이 내 쪽(왼쪽 위)에 있다. 상대 보드·덱이 있는 오른쪽으로 옮기거나 "상대" 표시를 붙인다.
  2. 자원을 쓸 때 "-N" 표시. 얻을 때만 `ResourceGainIndicatorTracker`로 "+N"이 보인다.
  3. 손패가 가득 찼을 때 미리 경고.
  4. 전열·후열 칸 구분 표시.
  5. 상대가 이번 판에 쓴 카드 목록.
  6. 빨강·초록 색에만 의존하는 표시를 보완.
  7. 전투 성능.
     - 0단계 측정: 에디터 프레임당 할당·Canvas 시간, 실기기 Profiler.
     - 1단계: `TileTextView`가 매 프레임 `hp.ToString()`·공격력 글자·`StyleTile` 문자열을 새로 만드는 낭비를 없앤다.
     - 2·3단계(바뀔 때만 갱신, Canvas 묶기)는 측정 뒤에 정한다.
     - 사용자가 0·1단계를 Gemini에 맡길 예정이다.

## 2026-12-19 상대 의도 표시(하스스톤식) · 빨간 화살표 · 대상 없는 마법 사용법 (`CC-20261219-08`~`-16`, 소스 완료·격리 검증·운영 서버 미배포)

- **1단계, 서버 AI 전투(앱만)**: AI 카드 사용 전 상대 손패 뒷면이 0.25초 올라오고, 대상 있는 마법이면 뒷면에서 그 칸으로 빨간 화살표가 0.35초 나온 뒤 기존 가운데 공개가 이어진다. 공격은 공격 유닛에서 대상으로 화살표 0.35초 후 공격한다. 소환 칸 표시는 사용자 요청으로 껐다(`-10`). 서버의 AI 연출 시간 추정(`Program.EstimateServerAiPresentationDelay`, `AiActionTiming.CalculateTelegraphSeconds`)에 같은 시간을 더한다. 코드: `BattleBootstrapper.OpponentIntent.cs`, `OpponentTelegraphRules.cs`.
- **2단계, 사람 대 사람(서버+앱, `-11`)**:
  - 새 WebSocket 메시지 `OpponentIntent`(`MessageType` 7)를 쓴다. 표시 전용이고 명령 순번과 별개다.
  - JoinMatch의 `SupportsOpponentIntent`로 새 앱에만 중계한다. 서버는 보내는 모든 메시지에 `SupportsOpponentIntent=true`를 붙이고, 앱은 그걸 받은 연결에서만 보낸다(`-12`). 옛 서버에 보내면 생기던 `invalid_json` 오류창을 막는다.
  - 서버(`BattleSession.OpponentIntent.cs`)의 처리: 손패 카드를 자리 번호로 바꾼다. 화살표는 트랩도 대상 없는 마법도 아닌 마법만 붙인다. 화살표는 행동하는 쪽 Main 턴에만, 손패 올라옴과 살펴보기는 양쪽 턴 모두 받는다(`-14`). 플레이어당 초당 약 10개로 제한하고, 저장·로그·오류 응답은 없다.
  - 앱(`BattlePlayerInputController.LiveIntent.cs`, `BattleBootstrapper.LiveIntent.cs`)은 바뀐 것만 0.15초 간격 이하로 보낸다. 대상 마법의 화살표는 합법 대상과 상관없이 손가락 아래 칸을 따라가서, 단일 대상과 범위 마법을 구별할 수 없다(`-15`).
  - 보는 쪽 표시: 뒷면 올라옴(거리 26, 배율 1.07, `-13`), 빨간 화살표, 살펴보기 그림자(최대 3초). 상대 행동·턴 변경·전투 종료·재접속에서 지운다.
- **화살표 디자인(`-09`)**: `DragAttackArrowView`와 새 `ArrowRibbonGraphic`. 곡선을 따라 이어진 띠(그림자·어두운 외곽선·빨간 몸통·대상 쪽으로 흐르는 주황 화살표 무늬), 외곽선·하이라이트 있는 화살촉, 출발점 고리, 유효 대상 위 회전 조준경. 내 공격 드래그와 상대 의도 화살표가 공통으로 쓴다.
- **대상 없는 마법 사용법(`-15`·`-16`)**: EMP·지진·메테오·섬광탄도 보조배터리처럼 위로 끌어서만 쓴다. 입력의 "적 필드 전체" 예외를 없애서 적 칸이 빨갛게 되지 않는다. 부트스트래퍼의 칸 지정 사용 API는 그대로다.
- **검증**:
  - AiChecks: `--opponent-intent-only` 12/12, `--ai-telegraph-estimate-only` 7/7, 서버 빌드 오류 0.
  - 격리 Unity 관련 묶음: 64/64, 207/207 등.
  - `HandDrawPresentationTests.BatchDrawLeavesDeckBackFlipsAndArrivesInInteractiveHand`는 Play 진입 첫 프레임이 느리면 실패하는 타이밍 민감 테스트다. 재실행하면 통과한다.
- **미확인·남은 일**:
  - 두 기기 실제 대전, 실기기 확인, 운영 서버 재배포(사람 대 사람 표시와 잠수 규칙·AI 미리보기 시간 보정), 앱 재빌드.
  - 2단계 범위 밖: 액티브 능력 대상 고르기, 탭으로만 고른 소환물, 멀리건 교체 표시.

## 2026-12-19 보유 카드: 카드 그림 미리 불러오기 · 정렬 카드 ID (`CC-20261219-01`·`-02`·`-05`, 소스 완료·격리 검증·미커밋)

- 카드 그림: 시작 화면이 `CardArtworkWarmup.Begin()`으로 모든 카드 그림을 뒤에서 한 장씩 불러 캐시한다(`CC-20261219-05`). 보유 카드는 첫 페이지 전에 탭의 모든 그림을 확인(`EnsureGridArtworkLoaded`, 대부분 캐시 조회)하고 페이지 넘김 때는 불러오지 않는다. 페이지별 불러오기(`-02`)는 넘김이 끊겨 보여 사용자 요청으로 되돌렸다.
- 정렬 동순위는 카드 ID(언어 무관). 상세: `docs/owned_cards_ui.md` 끝.

## 2026-12-18 게임 이름 After333 → 33OR3 (`CC-20261218-03`, 소스 완료·격리 검증·미커밋·미배포)

- 공개 이름은 **33OR3**(숫자 33 + 영문 O·R + 숫자 3). 화면 문구·빌드 표시·서버 표시 이름·웹 원본·현행 문서·`productName`·시작 화면 로고·카드팩 6종 그림을 바꿨다. `After333*` 코드 이름·PlayerPrefs 키·도메인·패키지 ID·서비스·로그 접두어·과거 기록은 그대로다(규칙: `AGENTS.md` §1).
- 시작 배경 로고·카드팩 그림을 다시 만들 때는 이전 생성기나 원본을 덮어쓰지 말 것. 카드팩 희귀도 5장은 `CardPackStates.png`에서 `Tools/Art/GenerateRarityCardPacks.py`로 만든다. 상세·남긴 곳·사용자 작업: [PROGRESS](../PROGRESS.md) 같은 날짜 항목.

## 2026-12-18 에디터에도 프레임 설정 적용 · Play 모드 테스트 프레임 대기 (`CC-20261218-09`~`-12`, 소스 완료·격리 검증·미커밋)

- `After333DisplaySettings.Apply()`가 이제 에디터 Play 모드에서도 `targetFrameRate`(기본 60)를 설정한다. 아래 `-08` 항목의 '에디터 미적용'은 바뀌었다.
- 프레임 제한이 있으면 EditMode UnityTest의 `yield return null`(에디터 틱)이 실제 게임 프레임을 보장하지 않는다. Play 모드 안에서 프레임을 기다릴 때는 **`yield return PlayerLoopFrames.Next()`**(`Tests/EditMode/PlayerLoopFrames.cs`)를 쓴다. 기존 21개 테스트 파일은 교체 완료; 새 Play 모드 테스트도 이 도우미를 쓸 것.

## 2026-12-18 60프레임 설정 · 멀리건 미리보기 (`CC-20261218-08`, 소스 완료·격리 검증·미커밋)

- `Settings/After333DisplaySettings.cs`: 앱 시작 때 `targetFrameRate`를 30/60으로 맞춘다. **에디터에서는 적용하지 않는다**(Play 모드 테스트 타이밍이 어긋남). 설정 화면 진동 줄 오른쪽의 `프레임` 버튼.
- `BattleMulliganOverlayPresenter.AttachCardHoldPreview`: 멀리건 카드 길게 누르기 → 손패와 같은 미리보기.

## 2026-12-18 전투 칸 방어력 아이콘 (`CC-20261218-15`, 소스 완료·격리 검증·미커밋)

- 스탯 바 위 띠(`CC-20261218-06`)는 취소·삭제됐다. 지금은 `TileTextView.DefenseIcons.cs`가 스탯 바 안 하트 왼쪽에 방패 아이콘만 둔다(`docs/stat_bar_authoring.md`). `BindStatBar`가 `ApplyStatBarLayout` 전에 `RefreshDefenseIconState(occupant)`를 부른다.

## 2026-12-18 (취소됨) 전투 칸 방어력 띠 (`CC-20261218-06`)

- 아래는 취소된 이전 구현의 기록이다. `TileTextView.DefenseStrip.cs`: `BindStatBar`가 끝에서 `RefreshDefenseStrip(occupant)`를 불렀다. 값은 공용 `Effective*Defense`를 그대로 쓰므로 방어력을 바꾸는 새 효과는 표시 코드를 고칠 필요가 없다. 크기는 Inspector `Defense Strip`.

## 2026-12-18 버려진 드로우 카드 공개 · 째깍 소리 · 진동 (`CC-20261218-05`, 소스 완료·격리 검증·미커밋·서버 미배포)

- 손패가 가득 찬 드로우는 공용 `BattleState.DiscardedDrawEvents`에 기록(드로우 목록 `CardDrawEvents`와 분리). 서버가 이벤트 `CardDiscarded(24)`와 전투기록 `HandFullDiscarded(50)`로 바꾸며, 양쪽 공개라 `ProjectCombatLogForViewer`에 가림 분기를 넣지 않는다. 회귀: `AiChecks --hand-full-discard-only`.
- 2026-12-19 변경(`CC-20261219-17`): 내 카드도 상대 카드와 같은 화면 중앙 위쪽(세로 0.66)에 표시하고, 카드를 30% 크게(293×390) 보여 준다. "내 턴" 표시에 가려지던 문제를 고쳤다.
- 앱 연출 `Hand/HandFullDiscardView.cs`, 째깍 소리 `BattleBootstrapper.TurnTimerTick.cs` + `BattleScreenPresenter.PlayTurnTimerTick`, 진동 `Settings/After333Haptics.cs`·`After333HapticsSettings.cs`.

## 2026-12-18 전투: 안 되는 행동 안내 · 개발용 오류 문구 (`CC-20261218-04`, 소스 완료·격리 검증·미커밋·서버 변경 없음)

- 이유 판정은 `BattleActionBlockReasons.DescribeOccupant`(표시 전용, 판정 서비스와 별개), 입력 잠금 이유는 `BattleBootstrapper.DescribeBlockedInput`, 알림과 1.5초 반복 방지는 `BattlePlayerInputController.BlockedFeedback.cs`의 `ShowActionBlockedReason`. 새 안내를 더할 때는 이 함수를 거친다(튜토리얼 전투 자동 제외).
- 전투 접속 오류 문구는 `ui_{ko,en}.json`의 `error.battle_*`. 이미 진행 중인 전투는 자동 복귀하므로 재접속 안내 문구를 다시 넣지 않는다.

## 2026-12-18 덱 빌딩 선택 강조 · 요일 던전 표시 (`CC-20261218-02`, 소스 완료·격리 검증·미커밋·서버 변경 없음)

- `DraftOverlayPresenter.PickHighlight.cs`: 화면에 있던 덱에 카드가 정확히 1장 늘었을 때만 그 줄을 강조·스크롤한다(`RefreshDeckList`에서 판정, 튜토리얼 제외). 강조 자체는 `DeckListColumnsView.HighlightCard`.
- `DraftOverlayPresenter.ModeBadge.cs`: `SetModeBadge(제목, 설명)`. 요일 던전 모드의 `RefreshDailyDeckBuildingBadge`만 호출한다. 런타임 생성이라 씬에 저장되지 않는다.

## 2026-12-12 전투 재접속 버튼 제거 → 자동 복귀 (`CC-20261212-05`, 소스 완료·격리 EditMode 검증·미커밋·서버 변경 없음·새 앱 미배포)

- 규칙: 시작 화면의 '전투 재접속' 버튼 없음. 서버가 진행 중인 전투(사람·AI·런·골드 던전)나 `reserved` 골드 던전을 알려 주면 시작·덱·덱 빌딩·보유 카드·상점 어디서든 안내('진행 중인 전투로 복귀합니다…', 0.4초) 뒤 자동으로 전투 씬으로 간다. 화면의 요청(구매·강화·카드 선택·리롤·덱 저장·보상·포기·매칭·로그인 처리) 중에는 끝난 뒤 이동. 상세: [battle_modes.md](battle_modes.md#전투-자동-복귀-2026-12-12-cc-20261212-05).
- 구조: `Presentation/Online/BattleAutoReturnCoordinator`(AccountSessionGuard처럼 `RuntimeInitializeOnLoadMethod`로 설치되는 DontDestroyOnLoad 하나) → 등록된 화면(`IBattleAutoReturnHost`)이 있을 때만 `/battle/reconnect-status`를 4초마다(진입·로그인·앱 복귀 땐 즉시, 이때만 `/ai-challenge/status`도) 조회. 덱 화면(`Draft_VSlice`)은 기존 3초 조회 결과를 `DraftSceneController.TryStartBattleAutoReturn` → `BattleAutoReturnCoordinator.TryStart`로 넘기고 코디네이터는 그 화면에서 따로 조회하지 않음. 판정·예약은 `BattleAutoReturnRules`(기존 `DraftRunSessionState.QueueBattleReconnect`/`QueueAiChallengeBattleStart` 재사용), 반복 제한은 `BattleAutoReturnAttempts`(계정·match별 10초 간격·연속 3번, 실제 전투 씬 로드 때만 집계, `OnlineBattleConnectionTester` 첫 StateView에서 초기화).
- 시작 화면: 버튼 필드·생성·남은 시간 카운트다운·`ReconnectPvpBattleFromUi`·`RefreshPvpReconnectStatusAsync` 삭제. 계정 갱신 끝에 `RequestBattleAutoReturnCheck()`. 저장된 씬의 `CenterPanel/ButtonLayout/ReconnectPvpButton`은 `RemoveLegacyReconnectButton`이 실행 때 삭제하고 Editor에서는 씬을 변경 표시 → **사용자가 GameStart 씬을 열어 저장해야 파일에서 빠짐**. Editor 메뉴 `Match Reconnect Button To Pixel Menu` 삭제.
- 튜토리얼: 3단계 재접속 대사를 자동 복귀 설명으로 바꾸고 전투 버튼의 '재접속 (70초)' 예시 라벨을 없앰(`ConfigureTutorialPractice`의 `showReconnectExample` 인자 삭제).
- 덱 화면 전투 버튼의 '전투 재접속 (N초)'/'전투 이어하기' 라벨과 수동 재접속 경로(`RefreshBattleReconnectBeforeLaunchAsync`, 재접속 매칭)도 사용자 요청으로 삭제. 복귀할 전투가 있는 동안 '전투'·골드 던전 버튼은 비활성. 서버·DB·DTO 변경 없음.
- 검증: 격리 Unity EditMode(`C:\After333Validation`, 이번 변경 파일만 복사·대조) 관련 39개 클래스 448/450 PASS(`TestResults\cc1205_autoreturn.xml`) — 실패 2건 `TutorialCombatBattleTests.ActualCombat…`(기대 23)·`AttemptBuildingMove…`는 12-11 `cc1107_full.xml` 등 이전 실행에서도 같은 메시지로 실패하던 기존 문제. 코디네이터 마지막 수정 뒤 재실행 9개 클래스 162/162 PASS(`cc1205_autoreturn2.xml`, 새 `BattleAutoReturnTests` 40개 포함). 서버 변경이 없어 서버 빌드·격리 DB 검사는 하지 않음. Play 화면·실기기(앱 종료 후 재실행·기기 교체)·씬 저장 결과는 미확인.

## 2026-12-12 덱 빌딩 후보 리롤 (`CC-20261212-01`, 소스 완료·격리 검증·미커밋·운영 서버 배포 `Lightsail_20261212_004534`(사용자 보고)·새 앱 미배포)

- 규칙: 런당 3회, 무료, 첫 전설 후보 포함, 버린 카드 재등장 가능. 상세·API는 [draft_rules.md](draft_rules.md#offer-reroll-2026-12-12-cc-20261212-01).
- 서버: `RunStartService.RerollAuthoritativeDraftOfferAsync`(행 잠금 → 같은 `RequestId`면 Replayed → 픽 번호·사용 횟수 대조 → 한도 → 새 후보 저장), `POST /runs/reroll-draft-offer`, `ServerDraftOfferGenerator.CreateRerollOfferFromSavedPicks`(리롤 번호를 시드 입력에 추가, 0이면 기존과 같음). 공용 상수 `Domain/Draft/DraftRerollRules`(서버 링크). 마이그레이션 `0030_draft_offer_rerolls`(`draft_runs.draft_rerolls_used`, `draft_run_rerolls`). 시작·상태·선택 응답에 `DraftRerollsUsed`/`DraftRerollLimit`.
- 클라이언트: `ServerRunClient.RerollDraftOfferAsync`, `AccountSessionState.ApplyRerollDraftOfferResponse`, `DraftSceneController.RerollDraftOffer`(`IDraftOfferRerollHost`; 실패 시 재전송 없이 `/runs/draft-state`로 복구), 버튼은 `DraftOverlayPresenter.Reroll.cs`(런타임 생성·저장 안 함, 튜토리얼·로딩·오류·완성 때 숨김, 0이면 회색 비활성). 덱 패널의 `DeckScrollHint`는 `ApplyDeckBuildingLayoutV2`가 제거(씬을 열면 반영, 사용자가 저장). 아이콘 `Resources/Project333/UI/DeckBuildingRerollIcon.png`(32×32 도트 ×4, 생성기 `Tools/Art/GenerateDeckBuildingRerollIcon.ps1`, 덮어쓰기는 `-Force`만).
- 배포 순서: 서버(0030) 먼저 배포해도 구버전 앱은 영향 없음. 새 앱 + 구버전 서버면 버튼이 `리롤 0/3` 비활성.

## 2026-12-11 강화 증가량 누적 +1/+2/+3 체계 (`CC-20261211-07`, 소스 완료·격리 검증·미커밋·서버 미배포)

- 현재 강화 표는 [meta_rules.md](meta_rules.md#card-upgrade-costs). 코드는 `CardLevelStatRules`(유닛·건물)와 `SpellUpgradeRules.GetLevelBonus`(마법·트랩) 두 곳뿐이며, AI(`AiUpgradeLevelPolicy`)·서버·표시가 모두 이를 쓴다.
- `card_details.md`·`battle_rules.md`·지진/메테오/파이어월 연출 문서의 카드별 Lv.1–3 수치는 2026-12-12에 새 표로 다시 계산했다(`CC-20261212-03`).
- 손패 수치는 클라이언트가 레벨로 계산하므로 서버만 배포하면 구버전 앱에 옛 수치가 보인다.

## 2026-12-10 커밋 정리·푸시·운영 배포 (`CC-20261210-11`, 운영 배포 완료)

- HEAD `c3eee06e` 푸시(100MB 넘는 미참조 TMP 폰트 에셋 2개·`__pycache__`를 커밋에서 빼고 `.gitignore` 추가). 운영 `Lightsail_20261210_202407`(같은 커밋) 배포, 마이그레이션 `0029_account_nicknames` 적용, 엔드포인트 스모크 테스트 통과. 기존 계정 이름이 `모험가`로 바뀌었으며 `PROJECT333_REQUIRE_NICKNAME`은 새 클라이언트 배포 후 켠다.

## 2026-12-11 상대 카드 표시 시점 분리 · 소환 금색 테두리 · PvP 턴 타이머 보정 (`CC-20261211-05`, 소스 완료·격리 검증·미커밋·서버 미배포)

- 상대 카드 결과 시점: 그 카드 공개가 나타나기 시작한 뒤 소환물 0초(+그림 로드, 최대 3초), 마법 1초. `-04`의 0.7초 단일 대기는 대체. 공개 대기열은 그대로(끊지 않음), 공개 대기 자체는 제한 없음.
- 금색 테두리 `PlayCombatLogLocatePulse`: 2초·sin² 2회 깜빡임, 전투기록 터치와 소환 표시 공용. 소환 표시는 상대 쪽 새 소환물에만(`SummonLocatePulseObserver`가 내 보드는 기록만 하고 표시 안 함, 최종 사용자 결정). 새 소환물은 `SummonLocatePulseObserver`(BattleScreenPresenter.Present에서 RuntimeId 비교)가 `QueueSummonLocatePulse`로 예약 → 유닛이 실제로 그려지는 순간 재생. 첫 온라인 화면·재접속은 `SuppressSummonLocatePulsesForNextState`, 튜토리얼 리셋은 `ResetSummonLocatePulses`.
- 서버: `PvpPresentationBacklog`(소환·트랩 2, 마법 3, 공격 1.2, 이동 0.3초 누적, 실제 시간만큼 감소, 최대 10초) → PvP 턴 종료·시간 초과 시 다음 마감 연장. 서버 AI 전투는 기존 추정 유지(긴 마법 약 1초 차이 수용). 운영 반영은 서버 배포 필요.

## 2026-12-11 상대 카드 공개 먼저 · 안 읽힌 유닛 숨김 (`CC-20261211-04`, 소스 완료·격리 검증·미커밋)

- 사용자 정정: 그림이 안 읽힌 소환물은 카드 그림으로 대신하지 않고 다 읽힌 뒤 보여 준다. 상대 카드는 하스스톤처럼 공개 먼저, 잠시 뒤 소환·마법.
- `TileTextView`: Play에서 미준비 유닛은 몸체·HP/ATK 막대·상태 VFX 숨김(`IsHiddenUntilBoardVisualLoads`), 로드 완료 시 `Refresh()`. (`CC-20261211-03`의 "카드 그림 대체"는 폐기.)
- `OnlineBattleConnectionTester.ProcessPresentationQueue`: 상대 `CardPlayed`/`SpellCast` 묶음은 공개를 먼저 시작(`TryBeginOpponentCardRevealLead` → `BattleBootstrapper.QueueOpponentPlayedCardReveals`가 공개 번호표 반환), `HasOpponentRevealLeadElapsed`(자기 공개가 `_opponentPlayedCardLeadSeconds`=0.7초 보였는지)와 `AreOpponentPlayedBoardVisualsReady`가 참일 때까지(최대 8초) 결과 보류. `PlayOnlineBattleEventAnimations(…, opponentRevealsAlreadyQueued)`로 중복 공개 방지. 서버 AI 대기 시간은 `AiActionPacing`에 연출 시간으로 합산.
- 서버는 바꾸지 않음: PvP에서 상대 카드당 최대 약 0.7초 화면 지연이 서버 턴 타이머 보정 추정에 없음.

## 2026-12-11 카드 전장 그림 분리 (`CC-20261211-03`, 소스·데이터 완료·격리 검증·미커밋)

- 카드 에셋 72개(유닛 60·건물 10·firebolt·master)의 `_boardSprite`/`_boardAnimatorController` 직접 참조를 비우고(각 2줄 텍스트 수정, 다른 YAML 변화 없음), 같은 참조를 `Resources/Project333/BoardVisuals/<CardId>.asset`(`CardBoardVisualAsset`) 72개로 옮겼다. 그림 PNG·`.anim`·`.controller`와 GUID는 그대로.
- 읽기: `CardBoardVisualLibrary`(Resources, 카드 ID). `CardDefinitionAsset.BoardSprite/BoardAnimatorController`는 같은 이름으로 즉시 로드(에디터·보유 카드 상세·도구). 전투 타일(`TileTextView`)은 Play에서 `TryGetLoadedBoardVisuals` → 없으면 백그라운드 요청, 그동안 카드 그림, 완료 시 같은 카드일 때만 다시 그림. 미리 로드: 마스터(`BattleBootstrapper.Awake`), 내 손패(`BattleScreenPresenter.Present`), 상대 공개 카드(`QueueOpponentPlayedCardReveals`). 유닛 씬(전투·보유 카드·튜토리얼) 언로드 때 해제.
- 편집: 카드 Inspector의 Board Visual 칸(`CardDefinitionAssetEditor`)이 BoardVisuals 파일을 읽고 쓴다. 저장된 카드에 `ConfigureBoardVisualsForTests`를 부르는 도구·`Tools/Art` 스크립트도 자동으로 BoardVisuals에 저장. 메뉴 **Tools > Project333 > Data > Board Visuals** (Report / Move, 배치 `RunFromCommandLine [-dryRun]`). 문서: `unit_animation_authoring.md`, `card_authoring_checklist.md` §8, AGENTS 소환물 규칙.
- 측정(격리 사본, 같은 프로브, Unity Total Operation Time): 첫 드래프트 진입 3.48초 → 0.44초. 전투 밖에서 상주하던 유닛 시트 327장·Animator 71개 → 0. 전투 씬 0.94 → 1.25초(이전엔 드래프트에서 미리 읽힌 시트 재사용; 전투 씬 자체가 남은 오브젝트로 Unicorn·GaebangChief·Kraken·ArmoredVehicle·Cerberus·A-111 시트를 직접 참조 — 사용자 씬 내용이라 미수정).
- 검증: 전체 EditMode 4766개 중 4732 통과. 실패 34개 중 이번 변경 원인 6개(첫 프레임 애니메이션을 가정한 Trap·ReactiveArmour·Meteor 테스트)는 `BoardAnimationControllerTestUtility.CatalogWithBoardVisualsLoaded()`로 수정 후 통과. 나머지 27개는 변경 전 카드 파일로 돌려도 똑같이 실패(기존 문제), 2개는 전체 실행 순서에서만 실패. 새 `CardBoardVisualAssetTests`(7)·`BattleTileBoardVisualLoadingTests`(카드 그림 → 애니메이션 전환 관찰) 통과. 실기기·실제 PvP 전투 화면 미확인.

## 2026-12-11 카드 카탈로그 상주 (`CC-20261211-02`, 소스 완료·격리 측정·미커밋)

- 카탈로그를 참조하는 씬(드래프트·덱 빌딩·보유 카드·전투·튜토리얼)은 모든 유닛 애니메이션 시트를 함께 읽는다. 시작 화면·상점에서 해제됐다가 매번 다시 읽던 것을 `Presentation/Cards/CardCatalogResidency.cs`로 상주시켜, 첫 진입 이후 0.3~0.4초로 줄였다. 카드 에셋이 애니메이션을 직접 참조하는 구조 자체는 그대로(첫 진입은 여전히 수 초).

## 2026-12-10 덱 빌딩 화면 개선 · 씬 진입 로딩 가림막 (`CC-20261210-04`, 소스 완료·격리 검증·미커밋)

- 덱 빌딩: 한국어 문구·오류(`AccountErrorContext.DeckBuilding`), 진입 시 오버레이 로딩 상태(`DraftOverlayPresenter.ShowLoading`), `BottomRule`·`DeckBuildingFooter` 제거 + 안내 문구는 헤더 상태 줄, 제시 카드 아래 강화 별(런타임·저장 안 함), 덱 패널 구성 요약(런타임), 덱 목록 낮은 비용 순, 씬 전체 NeoDunggeunmo, 설정 `포기` 표시. 레이아웃 변경은 `DraftOverlayPresenter.DeckBuilding.cs`의 `ApplyDeckBuildingLayoutV2`가 Play와 편집 모드(씬을 열 때) 모두 적용하고, 편집 모드에서는 바뀐 경우에만 씬을 dirty로 표시한다(자동 저장 없음).
- 씬 이동 "불러오는 중" 화면은 사용자 정정으로 모두 제거(공용 SceneLoadingCover 삭제). 드래프트 씬은 시작 화면에서 `/me` 재조회 후 이동(`LoadSceneAfterRunRefreshAsync`), 덱 빌딩은 서버 응답 전 글자 없는 빈 틀로 개발용 패널만 가림.

## 2026-12-10 시작 화면 프로필 창 · 미사용 TMP 폰트 이동 (`CC-20261210-02`, 소스 완료·격리 검증 완료·미커밋)

- 계정 패널 탭 → 프로필 창(닉네임, `#플레이어 코드` + 오른쪽 복사 아이콘, 현재 런). `AccountProfileView.cs`·`GameStartSceneController.Profile.cs`, 뒤로가기는 `GlobalSettingsMenuController`. 런타임 생성이라 씬 변화 없음.
- 참조 없는 139.6MB TMP 폰트 에셋을 `Resources/Project333/UI/` → `Art/Fonts/`로 이동(GUID 유지). Resources에 20MB 넘는 `.asset`이 다시 생기면 `GameStartProfileTests.Resources_HoldNoOversizedFontAtlas`가 실패한다.

## 2026-12-10 닉네임 필수 · 고유 플레이어 코드 (`CC-20261210-01`, 소스 완료·격리 검증 완료·미커밋/미배포)

- 동작: 로그인 → 약관 동의 → 닉네임 창(필수, 닫기 없음) → 메인. 기존 계정도 다음 접속 때 정한다. 중복 허용, 2~10자 한글·영문·숫자, 금칙어 차단, 설정 메뉴 `닉네임 변경`은 30일에 한 번. 계정 패널 `닉네임 #CODE`. 전투 화면 상대 닉네임은 2차 보류.
- 수정 위치: 규칙 `Application/Accounts/NicknameRules.cs`(서버 링크), 서버 `0029_account_nicknames.sql`·`Auth/GuestAuthService.Nickname.cs`·`Program.cs`(`GET /account/profile`, `POST /account/nickname`, 런/골드 던전 시작 차단은 `PROJECT333_REQUIRE_NICKNAME`, 기본 꺼짐)·선물 도구 코드 검색, 앱 `NicknameSetupView.cs`·`GameStartSceneController.Nickname.cs`·설정 메뉴·`AccountErrorMessages`, 처리방침 웹 문구.
- 주의: 마이그레이션이 미설정 계정의 `display_name`을 `모험가`로 바꾼다(예전 Google 이름 제거). 서버 차단은 새 앱 배포 뒤에 켠다. 상세: [닉네임](account_nickname.md).

## 2026-12-10 광역 카드 대비 분산 배치 롤백 · AI 작업 ID 재번호 (`CC-20261210-09`, 소스 완료·격리 검증 완료·미커밋/미배포)

- 사용자 요청으로 `CC-20261210-07`의 광역 분산 배치(`SpreadAgainstAreaCards`, `AreaClusterPenalty`, 먼 빈 타일 소환 후보)를 제거하고 기존 `PublicAoESpreadPenalty`로 복귀. 상대 관통 인식은 유지. AI 테스트 440/440.
- 같은 날 다른 세션이 `CC-20261210-01~05`를 써서 이 세션의 AI 작업을 `-06`(생산 소환물 안전 배치)·`-07`(관통 인식)·`-08`(생산 소환물 보호 우선순위)로 재번호했다.

## 2026-12-10 AI 생산 소환물 보호 우선순위 (`CC-20261210-08`, 소스 완료·격리 검증 완료·미커밋/미배포)

- 보호 우선순위를 카드 비용 순위에서 턴당 생산 가치 → 골드/손패 필요 자원 → 낮은 체력 순으로 바꾸고(`PrioritizeProducersByOutput`), 원자력 발전소 같은 파괴 시 폭발은 상대·AI 손해 차이로 지킬지 정한다. 더 중요한 생산물로 보호자를 옮기는 이동을 막던 상한을 이 경우만 풀었다.
- 객잔 → 상단 보호 이동 재현·해결. 공정 측정 49.1%(악화 없음). 상세: [PvE AI](pve_ai.md), [PROGRESS](../PROGRESS.md).

## 2026-12-10 AI 상대 관통 인식 · 광역 카드 대비 분산 배치 (`CC-20261210-07`, 분산 배치는 `CC-20261210-09`에서 롤백, 소스 완료·격리 검증 완료·미커밋/미배포)

- 같은 열 두 칸 중 한쪽이 상대 관통 공격을 받으면 반대쪽이 죽는 손해를 평가에 넣고, 그 위험을 없애는 이동을 후보로 만든다(`AccountForEnemyPiercing`). 상대가 낼 수 있는 광역 카드 범위에 여러 소환물이 몰리면 가볍게 감점하고, 가장 먼 빈 타일을 소환 후보로 낸다(`SpreadAgainstAreaCards`).
- 유니콘 장면: 마스터가 물러나 제자와 다른 열. 광역 장면: 소환 두 장 간격 2열. 공정 측정 51.6%·51.0%. 상세: [PvE AI](pve_ai.md), [PROGRESS](../PROGRESS.md).

## 2026-12-10 AI 생산 소환물 안전 배치 (`CC-20261210-06`, 소스 완료·격리 검증 완료·미커밋/미배포)

- 이번 턴 소환한 생산 소환물(아직 생산 전)이 상대 공개 공격자들의 다음 턴 피해로 파괴되면 소재·생산·엄호 가치를 0으로 본다(`DiscountExposedFreshProducers`). 엘프 장로 앞 마나의 샘 소환 → 턴 종료로 바뀌고, 위협을 먼저 없앨 수 있으면 처치 후 소환한다.
- 공정 측정 49.7%(악화 없음). 상세: [PvE AI](pve_ai.md), [PROGRESS](../PROGRESS.md).

## 2026-12-10 AI 반격 불가 → 근접 공격 조합 · 은신 살수 (`CC-20261209-08`, 소스 완료·격리 검증 완료·미커밋/미배포)

- 근접 공격과 반격은 동시 처리라 살수가 처치해도 반격에 같이 죽을 수 있다. 행동 생성기가 [반격 불가 주문(점혈·빙결 수류탄·섬광탄·EMP), 그 대상 근접 공격] 두 명령 행동을 추가하고(`CounterDisableMeleeCombos`), 평가가 은신 중인 살수·살문주에 공격력만큼 가치를 더한다(`ValueHiddenRehidingAssassins`).
- 바쁜 턴에서도 "점혈 → 처치 → 재은신", 일반 근접도 "기절 → 처치·생존". 공정 측정 49.7%·51.1%(악화 없음). 상세: [PvE AI](pve_ai.md), [PROGRESS](../PROGRESS.md).

## 2026-12-09 AI 숨은 트랩 추론 (`CC-20261209-07`, 소스 완료·격리 검증 완료·미커밋/미배포)

- 상대 숨은 트랩을 공개 자원(발동 가능 비용)·문명 신호로 추론하고, 발동 조건에 맞는 행동이 무사히 지나가면 그 후보를 지운다(`AiTrapRiskModel`, 스위치 `InferHiddenTrapRisk`). 탐색은 각 후보에 처음 걸리는 행동에 기대 손해를 매겨, 잃어도 되는 유닛으로 먼저 확인하고 강한 유닛은 그 뒤에 쓴다(공격·소환 모두).
- 사용자 예시 재현: 아처 → 탱크 → 골렘(반응 장갑 소모). 공정 측정 50.8%(악화 없음). 자기 시한폭탄 반대 방향 할인은 46.9%·효과 없음으로 제외. 상세: [PvE AI](pve_ai.md), [PROGRESS](../PROGRESS.md).

## 2026-12-09 AI 시한폭탄 회피 (`CC-20261209-06`, 소스 완료·격리 검증 완료·미커밋/미배포)

- 상대 시한폭탄이 AI가 다시 행동하기 전에 터지면, 그 피해로 확실히 파괴될 AI 소환물은 소재·생산·엄호 가치를 0으로 본다(`AiPositionEvaluator`, 스위치 `DiscountTimedBombDoomedOccupants`). 상단 소환 → 마스터 전열 엄호로 이어지던 실전 실수를 막고, 살아남는 소환물·쓸모 있는 주문·보드 킬 방어 소환은 그대로 고른다.
- 공정 측정 51.2%(CI 48.3~54.1%, 악화 없음). 확인 시나리오는 `AiChecks --timed-bomb-only`. 상세: [PvE AI](pve_ai.md), [PROGRESS](../PROGRESS.md).

## 2026-12-09 AI 운영 탐색 계측 · `PositionKey` 재사용 · 킬각/빔 버그 수정 2건 (`CC-20261209-05`, 소스 완료·격리 검증 완료·미커밋/미배포)

- **운영 계측**: 서버 AI 전투가 끝나면 `[ai-telemetry]` 한 줄(결정 수·캐시·시뮬레이션·깊이·결정 시간 avg/p95/max·예산 소진·턴 상한·킬각·미평가 응수 후보)을 남긴다(`AiSearchTelemetry`, `BattleSession.LogServerAiTelemetryOnce`). 배포 후 2 vCPU 운영에서 탐색 예산이 실제로 묶이는지 이 로그로 판단한다.
- **속도**: `PositionKey` 노드당 3회 → 1회. 후보 결정 평균 −8.6%, p95 −10.6%, 승률 무회귀(67.0% → 67.6% vs Legacy).
- **채택(스위치 기본 켜짐, Legacy 설정은 끔)**: `DepthAwareLethalSolver`(킬각 솔버 재방문 깊이 버그 + 숨은 트랩 시 약한 공격자 선두) 49.2%, `ClassifyDeepBeamByParentState`(`DiverseBeam` 깊은 수 직전 보드 분류) 52.1%.
- **측정 후 제거**: 2-Ply 안전 리프(49.9%), 저체력 손패 위협 페널티(47.0%). 구현은 공유 노트에 보관.
- **최종**: vs 2단계 전 49.7%(변화 없음), vs Legacy 65.8%. 학습형 멀리건으로 바꾸면 vs Legacy 71.2%(+5.4%p, Gen 29 단독 A/B는 50.2%) → 재검토는 사용자 결정. 상세: [PvE AI](pve_ai.md), [PROGRESS](../PROGRESS.md).

## 2026-12-09 AI 측정 도구 정상화 · 공정 기준 수치 · 멀리건 휴리스틱 복귀 · 탐색 수정 3건 (`CC-20261209-04`, 소스 완료·격리 검증 완료·커밋 `d139c0ff`(푸시 완료)·**운영 배포 완료 `Lightsail_20261209_174501`(17:47 KST)**)

- **측정 도구**: 벤치마크·트레이너 아레나·멀리건 A/B를 듀플리케이트 쌍(덱·셔플·좌석·선공·강화 레벨 고정, AI만 교대)과 42덱 균등 순회로 바꿨다. 강화 Lv.1~3 대칭 혼합, 미완료 = 무승부(HP 차 40 판정 제거), 쌍 단위 95% 신뢰구간, 동일 연산량 비교군 추가. 리그 덱 방향의 짝홀 교란과 미러 좌석 탐색기의 Lv.0 시뮬레이션도 고쳤다. 상세: [PvE AI](pve_ai.md)의 같은 작업 ID 절.
- **공정 기준 수치 (Gen 29, 1,008판)**: vs Legacy 3-Beam 설정 71.4%(CI 68.6~74.2%), vs 동일 연산량 휴리스틱 63.4%(CI 60.6~66.3%).
- **멀리건**: 사전 등록 A/B에서 학습형 50.2%(CI 47.8~52.6%, 1,502판) → 사용자 결정대로 서버 AI 기본값을 휴리스틱으로 되돌렸다(`BattleSession.cs`).
- **정합성**: `AiNeuralValueModel.TryGetDefault` 경쟁 상태, `AiConcurrencyGate` 대기 수 계산, `ConstrainWith` 응수 가중치 상한, 비마스킹 무누출 테스트. `Gate.Wait()` 비동기화는 남은 과제.
- **탐색 수정 3건 (`AiDecisionService.cs`, 각 스위치 기본 켜짐)**: ① 위기 시 마스터 보호 이동을 2-Ply 응수 평가 앞쪽에 배치(52.6%), ② 후퇴한 마스터의 같은 경로 내 전열 재노출 차단(51.0%), ③ 턴 누적 상한을 킬각 솔버 뒤로 옮기고 결정 예산에 비례(50.0%). 모두 앞 단계 대비 악화 없음으로 채택. 최종 vs 이전 직접 비교 50.5%(CI 47.6~53.4%): 측정 가능한 강도 변화 없음(정합성 수정·단순화).
- **사용자 결정 반영**: 2-Ply 응수 층의 마스터 HP 구간 적분은 정식 예외(행동 평가는 단일 구간 유지), [대화 결정](conversation_decisions.md)에 기록.

## 2026-12-09 골드던전 실전 포렌식 및 AI 긴급 마스터 보호·2-Ply 구간 보정 (`AG-20261209-02`, 소스 완료·격리 검증 완료·커밋 `d139c0ff`(푸시 완료)·**운영 배포 완료 `Lightsail_20261209_174501`**)

- **실전 제보 분석 (`challenge-ab565146e73d4452a51ad00cbaef4f7d`, `pve-theme-machine-07`)**: 골드던전은 `challenge-<hex>` 문자열 ID를 사용해 `uuid` 전용인 `pvp_battle_snapshots`/`pvp_battle_command_log`에는 보드 스냅샷이 남지 않으며 `ai_challenge_attempts`와 `journalctl` 이벤트 로그로 확인. `오크 대족장`(70 HP, 물방 10, 불굴)이 탱크(60) 1타로 20 HP가 된 상태에서 불굴이 살아 있어 단독 2타 처치가 불가했고, 동시에 전열 100 HP 마스터 대피 이동이 `AiMovementPolicy`(후열 생산자 잠금·건물/원거리/<20 HP 방패 거부)·`AiOpponentReplyEvaluator`(80 HP 경계 넘는 피해를 단일 1.2 구간으로 과소평가)·`AiDecisionService`(탐색 내 마스터 이중 이동 오염 및 불굴 2타 빔 밀림)로 인해 차단된 것을 재현·수정했다.
- **수정 파일**: `AiMovementPolicy.cs` (`IsMasterSurvivalEmergency` / `IsEmergencyMasterProtectionMove` + 건물 방패 허용), `AiActionGenerator.cs` (긴급 마스터 보호 이동 우선순위 95), `AiOpponentReplyEvaluator.cs` (`EvaluatePiecewiseOwnMasterReplyLoss` 구간별 적분), `AiDecisionService.cs` (위기 시 Top-K 보호 이동 슬롯·`"Move:MasterSave"`·`"Attack:Endure"` 빔 버킷·`MovedToCoordInSearchPath` 이중 이동 차단), `AiPhaseOneOverhaulTests.cs` (신규 회귀 테스트 2건).
- **검증**: 격리 Unity EditMode **425/425 PASS** (`editmode_ag20261209_02e.xml`), 서버 Release 빌드 오류 0, `git diff --check` 경고 0, `--ai-benchmark-only` vs 구 3-Beam 68.3% / vs Phase-1 65.0%, `--replay-losses` Suite D 36.1%(+8.3%p), `--loss-audit` Cohort 1 72.5%.

## 2026-12-09 약관·만 14세 동의 서버 기록, 계정 삭제, 웹 페이지 초안 (`CC-20261209-02`, 소스 완료·격리 검증 완료·**운영 배포 완료 `Lightsail_20261209_121920`(12:21 KST, 마이그레이션 0028)**·웹 미게시·앱 재빌드 필요)

- 로그인 창 동의(약관·개인정보 처리방침 링크 → after333.com, 만 14세)는 필수이고 `/auth/google`에 함께 보내 서버 `account_consents`에 기록한다. 기존 계정·버전 상승 시 같은 창의 약관 동의 모드가 메뉴를 막는다(구서버 404는 무시). 자동 Google 로그인은 기기 동의 뒤에만.
- 설정 메뉴 `계정 삭제` → `POST /account/delete`(확인 단어 `DELETE`, 진행 중 전투 거부, 즉시 익명화·ledger 기록). 성공 후 자동 Google 로그인 억제.
- 새 마이그레이션 `0028`. 약관 버전·주소는 `PROJECT333_TERMS_VERSION` 등 환경변수. 웹 페이지 초안 `Web/after333.com/`(Cloudflare Pages 게시 예정, 자리표시자 교체 필요). 상세: `docs/legal_consent_and_account_deletion.md`.
- 검증: 격리 DB `-AccountLegalOnly` 4개 그룹 PASS, EditMode 175/175 PASS. 배포 전 전체 격리 DB 136개+재시작 복구 PASS, 서버 측 사전 덤프 `Live_20261209T031807Z_M0mS5F`, 공개 엔드포인트·`Legal`·새 API 응답 확인. 직전 릴리스 `Lightsail_20261209_104727` 롤백용 보존.

## 2026-12-09 앱 로그인 Google 전용 (`CC-20261209-01`, 소스 완료·격리 검증 완료·실기기 미확인)

- 사용자 결정으로 앱에서 Game ID 가입·로그인을 완전히 제거했다. 로그인 창(`AccountLoginGateView`)은 Google 버튼만 있고, 옛 씬에 저장된 Game ID 입력란·버튼은 자동 제거된다(패널 760×380 1회 재배치). 기존 Game ID 전용 계정은 앱에서 접속할 수 없다(연결·이전 기능 없음, 사용자 수용).
- 서버 `/auth/register`·`/auth/login`과 `GameIdRegistrationRules.cs`(서버 링크)는 격리 검사 도구용으로 유지한다. 새 클라 코드에서 Game ID 경로를 되살리지 않는다. 다른 SNS 추가는 보류 항목.
- `LastLoginMethodStore`(CC-20261208-08)는 삭제했다. 검증: 관련 EditMode 168/168 PASS.

## 2026-12-08 시작 화면 추가 개선 (`CC-20261208-08`, 소스 완료·격리 검증·서버 미배포·실기기 미확인, 씬 전환 페이드 롤백)

- **씬 전환 페이드**: 한 번 적용했다가 사용자 요청으로 롤백했다(`SceneTransition` 없음). 메뉴 씬 이동은 기존처럼 `SceneManager.LoadScene`을 바로 호출한다.
- **지난 로그인 방법**: `Application/Accounts/LastLoginMethodStore`(PlayerPrefs, Game ID 문자열만). 성공한 로그인에서만 기록하고 `AccountLoginGateView.SetLastLoginHint`가 버튼 강조·`(최근)`·빈 Game ID 칸 채우기를 한다.
- **서버 공지**: 서버 `Notices/ServerNoticeProvider`가 공지 파일(`PROJECT333_NOTICE_FILE` 또는 실행 폴더 `server_notice.json`)을 `/server/status`의 `Notice`로 내려준다. 클라는 `StartNoticeCache`에 기억해 시작 화면 띠(`StartNoticeBanner`, 정렬 29996)와 연결 실패 화면에 쓴다. **운영 적용에는 서버 배포가 필요하다**(미배포). 운영 절차는 `lightsail_operations.md`.
- **배경 연출(시험)**: `StartBackgroundAmbience` — 사용자 요청으로 포털·폭포는 빼고 왼쪽 숲(7)·오른쪽 정원(6)의 금색 반딧불만(불투명 픽셀, 글로우 없음). 사용자가 보고 별로면 롤백하기로 함: Inspector `Enable Background Ambience` 끄기 또는 파일·호출 제거.
- **검증**: 격리 EditMode 관련 15개 클래스 193/193 PASS, 서버 빌드 오류 0, 로컬 서버로 공지 필드 확인. Play·실기기·배포 미확인.

## 2026-12-08 시작 화면 UI/UX 개선 (`CC-20261208-07`, 소스 완료·격리 검증 완료·실기기 미확인)

- **범위(사용자 선택)**: 시작 화면 분석 추천 중 1·3·4·5·7·14·15·16번. 2·6·8·9·10·11·12·18번은 이번에 제외, 13번(구버전 업데이트 요구)은 정식 출시 전 별도 진행으로 보류, 17번(미사용 배경 후보)은 사용자가 이미지를 다른 저장소로 옮김.
- **저장된 로그인 보존(1)**: `AccountHttpException`(`Application/Accounts/AccountHttpException.cs`)이 HTTP 상태·오류 코드를 담고, 메시지 문자열은 예전과 같다. `GuestAuthClient`·`ServerRunClient`가 이 예외를 던진다. `AccountRequestFailure.IsTransient`(연결 실패·시간 초과·408/429/5xx)이면 시작 화면 복원이 access/refresh token을 지우지 않고 `EnterServerUnreachable`로 5·10·20·30초 자동 재시도한다(앱 복귀 시 즉시). 401/403 등 서버가 거절한 경우만 기존처럼 지운다. 수동 '다시 시도' 버튼은 없다.
- **오류 문구(3)**: `Presentation/AccountErrorMessages.cs`가 서버 오류 코드(`invalid_credentials`, `game_id_taken`, `invalid_refresh_token` 등)와 연결 상태를 한국어로 바꾼다. 로그인·회원가입·Google·런 시작·복원에 사용하며 원본 HTTP/JSON·설정 이름은 Debug 로그에만 남긴다.
- **시작 연결 화면(5)**: `StartConnectionOverlay`(런타임 생성, 로그인 창과 같은 정렬 29995)는 **저장된 로그인이 있는데 서버에 연결할 수 없을 때만** '서버에 연결할 수 없습니다 + N초 후 자동 재연결'을 보여 준다. 처음에 넣었던 '서버에 연결하는 중…' 창은 다른 씬에서 돌아올 때마다 떠서 사용자 결정으로 제거했다(평상시 계정 확인은 예전처럼 아무 창 없음). 저장된 로그인이 없으면 로그인 창을 유지하고 상태 문구와 Google 버튼(`서버 연결 대기 중`)으로 원인을 알리며 공개 `/server/status`만 다시 확인한다(토큰 복원·자동 Google 로그인 없음). 연결 대기 중에는 시작·상점·보유 카드·재접속 버튼과 지갑 숫자(`-`)를 막는다.
- **계정 패널(4)**: 좌상단 패널은 `표시 이름` + `진행 중인 런 · N승 N패` / `덱 구성 진행 중` / `지난 런 N승 N패 · 보상 대기` / `진행 중인 런 없음`. 서버·DB·카드·버전 진단 줄은 `_showDevelopmentSmokePanel`을 켰을 때만 붙는다.
- **배경(7)**: `CoverImageMeshEffect`가 배경 RectTransform(전체 화면·세이프 에어리어 고정)은 그대로 두고 UV만 잘라 비율을 유지한다. 사용자 결정: 20:9처럼 넓은 화면은 **위쪽(로고·성)은 자르지 않고 아래만** 자르고, 4:3처럼 좁은 화면은 좌우를 고르게 자른다. 런타임·튜토리얼 연습에서만 추가하며 씬 파일은 바꾸지 않았다.
- **뒤로가기(14)**: 시작 화면에서 선물함이 열려 있으면 Android 뒤로가기/ESC가 선물함을 먼저 닫는다(`GiftInboxController.IsOpen`, `GlobalSettingsMenuController.HandleSceneBackNavigation`).
- **지갑(15)**: 모든 씬 지갑 숫자에 천 단위 구분(`N0`). 시작 화면 지갑은 `WalletShortcut`으로 탭하면 상점(상점 버튼이 활성일 때만), 0.4초 길게 누르는 동안 `게임 티켓 N장 · 골드 N` 안내를 보여 주고 떼면 숨긴다.
- **초기화·폰트(16)**: Awake/OnEnable의 같은 초기화를 `InitializeStartUi` 한 번으로 합쳤다. OS 폰트(`ResolveRuntimeFont`)는 한 인스턴스를 캐시하고 계정 패널 글꼴은 비어 있을 때만 지정한다. 편집 모드 검증은 실제로 오브젝트·스프라이트·글꼴이 바뀐 경우에만 씬을 수정됨으로 표시한다. 이미 씬에 내장된 기존 폰트 복사본 40개는 그대로다(폰트 통일은 8번, 이번 제외).
- **검증**: 격리 EditMode 관련 14개 클래스 188/188 PASS(기존 튜토리얼 정렬 테스트 1건은 2026-10-22 결정에 맞게 수정, PROGRESS 같은 ID 참고). Play·실기기 미확인.

## 2026-12-08 로봇 합체 카드 완전 삭제 (`CC-20261208-03`, 소스 완료·격리 검증 완료·운영 미배포)

- **결정**: 사용자 요청으로 `RobotFusion`(로봇 합체, 드래프트·보상·실사용 이력 없음)을 밸런스 이유로 완전히 삭제했다. `RobotFactory`(로봇 공장)는 별개 카드로 남는다.
- **삭제·수정 위치**: `cards.json` 항목, `RobotFusionRules.cs`·`PendingRobotFusionState.cs`(+meta), `BattleState`의 대기 상태, `SpellService`·`BattleCommandProcessor`의 시작·확정 경로, `CastScriptedSpellCommand`의 다중 대상 생성자, `ClientBattleCommandMessage.SelectedTargetCoords`(클라이언트·서버), `BattleStateViewDto`의 `HasPendingRobotFusion`/`PendingRobotFusionOwnerId`/`PendingRobotFusionCardId`, 서버 `BattleSession`의 합체 이벤트·전투기록·저장 스냅샷(`BattleSessionPendingRobotFusionSnapshot`), `BattleBootstrapper`·`BattlePlayerInputController`의 재료 선택 UI 흐름, 에디터 화면 생성기, 카드 검증기, 관련 테스트(`RobotFusionSpellTests` 삭제)와 현행 문서.
- **호환성**: 전투 이벤트 `RobotFusionResolved=15`·`OccupantAbsorbed=16`, 전투기록 `RobotFusion=25` 값은 폐기 주석으로 남기고 재사용하지 않는다. 저장된 옛 스냅샷의 `PendingRobotFusion` JSON 필드는 역직렬화에서 무시된다. `Battle_VSlice.unity`의 비활성 `RobotFusionSelectionCanvas` 오브젝트는 씬을 직접 고치지 않아 남아 있으며(스크립트 참조 필드는 제거) Unity에서 지워도 된다. 액티브 버튼 라벨 글꼴은 합체 버튼 글꼴을 빌리던 방식을 없애고 공통 한글 글꼴 해석(에디터 NotoSansKR-Bold, 빌드 OS 한글 글꼴)을 쓴다.
- **검증**: `PvpServer`·`AiChecks`·`AiTrainer`·`RunAuthorityChecks`·`LoadChecks` 빌드 오류 0, `AiChecks` `--unit-races-only`·`--combat-log-previews-only`·`--pve-ai-decks-only`·`--active-effects-only`·`--status-tooltips-only`·`--hero-only`·`--opening-gold-only` PASS, `C:\After333Validation` EditMode 관련 24개 스위트 554/556(실패 2건 `SpellCardUsePresentationTests`는 12-01·12-03에도 같은 기존 실패). 반영 시 서버·클라이언트를 함께 재배포해야 한다.

## 2026-12-06 ~ 2026-12-09 운영 배포 · AI 전·후반부 개편 · 고정 덱 42종 · 전술 보강 요약

- **운영 서버 최신 배포 (`2026-12-09 10:48 KST`, `AG-20261209-01`, 운영 배포 완료)**: 커밋 `806a3eaa` 기준으로 격리 DB 검사(`RunIsolatedRunAuthorityChecks.ps1` 132개 검사+재시작 복구 PASS) 후 Lightsail `/opt/after333/releases/Lightsail_20261209_104727` 전환·기동 완료(직전 `Lightsail_20261205_012915` 보존). `cards.json`(`cards=118`), `pve_ai_decks.json`(42덱), `ai_value_model.json`(**Gen 29**, `46,000`판, `valAcc 77.7%`, 학습형 멀리건 헤드 포함), 마이그레이션 `0027` 로드 및 `TestServerEndpoint.ps1`(`https://api.after333.com` `/health`·`/server/status`·`wss:///battle`) **PASS**. 클라이언트(Android/Windows)는 사용자 재빌드 필요.

- **AI 3단계 패키지 F — 학습형 신경망 멀리건 헤드(`48→48→1`) · Gen 28 포렌식 전술 3건 · Gen 29 승격 (`AG-20261208-15`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - **학습형 멀리건(`AiNeuralValueModel`, `AiMulliganPolicy`, `BattleSession`)**: AI 자신의 오프닝 5장 부분집합 + 잔여 28장 덱 분포만 사용하는 48차원 추출기·`48→48→1` 멀리건 MLP 헤드(구 모델 하위호환)로 전체 $2^5=32$개 조합을 `< 0.05ms`에 평가(휴리스틱 합의 프라이어 `0.12`). 서버 실전(`BattleSession`)·트레이너(30% 탐험 + `0.65×승패 + 0.35×초반 V` 타깃)·검증기(`--mulligan-ab-only`) 연동.
  - **포렌식 전술 3건(`AiMovementPolicy`, `AiPositionEvaluator`)**: 전열 노출 마스터 후퇴/스왑 후보 생성, 다음 턴 확정 마스터 직접 킬각 피니셔(`RedDragon`/`Meteor`/`Nuclear`/`WhitePhosphorusGrenade`/`FireSpear`) `+45~+55` 유보 가드, `Turn>=22` 순수 램프 하한 `0.35→0.15` 보정.
  - **검증(Gen 29, `393.8 KB`, `184/44/48`차원, Gen 28 29.5만 샘플 가치·정책망 + 학습형 멀리건 헤드 결합)**: Unity EditMode **423/423 PASS**, 3개 `.NET` 빌드 오류 0, 회귀 5종 PASS, `git diff --check` 경고 0. **`--mulligan-ab-only` 분기 손패 `52.0%`(77-71)**, **비대칭 440판 `69.8%`(307-133 역대 최고, 학습형 멀리건 단독 `+12승`)**, **구 AI 280판 `72.9%`(204-76 역대 최고)**, **`--loss-audit` Cohort 1 `74.2%`(89-31 역대 최고)**, **Suite A `75.0%`·Suite B `65.0%`·Suite C `70.0%`**, **42덱 504판 `StdDev 13.0%`(기계 `40.3%`, 불법 명령 0건)**, **`--real-meta-audit` `32.7%`(역대 최고)**. [상세](pve_ai.md#ai-3단계-패키지-f--학습형-신경망-멀리건-헤드48481--gen-28-포렌식-전술-3건--gen-29-승격-2026-12-08-ag-20261208-15).
- **수정 42덱 4차 반영 & 3계층 혼합 8,000판 League 자가대국 Gen 28 승격 (`AG-20261208-14`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - **42덱 동기화·진단**: 사용자 편집 `docs/pve_ai_deck_drafts.md`(39개 덱 수정, 드로우 엔진 보강·불발 트랩 정리, `욕망의 항아리` 3건→`욕망의 단지`)을 `pve_ai_decks.json`·`pve_ai_deck_drafts.json`에 반영(`--pve-ai-decks-only` PASS). `--real-meta-audit`를 336판(덱당 8판·전체 42덱 순위)으로 확장해 42덱 수정 단독 효과(`25.9%→31.8%`, 50%+ 덱 `0→10개`) 확인.
  - **Gen 24→28 재학습·승격**: 수정 42덱 + AI 전술 수정 4건 기준으로 55/25/20 3계층 혼합 **5세대×1,600판 = 8,000판**(`32.6분`, Gen 23 웜스타트, League Pool Gen 4·9·13·18·23+) 학습 → **Gen 28**(`ai_value_model.json`, **372.9 KB**, `184/44`차원, 누적 44,400판, **`valMSE 0.2661`·`valSignAcc 77.7%` 역대 최고**, 정적 `160/65 dyn=OFF` 유지) 승격.
  - **검증(동일 수정 42덱 기준 Gen 23 대비)**: Unity EditMode **421/421 PASS**, 3개 `.NET` 빌드 오류 0, 회귀 5종 PASS, `git diff --check` 경고 0. **비대칭 기준 상대 440판 `64.8%→68.0%`(+3.2%p)**, **`--loss-audit` Cohort 1 `64.2%→73.3%`(88-32 역대 최고)**, **`--ai-benchmark-only` vs 구 AI `65.8%→69.2%`(카탈로그 `61.1%→68.1%`, 턴당 `39.85ms`) · vs Phase-1 `68.3%`(카탈로그 `70.8%`, 턴당 `31.05ms`)**, **`--replay-losses` Suite D `30.6%→44.4%`(+13.8%p)**, 42덱 504판 기계 `37.0%→38.9%`(불법 명령 0건). [상세](pve_ai.md#수정-42덱-반영--3계층-혼합-8000판-league-자가대국-gen-28-재학습-2026-12-08-ag-20261208-14).
- **Suite D 정밀 진단(`--real-meta-audit`) & AI 전술/멀리건 4건 개선 (`AG-20261208-13`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - **진단·수정(42덱·Gen 23 무변경)**: `--real-meta-audit`(168판)로 고정 42덱의 구 희귀도 할당제 유산(`C:10/R:8/Unq:4`, 판당 ~4장 전개 격차)과 코드 전술 결함 4건을 분리하고, 사용자 결정에 따라 42덱은 유지한 채 AI 전술/멀리건 4건(`AiActionGenerator` 드로우 엔진 제거 최우선, `AiPositionEvaluator` 실제 비용 `RedDragon 10`/`Blue·GreenDragon 9`/`Meteor 7` + 무림 `Qi` 피니셔 조건부 1턴 절약 + `Turn>=17`/`만년설삼` 램프 감가, `AiMulliganPolicy` 반응형 중후반 트랩 오프닝 교체)을 적용.
  - **검증**: Unity EditMode **421/421 PASS**, 3개 `.NET` 빌드 오류 0, `git diff --check` 경고 0. **`--ai-benchmark-only` vs 구 3-Beam `66.7%→72.5%`(87-33 역대 최고, 카탈로그 `72.2%`·신규 `72.9%`) · vs Phase-1 `66.7%`(합산 `69.6%` 역대 최고)**, **Suite B `75.0%`(역대 최고)**, **`--loss-audit` 기계 `35.2%→42.6%`(+7.4%p, `trapUnAff/g` -47%/-36%, `drain/g 0.00`)**, **`--real-meta-audit` `LateRamp(T16+)` -41.0%**. [상세](pve_ai.md#suite-d-정밀-진단--real-meta-audit-및-ai-전술멀리건-4건-개선-2026-12-08-ag-20261208-13).
- **AI 2단계 패키지 E — 3계층 혼합 드래프트(55/25/20) · 184차원 공개 위협 모델 · Gen 23 (`AG-20261208-12`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - **E1/E2(184차원·공개 위협·페이즈 블렌드 A/B)**: `AiStateFeatureExtractor` `176→184`차원 확장(`[176..183]` 시한폭탄+원전 연쇄·공개 무림 `Gu`/과학 `Nuclear`/판타지 `Meteor` 위협·유동 자원 격차·트랩 방어 커버리지·페이즈 긴박도, 비공개 정보 완전 배제, `LegacyFeatureCount176` 하위호환), `AiPositionEvaluator.PublicCivilizationHandThreatPenalty` 추가(`ownMasterExposureHp`·`Hand.Count==0` 계약 보존), `UseDynamicPhaseNeuralBlend` 구현 후 실측 A/B에서 정적 `160/65 (dyn=OFF)`가 전 대결 압승(vs Gen 18 `54%` vs `44%`, Suite A `77.5%` vs `62.5%`)해 기본값 확정.
  - **E3(3계층 혼합 드래프트 8,000판 재학습)**: `DraftDeckPool.cs`·`--player-decks` 신설 — 고정 42덱 **55%** + `DraftRarityWeights(66/20/10/4%)` 3지선다 시뮬레이션 드래프트 **25%** + 운영 DB 2026-12-04 KST 이후 `wins>=5` 익명 실유저 18덱(Git 미추적 `TempBuild/player_draft_decks_20261204.json`) **20%**로 8,000판(`32.0분`) 학습 → **Gen 23**(`ai_value_model.json`, **373.6 KB**, 누적 36,400판, `valMSE 0.2754`, `valSignAcc 76.9%`, **`policySignAcc 75.0%` 역대 최고**) 승격.
  - **검증**: Unity EditMode **420/420 PASS**, 3개 `.NET` 빌드 오류 0, 회귀 5종 PASS, `git diff --check` 경고 0. **vs Gen 18 `54.0%`(54-46)**, **`--ai-benchmark-only` vs 구 AI `66.7%`(80-40, 캐시 `42.1%`, median `0.15ms`) · vs 핫픽스 Phase-1 `66.7%`(80-40, +10.0%p)**, **`--replay-losses` Suite A `77.5%`(31-9 역대 최고) · Suite B `70.0%`**, **42덱 504판 `StdDev 11.6%`(69.4s, 불법 명령 0건, 25% 미만 0개)**. [상세](pve_ai.md#ai-2단계-패키지-e--3계층-혼합-드래프트552520--184차원-공개-위협-모델--페이즈-블렌드-ab--gen-23-재학습-2026-12-08-ag-20261208-12).
- **AI 1단계 패배 기보 분석 & 1.5단계 긴급 핫픽스 (`AG-20261208-10`·`11`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - **기보 분석기 (`--replay-losses`)**: 3개 스위트 120판(구 AI·Phase-1·드래프트 33장 덱) 턴별 기보·`V` 급락·탐색 진단(`[ms/sims/d/EX]`) 구축 후 치명 버그 2건(킬각 솔버 35ms vs Depth 1 36.7ms 기아 절벽, 2-Ply 응수 예산 고갈 시 미평가 `EndTurn` 역전)과 전술 맹점 3건(`TimedBomb`+`NuclearPowerPlant` 연쇄 폭발, 트랩 자원 불발, 후반 위기 과잉 램프/장판 재진입) 적출.
  - **핫픽스·검증(기존 Gen 18 모델 유지)**: `AiDecisionService`·`AiLethalSolver`·`AiOpponentReplyEvaluator`·`AiPositionEvaluator`·`AiPhaseOneOverhaulTests` 수정 → Unity EditMode **419/419 PASS**, 3개 `.NET` 빌드 오류 0, `git diff --check` 경고 0. **`--replay-losses` Suite A `60.0%→75.0%`(+15.0%p) · Suite B `60.0%→72.5%`(+12.5%p) · Suite C(드래프트) `60.0%→70.0%`(+10.0%p)** (`TRAP_UNAFFORDABLE` -72.9%, `UNUSED_READY_ATK` -48.6%, `EMPTY_TURN_STARVED` 0건), **`--loss-audit` Cohort 1 `65.8%→70.0%`(84-36 역대 최고)**, **`--ai-benchmark-only` vs 구 AI `62.5%→65.8%`(카탈로그 `69.4%`)**, 42덱 504판 **`StdDev 13.1%→11.7%`(기계 `44.0%`, 불법 명령 0건)**. [상세](pve_ai.md#ai-1단계-패배-기보-분석-및-15단계-긴급-핫픽스-2026-12-08-ag-20261208-10--ag-20261208-11).
- **AI 고도화 패키지 D — Phase-3 176차원 공간 열 특징 · Residual Skip + BCE · 상황 조건부 44차원 Policy · League Self-Play Gen 18 (`AG-20261208-09`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - **Phase-3 모델·특징**: `AiStateFeatureExtractor` **`136→176`차원** 상태(5개 열 `c` vs `4-c` 공간 대치·장판·시너지 30차원 + 거시 10차원)·**`28→44`차원** 상황 조건부 행동 특징 확장, `AiNeuralValueModel` `ResidualScale 0.50` 및 `{88,112,136,176}/{16,28,44}` 하위호환, `NeuralMlpTrainer` `176→128→128[Res 0.5]→1` + `44→48→1` **BCE 손실**(`tanh` 기울기 소실 해소), `SelfPlayGameRunner` **League Self-Play(현 챔피언 70% + 과거 풀 Gen 4/9/13 20% + Phase-1 10%) + 턴별 온도 스케줄 + 42덱 균등 층화** 구현.
  - **재학습·승격**: 5세대×1,600판 = **8,000판**(`29.6분`, Gen 13 웜스타트) 학습 → **Gen 18**(`ai_value_model.json`, **364.6 KB**, 누적 28,400판, **`valSignAcc 77.4%`[+1.7%p, 역대 최고]**, `valMSE 0.2738`, **`policySignAcc 74.2~74.7%`[+1.5%p, 역대 최고]**) 승격(Gen 15→13 55%, Gen 16→15 53%, Gen 18→16 55%).
  - **검증(`160/65` 확정)**: Unity EditMode **420/420 PASS**, 3개 `.NET` 빌드 오류 0, `--opening-gold-only`/`--pve-ai-decks-only` PASS, `git diff --check` 경고 0, 240판 벤치마크 **vs 패키지 C 강화 Phase-1 `69.2%`(83-37, 역대 최고, 캐시 `41.6%`, median `0.14ms`)** · **vs 구 AI `62.5%`(`140/55` `66.7%`[아레나 `75.0%`] · `--loss-audit` Cohort 1 `65.8%`[79-41, +9.1%p])**, 42덱 504판 **전 6테마 `43.5%~54.2%`(격차 10.7%p 역대 최고 균형, 기계 `43.5%` [+6.0%p], 불법 명령 0건)**. [상세](pve_ai.md#ai-고도화-패키지-d--phase-3-176차원-공간-열-특징--residual-skip--bce--상황-조건부-44차원-policy--league-self-play-gen-18-2026-12-08-ag-20261208-09).
- **AI 고도화 패키지 C — 로봇 합체 AI 제거 · `--loss-audit` · 2-Beam 응수 · `PowerPlant`/트랩/시퀀싱 · 콤보 멀리건 (`AG-20261208-08`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - **로봇 합체 AI 제거**: 사용자 결정에 따라 `AiActionGenerator`/`AiMulliganPolicy`/`AiPlanningTests`/`AiChecks`에서 `RobotFusion` AI 행동 전면 제거(카드 자산/규칙은 별도 요청 전까지 유지).
  - **탐색·2-Beam 응수·데이터 기반 교정**: `--loss-audit`로 확인한 `PowerPlant` 골드 0 자가 처벌 버그(`-6.0`)·`SummonTrap` 자원 불발·임시 복제 증발을 교정하고, Depth ≥ 2 `DiverseBeam` 개선 + 전역 Transposition + 2-Beam 상대 응수(상대 `BlueDragon` 조준 이동 포함) + 공개 자원 기반 광역기 분산 + 콤보/커브 멀리건 적용.
  - **검증(기존 Gen 13 유지)**: Unity EditMode **420/420 PASS**, 3개 `.NET` 빌드 오류 0, `--loss-audit` Cohort 1(vs Legacy 120판) `56.7%→64.2%`(+7.5%p, `ppUnused/g -78%`), Cohort 2(기계 108판) `38.0%→42.6%`(+4.6%p), 240판 벤치마크 **vs 구 AI `64.2%`(카탈로그 `66.7%`)** · **vs 강화 Phase-1 `68.3%`**, 42덱 504판 **`StdDev 11.1%`(역대 최저, 기계 `40.7%`)**. [상세](pve_ai.md#ai-고도화-패키지-c--로봇-합체-ai-제거--loss-audit--2-beam-응수--powerplant트랩시퀀싱--콤보-멀리건-2026-12-08-ag-20261208-08).
- **AI 고도화 패키지 B — 136/28차원 특징 · LeakyReLU/Early Stopping · 턴 종료 대칭 증강 · 탐색 증류 대조 정책 · Gen 13 (`AG-20261208-07`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - **B1/B2/B3**: `AiStateFeatureExtractor` **`112→136`차원** 상태(양측 핵심 카드·아키타입 12종 정체성, `[0..111]` 보존)·**`16→28`차원** 행동 특징 확장, `AiNeuralValueModel` `LeakySlope 0.05` 및 `{88,112,136}/{16,28}` 하위호환, `SelfPlayGameRunner` `ResolveTurnStart()` 직후 턴 종료 전용 + 2배 대칭 시점 증강 + 탐색 증류 대조 정책(선택 1 vs 합법 미선택 최대 3), `NeuralMlpTrainer` 정확한 LeakyReLU+Dropout 미분 마스크·Policy 검증 분할·Early Stopping 적용.
  - **재학습·승격·블렌드**: 5세대×1,600판 = **8,000판**(`23.4분`, Gen 9 웜스타트) 학습 → **Gen 13**(`ai_value_model.json`, **233.8 KB**, `136/28`, `leaky=0.05`, 누적 20,400판, `valAcc 75.7%`, `policySignAcc 72.7%`) 승격. 기존 Gen 9 대비 100판 **`55.0%` (55-45)**, 240판 A/B 캘리브레이션으로 평시 블렌드 **`160 / 65`**(중부하 `130/50`, 피크 `95/0`) 확정.
  - **검증**: Unity EditMode **420/420 PASS**, 3개 `.NET` 빌드 오류 0, `--opening-gold-only`/`--pve-ai-decks-only` PASS, `git diff --check` 경고 0, 240판 벤치마크 **vs Phase-1 `71.7%` (86-34, 역대 최고, 카탈로그 `73.6%`, 턴당 `22.03ms`, median `0.13ms`, 캐시 `41.0%`)** · **vs 구 AI `63.3%` (42덱 아레나 `100/45` `68.0%` · `190/75` `75.0%`)**, 42덱 504판 `58.7s`(-38.3%, 불법 명령 0건). [상세](pve_ai.md#ai-고도화-패키지-b--13628차원-특징--leakyreluearly-stopping--턴-종료-대칭-증강--탐색-증류-대조-정책--gen-13-재학습-2026-12-08-ag-20261208-07).
- **AI 고도화 패키지 A — 2-Ply 블런더 방어 · Depth 5/타일 압축/턴 캐시 · 킬각 확장 · 거시 평가 (`AG-20261208-06`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - **A1(2-Ply 블런더 방어)**: `CreatePhaseTwoNeural`/`AiConcurrencyGate` 평시 `OpponentReplyWeight 0.40`·중부하 `0.35`(`Threshold 25.0`) 활성화, `AiOpponentReplyEvaluator` 정확 피해(은신 2배·`AntiAircraftGun` 3배·주문력·방어력) 반영.
  - **A2(탐색 깊이·속도)**: `SelectStrategicPlacementTiles` 타일 압축 + 평시 `MaxDepth 5`(중부하 `4`) + 턴 플랜 캐시 수정(`EndTurn` `-0.25` 누락 해소 및 `ActivateEffectCommand.OccupantRuntimeId` 루트 검증 → 캐시 적중 `~3% → 37.4%`).
  - **A3/A4(킬각·거시 평가)**: `AiLethalSolver`에 `CryoGrenade`/`EMP` 전열 무력화·`Flashbang`·자원 램프·손패 `RedDragon` 킬각 추가; `AiPositionEvaluator`/`AiActionGenerator`에 후반 생산자 감가(`ownMasterExposureHp` 기준)·빅카드 1턴 자원 절약·덱 고갈 피로·`Endure`/`Phoenix` 2타 최적 공격 정렬 반영.
  - **검증(기존 Gen 9 모델 유지)**: Unity EditMode **420/420 PASS**, 3개 `.NET` 빌드 오류 0, 240판 벤치마크 **vs 구 AI `64.2%`(+2.5%p, 신규 `70.8%`, 턴당 `30.27ms`[-40.8%], median `0.39ms`, 캐시 `37.4%`)** · **vs Phase-1 `65.0%`(+4.2%p, 턴당 `25.92ms`)**, 42덱 504판 **`StdDev 11.3%`**(역대 최저, 불법 명령 0건). [상세](pve_ai.md#ai-고도화-패키지-a--2-ply-블런더-방어--depth-5타일-압축턴-캐시--킬각-확장--거시-평가-2026-12-08-ag-20261208-06).
- **42덱 3차 반영 · 112차원(`112→128→64→1`) 신경망 Gen 9 8,000판 재학습 (`AG-20261208-05`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - `AiStateFeatureExtractor.cs`: `[0..87]` 비트 보존 상태에서 `[88..111]`에 장판 위 이동 불가 누적 피해 압박·발전 위성 면제 유지비 신호 추가.
  - 사용자 편집 42덱 3차(17개 덱 수정, 고유 카드 115종) 동기화 후 `Project333.AiTrainer` **5세대 × 1,600판 = 8,000판**(Gen 4 웜스타트, `28.8분`) 재학습 → `ai_value_model.json`(**202.7 KB**, Gen 9, 누적 14,000판, `bestValMSE 0.3159 → 0.2672`[-15.4%], `valAcc 75.6%`) 승격.
  - **검증**: 기존 Gen 4(88차원) 대비 100판 **53.0%**, 240판 벤치마크 **vs 구 AI 61.7%(아레나 최고 67.0%, 턴당 51.17ms)** · **vs 보강된 Phase-1 60.8%(역대 최고, 45.38ms)**, Unity EditMode **418/418 PASS**(`6.32s`), 3개 `.NET` Release 빌드 오류 0, 504판 밸런스 전 42덱 `25.0%~79.2%`(불법 명령 0건). 다음 예정: 격리 DB 통합 테스트(`RunIsolatedRunAuthorityChecks.ps1`) → 사용자 요청 시 커밋/푸시 및 Lightsail 배포. [상세](pve_ai.md#112차원-신경망-gen-9-재학습--42덱-3차-반영-2026-12-08-ag-20261208-05).
- **AI 전술 1~4번 일괄 보강 (`AG-20261208-04`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - **장판+이동불가 콤보**: `AiPositionEvaluator`/`AiActionGenerator`에서 이동 불가(`!CanMove || CannotMoveDueToState`) 대상의 지속 타일 피해(`WhitePhosphorusGrenade`·`BiochemicalBomb`·`Firewall`) 확정 가중치(`0.48`·처치 가점, 부활 제외) 및 `CryoGrenade`/`AcupointSeal`/`Frost`/장판 우선 정렬 반영.
  - **전술 이동 확장**: `AiMovementPolicy`에 `BlueDragon` 조준 이동·`R-320` 수리 열 정렬 이동·고위협 근접 시 마스터 앞 `(2,0)` 전열 차단 이동 추가(우선순위 `65`, 중복 가산 방지).
  - **시퀀싱·정확 피해·시너지**: `ManaPotion`/`MagicAmplificationCircle`/`Flashbang` 선행 및 낭비 차단, `ComputeAttackPriority` 공통 피해 공식 적용(`AntiAircraftGun` 3배·방어력·은신·비행·주문력) + `Hero`/`MasterAssassin`/`Assassin` 막타·`StealthBomber` 건물 재은신, `GigaFactory` 고가치 기계 복사, `Werewolf` 무리, `KillingStar` 대상 선별, 공개 트랩(`HiddenTrapCount > 0`) 저가 유닛 우선 탐색.
  - **검증**: Unity EditMode **476/476 PASS**(`2.44s`), 3개 `.NET` Release 빌드 오류 0, 240판 벤치마크 **vs 구 AI 58.3% (턴당 41.39ms, -26% 단축)** · **vs Phase-1 58.3% (32.26ms)**, 42덱 504판 **`StdDev 12.8%`**(역대 최저, 최고 `70.8%` / 최저 `20.8%`, 불법 명령 0건). [상세](pve_ai.md#ai-전술-14번-일괄-보강--장판이동시퀀싱시너지-2026-12-08-ag-20261208-04).
- **공중전함 Unique/HP 90 · 발전 위성 AI 시너지 · 42덱 2차 반영 (`AG-20261208-03`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - `SkyBattleship`: 희귀도 `Uncommon → Unique`, 기본 HP `60 → 90`(Lv.3 `103/96`), `cards.json`·`SkyBattleship.asset`·`CardDatabaseValidator.cs`·`SkyBattleshipTests.cs`·문서 일괄 반영.
  - `PowerSatellite` AI 시너지: `AiPositionEvaluator`(조건부 첫 위성 배치 + 추가 위성 급감 + 면제 대상 기준 `유지비×16`/방전 복구 `+12`·중복 계상 방지·활성 적 위성 우선 제거), `AiMovementPolicy`/`AiActionGenerator`(유지비 면제 진입·스왑 이동 후보 생성 및 우선순위 `65`, 이탈 감점), `AiMulliganPolicy`(최대 1장 유지·고유지비 유닛 동반 유지), `AiStateFeatureExtractor`(엔진·전력·손패 램프·행동 특징 반영).
  - 사용자 편집 42덱(`docs/pve_ai_deck_drafts.md`, 21개 덱 수정, `machine-07` 고독 1장 제거 33장 확정, `발전 위성` 10개 덱 편입, 고유 카드 115종)을 `pve_ai_decks.json`·`pve_ai_deck_drafts.json`에 동기화.
  - **검증**: Unity EditMode **561/561 PASS**(`3.09s`), 3개 `.NET` Release 빌드 오류 0, `AiChecks --opening-gold-only`/`--pve-ai-decks-only` PASS, **504판 밸런스(`--deck-balance-only`, `101.7s`, 불법 명령 0건)** 6개 테마 전체 **`43.1%~55.6%`** 균형(기계 `38.9%→45.8%`, `StdDev 13.7%`, 최고 `75.0%`). 다음 예정: 112차원(`112→128→64→1`) 신경망 재학습. [상세](pve_ai.md#공중전함-조정--발전-위성-ai-시너지--42덱-2차-조정-2026-12-08-ag-20261208-03).
- **배포 전 1단계 AI 전술 · 탐색 · 특징 112차원 보강 (`AG-20261208-01`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - `AiDecisionService`/`AiConcurrencyGate` 평시 예산 **`Depth 4 · Beam 6 · 1600 sims · 140ms · Top-6`** 확장(중부하/피크 보호 유지), `AiOpponentReplyEvaluator` 합동 점사 킬각 탐지 + `ProjectOpponentTurnEnd` 이후 상태를 신경망 평가에 연결.
  - `AiStateFeatureExtractor` **`88 → 112차원`** 하위호환 확장(과학 유지비 적자·분리된 트랩/낙진/손패/덱·마스터 보호 HP·킬 클럭·손패 제거/드로우/램프·진영 격차 추가; 기존 88차원 모델과 호환 유지), `AiActionGenerator` 버프(다단타격 우선)/제거/광역 우선 정렬, `AiMulliganPolicy` `RandomBox`·1턴 광역·무전력 고유지비 가드 보강, `AiTrainer` `112→128→64→1`·`--warm-start` 준비.
  - **검증(기존 88차원 Gen 4 모델 기준, 112차원 재학습 전)**: Unity EditMode AI **404/404 PASS**, 3개 .NET 빌드 오류 0, 240판 벤치마크 **vs 구 AI 58.8%(카탈로그 60.6%, 턴당 56.32ms)** · **vs Phase-1 60.0%(+8.3%p)**, 42덱 504판에서 `machine-05`(12.5%→41.7%)·`beast-04`(50.0%→66.7%)·기계 테마(37.5%→41.7%) 상승. [상세](pve_ai.md#배포-전-1단계-ai-전술--탐색--특징-112차원-보강-2026-12-08-ag-20261208-01).
- **신경망 모델 Gen 4 재학습 (`AG-20261207-06`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - 확정 42덱·`생화학폭탄 20`·2단계 전술 보강 기준으로 `Project333.AiTrainer`에 Dropout(`0.15`)·Weight Decay(`6e-4`)·220k 리플레이 버퍼·`--compare-prev`를 추가해 **4세대 × 1,500판 = 6,000판** 재학습.
  - `ai_value_model.json`(119.1 KB 유지): `bestValMSE 0.3306 → 0.3159`, 기존 Gen 3 대비 100판 **58.0% (58승 42패)**, 구 AI 대비 220판 합산 **59.5%** (아레나 64.0% / 벤치마크 55.8%, 턴당 **29.99ms** < 구 32.21ms), Phase-1 대비 220판 합산 **57.3%** (아레나 64.0% / 벤치마크 51.7%). Unity EditMode AI **400/400 PASS**, 서버 빌드 오류 0. [상세](pve_ai.md#신경망-모델-gen-4-재학습-2026-12-07-ag-20261207-06).
- **PvE AI 42덱 사용자 확정 7덱 최종 반영 (`AG-20261207-04~05`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - 504판 자가대국 진단 후 사용자가 직접 지정한 7덱(`machine-04`, `beast-04`, `beast-01`, `beast-03`, `orc-03`+`A-113`, `murim-05`, `murim-03`)을 `pve_ai_decks.json`·`pve_ai_deck_drafts.json`·`pve_ai_deck_drafts.md`에 최종 반영.
  - **검증**: 서버 Release 빌드 오류 0, `PveAiDeckChecks` PASS, 504판 재측정(`--deck-balance-only`, 불법 명령 0건)에서 **수정 7덱 전원 정상 구간(`37.5%~66.7%`) 안착**(`machine-04` 8.3%→37.5%, `beast-01/03/04` 모두 50.0%, `orc-03` 83.3%→66.7%, `murim-05`/`murim-03` 모두 54.2%), 전체 `StdDev 14.9%→13.5%`. [상세](pve_ai_decks.md).
- **AI 2단계 전술 보강 · 42덱 밸런스 진단 (`AG-20261207-03`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - `AiLethalSolver`: `FormlessPoision`·`Gu`·`Jetpack`·`WhitePhosphorusGrenade`(턴 종료 화상 + 기존 활성 백린 구역) 킬각 탐색 반영, 킬각 시간 상한 `15ms → 35ms` 보강.
  - `AiActionGenerator`: `useSmartPruning` 경로에서 `ManaShield`/`PlasmaShield` 적 전장 후보, `Gu`/`HuanShu`/`CheonraJimang` 비합법 대상, 아군 파괴 연쇄 없는 자진 `FireSpear`/`Firewall` 후보 제거.
  - `AiPositionEvaluator`: `ManaShield`/`PlasmaShield` 예방 평가와 중복되던 일반 방어력 가점 제거(`ManaShieldTests`·`PlasmaShieldTests` AI 정합성 12건 복구).
  - `Project333.AiChecks --deck-balance-only`: 42덱 504판 대칭 미러 밸런스 진단 추가(36/42덱 정상 구간, 상위 `murim-05`/`orc-03` 83.3%, 최하위 `machine-04` 8.3%).
  - **검증**: Unity EditMode AI 22개 스위트 **400/400 PASS** + `ManaShieldTests`/`PlasmaShieldTests` AI 테스트 전원 통과, 서버 Release 빌드 오류 0, 240판 벤치마크 **vs 구 3-Beam 60.0%(신규 64.6%)** · **vs Phase-1 60.0%(신규 66.7%)**, 42덱 504판 불법 명령 0건. [상세](pve_ai.md#ai-2단계-전술-보강--42덱-밸런스-진단-2026-12-07-ag-20261207-03).
- **AI 후반부 — Self-Play 경량 Value/Policy MLP (`AG-20261207-02`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - 공용 무할당 특징 추출기(`AiStateFeatureExtractor.cs`, 상태 88차원·행동 16차원, 상대 비공개 정보 완전 배제) + 순수 C# 9.0 Value(`88→96→48→1`)·Policy(`16→24→1`) 추론기(`AiNeuralValueModel.cs`) + 오프라인 Self-Play 학습기(`Server/Project333.AiTrainer/`).
  - 42개 실제 고정 덱으로 **3세대 × 1,200판 = 3,600판 자가대국** 학습 완료 → `Assets/Project333/Resources/Project333/Data/ai_value_model.json`(**119.1 KB**, `valAcc 75.6%`, `valMSE 0.3306`), 서버 빌드 시 `Data/ai_value_model.json` 자동 복사 + Unity 로컬 PvE(`BattleBootstrapper.LoadLocalAiNeuralModel`) 연동.
  - `AiConcurrencyGate` 3단계 예산에 최적 블렌드(`NeuralValueWeight=100, NeuralReplyValueWeight=45`, 피크 `75/0`) 적용.
  - **검증**: Unity EditMode AI 22개 스위트 **395/395 PASS**(`AiNeuralModelTests` 4건 포함), 서버 Release 빌드 오류 0, 240판 대칭 벤치마크에서 **구 3-Beam AI 대비 61.7% (42덱 카탈로그 62.5%, 턴당 33.29ms)** · **Phase-1 대비 55.8% (턴당 29.34ms)**, 불법 명령·상태 오염 0건. [상세](pve_ai.md#ai-후반부-개편--self-play-경량-valuepolicy-mlp-2026-12-07-ag-20261207-02).
- **PvE AI 고정 덱 42종 전면 교체 (`AG-20261207-01`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - 사용자가 편집한 [docs/pve_ai_deck_drafts.md](pve_ai_deck_drafts.md)의 **42개 덱**(오크 6 · 주문력 6 · 기계 9 · 야수 6 · 무림 6 · 잡덱 9, 총 1,386장, 고유 카드 114종)을 `Server/Project333.PvpServer/Data/pve_ai_decks.json`(및 `docs/pve_ai_deck_drafts.json`)에 반영. `PveAiDeckChecks` 42덱 전수 검증 + 42덱 기반 100판 대칭 벤치마크 PASS(불법 명령 0건, 턴당 25.90ms). [상세](pve_ai_decks.md).
- **AI 전반부 전면 개편 (`AG-20261206-01`, 소스 완료·격리 검증 완료·운영 미배포)**:
  - 체크포인트 커밋·푸시(`f9e62afc`, `e72af819`, `25d0208c` — Claude Code `R-320` 비용 4·무비용 액티브·HP 10 포함) 이후 진행.
  - **공용 AI 코어(`Assets/Project333/Runtime/Application/Services/`)**: `AiBattleSimulation` 서비스 재사용·확정 행동 1-샘플 고속화, `AiLethalSolver`(Depth 8 반복 심화 확정 킬 탐색), `AiOpponentReplyEvaluator`(공개 전장 기반 2-Ply 상대 보드 킬 `-500,000` 방어), `AiMulliganPolicy`(오프닝 5장 멀리건), `AiUpgradeLevelPolicy`(골드 던전 Lv.1 고정 / 일반 전투 플레이어 런 승수·덱 평균 강화 기반 Lv.1~3 유동), `AiPositionEvaluator`/`AiMovementPolicy`/`AiActionGenerator`(백린 수류탄 2×2 회피·탈출, 빙결/스턴/폐관수련, 오크 오라·드래곤·드로우 엔진·방어력 평가 및 공격 우선 정렬·자해 마법 제거), `AiDecisionService`(턴 플랜 캐싱·같은 턴 소환 이동 보너스 편법 차단·`CreateLegacyThreeBeam()` 비교 프리셋).
  - **서버 통합(`Server/Project333.PvpServer/`)**: `AiConcurrencyGate`(Lightsail CPU 보호용 동시성 제한 + 큐 깊이별 120/80/45ms 적응형 예산), `BattleSession`(AI 오프닝 멀리건, 모드별 AI 카드 강화 적용 및 `BattleSessionPersistenceSnapshot.AiCardUpgradeLevels` JSON 복구, DB 마이그레이션 불필요), `BattleCardUpgradeLevelService`/`BattleClientConnection`/`Program`(`draft_runs.wins` 로드), `PveAiDeckCatalog`(`>= 10` 완화해 추후 사용자 작성 15~20종 아키타입 덱 수용).
  - **검증**: Unity EditMode AI 21개 스위트 **391/391 PASS**(`AiPhaseOneOverhaulTests` 6건 포함), 서버 Release 빌드 오류 0, `AiChecks` (`--pve-ai-decks-only`, `--meteor-only`, `--active-effects-only`, `--ai-benchmark-only`) PASS, 구 3-Beam 대비 **100판 대칭 벤치마크** 전체 **53.0%** / 신규 카드 덱 **60.0%** / 턴당 CPU **39.42ms**(구 43.82ms 대비 약 10% 단축, 불법 명령 0건). [상세](pve_ai.md#ai-전반부-개편-2026-12-06-ag-20261206-01).
  - **후속 예정**: 사용자 검토 후 ① 사용자가 제공할 15~20종 고정 아키타입 덱 반영 및 ② 후반부(오프라인 Self-Play `Project333.AiTrainer` + 경량 C# Policy/Value MLP) 진행.

## 2026-12-03 ~ 2026-12-04 전투기록 컴팩트 개편 · 다회 발동 · 자산/밸런스 요약

- **운영 서버 최신 배포 (2026-12-04 07:43 KST)**: Lightsail `/opt/after333/releases/Lightsail_20261204_074154` 전환·기동 및 `/health` 정상 확인(마이그레이션 `0027`, 다회 발동 `PersistentEffectTriggered`, 폐관수련 정방향 `1/7~7/7`, 백린 수류탄 턴 경계 중복 제거 포함). 이후 2026-12-04 08:00~14:50 변경(`AG-20261204-03~14`)은 모두 클라이언트 전용(서버 보관 33건 유지).
- **전투기록 컴팩트 카드형 행 개편 및 개선 (`AG-20261203-01`, `AG-20261204-01~14`)**:
  - `CombatLogCompactRowModel.cs` · `CombatLogRowItemView.cs` · `CombatLogTextView.cs`로 4px 진영 컬러 띠(승패 직결 핵심 행은 `5.5px`·밝은 풀 알파로 선명하게 강조), 22×22 아이콘, 텍스트 바로 옆 인라인 배지(`고블린 [-3] → 마스터 [-20]`, 자원 아이콘+밀착 수치), 롱프레스 미리보기(0.12초 페이드+확대 연출) 구현.
  - 다회 발동 마법 전체(파이어월·생화학폭탄·백린 수류탄·시한폭탄·폐관수련·만년설삼·초소형 발전기) 매 발동 `(n/전체)` 표시 및 0타격 틱 `PersistentEffectTriggered (49)` 추가; 폐관수련은 매 턴 종료 `(1/7~7/7)` + 기+2 `(2/7·4/7·6/7)` 정방향 통일.
  - 단일 행동 다중 기록 1행 병합 + 연속 전력 유지비(`전력 유지비 ×N`) · 연속 카드 드로우(`카드 드로우 ×N`) · 연속 동일 유닛 이동(`이동 ×N`) 1행 압축 + 동시 낙진 피해(`낙진 피해 [N대상 -D]`+하위 행) 및 원자력 발전소 폭발 피해 사망 행 아래 하위 들여쓰기 지원.
  - UI/배치/설정/성능 개선: 최상단 중앙 **좌측 전투기록**(약 70% 너비 `240~392px`, 긴 행 2줄 이상 자동 줄바꿈, 외곽 미세 프레임) · **우측 상대 핸드**(`0.54×~0.94×` 동적 도킹), 설정 화면(`전투기록 창`[`숨김`/`축소`/`확대`]·`글자`·`배경 투명도`), 상·하단 스크롤 페이드+자동 숨김 미니 스크롤바, 반투명 2단 `최신으로`/`새 기록 +N` 플로팅 버튼(`72×26`/`86×26`+하단 꺾쇠), 새 행 0.45초 하이라이트, 광역/공격/원자력발전소/낙진 하위 행 들여쓰기, 롱프레스 불가 행 배경 연하게 구분(`0.62×`), 보관 상한 분리(서버 33건 유지·클라이언트 99건), 턴 구분선 접힘/펼침 꺾쇠+요약, 행 짧은 탭 시 해당 행의 전장 소환물 중 생존 중인 소환물들의 현재 실제 `TileView`만 황금 펄스(전원 사망·비전장 행 미표시), 전투 종료 후 60초 자동 복귀+화면 클릭 즉시 이동(`'화면을 터치하면 계속합니다'` 문구 미표시)+`전투기록 보기`/`계속하기` 복기 토글, 온라인 연출 중 스포일러 지연 반영, 증분 행 바인드 스킵·`LateUpdate` 캐싱·정적 한글 폰트 우선 재사용. [상세](combat_log_attack_preview.md), [목록](combat_log_catalog.md).
- **기타 12-03 변경 요약**: `플라잉 아이` 12/12·`플라잉 아이즈` 35/35·`아미 방장` 기 5·`A-111` 15/15(`CC-20261203-04/05`), 전투기록 스펠 미리보기 효과 수치 표시(`CC-20261203-06`), 손패 카드 불투명 사본 메모리 축소(`CC-20261203-08`), 전투 유닛·건물 시트 ASTC 6×6 및 최대 크기 4096(`CC-20261203-10`), `OwnedCards` 상세 창 5종 개선 및 키워드 굵게 해제(`AG-20261202-02/03`).

## 2026-11-29 ~ 2026-12-02 신규 카드·강화 Lv.3 개편·보유 카드 UI 요약

- **최신 카드 현황 (`cards.json` 116종 / 유닛 59·건물 10·마법 47[트랩 7] / 네이티브 카탈로그 113종 / 드래프트 On 113종 / 강화 가능 88종·불가 28종 / `includeInRewards` On 88종 / 실제 랜덤 보상 86종)**:
  - **신규 유닛 10종 추가 (드래프트·보상 On)**:
    - `유니콘`(`Unicorn`, 판타지 레어 야수, 마나 4, 20/30, 근거리/마법, 관통, `UnicornHornVfx`)
    - `오크 대족장`(`OrcWarchief`, 판타지 유니크 오크, 마나 8, 60/70, 방어 10/10, 근거리/물리, 불굴 + 아군 오크 ATK +30 오라, 하얀 검기 VFX)
    - `오크 주술사`(`OrcShaman`, 판타지 언커먼 오크, 마나 4, 20/20, 방어 0/10, 원거리/마법, 아군 오크 HP +10 오라, `OrcShamanDarkOrbVfx`)
    - `미믹`(`Mimic`, 판타지 커먼 무종족, 마나 1, 30/30, 근거리/물리, 파괴 시 상대 골드 +1)
    - `오우거`(`Orge`, 판타지 커먼 무종족, 마나 4, 30/50[2026-12-05 ATK 40→30], 근거리/물리)
    - `트롤`(`Troll`, 판타지 커먼 무종족, 마나 6, 40/60[2026-12-05 ATK 60→40], 방어 10/0, 근거리/물리)
    - `샐러맨더`(`Salamander`, 판타지 커먼 야수, 마나 3, 30/30, 근거리/물리, Attack 3~6프레임 `SalamanderFireBreathVfx`)
    - `프로스트`(`Frost`, 판타지 언커먼 **정령(`Elemental`)**, 마나 3, 상대에게 피해를 입힌 후 2턴 빙결, `FrostPresentationAssets`)
    - `이그니스`(`Ignis`, 판타지 언커먼 **정령(`Elemental`)**, 마나 3)
    - `크라켄`(`Kraken`, 중립 언커먼 야수, 골드 4, `KrakenPresentationAssets`, `SplitAttackEffectVfx`)
  - **밸런스·정리**: `영물:산군`(30/30), `화산파 장로`(ATK 30), `케르베로스`(ATK 10, 특수효과 표기 `3연타`), `탱크`·`공중전함`·`스텔스 폭격기` 등 10종 밸런스 조정, `OrcChieftian` → `OrcChieftain` 경로 통일.
- **카드 강화 최대 Lv.3 개편 (2026-12-01, 마이그레이션 `0027_card_upgrade_max_level_three.sql`)**:
  - 최대 레벨 `13 → 3`, 목표 Lv.1/2/3 비용은 동일 카드·계정 골드 각각 **`3 / 33 / 333`**.
  - 표준 증가량(`DemonKing`·`Hero` 포함): **Lv.1 HP+3, Lv.2 HP+3, Lv.3 ATK+3**(누적 +3/+6). `A-212`·`Cerberus`·`A-413`은 Lv.3 ATK+1(+1/+6). 건물 10종·`ScoutDrone`은 매 레벨 HP+3(+9). 강화 가능 마법 19종은 매 레벨 효과/피해 수치 +3(+9).
  - 기존 계정의 Lv.4–13 카드는 마이그레이션 `0027`에서 Lv.0 초기화(미환급), Lv.0–3 유지. [상세](meta_rules.md#card-upgrade-costs).
- **보유 카드 가로형 상세 창 개편 (2026-12-02, `OwnedCardsSceneController.DetailWindow.cs`)**:
  - 둥근 모서리(반지름 40)·희귀도별 배경 그라데이션·2중 테두리, 유닛/건물 Idle 애니메이션(`BodyBounds` 자동 맞춤), 마법 전용 이미지(`Resources/Project333/SpellDetail/<CardId>.png` 우선), `기본+강화` 초록 합산 표기, 보유 카드 진행 막대, 좌우 카드 넘기기, 강화 가능 시 `Level Up` 버튼 맥동·성공 연출, 튜토리얼 강화 실습 동기화. [상세](owned_cards_ui.md).

## 2026-11-27 ~ 2026-11-28 신규 카드·밸런스·UI·VFX 요약

- **최신 카드 현황 (`cards.json` 106종 / 네이티브 카탈로그 `StarterTenCardCatalog.asset` 103종 / 드래프트 On 103종 / `includeInRewards` On 78종 / 실제 랜덤 보상 76종 / 강화 가능 78종)**:
  - **신규 카드 (4종 추가, 모두 과학문명·드래프트 On·보상 On)**:
    - `A-113`(`A-113`, 커먼 기계 유닛, 전력 5, 40/30, 근거리/물리, 이동 가능, `관통, 전력소모:1`, 표준 강화, `Assets/Unit/A-113/` + 관통/단일 화염포 VFX 2종 `A113FlamethrowerVfx`)
    - `R-320`(`R-320`, 커먼 기계 유닛, 전력 3, 3/20, 근거리/물리, 이동 가능, 전력 소모 없음, 표준 강화, `Assets/Unit/R-320/` 6종[`Repair` 포함], 액티브: 1턴 1회 전력 1 소모 → 같은 열 기계 종족 유닛 왼쪽 이동·`Repair` 재생·HP 20 회복; 카드 일러스트 `CardArtwork/R-320.png`는 미등록)
    - `정찰 드론`(`ScoutDrone`, 커먼 기계 유닛, 전력 2, 10/10, 근거리/물리, 이동 가능, 전력 소모 없음, 매 레벨 HP +1 → Lv.13 `10/23`, `Assets/Unit/ScoutDrone/` 6종[`Scan` 포함], 내 턴 시작 시 드로우+1 및 비차단 `Scan` 애니메이션 재생)
    - `기가 팩토리`(`GigaFactory`, 레어 건물, 전력 3, 0/20, 공격·이동 불가, 전력 소모 없음, 매 레벨 HP +1 → Lv.13 `0/33`, `Assets/Building/GigaFactory/` 3종, 액티브: 1턴 1회 전력 1 + 내 전장 기계족 유닛 존재 시 대상 1기 선택 → 전장 버프 제외·본인 강화 레벨 반영 카드 손패 복사; `ActivateEffectCommand` 선택 대상 `HasTarget`/`TargetCoord` 확장)
  - **기존 카드 변경**:
    - `용사`(`Hero`): 소속 판타지 → **중립**, 비용 마나 3 → **골드 3**, 희귀도 유니크 → **레전더리**, 드래프트·보상 **On** 공개, `Assets/Unit/Hero/` 5종 애니메이션·`Hero.asset` 카탈로그 등록 및 전용 성검 검기 VFX(`HeroHolySlashSheet.png`) 연결.
    - `화산파 장로`(`HuashanElder`): 비용 기 5 → **기 6**.
- **전투·덱 빌딩 UI 및 VFX 개선**:
  - `랜덤 머신` 턴 시작 당첨 애니메이션 비차단화(턴 즉시 시작), `백린 수류탄` 지속 2×2 작은 불꽃 루프 VFX(`WhitePhosphorusTileFlameVfx`), `플라즈마 쉴드`(`PlasmaShieldVfx`) 타일 하단 정렬, 주먹 공격 4종(`소림 1대제자`·`아미 1대제자`·`A-111`·`Skeleton`) 공통 주먹 타격 VFX(`CommonFistImpactSheet.png`), `블루드래곤` 턴 종료 일직선 아이스브레스 VFX(`BlueDragonIceBreathVfx`), `천살성` 버서커 부여 전용 VFX(`KillingStarVfx`).
  - 액티브 버튼을 `EndTurnButton`과 동일 크기(`125×100`, `lossyScale` 비율 보정)로 확대(`BattlePlayerInputController.cs`).
  - 덱 빌딩 전설 카드 제시 시 회전하는 황금빛 방사형 광선 12줄 + 중앙 글로우를 제시되는 **3장 카드 모두**의 뒤쪽에 개별 적용(`DraftSceneEffectsController.cs`).

## 2026-11-23 ~ 2026-11-26 신규 카드·밸런스·UI·VFX 요약

- **최신 카드 현황 (`cards.json` 102종 / 네이티브 카탈로그 `StarterTenCardCatalog.asset` 98종 / 드래프트 On 98종 / 보상 플래그 On 73종)**:
  - **2026-11-26 ~ 2026-11-27 추가**: `무형지독`(`FormlessPoision`, 무림 유니크 마법), `무림맹 총군사`(`MurimGrandStrategist`, 무림 레어 인간 유닛), `트랩-진법`(`IllusionArray`, 무림 언커먼 트랩 마법, 기 4, 공격 취소 후 무작위 상대 소환물 공격·반격, 강화 불가, 드래프트 On·보상 Off).
  - **신규 유닛·마법 (13종 추가)**:
    - `벽곡단`(`FastingPill`, 무림 커먼 마법, 기 1, 단일 유닛/마스터 HP +10 회복, 매 레벨 +1 → Lv.13 23, 드래프트·보상 On)
    - `비급:흡성대법`(`StarAbsorbingTome`, 무림 레어 마법, 유닛 기 4 / 마스터 기 8, 영구 흡혈 부여, 강화 불가, 드래프트 On·보상 Off)
    - `폐관수련`(`ClosedDoorTraining`, 무림 커먼 마법, 기 3, 7 전역 턴 종료 동안 내 마스터 행동 불가 + 내 턴 시작 기 +2, 강화 불가, 드래프트 On·보상 Off)
    - `A-112`(`A-112`, 과학문명 커먼 기계 유닛, 전력 4, 60/30, 근거리/물리, 이동 가능, 전력 소모:1, 표준 강화, 드래프트·보상 On)
    - `스텔스 폭격기`(`StealthBomber`, 과학문명 언커먼 기계 유닛, 전력 4, 40/4, 원거리/물리, **이동 가능**(2026-11-26 변경), 은신·비행·전력 소모:3, 건물 공격 후 생존·미억제 시 재은신, 표준 강화, 드래프트·보상 On, `StealthBomberMissile` VFX)
    - `A-413`(`A-413`, 2026-11-26 CardId `A413` → `A-413` 통일, 과학문명 커먼 기계 유닛, 전력 5, 10/10, 원거리/물리, 이동 가능, 3연타·전력 소모:1, 전용 강화 Lv.3/13 ATK +1·나머지 HP +1 → Lv.13 12/21, 드래프트·보상 On, `A413BulletBurst` 6발 예광탄 + `RifleBurst.wav`)
    - `탱크`(`Tank`, 과학문명 언커먼 기계 유닛, 전력 8, 80/80, 방어 10/0, 원거리/물리, 이동 가능, 전력 소모:3, 표준 강화, 드래프트·보상 On, `TankShell` VFX)
    - `장갑차`(`ArmoredVehicle`, 과학문명 커먼 기계 유닛, 전력 3, 15/25, 방어 20/0, 근거리/물리, 이동 가능, 전력 소모:1, 표준 강화, 드래프트·보상 On)
    - `대공포`(`AntiAircraftGun`, 과학문명 커먼 기계 유닛, 전력 3, 20/20, 원거리/물리, 이동 불가, 전력 소모 없음, 비행 대상 최종 피해 3배, 표준 강화, 드래프트·보상 On, `AntiAircraftGunShell` VFX)
    - `알라의 요술봉`(`RPG`, 과학문명 커먼 마법 `DamageSpell`, 전력 4, 단일 소환물 물리 피해 40, 매 레벨 +1 → Lv.13 53, 드래프트·보상 On)
    - `빙결 수류탄`(`CryoGrenade`, 과학문명 커먼 마법 `ScriptedSpell`, 전력 1, 양쪽 전장 2×2 타일 선택 → 전역 2턴 종료 빙결 부여(비중첩·더 긴 잔여 턴 유지), 강화 불가, 드래프트 On·보상 Off, 8프레임 2×2 중앙 `CryoGrenadeVfx`)
    - `백린 수류탄`(`WhitePhosphorusGrenade`, 과학문명 커먼 마법 `ScriptedSpell`, 전력 3, 양쪽 전장 2×2 타일 선택 → 전역 10턴 종료마다 물리 피해 20, 매 레벨 +1 → Lv.13 33, 중첩 가능, 드래프트·보상 On, 시전 8프레임 2×2 중앙 `WhitePhosphorusGrenadeVfx` + 턴 종료마다 선택 2×2 타일 `RedDragonEndTurnFlamesVfx`)
  - **기존 카드 변경**:
    - `화산파1대제자`(`Huashan_1st_Disciple`): 비용 기 2 → **기 3**.
    - `영약:공청석유`(`StalactiteMilk`): 비용 기 3 → **기 5**.
    - `제트팩`(`Jetpack`): 부여 비행 상태 롱프레스 툴팁(`비행` 버프) 보완.
- **전투 UI·VFX·덱 빌딩/상점 연출**:
  - **주문력 UI 표시 (AG-20261125-02/03)**: 마법 일반 공격 유닛의 타일 스탯바·미리보기 공격력과 손패 마법 피해 카드 수치에 아군 주문력 합산값을 파란색(`#389EFF`)으로 표시.
  - **공격 VFX 고정 크기 기본 원칙 (2026-11-25 확정)**: 별도 요청이 없으면 모든 신규 공격·효과 VFX는 대상 소환물 크기에 비례해 변하지 않고 **타일 기준 고정 크기**로 재생. `케르베로스` 4프레임 물기(`CerberusBiteVfx`), `엘프 장궁수` 직선 화살(`Arrow.png`)·`엘프 장로` 관통 2구간 꺾임/직선 화살(`ElfElderArrow.png`) 추가.
  - **덱 빌딩 씬(`DeckBuilding_VSlice`) & 상점 카드팩(`ShopCardPackRevealView`) 연출 (AG-20261126-03~07)**:
    - 덱 빌딩 3장 제시 카드에 희귀도 테두리 오러(`DraftCardRarityAuraView`: 레어 파랑, 유니크 진한 빨강 2중 글로우, 레전더리 황금; **테두리 궤도 스파크 없음**, **대각선 광택 스윕 없음**) + 3장 동시 부상 등장 + 전설 첫 제시 황금 광선 버스트 + 클릭 플래시·비선택 디밍·우측 덱 패널 곡선 흡수 트레일·덱 패널 펄스 + 호버/터치 포커스 + 33/33 완성 황금 스파크 버스트(`DraftSceneEffectsController`) 적용.
    - 상점 카드팩 연출(`ShopCardPackRevealView`): 테두리 궤도 스파크 제거, 유니크 빨강 오러 2중 글로우 강화, **유니크·레전더리 대각선 광택 스윕(`FoilMask` + `FoilSweepBar`) 유지**.

## 2026-11-17 ~ 2026-11-22 신규 카드·종족·UI·연출 요약

- **카드 현황 (`cards.json` 86종 / 네이티브 카탈로그 82종 / 드래프트 On 82종 / 강화 가능 63종 / 실제 랜덤 보상 61종)**:
  - 신규 유닛·마법 등록:
    - `영물:산군`(`Sangun`, 무림 언커먼 야수 유닛, 기 4, 40/40, 근거리/물리, 자신 포함 아군 야수 ATK +10 오라, 표준 강화, 드래프트·보상 On)
    - `섬광탄`(`Flashbang`, 과학문명 커먼 마법, 전력 1, 상대 전장 전체 은신 해제 및 턴 종료까지 스턴 부여, 강화 불가, 드래프트 On·보상 Off, `FlashbangVfx` 6프레임 상대 전장 중앙 연출)
    - `소림 장로`(`ShaolinElder`, 무림 언커먼 인간 유닛, 기 6, 20/50, 방어 15/15, 근거리/물리, 불굴, 표준 강화, 드래프트·보상 On)
    - `불사조`(`Phoenix`, 중립 레어 야수 유닛, 골드 6, 30/20, 근거리/마법, 비행, 1턴 1회 사망 시 제자리 기본+강화 능력치로 부활·임시 버프/상태이상 초기화, 표준 강화, 드래프트·보상 On)
    - `천살성`(`KillingStar`, 무림 언커먼 마법, 기 4, 버서커 없는 아군·상대 유닛(마스터 제외, 2026-11-30 변경) 하나에게 부여 당시 현재 HP를 기준(`GrantedBerserkerBaselineHp`)으로 하는 버서커 부여, 망각·부활 시 제거, 강화 불가, 드래프트 On·보상 Off)
    - `화산파1대제자`(`Huashan_1st_Disciple`, 무림 커먼 인간 유닛, 기 2, 20/20, 근거리/물리, 관통, 표준 강화, 드래프트·보상 On)
    - `화산파 장로`(`HuashanElder`, 무림 언커먼 인간 유닛, 기 6(2026-11-27 변경), 40/40, 근거리/물리, 관통·속공, 표준 강화, 드래프트·보상 On)
    - `살수`(`Assassin`, 무림 커먼 인간 유닛, 기 4, 25/10, 근거리/물리, 은신 + 일반 공격으로 다른 유닛 처치 후 생존 시 `ReenterHiding()`, 표준 강화, 드래프트·보상 On)
    - `살문주`(`MasterAssassin`, 무림 커먼 인간 유닛, 기 7, 35/20, 근거리/물리, 은신 + 일반 공격으로 다른 유닛 처치 시 전투 골드 +1 획득 및 생존 시 `ReenterHiding()`, 표준 강화, 드래프트·보상 On)
    - `영약:공청석유`(`StalactiteMilk`, 무림 레어 마법, 기 3, 선택한 아군·상대 단일 유닛(마스터·건물·봉인·적 은신 제외) 체력 완전 회복 + 모든 상태이상 7종(스턴·빙결·환술·낙진·방전·망각·천라지망) 해제, 강화 불가, 드래프트 On·보상 Off)
    - `개방 거지`(`GaebangBeggar`, 무림 커먼 인간 유닛, 기 2, 10/5, 근거리/물리, 상대 마스터에게 실제 피해 > 0을 입힐 때 전투 골드 +1, 표준 강화, 드래프트·보상 On, `Assets/Unit/GaebangBeggar/` 보드 애니메이션 연결)
    - `EMP`(`EMP`, 과학문명 커먼 마법, 전력 1, 비지정 즉시 마법으로 상대 전장의 전력 소모 > 0인 모든 소환물(유닛·건물, 마스터·봉인·소멸 제외) 방전, 롱프레스 `방전` 특수효과 툴팁 표시, 강화 불가, 드래프트 On·보상 Off, `EmpVfx` 8프레임 상대 전장 중앙 폭발 연출)
    - `공중전함`(`SkyBattleship`, 과학문명 언커먼 기계 유닛, 전력 10, 100/80, 원거리/물리, 비행·전력 소모:5, 표준 강화 Lv.13 104/89, 드래프트·보상 On)
    - `생체 강화제`(`BioEnhancer`, 과학문명 커먼 마법, 전력 3, 선택한 아군·상대 단일 유닛(마스터 제외) 공격력 +10, 중첩 가능, 매 레벨 효과 수치 +1 → Lv.13 +23, 드래프트·보상 On)
    - `라이프 인젝터`(`LifeInjector`, 과학문명 커먼 마법, 전력 3, 선택한 아군·상대 단일 유닛(마스터 포함) 최대 체력 +10 및 현재 체력 +10, 중첩 가능, 매 레벨 효과 수치 +1 → Lv.13 +23, 드래프트·보상 On)
    - `나노머신`(`NanoMachine`, 과학문명 언커먼 마법, 전력 3, 선택한 아군·상대 단일 유닛(마스터 제외) 소유자 턴 종료 시마다 체력 +10 회복, 중첩 가능, 매 레벨 효과 수치 +1 → Lv.13 +23, 드래프트·보상 On)
    - `랜덤 박스`(`RandomBox`, 중립 언커먼 마법, FREE, 비지정 즉시, 마나 33%/기 33%/전력 34% 확률로 3 획득, 강화 불가, 드래프트 On·보상 Off, 화면 중앙 `Idle → Open → Open_Mana/Qi/Power` `RandomBoxVfx` 연출 및 온라인 `SpellCast.EffectId` 결과 토큰 동기화)
    - `랜덤 머신`(`RandomMachine`, 중립 언커먼 건물, 골드 3, 0/20, 방어 0/0, 공격·이동 불가, 매 레벨 HP +1 Lv.13 0/33, 드래프트·보상 On, 내 턴 시작 시 마나 33%/기 33%/전력 34%로 3 생산 및 `Assets/Building/RandomMachine/` `Win_Mana/Win_Qi/Win_Power` 재생 완료 후 자원 반영)
  - 기존 카드 변경:
    - `청룡`(`GreenDragon`), `마법 증폭진`(`MagicAmplificationCircle`), `객잔`(`Inn`) 드래프트 공개(`includeInDraft: true`; 청룡·객잔은 보상도 `true`), `객잔` 턴 시작 효과를 골드 +1에서 **기 +1**로 변경.
    - `엘프 장궁수`(`ElfLongbowScout`): 특수효과 `관통` 제거 → `속공` 부여.
    - `웨어울프`(`Werewolf`): 희귀도 `Rare → Uncommon` 변경 및 PvE AI 고정 덱 8개 쿼터 동기화.
    - `점혈`(`AcupointSeal`): 효과·롱프레스 툴팁 표기 `기절 → 스턴` 통일, `AcupointSeal.asset` 카탈로그 등록 및 핸드 대상 지정 시전 수정.
    - `블루 드래곤`(`BlueDragon`): 롱프레스 창에 `비행`에 이어 `빙결` 특수효과 툴팁 추가.
- **종족 표시명 `'로봇' → '기계'` 변경 (AG-20261121-10)**:
  - 직렬화 호환을 위해 내부 식별자 `UnitRace.Robot`(=1) / `cards.json` `"Robot"`과 카드 이름 `로봇 합체`·`로봇 공장`은 유지하고, `OwnedCardsSceneController.FormatUnitRaces` 종족 표시명 및 `로봇 합체`·`로봇 공장` 효과/전투 안내 문구·문서를 **`기계`**로 변경(현재 기계 종족 유닛: `A-111`, `A-212`, `A-301`, `공중전함`).
- **UI·연출·협업**:
  - 드래프트 씬(`Draft_VSlice`) 톱니바퀴 설정 메뉴 최상단 빨간색 `포기` 버튼(`POST /runs/abandon` 서버 권위 즉시 3패 및 보상 상자 수령) 추가, 드래프트 `HeaderPanel`/`ServerWalletPanel` 배치 통일, `게임 메뉴` 모달 `NoticeTheme.Dialog` 통일.
  - 롱프레스 미리보기 창 카드 이미지(+50%, `660×930`/`576×792`)·툴팁 창(+30%, `442×151`)·폰트(`28/21`) 확대, 전장 부착 상태이상 툴팁을 `방전` (`'방전:모든 행동 불가 및 모든 효과·방어력 무효화, 받는 데미지 3배'`), `스턴` (`'스턴:공격·반격·액티브 불가'`), `빙결` (`'빙결:공격·반격·액티브 발동·이동·전열 차단 불가'`), `환술` (`'환술:공격 시 무작위 대상을 공격한다.'`)로 변경.
  - 임시 복제 핸드 카드 시인성 보강(`HandCardTextView.TemporaryReplicate.cs` 청백색 환영 틴트 `#C8F0FF` + `0.80 ↔ 1.00` 2초 주기 알파 맥동 + 드래그/선택 시 `1.0` 복원, `TemporaryReplicateHourglass.cs` 모래시계 폭 `9.5% → 13.5%` 확대).
  - 공격 VFX: `청룡` 대지 융기(`GreenDragonEarthEruptionVfx`), `영물:산군`·`웨어울프` 할퀴기(`SangunClawSlashVfx`), 근거리 유닛 8종(`고블린`·`스켈레톤`·`오크 전사`·`오크 광전사`·`오크 족장`·`소림 장로`·`금광 채굴꾼`·`개방 거지`) + `마스터` 고정 크기 하얀 대각선 검흔(`WhiteDiagonalSlashSheet`), `화산파1대제자`·`화산파 장로`(관통 비행) 및 `살수`·`살문주`(공격·반격 비관통) 하얀 검기(`HuashanSwordQi`), `공중전함` 함포빔(`SkyBattleshipCannonAttack`).
  - 신규 픽셀 아트 기준([pixel_art_style_guide.md](pixel_art_style_guide.md), `Tools/Art/PixelStyle/after333_pixel_style.py`) 및 3에이전트(`Codex · Antigravity · Claude Code`, `CLAUDE.md` 포인터) 협업 절차 정비. 상세 항목별 로그는 [PROGRESS.md](../PROGRESS.md)를 확인한다.

## 2026-11-15 트랩 설치 시 본인에게만 전투 기록 트랩명·프리뷰 및 내 마스터 롱프레스 트랩 툴팁 표시 (AG-20261115-07)

- **배경**: 트랩 설치 후 발동 전까지 설치한 본인도 어떤 트랩이 장전되어 있는지 기억에 의존해야 했던 UX를 `1 + 2-A` 방식으로 개선(상대 시점 비공개 규칙 유지).
- **수정**:
  - `BattleSession.Traps.cs` / `BattleSession.cs`: `TrapInstalled` 원본 전투 기록에 `beforeSnapshot.ArmedTrapRuntimeIds`와 `ArmedTraps` 차이를 통해 `SourceCardId` 및 마법 카드 `SourcePreview`를 저장하고, `ProjectCombatLogForViewer`에서 상대 시점에만 `SourceCardId`/`SourcePreview`를 마스킹.
  - `BattleCombatLogEntryDto.cs` / `TutorialCombatLogRecorder.cs` / `BattleCombatLogEntryFormatter.cs` / `BattleBootstrapper.cs`: 본인 설치 로그에 단일 카드 롱프레스 프리뷰(`HasHoldPreview`) 및 `"플레이어가 {트랩명}을/를 설치"` 포맷 적용, 로컬/튜토리얼 경로에서도 본인만 식별·상대는 비공개 유지.
  - `OccupantStatusTooltipCatalog.cs` / `TileTextView.cs`: 내 마스터 롱프레스 툴팁(`BuildAttached`)에 `BattleState.ArmedTraps`의 본인 트랩을 `"발동 대기: {트랩명}"` + 발동 비용/조건/효과(강화 피해 포함)로 표시(상대 마스터/일반 유닛 제외).
- **검증**: `Project333.PvpServer` Release 빌드, `Project333.AiChecks --combat-log-previews-only` 통과, 격리 Unity EditMode(`BattleCombatLogEntryFormatterTests` 26/26, `CombatLogAttackPreviewTests` 22/22, `TrapCombatLogTests` 5/5, `TrapOnlineStateTests` 10/10, `TutorialCombatLogRecorderTests` 7/7 통과; 기존 미커밋 `"낙진"`/`TrapPresentationTests` 입력 6건 실패는 본 작업과 무관). 실서버(`3.39.162.215`) 재배포 및 클라이언트 재빌드 미실시.

## 2026-11-15 새 AWS Lightsail(`3.39.162.215`) 재구축 · 최신 릴리스 배포 · 운영 DB/백업 복구 (AG-20261115-06)

- **배경**: 기존 Lightsail(`3.35.103.194`) 삭제 후 AWS 무료 플랜/크레딧 기간(`2027-04-03` / `2027-10-03`) 동안 새 서울 Lightsail(Ubuntu 24.04.5 LTS x86_64, `3.39.162.215`)을 재구축.
- **구축·배포**: `.NET 8`, `PostgreSQL 18.7`, `Caddy v2.11.9` 설치 후 보관본(`After333-ServerFiles-20261019T063129Z-f509ef8b.tar.gz.age`)에서 운영 설정(`server.production.env` `0600 root`, `Caddyfile`, `after333.service`, `99-after333-production.conf`, `backup_live_database.sh`)을 복원하고 `PublishServer_Release.ps1` 최신 릴리스를 `/opt/after333/current`에 배포.
- **DB·DNS·검증**: 최신 백업(`After333-DB-20261115-083037-a09bd2e9.dump.age`)을 `project333_live`에 복원(`tables=34`, `migrations=25` / `0025_single_login_family`, `accounts=49`) 후 `caddy`/`after333` 기동(`Restart=no`). Cloudflare DNS(`api`, `api-staging` → `3.39.162.215`, `DNS only`) 전환·노트북 서버 중지(`StopLaptopServer.ps1`)·Let's Encrypt 인증서 발급·`known_hosts` 갱신 완료. `TestServerEndpoint.ps1 -BaseUrl https://api.after333.com` 통과 및 `BackupLightsailToMybox.ps1` 1회 실측(`20261115-101747-5542108c`) MYBOX 업로드/라운드트립 검증 통과. Lightail 방화벽 SSH(22)는 `Any IP`에서 `My IP` 제한 권장.

## 2026-11-15 Lightsail → 노트북 로컬 서버·DB 이관 및 시작/종료 스크립트 구축 (AG-20261115-05)

- **DB 이관**: 기존 로컬 `project333` 사전 백업(`local-pre-lightsail-restore-20261115.dump`) 후 Lightsail `project333_live` 최신 백업(`20261115-083037-a09bd2e9`, `.dump.age` SHA256 검증 + MYBOX 저장 + 임시 평문 덤프 삭제)을 노트북 `project333` DB로 `pg_restore` 완료(`tables=34`, `migrations=25` / `0025_single_login_family`, `accounts=49`).
- **추가 스크립트**:
  - `Server/Project333.PvpServer/Tools/StartLaptopServer.ps1`: `%LOCALAPPDATA%\After333\Server\DeploymentSettings-20260909.clixml`의 DPAPI 설정을 읽어 `http://127.0.0.1:7333` (`PublicServerUrl=https://api.after333.com`) 서버를 전경/`-Background`/`-PrintOnly`로 실행 및 사전 점검.
  - `Server/Project333.PvpServer/Tools/StopLaptopServer.ps1`: 상태 파일·`7333` 포트 `Project333.PvpServer` 프로세스만 안전 종료(`Cloudflared`·`postgresql-x64-18` 서비스 유지).
- **검증**: `StartLaptopServer.ps1 -Background` → `TestServerEndpoint.ps1 -BaseUrl http://127.0.0.1:7333 -ExpectedRequiredClientVersion 0.1.0-dev`(`/health`, `/server/status` `ReverseProxy/ready=True`, `migrations=25`, `cards=61`, WebSocket `/battle`) → `StopLaptopServer.ps1`(`Port7333ListenersAfterStop=0`) 통과. 외부 Cloudflare DNS 전환·Lightsail 인스턴스/고정 IP 삭제·예약 백업 전환은 사용자 직접 수행 필요.

## 2026-11-15 드래그 공격 중 빨간색 포물선 화살표 애니메이션 추가 (AG-20261115-04)

- **요청**: 내 소환물 타일에서 드래그로 공격하는 동안, 공격 타일(출발지)에서 현재 터치/포인터 위치(목적지)까지 포물선을 그리는 빨간색 화살표 애니메이션을 표시.
- **수정**:
  - `DragAttackArrowView.cs`(및 `.meta`): `ScreenSpaceOverlay`(`sortingOrder = 4960`, `ScaleWithScreenSize`, `blocksRaycasts = false`, `raycastTarget = false`)에 2차 베지어 포물선을 계산하고, 출발 링 + 포물선을 따라 연속 흐름 애니메이션을 타는 빨간 셰브론 12개 + 접선 방향으로 회전·맥동하는 빨간 화살촉(합법 타깃 위에서 강조)을 렌더링.
  - `BattlePlayerInputController.cs`: 드래그 시작/이동/`LateUpdate`에서 `DragAttackArrowView` 표시·갱신 및 종료/취소/`OnDestroy` 시 숨김·정리 연결.
  - `BattlePlayerInputControllerTests.cs`: 포물선 상향 아치·빨간색·애니메이션 위상 진행·레이캐스트 비차단·종료/취소 시 숨김 회귀 테스트 추가.
- **검증**: 격리 Unity 6000.3.12f1 EditMode `BattlePlayerInputControllerTests` + `FirewallDragPreviewTests` **67/67 통과**(`TempBuild/DragAttackArrow_20261115/editmode.xml`). 클라이언트 앱 빌드 시 반영(서버·DB·씬 변경 없음).

## 2026-11-15 전투 씬(`Battle_VSlice`) 소환물 → 상대 소환물 드래그 공격 추가 (AG-20261115-03)

- **요청**: 기존 탭-탭 공격(내 소환물 터치 → 상대 소환물 터치)을 유지하고, 내 소환물 타일을 누른 채 상대 소환물 타일로 드래그해 놓아 공격하는 방식 추가.
- **수정**:
  - `TileView.cs`: `DragStarted`, `Dragged`, `DragEnded`, `DragCancelled` 이벤트 및 `NotifyDrag*` 추가.
  - `TileLongPressRelay.cs`: `IBeginDragHandler`, `IDragHandler`, `IEndDragHandler` 추가(`InputButton.Left`만 허용). 길게 누르기 미리보기 중 또는 즉시 드래그 시 미리보기를 닫고(`HidePreviewAndResetState`) 드래그 뒤 클릭 오발생을 억제하며(`_suppressCurrentPressClick`), 비활성화 시 `NotifyDragCancelled()` 호출.
  - `BattlePlayerInputController.cs`: 아군 타일 드래그 바인딩·강조(`Selected` / `AttackTarget` / `DragHoverTarget`)·점유 적 타일 드롭 시 `TryAttackWithPlayerOccupant` 실행·비대상 드롭 시 선택/강조 깔끔 해제 및 공용 타일 히트 헬퍼(`ResolveHoveredTileView`) 공유.
  - `BattlePlayerInputControllerTests.cs`: 탭-탭 유지, 드래그 하이라이트·공격·취소, 공격 불가 상태 차단, `TileLongPressRelay` 드래그/클릭 억제/후속 탭 테스트 추가.
- **검증**: 격리 Unity 6000.3.12f1 EditMode `BattlePlayerInputControllerTests` + `FirewallDragPreviewTests` **66/66 통과**(`TempBuild/DragAttackFix_20261115/editmode.xml`). 클라이언트 앱 빌드 시 반영(서버·DB·씬 변경 없음).

## 2026-11-15 PvP 매칭/재접속 진입 시 Battle_VSlice가 NO ACTIVE BATTLE 상태로 고립되던 버그 수정 (AG-20261115-02)

- **배경/원인**: 2026-11-09 09:25 KST(`85ab1ec` / `20261108-224542-5f826052`)에서 `Battle_VSlice` 진입 후 보드가 비고 `NO ACTIVE BATTLE.`, 자원 `0 0 0 0`, 마스터 미표시, 설정창 `게임 항복` 없음 상태로 멈춘 뒤 재접속 시 정상 복구된 현상 분석. `OnlineBattleConnectionTester.HandleEnvelope(StateView)`가 `ApplyStateView` 내부 예외 등으로 `_currentProjectedBattleState == null`인 상태에서도 `_hasReceivedFirstStateView = true` 및 `HidePvpMatchmakingOverlay()`를 무조건 호출해 매칭 오버레이를 닫아 버리는 결함과, 첫 `StateView` 전 `DrainQueuedMessages()` 소켓 오류/종료 시 `ShowPvpMatchmakingFailureIfNeeded()` 미호출, `BattleBootstrapper`의 종료 중 `OnlineBattleSessionCoordinator` 같은 프레임 재할당 여지를 확인했다. (`85ab1ec` 당시에는 `AG-20261110-01` 이전의 소켓/세션 정리 누락도 병존.)
- **수정**:
  - `OnlineBattleConnectionTester.cs`: `ApplyStateView` 반환값을 `bool`로 바꾸고 투영/초기 표시 실패 시 `_hasReceivedFirstStateView`와 `HidePvpMatchmakingOverlay`를 차단하고 실패 안내 + 오버레이 복귀 UI를 유지. `HandlePreStateTransportFailure`로 첫 `StateView` 전 `ConnectionClosed`/`Error`도 오버레이 `"돌아가기"` 실패 상태로 전환, `IsDisposing`/`MarkDisposing()` 추가.
  - `OnlineBattleSessionCoordinator.cs`, `BattleBootstrapper.cs`: `MarkAndDestroySessionObject()`·`_isDisposing`으로 종료/취소 즉시 `IsDisposing` 표기 및 `AutoAssignOnlineConnectionTester` 제외 처리, `StartOnlineMatchmakingBattleWithDeckCardIds`의 `TryAttachToBattle` 실패 시 종료된 세션 정리, `ShowOnlineToast` 비활성 오브젝트 코루틴 가드 추가.
  - `OnlineBattleConnectionTesterTests.cs`: 회귀 테스트 3건 추가.
- **검증**: 격리 Unity 6000.3.12f1 EditMode 5개 클래스 **72/72 통과**(`TempBuild/PvpBattleEmptyStateFix_20261115/editmode.xml`), 대상 diff `git diff --check` 통과. 클라이언트 앱 재빌드 시 반영(서버·DB 변경 없음).

## 2026-11-15 반복 PvP 매칭 중 양쪽 기기 모두 매칭 대기 화면에서 멈추던 버그 수정 (AG-20261110-01)

- **원인**:
  1. 이전 전투 종료 후 `Draft_VSlice`로 돌아올 때 `OnlineBattleSessionCoordinator`가 이전 전투 WebSocket을 닫지 않고 유지했고, 다음 매칭 시작 시 `"상대를 찾는 중입니다..."` 오버레이를 먼저 띄운 뒤 `WebSocketBattleMessageSender.DisconnectAsync()`가 `ReceiveLoopAsync`와 겹친 상태에서 타임아웃 없는 `_socket.CloseAsync(..., CancellationToken.None)`를 호출해 유휴/반개방 소켓에서 `ConnectAsync()` 진입 자체가 막힐 수 있었다.
  2. 서버에서도 대기 취소/연결 종료 시 Close 프레임 응답과 `finally`의 DB 정리 사이에 인메모리 `BattleSessionManager` 상태와 DB `pvp_match_connections`가 어긋날 수 있었으며, `ResolveMatchForQueueAsync`가 DB `'active'` 행만 보고 죽은 대기 연결·예약을 걸러내지 않아 상대가 빈/분리된 `1/2` 방에 배정될 수 있었다.
- **수정**:
  - `WebSocketBattleMessageSender.cs`: `DisconnectAsync()`를 `CloseOutputAsync` + 1.5초(`DisconnectCloseTimeout`) 제한 대기로 바꾸고 의도적 종료 중 `ErrorReceived` 억제를 추가.
  - `OnlineBattleConnectionTester.cs`: `DisconnectAsync()` 시 즉시 이벤트 구독 해제 및 큐 정리(`DetachSender`, `ClearQueuedTransportMessages`), `_connectRequestGeneration`으로 취소 후 지연 연결 방지, 새 연결 시 `_defaultAutomaticallyReconnectDuringBattle` 및 좌석/큐 상태 초기화.
  - `OnlineBattleSessionCoordinator.cs`, `BattleBootstrapper.cs`: 전투 종료 후 `Draft_VSlice` 복귀 시 소켓 종료 및 `DisposeEndedSession()` 호출.
  - `BattleSession.cs`, `BattleSessionManager.cs`, `PvpMatchReservations.cs`, `Program.cs`: `PvpMatchmakingLivenessProbe`로 자문 락 내부에서 인메모리상 이미 닫힌 대기 연결·예약을 먼저 정리(`PruneDeadWaitingStateAsync`)하고, `JoinMatch` 시작 시 닫힌 대기 연결을 선제 해제(`SnapshotDeadWaitingConnectionsForAccount`)하며, `ResolveMatchForQueueAsync` 실패/취소 시 `ReleaseReservationsForConnectionAsync` 보조 정리를 추가.
- **검증**: `.NET 8` 서버 Release 빌드 오류 0, `Project333.AiChecks --opening-gold-only` 통과, 격리 `RunIsolatedRunAuthorityChecks.ps1` **132개 검증 + 재시작 검증 통과**(신규 stale 대기방 정리 및 2계정 3라운드 연속 취소/재매칭 WebSocket 검사 포함), 격리 Unity EditMode 온라인 관련 5개 클래스 **69/69 통과**(`TempBuild/PvpMatchmakingFix_20261115/editmode_v2.xml`). 클라이언트 앱 재빌드 + 서버 재배포 시 반영(DB 마이그레이션 없음).

## 2026-11-09 전투 씬(`Battle_VSlice`) `CombatLogText`를 아군 타일 이미지 오른쪽 및 상대 핸드 아래에 배치

- 요청(AG-20261109-05 / AG-20261109-06): 전투 씬에서 `CombatLogText`가 내 타일들의 타일 이미지 오른쪽에 위치하고 동시에 상대 핸드 밑에 배치되도록 조정.
- 수정: `OpponentHandPresenter.CardBottomDistanceFromTop`(`_topPadding + _cardSize.y`), `TileTextView.GetTileImageRectTransform()`, `BoardPresenter.TryGetPlayerTilesRightEdgeWorldPosition(out var rightEdgeWorld)`을 추가하고, `CombatLogTextView.ApplyRightOfPlayerTilesBelowOpponentHandLayout`에서 `CombatLogScrollArea`(및 `CombatLogText`)를 `anchorMin = anchorMax = (0.5, 1)`, `pivot = (0, 1)`로 설정해 가로 시작점(`anchoredPosition.x`)은 아군 전열 타일 이미지 우측 끝 + `_spacingRightOfPlayerTiles`(`20`, 1080p 기준 `-260`), 세로 상단(`anchoredPosition.y`)은 상대 핸드 하단 아래(`-(CardBottomDistanceFromTop + _spacingBelowOpponentHand) = -151.5`)에 맞춰 배치하도록 수정. `Assets/Battle_VSlice.unity`의 `CombatLogText` 및 `CombatLogTextView` 직렬화 값도 동기화.
- 검증: 격리 Unity 6000.3.12f1 EditMode `CombatLogAttackPreviewTests` **41/41 통과**(`TempBuild/CombatLogRightOfPlayerTiles_20261109/editmode.xml`).

## 2026-11-09 시작 화면(`GameStart_VSlice`) 게임 시작 버튼의 `'-3'`과 티켓 아이콘 사이 여백 제거

- 요청(AG-20261109-04): 시작 화면 게임 시작 버튼에서 `'-3'`과 티켓 아이콘 사이의 여백이 너무 커서 `"게임 시작 (-3[티켓아이콘])"` 형태로 밀착 표시되도록 조정.
- 수정: `GameStartSceneController.cs`의 `RefreshStartButtonLabelPresentation` 및 `LayoutStartButtonTicketCostWidgets`에서 접두 문구의 후행 공백을 제거(`"게임 시작 (-3"`)하고, `resizeTextForBestFit = false` + `effectiveFontSize` 직접 적용, 앞 라벨 `TextAnchor.MiddleRight` / 닫는 괄호 `TextAnchor.MiddleLeft` 정렬 및 `gap = 0f`으로 `'-3'`과 티켓 아이콘이 바로 맞닿도록 수정.
- 검증: 격리 Unity 6000.3.12f1 EditMode `GameStartRewardRecoveryTests` **10/10 통과**.

## 2026-11-09 신규 계정 생성 시 기본 게임 티켓 3개 지급

- 요청(AG-20261109-03): 계정을 새로 생성하면 한 런을 시작할 수 있도록 기본적으로 게임 티켓 3개를 가진 채 생성.
- 수정: `GuestAuthService.cs`에 `DefaultNewAccountTickets = 3`을 추가하고 `RegisterGameIdAsync` 및 `AuthenticateGoogleAsync`에서 `ResolveInt("PROJECT333_NEW_ACCOUNT_TICKETS", DefaultNewAccountTickets)`로 기본 티켓 3개를 지급하도록 변경, `docs/meta_rules.md` 및 `SingleLoginSessionChecks.cs` 갱신.
- 검증: `.NET 8` 서버 Release 빌드 오류 0, 격리 PostgreSQL 18 + 루프백 서버 `RunIsolatedRunAuthorityChecks.ps1 -SingleLoginOnly` **14/14 통과**. 운영 서버 재배포 시 반영(환경 파일에 `PROJECT333_NEW_ACCOUNT_TICKETS=0`이 설정되어 있지 않은지 함께 확인).

## 2026-11-09 덱 빌딩 씬(`DeckBuilding_VSlice`) 현재 덱 목록 `CardName`에서 `'- '` 접두사 제거

- 요청(AG-20261109-02): 덱 빌딩 씬의 현재 덱 목록 `CardName`에서 `'- '` 접두사를 제거해 `'1x 레드 드래곤'` 형식으로 표시.
- 수정: `DraftDeckListFormatter.BuildNameAndCostRows`에서 `linePrefix`를 `"- "` 대신 `string.Empty`로 전달하도록 변경하고 `DeckListCardHoldPreviewTests` 기대값을 갱신.
- 검증: 격리 Unity 6000.3.12f1 EditMode `DeckListCardHoldPreviewTests` **35/35 통과**.

## 2026-11-09 시작 화면(`GameStart_VSlice`) 게임 시작 버튼의 `'Tickets'` 텍스트를 티켓 아이콘 이미지로 대체

- 요청(AG-20261109-01): 시작 화면의 `'게임 시작 (-3 Tickets)'` 버튼에서 `'Tickets'` 텍스트를 게임 티켓 아이콘 이미지로 대체.
- 수정: `GameStartSceneController.cs` 및 `GameStartSceneController.TutorialPractice.cs`에 `RefreshStartButtonLabelPresentation`을 추가해 새 런 시작 상태일 때 `"게임 시작 (-3 "` + `ServerTicketIcon128` 스프라이트 + `")"`를 버튼 중앙에 인라인 배치하고, 이어하기/보상/튜토리얼 상태에서는 아이콘과 닫는 괄호를 숨기도록 구현.
- 검증: 격리 Unity 6000.3.12f1 EditMode `GameStartRewardRecoveryTests` **10/10 통과**.

## 2026-11-08 시작 화면(`GameStart_VSlice`) `ServerSettingsPanel` 기본 비활성화 처리

- 요청(AG-20261108-05): 시작 화면에서 `ServerSettingsPanel`이 보이지 않도록 숨김 처리.
- 수정: `GameStartSceneController.cs`에 `_showServerSettingsPanel`(기본 `false`)을 추가해 `RefreshServerSettingsPanelUi` 및 `ApplyServerSettingsPanelVisual`이 `_showServerSettingsPanel && _useServerAccount`를 따르도록 변경하고, `Assets/GameStart_VSlice.unity`의 `ServerSettingsPanel` `m_IsActive: 0`을 반영.
- 검증: 격리 Unity 6000.3.12f1 EditMode `AccountLoginGateLayoutTests` **9/9 통과**.

## 2026-11-08 튜토리얼 승리 직후 두 대사에서 개방방주 대사창 화면 하단 배치

- 요청(AG-20261108-04): 튜토리얼 5단계 승리 직후 TutorialCue.PracticeVictory 및 TutorialCue.PracticeVictoryIsolation 두 대사에서 개방방주 대사창이 중앙 승리 애니메이션을 가리지 않도록 화면 아래쪽으로 이동.
- 수정: TutorialSceneController.BattlePractice.cs의 RefreshBattlePracticeDialogueLayout에서 두 승리 큐일 때 대사창과 초상화를 화면 하단(y: .018f ~ .19f)에 배치하도록 수정 및 TutorialCombatBattleTests에 검증 추가.
- 검증: 격리 Unity 6000.3.12f1 EditMode TutorialCombatBattleTests **12/12 통과**(TempBuild/TutorialVictoryDialogueLayout_20261108/editmode.xml).

## 2026-11-08 튜토리얼 스켈레톤 아처 빨간색 활 문양 설명 대사 추가 및 챕터 6 인덱스 동기화

- 요청(AG-20261108-03): 튜토리얼 5단계 TutorialCue.DamageTypeColor 대사 다음에 스켈레톤 아처 카드 미리보기 창을 유지하면서 "스켈레톤 아처는 빨간색 활 문양이니까 원거리 공격 유닛이고, 일반 공격시 물리 데미지를 입힌다는 뜻이지." 대사를 추가.
- 수정: TutorialSession.cs에 동일 TutorialCue.DamageTypeColor 단계 추가 및 SixthChapterStep = 109 동기화, docs/tutorial_script_ko.md 갱신.
- 검증: 격리 Unity 6000.3.12f1 EditMode 3개 클래스(TutorialSessionTests, TutorialCombatBattleTests, TutorialUpgradePracticeTests) **56/56 통과**(TempBuild/TutorialArcherDamageTypeStep_20261108/editmode.xml).

## 2026-11-08 튜토리얼 소환물 미리보기 실습을 아군 스켈레톤 아처 전용으로 변경

- 요청(AG-20261108-02): 튜토리얼 5단계 소환물 미리보기 실습(TutorialAction.PreviewOccupant) 대사를 "소환물을 꾹 누르면 카드와 현재 상태를 자세히 볼 수 있네. 소환된 우리 스켈레톤 아처를 길게 눌러보게."로 변경하고, 초록색 하이라이트와 실습 판정을 아군 스켈레톤 아처에만 적용.
- 수정: TutorialSession.cs, TutorialSceneController.CombatPractice.cs, BattleBootstrapper.TutorialCombatPractice.cs, docs/tutorial_script_ko.md 수정 및 TutorialCombatBattleTests.PreviewOccupantRequiresPlayerSkeletonArcherAndIgnoresOtherOccupants 추가.
- 검증: 격리 Unity 6000.3.12f1 EditMode TutorialCombatBattleTests **12/12 통과**(TempBuild/TutorialArcherPreview_20261108/editmode.xml).

## 2026-11-08 튜토리얼 불필요 대사 2줄 제거 및 챕터 시작 인덱스 동기화

- 요청(AG-20261108-01): TutorialSession.cs의 빈 문자열 대사(Line 43)와 전투 골드 자원 중복 설명("새로운 전투가 시작되면 전투 자원도 새로 시작하네.", Line 98) 2개 항목 제거.
- 수정: TutorialSession.cs의 Steps 배열에서 해당 2줄을 제거하고, 챕터 시작 인덱스 상수(FirstChapterStep=4, SecondChapterStep=14, ThirdChapterStep=29, FourthChapterStep=44, FifthChapterStep=69, SixthChapterStep=108)를 단계를 맞추어 동기화.
- 검증: 격리 Unity 6000.3.12f1 EditMode 4개 클래스(TutorialSessionTests, TutorialCombatBattleTests, TutorialResourceBattleTests, TutorialUpgradePracticeTests) **61/61 통과**(TempBuild/TutorialStepSync_20261108/).

## 2026-11-07 튜토리얼 마나의 샘(건물) 이동 시도 시 이동 불가 안내창 표시 누락 수정

- 원인(`AG-20261107-02`): 튜토리얼 5단계에서 전열 차단 공격 시도(`TryAttackWithPlayerOccupant`)는 `catch (Exception ex)`에서 `if (_tutorialBattleEntry) ShowCommandErrorToast(ex.Message);`를 호출했으나, 이동 처리(`TryMovePlayerOccupant`)에는 해당 호출이 빠져 있어 마나의 샘(`ManaPond`) 이동 시도(`TutorialAction.AttemptBuildingMove`) 시 `"이 유닛은 이동 불가능합니다."` 안내창이 표시되지 않았다.
- 수정: `BattleBootstrapper.TryMovePlayerOccupant`의 `catch (Exception ex)` 블록에 `if (_tutorialBattleEntry) ShowCommandErrorToast(ex.Message);`를 추가하고, `BattlePlayerInputController.HandleTileClicked`에서 이동 실패 후 `!CanOccupantAct` 상태가 된 경우 선택 하이라이트(`ClearUnitSelection`)도 즉시 해제하도록 보완했다.
- 검증: 격리 Unity 6000.3.12f1 EditMode `TutorialCombatBattleTests` **11/11 통과**(`TempBuild/TutorialBuildingMoveToast_20261107/editmode.xml`). 클라이언트 앱 재빌드 필요, 서버 재배포·DB 마이그레이션 불필요.

## 2026-11-07 파이어볼로 원자력 발전소 파괴 시 모든 소환물에 파이어볼 이펙트가 재생되던 버그 수정

- 원인(`AG-20261107-01`): `BattleBootstrapper.PlaySpellEffectAnimationSequence`에서 `request.SpellEffectTargets`가 비어 있으면 `request.Impacts`의 모든 타일에 프레임 마법 이펙트(`firebolt`)를 재생했는데, 단일 대상 마법 `firebolt`가 `SpellEffectTargets`를 채우지 않아 피 1인 원자력 발전소(`NuclearPowerPlant`)를 파이어볼로 파괴할 때 연쇄 폭발(`BattleValueChangeCause.NuclearPowerPlant`)로 `request.Impacts`에 들어간 양측 전장 모든 소환물 타일에 파이어볼 애니메이션이 재생됐다.
- 수정: `BattleBootstrapper.cs`의 `BuildOnlineImpactAnimationRequest`, `BuildImpactAnimationRequest`, `TryPlayCardOnBoard`, `RunAiTurnSequence`에서 `SpellEffectId == FireboltSpellEffectId`일 때 파이어볼 대상 타일만 `request.SpellEffectTargets`에 추가하도록 수정했다.
- 검증: 격리 Unity 6000.3.12f1 EditMode `NuclearExplosionPresentationTests.FireboltDestroyingOwnNuclearPowerPlantTargetsOnlyThePlantForFireboltAnimation` 통과(`TempBuild/FireboltNuclearPlantFix_20261107/editmode_firebolt.xml`). 클라이언트 앱 재빌드 필요, 서버 재배포·DB 마이그레이션 불필요.

## 2026-11-03 전투기록 해골 아이콘 교체 및 #17~#20(자원·드로우·생성) 누르기 미리보기

- 사용자 확정(`AG-20261031-05`): `Skull.png`를 새 해골 그림(바깥 체크무늬 투명 처리, GUID `b5ff22930279cfb46a948783b7a926fa` 유지)으로 교체하고, 추천 2순위 전투기록 4종(#17 `ResourceGained`, #18 `ResourceSpent`는 출처 카드 1장 중앙 단독 표시; #19 `CardDrawn`, #20 `CardGenerated`는 `출처 카드 -> RightTriangle -> 드로우/생성 카드` 방향형 표시)을 구현했다.
- 비공개 원칙: #19 드로우 카드와 #20 생성 로봇 카드는 해당 플레이어 본인에게만 실제 카드를 공개하고, 상대방에게는 서버 `BattleSession.ProjectCombatLogForViewer`가 `OpponentCardBack2` 카드 뒷면(`HasCombatStats = false`, `TargetCardId = ""`)으로 치환해 전송한다. 로컬/튜토리얼 `TutorialCombatLogRecorder`도 Player 카드만 공개하고 AI 카드는 카드 뒷면으로 기록한다.
- 검증: `.NET 8` 서버 Release 빌드 오류 0, `Project333.AiChecks --combat-log-previews-only` 통과, 격리 Unity 6000.3.12f1 EditMode 5개 클래스 **188/188 통과**(`TempBuild/CombatLogResourceDraw_20261103/editmode2.xml`). 앱 재빌드 및 서버 재배포 필요, DB 마이그레이션 없음. [상세](combat_log_attack_preview.md#자원드로우생성-전투기록-누르기-미리보기-1720번-및-해골-아이콘-교체--2026-11-03).

## 2026-10-29 공격 전투기록 누르기 미리보기

사용자 확정: 공격 문장을 누르고 있는 동안 왼쪽 공격자·오른쪽 피격자 카드와 검 교차를 표시한다. 공격 **직전** 공격력/현재HP를 당시 원래 값과 비교해 초록/빨강/흰색으로 표시하고, 실제 피해 또는 사망 해골을3초만 표시한다. 상대 마스터 예시는 공격력3(33이 아님)으로 정정됐다. 누르기0.25초·드래그는 기존스크롤·해제/이탈/포커스 해제는 닫힘. 새 서버 갱신 중에도 처음 복사한 기록을 유지한다.

선택적 `SourcePreview/TargetPreview` DTO를 서버 기록·깊은 복사·전체JSON 복원·Unity 관점 투영과 로컬/튜토리얼 수집에 연결했다. 구 기록의 당시 수치는 추측하지 않으며 이번 단계는 공격 기록만 시각화한다. 기존33개 창/판정/손패 비공개 유지, 새PNG·사용자 씬/폰트 변경 없음. [수정 위치·규칙](combat_log_attack_preview.md).

검증: Unity 관련62개(최종 새15+일반 로컬 게이트웨이/콜백1+기존46), 실제 캡처3장과3.05초 경과 확인. .NET8 서버 오류0/기존nullable101; 오프라인 서버4시나리오·양좌석·사망/피해·손패 숨김·전체JSON복원 통과. 검증 중 UI Renderer 누락/float 경계와 테스트 폰트·컴파일 입력을 고친 이력은 세션 `CombatLogHoldPreview_20261029`에 보존했다. 실기기·SDK광고·운영 접속/배포는 별도. 앱 재빌드와 서버 재배포 필요, DB 마이그레이션 없음. 예약 해제.

## 2026-10-29 파이어월 마나4·즉시 피해

사용자 확정: 선택한5×1에 사용 즉시 및 다음2회 전역 턴 시작마다 마법 피해. 기본15/레벨당+1·현재 주문력·기존 방어/사망/유산 유지, 즉시 피해는 후속2회 횟수에서 제외한다. `FirewallEffectService`로 시전/턴 시작 피해를 공유하고 시전은 기존 SpellCast 큐만 사용해 중복 불꽃을 방지했다. 로컬/AI 팝업과 온라인 RuntimeId 보호, JSON·네이티브·검증기·미리보기/문서를 함께 갱신했다. 카드 아트·불꽃·씬은 변경하지 않았다.

격리 Unity 관련212개 통과(앞선176 + 최종 즉시피해12/연출24), .NET8 컴파일 오류0/기존 nullable101. 초기 테스트 컴파일2오류, 잘못된 tooltip overload1건과 검증 사본 누락 리소스14건을 고친 뒤 최종36/36 통과했다. 증거는 세션 `FirewallImmediate_20261029/tests2.xml`, `tests3.xml`, `verification.json`. SDK 광고·실기기·운영 배포는 미검증. 앱 재빌드/서버 재배포 필요, 새 DB 마이그레이션 없음. 예약 해제. [규칙·연결](firewall_presentation.md#즉시-피해-추가--2026-10-29).

## 2026-10-29 카드 드래그 중 손패 자동 접힘

사용자 확정: 펼친 손패에서 드래그하면 나머지 손패가 접히고, 카드를 손패로 되돌리면 즉시 펼쳐진다. 끌어내기/복귀를 반복할 수 있으며 복귀 후 놓으면 취소, 사용 성공 후에는 접힘 유지. 드래그 시작 위치·가로 범위를 고정하고140/70 경계 완충으로 접힘 배치에 따른 흔들림을 방지했다. 실제 드래그 카드의 크기/좌표는 유지하고 입력·뷰 취소/교체·동기 사용 중 원본 제거도 처리한다. 첫 접힌 손패의 드래그는 기존처럼 펼치기만 한다. `BattlePlayerInputController`, `HandPresenter` 및 기존 입력/드래그/스펠 검사3파일만 추가 수정. 새9 포함 격리 Unity **92/92** 통과, 앱·실기기·실서버 별도. 서버/DB·사용자 씬/폰트 쓰기 없음. [조절·판정·증거](compact_battle_hand.md#드래그-중-손패-접힘복귀-2026-10-29).

## 2026-10-29 내 손패 장수별 간격

사용자 확정: 장수별 간격을 Inspector에 노출하고 화면 SafeArea를 가로로 벗어날 때만 **간격을** 축소한다. 2~10장 기본값250/225/200/175/150/125/100/75/50, 카드1장은 중앙. HandPresenter의 새 `Spacing By Card Count`와 snapshot 깊은 복사/구 snapshot 누락 호환, 회전된 카드의 실제 피벗·선택 크기를 포함한 경계 계산을 추가했다. 기존 Min/Max/WidthFactor는 호환용 숨김이며 내 손패에서 무효; 상대 손패의 기존 API는 유지한다. 사용자 전투 씬·폰트·모래시계 위치·카드 그림은 수정하지 않았다. [설정/제한](compact_battle_hand.md#장수별-손패-간격과-화면-초과-조절-2026-10-29).

검증: 별도 Unity6000.3.12f1/D3D11에서 최종 배치·Inspector/기존 씬 호환 **31/31** 통과. 기존 접힘·드로우·드래그·상대 손패·마법 사용·임시 복제 검사 **41/43** 통과. 나머지2건은 모래시계가 카드 안에 있어야 한다는 예전 기대값과 현재 바깥으로 옮긴 위치의 충돌이며, 이번 수정 전 세 소스/배치 검사로 되돌린 검증 사본에서도 동일하게2건 실패했다. 모래시계 위치·검사는 변경하지 않았다. 실제 카드 렌더5장(2·5·10장, 좁은900px 및 선택1.75배)을 확인. 증거는 세션 `HandCountSpacing_20261029/tests.xml`, `final-layout.xml`, `baseline-hourglass.xml` 및 검증 사본 `Captures/HandCountSpacing_20261029/`. 광고 SDK 없는 별도 사본의 범위이며 앱 빌드·실기기·서버 접속은 수행하지 않았다.

## 10-24 이후 변경 — 현재 최종 동작

검사 수는 각 변경 당시의 격리 검증 기록이다. 아래 숫자를 합산해 전체 회귀 성공률로 표현하지 않는다. 이번 문서 갱신에서는 게임 테스트를 다시 실행하지 않았다.

| 범위 | 현재 동작·보존할 결정 | 기존 검증 / 상세 |
|---|---|---|
| 상대 카드 공개 | 상대가 사용한 카드 공개에 로봇 합체 이벤트를 포함. 공개 대기열이 남으면 승패 배너/화면 복귀가 먼저 끝내지 않게 처리. 상대 트랩 설치는 물음표/트랩 표시만, 발동은 실제 카드를 양측 공개. 일반 자기 사용은 제외 | 67/67. 환술 누락의 모든 실제 상황을 재현한 것은 아님. [상세](opponent_card_reveal.md) |
| 덱 목록 | 덱 빌딩·드래프트의 보이는 목록 기본 글자32pt. 사용자가 별도로 편집한 글자 크기는 보존 | 40/40. [덱 빌딩](deck_building_pixel_ui.md), [드래프트](draft_pixel_ui.md) |
| 승패 효과음 | 배너 시작에 Victory/Defeat MP3를 한 번 재생. 승리·패배 볼륨을 별도 설정하며 현재 **코드 초기값0.65/1**. 공통 효과음·마스터 볼륨을 각각 한 번 곱함 | 최초 음원12/12, 개별 볼륨 분리24/24는 당시 값의 검사. 현재0.65 문서 대조는 정적 확인. [볼륨 편집](battle_outcome_presentation.md#승리패배-볼륨을-따로-수정하기-2026-10-24-후속) |
| 튜토리얼 이전 | 다음 왼쪽 ‘이전’으로 방문한 대사만 복습. 완료된 실습/소환/자원/강화를 되돌리거나 재실행하지 않음. 복습 중 실습·초록 포커스 중단, 현재 위치 복귀 시 미완료 실습 요구 복원 | 74/74, 새11사례. 휴대폰 완주 별도. [구현](tutorial_implementation.md#대화-이전다음-이동-2026-10-24) |
| 임시 복제 | 손패·미리보기 오른쪽 위에 사용자 황금 모래시계. 미리보기 ‘임시 복제: 사용하지 않으면 이번 턴 종료 시 손패에서 사라집니다.’. 자기 턴 종료 확정 후 실제 제거된 RuntimeId만 **0.65초 회색 입자** 소멸 | 새8/8, 관련76/78 당시 기존 낙진 문구 검사2개 실패는 아래 참고. [표시·조절](compact_battle_hand.md#임시-복제-손패-표시와-소멸-2026-10-24) |
| 공통 스펠 사용 | 대상 없는 위쪽 드래그 스펠은 놓은 자리에서 푸른 조각으로 **0.145초** 분해. 응답 대기 중 원본을 숨기고 정지 사본 유지. 사용 확정 이벤트 즉시 시작하며 지진 등 전장 연출/손패 갱신 종료를 기다리지 않음. 거절 시 복원 | 지연 갱신 재현 후25/25. 초기0.58→0.29초는 이력이며 복원 금지. [상세](hand_spell_use_presentation.md) |
| 턴 시작 순서(10-26) | 준비/기본골드 → 직접파괴 → 낙진/시한폭탄/파이어월·생화학폭탄 → 살아남은 소환물 생산/지속마법 지급·기간 → 전력소모 → 공장 → 드로우 → 마왕 부활/일반 봉인 → Main. 지속 피해에 죽은 생산물은 자원도 내지 않음. 기존 첫3/4골드와 드로우1·전력의 골드 대체 유지 | 관련330/330·서버 컴파일 오류0. 원본 테스트13실패 재현. 온라인 반영 시 서버 재배포, 로컬/튜토리얼 반영 시 사용자 앱 빌드 필요. DB 마이그레이션 없음. [규칙](battle_rules.md#turn-structure), [계약](implementation_contract.md#turn-structure) |
| 타일 지속 피해 범위 밖 빈 타일 우선(10-26) | AI 전장에 활성 생화학폭탄·파이어월이 있고 범위 밖 빈 타일이 있으면 범위 안 소환 후보를 제외(`AiActionGenerator`)하고, 턴 종료 전 범위 안 이동 가능 아군 유닛(마스터 제외)을 실제 생존/HP 이득 확인 시 안전 빈 타일로 대피(`AiDecisionService.RequiredHazardEscape`, `AiMovementPolicy`). 광마 등 광폭화 유닛의 폭탄 자해 소환·잔류 방지, 안전 빈 타일이 없을 때는 기존 가치 비교 유지 | AI EditMode 20개 클래스 **385/385 통과**(신규7사례 포함), 서버 컴파일 오류0(기존 경고101). 온라인 반영 시 서버 재배포 필요. [상세](pve_ai.md#타일-지속-피해-범위-밖-빈-타일-우선-2026-10-26) |
| 환술 긴급 방어 마스터 체력 고정(10-26) | `AiPositionEvaluator.HuanShuDisruptionValue`에서 긴급 방어 보너스(`ownMasterExposureHp <= damage * 2`, `60 × diversionChance × min(1, damage / ownMasterExposureHp)`)를 행동 후 `master.CurrentHp` 대신 의사결정 시작 시점 마스터 체력(`ownMasterExposureHp`)으로 평가. 이미 환술에 걸린 고화력 적이 있을 때 AI 마스터가 반격 자해로 체력 경계를 넘어 가짜 점수를 얻는 공격 방지, 실제 위기 체력에서 손패 환술 시전 보너스는 유지 | AI EditMode 8개 클래스 **206/206 통과**(신규3사례 포함), 서버 컴파일 오류0(기존 경고101), `AiChecks` 통과. 온라인 반영 시 서버 재배포 필요. [상세](pve_ai.md#환술-긴급-방어-가치의-의사결정-시작-마스터-체력-고정-2026-10-26) |
| 공통 공격력·최대 체력 증가 | 대환단 전용 형태를 재사용해 모든 소환물에 공격력 빨강/최대 체력 초록/둘 다 노랑으로0.62초 비차단 재생. RuntimeId별 이전 확정 상태와 비교해 광역/양쪽/유닛·건물·마스터에 적용. 회복·첫 표시·재접속은 제외. 대환단 기본+30은 자기 마스터 빨강 | 공통8사례(기존3이관+신규5)+관련 **68/68 통과**, 실제3색 PNG 확인. 전투 규칙/새 예시 카드·서버 변경 없음. [상세](stat_increase_presentation.md) |
| 트랩 입력 | 트랩5종도 마스터 지정 대신 위쪽 허공 드래그와 같은0.145초 연출. 기존 무료 설치·중복 제한·살아 있는 마스터·발동 비용 유지. 일반 설치 ACK는 자기 미확정 트랩만 제출 순서로 연결 | 37/37. 상대 트랩 정보나 DTO를 새로 노출하지 않음. [상세](hand_spell_use_presentation.md) |
| 덱·상대 손패 편집 | 기존 Player/OpponentDeck 루트·6장 이미지/RectTransform을 Play에서 덮어쓰지 않음. 비어 있는 이미지에만 기본 뒷면 적용. 상대 손패는 이미지 보존, 수량별 부채꼴 정렬 유지 | 관련41/41, 이후 정리 보완한 검사15/15. Play 밖에서 편집·씬 저장 필요. [편집법](editable_scene_layouts.md#덱상대-손패의-카드-뒷면-편집-2026-10-25) |
| 내 덱 드로우 | 자기 실제 드로우만 오른쪽 아래 실제 PlayerDeck에서 뒤집히며 손패로 이동. **0.38초 / 묶음 간격0.07초**. 실제 입력 객체는 슬롯에 남으며 RuntimeId로 숨김/복구. 최초·재접속 손패/상대 드로우/임시 생성/멀리건 교체 제외 | 최초49/49와 렌더, 배율 어긋남 회귀78/78. 당시 실전17·19턴의 정확한 트리거는 미확정. [상세](hand_draw_presentation.md) |
| 드로우 출발점 캐시 | 전투 손패 Presenter가 출발 Pose를 공유·재사용. 화면/안전 영역/덱·부모 변환/Canvas/스프라이트/카메라 정보 변경 때만 재변환. 취소·재접속 시 초기화. **도착점**은 움직이는 손패를 계속 따름 | 최신83/83. 고정 배치100조회→전체 출발 변환1회. FPS/CPU 개선 실측은 아님. 10-25 무조건 매 프레임 출발 재변환은 이 방식으로 대체됨. [상세](hand_draw_presentation.md#출발-좌표-캐시-2026-10-26) |
| 반격 뒤 Idle | 방어/무적으로 피해0인 생존 반격자도 현재 RuntimeId를 확인해 Idle 복귀. 공격자 사망 조기 종료 전에 처리하고, 죽은 반격자의 Death는 유지. 오크 족장 등 사용자 클립은 수정하지 않음 | 재현3/3, 관련 **고유41개** 최종 통과(36/41 후 누락 자산 보완한5/5의 합집합). 한 번에41/41인 XML은 아님. [상세](counterattack_presentation.md) |
| 시간 만료 턴 전달 | 서버가 일반 자동 턴 종료 시 다음 타이머를 먼저 예약하고 각 접속자에 이벤트→전용 StateView를 병렬 전달한 뒤 감사/DB 작업 대기. 종료된 전투의 최종 상태는 결과 저장 후 전달. 규칙·시간·비공개 필터는 유지 | 오프라인 실제 처리 함수16/16, 빌드 오류0. 운영 적용 여부 별도. [서버 변경](turn_timeout_handoff.md) |

## 수정 위치를 빠르게 찾기

아래 경로는 활성 저장소 루트 기준이다. 전체 연출을 타일 인덱스/CardId만으로 추적하도록 바꾸지 않는다.

| 작업 | 주요 소스 / 테스트 |
|---|---|
| 상대 공개·결과 순서 | `Runtime/Presentation/Battle/`의 `OpponentPlayedCardRevealRules.cs`, `BattleOutcomeTextView.cs`, `BattleBootstrapper.cs`; `OpponentCardRevealQueueTests.cs`, `OpponentPlayedCardRevealRulesTests.cs` |
| 튜토리얼 복습 | `Runtime/Presentation/Tutorial/TutorialSceneController.Navigation.cs`, `Runtime/Application/Tutorial/TutorialSession.cs` |
| 임시 복제 | `Runtime/Presentation/Hand/HandPresenter.TemporaryReplicate.cs`, `TemporaryReplicateHourglass.cs`, `TemporaryReplicateDissolveView.cs`; `TemporaryReplicatePresentationTests.cs` |
| 스펠 사용·트랩·능력치 증가 | `Runtime/Presentation/Hand/HandPresenter.SpellCardUse.cs`, `HandCardTextView.SpellCardUse.cs`, `SpellCardUseVfx.cs`; `Runtime/Presentation/Battle/OccupantStatIncreaseVfx.cs`, `BattleScreenPresenter.cs`, `BattleBootstrapper.cs`; `SpellCardUsePresentationTests.cs`, `OccupantStatIncreasePresentationTests.cs` |
| 내 드로우 | `Runtime/Presentation/Hand/HandPresenter.Draw.cs`, `CardDrawFlight.cs`, `CardDrawOriginCache.cs`, `HandCardTextView.Draw.cs`; `HandDrawPresentationTests.cs`, `CardDrawOriginCacheTests.cs` |
| 덱·상대 손패 | `Runtime/Presentation/Hand/PlayerDeckPresenter.cs`, `OpponentDeckPresenter.cs`, `OpponentHandPresenter.cs`; `PlayerDeckPresenterTests.cs`, `OpponentHandPresenterTests.cs` |
| 반격 복귀 | `Runtime/Presentation/Battle/BattleBootstrapper.cs`의 `PlayAttackAnimationSequence`; `CounterattackIdleRecoveryTests.cs` |
| 시간 만료 전달 | `Server/Project333.PvpServer/Program.cs`의 `ResolveTurnTimeoutAsync`/`BroadcastTurnTransitionAsync`; `Server/Project333.AiChecks/TurnTimeoutDeliveryChecks.cs`, 필터 `--turn-timeout-delivery-only` |

표의 `Runtime/`는 `Assets/Project333/Runtime/`, 파일명만 적은 Unity 테스트는 `Assets/Project333/Tests/EditMode/` 아래다. 실제 파일 존재와 참조를 확인한 뒤 편집한다. 자세한 실패→수정→검증 이력은 [codex_handoff](codex_handoff.md)의10-24~26절을 선택해 읽는다.

## 구현 완료와 실제 반영 구분

| 대상 | 현재 확인 범위 / 다음 행동 |
|---|---|
| 클라이언트 연출·UI | 소스와 변경별 격리 검사 완료. 최신 설치 앱 BuildId·휴대폰 확인은 미확인. **사용자가** 앱 빌드·설치, 에이전트는 요청 없이 APK/PC 앱을 만들거나 설치하지 않음. 위 클라이언트 연출만으로 서버 재배포/마이그레이션 불필요 |
| 서버 턴 만료 수정 | 커밋에 포함되었지만 운영 release가 이 코드를 실행하는지는 재확인 필요. 반영하려면 서버 publish·배포·재시작. 이 수정 자체에는 새 SQL이나 새 클라이언트 불필요 |
| 단일 로그인 | 소스 최신 SQL은 `0025_single_login_family.sql`. 마지막 명시적 운영 DB 출력0024는 과거 이전 당시 기록. 이후 사용자가 로그인 교체를 관측했으므로 ‘0025 미적용’으로 단정하지 않음. 운영 migration/release와 호환 묶음 먼저 확인 |
| 운영·백업 | 운영 `https://api.after333.com`, WSS `/battle`, DB `project333_live`. `api-staging`은 옛 시험 주소. Lightsail 이전·21시 백업·격리 복원은 [날짜가 있는 기록](current_project_status.md)이며 오늘 원격 재확인한 상태가 아님 |

## 남은 확인과 보존 제약

- 기존 `CardPreviewDetailsTests`의 낙진2개 기대 문구(중첩/영구 관련)는 10-26에 현재 확정 툴팁 ‘양쪽 턴 시작마다 10의 고정 피해를 받는다.’ 기준으로 갱신해 격리 Unity 15/15(관련 미리보기·손패 8개 클래스 113/113) 통과를 확인했다. 별도로 `OccupantStatusTooltipCatalogTests`에는 소환물 아래 부착 디버프 제목을 예전 ‘낙진’으로 기대하는 검사 4건(현재 코드는 ‘낙진: 양쪽 턴 시작마다 10의 고정 피해를 입는다.’)이 남아 있으므로, 현재 문구를 예전 문자열로 되돌리거나 전체 테스트 통과로 확대 해석하지 않는다.
- SDK 없는 검증 사본에서 native LevelPlay를 제외한 검사 이력이 있다. 광고·Google 실제 제공자·운영 네트워크를 검증한 결과로 확대하지 않는다. 메인 프로젝트 SDK는 보존한다.
- 검증 파일 일부는 Git 밖의 로컬 세션 폴더에 있다. 예: `DrawOriginCache_20261026/Final.xml`·`verification.json`, `CounterIdleBug_20261025/Final.xml`·`SwapCompleted.xml`, `TurnTimeoutHandoff_20261025/Final16.log`. 상세 위치는 handoff에 있다. 다른 PC에서 없으면 문서 기록과 원본 검사 코드를 구별하고 필요한 범위만 재검증한다.
- 사용자 Editor의 Play 중단·씬 강제 저장·전체 UI 재생성은 하지 않는다. 수동 덱 배치/이미지, GaebangChief Idle, 현재 오크 족장/용 애니메이션과 `.meta`를 보존한다. RuntimeId 기반 손패·소환물 신원, 서버 권위·비공개 투영, 튜토리얼 로컬 격리를 유지한다.
- 서버 부팅 자동 시작/자동 재시작, GitHub Actions, 전투 기록 자동 정리는 보류다. 문서 인계를 운영 변경·커밋/push·새 기능 승인으로 해석하지 않는다. 게임 규칙을 바꾸지 않는 문서 정리에는 게임 테스트를 반복하지 않는다.

## Antigravity 첫 요청 예시

```text
C:/Project_333에서 시작해. AGENTS.md, PROGRESS.md, docs/conversation_decisions.md의 작업 선호·보류 사항,
docs/antigravity_handoff.md를 먼저 읽어. 이전 Codex 채팅이나 메모리를 공유한다고 가정하지 마.
현재 branch/HEAD, git status와 등록 worktree를 확인하고 읽은 문서·현재 상태·미확인 사항을 짧게 알려줘.
사용자 변경을 보존하고, 이번에 내가 요청한 작업의 파일 범위만 PROGRESS에 예약한 뒤 진행해.
같은 checkout에는 한 에이전트만 쓰고, 완료하면 소스·검증·앱 설치·서버 배포·DB 적용 상태를 구분해 기록해.
```

이 요청 뒤에 실제로 맡길 한 가지 작업을 덧붙인다. 이 문서를 읽는 것만으로 자동 재배포하거나 위 미검증 항목 전부를 실행하게 하지 않는다.


## 2026-10-28 추가 — 보상 상자 임시 개봉음

`RunRewardRevealView`에서 개봉이 실제 시작될 때만 `GoldSound.mp3`를 한 번 재생한다. `OpeningSoundResourcePath`와 `OpeningSoundVolume`(0.3)으로 전용 음원 교체·음량 조절, 공통 마스터/효과음 설정 준수. 골드 버튼 음원 자체와 서버 보상 규칙은 변경하지 않았다. 변경 파일 별도 C# 컴파일 오류0/경고0 및 음원/메타 경로 정적 확인; Unity Play/실기기 청취 미실행. 사용자 앱 재빌드 필요, 서버/DB 작업 없음. [설정·교체](audio_settings.md#런-보상-상자-개봉-효과음-2026-10-28). 작업 예약 해제.


## 2026-10-28 추가 — 특수효과 목록 최신화

[special_effects.md](special_effects.md)를 현재 카드60종·전투 규칙·공통 능력/상태 카탈로그와 정적 대조했다. 맨 앞에 공통17종(낙진 포함)과 현재 보유 카드, 방전/망각/봉인/환술/낙진/스턴/빙결, 전용 효과 구분을 추가했다. 파이어월 기본15 예시, 트랩 허공 드래그, 턴 시작10단계, 대환단 공격력만 증가·임시 복제 표시 등을 갱신했다. 일반 봉인·은신·추가 공격·기본 무적의 현재 카드 미할당을 구분한다. 부착 낙진 제목의 기존 ‘이름만’ 문서와 실제 카탈로그 차이 및 환술 아군 피해의 흡혈 주의는 숨기지 않고 유지했다. 문서/링크/diff 정적 검증, 전투 테스트 재실행 없음. 코드·카드·서버·DB·앱 변경 없음. 예약 해제.


## 2026-10-28 추가 — 욕망의 단지·자동 공통 사용 연출

JarOfGreed/중립레어/골드1/즉시2드로우, 후속 요청으로 덱빌딩On·보상Off·강화불가. 사용자 PNG 보존, native 자산/카탈로그·생성 도구/메타 추가. `SpellCardUseRules.IsUntargeted`를 입력과 시전이 함께 사용해 새 대상 없는 마법에도 자동 공통 푸른 조각 연출을 적용한다. 타일 대상 마법·로봇 합체 입력은 유지. 공유 코드+실제 서버 보상 필터18/18, 서버 컴파일0오류/101경고, 런타임 별도컴파일0오류/88경고(LevelPlay별도 제외), 생성기/Unity조건부검사·기존공통연출테스트 소스0오류/0경고. Unity초기로드 정체로 native import/Play 연출 실행 미완료; native자산은 기존 직렬화 형식으로 작성·정적검증. 사용자 앱 재빌드와 온라인 서버/Data 재배포 필요·DB migration 없음. 작업 예약 해제. [전체 근거](jar_of_greed.md).


## 2026-10-28 추가 — 공격 잔여 점·스탯창 크기 (AttackReadyDot_20261028)

TileTextView의 Occupant Stats 크기112×26/폰트18/아이콘16×16은 유지하고 사용자 조절 방법(예:150×34/24/20×20)을 [stat_bar_authoring.md](stat_bar_authoring.md)에 기록했다. 자식 Text/RectTransform이나 코드 초기값만 수정하면 기존 씬 값이 유지/덮어쓰기되는 점도 설명한다.

스탯창 오른쪽에 기본8px 초록 원을 공유 Sprite로 생성, Show/Size/Color 필드 추가. OccupantAttackReadiness는 내 Main·생존 아군·잔여 공격·양수 공격력·소환 제한/방전/봉인/스턴/빙결 해제를 확인하며 마스터/공격 가능 건물 포함. 특정 대상/자원 지불 보증은 아니다. BoardPresenter가 같은 투영 스냅샷을 SetAttackIndicatorBattle로 제공하므로 어느 온라인 좌석도 내 편만 표시한다. 수치 영역은 점용 공간을 항상 예약하고 너비/높이 변경을 반영, sorting4950/입력 비차단 유지. 기존 씬·자산 편집 보존.

실제 분리 Unity6000.3.12f1 D3D11 **32/32 통과**: 조건17 + 새 실제 Play/Canvas2 + 기존 TileVisualSwap5/StatIncrease8. 별도 실제 공유 AttackService/TurnStartService·StateView projector17/17, Unity DLL 참조 런타임 별도 컴파일0오류/88경고. 검증 사본에서만 누락된 LevelPlay SDK 경로를 제외; 활성 프로젝트 광고 SDK는 변경 없음. 초기 테스트 사본 경로/SDK 누락 실패는 유지했으며 수정 뒤 실행 결과만 최종으로 기록. 단순 컴파일만으로 Unity 실행 성공을 주장한 것이 아님. 앱 빌드/실기기/서버·DB·커밋 없음; 사용자 앱 재빌드 필요. 작업 예약 해제.


## 2026-10-28 추가 — 스탯 아이콘·숫자 중앙 정렬 (CenteredStats_20261028)

체력·ATK 문양도 숫자와 함께 중앙에 오도록 후속 요청 반영. TileTextView가 HP/ATK 각 아이콘+숫자를 하나의 줄로 계산해 고정 초록 점 영역을 제외한 공간의 중앙에 배치한다. 각 TMP도 Center, 실제 preferredWidth로 자릿수 갱신 즉시 재중앙화. 좁으면 묶음만 비율 축소, 점 배치 코드/표시 조건·사용자 씬 크기/폰트 보존. 숫자 바인딩 뒤·상태색 적용 전 layout을 계산해 방전/봉인의 회색을 덮어쓰지 않는다. 기존 UI 검사에 전체 묶음 중앙·자리수 변화·점 고정·방전 색 복구 검증 추가. 초기15/15 뒤 색 적용 순서를 보완하고 최종 실제 분리 Unity15/15(Play/Canvas2·이동교환5·스탯상승8) 재통과. 사용자 앱 재빌드 필요, 서버/DB 변경 없음. [편집 문서](stat_bar_authoring.md). 예약 해제.


## 2026-10-28 추가 — 서버 AI 턴 종료 `처리 중...` 후속 (AiTurnTimerPadding_20261028)

사용자는10-25 서버 수정 재배포 완료 후에도 PvP 서버 AI의 자기10·12턴 무행동 만료에서3~7초 처리 중을 보고했다. 별도 클라이언트 원인 재현: 서버의 AI 연출 보정 deadline(예:73+7=80초)을 OnlineBattleConnectionTester가 명목73초로 잘라 UI가 먼저0이 됐다. 실제 deadline 기반 계산으로 변경, 서버 스냅샷의 남은 시간을 기준으로 기존 기기 시계 역행 보호 유지. 턴/연출 규칙·UI 안내 문구·서버는 변경 없음. 수정 전 신규13중9실패, 수정 후 실제 분리 Unity46/46(신규13/기존연결10/AI페이싱23), 현재 소스·테스트 해시 일치. 사용자 앱 재빌드/설치 필요, 이번 수정의 서버 재배포·DB migration 불필요. 방금 실전 로그/기기 확인은 미수집이므로 모든 지연의 원인으로 단정하지 않는다. [근거/반영/확인법](turn_timeout_handoff.md). 예약 해제.


## 2026-10-28 추가 — 공격 방식 아이콘10행 (StatIcons10Rows_20261028)

사용자 현재 검/활/지팡이9×8 도안을 각각9×10으로 확장했다. TileTextView의 세 `new[]` 배열만 수정, 기존 색·아이콘 표시 크기·중앙 정렬·초록 점 유지. CreateIconSprite의 rows.Count 계산 그대로. 사용자 기존 도안 순서 보존하며 검신/활곡선/지팡이 손잡이 부분2행씩 추가. 행/열 길이·diff 정적 검증, Unity/앱 실행 미검증. 편집/캐시 갱신 안내는 [스탯창 문서](stat_bar_authoring.md). 예약 해제.


## 2026-10-29 추가 — 두 쉴드 사용자 시트·고정 크기 (FixedShields_20261029)

사용자 ManaShiled.png(3072×512,6컷), PlasmaShiled.png(4096×512,8컷)을 기존 SpellEffects/.../Formation.png에 바이트 그대로 연결했다. Unity 네이티브 SpriteDataProvider/전체 capability 검사 후 한 줄512셀로 재슬라이스; textureGUID와 유지되는 Formation_N spriteID 보존, Point/FullRect/max4096. 메타 텍스트 편집 없음. 카드 그림/카드 규칙은 변경 없음.

두 Vfx는 FixedFrameSize512 UI단위 고정, 몸체 alphaBounds/대각선/폭·높이별 확대 및 프레임별 접지 측정 제거. 독립 Canvas4908 유지,512셀 아래16px 발 기준점만 추적하며 소환물 스케일/반전은 상속하지 않는다. 기존12fps/fade.15/opacity/성공 이벤트/대상 신원·취소·busy를 유지; Mana6컷이라 총.65초, Plasma8컷.817초. 미래 크기 편집은 각 Vfx의 FixedFrameSize.

실제 분리 Unity6000.3.12f1 D3D11 최종28/28(네이티브12+연출16) 및 양쪽4종16장 렌더 확인. 첫26/28의2실패는 현재1086×1448 카드 아트에 대한 구512 기대값; 아트는 그대로 두고 whole authored dimensions로 수정. 이후256에서28통과했으나 작은 렌더를 확인해512+발밑 앵커로 최종 재검사28통과. 현재 소스/PNG/native meta/검사 해시가 실행 사본과 동일. 앱 재빌드 필요·운영/서버/DB 변경 없음. [마나 상세](mana_shield_presentation.md), [플라즈마 상세](plasma_shield_presentation.md). 예약 해제.


## 2026-10-29 — 마나 쉴드 두 번째 첨부 시트

ManaShiled.png 추가 원본으로 ManaShield/Formation.png만 교체(SHA256 BEAF4201E0C4E8631F29280FE58590C81F2F3FF7B9427D194D3B0470C2DAB91F). 같은3072×512·6컷이므로 meta/GUID/슬라이스 불변. 기존 고정512·12fps·발밑 기준점/소유자/취소 처리 유지. 관련 격리 Unity14/14 통과, 앱/실기기 별도·서버 변경 없음. 위치는 두 Vfx.cs의 UpdateLayout anchoredPosition에 Vector2 UI오프셋을 더해 사용자가 편집할 수 있다고 안내했으며 위치 코드를 대신 변경하지 않았다. [예시](mana_shield_presentation.md#애니메이션-위치-직접-조절).


## 2026-10-29 — PvP AI 매칭 타이머 정체

일반 PvP20초 이후 무한 대기 보고를 점검해, 같은MatchId로 재생성된 방의 AI 타이머 등록이 옛 방의 문자열 키에 거부되는 경로를 재현했다. `PvpAiFallbackScheduler`가 방 객체별 소유권/종료 후 접속 재확인·재등록과1초 재시도를 담당하고 Program은 기존 DB 승격/상태 발송 콜백을 유지한다. 최초20초·DB 실대기 검증/사람 예약 우선/재접속70초는 유지. 서버 컴파일 오류0·기존경고101, 새 오프라인 타이머6그룹(교체100회·동시200+200회)+기존 재접속10그룹 통과. 당시 운영 로그 없이 보고 사례의 원인까지 확정한 것은 아니다. 소스 완료·운영 재배포/실전 별도, 앱 재빌드/DB마이그레이션 불필요. [원인·증거·명령](battle_modes.md#ai-매칭-타이머-세션-교체-경쟁-수정-2026-10-29).


## 2026-10-29 — 유산(Legacy)

공통 키워드18번째. 툴팁 “사망/파괴 시 효과를 발동한다.”. 좀비·스켈레톤 아처·스켈레톤은 사망/직접 파괴 시 현재 소유자1드로우(강화 무관), 원전 폭발은 기존30물리를 유산으로 통합·전력+3 유지. LegacyRules 등록표와 CardDefinition/OccupantState 파생 보유값, 공통 제거/연쇄 큐·드로우 이벤트 사용. 억제·반환/합체/이동 제외·손패 제한·덱 소진과 동시 사망 승패 처리. JSON/4native 설명/검증·공통미리보기 갱신. 카드PNG/애니메이션·수치/강화는 보존. 새24 포함 관련226검사 통과, 서버0오류/101기존경고. 아처는 현재 사용자의 전용 컨트롤러/Idle을 보존하도록 옛 공유-Skeleton 가정의 자산 검사 갱신. 소스 완료·클라이언트빌드/서버배포/실기기 별도, DB마이그레이션 없음. [검증](special_effects.md#2026-10-29-유산-검증).


## 2026-10-30 — CombatLogIcons_20261030

사용자 첨부 해골/교차 검 PNG를 UI/CombatLog Resources에 원본 그대로 추가하고 기존 벡터 아이콘을 대체했다. 비율 유지·기존140/166영역, 피해 문양·3초 표시·사용자 글꼴/씬 유지. 동일 뷰의 피해↔해골 전환 시 텍스처 재질 갱신을 연결했다. Unity 생성 Single Sprite 메타·최대512·알파 사용. 별도 Unity6000.3.12f1/D3D11 기존 미리보기 검사 **16/16 통과**, 임포트·렌더 캡처 확인. 세션 CombatLogIcons_20261030/{import.log,tests.xml,tests.log,Captures,verification.json}에 증거. SDK 광고·실기기·앱 빌드·운영 배포/DB 미수행. 앱 재빌드 필요, 서버/마이그레이션 불필요. 예약 해제. [편집 위치](combat_log_attack_preview.md#전투기록-아이콘-교체--2026-10-30).

## 2026-10-30 — 전투기록 #2, #3, #10, #21~#34 단일 카드 길게 누르기 미리보기 (`AG-20261030-02`)

사용자 확정: 전투기록 카탈로그 46종 중 **#2 유닛 소환(`UnitSummoned`)**, **#3 건물 건설(`BuildingConstructed`)**, **#10 액티브 효과 발동(`ActiveEffectActivated`)**, **#21~#34 상태 부여·해제 14종(`DrainedApplied/Cleared`, `ErasureApplied/Cleared`, `StunApplied/Cleared`, `FreezeApplied/Cleared`, `SealboundApplied/Released`, `HidingApplied/Revealed`, `HuanShuApplied/Cleared`)** 총 17종에 대해 문장을 0.25초 이상 길게 누르면 화면 중앙(`(0, 20)`)에 해당 카드 1장만 표시한다. 두 번째 카드·검 교차·피해/사망 마커는 숨기고 카드 하단에 소유자 라벨(`플레이어`/`상대방`)을 표시한다.

당시 공격력/체력 시점 및 색상 규칙:
- 모든 전투기록 미리보기는 기록 당시의 공격력(`Attack`)·체력(`Hp`)을 해당 카드의 원래 공격력(`OriginalAttack`)·원래 최대 체력(`OriginalMaxHp`, 기본 수치 + 영구 강화 보너스)과 비교해 높으면 초록(`#56F06F`), 낮으면 빨강(`#FF5B5B`), 같으면 흰색으로 표시한다.
- **#2 유닛 소환 · #3 건물 건설**: 손패에 있을 당시 수치(`OriginalAttack` / `OriginalMaxHp`, 전장 오라나 소환 트랩 피해 적용 전)를 `SourcePreview`에 기록한다.
- **#10 액티브 효과 발동**: 액티브 발동 직전(`before`) 소환물 수치를 `SourcePreview`에 기록한다.
- **#21~#34 상태 부여·해제 14종**: 상태 부여/해제 직후(`after`) 소환물 수치를 `TargetPreview`에 기록한다(예: 망각 부여 시 골드 비례 공격력이 제거된 수치, 망각 해제 시 복구된 초록색 수치).

구현 및 검증: `BattleCombatLogEntryDto`, `CombatLogAttackPreview`, `CombatLogHoldTarget`, `BattleBootstrapper(.CombatHistory)`, `TutorialCombatLogRecorder`, `BattleSession`을 확장하고 `docs/combat_log_catalog.md`, `docs/combat_log_attack_preview.md`를 갱신했다. `.NET8` 서버 Release 빌드 **0 오류**, `Project333.AiChecks --combat-log-previews-only` **PASS**(공격 4종 + 단일 카드 17종, 양 좌석 관점 투영, 비공개 손패 보호, 전체 스냅샷 JSON 복원), 격리 Unity 6000.3.12f1 EditMode(`CombatLogAttackPreviewTests`, `TutorialCombatLogRecorderTests`, `BattleCombatLogEntryFormatterTests`) **49/49 통과**(`TempBuild/CombatLogSinglePreview_20261030/editmode.xml`). 클라이언트 앱 재빌드 및 온라인 반영 시 서버 재배포 필요, DB 마이그레이션 없음. 예약 해제. [상세](combat_log_attack_preview.md#단일-카드-전투기록-미리보기-2-3-10-2134--2026-10-30).

## 2026-10-31 — 전투기록 피해 폭발 아이콘(`DamageBurst.png`) 교체 (`AG-20261031-01`)

사용자 첨부 폭발 PNG(1024×1024 RGBA)를 원본 바이트 그대로 `Assets/Project333/Resources/Project333/UI/CombatLog/DamageBurst.png`에 추가하고 `CombatLogSymbolGraphic`의 `Symbol.Damage`가 해당 스프라이트를 로드해 그리도록 연결했다(스프라이트 미존재 시 기존 벡터 폭발 fallback 유지). 피해 텍스트(`-3` 등)의 글꼴·크기 편집 위치(`CombatLogAttackPreview.cs` `MakePanel`의 `p.Damage = Label(p.Marker.transform, "Damage", font, 65);`)를 문서와 응답에 안내했다. 격리 Unity 6000.3.12f1 EditMode `CombatLogAttackPreviewTests` **18/18 통과**(`TempBuild/CombatLogDamageIcon_20261031/editmode.xml`) 및 실제 렌더 캡처(`01-damage.png`) 확인. 클라이언트 앱 재빌드 필요, 서버/DB 변경 없음. 예약 해제. [편집 위치](combat_log_attack_preview.md#전투기록-아이콘-교체--2026-10-30--2026-10-31).

## 2026-10-31 — 전투기록 #7, #8, #9, #11, #12, #14, #41 길게 누르기 미리보기 (`AG-20261031-02`)

사용자 확정: **#7 마법 카드 사용(`SpellCast`)**, **#11 일반 공격·반격 이외의 피해(`Damage` — 대안 B)** 및 연관된 **#8 공격력 증가(`AttackBuffApplied`)**, **#9 파괴 표식 부여(`DestructionMarked`)**, **#12 체력 회복(`Healing`)**, **#14 파괴 표식에 의한 파괴(`DestroyedByMark`)**, **#41 트랩 발동(`TrapTriggered`)**을 0.25초 이상 길게 누르면 하스스톤 형식의 시각화를 표시한다:
- **비대상 마법**(마정석, 마정석 꾸러미, 욕망의 단지, 초소형 발전기, 보조배터리, 영약:만년설삼, 마법 증폭진 등): 화면 중앙 1장 단독 표시(`ShowSingle`, 마법 카드는 공격력/체력 숫자를 숨기고 하단 소유자 라벨만 표시).
- **단일 대상**(대환단, 파이어볼, 천라지망, 트랩 5종 발동, 환술, 마나쉴드, 플라즈마쉴드, 고독 및 단일 대상 피해/회복): 왼쪽 출처 카드 → 중앙 `RightTriangle.png`(`Symbol.RightTriangle`) → 오른쪽 대상 카드 1장. **#40 트랩 설치(`TrapInstalled`)**는 비공개 원칙에 따라 미리보기를 열지 않으며 발동된 **#41(`TrapTriggered`)**에서만 표시.
- **다중 대상**(파이어월, 생화학폭탄, 파이어스피어, 지진, 메테오, 뉴클리어, 원자력발전소, 블루드래곤, 레드드래곤, 시한폭탄 등 2장 이상): 왼쪽 출처 카드 → 중앙 `RightTriangle.png` → 오른쪽 대상 카드들을 **한 줄당 5장씩(`MaxTargetColumns = 5`, 예: 17장이면 5×4 격자)** 위에서부터 채우며 나란히 배치하고, 대상 카드 수의 5장 단위(`GetTargetCardScaleForCount`)로 카드 크기를 자동 조절.
- **직전 스탯·색상 및 3초 결과 마커**: 대상 소환물 카드는 전투기록 직전(`before`) 공격력/체력을 원래 값(`OriginalAttack`/`OriginalMaxHp`)과 비교해 초록/빨강/흰색으로 표시하고, 실제 피해·회복·처치(파괴) 대상 카드 위에는 3초 동안 `DamageBurst.png`(`-N`), `HealIcon.png`(`+N`), `Skull.png`를 표시한다.

검증: `.NET8` 서버 Release 빌드 **0 오류**, `Project333.AiChecks --combat-log-previews-only` **PASS**, 격리 Unity 6000.3.12f1 EditMode `CombatLogAttackPreviewTests` **19/19 통과**(`TempBuild/CombatLogDirectedPreview_20261031/editmode.xml`). 클라이언트 앱 재빌드 및 온라인 반영 시 서버 재배포 필요, DB 마이그레이션 없음. 예약 해제. [상세](combat_log_attack_preview.md#마법피해회복트랩-전투기록-누르기-미리보기-7-8-9-11-12-14-41번--2026-10-31).

## 2026-10-31 — Lightsail 운영 DB(`project333_live`) 선물함 지급 절차 문서화 (`AG-20261031-03`)

Lightsail 이전 이후 기존 `ManageGifts.ps1` 기본 실행이 예전 로컬 Windows DB 설정(`DeploymentSettings-20260909.clixml` → `project333`)을 바라보아 실제 운영 서버(`project333_live`)에 반영되지 않던 원인과, `Project333.GiftAdmin`의 루프백(`localhost`/`127.0.0.1`) 보안 제약을 유지하면서 **SSH 로컬 포트 포워딩(`127.0.0.1:15432 -> Lightsail 127.0.0.1:5432`) + `ManageGifts.ps1 -UseEnvironmentDatabase`**로 서버 골드(`-ResourceGold`)와 서버 티켓(`-Tickets`)을 지급하는 단계별 절차(`Accounts` → `Prepare` → `Preview` → `Send`)를 [docs/gift_inbox.md](gift_inbox.md#lightsail-운영-dbproject333_live-선물-지급-절차--2026-10-31-갱신)와 [docs/lightsail_operations.md](lightsail_operations.md#관리자-선물함-지급-서버-골드티켓)에 문서화했다(systemd `EnvironmentFile`의 `\"` 이스케이프 해제를 위해 `systemd-run ... /usr/bin/printenv PROJECT333_DB_CONNECTION` 사용). 코드·서버·DB 변경 없음. 예약 해제.

## 2026-10-31 — 생화학폭탄 마법 사용(#7 SpellCast) 단일 카드 미리보기 및 카드 업그레이드 전투기록(#4 UpgradeApplied) 제거 (`AG-20261031-04`)

- **생화학폭탄 마법카드 사용(`#7 SpellCast`) 미리보기 수정**:
  - `'플레이어가 생화학폭탄 마법카드를 사용했다.'` / `'상대방이 생화학폭탄 마법카드를 사용했다.'` 전투기록을 길게 누를 때 대상 없이 **생화학폭탄 마법카드 이미지 1장만** 중앙에 표시되도록 `BattleSession.BuildSpellTargetPreviews`와 `TutorialCombatLogRecorder`를 수정했다(이후 매 턴 시작에 생화학폭탄이 터져 피해를 입히는 `#11 Damage` 전투기록에서는 기존대로 `생화학폭탄 -> 피해 대상 카드들`을 모두 표시한다).
- **카드 업그레이드 전투기록(`#4 UpgradeApplied`) 완전 제거**:
  - `'강화 적용: 플레이어의 금광 채굴꾼에 ATK+0, HP+1 부여'` 등 카드 강화 보너스 전투기록이 전혀 출력되지 않도록 서버 기록 생성(`BattleSession.AppendCardPlayedCombatLog`), 영속 스냅샷 복원(`BattleSession.RestoreFromPersistenceSnapshot`), 클라이언트 수신(`OnlineBattleConnectionTester.ApplyCombatLogUpdate`), 텍스트 포매터(`BattleCombatLogEntryFormatter.Format`)에서 모두 제거·무시 처리했다(프로토콜 호환성을 위해 `BattleCombatLogEntryType.UpgradeApplied = 4` enum 정의만 유지).
- **검증**: `.NET8` 서버 Release 빌드 오류 0, `Project333.AiChecks --combat-log-previews-only` 통과, 격리 Unity 6000.3.12f1 EditMode `BattleCombatLogEntryFormatterTests` **26/26 통과**(`TempBuild/CombatLogBiochemicalAndUpgrade_20261031/editmode.xml`). 클라이언트 앱 재빌드 및 온라인 반영 시 서버 재배포 필요, DB 마이그레이션 없음. 예약 해제.
