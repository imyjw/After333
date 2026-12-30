# 간소화 튜토리얼 구현 및 인계

2026-12-30 · CDX-20261230-02/03 · [대본과 화면 문구](intro_tutorial_script_ko.md) · [Gemini 3~7단계 요청](intro_tutorial_gemini_3_7.md)

## 현재 경계

1~2단계는 화면과 독립된 로컬 모델이다. 3~7단계에서 화면을 연결하고 8~9단계에서 로그인 후 자동 진입과 서버 저장을 연결했다. `Assets/Project333/Runtime/Application/Tutorial/IntroTutorial*.cs`와 `Assets/Project333/Tests/EditMode/IntroTutorialTests.cs`를 기준으로 한다. 기존 `TutorialSession` 5장·77개 대사는 그대로다. 입문은 제6장이나 기존 장 번호 0으로 취급하지 않는다.

3~7단계는 기존 `Tutorial_VSlice`의 격리 및 실제 화면 재사용 방식을 활용한다. 입문 전용 진입 요청과 컨트롤러를 별도로 두고, 기존 요청은 항상 기존 상세 컨트롤러를 초기화한다. 입문에서는 상세 세션·장 선택·기존 전투 초기화가 함께 돌면 안 된다. 연습 화면으로 빌린 GameStart/DeckBuilding/Draft/Battle에서 계정 새로고침·티켓 차감·런 생성·대전 요청·광고·실제 보상·승패 제출이 발생하지 않도록 한다. 실전 런과 전투 복귀 정보는 보존한다.

## 세션 사용법

- 한 번의 시도마다 `new IntroTutorialSession(hasUnclaimedGift)` 하나를 소유한다. 기본값 false. 실제 계정 정보를 읽지 않는다. 새로 시작할 때는 새 인스턴스를 사용한다.
- `IsActive`일 때만 `Current.ScriptNumber`(01~24), `Current.Dialogue`, `Current.Input`, `Cue`를 읽는다. 하나의 대사 번호에 여러 조작이 붙을 수 있다. 대사가 빈 단계는 연출·입력 전용이다. 07은 06 안내를 유지할 수 있다. 마지막 첫 타 뒤에는 남은 HP와 맞지 않는 문구를 지운다.
- 버튼이나 연출을 연결한 시점의 세션과 Cue를 캡처하고, 현재 시도와 일치할 때만 한 번 호출한다. false는 무시하고 현재 화면을 유지한다. true가 반환되면 연출을 기다린 뒤 새 상태를 표시한다. 다음/계속/시작/턴 종료/완료는 `TryProceed(capturedCue)`. `Automatic`은 표에 명시한 연출 경계 신호다. Update 반복 호출·전체 자동 넘김 금지.
- `TrySkip()`은 계정이나 씬을 바꾸지 않고 상태를 Skipped로 닫는다. `Status`가 Completed 또는 Skipped면 모든 입력이 종료된다. 컨트롤러가 애니메이션·구독·연습 씬을 정리하고 결과를 딱 한 번 반환한다. 종료 후 Current는 마지막 단계이므로 재실행하지 않는다.

## 큐별 연결

| 번호 | 큐 | 화면에서 보낼 입력과 처리 |
|---|---|---|
| 01 | Welcome → StartRun | 인사 [다음], 연습 게임 시작 버튼을 각각 TryProceed에 연결 |
| 02~04 | Legendary → SecondPick → CompleteDeck | Offer의 ID로 TryPick(cardId). 두 장을 고르면 [계속]으로 TryProceed. DraftCardIds의 첫 두 장을 보존하며 33장 완성 |
| 05 | StartBattle | 전투 버튼에 TryStartBattle(catalog.CreateProvider()) 연결. 계정 강화 없는 기본 카탈로그. Battle.State는 이미 멀리건 상태 |
| 06~07 | Mulligan → ConfirmMulligan | TrySetMulligan("Goblin", selected), TryConfirmMulligan(selectedCardIds). 1장만 허용. 취소 시 06 복귀. 확인하면 첫 턴이 이미 시작됨 |
| 08~10 | Goal → Boards → Resources | 차례로 강조한 뒤 [다음]. 첫 턴은 초기 골드만 보유. 10번 원문은 사용자 결정대로 보존 |
| 11~12 | SelectWeaver → SummonWeaver | TrySelectWeaver(handCard.RuntimeId), TryExecute(PlayUnitCardCommand). 직접 드래그는 11에서 한 번에 TryExecute 가능 |
| 13 | EndFirst → EnemyGoblin → AfterGoblin | 턴 종료 버튼 → 상대 턴 시작 연출 후 TryProceed(EnemyGoblin) → 소환 연출 후 TryProceed(AfterGoblin)로 내 턴 시작 |
| 14~15 | Income → SelectMaster → BlockedAttack | 자원 연출과 [다음] → 내 마스터만 TrySelectMaster(playerTile) → 상대 마스터 대상 AttackCommand를 TryExecute. 정상적인 차단을 확인하고 공격권 보존 |
| 16 | AttackGoblin → WaitForCounter → Counter | 마스터의 고블린 공격을 TryExecute. 공격 및 반격 연출이 모두 끝나야 TryProceed(WaitForCounter). 이제 반격 설명 [다음] |
| 17~19 | SummonArcher → Payment → EndSecond | 아처 소환 TryExecute → 자원 강조와 [다음] → 턴 종료 |
| 20 | EnemySpell → AfterSpell → Spell | 상대 턴 연출 후 TryProceed(EnemySpell). RPG로 위버 파괴 연출 후 TryProceed(AfterSpell). 내 3턴 파이어볼 드로우, 마법 설명과 [다음] |
| 21 | Assist | 방주 대사와 금색 입자 연출 후 TryProceed(Assist)를 한 번 호출하면 실제 연습 HP가 20이 된다. 직전 표시값에서 20까지 약 0.8초간 시각적으로만 보간. 완료까지 입력 차단 |
| 22 | FinishFight → LastHit → WaitForVictory | 아처 공격과 파이어볼을 원하는 순서로 각 1회 TryExecute. 첫 타 후 ArcherUsed / FireballUsed로 남은 수단만 강조. 승리 연출 종료 뒤 TryProceed(WaitForVictory) |
| 23~24 | Victory → Gift | [다음]으로 TryProceed(Victory). 미수령 기프트가 있으면 Gift 안내 뒤 TryProceed(Gift), 없으면 즉시 Completed. 완료 화면 선택은 UI에서 처리 |

## 실제 전투 명령

`Battle.Gateway`와 `Battle.State`는 연습 전투 한 개를 공유한다. 화면은 이 전투를 표시하고, 명령 실행·턴 전환은 세션이 맡는다. 다른 게이트웨이를 생성하거나 동일 명령을 두 번 보내지 않는다. 기존 전투의 애니메이션 전후 상태 수집을 유지하되 세션 호출을 실제 명령 실행 자리에 연결한다. 예시는 테스트의 AllDecksReachVictory 참조.

- 좌표 상수는 `IntroTutorialBattle`에서 참조한다. 양쪽 MasterTile (2,1), 내 WeaverTile (1,1), 내 ArcherTile (3,0), 상대 GoblinTile (2,0). 좌표가 같아도 아군/적군을 구별한다.
- `Allows(command)`는 실습에 허용되는 입력 여부다. `TryExecute(command)`가 성공하면 이미 처리된 것이다. 15번의 차단 시도는 TargetingService로 판정하므로 일반 공격 거부 콜백에서도 이 시도를 전달한다. 차단 시 공격 연출은 재생하지 않는다.
- 소환은 `PlayUnitCardCommand("ManaWeaver", WeaverTile, runtimeId)` 또는 SkeletonArcher/ArcherTile. 파이어볼은 `CastDamageSpellCommand("firebolt", PlayerId.AI, MasterTile, runtimeId)`. 손패에서 선택한 실제 RuntimeId가 필요하다. 고정 인덱스에 의존하지 않는다.
- 공격은 `AttackCommand(from, to)`. 아군 마스터→적 마스터(차단), 아군 마스터→고블린, 아처→적 마스터만 해당 순서와 상태에서 허용한다. 선택 취소는 TryCancelSelection()으로 07·12·15의 미확정 선택만 되돌린다.
- 상대 카드와 턴 처리는 세션이 분리해서 실행한다. 상대의 소환·마법 결과를 연출하기 전에 다음 턴으로 넘겨 이벤트를 잃지 않는다. 15~16번, 20~22번은 실전 입력 차단·연출 완료 신호를 특히 확인한다.

## 계정 연동과 복귀 (8단계)

- 로그인·약관 확인·닉네임 설정 후 계정 상태를 확인한다. 실제 진행 중인 런·미수령 런 보상·전투 복귀를 우선한다. 공지는 입문을 마치거나 스킵한 후 시작 화면에서 표시한다.
- 서버 마이그레이션 `0039_account_onboarding`과 인증이 필요한 `GET /account/onboarding`, `POST /account/onboarding`을 사용한다. 새 계정과 기존 계정 모두 기본값은 `NotStarted`다. `Start`로 `InProgress`가 확인되면 별도 동의 창 없이 시작한다. 종료는 `Completed` 또는 `Skipped`이며 재전송으로 바뀌지 않는다. 최초 실전 덱 안내 확인(`GuideSeen`)은 독립적으로 저장한다.
- 입문 시작 시 기존 신규 마스터 기프트의 미수령·유효 여부만 읽는다. 추가 지급·자동 수령은 없다. `IntroTutorialEntry.OpenIntroScene`에 안내 여부와 종료 콜백을 전달한다. 명시적인 완료·스킵만 결과로 남긴다. 중간 종료 시 다음 진입에 처음부터 다시 시작하거나 스킵할 수 있다.
- 연습 도중에는 계정 요청을 하지 않는다. 미전송 결과와 실전 덱 안내 확인만 서버·프로필·계정별 PlayerPrefs에 기록하고 계정 새로고침 때 재전송한다. API 미지원·통신 장애·전투 복귀 판정 지연 시 이번 자동 진입을 보류해 메뉴를 사용할 수 있게 한다.
- 게임 클라이언트와 해당 서버 버전 및 DB 변경이 함께 필요하다. 격리 검증은 운영 서버에 반영되지 않는다.

## 통합 검증 (9단계)

- `RunIsolatedRunAuthorityChecks.ps1 -AccountNicknameOnly`로 임시 PostgreSQL과 HTTP 서버에서 권한·반복 요청·계정 분리·선물 상태를 확인한다.
- Unity 별도 검증 사본에서 입문·기존 상세 튜토리얼·로그인·전투 복귀·실전 덱 안내 회귀를 실행한다. 09·10번은 내 전장 → 상대 전장, 내 자원 → 상대 자원 순으로 강조한 뒤 둘 다 표시한다. 다음 버튼을 기다리게 하지 않는다.
- `IntroAccountLoopbackTests`는 전용 프로필(`-project333Profile IntroCheck<고유값>`)과 `-project333ServerUrl http://127.0.0.1:19583`으로 실행한다. 이 주소를 다른 서버를 사용하는 회귀 스위트에 적용하지 않는다. 가상 계정으로 닉네임 설정 → 입문 자동 진입 → 씬 강제 이탈 → 다시 시작 → 스킵 저장과 티켓 유지를 확인한다.

### 2026-12-30 검증 기록

- 서버 빌드 및 임시 DB 검사 8/8 통과(`TempBuild/CDX3003/check.log`). 처음 누락한 0039 버전 등록과 트랜잭션을 보완한 뒤 빈 DB부터 재실행했다.
- `C:/After333Validation/TestResults/cdxaccount30c.xml`에서 Unity 회귀 317/317 통과. 기존 테스트의 설정 버튼 간격 기대값과 계정 API 응답 모형을 현재 구현에 맞추고 대기 조건을 보완했다. 전용 주소가 다른 통신 테스트와 충돌해 일반 회귀는 주소 지정 없이 실행했다.
- 전장·자원 강조 순서 수정 후 `cdxaccount30d.xml`에서 입문 관련 37/37 통과(기존 회귀와 중복 포함). 전용 계정 테스트는 배치 실행 중 포커스 복귀를 모사했다. 스켈레톤아처 먼저·파이어볼 먼저 두 경로와 중단 후 재시작을 포함한다.
- 실기기 터치·음향, 실제 Google 로그인, 운영 서버 적용은 확인하지 않았다.
