# 33OR3 서버 보안 1~6단계

> 2027-01-01 KST · [운영 적용 결과](security_operations.md)를 우선한다. 운영 DB 백업 예약 복구와 실제 격리 복원, 호스트 내부 포트 차단, DB 역할 분리, ASP.NET Core 10.0.16 배포를 완료했다. Play Integrity는 10:56 KST부터 운영 관찰 모드다. 실기기 토큰 검증과 Lightsail IPv4·IPv6 방화벽 확인을 마쳤다. 판정 결과 및 재부팅 대기 사항은 운영 기록을 참조한다.

## 보안 감사 후속 1~3단계 (2027-01-01, CDX-20270101-07)

로컬 소스와 격리 검사 완료. 기존 운영 배포와 구분한다. 새 마이그레이션이나 설정 변경은 없다. [후속 4~5단계 Gemini 전달문](security_gemini_4_5.md).

- **매치와 결과** — 사용자 지정 PvP는 LocalTools가 활성화된 Development·IsolatedChecks에 한정한다. 운영에서는 서버에 저장된 덱과 정식 매칭 기록을 사용한다. 결과 반영 전 매치 상태, 모드, 두 사람의 좌석·계정·런·덱을 대조한다. AI 전환은 DB에 기록된 한 사람과 원래 좌석을 확인하고, 보너스·요일 던전은 기존 입장 기록을 검증한다. 동일 결과의 재전송은 추가 지급하지 않는다.
- **런 포기** — 계정별 입장 잠금, 메모리의 전투·재접속·미저장 결과, DB 트랜잭션의 대기열·예약·전투·던전 기록을 확인한다. 진행 중이면 HTTP 409 및 `battle_in_progress`를 반환한다. 과거 포기 충돌은 두 사람의 참가 기록이 모두 일치하고 한쪽이 이미 3패로 닫힌 경우 그 런은 그대로 두고 유효한 상대 결과만 한 번 반영한다.
- **공개 정보** — 상대의 연결·행동 확인·턴 전환에는 허용한 공개 필드만 전달한다. 접속 안내는 좌석만 표기하고 시작 안내에 런·덱·AI 덱 ID를 넣지 않는다. 본인 확인 응답과 개인 상태 전송은 유지한다.

### 결과 저장 실패 시 확인

1. `Battle result ... quarantined for manual review` Critical 로그가 나오면 해당 결과 ID와 결과 저장 경로의 `quarantine/`을 확인한다. 루트는 `PROJECT333_BATTLE_RESULT_OUTBOX_DIR` 또는 기본 로컬 앱 데이터 아래 DB별 디렉터리다. 원본 JSON에 참가자 식별자가 있으므로 접근을 제한하고 원문을 외부에 붙여넣지 않는다.
2. 확정된 매치·영수증·입장 기록 충돌과 `run_result_not_recorded`만 원본을 이동해 자동 재시도에서 제외한다. 해당 트랜잭션은 롤백되며 격리는 지급 성공을 뜻하지 않는다. 기존 재기동 정리 정책에 따라 미완료 매치는 취소될 수 있다. 격리본, 서버 기록, 영수증, 양쪽 전적을 별도 검증 사본에서 대조하고 복구 판단을 기록한다. 무조건 재투입하거나 직접 보상을 중복 지급하지 않는다.
3. DB 연결 장애, 저널 읽기·이동 실패, 손상된 JSON 등은 기존 재시도·시작 보호를 유지한다. 미해결 파일을 지우지 말고 저장소·DB 상태와 원본을 확인한다.

### 격리 검증

Release 빌드 오류 0, 경고 129. 기존 가상 전투 검사에서 매치가 없는 테스트에만 로컬 정책을 명시했고 신규 검사 변수 이름 충돌을 바로잡았다. 새 루프백 PostgreSQL과 서버로 RunAuthorityChecks 188개 통과. 정책 검사, 일반 전투·AI 전환·던전, 대기·재접속·저장 중 포기 차단, 중복·복구·격리, 소켓별 메시지 검증을 포함한다. 추가로 프로세스 재시작 및 DB 미설정 검사 통과. 로그는 `TempBuild/CDX270107/`에 있다. 운영 배포·실기기 검증은 수행하지 않았다.

## 1~2단계

2026-12-31 · CDX-20261231-06 · 기준 main 25efa9b2 이후 작업 트리 · **운영 미배포**

## 새 서버로 전환하기 전

1. [기존 운영 절차](lightsail_operations.md)에서 실행 경로를 바꾸기 전에 새 릴리스 폴더에서 확인한다. 운영 머신에 최신 보안 패치가 적용된 ASP.NET Core 10 런타임이 필요하다. 기존 릴리스와 롤백용 런타임은 유지한다. [Microsoft 지원 정책](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)과 [Ubuntu 설치 지침](https://learn.microsoft.com/en-us/dotnet/core/install/linux-ubuntu-install)을 참조한다.
2. 운영 서비스와 동일한 사용자·작업 디렉터리·환경 설정을 사용하는 사전 검사에서 아래 두 명령을 실행한다. 비밀값을 CLI 인수, 채팅, 로그, 소스나 새 평문 파일에 복사하지 않는다.
   ```sh
   dotnet --list-runtimes
   dotnet Project333.PvpServer.dll --check-security
   ```
   Microsoft.NETCore.App과 Microsoft.AspNetCore.App의 10.0.x, 검사 종료 코드 0과 **Production** 표시를 함께 확인한다. 설정 거부는 코드 2다. 사전 검사는 수신 포트를 열거나 DB 연결·SQL 마이그레이션·결과 복구를 시작하지 않는다. Google 설정값의 실제 유효성, DB 연결 가능 여부, Caddy 보호 범위는 별도로 확인해야 한다. 실제 시작도 같은 설정 검사를 통과한 후에만 마이그레이션을 수행한다.
3. 운영과 Staging은 기존 Lightsail + Caddy 배치에 맞춰 PROJECT333_PVP_SERVER_URL을 루프백(기본 http://127.0.0.1:7333), PROJECT333_PUBLIC_SERVER_URL을 경로·인증정보 없는 외부 HTTPS 주소로 설정한다. 별도 Kestrel:Endpoints는 사용하지 않는다. DB 설정과 Google 허용 클라이언트 ID가 필요하다. 데스크톱 교환 기능을 구성하면 ID를 허용 목록에 포함하고 전용 비밀값도 설정한다. DB 매개변수·오류 상세 로그, 상세 전송 로그, 개발용 티켓 보정은 끈다. 요청 제한과 감사 로그를 유지한다. 세션 1~7일, 갱신 1~30일이며 갱신 기간이 세션 이상이어야 한다. 기본값은 기존 7일과 30일이다.
4. **이 단계는 새 SQL을 추가하지 않는다.** 미배포 상태의 다른 마이그레이션이 있을 수 있으므로 실제 배포 시 신규 SQL과 최신 백업·복구 가능성을 따로 확인한다. 적용할 수 없는 설정이면 현재 서버를 그대로 둔다. 공개 버전에서는 Google 연결이 없는 Game ID 전용 계정의 기존 세션 및 갱신도 거부한다. 전환 대상에 그런 실제 이용자가 없는지 먼저 확인한다.
5. 적용 후 /health, /server/status의 Deployment, 공지·약관·버전 호환성, 실제 Google 로그인·갱신·로그아웃 및 WSS 재접속을 확인한다. 문제 발생 시 기존 운영 절차에 따라 직전 호환 릴리스로 전환하고 DB 상태도 확인한다. 보안 작업만으로 운영 재시작을 수행하지 않는다.

## 보호 범위와 호환성

- Development와 IsolatedChecks의 루프백 환경에서만 Game ID 등록·로그인과 /sessions 및 /health/db 세부 조회를 매핑한다. 실제 운영 DB나 공개 프록시에 이 환경을 사용하지 않는다. LanTest는 별도 로컬 테스트 DB와 Google 로그인 전용이다. Game ID가 필요한 부하·검사 도구는 격리 환경에서만 쓴다.
- 기존 IP 제한에 인증된 서버 계정 ID 기준의 별도 제한을 더했다. 기본 60초에 일반 API 120회, 갱신 12회다. IP 제한과 동일한 설정을 사용하되 각각 독립적으로 계산한다. 한 HTTP 요청에서 여러 번 확인해도 한 번만 사용한다. 계정 확인 전 DB 조회는 IP 제한으로 보호한다. 소켓은 기존 인증 기한, 메시지·참가·계정 연결 수 제한을 유지한다. 여러 서버 인스턴스로 확장하면 프로세스별 제한을 다시 설계해야 한다.
- HTTP 429는 Retry-After와 rate_limited를 반환한다. 장애 시에도 클라이언트의 영수증·기존 요청 ID 재사용 원칙을 유지한다. HTTP 본문 상한은 256 KiB다. 응답 캐시 저장을 막고 JSON 파싱 오류·미처리 예외·내부 서비스 장애의 상세 메시지를 감춘다. 서버는 원본 WebSocket 본문과 플레이어 토큰, 실행 도구는 DB 연결 문자열을 출력하지 않는다. 운영 프록시 로그의 광고 콜백 쿼리 등은 별도 관리가 필요하다.
- 서버 및 도구 8개 프로젝트가 net10.0 대상이다. Npgsql 10.0.4, Google.Apis.Auth 1.80.0과 전이 의존성을 서버 packages.lock.json에 고정한다. 패키지 갱신 시 잠금 파일도 검토한다. 정식 PublishServer_Release.ps1은 잠금 복원과 [NuGet 감사](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages)를 사용한다. 높음·심각 경고 또는 감사 데이터 오류가 있으면 게시를 중단한다. 오프라인 검사 도구의 빌드는 게시 검사를 대체하지 않는다.

## 격리 검증 기록

- TempBuild/CDX3106 아래 별도 산출물. 8개 프로젝트 Release 빌드와 임시 경로 잠금 게시 성공. 서버에 기존 nullable 경고 129건이 남았다.
- 가상 설정을 쓴 사전 검사 5개 통과. 정상, 제한 비활성, 상세 로그, Google ID 누락, 로컬 공개 URL을 구분했다. RunAuthorityChecks의 --security-policy-only는 설정·계정 분리·갱신 한도·오류 응답을 검사한다. 신규 응답 검사의 JSON 키 대소문자 기대값을 실제 웹 직렬화와 맞춘 후 통과했다.
- RunIsolatedRunAuthorityChecks.ps1 전체 182건과 별도 보안 정책 검사, 서버 중단·복구·결과 재처리·DB 없는 동작 통과. 임시 DB와 합성 계정만 사용했다. Google 계정 연결 상태는 DB 테스트 데이터로 확인했다. 외부 OAuth 호출은 검증하지 않았다.
- 계정·상점·광고 클라이언트 모의 검사 및 AI 선택 검사 5종 통과. 전체 AiChecks는 NuclearChecks.cs의 기존 보상 생성 함수 조회(63행)에서 중단됐다. 25efa9b2의 net8.0 원본 별도 사본에서도 동일했다. 게임 보상 규칙과 해당 검사는 이번에 변경하지 않았다.
- 운영 서버·DB·실제 Google/광고·기기·Unity 빌드·실부하·실제 비밀정보 보관 상태는 확인하지 않았다. 커밋이나 운영 배포는 포함하지 않는다.

---

# 33OR3 서버·클라이언트 보안 3~4단계

2026-12-31 · AG-20261231-07(3단계) · AG-20261231-08(4단계) · **관찰 전용(Observe-Only) · 운영 미배포**

두 단계 모두 자동 정지, 승패 변경, 재화 회수, 로그인·게임 이용 차단을 수행하지 않는다. 신규 DB 마이그레이션, 신규 NuGet 패키지, 공개 운영자 API는 추가하지 않았으며 `Server/Project333.PvpServer/packages.lock.json`을 그대로 보존했다.

## 3단계 — 서버 이상 행동 관찰

### 구현 범위와 이벤트 분류

- `Observability/AnomalyObservationSettings.cs` · `AnomalyObservationModels.cs` · `AnomalyObservationService.cs`(`BackgroundService` + 유계 `Channel` 용량 512 `DropOldest`). 기존 `AuditLogService`(`audit_YYYYMMDD.jsonl`)와 분리된 별도 경로(`PROJECT333_ANOMALY_LOG_DIR`, 기본 `<AuditLogDir>/Anomaly`)에 `anomaly_YYYYMMDD.jsonl`을 기록한다. 보관 기간 정리는 `anomaly_*.jsonl`만 삭제하며 `audit_*.jsonl`은 건드리지 않는다.
- 5개 서버 확정 관찰 경로:
  1. **전투 명령 거절** (`battle_command_rejection`): `stale_turn`, `reconnect_window`(재접속 후 기본 5초 유예), `duplicate_sequence`, `session_replaced`, `malformed_or_oversized`, `unseated_or_unauthorized`, `invalid_command_or_state`를 구분 집계하고 창 요약(`battle_command_reject_summary`)을 기록한다.
  2. **재화·카드팩·강화** (`economy_transaction`): 서버 트랜잭션 커밋 이후 또는 거부 분기에서만 기록한다. 정상 구매·선물·보너스/요일 던전·런 보상(`normal_applied`)과 멱등 영수증 재처리(`idempotent_replay`)를 이상 지급으로 집계하지 않으며, 가격/상태/요청 ID 충돌(`price_or_state_mismatch`)만 즉시 관찰 이벤트(`economy_mismatch_observed`)로 남긴다.
  3. **장시간 반복 자동화 통계** (`automation_cadence`): 최소 표본 수(기본 30건)·최소 누적 구간(기본 180초)·낮은 변동계수(CV ≤ 0.15)를 모두 충족한 경우에만 `repeated_action_cadence_observed` 통계를 남긴다. 단일 세션 플레이 시간이나 짧은 연타는 기록하지 않는다.
  4. **사람 대 사람 PvP 쌍 편중** (`pvp_pair_match`): DB 반영이 완료된 사람 대 사람 PvP만 집계하고 연습·AI 대체전·보너스/요일 던전·취소/무효·접속 종료 타임아웃은 `battle_excluded_summary`로 분리한다. 24시간 창 내 결정 경기(기본 6회 이상, 승률 편중 ≥ 0.85) 시 `pvp_pair_skew_observed`를 남기며, 활성 사람 PvP 계정 수가 소규모 기준(기본 10명 이하)이면 `small_pool_context=true`를 함께 기록해 지인 테스트 환경을 구분한다.
  5. **보상 광고 콜백** (`rewarded_ad_callback`): `RewardedAdService`의 기존 LevelPlay 서명 검증·트랜잭션·`{eventId}:OK` 응답·지급 로직을 전혀 수정하지 않고 `Program.cs` 경계에서 결과 코드(`granted`, `duplicate_or_retry`, `daily_limit_or_cooldown`, `verification_or_signature_rejected`, `other_rejected`)만 분류한다.

### 개인정보 보호·안정성·기본 설정과 비활성화

- **개인정보·비밀 제외**: 원본 토큰, `Authorization` 헤더, 광고 서명, 전체 요청 본문, 이메일, 닉네임, 원문 IP, 기기 고유번호, 상대 손패/트랩은 기록하지 않는다. 계정 상관 비교는 프로세스/환경 솔트(`PROJECT333_ANOMALY_HASH_SALT`) 기반 HMAC-SHA256 불투명 참조(`acct_<16hex>`)만 사용하며 모든 사유·코드 문자열은 짧은 ASCII 식별자만 허용한다.
- **비차단·유계 보호**: 게임 루프와 DB 트랜잭션 내부에서 외부 통신을 하지 않으며, 로그 기록 실패·채널 포화·분당 출력 상한 초과가 게임 진행·결제·복구에 영향을 주지 않는다.
- **기본 설정과 끄기**:
  - `PROJECT333_ANOMALY_OBSERVATION_ENABLED`: 기본 `true`(끄기: `0` 또는 `false`).
  - `PROJECT333_ANOMALY_LOG_DIR`: 기본 `<AuditLogDir>/Anomaly`.
  - `PROJECT333_ANOMALY_RETENTION_DAYS`: 기본 `30`(1~365).
  - `PROJECT333_ANOMALY_WINDOW_SECONDS`: 기본 `300`, `PROJECT333_ANOMALY_FLUSH_INTERVAL_SECONDS`: 기본 `60`.
  - `PROJECT333_ANOMALY_MAX_TRACKED_ACCOUNTS` / `_PAIRS`: 기본 각 `2048`(LRU 축출).
  - `PROJECT333_ANOMALY_MAX_EVENTS_PER_MINUTE`: 기본 `120`.
  - `PROJECT333_ANOMALY_AUTOMATION_MIN_SAMPLES`(30) · `_MIN_SPAN_SECONDS`(180) · `_MAX_CV`(0.15).
  - `PROJECT333_ANOMALY_COLLUSION_WINDOW_HOURS`(24) · `_MIN_PAIR_MATCHES`(6) · `_MIN_WIN_RATIO`(0.85) · `_SMALL_POOL_ACCOUNTS`(10).
  - `PROJECT333_ANOMALY_HASH_SALT`: 선택값(미설정 시 프로세스 기동 시 CSPRNG 32바이트 임시 키 생성; 서버 재시작 간 계정 참조 상관이 필요하면 운영 비밀로 설정).

## 4단계 — Android 앱 무결성 및 클라이언트 보호

### 공식 Play Integrity Standard API 호환성 근거

- **클라이언트 환경 확인**: Unity `6000.3.12f1`, Android 패키지 ID `com.after333.game`, `minSdk 25`(Play Integrity 1.7.0 요구 `minSdk 24` 이상 충족), `mainTemplate.gradle` Java 17 + `androidx.credentials:1.6.0` + `googleid:1.2.0` + LevelPlay `9.5.0`(`play-services-ads-identifier:18.1.0`).
- [Google Play Integrity 설정](https://developer.android.com/google/play/integrity/setup)에 따라 선택 의존성을 `com.google.android.play:integrity:1.7.0`으로 고정했다. 라이브러리의 minSdk 24는 현재 앱의 25 이하다. [Standard API](https://developer.android.com/google/play/integrity/reference/com/google/android/play/core/integrity/StandardIntegrityManager)의 공개 클래스·인터페이스로 메서드를 찾아 내부 구현의 접근 제한에 의존하지 않는다.
- **비의존 리플렉션 브리지**: `Assets/Plugins/Android/After333PlayIntegrity.java`가 `IntegrityManagerFactory.createStandard(context)` → `prepareIntegrityToken(cloudProjectNumber)`(프로바이더 캐시) → `StandardIntegrityTokenProvider.request(setRequestHash)`를 Java 리플렉션 + 동적 `Proxy`로 호출한다. SDK는 기본으로 포함하고 서버의 관찰 옵션은 기본으로 끈다. SDK 미포함 APK에서 기능이 켜지면 `sdk_not_installed`(`unsupported`)로 처리한다.
- **서버 검증 경로**: 기존 `packages.lock.json`에 고정된 `Google.Apis.Auth 1.80.0`(`CredentialFactory.FromJson<ServiceAccountCredential>`)으로 `https://www.googleapis.com/auth/playintegrity` OAuth2 액세스 토큰을 발급해 Google 공식 REST 엔드포인트 `POST https://playintegrity.googleapis.com/v1/{packageName}:decodeIntegrityToken`을 호출한다. 신규 NuGet 의존성이 없다.

### 동작 범위·검증 항목·기본 설정과 비활성화

- **기본 Off 및 단일 동작 제한**:
  - 서버 `PROJECT333_PLAY_INTEGRITY_ENABLED`는 기본 **`false`**다. `/server/status`의 `AppIntegrity.Enabled`도 기본 `false`(`CloudProjectNumber` 미노출)이며, 클라이언트는 비활성 상태에서 외부 호출과 추가 지연이 0이다.
  - 명시적으로 활성화하면 **로그인 이후 최초 실전 런 시작(`POST /runs/start`) 1회**에만 동작한다(튜토리얼 차단, 매 턴/전 API 미호출, 로그인 세션당 1회 상한으로 재시도 폭주 방지).
- **요청 결합 및 서버 검증**:
  - 클라이언트(`AppIntegrityRequestHash.Compute`)와 서버(`PlayIntegrityObservationService.ComputeExpectedRequestHash`)가 동일한 `SHA-256` Base64Url(`33or3:play_integrity:v1:runs.start:<lower_account_uuid>:<nonce>`)로 `requestHash`를 계산한다.
  - 서버는 런 생성 커밋 후 대기열 최대 64건, 작업자 2개로 검증한다. 포화·입력 길이 초과 시 관찰만 생략하고 `DroppedObservations`를 증가시킨다. 클라이언트 오류는 지정된 코드만 기록한다. 로그인당 한 번은 클라이언트의 호출 기준이다.
  - 런 시작 직전과 응답 적용 직전 계정·세션·서버·취소 상태를 재확인한다. 인증 준비 도중 교체된 계정의 티켓으로 이전 요청을 전송하지 않는다.
  - 검증 항목: `requestPackageName`/`appIntegrity.packageName` 일치(`com.after333.game`), 상수시간 `requestHash` 일치, 발급 시각(`timestampMillis`) 신선도(기본 300초·미래 60초), 선택 서명 인증서 SHA-256 일치, `appRecognitionVerdict`·`deviceRecognitionVerdict`·`appLicensingVerdict`.
  - 분류 구분: `verified` / `unverified`(구버전 클라이언트·직접 설치 지인 APK `UNRECOGNIZED_VERSION`·오프라인/타임아웃/할당량) / `unsupported`(Windows/Editor/iOS/SDK 미포함/미지원 기기) / `disabled` / `failed`(패키지/해시/인증서 불일치·만료).
  - **원문 비저장**: 원본 `IntegrityToken`, `RequestNonce`, 서비스 계정 JSON은 메모리 검증 후 폐기하며 로그·DB에 남기지 않는다.
- **릴리스/공개 서버 보호**:
  - 공개 서버(`Production`/`Staging`/`LanTest`)에서 `PROJECT333_PLAY_INTEGRITY_VERIFIER=mock` 등 비공식 검증기 설정 시 `ServerSecurityPolicy.Validate`가 기동 전 종료 코드 2로 거부한다. `ENABLED=1`이면 `CloudProjectNumber`와 서비스 계정 자격 증명이 필수다.
  - Unity 릴리스 빌드(`!UNITY_EDITOR && !DEVELOPMENT_BUILD`)에서 `AppIntegrityObservationCoordinator.SetProviderForTests`/`SetPolicyForTests`는 컴파일 제외된다.
  - 기존 모바일 자격 증명 저장소(`After333SecureCredentialStore.java` Android Keystore AES-GCM, `After333SecureCredentialStore.mm` iOS Keychain)를 유지하고 `PlayerPrefsAccountCredentialStore`는 Android/iOS 플레이어 빌드에서 컴파일 제외했다. `ClientSecurityLog.LogDev`(`[Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]`)로 계정 ID·닉네임·세션 복구 상세 로그 및 개발 스모크 패널이 릴리스 플레이어에 노출되지 않도록 제한했다.
- **비활성화 방법**: `PROJECT333_PLAY_INTEGRITY_ENABLED`를 미설정하거나 `0`/`false`로 두고 다음 서버 기동 때 적용한다.

### Play Integrity 운영 관찰 활성화 절차

1. [Google 설정 안내](https://developer.android.com/google/play/integrity/setup)에 따라 게임용 Google Cloud 프로젝트에서 [Play Integrity API](https://console.cloud.google.com/marketplace/product/google/playintegrity.googleapis.com)를 사용 설정하고 프로젝트 **번호**를 확인한다. OAuth 클라이언트 ID에서 번호를 추정해 적용하지 않는다. Play 배포 시에는 Play Console의 `com.after333.game`에 같은 프로젝트를 연결해 추가 기능과 할당량 확대를 관리한다.
2. [Standard API 서버 검증](https://developer.android.com/google/play/integrity/standard)에 사용할 같은 프로젝트의 전용 서비스 계정을 확인한다. 현재 서버는 서비스 계정 JSON을 첫 검증 시 읽는다. 키 파일은 저장소·APK·로그·일반 백업 밖에서 보호하고 서비스 사용자 `after333`의 읽기 권한을 확인한다. 운영에서는 root 전용 파일을 [systemd LoadCredential](https://man7.org/linux/man-pages/man5/systemd.exec.5.html)로 전달하고 서비스에 제공된 읽기 전용 경로를 지정한다. 키 원문은 채팅이나 명령행에 넣지 않는다.
3. 기본 Android 빌드에는 SDK가 포함된다. 호환성 테스트가 필요할 때만 내보낸 Gradle 프로젝트에 `-Pafter333PlayIntegrity=false`를 전달해 제외한다. 기존 설치 앱은 새 빌드가 필요하다.
4. 운영 새 설정을 같은 서비스 권한으로 `dotnet Project333.PvpServer.dll --check-security`에서 검사한다. 종료 코드 0은 설정 검사 결과다. 실제 토큰 발급과 Google 검증은 아래 절차로 따로 확인한다.
   - `PROJECT333_PLAY_INTEGRITY_ENABLED=1`
   - `PROJECT333_PLAY_INTEGRITY_CLOUD_PROJECT_NUMBER=<Google Cloud 프로젝트 번호>`
   - `PROJECT333_PLAY_INTEGRITY_SERVICE_ACCOUNT_JSON_PATH=<서버 전용 키 파일 경로>`
   - 선택: `PROJECT333_PLAY_INTEGRITY_ALLOWED_CERT_DIGESTS=<Play App Signing 서명 인증서 SHA-256 Base64Url>`
5. 적용 후 `/server/status`의 `AppIntegrity.Enabled`와 프로젝트 번호를 대조한다. 앱 첫 화면에서 서버 정책을 읽고, 로그인 세션의 첫 실제 게임 시작 요청에서 토큰을 요청한다. 티켓 소모가 가능한 실전 요청은 사용자가 직접 진행하거나 동의한 시험 계정으로만 확인한다. `app_integrity_observed`에서 Google 디코딩 성공과 앱 판정 결과를 구분한다.
6. 처음 1~2주간 `anomaly_YYYYMMDD.jsonl`에서 직접 설치한 APK와 Play 설치본, 오프라인·할당량 오류를 나눠 관찰한다. [Google 판정 기준](https://developer.android.com/google/play/integrity/verdicts)에 따라 직접 설치본은 `UNLICENSED`가 나올 수 있고 패키지나 인증서가 Play 기록과 다르면 `UNRECOGNIZED_VERSION`이 나올 수 있다. 단일 결과만으로 이용을 제한하지 않는다.

## 3~4단계 격리 검증 기록

- **서버 빌드·잠금 게시·감사**: `TempBuild/AG3108_*`에서 `Project333.PvpServer` Release 빌드(오류 0·기존 nullable 경고 129), `-p:RestoreLockedMode=true` 잠금 게시 및 NuGet 감사(`NU1903;NU1904`) 통과(`packages.lock.json` 무변경).
- **사전 검사·정책·합성 테스트**:
  - `Project333.PvpServer.dll --check-security`: Production 기본 Off(종료 0), Production `VERIFIER=mock`(종료 2), Production `ENABLED=1` 자격 증명 누락(종료 2) 확인.
  - `RunAuthorityChecks --security-policy-only`: 1~2단계 정책 3종 + 3단계 이상 행동 합성 7그룹 + 4단계 Play Integrity 합성 5그룹(교차 플랫폼 `requestHash` 골든 벡터 `s4k3WFpLpskYQZxoYwTzA5gsTa3JCAjl19MS9kh-8Bw` 포함) 통과.
- **격리 DB·루프백 서버 회귀**: `RunIsolatedRunAuthorityChecks.ps1`(`after333-run-authority-check-27331ac541b4434886f59fa48d6bc46b`) **184/184** + 프로세스 재시작 + 무DB 410 + 3단계 DB 불변성(관찰 ON/OFF/싱크 실패 시 잔액·팩·강화·승패 동일) + 4단계 `/server/status` 기본 Off 및 `/runs/start` 선택 페이로드 호환 통과. `AccountOperationClientChecks`(상점 25 + 재시도 9) 및 `RewardedAdClientChecks`(15그룹) 통과.
- **Unity 격리 검증**: `C:\After333Validation` 21개 파일 SHA-256 일치(불일치 0), EditMode 8개 스위트(`TestResults\ag3108_stage4_security_verify.xml`) **73/73 통과**(실패 0·스킵 0; 신규 `AppIntegrityObservationTests` 7/7 + `AccountCredentialStoreTests` 4/4 + `SingleAccountSessionTests` 23/23 + `DraftRunRewardAuthorityTests` 9/9 + `GameStart*Tests` 30/30).
- **미검증 범위**: 실제 Android 기기 Play Integrity SDK(`com.google.android.play:integrity`) Gradle 빌드·실제 Google Play Integrity 서버 호출·Play Console/Cloud 설정·운영 배포 및 실사용자 트래픽 관찰.

## 후속 보강 4단계 — 릴리스 클라이언트와 공개 `/server/status` 응답 (V-03, V-09, `AG-20270101-04`)

2027-01-01 KST, `AG-20270101-04` (후속 5단계는 사용자 요청으로 보류). Codex의 후속 1~3단계(`CDX-20270101-07`) 변경을 보존한 상태에서 릴리스 클라이언트 통신·자격 증명 저장·공개 상태 응답을 보강했다.

- **Release 엔드포인트 고정 및 리다이렉트 차단**:
  - `Project333ClientProfile`·`Project333ServerEndpointSettings`: Release 빌드(`!UNITY_EDITOR && !DEVELOPMENT_BUILD`)에서 환경변수·CLI 인자·`PlayerPrefs`·Inspector 값을 모두 무시하고 `https://api.after333.com`과 `wss://api.after333.com/battle`만 사용한다. `SaveHttpUrlOverride`·`SaveBattleWebSocketUrlOverride`·`ClearOverrides`와 `GameStartSceneController`의 서버 설정 패널(`ServerSettingsPanel`)도 Release에서 비활성화된다. 개발 설정은 Editor·`DEVELOPMENT_BUILD`에서 유지한다.
  - `AccountHttpTransport`: 모든 `UnityWebRequest` 송신 전 `redirectLimit = 0`을 강제해 3xx 자동 리다이렉트로 `Authorization`/`RefreshToken`이 타 호스트나 평문으로 유출되지 않게 차단하고, Release에서는 `https://api.after333.com`(기본 포트 443, userInfo/fragment 금지) 외 요청을 송신 전 거부한다.
  - `WebSocketBattleMessageSender`: 생성 시점과 `ConnectAsync` 직전 `wss://api.after333.com/battle` 고정 규칙을 검증한다.
- **Unity HTTP 정책 · Android 네트워크 보안 · R8 Keep 규칙**:
  - `ProjectSettings/ProjectSettings.asset`: `insecureHttpOption: 1`(`DevelopmentOnly`), `useCustomProguardFile: 1`로 변경했다. `AndroidMinifyRelease`는 AG 작업 당시 `0`을 유지했으며 후속 통합 검토에서 `1`로 변경했다. 아래 CDX-20270102-01 참조.
  - `Assets/Project333/Editor/After333AndroidSecurityBuildProcessor.cs`: `IPostGenerateGradleAndroidProject`(`callbackOrder = 1000`, LevelPlay 이후 실행)로 `launcher`(없으면 `unityLibrary`)에 `res/xml/network_security_config.xml`을 생성하고 기존 `UnityPlayerActivity`·플러그인 병합·`tools:replace`를 보존하면서 `android:allowBackup="false"`·`android:networkSecurityConfig="@xml/network_security_config"`·`android:usesCleartextTraffic`를 주입한다(Release=`false`·시스템 CA 전용, Development=`true`·디버그 CA 허용).
  - `Assets/Plugins/Android/proguard-user.txt`: `UnityPlayer.UnitySendMessage`, `After333SecureCredentialStore`, `After333PlayIntegrity`, `After333GoogleSignIn`, Play Integrity Standard API 리플렉션 대상(`StandardIntegrityManager`·`Task`·`OnSuccessListener`/`OnFailureListener`), Credential Manager(`androidx.credentials.**`, `googleid`), LevelPlay/Unity Ads 브리지 keep 규칙을 정리했다(`mainTemplate.gradle`의 `**USER_PROGUARD**` 연결). 기존 SDK 파일 삭제 없음.
- **Windows Standalone DPAPI 자격 증명 저장소**:
  - `AccountCredentialStore`: Windows Standalone(`UNITY_STANDALONE_WIN && !UNITY_EDITOR`)은 `WindowsDpapiCredentialStore`(Win32 `CryptProtectData`/`CryptUnprotectData`, CurrentUser 범위·`CRYPTPROTECT_UI_FORBIDDEN`·키별 엔트로피·원자적 파일 저장)를 사용한다. Android Keystore·iOS Keychain·Editor `PlayerPrefs` 테스트 데이터는 유지한다.
  - `GetString`/`SetString`: 기존 평문 `PlayerPrefs`는 암호화 저장·`Flush`·재읽기 일치 검증에 모두 성공한 뒤에만 제거하며, 암호화 저장 실패 시 새 평문을 `PlayerPrefs`에 기록하지 않는다.
- **공개 `/server/status` 내부 진단 제거**:
  - `Server/Project333.PvpServer/Security/ServerStatusPayload.cs` 및 `Program.cs`: 비-`LocalTools`(Production/Staging/LanTest) 응답에서는 클라이언트·운영 점검 계약(`Status`, `ServerTimeUtc`, `PublicUrl`, `Database.{Status,Configured,Reachable}`, `Cards.{Status,CardCount}`, `Notice`, `Legal`, `Deployment.{Status,Ready}`, `AppIntegrity`, `PvP.{ReconnectGraceSeconds,InterruptedBattlePolicy}`, `BattleModes`, `ClientCompatibility`, `Authentication.Google.{Configured,DesktopCodeExchangeConfigured}`, `RewardedAds`, `RateLimits.Enabled`)만 유지하고, `Version`, `Environment`, `ListenUrl`, `Endpoints`, `Audit`, `AnomalyObservation`, DB 마이그레이션 수/최신 버전/메시지, 카드 스키마 버전, 배포 경고 목록, 요청 제한 수치/윈도우, Google 허용 ClientId 수는 `LocalTools`에서만 노출한다. `TestServerEndpoint.ps1`·`TestDeploymentReadiness.ps1`·`TestPublicPvpSmokeReadiness.ps1`도 공개 축소 응답과 로컬 진단 응답 모두 호환되게 갱신했다.
- **격리 검증 (`AG-20270101-04`)**:
  - `TempBuild/AG270104_Server` Release 빌드 오류 0, `RunAuthorityChecks --security-policy-only` 통과, `RunIsolatedRunAuthorityChecks.ps1`(`after333-run-authority-check-22e96ecdca2540f0880b6afb91e94d90`) **188/188 + 재시작·작업/선물 재전송·무DB 410** 통과, `AccountOperationClientChecks` 34그룹(`redirectLimit=0` 포함) 및 `RewardedAdClientChecks` 15그룹 통과.
  - Unity `C:\After333Validation` 15파일 SHA-256 일치(불일치 0), EditMode 7스위트(`ag270104_stage4_verify.xml`) **64/64 통과**(실제 Windows DPAPI 암복호화·손상·키 치환·이관·로그아웃·계정 전환·재로그인·Release 고정·Android 매니페스트 패치·ProGuard/`[Preserve]`·공개 `/server/status` 역직렬화 포함).
- **미검증 범위**: 실제 Android Release/Development APK Gradle 빌드·최종 병합 `AndroidManifest.xml` 및 R8(`AndroidMinifyRelease=1`) 실기기 검증(Google 로그인·Play Integrity·LevelPlay·Keystore), Windows Standalone Release `.exe` 실실행 DPAPI 검증, 운영 서버 배포.

## 감사 후속 4단계 재검토 및 5단계 (CDX-20270102-01, 2027-01-02 KST)

**변경 범위** — 1~5단계는 [2027-01-02 운영 반영](security_operations.md) 완료. DB 마이그레이션 없음. 기존 공개 이름과 패키지, 도메인, Play Integrity 관찰 정책을 유지한다.

### Release 빌드

- Release 주소 고정, HTTP 리다이렉트 차단, DPAPI 이관 시 재읽기 확인, 공개 상태 응답 호환성을 다시 검사했다. Android는 Gradle 프로젝트 생성 시 실제 BuildReport의 Development 옵션을 사용한다. **Release R8을 활성화**하고 기존 JNI·리플렉션·SDK 보존 규칙을 유지했다. R8은 자바·안드로이드 빌드에 적용된다.
- 사용자 Release 빌드에서 최종 병합 매니페스트의 allowBackup=false, usesCleartextTraffic=false 및 networkSecurityConfig, 실제 R8 실행·매핑 출력, Google 로그인, Integrity 관찰, 보상 광고와 재실행 후 세션 복구를 확인한다. Android 문제가 있으면 Release 난독화 설정만 원래 값으로 복원할 수 있다. Windows는 실제 Standalone에서 평문 이관, 손상 시 재로그인과 로그아웃을 확인한다.

### 요청 보호

- /battle은 업그레이드 전에 미인증 연결을 전역 128개, IP당 16개까지 허용한다. 설정은 `PROJECT333_BATTLE_PENDING_GLOBAL`, `PROJECT333_BATTLE_PENDING_PER_IP`다. 인증 성공 시 계정별 기존 제한으로 전환하고 전송 실패·취소·종료 시 반환한다. 기존 인증 시한은 기본 30초이며 KeepAlive로 연장되지 않는다.
- 광고 콜백은 별도 분당 요청 수·동시 처리 수를 사용한다. `PROJECT333_LEVELPLAY_CALLBACK_` 뒤에 PER_MINUTE(1200), PER_IP_PER_MINUTE(300), CONCURRENT(32), CONCURRENT_PER_IP(16)를 붙인다. 수치는 초기값이며 실제 운영 부하에서 측정한 값은 아니다. 초과 요청은 대기 없이 429와 Retry-After를 반환한다. 대행사 공유 IP의 정상 재시도와 처리 지연을 관찰한 뒤 조정한다. 앱 로그는 분당 사유별 건수, 이상 관찰은 집계창 내 코드당 최초 거절과 집계만 기록한다.
- [LevelPlay 서명·재시도 규격](https://docs.unity.com/en-us/grow/levelplay/platform/settings/server-to-server-callback)에 따라 서명은 원래 timestamp, eventId, userId, rewards로 확인한다. dynamicUserId는 서버가 발행한 시도 및 계정에 대조한다. appKey는 서버에 설정된 경우 필수이며 placement는 전달된 경우 저장값에 대조한다. 둘은 서명에 포함되지 않는다. 잘못된 요청으로 정상 대기 시도를 영구 거절하지 않는다.
- [LevelPlay 이벤트 필드](https://docs.unity.com/en-us/grow/levelplay/platform/settings/event-handlers)의 12자리 yyyyMMddHHmm은 UTC로 해석한다. 기존 테스트의 Unix 초 및 밀리초도 처리한다. 최초 지급은 서명 시각이 시도 생성~만료 범위(양쪽 2분 오차)이며 수신 시각보다 2분 넘게 미래이거나 9일 넘게 오래되지 않아야 한다. 공식 재시도 기간인 첫 24시간과 이후 7일에 여유를 뒀다. 지급 완료 재전송은 재지급 없이 OK, 새로 시작한 시도는 유지한다.
- **운영 전 확인** — 공식 표에 시간대와 재시도 시 timestamp 재생성 여부가 명시되어 있지 않다. 제공자 테스트에서 시간대·지연 시각 유지·정상 appKey/placement 설정과 응답 시간(공식 제한 400ms)을 확인한다. 재서명 시각이 원래 시도 범위를 벗어나면 자동 지급하지 않는다. `callback_outside_attempt` 증가 시 원본 로그에 비밀값을 남기지 않고 사업자 지급 기록과 서버 영수증을 대조한다.

### Caddy 예시와 복원 절차 (운영 적용 이력은 security_operations.md 참조)

기존 사이트의 TLS·기타 경로·로그 설정을 보존하면서 필요한 부분만 병합한다. 한 대의 로컬 Caddy를 전제로 ASP.NET Core는 127.0.0.1 및 ::1 한 홉만 신뢰한다. Kestrel은 루프백에만 둔다. CDN 또는 다른 프록시를 추가할 때는 [전달 헤더 신뢰 범위](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0)를 재설계한다.

```caddyfile
{
    log default {
        format filter {
            wrap json
            fields {
                request>uri delete
                request>headers delete
            }
        }
    }
}

api.after333.com {
    log {
        format filter {
            wrap json
            fields {
                request>uri delete
                request>headers delete
            }
        }
    }
    @ad path /ads/levelplay/rewarded-callback*
    log_skip @ad
    header {
        ?X-Content-Type-Options nosniff
        X-Frame-Options DENY
        Referrer-Policy no-referrer
        Strict-Transport-Security "max-age=300"
    }
    reverse_proxy 127.0.0.1:7333
}
```

- [Caddy 필드 필터](https://caddyserver.com/docs/caddyfile/directives/log)와 [log_skip](https://caddyserver.com/docs/caddyfile/directives/log_skip)을 함께 적용하는 예시다. URI 및 요청 헤더 전체 제거는 이 로거가 처리하는 다른 경로의 진단 정보도 줄인다. 별도 로그 수집기·오류 로그도 확인한다. 공개 HTTPS 전용 호스트에서 기존 HSTS 정책을 약화하지 않고, 새 적용은 짧은 기간부터 검토한다. 서브도메인 확대·preload는 별도 판단한다. 별도 엣지 제한 플러그인은 가정하지 않는다.
- 운영 변경 승인 후에만 현재 설정을 별도 보관한다. 동일 버전의 격리 호스트에서 `caddy validate --config Caddyfile --adapter caddyfile` 실행 후 가짜 마커로 정상·거절·업스트림 오류 로그에 쿼리/헤더가 남지 않는지 확인한다. HTTPS 상태 조회, /battle 업그레이드와 재접속, 전달 IP, 429를 점검한다. 문제가 있으면 보관한 설정을 다시 검증한 뒤 복원하고 같은 검사를 반복한다. 이미 브라우저에 저장된 HSTS는 즉시 해제되지 않는다.

### 통합 검증 결과

- 서버 .NET 10 잠금 Release 빌드 오류 0, 경고 129. 테스트 프로젝트의 명시적 Compile 목록 누락을 수정하고 새 PostgreSQL과 루프백 서버에서 193개 검사 통과. 추가로 격리 프로세스 재시작·무DB 응답 확인. 로그는 `TempBuild/CDX270108/{server,test}.log` 참조.
- 기존 1~3단계 매치·전적·복구·소켓 공개 범위, 4단계 공개 상태 계약, 5단계 IP별 429 및 Retry-After, 인증 전 한도·반환·시한, 동일 요청 6건 동시 지급 1회, 7일 지연, 잘못된 서명·시각·앱·배치, 합성 식별자 로그 미노출을 확인했다. 의도적인 관찰 로그 저장 실패 검사에서는 IOException이 예상되며 잔액·전적 불변 검사가 통과했다.
- AccountOperationClientChecks 34그룹, RewardedAdClientChecks 15그룹 통과. `C:\After333Validation\TestResults\cdx270201-security.xml` EditMode 7스위트 64/64 통과. Android·Windows 실제 앱 빌드와 SDK 연동, Caddy 구문·실서버 검증과 배포는 하지 않았다.
