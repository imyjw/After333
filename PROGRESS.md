# 33OR3 — 공통 진행 현황

갱신: **2026-12-18 KST**, 담당: Claude Code. 소스 기준 `main` / HEAD `828b3efd`(2026-12-12 커밋 정리: `ba053456` 리롤 `CC-20261212-01`, `481be213` 강화 증가량 `CC-20261211-07`·`CC-20261212-03`, `828b3efd` 문서 `CC-20261212-02`·`-04`; 미푸시) ← `52c1f897`·`18e21591`(전투 자동 복귀 `CC-20261212-05`, 푸시 완료) ← `a98e524d`(2026-12-11, `CC-20261211-06` 포함, 푸시 완료; 그 아래 `c3eee06e`에 `CC-20261209-02~03`·`CC-20261209-05~08`·`CC-20261210-01~10` 포함). 미커밋 소스 완료·격리 검증: `CC-20261212-06~08`(보너스 던전·별의 조각·요일 던전, [규칙](docs/daily_dungeon.md), 마이그레이션 `0031`~`0033`), 경제 개편 설계 `CC-20261213-01`([경제 설계안](docs/economy_design.md)) · 1단계 `CC-20261213-02`(`0034`) · 2단계 `CC-20261213-03`(`0035`) · 3단계/주간 보고서 `AG-20261213-01`(`0036`) · 카드팩 개봉 전용 씬/미개봉 보관함/관리자 선물함 6종 카드팩 지급 `AG-20261213-02`(`0037`~`0038`, 모두 미커밋·미배포). 폰트 SDF 2개(`ThaleahFat_TTF SDF.asset`)의 미커밋 변경은 Editor가 동적 아틀라스를 채운 것이라 커밋하지 않았다. 운영: `Lightsail_20261212_004534`(2026-12-12, 마이그레이션 `0030` 적용 — 사용자 보고. 미커밋 작업 트리에서 빌드했으므로 포함 범위는 배포 당시 작업 트리 기준이며 이 문서에서 다시 확인하지 않았다). 이 파일은 Codex·Antigravity·Claude Code의 현재 상태 요약이며 이전 대화나 실서비스 전수 검증을 대신하지 않는다. 공통 작업 규칙은 [AGENTS.md](AGENTS.md)(Claude Code는 [CLAUDE.md](CLAUDE.md) 경유). 새 에이전트 첫 사용은 [최근 개발 인계](docs/antigravity_handoff.md) → [협업 절차](docs/agent_collaboration.md)를 읽는다.

## 진행 중 작업 예약

새 작업자는 현재 checkout·사용자 변경을 확인한 뒤 아래에 범위를 예약한다(`AG-`/`CDX-`/`CC-YYYYMMDD-NN`).

| 작업 ID | 담당 | 목표 / 완료 조건 | 파일 범위 | branch / checkout | 상태·다음 행동 |
|---|---|---|---|---|---|
| `CDX-20270102-02` | Codex | 보안 후속 선별 커밋·푸시·운영 배포와 Caddy | 보안 1~5·운영 설정·PROGRESS | main / C:\Project_333 | **운영 적용 완료, 예약 해제**. main 16e45fb7 푸시, 게시본 격리 193개 및 재시작·무DB 통과. 02:08 KST 전투 0건 전환, Caddy 적용, 외부 HTTPS 200·DB 정상·WSS KeepAlive. Android 실기기·실광고 미검증. [배포와 복구](docs/security_operations.md) |
| `CDX-20270102-01` | Codex | 보안 후속 4단계 확인·5단계 구현·1~5 통합 검토 | 서버·관련 검증·클라이언트 보안·docs·PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증 완료, 예약 해제**. [보안 검토·설정·복원](docs/server_security.md) Release R8·빌드 옵션 보완, 광고 시각/재시도·요청 제한·로그 집계, 미인증 소켓·프록시 보호. Release 오류 0(경고 129), 격리 서버 193개+재시작·무DB, 클라이언트 34+15그룹, Unity 64/64 통과. 실기기·실광고·Caddy 미검증, 운영 미배포. |
| `AG-20270101-04` | Google Antigravity | 보안 감사 후속 4단계(V-03, V-09): Release 엔드포인트 고정·리다이렉트/자격증명 보호, Unity `DevelopmentOnly`·Android 네트워크 보안/백업 차단·R8 keep 규칙, Windows Standalone DPAPI 자격 증명 저장소·안전 이관, `/server/status` 공개 응답 축소 및 자동 검증([지침](docs/security_gemini_4_5.md), 5단계는 사용자 요청으로 보류) | `Assets/Project333/Runtime/{Application/Accounts/{Project333ClientProfile,AccountHttpTransport,AccountCredentialStore}.cs,Application/Online/WebSocketBattleMessageSender.cs,Presentation/{Project333ServerEndpointSettings,GameStartSceneController}.cs}`, `Assets/Project333/Editor/After333AndroidSecurityBuildProcessor.cs(.meta)`, `Assets/Plugins/Android/proguard-user.txt(.meta)`, `ProjectSettings/ProjectSettings.asset`, `Assets/Project333/Tests/EditMode/{Project333ServerEndpointSettingsTests,AccountCredentialStoreTests,ReleaseClientSecurityTests}.cs(.meta)`, `Server/Project333.PvpServer/{Program.cs,Security/ServerStatusPayload.cs,Tools/Test*.ps1}`, `Server/Project333.{RunAuthorityChecks,AccountOperationClientChecks,RewardedAdClientChecks}/*`, `docs/server_security.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증 완료, 예약 해제**(2027-01-01; 후속 5단계 미진행). [보안 문서](docs/server_security.md). **(소스 완료)** Release `https://api.after333.com`·`wss://api.after333.com/battle` 고정·`redirectLimit=0`·개발 패널 Release 차단, `insecureHttpOption: 1(DevelopmentOnly)`·`useCustomProguardFile: 1`·`After333AndroidSecurityBuildProcessor`(Release 평문 차단·`allowBackup=false`·UTF-8 매니페스트 병합)·`proguard-user.txt`(R8 keep 규칙, `AndroidMinifyRelease=0` 유지), Windows Standalone CurrentUser DPAPI 저장소+재읽기 검증 이관(실패 시 평문 금지), `/server/status` 비-`LocalTools` 내부 진단 제거+점검 스크립트 3종 호환. Codex `CDX-20270101-07` 미커밋 변경 전량 보존. **(격리 검증)** `TempBuild/AG270104_Server` Release 빌드 오류 0, `RunAuthorityChecks --security-policy-only`·`RunIsolatedRunAuthorityChecks.ps1`(`after333-run-authority-check-22e96ecdca2540f0880b6afb91e94d90`) **188/188 + 재시작·무DB 410**, `AccountOperationClientChecks` 34그룹, `RewardedAdClientChecks` 15그룹, Unity `C:\After333Validation` 15파일 SHA-256 일치 및 EditMode 7스위트(`ag270104_stage4_verify.xml`) **64/64 통과**, `git diff --check` 경고 0·`.meta` 3건 완비. **(실기기·운영 미검증)** 실제 Android APK 빌드/최종 병합 매니페스트/R8 실기기 동작, Windows Standalone `.exe` 실실행, 운영 배포, 미커밋 |
| `CDX-20270101-07` | Codex | 보강 1~3 정식 매치·런 포기·결과 복구·전투 공개 범위 | Server/Project333.PvpServer·RunAuthorityChecks·docs·PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증 완료, 예약 해제**. 정식 매치·런 포기 차단·결과 격리·메시지 공개 범위. Release 오류 0, 격리 188개 및 재시작·DB 미설정 통과. 실기기 미검증·운영 미배포. [검증·복구](docs/server_security.md) / [Gemini 4~5단계](docs/security_gemini_4_5.md) |
| `CDX-20270101-06` | Codex | 보안 변경 선별 검증·커밋·푸시 | 서버·클라이언트 보안·검증·운영 문서·PROGRESS.md | main / C:\Project_333 | **선별 검증 완료, 예약 해제**. [보안 정책](docs/server_security.md)·[운영 결과](docs/security_operations.md). 보안 관련 서버·클라이언트·운영 문서만 선별. 스테이징 사본에서 .NET 10 잠금 Release 빌드 성공(기존 경고 129, 오류 0), 보안 정책·관찰 7그룹·Play Integrity 5그룹·백업 8건 통과. 이번 커밋에서 Unity·운영 재배포 없음. 카드·튜토리얼·설정 디자인 변경은 별도 유지. |
| `CDX-20270101-05` | Codex | cloud-init 로그 순환 중복 해소 | 운영 logrotate·docs/security_operations.md·PROGRESS.md | main / C:\Project_333 | **운영 수정·검증 완료, 예약 해제**. 내용 동일한 obsolete 규칙만 분리 백업, 전체 logrotate 디버그 검사 오류 0·로그별 처리 1회. 게임 재시작·강제 순환 없음. 다음 정기 실행 미확인. 미커밋 |
| `CDX-20270101-04` | Codex | Lightsail 게임 서비스 부팅 자동 시작·장애 복구 및 검증 | 운영 systemd·Server/Project333.PvpServer/Tools/systemd·AGENTS.md·docs/{lightsail_operations,security_operations,current_project_status,mybox_database_backup,postgres_restore_runbook}.md·PROGRESS.md | main / C:\Project_333 | **소스·격리 시험·운영 재부팅 검증 완료, 예약 해제**. [결과](docs/security_operations.md)·[운영 절차](docs/lightsail_operations.md). 비정상 종료 10초 후 복구, 무응답 3회, 시작 제한 및 수동 중지 격리 검증. 승인한 19:25:35 KST 운영 재부팅 후 게임 21초 자동 시작, 25초 외부 HTTPS·DB·카드 정상, WSS·방화벽·인증서·백업 상태·첫 타이머 통과. 운영 강제 장애 주입·실전 대전 미실시. diff·meta 통과. 별도 cloud-init 로그 순환 중복 미수정, 미커밋 |
| `CDX-20270101-03` | Codex | Lightsail IPv4·IPv6 방화벽, 백업 SSH·운영 상태 대조 | docs/security_operations.md·docs/server_security.md·PROGRESS.md | main / C:\Project_333 | **운영 확인 완료·예약 해제**. [운영 기록](docs/security_operations.md)·보안 문서 갱신. IPv4·IPv6 웹 80/443, SSH 관리 IPv4 한 곳과 브라우저만 허용, 5432/7333 비공개 확인. 이미 충족해 설정 변경 없음. SSH 출발지 일치·HTTPS/WSS·DB·백업 상태 정상. 기존 10:58 실기기 검증 유지. diff·신규 .meta 검사 통과. 21시 자연 실행 미확인, 별도 OS 재부팅 대기(게임 수동 시작 유지), 미커밋 |
| `CDX-20270101-02` | Codex | 보안 후속·Google Play Integrity 실기기 및 AWS 접근 재확인 | 보안 연동·격리 검증·docs·PROGRESS | main / C:\Project_333 | **실기기 검증·운영 관찰 완료, AWS 로그인 대기·예약 해제**. 소스 변경 없이 [운영 기록](docs/security_operations.md)·보안 절차 갱신. 사용자가 빌드·설치한 APK 서명·클래스·콜백·설치본 해시 확인. 운영 Google 공개 키 대조·격리 사전 검사 통과, 무접속 10:56 KST 관찰 활성. 10:58 실제 게임 시작 Google 디코딩 성공 1건, 기기 무결성 충족, 직접 설치 APK 미인식·라이선스 미평가. 2027-04-01 인증서 만료 전 교체 필요. diff 검사·신규 에셋 meta 통과. 미검증은 Play 배포본 및 AWS 클라우드 방화벽, 미커밋 |
| `CDX-20270101-01` | Codex | 운영 백업·격리 복원, 방화벽·DB 권한 정비, .NET 10·서버 배포, Play Integrity 연동 | 운영/검증·도구·보안 설정·docs·PROGRESS | main / C:\Project_333 | **운영 배포·격리 검증 완료, 외부 인증/실기기 대기, 예약 해제**. 운영 DB 백업 복구·MYBOX 드라이브 실제 복원(38표·39버전·114인덱스·11집계)·21시 작업 시험 실행 정상. 호스트 5432/7333 외부 차단·DB 역할 분리·ASP.NET 10.0.16·Lightsail_20270101_013132 운영 적용(이전 운영 카드 유지), 실 HTTPS/WSS 정상. 제한 DB 184/184·Unity 74/74·Android Java Release AAR·diff/meta 통과. [적용 및 복귀 기록](docs/security_operations.md). 잔여 AWS 콘솔 IPv4/IPv6·SSH, 21시 자연 실행, Play Console/Cloud·ADB 승인 및 실제 토큰(서버 Off), 미커밋 |
| `CDX-20261231-07` | Codex | 보안 3~4 검토·5~6 운영 점검/복구/통합 | Server·Android Integrity·런 시작 세션·보안 도구·관련 테스트·docs·PROGRESS | main / C:\Project_333 | **2027-01-01 소스 완료·격리 검증, 예약 해제**. Play Integrity 큐·오류 필터·세션 재확인·Android 선택 의존성, DB verify/마이그레이션 분리, 백업 상태·합성 복원, 로컬 Git 제외 배포 도구 보강. 서버 기본/제한 계정 각각 184/184, 복원 비교 153개 일치, Unity EditMode 74/74, 백업 모의 8건, 잠금 게시·설정 11종·Java 컴파일·diff/meta 통과. **운영 읽기 전용** 12/31 예약은 노트북 DB, Lightsail 최근 결과 11/15, ASP.NET 8만 확인. [전환 전 조치·미검증](docs/security_operations.md) 참조. 실기기/실백업 복원/클라우드 방화벽 미확인, 미커밋·미배포 |
| `AG-20261231-08` | Google Antigravity | 보안 강화 4단계: Android App Integrity(Google Play Integrity Standard API 관찰 전용, 기본 비활성·로그인 후 최초 실전 런 시작 단일 지점) 및 클라이언트 보호(키스토어/키체인·Release 디버그/목 차단) 구현·격리 검증([지침](docs/security_gemini_3_4.md)) | `Server/Project333.PvpServer/{Security/PlayIntegrity*,Security/ServerSecurityPolicy.cs,Observability/AnomalyObservationService.cs,Runs/RunDtos.cs,Program.cs}`, `Server/Project333.RunAuthorityChecks/{PlayIntegrityObservationChecks.cs,RunAuthorityChecks.cs,RunAuthorityChecks.csproj}`, `Assets/Project333/Runtime/Application/Accounts/{ClientSecurityLog,AppIntegrityRequestHash,AppIntegrityModels,AppIntegrityAndroidCallbackReceiver,AndroidPlayIntegrityProvider,AppIntegrityObservationCoordinator}.cs`(+`.meta`), `Assets/Plugins/Android/After333PlayIntegrity.java`(+`.meta`), `Assets/Project333/Runtime/Application/Accounts/{GuestAuthClient,ServerRunClient,AccountCredentialStore,AccountSessionState}.cs`, `Assets/Project333/Runtime/Presentation/GameStartSceneController.cs`, `Assets/Project333/Tests/EditMode/AppIntegrityObservationTests.cs`(+`.meta`), `docs/server_security.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-31). [3~4단계 보안 문서](docs/server_security.md). **(서버)** `PlayIntegrity{Settings,Models,ObservationService}.cs`·`GooglePlayIntegrityTokenVerifier.cs`(기존 `Google.Apis.Auth 1.80.0` 재사용, `packages.lock.json` 무변경·신규 NuGet 0), 기본 Off(`PROJECT333_PLAY_INTEGRITY_ENABLED=false`), `POST /runs/start` 커밋 후 비동기 분리 관찰(티켓 차감·세션 교체·영수증 무간섭), `requestHash`/패키지/발급 시각/선택 서명 인증서/앱·기기 판정 검증 및 원문 토큰·논스 비저장, `ServerSecurityPolicy`에서 공개 환경 목 검증기 차단 및 활성화 시 자격 증명 사전 검사 추가. **(Unity/Android)** `After333PlayIntegrity.java`(리플렉션 기반 Standard API 브리지로 SDK 미포함 빌드도 컴파일/무크래시 호환)·`AndroidPlayIntegrityProvider`·`AppIntegrityObservationCoordinator`(기본 Off·로그인 후 최초 실전 런 시작 1회 상한·튜토리얼 격리·Release 빌드 목 주입 차단)·`AppIntegrityRequestHash`(서버와 SHA-256 골든 벡터 일치). 기존 Android Keystore/iOS Keychain 유지 + 모바일 빌드 `PlayerPrefsAccountCredentialStore` 컴파일 제외 + `ClientSecurityLog.LogDev`·개발 스모크 패널 릴리스 제외. **격리 검증**: `TempBuild/AG3108_*` 서버 빌드·`-p:RestoreLockedMode=true` 잠금 게시/NuGet 감사 통과, `--check-security` 3조건(기본 Off=0·운영 mock=2·운영 자격증명 누락=2), `RunAuthorityChecks --security-policy-only`(1~4단계 전 그룹), `RunIsolatedRunAuthorityChecks.ps1`(`after333-run-authority-check-27331ac541b4434886f59fa48d6bc46b`) **184/184 + 재시작·무DB 410·DB 불변성·HTTP 호환**, `AccountOperationClientChecks`(34그룹)·`RewardedAdClientChecks`(15그룹), Unity `C:\After333Validation` 21파일 SHA-256 일치 및 EditMode 8스위트(`TestResults\ag3108_stage4_security_verify.xml`) **73/73 통과**. **미검증**: 실제 Android 기기 Play Integrity SDK Gradle 빌드·실제 Google Play Integrity API 호출·Play Console/Cloud 설정·운영 배포, 미커밋 |
| `AG-20261231-07` | Google Antigravity | 보안 강화 3단계: 서버 이상 행동 관찰 모듈(전투 명령 거절·경제/팩/강화·반복 자동화 통계·사람 PvP 승부조작 관찰·보상 광고 콜백 관찰, 관찰 전용·비차단·PII 차단·메모리/출력 상한) 구현 및 합성·격리 검증([지침](docs/security_gemini_3_4.md)) | `Server/Project333.PvpServer/{Observability/Anomaly*,BattleSessions/BattleClientConnection.cs,BattleResults/{BattleResultStore,BattleResultOutbox}.cs,Runs/{RunDtos,RunStartService}.cs,Program.cs}`, `Server/Project333.RunAuthorityChecks/{AnomalyObservationChecks.cs,RunAuthorityChecks.cs,RunAuthorityChecks.csproj}`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-31). `Observability/AnomalyObservation{Settings,Models,Service}.cs` 신설(관찰 전용·자동 제재/차단 없음, 유계 비동기 `Channel` + `BackgroundService`, HMAC-SHA256 불투명 `acct_<16hex>` 참조·ASCII 코드 정제·PII 차단, 별도 `Audit/Anomaly/anomaly_YYYYMMDD.jsonl` + 보관 정리 시 `audit_*.jsonl` 무삭제, 분당 출력/추적 계정·쌍 LRU 상한, 설정/끄기 `PROJECT333_ANOMALY_OBSERVATION_ENABLED`). 5개 서버 확정 관찰 경로 연동(전투 명령 거절 분류·경제/팩/강화 영수증 재전송 구분·지속 반복 자동화 통계·사람 대 사람 PvP 쌍 편중+소규모 풀 문맥·LevelPlay 기존 검증/응답/지급 무변경 콜백 관찰). **격리 검증**: `Project333.PvpServer` Release 빌드 오류 0·경고 129(기존과 동일), `RunAuthorityChecks --security-policy-only` 보안 정책 3종 + 3단계 합성 7그룹 통과, `RunIsolatedRunAuthorityChecks.ps1`(`after333-run-authority-check-9f93df7fd7814aa19a32a4953ba97e99`) **183/183 + 프로세스 재시작·무DB 410 + DB 불변성(관찰 ON/OFF/싱크 실패 시 잔액·팩·강화·승패 100% 동일)** 통과, 실제 서버 생성 `Audit\Anomaly\anomaly_20261231.jsonl` 분리·무PII 확인. **미검증**: 운영 서버 배포·실사용자 트래픽 임계치 조정, 미커밋 |
| `CDX-20261231-06` | Codex | 보안 1~2단계 .NET 10·운영 경계·계정·요청 제한·오류 보호 및 격리 검증 | Server·관련 배포/검사 도구·AGENTS·docs·PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**. [변경·운영 전제와 시험](docs/server_security.md), [Gemini 3~4단계](docs/security_gemini_3_4.md). .NET 10 8개 빌드·잠금 게시·설정 사전 검사 5개·보안 정책·격리 서버 182건 및 재시작·클라이언트 모의·AI 선택 5종 통과, diff 확인. TempBuild/CDX3106. 전체 AiChecks는 기존 NuclearChecks.cs:63 실패(net8 원본에서도 동일). 운영 ASP.NET Core 10과 Google 설정 확인 필요. 실기기·외부 OAuth·운영 미검증/미배포. |
| `CDX-20261231-05` | Codex | 보안 강화 우선순위·.NET 10 격리 호환성 평가 | TempBuild/CDX3105·PROGRESS | main / C:\Project_333 | **격리 검증 완료·예약 해제**. 25efa9b2 기준 서버와 검사 도구의 TempBuild/CDX3105 사본만 net10.0으로 바꿔 Release 빌드 성공(오류 0, nullable 경고 129). 임시 PostgreSQL + loopback 기존 검사 66그룹 통과(단일 로그인14·닉네임8·계정 동의/삭제4·리롤9·던전/팩31). 원본 net8.0 유지, 운영·실기기·전체 회귀·패키지 보안 감사 미실시. .NET 8 지원 종료(2026-11-10)로 서버 및 배포 경로의 .NET 10 LTS 전환 우선 권고. |
| `AG-20261230-08` | Google Antigravity | 사용자 최신 수정 마나 아이콘(`32×32`·`48×48`)을 `BattleUI/ResourceIcons/Mana.png` 및 `Localization/CardResourceIconsAtlas.png`(1번 칸)에 교체·동기화·Unity 격리 검증 | `Resources/Project333/BattleUI/ResourceIcons/Mana.png`, `Resources/Project333/Localization/CardResourceIconsAtlas.png`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-30). 사용자 최신 수정 마나 `32×32`(`bbox=(1,1)-(31,31)`, `semi=0`)를 4× 정수배 무손실 `128×128` POT로 [Mana.png](Assets/Project333/Resources/Project333/BattleUI/ResourceIcons/Mana.png)에 교체하고, [CardResourceIconsAtlas.png](Assets/Project333/Resources/Project333/Localization/CardResourceIconsAtlas.png)의 1번 칸(마나)만 `112×112`(8px 여백)로 교체(0·2·3·4·5번 칸 골드·기·전력·물리/마법 방어력 원본 픽셀 무손실 유지; `.meta` GUID·`Trilinear`·`MipMap`·무압축 설정 유지). `32×32`·`48×48` 원본 모두 `TempBuild/ResourceIconDrafts/Mana_Confirmed_{32,48}.png`에 갱신 보관. **격리 검증**: `C:\After333Validation` 2파일 SHA-256 일치(불일치 0), 결과 텍스처 2종 육안 검수 완료, Unity EditMode 3개 스위트(`TestResults\ag3008_mana_verify.xml`) **47/47 통과**(실패 0·스킵 0; `AccountWalletViewTests`·`CardLocalizedFacePilotTests`·`CardPreviewDefenseStripTests`), `git diff --check` 경고 0. **미검증**: Android/Windows 실기기 화면·앱 재빌드, 미커밋 |
| `AG-20261230-07` | Google Antigravity | 사용자 제작 32×32 물리·마법 방어력 아이콘(`PhysicalDefense.png`·`MagicDefense.png`) 전 UI 반영 및 텍스처 임포트(128×128 POT·MipMap·Trilinear·무압축·alphaIsTransparency)·카드 인라인 아틀라스(`CardResourceIconsAtlas.png` 4·5번 칸) 교체·회귀 테스트·Unity 격리 검증 | `Resources/Project333/BattleUI/StatIcons/{PhysicalDefense,MagicDefense}.png(.meta)`, `Resources/Project333/Localization/CardResourceIconsAtlas.png`, `Tests/EditMode/{CardPreviewDefenseStripTests,AccountWalletViewTests}.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-30). **(1) 신규 32×32 물리·마법 방어력 아이콘 전 UI 반영**: 사용자 제작 물리 방어력(`32×32`, `bbox=(2,0)-(31,32)`, `semi=0`) 및 최종 수정 마법 방어력(`32×32`, `bbox=(2,0)-(30,32)`, `semi=0`, 6px 추가 다듬기 반영)을 4× 정수배 무손실 `128×128` POT로 [PhysicalDefense.png](Assets/Project333/Resources/Project333/BattleUI/StatIcons/PhysicalDefense.png)·[MagicDefense.png](Assets/Project333/Resources/Project333/BattleUI/StatIcons/MagicDefense.png)에 교체하고, [CardResourceIconsAtlas.png](Assets/Project333/Resources/Project333/Localization/CardResourceIconsAtlas.png)의 4·5번 칸(`pdef`·`mdef`)만 `112×112`(8px 여백)로 교체(0~3번 칸 골드·마나·기·전력 원본 픽셀 무손실 유지; 원본 2종 `TempBuild/DefenseIconDrafts/{PhysicalDefense,MagicDefense}_Confirmed_32.png` 보관). **(2) 축소 깨짐 근본 교정**: 기존 NPOT `98×109`/`99×111` + `FilterMode.Point` + `enableMipMap: 0`을 두 `.meta`(GUID `072d896809eb40b3891e41e92289f8e4`·`943c370694244ad2b1e2e3a8b7759620` 및 `spriteID` 보존) 모두 `enableMipMap: 1`·`filterMode: 2(Trilinear)`·`alphaIsTransparency: 1`·`nPOTScale: 0`·무압축으로 교정. **(3) 회귀 테스트·격리 검증**: [CardPreviewDefenseStripTests.cs](Assets/Project333/Tests/EditMode/CardPreviewDefenseStripTests.cs) 및 [AccountWalletViewTests.cs](Assets/Project333/Tests/EditMode/AccountWalletViewTests.cs)에 `128×128`·`Trilinear`·`MipMap`·무압축 단언 반영. `C:\After333Validation` 7파일 SHA-256 일치(불일치 0), 결과 텍스처 3종 육안 검수 완료, 1차 8개 스위트(`TestResults\ag3007_defense_verify.xml`) **141/141 통과** 및 최종 수정 마법 방어력 동기화 후 4개 스위트(`TestResults\ag3007_final_verify.xml`, `AccountWalletViewTests`·`CardPreviewDefenseStripTests`·`OccupantDefenseIconTests`·`CardLocalizedFacePilotTests`) **50/50 통과**(실패 0·스킵 0), `git diff --check` 경고 0. **미검증**: Android/Windows 실기기 화면·앱 재빌드, 미커밋 |
| `CDX-20261230-04` | Codex | 튜토리얼 커밋·푸시 | Tutorial·계정 연동·테스트·문서 | main / C:\Project_333 | **예약 해제**. 튜토리얼 구간 분리 후 인덱스 기준 Runtime·EditMode 컴파일 통과. 별도 카드·설정·배경 변경은 로컬 유지. |
| `CDX-20261230-03` | Codex | 간소화 튜토리얼 3~7 검토·8~9 계정 연동/통합 검증 | Server/PvpServer·RunAuthorityChecks, Runtime/Accounts·Auth·GameStart·Tutorial·Draft, Tests, docs/intro*, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**. [3~7 검토 및 8~9 구현·검증 기록](docs/intro_tutorial_implementation.md). 계정별 자동 진입·복귀 우선·공지 보류·중단 재시작/스킵·기프트 조회·최초 실전 안내 저장. 중단이 스킵으로 저장되던 오류와 전장/자원 강조 순서 수정. 서버 빌드·0039 버전 등록 보완 후 격리 HTTP/PostgreSQL 8/8, Unity 30c 회귀 317/317, 강조 수정 후 30d 입문 37/37(중복 포함), diff·meta 확인. 실기기·Google 로그인 미검증, 운영 미배포. 반영 시 서버/0039와 클라이언트 필요. |
| `AG-20261230-06` | Google Antigravity | 사용자 수정 외곽선 제거 마나 아이콘(`32×32`·`48×48`)을 `BattleUI/ResourceIcons/Mana.png` 및 `Localization/CardResourceIconsAtlas.png`(1번 칸)에 반영·동기화·Unity 격리 검증 | `Resources/Project333/BattleUI/ResourceIcons/Mana.png`, `Resources/Project333/Localization/CardResourceIconsAtlas.png`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-30). 사용자가 외곽선을 제거해 전달한 신규 마나 `32×32`(`bbox=(1,1)-(30,30)`, `semi=0`)를 4× 정수배 무손실 업스케일(`128×128`)로 [Mana.png](Assets/Project333/Resources/Project333/BattleUI/ResourceIcons/Mana.png)에 교체하고, [CardResourceIconsAtlas.png](Assets/Project333/Resources/Project333/Localization/CardResourceIconsAtlas.png)의 1번 칸(마나)만 `112×112`(8px 여백·`TileFlipXY` 무번짐)로 교체(0·2·3·4·5번 칸 골드·기·전력·물리/마법 방패 원본 픽셀 무손실 유지; `.meta` GUID·`Trilinear`·`MipMap`·무압축 설정 유지). `48×48` 원본도 `TempBuild/ResourceIconDrafts/Mana_Confirmed_48.png`에 갱신 보관(기존 외곽선 버전은 `Mana_Outlined_{32,48}.png` 백업). **격리 검증**: `C:\After333Validation` 2파일 SHA-256 일치(불일치 0), 결과 텍스처 2종 육안 검수 완료, Unity EditMode 3개 스위트(`TestResults\ag3006_mana_verify.xml`) **76/76 통과**(실패 0·스킵 0; `AccountWalletViewTests`·`CardLocalizedFacePilotTests`·`TutorialSceneControllerTests`), `git diff --check` 경고 0. **미검증**: Android/Windows 실기기 화면·앱 재빌드, 미커밋 |
| `AG-20261230-05` | Google Antigravity | 신규 32×32 픽셀 아트 자원 아이콘 4종(사용자 제작 마나·확정 기 C 태극·전력·사용자 확정 골드) 전 UI 반영 및 텍스처 임포트(MipMap·Trilinear·무압축·alphaIsTransparency)·카드 인라인 아틀라스(`CardResourceIconsAtlas.png`) 교체·회귀 테스트·Unity 격리 검증 및 GPU 캡처 | `Resources/Project333/BattleUI/ResourceIcons/{Mana,Qi,Power,ServerGoldIcon128,ServerGoldIcon256}.png(.meta)`, `Resources/Project333/UI/{ServerGoldIcon64,ServerGoldIcon128}.png(.meta)`, `Resources/Project333/Localization/CardResourceIconsAtlas.png(.meta)`, `Editor/Project333AccountWalletBuilder.cs`, `Tests/EditMode/AccountWalletViewTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-30). **(1) 신규 32×32 픽셀 아트 4종 전 UI 반영**: 사용자 확정 마나(`32×32`, 4× 무손실 `128×128`; `48×48` 원본은 `TempBuild/ResourceIconDrafts/Mana_Confirmed_48.png` 별도 보관)·확정 기 C 태극(`Qi_C_Taiji_32`)·전력(`Power_32`)·사용자 확정 골드(`Gold_Confirmed_32`)를 [Mana.png](Assets/Project333/Resources/Project333/BattleUI/ResourceIcons/Mana.png)·[Qi.png](Assets/Project333/Resources/Project333/BattleUI/ResourceIcons/Qi.png)·[Power.png](Assets/Project333/Resources/Project333/BattleUI/ResourceIcons/Power.png)·`BattleUI/ResourceIcons/ServerGoldIcon{128,256}.png`·`UI/ServerGoldIcon{64,128}.png`(2의 거듭제곱 `64`/`128`/`256` 정수배 업스케일) 및 [CardResourceIconsAtlas.png](Assets/Project333/Resources/Project333/Localization/CardResourceIconsAtlas.png)(`768×128`, 0~3번 칸 `[골드, 마나, 기, 전력]` `112×112` 중앙 배치·8px anti-bleed 여백 유지, 4~5번 칸 `pdef`/`mdef` 방패 원본 무손실 보존)에 적용하고 기존 `.meta` 8종 GUID 전원 보존. **(2) 소형 축소 깨짐(앨리어싱) 근본 해결**: 기존 NPOT `133×133` + `FilterMode.Point` + `enableMipMap: 0` + `alphaIsTransparency: 0`/압축 설정으로 인해 소형 UI(`18~38px`)에서 픽셀이 무너지던 문제를 8종 `.meta` 공통 `enableMipMap: 1`·`filterMode: 2(Trilinear)`·`alphaIsTransparency: 1`·`nPOTScale: 0`·`textureCompression: 0`(Default/Standalone/Android 무압축)으로 교정하고, [Project333AccountWalletBuilder.cs](Assets/Project333/Editor/Project333AccountWalletBuilder.cs)에서 골드 아이콘 재임포트 시 동일 설정 유지(`ServerTicketIcon*`는 기존 `Point` 유지). **(3) 회귀 테스트·격리 검증**: [AccountWalletViewTests.cs](Assets/Project333/Tests/EditMode/AccountWalletViewTests.cs) 단언 갱신 및 `ResourceIconTextures_UseCleanUncompressedTrilinearMipmaps` 6종 전수 검증 추가. `C:\After333Validation` 18파일 SHA-256 일치(불일치 0), PlayMode GPU 4종 캡처(`TestResults\ag3005_captures\{01_tutorial_resources_large_16x9,02_tutorial_gold_sub_16x9,03_deckbuilding_inline_mana_16x9,04_battle_hud_resources_16x9}.png`) 육안 검수 후 임시 캡처 스크립트 삭제, 최종 6개 스위트(`TestResults\ag3005_final_verify.xml`) **139/139 통과**(실패 0·스킵 0; `AccountWalletViewTests` 27/27·`CardLocalizedFacePilotTests` 15/15·`CombatLogCompactRowTests` 17/17·`EditableSceneLayoutTests` 17/17·`OwnedCardsDetailWindowTests` 29/29·`TutorialSceneControllerTests` 34/34), `git diff --check` 경고 0. **미검증**: Android/Windows 실기기 화면·앱 재빌드, 미커밋(참고: 정적 `CardArtwork` PNG 좌상단에 그려진 비용 아이콘은 별도 카드 일러스트 영역으로 미변경) |
| `AG-20261230-04` | Google Antigravity | 5장 상세 튜토리얼 개선 4건: (1) 3대륙 지도 이미지 교체(`TutorialContinents.png`), (2) 마나의 샘 특수효과 대사 수정 및 카드 강조, (3) 튜토리얼 동안 손패 자유 확대·축소 허용, (4) 물리·마법·고정 피해/방어력 도해 화면 정중앙 확대 배치 및 격리 검증·GPU 캡처(Codex `CDX-20261230-03` 서버/계정 범위 무간섭) | `Resources/Project333/UI/TutorialContinents.png(.meta)`, `Runtime/Application/Tutorial/TutorialSession.cs`, `Runtime/Presentation/Tutorial/{TutorialSceneController.VisualAids,TutorialSceneController.PracticeView,TutorialSceneController.BattlePractice,TutorialSceneController.CombatPractice,IntroTutorialSceneController.Battle}.cs`, `Runtime/Presentation/Draft/{DraftCardRarityAuraView,DraftOverlayPresenter}.cs`, `Runtime/Presentation/Battle/{BattleBootstrapper.TutorialPractice,BattleBootstrapper.IntroTutorial,BattlePlayerInputController}.cs`, `docs/tutorial_script_ko.md`, `Tests/EditMode/TutorialSceneControllerTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-30). **(1) 3대륙 지도 교체**: 사용자 첨부 판타지 세계지도를 무손실 `1536×1024` PNG로 [TutorialContinents.png](Assets/Project333/Resources/Project333/UI/TutorialContinents.png)에 교체(`TutorialContinents.png.meta` GUID `0ada5535ce2443d3bdc869501e1bc8d8` 보존, `FilterMode.Bilinear`)하고 `TutorialSceneController.VisualAids.cs`에서 `WorldFrame`+`AspectRatioFitter(FitInParent)` 내부의 `World` 자식으로 외곽선 라벨(`판타지`·`무림`·`과학 문명`)을 고정해 모든 화면비에서 세 섬 바로 아래 정렬. **(2) 마나의 샘 특수효과 대사 수정·강조**: `TutorialSession.cs` 및 [tutorial_script_ko.md](docs/tutorial_script_ko.md)의 `TutorialCue.SpecialEffects` 대사를 `"…마나의 샘 카드를 꾹 눌러보게."`로 수정하고, `DraftCardRarityAuraView.SetTutorialFocusStyle`·`DraftOverlayPresenter.SetTutorialFocusedOfferIndex`·`TutorialSceneController.PracticeView.cs`를 연동해 PlayMode 매 프레임 `Update`에서도 `마나의 샘`(index 1)은 밝기 `1.0`·확대 `1.04x`+녹색 테두리로 강조하고 비대상 카드(`고블린`·`파이어볼`)는 `alpha=0.36`·`scale=0.95x`로 부드럽게 어둡게 처리. **(3) 튜토리얼 손패 자유 확대·축소**: `BattleBootstrapper.TutorialPractice.cs`·`BattleBootstrapper.IntroTutorial.cs`에 `TutorialAllowsHandToggle()`을 신설해 Main 페이즈 전투 튜토리얼 전체에서 `HandPresenter` 확대·축소를 허용하고, `BattlePlayerInputController.cs`(`HandleHandCardClicked`/`HandleHandCardDragStarted`)에서 접힌 손패 판정을 카드별 `TutorialHandInputAllowed`보다 우선 처리하며, `TutorialSceneController.BattlePractice.cs`(`AllowsBattlePracticePointer`)·`IntroTutorialSceneController.Battle.cs`(`AllowsIntroPointer`)가 활성 손패의 어느 카드를 터치해도 입력 차단을 통과시키도록 개선(확대 후 비대상 카드 선택·사용 차단은 유지). **(4) 물리·마법·고정 피해/방어력 도해 중앙 확대**: `TutorialSceneController.CombatPractice.cs`에서 `DamageTypeComparison`을 좌상단 소형 패널에서 화면 정중앙 대형 패널(`(.15,.16)→(.85,.64)`, 상단 대화창·하단 손패 무겹침, 3행 검·방패 픽셀 아이콘+가독성 텍스트)로 재배치. **격리 검증**: `C:\After333Validation` 14파일 SHA-256 일치(불일치 0), 임시 GPU 캡처 4종(`TestResults\ag3004_captures\{01_three_continents_map_16x9,02_manapond_highlight_16x9,03_damage_types_center_16x9,04_damage_types_center_4x3}.png`) PlayMode 렌더링 육안 검수 후 임시 캡처 스크립트 삭제, 최종 7개 스위트(`TestResults\ag3004_final_verify.xml`) **138/138 통과**(실패 0·스킵 0; 신규 3개 회귀 테스트 포함 `TutorialSceneControllerTests` 34/34·`TutorialSessionTests` 26/26·`TutorialPlayModeRegressionTests` 1/1·`BattlePlayerInputControllerTests` 39/39·`IntroTutorialPresentationTests` 8/8·`IntroTutorialTests` 19/19·`DeckBuildingImprovementTests` 11/11), `git diff --check` 경고 0. **미검증**: Android/Windows 실기기 터치·앱 재빌드, 미커밋 |
| `AG-20261230-03` | Google Antigravity | 간소화 튜토리얼 3~7단계 구현 및 격리 검증(진입/덱빌딩/드래프트/멀리건, 3턴 전투 실습, 전용 픽셀 손가락·부분 암전·개방 방주 대화창 UI, 방주의 도움 333→20 연출·승리·완료 화면, 최초 실제 덱 빌딩 안내 B안) | `Resources/Project333/UI/Tutorial{.meta,/IntroFingerPointer.png(.meta)}`, `Runtime/Presentation/Tutorial/{IntroTutorialEntry,IntroDialoguePaginator,IntroTutorialSpotlightView,IntroTutorialPointerView,IntroTutorialSceneController,IntroTutorialSceneController.View,IntroTutorialSceneController.Flow,IntroTutorialSceneController.Battle,IntroTutorialSceneController.Completion}.cs`(+`.meta`), `TutorialSceneController.cs`, `GameStartSceneController.cs`, `Runtime/Presentation/Draft/{DraftOverlayPresenter,DraftOverlayPresenter.Chrome,FirstRealDeckBuildingGuide(.meta)}.cs`, `Runtime/Presentation/Battle/{BattleBootstrapper,BattleBootstrapper.TutorialPractice,BattleBootstrapper.IntroTutorial(.meta),BattlePlayerInputController,TileTextView}.cs`, `Tests/EditMode/IntroTutorialPresentationTests.cs`(+`.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-30). `CDX-20261230-02` 1~2단계 완료본을 기반으로 3~7단계 일괄 구현 및 기존 5장 상세 튜토리얼 완전 보존. **(3단계)** `IntroTutorialEntry`(`OpenIntroScene`/`RequestEntry`/`TryConsumeResult`/`Finished`)와 `TutorialSceneController` 분기, `IntroTutorialSceneController` 애디티브 씬 연결(`GameStart`→`DeckBuilding` 자유 2픽+`2/33→33/33` 카운트 연출→현행 전술 지도 `Draft` 전투 버튼 강조→`Battle` 멀리건 고블린 선택/취소/확인→스켈레톤아처 교체; 부수적으로 `DraftOverlayPresenter.Chrome.cs:317` `OptionsRoot` `CanvasGroup` `??` Unity fake-null 예외 수정). **(4단계)** `BattleBootstrapper.IntroTutorial.cs`·`BattlePlayerInputController.cs`에서 `IntroTutorialSession`·`Battle.Gateway` 직접 공유(이중 실행 차단), 08~10 UI 투어(10번 원문 유지), 11~12 마나 위버 터치/직접 드래그·취소, 13~14 상대 고블린 소환·턴 2 골드/마나, 15~16 전열 차단 공격권 유지·공격+반격 연출 완전 종료 후 `WaitForCounter`, 17~20 아처 소환·상대 실제 `RPG` 카드 공개+`RpgLauncherVfx`+효과음·3턴 파이어볼, 22 아처/파이어볼 임의 순서 마무리(`LastHit` 구문구 제거·남은 수단만 강조). **(5단계)** `IntroFingerPointer.png`(`FilterMode.Point`, `raycastTarget=false`)·`IntroTutorialPointerView`(유휴 1초 후 Tap/Point/Drag/Attack, 입력 시작 시 숨김·취소 시 복귀), `IntroTutorialSpotlightView`(2D 다중 사각 컷아웃 ~46% 부분 암전·초록 픽셀 테두리·VFX/팝업/카드 미리보기 하단 동적 레이어), `IntroDialoguePaginator`+소형 `개방 방주` Idle 대화창(1~2줄 페이지 분할·마지막 페이지 전 실습 차단·실습 중 `[다음]` 숨김·이전/장 선택/진행률 생략·우상단 상시 `[스킵]`·타깃 회피 자동 배치·취소 후 재선택 시 마지막 페이지 유지). **(6단계)** `TileTextView.SetTutorialHpDisplayOverride`+방주의 도움 금색 입자·`TryProceed(Assist)` 1회·`333→20` 0.8초 금색 보간(피해 팝업/피격/로그/추가 게이지 없음), 실제 승리 배너·효과음 후 23~24(`HasUnclaimedGift` 조건부) 및 완료 화면(`첫 승리!`·조건부 `신규 마스터 기프트` 3종 아이콘·`[시작 화면으로]`·`[더 자세히 배우기]`→5장 선택 창 자동 열림·닫기 시 입문 미재실행). **(7단계)** `FirstRealDeckBuildingGuide`·`FirstRealDeckBuildingGuideBridge`로 실전 `DeckBuilding_VSlice`에서만 3문장·2번 후보 리롤 버튼 강조(연습/상세 튜토리얼 차단, 실전 후보/리롤 미간섭). **격리 검증**: `C:\After333Validation` 35파일 SHA-256 일치(불일치 0), `TestResults\ag3003_final_verify.xml` 15개 스위트 **187/187 통과**(실패 0·스킵 0; Codex 기준 11개 스위트 126/126 + 신규 `IntroTutorialPresentationTests` 8/8[PlayMode 양 마무리 순서·직접 드래그·스킵/재진입·기프트 유무·두 완료 버튼·실전 덱 안내] + 인접 3개 스위트 53/53), 16:9·20:9·4:3 GPU 캡처 17종(`TestResults\ag3003_captures\`) 육안 검수 후 임시 캡처 스크립트 삭제, `git diff --check` 경고 0·`.meta` 14종 누락 0. **미검증**: Android/Windows 실기기 터치·음향·앱 재빌드, 8~9단계 계정 자동 진입/서버 영속화/배포(Codex 후속). 미커밋 |
| `CDX-20261230-02` | Codex | 간소화 튜토리얼 1~2단계 대본·로컬 진행·3턴 전투·인계 | Application/Tutorial/Intro*, Tests/EditMode/Intro*, docs/intro_tutorial*, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**. 독립 IntroTutorialSession·선택 2장/자동 31장·로컬 3턴·마무리 양 순서 구현. [대본](docs/intro_tutorial_script_ko.md) 01~24 대사 27줄 일치. C:\After333Validation\TestResults\cdxintro30a.xml 11개 스위트 126/126(신규 19건 중 18경로 완주, 기존 상세 PlayMode 진입 포함), 10파일 SHA·meta 5개·diff 확인. 입문 실제 UI·실기기·계정·배포 미검증/후속. 다음 [Gemini 3~7](docs/intro_tutorial_gemini_3_7.md) → Codex 8~9. 미커밋 |
| `AG-20261230-02` | Google Antigravity | 튜토리얼 전반 버그 수정: (1) 전투 튜토리얼 진입 시 `CombatLogTextView` null preview `NullReferenceException`으로 멀리건/전투 화면 미표시·씬 전환 교착 수정, (2) 튜토리얼 `Draft_VSlice` 구형 프로토타입 화면을 현행 전술 지도/아이콘/덱 구성 로비 UI로 교체, (3) 1~5장 전 구간 실제 PlayMode 주행·GPU 캡처 전수 감사로 추가 시각·동작 버그 일괄 수정 및 격리 검증 | `Runtime/Presentation/Battle/{CombatLogTextView,BattleBootstrapper.TutorialCombatPractice}.cs`, `Runtime/Presentation/Draft/{DraftSceneController,DraftSceneController.Lobby,DraftSceneController.TutorialPractice}.cs`, `Runtime/Presentation/Tutorial/{TutorialSceneController.PracticeView,TutorialSceneController.BattlePractice,TutorialSceneController.CombatPractice,TutorialSceneController.View,TutorialSceneController.Navigation,TutorialSceneController.VisualAids}.cs`, `Runtime/Presentation/{GameStartSceneController.TutorialPractice,Shop/ShopSceneController.TutorialPractice,OwnedCards/OwnedCardsSceneController.TutorialPractice}.cs`, `Tests/EditMode/TutorialSceneControllerTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-30). **(1) 전투 튜토리얼 멀리건 미표시·크래시·교착 수정**: `CombatLogTextView.cs`(:495·:514)가 `_battleBootstrapper.CombatLogEntries`의 null preview 원소에서 `.Sequence`에 접근해 `NullReferenceException`이 발생하고 `BattleBootstrapper.ConfigureTutorialChapterFour`의 `RefreshPresenter()` 실행이 중단돼 멀리건·보드 전체가 비고 `LoadPracticeScenes` 코루틴이 영구 교착되던 치명 버그 수정(`CombatLogTextView` null 안전 처리 + `BattleBootstrapper.TutorialCombatPractice.InitializeTutorialCombatLog` 구조화 DTO 전달 + `TutorialSceneController.PracticeView.LoadPracticeScenes` `try/finally` 정리). **(2) 구형 드래프트 로비 현행화**: `DraftSceneController.Lobby.cs`(`RefreshTutorialLobby`)·`DraftSceneController.TutorialPractice.cs`·`DraftSceneController.cs`(`Update`→`AnimateLobby`)가 튜토리얼 `Draft_VSlice`에서도 현행 전술 지도(`DraftMap`+촛불 셰이더)·`Style.Frame` 3패널·`이번 런` `Win 0`/`Loss 0` 픽셀 아이콘(`TutorialRunRecordRect`=`_recordRoot`)·`DeckComposition` 구성 그래프·교차 검 `전투`/벨벳 상자 `보너스 던전 (1/1)`·Lv.0 연습 덱 목록을 표시하도록 교체(실계정/요일던전 상태 완전 격리, 중복 뒤로 버튼·좌상단 헤더 숨김). **(3) 1~5장 전수 PlayMode 감사로 발견한 추가 UI 버그 수정**: 전투 대화창을 구형 보드 중앙(`x=.38..56`)에서 양쪽 전장 위·전투기록 우측 여백으로 이동하고 `DialogueText` 최소 폰트(`19→14`)·`StepCounter` 폭(`.32..1`) 조정으로 전장 가림과 대사 중도 잘림 해소(`PracticeResourceNote`·`DamageTypeComparison` 좌측 상단 여백으로 분리); 1장 `GoblinPayment`·`CardKindsExamples` 카드에 `OwnedCardFaceStatOverlay` 적용(`20/20`, `0/20`, `10` 표시); 전투 `스킵`/`튜토리얼 선택` 버튼을 `x=180/307`로 이동해 전투기록 겹침 제거 및 시작·상점·보유 카드 씬 좌상단 잔여 헤더/뒤로 버튼 숨김; `"튜토리얼 마치기"` 버튼 폭 `210px` 확장. **(4) 회귀 테스트·격리 검증**: `TutorialSceneControllerTests`에 현행 드래프트 로비·1장 카드 스탯·`TutorialPlayModeRegressionTests.ChapterThreeEntry_OpensMulliganWithoutCombatLogNullCrash`(실제 PlayMode 멀리건 진입) 추가. `C:\After333Validation` 15파일 SHA-256 일치(불일치 0), 전 5장 PlayMode GPU 16종 캡처 감사(`ag3002_verify.xml` **95/95 통과**, 로그 오류 0) 육안 검수 후 임시 스크립트 삭제, 최종 9개 스위트(`ag3002_final_verify.xml`) **105/105 통과**(실패 0·스킵 0), `git diff --check` 경고 0. **미검증**: Android/Windows 실기기 터치·앱 재빌드, 미커밋 |
| `AG-20261230-01` | Google Antigravity | 설정 창 4종(`게임 메뉴`·`설정[일반/전투기록]`·`계정 관리`·`확인창`) 디자인을 사용자 확정 2안 변형(조각 원목 틀[바로크 황금 모서리 장식 제거] + 고딕 양피지 헤더 + 양피지 속지 + 책갈피형 탭 + 항목별 픽셀 아이콘 + 평범한 황동 막대 슬라이더 + 보석/양피지/진홍 버튼)으로 개편 및 격리 검증·GPU 캡처 | `Resources/Project333/UI/Settings/*`(+`.meta`), `Runtime/Presentation/Settings/{GlobalSettingsMenuController,SettingsGrimoireTheme}.cs`(+`.meta`), `Tests/EditMode/{ClientBuildSettingsLabelTests,NoticeCoverageTests}.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-30). **(1) 픽셀 아트 UI 에셋 24종 제작**: `Resources/Project333/UI/Settings/`(`FilterMode.Point`·9-slice border·`.meta` 일괄 구비)에 바로크 황금 모서리 장식을 뺀 조각 마호가니/호두나무 원목 틀(`SettingsWoodFrame`), 붉은 리본을 대체한 고딕 양피지 헤더 명판+상단 문장(`SettingsHeaderPlaque`·`SettingsHeaderCrest`), 고딕 이중 잉크선 양피지 속지·구분선(`SettingsParchmentPage`·`SettingsParchmentDivider`), 책갈피형 활성/비활성 탭(`SettingsTabActive`·`SettingsTabInactive`), 에메랄드/양피지/진홍 9-slice 버튼·닫기 버튼, 평범한 브러시드 황동 세로 막대 슬라이더 손잡이·트랙·에메랄드 채움(`SettingsSliderHandle`·`Track`·`Fill`), 런 전적 가죽 트레이(`SettingsRecordInset`), 다크 잉크 픽셀 아이콘 9종(음향 3·시스템 3·전투기록 3)을 추가. **(2) 4종 모달 적용**: `SettingsGrimoireTheme.cs`(+`.meta`)를 신설해 `NoticeTheme` 공용 팝업은 무변경으로 보존하면서 `GlobalSettingsMenuController`의 `MainPanel`(게임 메뉴·계정 관리)·`AudioPanel`(일반/전투기록 탭 전환 및 형제 순서 병합·슬라이더·아이콘)·`ConfirmationPanel`(일반/장문 스크롤/런 포기 `Win`·`Loss` 전적 트레이) 전체에 일관 적용(기존 자식 경로·오브젝트명·터치 높이·로컬라이제이션·삭제 대기 보호 유지). **(3) 회귀 테스트·격리 검증**: `ClientBuildSettingsLabelTests`·`NoticeCoverageTests` 테마 단언 갱신 및 `AudioPanel_UsesGothicParchmentHeader_PlainBrassBarSliders_AndRowIcons` 추가. `C:\After333Validation` 54파일 SHA-256 일치(불일치 0), Unity EditMode 9개 스위트(`ag3001_settings_verify.xml`) **89/89 통과**(실패 0·스킵 0), 실제 Unity GPU 7종 캡처(`ag3001_settings_capture.xml` **1/1 통과**, `TestResults/ag3001_captures/01~07.png`: 게임 메뉴·계정 관리·설정 일반[한/영/4:3]·설정 전투기록·런 포기 확인창) 육안 검수 완료 후 임시 캡처 스크립트 삭제, `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 화면·앱 재빌드, 미커밋 |
| `CDX-20261230-01` | Codex | 사용자 대본 5장 선택형 튜토리얼 구현·격리 검증 | Tutorial, Draft, Battle, Tests, docs/tutorial*, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**. 선택형 5장 77문장(대본 순서·문구 일치)·실습 28개. 세 대륙·비용·피해 도해, 마나의 샘 길게 누르기와 전투 버튼 연결. 기존 문구 기대값 및 연출 후 캔버스 검사 순서 수정 후 격리 Unity EditMode 104/104 통과(`cdxlesson30c.xml`), diff·meta 확인. 미검증은 PlayMode·실기기. 첫 로그인 전용 간소화 과정은 [후속 설계](docs/tutorial_implementation.md)만 기록, 자동 진입 없음. |
| `CDX-20261229-06` | Codex | 신규 진입과 튜토리얼 동선 검토·첫 전투 대화 시안 | PROGRESS, 대화 시안만 | main / C:\Project_333 | **검토 완료·예약 해제**. 기존 79단계 중 첫 소환 36번째. 대화에서 전투 후반 30 HP 마무리·선택형 덱 연습 제안, 시안 화면 폭 320/486/736 및 공격·마법 양 순서 확인. 사용자 선택 전, 게임 소스·기존 결정 변경 없음. Unity 미실행. |
| `CDX-20261229-05` | Codex | 설정 버튼 중복 초기화 오류 재현·수정 | GlobalSettingsMenuController, ClientBuildSettingsLabelTests, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**. 구 AccountButton 정리와 새 AccountManagementButton 이름 분리. 격리 TestResults/cdxpopupgearBefore.xml 29/30에서 1523행 예외 재현 → cdxpopupgearAfter.xml 30/30 통과(Play 모드 재초기화 후 2프레임 대기·톱니바퀴·세부 설정·재열기 포함). diff --check·메타 확인. 실기기 미검증, 미커밋. |
| `CDX-20261229-04` | Codex | 설정·팝업 선택안 적용 및 격리 검증 | Runtime/Presentation, ui_ko/en, Tests, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**. 1~9·12~22(22 A/B만). 메뉴·계정 분리, 일반/전투기록 탭·볼륨·프레임, 뒤로/입력·삭제 대기 보호, 구매 수량 보존, 확인창과 런 전적·전투 항복, 프로필·닉네임·선물함·동의 UI. 공지는 접기 없이 수신 전문 표시(기존 서버 상한 200자). 최초 Canvas 누락·팝업 뒤 입력·닉네임 거절 안내 초기화 및 변경된 메뉴 테스트 수정. C:\After333Validation\TestResults\cdxpopup03.xml 127/127(모의 Play 모드 캡처·터치 포함), cdxpopup04.xml 12/12(일부 중복, 삭제 대기·상점 주문 보존 추가). diff --check·20파일 사본/메타 확인. 미검증: 실기기·실계정·운영. 커밋/배포 없음. |
| `CDX-20261229-03` | Codex | 설정 및 각종 팝업 UI·입력 동작 검토 및 개선안 | PROGRESS, 격리 사본 임시 검증 | main / C:\Project_333 | **검토 완료·예약 해제**. 게임 소스 변경 없음. 격리 사본 `TestResults/cdxsetting29.xml` 88/88 및 `cdxsetting29b.xml` 1/1, 모의 계정 4:3·16:9·20:9 캡처 및 터치 대상 확인. 튜토리얼 선택창 뒤로 가기 시 설정 중첩 재현, 프로필·선물함 뒤 재화 입력 및 삭제 대기 상태 등 개선안 제시. 임시 코드 결과 폴더로 이동. 실기기·실거래·실계정 삭제 미검증 |
| `AG-20261229-14` | Google Antigravity | 아수라장(`Mayhem`) 온라인·로컬 순차 공격 연출 수정: 서버 플레이어 명령 경로(`BattleSession.cs`) `AppendForcedAttackStepEvents` 누락 보완(쉴더 `TargetCoords` 포함), 클라이언트 `PlayOnlineBattleEventAnimationGroups` 실제 공격 코루틴 직렬 대기 + `IsMayhemOnlinePresentationPending` `StateView` 보호, 같은 진영(아군) 공격 이동/방향·반격 타깃 오인 방지 및 부활 후 공격 가능 보정, 회귀 테스트·빌드·격리 검증 | `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`, `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`, `Assets/Project333/Runtime/Presentation/Online/OnlineBattleConnectionTester.cs`, `Assets/Project333/Tests/EditMode/MayhemTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). **(1) 근본 원인 수정(`BattleSession.cs`)**: AI 명령(`L1920`)과 달리 플레이어 온라인 명령(`ServerOnlineBattleCommandType.CastScriptedSpell`, `L645`)에 `AppendForcedAttackStepEvents` 분기가 누락돼 있어 모든 피해·사망이 `SpellCast(Mayhem)` 한 묶음으로 전송되어 동시 `BeAttacked`/`Death`만 재생되던 버그 수정. `AppendForcedAttackStepEvents`에서 쉴더 가로채기(`TravelTargetCoord != DeclaredTargetCoord`) 시 `AttackStarted.TargetCoords`에 실제 이동 타깃 좌표를 함께 실어 전송. **(2) 클라이언트 엄격한 1마리씩 순차 재생(`BattleBootstrapper.cs`, `OnlineBattleConnectionTester.cs`)**: `PlayOnlineBattleEventAnimationGroups`에서 `AttackStarted` 그룹을 예측 시간 슬립이 아닌 실제 `PlayAttackAnimationSequence` 코루틴 완료까지 `yield return`으로 직렬 대기하도록 수정하고, `IsMayhemOnlinePresentationPending`·`TrackOnlineMayhemSequence`를 추가해 `IsBusy` 및 `OnlineBattleConnectionTester.ProcessPresentationQueue`가 마지막 공격자 완료 전까지 `StateView` 조기 덮어쓰기와 입력을 막도록 보강. **(3) 아군 공격·부활 보강**: `FindOnlineTravelTargetCoord`가 `AttackStarted.TargetCoords`를 우선 사용하고 같은 진영 반격 피해(`Counterattack`/공격자 동일 타일)를 이동 대상으로 오인하지 않도록 수정; `PlayAttackAnimationSequence`에서 같은 진영 공격 시 대상 방향에 맞춰 접촉 위치와 바라보는 방향(`SetVisualFacingRightOverride`)을 보정·복원하고, 앞선 단계에서 부활한 유닛이 `IsDeathPresentation` 상태로 `Attack`이 건너뛰어지지 않도록 복원. **(4) 회귀 테스트**: `MayhemTests`에 온라인 그룹 분할·아군 반격/쉴더 타깃 검증(`Mayhem_OnlineEvents_SplitIntoSequentialPerAttackerGroups_AndPreserveShielderAndFriendlyFireTargets`)과 실제 `EnterPlayMode` 순차 이동/무동시/완료 대기 검증(`Mayhem_OnlineAnimationGroups_PlayAttackersStrictlySequentially_AndHoldPendingUntilComplete`) 추가. **격리 검증**: `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS; `C:\After333Validation` 3파일 SHA-256 일치(불일치 0), Unity EditMode(+`EnterPlayMode`) 5개 스위트(`MayhemTests`·`BattlePlayerInputControllerTests`·`RedDragonPresentationTests`·`PrimordialQiTests`·`WeaponBreakVfxTests`, `ag2914_mayhem_seq_verify.xml`) **62/62 통과**(실패 0·스킵 0), `git diff --check` 경고 0. **미검증**: 로컬/운영 서버 재시작 후 실제 온라인 대전 체감·Android/Windows 실기기, 미커밋·미배포 |
| `AG-20261229-13` | Google Antigravity | 덱 빌딩 씬(`DeckBuilding_VSlice`) 배경(`DeckLibrary.png`) 하단 3구 촛불 2세트가 카드 레벨 별(`UpgradeStars`)과 겹치는 문제 해결: 배경에서 하단 2세트 제거 후 원본 촛불을 투명 스프라이트(`DeckBottomCandles.png`)로 분리, `DeckCandlelight.shader` 불꽃 일렁임 유지, 1개는 화면 왼쪽 하단·1개는 `DraftOption_2` 아래 & `DeckPanel` 왼쪽 밀착으로 4:3·16:9·20:9 반응형 배치 및 회귀·GPU 캡처 검증 | `Resources/Project333/UI/{DeckLibrary.png,DeckBottomCandles.png,DeckBottomCandles.png.meta,DeckCandlelight.shader}`, `Runtime/Presentation/Draft/{DraftOverlayPresenter.cs,DraftOverlayPresenter.Chrome.cs}`, `Tests/EditMode/DeckBuildingImprovementTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). **(1) 배경 정리 및 촛불 스프라이트 분리**: [DeckLibrary.png](Assets/Project333/Resources/Project333/UI/DeckLibrary.png)(`1672×941`, 기존 `.meta` GUID `2738c6edec3e41228f64a1745a075f86` 보존)에서 카드 별과 겹치던 하단 3구 촛불 2세트를 주변 금색 문양·반짝임 손상 없이 제거하고, 원본 3구 촛불 픽셀 아트를 투명 배경 RGBA 스프라이트 [DeckBottomCandles.png](Assets/Project333/Resources/Project333/UI/DeckBottomCandles.png)(+`.meta`, `176×163`, `FilterMode.Point`·512px 무압축)로 분리. **(2) 촛불 일렁임 셰이더 유지**: [DeckCandlelight.shader](Assets/Project333/Resources/Project333/UI/DeckCandlelight.shader)에서 기존 배경의 하단 촛불 분기를 제거하고(상단 좌우 촛불 및 `DRAFT_TACTICAL_MAP` 보존) 분리 스프라이트용 `DECK_BOTTOM_CANDLE` 키워드·`_PhaseOffset`을 추가해 양쪽 촛불 세트가 독립 위상으로 자연스럽게 일렁이도록 유지. **(3) 반응형 동적 배치**: `DraftOverlayPresenter.Chrome.cs`·`DraftOverlayPresenter.cs`에서 `BottomCandlesLeft`·`BottomCandlesRight`(`DontSave`, `raycastTarget=false`, `Library` 바로 위·카드/`DeckPanel` 뒤)를 생성하고 `RefreshResponsiveOptionLayout`마다 1개는 화면 왼쪽 하단에, 1개는 좌우 대칭(`localScale.x=-1`, 가장 높은 촛불이 벽면에 붙고 별과 멀어지도록)으로 `DraftOption_2` 바로 아래이자 `DeckPanel` 왼쪽 경계에 딱 붙도록(20:9 등 카드 하단 여유가 좁은 비율에서도 자동 높이 보정) 배치하며 `OnDestroy`에서 머티리얼 정리. **(4) 회귀 테스트**: `DeckBuildingImprovementTests.BottomCandles_SitBottomLeftAndFlushLeftOfDeckPanelBelowOption2_WithoutOverlappingStars` 추가(1920×1080·1440×1080·2340×1080 3종에서 3성 별 무겹침·`DeckPanel` 좌측 밀착·셰이더/형제 순서 검증). **격리 검증**: `C:\After333Validation` 7파일 SHA-256 일치(불일치 0), EditMode 6개 스위트+캡처(`ag2913_deck_candles_verify.xml`) **82/82 통과**(실패 0·스킵 0), 3성 카드 포함 3종 해상도 GPU 캡처(`ag2913_deck_capture.xml` **1/1 통과**, `TestResults/ag2913_captures/{01_deck_16x9,02_deck_4x3,03_deck_20x9}.png`) 육안 검수 완료 후 임시 캡처 스크립트 삭제, `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 화면·앱 재빌드, 미커밋 |
| `AG-20261229-12` | Google Antigravity | 모든 씬(`GlobalSettingsMenuController`)의 설정 톱니바퀴 버튼을 사용자 교체 금색 `Settings.png` + `StartMenuStyle.Frame`(남청 둥근 배경 + 금색 테두리) + `PressTint`로 통일, `Settings.png.meta` 64px 크런치 축소 해제(512px 무압축) 및 전 씬 회귀 테스트·GPU 캡처 검증 | `Resources/Project333/UI/Settings.png.meta`, `Runtime/Presentation/Settings/GlobalSettingsMenuController.cs`, `Tests/EditMode/GameStartUxImprovementTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). `GlobalSettingsMenuController.cs`에서 `GameStart_VSlice`/`DeckBuilding_VSlice`/`Draft_VSlice` 한정 및 `!IsTutorialPracticeMode` 제한과 `StartIcon_Gear` 덮어쓰기를 제거하고, 전 지원 씬 7종(튜토리얼 연습 포함)의 `GearButton`이 런타임(`EnsureGearButton`/`OnEnable`→`StyleStartGear`)에 사용자 교체 `Resources/Project333/UI/Settings.png` + `StartMenuStyle.Frame`(남청 둥근 배경·금색 `StartRim` 테두리) + `StartMenuStyle.PressTint` + `14px` 인셋(`SetAsLastSibling`·`preserveAspect=true`·`raycastTarget=false`·중복 호출 멱등)을 공통 적용하도록 통일. `Settings.png.meta`의 `DefaultTexturePlatform`이 `maxTextureSize: 64`·크런치 압축(`1`)으로 돼 있어 `691×692` 금색 톱니바퀴가 64px로 열화되던 설정을 기존 GUID(`f64fe2e0ac264cbbb3d85936b98228db`) 보존 상태로 `512` 무압축(`CommonBackButton_Normal.png.meta` 동일 기준)으로 보정. `GameStartUxImprovementTests.SettingsGearButton_UsesCustomSettingsSpriteAndStartFrameAcrossAllSupportedScenes` 회귀 테스트 추가(7개 씬 전수·튜토리얼 모드·2회 멱등성·`Settings` 텍스처 해상도≥256px·`StartRim` 단일 생성·형제 순서 검증). **격리 검증**: `C:\After333Validation` 4파일 SHA-256 일치(불일치 0), EditMode 7개 스위트(`GameStartUxImprovementTests`·`CommonBackButtonTests`·`EffectsVolumeTests`·`AccountLoginGateLayoutTests`·`CardPackOpeningSceneTests`·`ShopEditableLayoutTests`·`BattlePlayerInputControllerTests`, `ag2912_gear_verify.xml`) **103/103 통과**(실패 0·스킵 0), 4개 씬 GPU 캡처(`ag2912_gear_capture.xml` **1/1 통과**, `TestResults/ag2912_captures/{01_gamestart,02_shop,03_packopening,04_battle}_top_right.png`) 육안 검수 완료 후 임시 캡처 스크립트 삭제, `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 화면·앱 재빌드, 미커밋 |
| `AG-20261229-11` | Google Antigravity | 카드팩 개봉 씬(`CardPackOpening_VSlice`) 배경을 사용자 최종 확정 **A-1안(마법 공방·창문 제거 어두운 고딕 원목 아치 벽면)**으로 교체(`Workshop.png`), 5개 광원 좌표 확인·동기화 및 격리 테스트·GPU 캡처 검증 | `Resources/Project333/UI/PackWorkshop/Workshop.png`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). 사용자 최종 확정 A-1안(마법 공방·창문 제거 어두운 고딕 원목 아치 벽면·양초 2·벽 등불 1·보라/청록 포션 2·원형 매트)을 무손실 PNG(`1344×756`, 기존 `Workshop.png.meta` GUID 보존)로 [Workshop.png](Assets/Project333/Resources/Project333/UI/PackWorkshop/Workshop.png)에 적용. 5개 광원 실측 좌표가 기존 `WorkshopLights`와 소수점 4자리 수준(`±0.0001`)으로 일치해 추가 코드 변경 없이 정확히 동기화됨(`AspectRatioFitter`·0-GC 일렁임·`raycastTarget=false` 유지). **격리 검증**: `C:\After333Validation` 4파일 SHA-256 일치(불일치 0), EditMode 3개 스위트+임시 GPU 캡처(`ag2911_optionA1_verify.xml`) **31/31 통과**(실패 0·스킵 0), 실제 GPU 3종 캡처 `TestResults/ag2911_captures/{01_optionA1_staged_16x9,02_optionA1_staged_4x3,03_optionA1_staged_20x9}.png` 육안 검수 완료(어두운 고딕 원목 아치 배경 위 파란 카드팩·마법진 대비 대폭 향상 확인) 후 임시 캡처 스크립트 삭제, `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 화면·앱 재빌드, 미커밋 |
| `AG-20261229-10` | Google Antigravity | 카드팩 개봉 씬(`CardPackOpening_VSlice`) 배경을 사용자 요청에 따라 C안에서 **A안(마법 공방·촛불 작업대·고딕 별빛 창문)** 고퀄리티 픽셀 아트로 교체(`Workshop.png`), A안 실측 촛불·벽 등불 일렁임 좌표 동기화 및 격리 테스트·GPU 캡처 검증 | `Resources/Project333/UI/PackWorkshop/Workshop.png`, `Runtime/Presentation/PackOpening/CardPackTearAltarView.Workshop.cs`, `Tests/EditMode/CardPackOpeningSceneTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). 사용자 요청에 따라 [Workshop.png](Assets/Project333/Resources/Project333/UI/PackWorkshop/Workshop.png)를 A안(마법 공방·고딕 별빛 아치 창문·원형 황동 매트·양초·포션·벽 등불, 무손실 PNG `1344×756`, 기존 `Workshop.png.meta` GUID 보존)으로 교체하고 `AspectRatioFitter(EnvelopeParent, 16/9)` 유지. `CardPackTearAltarView.Workshop.cs`에서 `WorkshopLights` 5종을 A안 실측 좌표(좌/우 책 위 촛불 2개 + 우측 벽걸이 황동 등불 1개 온광 일렁임 + 좌측 보라/우측 청록 포션 병 미세 마력 발광 2개, 0-GC·`raycastTarget=false`)로 정밀 동기화하고 `CardPackOpeningSceneTests`의 `WorkshopBackdrop_PreservesAspectRatio_AnimatesFiveLights_AndBlocksNoRaycasts`로 갱신. **격리 검증**: `C:\After333Validation` 4파일 SHA-256 일치(불일치 0), EditMode 3개 스위트+임시 GPU 캡처(`ag2910_optionA_verify.xml`) **31/31 통과**(실패 0·스킵 0), 실제 GPU 3종 캡처 `TestResults/ag2910_captures/{01_optionA_staged_16x9,02_optionA_staged_4x3,03_optionA_staged_20x9}.png` 육안 검수 완료(고딕 창문·원형 매트·카드팩 중앙 정렬 및 5개 광원 위치 일치 확인) 후 임시 캡처 스크립트 삭제, `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 화면·앱 재빌드, 미커밋 |
| `AG-20261229-09` | Google Antigravity | 카드팩 개봉 씬(`CardPackOpening_VSlice`) 배경을 사용자 확정 C안(보물고·벨벳 카드 개봉 테이블) 고퀄리티 픽셀 아트로 교체(`Workshop.png`), 4:3·16:9·20:9 비율 보존(`AspectRatioFitter`), 5개 촛불·황동 등불 위치 정밀 동기화 일렁임 연출 적용 및 격리 테스트·GPU 캡처 검증 | `Resources/Project333/UI/PackWorkshop/Workshop.png`, `Runtime/Presentation/PackOpening/{CardPackOpeningSceneController.cs,CardPackTearAltarView.Workshop.cs}`, `Tests/EditMode/CardPackOpeningSceneTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). 사용자 확정 C안(황실 보물고·버건디 벨벳 카드 개봉 테이블·황동 등불·보물상자)을 무손실 PNG(`1344×756`, 기존 `Workshop.png.meta` GUID 보존)로 [Workshop.png](Assets/Project333/Resources/Project333/UI/PackWorkshop/Workshop.png)에 교체. `CardPackOpeningSceneController.cs`에서 `BackdropContainer`(`RectMask2D`, 다크 월넛 폴백) + `Backdrop` `AspectRatioFitter(EnvelopeParent, 16/9)`를 적용해 4:3·16:9·20:9 전 비율에서 배경 찌그러짐 없이 풀블리드 표시. `CardPackTearAltarView.Workshop.cs`에서 기존 640×360 고정 촛불 6개를 C안 실측 좌표 기반 5개 광원(좌측 벽 촛대·좌측 탁상 황동 등불·우측 안쪽/바깥 벽 촛대·우측 탁상 황동 등불)의 독립 위상·0-GC 원형 온광 헤일로+불꽃 코어 일렁임으로 교체하고 부유 금빛 먼지(`Mote` 20개) 유지(`raycastTarget=false`). **격리 검증**: `C:\After333Validation` 4파일 SHA-256 일치(불일치 0), EditMode 3개 스위트+임시 GPU 캡처(`ag2909_pack_bg_verify.xml`) **31/31 통과**(실패 0·스킵 0; 신규 `TreasuryBackdrop_PreservesAspectRatio_AnimatesFiveLamps_AndBlocksNoRaycasts` 포함), 실제 GPU 4종 캡처 `TestResults/ag2909_captures/{01_treasury_staged_16x9,02_treasury_staged_4x3,03_treasury_staged_20x9,04_treasury_reveal_16x9}.png` 육안 검수 완료 후 임시 캡처 스크립트 삭제, `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 화면·앱 재빌드, 미커밋 |
| `CDX-20261229-02` | Codex | 보유 카드 1~7단계 커밋 및 push | OwnedCards, 공통 UI, 테스트, PROGRESS | main / C:\Project_333 | 커밋 범위 확인·예약 해제. 7단계 격리 364/364 기준, 신규 meta 후행 공백 정리. 전투·상점·신규 카드 관련 별도 작업 보존. |
| `AG-20261229-08` | Google Antigravity | 상점(`Shop_VSlice`) 동전 효과음(`GoldSound`) 재생 시점을 메인 상품 구매 버튼에서 수량 선택창 `구매(Confirm)` 확정 시점(티켓·카드팩·별의 조각 3종 공통)으로 이동 + 카드팩 수량 조절 제한 원인(`_maxPackCount` / `/me?shop=1` `ShopStatus`) 점검·`ShopStatusDto.PackLimit`/`ApplyShopStatus` 보강 및 격리 회귀 검증 | `Assets/Shop_VSlice.unity`, `Runtime/Presentation/GoldSound.cs`, `Runtime/Application/Accounts/GuestAuthClient.cs`, `Runtime/Presentation/Shop/{ShopSceneController,ShopSceneController.Order,ShopSceneController.TutorialPractice}.cs`, `Tests/EditMode/{ShopCardPackIntegrationTests,ShopStep6AnimationTests}.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). **(1) 동전 효과음(`GoldSound`) 재생 시점 수정**: `Assets/Shop_VSlice.unity`의 `PurchaseTicketButton`·`PurchaseCardPackButton`에 직렬화돼 있던 `GoldSound` 컴포넌트를 제거하고, `ShopSceneController.BindButtons()`에서 티켓·카드팩·별의 조각 메인 구매 버튼의 잔여 `GoldSound`를 방어 제거하고 일반 `ButtonTouchSound`를 보장(`EnsureShopProducts()` 무변경으로 `ShopEditableLayoutTests` 보존). `GoldSound.cs`에 `After333SoundEffects.PlayOneShot(..., 0.3f)` 재사용 `GoldSound.Play()`와 `Played` 이벤트를 추가하고, `ShopSceneController.Order.cs`에서 수량 조절(`-`/`+`/`최대`)·`취소`에는 `ButtonTouchSound`를 부여하며 `ConfirmOrder()`에서 `TryPurchase(quote, _quantity)`가 통과한 경우에만 티켓·카드팩·별의 조각 3종 공통으로 `GoldSound.Play()`를 1회 재생(취소·수량 조절·오래된 견적 거절 시 미재생; 튜토리얼 직접 카드팩 구매 `HandleTutorialCardPackPurchase`는 성공 시 `GoldSound.Play()` 유지). **(2) 카드팩 수량 조절 원인 확인 및 클라이언트 보강**: 카드팩만 수량 조절이 막히는 유일한 분기는 구서버(`fce7fc4f` 이전, `PackCount` 미지원·무시) 보호를 위한 `ShopSceneController` `_maxPackCount=1` 상한이며(`GET /me?shop=1` `ShopStatus.MaxPackPurchaseCount` 미수신 시 `1` 유지), 서버 최신 소스(`fce7fc4f`)는 이미 `MaxPackPurchaseCount=100`과 `PackCount` 1..100을 지원하나 운영/미재시작 서버에는 미반영 상태. 추가로 클라이언트에서 `ShopStatusDto.PackLimit`·`MeResponse.ResolvedShopStatus`·`ShopSceneController.ApplyShopStatus()`가 광고 일일 한도(`DailyLimit`/`SecondsUntilReset`)가 0/누락이어도 `MaxPackPurchaseCount`를 독립 적용하도록 보강(구서버 `ShopStatus` 미응답 시 1팩 안전 제한은 유지). **격리 검증**: `C:\After333Validation` 8파일 SHA-256 일치(불일치 0), 1차 컴파일 `GoldSound.Played` 접근 제한자(`internal`→`public`) 수정 후 6개 EditMode 스위트(`ShopCardPackIntegrationTests`·`ShopCardPackRevealViewTests`·`ShopEditableLayoutTests`·`ShopStep6AnimationTests`·`EffectsVolumeTests`·`TutorialRuntimeIsolationTests`) `TestResults/ag2908_shop_verify.xml` **74/74 통과**(실패 0·스킵 0; 신규 메인 버튼 무음·수량/취소 무음·3종 Confirm 1회 재생·실제 HTTP `/me?shop=1` 카드팩 수량 조절 해제 테스트 포함), `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 오디오 재생·실서버(`fce7fc4f` 반영 이후) 카드팩 복수 구매 거래·운영 배포/재시작, 미커밋 |
| `CDX-20261229-01` | Codex | 보유 카드 7단계 요청 종료 UI 3건·스와이프·영어 검색 수정, 카드 수치 포함 통합 검증 | OwnedCards, Tests/EditMode, PROGRESS, 격리 검증 사본 | main / C:\Project_333 | **소스 완료·예약 해제**. 조회·강화·구매 종료 후 게임 시작/상세 화살표/빈 검색 상태 재동기화, 최초 터치 기준 스와이프, 영문 강화 효과 검색 통합. 좁은 화면 강화·구매 완료 버튼 폭 보정, 한영 전 페이지 Lv.0~3 전투 수치 및 회귀 테스트 추가. **격리 검증** `C:\After333Validation\TestResults` 수정 전 5건 재현(`cdx2901before.xml`), 1차 358/360(강화 비용 폭 수정, 해상도 복원 후 튜토리얼 44px 측정 오차 재검 통과, 튜토리얼 변경 없음), 최종 `cdx2901final.xml` **364/364**(모의 Play Mode `CdxCollectionIntegration29.cs` 포함, 임시 코드·meta는 결과 폴더로 이동). `cdx2901-*.png` 4:3·16:9·20:9, 관련 54파일 SHA 일치, diff/meta 확인. **미검증** 실기기·실서버 거래·빌드/배포. 미커밋 |
| `AG-20261229-07` | Google Antigravity | 보유 카드 씬(`OwnedCards_VSlice`) 카드 그리드 슬롯과 마법/무기 카드 상세창 `DetailArtworkImage`에 공격력·체력·효과 수치·무기 내구도 텍스트를 기존 배틀/드래프트/미리보기와 동일한 카드 페이스 위치(`HandCardStatOverlayLayout` + `CardStatDisplay`)·강화 레벨 반영으로 표시(`OwnedCardFaceStatOverlay`) 및 격리 테스트·GPU 캡처 검증 | `Runtime/Presentation/OwnedCards/{OwnedCardFaceStatOverlay.cs,OwnedCardFaceStatOverlay.cs.meta,OwnedCardsSceneController.cs,OwnedCardsSceneController.DetailWindow.cs}`, `Tests/EditMode/OwnedCardsStages2To6Tests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). 신규 `OwnedCardFaceStatOverlay.cs`(+`.meta`)를 추가해 `CardStatDisplay.TryCreate`와 `HandCardStatOverlayLayout.DefaultAttackPosition`/`DefaultHpPosition`·비율 연동 폰트 크기(`CalculateScaledFontSize(36, h, 528)`)·검정 외곽선으로 카드 이미지 위에 공격력·체력(유닛/건물), 효과 수치(피해·회복·버프·소환 레벨 마법/트랩), 공격력·내구도(무기)를 현재 보유 강화 레벨 기준으로 표시(비수치 마법·유닛 상세 Idle 전환 시 자동 숨김, 미보유 어두운 톤 자동 동기화, 레거시 `AttackValueText`/`HpValueText` 미충돌, 0-GC 리사이즈 동기화). `OwnedCardsSceneController.cs`(카드 그리드 `SetCard`/`SetEmpty`) 및 `OwnedCardsSceneController.DetailWindow.cs`(상세창 `RenderDetailVisual`) 연동. **격리 검증**: `C:\After333Validation` 5파일 SHA-256 일치(불일치 0), EditMode 10개 스위트 `TestResults/ag2907_final_verify.xml` **148/148 통과**(실패 0·스킵 0; 신규 `CardFaceStatOverlay_*` 전 유형 검증 포함), 실제 GPU 4종 캡처 `TestResults/ag2907_captures/{01_grid_stats_16x9,02_grid_scifi_weapon_16x9,03_detail_firebolt_stat_16x9,04_detail_lightsaber_stat_16x9}.png` 육안 검수 완료 및 임시 스크립트 삭제, `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기, 미커밋 |
| `AG-20261229-06` | Google Antigravity | 보유 카드 상세창 좌측 열(`CopyProgressBar`~`TriangleStage` 사이 `DetailOwnershipText`·`AffiliationText`·`LevelStars`·`CopyPurchaseVfxRoot` 연동)의 간격을 줄이고 전체를 아래쪽으로 자연스럽게 재배치 + `TriangleStage` 하향 조정 + 마법 카드 `DetailArtworkImage` 크기 30% 확대 및 격리 테스트·GPU 캡처 검증 | `Runtime/Presentation/OwnedCards/OwnedCardsSceneController.DetailWindow.cs`, `Tests/EditMode/OwnedCardsDetailWindowTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). `OwnedCardsSceneController.DetailWindow.cs`에서 좌측 열 하단 요소 간격을 줄이고 아래로 재배치(`CopyProgressBar .088..122→.048..082`, `DetailOwnershipText .138..196→.088..130`, `AffiliationText .208..268→.132..176`, `LevelStars .276..340→.180..230`, `LevelText` 숨김 앵커 `.230..244`; `CopyPurchaseVfxRoot`의 비행 토큰·`+N` 팝업은 `_detailOwnershipText` 실시간 좌표를, `CopyNewlyReadyGlow`는 `CopyProgressBar` 자식을 자동 추종), `TriangleStage`를 `.355..810→.252..768`로 하향 조정하고 마법 카드 `DetailArtworkImage`를 `.11..89 × 0..82`→`.05..95 × .010..950`으로 변경해 실제 렌더링 마법 카드 크기를 정확히 30% 확대(`239×319→311×415px`, 패널 높이 비율 `.3731→.4850`; 유닛/건물 `IdleVisual`은 `LayoutDetailIdleVisual`이 새 무대 크기에 자동 맞춤). **격리 검증**: `C:\After333Validation` 2파일 SHA-256 일치(불일치 0), EditMode 10개 스위트 `TestResults/ag2906_final_verify.xml` **147/147 통과**(실패 0·스킵 0; 30% 확대 및 좌측 열 세로 순서·하향 단언 갱신), 실제 GPU 4종 캡처 `TestResults/ag2906_captures/{01_detail_firebolt_lv3,02_detail_firewall_lv2,03_detail_red_dragon,04_detail_nuclear_power_plant}.png` 육안 검수 완료 및 임시 스크립트 삭제, `git diff --check` 경고 0. **미검증**: Android/Windows 실기기, 미커밋 |
| `AG-20261229-05` | Google Antigravity | 보유 카드 씬(`OwnedCards_VSlice`) 카드 그리드 슬롯 상단(카드 이미지 위) 여백 축소(`300×494→300×476`, `Artwork` 영역을 3:4 카드 비율에 맞춰 상단 레터박스 제거 및 좌·우와 균일한 상단 여백 ~3px 적용) 및 격리 테스트·GPU 캡처 검증 | `Runtime/Presentation/OwnedCards/OwnedCardsSceneController.Layout.cs`, `Tests/EditMode/OwnedCardsStages2To6Tests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). 기존 슬롯(`300×494`, `Artwork .165..1` + `4px` 인셋)은 3:4(`0.75`) 카드 이미지보다 세로가 길어 상단에 ~10px 여백(인셋 4px + 세로 레터박스 ~6px)이 생기던 문제를 `OwnedCardsSceneController.Layout.cs`에서 셀 높이를 `300×476`, `Artwork`를 `(0, .172, 1, 1)`·`offsetMin=(4,0)`·`offsetMax=(-4,-3)`로 조정해 좌·우 여백과 균일한 약 `3px` 상단 여백으로 개선(카드 가로폭·`CountLevelText`·`CopyBar`·우측 화살표 유지). **격리 검증**: `C:\After333Validation` 2파일 SHA-256 일치(불일치 0), EditMode 10개 스위트 `TestResults/ag2905_final_verify.xml` **147/147 통과**(실패 0·스킵 0; 3:4 카드 상단 레터박스·여백 단언 추가), 실제 GPU 2종 캡처 `TestResults/ag2905_captures/{01_tight_top_16x9,02_tight_top_4x3}.png` 육안 검수 완료 및 임시 스크립트 삭제, `git diff --check` 경고 0. **미검증**: Android/Windows 실기기, 미커밋 |
| `AG-20261229-04` | Google Antigravity | 보유 카드 씬(`OwnedCards_VSlice`) 카드 그리드 녹색 상승 화살표(`UpgradeReadyArrow`)의 상승 애니메이션 최대 높이를 기존 대비 25% 축소(`BobAmplitude 2.0→GridBobAmplitude 1.5px`, 런 덱 화살표 `2.0px` 보존) 및 격리 회귀 검증 | `Runtime/Presentation/OwnedCards/{OwnedCardUpgradeArrowMotion,OwnedCardsSceneController.Layout}.cs`, `Tests/EditMode/OwnedCardsStages2To6Tests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). `OwnedCardUpgradeArrowMotion`에 `GridBobAmplitude = 1.5f`(기존 `BobAmplitude = 2f` 대비 정확히 25% 축소)와 `BobOffsetAtAmplitude`·`Bind(..., bobAmplitude)`를 추가하고, `OwnedCardsSceneController.Layout.cs`에서 카드 그리드 `UpgradeReadyArrow`에 `GridBobAmplitude`를 적용(우측 런 덱 화살표 `2f` 및 기존 `Select(BobOffsetAt)` 호환 보존). **격리 검증**: `C:\After333Validation` 3파일 SHA-256 일치(불일치 0), 1차 컴파일에서 `BobOffsetAt` 오버로드 모호성(`CS0121`) 발견→`BobOffsetAtAmplitude` 분리 수정 후 EditMode 10개 스위트 `TestResults/ag2904_final_verify.xml` **147/147 통과**(실패 0·스킵 0), `git diff --check` 경고 0. **미검증**: Play Mode 실기기 체감 확인, 미커밋 |
| `AG-20261229-03` | Google Antigravity | 보유 카드 씬(`OwnedCards_VSlice`) 카드 그리드 녹색 상승 화살표(`UpgradeReadyArrow`)를 `CopyBar` 바로 오른쪽(`.895..960, .006..0625`, 잔상 없음·50% 축소 크기·`CountLevelText` 중앙 정렬 유지)으로 이동 및 격리 테스트·GPU 캡처 검증 | `Runtime/Presentation/OwnedCards/{OwnedCardUpgradeArrowMotion,OwnedCardsSceneController.Layout,OwnedCardsSceneController}.cs`, `Tests/EditMode/OwnedCardsStages2To6Tests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). `OwnedCardsSceneController.Layout.cs`에서 그리드 슬롯 `UpgradeReadyArrow`를 `CopyBar`(`.12..88, .012..046`) 바로 오른쪽(`.895..960, .006..0625`)으로 배치(잔상 `Echo` 비활성·50% 축소 크기·`CountLevelText` 중앙 정렬 유지), 불필요해진 `OwnedCardUpgradeArrowMotion` 캡션 측정 코드 정리. **격리 검증**: `C:\After333Validation` 4파일 SHA-256 일치(불일치 0), EditMode 10개 스위트 `TestResults/ag2903_final_verify.xml` **147/147 통과**(실패 0·스킵 0; `CopyBar` 우측·세로 정렬·잔상 제거 단언 포함), 실제 GPU 2종 캡처 `TestResults/ag2903_captures/{01_copybar_arrow_16x9,02_copybar_arrow_4x3}.png` 육안 검수 완료 및 임시 스크립트 삭제, `git diff --check` 경고 0. **미검증**: Android/Windows 실기기, 미커밋 |
| `AG-20261229-02` | Google Antigravity | 보유 카드 씬(`OwnedCards_VSlice`) 카드 그리드 녹색 상승 화살표(`UpgradeReadyArrow`)의 잔상(`Echo`) 제거 및 화살표 위치를 `CountLevelText` 실제 텍스트(예: `★★★  11/3`) 바로 오른쪽으로 동적 배치(4:3·16:9·20:9 반응형 대응, 0-GC) 및 격리 테스트·GPU 캡처 검증 | `Runtime/Presentation/OwnedCards/{OwnedCardUpgradeArrowMotion,OwnedCardsSceneController.Layout,OwnedCardsSceneController}.cs`, `Tests/EditMode/OwnedCardsStages2To6Tests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). **(1) 그리드 화살표 잔상 제거**: `OwnedCardsSceneController.Layout.cs`에서 그리드 슬롯 `UpgradeReadyArrow`의 `Echo`를 비활성화하고 `OwnedCardUpgradeArrowMotion.Bind(arrowMotion, null, null)`로 바인딩해 상하 부드러운 움직임만 유지(우측 런 덱 목록 화살표·기존 `EchoAt` 회귀 테스트 보존). **(2) `CountLevelText` 실제 텍스트 우측 동적 배치**: `OwnedCardUpgradeArrowMotion.BindCaptionAnchor`·`RefreshCaptionAnchor`를 추가해 리치 텍스트(`<color=...>★★★</color>  <color=...>11/3</color>`)의 실제 렌더링 글리프 우측 끝을 측정(`cachedTextGeneratorForLayout`)하여 50% 축소 크기의 화살표를 바로 오른쪽(`gapFrac=0.022f`, 우측 한계 `0.975f`)에 배치하고 `CardGridSlot.SetCard` 및 슬롯 리사이즈(`OnRectTransformDimensionsChange`) 시에만 갱신(0-GC, `CountLevelText` 중앙 정렬 유지). **격리 검증**: `C:\After333Validation` 4파일 SHA-256 일치(불일치 0), EditMode 10개 스위트 `TestResults/ag2902_final_verify.xml` **147/147 통과**(실패 0·스킵 0; 잔상 비활성·텍스트 우측 배치·중앙 정렬 단언 포함), 실제 GPU 2종 캡처 `TestResults/ag2902_captures/{01_grid_arrows_16x9,02_grid_arrows_4x3}.png`(`3/3`·`11/3`·`13/10`·`30/30`·`120/30` 전 케이스) 육안 검수 완료 및 임시 스크립트 삭제, `git diff --check` 경고 0. **미검증**: Android/Windows 실기기, 미커밋 |
| `AG-20261229-01` | Google Antigravity | 보유 카드 씬(`OwnedCards_VSlice`) 검색바를 카드 그리드 상단에서 헤더 돋보기 검색 버튼(`SearchButton`) 바로 오른쪽으로 이동(카드 그리드 전체 높이 상시 유지, 4:3·16:9·20:9 반응형 배치 및 지갑 영역 충돌 방지) 및 격리 테스트·GPU 캡처 검증 | `Runtime/Presentation/OwnedCards/{OwnedCardsSceneController.Layout,OwnedCardsSceneController.Collection}.cs`, `Tests/EditMode/OwnedCardsStages2To6Tests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-29). `CollectionToolbar`(검색바)를 `OwnedCardsPanel`에서 `HeaderPanel`의 `SearchButton` 바로 오른쪽(`.18..82`, 동일 높이·모서리 12·금빛 테두리)으로 이동하고 중복 내측 돋보기 아이콘을 숨김; 카드 그리드(`_cardGridRoot`)는 검색바 개폐와 무관하게 항상 전체 높이(`anchorMax.y=1f`) 유지. 반응형 배치: 20:9 울트라와이드(`spaceBeforeWallet>=300px`)는 `SearchButton`과 지갑 사이에 배치해 지갑을 함께 유지하고, 16:9·4:3은 설정 톱니 여백(`width-130px`)까지 확장하며 검색바가 열려 있는 동안만 지갑(`_accountText` `CanvasGroup`)을 일시 숨김(상세창 열람·검색바 닫힘 시 즉시 복원). **격리 검증**: `C:\After333Validation` 3파일 SHA-256 일치(불일치 0), EditMode 10개 스위트 `TestResults/ag2901_final_verify.xml` **147/147 통과**(실패 0·스킵 0; 4:3·16:9·20:9 헤더 배치·그리드 높이·지갑 복원 단언 포함), 실제 GPU 4종 캡처 `TestResults/ag2901_captures/01~04.png`(16:9 열림/초성 입력·4:3 열림·20:9 영문 열림) 육안 검수 완료 및 임시 스크립트 삭제, `git diff --check` 경고 0. **미검증**: Android/Windows 실기기 터치·IME 입력, 미커밋 |
| `AG-20261228-08` | Google Antigravity | (1) 보유 카드 상세창 카드 구매 버튼을 `LevelUpButton` 스타일에 맞춘 전용 9슬라이스 버튼(`CopyPurchaseButton_{Ready,Pressed}.png`)과 사용자 제공 픽셀 카드 아이콘(`CardCopyIcon.png`)으로 개선, (2) 파이어볼 등 강화 가능 피해 마법 카드의 상세창 효과가 강화 레벨에 따라 수치가 동적으로 갱신되도록 수정(`효과 (기본 수치)` 제거, 한·영 일관 반영), (3) 파이어월 중복 `특수효과` 제거 및 전체 카드 상세창 효과 전수 검수·이상 항목 일괄 수정(`cards.json`, `.asset`, `OwnedCardDetailModel`, 규칙·테스트 동기화) | `Resources/Project333/OwnedCards/{CopyPurchaseButton_Ready,CopyPurchaseButton_Pressed,CardCopyIcon}.png`(+`.meta`), `Resources/Project333/Data/cards.json`, `ScriptableObjects/StarterTen/Cards/{Firewall,BiochemicalBomb,Nuclear}.asset`, `Runtime/Application/Services/CardStatDisplay.cs`, `Runtime/Presentation/OwnedCards/{OwnedCardDetailModel,OwnedCardEffectTextFormatter,OwnedCardsSceneController.CopyPurchase,OwnedCardsSceneController.DetailWindow}.cs`, `Tests/EditMode/{OwnedCardDetailModelTests,OwnedCardsPresentationTests,OwnedCardsDetailWindowTests,OwnedCardsStages2To6Tests}.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-28). **(1) 카드 구매 버튼 디자인 통일 및 아이콘 교체**: `LevelUpButton_Ready.png`의 소프트 베벨·흰 내측 테두리·그림자 톤에 맞춘 청록 9슬라이스 버튼 2종(`CopyPurchaseButton_{Ready,Pressed}.png`, `512×230`, border `48`)과 사용자 제공 픽셀 카드 아이콘(`CardCopyIcon.png`, `98×129`, `FilterMode.Point`)을 배치하고, `CopyPurchaseButton`을 `UpgradeButton`과 동일한 상하 높이(`.042..204`)·`SpriteSwap`(비활성 시 `LevelUpButton_Disabled`)·2단 구성(상단 `[CardCopyIcon] + 라벨`, 하단 `[골드] + 단가`)으로 재구성; `UpgradeRequirementsRow`·구매 비행 VFX 토큰도 `CardCopyIcon.png`로 통일. **(2) 강화 가능 비무기 마법 21종 상세창 효과 수치 동적 반영(한·영)**: `CardStatDisplay.cs`에 `firebolt`, `RPG`, `Firewall`, `FireSpear`(치환 누락 수정), `TimedBomb`, `BiochemicalBomb`, `WhitePhosphorusGrenade`, `ReboundingQi`, `FrostStorm`(`★`×Lv), `Supereruption`(`★`×Lv) 레벨 반영 분기 추가, `OwnedCardDetailModel.cs`에서 `효과 (기본 수치)`/`Effect (Base)` 분기 제거 및 영문 21종 `TryBuildLeveledEnglishEffect` 추가, `OwnedCardEffectTextFormatter.cs` 피해 강조 정규식 보강(`의 물리 데미지`·영문 피해). **(3) 전체 128장 상세창 효과 전수 검수·정리**: `Firewall`·`BiochemicalBomb`·`Nuclear` 중복/비키워드 `specialEffectText`를 `cards.json`·`.asset`에서 제거(`TimedBomb`·`HuanShu`는 이미 비어 있던 `.asset`에 맞춰 `cards.json` 동기화); `CardDatabaseValidator` 필수 검증 대상인 `NuclearPowerPlant`(유산)·`ScoutDrone`/`PowerSatellite`(효과+비행 혼합)·`AcidSlime`/`Assassin`/`MasterAssassin`/`RelicCollector`(단독 `출정` 중복)는 데이터 검증 규칙을 보존한 채 `OwnedCardDetailModel.BuildEffectText`에서 중복 제거·섹션 분리(`SplitMixedSpecialEffectLines`, `StripStandaloneLine`, 부분 문자열 중복 차단)로 일관 표시. **격리 검증**: `PvpServer`·`AiChecks` Release 빌드 경고 0·오류 0 + `AiChecks --opening-gold-only` PASS; `C:\After333Validation` 20파일 SHA-256 일치(불일치 0), Unity EditMode 21개 스위트 `TestResults/ag2808_final_verify.xml` **445/445 통과**(실패 0·스킵 0; 1차에서 `NuclearPowerPlant` 유산 검증 13건 실패 확인 후 원복+모델 중복 차단으로 수정·전량 통과, 전수 128장 한·영 감사 테스트 `AllCardsAudit_*` 포함), 실제 GPU 6종 캡처 `TestResults/ag2808_captures/01~06.png`(파이어볼 Lv.3·파이어월 Lv.2 한/영·레드 드래곤·원자력 발전소·정찰 드론) 육안 검수 완료 및 임시 캡처 스크립트 삭제, `git diff --check` 경고 0·신규 `.meta` 누락 0. **미검증**: Android/Windows 실기기 화면·실서버 구매 거래·앱 재빌드/배포, 미커밋 |
| `AG-20261228-07` | Google Antigravity | 보유 카드 씬(`OwnedCards_VSlice`) 4건 UI 보정: (1) 카드 상세창 효과 영역 가로 왼쪽 정렬 유지 + 세로 중앙 정렬(장문 스크롤 유지), (2) 카드 구매 버튼을 카드 강화 버튼 바로 왼쪽에 나란히 배치(비구매 카드는 강화 버튼 중앙 복원), (3) `Lv.N` 표기 숨김·제거 및 별(`★`) 단독 표시(상세창 좌측 `LevelText` 숨김·별 확대, 최대 강화 배지·우측 강화 가능 목록 별 표기), (4) 카드 그리드 녹색 상승 화살표 크기를 원본 대비 50%로 축소 | `Runtime/Presentation/OwnedCards/{OwnedCardsSceneController.DetailWindow,OwnedCardsSceneController.CopyPurchase,OwnedCardsSceneController.Layout,OwnedCardsSceneController.Collection}.cs`, `Resources/Project333/Localization/ui_{ko,en}.json`, `Tests/EditMode/{OwnedCardsDetailWindowTests,OwnedCardsStages2To6Tests}.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-28). **(1) 상세창 효과 세로 중앙·가로 왼쪽 정렬**: `OwnedCardsSceneController.DetailWindow.cs`에서 `_detailMetaText.alignment = TextAnchor.MiddleLeft`, `ContentSizeFitter` 비활성화 후 `RefreshDetailEffectScrollHint()`에서 뷰포트와 텍스트 높이 중 큰 값(`Max(viewportHeight, preferredHeight)`)으로 명시 조정하여 단문 효과는 가로 왼쪽·세로 중앙 배치, 장문 효과는 상하 스크롤 및 동일 카드 갱신 시 스크롤 위치 보존. **(2) 카드 구매 버튼 강화 버튼 왼쪽 배치**: `OwnedCardsSceneController.CopyPurchase.cs`·`LayoutDetailActionButtons()`에서 구매 가능 카드는 우측 하단에 `CopyPurchaseButton`(`.490..710, .056..190`, 2단 `ButtonBody` 아이콘+가격)과 `UpgradeButton`(`.714..965, .042..204`)을 나란히 배치하고, 구매 불가/튜토리얼 카드는 `UpgradeButton`을 기존 중앙(`.600..855`)으로 복원. **(3) `Lv` 제거·별 단독 표시**: 상세창 좌측 `_detailLevelText` 비표시(레거시 테스트 상태 호환 유지) 및 `LevelStars` 확대(`32pt`·`36×36`), 최대 강화 배지 `collection.detail_max_level_badge`를 `★★★ 최대 강화`/`★★★ Max Upgrade`로 변경, 우측 `강화 가능한 카드` 목록의 `Lv.N`을 `GridStars` 별 표기로 교체. **(4) 그리드 녹색 화살표 원본 대비 50% 축소**: `OwnedCardsSceneController.Layout.cs` `UpgradeReadyArrow`를 `.895..960 × .079..1355`(`0.065×0.0565`, 원본 `.130×.113`의 50%)로 축소. **격리 검증**: `C:\After333Validation` 8파일 SHA-256 일치(불일치 0), 최종 EditMode+Runtime 회귀 `TestResults/ag2807_final_verify.xml` **220/220 통과**(13개 스위트, 실패 0·스킵 0; 1차 테스트에서 발견된 동일 카드 갱신 시 스크롤 위치 초기화 1건 즉시 수정·재검증), 실제 GPU 6종 캡처 `TestResults/ag2807_captures/01~06.png` 육안 검수 후 임시 스크립트 삭제, `git diff --check` 경고 0. **미검증**: 실기기 터치·실서버 연동·운영 배포, 미커밋 |
| `AG-20261228-06` | Google Antigravity | 보유 카드 씬(`OwnedCards_VSlice`) 후속 UI·연출 3건 개선: (1) 고대 마법 유적 배경 좌·우 청록 화로 불꽃을 정지 이미지+밝기 맥동에서 실제 타오르는 픽셀 불꽃 애니메이션으로 교체(배경 패치+다프레임 픽셀 불꽃+불티), (2) `강화 가능` 버튼을 상단 헤더 `필터` 왼쪽으로 이동하고 문명 탭 디자인과 통일 + 카드 검색 버튼을 `필터` 오른쪽 돋보기 아이콘 전용 버튼으로 배치(클릭 시 검색바 토글), (3) 카드 그리드 강화 가능 카드의 별·보유/필요 장수 텍스트를 미강화 카드와 동일하게 중앙 정렬로 복원하고 녹색 상승 화살표 크기를 20% 축소 | `Resources/Project333/UI/OwnedCards/{AncientGallery_BrazierLeftPatch,AncientGallery_BrazierRightPatch,AncientGallery_BrazierFlameSheet}.png`(+`.meta`), `Runtime/Presentation/OwnedCards/{OwnedCardsGalleryAtmosphere,OwnedCardsSceneController,OwnedCardsSceneController.Layout,OwnedCardsSceneController.Collection,OwnedCardsSceneController.Requests}.cs`, `Runtime/Presentation/Settings/GlobalSettingsMenuController.cs`, `Tests/EditMode/OwnedCardsStages2To6Tests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-28). **(1) 좌·우 청록 화로 불꽃 애니메이션**: `AncientGallery_B.png` 원본 무변경 유지 상태에서 정지 불꽃·불티를 석재 기둥 질감으로 덮는 패치 2종(`AncientGallery_BrazierLeftPatch`/`RightPatch.png`)과 `4px` 픽셀 격자·원본 청록 팔레트 8프레임 타오르는 불꽃·상승 불티 시트(`AncientGallery_BrazierFlameSheet.png`, `1152×160`, `FilterMode.Point`) 제작. `OwnedCardsGalleryAtmosphere`에서 `9.5fps` 8프레임 순환·좌우 반주기 위상차(`+4`프레임)·우측 좌우 반전(`localScale.x=-1`)·동기화 석재 발광 오라·0-GC `Update()`/`raycastTarget=false` 연동. **(2) 상단 헤더 버튼 재배치 및 검색바 토글**: `QuickUpgradeableToggle`을 `HeaderPanel`의 `필터` 바로 왼쪽으로 이동하고 텍스트 전용 문명 탭 디자인(비활성 남청/활성 앤틱 골드)과 완전 통일; `필터` 바로 오른쪽에 텍스트 없는 돋보기 아이콘 전용 `SearchButton` 배치(활성·검색어 존재 시 골드 강조, 클릭 시 상단 전체 폭 검색바 토글 및 그리드 상단 `1.0↔0.912` 전환, 평상시 카드 그리드 전체 높이 확보, `GlobalSettingsMenuController` Back/Esc 닫기 연동); 4:3/16:9/20:9 전 비율 1줄 무겹침 확인. **(3) 강화 가능 카드 중앙 정렬·화살표 20% 축소**: `CardGridSlot.SetCard`의 `CountLevelText` 앵커를 모든 카드 동일하게 `(.02..98)` 중앙 정렬로 통일하고 `UpgradeReadyArrow` 영역을 `.84..97×.052..165`→`.866..970×.062..152`(가로·세로 정확히 20% 축소)로 조정. **격리 검증**: `C:\After333Validation` 13파일 SHA-256 일치(불일치 0), 최종 EditMode 회귀 `TestResults/ag2806_final_verify.xml` **214/214 통과**(실패 0·스킵 0, 신규 헤더·화로·중앙정렬/화살표 테스트 포함), 실제 GPU 6종 캡처 `TestResults/ag2806_captures/`(16:9·4:3·20:9 화로 `t=0.00s`/`t=0.36s`·강화 가능 활성/검색바 열림·4:3 초성 검색) 육안 검수 및 4:3 `강화 가능` 1줄 보정 후 재검증·임시 스크립트 삭제 완료, `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: 실기기 터치·IME·실서버 연동·운영 배포, 미커밋 |
| `AG-20261228-05` | Google Antigravity | 보유 카드 씬(`OwnedCards_VSlice`) 2~6단계 개선 구현 및 격리 검증(2단계 B안 고대 유적 전시실 배경·연출·석재 패널·텍스트 문명 탭·반응형 배치, 3단계 초성 검색·비용 0~6/7+·필터 팝업·강화 가능 빠른 토글·빈 결과 안내, 4단계 카드 목록 강조/강화 가능 화살표/가독성/스와이프+점 페이지/오른쪽 C+A 패널, 5단계 전투 아이콘 재사용·효과 스크롤/A안 효과 없음·스와이프·강화 재료 부족 표시/강화 피드백, 6단계 복사본 구매창 1단계 견적 연동·서버 확정 구매 성공 연출) | `Resources/Project333/UI/OwnedCards/{AncientGallery_B,AncientGallery_PortalPatch,AncientGallery_Crystal,AncientGallery_RuneGlow}.png`(+`.meta`, 폴더 `.meta`), `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/Battle/TileTextView.cs`, `Runtime/Presentation/OwnedCards/{OwnedCardCollectionQuery,OwnedCardDetailModel,OwnedCardEffectTextFormatter,OwnedCardsGalleryAtmosphere,OwnedCardsPixelIcons,OwnedCardsGestureHelpers,OwnedCardsSceneController,OwnedCardsSceneController.Layout,OwnedCardsSceneController.Collection,OwnedCardsSceneController.DetailWindow,OwnedCardsSceneController.DetailEffects,OwnedCardsSceneController.CopyPurchase,OwnedCardsSceneController.Requests}.cs`(+신규 3종 `.meta`), `Tests/EditMode/{OwnedCardsCollectionTests,OwnedCardsStages2To6Tests}.cs`(+`.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-28). Codex 1단계(`CDX-20261228-04`)·기존 미커밋 변경 전량 보존, 제외 4항목(12·14·20·24)·서버 계약·경제/전투 규칙 무변경. **2단계**: `AncientGallery_B.png` 전용 Resources 배치 + `PortalPatch`/`Crystal` 분리(이중 수정 겹침 0)·`RuneGlow`·좌우 청록 불꽃 일렁임·희소 마법 입자를 단일 `AspectRatioFitter(EnvelopeParent)` 무대에 연동(`OwnedCardsGalleryAtmosphere`, 0-GC, `raycastTarget=false`), 반투명 남청 석재 패널+청동 테두리+안쪽 그림자, 텍스트 전용 문명 탭(금색 선택/청록 기본), 4:3 제목 1줄 유지·필터 팝업 0px 초과·20:9 중앙 프레임 반응형 배치. **3단계**: 현재 언어 이름·효과·특수효과 검색(한글 초성/혼합/영문 대소문자 무시, 사전 캐싱, `X` 지우기, IME 안전 동기화), 합산 비용 `0~6`/`7+`(`0`↔`무료` 양방향 동기화), 종류(교차 검/탑/마법)·자원 아이콘·희귀도색 칩, 녹색 `강화 가능` 빠른 토글↔팝업/보유·미보유 양방향 동기화, 유닛 제외 시 종족 자동 초기화·비활성화, 돋보기+`조건에 맞는 카드가 없습니다.`+`[필터 초기화]` 빈 결과 화면(1단계 통신 오류 화면과 분리). **4단계**: 첫 진입 자동 강조 제거, 전 재료 충족 시 상향 녹색 화살표(`OwnedCardUpgradeArrowMotion`), 장수 충족 녹색·Lv.3 금색 `MAX`·미보유 70%·드래프트 전용 비강화 카드 원색 `강화 불가`, 가로 스와이프+점 탭/드래그 스크러빙(금색 긴 알약), 런 없음 시 C+A 단일 화면(빈 덱 일러스트+`진행 중인 런이 없습니다.`+`[게임 시작]`[기존 시작 화면 이동, 자동 결제·티켓 차감 없음]+하단 `강화 가능한 카드` 목록, 탭 상세/롱프레스 공통 미리보기, 스크롤 필요 시에만 스크롤바·하단 페이드). **5단계**: 전투 `TileTextView` 원본 아이콘 재사용(공격 6종·HP 하트·물리/마법 방어막·이동·피해 유형), 레드 드래곤 `비행` 무스크롤 표시+상하 방향성 스크롤 힌트+26번 A안 `효과 없음` 중앙+픽셀 다이아 장식, 좌측 무대 가로 스와이프(탭/롱프레스/세로 스크롤 구분, 구매창·요청 중 차단), 강화 재료 `현재/필요` 동시 다중 빨간 부족 강조+최대 레벨 배지+강화 성공 시 증가 스탯만 강조·신규 별 팝·소모 바 전환. **6단계**: 넓은 청록 구매 버튼(아이콘·여백), 1단계 `SelectedCardQuote`·기존 메서드 직결 구매창(`[다음 강화]`/`[최대]`/구매 후 잔액/0장 구매 가능 시 1장 안내·음수 잔액 방지·`취소` 활성), 서버 확정+동일 카드 화면 표시 시에만 소형 카드 비행·`+N`·바 갱신·신규 강화 가능 시 발광(`OwnedCardsSceneController.CopyPurchase.cs`). **격리 검증**: `C:\After333Validation` 39파일 SHA-256 일치(불일치 0), 최종 회귀 `TestResults/ag2805_final_verify.xml` **221/221 통과**(15개 스위트, 실패 0·스킵 0; `OwnedCardsStages2To6Tests` 11/11·`OwnedCardsDetailWindowRuntimeTests` 5/5 포함), GPU 12종 캡처 `TestResults/ag2805_captures/01~12.png`(`ag2805_gpu_capture_v2.xml` 6/6·`ag2805_search_snap.xml` 1/1) 육안 검수 및 발견 결함 5건(4:3 슬롯 화살표 간격·필터 유닛 아이콘·검색창 `RenderCurrentPage` 텍스트 유지·구매창 비활성 버튼 대비·강화 재료 스트립 대비) 즉시 수정·재검증 후 임시 스크립트 삭제, `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 터치·스와이프·IME 화면 키보드·60fps 발열, 실서버 구매/강화 거래·복구, 운영 배포/앱 재빌드, 미커밋. 7단계 Codex 최종 통합 검토 예정 |
| `CDX-20261228-04` | Codex | 보유 카드 1단계 32·34·35·37·38 안정화 및 2~6단계 인계 | OwnedCards, Settings/GlobalSettingsMenuController, ServerCardCollectionClient, ui_ko/en, EditMode, TempBuild/OwnedCardsHandoff, PROGRESS | main / C:\Project_333 | **소스 완료·예약 해제**. 구매 한도·견적, 구매창 입력/언어/뒤로, 강화 후 필터 이탈 시 상세 유지, 조회 실패 재시도, 세션·응답 확인 및 취소 처리. 상세 효과 테스트는 고정 19장 대신 카드별 강화 규칙과 대조. 격리 검증 `TestResults/cdx2804final.xml` 195/195(모의 실화면 포함), `cdx2804-{modal,keep,poor,retry}.png`, diff·meta 확인. 미검증 실서버 거래·실기기. B안 원본 및 Gemini 2~6단계 지시서 `TempBuild/OwnedCardsHandoff/Gemini_2-6.txt` 로컬 전달, 7단계 Codex 검토 예정. 미커밋·미배포 |
| `AG-20261228-04` | Google Antigravity | 카드팩 개봉 결과 하단 표시를 기존 `+1 · 보유 N장` 대신 현재 강화 레벨 기준 `보유수/다음레벨필요수`(예: Lv.1 고블린 3장 보유 중 2장 획득 시 `4/10`·`5/10`)로 변경(서버 `/me` 경제 설정 `EconomyConfigState` 연동, `NEW!`·잉여 골드 전환 유지, 강화 가능 수량 도달 시 녹색 강조) 및 회귀·GPU 검증 | `Runtime/Presentation/PackOpening/{CardPackTearAltarView.cs,CardPackOpeningSceneController.cs,CardPackOpeningSceneController.TutorialPractice.cs}`, `Tests/EditMode/CardPackOpeningSceneTests.cs`, `docs/shop_card_packs.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-28). `CardPackOpenedDisplayItem`에 `UpgradeLevelBefore`(기본 `0`)·`IsUpgradeable`(기본 `true`) 필드를 추가하고 `CardPackOpeningSceneController.BuildDisplayItems`에서 서버 응답의 카드별 `ResolvedUpgradeLevelBefore`·`ResolvedCopyCountBefore` 및 `IsCardUpgradeableRecord`를 전달(레거시 `ResolvedCardIds` 폴백·튜토리얼 연습 경로 포함). `CardPackTearAltarView.FormatSlotStatusText`·`ApplySlotStatusDisplay`를 추가해 단일 개봉 카드 하단 표시를 신규(`NEW!`)·잉여 골드 전환(`+N`)은 유지하되 일반 보유 카드는 `EconomyConfigState.TryGetNextUpgradeCost(UpgradeLevelBefore)` 기준으로 `{CopyCountBefore + 1}/{RequiredCopyCount}`(예: Lv.1 고블린 3장 보유 중 2장 획득 시 `4/10`·`5/10`, 강화 가능 수량 도달 시 연녹색 강조, 강화 불가/최대 레벨 폴백은 기존 `pack.slot_owned` 유지)로 표시하고 한·영 실시간 언어 전환에도 동일하게 유지. 서버(`PackInventoryService`)가 이미 카드별 순차 `CopyCountBefore`와 `UpgradeLevelBefore`를 반환하므로 서버 변경 없음. [개봉 문서](docs/shop_card_packs.md) 현행화. **격리 검증**: 격리 사본(`C:\After333Validation`) 4파일 SHA-256 일치(불일치 0), Unity EditMode 3개 스위트 `ag2804_pack_progress_v2.xml` **29/29 통과**(`CardPackOpeningSceneTests` 16/16[신규 2건 포함]·`CardAdjacentUiLocalizationTests` 6/6·`TutorialRuntimeIsolationTests` 7/7, 실패 0·스킵 0; 참고: 별도 `UiLocalizationPhase2Tests` 1건 `PackOpeningCatalog_AndScene_LocalizeLiveInEnglish`의 `_shelfEmptyText` 누락은 직전 `49ac5976` 기존 이슈), 1920×1080 한·영 GPU 캡처(`ag2804_captures/`)에서 `4/10`·`3/3`(녹색)·`5/10`·`NEW!`·`+10` 육안 검수 완료 후 임시 캡처 스크립트 삭제, 수정 파일 `git diff --check` 경고 0. **미검증**: Android/Windows 실기기·실서버 개봉 연동·앱 재빌드/배포, 미커밋 |
| `CDX-20261228-03` | Codex | 보유 카드 씬 읽기 검토·개선안 보고 | PROGRESS, 격리 사본 임시 검증 | main / C:\Project_333 | 검토 완료·예약 해제. `49ac5976` + 기존 로컬 카드 변경 기준, 보유 카드 소스·씬 수정 없음. 격리 사본 모의 데이터로 한국어·영어 4:3/16:9/20:9 화면 및 구매창·필터·강화 응답 확인(`TestResults/cdx2803owned.xml`, `cdx2803probe.xml`). 필터 초과·빈 목록·구매 최대치·뒤로 가기·강화 후 선택 교체 등 보고. 실서버 거래·실기기 미검증 |
| `CDX-20261228-02` | Codex | 개봉 공방 변경 분리 커밋 | CDX-20261228-01 관련 파일 및 PROGRESS | main / C:\Project_333 | 예약 해제 · 개봉 공방 소스 및 검증 기록 분리 커밋, 푸시 제외 |
| `AG-20261228-03` | Google Antigravity | 사용자 확정 신규 무림 언커먼 마법 **선천진기(`PrimordialQi`)** 추가(기 4, 강화 불가, 드래프트 On·보상 Off, 단일 대상=HP≥2 생존 아군 인간 종족 유닛[마스터 제외], `MaxHp`·`CurrentHp` 모두 1로 직접 설정 + `-N` 팝업 + 줄어든 HP만큼 영구 공격력 증가) + 시전 시 대상 `BeAttacked` 1회 재생 완료 후 기존 공격력 강화 연출(`OccupantStatIncreaseVfx`+사운드) 순차 재생(로컬·온라인 PvP 공통) 및 회귀·GPU 검증 | `Runtime/Domain/Cards/{PrimordialQiRules.cs,OccupantState.cs}`, `Runtime/Application/Services/{SpellCardUseRules,SpellService,AiActionGenerator,AiMulliganPolicy}.cs`, `Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Runtime/Presentation/Battle/{TileTextView,BattleBootstrapper,BattlePlayerInputController,OccupantStatusTooltipCatalog}.cs`, `Resources/Project333/{CardArtwork/PrimordialQi.png.meta,Data/cards.json,Localization/cards_{ko,en}.json}`, `ScriptableObjects/StarterTen/{Cards/PrimordialQi.asset,StarterTenCardCatalog.asset}`, `Tests/EditMode/`(새 `PrimordialQiTests.cs`, 카운트/목록 4개 테스트), `docs/card_catalog.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-28). 사용자 확정 무림 언커먼 마법 **선천진기(`PrimordialQi` / `Primordial Qi`)** 등록(`ScriptedSpell`, `effectId: "primordial_qi"`, 기 4, 강화 불가, 드래프트 On·보상 Off, 사용자 제공 `CardArtwork/PrimordialQi.png` 보존 + `.meta` 생성). `PrimordialQiRules.IsLegalTarget`(생존·비봉인·`CurrentHp >= 2`·아군 `UnitRace.Human` 일반 유닛, 마스터/건물/비인간/적/HP 1 제외, 침묵·은신 아군 인간 허용)·`OccupantState.ApplyPrimordialQi`(방어력·무적·불굴·피격 트리거를 거치지 않고 `MaxHp`·`CurrentHp` 모두 1로 직접 설정 후 `ApplyCombatStatBuff(PrimordialQi)`로 줄어든 HP만큼 공격력 증가)·`SpellService.CastPrimordialQi`(`-N` `BattleValuePopupEvent` 기록)·`SpellCardUseRules`·`CardDatabaseValidator`·`BattlePlayerInputController`·`OccupantStatusTooltipCatalog`·`AiActionGenerator`·`AiMulliganPolicy`·`cards.json`·`PrimordialQi.asset`·`StarterTenCardCatalog.asset`·`cards_{ko,en}.json`·`docs/card_catalog.md` 일괄 반영. 연출: `TileTextView.SetPresentedAttack` 추가 및 `BattleBootstrapper`(로컬 플레이어·로컬 AI·온라인 PvP) 연동으로 시전 시 대상 `BeAttacked` 1회 + `-N` 팝업 + HP `1` 선반영(공격력은 사전 값 유지) → `BeAttacked` 완료 직후 `RefreshPresenter()`로 증가된 초록 공격력 반영과 함께 기존 `OccupantStatIncreaseVfx`(`Attack`) + `AttackIncrease` 사운드 순차 재생 구현. **격리 검증**: `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS; 격리 사본(`C:\After333Validation`) 26개 파일 SHA-256 일치(불일치 0), `Battle_VSlice.unity` PlayMode 1920×1080 실제 GPU 캡처 3프레임(`ag2803_captures/`, Phase 1 `BeAttacked` 중 강화 VFX 미재생·공격력 25 유지·HP 1·`-44` 팝업 → Phase 2 `BeAttacked` 종료 직후 공격력 69·빨간 기운 강화 VFX 재생) 검증 후 임시 캡처 스크립트 삭제; 11개 EditMode 스위트+라이브 검증 `ag2803_primordial_qi_verify.xml` **306/307 통과**(`PrimordialQiTests` 7/7·`MayhemTests` 7/7·`RelicCollectorTests` 7/7·`DisarmTests` 5/5·`WeaponSystemTests` 17/17·`CardDatabaseValidatorTests` 84/84·`CardUpgradeRulesTests` 104/104·`CardLocalizedFacePilotTests` 15/15·`OwnedCardsUpgradeTableDataTests` 30/30·`AiPhaseOneOverhaulTests` 43/43·`TempPrimordialQiCapture` 1/1·`CardAdjacentUiLocalizationTests` 5/6 — 유일한 1건 실패는 동시 진행 중인 `CDX-20261228-01`의 `PackOpening` 개편과 연관된 무관 테스트 `PackOpeningAltar_LocalizesSingleAndBatchCardNamesAndLiveSwitches`), 수정 범위 `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 전투 연출·실서버 PvP·앱 재빌드/배포, 미커밋 |
| `CDX-20261228-01` | Codex | 카드팩 개봉 공방·입력 복구·수량·결과 및 검증 | PackOpening, ServerPackOpeningClient, UI/PackWorkshop, ui_ko/en, EditMode, docs, PROGRESS | main / C:\Project_333 | **소스 완료·예약 해제**(2026-12-28). 마법 공방 A안, 개봉 수량 확정, 단일·일괄 카드 상세와 요약, 입력·영수증·이전 조회 복구, 한영 전환. 19번은 확인 후 같은 종류 자동 준비 유지. [개봉 규칙](docs/shop_card_packs.md). **격리 검증** `C:\After333Validation\TestResults`에서 EditMode 60/60(`cdx2801final.xml`, 기존 CardAdjacentUiLocalizationTests의 CardName 검증도 통과), GPU 1/1(`cdx2801screens.xml`, 모의 개봉·롱프레스·동전·4:3/16:9/20:9, 4:3 좌우 각 22px 확보), 관련 diff 검사·메타 누락 0. **미검증** 실계정·통신 장애/복구·모바일 실기기. 미배포. |
| `AG-20261228-02` | Google Antigravity | 사용자 확정 신규 중립 레어 마법 **아수라장(`Mayhem`)** 추가(골드 4, 대상 없음·위로 드래그 즉시 사용, 강화 불가, 드래프트 On·보상 Off, `전장의 모든 유닛들이 무작위 소환물을 공격한다.`): 전장 모든 유닛·마스터 무작위 순서 강제 일반 공격(무작위 피격 대상=유닛·마스터·건물, 상대 은신 제외·공격으로 은신 해제 시 이후 피격 가능, 봉인 제외, 소환후유증/공격횟수/자원비용 무시, 스턴/빙결/방전/봉인/ATK≤0 건너뜀, 트랩 미발동, 마스터 사망 시 즉시 종료) + 로컬·온라인 PvP 순차 공격 애니메이션/전투로그 연동 및 회귀·GPU 검증 | `Runtime/Domain/{Battle/{BattleForcedAttackStep,BattleState}.cs,Cards/MayhemRules.cs}`, `Runtime/Application/Services/{AttackService,SpellService,ShielderService,BattleCommandProcessor,TurnStartService,AiActionGenerator,AiMulliganPolicy}.cs`, `Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Runtime/Presentation/Battle/{BattleBootstrapper,BattlePlayerInputController}.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`, `Resources/Project333/{CardArtwork/Mayhem.png.meta,Data/cards.json,Localization/cards_{ko,en}.json}`, `ScriptableObjects/StarterTen/{Cards/Mayhem.asset,StarterTenCardCatalog.asset}`, `Tests/EditMode/`(새 `MayhemTests.cs`, 카운트/목록 4개 테스트), `docs/{battle_rules,card_catalog}.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-28). 사용자 확정 중립 레어 마법 **아수라장(`Mayhem`)** 등록(`ScriptedSpell`, `effectId: "mayhem"`, 골드 4, 강화 불가, 드래프트 On·보상 Off, 대상 없음·위로 드래그 즉시 사용, 사용자 제공 `CardArtwork/Mayhem.png` 보존 + `.meta` 생성). `MayhemRules`·`BattleForcedAttackStep`·`AttackService.ExecuteForcedAttack`·`SpellService.CastMayhem` 구현: 시전 시점 전장 양쪽 생존 유닛+마스터 스냅샷을 Fisher–Yates 무작위 순서로 섞어 1회씩 강제 일반 공격 수행(소환후유증·`RemainingAttacksThisTurn` 소모·마나 대포 공격 자원 비용·공격 반응 트랩 미적용; 스턴/빙결/방전/봉인/폐관수련/ATK≤0 건너뜀; 무작위 대상=자신 제외 양쪽 생존 유닛·마스터·건물, 상대 은신·봉인 제외, 은신 유닛이 공격하면 치명타+은신 해제 후 즉시 다음 피격 후보 포함; 선행 사망자 건너뜀·신규 소환물 제외·마스터 HP≤0 즉시 전투 종료; 기존 근접 반격·방어·쉴더[아군 직후방 공격 시 자기 자신 방패 방지 보강]·관통·연타·흡혈·정화·처치 패시브·무기 내구도 소모 동일 적용; 시전 가능 조건=`MayhemRules.CanCast`). `BattleBootstrapper`(로컬 플레이어·로컬 AI·온라인 PvP 순차 공격 애니메이션, 연쇄 전 사전 HP 고정 및 단계별 적중 시점 `SetPresentedHp` 순차 갱신, `GetRangedAttackNudgeTarget` 캔버스 월드 스케일 보정, 온라인 `Mayhem` AI 빨간 화살표 생략)·`BattleSession`(단계별 `AttackStarted`/피해·회복·무적·사망 이벤트 및 전체 전투기록 연동)·`BattlePlayerInputController`·`AiActionGenerator`·`AiMulliganPolicy`·`CardDatabaseValidator`·`cards.json`·`Mayhem.asset`·`StarterTenCardCatalog.asset`·`cards_{ko,en}.json`·`docs/{battle_rules,card_catalog}.md` 일괄 반영. **격리 검증**: `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS; 격리 사본(`C:\After333Validation`) 29개 `Assets/` 파일 SHA-256 일치(불일치 0), `Battle_VSlice.unity` PlayMode 1920×1080 실제 GPU 캡처 3프레임(`ag2802_captures/`) 육안 검수 중 체력 선반영·원거리 반동 스케일 2건 발견→즉시 수정·재캡처 확인 후 임시 캡처 스크립트 삭제, 최종 Unity EditMode 10개 스위트+라이브 검증 `ag2802_final_verify.xml` **300/300 통과**(`MayhemTests` 7/7·`RelicCollectorTests` 7/7·`DisarmTests` 5/5·`WeaponSystemTests` 17/17·`CardDatabaseValidatorTests` 84/84·`CardUpgradeRulesTests` 103/103·`CardAdjacentUiLocalizationTests` 6/6·`CardLocalizedFacePilotTests` 15/15·`OwnedCardsUpgradeTableDataTests` 30/30·`AiPhaseOneOverhaulTests` 43/43, 실패 0·스킵 0), `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 전투 연출·실서버 PvP·앱 재빌드/배포, 미커밋 |
| `AG-20261228-01` | Google Antigravity | 사용자 확정 신규 중립 레어 유닛 **유물 수집가(`RelicCollector`)** 추가(골드 6, 25/40, 근거리 물리, 인간, 속공, 표준 강화 Lv.1~3 +1/+2/+3→31/46, 드래프트·보상 On, `출정: 상대 마스터가 장착한 무기를 가져와 내 마스터에게 장착한다.`) + 12px 5모션 스프라이트/애니메이션/`BoardVisuals`/`BodyBounds` 반영 + 상대→내 마스터 무기 강탈 빛줄기 전용 VFX(`WeaponStealVfx`, 상대 무기 파괴 VFX 미재생·내 기존 무기 교체 시 내 마스터만 파괴 VFX 재생) 및 서버·AI·테스트·GPU 캡처 검증 | `Assets/Unit/RelicCollector/*`, `Resources/Project333/{CardArtwork/RelicCollector.png.meta,BoardVisuals/RelicCollector.asset,Data/cards.json,Localization/cards_{ko,en}.json,StatusEffects/BodyBounds.asset}`, `ScriptableObjects/StarterTen/{Cards/RelicCollector.asset,StarterTenCardCatalog.asset}`, `Runtime/Domain/{Battle/BattleWeaponEvent.cs,Cards/{RelicCollectorRules.cs,DeployRules.cs,OccupantState.cs}}`, `Runtime/Application/Services/DeployEffectService.cs`, `Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Runtime/Presentation/Battle/{WeaponStealVfx.cs,WeaponBreakVfx.cs,BattleScreenPresenter.cs,OccupantGroundShadow.cs}`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`, `Tests/EditMode/`(새 `RelicCollectorTests.cs`, 카운트/목록 5개 테스트), `docs/{card_catalog,battle_rules}.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-28). 사용자 확정 `RelicCollector`(`유물 수집가`/`Relic Collector`, 중립/레어/유닛, 종족 인간, 골드 6, 25/40, 근거리 물리, 방어 0/0, 이동 가능, `속공`·`출정`, 표준 누적 강화 Lv.3 `31/46`, 드래프트·보상 On) 등록. `DeployEffectKind.StealOpponentWeapon` + `OccupantState.EquipWeapon(EquippedWeaponState)`로 상대 마스터 무기의 남은 내구도(`2/3` 등)·상대 강화 공격력·공격/피해 유형·흡혈/정화/전력 소모 속성을 그대로 이전(네크로노미콘 등 무기 자체 출정은 재발동 안 함, 내 기존 무기 보유 시 교체 파괴, 상대 무기 없으면 정상 소환만 수행, 기존 출정 4-2→서먼 트랩 4-3 순서 유지). `BattleWeaponEventKind.Stolen` 추가 및 `BattleSession.AppendWeaponCombatLogs` 오기록 방지. 스테이징 12px 5모션(`Idle` 2f·`Run` 4f·`Attack` 4f·`BeAttacked` 2f·`Death` 5f) `Assets/Unit/RelicCollector/*`·`RelicCollector.controller`·`BoardVisuals/RelicCollector.asset`·`BodyBounds.asset`(34항목)·`CardArtwork/RelicCollector.png.meta`·`OccupantGroundShadow` 반영. 전용 황금·청록 빛줄기 VFX `WeaponStealVfx.cs`(상대→내 마스터 추출 섬광·곡선 빛줄기·이동 구체·도착 폭발, 0-GC `MaskableGraphic`, 로컬·온라인 PvP 공통 감지 및 재접속 억제) 구현 및 `WeaponBreakVfx` 연동(강탈당한 상대 마스터에는 파괴 VFX 미재생, 교체로 깨진 내 기존 무기에만 파괴 VFX 재생). **격리 검증**: `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS; 격리 사본(`C:\After333Validation`) 53파일 SHA-256 일치, `Battle_VSlice.unity` 1920×1080 실제 GPU 캡처 3프레임(`ag2801_captures/`) 육안 검수 후 빛줄기 가독성 보강 및 임시 캡처 스크립트 삭제, 최종 Unity EditMode 13개 스위트 `ag2801_final_editmode.xml` **343/343 통과**(`RelicCollectorTests` 7/7·`WeaponBreakVfxTests` 5/5·`DisarmTests` 5/5·`AcidSlimeTests` 5/5·`WeaponSystemTests` 17/17·`CardDatabaseValidatorTests` 84/84·`CardUpgradeRulesTests` 102/102·`UnitRaceTests` 55/55·`CardBoardVisualAssetTests` 7/7·`CardAdjacentUiLocalizationTests` 6/6·`CardLocalizedFacePilotTests` 15/15·`OwnedCardsUpgradeTableDataTests` 30/30·`OccupantGroundShadowTests` 5/5, 실패 0·스킵 0), `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 전투 연출·실서버 PvP·앱 재빌드/배포, 미커밋 |
| `AG-20261227-10` | Google Antigravity | 무기 파괴 시 전용 픽셀 아트 VFX 제작·연동: 8컷 `512×512` 스프라이트 시트(`Resources/Project333/Vfx/WeaponBreak/WeaponBreak.png` + `.meta`), `WeaponBreakVfx.cs`(+ `.meta`) 및 `BattleScreenPresenter.cs` 관찰 연동(내구도 소진·전력 유지 실패·무장 해제·산성 슬라임·무기 교체 모두 지원, 아군/상대 동시 파괴·좌우 반전·재접속 억제), 회귀 테스트 및 GPU 캡처 검증 | `Resources/Project333/Vfx/WeaponBreak/`(새 `WeaponBreak.png` + `.meta`, `WeaponBreak.meta`), `Runtime/Presentation/Battle/`(새 `WeaponBreakVfx.cs` + `.meta`, `BattleScreenPresenter.cs`), `Tests/EditMode/`(새 `WeaponBreakVfxTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). `pixel_art_style_guide.md` 기준 ENDESGA 64 팔레트·이진 알파·`64×64`×8배 최근접 `512×512` 8컷(`2048×1024` 4×2 시트, `FilterMode.Point`, Android/iOS ASTC 6×6) 무기 파쇄 VFX(`WeaponBreak.png`) 제작(균열 섬광→절단 충격→3조각 파열·불꽃 스파크→중력 낙하·잔재 소멸). `WeaponBreakVfx.cs`(12fps·0.67s 애니메이션+0.10s 페이드=`0.767s`, `OverlaySortingOrder=4910`, `blocksRaycasts=false`·`raycastTarget=false`·`HideFlags.DontSave`, 아군/적군 독립 2트랙·적 마스터 좌우 반전·이동 마스터 재바인딩·0-GC `LateUpdate`·`OnDisable`/`OnDestroy` 정리·`SubsystemRegistration` 캐시 리셋) 구현 및 `BattleScreenPresenter.cs`(`Present`·`CancelStatIncreasePresentation`·`SuppressSummonLocatePulsesForNextState`·`ResetSummonLocatePulses`) 연동. 로컬·온라인 PvP 공통으로 내구도 소진·전력 유지 실패·무장 해제(`Disarm`)·산성 슬라임 출정·타/동일 무기 교체 5가지 경로를 감지하고 최초 상태·재접속 억제·동일 상태 재표시 중복 재생 차단. **격리 검증**: `C:\After333Validation` 8파일(`.meta` 4건 포함) SHA-256 일치, `Battle_VSlice.unity` PlayMode 1920×1080 실제 GPU 캡처 3프레임(`ag10_captures/`) 육안 검수 후 모바일 시인성 보정(`CellSizeScale 0.90→1.28`), 임시 캡처 스크립트 삭제, 최종 Unity EditMode 5개 스위트 `ag10_final_editmode.xml` **50/50 통과**(`WeaponBreakVfxTests` 5/5·`DisarmTests` 5/5·`WeaponSystemTests` 17/17·`StarAbsorbingTomeVfxTests` 2/2·`FrameRatePerformanceOptimizationTests` 21/21, 실패 0·스킵 0), `git diff --check` 경고 0·`.meta` 누락 0. **미검증**: Android/Windows 실기기 전투 연출·온라인 실서버 PvP·앱 재빌드/배포, 미커밋 |
| `CDX-20261227-08` | Codex | 상점 개선 커밋 분리 및 카드팩 개봉 씬 읽기 전용 검토 | 상점 클라이언트·서버·에셋·검사·문서, PROGRESS.md | `main` / `C:\Project_333` | 상점 fce7fc4f 커밋·개봉 화면 검토 완료, 예약 해제. 검증 사본 TestResults/cdx2708-review.md 참고. |
| `CDX-20261227-07` | Codex | 상점 7단계 통합 점검 및 결함 수정·격리 검증 | Shop·Ads 클라이언트, 관련 테스트·상점 문서, PROGRESS.md | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**. 6단계 후 통합 QA. 미확정 구매 중 개봉 버튼 잠금 일치, 자동 갱신 성공 시 이전 로딩 오류만 해제, 구매·광고 안내 한영 전환, 첫 UI 갱신 전 광고 시청 추적 및 0장 지급 오표시 수정. 196×65 헤더·상품 디자인·서버 정책 유지. `docs/shop_pixel_ui.md` 현행화. `C:\After333Validation\TestResults`에서 `cdx2707before.xml` 4건 재현 → `cdx2707after.xml` 관련 10개 스위트 112/112 통과, `cdx2707ui.xml` 모의 화면 1/1(한·영 4:3/16:9/20:9 및 100개 주문, `cdx2707-3/6/7.png`). 변경 범위 diff·meta·동기화 확인. 기존 Shop_VSlice.unity 공백 경고 40건 유지. **미검증** 실기기·실광고·운영 결제. 미커밋·미배포 |
| `CDX-20261227-06` | Codex | 새 대화 기본 토큰 절약 규칙 추가 및 용량 검증 | `AGENTS.md`, `PROGRESS.md` | `main` / `C:\Project_333` | 문서 완료·예약 해제. UTF-8 23979 bytes, diff 검사 통과. 문서 변경으로 Unity 검증 생략. |
| `AG-20261227-09` | Google Antigravity | 신규 중립 커먼 마법 카드 **무장 해제(`Disarm`)** 추가(골드 2, 상대 마스터 단일 대상, 상대방의 무기를 파괴, 강화 불가, 드래프트 On·보상 Off): Domain Rules·`cards.json`·ScriptableObject/카탈로그·Validator·`SpellService`/`SpellCardUseRules`·입력/AI/전투로그/서버 `.csproj`·`cards_{ko,en}.json`·테스트·문서 일괄 반영 및 격리 검증 | `Runtime/Domain/Cards/`(새 `DisarmRules.cs` + `.meta`), `Resources/Project333/Data/cards.json`, `Resources/Project333/Localization/cards_{ko,en}.json`, `ScriptableObjects/StarterTen/`(새 `Cards/Disarm.asset` + `.meta`, `StarterTenCardCatalog.asset`), `Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Runtime/Application/Services/`(`SpellCardUseRules.cs`, `SpellService.cs`, `AiActionGenerator.cs`, `AiMulliganPolicy.cs`), `Runtime/Presentation/Battle/BattlePlayerInputController.cs`, `Tests/EditMode/`(새 `DisarmTests.cs` + `.meta`, `CardAdjacentUiLocalizationTests.cs`, `CardLocalizedFacePilotTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`), `docs/card_catalog.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). 사용자 제공 `CardArtwork/Disarm.png`·`.meta` 보존. `DisarmRules`(중립 커먼 `ScriptedSpell`, 골드 2, `effectId: "disarm"`, 무기를 장착한 생존 상대 마스터 단일 대상 지정, 강화 불가·드래프트 On·보상 Off), `SpellService` 즉시 무기 파괴(`BreakEquippedWeapon` + `BattleWeaponEventKind.Broken` 기록으로 전투 로그·마스터 능력치/공격 유형/외형 자동 원복), `SpellCardUseRules`·`BattlePlayerInputController` 대상 지정, `AiActionGenerator`·`AiMulliganPolicy` AI 대응, `CardDatabaseValidator` 검증 규칙, `Disarm.asset`·`StarterTenCardCatalog.asset`·`cards.json`·`cards_{ko,en}.json`(`무장 해제`/`Disarm`)·`docs/card_catalog.md` 일괄 반영. **격리 검증**: `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS; 격리 사본(`C:\After333Validation`) 21파일(`.meta` 3/3 + 아트 포함) SHA-256 일치, Unity EditMode 8개 스위트 `ag2709_disarm_verify.xml` **205/205 통과**(`DisarmTests` 5/5·`AcidSlimeTests` 5/5·`WeaponSystemTests` 17/17·`CardDatabaseValidatorTests` 84/84·`CardLocalizedFacePilotTests` 15/15·`CardAdjacentUiLocalizationTests` 6/6·`OwnedCardsUpgradeTableDataTests` 30/30·`AiPhaseOneOverhaulTests` 43/43, 실패 0·스킵 0), `git diff --check` 경고 0. **미검증**: Play Mode 수동 플레이·실기기·실서버 PvP/운영 배포, 미커밋 |
| `AG-20261227-09` | Google Antigravity | 사용자 확정 신규 판타지 커먼 유닛 `산성 슬라임` (`AcidSlime`, 마나 3, 10/10, 근거리/물리, 무종족, 표준 강화, `출정: 상대방의 무기를 파괴한다.`) 등록, 8×8 픽셀 5모션 스프라이트·애니메이션·컨트롤러·`BoardVisuals`·`BodyBounds`·`cards.json`·한/영 현지화·서버 전투기록(`WeaponBroken`)·문서·회귀 테스트 추가 및 격리 검증 | `Runtime/Domain/Cards/`(새 `AcidSlimeRules.cs` + `.meta`, `DeployRules.cs`), `Runtime/Application/Services/DeployEffectService.cs`, `Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`, `Assets/Unit/AcidSlime/*`, `Resources/Project333/{BoardVisuals/AcidSlime.asset,Data/cards.json,Localization/cards_{ko,en}.json,StatusEffects/BodyBounds.asset}`, `ScriptableObjects/StarterTen/{Cards/AcidSlime.asset,StarterTenCardCatalog.asset}`, `Tools/Art/PixelStyle/Characters/AcidSlime/acid_slime_sprites.py`, `Tests/EditMode/`(새 `AcidSlimeTests.cs` + `.meta`, 관련 카운트/화이트리스트 테스트), `docs/{card_catalog,special_effects}.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). 신규 카드 `AcidSlime`(`산성 슬라임`, 판타지/커먼/유닛, 마나 3, 10/10, 근거리/물리, 방어 0/0, 이동 가능, 무종족, 표준 누적 강화 Lv.1~3 `+1/+2/+3`→Lv.3 `16/16`, 드래프트·보상 On) 및 `DeployEffectKind.DestroyOpponentWeapon` 구현(대상 선택 없이 손패 소환 시 상대 마스터 장착 무기 파괴 및 `BattleWeaponEventKind.Broken` 기록, `BattleSession` `cardPlayedEvent` 무기 파괴 전투기록 연동, 기존 `CardArtwork/AcidSlime.png`·`.meta` 보존). 8×8 픽셀 5모션(`Idle`·`Run`·`Attack`·`BeAttacked`·`Death`)·`AcidSlime.controller`·`BoardVisuals/AcidSlime.asset`·`BodyBounds.asset`(20프레임×2키=40항목)·한/영 `cards_{ko,en}.json`·카탈로그·검증기·문서 동기화 완료. **격리 검증**: `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS; 격리 사본(`C:\After333Validation`) Unity EditMode 13개 스위트 `ag2709_acid_slime.xml` 340/341(신규 테스트의 `TrapReturn` 트리거 수정) → `ag2709_acid_slime_v2.xml` `AcidSlimeTests` 5/5 포함 **총 341/341 통과**(실패 0·스킵 0; `CardDatabaseValidatorTests`·`CardUpgradeRulesTests`·`UnitRaceTests`·`OwnedCardsUpgradeTableDataTests`·`CardBoardVisualAssetTests`·`CardAdjacentUiLocalizationTests`·`CardLocalizedFacePilotTests`·`StunFreezeVfxAssetTests`·`OccupantGroundShadowTests`·`RewardCardEligibilityTests`·`AssassinTests`·`WeaponSystemTests`·`AcidSlimeTests`), `git diff --check` 경고 0, 신규 `.meta` 누락 0. **미검증**: Unity Editor Play Mode·실기기 전투 확인·운영 서버 재배포·클라이언트 재빌드, 미커밋 |
| `AG-20261227-08` | Google Antigravity | 사용자 요청 상점 `카드팩 개봉` 버튼 폭 축소(`250→196px`) 및 아이콘–텍스트 간격 축소·중앙 정렬(`HorizontalLayoutGroup` + `PackCountBadge.ignoreLayout`), 격리 검증 및 GPU 캡처 | `Runtime/Presentation/Shop/`(`ShopSceneController.cs`, `ShopSceneController.VisualTheme.cs`, `ShopSceneController.Order.cs`), `Tests/EditMode/ShopEditableLayoutTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). `ShopSceneController.EnsureOpenCardPacksButton`에서 `OpenCardPacksButton` 가로 폭을 `250→196px`로 축소(우측 기준 `-130` 및 배지 `(-4,2)` 유지), `StyleOpenCardPacksButton`에 `HorizontalLayoutGroup`(`spacing=7f`, `MiddleCenter`, `childControlWidth/Height=true`) 및 `PackButtonIcon` `26×36`·라벨 `fontSize=23` 중앙 묶음 정렬 적용, `RefreshPackBadge`에 `LayoutElement.ignoreLayout=true` 및 `48×28` 적용. **격리 검증**: `C:\After333Validation` 4파일 SHA-256 일치, EditMode 5개 스위트 `ag2708_verify.xml` **69/69 통과**(`ShopEditableLayoutTests` 8/8·`ShopCardPackIntegrationTests` 23/23·`ShopStep6AnimationTests` 6/6·`CardPackOpeningSceneTests` 11/11·`AccountWalletViewTests` 21/21, 실패 0·스킵 0), 1920×1080 한·영 GPU 캡처 2종(`ag2708_captures/`) 육안 확인 완료, 임시 캡처 스크립트 삭제, `git diff --check` 경고 0. **미검증**: 실기기·배포, 미커밋 |
| `CDX-20261227-05` | Codex | 요일 던전 입장 요청 ID 보존·인증 복구 및 상점 헤더 배치 수정과 회귀 검증 | `DailyDungeonClient.cs`, `DraftSceneController.DailyDungeon.cs`·`Lobby.cs`, `ShopSceneController.cs`·`Order.cs`, `DailyDungeonQaRecoveryTests.cs`, `CardPackOpeningSceneTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). 입장 408·429·5xx·인증 실패 시 동일 RequestId 유지, 확정 거절·성공 시 정리. 결과 조회 401·403 시 대기 중인 전투를 유지하고 실제 재시도 버튼·동일 계정 인증 복구를 통해 재조회. AG-05/07 연출 및 아트를 유지하면서 개봉 버튼 x=-130 복원, 4:3 설정 버튼과 겹치던 배지를 버튼 우측 안쪽에 정렬. `C:\After333Validation\TestResults`에서 캡처 후 남은 영어 설정을 한국어로 복원하고 이전 위치를 강제하던 임시 검사를 실측으로 변경. `cdx2705c.xml` 554/554(임시 재현 9 포함), 별도 `cdx2705bui.xml` 1/1 및 1440·1920·2400×1080 GPU 캡처. 변경 범위 diff·meta 확인, 기존 `Shop_VSlice.unity` 공백 40건 유지. **미검증** 실기기·실계정·운영 서버. |
| `AG-20261227-07` | Google Antigravity | 상점 상단 `카드팩 개봉` 버튼(`OpenCardPacksButton`) 및 미개봉 배지(`PackCountBadge`)를 상점 호두나무·황동(`Merchant*`) 테마에 맞게 픽셀 아트 9슬라이스(`MerchantPackOpen.png`·`MerchantBadge.png`) + 미니 카드팩 아이콘으로 개선 및 격리 검증·GPU 캡처 | `Resources/Project333/UI/Shop/`(새 `MerchantPackOpen.png`·`MerchantBadge.png` + `.meta`), `Runtime/Presentation/Shop/`(`ShopSceneController.VisualTheme.cs`, `ShopSceneController.cs`, `ShopSceneController.Order.cs`), `Tests/EditMode/ShopEditableLayoutTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). `MerchantBuy`와 동일한 2× 픽셀 격자·모따기 황동 외곽선 규격으로 전용 9슬라이스 버튼 `MerchantPackOpen.png`(`320×100`, `border 22,22,22,22`, 로열 사파이어 바탕·모서리 황동 리벳) 및 미개봉 수량 씰 `MerchantBadge.png`(`96×56`, `border 16,12,16,12`, 앤틱 골드 테두리·가넷 크림슨 채움, 모두 `FilterMode.Point`·RGBA32) 제작. `ShopSceneController.VisualTheme.StyleOpenCardPacksButton`에서 버튼 좌측 미니 카드팩 아이콘(`PackButtonIcon`, `ShopProduct_CardPack`+픽셀 그림자)·우측 라벨 그림자·비활성 톤 동기화를 적용하고, `RefreshPackBadge`에서 `MerchantBadge` 씰을 버튼 우상단 모서리(`52×30`, `(-10,-2)`)에 배치(기존 크기 `250×65`·위치 `-150,0`·`PackCountBadge`/`Count` 구조·`Shop_VSlice.unity` 무변경 유지). **격리 검증**: `C:\After333Validation` 8파일(`.meta` 2/2 포함) SHA-256 일치, EditMode 5개 스위트 `ag2707_verify.xml` **63/63 통과**(`ShopEditableLayoutTests` 8/8·`ShopCardPackIntegrationTests` 23/23·`ShopStep6AnimationTests` 6/6·`AccountWalletViewTests` 21/21·`UiLocalizationPhase2Tests` 5/5, 실패 0·스킵 0), 16:9(한/영 12팩)·4:3(0팩 숨김)·20:9(99팩) 실제 GPU 캡처 4종(`ag2707_captures/`) 육안 확인 완료, 임시 캡처 스크립트 삭제, `git diff --check` 경고 0. **미검증**: 실기기 터치/시인성·배포, 미커밋 |
| `AG-20261227-06` | Google Antigravity | 사용자 요청 UI 2건 수정: (1) 요일 던전 오늘의 덱 빈 상태 3장 부채꼴 카드 뒷면을 현행 `OpponentCardBack2`로 교체, (2) 상점 3종 가격행(`PriceRow`) 골드 아이콘·숫자 간격 불일치 수정(`HorizontalLayoutGroup.childControlWidth/Height=true`·충돌 `ContentSizeFitter` 제거·앵커 정규화) 및 회귀/GPU 캡처 검증 | `Runtime/Presentation/Draft/DraftSceneController.DailyView.cs`, `Runtime/Presentation/Shop/ShopSceneController.VisualTheme.cs`, `Tests/EditMode/`(`DailyDungeonQaRecoveryTests.cs`, `ShopEditableLayoutTests.cs`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). (1) `DraftSceneController.DailyView.BuildDailyRoom`에서 `OpponentCardBack` 대신 현행 픽셀 카드 뒷면 `OpponentCardBack2`(폴백 유지)를 로드하고 원본 비율(`148×206`)에 맞춤. (2) `ShopSceneController.VisualTheme`에 `NormalizePriceRowLayout`을 추가해 `BindV4VisualReferences`·`EnsurePriceRow` 모두에서 `PriceRow`의 `HorizontalLayoutGroup`을 `childControlWidth/Height=true`로 설정하고 충돌하던 자식 `ContentSizeFitter` 즉시 비활성·제거 및 앵커 `(0.5,0.5)` 정규화로 첫 프레임부터 `3`·`33`·`50` 간격을 정확히 통일. **격리 검증**: `C:\After333Validation` 4파일 SHA-256 일치, EditMode 6개 스위트 `ag2706_verify.xml` **60/60 통과**(실패 0·스킵 0), 1920×1080 GPU 캡처 2종(`ag2706_captures/`) 육안·픽셀 검증 완료(티켓 `3`·카드팩 `33`·별의 조각 `50` 첫 프레임 간격 모두 **13px 동일**, 요일 던전 빈 덱 3장 `OpponentCardBack2` 확인), 임시 캡처 스크립트 삭제, `git diff --check` 경고 0. **미검증**: 실기기·Unity Editor 비플레이 씬 뷰(저장 씬 `Shop_VSlice.unity`는 무변경 유지)·배포, 미커밋 |
| `CDX-20261227-04` | Codex | 요일 던전 4단계 최종 검토·계정 및 공통 오류·상점 헤더 검증, 상점 6단계 인계 갱신 | Accounts, Draft, 관련 EditMode 검증, docs/shop_gemini_step_6.md, PROGRESS | main / C:\Project_333 | 최종 검토 완료·예약 해제. 런타임·저장 씬 변경 없음. docs/shop_gemini_step_6.md를 현행 Merchant 3종 유지·상점 광원·지급 확정 연출 기준으로 갱신. 격리 Unity review2704.xml 526/527(기존 상점 헤더 단일 실패). 계정 교체·오래된 응답·네 클라이언트의 대표 camel/Pascal 오류 처리 통과. 추가 검사 review2704ui.xml 6/9(중복 검사 포함). **후속 수정 필요** 요일 던전 408·429에서 입장 RequestId 재발급, 결과 401에서 재시도 버튼 숨김(기존 검사는 메서드 직접 호출), 상점 저장 씬·테스트 우측 여백 130과 런타임 150 불일치(격리 130 재배치 통과). C:/After333Validation/TestResults/CdxFinalDailyReview.cs에 임시 검사 보관. 실기기·운영 통신 미검증. 범위 diff --check 정상, 기존 Shop_VSlice.unity 공백 40건 별도. 미커밋·미배포. |
| `AG-20261227-05` | Google Antigravity | 상점 개선 6단계(`docs/shop_gemini_step_6.md`): (1) `ShopBackgroundLights` 등불·촛불 개별 위상/속도 은은한 일렁임, (2) 티켓·일반팩·별의 조각·광고 보상 서버 확정 시점 전용 포물선 획득 연출(최대 3개 시차·`+N` 1회·상단 실제 중심 도착 강조·원복, 중복/실패/복원/계정전환/튜토리얼 차단, 0-GC 풀·정리), (3) `CDX-20261227-02` 디자인·`Shop_VSlice.unity`·서버/요일 던전 무변경 유지 및 격리 검증·GPU 캡처 | `Runtime/Presentation/AccountWalletView.cs`, `Runtime/Presentation/Shop/`(새 `ShopSceneController.Animations.cs` + `.meta`, `ShopSceneController.cs`, `ShopSceneController.Stardust.cs`), `Runtime/Presentation/Ads/RewardedTicketController.cs`, `Runtime/Application/Accounts/ServerRunClient.cs`, `Tests/EditMode/`(새 `ShopStep6AnimationTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). `CDX-20261227-02` 디자인(`MerchantPanel`·`MerchantBuy`·`MerchantAd`·황동 구분선·9슬라이스·아트)·`Shop_VSlice.unity`·생성기·요일 던전·서버/DB/경제 규칙 전량 보존. **(1) 배경 광원**: `ShopSceneController.Animations.cs`에서 `BackgroundLightsImage`의 `ShopBackgroundLights` (`640×360`) 텍스처 5개 광원 구역(좌측 벽 등불·좌측 벽걸이 촛대·좌측 카운터 촛불·우측 안쪽 촛대·우측 벽 촛대)을 독립 위상/속도의 UV 슬라이스 `RawImage`로 은은하게 일렁이게 구현(배경 고정, 공유 머티리얼 무변경, `raycastTarget=false`, 아트 누락 안전). **(2) 서버 확정 보상 획득 연출**: 티켓(`PurchaseTickets` `ApplyPurchaseTicketResponse` 이후)·일반 카드팩(`PurchasePacks` `IsInventoryPurchase` 분기 전용, 구형 즉시 개봉 영수증 제외)·별의 조각(`PurchaseStardust` `ApplyPurchaseStardustResponse` 이후)·광고 보상(`RewardedTicketController` 이번 상점 방문 표시 `attemptId`·계정·세션·서버 일치 및 `granted` + `RewardTicketCount>0` 시점 전용, 이전 방문 복원 제외)에서 `EndRequest` 이후에만 포물선 비행 연출 실행(`TicketArtwork→TicketIcon`, `CardPackArtwork→GeneralPackIcon`, `StardustArtwork→StardustIcon`, `RewardedArtwork→TicketIcon`). `GetWorldCorners` 기반 크로스 캔버스 실제 시각 중심 계산, 1개=1아이콘 / 복수=최대 3개 시차 + 실제 수량 `+N` 1회 표기(골드 미비행), `PurchaseDialog`/설정/카드팩 개봉창 아래 레이어, 도착 시 짧은 확대 강조 후 `Vector3.one` 원복, 동일 요청/시도 ID 중복 방지, 빠른 연속 구매·씬 이탈·`OnDisable`/`OnDestroy`·계정/세션/서버 전환 정리, 튜토리얼 차단, 12/4/3 고정 풀(60프레임 0-GC 확인). 보조 수정: `AccountWalletView` 읽기 전용 `TicketIcon`/`StardustIcon` 속성 추가, `ServerRunClient` `PurchaseTicketResponse`/`PurchaseStardustResponse.ResolvedRequestId` PascalCase 우선 보정. **격리 검증**: `PvpServer` Release 빌드 오류 0; 격리 사본(`C:\After333Validation`) Unity EditMode 10개 스위트 `ag2705_step6_regression.xml` **107/108 통과**(`ShopStep6AnimationTests` 6/6·`ShopCardPackIntegrationTests` 23/23·`ShopEditableLayoutTests` 6/6·`AccountWalletViewTests` 21/21·`RewardedTicketStatusTests` 11/11·`RewardedAdServiceRegistryTests` 2/2·`TutorialRuntimeIsolationTests` 7/7·`ShopCardPackRevealViewTests` 16/16·`UiLocalizationPhase2Tests` 5/5·`CardPackOpeningSceneTests` 10/11 — 유일한 1건 실패는 `docs/shop_gemini_step_6.md` §4 및 `CDX-20261227-04`에 기록된 기존 무관 실패 `ShopScene_WalletStaysLeftOfOpenCardPacksButton_EvenAfterHeaderLayoutUpdate` 830f vs 810f, 신규 실패 0); 16:9(`1920×1080`)·4:3(`1440×1080`)·20:9(`2400×1080`) 한·영 광원 비교·티켓/팩5/별의 조각100/광고 비행·도착 강조·원복 실제 GPU 캡처 12종(`C:\After333Validation\TestResults\ag2705_captures\`) 육안 검수 완료, 임시 캡처 스크립트 삭제, 9파일(`.meta` 2/2 포함) SHA-256 사본 일치·수정 파일 `git diff --check` 경고 0(기존 `Assets/Shop_VSlice.unity` 공백 경고 별도). **미검증**: Android/Windows 실기기 터치·60fps/발열, 실광고 SDK 재생/거절, 실서버 결제/운영 배포, 미커밋 |
| `AG-20261227-04` | Google Antigravity | 사용자 요청 요일 던전 표시 정리: 오늘 직전 전투 승리/패배 행 비표시(전날 자정 경과·지연 확인·취소 환급 안내는 유지, 승리 보상 비행 연출은 해당 승리 슬롯에서 출발) 및 무승부 저울 아이콘을 `Win`/`Loss`와 동일한 `27×13` 회색 `DRAW` 픽셀 배지로 교체 | `Runtime/Presentation/Draft/`(`LobbyArt.cs`, `DraftSceneController.DailyView.cs`, `DraftSceneController.DailyAtmosphere.cs`), `Tests/EditMode/`(`DailyDungeonClientTests.cs`, `DailyDungeonQaRecoveryTests.cs`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). `LobbyArt.Icon(Mark.Scale)`를 은회색 테두리/글자(`#CCD4DB`)·어두운 슬레이트 채움(`#333840`) `27×13` `DRAW` 픽셀 배지로 교체, `DailyView.RenderDailyResult`에서 오늘의 일반 승/무/패 직전 전투 행을 비표시하고 `StartDailyFlight`가 승리 슬롯(`_gates`)에서 보상 아이콘을 날리도록 보완. 격리 사본(`C:\After333Validation`) Unity EditMode 5개 스위트 `ag2704_verify.xml` **81/81 통과**(실패 0·스킵 0), 1920×1080 한·1440×1080 영 GPU 캡처 2종(`ag2704_captures/`) 육안 확인 완료, 임시 캡처 스크립트 삭제, 5파일 SHA-256 일치·`git diff --check` 경고 0. 미검증: 실기기·배포, 미커밋 |
| `AG-20261227-03` | Google Antigravity | 요일 던전 개선(`CDX-20261227-03`) 후속 QA 1~3단계(`docs/daily_dungeon_gemini_qa.md`): (1) 통신·상태 복구·KST 자정 경계 검증 및 재실행 가능 테스트, (2) 한·영 4:3/16:9/19.5:9 화면·조작·타 모드 비노출 점검, (3) 재현된 결함 최소 범위 수정·회귀 검증·Codex 최종 검토 보고 | `Runtime/Application/Accounts/`(`AccountSessionState.cs`, `ServerRunClient.cs`), `Runtime/Presentation/Draft/`(`DraftSceneController.DailyDungeon.cs`, `DraftSceneController.Lobby.cs`, `DraftSceneController.DailyView.cs`, `DraftSceneController.DailyAtmosphere.cs`), `Tests/EditMode/`(새 `DailyDungeonQaRecoveryTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). 기존 미커밋 변경·Codex 디자인/확정 결정(금지 UI 미추가·일반 카드 길게 누르기 유지·3개 입구/Win·Loss·무승부 공유·노란 별의 조각)·보관 자료(`daily2703.xml`·`daily27-0~7.png`·`CdxDungeonReview.cs`) 전량 보존, 서버/DB 스키마 무변경. **재현 및 최소 수정 9건**: (1) `AccountSessionState.ApplyOwnedCardCollection`의 불필요한 `UnopenedPackInventory.Clear()` 제거 및 `ApplyGoogleAuthResponse` 계정 변경 시 인벤토리·강화 레벨 초기화 추가 — `/me` 응답이 `ApplyPackInventory` 직후 미개봉 팩을 0으로 지워 카드팩 개봉 복귀·카드 던전 승리 후 헤더 일반팩 수량과 개봉 배지가 0으로 덮이던 실결함 수정; (2) `ServerRunClient.cs` `ApiErrorEnvelope.ResolvedError`가 Unity `JsonUtility`의 non-null 빈 `Error` 객체 때문에 ASP.NET Core camelCase `{"error":{"code":...}}`를 전부 무시하던 실결함 수정(`ai_challenge_not_found` 영구 입력 잠금·자정 `daily_dungeon_day_changed` 미감지·`daily_dungeon_limit` 키 미정리 해소); (3) `DraftSceneController.DailyDungeon.cs`에 `_dailyAccountId`·`SyncDailyAccountScope()` 추가해 동일 KST 날짜 계정 교체 시 이전 계정의 `_lastDailyReceipt` 결과/보상 노출 차단; (4) `UpdateDailyDungeonMode`/`ApplyDailyStatus`/`ExpireDailyDeck` 자정 경계 미전환 응답 시 5초 백오프(`_nextDayBoundaryCheckAt`) 적용해 15프레임 15회 고속 재시도 루프 차단; (5) `RefreshDailyStatusAsync`/`ShowDailyError`/`ShowPendingDailyResultAsync` 오류 시 `_dailyMessage` 초기화 및 `DraftSceneController.Lobby.cs` `RefreshLobby` 상태 초기화 조건을 `modeChanged`로 보정해 네트워크/재화 오류와 `다시 시도` 버튼이 갱신 또는 한·영 전환 시 사라지던 버그 수정; (6) `RetryLobby`에 `_readingReceipt` 가드와 `_receiptDelay=2f` 복원 추가, `ShowPendingDailyResultAsync`의 완료된 비요일 영수증 정리로 영구 잠금 차단; (7) 진행 중(`active`) 전투 소멸 시 `_walletDue=true` 설정으로 재화(`/me`) 동기화 및 `reserved` 재진입 시 `AcknowledgePendingAttempt()`로 잔존 시작 요청 키 정리; (8) `LoadDailyDeckBuildingAsync`에서 덱 빌딩 네트워크 오류 재시도 중 KST 자정을 넘기면 미완성 전날 덱을 조용히 폐기하지 않고 `ShowDayReset()` 표시; (9) `DailyView.cs` `RenderDailyResult`에서 `note!=null`(지연/취소 안내) 시 `_lastBattle` 폭 확장(`0.055..0.945`) 및 `_statusText.alignment=MiddleLeft` 정렬, `DailyAtmosphere.cs` `StartDailyFlight` 비활성 코루틴 가드. **격리 검증**: `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS; 격리 PostgreSQL `RunIsolatedRunAuthorityChecks.ps1 -GoldDungeonOnly` 31/31 그룹 PASS(결과 아티팩트 `AppData\Local\Temp\after333-run-authority-check-a2d8c7908810450db5d7417dee15f388`); 격리 사본(`C:\After333Validation`) Unity EditMode 1차 재현 `ag2703_repro.xml`(결함 8건 재현) → 수정 후 `ag2703_qa_11.xml` 11/11 PASS → 최종 33개 스위트 `ag2703_daily_qa_final.xml`(Codex 기준 21개 프로덕션 스위트 + `DailyDungeonQaRecoveryTests` 11건 + 계정·격리·다국어·상점 연동) **444/444 통과**(실패 0·스킵 0). 4:3(`1440×1080`)·16:9(`1920×1080`)·19.5:9(`2340×1080`) 한·영 빈 덱/일부/완성/복귀/소진/규칙/네트워크 오류/지연·취소/일반 드래프트·덱 빌딩 격리·자정 초기화 GPU 캡처 15종(`C:\After333Validation\TestResults\ag2703_captures\`) 육안 확인 완료, 임시 캡처 스크립트 삭제. 별도 확장 32개 스위트 실행(`ag2703_full_editmode.xml` 389/390)에서 본 작업 무관 기존 상점 테스트 1건(`CardPackOpeningSceneTests.ShopScene_WalletStaysLeftOfOpenCardPacksButton_EvenAfterHeaderLayoutUpdate`, 830f vs 810f) 확인되어 Codex 검토 항목으로 분리 기록. 8파일 SHA-256 사본 일치(불일치 0)·`.meta` 누락 0·수정 파일 `git diff --check` 경고 0(기존 `Assets/Shop_VSlice.unity` YAML 공백 경고 40건 별도). **미검증**: 연결된 Android 기기 없음(`adb devices` 0대)·클라이언트 빌드/설치는 사용자 담당이므로 실기기 터치·백그라운드 복귀·안전 영역(노치)·발열/프레임, 실서버 실전 통신/자정 경과 및 운영 배포 미검증, 미커밋 |
| `CDX-20261227-03` | Codex | 요일 던전 준비·결과·상태 복구·주간 일정·아트 개선 | DailyDungeon, Draft, Accounts, UI, tests, docs | main / C:\Project_333 | 소스 완료·격리 검증, 예약 해제. 요일 던전 헤더·주간표·덱·입구 3개와 전투 이력·결과·보상 이동·규칙·일일 완료, 석조 입구 및 요일 조명, 자정·재개·지연/재접속 처리. 서버 Week/History/IsDraw/DungeonDay 추가, 스키마 변경 없음. Release 서버 빌드·격리 DB 31개 그룹·AiChecks opening-gold-only 통과. 격리 Unity daily2703.xml 228/228(임시 1 포함), 모의 상태 GPU 캡처 8장 및 임시 검사 C:/After333Validation/TestResults에 보관. 관련 15파일 해시·메타, 범위 diff --check 정상. 기존 Shop_VSlice.unity 공백 40건 별도. 실기기·실통신 지연/재접속과 장시간 성능 미검증, 후속 Gemini 검증 지시서 docs/daily_dungeon_gemini_qa.md. 미커밋·미배포. |
| `CDX-20261227-02` | Codex | 상점 상품 패널·구매 및 광고 버튼 디자인 재작업 | UI/Shop/Merchant*, ShopSceneController.VisualTheme, ShopVisualBuilder, Shop_VSlice, ShopEditableLayoutTests, PROGRESS | main / C:\Project_333 | 소스 완료·격리 검증, 예약 해제. 상점 4종에 호두나무 패널·황동 구분선, 청록 구매·녹색 광고 버튼 9슬라이스를 저장 씬 및 생성기에 적용. 상품 그림·수량 창·헤더·결제 로직 유지. docs/shop_gemini_step_6.md 디자인 유지 지시 갱신. 격리 Unity merchant.xml 100/100 통과, 1920·1440·2340×1080 GPU 캡처 6종, 한·영 및 비활성 화면 확인. 10파일 해시·메타 확인, 기존 씬 YAML 공백 경고 있음. 실기기·실결제·광고 및 별도 6단계 구현은 미검증, 미커밋·미배포. |
| `AG-20261227-02` | Google Antigravity | 상점 개선 **6단계(배경 등불·촛불 은은한 일렁임, 구매 성공·광고 보상 확정 시 상품→상단 재화 아이콘 포물선 이동·복수 구매 최대 3개 시차 및 `+N` 1회 표기·도착 아이콘 짧은 강조 및 원복, 중복/실패/복원/튜토리얼 차단, 0-GC 풀·이탈 정리)** 구현 및 격리 검증(`docs/shop_gemini_step_6.md` 준수, 요일 던전·서버·DB·가격·5단계 동작 무변경) | `Runtime/Presentation/AccountWalletView.cs`, `Runtime/Presentation/Shop/`(새 `ShopSceneController.Animations.cs` + `.meta`, `ShopSceneController.cs`, `ShopSceneController.Stardust.cs`), `Runtime/Presentation/Ads/RewardedTicketController.cs`, `Tests/EditMode/`(새 `ShopStep6AnimationTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **사용자 확인으로 예약 해제, 6단계 완료 여부 미확인** — 명세 및 `CDX-20261227-01` 5단계 코드 확인 완료, 6단계 배경 광원·보상 획득 연출 구현 착수 |
| `CDX-20261227-01` | Codex | 상점 3~4단계 확인, 5단계 수량 선택·일반 팩 재화 및 개봉 배지·검증 | Shop, AccountWalletView, UI JSON, Tests, PROGRESS | main / C:\Project_333 | 소스 완료·격리 검증, 예약 해제. 3~4단계 상품/광고/배경 확인. 5단계 3종 구매창(수량 ±·최대, 단가·총액·잔액, 제출 전 재검증, 취소/뒤로), 일반 팩만 재화·구매 결과에 표시, 개봉 배지 전체 수량(0 숨김), 한영 및 튜토리얼 분리. 격리 Unity order5b.xml 99/99, 임시 GPU 캡처 6종(1920·2340·1440×1080), 4:3 배지·8자리 골드 간격 보정 후 재확인. 5단계 diff 검사 및 .meta 이상 없음. 기존 Shop_VSlice.unity 직렬화 공백 유지. 실기기·실서버 구매·실광고 미검증, 미커밋·미배포. Gemini 6단계는 docs/shop_gemini_step_6.md 참조. |
| `AG-20261227-01` | Google Antigravity | 상점 개선 **3단계(A안 분위기 기반 상점 전용 배경·분리 광원 레이어·4종 상품 전용 픽셀 아트)** 및 **4단계(심플한 차콜 상품 패널·버튼·골드 아이콘+서버 단가·색상 등급 확률·광고 잔여 횟수/미확인 `–/–`·불필요 문구 제거·한/영 다국어)** 구현 및 격리 검증(`docs/shop_gemini_steps_3_4.md` 준수, 5~6단계 범위 제외, 공용 원본 아이콘·기존 미커밋 변경 전량 보존) | `Resources/Project333/UI/Shop/`(새 `ShopBackground.png`·`ShopBackgroundLights.png`·`ShopProduct_{Ticket,CardPack,Stardust,RewardedAd}.png`·`ShopPanelFlat.png`·`ShopButtonFlat.png` + `.meta` 8건), `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/Shop/`(새 `ShopSceneController.VisualTheme.cs` + `.meta`, `ShopSceneController.cs`, `ShopSceneController.Stardust.cs`, `ShopSceneController.TutorialPractice.cs`), `Runtime/Presentation/Ads/RewardedTicketController.cs`, `Editor/`(`Project333ShopVisualBuilder.cs`, `Project333ShopSceneBuilder.cs`), `Assets/Shop_VSlice.unity`, `Tests/EditMode/`(`ShopEditableLayoutTests.cs`, `ShopCardPackIntegrationTests.cs`, `UiLocalizationPhase2Tests.cs`, `AccountWalletViewTests.cs`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-27). 기존 미커밋 변경(`CDX-20261226-01~03`·`AG-20261226-08~14`) 및 공용 원본 아이콘(`ServerTicketIcon128`·`ServerGoldIcon128`·`StardustIcon128`·`CardPackStates`)·서버/Accounts/광고 재시도·단건 구매·튜토리얼·뒤로가기·자동 복귀 전량 보존, 5~6단계 미구현. **3단계**: A안 분위기 기반 어두운 목재 상점 배경 `ShopBackground.png`(640×360, 중앙 명암 절제·글자/UI/상품 없음)과 6단계 움직임용 분리 불꽃/광원 `ShopBackgroundLights.png`(정적 표시, `AspectRatioFitter.EnvelopeParent` 16:9 무왜곡), 4종 전용 픽셀 상품 아트(`ShopProduct_Ticket`·`ShopProduct_CardPack`·`ShopProduct_Stardust`·`ShopProduct_RewardedAd`, 모두 256×256 `FilterMode.Point`·여백/시각 크기 통일), 심플 평면 9-slice `ShopPanelFlat.png`·`ShopButtonFlat.png` 제작·임포트. **4단계**: `_shopVisualVersion=4` 업그레이드 및 `Shop_VSlice.unity` 격리 사본 머티리얼라이즈 반영 — 4열 가로 기준선 통일, 반투명 차콜 `#151A21`·얇은 경계 `#414B56`·제목 `#F5EBD5`·본문 `#D0D5DB`·유료 버튼 `#285B61`·광고 버튼 `#365D48`·비활성 `#292F36`(금장·보석·입체 프레임·광택 없음), 상단 `ShopHeading`/`ShopFooter`/대기 문구 `shop.select_product`/광고 `AdPriceText` 제거 및 비어 있을 때 자동 숨김 `ShopStatusBar`, 유료 3종 `PriceRow`(`ServerGoldIcon128`+서버 단가 숫자), 카드팩 5등급 색상 2줄 확률(`CardPackOddsLine1/2`), 광고 잔여 횟수(`RewardedRemainingText`: `7/10`·`0/10`·미확인 `–/–`, 0회 시 `오늘 보상 완료` 비활성 유지), 한·영 `ui_{ko,en}.json` 상점/광고 키 갱신. **5~6단계 인계 참조**: `ShopSceneController` 공개 속성(`PurchaseTicketButton`·`PurchaseCardPackButton`·`PurchaseStardustButton`·`WatchRewardedAdButton`·`OpenCardPacksButton`, `TicketArtworkImage`·`CardPackArtworkImage`·`StardustArtworkImage`·`RewardedArtworkImage`, `BackgroundLightsImage`). **검증**: `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS; 격리 사본(`C:\After333Validation`) Unity EditMode 33개 스위트 1차 `ag15_shop_editmode.xml` 272/273(`AccountWalletViewTests` 좌상단 공통 뒤로가기 분기 보완) → 최종 `ag15_shop_editmode_v2.xml` **273/273 통과**(`ShopEditableLayoutTests` 5/5·`ShopCardPackIntegrationTests` 21/21·`ShopCardPackRevealViewTests` 16/16·`RewardedTicketStatusTests` 11/11·`UiLocalizationPhase2Tests` 5/5[한/영 검증 오류0·경고0]·`CardPackOpeningSceneTests` 11/11·`CommonBackButtonTests` 5/5·`AccountWalletViewTests` 21/21·`BattleAutoReturnTests` 40/40·튜토리얼 전 스위트 포함, 실패0·스킵0); 1차 GPU 검수에서 `TextureImporterSettings` 덮어쓰기 원인 발견·수정 후 4해상도(`1920×1080`·`1280×720`·`2400×1080`·`1440×1080`) 한·영·`7/10`·`–/–`·`0/10`·재화 부족 실제 GPU 렌더 11종 육안 검수 완료; 임시 캡처 도구 삭제, 31파일(`.meta` 9건 포함) SHA-256 일치(불일치 0)·`.meta` 누락 0·공용 원본 무변경·코드/JSON `git diff --check` 경고 0(`Shop_VSlice.unity`는 Unity 기본 YAML 직렬화 공백만 존재). **미검증**: Android/Windows 실기기 화면·터치·Safe Area 노치 실측, 실광고 SDK 재생/거절, 실서버 결제/운영 배포, 미커밋 |
| `CDX-20261226-03` | Codex | 상점 1~2단계 광고 잔여·쿨다운·잠금 및 3종 복수 구매·호환성·검증 | PvpServer, 검사 도구, Accounts, Ads, Shop, Tests, 관련 docs, PROGRESS | main / C:\Project_333 | 소스 완료·격리 검증, 예약 해제. 광고 기본 0초·10회/KST 자정, /me?shop=1, 앱 복귀·재시도·거절 후 잠금 해제. 티켓·별의 조각·일반 팩 1~100개 견적/요청/영수증 검증, 일반 팩 단일 거래·중복 방지와 구서버 단건 제한. UI는 5단계 전까지 단건. 서버 Release 빌드, 임시 PostgreSQL 경제·던전 31그룹, 클라이언트 구매 25·계정 9·광고 15그룹, AiChecks --opening-gold-only, Unity EditMode 66/66(cdx2603shopB.xml), 동기화 해시·.meta·diff 검사 통과. 미검증은 실기기·실광고·운영 환경(배포 시 쿨다운 설정 확인). 미커밋·미배포. 다음 Gemini 3~4단계는 docs/shop_gemini_steps_3_4.md 참조. |
| `AG-20261226-14` | Google Antigravity | Codex 추가 검증 발견 배틀 씬 2종 수정·격리 검증: (1) `ActionDebuffStatusVfx` 스턴 별(`StunOrbitStars`) 타일·화면 경계 보정(소형/일반 기존 위치 유지, 대형·상단 소환물 타일 상단/화면 상단 이탈·인접 타일 침범 방지, Idle 프레임 무떨림·레이아웃 캐싱 유지), (2) `BattleOutcomeBannerView`·`CombatLogTextView` 결과창/상위 객체/컴포넌트 비활성화·파괴 시 전투기록 임시 열람 상태(`IsOutcomeReviewOverrideActive`) 즉시 해제 및 원래 설정 복원(타 인스턴스 비간섭·중복 이벤트/불필요 레이아웃 방지) | `Runtime/Presentation/Battle/`(`ActionDebuffStatusVfx.cs`, `BattleOutcomeBannerView.cs`, `CombatLogTextView.cs`), `Tests/EditMode/`(`StunFreezeVfxPresentationTests.cs`, `BattleOutcomeBannerTests.cs`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). 기존 미커밋 변경·전투 규칙·`Battle_VSlice.unity`·`BodyBounds.asset`·캐릭터 PNG 전량 보존, 상대 손패 반복 배치 최적화 제외. **(1) 스턴 별 경계 보정**: `ActionDebuffStatusVfx`에 `ResolveStunOrbitLayout`·`ResolveStunOrbitLayoutCached`·`ResolveStunBodyRectCached`·`EnsureStunAboveFreeze`를 추가해 기존 픽셀 아트·회전 속도·투명도·고정 크기(`StunWidthOfVisualFrame=0.34f`)와 소형/일반 소환물(고블린 `+14.2px`) 기존 머리 위 위치를 그대로 유지하면서, 실제 표시 별 경계가 자신의 타일 상단(`topMargin` 3%·`4~8px`)·화면(루트 캔버스) 상단·좌우 타일 경계를 넘을 때만 필요한 만큼 보정(대형·빙결+스턴 이그니스·블루/레드 드래곤·오거·마스터·발전소 모두 타일 상단 내 `+5.6px`(1440p `+4.2px`) 확보, 빙결 얼음 결정 앞쪽 정렬, 동일 `Idle` 텍스처 프레임 전환 시 무떨림·무할당 12필드 레이아웃 캐싱). **(2) 결과창 비활성화 시 전투기록 임시 열람 복원**: `BattleOutcomeBannerView.OnDisable()`/`OnDestroy()` 시점에 `isActiveAndEnabled`가 이미 `false`가 되어 `wasAnyReviewing`이 `false`로 계산되던 원인 수정 — 실제 전파 상태를 추적하는 `s_notifiedAnyReviewing` + `ReleaseReviewOwnership()`/`SyncAndNotifyReviewState()`로 단일화하고 소유 인스턴스 확인·중복 이벤트 0·타 인스턴스 비간섭 보장, `CombatLogTextView.SetOutcomeReviewOverride`의 이미 펼침 상태 종료 시 불필요 레이아웃 스킵 및 `LateUpdate` 방어 동기화 추가. **검증**: `PvpServer`·`AiChecks` Release 빌드 경고 0·오류 0 + `AiChecks --opening-gold-only`·`--stun-freeze-only` PASS; 검증 사본(`C:\After333Validation`) Unity 12개 스위트(`BattleOutcomeBannerTests` 7/7·`StunFreezeVfxPresentationTests` 14/14·`StunFreezeVfxAssetTests` 8/8·`StatusDurationDisplayTests` 11/11·`OccupantGroundShadowTests` 5/5·`OccupantStatColorTests` 3/3·`CombatLogCompactRowTests` 17/17·`OpponentHandPresenterTests` 4/4·`FrameRatePerformanceOptimizationTests` 21/21·`BattleInputAndTransitionStabilityTests` 8/8·`OccupantDefenseIconTests` 3/3·`BoardResponsiveLayoutTests` 18/18) 1차 117/119(`BattleOutcomeBannerTests` 스크롤 조회 순서 + 검증 사본 오래된 `BlueDragon/Idle.png` 동기화) → PlayMode 코루틴 람다/부트스트래퍼 격리 보완 후 최종 `ag14_final_regression_v4.xml` **119/119 통과**(실패 0·스킵 0); 5개 해상도(`1440`·`1920`·`2340`·`2400`·`2560×1080`) 수정 전후 GPU 캡처 10종·2× 확대 비교 육안 확인 완료; 임시 캡처 스크립트 삭제, 5개 수정 파일 SHA-256 사본 일치(신규 파일 없음·`.meta` 누락 0), `git diff --check` 경고 0. **미검증**: Android/Windows 실기기 시인성·프레임 체감, 실서버 PvP 실전 전투, 앱 재빌드·배포, 미커밋 |
| `AG-20261226-13` | Google Antigravity | 배틀 씬 Codex 개선안 **17번(소환물 접지 그림자 추가)** 구현·성능 측정·전후/확대/5해상도 GPU 렌더링 검수: `OccupantGroundShadow`(3단계 남청-검정 픽셀 타원·건물 바닥 그림자, `FilterMode.Point`, `sortingOrder=235`, `raycastTarget=false`, 소형/일반/대형/마스터(무기 무관 고정)/비행(`HasActiveFlying` 동적 전환)/건물/특수형 차별화, Idle 프레임 무떨림, 근접 이동·사망 페이드·소생/부활·은신·빈 타일 정리, 유휴 0-write 캐싱) | `Runtime/Presentation/Battle/`(새 `OccupantGroundShadow.cs` + `.meta`, `TileTextView.cs`, `ActionDebuffStatusVfx.cs`), `Tests/EditMode/`(새 `OccupantGroundShadowTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). 기존 사용자·Codex·Antigravity 미커밋 변경, 캐릭터 PNG·클립·`AnimatorController`·`BodyBounds.asset`·`Battle_VSlice.unity`·전투/서버 규칙 전량 보존. `OccupantGroundShadow.cs`로 3단계 동심원 픽셀 타원(`32×12`)·건물 바닥형(`36×12`, `FilterMode.Point`, 투명 배경, 남청-검정 `#070B14`, 100%/72%/42% 단계 음영, `HideFlags.DontSave`, `raycastTarget=false`) 정적 캐싱 스프라이트를 생성하고 `_occupantVisualRoot` 하위 전용 캔버스(`sortingOrder=235`: 타일 바닥 `120` 위 · 타일 화염 `240..243`/소환물 본체 `250`/스탯창 `1150` 아래)로 배치해 근접 공격 이동·AI 좌우 반전·반응형 타일 크기와 자동 동기화. 전 카탈로그 72종 유닛·건물 및 마스터(4종 무기 무관 고정 타원) 차별화 + `HasActiveFlying` 동적 전환(제트팩 부여·침묵 억제) + 바닥 마법진(`MagicAmplificationCircle`) 그림자 제외 + 신규 카드 `BodyBounds` 자동 폴백(`ActionDebuffStatusVfx.TryGetBakedBodyBounds`) + `ClosedDoorTraining`/은신/마왕 부활 대기/사망 페이드 동기화 및 유휴 프레임 0-write 캐싱 적용. **1차 GPU 검수 보완**: 승인 시안 대비 명암 보정(`GroundedUnit 0.42→0.56`, `Building 0.44→0.58`, `Flying 0.25→0.34`, 드래곤 4발 `0.28→0.42`·`cX 0.57`, 탱크 궤도 `cX 0.51`, 광마 `groundY 0.028`) 및 비활성 캔버스 `overrideSorting` 활성화 순서 수정 후 재검증 완료. **성능**: 20소환물 풀 보드 60프레임 `offMs=991.92` vs `onMs=991.83`, `gcOff=0`/`gcOn=0`, `idleShadowWrites=0`; 실제 `Battle_VSlice` `1920×1080` 카메라 렌더 `renderUs 1384.6→1384.2µs`, `RefreshGroundShadow` 캐시 히트 10,000회 `864.5ns/회`·`cacheGcB=0`. **검증**: `PvpServer`·`AiChecks` Release 빌드 경고 0·오류 0 + `AiChecks --opening-gold-only`·`--stun-freeze-only` PASS; 검증 사본(`C:\After333Validation`) Unity 10개 스위트(`OccupantGroundShadowTests` 5/5·`FrameRatePerformanceOptimizationTests` 21/21·`StatusDurationDisplayTests` 11/11·`OccupantDefenseIconTests` 3/3·`OccupantStatColorTests` 3/3·`StunFreezeVfxPresentationTests` 13/13·`StunFreezeVfxAssetTests` 8/8·`WeaponSystemTests` 17/17·`BoardResponsiveLayoutTests` 18/18·`BattleInputAndTransitionStabilityTests` 8/8) **107/107 통과**(`ag13_final_regression.xml`, 실패 0·스킵 0); 5개 해상도(`1440×1080`~`2560×1080`) 적용 전후·2× 확대 비교·특수 상태·근접 이동·사망 제거 GPU 렌더링 13종 육안 확인 완료; 임시 캡처 스크립트 삭제, 6파일(`.meta` 2/2 포함) SHA-256 사본 일치, `git diff --check` 경고 0. **미검증**: Android/Windows 실기기 화면 시인성·DrawCall/SetPass 실측·실전 전투 체감, 실서버 온라인 PvP, 앱 재빌드·배포, 미커밋 |
| `AG-20261226-12` | Google Antigravity | AG-20261226-11 9번 제안 2종 구현·검증: (1) `OccupantStatusTooltipCatalog.ResolveWeaponName` 한국어 카드 정의 미로드 시에도 현지화 카드명(성검·마검·광선검·네크로노미콘 등) 폴백 보장, (2) `ActionDebuffStatusVfx` 빙결 얼음 결정(`FreezeIceCrystal`) 타일/스탯창 경계 클램핑으로 인접 타일·스탯창 과도 겹침 완화(기존 얼음 연출 품질·테스트 호환 유지) | `Runtime/Presentation/Battle/`(`OccupantStatusTooltipCatalog.cs`, `ActionDebuffStatusVfx.cs`, `TileTextView.cs`), `Tests/EditMode/`(`StatusDurationDisplayTests.cs`, `StunFreezeVfxAssetTests.cs`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). 기존 미커밋 변경 전량 보존, 전투/서버 규칙·`Battle_VSlice.unity`·`BodyBounds.asset` 무변경. (1) `OccupantStatusTooltipCatalog.ResolveWeaponName`의 `koreanFallback` 초기값을 `cardId`에서 `null`로 수정해 한국어에서 `cardDefinitionResolver` 미제공/미로드 시에도 `After333Localization.ResolveUiCardName`이 `cards_ko.json`의 `성검`·`마검`·`광선검`·`네크로노미콘`을 정상 조회하도록 개선(`SourceName`·`ResolveTrapDisplayName` 한국어 폴백도 동일 보강). (2) `ActionDebuffStatusVfx.TryResolveManifestBounds`에 소문자 `master`(`unit:Assets/Unit/Master`) 및 마스터 무기 오버라이드 컨트롤러(`HolySword`/`DemonicSword`/`Lightsaber`/`Necronomicon`/`MasterWeapon_*` → `unit:Assets/Unit/Master/Weapons/<WeaponId>`) 조회를 추가해 무기 장착 마스터의 빙결 결정·스턴 별 3배 과대 팽창 버그 수정, `ResolveFreezeCrystalLayout`에서 0-GC 코너 재사용 배열로 타일 폭(`1.06×`)·높이(`1.16×`) 및 스탯창 상단(`+2px`) 경계 소프트 클램핑을 적용(`TileTextView`에서 `FindTileBackgroundRect()`·`_occupantStatRoot` 전달). **검증**: `PvpServer`·`AiChecks` Release 빌드 경고 0·오류 0 + `AiChecks --opening-gold-only`·`--stun-freeze-only` PASS; 검증 사본(`C:\After333Validation`) Unity 12개 스위트(`StatusDurationDisplayTests`·`StunFreezeVfxAssetTests`·`StunFreezeVfxPresentationTests`·`WeaponSystemTests`·`OccupantStatusTooltipCatalogTests`·`StunFreezeTooltipTests`·`ClosedDoorTrainingTests`·`CardAdjacentUiLocalizationTests`·`UiLocalizationPhase4Tests`·`FrameRatePerformanceOptimizationTests`·`OccupantDefenseIconTests`·`OccupantStatColorTests`) **125/125 통과**(`ag2612_editmode.xml`); `1920×1080`·`1440×1080` 전장 및 한국어 `무기(성검)` 롱프레스 GPU 렌더링 3종 육안 확인 완료; 임시 스크립트 삭제, 5파일 SHA-256 사본 일치(불일치 0), `git diff --check` 경고 0. **미검증**: 실기기 시인성/프레임 체감, 실서버 온라인 PvP, 앱 재빌드·배포, 미커밋 |
| `AG-20261226-11` | Google Antigravity | 배틀 씬 Codex 개선안 **15번(상태 이상 남은 지속 시간 표시 — A안 + C안)** 구현·격리 검증·5해상도 GPU 렌더링 확인: A안 소환물 스탯창 오른쪽에 4종 픽셀 아이콘(스턴 노란 별·빙결 하늘 눈송이·일반 봉인 보라 자물쇠·폐관수련 주황 모래시계)과 남은 지속 시간 숫자 표시(마왕 부활 대기 미오표시·2단 폴백·상대 미반전·캐시/성능 유지), C안 롱프레스 상세 정보 남은 턴 표시(중복 제거·한/영 단복수) | `Runtime/Presentation/Battle/`(`TileTextView.cs`, 새 `TileTextView.StatusDurationIcons.cs` + `.meta`, `OccupantStatusTooltipCatalog.cs`), `Resources/Project333/Localization/ui_{ko,en}.json`, `Tests/EditMode/`(새 `StatusDurationDisplayTests.cs` + `.meta`, `OccupantStatusTooltipCatalogTests.cs`, `ClosedDoorTrainingTests.cs`, `CardAdjacentUiLocalizationTests.cs`, `StunFreezeTooltipTests.cs`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). 기존 미커밋 사용자·Codex·Antigravity 변경 전량 보존, 17번·18번 미구현, 전투/서버 판정 규칙·`Battle_VSlice.unity` 무변경. **A안**: `TileTextView.StatusDurationIcons.cs`에 16×16 `FilterMode.Point` 투명 배경 픽셀 아이콘 4종(스턴 노란 별·빙결 하늘 눈송이·일반 봉인 보라 자물쇠·폐관수련 주황 모래시계)과 흰색 얇은 검정 외곽선/그림자 공유 머티리얼 숫자를 스탯창 체력 숫자 바로 오른쪽에 지연 생성·재사용 풀(상태 없는 일반/빈 타일 0할당, `raycastTarget=false`, `HideFlags.DontSave`)로 구현. 상대 진영 미반전, 은신 적 비공개 유지, 마왕 부활 대기(`IsDemonKingRevivalPending`) 일반 봉인 미오표시, 최악 밀집 조건(무기 내구도+방어막 2종+3자리 ATK/HP+다중 상태·4:3 좁은 타일) 시 스탯창 오른쪽 상태 영역만 2단 배치 전환(인접 타일 침범·공격 가능 녹색 점 겹침 0), `TileTextView` 스탯 캐시에 4종 남은 턴 반영. **C안**: `ui_{ko,en}.json`에 10개 다국어 키 추가, `OccupantStatusTooltipCatalog.BuildAttached`에서 스턴·빙결·일반 봉인·폐관수련 제목에 `(남은 N턴)` / `(1 turn left / N turns left)` 표시 및 폐관수련 본문 중복 턴 표기 제거, 영구/조건부 상태 숫자 미부착, 롱프레스 열린 상태 실시간 언어 전환 즉시 반영. **검증**: `PvpServer`·`AiChecks` Release 빌드 경고 0·오류 0 + `AiChecks --opening-gold-only`·`--stun-freeze-only` PASS; 검증 사본(`C:\After333Validation`) Unity EditMode/PlayMode 18개 스위트(`StatusDurationDisplayTests`·`OccupantStatusTooltipCatalogTests`·`StunFreezeTooltipTests`·`ClosedDoorTrainingTests`·`CardAdjacentUiLocalizationTests`·`UiLocalizationPhase4Tests`·`OccupantDefenseIconTests`·`OccupantStatColorTests`·`WeaponSystemTests`·`SpellPowerStatPresentationTests`·`FrameRatePerformanceOptimizationTests`·`AcupointSealTests`·`FlashbangTests`·`CryoGrenadeTests`·`FrostTests`·`DemonKingTests`·`OccupantSpecialEffectTooltipCatalogTests`·`BoardResponsiveLayoutTests`) 1차 `ag2611_editmode.xml` 157/159(테스트 픽스처 타일 배치/섬광탄 무대상/블루드래곤 대면 열 보완) → 최종 `ag2611_final_verify.xml` **159/159 통과**(실패 0·스킵 0); 5개 해상도(`1920×1080`·`1440×1080`·`2340×1080`·`2400×1080`·`2560×1080`) 전장 5종 + 한/영 롱프레스 4종 실제 GPU 렌더링 육안 검수 후 2단 크기·외곽선 두께(`0.22→0.14`, `FaceDilate 0.06→0.10`) 보완 재검증 완료; 임시 캡처 스크립트 삭제, 신규 `.meta` 2/2 동기화, 12개 파일 SHA-256 사본 일치(불일치 0), `git diff --check` 경고 0. **미검증**: Android/Windows 실기기 화면 시인성·터치·프레임 체감, 실서버 온라인 PvP/재접속 실전 플레이, 앱 재빌드·배포, 미커밋 |
| `AG-20261226-10` | Google Antigravity | AG-20261226-09 10번 제안 3종 구현·검증: (1) `SpellPowerRules.GetTotal` 프레임당 반복 스캔 캐싱 및 무할당 순회, (2) `CombatLogCompactRowModel.BuildRows` 턴 단위 증분 모델 생성/캐싱, (3) `CombatLogTextView._spacingBelowOpponentHand` CS0414 컴파일 경고 정리(씬/테스트 호환 보존) | `Runtime/Application/Services/SpellPowerRules.cs`, `Runtime/Presentation/Battle/`(`BoardPresenter.cs`, `TileTextView.cs`, `CombatLogCompactRowModel.cs`, `CombatLogTextView.cs`), `Tests/EditMode/FrameRatePerformanceOptimizationTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). (1) `SpellPowerRules.GetTotal`에서 `BoardState.EnumerateOccupants()` iterator 할당을 5×2 직접 루프 및 `PersistentEffects` 인덱스 `for`로 교체해 클라이언트·서버 AI 공용 0-GC화, `TileTextView`에 소유자별 프레임 캐시 및 `BoardPresenter.Present` 스코프(`BeginBoardPresentSpellPowerScope`/`EndBoardPresentSpellPowerScope`)를 도입해 마법 유닛 다수 시 `Present`·`LateUpdate`에서 소유자당 최대 1회만 스캔(단독 `Refresh`/`SetTile`/`FormatOccupantAttackStatText` 및 EditMode는 즉시 라이브 계산으로 캐시 노후화 0). (2) `CombatLogCompactRowModel.cs`에 `TurnStarted`/`BattleStarted`/`BattleEnded` 경계 기준 턴 세그먼트 증분 빌더(`CombatLogCompactRowIncrementalBuilder`, 엔트리 참조·값 핑거프린트 검증 + 99행 롤링 트림 시 `SourceIndex` 오프셋 보정 + 턴 접기 토글 시 0-리빌드 + 언어 전환 시 캐시 무효화)를 추가하고 `CombatLogTextView`에 연동. (3) `CombatLogTextView._spacingBelowOpponentHand`에 `Battle_VSlice.unity` 직렬화 및 `CombatLogAttackPreviewTests` 호환을 보존하며 `#pragma warning disable/restore CS0414` 적용. **검증**: `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS; 검증 사본(`C:\After333Validation`) Unity EditMode/PlayMode 11개 스위트(`FrameRatePerformanceOptimizationTests`·`SpellPowerStatPresentationTests`·`SpellPowerTests`·`MagicAmplificationCircleTests`·`ManaPotionTests`·`OccupantStatColorTests`·`CombatLogCompactRowTests`·`CombatLogAttackPreviewTests`·`CombatLogSpellValuePreviewTests`·`BattleOutcomeBannerTests`·`UiLocalizationPhase4Tests`) 1차 `ag2610_editmode.xml` 117/118(신규 `EnterPlayMode` 테스트 람다 `DisplayClass` 제거 후 `ag2610_perf_retest.xml` `FrameRatePerformanceOptimizationTests` **21/21 통과**, 총 **118/118 통과**), Unity 컴파일 `CS0414` 경고 **0건** 확인, 6개 파일 SHA-256 사본 일치(불일치 0), `git diff --check` 경고 0, `Battle_VSlice.unity` 무변경. **미검증**: 실기기 프레임/GC 실측, 실서버 PvP 실전 플레이, 앱 재빌드·배포, 미커밋 |
| `AG-20261226-09` | Google Antigravity | 배틀 씬 Codex 신규 개선안 **2번(전투기록 숨김 설정과 결과 화면 충돌 버그 수정)** · **13번(소환물 체력 감소 및 능력치 변화 색상 구분)** · **20번(상대방 손패 장수 확인 기능)** · **22번(모바일 성능 검증 및 추가 최적화)** 구현·격리 검증·GPU 렌더링 확인 | `Runtime/Presentation/Battle/`(`BattleOutcomeBannerView.cs`, `BattleOutcomeTextView.cs`, `CombatLogTextView.cs`, `CombatLogRowItemView.cs`, `TileTextView.cs`, `TileTextView.WeaponDurability.cs`, `TileTargetPulse.cs`, `BoardPresenter.cs`, `TrapStatusMarker.cs`, `ClosedDoorTrainingVfx.cs`, `ActionDebuffStatusVfx.cs`, `DrainedStatusVfx.cs`, `HidingStatusVfx.cs`, `BattleScreenPresenter.cs`, `BattleBootstrapper.cs`), `Runtime/Presentation/Hand/`(`OpponentHandPresenter.cs`, 새 `OpponentHandPresenter.CountBadge.cs` + `.meta`, `HandCardTextView.cs`), `Resources/Project333/Localization/ui_{ko,en}.json`, `Tests/EditMode/`(`BattleOutcomeBannerTests.cs`, 새 `OccupantStatColorTests.cs` + `.meta`, `OpponentHandPresenterTests.cs`, `FrameRatePerformanceOptimizationTests.cs`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). 기존 미커밋 사용자·Codex 변경(`CDX-20261226-01/02`, `AG-20261226-08`) 전량 보존. **2번**: `BattleOutcomeBannerView.CombatLogReviewStateChanged` 정적 이벤트 및 `CombatLogTextView` 임시 열람 오버라이드(`_isOutcomeReviewOverrideActive`, `EffectiveIsHidden`/`EffectiveIsExpanded`)로 전투 결과 `전투기록 보기` 클릭 시 숨김/기본 설정과 무관하게 전투기록을 임시 표시·확대하고 `PlayerPrefs`/글자 크기/배경 투명도를 유지하며, `계속하기`/비활성화/씬 종료 시 즉시 복원(부분 파괴 씬 정리 시 null 가드 보완). **13번**: `TileTextView` 능력치 막대 ATK 색상 우선순위(억제 회색 > 주문력 파란색 > 강화 반영 `OriginalAttack` 기준 증가 연두 `#8FFA6B` > 감소 빨강 `#FF5C57` > 기본 흰색) 및 HP 색상 우선순위(억제 회색 > 최대체력 흰색 > 25% 초과 주황 `#FFAD3D` > 25% 이하 정확히 25% 포함 빨강 `#FF5752`) 적용, `_presentedHp` 지연 피해 연출 동기화 및 `_statBarCacheValid` 캐시 키 확장(Codex 공격 아이콘 6종·방패·무기 내구도·공격 가능 점 유지, 테두리/게이지 미추가). **20번**: `OpponentHandPresenter.CountBadge.cs`(형제 런타임 캔버스 `OpponentHandCountOverlay`, `HideFlags.DontSave`, 서버 공개 장수만 사용·비공개 정보 0·서버 무변경)로 상대 손패 터치(1.5초 자동 숨김)/롱프레스(유지 후 페이드)/외부 터치 즉시 닫힘·실시간 장수/한영 단복수(`상대 손패 {0}장`/`Opponent's Hand: {0} Cards`/`1 Card`) 갱신·0장 지원·멀리건/전투 종료/재접속 억제 구현. **22번**: `C:\After333Validation` 동일 무거운 전투(소환물 20·손패 10/10·다중 상태/타일 VFX·전투기록 99행·턴 타이머) 기준 측정 후 `BoardPresenter` 타일 경계/컴포넌트 캐싱, `TileTextView` 정상상태 빠른 경로·`Canvas`/`SpriteRenderer`/`InteractionSurface` 쓰기 가드, `TrapStatusMarker`·4종 상태 VFX(`ClosedDoorTraining`/`Drained`/`Hiding`/`ActionDebuff`) 할당·레이아웃 캐싱, `CombatLogTextView`+`CombatLogRowItemView` `StableKey` 기반 풀 재사용·할당 없는 `CombatLogRowVisualKey`·PlayMode 숨김 레거시 TMP 포맷 생략, `OpponentHandPresenter` 유휴 레이아웃 캐싱, `HandCardTextView` 정착 애니메이션 스킵, `TileTargetPulse` 단일 공유 Material, `BattleOutcomeTextView` 종료 후 중복 포맷 생략 적용. **실측(Unity 6000.3.12f1 Editor PlayMode)**: 핵심 배틀 스크립트 프레임당 CPU 합계 `339.2µs → 180.5µs (-46.8%)`(`TileTextView(x20)` `222.3→101.5µs`, `CombatLogTextView` `13.9→3.8µs`, `BattleTurnIndicatorFrame` `5.9→0.9µs`, `OpponentHandPresenter` `37.1→23.6µs`, `HandCardTextView(x10)` `42.1→33.3µs`), 99행 전투기록 20회 추가+접기 토글 GC `14.82MB → 8.86MB (-40.2%)`·행 리바인드 `1,980 → 1,053`(단위 테스트 실전 99행 1건 롤링 추가 `99→1`, `-99%`), 인플레이 3회 씬 재로드 누수 0(`heapMB 724.21→724.05→724.12`, `textures 284/284/284`, `materials 63/63/63`). **검증**: `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS; 검증 사본 Unity EditMode/PlayMode 20개 스위트 1차 `ag2609_editmode.xml` 207/208(씬 정리 null 가드 보완) → 최종 `ag2609_final_verify.xml` 핵심 9개 스위트 **85/85 통과** + `ag2609_after_bench.xml` **7/7 통과**; 5개 해상도(`1920×1080`·`1440×1080`·`2340×1080`·`2400×1080`·`2560×1080`) 실제 GPU 렌더링 캡처 10종 육안 확인(비겹침·한/영·단복수·숨김 전투기록 열람 확인); 임시 스크립트 2종 삭제; 26개 파일 SHA-256 사본 일치(불일치 0)·신규 `.meta` 2/2 확인·`git diff --check` 경고 0·`Battle_VSlice.unity` 무변경. **미검증**: Android/Windows 실기기 FPS·GPU·발열·터치 체감, 실서버 온라인 PvP/재접속 실전 플레이, 앱 재빌드·배포, 미커밋 |
| `AG-20261226-08` | Google Antigravity | **발전 위성(`PowerSatellite`)** 카드에 **비행(`Flying`)** 특수효과 추가: `cards.json`·`PowerSatelliteRules`·`CardDatabaseValidator`·`PowerSatellite.asset`·`cards_{ko,en}.json`·`PowerSatelliteTests`·`docs/card_catalog.md` 일괄 반영 및 검증 | `Runtime/Domain/Cards/PowerSatelliteRules.cs`, `Resources/Project333/Data/cards.json`, `Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `ScriptableObjects/StarterTen/Cards/PowerSatellite.asset`, `Resources/Project333/Localization/cards_{ko,en}.json`, `Tests/EditMode/PowerSatelliteTests.cs`, `docs/card_catalog.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). `PowerSatelliteRules.SpecialEffectText`에 `\n비행` 추가, `cards.json` 및 `PowerSatellite.asset`에 `hasFlying: true` 반영, `CardDatabaseValidator.ValidatePowerSatellite`가 `HasFlying`을 필수로 검증하도록 갱신, `cards_{ko,en}.json` 카드 앞면 문구(`<b>비행</b>,\n인접한 타일의 소환물들의 <b>전력 소모</b>를 면제한다.` / `<b>Flying</b>. Adjacent summons have their <b>Power Upkeep</b> waived.`) 및 `docs/card_catalog.md` 반영. 기존 공용 건물 비행 경로(`BuildingState.HasFlying`, `PlayCardService`, `TargetingService`, `DamageResolutionRules`, `OccupantSpecialEffectTooltipCatalog`, `BattleSession` 온라인 스냅샷/복원)와 연동되어 지상 근접 피해 반감·전열 차단 해제·침묵 시 비행 억제·`비행`/`Flying` 툴팁 표시 정상 동작 확인. `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS. 검증 사본(`C:\After333Validation`) EditMode 17개 스위트(1차 `ag_powersatellite_flying_editmode_v2.xml` 332/333에서 신규 초과 피해 단언 `0→-2` 보완 후 `ag_powersatellite_flying_editmode_v3.xml` `PowerSatelliteTests` 5/5·`CardDatabaseValidatorTests` 84/84 포함 총 **333/333 통과**: `FlyingDamageTests` 52/52·`FlyingTests` 8/8·`OccupantSpecialEffectTooltipCatalogTests` 25/25·`CardLocalizedFacePilotTests` 15/15·`CardAdjacentUiLocalizationTests` 6/6·`OwnedCardsUpgradeTableDataTests` 30/30·`AiPhaseOneOverhaulTests` 43/43 등), 7파일 SHA-256 사본 일치(불일치 0), `git diff --check` 경고 0. 미검증: Play Mode 수동 플레이·실기기 확인·운영 서버 배포·앱 재빌드, 미커밋 |
| `CDX-20261226-02` | Codex | 25번 전투기록 패널 시안 적용 및 검증 | CombatLogTextView, CombatLogRowItemView, CombatLogCompactRowModel, 관련 테스트 및 UI 리소스, PROGRESS.md | main / C:\Project_333 | 소스 완료·격리 검증, 예약 해제. 기본 88% 남청색 패널·픽셀 모서리와 행동 아이콘 8종(CombatLogPixels.cs + .meta), 턴별 구분선·배지 색·스크롤바, 좁은 폭의 대상명+피해량 묶음 줄바꿈. Unity 격리 70/70(cdx2602.xml), 240px 피해량 단독 줄바꿈 보완 후 46/46(cdx2602b.xml) 및 306/240px GPU 렌더 확인. AiChecks --opening-gold-only PASS, diff·meta·6파일 사본 일치. 실기기 미검증, 미커밋 |
| `CDX-20261226-01` | Codex | 전장 능력치 막대 공격 아이콘 6종 구현·검증 | TileTextView.cs, 관련 EditMode 테스트, PROGRESS.md | main / C:\Project_333 | 소스 완료·격리 검증, 예약 해제. 검 3색·활 2색·마법 지팡이 파랑(16px), 물리 빨강·마법 파랑·고정 노랑. 기존 억제 표시·배치 유지, 테두리·장식 없음. OccupantDefenseIconTests.cs 포함 Unity 37/37(cdx2601.xml), AiChecks --opening-gold-only PASS, diff·meta 확인. 실기기 미검증, 미커밋 |
| `AG-20261226-07` | Google Antigravity | 새 판타지 레어 마법 카드 **대분화(`Supereruption`)** 추가(사용자 확정): 마나 8·대상 없음(위로 드래그 즉시 사용)·내 전장 **전열 우선 빈 타일**에 이그니스(`Ignis`) 최대 3마리 소환(빈 타일 1칸 이상 시 사용 가능·0칸 불가, `SummonTrap` 미발동, 공통 마법/소환 연출), 강화 가능(효과 수치 기본 0·레벨업마다 +1 → 소환 이그니스 레벨 `Lv.0~3` 연동), 드래프트·랜덤 보상 On, `CardArtwork/Supereruption.png`(기존 `.meta` GUID 보존)·네이티브 자산·카탈로그·다국어·AI·검증·문서 일괄 반영 | `Runtime/Domain/Cards/SupereruptionRules.cs`, `Resources/Project333/Data/cards.json`, `Resources/Project333/CardArtwork/Supereruption.png` + `.meta`, `Resources/Project333/Localization/`(`cards_{ko,en}.json`, `ui_{ko,en}.json`), `Runtime/Application/Services/`(`SpellService.cs`, `CardStatDisplay.cs`, `AiActionGenerator.cs`, `AiMulliganPolicy.cs`), `Runtime/Infrastructure/Data/`(`CardUpgradeRules.cs`, `CardDatabaseValidator.cs`), `Runtime/Presentation/`(`Battle/BattlePlayerInputController.cs`, `OwnedCards/OwnedCardsUpgradeTableData.cs`), `Editor/Project333SupereruptionCardBuilder.cs`, `ScriptableObjects/StarterTen/`(`Cards/Supereruption.asset`, `StarterTenCardCatalog.asset`), `Tests/EditMode/`(`SupereruptionTests.cs`, `CardUpgradeRulesTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `CardAdjacentUiLocalizationTests.cs`, `CardLocalizedFacePilotTests.cs`), `docs/`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). `SupereruptionRules` 및 공용 `SpellService.CastFrontRowUnitSummonSpell`로 내 전장 **전열 우선 빈 타일**(`row 0` 0→4열 → `row 1` 0→4열)에 이그니스(`Ignis`) 최대 3마리 소환(빈 타일 1칸 이상 시 사용 가능·0칸 시 마나/손패 미소비 거절, `SummonTrap` 미발동, 소환 턴 공격 불가). `CardUpgradeRules`·`CardStatDisplay`·`OwnedCardsUpgradeTableData`에 대분화 강화(효과 수치 기본 `0`, 레벨업마다 `+1` → `0/1/2/3`, 소유한 `Ignis` 레벨과 무관하게 대분화 레벨로 이그니스 `45/20 → 46/21 → 48/23 → 51/26` 소환, 주문력 미증폭, 좌하단 파란 지팡이 배지 표시 및 `소환 이그니스 레벨`/`Summoned Ignis Lv.` 표기) 반영. `SpellCardUseRules.IsUntargeted` 자동 분류(위로 드래그 즉시 사용·공통 푸른 조각 연출), `BattlePlayerInputController` 빈 타일 조건/불가 토스트, `AiActionGenerator`·`AiMulliganPolicy`, `cards_{ko,en}.json`·`ui_{ko,en}.json`, `docs/` 5종 반영. 검증 사본(`C:\After333Validation`) Unity 배치모드 `Project333SupereruptionCardBuilder.Build`로 `Supereruption.asset` 생성·`Supereruption.png` 임포트 정규화(기존 `.meta` GUID `1dfaa03bd3524af4189720d353b770fe` 보존)·`StarterTenCardCatalog.asset` 등록 완료 및 `.asset`/`.meta` 7파일 동기화. `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS. 검증 사본 EditMode 16개 스위트(`SupereruptionTests` 18/18[카드·UI 다국어 검증 오류 0·경고 0 포함] · `IgnisTests` 1/1 · `FrostStormTests` 18/18 · `FrostTests` 6/6 · `CardUpgradeRulesTests` 85/85 · `OwnedCardsUpgradeTableDataTests` 30/30 · `CardDatabaseValidatorTests` 84/84 · `CardArtworkAspectTests` 129/129 · `CardStatDisplayTests` 36/36 · `CombatLogSpellValuePreviewTests` 5/5 · `SpellCardUsePresentationTests` 12/12 · `CardLocalizedFacePilotTests` 15/15 · `CardAdjacentUiLocalizationTests` 6/6 · `UiLocalizationPhase4Tests` 9/9 · `BattlePlayerInputControllerTests` 39/39 · `AiPhaseOneOverhaulTests` 43/43) **536/536 통과**(`ag_supereruption_editmode.xml`), 28파일 SHA-256 사본 일치(불일치 0), `git diff --check` 경고 0. 미검증: Play Mode 수동 플레이·실기기 확인·실서버 PvP 배포·앱 재빌드, 미커밋 |
| `AG-20261226-06` | Google Antigravity | 새 판타지 레어 마법 카드 **서리폭풍(`FrostStorm`)** 추가(사용자 확정): 마나 8·대상 없음(위로 드래그 즉시 사용)·내 전장 **전열 우선 빈 타일**에 프로스트(`Frost`) 최대 3마리 소환(빈 타일 1칸 이상 시 사용 가능·0칸 불가, `SummonTrap` 미발동, 공통 마법/소환 연출), 강화 가능(효과 수치 기본 0·레벨업마다 +1 → 소환 프로스트 레벨 `Lv.0~3` 연동), 드래프트·랜덤 보상 On, `CardArtwork/FrostStorm.png`·네이티브 자산·카탈로그·다국어·AI·검증·문서 일괄 반영 | `Runtime/Domain/Cards/FrostStormRules.cs`, `Resources/Project333/Data/cards.json`, `Resources/Project333/CardArtwork/FrostStorm.png` + `.meta`, `Resources/Project333/Localization/`(`cards_{ko,en}.json`, `ui_{ko,en}.json`), `Runtime/Application/Services/`(`SpellService.cs`, `CardStatDisplay.cs`, `AiActionGenerator.cs`, `AiMulliganPolicy.cs`), `Runtime/Infrastructure/Data/`(`CardUpgradeRules.cs`, `CardDatabaseValidator.cs`), `Runtime/Presentation/`(`Battle/BattlePlayerInputController.cs`, `OwnedCards/OwnedCardsUpgradeTableData.cs`), `Editor/Project333FrostStormCardBuilder.cs`, `ScriptableObjects/StarterTen/`(`Cards/FrostStorm.asset`, `StarterTenCardCatalog.asset`), `Tests/EditMode/`(`FrostStormTests.cs`, `CardUpgradeRulesTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `CardAdjacentUiLocalizationTests.cs`, `CardLocalizedFacePilotTests.cs`, `SpellCardUsePresentationTests.cs`), `docs/`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). `FrostStormRules`·`SpellService.CastFrostStorm`으로 내 전장 **전열 우선 빈 타일**(`row 0` 0→4열 → `row 1` 0→4열)에 프로스트(`Frost`) 최대 3마리 소환(빈 타일 1칸 이상 시 사용 가능·0칸 시 마나/손패 미소비 거절, `SummonTrap` 미발동, 소환 턴 공격 불가·피격 빙결 규칙 정상 적용). `CardUpgradeRules`·`CardStatDisplay`·`OwnedCardsUpgradeTableData`에 서리폭풍 강화(효과 수치 기본 `0`, 레벨업마다 `+1` → `0/1/2/3`, 소유한 `Frost` 레벨과 무관하게 서리폭풍 레벨로 프로스트 `10/40 → 11/41 → 13/43 → 16/46` 소환, 주문력 미증폭, 좌하단 파란 지팡이 배지 표시 및 `소환 프로스트 레벨`/`Summoned Frost Lv.` 표기) 반영. `SpellCardUseRules.IsUntargeted` 자동 분류(위로 드래그 즉시 사용·공통 푸른 조각 연출), `BattlePlayerInputController` 빈 타일 조건/불가 토스트, `AiActionGenerator`·`AiMulliganPolicy`, `cards_{ko,en}.json`·`ui_{ko,en}.json`, `docs/` 5종 반영. 검증 사본(`C:\After333Validation`) Unity 배치모드 `Project333FrostStormCardBuilder.Build`로 `FrostStorm.asset` 생성·`FrostStorm.png` 임포트 정규화·`StarterTenCardCatalog.asset` 등록 완료 및 `.asset`/`.meta` 7파일 동기화. `PvpServer`·`AiChecks` Release 빌드 오류 0 + `AiChecks --opening-gold-only` PASS. 1차 `ag_froststorm_editmode.xml`(510/516)에서 다국어 총 카드 수(`121→122`)·테스트 단언 보완 후 `ag_froststorm_editmode_v2.xml`에서 14개 EditMode 스위트(`FrostStormTests` 18/18[카드·UI 다국어 검증 오류 0·경고 0 포함] · `FrostTests` 6/6 · `CardUpgradeRulesTests` 85/85 · `OwnedCardsUpgradeTableDataTests` 30/30 · `CardDatabaseValidatorTests` 84/84 · `CardArtworkAspectTests` 128/128 · `CardStatDisplayTests` 36/36 · `CombatLogSpellValuePreviewTests` 5/5 · `SpellCardUsePresentationTests` 12/12 · `CardLocalizedFacePilotTests` 15/15 · `CardAdjacentUiLocalizationTests` 6/6 · `UiLocalizationPhase4Tests` 9/9 · `BattlePlayerInputControllerTests` 39/39 · `AiPhaseOneOverhaulTests` 43/43) **516/516 통과**, 29파일 SHA-256 사본 일치(불일치 0), `git diff --check` 경고 0. 미검증: Play Mode 수동 플레이·실기기 확인·실서버 PvP 배포·앱 재빌드, 미커밋 |
| `AG-20261226-05` | Google Antigravity | 배틀 씬 **32번(전투 중 불필요한 UI 갱신 최적화, 기본 60fps·설정 30fps 유지)** 및 **33번(전투 입력·화면 전환 안정성 버그 보완 및 8종 회귀 테스트 보강)**: `BattlePlayerInputController` 하이라이트 상태 서명 캐싱, `HandPresenter`·`HandCardTextView` 유휴 프레임 레이아웃/`SetSiblingIndex`/`Shadow`·`Outline` 메쉬 재빌드 제거, `TileTextView` 빈 타일 `ClearVisual` 중복 제거 및 부유 피해/회복 팝업 오브젝트 풀, `CombatLogTextView` 미변경 컴팩트 행 리빌드 스킵; 드래그 중 턴 시간 초과·출정 대상 선택 중 턴 종료·공격 연출 중 연속 터치·카드 미리보기 중 전투 종료·네트워크 재접속 중 선택 초기화·전투 종료 직전 중복 명령·화면 크기 변경 중 카드 드래그·전투기록 열람 중 자동 복귀 검증 | `Runtime/Presentation/Battle/`(`BattlePlayerInputController.cs`, `TileTextView.cs`, `CombatLogTextView.cs`, `BattleBootstrapper.cs`, `BattleOutcomeBannerView.cs`), `Runtime/Presentation/Hand/`(`HandPresenter.cs`, `HandCardTextView.cs`), `Runtime/Presentation/Draft/DeckCardPreviewOverlay.cs`, `Tests/EditMode/`(`FrameRatePerformanceOptimizationTests.cs`, 새 `BattleInputAndTransitionStabilityTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). **32번**: (1) `BattlePlayerInputController.LateUpdate()`에 할당 없는 `ComputeHighlightSignature` 기반 `RefreshHighlightsIfDirty()` 적용(유휴 60Hz `ClearAllHighlights`·`CanPlayCard`·`TargetingService` 전수 스캔 제거), (2) `HandPresenter.ApplyCurvedLayout` 서명 캐싱 및 `HandCardTextView`의 `SetSiblingIndex` 변경 가드·정상 상태 `Shadow`/`Outline`/`StatOverlay` 메쉬 재빌드 스킵(`HandCardEdgeGlow` 펄스 유지), (3) `TileTextView` 빈 타일 `_isVisualAlreadyCleared` 가드·`RefreshOccupantStats` 조기 반환 및 `PlayFloatingPopupSequence` 정적 오브젝트 풀(`MaxPooledFloatingPopups=24`, 매 타격 `new GameObject`/`Destroy` 제거), (4) `CombatLogTextView.SetLog` 미변경 시 `FormatInteractiveLog`·`CombatLogCompactRowModel.BuildRows` 스킵. 기본 60fps·설정 30fps 전환(`After333DisplaySettings`) 유지. **33번**: (1) 턴 시간 초과/전투 종료/멀리건/연출 중/재접속 시 `EnforceNonInteractiveCleanup`·`ForceCancelHandCardDrag`·`HandPresenter.CancelActiveDrags()`로 손패 드래그·유닛 공격 드래그·출정/액티브 대상 선택 즉시 정리, (2) `BattleOutcomeBannerView.Show()`에서 `DeckCardPreviewOverlay.HideAll()`·`TileTextView.HideAnyActiveCardPreview()` 호출해 `sortingOrder 31000` 카드 미리보기가 결과 배너(`26000`)를 가리는 버그 수정(전투기록 열람 중 미리보기는 유지), (3) `BattleBootstrapper`에 `IsLocalConnectionRecovering`·`ClearActivePlayerInputSelection`·`TryRejectEndedOrRecoveringPlayerCommand` 추가해 재접속 중 선택/배너/미리보기 초기화 및 전투 종료·재접속 중 5종 명령/턴 종료 차단, (4) 드래그 중 화면 해상도/비율 변경 시 `HandleScreenSizeChangedDuringDrag`로 드래그 시작 좌표 비례 보정 및 중앙 취소 영역 경계 재계산. **검증 이력**: 1차 `ag_perf_stability_editmode_v2.xml`(130/136)에서 `BattleBootstrapper` 없는 단독 입력 하네스 테스트(`_battleBootstrapper == null` 분기·`ClearSelection()` 손패 복원)와 리플렉션 0인자 `ApplyCurvedLayout` 호출 호환을 보완 후 `ag_perf_stability_editmode_v3.xml`에서 검증 사본(`C:\After333Validation`) EditMode 11개 스위트(`FrameRatePerformanceOptimizationTests` 15/15 · `BattleInputAndTransitionStabilityTests` 8/8 · `BattlePlayerInputControllerTests` 39/39 · `BattleTargetSelectionBannerTests` 3/3 · `BattleOutcomeBannerTests` 5/5 · `CombatLogCompactRowTests` 16/16 · `HandCardDragLifecycleTests` 11/11 · `ExpandedHandReadabilityTests` 11/11 · `FrameRateAndMulliganPreviewTests` 2/2 · `UiLocalizationPhase4Tests` 9/9 · `EditableSceneLayoutTests` 17/17) **136/136 통과**, 11개 파일 SHA-256 사본 일치(불일치 0), `Project333.PvpServer` Release 빌드 오류 0, `git diff --check` 경고 0, 신규 `.meta` 1/1 동기화, `Battle_VSlice.unity` 무변경. 미검증: 실기기 Unity Profiler 프레임/메모리 실측·실서버 재접속 실전 테스트·Play Mode 수동 확인·앱 재빌드, 미커밋 |
| `AG-20261226-04` | Google Antigravity | **살수(`Assassin`)·살문주(`MasterAssassin`) 반격 처치 효과 반영**(사용자 확정): 은신하지 않은 살수·살문주가 근접 **반격**으로 다른 유닛(`OccupantKind.Unit`, 마스터·건물·자신 제외)을 처치했을 때도 살문주 전투 골드 +1(동시 사망 및 불사조·소생 부활 포함)과 생존 시 은신(`ReenterHiding`, 효과 미억제 시) 발동 | `Runtime/Application/Services/AttackService.cs`, `Tests/EditMode/`(`MasterAssassinTests.cs`, `AssassinTests.cs`), `docs/`(`battle_rules.md`, `card_catalog.md`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). `AttackService.Attack()`에 `CountCounterattackDefeatedOtherUnits`를 추가해 반격자(`combatResult.Counterattacker`)가 공격자 유닛(`OccupantKind.Unit`, 자신 제외)을 처치했을 때도 `ResolveMasterAssassinKillGold`(전투 골드 +1, 동시 사망·불사조/소생 부활 포함)와 `OccupantDestructionService.ResolveDefeatedOccupants` 이후 생존·미억제 시 `ReenterHiding()`이 발동하도록 수정(공용 로직으로 클라이언트·PvP 서버·AI 시뮬레이션 동시 반영). `MasterAssassinTests` 3건(불사조 반격 동시사망+부활 시 골드+1, 반격 처치 생존 시 골드+1·은신, 침묵 시 미발동)과 `AssassinTests` 1건(반격 처치 생존 시 은신·침묵 시 미발동) 추가, `docs/battle_rules.md`·`docs/card_catalog.md` 반영. `PvpServer`·`AiChecks` Release 빌드 오류 0, `AiChecks` 4종(`--opening-gold-only`·`--counter-disable-only`·`--placement-spread-only`·`--stun-freeze-only`) PASS(1차 병렬 빌드 중 CPU 경합으로 실패한 `--counter-disable-only`는 단독 재실행 통과), 검증 사본(`C:\After333Validation`) EditMode 9개 스위트(`MasterAssassinTests`·`AssassinTests`·`DeployTests`·`PhoenixTests`·`HeroTests`·`ReviveTests`·`PurifyTests`·`GaebangBeggarTests`·`AiPhaseOneOverhaulTests`) **106/106 통과**(`assassin_counter_kill_editmode_v2.xml`). `git diff --check` 경고 0. 미검증: Play Mode·실기기/운영 서버 실전 확인·운영 서버 재배포·앱 재빌드, 미커밋 |
| `AG-20261226-03` | Google Antigravity | 전투 결과 화면의 `전투기록 보기`/`계속하기` 버튼(`ReviewCombatLogButton`)을 화면 하단 중앙에서 **화면 왼쪽 아래**(`anchorMin=anchorMax=pivot=(0,0)`, `anchoredPosition=(178, 28)` — 16:9·4:3 모두 두 자리 골드 자원 UI·하단 손패 비겹침)로 이동 | `Runtime/Presentation/Battle/BattleOutcomeBannerView.cs`, `Tests/EditMode/BattleOutcomeBannerTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). `BattleOutcomeBannerView.EnsureReviewControls()`의 `ReviewCombatLogButton` 앵커·피벗을 좌하단 `(0, 0)`, 위치를 `(178, 28)`으로 이동해 하단 중앙 손패 및 좌측 자원 UI(4:3 두 자리 골드 포함)와 비겹침 확보. 1차 검증(`57/57`, `battle_outcome_left_editmode.xml`) GPU 캡처에서 4:3 두 자리 골드 근접을 확인해 `156→178` 보완 후 검증 사본(`C:\After333Validation`) EditMode 4개 스위트(`BattleOutcomeBannerTests`·`BattleOutcomeAudioTests`·`CombatLogCompactRowTests`·`UiLocalizationPhase4Tests`) **33/33 통과**(`battle_outcome_left_v2_editmode.xml`) + 16:9(`1920×1080`)·4:3(`1440×1080`) GPU 렌더링 시각 확인 완료. `git diff --check` 경고 0, `Battle_VSlice.unity`·서버·`.meta` 무변경. 미검증: Unity Play Mode·실기기 터치 체감·앱 재빌드, 미커밋 |
| `AG-20261226-02` | Google Antigravity | 배틀 씬 27번 **전투 결과 화면 개선**(사용자 확정): 기존 승리·패배 이미지 및 전투기록 확인 중 자동 이동 정지 유지, 결과 화면에서 어둡게 처리되지 않던 자원 UI(`sortingOrder=25000`)까지 어둡게 처리(`26000`/`26050`, 설정 `30000`·카드 프리뷰 `31000`·튜토리얼 `32000` 미만 유지), 전투기록 보기 버튼을 픽셀 디자인(`PixelMenuButton` 기반 + `NeoDunggeunmoPro`)으로 통일, 오른쪽 하단에 작은 화면 터치 이동 안내(`화면을 터치하면 다음 화면으로 이동합니다` / `Tap anywhere to continue`, 전투기록 확인 중 자동 숨김) 추가 | `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/Battle/BattleOutcomeBannerView.cs`, `Tests/EditMode/BattleOutcomeBannerTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). `ui_{ko,en}.json`에 `battle.outcome_tap_to_continue`(`화면을 터치하면 다음 화면으로 이동합니다` / `Tap anywhere to continue`) 추가. `BattleOutcomeBannerView`의 오버레이 캔버스 정렬 순서를 `12000`/`12050` → `26000`/`26050`으로 상향해 결과 화면에서 `ResourceBarTextView`(`25000`) 자원 UI까지 자연스럽게 어둡게 처리(전투기록 보기 진입 시 기존처럼 복원, 설정 `30000`·카드 프리뷰 `31000`·튜토리얼 `32000` 미만 유지). 기존 둥근 파란 `ReviewCombatLogButton`+`BorderRing`을 `PixelMenuButton` 불투명 영역 1:1 크롭(`244×66`, `FilterMode.Point`, 폴백 9-slice 포함)+`NeoDunggeunmoPro` 픽셀 디자인으로 통일하고, 오른쪽 하단(`(-34, 24)`, `raycastTarget=false`)에 작은 터치 이동 안내 텍스트(`TapToContinueHint`, 부드러운 페이드·호흡, 전투기록 확인 중 자동 숨김, 한/영 실시간 전환) 추가. 기존 승리·패배 이미지·연출·전투기록 확인 중 자동 이동 정지(`BattleOutcomeReturnWait`) 유지. 검증 사본(`C:\After333Validation`) EditMode 6개 스위트(`BattleOutcomeBannerTests`·`BattleOutcomeAudioTests`·`CombatLogCompactRowTests`·`OpponentCardRevealQueueTests`·`UiLocalizationPhase4Tests`·`EditableSceneLayoutTests`) **57/57 통과**(`battle_outcome_polish_editmode.xml`) + `Battle_VSlice` GPU 렌더링 4종(`1920×1080` 승리·패배·전투기록 보기 전환, `1440×1080` 영문 승리) 시각 확인 완료. `git diff --check` 경고 0, `Battle_VSlice.unity`·서버·`.meta` 무변경. 미검증: Unity Play Mode·실기기 터치 체감·앱 재빌드, 미커밋 |
| `AG-20261226-01` | Google Antigravity | 게임 시작 씬 계정 정보 패널의 초록색 별·빨간색 X 픽셀 마커(`RunHistory`)를 왼쪽 정렬에서 콘텐츠 영역 기준 **중앙 정렬**(단일 행 및 다중 행 각 줄 중앙 정렬, 좌측 프로필 아이콘·우측 화살표 비겹침)로 변경 | `Runtime/Presentation/GameStartSceneController.MenuDetails.cs`, `Tests/EditMode/GameStartUxImprovementTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). `GameStartSceneController.MenuDetails.RefreshMenuProgress()`에서 각 행의 실제 마커 폭(`rowWidth`)을 계산해 좌측 프로필 아이콘(`101px`)과 우측 화살표(`-55px`) 사이 콘텐츠 영역 중앙에 행별로 정렬하도록 수정(1전·2전·13전 단일 행 및 18+2전 다중 행 모두 각 줄 중앙 정렬, 아이콘·화살표 비겹침). `GameStartUxImprovementTests`에 13전·2전·20전(2줄) 중앙 정렬 및 좌우 비겹침 회귀 단언 추가. 검증 사본(`C:\After333Validation`) EditMode 6개 스위트(`GameStartUxImprovementTests`·`GameStartExtraImprovementTests`·`GameStartProfileTests`·`StartIconMenuTests`·`UiLocalizationPhase1Tests`·`EditableSceneLayoutTests`) **62/62 통과**(`gamestart_center_editmode.xml`) + `AFTER333_MENU_CAPTURE_DIR` GPU 캡처(`continue-1920.png`·`continue-1440.png`, 좌우 여백 `334.5px` 대칭 확인) 시각 검증 완료. `git diff --check` 경고 0, `GameStart_VSlice.unity`·서버 무변경. 미검증: Unity Play Mode·실기기 화면 확인·앱 재빌드, 미커밋 |
| `AG-20261225-12` | Google Antigravity | 배틀 씬 23·24번 **멀리건 선공·후공 픽셀 배지 배치 + 안내 문구('교체' 통일·길게 누르기 안내) 및 확인 버튼 동적 표시 개선**(사용자 확정): `시작 핸드 카드` 아래 중앙에 금색(선공)·청록색(후공) 9-slice 픽셀 배지 배치, 안내 문구 `'교체할 카드를 선택하세요.'` + `'카드를 길게 누르면 상세 정보를 확인할 수 있습니다.'` 및 `'교환'`→`'교체'` 통일, 확인 버튼 선택 장수별 동적 표시(`0장: 그대로 시작`, `1~5장: N장 교체`, 한/영 실시간 전환, 기존 교체 비행 연출·`Battle_VSlice.unity` 유지) | `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/Battle/`(`BattleMulliganOverlayPresenter.cs`, `BattleMulliganOverlayPresenter.Design.cs`), `Tests/EditMode/`(`BattleMulliganDesignTests.cs`, `UiLocalizationPhase4Tests.cs`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-26). `ui_{ko,en}.json`에서 `battle.mulligan_choose`(`교체할 카드를 선택하세요.`/`Select cards to replace.`)·`battle.mulligan_replaced`(`교체 완료`/`Cards Replaced`)의 `'교환'` 표기를 `'교체'`로 통일하고 `battle.mulligan_hold_hint`(`카드를 길게 누르면 상세 정보를 확인할 수 있습니다.`/`Hold a card to view its details.`)·`battle.mulligan_confirm_keep`(`그대로 시작`/`Keep Hand`)·`battle.mulligan_confirm_replace`(`{0}장 교체`/`Replace {0}`) 추가. `BattleMulliganOverlayPresenter.Design.cs`에서 우상단 `TurnOrderBadge`를 `HeaderPlate`(`시작 핸드 카드`) 바로 아래 중앙 9-slice 픽셀 배지(`TurnOrderBadgeFrame`, `17×17` `FilterMode.Point`, 선공=금색 배지·후공=청록색 배지, 한/영 문자열 폭 자동 맞춤)로 이동하고 그 아래 `InstructionText` + 선택 단계 전용 `HoldHintText`를 비겹침 배치. `BattleMulliganOverlayPresenter.cs`에서 선택 장수에 따라 확인 버튼 문구(`그대로 시작`/`1~5장 교체`, 영문 `Keep Hand`/`Replace N`, 확정 중/완료 유지)를 즉시 갱신하고 `HandleLanguageChanged` 실시간 전환 반영. 1차 검사에서 새 비겹침 테스트가 `InstructionText`/`HoldHintText` 미세 경계 겹침을 잡아내 간격(`-242`/`-282`) 보완 후 검증 사본(`C:\After333Validation`) EditMode 8개 스위트(`BattleMulliganDesignTests`·`BattleMulliganOverlayPresenterTests`·`BattleMulliganStatFontTests`·`BattleMulliganReplacementTests`·`FrameRateAndMulliganPreviewTests`·`MulliganEditorSlotTests`·`UiLocalizationPhase4Tests`·`EditableSceneLayoutTests`) **72/72 통과**(`mulligan_polish_editmode_v2.xml`) + `Battle_VSlice` GPU 렌더링 4종(`1920×1080` 선공 0장/2장·후공 1장, `1440×1080` 영문 후공 3장) 시각 확인 완료. `git diff --check` 경고 0, 신규 에셋/`.meta`·`Battle_VSlice.unity`·서버 무변경. 미검증: Unity Play Mode·실기기 화면/터치 확인·앱 재빌드, 미커밋 |
| `AG-20261225-11` | Google Antigravity | 배틀 씬 22번 **손패가 가득 찼을 때 경고**(사용자 확정): 손패가 최대치(`Hand.Count >= MaxHandSize`, `9/10` 장수 표시 추가 없음)에 도달하면 내 덱에 작은 경고 픽셀 아이콘(`!`) 표시, 손패에 공간이 생기면 자동 해제, 덱을 길게 누르면 경고 이유(`손패가 가득 찼습니다.\n다음에 뽑는 카드는 버려집니다.` / 영문) 표시(기존 덱 짧은 탭 남은 장수 툴팁 및 상대 덱 무영향, `Battle_VSlice.unity` 무변경) | `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/Hand/`(`PlayerDeckPresenter.cs`, 새 `PlayerDeckPresenter.HandFullWarning.cs` + `.meta`), `Runtime/Presentation/Battle/BattleScreenPresenter.cs`, `Tests/EditMode/PlayerDeckPresenterTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). `ui_{ko,en}.json`에 `battle.deck_hand_full_title`·`battle.deck_hand_full_body` 추가. `PlayerDeckPresenter.HandFullWarning.cs`(부분 클래스, `HideFlags.DontSave` 런타임 전용)로 내 덱 좌상단에 `15×15` 픽셀아트 주황·금빛 경고 삼각형(`!`, `34×34`, `raycastTarget=false`, 미세 호흡 펄스)과 덱 길게 누르기(`>=0.35s`) 시 표시되는 9-slice 픽셀 경고 툴팁 구현(손패 공간 확보·포인터 해제/이탈·포커스 이탈 시 자동 숨김, 롱프레스 직후 짧은 탭 남은 장수 토스트 오표시 억제, 기존 짧은 탭·상대 덱 무영향, `9/10` 장수 표기 없음). `BattleScreenPresenter.Present`·`PresentPlayerHandPreview`가 `Phase != Mulligan && Player.Hand.Count >= Player.MaxHandSize`(확장 최대 손패 포함)로 자동 동기화. 검증 사본(`C:\After333Validation`) EditMode 5개 스위트(`PlayerDeckPresenterTests`·`OpponentDeckPresenterTests`·`HandFullDiscardAndHapticsTests`·`UiLocalizationPhase4Tests`·`EditableSceneLayoutTests`) **45/45 통과**(`deck_warning_editmode.xml`) + `Battle_VSlice` GPU 렌더링 3종(경고 아이콘·한국어/영어 롱프레스 툴팁) 시각 확인 완료. 신규 `.meta` 1/1 동기화, `git diff --check` 경고 0. 클라이언트 UI 전용(서버·`Battle_VSlice.unity` 무변경). 미검증: Unity Play Mode·실기기 롱프레스 체감·앱 재빌드, 미커밋 |
| `AG-20261225-10` | Google Antigravity | 배틀 씬 20번 **출정 및 액티브 효과 대상 선택 안내 개선**(사용자 확정): 일시적 상단 토스트 대신 대상 선택 완료/취소 전까지 전장 중앙에 유지되는 작은 픽셀 안내 패널(`카드명 · 출정/액티브` + 카드별 구체적 대상 안내 + 취소 안내) 추가, 선택 가능한 대상이 아닌 곳(잘못된 타일·배경·손패 등) 클릭 시 출정·액티브 모두 일관되게 취소, 한/영 실시간 전환 및 `Battle_VSlice.unity` 무변경 | `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/Battle/`(새 `BattleTargetSelectionBannerView.cs` + `.meta`, `BattlePlayerInputController.cs`), `Tests/EditMode/`(새 `BattleTargetSelectionBannerTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). `ui_{ko,en}.json`에 6개 키(`battle.target_select_title_{deploy,active}`, `battle.target_select_body_deploy_{damage,revive}`, `battle.target_select_body_active_generic`, `battle.target_select_cancel_hint`) 추가. `BattleTargetSelectionBannerView`로 9-slice 픽셀 프레임(출정=금빛 테두리, 액티브=청록 테두리, `raycastTarget=false`, `NeoDunggeunmoPro` TMP, `After333Localization.LanguageChanged` 실시간 전환, `BoardPresenter` 중앙 빈 공간 폭 자동 맞춤)을 전장 중앙에 상시 표시. `BattlePlayerInputController`에서 출정 진입 시 사라지는 상단 오류 토스트(`ShowCommandErrorToast`)를 제거하고 출정(네크로노미콘·살수·살문주 등)과 액티브(기가 팩토리 등) 모두 대상 선택 종료 전까지 중앙 패널을 유지하며, 비대상 타일·배경·손패·비타일 UI 클릭 및 드래그 시작 시 양쪽 모두 일관되게 취소·패널 숨김(`_pointerBeganInTargetSelectionMode`로 액티브 버튼 진입 클릭 오취소 방지). 검증 사본(`C:\After333Validation`) EditMode 6개 스위트(`BattleTargetSelectionBannerTests`·`DeployTests`·`GigaFactoryTests`·`BattlePlayerInputControllerTests`·`UiLocalizationPhase4Tests`·`EditableSceneLayoutTests`) **83/83 통과**(`target_selection_banner_editmode_v3.xml`) + GPU 렌더링 4종(`네크로노미콘 출정`·`살수 출정`·`기가 팩토리 액티브` 한/영) 시각 확인 완료. 신규 `.meta` 2/2 동기화, `git diff --check` 경고 0. 클라이언트 UI/입력 전용(서버·`Battle_VSlice.unity` 무변경). 미검증: Unity Play Mode·실기기 터치 체감·앱 재빌드, 미커밋 |
| `AG-20261225-09` | Google Antigravity | 게임 시작 씬 계정 정보 패널 정리(사용자 확정): 진행 중인 런(덱 완성 상태)에서 `'진행 중인 런 · n승 m패'` 텍스트, 하단 진행 막대(`RunProgress`/`Wins`), 3개 패배 다이아 표시(`Loss0..2`)를 제거하고 대신 드래프트 씬과 동일한 초록색 별(`WinStar`)·빨간색 X(`LossCross`) 픽셀 마커를 승/패 순서대로 배치 | `Runtime/Presentation/`(`GameStartSceneController.cs`, `GameStartSceneController.MenuDetails.cs`), `Tests/EditMode/GameStartUxImprovementTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). `GameStartSceneController.BuildPlayerAccountSummary()`에서 덱 완성 상태의 진행 중인 런(`HasSavedDraftDeck`)일 때 계정 정보 패널에서 `'진행 중인 런 · n승 m패'` 문구를 제거하고 닉네임만 표시(프로필 팝업 `BuildRunSummaryText()` 및 덱 빌딩/보상/런 없음 문구는 유지). `GameStartSceneController.MenuDetails`에서 하단 진행 막대(`RunProgress`/`Wins`)와 3개 패배 다이아(`Loss0..2`)를 제거하고 `RunHistory` 컨테이너에 `LobbyArt.Icon(WinStar/LossCross)` 공용 픽셀 스프라이트를 승/패 순서대로 배치(0전 미표시, 1~17전 1줄·18~35전 2줄 자동 정리, 서버 `ActiveRunOutcomeHistory` 우선·로컬/카운트 폴백). 검증 사본(`C:\After333Validation`) EditMode 6개 스위트(`GameStartUxImprovementTests`·`GameStartExtraImprovementTests`·`GameStartProfileTests`·`StartIconMenuTests`·`UiLocalizationPhase1Tests`·`EditableSceneLayoutTests`) **62/62 통과**(`gamestart_account_history_editmode.xml`) + `AFTER333_MENU_CAPTURE_DIR` 실렌더(`continue-1920.png`·`continue-1440.png` 등 18장) 시각 확인 완료. `git diff --check` 경고 0, `GameStart_VSlice.unity`·서버 무변경. 미검증: Unity Play Mode·실기기 화면 확인·앱 재빌드, 미커밋 |
| `AG-20261225-08` | Google Antigravity | 드래프트 씬 `'이번 런'` 탭에 이번 런 승/패 순서 마커 표시(사용자 확정): Loss 아이콘·패배 수 오른쪽에 전투 미진행 시 미표시, 승리 시 초록색 별·패배 시 빨간색 X를 실제 승/패 순서대로 일렬 배치(서버 DB `battle_run_results` + `ai_challenge_attempts`에서 마이그레이션 없이 `OutcomeHistory` 조회·`/me` 전달 + 클라이언트 세션/폴백 동기화 + 16:9/4:3 다줄 줄바꿈) | `Server/Project333.PvpServer/Runs/`(`RunDtos.cs`, `RunStartService.cs`), `Runtime/Application/Accounts/`(`ServerRunClient.cs`, `AccountSessionState.cs`), `Runtime/Presentation/`(`Draft/DraftRunSessionState.cs`, `Draft/LobbyArt.cs`, `Draft/DraftSceneController.Lobby.cs`, `Draft/DraftSceneController.cs`, `Battle/BattleBootstrapper.cs`), `Tests/EditMode/`(`UiLocalizationPhase3Tests.cs`, `DraftRunSessionStateTests.cs`), `docs/draft_pixel_ui.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). 서버 `RunSummaryDto`에 선택 필드 `OutcomeHistory` 추가 및 `RunStartService.LoadRunOutcomeHistoryAsync`로 기존 DB 테이블(`battle_run_results`+`battle_result_receipts` UNION ALL 보너스 던전 `ai_challenge_attempts` `run_win_awarded=true`)에서 시간순 `'W'`/`'L'` 문자열을 추가 마이그레이션 없이 조회해 `/me`에 포함. 클라이언트 `ServerRunClient`·`AccountSessionState`·`DraftRunSessionState`·`BattleBootstrapper`·`DraftSceneController`에 서버 권위 `OutcomeHistory` 동기화 및 구 서버/오프라인 대비 로컬 증분 폴백 구현(무승부 미추가). `LobbyArt`에 `11×11` 픽셀아트 초록색 별(`Mark.WinStar`)과 빨간색 X(`Mark.LossCross`) 스프라이트 추가, `DraftSceneController.Lobby`의 `RunStatusPanel/Score/History`에 Loss 수 오른쪽부터 순서대로 일렬 배치(0전 미표시, 1~15전 단일 행, 최대 35전 시 우측 영역 내 자연 줄바꿈·비겹침). 서버 `Project333.PvpServer` Release 빌드 오류 0, 검증 사본(`C:\After333Validation`) EditMode 6개 스위트 **90/90 통과**(`draft_run_history_editmode.xml`) + 빨간색 X 교체 후 `UiLocalizationPhase3Tests` **13/13 통과**(`draft_history_cross_editmode.xml`) + Unity GPU 렌더링(`1920×1080`) 시각 확인 완료. `git diff --check` 경고 0, 신규 마이그레이션·신규 에셋·`Draft_VSlice.unity` 변경 없음. 미검증: 실DB 통합 검사(`RunAuthorityChecks`), Play Mode·실기기 화면 확인, 운영 서버 재배포·앱 재빌드, 미커밋 |
| `AG-20261225-07` | Google Antigravity | 게임 시작 씬 `'이어하기'` 버튼 아이콘 교체(사용자 4안 확정): 기존 검·방패(`160×160`) 대신 `StartIcon_StartGame` 쌍둥이 화풍의 교차 검 + 청록 문장 + `PLAY` / `PLAY!` (`256×256` 투명 PNG, `.meta` GUID 유지)로 교체 및 시작 화면 검증 | `Assets/Project333/Resources/Project333/StartScene/Icons/`(`StartIcon_Continue_Normal.png`, `StartIcon_Continue_Pressed.png`), `Tests/EditMode/StartIconMenuTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). `StartIcon_Continue_Normal.png` / `StartIcon_Continue_Pressed.png`를 4안(교차 검 + 청록·금빛 문장 + `PLAY` / `PLAY!` 발광, `256×256` 투명 PNG)으로 교체(`.meta` GUID 무변경)하고 `StartIconMenuTests`의 `256×256` 쌍 회귀 목록에 `StartIcon_Continue` 추가. 검증 사본(`C:\After333Validation`) EditMode 5개 스위트(`StartIconMenuTests`·`GameStartUxImprovementTests`·`GameStartExtraImprovementTests`·`EditableSceneLayoutTests`·`UiLocalizationPhase1Tests`) **56/56 통과**(`continue_icon_editmode.xml`) + `StartIconMenuTests` 추가 케이스 포함 **12/12 통과**(`continue_icon_editmode_v2.xml`) + `GameStart_VSlice` GPU 렌더링(`1920×1080`) 시각 확인 완료. `git diff --check` 경고 0, `.meta` 무변경. 클라이언트 아이콘 자산 전용(서버·`GameStart_VSlice.unity` 무변경). 미검증: Unity Play Mode·실기기 터치·앱 재빌드, 미커밋 |
| `AG-20261225-06` | Google Antigravity | 드래프트 씬 UI 정리(사용자 확정): 현재 덱 목록의 강화 별(레벨)을 카드 이름 바로 오른쪽에 배치, `'이번 런'` 패널에서 진행 막대(`Track`/`Progress`) 및 `33승까지 n승`(`Goal`) 제거, `'직전 전투'` 행에서 `'승리'`/`'패배'` 텍스트를 제거하고 `"직전 전투: [Win/Loss 아이콘]"` 형식으로 좁은 간격 정렬(보너스 `+N GOLD`·무승부 유지, 한/영 대응) | `Runtime/Presentation/Draft/`(`DeckListColumnsView.cs`, `DraftSceneController.Lobby.cs`), `Tests/EditMode/`(`UiLocalizationPhase3Tests.cs`, `DeckListCardHoldPreviewTests.cs`), `docs/draft_pixel_ui.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). `DeckListColumnsView`에서 `ShowLobbyStars()`가 각 카드 줄의 `Row.LobbyStarLevel`을 기록하고 `RefreshLayout()`에서 `CardName` 실제 렌더 너비(`preferredWidth`) 바로 오른쪽에 강화 별을 좌→우 정렬·세로 중앙 배치(좁은 폭·리사이즈 시 자동 재계산 및 행 우측 경계 클램프, 덱 빌딩 비용 열 무영향). `DraftSceneController.Lobby`의 `'이번 런'`(`_recordRoot`)에서 33승 진행 막대(`Track`/`Progress`)와 `33승까지 n승`(`Goal`)을 제거하고, 승/패 행과 `'직전 전투'` 행을 동일 좌측 여백(`4.5%`)으로 재배치. `'직전 전투'`는 `Lobby("last") + ":"` 바로 오른쪽 `12px` 간격에 Win/Loss 아이콘만 표시하고 `'승리'`/`'패배'` 텍스트를 제거(보너스 승리 `+N GOLD`·무승부 텍스트는 아이콘 오른쪽 `12px` 유지, 한/영 실시간 전환 및 리사이즈 대응). 검증 사본(`C:\After333Validation`) EditMode 6개 스위트(`UiLocalizationPhase3Tests`·`DeckListCardHoldPreviewTests`·`DraftSceneVisualStyleTests`·`DeckBuildingImprovementTests`·`BonusDungeonRunClientTests`·`EditableSceneLayoutTests`) **89/89 통과**(`draft_lobby_polish_editmode_v2.xml`) + Unity GPU 렌더링(`1920×1080` 한국어 패배/보너스 승리, `1440×1080` 영어 패배) 시각 확인 완료. `git diff --check` 경고 0, 신규 자산 없음. 클라이언트 UI 전용(서버·`Draft_VSlice.unity` 무변경). 미검증: Unity Play Mode·실기기 화면 확인·앱 재빌드, 미커밋 |
| `AG-20261225-05` | Google Antigravity | 배틀 씬 16번 **펼친 손패의 가독성 개선**(사용자 확정): 보유 카드 수별 부채꼴 각도 자동 조절(`2.5°~10°`), 카드 상단 비용이 항상 보이도록 최소 간격 보장, 선택한 카드 4변 완전 화면 내 표시(상하좌우 클램프 + 적정 확대 상한), 선택한 카드 양옆 이웃 카드 부드러운 밀어냄, 펼친 손패의 전장 하단 가림 최소화(카드 하단 잘림 제거 + 콤팩트 스케일·완만한 호), 기존 접힌/펼친 전환 방식 및 `Battle_VSlice.unity` 유지 | `Runtime/Presentation/Hand/`(`HandPresenterLayout.cs`, `HandPresenter.cs`), `Tests/EditMode/`(`HandPresenterLayoutTests.cs`, 새 `ExpandedHandReadabilityTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). `HandPresenterLayout.ComputeHandLayouts`에 0-GC 통합 배치 추가: (1) 보유 장수별 부채꼴 각도 자동 조절(`1장 0°`, `2장 2.5°` → `10장 10°`, 기존 최대치 준수), (2) 카드 상단 좌측 비용이 가려지지 않도록 최소 간격(`scaledWidth × 0.45`) 보장 + 5~7장 중앙 통로 폭 억제, (3) 미선택 펼친 카드의 최저 모서리가 화면 하단 `+6px` 위에 오도록 최소 상향 + 완만한 호(`4~14px`)·콤팩트 스케일(`0.96→0.74`)로 카드 하단 잘림 제거 및 전장 하단 가림 축소, (4) 선택 카드 4변 완전 화면 내 클램프(`FitSelectedCardInsideViewport`, 최대 높이 `43%` 상한) 및 양옆 이웃 카드 거리 감쇠 밀어냄(`ApplySelectedNeighborPush`, `0.30 × scaledWidth` → `0.62^(d-1)`). 기존 접힌/펼친 전환(`ApplyExpansion` 0.48배)·`Battle_VSlice.unity` 무변경. 검증 사본(`C:\After333Validation`) EditMode 7개 스위트(`ExpandedHandReadabilityTests`·`HandPresenterLayoutTests`·`CompactHandVisualTests`·`HandCardDragLifecycleTests`·`HandDrawPresentationTests`·`HandFullDiscardAndHapticsTests`·`EditableSceneLayoutTests`) **89/89 통과**(`expanded_hand_editmode_v3.xml`) + Unity GPU 렌더링(`1920×1080` 6장/10장/중앙선택, `1440×1080` 10장 끝선택) 시각 확인 완료. 신규 `.meta` 1/1 확인, `git diff --check` 경고 0. 클라이언트 UI 전용(서버·`Battle_VSlice.unity` 무변경). 미검증: Unity Play Mode·실기기 손가락 조작감·앱 재빌드, 미커밋 |
| `AG-20261225-04` | Google Antigravity | 배틀 씬 15번 중 **관통 공격 대상 표시 개선**(사용자 범위 확정): 관통 보유 유닛(`HasActivePiercing`)으로 공격 대상을 드래그 호버할 때 실제 관통 규칙(`AG-20261220-09`: 근접 관통은 전열 공격 시 후열만, 원거리 관통은 전열↔후열 양방향, 침묵 시 비활성, `CanBeAffected` 반영)에 따라 뒤쪽 관통 대상 타일에 별도 픽셀 문양(`»` 관통 화살표 + 주황/금적색 보조 테두리) 표시(상대 의도 화살표 비노출·`Battle_VSlice.unity` 무변경) | `Runtime/Presentation/Battle/`(새 `BattlePiercingPreviewResolver.cs` + `.meta`, 새 `TilePiercingPreviewOverlay.cs` + `.meta`, `BattleHighlightState.cs`, `BattleUiFormatter.cs`, `BattlePlayerInputController.cs`, `TileTextView.cs`), `Tests/EditMode/`(새 `BattlePiercingPreviewTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). `BattlePiercingPreviewResolver`가 `AttackService.CanPierceFromTargetRow`를 그대로 참조해 실제 관통 피해 대상(생존·비봉인, 은신 포함, 근접 전열→후열 전용·원거리 양방향·침묵 비활성)을 판정. 사용자 피드백 반영으로 원거리 관통이 후열을 겨눌 때도 실제 투사체 진행 방향에 맞춰 상대 전장에서는 항상 전열→후열(`»`, 좌→우) 방향으로 표시. `TilePiercingPreviewOverlay`가 `TileBackground` 위에 9-slice 픽셀 주황·금빛 모서리 괄호 테두리와 `»` 이중 꺾쇠 픽셀 문양(`FilterMode.Point`, `raycastTarget=false`, 타일 안쪽 진입 변 고정)을 표시하며 `BattlePlayerInputController.HighlightDragAttackTargets`와 연동(상대 의도 `PublishLiveIntent` 무변경). 검증 사본(`C:\After333Validation`) EditMode 5개 스위트(`BattlePiercingPreviewTests`·`PiercingTests`·`BattlePlayerInputControllerTests`·`BattleUiFormatterTests`·`EditableSceneLayoutTests`) **96/96 통과**(`piercing_preview_editmode_v4.xml`) + GPU 렌더링 시각 확인 완료. 신규 `.meta` 3/3 확인, `git diff --check` 경고 0. 클라이언트 UI 전용(서버·`Battle_VSlice.unity` 무변경). 미검증: Unity Play Mode·실기기 드래그 체감·앱 재빌드, 미커밋 |
| `AG-20261225-03` | Google Antigravity | 배틀 씬 7번 턴 종료 버튼 개선(사용자 확정): 기존 픽셀 버튼 디자인(`PixelEndTurnButton.png`) 유지, 버튼 크기(`146×88`) 및 실제 터치 영역(`160×128`, 상대 타일 비겹침) 확대, 다국어화(한국어 `턴 종료` / 영어 `END TURN`, 실시간 언어 전환), 상대 턴 채도·밝기 저하 + 내 턴 밝은 금빛 테두리 강조(`BattleEndTurnButton.shader`), 턴 종료 요청 직후 즉각적인 눌림 효과 | `Resources/Project333/Localization/ui_{ko,en}.json`, `Resources/Project333/BattleScene/`(새 `BattleEndTurnButton.shader` + `.meta`), `Runtime/Presentation/Battle/`(새 `BattleEndTurnButtonView.cs` + `.meta`, `BattleScreenPresenter.cs`), `Tests/EditMode/`(새 `BattleEndTurnButtonTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). `ui_{ko,en}.json`에 `battle.end_turn_button`(`턴 종료`/`END TURN`) 추가. `BattleEndTurnButtonView`가 기존 `PixelEndTurnButton.png`에서 9-slice 스프라이트를 런타임 생성해 원본 픽셀 프레임·모서리 디자인을 유지하면서 표시 크기(`146×88`, 기존 `125×68` 대비 +51%)와 실제 터치 영역(`raycastPadding` 확장 `160×128`, 상대 후열 타일 `164px` 여백과 비겹침)을 확대. `BattleEndTurnButton.shader`로 내 턴에는 금빛 테두리를 밝게 강조(`_RimBoost=0.72`, `_Saturation=1.08`), 상대 턴에는 채도·밝기를 명확히 낮춤(`_Saturation=0.22`, `_Brightness=0.56`). `BattleScreenPresenter.EndTurnFromUi()` 직후 `TriggerRequestPressFeedback()`으로 즉각적인 눌림 애니메이션(`0.91x`·`-4px`·`0.17s` 펄스, 터치 박스 고정) 재생 및 `After333Localization.LanguageChanged` 실시간 언어 전환 반영. 검증 사본(`C:\After333Validation`) EditMode 7개 스위트(`BattleEndTurnButtonTests`·`BattlePlayerInputControllerTests`·`UiLocalizationPhase4Tests`·`EditableSceneLayoutTests`·`BoardResponsiveLayoutTests`·`BattleTurnIndicatorTests`·`BattleTurnTimerArenaViewTests`) **106/106 통과**(`end_turn_button_editmode_v2.xml`) + Unity GPU 렌더링 5상태 시각 확인 완료. 신규 `.meta` 3/3 확인, `git diff --check` 경고 0. 클라이언트 UI 전용(서버·`Battle_VSlice.unity`·`PixelEndTurnButton.png` 원본 무변경). 미검증: Unity Play Mode·실기기 터치 체감·앱 재빌드, 미커밋 |
| `AG-20261225-02` | Google Antigravity | 배틀 씬 5번 턴 표시 디자인 및 다국어화(사용자 확정): `TURN n`은 모든 언어에서 유지하고 뒤의 턴 주체만 다국어화(`TURN 6 · 내 턴` / `TURN 6 · 상대 턴` / `TURN 6 · MY TURN` / `TURN 6 · OPPONENT`), 작은 픽셀 프레임(내 턴 청록색·상대 턴 붉은색, 한국어 지원 픽셀 폰트 `NeoDunggeunmoPro`, 상대 손패·설정 버튼·상단 타일 영역 분리, 실시간 언어 전환 반영, 기존 내 턴 시작 배너와 진동 유지) | `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/Battle/BattleRichTextStyler.cs`, `Runtime/Presentation/HUD/`(새 `BattleTurnIndicatorFrame.cs` + `.meta`, `ResourceBarTextView.cs`), `Tests/EditMode/`(새 `BattleTurnIndicatorTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). `ui_{ko,en}.json`에 `battle.turn_owner_mine`(`내 턴`/`MY TURN`)·`battle.turn_owner_opponent`(`상대 턴`/`OPPONENT`) 추가, `BattleRichTextStyler`에서 모든 언어 공통 `TURN n` + 다국어 턴 주체 포맷 및 청록/붉은 리치 텍스트 스타일링 구현. `BattleTurnIndicatorFrame`으로 9-slice 픽셀 프레임(`FilterMode.Point`, 모따기 코너·베벨·좌측 다이아몬드 표시)과 한국어 지원 픽셀 폰트(`CardFaceTmpResources.CardFontAsset`, `NeoDunggeunmoPro`)를 런타임 부착하고 상대 손패·설정 버튼·상단 타일 영역과 분리(SafeArea·`BoardPresenter` 좌측 경계 반영). `ResourceBarTextView`에 `After333Localization.LanguageChanged` 구독을 추가해 전투 중 언어 전환 시 즉시 갱신. 검증 사본(`C:\After333Validation`) EditMode 7개 스위트(`BattleTurnIndicatorTests`·`UiLocalizationPhase4Tests`·`BattleRichTextStylerTests`·`BattleUiFormatterTests`·`EditableSceneLayoutTests`·`BoardResponsiveLayoutTests`·`BattleTurnTimerArenaViewTests`) **68/68 통과**(`turn_indicator_editmode_v2.xml`) + Unity GPU 렌더링(`1920×1080` 한/영 4상태, `1440×1080` 좁은 비율) 시각 확인 완료. 신규 `.meta` 2/2 확인, `git diff --check` 경고 0. 클라이언트 UI 전용(서버·`Battle_VSlice.unity`·내 턴 시작 배너/진동 무변경). 미검증: Unity Play Mode·실기기 화면/입력·앱 재빌드, 미커밋 |
| `AG-20261225-01` | Google Antigravity | 배틀 씬 6번 턴 제한 시간 연출 개편(사용자 확정 v9): 기존 상단 박스 대신 배경(`BattleBackground.png`) 최외곽 지정 석판 틈에서 은은한 빛이 시계 반대 방향으로 줄어드는 커스텀 UI 셰이더(`BattleTurnTimerBorder.shader` + `TurnTimerBorderMask.png`) + 상단 중앙 순수 모래 낙하 픽셀아트 모래시계(`TurnTimerHourglassSheet.png`, 26컷) 및 숫자 구현(20~5초 초과 주황 / 5초 이하 자연스러운 빨강, 내·상대 턴 공통, 기존 10초 째깍 소리·멀리건 타이머·서버 판정 유지) | `Tools/Art/BuildBattleTurnTimerAssets.py`, `Tools/Art/TurnTimerBorderSourceMask.png`, `Resources/Project333/BattleScene/`(새 `TurnTimerBorderMask.png`, `TurnTimerHourglassSheet.png`, `BattleTurnTimerBorder.shader` + `.meta`), `Runtime/Presentation/Battle/`(새 `BattleTurnTimerArenaView.cs` + `.meta`, `BattleScreenPresenter.cs`, `BattleBootstrapper.cs`), `Editor/`(새 `Project333BattleTurnTimerAssetImporter.cs` + `.meta`), `Tests/EditMode/`(새 `BattleTurnTimerArenaViewTests.cs` + `.meta`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-25). `BuildBattleTurnTimerAssets.py`로 `TurnTimerBorderMask.png`(`960×540` 선형 4채널 마스크)와 `TurnTimerHourglassSheet.png`(`336×192`, `7×4` 격자 순수 `48×48` 26컷, 모바일 `maxTextureSize 512` 안전) 생성 후 검증 사본(`C:\After333Validation`) Unity 배치모드 `Project333BattleTurnTimerAssetImporter.ImportAssets`로 `.meta` 6종·26스프라이트 동기화. `BattleBootstrapper`는 일반 턴(`!isMulligan`)에서 기존 상단 박스(`_onlineTurnTimerCanvasGroup`)를 숨기고 `BattleTurnTimerArenaView`를 매 프레임 부드럽게 구동하며, 멀리건 타이머·마지막 10초 `TurnTimerTick`·서버 판정은 그대로 유지. 검증 사본 GPU 렌더링(`1920×1080` 17초/4초, `2340×1080` 12초)으로 v9 확정안과 테두리 정렬·색감·`144px` 모래시계·`52pt` 숫자 일치 확인. EditMode 5개 스위트(`BattleTurnTimerArenaViewTests`·`NoticeCoverageTests`·`BattleMulliganDesignTests`·`EditableSceneLayoutTests`·`BoardResponsiveLayoutTests`) **60/60 통과**(`turntimer_editmode_final.xml`), 신규 `.meta` 누락 0, `git diff --check` 경고 0. 클라이언트 연출 전용(서버 무변경, `Battle_VSlice.unity` 무변경). 미검증: Unity Play Mode·실기기 화면/성능·앱 재빌드, 미커밋 |
| `CDX-20261225-03` | Codex | 배틀 양쪽 타일을 자원·END 가까이 이동 | BoardResponsiveLayout, ResourceBarTextView, BoardResponsiveLayoutTests, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**(2026-12-25). 1080 높이 기준 양쪽 여백 224→164, 중앙 공간 확대, 넓은 화면에서도 가장자리 UI에 맞춤. 자원 증감 숫자는 기존 폭 안에 자동 맞춤. Release 서버·AiChecks 빌드 성공(기존 경고 있음), --opening-gold-only 통과. 격리 Unity EditMode 67/67 통과(Play 전환 포함, TestResults/cdx253_sides.xml). 9개 해상도 모의 전투 및 노치·화면 복원 시 20개 타일과 UI 영역 겹침 0건, END 여유 1080 높이 기준 14px. 캡처 cdx253_sides-images. 메타·사본 일치와 diff 확인. 앱 빌드·실기기 입력·실서버 미검증. 커밋·배포 없음. |
| `CDX-20261225-02` | Codex | 배틀 1번 화면 비율별 전장·좌우 UI 입력 영역 분리 | Presentation/Battle, HUD/ResourceBarTextView, EditMode 전장 배치, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**(2026-12-25). 좌우 자원·덱·END 여백 확보, 중앙 간격 우선 축소, 턴 표시와 END 안전 영역 적용, 좁은 타일의 스탯 막대 폭 제한. 기존 전투 규칙·버튼 동작 유지. Release 서버·AiChecks 빌드 성공(기존 경고 있음), AiChecks --opening-gold-only 통과. C:\After333Validation Unity 6000.3.12f1 EditMode 136/136 통과(Play 전환 및 임시 모의 전투 포함, TestResults/cdx252_layout.xml). 7개 해상도와 좌우 노치 모의 배치, 1920 복원 시 20개 타일과 양쪽 덱·자원·턴 표시·END 경계 겹침 0건(cdx252_layout-images). 기존 OnValidate 경고 있음. 수정 6파일 사본 일치·메타 확인, diff 검사 통과. 앱 빌드·실기기 터치·실서버 미검증. 커밋·배포 없음. |
| `CDX-20261225-01` | Codex | 드래프트 전투 준비 UI·안전·최적화 | Draft, Settings, UI, Localization, EditMode, docs/draft_pixel_ui.md, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**(2026-12-25). 드래프트 ①~④·⑥~⑪·⑭·⑯·⑱·⑲·㉑·㉒(헤더 시간만)·㉔. 요일 던전에서 일반 런 포기 차단, 전술 지도와 촛불, 공용 Win/Loss 및 서버 확정 골드, 덱 통계·강화 별, 매칭 및 오류·뒤로가기, 갱신 최적화. 배경 가림·아이콘 겹침과 다국어 검사 보완 후 C:\After333Validation EditMode 202/202 통과(cdx251_done.xml, 모의 캡처 포함). 신규 .meta GUID 3/3 및 diff 검사 통과. [상세](docs/draft_pixel_ui.md). PlayMode·실기기 입력/성능·실서버 매칭 및 보상·앱 빌드 미검증. 커밋·배포 없음. |
| `CDX-20261224-03` | Codex | 덱 배경 촛불 애니메이션 | Draft, UI 셰이더, EditMode, docs/deck_building_pixel_ui.md, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**(2026-12-24). DeckCandlelight 셰이더로 10개 불꽃 및 광량 변화, 미지원 시 정적 배경. 격리 EditMode 93/93 통과(cdx243_first.xml). 동일 프레임 대기 대신 프레임 진행 후 캡처 1/1 통과(cdx243_second.xml), 1920×1080 모의 화면에서 네 촛불 영역 모두 변화, 외부 차이 0픽셀. 신규 .meta GUID·diff 검사 통과. PlayMode·모바일 실기기 성능 미검증. 커밋·배포 없음. |
| `CDX-20261224-02` | Codex | 덱 빌딩 가장자리 촛불·마법 입자 및 유형 아이콘+장수 | Draft, UI, EditMode, docs/deck_building_pixel_ui.md, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**(2026-12-24). 덱 전용 촛불·마법 입자 정적 배경, 유형 아이콘+숫자만 표시. 임시 캡처 스크립트 컴파일 오류 수정 후 격리 EditMode 93/93 통과(cdx242_third.xml), 모의 덱 3개 화면비 캡처. 기존 .meta GUID 유지, diff 검사 통과. PlayMode·실기기 미검증, 커밋·배포 없음. |
| `CDX-20261224-01` | Codex | 덱 빌딩 ①~⑤·⑦~⑱ | Presentation/Draft·Settings·Localization, UI 리소스·한영, EditMode, docs/deck_building_pixel_ui.md, PROGRESS | main / C:\Project_333 | **소스 완료·격리 검증, 예약 해제**(2026-12-24). 마법 도서관·고정 두 줄 안내·덫 발동 비용·0 유지 그래프(평균 없음)·리롤/완성 연출·중복 터치 방지·통신 오류 시 덱 유지/재시도·뒤로가기·요일 초기화 대응. ⑥ 제외. 언어 전환 시 파괴된 뷰 참조 및 오류 후 강조 상태 수정 후 C:\After333Validation EditMode 182/182 통과(cdx241_fourth.xml), 모의 화면 3개 비율 캡처, 신규 .meta 3/3 및 GUID·diff 검사 통과. 미검증 범위는 PlayMode·실기기·운영 통신·실제 자정 전환·앱 빌드. 커밋·배포 없음. |
| `CDX-20261223-01` | Codex | 게임 시작 씬 ②③④⑤⑥⑦⑧⑨⑩⑬ · 메뉴/계정/재화/튜토리얼/로고 연출·티켓 부족 안내·저장 로그인 중복 조회 제거 | `Runtime/Presentation` 시작 화면 관련 코드, `Resources/Project333/Localization/ui_{ko,en}.json`, `Resources/Project333/StartScene` 아이콘 8종·TitleEmbers, `Tests/EditMode`, `docs/start_menu_pixel_ui.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-24). 시작 상태별 아이콘·계정 진행도·던전 완료·팩 수량·상단/튜토리얼·로고 연출·재화 탭 표시 적용. 새 런 티켓 부족 시 상점/요일 던전/닫기 안내. 저장 세션 정상 복원 시 `/server/status` 2회→1회, `/me` 후 동의·프로필 병렬 조회. `C:\After333Validation` EditMode 220/225 통과(`cdx231_final.xml`). 실패 5건은 기존 `cc1905a.xml`과 동일한 ⑪ 로고/로그인 위치 검사. ⑪·⑭ 배치 유지. 3개 화면비 × 6상태 캡처(`cdx231_final-images`), 신규 `.meta` 12/12, diff 검사 통과. 미검증 범위는 PlayMode·실기기 씬 이동·실제 Google 로그인과 운영 통신·앱 빌드. 서버 변경·배포·커밋 없음. 후속 실기기 확인 권장 |
| `AG-20261223-06` | Google Antigravity | 제트팩(`비행`)·비급:흡성대법(`흡혈`)·천살성(`버서커`)·네크로노미콘(`소생`) 등으로 부여받은 특수효과를 전투 타일 롱프레스 미리보기 카드 효과 텍스트에 함께 표시(한/영 전환·실시간 갱신·침묵/소생 취소선·고유 소생 중복 방지·스텝 노치 래핑 호환) | `Runtime/Presentation/Localization/CardLocalizedFaceOverlay.cs`, `Runtime/Presentation/Battle/TileTextView.cs`, `Tests/EditMode/`(`CardLocalizedFacePilotTests.cs`, `TileCardPreviewTests.cs`), `docs/battle_rules.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-23). `CardFaceEffectDisplayFlags`에 `GrantedFlying`/`GrantedLifeSteal`/`GrantedBerserker`/`GrantedRevive`를 추가해 롱프레스 미리보기 카드 효과 하단에 녹색 굵은 글씨(`<color=#126B30><b>...</b></color>`)로 함께 표시(빈 효과 카드·기존 효과 카드·소생 소진+부여·침묵 해제·고유 소생 중복 방지·스텝 노치 래핑 호환). 검증 사본(`C:\After333Validation`) GPU 렌더링 캡처로 `고블린`·`케르베로스`·`용사`·`스켈레톤` 4종 시각 검수 완료, EditMode 6개 스위트 **109/109 통과**(`ag20261223_06_granted_effects_editmode_v2.xml`), `git diff --check` 경고 0. 클라이언트 표시 전용(서버 무변경). 미검증: Unity Editor Play/실기기 화면 확인·앱 재빌드, 미커밋 |
| `AG-20261223-05` | Google Antigravity | 전투 타일 롱프레스 미리보기 카드 효과 텍스트에 취소선(`<s>`) 적용: **침묵(`IsErasure`)** 상태일 때 효과 전체 취소선, **소생(`Revive`)** 발동 후 남은 소생이 없을 때(`ReviveUsed && !HasGrantedRevive`) `소생`/`Revive` 키워드 취소선(재부여 시 해제, 한/영 및 실시간 갱신 지원, `CardFaceTmpResources` 취소선 폰트 메트릭 보정) | `Runtime/Presentation/Localization/`(`CardFaceTmpResources.cs`, `CardLocalizedFaceOverlay.cs`), `Runtime/Presentation/Battle/TileTextView.cs`, `Tests/EditMode/`(`CardLocalizedFacePilotTests.cs`, `TileCardPreviewTests.cs`), `docs/battle_rules.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-23). `CardFaceTmpResources` 취소선 메트릭(`strikethroughOffset=0.50*capLine`, `strikethroughThickness>=0.11*pointSize`) 및 붉은 취소선(`#B52020`) + 비활성 회갈색 텍스트(`#635B52`) 대비를 Unity GPU 캡처로 시각 검수 완료(짧은 `소생` 및 멀티라인 `용사` 모두 선명). 검증 사본(`C:\After333Validation`) EditMode 6개 스위트(`CardLocalizedFacePilotTests`·`TileCardPreviewTests`·`FrameRatePerformanceOptimizationTests`·`ReviveTests`·`OccupantSpecialEffectTooltipCatalogTests`·`OccupantStatusTooltipCatalogTests`) **107/107 통과**(`ag20261223_05_strikethrough_editmode_v3.xml`), `git diff --check` 경고 0. 클라이언트 표시 전용(서버 무변경). 미검증: Unity Editor Play/실기기 화면 확인·앱 재빌드, 미커밋 |
| `AG-20261223-04` | Google Antigravity | 네크로노미콘(`Necronomicon`) 출정으로 `소생`을 부여받은 선택 유닛에 재생되는 **보라색 기운 강화 VFX**(`Presentation/StatIncrease/Revive.png` 10컷, ENDESGA 64 보라 팔레트, `OccupantStatIncreaseKind.Revive`) 제작·연동(로컬·온라인·재부여 공통 자동 재생) | `Tools/Art/PixelStyle/Vfx/StatIncrease/stat_increase_vfx.py`, `Resources/Project333/Presentation/StatIncrease/Revive.png`(+`.meta`), `Runtime/Presentation/Battle/OccupantStatIncreaseVfx.cs`, `Editor/Project333NecronomiconCardBuilder.cs`, `Tests/EditMode/`(`StatIncreaseAuraAssetTests.cs`, `WeaponSystemTests.cs`), `docs/battle_rules.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-23). `stat_increase_vfx.py`로 `Revive.png`(`3200×416`, 10컷, ENDESGA 64 보라 팔레트) 생성 및 검증 사본(`C:\After333Validation`) Unity 배치모드 `Project333NecronomiconCardBuilder.Build`로 10컷 슬라이스(`.meta`) 동기화 완료. EditMode `StatIncreaseAuraAssetTests`·`OccupantStatIncreasePresentationTests`(GPU `RenderTileCrop` 포함)·`AttackIncreaseSoundTests`·`WeaponSystemTests`(신규 `Necronomicon_GrantRevive_PlaysPurpleAuraVfxOnChosenUnit` 포함) **33/33 통과**(`ag20261223_04_revive_aura_editmode_v2.xml`), `git diff --check` 경고 0, `AGENTS.md` 23,702B, `.meta` 누락 0. 클라이언트 연출 전용(서버 무변경). 미검증: Unity Editor Play/실기기 화면 확인·앱 재빌드, 미커밋 |
| `AG-20261223-03` | Google Antigravity | 신규 판타지 레어 원거리 마법 무기 **네크로노미콘(`Necronomicon`)** 정식 구현·등록(마나 4, 원거리 마법, 공격력 24 / 내구도 2, 강화 +1/+2/+3 누적 → Lv.3 30, `무기, 출정: 마스터를 제외한 유닛 하나에게 소생을 부여한다.`, 드래프트·보상 On) + 부여 `소생`(`HasGrantedRevive`, 아군·상대 유닛 가능/활성 소생 보유 제외/부활 후 재부여 가능/합법 대상 없을 시 대상 없이 장착 허용) + 45° 대각선 펼침 마스터 장착 모션(`MasterWeapon_Necronomicon.asset`) + 원거리 어두운 에너지볼 투사체 VFX(`NecronomiconDarkOrbVfx`) + 공용/온라인/서버/AI/입력/툴팁/다국어/테스트/문서 일괄 반영 | `Runtime/Domain/Cards/`(새 `NecronomiconRules.cs`, `WeaponRules.cs`, `DeployRules.cs`, `OccupantState.cs`), `Runtime/Infrastructure/Data/`(`CardDatabaseValidator.cs`), `Runtime/Application/`(`Commands/CastWeaponSpellCommand.cs`, `Services/DeployEffectService.cs`, `Services/SpellService.cs`, `Services/BattleCommandProcessor.cs`, `Services/AiActionGenerator.cs`, `Services/AiBattleStateCopy.cs`, `Services/AiBattleSimulation.cs`, `Services/AiDecisionService.cs`, `Gateways/OnlineBattleGateway.cs`, `Online/BattleStateView*.cs`), `Runtime/Presentation/Battle/`(새 `NecronomiconPresentationAssets.cs`, 새 `NecronomiconDarkOrbVfx.cs`, `BattleBootstrapper.cs`, `BattlePlayerInputController.cs`, `OccupantSpecialEffectTooltipCatalog.cs`), `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`, `Resources/Project333/`(`Data/cards.json`, `Localization/cards_{ko,en}.json`, `CardArtwork/Necronomicon.png`, 새 `BoardVisuals/MasterWeapon_Necronomicon.asset`, 새 `Presentation/Necronomicon/*`), `ScriptableObjects/StarterTen/`(새 `Cards/Necronomicon.asset`, `StarterTenCardCatalog.asset`), `Assets/Unit/Master/Weapons/Necronomicon/`, `Tools/Art/`(`BuildCustomPixelFantasyWeapons.py`, `CustomWeapons/Necronomicon.png`, 새 `PixelStyle/Vfx/NecronomiconDarkOrb/*`), `Editor/`(새 `Project333NecronomiconCardBuilder.cs`), `Tests/EditMode/`(`WeaponSystemTests.cs`, `CardLocalizedFacePilotTests.cs`, `CardUpgradeRulesTests.cs`), `docs/`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-23). `after333_pixel_style.py check --vfx` 2종(`DarkOrbSheet.png`·`DarkBurstSheet.png`) PASS, 검증 사본(`C:\After333Validation`) Unity 배치모드 `Project333NecronomiconCardBuilder.Build`로 `Necronomicon.asset`·카탈로그·슬라이스 애니메이션·`MasterWeapon_Necronomicon.asset`·VFX `.meta` 생성·동기화 완료. EditMode 12개 스위트(신규 `Necronomicon_DeployGrantRevive_Upgrades_Tooltips_OnlineDto_AndDarkOrbVfx` 및 `DeployTests`·`ReviveTests`·`CardDatabaseValidatorTests`·`CardLocalizedFacePilotTests`·`CardUpgradeRulesTests`·`RewardCardEligibilityTests`·`BattlePlayerInputControllerTests` 등) **324/324 통과**(`ag20261223_03_necronomicon_editmode.xml`). `PvpServer`·`AiChecks` Release 빌드 오류 0, `AiChecks` 4종(`--opening-gold-only`, `--counter-disable-only`, `--placement-spread-only`, `--stun-freeze-only`) PASS, `git diff --check` 신규 경고 0, `AGENTS.md` 23,702B, `.meta` 누락 0. 미검증: Unity Play/실기기 화면 확인·온라인 PvP 실전·운영 서버 재배포·앱 재빌드, 미커밋 |
| `AG-20261223-03` | Google Antigravity | 소림 방장(`ShaolinAbbot`)·아미 방장(`EmeiAbbot`) 염주 목걸이 도트 정리(사용자 확정 최초안): 본체와 동일한 15×15px 균일 격자 + ENDESGA 64 붉은 염주 3색(`#891e2b`/`#c42430`/`#ea323c`)으로 `Idle`·`Run`·`Attack`·`Death` 총 8개 시트 교체(`.meta` GUID 유지; 고해상도 그라데이션 제거 85~107색→10~12색, 우측 검정 외곽선 복원, `Run[0]` 이중 겹침 수정) | `Assets/Unit/ShaolinAbbot/{Idle,Run,Attack,Death}.png`, `Assets/Unit/EmeiAbbot/{Idle,Run,Attack,Death}.png`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-23). 검증 사본(`C:\After333Validation`) `CardBoardVisualAssetTests` **7/7 통과**(`abbot_beads_editmode.xml`), `.meta` 무변경(GUID 유지). 클라이언트 스프라이트 자산 전용(서버 무변경). 미검증: Play Mode·실기기 화면 확인, 앱 재빌드, 미커밋 |
| `AG-20261223-02` | Google Antigravity | 마검(`DemonicSword`) 희귀도를 **유니크(`Unique`) → 레어(`Rare`)**로 변경(`cards.json`, `DemonicSword.asset`, `DemonicSwordRules.cs`, `CardDatabaseValidator.cs`, 테스트, 규칙/카탈로그 문서 일괄 반영; `CardArtwork/DemonicSword.png` 보석 색상 안내) | `Resources/Project333/Data/cards.json`, `ScriptableObjects/StarterTen/Cards/DemonicSword.asset`, `Runtime/Domain/Cards/DemonicSwordRules.cs`, `Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Tests/EditMode/WeaponSystemTests.cs`, `docs/`(`battle_rules.md`, `card_catalog.md`, `conversation_decisions.md`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-23). 검증 사본(`C:\After333Validation`) EditMode `WeaponSystemTests`·`CardDatabaseValidatorTests`·`RewardCardEligibilityTests`·`CardUpgradeRulesTests`·`CardLocalizedFacePilotTests` **197/197 통과**(`ag20261223_02_demonic_rare_editmode.xml`), `PvpServer`·`AiChecks` Release 빌드 오류 0, `AiChecks --opening-gold-only` PASS, `git diff --check` 경고 0. `CardArtwork/DemonicSword.png` 하단 보석은 사용자 직접 제작 자산이므로 미수정(유니크 빨강 유지, 교체 안내). 미검증: Play/실기기 화면 확인·운영 서버 재배포·앱 재빌드, 미커밋 |
| `AG-20261223-01` | Google Antigravity | 광선검(`Lightsaber`) 장착 마스터의 공격·반격 전용 붉은 플라즈마 레이저 참격 VFX(`LightsaberSlashSheet.png`, 6컷 `3072×512`, ENDESGA 64 순백 코어·네온 레드 플라즈마 6색, 플라즈마 스파크·절단흔) 제작·설치 및 `SangunClawSlashVfx`·`BattleBootstrapper` 연결(내구도 1→0 파괴 마지막 타격 포함, 로컬·온라인 공통) | `Assets/Project333/Resources/Project333/Presentation/Lightsaber/LightsaberSlashSheet.png`(+폴더/PNG `.meta`), `Runtime/Presentation/Battle/`(`SangunClawSlashVfx.cs`, `BattleBootstrapper.cs`), `Tests/EditMode/WeaponSystemTests.cs`, `Tools/Art/PixelStyle/Vfx/LightsaberSlash/lightsaber_slash_vfx.py`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-23). `after333_pixel_style.py check --vfx` PASS, 검증 사본(`C:\After333Validation`) `WeaponSystemTests`(신규 `Lightsaber_MasterAttackAndCounterattack_UseLightsaberSlashVfxAndLoadsSixFrames` 포함)·`HeroTests` **33/33 통과**(`lightsaber_vfx_editmode.xml`), `git diff --check` 경고 0, 신규 `.meta` 2/2 확인. 클라이언트 연출 전용(서버 무변경). 미검증: Play Mode·실기기 화면 확인, 앱 재빌드, 미커밋 |
| `AG-20261222-03` | Google Antigravity | 마검(`DemonicSword`) 장착 마스터의 공격·반격 전용 검붉은 검기 VFX(`DemonicSwordSlashSheet.png`, 6컷 `3072×512`, ENDESGA 64 어두운 검붉은 5색·섬광 제거 v2 확정본) 제작·설치 및 `SangunClawSlashVfx`·`BattleBootstrapper` 연결(내구도 1→0 파괴 마지막 타격 포함, 로컬·온라인 공통) | `Assets/Project333/Resources/Project333/Presentation/DemonicSword/DemonicSwordSlashSheet.png`(+폴더/PNG `.meta`), `Runtime/Presentation/Battle/`(`SangunClawSlashVfx.cs`, `BattleBootstrapper.cs`), `Tests/EditMode/WeaponSystemTests.cs`, `Tools/Art/PixelStyle/Vfx/DemonicSwordSlash/demonic_sword_slash_vfx.py`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-22). `after333_pixel_style.py check --vfx` PASS, 검증 사본(`C:\After333Validation`) `WeaponSystemTests`(신규 `DemonicSword_MasterAttackAndCounterattack_UseDemonicSwordSlashVfxAndLoadsSixFrames` 포함)·`HeroTests` **32/32 통과**(`demonic_sword_vfx_editmode.xml`), `git diff --check` 경고 0, 신규 `.meta` 2/2 확인. 클라이언트 연출 전용(서버 무변경). 미검증: Play Mode·실기기 화면 확인, 앱 재빌드, 미커밋 |
| `AG-20261222-02` | Google Antigravity | 성검(`HolySword`) 장착 마스터의 공격·반격 시 공통 검흔(`WhiteDiagonalSlashSheet`) 대신 용사(`Hero`)의 성검 검흔 VFX(`HeroHolySlashSheet`) 재생(내구도 1→0 파괴 마지막 타격 포함, 로컬·온라인 공통) | `Runtime/Presentation/Battle/`(`SangunClawSlashVfx.cs`, `BattleBootstrapper.cs`), `Tests/EditMode/WeaponSystemTests.cs`, `docs/battle_rules.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-22). 검증 사본(`C:\After333Validation`) EditMode `WeaponSystemTests`(신규 `HolySword_MasterAttackAndCounterattack_UseHeroHolySlashVfxInsteadOfCommonSlash` 포함)·`HeroTests`·`SangunTests`·`OrcWarchiefTests` **35/35 통과**(`ag20261222_02_holysword_vfx_editmode_v2.xml`), `git diff --check` 경고 0. 클라이언트 연출 전용(서버 무변경). 미검증: Unity Play/실기기 화면 확인·앱 재빌드, 미커밋 |
| `AG-20261222-01` | Google Antigravity | 신규 특수효과 **정화(`Purify`)** 구현(언데드 일반 공격·근접 반격·관통 시 피해 계산 직전 침묵, 툴팁 `<b>침묵</b>` 굵게·침묵 툴팁 자동 동반) + 무기 `흡혈`/`정화` 특성 지원 + **마검(`DemonicSword`)**·**성검(`HolySword`)** 정식 등록 및 마스터 무기 애니메이션 구축(마검: 커스텀 `PixelFantasy` 룬블레이드, 성검: 용사 `Hero` 빛나는 검 12× 추출; 사용자 제공 `CardArtwork/{DemonicSword,HolySword}.png` 반영) | `Runtime/Domain/Cards/`(새 `PurifyRules.cs`, `DemonicSwordRules.cs`, `HolySwordRules.cs`, `WeaponRules.cs`, `EquippedWeaponState.cs`, `OccupantState.cs`, `UnitState.cs`), `Runtime/Infrastructure/Data/`(`UnitCardDefinition.cs`, `UnitCardDefinitionAsset.cs`, `WeaponSpellCardDefinition.cs`, `WeaponSpellCardDefinitionAsset.cs`, `JsonCardDefinitionDatabase.cs`, `CardDatabaseValidator.cs`), `Runtime/Application/`(`ErasureService.cs`, `AttackService.cs`, `PlayCardService.cs`, `SpellService.cs`, `Online/*`, `Services/AiPositionEvaluator.cs`), `Runtime/Presentation/`(`Battle/OccupantSpecialEffectTooltipCatalog.cs`, `Battle/OccupantStatusTooltipCatalog.cs`, `OwnedCards/OwnedCardEffectTextFormatter.cs`), `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`, `Resources/Project333/`(`Data/cards.json`, `Localization/cards_{ko,en}.json`, `CardArtwork/{DemonicSword,HolySword}.png`, 새 `BoardVisuals/MasterWeapon_{DemonicSword,HolySword}.asset`), `ScriptableObjects/StarterTen/`(새 `Cards/{DemonicSword,HolySword}.asset`, `StarterTenCardCatalog.asset`), `Assets/Unit/Master/Weapons/{DemonicSword,HolySword}/`, `Tools/Art/`(`BuildCustomPixelFantasyWeapons.py`, `CustomWeapons/{DemonicSword,HolySword}*.png`), `Editor/`(새 `Project333FantasyWeaponsCardBuilder.cs`), `Tests/EditMode/`(`WeaponSystemTests.cs`, `CardLocalizedFacePilotTests.cs`, `CardUpgradeRulesTests.cs`), `docs/`(`battle_rules.md`, `special_effects.md`, `meta_rules.md`, `card_catalog.md`, `card_details.md`, `conversation_decisions.md`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-22). `PvpServer`·`AiChecks` Release 빌드 경고 0·오류 0, `AiChecks` `--opening-gold-only`·`--counter-disable-only`·`--placement-spread-only`·`--stun-freeze-only` PASS. 검증 사본(`C:\After333Validation`) Unity 배치모드 `Project333FantasyWeaponsCardBuilder.Build`로 `DemonicSword`/`HolySword` 카드·카탈로그·슬라이스 애니메이션·`MasterWeapon_{DemonicSword,HolySword}.asset` 생성·동기화 완료. EditMode 13개 스위트(신규 `Purify`/`DemonicSword`/`HolySword` 전투·강화·툴팁·로컬라이제이션·온라인 DTO 및 `CardUpgradeRulesTests`·`RewardCardEligibilityTests`·`CardLocalizedFacePilotTests` 포함) 1차 `CardUpgradeRulesTests` 고정 목록 갱신 후 **297/297 통과**(`ag20261222_01_final_editmode_v2.xml`). `git diff --check` 신규 경고 0, `AGENTS.md` 23,702B, `.meta` 누락 0. 미검증: Unity Play/실기기 화면 확인·온라인 PvP 실전·운영 서버 재배포·앱 재빌드, 미커밋 |
| `AG-20261221-04` | Google Antigravity | 첫 무기 카드 **광선검(`Lightsaber`)** 등록 및 무기 `전력 소모`·강화 규칙 구현(사용자 확정: 과학문명 커먼, 전력 2, 근접 물리, 공격력 25 / 내구도 2, `무기, 전력 소모:1`, 미지불 시 무기 파괴·마스터 방전 없음, 발전 위성 인접 면제, 강화 Lv.1/2/3 공격력 +1/+2/+3 누적, 드래프트·보상 On, 빨간 광선검 마스터 무기 애니메이션 생성·임포트) | `Runtime/Domain/Cards/`(새 `LightsaberRules.cs`, `WeaponRules.cs`, `EquippedWeaponState.cs`, `OccupantState.cs`), `Runtime/Infrastructure/Data/`(`WeaponSpellCardDefinition.cs`, `WeaponSpellCardDefinitionAsset.cs`, `JsonCardDefinitionDatabase.cs`, `CardUpgradeRules.cs`, `CardDatabaseValidator.cs`), `Runtime/Application/`(`ScienceUpkeepService.cs`, `TurnStartService.cs`, `SpellService.cs`, `CardStatDisplay.cs`, `Online/*`, `Services/Ai*.cs`), `Runtime/Presentation/`(`Battle/OccupantSpecialEffectTooltipCatalog.cs`, `Battle/OccupantStatusTooltipCatalog.cs`, `OwnedCards/*`), `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`, `Resources/Project333/`(`Data/cards.json`, `Localization/cards_{ko,en}.json`, `CardArtwork/Lightsaber.png`, 새 `BoardVisuals/MasterWeapon_Lightsaber.asset`), `ScriptableObjects/StarterTen/`(새 `Cards/Lightsaber.asset`, `StarterTenCardCatalog.asset`), `Assets/Unit/Master/Weapons/Lightsaber/`, `Editor/`(새 `Project333LightsaberCardBuilder.cs`), `Tests/EditMode/`(`WeaponSystemTests.cs`, `CardBoardVisualAssetTests.cs`, `OwnedCardDetailModelTests.cs`), `docs/`(`battle_rules.md`, `meta_rules.md`, `card_catalog.md`, `card_details.md`, `conversation_decisions.md`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-21). `PvpServer`·`AiChecks` Release 빌드 오류 0, `AiChecks` `--opening-gold-only`·`--counter-disable-only`·`--placement-spread-only`·`--stun-freeze-only` PASS. 검증 사본(`C:\After333Validation`) Unity 배치모드 `Project333LightsaberCardBuilder.Build`로 `Lightsaber.asset`·`StarterTenCardCatalog.asset`·`Assets/Unit/Master/Weapons/Lightsaber/*`·`MasterWeapon_Lightsaber.asset` 생성·동기화 완료. EditMode 1차 12개 스위트 중 254/256 통과(신규 `WeaponSystemTests` 10/10 포함, 사전 무기 도입 전 가정 테스트 2건 갱신) 후 재검증 **119/119 통과**(`ag20261221_04_lightsaber_editmode_v3.xml`, `EnemyPiercing_FragileUnitDoesNotStayInTheAttackedMastersColumn` 포함). `git diff --check` 신규 경고 0, `AGENTS.md` 23,702B, 신규 `.meta` 누락 0. 미검증: Unity Play/실기기 화면·온라인 PvP 실전·운영 서버 재배포·앱 재빌드, 미커밋 |
| `AG-20261221-03` | Google Antigravity | 신규 **무기(`Weapon`)** 카드 시스템 기반 구축(사용자 확정: 영문 `Weapon`, 침묵 시 무기 유지, 실제 공격·반격 실행 시 내구도 1 차감·트랩 취소 미차감, 카드 앞면 유닛/건물 호환 좌하단 공격력·우하단 내구도, 마스터 스탯창 공격유형 아이콘 왼쪽 노란 내구도, `PixelFantasy` 기반 마스터 무기 애니메이션 자동 생성기·에디터 임포터·런타임 컨트롤러 교체, 공용 서비스/명령/온라인 DTO/서버/AI/툴팁/전투기록/테스트/문서) | `Runtime/Domain/Cards/`(새 `WeaponRules.cs`, `EquippedWeaponState.cs`, `OccupantState.cs`), `Runtime/Domain/Battle/`(새 `BattleWeaponEvent.cs`, `BattleState.cs`), `Runtime/Infrastructure/Data/`(새 `WeaponSpellCardDefinition.cs`, `WeaponSpellCardDefinitionAsset.cs`, `CardDefinition.cs`, `CardDefinitionAsset.cs`, `JsonCardDefinitionDatabase.cs`, `CardDatabaseValidator.cs`), `Runtime/Application/`(새 `CastWeaponSpellCommand.cs`, `SpellService.cs`, `AttackService.cs`, `BattleCommandProcessor.cs`, `CardStatDisplay.cs`, `CombatLogFormatter.cs`, `Online/*`, `Gateways/OnlineBattleGateway.cs`, `Services/Ai*.cs`), `Runtime/Presentation/`(`Battle/TileTextView.cs`, 새 `Battle/TileTextView.WeaponDurability.cs`, `Battle/BattlePlayerInputController.cs`, `Battle/BattleBootstrapper.cs`, `Battle/OccupantSpecialEffectTooltipCatalog.cs`, `Battle/OccupantStatusTooltipCatalog.cs`, `Battle/BattleCombatLogEntryFormatter.cs`, `Battle/CombatLogCompactRowModel.cs`, `Localization/After333Localization.cs`, `OwnedCards/*`, `Draft/DraftDeckListFormatter.cs`), `Resources/Project333/Localization/ui_{ko,en}.json`, `Server/Project333.PvpServer/`(`Project333.PvpServer.csproj`, `Messages/OnlineBattleCommandType.cs`, `BattleSessions/BattleSession.cs`), `Editor/`(새 `MasterWeaponVisualImporter.cs`, `Project333ReleasedCardVisualBuilder.cs`), `Tools/Art/BuildMasterWeaponSprites.py`, 새 `Tests/EditMode/WeaponSystemTests.cs`, `docs/`(`battle_rules.md`, `special_effects.md`, `card_authoring_checklist.md`, `conversation_decisions.md`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-21). `PvpServer`·`AiChecks` Release 빌드 오류 0, `AiChecks` `--opening-gold-only`·`--counter-disable-only`·`--placement-spread-only`·`--stun-freeze-only` PASS. 검증 사본(`C:\After333Validation`) EditMode `WeaponSystemTests`(신규 8건, PlayMode 스탯창 노란 내구도 배치·침묵 유지·파괴 복구 포함) 외 11개 회귀 스위트 **237/237 통과**(`ag20261221_03_weapon_editmode_v2.xml`), 신규 `.cs`/`.meta` 누락 0, `BuildMasterWeaponSprites.py` 109종 무기 탐색·`Idle`/`Run`/`BeAttacked`/`Death` 0픽셀 차이 일치 및 `IronSword`/`Bow`/`ArchStaff` 시트 시각 검수 완료, `AGENTS.md` 23,702B. 미검증: 실제 Play/실기기 화면 및 개별 무기 카드 등록(다음 단계)·온라인 PvP 실전·운영 서버 재배포·앱 재빌드, 미커밋 |
| `AG-20261221-02` | Google Antigravity | 블루 드래곤(`BlueDragon`) 8×8 도트 VFX 2종 적용(사용자 검토·확정): 물대포·물보라 아틀라스(`WaterAtlas.png` `1536×1152`, 4×3, 6색·알파 `0/255`) 및 빙결 브레스(`BlueDragonIceBreathVfx.png` `5376×224`, 6컷, 6색·알파 `0/255`) 교체(`.meta` GUID 유지, `Assets/Unit/BlueDragon/` 무변경, 양쪽 `MouthAnchor`는 선행 반영된 `(0.90f, 0.38f)` 확인·유지) | `Assets/Project333/Resources/Project333/Presentation/BlueDragon/{WaterAtlas.png,BlueDragonIceBreathVfx.png}`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-21). 검증 사본(`C:\After333Validation`) `BlueDragonIceBreathVfxTests`·`BlueDragonPlaybackSmokeTests`·`BlueDragonPresentationTests` **26/26 통과**(`bluedragon_vfx_v2_editmode.xml`), `.meta` 무변경(GUID 유지). 클라이언트 VFX 자산 전용 변경(서버 무변경). 미검증: Play Mode·실기기 화면 재생 확인, 앱 재빌드, 미커밋 |
| `AG-20261221-01` | Google Antigravity | 블루 드래곤(`BlueDragon`) 공격 VFX(`WaterAtlas.png`, 4×3) 및 턴 종료 아이스 브레스 VFX(`BlueDragonIceBreathVfx.png`, 6×1, `5376×224`) 전면 재제작 + 새 `BlueDragon/Attack.png` 입 높이에 맞춘 발사 원점(`MouthAnchor`) 보정 + 검증 사본 EditMode 검증 | `Resources/Project333/Presentation/BlueDragon/`(`WaterAtlas.png`, `BlueDragonIceBreathVfx.png`), `Runtime/Presentation/Battle/`(`BlueDragonWaterCannon.cs`, `BlueDragonIceBreathVfx.cs`), `Tests/EditMode/BlueDragonPlaybackSmokeTests.cs`, `Tools/Art/PackBlueDragonVfx.py`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-21). 신규 픽셀아트 공격 VFX(`WaterAtlas.png`, `1448×1086`, 4×3: 수빙 투사체 4컷 + 얼음 파편 물보라 8컷) 및 턴 종료 아이스 브레스(`BlueDragonIceBreathVfx.png`, `5376×224`, 6×1: 발사→전열→후열 빙결 폭풍→잔상 소멸) 투명 배경 추출·셀 정렬·시각 검수 완료 + 양쪽 발사 원점을 새 `Attack.png` 입 높이 `(0.90f, 0.38f)`로 보정. 검증 사본(`C:\After333Validation`) `BlueDragonPresentationTests`·`BlueDragonPlaybackSmokeTests`·`BlueDragonIceBreathVfxTests`·`CardBoardVisualAssetTests`·`UnitAttackSoundTimingTests` **52/52 통과**(`bluedragon_vfx_remake_editmode.xml`). 클라이언트 아트/연출 전용(서버 무변경). 미검증: Unity Editor Play/실기기 화면 재생 체감, 미커밋 |
| `AG-20261220-12` | Google Antigravity | 블루 드래곤(`BlueDragon`)의 `Idle`·`Attack`·`Death` 애니메이션 개선/재제작(사용자 선택: `RedDragon`의 깔끔한 4컷 Idle·6컷 Attack·7컷 Death 원본 기반 정밀 블루 드래곤 색변환·눈/브레스/날개/꼬리 보정, `CardArtwork/BlueDragon.png`·레드/청룡과 화풍 통일) + `.anim`/`.png.meta` 동기화 및 검증 사본 EditMode 확인 | `Assets/Unit/BlueDragon/`(`Idle.png`, `Idle.png.meta`, `Idle.anim`, `Attack.png`, `Death.png`, `Death.png.meta`, `Death.anim`), `Assets/Project333/Tests/EditMode/BlueDragonPresentationTests.cs`, `Tools/Art/RebuildBlueDragonFromRedBase.py`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). `RebuildBlueDragonFromRedBase.py`로 부위별 정밀 색변환(푸른 비늘·은빛 날개/배/뿔·전 컷 보라 눈·공격 3~5컷 입속 얼음/물 브레스·사망 6~7컷 흰색 소멸 실루엣, 하단 여백 16px) 후 어두운 배경 프리뷰·머리 확대 스트립 시각 검수 완료. 검증 사본(`C:\After333Validation`) `BlueDragonPresentationTests`·`BlueDragonPlaybackSmokeTests`·`BlueDragonIceBreathVfxTests`·`CardBoardVisualAssetTests`·`UnitAttackSoundTimingTests`·`StunFreezeVfxAssetTests` **56/56 통과**(`bluedragon_remake_editmode.xml`), `git diff --check` 오류 0. 클라이언트 아트 전용(서버 무변경). 미검증: Unity Editor Play/실기기 화면 재생 체감, 미커밋 |
| `AG-20261220-12` | Google Antigravity | 유니콘(`Unicorn`) 공격 관통 VFX 리뉴얼(사용자 확정 v3): 뿔 끝 성광에서 날렵한 원뿔형 푸른 빛이 퍼지며 전열·후열을 관통하는 6컷 시트(`UnicornHornPierceVfx.png` `5376×224`, `UnicornHornSingleVfx.png` `3072×192`, 8×8 균일 도트·6색·알파 `0/255`) 적용(`.meta` GUID 유지) 및 생성기(`unicorn_horn_pierce_vfx.py`) 동기화 | `Assets/Project333/Resources/Project333/Presentation/Unicorn/{UnicornHornPierceVfx.png,UnicornHornSingleVfx.png}`, `Tools/Art/PixelStyle/Vfx/UnicornHornPierce/unicorn_horn_pierce_vfx.py`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). 검증 사본(`C:\After333Validation`) `UnicornCardAndVfxTests` **3/3 통과**(`unicorn_vfx_v3_editmode.xml`), `git diff --check` 오류 0, `.meta` 무변경(GUID 유지). 클라이언트 연출 자산 전용 변경(서버 무변경). 미검증: Play Mode·실기기 시각 확인, 앱 재빌드, 미커밋 |
| `AG-20261220-11` | Google Antigravity | 신규 특수효과 **출정(`Deploy`)** 도입 및 **살수(`Assassin`)·살문주(`MasterAssassin`)** 개편(사용자 결정): 손패 직접 소환 시에만 발동, 처리 순서 `4-1 소환 취소/침묵 트랩 → 4-2 출정 효과 → 4-3 서먼 트랩 등 기타 트랩`, 합법 대상 없을 시 대상 없이 소환 허용. 살수·살문주 기본 은신 제거 후 각각 출정 `10`/`30` 물리 데미지(아군·적 유닛 및 마스터, 은신·봉인 제외) 추가 및 출정 처치 시에도 은신 / 1골드+은신 발동, 기존 표준 강화 유지. 공용 서비스·명령·온라인 DTO·서버·2단계 대상 선택 입력·전투기록·AI·카드 데이터/에셋/다국어/툴팁·테스트·규칙 문서 일괄 반영 | `Runtime/Domain/Cards/`(새 `DeployRules.cs`+`.meta`, `AssassinRules.cs`, `MasterAssassinRules.cs`, `OccupantState.cs`), `Runtime/Domain/Battle/BattleValuePopupEvent.cs`, `Runtime/Infrastructure/Data/`(`CardDefinition.cs`, `CardDatabaseValidator.cs`), `Runtime/Application/`(새 `DeployEffectService.cs`+`.meta`, `PlayUnitCardCommand.cs`, `PlayBuildingCardCommand.cs`, `PlayCardService.cs`, `TrapService.cs`, `BattleCommandProcessor.cs`, `AiActionGenerator.cs`, `AiBattleSimulation.cs`, `AiDecisionService.cs`, `AiLethalSolver.cs`, `Online/ClientBattleCommandMessage.cs`, `Gateways/OnlineBattleGateway.cs`, `Tutorial/TutorialCombatLogRecorder.cs`), `Runtime/Presentation/`(`BattleBootstrapper.cs`, `BattlePlayerInputController.cs`, `OccupantSpecialEffectTooltipCatalog.cs`, `BattleCombatLogEntryFormatter.cs`, `CombatLogCompactRowModel.cs`, `OwnedCardEffectTextFormatter.cs`), `Resources/Project333/`(`Data/cards.json`, `Localization/cards_{ko,en}.json`, `Localization/ui_{ko,en}.json`), `ScriptableObjects/StarterTen/Cards/`(`Assassin.asset`, `MasterAssassin.asset`), `Server/Project333.PvpServer/`(`Messages/ClientBattleCommandMessage.cs`, `BattleSessions/BattleSession.cs`), `Tests/EditMode/`(`AssassinTests.cs`, `MasterAssassinTests.cs`, `CardDatabaseValidatorTests.cs`, 새 `DeployTests.cs`+`.meta`), `docs/`(`battle_rules.md`, `special_effects.md`, `card_details.md`, `card_catalog.md`, `conversation_decisions.md`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). `PvpServer`·`AiChecks` Release 빌드 오류 0, `AiChecks` `--opening-gold-only`·`--counter-disable-only`·`--placement-spread-only` PASS. 검증 사본(`C:\After333Validation`) 1차 실행에서 발견된 3건(`OccupantState.ReenterHiding()`의 비고유 은신 부여, `PlayBuildingCard`의 `RecordSummonedOccupant` 제거, `ui_{ko,en}.json`의 `battle.rule_deploy_target_required` 추가) 수정 후 EditMode **325/325 통과**(`deploy_final_editmode.xml`, 직전 `AiPhaseOneOverhaulTests` 42/42 포함 관련 367/367 통과), `git diff --check` 오류 0, 신규 `.cs`/`.meta` 3쌍 일치, `AGENTS.md` 23,702B. 미검증: 실제 Play/실기기 조작·온라인 PvP 실전·운영 서버 반영(**온라인 전투 반영에는 서버 재배포 및 앱 재빌드 필요**, 미커밋) |
| `AG-20261220-10` | Google Antigravity | 특수효과/상태 표시 명칭 변경(사용자 결정): `망각`(`Oblivion`) → `침묵`(`Silence`, 로그 동사형 `Silenced`). 내부 코드 식별자(`IsErasure` 등)와 호환성은 유지하고 UI 로컬라이제이션·상태 툴팁·전투 기록·요약 포매터·키워드 강조 정규식·EditMode 테스트·현행 규칙 문서 동기화 | `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/`(`Battle/OccupantStatusTooltipCatalog.cs`, `Battle/CombatLogCompactRowModel.cs`, `Battle/BattleUiFormatter.cs`, `OwnedCards/OwnedCardEffectTextFormatter.cs`), `Tests/EditMode/`(`BattleCombatLogEntryFormatterTests.cs`, `BattleUiFormatterTests.cs`, `OccupantSpecialEffectTooltipCatalogTests.cs`, `OccupantStatusTooltipCatalogTests.cs`, `UiLocalizationPhase4Tests.cs`), `AGENTS.md`, `docs/`(`battle_rules.md`, `special_effects.md`, `conversation_decisions.md`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). 검증 사본(`C:\After333Validation`) `BattleCombatLogEntryFormatterTests`·`BattleUiFormatterTests`·`OccupantSpecialEffectTooltipCatalogTests`·`OccupantStatusTooltipCatalogTests`·`UiLocalizationPhase4Tests`·`CombatLogCompactRowModelTests`·`OwnedCardEffectTextFormatterTests`·`ErasureServiceTests` **92/92 통과**(`ag20261220_10_silence.xml`), `git diff --check` 오류 0, `AGENTS.md` 23,702B. 클라이언트 표시/문서 전용 변경(서버 무변경). 미검증: 실기기 화면 확인, 미커밋 |
| `AG-20261220-09` | Google Antigravity | 관통(Piercing) 규칙 변경(사용자 결정): 원거리 관통은 기존대로 전열↔후열 양방향 유지, **근접 관통은 전열 공격 시에만 후열로 관통**(후열 근접 공격 시 전열 관통 없음) + 관통 툴팁을 `"일반 공격 시 대상 뒤의 소환물에게도 피해를 입힌다."`로 변경. 공용 `AttackService`·AI(`AiMovementPolicy`·`AiPositionEvaluator`)·툴팁 카탈로그·테스트·규칙 문서 동기화 | `Runtime/Application/Services/`(`AttackService.cs`, `AiMovementPolicy.cs`, `AiPositionEvaluator.cs`), `Runtime/Presentation/Battle/OccupantSpecialEffectTooltipCatalog.cs`, `Tests/EditMode/`(`PiercingTests.cs`, `FlyingDamageTests.cs`, `OccupantSpecialEffectTooltipCatalogTests.cs`), `docs/`(`battle_rules.md`, `special_effects.md`, `conversation_decisions.md`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). `PvpServer` Release 빌드 오류 0, `AiChecks --placement-spread-only` PASS, 검증 사본(`C:\After333Validation`) `PiercingTests`·`FlyingDamageTests`·`OccupantSpecialEffectTooltipCatalogTests`·`ElfElderTests`·`HuashanSwordQiPresentationTests`·`UnicornCardAndVfxTests`·`A113CardAndVfxTests`·`EnemyPiercing_FragileUnitDoesNotStayInTheAttackedMastersColumn` **139/139 통과**(`ag20261220_09_piercing.xml`), `git diff --check` 오류 0. 미검증: 실기기·운영 서버 반영(**온라인 전투 반영에는 서버 재배포 및 앱 재빌드 필요**, 미커밋) |
| `AG-20261220-08` | Google Antigravity | 손패 카드 드래그 복귀 영역 개선(사용자 결정): 합법 타일 호버 최우선 + 가로 범위를 양쪽 보드 사이 중앙 통로(`BoardPresenter.TryGetCenterGapHorizontalScreenBounds`)로 고정 + 세로 범위를 화면 하단 30%(이탈 히스테리시스 +3%)로 개편해 핸드 인접 내/상대 타일 사용 시 핸드가 다시 커지는 불편 해소 + EditMode 회귀 테스트 | `Runtime/Presentation/Battle/`(`BoardPresenter.cs`, `BattlePlayerInputController.cs`), `Tests/EditMode/`(`BattlePlayerInputControllerTests.cs`, `HandCardDragLifecycleTests.cs`), `docs/conversation_decisions.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). 검증 사본(`C:\After333Validation`) `BattlePlayerInputControllerTests`·`HandCardDragLifecycleTests`·`HandPresenterTests`·`OpponentHandPresenterTests`·`TrapInstallationTests` **92/92 통과**(`ag20261220_08_hand_drag_return_rerun.xml`), `git diff --check` 오류 0. 클라이언트 전용 수정(서버 무변경). 미검증: 실제 Play/실기기 손가락 조작감, 미커밋 |
| `AG-20261220-07` | Google Antigravity | 아이언돔+스켈레톤 아처(소생) 분석·회귀 검증 및 전 공격·함정·직접파괴·비루프 애니메이션 정지/누락 경로 전수 보강: (1) 온라인 `무형독(FormlessPoision)`·`천라지망(CheonraJimang)` 직접 파괴 시 소생/불사조 `Death`→소생 복귀 합성, (2) `TrapReturnVfx`·`PlayAttackAnimationSequence`·`PlayImpactAnimationSequence` 조기 종료/생존 복귀 일관화(`RestorePassiveAnimation()`/`ResetCombatPresentation()`), (3) `TileTextView.RefreshOccupantVisual`에서 기력 소진 해제와 `Death`가 겹칠 때 `!_isDeathPresentation` 가드 보완(회귀 테스트 중 실버그 발견), (4) `BattleBootstrapper.HasActiveCombatPresentation` 추적 + `TileTextView` 전투 종료 후 비루프 클립(`Attack`/`BeAttacked`/`Run`) 영구 정지 자동 복구 안전망 + 회귀 테스트 5건 | `Runtime/Presentation/Battle/`(`BattleBootstrapper.cs`, `TrapReturnVfx.cs`, `TileTextView.cs`), `Tests/EditMode/`(`IronDomeVfxTests.cs`, `ReactiveArmourVfxTests.cs`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). 검증 사본(`C:\After333Validation`) `IronDomeVfxTests`·`ReactiveArmourVfxTests`·`ReviveTests`·`TrapPresentationTests`·`DrainedStatusVfxTests` **95/95 통과**(`ag20261220_07_direct_revive_guard_rerun.xml`, 신규 5건 포함; 함께 필터에 걸린 기존 시간제한 AI 테스트 `LethalSolver_UsesFormlessPoisionToClearBlockerAndFinishMaster` 1건은 프레젠테이션 무관), `git diff --check` 오류 0. 클라이언트 전용 수정(서버 무변경). 미검증: 실기기 온라인 전투 화면, 미커밋 |
| `AG-20261220-06` | Google Antigravity | 버그 수정: 반응장갑에 의해 스켈레톤(소생)이 죽고 소생한 뒤 `Attack` 마지막 프레임에 멈추던 문제. (1) 온라인 직접 파괴 함정(`ExplosiveReactiveArmour`·`IronDome`)에서 `소생`/불사조 유닛의 `Death`→소생 복귀 연출 누락 보완 (`BuildOnlineImpactAnimationRequest`), (2) 반응장갑 종료 시 사망 연출에 들어가지 않은 생존/복귀 공격자도 `RestoreVisualLayout()`과 함께 `RestorePassiveAnimation()`(`Idle`/`Drained`) 복구 + `ReactiveArmourVfxTests` 회귀 테스트 추가 | `Runtime/Presentation/Battle/TileTextView.cs`, `Runtime/Presentation/Battle/BattleBootstrapper.cs`, `Tests/EditMode/ReactiveArmourVfxTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). 검증 사본(`C:\After333Validation`) `ReactiveArmourVfxTests`·`ReviveTests`·`TrapPresentationTests`·`IronDomeMissileVfxTests` **78/78 통과**(`ag20261220_06_reactive_revive.xml`, 신규 3건 포함), `git diff --check` 오류 0. 클라이언트 전용 수정(서버 무변경). 미검증: 실기기 온라인 전투 화면, 미커밋 |
| `AG-20261220-05` | Google Antigravity | 희귀도 카드팩 표시 이름 통일(사용자 요청): 커먼·언커먼의 `"승수 달성 보너스 팩"`과 레어·유니크·전설의 괄호 부연 제거 → 5종 모두 `커먼/언커먼/레어/유니크/전설 카드팩`(영문 `Common/Uncommon/Rare/Unique/Legendary Pack`)으로 통일 | `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/PackOpening/CardPackVisualCatalog.cs`, `Runtime/Presentation/Draft/RunRewardDisplayContent.cs`, `Tests/EditMode/`(`RunRewardDisplayContentTests.cs`, `RunRewardRevealViewTests.cs`, `UiLocalizationPhase3Tests.cs`), `docs/`(`economy_design.md`, `run_reward_chest.md`, `conversation_decisions.md`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). 검증 사본(`C:\After333Validation`) 런 보상·카드팩 개봉·선물함·UI 다국어 EditMode **99/99 통과**(`ag20261220_05_pack_names2.xml`), `git diff --check` 오류 0. 미검증: 실기기 화면 확인, 미커밋 |
| `AG-20261220-04` | Google Antigravity | 상태 이상 스턴 규칙 변경(사용자 결정): 공격·반격·액티브 불가에 **이동 불가(자리 교환 포함)** 추가. `OccupantState.CannotMoveDueToState`에 `IsStunned` 포함(공용 `MoveService`·AI·서버 자동 반영), 행동 불가 안내·한/영 툴팁·테스트·`AiChecks`·규칙 문서 동기화 | `Runtime/Domain/Cards/OccupantState.cs`, `Runtime/Presentation/Battle/`(`BattleActionBlockReasons.cs`, `OccupantSpecialEffectTooltipCatalog.cs`, `OccupantStatusTooltipCatalog.cs`), `Resources/Project333/Localization/ui_{ko,en}.json`, `Tests/EditMode/`(`StunFreezeStatusEffectTests.cs`, `StunFreezeTooltipTests.cs`, `OccupantSpecialEffectTooltipCatalogTests.cs`, `BattleActionBlockReasonTests.cs`), `Server/Project333.AiChecks/ActionDebuffOnlineChecks.cs`, `docs/`(`battle_rules.md`, `special_effects.md`, `conversation_decisions.md`), `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). 서버 빌드 오류 0, `AiChecks` `--stun-freeze-only`(스턴 `MoveOccupant` 거절 포함) & `--counter-disable-only` PASS, 검증 사본(`C:\After333Validation`) EditMode 스턴·빙결·이동·툴팁·행동불가안내·점혈·섬광탄·AI 회귀 **175/175 통과**(`ag20261220_04_stun.xml`), `git diff --check` 오류 0. 미검증: 실기기·운영 서버 반영(**온라인 전투 반영에는 서버 재배포 및 앱 재빌드 필요**, 미커밋) |
| `AG-20261220-03` | Google Antigravity | 자원 소비 시 `-n` 빨간색 표시 확장: `ResourceGainIndicatorTracker`가 증가(`+n`, 자원별 색상)뿐 아니라 감소(`-n`, `#FF4D4D`, 3초)도 추적(마나 부족 골드 대체 시 두 자원 동시 표시), `ResourceBarTextView` 만료 갱신 연동, `ResourceGainIndicatorTrackerTests` 갱신·검증 | `Runtime/Presentation/HUD/ResourceGainIndicatorTracker.cs`, `Runtime/Presentation/HUD/ResourceBarTextView.cs`, `Tests/EditMode/ResourceGainIndicatorTrackerTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). 검증 사본(`C:\After333Validation`) `ResourceGainIndicatorTrackerTests` **4/4 통과**(`ag20261220_03_resource_spend.xml`), `git diff --check` 오류 0. 미검증: 실제 전투 화면·실기기 시인성, 미커밋 |
| `AG-20261220-02` | Google Antigravity | 60fps 2차 최적화(1~4번): `HandPresenter`·`OpponentHandPresenter`·`BattleOutcomeTextView` 매 프레임 컴포넌트 조회·배열 할당·중복 Transform/Sibling 쓰기 제거, `WhitePhosphorusTileFlameVfx`·`BiochemicalGasVfx` 60fps 중복 쓰기 캐싱, `TileTextView`·`HandCardTextView` 지수 감쇠 보간(`1-exp(-k*dt)`) 통일, `After333DisplaySettings`·`AccountSessionGuard` 포커스/재개 시 프레임 재적용, `StartIconButtonAnimator` 수렴 스냅 + EditMode 테스트 검증 | `Runtime/Presentation/`(`Hand/HandPresenter.cs`, `Hand/OpponentHandPresenter.cs`, `Hand/HandCardTextView.cs`, `Battle/BattleOutcomeTextView.cs`, `Battle/TileTextView.cs`, `Battle/WhitePhosphorusTileFlameVfx.cs`, `Battle/BiochemicalGasVfx.cs`, `Settings/After333DisplaySettings.cs`, `AccountSessionGuard.cs`, `StartIconButtonAnimator.cs`), `Tests/EditMode/FrameRatePerformanceOptimizationTests.cs`, `docs/audio_settings.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). 검증 사본(`C:\After333Validation`) EditMode 손패·상대손패·결과배너·백린/생화학/방화벽 VFX·디스플레이·세션가드·시작버튼·최적화 회귀 **182/182**(`ag20261220_02_perf.xml`, 신규 5개 포함 총 11개 최적화 테스트), `git diff --check` 오류 0, `.meta` 누락 0, `QualitySettings.asset` 무변경. 서버 파일 무변경. 미검증: Android/Windows 실기기 배터리·발열·광고/백그라운드 복귀 체감, 전체 EditMode 풀 스위트, 앱 재빌드, 미커밋·미배포 |
| `AG-20261220-01` | Google Antigravity | 60fps 전환 대비 매 프레임 자원 낭비·중복 호출·버그 최적화: `CardLocalizedFaceOverlay`+`HandCardTextView` 매 프레임 TMP `ForceMeshUpdate` 제거/스냅, `TileTextView` 중복 상태 VFX 제거·스탯바/텍스트/상호작용 영역 캐싱·상태이상 스탯바 색상 플립 수정·`PersistentMark`↔`InteractionSurface` 매 프레임 형제 순서 충돌 제거, `ResourceBarTextView` 캐싱, `BattlePlayerInputTextView` 문자열 할당 제거, `ArrowRibbonGraphic` 배열 재사용/정적 리본 스킵, `FirewallRowEmberVfx` 6fps 프레임 캐싱, `CommonBackButtonPresenter` 스케일 스냅, `After333DisplaySettings` Play/빌드 `vSyncCount=0` 적용 + 신규 EditMode 테스트 검증 | `Runtime/Presentation/`(`Localization/CardLocalizedFaceOverlay.cs`, `Hand/HandCardTextView.cs`, `Battle/TileTextView.cs`, `Battle/TileTextView.DefenseIcons.cs`, `Battle/ArrowRibbonGraphic.cs`, `Battle/FirewallRowEmberVfx.cs`, `Battle/BattlePlayerInputTextView.cs`, `HUD/ResourceBarTextView.cs`, `CommonBackButtonPresenter.cs`, `Settings/After333DisplaySettings.cs`), 새 `Tests/EditMode/FrameRatePerformanceOptimizationTests.cs`(+`.meta`), `docs/audio_settings.md`, `PROGRESS.md` | `main` / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-20). 검증 사본(`C:\After333Validation`) EditMode 최적화·전투·손패·화살표·방화벽·디스플레이·UI 회귀 **155/155**(`ag20261220_01_perf2.xml`, 신규 6개 포함) + 상태이상 VFX·천라지망 회귀 **43/43**(`ag20261220_01_vfx.xml`), `git diff --check` 오류 0, `.meta` 누락 0, `QualitySettings.asset` 무변경. 서버 파일 무변경. 미검증: 실기기(Android/Windows) 배터리·발열·프레임 체감, 전체 5,000여 EditMode 풀 스위트, 앱 재빌드, 미커밋·미배포 |
| `CC-20261219-18` | Claude Code | 소환물 아래 스탯 막대가 내 손패 카드 위에 그려지던 문제(사용자 보고): 스탯 막대 정렬 순서 4950→1150(`TileTextView.OccupantStatSortingOrder`). 소환물(250)·상대 카드 공개(1000)보다 위, 손패 카드(1200 이상)보다 아래. 공격·마법 효과(4905~4910)는 이제 스탯 막대 위에 그려지고, 피해 숫자(4975)·카드 미리보기(5000)는 그대로 위 | `Runtime/Presentation/Battle/TileTextView.cs`, `OccupantStatIncreaseVfx.cs` 주석, 테스트 2개 | `main` / 검증 사본 | **완료**(2026-12-19, 예약 해제): 검증 사본 스탯 막대·방어 아이콘·주문력·미리보기 등 49/49. 실제 화면 미확인, 앱 재빌드 필요, 미커밋 |
| `CC-20261219-17` | Claude Code | 손패가 가득 차 버려지는 드로우 카드 표시(사용자 요청): 내 카드도 상대 카드처럼 화면 중앙 위쪽(세로 0.66)에 표시(아래쪽 0.36에서는 "내 턴" 표시에 가려졌음), 카드 크기 30% 확대(225×300→293×390), 함께 뜨면 누구 카드든 나란히 배치 | `Runtime/Presentation/Hand/HandFullDiscardView.cs`, `Tests/EditMode/HandFullDiscardAndHapticsTests.cs` | `main` / 검증 사본 | **완료**(2026-12-19, 예약 해제): 검증 사본 `HandFullDiscardAndHapticsTests` 5/5. 실제 화면 미확인, 앱 재빌드 필요, 미커밋 |
| `CC-20261219-16` | Claude Code | 지진·메테오·섬광탄도 EMP·보조배터리처럼 위로 끌어서만 사용(사용자 결정): 입력의 "적 필드 전체" 예외를 없애 적 칸이 빨갛게 되지 않고, 탭해서 고른 뒤 적 칸을 눌러 쓰던 방법도 없어짐 | `Runtime/Presentation/Battle/BattlePlayerInputController.cs` | `main` / 검증 사본 | **완료**(2026-12-19, 예약 해제): 검증 사본 EMP·지진·메테오·섬광탄·입력·상대 의도·주문 재생 207/207. 실제 화면 미확인, 앱 재빌드 필요, 미커밋 |
| `CC-20261219-15` | Claude Code | (1) 범위 마법 정체 노출 방지(사용자 보고): 대상 고르는 마법을 끌 때 상대에게 보내는 화살표가 손가락 아래의 아무 칸이나 따라가게 함(합법 대상 여부와 무관), 단일 대상과 범위 마법을 화살표 위치로 구별할 수 없음. (2) EMP를 적 칸에 끌면 칸이 빨갛게 되고 상대에게 화살표가 보이던 문제: 입력의 "적 필드 전체" 예외 목록(지진·메테오·섬광탄·EMP)에서 EMP만 빼서 보조배터리처럼 위로 끌어서만 사용. 또 대상 없는 마법은 앱·서버 모두 화살표 없이 뒷면만 올라옴(지진·메테오·섬광탄을 적 필드에 끌어도 화살표 없음). 다른 카드 점검: 칸을 고르는 나머지 마법은 규칙상 대상 마법과 일치, 불일치는 이 4장뿐 | `BattlePlayerInputController.cs`·`.LiveIntent.cs`, `BattleBootstrapper.LiveIntent.cs`, `BattleSession.OpponentIntent.cs`, `OpponentIntentRelayChecks.cs` | `main` / 검증 사본 | **완료**(2026-12-19, 예약 해제): AiChecks `--opponent-intent-only` 12/12, 서버 빌드 오류 0, 검증 사본 EMP·지진·메테오·입력·상대 의도·주문 재생 208/208. 지진·메테오·섬광탄은 이어서 CC-20261219-16에서 위로 끌어서만 사용으로 변경. 운영 재배포·앱 재빌드 필요, 미커밋 |
| `CC-20261219-14` | Claude Code | 상대 손패 뒷면 올라옴을 양쪽 턴 모두 표시(사용자 결정 "lift only"): 내 턴에도 상대가 손패를 고르면 그 뒷면이 올라옴. 빨간 화살표는 행동하는 쪽 Main 턴에만(상대 턴의 겨누기는 올라옴만), 살펴보기 그림자는 기존대로 양쪽 턴. 턴이 바뀌어도 고른 상태가 남아 있으면 다시 보냄 | `BattleBootstrapper.LiveIntent.cs`, `BattleSession.OpponentIntent.cs`, `OpponentIntentRelayChecks.cs` | `main` / 검증 사본 | **완료**(2026-12-19, 예약 해제): AiChecks `--opponent-intent-only` 11/11, 서버 빌드 오류 0, 검증 사본 상대 의도 13/13. 운영 서버 재배포 후에만 동작, 앱 재빌드 필요, 미커밋 |
| `CC-20261219-13` | Claude Code | 상대 손패 카드 뒷면이 덜 올라오게(사용자 요청): 올라오는 거리 46→26, 커지는 배율 1.12→1.07. AI 미리보기와 사람 대 사람 표시 공통 | `Runtime/Presentation/Hand/OpponentHandPresenter.cs` | `main` / 검증 사본 | **완료**(2026-12-19, 예약 해제): 검증 사본 상대 의도·상대 손패 9/9. 실제 화면 미확인, 앱 재빌드 필요, 미커밋 |
| `CC-20261219-12` | Claude Code | 사람 대 사람 전투에서 `The JSON value could not be converted to ...OnlineBattleMessageType` 오류창 수정(사용자 보고): 운영 서버가 아직 옛 빌드라 새 `OpponentIntent` 메시지를 읽지 못함. 서버가 보내는 모든 메시지에 `SupportsOpponentIntent=true`를 붙이고, 앱은 그 표시를 받은 연결에서만 의도를 보냄(옛 서버에는 보내지 않음) | `BattleClientConnection.cs`, `OnlineBattleConnectionTester.cs`, `OpponentIntentRelayChecks.cs`, `OpponentLiveIntentTests.cs` | `main` / 검증 사본 | **완료**(2026-12-19, 예약 해제): AiChecks `--opponent-intent-only` 11/11, 서버 빌드 오류 0, 검증 사본 의도·온라인 연결·게이트웨이·재접속·공개 대기열 64/64. 사람 대 사람 표시는 운영 서버 재배포 후에만 동작. 서버 미배포, 앱 재빌드 필요, 미커밋 |
| `CC-20261219-11` | Claude Code | 상대 의도 표시 2단계(사람 대 사람 실시간): 새 `OpponentIntent` 메시지(표시 전용, 명령 순번과 별개, JoinMatch의 `SupportsOpponentIntent`로 새 앱에만 전달). 서버가 손패 카드를 자리 번호로 바꾸고, 대상 표시는 트랩이 아닌 마법만, 손패·소환물 겨누기는 자기 Main 턴만, 살펴보기는 소환물 있는 칸만, 플레이어당 초당 약 10개, 저장·기록·오류 응답 없음. 앱은 변화만 0.15초 간격 이하로 보냄. 보는 쪽: 손패 카드 뒷면 올라옴, 대상 마법은 뒷면에서 빨간 화살표, 소환물 드래그는 소환물에서 빨간 화살표, 살펴보기는 소환물 아래 그림자(최대 3초). 상대 행동·턴 변경·전투 종료·재접속에서 지움 | 서버 `Messages/OpponentIntentDto.cs`·`OnlineBattleMessageType.cs`·`OnlineBattleEnvelope.cs`, `BattleSessions/BattleSession.OpponentIntent.cs`·`BattleClientConnection.cs`, `Program.cs`; 앱 `Application/Online/OpponentIntentDto.cs`·메시지 형식·직렬화·`WebSocketBattleMessageSender.cs`, `Gateways/OnlineBattleGateway.cs`, `Presentation/Online/OnlineBattleConnectionTester.cs`, `Battle/BattleBootstrapper.LiveIntent.cs`·`BattlePlayerInputController.LiveIntent.cs`·`TileTextView.cs`, `Hand/OpponentHandPresenter.cs`; `AiChecks/OpponentIntentRelayChecks.cs`, `Tests/EditMode/OpponentLiveIntentTests.cs`; `docs/online_pvp_prototype.md`·`battle_modes.md`·`conversation_decisions.md` | `main` / 검증 사본 | **완료**(2026-12-19, 예약 해제): AiChecks `--opponent-intent-only` 10/10·`--ai-telegraph-estimate-only` 7/7·`--idle-turns-only` 4/4, 서버 빌드 오류 0, 검증 사본 새 테스트 4/4·의도·화살표·입력·공개 대기열 51/51, 온라인·재접속·게이트웨이·상대 손패·타일 미리보기 등 회귀 197/198(실패 1건 `HandDrawPresentationTests.BatchDrawLeavesDeckBackFlipsAndArrivesInInteractiveHand`는 타이밍 민감 테스트: Play 진입 첫 프레임이 0.15초쯤 걸리면 0.23초 대기 동안 드로우 비행이 끝나 버림. 같은 코드로 재실행 시 통과, 이번 변경 코드 경로는 그 테스트에서 실행되지 않음). 두 기기 실제 대전·실기기 미확인, 서버 미배포, 미커밋. 2단계 범위 밖: 액티브 능력 대상 고르기, 탭으로 고른 소환물, 멀리건 교체 |
| `CC-20261219-10` | Claude Code | AI 소환 칸 붉은 표시 끄기(사용자 결정): 소환은 상대 카드 뒷면만 올라옴. 서버 AI 연출 시간 추정의 칸 표시도 대상 있는 마법만(소환은 기존 3초 카드 간격 그대로) | `OpponentTelegraphRules.cs`, `BattleBootstrapper.OpponentIntent.cs`, `Server/Project333.PvpServer/Program.cs`, 테스트, `docs/battle_modes.md`, `docs/conversation_decisions.md` | `main` / 검증 사본 | **완료**(2026-12-19, 예약 해제): AiChecks `--ai-telegraph-estimate-only` 7/7, 서버 빌드 오류 0, 검증 사본 상대 의도·공개 대기열·화살표·상대 손패 21/21. 실제 전투 미확인, 서버 미배포, 미커밋 |
| `CC-20261219-09` | Claude Code | 빨간 화살표 디자인 개선(사용자 선택 A안: 매끈한 띠): 끊긴 조각 대신 곡선을 따라 이어진 띠(그림자·어두운 외곽선·화살촉 쪽으로 굵어지는 빨간 몸통·대상 쪽으로 흐르는 주황 안쪽 화살표 무늬), 외곽선·하이라이트 있는 화살촉, 출발점 빛 고리, 유효 대상 위 회전 조준경, 대상 밖에서는 조금 흐리게, 처음 나타날 때 0.12초 뻗어 나옴. 내 공격 드래그와 상대 의도 화살표 공통 | `Runtime/Presentation/Battle/DragAttackArrowView.cs`, 새 `ArrowRibbonGraphic.cs`, 새 `Tests/EditMode/TargetingArrowDesignTests.cs`, `docs/conversation_decisions.md` | `main` / 검증 사본 | **완료**(2026-12-19, 예약 해제): 검증 사본 화살표·입력·상대 의도 관련 48/48 통과, 임시 캡처로 대상 밖/조준 두 상태 모습 확인. 실제 전투 화면·실기기 미확인, 미커밋 |
| `CC-20261219-08` | Claude Code | 상대 의도 표시 1단계(AI 행동 미리 보여 주기): 서버 AI가 카드를 내기 전 상대 손패 카드 뒷면이 0.25초 올라오고, 대상 있는 마법은 빨간 화살표·유닛 소환은 놓일 칸 빛남 0.35초, AI 공격은 공격 전 빨간 화살표 0.35초. 서버 AI 연출 시간 추정에 같은 시간 추가. 사용자 결정: 소환 칸 표시 켬, 범위 마법은 겨누는 칸만, 화살표 빨강 통일, 끄기 설정 없음 | `Runtime/Presentation/Battle/`(새 `BattleBootstrapper.OpponentIntent.cs`·`OpponentTelegraphRules.cs`, `BattleBootstrapper.cs`, `DragAttackArrowView.cs`), `Hand/OpponentHandPresenter.cs`, `Online/OnlineBattleConnectionTester.cs`, `Application/Services/AiActionTiming.cs`, 서버 `Program.cs` 추정, 테스트 | `main` / 검증 사본 | **소스 완료·격리 검증, 예약 해제**(2026-12-19). 새 `OpponentTelegraphRules`(분류), `BattleBootstrapper.OpponentIntent.cs`(카드 들어올림→화살표/칸 빛남, 공격 화살표, 정리), 공개 대기열이 공개 전에 미리보기를 기다림(공개 리드에 자연 포함), 공격은 미리보기 시간을 연출 길이에 더함, `OpponentHandPresenter` 들어올림 API, `DragAttackArrowView` 화면 좌표 출발, 테스터 `IsServerAiOpponent`, `AiActionTiming` 상수·계산, 서버 추정에 미리보기 시간. 검사: AiChecks 새 `--ai-telegraph-estimate-only` 7/7(공격 2.25→2.6초, 카드 3초 유지). 앱 검증 사본 관련 125/125(`cc1908a.xml`, 새 테스트 3개). AiChecks 기본 실행은 기존 `NuclearChecks`(보상 함수 시그니처 변경, 12-12 이후) NRE로 중간 중단 — 이번 변경과 무관, 미수정. 실제 AI 대전 화면 미확인, 서버 배포 필요(배포 전에는 AI 공격 후 내 턴 시간이 0.35초 덜 보정), 미커밋 |
| `CC-20261219-07` | Claude Code | 튜토리얼 개선 6가지(사용자 순서: 1~4 → 5 → 6): ① 전투 시작 직후 대사만 11줄 구간 합치기 ② 용어·표기 통일(전설·손패·마법·피해·따옴표·띄어쓰기, 사용자 문장 2개 제외) ③ 마나의 샘 주문력 첫 소개 ④ 주제 2 속공 중복 제거 ⑤ 건물 이동 실패 공용 문구 "이 소환물은 이동할 수 없습니다." ⑥ 모든 실습·강조 단계에서 대화창·안내 인물이 강조를 가리지 않는지 여러 화면 비율 자동 검사 | `TutorialSession.cs`, `Tutorial/*`, `MoveService.cs`·`ui_{ko,en}.json`(해당 규칙 문구), 관련 EditMode 테스트·서버 검사, `docs/tutorial_script_ko.md`·`tutorial_implementation.md`, `PROGRESS.md` | main / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-19). 아래 항목. 16:9·폰 비율 자동 검사는 배치 Unity 화면 고정(640×480)으로 불가 → Play 화면 확인 필요. 미커밋 |
| `CC-20261219-06` | Claude Code | 수치 변경: 스텔스 폭격기 전력 소모 2→1, 제트팩 전력 5→4, 트랩-리턴 발동 골드 4→3, 화산파1대제자 ATK 20→15, 화산파 장로 HP 40→30 | `cards.json`, `cards_ko/en.json`, 해당 카드/트랩 `.asset`, `StealthBomberRules`·`JetpackRules`·`TrapReturnCardRules`, `CardDatabaseValidator`, 관련 테스트·카드 문서 | main / `C:\Project_333` | **소스 완료·격리 검증, 예약 해제**(2026-12-19). 데이터·카드 에셋(`TrapReturn.asset` 발동 골드·문구 포함)·Rules 상수·검증기(화산파 두 장 수치, 트랩-리턴 오류 문구)·다국어 카드 문구(ko/en 전력 소모 1, 트랩 골드 3)·문서(`card_catalog`/`card_details`/`card_authoring_checklist`/`conversation_decisions`) 일치. 테스트 기대값 갱신: `StealthBomberTests`, `CardAdjacentUiLocalizationTests`(툴팁 `전력소모: 1`), `JetpackTests`(전력 4), `CardDatabaseValidatorTests`(15/20, 30/30), `TrapInstallationTests`(기본 트랩-리턴 시나리오 골드를 `ReturnGold` 상수로), `TrapRegistrationTests`(무효 변형 `goldThree`→`goldFour`). 첫 실행 466 중 13 실패(모두 옛 비용 기대값) → 수정 후 466/466(`cc121905b.xml`). 서버 컴파일 오류 0. Play·실기기 미확인, 미커밋 |
| `CC-20261219-06` | Claude Code | 전투 개선 6차 2번: 내 턴 시간 초과 알림 + 잠수 대책(사용자 결정: 아무 행동 없이 연속 2번 시간 초과 → 그 플레이어 턴 10초, 다시 행동하면 정상) | 서버 새 `BattleSessions/BattleSession.IdleTurns.cs`, `BattleSession.cs`(타이머 재설정·시간 초과·명령 진입·상태 보기 길이), AiChecks 새 `IdleTurnChecks.cs`(`--idle-turns-only`); 앱 `BattleBootstrapper.cs`·`BattleBootstrapper.TurnTimerTick.cs`, `ui_{ko,en}.json` 1키(10초 턴 시작·복귀 알림 2개는 사용자 요청으로 삭제), 테스트 `IdleTurnNoticeTests`; `docs/battle_modes.md` | `main` / 검증 사본 | **소스 완료·격리 검증, 예약 해제**(2026-12-19). 서버 빌드 오류 0. AiChecks `--idle-turns-only` 4/4(연속 2회 → 10초·계속 10초 / 10초 턴 중 명령 → 그 턴 73초로 늘고 이전 10초 콜백 무효 / 행동 후 시간 초과는 안 셈 / 상대 턴은 정상), `--turn-timeout-delivery-only` 16/16, `--pvp-presentation-delay-only` 4/4. 앱 검증 사본 94/94(`cc1906a.xml`), 알림 2개 삭제 후 45/45(`cc1906b.xml`). **서버 배포 필요**, 실기기·실제 PvP 미확인, 미커밋 |
| `CC-20261219-05` | Claude Code | 카드 그림 미리 불러오기(사용자 선택: 로딩 화면 대신 시작 화면에서 뒤에서): 시작 화면이 뜨면 모든 카드 그림을 비동기로 한 장씩 불러 캐시. 보유 카드는 페이지별 미리 불러오기를 없애고 진입 시 못 불러온 그림만 마저 불러온 뒤 첫 페이지 표시(`CC-20261219-02`의 페이지 끊김 해소) | 새 `Runtime/Presentation/Cards/CardArtworkWarmup.cs`, `GameStartSceneController.cs`(OnEnable 한 줄), `OwnedCardsSceneController*.cs`, 테스트, `docs/owned_cards_ui.md` | `main` / 검증 사본 | **소스 완료·격리 검증, 예약 해제**(2026-12-19). 새 `CardArtworkWarmup`(시작 화면 `OnEnable`에서 `Begin`, 앱 세션당 1회, 숨은 DontDestroyOnLoad 호스트가 `cards.json` 카드 ID 순서로 `PreloadAsync` 후 스스로 제거). 보유 카드: 페이지별 미리 불러오기 삭제, `RebuildCardGridEntries`가 `EnsureGridArtworkLoaded`로 탭의 모든 그림 준비. 테스트: 보유 카드 첫 페이지 전 모든 그림 준비·페이지 넘김 시 새 로딩 없음, 워밍업 1회·비차단·전 카드 캐시·호스트 제거. 검증 사본 421/426 — 실패 5개는 `StartTitleLogoTests.ActualStartScene_LogoSitsAboveLoginPanelAndMenu`(로고가 로그인 패널과 겹침: 기대 >585, 실제 529)로, 12-18 20:45 `CC-20261218-13` 실행에서는 통과했고 그 뒤 21:11에 `GameStart_VSlice.unity`가 바뀐 것과 관련(이번 변경과 무관, 미조사). 실기기 시간 미측정, 미커밋 |
| `CC-20261219-04` | Claude Code | 버그: 요일 던전 전투 후 승리/패배 화면을 눌러도 요일 던전 덱 화면으로 돌아가지 않음. 원인: 전투 후 복귀 대기는 일반 런 33장 덱이 있을 때만 시작(`HasDraftRunContextForSceneReturn`)해 일반 런 없이 하는 요일 던전에서 복귀가 걸리지 않음 | `Runtime/Presentation/Battle/BattleBootstrapper.cs`, 새 테스트 | `main` / 검증 사본 | **소스 완료·격리 검증, 예약 해제**(2026-12-19). `HasDraftRunContextForSceneReturn`에 서버 도전 전투(`ActiveBattleGameMode == "ai_challenge"` + 시도 ID) 추가 → 본 런 덱 없이도 복귀 대기 시작, 결과 화면 탭·60초 자동 복귀 동작. 결과 문구는 기존 `RecordAiChallengeOutcome`가 요일 던전용으로 처리. 테스트 `ChallengeBattleReturnTests` 2개, 검증 사본 복귀·요일/보너스 던전·결과 관련 101/101(`cc1904a.xml`). 실제 요일 던전 전투로는 미확인, 미커밋 |
| `CC-20261219-03` | Claude Code | 보유 카드 상세창: 마법 카드 이미지에도 다국어 카드 문구(효과 칸) 표시, 마법 카드 이미지 표시 크기 약 30% 확대(유닛 Idle은 그대로) | `Runtime/Presentation/OwnedCards/OwnedCardsSceneController.DetailWindow.cs`, 보유 카드 상세 테스트 | `main` / 검증 사본 | **소스 완료·격리 검증, 예약 해제**(2026-12-19). 마법 카드 상세 이미지에 `CardLocalizedFaceOverlay.Apply`(격자와 같은 다국어 카드 문구), 전용 `SpellDetail` 그림이 있으면 그대로, 유닛으로 바뀌면 `Clear`. 이미지 영역 `.2–.8×.05–.68` → `.11–.89×0–.82`(가로·세로 1.3배). 테스트 `UnitsAndBuildingsShowTheirBoardVisualAndSpellsShowAnImage` 확장. 검증 사본 보유카드·카드문구·다국어 202개 중 실패 1(허용오차) 수정 후 상세창 29/29(`cc1903a/b.xml`), 캡처 `TestResults/spell_detail/`(파이어볼 한/영, 파이어월, 크라켄). 실기기 미확인, 미커밋 |
| `CC-20261219-02` | Claude Code | (페이지별 불러오기는 `CC-20261219-05`에서 되돌림) 보유 카드 첫 진입 지연(3~4초) 줄이기: 카드 그림을 탭 전체(최대 약 116장)가 아니라 보이는 페이지 10장만 즉시 불러오고, 다음 페이지 10장은 뒤에서 미리 불러오기. `cards.json` 원문 문자열을 카드마다 다시 만드는 부분도 제거 | `Runtime/Presentation/OwnedCards/OwnedCardsSceneController*.cs`, `Runtime/Presentation/Cards/CardArtworkLibrary.cs`(비동기 미리 불러오기), 보유 카드 테스트 | `main` / 검증 사본 | **소스 완료·격리 검증, 예약 해제**(2026-12-19). `CardGridEntry`가 그림 대신 카드 정의를 들고 `Artwork`는 읽을 때 불러옴(목록 생성 시 탭 전체 로딩 제거), 페이지를 그린 뒤 다음 페이지 10장을 `CardArtworkLibrary.PreloadAsync`(새, `Resources.LoadAsync`)로 한 장씩 미리 불러옴(비활성·다시 그리기 시 중단·재시작), 빌드에서는 `cards.json` 원문을 카드마다 복사하지 않음(에디터는 다시 가져오기 대비로 기존 비교 유지). 테스트: 첫 진입 시 그림 ≤ 10(+상세 여유)·다음 페이지 넘김 시 그 페이지만·되돌아오면 캐시, 미리 불러오기=동기 결과와 같은 스프라이트·없는 카드 기억, 정렬 카드 ID. 검증 사본 보유카드·카드그림·다국어·미리보기 400/400(`cc1902a.xml`). **실기기 진입 시간 미측정**(에디터는 텍스처 형식이 달라 재현 안 됨), 미커밋 |
| `CC-20261219-01` | Claude Code | 보유 카드 정렬 동순위를 이름 대신 카드 ID로(언어와 무관하게 같은 순서): 컬렉션 격자 문명→총비용→카드 ID, 런 덱 목록 비용→카드 ID, 예비 격자 카드 ID | `Runtime/Presentation/OwnedCards/`(`OwnedCardCollectionQuery.Compare`, `OwnedCardsSceneController.Collection.cs`·`.cs`) | `main` / 검증 사본 | **소스 완료·격리 검증, 예약 해제**(2026-12-19). 보유 카드·다국어·튜토리얼 보유카드 테스트 186/186(`cc1901a.xml`). 미커밋 |
| `CC-20261218-16` | Claude Code | 파이어월이 걸린 줄에 발동 사이에도 약한 불씨 표시(전투 개선 5차 3번 중 1·2·3·5만: 새 연출 파일, 소환물 아래·터치 비차단, 기존 FlameWall 프레임 재사용·낮은 투명도, 발동 연출 중 숨김·여러 개면 진하게). 남은 횟수 배지·설명 보완은 하지 않음 | 새 `Runtime/Presentation/Battle/FirewallRowEmberVfx.cs`, `BoardPresenter.cs`, `FirewallVfx.cs`(재생 중인 줄 조회), 새 테스트, `docs/battle_rules.md` 파이어월 연출 | `main` / 검증 사본 | **소스 완료·격리 검증, 예약 해제**(2026-12-19). 새 `FirewallRowEmberVfx.cs`(+`.meta`), `BoardPresenter`가 생화학·백린 다음에 `Present`, `FirewallVfx.IsPlayingRow`(재생 중인 줄 목록). 테스트 `FirewallRowEmberTests` 2개(줄·진영 판정·만료 / 소환물 아래·터치 비차단·낮은 크기·옅음·2개면 진하게·불기둥 중 숨김·만료 시 사라짐·패치 재사용). 검증 사본 관련 10개 클래스 89/89(`cc1816b.xml`), 캡처 `TestResults/firewall_embers/`. 실제 Play 화면 미확인, 미커밋 |
| `CC-20261218-15` | Claude Code | 전투 칸 방어력 표시 변경: 스탯 바 위 방어력 띠(`CC-20261218-06`) 취소·삭제, 대신 스탯 바 하트 아이콘 왼쪽에 물리/마법 방어력 아이콘만 표시(숫자 없음, 방전이면 숨김). 보기 나쁘면 아이콘도 없앨 수 있음 | `Runtime/Presentation/Battle/TileTextView.cs`·`TileTextView.DefenseStrip.cs` 삭제→새 `TileTextView.DefenseIcons.cs`, `Tests/EditMode/OccupantDefenseStripTests.cs` 교체, `docs/stat_bar_authoring.md`, 결정·인계 문서 | `main` / 검증 사본 | **소스 완료·격리 검증, 예약 해제**(2026-12-18). 띠 코드·테스트 삭제(`TileTextView.DefenseStrip.cs` 제거, `.meta`는 새 `TileTextView.DefenseIcons.cs`로 이동), 테스트 `OccupantDefenseIconTests`(2개: 하트 왼쪽·바 안·숫자 없음·DontSave·방전 숨김·방패 없으면 원래 너비 / 바 확장 상한·글자와 안 겹침·상대 진영). 검증 사본 관련 12개 클래스 91/91(`TestResults/cc1815b.xml`), 캡처 `TestResults/defense_icons/*.png`(방패 둘+30/120이면 바 150→186, 글자 크기 유지). 2026-12-19 사용자 요청으로 방패 18→21px(하트 22), 바 최대 확장 36→42px: 30/120+방패 둘이면 바 191px, 관련 테스트 7/7, 캡처 `TestResults/defense_icons21/`. 실제 Play 화면·실기기 미확인, 미커밋 |
| `CC-20261218-14` | Claude Code | 전체 EditMode 기존 실패 42개 원인 분석·수정(오래된 테스트 기대값 갱신, 실제 데이터 불일치 수정). 시작 화면 테스트 6개는 `CC-20261218-13` 범위라 제외 | `Tests/EditMode/` 해당 테스트, `ScriptableObjects/StarterTen/Cards/Nuclear.asset`(설명 문구) | `main` / 검증 사본 | **완료·예약 해제**(2026-12-18). 전체 EditMode 42개 실패 → **3개**(`TestResults/cc1814_full.xml`, 4,995/4,998, 34분). 고친 것: ① 오래된 기대값(카드 118장, 강화 표 118/91/116/27, 트랩·실드 등록, 파이어월 즉시 피해 반영, 핵 비용 전력15, 파이어스피어 피해 30, 골렘 HP 20, 전투 씬 손패 간격 사용자 값 225/100, 카드 뒷면 제외, 랜덤 머신 생산 툴팁, 다른 스크립트 마법의 effectAmount, 메테오 키워드 창 없음) ② 실제 데이터 불일치: `Nuclear.asset` 설명 문구를 규칙·cards.json과 같게 ③ 환경 의존: 저장 음량 0이어도 되게(A212·마나캐논, 마나캐논 피격음은 폭발음 뒤로 지연된 설계 반영), Play 모드 진입 시 도메인 재로드로 토큰이 지워져 전투 씬이 시작 화면으로 넘어가던 테스트 2개, 앞 테스트가 남긴 GearButton(뒤로 가기 버튼 테스트는 빈 씬에서), 편집 모드에서 Awake 없이 멀리건 버튼 바인딩 ④ 코드 1곳: `BattleBootstrapper` 오류 토스트가 Play 모드 밖에서는 페이드 없이 바로 보이게(튜토리얼 건물 이동 안내 테스트). 시작 화면 6개는 `CC-20261218-13`이 수정. **남은 3개**: `ReactiveArmourVfxTests.LocalCancellation…`(이후 해결: 접근 이동은 정상(0.28초)인데 첫 사용 로딩으로 한 프레임이 1.26초 걸려 테스트가 이동 중을 못 봄 → 장갑 효과 시작 순간 공격자가 이미 접촉 위치인지 확인하도록 수정, `ReactiveArmourVfxTests`·`TrapPresentationTests` 69/69), `TrapPresentationTests.ReactiveArmourCanceled…`·`SpellCardUsePresentationTests.RealLocalSelfCasts…`(따로 돌리면 통과, 전체 실행 순서에서만 실패). AI 해결기 시간 제한 테스트 2개(`LethalSolver…`, `AiKillSpellPrediction…`)는 이번 전체 실행에서 통과했지만 PC 부하에 따라 흔들릴 수 있음 |
| `CC-20261218-13` | Claude Code | 시작 화면: 로고 없는 새 배경 + 확정한 새 33OR3 로고(용암 균열 OR)를 배경 위 별도 그림으로 표시(배경 잘림 계산에 맞춰 위치) | `Resources/Project333/StartScene/`(GG.png 등 배경 내용 교체, 새 로고 PNG+`.meta`), `GameStartSceneController`(배경 부분)·새 로고 표시 코드, 관련 EditMode 테스트, `docs/start_menu_pixel_ui.md`, `PROGRESS.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `CC-20261218-12` | Claude Code | 에디터 Play 모드에도 프레임 설정(기본 60) 적용, 관련 테스트 수정, 전체 EditMode에서 새 실패 0 확인 | `Runtime/Presentation/Settings/After333DisplaySettings.cs`, `Tests/EditMode/FrameRateAndMulliganPreviewTests.cs`, `docs/audio_settings.md` | `main` / 검증 사본 | **완료·예약 해제**(2026-12-18). `After333DisplaySettings.Apply()`가 에디터에서도 `Application.targetFrameRate`를 설정(`AppliesInThisRuntime` 제거), 테스트는 30/60 설정이 바로 적용되는지 확인하도록 변경. 검증 사본 전체 EditMode(에디터 제한 켬) 4,947/4,989, 30분: 실패 42개 = 기준(CC-20261218-09 제한 없음) 41개 + `AiPhaseOneOverhaulTests.LethalSolver_FindsFiveStepLethalChainBeyondDepthThree` 1개. 이 테스트는 Play 모드와 무관한 일반 테스트이고 해결기가 시간 제한(Stopwatch)으로 탐색해 PC 부하에 따라 흔들림; `AiPhaseOneOverhaulTests`·`FrameRateAndMulliganPreviewTests` 재실행 45/45(`TestResults/cc1812_{full,lethal}.xml`). 사용자 Editor Play 모드 체감은 미확인 |
| `CC-20261218-11` | Claude Code | 에디터 프레임 제한 대비 2단계: 나머지 깨지는 테스트 26개(17개 클래스: 마법·전투 연출, 멀리건, 피격음·배경음, 상대 카드 공개, 보유 카드 상세창)를 `PlayerLoopFrames.Next()`로 수정. 제한 없음·에디터 60프레임 제한 모두 통과 | `Tests/EditMode/` 해당 17개 테스트 파일 | `main` / 검증 사본에서 측정 | **완료·예약 해제**(2026-12-18). 게임 소스 무변경. 17개 파일의 `yield return null` 172곳을 `PlayerLoopFrames.Next()`로 교체. 검증 사본 193개: 제한 없음 188/193, 에디터 60프레임 제한 188/193으로 같음(`TestResults/cc1811a_{base,cap60}.xml`). 남은 실패 5개(`TwoSlotsUseLoweredAnchor…`, `FiveCardHand…`, `BothDirectionsStayOnTile…`, `FailedCommandAndUnconfirmedSnapshot…`, `TrapShortDrag…`)는 CC-20261218-09 기준 측정에서도 제한 없이 실패하던 기존 실패. 1·2단계로 프레임 제한 때문에 깨지던 48개 모두 해결. 남은 일: 에디터에 제한 켜기(`AppliesInThisRuntime`)와 `FrameRateAndMulliganPreviewTests`의 에디터 미적용 검사 수정, 전체 스위트 확인 |
| `CC-20261218-10` | Claude Code | 에디터 프레임 제한 대비 1단계: 빙결/스턴·방전 연출, 손패 드래그·드로우 테스트(22개)를 프레임률과 무관하게 수정. 제한 없음·에디터 60프레임 제한 모두 통과 | `Tests/EditMode/`(StunFreezeVfx·DrainedStatusVfx·HandCardDragLifecycle·HandDrawPresentation 테스트, 새 공용 대기 도우미) | `main` / 검증 사본에서 측정 | **완료·예약 해제**(2026-12-18). 게임 소스 무변경. 원인: EditMode 테스트는 에디터 틱마다 재개되는데, 프레임 제한이 있으면 틱 사이에 게임 프레임이 안 돌 수 있어 `yield return null`이 Update/LateUpdate 실행을 보장하지 못함. 새 `Tests/EditMode/PlayerLoopFrames.cs`(+`.meta`)의 `PlayerLoopFrames.Next()`가 `Time.frameCount`로 실제 프레임을 기다림(Play 모드 밖에서는 기존처럼 한 틱). 4개 파일의 `yield return null` 109곳을 교체. 검증 사본 4개 클래스 45개: 제한 없음 45/45, 에디터 60프레임 제한 45/45(`TestResults/cc1810a_{base,cap60}.xml`), 측정용 임시 변경 복구 확인. 남은 단계: 나머지 26개(마법 연출·멀리건·피격음·배경음 등) 같은 방식 적용 후 에디터 제한 켜기 |
| `CC-20261218-09` | Claude Code | 측정만: 에디터에 60프레임 제한을 걸면 EditMode 테스트가 얼마나 깨지는지(전체 스위트, 제한 없음 기준과 비교) | 검증 사본만(`C:\After333Validation`, 측정용 임시 변경 후 복구), 결과는 PROGRESS·`docs/conversation_decisions.md` | `main` / 검증 사본 | **완료·예약 해제**(2026-12-18). 소스 무변경. 전체 EditMode 4,989개: 제한 없음 41개 실패(기존), 에디터 60프레임 제한 시 90개 실패 → **새로 깨지는 테스트 49개**(22개 클래스; 그중 1개는 에디터 미적용을 확인하는 `FrameRateAndMulliganPreviewTests` 자체), 제한으로 고쳐지는 것 0. 깨지는 테스트는 주로 프레임 수·경과 시간에 기대는 연출 테스트(빙결/스턴·방전 VFX 각 6, 손패 드래그 6, 드로우 4, 마법 연출 등). 실행 시간 32분 → 31분으로 차이 없음. 검증 사본 복구 확인(`TEMP-MEASURE` 없음). 결과 `C:\After333Validation\TestResults\cc1809_{base,cap60}.xml` |
| `CC-20261218-08` | Claude Code | 전투 개선 4차 1·3번: 화면 초당 60프레임(설정 `프레임 30/60`, 기본 60), 멀리건 카드 길게 누르기 미리보기 | 새 `Runtime/Presentation/Settings/After333DisplaySettings.cs`, `GlobalSettingsMenuController.cs`(진동 줄에 프레임 함께 배치), `Battle/BattleMulliganOverlayPresenter.cs`, `ui_{ko,en}.json`(새 `settings.frame_rate*` 키만), `Tests/EditMode/FrameRateAndMulliganPreviewTests.cs`, 관련 docs | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋 |
| `CC-20261218-07` | Claude Code | 튜토리얼 간소화: 6장 → 4개 주제(게임 흐름과 덱 빌딩 / 자원 시스템 / 전투 시스템 / 상점과 카드 강화), 시작 화면 튜토리얼 버튼마다 선택 창, 수동 선택 2장 + 리롤 실습, 카드팩 개봉·강화 실습 제거, 전력 소모 1줄 / 덱 화면 보너스 던전 정보 아이콘 | `Runtime/Application/Tutorial/`, `Runtime/Presentation/Tutorial/`, `GameStartSceneController.Tutorial*.cs`, Draft·Shop·OwnedCards·PackOpening·Battle의 `*TutorialPractice*.cs`, `DraftOverlayPresenter(.Reroll).cs`, `DraftSceneController*.cs`(정보 아이콘), `ui_{ko,en}.json`(새 `draft.bonus_info_*`), 튜토리얼·리롤 관련 EditMode 테스트, `docs/tutorial_*`·`docs/draft_rules.md`·`AGENTS.md`·`docs/conversation_decisions.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋 |
| `CC-20261218-06` | Claude Code | 전투 칸에 방어력 띠: 물리·마법 방어력이 0보다 크면 스탯 바 위에 방패 아이콘+숫자, 방전이면 숨김 | `Runtime/Presentation/Battle/TileTextView.cs`(partial 선언만)·새 `TileTextView.DefenseStrip.cs`, `Tests/EditMode/OccupantDefenseStripTests.cs`, 관련 docs | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋 |
| `CC-20261218-05` | Claude Code | 전투: 손패가 가득 차 버려진 드로우 카드를 양쪽에 공개(연출+전투기록), 남은 10초 째깍 소리, 내 턴 시작 진동 + 설정 `진동` 켜기/끄기(기본 켜짐) | 공용 `Domain/Battle/BattleState.cs`·`Application/Services/BattleDrawService.cs`, `Application/Online/BattleEventDto.cs`·`BattleCombatLogEntryDto.cs`(enum 끝에 새 값), 서버 `Messages/BattleEventDto.cs`·`BattleSessions/BattleSession.cs`, `Runtime/Presentation/`(Battle·Hand·Settings), `ui_{ko,en}.json`, 새 효과음 `Resources/Project333/Audio/Common/TurnTimerTick.wav`, 테스트·`AiChecks`, 관련 docs | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·서버 미배포 |
| `CC-20261218-04` | Claude Code | 전투 씬: 안 되는 행동에 이유 안내(행동 못 하는 소환물·상대 턴·연출 중), 개발용 전투 오류 문구 정리 | `Runtime/Presentation/Battle/`(BattlePlayerInputController·새 BattleActionBlockReasons·새 BattleBootstrapper.InputFeedback), `ui_{ko,en}.json`(`battle.blocked_*` 새 키, `error.battle_*`·`match.connection_failed_powershell` 문구만 — `CC-20261218-03`의 이름 키와 겹치지 않음), `Tests/EditMode/BattleActionBlockReasonTests.cs`, 관련 docs | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `CC-20261218-03` | Claude Code | 게임 이름 변경 **After333 → 33OR3**: 사용자에게 보이는 이름(앱·서버 표시 이름·공개 웹 페이지 원본)과 현행 문서만 변경. 내부 식별자·도메인·패키지 ID·과거 기록은 유지. `productName`·시작 화면 로고·카드팩 6종 그림은 사용자 확인 후 변경 | `ui_{ko,en}.json`(3개 키), `Project333ClientBuildInfo.cs`, `GoogleIdTokenProvider.cs`, `NicknameRules.cs`, `Editor/` 씬 빌더·대화상자 문구, `DeckBuilding_VSlice.unity`(1줄), 서버 `Program.cs`·`GuestAuthService.cs`·일부 `Tools/`, `Web/after333.com/`, `AGENTS.md`·`CLAUDE.md`·`README.md`·`docs/` 현행 문서 | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `CC-20261218-02` | Claude Code | 덱 빌딩: 방금 고른 카드 줄 자동 스크롤·강조, 요일 던전 표시+초기화까지 남은 시간 | `Runtime/Presentation/Draft/`(DraftOverlayPresenter·DeckListColumnsView·DraftSceneController.DailyDungeon), `ui_{ko,en}.json`, `Tests/EditMode/DeckBuildingPickFeedbackTests.cs`, 관련 docs | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `CC-20261218-01` | Claude Code | 게임 전체 UI 다국어화 3·4단계(`AG-20261215-07` 인계): 3단계 런 흐름(드래프트/덱 빌딩·요일 던전·런 보상·매칭) → 4단계 전투 화면·클라이언트 오류 메시지 + 전체 EditMode 회귀(신규 실패 0)·UI 검증기 오류 0/경고 0. 5단계(튜토리얼)는 **사용자 보류**(2026-12-18, 전면 개편 예정) | `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/`(Draft·Battle·Hand·Online·Localization), `Runtime/Application/Accounts/`(Unity 전용 클라이언트; `GameIdRegistrationRules`·`NicknameRules` 제외), `Tests/EditMode/UiLocalizationPhase{3,4}Tests.cs`(+`.meta`), `docs/conversation_decisions.md`, `PROGRESS.md` | `main` / `C:\Project_333` | 3·4단계 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포; 튜토리얼은 사용자 보류 |
| `AG-20261215-07` | Google Antigravity | 게임 전체 UI 다국어화 1·2단계: `ui_ko.json`·`ui_en.json` 분리 로더(`After333Localization.T/Tf`)·검증기 구축 + 1단계(설정·공용 크롬·선물함·광고·시작 화면) + 2단계(상점·카드팩 개봉·보유 카드 크롬/필터/런 덱/직접 구매/강화표) 한/영 실시간 전환 | `Resources/Project333/Localization/ui_{ko,en}.json`, `Runtime/Presentation/Localization/`, `Editor/Project333CardLocalizationValidatorMenu.cs`, `Runtime/Presentation/`(Settings·Ads·GameStart*·공용 뷰·Shop·PackOpening·OwnedCards), `Tests/EditMode/UiLocalizationPhase{1,2}Tests.cs`, `docs/conversation_decisions.md`, `PROGRESS.md` | `main` / `C:\Project_333` | 1·2단계 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포; 3~5단계는 Claude Code 인계 |
| `AG-20261215-06` | Google Antigravity | 전체 카드 다국어화 5단계: 구 한글 `CardArtwork/*.png` 117종 외부 백업 + `CardArtworkBlank/` 통합 단일 베이스(`CardArtwork/` 768×1024 + `Localization/CardResourceIconsAtlas.png`) 전환 + 전수 EditMode 검증 + 문서 최종 정리 | `Resources/Project333/CardArtwork/`, `CardArtworkBlank/`(삭제), `Localization/`, `Runtime/Presentation/Localization/`, `Editor/`, `Tools/Localization/ImportBlankCards.py`, 관련 EditMode 테스트, `docs/`(`card_authoring_checklist.md`·`card_localization_glossary.md`·`conversation_decisions.md`), `PROGRESS.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `AG-20261215-05` | Google Antigravity | 전체 카드 다국어화 4단계: 카드 주변 UI 텍스트 5곳(팩 개봉·보상 카드명, 드래프트/덱 목록 카드명, 길게 누르기 키워드·상태 툴팁, 보유 카드 상세창, 전투 기록 카드명) 한/영 연동 및 실시간 전환 검증 | `Runtime/Presentation/Localization/`, `PackOpening/`, `Shop/`, `Draft/`, `OwnedCards/`, `Battle/`(Tooltips·CombatLog·Bootstrapper), `Tests/EditMode/CardAdjacentUiLocalizationTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `AG-20261215-04` | Google Antigravity | 전체 116종 카드 다국어화 2·3단계: Inbox 전량 `CardArtworkBlank/` 변환 + 미연동 카드 표시 화면 7곳 연동 + 전 116종 `cards_ko.json`·`cards_en.json` 구축 및 전수 자동 검증 | `Resources/Project333/CardArtworkBlank/`, `Resources/Project333/Localization/cards_{ko,en}.json`, 미연동 Presentation 뷰 7곳, `Tests/EditMode/CardLocalizedFacePilotTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `AG-20261215-03` | Google Antigravity | 전체 116종 카드 다국어화 1단계: 언어별 분리 JSON(`Localization/cards_ko.json`, `cards_en.json`)·정식 `After333Localization` API·`Tools/Localization/ImportBlankCards.py`·Editor 검증 메뉴·`docs/card_localization_glossary.md` 구축 | `.gitignore`, `Resources/Project333/Localization/`, `Runtime/Presentation/Localization/`, `Editor/Project333CardArtworkImporter.cs`, `Editor/Project333CardLocalizationValidatorMenu.cs`, `Tools/Localization/ImportBlankCards.py`, `docs/card_localization_glossary.md`, `Tests/EditMode/CardLocalizedFacePilotTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `AG-20261215-02` | Google Antigravity | 다국어 카드 파일럿 9종 확장(`Hero`·`RandomMachine`·`BiochemicalBomb`·`KillingStar`·`ExplosiveReactiveArmour`·`IllusionArray` 추가) + `CardLocalizedFaceOverlay` TMP SDF·인라인 자원 아이콘·3종 효과 박스 자동 분류 업그레이드 | `Resources/Project333/CardArtworkBlank/`(추가 6종 PNG + `CardResourceIconsAtlas.png` + `.meta`), `Resources/Project333/Data/card_localization_pilot.json`, `Runtime/Presentation/Localization/`, `Tests/EditMode/CardLocalizedFacePilotTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `AG-20261215-01` | Google Antigravity | 다국어 카드 런타임 오버레이 파일럿(3종: `A-111`, `Cerberus`, `Earthquake`): 글자 없는 베이스 PNG + 경량 한/영 전환(`After333Localization`) + `CardLocalizedFaceOverlay` + 설정 창 언어 토글 + 주요 카드 뷰(보유카드·프리뷰·드래프트·팩 개봉·전투 손패) 연동 | `Resources/Project333/CardArtworkBlank/`(3종 PNG+`.meta`), `Resources/Project333/Data/card_localization_pilot.json`, `Runtime/Presentation/Localization/`, `GlobalSettingsMenuController.cs`, 주요 카드 뷰 5곳, `Tests/EditMode/CardLocalizedFacePilotTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `AG-20261214-04` | Google Antigravity | 공용 뒤로 가기 버튼(3-D 다크 차콜 슬레이트 · 기본/눌림 2종) 제작 및 5개 씬(드래프트·덱빌딩/요일던전·상점·카드팩 개봉·보유 카드) 좌상단 동일 위치(`24, -24`, `86×86`) 통일 배치 | `Assets/Project333/Resources/Project333/UI/CommonBackButton_{Normal,Pressed}.png`(+`.meta`), `Runtime/Presentation/CommonBackButtonPresenter.cs`, `DraftSceneController`, `DraftOverlayPresenter`, `ShopSceneController`, `OwnedCardsSceneController`, `CardPackOpeningSceneController`, `AccountWalletHeaderLayout`, 관련 EditMode 테스트, `PROGRESS.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `AG-20261214-03` | Google Antigravity | 게임 시작 씬 메인 5버튼(게임 시작·요일 던전 동적 4종·상점·카드팩 개봉·보유 카드) 2행 아이콘화(윗줄 2 + 아랫줄 3) 및 눌림 상태 전용 스프라이트·인터랙션 연출 | `Assets/Project333/Resources/Project333/StartScene/Icons/`(16종 PNG+`.meta`), `Assets/Project333/Runtime/Presentation/StartIconButtonAnimator.cs`, `GameStartSceneController.IconMenu.cs`·`GameStartSceneController*.cs`, `Tests/EditMode/StartIconMenuTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `AG-20261214-02` | Google Antigravity | 카드팩 개봉 연출 리뉴얼 2·3단계: `OpponentCardBack2.png` 기반 3박자 폭발·5장 카드 호선 방출·9-Slice 라운드 글로우 프레임·입체 2.5D 뒤집기·희귀도별 차별화 연출(레어~전설 스포트라이트/이중 충격파/상승 불티/호일 스윕)·골드 변환 스파크 | `Assets/Project333/Runtime/Presentation/PackOpening/CardPackTearAltarView.cs`, `Tests/EditMode/CardPackOpeningSceneTests.cs`, `PROGRESS.md` | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `AG-20261214-01` | Google Antigravity | 카드팩 개봉 연출 리뉴얼 1단계: 단일 `CardPackClosed` UV 분할 기반 "하단 본체 고정 + 상단 절취 띠 실시간 36×4 찢김/말림" 애니메이션, 절취선·틈새 빛 새어나옴 개선, 선반/드래그 고스트 중앙 정렬 보정 | `Assets/Project333/Runtime/Presentation/PackOpening/`(`CardPackTearMeshGraphic.cs`, `CardPackTearAltarView.cs`, `CardPackOpeningSceneController.cs`, `CardPackVisualCatalog.cs`), `Tests/EditMode/CardPackOpeningSceneTests.cs`, `docs/conversation_decisions.md`, `PROGRESS.md` | `main` / `C:\Project_333` | 1단계 소스 완료·격리 검증(아래 항목, 예약 해제), 사용자 에디터 Play 확인 후 2·3단계 진행 대기 |
| `AG-20261213-02` | Google Antigravity | 카드팩 개봉 전용 씬(`CardPackOpening_VSlice`) + 미개봉 보관함(`user_pack_inventory`) + 절취선 드래그 개봉·모두 열기 + 6종 카드팩 아트 & 개봉 효과음 + 상점/런/요일 던전 보관함 적립 전환 + 튜토리얼 상점→개봉 씬 실습 + 선물함 관리자 6종 카드팩 지급 | 마이그레이션 `0037`~`0038`, 서버 Shop/Packs/Runs/BattleResults/Gifts/Auth/Program·`ManageGifts.ps1`·`WeeklyEconomyReport.sql`, `Assets/CardPackOpening_VSlice.unity`, `EditorBuildSettings`, 6종 팩 PNG/WAV & `.meta`, 앱 PackOpening/Shop/Draft/GameStart/GiftInbox/Tutorial/Accounts, RunAuthorityChecks·EditMode 테스트, 문서 | `main` / `C:\Project_333` (CC-20261212-06~08, CC-20261213-02~03, AG-20261213-01 미커밋 변경 위) | 소스 완료·격리 검증(아래 항목, 예약 해제), 미커밋·미배포 |
| `CC-20261213-03` | Claude Code | 경제 개편 2단계(설계 §5·§6): 카드 직접 구매, 남는 사본 골드 변환, 강화 요청 비용 확인, 런 카드팩 추첨 경로 통합 | 새 마이그레이션 `0035`, 서버 Cards/Shop/Runs/BattleResults/Economy·Program, 앱 보유 카드 상세·상점·런 보상·요일 던전·대기 작업 복구, 관련 검사·문서 | `main` / `C:\Project_333` (02 미커밋 변경 위에서 작업) | 소스 완료·격리 검증(아래 항목), 미커밋·미배포 |
| `CC-20261213-02` | Claude Code | 경제 개편 1단계([설계](docs/economy_design.md) §14): 강화 비용·상점 가격·런/요일 던전 보상·광고·신규 마스터 기프트·가격 서버 관리·구매 가격 필수 확인 | 새 마이그레이션 `0034`, 서버 Shop/Cards/Runs/DailyDungeon/Ads/Auth/Gifts·Program, 공용 `CardUpgradeRules`, 앱 상점·보유 카드·요일 던전·런 보상·튜토리얼, 관련 검사·문서 | `main` / `C:\Project_333` (06~08 미커밋 변경 위에서 작업) | 소스 완료·격리 검증(아래 항목), 미커밋·미배포 |
| `CC-20261212-06` | Claude Code | 규칙 문서 + 보너스 던전(런당 1회, 승리 시 골드 10 + 런 1승) / 서버·앱·튜토리얼·검사 | `docs/daily_dungeon.md`, `Challenges/`, `BattleResults/BattleResultStore.cs`, 새 마이그레이션, Draft·Tutorial·BattleAutoReturn 문구, 관련 테스트·문서 | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목), 미커밋 |
| `CC-20261212-07` | Claude Code | 별의 조각: 지갑·강화 비용(카드 3/13/33, 골드 10/100/333, 별의 조각 3/33/333)·상점 판매(33골드)·런 보상(3승당 1)·선물함·화면 | 지갑/강화/상점/런 보상/선물함 서버·DTO, OwnedCards·Shop·GameStart UI, 아이콘, 튜토리얼 강화 실습 | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목), 미커밋 |
| `CC-20261212-08` | Claude Code | 요일 던전: 하루 1번 덱 빌딩·하루 3회·KST 자정·요일별 보상, 기존 씬 모드 재사용 | 새 마이그레이션·서버 Daily 서비스·Program 엔드포인트·BattleSession 연결, GameStart 버튼, Draft/DeckBuilding 모드, 자동 복귀 | `main` / `C:\Project_333` | 소스 완료·격리 검증(아래 항목), 미커밋 |

## 2026-12-19 — 튜토리얼 개선 6가지 (`CC-20261219-07`, 소스 완료·격리 검증, 미커밋·미배포)

- **사용자 결정**: 추천 1~6 모두 진행, 순서 1~4 → 5 → 6. 직접 주신 두 문장(리롤, 전력 소모)은 따옴표까지 그대로.
- **① 대사만 이어지는 구간**: 멀리건 확인 뒤 손패 펼치기 전 11줄 → 8줄(전투 목표+마스터 능력치, 번갈아 턴+드로우+골드 수입, 자원 비증가+이월을 각각 한 줄로; 선공 골드 3/후공 4는 한 번만). `TutorialSession` 82 → **79단계**, `ThirdChapterStep` 46→43, `FourthChapterStep` 76→73. 빠진 Cue(`MasterStats`·`BattleTurns`·`CarryResources`)는 enum에 남기고 쓰지 않음.
- **② 용어·표기**: 화면과 같게 전설(레전더리)·손패(핸드)·마법 카드(스펠)·피해(데미지)·스켈레톤아처(카드 이름), 작은따옴표는 ‘’, 띄어쓰기(필요 없다면, 쓰여 있는, 그려져 있네, 입은 거지, ‘마나의 샘’ 카드 등), 끝 공백 제거.
- **③ 주문력**: 2단계 마나의 샘 설명에 “마법의 위력을 높이는 ‘주문력’도 20 올려주네” 추가(3단계 파이어볼 대사가 처음 쓰던 용어).
- **④ 속공**: 2단계 고블린 소환 직후 대사를 “잘했네! 고블린이 자네 전장에 소환되었군.”으로 줄이고 속공은 3단계 첫 대사에서만.
- **⑤ 건물 이동 실패 문구**(공용 규칙, 서버도 링크): `MoveService` “이 유닛은 이동 불가능합니다.” → “이 소환물은 이동할 수 없습니다.”, `battle.rule_unit_cannot_move` 한국어/영어(This summon cannot move.) 갱신. 배포 전 운영 서버가 보내는 이전 문구도 영어로 바뀌게 `battle.rule_unit_cannot_move_legacy` 추가(ko/en 1038키 일치). 교환 대상이 건물일 때의 “대상 유닛은 이동 불가 상태입니다.”는 범위 밖이라 그대로.
- **⑥ 자동 검사**: `TutorialSceneControllerTests.EveryStepKeepsDialogueAndGuideOffTheHighlightedTargets` — 1~4단계 79단계를 모두 돌며 매 단계 대화창·개방 방주 그림이 초록 테두리와 겹치는지 확인(덱 빌딩은 실제 UI, 전투 실습은 같은 공용 명령 + 완료 콜백, 덱 소진 연출은 편집 모드에서 끝나지 않아 연출만 종료). 수정 전 덱 빌딩 배치 코드로 돌리면 리롤 단계 9·10을 잡아냄(`cc1907_d_base.xml`). **한계**: 배치 실행 Unity 화면은 640×480(4:3) 고정이고 Game 뷰 해상도 변경도 반영되지 않음(임시 탐침으로 확인, 탐침 파일 삭제). 전투판(`BoardPresenter`)·멀리건 배치가 `Screen.width`를 직접 읽어 다른 비율을 흉내 내면 실제와 달라지므로 16:9·폰 비율은 자동 검사하지 않음.
- **새/바뀐 테스트**: `TutorialSessionTests`(79단계, 새 `DialogueUsesOneTermPerIdeaAndExplainsSpellPowerAndHasteOnce`), `TutorialCombatBattleTests`(새 이동 문구·미리보기 대사), `TutorialSceneControllerTests`(전체 단계 겹침 검사).
- **문서**: [tutorial_script_ko.md](docs/tutorial_script_ko.md)(코드에서 다시 생성), [tutorial_implementation.md](docs/tutorial_implementation.md)(단계 수·자동 검사·이동 문구).
- **검증**: 격리 Unity EditMode(`C:\After333Validation`) 튜토리얼·리롤·카드팩·다국어 1~4단계·이동·전투 복귀 14개 클래스 **179/179 PASS**(`cc1907_final.xml`). 중간: 1~4 적용 후 88/88(`cc1907_a`), 5 적용 후 16/16·31/31(`cc1907_b`·`c`). 서버 `Project333.PvpServer` Release 빌드 0 오류(`TempBuild\CC1907`). `git diff --check` 이상 없음. Play 화면·실기기·서버 배포 미확인.
- **다음 행동**: Play 모드에서 16:9·폰 비율로 튜토리얼 전체를 한 번 보기(특히 덱 빌딩 리롤, 전투 대화창 위치, 4단계 Level Up 버튼). 서버 배포 시 새 이동 문구 반영.

## 2026-12-18 — 시작 화면: 로고 없는 새 배경 + 33OR3 로고를 별도 그림으로 표시 (`CC-20261218-13`, 소스 완료·격리 검증, 미커밋·미배포)

- **사용자 결정**: 명판까지 새로 디자인한 로고(이미지 도구로 만든 용암 균열 OR 시안 → O 오른쪽 아래·R 왼쪽 위를 큰 균열과 합치고 R을 왼쪽 위로 옮김, 생성 도구 표시는 사용자가 직접 지움)를 확정. 사용자가 기존 배경에서 로고를 지운 그림을 주고 "이 그림을 배경으로, 로고는 그 위에 따로" 표시하기로 했다.
- **배경**: `StartScene/GG.png`(씬의 `_backgroundSprite`, GUID 유지)를 사용자 그림 원본 `Downloads/NoTextStartSceneBackground.png`(2636×1472)로 교체. 경로 기본값용 `GameStartBackground.png`·`GameStartBackgroundAfter333-20261002.png`도 같은 그림의 1672×934판으로 교체(이중 로고 방지). `.meta` 무변경.
- **로고**: 새 `StartScene/GameStartLogo.png`(1984×1211 투명, 원본 `Art/Concepts/33OR3Logo_merged_Rmoved.png`) + `.meta`(Sprite, 부드러운 필터링·밉맵 — 화면에서 약 3배 축소되므로). 새 `Runtime/Presentation/StartTitleLogo.cs`가 Play 때 배경 Image 아래에 `TitleLogo`를 붙인다(모든 UI 뒤, 입력 막지 않음). 메뉴·로그인 창처럼 **화면 높이 기준**으로 배치: 가로 가운데, 중심 = 위에서 25.5%, 높이 = 화면 높이의 36%(폭은 로고 비율). `GameStartSceneController`에 Title Logo Sprite / Resource Path / Center From Top / Height 칸 추가(기본값으로 동작, 씬 무변경). 튜토리얼 연습 화면에도 같은 로고.
- **테스트 추가**: `StartTitleLogoTests`(그림 로드, 화면 비율별 크기·위치, 중복 생성 없음, 실제 시작 씬에서 로고 아래쪽이 로그인 창·아이콘 메뉴보다 위 — 1440/1920/2340/2400/2560×1080, `AFTER333_LOGIN_CAPTURE_DIR`이면 `logo-*.png` 저장).
- **검증**(`C:\After333Validation`): `StartTitleLogoTests`·`StartIconMenuTests`·`GameStartTutorialEntryTests`·`AccountLoginGateLayoutTests` **41/41 통과**(`cc1813_logo_layout2.xml`, 화면 캡처 같은 폴더). 시작 화면 관련 넓은 묶음(`cc1813_logo_after.xml`) 97개 중 실패 5개는 모두 `GameStartSafeAreaTests.ActualStartScene_MenuStaysOnBackgroundCenter_WithAsymmetricSafeArea`("StartGameButton must use the full-screen background center", -124) — **이번 변경을 검증 사본에서 되돌려도 똑같이 실패**(`cc1813_safearea_reverted.xml`)하므로 무관. 오늘 01:10 `cc1218_final`에서는 통과했으니 그 뒤 다른 변경으로 생긴 것으로 보이며 원인은 미조사. 변경 파일 `git diff --check` 새 경고 0.
- **미검증**: 사용자 Editor Play 실화면·실기기. 로고는 Play 중에만 붙으므로 Editor Scene 뷰(편집 모드)에는 보이지 않는다.
- **추가(같은 날, `CC-20261218-14` 세션 요청)**: 시작 화면 테스트 2묶음을 아이콘 2줄 메뉴(AG-20261214-03)에 맞게 고침 — `GameStartSafeAreaTests`는 버튼마다가 아니라 **줄마다** 배경 가운데 정렬을 확인, `CardPackOpeningSceneTests.ActualStartScene_AddsCardPacksButton…`은 형제 순서 대신 **아랫줄에서 상점과 보유 카드 사이·같은 높이**를 확인(저장된 씬은 자기 순서를 유지하고 코드는 새로 만들 때만 순서를 옮기므로). 씬·게임 코드 무변경. 원인: 씬에는 12-14부터 2줄 배치가 저장돼 있었고, 검증 사본에 그 씬이 오늘 복사된 뒤 드러남. `cc1813_testfix.xml` 26/26 통과(로고 테스트 포함).

## 2026-12-18 — 튜토리얼 4단계 간소화 · 선택 창 · 덱 화면 보너스 던전 정보 아이콘 (`CC-20261218-07`, 소스 완료·격리 검증, 미커밋)

- **사용자 결정**: 자원·전투는 깊게, 덱 빌딩·덱 화면·상점·강화는 짧게. 6장 → `1. 게임 흐름과 덱 빌딩` / `2. 자원 시스템` / `3. 전투 시스템` / `4. 상점과 카드 강화`. 시작 화면 튜토리얼 버튼은 **누를 때마다** 세로 목록 선택 창(제목만, ‘처음부터’ 없음 — 1이 도입부터). 수동 선택 2장 + **실제 리롤 버튼 실습** 1회, 카드팩 개봉·절취선·강화 실습 제거, 전력 소모는 전투에 한 줄(리롤·전력 소모 대사는 사용자 문장 그대로). 빠진 내용은 따로 안내하지 않고 첫 방문 안내도 만들지 않음. 보너스 던전은 덱 화면 버튼의 `i` 아이콘으로 설명.
- **결과**: 136단계(대사 102·실습 34) → **82단계**(대사 56·실습 26), 예상 약 20~30분 → 13~20분(글자 수·실습 수로 어림, 실측 아님). 대본: [tutorial_script_ko.md](docs/tutorial_script_ko.md), 구현: [tutorial_implementation.md](docs/tutorial_implementation.md).
- **코드**: `TutorialSession.cs`(Steps 82개, 경계 `FirstChapterStep` 2 / `SecondChapterStep` 14 / `ThirdChapterStep` 46 / `FourthChapterStep` 76, 전투 시작 `ResourceBattleStep` 21, `SelectChapter(1~4)`, `ManualDraftPicks` 2, 새 `TutorialAction.RerollOffer`·Cue 4개는 enum 끝에 추가, 기존 값 유지). 새 `TutorialChapterSelectionView.cs`(시작 화면·튜토리얼 공용 목록), `GameStartSceneController.Tutorial.cs`(버튼 → 목록, 고른 번호만 `TutorialRuntimeIsolation.RequestEntry(chapter)`로 전달), `TutorialSceneController*.cs`(장면 선택을 단계 번호 대신 `Chapter`·Cue로, 6장 오프셋 하드코딩 제거, 4단계는 설명만), `DraftOverlayPresenter(.Reroll).cs`(튜토리얼 로컬 리롤: 실습 단계에서만 눌림, 서버 요청 없음), `OwnedCardsSceneController.TutorialPractice.cs`(`ShowTutorialCardDetail` 표시 전용), `BattleBootstrapper.TutorialPractice.cs`(장 번호 매핑). 새 `DraftSceneController.BonusDungeonInfo.cs` + `ui_{ko,en}.json` `draft.bonus_info_title/body`(본 런 덱 화면만, 덱 빌딩·요일 던전·튜토리얼 숨김, 서버 요청 없음). 상점·카드팩 개봉 씬의 튜토리얼 훅은 남겼으나 튜토리얼에서 쓰지 않음. 튜토리얼 문구는 다국어화 보류 결정대로 한국어.
- **검증**: 격리 Unity EditMode(`C:\After333Validation\TestResults\cc1807g.xml`, 튜토리얼·리롤·덱 화면·카드팩·다국어 등 26개 클래스) **299/302 PASS**. 새 테스트: `BonusDungeonInfoButtonTests`(2), `TutorialSessionTests`·`TutorialSceneControllerTests` 새 사례(선택 창 세로·제목, 시작 화면 요청 주제, 리롤 실습, 4단계 설명만), `GameStartTutorialEntryTests`(버튼마다 목록·닫기). 실패 3건은 이번 변경과 무관한 기존 문제였고(2026-12-19 원인 확인), 다른 세션이 이미 고침: `TutorialCombatBattleTests.ActualCombat…`(골렘 남은 HP 13, 기대 23 — 12-06 골렘 HP 30→20 변경 뒤 낡은 기대값 30−7, 실제 피해 7은 대사와 일치 → `CC-20261218-14`가 "최대 HP−7"로 수정), `TutorialCombatBattleTests.AttemptBuildingMove…`(안내창 `activeSelf` false — 페이드 코루틴이 Play 모드에서만 돌아 편집 모드 테스트에서 창이 켜지지 않던 12-11부터의 기존 실패 → `CC-20261218-14`가 `BattleBootstrapper`에 Play 모드 밖 즉시 표시 분기 추가), `CardPackOpeningSceneTests.ActualStartScene…`(카드팩 버튼 형제 순서 — 12-14 아이콘 2줄 메뉴 뒤 낡은 기대값, Editor 재저장 추정은 틀림 → 같은 날 위치 검사로 수정). 수정이 반영된 작업 트리로 두 클래스 재실행 **18/18 PASS**(`cc1807_fix3.xml`). 실기기·앱 빌드 미확인.
- **추가 수정(2026-12-19, 사용자 보고)**: 덱 빌딩 화면에서 개방 방주 대화창(화면 아래 가로 전체)이 오른쪽 덱 패널 아래 끝의 리롤 버튼을 덮어 리롤 실습 때 버튼이 안 보이던 문제. `TutorialSceneController.PracticeView.cs`의 덱 빌딩 대화창 배치에서 오른쪽 끝을 실제 덱 패널 왼쪽(−12px, 최소 화면 55%)까지로 줄임. 실제 게임 화면·리롤 버튼 위치는 그대로. `TutorialSceneControllerTests` 리롤 실습 사례에 대화창·안내 인물 그림이 리롤 버튼 강조와 겹치지 않는지 검사 추가 — 수정 전 코드에서 실패 확인(`cc1807_reroll_base.xml`), 수정 후 `TutorialSceneControllerTests`·`DeckBuildingRerollTests` **41/41 PASS**(`cc1807_reroll.xml`). Play 화면 미확인.
- **다음 행동**: Play 모드로 시작 화면 → 선택 창 → 각 단계 흐름과 리롤 실습, 덱 화면 `i` 아이콘 위치를 눈으로 확인. 튜토리얼 문구 다국어화(보류 해제 시).

## 2026-12-18 — 게임 이름 After333 → 33OR3 (`CC-20261218-03`, 소스 완료·격리 검증, 미커밋·미배포)

- **사용자 결정**: 공개 이름을 **33OR3**(숫자 33 + 영문 대문자 O·R + 숫자 3)으로 바꾼다. 시작 화면 로고는 33·3을 크게, OR은 작게, OR 뒤의 3은 붉은색. 카드팩 6종은 글자만 바꾼 시안대로. 앱 이름(`productName`)도 변경하고 이 PC의 Editor 저장값을 옮긴다. 결정 원문: [conversation_decisions](docs/conversation_decisions.md).
- **화면·앱**: `ui_{ko,en}.json` 3키(`shop.reveal_missing_art`, `error.google_browser_done`·`_failed`), 설정 창 빌드 표시(`Project333ClientBuildInfo.FormatDisplay` → `33OR3 <버전>`), Windows Google 로그인 브라우저 완료 페이지 제목(`GoogleIdTokenProvider`), `DeckBuilding_VSlice.unity` 제목 기본 문자열 1줄(런타임에 지워지는 값), Editor 씬 생성 도구의 제목·부제(`DRAFT/SHOP/COLLECTION / 33OR3`)·선물 미리보기, Editor 검증 대화상자 제목. `ProjectSettings` `productName: 33OR3`(새 Windows 빌드는 `33OR3.exe`/`33OR3_Data`, Android 아이콘 이름 33OR3). Editor 저장값 49개를 레지스트리 `HKCU\Software\Unity\UnityEditor\DefaultCompany\33OR3`로 복사(이전 `...\After333` 키는 남겨 둠).
- **그림**: 시작 화면 로고를 기존 명판·청록 3을 재사용해 다시 그림. 시작 씬이 실제로 쓰는 배경은 `_backgroundSprite`에 직접 연결된 `StartScene/GG.png`(2752×1536, 경로 설정보다 우선)이고, 같은 구도의 저해상도판 `GameStartBackground.png`·`GameStartBackgroundAfter333-20261002.png`(경로 기본값)도 함께 바꿈. 처음에는 GG.png를 쓰지 않는 후보로 오판해 빠뜨렸고, 사용자 Play 확인으로 발견해 같은 날 GG.png에 별도로 다시 그렸다(GG는 따로 렌더링한 판이라 명판 폭·위치가 달라 좌표를 새로 잡음). 이어서 사용자 요청으로 OR을 숫자 높이의 약 18%로 줄여 33과 3 사이 허리에 끼우고 세 숫자를 붙여 333처럼 보이게 다시 그림(세 장 모두). 이후 사용자가 명판까지 새로 디자인하기로 하고 이미지 도구로 만든 새 로고 시안(용암 균열 OR, 2000×1500 투명 PNG)을 제공했다. 요청대로 O 오른쪽 아래·R 왼쪽 위를 막던 바위 두 개를 같은 균열의 용암으로 메워 큰 균열과 합친 수정본을 `Art/Concepts/33OR3Logo_merged.png`에 저장했고, 이어서 R을 왼쪽 위로(왼쪽 22·위 32px) 부드러운 국소 변형으로 옮긴 판을 `33OR3Logo_merged_Rmoved.png`에 저장(O·33·빨간 3·투명 영역 불변; 게임 미적용; 시작 배경 교체·배치는 다음 단계, 원본 오른쪽 아래의 생성 도구 표시는 손대지 않음). `UI/Shop/CardPackStates.png`의 `AFTER333` → `33OR3` 후 `Tools/Art/GenerateRarityCardPacks.py`의 `recolor_sheet`로 희귀도 5장 재생성(생성기 결과와 픽셀 일치 확인). 크기·파일 이름·`.meta` 그대로. 생성 스크립트와 원본 복원 방법은 세션 공유 메모 폴더 `rename_33OR3_cc20261218_03/`.
- **서버(미배포)**: `Program.cs` 표시 이름 `33OR3 PvP Server`(`/`·`/health`·`/server/status`)·연결 메시지·시작 로그, `GuestAuthService` Google 연결 오류 문구 2개, `WeeklyEconomyReport.sql` 제목, `NewPublicPvpTesterBrief.ps1` 브리프 제목·파일 이름·실행 파일 이름. 공용 `NicknameRules` 금칙어에 `33or3` 추가(`after333` 유지 — 서버 배포 + 앱 빌드 때 반영).
- **웹 원본**: `Web/after333.com/` 4페이지 + CSS 주석의 서비스 이름. 주소·문의 메일·약관 버전 날짜는 그대로. 공개 페이지는 이미 게시돼 있고(2026-12-18 확인, 버전 2026-12-09) 아직 이전 이름이다.
- **문서**: `AGENTS.md` 제품 이름 규칙(23,581 bytes), `CLAUDE.md`, `README.md`, `implementation_contract.md`·`game_design.md` Product Naming, `docs/` 현행 문서 제목·본문, 테스터 안내의 실행 파일 이름(`33OR3.exe`).
- **일부러 남긴 `After333`**: 코드·파일 이름(`After333Localization`·`After333SoundEffects`·`After333_Lobby.mp3`·`GameStartBackgroundAfter333-…png` 등), PlayerPrefs 키(`After333.*`·`Project333.*`), Android/iOS 플러그인 패키지·키 이름(`com.after333.*`), `com.after333.game`, `after333.com`·`api.after333.com`·`supportafter333@gmail.com`, `after333.service`·`/etc/after333`·DB 사용자, `AFTER333_*` 검사용 환경변수·임시 DB 이름, `%LOCALAPPDATA%\After333` 운영 도구 경로, `C:\After333Validation`, Editor 메뉴 경로 `After333/Visuals`, 개발 로그 접두어(`[After333 …]`, `[After333] …`), Google Cloud 프로젝트·OAuth 클라이언트 이름, 방화벽 규칙 이름, 날짜 있는 기록·`docs/archive/`·졸업/학기 발표 문서·과거 제작 기록, 사용하지 않는 배경 후보(`GG.png`·`배경화면후보.png`).
- **테스트 추가**: `NicknameRulesTests`(33OR3·After333 금칙), `Project333ClientBuildInfoTests`(빌드 표시가 `33OR3 1.2.3`으로 시작), `UiLocalizationPhase1Tests.UiCatalog_UsesCurrentPublicGameName`(한/영 카탈로그에 새 이름, 옛 이름 없음).
- **검증**: `C:\After333Validation` EditMode 관련 30개 클래스 **351/351 통과**(`TestResults\cc1803_rename3.xml`, UI 카탈로그 검증기를 부르는 다국어 1~4단계 테스트 포함). 서버 `Project333.PvpServer` Release 빌드 오류 0. 게임 글꼴(`NeoDunggeunmoPro`)로 렌더: 영문 O와 숫자 0(사선) 구별, 이름 폭 180 → 120으로 줄어 넘침 없음. 이번 변경 파일 `git diff --check` 새 경고 0, 새 파일 없음(`.meta` 누락 0). 첫 실행은 다른 세션이 검증 사본에 둔 임시 파일 `ZzTempBattleCapture.cs`의 컴파일 오류로 시작하지 못했고, 그 파일은 그 세션이 이후 지웠다.
- **미검증**: Unity Editor Play 모드 실화면(로고·카드팩 표시), 실기기, Android 빌드의 아이콘 이름, Windows 빌드 실행 파일 이름, 서버 배포, 웹 게시.
- **사용자 작업(저장소 밖)**: Google Auth Platform Branding 앱 이름, Google Play Console 앱 이름·스토어 등록정보, LevelPlay 대시보드 앱 이름, 웹 페이지 다시 게시(약관 버전은 유지하기로 결정 — 업로드만), 서버 배포(표시 이름·금칙어), 앱 다시 빌드. 도메인·패키지 ID는 바꾸지 않는다.

## 2026-12-18 — 초당 60프레임 설정 · 멀리건 카드 길게 누르기 미리보기 (`CC-20261218-08`, 소스 완료·격리 검증, 미커밋)

- **사용자 결정**: 네 번째 전투 개선 목록 중 1·3번 진행(추천안대로 설정 `프레임 30/60`, 기본 60).
- **프레임(1번)**: 지금까지 아무 곳에서도 `Application.targetFrameRate`를 정하지 않아 휴대폰은 Unity 기본 30fps였다. 새 `After333DisplaySettings`(PlayerPrefs `After333.Display.FrameRate`, 30/60만, 기본 60)가 앱 시작 때 적용한다. **빌드된 앱에서만 적용하고 에디터는 그대로**: 에디터 Play 모드까지 60으로 묶으면 화면 갱신과 에디터 테스트 진행이 어긋나 기존 멀리건 연출 테스트 3개가 실패했다(검증 사본에서 적용을 끄면 3/3 통과로 확인). Windows는 VSync가 켜져 있으면 모니터 주기가 우선한다. 설정 화면의 진동 줄 오른쪽에 `프레임 [30] [60]`(진동 버튼도 같은 줄에 맞게 좁힘; 설정 창 높이 그대로).
- **멀리건 미리보기(3번)**: 멀리건 카드 5장에 손패와 같은 길게 누르기 미리보기(`CardHoldPreview` → `DeckCardPreviewOverlay`, 강화 반영 능력치·특수효과 설명)를 붙였다. 미리보기를 연 누름은 교체 선택으로 이어지지 않는다. 코드: `BattleMulliganOverlayPresenter.AttachCardHoldPreview`.
- **검증**: 격리 Unity EditMode 관련 9개 클래스 **96/97 PASS**(`cc1808b.xml`, 새 `FrameRateAndMulliganPreviewTests` 2개 포함). 남은 1개 `BattleMulliganDesignTests.FiveCardHand…`는 이전 기록부터 실패하던 기존 실패. 실제 휴대폰의 부드러움·발열·배터리는 미확인. 서버 변경 없음.

## 2026-12-18 — 전투 칸에 방어력 띠 (`CC-20261218-06`, 소스 완료·격리 검증, 미커밋)

- **사용자 결정**: 세 번째 전투 개선 목록 중 5번만 진행. 방전 상태에서는 방어력이 0이 되므로 띠도 숨긴다.
- **동작**: 소환물의 현재 적용 방어력(`EffectivePhysicalDefense`/`EffectiveMagicDefense`, 버프 포함·방전이면 0)이 0보다 크면 스탯 바 바로 위에 작은 띠를 띄운다. 물리 방어는 빨간 방패, 마법 방어는 파란 방패 아이콘(길게 누르기 미리보기와 같은 그림) + 숫자. 0인 쪽은 표시하지 않고 둘 다 0이면 띠 없음. 양쪽 소환물 모두 표시(상대 은신 소환물도 기존 스탯 바처럼 표시). 환술 배지가 있으면 겹치지 않게 왼쪽으로 비킨다. 실행 중에만 만들고 씬에 저장하지 않음.
- **조절**: TileTextView Inspector의 `Defense Strip` 묶음(표시 여부·높이 22·바와의 간격 2·아이콘 16×16·글자 16).
- **수정**: `TileTextView.cs`(partial 선언 + `BindStatBar` 끝에서 호출), 새 `TileTextView.DefenseStrip.cs`.
- **검증**: 격리 Unity EditMode 관련 10개 클래스 **90/90 PASS**(`cc1806.xml`, 새 `OccupantDefenseStripTests` 2개: 값·위치·방전 숨김·상대 표시·환술 배지 회피·글자 잘림 없음). 단독 타일 캡처(`TestResults/cc1806_strip.png`)로 바 위 배치 확인. 실제 유닛 그림과 겹치는 정도·휴대폰 가독성은 미확인. 서버 변경 없음.

## 2026-12-18 — 전투: 손패가 가득 차 버려진 카드 공개 · 남은 10초 째깍 소리 · 내 턴 진동 (`CC-20261218-05`, 소스 완료·격리 검증, 미커밋·서버 미배포)

- **사용자 결정**: 추가 개선안 1·6번 진행. 상대가 버린 카드도 **공개**, 진동은 **기본 켜짐**. 손패 근처의 `9/10` 장수 표시는 **넣지 않는다**(사용자 정정, 같은 날).
- **버려진 드로우 카드(1번)**: 손패가 최대일 때 뽑은 카드는 지금처럼 덱에서 빠진 뒤 버려지고(규칙 변경 없음), 이제 기록된다. 공용 `BattleState.DiscardedDrawEvents`·`RecordDiscardedDraw`(`BattleDrawService`에서 기록, 일반 드로우 목록과 분리해 드로우 연출·장수에 섞이지 않음). 서버 `BattleSession.AppendDiscardedDrawEvents`가 새 전투 이벤트 `CardDiscarded = 24`(카드 ID 포함)와 새 전투기록 `HandFullDiscarded = 50`(카드 미리보기 포함)을 만든다. 시청자별 가림 없음(양쪽 공개). 앱은 `HandFullDiscardView`로 카드 앞면을 1초 보여 준 뒤 주황색으로 타며 사라지게 한다(내 카드는 손패 위, 상대 카드는 상대 손패 아래, 입력 막지 않음). 전투기록: `상대방의 손패가 가득 차 고블린 버려짐` / 행 배지 `버려짐`. 로컬(튜토리얼) 전투에는 연출을 넣지 않음.
- **째깍 소리·진동·설정(6번)**: 내 턴의 마지막 10초(타이머가 빨개지는 구간)에 1초마다 째깍 소리(새 `Resources/Project333/Audio/Common/TurnTimerTick.wav`, 코드로 만든 70ms 효과음, `After333SoundEffects` 등록). 상대 턴·멀리건·튜토리얼은 소리 없음. 내 턴 시작(내 턴 배너)에 짧은 진동: Android 시스템 진동 40ms(실패하면 `Handheld.Vibrate`), iOS `Handheld.Vibrate`, 에디터·PC 없음. 설정 화면 언어 아래에 `진동 켜기/끄기`(`After333HapticsSettings`, PlayerPrefs `After333.Haptics.Enabled`, 기본 1). 자리를 위해 전투기록·언어 줄 간격을 82→74로 줄이고 설정 창 높이를 1020→1040으로 늘림(런타임 생성, 씬 무변경).
- **호환**: 새 enum 값은 끝에 추가. 구버전 앱 + 새 서버: 새 이벤트는 무시되고 새 전투기록 줄은 기존 대체 줄로 보임. 새 앱 + 구버전 서버: 버려진 카드 표시만 없음.
- **검증**: 서버 Release 빌드 오류 0. AiChecks 새 `--hand-full-discard-only` PASS(턴 시작 드로우가 가득 찬 손패에서 버려짐·손패 그대로·덱 1장 감소·양쪽 시청자 모두 카드 공개·턴 시작 드로우 기록 없음·재접속 기록 유지), 기존 `--combat-log-previews-only`·`--pvp-presentation-delay-only`·`--turn-timeout-delivery-only` PASS. 격리 Unity EditMode 관련 14개 클래스 **172/172 PASS**(`cc1805.xml`, 새 `HandFullDiscardAndHapticsTests` 5개 포함; 첫 실행은 새 파일의 변수 이름 중복 컴파일 오류로 실패 → 고친 뒤 재실행). 실제 Play·휴대폰 진동·소리 크기 미확인. **서버 배포가 있어야 버려진 카드가 보인다.**

## 2026-12-18 — 전투: 안 되는 행동에 이유 안내 · 개발용 오류 문구 정리 (`CC-20261218-04`, 소스 완료·격리 검증, 미커밋)

- **사용자 결정**: 전투 씬 개선 추천 12가지 중 3·4번부터 진행.
- **안 되는 행동 안내(3번)**: 행동할 수 없는 내 소환물을 누르거나 끌면 이유를 짧은 알림(기존 전투 알림 위치)으로 보여 준다. 순서: 방전 → 봉인 → 빙결 → 폐관수련(행동 불가) → 스턴(공격 불가) → 소환한 턴 → 이미 공격 → 공격력 0. 공격할 일이 없는 건물(자원 건물 등)은 조용히 둔다. 상대 턴이나 내 턴 종료 뒤에 내 소환물을 누르거나 끌기, 손패 카드를 끌면 `자신의 턴에만 행동할 수 있습니다.`, 내 턴의 연출 중이면 `연출이 끝난 뒤 행동할 수 있습니다.`. 빈 칸·상대 칸을 누르는 것은 안내하지 않는다. 같은 안내는 1.5초 안에 다시 띄우지 않는다. 멀리건·전투 종료·튜토리얼 전투에서는 새 안내를 띄우지 않는다. 코드: `BattleActionBlockReasons.cs`(이유 판정, 표시 전용), `BattleBootstrapper.InputFeedback.cs`(`DescribeBlockedInput`), `BattlePlayerInputController.BlockedFeedback.cs`(알림·반복 방지), 입력 컨트롤러의 누르기·끌기 경로. 새 문구 키 `battle.blocked_*`(한/영).
- **개발용 오류 문구(4번)**: 전투 접속 오류 문구에서 PowerShell·환경변수 이름·'전투 창'·'서버 저장 덱'·'드래프트'·'클라이언트' 표현을 없앴다. 이미 진행 중인 전투가 있을 때는 '덱 화면에서 재접속' 대신 `진행 중인 전투가 있어 그 전투로 돌아갑니다.`(자동 복귀 `CC-20261212-05`와 일치). 바꾼 키: `error.battle_{reconnect_required,already_pve,already_pvp,deck_required,deck_not_found,deck_size,version_mismatch,login_required,db_not_configured}`, `match.connection_failed_powershell`(코드에서 쓰지 않는 키지만 같이 정리). 전투 밖의 개발용 문구(`start.scene_missing_owned_cards`, `ad.err_db_unavailable`, `error.google_config`, `error.card_not_found`)는 범위 밖이라 그대로 둠.
- **검증**: 격리 Unity EditMode 관련 15개 클래스 272/277 → 새 `BattleActionBlockReasonTests` 2개 테스트 도우미 수정 뒤 6/6 PASS(`cc1804b.xml`). 남은 3개(`BattleMulliganDesignTests.FiveCardHand…`, `SpellCardUsePresentationTests.FailedCommand…`·`TrapShortDrag…`)는 이전 기록(`cc1103_baseline` 등)에서도 실패하던 기존 실패. 실제 Play·휴대폰 미확인. 씬·서버 변경 없음.

## 2026-12-18 — 덱 빌딩: 방금 고른 카드 강조 · 요일 던전 표시 (`CC-20261218-02`, 소스 완료·격리 검증, 미커밋)

- **사용자 결정**: 추가 개선 추천 10가지 중 3·5번만 진행. 저장 중 후보 카드 잠금, 오류 자동 복구, 리롤 실수 방지 등 나머지는 하지 않음.
- **방금 고른 카드**: 서버가 선택을 확정해 새 덱이 표시되면 그 줄이 1.2초 금색으로 강조된다. 줄이 목록 화면 밖이면 0.25초 동안 가운데로 스크롤하고, 이미 다 보이면 스크롤하지 않는다. 스크롤 중 플레이어가 목록을 움직이면 자동 스크롤을 멈춘다. 이어 하기·리롤·오류 복구·튜토리얼에서는 강조하지 않는다. 본 런·요일 던전 공통. 코드: `DraftOverlayPresenter.PickHighlight.cs`, `DeckListColumnsView.HighlightCard`.
- **요일 던전 표시**: 뒤로 버튼과 제목 사이에 `요일 던전` / `초기화까지 HH:MM:SS`(서버 시각 기준, 1초마다 갱신). 본 런 덱 빌딩에는 없음. 자정이 지나면 00:00:00에 멈추고, 다음 선택·리롤 때 기존 날짜 변경 처리로 새 덱을 불러온다. 코드: `DraftOverlayPresenter.ModeBadge.cs`(런타임 생성, 씬 무변경), `DraftSceneController.DailyDungeon.cs`. 문구 키 `daily.reset_in`(한/영).
- **검증**: 격리 Unity EditMode 관련 클래스 **186/186 PASS**(`cc1802.xml`, 새 `DeckBuildingPickFeedbackTests` 6개 + 임시 캡처 2개 포함, 캡처 테스트는 삭제). 1920×1080 정지 화면(한/영)에서 배치·잘림 확인. 전체 회귀·실제 Play·휴대폰은 미확인. 서버 변경 없음.

## 2026-12-18 — 게임 전체 UI 다국어화 3·4단계 완료, 튜토리얼 보류 (`CC-20261218-01`, 소스 완료·격리 검증, 미커밋·미배포)

- **사용자 결정**: 튜토리얼은 전면 개편할 계획이라 다국어화(원래 5단계)를 **나중으로 미룬다**. 작업 중 넣었던 튜토리얼 변경은 작업 전 내용으로 되돌렸고 `tutorial.*` 키는 카탈로그에 없다.
- **카탈로그**: `ui_ko.json`·`ui_en.json` 474 → **1,015키**(`draft.*`·`daily.*`·`reward.*`·`match.*`·`battle.*`·`error.*`·`ad.sdk_*` 추가). `.unity` 씬 무변경, 기존 한국어 문구·`public const string` 유지.
- **공용 도우미**([After333Localization.cs](Assets/Project333/Runtime/Presentation/Localization/After333Localization.cs)): `Relocalize`(이미 화면에 뜬 문구를 현재 언어로 다시 표시), `LocalizeKoreanMessage`(공유 전투 규칙·서버가 보낸 한국어 사유 번역, 한국어 모드에서는 원문 그대로), `LocalizeAuthored`·`ApplySceneLabel`(Inspector/씬에 저장된 기본 문구만 전환, 사용자가 바꾼 문구는 유지).
- **3단계**: 덱 빌딩 화면(제목·안내·덱 요약·리롤·오류), 덱 화면(씬에만 있던 '전투 준비'·'이번 런'·'다음 전투'·'현재 덱' 포함), 요일 던전, 매칭 창, 런 보상 상자·요약(언어를 바꿔도 연출이 다시 시작되지 않음), 마지막 전투 결과 문구.
- **4단계**: 전투 기록(본문·축약 행·미리보기·'최신으로' 버튼), 멀리건, 턴 타이머·토스트·매칭 문구, 액티브 버튼, 무승부/전투기록 보기, 덱 툴팁, 불굴·무적 팝업, 자동 복귀 안내, 서버 오류 코드 설명, `Application/Accounts` 클라이언트 오류, 광고 SDK 상태 문구. 서버와 공유하는 규칙 코드(`Application/Services`·`Domain`)와 서버 소스는 바꾸지 않았다.
- **테스트 추가**: [UiLocalizationPhase3Tests.cs](Assets/Project333/Tests/EditMode/UiLocalizationPhase3Tests.cs)·[UiLocalizationPhase4Tests.cs](Assets/Project333/Tests/EditMode/UiLocalizationPhase4Tests.cs)(+`.meta`). 실제 씬에서 한→영→한 전환, 영어 문구 칸 넘침(주요 라벨), 대상 소스의 한글 문자열 잔여, 전투 규칙 사유의 영어 번역 누락, 모든 전투 기록 종류의 영어 문장을 검사한다.
- **검증**(`C:\After333Validation`, Unity EditMode):
  - 작업 전 기준선 `cc1218_baseline.xml`: 4,939개 중 실패 35. `cc0213_phase2.xml`(실패 30)보다 많은 5건은 이번 작업 **전부터** 있던 것이다: `BattleMulliganReplacementTests.MainResponseStartsFinalThreeSecondsOnlyAfterReplacementArrives`, `CardPreviewDetailsTests.MeteorPreview_UpgradeAndHandSpellPowerRefreshTheEffectAndBadge`(2건, 비특수효과 마법 툴팁 제거 뒤 기대값 미갱신으로 보임), `CommonBackButtonTests.CommonBackButtonPresenter_MirrorsGearButtonAcrossDifferentCanvasScales`, `TrapPresentationTests.ReactiveArmourCanceledAttackRunsAttacksThenDiesWithoutHurt`.
  - 작업 후 전체 회귀 `cc1218_final.xml`: 4,958개 중 4,923 통과·실패 35. 기준선과 다른 실패는 `ReactiveArmourVfxTests.LocalCancellationRunsThenStartsAttackAndArmourTogetherBeforeDeathWithoutHurt` 1건인데, **작업 전 소스에서도 단독 실행하면 8/8 같은 문장으로 실패**하는 타이밍 테스트라(`cc1218_flaky_before_*.xml`) 이번 변경으로 생긴 실패는 **0건**이다. 기준선에서 실패하던 멀리건 타이밍 테스트 1건은 이번에 통과했다(역시 실행마다 달라짐). 이후 공백 1곳만 고친 최종 소스로 관련 402개를 다시 돌려 새 실패 0(`cc1218_final_check.xml`).
  - UI 카탈로그 검증 오류 0·경고 0. 서버(`Project333.PvpServer`)·`AiChecks` Release 빌드 오류 0. 변경한 `.cs`·`.json`·`.md` `git diff --check` 0건, `.meta` 누락 0, `AGENTS.md` 23,418 bytes.
- **미검증**: Unity Editor Play 모드 실화면, 실기기, 실제 온라인 전투 중 전환. 영어 문구의 칸 넘침은 테스트한 주요 라벨 외에는 눈으로 확인하지 않았다.
- **참고(변경하지 않음)**: 덱 화면의 `Wins/Losses`·`Last Battle`·`Ready.`·`Drafting` 등은 원래 한국어 모드에서도 영어로 나오던 문구라 그대로 뒀다.
- **추가(같은 날, 사용자 결정)**: 상태이상 '망각'의 영어 표기를 화면 전체에서 `Oblivion`으로 통일했다(전투 기록·축약 행·상태 툴팁·타일 요약·보유 카드 키워드 강조). 코드 내부 이름(`ErasureService`·`ErasureApplied` 등)은 호환성 때문에 그대로다. 관련 EditMode 재검증 356개 중 새 실패 0(`cc1218_oblivion2.xml`; 첫 실행 `cc1218_oblivion.xml`은 다른 세션의 임시 테스트 파일 컴파일 오류로 이전 빌드가 쓰여 무효).
- **다음 행동**: Play 모드에서 설정 창 언어를 바꿔 가며 덱 빌딩·덱 화면·요일 던전·전투·런 보상 화면 확인. 튜토리얼은 개편 뒤 새 문구로 다국어화.

## 2026-12-15 — 게임 전체 UI 다국어화 1·2단계 완료 및 3~5단계 인계 (`AG-20261215-07`, 소스 완료·격리 검증, 미커밋·미배포)

- **사용자 확정 방침**: 게임 전체 UI 1~5단계(튜토리얼 포함) 순차 다국어화, 추후 일본어·중국어 등 언어 확장을 위해 `Resources/Project333/Localization/ui_ko.json` · `ui_en.json` 분리 JSON 구조 채택, `.unity` 씬 YAML 무변경(컨트롤러 런타임 `LanguageChanged` 구독), 기존 한국어 문구 100% 보존. 1·2단계까지 Antigravity가 완료·검증하고 3~5단계는 Claude Code로 인계.
- **구현 내용**:
  - **공용 UI 다국어 인프라 (`ui_ko.json` · `ui_en.json`, 총 474키, KO↔EN 키·`{n}` 자리표시자 100% 일치)**:
    - [After333Localization.cs](Assets/Project333/Runtime/Presentation/Localization/After333Localization.cs): `T`, `Tf`, `TryGetUiString`, `GetRegisteredUiKeys`, `FormatSurplusConversionNote` 추가 및 `InvokeLanguageChanged` 내 파괴된 Unity 객체 구독자 자동 정리(EditMode 테스트 안전성 확보).
    - [Project333CardLocalizationValidatorMenu.cs](Assets/Project333/Editor/Project333CardLocalizationValidatorMenu.cs): `Tools > Project333 > Localization > Validate UI Localization` 및 `RunUiValidation` 추가.
  - **1단계(공용 크롬·설정·선물함·광고·시작 화면, 17개 파일)**:
    - [GlobalSettingsMenuController.cs](Assets/Project333/Runtime/Presentation/Settings/GlobalSettingsMenuController.cs), [AccountErrorMessages.cs](Assets/Project333/Runtime/Presentation/AccountErrorMessages.cs), [Project333ClientBuildInfo.cs](Assets/Project333/Runtime/Presentation/Project333ClientBuildInfo.cs), [StartNoticeBanner.cs](Assets/Project333/Runtime/Presentation/StartNoticeBanner.cs), [AccountLoginGateView.cs](Assets/Project333/Runtime/Presentation/AccountLoginGateView.cs), [AccountProfileView.cs](Assets/Project333/Runtime/Presentation/AccountProfileView.cs), [NicknameSetupView.cs](Assets/Project333/Runtime/Presentation/NicknameSetupView.cs), [GiftInboxController.cs](Assets/Project333/Runtime/Presentation/GiftInboxController.cs), [RewardedTicketController.cs](Assets/Project333/Runtime/Presentation/Ads/RewardedTicketController.cs), [GameStartSceneController.cs](Assets/Project333/Runtime/Presentation/GameStartSceneController.cs) 및 7개 partial(`.CardPacks`, `.Connection`, `.DailyDungeon`, `.Legal`, `.Nickname`, `.Tutorial`, `.TutorialPractice`).
  - **2단계(상점·카드팩 개봉·보유 카드, 15개 파일)**:
    - 상점: [ShopSceneController.cs](Assets/Project333/Runtime/Presentation/Shop/ShopSceneController.cs)(`.Stardust`, `.TutorialPractice`), [ShopCardPackRevealView.cs](Assets/Project333/Runtime/Presentation/Shop/ShopCardPackRevealView.cs) — 씬에 구워진 상품명/설명/가격 라벨까지 `LanguageChanged` 실시간 전환(에디터 커스텀 제목 보존 가드 유지).
    - 카드팩 개봉: [CardPackVisualCatalog.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackVisualCatalog.cs)(`CardPackVisualSpec` 다국어 getter + `RarityKorean`), [CardPackOpeningSceneController.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackOpeningSceneController.cs)(`.TutorialPractice`), [CardPackTearAltarView.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackTearAltarView.cs).
    - 보유 카드: [OwnedCardsSceneController.cs](Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardsSceneController.cs)(`.Collection`, `.CopyPurchase`, `.DetailWindow`, `.Layout`, `.TutorialPractice`), [OwnedCardsUpgradeTableData.cs](Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardsUpgradeTableData.cs)(`TryGetEffectValue` 내부 정본 키는 유지하면서 표시용 `Title`/`ColumnHeaders`/`EffectLabel`/`EmptyMessage` 다국어화, `ResolveDisplayName` 다국어 연동, 문명 탭·필터 팝업·런 덱 패널·직접 구매 팝업·상세창 닫기 버튼 실시간 전환).
  - **신규 EditMode 테스트**: [UiLocalizationPhase1Tests.cs](Assets/Project333/Tests/EditMode/UiLocalizationPhase1Tests.cs)(+`.meta`), [UiLocalizationPhase2Tests.cs](Assets/Project333/Tests/EditMode/UiLocalizationPhase2Tests.cs)(+`.meta`).
- **검증**:
  - 격리 검증 사본(`C:\After333Validation`) Unity EditMode:
    - 1단계 검증(`UiLocalizationPhase1Tests` + 기존 시작/설정/선물/광고/로그인 17개 스위트): **190 / 190 PASS (실패 0)**.
    - 2단계 최종 검증(`ui_phase2_final.xml`: `UiLocalizationPhase1Tests`·`UiLocalizationPhase2Tests`·`ShopEditableLayoutTests`·`CardPackOpeningSceneTests`·`OwnedCardsCollectionTests`·`OwnedCardsDetailWindowTests`·`OwnedCardsPresentationTests`): **97 / 97 PASS (실패 0, 스킵 0, exit code 0)**, UI 검증기 474키 오류 0·경고 0. (광범위 221건 스윕 `ui_phase2.xml`의 기존 실패 3건은 `cc0213_phase2.xml`부터 있던 `OwnedCardsUpgradeTableDataTests` 카드 수 단언과 동일.)
  - `git diff --check` 오류 0건, `.meta` 누락 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: Unity Editor Play 모드 실화면 전환 검수, Android 실기기 확인, 3~5단계 UI, 커밋·푸시·배포.
- **다음 행동 (Claude Code 인계)**: 3단계(드래프트/덱 빌딩·요일 던전·런 보상·매칭 오버레이) → 4단계(전투 HUD·멀리건·승패 배너·전투 기록/입력 안내·클라이언트 서버 에러 번역) → 5단계(튜토리얼 6챕터 `TutorialSession`·`TutorialSceneController*` + 최종 전 씬 회귀 확인).

## 2026-12-15 — 전체 카드 다국어화 5단계: 구 `CardArtwork` 외부 백업 · 단일 베이스 전환 · 문서 최종 정리 완료 (`AG-20261215-06`, 소스 완료·격리 검증, 미커밋·미배포)

- **구현 내용**:
  - **외부 백업 완료**: 기존 한글 문구가 인쇄된 `CardArtwork/*.png` 117종 + `.meta` 117개(**234파일, 174.60 MB**)를 저장소 밖 `C:\Project_333_Backup\CardArtwork_BakedKo_20261215`에 무손실 백업(비카드 앞면 특수 자산 3종 `OpponentCardBack.png`·`OpponentCardBack2.png`·`TrapHidden.png`는 `CardArtwork/`에 그대로 보존).
  - **단일 베이스(`CardArtwork/`) 통합 전환**: `CardArtworkBlank/`의 117종 `768×1024` 글자 없는 베이스 PNG를 `Assets/Project333/Resources/Project333/CardArtwork/`로 통합(기존 `.meta` GUID·`filterMode`·압축 설정 100% 보존, `Firebolt.png` → `firebolt.png` Android 소문자 정규화). 6종 인라인 아이콘 아틀라스(`CardResourceIconsAtlas.png`+`.meta`)는 `Assets/Project333/Resources/Project333/Localization/`으로 이동하고 중복 폴더 `CardArtworkBlank/`(+`.meta`)를 삭제해 **174.60 MB 절감**(기존 한글 전용 174.60 MB 대비로도 103.72 MB로 **70.88 MB 경량화**).
  - **런타임·에디터·도구·테스트 경로 단일화**: [After333Localization.cs](Assets/Project333/Runtime/Presentation/Localization/After333Localization.cs)(`Project333/CardArtwork/`), [CardFaceTmpResources.cs](Assets/Project333/Runtime/Presentation/Localization/CardFaceTmpResources.cs)(`Project333/Localization/CardResourceIconsAtlas`), [Project333CardArtworkImporter.cs](Assets/Project333/Editor/Project333CardArtworkImporter.cs), [Project333CardLocalizationValidatorMenu.cs](Assets/Project333/Editor/Project333CardLocalizationValidatorMenu.cs)(아틀라스 존재 검사 포함), [ImportBlankCards.py](Tools/Localization/ImportBlankCards.py) 갱신. 구 `1086×1448`/SHA-256/`Firebolt.png`를 고정하던 EditMode 테스트 5개(`CardArtworkAspectTests`, `CardLocalizedFacePilotTests`, `ExplosiveReactiveArmourRegistrationTests`, `FireSpearNativeAssetTests`, `IronDomeRegistrationTests`, `SummonTrapRegistrationTests`)를 단일 `768×1024` 베이스 기준으로 정합화.
  - **문서 최종 정리**: [docs/card_authoring_checklist.md](docs/card_authoring_checklist.md), [docs/card_localization_glossary.md](docs/card_localization_glossary.md), [docs/conversation_decisions.md](docs/conversation_decisions.md)에 단일 베이스 다국어 워크플로와 2026-12-15 확정 결정 기록.
- **검증**:
  - `py Tools/Localization/ImportBlankCards.py --status`: **116 / 116 완료 (잔여 0)**.
  - 격리 검증 사본(`C:\After333Validation`) Unity EditMode:
    - 18개 스위트 광범위 회귀(`ag_loc_phase5_single_base.xml`): 357/367 PASS(실패 10건 중 9건은 `cc0213_phase2.xml`부터 있던 기존 실패와 동일, 신규 실패 1건 `SummonTrapRegistrationTests` SHA-256 해시 수정).
    - 해시 수정 후 최종 재검증(`ag_loc_phase5_final.xml`: `CardArtworkAspectTests` 119종+`firebolt`, `CardLocalizedFacePilotTests` 13건[117종×한/영 234건 잘림 0 · 검증기 오류/경고 0], `CardAdjacentUiLocalizationTests` 6건, `HandCardOpaqueArtworkMemoryTests` 6건, `SummonTrapRegistrationTests` 아트워크 1건): **146 / 146 PASS (실패 0)**.
  - `git diff --check` 오류 0건, `.meta` 누락 0건, `CardArtwork/` 고아 `.meta` 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: Unity Editor Play 모드 재임포트 후 실화면 최종 확인, Android 실기기 APK 빌드·대소문자 확인, 커밋·푸시·배포.
- **다음 행동**: Unity 에디터에서 단일 베이스 전환 후 카드 화면이 정상 표시되는지 확인하고, 원하실 때 기능별 커밋·푸시 및 Android 빌드를 진행(추후 씬 버튼·상점 안내 등 일반 UI 다국어화는 별도 작업으로 진행 가능).

## 2026-12-15 — 전체 카드 다국어화 4단계: 카드 주변 UI 텍스트 5곳 한/영 연동 완료 (`AG-20261215-05`, 소스 완료·격리 검증, 미커밋·미배포)

- **구현 내용**:
  - **공용 다국어 헬퍼 확장 ([After333Localization.cs](Assets/Project333/Runtime/Presentation/Localization/After333Localization.cs))**: `IsEnglish`, `ResolveUiCardName`(한국어 모드에서는 기존 정본 표기 보존, 영어 모드에서는 `cards_en.json`·`Master` 조회), `TryGetLocalizedCardEffectPlainText`(117종 전체 리치 태그·6종 `{icon}` 토큰을 평문으로 변환), `GetLocalizedAffiliation`, `GetLocalizedRarity` 추가.
  - **1) 카드팩 개봉·보상 카드명**: [CardPackOpeningSceneController.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackOpeningSceneController.cs)(및 `TutorialPractice`), [CardPackTearAltarView.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackTearAltarView.cs)(단일 5장 슬롯·모두 열기 그리드 카드명·등급명 + `LanguageChanged` 실시간 갱신), [ShopSceneController.cs](Assets/Project333/Runtime/Presentation/Shop/ShopSceneController.cs), [ShopCardPackRevealView.cs](Assets/Project333/Runtime/Presentation/Shop/ShopCardPackRevealView.cs), [DraftSceneController.DailyDungeon.cs](Assets/Project333/Runtime/Presentation/Draft/DraftSceneController.DailyDungeon.cs), [DraftSceneController.cs](Assets/Project333/Runtime/Presentation/Draft/DraftSceneController.cs)(`ResolveRewardItemDisplayName`) 연동.
  - **2) 드래프트/덱 빌딩·보유 카드 런 덱 목록 카드명**: [DraftDeckListFormatter.cs](Assets/Project333/Runtime/Presentation/Draft/DraftDeckListFormatter.cs) 카드명 다국어화 + [DraftSceneController.BattleAutoReturn.cs](Assets/Project333/Runtime/Presentation/Draft/DraftSceneController.BattleAutoReturn.cs)/`DraftSceneController.cs`·[DraftOverlayPresenter.cs](Assets/Project333/Runtime/Presentation/Draft/DraftOverlayPresenter.cs) `LanguageChanged` 실시간 재렌더 연결.
  - **3) 길게 누르기 프리뷰 키워드·상태·영향 툴팁**: [OccupantSpecialEffectTooltipCatalog.cs](Assets/Project333/Runtime/Presentation/Battle/OccupantSpecialEffectTooltipCatalog.cs)(전체 특수효과 22+종 제목·설명; 비특수효과 마법 `Firewall` 툴팁 제거), [OccupantStatusTooltipCatalog.cs](Assets/Project333/Runtime/Presentation/Battle/OccupantStatusTooltipCatalog.cs)(부착 버프·디버프·버프 출처 카드명·발동 대기 트랩·영역/주문력 영향), [DeckCardPreviewOverlay.cs](Assets/Project333/Runtime/Presentation/Draft/DeckCardPreviewOverlay.cs)(임시 복제·주문력 + `LanguageChanged` 실시간 갱신; 비특수효과 마법 `Earthquake`·`Meteor` 툴팁 제거) 한/영 연동.
  - **4) 보유 카드 상세창·키워드 하이라이트**: [OwnedCardDetailModel.cs](Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardDetailModel.cs)(카드명·종류 칩·문명/종족·능력치 셀·효과/특수효과·강화 버튼·`HpStatLabel`), [OwnedCardEffectTextFormatter.cs](Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardEffectTextFormatter.cs)(영문 헤더 및 영문 전투 키워드·피해 수치 하이라이트로 영문에서도 길게 누르기 키워드 툴팁 동작), [OwnedCardsSceneController.cs](Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardsSceneController.cs)·`Collection.cs`·`TutorialPractice.cs`(`LanguageChanged` 실시간 갱신 및 튜토리얼 HP 셀 참조 연동).
  - **5) 전투 기록(Combat Log) 카드명·상태명**: [BattleBootstrapper.cs](Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs)(`ResolveCombatLogCardDisplayName`), [CombatLogCompactRowModel.cs](Assets/Project333/Runtime/Presentation/Battle/CombatLogCompactRowModel.cs)(카드명·`Master`·피해/회복 원인·상태 배지·트랩 결과), [CombatLogTextView.cs](Assets/Project333/Runtime/Presentation/Battle/CombatLogTextView.cs)(`LanguageChanged` 실시간 재렌더).
  - **신규 EditMode 테스트**: [CardAdjacentUiLocalizationTests.cs](Assets/Project333/Tests/EditMode/CardAdjacentUiLocalizationTests.cs)(+`.meta`) 6건 추가(117종 평문 효과, 팩 개봉 단일/일괄 실시간 전환, 덱 목록, 툴팁·부착 상태·트랩·영향, 보유 카드 상세창·영문 키워드 하이라이트, 전투 기록).
- **검증**:
  - 격리 검증 사본(`C:\After333Validation\TestResults\ag_loc_phase4_v3.xml`): 17개 스위트 **233 / 233 PASS (실패 0, 기존 한국어 회귀 0)**. 비특수효과 마법 3종(`Earthquake`·`Meteor`·`Firewall`) 툴팁 제거 후 재검증(`ag_remove_nonkeyword_spell_tooltips.xml`: `FirewallImmediateTests`·`EarthquakeTests`·`MeteorTests`·`OccupantSpecialEffectTooltipCatalogTests`·`CardAdjacentUiLocalizationTests`·`DeckCardPreview*`): **143 / 143 PASS (실패 0)**.
  - 변경 파일 `git diff --check` 오류 0건, `.meta` 누락 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: Unity Editor Play 모드 5개 화면 실화면 확인(한/영 실시간 전환), 실기기(Android) 확인, 커밋/푸시/배포.
- **다음 행동**: 사용자 에디터 Play 모드에서 영어 전환 후 5개 화면 확인 → 5단계(구 한글 박힌 `CardArtwork/*.png` 외부 백업·단일 베이스 전환 여부 결정 및 문서 최종 정리).

## 2026-12-15 — 전체 116종(+Master) 카드 다국어화 2·3단계 완료 (`AG-20261215-04`, 소스 완료·격리 검증, 미커밋·미배포)

- **구현 내용**:
  - **116종 + `Master` 베이스 카드 전량 변환 (`Assets/Project333/Resources/Project333/CardArtworkBlank/`)**: `Tools/Localization/Inbox/`의 117장(116종 실사용 카드 + `Master`)을 모두 Android 대소문자 안전 파일명(`firebolt.png` 포함)과 `768×1024` RGBA PNG + Sprite `.meta`로 변환·등록했다. 전 116종의 물리 코너 배지가 3종 효과 박스 자동 판정(`UnitOrBuilding` / `SpellWithStat` / `SpellWithoutStat`)과 100% 일치함을 전수 검증했다.
  - **6종 인라인 아이콘 아틀라스 확장 및 구 골드 아이콘 삭제 ([CardResourceIconsAtlas.png](Assets/Project333/Resources/Project333/CardArtworkBlank/CardResourceIconsAtlas.png), [CardFaceTmpResources.cs](Assets/Project333/Runtime/Presentation/Localization/CardFaceTmpResources.cs))**: 기존 4종(`gold`·`mana`·`qi`·`power`)에 원본 카드에서 확인된 물리/마법 방어력 방패 아이콘 2종(`{pdef}`, `{mdef}` — `BattleUI/StatIcons/{PhysicalDefense,MagicDefense}.png`)을 추가해 `768×128` 6아이콘 아틀라스로 확장했다. 이어 `gold` 셀과 잔여 런타임 골드 아이콘 로드 3곳([ResourceBarTextView.cs](Assets/Project333/Runtime/Presentation/HUD/ResourceBarTextView.cs), [OwnedCardsSceneController.DetailWindow.cs](Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardsSceneController.DetailWindow.cs), [TutorialSceneController.VisualAids.cs](Assets/Project333/Runtime/Presentation/Tutorial/TutorialSceneController.VisualAids.cs))을 현행 `BattleUI/ResourceIcons/ServerGoldIcon256.png`로 통일하고 구 `BattleUI/ResourceIcons/Gold.png`(및 `.meta`) 파일을 삭제했다.
  - **2단계 — 미연동 카드 이미지 표시 화면 6개 파일(7곳) 연동 완료**:
    - 전투 멀리건 5장([BattleMulliganOverlayPresenter.cs](Assets/Project333/Runtime/Presentation/Battle/BattleMulliganOverlayPresenter.cs))
    - 전투 중 상대 카드 사용 공개 팝업([BattleBootstrapper.cs](Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs), 숨김 트랩은 자동 제외)
    - 전투 기록 공격 미리보기([CombatLogAttackPreview.cs](Assets/Project333/Runtime/Presentation/Battle/CombatLogAttackPreview.cs))
    - 상점·요일 던전 카드팩 공개([ShopCardPackRevealView.cs](Assets/Project333/Runtime/Presentation/Shop/ShopCardPackRevealView.cs))
    - 튜토리얼 1장 예시 카드 3종([TutorialSceneController.VisualAids.cs](Assets/Project333/Runtime/Presentation/Tutorial/TutorialSceneController.VisualAids.cs))
    - 전투 보드 소환물 길게 누르기 확대 프리뷰([TileTextView.cs](Assets/Project333/Runtime/Presentation/Battle/TileTextView.cs))
  - **3단계 — 전체 117종(116종 + `Master`) 한/영 카드 데이터 구축 ([cards_ko.json](Assets/Project333/Resources/Project333/Localization/cards_ko.json), [cards_en.json](Assets/Project333/Resources/Project333/Localization/cards_en.json))**: 기존 `CardArtwork/*.png` 107장의 접촉 시트를 전수 육안 검수해 한국어 문구·`<b>` 강조·6종 인라인 아이콘·색상 숫자를 충실히 이관하고, 공식 용어집 및 무림 `CardId` 기준 영문 번역을 전량 작성했다(`Vampire` 종족은 구 이미지 `언데드` 대신 `cards.json`·`docs/unit_races.md` 정본인 `뱀파이어`/`Vampire`로 통일).
  - **후속 폴리싱 ([CardLocalizedFaceOverlay.cs](Assets/Project333/Runtime/Presentation/Localization/CardLocalizedFaceOverlay.cs))**: 기존 18자 이하 자동 Bold 휴리스틱(`_lastVisibleEffectLength <= 18`)을 제거해 `FontStyles.Normal` + JSON 명시 `<b>` 단일 기준으로 통일(미믹·체력 포션·마정석·마정석 꾸러미·벽곡단·보조 배터리·대환단·욕망의 단지·무림맹 총군사 9종의 오굵기 제거 + 순수 키워드 22종의 한/영 `<b>` 명시), 효과 글씨 상한 비율을 `≤8자 6.6%` / `9~22자 5.4%` / `≥23자 5.4%`로 조정했다.
- **검증**:
  - Unity EditMode(`C:\After333Validation\TestResults\ag_loc_phase23_all117.xml`): **268/269 PASS** (신규 `CardLocalizedFacePilotTests` **13/13 PASS** — **117종 × 한/영 = 234건 실제 TMP 메시 잘림(`isTextTruncated`) 0건**, Editor 검증기 **오류 0 · 경고 0**; 유일한 실패 1건 `BattleMulliganDesignTests.FiveCardHandExpandsAuthoredCapacityAndBindsFifthRealButtonOnlyOnce`는 `cc0213_phase2.xml`부터 있던 기존 실패와 동일). 구 골드 아이콘 삭제·`ServerGoldIcon256` 통일 후 재검증(`ag_gold_icon_unify.xml`): **106/106 PASS**, 굵기 규칙 제거·글씨 비율(`6.6% / 5.4% / 5.4%`) 재검증(`ag_bold_and_font_ratio_fix.xml`): **13/13 PASS (실패 0)**.
  - `py Tools/Localization/ImportBlankCards.py --status`: **116 / 116 완료 (잔여 0)**.
  - `git diff --check` 오류 0, `.meta` 누락 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: Unity Play 모드 실화면 검수, 실기기(Android) 대소문자/해상도 확인, 커밋/푸시/배포.
- **다음 행동**: 4단계(카드 주변 UI 텍스트 — 보유 카드 상세창·길게 누르기 키워드 툴팁·덱 목록·카드팩 개봉 하단 카드명·전투 기록 카드명 다국어 연동) → 5단계(전수 실화면 확인 후 구 `CardArtwork/*.png` 외부 백업·정리).

## 2026-12-15 — 전체 116종 카드 다국어화 1단계: 정식 언어별 데이터 구조·Inbox 일괄 도구·검증 메뉴·용어집 (`AG-20261215-03`, 소스 완료·격리 검증, 미커밋·미배포)

- **사용자 확정 방침**: A안(1~3단계 전 116종 카드 앞면 + 12개 화면 연동 후 4단계 카드 주변 텍스트 연동), 무림 카드 영문 이름은 `CardId` 기준(`FormlessPoision` 오타만 `Formless Poison` 교정), 116종 전부 검증 완료 전까지 기존 `CardArtwork/*.png` 100% 보존 후 외부 백업·정리.
- **구현 내용**:
  - **언어별 분리 JSON 승격 (`Assets/Project333/Resources/Project333/Localization/`)**: 단일 파일럿 JSON(`card_localization_pilot.json`)을 제거하고 `cards_ko.json`·`cards_en.json`(기존 완료 9종 무손실 이관, 향후 `cards_ja.json` 등 파일 추가만으로 언어 확장 가능)으로 분리했다.
  - **정식 API 확장 ([After333Localization.cs](Assets/Project333/Runtime/Presentation/Localization/After333Localization.cs))**: `HasLocalizedCardFace`, `GetRegisteredCardIds`, `GetCanonicalCardId`(Android `Resources.Load` 대소문자 안전 매핑, 예: `Firebolt` → `firebolt`), `TryGetLocalizedCardName`/`GetLocalizedCardName`, 10종 `UnitRace` 한/영 매핑(`GetLocalizedRace`)을 추가했다.
  - **일괄 베이스 이미지 등록 도구 ([ImportBlankCards.py](Tools/Localization/ImportBlankCards.py), `.gitignore`)**: git 제외 폴더 `Tools/Localization/Inbox/`에 글자 없는 원본 이미지(`.png`/`.jpg`)를 넣으면 `CardId`·한글명 자동 매칭 → `768×1024` RGBA PNG 변환 → `.meta` 생성(기존 GUID 보존) → 문명별 잔여 현황 리포트를 한 번에 처리한다. [Project333CardArtworkImporter.cs](Assets/Project333/Editor/Project333CardArtworkImporter.cs)도 `CardArtworkBlank/*.png` 자동 `FullRect` Sprite 정규화를 지원하도록 확장했다.
  - **Unity Editor 검증 메뉴 ([Project333CardLocalizationValidatorMenu.cs](Assets/Project333/Editor/Project333CardLocalizationValidatorMenu.cs))**: `Tools > Project333 > Localization > Validate Card Localization`에서 `cards.json` 대조·KO/EN 누락·Android 대소문자 일치·`{icon}` 토큰·`<b>`/`<color>` 태그 짝 검사를 수행한다.
  - **공식 용어집 ([docs/card_localization_glossary.md](docs/card_localization_glossary.md))**: 10종 종족·4종 인라인 자원·핵심 전투 키워드·`Trap-` 표기 규약·무림 31종 영문 이름 기준표를 문서화했다.
- **검증**:
  - Unity EditMode(`C:\After333Validation\TestResults\ag_loc_phase1_v3.xml` — `CardLocalizedFacePilotTests` 12건[Editor 검증기 0에러/0경고·10종 종족·`firebolt` 대소문자 정규화 포함] + `CardPackOpeningSceneTests` + `OwnedCards*` + `HandCard*` + `DeckCardPreview*` + `ClientBuildSettingsLabelTests`): **92/92 PASS (실패 0)**.
  - `py Tools/Localization/ImportBlankCards.py --status` 정상 동작 확인(현재 9/116종 완료, 잔여 107종 문명별 집계).
  - `git diff --check` 오류 0, `.meta` 누락 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **다음 행동**: 2단계(나머지 카드 표시 화면 7곳: 멀리건·전투 발동 팝업·전투 기록 미리보기·요일 던전 보상·상점·튜토리얼·전장 프리뷰 연동) → 3단계(중립→무림→과학→판타지 4배치 107종 베이스 PNG·한/영 텍스트 구축).

## 2026-12-15 — 다국어 카드 파일럿 9종 확장 및 TMP SDF·인라인 아이콘·3종 효과 박스 업그레이드 (`AG-20261215-02`, 소스 완료·격리 검증, 미커밋·미배포)

- **목표 및 범위**: 앞선 3종 파일럿(`AG-20261215-01`)에 **`Hero`(용사)**·**`RandomMachine`(랜덤 머신)**·**`BiochemicalBomb`(생화학폭탄)**·**`KillingStar`(천살성)**·**`ExplosiveReactiveArmour`(트랩-반응 장갑)**·**`IllusionArray`(트랩-진법)** 6종을 추가해 총 9종으로 확장하고, 오버레이 엔진을 TextMeshPro SDF + 인라인 자원 아이콘 + 3종 효과 박스 자동 분류 구조로 업그레이드했다.
- **구현 내용**:
  - **베이스 카드 & 자원 아이콘 아틀라스 추가 (`Assets/Project333/Resources/Project333/CardArtworkBlank/`)**: `Hero.png`, `RandomMachine.png`, `BiochemicalBomb.png`, `KillingStar.png`, `ExplosiveReactiveArmour.png`, `IllusionArray.png`(`768×1024`, 3:4 Sprite `.meta`) 및 기존 `BattleUI/ResourceIcons/{Gold,Mana,Qi,Power}.png` 4종을 균일 패딩으로 패킹한 `CardResourceIconsAtlas.png`(`512×128` Texture2D `.meta`) 추가.
  - **런타임 TMP 리소스 로더 ([CardFaceTmpResources.cs](Assets/Project333/Runtime/Presentation/Localization/CardFaceTmpResources.cs))**:
    - `NeoDunggeunmoPro-Regular` 기반 동적 SDF `TMP_FontAsset`(`48pt`, `SDFAA`, `1024×1024`, `boldStyle=1.25f`, `HideFlags.HideAndDontSave`로 디스크 `.asset` 오염 없음) 생성·캐시.
    - `CardResourceIconsAtlas`로 런타임 `TMP_SpriteAsset`(`gold`, `mana`, `qi`, `power`, `m_Version="1.1.0"` 선적용으로 에디터 `AssetDatabase.SaveAssets` 부작용 차단) 생성·캐시.
    - JSON의 `{gold}`/`{mana}`/`{qi}`/`{power}` 토큰을 `<sprite name="...">`로 치환(`FormatRichText`)하고 태그를 제외한 가시 글자 수(`MeasureVisibleLength`)로 폰트 상한 비율을 계산.
  - **TMP 기반 오버레이 업그레이드 ([CardLocalizedFaceOverlay.cs](Assets/Project333/Runtime/Presentation/Localization/CardLocalizedFaceOverlay.cs), [card_localization_pilot.json](Assets/Project333/Resources/Project333/Data/card_localization_pilot.json))**: Legacy `Text`를 `TextMeshProUGUI` + `enableAutoSizing` + `richText = true` + `spriteAsset`으로 전환하고 `Hero`(한/영 `<b>속공</b>`/`<b>Rush</b>` + 3줄 본문)와 `RandomMachine`(한/영 `<b>생산:</b>`/`<b>Produce:</b>` + 인라인 마나/기/전력 아이콘 & 색상 숫자 `3`, 종족 배지 숨김)을 등록했다.
  - **정중앙 정렬 및 사용자 지정 종족·계단형 효과 박스 반영**:
    - 1줄 제목(`NameText`)·종족(`RaceText`)은 `TextAlignmentOptions.Capline` + `NoWrap`(`faceInfo.capLine = 62%` 고정)으로 전환해 `Earthquake`의 `q` 같은 하단 꼬리 글자(descender: `g, j, p, q, y`)가 있어도 다른 카드 이름과 동일한 수직 중앙선을 유지하게 했고, 다중 줄 `EffectText`는 `Midline`(Geometry) 정렬 + 효과 폰트 상한(`≤8자 8.0%`, `9~22자 7.2%`, `≥23자 5.4%`, 줄간격 `6f`)을 적용했다.
    - `RaceText`를 사용자 지정 하늘색 범위(`x: 0.415~0.585`, `y: 0.373~0.408`)로 축소해 육각 배지 경사면 삐져나옴을 제거했다.
    - `EffectText`를 카드 물리 프레임 형태에 따라 3종(`CardEffectBoxKind`)으로 분리하고 `cards.json` + `CardStatDisplay.TryCreate`로 자동 판정(JSON `effectBox` 수동 지정도 지원)하게 구현했다:
      1. `UnitOrBuilding`(유닛·건물: `Hero`, `RandomMachine`, `A-111`, `Cerberus` 등): `y: 0.068~0.348`, `y < 0.143`에서 좌·우 코너 모두 제외(`<margin-left=12.5%><margin-right=13.5%>`).
      2. `SpellWithStat`(효과 수치 마법: `Earthquake`, `firebolt`, `FireSpear` 등): `y: 0.068~0.354`, `y < 0.143`에서 좌하단 지팡이 코너만 제외(`<margin-left=12.5%>`, 우하단 전체 사용).
      3. `SpellWithoutStat`(효과 수치 없는 마법: `JarOfGreed`, `PowerBank` 등): `y: 0.068~0.354`, 코너 제외 없이 전체 직사각형 사용.
- **검증**:
  - Unity EditMode(`C:\After333Validation\TestResults\ag_loc_pilot_9cards.xml` 90/90 PASS 후 영문 트랩명·5.4% 반영 재검증 `ag_loc_pilot_9cards_v2.xml` — `CardLocalizedFacePilotTests` 10/10 PASS, 실패 0).
  - `Hero`·`RandomMachine` 한/영 배치 시각 검수, `git diff --check` 오류 0, `.meta` 누락 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: Unity Play 모드 실화면에서 인라인 아이콘 정렬·`<b>` 굵기·작은 손패/그리드 선명도 확인, 실기기 확인, 커밋/푸시/운영 배포.

## 2026-12-15 — 다국어 카드 런타임 텍스트 오버레이 파일럿 (`AG-20261215-01`, 소스 완료·격리 검증, 미커밋·미배포)

- **목표 및 범위**: 추후 글로벌(영문 등) 출시 대비, 기존 `CardArtwork/*.png` 120종을 전혀 건드리지 않고 사용자가 제공한 글자 없는 베이스 카드 3종(`A-111`, `Cerberus`, `Earthquake`)에만 런타임 다국어 텍스트 오버레이를 시범 적용해 실게임 가독성·배치·한/영 실시간 전환을 검증할 수 있게 구현했다(기본 언어 `한국어` 유지, 나머지 117종은 기존 아트워크 자동 폴백).
- **구현 내용**:
  - **글자 없는 베이스 카드 자산 (`Assets/Project333/Resources/Project333/CardArtworkBlank/`)**: `A-111.png`, `Cerberus.png`, `Earthquake.png`(`768×1024`, 3:4, Sprite `.meta` 포함) 추가.
  - **다국어 파일럿 데이터 & 로더 ([card_localization_pilot.json](Assets/Project333/Resources/Project333/Data/card_localization_pilot.json), [After333Localization.cs](Assets/Project333/Runtime/Presentation/Localization/After333Localization.cs))**: `GameLanguage`(Korean/English), `PlayerPrefs("After333.Language")` 저장(튜토리얼/테스트 격리), `LanguageChanged` 실시간 이벤트, 3종 카드 한/영 이름·종족·효과 및 베이스 스프라이트 캐시 로더 구현.
  - **런타임 카드 텍스트 오버레이 ([CardLocalizedFaceOverlay.cs](Assets/Project333/Runtime/Presentation/Localization/CardLocalizedFaceOverlay.cs))**: `HandCardStatOverlayLayout.CalculateRenderedSpriteRect`로 `preserveAspect` 렌더링 영역(`3:4`)에 1:1 정렬되는 `CardFaceTextLayer`를 생성(기존 공격력/체력/모래시계 자식보다 뒤인 sibling `0` 배치)해 이름(`0.342..0.940 × 0.862..0.956`)·종족(`0.402..0.598 × 0.373..0.409`, 마법 카드 `Earthquake`는 자동 숨김)·효과(`0.088..0.912 × 0.105..0.348`)를 `NeoDunggeunmoPro-Regular`(`NoticeTheme.Font`) + 비례 `BestFit` + 부모 색상/알파 동기화로 렌더링. 풀링 슬롯이 비파일럿 카드로 재사용되면 오버레이를 숨기고 원본 스프라이트로 즉시 복원하며, 언어 전환 시 화면의 모든 파일럿 카드가 실시간 갱신된다.
  - **주요 카드 뷰 5곳 연동**: 보유 카드 그리드([OwnedCardsSceneController.cs](Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardsSceneController.cs)), 길게 누르기 카드 확대 프리뷰([DeckCardPreviewOverlay.cs](Assets/Project333/Runtime/Presentation/Draft/DeckCardPreviewOverlay.cs)), 드래프트/덱 빌딩 3장 후보([DraftOverlayPresenter.cs](Assets/Project333/Runtime/Presentation/Draft/DraftOverlayPresenter.cs)), 카드팩 개봉 5장 슬롯 & 일괄 개봉 그리드([CardPackTearAltarView.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackTearAltarView.cs)), 전투 손패 카드([HandCardTextView.cs](Assets/Project333/Runtime/Presentation/Hand/HandCardTextView.cs)).
  - **설정 창 언어 전환 UI ([GlobalSettingsMenuController.cs](Assets/Project333/Runtime/Presentation/Settings/GlobalSettingsMenuController.cs))**: 톱니바퀴 → `설정` 창(`AudioPanel`) 하단에 `카드 언어` 행(`한국어` / `English`)을 추가해 어느 씬에서나 즉시 전환·저장할 수 있게 했다.
- **검증**:
  - Unity EditMode(`C:\After333Validation\TestResults\ag_loc_pilot_v2.xml` — 신규 `CardLocalizedFacePilotTests` 5건 + `CardPackOpeningSceneTests` + `OwnedCardsCollectionTests` + `OwnedCardsDetailWindowTests` + `HandCard*` + `DeckCardPreview*` + `ClientBuildSettingsLabelTests`): **85/85 PASS (실패 0)**.
  - 서버 Release 컴파일(`dotnet build .\Server\Project333.PvpServer\Project333.PvpServer.csproj -c Release --artifacts-path .\TempBuild\AgentCheck`): **오류 0개**.
  - 3종 카드 한/영 6장 배치 시각 검수, `git diff --check` 오류 0, `.meta` 누락 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: Unity Play 모드 실화면 가독성·배치 확인(보유 카드·프리뷰·드래프트·팩 개봉·전투 손패), 실기기 해상도 확인, 커밋/푸시/운영 배포.

## 2026-12-14 — 공용 뒤로 가기 버튼(3-D) 제작 및 5개 씬 좌상단 통일 배치 (`AG-20261214-04`, 소스 완료·격리 검증, 미커밋·미배포)

- **내용**:
  - **공용 뒤로 가기 버튼 이미지(3-D 다크 차콜 슬레이트)**: 2번 금빛 8각 프레임 + 곡선 화살표(`↩`) 기반에서 어두운 얼룩을 제거한 3-D 확정본으로 `CommonBackButton_Normal.png` / `CommonBackButton_Pressed.png`(`256×256` 투명 PNG + `.meta`, `Assets/Project333/Resources/Project333/UI/`)를 제작했다.
  - **공용 프레젠터 ([CommonBackButtonPresenter.cs](Assets/Project333/Runtime/Presentation/CommonBackButtonPresenter.cs))**:
    - 우상단 설정 톱니 버튼(`GearButton`, `-24, -24`, `86×86`)의 정확한 좌측 대칭 위치인 **좌상단 `(24, -24)`, 크기 `86×86`**으로 5개 씬 모두 동일 좌표에 통일 배치하고, 기존 텍스트 라벨(`시작 화면으로`·`시작 화면`·`뒤로` 등)을 숨기며 포인터 다운/업 시 Normal↔Pressed 전환 + 스케일 반동 + 비활성 톤다운을 적용한다.
    - 좌측 타이틀 겹침 방지 도우미 `ShiftHeaderTitleRightOfBackButton`(고정 좌측 여백 `132px`)를 제공한다.
  - **5개 씬 통합 적용 및 헤더 정렬**:
    - **드래프트 & 요일 던전 (`DraftSceneController.cs`, `DraftSceneController.DailyDungeon.cs`)**: `ReturnToStartButton`을 `HeaderPanel` 좌상단 `(24, -24, 86×86)`으로 이동하고 `SceneTitle`을 우측으로 배치; 요일 던전 `DailyOpenPacksButton`은 비워진 우상단(`-130, 0`)에 독립 생성.
    - **덱 빌딩 & 요일 던전 덱 구성 (`DraftOverlayPresenter.cs`)**: `BackToStartButton`에 공용 프레젠터 적용 및 레거시 반응형 리사이즈 가드 추가.
    - **상점 (`ShopSceneController.cs`, `AccountWalletHeaderLayout.cs`)**: `BackButton`을 좌상단으로 이동하고 `TitleText`를 우측 정렬; `OpenCardPacksButton`은 우상단(`-130, 0`)으로 이동하며 `AccountWalletHeaderLayout`이 좌측 배치된 `BackButton`을 감지해 우측(카드팩 개봉 버튼 왼쪽 24px, 숨김 시 설정 버튼 왼쪽 `-130`)에 재화를 안정 정렬.
    - **보유 카드 (`OwnedCardsSceneController.Layout.cs`, `.Collection.cs`)**: `BackButton` 좌상단 이동, `TitleText` 우측 이동, `CivilizationTabs`(`0.185..0.555`)·`FilterButton`(`0.565..0.645`) 재배치, 재화 표시 우상단(`-130`) 자동 정렬.
    - **카드팩 개봉 (`CardPackOpeningSceneController.cs`)**: 기존 `"뒤로"` 버튼을 제거하고 `_safeRoot` 좌상단 `(24, -24, 86×86)`에 공용 버튼 배치, `TopBar` 좌우 폭(`0.008..0.992`) 및 타이틀 위치(`0.072`) 정렬.
  - **후속 보정 (드래프트 어두워짐 원인 수정 & `GearButton` 물리 픽셀 완전 대칭)**:
    - `DraftOverlayPresenter.Awake()`가 `SetVisible(false)`를 호출할 때 기존 `Button(ColorTint)`가 `CanvasRenderer`에 남기던 `disabledColor(0.78, 0.78, 0.78, 0.50)`를 `CommonBackButtonPresenter.Apply()`·`ApplyVisualStateImmediate()`에서 `CrossFadeColor(Color.white, 0)` + `canvasRenderer.SetColor(Color.white)`로 초기화하고 `DraftOverlayPresenter.SetVisible()`에서도 즉시 상태를 갱신하도록 수정했다.
    - `CommonBackButton_Normal.png`를 `Settings.png`와 동일한 풀블리드(`1.000`)로 재추출하고, `CommonBackButtonPresenter.SyncMirrorWithGearButton()`이 `GlobalSettingsMenuCanvas`(`match=1.0`)와 씬 캔버스(`Shop`/`CardPackOpening`의 `match=0.5` 등)의 `scaleFactor` 비율을 실시간 보정해 모든 해상도에서 우상단 `GearButton`과 물리 픽셀 기준 완전 좌우 대칭을 이루게 했다(회귀 테스트 2건 추가, `42/42 PASS`).
  - **보유 카드 상세 창 계정 재화 밝게 표시 ([OwnedCardsSceneController.Layout.cs](Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardsSceneController.Layout.cs))**: 카드 상세 창(`CardDetailModal`)이 열릴 때 `_accountText`의 `Canvas.overrideSorting = true, sortingOrder = 50`(어두운 `Backdrop` 위, 설정 `30000`·튜토리얼 `32000` 아래)으로 올려 티켓·골드·별의 조각이 밝게 유지되게 하고, 닫을 때 원복하며 상세 창 높이를 `Min(856, 79%)`로 조정해 재화 영역과 겹치지 않게 했다(`OwnedCards*`·`AccountWalletViewTests`·`TutorialPracticeFlowTests`·`CommonBackButtonTests` **95/95 PASS**).
  - **카드팩 개봉 제단 2중 회전 문양 & 중앙 후광 페이드 아웃/인 ([CardPackTearAltarView.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackTearAltarView.cs))**: 개봉(`Bursting`·`Revealing`·`BatchSummary`) 시 `_altarRingOuter`·`_altarRingInner`와 중앙 스포트라이트 `_stageBackdropGlow`(폭발 1박자 직후부터)가 투명도 `0`으로 서서히 사라져 5장 카드의 등급 오러가 선명하게 돋보이게 하고, `확인` 버튼으로 `Staged`/`Empty`로 돌아오면 튀지 않고 부드럽게 다시 등장하도록 수정했다(`CardPackOpeningSceneTests`·`TutorialPracticeFlowTests` **11/11 PASS**).
- **검증**:
  - Unity EditMode(`C:\After333Validation\TestResults\ag0214_common_back_btn.xml` — 신규 `CommonBackButtonTests` + `AccountWalletViewTests` + `CardPackOpeningSceneTests` + `Shop*` + `OwnedCardsCollectionTests` + `DraftSceneVisualStyleTests` + `DailyDungeonClientTests` + `EditableSceneLayoutTests` + `Tutorial*`): **113/113 PASS (실패 0)** — 5개 실제 씬 모두 `(24, -24, 86×86)` 일치 및 타이틀/재화 비겹침 확인.
  - `git diff --check` 오류 0, `.meta` 누락 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: Unity Play 모드 5개 씬 실화면 확인, 실기기 해상도/터치 확인, 커밋/푸시/운영 배포.

## 2026-12-14 — 게임 시작 씬 메인 5버튼 2행 아이콘화 & 눌림 인터랙션 (`AG-20261214-03`, 소스 완료·격리 검증, 미커밋·미배포)

- **내용**:
  - **16종 픽셀아트 UI 아이콘 교체 (`Assets/Project333/Resources/Project333/StartScene/Icons/` + `Tools/Art/ExtractStartMenuIcons.py`)**: 사용자 제공 7종 픽셀아트 좌/우(기본/눌림) 이미지(카드팩 이미지는 `카드팩 개봉`과 `요일 던전: 카드` 공용)에서 흰 배경을 제거하고 외곽 발광 알파 복원·좌/우 본체 중심 1:1 정렬로 `256×256` 투명 PNG 16장을 교체했다(기존 `.meta` GUID 보존, `StartIconMenuTests` 11/11 PASS).
  - **2행 아이콘 레이아웃 & 눌림 인터랙션 ([GameStartSceneController.IconMenu.cs](Assets/Project333/Runtime/Presentation/GameStartSceneController.IconMenu.cs), [StartIconButtonAnimator.cs](Assets/Project333/Runtime/Presentation/StartIconButtonAnimator.cs))**:
    - 기존 `CenterPanel / MainButtonStack` 위치(`648×412`)를 유지하며 5개 버튼을 직접 자식으로 둔 채 2행으로 배치(윗줄 2개: `게임 시작`·`요일 던전` `220×188`, 아랫줄 3개: `상점`·`카드팩`·`보유 카드` `192×174`, 모두 9-Slice 둥근 메달 플레이트 + 금빛 테두리 + 방사형 백라이트 글로우).
    - 요일 던전 아이콘은 `DailyDungeonSessionState.LastStatus.RewardKind`에 따라 실시간 전환되며, 서버 응답 전에는 KST(UTC+9) 요일표(월·목 골드 / 화·금 카드 / 수·토 별의 조각 / 일 티켓)로 자동 폴백한다.
    - `StartIconButtonAnimator`: 포인터 다운 즉시 Pressed 스프라이트 전환 + 스케일 반동 + 후광 발광, 짧은 탭에서도 전환이 보이도록 릴리스 후 `0.14s` 홀드, 비활성 상태에서는 전환 차단·톤다운 처리. 카드팩 버튼 우상단에는 미개봉 수량(`XN`) 둥근 빨강 배지를 함께 표시한다.
    - 튜토리얼 1단계(`GameStartSceneController.TutorialPractice.cs`) 및 `RefreshStartButtonLabelPresentation`(티켓 아이콘 `-3` 하단 라벨 밴드 정렬)까지 연동했다.
  - **상점 씬 재화 겹침 근본 수정 ([AccountWalletHeaderLayout.cs](Assets/Project333/Runtime/Presentation/AccountWalletHeaderLayout.cs), [ShopSceneController.cs](Assets/Project333/Runtime/Presentation/Shop/ShopSceneController.cs))**: `Shop_VSlice`의 `AccountText`에 붙은 `AccountWalletHeaderLayout`이 매 프레임(`Update`) 재화 영역을 `BackButton` 바로 왼쪽으로 강제 배치하던 원인을 수정해, `SetExtraRightButton(OpenCardPacksButton, 420f)`로 카드팩 개봉 버튼이 활성화된 동안 그 왼쪽 24px 밖으로 안정 배치(튜토리얼 등으로 버튼이 숨겨지면 다시 `BackButton` 옆으로 복귀)하고 `ShopScene_WalletStaysLeftOfOpenCardPacksButton_EvenAfterHeaderLayoutUpdate` 테스트를 추가했다(`AccountWalletViewTests`·`CardPackOpeningSceneTests`·`Shop*`·`TutorialPracticeFlowTests` 51/51 PASS).
- **검증**:
  - Unity EditMode(`C:\After333Validation\TestResults\ag0214_start_icons.xml` — 신규 `StartIconMenuTests` + `GameStart*` + `DailyDungeonClientTests` + `CardPackOpeningSceneTests` + `Tutorial*` + `BattleAutoReturnTests`): **138/138 PASS (실패 0)**.
  - 16종 아이콘 어두운 배경 투명도·정렬 시각 검수, `git diff --check` 오류 0, `.meta` 누락 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: Unity Play 모드 실화면·터치/클릭 손맛 확인, 실기기 해상도 확인, 커밋/푸시/운영 배포.

## 2026-12-14 — 카드팩 개봉 연출 리뉴얼 2·3단계: `OpponentCardBack2.png` 폭발·카드 방출·2.5D 뒤집기·희귀도 연출 (`AG-20261214-02`, 소스 완료·격리 검증, 미커밋·미배포)

- **내용 ([CardPackTearAltarView.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackTearAltarView.cs))**:
  - **2단계 — 3박자 개봉 폭발 & `OpponentCardBack2.png` 5장 방출 (`0.94s`)**:
    - 1박자(`0~0.16s`): 열린 팩 입구에서 빛 압력이 차오르며 팩이 살짝 부풀어 오름.
    - 2박자(`0.16s`): 최고 등급 색상의 **2중 충격파 링(`BurstRingInner`/`BurstRingOuter`) + 날카로운 방사형 광선 12줄(`SharpRay`) + 4각 별빛 스파크 32개(`DiamondSpark`) + 밝은 플래시·셰이크**가 터지며 하단 팩 본체는 아래로 경쾌하게 반동 퇴장.
    - 3박자(`0.16~0.94s`): 기존 하얀 단색 네모를 완전히 제거하고, 공식 픽셀아트 카드 뒷면 **`OpponentCardBack2.png`** + 라운드 발광 궤적 + 2겹 잔상 고스트를 단 5장의 카드가 `_revealStage` 좌표계 안에서 호선을 그리며 각 `CardPivot` 정중앙으로 **0px 오차 착지** → 착지 바운스 + 코너 스파크와 함께 즉시 뒷면 슬롯으로 자연 인계.
  - **3단계 — `OpponentCardBack2.png` 뒷면 · 9-Slice 라운드 글로우 · 2.5D 뒤집기 · 희귀도 차별화**:
    - 카드 뒷면(`BackFace`): 단색 네이비 사각형 대신 `OpponentCardBack2.png` 적용 + 호버 시 부양·기울기·미세 광택(`BackSheen`) 및 희귀도 예감 오러. 카드 비율(`1.37`)을 뒷면(`1.393`)과 앞면 일러스트(`1.333`) 중간에 맞춰 카드가 빈틈없이 채워지게 조정.
    - 외곽 오라: 각진 4개 막대(`BuildBorderEdges`)를 제거하고 프로시저럴 **9-Slice 소프트 라운드 글로우 프레임(`_roundedGlowFrameSprite`)**으로 교체해 모서리까지 매끄럽게 발광(유니크·전설은 2중 내부 코어 림).
    - 입체 2.5D 뒤집기: 수직 부상 + 원근 세로 신축 + **90° 순간 수직 스파인 플래시(`EdgeFlash`)** + 앞면 탄성 오버슈트 착지.
    - 희귀도별 차별화: 커먼·언커먼(경쾌한 뒤집기+섬세 별빛) → 레어(상하 날카로운 푸른 빛기둥+스파크 10개) → 유니크(0.13s 차징 떨림+붉은 상하 빛기둥+2중 충격파+스파크 16개+대각선 호일 스윕) → 전설(0.26s 차징+따뜻한 황금 포커스 스포트라이트+0.055s 히트스톱+황금 폭발 플래시·셰이크+상하 빛기둥+2중 충격파+스파크 22개+연속 상승 금빛 불티 `LegendaryEmbers`+황금 호일 스윕).
    - 완성 카드 골드 변환 시 카드 위에서 황금 코인 별빛 8개가 분수처럼 솟아오름.
  - **개봉 씬 배경 테마 확정 (1번: 따뜻한 다크 브론즈 · 목재 톤)**: 파란색 팩(일반 남색·레어 블루)과 겹치던 기존 파란 배경을 4종 시안 비교 후 사용자 선택(1번)에 따라 따뜻한 다크 브론즈·목재 방사형 그라데이션, 브론즈-골드 테두리 패널, 웜 아이보리 문구·스포트라이트·일괄 개봉 패널로 통일했다.
  - **좌측 카드팩 목록 2×N 스크롤 가능 둥근 그리드 & 전 UI 둥근 사각형 통일**: 좌측 선반을 상단 헤더 없이 6종(3행)이 한눈에 들어오고 추후 7종 이상 추가 시 세로 스크롤이 가능한 반응형 **2열×N행 둥근 그리드**(`ScrollRect` 세로 스크롤 + `ContentSizeFitter`)로 개편해 카드팩 이미지만 표시하고, 우하단에 콤팩트한 `X5` 형식의 둥근 캡슐 배지(`RoundedPill` + `RoundedPillBorder`, 셀 폭 29%)를 부착했다. `CardPackRoundedUiSprites`를 추가해 선반 셀·선택 하이라이트·패널·버튼(`뒤로`/`이 종류 모두 열기`/`모두 뒤집기`/`확인`/`상점으로 이동`)·드롭 하이라이트·일괄 개봉 패널과 카드 셀까지 씬 내 모든 각진 사각형을 9-Slice 둥근 사각형으로 통일했다.
- **검증**:
  - Unity EditMode(`C:\After333Validation\TestResults\ag0214_phase23_vfx.xml` — `CardPackOpeningSceneTests` + `TutorialPracticeFlowTests` + `TutorialSessionTests`): **30/30 PASS (실패 0)** — 신규 `BurstAndFlipVfx_UsesOpponentCardBack2_LandsSeamlessly_AndTriggersRarityEscalation`로 `OpponentCardBack2` 10개 슬롯/비행카드 연결, 9-Slice 글로우 프레임, 3박자 폭발→착지→전 등급 뒤집기·골드 변환까지 전 경로 통과 확인.
  - `git diff --check` 오류 0, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: Unity Play 모드 실화면 확인, 실기기 터치/프레임 확인, 전체 EditMode 스위트, 커밋/푸시/운영 배포.

## 2026-12-14 — 카드팩 개봉 연출 리뉴얼 1단계: 절취 애니메이션 재제작 (`AG-20261214-01`, 소스 완료·격리 검증, 미커밋·미배포)

- **원인 해결**: `CardPackStates.png` 및 5종 희귀도 아틀라스의 3셀 가로 중심 불일치(`Closed cx=415`, `Open cx=361.5`, `TornTop cx=310`)와 `Horizontal Fill` 겹침 방식 때문에 발생하던 2개 팩 겹침·몸통 분할 현상을 근본 제거했다.
- **구현 내용**:
  - 신규 `Assets/Project333/Runtime/Presentation/PackOpening/CardPackTearMeshGraphic.cs`(+ `.meta`): `MaskableGraphic` 기반으로 `CardPackClosed` 1장의 실제 팩 영역(`x=230..600, y=62..680`, 370×618)만 정중앙 정렬하고, 상단 압착부와 금색 프레임 사이 매끈한 목 구간(`v=0.876`, `y_top≈120`)을 지나는 유기적 지그재그 절취선 `EvaluateTearV(u)`를 공유하는 3파트 메쉬를 구현했다.
    - `LowerBody`: 절취선 아래 본체를 1픽셀도 움직이지 않고 완전 고정(겹침 0%).
    - `UpperTearStrip`: 36×4 그리드 + 실시간 `u = progress` 힌지 삽입으로 미절취 오른쪽(`[progress..1]`)은 하단과 0px 오차로 밀착 유지, 절취된 왼쪽(`[0..progress]`)만 호길이 보존 곡선으로 위로 들리며 말려 올라가고(호일 주름 광택·미세 펄럭임 포함), 완료 시 그 자세 그대로 포물선 회전 비행으로 자연 분리.
    - `InteriorMouth`: 고정 하단 립과 들린 상단 띠 사이의 정확한 틈새 쐐기에만 빛나는 내부 광원을 렌더링.
  - `CardPackTearAltarView.cs`: 구 4겹 `Image` 겹침과 드래그 중 팩 흔들림을 제거하고, 프로시저럴 4종 VFX 텍스처(`SharpRay`, `DiamondSpark`, `TearDash`, `PullTab`)로 날카로운 광선(하단 본체 뒤에서 솟구침)·흐르는 점선 미싱선·당김 탭·찢김 꼭짓점 별빛 플래어·스파크 입자를 적용했다. 우측 끝 오터치 즉시 개봉을 막도록 좌측 영역(`≤ 45%`)에서 드래그를 시작하게 보강했다.
  - `CardPackVisualCatalog.cs` · `CardPackOpeningSceneController.cs`: 6종 팩의 타이트 크롭 `CroppedClosed` 스프라이트를 생성·캐시해 좌측 선반과 드래그 고스트의 `+53px` 치우침도 함께 교정했다.
  - **2026-12-14 추가 — 커먼(회색) 등 5종 카드팩 색감 전면 재제작 & 개봉 무대 밝기 개선**:
    - 원인: 원본 `CardPackStates.png`의 남색 본체 중앙 휘도가 매우 낮아(`p50=0.146, p75=0.218`) 기존 색 변환(`GenerateRarityCardPacks.py`)이 커먼 본체 대부분을 검정(`RGB 16~48`)으로 눌러버리고 금장식까지 탈색해 흑백처럼 보였으며, 씬 배경(`0.035, 0.048, 0.088`)과 불투명 어두운 패널 때문에 개봉 연출 전체가 침침했다.
    - 개선: [GenerateRarityCardPacks.py](Tools/Art/GenerateRarityCardPacks.py)의 본체 톤 커브를 실제 본체 휘도 분포에 맞춰 조정하고(감마 `0.72` + 일반 남색 팩과 균형 잡힌 중명도 메탈릭 램프, 2026-12-14 밝기 한 단계 차분하게 재조정) 따뜻한 금장식을 순수 골드 램프로 보존해 5종 희귀도 PNG(`CardPack_rarity_{common,uncommon,rare,unique,legendary}_5.png`)를 전면 재제작했다(커먼=차분한 중명도 스틸 그레이 본체 + 샴페인 골드 장식, 언커먼/레어/유니크/전설도 일반 팩과 무게감이 맞는 고급 메탈릭 톤; 일반 팩 원본 `CardPackStates.png` 보존).
    - 개봉 씬([CardPackOpeningSceneController.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackOpeningSceneController.cs), [CardPackTearAltarView.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackTearAltarView.cs), [CardPackVisualCatalog.cs](Assets/Project333/Runtime/Presentation/PackOpening/CardPackVisualCatalog.cs)): 방사형 스튜디오 그라데이션 배경, 반투명 밝은 패널·선반 행, 제단 대형 스포트라이트(`StageBackdropGlow`)·바닥 반사광(`AltarFloorGlow`)·밝은 마법진 링·강화된 팩 후광 및 절취 광선/스파크, 커먼 팩 따뜻한 샴페인 화이트 빛 색상으로 전체 무대를 화사하게 개편했다.
  - 사용자 결정 기록(`docs/conversation_decisions.md`): 1단계 에디터 확인 후 2·3단계 진행, 카드팩 개봉 씬 카드 뒷면은 `OpponentCardBack2.png` 사용.
- **검증**:
  - Unity EditMode(`C:\After333Validation\TestResults\ag0214_tear_phase1.xml` → `ag0214_bright_packs.xml` — `CardPackOpeningSceneTests` + `TutorialPracticeFlowTests` + `TutorialSessionTests`): **29/29 PASS (실패 0)** — 6종 타이트 크롭, 하단 본체 완전 고정, `p=0`/`p=0.5` 미절취 밀착(오차 < 0.05px)·좌측 단조 상승·3파트 메쉬 정점 생성 검증 포함.
  - 6종 재제작 아트 시각 검수(`TempBuild/CardPackArtPreview/all_6_packs_preview.png`), `git diff --check` 오류 0, `PackOpening/`·`UI/Shop/` `.meta` 누락 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: Unity Play 모드 시각/손맛 확인, 전체 EditMode 스위트, 2·3단계(폭발·`OpponentCardBack2.png` 카드 방출·뒤집기·희귀도 연출).
- **다음 행동**: 사용자가 Unity 에디터(튜토리얼 6챕터 또는 로컬/운영 서버)에서 절취 애니메이션을 직접 뜯어보며 확인한 뒤 피드백 반영 또는 2·3단계 진행.

## 2026-12-13 — 카드팩 개봉 전용 씬 · 미개봉 보관함 · 6종 아트 & 효과음 (`AG-20261213-02`, 소스 완료·격리 검증, 미커밋·미배포)

- **내용**: 하스스톤식 미개봉 카드팩 보관함(`user_pack_inventory`)과 전용 개봉 씬(`Assets/CardPackOpening_VSlice.unity`, 빌드 8번째 씬)을 추가해, 상점 구매·런 종료 보상·화/금 요일 던전 카드팩 승리가 즉시 추첨하지 않고 보관함에 적립되어 개봉 씬에서 직접 뜯어 열도록 전환했다.
  - **6종 전용 포일 아트 & 개봉 전용 효과음 8종**:
    - 기존 일반 팩(`CardPackStates.png`, 남색+금)에 맞춰 5종 희귀도 팩 아틀라스(`CardPack_rarity_{common,uncommon,rare,unique,legendary}_5.png`, 회/초록/파랑/빨강/황금, 2172×724 3셀 `Closed/Open/TornTop`)와 생성 스크립트(`Tools/Art/GenerateRarityCardPacks.py`)를 추가했다.
    - 8종 개봉 SFX(`Assets/Project333/Resources/Project333/Audio/CardPack/{PackSelect,PackTearTick,PackBurst,CardFlipNormal,CardFlipRare,CardFlipUnique,CardFlipLegendary,SurplusGoldConvert}.wav`, `Tools/Audio/CardPack/generate_pack_sfx.py`)를 제작하고 `CardPackSoundPlayer`가 `After333SoundEffects`로 등록·재생한다.
  - **서버·마이그레이션 (`0037_card_pack_inventory_opening.sql`)**:
    - `account_operation_receipts`에 `'pack_open'` 허용, `pack_openings`에 `request_id`/`opened_count`/`surplus_gold_delta`/`surplus_conversions` 추가, `ai_challenge_attempts`에 `pack_id_awarded` 추가.
    - `Shop/PackInventoryService.cs`: `GET /packs/inventory`, `POST /packs/open`(1~50개 일괄 원자 개봉, 잠금 순서 `user_wallets → user_pack_inventory → user_card_collection`, 카드별 `IsNew`/`CopyCountBefore`/`ConvertedToGold`/`ConversionGold` 반환, 멱등 영수증 `pack_open`), `GET /packs/openings/{requestId}`. `/me` 응답에 `PackInventory` 포함, 속도 제한에 `/packs` 추가.
    - 상점(`CardPackService`)·런 종료 보상(`RunStartService`, `pack_rewards` 적립)·화/금 요일 던전(`BattleResultStore`, `pack_id_awarded`) 모두 미개봉 팩을 `user_pack_inventory`에 적립하도록 변경(구 즉시 추첨 영수증 `CardPack5`/`CardPack10`, `opened_packs`, `RewardCardIds` 재조회 호환 유지).
    - `Tools/WeeklyEconomyReport.sql`에 `pack_openings` 기반 개봉 집계(`opened_from_inventory:*`)와 개봉 시 사본 골드 변환(`09b_surplus_conv_pack_open`, `03b_pack_opening`) 반영.
  - **클라이언트 개봉 씬 & 각 진입점**:
    - `Assets/CardPackOpening_VSlice.unity`(+ `EditorBuildSettings` 8번째 등록), `After333BackgroundMusic`·`GlobalSettingsMenuController` 지원 추가.
    - `CardPackOpeningSceneController`(+ `.BattleAutoReturn`, `.TutorialPractice`), `CardPackTearAltarView`, `CardPackVisualCatalog`, `ServerPackOpeningClient`:
      - 좌측 선반에 **보유 수량 `> 0`인 팩 종류만** 전용 팩 이미지·스택 그림자·`×N` 배지로 표시.
      - 클릭 또는 우측 제단 드래그 → 대형 팩 상단 점선 절취선 표시 → 손 위치에 따른 실시간 절취·찢김 상단 분리·빛 새어나옴/입자 연출(중간에 놓으면 미추첨 복귀, 끝까지 드래그 완료 순간 `POST /packs/open` 확정).
      - 업그레이드된 개봉 연출: 폭발 광선·플래시·흔들림 → 5장 곡선 비행 → 뒷면 희귀도 예감 오러 → 1장씩 2.5D 뒤집기 또는 오름차순 `[모두 뒤집기]` → 희귀도별 빛기둥/충격파/대각선 광택 스윕/`NEW!`/`+1`/`완성 → 골드 +N`.
      - 보유 2개 이상 시 `[이 종류 모두 열기 (N개)]`(최대 50개 일괄 개봉 + 희귀도 내림차순 시각 요약 그리드).
    - 진입점 연결: 시작 화면(`GameStartSceneController.CardPacks.cs`, `상점`과 `보유 카드` 사이 `카드팩 (N)`), 상점(`ShopSceneController`, 즉시 개봉 대신 보관함 적립 안내 + 상단 `카드팩 개봉 (N)`), 런 보상 상자(`RunRewardDisplayContent`·`RunRewardRevealView`·`DraftSceneController`, 보관함 지급 요약 + `카드팩 개봉 (N개)`), 요일 던전(`DraftSceneController.DailyDungeon`, 보관함 지급 안내 + `카드팩 개봉 (N)`).
  - **튜토리얼 6챕터 통합 (`TutorialSession`, `TutorialSceneController.PracticeView/UpgradePractice`, `ShopSceneController.TutorialPractice`, `CardPackOpeningSceneController.TutorialPractice`)**:
    - 완전 로컬 격리(서버 호출·실재화 변동 0): 상점 연습 33골드 `카드팩 구매` → `CardPackOpening_VSlice` 선반 선택/드래그 → 절취선 드래그 개봉 → 결정론적 5장(고블린×3·스켈레톤아처·마나의 샘) 뒤집기 → 기존 `OwnedCards_VSlice` 고블린 Lv.1 강화 실습으로 자연 연결.
  - **2026-12-14 후속 — 관리자 선물함 6종 카드팩 지급 (`0038_gift_card_packs.sql`) & `JsonUtility` 대소문자 보강**:
    - 운영 서버가 아직 `0037` 이전(`0036`까지)이라 상점 구매 시 구 즉시 개봉 영수증(`CardIds` 5장, `PackId=null`)이 내려와 클라이언트가 호환 분기로 즉시 개봉 모달을 재생했던 원인을 확인하고, `ServerShopClient`·`ServerPackOpeningClient`·`GuestAuthClient`의 DTO 리졸버가 `JsonUtility`의 빈 문자열/빈 배열/기본 객체 초기화에서도 PascalCase·camelCase 모두 안전하게 해석하도록 보강했다.
    - 마이그레이션 `0038_gift_card_packs.sql`: `gift_campaigns.pack_rewards jsonb not null default '[]'` 추가 및 카드팩 전용(티켓·골드·별의 조각 0, 카드팩 ≥1) 선물 허용.
    - 서버 `GiftInboxDtos`·`GiftInboxService`: 6종 카드팩 정규화·중복 병합·종류당 최대 500개 검증, 수령 시 잠금 순서(`user_wallets → gift_inbox → user_pack_inventory`)로 `PackInventoryService.GrantPacksAsync` 적립 및 `source_table='gift_inbox_packs'` 원장 기록(`account_transactions_gift_once_idx` 보존), 응답에 최신 `PackInventory` 포함. `Tools/ManageGifts.ps1`에 `-GeneralPacks`/`-CommonPacks`/`-UncommonPacks`/`-RarePacks`/`-UniquePacks`/`-LegendaryPacks`/`-AllSixPacks` 옵션 추가, `Tools/WeeklyEconomyReport.sql` `[8a]`에 `gift_inbox:<packId>` 집계 추가, `docs/gift_inbox.md`에 절차·예제 정리.
    - 클라이언트 `GiftInboxClient`·`AccountSessionState.ApplyGiftPackInventory`·`GiftInboxController`: 선물 카드 6종 카드팩 첨부 한글 표시, 수령 즉시 보관함·시작 화면 `카드팩 (N)` 배지 갱신 및 안내 문구 표시.
- **검증**:
  - 서버 Release 빌드(`.\TempBuild\AgentServer`)·`GiftAdmin` Release 빌드(`.\TempBuild\AgentGiftAdmin`): 경고 0, 오류 0.
  - 격리 DB 전체(`RunIsolatedRunAuthorityChecks.ps1`): **178/178 checks + 실서버 프로세스 재시작·복구·선물함·무DB 검사 전부 PASS**(6종 보관함 개봉, 5전설 일괄 개봉=250골드 변환, 8스레드 동시 개봉 경합, 상점/런/요일 던전 보관함 적립·구 영수증 재조회, 선물함 6종 카드팩 단독 발송·중복 병합·수령·재시도 멱등성·`gift_inbox_packs` 원장 포함).
  - 관리자 선물 CLI & 주간 보고서 격리 검증: 격리 DB `PgData`에 `ManageGifts.ps1 -UseEnvironmentDatabase -Mode Accounts/Prepare/Send -AllSixPacks 2 -LegendaryPacks 1` 실행(6종 준비·전설 3개 합산·발송 성공) 및 `GetWeeklyEconomyReport.ps1 -Days 7` 실행 — SQL 오류 0(`09b_surplus_conv_pack_open`, `opened_from_inventory:*`, `gift_inbox:*`, `03b_pack_opening` 확인).
  - Unity EditMode(`C:\After333Validation`):
    - 관련 묶음 1(`ag0213_pack_targeted.xml` — `CardPackOpeningSceneTests` + `Shop*`/`RunReward*`/`DailyDungeon*`/`Tutorial*`): **122/122 PASS (실패 0)**.
    - 관련 묶음 2(`ag0213_pack_related_extra.xml` — `GameStart*`/`Account*`/`PendingAccountOperation*`/`EffectsVolume*`/`BackgroundMusic*`/`GlobalSettings*`/`DraftRunReward*`): **187/187 PASS (실패 0)**.
    - 후속 묶음 3(`ag0214_gift_packs.xml` — `GiftInboxTests` + `CardPackOpeningSceneTests`(PascalCase/camelCase `JsonUtility` 라운드트립 추가) + `ShopCardPackIntegrationTests`): **51/51 PASS (실패 0)**. *(전체 4,885+ EditMode 스위트는 미실행)*
  - `git diff --check -- '*.cs' '*.sql' '*.md' '*.py' '*.ps1'` 오류 0, `Assets/` `.meta` 누락 0건, `AGENTS.md` 23,418 bytes(≤ 24,000).
- **미검증**: 전체 4,885+ EditMode 스위트, Play 모드, 실기기 터치/드래그/사운드 확인, 운영 서버 배포 및 마이그레이션 `0037`~`0038` 적용.
- **사용자 할 일**:
  - 서버 배포 시 마이그레이션 `0031`~`0038`(이미 `0036`까지 운영에 반영된 상태라면 새로 추가된 `0037_card_pack_inventory_opening,0038_gift_card_packs`)과 함께 새 클라이언트(8개 씬: `CardPackOpening_VSlice` 포함)를 빌드·배포한다. 운영 서버에 `0037`이 반영되기 전까지 상점 구매는 구 서버 응답 호환으로 즉시 개봉 모달이 표시되며, 로컬 개발 DB 서버(`http://127.0.0.1:7333`) 또는 튜토리얼 6챕터에서는 배포 전에도 바로 테스트할 수 있다.

## 2026-12-13 — 경제 개편 3단계(희귀도 카드팩) · 출시 전 주간 경제 보고서 (`AG-20261213-01`, 소스 완료·격리 검증, 미커밋·미배포)

- **내용**: [경제 설계안](docs/economy_design.md) §8(희귀도 카드팩)과 §14(출시 전 주간 경제 보고서).
  - **희귀도 카드팩 서버·마이그레이션 (`0036_economy_phase3.sql`)**:
    - 카드팩 종류 ID 체계(`Economy/EconomyRules.cs`): `general_5`, `rarity_common_5`, `rarity_uncommon_5`, `rarity_rare_5`, `rarity_unique_5`, `rarity_legendary_5`.
    - 런 종료 승수 누적 희귀도 카드팩(보너스 던전 승 포함): 3승 커먼, 5승 언커먼, 7승 레어, 10승 유니크, 13승 전설 1, 20승 전설 +1(2), 30승 전설 +1(3), 33승 전설 +2(5). 기존 일반 카드팩(1·3·5·7…승마다)과 합쳐 33승 최대 일반 17 + 희귀도 9 = 26팩·130장.
    - 추첨·확률 단일 경로(`Shop/CardPackService.cs`): `DrawCardIds(database, packKind)`로 일반·희귀도 팩 추첨 통합, `CalculateCardProbabilities(database, packKind)`로 `RewardCardEligibility` 기준 카드별 확률 산출 함수 분리(캐시 판매·보관함 개봉은 보류 유지).
    - 남는 사본 골드 변환(`Economy/CardCopyGrants.PlanAsync`)을 희귀도 카드팩에도 동일 적용(`draft_runs` → `user_wallets` → `user_card_collection` 잠금 순서 유지).
    - `reward_grants.opened_packs`(JSONB)에 열린 카드팩 종류·추첨 순서 저장 + `account_transactions`에 `pack_open` 원장 기록. 기존 영수증(`opened_packs = '[]'`) 재조회 호환 유지, 손상된 `opened_packs`는 fail-closed.
  - **앱 런 보상 화면 (`ServerRunClient.cs`, `RunRewardDisplayContent.cs`, `RunRewardRevealView.cs`)**:
    - 상자 개봉 뒤 카드팩별 묶음 공개(`다음 팩` / `건너뛰기`, 개봉 중 `건너뛰기` 포함) → 팩별 묶음 전체 요약(스크롤 지원)으로 표시.
    - 커먼·언커먼 팩은 `"승수 달성 보너스 팩 (커먼 5장 확정)"` / `"승수 달성 보너스 팩 (언커먼 5장 확정)"`으로 담백 표기.
    - `"완성 카드 N장 → 골드 / +G"` 줄 및 구 영수증(`opened_packs = []`) 평면 목록 호환 유지.
  - **출시 전 주간 경제 보고서 (`Server/Project333.PvpServer/Tools/WeeklyEconomyReport.sql`, `GetWeeklyEconomyReport.ps1`)**:
    - `REPEATABLE READ READ ONLY` 트랜잭션 + `ROLLBACK` 읽기 전용, 계정 ID·닉네임 등 개인정보 무출력.
    - 12절 표 출력: 계정·활동 요약, 일반 전투 판수·플레이량 묶음(§2 가정 비교), 완료 런 승수 분포·희귀도 팩 도달률·0~1승 런 비율 및 72시간 이탈률, 보너스·요일 던전 승률, 사람 vs AI 승률(무승부 포함), 사람 대전 덱 평균 레벨 차이 구간별 승률, 재화 출처별 획득·사용처별 소비·순증감(`surplus_conversion` 포함), 카드팩 종류별 지급·사본/변환 집계, 레벨별 강화·덱 평균 레벨·별의 조각 병목 대기 카드 수, 광고 시도/콜백, 보유량 분포(p50·p90), 전주 코호트 기준 가벼운·저승률 유저 주간 이탈률.
    - DB 데이터 부족·근사 지표 5건(전투 시점 덱 강화 레벨 미스냅샷, 클라이언트 광고 SDK no-fill 미기록 등)은 [경제 설계안](docs/economy_design.md) §14에 명시.
- **검증**:
  - 서버 Release 빌드(`.\TempBuild\AgentServer`): 경고 0, 오류 0.
  - 격리 DB `-GoldDungeonOnly`: **29/29 그룹 PASS**(새 `EconomyPhaseThreeChecks` 4그룹 포함: 카드별 확률 산출, 0~33승 일반+희귀도 팩 수/등급 제한/`pack_open` 원장, 희귀도 팩 남는 사본 골드 변환·재조회, 구 영수증 호환·손상 차단).
  - 격리 DB 전체(`RunIsolatedRunAuthorityChecks.ps1`): **177/177 checks + 서버 재시작·복구·무DB 검사 전부 PASS**(33승 보상 기대치 85→130장 및 `openedPacks` 재조회 검증 반영).
  - 주간 경제 보고서 격리 DB 검증: 위 전체 검사 격리 `PgData`로 `GetWeeklyEconomyReport.ps1` 실행(`-Days 7` 현재 윈도우 + `-EndUtc` 이동 72h·전주 코호트 윈도우) — 전 12절 SQL 오류 0, 수지 합계 일치, 개인정보 0건 확인.
  - Unity EditMode(`C:\After333Validation\TestResults\ag0213_phase3.xml`): 전체 4,878개 중 **4,847 PASS / 31 FAIL**(`RunReward*` 신규 5개 포함 **48/48 PASS**). 기존 실패 30개(`cc0213_phase2.xml`) 외 무관한 AI 시간 예산 테스트 1건(`AiPhaseOneOverhaulTests.LethalSolver_FindsFiveStepLethalChainBeyondDepthThree`, 53ms)은 같은 클래스 단독 재실행(`ag0213_phase3_ai_class.xml`)에서 **43/43 PASS**(8.7ms) 확인 → **새 실패 0건**.
- **미검증**: Play 모드·실기기 화면·운영 DB 실행·운영 배포.
- **사용자 할 일**:
  - 1·2단계와 함께 서버(마이그레이션 `0031`~`0036`)와 새 앱을 함께 배포한다.
  - 운영 DB 주간 경제 보고서는 Lightsail SSH에서 `sudo -u postgres psql -d project333_live -v ON_ERROR_STOP=1 -v days=7 -f WeeklyEconomyReport.sql`로 읽기 전용 실행한다.

## 2026-12-13 — 경제 개편 2단계 (`CC-20261213-03`, 소스 완료·격리 검증, 미커밋·미배포)

- **내용**: [경제 설계](docs/economy_design.md) §5·§6과 Antigravity 리뷰 남은 2건.
  - **카드 직접 구매**: 보유 카드 상세창 `카드 구매 · 장당 골드 N` → 구매 창(`[−] N장 [+] [최대]`, 합계·보유 골드).
    - 장당 커먼 10·언커먼 20·레어 30·유니크 50·전설 100. Lv.3까지 더 필요한 장수까지만 살 수 있다.
    - 서버 `POST /cards/purchase-copies`(`CardCopyPurchaseService`), 영수증 `card_copy_purchase`, 대기 작업 복구 포함.
  - **남는 사본 골드 변환**: 상점·요일 던전·런 종료 카드팩에서 이미 필요한 장수를 모은 카드는 골드로 바뀐다(1·2·3·5·10).
    - 계산은 `Economy/CardCopyGrants` 한 곳에서 한다(지갑 → 카드 잠금 순서). 거래 종류는 `surplus_conversion`이다.
    - 영수증·런 보상·요일 던전 기록에 저장하고, 공개 화면·결과 문구·런 보상 목록에 표시한다.
  - **강화 요청 비용 확인**: 보여 준 카드·골드·별의 조각 비용을 필수로 보낸다(없거나 다르면 결제 전 거절).
  - **런 카드팩 추첨 통합**: `CardPackService.DrawCardIds`를 쓴다.
  - **경제 설정(버전 2)**: 희귀도별 구매가·변환 골드를 추가했다.
- **마이그레이션 `0035_economy_phase2`**: 영수증 종류, 거래 종류, `reward_grants`·`ai_challenge_attempts`의 변환 열.
- **검증**:
  - 서버 Release 빌드 오류 0
  - 격리 DB `-GoldDungeonOnly` **25/25 PASS**(2단계 5그룹 추가)
  - 격리 DB 전체 **PASS**(173 checks + 재시작 검사). 런 보상 변환 검사를 추가했고, 이전 13레벨 체계의 Lv.4로 넣던 테스트 카드는 Lv.0으로 바꿨다.
  - Unity EditMode 전체 4,873개 중 **4,843 PASS**(`C:\After333Validation\TestResults\cc0213_phase2.xml`). 실패 30개는 모두 12-11 전체 실행에도 있던 기존 실패이고 새 실패는 0개다(새 테스트 6개 포함).
- **미검증**: Play 모드·실기기·운영 배포. 요일 던전 카드팩 변환은 같은 계산 함수를 쓰며 단위 검사로만 확인했다(전투 끝까지 가는 DB 검사는 없음).
- **사용자 할 일**:
  - 1단계와 함께 서버(마이그레이션 `0031`~`0035`)와 새 앱을 함께 배포한다.
  - 구버전 앱은 강화 요청도 비용 값을 보내지 않아 거절된다.

## 2026-12-13 — 경제 개편 1단계 (`CC-20261213-02`, 소스 완료·격리 검증, 미커밋·미배포)

- **사용자 결정**: [경제 설계](docs/economy_design.md) §14 1단계. 결정 요약은 `docs/conversation_decisions.md`의 경제 개편 1단계 항목.
  - 강화 비용 카드 3/10/30·골드 10/100/333·별의 조각 1/5/20
  - 상점: 카드팩 5장(33골드), 별의 조각 50골드, 티켓 3골드 유지(정식 출시 때 333)
  - 런 종료: 1승당 골드 10, 1·3·5·7…승마다 카드팩 1개
  - 요일 던전: 화·금 카드팩 5장, 일요일 티켓 1개
  - 광고: 한국 시간 자정 초기화, 쿨다운 5초
  - 신규 마스터 기프트
  - 가격·보상 서버 관리, 구매 가격 필수 확인
- **서버**:
  - 새 `Economy/EconomyRules.cs`(가격·보상 상수와 가격 확인)·`EconomyConfigService.cs`(`/me`의 `Economy`, 공개 `GET /economy/config`)
  - `CardPackService`: 5장, 영수증은 저장값 기준으로 확인, `CardPack5`·`CardPack10` 키 모두 재조회
  - 티켓·별의 조각 구매의 `ExpectedUnitGoldCost` 필수 확인(`client_update_required`/`price_changed` 409)
  - `RunStartService`: 1승당 골드 기본 10, 카드팩 수 = 승수÷2 올림
  - `DailyDungeonSchedule`: 카드팩 5장, 티켓 1
  - `RewardedAdService`: 쿨다운 5초, `Asia/Seoul` 자정 초기화. 실행 스크립트 기본값도 5초
  - `GuestAuthService.GrantNewMasterGiftAsync`: 가입 3경로
  - `AccountOperationReceipt.FindAsync`: 여러 키 지원
- **마이그레이션 `0034_economy_phase1`**:
  - `card_upgrade_costs` 갱신
  - `gift_campaigns.auto_new_account`와 대상 제약 완화, 신규 마스터 기프트 캠페인 1행
  - 요일 던전 티켓 보상 제약에 1 허용
- **앱**:
  - `EconomyConfigState`: `/me`의 경제 설정 적용, 튜토리얼은 내장 비용
  - 보유 카드 강화 비용 표시
  - 상점 가격·카드팩 설명·가격 거절 뒤 가격 재조회
  - 구매 요청 가격 전송, `PendingAccountOperation` 확정 거절 코드 추가
  - `ServerShopClient`·`ShopCardPackRevealView`: 1~10장 수용, 5장은 가운데 한 줄
  - 요일 던전 문구
  - 튜토리얼: 별의 조각 1개, "카드 다섯 장"
- **검사 갱신**:
  - 새 `EconomyPhaseOneChecks`: 경제 설정, 신규 마스터 기프트, 가격 거절, 5장 구매·재조회, 이전 10장 영수증 복구
  - 기존 `AccountOperationChecks`·`DailyDungeonChecks`·`RunRewardReplayChecks`·`RunAuthorityChecks`·`GiftInboxChecks`(픽스처 선물함 비우기)
  - Unity 테스트: `CardUpgradeRules`·`OwnedCardDetailModel`·`ShopCardPackRevealView`(5장 테스트 추가)·`TutorialUpgradePractice`·`DailyDungeonClient`, 새 `EconomyConfigStateTests`
- **검증**:
  - 서버·AiChecks·AiTrainer·GiftAdmin·LoadChecks Release 빌드 오류 0
  - 격리 DB `-GoldDungeonOnly` **20/20 그룹 PASS**(경제 5그룹 포함)
  - 격리 DB 전체 **PASS**(167 checks + 서버 재시작 검사). 앞선 한 번은 `already_in_pvp_match`(매칭 재대기 검사)로 멈췄다. 같은 코드로 단독 재실행해 통과했고, 12-12에도 같은 간헐 실패가 있었다.
  - Unity EditMode(격리 사본 `C:\After333Validation`):
    - 전체 4,867개 중 실패 37개(`TestResults\cc0213_phase1.xml`). 이 중 7개가 이번 변경 때문이었다. 이전 비용·별의 조각 가격을 기대하던 보유 카드·상점 테스트다.
    - 7개를 고친 뒤 관련 10개 클래스 **219/219 PASS**(`cc0213_phase1_fix2.xml`).
    - 나머지 30개는 12-11 전체 실행(`cc1105_full.xml`·`cc1107_full.xml`)에도 있던 기존 실패다. 카드 수 118/119, 주문력, 튜토리얼 전투, 연출 등이며 이번 범위 밖이다.
- **Antigravity 2차 리뷰 반영(같은 날)**:
  - 로그아웃·계정 전환(`ClearSavedSession`) 때 `EconomyConfigState.Reset()`
  - 구매 실패 뒤 가격 재조회는 모든 대기 구매(티켓·카드팩·별의 조각)가 없을 때만
  - 튜토리얼 상점은 카드팩 장수·티켓 가격도 내장값으로 표시
  - Unity 관련 11개 클래스 **241/241 PASS**(`cc0213_review_fix.xml`)
  - 남은 제안은 2단계 때 함께 다룬다: 강화 요청의 비용 확인(사용자 결정 필요), 런 카드팩 추첨을 `CardPackService`와 한 경로로 합치기
- **미검증·주의**:
  - `AccountOperationClientChecks`·`RewardedAdClientChecks`는 이번 변경 전부터 `AccountHttpTransport.cs`(10-26 변경)를 흉내 내지 못해 컴파일되지 않는다(이번 범위 밖).
  - Play 모드·실기기·운영 배포는 확인하지 않았다.
- **사용자 할 일**:
  - **서버(마이그레이션 `0031`~`0034`)와 새 앱을 함께 배포**한다. 구버전 앱은 가격 값을 보내지 않아 상점 구매가 결제 전에 거절된다.
  - 배포 전 Lightsail 서비스 환경변수를 확인한다. `PROJECT333_TICKET_PURCHASE_GOLD_COST`(3 유지), `PROJECT333_RUN_REWARD_RESOURCE_GOLD_PER_WIN`(남아 있으면 10이 적용되지 않음), `PROJECT333_REWARDED_AD_COOLDOWN_SECONDS`(30이면 5로).
  - 배포 직후 기존 계정에 신규 마스터 기프트를 1회 발송한다(`docs/gift_inbox.md` 신규 마스터 기프트 절).
  - 커밋은 요청 시 한다(06~08과 같은 파일이 섞여 있다).

## 2026-12-13 — 경제 설계안 문서 (`CC-20261213-01`, 계획·미구현)

- **내용**: 사용자와 확정한 강화 비용·상점·카드 직접 구매·남는 사본 골드 변환·게임 보상·희귀도 카드팩·신규 마스터 기프트, 예상 수입·진행 속도·병목 계산, 위험 평가, 미정·보류 항목, 구현 단계, 주간 경제 보고서 계획을 [경제 설계안](docs/economy_design.md)에 정리했다.
- **상태**: 코드·DB·운영 변경 없음. 구현 전까지 실제 규칙은 기존 문서와 코드다. 강화 비용을 바꿀 1단계는 `CC-20261212-06~08`(마이그레이션 `0031`~`0033`) 배포 전이나 함께 반영하는 것을 권장한다.
- **확인한 사실**: 상점은 이미 티켓을 골드 3(서버 `PROJECT333_TICKET_PURCHASE_GOLD_COST` 기본값, 상점 씬 `_ticketPurchaseGoldCost` 3)에 판다. 앱의 강화 비용·상점 가격 표시는 서버 값이 아니라 앱 쪽 상수를 쓴다.
- **외부 평가 반영**:
  - Antigravity 리뷰([economy_design_review_antigravity.md](docs/economy_design_review_antigravity.md))의 확인된 지적을 반영했다.
  - 보상 풀 89종, 지금 코드 기준 수치 정정, 카드팩 5장 호환 조건, 구현 메모, 보고서 지표를 추가했다.
  - 사용자 결정: 리세마라 허용, 상점 티켓은 정식 출시 전 골드 3 유지.
- **추가 결정(같은 날)**:
  - 런 종료 카드팩은 1/3/5/7…승마다(승수 ÷ 2 올림).
  - 1단계에 포함: 가격·보상 서버 관리, 구매 가격 필수 확인(없거나 다르면 결제 전 거절), 광고 쿨다운 0~5초.
  - 기존 계정에 신규 마스터 기프트를 1단계 배포 직후 1회 발송.
- **다음 행동**: 사용자가 1단계 구현 시작을 정한다. 설계 문서 §14 1단계 목록과 필수 호환 조건을 따른다.

## 2026-12-12 — 요일 던전 (`CC-20261212-08`)

- **사용자 결정**: [요일 던전 규칙](docs/daily_dungeon.md) 3절. 시작 화면 '게임 시작'과 '상점' 사이 버튼, 기존 덱 화면·덱 빌딩·전투 씬을 모드로 재사용, 본 런·티켓과 무관, 하루 1번 덱 빌딩(리롤 3회)·하루 3회·KST 자정·입장한 날 기준. 1승 보상 월·목 골드 33 / 화·금 카드팩 1개(즉시 개봉) / 수·토 별의 조각 1 / 일 티켓 3.
- **서버**: 마이그레이션 **`0033_daily_dungeon`**(`daily_dungeon_drafts`·`daily_dungeon_draft_rerolls`, `decks.deck_type` `daily_dungeon` 추가, `ai_challenge_attempts`에 `challenge_kind`(bonus/daily)·`daily_draft_id`·`daily_reward_kind`·지급 열, `run_id` null 허용, 제약 갱신). 기존 행은 모두 `bonus`. 코드: `DailyDungeon/`(요일표·덱 빌딩·상태), `AiChallengeService.Daily.cs`(입장), `BattleResultStore.CompleteDailyDungeonAsync`, `Program.cs` 엔드포인트 5개·전투 접속 시 요일 던전 덱 로드·대기 중 던전 전투가 있으면 일반 매칭 차단. 보너스 던전 상태·횟수 계산은 `challenge_kind='bonus'`만 본다.
- **앱**: `DailyDungeonClient`·`DailyDungeonSessionState`, 시작 화면 `DailyDungeonButton`(상점 버튼 복제, `요일 던전 · 골드 (3/3)`), 덱 화면·덱 빌딩 `DraftSceneController.DailyDungeon.cs`(왼쪽 `덱 빌딩`, 오른쪽 `요일 던전 입장 (n/3)`, 오늘 던전·보상·초기화까지 남은 시간, 서버 후보·리롤, 전투 후 결과 문구·카드팩 개봉 연출), 전투 접속 바인딩(`OnlineBattleConnectionTester`), 자동 복귀(진행 중 요일 던전 전투·예약된 요일 던전 입장). 상세: [요일 던전](docs/daily_dungeon.md) 4절.
- **검증**: 서버 Release 빌드 오류 0. 격리 DB `-GoldDungeonOnly` **15/15 그룹 PASS**(새 `DailyDungeonChecks` 6그룹: 런·티켓 없이 상태, 덱 빌딩·리롤 재생·33장 덱, 동시 입장 1회 차감·보너스 예약과 분리, 골드 33·카드팩 10장·별의 조각 1 정확히 1번·하루 3회 소진, 자정 초기화·어제 덱 입장 불가·미완성 덱 자정 중단, 자정 넘긴 티켓 3·패배 무보상·서버 취소는 원래 날짜만 환급). 격리 Unity EditMode 15개 클래스 **233/233 PASS**(`cc0612_daily.xml`, 새 `DailyDungeonClientTests` 포함), 마지막 수정(덱 빌딩 화면에서 전투 버튼 숨김·결과 후 지갑만 갱신) 뒤 핵심 6개 클래스 **110/110 PASS**(`cc0612_daily2.xml`). 전체 격리 DB 스위트(요일 던전 서버 포함) 단독 실행 **통과**(PASS 167줄, 본 검사 161개·재시작 검사 포함, `TempBuild\cc0612_full_checks4.log`). 같은 스위트를 Unity 테스트와 동시에 돌렸을 때 한 번 `MatchmakingReservationChecks.CheckRepeatedCancelAndRequeueNetwork`가 `already_in_pvp_match`로 실패했으나 단독 재실행에서는 통과 — 부하에 따른 타이밍 문제로 판단(요일 던전 코드와 무관한 매칭 재대기 검사). Play 화면·실기기·배포 미확인.
- **사용자 확인 필요**: Editor에서 `GameStart_VSlice`를 열면 `DailyDungeonButton`이, `Shop_VSlice`를 열면 별의 조각 상품이 생긴다. 위치를 확인하고 저장. 서버(마이그레이션 `0031`~`0033`)와 앱을 함께 배포해야 한다.
- **후속(사용자 요청, 같은 날)**: 지갑의 별의 조각은 상점·보유 카드·요일 던전 덱 화면에서만 표시(`AccountWalletView.ShowSession(..., showStardust)`, `Render`의 stardust null이면 숨기고 티켓·골드 2칸 배치). 시작·일반 덱 화면·덱 빌딩(요일 던전 포함)·튜토리얼은 티켓·골드만. 격리 EditMode 9개 클래스 138/138 PASS(`cc0612_wallet.xml`).

## 2026-12-12 — 별의 조각(Stardust) 강화 재료 (`CC-20261212-07`)

- **사용자 결정**: [요일 던전 규칙](docs/daily_dungeon.md) 2절. 강화 비용(목표 Lv.1/2/3) 카드 3/13/33·골드 10/100/333·별의 조각 3/33/333. 얻는 곳: 수·토 요일 던전 1승당 1, 런 종료 보상 3승마다 1(`floor(승수/3)`), 상점 33골드, 선물함. 처음 지급 없음. 이전 비용으로 쓴 카드·골드 환급 없음.
- **서버**: 마이그레이션 **`0032_stardust`**(`user_wallets.stardust`·`account_transactions.stardust_delta`·`reward_grants.stardust_delta`·`card_upgrade_costs.required_stardust`+3행 갱신·`gift_campaigns.stardust`·영수증 종류 `stardust_purchase`). `WalletDto.Stardust`(모든 지갑 조회·반환에 포함), 강화 시 세 재료 검사·차감(`insufficient_stardust`), `POST /wallet/purchase-stardust`(`GuestAuthService.Stardust.cs`, 티켓과 같은 멱등 영수증), 런 종료 보상 `ResolveRunEndStardust`, 선물함 보내기·목록·받기와 `ManageGifts.ps1 -Stardust`, 계정 삭제 시 별의 조각 0으로(원장 기록).
- **앱**: 공용 `CardUpgradeRules`/`CardUpgradeCost.RequiredStardust`, 지갑 표시 3번째 화폐(`AccountWalletView`, 아이콘 `Resources/Project333/UI/StardustIcon128.png`, 사용자 원본은 `Tools/Art/Source/StardustIcon_UserOriginal.png`, 생성기 `Tools/Art/GenerateStardustIcon.ps1`), 보유 카드 상세 Level Up 버튼에 별의 조각 비용·`별의 조각 부족` 상태(줄이 길어져 긴 증가 문구 20pt·간격 3), 상점 4번째 상품 `StardustProductPanel`(저장된 씬에 없으면 한 번 4열로 재배치, 씬 저장 뒤엔 배치 유지), 중단된 구매 자동 복구, 런 보상 화면 `획득 별의 조각` 줄, 선물함 `별의 조각 n개`, 오류 문구. 튜토리얼 강화 실습 재고 골드 10·별의 조각 3, 대사 5줄 수정(이전 `체력이 3 늘었군` 오류 포함).
- **검증**: 서버 Release 빌드 오류 0. 격리 DB **전체 스위트 통과**(161 PASS, 재시작 검사 포함; `AccountOperationChecks`에 새 비용·`insufficient_stardust`·별의 조각 구매 8중 동시 요청 추가, 재시작 검사의 보너스 던전 계정을 미사용 계정으로 교체). 격리 Unity EditMode 20개 클래스 382/385 → 실패 3건(복사 막대 13장, 튜토리얼 골드 10, Level Up 줄 폭) 수정 후 해당 2개 클래스 30/30(`cc0612_stardust.xml`, `cc0612_stardust2.xml`). Play·실기기·배포 미확인. **Editor에서 Shop 씬을 열면 별의 조각 상품이 생기니 위치 확인 후 저장**.

## 2026-12-12 — 골드 던전 → 보너스 던전: 런당 1회, 승리 시 런 1승 (`CC-20261212-06`)

- **사용자 결정**: [요일 던전 규칙](docs/daily_dungeon.md) 1절. 이름 변경, 런당 1회, 승리 = 골드 10 + 런 1승(런 종료 보상·33승·AI 레벨 반영), 패배·무승부 = 없음(런 패배 없음). 진행 중인 런은 이미 한 번이라도 도전했으면 0/1, 이전 승리는 소급하지 않음.
- **서버**: `AiChallengeService.RunLimit = 1`, `BattleResultStore.CompleteAiChallengeAsync`가 승리 시 같은 트랜잭션에서 `draft_runs.wins`+1(33이면 `completed`/`wins_33`, 런이 이미 끝났으면 골드만) 후 `run_win_awarded` 기록. 마이그레이션 **`0031_bonus_dungeon_run_win`**(열 + 검사 제약만, 기존 데이터 변경 없음). 도전 DTO에 `RunWinAwarded`. 서버 영문 메시지 Gold → Bonus Dungeon.
- **앱**: 표시 `보너스 던전 (n/1)`, 결과 `보너스 던전 승리 · 골드 +10 · 런 1승`, 자동 복귀 안내 문구. 클라이언트 코드 `GoldDungeon*` → `BonusDungeon*`(직렬화 필드 없음 확인), 공용 `AiUpgradeLevelPolicy.ResolveGoldDungeonLevel` → `ResolveDungeonLevel`(요일 던전도 사용 예정). `Draft_VSlice.unity`의 버튼 라벨 한 줄(`골드 던전`→`보너스 던전`)만 직접 수정, 에디터 빌더도 같은 문구. 튜토리얼 3단계 대사 6줄 재작성·연습 횟수 1→0, `tutorial_script_ko.md` 동기화. 전투 후 런 기록은 기존 `GetMe` 동기화가 서버의 +1승을 그대로 반영.
- **문서**: `battle_modes.md`(현재 규칙 절 재작성, 과거 기록 유지), AGENTS §2, README·current_project_status·game_design·meta_rules·implementation_contract 해당 줄.
- **검증**: 서버 Release 빌드 오류 0. 격리 DB `RunIsolatedRunAuthorityChecks.ps1 -GoldDungeonOnly` **9/9 그룹 PASS**(`AiChallengeChecks` 1회 기준으로 재작성: 동시 시작 1회 차감, 승리 시 골드 10·런 1승 정확히 1번·롤백, 무승부/만료 패배 런 패배 없음, 32승 런 → 33승 완료, 끝난 런은 골드만, 자정·서비스 재생성, 새 런 1회, 서버 취소 환급, 이전 런 취소). 격리 Unity EditMode 6개 클래스 **155/155 PASS**(`C:\After333Validation\TestResults\cc0612_bonus.xml`; 검증 사본에 변경 파일과 현재 씬 3개 복사). Play 화면·실기기·배포 미확인.

## 2026-12-12 — 전투 재접속 버튼 제거 → 진행 중 전투 자동 복귀 (`CC-20261212-05`)

- **사용자 결정**: 시작 화면 '게임 시작'과 '상점' 사이에 생기던 '전투 재접속' 버튼을 없애고, 복귀할 수 있는 전투가 있으면 선택 없이 바로 그 전투로 들어간다(하스스톤 방식). 확인 즉시 안내 후 이동, **모든 메뉴 화면**(시작·덱·덱 빌딩·보유 카드·상점)에서 동작하되 진행 중인 요청이 끝난 뒤 이동, 입장 예약만 된 골드 던전도 자동 입장.
- **변경(클라이언트만, 서버·DB·DTO 변경 없음)**: 새 `Presentation/Online/BattleAutoReturn.cs`(대상 판정 `BattleAutoReturnRules`, 반복 제한 `BattleAutoReturnAttempts` — 같은 계정·전투 10초 간격·연속 3번, 전투 첫 상태 수신 시 초기화)와 `BattleAutoReturnCoordinator.cs`(AccountSessionGuard처럼 앱 전체 하나, 등록된 메뉴 화면이 한가할 때만 `/battle/reconnect-status` 4초 조회·진입/로그인/앱 복귀 땐 즉시+`/ai-challenge/status`, '진행 중인 전투로 복귀합니다…' 0.4초 안내 후 기존 `QueueBattleReconnect`/`QueueAiChallengeBattleStart`로 전투 씬 로드). 화면별 `IBattleAutoReturnHost` 부분 파일 4개(시작·Draft·상점·보유 카드). 덱 화면은 기존 3초 조회 결과를 넘기고 중복 조회하지 않음. 시작 화면 버튼·카운트다운·수동 재접속 코드 삭제, 계정 갱신 끝에 즉시 확인 요청. `OnlineBattleConnectionTester` 첫 StateView에 횟수 초기화 1줄. Editor 메뉴 `Match Reconnect Button To Pixel Menu` 삭제. 튜토리얼 3단계 재접속 대사·'재접속 (70초)' 예시 라벨을 자동 복귀 설명으로 교체. 덱 화면 전투 버튼의 '전투 재접속 (N초)'/'전투 이어하기' 라벨과 수동 재접속 경로도 후속 요청으로 삭제: 복귀할 전투가 있는 동안 버튼 비활성, 상태 문구 '진행 중인 전투로 자동 복귀합니다. (N초)'.
- **씬**: `GameStart_VSlice`에 저장된 `CenterPanel/ButtonLayout/ReconnectPvpButton`은 실행 때 삭제되고, Editor에서 씬을 열면 같은 정리로 변경 표시가 생긴다 — **사용자가 GameStart 씬을 열어 저장해 주세요**(자동 저장 안 함, 다른 배치·GUID는 그대로).
- **문서**: `battle_modes.md` 새 절 [전투 자동 복귀](docs/battle_modes.md#전투-자동-복귀-2026-12-12-cc-20261212-05), `single_device_login.md`, `account_nickname.md`, `tutorial_script_ko.md`(재접속 대사·지문), PvP 테스트 안내 3개(`public_pvp_tester_quickstart_ko.md`, `public_pvp_smoke_test_checklist.md`, `lan_pvp_demo_checklist.md`), `conversation_decisions.md` 결정, 인계 문서.
- **검증**: 격리 Unity EditMode 관련 39개 클래스 448/450 PASS(`C:\After333Validation\TestResults\cc1205_autoreturn.xml`, 실패 2건 `TutorialCombatBattleTests`는 12-11 `cc1107_full.xml`에서도 같은 메시지로 실패하던 기존 문제), 마지막 수정 뒤 9개 클래스 162/162 PASS(`cc1205_autoreturn2.xml`, 새 `BattleAutoReturnTests` 40개). 검증 사본에는 이번 변경 파일만 복사했고 나머지는 작업 트리와 같음을 대조. `git diff --check` 이상 없음. 서버 변경 없어 서버 빌드·격리 DB 검사 생략. Play 화면·실기기(앱 종료 후 재실행, 다른 기기 로그인)·씬 저장 결과 미확인.
- **커밋·푸시(2026-12-12, 사용자 요청)**: 사용자가 GameStart 씬을 저장(재접속 버튼·라벨 삭제, Unity가 씬 안 글꼴 텍스처를 새 ID로 다시 저장). 이 작업분만 골라 `18e21591`로 커밋·`main` 푸시 — 같은 파일의 다른 세션 미커밋 변경(리롤 등)은 넣지 않고 작업 트리에 그대로 둠.
- **다음 행동**: 새 앱 빌드로 실기기 확인(전투 중 앱 종료 → 재실행, 골드 던전, 다른 기기 로그인). 서버 배포 불필요. (예약 해제.)

## 2026-12-12 — 문서 최신화: 강화 수치·카드 수·리롤·AI 레벨 (`CC-20261212-04`)

- **변경(문서만)**:
  - `card_authoring_checklist.md`: 카드별 강화 행·Lv.3 값 약 45곳을 2026-12-11 누적 +1/+2/+3 체계와 현재 `cards.json` 기본 능력치로 다시 계산(예: 마나 대포 46/16, 오크 족장 56/76·자기오라 66/86, 케르베로스 12/72, 뉴클리어 106, 지진 유닛 16·건물 48). 광마 행에 광마형 증가량 기재.
  - 카드별 문서 `active_effects.md`, `magic_amplification_circle.md`, `nuclear_fallout.md`, `nuclear_presentation.md`, `a212_presentation.md`, `red_dragon_presentation.md`, `mana_cannon_presentation.md`, `gaebang_chief_presentation.md`, `fire_spear_presentation.md`, `special_effects.md`, `pve_ai.md`의 남은 이전 강화 수치 수정. `card_details.md` 머리의 2026-12-01 안내를 역사 표시로 바꿈.
  - 카드 수: `card_catalog.md` 집계가 로봇 합체 삭제(2026-12-09) 전 119장 기준이어서 118장(마법 46·과학 35·커먼 54·드래프트 Off 2·보상 Off 27·강화 불가 27)으로 수정. `current_project_status.md`·`game_design.md`의 카드 수(건물 11·네이티브/드래프트 116·강화 가능 91·최종 보상 89)도 맞춤.
  - 리롤·AI 레벨: `AGENTS.md` §2, `game_design.md` Draft System, `current_project_status.md` 표에 런당 리롤 3회와 AI 카드 레벨 정책을 추가. `current_project_status.md` 기준 커밋·운영 버전 갱신. `docs/README.md`에 `lightsail_redeploy.md` 링크 추가.
- **유지**: `conversation_decisions.md`·인계 문서의 날짜 붙은 이전 수치는 역사 기록으로 두었다.
- **확인**: 문서 전체에서 이전 체계 문구(`Lv.1·2 HP +3`, `매 레벨 … +3`, `+3×레벨`)를 다시 검색해 현재값으로 남은 것이 없음을 확인. `AGENTS.md` 22,474 bytes(24,000 이하). `git diff --check` 경고 0. 코드·테스트·자산 변경 없음, 커밋하지 않음.

## 2026-12-12 — 카드 문서 강화 수치 재작성 (`CC-20261212-03`)

- **변경(문서만)**: `card_details.md`, `battle_rules.md`, `earthquake_presentation.md`, `meteor_presentation.md`, `firewall_presentation.md`의 카드별 강화 규칙·Lv.1–3 결과·레벨표를 2026-12-11 누적 체계(`CC-20261211-07`)로 다시 계산했다. 값은 `cards.json` 기본값 + `CardLevelStatRules`/`SpellUpgradeRules` 표로 계산(표준 +1/+2/+3, 연타형 A-212·케르베로스·A-413, 광마형, 건물 HP 전용, 마법 효과 수치 +1/+2/+3). `card_details.md` 공통 규칙 표에 연타형·광마형 행 추가, 건물 행을 11종으로 정리. 날짜가 붙은 이전 체계 기록(13레벨·2026-12-01 값)은 역사 기록으로 유지. 문서 상단의 "아직 다시 쓰지 않음" 배너는 완료 안내로 교체.
- **확인**: 대상 문서에서 이전 체계 문구(`Lv.1·2 HP +3`, `매 레벨 +3`, `+3×레벨` 등)를 다시 검색해 현재값으로 남은 것이 없음을 확인. `git diff --check` 경고 0. 코드·테스트 변경 없음. (예약 해제.)

## 2026-12-12 — 재배포 안내에 새 마이그레이션 배포 절차 추가 (`CC-20261212-02`)

- **증상**: 재배포 4번 검사가 SQL 파일이 추가된 릴리스마다 `AssertionError: Migration files differ: STOP before deployment`로 멈춤(설계상 동작; 0029·0030 배포 때 반복).
- **변경**: 사용자 PC `바탕 화면\서버재배포.txt`에 "새 DB 마이그레이션이 있을 때" 4M(기존 SQL 해시 불변·입력한 새 마이그레이션만 추가·순번이 기존 뒤인지 검사 후 설치)·5M(서버 중지 → 운영 DB `schema_migrations` 개수·최신이 기존 릴리스와 같은지 확인 → 서버 디스크 pg_dump 백업·읽기 검증 → 전환·시작 → `Applying migration`·`schema now` 확인) 추가. 0025 배포 때 쓴 전용 절차를 일반화. 같은 내용을 [docs/lightsail_redeploy.md](docs/lightsail_redeploy.md)로 저장소에 복사하고 `lightsail_operations.md`에서 연결. 원본 백업은 세션 임시 폴더에만 있음.
- **검증**: bash 블록 6개 `bash -n` 구문 검사만 통과. 운영 서버에서 실행하지 않았다(실제 배포는 사용자).
- **후속 수정(같은 날)**: 사용자가 5M 실행 시 `comm` 인자 없음·`/dev/fd/63: Permission denied`로 실패(줄 끝 `\` 이어쓰기와 프로세스 치환 `<(...)`이 붙여넣기/`sudo bash -s` 환경에서 깨짐). 실패 지점은 링크 생성·서버 중지 전이라 운영 상태 변화 없음. 5M을 임시 파일 + 한 줄 명령으로 바꾸고 이어쓰기를 모두 없앰. 저장소 마이그레이션 폴더로 목록 로직을 로컬 시험(`29|0029_account_nicknames`, 추가 `0030_draft_offer_rerolls.sql`).


## 2026-12-12 — 덱 빌딩 후보 리롤 (`CC-20261212-01`)

- **사용자 결정**: 제시된 3장이 마음에 들지 않으면 버리고 새 3장을 받는다. 런마다 **3번**, **무료**, 첫 전설 후보도 가능(3번에 포함), 버린 카드도 새 후보에 다시 나올 수 있음(완전히 새 추첨). 오른쪽 현재 덱 패널 아래 "스크롤해서 전체 목록 보기"를 없애고 그 자리에 리롤 아이콘 + `리롤 n/3` 버튼, 0이면 회색 비활성(숨기지 않음). 아이콘은 사용자 첨부 이미지(어두운 타일·라임 네온 테두리·시계방향 화살표)를 참고해 새로 그린 도트 아이콘.
- **서버(권위·멱등)**: `POST /runs/reroll-draft-offer`(runId·표시 중인 pickIndex·rerollsUsed·클릭마다 UUID requestId). `RunStartService.RerollAuthoritativeDraftOfferAsync`가 런 행 잠금 아래 같은 requestId면 현재 상태를 Replayed로 돌려주고(다시 리롤 안 함), 아니면 픽 번호·사용 횟수 불일치(409 `stale_draft_pick_index`/`stale_draft_reroll`)·한도(409 `draft_reroll_limit_reached`)를 거른 뒤 새 후보·횟수·기록을 한 트랜잭션에 저장. 새 후보는 `ServerDraftOfferGenerator.CreateRerollOfferFromSavedPicks`(기존 희귀도·장수 제한·전설 첫 선택 규칙, 리롤 번호를 시드 입력에 추가 — 리롤 0은 기존 후보와 동일). 시작·상태·선택 응답에 `DraftRerollsUsed`/`DraftRerollLimit` 추가. 공용 상수 `Domain/Draft/DraftRerollRules`(3). 마이그레이션 **`0030_draft_offer_rerolls`**(`draft_runs.draft_rerolls_used`, `draft_run_rerolls` 표; 기존 데이터 변경 없음).
- **클라이언트**: `ServerRunClient.RerollDraftOfferAsync`·DTO, `AccountSessionState.ApplyRerollDraftOfferResponse`, `DraftSceneController.RerollDraftOffer`(새 `IDraftOfferRerollHost`; 실패하면 재전송 없이 `/runs/draft-state`로 서버 상태 복구, 요청 중엔 버튼 비활성). 버튼은 `DraftOverlayPresenter.Reroll.cs`가 런타임 생성(씬에 저장 안 함; 튜토리얼·로딩·오류·덱 완성 때 숨김). 씬의 `DeckScrollHint`는 `ApplyDeckBuildingLayoutV2`가 제거 — **Editor에서 DeckBuilding 씬을 열면 변경 표시가 생기니 저장해 주세요**(자동 저장 안 함). 에디터 빌더도 힌트를 더 만들지 않음. 아이콘 `Resources/Project333/UI/DeckBuildingRerollIcon.png`(+meta, 128×128 Point·무압축), 생성기 `Tools/Art/GenerateDeckBuildingRerollIcon.ps1`(`-Force` 없이는 덮어쓰지 않음). 한국어 오류 문구 `draft_reroll_limit_reached`·`stale_draft_reroll` 추가. 드래프트 씬(`Draft_VSlice`)의 같은 이름 힌트는 그대로.
- **검증**: 서버·AiChecks·AiTrainer·GiftAdmin Release 빌드 오류 0. 격리 DB `RunIsolatedRunAuthorityChecks.ps1 -DraftRerollOnly` **9/9 그룹 PASS**(시작 0/3, 전설 후보 리롤·기록, 같은 requestId 재전송·동시 재전송 Replayed, 오래된 횟수·픽 번호·잘못된 requestId·남의 런 거부, 재개 시 후보·횟수 복구, 리롤 후보에서 선택, 같은 기대 횟수 동시 2건 중 1건만 성공, HTTP 엔드포인트 3번째 성공·4번째 409, 한도 후 선택 계속·다른 런 0/3). 전체 격리 스위트는 돌리지 않음. 격리 Unity EditMode 관련 11개 클래스 **128/128 PASS**(`C:\After333Validation\TestResults\cc1201_reroll.xml`, 새 `DeckBuildingRerollTests` 14개 포함; 검증 사본에는 이번 변경 파일만 복사). Play 화면·실기기·서버 배포 미확인.
- **운영 배포 (2026-12-12, 사용자 실행·보고)**: 릴리스 `Lightsail_20261212_004534`(매니페스트 SHA256 `838562D4…`). 재배포 안내 4번이 새 마이그레이션 때문에 멈춰 4M·5M(`CC-20261212-02`)으로 진행, 사용자가 완료를 알림. 0030 적용·엔드포인트 점검 출력은 에이전트가 직접 보지 않았다.
- **다음 행동**: 서버 배포 완료 → 새 앱 빌드·배포(리롤 버튼은 새 앱에만 있음). 서버만 먼저 올려도 구버전 앱 영향 없음, 새 앱 + 구버전 서버면 `리롤 0/3` 비활성. 커밋·배포는 사용자 결정. (예약 해제.)

## 2026-12-11 — 강화 증가량 누적 +1/+2/+3 체계 (`CC-20261211-07`)

- **사용자 결정**: 레벨별 증가량을 누적한다. 표준 유닛(마왕·용사 포함) ATK·HP Lv.1 +1, Lv.2 +2, Lv.3 +3(Lv.3 총 +6/+6). A-212·케르베로스·A-413은 Lv.1 HP+1 / Lv.2 ATK+1·HP+2 / Lv.3 ATK+1·HP+3. 광마는 Lv.1 ATK+1·HP+1 / Lv.2 ATK+1·HP+2 / Lv.3 ATK+1·HP+3. 정찰 드론은 표준(이전 체력만). 건물 11종은 HP +1/+2/+3만. 강화 가능 마법 19종은 효과 수치 +1/+2/+3(Lv.3 총 +6, 이전 +9). 기존 강화 카드는 새 수치를 자동 적용, 보상·초기화 없음, 비용 3/33/333 유지.
- **변경**: `CardLevelStatRules`(레벨별 증가표를 합산하는 방식, ScoutDrone은 체력 전용 목록에서 제외, 광마 전용 표 추가), `SpellUpgradeRules.GetLevelBonus`(0/1/3/6). 튜토리얼 고블린 강화 문구 2곳. cards.json·ScriptableObject·DB 마이그레이션·DTO 변경 없음(레벨만 저장하므로). 테스트 기대값 갱신(EditMode 80여 개 파일, AiChecks 11개 파일) + 새 테스트(광마·정찰 드론·건물 11종 표, cards.json 건물 전원 ATK 0, Level Up 버튼 두 능력치 문구가 버튼 안에 들어가는지). 문서: `AGENTS.md`, `meta_rules.md` 강화 표, `card_catalog.md` 범례·강화 칸·Lv.3 값, `conversation_decisions.md`, README·current_project_status·implementation_contract·tutorial_script_ko. `card_details.md`·`battle_rules.md`·지진/메테오/파이어월 연출 문서의 카드별 Lv.3 숫자는 "2026-12-01 체계 기록" 배너만 달았다(카드별 재작성은 후속).
- **화면 영향**: 유닛 Level Up 버튼 둘째 줄이 `공격력+1 체력+1`처럼 길어져 기존 긴 문구 규칙(7자 초과 → 글씨 24)으로 작아진다. 버튼 폭 안에 들어가는 것은 테스트로 확인.
- **검증**: 서버·AiChecks·AiTrainer Release 빌드 오류 0. AiChecks 카드별·회귀 필터 28개 중 27개 PASS(`--orc-chieftain-only`만 실패 — HEAD에서도 같은 "Later Orc missed the existing source aura"로 실패하는 기존 문제). 격리 Unity EditMode: 전체 실행(`cc1107_full.xml`)으로 영향 테스트를 찾고 수정한 뒤 관련 88개 클래스 **1223/1230 PASS**(`C:\After333Validation\TestResults\cc1107_subset2.xml`). 실패 7건 중 6건은 12-11 기준선(`cc1105_full.xml`)에서도 실패하던 기존 문제, 1건 `A212CombatPresentationTests.TwoSlotsUse…`는 오디오 볼륨 1 기대인데 검증 사본 PlayerPrefs의 저장 볼륨이 0으로 읽혀 실패(강화 수치와 무관, 사본 설정은 건드리지 않음). Play 화면·실기기·서버 배포 미확인.
- **다음 행동**: 서버와 클라이언트를 함께 배포해야 손패·보유 카드 수치가 서버 판정과 맞는다(구버전 클라이언트 강제 업데이트 화면은 보류 중). 커밋·배포는 사용자 결정. (예약 해제.)

## 2026-12-11 — 빙결 해제 뒤 Run 등 전투 동작이 계속 재생되던 버그 (`CC-20261211-06`)

- **증상(사용자 PvP vs AI)**: 상대 용사(`Hero`)가 내 프로스트를 공격했다가 반격으로 빙결됐다. 빙결이 풀린 뒤 Idle 대신 Run 애니메이션이 계속 재생됐다.
- **원인**: `TileTextView`는 빙결 동안 그때 재생 중이던 자세를 그대로 멈추고, 빙결 중 들어온 Idle/Run/피격 요청을 버리도록 설계돼 있다. 근접 공격 연출 도중(복귀 Run)에 반격 빙결이 반영되면, 공격 연출 끝의 `PlayIdleAnimation()`이 무시된다. 빙결 해제(`RefreshFrozenBodyPause`)는 Animator 속도만 되돌리므로 멈춰 있던 Run 루프가 그대로 이어졌다.
- **영향 범위**: 빙결을 거는 모든 경로(프로스트 적중·반격, 블루 드래곤 아이스브레스, 크라이오 그레네이드)와 Animator·샘플 클립을 쓰는 모든 소환물. 빙결 시작 때 Run이면 해제 뒤 Run이 계속되고, Attack·BeAttacked 같은 비반복 동작이면 마지막 프레임에서 멈춘 채로 남는다. 스턴은 몸을 멈추지 않으므로 해당하지 않는다.
- **수정**: 빙결이 자세를 붙잡은 RuntimeId(`_frozenHoldRuntimeId`)와 실제로 시작된 마지막 상태(`_lastPlayedStateName`)를 기록한다. 같은 소환물이 해제될 때 붙잡힌 상태가 평상시 자세(Idle, 방전이면 Drained)가 아니면 `ApplyPassiveAnimationState`로 되돌린다(`RestorePassivePoseAfterThaw`). Idle/Drained 루프를 붙잡고 있었다면 기존 설계대로 멈춘 프레임에서 되감지 않고 이어진다. 사망·재바인딩·교체는 각 경로가 자세를 정하므로 건드리지 않는다. 비활성·바인딩 중이면 다시 쓸 수 있을 때 복구한다.
- **테스트**: `StunFreezeVfxPresentationTests`에 `IceThawReturnsHeldCombatMotionToPassivePoseOnNativeAnimator`(Hero Run/Attack/BeAttacked, 방전 ManaCannon Attack→Drained)와 `...OnSampledClip`(Animator 비활성 Hero Run→Idle)을 추가했다. 기존 `CommonNativeClipSamplerKeepsItsFrameAndFractionalTimeThenContinues`는 Run 대신 Idle 루프로 바꿨다. 이 테스트는 Run이 해제 뒤 계속되는 이번 버그 동작을 전제했기 때문이며, 샘플러가 프레임·시간을 보존하는지 확인하는 목적은 유지된다.
- **검증**: 격리 Unity EditMode `StunFreezeVfxPresentationTests`·`StunFreezeStatusEffectTests`·`BlueDragonPresentationTests`·`BoardAnimatorControllerPlaybackTests` 86/86 PASS(`C:\After333Validation\TestResults\cc1106_thaw.xml`). 서버 소스는 변경 없음. 실제 전투 화면(Play)·실기기 미확인. (예약 해제.)

## 2026-12-10 — 일반 전투 AI 전환 강화 레벨: 플레이어 수준 비율 분배 + 5승 단위 보정 (`CC-20261210-10`)

- **사용자 결정**: 목표 평균 = 플레이어 덱의 강화 가능 카드 평균 강화 레벨 + 런 승수 5승마다 +0.125(0~4승 +0 … 30승 이상 +0.75), Lv.0~3 제한. AI 강화 가능 카드를 내림/올림 레벨로 나눠 장수 기준 평균을 목표에 맞춘다(비율 분배). 위 레벨 카드는 전투마다 무작위. 2026-12-06 규칙(65%/35% 혼합, Lv.1~3 단일 레벨) 대체.
- **변경**: `AiUpgradeLevelPolicy`에 `ResolveNormalBattleTargetAverage`·`BuildProportionalAiCardUpgradeLevels` 추가, `ResolveTargetLevel` → `ResolveGoldDungeonLevel`(골드 던전 동작 `CC-20261210-05` 그대로). `BattleSession.ConfigureServerAiUpgradeLevelsLocked`가 모드별로 호출(일반 전투는 `Random.Shared`). 정해진 표는 기존 전투 스냅샷 `AiCardUpgradeLevels`로 재접속·복구 시 유지. `AiChecks`·`AiTrainer`의 고정 레벨 `BuildAiCardUpgradeLevels` 사용은 불변. 테스트: 목표 평균 구간 경계(4/5/14/29/30/32/99승·Lv.3 상한), 비율 분배(정수 목표 전부 같은 레벨, 소수 목표 6종×시드 20개에서 내림/올림 레벨만 사용·평균 오차 2장/33 이내, 초보 0~4승 Lv.0, 시드별 분배 다양성). 문서 `battle_modes.md`, `pve_ai.md`, `pve_ai_decks.md`, `ai_training_and_extension_guide.md`, `conversation_decisions.md`.
- **검증**: 서버·AiChecks·AiTrainer Release 빌드 오류 0. 격리 Unity EditMode `AiPhaseOneOverhaulTests` 43/43 PASS(`C:\After333Validation\TestResults\cc1010_normal_level.xml`, 새 `UpgradeLevelPolicy_NormalBattleSplitsAiLevelsToMatchTargetAverage` 포함). 격리 DB 통합 검사·실제 AI 전환 전투·운영 배포 미실시.
- **다음 행동**: 서버 배포 시 적용(클라이언트 재빌드 불필요). 커밋·배포 여부 사용자 결정. (예약 해제.)

## 2026-12-10 — 커밋 정리·푸시 · 운영 배포 `Lightsail_20261210_202407` (`CC-20261210-11`)

- **커밋·푸시**: 사용자가 `git add -A`로 만든 커밋이 GitHub 100MB 제한에 걸려 거부됨(참조 0인 TMP 폰트 에셋 `Assets/Project333/Art/Fonts/NeoDunggeunmoPro-Regular.asset` 133MB, `Assets/PixelFantasy/Common/Fonts/Pribambas [by Misha Panfilov].asset` 128MB). 두 에셋(+`.meta`, `Art/Fonts.meta`)과 `Tools/Art/PixelStyle/**/__pycache__/*.pyc` 3개를 커밋에서만 빼고(파일은 PC에 유지) `.gitignore`에 추가, 커밋을 고쳐 `c3eee06e`로 푸시(`d139c0ff..c3eee06e`). 예전부터 추적 중인 `Tools/Art/__pycache__/PrepareA301LaserAudio.cpython-313.pyc` 1개는 그대로.
- **운영 배포 (`2026-12-10 20:31 KST`, 사용자 실행)**: 릴리스 `Lightsail_20261210_202407`(BuildId `20261210T112407905Z-e45a2db4…`, 매니페스트 SHA256 `6880D16A…`, 커밋 `c3eee06e`). 배포 확인 스크립트가 새 마이그레이션 때문에 정지 → 서버 `diff -rq`로 기존 0001~0028 변경 없음·`0029_account_nicknames.sql`만 추가 확인 → 운영 DB 백업 → 설치·`current` 교체·재시작.
- **확인**: journal — `0029_account_nicknames` 적용, cards.json 검증 통과, PvE 고정 덱 42개, 신경망 Gen 29 로드, 미완료 전투 0건 취소, Production 대기. `TestServerEndpoint.ps1`(https://api.after333.com) — health/server status/db Ok, cards=118, client required `0.1.0-dev`, WSS `/battle` 연결 성공.
- **영향·다음 행동**: 0029로 닉네임 미설정 기존 계정 이름이 `모험가`로 바뀌었다(백업으로만 되돌림). 닉네임 창이 든 새 클라이언트 배포 후 `PROJECT333_REQUIRE_NICKNAME=true`를 넣고 재시작(사용자 결정). 원복 시 `Lightsail_20261209_174501`로 링크 교체 가능(0029 변경은 DB에 남음).

## 2026-12-10 — 골드 던전 AI 강화 레벨을 플레이어 덱 강화 수준에 맞춤 (`CC-20261210-05`)

- **사용자 결정**: 골드 던전 AI의 강화 가능 카드는 Lv.1 고정 대신 플레이어 덱의 강화 가능 카드 평균 강화 레벨을 **내림**한 값(Lv.0~3)을 쓴다. AI는 플레이어 평균보다 높지 않고, 강화하지 않은 플레이어는 Lv.0 AI를 만난다(초보자 체감 보호). 런 승수 미반영. 일반 전투의 20초 AI 전환은 기존 Lv.1~3 유동 규칙 유지, 사용자가 별도 방식으로 개편 예정.
- **변경**: `AiUpgradeLevelPolicy.ResolveTargetLevel`의 골드 던전 분기(`GoldDungeonLevel` 상수 → `GoldDungeonMinLevel = 0`). 서버 `BattleSession.ConfigureServerAiUpgradeLevelsLocked`는 이미 플레이어 덱·카드별 강화 레벨을 넘기고 있어 변경 없음. 테스트 `AiPhaseOneOverhaulTests.UpgradeLevelPolicy_GoldDungeonFloorsPlayerDeckAverage_…`(Lv.0/1/2/3·혼합 덱 0.52→0, 1.55→1, 2.52→2·런 승수 무시·Lv.0 시 AI 강화 없음). 문서 `battle_modes.md`, `pve_ai.md`, `pve_ai_decks.md`, `ai_training_and_extension_guide.md`, `conversation_decisions.md`.
- **검증**: 서버 Release 빌드 오류 0. 격리 Unity EditMode `AiPhaseOneOverhaulTests` 43/43 PASS(`C:\After333Validation\TestResults\cc1005_gold_level.xml`). 격리 DB 통합 검사·실제 골드 던전 전투·운영 배포는 미실시.
- **다음 행동**: 서버 배포 시 적용(클라이언트 재빌드 불필요). 커밋·배포 여부 사용자 결정. 일반 전투 AI 레벨 방식은 사용자 결정 대기. (예약 해제.)

## 2026-12-11 — 상대 카드 표시 시점 분리 · 소환 위치 금색 테두리 · PvP 턴 타이머 보정 (`CC-20261211-05`)

- **결정(사용자)**: 소환물은 자기 카드 공개가 나타나기 시작하고 그림이 읽히는 즉시(추가 대기 없음, 그림 대기 최대 3초), 마법은 공개 1초 뒤. 공개 3초/대기 2초 유지, 앞 공개를 끊지 않음, 공개는 효과 중에도 계속(휴대폰 확인 후 재결정). 트랩 공개 대기 없음, 내 카드는 공개 없음. 금색 테두리(전투기록 터치와 같음, 2초·2번 깜빡임)를 상대 쪽 새 소환물(상대 소환·효과로 생긴 것)이 실제로 나타날 때 켬. 내 소환물에는 켜지 않음(최종 사용자 결정). 켜지 않음: 첫 상태·재접속 복구·마스터·이동/교환·제자리 부활·변신·나타나기 전 사망. 여러 개는 동시에. 튜토리얼도 같게. PvP는 서버 대략 보정(방법 B), 서버 AI 전투의 긴 마법 약 1초 차이는 받아들임.
- **클라이언트**: `BattleBootstrapper`(`_opponentPlayedSummonLeadSeconds`=0, `_opponentPlayedSpellLeadSeconds`=1, `ResolveOpponentPlayedCardLeadSeconds`, `HasOpponentRevealLeadElapsed(ticket, lead)`), `OpponentPlayedCardRevealRules.HasBoardCardPlay`, `OnlineBattleConnectionTester`(공개 대기 무제한 → 그림 대기 최대 3초, 첫 화면·재접속은 테두리 억제), `TileTextView`(테두리 2초·sin² 2회, `QueueSummonLocatePulse` — 그려지는 순간 재생), 새 `SummonLocatePulseObserver`(RuntimeId 비교), `BattleScreenPresenter`.
- **서버(미배포)**: `BattleSessions/PvpPresentationBacklog.cs` 새로 추가, `BattleSession`의 PvP 행동마다 누적, 턴 종료·시간 초과 때 다음 마감에 더함(최대 10초). 서버 AI 전투는 변화 없음. 검사 `AiChecks --pvp-presentation-delay-only` 4/4, 기존 `--turn-timeout-delivery-only` 16/16 통과. 운영 반영은 서버 배포 후.
- **튜토리얼**: 안내 강조는 밝은 초록 테두리가 계속 은은하게 빛나는 방식이라 금색 2번 깜빡임과 구분된다. 실제 화면 겹침은 휴대폰에서 확인 필요.
- **검증(격리 사본)**: 전체 EditMode 4771개 중 4741 통과. 새·수정 테스트 5개(`SummonLocatePulseTests` 3, 상대 카드 시점, 칸 로딩+테두리) 통과. 실패 30개 = 기존 27개(변경 전 카드 파일로도 실패) + 전체 실행 순서에서만 실패하는 2개(단독 재실행 통과) + A212 효과음 시간 0.697초(<0.7초, 단독 재실행 통과). A212 TwoSlots는 검증 사본 PlayerPrefs의 마스터·효과·음악 볼륨이 0으로 저장돼서 실패(전체 실행 중 오디오 테스트가 남김; 값 삭제 후 9/9 통과, 사용자 설정 무관). 실기기·실제 PvP 미확인, 커밋 안 함, 서버 미배포.

## 2026-12-11 — 상대 카드 공개 먼저, 안 읽힌 유닛은 그리지 않음 (`CC-20261211-04`)

- **결정(사용자 정정)**: 아직 그림이 다 읽히지 않은 소환물을 카드 그림으로 대신 보여 주지 않는다. 다 읽힌 뒤 보여 준다. 상대가 카드를 내면 하스스톤처럼 중앙 카드 공개를 먼저 보여 주고 잠시 뒤 소환·마법을 진행한다.
- **변경**: `TileTextView` — Play에서 그림이 준비 안 된 유닛은 몸체·HP/공격력 막대·상태 표시를 모두 숨기고(`IsHiddenUntilBoardVisualLoads`), 로드 완료 시 `Refresh()`로 함께 나타남. `OnlineBattleConnectionTester.ProcessPresentationQueue` — 상대 `CardPlayed`/`SpellCast` 묶음은 먼저 공개를 시작하고(`TryBeginOpponentCardRevealLead`), 그 카드 공개가 `_opponentPlayedCardLeadSeconds`(0.7초, `BattleBootstrapper`) 동안 보이고 + 소환 유닛 그림이 준비될 때까지(최대 8초) 결과(StateView·이펙트)를 보류. 앞선 공개가 남아 있으면 자기 차례 공개 기준으로 잰다(공개 번호표). 이벤트 재생 때 같은 공개를 다시 넣지 않음. 서버 AI·PvP 공통. 서버 AI는 대기를 연출 시간에 합산해 카드 사용 최소 3초 간격 유지. 이전의 "서버 AI 소환은 카드 공개 전에 표시"(`pve_ai.md`) 폐기.
- **영향**: PvP는 상대 카드마다 화면 반영이 최대 약 0.7초 늦어진다(서버 턴 타이머 연출 보정에는 미반영 — 서버 미수정). 서버 AI 턴은 3초 간격 안이라 거의 변화 없음.
- **검증(격리 사본)**: 전체 EditMode 4768개 실행 → 이번 변경 원인 실패는 실제 카드로 Play 전장을 만들고 첫 프레임에 유닛이 그려져 있다고 가정한 연출 테스트 14개(Counterattack·IronDomeVfx·ManaShield/PlasmaShield 연출·OccupantStatIncrease)와 새 테스트의 시간 측정 1개. 테스트가 그림을 미리 읽도록(`CatalogWithBoardVisualsLoaded`) 고치고 시간은 게임과 같은 `Time.unscaledTime`으로 재도록 고쳐 관련 18개 클래스 재실행 240개 중 235 통과, 남은 실패 4개는 변경 전에도 실패(SpellCardUse 2·SpellPower 2). A212 실패 1개는 검증 사본 PlayerPrefs의 마스터/효과음 볼륨이 0으로 남아 있던 탓(다른 오디오 테스트가 남긴 값; 검증 사본 값만 지우고 재실행 9/9 통과, 사용자 설정 무관). 실기기·실제 PvP/서버 AI 화면 미확인, 커밋 안 함.

## 2026-12-11 — 카드 전장 그림 분리: 첫 진입 지연 제거 (`CC-20261211-03`)

- **결정(사용자)**: 구조 변경 진행, 전투는 "1번" — 아직 안 읽힌 유닛은 멈추지 않고 카드 그림을 잠시 보여 준 뒤 애니메이션으로 전환(상대 카드는 공개 연출 동안 백그라운드 로드). 전투 시작 때 전체 미리 로드는 쓰지 않음.
- **변경**: 카드 에셋 72개의 그림 직접 참조를 비우고 `Resources/Project333/BoardVisuals/<CardId>.asset` 72개로 이동(그림 원본·GUID 불변). 새 `CardBoardVisualAsset`·`CardBoardVisualLibrary`, `CardDefinitionAsset`(즉시 로드 접근자 유지 + `TryGetLoadedBoardVisuals`), `TileTextView`(백그라운드 로드·카드 그림 대체), 미리 로드(마스터·내 손패·상대 공개 카드), 에디터 `Project333CardBoardVisualTools.cs`(Inspector Board Visual 칸, 이동 메뉴). 기존 생성 도구·`Tools/Art` 스크립트는 공개 API로 자동 호환. 테스트 14개는 카드 속성으로 읽도록, Play 연출 테스트 3개는 그림 미리 로드 헬퍼 사용. 문서: AGENTS 소환물 규칙, `unit_animation_authoring.md`, `card_authoring_checklist.md`, `conversation_decisions.md`.
- **효과(격리 사본 Editor, Unity 로드 시간)**: 첫 드래프트 진입 3.48초 → 0.44초, 덱 빌딩·보유 카드 0.37~0.46초. 전투 밖에서 유닛 시트 0장 상주(이전 327장). 전투 씬은 1.25초 — 전투 씬 안 남은 오브젝트가 유닛 6종 시트를 직접 참조(사용자 씬, 미수정).
- **검증**: 전체 EditMode 4766개 실행 → 변경 원인 실패 6개 수정 후 재실행 통과. 남은 27개는 변경 전 카드 파일로도 똑같이 실패(기존). 새 테스트 8개 통과. 실기기·실제 전투 화면 미확인, 커밋 안 함. 사용자 Editor가 열린 상태에서 파일을 바꿨으므로 Editor 포커스 시 다시 가져오기가 일어난다.

## 2026-12-11 — 카드 카탈로그 상주: 씬 이동마다 유닛 애니메이션 전체 재로딩 제거 (`CC-20261211-02`)

- **원인(측정으로 확인)**: 카드 에셋마다 전장 스프라이트·Animator가 직접 연결돼 있어, 카드 카탈로그(`StarterTenCardCatalog`)를 참조하는 씬(드래프트·덱 빌딩·보유 카드·전투·튜토리얼)은 들어갈 때 카드 118장 + Animator 71개 + 유닛·건물 시트 약 330장(에디터 기준 약 250MB)을 읽는다. 시작 화면·상점은 카탈로그를 참조하지 않아 Unity의 미사용 자산 정리가 이 묶음을 매번 비우고, 다음 진입 때 다시 읽었다(Unity 로그 "Integration of assets" 1.3~4.0초). 카탈로그 참조를 뺀 드래프트 사본은 0.34초에 열려 원인을 확정했다.
- **수정**: `Presentation/Cards/CardCatalogResidency.cs` — 카탈로그를 처음 쓰는 씬의 Awake에서 정적 참조로 보관(드래프트·보유 카드·전투·튜토리얼 컨트롤러). 이후 시작 화면·상점을 거쳐도 해제되지 않는다. 최대 메모리는 늘지 않는다(전투가 이미 전체 카탈로그를 읽음). 카드 데이터·씬 파일은 바꾸지 않았다.
- **효과(격리 사본 Editor, Unity 로드 로그 기준)**: 시작→드래프트 첫 진입 2.3초(최초 1회는 그대로), 이후 드래프트·덱 빌딩 0.32초, 보유 카드 0.40초(이전 1.3~5.3초), 전투 1.1초.
- **남은 선택지(미진행)**: 첫 진입까지 줄이려면 카드 에셋이 애니메이션을 직접 참조하지 않고 전투·보유 카드 상세에서 필요할 때만 불러오도록 바꿔야 한다(카드 에셋 118개·생성 도구 변경, 사용자 결정 필요).
- **검증**: 관련 EditMode 14개 클래스 170개 중 168 PASS(`cc1102_residency.xml`, 새 `CardCatalogResidencyTests` 포함). 실패 2건 `TutorialCombatBattleTests`(피해 23 기대/13, 건물 이동 토스트)는 이번 변경을 뺀 상태에서도 똑같이 실패하는 기존 문제. 측정용 임시 코드·씬 사본은 검증 사본에서 제거했다. 실기기 시간 미측정, 커밋 없음.

## 2026-12-11 — 씬 이동 속도: 드래프트 사전 대기 제거 · 덱 빌딩 요청 병렬화 · 측정 (`CC-20261211-01`)

- **수정**: (1) 시작 화면→드래프트의 `/me` 사전 대기(`LoadSceneAfterRunRefreshAsync`, 12-10 추가)를 제거해 예전처럼 즉시 이동. (2) 덱 빌딩 진입 시 시작 화면 정보가 '드래프트 중'이면 덱 빌딩 상태 요청을 바로 보내고 `/me`는 동시에(기다리지 않고) 갱신 — 카드가 나오기까지 요청 1회분 단축(`DraftSceneController.Start`).
- **측정(격리 사본 Editor Play, 서버 요청은 닫힌 포트로 즉시 실패시켜 로딩만 측정)**: 시작·상점·드래프트·덱 빌딩 씬 로딩 약 0.33~0.4초(첫 시작 0.6초), 보유 카드 2.0~5.3초(코드 실행 전 자산 로딩만 2.3초; Awake·OnEnable은 50ms 미만), 전투 1.2~1.3초. 보유 카드·드래프트·덱 빌딩은 카드 카탈로그를 통해 유닛 애니메이션 시트 포함 약 850개 파일(38MB)을 참조. 보유 카드·상점·전투 씬과 컨트롤러는 12-06 이후 바뀌지 않았고, 유닛·건물 PNG는 11-08 158개(30MB) → 현재 365개(36MB)로 늘었다. 전투는 NotoSansKR-Regular SDF(36.8MB, 7월부터) 등 96MB 참조.
- **네트워크**: 시작 화면 복귀 시 버튼 활성화까지 순차 요청 5개(`/server/status` 2회 — 7월부터 중복, `/me`, 재접속, 골드 던전 상태). 약관·닉네임 확인은 앱 실행당 1회.
- **검증**: 관련 EditMode 11개 클래스 119/119 PASS(`cc0411_transitions.xml`). 측정용 임시 테스트·계측 코드는 검증 사본에서 제거했다. **사고**: 검증 사본과 실제 프로젝트의 회사·제품 이름이 같아 Editor PlayerPrefs를 공유했고, 측정 테스트가 서버 주소 재정의를 `http://127.0.0.1:9`로 남겨 사용자 Editor 접속이 실패했다 → 사용자 레지스트리 값을 원래 쓰던 `https://api.after333.com`으로 복구, 검증 사본 `productName`을 `After333Validation`으로 분리. (Editor에서는 시작 씬만 인스펙터 주소가 운영이고 나머지 씬은 `127.0.0.1:7333`이라 이 재정의 값에 의존한다.) 실기기 시간 미측정, 커밋 없음.

## 2026-12-10 — 덱 빌딩 화면 개선 · 씬 진입 로딩 가림막 (`CC-20261210-04`)

- **요청(사용자)**: 덱 빌딩 추천 1·2·5·6·8·9·10 진행. 2번은 모든 씬, 6번은 강화 레벨만 카드 아래 별로(BottomRule·DeckBuildingFooter 제거, 안내 문구는 헤더로), 9번은 전부 NeoDunggeunmo.
- **1 한국어·오류**: 오버레이 제목 `전설 카드 1장을 고르세요`/`카드 1장을 고르세요`, 헤더 줄 안내 문구, `현재 덱 (N/33)`, 빈 덱·오류 제목 한국어. 서버 오류는 `AccountErrorMessages`(`AccountErrorContext.DeckBuilding`, 드래프트 코드 매핑)로만 표시하고 원문(`ex.Message`)은 화면에 내지 않음.
- **2 로딩 가림(최종, 사용자 정정 2026-12-10)**: "불러오는 중" 화면은 모두 없앴다(공용 `SceneLoadingCover` 삭제 — 상점·보유 카드·서버 AI 전투·드래프트 씬). 목적은 개발용 화면을 안 보이게 하는 것뿐: 드래프트 씬은 시작 화면 이미지에 머문 채 `/me`를 다시 받은 뒤 이동(`GameStartSceneController.LoadSceneAfterRunRefreshAsync`, 실패해도 이동), 덱 빌딩은 서버 응답 전까지 글자 없는 빈 덱 빌딩 틀(`ShowLoading`: 제목·안내·덱 수·요약·빈 덱 문구 숨김)로 뒤 개발용 패널을 가린다. 검증: 관련 EditMode 14개 클래스 206개 중 205 PASS(`cc0410_nocover.xml`); 실패 1건 `MeteorActualBattleSceneTests.AuthoredTileCanvases…`는 Play 모드 진입 후 BoardPresenter를 찾지 못한 것으로, 제거한 코드(서버 AI 연결 시점)는 이 테스트에서 실행되지 않는다(이전 실행 범위 밖이라 기존 실패 여부는 미확인).
- **5 덱 요약**: 덱 패널 제목 아래 `유닛·건물·마법`, `판타지·무림·과학·중립`, 총 비용 곡선(0~6, 7+) 막대. 목록 영역을 그만큼 줄임. 런타임 생성(씬 저장 안 함).
- **6 강화 별**: 제시 카드 아래 중앙에 강화 레벨만큼 별(Lv.0 없음, 최대 3). 강화 불가 카드는 없음. 별은 코드로 그린 16×16 픽셀 별(새 이미지 없음), 런타임 생성. `BottomRule`·`DeckBuildingFooter`는 `ApplyDeckBuildingLayoutV2`가 제거.
- **8 정렬**: `DraftDeckListFormatter` 낮은 총 비용부터(덱 빌딩·드래프트·보유 카드 현재 덱 목록 공통).
- **9 글꼴**: 덱 빌딩 씬의 모든 Text를 NeoDunggeunmo로(카드 ATK/HP 숫자 포함). `DraftSceneController`·매칭 오버레이의 PC 글꼴 생성은 NeoDunggeunmo로 대체(드래프트 씬의 런타임 생성 글자도 같이 바뀜). 레이아웃 도구(`Project333DeckBuildingVisualBuilder`)도 Noto→NeoDunggeunmo, 하단 띠·문구 생성 제거.
- **10 포기**: 설정 메뉴 `포기`를 덱 빌딩 씬에서도 표시(서버는 drafting 런 포기를 이미 허용). 포기 성공 시 덱 빌딩 화면을 닫고 보상 상자 흐름(정렬 3350)으로.
- **씬 파일**: `ApplyDeckBuildingLayoutV2`는 Play에서 매번, 편집 모드에서는 씬을 열 때(OnValidate→delayCall) 적용하고 실제로 바뀐 경우에만 dirty 표시(자동 저장 없음). 사용자가 Unity에서 덱 빌딩 씬을 열어 저장하면 제거·글꼴 변경과 내장 PC 글꼴 사본 정리가 파일에 반영된다.
- **검증**: 격리 Unity EditMode 28개 클래스 348개 중 344 PASS → 실패 4건 중 3건은 덱 목록 정렬 테스트 데이터(높은 비용 우선 가정)를 새 순서에 맞게 고친 뒤 재실행 46/46 PASS(`cc0410_list.xml`, 새 `DeckBuildingImprovementTests` 포함). 남은 1건 `OwnedCardsPresentationTests.NuclearDetail…`(기대 `전력 13`)은 12-02 뉴클리어 비용 변경(13→15) 후 갱신되지 않은 기존 테스트라 사용자 승인으로 기대값을 `전력 15`로 고쳤고 해당 클래스 40/40 PASS(`cc0410_nuclear.xml`). 서버 변경 없음. Play 화면·실기기·씬 저장 결과는 미확인.

## 2026-12-10 — 계정 전환 후 이전 계정 런 전적이 드래프트에 보이는 버그 (`CC-20261210-03`)

- **증상(사용자 휴대폰)**: B계정(5승 2패 런)에서 로그아웃 → A계정 로그인 → 드래프트 씬에 "5 Wins 2 Losses" 표시 → 포기 후 1승 3패.
- **원인**: 드래프트/덱빌딩 씬이 그리는 전적·덱·런ID는 정적 `DraftRunSessionState`에 있는데, 로그아웃·Google 로그인 때 초기화되지 않았다(`AccountSessionState`는 초기화됨). 드래프트 진입 시 ① 첫 그리기에서 `ReconcileLocalRunRecordFromAccountState`가 로컬 런ID(B)와 서버 런ID(A)가 달라 반영을 건너뛰었고, ② `/me` 후 `IsServerRunRecordBehindLocal`이 A의 서버 전적(1승)을 B의 로컬 전적(5승 2패)보다 "뒤처졌다"고 보고 "서버 결과 동기화 대기"로 B 전적을 계속 표시했다.
- **포기 대상 확인**: 클라이언트는 `AccountSessionState.ActiveRunId`(A의 `/me` 결과)를 보냈고, 서버 `RunStartService.AbandonRunAsync`는 `draft_runs.id = @runId and account_id = @accountId`로 잠그고 갱신하므로 다른 계정 런은 바꿀 수 없다(없으면 `run_not_found`). 1승 3패는 A계정 런에 포기가 적용된 결과다. B 런은 변경되지 않았다. 서버 수정 없음.
- **수정**: `DraftRunSessionState`에 소유 계정(`OwnerAccountId`)과 `EnsureAccountScope(accountId)`를 추가했다. 다른 계정이거나 로그아웃 상태가 되면 로컬 런 상태를 폐기한다. `ResetSessionState`는 소유자도 지운다. 호출 위치: 드래프트 씬 Awake, Google 수동/자동 로그인 직후, 시작 화면 전투 재접속·런 시작 직전. 로그아웃·계정 삭제·서버 주소 변경 시에는 `ResetSessionState`를 부른다. 추가 방어: 드래프트 `/me` 동기화에서 로컬 런ID가 서버 활성 런ID와 다르면 로컬 기록을 버린 뒤 비교한다(`ShouldDiscardLocalRunRecord`). 수정 파일: `DraftRunSessionState.cs`, `DraftSceneController.cs`, `GameStartSceneController.cs`, `GameStartSceneController.Legal.cs`, 새 `Tests/EditMode/AccountSwitchRunStateTests.cs`(+`.meta`).
- **검증**: 격리 Unity EditMode 14개 클래스 **152/152 PASS**(`C:\After333Validation\TestResults\cc0310_account_switch.xml`, 새 `AccountSwitchRunStateTests` 6개 포함). `git diff --check` 이상 없음. 클라이언트 전용이라 서버 빌드는 하지 않았다. Play 화면·실기기 계정 전환 재현은 미확인. 커밋·배포 없음.
- **다음 행동**: 사용자가 클라이언트를 재빌드해 휴대폰에서 B→A 전환 시 A 전적만 보이는지 확인. (예약 해제.)

## 2026-12-10 — 시작 화면 프로필 창 · 미사용 TMP 폰트 Resources 밖으로 (`CC-20261210-02`)

- **요청(사용자)**: 시작 화면 추천 1·2번 진행. 계정 패널을 누르면 프로필 창, 플레이어 코드 오른쪽 복사 아이콘을 누르면 코드 복사.
- **1. 빌드 용량**: 참조 0인 TMP 폰트 에셋 `NeoDunggeunmoPro-Regular.asset`(139.6MB, 8192×8192 정적 아틀라스, 미커밋 사용자 파일)을 `Resources/Project333/UI/` → `Assets/Project333/Art/Fonts/`로 `.meta`와 함께 이동(GUID 유지, 삭제 아님). Resources 파일은 참조와 무관하게 빌드에 포함되므로 APK에서 빠진다. 화면 글꼴은 같은 폴더의 `.ttf`(`NoticeTheme.Font`)라 영향 없음.
- **2. 프로필 창**: `Presentation/AccountProfileView.cs`(런타임 생성 전용·씬 저장 변화 없음, 정렬 29992) — 닉네임, `#플레이어 코드` + 오른쪽 복사 아이콘(코드로 그린 16×16 픽셀 아이콘, 새 이미지 없음), 현재 런, 안내/`플레이어 코드를 복사했습니다.`. X·바깥 탭·Android 뒤로가기(선물함 다음 순서)로 닫힘. `GameStartSceneController.Profile.cs`: 계정 패널을 런타임에 버튼으로 만들고, 로그인·약관·닉네임이 끝난 뒤에만 열림, 로그아웃 등에서 자동 닫힘. 코드가 아직 없으면 `확인 중`·복사 아이콘 숨김. 복사 값은 화면 표기 그대로 `#ABCD2345`(선물 도구는 `#` 있어도 검색).
- **검증**: 격리 Unity EditMode 14개 클래스 151/151 PASS(`C:\After333Validation\TestResults\cc0210_profile.xml`, 새 `GameStartProfileTests` 5개). 첫 실행에서 `GameStartNicknameTests.Submit_RejectedByServer…` 1건이 실패 — 테스트가 컨트롤러를 추가할 때 예약되는 편집 모드 전용 씬 갱신(`EditorApplication.delayCall`)이 닉네임 창을 숨겨 오류 문구가 초기화된 것(Play·실기기 경로 아님). 두 비동기 테스트가 그 갱신을 먼저 흘려보내도록 고친 뒤 통과. Play 화면·실기기 클립보드·APK 크기 실측은 미확인. 서버 변경 없음.

## 2026-12-10 — 닉네임 필수 · 고유 플레이어 코드 (`CC-20261210-01`)

- **요청·결정(사용자)**: 첫 로그인 직후(기존 유저도 전부) 닉네임을 정해야 게임 시작. 중복 허용 + 닉네임과 별도인 고유 플레이어 코드, 2~10자 한글·영문·숫자, 30일에 한 번 무료 변경, 서버 차단은 새 앱 배포 후 켬, 표시는 시작 화면 계정 패널·로그인 완료 문구·설정 메뉴까지(전투 화면 상대 닉네임은 2차).
- **서버**: `0029_account_nicknames.sql`(`nickname_set_at`·`nickname_changed_at`·`player_code` unique+자동 발급 함수, 기존 계정 코드 발급, 미설정 계정 `display_name`→`모험가`로 예전 Google 이름 제거). 새 Google 계정도 `모험가`로 생성. `GET /account/profile`, `POST /account/nickname`(오류 `invalid_nickname`/`nickname_not_allowed`/`nickname_unchanged`/`nickname_change_cooldown`/`nickname_required`, 감사 `account.nickname.changed`). `PROJECT333_REQUIRE_NICKNAME=true`면 `/runs/start`·`/ai-challenge/start` 거부(기본 꺼짐). 선물 도구 플레이어 코드 검색·표시. 규칙은 공용 `NicknameRules.cs`(서버 링크).
- **앱**: `NicknameSetupView`(필수/변경 모드, 규칙 즉시 검사, 한 번 더 확인, 추천 닉네임, 키보드 위로 이동), `GameStartSceneController.Nickname.cs`(프로필 확인·메뉴 차단·저장·설정 변경 30일 안내), 계정 패널 `닉네임 #CODE`, 설정 메뉴 `닉네임 변경`(시작 화면 버튼 5개면 높이 62·간격 12), 오류 문구. 처리방침 웹 문구에 닉네임·플레이어 코드 추가(아직 게시 전이라 버전 유지).
- **기존 테스트 수정**: `ClientBuildSettingsLabelTests`가 메뉴 버튼 5개를 가정했다(CC-20261209-02 계정 삭제 버튼 추가 때부터 불일치). 실제 장면별 버튼 조합(전투/드래프트/시작 화면 5개)으로 빌드 표시와 겹치지 않는지 검사하도록 바꿨다.
- **검증**: 서버·선물 도구 빌드 오류 0. 격리 DB `-AccountNicknameOnly` 7개 그룹 PASS. 기존 계정이 있는 임시 DB에 0001~0029 적용 확인(실명→`모험가`, 탈퇴 유지, 코드 유일·형식, 새 행 자동 발급). 격리 Unity EditMode(`C:\After333Validation`) 14개 클래스 167/167 PASS(`TestResults/cc0210_nickname.xml`, 새 `NicknameRulesTests` 27·`GameStartNicknameTests` 8 포함). 전체 격리 DB 회귀 143 checks + 서버 재시작 복구 PASS. 실제 Google 로그인·실기기·Play 화면·운영 배포 미확인.
- **다음**: 서버 배포(마이그레이션 0029 자동 적용) → 사용자 Unity에서 GameStart 씬 저장(닉네임 창·설정 버튼 생성) → 앱 빌드·배포 → 그 뒤 `PROJECT333_REQUIRE_NICKNAME=true`. 처리방침 문구를 고쳤으므로 웹 게시는 이 버전으로.

## 2026-12-09 — 랜덤 머신 롱프레스 `생산` 툴팁 (`CC-20261209-07`)

- **요청**: 랜덤 머신 롱프레스 창 특수효과 툴팁에 `생산` 표시, 같은 누락이 있는 다른 생산 카드도 수정.
- **원인**: `OccupantSpecialEffectTooltipCatalog`는 `turnStartResourceGain`이 있을 때만 `생산`을 붙인다. 랜덤 머신은 마나/기/전력 무작위 획득을 `RandomMachineRules`/`TurnStartService` 스크립트로 처리해 그 필드가 비어 있다.
- **대조**: `cards.json`에서 효과 문구에 `생산`이 있는 10종(만년설삼·폐관수련·상단·객잔·원자력 발전소·금광 채굴꾼·마나의 샘·마나 위버·초소형 발전기·랜덤 머신) 중 누락은 랜덤 머신뿐. 폐관수련은 기존 전용 연결, 나머지는 `turnStartResourceGain`으로 이미 표시.
- **수정**: `OccupantSpecialEffectTooltipCatalog.Build`에서 랜덤 머신 건물이면 `생산` 추가(전장 롱프레스 `TileTextView`와 손패·덱 미리보기 `DeckCardPreviewOverlay` 모두 이 경로). 테스트 `RandomMachineTests.LongPressTooltip_ShowsProductionForRandomMachineAndEveryProductionCard`(효과 문구에 `생산`이 있는 모든 카드가 `생산`을 정확히 1번 표시). 문서 `card_details.md`(랜덤 머신 툴팁 행), `card_authoring_checklist.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, 바꾼 2개 파일 복사) `RandomMachineTests`·`OccupantSpecialEffectTooltipCatalogTests`·`CardPreviewDetailsTests`·`ClosedDoorTrainingTests` 55/55 PASS(`TestResults/randommachine_production.xml`, 새 테스트 포함). 서버 컴파일 오류 0. Play 화면 롱프레스·실기기 미확인.

## 2026-12-09 — 온라인 드로우 연출이 다른 연출을 기다리지 않고 즉시 재생 (`CC-20261209-06`)

- **증상(사용자 보고)**: 레드 드래곤과 개방 분타를 둔 채 턴 종료 시 개방 분타 드로우 효과음은 바로 나오지만, 드로우 카드 비행 연출은 레드 드래곤 불태우기 애니메이션이 끝난 뒤에 재생됨.
- **원인**: 온라인 표시 큐(`OnlineBattleConnectionTester.ProcessPresentationQueue`)는 BattleEvents 묶음의 연출 시간만큼 기다린 뒤 다음 StateView를 적용한다. 드로우 효과음은 `QueueCardDrawSounds`로 즉시 재생되지만, 카드 비행(`HandPresenter.PlanCardDraws`)은 새 손패가 Present될 때만 시작되므로 같은 묶음의 보드 연출(레드 드래곤 등)이 끝날 때까지 밀렸다. 턴 시작 드로우 등 다른 드로우도 같은 경로였다.
- **수정**: BattleEvents 묶음에 내 `CardDrawn`이 있으면 `BattleBootstrapper.IsOnlineDrawHandPreviewPending`을 켠다. 큐가 바로 다음에 대기 중인 StateView에서 **손패·내 덱만** 먼저 표시한다(`BattleScreenPresenter.PresentPlayerHandPreview`, `OnlineBattleConnectionTester.TryPresentFollowingDrawHandPreview`). 보드·자원·상대 상태와 `_currentProjectedBattleState`는 기존대로 연출 뒤에 적용된다. 바로 다음 메시지가 StateView일 때만 사용해 이후 이벤트 묶음 결과가 미리 새지 않게 했다. 멀리건 전후에는 미리보기를 하지 않는다. StateView가 연출 도중 도착하면 프레임마다 확인해 그때 시작한다. 그 외에는 기존 `WaitForSecondsRealtime` 대기를 유지한다. 나중의 전체 Present는 같은 카드를 이미 아는 카드로 보고 다시 날리지 않는다. 로컬 게이트웨이 경로는 원래 즉시 Present하므로 변경 없다.
- **테스트**: `HandDrawPresentationTests.OnlineDrawStartsFromFollowingStateHandWithoutWaitingForBoardAnimations` 추가(다음 StateView 없음/이벤트 묶음이면 미리보기 안 함, StateView면 즉시 비행 시작, StateView는 큐에 남고 투영 상태 불변, 전체 Present 때 재생 반복 없음).
- **검증**: 격리 Unity EditMode `HandDrawPresentationTests`·`MeteorOnlineQueueTests`·`AiActionPacingTests`·`TutorialOnlineSessionIsolationTests`·`RedDragonEndTurnFlamesPresentationTests` 67/67 PASS(`C:\After333Validation\TestResults\cc06_draw_preview.xml`). 서버 소스는 변경 없음. 실제 온라인 전투 화면(Play)·실기기 미확인. (예약 해제.)

## 2026-12-10 — 광역 카드 대비 분산 배치 롤백 · AI 작업 ID 재번호 (`CC-20261210-09`)

- **요청**: `CC-20261210-07`의 "광역 카드(백린 수류탄·생화학 폭탄·빙결 수류탄 등)에 대비해, 인접 이득이 없으면 멀리 떨어뜨려 배치" 개선을 롤백. AI가 그렇게까지 행동하지 않는 편이 좋다는 사용자 판단.
- **변경**: 스위치 `SpreadAgainstAreaCards`, 평가 `AreaClusterPenalty`(광역 모양별 초과 가치 감점), 생성기의 먼 빈 타일 소환 후보(`OfferSpreadPlacementTiles`)를 코드에서 제거하고 기존 `PublicAoESpreadPenalty`로 되돌렸다. 같은 작업의 **상대 관통 인식(`AccountForEnemyPiercing`)은 유지**. 벤치마크 `--arm spread`, `--placement-spread-only`의 분산 장면, EditMode `AreaCardSpread_...` 테스트도 제거.
- **작업 ID 재번호**: 다른 세션이 같은 날 `CC-20261210-01~05`를 닉네임·프로필·계정 전환·덱 빌딩·골드 던전 작업에 써서, 이 세션의 AI 작업을 겹치지 않게 바꿨다 — 생산 소환물 안전 배치 `CC-20261210-01` → **`-06`**, 관통 인식·분산 배치 `-02` → **`-07`**, 생산 소환물 보호 우선순위 `-03` → **`-08`**(PROGRESS·인계·`pve_ai.md`·대화 결정·코드 주석의 이 세션 부분만 수정, 다른 세션 기록은 그대로).
- **검증**: .NET 8 Release `PvpServer`·`AiChecks`·`AiTrainer` 오류 0. AiChecks 회귀 8종 PASS(관통 장면 그대로: 마스터가 (3,1)로 이동). 격리 EditMode AI·`SkyBattleshipTests`·`PowerSatelliteTests` **440/440 PASS**(`TestResults/cc1004_ai.xml`). `git diff --check` 경고 0. 롤백이라 공정 측정은 다시 하지 않았다(스위치를 끈 기존 동작과 같음).
- **다음 행동**: AI 개선 `CC-20261209-05~08`, `CC-20261210-06~09` 커밋·배포 여부 사용자 결정. (예약 없음.)

## 2026-12-10 — AI 생산 소환물 보호 우선순위: 생산량·필요 자원·체력, 원자력 발전소 상황 판단 (`CC-20261210-08`)

- **요청(사용자 실전 제보)**: AI 마스터가 객잔(기 2, 생산 기 1) 앞을 지키던 중 상단(기 5, 생산 골드 3)을 추가로 소환했는데(둘 다 체력 23) 마스터가 상단 앞으로 옮기지 않았다. 여러 생산 소환물이 있으면 턴당 생산이 큰 것 → 골드나 손패에 필요한 고유 자원을 생산하는 것 → 체력이 낮은 것 순으로 지키고, 원자력 발전소처럼 파괴 시 효과가 있는 카드는 상황에 따라 판단.
- **원인 (`AiChecks --producer-guard-only` 재현)**: 보호 우선순위는 카드 비용 순위라 평가 자체는 상단을 더 높게 봤다. 하지만 이동 후보 판정(`AiMovementPolicy.ScoreCore`)이 "기존 보호자를 빼는 이동은 점수 0 이하로 고정"(비싼 생산물이라도 보호자를 빼앗지 않는다는 규칙)하고, 보호가 풀리는 생산물에 가치의 2배를 감점해, 마스터가 상단 앞으로 가는 이동은 탐색 후보에도 오르지 않았다.
- **수정 (`AiProducerProtectionPolicy.ProducerPriority`, 스위치 `PrioritizeProducersByOutput` 기본 켜짐·Legacy 끔)**:
  - 우선순위 = 턴당 생산 가치(골드 4·마나/기 3·전력 2, 주문력 0.1배) + 골드 생산 또는 손패 카드가 쓰는 고유 자원 생산 시 1.5 + 체력 30 미만일수록 최대 1.5 + 마지막 동점 처리로 카드 비용(최대 0.4). 보호 가치 = 60 + 8 × 우선순위(기존 60 + 10 × 비용 순위 대체), 보호 초점·이동 정렬도 같은 기준.
  - 파괴 시 효과(원자력 발전소 유산: 전장 전체 물리 30)는 폭발이 상대 전장에 주는 손해 − AI 전장(자기 제외)에 주는 손해의 1/10을 우선순위에서 뺀다: 상대가 더 크게 다치면 지키지 않고, AI가 더 다치면 더 지킨다.
  - 이동 후보 판정: 생산물 보호가 풀리는 감점을 가치 1배로 맞추고, 더 높은 우선순위 생산물로 보호를 옮기는 이동은 점수 상한(0)을 적용하지 않는다. 계획 점수에서는 생산물 보호 변화를 평가 쪽이 한 번만 반영한다.
- **확인**: 객잔·상단 → 마스터가 (1,0)에서 (3,0)으로 이동해 상단 보호(스위치 끄면 객잔 유지). 원자력 발전소, 폭발이 체력 30 적 3기를 쓸고 AI는 마스터·객잔뿐 → 발전소를 지키러 가지 않음. 원자력 발전소, 폭발이 AI 소형 유닛 3기를 주로 해침 → 마스터가 발전소 보호로 이동.
- **공정 측정 (504쌍 1,008판, 켬 vs 끔)**: **49.1%** (CI 46.3~52.0%), 턴당 50.4 vs 47.9ms → 악화 없음 + 행동 개선 확인으로 채택.
- **파일**: `Assets/Project333/Runtime/Application/Services/{AiProducerProtectionPolicy,AiMovementPolicy,AiPositionEvaluator,AiDecisionService}.cs`, `Assets/Project333/Tests/EditMode/AiPhaseOneOverhaulTests.cs`(신규 1건), `Server/Project333.AiChecks/{ProducerGuardChecks(신규),AiOverhaulBenchmarkChecks,Program}.cs`(`--producer-guard-only`, `--arm guard`), `docs/pve_ai.md`.
- **검증**: .NET 8 Release `PvpServer`·`AiChecks`·`AiTrainer` 오류 0. AiChecks 회귀 8종 PASS. `git diff --check` 경고 0. 격리 EditMode: 첫 전체 실행에서 기존 2026-10-01 규칙 테스트 3건(`AiProducerProtectionTests`: 출력이 같은 생산물을 인쇄 비용으로 구분)이 실패 → 카드 비용을 마지막 동점 처리로 남겨 해결, AI·`SkyBattleshipTests`·`PowerSatelliteTests` **441/441 PASS**(`TestResults/cc1003_ai.xml`). 전체 스위트의 그 밖의 새 실패는 다른 세션의 랜덤 머신 툴팁 변경 1개뿐(이번 작업과 무관). 사용자 결정은 [대화 결정](docs/conversation_decisions.md) 2026-12-10 절에 기록(2026-10-01 결정 대체). 실기기·운영 미확인.
- **다음 행동**: `CC-20261209-05~08`, `CC-20261210-06~08` 커밋·배포 여부 사용자 결정. (예약 없음.)

## 2026-12-10 — AI 상대 관통 인식 · 광역 카드 대비 분산 배치 (`CC-20261210-07`, 분산 배치는 `CC-20261210-09`에서 롤백)

- **요청(사용자 실전 제보)**: 상대 유니콘(관통)이 있는데 AI 마스터 뒤에 체력 3 화산파 1대제자를 둔 채 턴 종료 → 유니콘이 마스터를 치면 관통으로 제자 사망. 관통을 의식해 다른 열로 떨어뜨리거나 제자로 공격해야 했다. 또 백린 수류탄·생화학 폭탄·빙결 수류탄 등 광역 카드를 고려해, 인접이 이득인 경우(발전 위성 등)가 아니면 최대한 떨어뜨려 배치.
- **원인 (`AiChecks --placement-spread-only` 재현)**: ① 평가에 상대 관통 인식이 없고 2-Ply 응수 감점(0.40배)만 있었다. ② 이동 후보는 이동 정책 점수가 양수일 때만 만들어져, "관통 줄에서 벗어나는 이동"은 후보에도 오르지 않았다. ③ 빈 타일이 5칸 이상이면 소환 후보 타일을 특별 타일 + 정해진 순서(중앙 우선)의 첫 전열·후열 1칸씩으로 줄여, 먼 타일(0열·4열)이 후보에 없었다. 기존 광역 분산 감점(`PublicAoESpreadPenalty`)은 4장 이상 몰릴 때만 약하게 작동했다.
- **수정 (스위치 기본 켜짐·Legacy 끔)**:
  - `AccountForEnemyPiercing`: 평가(`AiPositionEvaluator.EnemyPiercingExposurePenalty`)가 같은 열 두 칸을 모두 쓴 AI 열마다, 다음 턴 공격 가능한 상대 관통 공격자가 한쪽을 정상 공격할 수 있으면 반대쪽이 받는 관통 피해의 손해(처치면 유닛 가치, 아니면 HP 가치, 마스터는 피해×0.8)의 60%를 뺀다. 이동 정책(`AiMovementPolicy.PiercingEscapeDelta`)은 관통 처치를 없애는 이동에 양수 점수를 줘 후보로 만든다(계획 점수에는 넣지 않아 평가와 중복 없음).
  - `SpreadAgainstAreaCards`: 평가(`AreaClusterPenalty`)가 상대가 낼 수 있는 광역 카드(2×2 빙결·백린, 4×2 생화학, 5×1 파이어월, 열 파이어스피어)마다 가장 아프게 놓았을 때 가장 비싼 한 장을 넘어서 맞는 가치를 가볍게 감점(상대 손패 수·공개 문명 신호 반영, 기존 감점 대체). 생성기는 기존 후보에 더해 AI 소환물에서 가장 먼 빈 전열·후열 타일을 소환 후보로 낸다. 엄호·발전 위성·R-320 같은 인접 이득은 별도 가치로 그대로 남는다.
- **확인**: 유니콘 장면 → 마스터가 (2,0)에서 (3,1)로 물러나 제자와 다른 열(끄면 그대로 턴 종료). 광역 장면(상대 전력 3·손패 3) → 소환 두 장을 2열·0열에 배치(끄면 1열·2열).
- **공정 측정 (각 504쌍 1,008판, 켬 vs 끔)**: 관통 인식 **51.6%** (CI 48.6~54.6%), 광역 분산 **51.0%** (CI 48.1~53.9%) → 둘 다 채택. 측정 당시 양쪽 모두 턴 시간이 평소보다 길었다(다른 작업 부하 추정), 켬/끔 차이는 3~5%.
- **파일**: `Assets/Project333/Runtime/Application/Services/{AiPositionEvaluator,AiMovementPolicy,AiActionGenerator,AiProducerProtectionPolicy,AiDecisionService}.cs`, `Assets/Project333/Tests/EditMode/AiPhaseOneOverhaulTests.cs`(신규 2건), `Server/Project333.AiChecks/{PlacementSpreadChecks(신규),AiOverhaulBenchmarkChecks,Program}.cs`(`--placement-spread-only`, `--arm piercing|spread`), `docs/pve_ai.md`.
- **검증**: .NET 8 Release `PvpServer`·`AiChecks`·`AiTrainer` 오류 0. AiChecks 회귀 7종 PASS. `git diff --check` 경고 0. 격리 EditMode AI·`SkyBattleshipTests`·`PowerSatelliteTests` **440/440 PASS**(신규 관통·분산 테스트 포함). 첫 실행은 `AiPositionEvaluator.cs`의 `using System.Collections.Generic` 누락으로 Unity 컴파일이 실패해 수정 후 재실행. 전체 4,754개 중 33개 실패: 기존 31개 + 다른 세션의 랜덤 머신 툴팁 변경 1개 + 시간 의존 연출 테스트(`TimedBombPresentationTests`·`TrapPresentationTests`) 일시 실패 — 이 연출 테스트들은 AI 자동 턴을 끈 채 돌고, 단독 재실행에서 통과(`TimedBombPresentationTests` 16/16 두 번)해 이번 작업과 무관. 실기기·운영 미확인.
- **다음 행동**: `CC-20261209-05~08`, `CC-20261210-06~07` 커밋·배포 여부 사용자 결정. (예약 없음.)

## 2026-12-10 — AI 생산 소환물 안전 배치: 상대가 생산 전에 부술 수 있으면 소환하지 않음 (`CC-20261210-06`)

- **요청(사용자 실전 제보)**: 상대 엘프 장로(원거리 30·관통)가 있는데도 AI가 마나의 샘만 소환하고 턴을 넘겨, 상대가 바로 부숴 생산 한 번 없이 손해. 막을 수 없는 원거리 등으로 생산 전에 파괴될 생산 소환물은 소환하지 말고 다른 행동이나 턴 종료.
- **원인 (`AiChecks --producer-safety-only` 재현)**: AI는 마나의 샘을 (1,1)에 소환하고 마스터를 (1,0)으로 옮겨 "막은" 뒤 턴 종료했다. 평가 함수가 새 생산 소환물의 소재·생산 가치와 전열 엄호 가치를 그대로 두었고(엄호는 근접만 막음, 원거리·관통은 못 막음), 2-Ply 응수 감점(0.40배)이 그 가치보다 작았다.
- **수정 (`AiPositionEvaluator.CanBeDestroyedBeforeItProduces`, 스위치 `DiscountExposedFreshProducers` 기본 켜짐·Legacy 끔)**: 이번 턴 소환한(`WasSummonedThisTurn`, 아직 생산 전) AI 생산 소환물이, 상대가 다음 턴에 공격할 수 있는 공개 공격자들의 합산 피해(공용 표적 규칙·쉴더·방어력, 앞 유닛을 통한 관통 포함)로 파괴되면 소재·생산·엄호 가치를 0으로 본다. AI 턴 상태에서는 이번 턴 끝에 풀리는 기절·빙결은 풀린 것으로 본다. 이미 생산한 기존 생산 소환물은 대상이 아니다.
- **확인**: 엘프 장로 대기 → 마나의 샘을 소환하지 않고 턴 종료(스위치 끄면 소환). AI가 엘프 장로를 먼저 처치할 수 있으면 → 처치 후 마나의 샘 소환. 원거리 10짜리만 있으면(상단 체력 20) → 상단 정상 소환.
- **공정 측정 (504쌍 1,008판, 켬 vs 끔)**: **49.7%** (CI 46.7~52.6%), 턴당 38.7 vs 37.3ms → 악화 없음 + 행동 개선 확인으로 채택.
- **파일**: `Assets/Project333/Runtime/Application/Services/{AiPositionEvaluator,AiDecisionService}.cs`, `Assets/Project333/Tests/EditMode/AiPhaseOneOverhaulTests.cs`(신규 1건), `Server/Project333.AiChecks/{ProducerSafetyChecks(신규),AiOverhaulBenchmarkChecks,Program}.cs`(`--producer-safety-only`, `--arm producers`), `docs/pve_ai.md`.
- **검증**: .NET 8 Release `PvpServer`·`AiChecks`·`AiTrainer` 오류 0. `--producer-safety-only`·`--counter-disable-only`·`--trap-inference-only`·`--timed-bomb-only`·`--opening-gold-only`·`--pve-ai-decks-only` PASS. `git diff --check` 경고 0. 격리 EditMode AI·`SkyBattleshipTests`·`PowerSatelliteTests` **438/438 PASS**(신규 생산 소환물 테스트 포함). 전체 4,737개 중 31개 실패이며, 이전 AI 코드 기준에 없던 실패는 다른 세션의 랜덤 머신 툴팁 변경 1개뿐이라 이번 작업과 무관(`TestResults/editmode_cc20261210_01.xml`). 실기기·운영 미확인.
- **남은 관찰**: 확인 장면에서 생산 소환물을 소환한 뒤 마스터를 전열로 옮겨 막는 습관이 보인다(근접 위협이 없어도). 이번 범위 밖이라 그대로 두었다.
- **다음 행동**: `CC-20261209-05~08`, `CC-20261210-06` 커밋·배포 여부 사용자 결정. (예약 없음.)

## 2026-12-10 — AI 반격 불가 → 근접 공격 조합 · 은신 살수 재은신 전략 (`CC-20261209-08`)

- **요청**: 살수·살문주처럼 은신 상태에서 강한 근접 피해를 주지만 체력이 낮은 유닛은 점혈·빙결 수류탄 등으로 상대 유닛을 반격 불가로 만든 뒤 공격해 처치하고 다시 은신하도록, 그리고 일반 근접 유닛도 반격 불가로 만든 뒤 공격하도록 AI 개선.
- **규칙 확인**: 근접 공격의 마지막 타격과 반격은 동시에 처리된다(`AttackService.ApplyFinalMeleeHitWithCounterattack`). 그래서 살수(25/10)가 공격력 10 이상 근접 유닛을 처치해도 반격에 같이 죽는다. 반격 불가 상태는 기절·빙결·방전·봉인·폐관수련(`OccupantState.CannotCounterattack`), 해당 카드는 점혈(기 1)·빙결 수류탄(전력 1)·섬광탄(전력 1)·EMP(과학 유닛 방전).
- **원인 (`AiChecks --counter-disable-only`로 재현)**: 단순한 국면에서는 이미 "점혈 → 살수 처치 → 재은신"을 했지만, 손패가 많은 턴에서는 실패했다. ① 다양성 빔이 같은 카드를 한 묶음으로 보고 즉시 점수가 높은 "적 트롤 기절"만 남겨, "오우거 기절 → 처치" 2수 조합이 탐색되지 않았다. ② 은신한 살수의 가치가 은신 보너스 4점뿐이라, 살수를 반격에 내주고 점혈을 다른 데 쓰는 수와 비슷하게 평가됐다.
- **수정 (스위치 기본 켜짐·Legacy 끔)**:
  - `CounterDisableMeleeCombos` (`AiActionGenerator.AddCounterDisableCombos`): 반격 가능한 근접 수비수를 공격하는 근접 공격마다, 그 수비수의 반격을 끄는 손패 주문과 짝지은 두 명령 행동 [주문, 공격]을 추가한다. 반격 피해가 공격자 체력 이상이거나 15 이상이거나 공격자가 은신 살수일 때만. 탐색은 두 수를 한 번에 평가한다.
  - `ValueHiddenRehidingAssassins` (`AiPositionEvaluator`): 은신 중인 살수·살문주에 공격력(치명타의 절반)만큼 지속 위협 가치를 더한다.
- **확인**: 단순 국면 4종(살수·살문주 × 점혈·빙결 수류탄) 모두 처치·생존·재은신. 바쁜 턴(손패 6장, 적 전원 근접)에서 살수·살문주 모두 "점혈 → 처치 → 재은신"(두 스위치 모두 끄면 반격에 사망, 하나만 켜도 해결). 일반 근접(트롤 40/40 vs 오우거 40/40, 바쁜 턴): 조합 켬 → 오우거 기절 후 처치·생존, 조합 끔 → 점혈을 적 트롤에 쓰고 처치 실패.
- **공정 측정 (각 504쌍 1,008판, 켬 vs 끔)**: 조합 **49.7%** (CI 46.8~52.6%), 은신 살수 가치 **51.1%** (CI 48.3~54.0%), 턴당 시간 차이 없음. 둘 다 유의미한 악화가 없고 위 확인에서 행동 개선이 나타나 채택했다(요청 기능은 "행동 개선 확인 + 유의미한 악화 없음"이면 채택, CC-07의 자기 시한폭탄 할인은 행동 변화가 없고 악화 신호가 있어 제외한 것과 같은 기준).
- **파일**: `Assets/Project333/Runtime/Application/Services/{AiActionGenerator,AiPositionEvaluator,AiDecisionService}.cs`, `Assets/Project333/Tests/EditMode/AiPhaseOneOverhaulTests.cs`(신규 2건), `Server/Project333.AiChecks/{CounterDisableChecks(신규),AiOverhaulBenchmarkChecks,Program}.cs`(`--counter-disable-only`, `--arm combos|assassin`), `docs/pve_ai.md`.
- **검증**: .NET 8 Release `PvpServer`·`AiChecks`·`AiTrainer` 오류 0. `--counter-disable-only`·`--trap-inference-only`·`--timed-bomb-only`·`--opening-gold-only`·`--pve-ai-decks-only` PASS. `git diff --check` 경고 0. 격리 EditMode AI·`SkyBattleshipTests`·`PowerSatelliteTests` **437/437 PASS**(신규 살수·살문주 바쁜 턴 테스트 포함). 전체 4,696개 중 32개 실패는 기존 31개 + 다른 세션의 랜덤 머신 툴팁 변경 1개로 이번 작업과 무관(`TestResults/editmode_cc20261209_08.xml`). 실기기·운영 미확인.
- **다음 행동**: `CC-20261209-05~08` 커밋·배포 여부 사용자 결정. (예약 없음.)

## 2026-12-09 — AI 숨은 트랩 추론으로 공격·소환 순서 조정 · 자기 시한폭탄 반대 방향 할인은 측정 후 제외 (`CC-20261209-07`)

- **요청**: ① AI 자신의 시한폭탄으로 파괴될 상대 소환물 가치 할인(CC-06의 반대 방향). ② 상대가 트랩을 깔았을 때 상대 자원으로 발동 가능한 트랩을 추론하고, 트랩이 발동해도 괜찮은 유닛으로 먼저 공격·소환해 확인한 뒤 원래 강한 유닛으로 공격.
- **② 트랩 추론 (`AiDecisionService.cs`의 `AiTrapRiskModel`, 스위치 `InferHiddenTrapRisk` 기본 켜짐·Legacy 끔)**:
  - 후보: 출시 트랩 7종(리턴·미러 필드·반탄강기·반응 장갑·아이언 돔·서먼 트랩·진법) 중 상대 현재 자원으로 발동 비용을 낼 수 있는 것(골드가 부족분 대체). 공개 문명 신호가 없는 문명 트랩은 가중치 0.5, 숨은 트랩 수 k로 각 트랩의 존재 확률 1−(1−p)^k.
  - 기억: AI가 어떤 후보의 발동 조건에 맞는 공격·소환을 했는데 숨은 트랩 수가 그대로면 그 후보들을 "없음"으로 기록(`RuledOutTrapCardIds`). 상대가 새 트랩을 깔면(숨은 수 증가) 초기화.
  - 탐색: 경로에서 각 후보에 처음 걸리는 행동에 존재 확률 × (효과 손해 + 취소된 공격 가치 − 상대가 내는 발동 비용 − 트랩 카드 7점)을 뺀다. 트랩에 잃는 유닛 손해는 카드 비용 + 보드 가치의 25%.
  - 확인 (`AiChecks --trap-inference-only`, 실제 규칙으로 트랩까지 처리): 사용자 예시(상대 전력 2·골드 2, 실제 트랩 반응 장갑) → **스켈레톤 아처 → 탱크 → 골렘(반응 장갑 발동·파괴) → 마스터**. 아처 공격 뒤 아이언 돔·미러 필드·반탄강기를 후보에서 제외. 추론을 끄면 탱크부터 공격. 실제 트랩이 아이언 돔이면 아처가 맞고 탱크는 안전. 서먼 트랩만 가능하면 피해를 버티는 트롤(60 HP, 물리 방어 10)을 고블린보다 먼저 소환.
  - 공정 측정 (504쌍 1,008판, 켬 vs 끔): **50.8%** (CI 47.8~53.8%), 턴당 시간 +3% → 채택.
- **① 자기 시한폭탄 반대 방향 할인**: 구현 후 측정 **46.9%** (CI 43.8~50.1%), 확인 시나리오에서도 선택 변화 없음(켜고 끄고 모두 RPG를 아끼고 턴 종료) → 코드 제외. AI 자신의 폭탄은 상대 턴 시작에 터지므로 탐색의 예측 상태(AI 턴 종료 → 상대 턴 시작)가 이미 폭발을 반영한다. 원하는 행동(자기 폭탄으로 죽을 유닛에 자원 쓰지 않기)은 회귀 검사로 남김(`--timed-bomb-only` 5번).
- **파일**: `Assets/Project333/Runtime/Application/Services/{AiDecisionService,AiPositionEvaluator}.cs`, `Assets/Project333/Tests/EditMode/AiPhaseOneOverhaulTests.cs`(신규 1건), `Server/Project333.AiChecks/{TrapInferenceChecks(신규),TimedBombChecks,AiOverhaulBenchmarkChecks,Program}.cs`(`--trap-inference-only`, `--arm traps`), `docs/pve_ai.md`.
- **검증**: .NET 8 Release `PvpServer`·`AiChecks`·`AiTrainer` 오류 0. `--trap-inference-only`·`--timed-bomb-only`·`--opening-gold-only`·`--pve-ai-decks-only`·`--nuclear-only` PASS. `git diff --check` 경고 0. 격리 EditMode AI·`SkyBattleshipTests`·`PowerSatelliteTests` **435/435 PASS**(신규 트랩 추론 테스트 포함, CC-05 원격 측정 테스트는 킬각 솔버 시간 예산에 덜 민감하게 수정). 전체 4,694개 중 32개 실패는 기존 31개 + 다른 세션의 랜덤 머신 툴팁 변경 1개로, 이번 작업과 무관(`TestResults/editmode_cc20261209_07b.xml`). 실기기·운영 미확인.
- **한계**: 트랩 업그레이드 레벨은 모르므로 기본 수치로 계산. 한 행동에 여러 트랩이 겹칠 때의 설치 순서, 걸린 뒤 다른 숨은 트랩의 확률 변화는 근사. 리턴·진법은 상대 자원이 부족하면 후보에서 빠진다.
- **다음 행동**: `CC-20261209-05~07` 커밋·배포 여부 사용자 결정. (예약 없음.)

## 2026-12-09 — AI 시한폭탄 회피: 폭발 전 파괴될 소환물 가치 0 처리 (`CC-20261209-06`)

- **요청(사용자 실전 제보)**: 상대가 시한폭탄을 쓰고 턴을 넘긴 직후 AI가 상단(`MerchantCaravan`, 체력 20 생산 건물)을 소환해 폭발로 바로 파괴됨. 필요한 경우가 아니면 소환 대신 주문 사용·자원 보존·턴 종료하도록 개선.
- **원인**: 시한폭탄은 매 턴 시작마다 1씩 줄어 시전 후 세 번째 턴 시작(= AI의 다음 턴 시작)에 터지고, 턴 시작 생산보다 먼저 처리되어 상단은 골드를 한 번도 만들지 못한다. 그런데 평가 함수는 ① 파괴될 소환물의 소재·생산 가치를 그대로 두고 손실로 체력×0.65+18(상단 31점)만 뺐고, ② 그 생산 건물을 마스터가 전열에서 막아 주는 엄호 가치도 남겼다. 그래서 "상단 소환 → 마스터 전열 이동" 경로가 +74점으로 가장 좋게 나왔다(마스터까지 노출되는 이중 손해).
- **수정 (`AiPositionEvaluator.cs`, 스위치 `AiSearchOptions.DiscountTimedBombDoomedOccupants` 기본 켜짐·Legacy 끔)**: 상대 시한폭탄이 AI가 다시 행동하기 전에 터지면(AI 턴 중 남은 횟수 ≤ 2, 상대 턴 중 ≤ 1) 그 피해로 확실히 파괴되는 AI 비마스터 소환물(불굴·부활·무적·봉인 제외)은 소재·생산 가치와 엄호 가치를 0으로 본다. 기존 폭발 손실 가산은 같은 대상에 이중으로 매기지 않는다. 폭발 전까지의 가치(상대 턴 동안의 방어, 속공 공격, 소환 효과, 보드 킬 방어)는 응수 평가·노출 계산에 그대로 남는다.
- **확인 (`AiChecks --timed-bomb-only`, 실제 Gen 29 설정)**: ① 손패 상단만 → 턴 종료(스위치 끄면 상단 소환). ② 상단 + 아미장문(체력 50) → 아미장문 소환. ③ 상단 + RPG, 체력 40 적 궁수 → RPG 사용. ④ AI 마스터 25 HP·보드 킬 위기 → 파괴될 고블린이라도 마스터 앞 (2,0)에 소환.
- **공정 측정 (켬 vs 끔, 504쌍 1,008판)**: **51.2%** (95% CI 48.3~54.1%), 턴당 시간 동일(40.8 vs 40.3ms) → 악화 없음, 채택. 시한폭탄은 일부 덱에만 있어 전체 승률 효과는 작다.
- **파일**: `Assets/Project333/Runtime/Application/Services/{AiPositionEvaluator,AiDecisionService}.cs`, `Assets/Project333/Tests/EditMode/AiPhaseOneOverhaulTests.cs`(신규 1건), `Server/Project333.AiChecks/{TimedBombChecks,AiOverhaulBenchmarkChecks}.cs`(`--arm bomb`), `docs/pve_ai.md`.
- **검증**: .NET 8 Release `PvpServer`·`AiChecks`·`AiTrainer` 오류 0. `--timed-bomb-only`·`--opening-gold-only`·`--pve-ai-decks-only`·`--nuclear-only` PASS. `git diff --check` 경고 0. 격리 EditMode AI·`SkyBattleshipTests`·`PowerSatelliteTests` **434/434 PASS**(신규 포함). 전체 4,693개 중 32개 실패: 31개는 이전 AI 코드 기준과 같은 기존 실패, 1개(`ProductionTests.EveryProducingSummon_IsCoveredAndNonProducersHaveNoTooltip`, 랜덤 머신 툴팁)는 다른 세션이 검증 사본에 넣은 `OccupantSpecialEffectTooltipCatalog.cs`·`RandomMachineTests.cs` 변경 때문으로 이번 작업과 무관. 실기기·운영 미확인.
- **다음 행동**: `CC-20261209-05`와 함께 커밋·배포 여부 사용자 결정. (예약 없음.)

## 2026-12-09 — AI 운영 탐색 계측 · `PositionKey` 재사용 · 킬각/빔 버그 수정 2건 채택 · 신규 전술 2건 측정 후 제거 (`CC-20261209-05`)

- **요청**: AI 추가 개선 분석 → Antigravity 재검토 후 합의한 1단계(동작 변화 없는 관측·최적화) + 2단계(항목별 1,008판 공정 측정 후 선별 채택). 골드 던전 기록 저장·차기 재학습은 제외(보류 유지). 커밋·배포 없음.
- **1단계**:
  - 운영 AI 탐색 1줄 로그: `AiSearchTelemetry`(`AiDecisionService.Telemetry`) + `BattleSession.LogServerAiTelemetryOnce`(서버 AI 전투 종료 시 `[ai-telemetry] match=… deck=… result=… turns=… decisions/searched/cached, sims(avg/max), depth(avg), ms(avg/p95/max), budgetMs(avg), budgetEx, turnCap, lethal, replyRuns, replySkipped`). 계정·토큰·카드 목록 없음.
  - `PositionKey` 1회 계산(`AiDecisionService` 탐색 루프 노드당 3회 → 1회, 결정적 노드 재사용). `BattleSession` 낡은 결과 판정 문자열은 그대로.
  - 측정(vs Legacy, 1,008판, 같은 날 연속): 이전 빌드 `d139c0ff` 67.0%(CI 64.0~69.9%) → 1단계 빌드 67.6%(CI 64.7~70.4%) 무회귀. 후보 결정 평균 13.53→**12.37ms(−8.6%)**, p95 67.49→**60.33ms(−10.6%)**, 턴당 55.58→**51.59ms(−7.2%)**. 탐색 결정당 시뮬레이션 약 140회(상한 1,600, 예산 140ms보다 훨씬 적음).
- **2단계 (각 1,008판, 앞 단계 대비, 사전 등록 기준)**: ① 킬각 솔버 깊이 인식 방문 기록 + 숨은 트랩 시 가장 약한 공격자 선두(`AiLethalSolver.cs`) **49.2%**(CI 46.2~52.2%) 채택. ② `DiverseBeam` 깊은 수를 실제 직전 보드로 분류 **52.1%**(CI 49.1~55.2%) 채택. ③ 2-Ply 첫 수당 안전 리프 추가 **49.9%**(CI 47.1~52.7%) → 기준(점수 ≥ 50%) 미달로 코드 제거. ④ 저체력 마스터 손패 위협 완만 페널티 → ③ 뺀 기준 **47.0%**(CI 44.0~50.0%, Lv.3 42.0%)로 코드 제거. ③④ 구현은 저장소 밖 공유 노트에 보관.
- **최종**: 최종(①② 반영) vs 2단계 전 **49.7%**(CI 46.7~52.6%) — 측정 가능한 강도 변화 없음. vs Legacy **65.8%**(CI 63.0~68.6%).
- **진단(사용자 판단 필요)**: 같은 최종 빌드에서 멀리건만 학습형으로 바꾸면 vs Legacy **71.2%**(CI 68.5~74.0%), 휴리스틱 65.8%보다 약 5.4%p 높음(p≈0.007). Gen 29끼리 단독 A/B는 50.2%로 동등 → 상대에 따라 효과가 다르다. 운영 기본값은 휴리스틱 유지(사용자 사전 결정), 재검토 여부는 사용자 결정.
- **파일**: `Assets/Project333/Runtime/Application/Services/{AiDecisionService,AiLethalSolver}.cs`, `Assets/Project333/Tests/EditMode/AiPhaseOneOverhaulTests.cs`(신규 3건), `Server/Project333.AiChecks/AiOverhaulBenchmarkChecks.cs`(`s2-step`·`s2-compare`·`--s2-mask`·`--legacy-mulligan`, `SEARCH` 출력), `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`(종료 로그), `docs/pve_ai.md`. `AiPositionEvaluator.cs`는 ④ 제거로 원래대로.
- **검증**: .NET 8 Release `PvpServer`·`AiChecks`·`AiTrainer` 오류 0(기존 nullable 경고만). `--opening-gold-only`·`--pve-ai-decks-only` PASS. 모든 측정 불법 명령 0·상태 오염 0. `git diff --check` 경고 0. 격리 Unity EditMode(`C:\After333Validation`): AI·`SkyBattleshipTests`·`PowerSatelliteTests` **433/433 PASS**(신규 3건·`AiOwnMasterHpBandTests` 포함). 전체 스위트는 4,690개 중 31개 실패인데, 같은 사본에서 이전 AI 코드(`d139c0ff`)로 돌린 전체 스위트(4,687개)도 **같은 31개가 실패**해 이번 변경과 무관한 기존 실패다(카드 수 119→118 기대값, 연출·튜토리얼·Firewall 주문력, `SpellPowerTests.AiKillSpellPrediction`은 단독 실행 시 통과하는 순서 의존 실패). 결과 `TestResults/editmode_cc20261209_05b.xml`, 비교 `editmode_cc05_oldcode_full.xml`. 실기기·운영 로그 출력은 미확인(배포 전).
- **문서**: [PvE AI](docs/pve_ai.md) 같은 작업 ID 절.
- **다음 행동**: 사용자 확인 후 커밋·배포 여부 결정. 배포 후 `[ai-telemetry]` 로그를 모아 운영 탐색 예산(2 vCPU) 판단. 학습형 멀리건 재검토 여부 결정. (예약 해제.)

## 2026-12-09 — AI 측정 도구 정상화 · 공정 기준 수치 · 멀리건 휴리스틱 복귀 · 탐색 수정 3건 (`CC-20261209-04`)

- **요청**: 직전 비평·Antigravity 재검토에서 합의한 AI 측정 정상화와 개선을 단계별로 구현·검증. 사용자 확정 결정 2건(응수 층 마스터 HP 구간 적분 정식 예외, 학습형 멀리건 사전 판정 규칙)을 문서에 반영.
- **1단계 — 측정 도구 (`AiOverhaulBenchmarkChecks.cs`, `SelfPlayGameRunner.cs`, 두 `Program.cs`)**:
  - 벤치마크·트레이너 아레나·멀리건 A/B를 듀플리케이트 쌍(덱·셔플·좌석·선공·강화 레벨 고정, AI만 교대)과 42덱 균등 순회로 바꿨다. 이전에는 후보가 항상 deckB였고 14덱/6덱만 쓰였다.
  - 강화 Lv.1~3 대칭 혼합(미러 좌석 탐색기의 Lv.0 시뮬레이션 버그 포함 수정), 미완료 = 무승부(HP 차 40 판정 제거), 쌍 단위 95% 신뢰구간, 동일 연산량 비교군, 리그 덱 방향 짝홀 교란 제거. 트레이너 `--arena-pairs` 기본 42.
  - **공정 기준 수치(Gen 29, 1,008판)**: vs Legacy 3-Beam 설정 **71.4%**(CI 68.6~74.2%), vs 동일 연산량 휴리스틱 **63.4%**(CI 60.6~66.3%, 신경망 묶음 순기여 약 +13%p).
  - **멀리건 A/B(840쌍, 분기 751쌍 1,502판)**: 학습형 **50.2%**(CI 47.8~52.6%) → 사전 기준 미달, `BattleSession.cs` 서버 AI 기본값을 휴리스틱 멀리건으로 되돌림.
- **2단계 — 정합성·동시성**: `AiNeuralValueModel.TryGetDefault` 경쟁 상태, `AiConcurrencyGate` 실제 대기 수 기준 부하 단계(실행 중 제외), `ConstrainWith` 응수 가중치·임계값 상한(중부하 0.35 실제 적용), `AiNeuralModelTests` 비마스킹 원본 상태 무누출 테스트 2건.
- **3단계 — 탐색 수정 (`AiDecisionService.cs`, 항목별 앞 단계 대비 1,008판)**: ① 위기 시 보호 이동 2-Ply 앞쪽 평가 52.6%(CI 49.6~55.5%), ② 후퇴한 마스터 재노출 차단 51.0%(CI 48.1~53.9%), ③ 턴 상한을 킬각 솔버 뒤로·예산 비례 50.0%(CI 47.1~52.9%). 사전 기준(유의미한 악화 시 되돌림)으로 모두 채택. `AiSearchOptions` 스위치(기본 켜짐)로 남기고 Legacy 설정은 꺼서 고정.
- **최종**: 최종 vs 이전 직접 비교 **50.5%**(CI 47.6~53.4%) — 측정 가능한 강도 변화 없음(정합성 수정·단순화, 효과는 검출 한계 아래). vs Legacy 68.3%(CI 65.5~71.1%), vs 동일 연산량 63.2%(CI 60.5~65.8%).
- **문서**: [PvE AI](docs/pve_ai.md) 같은 작업 ID 절(측정 방식·전체 수치·남은 과제), [대화 결정](docs/conversation_decisions.md)에 사용자 결정 2건, [최근 인계](docs/antigravity_handoff.md).
- **검증**: .NET 8 Release 빌드 `PvpServer`·`AiChecks`·`AiTrainer` 오류 0(기존 nullable 경고만). `AiChecks --opening-gold-only`·`--pve-ai-decks-only` PASS, 벤치마크 전 구간 불법 명령·상태 오염 0. 격리 Unity EditMode(`C:\After333Validation`, 바뀐 `Assets` 4개 파일 동기화) AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` **430/430 PASS**(`editmode_cc20261209_04.xml`, 신규 5건 포함, `AiOwnMasterHpBandTests`·`AiPhaseOneOverhaulTests` 긴급 보호 회귀 통과). Play 화면·실기기 미확인. `git diff --check` 경고 0.
- **미수행/남은 과제**: `Gate.Wait()` 비동기화, 첫 수당 대표 리프 구조 개선, `DiverseBeam` 일반화·원거리/비행/관통 긴급 판정·`BigFinisherReadinessValue` 강화 반영, 동적 페이즈 블렌드 제거(기본 꺼짐이라 보류). 커밋·운영 배포·재학습 없음.
- **커밋·운영 배포 (`2026-12-09 17:47 KST`, 사용자 요청 '커밋·배포 진행')**: AI 파일만 커밋 `d139c0ff`(17개 파일, `AG-20261209-02`+`CC-20261209-04`, 공유 문서는 해당 항목만, `main` 푸시 완료(`806a3eaa..d139c0ff`)). 약관·계정(`CC-20261209-02`)·`CC-20261209-03` 문서·폰트·`__pycache__`·`Web/`은 미커밋으로 남김. 배포 빌드는 작업 트리 기준(이미 운영 중인 `CC-20261209-02` 포함, 새 마이그레이션 없음): 서버 측 백업 `Live_20261209T084513Z_zUQIPk`(215 MB, 전체 읽기 OK) → `Lightsail_20261209_174501` 빌드 → 같은 빌드로 격리 DB 검사 **136개 + 실제 재시작 복구 PASS** → `/opt/after333/current` 전환·`after333.service` 재시작(직전 `Lightsail_20261209_121920` 롤백용 보존). 기동 로그: 마이그레이션 `0028`까지 적용 유지, `cards.json` 검증 통과, 42 고정 덱, 신경망 gen 29 로드, 예외 0건. 공개 검증 `TestServerEndpoint.ps1` PASS(health Ok, status Ok db=Ok cards=118, WSS 연결), `Legal` 유지. 학습형 멀리건 → 휴리스틱 복귀는 이 배포부터 운영 적용. 클라이언트 변경 없음(앱 재빌드 불필요, AI 코드는 서버에서만 실행).
- **다음 행동**: `CC-20261209-02` 파일 커밋 여부는 별도 결정. (예약 해제.)

## 2026-12-09 — 운영 서버 자동 보안 업데이트로 골드 던전 취소 · 재발 방지 설정 (`CC-20261209-03`)

- **원인 (운영 로그로 확정):** 15:01 KST `unattended-upgrades`가 `libc6`·`libicu78`·커널 등을 갱신했다. 15:02:57에 `needrestart`가 `after333.service`를 재시작해 진행 중이던 골드 던전이 무승패 취소됐다(서버 종료 처리는 규칙대로 동작). 같은 런으로 15:10에 재도전한 기록이 있다.
- **적용 (사용자가 Lightsail 브라우저 SSH에서 실행, 게임 서버 재시작 없음):**
  - `needrestart`가 `after333.service`를 자동 재시작하지 않도록 예외를 추가했다.
  - `apt-daily-upgrade.timer`를 매일 19:00 UTC(KST 04:00~04:20)로 옮겼다.
  - 상세 내용은 [docs/lightsail_operations.md](docs/lightsail_operations.md)의 "우분투 자동 보안 업데이트와 게임 서버"에 있다.
- **검증:** 타이머 NEXT가 19:18 UTC로 나왔고, 설정 파일 내용을 확인했다.
- **다음 행동:**
  - 새 라이브러리는 다음 배포나 수동 재시작 때 반영된다.
  - 커널 적용을 위해 재부팅하면 `after333.service`를 수동으로 시작해야 한다(부팅 시 자동 시작은 보류 상태).

## 2026-12-09 — 골드던전 실전 분석(`Tank` vs `20HP 오크 대족장` · 전열 `100HP 마스터`) 및 AI 긴급 마스터 보호·2-Ply 응수 구간 보정 (`AG-20261209-02`)

- **요청(사용자 실전 제보)**: 방금 진행한 골드던전(`challenge-ab565146e73d4452a51ad00cbaef4f7d`, `pve-theme-machine-07`, 11:29~11:36 KST) 전투 기록 확인 + 탱크로 1회 타격해 체력 20이 된 오크 대족장 앞에서 전열 ~100 HP AI 마스터가 피하지도 않고 탱크가 플레이어 마스터를 친 원인 분석 및 개선.
- **전투 기록 및 원인 분석**:
  - **서버 기록 범위**: 골드던전은 `match_id = 'challenge-<hex>'`(text)를 사용하고 `pvp_battle_snapshots` / `pvp_battle_command_log`는 `uuid` 매치 전용이라 턴별 보드 스냅샷은 DB에 미보존. 대신 `ai_challenge_attempts` 결과(`completed`, `won=t`, `normal`)와 `journalctl` 이벤트 타임라인(AI 덱 `pve-theme-machine-07`, AI 선공, 최종 2턴 행동 순서)으로 확인.
  - **원인 ① `오크 대족장` 불굴(`Endure`) + 물리방어 10**: 기본 70 HP·물방 10·불굴(`hasEndure=true`)이라 탱크(60) 1회 타격 후 20 HP 시점에 **불굴이 미발동 상태**. 탱크 단독 2타로는 처치가 불가능(1 HP 생존·공격력 90 유지)하며, `pve-theme-machine-07`의 10 ATK 물리 유닛(`A-212`/`A-413`/`ScoutDrone`/`ElfLongbowScout`)과 마스터(3 ATK)는 물방 10에 피해 0이라 후속 처치 수단이 없으면 탱크 단독 제거가 불가. (불굴 소모 상태이거나 2타 처치 수단이 있으면 처치함. 단, 손패가 5장 이상 풍부할 때 `DiverseBeam`이 모든 공격을 단일 버킷 `"AttackCommand"`로 묶어 2타 불굴 처치의 1타가 Depth 1에서 밀리는 현상 확인.)
  - **원인 ② `AiMovementPolicy` 긴급 마스터 보호 이동 원천 차단**: `IsWounded(Master)`는 30%(≤99 HP) 기준이라 100 HP에서 비활성; `MasterFrontBlockDelta`는 마스터 뒤에 생산자/원거리가 있으면 무조건 `return 0`, 앞열 방패도 `Unit && ProtectionValue == 0 && HP >= 20`만 허용해 건물(`PowerPlant`)·원거리(`Tank`/`A-413`)·<20 HP 유닛 뒤로 대피하거나 `Master↔Tank` 스왑 후보 자체를 생성하지 못함(80 HP 확정 킬각에서도 후보 0건 재현).
  - **원인 ③ `AiOpponentReplyEvaluator.ScoreForAi` 단일 구간 과소평가**: `100→10 HP`(90 피해)를 시점 구간 `1.2` 단일 가중치(`-108`)로만 계산해 `80 HP` 미만 치명 구간(`3.0`)을 반영하지 못함 → 상대 응수기가 `AI 마스터 100→10 HP (-108)`보다 `Tank 처치 (-162)`를 더 큰 위협으로 오판.
  - **원인 ④ 같은 턴 탐색 트리 재이동 오염**: Depth 1에서 마스터가 안전 후열 `(3,1)`로 피한 뒤 Depth 2에서 `(0,0)` 전열로 다시 나가며 1-Ply 커버 점수로 `bestByFirstAction["mov:..."]`의 안전 후보를 치사 경로로 덮어쓰는 버그 적출.
- **변경(소스 완료 · 격리 검증 완료 · 커밋/운영 미배포)**:
  - `AiMovementPolicy.cs`, `AiActionGenerator.cs`: `ComputeExposedGroundMeleeMasterThreat` / `IsMasterSurvivalEmergency` / `IsEmergencyMasterProtectionMove` 추가(노출된 지상 근접 위협 `≥20`으로 마스터가 `80 HP` 미만으로 떨어질 위기 시, 건물·원거리·저체력 방패·후열 생산자 해제 포함 모든 합법 마스터 보호 이동/스왑을 우선순위 `95`로 허용); 일반 전열 후퇴에도 건물 방패 허용.
  - `AiOpponentReplyEvaluator.cs`: `ScoreForAi`의 상대 턴 아군 마스터 피해를 기존 4구간(`0.8/0.84/1.2/3.0`) 구간별 적분(`EvaluatePiecewiseOwnMasterReplyLoss`)으로 정확화(`AiOwnMasterHpBandTests` 불변성 100% 보존).
  - `AiDecisionService.cs`: ① 마스터 생존 위기 시 `RerankWithOpponentBoardReply` Top-K에 긴급 마스터 보호 이동 1슬롯 보장 + `DiverseBeam` `"Move:MasterSave"` 분리, ② 불굴/미부활 피닉스 대상 공격에 `"Attack:Endure"` 빔 슬롯 분리, ③ `Expand`에 같은 턴 빈 타일 이중 이동 차단(`MovedToCoordInSearchPath`) 추가.
  - `AiPhaseOneOverhaulTests.cs`: 회귀 테스트 2건(`EmergencyMasterProtection_RetreatsOrSwapsBehindBuildingRangedOrChumpBlocker_WhenThreatenedBelow80Hp`, `DiverseAttackBeam_FindsTwoHitEndureKillOnOrcWarchiefEvenWithFivePlayableCardsInHand`) 추가.
- **검증**:
  - **재현 프로브 10/10 PASS** (`1A~1E`, `LETHAL-1/3/4`, `NEAR-LETHAL-6`, `BUSY-HAND` 5장 손패 2타 불굴 처치).
  - **격리 Unity EditMode (`C:\After333Validation`, `editmode_ag20261209_02e.xml`)**: AI 전체(`AiOwnMasterHpBandTests`·`AiMovementPolicyTests`·`AiProducerProtectionTests`·`AiTrapTests`·`AiNeuralModelTests`·신규 2건 포함) + `SkyBattleshipTests` + `PowerSatelliteTests` **425/425 PASS** (`Failed=0`).
  - **.NET 8 Release 빌드 & 오프라인 검증**: `PvpServer`·`AiChecks` 오류 0, `git diff --check` 경고 0, `--opening-gold-only`·`--pve-ai-decks-only` PASS; `--ai-benchmark-only` (240판, 불법 0) vs 구 3-Beam **68.3%**(82W-38L, median `0.18ms`) / vs Phase-1 **65.0%**(78W-42L, +0.8%p); `--replay-losses` (156판) Suite A **67.5%** · Suite B **62.5%** · Suite C **60.0%** · **Suite D `36.1%` (13W-23L, +8.3%p)**; `--loss-audit` Cohort 1 **72.5%**(87W-33L, `budgetEx 1.6%`).
- **다음 행동**: 커밋 `d139c0ff`·운영 배포 `Lightsail_20261209_174501`로 반영 완료(`CC-20261209-04` 항목 참고). 골드던전 스냅샷 저장 확장 여부는 사용자 결정. (예약 해제.)

## 2026-12-09 — 커밋·푸시(`806a3eaa`) · 격리 DB 검사 · Lightsail 운영 서버 재배포 (`Lightsail_20261209_104727`, AG-20261209-01)

- **요청(사용자 확정)**: 격리 DB 통합 검사(`RunIsolatedRunAuthorityChecks.ps1`) → `main` 커밋·푸시 → 서울 Lightsail(`3.39.162.215`) 운영 서버 재배포 진행.
- **검증 및 커밋·푸시**:
  - `RunIsolatedRunAuthorityChecks.ps1` (임시 PostgreSQL 18 `15439` + 루프백 `17339`, 운영 DB 무접촉): **132개 검사 · 34개 진행 전투 · 6개 WebSocket 전투 · 38개 진행 결과 + 실제 프로세스 강제 종료·재시작 복구 전원 PASS**.
  - `main` 커밋·푸시: `806a3eaa` (`25d0208c..806a3eaa`, 259개 파일, AI Gen 29 + 수정 42덱 + 발전 위성/공중전함/생화학폭탄/로봇 합체 삭제 + 전투기록/시작화면/Google 전용 로그인 포함; 100MB 초과 로컬 TMP 폰트 2종 및 `__pycache__` 제외).
- **운영 배포 (`2026-12-09 10:48 KST`, 운영 배포 완료 · 클라이언트 재빌드 필요)**:
  - 백업 확인: `After333-Encrypted-DB-Backup` 최근 실행 `2026-12-08 21:00 KST` (`LastTaskResult=0`).
  - 릴리스 전환: `/opt/after333/releases/Lightsail_20261209_104727` (`root:after333`, `750/640`) → `/opt/after333/current`, `after333.service` 재시작(직전 릴리스 `Lightsail_20261205_012915` 롤백용 보존).
  - 기동 로그 확인: 마이그레이션 `0027`까지 적용 유지(신규 마이그레이션 없음), `cards.json` 검증 통과(`cards=118`), `42 fixed decks validated`, **`neural Value/Policy model loaded (gen=29, games=46000, valAcc=77.7%)`** (학습형 멀리건 헤드 포함), 미완료 1경기 무승패 정리.
  - 공개 엔드포인트 검증(`TestServerEndpoint.ps1`): `https://api.after333.com/health` `Ok`, `/server/status` `Ok (db=Ok, cards=118, deployment=Ok, reconnectGrace=70)`, `wss://api.after333.com/battle` WebSocket 연결 **PASS**.
- **다음 행동**: 사용자가 Unity에서 클라이언트(Android/Windows)를 재빌드해 카드 변경(`cards.json`)·UI 변경을 동기화. (예약 없음.)

## 2026-12-08 — 3단계 AI 고도화 패키지 F — 학습형 신경망 멀리건 헤드(`48→48→1`) · Gen 28 포렌식 전술 3건 · Gen 29 승격 (AG-20261208-15)

- **요청(사용자 확정)**: 3단계 AI 고도화(학습형 멀리건 등) 구현·재학습·검증 진행(운영 서버 배포는 추후 확정 시 진행).
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 미배포)**:
  - `AiNeuralValueModel.cs`, `AiMulliganPolicy.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`: 선택적 **학습형 멀리건 MLP 헤드(`48→48→1`, `LeakyReLU 0.05`, `HasMulliganHead`, 구 모델 100% 하위호환)** 및 48차원 무할당 오프닝 부분집합 추출기(AI 자신의 5장 부분집합 + 잔여 28장 덱 분포만 사용, 상대 비공개 정보 완전 비참조) 구현 — 5장의 전체 $2^5=32$개 유지/교체 조합을 `< 0.05ms`에 평가(휴리스틱 합의 프라이어 `0.12`). 서버 실전(`BattleSession`)·트레이너·검증기 전원 연동.
  - `AiMovementPolicy.cs`, `AiPositionEvaluator.cs`: Gen 28 패배 기보에서 적출한 전술 결함 3건 교정 — ① 보호 대상 없이 전열(`Row==0`)에 노출된 마스터의 후열 후퇴/스왑 후보 생성, ② 다음 턴 확정 마스터 직접 킬각 피니셔(`RedDragon`/`Meteor`/`Nuclear`/`WhitePhosphorusGrenade`/`FireSpear`) `+45~+55` 1턴 유보 가드(`AiOwnMasterHpBandTests` 불변성 유지), ③ `Turn>=22` 순수 램프 하한 `0.35→0.15` 보정.
  - `Server/Project333.AiTrainer/{SelfPlayGameRunner,NeuralMlpTrainer,Program}.cs`, `Server/Project333.AiChecks/{AiOverhaulBenchmarkChecks,Program}.cs`: 30% 탐험 멀리건 샘플링 + 분산 축소 타깃(`0.65×승패 + 0.35×초반 T3~5 교사 V`) + `TrainMulliganHead` + 풀버퍼 승격 보호 + `--mulligan-ab-only`(200판 단독 A/B) 추가.
  - `Assets/Project333/Resources/Project333/Data/ai_value_model.json`: 8,000판(`32.8분`) 공동 학습으로 확보한 학습형 멀리건 헤드(`mulliganSignAcc 56.9%`, 440판 단독 `+30승` 확인)를 Gen 28 풀버퍼 가치·정책망(`294,788`샘플, `valMSE 0.2661`, `valAcc 77.7%`)과 결합해 **Gen 29**(**393.8 KB**, `184/44/48`차원, 누적 46,000판, 정적 `160/65 dyn=OFF`)로 최종 승격.
  - `AiNeuralModelTests.cs`, `AiPhaseOneOverhaulTests.cs`, `docs/{pve_ai,antigravity_handoff,ai_training_and_extension_guide}.md`: `PackageF_*` 테스트 2건 및 실측 문서 반영.
- **검증(Gen 29 `160/65 dyn=OFF`, 수정 42덱 기준)**:
  - **Unity EditMode (`C:\After333Validation`, `editmode_stage3_final_gen29.xml`)**: 신규 `PackageF_*` + Gen 29 실파일 로드(`HasMulliganHead==true`) 포함 AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` **423/423 PASS**.
  - **.NET 8 Release 빌드 & 회귀**: `PvpServer` / `AiTrainer` / `AiChecks` 오류 0, `--opening-gold-only`·`--pve-ai-decks-only`·`--timed-bomb-only`·`--nuclear-only`·`--active-effects-only` PASS, `git diff --check` 경고 0.
  - **`--mulligan-ab-only` (200판, 동일 가치·정책망)**: **분기 손패(148/200) `52.0%` (77W-71L)**, 평균 교체 `학습형 2.12 vs 휴리스틱 1.64`.
  - **비대칭 기준 상대 440판 합산**: Gen 28 `299/440 (68.0%)` → **Gen 29 `307/440 (69.8%, 역대 최고! 학습형 멀리건 단독 +12승/+2.8%p)`**; **구 AI 280판 합산 `204/280 (72.9%, 역대 최고 +3.3%p)`**.
  - **`--ai-benchmark-only` (240판, 불법 명령·상태 오염 0건)**: **vs 구 3-Beam `69.2% → 70.8%` (85W-35L, 카탈로그 `68.1%` · 신규 `75.0%`, 턴당 `37.80ms`, median `0.16ms`)** · **vs Phase-1 `64.2%` (77W-43L, 카탈로그 `63.9%`, 캐시 `42.4%` 역대 최고, median `0.14ms`, 턴당 `30.18ms`)**.
  - **`--replay-losses` (156판)**: **Suite A `60.0% → 75.0%` (30W-10L)** · **Suite B `55.0% → 65.0%` (26W-14L)** · **Suite C `62.5% → 70.0%` (28W-12L)** · Suite D `27.8%`.
  - **`--loss-audit` (228판)**: **Cohort 1 `73.3% → 74.2%` (89W-31L, 역대 최고!, `ppUnused 0.03`, `repWaste 0.17`, `drain 0.01`, `emptyT1-3 0.09`)**, **Cohort 2(기계) `40.7% → 41.7%` (45W-63L)**.
  - **`--deck-balance-only` (42덱 504판, `69.8s`, 불법 명령 0건)**: **기계 `38.9% → 40.3%`**, **`StdDev 14.3% → 13.0%`**, `25% 미만 0개`.
  - **`--real-meta-audit` (336판, 동세대 양측 vs 실유저 18덱)**: **`32.7%` (110W-226L, 역대 최고, 50%+ 12덱, `mixed-07`/`mixed-08` 각 `75.0%`)**.
- **다음 행동**: 사용자 확인 후 ① 격리 DB 통합 검사(`RunIsolatedRunAuthorityChecks.ps1`) → 커밋/푸시 및 Lightsail 운영 배포 준비, 또는 ② 기계/야수 하위권 덱 추가 보강 여부 결정. (예약 해제.)

## 2026-12-09 — 로그인 창 약관·만 14세 동의(서버 기록), 계정 삭제, 약관·방침 웹 페이지 초안 · 운영 서버 배포 (CC-20261209-02)

- **사용자 결정**: 높음·중간 항목 모두 진행. 웹 페이지 Cloudflare Pages(after333.com), 본문은 초안 후 사용자 검토, 링크는 웹 페이지 열기, 만 14세 확인 포함, 동의 기록은 처음부터 서버, 계정 삭제는 확인 후 즉시. 상세·운영 절차: [약관·계정 삭제](docs/legal_consent_and_account_deletion.md).
- **서버**: 마이그레이션 `0028_account_consents_and_deletion.sql`(`account_consents`, `accounts.deleted_at`), `Auth/LegalDocumentSettings.cs`(버전·주소 환경변수), `Auth/GuestAuthService.AccountLegal.cs`(동의 조회/기록, Google 로그인 시 동의 동시 기록, 계정 삭제: 진행 중 전투 거부·지갑/카드/카드팩 ledger 후 비움·런 abandoned·Google 연결/세션 삭제·익명화), `Program.cs`(`GET/POST /account/consent`, `POST /account/delete`, `/server/status`의 `Legal`, 오류 코드 상태값), `AuthDtos.cs`. 격리 검사 `RunAuthorityChecks/AccountLegalChecks.cs` + `-AccountLegalOnly`.
- **앱**: `AccountLoginGateView` 재설계(동의·만 14세 체크, 링크 글자, 흰색 Google 버튼·공식 G 로고 자리, 약관 동의 모드, 픽셀 패널, 배경 덜 가림, 오류 색), `GameStartSceneController.Legal.cs`(동의 확인·저장·계정 삭제), 자동 Google 로그인은 기기 동의 후에만, `LegalDocuments`/`LocalConsentStore`, `GuestAuthClient`(동의·삭제 API, `/auth/google` 동의 전달), 설정 메뉴 `계정 삭제`(확인 2회), `AccountErrorMessages`(동의·삭제 오류).
- **웹**: `Web/after333.com/`(약관·개인정보 처리방침·계정 삭제 안내 초안, 공통 CSS, `_headers`). **자리표시자([운영자 이름]·[문의 이메일]·[시행일] 등) 교체와 사용자 검토 후 게시**.
- **검증**: 서버 Release 빌드 오류 0. 격리 DB `RunIsolatedRunAuthorityChecks.ps1 -AccountLegalOnly` **4개 그룹 PASS**(동의 버전·만 14세 검증, 상태 HTTP, 전투 중 삭제 거부, 삭제 익명화·ledger·토큰 무효화). 격리 Unity EditMode 13개 클래스 **175/175 PASS**(`TestResults/cc1209b_legal.xml`, 신규 `GameStartLegalConsentTests` 7개). 새 경고 없음.
- **운영 배포 (`2026-12-09 12:21 KST`, `Lightsail_20261209_121920`, 사용자 요청 '서버 배포 진행')**: 배포 전 서버 측 검증 덤프 백업 `/home/ubuntu/after333-db-backups/Live_20261209T031807Z_M0mS5F`(214 MB, 전체 읽기 OK, 외부 사본은 21시 예약 백업) · 같은 릴리스 빌드로 전체 격리 DB 검사 **136개 + 실제 재시작 복구 PASS** → `/opt/after333/releases/Lightsail_20261209_121920`(`root:after333`, `750/640`) → `/opt/after333/current`, `after333.service` 재시작(직전 `Lightsail_20261209_104727` 롤백용 보존). 기동 로그: **마이그레이션 `0028_account_consents_and_deletion` 적용**, `cards.json` 검증 통과, 42 고정 덱, 신경망 gen 29 로드. 공개 검증: `TestServerEndpoint.ps1` PASS(health Ok, status Ok db=Ok cards=118, WSS 연결), `/server/status`의 `Legal`(버전 2026-12-09·after333.com 주소) 확인, `GET /account/consent` 무토큰 401, `POST /account/delete` 확인 단어 없음 400. 웹 페이지는 아직 미게시(링크 주소는 게시 전까지 열리지 않음), 앱 재빌드 필요.
- **남은 일(사용자)**: Google 공식 G 로고 파일 넣기, 웹 본문 검토·자리표시자 교체·Cloudflare Pages 게시, 앱 빌드, Unity에서 시작 씬 저장(로그인 창 구조 반영). 실기기 미확인.

## 2026-12-09 — 앱 로그인 Google 전용: Game ID 가입·로그인 제거 (CC-20261209-01)

- **사용자 결정**: 로그인은 Google 같은 SNS만, 아이디/비밀번호/닉네임 가입·로그인은 제거. 기존 Game ID 계정은 **지금 완전히 제거**(앱에서 접속 불가 수용, Google 연결·이전 없음). 서버 `/auth/register`·`/auth/login`은 **유지**(RunAuthorityChecks·LoadChecks·PowerShell 테스트 스크립트용). Google 외 SNS 추가는 '새 로그인 제공자' 보류 항목.
- **수정**: `AccountLoginGateView`는 제목·상태·`Google로 로그인`만 남김(기존 씬의 `GameIdInput`·`PasswordInput`·`DisplayNameInput`·`LoginButton`·`RegisterButton`은 실행/편집 시 자동 제거, 패널 760×380으로 1회 재배치 후 Inspector 수정 유지). `GameStartSceneController`의 Game ID 가입/로그인 흐름·옛 Game ID 패널 코드·관련 직렬화 필드 31개 삭제, 안내 문구를 Google 기준으로 변경. 클라 `GuestAuthClient.RegisterGameIdAsync/LoginGameIdAsync`, `GameIdAuthRequest/Response`, `AccountSessionState.ApplyGameIdAuthResponse` 삭제. CC-20261208-08의 지난 로그인 방법 기억(`LastLoginMethodStore`)은 로그인 방법이 하나뿐이라 삭제. `AccountErrorMessages`에서 Game ID 오류·문맥 제거. `GameIdRegistrationRules.cs`는 서버 링크 파일이라 유지. 서버 코드 변경 없음.
- **사용자 확인 필요**: 열려 있는 Unity 에디터에서 시작 씬을 다시 검증하면 옛 Game ID 입력란이 지워지며 씬이 '수정됨'이 된다. 확인 후 저장(Ctrl+S)하면 씬 파일에서도 정리된다(저장하지 않아도 실행 시 자동 제거).
- **검증**: 격리 `C:\After333Validation` EditMode 12개 클래스 **168/168 PASS**(`TestResults/cc1209_googleonly.xml`, 신규 `LoginGate_IsGoogleOnly_AndRemovesOldGameIdControls` 포함). 새 경고 없음(기존 `CombatLogTextView` 경고 1건만). Play 화면·실기기 Google 로그인·서버 배포는 미확인/불필요(서버 무변경).

## 2026-12-08 — 시작 화면 추가 개선: 지난 로그인 방법·서버 공지·배경 반딧불 (CC-20261208-08, 씬 전환 페이드는 롤백)

- **사용자 요청**: 추가 추천 2·3·4·7번 진행. 1번(설정 메뉴 버전·약관·문의)은 정식 출시 직전으로 보류([보류 사항](docs/conversation_decisions.md)). 7번은 시험 적용이며 별로면 롤백.
- **수정**:
  - 2 씬 전환 페이드(`SceneTransition`)는 적용 후 **사용자 요청으로 롤백**: 파일 삭제, 상점·보유 카드·드래프트·설정 메뉴의 씬 이동을 원래 `SceneManager.LoadScene`으로 되돌림(해당 파일은 이 작업 전 상태와 동일).
  - 3 `LastLoginMethodStore`: Game ID/Google 로그인 성공 시 방법과 Game ID(비밀번호 아님)를 기기에 저장(만료·로그아웃 후에도 유지). 로그인 창은 해당 버튼에 금색 테두리와 `(최근)`, Game ID는 빈 칸일 때만 미리 채움. 자동 로그인 만료 문구도 지난 방법을 안내.
  - 4 서버 `Notices/ServerNoticeProvider.cs` + `/server/status`의 `Notice`(공지 파일, 재시작 불필요, 만료 시각 지원) / 클라 `ServerNoticeDto`·`StartNoticeCache`·`StartNoticeBanner`(위쪽 가운데 띠, 로그인 창 위, X로 이번 실행 숨김). 서버가 멈췄을 때 연결 실패 화면에 마지막 공지 표시. 운영 방법: [Lightsail 운영](docs/lightsail_operations.md).
  - 7 `StartBackgroundAmbience`(시험): 사용자 피드백으로 포털·폭포 연출을 빼고 **금색 반딧불만** 왼쪽 숲 7개·오른쪽 정원 6개(불투명 정사각 픽셀, 4단위 격자·초당 10단계, 배경 크롭을 따라 위치). **롤백**: 씬의 `GameStartSceneController` → `Enable Background Ambience` 끄기(즉시), 또는 `StartBackgroundAmbience.cs`·`EnsureBackgroundAmbience` 호출 제거.
- **'서버에 연결하는 중' 안내창 제거(CC-20261208-07 5번 후속)**: 다른 씬에서 시작 화면으로 돌아올 때마다 뜨던 문제를 사용자가 지적 → 사용자 결정으로 '연결하는 중' 창은 완전히 제거. 평상시 계정 확인은 예전처럼 아무 창도 띄우지 않고, 연결 화면은 **저장된 로그인이 있는데 서버에 연결할 수 없을 때만** 표시(재시도 중 문구 `다시 연결을 시도하고 있습니다`). 지갑 `-` 표시도 연결 불가 때만, 계정 패널은 확인 중에도 아는 이름·런 정보를 유지. 재검증: 관련 7개 클래스 **89/89 PASS**(`TestResults/cc0808c_noconnecting.xml`, 신규 `OrdinaryAccountCheck_ShowsNoConnectingDialog_AndKeepsKnownCard` 포함).
- **배경 크롭 변경(CC-20261208-07 7번 후속)**: 사용자 요청으로 20:9처럼 배경보다 넓은 화면에서는 **위쪽은 자르지 않고 아래만** 자른다(`CoverImageMeshEffect.CalculateCoverCrop`의 세로 크롭 위쪽 고정). 4:3처럼 좁은 화면은 좌우를 고르게 자르는 동작 유지.
- **파일**: 신규 `Presentation/{StartNoticeBanner,StartBackgroundAmbience}.cs`, `Application/Accounts/LastLoginMethodStore.cs`, `Tests/EditMode/GameStartExtraImprovementTests.cs`(+meta 각각), 서버 `Server/Project333.PvpServer/Notices/ServerNoticeProvider.cs`. 수정 `GameStartSceneController{,.Connection}.cs`, `AccountLoginGateView.cs`, `StartConnectionOverlay.cs`, `CoverImageMeshEffect.cs`(위쪽 유지 크롭), `GuestAuthClient.cs`(DTO), 서버 `Program.cs`(공지 생성·`/server/status` 한 줄), `docs/lightsail_operations.md`. 씬 파일 변경 없음.
- **검증**: 격리 `C:\After333Validation` EditMode 15개 클래스(신규 `GameStartExtraImprovementTests` 5개 + 시작 화면·로그인·지갑·선물함·튜토리얼·편집 씬·드래프트·상점 관련) **193/193 PASS**(`TestResults/cc0808_startextra.xml`). 서버 Release 빌드 오류 0. 로컬 루프백 서버(DB 없음, 임시 공지 파일)로 `/server/status`의 `Notice` 표시·파일 삭제 시 `null`을 재시작 없이 확인. `git diff --check` 경고 0. Play 화면의 실제 배경 연출 모양, 실기기, 운영 서버 배포는 미확인/미실행. **후속(페이드 롤백·위쪽 유지 크롭·반딧불만)** 재검증: 관련 12개 클래스 **139/139 PASS**(`TestResults/cc0808b_followup.xml`), `git diff --check` 경고 0.

## 2026-12-08 — 시작 화면 UI/UX 개선: 로그인 보존·오류 문구·연결 화면·계정 패널·배경·뒤로가기·지갑 (CC-20261208-07)

- **사용자 요청**: 시작 화면 분석 추천 중 1·3·4·5·7·14·15·16번 진행. 2·6·8·9·10·11·12·18번 제외. 13번(구버전 업데이트 요구)은 정식 출시 전 다른 게임 사례를 참고해 진행하기로 보류([보류 사항](docs/conversation_decisions.md)). 17번은 사용자가 미사용 배경 후보 8개를 다른 저장소로 옮김(`StartScene` 폴더의 삭제 표시는 사용자 변경).
- **수정**: 일시적 연결 실패·시간 초과·5xx에는 저장된 로그인을 지우지 않고 자동 재시도(5·10·20·30초), 서버 오류 코드의 한국어 안내, 시작 연결 오버레이, 플레이어용 계정 패널(이름·런 승패, 진단은 개발 스위치), 배경 비율 유지(UV 크롭), 선물함 열린 상태의 뒤로가기, 지갑 천 단위 구분·탭→상점·길게 누르기 안내, 시작 화면 초기화 1회화·OS 폰트 캐시·편집 모드 불필요한 씬 수정 표시 제거. 상세: [최근 인계](docs/antigravity_handoff.md).
- **파일**: 신규 `Application/Accounts/AccountHttpException.cs`, `Presentation/{AccountErrorMessages,StartConnectionOverlay,CoverImageMeshEffect,WalletShortcut,GameStartSceneController.Connection}.cs`, `Tests/EditMode/GameStartUxImprovementTests.cs`(+meta 각각). 수정 `GameStartSceneController{,.TutorialPractice}.cs`, `AccountLoginGateView.cs`, `AccountWalletView.cs`, `GiftInboxController.cs`, `Settings/GlobalSettingsMenuController.cs`, `GuestAuthClient.cs`, `ServerRunClient.cs`, `AccountWalletViewTests.cs`(천 단위 기대값). 씬·서버 파일 변경 없음.
- **검증**: 격리 `C:\After333Validation` EditMode 14개 클래스(신규 `GameStartUxImprovementTests` 10개 + 시작 화면·로그인·지갑·선물함·튜토리얼·편집 씬 관련) **187/188 PASS**(`TestResults/cc0807_startux.xml`). 실패 1건 `GameStartTutorialEntryTests.EntryCanvasDrawsAboveLoginGateWithoutFullScreenRaycastBlocker`는 튜토리얼 버튼(5001)이 로그인 창(29995) 위에 있기를 기대하는 오래된 테스트로, 2026-10-22 결정(로그인 창이 튜토리얼을 가림)·변경하지 않은 정렬값과 충돌하는 **기존 실패**였다 → 사용자 요청으로 테스트를 현재 결정에 맞게 고침(이름 `EntryCanvasStaysBelowLoginGateWithoutFullScreenRaycastBlocker`, 튜토리얼 정렬이 메뉴(0)보다 위·로그인 창보다 아래인지 검사). 재실행 `GameStartTutorialEntryTests` **10/10 PASS**(`TestResults/cc0807_tutorialentry.xml`), 관련 전체는 188/188. 첫 실행은 문자열 줄바꿈 컴파일 오류 → 수정 후 재실행. `git diff --check` 경고 0. Play 화면·실기기·실제 서버 장애 상황 미확인, 클라이언트 전용(서버·DB 변경 없음).

## 2026-12-08 — 수정 42덱 4차 반영 및 3계층 혼합 8,000판 League 자가대국 Gen 28 승격 (AG-20261208-14)

- **요청(사용자 확정)**: 사용자가 `docs/pve_ai_deck_drafts.md`에서 수정한 고정 42덱(39개 덱 보강)을 반영한 뒤, 수정 42덱(55%) + 실확률 시뮬레이션 드래프트(25%) + 실유저 12/4+ 5승+ 18덱(20%) 혼합 자가대국으로 새 메타에 맞춘 가치망 재학습·검증 진행(운영 서버 배포는 추후 확정 시 진행).
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 미배포)**:
  - `docs/pve_ai_deck_drafts.md`·`docs/pve_ai_deck_drafts.json`·`Server/Project333.PvpServer/Data/pve_ai_decks.json`: 사용자 수정 39개 덱 반영(`machine-08`·`beast-05`·`mixed-09`의 `욕망의 항아리` 3곳은 `욕망의 단지`로 교정, `--pve-ai-decks-only` PASS). 42덱 수정 단독으로 실유저 18덱 상대 336판 승률 **`25.9% → 31.8%` (+5.9%p)**, 50%+ 덱 `0 → 10개`, 0승 덱 `2 → 0개`, 드로우 격차 `-2.8 → -1.2장` 개선.
  - `Server/Project333.AiChecks/AiOverhaulBenchmarkChecks.cs`: `--real-meta-audit`를 덱당 8판(총 336판)·42종 전체 승률 순위 출력으로 확장.
  - `Assets/Project333/Resources/Project333/Data/ai_value_model.json`: 수정 42덱 + AI 전술 수정 4건(`AG-20261208-13`) 반영 상태에서 **5세대 × 1,600판 = 8,000판**(`32.6분`, Gen 23 웜스타트, League Pool Gen 4·9·13·18·23+) 학습 → **Gen 28** 승격(**372.9 KB**, `184/44`차원, 누적 44,400판, **`valMSE 0.2661` · `valSignAcc 77.7%` 역대 최고**, 정적 `160/65 dyn=OFF` 유지).
  - `docs/pve_ai.md`, `docs/antigravity_handoff.md`, `docs/ai_training_and_extension_guide.md`: Gen 28 학습·A/B 비교 결과 반영.
- **검증(동일 수정 42덱 기준 Gen 23 vs Gen 28 비교)**:
  - **Unity EditMode (`C:\After333Validation`, `editmode_gen28.xml`)**: Gen 28 실파일 로드 포함 AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` **421/421 PASS**.
  - **.NET 8 Release 빌드 & 회귀**: `PvpServer` / `AiTrainer` / `AiChecks` 오류 0, `--opening-gold-only`·`--pve-ai-decks-only`·`--timed-bomb-only`·`--nuclear-only`·`--active-effects-only` PASS, `git diff --check` 경고 0.
  - **비대칭 기준 상대 합산 440판**: Gen 23 `285/440 (64.8%)` → **Gen 28 `299/440 (68.0%, +3.2%p / +14승)`**.
  - **`--ai-benchmark-only` (240판, 불법 명령·상태 오염 0건)**: **vs 구 3-Beam `65.8% → 69.2%` (83W-37L, 카탈로그 `61.1% → 68.1%` [+7.0%p], 턴당 `44.88→39.85ms`, median `0.16ms`, 캐시 `41.2%`)** · **vs Phase-1 `68.3%` (82W-38L, 카탈로그 `66.7% → 70.8%` [+4.1%p], 턴당 `38.33→31.05ms`)**.
  - **`--replay-losses` (156판)**: Suite A `60.0%` · Suite B `52.5% → 55.0%` · Suite C `60.0% → 62.5%` · **Suite D `30.6% → 44.4%` (+13.8%p, 16-20)** (합산 `51.3% → 55.8%`).
  - **`--loss-audit` (228판)**: **Cohort 1(vs 구 AI 120판) `64.2% → 73.3%` (88W-32L, +9.1%p 역대 최고!, `trapUnAff/g 1.64→1.18`[-28%])**, Cohort 2(기계 108판) `40.7%` (`drain/g 0.15→0.03`[-80%], `trapUnAff/g 2.88→1.26`[-56%], `ppUnused/g 0.20→0.08`[-60%]).
  - **`--real-meta-audit` (336판, 동세대 Gen 28 양측 대결)**: `31.5%` (106W-230L, `LateRamp 0.32→0.26`[-19%], `TrapUnAff 1.48→1.26`[-15%]).
  - **`--deck-balance-only` (42덱 504판, 불법 명령 0건)**: 잡덱 `57.9%` · 주문력 `53.5%` · 무림 `53.5%` · 오크 `52.8%` · 야수 `45.1%` · **기계 `37.0% → 38.9%` (+1.9%p)**, `StdDev 14.3%`.
- **다음 행동**: 사용자 확인 후 ① 추가 AI 고도화(3단계 학습형 멀리건 등) 또는 하위 덱 보강 여부, ② 원할 때 격리 DB 통합 검사(`RunIsolatedRunAuthorityChecks.ps1`) → 커밋/푸시 및 Lightsail 운영 배포 진행. (예약 해제.)

## 2026-12-08 — 전장 소환물 스탯 띠 공격력 왼쪽·체력 오른쪽 (CC-20261208-06)

- **사용자 요청**: 전투씬 소환물 스탯 띠에서 하트+체력은 오른쪽, 공격력 아이콘+공격력은 왼쪽으로 위치 교체.
- **수정**: `TileTextView.ApplyStatBarLayout`에서 배치 순서만 교체(공격 종류 아이콘 → 공격력 → 하트 → 체력). 가운데 정렬·축소·공격 가능 점 자리·환술 아이콘은 그대로. 테스트 `OccupantAttackReadyIndicatorTests.AssertCenteredStatGroup`을 새 순서(왼쪽 끝 공격 아이콘, 오른쪽 끝 체력)로 갱신하고 좌→우 순서 검사 추가.
- **검증**: 격리 Unity EditMode 스탯 띠·주문력·능력치 증가·타일 교체·환술·타일 카드 미리보기 6개 클래스 **56/56 PASS**(`TestResults/statswap.xml`). Play 화면·실기기 미확인. 클라이언트 전용(서버 영향 없음). (예약 없이 바로 진행, 기록으로 대체.)

## 2026-12-08 — Suite D 정밀 진단(`--real-meta-audit`) 및 AI 전술/멀리건 4건 개선 (AG-20261208-13)

- **요청(사용자 확정)**: Suite D(실유저 12/4+ 5승+ 18덱 상대 42덱 25% 승률) 원인 진단 후, 고정 42덱은 원형 유지하고 코드로 확인된 AI 전술/멀리건 결함 4건만 수정·검증.
- **진단 결과 (`--real-meta-audit` 168판, 42덱×4판 vs 실유저 18덱)**:
  - **고정 42덱 구조 격차(미수정 유지)**: 구 희귀도 할당제 유산(`C:10/U:10/R:8/Unq:4` vs 실유저 `C:20.3/U:8.1/R:2.4/Unq:1.2`, 건물 4.6 vs 1.2, 램프 7.9 vs 3.9, 드로우 0.9 vs 2.5, 트랩 1.9 vs 0.6)으로 동일 AI 대결 시 실유저 덱이 판당 약 4.0장 더 많은 카드를 전개(`평균 드로우 19.4~19.8 vs 16.1~16.7`, `잔여 손패 4.60 vs 5.61`).
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 미배포, 42덱 및 `ai_value_model.json` Gen 23 무변경)**:
  - `AiActionGenerator.cs`, `AiPositionEvaluator.cs`: ① 활성 드로우 엔진(`FlyingEyes` +5 / `FlyingEye`·`ScoutDrone`·`Inn` +4)을 주문·일반공격·광역 대상 최우선 순위에 편입하고 보드 가치 보강(덱 ≤2장 시 피로 감가). ② `BigFinisherReadinessValue`의 실제 `cards.json` 비용 오류 교정(`RedDragon` 10·`Blue/GreenDragon` 9·`Meteor` 7) + 무림 `Qi` 피니셔(`Gu` 10·`Gwangma` 8·`FormlessPoision` 7·`GaebangChief` 7) 1턴 절약 추가(`6턴+`·제거 주문은 실제 적 대상 존재 시에만 발동해 초반 골드 묵히기 차단), `PublicCivilizationHandThreatPenalty`의 `Meteor` 임계치 `10→7` 교정. ③ 17턴+ 램프 감가 강화(`Turn>=17`, `0.055/턴`, 하한 `0.35`) 및 `PersistentResourceSpell`(`만년설삼`) 감가 연동.
  - `AiMulliganPolicy.cs`: ④ 설치비 0인 반응형 중후반 트랩(`IllusionArray`, `TrapMirrorField`, `IronDome`, `ExplosiveReactiveArmour`, `TrapReturn`, `ReboundingQi`)을 오프닝 멀리건에서 교체(1코 선제 `SummonTrap`만 최대 1장 허용).
  - `Server/Project333.AiChecks/{Program,AiOverhaulBenchmarkChecks}.cs`: `--real-meta-audit`(42덱×4판 = 168판 실유저 18덱 테마·덱별 진단) 추가.
  - `AiPhaseOneOverhaulTests.cs`: `SuiteDTacticalFixes_DrawEnginePriority_QiFinisherSave_LateRampDecay_AndTrapMulligan` 회귀 테스트 추가.
  - `docs/pve_ai.md`, `docs/antigravity_handoff.md`: 진단 및 전후 실측 기록.
- **검증(기존 Gen 23 모델 유지)**:
  - **Unity EditMode (`C:\After333Validation`, `editmode_suited_tactical_final.xml`)**: AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` **421/421 PASS** (실패 0).
  - **.NET 8 Release 빌드 & 기본 회귀**: `PvpServer` / `AiTrainer` / `AiChecks` 오류 0, `--opening-gold-only`·`--pve-ai-decks-only` PASS, `git diff --check` 경고 0.
  - **`--ai-benchmark-only` (240판, 불법 명령·상태 오염 0건)**: **vs 구 3-Beam `66.7% → 72.5%` (87W-33L, +5.8%p 역대 최고! 카탈로그 `72.2%` · 신규 `72.9%`, 캐시 `41.8%`, `lethalSolver=83`)** · **vs 핫픽스 Phase-1 `66.7%` (80W-40L)** → 합산 **`167/240 (69.6%)` 역대 최고**.
  - **`--replay-losses` (156판)**: Suite A `70.0%` (28-12, `TRAP_UNAFFORDABLE` `51→23`[-55%]) · **Suite B `70.0% → 75.0%` (30-10, 역대 최고, `EMPTY_TURN_PASS` `20%`)** · Suite C `45.0% → 50.0%` (20-20).
  - **`--loss-audit` (228판)**: Cohort 1 `60.8%` (`drain/g 0.00`, **`trapUnAff/g 3.50→1.86`[-47%]**, `emptyT1-3 0.20→0.14`), **Cohort 2(기계 108판) `35.2% → 42.6%` (+7.4%p, `drain/g 0.01`, `trapUnAff/g 4.06→2.58`[-36%])**.
  - **`--real-meta-audit` (168판, 동세대 AI 양측 적용)**: `LateRamp(T16+)/g` **`0.39 → 0.23` (-41.0%)**, `TrapUnAff/g` **`2.64 → 2.18` (-17.4%)**, 실유저 `Avg CardsDrawn` `19.8 → 19.4` (승률 `25.0%`는 42덱 원형 유지 시의 덱 구조 격차 확인).
  - **`--deck-balance-only` (42덱 504판, 불법 명령 0건)**: 5테마 `50.0%~54.9%`, 기계 `39.4%` (`machine-08` `33.3%`), `StdDev 14.2%`, `HIGH=4 / LOW=4`.
- **다음 행동**: 사용자 확인 후 ① 필요 시 현 엔진 기준 3단계(학습형 멀리건 또는 42덱 추후 손질) 검토, ② 원할 때 격리 DB 통합 검사(`RunIsolatedRunAuthorityChecks.ps1`) → Lightsail 운영 배포 진행. (예약 해제.)

## 2026-12-08 — 2단계 AI 패키지 E — 3계층 혼합 드래프트(55/25/20, 실유저 12/4+ 18덱) · 184차원 공개 위협 모델 · 페이즈 블렌드 A/B · Gen 23 재학습 (AG-20261208-12)

- **요청(사용자 확정)**: 2026-12-04 KST 이후 `wins >= 5` 실제 플레이어 완성 33장 드래프트 덱(18개, 익명) + 실확률 시뮬레이션 드래프트(25%) + 고정 42덱(55%) 3계층 혼합 자가대국, 공개 문명 손패 위협 모델(`184`차원), 페이즈 동적 블렌드 A/B 및 8,000판 재학습 진행(운영 서버 배포는 추후 확정 시 진행).
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 미배포)**:
  - `AiStateFeatureExtractor.cs`, `AiNeuralValueModel.cs`, `AiPositionEvaluator.cs`: 상태 특징 `176→184`차원 하위호환 확장(`LegacyFeatureCount176 = 176`, `[176..183]` 임박 `TimedBomb`+`NuclearPowerPlant` 연쇄 피해·상대 공개 정보[자원/전장/지속효과/공개 무덤 `Player.Discard`만 사용, 손패 ID·덱·트랩 완전 비참조] 기반 무림 `Gu`/과학 `Nuclear`/판타지 `Meteor` 위협·유동 자원 격차·AI 트랩 실전 방어 커버리지·페이즈 긴박도) 및 `PublicCivilizationHandThreatPenalty` 추가(`AiOwnMasterHpBandTests`·`AiTrapTests` 계약 100% 보존).
  - `AiDecisionService.cs`, `AiConcurrencyGate.cs`: `UseDynamicPhaseNeuralBlend` 및 `ComputePhaseNeuralScale`(0.85×/1.05×/0.80×, 고정 `ownMasterExposureHp`) 추가 후 실측 A/B로 정적 `160/65 (dyn=OFF)` 우위를 확인해 기본값 확정.
  - `Server/Project333.AiTrainer/{DraftDeckPool,SelfPlayGameRunner,Program}.cs`, `Server/Project333.AiChecks/AiOverhaulBenchmarkChecks.cs`: `--player-decks` 익명 덱 로더(현행 `cards.json` 33장·`IncludeInDraft`·전설/장수·삭제 카드 전수 검증+중복 제거+승수 가중), `DraftRarityWeights(66/20/10/4%)` 3지선다 시뮬레이션 드래프트(집중형 50%/다문명 굿스터프 50%), 55/25/20 3계층 혼합 자가대국 및 `--replay-losses` Suite C 고도화·Suite D(실유저 18덱 36판) 신설.
  - `Assets/Project333/Resources/Project333/Data/ai_value_model.json`: 5세대×1,600판 = **8,000판**(`32.0분`, Gen 18 웜스타트, League Pool Gen 4/9/13/18+) 재학습 → **Gen 23** 승격(**373.6 KB**, `184/44`차원, 누적 36,400판, `valMSE 0.2754`, `valSignAcc 76.9%`, **`policySignAcc 75.0%` 역대 최고**).
  - `AiNeuralModelTests.cs`, `AiPhaseOneOverhaulTests.cs`, `docs/pve_ai.md`, `docs/antigravity_handoff.md`, `docs/ai_training_and_extension_guide.md`: 184차원/176차원 호환·`PackageE_*` 테스트 및 읽기 전용 익명 덱 추출 런북 문서화.
- **검증(Gen 23, `160/65 dyn=OFF` 최종 확정)**:
  - **Unity EditMode (`C:\After333Validation`, `editmode_package_e_final_gen23.xml`)**: Gen 23 실파일 로드 포함 AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` **420/420 PASS**.
  - **.NET 8 Release 빌드 & 회귀**: `PvpServer` / `AiTrainer` / `AiChecks` 오류 0, `--opening-gold-only`·`--pve-ai-decks-only`·`--timed-bomb-only`·`--nuclear-only`·`--active-effects-only` PASS, `git diff --check` 경고 0.
  - **직전 Gen 18 대비 100판 미러**: **Gen 23 (`dyn=OFF`) `54.0%` (54W-46L)** (참고: `dyn=ON`은 `44.0%`로 열세).
  - **`--ai-benchmark-only` (240판, 불법 명령·상태 오염 0건)**: **vs 구 3-Beam `66.7%` (80W-40L, 캐시 `42.1%` 역대 최고, median `0.15ms`, 턴당 `34.56ms`)** · **vs 핫픽스 Phase-1 `66.7%` (80W-40L, Gen 18 `56.7%` 대비 +10.0%p, 턴당 `29.32ms`)**.
  - **`--replay-losses` (156판)**: **Suite A(vs 구 AI) `77.5%` (31W-9L, 역대 최고)** · **Suite B(vs Phase-1) `70.0%` (28W-12L)** · Suite C(42 vs 실확률 드래프트) `52.5%` · Suite D(42 vs 실유저 18덱) `25.0%` (`BLUNDER_V_DROP` `74.1%→66.7%`).
  - **`--loss-audit` (228판)**: Cohort 1(vs 구 AI 120판) `65.0%` (78W-42L, `drain/g 0.03`, `ppUnused/g 0.07`), Cohort 2(기계 108판) `35.2%` (38W-70L).
  - **`--deck-balance-only` (42덱 504판, `69.4s`, 불법 명령 0건)**: 전 6테마 `41.7%~56.2%`, **`StdDev 11.6%`**, `25% 미만`/`80% 이상` **0개**.
- **다음 행동**: 사용자 확인 후 ① 3단계(42덱 중 하위 기계/야수 덱 점검 또는 학습형 멀리건/추가 전술) 진행 여부, ② 원할 때 격리 DB 통합 검사(`RunIsolatedRunAuthorityChecks.ps1`) → Lightsail 운영 배포 여부 결정. (예약 해제.)

## 2026-12-08 — 피해 0(막힘·무적) 마법·효과 피해도 전투 기록에 남김 (CC-20261208-05)

- **사용자 결정**: 피해량이 0이어도 전투 기록이 생기도록. 일반 공격 줄의 기존 규칙을 따른다 — 방어력·봉인 등으로 **막힘** = 피해량 0·체력 `100→100`(카드형 배지 `0`), **무적** = 방어 표시(`TargetDamagePrevented`, 배지 `방어`, 문장 `(…, 방어됨)`). 회복 0은 기록하지 않고, 불굴(HP 1 유지) 패킷은 기존 `불굴 발동` 줄로만 남긴다.
- **원인**: 서버 `BattleSession.AppendValueChangeCombatLogs`가 `Amount > 0`인 `DamageApplied`/`HealingApplied`만 기록해, 회색 0 팝업(`IsBlocked`)과 무적(`InvinciblePrevented`) 이벤트가 버려졌다.
- **수정**: 서버 `BattleSession.cs` — `IsLoggableValueChange`(피해: `Amount > 0` 또는 막힘, 무적은 항상, 회복: `Amount > 0`), 무적 이벤트도 같은 피해 묶음으로 묶어 광역 미리보기에 함께 표시, `AppendDamageCombatLog`가 무적 이벤트를 받아 `TargetDamagePrevented = true`, 피해 0 줄과 그 대상 미리보기는 다른 패킷으로 제거됐어도 처치로 표시하지 않음. 공용 `BattleValuePopupRecorder` — `IsLoggedDamagePacket` 추가, 다회 발동 대체 줄(`PersistentEffectTriggered`)은 막힘·무적 줄이 이미 `(n/전체)`로 남으면 만들지 않음(대상이 아예 없을 때만). `TutorialCombatLogRecorder`도 같은 조건. DTO·클라이언트 표시 코드는 변경 없음(카드형 줄은 이미 `0`/`방어` 배지 지원).
- **테스트**: `AiChecks/CombatLogPreviewChecks.RunZeroDamageEffectLogChecks`(실제 `BattleSession`: 마법 방어 50 유닛·무적 유닛만 있는 열에 파이어월 → 1/3·2/3 각 막힘 0 줄·무적 방어 줄, 한 묶음 미리보기, 대체 줄 없음, 양쪽 시청자 전달). 새 `ZeroDamageCombatLogTests`(+meta) 3개(도메인 팝업 순번·대체 줄 없음, 튜토리얼 기록, 문장·배지·마스터 핵심 줄 아님). 생화학폭탄 기본 피해 20 변경(CC-20261207-06) 뒤 고정값 25로 남아 있던 `CombatLogSpellValuePreviewTests` 기대값을 `BiochemicalBombRules.BaseDamage`로 수정.
- **문서**: `combat_log_catalog.md` 11절, `conversation_decisions.md`.
- **검증**: 서버 컴파일(`--artifacts-path .\TempBuild\AgentCheck`) 오류 0. `AiChecks` `--combat-log-previews-only`(새 검사 포함)·`--nuclear-only`·`--earthquake-only`·`--meteor-only`·`--timed-bomb-only` 모두 PASS. 격리 Unity EditMode(바꾼 2개 파일+테스트 복사) 신규·다회 발동·카드형 줄·튜토리얼 기록·문장·스펠 수치·파이어월 7개 클래스 **93/93 PASS**(`TestResults/zerodamage2.xml`; 첫 실행 92/93은 위 생화학 기대값 1건). Play 화면·실기기 미확인. 온라인 대전은 새 서버 배포 후부터 반영(DTO 변경 없음, 이전 클라이언트도 표시 가능). (예약 해제.)
- **후속 사용자 결정(같은 날)**: 무적은 배지 `방어` → **`무적`**, 문장 `(100→100, 방어됨)` → **`(100→100, 무적)`**. 다른 방어 표시(무적이 아닌 대상 변경 등)와 이전 기록은 `방어`/`방어됨` 유지.
  - **수정**: 공용 DTO `BattleCombatLogEntryDto.TargetInvinciblePrevented`(새 bool, 기본 false) 추가. 서버 `BattleSession` — 효과 피해 무적 줄과, 선언 대상의 일반 공격이 무적(`InvinciblePrevented`·`NormalAttack`)으로 막힌 공격 줄에 설정, 기록 복제에 복사. `TutorialCombatLogRecorder`(공격·효과 줄), `OnlineBattleConnectionTester`(시점 변환 복사). 클라이언트 `BattleCombatLogEntryFormatter.FormatHpHistory`(`, 무적`), `CombatLogCompactRowModel.ApplyTargetOutcomeBadge`(배지 `무적`, 합친 줄도 같은 경로). 반격이 무적에 막힌 경우는 기존처럼 반격 표시 자체가 없어 범위 밖.
  - **테스트**: `CombatLogPreviewChecks` 무적 줄 플래그·무적 대상 일반 공격 줄 검사 추가, `ZeroDamageCombatLogTests` 문장·배지 기대값 갱신 + 플래그 없는 이전 기록 `방어됨` 유지 + 무적 공격 줄 테스트(4개).
  - **검증**: 서버 컴파일 오류 0, `AiChecks --combat-log-previews-only` PASS, 격리 EditMode(바꾼 5개 파일+테스트 복사) 6개 클래스 **99/99 PASS**(`TestResults/invincible.xml`). 새 DTO 필드는 이전 클라이언트가 무시하므로 함께 배포하지 않아도 오류는 없고, `무적` 표시는 새 서버+새 클라이언트에서만 보인다.

## 2026-12-08 — 1.5단계 AI 긴급 핫픽스 — 킬각/Depth 1 기아 절벽·2-Ply 예산 공정화·장판 재진입·시한폭탄 연쇄·트랩 유보·후반 램프 감가 (AG-20261208-11)

- **요청(사용자 확정)**: 1단계 패배 기보 분석(`AG-20261208-10`)에서 적출된 치명 버그 2건 + 핵심 전술 결함 3건을 2단계 재학습 전 핫픽스로 우선 교정. (운영 서버 배포는 추후 확정 시 진행.)
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 미배포)**:
  - `AiDecisionService.cs`, `AiLethalSolver.cs`: Beam Search의 Depth별 예산 비율(`0.38/0.60/0.79/0.92`)을 킬각 솔버 종료 직후의 **잔여 예산(`beamStartSims`/`beamStartMs`) 기준**으로 분리하고 Depth 1 최소 1개 액션 확장을 보장해 킬각 실패 시 `EndTurn` 기아 절벽 해소(`lethalBudgetMs` `24ms/20%`, `HasLethalUpperBound` 미지불 카드 `+4` 과대추정 및 무유닛 `BioEnhancer` 제거). `RerankWithOpponentBoardReply`에서 `EndTurn`을 `topK[1]`에 우선 배치하고 `TryEvaluate` 예산 미완료 시 즉시 `break`해 미평가 `EndTurn`이 실제 수를 역전하는 비대칭 차단. 같은 턴 장판 탈출 직후 장판 재진입 이동 차단(`MovedOutOfHazardToCoordInSearchPath`).
  - `AiOpponentReplyEvaluator.cs`: 예산 선고갈 및 `step == 0` 중단 시 `TryEvaluate`가 `false`를 반환하도록 보정.
  - `AiPositionEvaluator.cs`: `TimedBomb` 카운트다운 역전(`RemainingTriggers==1` 과소평가) 교정 및 `NuclearPowerPlant` 30 물리 연쇄 폭발 예측(`EvaluateTimedBombChainPressure`), 상대 손패 존재 시 발동 가능 방어 트랩 위협 유보 보너스 보강(`AiTrapTests` `Hand.Count==0` 계약 100% 보존), 18턴+/적 보드 공 55+ 위기 국면의 생산자 램프/생존/보호 가중치 감가(`rampGainScale`, `ownMasterExposureHp` 불변성 유지).
  - `AiPhaseOneOverhaulTests.cs`: `Stage15Hotfix_LethalBudgetIsolation_TimedBombChain_TrapReadiness_AndNoHazardReEntry` 회귀 테스트 추가.
  - `docs/pve_ai.md`, `docs/antigravity_handoff.md`: 핫픽스 변경 및 전후 실측 기록.
- **검증(기존 Gen 18 모델 유지 · 재학습 전 효과 실측)**:
  - **Unity EditMode (`C:\After333Validation`, `editmode_stage15_hotfix.xml`)**: AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` **419/419 PASS** (실패 0).
  - **.NET 8 Release 빌드**: `PvpServer` / `AiTrainer` / `AiChecks` 오류 0, `--opening-gold-only`·`--pve-ai-decks-only`·`--timed-bomb-only`·`--nuclear-only`·`--active-effects-only` PASS, `git diff --check` 경고 0.
  - **`--replay-losses` (120판 전후 비교)**: **Suite A(vs 구 AI 40판 미러) `60.0% → 75.0%` (+15.0%p, 30-10)** · **Suite B(vs Phase-1 40판 미러) `60.0% → 72.5%` (+12.5%p, 29-11)** · **Suite C(vs 드래프트 33장 덱 40판) `60.0% → 70.0%` (+10.0%p, 28-12)**; `TRAP_UNAFFORDABLE` 총 발생 `188→51턴`(-72.9%), `UNUSED_READY_ATK` `37→19회`(-48.6%), `EMPTY_TURN_STARVED` **0건**.
  - **`--loss-audit` (228판)**: **Cohort 1(vs 구 AI 120판) `65.8% → 70.0%` (84W-36L, 역대 최고 +4.2%p)**, Cohort 2(기계 108판) `39.8%` (43-65).
  - **`--ai-benchmark-only` (240판, 불법 명령 0건)**: **vs 구 3-Beam `62.5% → 65.8%` (79-41, 카탈로그 `69.4%`, 캐시 `41.8%`, median `0.16ms`)** · vs 핫픽스 공유 Phase-1 `56.7%` (68-52, Phase-1 자체 강도 급상승 영향).
  - **`--deck-balance-only` (42덱 504판, `66.5s`, 불법 명령 0건)**: **전 6테마 `44.0%~56.9%`**, **`StdDev 13.1% → 11.7%`**(기계 `44.0%` [+0.5%p], HIGH 1 / LOW 2 / 25% 미만 0).
- **다음 행동**: 사용자 확인 후 2단계 패키지 E(드래프트 덱 혼합 자가대국 + 상대 공개 문명 자원 위협 모델 `Gu`/`Nuclear`/`Meteor` + 페이즈 동적 블렌드 + 8,000판 재학습) 진행. (예약 해제.)

## 2026-12-08 — 1단계 AI 실전 패배 기보 분석기(`--replay-losses`) 구축 및 Gen 18 패배 원인 정밀 해부 (AG-20261208-10)

- **요청(사용자 확정)**: AI 고도화 4단계 로드맵 중 1단계(실전 패배 기보 턴별 기록·신경망 `V` 급락 지점 추적·블런더 원인 정밀 분석) 선행 진행. 운영 서버 배포는 확실한 AI 개선 검증 후 진행(미배포 유지).
- **변경(소스 완료 · 격리 검증 완료 · 런타임 AI 미변경)**:
  - `Server/Project333.AiChecks/Program.cs`, `Server/Project333.AiChecks/AiOverhaulBenchmarkChecks.cs`: `--replay-losses` CLI 모드 신설 — Suite A(Gen 18 vs 구 3-Beam 40판 미러), Suite B(Gen 18 vs 패키지 C Phase-1 40판 미러), Suite C(Gen 18 고정 42덱 vs 전설 문명 정렬 3지선다 시뮬레이션 드래프트 33장 덱 40판) 총 120판 자동 대국, 패배 판별 12종 포렌식 플래그 집계 및 턴별 기보·탐색 진단(`[ms/sims/d/EX]`)을 `TempBuild/gen18_loss_replays.txt`로 저장.
  - `docs/ai_training_and_extension_guide.md`: 오프라인 검증기 표에 `--replay-losses` 추가.
- **검증 및 핵심 발견(빌드 오류 0, `git diff --check` 경고 0, 총 3회 실행 분석)**:
  - **저경합 미러 기준(동시성 4, 120판)**: Suite A **60.0%(24-16)** · Suite B **60.0%(24-16)** · Suite C(드래프트 덱 상대) **60.0%(24-16)**.
  - **발견 #1 [치명 버그] `AiLethalSolver`(35ms) vs `Depth=1` 시간 컷오프(`0.32×114.8ms=36.7ms`) 기아 절벽**: `AiDecisionService.cs`에서 킬각 솔버가 실패하며 ~35ms를 소진하면 Depth 1 예산이 `1.7ms`만 남아 액션 0개 확장 후 즉시 **`EndTurn` 반환**(`Suite A Loss #1`에서 315:99 `V=+0.99` 유리 국면을 `T11~T23` 6턴 연속 `End[37~41ms/d1]`으로 통째 스킵 후 패배). 고부하 실행(Lightsail 2 vCPU 경합과 유사) 시 Suite A 승률이 `42.5~47.5%`까지 급락.
  - **발견 #2 [치명 버그] `RerankWithOpponentBoardReply` 예산 고갈 비대칭**: Top-K 마지막에 붙는 `EndTurn`이 예산 초과로 `TryEvaluate` 0스텝 종료되면 상대 공격 페널티가 0으로 계산되어 풀 페널티를 받은 실제 수를 역전(`T16[114ms/d3]`, `T18[145ms/d5/EX]`에 상대 HP 4 두고 `End`).
  - **발견 #3 [전술 결함] `TimedBomb` 다턴 지연 폭발 + `NuclearPowerPlant` 연쇄 자폭 맹점**: 3건의 최상위 역전패(`dV=-0.75 ~ -1.17`)에서 상대 `TimedBomb` 카운트다운 중 취약 유닛/추가 원전을 배치해 전장 전멸·자폭(`22 -> -71 HP`).
  - **발견 #4 [전술 결함] 트랩 발동 자원 고갈(`TRAP_UNAFFORDABLE` 패배 판 56~75%, 48패 중 188턴) & 후반 무리한 램프**: 103 보드 피해 + 트랩 2장(발동 가능) 상황에서 T28 `ManaPond(6G)`에 골드를 전액 소진해 트랩 2장 모두 불발시키고 `Meteor` 1코 부족으로 패배.
  - **발견 #5 [전략 공백] 상대 공개 문명 자원 기반 고위험 카드(`Gu`/`Nuclear`) 위협 미인식**: 상대 무림 `Qi+Gold>=10` 공개 상태에서 단일 `Hero(99/33)` 올인 버프 후 `Gu`에 탈취(`dV=-1.45`), 과학 `Power+Gold>=15` `Nuclear` 100고정피해·`Firewall` 탈출 후 재진입(`Move(1,0->4,1)->Move(4,1->0,0)`) 등 확인.
- **다음 행동**: 사용자 확인 후 ① 긴급 버그 핫픽스(발견 #1~#4, `AiDecisionService`/`AiOpponentReplyEvaluator`/`AiLethalSolver`/`AiPositionEvaluator`) → ② 2단계 패키지 E(드래프트 덱 혼합 자가대국 + 공개 문명 손패 위협 모델 + 페이즈 동적 블렌드 + 8,000판 재학습) 순차 진행. (예약 해제.)

## 2026-12-08 — "AI가 자원 없이 웨어울프 6마리 소환" 제보 분석, 읽기 전용 (CC-20261208-04)

- **제보**: 사용자 지인이 2026-12-07 10:30 KST 이전 PvE에서 AI가 자원 없이 웨어울프 6마리를 소환했다고 말함.
- **당시 운영 버전**: 마지막 배포 `Lightsail_20261204_074154`(12-04 07:43 KST) → 12-06 AI 개편 이전 AI와 옛 고정 덱 10개(웨어울프 0~3장). 비용 관련 코드(`ResourceSet`·`PlayCardService`·`HandState`·복제 처리)는 11-08~12-06 사이 변경 없음.
- **코드 분석 결과**: 유닛 소환은 항상 `CanAfford` 검사 후 `Spend`(부족한 마나·기·전력은 골드 1:1 대체). 서버 AI 명령도 같은 `BattleFlowController` 경로로 실행되고, 실패하면 AI 턴을 강제 종료한다. 자원 없이 카드를 내는 경로는 찾지 못함. 웨어울프는 `복제`라 사용 성공 시마다 같은 비용(마나 3)의 임시 사본이 손패에 생겨 한 장으로 연쇄 소환이 가능하다. 6마리면 마나 환산 18이 필요한데, 자원은 턴을 넘겨 누적되고(골드 매 턴 +3, 마나의 샘·마나 위버·마정석 꾸러미·상단 등) 마나가 0이어도 골드로 낼 수 있어 정상적으로도 가능하다.
- **운영 DB 확인(사용자 승인, 읽기 전용 트랜잭션)**: 서버는 AI 행동마다 전체 상태를 `pvp_battle_snapshots`(`server_ai_action`)에 누적 저장한다. 2026-11-23~12-07 10:30 KST AI전 중 한 턴 웨어울프 6회 소환은 **12-07 09:53 KST 1건뿐**. AI 메인 시작 자원 마나 12·골드 6 → 소환마다 마나 12→9→6→3→0, 이후 골드 6→3→0으로 정확히 3씩 차감(총 18), 손패 웨어울프는 복제 사본으로 계속 1장, 소환 뒤 AI 전장 9칸 가득. 버그 아님: 마나 0 이후 2마리는 골드 대체로 지불됐다. SSH는 사용자가 이 PC IP를 Lightsail 방화벽에 임시 허용해 접속(작업 후 제거 권장). 코드·데이터 변경 없음. (예약 없음.)

## 2026-12-08 — 로봇 합체(`RobotFusion`) 카드 완전 삭제 (CC-20261208-03)

- **요청(사용자 확정)**: 덱 빌딩·보상에 넣은 적 없고 사용 이력도 없는 로봇 합체를 밸런스 영향 때문에 완전히 삭제. 로봇 공장(`RobotFactory`)은 유지.
- **변경(DB 마이그레이션 불필요)**: 카드 데이터(`cards.json`), 규칙 `RobotFusionRules.cs`·`PendingRobotFusionState.cs`(+meta) 삭제, `BattleState`·`SpellService`·`BattleCommandProcessor`·`CastScriptedSpellCommand`(다중 대상)·`ActiveEffectService`·`AiActionGenerator`·`AiBattleStateCopy`·`CardStatDisplay`·`SpellCardUseRules`·`CardDatabaseValidator`, 온라인 DTO/뷰(`BattleStateViewDto` 대기 필드, `ClientBattleCommandMessage.SelectedTargetCoords` 클라이언트·서버, 이벤트 15·16과 전투기록 25 폐기 주석), `OnlineBattleGateway`, 화면(`BattleBootstrapper`, `BattlePlayerInputController` 재료 선택 UI, 전투기록 문구·행, 상태 툴팁, 상대 카드 공개 규칙), 에디터 화면 생성기 2개, 서버 `BattleSession`(명령·이벤트·전투기록·저장 스냅샷)·`Program.cs`, `AiChecks`·`AiTrainer`·`RunAuthorityChecks`, EditMode 테스트(`RobotFusionSpellTests` 삭제, 18개 파일 정리), 현행 문서와 [인계](docs/antigravity_handoff.md)·[결정](docs/conversation_decisions.md).
- **검증(소스 완료·격리 검증)**: `PvpServer`·`AiChecks`·`AiTrainer`·`RunAuthorityChecks`·`LoadChecks` 빌드 오류 0(`AccountOperationClientChecks`·`RewardedAdClientChecks`는 `AccountHttpTransport.cs` 관련 기존 오류로 빌드 불가, 이번 변경과 무관). `AiChecks` 7종 필터 PASS. `C:\After333Validation` EditMode 관련 24개 스위트 554/556 — 실패 2건(`SpellCardUsePresentationTests` 코루틴 로그 기대)은 12-01·12-03 결과에도 있던 기존 실패. 전체 회귀·Play 모드·실기기 미실행.
- **남은 일**: `Battle_VSlice.unity`의 비활성 `RobotFusionSelectionCanvas` 오브젝트는 씬 직접 편집을 피해 남겨 둠(사용자가 Unity에서 삭제 가능). 액티브 버튼 라벨은 빌드에서 OS 한글 글꼴을 쓸 수 있음(이전엔 합체 버튼의 NotoSansKR-Bold를 빌림). 반영 시 서버·`cards.json` 재배포 + 클라이언트 재빌드. (예약 해제.)

## 2026-12-08 — AI 고도화 패키지 D — Phase-3 176차원 공간 열 특징 · Residual Skip + BCE · 상황 조건부 44차원 Policy · League Self-Play Gen 18 (AG-20261208-09)

- **요청(사용자 확정)**: 패키지 C에 이어 패키지 D(Phase-3 공간 열 대치 176차원 특징, Residual Skip + BCE 승률 손실, 상황 조건부 44차원 Policy, League Self-Play + 턴별 온도 스케줄 8,000판 재학습 및 검증) 연속 완료.
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 서버 미반영)**:
  - **특징·모델 (`AiStateFeatureExtractor.cs`, `AiNeuralValueModel.cs`, `AiDecisionService.cs`)**: 상태 **`136→176`차원**(`[0..135]` 보존 + 5열 `c` vs `4-c` 공간 대치·장판·시너지 30 + 거시 10), 행동 **`28→44`차원**(`[0..27]` 보존 + 전장 상황 요약 16), `ResidualScale 0.50` 및 `{88,112,136,176}/{16,28,44}` 하위호환, 자가대국 턴별 온도 감쇠 스케줄(`1.4×→1.0×→0.45×`, 운영 `0.0` 유지).
  - **트레이너·리그 자가대국 (`Server/Project333.AiTrainer/{NeuralMlpTrainer,SelfPlayGameRunner,Program}.cs`)**: Value **`176→128→128[Res 0.5]→1`** + Policy **`44→48→1`** 정확한 Residual+LeakyReLU+Dropout 역전파 및 **BCE 손실**, League Self-Play(챔피언 70% + 과거 세대 풀 Gen 4/9/13+신규 승격 20% + 패키지 C Phase-1 10%) + 42덱 균등 층화 매칭, `380k/480k` 버퍼.
  - **신경망 승격 (`Assets/Project333/Resources/Project333/Data/ai_value_model.json`)**: 5세대×1,600판 = **8,000판**(`29.6분`, Gen 13 웜스타트) 학습 → **Gen 18**(**364.6 KB**, 누적 28,400판, **`valSignAcc 77.4%`[+1.7%p]**, `valMSE 0.2738`, **`policySignAcc 74.2~74.7%`[+1.5%p]**) 승격(Gen 15→13 55%, Gen 16→15 53%, Gen 18→16 55%), 평시 블렌드 `160/65` 확정.
  - **테스트·문서**: `AiNeuralModelTests.cs`(176/44 비공개 정보 불변성·Residual+LeakyReLU 직렬화·공간 열 검증), `docs/ai_training_and_extension_guide.md`(신규 카드 대량 추가·재학습 종합 가이드 신설, `AGENTS.md`·`docs/README.md`·`docs/pve_ai.md` 연결), `docs/pve_ai.md`, `docs/antigravity_handoff.md`.
- **검증**:
  - **Unity EditMode (`C:\After333Validation`, `editmode_pkgD_final.xml`)**: AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` **420/420 PASS**.
  - **.NET 8 Release 빌드**: `PvpServer` / `AiChecks` / `AiTrainer` 오류 0, `--opening-gold-only` & `--pve-ai-decks-only` PASS, `git diff --check` 경고 0.
  - **240판 벤치마크 & `--loss-audit` (Gen 18, `160/65`, 불법 명령·상태 오염 0건)**: **vs 패키지 C 강화 Phase-1 `69.2%` (83-37, 역대 최고, 카탈로그 `70.8%`, 캐시 `41.6%`, median `0.14ms`, 킬각 `83`회)** · **vs 구 3-Beam `62.5%` (`140/55` `66.7%`[80-40, 아레나 `75.0%`], `--loss-audit` Cohort 1 `65.8%`[79-41, +9.1%p])**.
  - **42덱 504판 밸런스 (`--deck-balance-only`, `65.6s`, 불법 명령 0건)**: **전 6테마 `43.5%~54.2%` (격차 10.7%p, 역대 최고 균형)** — 주문력 54.2% · 무림 53.5% · 잡덱 51.9% · 오크 50.0% · 야수 49.3% · **기계 43.5% (+6.0%p)**, `StdDev 13.1%`.
  - **다음 행동**: 사용자 요청 시 격리 DB 통합 테스트(`RunIsolatedRunAuthorityChecks.ps1`) → 커밋/푸시 및 Lightsail 운영 배포·클라이언트 재빌드. (예약 해제.)

## 2026-12-08 — AI 고도화 패키지 C — 로봇 합체 AI 제거 · `--loss-audit` · 2-Beam 응수 · `PowerPlant`/트랩/시퀀싱 · 콤보 멀리건 (AG-20261208-08)

- **요청(사용자 확정)**: 로봇 합체(`RobotFusion`) 관련 AI 행동 전면 제거 후, 패키지 C → 패키지 D 순차 구현·검증.
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 서버 미반영)**:
  - **로봇 합체 AI 제거**: `AiActionGenerator.cs`, `AiMulliganPolicy.cs`, `AiPlanningTests.cs`(`Planning_RobotFusionIsIgnoredByAi`), `Server/Project333.AiChecks/Program.cs` 정리(카드 자산·도메인 규칙은 별도 삭제 요청 전까지 보존).
  - **패배 감사기 (`AiOverhaulBenchmarkChecks.cs`, `Program.cs`)**: `--loss-audit` 신설(228판에서 `ppUnused/g` 9.2배 격차·`trapUnAff/g` 1.84배 격차·`repWaste/g` +54% 실측).
  - **탐색·2-Beam 응수·전술·멀리건 (`AiDecisionService.cs`, `AiOpponentReplyEvaluator.cs`, `AiActionGenerator.cs`, `AiPositionEvaluator.cs`, `AiMulliganPolicy.cs`, `AiPhaseOneOverhaulTests.cs`)**: Depth ≥ 2 `DiverseBeam`(`First>Last`)·전역 Transposition·폭 2 미니 빔 상대 응수(불굴/불사조 2타 + 상대 `BlueDragon` 조준 이동 포함)·`PowerPlant` 골드 0 `-6.0` 자가 처벌 버그 교정 + 과학 전력 브리지 + `PowerSatellite` 예비 배치 + `SummonTrap` 발동 유보 + 공개 자원 광역기 분산 + 램프/드로우/임시 복제/`ClosedDoorTraining`/`ManaCannon`/`GigaFactory` 우선순위 + 콤보·커브 멀리건.
- **검증**:
  - **Unity EditMode (`C:\After333Validation`, `editmode_pkgC.xml`)**: AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` **420/420 PASS**.
  - **.NET 8 Release 빌드**: `PvpServer` / `AiChecks` / `AiTrainer` 오류 0.
  - **`--loss-audit` 전후 비교**: Cohort 1(vs Legacy 120판) **`56.7% → 64.2%` (+7.5%p)** (`ppUnused/g 0.18→0.04`[-78%], 패배 판 `trapUnAff/g 2.71→1.14`[-58%]), Cohort 2(기계 108판) **`38.0% → 42.6%` (+4.6%p)**.
  - **240판 벤치마크 (`--ai-benchmark-only`, 기존 Gen 13 모델 유지)**: **vs 구 3-Beam `64.2%` (카탈로그 `66.7%` [+7.0%p], 턴당 `34.25ms`, 캐시 `40.4%`)** · **vs 패키지 C 강화 Phase-1 `68.3%` (카탈로그 `70.8%`, 턴당 `25.65ms`)**, 불법 명령 0건.
  - **42덱 504판 밸런스 (`--deck-balance-only`, `66.3s`, 불법 명령 0건)**: 전체 **`StdDev 11.1%` (역대 최저)**, 최고 `70.8%`, 기계 테마 `37.5% → 40.7%`.
  - **다음 행동**: 패키지 D(`AG-20261208-09`) 즉시 착수. (예약 해제.)

## 2026-12-08 — AI 고도화 패키지 B — 136/28차원 특징 · LeakyReLU/Early Stopping · 턴 종료 대칭 증강 · 탐색 증류 대조 정책 · Gen 13 재학습 (AG-20261208-07)

- **요청(사용자 확정)**: 패키지 A에 이어 패키지 B(턴 종료 전용+2배 대칭 증강 Value 학습, 탐색 증류 대조 28차원 Policy 학습, 136차원 핵심 카드 정체성 특징 + LeakyReLU 0.05 + Early Stopping, 8,000판 자가대국 재학습 및 검증) 연속 구현·검증.
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 서버 미반영)**:
  - **특징·모델 (`AiStateFeatureExtractor.cs`, `AiNeuralValueModel.cs`, `AiDecisionService.cs`, `AiConcurrencyGate.cs`)**: 상태 **`112→136`차원**(`[0..111]` 보존 + 양측 공개 핵심 카드/아키타입 12종 정체성), 행동 **`16→28`차원**(`[0..15]` 보존 + 정확 피해·2타 효율·캐리/장판/시퀀싱/위성/트랩/이동 등급), `LeakySlope 0.05` 및 `{88,112,136}/{16,28}` 하위호환, `GenerateCandidateFirstCommands` 추가, 최적 블렌드 **`160/65`**(중부하 `130/50`, 피크 `95/0`) 확정.
  - **자가대국·트레이너 (`Server/Project333.AiTrainer/{SelfPlayGameRunner,NeuralMlpTrainer,Program}.cs`)**: `ResolveTurnStart()` 직후 턴 종료 전용 + 2배 대칭 시점 증강(`projected`/`postReplyState` 100% 정렬), 탐색 선택 1 vs 합법 미선택 최대 3 대조 정책 학습, 정확한 LeakyReLU+Dropout 미분 마스크, Value(`136→128→64→1`)·Policy(`28→32→1`) 각각 90/10 `GameId` 검증 분할·Early Stopping, `360k/450k` 버퍼.
  - **신경망 승격 (`Assets/Project333/Resources/Project333/Data/ai_value_model.json`)**: 5세대×1,600판 = **8,000판**(`23.4분`, Gen 9 웜스타트, 패키지 A Depth-3/2-Ply 자가대국) 학습 → **Gen 13**(**233.8 KB**, `136/28`, `leaky=0.05`, 누적 20,400판, `valMSE 0.2793`, `valAcc 75.7%`, `policySignAcc 72.7%`) 승격.
  - **테스트·문서**: `AiNeuralModelTests.cs`(136/28 비공개 정보 불변성·LeakyReLU 직렬화 검증), `docs/pve_ai.md`, `docs/antigravity_handoff.md`.
- **검증**:
  - **기존 Gen 9 대비 100판 직접 대결 (`--compare-prev`, 동일 패키지 A 탐색·`100/45`)**: **55승 45패 (`55.0%`)**.
  - **240판 벤치마크 (`--ai-benchmark-only`, Gen 13 + `160/65`, 불법 명령·상태 오염 0건)**: **vs Phase-1 `71.7%` (86-34, 역대 최고, 카탈로그 `73.6%` / 턴당 `22.03ms` / median `0.13ms` / 캐시 `41.0%` / 킬각 `82`회)** · **vs 구 3-Beam `63.3%` (76-44, 신규 `68.8%` / 턴당 `32.39ms` / median `0.17ms` / 캐시 `40.6%` / 42덱 아레나 `100/45` `68.0%` · `190/75` `75.0%`)**.
  - **Unity EditMode (`C:\After333Validation`, `editmode_pkgB_final.xml`)**: AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` **420/420 PASS**.
  - **.NET 8 Release 빌드**: `PvpServer` / `AiChecks` / `AiTrainer` 오류 0, `--opening-gold-only` & `--pve-ai-decks-only` PASS, `git diff --check` 경고 0.
  - **42덱 504판 밸런스 (`--deck-balance-only`, `58.7s`[-38.3%], 불법 명령 0건)**: `StdDev 14.5%`, 비기계 5테마 `47.2%~56.2%`(주문력 56.2% · 무림 54.9% · 잡덱 54.6% · 야수 53.5% · 오크 47.2%), 기계 37.5%.
  - **다음 행동**: 사용자 요청 시 격리 DB 통합 테스트(`RunIsolatedRunAuthorityChecks.ps1`) → 커밋/푸시 및 Lightsail 운영 배포·클라이언트 재빌드. (예약 해제.)

## 2026-12-08 — AI 고도화 패키지 A — 2-Ply 블런더 방어 · Depth 5/타일 압축/턴 캐시 · 킬각 확장 · 거시 평가 (AG-20261208-06)

- **요청(사용자 확정)**: AI 전략·행동 고도화 패키지 A(2-Ply 공짜 손실 방어, 전략 타일 압축/Depth 5/턴 캐시 정상화, 빙결·EMP·섬광탄·자원램프·손패 레드드래곤 킬각 확장, 후반 생산자 감가/빅카드 절약/덱 고갈 피로/불굴·불사조 2타 정렬) 구현·검증 후 패키지 B 연속 진행.
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 서버 미반영)**:
  - **A1 (2-Ply 블런더 방어)**: `AiDecisionService.cs`·`AiConcurrencyGate.cs` 평시 `OpponentReplyWeight 0.40`(중부하 `0.35`, `Threshold 25.0`) 활성화, `AiOpponentReplyEvaluator.cs` 정확 피해(은신 2배·`AntiAircraftGun` 3배·주문력·방어력) 및 핵심 위협 우선순위 반영.
  - **A2 (탐색 깊이·속도)**: `AiActionGenerator.cs` `SelectStrategicPlacementTiles` 타일 압축 + 평시 `MaxDepth 5`(중부하 `4`) + `AiDecisionService.cs` 턴 플랜 캐시 수정(`EndTurn` `-0.25` 누락 제거 및 `ActivateEffectCommand.OccupantRuntimeId` 루트 존재 검증).
  - **A3/A4 (킬각·거시 평가)**: `AiLethalSolver.cs`(`CryoGrenade`/`EMP`/`Flashbang`/자원 램프/손패 `RedDragon` 킬각), `AiPositionEvaluator.cs`(후반 생산자 `ProducerSurvivalValue` 감가 — `ownMasterExposureHp` 기준으로 `AiOwnMasterHpBandTests` 불변식 보존 · `BigFinisherReadinessValue` · 덱 고갈 피로), `AiActionGenerator.cs`(`Endure`/`Phoenix` 2타 최적 공격 정렬), `AiPhaseOneOverhaulTests.cs`(신규 2건), `docs/pve_ai.md`, `docs/antigravity_handoff.md`.
- **검증**:
  - **Unity EditMode (`C:\After333Validation`, `editmode_pkgA.xml`)**: AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` **420/420 PASS**.
  - **.NET 8 Release 빌드**: `PvpServer` / `AiChecks` / `AiTrainer` 오류 0.
  - **240판 벤치마크 (`--ai-benchmark-only`, 기존 Gen 9 모델 유지, 불법 명령·상태 오염 0건)**: **vs 구 3-Beam `64.2%` (77-43, +2.5%p / 신규 `70.8%` / 턴당 `30.27ms`[-40.8%] / median `0.39ms` / 캐시 `37.4%` / 킬각 `72`회)** · **vs Phase-1 `65.0%` (78-42, +4.2%p / 턴당 `25.92ms` / median `0.36ms` / 캐시 `36.4%` / 킬각 `79`회)**.
  - **42덱 504판 밸런스 (`--deck-balance-only`, `62.0s`, 불법 명령 0건)**: 전체 **`StdDev 11.3%`**(역대 최저, 이전 15.2%), `HIGH(>=70%)` 1개(`spell-01` 75.0%), 테마 평균 주문력 60.4% · 잡덱 52.8% · 오크 52.1% · 무림 49.3% · 야수 49.3% · 기계 39.8%.
  - **다음 행동**: 패키지 B(`AG-20261208-07`) 즉시 착수. (예약 해제.)

## 2026-12-08 — 42덱 3차 반영 · 112차원(`112→128→64→1`) 신경망 Gen 9 8,000판 재학습 (AG-20261208-05)

- **요청(사용자 확정)**: 수정된 `docs/pve_ai_deck_drafts.md`(`pve-theme-beast-06` `욕망의 단지`, `pve-theme-spell-06` `폐관수련` 1장 제거 포함 17개 변경 덱) 반영 → 504판 재측정 → 112차원 신경망 8,000판 재학습(장판 위 이동 불가·발전 위성 면제 특징 포함) 및 검증.
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 서버 미반영)**:
  - **112차원 특징 보강**: `AiStateFeatureExtractor.cs`(`[0..87]` 비트 보존, `[88..111]`에 장판 위 이동 불가 누적 피해 압박·발전 위성 면제 유지비 신호 추가).
  - **42덱 3차 동기화**: `Server/Project333.PvpServer/Data/pve_ai_decks.json`, `docs/pve_ai_deck_drafts.json`(17덱 변경, 33장×42, 고유 카드 115종).
  - **112차원 Gen 9 신경망 승격**: `Assets/Project333/Resources/Project333/Data/ai_value_model.json`(**202.7 KB**, `112→128→64→1`, Gen 9, 누적 14,000판 = Gen 4 웜스타트 + 5세대×1,600판 8,000판 자가대국, `300k/320k` 버퍼, `28.8분`). `bestValMSE 0.3159 → 0.2672`(-15.4%), `valAcc 75.6%`, 5세대 연속 승격.
  - **문서**: `docs/pve_ai.md`, `docs/pve_ai_decks.md`, `docs/antigravity_handoff.md`.
- **검증**:
  - **기존 Gen 4(88차원) 대비 100판 직접 대결 (`--compare-prev`)**: **53.0% (53승 47패)**.
  - **240판 벤치마크 (`--ai-benchmark-only`)**: **vs 구 3-Beam 61.7% (74-46, 신규 아키타입 66.7%, 42덱 아레나 최고 67.0%, 턴당 51.17ms)** · **vs 보강된 Phase-1 60.8% (73-47, 역대 최고, 턴당 45.38ms)**, 불법 명령·상태 오염 0건.
  - **Unity EditMode (`C:\After333Validation`, `ag_20261208_05_editmode.xml`)**: AI 전체(`AiNeuralModelTests` 112차원 실파일 로드 포함) + `SkyBattleshipTests` + `PowerSatelliteTests` **418/418 PASS**(`6.32s`).
  - **.NET 8 Release 빌드**: `PvpServer` / `AiChecks` / `AiTrainer` 오류 0, `PveAiDeckChecks` PASS, `git diff --check` 경고 0.
  - **42덱 504판 밸런스 (`--deck-balance-only`, 불법 명령 0건)**: 재학습 전(Gen 4, `92.1s`, `StdDev 15.1%`, 무림 57.6% · 오크 54.9% · 주문력 52.8% · 야수 52.1% · 잡덱 50.5% · 기계 38.0%) → 재학습 후(Gen 9, `95.1s`, `StdDev 15.2%`, 잡덱 57.9% · 주문력 56.2% · 오크 52.8% · 무림 49.3% · 야수 47.2% · 기계 38.4%, 전 42덱 `25.0%~79.2%`로 `80%+`/`<25%` 0개).
  - **다음 행동**: 최종 단계 — 격리 DB 통합 테스트(`RunIsolatedRunAuthorityChecks.ps1`) → 사용자 요청 시 커밋/푸시 및 Lightsail 운영 배포·클라이언트 재빌드. (예약 해제.)

## 2026-12-08 — AI 전술 1~4번 일괄 보강 — 장판+이동불가·전술 이동·시퀀싱·카드 시너지 (AG-20261208-04)

- **요청(사용자 승인)**: AI 전술 개선 추천 1~4번을 한 묶음으로 구현·검증(이후 사용자 최종 덱 수정 및 112차원 신경망 재학습으로 연결).
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 서버 미반영)**:
  - **장판+이동불가 콤보 (`AiPositionEvaluator.cs`, `AiActionGenerator.cs`)**: 위치 지정 지속 장판(`WhitePhosphorusGrenade`·`BiochemicalBomb`·`Firewall`) 위 이동 불가(`!CanMove || CannotMoveDueToState`) 대상에 확정 누적 피해 계수 `0.48`(최대 3틱) + 비부활 대상 처치 가점 부여, `CryoGrenade`/`AcupointSeal`/`Frost` 및 장판 구역 우선순위 연동.
  - **전술적 이동 확장 (`AiMovementPolicy.cs`, `AiActionGenerator.cs`)**: `BlueDragon` 조준 이동(`BlueDragonAimDelta`, 일반 3-ATK 마스터 과스왑 방지), `R-320` 수리 열 정렬 이동(`R320AlignmentDelta`), 고위협(`>=20`) 지상 근접 적 대비 마스터 앞 `(2,0)` 전열 차단 이동(`MasterFrontBlockDelta`) 추가(`priority 65`, 탐색 중 중복 가산 방지).
  - **시퀀싱·정확 피해·카드 시너지 (`AiActionGenerator.cs`, `AiPositionEvaluator.cs`)**: `ManaPotion`(`96`)·`MagicAmplificationCircle`(`94`) 선행 및 무마법 턴 낭비 차단, `Flashbang` 선행(`106`) 및 낭비 차단, `ComputeAttackPriority` 공통 피해 공식 적용(`AntiAircraftGun` 3배·은신·비행·주문력·방어력, 0피해 `60`) + `Hero`/`MasterAssassin`/`Assassin` 막타·`StealthBomber` 건물 재은신, `GigaFactory` 고가치 기계 복사, `Werewolf` 무리 시너지, `KillingStar` 대상 선별, 공개 트랩(`HiddenTrapCount > 0`) 저가 유닛 우선 탐색.
  - **테스트·문서**: `AiPhaseOneOverhaulTests.cs`(신규 테스트 4건), `docs/pve_ai.md`, `docs/antigravity_handoff.md`.
- **검증**:
  - **Unity EditMode (`C:\After333Validation`, `ag_20261208_04_editmode_final.xml`)**: AI 전체 + `StunFreezeStatusEffectTests` + `ManaPotionTests` + `KillingStarTests` + `GigaFactoryTests` **476/476 PASS**(`2.44s`; 1차 실행에서 발견된 `DemonKing` 부활 장판 예외 및 `BlueDragon` 마스터 임계치 수정 후 전수 통과).
  - **.NET 8 Release 빌드**: `PvpServer` / `AiChecks` / `AiTrainer` 오류 0, `git diff --check` 경고 0.
  - **240판 벤치마크 (`--ai-benchmark-only`, 기존 88차원 Gen 4 모델 기준)**: **vs 구 3-Beam 58.3% (70-50, 턴당 41.39ms, 이전 56.32ms 대비 26% 단축)** · **vs Phase-1 58.3% (70-50, 턴당 32.26ms)**, 불법 명령·상태 오염 0건.
  - **42덱 504판 밸런스 (`--deck-balance-only`, `96.7s`, 불법 명령 0건)**: 전체 **`StdDev 12.8%`**(역대 최저, 최고 `70.8%` / 최저 `20.8%`), 테마 오크 56.2% · 무림 55.6% · 주문력 54.9% · 잡덱 50.5% · 기계 44.4% · 야수 41.0%.
  - **다음 행동**: 사용자 추가 덱 조정(선택) → 112차원(`112→128→64→1`) 신경망 8,000판 재학습 → 격리 DB 통합 테스트 → 사용자 요청 시 커밋/푸시 및 Lightsail 배포. (예약 해제.)

## 2026-12-08 — 공중전함 Unique/HP 90 · 발전 위성 AI 시너지 · 사용자 42덱 2차 반영 (AG-20261208-03)

- **요청(사용자 확정)**: ① `공중전함`(`SkyBattleship`) 희귀도 `Uncommon → Unique`, 기본 체력 `60 → 90` 수정 ② 신규 건물 `발전 위성`(`PowerSatellite`) 인접 전력 유지비 면제 시너지를 AI가 활용하도록 전술 보강 ③ 사용자 편집본 `docs/pve_ai_deck_drafts.md`(42덱 중 21덱 수정, `pve-theme-machine-07` 고독 1장 제거 확정으로 33장 완성, `발전 위성` 10개 덱 편입)을 서버 42덱에 반영 및 검증.
- **변경(소스 완료 · 격리 검증 완료 · 실기기/운영 서버 미반영)**:
  - **공중전함 카드 묶음**: `cards.json`, `SkyBattleship.asset`(`_rarity: 3`, `_health: 90`), `CardDatabaseValidator.cs`, `SkyBattleshipTests.cs`, `docs/card_catalog.md`, `docs/card_details.md`, `docs/conversation_decisions.md`.
  - **발전 위성 AI 전술 시너지**: `AiPositionEvaluator.cs`(1차 504판에서 `IsResourceProducer` 편입 시 빈 전장 과다 설치·마스터 전열 이동으로 기계 승률 38.9% 하락 확인 → 조건부 첫 위성 배치 + 추가 위성 급감 + 면제 대상 기준 `유지비×16`/방전 복구 `+12`·중복 계상 방지 + `IsActivePowerSatelliteWithUpkeepAlly` 적 우선 제거로 교정), `AiMovementPolicy.cs`·`AiActionGenerator.cs`(면제 진입/스왑 이동 후보 생성·우선순위 `65`·이탈 감점·2-Ply 공격 우선순위), `AiMulliganPolicy.cs`(최대 1장 유지·고전력 소모 유닛 동반 유지), `AiStateFeatureExtractor.cs`(보드 엔진·전력·손패 램프·행동 특징 반영), `AiPhaseOneOverhaulTests.cs`(신규 테스트 2건 + 멀리건 확장).
  - **42덱 동기화 및 문서**: `Server/Project333.PvpServer/Data/pve_ai_decks.json`, `docs/pve_ai_deck_drafts.json`, `docs/pve_ai_deck_drafts.md`(꼬리 쉼표 정리), `docs/pve_ai.md`, `docs/pve_ai_decks.md`, `docs/antigravity_handoff.md`.
- **검증**:
  - **Unity EditMode (`C:\After333Validation`, `ag_20261208_03_editmode_final.xml`)**: AI 전체 + `SkyBattleshipTests` + `PowerSatelliteTests` + `CardDatabaseValidatorTests` + `CardUpgradeRulesTests` **561/561 PASS**(`3.09s`).
  - **.NET 8 Release 빌드**: `PvpServer` / `AiChecks` / `AiTrainer` 오류 0, `AiChecks --opening-gold-only` & `--pve-ai-decks-only` PASS, `git diff --check` 경고 0.
  - **42덱 504판 자가대국 (`--deck-balance-only`, `101.7s`, 기존 88차원 Gen 4 모델 기준, 불법 명령 0건)**: 조건부 평가 교정 후 **기계 테마 38.9% → 45.8%(+6.9%p)**(`machine-01` 16.7%→54.2%, `machine-03` 20.8%→41.7%, `machine-02` 54.2%, `machine-06` 58.3%, `machine-09` 70.8%), 6개 테마 전체 **`43.1%~55.6%`**(오크 55.6% · 잡덱 54.6% · 주문력 50.7% · 무림 50.0% · 기계 45.8% · 야수 43.1%), 전체 `StdDev 13.7%`(최고 75.0%, 35/42덱 정상 구간).
  - **미검증·다음 행동**: 112차원(`112→128→64→1`) 신경망 재학습(3단계) → 격리 DB 통합 테스트(`RunIsolatedRunAuthorityChecks.ps1`) → 사용자 요청 시 커밋/푸시 및 Lightsail 배포·클라이언트 재빌드. (예약 해제.)

## 2026-12-08 — 신규 과학 문명 건물 카드 `발전 위성`(`PowerSatellite`) 등록·애니메이션 연결·인접 전력 유지비 면제 구현 (AG-20261208-02)

- **요청(사용자 확정)**: `TempBuild/SolarPowerSatellitePixel/`의 최종 4종 스프라이트(`Idle` 7f, `Transmit` 6f, `BeAttacked` 2f, `Death` 2f)를 연결해 신규 카드 `발전 위성`(`PowerSatellite`, 과학문명·건물·유니크·전력 3[초기 전력 4→후속 요청으로 전력 3 확정]·HP 20·방어 0/0·공격 불가·드래프트/랜덤 보상 등장·강화 매 레벨 HP +3 → Lv.3 HP 29)을 등록하고, 상하좌우 인접 타일 소환물의 턴 시작 전력 소모 면제(이미 방전된 인접 소환물은 회복) 및 내 턴 시작 시 게임 진행에 영향을 주지 않는 비차단 `Transmit` 애니메이션 재생 구현.
- **변경(소스 완료 · 격리 검증 완료 · Play Mode/실기기/운영 서버 미반영)**:
  - **규칙·서비스·데이터**: `PowerSatelliteRules.cs` 신설(`AreAdjacent` 상하좌우 `|Δcol|+|Δrow|==1`, `IsActiveSource`, `IsUpkeepExempt`, `Transmit` 6f/12fps), `ScienceUpkeepService.cs`(인접 전력 소모 면제 및 방전 해제), `AiStateFeatureExtractor.cs`(면제된 소환물 유지비 압박 제외), `CardLevelStatRules.cs`(`GrantsHpAtEveryLevel` 추가), `CardDatabaseValidator.cs`(`ValidatePowerSatellite` 추가), `cards.json`(`118 → 119`종).
  - **에셋·애니메이션·연출**: `Assets/Building/PowerSatellite/{Idle,Transmit,BeAttacked,Death}.{png,anim}` 및 `PowerSatellite.controller` 설치, `CardArtwork/PowerSatellite.png.meta` Sprite 등록, `ScriptableObjects/StarterTen/Cards/PowerSatellite.asset` 및 `StarterTenCardCatalog.asset`(`115 → 116`종) 등록, `StatusEffects/BodyBounds.asset` 17개 키 등록, `TileTextView.PlayTransmitAnimation()` 및 `BattleBootstrapper.TriggerPowerSatelliteTurnStartTransmit` 5개 턴 시작 지점 연결(비차단 `PlayOneShotThenIdle` 패턴).
  - **테스트·문서**: `PowerSatelliteTests.cs` 신설(4건), `CardUpgradeRulesTests.cs` 화이트리스트 추가, 카드 수 검증 테스트 5종(`ExplosiveReactiveArmourRegistrationTests`, `IronDomeRegistrationTests`, `MirrorTrapRegistrationTests`, `SummonTrapRegistrationTests`, `TrapRegistrationTests`) `119`/`116` 갱신, `docs/card_catalog.md` 반영.
- **검증**:
  - `Project333.PvpServer` / `Project333.AiChecks` Release 빌드 오류 0(수정·신규 파일 신규 경고 0), `AiChecks --opening-gold-only` **PASS**.
  - **Unity EditMode (`C:\After333Validation`, `power_satellite_editmode.xml`)**: 9개 스위트(`PowerSatelliteTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, 등록 테스트 5종, `ScoutDroneTests`) **248/248 PASS**(첫 실행 `PowerSatelliteTests.cs` 테스트 헬퍼 시그니처 컴파일 오류 수정 후 재실행 통과).
  - `git diff --check` 경고 0, 신규 에셋·스크립트 `.meta` 14/14 확인.
  - **미검증**: Unity Play Mode 시각 확인(인게임 `Transmit` 연출), 전체 회귀·실기기·운영 서버 재배포(서버·`cards.json` 재배포 및 클라이언트 재빌드 필요). (예약 해제.)

## 2026-12-08 — 문서의 오래된 카드 능력치·집계 서술을 현재 기준으로 갱신 (CC-20261208-02)

- **요청(사용자)**: 일부 문서의 오래된 기본 능력치 서술 수정 + 다른 문서도 최신 내용으로 업데이트.
- **방법**: 임시 대조 스크립트로 `card_details.md`(표·요약 bullet·원본 JSON)와 `card_catalog.md`(비용·능력치·드래프트/보상) 및 현행 문서의 카드명 주변 ATK/HP·비용 서술을 `cards.json`·`CardLevelStatRules`와 비교. 날짜별 이력·인계·검증 기록(`codex_handoff`, `conversation_decisions`, `antigravity_handoff`, 날짜 붙은 감사·발표 문서, 연출 문서의 과거 검증 수치)은 유지.
- **변경(문서만)**:
  - 기본 능력치·비용: `card_authoring_checklist.md` 탱크 80/80→60/60, 대공포 20/20→20/30, 오크 광전사 ATK 20→30, 마법 증폭진 행을 건물(마나 2·HP 10·매 레벨 HP+3)로; `card_details.md` 요약의 레드 드래곤 50/40→40/40; `nuclear_presentation.md` 현재 수치 전력 13→15.
  - `card_details.md`: 원본 JSON 8곳을 현재 `cards.json`으로 교체(A-111 13/13→15/15, 케르베로스·광마·소림 1대 제자·소림 방장·아미 1대 제자·아미 방장 특수효과 한글 문구, 소림 방장 `OneByOne`, 트랩-리턴 보상 Off), 표의 영어 특수효과 문구 한글화, 남은 13레벨 범위 문구 → Lv.3, 공중전함·스텔스 폭격기 그림 등록 반영, 누락된 신규 12종(유니콘·오크 대족장·오크 주술사·미믹·오우거·트롤·샐러맨더·프로스트·이그니스·크라켄·플라잉 아이·플라잉 아이즈) 상세 절과 찾아보기 행 추가(효과는 각 Rules 코드 기준), 카드 집계 106→118종.
  - 강화 공식: `card_catalog.md`(메테오·파이어스피어·서먼 트랩), `card_details.md`(서먼 트랩), `pve_ai.md`·`nuclear_presentation.md`(뉴클리어)의 `+레벨`을 `+3×레벨`로. `iron_dome.md`·`postgresql_db_implementation_plan.md`의 Lv.13 범위 → Lv.3.
  - 트랩-리턴 보상 예외(2026-11-23 제거) 잔존 서술 정리: `card_authoring_checklist.md`, `card_catalog.md`, `card_details.md`, `draft_rules.md`, `iron_dome.md`, `shop_card_packs.md`, `special_effects.md`.
  - 집계·현황: `README.md`, `current_project_status.md`, `meta_rules.md`, `game_design.md`, `card_catalog.md`를 118종·네이티브/드래프트 115종·강화 가능 90종·보상 On 90/실제 88종으로. `README.md`·`current_project_status.md`에 12-06~08 변경(R-320·기가 팩토리·생화학폭탄·욕망의 단지·PvE 42덱·신경망 AI)과 기준 커밋 `25d0208c` 반영.
  - AI: `battle_modes.md`(골드 던전 42덱·AI Lv.1), `pve_ai.md`(42덱·모드별 강화)의 10덱/Lv.0 서술 갱신.
- **검증**: 대조 스크립트 재실행 결과 남은 항목은 의도된 것뿐(Card Grader 미등록 절, A-212·반탄강기 절의 다른 표기 형식, 카탈로그 보상 열은 강화 불가 제외 반영값). 수정 문서 `git diff --check` 경고 0, 파일별 BOM 유무 HEAD와 동일. 코드·데이터 변경 없음, 테스트 미실행(문서 전용). (예약 해제.)

## 2026-12-08 — 시한폭탄 AiChecks 기대 순서를 현재 턴 시작 규칙에 맞춤 (CC-20261208-01)

- **요청(사용자)**: `AiChecks --timed-bomb-only` 실패 원인 조사 후 검사 코드 수정.
- **원인**: 게임 코드(`TurnStartService`)는 확정 규칙(`battle_rules.md`·`nuclear_fallout.md` 2026-10-26: 낙진 → 시한폭탄 → 파이어월·생화학폭탄 설치 순)대로 처리한다. `TimedBombChecks.CheckMixedAreaEffects`만 시한폭탄을 낙진보다 먼저 처리하던 예전 순서(커밋 `52d10383` 무렵)를 기대하고 `events[0]`을 카운트다운으로 검사하고 있었다. 생화학폭탄 25→20 변경(CC-20261207-06)과 무관.
- **변경(검사 코드만, 게임 코드 불변)**: 기대 순서를 `낙진×2 → 카운트다운 → (폭발 시 시한폭탄×2) → 파이어월 → 생화학폭탄×2`로, 카운트다운은 이벤트 종류로 찾아 `CheckTick` 검사. 피해 합계 검사는 그대로.
- **검증**: `AiChecks` Release 빌드 오류 0, `--timed-bomb-only` **PASS**, 해당 파일 `git diff --check` 경고 0. 다른 AiChecks 필터·EditMode는 재실행하지 않음(게임 코드 변경 없음). (예약 해제.)

## 2026-12-08 — 배포 전 1단계 AI 전술 · 탐색 · 특징 112차원 보강 (AG-20261208-01)

- **요청(사용자 확정)**: 서버 배포 전 AI 전술 보강 → 보강된 AI 기준 42덱 재진단·수정 → 다음 세대 확장 재학습 순으로 진행. 이번 작업은 1단계(5대 AI 전술·탐색·특징 보강) 및 42덱 재진단.
- **변경(공용 Runtime + 서버 동시성 게이트 + 학습기 + 단위 테스트, DB 마이그레이션 없음)**:
  - `AiDecisionService.cs` · `AiConcurrencyGate.cs`: 평시(Normal) 탐색 예산 **`MaxDepth 4 · BeamWidth 6 · 1600 sims · 140ms · Top-6`** 확장(중부하 `80ms/Depth 3`·피크 `45ms/Depth 3` 보호 및 기본 `new AiSearchOptions()` 유지).
  - `AiOpponentReplyEvaluator.cs`: `TryDetectFocusedOpponentBoardLethal`(앞열/쉴더 합동 점사 후 마스터 킬각 탐지) 추가 및 `ProjectOpponentTurnEnd` 이후 상태를 `postReplyState`로 전달해 `RedDragon`/`BlueDragon`/백린탄 반영 후 신경망 평가.
  - `AiStateFeatureExtractor.cs` · `AiNeuralValueModel.cs`: 특징 **`88 → 112차원`** 하위호환 확장(`[0..87]` 보존 + `[88..111]` 과학 유지비 적자·분리된 트랩/낙진/손패/덱·마스터 보호 HP·양측 킬 클럭·손패 제거/드로우/램프·진영 격차 추가; `FromJson`은 `88`/`112` 모두 허용).
  - `AiActionGenerator.cs`: 버프(`BioEnhancer` 다단 타격 최우선 등)·제거/제어(핵심 위협 우선)·광역(적중 밀도 우선) 후보 정렬 추가.
  - `AiMulliganPolicy.cs`: `RandomBox` 보존, 1턴 광역·즉사기 교체, 무전력 고유지비(`>=2`) 과학 유닛 교체 보강.
  - `Server/Project333.AiTrainer/`: `112→128→64→1` 은닉층, `300k/320k` 리플레이 버퍼, `--warm-start` 준비.
  - 테스트: `AiPhaseOneOverhaulTests.cs`(3건), `AiNeuralModelTests.cs`(1건) 신규 추가. 문서: `docs/pve_ai.md`, `docs/antigravity_handoff.md`.
- **검증(기존 88차원 Gen 4 모델 기준 · 112차원 재학습 전 · 격리 검증 완료 · 운영 미배포)**:
  - **Unity EditMode (`C:\After333Validation`, `ai_stage1_upgrade_editmode.xml`)**: AI 22개 스위트 **404/404 PASS**(`1.49s`).
  - **빌드 & 체크**: `PvpServer`/`AiChecks`/`AiTrainer` Release 빌드 오류 0, `git diff --check` 경고 0.
  - **240판 벤치마크 (`--ai-benchmark-only`)**: **vs 구 3-Beam 58.8%(42덱 카탈로그 60.6%, +3.0%p, 턴당 56.32ms)** · **vs Phase-1 60.0%(+8.3%p, 턴당 43.45ms)**, 불법 명령·상태 오염 0건.
  - **42덱 504판 재측정 (`--deck-balance-only`, `113.0s`, 불법 명령 0건)**: 테마 평균 **오크 61.1% · 잡덱 58.3% · 무림 50.7% · 주문력 46.5% · 야수 41.7% · 기계 41.7%**(6개 테마 전원 41.7% 이상), `machine-05`(12.5%→**41.7%**)·`beast-04`(50.0%→**66.7%**) 큰 폭 상승.
- **다음 행동**: 사용자 확인 후 ① 필요 시 잔여 극단치 덱(`mixed-05` 79.2%, `orc-03/06` 75.0%, `machine-04` 20.8%, `beast-01/03` 25.0%) 손질 → ② **112차원(`112→128→64→1`) 다음 세대 확장 재학습(5세대 × 1,600판 = 8,000판)** → ③ 임시 DB 통합 검증·커밋/푸시·Lightsail 배포. (예약 해제.)

## 2026-12-07 — 신경망 모델 Gen 4 재학습 (AG-20261207-06)

- **요청(사용자 확정)**: 확정 42덱·최신 카드 밸런스(`생화학폭탄 20`)·2단계 전술 보강 기준으로 `Project333.AiTrainer` 신경망 모델 1회 재학습.
- **변경**:
  - `Server/Project333.AiTrainer/NeuralMlpTrainer.cs` · `Program.cs`: 은닉층 역드롭아웃(`0.15`) + AdamW `weightDecay 6e-4` + `epochs 32` + 리플레이 버퍼 확장(`220k/240k`) + 기존 모델 직접 대결 옵션(`--compare-prev`).
  - `Assets/Project333/Resources/Project333/Data/ai_value_model.json`: Gen 4(6,000판 학습, 119.1 KB 유지, `.meta` 보존) 승격 교체.
  - 문서: `docs/pve_ai.md`, `docs/antigravity_handoff.md`.
- **검증(소스 완료 · 격리 검증 완료 · 실기기/운영 미배포)**:
  - **Self-Play 학습**: 4세대 × 1,500판 = **6,000판**(`220,000` 상태·`240,000` 행동 샘플, `16.3분`), `bestValMSE` `0.5303 → 0.3979 → 0.3439 → 0.3159`(기존 Gen 3 `0.3306` 대비 개선), 검증 정확도 **75.3%**, 전 세대 연속 승격(Gen 4 vs Gen 3 **62.0%**).
  - **기존 Gen 3 모델 대비 100판 직접 대결**: **58.0% (58승 42패)**.
  - **대칭 미러 벤치마크(총 220판 합산 = 아레나 100판 + `--ai-benchmark-only` 120판)**: vs 구 3-Beam **59.5%** (아레나 64.0% / 벤치마크 55.8%, 턴당 **29.99ms** < 구 32.21ms), vs Phase-1 **57.3%** (아레나 64.0% / 벤치마크 51.7%, 턴당 **25.79ms**), 불법 명령·상태 오염 0건.
  - **Unity EditMode (`C:\After333Validation`, `ai_gen4_editmode.xml`)**: AI 22개 스위트 **400/400 PASS**(`1.10s`).
  - **서버 빌드 & 검사**: `Project333.PvpServer` / `Project333.AiChecks` Release 오류 0, `--pve-ai-decks-only`(42덱) PASS, `git diff --check` 경고 0.
- **다음 행동**: 임시 DB 통합 검증(`RunIsolatedRunAuthorityChecks.ps1`) → GitHub 커밋·푸시 → Lightsail 운영 서버 배포(DB 마이그레이션 불필요) → 클라이언트 재빌드(사용자 수행). (예약 해제.)

## 2026-12-07 — PvE AI 42덱 사용자 확정 7덱 최종 반영 (AG-20261207-05)

- **요청(사용자 확정)**: 사용자가 직접 구성한 7개 덱(`pve-theme-machine-04`, `pve-theme-beast-04`, `pve-theme-beast-01`, `pve-theme-beast-03`, `pve-theme-orc-03`[+`A-113`], `pve-theme-murim-05`, `pve-theme-murim-03`)으로 최종 반영(나머지 35개 덱 유지).
- **변경**: `Server/Project333.PvpServer/Data/pve_ai_decks.json` · `docs/pve_ai_deck_drafts.json` · `docs/pve_ai_deck_drafts.md`(7개 덱 표 및 `beast-04` 제목 갱신) · `docs/pve_ai_decks.md` · `docs/antigravity_handoff.md`.
- **검증(소스 완료 · 격리 검증 완료 · 운영 미배포)**:
  - `Project333.PvpServer` / `Project333.AiChecks` Release 빌드 오류 0, `git diff --check` 경고 0.
  - `Project333.AiChecks --pve-ai-decks-only`: **PASS**(42덱 33장·전설/복사 제한·중복 없음·42개 합법적 AI 첫 행동·PvP 격리).
  - `Project333.AiChecks --deck-balance-only`(504판 = 덱당 24판, `79.9s`, 불법 명령 0건, 최신 `BiochemicalBomb BaseDamage=20` 포함):
    - 전체 **`StdDev 13.5%`**(최초 14.9% 대비 개선), 80%대·한 자릿수 극단 덱 소멸(최고 75.0%), **수정 7덱 전원 정상 구간(`37.5%~66.7%`) 안착**: `machine-04` 8.3%→**37.5%**, `beast-01`/`beast-03`/`beast-04` 모두 29.2%→**50.0%**, `orc-03` 83.3%→**66.7%**, `murim-05` 83.3%→**54.2%**, `murim-03` 70.8%→**54.2%**.
    - 테마 평균: 무림 59.0% · 오크 56.9% · 잡덱 56.0% · 주문력 52.1% · 야수 41.7% · 기계 37.5%.
- **다음 행동**: 임시 DB 통합 검증(`RunIsolatedRunAuthorityChecks.ps1`) → GitHub 커밋·푸시 → Lightsail 운영 서버 배포. (예약 해제.)

## 2026-12-07 — 생화학폭탄 기본 피해 20 (CC-20261207-06)

- **요청(사용자 확정)**: `생화학폭탄`(`BiochemicalBomb`) 효과 수치(기본 고정 피해) 25 → **20**. 비용(전력 4·골드 1)·4회 발동·4x2 범위·강화(매 레벨 +3 → Lv.3 29)는 유지.
- **변경**:
  - `BiochemicalBombRules.BaseDamage = 20`, `cards.json`(`damage: 20`, 효과 문구 `…20 고정 데미지를 입힌다.`), `BiochemicalBomb.asset` `_damage: 20`(에셋 효과 문구에는 숫자 없음), `CardDatabaseValidator` 오류 문구를 상수 기반으로.
  - 테스트: `ScriptedSpellEffectTests`(Lv.3 저장 피해 29, 4회 적중 HP를 `BaseDamage` 기준으로), `CardStatDisplayTests`(20/29), `CardDatabaseValidatorTests`(오류 문구), `AiPersistentHazardTests`·`AiMovementHazardTests`(25/26 경계 HP 등 고정값을 `BiochemicalBombRules.BaseDamage` 기준으로 바꿔 같은 의미 유지).
  - 문서: `card_details.md`, `card_catalog.md`, `battle_rules.md`, `special_effects.md`, `card_authoring_checklist.md`, `occupant_status_tooltips.md`, `pve_ai.md`, `conversation_decisions.md`.
- **카드 그림**: `CardArtwork/BiochemicalBomb.png`에는 피해 숫자가 인쇄돼 있지 않아 교체 불필요.
- **검증**: 서버 빌드 오류 0. `C:\After333Validation` EditMode(`ScriptedSpellEffectTests` 26/26, `CardStatDisplayTests` 37/37, `CardDatabaseValidatorTests` 84/84, `AiPersistentHazardTests` 17/17, `AiMovementHazardTests` 13/13, `AiHazardEscapeTests` 25/25) 통과(첫 실행에서 25 경계값 테스트 실패 → 기준 상수로 수정 후 재실행). `AiChecks --combat-log-previews-only` PASS. `AiChecks --timed-bomb-only`는 `CheckMixedAreaEffects`의 시한폭탄 카운트다운 검사(`CheckTick`)에서 실패: 이 fixture는 생화학 피해를 `25`로 직접 넣고 실패 지점도 생화학 수치와 무관하므로 **이번 변경 전부터 있던 실패로 판단** → 검사의 오래된 기대 순서 문제로 CC-20261208-01에서 해결. 전체 회귀·실기기 미실행.
- **반영 필요**: 서버와 `cards.json`을 함께 재배포 + 클라이언트 재빌드(DB 마이그레이션 불필요). 배포·재시작은 하지 않음. (예약 해제.)

## 2026-12-07 — 13레벨 강화 서술 문서를 Lv.3 체계로 갱신 (CC-20261207-05)

- **요청(사용자)**: 이전 13레벨 강화 체계 기준 문서를 현재 Lv.3 체계(2026-12-01) 기준으로 업데이트.
- **기준**: 코드 `CardUpgradeRules`(최대 Lv.3, 비용 3/33/333), `CardLevelStatRules`(표준 Lv.1·2 HP+3·Lv.3 ATK+3 / A-212·케르베로스·A-413 Lv.3 ATK+1 / HP 전용 건물·정찰 드론 매 레벨 HP+3), `SpellUpgradeRules`(강화 가능 마법 19종 매 레벨 +3), migration `0027`. 유닛·건물 Lv.3 값은 현재 `cards.json` 기본 능력치로 다시 계산.
- **변경(문서만)**:
  - `card_details.md`: 공통 강화 표, 카드별 `강화 가능 여부`·`레벨별 강화 규칙`·`Lv.3 결과`, 레벨별 표(0–13행 → 0–3행), 마법 효과수치·예시 계산(지진·메테오·뉴클리어·버서커·오라·골드 보너스 등). 파이어스피어 레벨표의 오래된 기본 피해 15를 현재 30으로 정정.
  - `card_authoring_checklist.md`: 새 카드 양식 Lv.1–3, 비용/마이그레이션 안내, 카드별 강화 정책 표.
  - `battle_rules.md`, `card_catalog.md`, `special_effects.md`(오크 전사/광전사 기본 ATK 정정 포함), `nuclear_fallout.md`, `implementation_contract.md`, 연출 문서(`red_dragon`·`a212`·`meteor`·`mana_cannon`·`gaebang_chief`·`firewall`·`fire_spear`·`earthquake`), `magic_amplification_circle.md`, `active_effects.md`, `owned_cards_ui.md`, `owned_cards_pixel_ui.md`, 비용 서술(`account_operation_retries.md`, `account_persistence_db_design.md`, `postgresql_db_implementation_plan.md`).
  - `meta_rules.md`: 날짜별 확정 bullet은 역사 기록으로 두고, 각 bullet 끝에 `Current since 2026-12-01`/`2026-12-01 이후 현재` 값을 덧붙임. 2026-10-02 운영 적용 문단은 "당시" 표기로 바꾸고 운영 DB `0027` 적용 여부는 미확인으로 명시.
- **의도적으로 유지**: 날짜별 이력·인계·검증 기록(`PROGRESS.md` 과거 항목, `codex_handoff.md`, `conversation_decisions.md`, `antigravity_handoff.md`, `shop_card_packs.md`의 2026-10-02 적용 기록, `single_device_login.md` 검증 기록, 감사·발표·대화 복구 문서).
- **검증**: card_details의 유닛·건물 `Lv.3` 수치 57곳을 `cards.json`+`CardLevelStatRules` 규칙으로 재계산해 불일치 0. 남은 `Lv.13`·`+1/레벨` 표기는 위 역사 기록과 meta_rules의 역사 bullet뿐. 수정 문서 `git diff --check` 경고 없음. 코드·데이터 변경 없음, 테스트 미실행(문서 전용).
- **참고**: 일부 문서의 기본 능력치 서술은 현재 `cards.json`과 다름(예: `card_authoring_checklist.md`의 탱크 80/80·대공포 20/20). 강화 결과는 현재 `cards.json` 기준으로 적었고, 기본 능력치 서술 자체는 이번 범위에서 고치지 않음. (예약 해제.)

## 2026-12-07 — 기가 팩토리 액티브 무비용 (CC-20261207-04)

- **요청(사용자 확정)**: `기가 팩토리`(`GigaFactory`) 액티브의 전력 1 소모 제거. 1턴 1회·아군 기계 유닛 선택 조건·행동불가 차단·손패 최대 매수 처리, 카드 비용(전력 3)·능력치·강화는 유지.
- **변경**:
  - `GigaFactoryRules.cs`: `ActivePowerCost`/`ActiveCost` 삭제, `SpecialEffectText` = `액티브: 1턴에 1번, 내 전장의 기계족 유닛을 선택한다. 선택한 유닛 카드를 얻는다.` `cards.json`·`GigaFactory.asset` 문구 동일 변경.
  - `ActiveEffectService.cs`: 기가 팩토리 판정은 기계 유닛 유무만 확인(자원 부족 거절 없음), 자원 차감·`BattleResourceChangeEvent` 제거(서버 `ResourceSpent` 전투기록 없음).
  - `CombatLogFormatter.cs`: 발동 줄 `… 액티브 발동: 선택한 기계 종족 카드 획득`. `CombatLogCompactRowModel.cs` 주석(`[액티브 획득]`).
  - 테스트: `GigaFactoryTests`(자원 0에서 기계 유닛 없음 거절·발동 시 자원/이벤트 불변, 복사 후 전력 유지, UI 클릭 흐름), `CombatLogCompactRowTests`(ResourceSpent 없는 병합), `Server/Project333.AiChecks/ActiveEffectChecks.cs`(자원 0 발동).
  - 문서: `card_catalog.md`, `card_details.md`, `active_effects.md`, `combat_log_attack_preview.md`, `conversation_decisions.md`.
- **카드 그림**: `CardArtwork/GigaFactory.png`(작업 전 이미 수정된 상태)에는 전력 소모 문구가 없음. 그림 문구는 `선택한 유닛의 카드를 얻는다.`로 데이터 문구(`선택한 유닛 카드를 얻는다.`)와 조사 하나만 다름.
- **검증**: 서버 빌드 오류 0, `AiChecks --active-effects-only` PASS(R-320·기가 팩토리 무비용), `C:\After333Validation` EditMode(`GigaFactoryTests` 4/4, `CombatLogCompactRowTests` 16/16, `CardDatabaseValidatorTests` 84/84, `R320Tests` 6/6, `PowerPlantTests` 18/18, `CombatLogAttackPreviewTests` 22/22) 통과. 전체 회귀·실기기 미실행.
- **반영 필요**: 서버와 `cards.json`을 함께 재배포 + 클라이언트 재빌드(DB 마이그레이션 불필요). 배포·재시작은 하지 않음. (예약 해제.)

## 2026-12-07 — PvE AI 42개 고정 덱 극단치 7덱 밸런스 조정 (AG-20261207-04)

- **요청(사용자 확정)**: 504판 자가대국 승률 진단에서 드러난 극단치 덱 구성을 먼저 다듬기.
- **변경(덱 데이터 + 문서, 코드·DB 마이그레이션 변경 없음)**:
  - `Server/Project333.PvpServer/Data/pve_ai_decks.json` · `docs/pve_ai_deck_drafts.json` · `docs/pve_ai_deck_drafts.md` 동시 갱신(각 덱의 전설·테마 정체성 유지, 33장·전설≤1·비전설≤3·`includeInDraft`·중복 없음 준수):
    - **약세 상향 4덱**: `pve-theme-machine-04`(타 문명 브릭·과도한 유지비 제거, `발전소×2`·`초소형 발전기×2`·`정찰 드론×2`·`플라잉 아이즈`·`스텔스 폭격기`·`A-212×2`·`A-301×2`·`생화학폭탄×2`·`백린 수류탄×2` 등 과학 화력·전력 보강), `pve-theme-beast-04`(전력 없는 과학 카드 제거, `불사조×2`·`무형지독`·`트랩-미러 필드`·`마나 위버×2`·`욕망의 단지`·초반 1~2코 보강), `pve-theme-beast-01`(무전력·고비용 브릭 축소, `마나 위버×2`·`금광 채굴꾼`·`엘프 장궁수`·`플라잉 아이`·`욕망의 단지` 추가), `pve-theme-beast-03`(`초소형 발전기`·`벽곡단`·`마나 포션` → `마나 위버×2`·`욕망의 단지`).
    - **강세 완화 3덱**: `pve-theme-orc-03`(용사+오크 광전사 정체성 유지, `무형지독`·`고독`·`메테오`·`생화학폭탄`·`케르베로스`·`욕망의 단지`·`오크 족장×2→1`·초반 원거리 압박 축소 후 `오크 광전사×2`·`오크 전사×2`·유틸리티로 완화), `pve-theme-murim-05`(`욕망의 단지×2→1`·`무형지독×2→1`·`무림맹 총군사×3→2`·`아이언 돔` 제거 → 무림 1~2코 및 `천살성`·`벽곡단`), `pve-theme-murim-03`(`생화학폭탄×2→1`·`불사조` → `살수×3`·`점혈`).
  - 문서: `docs/pve_ai_decks.md`, `docs/antigravity_handoff.md`.
- **검증(소스 완료 · 격리 검증 완료 · 운영 미배포)**:
  - `Project333.PvpServer` / `Project333.AiChecks` Release 빌드: **오류 0, 경고 0**.
  - `Project333.AiChecks --pve-ai-decks-only`: **PASS**(42덱 규칙·중복·선택·42개 합법적 AI 첫 행동·PvP 격리).
  - `Project333.AiChecks --deck-balance-only`(504판 = 덱당 24판, `80.8s`, 불법 명령 0건):
    - **6개 테마 평균 승률 수렴**: **잡덱 55.6% · 오크 52.1% · 주문력 50.7% · 무림 50.7% · 기계 45.8% · 야수 44.4%** (테마 격차 `20.8%p → 11.2%p`, `StdDev 14.9% → 13.9%`, 80%대·10% 이하 극단 덱 소멸: 최고 75.0% / 최저 20.8%).
    - 조정 덱 승률 변화: `orc-03` 83.3%→62.5%, `murim-05` 83.3%→41.7%, `murim-03` 70.8%→62.5%, `machine-04` 8.3%→70.8%, `beast-04` 29.2%→54.2%, `beast-03` 29.2%→33.3%, `beast-01` 29.2%→25.0~37.5%.
- **다음 행동**: 임시 DB 통합 검증(`RunIsolatedRunAuthorityChecks.ps1`) → GitHub 커밋·푸시 → Lightsail 운영 서버 배포. (예약 해제.)

## 2026-12-07 — AI 2단계 전술 보강 · 42덱 밸런스 진단 (AG-20261207-03)

- **요청(사용자 확정)**: 2단계 전술 보강(`AiLethalSolver` 방어벽 제거·우회·화상 킬각 보강 + `AiActionGenerator` 불필요 분기 정리 + 42개 고정 덱 개별 승률 밸런스 진단).
- **변경(공용 Runtime + 오프라인 검사기, DB 마이그레이션·덱 데이터 수정 없음)**:
  - `AiLethalSolver.cs` · `AiDecisionService.cs`: `FormlessPoision`(무형지독)·`Gu`(고독)·`Jetpack`(제트팩)·`WhitePhosphorusGrenade`(백린 수류탄, 턴 종료 화상 및 기존 활성 화염 구역 상한 반영) 킬각 탐색 추가 및 첫 호출 JIT 보호용 킬각 예산 상한 `15ms → 35ms` 조정.
  - `AiActionGenerator.cs`: `useSmartPruning` 경로에서 `ManaShield`/`PlasmaShield` 적 전장 대상, `Gu`/`HuanShu`/`CheonraJimang` 비합법 대상(마스터·건물·은신·봉인·빈 타일 부족), 아군 파괴 연쇄 없는 자진 `FireSpear`/`Firewall` 후보 제거.
  - `AiPositionEvaluator.cs`: `ManaShield`/`PlasmaShield` 전용 예방 평가와 중복 계산되던 일반 방어력 가점을 제거해 위협 없는/중복 쉴드 시전을 차단하고 `ManaShieldTests`/`PlasmaShieldTests` AI 정합성 불변식 복구.
  - `AiPhaseOneOverhaulTests.cs`: 신규 전술 단위 테스트 5건 추가(무형지독·고독·제트팩·백린탄 킬각 + `AiActionGenerator` 가지치기 검증).
  - `Server/Project333.AiChecks/AiOverhaulBenchmarkChecks.cs` · `Program.cs`: 42덱 504판 대칭 미러 밸런스 진단(`--deck-balance-only`) 추가.
  - 문서: `docs/pve_ai.md`, `docs/pve_ai_decks.md`, `docs/antigravity_handoff.md`.
- **검증(소스 완료 · 격리 검증 완료 · 실기기/운영 미배포)**:
  - **Unity EditMode (`C:\After333Validation`, `ai_phase2_tactical_editmode.xml`)**: AI 22개 스위트 **400/400 PASS**(신규 5건 포함), `ManaShieldTests`·`PlasmaShieldTests`·`FormlessPoisionTests`·`WhitePhosphorusGrenadeTests`·`JetpackTests`의 AI/전투 테스트 전원 통과(742/744, 실패 2건은 이전 커밋의 `CanonicalSpecsAndOldSpellMagnitudeDefaultsRemainCompatible` 선행 이슈).
  - **서버 빌드 & 검사**: `Project333.PvpServer` Release 오류 0, `git diff --check` 경고 0, `--pve-ai-decks-only`(42덱) PASS.
  - **240판 AI 벤치마크 (`--ai-benchmark-only`)**: **vs 구 3-Beam 60.0%**(신규 아키타입 **64.6%**, p95 `34.80ms` < 구 `37.61ms`, 킬각 74회), **vs Phase-1 60.0%**(신규 아키타입 **66.7%**, 턴당 `31.19ms`, 킬각 73회), 불법 명령·상태 오염 0건.
  - **42덱 밸런스 리그전 (`--deck-balance-only`, 504판 = 덱당 24판, `79.7s`, 불법 명령 0건)**: 테마 평균 **오크 58.3% · 무림 57.6% · 잡덱 53.7% · 주문력 52.1% · 기계 42.6% · 야수 37.5%**; 36/42덱이 33.3%~66.7% 정상 구간(`StdDev 14.9%`). 극단치 상위 `pve-theme-murim-05`(83.3%)·`pve-theme-orc-03`(83.3%)·`pve-theme-murim-03`(70.8%), 하위 `pve-theme-beast-01`(29.2%)·`pve-theme-beast-04`(29.2%)·`pve-theme-machine-04`(8.3%, 2승 22패).
- **다음 행동**: 사용자 판단에 따라 극단치 덱(`machine-04` 등) 조정 여부 결정 → 임시 DB 통합 검증(`RunIsolatedRunAuthorityChecks.ps1`) → GitHub 커밋·푸시 → Lightsail 서버 배포. (예약 해제.)

## 2026-12-07 — AI 후반부 개편: Self-Play 경량 Value/Policy MLP (AG-20261207-02)

- **요청(사용자 확정)**: 42개 실제 고정 덱을 대상으로 후반부(오프라인 Self-Play 학습기 `Project333.AiTrainer` + 순수 C# 경량 Value/Policy MLP 추론기) 구현·학습·승률 검증.
- **변경(공용 Runtime + 서버 + 오프라인 학습기, DB 마이그레이션 불필요)**:
  - 공용 신규: `AiStateFeatureExtractor.cs`(+ `.meta`, 상태 88차원·행동 16차원 무할당 추출, 상대 비공개 손패/덱/트랩 배제), `AiNeuralValueModel.cs`(+ `.meta`, 순수 C# 9.0 Value `88→96→48→1` + Policy `16→24→1` MLP·자체 JSON 파서), `Assets/Project333/Resources/Project333/Data/ai_value_model.json`(+ `.meta`, 119.1 KB, Gen 3·3,600판 학습 가중치), `Assets/Project333/Tests/EditMode/AiNeuralModelTests.cs`(+ `.meta`).
  - 탐색·서버·클라이언트 통합: `AiDecisionService.cs`(`CreatePhaseTwoNeural`, Value/2-Ply Reply Value/Policy Prior 통합 + 오프라인 학습 전용 탐색 노이즈), `AiOpponentReplyEvaluator.cs`(`postReplyState` 반환), `AiConcurrencyGate.cs`(평시 `100/45`·중부하 `100/35`·피크 `75/0`), `Project333.PvpServer.csproj`(`Data/ai_value_model.json` 자동 복사), `Program.cs`(모델 로드 로그), `BattleBootstrapper.cs`(로컬 PvE `Resources.Load` 연동), `AiOverhaulBenchmarkChecks.cs`(Phase-2 vs Legacy / vs Phase-1 240판 대칭 벤치마크).
  - 오프라인 학습기 신규: `Server/Project333.AiTrainer/`(`Project333.AiTrainer.csproj`, `SelfPlayGameRunner.cs`, `NeuralMlpTrainer.cs`, `Program.cs`).
  - 문서: `docs/pve_ai.md`, `docs/conversation_decisions.md`, `docs/antigravity_handoff.md`.
- **검증(소스 완료 · 격리 검증 완료 · 실기기/운영 미배포)**:
  - **Self-Play 학습**: 42개 덱 대상 **3세대 × 1,200판 = 3,600판**(`138,979` 상태·`160,000` 행동 샘플), `valMSE` `0.4750 → 0.3665 → 0.3306`, 검증 승패 정확도 **75.6%**.
  - **Unity EditMode (`C:\After333Validation`, `ai_phase2_editmode.xml`)**: AI 22개 스위트 **395/395 PASS**(`1.21s`, 기존 391 + 신규 `AiNeuralModelTests` 4).
  - **서버 Release 빌드 & 오프라인 검증**: 오류 0, `PveAiDeckChecks`(42덱) PASS, `AiOverhaulBenchmarkChecks` PASS.
  - **240판 대칭 미러 벤치마크**:
    - **Phase-2 Neural vs 구 3-Beam AI (120판)**: 전체 **61.7% (74승 46패)** — 사용자 42덱 카탈로그 **62.5% (45승 27패)**, 신규 아키타입 **60.4% (29승 19패)**; 턴당 평균 **33.29ms**(`p95 34.59ms`, 구 AI `31.79ms`와 동급, 불법 명령·상태 오염 0건).
    - **Phase-2 Neural vs Phase-1 휴리스틱 AI (120판)**: 전체 **55.8% (67승 53패)**; 턴당 평균 **29.34ms**(불법 명령·상태 오염 0건).
- **다음 행동**: 온라인 반영 시 서버 재배포(`Data/pve_ai_decks.json`·`Data/ai_value_model.json` 포함, DB 마이그레이션 불필요), 로컬 PvE 및 `JarOfGreed`/`R-320` 반영 시 클라이언트 재빌드. 원할 때 GitHub 커밋·푸시 및 배포 진행. (예약 해제.)

## 2026-12-07 — PvE AI 고정 덱 42종 서버 반영 (AG-20261207-01)

- **요청(사용자 확정)**: 사용자가 편집한 [docs/pve_ai_deck_drafts.md](docs/pve_ai_deck_drafts.md)의 **42개 고정 덱**(오크 6 · 주문력 6 · 기계 9 · 야수 6 · 무림 6 · 잡덱 9, 총 1,386장, 고유 카드 114종)을 서버 실행 데이터에 반영.
- **변경**:
  - `Server/Project333.PvpServer/Data/pve_ai_decks.json` · `docs/pve_ai_deck_drafts.json`: 기존 10덱을 사용자 42덱으로 전면 교체(전설 index 0·희귀도순 정렬, UTF-8 무BOM).
  - `docs/pve_ai_deck_drafts.md`: 마크다운 표기 미세 오타 3곳(`트랩-리턴1`·`영약:공청석유1`·`A_113` 및 쉼표) 정리 및 반영 상태 갱신.
  - `Server/Project333.AiChecks/PveAiDeckChecks.cs`: 42덱 검증·`< MinimumDeckCount(10)` 9덱 거부·42덱 합법적 AI 첫 행동 검사로 갱신. `AiOverhaulBenchmarkChecks.cs` 카탈로그 표기 정리.
  - 문서: `docs/pve_ai_decks.md`, `docs/conversation_decisions.md`, `docs/antigravity_handoff.md`.
- **검증(소스 완료 · 격리 검증 완료 · 운영 미배포)**:
  - `.NET 8` 서버 Release 빌드(`--artifacts-path .\TempBuild\AgentCheck`): **오류 0**.
  - `Project333.AiChecks --pve-ai-decks-only`: **PASS**(42덱 전체 선택·33장·전설 ≤1·비전설 ≤3·`includeInDraft`·14개 오류 입력 거부·자유 희귀도 1건 허용·42개 합법적 AI 명령·PvE 선택·PvP 덱 보존).
  - `Project333.AiChecks --ai-benchmark-only`: **PASS**(모드별 강화 Lv.1/Lv.1~3·멀리건·JSON 복구·`AiConcurrencyGate` + 42덱 포함 100판 대칭 미러 벤치마크: 전체 51.0% / 신규 아키타입 55.0%, 턴당 평균 25.90ms vs 구 31.32ms, 불법 명령·상태 오염 0건).
- **다음 행동**: 이 42개 실제 고정 덱을 학습 데이터로 사용해 AI **후반부(오프라인 Self-Play `Project333.AiTrainer` + 경량 C# Policy/Value MLP)** 진행 가능. 온라인 반영 시 서버 재배포 필요(DB 마이그레이션 불필요). (예약 해제.)

## 2026-12-07 — 욕망의 단지 드로우 2 → 3장 (CC-20261207-03)

- **요청(사용자 확정)**: `JarOfGreed` 효과를 카드 2장 드로우 → **3장 드로우**. 비용 골드 1·레어·중립·강화 불가·덱 빌딩 On/보상 Off는 그대로.
- **변경**: `JarOfGreedRules`(`DrawCount = 3`, 효과 문구), `cards.json`(`effectAmount: 3`, `effectText`), `JarOfGreed.asset`(`_effectAmount`/`_effectText`), `CardDatabaseValidator` 오류 문구, `JarOfGreedTests`(테스트 덱 3장, 3장 드로우·덱 소진 피해 0/1/2장 경우), 서버 `AiChecks/CombatLogPreviewChecks`(#19 드로우 미리보기 3장). 문서 `jar_of_greed.md`·`card_details.md`·`card_catalog.md`·`battle_rules.md`·`card_authoring_checklist.md`·`special_effects.md`·`combat_log_catalog.md`·`conversation_decisions.md`.
- **검증**: `AiChecks` 빌드 오류 0, `--combat-log-previews-only` PASS. `C:\After333Validation` EditMode `JarOfGreedTests` 19/19, `CardDatabaseValidatorTests` 84/84, `CombatLogCompactRowTests` 16/16, `CardUpgradeRulesTests` 63/63. 전체 회귀·실기기 미실행.
- **남은 일**: 사용자 카드 그림 `CardArtwork/JarOfGreed.png`에 "카드를 2장 드로우한다."가 인쇄돼 있음(원본 보존, 수정 안 함). 반영 시 서버·`cards.json` 재배포 + 클라이언트 재빌드(DB 마이그레이션 불필요). (예약 해제.)

## 2026-12-07 — PvE AI 잡덱 초안 10개 (CC-20261207-02)

- **요청**: 문명 구분 없이 시너지 위주의 잡덱 10개 초안.
- **변경(문서만)**: 사용자가 편집 중인 [docs/pve_ai_deck_drafts.md](docs/pve_ai_deck_drafts.md) 끝에 `## 잡덱` 절(`pve-theme-mixed-01`~`10`) 추가. 기존 덱 표는 건드리지 않음. `pve_ai_deck_drafts.json`과 서버 `pve_ai_decks.json`은 갱신하지 않음.
- **검증**: 현재 `cards.json` 기준 10/10 덱이 33장, 전설 1장, 같은 카드 최대 3장, `includeInDraft`, 구성 중복 없음(희귀도 장수 규칙은 CC-20261207-01로 폐지). AI 대전 시험은 하지 않음. (예약 해제.)

## 2026-12-07 — PvE AI 덱 희귀도별 장수 규칙 폐지 (CC-20261207-01)

- **요청(사용자 확정)**: AI 고정 덱의 희귀도별 장수 규칙(전설1/유니크5/레어9/언커먼11/커먼7) 제거.
- **변경**: `PveAiDeckCatalog.cs`에서 `RarityCounts` 검사 삭제. 남은 검사는 덱당 33장, 전설 최대 1장(`MaxLegendaryCardsPerDeck`), 같은 비전설 최대 3장, `includeInDraft`, 덱 id·구성 중복 없음, 최소 10덱. `Program.cs` 시작 로그 문구, `AiChecks/PveAiDeckChecks.cs`(희귀도 할당 검사 삭제 → 전설 1장 이하 확인, 희귀도 구성이 다른 33장 덱 허용 확인 1건, 서로 다른 전설 2장 덱 거부로 교체), 문서 `pve_ai_decks.md`·`conversation_decisions.md`·서버 `README.md`. 기존 10덱 데이터는 그대로.
- **검증**: `AiChecks` Release 빌드 오류 0, `--pve-ai-decks-only` PASS. 운영 배포·재시작은 하지 않음(반영 시 서버 재배포 필요, DB 마이그레이션 불필요).
- **참고**: 사용자가 편집 중인 `docs/pve_ai_deck_drafts.md` 머리말의 옛 규칙 설명은 손대지 않음. (예약 해제.)

## 2026-12-06 — PvE AI 테마 덱 초안 30개 (CC-20261206-03)

- **요청**: 오크·주문력·기계·야수·무림 테마로 덱 5~6개씩 초안 작성. 사용자가 편집해서 사용.
- **변경(문서만)**: [docs/pve_ai_deck_drafts.md](docs/pve_ai_deck_drafts.md)(덱별 희귀도 표, 초안 메모)와 [docs/pve_ai_deck_drafts.json](docs/pve_ai_deck_drafts.json)(`pve_ai_decks.json` 형식, id `pve-theme-<테마>-NN`). 서버 `Data/pve_ai_decks.json`과 코드는 바꾸지 않음.
- **검증**: 현재 `cards.json` 기준으로 `PveAiDeckCatalog.FromJson`의 조건(33장, 희귀도 1/5/9/11/7, 전설 1장·그 외 최대 3장, `includeInDraft`, 중복 항목·동일 구성 없음)을 PowerShell로 같은 방식으로 검사해 30/30 통과. 서버 로더 실행·AI 대전 시험은 하지 않음.
- **다음 행동**: 사용자 편집 후 `pve_ai_decks.json`에 반영할 때 `AiChecks --pve-ai-decks-only` 실행. (예약 해제.)

## 2026-12-06 — AI 전반부 개편 (AG-20261206-01)

- **요청(사용자 확정)**:
  1. 기존 체크포인트 + Claude Code의 `R-320` 변경을 먼저 GitHub(`origin/main`)에 커밋·푸시(`f9e62afc`, `e72af819`, `25d0208c`).
  2. AI 덱은 추후 사용자가 직접 작성할 **고정 아키타입 테마 덱 15~20종** 구조로 대비(`PveAiDeckCatalog` `>= 10` 완화, 기존 10덱 유지).
  3. AI 카드 강화 레벨은 **골드 던전 Lv.1 고정**, **일반 전투 AI 전환은 플레이어 런 승수·덱 평균 강화에 맞춰 Lv.1~3 유동 적용**(강화 불가 Lv.0).
  4. **전반부 먼저 완성·승률 검증** 후 후반부(오프라인 Self-Play `Project333.AiTrainer` + 경량 C# Policy/Value MLP) 진행.
- **변경(공용 Runtime + 서버, DB 마이그레이션 불필요)**:
  - 신규 공용 파일: `AiLethalSolver.cs`, `AiOpponentReplyEvaluator.cs`, `AiMulliganPolicy.cs`, `AiUpgradeLevelPolicy.cs` (+ `.meta`), `Assets/Project333/Tests/EditMode/AiPhaseOneOverhaulTests.cs` (+ `.meta`).
  - 수정 공용 파일: `AiBattleSimulation.cs`(서비스 인스턴스 재사용·확정 행동 1-샘플·상대 턴 종료 위험에 `BlueDragon`/`WhitePhosphorusGrenade` 추가), `AiMovementPolicy.cs`(백린 수류탄 2×2 회피·탈출), `AiPositionEvaluator.cs`(빙결·스턴·폐관수련·오크 오라·드래곤·드로우 엔진·방어력 등 신규 카드 확장 평가), `AiActionGenerator.cs`(공개 전장 전용 액션 생성기·공격 우선 정렬·아군 비파괴 자해 마법 제거), `AiDecisionService.cs`(Depth-8 반복 심화 킬각 솔버·2-Ply 상대 보드 킬 `-500,000` 방어·턴 플랜 캐싱·같은 턴 소환 이동 편법 차단·`CreateLegacyThreeBeam()` 비교 프리셋).
  - 서버 파일: `AiConcurrencyGate.cs`(신규, 동시성 `Clamp(CPU,2,4)` + 큐 깊이별 120/80/45ms 적응형 예산), `BattleSession.cs`(AI 오프닝 멀리건, 모드별 AI 카드 강화 적용 및 `BattleSessionPersistenceSnapshot.AiCardUpgradeLevels` JSON 복구), `BattleCardUpgradeLevelService.cs`·`BattleClientConnection.cs`·`Program.cs`(`draft_runs.wins` 로드), `PveAiDeckCatalog.cs`(`>= MinimumDeckCount(10)`).
  - 검증·벤치마크 도구: `Server/Project333.AiChecks/AiOverhaulBenchmarkChecks.cs` 및 `Program.cs`(`--ai-benchmark-only`, `--ai-ablation-only`).
  - 문서: `docs/pve_ai.md`, `docs/conversation_decisions.md`, `docs/antigravity_handoff.md`.
- **검증(소스 완료 · 격리 검증 완료 · 실기기/운영 미배포)**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ai_final_editmode.xml`): AI 테스트 21개 스위트 **391/391 PASS**(`1.34s`, 기존 385 + 신규 6).
  - `.NET 8` 서버 Release 빌드(`--artifacts-path .\TempBuild\AgentCheck`): **오류 0**.
  - `Project333.AiChecks`: `--pve-ai-decks-only`, `--meteor-only`, `--active-effects-only`, `--ai-benchmark-only`(모드별 강화·멀리건·스냅샷 복구·`AiConcurrencyGate`) 모두 **PASS**.
  - **100판(50쌍 대칭 미러) 구 3-Beam AI 대비 승률 벤치마크**: 전체 **53.0% (53승 47패)** — 신규 113장 아키타입 덱 **60.0% (24승 16패)**, 구 10덱 **48.3% (29승 31패)**; 평균 턴당 CPU **39.42ms**(구 AI 43.82ms 대비 ~10% 단축, p95 39.38ms, 킬각 솔버 50회 발동, 불법 명령·상태 오염 0건).
  - 참고: 기존 `TimedBombChecks.CheckMixedAreaEffects` 실패는 이전 커밋(`458db0aa`)의 `TurnStartService.ResolveFallout` 선행 순서에 따른 선행 이슈로 본 작업과 무관해 미수정.
- **다음 행동**: 사용자 확인 후 ① 후반부(오프라인 Self-Play `Project333.AiTrainer` + 경량 C# Policy/Value MLP 학습으로 전략 승률 65~75%+ 도약) 진행 여부 결정 및 ② 사용자가 작성할 15~20종 고정 아키타입 덱 반영. 온라인 반영 시 서버 재배포 필요(로컬 PvE 포함 시 클라이언트 재빌드, DB 마이그레이션 불필요). (예약 해제.)

## 2026-12-06 — R-320 기본 HP 10 (CC-20261206-02)

- **요청(사용자 확정)**: `R-320` 기본 HP 20 → **10**. 비용 전력 4·ATK 3·무비용 액티브(회복량 20)는 그대로, 표준 강화 → Lv.3 6/16.
- **변경**: `R320Rules.BaseHealth = 10`, `cards.json` `health: 10`, `R-320.asset` `_health: 10`, `CardDatabaseValidator` 오류 문구(HP 10), `R320Tests`(HP 10, Lv.3 16, 테스트용 R-320 HP 10), 문서 `card_catalog.md`·`card_details.md`·`active_effects.md`·`conversation_decisions.md`. 카드 그림에는 HP 숫자가 인쇄돼 있지 않음.
- **검증**: 서버 빌드 오류 0, `AiChecks --active-effects-only` PASS, `C:\After333Validation` EditMode(`R320Tests` 6/6, `CardDatabaseValidatorTests` 84/84, `CardUpgradeRulesTests` 63/63, `UnitRaceTests` 71/71) 통과. 전체 회귀·실기기 미실행.
- **반영 필요**: 서버와 `cards.json`을 함께 재배포 + 클라이언트 재빌드(DB 마이그레이션 불필요). 배포·재시작은 하지 않음. (예약 해제.)

## 2026-12-06 — R-320 비용 전력 4 · 액티브 무비용 (CC-20261206-01)

- **요청(사용자 확정)**: `R-320` 카드 비용 전력 3 → **4**. 액티브(1턴 1회, 같은 열 반대 행 기계 종족 유닛 HP 20 회복)의 전력 1 소모 제거. 발동 횟수·대상 조건·행동불가 차단·AI 판단(대상 HP 감소 시에만)은 유지.
- **변경**:
  - `R320Rules.cs`: `PlayPowerCost = 4`, `ActivePowerCost`/`ActiveCost` 삭제, `SpecialEffectText` = `액티브: 1턴에 1번, 같은 열의 기계 종족의 체력을 20 회복한다`.
  - `cards.json`·`ScriptableObjects/StarterTen/Cards/R-320.asset`: 비용 전력 4, 특수효과 문구 동일하게 변경.
  - `ActiveEffectService.cs`: R-320 비용 판정은 항상 통과, 자원 차감·`BattleResourceChangeEvent` 기록 제거(→ 서버 `ResourceSpent` 전투기록도 생성되지 않음).
  - `CombatLogFormatter.cs`: 발동 줄 `… 액티브 발동`(비용 문구 제거). `CombatLogCompactRowModel.cs` 주석 갱신(1행 병합은 `[액티브 +회복]`).
  - `CardDatabaseValidator.cs`: 비용 오류 문구를 상수 기반으로 변경(검사값은 `PlayPowerCost` 사용).
  - 테스트: `R320Tests`(비용 4, 무비용 발동·자원/이벤트 불변, 자원 0에서도 발동, 로그 문구), `CombatLogCompactRowTests`(ResourceSpent 없는 R-320 병합), `Server/Project333.AiChecks/ActiveEffectChecks.cs`(전력 불변).
  - 문서: `card_catalog.md`, `card_details.md`, `active_effects.md`, `combat_log_attack_preview.md`, `conversation_decisions.md`.
- **사용자 조치 필요**: `CardArtwork/R-320.png`에 이전 비용 **3**과 `전력 1 소모` 문구가 인쇄돼 있음 → 사용자가 그림 교체(에이전트 미수정).
- **검증**:
  - 서버 `dotnet build … --artifacts-path .\TempBuild\AgentCheck` 오류 0(기존 경고 118).
  - `AiChecks --active-effects-only` PASS(R-320 양 좌석 무비용 +20 회복, GigaFactory·발전소 포함).
  - `C:\After333Validation` EditMode 필터 실행(`R320Tests`, `CombatLogCompactRowTests`, `CardDatabaseValidatorTests`, `PowerPlantTests`, `GigaFactoryTests`, `CombatLogAttackPreviewTests`) **150/150 통과**. 전체 회귀·실기기 미실행.
  - 수정 파일 기준 `git diff --check` 새 경고 없음.
- **반영 필요**: 온라인 반영 시 **서버 재배포와 `cards.json`을 함께** 올리고 클라이언트 재빌드 필요(DB 마이그레이션 불필요). 배포·재시작은 하지 않음. (예약 해제.)

## 2026-12-05 — 손패 카드 정적 정의 캐시 Play 진입 시 초기화 (AG-20261205-04)

- **원인**: `HandCardTextView`가 `Resources/Project333/Data/cards.json`을 정적 필드(`s_runtimeCardDefinitionProvider` / `s_runtimeCardDefinitionProviderLoadAttempted`)에 캐시하면서 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`에서 초기화하지 않아, `cards.json` 변경 후 도메인 리로드 없이 Play에 진입할 때 소환 판정(`BattleBootstrapperConfigResolver`, 매번 새로 로드)은 `40`으로 동작하는데 손패 숫자만 이전 캐시(`60`)로 남을 수 있었다. (`Troll.png` 아트 자체에는 숫자가 없고 `cards.json`·`Troll.asset` 모두 `40/60` 확인.)
- **수정(클라이언트 전용)**:
  - `HandCardTextView.cs`: `ResetOpaqueRuntimeArtworkCache()`(`SubsystemRegistration`)에서 `s_runtimeCardDefinitionProvider = null`, `s_runtimeCardDefinitionProviderLoadAttempted = false`를 함께 초기화.
  - `TrollTests.cs`: `HandCardTextView` 캐시 초기화 후 `Troll` 공격력 `40` / 체력 `60` 로드 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `hand_troll_cache.xml`): `TrollTests`·`OrgeTests` **2/2 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-05 — 전투기록 숨김 버튼 설정 메뉴 이동 (AG-20261205-03)

- **요청(사용자 확정)**:
  - 전투 화면 위 전투기록 `숨김` 버튼을 전투씬 설정 메뉴로 이동.
- **수정(클라이언트 전용)**:
  - `After333CombatLogSettings.cs`: `IsHidden`(`After333.CombatLog.Hidden`, `PlayerPrefs` 저장), `SetHidden(bool)`, `SetWindowMode(bool hidden, bool expanded)` 추가.
  - `GlobalSettingsMenuController.cs`: 설정 메뉴(`AudioPanel`)의 `전투기록 창` 행에 `CombatLogHiddenButton`(`숨김`)을 추가해 `숨김` / `축소` / `확대` 3버튼(`90×48`, `-272/-172/-72`)으로 정렬하고 실시간 반영.
  - `CombatLogTextView.cs`: 전투 화면 위 플로팅 `CombatLogCollapseToggleButton`(`숨김`/`기록 +N`) 제거, `After333CombatLogSettings.IsHidden` 변경에 따라 스크롤 영역·외곽 프레임·스크롤 페이드·미니 스크롤바·`최신으로` 버튼 즉시 숨김/복원.
  - `CombatLogCompactRowTests.cs`: 설정 `숨김`/`축소`/`확대` 버튼 전환 및 전투 화면 플로팅 숨김 버튼 미생성·설정 연동 숨김/복원 검증 갱신.
  - 문서: `docs/combat_log_attack_preview.md`, `docs/antigravity_handoff.md`, `docs/conversation_decisions.md` 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `combatlog_hide_settings.xml`): `CombatLogCompactRowTests`·`EffectsVolumeTests`·`ScrollReadingPositionTests` **26/26 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-05 — 트롤·오우거 공격력 조정 (AG-20261205-02)

- **요청(사용자 확정)**:
  - `트롤`(`Troll`) 기본 공격력 `60 → 40`(40/60, 물리 방어 10), `오우거`(`Orge`) 기본 공격력 `40 → 30`(30/50).
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `Troll.attack = 40`, `Orge.attack = 30`.
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/Troll.asset`, `Orge.asset`: `_attack` 각각 `40`, `30` 반영.
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `ValidateTroll`·`ValidateOrge` 공격력 기대값 및 오류 메시지 갱신.
  - `Assets/Project333/Tests/EditMode/TrollTests.cs`, `OrgeTests.cs`: JSON·ScriptableObject 공격력 기대값 갱신.
  - 문서: `docs/card_catalog.md`, `docs/antigravity_handoff.md`, `docs/conversation_decisions.md` 갱신.
- **검증**:
  - 서버 Release 빌드(`Project333.PvpServer.csproj`): **오류 0**.
  - 격리 Unity EditMode(`C:\After333Validation`, `troll_orge_atk.xml`): `OrgeTests`·`TrollTests`·`CardDatabaseValidatorTests` **86/86 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - **반영 필요**: `cards.json` 및 `CardDatabaseValidator.cs` 변경으로 온라인 반영 시 **서버 재배포**와 **클라이언트 재빌드**가 필요(DB 마이그레이션 불필요). (예약 해제.)

## 2026-12-05 — 튜토리얼 개방 방주 Idle 하얀 깜빡임 · 덱 빌딩 대사 진행 시 제시 이펙트 반복 수정 (AG-20261205-01)

- **원인**:
  1. `Assets/Unit/GaebangChief/Idle.png` 및 `Idle.anim`이 3프레임(`Idle_0`~`Idle_2`)으로 변경되었으나 `Assets/Tutorial_VSlice.unity`의 `TutorialSceneController._guideIdleFrames`에 기존 4번째 프레임(`fileID: -1935143525`)이 Missing(`null`) 참조로 남아 있어 12fps 순환 시 4프레임마다 `Image.sprite = null`(하얀 사각형)이 반복 표시됐다.
  2. 덱 빌딩 튜토리얼에서 개방 방주 대사의 `다음` 버튼을 누를 때마다 `TutorialSceneController.PresentRealScene`이 같은 제시 카드 3장에 대해 `DraftOverlayPresenter.ShowOffer`를 다시 호출했고, `ShowOffer`가 매번 `RarityAura.PlayEntrance()`와 `PlayLegendaryOpeningBurst()`를 무조건 재실행했다.
- **수정(클라이언트 전용)**:
  - `Assets/Tutorial_VSlice.unity`: `_guideIdleFrames`에서 누락된 4번째 참조(`-1935143525`) 제거(사용자 `GaebangChief` 아트·애니메이션 파일 미수정).
  - `TutorialSceneController.cs`, `TutorialSceneController.View.cs`: `EnsureValidGuideIdleFrames()`로 `null` 슬롯을 자동 제외해 향후 스프라이트 프레임 수가 바뀌어도 `GuidePortrait`가 `null`(흰 사각형)을 표시하지 않도록 방어.
  - `DraftOverlayPresenter.cs`: `_lastPresentedOfferKey`(`PickNumber`, `IsLegendaryOpeningOffer`, 후보 카드 ID 목록)를 기록해 오버레이가 이미 표시된 상태에서 동일한 제시 카드가 다시 들어오면 `PlayEntrance()` 및 `PlayLegendaryOpeningBurst()`를 재실행하지 않도록 수정(`Hide`/`ShowValidationMessage`/`PlayDeckCompleteCelebration` 시 초기화, 새 제시 카드에서는 정상 재생).
  - 테스트: `TutorialSceneControllerTests.TutorialSceneGuideIdleFramesHaveNoMissingSpritesAndControllerSkipsNullSlots`, `DeckBuildingTutorialNextDialogueDoesNotReplayOfferEntranceEffects`, `DraftCardRarityAuraTests.DraftOverlayPresenter_ShowOffer_SameOfferDoesNotReplayEntranceOrLegendaryBurst` 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `tutorial_idle_and_draft_fx.xml`): `TutorialSceneControllerTests`·`DraftCardRarityAuraTests` **32/32 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 전투 종료 안내 문구 제거 · 전투기록 탭 타일 위치 생존 소환물만 표시 (AG-20261204-15)

- **요청(사용자 확정)**:
  - 전투 종료 화면의 `'화면을 터치하면 계속합니다'` 문구 제거.
  - 전투기록 행 탭 시 타일 위치 표시는 행의 모든 소환물이 살아 있을 때만 표시하지 않고, **하나라도 살아 있으면 살아 있는 해당 소환물들이 현재 위치한 타일들만** 반짝이도록 수정.
- **수정(클라이언트 전용)**:
  - `BattleOutcomeBannerView.cs` / `BattleOutcomeBannerTests.cs`: `ContinueHintLabel` 제거(화면 클릭 즉시 드래프트 이동·60초 타이머·`전투기록 보기`/`계속하기` 동작은 유지).
  - `BattleBootstrapper.CombatHistory.cs`: `HighlightCombatLogOccupants`에서 사망·부재 `RuntimeId`를 만나면 전체를 중단(`return 0`)하지 않고 건너뛰어(`continue`), `CurrentBattleState` 및 `TileView.CurrentOccupant`에 살아 있는 소환물들의 현재 타일만 펄스 재생(전원 사망·비전장 행은 0 반환·미표시).
  - `CombatLogCompactRowModel.cs`: `CollectLocateRuntimeIds`·`PopulateLocateRuntimeIdsForRange`·`TryBuildGroupedFalloutRows`에서 사망한 쪽(`SourceRemoved`/`TargetRemoved`/`preview.Died`)만 제외하고 생존한 관련 전장 소환물의 `RuntimeId`는 유지(`DestroyedByMark`도 출처가 생존 전장 소환물이면 유지).
  - `CombatLogCompactRowTests.cs`: `NuclearPlantSubRows_MoveCompression_FalloutGrouping_Frame_HideToggle_AndTapLocateSurvivingWork`에서 처치 행 생존 공격자 유지, 전원 사망 시 0, 일부 생존(1사망+1생존) 시 생존 타일 1개만 반짝임, 전원 생존 시 2개 모두 반짝임 검증.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `combatlog_locate_surviving.xml`): `CombatLogCompactRowTests` **16/16 PASS** (`UnityExit=0, failed=0, skipped=0`); 직전 `BattleOutcomeBannerTests`+`CombatLogCompactRowTests` **20/20 PASS**.
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 전투기록 3·4·5·6번 개선 · 원자력발전소 폭발 하위 행 · 탭 타일 위치 표시 버그 수정 (AG-20261204-14)

- **요청(사용자 확정)**:
  - 3(외곽 미세 프레임)·4(연속 동일 유닛 이동 압축 + 낙진 동시 피해 그룹화)·5(롱프레스 카드 미리보기 0.12초 등장 연출)·6(전투기록 창 숨김/펼침 미니 토글) 적용.
  - 원자력 발전소 폭발 피해 행들을 원자력 발전소 사망 행 아래 하위 행으로 들여쓰기.
  - 전투기록 행 탭 시 죽은 소환물·엉뚱한 타일이 반짝이던 버그 수정(관련 소환물이 **모두** 아직 살아 있을 때만 현재 실제 위치 타일 반짝임).
- **원인(탭 타일 위치 표시 버그)**:
  1. `CombatLogTextView.BuildRowBindSignature`에 `model.SourceIndex`가 빠져 있어 99건 초과 트림·턴 접기/펼치기·행 압축 시 풀링된 `CombatLogRowItemView._sourceIndex`가 갱신되지 않고 다른 기록 항목을 가리켜 엉뚱한 타일을 반짝였다.
  2. `BattleBootstrapper.HighlightCombatLogOccupantTiles`가 행에 포함된 소환물 중 **일부만 살아 있어도**(예: 공격자 사망·마스터 생존, 처치 행) 살아있는 쪽 타일을 반짝였고, `CardDrawn`·마법·손패 복사 카드의 `SourcePreview`(마스터 등)까지 전장 소환물로 오인해 엉뚱한 타일을 반짝였다.
- **수정(모두 클라이언트 전용)**:
  - **탭 타일 위치 표시 버그 수정** (`CombatLogCompactRowModel.cs`, `CombatLogRowItemView.cs`, `CombatLogTextView.cs`, `BattleBootstrapper.CombatHistory.cs`):
    - `CombatLogCompactRowModel.LocateRuntimeIds` 및 `CollectLocateRuntimeIds`로 실제 전장 소환물(`HasCombatStats == true`, 미사망, 카드 뒷면·드로우·트랩 설치·마법 틱·마스터 기본 자원·손패 복사 제외)의 `RuntimeId`만 행 모델에 직접 보관하고, 행/병합 단계에서 하나라도 사망(`TargetRemoved`/`SourceRemoved`)한 기록은 비운다.
    - `BuildRowBindSignature`에 `SourceIndex`와 `LocateRuntimeIds`를 포함하고, `CombatLogRowItemView`가 탭 시 해당 행의 `LocateRuntimeIds`를 직접 `HighlightCombatLogOccupants`로 전달.
    - `BattleBootstrapper.HighlightCombatLogOccupants`가 요구된 **모든** `RuntimeId`가 `CurrentBattleState`에 살아 있는지 먼저 전원 검증한 뒤(하나라도 사망 시 0 반환·아무 타일도 반짝이지 않음), `BoardPresenter`에서 해당 `RuntimeId`를 실제로 표시 중인 `TileView`만 찾아 펄스 재생.
  - **원자력 발전소 폭발 하위 들여쓰기** (`CombatLogCompactRowModel.ApplySubRowGrouping`): `ValueCause == NuclearPowerPlant` 또는 `SourceCardId == "NuclearPowerPlant"` 피해 행을 직전 사망 행 아래 `IsSubRow = true`로 들여쓰기.
  - **#3 외곽 미세 프레임** (`CombatLogTextView.cs`): `CombatLogFrameBackdrop`(배경 투명도 설정 연동) + `CombatLogFrameBorder`(1px 라운드 테두리) 추가.
  - **#4 연속 이동 압축 + 낙진 동시 피해 그룹화** (`CombatLogCompactRowModel.cs`): 같은 유닛의 좌표 연결된 연속 이동 2건 이상을 `유닛 이동 [×N]` 1행으로 압축(`TryBuildCompressedMoveRow`); 같은 보드의 동시 낙진 피해 2건 이상을 `낙진 피해 [N대상 -D]` 상위 행 + 피해 대상 하위 행들로 묶음(`TryBuildGroupedFalloutRows`).
  - **#5 롱프레스 미리보기 0.12초 등장 연출** (`CombatLogAttackPreview.cs`): Play Mode에서 `Show`/`ShowSingle`/`ShowDirected` 시 `0.12초` ease-out cubic 페이드인(`0 → 1`) + 미세 확대(`0.94 → 1.0`) 적용(EditMode는 즉시 완료 유지).
  - **#6 전투기록 숨김/펼침 미니 토글** (`CombatLogTextView.cs`): 우상단 `숨김` 버튼으로 전투기록 창·프레임·페이드를 접어 좌상단 `기록`(숨김 중 새 기록 도착 시 `기록 +N`) 버튼 하나만 남겼다가 다시 펼칠 수 있게 추가.
  - **테스트**: `CombatLogCompactRowTests.NuclearPlantSubRows_MoveCompression_FalloutGrouping_Frame_HideToggle_AndTapLocateAllAliveWork` 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ag14_editmode.xml`): `CombatLogCompactRowTests`·`CombatLogAttackPreviewTests`·`ScrollReadingPositionTests`·`OpponentHandPresenterTests` **42/42 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 전투 종료 드래프트 자동 복귀 60초 연장 · 화면 클릭 즉시 이동 (AG-20261204-13)

- **요청(사용자 확정)**:
  - 전투 종료 후 드래프트 자동 복귀 시간을 **1분(60초)**으로 늘리고, `전투기록 보기` 버튼이 아닌 화면을 클릭하면 즉시 드래프트 씬으로 이동.
- **수정(클라이언트 전용)**:
  - `BattleOutcomeBannerView.cs`: `AutoReturnDelaySeconds = 60f` 및 중단·일시정지 가능한 `BattleOutcomeReturnWait : CustomYieldInstruction` 추가; `BattleOutcomeReviewControls` 오버레이에 `ReviewCombatLogButton` 뒤쪽 전체 화면 투명 버튼(`DismissScreenButton`)과 `"화면을 터치하면 계속합니다"` 안내 문구(`ContinueHintLabel`) 배치.
    - `전투기록 보기` 외 화면 클릭 → `RequestContinue()` 즉시 `BattleOutcomeReturnWait` 종료 → 드래프트 씬 이동.
    - `전투기록 보기` 클릭 → 배너·어둠·전체화면 클릭 버튼 비활성화, 60초 타이머 일시 정지, 전투기록/보드 자유 조작; `계속하기` 클릭 시 즉시 드래프트 씬 이동.
  - `BattleBootstrapper.cs`: `ReturnToDraftSceneAfterDelay`가 `BattleOutcomeReturnWait(Mathf.Max(_returnToDraftSceneDelaySeconds, BattleOutcomeBannerView.AutoReturnDelaySeconds))`를 대기하도록 변경.
  - 테스트: `BattleOutcomeBannerTests.cs`, `OpponentCardRevealQueueTests.cs`, `CombatLogCompactRowTests.cs`에 60초 대기·복기 일시정지·화면 클릭/`계속하기` 즉시 종료 검증 반영.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ag13_editmode.xml`): `BattleOutcomeBannerTests`·`BattleOutcomeAudioTests`·`CombatLogCompactRowTests` **22/22 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 전투기록 추가 개선 1·2·3·4·7·8번 일괄 적용 (AG-20261204-12)

- **요청(사용자 확정)**:
  - 1(상·하단 스크롤 페이드+자동 숨김 미니 스크롤바)·2(턴 구분선 접힘/펼침 표시)·3(승패 직결 핵심 행 좌측 컬러바만 더 선명하게)·4(설정 `전투기록 배경` 투명도 3단계)·7(전투 종료 후 전투기록 복기 지원)·8(연속 동일 드로우 1행 압축) 적용.
- **수정(모두 클라이언트 전용, 서버 재배포·DB 마이그레이션 불필요)**:
  - **#1 상·하단 스크롤 페이드 + 자동 숨김 미니 스크롤바** (`CombatLogTextView.cs`): 위/아래로 더 스크롤할 내용이 있을 때만 경계 그라데이션 페이드(`CombatLogTopScrollFade`·`CombatLogBottomScrollFade`)를 표시하고, 스크롤 시 우측 끝 3px 반투명 미니 스크롤바(`CombatLogMiniScrollbar`)가 나타났다가 1.1초 후 서서히 숨겨짐.
  - **#2 턴 구분선 접힘/펼침 아이콘** (`CombatLogRowItemView.cs`): 턴 구분선 우측 끝에 `TurnCollapseChevron`(`DownChevron` 0° 펼침 / 90° 접힘)을 추가해 접기/펼치기 가능 여부와 상태를 직관적으로 표시.
  - **#3 결정적 핵심 행 좌측 컬러바 강조** (`CombatLogCompactRowModel.IsKeyEvent`, `CombatLogRowItemView.cs`): 처치(`TargetRemoved`/`SourceRemoved`/`Skull`/`DestroyedByMark`/`OccupantRemoved`), 트랩 발동(`TrapTriggered`), 불굴(`EndureTriggered`), 마왕 부활(`DemonKingRevived`), 마스터 실제 피격 행의 좌측 컬러바만 `5.5px`·밝은 풀 알파(`1.0`)로 강조하고 일반 행은 차분하게(`3.5px`·`alpha 0.50`) 유지.
  - **#4 설정 `전투기록 배경` 투명도 3단계** (`After333CombatLogSettings.cs`, `GlobalSettingsMenuController.cs`, `CombatLogTextView.cs`, `CombatLogRowItemView.cs`): `AudioPanel`(높이 `980f`)에 `연하게(0.62×)` / `보통(1.0×)` / `진하게(1.22×)` 버튼 추가(`PlayerPrefs` 저장·실시간 반영).
  - **#7 전투 종료 후 전투기록 복기 지원** (`BattleOutcomeBannerView.cs`, `BattleBootstrapper.cs`): 승패 배너 자체의 비차단 `CanvasGroup`을 유지한 채 별도 형제 오버레이(`BattleOutcomeReviewControls`, sortingOrder `12050`) 하단 중앙에 `전투기록 보기` 버튼을 배치; 탭 시 결과 어둠/배너를 숨기고 드래프트 자동 복귀(`ReturnToDraftSceneAfterDelay`)를 일시 정지해 전투기록 스크롤·롱프레스 복기를 자유롭게 허용하며 `계속하기` 탭 시 즉시 진행(튜토리얼 격리 모드 제외).
  - **#8 연속 동일 드로우 1행 압축** (`CombatLogCompactRowModel.TryBuildCompressedCardDrawRow`): 같은 소유자의 연속 `CardDrawn` 2건 이상을 `카드 드로우 ×N [드로우 +M]` 1행으로 압축하고, 롱프레스 시 뽑은 카드들 전체 미리보기(`CustomHoldPreviewEntry`, 출처 없으면 카드 뒷면 폴백) 지원.
  - **테스트**: `CombatLogCompactRowTests.cs`에 1·2·3·4·7·8번 통합 검증 및 설정 투명도 버튼 검증 추가; `CombatLogAttackPreviewTests.cs`의 구 상단 좌표 기대값(`-151.5f → -14f`) 최신화.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ag12_editmode.xml`): `CombatLogCompactRowTests`·`CombatLogAttackPreviewTests`·`ScrollReadingPositionTests`·`EffectsVolumeTests`·`BattleOutcomeBannerTests`·`OpponentHandPresenterTests` **54/54 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 전투기록 자원 배지 아이콘-텍스트 간격 축소 (AG-20261204-11)

- **원인**: `CombatLogRowItemView.InlineBadgeView`가 `+3 (1/3)` 같은 짧은 글리프 문자열에도 `Mathf.Max(measured, text.Length * 9f)`로 폭을 과다 확장한 상태에서 중앙 정렬(`Midline`)을 적용해 아이콘과 텍스트 사이에 큰 빈 간격이 생겼다.
- **수정(클라이언트 전용)**:
  - `CombatLogRowItemView.cs`: `measured > 1f`일 때 실제 TMP 측정 폭(`Mathf.Ceil(measured) + 2f`)을 그대로 사용하고, 아이콘이 함께 표시될 때는 텍스트를 좌측 정렬(`MidlineLeft`)로 맞추며 배지 내부 간격을 `3px → 2px`(추가 세그먼트 `2px → 1.5px`)로 축소.
  - `CombatLogCompactRowTests.cs`: `영약:만년설삼` `+3 (1/3)` 배지의 `MidlineLeft` 정렬 및 밀착 폭 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ag11_editmode.xml`): `CombatLogCompactRowTests` **14/14 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 전투기록 너비 70% 축소 · 긴 행 자동 다중 줄바꿈 · 상대 핸드 크기 확대 조정 (AG-20261204-10)

- **요청(사용자 확정)**:
  - 전투기록 너비를 현재의 약 70% 수준으로 축소하고, 텍스트/배지가 길어 잘릴 행은 잘리지 않도록 한 행 안에서 2줄 이상으로 자동 줄바꿈하며, 줄어든 전투기록 너비에 따라 늘어난 우측 공간에 맞춰 상대 핸드 크기도 조정.
- **수정(클라이언트 전용)**:
  - `CombatLogTextView.cs`: 최대 행 너비 `560 → 392px`(약 70%), 중앙 공간 좌측 비율 `54% → 38%`, 최소 폭 `320 → 240px`으로 축소; 폭이 바뀔 때 `SyncCompactRowContainerWidth()`가 즉시 행을 재렌더링해 줄바꿈 높이를 갱신.
  - `CombatLogRowItemView.cs`: `HorizontalLayoutGroup` 대신 직접 플로우 배치(재사용 버퍼, 무할당)로 개편 — 한 줄에 들어가면 기존과 동일한 단일 행 높이(`34px`/`30px`)를 유지하고, 넘치면 공격 대상(`SecondaryText`)·배지(`ResultBadge`) 또는 긴 문구 자체를 `TextWrappingModes.Normal` + `TextOverflowModes.Overflow`로 2줄 이상 자연스럽게 줄바꿈하며 행 높이(`RowHeight`)를 자동 확장(턴 접기 요약 줄도 동일하게 줄바꿈 지원).
  - `OpponentHandPresenter.cs`: 늘어난 우측 여유 공간에 맞춰 도킹 기본 배율을 `0.78× → 0.94×`로 상향하고, 실제 확보된 우측 폭(`zoneWidth / 520f`)에 비례해 `0.54× ~ 0.94×` 사이로 자동 조정(10장에서도 전투기록·상대 타일과 비겹침 유지).
  - 테스트: `CombatLogCompactRowTests.LongRow_WrapsToMultipleLinesInsteadOfClippingAtNarrowWidth` 추가, `OpponentHandPresenterTests`에 `<= 392.5px` 폭·`0.80×~0.94×` 상대 핸드 확대 및 비겹침 검증 반영.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ag10_editmode.xml`): `OpponentHandPresenterTests`·`CombatLogCompactRowTests`·`ScrollReadingPositionTests` **18/18 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 전투씬 최상단 중앙 좌측 전투기록 · 우측 상대 핸드 나란히 배치 (AG-20261204-09)

- **요청(사용자 확정)**:
  - 전투씬 최상단에서 내 타일과 상대 타일 사이 중앙 공간의 **왼쪽에 전투기록**, **오른쪽에 상대 핸드**를 배치(공간 부족 시 상대 핸드 크기 축소 허용).
- **수정(클라이언트 전용)**:
  - `BoardPresenter.cs`: `TryGetOpponentTilesLeftEdgeWorldPosition` 추가 및 공용 `_tileEdgeCorners` 재사용(할당 제거).
  - `CombatLogTextView.cs`: 전투기록 상단 위치를 상대 핸드 아래(`-151.5px`)에서 화면 최상단 여백(`-_topEdgeMargin = -14px`)으로 끌어올리고, 내 타일 우측 경계 ~ 상대 타일 좌측 경계 사이 폭의 최대 `54%`(최소 `320px`, 최대 `560px`) 안에 좌측 배치; `TryGetRightEdgeWorldPosition` 제공. 확대 모드 높이도 최상단 여백 기준으로 확장.
  - `OpponentHandPresenter.cs`: 보드가 존재할 때 `TryComputeDockedZone`으로 전투기록 우측 경계(+`16px`) ~ 상대 타일 좌측 경계(-`14px`) 사이 우측 공간에 자동 도킹; 기본 도킹 배율 `_dockedHandScale = 0.78f`, 좁은 화면이나 장수가 많을 때(최대 10장) 최소 `_minDockedHandScale = 0.52f`까지 자동 축소·간격 압축해 양쪽과 겹치지 않도록 보장(보드 없는 단독 테스트는 기존 중앙 배치 유지).
  - `OpponentHandPresenterTests.cs`: `TopCenterLayout_PlacesCombatLogOnTopLeftAndOpponentHandOnTopRightWithoutOverlap` 추가(10장 기준 전투기록 우측·상대 타일 좌측 비겹침 검증).
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ag09_editmode.xml`): `OpponentHandPresenterTests`·`CombatLogCompactRowTests`·`ScrollReadingPositionTests` **17/17 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 플로팅 버튼 크기 축소 · 미니 카드 힌트 삭제 및 롱프레스 불가 행 배경 연하게 조정 (AG-20261204-08)

- **요청(사용자 확정)**:
  - `최신으로` / `새 기록 +N` 플로팅 버튼 크기를 축소.
  - 전투기록 행 우측 끝 미니 카드 표시(`PreviewHint`)를 삭제하고, 롱프레스가 불가능한 행의 배경색을 살짝 옅게 조정.
- **수정(클라이언트 전용)**:
  - `CombatLogTextView.cs`: 플로팅 버튼 크기를 `98×36` / `114×36` → **`72×26` / `86×26`**으로 축소(글자 `10.5pt`, 아래 방향 꺾쇠 `11×6`, 모서리 반지름 `9`, 테두리 `1px`, 글로우 `4px`, 부유 폭 `±0.75px`).
  - `CombatLogRowItemView.cs`: `PreviewHint` 오브젝트 및 예약 우측 여백(`18px`) 완전 제거; `!_hasHoldPreview` 일반 행은 배경 알파를 `0.62`배(예: `0.80 → 0.50`, `0.58 → 0.36`)로 살짝 옅게 표시해 롱프레스 가능 행과 자연스럽게 구분.
  - `CombatLogCompactRowTests.cs`: `PreviewHint` 미생성, 롱프레스 불가 행의 옅은 배경 알파, 플로팅 버튼 높이(`<= 28f`) 검증 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ag08_editmode.xml`): `CombatLogCompactRowTests`·`ScrollReadingPositionTests` **14/14 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 전투기록 `최신으로` / `새 기록 +N` 플로팅 버튼 디자인 개선 (AG-20261204-07)

- **요청(사용자 확정)**:
  - 플로팅 버튼의 단순한 외형을 개선하고, 투명도를 넣으며 텍스트 아래쪽에 아래 방향을 가리키는 `>` 모양 꺾쇠 화살표를 어울리는 색상으로 추가.
- **수정(클라이언트 전용)**:
  - `OwnedCardRoundedSprites.cs`: 안티앨리어싱된 아래 방향 꺾쇠 화살표 프로시저럴 스프라이트 `DownChevron()` 추가.
  - `CombatLogTextView.cs`: `CreateJumpToLatestButton`을 반투명 유리 느낌의 2단 필 버튼(`98×36` / 새 기록 시 `114×36`)으로 개편 — 외곽 글로우(`OuterGlow`), 반투명 짙은 남색 배경(`alpha 0.72` / 새 기록 `0.80`), 상단 미세 광택(`TopSheen`), 반투명 하늘색 테두리(`BorderRing`), 상단 굵은 텍스트(`Label`), 텍스트 아래쪽 어울리는 하늘빛 아래 방향 꺾쇠 화살표(`DownArrow`, 플레이 중 미세 상하 부유 모션) 적용.
  - `CombatLogCompactRowTests.cs`: 반투명 배경·`DownArrow`·`BorderRing`·`TopSheen`·`OuterGlow` 생성 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ag07_editmode.xml`): `CombatLogCompactRowTests`·`ScrollReadingPositionTests` **14/14 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 전투기록 가로폭 확장 롤백 · 설정 이동 · 추가 개선 1·2·4·5·8·10번 (AG-20261204-06)

- **요청(사용자 확정)**:
  - 이전 가로 폭 확장은 롤백하고, 확대/축소 토글은 전투기록 위가 아닌 설정 화면으로 이동.
  - 추가 개선안 **1(증분 행 갱신)·2(연출 타이밍 동기화)·4(전력 유지비 연속 압축)·5(과거 턴 접기/펼치기+요약)·8(행 탭→타일 펄스)·10(글자 크기 설정)** 적용.
- **수정(모두 클라이언트 전용, 서버 재배포·DB 마이그레이션 불필요)**:
  - **가로 폭 확장 롤백 + 설정 이동**: `BoardPresenter.cs`에서 `TryGetOpponentTilesLeftEdgeWorldPosition` 제거, `CombatLogTextView.cs`에서 `ExpandToggleButton` 및 가로폭 확장 제거(`MaxCompactRowWidth = 560f` 복원); `After333CombatLogSettings.cs`(+.meta) 신설 및 `GlobalSettingsMenuController.cs` `AudioPanel`(높이 `900f`)에 `전투기록 창(축소/확대)` · `전투기록 글자(작게/보통/크게)` 버튼 추가(`PlayerPrefs` 저장·실시간 반영).
  - **#1 증분 행 바인드 스킵**: `CombatLogTextView.cs` · `CombatLogRowItemView.cs`에 바인드 시그니처 비교(`MatchesBindSignature`, `BindCount`)를 추가해 변경 없는 기존 행의 `Bind` 및 레이아웃 재계산 생략.
  - **#2 온라인 연출 중 스포일러 방지**: `BattleBootstrapper.CombatHistory.cs` · `BattleBootstrapper.cs`에 `DeferOrApplyOnlineCombatLogEntries` / `FlushPendingOnlineCombatLogEntries` 추가 — 공격/마법 연출 재생 중 새 온라인 전투기록을 보류했다가 연출 완료 즉시 반영.
  - **#4 전력 유지비 연속 행 압축**: `CombatLogCompactRowModel.cs`(`TryBuildCompressedPowerUpkeepRow`) · `CombatLogRowItemView.cs`(`CustomHoldPreviewEntry`)에서 같은 소유자의 연속 전력 유지비 2기 이상을 `전력 유지비 ×N [⚡-X 🪙-Y]` 1행으로 압축(롱프레스 시 대상 유닛 카드 미리보기).
  - **#5 과거 턴 접기/펼치기 + 턴 요약**: `CombatLogCompactRowModel.cs`(`ApplyTurnFoldingAndSummaries`) · `CombatLogRowItemView.cs` · `CombatLogTextView.cs`(`ToggleTurnCollapsed`)에서 턴 구분선 탭 시 해당 턴 행을 접고 `N턴 · 내/상대 턴 — 행동 A · 피해 -D · 처치 K` 요약 표시.
  - **#8 행 짧은 탭 → 생존 소환물 타일 황금 펄스**: `CombatLogRowItemView.cs`(0.25초 미만·무드래그 탭 감지) → `CombatLogTextView.HandleRowTapped` → `BattleBootstrapper.HighlightCombatLogOccupantTiles` → `TileTextView.PlayCombatLogLocatePulse()`(0.65초 황금 테두리 펄스).
  - **#10 글자 크기 3단계(`작게` 0.86× / `보통` 1.0× / `크게` 1.15×)**: `After333CombatLogSettings.TextScale`에 맞춰 `CombatLogRowItemView`의 폰트·아이콘·배지·행 높이 실시간 조정.
  - **테스트·문서**: `CombatLogCompactRowTests.cs`에 설정 이동·#1·#2·#4·#5·#8·#10 단위 테스트 6종 추가; `docs/combat_log_attack_preview.md`, `docs/conversation_decisions.md`, `docs/antigravity_handoff.md` 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ag06_editmode.xml`): `CombatLogCompactRowTests`·`CombatLogAttackPreviewTests`·`ScrollReadingPositionTests`·`MultiTriggerCombatLogProgressTests`·`EffectsVolumeTests` **68/68 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**, `After333CombatLogSettings.cs.meta` 존재 확인. (예약 해제.)

## 2026-12-04 — 전투기록 시스템 개선 1~8번 일괄 적용 (AG-20261204-05)

- **요청(사용자 확정)**:
  - 전투기록 개선안 1~8번 모두 적용(1번은 테스트 후 필요 시 쉽게 롤백 가능하도록 분리 유지).
- **수정**:
  - **① 가로 폭 확장 + 확대/축소 토글** (`BoardPresenter.TryGetOpponentTilesLeftEdgeWorldPosition`, `CombatLogTextView.cs`의 `#region Arena Width & Expand Toggle (Item 1)` 및 `_enableExpandedArenaLayout`): 양쪽 보드 사이 중앙 폭을 계산해 최대 760px까지 확장하고, 우상단 `확대`/`축소` 버튼으로 뷰포트 높이를 중앙 빈 영역 아래까지 토글(Inspector 플래그 하나로 즉시 롤백 가능).
  - **② `최신으로` / `새 기록 +N` 플로팅 버튼** (`CombatLogTextView.cs`): 위로 스크롤된 상태에서만 우하단에 표시, 새 항목 도착 시 미읽음 수 누적, 탭하면 즉시 맨 아래로 이동하고 초기화.
  - **③ 새 행 하이라이트** (`CombatLogTextView.cs`, `CombatLogRowItemView.PlayNewEntryHighlight`): 초기 로드 이후 새로 추가된 일반 행에 0.45초 부드러운 강조 플래시.
  - **④ 광역 마법 · 일반 공격 부가 효과 하위 행 들여쓰기** (`CombatLogCompactRowModel.IsSubRow`, `CombatLogRowItemView.cs`): 광역 마법 피해/상태 행과 공격 부가 효과(흡혈·관통·불굴·은신 해제·영웅 성장·마왕 부활·쉴더/환술 전환)를 14px 들여쓰기 + 좌측 L자 연결선 + 30px 높이로 구분.
  - **⑤ 롱프레스 가능 행 시각 힌트** (`CombatLogRowItemView.cs`): `HasHoldPreview` 행 우측 끝에 은은한 미니 카드 프레임(`PreviewHint`, `OwnedCardRoundedSprites.Ring(3, 2)`) 표시(홀드 시 금색 강조).
  - **⑥ 전투기록 보관 개수 확대(클라이언트 `33 → 99건`, 서버 `33건` 유지)**: 클라이언트 `BattleBootstrapper.MaxCombatLogEntries`·`OnlineBattleConnectionTester.MaxCombatLogEntries`만 `99`로 확대하고, 서버 `BattleSession.MaximumCombatLogEntries`는 DB 스냅샷 용량 증가 방지를 위해 `33` 유지(일반 진행은 증분 전송이라 클라이언트에서 최대 99건 누적, 재접속 시 서버 최신 33건 복원; `CombatLogAttackPreviewTests` 기대값 갱신).
  - **⑦ 턴 구분선 시인성 강화** (`CombatLogRowItemView.cs`): 높이 `26f`, 글자 `15.5f`, 진영별 은은한 틴트 배경 띠 + 밝아진 구분선(`alpha 0.36`).
  - **⑧ `LateUpdate` 캐싱 + 정적 한글 폰트 재사용** (`CombatLogTextView.cs`): 화면·부모·보드·손패·확대 상태 시그니처가 바뀔 때만 레이아웃 갱신; `ResolveRuntimeKoreanFontAsset`이 이미 로드된 정적 `NotoSansKR-Regular SDF` 등 한글 폰트를 우선 재사용하고, 없을 때만 경량 36pt/512×512 폴백 생성.
  - **테스트**: `CombatLogCompactRowTests.cs`에 1~7번 통합 검증 테스트 추가, `CombatLogAttackPreviewTests.cs` 99건 상한 반영.
- **검증**:
  - 서버 빌드(`PvpServer`, `AiChecks`, `--artifacts-path .\TempBuild\AgentCheck`) 오류 0, `AiChecks --combat-log-previews-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `combatlog_v2_all8_editmode.xml`): 6개 테스트 클래스 **87/87 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - 참고: 1~8번 전부 클라이언트 전용 변경으로 정리되어 서버 재배포 없이 Play Mode에서 즉시 반영됨(서버 `BattleSession.MaximumCombatLogEntries = 33` 유지). (예약 해제.)

## 2026-12-04 — 단일 행동 다중 전투기록 1행 병합 확장 (AG-20261204-04)

- **요청(사용자 확정)**:
  - 광역 마법과 일반 공격+부가 효과를 제외한 모든 단일 행동 다중 전투기록을 1행으로 병합.
- **수정(클라이언트 표시 전용, 서버 재배포 불필요)**:
  - `CombatLogCompactRowModel.cs`: `TryMergeSingleActionFollowUps` 추가 —
    - ① 액티브: 발전소(`액티브 🪙-1 ⚡+2`), R-320(`R-320 → {기계 유닛} [액티브 ⚡-1 +회복]`), 기가 팩토리(`기가 팩토리 → {기계 카드/카드} [액티브 ⚡-1 획득]`) 1행 병합(롱프레스 미리보기 유지).
    - ② 소환/건설 + 즉시 상태(`은신`, `봉인 N턴`): `{유닛} 소환 [은신]` 1행 병합.
    - ③ 단일 마법(광역 마법 `Meteor`/`Earthquake`/`Nuclear`/`Firewall`/`TimedBomb`/`BiochemicalBomb`/`Flashbang`/`CryoGrenade`/`WhitePhosphorusGrenade`/`EMP` 제외): 피해·회복·ATK 버프·파괴 표식·자원(마정석)·드로우(욕망의 항아리)·단일 상태(점혈/환술/망각) 1행 병합.
    - ⑥ 트랩 발동 + 직후 피해: `{트랩} → {대상} [반사 -20]` / `[반사 💀]` 1행 병합.
    - ⑦ 전력 유지비 분할 지불(전력 + 골드 대체): `[⚡ 아이콘] {유닛} [⚡-1 🪙-1]` 1행 병합.
  - `CombatLogCompactRowTests.cs`: `SingleActionMultiRowEvents_MergeIntoOneRowWhileAreaSpellsAndAttackExtrasStaySeparate` 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `single_action_merge_editmode.xml`): 4개 테스트 클래스 **52/52 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 발전소 등 액티브 효과 + 자원 변동 1행 단일 배지 병합 (AG-20261204-03)

- **요청(사용자 확정)**:
  - 발전소 액티브 발동 시 `액티브` / `골드 -1` / `전력 +2` 3행으로 나뉘던 전투기록을 `발전소 [액티브 🪙-1 ⚡+2]` 1행 단일 배지로 병합.
- **수정(클라이언트 표시 전용, 서버 재배포 불필요)**:
  - `CombatLogCompactRowModel.cs`: `CombatLogBadgeSegment`·`ExtraBadgeSegments` 추가, `BuildRows`에서 `ActiveEffectActivated` 직후 같은 소유자·같은 카드의 연속 `ResourceSpent`/`ResourceGained` 항목을 단일 행의 `ExtraBadgeSegments`로 병합(원래 `ActiveEffectActivated`의 `SourceIndex`와 롱프레스 미리보기 유지).
  - `CombatLogRowItemView.cs`: `InlineBadgeView`가 하나의 배지 알약 안에서 추가 `[아이콘 + 수치]` 세그먼트를 풀링·자동 폭 계산(최대 `240f`)으로 나란히 렌더링하도록 확장.
  - `CombatLogCompactRowTests.cs`: `PowerPlantActiveAndResourceChanges_MergeIntoSingleRowWithMultiSegmentBadge` 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `active_merge_editmode.xml`): `CombatLogCompactRowTests`·`CombatLogAttackPreviewTests`·`ScrollReadingPositionTests` **28/28 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. (예약 해제.)

## 2026-12-04 — 폐관수련 진행도 `(경과 턴 종료 수/7)` 정방향 통일 (AG-20261204-02)

- **요청(사용자 확정)**:
  - 폐관수련의 기존 `(남은 턴 종료 수/7)`(`(5/7)`·`(3/7)`·`(1/7)`) 역방향 표기를 제거하고, 매 턴 종료 기록(`(1/7)`~`(7/7)`)과 내 턴 시작 기 `+2` 줄(`(2/7)`·`(4/7)`·`(6/7)`) 모두 `(발동 후 턴 종료된 횟수/7)` 정방향으로 통일.
- **수정**:
  - `ClosedDoorTrainingRules.TryGetTurnEndsProgress`: `TriggerProgress.TryResolve(TurnEnds, turnEndsRemaining, out turnEndsElapsed)`로 변경해 `1..7` 경과 턴 종료 수를 반환.
  - `TurnStartService.cs`·`EndTurnService.cs`·`BattleCombatLogEntryDto.cs`: 양쪽 모두 `ClosedDoorTrainingRules.TryGetTurnEndsProgress` 단일 규칙 사용.
  - 테스트·문서: `MultiTriggerCombatLogProgressTests.cs`(`ClosedDoorTrainingProgressIsElapsedTurnEndsOutOfSeven`, `ClosedDoorTrainingQiLinesCarryTwoFourSixOfSevenAcrossTheLock`), `Server/Project333.AiChecks/CombatLogPreviewChecks.cs`(`BattleSession`에서 턴 종료 `1..7/7` + 기+2 `2·4·6/7` 검증), `docs/combat_log_catalog.md`, `docs/conversation_decisions.md`.
- **검증**:
  - 서버 빌드(`PvpServer`, `AiChecks`, `--artifacts-path .\TempBuild\AgentCheck`) 오류 0, `AiChecks --combat-log-previews-only` 및 `--opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `closeddoor_elapsed_editmode.xml`): 8개 테스트 클래스 **90/90 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - 주의: 온라인 대전(로컬 `127.0.0.1:7333` 또는 운영 Lightsail `api.after333.com`)의 전투기록은 서버가 생성하므로, 이전 빌드 서버(`2026-12-03` 빌드 등)에 붙어 있으면 새 `PersistentEffectTriggered`와 `(1/7)`~`(7/7)`이 나오지 않고 기존 `(5/7)`·`(3/7)`만 표시된다. 새 서버 빌드/재시작 후 반영. (예약 해제.)

## 2026-12-04 — 다회 발동 마법 매 발동 전투기록 및 `(n/전체)` 배지 보장 (AG-20261204-01)

- **요청(사용자 확정)**:
  - 폐관수련이 매 턴 종료마다 `(발동한 횟수/전체 발동 횟수)` 배지가 있는 전투기록을 남기지 않던 문제와, 파이어월·생화학폭탄·백린 수류탄 등 다회 발동 마법이 대상 0명(또는 피해 0)인 틱에 전투기록에 남지 않던 문제를 수정해 **모든 고정 횟수 다회 발동 마법이 발동될 때마다 전투기록에 표시**되도록 보강.
- **원인**:
  - 기존 CC-20261203-03 구현은 시한폭탄(`TimedBombCountdown`)만 별도 비피해 줄을 추가했고, 파이어월·생화학폭탄·백린 수류탄은 피해 팝업(`Amount > 0`)이 없으면 기록을 생략했으며, 폐관수련은 매 턴 종료 카운터 감소에 대한 기록이 없었다. 또한 `BattleSession.cs`의 턴 종료/턴 시작 `ValueCause == Spell` 필터가 서로 겹쳐 `WhitePhosphorusGrenade`/`TimedBomb` 피해가 턴 경계에서 중복될 수 있었다.
- **수정**:
  - 도메인·공용 서비스: `BattleState.cs`에 `BattlePersistentTriggerEvent`·`PersistentTriggerEvents` 추가; `BattleValuePopupRecorder.RecordTriggerFallbackIfNoDamageLogged` 추가; `FirewallEffectService.cs`(시전 1/3 및 턴 시작 2·3/3)·`TurnStartService.cs`(생화학폭탄 1~4/4, 시한폭탄 폭발 3/3)·`EndTurnService.cs`(백린 수류탄 1~10/10, 폐관수련 매 턴 종료 1~7/7)·`SpellService.cs` 연동.
  - 공용 DTO·서버·튜토리얼: `BattleCombatLogEntryDto.cs`에 `BattleCombatLogEntryType.PersistentEffectTriggered = 49`(단일 카드 롱프레스 미리보기 지원) 추가; `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`에서 턴 종료/턴 시작/마법 시전 경로에 `AppendPersistentTriggerCombatLogs` 연동 및 `TurnEnded`/`TurnStarted`의 `ValueCause == Spell` 중복 필터 분리; `TutorialCombatLogRecorder.cs`에 `TimedBombCountdown` 및 `PersistentEffectTriggered` 수집 추가.
  - UI·문서: `BattleCombatLogEntryFormatter.cs` 및 `CombatLogCompactRowModel.cs`에 `PersistentEffectTriggered` 표시(`{카드명} 발동` + `(n/전체)` 배지, 폐관수련은 상태 아이콘/보라 배지, 그 외 지속 마법은 마법 아이콘/파랑 배지) 추가; `docs/combat_log_catalog.md` 9절 갱신.
  - 테스트: `MultiTriggerCombatLogProgressTests.cs`(폐관수련 1~7/7, 빈 열 파이어월 1~3/3 및 타격 시 중복 없음, 빈 구역 백린 1~10/10, 빈 구역 생화학 1~4/4, 튜토리얼 시한폭탄/지속 발동 기록, 포맷·미리보기), `CombatLogCompactRowTests.cs`(컴팩트 행 아이콘·배지·미리보기), `Server/Project333.AiChecks/CombatLogPreviewChecks.cs`(`RunMultiTriggerPersistentTickChecks` 실제 `BattleSession` 검증).
- **검증**:
  - 서버 컴파일(`PvpServer`, `AiChecks`, `--artifacts-path .\TempBuild\AgentCheck`) 오류 0, `AiChecks --combat-log-previews-only` 및 `--opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `multitrigger_all_editmode.xml`): 8개 테스트 클래스 **88/88 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - 상태: 소스 완료 + 격리 검증 완료. 미검증: Play Mode / 실기기 확인, 로컬/운영 서버 재빌드·재시작(온라인 대전에서 새 서버 로그를 보려면 서버 재빌드·재시작 필요). (예약 해제.)

## 2026-12-03 — 전투씬 전투 기록 컴팩트 카드형 행 리스트 개편 (안 2, AG-20261203-01)

- **요청(사용자 확정)**:
  - 전투 기록을 **안 2(컴팩트 카드형 행 리스트)**로 개편하고 5종 간소화 규칙 모두 적용: ① `플레이어의`/`상대방의` 문구 제거 → 아군(파랑)/상대(빨강) 컬러 띠+카드명 색상 ② 타일 좌표 생략 ③ 전후 체력(`70→50`) 대신 변화량/결과 배지(`-20`, `+20`, `Skull`, `방어`) ④ 공격·피해 유형 글자 대신 아이콘+피해 색상(물리 주황·마법 파랑·고정 흰색) ⑤ 일반 `턴 종료` 생략 및 `N턴 · 내 턴/상대 턴` 구분선 통합(제한시간 초과 유지, 직전 처치와 중복되는 `OccupantRemoved` 생략).
- **수정**:
  - 신규 액션 아이콘 8종(`Assets/Project333/Resources/Project333/UI/CombatLog/Icon{Spell,Summon,Build,Move,Trap,Status,Draw,Buff}.png` + `.meta`, `64×64` 투명 PNG) 및 기존 `CrossedSwords`/`DamageBurst`/`HealIcon`/`Skull`/`Mana`/`Qi`/`Power`/`Gold`/`PhysicalDefense` 재사용.
  - 신규 모델·행 뷰: `Assets/Project333/Runtime/Presentation/Battle/CombatLogCompactRowModel.cs`(+`.meta`), `CombatLogRowItemView.cs`(+`.meta`).
  - 연동: `BattleBootstrapper.CombatHistory.cs`(`CombatLogEntries`/`CombatLogLines`/`ResolveCombatLogCardName` 노출), `CombatLogHoldTarget.cs`(`BeginEntryHold` 추가 및 행 하이라이트 콜백 연동), `CombatLogTextView.cs`(`CombatLogRowContainer` 풀링 렌더링, 화면 우측 여백 자동 폭 맞춤, 과거 기록 읽기 위치 보존, 기존 TMP 링크/텍스트 호환 유지).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/CombatLogCompactRowTests.cs`(+`.meta`), `docs/combat_log_attack_preview.md`.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `combatlog-compact-editmode.xml`): `CombatLogCompactRowTests`, `CombatLogAttackPreviewTests`, `ScrollReadingPositionTests`, `BattleCombatLogEntryFormatterTests`, `CombatLogSpellValuePreviewTests`, `MultiTriggerCombatLogProgressTests`, `TrapCombatLogTests`, `TutorialCombatLogRecorderTests` 총 **85/85 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 클라이언트 표시 전용 변경(서버 재배포·DB 마이그레이션 불필요). 미검증: Play Mode / 실기기 전투 중 시각·스크롤·롱프레스 육안 확인(예약 해제).

## 2026-12-03 — 오래된 기대값 EditMode 테스트 정리 (CC-20261203-11)

- **요청**: CC-20261203-10 검증에서 기존부터 실패하던 40건 수정.
- **먼저 한 일**: 검증 사본이 프로젝트와 111개 파일 달라 `Assets/Unit`·`Building`·`Project333`를 robocopy `/MIR`로 동기화 후 재실행(같은 실패 + NuclearPowerPlant 1건 추가).
- **테스트만 고친 34건(현재 자산·데이터가 맞음)**: 카드 수 63/53 → 118/115, 트랩 5 → 7(ReboundingQi·IllusionArray 포함, 목록 비교로 변경; IronDome·Mirror·SummonTrap·Trap). 카드 그림이 표준 1086×1448 카드 프레임으로 교체된 것 반영(IronDome 크기·모서리, Mirror 알파, SummonTrap SHA256, FireSpear 초상). 오크 광전사·족장 전용 컨트롤러/Idle. 로봇 목록은 최초 3종 포함 여부로. 사용자가 다시 그린 광마·레드 드래곤(12fps, Idle 4/피격 8·7/사망 7) 및 개방 방주 Idle 3컷 프레임 기대값, 개방 방주·마나 캐논 BeAttacked 실제 2컷 피격 모션, 방전 전기 아크 시트(11-08 교체)의 중앙 비움 규칙 제거. FireSpear 마법 피해 15 → 30(`CardBalanceRevisionTests` 기준).
- **검증**: 15개 클래스 195건 중 187 → 개방 방주 보정 후 남은 실패 **7건 = 실제 자산·데이터 문제(미수정, 사용자 결정 대기)**: Drained 상태 없음 — 광마(1)·레드 드래곤(2)·좀비(1)·원자력 발전소(1, 사용자 미커밋 컨트롤러 수정으로 삭제됨, HEAD엔 있음), A-301 Run 상태 없음(1, 11-08부터), 오크 족장 카드 에셋 효과 문구가 `cards.json` 확정 문구와 다름(1). `unit_animation_authoring.md`는 Drained(Idle 첫 컷 1fps 유지)를 필수로 기술하고, 코드는 없는 상태를 대체 재생하지 않는다.
- **문서 불일치**: `conversation_decisions.md` 파이어스피어 "마법 피해15"는 이후 밸런스 개편(30) 이전 기록. (예약 없이 진행, 기록으로 대체.)
- **후속(사용자 결정 2026-12-03)**: `Drained`는 특수효과 `전력 소모:n` 카드만 필수, 원거리 공격 유닛은 `Run` 불필요 → `ReleasedCardVisualTests`(카드 데이터로 판정)·`RedDragonAnimatorAssetTests`·`GwangmaPresentationTests`(Drained 있으면 Idle 첫 컷 유지만 검사) 반영. 오크 족장 `OrcChieftain.asset` `_effectText`를 `cards.json` 확정 문구로 맞춤. 문서: `conversation_decisions.md`(새 결정 절, 파이어스피어 피해 30), `unit_animation_authoring.md` 상태 목록. 검증: 4개 클래스 63건 중 62 PASS. 남은 1건: **A-301은 `전력 소모:1`인데 방전 클립이 `Disabled` 상태 이름이라 `Drained`로 재생되지 않음**(코드에 `Disabled` 매핑 없음) → 사용자 승인으로 `Assets/Unit/A-301/A-301.controller` 상태 이름 `Disabled` → `Drained`(클립 `Disabled.anim` 8컷 12fps 반복 그대로). 검증: `ReleasedCardVisualTests` 전부 PASS. 함께 돌린 `A301CombatPresentationTests` 실패 3건(사망 클립 길이, 발사 시 UnitHit, Idle 8컷 기대 → 현재 6컷)은 12-01 `maxlv3_full3.xml`과 같은 메시지의 기존 실패 → 이어서 테스트 정리: A-301 클립은 10-12 커밋으로 다시 그려짐(Idle 6·Attack 6·Death 8컷, 12fps), 피격음은 사용자 요청으로 `LaserShot` 종료 뒤 재생(PROGRESS "공격 효과음이 끝난 뒤" 항목) → 프레임·길이는 현재 클립 기준, 발사 순간엔 대상 소리 없음 + 완료 전 UnitHit 재생 확인, 사망 대기는 실제 Death 클립 길이 기준. `A301CombatPresentationTests` **9/9 PASS**.

## 2026-12-03 — 전투 유닛·건물 시트 ASTC 6×6, 최대 크기 4096 (CC-20261203-10)

- **사용자 결정**: CC-20261203-09 검토 후 ASTC 6×6 채택(블루 드래곤 Attack 4×4/6×6 비교 HTML은 `TempBuild/AstcCompare/`), 축소 임포트 52장 최대 크기 4096. iOS 출시 대비 iOS도 함께.
- **변경**: 전투 카탈로그가 로드하는 비압축 시트 244장 `.png.meta`에 Android·iOS override `textureFormat: 50`(ASTC 6×6, 품질 50). 2048 초과로 비정수 축소되던 52장(그중 압축 시트 20장 포함) Default Max Size 4096. 총 264개 `.meta`. Default 플랫폼 압축·필터·스프라이트 분할·GUID·internalID 변경 없음(전 파일 diff 집계 확인). Unity 재저장으로 빈 `indices`/`customData` 표기, 14개 파일 `spriteCustomMetadata` 빈 항목 추가.
- **방법**: 검증 사본에서 `TextureImporter` API로 적용(Android 대상 재임포트로 ASTC 인코딩 성공 확인) → diff 검토 → 프로젝트로 `.meta` 복사. 임시 스크립트 삭제. 먼저 검증 사본의 오래된 PNG/meta 54개를 프로젝트 기준으로 동기화.
- **테스트**: `GaebangChiefAssetTests`·`ManaCannonAssetTests`의 "Android override 꺼짐" 기대를 새 규칙으로 갱신(`Assets/Unit`·`Assets/Building` 시트는 Android·iPhone ASTC 6×6, 그 외 연출 시트는 기존대로 override 없음).
- **검증**: 유닛 스프라이트·픽셀을 다루는 EditMode 56개 클래스(ASTC가 적용된 Android 대상) 548개 중 501 통과. 실패 47건 중 40건은 이전 실행에서도 실패(카드 수 53/63, 옛 설명·그림 크기 기대 등), 6건은 위 테스트 규칙 갱신으로 해결(재실행 16/19, 남은 3건은 기존 실패), 1건은 아래 기존 문제. 빌드·실기기·화면 확인 미실행.
- **발견 → 수정(사용자 요청)**: `GaebangBranch/Idle.png`가 사용자 미커밋 변경으로 4칸(2048×512)으로 다시 분할됐는데 `Idle.anim`은 앞 4키만 새 `Idle_0~3`이고 나머지 15키·바인딩은 삭제된 ID였음. `Idle.anim`을 새 4프레임 12fps 반복(키 0/0.0833/0.1667/0.25 + 0.3333 마지막 프레임 유지, 길이 0.3333)으로 정리. 카드 `_boardSprite`는 이미 새 `Idle_0`. 검증: `ReleasedCardVisualTests`·`BoardAnimatorControllerPlaybackTests` 26/29, GaebangBranch 2건 PASS, 실패 3건(A-301 Run, Zombie Drained, 로봇 목록)은 기존 실패. 속도(12fps)는 다른 동작과 맞춘 값이라 Play로 확인 필요.
- **주의**: 검증 사본(`C:\After333Validation`)의 활성 빌드 대상이 Android로 바뀜 → 그 사본에서 픽셀을 읽는 테스트는 ASTC 복원 픽셀을 본다. 사용자 Editor는 다음에 열 때 264장을 다시 임포트한다(ASTC 인코딩으로 시간 걸림). 문서: `pixel_art_style_guide.md` Import 표. (예약 해제.)

## 2026-12-03 — 전투 텍스처 압축 검토, 결정 대기 (CC-20261203-09)

- **범위**: 코드·자산 변경 없음. 검증 사본에서만 임시 Editor 스크립트로 ASTC 품질 측정 후 삭제.
- **대상**: 전투 씬이 카탈로그로 로드하는 텍스처 305장(전부 Point, Android override 14장). 비압축 244장 = RGBA32 약 **979MB**. 시트 면적의 약 90%가 완전 투명(셀별 보이는 영역 8~15%, 블루 드래곤 57%). 기준 8배 시트도 8×8 격자 정렬이 아니어서 무손실 블록 압축은 불가. 52장은 maxTextureSize 2048 때문에 이미 비정수 배율(0.8·0.57 등)로 줄어들어 임포트되는 중.
- **추정**: ASTC 4×4 약 245MB(축소 해제 시 271MB), 6×6 약 109MB, 투명 영역 제거(Sprite Atlas) 무압축 약 270MB, Atlas+4×4 약 68MB.
- **품질 실측(512 셀, Normal 품질)**: 유료 팩 픽셀(고블린·A-111·플라잉 아이) 4×4 PSNR 66~73dB, 6×6 53~57dB, 오차>16 픽셀 0%. 고해상도(블루 드래곤·마나 연못) 4×4 40~42dB(오차>16 0.1%), 6×6 34dB(3%). 불꽃 연출 4×4 알파 경계 161px 변화. 1:1 비교 이미지에서 4×4 차이 육안 구분 어려움.
- **다음 행동**: 사용자 결정(권장: 전투 유닛·건물 시트 Android override ASTC 4×4 → 실기기 확인 → Resources 연출 시트 확대). runtime 픽셀 읽기는 모두 `isReadable && !packed` 가드라 압축·Atlas로 깨지지 않음.

## 2026-12-03 — 손패 카드 그림 사본 메모리 축소 (CC-20261203-08)

- **요청**: CC-20261203-07 분석(렉 시점 RSS 2.4GB·저메모리 킬 확인)의 1번 수정 "손패 사본부터".
- **수정(`HandCardTextView.cs`)**: 불투명 사본은 유지하되 긴 변 1024px 상한(`OpaqueRuntimeArtworkMaxSide`), 텍스처 CPU 버퍼 직접 수정(`GetPixelData`, 6.3MB 관리 배열 제거) 후 `Apply(false, true)`로 CPU 사본 제거, 축소 시에만 원본을 잠시 Bilinear 샘플링 후 복원, 마지막 손패 뷰 `OnDestroy` 때 사본+`HandCardEdgeGlow` 캐시 해제(자체 생성 사본만 파괴, 원본 자산 보호), 파괴된 캐시 항목은 다시 생성. 1086×1448 기준 장당 약 12.6MB → 약 3MB(GPU만).
- **테스트**: 새 `HandCardOpaqueArtworkMemoryTests`(+meta) 6개 — 크기 상한·비율, 불투명 알파, 사본 GPU 전용·형태·재사용, Point 원본 필터 복원, 해제 후 재생성·원본 보존, 마지막 뷰에서만 해제.
- **문서**: `docs/compact_battle_hand.md` 끝 절.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, 바꾼 2개 파일 복사, 나머지 코드 동일 확인) 손패 관련 8개 클래스 **81/84**(`TestResults/handcopy2.xml`). 새 테스트 6/6 PASS. 실패 3건(`HandPresenterLayoutTests.SavedBattleScene_LegacySnapshot…` 250/225, `SpellCardUsePresentationTests` 2건 'Driver' 비활성 로그 기대)은 12-01 `maxlv3_baseline/full3.xml`에서도 같은 메시지로 실패한 기존 문제. 첫 실행은 테스트가 internal 상수를 직접 참조해 컴파일 오류 → 리플렉션으로 수정 후 통과. Play 화면·실기기 메모리 재측정·빌드 미실행. (예약 해제.)

## 2026-12-03 — 전투 중 가끔 느려짐 원인 분석, 읽기 전용 (CC-20261203-07)

- **요청**: PVP 중 내 폰만 애니메이션·전체가 느려지고 앱 재시작 시 해결되는 현상의 원인 분석. 코드 수정 없음.
- **유력 원인(순위, 추정 포함)**: ① `HandCardTextView.OpaqueRuntimeSpriteCache`(:70, :1627-1717)가 손패에 나온 카드마다 1086×1448 RGBA32 읽기 가능 사본(약 12.6MB/카드)을 만들고 해제하지 않음 → 세션 동안 메모리 누적. ② `TileTextView`/`HandCardTextView`/`BattlePlayerInputController` LateUpdate의 매 프레임 재계산·문자열 할당·`Shadow.effectColor` 무조건 dirty → 상시 부하·발열·GC. ③ 전투 기록 런타임 동적 폰트(씬 `_koreanFontAsset` 미할당, 90pt SDFAA 다중 아틀라스, 정적 유지). ④ 온라인 메시지마다 `Debug.Log`+스택트레이스.
- **제외**: timeScale(사용처 없음), 이벤트 중복 등록, 소켓 수신 루프, 전투 기록 33개 상한, VFX 재사용 구조, 최근 방어력 띠·아이스브레스·전투 기록 변경.
- **시간 기반 보강(렉 12-02 21:37)**: 폰 빌드는 BuildId `20261202-120550-b7be6bbb`(21:05 KST, 릴리스, APK 691MB) → 앱은 켜진 지 약 25분 이내. 12-03 작업(아이스브레스·방어력 띠·(n/전체)·스펠 수치)은 빌드 이후라 확정 제외. 추가 발견: `Battle_VSlice` BattleBootstrapper `_cardCatalogAsset`이 카탈로그 전체를 참조해 비압축 유닛 시트 244장(RGBA32 약 954MB 추정)을 덱과 무관하게 로드 → 큰 기본 메모리 + 손패 사본 증가 조합이 1순위. 확인: 폰 연결 후 `dumpsys activity exit-info`(종료 시 PSS)·`dumpsys batterystats --history`(온도).
- **실기기 확인(adb 읽기 전용, 12-03 01:43)**: 렉 난 프로세스는 21:26:20 시작·21:37:32 사용자 제거, RSS **2.4GB**. **21:37:03~07 백그라운드 앱 12개 LOW_MEMORY 종료**(게임은 계속 전면) → 렉 시점 메모리 압박 확인. 온도 AP 35~36°C·충전 안 함 → 발열 배제. 현재 게임 프로세스 GL mtrack 1.6GB(대부분 GPU 텍스처). 원인: 큰 기본 텍스처 + 정적 캐시에 남는 전투 중 증가(손패 사본, 비압축 연출 시트, 카드 그림, 런타임 폰트).
- **상세·확인 방법·수정 방향**: 세션 공유 노트 `battle_slowdown_analysis.md`(저장소 밖). 다음 행동: `adb shell dumpsys meminfo`로 전투별 메모리 추이 확인 후 사용자가 수정 범위 결정. 검증·실기기 측정 미실행. (예약 없이 진행, 기록으로 대체.)

## 2026-12-03 — 전투기록 시각화 스펠 카드 효과 수치 표시 (CC-20261203-06)

- **사용자 요청**: 알라의 요술봉·생화학폭탄처럼 효과 수치가 있는 스펠 카드가 전투기록 시각화 창에서 왼쪽 아래(지팡이) 수치를 표시하지 않음 → 표시.
- **원인**: 스펠 스냅샷은 `HasCombatStats = false`라 미리보기가 ATK/HP 글자를 모두 숨겼고, 수치 자체도 기록되지 않았다.
- **수정**: 공용 DTO `BattleCombatLogCardSnapshotDto`에 `HasSpellValue/SpellValue/IsSpellValueAmplified`·`WithSpellValue`(이전 기록은 false → 숨김). `CardStatDisplay.TryGetSpellBadge`(손패와 같은 계산: 시전자 강화 레벨 + 주문력, 유닛·건물 제외). 서버 `BattleSession.AppendCombatLogRecord`가 모든 기록의 스펠 미리보기에 값을 붙이고(`AttachSpellValue`), 마법 사용 줄과 그 마법의 즉시 피해 줄은 시전 직전 값(`CardSpellDamage`)을 사용. 클라이언트 `CombatLogAttackPreview.Bind`가 스펠이면 지팡이 위치(Attack 글자)에 값 표시(주문력 증폭 시 손패와 같은 파랑, HP 숨김; 수치 없는 스펠·카드 뒷면은 숨김). `TutorialCombatLogRecorder`도 강화 0으로 값 부착. 비공개: 상대 트랩 설치 미리보기는 서버가 이미 제거하므로 노출 없음.
- **테스트**: 새 `CombatLogSpellValuePreviewTests`(+meta) 5개 — 손패 값과 일치(RPG 40, 생화학 25 고정·주문력 무시, 파이어월 주문력 파랑, 유닛·마나석 제외), 단일/대상 미리보기 표시·색, 복사·JSON·이전 기록·카드 뒷면, 튜토리얼 파이어볼 30.
- **문서**: `combat_log_catalog.md` 10절.
- **검증**: 서버 컴파일 오류 0. `AiChecks --combat-log-previews-only` PASS. 격리 Unity EditMode(바꾼 4개 파일+테스트 복사) 신규·전투기록 미리보기·튜토리얼 기록·카드 수치·다회 발동 5개 클래스 **86/86 PASS**(`TestResults/spellvalue.xml`; 첫 실행은 튜토리얼 기록기 변수 이름 충돌 컴파일 오류 → 수정 후 통과). 실제 전투 화면(Play)·실기기 미확인. 새 필드는 서버가 채우므로 온라인 대전에서는 새 서버 배포 후부터 보인다. (예약 없이 진행, 기록으로 대체.)

## 2026-12-03 — 플라잉 아이 12/12·플라잉 아이즈 35/35·아미 방장 기 5 (CC-20261203-05)

- **사용자 결정**: 플라잉 아이 ATK/HP 10/10 → 12/12, 플라잉 아이즈 30/30 → 35/35, 아미 방장 비용 기 6 → 기 5. 그 외 값은 그대로.
- **수정**: `cards.json` 3종, `Cards/FlyingEye.asset`·`FlyingEyes.asset`(`_attack`/`_health`)·`EmeiAbbot.asset`(`_qi`), `FlyingEyeRules`/`FlyingEyesRules` `BaseAttack`/`BaseHealth`, `CardDatabaseValidator`(플라잉 아이(즈) 오류 문구를 Rules 상수로, 아미 방장 기 5), 테스트 `FlyingEyeTests`/`FlyingEyesTests`/`CardDatabaseValidatorTests`, 문서 `card_catalog.md`·`card_details.md`(아미 방장)·`card_authoring_checklist.md`·`conversation_decisions.md`. 서버는 Domain/Data 링크·`cards.json` 복사로 반영, DTO 변경 없음.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, 바꾼 10개 파일 복사) 플라잉 아이(즈)·카드 검증기·카드 에셋·강화·종족·툴팁·정찰 드론 274/274 PASS(`TestResults/flyingeye_emei.xml`). 서버 컴파일 오류 0. 전체 EditMode·Play·실기기 미실행. (예약 해제.)

## 2026-12-03 — A-111 능력치 15/15 (CC-20261203-04)

- **사용자 결정**: A-111 기본 ATK/HP 13/13 → 15/15. 비용·전력 소모 1·속공·종족·표준 강화는 그대로.
- **수정**: `cards.json` A-111 `attack`/`health` 15, `Cards/A-111.asset` `_attack`/`_health` 15. A-111 전용 Rules/검증기 상수 없음(검증기·서버 코드 변경 불필요, 서버는 publish 때 `cards.json` 복사). 문서 `card_catalog.md`(행), `card_details.md`(기본 ATK/HP), `conversation_decisions.md`. `card_details.md`의 옛 Lv.13 결과 줄은 이전 체계 기록이라 그대로 둠.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `cards.json`·`A-111.asset` 복사) A-111을 쓰는 14개 테스트 클래스 361개 중 357 PASS(`TestResults/a111_15.xml`). 실패 4건은 A-111 능력치와 무관한 기존 기대값/사본 자산 문제: `OwnedCardsPresentationTests.NuclearDetail_…`(뉴클리어 전력 15 변경 후 기대값 13 잔존), `ReleasedCardVisualTests` A-301 `Run`·좀비 `Drained` 상태 없음, 기계 출시 목록 기대값(3종 고정, 실제 10종 이상). 서버 컴파일 오류 0. 전체 EditMode·Play·실기기 미실행.

## 2026-12-03 — 다회 발동 카드 전투 기록 `(발동/전체)` (CC-20261203-03)

- **사용자 결정**: 횟수가 고정된 다회 발동 효과의 전투 기록 끝에 `(n/전체)`. 대상: 파이어월 3(즉시 1 + 턴 시작 2), 생화학폭탄 4, 백린 수류탄 10, 시한폭탄 3(카운트다운 줄 `(1/3)`·`(2/3)` 새로 추가, 폭발 피해 줄 `(3/3)`), 영약: 만년설삼·초소형 발전기 3. 폐관수련 기+2 줄은 후속 결정으로 `(남은 턴 종료 수/7)`(내 턴에 사용 시 `(5/7)`·`(3/7)`·`(1/7)`). 횟수가 정해지지 않은 효과(낙진, 건물·유닛 매 턴 효과)는 제외.
- **수정**: Domain — 새 `TriggerProgress.cs`(+meta), `PersistentEffectState.TotalTriggers`(시전 때 저장, 0=번호 없음), `BattleValuePopupEvent`·`BattleResourceChangeEvent`에 `TriggerIndex/TriggerCount`, `BattleTimedBombCountdownEvent.TotalTriggers`, `ClosedDoorTrainingRules.TryGetTurnEndsProgress`(그 턴 시작 때 마스터의 남은 턴 종료 수를 그대로, 전체 7). Services — `SpellService`(5곳 전체 횟수 저장, 파이어월은 `triggerCount+1`), `FirewallEffectService`·`TurnStartService`(시한폭탄·생화학·자원 지속·폐관수련)·`EndTurnService`(백린)에서 남은 횟수로 순번 부여, `AiBattleStateCopy` 복사. 공용 DTO `BattleCombatLogEntryDto`에 `TriggerIndex/TriggerCount`·`HasTriggerProgress`, 새 enum `TimedBombCountdown = 48`(카드 1장 미리보기). 서버 — `Messages/BattleEventDto` 필드, `BattleSession`(피해·자원·카운트다운 기록, 기록 복제, 스냅샷 `TotalTriggers` 저장/복원; 이전 스냅샷은 0 → 번호 없음). 클라이언트 — `BattleCombatLogEntryFormatter`가 서버 필드로 ` (n/전체)` 추가, 카운트다운 문구 `○○의 시한폭탄 카운트다운`, `OnlineBattleConnectionTester` 시점 변환 복사에 필드 추가.
- **테스트**: 새 `MultiTriggerCombatLogProgressTests`(+meta) — 실제 `cards.json`으로 각 카드 발동 순번/전체, 폐관수련 규칙과 7턴 종료 동안 기+2 줄이 5·3·1/7인지, 문구·잘못된 값 무시, 카운트다운 미리보기, JSON 왕복·이전 기록 호환.
- **문서**: `conversation_decisions.md`, `combat_log_catalog.md` 9절.
- **검증**: 서버 컴파일(`--artifacts-path .\TempBuild\AgentCheck`) 오류 0. 격리 Unity EditMode(`C:\After333Validation`, 바꾼 15개 파일+meta 복사) 신규·전투 기록 문구·파이어월·백린·시한폭탄·생화학·폐관수련·SpellTests·AI 지속 위험 9개 클래스 **118/118 PASS**(`TestResults/multitrigger.xml`). `AiChecks --combat-log-previews-only` PASS. `AiChecks --timed-bomb-only`는 혼합 효과 검사에서 실패 — 카운트다운보다 낙진 피해가 먼저 오는데, 턴 시작 순서(낙진→시한폭탄)는 HEAD부터 같아 이번 변경과 무관한 기존 불일치(`TimedBombChecks.cs`에는 다른 작업자의 미커밋 수정 있음, 손대지 않음). 폐관수련 `(남은/7)` 변경 후: 서버 컴파일 오류 0, 격리 EditMode(바꾼 5개 파일 복사) 신규·폐관수련·SpellTests·전투 기록 문구 4개 클래스 **61/61 PASS**(`TestResults/multitrigger2.xml`). 전체 EditMode·Play 화면·실기기 미확인.
- **주의**: 새 enum 값은 문자열로 직렬화되므로 운영 반영 시 새 서버와 새 클라이언트를 함께 배포해야 한다. 로컬(오프라인) 문자열 기록 경로(`CombatLogFormatter`)는 바꾸지 않았다. (예약 해제.)

## 2026-12-03 — 블루 드래곤 아이스브레스 뒤 Idle 복귀·테스트 갱신 (CC-20261202-27)

- **증상**: 턴 종료 아이스브레스 연출 뒤 블루 드래곤이 Attack 마지막 프레임에서 멈춤(판정은 정상). 다음 공격 때만 Idle로 돌아옴.
- **원인**: `BlueDragonIceBreathVfx.Play()`가 `sourceView.PlayAttackAnimation()`만 호출했다. `BlueDragon.controller`에는 전이가 없고 `Attack.anim`은 비반복이라, 일반 공격처럼 연출 코드가 `PlayIdleAnimation()`을 부르지 않으면 마지막 프레임에 남는다.
- **수정**: `TileTextView.PlayAttackAnimationThenIdle()` 추가. 정찰 드론 Scan과 같은 one-shot 경로로, 클립 길이(0.5s) 뒤 `ApplyPassiveAnimationState`를 호출하고 다른 동작이 오면 취소된다. `PlayAttackAnimation()`은 대기 중인 one-shot 복귀를 먼저 취소한다. `BlueDragonIceBreathVfx`가 새 메서드를 사용한다. Animator·스프라이트 자산은 변경하지 않았다.
- **테스트 추가**: `BlueDragonPresentationTests`의 `IceBreathAttack_ReturnsToIdleAfterTheNonLoopingAttackClip`, `CombatAttack_CancelsPendingIceBreathIdleReturn`, `IceBreathVfx_UsesSelfRestoringAttackOnTheSourceDragon`.
- **기존 테스트 갱신(사용자 요청)**: 사용자 수정 자산 기준으로 갱신했다. 컨트롤러 상태 4개(Run 없음), 모든 클립 12fps, Idle 5·BeAttacked 6·Death 8 키프레임이다. 시트 폭은 프레임 수×512로 바꿨다(3072 고정값 제거). Drained 클립 테스트와 drained 변형은 제거했다. BlueDragon은 전력 유지비가 없어 EMP 방전 대상이 아니고, 컨트롤러에도 Drained 상태가 없다. `CancelCombat_*`는 `AnimateVisualTravel`이 비활성 뷰를 건너뛰므로 타일을 활성화하도록 고쳤다.
- **자산 재슬라이스(사용자 승인)**: 사용자가 `Idle.png`를 1536×512(3칸), `BeAttacked.png`를 1024×512(2칸)로 바꿨는데 `.meta` 슬라이스(5/6개)와 클립 키(5/6개)가 그대로라 텍스처 밖 프레임이 null이었다. `Idle.png.meta`에서 Idle_3·4, `BeAttacked.png.meta`에서 BeAttacked_2–5 슬라이스와 `nameFileIdTable` 항목을 제거했다. `Idle.anim`은 3키·0.25s(반복), `BeAttacked.anim`은 2키·0.1667s(12fps 유지, 이전 0.5s)로 줄였다. 텍스처 GUID와 남은 스프라이트 fileID는 그대로이고, 제거한 fileID를 참조하는 다른 자산은 없다. 테스트 기대값도 Idle 3·BeAttacked 2프레임으로 맞췄다.
- **검증**: 격리 Unity EditMode `BlueDragonPresentationTests`·`BlueDragonIceBreathVfxTests`·`BlueDragonPlaybackSmokeTests`·`BoardAnimatorControllerPlaybackTests`·`StunFreezeVfxAssetTests` 31개 중 30 PASS(`C:\After333Validation\TestResults\bluedragon_reslice.xml`). 남은 1건 `BodyBoundsUseOnlyMetadata...`는 검증 사본 `BodyBounds.asset`(12-02 생성)의 `Hero`/`BeAttacked_1` 빈 범위 항목 때문으로, BlueDragon과 무관한 기존 실패다(미수정).
- **미확인**: 실제 전투 화면(Play)·실기기. 사용자 Editor가 바뀐 `.meta`를 다시 임포트하면 `BodyBounds.asset`이 갱신될 수 있다. (예약 해제.)

## 2026-12-03 — 소환물 롱프레스 창 물리·마법 방어력 띠 (CC-20261203-01)

- **사용자 결정**: 전장 소환물 롱프레스 창의 카드 **아래**에 현재 적용된 물리·마법 방어력 칸 추가. 아이콘은 사용자가 준 빨간 방패(물리)·하늘색 방패(마법).
- **수정**: 아이콘 Resources/Project333/BattleUI/StatIcons/PhysicalDefense.png·MagicDefense.png(+폴더·.meta, Sprite·Point·무압축). CardPreviewTooltipLayout.Calculate에 선택 인자 cardFooterHeight/cardFooterGap과 결과 CardFooter 추가(카드 블록에 포함돼 카드와 함께 축소, 붙은 상태 띠보다 위; 기본 0이라 손패·덱 목록 창은 변화 없음). TileTextView에 DefenseStatsStrip(툴팁 판 색·금색 테두리, 왼쪽 물리/오른쪽 마법 아이콘+숫자): 값은 EffectivePhysicalDefense/EffectiveMagicDefense(방전 시 0), 원래 값보다 높으면 초록·낮으면 빨강·같으면 흰색. 기준 높이 84(카드 930 기준)·간격 10.
- **테스트**: CardPreviewTooltipLayoutTests에 띠 위치·축소·겹침 검사 추가, 신규 CardPreviewDefenseStripTests(아이콘 Sprite 로드·색 규칙).
- **검증**: 격리 Unity EditMode 두 테스트 클래스 **23/23 PASS**(TestResults/defensestrip.xml). 전체 EditMode·Play 화면·실기기 미확인. (예약 해제.)

## 2026-12-03 — 정찰 드론(`ScoutDrone`) 비행 추가 (CC-20261203-02)

- **사용자 결정**: 정찰 드론에 특수효과 `비행` 추가. 비용·능력치·종족(기계)·강화(매 레벨 HP+3)·턴 시작 드로우는 그대로.
- **수정(한 묶음)**: `cards.json` ScoutDrone `hasFlying: true`·`specialEffectText: "내 턴 시작 시 드로우+1\n비행"`(스텔스 폭격기처럼 키워드 줄 추가), `Cards/ScoutDrone.asset` `_hasFlying: 1`·같은 문구, `ScoutDroneRules.SpecialEffectText`, `CardDatabaseValidator.ValidateScoutDrone`(비행 필수, 금지 목록에서 제외). 툴팁은 공용 `HasFlying` 경로(`OccupantSpecialEffectTooltipCatalog`)라 코드 변경 없음. 서버는 Domain/Data 링크와 `cards.json` publish 복사로 반영되며 DTO 변경 없음.
- **테스트**: `ScoutDroneTests`에 JSON 레코드·정의·에셋 정의 `HasFlying`, 특수효과 문구, 툴팁 `비행` 확인 추가.
- **문서**: `card_catalog.md`(행), `card_details.md`(특수효과 줄, 강화 현재값 Lv.3 10/19 병기), `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, 바꾼 5개 파일 복사) `ScoutDroneTests`·`FlyingTests`·`CardDatabaseValidatorTests`·`OccupantSpecialEffectTooltipCatalogTests`·`UnitRaceTests`·`CardUpgradeRulesTests` 253/253 PASS(`TestResults/scoutdrone_flying.xml`). 서버 컴파일(`--artifacts-path .\TempBuild\AgentCheck`) 오류 0. 전체 EditMode·Play 화면·서버 오프라인 검사·실기기 미실행. 사용자 Editor는 새 `cards.json`/에셋을 다시 임포트해야 반영된다. (예약 해제.)

## 2026-12-02 — 신규 유닛 `플라잉 아이`(`FlyingEye`)·`플라잉 아이즈`(`FlyingEyes`) (CC-20261202-26)

- **사용자 확정**: 둘 다 중립 커먼·종족 없음·근거리 물리·방어 0/0·이동 가능·비행, 표준 강화(Lv.1·2 HP+3, Lv.3 ATK+3), 덱 빌딩·보상 On. 플라잉 아이 골드 2·10/10·`내 턴 시작 시 카드 1장 드로우`, 플라잉 아이즈 골드 4·30/30·`내 턴 시작 시 카드 2장 드로우`. 표시 이름은 이후 결정으로 띄어 씀(`플라잉 아이`/`플라잉 아이즈`).
- **수정(한 묶음)**: `cards.json` 2종, 새 `FlyingEyeRules.cs`/`FlyingEyesRules.cs`(+meta), `CardDatabaseValidator`(`ValidateFlyingEye`/`ValidateFlyingEyes`), `TurnStartService`(정찰 드론과 같은 턴 시작 드로우 경로·기본 드로우 뒤·망각/방전/봉인 미발동), 카드 에셋 `Cards/FlyingEye(s).asset`(+meta), `StarterTenCardCatalog`(115종). 사용자 제공 `Assets/Unit/FlyingEye(s)` PNG에 512×512 슬라이스 `.png.meta`(FlyingEyes는 에디터가 만든 GUID 유지), 5종 `.anim`(12fps, Idle/Run 반복)과 `FlyingEye(s).controller`를 정찰 드론 구조로 작성. 서버는 Domain 와일드카드 링크로 자동 포함. 상태 이상 `BodyBounds`는 사용자 Editor 임포트 때 자동 재생성되도록 두었다.
- **테스트**: 새 `FlyingEyeTests`·`FlyingEyesTests`(데이터·강화·에셋·카탈로그·그림·5모션·턴 시작 드로우/봉인/망각/상대 턴 미발동), 개수 갱신 `ExplosiveReactiveArmourRegistrationTests`(118/115), `UnitRaceTests`(61/60), `CardUpgradeRulesTests` 잠금 목록에 2종 추가.
- **문서**: `card_catalog.md`(행·집계), `unit_races.md`, `card_authoring_checklist.md`, `conversation_decisions.md`.
- **검증**: 서버 컴파일 오류 0. 격리 Unity EditMode 신규 카드·카드 검증·개수·종족·강화·툴팁·정찰 드론 묶음 269개 중 268 PASS(`flyingeyes.xml`), 남은 1건(강화 잠금 목록) 수정 후 69/69 PASS(`flyingeyes2.xml`). 전체 EditMode는 사용자 요청으로 중단(미실행). 실제 전투 화면(Play)·서버 오프라인 검사·실기기 미확인. (예약 해제.)

## 2026-12-02 — 뉴클리어·지진·메테오 오프라인 검사 기대값 정리 (CC-20261202-25)

- **사용자 요청**: 뉴클리어 Sealbound 검사 수정.
- **원인**: 게임 규칙은 정상. 2026-11-27 사용자 결정(CC-20261127-04 "막힌 피해 0도 회색 0으로 표시")으로 봉인 유닛에도 피해 0의 blocked `DamageApplied`가 남는데, 검사는 그 전 기준("봉인 유닛 이벤트 없음")이었다. 지진·메테오 검사도 같은 기대값이었다. 이어서 뉴클리어 복원 검사 마지막 기대값이 12-01 최대 Lv.3 변경 때 Lv.13 값(마스터 67·건물 274)으로 남아 있었다.
- **수정**: `Server/Project333.AiChecks/NuclearChecks.cs`·`EarthquakeChecks.cs`·`MeteorChecks.cs` — 봉인 유닛은 HP·낙진 불변이고 이벤트가 있으면 blocked 0 `DamageApplied`만 허용(실패 메시지에 실제 값 표시). 뉴클리어 복원 후 턴 시작 기대값을 Lv.3 기준(마스터 75, 건물 282)으로. 게임 코드·데이터 변경 없음.
- **검증**: `AiChecks --nuclear-only`, `--earthquake-only`, `--meteor-only` 모두 **PASS**(빌드 오류 0). 전체 `AiChecks`(필터 없이)는 실행하지 않음. (예약 해제.)

## 2026-12-02 — 파이어월 밸런스 테스트 기대값 (CC-20261202-24)

- **사용자 요청**: 파이어월 테스트 기대값을 마나 4로.
- **수정**: `CardBalanceRevisionTests` `Firewall` 기대 비용 마나 3→4(현재 `cards.json`·`Firewall.asset` 모두 마나 4, 카드 데이터·문서 변경 없음).
- **검증**: 격리 Unity EditMode `CardBalanceRevisionTests` **11/11 PASS**(`firewall4.xml`). (예약 해제.)

## 2026-12-02 — 뉴클리어 비용 전력 15 (CC-20261202-23)

- **사용자 요청**: 뉴클리어 카드 비용을 전력 15로.
- **수정(한 묶음)**: `cards.json` `Nuclear.cost.power` 13→15, `StarterTen/Cards/Nuclear.asset` `_power` 15, `NuclearRules.PowerCost` 15, `CardDatabaseValidator`가 하드코딩 13 대신 `NuclearRules.PowerCost` 사용(서버 링크 공유). 테스트 `CardBalanceRevisionTests`, `NuclearTests`(정의 비용 15, 테스트 이름 PowerFifteen). 다른 테스트·AI 검사는 `PowerCost` 상수를 따름. 문서 `battle_rules`, `card_catalog`, `card_details`, `card_authoring_checklist`, `nuclear_fallout`, `conversation_decisions`.
- **검증**: 서버 컴파일(`TempBuild\AgentCheck`) 오류 0. 격리 Unity EditMode 뉴클리어·카드 검증·밸런스·미리보기·연출 묶음 235개 중 233 PASS(`nuclear15.xml`), 남은 실패 중 Nuclear 정의 기대값은 수정 후 통과(`nuclear15b.xml`), **Firewall mana 기대 3 vs 실제 4는 이번 변경과 무관한 기존 불일치**. 오프라인 `AiChecks --nuclear-only`는 `Sealbound received Nuclear damage`에서 실패하나, 비용 13으로 되돌린 기준 빌드에서도 같은 위치에서 실패해 기존 문제로 확인.
- **주의**: 카드 그림 `CardArtwork/Nuclear.png`에 비용 `13`이 인쇄돼 있어 사용자 교체 필요(그림 미수정). 서버도 같은 검증기를 쓰므로 운영 반영 시 새 서버 빌드와 새 `cards.json`을 함께 배포해야 함. 운영 배포·실기기 미확인. (예약 해제.)

## 2026-12-02 — 덱 빌딩·드래프트 현재 덱 희귀도 막대, 덱 빌딩 패널 확대 (CC-20261202-22)

- **사용자 요청**: 보유 카드 현재 런 덱의 희귀도 표시를 덱 빌딩·드래프트 현재 덱의 수량 왼쪽에 표시. 덱 빌딩 현재 덱의 너비·높이를 가능하면 키움.
- **수정**:
  - 새 `Presentation/CardRarityColors.cs`(+meta): 희귀도 색 공용화, 보유 카드 `ResolveRarityColor`가 이를 사용(색 불변).
  - `DeckListColumnsView.cs`: 줄마다 `RarityStrip`(첫 줄 가운데, `Nx` 왼쪽, 입력 없음) 추가, 이름은 막대 오른쪽부터. `showCosts: false`면 비용 열 없이 이름이 전체 폭 사용. `DeckListCardHoldPreview.Configure`에 `showCosts` 추가.
  - 드래프트 씬(`DraftSceneController.cs`, `.TutorialPractice.cs`): 현재 덱 3개 표시와 튜토리얼 연습 덱을 `•  ` 글자 대신 줄 보기(비용 열 없음)로 변경, 스크롤 높이 계산 3곳을 줄 높이(`DeckListContentHeight`)로 바꿈.
  - 덱 빌딩(`DraftOverlayPresenter.cs`): 현재 덱 패널 너비 최소 460(씬 값 384, 화면 40% 상한 유지), 높이는 위 140·아래 24 여백 사이를 채움(1920×1080 기준 384×700→460×916). 뽑기 카드 영역은 기존 계산대로 남은 폭에 맞춰 약간 작아짐. 씬 파일 미수정.
  - 테스트: `DeckListCardHoldPreviewTests` 2건(막대 위치·색, 비용 숨김), `DraftCardRarityAuraTests` 1건(패널 크기), `TutorialSceneControllerTests` 드래프트 덱 확인을 줄 기준으로 수정. 문서 `deck_building_pixel_ui.md`, `draft_pixel_ui.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 덱 목록·드래프트·튜토리얼 씬·편집 가능 씬·보유 카드 묶음 **123/123 PASS**(`deckrarity2.xml`). 두 씬 화면 캡처는 편집 모드에서 메인 캔버스가 그려지지 않아 시각 확인 못 함(임시 캡처 테스트 삭제). 서버 변경 없음.
- **미검증/주의**: 실제 화면(Play)·실기기·사용자 Editor 미확인 — 특히 덱 빌딩 뽑기 카드가 패널 확대로 조금 작아진 모습과 드래프트 덱 줄 모습은 Play에서 확인 필요. (예약 해제.)

## 2026-12-02 — 현재 런 덱 이름·수량 글자 (CC-20261202-21)

- **사용자 요청**: 현재 런 덱의 카드 이름과 수량 글자를 더 키우고 흰색으로.
- **수정**: `OwnedCardsSceneController.Collection.cs` 이름·`×n` 글자 20→24(`RunDeckRowFontSize`), 이름 크림색→흰색, 줄 높이 44→50. 제목·요약은 그대로. 테스트 `OwnedCardsCollectionTests` 색·크기 확인 추가. 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 보유 카드 묶음 **55/55 PASS**(`decktext.xml`), 캡처 확인 후 임시 테스트 삭제. 실기기·사용자 Editor 미확인. (예약 해제.)

## 2026-12-02 — 런 덱 강화 화살표 흔들림 폭·잔상 높이 축소 (CC-20261202-20)

- **사용자 요청**: 흔들림 폭 ±2px, 잔상이 올라가는 높이 6px로.
- **수정**: `OwnedCardUpgradeArrowMotion` `BobAmplitude` 3→2, `EchoRise` 10→6(주기 1.8초 유지). 테스트 `OwnedCardsCollectionTests` 값 확인 보강. 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode `OwnedCardsCollectionScreenTests` **14/14 PASS**(`arrowsize.xml`). 실제 움직임은 Play 미확인. (예약 해제.)

## 2026-12-02 — 런 덱 강화 화살표 흔들림 느리게 (CC-20261202-19)

- **사용자 요청**: 화살표 흔들림 속도를 조금 느리게.
- **수정**: `OwnedCardUpgradeArrowMotion.Period` 1.2→1.8초(흔들림·잔상 같은 주기, 폭 ±3px·잔상 10px 유지). 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode `OwnedCardsCollectionScreenTests` **14/14 PASS**(`arrowslow.xml`). 실제 움직임은 Play 미확인. (예약 해제.)

## 2026-12-02 — 현재 런 덱 강화 가능 화살표 애니메이션 (CC-20261202-18)

- **사용자 요청**: 정적인 초록 위쪽 화살표를 애니메이션으로.
- **수정**: 새 `OwnedCardUpgradeArrowMotion.cs`(+meta) — 화살표(`Motion`)가 ±3px 위아래로 흔들리고, 뒤의 흐린 잔상(`Echo`, 투명도 .55→0)이 1.2초마다 10px 위로 퍼지며 사라짐(감속). 모든 줄이 같은 시계(unscaled)로 함께 움직이고 Play에서만 동작(편집 모드는 정지·잔상 숨김). `OwnedCardsSceneController.Collection.cs` — `UpgradeArrow` 아래 `Echo`/`Motion`에 같은 화살표 모양을 만들고 컴포넌트 연결. 테스트 `OwnedCardsCollectionTests` 1건 추가·1건 보강. 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 처음 두 번은 사용자 Editor가 열린 상태에서 커밋 메모리 한계로 batchmode가 충돌(코드 문제 아님). Editor를 닫은 뒤 격리 Unity EditMode 보유 카드·상세 창·튜토리얼 씬·편집 가능 씬 묶음 **125/125 PASS**(`arrowmotion3.xml`), 임시 캡처 테스트 삭제. 실제 움직임(Play)은 캡처로 볼 수 없어 미확인. 실기기·사용자 Editor 미확인. (예약 해제.)

## 2026-12-02 — 현재 런 덱 강화 가능 표시 (CC-20261202-17)

- **사용자 결정**: 추천안 1번 — 현재 런 덱에서 지금 강화 가능한 카드에 초록 위쪽 화살표 + 초록 테두리.
- **수정**: `OwnedCardsSceneController.Collection.cs` — 줄마다 `UpgradeFrame`(초록 2px 둥근 테두리)·`UpgradeArrow`(`×n` 왼쪽 초록 삼각형+막대 화살표)를 만들고 `IsUpgradeReady`(격자 초록 테두리와 같은 기준: 다음 레벨 카드 수·계정 골드 충분, Lv.3 미만)일 때만 켬. 카드 목록을 다시 만들 때(불러오기·강화로 수량/골드 변경) 런 덱도 다시 그림. 테스트 `OwnedCardsCollectionTests` 1건 추가(준비/미준비/골드 부족). 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 보유 카드·상세 창·튜토리얼 씬 묶음 **107/107 PASS**(`deckready.xml`), 캡처에서 준비된 줄만 화살표·테두리 표시 확인 후 임시 테스트 삭제. 실기기·사용자 Editor 미확인. (예약 해제.)

## 2026-12-02 — 현재 런 덱 `×n` 흰색 (CC-20261202-16)

- **사용자 요청**: 보유 카드 씬 현재 런 덱의 카드 수 `×n` 색을 주황에서 흰색으로. 강화 가능 카드 표시는 추천만 요청(미구현).
- **수정**: `OwnedCardsSceneController.Collection.cs` `Count` 글자 `CollectionGold`→흰색. 테스트 `OwnedCardsCollectionTests` 색 확인 추가. 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 보유 카드 묶음 **55/55 PASS**(`deckcount.xml`), 캡처에서 흰색 확인 후 임시 테스트 삭제. 실기기·사용자 Editor 미확인. (예약 해제.)

## 2026-12-02 — 트랩 카드 한글 이름 `트랩-이름` 통일 (CC-20261202-15)

- **사용자 결정**: 트랩 7장의 한글 이름 형식(`트랩-이름` / `트랩 - 이름` / `트랩: 리턴`)을 `트랩-이름`으로 통일.
- **수정**: `트랩: 리턴`→`트랩-리턴`, `트랩 - 반응 장갑`→`트랩-반응 장갑`, `트랩 - 아이언 돔`→`트랩-아이언 돔`, `트랩 - 서먼 트랩`→`트랩-서먼 트랩`. 한 묶음으로 `cards.json` displayName, StarterTen `TrapReturn`/`ExplosiveReactiveArmour`/`IronDome`/`SummonTrap.asset` `_displayName`, 각 `*CardRules.DisplayName`(검증기·서버 링크가 대조) 변경. CardId·효과 문구 불변. 테스트 `TrapRegistrationTests`, `SummonTrapRegistrationTests`, `TrapCombatLogTests`, `TutorialCombatLogRecorderTests`, `OccupantStatusTooltipCatalogTests` 이름 갱신, `TrapReturnVfx.cs` 주석. 현재 규칙 문서 11개(battle_rules, card_catalog, card_details, card_authoring_checklist, iron_dome, reactive_armour_presentation, pve_ai, special_effects, draft_rules, meta_rules, common_hit_sound) 이름 갱신. 과거 날짜 기록(PROGRESS·conversation_decisions·codex_handoff)은 그대로 둠.
- **검증**: 서버 컴파일만 `dotnet build`(Release, `TempBuild\AgentCheck`) 오류 0. 격리 Unity EditMode 카드·트랩 묶음 249개 중 **241 PASS / 8 FAIL**(`trapname.xml`): `CardDatabaseValidatorTests` 전부 통과(데이터=Rules 이름 일치), 에셋=데이터 이름 비교 통과. 실패 8건은 이름과 무관한 기존 오래된 기대값 — 카드 수 63/카탈로그 53(현재 116/113), `IronDome`·`SummonTrap` 그림 크기·해시(작업 트리의 미커밋 그림 변경). 이 실패 때문에 `TrapRegistrationTests`/`SummonTrapRegistrationTests`의 이름 줄(카드 수 확인 뒤)은 실행되지 않았다.
- **주의**: 서버도 같은 검증기를 쓰므로 운영 반영 시 새 서버 빌드와 새 `cards.json`을 함께 배포해야 한다(한쪽만 바꾸면 시작 검증 실패). 운영 배포·실기기·사용자 Editor 미확인. (예약 해제.)

## 2026-12-02 — 격자 카드 보유 막대 배경 (CC-20261202-14)

- **사용자 요청**: 5×2 카드 아래 보유 막대의 배경 막대가 패널 색과 같아 안 보이니 어두운 회색으로.
- **수정**: `OwnedCardsSceneController.Layout.cs` `CopyBar` 배경 반투명 검정(0,0,0,.45)→불투명 어두운 회색(.27,.29,.32)(`GridCopyBarTrackColor`). 차오른 막대 노랑/초록은 그대로. 테스트 `OwnedCardsCollectionTests` 확인 추가. 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 묶음 **123/123 PASS**(`track.xml`). 임시 캡처 첫 페이지에는 꽉 찬 막대만 있어 덜 찬 막대 모습은 화면으로 보지 못함(색 값은 테스트로 확인). 실기기·사용자 Editor 미확인. (예약 해제.)

## 2026-12-02 — 미보유 카드 밝기 (CC-20261202-13)

- **사용자 요청**: 미보유 카드가 너무 어두우니 밝게.
- **수정**: `OwnedCardsSceneController.cs` 미보유 그림 색 (.4, .4, .44, .75)→(.7, .7, .74, .95). 테스트 `OwnedCardsCollectionTests`(밝기 범위 .6–.8). 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 묶음 **123/123 PASS**(`dim.xml`), 1920×1080 캡처에서 보유 카드보다 약간 어둡게 구분되는 것 확인 후 임시 테스트 삭제. 실기기·사용자 Editor 미확인. (예약 해제.)

## 2026-12-02 — 카드 슬롯 둥근 모서리, 5×2 높이 맞춤 (CC-20261202-12)

- **사용자 요청**: `CardSlot_00~` 모서리를 둥글게. 5×2에서 카드가 작아진 이유 질문 — 카드 칸 비율(300:494)이 고정이라 5열을 패널 높이 크기로 놓으려면 약 1,299px가 필요했는데 화살표 여백(좌우 72) 뒤 격자 너비가 약 1,238px라 너비가 먼저 한계였음. 높이에 맞춰 키우기로.
- **수정**: `OwnedCardsSceneController.Layout.cs` — 슬롯에 둥근 스프라이트(반지름 12, 초록 강화 테두리 유지), 격자 좌우 여백 72→60, 페이지 화살표 폭 52→44·가장자리 8, 열 간격 16→6(`GridColumnGap`). `OwnedCardsResponsiveGrid.cs` — 간격을 받는 `Configure` 추가. 테스트 `OwnedCardsCollectionTests` 1건 추가. 문서 `owned_cards_ui.md`, `conversation_decisions.md`. 씬 파일 미수정.
- **검증**: 격리 Unity EditMode 보유 카드·상세 창·튜토리얼 씬·편집 가능 씬 묶음 **123/123 PASS**(`slot.xml`). 임시 캡처 1920×1080에서 카드 약 237×390→248×410(높이 기준), 2400×1080도 확인 후 임시 테스트 삭제. 서버 변경 없음.
- **미검증/주의**: 실기기·사용자 Editor 미확인. 16:9보다 좁은 화면(4:3 등)은 다시 너비 기준으로 작아질 수 있다. (예약 해제.)

## 2026-12-02 — 보유 카드 격자 5×2 (CC-20261202-11)

- **사용자 요청**: 카드 배열을 4×2가 아니라 5×2로.
- **수정**: `OwnedCardsSceneController.cs` `GridColumnCount` 4→5(한 페이지 10장, 저장된 `CardSlot_10..11`은 실행 중 숨김), `OwnedCardsResponsiveGrid.cs` 기본 열 5, 주석. 테스트 `OwnedCardsPresentationTests`(10칸·5열), `OwnedCardsCollectionTests`(페이지 계산 10장), `OwnedCardsDetailWindowTests`(화살표 페이지 경계 9→10번째). 문서 `owned_cards_ui.md`, `editable_scene_layouts.md`, `conversation_decisions.md`. 씬 파일 미수정.
- **검증**: 격리 Unity EditMode 보유 카드·상세 창·튜토리얼 씬·편집 가능 씬 묶음 **122/122 PASS**(`five.xml`). 임시 캡처 1920×1080·2400×1080에서 5×2 표시(1920 기준 카드 약 237×390, 전체 12쪽) 확인 후 임시 테스트 삭제. 서버 변경 없음.
- **미검증/주의**: 실기기·사용자 Editor 미확인. 이제 패널 너비가 카드 크기를 정해 4×2 때(약 248×410)보다 카드가 약간 작다. (예약 해제.)

## 2026-12-02 — OwnedCardsPanel 둥근 모서리 (CC-20261202-10)

- **사용자 요청**: OwnedCardsPanel 모서리도 RunDeckPanel처럼 둥글게.
- **수정**: `OwnedCardsSceneController.Layout.cs` — 패널에 RunDeckPanel과 같은 둥근 스프라이트(반지름 18) 적용, 씬의 사각 금색 `Outline`은 실행·materialize 시 끄고 같은 금색 2px 둥근 테두리(`PanelFrame`, 입력 없음)로 대체. 씬 파일 미수정. 테스트 `OwnedCardsCollectionTests` 1건 추가. 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 보유 카드·상세 창·튜토리얼 씬·편집 가능 씬 묶음 **122/122 PASS**(`round.xml`). 임시 캡처 1920×1080에서 네 모서리 둥근 금색 테두리 확인 후 임시 테스트 삭제. 서버 변경 없음.
- **미검증/주의**: 실기기·사용자 Editor 미확인. (예약 해제.)

## 2026-12-02 — 보유 카드 PageText 제거, 패널 아래까지 확장·카드 확대 (CC-20261202-09)

- **사용자 요청**: `PageText`를 없애고 `PageDots`만 남긴다. 화면 아래 빈 공간을 없애고 OwnedCardsPanel 높이를 키운 만큼 4×2 카드도 키운다.
- **수정**: `OwnedCardsSceneController.Layout.cs` — OwnedCardsPanel 아래 경계 .085→.02(`CollectionPanelBottom`), `PageText` 숨김, 격자 아래 여백 74→48, 카드 칸 최대 240×395→300×494, `StatusText`(불러오기·강화·튜토리얼 안내)를 패널 안 왼쪽 아래로 이동(가장 큰 글씨 20, 최소 14). `.Collection.cs` — 페이지 점 .014–.044(가운데), 오른쪽 `RunDeckPanel`도 아래 경계 .02로 맞춤, 튜토리얼에서도 2쪽 이상이면 페이지 점 표시. 씬 파일 미수정. 테스트 `OwnedCardsCollectionTests` 1건 추가·1건 수정. 문서 `owned_cards_ui.md`, `editable_scene_layouts.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 보유 카드·상세 창·튜토리얼 씬·편집 가능 씬 묶음 **121/121 PASS**(`panel.xml`). 임시 캡처로 1920×1080 카드 약 218×360→248×410, 2400×1080에서 페이지 점과 카드가 겹치지 않음 확인 후 임시 테스트 삭제. 서버 변경 없음.
- **미검증/주의**: 실기기·사용자 Editor 미확인. 캡처에는 상태 문구가 비어 있어 `StatusText` 실제 표시 위치는 Play에서 확인 필요. (예약 해제.)

## 2026-12-02 — 보유 카드 보유 수·강화 안내 문구 제거, 카드 확대 (CC-20261202-08)

- **사용자 요청**: 보유 카드 수를 세지 않으므로 `CollectionOwnedCount`를 없애고 빈 공간만큼 4×2 카드를 키운다. `UpgradeLegend`가 `초록 테두리 · 강화 가능` 문구만 표시하면 없앤다(확인: 문구 표시 외 기능 없음).
- **수정**: `OwnedCardsSceneController.Collection.cs`(보유 수 라벨·갱신 코드 삭제, 예전 사본은 숨김, 페이지 점 .062–.085), `.Layout.cs`(`UpgradeLegend` 생성 중단·숨김, 격자 위/아래 여백 84/84→16/74, 페이지 글자 .01–.06), `Editor/Project333OwnedCardsVisualBuilder.cs`(레이아웃 도구가 `UpgradeLegend`를 만들지 않음). 씬 파일 미수정: 저장된 `UpgradeLegend` 오브젝트는 실행·materialize 시 꺼지고, 참조가 없어 사용자가 Hierarchy에서 지워도 된다. 초록 테두리는 유지. 테스트 `OwnedCardsCollectionTests` 1건 추가·1건 수정. 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 보유 카드·상세 창·튜토리얼 씬·편집 가능 씬 묶음 **120/120 PASS**(`legend.xml`). 임시 캡처로 1920×1080 카드 약 195×320→218×360, 2400×1080에서 페이지 점·글자와 겹치지 않음 확인 후 임시 테스트 삭제. 서버 변경 없음.
- **미검증/주의**: 실기기·사용자 Editor 미확인. (예약 해제.)

## 2026-12-02 — 보유 카드 문명 탭·필터 버튼 HeaderPanel 이동 (CC-20261202-07)

- **사용자 요청**: 전체/판타지/무림/과학문명/중립 탭과 필터 버튼을 HeaderPanel로 옮긴다.
- **수정**: `OwnedCardsSceneController.Collection.cs` — `CivilizationTabs`(.135–.505)와 `FilterButton`(.515–.595)을 `HeaderPanel` 안 제목과 지갑 사이에 생성하고, 이전에 카드 영역 아래 만들어진 사본은 HeaderPanel로 옮긴다. `보유 N / M종`은 카드 영역 위쪽 유지. 씬 파일 미수정. 테스트 `OwnedCardsCollectionTests`(탭·필터를 HeaderPanel에서 찾음, `TabsAndFilterSitInTheHeader` 추가). 문서 `owned_cards_ui.md`, `editable_scene_layouts.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 보유 카드·상세 창·튜토리얼 씬·편집 가능 씬 묶음 **119/119 PASS**(`hdr.xml`). 임시 캡처로 1920×1080·2400×1080에서 제목·지갑·시작 화면 버튼과 겹치지 않음과 필터 창이 헤더를 덮는 것을 확인한 뒤 임시 테스트 삭제. 서버 변경 없음.
- **미검증/주의**: 실기기·사용자 Editor 미확인. 4:3처럼 더 좁은 화면은 캡처하지 않았다. (예약 해제.)

## 2026-12-02 — 보유 카드 화면 개편: 문명 탭·필터·4×2·현재 런 덱 패널 (CC-20261202-06)

- **사용자 결정**: 컬렉션 책 형태의 화면 구조를 참고하되 After333 스타일로 적용. 한 페이지 8장(4×2), 문명 탭(전체/판타지/무림/과학문명/중립), 위쪽 `보유 N / M종`, 아래쪽 `전체 N종` 제거, 정렬 문명→총비용→이름, 카드 아래 별·재료 막대, 미보유 흐리게+필터 숨기기, 필터(종류·희귀도·비용 자원·보유 여부·강화 가능·종족; 이름 검색 보류), 오른쪽 패널은 현재 런 덱(읽기 전용), 페이지 점·넘김 효과, 격자 꾹 누르기 미리보기.
- **수정**:
  - 새 파일(+meta): `OwnedCardCollectionQuery.cs`(필터·정렬, uGUI 무관), `OwnedCardsSceneController.Collection.cs`(탭·보유 수·필터 창·현재 런 덱 패널·페이지 점·넘김·격자 미리보기).
  - 수정: `OwnedCardsSceneController.cs`(4×2, 슬롯 캡션·막대·흐림·꾹 누르기, 런 덱 데이터, 필터에 가려진 카드도 런 덱에서 열기), `.Layout.cs`(왼쪽 영역 .025–.745, 옛 제목·힌트·하단 총수 숨김, 막대), `OwnedCardsResponsiveGrid.cs`(열×행 일반화), `GlobalSettingsMenuController.cs`(Back이 필터 창을 먼저 닫음). 씬 파일은 미수정(저장된 9~12번째 슬롯은 실행 중 숨김).
  - 테스트: 새 `OwnedCardsCollectionTests.cs`(+meta; 정렬·필터 규칙 2건, 화면 7건), `OwnedCardsPresentationTests`(8칸·4열·오른쪽 패널), `OwnedCardsDetailWindowTests`(화살표 페이지 기준 8장).
  - 문서: `owned_cards_ui.md`(새 절), `owned_cards_pixel_ui.md`, `editable_scene_layouts.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode 보유 카드·상세 창·튜토리얼 씬·편집 가능 씬 묶음 **142/142 PASS**(`coll.xml`), 글꼴 수정 후 컬렉션 10/10(`coll2.xml`). 임시 캡처로 1920×1080·2400×1080 격자(전체/판타지 탭)·필터 창 확인 후 임시 테스트 삭제. 서버 변경 없음.
- **미검증/주의**: 실기기·사용자 Editor 미확인. 4×2라도 카드 높이에 맞춰 크기가 정해져 좌우 여백이 남는다. (예약 해제.)
## 2026-12-02 — 상세 창 Level Up 버튼 증가량·비용 한 줄 통합 (CC-20261202-05)

- **사용자 요청**: Level Up 버튼의 2번째 줄(증가량)과 3번째 줄(비용)을 한 줄로 합치고 글씨·아이콘을 키운다.
- **수정**: `OwnedCardsSceneController.DetailWindow.cs` — `IncreaseText`를 `GoldCostRow`로 옮겨 `증가량 · 골드 아이콘 · 비용` 한 줄(글씨 22/24→30, 아이콘 30→40, 8자 이상 증가량은 24), 제목 영역 .55–.95. AG-20261202-02의 버튼 스프라이트·색상은 유지. 테스트 `OwnedCardsDetailWindowTests` 1건 추가. 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **후속(같은 날)**: 두 줄 간격과 증가량–비용 간격 축소(제목 .47–.85, 둘째 줄 .15–.49, 줄 간격 5·여백 2). 격리 66/66 PASS(`lvl2.xml`), 캡처 확인.
- **후속 2**: 두 줄 중심 간격 34%→30%(제목 .45–.83, 둘째 줄 .17–.51), 첫 줄 글씨 30→34. 격리 66/66 PASS(`lvl3.xml`), 캡처 확인.
- **후속 3**: 첫 줄 글씨 34→36.
- **후속 4**: 오른쪽 위 위쪽 화살표를 첫 줄 `Level Up` 오른쪽에 나란히(40, 글자와 함께 가운데 정렬). 테스트 1건 추가, 격리 67/67 PASS(`arr.xml`), 캡처 확인.
- **후속 5**: `Level Up` 글자는 버튼 정중앙 고정, 화살표는 그 오른쪽, 간격 8→4. 격리 27/27 PASS(`arr2.xml`), 캡처 확인.
- **후속 6**: 화살표 40→32(80%), 간격 4→2. 격리 27/27 PASS(`arr3.xml`), 캡처 확인.
- **후속 7**: 화살표 32→30, 간격 2→1.
- **검증**: 격리 Unity EditMode 상세 창·보유 카드·모델 묶음 **88/88 PASS**(`lvl.xml`), 캡처로 준비/카드 부족/마법/MAX 상태 버튼 확인. `git diff --check` 0. 미검증: 실기기·사용자 Editor. (예약 해제.)
## 2026-12-02 — 보유카드 상세 창 5종 UI·연출 개선 (AG-20261202-03)

- **요청(사용자 확정)**:
  1. 긴 효과 문구 스크롤 힌트 (내용이 넘칠 때만 하단 어두운 페이드 + 작은 `▼`, 하단 도달 시 숨김)
  2. 최대 Lv.3 전용 레벨 마커 (`Lv.N` 아래 3칸 별 마커 `★`, 강화 불가 카드 숨김)
  3. 보유 카드 게이지 완료 연출 (`CopyProgress >= 1` 시 막대 색상 초록빛 `#5CE67A` + 은은한 빛 스윕 쉬머)
  4. 강화 성공 시 좌측 유닛 상승 파동 (2중 황금 링 + 하단 글로우 상승 파동 + 획득 별 팝)
  5. 특수효과 키워드 설명 확인 (효과 박스 내 강조된 키워드를 0.4초 꾹 누르면 `DeckCardPreviewOverlay` 카드 롱프레스 창 표시, 드래그 스크롤 유지)
- **수정**:
  - 신규 컴포넌트: `Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardProgressShimmer.cs`(+`.meta`), `OwnedCardKeywordHoldPreview.cs`(+`.meta`).
  - 기존 파일 갱신: `OwnedCardEffectTextFormatter.cs`(`FindHighlightedKeywordRanges`), `OwnedCardRoundedSprites.cs`(`BottomFadeGradient`, `HorizontalShimmerBand`, `SoftCircleRing`), `OwnedCardsSceneController.DetailWindow.cs`(5종 UI·레이아웃·이벤트 연결), `OwnedCardsSceneController.DetailEffects.cs`(좌측 상승 파동 및 획득 별 팝), `OwnedCardsDetailWindowTests.cs`(신규 검증 3건 추가), `docs/owned_cards_ui.md`.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ownedcards-polish5-editmode.xml`): `OwnedCardsDetailWindowTests`, `OwnedCardDetailModelTests`, `OwnedCardsPresentationTests` 총 **81/81 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 클라이언트 UI 전용 변경(서버 재배포 불필요). 미검증: Play Mode / 실기기 시각·터치 스크롤 및 키워드 롱프레스 체감 확인(예약 해제).

## 2026-12-02 — 상세 창 터치 공격 연출·막대 트랙·칩 위치·영어 특수효과 한글화 (CC-20261202-04)

- **사용자 결정**: 삼각형 무대 짧게 터치 → 유닛만 공격 애니메이션 1회(건물·마법은 반응 없음; 후속 결정으로 건물 피격 재생 제거). 스탯 칸 이름 22. 카드 종류 칩을 희귀도 왼쪽에 나란히. 보유 카드 막대에 100% 반투명 트랙 표시. 스탯 아이콘은 사용자가 직접 제작(Claude 시안·생성 스크립트 삭제). 남은 영어 특수효과 문구 한글화.
- **수정**:
  - UI: `OwnedCardsSceneController.DetailWindow.cs`(무대 `HoldPreviewArea`에 탭 버튼, 칩 위치, 라벨 22, 막대 트랙+외곽선·최소 표시 폭), `.DetailEffects.cs`(`PlayDetailTapAnimation` → 클립 길이 후 Idle 복귀).
  - 카드 문구(한 묶음): `cards.json` OrcBerserker `버서커`, Gwangma `버서커,\n2연타`(에셋과 동일), Microreactor `지속 마법: 다음 3번의 내 턴 시작 후 종료됩니다.`, 소림/아미 1대 제자·방장·OrcWarchief `불굴`. 에셋 `OrcBerserker.asset`·`OrcWarchief.asset`, Domain `OrcBerserkerRules`/`OrcWarchiefRules.SpecialEffectText`. `CardDatabaseValidator.cs`(서버도 링크)는 한글(버서커/불굴)과 영어 모두 허용, 해당 카드 고정 문구는 `불굴`. 전투 판정 플래그(`hasBerserker`/`hasEndure`)는 그대로. `Microreactor.asset`의 `_endConditionText`(전투 상태 동기화 값)는 변경하지 않음.
  - 테스트: `OrcBerserkerAssetTests`·`OrcBerserkerTests`·`OrcWarchiefTests` 기대 문구, `OwnedCardDetailModelTests`(영어 특수효과 없음), `OwnedCardsDetailWindowTests`(칩 위치·라벨·막대 트랙, PlayMode 탭 공격).
  - 문서: `owned_cards_ui.md`, `card_authoring_checklist.md`, `card_details.md`, `conversation_decisions.md`.
- **동시 작업 주의**: 같은 시간대에 Antigravity가 같은 파일(`DetailWindow.cs`)에 Level Up 버튼 스프라이트(AG-20261202-02)를 적용했다. 두 변경이 모두 파일에 남아 있음을 확인했다. 회색 버튼 위쪽의 밝은 띠는 그 Disabled 스프라이트 디자인이다.
- **검증**: 서버 `Project333.PvpServer` Release 빌드 오류 0, `AiChecks --opening-gold-only` PASS(한글 문구 `cards.json` 로드). 격리 Unity EditMode: 카드 데이터·검증기·툴팁·상세 창 묶음 230건 중 229 PASS(실패 1건 `OrcBerserkerAssetTests.BoardVisualsReuse…`는 이전 기준 실행부터 실패하던 기존 실패), 최종 상세 창 묶음 83/83 PASS(`tap2.xml`). 캡처로 칩·라벨·막대 트랙 확인.
- **미검증/주의**: 실기기·사용자 Editor 미확인. `cards.json`·검증기 변경은 서버 배포 시 함께 반영해야 서버 시작 검증과 표시 문구가 맞는다.
## 2026-12-02 — 보유카드 상세 창 Level Up 버튼 시안 C(클린 소프트 베벨) 적용 (AG-20261202-02)

- **요청**: 보유카드 씬 카드 상세 창에 어울리는 Level Up 버튼 시안 3종 제작 후, 사용자 선택 **시안 C(클린 소프트 베벨)** 적용.
- **수정**:
  - 스프라이트 에셋(`Assets/Project333/Resources/Project333/OwnedCards/`, `OwnedCards.meta`): `LevelUpButton_Ready.png` · `LevelUpButton_Pressed.png` · `LevelUpButton_Disabled.png`(각 `512×230`, 9-slice `border=48`, Bilinear, Uncompressed) + `LevelUpButton_Arrow.png`(`88×88`) 및 각 `.meta` 추가. (시안 원본은 `TempBuild/LevelUpButtonDrafts/` 보존)
  - UI 연결: `Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardsSceneController.DetailWindow.cs` — `Resources.Load<Sprite>` 캐시, `Image.Type.Sliced` + `Selectable.Transition.SpriteSwap`(Ready/Pressed/Disabled 3상태 전환), 우상단 화살표 배지 스프라이트 적용, Ready 상태 증가량(`#B4FFAA`)·골드(`#FFE276`) 텍스트 색상 정리, 스프라이트 미존재 시 기존 절차형 폴백 유지.
  - 테스트·문서: `Assets/Project333/Tests/EditMode/OwnedCardsDetailWindowTests.cs`(Ready/Pressed/Disabled/Arrow 스프라이트 및 `SpriteSwap` 검증 추가), `docs/owned_cards_ui.md`.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `ownedcards-levelup-editmode.xml`): `OwnedCardsDetailWindowTests`, `OwnedCardDetailModelTests`, `OwnedCardsPresentationTests` 총 **75/75 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 클라이언트 UI 전용 변경(서버 재배포 불필요). 미검증: Play Mode / 실기기 눌림(Pressed)·글로우 연출 육안 확인(예약 해제).

## 2026-12-02 — 핵심 living 문서 2026-12-02 최신 소스 기준 일괄 동기화 (AG-20261202-01)

- **요청**: 문서들을 최신 내용으로 업데이트.
- **대조 기준(실제 소스·데이터 실측)**:
  - `cards.json` **116종**(유닛 59·건물 10·마법 47[트랩 7]; 판타지 39·과학문명 35·무림 31·중립 11; Common 53·Uncommon 30·Rare 19·Unique 7·Legendary 7), 네이티브 카탈로그 **113종**, 드래프트 On **113종** / Off **3종**(`DemonKing`·`RobotFusion`·`RobotFactory`).
  - 강화 최대 **Lv.3**(2026-12-01, 마이그레이션 `0027_card_upgrade_max_level_three.sql`): 가능 **88종**(유닛 59·건물 10·마법 19) / 불가 **28종**, 목표 Lv.1/2/3 비용 **3/33/333**(동일 카드 & 계정 골드), `includeInRewards=true` **88종** / 실제 랜덤 보상 **86종**(2026-11-23 `TrapReturn` 예외 제거로 강화 불가 전원 제외).
  - 정령(`Elemental`) 종족 신설(`Frost`·`Ignis`), 신규 유닛 10종(11-29~12-01) 및 12-02 보유 카드 가로형 상세 창 개편 반영.
- **수정**:
  - `AGENTS.md`: 갱신일 `2026-12-02` 및 §6 새 카드 강화 안내를 `Lv.1–3`(Cerberus `HP+3/ATK+1`, ManaPond `HP+3`)으로 갱신(UTF-8 24,000 bytes 이하 유지).
  - `docs/README.md`, `docs/current_project_status.md`, `docs/antigravity_handoff.md`: 최신 카드·강화 Lv.3·마이그레이션 `0027`·보유 카드 가로형 상세 창 요약 동기화(과거 날짜별 증거 절 보존).
  - `docs/card_catalog.md`: 상단 요약·§2 전체 현황 표(116종) 및 보상 정책(`TrapReturn` 예외 제거) 동기화.
  - `docs/unit_races.md`: 상단 유닛 수 집계(`59종` / 네이티브 `58종`, 정령 종족 2종 포함) 동기화.
  - `docs/meta_rules.md`: 최신 현황(116/113/88/86), `TrapReturn` 예외 제거, 비강화 마법 28종 목록 동기화.
  - `docs/game_design.md`, `docs/card_authoring_checklist.md`, `docs/conversation_decisions.md`: 최신 카드 수·Lv.3 강화 절차·보유 카드 가로형 상세 창·유닛 종족 59종 반영.
- **검증**:
  - 문서 전용 갱신(코드·자산·DB 미변경). `AGENTS.md` UTF-8 크기 제한 확인 및 수정 문서 11건 `git diff --check` **0 경고** 확인(예약 해제).

## 2026-11-30 — 신규 유닛 카드 `샐러맨더`(`Salamander`) 추가, 애니메이션 및 `Fire.png` 불꽃 VFX 연결 (AG-20261130-01)

- **요청(사용자 확정)**:
  - 이름 `샐러맨더`, CardId `Salamander`, 판타지 커먼 유닛(종족 `야수`), 마나 3, 근거리 물리 ATK 30 / HP 30 / 물리·마법 방어력 0/0 / 이동 가능, 효과 없음, 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1; Lv.13 `34/39`), 드래프트 On·보상 On.
  - `Assets/Unit/Salamander/`의 스프라이트(`Idle` 4f/`Run` 6f/`Attack` 6f/`Death` 7f; `BeAttacked.png`는 폴더에 없어 존재하는 4종 연결) 및 `CardArtwork/Salamander.png` 연결.
  - `Assets/Unit/Salamander/Fire.png`(4f, `2048×512`)를 공격 시 `Attack` 애니메이션의 3, 4, 5, 6프레임(12fps 기준 `2/12s`~`6/12s`) 동안 샐러맨더가 내뿜는 불꽃 VFX로 연결.
- **수정**:
  - 애니메이션·에셋: `Assets/Unit/Salamander/{Idle,Run,Attack,Death}.{png.meta,anim,anim.meta}`(기존 `.png.meta` GUID 보존, `512×512` 슬라이스, 2048px 초과 시트 `maxTextureSize: 4096`), `Salamander.controller`(+`.meta`, 4상태), `Assets/Project333/Resources/Project333/Units/Salamander/Fire.png`(+`.meta`, `Salamander.meta`, 4프레임 슬라이스), `Assets/Project333/ScriptableObjects/StarterTen/Cards/Salamander.asset`(+`.meta`), `StarterTenCardCatalog.asset`(109→110종), `BodyBounds.asset`(`Salamander`·`unit:Assets/Unit/Salamander` 각 23프레임 추가).
  - 불꽃 VFX: `Assets/Project333/Runtime/Presentation/Battle/SalamanderFireBreathVfx.cs`(+`.meta`, Attack 3~6프레임 구간에 `Fire[0..3]` 4프레임 12fps 동기화·공격자 전방 배치 및 반격 슬롯 지원), `BattleBootstrapper.cs`(`_salamanderFireBreathVfx`, `CancelCombatPresentation`, `GetSalamanderFireBreathVfx`, `TryPlayClawSlashVfx` 연결).
  - 데이터·검증·테스트·문서: `cards.json`(112→113종), `CardDatabaseValidator.cs`(`ValidateSalamander`), `Assets/Project333/Tests/EditMode/SalamanderTests.cs`(+`.meta`), `UnitRaceTests.cs`(56/55), `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`(113/110), `docs/card_catalog.md`, `docs/unit_races.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` 및 `--orc-berserker-only` **PASS**(113종/드래프트 110/강화 85/보상 83).
  - 격리 Unity EditMode(`C:\After333Validation`, `salamander-editmode.xml`): `SalamanderTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests`, `ExplosiveReactiveArmourRegistrationTests` 총 **248/248 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 애니메이션·불꽃 VFX 위치/타이밍 육안 확인 및 운영 서버 재배포(신규 카드 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-29 — 신규 유닛 카드 `트롤`(`Troll`) 추가 및 5종 애니메이션 연결 (AG-20261129-08)

- **요청(사용자 확정)**:
  - 이름 `트롤`, CardId `Troll`, 판타지 커먼 유닛(종족 없음), 마나 6, 근거리 물리 ATK 60 / HP 60 / 물리·마법 방어력 10/0 / 이동 가능, 효과 없음, 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1; Lv.13 `64/69`), 드래프트 On·보상 On.
  - `Assets/Unit/Troll/`의 5종 스프라이트(`Idle` 4f/`Run` 6f/`Attack` 6f/`BeAttacked` 2f/`Death` 7f) 및 `CardArtwork/Troll.png` 연결.
- **수정**:
  - 애니메이션·에셋: `Assets/Unit/Troll/{Idle,Run,Attack,BeAttacked,Death}.{png.meta,anim,anim.meta}`(기존 `.png.meta` GUID 보존, `512×512` 슬라이스, 2048px 초과 시트 `maxTextureSize: 4096`), `Troll.controller`(+`.meta`, 5상태), `Assets/Project333/ScriptableObjects/StarterTen/Cards/Troll.asset`(+`.meta`), `StarterTenCardCatalog.asset`(108→109종), `BodyBounds.asset`(`Troll`·`unit:Assets/Unit/Troll` 각 25프레임 추가).
  - 데이터·검증·테스트·문서: `cards.json`(111→112종), `CardDatabaseValidator.cs`(`ValidateTroll`), `Assets/Project333/Tests/EditMode/TrollTests.cs`(+`.meta`), `UnitRaceTests.cs`(55/54), `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`(112/109), `docs/card_catalog.md`, `docs/unit_races.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` 및 `--orc-berserker-only` **PASS**(112종/드래프트 109/강화 84/보상 82).
  - 격리 Unity EditMode(`C:\After333Validation`, `troll_editmode.xml`, `-nographics`): `TrollTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests`, `ExplosiveReactiveArmourRegistrationTests` 총 **247/247 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 애니메이션·전투 육안 확인 및 운영 서버 재배포(신규 카드 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-29 — `유니콘`(`Unicorn`) 최종 5종 애니메이션 교체 및 `UnicornHornVfx` 발사 위치·타이밍 동기화 (AG-20261129-03)

- **요청**: 사용자가 최종 완성한 유니콘 5종 애니메이션(`Idle` 4f, `Run` 6f, `Attack` 5f, `BeAttacked` 2f, `Death` 7f)을 유니콘 카드에 교체 연결하고, 새 `Attack` 시트에 맞춰 `UnicornHornVfx` 발사 위치·타이밍을 동기화.
- **수정**:
  - `Assets/Unit/Unicorn/{Idle,Run,Attack,BeAttacked,Death}.{png,png.meta,anim}` 교체(기존 `.png.meta`·`.anim.meta`·`Unicorn.controller`·`Unicorn.asset` GUID 및 `Idle_0` fileID 보존).
  - `Assets/Project333/Resources/Project333/StatusEffects/BodyBounds.asset`: `unit:Assets/Unit/Unicorn` 항목을 새 24프레임 기준으로 갱신.
  - `Assets/Project333/Runtime/Presentation/Battle/UnicornHornVfx.cs`: 새 `Attack[3]`(수평 푸른 뿔 발사 절정, 12fps 기준 3프레임 뒤)에 맞춰 `WindupDuration = 0.25f`, `MuzzleAnchor = (0.84f, 0.424f)`, `StandOff = 0.36f`로 조정.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `unicorn_final_editmode.xml`, `-nographics`): `UnicornCardAndVfxTests`, `PiercingTests`, `CardDatabaseValidatorTests` **110/110 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Unity Play Mode / 실기기 시각 확인 (예약 해제).

## 2026-11-29 — 신규 유닛 카드 `오우거`(`Orge`) 추가 및 5종 애니메이션 연결 (AG-20261129-07)

- **요청(사용자 확정)**:
  - 이름 `오우거`, CardId `Orge`, 판타지 커먼 유닛(종족 없음), 마나 4, 근거리 물리 ATK 40 / HP 50 / 물리·마법 방어력 0/0 / 이동 가능, 효과 없음, 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1; Lv.13 `44/59`), 드래프트 On·보상 On.
  - `Assets/Unit/Orge/`의 5종 스프라이트(`Idle` 4f/`Run` 6f/`Attack` 6f/`BeAttacked` 2f/`Death` 7f) 및 `CardArtwork/Orge.png` 연결.
- **수정**:
  - 애니메이션·에셋: `Assets/Unit/Orge/{Idle,Run,Attack,BeAttacked,Death}.{png.meta,anim,anim.meta}`(기존 `.png.meta` GUID 보존, `512×512` 슬라이스, 2048px 초과 시트 `maxTextureSize: 4096`), `Orge.controller`(+`.meta`, 5상태), `Assets/Project333/ScriptableObjects/StarterTen/Cards/Orge.asset`(+`.meta`), `StarterTenCardCatalog.asset`(107→108종), `BodyBounds.asset`(`Orge`·`unit:Assets/Unit/Orge` 각 25프레임 추가).
  - 데이터·검증·테스트·문서: `cards.json`(110→111종), `CardDatabaseValidator.cs`(`ValidateOrge`), `Assets/Project333/Tests/EditMode/OrgeTests.cs`(+`.meta`), `UnitRaceTests.cs`(54/53), `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`(111/108), `docs/card_catalog.md`, `docs/unit_races.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` 및 `--orc-berserker-only` **PASS**(111종/드래프트 108/강화 83/보상 81).
  - 격리 Unity EditMode(`C:\After333Validation`, `orge_editmode.xml`, `-nographics`): `OrgeTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests`, `ExplosiveReactiveArmourRegistrationTests` 총 **246/246 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 애니메이션·전투 육안 확인 및 운영 서버 재배포(신규 카드 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-29 — 신규 유닛 카드 `미믹`(`Mimic`) 추가, 6종 애니메이션 연결 및 파괴 시 상대 골드+1 효과 구현 (AG-20261129-06)

- **요청(사용자 확정)**:
  - 이름 `미믹`, CardId `Mimic`, 판타지 커먼 유닛(종족 없음), 마나 1, 근거리 물리 ATK 30 / HP 30 / 물리·마법 방어력 0/0 / 이동 가능, 효과 `파괴될 시, 상대에게 골드+1`, 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1; Lv.13 `34/39`), 드래프트 On·보상 On.
  - `Assets/Unit/Mimic/`의 6종 스프라이트(`Idle` 4f/`Run` 6f/`Attack` 6f/`BeAttacked` 2f/`Death` 7f/`Summon` 6f) 및 `CardArtwork/Mimic.png` 연결.
- **수정**:
  - 애니메이션·에셋: `Assets/Unit/Mimic/{Idle,Run,Attack,BeAttacked,Death,Summon}.{png.meta,anim,anim.meta}`(기존 `.png.meta` GUID 보존, `512×512` 슬라이스, 2048px 초과 시트 `maxTextureSize: 4096`), `Mimic.controller`(+`.meta`, 6상태), `CardArtwork/Mimic.png.meta`, `Assets/Project333/ScriptableObjects/StarterTen/Cards/Mimic.asset`(+`.meta`), `StarterTenCardCatalog.asset`(106→107종), `BodyBounds.asset`(`Mimic`·`unit:Assets/Unit/Mimic` 각 31프레임 추가).
  - 도메인·효과·데이터·검증: `Assets/Project333/Runtime/Domain/Cards/MimicRules.cs`(+`.meta`), `OccupantDestructionService.cs`(전투 사망·피해 사망·직접 파괴·전체 파괴 경로 공통으로 파괴 시 상대 전투 골드+1 지급 및 `BattleResourceChangeEvent` 기록; 망각·방전·봉인 중 미발동), `cards.json`(109→110종), `CardDatabaseValidator.cs`(`ValidateMimic`).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/MimicTests.cs`(+`.meta`), `UnitRaceTests.cs`(53/52), `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`(110/107), `docs/card_catalog.md`, `docs/unit_races.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` 및 `--orc-berserker-only` **PASS**(110종/드래프트 107/강화 82/보상 80).
  - 격리 Unity EditMode(`C:\After333Validation`, `mimic_editmode.xml`, `-nographics`): `MimicTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests`, `ExplosiveReactiveArmourRegistrationTests` 총 **246/246 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 애니메이션·전투 육안 확인 및 운영 서버 재배포(신규 카드 및 파괴 효과 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-29 — `마법 증폭진`(`MagicAmplificationCircle`) 3종 애니메이션 연결 (AG-20261129-02)

- **요청**: `TempBuild/MagicAmplificationCirclePixel/`의 `Idle`(6컷, 외곽 룬 띠 고정·중심 코어 일렁임 + 육망성 미세 일렁임), `BeAttacked`(2컷), `Death`(2컷) 스프라이트를 `Assets/Building/MagicAmplificationCircle/`에 연결.
- **수정**:
  - `Assets/Building/MagicAmplificationCircle/{Idle,BeAttacked,Death}.{png,anim}` + `.meta` (기존 `Idle.png.meta` GUID `e49ea29a206f0144a913d2faf2e31b03` 보존), `MagicAmplificationCircle.controller` + `.meta`.
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/MagicAmplificationCircle.asset` (`_boardSprite` = `Idle_0`, `_boardAnimatorController` = `MagicAmplificationCircle.controller`).
  - `Assets/Project333/Resources/Project333/StatusEffects/BodyBounds.asset` (`VisualKey: MagicAmplificationCircle` 10프레임 추가).
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `magic_circle_editmode.xml`, `-nographics`): `CardDatabaseValidatorTests`, `ExplosiveReactiveArmourRegistrationTests` **102/102 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Unity Play Mode / 실기기 시각 확인 (예약 해제).

## 2026-11-29 — `오크 주술사`(`OrcShaman`) 공격 VFX(지팡이 끝 검붉은 오러 → 검붉은 에너지볼 발사·피격 폭발) 제작 및 연결 (AG-20261129-05)

- **요청**: 오크 주술사 공격 시 지팡이 끝에서 검붉은 오러가 나오고 검붉은 에너지볼을 공격 대상에게 날리는 전용 VFX 제작·연결.
- **수정**:
  - VFX 스프라이트 시트·생성기: `Tools/Art/PixelStyle/Vfx/OrcShaman/orc_shaman_vfx.py`로 8배 도트·ENDESGA 64 검붉은 팔레트 3종 시트 생성 및 `Assets/Project333/Resources/Project333/Units/OrcShaman/`(+`OrcShaman.meta`) 배치 — `StaffAura.png`(4f, `768×192`), `DarkOrb.png`(4f, `768×192`), `DarkBurst.png`(6f, `1536×256`), 모두 Point/Uncompressed Multiple 슬라이스.
  - 전투 연출 연결: `Assets/Project333/Runtime/Presentation/Battle/OrcShamanPresentationAssets.cs`(+`.meta`, `Attack.png` 실측 지팡이 끝 좌표 `(312, 108)→(400, 60)`/512 반영), `OrcShamanDarkOrbVfx.cs`(+`.meta`, 지팡이 끝 오러 응집 → Attack 2프레임 발사 → 대상 피격 검붉은 충격파·파편 폭발, `sortingOrder = 4906`), `BattleBootstrapper.cs`(`GetOrcShamanDarkOrbVfx`, 공격 시간·피격 딜레이·취소 연동).
  - 테스트: `Assets/Project333/Tests/EditMode/OrcShamanTests.cs`(`OrcShamanAttackVfx_LoadsStaffAuraDarkOrbAndDarkBurstSheets` 추가).
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `orc_shaman_vfx_editmode.xml`, `-nographics`): `OrcShamanTests` **3/3 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 클라이언트 연출 전용 추가(서버 재배포 불필요). 미검증: Play Mode / 실기기 공격 VFX 육안 확인(예약 해제).

## 2026-11-29 — 신규 유닛 카드 `오크 주술사`(`OrcShaman`) 추가, 4종 애니메이션·오크족 체력+10 오라 구현 (AG-20261129-04)

- **요청(사용자 확정)**:
  - 이름 `오크 주술사`, CardId `OrcShaman`, 판타지 언커먼 유닛(`오크(Orc)`), 마나 4, 원거리 마법 ATK 20 / HP 20 / 물리·마법 방어력 0/10 / 이동 가능, 효과 `내 전장의 오크족들의 체력+10`, 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1; Lv.13 기본 `24/29`·자기 오라 포함 HP `39`), 드래프트 On·보상 On.
  - `Assets/Unit/OrcShaman/`의 4종 스프라이트(`Idle` 2f/`Attack` 3f/`BeAttacked` 2f/`Death` 5f) 및 `CardArtwork/OrcShaman.png` 연결.
- **수정**:
  - 애니메이션·에셋: `Assets/Unit/OrcShaman.meta`, `Assets/Unit/OrcShaman/{Idle,Attack,BeAttacked,Death}.{png.meta,anim,anim.meta}`(`512×512` 슬라이스, `Death` `maxTextureSize: 4096`), `OrcShaman.controller`(+`.meta`, 4상태), `CardArtwork/OrcShaman.png.meta`, `Assets/Project333/ScriptableObjects/StarterTen/Cards/OrcShaman.asset`(+`.meta`), `StarterTenCardCatalog.asset`(105→106종), `BodyBounds.asset`(`OrcShaman`·`unit:Assets/Unit/OrcShaman` 각 12프레임 추가).
  - 도메인·오라·데이터·검증: `Assets/Project333/Runtime/Domain/Cards/OrcShamanRules.cs`(+`.meta`), `BoardState.cs`·`OccupantState.cs`(아군 오크족 HP+10 중첩 오라 및 망각/사망/제거 해제), `cards.json`(108→109종), `CardDatabaseValidator.cs`(`ValidateOrcShaman`).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/OrcShamanTests.cs`(+`.meta`), `UnitRaceTests.cs`(52/51), `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`(109/106), `docs/card_catalog.md`, `docs/unit_races.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` 및 `--orc-berserker-only` **PASS**(109종/드래프트 106/강화 81/보상 79).
  - 격리 Unity EditMode(`C:\After333Validation`, `-nographics`): `OrcShamanTests`(2/2), `OrcWarchiefTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests`, `ExplosiveReactiveArmourRegistrationTests` 총 **247/247 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 애니메이션·전투 육안 확인 및 운영 서버 재배포(신규 카드 및 오라 로직 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-29 — 신규 유닛 카드 `오크 대족장`(`OrcWarchief`) 추가, 5종 애니메이션·공통 하얀색 검기 VFX·오크족 ATK+30 오라 구현 (AG-20261129-03)

- **요청(사용자 확정)**:
  - 이름 `오크 대족장`, CardId `OrcWarchief`, 판타지 유니크 유닛(`오크(Orc)`), 마나 8, 근거리 물리 ATK 60 / HP 70 / 물리·마법 방어력 10/10 / 이동 가능, 효과 `내 전장의 모든 오크족들의 공격력+30`, 특수효과 `불굴`(`hasEndure: true`, `specialEffectText: "Endure"`), 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1; Lv.13 기본 `64/79`·자기 오라 포함 ATK `94`), 드래프트 On·보상 On.
  - `Assets/Unit/OrcWarchief/`의 5종 스프라이트(`Idle` 2f/`Run` 4f/`Attack` 4f/`BeAttacked` 2f/`Death` 5f) 애니메이션 연결 및 공격 시 공통 하얀색 검기 VFX(`WhiteDiagonalSlashSheet`) 적용.
- **수정**:
  - 애니메이션·에셋: `Assets/Unit/OrcWarchief/{Idle,Run,Attack,BeAttacked,Death}.{png.meta,anim,anim.meta}`(기존 `.png.meta` GUID 보존, `512×512` 슬라이스, `Death` `maxTextureSize: 4096`), `OrcWarchief.controller`(+`.meta`, 5상태), `Assets/Project333/ScriptableObjects/StarterTen/Cards/OrcWarchief.asset`(+`.meta`, 기존 `CardArtwork/OrcWarchief.png` 사용), `StarterTenCardCatalog.asset`(104→105종), `BodyBounds.asset`(`OrcWarchief`·`unit:Assets/Unit/OrcWarchief` 각 17프레임 추가).
  - 도메인·오라·VFX·데이터·검증: `Assets/Project333/Runtime/Domain/Cards/OrcWarchiefRules.cs`(+`.meta`), `BoardState.cs`·`OccupantState.cs`(아군 오크족 ATK+30 중첩 오라 및 망각/사망/제거 해제), `SangunClawSlashVfx.cs`(`UsesWhiteDiagonalSlashVfx`에 `OrcWarchief` 추가), `cards.json`(107→108종), `CardDatabaseValidator.cs`(`ValidateOrcWarchief`).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/OrcWarchiefTests.cs`(+`.meta`), `UnitRaceTests.cs`(51/50), `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`(108/105), `docs/card_catalog.md`, `docs/unit_races.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` 및 `--orc-berserker-only` **PASS**(108종/드래프트 105/강화 80/보상 78).
  - 격리 Unity EditMode(`C:\After333Validation`, `-nographics`): `OrcWarchiefTests`(2/2), `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests`, `ExplosiveReactiveArmourRegistrationTests` 총 **244/244 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 애니메이션·검기 VFX 육안 확인 및 운영 서버 재배포(신규 카드 및 오라 로직 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-29 — `OrcChieftian` → `OrcChieftain` 경로 정리 후속 참조·문서 동기화 (AG-20261129-02)

- **요청**: 사용자가 Unity 에디터에서 `Assets/Unit/OrcChieftian` 폴더 및 `OrcChieftian.controller`를 `OrcChieftain`으로 이름 변경한 데 맞춰, 남은 문자열 참조와 문서를 `OrcChieftain`으로 정리.
- **확인·수정**:
  - GUID·연결 확인: `Assets/Unit/OrcChieftain/OrcChieftain.controller.meta`(`a5694ea0cb45e6a4fa208a62beea55b8`) 및 `Idle.png.meta`(`4a5557155f5039047be519731b949e6f`)가 `Cards/OrcChieftain.asset`의 `_boardAnimatorController`/`_boardSprite` GUID와 정확히 일치하며, `BodyBounds.asset`도 `OrcChieftain` / `unit:Assets/Unit/OrcChieftain`(각 17프레임)으로 자동 갱신됨을 확인.
  - 테스트·문서: `Assets/Project333/Tests/EditMode/CounterattackIdleRecoveryTests.cs`(`Assets/Unit/OrcChieftain/`), `docs/unit_animation_authoring.md`, `docs/card_details.md`, `docs/card_authoring_checklist.md`, `docs/pixel_art_style_guide.md`.
- **검증**:
  - `Assets/Project333`·`Assets/Unit` 내 `OrcChieftian` 잔여 참조 **0건**.
  - 격리 Unity EditMode(`C:\After333Validation`, `orc_chieftain_rename_editmode.xml`, `-nographics`): `CounterattackIdleRecoveryTests` **3/3 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**. 클라이언트 에셋·테스트·문서 전용 정리(서버 재배포 불필요).

## 2026-11-29 — 신규 유닛 카드 `유니콘`(`Unicorn`) 등록, 5종 애니메이션 연결 및 뿔 에너지 관통/단일 VFX 적용 (AG-20261129-01)

- **요청(사용자 확정)**:
  - `유니콘`(`Unicorn`, 판타지/유닛/레어, 마나 4, 야수, ATK 20/HP 30, 근거리·마법, 방어 0/0, 이동 가능, 특수효과 `관통`, 강화 가능 Lv.3/6/9/13 ATK+1·그 외 HP+1, 드래프트·보상 등장) 신규 추가.
  - 사용자 수정 `TempBuild/UnicornPixel/` 5종(`Idle` 4f, `Run` 4f, `Attack` 5f, `BeAttacked` 2f, `Death` 6f) 애니메이션 연결.
  - 공격 시 뿔 형상 파란 에너지 VFX 적용: 전열+후열 모두 존재하면 후열까지 관통(`UnicornHornPierceVfx`, `5376×224`), 전열 또는 후열 1기만 있으면 해당 유닛까지만 도달(`UnicornHornSingleVfx`, `3072×192`).
- **수정**:
  - 애니메이션·VFX·에셋: `Assets/Unit/Unicorn/{Idle,Run,Attack,BeAttacked,Death}.{png,anim}`, `Unicorn.controller`, `Assets/Project333/Resources/Project333/Presentation/Unicorn/{UnicornHornPierceVfx,UnicornHornSingleVfx}.png`, `Assets/Project333/ScriptableObjects/StarterTen/Cards/Unicorn.asset`, `StarterTenCardCatalog.asset`(103→104), `BodyBounds.asset`.
  - 데이터·연출: `Assets/Project333/Resources/Project333/Data/cards.json`(106→107, `hasPiercing: true`), `Assets/Project333/Runtime/Presentation/Battle/UnicornHornVfx.cs`, `BattleBootstrapper.cs`(`IsBreathCard`·`PlayBreathStrike`·`GetBreathContactPosition`·`CancelActivePresentations`에 `UnicornHornVfx` 연결).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/UnicornCardAndVfxTests.cs` 신규 추가, `UnitRaceTests.cs`(유닛 50/49, `Unicorn` 야수), `ExplosiveReactiveArmourRegistrationTests.cs`(107/104), `CardUpgradeRulesTests.cs`(`Unicorn` 강화 목록 추가), `docs/card_catalog.md`, `docs/unit_races.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` 및 `--unit-races-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `-nographics`): 1차 7개 스위트 `269/270 PASS`(강화 목록 `Unicorn` 누락 1건 확인) → `CardUpgradeRulesTests.cs` 보완 후 `UnicornCardAndVfxTests` + `CardUpgradeRulesTests` **80/80 PASS**(`UnityExit=0, failed=0, skipped=0`, 합계 270/270 기준 통과).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(신규 카드 추가이므로 온라인 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-28 — `케르베로스`(`Cerberus`) 기본 공격력 15 → 10 변경 (AG-20261128-11)

- **요청**: `케르베로스`(`Cerberus`)의 기본 공격력을 `10`으로 수정(직전 `15`에서 재조정, 체력 `66` 유지).
- **수정**:
  - 데이터·에셋: `Assets/Project333/Resources/Project333/Data/cards.json`(`Cerberus` `attack: 10`), `Assets/Project333/ScriptableObjects/StarterTen/Cards/Cerberus.asset`(`_attack: 10`).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/CardUpgradeRulesTests.cs`(Lv.0~12 ATK `10`, Lv.13 ATK `11`), `docs/card_catalog.md`(`10 / 66 / 0 / 0`), `docs/card_details.md`(기본 `10 / 66`, Lv.13 `ATK 11 / HP 78`, JSON `"attack": 10`).
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `cerberus_balance_editmode.xml`, `-nographics`): `CardUpgradeRulesTests`, `CardDatabaseValidatorTests` **161/161 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(온라인 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-28 — 10종 카드 밸런스 일괄 수정 (AG-20261128-10)

- **요청(사용자 확정)**:
  - `탱크`(`Tank`): 전력 소모 `3 → 2`, ATK/HP `80/80 → 60/60`
  - `공중전함`(`SkyBattleship`): 전력 소모 `5 → 3`, HP `80 → 60`
  - `스텔스 폭격기`(`StealthBomber`): 전력 소모 `3 → 2`
  - `A-212`(`A-212`): ATK `6 → 10`
  - `대공포`(`AntiAircraftGun`): HP `20 → 30`
  - `A-301`(`A-301`): ATK `33 → 30`
  - `레드 드래곤`(`RedDragon`): ATK `50 → 40`
  - `케르베로스`(`Cerberus`): ATK `9 → 15`
  - `오크 광전사`(`OrcBerserker`): ATK `20 → 30`
  - `골렘`(`Golem`): HP `30 → 20`
- **수정**:
  - 데이터·규칙·에셋·검증·생성기: `Assets/Project333/Resources/Project333/Data/cards.json`, `Assets/Project333/ScriptableObjects/StarterTen/Cards/{Tank,SkyBattleship,StealthBomber,A-212,AntiAircraftGun,A-301,RedDragon,Cerberus,OrcBerserker,Golem}.asset`, `Assets/Project333/Runtime/Domain/Cards/{TankRules,StealthBomberRules,AntiAircraftGunRules,OrcBerserkerRules}.cs`, `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Assets/Project333/Editor/Project333DraftPoolExpansionGenerator.cs`(`CreateRedDragon`).
  - 테스트·문서: `Server/Project333.AiChecks/OrcBerserkerChecks.cs`, `Assets/Project333/Tests/EditMode/{TankTests,SkyBattleshipTests,StealthBomberTests,AntiAircraftGunTests,A212Tests,OrcBerserkerTests,OrcBerserkerAssetTests,CardBalanceRevisionTests,CardDatabaseValidatorTests,CardUpgradeRulesTests}.cs`, `docs/card_catalog.md`, `docs/card_details.md`, `docs/battle_rules.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` 및 `--orc-berserker-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `ten_card_balance_editmode.xml`, `-nographics`): 11개 스위트 **249/251 PASS**(변경 10종 관련 테스트 전부 PASS; 실패 2건은 무관한 기존 불일치: `CardBalanceRevisionTests`의 `Firewall` 마나 3 vs 현재 4, `OrcBerserkerAssetTests.BoardVisualsReuseExistingOrcWarriorControllerAndIdleSprite`의 전용 `OrcBerserker.controller` 교체).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(카드 수치·유지비 변경이므로 온라인 전투 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-28 — `화산파 장로`(`HuashanElder`) 기본 공격력 40 → 30 변경 (AG-20261128-09)

- **요청**: `화산파 장로`(`HuashanElder`)의 기본 공격력을 `40`에서 `30`으로 수정(체력 `40` 유지).
- **수정**:
  - 데이터·에셋·검증: `Assets/Project333/Resources/Project333/Data/cards.json`(`HuashanElder` `attack: 30`), `Assets/Project333/ScriptableObjects/StarterTen/Cards/HuashanElder.asset`(`_attack: 30`), `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`(`ValidateHuashanElder` ATK `30` 검증 및 오류 메시지 갱신).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/CardDatabaseValidatorTests.cs`(`huashanElder.Attack == 30`), `docs/card_catalog.md`(`30 / 40 / 0 / 0`), `docs/card_details.md`(Lv.0 `30 / 40`, Lv.13 `34/49`), `docs/battle_rules.md`(`화산파 장로` `30/40` 및 직전 변경된 `영물:산군` `30/30` 동기화).
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `huashan_elder_balance_editmode.xml`, `-nographics`): `CardDatabaseValidatorTests`, `HuashanSwordQiPresentationTests` **88/88 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(카드 수치 변경이므로 온라인 전투 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-28 — `영물:산군`(`Sangun`) 기본 ATK/HP 40/40 → 30/30 변경 (AG-20261128-08)

- **요청**: `영물:산군`(`Sangun`)의 기본 공격력·체력을 `40 / 40`에서 `30 / 30`으로 수정.
- **수정**:
  - 도메인·데이터·에셋·검증: `Assets/Project333/Runtime/Domain/Cards/SangunRules.cs`(`BaseAttack = 30`, `BaseHealth = 30`), `Assets/Project333/Resources/Project333/Data/cards.json`(`Sangun` `attack: 30`, `health: 30`), `Assets/Project333/ScriptableObjects/StarterTen/Cards/Sangun.asset`(`_attack: 30`, `_health: 30`), `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`(오류 메시지 문구 `ATK 30, HP 30` 동기화).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/SangunTests.cs`(기본 `30/30`, 자기 오라 적용 `40/30`, 2기 중첩 `50/30` 기대치 갱신), `docs/card_catalog.md`, `docs/card_details.md`(기본 `30/30`, Lv.13 기본 `34/39` · 자기 오라 포함 ATK `44`).
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `sangun_balance_editmode.xml`, `-nographics`): `SangunTests`, `CardDatabaseValidatorTests` **86/86 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(카드 수치 변경이므로 온라인 전투 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-28 — 핵심 프로젝트 문서 최신화 (AG-20261128-07)

- **요청**: 문서들의 내용을 최신 상태(2026-11-28, `cards.json` 106종 / 카탈로그 103종 기준)로 일괄 업데이트.
- **수정**:
  - `docs/card_catalog.md`: 최종 갱신일·헤더 요약 및 2절 전체 현황 표(86→106종, 유닛 49/건물 10/마법 47, 문명별·희귀도별·드래프트 103/3·보상 76·강화 78/28·카탈로그 103), `로봇 공장` 후보 목록(기계+드래프트 On 13종) 동기화.
  - `docs/card_details.md`: 1절 전체 현황 수량(106종/103종) 갱신 및 누락 신규 카드 4종(`A-113`, `R-320`, `정찰 드론`, `기가 팩토리`) 상세 명세 추가.
  - `docs/unit_races.md`: 최신 대조 기준일(2026-11-28) 및 JSON 유닛 49종 / 네이티브 유닛 48종(미등록은 `DemonKing` 1종, `Hero` 공개 완료) 요약 동기화.
  - `docs/antigravity_handoff.md`: 갱신일(2026-11-28 KST) 및 `2026-11-27 ~ 2026-11-28` 신규 카드 4종·`용사`/`화산파 장로` 변경·VFX/UI 개선 요약 절 추가.
  - `AGENTS.md`: 갱신일(2026-11-28) 갱신(UTF-8 24,000 bytes 이하 유지).
  - `PROGRESS.md`: 상단 갱신일(2026-11-28 KST) 갱신 및 작업 기록 반영(예약 해제).
- **검증**: `audit_docs.py`로 `cards.json`(106종) vs `card_catalog.md`·`card_details.md`·`unit_races.md` 누락 0건 확인, `AGENTS.md` UTF-8 바이트 상한 확인 및 `git diff --check` 0 경고 확인. 문서 전용 수정(빌드·배포 불필요).

## 2026-11-28 — 신규 건물 카드 `기가 팩토리`(`GigaFactory`) 추가, 3종 애니메이션 연결 및 기계족 선택→핸드 복사 액티브 구현 (AG-20261128-06)

- **요청(사용자 확정)**: 이름 `기가 팩토리`, CardId `GigaFactory`, 과학문명 레어 건물, 전력 3, HP 20 / 방어 0/0 / 일반 공격 불가, 전력 소모 없음, 강화 매 레벨 HP +1(Lv.13 `0/33`), 드래프트 On·보상 On, `TempBuild/GigaFactoryPixel`의 3종 애니메이션(`Idle` 4f/`BeAttacked` 2f/`Death` 2f) 연결 및 액티브(`1턴에 1번, 내 전장의 기계족 유닛을 선택한다. 전력 1을 소모하고, 선택한 유닛 카드를 얻는다.` — 전력 1 + 내 전장 기계족 유닛 존재 조건 미충족 시 거절, 전장 버프 제외·본인 강화 레벨만 반영된 카드 복사).
- **수정**:
  - 건물 스프라이트·Animator·카드 에셋: `Assets/Building/GigaFactory/`(+`.meta`, `Idle`/`BeAttacked`/`Death` PNG+`.png.meta`+`.anim`+`.anim.meta`, `GigaFactory.controller`+`.meta`), `Assets/Project333/ScriptableObjects/StarterTen/Cards/GigaFactory.asset`(+`.meta`, 기존 `CardArtwork/GigaFactory.png` 사용), `StarterTenCardCatalog.asset`(103종), `BodyBounds.asset`(`GigaFactory`·`building:Assets/Building/GigaFactory` 각 8프레임 추가).
  - 도메인·규칙·명령·서비스·AI·서버: `GigaFactoryRules.cs`(+`.meta`), `cards.json`(106종), `CardLevelStatRules.cs`(`GrantsHpAtEveryLevel`에 `GigaFactory` 추가), `CardDatabaseValidator.cs`(`ValidateGigaFactory`), `ActivateEffectCommand.cs`(선택 대상 `HasTarget`/`TargetCoord` 지원), `ActiveEffectService.cs`(`RequiresTargetSelection`, 전력 1·골드 1:1 대체 및 아군 기계족 존재 조건 검증, 선택 카드 `Hand.Add` 및 `BattleCardGenerationEvent` 기록), `BattleCommandProcessor.cs`, `AiActionGenerator.cs`, `AiPositionEvaluator.cs`, `CombatLogFormatter.cs`, `BattleCombatLogEntryFormatter.cs`, `OnlineBattleGateway.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`(`TargetCoord` 역직렬화 및 `CardGenerated` 전투 기록 emit).
  - 입력 UI: `BattleBootstrapper.cs`(`TryActivatePlayerEffect` 대상 오버로드), `BattlePlayerInputController.cs`(액티브 버튼 클릭 시 전력 1·기계족 존재 사전 검사 후 거절 토스트 또는 대상 선택 모드 진입, 아군 기계족 타일 하이라이트·클릭 시 복사 실행·그 외 클릭 시 취소).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/GigaFactoryTests.cs`(+`.meta`, `A-112` Lv.2 + 라이프 인젝터 전장 버프 시나리오 및 입력 UI 흐름 검증 포함), `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`(106/103), `Server/Project333.AiChecks/ActiveEffectChecks.cs`(양쪽 좌석 서버 기가 팩토리 검증 추가), `docs/active_effects.md`, `docs/card_catalog.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --active-effects-only` / `--opening-gold-only` **전부 PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `giga_factory_editmode.xml`, `-nographics`): `GigaFactoryTests`, `R320Tests`, `PowerPlantTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`(2건) **190/190 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 기가 팩토리 대상 선택 UI·애니메이션 육안 확인 및 운영 서버 재배포(신규 카드 및 `ActivateEffect` 대상 좌표 확장 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-28 — 신규 유닛 카드 `정찰 드론`(`ScoutDrone`) 추가, 6종 애니메이션 연결 및 턴 시작 드로우·비차단 `Scan` 연출 구현 (AG-20261128-05)

- **요청(사용자 확정)**: 이름 `정찰 드론`, CardId `ScoutDrone`, 과학문명 커먼 유닛(`기계(Robot)`), 전력 2, 근거리 물리 ATK 10 / HP 10 / 방어 0/0 / 이동 가능, 전력 소모 없음, 효과 `내 턴 시작 시 드로우+1`, 강화 가능(매 레벨 HP+1 → Lv.13 `10/23`), 드래프트 On·보상 On, `TempBuild/ReconDronePixel/`의 6종 애니메이션(`Idle` 4f/`Run` 4f/`Attack` 4f/`BeAttacked` 2f/`Death` 5f/`Scan` 6f) 연결 및 내 턴 시작 시 플레이어 행동을 방해하지 않는 비차단 `Scan` 애니메이션 재생.
- **수정**:
  - 유닛 스프라이트·Animator·카드 에셋: `Assets/Unit/ScoutDrone/`(+`ScoutDrone.meta`, 6종 PNG+`.png.meta`[`Death`/`Scan` `maxTextureSize: 4096`]+`.anim`+`.anim.meta`, `ScoutDrone.controller` 6상태+`.meta`), `Assets/Project333/Resources/Project333/CardArtwork/ScoutDrone.png.meta`, `Assets/Project333/ScriptableObjects/StarterTen/Cards/ScoutDrone.asset`(+`.meta`), `StarterTenCardCatalog.asset`(102종), `BodyBounds.asset`(`ScoutDrone`·`unit:Assets/Unit/ScoutDrone` 각 25프레임 추가).
  - 도메인·규칙·서비스: `Assets/Project333/Runtime/Domain/Cards/ScoutDroneRules.cs`(+`.meta`), `cards.json`(105종), `CardLevelStatRules.cs`(`GrantsHpAtEveryLevel`에 `ScoutDrone` 추가), `CardDatabaseValidator.cs`(`ValidateScoutDrone`), `TurnStartService.cs`(`ResolveScoutDroneTurnStartDraws` — 생존·비망각·비봉인 정찰 드론마다 턴 시작 드로우+1; `AreaSpellEffectEvents` 보존 목록에 `EndTurnService.BlueDragonIceBreathEffectId`도 함께 보강).
  - 비차단 `Scan` 연출: `TileTextView.cs`(`PlayScanAnimation` — 입력/전투 차단 없이 `Scan` 클립 재생 후 `Idle` 복귀, 이동·공격·피격·사망 등 다른 액션 발생 시 즉시 취소), `BattleBootstrapper.cs`(`TriggerScoutDroneTurnStartScan` — 로컬/온라인 턴 시작 시 `IsBusy` 영향 없이 비차단 재생).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/ScoutDroneTests.cs`(+`.meta`), `UnitRaceTests.cs`(유닛 49/네이티브 48), `ExplosiveReactiveArmourRegistrationTests.cs`(105/102), `CardUpgradeRulesTests.cs`, `docs/card_catalog.md`, `docs/unit_races.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` / `--unit-races-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `scout_drone_editmode.xml`, `-nographics`): `ScoutDroneTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests`, `ExplosiveReactiveArmourRegistrationTests` **242/242 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 턴 시작 `Scan` 비차단 재생·드로우 육안 확인 및 운영 서버 재배포(신규 카드 및 `TurnStartService` 드로우 효과 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-28 — 천살성(`KillingStar`) 버서커 부여 전용 VFX 제작 및 대상 유닛 연출 연결 (AG-20261128-04)

- **요청**: 천살성(`KillingStar`) 카드 사용 시 대상 유닛에 적용되는 전용 VFX 제작 및 연결.
- **수정**:
  - VFX 리소스·연출: `Assets/Project333/Resources/Project333/SpellEffects/KillingStar/KillingStarSheet.png`(+`KillingStar.meta`, `.png.meta`, 8프레임 `4096×512`, `512×512` 셀, `maxTextureSize: 4096`, Point/Uncompressed, 생성기 `Tools/Art/PixelStyle/Vfx/KillingStar/killing_star_vfx.py`), `Assets/Project333/Runtime/Presentation/Battle/KillingStarVfx.cs`(+`.meta`, 대상 유닛/마스터 셀 중앙 오버레이, 11fps 8컷 + 0.12s 페이드, `sortingOrder = 4908`, `HasCurrentVisibleTarget`·`Cancel` 정리).
  - 전투 연출 연결: `BattleBootstrapper.cs`(`PlayKillingStar`, `ConfigureKillingStarCast`, 로컬 플레이어·로컬 AI·온라인 `SpellCast` 공통 연결, 온라인 완료 추적 및 불필요 피격 반응 제외, `CancelActivePresentations` 취소 연동).
  - 테스트: `Assets/Project333/Tests/EditMode/KillingStarVfxTests.cs`(+`.meta`, 8프레임 리소스 로드·규격 및 `BattleBootstrapper` EffectId/Duration 라우팅 검증).
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `killing_star_vfx_editmode.xml`, `-nographics`): `KillingStarVfxTests` **2/2 PASS** (`UnityExit=0, failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 클라이언트 연출 전용 변경(서버 재배포 불필요, 기존 온라인 서버에서도 `SpellCast` 이벤트로 즉시 재생). 미검증: Play Mode / 실기기 천살성 시전 연출 육안 확인(예약 해제).

## 2026-11-28 — 덱 빌딩 전설 카드 제시 방사형 광선 + 글로우 VFX를 3장 모두에 적용 (AG-20261128-05)

- **요청**: 덱 빌딩 전설 카드 제시 시 회전하는 황금빛 방사형 광선 12줄 + 중앙 글로우가 중앙 카드 뒤에서만 퍼져 보이므로 제시되는 3장의 카드 모두에 적용.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Draft/DraftSceneEffectsController.cs`: 단일 `_openingBurstRoot`를 카드별 풀링 버스트 목록(`_openingBursts`)으로 확장하고 `PlayLegendaryOpeningBurst(RectTransform optionsRoot, IReadOnlyList<RectTransform> optionCardRects)` 오버로드 및 `ActiveLegendaryOpeningBurstCount` 프로퍼티를 추가. 각 카드의 `RectTransform` 중심을 매 프레임 추적해 3장 뒤쪽에 동일하게 12줄 방사형 광선(`38×320`) + 중앙 글로우(`460×520`)를 동기 재생.
  - `Assets/Project333/Runtime/Presentation/Draft/DraftOverlayPresenter.cs`: `ShowOffer`의 전설 오프닝 분기에서 제시되는 3장 옵션 버튼의 `RectTransform` 목록을 `PlayLegendaryOpeningBurst`에 전달.
  - `Assets/Project333/Tests/EditMode/DraftCardRarityAuraTests.cs`: 전설 오프닝 시 `ActiveLegendaryOpeningBurstCount == 3`, 각 버스트(`LegendaryOpeningBurst_0..2`)의 12줄 광선+글로우(13개 `Image`, 전부 비-Raycast) 및 종료 후 비활성화를 검증.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `draft_legendary_burst_editmode.xml`, `-nographics`): `DraftCardRarityAuraTests` **3/3 PASS** (`UnityExit=0, failed=0, skipped=0`), `git diff --check` **0 경고**.
  - 클라이언트 연출 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 덱 빌딩 전설 제시 화면 육안 확인(예약 해제).

## 2026-11-28 — 액티브 버튼 크기를 턴 종료 버튼(`EndTurnButton`)과 동일하게 조정 (AG-20261128-04)

- **요청**: 액티브 특수효과 소환물의 액티브 버튼이 너무 작아 턴 종료 버튼(`EndTurnButton`)과 버튼 이미지 크기를 동일하게 수정.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `internal RectTransform EndTurnButtonRect` 노출.
  - `Assets/Project333/Runtime/Presentation/Battle/BattlePlayerInputController.cs`: 기존 타일 내부 비율 스트레치(`0.2~0.8`, `0.12~0.4`) 대신 `EndTurnButton`의 실제 `RectTransform` 크기(`125×100`, `lossyScale` 비율 보정 포함, 미연결 시 기본 `125×100`)와 동일하게 설정하고, 라벨 폰트 크기(`12~28`, 내부 여백 `10×8`)를 조정.
  - `Assets/Project333/Tests/EditMode/BattlePlayerInputControllerTests.cs`: 실제 `Battle_VSlice.unity` 씬에서 액티브 버튼 크기가 `EndTurnButton`과 일치함을 검증.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `active_btn_size_editmode.xml`, `-nographics`): `BattlePlayerInputControllerTests` 액티브 버튼 4/4 **PASS** (`UnityExit=0, failed=0, skipped=0`), `git diff --check` **0 경고**.
  - 클라이언트 UI 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 화면 육안 확인(예약 해제).

## 2026-11-28 — 블루드래곤 턴 종료 일직선 아이스브레스 VFX 제작 및 연결 (AG-20261128-03)

- **요청**: 블루드래곤이 턴 종료 시 마주보는 상대방 전열·후열 소환물들을 향해 일직선으로 아이스브레스를 내뿜어 얼리는 VFX 제작 및 연결.
- **수정**:
  - VFX 리소스·연출: `Assets/Project333/Resources/Project333/Presentation/BlueDragon/BlueDragonIceBreathVfx.png`(+`.meta`, 6프레임 `5376×224`, `896×224` 셀, `maxTextureSize: 8192`, Point/Uncompressed, 생성기 `Tools/Art/PixelStyle/Vfx/BlueDragonIceBreath/blue_dragon_ice_breath_vfx.py`), `Assets/Project333/Runtime/Presentation/Battle/BlueDragonIceBreathVfx.cs`(+`.meta`, 블루드래곤 입 `MouthAnchor(0.90, 0.52)`에서 마주보는 상대 전열→후열을 일직선으로 관통·플레이어/AI 양방향 자동 회전·반전 및 블루드래곤 공격 모션 연동).
  - 서비스·서버·전투 연출 연결: `EndTurnService.cs`(`BlueDragonIceBreathEffectId = "blueDragonEndIceBreath"` 추가, 마주보는 상대 열에 실제 빙결된 소환물이 1기 이상일 때 `AreaSpellEffectEvents` 기록), `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`(턴 종료 영역 이벤트 emit 윈도우에 `BlueDragonIceBreathEffectId` 포함), `BattleBootstrapper.cs`(`PlayBlueDragonEndTurnIceBreath`, 로컬/온라인 턴 종료 시퀀스·종료 대기·취소 처리 연결).
  - 테스트: `Assets/Project333/Tests/EditMode/BlueDragonIceBreathVfxTests.cs`(+`.meta`, 6프레임 리소스 로드·규격 및 마주보는 상대 존재/빈 열 조건별 큐 기록 검증).
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `bluedragon_ice_breath_fix_editmode.xml`, `-nographics`): `BlueDragonIceBreathVfxTests` **3/3 PASS** (`UnityExit=0, failed=0, skipped=0`; 타일별 독립 Canvas 투영·빈 후열 폴백·`_root` 활성화 후 `LateUpdate` 배치 수정 및 미재배포/구버전 온라인 서버 `TurnEnded` 폴백 큐 합성·온라인 트래킹/가짜 피격 제외 보강 포함).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 블루드래곤 턴 종료 아이스브레스 위치·타이밍 육안 확인(구버전/운영 서버 접속 중에도 클라이언트 폴백으로 즉시 재생되도록 보강 완료, 예약 해제).

## 2026-11-28 — 신규 유닛 카드 `R-320` 추가, 6종 애니메이션 연결 및 수리 액티브 효과 구현 (AG-20261128-02)

- **요청(사용자 확정)**: 이름 `R-320`, CardId `R-320`, 과학문명 커먼 유닛(`기계(Robot)`), 전력 3, 근거리 물리 ATK 3 / HP 20 / 방어 0/0 / 이동 가능, 전력 소모 없음, 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1 → Lv.13 `7/29`), 드래프트 On·보상 On, `TempBuild/RepairRobotPixel`의 6종 애니메이션(`Idle` 4f/`Run` 4f/`Attack` 4f/`BeAttacked` 2f/`Death` 5f/`Repair` 6f) 연결 및 액티브(`1턴에 1번, 전력을 1 소모하고 같은 열의 기계 종족의 체력을 20 회복한다` — 발동 시 같은 열 기계 유닛 왼쪽으로 이동해 `Repair` 애니메이션 재생 후 복귀).
- **수정**:
  - 유닛 스프라이트·Animator·카드 에셋: `Assets/Unit/R-320/`(+`R-320.meta`, 6종 PNG+`.png.meta`[`Death`/`Repair` `maxTextureSize: 4096`]+`.anim`+`.anim.meta`, `R-320.controller` 6상태+`.meta`), `Assets/Project333/ScriptableObjects/StarterTen/Cards/R-320.asset`(+`.meta`), `StarterTenCardCatalog.asset`(101종), `BodyBounds.asset`(`R-320`·`unit:Assets/Unit/R-320` 각 25프레임 추가). 카드 일러스트(`CardArtwork/R-320.png`)는 아직 미등록.
  - 도메인·서비스·AI·서버: `Assets/Project333/Runtime/Domain/Cards/R320Rules.cs`(+`.meta`), `cards.json`(104종), `CardDatabaseValidator.cs`(`ValidateR320`), `ActiveEffectService.cs`(같은 열 반대 행 생존·효과 적용 가능 `UnitRace.Robot` 유닛 조건, 전력 1·골드 1:1 대체, HP 20 회복·팝업 및 `r320_repair` 큐 이벤트 기록), `AiActionGenerator.cs`(대상 기계 유닛이 피해 입은 경우에만 발동), `CombatLogFormatter.cs`, `BattleCombatLogEntryFormatter.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`(`ExecuteActiveEffectCommand`에서 `AreaSpellEffectTriggered`/`HealingApplied` 및 회복 전투 로그 emit).
  - 연출·입력: `TileTextView.cs`(`PlayRepairAnimation`, `GetRepairAnimationDurationSeconds`, `SetVisualFacingRightOverride`, `RestoreVisualLayout` 방향 복구), `BattleBootstrapper.cs`(`PlayR320RepairSequence` — 대상 기계 유닛 왼쪽 이동 → 우측 바라보며 `Repair` 재생 → 복귀, 로컬 플레이어·로컬 AI·온라인 공통), `BattlePlayerInputController.cs`(유닛 액티브 보유 시 이동/공격 선택·교환과 액티브 버튼 공존 처리).
  - 테스트·문서: `Assets/Project333/Tests/EditMode/R320Tests.cs`(+`.meta`), `CardUpgradeRulesTests.cs`, `UnitRaceTests.cs`(유닛 48/네이티브 47), `ExplosiveReactiveArmourRegistrationTests.cs`(104/101), `Server/Project333.AiChecks/ActiveEffectChecks.cs`(양쪽 좌석 서버 수리 검증 추가), `Server/Project333.AiChecks/Program.cs`(`--active-effects-only`/`--unit-races-only` 조기 분기), `docs/active_effects.md`, `docs/card_catalog.md`, `docs/unit_races.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --active-effects-only` / `--opening-gold-only` / `--unit-races-only` **전부 PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `-nographics`): `PowerPlantTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests`, `ExplosiveReactiveArmourRegistrationTests`(2건) **241/241 PASS** + `R320Tests` **5/5 PASS** (총 **246/246 PASS**, `failed=0, skipped=0`).
  - 신규 `.meta` 누락 0건, 수정 파일 기준 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 수리 이동·애니메이션 육안 확인, 카드 일러스트(`CardArtwork/R-320.png`) 추가, 운영 서버 재배포(신규 카드 및 서버 액티브 이벤트 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-28 — 신규 유닛 카드 `A-113`(화염포 옵티머스) 추가 및 관통/단일 화염포 VFX 2종 연결 (AG-20261128-01)

- **요청(사용자 확정)**: 이름 `A-113`, CardId `A-113`, 과학문명 커먼 유닛(`기계(Robot)`), 전력 5, 근거리 물리 ATK 40 / HP 30 / 방어 0/0 / 이동 가능, 특수효과 `관통, 전력소모:1`, 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1 → Lv.13 `44/39`), 드래프트 On·보상 On, 화염포 옵티머스 5종 애니메이션(`Idle` 4f/`Run` 4f/`Attack` 4f/`Death` 5f/`BeAttacked` 2f) 및 전열+후열 관통/단일 화염포 VFX 2종 연결.
- **수정**:
  - 유닛 스프라이트·Animator: `Assets/Unit/A-113/`(+`A-113.meta`, `Idle`/`Run`/`Attack`/`Death`/`BeAttacked` PNG+`.anim`+`.meta`, `A-113.controller`+`.meta`, 생성기 `Tools/Art/PixelStyle/Characters/FlameOptimus/flame_optimus_sprites.py`).
  - 화염포 VFX 리소스·연출: `Assets/Project333/Resources/Project333/Presentation/A-113/`(+`A-113.meta`, `FlameOptimusSingleVfx.png` 6f `3072×192`, `FlameOptimusPierceVfx.png` 6f `5376×224` `maxTextureSize: 8192`), `Assets/Project333/Runtime/Presentation/Battle/A113FlamethrowerVfx.cs`(+`.meta`), `BattleBootstrapper.cs`(`IsBreathCard`/`PlayBreathStrike`/`GetBreathContactPosition`/`CancelActivePresentations` 연결 — 전열+후열 모두 존재·비망각 시 관통 긴 화염포, 단일 대상 또는 반격 시 단일 화염포 재생).
  - 데이터·에셋·검증·문서: `cards.json`(103종), `Cards/A-113.asset`(+`.meta`, 기존 `CardArtwork/A-113.png` 사용), `StarterTenCardCatalog.asset`(100종), `BodyBounds.asset`(`A-113`·`unit:Assets/Unit/A-113` 19프레임씩 추가), `CardDatabaseValidator.cs`(`ValidateA113`), `docs/card_catalog.md`, `docs/unit_races.md`.
  - 테스트: `A113CardAndVfxTests.cs`(+`.meta`), `CardUpgradeRulesTests.cs`, `UnitRaceTests.cs`(유닛 47/네이티브 46), `ExplosiveReactiveArmourRegistrationTests.cs`(103/100).
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `-nographics`): `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests` **220/220 PASS** + `A113CardAndVfxTests` 리플렉션 필드명 수정 후 **3/3 PASS** (총 **223/223 PASS**, `failed=0, skipped=0`).
  - `git diff --check` **0 경고**, 신규 `.meta` 파일 누락 0건.
  - 미검증: Play Mode / 실기기 전투 화면 육안 확인 및 운영 서버 재배포(신규 카드 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-27 — `용사`(`Hero`) 전용 화려한 성검 검기 VFX 연결 (AG-20261127-07)

- **요청**: 공통 하얀색 검기를 업그레이드한 용사 전용 하얀색·노란색 화려한 검기 VFX(`TempBuild/HeroHolySlashVfx/HeroHolySlashSheet.png`, 6프레임 `3072×512`)를 `용사`(`Hero`) 공격 시 적용.
- **수정**:
  - 리소스 등록: `Assets/Project333/Resources/Project333/Presentation/Hero/HeroHolySlashSheet.png`(+ `Hero.meta`, `.png.meta`, Point 필터·비압축·`maxTextureSize: 4096`).
  - `Assets/Project333/Runtime/Presentation/Battle/SangunClawSlashVfx.cs`: `HeroHolySlashSheetResourcePath = "Project333/Presentation/Hero/HeroHolySlashSheet"`, `HeroHolySlashDurationSeconds = 0.38f`, `HeroHolySlashBaseSize = 132f` 추가.
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `TryPlayClawSlashVfx`에 `cardId == HeroRules.CardId` 분기 연결(일반 공격·반격·로컬/온라인 전투 공통, 공격 방향 자동 좌우 반전·타일 고정 크기).
  - `Assets/Project333/Tests/EditMode/HeroTests.cs`: `HeroHolySlashVfx_LoadsSixSquareFramesAndDedicatedRouting` 회귀 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `hero_holy_slash_vfx_editmode.xml`, `-nographics`): `HeroTests.HeroHolySlashVfx_LoadsSixSquareFramesAndDedicatedRouting` + `SangunTests` **3/3 PASS** (`ExitCode=0, failed=0, skipped=0`).
  - `git diff --check` **0 경고**, 신규 `.meta` 2건 확인.
  - 클라이언트 연출 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 전투 화면 육안 확인(예약 해제).

## 2026-11-27 — `용사`(`Hero`) 드래프트·보상 공개 및 보드 애니메이션·카드 에셋 연결 (AG-20261127-08)

- **요청**: `CardArtwork/Hero.png` 추가 후 `용사`(`Hero`)를 드래프트 및 랜덤 보상에 공개하고, `TempBuild/HolySwordHeroPixel`의 5종 스프라이트(`Idle`, `Run`, `Attack`, `BeAttacked`, `Death`)를 용사 카드에 연결.
- **수정**:
  - 보드 스프라이트·애니메이션·Animator: `Assets/Unit/Hero/`(+`Hero.meta`)에 5종 시트(`Idle` 4컷, `Run` 4컷, `Attack` 4컷, `BeAttacked` 3컷, `Death` 5컷·`maxTextureSize: 4096`) + Point/Uncompressed 512×512 슬라이스 `.meta`, 12fps `.anim` 5종(+`.meta`, Idle/Run 루프), `Hero.controller`(+`.meta`) 생성.
  - 카드 일러스트·에셋·카탈로그: `Assets/Project333/Resources/Project333/CardArtwork/Hero.png.meta`(Sprite Single) 생성, `Assets/Project333/ScriptableObjects/StarterTen/Cards/Hero.asset`(+`.meta`, `Idle_0` + `Hero.controller` 연결) 생성 및 `StarterTenCardCatalog.asset` 99번째 카드로 등록.
  - 데이터·검증·테스트·문서: `cards.json`(`includeInDraft: true`, `includeInRewards: true`), `CardDatabaseValidator.cs`, `CardDatabaseValidatorTests.cs`, `HeroTests.cs`(에셋·카탈로그·일러스트·Animator 5상태 검증 추가), `UnitRaceTests.cs`(네이티브 유닛 45), `ExplosiveReactiveArmourRegistrationTests.cs`(카탈로그 99), `docs/card_catalog.md`, `docs/card_details.md`.
- **검증**:
  - `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `hero_release_editmode.xml`): `HeroTests`, `CardDatabaseValidatorTests`, `UnitRaceTests`, `ExplosiveReactiveArmourRegistrationTests`(2건) **161/161 PASS** (`failed=0, skipped=0`), `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 소환·전투 애니메이션 확인 및 운영 서버 재배포(드래프트·보상 풀 변경이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-27 — `용사`(`Hero`) 스펙 변경 (중립 · 레전더리 · 골드 3) (AG-20261127-07)

- **요청**: `용사`(`Hero`) 카드의 소속을 판타지 → 중립, 비용을 마나 3 → 골드 3, 희귀도를 유니크 → 레전더리로 수정(드래프트/보상 Off·능력치·효과·강화는 유지).
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `Hero` `affiliation: "Neutral"`, `rarity: "Legendary"`, `cost: { "gold": 3 }`.
  - `Assets/Project333/Runtime/Domain/Cards/HeroRules.cs`: `ManaCost` → `GoldCost = 3`.
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Assets/Project333/Tests/EditMode/CardDatabaseValidatorTests.cs`, `Assets/Project333/Tests/EditMode/HeroTests.cs`: 중립·레전더리·골드 3 검증 및 소환 자원 갱신.
  - `docs/battle_rules.md`, `docs/card_catalog.md`(판타지 → 중립 표 이동), `docs/card_details.md`: 스펙 동기화.
- **검증**:
  - `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `hero_spec_editmode.xml`): `HeroTests` + `CardDatabaseValidatorTests` **101/101 PASS** (`failed=0, skipped=0`), `git diff --check` **0 경고**.
  - 미검증: 운영 서버 재배포(카드 데이터 변경이며 현재 드래프트·보상 Off 상태 유지).

## 2026-11-27 — 주먹 공격 유닛 4종(`소림 1대제자`·`아미 1대제자`·`A-111`·`Skeleton`) 공통 주먹 타격 VFX 연결 (AG-20261127-06)

- **요청**: 사용자가 첫 프레임을 추가해 7프레임(`3584×512`)으로 수정한 `TempBuild/CommonFistImpactVfx/CommonFistImpactSheet.png`를 소림 1대제자(`Shaolin_1st_Disciple`), 아미 1대제자(`Emei_1st_Disciple`), `A-111`, `Skeleton` 공격 시 공통 타격 VFX로 연결.
- **수정**:
  - 리소스 등록: `Assets/Project333/Resources/Project333/Presentation/Common/CommonFistImpactSheet.png`(+`.meta`, Point 필터·비압축·`maxTextureSize: 4096`, `3584×512` 7프레임).
  - `Assets/Project333/Runtime/Presentation/Battle/SangunClawSlashVfx.cs`: `CommonFistImpactSheetResourcePath`, `CommonFistImpactFrameCount = 7`, `CommonFistImpactDurationSeconds = 0.42f`, `CommonFistImpactBaseSize = 118f`, `UsesCommonFistImpactVfx(cardId)`(`Shaolin_1st_Disciple`, `Emei_1st_Disciple`, `A-111`, `Skeleton`) 추가 및 기존 `UsesWhiteDiagonalSlashVfx`에서 `"Skeleton"` 제외.
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `TryPlayClawSlashVfx`에 `UsesCommonFistImpactVfx` 분기 연결(일반 공격·반격·온라인/로컬 경로 공통, 공격 방향 자동 좌우 반전·타일 고정 크기).
  - `Assets/Project333/Tests/EditMode/SangunTests.cs`: `CommonFistImpactSheet` 7프레임 로드(`3584×512`), 4종 매칭 및 `Skeleton`의 기존 대각선 검흔 제외 회귀 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `common_fist_vfx_editmode.xml`, `-nographics`): `SangunTests`, `CerberusBiteVfxTests`, `A112CardAndVfxTests` **6/6 PASS** (`ExitCode=0, failed=0, skipped=0`).
  - `git diff --check` **0 경고**, 신규 `.meta` 확인.
  - 클라이언트 연출 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 전투 화면 육안 확인(예약 해제).

## 2026-11-27 — `플라즈마 쉴드`(`PlasmaShield`) VFX 타일 하단 정렬 수정 (AG-20261127-06)

- **요청**: 플라즈마 보호막 VFX가 너무 높은 위치에서 재생되는 문제를 타일 하단과 보호막 하단이 맞닿도록 수정.
- **원인**: `PlasmaShieldVfx.UpdateLayout`이 타일 사각형 하단이 아닌 소환물 비주얼 기준(`GetVisualNormalizedWorldPosition(0.5, 1/32)`, 타일 대비 +40 Y 오프셋 적용)에 `pivot (0.5, 0)`을 배치해 보호막이 위로 떠 있었음. 실제 `Formation.png` 8프레임의 하단 투명 여백은 0~1px.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/PlasmaShieldVfx.cs`: `GetTileBottomCenterWorldPosition(TileTextView)`를 추가해 타일 사각형(`GetTileImageRectTransform()` → `ActiveEffectButtonAnchor` → `RectTransform`)의 하단 중앙 `(rect.center.x, rect.yMin)`에 보호막 하단(`pivot (0.5, 0)`)을 정확히 맞닿게 배치(고정 크기 `512×512` 및 스케일 독립성 유지).
  - `Assets/Project333/Tests/EditMode/PlasmaShieldPresentationTests.cs`: 타일 하단 정렬 단위 테스트(`TileBottomAnchorAlignsShieldBottomWithTileBottomEdge`) 추가 및 PlayMode 앵커 기댓값 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `plasma_shield_bottom_editmode.xml`): `PlasmaShieldNativeAssetTests` + `PlasmaShieldPresentationTests` EditMode 4건 **10/10 PASS** (`failed=0, skipped=0`), `git diff --check` **0 경고**.
  - 클라이언트 연출 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 화면 육안 확인.

## 2026-11-27 — `화산파 장로`(`HuashanElder`) 비용 기 5 → 기 6 변경 (AG-20261127-05)

- **요청**: `화산파 장로`(`HuashanElder`) 카드 비용을 기 5에서 기 6으로 수정.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `HuashanElder` `cost.qi` `5 → 6`.
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/HuashanElder.asset`: `_cost._qi` `5 → 6`.
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Assets/Project333/Tests/EditMode/CardDatabaseValidatorTests.cs`: 기대 비용 기 6 갱신.
  - `docs/battle_rules.md`, `docs/card_catalog.md`, `docs/card_details.md`, `docs/antigravity_handoff.md`: 비용 표기 기 6 동기화.
- **검증**:
  - `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `huashan_elder_qi6_editmode.xml`): `CardDatabaseValidatorTests` **84/84 PASS** (`failed=0, skipped=0`), `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(카드 데이터 변경이므로 온라인 반영 시 서버·클라이언트 동시 반영 필요).

## 2026-11-27 — `백린 수류탄`(`WhitePhosphorusGrenade`) 지속 효과 타일 작은 불꽃 루프 VFX 추가 (AG-20261127-04)

- **요청**: 백린 수류탄 효과가 남아 있는 타일을 한눈에 알 수 있도록 해당 타일에 작은 불꽃 애니메이션을 적용.
- **수정**:
  - 픽셀 아트 생성기·시트: `Tools/Art/PixelStyle/Vfx/WhitePhosphorusGrenade/white_phosphorus_tile_flame_vfx.py` 및 `Assets/Project333/Resources/Project333/Presentation/WhitePhosphorusGrenade/WhitePhosphorusTileFlameSheet.png`(+`.meta`, Point/Uncompressed, `3072×512`, 6프레임 512×512 심리스 루프, ENDESGA 64 8색, `after333_pixel_style.py check --vfx` PASS). 타일 중앙(유닛·건물 자리)을 비우고 네 모서리·앞쪽 가장자리에 작은 백린 불꽃과 흰 연기·불티 배치.
  - 런타임 연출·보드 연결: `Assets/Project333/Runtime/Presentation/Battle/WhitePhosphorusTileFlameVfx.cs`(+`.meta`, 10fps 루프, 타일별 프레임 오프셋, `sortingOrder = 242`로 타일 위·소환물 아래 비차단 표시, 페이드 인/아웃·중첩 농도·턴 종료 발동 펄스 지원) 및 `BoardPresenter.cs` 연동(로컬·온라인·재접속 모두 `BattleState.PersistentEffects` 기준으로 자동 동기화).
  - 테스트: `Assets/Project333/Tests/EditMode/WhitePhosphorusGrenadeTests.cs`에 시트·6프레임 규격 및 `WhitePhosphorusTileFlameVfx.CountAt` 2×2 범위·중첩·10턴 만료 검증 추가.
- **검증**:
  - `py Tools/Art/PixelStyle/after333_pixel_style.py check --vfx`: **PASS** (6 frames, 8 colors) 및 `preview.png` 시각 확인.
  - 격리 Unity EditMode(`C:\After333Validation`, `wp_tile_flame_editmode.xml`): `WhitePhosphorusGrenadeTests` **3/3 PASS** (`failed=0, skipped=0`), 신규 `.meta` 2건 확인, `git diff --check` **0 경고**.
  - 클라이언트 연출 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 육안 확인(예약 해제).

## 2026-11-27 — `A-112` 소환물 애니메이션을 광선검 옵티머스 5종 스프라이트로 교체 (AG-20261127-05)

- **요청**: 새 `A-111`(120% 크기)과 동일한 옵티머스 SD 본체에 오른팔(스프라이트 상 왼쪽 팔) 끝에서 시안 플라즈마 광선검이 전개되는 5종 애니메이션(`TempBuild/A112Pixel/`, 생성기 `Tools/Art/PixelStyle/Characters/A112/a112_sprites.py`)을 `A-112` 카드에 적용.
- **수정**:
  - `Assets/Unit/A-112/{Idle,Run,Attack,Death,BeAttacked}.png`: `TempBuild/A112Pixel/` 5종 시트 반영(`Idle` 2f `1024×512`, `Run` 4f `2048×512`, `Attack` 4f `2048×512`, `Death` 5f `2560×512`, `BeAttacked` 2f `1024×512`).
  - `Assets/Unit/A-112/{Idle,Run,Attack,Death,BeAttacked}.png.meta`: 기존 GUID 및 `internalID` 보존, 컷 수에 맞춰 `spriteSheet`·`nameFileIdTable` 정리(`Attack_3` 신규 슬라이스 `internalID: 100039615` 추가, `Death` `maxTextureSize: 4096` 유지).
  - `Assets/Unit/A-112/{Idle,Run,Attack,Death}.anim`: 12fps 기준 새 컷 수(`Idle` 2f/Loop, `Run` 4f/Loop, `Attack` 4f, `Death` 5f)로 갱신(`A-112.controller`, `BeAttacked.anim`, `Cards/A-112.asset` GUID/참조 보존).
  - `Assets/Project333/Resources/Project333/StatusEffects/BodyBounds.asset`: `A-112` 및 `unit:Assets/Unit/A-112` 항목을 새 17프레임 실제 알파 경계로 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `a112_optimus_editmode.xml`, `-nographics`): `Assets/Unit/A-112/*` 및 `BodyBounds.asset` 임포트 오류 0건, `CardDefinitionAssetTests`·`StunFreezeStatusEffectTests` **73/73 PASS** (`ExitCode=0, failed=0, skipped=0`).
  - `git diff --check -- Assets/Unit/A-112 Assets/Project333/Resources/Project333/StatusEffects/BodyBounds.asset` **0 경고**, `.meta` 누락 0건.
  - 클라이언트 그래픽 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 전투 화면 육안 확인(예약 해제).

## 2026-11-27 — `A-111` 소환물 애니메이션을 사용자 120% 확대 옵티머스 5종 스프라이트로 교체 (AG-20261127-04)

- **요청**: 테슬라 옵티머스 모티브 12px SD 치비 캐릭터 시안(`TempBuild/OptimusPixel/`)을 사용자가 120%로 확대한 5종 스프라이트(`Idle`, `Run`, `Attack`, `Death`, `BeAttacked`)를 `A-111` 카드에 적용.
- **수정**:
  - `Assets/Unit/A-111/{Idle,Run,Attack,Death,BeAttacked}.png`: 사용자 120% 확대본(`TempBuild/OptimusPixel/`) 그대로 복사 적용(`Idle` 2f `1024×512`, `Run` 4f `2048×512`, `Attack` 4f `2048×512`, `Death` 5f `2560×512`, `BeAttacked` 2f `1024×512`).
  - `Assets/Unit/A-111/Disabled.png`: 방전(`Drained`) 시 구 A-111로 되돌아가지 않도록 사용자 확대 `Death.png` 1번 프레임(무릎 꿇은 전원 차단 포즈)을 어둡게 톤 다운한 2프레임(`1024×512`) 시트로 동기화.
  - `Assets/Unit/A-111/{Idle,Run,Attack,Death,BeAttacked}.png.meta`: 기존 GUID 및 `internalID`를 그대로 보존하면서 컷 수에 맞춰 `spriteSheet`·`nameFileIdTable`을 정리(`Death.png.meta` `maxTextureSize: 4096` 상향, `BeAttacked_1` `x: 508 → 512` 정렬).
  - `Assets/Unit/A-111/{Idle,Run,Attack,Death}.anim`: 12fps 기준 새 컷 수(`Idle` 2f/Loop, `Run` 4f/Loop, `Attack` 4f, `Death` 5f)로 갱신(`A-111.controller`, `Drained.anim`, `BeAttacked.anim`, `Cards/A-111.asset` GUID/참조 보존).
  - `Assets/Project333/Resources/Project333/StatusEffects/BodyBounds.asset`: `A-111` 및 `unit:Assets/Unit/A-111` 항목을 새 19프레임 실제 알파 경계로 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `a111_optimus_editmode.xml`, `-nographics`): `Assets/Unit/A-111/*` 및 `BodyBounds.asset` 임포트 오류 0건, `CardDefinitionAssetTests` **23/23 PASS**, `StunFreezeStatusEffectTests` **50/50 PASS**(총 **73/73 PASS**, `failed=0, skipped=0`; 함께 실행한 `DrainedStatusVfxAssetTests`/`ReleasedCardVisualTests`의 4건 실패는 기존 무관 레거시 단언).
  - `git diff --check -- Assets/Unit/A-111 Assets/Project333/Resources/Project333/StatusEffects/BodyBounds.asset` **0 경고**, `.meta` 누락 0건.
  - 클라이언트 그래픽 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 전투 화면 육안 확인(예약 해제).

## 2026-11-27 — `랜덤 머신`(`RandomMachine`) 당첨 애니메이션 비차단(턴 시작 즉시 진행) 변경 (AG-20261127-03)

- **요청**: 내 턴 시작 시 랜덤 머신 당첨 애니메이션이 끝날 때까지 기다리지 않고 바로 내 턴이 시작되도록 변경.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `EstimateImpactAnimationDuration`에서 `RandomMachineRules.IsOutcomeToken` 차단 대기 시간을 `0f`로 반환해 온라인 `StateView` 지연을 제거하고, `PlaySpellEffectAnimationSequence`에서 `PlayRandomMachineWinNonBlocking`으로 당첨 클립을 즉시 재생한 뒤 백그라운드 코루틴(`RestoreRandomMachineViewIdleAfterDelay`)이 클립 종료 시 동일 `VisualRuntimeId`·미사망 상태일 때만 `Idle`로 복귀하도록 변경.
  - `Assets/Project333/Tests/EditMode/RandomMachineTests.cs`: `EstimateImpactAnimationDuration`이 `0f`를 반환하는 회귀 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `random_machine_nonblocking_editmode.xml`): `RandomMachineTests` **10/10 PASS** (`failed=0, skipped=0`), `git diff --check` **0 경고**.
  - 클라이언트 연출 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 육안 확인(예약 해제).

## 2026-11-27 — `알라의 요술봉`(`RPG`) RPG-7 발사·직선 비행·폭발 VFX 연결 (AG-20261127-02)

- **요청**: `알라의 요술봉`(`RPG`) 카드 사용 시 화면 중앙 X · 사용 대상과 같은 Y축에 대상 방향으로 총구를 향한 RPG-7이 나타나 일직선으로 로켓을 발사·비행하고 대상 타일에서 폭발하는 VFX 연결.
- **수정**:
  - 리소스 시트 설치: `Assets/Project333/Resources/Project333/Presentation/Rpg/` (`RpgLauncherSheet.png` `4096×512` 4컷, `RpgRocketSheet.png` `2048×512` 4컷, `RpgExplosionSheet.png` `4096×512` 8컷 + Point/Uncompressed `.meta` + `Rpg.meta`).
  - 연출 컴포넌트: `Assets/Project333/Runtime/Presentation/Battle/RpgLauncherVfx.cs`(+`.meta`) — 화면 중앙 X · 대상 타일 Y축에 대상 방향(`+1`/`-1`)으로 RPG-7 출현(`L0`, `0.24초`) → 발사(`L1`~`L3`) 및 로켓 직선 수평 비행(`R0`~`R3`, `0.32초`, 탄두 정렬 오프셋 `+31/64`) → 착탄 폭발(`E0`~`E7`, `0.57초`), 멀티 캔버스 투영 및 취소/비활성화 정리 포함.
  - 전투 연결: `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs` — 로컬 플레이어·로컬 AI·온라인 `SpellCast` 모두 `ResolveDamageSpellEffectId("RPG") → "rpg"` 경로로 연결, 착탄 시점(`ImpactDelaySeconds`)에 맞춰 지연 HP 갱신·피해 팝업·피격/사망 연출 동시 시작 및 폭발 잔여 시간 대기·취소 정리 추가.
  - 테스트: `Assets/Project333/Tests/EditMode/RpgLauncherPresentationTests.cs`(+`.meta`) — 시트 규격/슬라이스, 좌·우 대상별 화면 중앙 출현·대상 Y축 정렬·직선 비행·착탄 폭발, `BattleBootstrapper` 온라인/효과 ID/지속시간 연결 검증.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `rpg_vfx_editmode.xml`, `-nographics`): `RpgLauncherPresentationTests`, `EmpPresentationTests` **6/6 PASS** (`failed=0, skipped=0`), `git diff --check` **0 경고**, 신규 `.meta` 누락 0건.
  - 클라이언트 연출 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 화면 육안 확인(예약 해제).

## 2026-11-27 — 신규 트랩 카드 `트랩-진법`(`IllusionArray`) 추가 (AG-20261127-02)

- **요청(사용자 확정)**: 이름 `트랩-진법`, CardId `IllusionArray`, 무림 언커먼 트랩 마법(`TrapSpell`), 설치 무료·발동 비용 기 4(부족분 전투 골드 1:1 대체), 특수효과 `트랩:상대 유닛이 공격 시 그 공격을 취소시키고 무작위 상대방 소환물을 공격하게 한다.`, 강화 불가, 드래프트 On·랜덤 보상 Off, 사용 대상 없음, 중첩 불가(동일 CardId 동시 1장), 상대 근거리 유닛이 상대의 다른 근거리 유닛을 공격하면 반격 발생.
- **수정**:
  - 도메인·서비스·AI: `TrapTriggerType.EnemyUnitAttacksOccupant`(6), `TrapEffectType.RedirectAttackToRandomEnemyOccupant`(6), `BattleAttackResolution.WasRedirectedByTrap`, `IllusionArrayCardRules.cs`(+`.meta`), `TrapService.cs`(`TrapAttackResolution` + 공격자 전장 유효 후보 무작위 리다이렉트), `AttackService.cs`(리다이렉트 후 `ResolveCombat` 정상 수행으로 근거리 반격·연타·관통·쉴더·은신 치명타·마스터 패배 일관 처리), `AiPositionEvaluator.cs`.
  - 서버·연출·로그·툴팁: `Project333.PvpServer.csproj`(`IllusionArrayCardRules.cs` 링크), `BattleSession.Traps.cs`(`TrapTriggered` 이벤트를 `AttackStarted` 앞에 삽입해 온라인 공격·반격 애니메이션 그룹 유지 및 트랩 프리뷰 처리), `BattleBootstrapper.cs`(로컬 공격 리다이렉트 시 실제 대상·반격·트랩 공개 연출 연동), `BattleCombatLogEntryFormatter.cs`, `OccupantStatusTooltipCatalog.cs`, `TutorialCombatLogRecorder.cs`.
  - 데이터·검증·카탈로그·문서: `cards.json`(102종, 트랩 7종), `CardDatabaseValidator.cs`, `ScriptableObjects/StarterTen/IllusionArray.asset`(+`.meta`), `StarterTenCardCatalog.asset`(98종), `docs/battle_rules.md`, `docs/card_catalog.md`, `docs/card_details.md`, `docs/antigravity_handoff.md`.
  - 테스트: `IllusionArrayTests.cs`(+`.meta`), `CardUpgradeRulesTests.cs`(강화 불가 목록), `ExplosiveReactiveArmourRegistrationTests.cs`(102/98/7).
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `-nographics`): 8개 픽스처(`IllusionArrayTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`, `MirrorTrapCombatTests`, `ReboundingQiTests`, `TrapCombatLogTests`, `HuanShuTests`) 268/269 통과(마스터 음수 HP `-5` 테스트 단언 1건 수정) 후 `IllusionArrayTests` 재실행 **22/22 PASS** (총 **269/269 PASS**, `failed=0, skipped=0`).
  - 신규 `.meta` 3건 확인 및 `git diff --check` **0 경고**.
  - 미검증: Play Mode / 실기기 연출 확인, 카드 일러스트(`CardArtwork/IllusionArray.png`) 미등록 상태, 운영 서버 재배포(신규 트랩 카드·서버 전투 로직 추가이므로 온라인 적용 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-27 — 신규 카드 `무림맹 총군사`(`MurimGrandStrategist`) 및 제갈공명 스프라이트·중첩 공격력+20 오라 추가 (AG-20261127-01)

- **요청(사용자 확정)**: 이름 `무림맹 총군사`, CardId `MurimGrandStrategist`, 무림 레어 유닛(인간), 기 7, 근거리 물리 ATK 3 / HP 20 / 방어 0/0 / 이동 가능, 효과 `내 유닛들의 공격력+20`(아군 전장 모든 유닛·자기 자신 포함 출처별 중첩 버프, 마스터·건물·적 제외), 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1), 드래프트 On·랜덤 보상 On, 제갈공명 모티브 스프라이트 반영.
- **수정**:
  - 유닛 스프라이트·Animator: `Assets/Unit/MurimGrandStrategist/`(`Idle`/`Run`/`Attack`/`BeAttacked`/`Death` PNG+`.anim`+`.meta`, `MurimGrandStrategist.controller`+`.meta`, 생성기 `Tools/Art/PixelStyle/Characters/ZhugeLiang/zhuge_liang_sprites.py`).
  - 도메인·툴팁·검증: `MurimGrandStrategistRules.cs`(+`.meta`), `BoardState.cs`(`RefreshOrcChieftainAuras` / `Remove`에 중첩 오라 동기화 연결), `OccupantState.cs`(`ReconcileMurimGrandStrategistAuras` 및 망각 처리), `OccupantStatusTooltipCatalog.cs`(`무림맹 총군사 ×N` 중첩 툴팁), `CardDatabaseValidator.cs`(`ValidateMurimGrandStrategist`).
  - 카드 데이터·카탈로그·문서: `cards.json`(101종), `ScriptableObjects/StarterTen/Cards/MurimGrandStrategist.asset`(+`.meta`), `StarterTenCardCatalog.asset`(97종), `docs/card_catalog.md`, `docs/card_details.md`, `docs/unit_races.md`.
  - 테스트: `MurimGrandStrategistTests.cs`(+`.meta`), `CardUpgradeRulesTests.cs`, `UnitRaceTests.cs`(유닛 46 / 네이티브 유닛 44), `ExplosiveReactiveArmourRegistrationTests.cs`(101/97).
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `mgs_editmode.xml`, `-nographics`): `MurimGrandStrategistTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests` **222/222 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고** 및 신규 `.meta` 파일 생성 확인.
  - 미검증: Play Mode / 실기기 확인, 카드 일러스트(`CardArtwork/MurimGrandStrategist.png`) 미등록 상태, 운영 서버 재배포(신규 카드·도메인 규칙 추가이므로 운영 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-26 — 신규 카드 `무형지독`(`FormlessPoision`) 추가 (AG-20261126-15)

- **요청(사용자 확정)**: 이름 `무형지독`, CardId `FormlessPoision`, 무림 유니크 마법(`ScriptedSpell`), 기 7, 선택한 단일 유닛(아군·상대, 마스터·건물·봉인·적 은신 제외)을 즉시 파괴(HP 0/직접 파괴), 강화 불가, 드래프트 On·랜덤 보상 Off.
- **수정**:
  - 도메인·서비스·AI·입력: `FormlessPoisionRules.cs`(+`.meta`), `SpellCardUseRules.RequiresBoardTarget`, `SpellService.CastScriptedSpell`(`OccupantDestructionService.DestroyOccupant`로 방어·불굴·무적 무시 즉시 파괴 및 부활/유산 처리), `AiActionGenerator`, `BattlePlayerInputController`(대상 하이라이트).
  - 데이터·검증·카탈로그: `cards.json`(100종), `CardDatabaseValidator.cs`(`SupportedScriptedEffectIds` + `FormlessPoision` 검증), `ScriptableObjects/StarterTen/Cards/FormlessPoision.asset`(+`.meta`, 기존 `CardArtwork/FormlessPoision.png` 연결), `StarterTenCardCatalog.asset`(96종).
  - 테스트·문서: `FormlessPoisionTests.cs`(+`.meta`), `CardUpgradeRulesTests.cs`(강화 불가 목록), `ExplosiveReactiveArmourRegistrationTests.cs`(100/96), `docs/battle_rules.md`, `docs/card_catalog.md`, `docs/card_details.md`, `docs/antigravity_handoff.md`.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `formless_poision_editmode.xml`): `FormlessPoisionTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests` **181/181 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고** 및 신규 `.meta` 3건 확인. 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(신규 카드·서버 로직 추가이므로 운영 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-26 — 엘프 장궁수·엘프 장로 화살 VFX 크기 70% 축소 (AG-20261126-14)

- **요청**: 엘프 장궁수와 엘프 장로 공격 화살 VFX 크기를 현재의 70% 크기로 축소.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/ElfArrowVfx.cs`: `ScoutArrowBaseWidth`를 `96f → 67.2f`, `ElderArrowBaseWidth`를 `104f → 72.8f`로 조정(높이도 원본 종횡비에 비례해 함께 70% 축소, 타일 기준 고정 크기 유지).
  - `Assets/Project333/Tests/EditMode/ElfArrowVfxTests.cs`: 조정된 기준 폭(`67.2f`, `72.8f`) 검증 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `elf_arrow_70pct_editmode.xml`): `ElfArrowVfxTests` **3/3 PASS** (`failed=0, skipped=0`), `git diff --check` **0 경고**.
  - 클라이언트 연출 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 화면 육안 확인(예약 해제).

## 2026-11-26 — `장갑차`(`ArmoredVehicle`) 기본 체력 35 → 25 변경 (AG-20261126-13)

- **요청**: `장갑차`(`ArmoredVehicle`)의 기본 HP를 35에서 25로 변경(표준 강화 Lv.13 최종 `19 / 34`).
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/ArmoredVehicleRules.cs`: `BaseHealth`를 `35 → 25`로 변경.
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `ArmoredVehicle`의 `health`를 `35 → 25`로 변경.
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/ArmoredVehicle.asset`: `_health`를 `35 → 25`로 변경.
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Assets/Project333/Tests/EditMode/ArmoredVehicleTests.cs`: 기대 HP `25` 갱신.
  - `docs/battle_rules.md`, `docs/card_catalog.md`, `docs/card_details.md`, `docs/card_authoring_checklist.md`, `docs/antigravity_handoff.md`: HP `25`(Lv.13 `34`) 동기화.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `armored_vehicle_hp25_editmode.xml`): `ArmoredVehicleTests`, `CardDatabaseValidatorTests` **85/85 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(카드 데이터 변경이므로 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-26 — `랜덤 머신`(`RandomMachine`) 턴 시작 시 `BeAttacked` 오재생 수정 (AG-20261126-12)

- **문제**: `랜덤 머신` 소환 후 내 턴 시작 시 당첨 자원에 맞는 `Win_Mana`/`Win_Qi`/`Win_Power` 대신 `BeAttacked` 피격 애니메이션이 재생됨.
- **원인**:
  1. 온라인 경로(`BattleBootstrapper.BuildOnlineImpactAnimationRequest`): `Impacts.Count == 0`이고 `TargetCoord != null`인 `AreaSpellEffectTriggered` 이벤트에 대해 `!RandomMachineRules.IsOutcomeToken(request.SpellEffectId)` 예외가 빠져 있어, 랜덤 머신 타일에 가짜 `tookDamage: true` 임팩트가 합성되어 `PlayBeAttackedAnimation()`이 호출됨.
  2. 로컬 경로(`BattleBootstrapper.BuildImpactAnimationRequest`): `PhaseType.TurnStart`의 `AreaSpellEvents` 분기 조건에 `RandomMachineRules.IsOutcomeToken(e.EffectId)`가 누락되어 `BuildAreaSpellSteps`가 실행되지 않음.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: 온라인 가짜 피해 임팩트 합성 예외에 `!RandomMachineRules.IsOutcomeToken(request.SpellEffectId)` 추가, 로컬 `TurnStart` 영역 스텝 조건에 `RandomMachineRules.IsOutcomeToken(e.EffectId)` 추가.
  - `Assets/Project333/Tests/EditMode/RandomMachineTests.cs`: `random_machine:mana|qi|power` 온라인 이벤트에 대해 `SpellEffectId`/`SpellEffectTargets` 설정 및 `Impacts.Count == 0`(`BeAttacked` 미호출) 회귀 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `random_machine_win_anim_editmode.xml`): `RandomMachineTests` **10/10 PASS** (`failed=0, skipped=0`), `git diff --check` **0 경고**.
  - 클라이언트 전용 수정(서버 재배포 불필요). 미검증: Play Mode / 실기기 턴 시작 연출 육안 확인(예약 해제).

## 2026-11-26 — `A413` → `A-413` 잔여 에셋·경로 정리 및 DB 마이그레이션 `0026_a413_card_id.sql` 추가 (AG-20261126-11)

- **배경**: 사용자가 `Assets/Unit/A413` → `Assets/Unit/A-413` 및 `A413.asset` → `A-413.asset` 이름 변경 후, 덱 빌딩 진입 시 `Server draft card 'A413' is missing from the current catalog.` 오류 발생.
- **원인**:
  1. 연결된 서버의 `Data/cards.json` 또는 PostgreSQL DB(진행 중 드래프트 오퍼·픽·보유 카드·덱)에 변경 전 `'A413'` ID가 남아 있어 서버가 `'A413'`을 내려줬고, 클라이언트는 `'A-413'`만 보유해 불일치 발생.
  2. 클라이언트 내 잔여 `A413` 경로/파일(`A413.controller`, `Resources/Project333/Units/A413`, `BodyBounds.asset` 중복 `VisualKey: A413` 17건, `A413PresentationAssets.cs`, `A413Tests.cs`, `UnitAttackSoundTimingTests.cs`) 미정리.
- **수정**:
  - `Assets/Unit/A-413/A-413.controller`(+`.meta`, GUID `56e64e45c3f64c63ae2d5b16a02e22bf` 보존, `m_Name: A-413`), `Assets/Project333/Resources/Project333/Units/A-413/`(+`.meta`): 파일/폴더명 `A-413` 통일.
  - `Assets/Project333/Runtime/Presentation/Battle/A413PresentationAssets.cs`, `Assets/Project333/Tests/EditMode/A413Tests.cs`, `UnitAttackSoundTimingTests.cs`, `CardDatabaseValidator.cs`: 리소스 경로(`Project333/Units/A-413/...`), 에셋 경로(`Cards/A-413.asset`), 검증 메시지 `A-413` 통일(C# 클래스명 `A413*`는 하이픈 불가로 `A212*`/`A301*` 규칙과 동일 유지).
  - `Assets/Project333/Resources/Project333/StatusEffects/BodyBounds.asset`: 중복 잔여 `VisualKey: A413` 17건 제거(`VisualKey: A-413` 17건 + `unit:Assets/Unit/A-413` 17건만 유지).
  - `Server/Project333.PvpServer/Persistence/Migrations/0026_a413_card_id.sql`: `0024_elf_elder_card_id.sql` 패턴으로 기존 DB의 `'A413'`(보유 카드·덱·드래프트 픽·거래·모든 `jsonb` 오퍼/영수증/스냅샷·강화 지문)을 `'A-413'`으로 원자적 변환.
  - `docs/card_details.md`, `Tools/Audio/A413RifleBurst/a413_rifle_burst.py`: 경로 표기 `A-413` 동기화.
- **검증**:
  - `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 PostgreSQL 18 + 실제 HTTP/WebSocket(`RunIsolatedRunAuthorityChecks.ps1 -SingleLoginOnly`): `0026_a413_card_id.sql` 포함 전체 마이그레이션 적용 및 **14/14 그룹 PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `a413_full_rename_editmode.xml`): `A413Tests` 등 7개 픽스처 **287/287 PASS** (`failed=0, skipped=0`), 잔여 `BodyBounds` `A413` 키 0건·잔여 경로 0건·`git diff --check` **0 경고**. 미검증: 사용자의 실제 로컬/운영 서버 재시작 및 덱 빌딩 재진입 확인(예약 해제).

## 2026-11-26 — 주요 프로젝트 문서 최신 상태 일괄 동기화 (AG-20261126-10)

- **요청**: 주요 문서 내용을 2026-11-26 최신 코드·데이터(`cards.json` 99종, 카탈로그 95종) 기준으로 업데이트.
- **수정**:
  - `AGENTS.md`, `PROGRESS.md`: 갱신일을 `2026-11-26`으로 갱신(`AGENTS.md` 24,000바이트 제한 유지).
  - `docs/antigravity_handoff.md`: 갱신일 `2026-11-26 KST` 및 `2026-11-23 ~ 2026-11-26 신규 카드·밸런스·UI·VFX 요약` 섹션 추가(99종 카드·신규 마법/유닛·밸런스 변경·주문력 UI·타일 고정 크기 VFX·덱 빌딩 5종 VFX·상점 카드팩 연출).
  - `docs/conversation_decisions.md`: 점검일 `2026-11-26` 갱신, 주문력 전투 UI 표시(2026-11-25) 및 덱 빌딩·상점 카드팩 희귀도 오러/광택 스윕 최종 확정(2026-11-26) 항목 반영.
  - `docs/card_catalog.md`, `docs/card_details.md`: 헤더 집계를 `cards.json` **99종**(판타지 31·무림 28·과학 문명 31·중립 9; 유닛 45·건물 9·마법 45), 네이티브 카탈로그 **95종**, 드래프트 On **95종**/Off **4종**, `includeInRewards` On **72종**/Off **27종**으로 최신화하고 `card_details.md`에 누락됐던 7종(`벽곡단`, `비급:흡성대법`, `폐관수련`, `A-112`, `알라의 요술봉(RPG)`, `빙결 수류탄`, `백린 수류탄`) 상세 추가.
  - `docs/battle_rules.md`: 신규 마법 3종(`알라의 요술봉(RPG)`, `빙결 수류탄(CryoGrenade)`, `백린 수류탄(WhitePhosphorusGrenade)`) 규칙 추가.
  - `docs/shop_card_packs.md`: 2026-11-26 최신 개봉 연출 규칙(궤도 스파크 제거·유니크 2중 진한 빨강 오러·유니크/레전더리 대각선 광택 스윕 유지) 반영.
- **검증**: `AGENTS.md` UTF-8 크기 24,000바이트 이하 확인, `card_catalog.md`·`card_details.md` 99종 전체 누락 0건 확인, `git diff --check` **0 경고**(문서 전용 동기화, 예약 해제).

## 2026-11-26 — `스텔스 폭격기`(`StealthBomber`) 이동 불가 → 이동 가능(`canMove: true`) 변경 (AG-20261126-09)

- **요청**: `스텔스 폭격기`(`StealthBomber`)를 이동 가능(`canMove: true`)으로 변경.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `StealthBomber`의 `canMove`를 `false → true`로 변경.
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/StealthBomber.asset`: `_canMove`를 `0 → 1`로 변경.
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Assets/Project333/Runtime/Domain/Cards/StealthBomberRules.cs`, `Assets/Project333/Tests/EditMode/StealthBomberTests.cs`: 이동 가능(`canMove: true`) 검증·기대값·주석 갱신.
  - `docs/battle_rules.md`, `docs/card_catalog.md`, `docs/card_details.md`, `docs/card_authoring_checklist.md`: 이동 가능 표기 동기화.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `stealth_bomber_canmove_editmode.xml`): `StealthBomberTests`, `StealthBomberMissileTests`, `CardDatabaseValidatorTests` **92/92 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: Play Mode / 실기기 이동 조작 확인 및 운영 서버 재배포(예약 해제).

## 2026-11-26 — `A413`의 `CardId`를 `A-413`으로 수정 (AG-20261126-08)

- **요청**: `A413` 카드의 `CardId`를 `A-413`으로 수정(`A-111`/`A-112`/`A-212`/`A-301` 및 `CardArtwork/A-413.png`와 통일).
- **호환성 확인**: `A413`은 2026-11-23 추가된 로컬 미커밋 카드이며 `Server/`·DB 마이그레이션에 기존 참조 없음. `.asset` 파일명·`.meta` GUID 및 `Assets/Unit/A413/`·`Resources/Project333/Units/A413/` 경로는 보존하고 `CardId` 값과 상태효과 `VisualKey`만 일괄 변경.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/A413Rules.cs`, `Assets/Project333/Runtime/Presentation/Battle/A413PresentationAssets.cs`: `CardId` 상수 `"A413" → "A-413"`.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `Assets/Project333/ScriptableObjects/StarterTen/Cards/A413.asset`: `id` / `_cardId`를 `A-413`으로 변경.
  - `Assets/Project333/Resources/Project333/StatusEffects/BodyBounds.asset`: `VisualKey: A413` 17건을 `VisualKey: A-413`으로 갱신(`unit:Assets/Unit/A413` 경로 키는 보존).
  - `Assets/Project333/Tests/EditMode/CardUpgradeRulesTests.cs`, `UnitRaceTests.cs`, `UnitAttackSoundTimingTests.cs`, `OwnedCardsPresentationTests.cs`: 테스트 입력 `CardId`를 `"A-413"`으로 갱신.
  - `docs/battle_rules.md`, `docs/card_catalog.md`, `docs/card_details.md`, `docs/card_authoring_checklist.md`, `docs/unit_races.md`: `A-413` CardId 및 `CardArtwork/A-413.png` 등록 상태 동기화.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `a413_cardid_editmode.xml`): `A413Tests`, `A413BulletBurstTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests`, `UnitAttackSoundTimingTests`, `OwnedCardsPresentationTests` **287/287 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: Play Mode / 실기기 화면에서 `A-413.png` 카드 아트 로드 및 전투 연출 확인(예약 해제).

## 2026-11-26 — 유니크·레전더리 대각선 광택 스윕(Foil Shimmer) 덱 빌딩 제거 및 상점 카드팩 적용 (AG-20261126-07)

- **요청**: 유니크/레전더리 대각선 광택 스윕(Foil Shimmer) 효과를 덱 빌딩 씬에서는 삭제하고, 상점 카드팩 연출에서만 유지.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Draft/DraftCardRarityAuraView.cs`: `FoilSweepBar`·쉬머 스프라이트·스윕 애니메이션 제거(선택 시 `PickFlashMask` 플래시·희귀도 테두리 오러·동시 부상·호버/터치 포커스 유지).
  - `Assets/Project333/Runtime/Presentation/Shop/ShopCardPackRevealView.cs`: 카드 슬롯에 `RectMask2D` 기반 `FoilMask` + `FoilSweepBar` 추가, 유니크(로즈 화이트)·레전더리(골드 화이트) 카드에만 대각선 광택 스윕 재생(`raycastTarget = false`, `OnDestroy`에서 텍스처/스프라이트 해제).
  - `Assets/Project333/Tests/EditMode/DraftCardRarityAuraTests.cs`, `Assets/Project333/Tests/EditMode/ShopCardPackRevealViewTests.cs`: 덱 빌딩 스윕 미존재(`RarityFoilMask == null`) 및 상점 카드팩 유니크/레전더리 `FoilMask` 활성(커먼/언커먼/레어 비활성) 검증 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `foil_shimmer_move_editmode.xml`): `ShopCardPackRevealViewTests`, `DraftCardRarityAuraTests`, `DraftSceneVisualStyleTests` **22/22 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: Play Mode / 실기기 화면 육안 확인(예약 해제).

## 2026-11-26 — 상점 카드팩·덱 빌딩 씬 유니크(빨간색) 오러 시인성 강화 (AG-20261126-06)

- **요청**: 상점 카드팩 연출과 덱 빌딩 씬 3장 제시 카드의 희귀도 오러 VFX에서 유니크 카드의 빨간색 오러를 더 밝고 진한 빨간색으로 변경해 눈에 더 잘 띄게 개선.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Shop/ShopCardPackRevealView.cs`: 유니크 오러 색상을 더 채도 높은 진한 빨강(`#FF141A`)으로 조정, 외곽 테두리 두께(`28 → 38`)와 맥동 알파 하한(`0.62 → 0.88`)을 상향하고 안쪽 밝은 빨강 코어 림(`AuraCoreEdge0..3`, `#FF3D33`)을 2중 레이어로 추가.
  - `Assets/Project333/Runtime/Presentation/Draft/DraftCardRarityAuraView.cs`: 유니크 오러 팔레트를 진한 빨강(`#FF141A`) + 밝은 빨강 코어(`#FF4238`) + `intensityBoost = 1.32f`로 상향, 외곽 두께 1.24배 확대 및 안쪽 코어 림(`AuraCoreEdgeTop/Bottom/Left/Right`) 2중 레이어 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `unique_red_aura_editmode.xml`): `ShopCardPackRevealViewTests`, `DraftCardRarityAuraTests`, `DraftSceneVisualStyleTests` **22/22 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: Play Mode / 실기기 화면 육안 확인(예약 해제).

## 2026-11-26 — 상점 카드팩·덱 빌딩 씬 희귀도 오러 테두리 궤도 스파크 제거 (AG-20261126-05)

- **요청**: 상점 카드팩 연출과 덱 빌딩 씬 3장 제시 카드의 희귀도 오러 VFX에서 테두리 궤도 스파크 제거.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Shop/ShopCardPackRevealView.cs`: `AuraSpark0..9` 생성·배치·회전 애니메이션 및 `BorderPosition` 제거. 레어(파랑)/유니크(빨강)/레전더리(황금) 4면 테두리 오러(`AuraEdge0..3`)와 희귀도 라벨 색상은 유지(`CardSlot.HasAura`).
  - `Assets/Project333/Runtime/Presentation/Draft/DraftCardRarityAuraView.cs`, `Assets/Project333/Runtime/Presentation/Draft/DraftSceneEffectsController.cs`: 전면 `RarityAuraFront` 및 `AuraSpark_0..9` 생성·궤도 애니메이션 제거. 4면 테두리 오러(`RarityAuraBack`), 대각선 광택 스윕, 동시 부상 등장, 호버/터치 포커스, 선택 플래시·디밍 유지.
  - `Assets/Project333/Tests/EditMode/ShopCardPackRevealViewTests.cs`, `Assets/Project333/Tests/EditMode/DraftCardRarityAuraTests.cs`: 스파크 미생성(`SparkCount == 0`, `RarityAuraFront == null`) 및 희귀도 오러 유지 검증 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `no_orbit_sparks_editmode.xml`): `ShopCardPackRevealViewTests`, `DraftCardRarityAuraTests`, `DraftSceneVisualStyleTests` **22/22 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: Play Mode / 실기기 육안 확인(예약 해제).

## 2026-11-26 — 덱 빌딩 씬 VFX 5종 추가 (AG-20261126-04)

- **요청**: 덱 빌딩 씬에 5종 VFX 적용(1번은 3장 모두 동시에 살짝 떠오르며 등장하도록 수정).
  1. 3장 동시 부상/페이드인 등장 + 첫 전설 3장 제시 시 후면 황금 방사형 광선/블룸 버스트
  2. 카드 선택 시 선택 카드 플래시 + 우측 덱 패널로 곡선 흡수 트레일 + 비선택 2장 페이드 + 덱 패널 흡수 펄스
  3. 유니크/레전더리 카드 대각선 광택 스윕(Foil Shimmer, `RectMask2D` 클리핑)
  4. 마우스 호버/터치 포커스 확대(`1.04` / 눌림 `0.985`) + 오러 밝기 강화
  5. 33/33 덱 완성 시 우측 덱 패널 황금 테두리 맥동 + 방사형 스파크 버스트(`0.65s` 연출 후 전환)
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Draft/DraftCardRarityAuraView.cs`: 동시 부상 등장(`PlayEntrance`), 선택 플래시(`PlayPickFlash`), 비선택 디밍(`PlayNonSelectedDim`), 유니크/레전더리 대각선 광택 스윕(`RarityFoilMask` + `FoilSweepBar`), `IPointerEnter/Exit/Down/Up` 호버/터치 포커스 추가.
  - `Assets/Project333/Runtime/Presentation/Draft/DraftSceneEffectsController.cs`(+ `.meta`): 전설 첫 제시 황금 광선 버스트, 카드 선택→덱 패널 곡선 흡수 트레일, 덱 패널 흡수 펄스, 33/33 완성 황금 스파크 버스트 구현.
  - `Assets/Project333/Runtime/Presentation/Draft/DraftOverlayPresenter.cs`: 5종 VFX 트리거(`ShowOffer`, 클릭 피드백, `PlayDeckCompleteCelebration`, `Hide`) 연결.
  - `Assets/Project333/Runtime/Presentation/Draft/DraftSceneController.cs`: 온라인(`SelectAuthoritativeDraftCardAsync`)·오프라인(`SelectDraftCard`) 33/33 완성 시 `PlayDeckCompleteCelebration` + `650ms` 연출 대기 후 씬 전환 연결.
  - `Assets/Project333/Tests/EditMode/DraftCardRarityAuraTests.cs`: 5종 VFX 동작·색상·트레일→펄스 전환·33/33 버스트·비차단(`raycastTarget == false`) 검증 확장.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `draft_vfx_suite_editmode.xml`): `DraftCardRarityAuraTests`, `DraftSceneVisualStyleTests` **8/8 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**, `.meta` 파일 3개 확인. 미검증: Play Mode / 실기기 화면에서 5종 연출 타이밍·밝기 육안 확인(예약 해제).

## 2026-11-26 — 덱 빌딩 씬 랜덤 제시 카드 희귀도별 테두리 오러 VFX 추가 (AG-20261126-03)

- **요청**: 덱 빌딩 씬(`DeckBuilding_VSlice` / `DraftOverlayPresenter`)에서 랜덤 제시되는 3장의 카드 중 레어·유니크·레전더리 카드 테두리에 각각 파란색·빨간색·황금색 오러 VFX 적용.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Draft/DraftCardRarityAuraView.cs`(+ `.meta`): 상점 카드팩 연출(`ShopCardPackRevealView`)과 동일한 희귀도 팔레트(레어=`#2E91FF` 파랑/스파크 4, 유니크=`#FF292B` 빨강/스파크 6, 레전더리=`#FFC70F` 황금/스파크 10, 커먼·언커먼 비표시)로 카드 실제 렌더링 영역(`CalculateRenderedSpriteRect`) 테두리를 따라 맥동하는 후면 4면 글로우 + 전면 궤도 스파크 오러 뷰 구현. 모든 그래픽 `raycastTarget = false`로 클릭·롱프레스 방해 없음.
  - `Assets/Project333/Runtime/Presentation/Draft/DraftOverlayPresenter.cs`: `ShowOffer` / `ConfigureOption` / `ShowValidationMessage` / `LateUpdate`에 오러 부착·갱신·해제 및 반응형 레이아웃 동기화 연결(일반 드래프트·튜토리얼 연습 드래프트 공통 적용).
  - `Assets/Project333/Tests/EditMode/DraftCardRarityAuraTests.cs`(+ `.meta`): 희귀도별 색상/스파크 매핑, 제시 갱신 시 활성/비활성 전환, `raycastTarget == false` 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `draft_rarity_aura_editmode.xml`): `DraftCardRarityAuraTests`, `DraftSceneVisualStyleTests` **7/7 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**, `.meta` 파일 생성 확인. 미검증: Play Mode / 실기기 화면에서 오러 두께·밝기 육안 확인(예약 해제).

## 2026-11-26 — `영약:공청석유`(`StalactiteMilk`) 비용 기 3 → 기 5 변경 (AG-20261126-02)

- **요청**: `영약:공청석유`(`StalactiteMilk`)의 비용을 기 3에서 기 5로 변경.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/StalactiteMilkRules.cs`: `QiCost`를 `3 → 5`로 변경.
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `StalactiteMilk`의 `cost.qi`를 `3 → 5`로 변경.
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/StalactiteMilk.asset`: `_cost._qi`를 `3 → 5`로 변경.
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`, `Assets/Project333/Tests/EditMode/StalactiteMilkTests.cs`: 기대 비용 `5` 갱신.
  - `docs/battle_rules.md`, `docs/card_catalog.md`, `docs/card_details.md`: 비용 표기 `기 5` 동기화.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `stalactite_milk_cost_editmode.xml`): `StalactiteMilkTests`, `CardDatabaseValidatorTests` **87/87 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(카드 데이터 변경이므로 운영 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-26 — 신규 카드 `백린 수류탄`(`WhitePhosphorusGrenade`) 추가 및 시전·턴 종료 화염 VFX 연결 (AG-20261126-01)

- **요청(사용자 확정)**: 이름 `백린 수류탄`, CardId `WhitePhosphorusGrenade`, 과학문명 커먼 마법(`ScriptedSpell`), 전력 3, 양쪽 전장 2×2 타일 선택 → 전역 턴 10턴 동안 양쪽 턴 종료마다 해당 2×2 영역의 생존·비봉인 소환물(유닛·건물·마스터)에게 물리 피해 20(강화 매 레벨 +1 → Lv.13 33, 중첩 가능), 드래프트·보상 On.
  - 시전 시 `TempBuild/WhitePhosphorusGrenadeVfx/WhitePhosphorusGrenadeSheet.png`(`4096×512`, 8프레임 `512×512`) 폭발 VFX를 선택한 2×2 타일 중앙에 타일 기준 고정 크기로 재생.
  - 턴 종료 물리 피해 발동 시마다 `RedDragonEndTurnFlamesVfx`를 선택한 2×2(4칸) 타일에 재생.
- **수정**:
  - 도메인·서비스·AI·서버: `WhitePhosphorusGrenadeRules.cs`(+`.meta`), `SpellService.CastWhitePhosphorusGrenade`, `EndTurnService.ResolveWhitePhosphorusGrenadeEffects`(양쪽 턴 종료마다 발동·`ResolveTrigger` 10→0 차감·2×2 `TurnEndBurnEffectId` 영역 이벤트 기록), `TurnStartService`(턴 종료 영역 이벤트 보존), `SpellCardUseRules.RequiresBoardTarget`, `AiActionGenerator`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`(`AppendAreaSpellEffectEvents`).
  - 데이터·강화·검증·에셋: `cards.json`(99종), `CardUpgradeRules.cs`, `OwnedCardsUpgradeTableData.cs`, `CardDatabaseValidator.cs`(`SupportedScriptedEffectIds` + `ValidateWhitePhosphorusGrenade`), `CardArtwork/WhitePhosphorusGrenade.png.meta`, `ScriptableObjects/StarterTen/Cards/WhitePhosphorusGrenade.asset`(+`.meta`), `StarterTenCardCatalog.asset`(95종).
  - 연출·입력·툴팁: `Resources/Project333/Presentation/WhitePhosphorusGrenade/WhitePhosphorusGrenadeSheet.png`(+`WhitePhosphorusGrenade.meta`, `.png.meta`), `WhitePhosphorusGrenadeVfx.cs`(+`.meta`), `RedDragonEndTurnFlamesVfx.cs`(`subsetCoords` 선택 타일 화염 지원), `BattlePlayerInputController.cs`(양쪽 전장 2×2 드래그 하이라이트·대상 정규화), `BattleBootstrapper.cs`(시전 VFX + 턴 종료 2×2 화염 VFX 로컬·AI·온라인 전 경로 연결), `OccupantStatusTooltipCatalog.cs`(2×2 구역 영향 툴팁).
  - 테스트·문서: `WhitePhosphorusGrenadeTests.cs`(+`.meta`), `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`(99/95), `OwnedCardsPresentationTests.cs`, `docs/card_catalog.md` 갱신.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `white_phosphorus_grenade_editmode.xml`): `WhitePhosphorusGrenadeTests`, `CryoGrenadeTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests`, `RedDragonPresentationTests` **222/222 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고** 및 신규 `.meta` 7건 확인 완료. 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(신규 카드·턴 종료 서버 로직 추가이므로 운영 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-25 — `빙결 수류탄`(`CryoGrenade`) 2×2 타일 중앙 폭발 VFX 연결 (AG-20261125-11)

- **요청**: `Assets/Spell/CryoGrenade/CryoGrenade.png`(`4096×512`, 8프레임 `512×512`) 폭발 VFX를 `빙결 수류탄` 사용 시 선택한 2×2 타일 중앙에서 재생되도록 연결.
- **수정**:
  - `Assets/Project333/Resources/Project333/Presentation/CryoGrenade/CryoGrenadeSheet.png` (+ `CryoGrenade.meta`, `.png.meta`): Point 필터·비압축 8프레임 시트 등록(원본 `Assets/Spell/CryoGrenade/CryoGrenade.png` 보존).
  - `Assets/Project333/Runtime/Presentation/Battle/CryoGrenadeVfx.cs` (+ `.meta`): 선택한 2×2(4칸) 타일 앵커의 경계 중심에서 8프레임(`12fps`, `0.667초`) 폭발 VFX를 타일 영역 기준 고정 크기로 재생(대상 소환물 크기 비의존).
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: 로컬 플레이어·로컬 AI·온라인 `SpellCast` 이벤트 3개 경로 모두 `ConfigureCryoGrenadeCast` 연결, `PlayImpactAnimationCoroutine`·`ResolveSpellEffectId`·`GetSpellEffectDuration`·`CancelActivePresentations` 반영.
  - `Assets/Project333/Tests/EditMode/CryoGrenadeTests.cs`: VFX 시트 리소스(`4096×512`) 로드 및 8프레임 `512×512` 슬라이스 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `cryo_grenade_vfx_editmode.xml`): `CryoGrenadeTests`, `FlashbangTests`, `FireSpearTests` **146/146 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고** 및 신규 `.meta` 3건 확인 완료. 미검증: Play Mode / 실기기 시각 확인(클라이언트 연출 전용 변경, 서버·DB 변경 없음, 예약 해제).

## 2026-11-25 — 신규 카드 `빙결 수류탄`(`CryoGrenade`) 추가 (AG-20261125-10)

- **요청(사용자 확정·범위 2×2 수정)**: 이름 `빙결 수류탄`, CardId `CryoGrenade`, 과학문명 커먼 마법(`ScriptedSpell`), 전력 1, 양쪽 전장의 모든 타일(빈 타일 포함) 대상 **2×2 타일** 선택 → 해당 범위 내 비봉인 소환물(유닛·건물·마스터, 은신 포함)에게 2턴 종료 동안 `빙결` 부여(중첩 불가·더 긴 남은 턴 유지), 롱프레스 특수효과 툴팁 `빙결`, 강화 불가, 드래프트 On·보상 Off.
- **수정**:
  - 도메인·서비스·AI: `CryoGrenadeRules.cs`(+`.meta`, 2×2 열 매핑 `0..3`), `SpellService.CastCryoGrenade`, `SpellCardUseRules.RequiresBoardTarget`, `AiActionGenerator` (`CryoGrenade` 2×2 후보 생성).
  - UI·툴팁: `BattlePlayerInputController` (양쪽 전장 2×2 드래그 하이라이트·대상 타일 허용·시작 열 정규화), `OccupantSpecialEffectTooltipCatalog` (`빙결` 툴팁).
  - 데이터·에셋·검증: `cards.json`(98종), `CardDatabaseValidator` (`SupportedScriptedEffectIds` + `ValidateCryoGrenade`), `CardArtwork/CryoGrenade.png.meta`, `ScriptableObjects/StarterTen/Cards/CryoGrenade.asset`(+`.meta`), `StarterTenCardCatalog.asset`(94종).
  - 테스트·문서: `CryoGrenadeTests.cs`(+`.meta`), `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`(98/94), `docs/card_catalog.md` 갱신.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `cryo_grenade_editmode.xml`): `CryoGrenadeTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`, `OccupantSpecialEffectTooltipCatalogTests` **206/206 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고** 및 신규 `.meta` 4건 확인 완료. 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(신규 카드 추가이므로 운영 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-25 — 신규 카드 `알라의 요술봉`(`RPG`) 추가 (AG-20261125-09)

- **요청(사용자 확정)**: 이름 `알라의 요술봉`, CardId `RPG`, 과학문명 커먼 마법(`DamageSpell`), 전력 4, 단일 대상(아군/상대 유닛·건물·마스터) 즉시 물리 피해 40, 강화 가능(매 레벨 효과 수치 +1 → Lv.13 53), 드래프트·보상 On.
- **수정**:
  - 데이터·규칙·검증: `cards.json`(97종), `CardUpgradeRules.cs`(`RpgCardId = "RPG"` 강화 가능 추가), `CardDatabaseValidator.cs`(`ValidateRpg`).
  - Unity 에셋: `Resources/Project333/CardArtwork/RPG.png.meta`, `ScriptableObjects/StarterTen/Cards/RPG.asset`(+`.meta`), `StarterTenCardCatalog.asset`(93종).
  - 테스트·문서: `RpgCardTests.cs`(+`.meta`, Lv.0–13 강화·물리 방어·주문력 미증폭·유닛/건물/마스터 대상·에셋/카탈로그/아트 검증), `CardUpgradeRulesTests.cs`·`ExplosiveReactiveArmourRegistrationTests.cs`(97/93)·`OwnedCardsPresentationTests.cs`, `docs/card_catalog.md` 갱신.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `rpg_card_editmode.xml`): `RpgCardTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests`, `CardStatDisplayTests` **254/254 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고** 및 신규 `.meta` 3건 확인 완료. 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(신규 카드 추가이므로 운영 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-25 — `엘프 장궁수`·`엘프 장로` 직선·관통 꺾임 화살 VFX 연결 (AG-20261125-08)

- **요청**:
  1. 첨부 `Arrow.png`(`156×60`)로 `엘프 장궁수`(`ElfLongbowScout`) 공격 시 대상 소환물을 향해 일직선으로 날아가는 화살 VFX 추가.
  2. 첨부 `ElfElderArrow.png`(`145×64`)로 `엘프 장로`(`ElfElder`) 공격 시 같은 열의 전열·후열에 소환물이 둘 다 있으면 전열을 향해 일직선으로 날아간 뒤 방향이 꺾여 후열로 일직선 비행하는 관통 화살 VFX, 하나만 있으면 그 소환물을 향해 일직선으로 날아가는 화살 VFX 추가(모두 대상 소환물 크기와 무관한 고정 타일 기준 크기).
- **수정**:
  - `Assets/Project333/Resources/Project333/Presentation/ElfArrows/Arrow.png`, `ElfElderArrow.png` (+ `ElfArrows.meta`, 각 `.png.meta`): Point 필터·비압축 픽셀 아트 화살 리소스 등록.
  - `Assets/Project333/Runtime/Presentation/Battle/ElfArrowVfx.cs`(+`.meta`): 직선 비행(`EvaluateStraightPoint`) 및 전열→후열 2구간 꺾임 관통 비행(`EvaluatePiercingPoint`) 구현, 타일 앵커 기준 고정 크기(`ScoutArrowBaseWidth = 96f`, `ElderArrowBaseWidth = 104f`, 원본 비율 유지, 대상 소환물 크기 비의존).
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `ElfArrowVfx` 필드·취소·지속시간 추정·원거리 넛지 생략·`PlayElfArrow`(엘프 장로가 미억제 상태이고 공격 열 전·후열에 모두 소환물이 있을 때 `pierceThroughColumn = true`) 및 착탄 지연(`elfArrowContactDelay`) 연결.
  - `Assets/Project333/Tests/EditMode/ElfArrowVfxTests.cs`(+`.meta`): 양 화살 리소스 크기·로드, 직선 비행 공선성, 전열→후열 2구간 꺾임 궤적·방향 전환 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `elf_arrow_vfx_editmode.xml`): `ElfArrowVfxTests`, `CerberusBiteVfxTests`, `AntiAircraftGunShellTests` **8/8 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고** 및 신규 `.meta` 5건 확인 완료. 미검증: Play Mode / 실기기 시각 확인(클라이언트 연출 전용 변경, 서버·DB 변경 없음, 예약 해제).

## 2026-11-25 — `케르베로스`(`Cerberus`) 고정 크기 이빨 물기 VFX 연결 및 신규 VFX 기본 고정 크기 원칙 기록 (AG-20261125-07)

- **요청**: 사용자 제공 4프레임 이빨 물기 애니메이션 스프라이트(`1024×256`, 투명 배경)를 `케르베로스`(`Cerberus`) 공격 시 `Attack` 애니메이션과 함께 공격당하는 대상에 재생되는 VFX로 연결하되, 대상 소환물 크기에 맞춰 크기가 변동되지 않도록 고정 크기로 설정. 앞으로 신규 VFX 적용 시에도 별도 요청이 없으면 기본적으로 대상 소환물 크기에 따라 변동되지 않도록 원칙 확정.
- **수정**:
  - `Assets/Project333/Resources/Project333/Presentation/Cerberus/BiteSheet.png`(+`Cerberus.meta`, `BiteSheet.png.meta`): 4프레임(`256×256` × 4) 픽셀 아트(Point, 비압축, 투명 배경) 시트 등록.
  - `Assets/Project333/Runtime/Presentation/Battle/SangunClawSlashVfx.cs`: `CerberusBiteSheetResourcePath`, `CerberusBiteFrameCount` (`4`), `CerberusBiteDurationSeconds` (`0.5f`, `Attack.anim` 길이 일치), `CerberusBiteBaseSize` (`132f`) 추가. `PlayStrike`/`Strike`에 `frameCount` 인자를 추가하고 `useFixedTileSize` 기본값을 `true`(타일 앵커 기준 고정 크기)로 변경.
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `TryPlayClawSlashVfx`에 `Cerberus` 분기 연결(`useFixedTileSize: true`, `fixedBaseSize: 132f`, `frameCount: 4`, 일반 공격·반격·접촉 공격 공통). 기존 `Sangun`/`Werewolf` 호출은 `useFixedTileSize: false` 명시 유지.
  - `Assets/Project333/Tests/EditMode/CerberusBiteVfxTests.cs`(+`.meta`): 시트 리소스 로드·4프레임 `256×256` 슬라이스·`Attack.anim` 길이 일치·`PlayStrike` 기본 `useFixedTileSize == true` 검증 추가.
  - `docs/conversation_decisions.md`: **작업 선호와 보류 사항**에 신규 공격·효과 VFX 기본 고정 크기 원칙 기록.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `cerberus_bite_vfx_editmode.xml`): `CerberusBiteVfxTests`, `A112CardAndVfxTests`, `SangunTests`, `UnitAttackSoundTimingTests` **25/25 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고** 및 `.meta` 확인 완료. 미검증: Play Mode / 실기기 시각 확인(클라이언트 연출 전용 변경, 서버·DB 변경 없음, 예약 해제).

## 2026-11-25 — 신규 유닛 카드 `A-112` 추가 및 고정 크기 광선검 검기 VFX 연결 (AG-20261125-06)

- **요청(사용자 확정)**: 이름 `A-112`, CardId `A-112`, 과학문명 커먼 유닛, 전력 4, ATK 60 / HP 30, 근거리 물리, 방어 0/0, 이동 가능, 종족 기계(`Robot`), 특수효과 `전력 소모:1`, 표준 강화(Lv.3/6/9/13 ATK+1, 나머지 HP+1 → Lv.13 64/39), 드래프트·보상 On. `Downloads\A-112`의 5종 시트(`Idle` 4·`Run` 6·`Attack` 3·`BeAttacked` 2·`Death` 7)를 `A-112.controller`에 연결하고, 공격 시 대상 소환물 크기에 따라 변하지 않는 고정 크기 광선검 검기 VFX 연결.
- **수정**:
  - 데이터·검증: `cards.json`(96종), `CardDatabaseValidator.ValidateA112`.
  - Unity 에셋: `Assets/Unit/A-112/`(`Idle`/`Run`/`Attack`/`BeAttacked`/`Death` PNG·`.anim`·`.meta`, `A-112.controller`+`.meta`), `Resources/Project333/CardArtwork/A-112.png.meta`, `Resources/Project333/Presentation/A-112/BeamSlashSheet.png`(+`.meta`, 6프레임 `3072×512`), `ScriptableObjects/StarterTen/Cards/A-112.asset`(+`.meta`) 및 `StarterTenCardCatalog.asset`(92종).
  - 연출: `SangunClawSlashVfx.cs`(`A112BeamSlashSheetResourcePath`, `A112BeamSlashDurationSeconds` 0.36s, `A112BeamSlashBaseSize` 132f, `fixedBaseSize` 선택 인자 추가 — `target.GetTileAnchorWorldPosition` 기준 고정 타일 크기로 대상 소환물 크기와 무관하게 일정 크기 유지), `BattleBootstrapper.TryPlayClawSlashVfx`에 `A-112` 연결(일반 공격·반격 공통).
  - 테스트·문서: `A112CardAndVfxTests.cs`(+`.meta`) 추가, `UnitRaceTests.cs`(45/43)·`CardUpgradeRulesTests.cs`·`OwnedCardsPresentationTests.cs`·`ExplosiveReactiveArmourRegistrationTests.cs`(96/92) 및 `docs/card_catalog.md`·`docs/unit_races.md` 갱신.
- **검증**:
  - 서버·오프라인 회귀: `Project333.PvpServer` & `Project333.AiChecks` Release 빌드 **오류 0**, `AiChecks --opening-gold-only` & `--daehwandan-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `a112_editmode.xml`): `A112CardAndVfxTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `UnitRaceTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests`, `SangunTests` **전원 PASS**(총 300/303 PASS; 실패 3건은 기존 `ReleasedCardVisualTests`의 `A-301`/`Zombie`/구 로봇 목록 3종 고정 테스트이며 `A-112`는 통과).
  - `git diff --check` 수정 파일 **0 경고**. 미검증: Play Mode / 실기기 확인 및 운영 서버 재배포(신규 카드 추가이므로 운영 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-25 — `화산파1대제자`(`Huashan_1st_Disciple`) 비용 기 2 → 기 3 수정 (AG-20261125-05)

- **요청**: `화산파1대제자`(`Huashan_1st_Disciple`)의 소환 비용을 기 2에서 기 3으로 수정.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `Huashan_1st_Disciple`의 `cost.qi`를 `2 → 3`으로 변경.
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/Huashan_1st_Disciple.asset`: `_cost._qi`를 `2 → 3`으로 변경.
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `ValidateHuashanFirstDisciple` 기대 비용을 `Qi == 3`으로 갱신.
  - `Assets/Project333/Tests/EditMode/CardDatabaseValidatorTests.cs`: `huashan.Cost.Qi == 3` 단언 갱신.
  - `docs/battle_rules.md`, `docs/card_catalog.md`, `docs/card_details.md`: 비용 표기 `기 3` 동기화.
- **검증**:
  - 서버 Release 빌드(`Project333.PvpServer.csproj`): **오류 0**.
  - 격리 Unity EditMode(`C:\After333Validation`, `huashan_cost_editmode.xml`): `CardDatabaseValidatorTests` **84/84 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: 운영 서버 재배포 및 실기기 확인(카드 데이터 변경이므로 운영 반영 시 서버·클라이언트 동시 반영 필요, 예약 해제).

## 2026-11-25 — `제트팩` 비행 부여 유닛 롱프레스 상태이상 툴팁에 `비행` 추가 (AG-20261125-04)

- **요청**: `제트팩` 카드로 비행을 부여한 유닛의 롱프레스 창에서 특수효과 툴팁뿐 아니라 상태이상 툴팁(카드 하단)에도 `비행`을 표시.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/OccupantStatusTooltipCatalog.cs`: `BuildAttached`에서 `occupant.HasGrantedFlying`이 참일 때 `"비행"` (`OccupantTooltipKind.Buff`) 항목을 추가(기본 비행 유닛 제외, 망각 시 `ClearGrantedFlying`으로 제거).
  - `Assets/Project333/Tests/EditMode/JetpackTests.cs`, `Assets/Project333/Tests/EditMode/OccupantStatusTooltipCatalogTests.cs`: `제트팩` 부여 유닛의 상태이상 툴팁 `비행`(`Buff`) 표시, 망각 시 제거, 기본 비행 유닛(`불사조`) 미포함 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `jetpack_flying_status_tooltip.xml`): `JetpackTests`, `OccupantStatusTooltipCatalogTests`, `OccupantSpecialEffectTooltipCatalogTests`, `TileCardPreviewTests` **79/79 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: Play Mode / 실기기 표시 확인(클라이언트 UI 전용 변경, 서버·DB 변경 없음, 예약 해제).

## 2026-11-25 — 전투 씬 마법 공격 유닛 스탯바 공격력을 합산값(`공격력+주문력`) 파란색 표시로 변경 (AG-20261125-03)

- **요청(사용자 변경)**: 마법 일반 공격 유닛의 스탯바 공격력에 `+n`을 덧붙이지 않고, 핸드 마법 카드와 마찬가지로 `(원래 공격력 + 주문력)` 합산값을 파란색(`#389EFF`) 글씨로 표시(예: `마나의 샘` 주문력 20, `마나 위버` 공격력 1 → 파란색 `"21"`, 물리 공격인 `마스터`는 하얀색 `"3"` 유지).
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/TileTextView.cs`: `FormatOccupantAttackStatText(occupant, battleState, out bool isSpellPowerAmplified)`가 주문력 증폭 대상 유닛일 때 `(baseAttack + spellPower).ToString()`을 반환하도록 변경하고, `BindStatBar` 및 타일 길게 누르기 카드 프리뷰(`RefreshPreviewStats`)에서 `isSpellPowerAmplified`일 때 공격력 텍스트 색상을 `SpellPowerStatTextColor`(`#389EFF`)로 표시(그 외에는 기존 색상 유지).
  - `Assets/Project333/Tests/EditMode/SpellPowerStatPresentationTests.cs`: `마나의 샘(20)` + `마나 위버` 스탯바 실제 `TMP_Text`가 파란색 `"21"`로 표시되고 `마스터`는 하얀색 `"3"`, `불사조`는 `"50"`, `마나의 샘` 억제 또는 `마나 위버` 방전 시 `"1"`로 복귀하는지 검증 갱신.
- **검증**:
  - 서버 Release 빌드(`Project333.PvpServer.csproj`): **오류 0**.
  - 격리 Unity EditMode(`C:\After333Validation`, `spellpower_stat_ui_v2_editmode.xml`): `SpellPowerStatPresentationTests`, `CardStatDisplayTests`, `OccupantAttackReadyIndicatorTests`, `CardPreviewDetailsTests`, `TileCardPreviewTests` **84/84 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: Play Mode / 실기기 표시 확인(클라이언트 앱 빌드 시 반영, 서버 로직 변경 없음, 예약 해제).

## 2026-11-25 — 전투 씬 마법 공격 유닛 스탯바 `+{주문력}` 및 핸드 마법 피해 카드 증폭 수치 파란색 표시 (AG-20261125-02)

- **요청**:
  1. 일반 공격 시 마법 피해를 입히는 근접/원거리 유닛은 전투 씬 타일 스탯바에서 하얀색 공격력 오른쪽에 주문력이 `n > 0`일 때 파란색(`#389EFF`)으로 `+{n}`을 이어서 표시(예: `마나의 샘` 주문력 20, `마나 위버` 공격력 1 → `1+20`, 물리 공격인 `마스터`는 `3` 유지).
  2. 핸드에서 주문력 증폭을 받는 마법 피해 마법 카드(`파이어볼`, `파이어월`, `파이어 스피어`, `메테오`)는 효과 수치 텍스트를 `(원래 효과 수치 + 주문력)` 값과 파란색(`#389EFF`)으로 표시하고, 고정 피해(`뉴클리어` 등)나 주문력 `0`일 때는 하얀색 유지.
- **수정**:
  - `Assets/Project333/Runtime/Application/Services/CardStatDisplay.cs`: `IsSpellPowerAmplified`(`damageType == DamageType.Magic && spellPower > 0`) 프로퍼티 및 `TryGetSpellDamage(..., out bool isSpellPowerAmplified)` 오버로드 추가.
  - `Assets/Project333/Runtime/Presentation/Battle/TileTextView.cs`: `SpellPowerStatTextColor`(`#389EFF`) 및 `FormatOccupantAttackStatText(...)` 추가, `BindStatBar`에서 마법 일반 공격 유닛(`Kind == Unit`, `MaxAttacksPerTurn > 0`, `DamageType == Magic`, 근접/원거리, 비방전·비봉인)의 소유자 총 주문력이 양수일 때 기본 공격력(흰색 또는 상태 색상) 뒤에 `<color=#389EFF>+{주문력}</color>`를 표시하고 TMP RichText 폭 측정·레이아웃 정렬 적용.
  - `Assets/Project333/Runtime/Presentation/Hand/HandCardTextView.cs`, `Assets/Project333/Runtime/Presentation/Draft/DeckCardPreviewOverlay.cs`: `SpellPowerAmplifiedTextColor`(`#389EFF`) 도입, `stats.IsSpellPowerAmplified`일 때 핸드 오버레이 효과 수치 및 핸드 길게 누르기 미리보기 효과 수치를 파란색으로 표시하고 그 외에는 하얀색 유지.
  - `Assets/Project333/Tests/EditMode/SpellPowerStatPresentationTests.cs`(+`.meta`): `마나의 샘(20)` + `마나 위버(1+20)` / `불사조(30+20)` / `마스터(3)` / `고블린(20)` / 방전 시 `1` 복귀 및 핸드 `파이어볼(11→31 파란색)` / `파이어월(17→37 파란색)` / `뉴클리어(100 흰색)` / 주문력 0일 때 `파이어볼(11 흰색)` 검증 추가.
- **검증**:
  - 서버 Release 빌드(`Project333.PvpServer.csproj`): **오류 0**.
  - 격리 Unity EditMode(`C:\After333Validation`, `spellpower_stat_ui_editmode.xml`): `SpellPowerStatPresentationTests`, `CardStatDisplayTests`, `OccupantAttackReadyIndicatorTests`, `CardPreviewDetailsTests`, `TileCardPreviewTests` **84/84 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고** 및 `.meta` 확인 완료. 미검증: Play Mode / 실기기 표시 확인(클라이언트 앱 빌드 시 반영, 서버 로직 변경 없음, 예약 해제).

## 2026-11-25 — `주문력` 특수효과 툴팁 문구 수정 (AG-20261125-01)

- **요청**: `주문력` 특수효과 툴팁 문구를 `'마법 데미지를 입힐 때, 주문력만큼 증폭된 마법 데미지를 입힙니다.'`로 수정.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/OccupantSpecialEffectTooltipCatalog.cs`: `SpellPowerTooltipDescription` 상수를 추가하여 소환물(`주문력 +n`)과 마법 카드(`마나포션`의 `주문력`) 양쪽 툴팁 설명을 `'마법 데미지를 입힐 때, 주문력만큼 증폭된 마법 데미지를 입힙니다.'`로 통일.
  - `Assets/Project333/Tests/EditMode/OccupantSpecialEffectTooltipCatalogTests.cs`, `ManaPotionTests.cs`: 새 툴팁 문구 단언 반영.
  - `docs/battle_rules.md`, `docs/card_authoring_checklist.md`, `docs/conversation_decisions.md`, `docs/implementation_contract.md`, `docs/special_effects.md`: 툴팁 문구 동기화.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_spellpower_tooltip.xml`): `OccupantSpecialEffectTooltipCatalogTests`, `ManaPotionTests`, `MagicAmplificationCircleTests`, `CardPreviewDetailsTests` **48/48 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: Play Mode / 실기기 표시 확인(클라이언트 앱 빌드 시 반영, 서버·DB 변경 없음, 예약 해제).

## 2026-11-24 — 전용 공격 효과음 보유 유닛 10종 모두 공격음 종료 후 피격 효과음 재생 통일 (AG-20261124-01)

- **요청**: `A-212`처럼 전용 공격 효과음이 있는 유닛 10종(`A-212`, `개방 방주`, `A-301`, `마나 대포`, `블루 드래곤`, `광마`, `레드 드래곤`, `불사조`, `A-413`, `탱크`) 모두 공격 효과음이 끝난 뒤 공통 피격 효과음(`UnitHit.wav`)이 재생되도록 통일.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`:
    - `GetUnitAttackSoundEndOffset(string cardId)` 공통 헬퍼 추가(공격 애니메이션 시작 `t=0` 기준 각 유닛 전용 공격음 종료 시각 계산; 전용 공격음 없는 유닛은 `0f`).
    - `PlayContactAttackExchange` / `GetContactEffectDuration`: `A-212` 전용이던 보류 로직을 `A-212`·`개방 방주`(`CoinPunch.wav`) 공통으로 일반화.
    - `PlayLaserAttackExchange`(`A-301`) · `PlayManaCannonAttackExchange`(`마나 대포`): 착탄 시 데미지 팝업과 피격 모션은 즉시 표시하되 `UnitHit`(`PlayDamageSound`)는 `LaserShot` / `ManaShot+ManaExplosion` 종료 후 대상당 1회 재생.
    - 일반 공격/반격 분기(`블루 드래곤`·`광마`·`레드 드래곤`·`불사조`·`A-413`·`탱크`): 공격자·반격자 전용 공격음 종료 시각까지 대기 후 `PlayBeAttackedAnimation()`(`UnitHit`) 재생.
    - `EstimateAttackAnimationDuration`: 온라인 연출 길이 추정에도 전용 공격음 종료 시각 + 여유(`0.05s`) 반영.
  - `Assets/Project333/Tests/EditMode/UnitAttackSoundTimingTests.cs`(+`.meta`): 10종 유닛 오프셋·실제 `AudioClip.length` 대조·비전용 유닛 `0f`·접촉 지속시간 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_unit_attack_sound_timing.xml`): `UnitAttackSoundTimingTests`, `BattleCommonHitAudioTests`, `A212CombatPresentationTests`, `GaebangChiefCombatPresentationTests`, `A413BulletBurstTests`, `TankShellTests`, `RedDragonPresentationTests`, `PhoenixFlameBreathAssetTests` **48/48 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 및 `.meta` 점검 완료. 미검증: Play Mode / 실기기 청취 확인(클라이언트 앱 빌드 시 반영, 서버·DB 변경 없음, 예약 해제).

## 2026-11-23 — `트랩: 리턴`(`TrapReturn`) 보상·카드팩 풀 제외 (AG-20261123-01)

- **사용자 결정**: 강화 불가 카드인 `트랩: 리턴`(`TrapReturn`)이 랜덤 보상 및 상점 카드팩에 등장하지 않도록 기존 비강화 보상 예외를 제거하고 `includeInRewards: false`로 통일.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `TrapReturn`의 `includeInRewards`를 `true → false`로 변경.
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `TrapReturn` 검증을 `includeInRewards == false` 기준으로 갱신.
  - `Server/Project333.PvpServer/Cards/RewardCardEligibility.cs`: `TrapReturn` 예외 분기 제거 → 모든 강화 불가 카드를 일관되게 보상·카드팩 풀에서 제외(실제 보상 풀 `63 → 62종`: 강화 가능 65종 중 개발 보류 3종 `마왕`·`용사`·`로봇 공장` 제외).
  - `Assets/Project333/Tests/EditMode/TrapRegistrationTests.cs`, `Server/Project333.AiChecks/DaehwandanChecks.cs`: `TrapReturn`의 `IncludeInRewards == false` 및 `RewardCardEligibility.IsRewardableCard == false` 단언 반영.
  - `docs/meta_rules.md`, `docs/card_catalog.md`: `TrapReturn` 보상 제외 정책 반영.
- **검증**:
  - 서버 Release 빌드(`Project333.PvpServer`, `Project333.AiChecks`): **오류 0**.
  - 오프라인 회귀(`Project333.AiChecks.dll --daehwandan-only`, `--opening-gold-only`): **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `trapreturn_rewards_off.xml`): `CardDatabaseValidatorTests` + `CardUpgradeRulesTests` **161/161 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**. 미검증: 운영 서버 재배포 및 실기기 카드팩/보상 확인.

## 2026-11-28 — 비급:흡성대법 대상 VFX (CC-20261128-01)

- **요청**: 흡성대법을 사용했을 때 대상(흡혈을 받는 유닛)에 표시할 VFX.
- **생성**: `Tools/Art/PixelStyle/Vfx/StarAbsorbing/star_absorbing_vfx.py` → `Resources/Project333/SpellEffects/StarAbsorbingTome/Absorb.png`(512 셀 10컷, 5×2 배치 2560×1024, Point, 최대 4096, +폴더/`.meta`). 12fps: 발밑 보라 진(이중 타원·눈금 회전) → 보라→진홍 기류 4갈래가 나선으로 몸에 빨려듦 → 진홍 내폭 섬광 → 진홍 고리가 몸 둘레로 퍼지며 핏방울 2개 상승(흡혈 표시)·소멸. 외곽선 없는 에너지 도트, 64px 셀을 유닛 시각 칸에 그대로 겹침(유닛 도트와 같은 크기·같은 발 기준선).
- **연결**: `StarAbsorbingTomeVfx.cs`(마나 쉴드와 같은 시전 신호 방식, 마스터 대상도 표시, 시각 칸 크기, 불투명 후 0.12초 페이드) + `BattleBootstrapper`(플레이어 직접 시전·로컬 AI 시전·온라인 이벤트·효과 ID/시간 매핑·일반 피해 연출 제외·온라인 대기 카운터/`IsBusy`) + `OnlineBattleConnectionTester` 대기 조건. 판정·상태는 변경 없음.
- **검증**: 격리 EditMode `StarAbsorbingTomeVfxTests`(시트 10컷 순서·크기·필터, 카드→효과 ID·시간 매핑) + 기존 `StarAbsorbingTomeTests`·`ManaShieldPresentationTests` **16/16 PASS**(`star_vfx.xml`). 미검증: Play 모드 실제 표시·온라인. 커밋 없음.

## 2026-11-25 — 능력치 증가 오러 크기 통일 (CC-20261125-03)

- **사용자 결정**: 공격력/체력 증가 오러(CC-20261123-07 재제작분)가 유닛 몸 크기에 맞춰 커지거나 작아지지 않게 **모든 유닛에서 같은 크기**로.
- **수정**: `OccupantStatIncreaseVfx.cs` — 트랙마다 타일 시각 칸 한 변(`GetVisualNormalizedWorldPosition` (0,0)→(1,0), 다른 캐릭터 VFX와 같은 기준)을 `CellSide`로 저장하고, `StatIncreaseQiGraphic.PixelScale()`을 `CellSide / 64`(유닛 아트 1px = 오러 1px)로 고정. 위치는 그대로 몸 아래(발 기준선)·가로 중앙. `Present(..., cellSide)` 선택 인자(0이면 이전 몸 맞춤 방식으로 대체). 표준 크기 유닛은 이전과 거의 같은 크기, 큰 유닛도 같은 크기로 표시.
- **테스트**: `StatIncreaseAuraAssetTests.AuraSizeIsUniformForSmallAndLargeBodies` 추가. 격리 EditMode `StatIncreaseAuraAssetTests`·`OccupantStatIncreasePresentationTests` **13/13 PASS**(`aura_uniform.xml`). 미검증: Play 모드 실제 표시. 커밋 없음.

## 2026-11-25 — 대공포 카드 추가, 비행 대상 3배 피해, 포탄 VFX 연결 (CC-20261125-02)

- **요청(사용자 확정)**: 이름 `대공포`, CardId `AntiAircraftGun`, 과학문명 커먼 유닛, 전력 3, 20/20, 원거리 물리, 방어 0/0, 이동 불가, 기계, 효과 `비행 소환물을 공격할 때 3배의 데미지를 입힌다.`, 특수효과 `이동 불가`, 표준 강화(Lv.13 24/29), 드래프트·보상 On. 사용자 수정 Idle(8컷)·Death(7컷), 사용자 제작 BeAttacked(2컷) 연결. 포탄은 포물선이 아니라 거의 일직선으로. 카드 이미지 `CardArtwork/AntiAircraftGun.png`는 사용자 제공.
- **규칙 해석**: ×3은 대공포의 일반 공격에서 **원래 대상**이 활성 비행일 때 최종 피해(방어·비행 반감 후, 치명타 배수 전)에 적용 — 치명타 2배·방전 3배와 같은 "최종 피해 배수" 방식. 쉴더가 비행 대상을 막으면 쉴더가 3배 묶음을 받음(기존 쉴더 이전 규칙). 대공포가 방전·망각·봉인이면 무효. 원거리 유닛은 반격하지 않으므로 자신의 공격에만 적용. 전력 소모가 없어 `isScience: false`.
- **수정**:
  - 규칙: `AntiAircraftGunRules.cs`(+`.meta`), `DamageResolutionRules`에 선택 인자 `targetMultiplier`와 `GetTargetDamageMultiplier`, `AttackService` 일반 공격 3곳(직접·쉴더 없는 묶음·쉴더 이전용 원래 대상 묶음), `AiPositionEvaluator` 공격 평가 1곳. 다른 공격자는 항상 1.
  - 데이터: `cards.json`(95종), `CardDatabaseValidator.ValidateAntiAircraftGun`.
  - Unity: `Assets/Unit/AntiAircraftGun/`(Idle 8·Attack 5·BeAttacked 2·Death 7 PNG/`.anim`, `AntiAircraftGun.controller`), `Cards/AntiAircraftGun.asset` + 카탈로그(91), VFX `Resources/Project333/Units/AntiAircraftGun/Shell`(128px×2)·`FlakBurst`(256px×7).
  - 연출: `AntiAircraftGunPresentationAssets`·`AntiAircraftGunShell` — Attack 1프레임(1/12초)에 포구(셀 0.848, 0.666)에서 발사, 직선 + 최고 0.08칸 사인 상승의 거의 일직선 경로(거리 비례 0.10–0.28초), 대상 피격점 0.08칸 위 대공 폭발 16fps, 폭발 시 피해 표시. `BattleBootstrapper` 연결(예상 시간, 원거리 넛지 생략).
  - 테스트: `AntiAircraftGunTests`(메타·강화·에셋, 비행 대상 60 피해, 지상 대상 20, 망각 시 20), `AntiAircraftGunShellTests`(시트, 거의 직선 경로, 타이밍), 목록/개수 갱신(유닛 44·에셋 42, 카드 95/카탈로그 91/고유 91, 강화 목록).
  - 문서: `battle_rules.md`·`card_catalog.md`·`card_details.md`(89번)·`unit_races.md`·`card_authoring_checklist.md`.
- **검증**: 서버·AiChecks Release 빌드 오류 0. 격리 EditMode 19개 클래스 415개 중 3개 실패 — 모두 **기존 실패**로 이번 변경과 무관: `DamageTypeResolutionTests`의 레드 드래곤 2개(테스트는 공격력 40 기준인데 `cards.json`의 RedDragon 공격력은 HEAD부터 50), `CriticalHitTests.TurnStart_FirewallAndFalloutRevealHiding(False)`(기대 90/실제 80). 대공포 테스트 수정 후 재실행(`aag_card2.xml`, 대공포·비행·살수·검증기 6개 클래스) **157/157 PASS**. 미검증: Play 모드 연출·실기기, 서버 배포. 커밋 없음.
- **후속 필요**: 위 기존 실패 테스트 3개는 현재 카드 수치와 맞지 않음(레드 드래곤 공격력 50 등) — 테스트 기대값 갱신 여부를 사용자 확인 후 정리.

## 2026-11-25 — 대구경 대공포 Death 스프라이트 (CC-20261125-01)

- **요청**: Death(사용자 "Make Death").
- **생성**: `aa_gun_idle.frame()`에 그을림 색·탄약 상자 생략·포신 절단(snapped) 옵션 추가(기본값은 Idle과 바이트 동일 확인), `aa_gun_sprites.py`에 `death_frames()` → `TempBuild/AAGunPixel/Death.png`(512×512 6컷, 12fps 비반복) + `Death_64.png`: 피격 스파크·즉응탄 상자 화재 → 탄약 유폭 화구·황동 탄피 비산(상자 사라짐) → 불이 포가로 번지고 포신 33°로 처짐 → 포신이 날아가 짧은 잔해만 남아 처지고 전체 그을림 → 불타는 잔해·검은 연기 → 연기 나는 잔해. (포신을 낮게 눕히면 셀 밖으로 나가 절단 처리.)
- `aa_gun_sprites.py`는 이제 Attack/Shell/FlakBurst가 이미 있으면 다시 쓰지 않음(`--overwrite-attack`으로만 재생성, 체크섬 동일 확인).
- **검증**: `after333_pixel_style.py check` PASS(19색). BeAttacked·카드 미작성, `Assets/` 미변경, 커밋 없음.

## 2026-11-24 — 대구경 대공포 Attack 스프라이트와 대공포탄 VFX (CC-20261124-10)

- **요청**: Attack(사용자 "Make Attack").
- **생성**: `aa_gun_idle.py`의 포신 조립에 주퇴(recoil) 옵션 추가(기본값은 Idle과 바이트 동일 확인) + `Tools/Art/PixelStyle/Characters/AAGun/aa_gun_sprites.py`(탱크의 불·연기 함수 재사용) → `TempBuild/AAGunPixel/`:
  - `Attack.png` 5컷 12fps: 준비(포신 43°로 들어 올림·준비등) → 발사(포신·폐쇄기가 축을 따라 3px 후퇴, 축 방향 포구 화염 원뿔, 제퇴기 측면 분출, 받침 흙먼지) → 후퇴 유지(연기 고리, 폐쇄기에서 황동 탄피 배출) → 복좌(포신 전진, 연기 상승, 탄피 낙하) → 복귀(40°, 연기 한 줄기).
  - VFX: `Shell.png`(16 아트 px 셀 = 128px ×2), `FlakBurst.png`(32 아트 px 셀 = 256px ×7, 대상 위 공중 폭발: 흰 섬광 → 검은 대공포 연기 속 화구·파편 줄기 → 검은 연기 구 → 흩어지는 연기). `flak_preview.gif` 검토용(포탄이 포물선으로 올라가 표적 위에서 폭발).
- **기준값(이후 코드 연결용)**: 발사 = Attack 1컷(1/12초), 포구 출구 원본 (54.3, 21.4) = 셀 정규화 (0.849, 0.665). 미리보기 기준 포물선 비행 약 0.38초(두 칸 위로 정점), 폭발 16fps를 대상 피격점 약 0.2칸 위에.
- **검증**: Attack(16색)·Idle(13색) PASS, Shell/FlakBurst는 `--vfx`에서 셀 크기만 불일치(의도한 작은 셀). `Assets/` 미변경, 커밋 없음.

## 2026-11-24 — 대구경 대공포 Idle 스프라이트 (CC-20261124-09)

- **요청**: 사용자 참고 사진(2차대전 중대구경 대공포 계열)으로 대구경 대공포 Idle.
- **생성**: `Tools/Art/PixelStyle/Characters/AAGun/aa_gun_idle.py` → `TempBuild/AAGunPixel/Idle.png`(512×512 4컷, 12fps) + `Idle_64.png`. 오른쪽 보기, 탱크·장갑차와 같은 초록 계열: 십자형 사격 받침(측면 받침대·잭 패드), 중앙 받침대, 높은 포가(포이 보스·리벳 리브), 핸들 휠, 사수 좌석, 하늘로 약 40° 든 긴 포신(강철색 주퇴 실린더·포신 칼라·포구 제퇴기·포가 뒤 폐쇄기), 평형기 지지대 2개, 받침 위 즉응탄 상자(황동 탄피). Idle: 포신이 하늘을 살피듯 고각 39/40/41/40°, 고저 핸들 회전, 준비등 점멸. 그림 영역 약 55×43 아트 px.
- **검증**: `after333_pixel_style.py check` PASS(13색). 하단 여백 2px. Unity/카드 미작성, `Assets/` 미변경, 커밋 없음.

## 2026-11-24 — 장갑차 카드 추가와 애니메이션 연결 (CC-20261124-08)

- **요청(사용자 확정)**: 이름 `장갑차`, CardId `ArmoredVehicle`, 과학문명 커먼 유닛, 전력 3, 15/35, 근거리 물리, 방어 20/0, 이동 가능, 기계, 특수효과 전력 소모:1, 효과 없음, 표준 강화(Lv.13 19/44), 드래프트·보상 On. 사용자 수정 애니메이션(Attack 6·Death 7컷)과 사용자 제작 BeAttacked(2컷) 연결. 카드 이미지 `CardArtwork/ArmoredVehicle.png`는 사용자 제공(미추적, Editor import 시 처리).
- **수정**:
  - 데이터/규칙: `cards.json`(94종), `ArmoredVehicleRules.cs`(+`.meta`), `CardDatabaseValidator.ValidateArmoredVehicle`. 강화는 기본 유닛 규칙.
  - Unity: `Assets/Unit/ArmoredVehicle/`(Idle 4·Run 4·Attack 6·BeAttacked 2·Death 7 PNG/`.anim`, `ArmoredVehicle.controller` = Assassin의 5상태 구조에 새 클립), `Cards/ArmoredVehicle.asset`(근거리) + 카탈로그(90). 근접 공용 연출(이동 중 Run → 접촉 후 Attack)을 그대로 사용, 전용 코드 없음.
  - 테스트: `ArmoredVehicleTests`(메타·강화·에셋·Run 반복·Attack 6/Death 7컷), 목록/개수 갱신(`CardUpgradeRulesTests`, `UnitRaceTests` 유닛 43·에셋 41, `OwnedCardsPresentationTests`, `ExplosiveReactiveArmourRegistrationTests` 94/90/고유 90).
  - 문서: `battle_rules.md`·`card_catalog.md`·`card_details.md`(88번)·`unit_races.md`·`card_authoring_checklist.md`.
- **검증**: 서버 Release 빌드 오류 0. 격리 EditMode(`apc_card.xml`, 9개 클래스) **315/315 PASS**. 미검증: Play 모드 연출·실기기, 서버 배포. 커밋 없음.

## 2026-11-24 — 장갑차 Idle·Run·Death 스프라이트 (CC-20261124-07)

- **요청**: 사용자가 Attack을 수정(6컷: 준비 자세 2컷 유지 후 돌진)한 상태에서 Idle·Death·Run 추가.
- **생성**: `armored_car_sprites.py`에 자세 옵션(안테나 흔들림·포탑 오프셋/제거·그을림 색·바퀴 펑크) 추가 → `TempBuild/ArmoredCarPixel/`:
  - `Idle.png` 4컷 12fps: 공회전 — 차체 1px 떨림, 배기 연기, 안테나 흔들림.
  - `Run.png` 4컷 12fps 반복: 바퀴 회전, 차체 출렁임·앞 숙임, 바퀴 뒤 흙먼지, 짧은 속도선, 안테나 뒤로 젖힘, 배기.
  - `Death.png` 6컷 12fps 비반복: 피격 스파크·엔진 화재 → 내부 폭발로 포탑이 들림 → 화구 속 포탑이 뒤로 날아감 → 바퀴 펑크로 내려앉은 그을린 차체(포탑 없음) → 불타는 잔해·검은 연기 → 연기 나는 잔해. 불·연기는 탱크와 같은 함수 사용.
  - 사용자 수정 `Attack.png`는 `--overwrite-attack` 없이는 덮어쓰지 않음(체크섬 동일 확인).
- **검증**: Idle(13색)·Run(16색) PASS, Death WARN(외곽선 없는 불·연기 가장자리, VFX 허용 범위). BeAttacked·카드 미작성, `Assets/` 미변경, 커밋 없음.

## 2026-11-24 — 장갑차 Attack(돌진 충돌) 스프라이트 (CC-20261124-06)

- **사용자 결정**: 광선검 로봇(CC-03~05)은 **중단**("그냥 하지마"). 산출물은 `TempBuild/`와 `Tools/Art/.../BladeRobot`, `Tools/Art/HighRes/BladeRobot`에 남아 있으나 사용하지 않음.
- **요청**: 상대에게 돌진해 충돌 공격하는 장갑차의 Attack 애니메이션 스프라이트.
- **생성**: `Tools/Art/PixelStyle/Characters/ArmoredCar/armored_car_sprites.py` → `TempBuild/ArmoredCarPixel/Attack.png`(512×512 5컷, 12fps) + `Attack_64.png`. 오른쪽 보기 차륜형 장갑차(탱크와 같은 초록 계열): 상자형 차체·경사 전면·조종수 관측창·측면 해치·리벳·마킹, 앞코 강철 충각판, 지붕 원격 무장 포탑(기관총), 안테나, 큰 바퀴 4개. 컷: 준비(뒤로 1px·주저앉음·배기 연기) → 돌진(+3px, 앞쪽 숙임, 바퀴 회전, 속도선·흙먼지) → 충돌(+5px, 충각판 앞 섬광·파편, 차체 1px 눌림) → 반동(+2px, 먼지·파편 낙하) → 정지. 근접 유닛이라 대상까지 이동은 전투 코드가 담당.
- **검증**: `after333_pixel_style.py check` PASS(21색). Idle·BeAttacked·Death·카드 미작성, `Assets/` 미변경, 커밋 없음.

## 2026-11-24 — 광선검 로봇 A-111/A-212 그래픽 버전 (CC-20261124-05)

- **사용자 결정**: CC-04의 매끈한 고해상도 일러스트는 원한 것이 아님 — **A-111·A-212 같은 그래픽**(촘촘한 도트 메카)으로. CC-04의 "고해상도 일러스트" 해석은 철회.
- **A-111 실측**: 화면 약 6px = 아트 1px(유료 팩 8배와 다름), 몸 약 28×40 아트 px, 약 180색, 아주 강한 명암(거의 검은 틈 + 밝은 강철), 1px 검정 외곽선, 육중한 메카 실루엣, 금색 건틀릿, 시안 바이저/코어.
- **생성**: `Tools/Art/PixelStyle/Characters/BladeRobot/blade_robot_mech.py`(CC-04 화가 코드를 재사용해 크게 그림 → 아트 격자(54px)로 축소 → 선명화·명암 조정·질감 흔들림 → 54색 포스터화 → 1px 검정 외곽선 → ×6 확대, 512 셀, 하단 2 아트 px 여백) → `TempBuild/BladeRobotMech/BladeRobot_Attack.png`(512×512) + `_x2.png`(A-111과 나란히 비교). 포즈: 런지 베기, 금색 건틀릿 방출구의 시안 광선검과 짧은 궤적, 어두운 강철 몸체·금색 관절·시안 바이저/가슴 코어/정강이 라인.
- **주의**: 이 로봇만 아트 픽셀 6배(A-111과 같음) — 8배 표준과 다름. `Assets/` 미변경, 커밋 없음.

## 2026-11-24 — 광선검 로봇 고해상도 이미지 (CC-20261124-04)

- **사용자 결정**: CC-20261124-03의 8배 도트 버전은 별로 — **이 로봇은 고해상도 그래픽으로 그린다**(픽셀 스타일 가이드의 예외, 이 로봇에 한정). 이번엔 이미지만.
- **생성**: `Tools/Art/HighRes/BladeRobot/blade_robot_hd.py`(Pillow+numpy로 2048px에 그려 1024px로 축소: 판마다 좌상단 조명 그라데이션+경계 있는 그림자 면, 림 라이트, 패널 선, 남색 외곽선, 겹침 접촉 그림자; 시안 바이저·가슴 코어·강조선·광선검·베기 궤적은 가산 발광) → `TempBuild/BladeRobotHD/BladeRobot_Attack.png`(1024×1024 투명 배경) + `_preview.png`(어두운 배경). 포즈: 오른쪽을 향한 런지 베기, 앞팔 방출구에서 광선검, 위에서 내려온 궤적이 칼끝에서 끝남, 바닥 그림자.
- **미정/주의**: 보드 스프라이트(512 셀, 다른 유닛은 도트)로 쓸지 카드 이미지로 쓸지 미정. 코드로 그린 벡터풍 일러스트라 손그림·AI 페인팅 수준의 질감은 아님. `Assets/` 미변경, 커밋 없음.

## 2026-11-24 — 광선검 로봇 이미지 (CC-20261124-03)

- **요청**: 팔에서 광선검이 나와 광선검으로 공격하는 로봇 이미지.
- **생성**: `Tools/Art/PixelStyle/Characters/BladeRobot/blade_robot_concept.py` → `TempBuild/BladeRobotPixel/Concept.png`(512×512 2컷) + `Concept_64.png`. 오른쪽 보기 인간형 전투 로봇(흰/강철 장갑, 어두운 관절, 시안 바이저·가슴 코어, 투구 볏, 앞팔 블레이드 수납부). 0컷 준비 자세(블레이드 수납, 손목 방출구 발광), 1컷 공격 자세(앞다리 런지·뒷다리 밀기, 앞팔을 앞으로 뻗어 방출구에서 흰 코어+시안 광선검 연장, 위에서 아래로 쓸어내린 초승달 궤적). 이후 Idle/Attack 시트의 기준 포즈.
- **검증**: `after333_pixel_style.py check` WARN(12색, 외곽선 없는 광선검·궤적 가장자리 — 무기 끝/VFX 허용 범위). `Assets/` 미변경, 커밋 없음.

## 2026-11-24 — 탱크 발사 효과음 (CC-20261124-02)

- **요청**: 탱크 공격 시 포탄 효과음.
- **생성**: `Tools/Audio/TankCannon/tank_cannon_sound.py` → `TempBuild/TankAudio/CannonFire.wav`(1.4초, 48kHz 스테레오: 크랙·저역 폭음·낮아지는 붐·긴 럼블·약한 메아리 2회, 포성 시작 0.084초 = Attack 발사 프레임 1/12초) → `Resources/Project333/Units/Tank/Audio/CannonFire.wav`(+폴더/`.meta`, A-413 RifleBurst 가져오기 설정).
- **연결**: `TankPresentationAssets.AttackSound`(볼륨 0.5), `TankShell`이 포탄 발사 시작 시 `After333SoundEffects.PlayOneShot`으로 재생, 취소 시 정지, 반격 발사에도 재생. 착탄 폭발음은 AGENTS.md의 공통 피격음(UnitHit) 규칙에 따라 추가하지 않음.
- **검증**: 격리 EditMode `TankTests`·`TankShellTests` **4/4 PASS**(`tank_sound.xml`, 포성 시작 시각 검사 포함). 미검증: Play 모드 청취·볼륨 밸런스.
- **참고(이 작업 범위 밖)**: 작업 중 `A413Rules.PowerCost`·`cards.json`·`A413Tests`의 A-413 비용이 6→5로 바뀐 것을 확인(기록 없는 외부 변경). `CardDatabaseValidator`의 A413 오류 문구("cost exactly 6 power")와 문서(`card_catalog`/`card_details`/`battle_rules`/체크리스트)는 아직 6으로 남아 있음 — 건드리지 않음.

## 2026-11-24 — 탱크 카드 추가와 포탄 VFX 연결 (CC-20261124-01)

- **요청(사용자 확정)**: 이름 `탱크`, CardId `Tank`, 과학문명 언커먼 유닛, 전력 8, 80/80, 원거리 물리, 방어 10/0, 이동 가능, 기계, 특수효과 전력 소모:3, 효과 없음, 표준 강화(Lv.13 84/89), 드래프트·보상 On. 탱크 애니메이션·VFX 연결. Death는 사용자 수정본(8컷, 마지막 2컷 연기 구름) 그대로, 카드 이미지 `CardArtwork/Tank.png`는 사용자 제공(미추적, `.meta`는 사용자 Editor import 시 `Project333CardArtworkImporter`가 처리).
- **수정**:
  - 데이터/규칙: `cards.json`(93종), `TankRules.cs`(+`.meta`), `CardDatabaseValidator.ValidateTank`. 강화는 기본 유닛 규칙.
  - Unity: `Assets/Unit/Tank/`(Idle 4·Attack 5·BeAttacked 2(신규: 장갑 스파크+1px 흔들림)·Death 8 PNG/`.anim`, `Tank.controller`), `Cards/Tank.asset` + 카탈로그(89). VFX 시트 `Resources/Project333/Units/Tank/Shell`(128px×2)·`Explosion`(256px×7).
  - 연출: `TankPresentationAssets`·`TankShell` — Attack 1프레임(1/12초)에 반동 위치 포구(셀 0.844, 0.289)에서 포탄 발사, 거리 비례 직선 비행(0.10–0.26초), 착탄 폭발 16fps. `BattleBootstrapper`: 예상 시간 반영, 원거리 넛지 생략, 착탄 후 피해 표시, 탱크 반격 시 별도 인스턴스로 발사.
  - 도구: `tank_sprites.py`에 BeAttacked 추가, 사용자 수정 `Death.png`는 `--overwrite-death` 없이는 덮어쓰지 않음.
  - 테스트: `TankTests`(메타·강화·에셋·Death 8컷), `TankShellTests`, 목록/개수 갱신(`CardUpgradeRulesTests`, `UnitRaceTests` 유닛 42·에셋 40, `OwnedCardsPresentationTests`, `ExplosiveReactiveArmourRegistrationTests` 93/89/고유 89).
  - 문서: `battle_rules.md`·`card_catalog.md`·`card_details.md`(87번)·`unit_races.md`·`card_authoring_checklist.md`.
- **검증**: 서버 Release 빌드 오류 0. 격리 EditMode(`C:\After333Validation`, `tank_card.xml`, Tank·A413·StealthBomber·강화·종족·검증기 등 12개 클래스) **348/348 PASS**. 새 파일 후행 공백 없음. 미검증: Play 모드 연출·실기기, 서버 배포.
- **남은 일**: 기계+드래프트 On이라 `로봇 공장` 후보·`로봇 합체`·`EMP` 대상에 자동 포함. 커밋 없음.

## 2026-11-23 — 탱크 Attack·Death 스프라이트와 포탄 VFX (CC-20261123-17)

- **요청**: Attack 애니메이션 + 대상에게 포탄을 발사하는 VFX, Death 애니메이션.
- **생성**: `Tools/Art/PixelStyle/Characters/Tank/tank_sprites.py`(`tank_idle.frame()`에 자세 옵션 추가: 포 반동·포탑 이동·처진 포신·불탄 색·안테나/큐폴라/적재함 생략, 기본값은 Idle과 바이트 동일 확인) → `TempBuild/TankPixel/`:
  - `Attack.png` 5컷 12fps: 준비(차체 1px 낮춤) → 발사(포 2px 반동·포탑 1px 뒤로·큰 포구 화염·제퇴기 측면 분출·궤도 앞 흙먼지) → 반동 유지·연기 → 포 복귀·연기 상승 → 복귀(연기 한 줄기).
  - `Death.png` 6컷 12fps 비반복: 피격 스파크·갑판 화재 → 포탑 링 폭발로 포탑이 들림 → 화염 속 포탑이 더 튐 → 포탑이 비뚤게 떨어지고 포신 처짐·차체 그을림 → 불타는 잔해·검은 연기 → 연기 나는 잔해.
  - VFX: `Shell.png`(16 아트 px 셀 = 128px ×2, 예광 포탄), `Explosion.png`(32 아트 px 셀 = 256px ×7, 섬광 → 화구 → 연기). `shell_preview.gif` 검토용.
- **기준값(이후 코드 연결용)**: 포탄 발사 = Attack 1컷(1/12초), 포구 출구 원본 (54, 45.5) = 셀 정규화 (0.844, 0.289)(정정: 처음 기록한 (55, 45.5)/(0.86, 0.29)는 1px 어긋남). 미리보기 기준 비행 0.16초, 폭발 16fps.
- **검증**: Death·Idle PASS, Attack WARN(포구 화염·연기·먼지의 외곽선 없는 가장자리 — VFX 허용 범위), Shell/Explosion은 `--vfx`에서 셀 크기만 불일치(의도한 작은 셀). Unity 에셋·코드 미연결, `Assets/` 미변경, 커밋 없음.

## 2026-11-23 — 탱크 Idle 스프라이트 (CC-20261123-16)

- **요청**: 새 탱크 카드 준비, 먼저 Idle 애니메이션 스프라이트.
- **생성**: `Tools/Art/PixelStyle/Characters/Tank/tank_idle.py` → `TempBuild/TankPixel/Idle.png`(512×512 4컷, 12fps 기준) + `Idle_64.png`. 오른쪽 보기 현대 전차: 초록 차체(사이드 스커트·볼트·전조등), 궤도(링크 무늬, 보기륜 6·기동륜/유도륜), 경사 포탑(조종수 큐폴라·관측창·전술 마킹·후부 적재함·안테나), 포방패·포신·배연기·포구 제퇴기, 후부 배기관. Idle: 궤도 고정, 차체·포탑·포 1px 하강(엔진 진동), 안테나 끝 흔들림, 배기 연기 상승. 그림 영역 약 48×28 아트 px.
- **검증**: `after333_pixel_style.py check` PASS(11색). 하단 여백 2px. Unity 에셋/카드 데이터 미작성(`Assets/` 미변경). 포구 출구는 Idle 0컷 원본 약 (57, 44.5)(정정: 처음 기록한 (57, 39)는 잘못된 값).

## 2026-11-23 — A-413 연사 효과음 후보 제작 (CC-20261123-15, 사용자 청취 대기)

- **요청**: 원래 VFX 기준(6발, 1/24초 간격, 첫 발 1/12초)에 맞는 총소리를 직접 제작. 마음에 들면 Attack 애니메이션(8키)과 사격 간격을 원래(5컷, 1/24초)로 되돌린다.
- **생성**: `Tools/Audio/A413RifleBurst/a413_rifle_burst.py` → `TempBuild/A413Audio/RifleBurst_synth.wav`(절차 합성: 크랙·짧은 저음 펀치·바디·노리쇠 클릭·짧은 잔향·탄피 소리) / `RifleBurst_resampled.wav`(사용자 녹음의 첫 발을 1/24초 간격으로 반복, 마지막 발은 원래 잔향). 둘 다 0.8초, 48kHz 스테레오, 6발이 목표 시각(0.083~0.292초)에 분리되어 찍힘(포락선 확인).
- **수정(사용자 피드백)**: synth의 끝 탄피 소리 제거(총성 6발 부분은 동일, 이후는 잔향만).
- **적용(사용자 선택: synth)**: `Resources/Project333/Units/A413/Audio/RifleBurst.wav`를 synth로 교체(같은 파일·`.meta` GUID 유지). `Attack.anim` 5키(0.4167초)로 되돌림, `A413PresentationAssets` 사격 간격 1/24초·발사 구간 1~3프레임으로 복귀(녹음 간격 상수 제거). 녹음 기반 후보 생성용 원본은 `TempBuild/A413Audio/A-413_recording_trimmed.wav`로 보존(도구 경로 변경).
- **검증**: 격리 EditMode `A413Tests`·`A413BulletBurstTests` **13/13 PASS**(`a413_synth.xml`). 미검증: Play 모드 청취·볼륨(0.45) 밸런스.

## 2026-11-23 — A-413 공격 효과음 (CC-20261123-14)

- **요청**: 사용자 제공 `A-413.m4a`(다운로드 폴더)를 A-413 공격 시 재생.
- **수정**: Unity가 m4a(AAC)를 가져오지 못해 Windows Media Foundation으로 WAV 변환 → 앞 0.091초를 잘라 첫 총성이 Attack 1키(0.083초)에 오도록 하고 1.2초에서 짧게 페이드아웃: `Resources/Project333/Units/A413/Audio/RifleBurst.wav`(+폴더/`.meta`, A-212 SawAttack 가져오기 설정). 녹음의 총성 6발(약 0.0914초 간격)에 맞춰 `A413PresentationAssets` 사격 간격을 녹음 간격으로(6발 이하), `Attack.anim`을 8키(준비→총구 화염 프레임 교대 6회→복귀, 0.667초)로 늘림(스프라이트 시트는 그대로). `A413BulletBurst`가 연사 시작 시 `After333SoundEffects.PlayOneShot`(볼륨 0.45)으로 재생, 취소 시 정지. 반격 연사에도 재생.
- **검증**: 격리 EditMode `A413Tests`·`A413BulletBurstTests`·`StealthBomberMissileTests` **16/16 PASS**(`a413_sound.xml`). 미검증: 실제 Play 모드 청취·볼륨 밸런스.

## 2026-11-23 — A-413(군용 로봇개) 카드 추가와 연사 VFX 연결 (CC-20261123-13)

- **요청(사용자 확정)**: 이름 `A-413`, CardId `A413`, 과학문명 커먼 유닛, 전력 6, 10/10, 원거리 물리, 방어 0/0, 이동 가능, 기계, 특수효과 3연타·전력 소모:1, 효과 없음, 강화 Lv.3·13 ATK +1·나머지 HP +1(Lv.13 12/21), 드래프트·보상 On. 로봇개 애니메이션·VFX 연결. Death는 사용자 수정본(마지막 2컷 연기 구름) 그대로 사용.
- **수정**:
  - 데이터/규칙: `cards.json`(92종, `hitsPerAttack: 3`, `specialEffectText: "3연타\n전력 소모:1"`), `A413Rules.cs`(+`.meta`), `CardLevelStatRules` A413 전용 분기, `CardDatabaseValidator.ValidateA413` + 연타 문구 검사가 `Double/Triple Attack` 외에 `2연타`/`3연타`도 허용(`RequireAnyTextContains`).
  - Unity: `Assets/Unit/A413/`(Idle 4·Attack 5·BeAttacked 2(신규, 1px 밀림+스파크)·Death 6 PNG/`.anim`, `A413.controller`), `Cards/A413.asset` + 카탈로그(88). VFX 시트 `Resources/Project333/Units/A413/Bullet`(128px×2)·`Impact`(128px×5).
  - 연출: `A413PresentationAssets`·`A413BulletBurst` — Attack 1~3컷 총구 화염에 맞춰 연타 수×2발(3연타=6발, 최대 12) 예광탄을 총구(셀 0.71, 0.398)에서 대상 피격점으로 발사, 거리 비례 비행(0.08–0.22초), 착탄 불꽃 20fps. `BattleBootstrapper`: 예상 시간 반영, 원거리 넛지 생략, 마지막 착탄 후 피해 표시, A-413 반격 시에도 별도 인스턴스로 연사.
  - 도구: `robot_dog_sprites.py`에 BeAttacked 추가, 사용자 수정 `Death.png`는 `--overwrite-death` 없이는 덮어쓰지 않음.
  - 테스트: `A413Tests`(메타·에셋·강화 표·3연타 실제 피해 30), `A413BulletBurstTests`, 목록/개수 갱신(`CardUpgradeRulesTests`, `UnitRaceTests` 유닛 41·에셋 39, `OwnedCardsPresentationTests`, `ExplosiveReactiveArmourRegistrationTests` 92/88/고유 88).
  - 문서: `battle_rules.md`·`card_catalog.md`·`card_details.md`(86번)·`unit_races.md`·`card_authoring_checklist.md`.
- **검증**: 서버 Release 빌드 오류 0. 격리 EditMode(`C:\After333Validation`, `a413_card3.xml`, A413·StealthBomber·강화·종족·검증기·툴팁 등 14개 클래스) **377/377 PASS**. 새 파일 `git diff --check` 0. 미검증: 실제 전투 화면 연출(Play 모드)·실기기, 서버 배포.
- **남은 일**: 카드 이미지 `CardArtwork/A413.png` 없음. 기계+드래프트 On이라 `로봇 공장` 후보·`로봇 합체`·`EMP` 대상에 자동 포함. 커밋 없음.

## 2026-11-23 — 군용 로봇개 Attack·Death 스프라이트와 연사 VFX (CC-20261123-12)

- **요청**: Attack 애니메이션 + 대상에게 총알을 연사하는 VFX, Death 애니메이션.
- **생성**: `Tools/Art/PixelStyle/Characters/RobotDog/robot_dog_sprites.py`(Idle 부품 재사용, 같은 원점) → `TempBuild/RobotDogPixel/`:
  - `Attack.png` 5컷 12fps: 준비(몸 1px 낮춤) → 발사A(큰 총구 화염·총 1px 반동·탄피) → 발사B(작은 화염·탄피) → 발사A → 복귀(총구 연기).
  - `Death.png` 6컷 12fps 비반복: 스파크·LED 꺼짐 → 다리 꺾임 → 다리가 접히며 몸체가 바닥에 주저앉음(앞다리 앞으로, 뒷다리 뒤로), 총 마운트 파손·총신 처짐, 연기 상승 → 연기 소멸.
  - VFX: `Bullet.png`(16 아트 px 셀 = 128px ×2, 예광탄), `Impact.png`(128px ×5, 흰 섬광 → 불똥 → 먼지). `burst_preview.gif`는 검토용(공격자→표적 6발 연사).
- **기준값(이후 코드 연결용)**: 총구 = Attack 1·3컷 원본 (46, 37), 셀 정규화 (0.727, 0.414)(좌하단 기준). 발사 1~3컷, 1/24초 간격 6발, 탄 비행 약 0.12초, Impact 20fps.
- **검증**: `after333_pixel_style.py check` Attack(21색)·Death(20색) PASS. Bullet/Impact는 `--vfx` 검사에서 셀 크기(512 기준)만 불일치 — 스텔스 폭격기 Missile처럼 의도한 작은 셀이며 다른 문제 없음.
- **미완료**: Unity 에셋·VFX 런타임 코드(`BattleBootstrapper` 연결)는 카드 CardId가 정해지는 카드 추가 작업에서 함께 연결한다. `Assets/` 미변경, 커밋 없음.

## 2026-11-23 — 군용 로봇개 Idle 스프라이트 (CC-20261123-11)

- **요청**: 등에 총이 합체된 군용 로봇개 애니메이션 스프라이트, 먼저 Idle만. (이후 공격 시 등 총에서 여러 발 사격 VFX 예정)
- **생성**: `Tools/Art/PixelStyle/Characters/RobotDog/robot_dog_idle.py` → `TempBuild/RobotDogPixel/Idle.png`(512×512 4컷, 12fps 기준) + `Idle_64.png`.
- **2차(사용자 피드백 "허접, 개 같지 않음")**: 8배 도트 규칙은 유지하고 큰 유닛 크기(약 42×42 아트 px)로 다시 그림. 개 머리(뾰족 귀 2개, 이마 단차, 각진 주둥이, 검정 코, 입선, 아래턱, 빨간 눈), 목, 패널 이음·통풍구가 있는 초록 장갑 선체, 관절식 다리(허벅지 장갑·무릎/발목 관절·고무 발), 등 기둥 위 기관총(조준경, 소염기)과 탄약통. Idle: 발 고정, 선체·머리·총 1px 하강, 귀 까딱, 눈 깜빡임, 안테나 점멸.
- **3차(사용자 참고 사진: 현대 군용 4족 로봇)**: 개 얼굴 제거, 다리 단축, 네 다리 동일 형태. 긴 상자형 차콜 몸체 + 앞쪽 센서 블록(유리판·렌즈 2개), 손잡이, 원형 고관절 액추에이터, 무릎이 뒤로 꺾이는 다리(굵은 허벅지 아래-뒤, 가는 정강이 아래-앞, 고무 볼 발; 손그림 격자 9×16), 등 위 낮은 마운트의 소총(조준경·소염기)과 탄약통, 뒤쪽 안테나. Idle: 다리 고정, 몸체·액추에이터·총 1px 하강, 상태 LED·안테나 점멸, 렌즈 반짝임 이동. 그림 영역 약 34×28 아트 px.
- **검증**: `after333_pixel_style.py check` PASS(19색). 하단 여백 2px. Unity 에셋/카드 데이터는 아직 만들지 않음(`Assets/` 미변경). 총구는 원본 좌표 x≈45, y≈37–38(Idle 0컷)로 이후 사격 VFX 기준점 후보.

## 2026-11-23 — 스텔스 폭격기 카드 추가 (CC-20261123-10)

- **요청(사용자 확정)**: 스텔스 폭격기 `StealthBomber`, 과학문명 언커먼 유닛, 전력 4, 40/4, 원거리 물리, 방어 0/0, 이동 불가, 기계, 은신·비행·전력 소모:3, 효과 `건물을 공격하면 다시 은신한다.`, 표준 강화(Lv.3/6/9/13 ATK +1·나머지 HP +1, Lv.13 44/13), 드래프트·보상 On. BeAttacked는 사용자 제작(2컷).
- **수정**:
  - 데이터/규칙: `cards.json`(91종), `StealthBomberRules.cs`(+`.meta`), `AttackService` — 실제 대상(환술 반영)이 건물이면 공격·사망 처리 후 생존·효과 미억제 시 `ReenterHiding()`(트랩 취소·유닛/마스터 대상 제외). `CardDatabaseValidator.ValidateStealthBomber`. 강화는 기본 유닛 규칙 그대로.
  - Unity: `Assets/Unit/StealthBomber/`(Idle 4·Attack 5·BeAttacked 2·Death 6컷 PNG + Multiple Sprite `.meta`, `.anim` 4개, `StealthBomber.controller`), `ScriptableObjects/StarterTen/Cards/StealthBomber.asset` + 카탈로그 등록(87종). 미사일 VFX(CC-20261123-09) CardId 일치.
  - 테스트: `StealthBomberTests.cs`(+`.meta`, 메타·강화·보드 에셋·재은신 4케이스), `CardUpgradeRulesTests`·`UnitRaceTests`·`OwnedCardsPresentationTests` 목록, `ExplosiveReactiveArmourRegistrationTests` 카드 수 90→91·카탈로그 86→87.
  - 문서: `battle_rules.md`·`card_catalog.md`·`card_details.md`(85번)·`unit_races.md`·`card_authoring_checklist.md`.
- **영향**: 기계+드래프트 On이라 `로봇 공장` 생성 후보·`로봇 합체`·`EMP` 대상에 자동 포함.
- **검증**: 서버 Release 빌드 오류 0. 격리 EditMode는 처음에 PC 커밋 메모리 부족으로 검증 Unity가 2회 크래시했으나, CC-20261123-13에서 메모리 여유(약 10GB) 확보 후 `StealthBomberTests`·`StealthBomberMissileTests` 포함 실행 **PASS**(이때 누락됐던 `UnitRaceTests` 유닛/에셋 수와 카탈로그 고유 수 단언도 함께 갱신).
- **남은 일**: 카드 이미지 `CardArtwork/StealthBomber.png` 없음. `BodyBounds.asset`은 사용자 Editor가 새 폴더를 import할 때 자동 재생성됨(같은 메모리 위험). 서버 배포 전에는 온라인에 미반영.

## 2026-11-23 — 스텔스 폭격기 Attack·Death 스프라이트와 미사일 VFX (CC-20261123-09)

- **요청**: 사용자가 Idle을 아래로 옮김(아트 4px). Attack·Death와 공격 VFX — 폭격기 밑으로 미사일을 배출하고, 미사일이 목표로 날아가 폭발.
- **수정**:
  - 그림: `stealth_bomber_idle.py` 원점을 사용자 위치(y+4)로 맞춤(재생성 결과가 사용자 Idle과 픽셀 단위로 동일). `stealth_bomber_sprites.py` 신규 → `TempBuild/StealthBomberPixel/` `Attack.png`(5컷·12fps: 폭탄창 문 열림 → 미사일 내려옴 → 3컷에서 투하(기체 1px 반동) → 문 닫힘)·`Death.png`(6컷: 피격 섬광 → 기수 숙임·불 → 급강하·연기 → 지면 충돌 폭발 → 납작한 잔해 → 연기 나는 잔해, 지면선 유지)·`Missile.png`(3컷·24px 원본 셀: 불꽃 깜빡임 2컷 + 연기)·`Explosion.png`(8컷·48px 원본 셀: 섬광 → 불덩이 → 연기). 모두 8배 결·ENDESGA·알파 0/255, `check`는 비행 유닛 하단 여백 경고만. Idle/Attack/Death는 카드·`Assets/Unit` 폴더가 없어 TempBuild에만 둠. 미리보기 `_attack_mock.gif`(근사 합성)·`_death.gif`.
  - VFX: `Missile`·`Explosion`을 `Resources/Project333/Units/StealthBomber/`에 Multiple Sprite(Point) `.meta`와 함께 넣음. `StealthBomberPresentationAssets.cs`·`StealthBomberMissile.cs`(+`.meta`) 신규 — Attack 4번째 컷(0.33초)부터 투하 지점(셀 0.5625, 0.125)에서 0.1초 낙하 → 점화 후 0.36초 곡선 비행(연기 꼬리) → 목표 피격 지점에서 폭발 8컷(16fps). 피해 표시는 명중(약 0.79초)에 맞춤. `BattleBootstrapper`: 일반 공격 경로에 연결, 원거리 앞으로 밀기 생략, 연출 시간 추정에 포함, 연출 취소 등록. **CardId는 임시로 `StealthBomber`** — 카드가 아직 없어 실제 전투에서는 아직 동작하지 않음. 카드 추가 시 ID 확인 필요.
  - 테스트: `StealthBomberMissileTests.cs`(+`.meta`).
- **검증**: 격리 EditMode(`bomber.xml`) `StealthBomberMissileTests`·`HuashanSwordQiPresentationTests`·`SkyBattleshipMuzzlePointTests` 11/11 PASS. 미검증: 카드가 없어 실제 전투(Play Mode) 미확인.

## 2026-11-23 — 스텔스 폭격기 Idle 스프라이트 초안 (CC-20261123-08)

- **요청**: 스텔스 폭격기 유닛 애니메이션 스프라이트 제작, 먼저 Idle.
- **수정**: `Tools/Art/PixelStyle/Characters/StealthBomber/stealth_bomber_idle.py` 신규 → `TempBuild/StealthBomberPixel/Idle.png`(4컷·512 셀, 12fps 기준)·`Idle_64.png`. 위에서 약간 내려다본 전익기(코 오른쪽, 톱니 모양 뒷날개, 먼 날개 밝게·가까운 날개 어둡게, 가운데 등줄기·조종석 유리·등 흡입구), 약 50×27 아트 픽셀로 공중전함과 비슷한 크기, 공중에 떠 있음. 1px 위아래 흔들림 + 뒷날개 배기 깜빡임 + 가까운 날개 끝 빨간 항법등 점멸. ENDESGA 14색 + 검정 외곽선, 알파 0/255. `check` 결과 비행 유닛 하단 여백 경고만. 카드·`Assets/Unit` 폴더는 아직 없음(Assets 미반영).
- **다음**: 사용자 확인 후 Run/Attack/BeAttacked/Death 제작, `Assets/Unit/StealthBomber/` 반영과 카드 연결은 별도 결정.

## 2026-11-23 — 공격력·체력 증가 오러 VFX 픽셀 그림으로 교체 (CC-20261123-07)

- **요청**: 소환물 공격력 증가(빨강)·체력 증가(초록)·둘 다(노랑) 오러가 그래픽적으로 별로 → 색깔별로 다시 제작.
- **수정**:
  - 그림: `Tools/Art/PixelStyle/Vfx/StatIncrease/stat_increase_vfx.py` → `Attack.png`(빨강: 가시 돋친 발밑 폭발 고리 + 양옆 불꽃 혀 + 머리 위로 솟는 ^ 화살표)·`Health.png`(초록: 부드러운 이중 고리 + 양옆 나선 잎 기운 + 떠오르는 + 십자)·`Both.png`(금색: 별빛 고리 + 양옆 빛기둥 + ^·십자·반짝이는 별), 각 10컷·40×52 원본 픽셀 8배(320×416 셀), ENDESGA, 알파 0/255, 외곽선 없음, 끝 컷은 디더로 흩어짐. 고리 뒤쪽 반은 몸 뒤로 숨김. `Resources/Project333/Presentation/StatIncrease/`에 Multiple Sprite(Point) `.meta`와 함께 넣음. 미리보기 `TempBuild/StatIncreaseVfx/_preview_*.png`.
  - 코드: `OccupantStatIncreaseVfx.cs`의 `StatIncreaseQiGraphic`을 코드로 그리던 타원·리본 메시 대신 시트 컷 재생으로 교체(0.62초 동안 10컷). 시트의 몸 영역(원본 x13–27, 발 y44)을 소환물 불투명 몸 영역에 맞춰 크기 조정. 감지·추적·정렬(260, 스탯 표시 아래)·취소 로직과 공개 단계 지표(RippleAlpha 등)는 유지. 기존 미커밋 `Observe` 반환값 변경은 보존.
  - 테스트: `StatIncreaseAuraAssetTests.cs`(+`.meta`, 시트 컷 수·크기·Point 필터·색 구분).
- **검증**: 격리 EditMode(`stat_aura.xml`) `OccupantStatIncreasePresentationTests`(실제 렌더 캡처 포함)·`StatIncreaseAuraAssetTests`·`AttackIncreaseSoundTests` 14/14 PASS. 미검증: Play Mode 실제 전투에서 큰 유닛(드래곤 등) 크기감.

## 2026-11-23 — 폐관수련 마스터 명상 VFX (CC-20261123-06)

- **요청**: 폐관수련 동안 내 마스터가 눈을 감고 앉아 명상, 마스터를 어둡게, 마스터 주위에 초록 기운이 일렁임.
- **수정**:
  - 그림: `Tools/Art/PixelStyle/Vfx/ClosedDoorTraining/closed_door_training_vfx.py` → `Meditate.png`(2컷: 사용자 `Assets/Unit/Master/Idle.png`(12px 결) 기반 — 윗몸을 2칸 내리고 넓은 가부좌 무릎+가운데 모은 손, 눈을 어두운 갈색 감은 눈꺼풀 선으로; 1컷은 Idle 1컷 기반 숨쉬기)·`Aura.png`(6컷·8px 결: 발밑 초록 고리 + 몸 양옆 바깥 불꽃 모양 기운 4갈래 + 떠오르는 점, ENDESGA 초록 6색, 외곽선 없음), 알파 0/255. 마스터 Idle 그림이 바뀌면 스크립트 재실행 필요. `Resources/Project333/StatusEffects/ClosedDoorTraining/`에 Multiple Sprite(Point) `.meta`와 함께 넣음. 미리보기 `TempBuild/ClosedDoorTrainingVfx/_preview.gif`.
  - 코드: `ClosedDoorTrainingVfx.cs`(+`.meta`) 신규 — `IsInClosedDoorTraining`인 동안 마스터 Idle 컷(Idle_0/1)이면 원래 그림을 투명하게 하고 명상 컷을 밝기 0.6으로 같은 셀에 표시, 피격·공격 등 다른 모션은 원래 그림을 0.6으로 어둡게, 초록 기운 10fps 반복. 상태가 끝나거나 사망·소환물 교체·비활성 시 원래 색 복원. `TileTextView`에 `RefreshClosedDoorTrainingVfx` 연결(LateUpdate/Refresh, OnDisable·ClearVisual·사망 취소, OnDestroy 정리).
  - 테스트: `ClosedDoorTrainingVfxTests.cs`(+`.meta`, 시트·Idle 컷 판정).
- **검증**: 격리 EditMode(`closed_door.xml`) `ClosedDoorTrainingVfxTests`·`HidingStatusVfxAssetTests`·`DrainedStatusVfxPresentationTests` 19/19 PASS. 미검증: Play Mode 실제 전투(양쪽 마스터 표시, 피격 시 모습).

## 2026-11-23 — 트랩-미러 필드 발동 VFX (CC-20261123-05)

- **요청**: 상대 유닛이 내 유닛을 공격할 때 내 유닛 앞에 거울 → 파란 빔이 거울로 발사 → 반사되어 상대 유닛에 피해.
- **수정**:
  - 그림: `Tools/Art/PixelStyle/Vfx/MirrorField/mirror_field_vfx.py` → `Mirror.png`(8컷·유닛 격자 512: 유닛 앞(셀 오른쪽, 유리 중심 원본 50,46)에 은테 타원 거울 — 빛줄기 → 반쯤 → 전체·섬광 → 반짝임 2컷 → 반사 섬광 → 금 → 파편, 검정 외곽선)·`Beam.png`(3컷·384×64 늘여 쓰는 파란 빔)·`Hit.png`(4컷·256 파란 착탄 폭발), ENDESGA, 알파 0/255, `check --vfx` PASS. `Resources/Project333/Presentation/MirrorField/`에 Multiple Sprite(Point) `.meta`와 함께 넣음. 미리보기 `TempBuild/MirrorFieldVfx/_mock_in_battle.gif`(근사 합성).
  - 코드: `MirrorFieldVfx.cs`(+`.meta`) 신규 — 0–0.25초 거울 등장, 0.25초 공격자→거울 빔(0.12초에 뻗음), 0.5초 거울 섬광·반사 빔(0.18초에 뻗음), 0.75초 착탄 폭발+거울 금·파편(총 약 1.04초). 공격자가 왼쪽이면 거울·빔 시작점 좌우 반전. `BattleBootstrapper`: `MirrorFieldCue` 추가(반탄강기와 같은 경로: 로컬 `LastAttackResolution`, 온라인 `SourceCoord`), 피해 팝업을 반사 빔 착탄(0.75초)까지 대기. 서버 `CompleteTrapAwareAttackPresentation`: 미러 필드 트랩 이벤트에도 `SourceCoord`(공격 대상 칸) 기록.
  - 테스트: `MirrorFieldVfxAssetTests.cs`(+`.meta`).
- **검증**: 서버 Release 빌드 오류 0. 격리 EditMode(`mirror_vfx.xml`) `MirrorFieldVfxAssetTests`·`MirrorTrapCombatTests`·`ReboundingQiVfxAssetTests`·`ReboundingQiTests`·`TrapCombatLogTests` 66/66 PASS. 미검증: Play Mode·온라인 실제 발동(온라인 거울은 서버 배포 후 표시).

## 2026-11-23 — 트랩-반탄강기 발동 VFX (CC-20261123-04)

- **요청**: 상대 유닛이 내 유닛을 공격할 때 내 유닛에 노란 보호막 → 보호막에서 노란 장풍이 나가 상대 유닛에 피해.
- **수정**:
  - 그림: `Tools/Art/PixelStyle/Vfx/ReboundingQi/rebounding_qi_vfx.py` → `Shield.png`(8컷·유닛 격자 512: 금빛 기막 형성 → 반짝임 → 장풍 발사 섬광 → 깨져 흩어짐, 2px 테두리·짧은 격자무늬)·`Palm.png`(3컷·192: 엄지+네 손가락 손바닥 모양 장풍 + 꼬리 줄기)·`Hit.png`(4컷·256: 착탄 폭발·광선·충격파), 노랑·주황 ENDESGA, 외곽선 없음, 알파 0/255. `Resources/Project333/Presentation/ReboundingQi/`에 Multiple Sprite(Point) `.meta`와 함께 넣음. 미리보기 `TempBuild/ReboundingQiVfx/_mock_in_battle.gif`(근사 합성).
  - 코드: `ReboundingQiVfx.cs`(+`.meta`) 신규 — 보호막 0–8/12초, 5/12초에 장풍 발사, 0.3초 비행, 착탄 후 히트 4컷(총 약 1.0초). `BattleBootstrapper`: `ReboundingQiCue` 추가(로컬은 `LastAttackResolution`의 실제 공격 대상, 온라인은 서버가 `TrapTriggered.SourceCoord`에 넣은 보호 대상 칸), 피해 팝업을 장풍 착탄(0.72초)까지 대기, 연출 길이 추정·취소 정리. 서버 `BattleSession.Traps.CompleteTrapAwareAttackPresentation`: 반탄강기 트랩 이벤트 `SourceCoord`에 공격 대상 칸 기록(기존 트랩 이벤트에선 쓰지 않던 필드, 구버전 서버면 클라이언트는 기존처럼 팝업만).
  - 테스트: `ReboundingQiVfxAssetTests.cs`(+`.meta`).
- **검증**: 서버 Release 빌드 오류 0. 격리 EditMode(`rebound_vfx.xml`) `ReboundingQiVfxAssetTests`·`ReboundingQiTests`·`MirrorTrapCombatTests`·`TrapReturnVfxAssetTests`·`IronDomeVfxTests` 72/72 PASS. 미검증: Play Mode·온라인 실제 발동(온라인 보호막은 서버 배포 후 표시).

## 2026-11-23 — 트랩: 아이언 돔 미사일·폭발 VFX 새로 제작 (CC-20261123-03)

- **요청**: 아이언 돔 발동 시 VFX. 내 마스터를 원거리 공격한 유닛에게 미사일이 날아가 꽂히며 폭발.
- **확인**: 기존 `IronDomeMissileVfx`는 고해상도 `Vfx/IronDome/Missile.png`(1254px, 픽셀아트 아님)가 마스터→공격자로 직선 비행 후 시한폭탄 공용 폭발을 재사용.
- **수정**:
  - 그림: `Tools/Art/PixelStyle/Vfx/IronDome/iron_dome_vfx.py` → `MissileSheet.png`(3컷·256 셀: 흰·회색 동체+빨간 탄두+검정 외곽선, 배기 불꽃 깜빡임 2컷, 연기 1컷)·`Explosion.png`(16컷·512 셀 4×4: 0–1 탄두가 꽂히는 불꽃 → 2–4 화구가 커져 4컷 최대+충격파 고리 → 5–9 연기·파편 → 10–15 연기가 갈라져 사라짐), ENDESGA, 알파 0/255, `check --vfx`(한 줄 배열 기준) PASS. `Resources/Project333/Vfx/IronDome/`에 Multiple Sprite(Point) `.meta`와 함께 넣음. 기존 `Missile.png`는 쓰지 않지만 삭제하지 않음(사용자 결정 필요).
  - 코드: `IronDomeMissileVfx` — 새 시트 사용, 직선 대신 위로 솟았다 내리꽂는 포물선(높이 = 거리×0.3, 30–240) + 진행 방향으로 회전, 배기 깜빡임, 연기 자취 10개, 착탄 후 0.125초 탄두가 몸에 꽂힌 채 흔들림. 기존 타이밍 계약(비행 0.5초, 4컷 최대에서 공격자 사망 시작, 확정 전 0–3컷 유지)은 그대로.
  - 테스트: `IronDomeMissileAssetTests` 새 자산 기준으로 재작성(시한폭탄 폭발 불변 검사 유지), `IronDomeVfxTests` 포물선·새 폭발 경로로 갱신.
- **검증**: 격리 EditMode(`irondome2.xml`) `IronDomeVfxTests`·`IronDomeMissileAssetTests` 15/15 PASS(검증 사본에 사용자 수정 `Assets/Unit/Master/*.png` 동기화 후). 같은 묶음의 `IronDomeRegistrationTests` 3건 실패는 카드 수(63/53 기대 vs 87/83)·카드 아트 크기(1254 기대) 낡은 기대값으로 이번 변경 무관. 미리보기 `TempBuild/IronDomeVfx/_mock_in_battle.gif`(근사 합성). 미검증: Play Mode 실제 전투.

## 2026-11-22 — 신규 중립 언커먼 건물 `랜덤 머신`(`RandomMachine`) 및 턴 시작 당첨 애니메이션 추가 (AG-20261122-04)

- **요청**: 중립 언커먼 건물 `랜덤 머신`(`CardId: RandomMachine`, 골드 3, HP 20, 방어 0/0, 공격·이동 불가, 매 레벨 HP +1, 드래프트·보상 On) 추가. 내 턴 시작 시 마나 33% / 기 33% / 전력 34% 확률로 3 생산. `TempBuild/SlotMachinePixel/new` 스프라이트로 `Idle` / `BeAttacked` / `Death` 및 턴 시작 당첨 자원에 따라 `Win_Mana` / `Win_Qi` / `Win_Power` 애니메이션 재생 완료 후 자원 반영.
- **수정**:
  - **규칙·서비스·데이터**: `RandomMachineRules.cs`(+`.meta`, `Mana 0..32` 33% / `Qi 33..65` 33% / `Power 66..99` 34%, 토큰 `random_machine:mana|qi|power`, Win 클립 1.0초), `TurnStartService.cs`(스레드 안전 난수 인젝션, `GainOccupantResources`에서 생존·효과 미억제 `RandomMachine` 추첨 + `BattleResourceChangeEvent` 및 `BattleAreaSpellEffectEvent` 기록), `AiBattleSimulation.cs`(결정론적 난수 전달), `AiPositionEvaluator.cs`(자원 생산 건물 판정 및 기대 가치 반영), `CardLevelStatRules.cs`(Lv.1~13 매 레벨 HP +1 → Lv.13 0/33), `cards.json`(86종), `CardDatabaseValidator.cs`, `StarterTen/Cards/RandomMachine.asset`(+`.meta`), `StarterTenCardCatalog.asset`(82종), `CardArtwork/RandomMachine.png.meta`.
  - **건물 애니메이션·연출**: `Assets/Building/RandomMachine/`(+`.meta`, `Idle`/`BeAttacked`/`Death`/`Win_Mana`/`Win_Qi`/`Win_Power` 512×512 Multiple Sprite PNG + `.anim` + `RandomMachine.controller`), `TileTextView.cs`(`PlayRandomMachineWinAnimation` / `GetRandomMachineWinAnimationDurationSeconds`), `BattleBootstrapper.cs`(`ResolveAreaSpellEffectId` / `GetSpellEffectDuration` / `PlayRandomMachineWin` / `RestoreRandomMachineIdle` 연결로 로컬·온라인 모두 `Win_*` 1.0초 재생 완료 후 자원 UI 갱신 및 `Idle` 복귀).
  - **테스트·문서**: `RandomMachineTests.cs`(+`.meta`) 신규, `CardUpgradeRulesTests.cs` / `OwnedCardsUpgradeTableDataTests.cs` / `ExplosiveReactiveArmourRegistrationTests.cs` 총량(`86`/`63`/`82`) 갱신, `docs/card_catalog.md` · `docs/card_details.md` · `docs/battle_rules.md` · `docs/antigravity_handoff.md` 동기화.
- **검증**:
  - 서버 Release 빌드: `Project333.PvpServer.csproj`, `Project333.AiChecks.csproj` **오류 0**.
  - 오프라인 회귀: `Project333.AiChecks.dll --opening-gold-only`, `--combat-log-previews-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_randommachine.xml`): `RandomMachineTests`, `RandomBoxTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `OwnedCardsUpgradeTableDataTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests`, `TurnStartServiceTests`, `TurnStartTests` **295/295 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 및 `.meta` 누락 점검 완료. 미검증: Play Mode / 실기기 시각 확인 및 운영 서버 배포. (예약 해제.)

## 2026-11-22 — 신규 중립 언커먼 마법 `랜덤 박스`(`RandomBox`) 및 화면 중앙 개봉 연출 추가 (AG-20261122-03)

- **요청**: 중립 언커먼 마법 `랜덤 박스`(`CardId: RandomBox`, 비용 `FREE`, 대상 없음, 즉시 발동, 강화 불가, 덱 빌딩 On / 랜덤 보상 Off) 추가. 사용 즉시 마나 33% / 기 33% / 전력 34% 확률로 해당 자원 3 획득. `TempBuild/RandomBoxPixel` 스프라이트로 화면 중앙에서 `Idle → Open → Open_Mana / Open_Qi / Open_Power` 순차 연출 재생.
- **수정**:
  - **규칙·서비스·데이터**: `RandomBoxRules.cs`(+`.meta`, `Mana 0..32` 33% / `Qi 33..65` 33% / `Power 66..99` 34%, 결과 토큰 `random_box:mana|qi|power`), `SpellService.cs`(스레드 안전 난수 범위 인젝션·`RandomBoxRules.EffectId` 비지정 즉시 처리 및 `BattleResourceChangeEvent` 기록), `AiBattleSimulation.cs`(결정론적 난수 주입), `cards.json`(85종), `CardDatabaseValidator.cs`, `StarterTen/Cards/RandomBox.asset`(+`.meta`), `StarterTenCardCatalog.asset`(81종), `CardArtwork/RandomBox.png.meta`.
  - **연출·서버 동기화**: `Resources/Project333/Presentation/RandomBox/{Idle,Open,Open_Mana,Open_Qi,Open_Power}.png`(+Point 무압축 `.meta` 6종), `RandomBoxVfx.cs`(+`.meta`, 화면 중앙 `sortingOrder=4908` 비차단 오버레이로 `Idle(0.60s) → Open(0.50s) → Open_{Mana|Qi|Power}(0.80s)` 총 `1.90s` 재생), `BattleBootstrapper.cs`(로컬 플레이어/AI 및 온라인 `SpellCast` 연출·취소 연결), `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`(비지정 `RandomBox` 시전 시 `SpellCast.EffectId`에 당첨 결과 토큰 기록).
  - **테스트·문서**: `RandomBoxTests.cs`(+`.meta`) 신규, `CardUpgradeRulesTests.cs` / `OwnedCardsUpgradeTableDataTests.cs` / `ExplosiveReactiveArmourRegistrationTests.cs` 총량(`85`/`81`/`23`) 갱신, `docs/card_catalog.md` · `docs/card_details.md` · `docs/battle_rules.md` · `docs/antigravity_handoff.md` 동기화.
- **검증**:
  - 서버 Release 빌드: `Project333.PvpServer.csproj`, `Project333.AiChecks.csproj` **오류 0**.
  - 오프라인 회귀: `Project333.AiChecks.dll --opening-gold-only`, `--combat-log-previews-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_randombox.xml`): `RandomBoxTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `OwnedCardsUpgradeTableDataTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests` **246/246 PASS** (`failed=0, skipped=0`).
  - `git diff --check` 및 `.meta` 누락 점검 완료. 미검증: Play Mode / 실기기 시각 확인 및 운영 서버 배포. (예약 해제.)

## 2026-11-22 — 트랩: 리턴 발동 텔레포트 VFX (CC-20261122-27)

- **요청**: 트랩: 리턴 발동 시 VFX. 상대 유닛이 내 마스터를 공격해 Attack 애니메이션이 재생된 뒤 VFX, 공격한 유닛이 하늘색 마나에 둘러싸이고 텔레포트하듯 사라짐.
- **수정**:
  - 그림: `Tools/Art/PixelStyle/Vfx/TrapReturn/trap_return_vfx.py` → `Surround.png`(6컷: 발밑·몸통 마나 고리, 위로 오르는 줄기·반짝임)·`Vanish.png`(6컷: 유닛 키 높이 빛기둥이 가늘어져 선 → 십자 섬광 → 반짝임이 위로 흩어짐), 유닛 격자(64px·8배, 접지 y=61)·ENDESGA 하늘색 5색·외곽선 없음·알파 0/255, `check --vfx` PASS. `Resources/Project333/Presentation/TrapReturn/`에 512 셀 Multiple Sprite(Point) `.meta`와 함께 넣음. 미리보기 `TempBuild/TrapReturnVfx/_preview.png`.
  - 코드: `TrapReturnVfx.cs`(+`.meta`) 신규 — 공격 유닛이 제자리에서 Attack 클립 재생(길이는 유닛 클립, 없으면 0.4초) → 0.5초 동안 마나 고리 + 유닛을 하늘색으로 물들임 → 0.5초 동안 빛기둥과 함께 몸이 세로로 가늘어져(가로 0.6→0) 섬광 프레임에서 사라짐. 취소 시 크기·색 복원. `TileTextView`에 `OccupantVisualRoot` 접근자. `BattleBootstrapper`: 기존 철벽 돔/반응 장갑 방식으로 `TrapReturnCue` 추가(로컬 AI·플레이어 공격의 트랩 취소 경로 `BuildCancelledTrapImpact`, 온라인 `TrapTriggered` 이벤트 모두), 연출 대기·온라인 연출 길이 추정에 포함, 연출 취소 정리. 상대가 내 마스터를 칠 때와 내가 상대 마스터를 칠 때 모두 같은 연출.
  - 테스트: `TrapReturnVfxAssetTests.cs`(+`.meta`).
- **검증**: 격리 EditMode(`trap_return.xml`) 128건 중 126 PASS. 실패 2건 `TrapPresentationTests.OwnMasterInstallIsFreeDuplicateRejectedAndReturnedAttackerSkipsCombatPresentation`·`TrapInputTargetsOnlyOwnMasterAtZeroGoldAndSuppressesDuplicateHints`는 리턴 연출 연결을 되돌린 상태(`trap_baseline.xml`)에서도 똑같이 실패 → 이번 변경 이전부터의 실패(트랩 설치·대상 강조 기대값). 미검증: Play Mode 실제 전투·온라인 대전.

## 2026-11-22 — 천라지망 표식 VFX 새로 제작 (CC-20261122-26)

- **요청**: 천라지망 사용 시 상대 유닛에 표시되는 이미지가 화질이 낮고 별로 → 새 VFX.
- **확인**: 기존 `SpellEffects/CheonraJimangMark.png`는 256×256 정지 이미지(색 약 7천 개, 흐린 가장자리), 장면값 150×180 크기로 늘려 표시(유닛 셀 96보다 큼) → 흐릿함.
- **수정**:
  - 그림: `Tools/Art/PixelStyle/Vfx/CheonraJimang/cheonra_jimang_vfx.py` → `TempBuild/CheonraJimangVfx/Loop.png`(4컷, 6fps 반복) + `_preview.png`. 유닛 격자(64px 원본·8배, 접지 y=61, 중심 x=32)에 맞춘 금빛 밧줄 그물 돔: 7px 간격 마름모 그물, 양옆 늑골, 바닥 쇠추 3개, 꼭대기 매듭에 붉은 天 인장 부적(7×10). 빛이 밧줄을 따라 흐르고 부적이 흔들리며 그물이 1px 조였다 풀림. ENDESGA 8색, 알파 0/255. `check --vfx` PASS. 첫 시안(5px 간격·늑골 5개)은 유닛을 가려 성기게 고침, 십자가처럼 보이던 인장을 天 모양으로 교체.
  - 적용: `Resources/Project333/SpellEffects/CheonraJimangNet.png`(+512 셀 Multiple Sprite·Point `.meta`). `TileTextView`: 천라지망 표식이 새 시트를 6fps로 순환, 표식 크기를 유닛 시각 루트 크기로 맞춰 유닛 셀에 1:1로 겹침(카드별 시각 배율도 따라감). 시트가 없으면 기존 이미지·장면 크기로 대체. 기존 `CheonraJimangMark.png`는 삭제하지 않음(대체용).
  - 테스트: `CheonraJimangNetAssetTests.cs`(+`.meta`).
- **검증**: 격리 EditMode(`cheonra_net.xml`) `CheonraJimangNetAssetTests`·`ScriptedSpellEffectTests`·`HidingStatusVfxAssetTests` 33/33 PASS. 미검증: Play Mode 실제 전투 화면.

## 2026-11-22 — 불사조 공격 화염 브레스 VFX (CC-20261122-25)

- **요청**: 불사조 공격이 허술함 → 공격 시 화염을 뿜는 VFX.
- **수정**:
  - 그림: `Tools/Art/PixelStyle/Vfx/PhoenixFlame/phoenix_flame_vfx.py` → `PhoenixFlameSheet.png`(6컷, 48×16 원본·8배 = 384×128 셀, 왼쪽 부리 입구 x=2 → 오른쪽 대상 출구 x=46, 흰·노랑·주황 불꽃 7색, 외곽선 없음, 알파 0/255): 부리 앞 분출 → 절반 → 대상까지 + 착탄 불꽃 → 흔들림 → 꼬리가 부리에서 떨어짐 → 대상 주변 불씨. `Resources/Project333/Presentation/Phoenix/`에 Multiple Sprite(Point) `.meta`와 함께 넣음. 미리보기 `TempBuild/PhoenixFlameVfx/_mock_in_battle.png`(근사 합성).
  - 코드: `PhoenixPresentationAssets.cs`·`PhoenixFlameBreath.cs`(+`.meta`) 신규(레드 드래곤 브레스와 같은 오버레이 방식, 부리 좌표는 Attack 컷별 실측: 부리 벌린 1–2컷 (0.72, 0.305/0.32), 시작 1/12초·지속 4/12초, 대상 앞 0.45칸에서 멈춰 불길이 보이게, 기존 `RedDragon/FireBreath` 효과음 재사용 0.35). `BattleBootstrapper`: 브레스 공격자 판정을 `IsBreathCard`(레드 드래곤·불사조)로 일반화하고 대기·총 길이·접근 위치·재생을 카드별 helper로 분기(레드 드래곤 값 불변), 반격·접촉 교환 반격에도 불사조 화염, 연출 취소 정리.
  - 테스트: `PhoenixFlameBreathAssetTests.cs`(+`.meta`).
- **검증**: 격리 EditMode(`phoenix_flame.xml`) `PhoenixFlameBreathAssetTests`·`RedDragonPresentationTests` 4/4 PASS, 컴파일 오류 없음. 미검증: Play Mode 실제 전투(불길 길이·높이·접근 거리 체감).

## 2026-11-22 — 공중전함 함포빔 시작 위치를 낮춘 스프라이트에 맞춤 (CC-20261122-24)

- **요청**: 사용자가 공중전함 애니메이션 스프라이트를 낮게 옮겨서 공격 빔 VFX 시작 위치가 함선과 맞지 않음 → 빔 시작 위치 수정.
- **확인**: 생성기(`battlecruiser_sprites.py`) 원본과 비교하니 사용자 `Assets/Unit/SkyBattleship/Attack.png` 6컷 모두 정확히 64px(아트 8px) 아래로 이동(픽셀 일치). 기존 포구 좌표는 원본에선 포구 픽셀, 현재 시트에선 빈칸.
- **수정**: `SkyBattleshipPresentationAssets` 충전 포구 `(460, 312) → (460, 376)`, 발사 포구 `(448, 316) → (448, 380)`(셀 위 기준 픽셀). 테스트 `SkyBattleshipMuzzlePointTests.cs`(+`.meta`) 신규: 각 컷에서 포구 좌표가 불투명 픽셀인지 확인(스프라이트를 다시 옮기면 실패).
- **검증**: 격리 EditMode(`skybattleship_muzzle.xml`) `SkyBattleshipMuzzlePointTests`·`SkyBattleshipCannonPresentationTests` 7/7 PASS. 검증 사본에 SkyBattleship 유닛 폴더·`GreenDragonEarthEruptionVfx.cs` 최신본 동기화. 미검증: Play Mode 실제 전투 화면.

## 2026-11-22 — `살수`(`Assassin`) 공격력 `40 → 25` · `살문주`(`MasterAssassin`) 공격력 `50 → 35` 수정 (AG-20261122-02)

- **요청**: `살문주`(`MasterAssassin`) 공격력을 `35`로, `살수`(`Assassin`) 공격력을 `25`로 수정.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/AssassinRules.cs`, `MasterAssassinRules.cs`, `Resources/Project333/Data/cards.json`, `StarterTen/Cards/Assassin.asset`, `StarterTen/Cards/MasterAssassin.asset`, `CardDatabaseValidator.cs`: `Assassin` 기본 ATK `40 → 25`(표준 강화 Lv.13 `29/19`), `MasterAssassin` 기본 ATK `50 → 35`(표준 강화 Lv.13 `39/29`) 변경 및 검증 기준 동기화.
  - `Assets/Project333/Tests/EditMode/AssassinTests.cs`, `MasterAssassinTests.cs`: 기본 ATK 및 은신 치명타(`25×2=50`, `35×2=70`) 생존 대상 잔여 체력 검증 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/battle_rules.md`, `docs/antigravity_handoff.md`: `살수` `25/10`, `살문주` `35/20` 동기화.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_assassin_atk.xml`): `AssassinTests`, `MasterAssassinTests`, `CardDatabaseValidatorTests`, `OwnedCardsUpgradeTableDataTests`, `OwnedCardsPresentationTests` **152/152 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**. (미검증: Play Mode / 실기기 확인 및 서버 배포, 예약 해제.)

## 2026-12-02 — 보유 카드 상세 창 둥근 모서리·테두리 (CC-20261202-02)

- **사용자 요청**: 상세 창이 허접해 보이므로 모서리를 둥글게 하고 적절한 테두리를 붙인다.
- **수정**: 새 `OwnedCardRoundedSprites.cs`(+meta; 메모리에서 만드는 안티에일리어싱 9-slice 둥근 사각형/테두리 스프라이트, 저장 안 함). `OwnedCardsSceneController.DetailWindow.cs`: 창 반지름 40 + 바깥 8(희귀도 색 어둡게)·안쪽 3(밝은 테두리선) 2색 테두리, 기존 사각 Outline 비활성. 등급 배지·스탯 칸·효과 상자·닫기·진행 막대·좌우 화살표·Level Up 버튼(자체 어두운 테두리)도 둥글게. 테스트 `OwnedCardsDetailWindowTests`에 둥근 창·테두리·스프라이트 투명도 검사 2건 추가. 문서 `owned_cards_ui.md`, `conversation_decisions.md`.
- **검증**: 처음에는 PC 커밋 메모리 부족(페이지 파일 없음)으로 Unity가 3회 중단됐으나, 메모리가 확보된 뒤 CC-20261202-03과 함께 격리 실행·캡처로 확인(아래 항목 참고).

## 2026-12-02 — 보유 카드 상세 창 개선 묶음·케르베로스 특수효과 한글화 (CC-20261202-03)

- **사용자 결정**: 유닛 크기 자동 맞춤, 이미 오른 스탯 `72(66+6)`(강화분 초록), 강화 성공 연출, 배경 그라데이션·안쪽 그림자, 강화 가능 시 버튼 은은한 깜박임, 창 열기·카드 넘기기 애니메이션, 효과 설명 글씨 확대·헤더 강조·키워드/피해 숫자 색, 상태 문구 일시 표시, 카드 종류 칩, 스탯 아이콘 시안. 케르베로스 특수효과 한글화. 상세: [conversation_decisions](docs/conversation_decisions.md), [owned_cards_ui](docs/owned_cards_ui.md).
- **수정**:
  - 새 파일(+meta): `OwnedCardsSceneController.DetailEffects.cs`(자동 맞춤·바닥 그림자·열기/슬라이드·강화 연출·효과음·상태 문구), `OwnedCardEffectTextFormatter.cs`, `OwnedCardVerticalGradient.cs`, `OwnedCardGlowPulse.cs`. `OwnedCardRoundedSprites.cs`에 바깥 발광·안쪽 그림자·타원 그림자 생성 추가.
  - 수정: `OwnedCardDetailModel.cs`(스탯 칸 기본값·강화분, `TypeLabel`), `.DetailWindow.cs`(종류 칩·그라데이션·그림자·버튼 발광·리치 텍스트), `OwnedCardsSceneController.cs`(강화 성공 시 연출·상태 문구), `.Layout.cs`(열기/닫기 연출), `.TutorialPractice.cs`(연습 강화 연출).
  - 데이터: `cards.json` 케르베로스 `specialEffectText` `Triple Attack` → `3연타`(표시 문구만; 에셋은 이미 `3연타`). 서버 배포 시 서버 쪽 `Data/cards.json` 사본도 함께 갱신된다.
  - 아이콘 시안: 만들었으나 사용자 판단으로 폐기·삭제(CC-20261202-04).
  - 테스트: `OwnedCardDetailModelTests`(기본+강화분·종류·케르베로스·서식 4건), `OwnedCardsDetailWindowTests`(스탯 표기·효과 상자·자동 맞춤·발광·상태 문구 5건, PlayMode 열기/강화 연출 2건).
- **검증**: 격리 Unity EditMode(`TestResults/polish_regress.xml`) 관련 14개 클래스 **316건 중 310 PASS / 6 실패**(기존 실패 6건 동일: `OwnedCardsUpgradeTableDataTests` 3·`SummonTrapRegistrationTests` 3). 별도 실행(`polish.xml`) 38/38 PASS. 검증 사본 전용 임시 캡처로 1920×1080·2400×1080 화면 10종 육안 확인(둥근 창·테두리·종류 칩·`26(20+6)` 표기·키워드 색·유닛 맞춤·버튼 발광), 임시 테스트 삭제. Unity 종료 시점에 PC 메모리 부족 로그가 남았으나 결과 저장 이후였다. `git diff --check` 0 경고, 새 `.meta` 누락 0.
- **후속(같은 날)**: 효과 머리글·키워드 굵은 글꼴(`OwnedCardEffectTextFormatter`), 격리 실행 34/34 PASS(`bold.xml`). 사용자 Editor가 `Library/Bee` 손상(빌드 도구 메모리 접근 오류)으로 Play 진입 불가 → 에디터 종료 후 `Library/Bee` 삭제로 복구, 이후 Play 정상(사용자 확인).
- **후속(같은 날)**: 삼각형 무대 꾹 누르기 → 공용 카드 롱프레스 창(`OwnedCardsSceneController.DetailWindow.cs`의 `HoldPreviewArea`, 튜토리얼 제외). 테스트 1건 추가, 격리 실행 84/84 PASS(`hold.xml`: 상세 창·보유 카드·튜토리얼 씬).
- **미검증/주의**: 실기기·사용자 Editor Play 진입 확인(세부 화면은 사용자 확인 중). 클라이언트 변경 + 표시용 `cards.json` 문구. 다른 카드에도 영어 특수효과 문구(`Berserker`, `Endure`, `Double Attack`, 지속 마법 설명)가 남아 있음 — 사용자 결정 필요. 유니크(빨강) 창에서 빨간 Level Up 버튼의 대비가 약함. (예약 해제.)

## 2026-12-02 — 보유 카드 상세 창 가로형 개편 (CC-20261202-01)

- **사용자 결정**: 세로형 강화 창 참고 이미지를 가로형으로 적용. 희귀도별 배경(회/초록/파랑/빨강/노랑) → 등급 영문 → 한글 이름 → 위를 향한 2단계 삼각형(안쪽이 밝음) 가운데 유닛·건물 Idle / 마법 전용 이미지(받기 전 카드 그림) → `Lv.N` → 소속(유닛은 `· 종족`) → `보유 카드 N / 필요` 막대. 스탯 칸 유닛 8·공격 불가 건물 6·마법 비용(+강화 가능 19장 효과 수치, 트랩 비용 0, 서먼 트랩 `발동 비용`), 자원 아이콘. 강화표(뒤집기) 제거, Level Up 버튼 3줄(제목/증가량/서버 골드), 가능할 때만 빨강+화살표, 아니면 회색 `카드 부족`/`골드 부족`/`MAX`/`강화 불가`. 좌우 ‹ › 카드 이동. 결정 기록: [conversation_decisions](docs/conversation_decisions.md).
- **수정**:
  - 새 파일: `Presentation/OwnedCards/OwnedCardDetailModel.cs`(표시 내용 모델, uGUI 무관), `OwnedCardsSceneController.DetailWindow.cs`(배치·렌더·Idle(Animator→투명 SpriteRenderer→Image, 전장과 같은 방식)·화살표), `OwnedCardTriangleGraphic.cs`(+각 `.meta`). 마법 이미지 경로 `Resources/Project333/SpellDetail/<CardId>`.
  - 수정: `OwnedCardsSceneController.cs`(텍스트 상세·ATK/HP 오버레이·서식 함수 제거, 모델 렌더), `.Layout.cs`(모달 레이아웃 → 새 창), `.TutorialPractice.cs`(강조 대상), `OwnedCardsUpgradeTableData.cs`(효과 수치 함수 internal). 삭제: `OwnedCardsSceneController.Flip.cs`(+meta). 씬 `OwnedCards_VSlice.unity`는 미수정 — 예전 강화표 오브젝트는 런타임에 숨김, 새 요소는 Play/materialize 시 생성.
  - 튜토리얼 6단계: 강화표 뒤집기 실습 2개를 Level Up 버튼·보유 카드 막대 설명(다음 버튼 진행)으로 교체, 단계 수·장 시작 위치 불변. `TutorialSession`(대사, `ShowUpgradeTable`/`RestoreCardArtwork` enum 값은 유지·미사용), `TutorialSceneController(.UpgradePractice)`, 연습 강화 상태 문구 `체력 +3`.
  - 테스트: 새 `OwnedCardDetailModelTests`, `OwnedCardsDetailWindowTests`(+PlayMode 진입 Idle 재생 확인) (+meta). `OwnedCardsPresentationTests`·`SummonTrapRegistrationTests`·`TutorialUpgradePracticeTests`·`EditableSceneLayoutTests` 갱신, `OwnedCardsUpgradeFlipTests` 삭제.
  - 문서: `owned_cards_ui.md`(새 절, 뒤집기 절 폐기 표시), `owned_cards_pixel_ui.md`, `tutorial_script_ko.md`, `tutorial_implementation.md`, `editable_scene_layouts.md`, `docs/README.md`, `conversation_decisions.md`.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `TestResults/detailwindow3.xml`) 관련 10개 클래스 **173건 중 167 PASS / 6 실패**. 6건(`OwnedCardsUpgradeTableDataTests` 3·`SummonTrapRegistrationTests` 3: 카드 수 116/113·SummonTrap 그림 해시)은 이전 기준 실행(`maxlv3_baseline.xml`)부터 실패하던 기존 실패로 이번 변경과 무관. 새 테스트(모델·창·PlayMode Idle 재생, 효과 수치 19장 확인) 전부 통과. 검증 사본 전용 임시 캡처 테스트로 1920×1080·2400×1080 화면을 렌더링해 육안 확인(`C:\After333Validation\Captures\OwnedCardDetail_20261202\`, 임시 테스트는 삭제): 이 과정에서 발견한 삼각형 미표시(커스텀 Graphic에 `CanvasRenderer` 누락), 비용 숫자 미표시(Text 세로 Truncate), 버튼 옛 프레임 스프라이트, 일부 라벨 기본 폰트 문제를 수정 후 재확인. `git diff --check` 0 경고, 새 `.meta` 누락 0.
- **미검증/주의**: 클라이언트 전용 변경(서버 재배포 불필요). 실기기·사용자 Editor Play 화면 미확인. 마법 전용 이미지 미수령(카드 그림 대체 표시). (예약 해제.)

## 2026-12-01 — 카드 강화 최대 Lv.3 전환 (CC-20261201-04)

- **사용자 결정**: 최대 레벨 13 → 3. 목표 Lv.1/2/3 비용 카드 3/33/333장 + 계정 골드 3/33/333. 증가량: 표준(마왕·용사 포함) Lv.1 HP+3, Lv.2 HP+3, Lv.3 ATK+3 / A-212·케르베로스·A-413 Lv.1·2 HP+3, Lv.3 ATK+1 / 체력만 오르는 건물 10종+정찰 드론 매 레벨 HP+3 / 강화 가능 마법 19종 매 레벨 효과 수치(피해량)+3. 기존 Lv.4–13 계정 카드는 Lv.0 초기화, 카드·골드 환급 없음(정식 출시 전, 지인 계정만). 새 카드는 강화 가능 여부와 Lv.1–3 증가량을 매번 사용자에게 확인.
- **수정(소스)**:
  - 규칙: `CardUpgradeRules`(MaxLevel 3, 비용표), `CardLevelStatRules`(3종 패턴), 새 Domain `SpellUpgradeRules`(+meta; MaxLevel 3, +3/레벨)를 `CardLevelSpellRules`·`DaehwandanCardRules`·생체 강화제/라이프 인젝터/나노머신/마나포션/체력 포션(벽곡단 공유) 규칙이 사용. `A413Rules`의 Lv.3/13 배열 제거.
  - 표시: `OwnedCardsSceneController.Flip` 강화표 행 수 = MaxLevel+1, 기존 씬에 저장된 13레벨 행·선은 런타임에 숨김(씬 파일 미수정). `DraftOverlayPresenter` 튜토리얼 레벨 clamp, `TutorialSession` 강화 안내 문구 3줄.
  - 서버: `CardUpgradeService` 오류 문구, migration `0027_card_upgrade_max_level_three.sql`(비용 3행 upsert, Lv.3 이상 전이 삭제, Lv.4–13 카드 → Lv.0 + `admin_adjustment` 원장 기록). 임시 PostgreSQL 18 클러스터에서 0001–0026 적용 후 시험 데이터(Lv0/3/4/7/13)로 0027 실행 → Lv.4·7·13만 0, Lv.3 유지, 카드 수 불변, 원장 3행, 재실행 시 추가 변경 없음 확인(클러스터 삭제).
  - 검사 코드: EditMode 테스트 약 80개 파일의 Lv.13·+1/레벨 기대값을 새 규칙으로 갱신. `RunAuthorityChecks/AccountOperationChecks`(33/333 비용·Lv.3 최대 거절·Lv.4 요청 400), `AiChecks` 13개 파일(Daehwandan·ManaCannon·GaebangChief·ElfElder·SkeletonArcher·OrcChieftain·OrcBerserker·Meteor·Earthquake·TimedBomb·Nuclear 등).
  - 문서: AGENTS(강화 규칙 1줄), meta_rules(비용표·증가량·기존 카드 처리), card_catalog(강화 표기·강화 열 43행·주의사항), card_details(상단 변경 안내), tutorial_script_ko, conversation_decisions.
- **검증**: 격리 Unity EditMode 최종 전체 실행(`maxlv3_full3.xml`) **4503건 중 4422 PASS / 81 실패**. 실패 중 79건은 변경 전 기준 실행(`maxlv3_baseline.xml`)에서도 실패하던 기존 실패(애니메이션 자산·카운트 등), 2건(`A212CombatPresentationTests` 공격음 볼륨=1 검사, `SpellCardUsePresentationTests` 파괴된 VFX 참조)은 강화와 무관한 연출 검사로 단독 재실행에서도 같은 성격(볼륨 설정·코루틴 의존)이다. 서버 Release 빌드 오류 0, 격리 `RunIsolatedRunAuthorityChecks.ps1` **132 checks PASS**(`maxlv3_runauthority2.log`). AiChecks `--daehwandan/mana-cannon/gaebang-chief/elf-elder/skeleton-archer/orc-berserker/magic-amplification/opening-gold` PASS. `--orc-chieftain`(오크 광전사 기본 ATK 30 반영 전 기대값), `--meteor/--earthquake/--nuclear`(봉인 대상 회색 0 피드백 규칙 이후 기대값), `--timed-bomb`(카운트다운 식별 검사)는 강화와 무관한 기존 기대값 불일치로 실패 — 미수정.
- **미검증/주의**: Play Mode·실기기 미확인. 운영 적용은 서버(마이그레이션 0027 자동 실행으로 **기존 Lv.4–13 카드 즉시 Lv.0**)와 클라이언트를 함께 배포해야 한다. (예약 해제.)

## 2026-12-01 — 레드 드래곤 턴 종료 피해 테스트 기대값 갱신 (CC-20261201-03)

- **원인**: `DamageTypeResolutionTests.EndTurn_RedDragonEffectUsesMagicDamageType`가 2026-10-08 이전 기본 피해 33 기준 기대값(HP 100 − (33 − 마법방어 6) = 73)으로 남아 계속 실패. 현재 확정 피해 20 기준 결과는 86(마법 방어 6만 적용, 물리 방어 60 미적용 → 마법 판정 정상).
- **수정**: 기대값 73 → 86, 근거 주석 추가. 게임 규칙·코드 변경 없음.
- **검증**: 격리 EditMode(`reddragon.xml`) `DamageTypeResolutionTests` **13/13 PASS**. (예약 해제.)

## 2026-12-01 — 신규 유닛 카드 `크라켄`(`Kraken`) 추가, 분리 공격 이펙트 공용화 (CC-20261201-02)

- **요청(사용자 확정)**: 이름 크라켄, CardId `Kraken`, 중립 언커먼 유닛, 종족 야수(`Beast`), 골드 4, 근거리 물리 ATK 40 / HP 50, 방어 0/0, 이동 가능, 효과 없음, 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1 → Lv.13 44/59), 드래프트 On·보상 On. 사용자가 캐릭터를 512 셀 안에서 1.5배로 그렸고, 셀을 넘는 하얀 공격 이펙트를 `Assets/Unit/Kraken/AttackEffect.png`로 분리 → 프로스트처럼 `BeforeAttack.png` 기준 위치에 재생.
- **수정**:
  - 데이터/자산: `cards.json`(115→116), `CardDatabaseValidator.ValidateKraken`, `Kraken.asset`(+meta, `_affiliation: 3`, `_gold: 4`, `_races: 08000000`), `StarterTenCardCatalog.asset`(112→113). `Assets/Unit/Kraken/` Idle/Run/Attack/Death `.png.meta`(사용자 PNG GUID 유지, 512 슬라이스, 프로스트 기반 — Death 7프레임) + `.anim` + `Kraken.controller`. `CardArtwork/Kraken.png.meta`는 Editor 생성값 그대로(설정 동일). `BodyBounds.asset`에 `Kraken` 46행 추가(격리 Unity 재계산 값, 기존 행 불변).
  - **BeAttacked 없음**: 폴더에 `BeAttacked.png`가 없어 controller에 BeAttacked 상태를 넣지 않음(피격 시 클립 생략, 피격음·숫자는 정상). 그림 추가 시 meta/anim/상태 추가 필요.
  - 이펙트: `FrostAttackEffectVfx`를 공용 `SplitAttackEffectVfx`(+기존 meta GUID 유지 이름변경)로 일반화하고 카드별 `Spec`(리소스 경로·프레임 수·시작 Attack 프레임·전방/위 px)을 `FrostPresentationAssets`/새 `KrakenPresentationAssets`에 둠. `BattleBootstrapper.TryPlayClawSlashVfx`는 `TryGetSpec`으로 두 카드 모두 처리(공격·반격·다단). 런타임 복사본 `Resources/Project333/Units/Kraken/AttackEffect.png`(+4 슬라이스 meta, 폴더 meta).
  - **위치 근거**: BeforeAttack→Attack 변환은 1.5배(기준점 x296, 위에서 y544). 변환한 BeforeAttack 3~6프레임 흰 픽셀과 AttackEffect 1~4프레임이 **전방 68px, 위 16px**에서 픽셀 수까지 100% 일치. Attack 3번째 프레임(2/12초)부터 4프레임, 0.5초에 종료.
  - `Sprite-0007-Sheet.png`(AttackEffect와 동일 파일)·`BeforeAttack.png`는 사용자 파일로 미변경·미사용.
  - 테스트: 새 `KrakenTests`(데이터·강화·자산·클립·카탈로그·카드 그림·이펙트 Spec), `FrostTests` 공용 API로 갱신, `ExplosiveReactiveArmourRegistrationTests`(116/113), `UnitRaceTests`(59/58, Kraken=Beast), `CardUpgradeRulesTests`. 문서: card_catalog(중립), unit_races.
- **검증**: 격리 EditMode(`kraken.xml`) Kraken/Frost/Salamander/Ignis/CardDatabaseValidator/CardUpgradeRules/UnitRace/ExplosiveReactiveArmourRegistration/DamageTypeResolution **275건 중 274 PASS**(실패 1건은 기존 레드드래곤 73/86). 서버 Release 빌드 오류 0, AiChecks `--opening-gold-only` PASS. 미검증: Play Mode. **온라인 적용은 서버·클라이언트 동시 배포 필요**. (예약 해제.)

## 2026-12-01 — 프로스트 1.5배 재생 취소, 공격 이펙트 분리 VFX (CC-20261201-01)

- **요청(사용자)**: 프로스트 보드 애니메이션 1.5배 재생 요청 취소(다른 유닛과 동일 1배). 사용자가 5종 스프라이트의 캐릭터를 512 셀 안에서 직접 1.5배로 키웠고, 셀을 넘는 하얀 공격 이펙트는 `Assets/Unit/Frost/AttackEffect.png`(512×4프레임, 1.5배)로 분리. 원본 참고용 `BeforeAttack.png` 기준 원래 위치에 재생.
- **수정**: `TileTextView` atlasScale 체인에서 Frost 1.5배 제거. `FrostPresentationAssets`의 `BoardScale` 삭제, 이펙트 상수 추가. 새 `FrostAttackEffectVfx`(+meta): Attack 3번째 프레임(2/12초)부터 4프레임 12fps 재생, 프로스트 셀과 같은 크기로 **진행 방향 128px 앞**(세로 0)에 배치, 공격 클립 동안 프로스트 위치를 따라감, 상대 쪽은 좌우 반전, 반격·다단 공격 포함(`BattleBootstrapper.TryPlayClawSlashVfx`). 런타임용 복사본 `Resources/Project333/Units/Frost/AttackEffect.png`(+4 슬라이스 meta, 폴더 meta). 사용자 원본 `Assets/Unit/Frost/*` PNG·meta는 미변경.
- **위치 근거**: BeforeAttack 3~6프레임 흰 픽셀을 1.5배(기준점 x256·바닥) 변환하면 AttackEffect 1~4프레임 전 픽셀이 x+128, y+0에서 100% 일치.
- **BodyBounds**: 사용자 Editor 자동 재계산으로 이미 새 그림과 일치(50행 확인), 추가 변경 없음.
- **검증**: 격리 EditMode(`frostfx.xml`) FrostTests 6 + SalamanderTests 3 **9/9 PASS**. 미검증: Play Mode 화면 확인. 클라이언트 표현만 변경(서버 배포 불필요). (예약 해제.)

## 2026-11-30 — 신규 유닛 카드 `이그니스`(`Ignis`) 추가 (CC-20261130-19)

- **요청(사용자 확정)**: 이름 이그니스, CardId `Ignis`, 판타지 언커먼 유닛, 종족 정령(`Elemental`), 마나 3, 근거리 **마법** ATK 45 / HP 20, 방어 0/0, 이동 가능, 효과 없음, 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1 → Lv.13 49/29), 드래프트 On·보상 On.
- **수정**: `cards.json`(114→115), `CardDatabaseValidator.ValidateIgnis`, `Ignis.asset`(+meta, `_damageType: 2`), `StarterTenCardCatalog.asset`(111→112), `CardArtwork/Ignis.png.meta`. `Assets/Unit/Ignis/` 5종 `.png.meta`(사용자 PNG GUID 유지, 512 슬라이스; **Death 6프레임**이라 트롤 기반에서 7번째 슬라이스·키 제거, 0.5초) + `.anim` + `Ignis.controller`(5상태). `BodyBounds.asset`에 `Ignis`·`unit:Assets/Unit/Ignis` 48행 추가(Unity 재계산 값, 기존 행 불변). 보드 배율은 기본(1배). `Attack.aseprite`는 사용자 작업 파일로 미변경. 문서: card_catalog, unit_races.
- **테스트**: 새 `IgnisTests`(데이터·강화·자산·클립 길이·카탈로그·카드 그림). 갱신: `ExplosiveReactiveArmourRegistrationTests`(115/112), `UnitRaceTests`(58/57, Ignis=Elemental), `CardUpgradeRulesTests`.
- **검증**: 격리 EditMode(`ignis.xml`) Ignis/Frost/Troll/CardDatabaseValidator/CardUpgradeRules/UnitRace/ExplosiveReactiveArmourRegistration/DamageTypeResolution 270건 중 269 PASS(실패 1건은 기존 레드드래곤 턴 종료 73/86). 서버·AiChecks Release 빌드 오류 0, `--opening-gold-only` PASS. 미검증: Play Mode. **온라인 적용은 서버·클라이언트 동시 배포 필요**. (예약 해제.)

## 2026-11-30 — 신규 유닛 카드 `프로스트`(`Frost`) 추가 (CC-20261130-18)

- **요청(사용자 확정)**: 이름 프로스트, CardId `Frost`, 판타지 언커먼 유닛, 종족 **정령**(신규), 마나 3, 근거리 물리 10/40, 방어 0/0, 이동 가능, 효과 `상대에게 피해를 입힌 후, 2턴 동안 빙결시킨다.`, 롱프레스 특수효과 툴팁 `빙결`, 표준 강화(Lv.3/6/9/13 ATK+1, 그 외 HP+1 → Lv.13 14/49), 드래프트 On·보상 On. Idle/Attack/BeAttacked/Run/Death 보드 애니메이션 1.5배. 추가 확인: **반격 피해도 빙결**, **마스터·건물도 빙결**.
- **수정**:
  - 규칙: 새 `FrostRules`(빙결 전역 턴 종료 2회, 실제 피해 >0, 효과 억제 시 미발동). `AttackService`의 모든 공격·반격 피해 지점을 `ResolveAttackHit`로 통합(빙결 부여 + 기존 흡혈 계산). `UnitRace.Elemental = 10`(정령, 보유 카드 화면 표시명 포함).
  - 데이터/자산: `cards.json`(113→114), `CardDatabaseValidator.ValidateFrost`, `Frost.asset`(+meta), `StarterTenCardCatalog.asset`(110→111), `CardArtwork/Frost.png.meta`. `Assets/Unit/Frost/` 5종 `.png.meta`(사용자 PNG GUID 유지, 512 슬라이스 — 트롤과 프레임 수 동일하여 트롤 설정 기반) + `.anim`(12fps, Idle/Run 반복) + `Frost.controller`(5상태). `BodyBounds.asset`에 `Frost`·`unit:Assets/Unit/Frost` 50행 추가(Unity 재계산 값, 기존 행 불변).
  - 연출/UI: `FrostPresentationAssets.BoardScale = 1.5`를 `TileTextView` 보드 배율(지면선 유지)에 연결. 롱프레스 툴팁 `빙결`(보드·카드 미리보기, 블루 드래곤과 같은 문구).
  - 문서: card_catalog, unit_races(정령 확정), special_effects, battle_rules(프로스트 절).
- **테스트**: 새 `FrostTests` 7건(데이터·강화·자산·클립 프레임·카탈로그·카드 그림, 1.5배·툴팁, 공격 빙결, 반격 빙결, 막힌 0·망각 미발동, 마스터·건물 빙결). 갱신: `ExplosiveReactiveArmourRegistrationTests`(114/111), `UnitRaceTests`(57/56, Frost=Elemental), `CardUpgradeRulesTests`(Frost 강화 가능).
- **검증**: 격리 EditMode(`frost.xml`) Frost/CardDatabaseValidator/CardUpgradeRules/UnitRace/ExplosiveReactiveArmourRegistration/OccupantSpecialEffectTooltipCatalog/StunFreezeStatusEffect/LifeStealTarget/Piercing/FlyingDamage/MultiHitCounterattack/Troll/Salamander **438/438 PASS**. 서버·AiChecks Release 빌드 오류 0, `--opening-gold-only` PASS. 추가 실행(`frost2.xml`) 94건 중 4 실패는 기존 문제: `OwnedCardsUpgradeTableDataTests` 3건(카드 수 90/86/25 기대 — 추가 전에도 113/110으로 불일치), `StunFreezeVfxAssetTests` 1건(용사 `BeAttacked_1` 빈 프레임, 양쪽 사본 동일). 미검증: Play Mode/실기기 애니메이션·빙결 육안. **온라인 적용은 서버·클라이언트 동시 배포 필요**(신규 카드). (예약 해제.)

## 2026-11-30 — 샐러맨더 반격 화염 위치 (CC-20261130-17)

- **요청**: 반격할 때도 위치 적용.
- **확인/수정**: 입-화염 정렬은 공격·반격이 같은 배치 코드를 써서 이미 적용됨. 멈춤 거리는 샐러맨더가 움직일 때만 적용됐는데, 반격 시에는 샐러맨더가 제자리이고 공격자가 바로 앞까지 붙어 화염이 공격자 너머로 감 → 레드 드래곤 반격과 같은 방식으로, 반격하는 샐러맨더에게 다가가는 공격자가 같은 거리(`ContactStandoffFraction`, 샐러맨더 칸 크기 기준)에서 멈추게 함(`SalamanderFireBreathVfx.GetCounterMeleeContactPosition`, `BattleBootstrapper` 근접 접근 분기).
- **검증**: 격리 EditMode(`salamander_counter.xml`) Salamander/CounterattackPresentation/RedDragonPresentation/CounterattackIdleRecovery **14/14 PASS**(거리 계산은 기존 양방향 테스트가 담당). 클라이언트 연출만. 미검증: Play Mode. (예약 해제.)

## 2026-11-30 — 샐러맨더 입 기준점 사용자 지정·멈춤 위치 더 가깝게 (CC-20261130-16)

- **사용자 결정**: 입 = Attack 3~4프레임 (x 355, 위에서 421), 화염 시작점 = Fire 1~2프레임 (x 0, 위에서 312). 멈춤 위치를 상대 소환물에 조금 더 가깝게.
- **수정**: `SalamanderFireBreathVfx.MouthX/MouthYFromTop` = 355/421 → `HorizontalOffsetFraction` 355/512, `VerticalOffsetFraction` (312−421)/512. 멈춤 거리 `ContactStandoffFraction` = 화염 본체 중심(`FlameBodyCenterFraction`, 0.480셀) − `ContactCloserFraction` 0.1 = 약 0.38셀(CC-15의 0.654셀 대비 가까워짐).
- **테스트/검증**: `SalamanderTests` 기준점·멈춤 거리 기대값 갱신, 격리 EditMode(`salamander_fire6.xml`) **3/3 PASS**. 겹침 그림으로 화염이 벌어진 턱 안쪽에서 시작하는 것 육안 확인. 클라이언트 연출만. 미검증: Play Mode. (예약 해제.)

## 2026-11-30 — 샐러맨더 Fire.png 5프레임 교체·입 위치 정렬 (CC-20261130-15)

- **요청**: 사용자가 `Assets/Unit/Salamander/Fire.png`를 512×512 5칸(2560×512)으로 수정. 1프레임이 Attack.png 3번째 프레임과 함께 시작, 화염 시작점을 입에 맞추기.
- **수정**:
  - 게임이 실제로 읽는 `Resources/Project333/Units/Salamander/Fire.png`에 사용자 새 그림 복사(GUID 유지). `.meta`에 `Fire_4`(x 2048) 슬라이스 추가, 최대 텍스처 크기 2048 → 4096(2560 폭이 축소되지 않도록).
  - `SalamanderFireBreathVfx`: `FrameCount` 5(12fps, 5/12초), 시작은 기존대로 Attack 3번째 프레임(2/12초). 실측 기준점 — 입: Attack 3~4프레임 (444, 404 위에서), 화염 시작점: Fire 1~2프레임 (0, 312 위에서) → `HorizontalOffsetFraction` = 444/512, `VerticalOffsetFraction` = (312−404)/512. 좌우 반전 시에도 일치. 화염은 시작 순간 위치에 고정(공격 후 샐러맨더가 돌아가도 연기 꼬리가 따라가지 않음).
  - CC-20261130-14의 멈춤 위치 보정은 유지하되 새 그림 기준으로 재계산(가장 큰 불꽃 3프레임 x 26~268, 중심 147 → `FlameBodyCenterFraction` = 0.867 − 109/512).
- **테스트**: `SalamanderTests` — 5프레임 이름·512 크기(축소 없음)·5/12초, `FlameOriginIsPlacedOnTheMouth`(양방향), 멈춤 위치 상수 갱신. 프레임 겹침 그림으로 입-화염 정렬 육안 확인(스크래치 이미지).
- **검증**: 격리 EditMode(`salamander_fire5.xml`) **3/3 PASS**. 클라이언트 연출만. 미검증: Play Mode 실제 재생. 참고: `Assets/Unit/Salamander/Fire.png`(원본 작업 사본)의 `.meta`는 미변경. (예약 해제.)

## 2026-11-30 — 샐러맨더 화염이 대상 너머에서 뿜어지는 문제 (CC-20261130-14)

- **보고**: 샐러맨더 공격 화염이 관통처럼 너무 먼 곳에서 본격적으로 뿜어짐.
- **원인**: 샐러맨더는 일반 근접 접근(대상 칸 기준 30px 앞, 거의 대상 위)을 쓰는데, 화염은 입에서 시작해 본체(Fire.png 3번째 프레임, 512 셀의 x 160~432, 중심 296)가 샐러맨더 중심에서 약 0.89셀 앞에 그려져 대상 몸통보다 반 칸가량 뒤쪽을 태움. 레드 드래곤 등 다른 브레스는 대상 앞에서 멈추도록 별도 접근 위치를 쓰지만 샐러맨더는 빠져 있었음.
- **수정**: `SalamanderFireBreathVfx.GetMeleeContactPosition`/`ResolveMeleeContactPosition` — 화염 본체 중심(`FlameBodyCenterFraction` = 0.8125 + 40/512 셀)이 대상 몸통에 오도록 가로축만 물러서서 멈춤(지면 높이 유지). `BattleBootstrapper` 근접 접근에서 샐러맨더 공격 시 적용. 화염 그림·크기·타이밍은 불변.
- **미변경**: 샐러맨더가 **반격**할 때는 제자리에서 뿜으므로(공격자가 바로 앞까지 붙음) 화염이 여전히 공격자 너머로 갈 수 있음.
- **테스트**: `SalamanderTests.MeleeContact_PlacesTheMainFlameOnTheTargetBody`(양방향, 지면 높이 유지).
- **검증**: 격리 EditMode(`salamander.xml`) Salamander/CounterattackPresentation/RedDragonPresentation **10/10 PASS**. 클라이언트 연출만. 미검증: Play Mode 육안. (예약 해제.)

## 2026-11-30 — 엘프 화살 2종 폭 60 통일 (CC-20261130-13)

- **사용자 결정**: 엘프 장궁수·엘프 장로 화살 모두 폭 60, 높이는 각 스프라이트 비율대로(장궁수 156×60 → 약 23.1, 장로 145×64 → 약 26.5). CC-20261130-12의 장로 43.68을 대체.
- **수정**: `ElfArrowVfx.ScoutArrowBaseWidth`·`ElderArrowBaseWidth` = 60(기존 67.2 / 43.68). 최소 크기 보정은 두 화살 모두 기준 배율 1.
- **검증**: 격리 EditMode(`elf_arrow60.xml`) ElfArrowVfx/ElfElder/ElfLongbowScout **38/38 PASS**. 클라이언트 연출만. 미검증: Play Mode 육안. (예약 해제.)

## 2026-11-30 — 엘프 장로 화살 60% 축소 (CC-20261130-12)

- **요청**: 엘프 장로 공격 화살이 너무 큼 → 60% 크기.
- **수정**: `ElfArrowVfx.ElderArrowBaseWidth` 72.8 → 72.8×0.6(=43.68, 타일 기준 고정 크기, 높이는 스프라이트 비율). 최소 폭 36·최소 높이 14 보정이 작은 화면에서 다시 키우지 않도록 카드 기준 폭 비율(장로 0.65배)만큼 함께 축소. 엘프 장궁수 화살은 불변.
- **검증**: 격리 EditMode(`elf_arrow.xml`) ElfArrowVfx/ElfElder **38/38 PASS**. 클라이언트 연출만 변경. 미검증: Play Mode 육안 확인. (예약 해제.)

## 2026-11-30 — 전투 기록·덱 목록 스크롤 위치가 계속 초기화되는 문제 (CC-20261130-11)

- **보고**: 전투 기록(전투 씬), 덱 목록(덱 빌딩·드래프트 씬)을 내려 읽는 중 읽던 위치가 반복해서 초기화됨.
- **원인/수정**:
  - 덱 빌딩·드래프트 씬 덱 목록(`DraftSceneController`): `RefreshStaticUi`가 3초마다 서버 상태 폴링 등 수십 곳에서 호출되고, 그 안의 `RefreshDeckListViewport`가 매번 무조건 맨 위(`verticalNormalizedPosition = 1`)로 되돌림 → 덱 구성(카드 ID 목록)이 바뀔 때만 맨 위로, 같으면 직전 위치 유지(런타임 덱 패널 포함). 튜토리얼 연습 호출도 덱을 전달.
  - 드래프트 오버레이 덱 목록(`DraftOverlayPresenter.RefreshDeckList`): 재표시·카드 선택 때마다 맨 위로 → 새 덱/줄어든 덱일 때만 맨 위로, 그 외에는 맨 위 기준 픽셀 위치 유지(카드가 추가돼도 읽던 줄 고정).
  - 전투 기록(`CombatLogTextView.SetLog`): 맨 아래를 보고 있을 때만 최신 줄 따라가기는 기존대로. 위쪽을 읽는 중에는 33개 제한으로 맨 위 줄이 지워질 때 그 높이만큼 위치를 보정해 읽던 줄을 고정(`MeasureTrimmedLeadingHeight`), 내용 높이도 새 줄에 맞게 늘림(이전에는 따라가기 때만 늘어나 새 줄에 닿지 못함).
- **테스트**: 새 `ScrollReadingPositionTests`(전투 기록: 오래된 줄이 잘려도 읽던 위치 유지, 추가만 될 때 위치 유지·내용 높이 증가). 덱 목록 수정은 자동 테스트 없음(씬 의존) — 코드 검토만.
- **검증**: 격리 EditMode(`scroll_keep.xml`) ScrollReadingPosition/CombatLogAttackPreview/DeckListCardHoldPreview/DraftSceneVisualStyle/DraftRunRewardLayout/DraftCardRarityAura/BattleCombatLogEntryFormatter **96/96 PASS**. 클라이언트만 변경. 미검증: Play Mode에서 세 목록 실제 스크롤 확인. (예약 해제.)

## 2026-11-30 — 무림맹 총군사: 마스터 포함 오라 + 비용 기 8 (CC-20261130-10)

- **사용자 결정**: 무림맹 총군사 오라(공격력 +20)를 내 마스터에게도 적용, 비용 기 7 → 8.
- **수정**: `MurimGrandStrategistRules.IsRecipient`가 유닛과 마스터 허용(건물·상대 제외 유지), `QiCost = 8`. 효과 문구를 규칙에 맞게 `내 유닛들(마스터 포함)의 공격력+20`으로 변경(`EffectText` 상수, `cards.json`, `MurimGrandStrategist.asset`; 검증기가 상수와 대조). 마스터도 같은 상태 보기 경로로 버프가 전송되어 온라인 표시 가능. 문서: card_catalog, card_details.
- **테스트**: `MurimGrandStrategistTests` 비용 8·문구, 오라 테스트에 마스터 +20/중첩 +40/출처 제거·망각 시 복귀 확인, 새 `Aura_OnMasterSurvivesOnlineStateViewProjection`.
- **검증**: 격리 EditMode(`mgs_master.xml`, `mgs_master2.xml`) MurimGrandStrategist/CardDatabaseValidator/CardUpgradeRules/UnitRace/OrcChieftain/Sangun/OrcChieftainTooltip 전체 PASS(최종 88/88 재실행 포함). 서버 Release 빌드 오류 0. **온라인 반영은 운영 서버 배포 필요**(규칙·비용은 서버 판정). 미검증: Play Mode. (예약 해제.)

## 2026-11-30 — R-320 수리 후 BeAttacked·수리 회복 기록 중복 수정 (CC-20261130-09)

- **보고**: R-320 액티브 수리 후 R-320이 BeAttacked를 재생하고, 전투 기록에 수리 회복이 두 번 보임.
- **원인 1 (온라인)**: `BuildOnlineImpactAnimationRequest`는 피해 패킷이 없는 효과일 때 원본 이벤트의 `TargetCoord`를 "피해 받음"으로 넣는 대체 처리가 있는데, R-320 수리 이벤트의 첫 대상이 R-320 자신의 칸이고 수리가 제외 목록에 없어 R-320이 BeAttacked. 로컬 경로는 재현 결과 영향 없음. **수정**: 제외 목록에 `R320Rules.RepairEffectId` 추가.
- **원인 2**: 서버는 회복 기록을 1건만 남기지만, 클라이언트가 액티브 발동 줄을 `…전력 1 소모, 같은 열 기계 종족 체력 20 회복`으로 표시해 실제 회복 줄(`…HP 회복 (5→25)`)과 겹쳐 두 번처럼 보였고, 회복이 최대 체력에 막히면 "20"도 틀림. **수정**: `CombatLogFormatter.FormatActiveEffect`의 R-320 문구를 `…액티브 발동: 전력 1 소모`로 줄이고 실제 회복은 회복 줄 하나로만 표시.
- **테스트**: `R320Tests` 발동 문구 기대값 변경, 새 `OnlineRepair_HasNoDamageImpactOnR320OrTheHealedRobot`.
- **검증**: 격리 EditMode(`r320_fix.xml`) R320/PowerPlant/GigaFactory/BattleCombatLogEntryFormatter/CombatLogAttackPreview **77/77 PASS**. 서버 Release 빌드 오류 0(서버는 이 문구를 쓰지 않음 — 클라이언트만 변경, 재배포 불필요). 미검증: Play Mode/온라인 육안 확인. (예약 해제.)

## 2026-11-30 — 오크 대족장·오크 주술사 버프 툴팁 이름 (CC-20261130-08)

- **보고**: 오크 대족장 버프를 받은 소환물의 롱프레스 아래쪽 툴팁에 `OrcWarchief`(CardId)가 표시됨.
- **원인/수정**: `OccupantStatusTooltipCatalog.SourceName`의 버프 출처 이름표에 오크 대족장이 없어 CardId로 대체 표시. `OrcWarchiefRules.DisplayName`(오크 대족장)·같은 문제가 있던 `OrcShamanRules.DisplayName`(오크 주술사) 추가, 두 오라도 오크 족장처럼 출처가 여럿이면 `×n` 합산 표시.
- **테스트**: `OrcChieftainTooltipTests.WarchiefAndShamanAurasShowKoreanNames`(`오크 대족장: 공격력 +30`, `오크 대족장 ×2`, `오크 주술사`).
- **검증**: 격리 EditMode(`warchief_tooltip.xml`) OrcChieftainTooltip/OccupantStatusTooltipCatalog/OrcWarchief/OrcShaman **28/28 PASS**. 클라이언트 문구만 변경. (예약 해제.)

## 2026-11-30 — 액티브 버튼 확대 (CC-20261130-07)

- **요청**: 액티브 버튼이 작음(AG-20261128-04에서 턴 종료 버튼과 같은 화면 크기로 맞춘 뒤에도).
- **수정**: `BattlePlayerInputController`에 `[SerializeField] _activeEffectButtonSizeMultiplier`(기본 `1.5`, 최소 0.1) 추가 → 버튼 크기 = 턴 종료 버튼 화면 크기 × 배율. 씬을 저장하면 Inspector 값이 코드 기본값보다 우선한다(씬 YAML은 수정하지 않음).
- **테스트**: `BattlePlayerInputControllerTests` 실제 `Battle_VSlice.unity` 크기 검사를 "턴 종료 버튼 × 배율(>1)"로 변경.
- **검증**: 격리 EditMode(`active_btn_bigger.xml`) `BattlePlayerInputControllerTests` **37/37 PASS**. 클라이언트만 변경. 미검증: Play Mode 육안 확인. (예약 해제.)

## 2026-11-30 — 뱀파이어 흡혈 문구 변경 + 발전소 액티브 애니메이션 (CC-20261130-06)

- **뱀파이어 문구**: `specialEffectText` → `흡혈: 공격·반격 계산 후 공격한 유닛에게 실제로 입힌 피해만큼 회복한다.` (`cards.json`, `Vampire.asset`, `Project333DraftPoolExpansionGenerator`, card_details 2곳). 검증기는 `흡혈` 포함만 확인.
- **발전소 액티브 애니메이션** (사용자 제공 `Assets/Building/PowerPlant/Active.png`, 2048×512 = 512 셀 4프레임, Idle과 같은 폭·접지선):
  - 자산: `Active.png.meta`를 Idle과 같은 Sprite Multiple 4분할(`Active_0..3`, 기존 GUID 유지)로 설정, 새 `Active.anim`(12fps, 4프레임+마지막 유지 = 5/12초, 루프 없음) + `.meta`, `PowerPlant.controller`에 `Active` 상태 추가(기존 상태·기본 Idle 불변). 카드 `PowerPlant.asset`이 이 컨트롤러를 직접 참조.
  - 재생: `TileTextView.PlayActiveAnimation`이 ScoutDrone Scan의 1회 재생→Idle 복귀 처리를 공유(`PlayOneShotThenIdle`, 다른 동작 시 즉시 취소). `PowerPlantRules.ActiveAnimationStateName/DurationSeconds`. `BattleBootstrapper.PlayActiveEffectAnimation`이 발전소만 재생(점유자·VisualRuntimeId 확인), 호출: 로컬 내 액티브 사용 후, 로컬 AI 액티브 후, 온라인은 새로 도착한 `ActiveEffectActivated` 전투 기록(양쪽 좌석, 기존 서버가 이미 전송) — 첫 상태·재접속·기록 전체 교체 때는 재생 안 함. **서버 변경·재배포 불필요**.
- **테스트**: 새 `PowerPlantActiveAnimationTests` 2건(Active 상태·비루프·Active.png 4프레임·길이, 기존 상태 목록·기본 Idle 유지).
- **검증**: 격리 EditMode(`powerplant_active.xml`) PowerPlantActiveAnimation/PowerPlant/ScoutDrone/R320/GigaFactory/CardDatabaseValidator/VampireEffect/BoardAnimatorControllerPlayback/CardDefinitionAsset/OccupantSpecialEffectTooltipCatalog/StarAbsorbingTome **179/179 PASS**. 서버 Release 빌드 오류 0. 미검증: Play Mode에서 실제 재생 육안 확인(로컬·온라인). (예약 해제.)

## 2026-11-30 — 연출 테스트 5종 실패 정리 (CC-20261130-05)

- **요청**: Firewall/TimedBomb/ReactiveArmourVfx/RedDragonEndTurnFlames/TrapPresentation 테스트 실패 해결. 모두 테스트 코드만 수정(런타임 변경 없음).
- **원인과 수정**:
  - `BuildOnlineAnimationGroups`에 선택 인자 `currentState`가 추가되어 1인자 리플렉션 호출이 실패 → 5개 파일 모두 `null` 2번째 인자 전달.
  - `RedDragonEndTurnFlamesVfx.Play`에 선택 인자 `subsetCoords`가 추가됨(11-26) → 리플렉션 호출에 `null` 추가.
  - `ReactiveArmourVfxTests`: .22초 샘플이 프레임 경계(0.12+0.10)에 정확히 걸려 부동소수 오차로 1프레임이 나옴 → 프레임 중간 .27초로 샘플.
  - `TrapPresentationTests` (기존 기대값이 최신 결정과 어긋남): 10-25 결정(트랩은 위로 드래그 설치, 마스터·타일 지정 없음)에 맞춰 설치 경로를 `TryCastPlayerPersistentSpell`로, 입력 테스트를 "타일 강조 없음·대상 없이 시전 가능"으로 변경(이름 `TrapInputUsesUpwardDragAtZeroGoldWithoutTileTargetsAndSuppressesDuplicateHints`). 중복 설치 메시지는 규칙 문구 `같은 트랩이 이미 설치되어 있습니다.`, 실행 횟수 대신 "두 번째 트랩 미설치" 확인. 트랩 리턴 전용 VFX 시퀀스를 기다린 뒤 종료 상태 확인. 반응장갑은 11-23 결정(달려가서 Attack+VFX 후 Death)에 맞춰 Attack 재생·BeAttacked 없음 확인(이름 `ReactiveArmourCanceledAttackRunsAttacksThenDiesWithoutHurt`). 아이언 돔 폭발은 전용 `Vfx/IronDome/Explosion` 스프라이트 경로로 확인.
- **검증**: 격리 EditMode(`five_groups5.xml`) 5개 클래스 + HuanShuTests **139/139 PASS**. (예약 해제.)

## 2026-11-30 — 흡혈: 환술로 아군을 공격해도 회복 (CC-20261130-04)

- **사용자 결정**: 환술 등으로 내 유닛·마스터를 공격해도 흡혈로 회복한다(CC-20261130-02의 아군 제외를 되돌림). 건물 피해 제외는 유지. 툴팁 → `공격·반격 계산 후 공격한 유닛에게 실제로 입힌 피해만큼 회복한다.`
- **수정**: `AttackService.LifeStealEligibleDamage`에서 소유자 조건 제거(건물만 0). 툴팁 2곳·`StarAbsorbingTomeTests` 기대값, `LifeStealTargetTests.HuanShuRedirectToOwnUnit_Heals`(환술로 아군 공격 시 회복)로 변경. 문서: battle_rules, card_catalog, card_details(요약), special_effects(요약표·2.6·관통·7.3).
- **미변경**: 뱀파이어 카드 특수효과 문구 `흡혈: 적 유닛·마스터에게 입힌 피해만큼 체력 회복(건물 제외)`는 요청 범위 밖이라 그대로(이제 "적"이 아군 회복과 어긋남 — 사용자에게 보고).
- **검증**: 격리 EditMode(`lifesteal_ally.xml`) LifeStealTarget/StarAbsorbingTome/OccupantSpecialEffectTooltipCatalog/VampireEffect/HuanShu/Piercing/FlyingDamage **130/130 PASS**. 서버 Release 빌드 오류 0. **온라인 반영은 운영 서버 배포 필요**. 미검증: Play Mode. (예약 해제.)

## 2026-11-30 — 흡혈 툴팁 문구 변경 (CC-20261130-03)

- **사용자 결정**: 소환물 흡혈 툴팁 → `공격·반격 계산 후 적 유닛에게 실제로 입힌 피해만큼 회복한다.` (`OccupantSpecialEffectTooltipCatalog` 2곳, `StarAbsorbingTomeTests` 기대값). 규칙(CC-20261130-02: 적 유닛·적 마스터 피해 회복, 건물·아군 제외)과 뱀파이어 카드 특수효과 문구는 그대로.
- **검증**: 격리 EditMode(`lifesteal_tooltip.xml`) StarAbsorbingTome/OccupantSpecialEffectTooltipCatalog/VampireEffect **40/40 PASS**. 클라이언트 문구만 변경(서버 재배포 불필요). (예약 해제.)

## 2026-11-30 — 흡혈은 적 유닛·마스터 피해만 회복 (CC-20261130-02)

- **사용자 결정**: 흡혈은 건물에 입힌 피해로는 회복하지 않는다. 적 유닛과 적 마스터에게 입힌 피해는 회복한다(마스터 포함 여부는 사용자 확인). 요청 문구 "적 유닛에게만"에 따라 아군(환술로 공격한 내 유닛·마스터, 아군 쪽 관통·쉴더 수령)에게 입힌 피해도 제외 — special_effects 7.3의 미해결 점검 항목이 이것으로 정리됨.
- **수정**: `AttackService.LifeStealEligibleDamage(healer, target, damage)`가 건물·같은 소유자 수령자 피해를 0으로 계산. 직접 피해·쉴더 흡수·초과분·관통·최종 교환·반격 등 흡혈로 들어가는 7곳 모두 적용(흡혈 회복 경로는 `ApplyAttackHitEffects` 하나뿐). 문구: 뱀파이어 `specialEffectText` → `흡혈: 적 유닛·마스터에게 입힌 피해만큼 체력 회복(건물 제외)`(`cards.json`, `Vampire.asset`, `Project333DraftPoolExpansionGenerator`), 소환물 흡혈 툴팁 → `공격·반격 후 생존하면 적 유닛·마스터에게 실제로 입힌 피해만큼 회복한다.(건물 제외)`(2곳, `StarAbsorbingTomeTests` 기대값). 문서: battle_rules, card_catalog, card_details(요약·문구·JSON), special_effects(요약표·2.6·관통 항목·7.3).
- **테스트**: 새 `LifeStealTargetTests` 4건(적 건물 공격 회복 없음, 적 유닛·적 마스터 공격 회복, 환술로 아군 공격 회복 없음). `HuanShuTests` 묶음 테스트의 리플렉션 호출을 2인자로 수정(다른 작업이 `BuildOnlineAnimationGroups`에 선택 인자 `currentState`를 추가함).
- **검증**: 격리 EditMode(`lifesteal_target.xml`) 흡혈 관련 29개 클래스 937건 중 934 PASS. 실패 3: 화염벽 90/80·레드드래곤 턴 종료 73/86(기존 실패), HuanShu 묶음 리플렉션(위 수정 후 `lifesteal_target2.xml` HuanShu+LifeStealTarget 15/15 PASS). 서버 Release 빌드 오류 0. 미검증: Play Mode. **온라인 반영은 운영 서버 배포 필요**. **주의**: `FirewallPresentationTests`·`TimedBombPresentationTests`·`ReactiveArmourVfxTests`·`RedDragonEndTurnFlamesPresentationTests`·`TrapPresentationTests`도 `BuildOnlineAnimationGroups`를 1인자로 리플렉션 호출하므로 선택 인자를 추가한 작업 쪽에서 함께 맞춰야 함(이번 작업 범위 밖, 미수정). (예약 해제.)

## 2026-11-30 — 천살성 마스터 대상 제외 (CC-20261130-01)

- **사용자 결정**: 천살성(`KillingStar`)은 마스터(아군·상대)에게 사용할 수 없다. 문서 표기 "(마스터 제외)".
- **수정**: `KillingStarRules.IsLegalTarget`가 유닛만 허용(시전 `SpellService`, 입력 `BattlePlayerInputController`, AI `AiActionGenerator`가 모두 이 판정을 사용). 카드 문구 `선택한 유닛(마스터 제외)에게 버서커 특성을 부여한다.(기준 HP:부여 당시 HP)` — `KillingStarRules.EffectDescription`, `cards.json`, `KillingStar.asset` 동기화(validator가 상수와 대조). 문서: card_catalog, card_details(사용 대상·JSON), special_effects(2곳), battle_rules, antigravity_handoff.
- **테스트**: `KillingStarTests` 마스터 대상 성공 케이스를 `RejectsOwnAndEnemyMaster`(판정 거부·시전 예외·카드 미소모)로 교체, 유닛 대상 케이스 유지.
- **검증**: 격리 EditMode(`killingstar_master.xml`) KillingStar/KillingStarVfx/CardDatabaseValidator/CardUpgradeRules **172/172 PASS**. 서버 Release 빌드 오류 0. 미검증: Play Mode. **온라인 반영은 운영 서버 배포 필요**(서버가 대상 판정). 이미 마스터에 부여된 진행 중 전투 상태는 그대로 유지됨. (예약 해제.)

## 2026-11-28 — 환술로 내 마스터를 공격할 때 잘못된 회색 0 수정 (CC-20261128-01)

- **보고**: 환술 A-112(60/27)가 상대 마스터를 공격 → 내 마스터로 대상 변경. 회색 0이 먼저 뜨고 이어서 60·반격 3이 표시됨.
- **원인**: 규칙은 정상(재현 결과 60·3 패킷만, 0 패킷 없음). 서버는 `AttackStarted → HuanShuRedirected → DamageApplied…` 순서로 보내는데, 클라이언트 `BuildOnlineAnimationGroups`가 `HuanShuRedirected`를 모르는 이벤트로 보고 묶음을 끊음 → 공격 연출 묶음에 피해가 없어 `QueueBlockedHitPopups` 보조 처리가 회색 0 표시, 반격·피격 모션 누락, 60/3은 별도 묶음으로 표시. 환술 도입 때부터 있던 묶음 문제가 회색 0 추가로 드러남.
- **수정 (클라이언트만, 서버 재배포 불필요)**: 진행 중인 공격 묶음이 있으면 `HuanShuRedirected`를 그 묶음에 포함. `HuanShuTests.OnlineRedirectToOwnMaster_KeepsDamageAndCounterInTheAttackGroup` 추가.
- **검증**: 격리 EditMode(`huanshugroup.xml`) HuanShu/TrapPresentation/TimedBombPresentation/FirewallPresentation/CounterattackPresentation 98건 중 94 PASS. 실패 4건은 기존 TrapPresentation 실패(CC-20261127-04 기준 실행에서도 실패). 미검증: 실제 온라인 Play Mode. (예약 해제.)

## 2026-11-27 — 막힌 피해 0을 버리지 않고 회색 0으로 일관 표시 (CC-20261127-04)

- **사용자 결정**: 피해 0 기록도 버리지 않는다. 공격·광역·주문 모두 막혔다는 것을 회색 `0`으로 일관되게 보여 준다.
- **이전 동작 이유**: 값 팝업은 원래 "HP 변화"만 기록(무적만 예외)했고, CC-20261125-01의 회색 0은 규칙/서버 변경 없이 표시 계층에서 공격 대상만 추정해 보충했기 때문에 광역·주문 0은 빠졌음.
- **수정**: `BattleValuePopupEvent.IsBlocked`(HP 0 감소, 무적·불굴 아님; `HasPresentationValue` 포함), `BattleValuePopupRecorder`가 모든 0 피해를 blocked로 기록(치명타 표시 제외). 클라이언트·서버 `BattleEventDto.IsBlocked`(구 페이로드 false), 서버 `AppendValuePopupEvents` 전달·효과 피해 로그가 blocked 0도 기록, 온라인 좌석 투영 복사. 표시: 모든 cue 경로에서 `QueueBlockedPopup`(회색 0), blocked는 피격음·BeAttacked 없음(로컬/온라인 `DamageApplied`·광역/폭발 충격 제외).
- **테스트**: `EndurePresentationTests`에 blocked 기록/무적·불굴과 비중복 2건. 새 결정과 충돌하던 기대값 갱신: Earthquake/Meteor/FireSpear sealed, MirrorTrap defense, SummonTrap fully protected, OrcChieftain reactor → "팝업 없음" 대신 blocked 0 패킷.
- **검증**: 격리 EditMode 63개 클래스(`blocked.xml`) 1947건 중 1918 PASS. 실패 29 중 19건은 blocked를 끈 기준 실행(`baseline.xml`)에서도 실패하거나 다른 작업 영역(A301 클립/타이밍, 화염벽 90/80, FireSpearPresentation, ReactiveArmourVfx, RedDragonEndTurnFlames 리플렉션, ManaCannon UnitHit, Mana/PlasmaShield 사양, DamageTypeResolution 레드드래곤, TrapPresentation 4건). 9건은 위 테스트 갱신 후 `blocked2.xml` 435건 중 434 PASS(남은 1 화염벽 기존 실패). `CriticalHitTests.AiRecognizesHidingCriticalLethal…`은 대규모 실행에서만 실패하고 작은 실행에서는 PASS(테스트 순서 의존, 이번 변경과 무관으로 판단). 서버 Release 빌드 오류 0. 미검증: Play Mode/실기기. **온라인 반영은 운영 서버 배포 필요**. 문서: damage_numbers. (예약 해제.)

## 2026-11-27 — 온라인에서 치명타·불굴 표시값이 사라지는 문제 수정 (CC-20261127-03)

- **보고**: 운영 서버 재배포 후에도 치명타가 노란 `-n!`로 표시되지 않음.
- **원인**: 클라이언트 `OnlineBattleConnectionTester.ProjectBattleEventsToLocalPerspective`가 서버 이벤트를 내 좌석 기준으로 새 `BattleEventDto`에 필드별로 복사하는데, 새 필드 `IsCritical`·`IsEndureTriggered`를 복사하지 않아 서버가 보낸 값이 버려짐.
- **수정 (클라이언트만, 서버 재배포 불필요)**: 두 필드 복사 추가. `CriticalHitTests.OnlineSeatProjectionKeepsCriticalAndEndureFlags`(양쪽 좌석) 추가.
- **검증**: 격리 EditMode(`critproj.xml`) `CriticalHitTests`+`EndurePresentationTests` 35건 중 34 PASS(화염벽 기존 실패 1). 미검증: 실제 온라인 Play Mode. (예약 해제.)

## 2026-11-27 — HP 1 불굴 발동 시 피해·기록·피격 모션 누락 수정 (CC-20261127-02)

- **보고**: 레드드래곤 턴 종료 화염(마법 20)이 HP 1·불굴 미사용 소림 1대 제자에게 들어갔는데 전투 기록·불굴 기록·BeAttacked 모두 없음.
- **원인**: 피해 판정은 정상(불굴로 HP 1 유지, 불굴 소모). 그러나 기록되는 피해는 실제 HP 감소량(1→1 = 0)이고, `BattleValuePopupRecorder.RecordDamage`는 0 피해를 무적일 때만 남기고 버림 → 표시·로그·연출 전부 누락. 불굴 발동 자체를 기록하는 로그 항목도 없었음.
- **수정 (사용자 결정: 로그 문구 "불굴 발동")**: `DamageResolutionRules.ApplyResolvedDamage`가 불굴 발동 시 `OccupantState.EndureTriggeredByLastDamage` 표시 → 기록기가 1회 소비해 `BattleValuePopupEvent.IsEndureTriggered`(HP 0 감소여도 기록, `HasPresentationValue`). 서버 `AppendValuePopupEvents`가 `IsEndureTriggered` 전달(클라이언트·서버 `BattleEventDto`), 새 로그 항목 `BattleCombatLogEntryType.EndureTriggered = 47`을 `AppendEndureCombatLogs`가 추가 → 클라이언트 포매터 "○○의 △△ 불굴 발동". 클라이언트: 팝업 필터 14곳을 `HasPresentationValue`로 통일, 주황 `불굴` 글자 팝업(`QueueEndurePopup`), 로컬 공격 요청의 피격(`AddImpactIfNeeded`/`AttackerTookDamage`)에 불굴 패킷 반영, 온라인은 `DamageApplied`(0)로 BeAttacked.
- **테스트**: 새 `EndurePresentationTests` 4건(HP1 불굴 0 패킷 기록, HP 감소+불굴 표시와 이후 일반 사망, 불굴 없는 0은 미기록, 로그 문구).
- **검증**: 격리 EditMode(`endure.xml`) 105건 중 102 PASS. 실패 3건은 무관: 화염벽 기존 실패 1, `RedDragonEndTurnFlamesPresentationTests` 2건(다른 작업이 11-26 `RedDragonEndTurnFlamesVfx.Play`에 선택 인자를 추가했으나 테스트 리플렉션이 인자 2개로 호출). 서버 Release 빌드 **오류 0**. 미검증: Play Mode. **온라인 반영은 운영 서버 배포 필요**. 문서: damage_numbers. (예약 해제.)

## 2026-11-27 — 피해 숫자 강약 표현 "적용 안 됨" 보고 대응 (CC-20261127-01)

- **보고**: CC-20261125-01(크기·치명타·막힘 0)이 하나도 적용 안 된 것 같음.
- **확인**: 소스 변경은 모두 남아 있음(TileTextView/BattleBootstrapper/AttackService/DTO/서버). 원인: ① 크기 곡선(10→1배, 100→1.6배)이 실제 피해 범위(대부분 10~50)에서 1.0~1.24배라 체감 불가. ② 사용자는 운영 서버(`https://api.after333.com`, Editor-prev.log)로 대전 중이며 운영 서버는 `IsCritical`을 보내지 않는 배포 전 코드 → 치명타 표시는 서버 배포 전까지 온라인에서 나오지 않음(로컬/튜토리얼 또는 로컬 서버에서만). ③ 11-26 무렵 다른 에이전트의 `FormlessPoisionTests.cs` 컴파일 오류 기간에는 Unity가 이전 어셈블리를 유지(현재 Editor.log에는 오류 없음).
- **수정**: 크기 곡선을 5 이하 1배 → 60 이상 2배 선형으로 강화(`ValuePopupSizeMinAmount/MaxAmount/MaxSizeBonus` = 5/60/1.0; 20→1.27배, 40→1.64배), `DamageNumberStyleTests` 기대값 갱신, docs/damage_numbers.md 갱신.
- **검증**: 격리 EditMode(`dmgsize.xml`) `DamageNumberStyleTests`+`CriticalHitTests` 35건 중 34 PASS(남은 1건 화염벽 기존 실패). 미검증: Play Mode. **남은 일**: 치명타 온라인 표시는 운영 서버 배포(사용자 확인 필요). (예약 해제.)

## 2026-11-25 — 피해 숫자 강약 표현 (CC-20261125-01)

- **사용자 결정**: 피해량이 클수록 숫자 확대, 치명타는 노란 큰 숫자 + 숫자 뒤 느낌표 + 흔들림, 막힌 피해는 회색 숫자 0.
- **수정**:
  - 크기(`TileTextView.ResolveValuePopupSizeMultiplier`): 10 이하 1배 → 100 이상 1.6배 선형, 치명타 ×1.3.
  - 치명타: `BattleValuePopupEvent.IsCritical`(새 선택 인자, 기본 false) + `BattleValuePopupRecorder.RecordDamage(isCritical)`, `AttackService`의 공격자 피해 기록 6곳에 `isCritical` 전달(반격 제외). 온라인: 클라이언트 `BattleEventDto.IsCritical`·서버 `Messages/BattleEventDto.IsCritical`(기본 false, 구 페이로드 호환), 서버 `AppendValuePopupEvents`가 전달, 클라이언트 `BuildOnlineValuePopupEvents`·복제가 복원. 표시: 노란색 `_criticalPopupColor`, `-n!`, 0.4초 흔들림.
  - 막힌 피해(화면 표시만): `BattleBootstrapper.QueueBlockedHitPopups` — 공격 대상(또는 반격당한 공격자)에 피해·무적 기록이 없고 요약상 피해도 없으면 회색 `0`(`QueueBlockedPopup`, 피격음 없음). 일반 공격 연출과 접촉 교환 연출에 적용.
- **테스트**: `DamageNumberStyleTests`(느낌표, 치명타 노랑, 크기 단계·상한·치명타 배율, 흔들림, 회색) 갱신·추가, `CriticalHitTests`(공격 패킷 `IsCritical` 표시, 온라인 이벤트→클라이언트 팝업 전달) 추가.
- **검증**: 격리 EditMode(`dmgnum2.xml`) 72건 중 70 PASS. 실패 2건은 이번 변경과 무관: `ManaCannonCombatPresentationTests…ProjectileImpact`(다른 에이전트가 같은 시간대에 마나 대포 피격음을 효과음 종료 후로 바꿈 — 위 PROGRESS 상단 항목, 테스트는 즉시 재생 기대), `CriticalHitTests.TurnStart_FirewallAndFalloutRevealHiding(False)`(화염벽 턴 시작 피해 90 기대·실제 80, 화염벽 처리 쪽). 서버 Release 빌드 **오류 0**. 미검증: Play Mode/온라인 실제 표시. 문서: damage_numbers. **주의**: 같은 checkout에서 다른 에이전트가 `BattleBootstrapper.cs`를 동시에 수정 중인 흔적이 있음. (예약 해제.)

## 2026-11-24 — A-212 피격음을 톱 효과음 종료 직후로 이동 (CC-20261124-06)

- **사용자 결정**: A-212 공격으로 상대가 피해를 받으면 톱 공격 효과음이 끝난 직후 피격음 재생.
- **수정 (`BattleBootstrapper.PlayContactAttackExchange`, 클라이언트 표시만)**: A-212 톱이 준 피해(공격·반격 모두, `IsA212SawDamageCue`: 출처 RuntimeId/CardId로 판별)는 패킷마다 내던 공통 피격음을 보류하고, 접촉 시작 + 톱 효과음 길이(0.48초) 시점에 피해를 받은 대상마다 1회 재생. 피해 숫자·스파크 타이밍은 그대로. 교환 대기 시간이 톱 효과음 종료 + 0.05초를 포함하도록 `GetContactEffectDuration`(A-212) 보정. 개방 방주 등 다른 접촉 연출은 기존대로.
- **테스트**: `A212CombatPresentationTests.SawDamageHitSoundStartsRightAfterTheSawSoundEnds`(Attack 시작 기준 첫 피격음이 톱 효과음 종료 전엔 없고 직후 0.15초 안에 시작).
- **검증**: 격리 EditMode(`a212hit2.xml`) `A212CombatPresentationTests` **9/9 PASS**, 개방 방주 연출 포함 묶음(`a212hit.xml`)도 새 테스트 측정 기준 수정 외 통과. 미검증: Play Mode 청취. 문서: a212_presentation. (예약 해제.)

## 2026-11-24 — 반격 사망 후 소생한 공격자가 상대 앞에 남는 버그 수정 (CC-20261124-05)

- **보고**: HP 1 스켈레톤이 내 마스터를 공격해 반격으로 죽고 소생했는데, 자기 타일로 돌아가지 않고 내 마스터 앞에 남아 있다가 다음 공격 때 정상화.
- **원인**: 반격으로 죽은 공격자는 접촉 위치에서 Death 후 복귀하지 않는다(CC-20261124-02 결정). 온라인 소생 사망 판정(CC-20261122-21)으로 Death가 재생된 뒤 `TileTextView.TryReviveFromDeathPresentation`이 Idle 자세만 되돌리고 시각 위치는 되돌리지 않음.
- **수정**: 소생/불사조로 다시 일어날 때 `RestoreVisualLayout()`으로 자기 타일 위치를 복원한 뒤 기본 자세 적용(접촉 위치에서 일어난 뒤 바로 자기 칸으로 돌아감, Run 연출 없음).
- **테스트**: `A212CombatPresentationTests.AttackerRevivedAfterLethalCounterStandsUpOnItsOwnTile`(접촉 위치 Death → 소생 상태면 Idle로 원위치) 추가.
- **검증**: 격리 EditMode(`revive_tile.xml`) A-212 연출·소생 테스트 **18/18 PASS**. 미검증: Play Mode/온라인 실제 재현. (예약 해제.)

## 2026-11-24 — 피해 숫자 표시 개선 1차 (CC-20261124-04)

- **사용자 결정**: ThaleahFat 글꼴로 개선안 1~3번 진행(글꼴·테두리·부호, 피해 종류별 색, 튀어나오는 움직임).
- **수정 (`TileTextView`, 클라이언트 표시만)**: 숫자 팝업에 ThaleahFat SDF(`_valuePopupFont`, 기본 Resources 로드, 크기 ×1.5), 공유 외곽선+언더레이 머티리얼 1개, `-n`/`+n` 부호, 물리 주황·마법 보라·고정 회색·회복 초록 색(Inspector 필드), 0.14초 펀치 + 피해 홉/회복 상승, 65% 유지 후 페이드. `무적` 등 한글 팝업은 기존 글꼴 유지. `BattleBootstrapper`의 피해 숫자 호출 5곳이 `cue.DamageType`을 넘김(서버·규칙 무변경). 문서: 새 `docs/damage_numbers.md`.
- **테스트**: 새 `DamageNumberStyleTests` 4건(부호, 글꼴 로드·숫자/부호 글리프, 종류별 색, 움직임 키프레임). 피해 숫자 글자를 비교하던 A-212/A-301/개방 방주/마나 캐논 연출 테스트 기대값을 `-n`으로 갱신.
- **검증**: 격리 EditMode(`dmgnum.xml`) 67건 중 62 PASS. 실패 5건은 기존 stale: A-301 클립 프레임/Death 길이 2건, 화염창 피해 15 기대(현재 데이터 30) 3건, 미수정. 시안 이미지 `TempBuild/damage_number_preview.png`. 미검증: Play Mode에서 실제 글꼴 선명도·테두리 두께·크기. (예약 해제.)

## 2026-11-24 — A-301 레이저 발사 위치 재측정 (CC-20261124-03)

- **요청**: 사용자가 A-301 애니메이션 PNG를 축소해 레이저 VFX 발사 위치가 어긋난 것을 수정.
- **측정**: HEAD의 이전 Attack 시트와 현재 시트를 발사 컷(인덱스 1·2)에서 이미지 대조 → 아래쪽 가운데 기준 약 0.85배 축소(평균 픽셀 오차 0.6). 이전 발사구 (349.08, 441.44 위에서부터)를 같은 변환으로 옮겨 **(335.08, 452.55)**. 확대 이미지로 줄어든 발사구 정중앙임을 확인.
- **수정**: `A301PresentationAssets.EmitterPoint`만 변경(레이저·총구 섬광 위치가 이 값을 사용). 새 `A301EmitterPointTests`(컷 1~3에서 발사점이 밝은 발사구 위인지 검사, 이후 스프라이트 수정 시 어긋남 감지). 문서: a301_presentation.
- **검증**: 격리 EditMode(`a301emit.xml`) `A301EmitterPointTests` 3건 통과, `A301CombatPresentationTests` 중 2건 실패는 클립 프레임 수(Idle 8컷 기대·실제 6컷, HEAD부터 6컷)와 Death 클립 길이를 검사하는 기존 stale 테스트로 발사 위치와 무관, 미수정. 미검증: Play Mode 실제 레이저 위치. (예약 해제.)

## 2026-11-24 — 반격 피해 시 공격자 BeAttacked 재생 (CC-20261124-02)

- **사용자 결정**: 공격자도 반격 피해를 받으면 BeAttacked 재생. 반격으로 죽으면 그 위치(접촉 지점)에서 BeAttacked 직후 Death.
- **수정 (`BattleBootstrapper`, 클라이언트 표시만, 로컬·온라인 공통)**: `PlayAttackAnimationSequence`의 피격 반응 단계에서 공격자 `PlayDamageSound()` → `PlayBeAttackedAnimation()`(공통 피격음 포함) 및 반응 대기 시간에 공격자 BeAttacked 길이 포함 → 사망 시 다음 단계에서 바로 Death, 복귀 없음(기존). 개방 방주·A-212 접촉 교환 연출(`PlayContactAttackExchange`)도 반격 피해 시 공격자 `PlayDamageReactionAnimation()`(피격음은 패킷별로 이미 재생).
- **테스트**: `A212CombatPresentationTests`·`RedDragonPresentationTests`의 "공격자 BeAttacked 금지" 단언을 "BeAttacked 재생"으로 교체, A-212 공격자 사망 테스트에 "Death 전 BeAttacked·접촉 위치에서 사망" 단언 추가.
- **검증**: 격리 EditMode(`counter_hurt.xml`) A-212/레드드래곤/개방 방주/반격 연출 테스트 **20/20 PASS**. 미검증: Play Mode 실제 감각. 문서: common_hit_sound. (예약 해제.)

## 2026-11-24 — A-413 비용 전력 5로 변경 (CC-20261124-01)

- **사용자 결정**: A-413(`A413`) 비용 전력 6→**5**. 다른 능력치·강화·효과 변경 없음.
- **수정**: `A413Rules.PowerCost`(검증기가 이 상수로 검사), `cards.json`, `Cards/A413.asset`(_power 5), `A413Tests` 기대값. 문서: card_catalog, card_details, battle_rules, card_authoring_checklist.
- **검증**: 격리 EditMode(`a413cost.xml`) `A413Tests`+`CardDatabaseValidatorTests`+`CardUpgradeRulesTests` **170/170 PASS**. 미검증: Play Mode. (예약 해제.)
- **후속(다른 Claude 창 지적)**: 검사기 오류 문구가 `6 power`로 남아 있어 `A413Rules.PowerCost`를 쓰도록 수정(서버 빌드 오류 0). 문서 4곳(card_catalog·card_details·battle_rules·card_authoring_checklist)은 위 작업에서 이미 전력 5로 반영돼 있음을 재확인(남은 6은 "6에서 변경" 이력 표기뿐). 같은 checkout에서 다른 에이전트가 동시에 작업 중일 수 있다는 보고 있음.

## 2026-11-23 — 체력 포션 비용·효과 수치 변경 (CC-20261123-06)

- **사용자 결정**: 체력 포션(`HPPotion`) 비용 마나 1→**3**, 효과 수치 10→**20**(강화 +1/레벨 유지, Lv.13 33).
- **수정**: `HPPotionRules`(ManaCost 3, BaseEffectAmount 20), `cards.json`, `Cards/HPPotion.asset`(_mana 3, _effectAmount 20), 검증기 메시지. 벽곡단은 회복량을 체력 포션 상수에서 가져오던 구조라 `FastingPillRules.BaseEffectAmount = 10`으로 분리해 기존 값 유지(요청 범위 밖이므로 변경하지 않음).
- **테스트**: `HPPotionTests`(20+레벨, Lv.4 배지 24, 사용 테스트 마나 6·회복 25로 갱신), `FastingPillTests`(벽곡단 10·체력 포션 20 분리 단언).
- **검증**: 격리 EditMode `HPPotionTests`+`FastingPillTests` **12/12 PASS**(`hppotion2.xml`), 강화/검증기 포함 묶음(`hppotion.xml`)은 수정 전 Lv.4 배지 기대값 1건만 실패 후 수정. 미검증: Play Mode. 문서: card_catalog, card_details, battle_rules, card_authoring_checklist. (예약 해제.)

## 2026-11-23 — 벽곡단 카드 추가 (CC-20261123-05)

- **사용자 확정**: `FastingPill` 벽곡단, 무림 Common 마법, 기 1, 체력 포션과 효과 동일(내/상대 유닛·마스터 체력 10 회복, 강화 +1/레벨), 드래프트·보상 On.
- **구현**: 새 `Domain/Cards/FastingPillRules`(회복량·대상 판정을 `HPPotionRules`에 위임, `IsHealCard`). `SpellService` 회복 분기에 effectId `fasting_pill` 합류(회복 팝업 출처를 실제 CardId로 변경), `SpellCardUseRules`·`BattlePlayerInputController`·`AiActionGenerator`·`CardStatDisplay`(배지·문구 수치)·`OwnedCardsUpgradeTableData`·`CardUpgradeRules`·전투 로그(`벽곡단 효과로`)·검증기(effectId 등록·전용 검사) 반영. `cards.json`(체력 포션 뒤)·`Cards/FastingPill.asset`(GUID `b71be6e498044cc9a24a7b1d2718cd01`)·카탈로그 끝, 사용자 제공 그림 + Sprite import `.meta`. 서버 스펠 대상 RuntimeId/로그 대상 목록에 FastingPill 추가 — **이때 직전 작업의 StarAbsorbingTome 누락도 함께 보완**.
- **테스트**: 새 `FastingPillTests`(데이터·자산·카탈로그·그림·강화 배지 10/23·문구·강화표, 내/상대 유닛·마스터 회복 10+레벨·기 1·팝업 출처). 카드 90·카탈로그 86·강화 가능 65, 강화 목록·강화표 기준값 갱신.
- **검증**: 격리 EditMode(`pill.xml` 226건 중 224 → 강화표 테스트 기준값 보완 후 `pill2.xml` `FastingPillTests`+`OwnedCardsUpgradeTableDataTests` **34/34 PASS**). 서버 Release 빌드 **오류 0**. 미검증: Play Mode/온라인. (예약 해제.)

## 2026-11-23 — 비급:흡성대법 카드 추가 (CC-20261123-04)

- **사용자 확정**: `StarAbsorbingTome` 비급:흡성대법, 무림 Rare 마법, 유닛 대상 기 4 / 마스터 대상 기 8, 문구 `선택한 유닛에게 흡혈을 부여한다. 마스터에게 사용할 경우 기8을 소모한다.`, 롱프레스 `흡혈`, 강화 불가, 드래프트 On·보상 Off, 내/상대 유닛·마스터 단일 대상, 사망 시까지, 중첩 불가.
- **구현**: 새 `Domain/Cards/StarAbsorbingTomeRules`(대상 판정에 대상별 비용 지불 가능 여부 포함, `GetCost`). `OccupantState.HasGrantedLifeSteal`/`GrantLifeSteal`/`RestoreGrantedLifeSteal`(마스터는 재구성 시 기본 흡혈이 없으므로 복원 시 유효 플래그도 설정), 망각·마왕 부활·`ResetForRevival`에서 제거. `SpellService` 분기(대상 비용으로 `ConsumeSpellCard`), `SpellCardUseRules` 대상 필요, `BattlePlayerInputController` 합법 대상, `AiActionGenerator` 자기 유닛/마스터 후보, 온라인 DTO/Factory/Projector·AI 복제 키·서버 스냅샷(기본 false) 추가. 검증기 effectId 등록·전용 검사, 카드 롱프레스 `흡혈`(부여받은 소환물·마스터는 기존 `HasLifeSteal` 툴팁). `cards.json`(제트팩 뒤)·`Cards/StarAbsorbingTome.asset`(GUID `88181d1b42e840a59bce03844c5f4d01`)·카탈로그 끝, 사용자 제공 그림 + KillingStar와 같은 Sprite import `.meta` 생성.
- **테스트**: 새 `StarAbsorbingTomeTests`(데이터·자산·카탈로그·그림·카드 툴팁, 내/상대 유닛 기4 부여+툴팁, 마스터 기8·골드 대체·기4 부족 거부, 흡혈 마스터 공격 회복·온라인 투영·AI 복제, 불법 대상·중첩·망각 제거). 카드 89·카탈로그 85·강화 불가 25·비강화 목록 갱신.
- **검증**: 격리 EditMode(`tome.xml`) 신규+제트팩·흡혈·폐관수련·검증기·강화·등록 테스트 **232/232 PASS**. 서버 Release 빌드 **오류 0**. 미검증: Play Mode/온라인 실제 대전(마스터 대상 하이라이트가 기 8 미만일 때 꺼지는지 화면 확인). (예약 해제.)

## 2026-11-23 — 폐관수련 카드 추가 (CC-20261123-03)

- **사용자 확정**: CardId `ClosedDoorTraining`(그림 파일 철자에 맞춤; 요청 철자 ClosedDoorTranning 대신), 폐관수련, 무림 Common 마법, 기 3, 문구 `7턴동안 내 마스터가 행동(공격,반격,이동) 불가능 되고, 생산:기+2`, 롱프레스 `생산` 툴팁, 강화 불가, 드래프트 On·보상 Off, 대상 없음. 지속: 사용 시점부터 양측 턴 종료 합산 7번째 순간 해제, 기는 내 턴 시작 때만(총 3번). 진행 중 재사용 불가. 유닛과 마스터 자리 교환도 불가.
- **구현**: 새 `Domain/Cards/ClosedDoorTrainingRules`. `OccupantState.ClosedDoorTurnEndsRemaining`(마스터 전용, `ResolveActionDebuffsTurnEnd`에서 매 턴 종료 감소)을 `CannotAttack`/`CannotCounterattack`/`CannotMoveDueToState`에 포함 → 공격·반격·이동·교환을 기존 서비스/UI/AI 판정이 그대로 차단. `SpellService` effectId 분기(대상 거부, 진행 중이면 비용 지불 전 거부, 마스터에 7 설정), `TurnStartService` 활성 마스터의 내 턴 시작 기+2(자원 변경 출처 ClosedDoorTraining → 자원 획득 효과음·+n 표시 연동). 온라인 DTO/Factory/Projector, AI 복제 키, 서버 스냅샷 레코드(기본값 0, 구 스냅샷 호환) 추가. 검증기 effectId 등록·전용 검사, `cards.json`(만년설삼 뒤)·`Cards/ClosedDoorTraining.asset`(GUID `0cb0e206344a4767b1e61e721dba8e69`)·카탈로그 끝, 사용자 제공 그림. 카드 롱프레스 `생산`, 마스터 롱프레스 하단 `폐관수련: 공격·반격·이동 불가, 내 턴 시작 시 기+2 (남은 턴 n)`.
- **테스트**: 새 `ClosedDoorTrainingTests` 4건(데이터·자산·카탈로그·그림·생산 툴팁, 7턴 종료 잠금+기 3회=6, 공격·이동·교환·반격 차단, 재사용 거부·온라인 투영·AI 복제·상태 툴팁). 카드 88·카탈로그 84·강화 불가 24·비강화 목록 갱신.
- **검증**: 격리 EditMode `ClosedDoorTrainingTests` **4/4 PASS**(`cdt2.xml`), 관련 강화/검증기/생산/툴팁/등록 테스트 통과(`cdt.xml`, 실패 2건은 위 테스트의 멀리건 픽스처 문제로 수정 후 통과). 서버 Release 빌드 **오류 0**. 미검증: Play Mode/온라인 실제 대전, AI가 이 카드를 언제 쓰는지(별도 평가 가중치 없음, 시뮬레이션 기반). (예약 해제.)

## 2026-11-23 — 반응 장갑 발동 연출 순서 변경 (CC-20261123-02)

- **요청**: 상대 유닛이 공격을 결정하자마자 공격자 타일에서 반응 장갑 VFX가 나오던 것을, 공격자가 Run으로 이동한 뒤 Attack 모션과 동시에 VFX가 재생되도록.
- **수정 (`BattleBootstrapper`, 클라이언트 표시만, 로컬·온라인 공통)**: `PlayImpactAnimationSequence`의 반응 장갑 분기에서 `ApproachReactiveArmourTarget`(일반 근접 공격과 같은 `GetMeleeAttackContactTarget`/`GetMeleeApproachDuration`/`AnimateVisualTravel`, Run 재생) 후 공격자 `PlayAttackAnimation()`과 `PlayReactiveArmour` 동시 시작 → 기존 배리어·폭발·사망 순서 유지. 연출 후 사망하지 않은 공격자(봉인 마왕 등)는 `RestoreVisualLayout`. 온라인 대기 시간 추정에 접근 시간 추가. 판정·서버 무변경.
- **테스트**: `ReactiveArmourVfxTests` 로컬 연출 테스트를 "Run 이동 후 Attack과 VFX 동시 시작, 폭발 뒤 사망, 피격 없음"으로 교체, 온라인 테스트는 접근 후 VFX 시작을 대기하도록 갱신.
- **검증**: 격리 EditMode(`armour_anim.xml`) `ReactiveArmourVfxTests`+`ExplosiveReactiveArmourTests`+`IronDomeTests` 144건 중 143 PASS. 실패 1건 `NativeBarrierAndBlastAdvanceUnscaled…`는 VFX를 직접 재생하는 프레임 경계(0.22s) 기존 실패(이전 기록과 동일), 미수정. 미검증: Play Mode/실기기 연출 감각, 온라인 실제 대전. 문서: battle_rules, reactive_armour_presentation. (예약 해제.)

## 2026-11-23 — 트랩-반탄강기 추가 (CC-20261123-01)

- **사용자 확정**: `ReboundingQi` 트랩-반탄강기, 무림 Uncommon 마법(트랩), 설치 무료, 발동 기 2, 상대 유닛이 내 유닛을 공격할 때 공격 취소 후 공격자에게 물리 30, 강화 +1/레벨(Lv.13 43), 드래프트·보상 On, 중첩 불가. 문구 `트랩(기2):상대방 유닛이 내 유닛을 공격할 때, 그 공격을 취소하고 물리 데미지를 입힌다.` 대상 종류 유닛·마스터 → 미러 필드 선례대로 공격자·보호 대상 모두 유닛/마스터, 건물 제외(사용자 미확인 해석).
- **구현**: `TrapEffectType.CancelAttackAndDamageAttackerPhysical=5`, 새 `Infrastructure/Data/ReboundingQiCardRules`(+서버 csproj 링크), `TrapService`(설치 시 `CardLevelSpellRules.ApplyDamageBonus`로 효과 수치 포착, `EnemyUnitAttacksUnit` 매칭, 공통 물리 효과 피해·팝업·트랩 이벤트 effectAmount), `CardUpgradeRules` 강화 가능, `CardStatDisplay` 카드 배지 30(+레벨), `OwnedCardsUpgradeTableData` 물리 피해 행, `CardDatabaseValidator` 전용 검사, `cards.json`(TrapMirrorField 뒤)·`StarterTen/ReboundingQi.asset`(새 GUID `c845798144824ac4bc81c56f3ece34a6`)·카탈로그 끝에 추가, 사용자 제공 `CardArtwork/ReboundingQi.png` 사용. 연출/로그/툴팁/서버 사망 판정/AI 트랩 가치는 미러 필드 경로에 합류(`IsAttackCancelDamageTrapCard`, 로그 `공격 취소 후 …에게 물리 피해`, 툴팁 `공격 취소 후 그 유닛에게 물리 피해 n`).
- **테스트**: 새 `ReboundingQiTests`(데이터·자산·카탈로그·그림·배지 30/43, 설치 레벨 포착·중복 금지, 유닛/마스터 대상 근거리/원거리 취소+물리 30-방어, 기 부족분 골드 대체·비용 부족 시 공격 진행, 건물 제외·치사, 툴팁). 카드 수 86→87, 카탈로그 82→83, 트랩 5→6, 강화 가능 63→64, `CardUpgradeRulesTests` 목록 갱신.
- **검증**: 격리 EditMode `ReboundingQiTests`+`ExplosiveReactiveArmourRegistrationTests`+`OwnedCardsUpgradeTableDataTests` 및 미러/AI 트랩/로그/툴팁/검증기/강화 테스트 통과(`rebound.xml`·`rebound3.xml`). 남은 실패는 기존 stale(`IronDome/SummonTrap/MirrorTrapRegistrationTests` 카드 수 63/53·그림 해시/크기), 미수정. 서버 Release 빌드 **오류 0**. 미검증: Play Mode/온라인 발동 연출, 실기기. (예약 해제.)

## 2026-11-22 — 좀비 감염으로 효과·비용 변경 (CC-20261122-25)

- **사용자 결정**: 좀비 마나 1→3, 유산(1드로우) 삭제, 효과 `상대 유닛을 처치할 시, 20/1 좀비로 만들고 제어권을 얻는다.` 반격 처치도 감염, 좀비가 같은 교환에서 죽어도 감염, 감염 좀비는 감염 능력 보유·그 턴 공격 불가, 좀비 카드 표준 강화 유지(감염 좀비는 강화 없이 20/1). 내 타일이 꽉 차면 감염 무효(피해자는 일반 사망). 소환 위치 Tile_00→09 = (0,0),(0,1),(1,0)…(4,1)의 첫 빈 타일. 감염된 유닛은 소생·불사조(·마왕) 부활과 유산 미발동.
- **구현**: 새 `Domain/Cards/ZombieRules`(CardId·문구·20/1·소환 순서·`CanInfect`=좀비 유닛이고 망각/방전/봉인 아님), 새 `Application/Services/ZombieInfectionService`(`AttackService`가 교환 피해 후·`ResolveDefeatedOccupants` 전에 호출. 공격 좀비는 영향받은 사망 상대 유닛들(쉴더/관통 포함, 소환 순서 정렬), 반격 좀비는 사망한 공격자를 감염. 피해자는 보드에서 제거(파괴 아님) 후 새 RuntimeId 좀비를 `SummonService`로 소환 → 소환 후유증). `CombatResolutionResult`에 반격자 추가. 감염 시점에 아직 치워지지 않은 사망 소환물 타일은 점유로 취급. `LegacyRules`에서 좀비 제거(드로우 유산 종류는 등록 카드 없이 유지). `cards.json`/`Zombie.asset` 마나 3·문구·특수효과 문구 비움. 서버는 공유 서비스 와일드카드 링크로 자동 반영(온라인 피해자 사망 연출은 기존 스냅샷 차이 `OccupantRemoved`).
- **테스트**: 새 `ZombieInfectionTests` 7건(데이터, 공격 처치+동시 사망, 반격 처치, 소생·불사조 미부활, 꽉 찬 보드 무효, 타일 순서, 망각·마스터·건물 제외). `LegacyTests` 드로우 유산 테스트를 "이전 드로우 유산 카드 무유산"·원전 억제 검사로 교체, `FirewallImmediateTests` 유산 드로우 단언 제거, `CardBalanceRevisionTests`/`CardDatabaseValidatorTests` 좀비 비용·문구 갱신.
- **검증**: 격리 EditMode(`zombie.xml` 224건 중 222 PASS → 좀비 관련 수정 후 `zombie2.xml` `ZombieInfectionTests`+`CardDatabaseValidatorTests`+`LegacyTests` **98/98 PASS**). 남은 실패 1건 `CardBalanceRevisionTests` Firewall 마나 3 기대(HEAD에서도 4, 기존 실패, 미수정). 서버 Release 빌드 **오류 0**. 미검증: Play Mode/온라인 감염 연출(피해자 Death 후 내 쪽에 좀비 등장), AI 평가가 감염 가치를 별도 반영하지 않음(시뮬레이션은 공유 서비스로 감염 반영). 문서: battle_rules(좀비 감염 절), card_catalog, card_details, special_effects. (예약 해제.)

## 2026-11-22 — 스턴 연출 크기 고정 (CC-20261122-24)

- **요청**: 스턴 상태이상 애니메이션이 소환물 크기에 따라 커지거나 작아지지 않게.
- **수정 (`ActionDebuffStatusVfx`, 클라이언트 표시만)**: 별 궤도 크기를 몸통 불투명 영역(`max(body.width*.72, body.height*.34)`) 대신 모든 카드에 공통인 소환물 시각 프레임(`_occupantVisualRoot`) 너비의 고정 비율(`StunWidthOfVisualFrame=.34`, 높이 비 .32)로 계산(`ResolveStunSize`). 위치(머리 위·몸통 중심 x)는 기존대로 몸통 기준. 빙결 연출은 변경 없음(몸통을 감싸야 하므로 몸통 기준 유지).
- **검증**: 격리 EditMode(`stun_size.xml`) `StunFreezeVfxPresentationTests`(Gwangma/BlueDragon/A-301/ManaCannon 양측 별 크기 동일 단언 추가)+`StunFreezeVfxAssetTests` **15/15 PASS**. 미검증: Play Mode/실기기 시각 확인(고정 크기 .34가 적절한지). (예약 해제.)

## 2026-11-22 — 소환물 공격력 증가 효과음 (CC-20261122-23)

- **요청**: 소환물의 공격력이 증가할 때 사용자 제공 `Card_Game_Upgrades_Shield_PowerUp_Bass_01.wav` 재생.
- **자산**: `Assets/Project333/Resources/Project333/Audio/Common/AttackIncrease.wav`(원본 그대로, 1.29초 스테레오) + `.meta`(새 GUID, UnitHit과 같은 import 설정).
- **재생 (클라이언트 표시만)**: 기존 공격력/최대 HP 증가 VFX 판정(`OccupantStatIncreaseVfx.Observe`, 확정 상태 간 `BaseAttack` 비교, 같은 RuntimeId·CardId)이 이제 bool을 반환 → 소환물(유닛·건물)과 마스터, 내 쪽·상대 쪽 모두의 공격력이 오르면(사용자 결정: 상대·마스터 포함, `attack_sound2.xml` 2/2 PASS) `BattleScreenPresenter.PlayAttackIncreaseSound()` 상태당 1회(`_attackIncreaseVolume` 기본 0.5, 씬 저장 후 Inspector 값 우선). 최대 HP만 증가·첫 상태는 무음. 조건부 공격력(체력/자원/무리 비례)은 VFX와 같이 제외.
- **검증**: 격리 EditMode(`attack_sound.xml`) `AttackIncreaseSoundTests` 2건 + `SummonFromHandSoundTests` 2건 **4/4 PASS**. 미검증: Play Mode/온라인 청취. (예약 해제.)

## 2026-11-22 — 손패 소환 효과음 (CC-20261122-22)

- **요청**: 손패에서 소환물을 소환할 때 사용자 제공 `Card_Game_UI_Button_Light_Click_03.wav` 재생.
- **자산**: `Assets/Project333/Resources/Project333/Audio/Common/SummonFromHand.wav`(원본 그대로, 0.24초 스테레오) + `.meta`(새 GUID, UnitHit과 같은 import 설정).
- **재생 (클라이언트 표시만, 내 소환만)**: `BattleScreenPresenter.PlaySummonFromHandSound()`(`_summonFromHandVolume` 기본 0.5, 씬 저장 후에는 Inspector 값 우선). 로컬/튜토리얼은 유닛·건물 `ExecuteCommand` 성공 직후, 온라인은 `PlayOnlineBattleEventAnimations`에서 내 `CardPlayed` 이벤트(서버가 손패 유닛/건물 소환에만 보냄, `IsLocalSummonFromHandEvent`) 시 1회. 주문·트랩·상대 소환은 무음.
- **검증**: 격리 EditMode(`summon_sound.xml`) `SummonFromHandSoundTests` 2건 + `RevivePresentationTests` **6/6 PASS**. 미검증: Play Mode/온라인 청취. (예약 해제.)

## 2026-11-22 — 온라인 전투 소생/불사조 Death 연출 누락 수정 (CC-20261122-21)

- **보고**: 소생·불사조 유닛이 Death 애니메이션 없이 바로 일어남.
- **원인**: 기존 수정은 로컬 스냅샷 비교 경로(`DidDie`/`DidRevive`)만 다룸. 일반 전투가 쓰는 온라인 이벤트 경로는 `OccupantRemoved` 이벤트로만 사망을 판정하는데, 제자리 부활한 유닛은 제거되지 않아 이벤트가 없음.
- **수정 (`BattleBootstrapper`, 클라이언트 표시만)**: 온라인 공격/영향 애니메이션에서 `DamageApplied`가 `HpBefore>0 && HpAfter<=0`이고 대상이 같은 RuntimeId로 타일에 남은 소생(`ReviveRules.HasRevive`) 또는 불사조 유닛이면 사망 임팩트로 처리(`IsOnlineRevivalDeath`/`IsRevivalCapableOccupant`, 반격으로 죽은 공격자도 포함) → Death 재생 후 기존 `TileTextView` 부활 처리로 Idle 복귀. 실제 사망은 기존대로 `OccupantRemoved`.
- **검증**: 격리 EditMode(`revive_online.xml`) `RevivePresentationTests`+`ReviveTests` **10/10 PASS**. 한계: 피해 없이 직접 파괴되어 소생하는 경우는 온라인 이벤트가 없어 여전히 Death 없이 일어날 수 있음. 미검증: Play Mode/온라인 실제 연출. (예약 해제.)

## 2026-11-22 — 자원 UI 획득량 "+n" 표시 (CC-20261122-20)

- **요청**: 자원을 얻을 때마다 자원 표시 Value 텍스트를 `'자원 양'+n` 형식으로 3초간 표시 후 원래대로. 자원 양은 흰색 유지, `+n`은 기 초록·전력 빨강·마나 파랑·골드 황금색.
- **수정 (클라이언트 표시만)**: 새 `HUD/ResourceGainIndicatorTracker`(측별 직전 값 비교, 증가 시 증가량과 만료 시각 기록, 3초, 새 획득은 최신 증가량으로 덮고 타이머 재시작, 사용은 표시 안 함, 첫 값은 기준만). `ResourceBarTextView.SetResourceSummary`가 내 쪽/상대 쪽 추적기로 `Value`를 `값<color=#…>+n</color>`로 표시하고 `Update`에서 만료 시 원래 값으로 되돌림(`Time.unscaledTime`). 턴 요약에서 턴 번호를 읽어 전투 없음/턴 번호 감소(새 전투)/에디트 모드면 기준값 초기화. 색: 마나 `#4DA6FF`, 기 `#4CE65A`, 전력 `#FF4D4D`, 골드 `#FFD23F`.
- **검증**: 격리 Unity EditMode(`resource_gain_indicator.xml`) `ResourceGainIndicatorTrackerTests` 3건 + `ResourceGainSoundDetectorTests` 2건 **5/5 PASS**. 미검증: Play Mode/실기기 표시(값 영역 폭 52 기준 NoWrap 오른쪽 넘침이라 두 자리 값+두 자리 증가량이면 다음 아이콘과 겹칠 수 있음), 온라인 대전. (예약 해제.)

## 2026-11-22 — 자원 획득 효과음 (CC-20261122-19)

- **요청**: 자원 획득 시 효과음 재생. 처음 합성한 효과음 대신 사용자가 준 `Card_Game_Items_Dust_Throw_01.wav`(0.53초, 44.1kHz 스테레오)를 사용하라는 결정 → 합성본과 생성 도구는 삭제.
- **자산**: `Assets/Project333/Resources/Project333/Audio/Common/ResourceGain.wav`(사용자 파일 그대로 복사) + `.meta`(GUID `5432e05ae3014d70963e70de6899f2c9`, UnitHit과 같은 import 설정).
- **재생 (클라이언트 표시만)**: `BattleScreenPresenter.Present`에서 새 `ResourceGainSoundDetector`가 직전 표시 상태와 비교해 **내 쪽**의 마나/기/전력/전투 골드 중 하나라도 늘면(사용자 결정: 상대 획득은 무음. `resource_gain_own.xml` 2/2 PASS; 기본 음량은 사용자가 0.1로 조정) `PlayResourceGainSound()`(`After333SoundEffects.PlayOneShot`, Inspector `_resourceGainVolume` 기본 0.5). 턴 시작 골드+3, 생산, 자원 획득 주문 등 모든 증가가 대상이며 로컬·온라인·튜토리얼 공통. 전투 첫 상태·null·턴 번호 감소(새 전투)는 기준값만 갱신하고 재생하지 않음. 같은 갱신에서 한 자원을 쓰고 다른 자원을 얻어도 재생.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `resource_gain.xml`) `ResourceGainSoundDetectorTests` **2/2 PASS**(컴파일 오류 없음). 미검증: Play Mode/실기기 청취·음량, 온라인 대전. (예약 해제.)

## 2026-11-22 — 전투 씬 소환물 드래그로 이동·자리 교환 (CC-20261122-18)

- **요청**: 내 소환물을 상대 타일로 드래그하면 공격(기존), 내 타일로 드래그하면 그 칸으로 이동, 그 칸의 소환물도 이동 가능하면 자리 교환.
- **수정 (`BattlePlayerInputController`, 클라이언트 입력만)**: 드래그 시작 조건을 "공격 가능 또는 이동 가능"(`TryGetUnitDragSource`)으로 확장 → 소환 직후 등 공격 불가여도 이동 가능하면 드래그 가능. 놓을 때 상대 소환물 위면 기존 공격, 아니면 내 다른 칸(빈 칸 또는 이동 가능한 소환물, `IsLegalDragMoveTarget`)에서 클릭 이동과 같은 `TryMovePlayerOccupant`(`MoveOccupantCommand`, 서버/로컬 규칙 그대로) 실행. 드래그 중 빈 칸 `MoveTarget`·교환 가능 칸 `SwapTarget`·공격 대상 `AttackTarget` 강조, 커서 아래 합법 칸 `DragHoverTarget`. 건물 등 이동 불가 소환물 칸은 대상 아님.
- **테스트**: `DragToOwnTile_MovesToEmptyTileAndSwapsOnlyWithMovableOccupant` 추가(소환 후유증 유닛도 이동, 빈 칸 이동·교환·건물 거부·강조), 기존 드래그 공격 테스트의 "빈 아군 칸에 놓으면 무동작" 경우 제거, 드래그 중 빈 아군 칸 강조 기대값을 `MoveTarget`으로 갱신.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `drag_move_editmode2.xml`) `BattlePlayerInputControllerTests` **37/37 PASS**. 함께 돌린 `TutorialCombatBattleTests.AttemptBuildingMoveShowsCommandErrorToast…`는 기존 실패(이전 기록과 동일), 미수정. 미검증: Play Mode/실기기 드래그 감각, 온라인 대전 실제 이동. (예약 해제.)

## 2026-11-22 — 은신 상태 VFX 시트 (CC-20261122-19)

- **요청**: 은신한 소환물에게 적용할 VFX 제작.
- **수정**: `Tools/Art/PixelStyle/Vfx/Hiding/hiding_vfx.py` → `TempBuild/HidingVfx/` `Loop.png`(6컷, 은신 중 반복 12fps)·`Enter.png`(5컷, 은신 시작: 그림자 웅덩이가 퍼지고 가닥이 머리 위로 솟았다 가라앉음)·`Reveal.png`(5컷, 은신 해제: 가닥이 바닥에서 떨어져 위·바깥으로 흩어지며 웅덩이가 끊김) + `_preview.png/.gif`(고블린 위). 64px 원본·8배(일반 유닛과 같은 점 크기), 512 셀, 유닛과 같은 배치(접지 y=61, 중심 x=32), 알파 0/255, 외곽선 없음, ENDESGA 5색(`#1a1932/#3b1443/#622461/#93388f/#ca52c9`). 발밑 보라 그림자 웅덩이 + 몸 양옆 가는 그림자 가닥 4개(얼굴 x 27–37 비움) + 떠오르는 점.
- **검증**: `after333_pixel_style.py check --vfx` 3장 PASS, 시각 확인. 첫 시안(둥근 연기 덩어리)은 돌무더기처럼 보여 폐기. 첫 반영 단계에선 `Assets/`·코드 연결 없음.
- **전투 적용(사용자 요청, 그림자 가닥 버전·양쪽 진영 모두 표시 확정)**: 시트를 `Resources/Project333/StatusEffects/Hiding/` `Enter`(5)·`Loop`(6)·`Reveal`(5).png로 복사(512 셀 Multiple Sprite, Point, 무압축 `.meta`). `HidingStatusVfx.cs`(+`.meta`) 신규: 은신 상태가 되면 Enter 1회 → Loop 반복, 같은 소환물이 은신 해제되면 Reveal 1회, 다른 소환물·사망·시각 비활성 시 즉시 취소. 오버레이는 유닛 512 셀 전체(시트가 유닛 격자와 같음), 알파 0.9, 상태 오버레이와 같은 첫 형제. `TileTextView`에 `RefreshHidingStatusVfx` 연결(LateUpdate/Refresh, OnDisable·ClearVisual·사망 취소, OnDestroy 정리). 테스트 `HidingStatusVfxAssetTests.cs`(+`.meta`). 검증: 격리 EditMode(`hiding_editmode2.xml`) 19건 중 18 PASS — 실패 1건 `DrainedStatusVfxAssetTests.EveryElectricArcFramePreservesPaddedTransparentCenterAndDistinctPhasePixels`는 `85ab1ec` 이후 바뀌지 않은 방전 이미지 검사로 이번 변경 무관(기존 실패). 첫 실행은 `using Project333.Runtime.Domain.Cards` 누락 컴파일 오류로 실패 → 수정. 미검증: Play Mode 실제 전투 화면.

## 2026-11-22 — 은신 상태 소환물 롱프레스 창 하단에 `은신` 툴팁 표시 (CC-20261122-17)

- **수정**: `OccupantStatusTooltipCatalog.BuildAttached`(롱프레스 창 하단 부착 상태)에 현재 은신 중(`IsHiding`, 은신 해제 전)일 때 `은신`(Buff 종류) 추가. 공격·피해로 은신이 풀리면 표시하지 않음. 상단 특수효과 툴팁(은신+치명타 설명)은 그대로. 테스트 `Attached_HidingShowsOnlyWhileCurrentlyHidden` 추가.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `hiding_state_editmode.xml`): `OccupantStatusTooltipCatalogTests`·`HidingTests`·`AssassinTests`·`MasterAssassinTests`·`TileCardPreviewTests`·`StunFreezeStatusEffectTests` **117/117 PASS**. 미검증: Play Mode/실기기. (예약 즉시 해제.)

## 2026-11-22 — 소생 유닛: Death 애니메이션 재생 후 타일에서 다시 일어서기 (CC-20261122-15)

- **문제**: 소생 유닛이 HP 0이 되어도 같은 칸에 HP 1로 남아 연출의 사망 판정(전후 스냅샷에서 HP≤0 또는 제거)에 걸리지 않아 Death 애니메이션 없이 바로 서 있었다.
- **수정 (클라이언트 연출만, 전투 판정 불변)**:
  - `BattleBootstrapper`: `OccupantPresentationSnapshot.ReviveUsed` 추가(로컬 상태·온라인 투영 모두 기존 `ReviveUsed` 사용). `DidRevive`(전 false→후 true)를 `DidDie`와 피해 팝업 기반 사망 판정에 포함 → 공격·범위 마법·트랩·턴 시작 피해 등 기존 모든 사망 연출 경로에서 Death 재생.
  - `TileTextView`: `PlayDeathAnimation` 후 Death 클립 길이+0.45초 뒤, 같은 RuntimeId의 소환물이 살아 있고 소생을 사용했으면 기본 자세(Idle/방전)로 복귀(`TryReviveFromDeathPresentation`). Death 클립이 끝난 뒤 도착한 렌더에서도 같은 복귀 처리. 실제 사망은 렌더에서 비주얼이 지워지거나 HP≤0이라 복귀하지 않는다.
  - 테스트 `RevivePresentationTests.cs` 신규(스냅샷 비교: 소생=사망, 일반 피해·두 번째 실제 사망 판정 / 소생한 같은 유닛만 복귀).
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `revive_death_editmode.xml`): `RevivePresentationTests`·`ReviveTests`·`IronDomeVfxTests`·`ReactiveArmourVfxTests`·`PhoenixTests`·`DemonKingTests`·`AreaSpellPlaybackLocalCastTests`·`TileCardPreviewTests`·`BattlePlayerInputControllerTests` 127건 중 126 PASS. 실패 1건 `ReactiveArmourVfxTests.NativeBarrierAndBlastAdvanceUnscaled…`는 반응 장갑 VFX 프레임 진행 시간 검사로 사망/소생 연출과 무관(미수정). 미검증: Play Mode/실기기에서 실제 연출 타이밍. (예약 즉시 해제.) → 사용자 요청으로 불사조 부활도 같은 처리(CC-20261122-16): 스냅샷에 `LastPhoenixRevivalTurnNumber` 추가, `DidRevive`가 값 변경(만 HP 부활)도 사망으로 판정, `TileTextView` 복귀 조건을 `소생 사용 또는 불사조 부활 기록`으로 확장. `RevivePresentationTests`에 불사조 테스트 추가. 재실행 `phoenix_death_editmode.xml` `RevivePresentationTests`·`ReviveTests`·`PhoenixTests`·`DemonKingTests`·`IronDomeVfxTests` **33/33 PASS**.

## 2026-11-22 — 케르베로스 애니메이션 스프라이트 개선 (CC-20261122-15)

- **요청**: 케르베로스 카드 애니메이션 스프라이트 개선 또는 새로 제작.
- **판단**: 기존 `Assets/Unit/Cerberus` 시트는 AI 생성 고해상도(색 2만–3만 개, 반투명, 하단 여백 0)라 스타일 가이드의 '일관성이 맞지 않는 기존 생성물'. 유료 팩 기준(64px 원본·8배·검정 외곽선·ENDESGA 64·알파 0/255·하단 2px)으로 새로 그림. 정체성(붉은 사냥개, 머리 셋, 불꽃 갈기, 쇠 목걸이)은 유지.
- **수정**: `Tools/Art/PixelStyle/Characters/Cerberus/cerberus_sprites.py`(부위별 문자 격자 → 뒤에서 앞으로 합성, 부위마다 외곽선) → `TempBuild/CerberusPixel/` `Cerberus_Concept.png`, Idle2·Run4·Attack5·BeAttacked2·Death5, `_preview.png/.gif`. 약 34×27 아트 px(큰 유닛), 13–14색. 머리 셋을 6행·3열 간격으로 쌓아 눈·주둥이가 모두 보이게 함. Attack은 준비 → 뒤·가운데·앞 머리가 차례로 무는 3컷(삼중 공격) → 복귀. BeAttacked는 기존처럼 빨강 실루엣(첫 컷 1px 뒤로), Death는 머리 처짐 → 엎드림 → 흰 실루엣 2컷.
- **검증**: `after333_pixel_style.py check` Idle·Run·Attack PASS, Death는 흰 실루엣 컷 때문에 외곽선 비율 경고(의도). 시각 확인. `Assets/` 교체·`.anim` 수정 안 함(기존 Attack 6컷·Death 7컷과 컷 수가 달라 반영 시 `.anim` 갱신 필요). **사용자 반려**(2026-11-22): "너무 별로, 원래 그림을 개선, 산군 같은 그래픽" → 이 시안(`TempBuild/CerberusPixel`) 폐기.
- **개선본**: `Tools/Art/PixelStyle/Characters/Cerberus/cerberus_refine.py` → `TempBuild/CerberusRefined/` Idle4·Run4·Attack6·BeAttacked2·Death7(원본과 같은 포즈·컷 수, `.anim` 그대로 사용 가능) + `_preview.png/.gif`, `_compare_old_new_sangun.png`. 원본은 2px 결 그림에 흐림·반투명 가장자리·밝은 테두리·낮은 대비·하단 여백 0 → 2px 결로 스냅(블록 대표색)·알파 0/255, 흐릿한 분홍 불꽃 덩어리(12px 이상)를 불꽃 3단(`#ffeb57/#ffa214/#ed7614`)으로, 나머지는 밝기 1.12·대비 1.25·채도 0.9 후 공용 96색 팔레트, 가장자리를 어두운 적갈색 1px 외곽선으로(흰 물기 VFX·불꽃 제외), 윗면 하이라이트, 1.25배 확대(산군 크기)·접지 y=495(하단 16px). BeAttacked 빨강·Death 마지막 2컷 흰 실루엣은 개선 컷에서 다시 만듦. 검증: 시각 확인(산군과 나란히 비교). `Assets/` 교체 안 함. 다음: 사용자 검토.

## 2026-11-22 — `은신` 툴팁에 `치명타` 툴팁 항상 함께 표시 (CC-20261122-14)

- **요청**: 은신 소환물의 롱프레스 특수효과 툴팁에 치명타 툴팁을 항상 함께 표시, 앞으로 만드는 카드도 동일.
- **수정**: `OccupantSpecialEffectTooltipCatalog`에 공용 `AddHidingWithCritical`(은신 → 치명타 "방어력 등 피해 계산을 마친 최종 피해를 2배로 준다.")를 만들고 은신 소환물·섬광탄 카드 미리보기 두 곳 모두 이를 사용하도록 교체(은신 설명 문구는 상수화, 내용 불변). 테스트: 모든 `hasHiding` 카드 미리보기에서 은신 바로 다음 치명타를 검사하는 `Build_EveryHidingCard_AlwaysPairsCriticalRightAfterHiding` 추가, 기존 은신·섬광탄 툴팁 목록 기대값 갱신. 규칙 문서화: `card_authoring_checklist.md`, `special_effects.md`(2.3 은신).
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `hiding_critical_editmode*.xml`): 은신 관련 9개 클래스 192건 중 189 PASS → 섬광탄 툴팁 인덱스 기대값 1건 수정 후 `OccupantSpecialEffectTooltipCatalogTests` 25/25 PASS. 남은 `TrapPresentationTests` 2건(트랩 설치/대상 입력)은 툴팁과 무관한 기존 실패(인계 문서에 기록된 TrapPresentationTests 입력 실패), 미수정. 미검증: Play Mode/실기기. (예약 즉시 해제.)

## 2026-11-22 — `EMP` 롱프레스 창에 `전력소모` 특수효과 툴팁 추가 (CC-20261122-11)

- **수정**: `OccupantSpecialEffectTooltipCatalog.Build(definition)`의 EMP 카드 미리보기에 `전력소모` — "내 턴 시작 시 표시된 만큼의 전력을 지불해야한다. 지불하지 못하면 '방전' 디버프가 부여된다."를 기존 `방전` 앞에 추가(소환물마다 소모량이 달라 제목에 수치 없음, 소환물 툴팁의 전력소모→방전 순서와 동일). `EmpTests`, `OccupantSpecialEffectTooltipCatalogTests` 기대값 갱신.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `emp_tooltip_editmode2.xml`) `EmpTests`·`OccupantSpecialEffectTooltipCatalogTests` **26/26 PASS**. 미검증: Play Mode/실기기. (단일 소규모 수정, 예약 즉시 해제.)

## 2026-11-22 — `마나포션` 롱프레스 창에 `주문력` 특수효과 툴팁 표시 (CC-20261122-10)

- **수정**: `OccupantSpecialEffectTooltipCatalog.Build(definition)`에 마나포션 카드 미리보기 항목 `주문력` — "마법 데미지를 입힐 때, 주문력만큼의 추가 마법 데미지를 준다."(기존 주문력 툴팁 설명과 동일, 강화로 수치가 바뀌므로 제목에 수치는 넣지 않음). `ManaPotionTests`에 툴팁 확인 추가.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `manapotion_tooltip_editmode.xml`) `ManaPotionTests`·`OccupantSpecialEffectTooltipCatalogTests` **27/27 PASS**. 미검증: Play Mode/실기기. (단일 소규모 수정, 예약 즉시 해제.)

## 2026-11-22 — 소환물 액티브 버튼을 턴 종료 버튼 이미지로 교체 (CC-20261122-09)

- **요청**: 액티브 버튼을 턴 종료 버튼의 이미지로 교체.
- **결정**: 현재 턴 종료 버튼 그림 `UI/PixelEndTurnButtonFinal.png`에는 "END" 글자가 박혀 있어, 같은 금테·청록 픽셀 프레임이지만 글자가 없는 `UI/PixelEndTurnButton.png`를 배경으로 사용하고 기존 "액티브" 글자는 유지.
- **수정**: `BattlePlayerInputController.ShowActiveEffectButton` 배경 `Image`에 `ActiveEffectButtonFrameResourcePath`(`Project333/UI/PixelEndTurnButton`) 스프라이트, `preserveAspect`, 흰색 틴트 적용(스프라이트가 없으면 기존 파란 단색으로 대체). 버튼 크기·위치·정렬·클릭 처리는 변경 없음. `BattlePlayerInputControllerTests` 액티브 버튼 테스트에 프레임 스프라이트 확인 추가.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `active_button_editmode.xml`) `BattlePlayerInputControllerTests` **37/37 PASS**. 미검증: Play Mode/실기기에서 실제 크기·가독성. (예약 해제.)

## 2026-11-22 — 신규 유닛 카드 `아미 방장`(`EmeiAbbot`) 추가 (CC-20261122-08)

- **요청**: 무림 언커먼 인간 유닛, 기 6, ATK 20 / HP 50(요청 직후 60→50 정정), 물리 0 / 마법 방어력 20, 근거리·마법 피해·이동 가능, 불굴, 카드 효과 없음, 표준 강화(Lv.13 24/59), 드래프트·보상 On.
- **수정**: `cards.json`(84종), `Cards/EmeiAbbot.asset`(+`.meta`, 소림 방장 템플릿, Magic, 보드 그림 비움), `StarterTenCardCatalog`(80종), `CardDatabaseValidator.ValidateEmeiAbbot`. 카드 아트 `CardArtwork/EmeiAbbot.png`(`.meta`는 Unity가 생성한 기존 파일 사용). 테스트: `CardDatabaseValidatorTests`, `UnitRaceTests`(유닛 39·에셋 37), `OwnedCardsUpgradeTableDataTests`(84/80·강화 가능 62), `ExplosiveReactiveArmourRegistrationTests`(84/80), `CardUpgradeRulesTests`. 문서: `card_catalog.md`, `card_details.md`, `unit_races.md`, `special_effects.md`.
- **미연결**: 보드 스프라이트·Animator 없음(카드 아트 대체 표시).
- **검증**: `Project333.PvpServer` Release 빌드 0 오류. 격리 Unity EditMode(`C:\After333Validation`, `emeiabbot_editmode.xml`): 관련 7개 클래스 **310/310 PASS**. 미검증: Play Mode/실기기, 서버 배포. (예약 해제.)

## 2026-11-22 — 신규 유닛 카드 `아미 1대 제자`(`Emei_1st_Disciple`) 추가 (CC-20261122-07)

- **요청**: 무림 커먼 인간 유닛, 기 1, ATK 10 / HP 10 / 방어 0/0, 근거리·마법 피해·이동 가능, 불굴, 카드 효과 없음, 강화 가능(Lv.3/6/9/13 ATK+1, 그 외 HP+1 = 표준), 드래프트·보상 On.
- **수정**: `cards.json`(83종), `Cards/Emei_1st_Disciple.asset`(+`.meta`, 소림 1대 제자 템플릿, `_damageType: 2` Magic, 보드 그림 비움), `StarterTenCardCatalog`(79종), `CardDatabaseValidator.ValidateEmeiFirstDisciple`. 카드 아트 `CardArtwork/Emei_1st_Disciple.png`(+사용자 `.meta`) 기존 파일 사용. 강화는 기본 유닛 스케줄(Lv.13 14/19). 테스트: `CardDatabaseValidatorTests`, `UnitRaceTests`(유닛 38·에셋 36), `OwnedCardsUpgradeTableDataTests`(83/79·강화 가능 61), `ExplosiveReactiveArmourRegistrationTests`(83/79), `CardUpgradeRulesTests`. 문서: `card_catalog.md`, `card_details.md`, `unit_races.md`, `special_effects.md`.
- **미연결**: 보드 스프라이트·Animator 없음(카드 아트 대체 표시).
- **검증**: `Project333.PvpServer` Release 빌드 0 오류. 격리 Unity EditMode(`C:\After333Validation`, `emei_editmode.xml`): `CardDatabaseValidatorTests`·`CardUpgradeRulesTests`·`UnitRaceTests`·`OwnedCardsUpgradeTableDataTests`·`CardDefinitionAssetTests`·`ExplosiveReactiveArmourRegistrationTests`·`OwnedCardsPresentationTests` **309/309 PASS**. 미검증: Play Mode/실기기, 서버 배포. (예약 해제.)

## 2026-11-22 — `소림 장로`(`ShaolinElder`) → `소림 방장`(`ShaolinAbbot`) 변경 (CC-20261122-06)

- **요청**: 이름 소림 방장, CardId `ShaolinAbbot`, 물리 방어력 20, 마법 방어력 0. 그 외(무림 언커먼 인간, 기 6, 20/50, 불굴, 표준 강화, 드래프트·보상 On) 유지.
- **수정**: `cards.json`, `Cards/ShaolinElder.asset` → `Cards/ShaolinAbbot.asset`(내용 갱신, `.meta` GUID `5327a147…` 유지 → 카탈로그 참조 그대로), `CardArtwork/ShaolinElder.png` → `ShaolinAbbot.png`(카드 ID로 로드, `.meta` GUID 유지), `CardDatabaseValidator.ValidateShaolinAbbot`(DEF 20/0), `SangunClawSlashVfx`(흰 사선 베기 대상 ID). 보드 애니메이터 `Assets/Unit/ShaolinElder/ShaolinElder.controller`와 `BodyBounds.asset`의 `VisualKey: ShaolinElder`는 애니메이터 이름 기준 키라 변경하지 않음. 테스트 7개 파일의 ID·기대값 갱신(구 ID 미존재 검사 추가). 문서: `card_catalog.md`, `card_details.md`(앵커 `card-shaolinabbot`), `unit_races.md`, `special_effects.md`, `battle_rules.md`.
- **호환성**: `ShaolinElder`는 2026-11-19 추가 후 미커밋 상태여서 운영 배포 이력이 없다고 판단. 로컬/개발 DB에 `ShaolinElder` 보유·강화 기록이 있으면 새 ID로 이어지지 않는다(마이그레이션 미작성). 사용자 Editor에서는 파일 이름 변경이 재임포트된다.
- **검증**: `Project333.PvpServer` Release 빌드 0 오류. 격리 Unity EditMode(`C:\After333Validation`, `abbot_editmode.xml`, 검증 사본의 구 파일 제거 후 동기화): `CardDatabaseValidatorTests`·`CardUpgradeRulesTests`·`HuashanSwordQiPresentationTests`·`KillingStarTests`·`SangunTests`·`StalactiteMilkTests`·`UnitRaceTests`·`OwnedCardsUpgradeTableDataTests`·`CardDefinitionAssetTests`·`ExplosiveReactiveArmourRegistrationTests` **297/297 PASS**. 미검증: Play Mode/실기기, 서버 배포. (예약 해제.)

## 2026-11-22 — 아미파 1대제자·장로 애니메이션 시트 (CC-20261122-06)

- **요청**: 소림 1대제자·소림 장로의 Attack/Idle/Run/Death 시트를 참고해 아미 1대제자·아미 장로 시트 제작. 소림은 남자 승려, 아미는 여자 승려이므로 성별만 여성으로.
- **수정**: `Tools/Art/PixelStyle/Characters/Emei/build_emei.py` → `TempBuild/EmeiPixel/Emei_1st_Disciple/`·`EmeiElder/` 각 Idle2·Run4·Attack4·BeAttacked2·Death5(+`_preview.png`, `_compare_idle.png`). 소림 시트(`Assets/Unit/Shaolin_1st_Disciple` 12px 격자, `Assets/Unit/ShaolinElder` 15px 격자)의 민머리·승복·염주·지팡이·동작·바닥 정렬 그대로, 얼굴만 변경: 눈 위 속눈썹(눈동자 위 칸 검정), 흰자 아래 볼 홍조 `#f68187`(감은 눈 컷은 홍조만). **사용자 수정**: 입술 제외, 승복 흰색(갈색 3단 `#5d2c28/#8a4836/#bf6f4a` → `#92a1b9/#c7cfdd/#ffffff`). 장로 지팡이는 같은 갈색이라 밝은 갈색을 포함하거나 염주에 닿은 연결 영역만 승복으로 판정해 지팡이는 갈색 유지. 외곽 실루엣 불변이라 BeAttacked·Death 3–4 실루엣 컷은 원본 복사. 눈은 칸 패턴으로 자동 탐지.
- **검증**: 시각 확인. 장로 Death 2(엎드림)는 눈이 보이지 않아 변경 없음. 아미 카드는 cards.json에 아직 없음(폴더명은 임시). `Assets/` 변경 없음. 다음: 사용자 검토.

## 2026-11-22 — 신규 특수효과 `소생` 추가, 스켈레톤·스켈레톤아처 유산 → 소생 교체 (CC-20261122-05)

- **사용자 확정 규칙**: 소생 = 사망(HP 피해)·직접 파괴 시 **전투당 1회** 같은 타일에서 HP 1로 부활. 부활 시 **불사조처럼 초기화**(원래 능력치, 임시 버프·상태이상·부여 특성 제거, 그 턴 공격 불가). **사망 시 효과(유산 등)는 발동**. 적용 카드: 스켈레톤·스켈레톤아처, 기존 유산(카드 1장 드로우)은 삭제.
- **수정**:
  - `ReviveRules.cs`(+`.meta`): CardId 등록(유산과 같은 방식, JSON 플래그 없음), 툴팁 문구. `OccupantState`: `HasRevive`(망각 시 false), `ReviveUsed`/`RestoreReviveUsage`, `TryTriggerRevive()`; 불사조 부활 초기화 코드를 `ResetForRevival(hp)`로 공용화(불사조 동작 불변).
  - `OccupantDestructionService`: HP 사망 수집·직접 파괴·전체 파괴 세 경로에서 마왕/불사조 다음에 소생 판정, 부활한 소환물도 사망 시 효과 큐에 넣음. `LegacyRules`에서 스켈레톤·스켈레톤아처 제거(좀비·원자력 발전소만).
  - 저장: `BattleStateViewDto/Factory/Projector`, `AiBattleStateCopy` 키, 서버 `BattleSession` 스냅샷 `ReviveUsed`(기본 false). 툴팁: `OccupantSpecialEffectTooltipCatalog` `소생`(사용 후 숨김). 검증기: 등록 ↔ `specialEffectText`의 `소생` 일치, `ValidateSkeletonArcher` 소생 기준.
  - 데이터: `cards.json`·`Skeleton.asset`·`SkeletonArcher.asset` 효과 문구 비움, 특수효과 `소생`.
  - 테스트: `ReviveTests.cs` 신규(카드 정의·툴팁, 치명 피해 1회 부활·초기화·두 번째 사망 제거·드로우 없음, 직접 파괴 부활, 망각·방전 시 미발동, 온라인 view/AI 복사 유지). `LegacyTests`·`FirewallImmediateTests`의 유산 픽스처를 좀비로 교체, `SkeletonArcherTests`·`SkeletonArcherAssetTests`·`CardDatabaseValidatorTests` 기대값 갱신. `AiChecks SkeletonArcherChecks` 메타데이터 기대값 갱신.
  - 문서: `special_effects.md`(2.19 소생, 유산 목록 갱신), `battle_rules.md`, `card_catalog.md`, `card_details.md`.
- **검증**: `Project333.PvpServer`·`AiChecks` Release 빌드 0 오류, `--skeleton-archer-only`·`--pve-ai-decks-only` PASS. 격리 Unity EditMode(`C:\After333Validation`): 1차 `revive_editmode.xml` 관련 24개 클래스 435건 중 413 PASS → 스켈레톤 유산 전제 테스트 수정 후 `revive_editmode2.xml` 197건 중 192 PASS. 남은 5건은 소생과 무관한 기존 실패(`BattleMulliganDesignTests` 다섯 번째 버튼, `ReleasedCardVisualTests` A-301·Zombie·로봇 목록, `TutorialCombatBattleTests` 건물 이동 토스트), 미수정. 튜토리얼 전투/자원/세션 테스트는 통과. 미검증: Play Mode/실기기, 서버 배포, 부활 전용 연출 없음. (예약 해제.)

## 2026-11-22 — 신규 마법 카드 `제트팩`(`Jetpack`) 추가 (CC-20261122-04)

- **요청**: 과학문명 커먼 마법, 전력 5, 비행 없는 아군·상대 유닛(마스터 제외) 단일 대상에 비행 부여, 중첩 불가, 강화 불가, 드래프트 On·보상 Off, 롱프레스 특수효과 툴팁 `비행`.
- **수정**:
  - `OccupantState`: `HasFlying`은 기존대로 실제(저장되는) 비행 값, 새 `HasGrantedFlying`이 제트팩 부여분 표시. `GrantFlying()`/`RestoreGrantedFlying()`, 망각·마왕 부활·불사조 부활 시 부여 비행 제거(천살성 부여 버서커와 같은 규칙). 저장: `BattleStateViewDto/Factory/Projector`, `AiBattleStateCopy` 키, 서버 `BattleSession` 스냅샷(`HasGrantedFlying`, 기본 false로 구 스냅샷 호환).
  - `JetpackRules.cs`(+`.meta`), `SpellService.CastJetpack`, `SpellCardUseRules`, `BattlePlayerInputController`(대상 강조), `AiActionGenerator`(자기 유닛만), `OccupantSpecialEffectTooltipCatalog`(카드 롱프레스 `비행`; 유닛은 기존 비행 툴팁 자동 표시), `CardDatabaseValidator`, 서버 시전 이벤트 대상 RuntimeId·로그 대상.
  - 데이터: `cards.json`(82종), `Cards/Jetpack.asset`(+`.meta`), `StarterTenCardCatalog`(78종), 사용자 제공 `CardArtwork/Jetpack.png` import `.meta`.
  - 테스트: `JetpackTests.cs` 신규(정의·에셋·카드 툴팁, 아군/상대 유닛 부여·전열 차단 해제·유닛 툴팁, 마스터·건물·기존 비행·부여 비행·봉인·적 은신·빈 칸 거부와 카드 미소모, 망각 제거·기본 비행 유지, 온라인 view/AI 복사 유지), `OwnedCardsUpgradeTableDataTests`(82/78, 강화 불가 마법 22), `ExplosiveReactiveArmourRegistrationTests`(82/78), `CardUpgradeRulesTests` 강화 불가 목록. 문서: `card_catalog.md`, `card_details.md`, `battle_rules.md`.
- **구현 선택(사용자 확인 필요)**: 망각·불사조/마왕 부활 시 부여된 비행 제거, AI는 자기 유닛에만 사용.
- **검증**: `Project333.PvpServer` Release 빌드 0 오류. 격리 Unity EditMode(`C:\After333Validation`, `jetpack_editmode.xml`): `JetpackTests`·`KillingStarTests`·`FlyingDamageTests`·`PhoenixTests`·`OwnedCardsUpgradeTableDataTests`·`CardUpgradeRulesTests`·`CardDatabaseValidatorTests`·`ExplosiveReactiveArmourRegistrationTests`·`OccupantSpecialEffectTooltipCatalogTests`·`OnlineBattleGatewayTests`·`BattlePlayerInputControllerTests` **364/364 PASS**. 미검증: Play Mode/실기기, 서버 배포, 사용 시 별도 VFX 없음. (예약 해제.)

## 2026-11-22 — `마법 증폭진`(`MagicAmplificationCircle`) 마법 → 건물 전환 (CC-20261122-03)

- **요청**: 이름·CardId 유지, 건물 / 판타지 / 커먼, 마나 2, HP 10, 방어 0/0, 일반 공격 불가, 특수효과 주문력+10, 강화 가능(매 레벨 HP+1), 드래프트·보상 On.
- **수정**:
  - `cards.json`: Building, `1x1`, `spellPower: 10`, `specialEffectText: "주문력+10"`, HP 10, `canAttack: false`, 보상 On. `Cards/MagicAmplificationCircle.asset`을 `BuildingCardDefinitionAsset`(마나의 샘 형식)으로 재작성하되 파일·`.meta` GUID 유지(카탈로그 참조 그대로). 보드 스프라이트 없음 → 카드 아트 대체 표시.
  - `MagicAmplificationCircleRules`(건물 수치 + 구 스냅샷용 `EffectId`/`SpellPowerBonus` 유지), `CardLevelStatRules`(매 레벨 HP+1, ATK 없음), `CardDatabaseValidator`(건물 검증으로 교체, 시전 effectId 지원 목록에서 제거), `SpellService`(시전 경로 제거). `SpellPowerRules`·`EndTurnService`·툴팁의 구 지속 효과 처리는 전환 이전 저장 전투 복원을 위해 유지.
  - 테스트: `MagicAmplificationCircleTests` 건물 기준 재작성(정의·강화표·에셋·서버 무관 소환·중첩·턴 종료 유지·방전·툴팁·구 스냅샷 효과), `MeteorTests`/`AiChecks MeteorChecks`의 증폭 준비를 건물 배치로 변경, `AiChecks MagicAmplificationChecks`를 서버 건물 소환·JSON 복원·턴 종료 후 유지 검사로 변경, `CardUpgradeRulesTests`(강화 가능으로 이동), `OwnedCardsUpgradeTableDataTests`(강화 가능 60, 강화 불가 마법 21). 기존 낡은 기대값 `TileCardPreviewTests` 낙진 문구 1건도 현재 확정 문구로 갱신.
  - 문서: `card_catalog.md`(건물 8/마법 36, 보상 On 60, 실제 랜덤 보상 58, 강화 가능 60), `card_details.md`, `battle_rules.md`, `special_effects.md`, `magic_amplification_circle.md`(현재 규칙 + 이전 규칙 이력).
- **검증**: `Project333.PvpServer` Release 빌드 0 오류, `AiChecks` `--magic-amplification-only`·`--meteor-only` PASS. 격리 Unity EditMode(`C:\After333Validation`, `mac_building_editmode.xml`): 관련 12개 클래스 396건 실행 → Meteor 증폭 기대값 28건·낙진 1건 수정 후 재실행(`mac_building_editmode2.xml`) `MeteorTests`·`TileCardPreviewTests`·`MagicAmplificationCircleTests` **112/112 PASS**. 미검증: Play Mode/실기기, 서버 배포, 전용 보드 스프라이트 없음. (예약 해제.)

## 2026-11-22 — 신규 마법 카드 `체력 포션`(`HPPotion`) 추가 (CC-20261122-02)

- **요청**: 판타지 커먼 마법, 마나 1, 아군·상대 유닛/마스터 단일 대상, 즉시 HP 회복(효과수치 10), 강화 가능(레벨마다 +1), 드래프트 On·보상 On.
- **수치**: 회복량 = 10 + 강화 레벨(Lv.13 23), 최대 HP 상한. HP가 가득 찬 대상도 사용 가능(회복 0, 공청석유와 같은 방식). 건물·빈 칸·봉인·은신한 적 제외.
- **수정**: `HPPotionRules.cs`(+`.meta`), `SpellService.CastHPPotion`(`BattleValuePopupRecorder.HealAndRecord`로 팝업·로그 기록), `SpellCardUseRules`, `BattlePlayerInputController`(대상 강조), `AiActionGenerator`(자기 편 HP 깎인 유닛·마스터만), `CardStatDisplay`·`OwnedCardsUpgradeTableData`(라벨 `체력 회복량`), `CardUpgradeRules`, `BattleCombatLogEntryFormatter`(`체력 포션 효과로`), 서버 `BattleSession` 시전 이벤트 대상 RuntimeId·로그 대상, `CardDatabaseValidator`. 데이터: `cards.json`(81종), `Cards/HPPotion.asset`(+`.meta`), `StarterTenCardCatalog`(77종), 사용자 제공 `CardArtwork/HPPotion.png` import `.meta`. 테스트: `HPPotionTests.cs` 신규(정의·에셋·강화표, 아군/상대 유닛·마스터 회복과 상한, 불가 대상·카드 미소모, AI 대상), `OwnedCardsUpgradeTableDataTests`(81/77·강화 가능 59), `ExplosiveReactiveArmourRegistrationTests`(81/77), `CardUpgradeRulesTests` 목록. 문서: `card_catalog.md`(실측 재집계: 보상 On 59, 실제 랜덤 보상 57), `card_details.md`, `battle_rules.md`.
- **검증**: `Project333.PvpServer` Release 빌드 0 오류. 격리 Unity EditMode(`C:\After333Validation`, `hppotion_editmode.xml`): `HPPotionTests`·`ManaPotionTests`·`OwnedCardsUpgradeTableDataTests`·`CardUpgradeRulesTests`·`CardDatabaseValidatorTests`·`ExplosiveReactiveArmourRegistrationTests`·`BattleCombatLogEntryFormatterTests`·`BattlePlayerInputControllerTests` **281/281 PASS**. 미검증: Play Mode/실기기, 서버 배포, 사용 시 별도 VFX 없음. (예약 해제.)

## 2026-11-22 — 신규 마법 카드 `마나포션`(`ManaPotion`) 추가 (CC-20261122-01)

- **요청**: 판타지 커먼 마법, 마나 1, 대상 없음, 턴이 끝날 때까지 주문력 +10(효과수치 10), 중첩 가능, 강화 가능(레벨마다 효과수치 +1), 드래프트 On·보상 On.
- **수정**:
  - `ManaPotionRules.cs`(+`.meta`): `GetSpellPowerBonus(10, level)` = 10 + 레벨(Lv.13 23).
  - `PersistentEffectState.SpellPowerBonus` 신규(기본 0). `SpellService`가 사용 당시 강화 수치를 저장한 지속 효과를 추가, `SpellPowerRules.GetTotal`이 합산, `EndTurnService`가 시전자 턴 종료 시 만료(마법 증폭진과 같은 시점). 저장 경로: `BattleStateViewDto/Factory/Projector`, `AiBattleStateCopy`(복사·키), 서버 `BattleSession` 지속 효과 스냅샷(기본값 0으로 구 스냅샷 호환).
  - 표시: `OccupantStatusTooltipCatalog` 손패·소환물 영향 `마나포션: 주문력 +N`, `CardStatDisplay` 수치·문구, `OwnedCardsUpgradeTableData` 라벨 `주문력 증가량`, `CardUpgradeRules` 강화 가능 등록(→ `RewardCardEligibility` 보상 포함).
  - 데이터: `cards.json`(80종), `Cards/ManaPotion.asset`(+`.meta`), `StarterTenCardCatalog`(76종), 사용자 제공 `CardArtwork/ManaPotion.png` import `.meta`, `CardDatabaseValidator`.
  - 테스트: `ManaPotionTests.cs` 신규(정의·에셋·강화표, Lv.3 두 장 중첩 26·턴 종료 만료·툴팁, 온라인 view/AI 복사 23 유지), `OwnedCardsUpgradeTableDataTests`(80/76·강화 가능 58), `ExplosiveReactiveArmourRegistrationTests`(80/76), `CardUpgradeRulesTests` 목록. 문서: `card_catalog.md`(전체 수치를 `cards.json` 실측으로 재집계: 드래프트 On 76/Off 4, 보상 On 58, 실제 랜덤 보상 56), `card_details.md`, `battle_rules.md`.
- **검증**:
  - `Project333.PvpServer` Release 빌드 0 오류.
  - 격리 Unity EditMode(`C:\After333Validation`, `manapotion_editmode.xml`): 관련 9개 클래스 256건 중 255 PASS. 실패 1건 `MagicAmplificationCircleTests.EndTurn_AppliesToRedDragonThenExpiresBeforeFirewallNextTurn`은 테스트가 마나 3만 주는데 파이어월 비용이 HEAD부터 마나 4라 생기는 기존 실패(이번 변경 무관, 미수정).
  - 미검증: Play Mode/실기기, 서버 배포, 사용 시 별도 VFX 없음. (예약 해제.)

## 2026-11-22 — `방패병`(`Shieldbearer`) 피격·후열 대리 피해 시 공용 수비 방패 보호막 VFX(`DefenseGuardVfx`) 적용 (AG-20261122-01)

- **요청**: 반투명 하늘색 방패 단독 시트(`DefenseGuardSheet.png`)를 `방패병`(`Shieldbearer`)이 직접 피해를 입어 `BeAttacked`가 재생될 때와 후열 유닛 대신 피해를 입을 때 방패병에게 재생되도록 적용.
- **수정**:
  - `Assets/Project333/Resources/Project333/Presentation/Common/DefenseGuardSheet.png` (+`.meta`, Point·무압축·4096): 6프레임(`3072×512`) 반투명 하늘색 방패 시트 등록.
  - `Assets/Project333/Runtime/Presentation/Battle/DefenseGuardVfx.cs` (+`.meta`): 공용 수비 방패 오버레이 컴포넌트 작성(`UsesDefenseGuardVfx`에 `Shieldbearer` 등록, 타일 루트 Canvas `sortingOrder 4908`, `13fps` 약 `0.46초`, 대상 몸통 중앙 추적 및 사망/교체/리셋/비활성화 시 자동 정리).
  - `Assets/Project333/Runtime/Presentation/Battle/TileTextView.cs`: `PlayBeAttackedAnimation()`과 `PlayDamageReactionAnimation()`에서 `TryPlayDefenseGuardVfx()` 호출(직접 공격·원거리/빔·반격·마법·트랩·후열 쉴더 대리 피해·온라인 PvP 피격 경로 전부 자동 커버), `PlayDeathAnimation()`·`ResetCombatPresentation()`·`HideVisual()`·`OnDisable()`·`OnDestroy()`에서 안전 취소·정리.
  - `Assets/Project333/Tests/EditMode/DefenseGuardVfxTests.cs` (+`.meta`): 시트 임포트·6프레임 슬라이싱, 방패병 피격/반응 재생 및 사망·리셋 취소, 일반 유닛 미재생, 후열 유닛 대리 피해(`Shielder`) 흡수 및 방패병 VFX 재생 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_defense_guard.xml`): `DefenseGuardVfxTests` **3/3 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**, 신규 `Assets/` 파일 `.meta` 누락 없음. (미검증: Play Mode / 실기기 시각 확인, 서버 변경 없음, 예약 해제.)
| *(없음)* | — | — | — | `main` (`C:\Project_333`) | 대기 |

## 2026-11-22 — 프로젝트 규칙·특수효과·툴팁·인계 문서 최신화 (AG-20261122-01)

- **요청**: 문서들을 최신 내용(`생체 강화제` 효과 수치 10 조정, `라이프 인젝터`·`나노머신` 추가, 상태이상 툴팁, 최신 79종 카드 집계 등)으로 업데이트.
- **수정**:
  - `AGENTS.md` (UTF-8 24,000 bytes 이하 유지), `PROGRESS.md`, `docs/README.md`, `docs/antigravity_handoff.md`: 상단 최종 갱신일(`2026-11-22 KST`) 및 최신 카드 집계(JSON/domain 79종: 유닛 37·건물 7·마법 35 / 네이티브 카탈로그 75종 / 드래프트 On 74종 / 강화 가능 57종·불가 22종 / `includeInRewards` On 56종 / 실제 랜덤 보상 54종) 반영.
  - `docs/battle_rules.md`, `docs/special_effects.md`: 79종 기준 상단 대조일·목록 갱신, 카드 전용 효과 목록 및 4.3 조합 표에 `생체 강화제`(`BioEnhancer`, 공격력 +10~+23), `라이프 인젝터`(`LifeInjector`, 최대·현재 체력 +10~+23), `나노머신`(`NanoMachine`, 소유자 턴 종료 체력 +10~+23 회복) 추가.
  - `docs/occupant_status_tooltips.md`: 전장 소환물 하단 버프·디버프 표시 목록에 `생체 강화제: 공격력 +N`, `라이프 인젝터: 체력 +N`, `나노머신: 내 턴 종료 시 체력 +N 회복`, `영물:산군 ×n: 공격력 +N` 및 최신 상태이상 문구(`방전`·`스턴`·`빙결`·`환술`·`낙진`) 동기화.
  - `docs/current_project_status.md`, `docs/conversation_decisions.md`, `docs/card_catalog.md`, `docs/card_details.md`, `docs/card_authoring_checklist.md`, `docs/meta_rules.md`, `docs/unit_races.md`: 2026-11-22 기준 카드 집계·확정 결정 요약 동기화.
- **검증**: `AGENTS.md` 바이트 크기(`<= 24,000 bytes`) 및 수정 문서 전체 `git diff --check` **0 경고** 확인. (문서 전용 변경으로 코드·자산·서버·DB 변경 없음, 예약 해제.)

## 2026-11-21 — 신규 마법 카드 `나노머신`(`NanoMachine`) 추가 (AG-20261121-19)

- **요청**: 과학문명 언커먼 마법 `나노머신`(`NanoMachine`, 전력 3, 선택한 내·상대 단일 유닛(마스터 제외)이 소유자 턴 종료 시마다 체력 +10 회복, 중첩 가능, 강화 가능: Lv.1~13 매 레벨 효과 수치 +1 → Lv.13 +23, 드래프트·보상 On) 추가.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/NanoMachineRules.cs` (+`.meta`), `OccupantState.cs`, `CardUpgradeRules.cs`: `NanoMachine` 상수(`CardId="NanoMachine"`, `EffectId="nano_machine"`, `PowerCost=3`, `BaseEffectAmount=10`), `GetHealAmount(baseAmount, upgradeLevel)`, `IsLegalTarget`(유닛 전용, 마스터·건물·봉인·적 은신 제외), `OccupantState.NanoMachineHealAmount` / `AddNanoMachineHeal` / `RestoreNanoMachineHeal`(망각·부활 시 초기화) 및 강화 가능 마법 등록.
  - `Assets/Project333/Runtime/Application/Online/BattleStateViewDto.cs`, `BattleStateViewFactory.cs`, `BattleStateViewProjector.cs`, `AiBattleStateCopy.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`: `NanoMachineHealAmount` 온라인 DTO·스냅샷·AI 복제 키 및 전투 로그(`SpellCast` 대상·턴 종료 회복 기록) 연결.
  - `Assets/Project333/Runtime/Application/Services/SpellService.cs`, `SpellCardUseRules.cs`, `EndTurnService.cs`, `AiActionGenerator.cs`, `CardStatDisplay.cs`: `CastNanoMachine` 구현(`target.AddNanoMachineHeal(healAmount)`), 소유자 턴 종료 시 비억제(`!EffectsSuppressed`) 유닛에 `BattleValuePopupRecorder.HealAndRecord` 발동, 단일 대상 지정 마법 분류, AI 아군 유닛 대상 후보, 카드 좌하단 수치 배지 및 레벨별 효과 문구(`"선택한 유닛(마스터 제외)은 내 턴 종료 시 체력을 {heal} 회복한다."`) 추가.
  - `Assets/Project333/Runtime/Presentation/Battle/BattlePlayerInputController.cs`, `OccupantStatusTooltipCatalog.cs`, `BattleCombatLogEntryFormatter.cs`, `OwnedCardsUpgradeTableData.cs`: 대상 타일 하이라이트, 하단 상태 툴팁 `"나노머신: 내 턴 종료 시 체력 +N 회복"`, 전투 기록 `"나노머신 효과로"`, 보유카드 강화표(`"체력 회복량"`) 추가.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `StarterTen/Cards/NanoMachine.asset` (+`.meta`), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`: `NanoMachine` 등록(전체 79종 / 네이티브 카탈로그 75종 / 마법 35종 / 강화 가능 57종 / 실제 보상 54종) 및 검증 규칙 추가.
  - `Assets/Project333/Tests/EditMode/NanoMachineTests.cs` (+`.meta`), `CardUpgradeRulesTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`: 메타데이터·아트워크(`NanoMachine.png`)·Lv.0~13 강화·소유자별 턴 종료 회복·중첩·방전 억제·망각 해제·마스터/건물/봉인/적 은신 대상 거부 검증 추가 및 총합 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/battle_rules.md`, `docs/meta_rules.md`, `docs/card_authoring_checklist.md`, `docs/README.md`, `docs/antigravity_handoff.md`: 카드 집계 및 상세 명세 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_nanomachine.xml`): `NanoMachineTests`, `LifeInjectorTests`, `BioEnhancerTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `OwnedCardsUpgradeTableDataTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests`, `OccupantStatusTooltipCatalogTests` **264/264 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**, 신규 `Assets/` 파일 `.meta` 누락 없음. (미검증: Play Mode / 실기기 전투 확인 및 서버 배포, 예약 해제.)

## 2026-11-21 — 신규 마법 카드 `라이프 인젝터`(`LifeInjector`) 추가 (AG-20261121-18)

- **요청**: 과학문명 커먼 마법 `라이프 인젝터`(`LifeInjector`, 전력 3, 선택한 내·상대 단일 유닛·마스터의 최대 체력 +10 및 현재 체력 +10 증가, 중첩 가능, 강화 가능: Lv.1~13 매 레벨 효과 수치 +1 → Lv.13 +23, 드래프트·보상 On) 추가.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/LifeInjectorRules.cs` (+`.meta`), `CardUpgradeRules.cs`: `LifeInjector` 상수(`CardId="LifeInjector"`, `EffectId="life_injector"`, `PowerCost=3`, `BaseEffectAmount=10`), `GetHealthBonus(baseAmount, upgradeLevel)`, `IsLegalTarget`(유닛·마스터 허용, 건물·봉인·적 은신 제외) 및 강화 가능 마법 등록.
  - `Assets/Project333/Runtime/Application/Services/SpellService.cs`, `SpellCardUseRules.cs`, `AiActionGenerator.cs`, `CardStatDisplay.cs`: `CastLifeInjector` 구현(`target.ApplyCombatStatBuff(LifeInjectorRules.CardId, maxHpBonus: bonus)` → `MaxHp += bonus`, `CurrentHp += bonus`), 단일 대상 지정 마법 분류, AI 아군 유닛·마스터 대상 후보, 카드 좌하단 수치 배지 및 레벨별 효과 문구(`"선택한 유닛의 최대 체력을 {bonus} 증가시킨다."`) 추가.
  - `Assets/Project333/Runtime/Presentation/Battle/BattlePlayerInputController.cs`, `OccupantStatusTooltipCatalog.cs`, `OwnedCardsUpgradeTableData.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`: 대상 타일 하이라이트, 하단 상태 툴팁 `"라이프 인젝터: 체력 +N"`, 보유카드 강화표(`"최대 체력 증가량"`), 온라인 `SpellCast` 이벤트 및 전투 로그 연결.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `StarterTen/Cards/LifeInjector.asset` (+`.meta`), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`: `LifeInjector` 등록(전체 78종 / 네이티브 카탈로그 74종 / 마법 34종 / 강화 가능 56종 / 실제 보상 53종) 및 검증 규칙 추가.
  - `Assets/Project333/Tests/EditMode/LifeInjectorTests.cs` (+`.meta`), `CardUpgradeRulesTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`: 메타데이터·아트워크(`LifeInjector.png`)·Lv.0~13 강화·피해 입은 마스터(`280/333 -> 290/343`) 및 아군/적 유닛 적용·중첩·상태 툴팁·망각 해제·건물/봉인/적 은신 대상 거부 검증 추가 및 총합 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/battle_rules.md`, `docs/meta_rules.md`, `docs/card_authoring_checklist.md`, `docs/README.md`, `docs/antigravity_handoff.md`: 카드 집계 및 상세 명세 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_lifeinjector.xml`): `LifeInjectorTests`, `BioEnhancerTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `OwnedCardsUpgradeTableDataTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests`, `OccupantStatusTooltipCatalogTests` **261/261 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**, 신규 `Assets/` 파일 `.meta` 누락 없음. (미검증: Play Mode / 실기기 전투 확인 및 서버 배포, 예약 해제.)

## 2026-11-21 — `생체 강화제`(`BioEnhancer`) 기본 효과 수치 `15 → 10` 변경 (AG-20261121-17)

- **요청**: `생체 강화제`(`BioEnhancer`)의 기본 효과 수치(`effectAmount` / `BaseEffectAmount`)를 `15`에서 `10`(매 강화 레벨 +1 유지 → Lv.0 `+10`, Lv.13 `+23`)으로 변경.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/BioEnhancerRules.cs`, `Resources/Project333/Data/cards.json`, `StarterTen/Cards/BioEnhancer.asset`, `CardDatabaseValidator.cs`: `BioEnhancer` 기본 효과 수치를 `15 → 10`으로 변경 및 검증 기준 동기화.
  - `Assets/Project333/Tests/EditMode/BioEnhancerTests.cs`: Lv.0~13 강화 공격력 보너스(`10 + level`, Lv.0 `+10` ~ Lv.13 `+23`) 및 Lv.5 시전·중첩 검증(`+15` × 2회 = `+30`, 툴팁 `"생체 강화제: 공격력 +30"`) 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/battle_rules.md`, `docs/antigravity_handoff.md`: `생체 강화제` 효과 수치 `Lv.0 +10, Lv.13 +23` 동기화.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_bioenhancer_10.xml`): `BioEnhancerTests`, `CardDatabaseValidatorTests`, `OwnedCardsUpgradeTableDataTests`, `OwnedCardsPresentationTests` **144/144 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**. (미검증: Play Mode / 실기기 확인 및 서버 배포, 예약 해제.)

## 2026-11-21 — 신규 마법 카드 `생체 강화제`(`BioEnhancer`) 추가 (AG-20261121-16)

- **요청**: 과학문명 커먼 마법 `생체 강화제`(`BioEnhancer`, 전력 3, 선택한 내·상대 단일 유닛(마스터 제외)의 공격력 +15 증가, 중첩 가능, 강화 가능: Lv.1~13 매 레벨 효과 수치 +1 → Lv.13 +28, 드래프트·보상 On) 추가.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/BioEnhancerRules.cs` (+`.meta`), `CardUpgradeRules.cs`: `BioEnhancer` 상수(`CardId="BioEnhancer"`, `EffectId="bio_enhancer"`, `PowerCost=3`, `BaseEffectAmount=15`), `GetAttackBonus(baseAmount, upgradeLevel)`, `IsLegalTarget`(유닛 전용, 마스터·건물·봉인·적 은신 제외) 및 강화 가능 마법 등록.
  - `Assets/Project333/Runtime/Application/Services/SpellService.cs`, `SpellCardUseRules.cs`, `AiActionGenerator.cs`, `CardStatDisplay.cs`: `CastBioEnhancer` 구현(`target.ApplyCombatStatBuff(BioEnhancerRules.CardId, attackBonus: bonus)`), 단일 대상 지정 마법 분류, AI 아군 유닛 대상 후보, 카드 좌하단 수치 배지 및 레벨별 효과 문구(`"선택한 유닛(마스터 제외)의 공격력을 {bonus} 증가시킨다."`) 추가.
  - `Assets/Project333/Runtime/Presentation/Battle/BattlePlayerInputController.cs`, `OccupantStatusTooltipCatalog.cs`, `OwnedCardsUpgradeTableData.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`: 대상 타일 하이라이트, 하단 상태 툴팁 `"생체 강화제: 공격력 +N"`, 보유카드 강화표(`"공격력 증가량"`), 온라인 `SpellCast` 이벤트 및 `AttackBuffApplied` 전투 로그 연결.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `StarterTen/Cards/BioEnhancer.asset` (+`.meta`), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`: `BioEnhancer` 등록(전체 77종 / 네이티브 카탈로그 73종 / 마법 33종 / 강화 가능 55종 / 실제 보상 52종) 및 검증 규칙 추가.
  - `Assets/Project333/Tests/EditMode/BioEnhancerTests.cs` (+`.meta`), `CardUpgradeRulesTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`: 메타데이터·아트워크(`BioEnhancer.png`)·Lv.0~13 강화·아군/적 유닛 적용·중첩·상태 툴팁·망각 해제·마스터/건물/봉인/적 은신 대상 거부 검증 추가 및 총합 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/battle_rules.md`, `docs/meta_rules.md`, `docs/card_authoring_checklist.md`, `docs/README.md`, `docs/antigravity_handoff.md`: 카드 집계 및 상세 명세 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_bioenhancer.xml`): `BioEnhancerTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `OwnedCardsUpgradeTableDataTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests`, `OccupantStatusTooltipCatalogTests` **258/258 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**, 신규 `Assets/` 파일 `.meta` 누락 없음. (미검증: Play Mode / 실기기 전투 확인 및 서버 배포, 예약 해제.)

## 2026-11-21 — `개방 거지`(`GaebangBeggar`) 공격·반격 시 하얀색 검흔 VFX 연결 (AG-20261121-15)

- **요청**: `개방 거지`(`GaebangBeggar`)가 공격할 때도 하얀색 검흔 VFX(`WhiteDiagonalSlashSheet`)가 재생되도록 연결.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/SangunClawSlashVfx.cs`: `UsesWhiteDiagonalSlashVfx(string cardId)`에 `cardId == "GaebangBeggar"` 추가(`BattleBootstrapper.TryPlayClawSlashVfx`를 통해 일반 공격·반격·`StartContactExchangeEffect` 시 고정 타일 크기 하얀 대각선 검흔 재생).
  - `Assets/Project333/Tests/EditMode/SangunTests.cs`: `"GaebangBeggar"`의 `UsesWhiteDiagonalSlashVfx == true` 검증 추가.
  - `docs/antigravity_handoff.md`: 하얀 대각선 검흔 적용 근거리 유닛 목록에 `개방 거지` 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_beggar_slash.xml`): `SangunTests`, `GaebangBeggarTests` **8/8 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**. (미검증: Play Mode / 실기기 시각 확인, 서버·DB 변경 없음, 예약 해제.)

## 2026-11-21 — 롱프레스 상태이상 툴팁(`방전`·`빙결`·`환술`) 문구 수정 (AG-20261121-14)

- **요청**: 롱프레스 창 상태이상 툴팁 중 `방전`, `빙결`, `환술`을それぞれ `'방전:모든 행동 불가 및 모든 효과·방어력 무효화, 받는 데미지 3배'`, `'빙결:공격·반격·액티브 발동·이동·전열 차단 불가'`, `'환술:공격 시 무작위 대상을 공격한다.'`로 수정.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/OccupantStatusTooltipCatalog.cs`: `BuildAttached`의 `IsDrained`, `IsFrozen`, `IsUnderHuanShu` 상태이상 툴팁 문구를 사용자 지정 문구로 변경.
  - `Assets/Project333/Tests/EditMode/OccupantStatusTooltipCatalogTests.cs`, `OccupantSpecialEffectTooltipCatalogTests.cs`, `StunFreezeTooltipTests.cs`, `HuanShuTests.cs`, `TileCardPreviewTests.cs`: 부착 상태이상 툴팁 기대값 동기화.
  - `docs/special_effects.md`, `docs/conversation_decisions.md`: 상태이상 툴팁 표기 동기화.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_status_tooltips.xml`): `OccupantStatusTooltipCatalogTests`, `OccupantSpecialEffectTooltipCatalogTests`, `StunFreezeTooltipTests`, `HuanShuTests` **62/62 PASS** (`TileCardPreviewTests`는 방전 툴팁 포함 27/28 PASS, 기존 `Show_AttachedEffectsAreBelowAndPlayerInfluencesAreAboveTheCard` `"낙진"` 1건 제외).
  - `git diff --check` 수정 파일 대상 **0 경고**. (서버·DB·씬 변경 없음, 예약 해제.)

## 2026-11-21 — `공중전함`(`SkyBattleship`) 함포빔 충전·발사·폭발 VFX 제작 및 전투 연출 연결 (AG-20261121-10)

- **요청**: 사용자가 등록한 `공중전함`(`SkyBattleship`) 카드의 `Attack` 애니메이션(함포 충전·발사)에 어울리는 함포빔 공격 VFX 제작 및 전투 연출 연결.
- **수정**:
  - `Tools/Art/PixelStyle/Vfx/SkyBattleshipCannon/sky_battleship_cannon_vfx.py`: `SkyBattleship` 야마토 포구 색감(ENDESGA 64 오렌지·골드·화이트)과 일치하는 4프레임 펄싱 플라즈마 빔 시트(`SkyBattleshipBeamSheet.png`, `2048×512`)와 6프레임 명중 폭발 시트(`SkyBattleshipImpactSheet.png`, `3072×512`) 생성기 작성 (`TempBuild/SkyBattleshipVfx/`).
  - `Assets/Project333/Resources/Project333/Presentation/SkyBattleship/`: `SkyBattleshipBeamSheet.png`, `SkyBattleshipImpactSheet.png` (+폴더/텍스처 `.meta`, Point·무압축·4096) 등록.
  - `Assets/Project333/Runtime/Presentation/Battle/SkyBattleshipPresentationAssets.cs`, `SkyBattleshipCannonAttack.cs` (+`.meta`): `Attack` 클립 길이의 앞 `2/6`에 충전 시간 자동 동기화(`ResolveWindupDuration`), `ChargeEmitterPoint` 포구 3겹 회전 충전 글로우(`PlayCharge`), `FireEmitterPoint`→대상 `GetVisualImpactWorldPosition()` 양방향 픽셀아트 플라즈마 빔+포구 섬광+6프레임 명중 폭발(`PlayShot`), `Cancel`/`OnDisable`/`OnDestroy` 정리 구현.
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `_skyBattleshipCannonAttack` 필드·취소·`GetSkyBattleshipCannonAttack`·`PlaySkyBattleshipCannonExchange` 연결(제자리 부유 `travelDuration = 0`, 충전→발사 시점 피해 팝업/피격 애니메이션/공통 `UnitHit` 동기화, 로컬·AI·온라인 공격 공통 지원).
  - `Assets/Project333/Tests/EditMode/SkyBattleshipCannonPresentationTests.cs` (+`.meta`): 시트 임포트·슬라이싱, 충전 타이밍 동기화, 양방향 포구→대상 빔·폭발 좌표 및 취소 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_skybattleship_vfx.xml`): `SkyBattleshipCannonPresentationTests` **3/3 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**, 신규 `Assets/` 파일 `.meta` 누락 없음. (미검증: Play Mode / 실기기 시각 확인, `Assets/Unit/SkyBattleship/` 사용자 자산 보존·미수정, 예약 해제.)

## 2026-11-21 — `공중전함`(`SkyBattleship`) 기본 체력 `100 → 80` 변경 (AG-20261121-13)

- **요청**: `공중전함`(`SkyBattleship`)의 기본 체력을 `100`에서 `80`(표준 강화 Lv.13 `104/89`)으로 변경.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `StarterTen/Cards/SkyBattleship.asset`, `CardDatabaseValidator.cs`: `SkyBattleship` 기본 HP를 `100 → 80`으로 변경 및 검증 기준 동기화.
  - `Assets/Project333/Tests/EditMode/SkyBattleshipTests.cs`: 기본 HP `80` 및 Lv.1~13 표준 강화 결과(Lv.13 `104/89`) 검증 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/battle_rules.md`, `docs/antigravity_handoff.md`: `공중전함` HP `80`(Lv.13 `104/89`) 동기화.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_skybattleship_hp80.xml`): `SkyBattleshipTests`, `CardDatabaseValidatorTests`, `OwnedCardsUpgradeTableDataTests`, `OwnedCardsPresentationTests` **145/145 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**. (미검증: Play Mode / 실기기 확인 및 서버 배포, 예약 해제.)

## 2026-11-21 — 주요 규칙·인계·체크리스트 문서 최신 상태 동기화 (AG-20261121-12)

- **요청**: 문서들의 내용을 최신 내용으로 업데이트.
- **수정**:
  - `AGENTS.md` (UTF-8 24,000 bytes 이하 유지), `PROGRESS.md`, `docs/README.md`: 상단 최종 갱신일(`2026-11-21 KST`) 및 현재 카드 집계(JSON/domain 76종: 유닛 37·건물 7·마법 32 / 네이티브 카탈로그 72종 / 드래프트 On 71종 / 강화 가능 54종·불가 22종 / `includeInRewards` On 53종 / 실제 랜덤 보상 51종) 최신화.
  - `docs/antigravity_handoff.md`: `2026-11-17 ~ 2026-11-21 신규 카드·종족·UI·연출 요약` 절 추가(신규·변경 카드 19건, `'로봇'→'기계'` 종족 표시명 변경, 드래프트 런 포기 버튼, 스턴 툴팁 문구, 임시 복제 핸드 카드 환영 틴트/맥동/모래시계 확대, `EmpVfx`·`FlashbangVfx`·`HuashanSwordQi`·`WhiteDiagonalSlashSheet`·할퀴기·대지 융기 VFX 및 픽셀 아트 기준 요약).
  - `docs/special_effects.md`: `현재 목록 한눈에 보기 (2026-11-21)` 76종 기준으로 공통 특수효과 18종 표(`관통`, `비행`, `은신`, `불굴`, `버서커`, `속공`, `전력 소모:n`), 상태이상·봉인 표(`방전`, `망각`, `환술`, `낙진`, `스턴`, `빙결`), 카드 전용 효과 및 4.3 조합 표(`섬광탄`, `천살성`, `불사조`, `살수`/`살문주`, `개방 거지`, `영약:공청석유`, `EMP`, `기계` 종족 표기) 갱신.
  - `docs/battle_rules.md`: 상단 대조 기준일(`2026-11-21`), `마법 증폭진` 드래프트 On 반영, `2026-11-17 ~ 2026-11-21 추가·확정 카드 규칙 요약` 절 추가.
  - `docs/meta_rules.md`, `docs/card_authoring_checklist.md`, `docs/conversation_decisions.md`, `docs/card_details.md`: 76종/네이티브 72종/실제 보상 51종 수치, `기계` 종족 표기, `객잔` 기 +1, `마정석 꾸러미` 골드 6, `EMP` 8프레임 폭발 VFX 및 11-17~11-21 확정 결정 요약 동기화.
- **검증**: `AGENTS.md` 바이트 크기(`21,617 bytes <= 24,000 bytes`) 및 수정 문서 전체 `git diff --check` **0 경고** 확인. (문서 전용 변경으로 코드·자산·서버·DB 변경 없음, 예약 해제.)

## 2026-11-21 — `EMP` 카드 상대 전장 중앙 폭발 VFX 연출 연결 (AG-20261121-09)

- **요청**: `EMP` 카드 사용 시 시안으로 제작한 8프레임 EMP 폭발 애니메이션 스프라이트(`TempBuild/EmpVfx/EmpExplosionSheet.png`)가 상대 전장 중앙에서 재생되도록 연결.
- **수정**:
  - `Assets/Project333/Resources/Project333/Presentation/Emp/EmpExplosionSheet.png` (+폴더/텍스처 `.meta`, Point·무압축·4096): `4096×512` 8프레임 시트 등록.
  - `Assets/Project333/Runtime/Presentation/Battle/EmpVfx.cs` (+`.meta`): 시전자 기준 상대 타일(`Player` 시전 시 `AITileViews`, `AI` 시전 시 `PlayerTileViews`) 5×2 전장 중앙에 8프레임(`12fps`, `0.667초`, `sortingOrder 4907`, `FieldSizeMultiplier 1.25`)으로 EMP 폭발 오버레이를 재생하고 `Cancel`/`OnDisable`/`OnDestroy` 정리 처리.
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `_empVfx` 필드·취소·`PlayEmp` 추가, 로컬 플레이어 드래그(상대 전장 드롭 및 허공 시전)·로컬 AI 시전·온라인 `SpellCast` 이벤트 모두 `EmpRules.EffectId` → `PlayEmp` / `EmpVfx.DurationSeconds` 경로로 연결.
  - `Assets/Project333/Tests/EditMode/EmpPresentationTests.cs` (+`.meta`): 시트 임포트·8프레임 512×512 슬라이싱, 시전자별 상대 전장 중앙 배치·취소, `BattleBootstrapper` 효과 ID·지속 시간 해석 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_emp_vfx.xml`): `EmpPresentationTests`, `EmpTests` **5/5 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**, 신규 `Assets/` 파일 `.meta` 누락 없음. (미검증: Play Mode / 실기기 시각 확인, 서버 변경 없음, 예약 해제.)

## 2026-11-21 — 신규 유닛 카드 `공중전함`(`SkyBattleship`) 추가 (AG-20261121-11)

- **요청**: 과학문명 언커먼 유닛 `공중전함`(`SkyBattleship`, 전력 10, 기계(`Robot`), ATK 100 / HP 100, 물방/마방 0/0, 원거리/물리, 이동 가능, `비행`, `전력 소모:5`, 표준 강화 Lv.3/6/9/13 ATK +1 및 나머지 HP +1 → Lv.13 104/109, 드래프트·보상 On) 추가.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `StarterTen/Cards/SkyBattleship.asset` (+`.meta`), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`: `SkyBattleship` 등록(전체 76종 / 네이티브 카탈로그 72종 / 유닛 37종 / 네이티브 유닛 35종 / 강화 가능 54종) 및 `ValidateSkyBattleship` 추가.
  - `Assets/Project333/Tests/EditMode/SkyBattleshipTests.cs` (+`.meta`), `UnitRaceTests.cs`, `CardUpgradeRulesTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`, `OwnedCardsPresentationTests.cs`: 메타데이터·Lv.1~13 표준 강화·`비행`/`전력소모: 5`/`방전` 툴팁·전력 유지비 5 방전·`EMP`/`로봇 합체` 자격·`종족: 기계` 표시 검증 추가 및 총합 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/unit_races.md`: 카드 집계·상세 명세·종족 목록 및 `로봇 공장` 후보 목록 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_skybattleship.xml`): `SkyBattleshipTests`, `UnitRaceTests`, `CardDatabaseValidatorTests`, `CardUpgradeRulesTests`, `OwnedCardsUpgradeTableDataTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests`, `RobotFactoryTests`, `EmpTests` **301/301 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**, 신규 `Assets/` 파일 `.meta` 누락 없음. (미검증: `CardArtwork/SkyBattleship.png` 및 `Assets/Unit/SkyBattleship/` 스프라이트·Animator 미등록, Play Mode / 실기기 확인 및 서버 배포, 예약 해제.)

## 2026-11-21 — `로봇` 종족 표시명 및 관련 효과·안내 문구를 `기계`로 변경 (AG-20261121-10)

- **요청**: `로봇` 종족을 `기계` 종족으로 변경(사용자 확정: 내부 식별자 `UnitRace.Robot` / `cards.json` `"Robot"` 및 카드 이름 `로봇 합체`·`로봇 공장`은 호환성 위해 유지하고, 종족 표시명과 `로봇 합체`·`로봇 공장` 효과·전투 안내 문구·문서를 `기계`로 변경).
- **수정**:
  - `Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardsSceneController.cs`: `FormatUnitRaces`의 `UnitRace.Robot` 표시명을 `"로봇"` → `"기계"`로 변경.
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `RobotFusion`·`RobotFactory`의 `effectText`/`specialEffectText` 내 종족 지칭을 `기계 유닛`/`기계`로 변경(카드 이름 유지).
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`, `BattlePlayerInputController.cs`: 로봇 합체 대상 부족·선택 안내 문구를 `기계 유닛`/`기계 N기 선택됨`으로 변경.
  - `Assets/Project333/Tests/EditMode/OwnedCardsPresentationTests.cs`: `A-111`·`A-212`·`A-301`의 상세 표시가 `"종족: 기계"`로 출력되는지 테스트 케이스 3건 추가.
  - `docs/unit_races.md`, `docs/card_catalog.md`, `docs/card_details.md`, `docs/special_effects.md`: `A-111`·`A-212`·`A-301` 종족 표기 및 `로봇 합체`·`로봇 공장` 설명 동기화.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_machine_race.xml`): `OwnedCardsPresentationTests`, `UnitRaceTests`, `CardDatabaseValidatorTests`, `RobotFusionSpellTests`, `RobotFactoryTests` **177/177 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**. (미검증: Play Mode / 실기기 확인 및 `cards.json` 반영을 위한 서버 배포·클라이언트 빌드, 예약 해제.)

## 2026-11-21 — 신규 마법 카드 `EMP`(`EMP`) 추가 (AG-20261121-09)

- **요청**: 과학문명 커먼 마법 `EMP`(`EMP`, 전력 1, 강화 불가, 드래프트 On·보상 Off, 상대 전장의 전력을 소모하는 모든 소환물 방전, 롱프레스 특수효과 툴팁에 `방전` 표시) 추가.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/EmpRules.cs` (+`.meta`): `EMP` 상수(`CardId="EMP"`, `EffectId="emp"`, `PowerCost=1`) 및 `IsAffectedTarget(OccupantState)`(살아 있고 마스터·봉인·소멸이 아니며 `SciencePowerUpkeep > 0`인 유닛·건물) 정의.
  - `Assets/Project333/Runtime/Application/Services/SpellService.cs`, `AiActionGenerator.cs`: 비지정 마법 `CastEmp` 구현(상대 전장의 대상 소환물 전체 `IsDrained = true` 적용), AI 후보 생성(상대 전장에 미방전 전력 소모 소환물이 1기 이상 있을 때 사용) 추가.
  - `Assets/Project333/Runtime/Presentation/Battle/BattlePlayerInputController.cs`, `OccupantSpecialEffectTooltipCatalog.cs`: 허공 드래그 시 상대 전장 전체 하이라이트 추가, `EMP` 롱프레스 특수효과 툴팁에 `방전` 항목 표시.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `CardArtwork/EMP.png.meta`, `StarterTen/Cards/EMP.asset` (+`.meta`), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`: `EMP` 등록(전체 75종 / 네이티브 카탈로그 71종 / 강화 불가 22종) 및 검증 추가.
  - `Assets/Project333/Tests/EditMode/EmpTests.cs` (+`.meta`), `OccupantSpecialEffectTooltipCatalogTests.cs`, `CardDatabaseValidatorTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`: 메타데이터·아트워크·강화 불가·`방전` 툴팁·상대 전력 소모 유닛/건물 방전(비소모·마스터·봉인·소멸·아군 로봇 제외) 테스트 추가 및 총합 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`: 카드 집계 및 상세 명세 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_emp.xml`): `EmpTests`, `OccupantSpecialEffectTooltipCatalogTests`, `CardDatabaseValidatorTests`, `OwnedCardsUpgradeTableDataTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests` **258/258 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**, 신규 `Assets/` 파일 `.meta` 누락 없음. (미검증: Play Mode / 실기기 전투 확인 및 서버 배포, 예약 해제.)

## 2026-11-21 — 신규 유닛 카드 `개방 거지`(`GaebangBeggar`) 추가 및 보드 애니메이션 반영 (AG-20261121-08)

- **요청**: 무림 커먼 유닛 `개방 거지`(`GaebangBeggar`, 기 2, 인간, ATK 10 / HP 5, 물방/마방 0/0, 근거리/물리, 이동 가능, 효과 `상대 마스터에게 피해를 입힐 시 골드+1`, 표준 강화 Lv.3/6/9/13 ATK +1 및 나머지 HP +1, 드래프트·보상 On) 추가 및 `TempBuild/GaebangBeggarPixel/` 애니메이션 스프라이트를 `Assets/Unit/GaebangBeggar/`에 반영.
- **수정**:
  - `Assets/Unit/GaebangBeggar/` (+`.meta`): `Idle.png`(2f), `Run.png`(4f), `Attack.png`(4f), `Death.png`(5f), `BeAttacked.png`(2f) 복사 및 `512×512` Multiple Sprite 슬라이싱(Point, 무압축), 12fps `.anim` 5종 및 `GaebangBeggar.controller` 생성.
  - `Assets/Project333/Runtime/Domain/Cards/GaebangBeggarRules.cs` (+`.meta`): `GaebangBeggar` 상수·판별 및 `MasterDamageGoldGain = 1` 정의.
  - `Assets/Project333/Runtime/Application/Services/AttackService.cs`: `ResolveGaebangBeggarMasterDamageGold` 구현 — `개방 거지`가 상대 마스터에게 실제 피해(`actualDamage > 0`)를 입힐 때(일반 공격·근접 반격·쉴더 초과 피해 포함, 동시 반격 사망 포함; 유닛/건물·쉴더 완전 흡수·0 피해·환술 아군 마스터 타격·망각/방전/봉인 제외) 소유자 전투 골드 +1 및 `BattleResourceChangeEvent` 기록.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `StarterTen/Cards/GaebangBeggar.asset` (+`.meta`, `_boardSprite`/`_boardAnimatorController` 연결), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`: `GaebangBeggar` 등록(전체 74종 / 네이티브 카탈로그 70종 / 유닛 36종 / 네이티브 유닛 34종) 및 `ValidateGaebangBeggar` 추가.
  - `Assets/Project333/Tests/EditMode/GaebangBeggarTests.cs` (+`.meta`), `CardDatabaseValidatorTests.cs`, `UnitRaceTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`: 메타데이터·Lv.1~13 강화·보드 스프라이트/Animator·상대 마스터 피해/반격/동시사망/쉴더/환술/망각/무적 테스트 추가 및 총합 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/unit_races.md`: 카드 집계·상세 명세·종족 목록 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_gaebangbeggar.xml`): `GaebangBeggarTests`, `CardDatabaseValidatorTests`, `UnitRaceTests`, `OwnedCardsUpgradeTableDataTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests` **286/286 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**, 신규 `Assets/` 파일 `.meta` 누락 없음. (미검증: `CardArtwork/GaebangBeggar.png` 미등록, Play Mode/실기기 전투 확인 및 서버 배포, 예약 해제.)

## 2026-11-21 — 임시 복제 핸드 카드 환영 틴트·반투명 맥동 및 모래시계 시인성 보강 (AG-20261121-07)

- **요청**: 복제 특수효과로 생성된 임시 사본 카드가 턴 종료 시 사라짐을 직관적으로 알 수 있도록 안 A(청백색 환영 틴트 + `0.80 ↔ 1.00` 2초 주기 맥동 + 드래그/선택 시 선명 복원 + 숫자/모래시계 선명 유지 + 모래시계 소폭 확대) 적용.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Hand/HandCardTextView.TemporaryReplicate.cs`: `EvaluateTemporaryReplicateArtworkColor` 구현 — 임시 복제 카드 아트에 청백색 틴트(`#C8F0FF`)와 `0.80 ↔ 1.00` 2초 주기 알파 맥동 적용, 드래그(`_isRuntimeDragActive`)·선택(`Selected`/`MulliganSelected`) 시 `alpha = 1.0`으로 선명 복원, 일반 카드는 원색 유지.
  - `Assets/Project333/Runtime/Presentation/Hand/TemporaryReplicateHourglass.cs`: 모래시계 아이콘 너비를 카드 폭의 `9.5% → 13.5%`로 확대하고 우상단 내부 여백(`2%`)을 유지해 카드 경계 안에서 또렷하게 표시.
  - `Assets/Project333/Tests/EditMode/TemporaryReplicatePresentationTests.cs`: 임시 복제 카드 청백색 틴트·맥동 상/하한·포커스 시 `alpha = 1.0` 복원·일반 카드 미변경 테스트 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_tempreplicate_visual.xml`): `TemporaryReplicatePresentationTests` **9/9 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**. (미검증: Play Mode / 실기기 핸드 시각 확인, 클라이언트 Presentation 전용으로 서버 재배포 불필요, 예약 해제.)

## 2026-11-21 — `개방 거지`(`GaebangBeggar`) 무림 6종 풍 애니메이션 스프라이트 시안 제작 (AG-20261121-07)

- **요청**: `소림1대제자`·`소림장로`·`화산1대제자`·`화산장로`·`살수`·`살문주` 6종의 `Attack`, `Idle`, `Death`, `Run` 스프라이트 그래픽 풍으로 `개방 거지` 애니메이션 스프라이트 시안 제작.
- **작업 내용**:
  - `Tools/Art/PixelStyle/Characters/GaebangBeggar/gaebang_beggar_sprites.py`: 무림 6종 공통 `512×512` 셀·`12px` 격자(`OX=4, OY=4`, 바닥 여백 `16px` / `y_max=496`)·ENDESGA 64 팔레트 기준의 결정적 생성기 작성. 헝클어진 갈색 머리, 녹색·갈색 패치가 기워진 회색 삼베 누더기와 어두운 붉은 허리띠(`GaebangChief` 계열 조화), 마디·잎이 달린 녹색 대나무 지팡이(타구봉), `Attack[2]` 무림 공용 흰색 초승달 잔상 아크, `Death[2~4]` 쓰러짐+떨어진 죽봉+흰 실루엣 2컷, `BeAttacked` 빨강 실루엣 2컷 구성.
  - 출력(`TempBuild/GaebangBeggarPixel/`): `Idle.png`(2f, `1024×512`), `Run.png`(4f, `2048×512`), `Attack.png`(4f, `2048×512`), `Death.png`(5f, `2560×512`), `BeAttacked.png`(2f, `1024×512`), `preview.png`, `comparison_murim6.png`, GIF 5종. (`Assets/` 미수정)
- **검증**:
  - 전 5종 시트 자동 규격 검증 PASS(`colors=19`, `off=0`, `partial=0`, `bad12=0`, 전 프레임 `ymax=496`, `border=0`) 및 무림 6종 비교표 시각 검수 완료. (미검증: `Assets/Unit/` 반영 및 Unity Animator/카드 등록은 사용자 승인 후 진행, 예약 해제.)

## 2026-11-21 — 신규 마법 카드 `영약:공청석유`(`StalactiteMilk`) 추가 (AG-20261121-06)

- **요청**: 무림 레어 마법 `영약:공청석유`(`StalactiteMilk`, 기 3, 강화 불가, 드래프트 On·보상 Off, 아군·상대 단일 유닛(마스터 제외) 체력 완전 회복 + 모든 상태이상 해제) 추가 및 해제 가능한 상태이상 목록 정리.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/StalactiteMilkRules.cs` (+`.meta`), `OccupantState.cs`: `IsLegalTarget`(유닛 전용, 마스터·건물·봉인·상대 은신 제외) 및 `ClearStatusDebuffs()`(스턴·빙결·환술·낙진·방전·망각 해제 + 오라 갱신) 추가.
  - `Assets/Project333/Runtime/Application/Services/SpellService.cs`, `SpellCardUseRules.cs`, `AiActionGenerator.cs`: `CastStalactiteMilk` 구현(`ClearStatusDebuffs()` + 대상 `cheonra_jimang` 지연 파괴 만료 + `BattleValuePopupRecorder.HealAndRecord`로 `MaxHp`까지 완전 회복), 대상 지정 마법 등록, AI 아군 회복/정화 후보 추가.
  - `Assets/Project333/Runtime/Presentation/Battle/BattlePlayerInputController.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`: 대상 타일 강조 및 온라인 `SpellCast` 이벤트/전투 로그 단일 대상 연결.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `CardArtwork/StalactiteMilk.png.meta`, `StarterTen/Cards/StalactiteMilk.asset` (+`.meta`), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`: `StalactiteMilk` 등록(전체 73종 / 네이티브 카탈로그 69종) 및 검증 추가.
  - `Assets/Project333/Tests/EditMode/StalactiteMilkTests.cs` (+`.meta`), `CardDatabaseValidatorTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`: 완전 회복·7종 상태이상 해제·마스터/건물/봉인/상대 은신 대상 거부 및 총합(73종 / 카탈로그 69종 / 강화 불가 21종) 테스트 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`: 카드 집계 및 상세 명세 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_stalactitemilk.xml`): `StalactiteMilkTests`, `CardDatabaseValidatorTests`, `OwnedCardsUpgradeTableDataTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests` **235/235 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**. (미검증: Play Mode / 실기기 전투 확인 및 서버 배포, 예약 해제.)

## 2026-11-21 — `살수`·`살문주` 공격 및 반격 흰색 검기 VFX 연결 (AG-20261121-05)

- **요청**: `살수`(`Assassin`)와 `살문주`(`MasterAssassin`)도 공격 및 반격 시 흰색 검기 VFX(`HuashanSwordQi`)가 재생되도록 연결.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/HuashanSwordQiPresentationAssets.cs`: `IsSwordQiAttacker`에 `Assassin`·`MasterAssassin` 추가, 관통 비행 여부는 `UsesPiercingSwordQi`(`Huashan_1st_Disciple`·`HuashanElder`만 `true`, 비관통인 `Assassin`·`MasterAssassin`은 `false`)로 분리.
  - `Assets/Project333/Runtime/Presentation/Battle/HuashanSwordQi.cs`: 반격 전용 슬롯(`_counterQi`, `_counterStrike`, `counterattack: true`) 추가해 공격과 반격 검기가 동시에 재생되어도 서로 취소하지 않도록 분리.
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: 공격 시 `UsesPiercingSwordQi` 기준 관통 비행 분기, 반격 시 `PlayHuashanSwordQiCounterattack`으로 방어자→공격자 방향 비관통 흰색 검기 재생 및 연출 길이 반영.
  - `Assets/Project333/Tests/EditMode/HuashanSwordQiPresentationTests.cs`: `Assassin`·`MasterAssassin`의 `IsSwordQiAttacker == true` 및 `UsesPiercingSwordQi == false` 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_swordqi_assassin.xml`): `HuashanSwordQiPresentationTests`, `ManaCannonCombatPresentationTests` **11/11 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**. (미검증: Play Mode / 실기기 전투 시각 확인, 예약 해제.)

## 2026-11-21 — 롱프레스 스턴 상태이상 툴팁 문구 변경 (AG-20261121-04)

- **요청**: 스턴 상태이상 시 롱프레스 창의 스턴 툴팁을 `'스턴'`에서 `'스턴:공격·반격·액티브 불가'`로 변경.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/OccupantStatusTooltipCatalog.cs`: `occupant.IsStunned` 툴팁 텍스트를 `"스턴:공격·반격·액티브 불가"`로 변경.
  - `Assets/Project333/Tests/EditMode/StunFreezeTooltipTests.cs`: 스턴 상태이상 툴팁 기대값 동기화.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_stun_tooltip.xml`): `StunFreezeTooltipTests`, `OccupantStatusTooltipCatalogTests` **28/28 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**. (서버·DB·씬 변경 없음, 예약 해제.)

## 2026-11-21 — 신규 유닛 카드 `살문주`(`MasterAssassin`) 추가 (AG-20261121-03)

- **요청**: 무림 커먼 유닛 `살문주`(`MasterAssassin`, 기 7, 인간, 50/20, 물방/마방 0/0, 근거리/물리, 이동 가능, `은신`, `다른 유닛을 처치 시 1 골드를 얻고 은신한다.`, 표준 강화 Lv.3/6/9/13 ATK +1 및 나머지 HP +1, 드래프트·보상 On) 추가. 일반 공격으로 다른 유닛을 처치하면 전투 골드 +1을 얻고, 살아남을 경우 다시 은신 상태에 돌입.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/MasterAssassinRules.cs` (+`.meta`): `MasterAssassin` 상수·판별 및 `KillGoldGain = 1` 정의.
  - `Assets/Project333/Runtime/Application/Services/AttackService.cs`: `CountDefeatedOtherUnits`, `ShouldReenterKillHiding`, `ResolveMasterAssassinKillGold` 구현 — 일반 공격으로 다른 유닛(`OccupantKind.Unit`)을 처치하면 전투 골드 +1 획득 + `BattleResourceChangeEvent` 기록(동시 반격으로 살문주가 사망해도 골드 획득), 살아남았고 효과가 무효화되지 않은 경우 `ReenterHiding()` 호출(건물·마스터 처치, 대상 생존, 반격 처치, 망각·방전·봉인 중 미발동).
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `CardArtwork/MasterAssassin.png.meta`, `StarterTen/Cards/MasterAssassin.asset` (+`.meta`), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`: `MasterAssassin` 등록(전체 72종 / 네이티브 카탈로그 68종) 및 `ValidateMasterAssassin` 추가. (`Assets/Unit/MasterAssassin/`에 `.controller`가 없어 `_boardSprite`/`_boardAnimatorController`는 비움)
  - `Assets/Project333/Tests/EditMode/MasterAssassinTests.cs` (+`.meta`), `CardDatabaseValidatorTests.cs`, `UnitRaceTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`: 처치 후 생존 시 골드 +1·재은신, 동시 반격 사망 시 골드 +1 유지, 대상 생존·건물 파괴·망각 시 미발동 및 총합(72종 / 유닛 35종 / 카탈로그 68종 / 네이티브 유닛 33종 / 강화 가능 52종) 테스트 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/unit_races.md`: 카드 집계, 상세 명세, 특수효과(`은신: 살수, 살문주`) 및 종족 목록 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_masterassassin.xml`): `MasterAssassinTests`, `AssassinTests`, `CardDatabaseValidatorTests`, `UnitRaceTests`, `OwnedCardsUpgradeTableDataTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests` **290/290 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**.
  - 미검증: `Assets/Unit/MasterAssassin/` 보드 스프라이트 슬라이싱/`MasterAssassin.controller` 생성 후 연결, Play Mode/실기기 전투 확인 및 서버 배포. (예약 해제.)

## 2026-11-21 — 신규 유닛 카드 `살수`(`Assassin`) 추가 (AG-20261121-02)

- **요청**: 무림 커먼 유닛 `살수`(`Assassin`, 기 4, 인간, 40/10, 물방/마방 0/0, 근거리/물리, 이동 가능, `은신`, `다른 유닛을 처치 시 은신한다.`, 표준 강화 Lv.3/6/9/13 ATK +1 및 나머지 HP +1, 드래프트·보상 On) 추가. 일반 공격으로 다른 유닛을 처치하고 살아남으면 다시 은신 상태에 돌입.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/AssassinRules.cs` (+`.meta`), `OccupantState.cs`: `AssassinRules` 상수·판별 및 `ReenterHiding()` 추가(`HasHiding && HidingRevealed && IsAlive && !EffectsSuppressed`).
  - `Assets/Project333/Runtime/Application/Services/AttackService.cs`: `ShouldReenterAssassinHiding(...)` 추가 — 일반 공격으로 다른 유닛(`OccupantKind.Unit`)을 처치하고 반격·사망 처리 이후에도 살아남았고 효과가 무효화되지 않은 경우 `attacker.ReenterHiding()` 호출(건물·마스터 처치, 생존 대상, 반격 처치, 망각·방전·봉인 중 발동 안 함). 온라인 뷰/스냅샷/AI 복사/전투 로그는 기존 `HasHiding`/`HidingRevealed` 경로로 자동 동기화.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `CardArtwork/Assassin.png.meta`, `StarterTen/Cards/Assassin.asset` (+`.meta`), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`: `Assassin` 등록(전체 71종 / 네이티브 카탈로그 67종, 기존 추가된 `Inn` 포함) 및 `ValidateAssassin` 추가. (`Assets/Unit/Assassin/`에 `.controller`가 없어 `_boardSprite`/`_boardAnimatorController`는 비움)
  - `Assets/Project333/Tests/EditMode/AssassinTests.cs` (+`.meta`), `CardDatabaseValidatorTests.cs`, `UnitRaceTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`: 살수 처치 후 생존 재은신, 은신 해제 상태에서 처치 시 재은신, 대상 생존/건물 파괴/망각/반격 사망 시 미발동 및 총합(71종 / 유닛 34종 / 카탈로그 67종 / 네이티브 유닛 32종 / 강화 가능 51종) 테스트 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/unit_races.md`: 카드 집계, 상세 명세, 특수효과(`은신: 살수`) 및 종족 목록 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_assassin.xml`): `AssassinTests`, `CardDatabaseValidatorTests`, `UnitRaceTests`, `OwnedCardsUpgradeTableDataTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests` **284/284 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**.
  - 미검증: `Assets/Unit/Assassin/` 보드 스프라이트 슬라이싱/`Assassin.controller` 생성 후 연결, Play Mode/실기기 전투 확인 및 서버 배포. (예약 해제.)

## 2026-11-21 — 신규 유닛 카드 `화산파 장로`(`HuashanElder`) 추가 (AG-20261121-01)

- **요청**: 무림 언커먼 유닛 `화산파 장로`(`HuashanElder`, 기 5, 인간, 40/40, 물방/마방 0/0, 근거리/물리, 이동 가능, `관통`·`속공`, 효과 없음, Lv.3/6/9/13 ATK +1 및 나머지 HP +1, 드래프트·보상 On) 추가.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `HuashanElder` 유닛 정의 추가(`specialEffectText: "관통\n속공"`, `hasPiercing: true`, `hasRush: true`, `races: ["Human"]`, 전체 70종).
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/HuashanElder.asset` (+`.meta`), `StarterTenCardCatalog.asset`: `UnitCardDefinitionAsset` 생성(`_hasPiercing: 1`, `_canAttackOnSummon: 1`) 및 카탈로그 등록(64 → 65). (카드 아트 `CardArtwork/HuashanElder.png` 및 보드 스프라이트·Animator 미등록으로 `_boardSprite`/`_boardAnimatorController`는 비움)
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `ValidateHuashanElder` 검증 추가.
  - `Assets/Project333/Tests/EditMode/CardDatabaseValidatorTests.cs`, `UnitRaceTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `CardUpgradeRulesTests.cs`, `ExplosiveReactiveArmourRegistrationTests.cs`: `HuashanElder` 메타데이터·강화·종족(`Human`) 및 총합(70종 / 유닛 33종 / 네이티브 카탈로그 65종 / 네이티브 유닛 31종 / 강화 가능 50종) 테스트 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/unit_races.md`: 카드 집계, 상세 명세, 특수효과(`관통`·`속공`) 및 종족 목록 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_huashanelder.xml`): `CardDatabaseValidatorTests`, `UnitRaceTests`, `OwnedCardsUpgradeTableDataTests`, `CardUpgradeRulesTests`, `ExplosiveReactiveArmourRegistrationTests`, `OwnedCardsPresentationTests` **277/277 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**.
  - 미검증: 카드 아트(`CardArtwork/HuashanElder.png`)·보드 스프라이트/Animator 연결 및 Play Mode/실기기 전투·서버 배포. (예약 해제.)

## 2026-11-20 — 화산파1대제자 공격 검기 연출 (CC-20261120-05)

- **요청**: 화산파1대제자가 공격하면 하얀 검기 VFX가 날아감. 관통이라 전열을 공격하면 후열 타일까지 날아가 사라지고, 후열을 공격하면 비행 거리가 짧음.
- **수정**:
  - 자산: `TempBuild/SwordQiVfx`의 시트를 `Resources/Project333/Units/Huashan_1st_Disciple/SwordQi/` `Launch`(3)·`Fly`(4)·`Hit`(4).png로 복사, 512 셀 Multiple Sprite `.meta`(Point, 무압축) 생성.
  - 코드: `HuashanSwordQiPresentationAssets.cs`, `HuashanSwordQi.cs`(+`.meta`) 신규. `BattleBootstrapper`: 일반 근접 분기에서 대상 앞 도착 후 공격 시 검기 발사, 대상 열의 전열→후열 축으로 비행. 전열 대상은 후열 타일(비어 있어도)까지, 후열 대상은 대상에서 끝나고 끝점에서 `Hit` 재생. 피해 팝업은 검기가 대상에 닿는 시점(발생 3컷 + 대상까지 비행). 취소/세대 처리, 공격 연출 길이 추정 반영.
  - 테스트: `HuashanSwordQiPresentationTests.cs`(+`.meta`).
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `swordqi_editmode.xml`) `HuashanSwordQiPresentationTests`·`ManaCannonCombatPresentationTests` 11/11 PASS(컴파일 오류 없음). 미검증: Play Mode 실제 전투 화면, 실기기.
- **참고**: 관통 대상(후열) 피해 숫자도 전열 명중 시점에 함께 표시됨(공용 팝업 큐). 카드의 보드 스프라이트·Animator가 아직 없어 공격 모션 없이 검기만 나감. (예약 해제.)

## 2026-11-20 — 신규 유닛 카드 `화산파1대제자`(`Huashan_1st_Disciple`) 추가 (CC-20261120-04)

- **요청**: 무림 커먼 유닛, 기 2, ATK 20 / HP 20 / 방어 0/0, 근거리·물리·이동 가능, 종족 인간, 특수효과 관통, 카드 효과 없음. 강화 가능(Lv.3/6/9/13 ATK+1, 그 외 HP+1 = 표준 스케줄), 드래프트 On·보상 On.
- **수정**: `cards.json`(69종), `Cards/Huashan_1st_Disciple.asset`(+`.meta`, 소림 장로 템플릿), `StarterTenCardCatalog`(64종), 사용자 제공 `CardArtwork/Huashan_1st_Disciple.png`에 Sprite import `.meta` 생성, `CardDatabaseValidator.ValidateHuashanFirstDisciple`. 강화는 기본 유닛 스케줄이라 `CardLevelStatRules` 변경 없음(Lv.13 24/29). 테스트: `CardDatabaseValidatorTests`, `UnitRaceTests`(유닛 32·에셋 30), `OwnedCardsUpgradeTableDataTests`(69/64, 강화 가능 49), `CardUpgradeRulesTests` 목록 추가. 문서: `card_catalog.md`, `card_details.md`, `unit_races.md`.
- **미연결**: 보드 스프라이트·Animator 없음(`_boardSprite`/`_boardAnimatorController` 비움). 시안 `Tools/Art/PixelStyle/Characters/HuashanDisciple/` 확정 후 연결 필요.
- **검증**:
  - `Project333.PvpServer` Release 빌드 0 오류.
  - 격리 Unity EditMode(`C:\After333Validation`, `huashan_editmode*.xml`): `CardDatabaseValidatorTests`·`UnitRaceTests`·`OwnedCardsUpgradeTableDataTests`·`CardDefinitionAssetTests`·`OwnedCardsPresentationTests` 통과(`UnitRaceTests` 재실행 44/44). 기존부터 실패하던 낡은 기대값: `CardUpgradeRulesTests.IsCardUpgradeable_CurrentCardsJson_MatchesLockedPolicy`(GreenDragon·Sangun·ShaolinElder·Phoenix 누락), `ExplosiveReactiveArmourRegistrationTests` 3건(카드 수 53/63·아트 크기 1254). 이번 변경 무관. → 사용자 요청으로 후속 수정: `CardUpgradeRulesTests` 강화 가능 목록에 GreenDragon·Sangun·ShaolinElder·Phoenix, 강화 불가 목록에 AcupointSeal·Flashbang·JarOfGreed·KillingStar 추가; `ExplosiveReactiveArmourRegistrationTests` 카드 수 69/64, 사용자 교체 아트 1086×1448 기준(모서리 투명 검사 제거). 재실행 `stale_fix_editmode2.xml` **95/95 PASS**. 이어서 `OccupantStatusTooltipCatalogTests` 낙진 4건도 수정: 인계 문서의 10-26 확정 문구를 따라 코드는 유지하고 테스트 기대값을 `낙진: 양쪽 턴 시작마다 10의 고정 피해를 입는다.`(`FalloutTitle` 상수)로 갱신. 재실행 `fallout_fix_editmode.xml`(+`KillingStarTests`) **28/28 PASS**.
  - 미검증: Play Mode/실기기, 서버 배포. (예약 해제.)

## 2026-11-20 — 신규 마법 카드 `천살성`(`KillingStar`) 추가 (CC-20261120-03)

- **요청**: 무림 언커먼 마법 `천살성`(기 4, 강화 불가, 드래프트 On·보상 Off). 버서커 없는 아군·상대 유닛/마스터 하나에 버서커 부여, 기준 HP는 최대 HP가 아닌 **부여 당시 현재 HP**. 기본·부여 버서커 보유 대상 불가, 중첩 불가. 카드와 부여 유닛 롱프레스 툴팁에 `버서커` 표시.
- **수정**:
  - `OccupantState.cs`: `HasInnateBerserker`·`GrantedBerserkerBaselineHp`·`BerserkerAttackBonus` 추가, `HasBerserker`는 기본∨부여. 공격력 = 기본 ATK + `max(0, 기준 HP - 현재 HP)`(기본 버서커는 기준=MaxHp). `GrantBerserker()`/`RestoreGrantedBerserker()`. 망각·불사조·마왕 부활 시 부여 버서커 제거.
  - `KillingStarRules.cs`(+`.meta`), `SpellService`(`CastKillingStar`), `SpellCardUseRules`, `BattlePlayerInputController`(대상 강조), `AiActionGenerator`(AI 자기 유닛 대상), `OccupantSpecialEffectTooltipCatalog`/`OccupantStatusTooltipCatalog`(부여 기준 HP 문구·`버서커: 공격력 +N`), `CardDatabaseValidator`.
  - 직렬화: `BattleStateViewDto/Factory/Projector`, `AiBattleStateCopy` 키, 서버 `BattleSession` 스냅샷(`GrantedBerserkerBaselineHp`, 기본값 0으로 구 스냅샷 호환)·시전 이벤트 대상 RuntimeId·전투 로그 대상.
  - 데이터: `cards.json`(68종), `Cards/KillingStar.asset`(+`.meta`), `StarterTenCardCatalog`(63종), 사용자 제공 `CardArtwork/KillingStar.png`에 점혈과 같은 Sprite import `.meta` 생성.
  - 테스트: `KillingStarTests.cs` 신규, `CardDatabaseValidatorTests`, `OwnedCardsUpgradeTableDataTests`(68/63, 강화 불가 마법 20). 문서: `card_catalog.md`, `card_details.md`, `special_effects.md`, `battle_rules.md`.
- **결정**: 망각 시 부여 버서커 제거(사용자 확정 2026-11-20). 구현 선택: 불사조/마왕 부활 시 초기화, 기준 HP 이상 회복 시 증가량 0, AI는 자기 유닛에만 사용.
- **검증**:
  - `Project333.PvpServer` Release 빌드 0 오류, `Project333.AiChecks` 빌드 0 오류 및 `--stun-freeze-only` PASS.
  - 격리 Unity EditMode(`C:\After333Validation`, `killingstar_editmode.xml`): 관련 11개 클래스 346건 중 341 PASS. 실패 5건 = 기존 낙진 문구 불일치 4건(HEAD `52d1038`부터 코드 `낙진: …` vs 테스트 `낙진`, 이번 변경 무관) + 강화 불가 마법 수 19→20(수정). 재실행 `killingstar_editmode2.xml`: `KillingStarTests`·`OwnedCardsUpgradeTableDataTests` **37/37 PASS**.
  - 미검증: Play Mode/실기기 전투, 서버 배포, 시전 VFX(별도 연출 없음). (예약 해제.)

## 2026-11-20 — 하얀 검기 VFX (CC-20261120-04)

- **요청**: 검을 휘두르면 날아가는 하얀 검기 VFX.
- **수정**: `Tools/Art/PixelStyle/Vfx/SwordQi/sword_qi_vfx.py` → `TempBuild/SwordQiVfx/` `Launch.png`(3컷, 생겨남)·`Fly.png`(4컷 반복, 이동은 연출 코드 담당)·`Hit.png`(4컷, 갈라져 흩어짐), 미리보기 `_preview.png/.gif`. 12px 아트 픽셀(화산파 유닛과 동일), 셀 중심 (256,256), 오른쪽으로 볼록한 초승달, 외곽선 없음, 흰색 본체 + `#c7cfdd`/`#92a1b9` 잔상·바람 줄기, 알파 0/255.
- **검증**: 시각 확인만. `Assets/`·연출 코드 변경 없음. 다음: 사용자 검토 → 적용 카드·투사체 연출 연결 범위 확정.

## 2026-11-21 — 화산파 장로 공격 검기 연출 (CC-20261121-02)

- **요청**: 화산파 장로(`HuashanElder`, 근접·관통·속공)도 공격 시 화산파1대제자와 같은 하얀 검기. 전열 공격은 후열 타일까지, 후열 공격은 짧게.
- **수정**: `HuashanSwordQiPresentationAssets`에 `ElderCardId`·`IsSwordQiAttacker()` 추가, `BattleBootstrapper`의 검기 판정 2곳(연출 분기·연출 길이 추정)을 이 함수로 교체. 비행 규칙·자산은 CC-20261120-05와 공유. 테스트 `HuashanSwordQiPresentationTests`에 두 카드 판정 추가.
- **검증**: 격리 Unity EditMode(`swordqi_elder_editmode.xml`) `HuashanSwordQiPresentationTests`·`ManaCannonCombatPresentationTests` 11/11 PASS. 미검증: Play Mode 실제 전투. 장로 카드도 보드 스프라이트·Animator 미연결이라 공격 모션 없이 검기만 나감.

## 2026-11-21 — 화산파 장로 애니메이션 시트 (CC-20261121-01)

- **요청**: 사용자가 몇 픽셀 손본 `TempBuild/HuashanPixel/HuashanElder_Concept.png`를 기반으로 애니메이션 스프라이트 제작.
- **수정**: `Tools/Art/PixelStyle/Characters/HuashanElder/build_animations.py` → `TempBuild/HuashanPixel/elder_anim/` Idle2·Run4·Attack4·BeAttacked2·Death5(+`_preview.png`). 사용자가 손본 1대제자 시트(`anim/`) 각 컷에 장로 변경을 적용: 1대제자 검을 지우고 시안의 장로 검(픽셀 그대로)을 금 코등이 위치에 맞춰 붙임, 찌르기 컷은 검을 시계 방향 90도 돌려 주먹 자리에, Death 2는 눕힌 검을 몸 뒤에 둠. 머리는 눈 위치 기준 규칙(회색 머리·흰자 제거·눈썹·턱수염, 눈 감은 컷 포함). 시안에서 사용자가 고친 18픽셀(가슴 매화)은 밑바탕 칸이 같은 컷에만 옮김. 1대제자의 공격 검기 그림(Attack 2)은 그대로 둠. BeAttacked = Idle 첫 컷 빨강 실루엣 2컷, Death 3–4 = Death 2 흰 실루엣(1대제자 시트 방식).
- **검증**: Idle 첫 컷 = 사용자 시안과 픽셀 단위 일치(스크립트 assert), 알파 0/255, 하단 여백 16px 유지, 시각 확인. Run 3은 좁은 머리라 검을 1칸 왼쪽으로(앞 눈이 가려지지 않게). `Assets/` 반영·.anim/Controller·카드 연결 안 함. 다음: 사용자 검토.

## 2026-11-20 — 화산파 장로 시안 (CC-20261120-03)

- **요청**: 사용자가 수정한 화산파 1대제자 시트(`TempBuild/HuashanPixel/anim/`, 하단 여백 16px·공격 검기 추가)를 베이스로 장로 이미지 제작. 회색 머리, 하얀 턱수염, 작은 매화가 새겨진 검.
- **수정**: `Tools/Art/PixelStyle/Characters/HuashanElder/build_concept.py` → `TempBuild/HuashanPixel/HuashanElder_Concept.png`, `compare_elder.png`. 12px/아트 px, 약 20×22 아트 px(제자 대비 약 1.25배), 2칸 폭 검신에 9×9 매화를 2px 점으로 새김, 가슴 매화는 제자와 같은 28px.
- **검증**: 시각 비교만(12px 격자라 `check` 미적용). `Assets/` 변경 없음. 다음: 사용자 검토 → 애니메이션.
- **v2(사용자 요청)**: 크기는 사용자가 조정하므로 1대제자와 같은 크기로 다시 제작(`build_concept.py`가 1대제자 Idle 첫 컷을 칸 단위로 수정). 회색 머리·상투, 옅은 흰 눈썹, 흰자 없는 가는 눈, 흰 콧수염·턱수염. 검은 흰 광택 검신 + 붉은 보석 금 코등이 + 매화를 새긴 금 폼멜(손잡이 끝)로 교체.
- **v3(사용자 검, 2026-11-21)**: 사용자가 그린 검 `HuashanElder/ElderSword.png`(6×16칸, 흰·은 검신, 매화를 새긴 주황·금 코등이, 살색 주먹, 비취색 폼멜)로 교체. `build_concept.py`가 칸 가운데 색을 읽어 12px 칸으로 옮기고, 코등이 매화는 원본 2px 점(18×18) 그대로 붙임. 주먹 행 12–13·몸 왼쪽 외곽선 열 4에 맞춤, 가로 코등이는 몸 앞(열 5)까지 겹침. 알파 0/255 확인. 사용자 검토 대기 → 애니메이션.

## 2026-11-20 — 화산파 1대제자 시안 (CC-20261120-02)

- **요청**: 소림 1대제자 스프라이트를 기준으로 화산파 1대제자 이미지 먼저 제작(검정 무복·심장 부분 빨간 매화·무난한 검). 승인 후 애니메이션 제작 예정.
- **수정**: `Tools/Art/PixelStyle/Characters/HuashanDisciple/HuashanDisciple_Concept.txt`(문자 격자 명세, 17×18 아트 px), 출력 `TempBuild/HuashanPixel/HuashanDisciple_Concept.png`(512×512)·`compare_vs_shaolin.png`.
- **검증**: `check` PASS(12색). `Assets/` 변경 없음. 다음: 사용자 검토 → Idle/Run/Attack/BeAttacked/Death 시트.
- **추가**: 매화 문양 단독 시안(`plum_blossom.py` → `PlumBlossom.png`, 13/9/5px). 큰 매화를 넣은 v2(`build_concept_bigplum.py` → `HuashanDisciple_Concept_v2.txt/.png`, 23×27 아트 px, 상체 확대) `check` PASS. 이후 사용자 결정: 문파 유닛은 소림 1대제자의 1.5배 비율(소림 제자·장로는 사용자가 1.5배로 직접 키움) → v3(`build_concept_v3.py`, 24×30 아트 px, 큰 매화) `check` PASS, 사용자 검토 대기. 결정은 `pixel_art_style_guide.md` 제작 기록에 남김. 정정: 사용자가 소림 PNG를 픽셀 크기 1.5배(아트 1px=12px)로 바꿈 → v4(`build_concept_v4.py`, 12px 격자, 중간 매화 7×6) 사용자 검토 대기. 이후 사용자가 매화를 28×28px(`PlumBlossom_28.png`)로 직접 줄임 → v5(`build_concept_v5.py`, 소림과 같은 몸통, 매화 그대로 부착) 사용자 검토 대기. v5 승인 후 애니메이션: `build_animations.py`가 소림 1대제자 각 프레임(12px 격자)을 읽어 같은 컷 수·바닥 정렬로 변환 → `TempBuild/HuashanPixel/anim/` Idle2/Run4/Attack4/BeAttacked2(빨강 실루엣)/Death5(마지막 2컷 흰 실루엣). 사용자 요청으로 검을 소림 장로 막대기처럼 화면 왼쪽 손(뒷손)에 쥐도록 수정(오른손은 소림 원본 유지). 공격 찌르기 컷(Attack 2–3)·사망 쓰러짐 컷(Death 1–2)은 팔·자세에 가려 매화 생략. `Assets/` 반영·.anim/Controller·카드 연결은 아직 안 함. 참고: `ShaolinElder/Idle.png`가 1536×768(768 셀)이라 512×512 셀 규격과 다름.

## 2026-11-20 — 유료 에셋 그래픽 기준 재확인 (CC-20261120-01)

- **요청**: 앞으로 만드는 애니메이션 스프라이트를 유료 에셋(고블린·오크·흡혈귀·골렘·마나 대포 참고 이미지) 느낌에 맞추고, 셀은 항상 512×512로 하되 보통 256×256 이하로 그린다.
- **수정**: `docs/pixel_art_style_guide.md` — 프레임 크기 규칙 추가, `Golem`(약 14.6배·8색)을 같은 팩 다른 배율 그룹에 추가, `ManaCannon`은 고해상도(15만 색·반투명)라 기준에서 제외. 사용자 확정: 건물도 8배 굵은 도트 기준.
- **검증**: `after333_pixel_style.py check`로 Goblin/Vampire/OrcChieftian/Golem/ManaCannon 측정. 문서만 변경, 자산 변경 없음. (예약 해제.)

## 2026-11-20 — 3에이전트(Codex·Antigravity·Claude Code) 협업 문서 정비 및 기준 HEAD 정정 (AG-20261120-02)

- **요청**: Claude Code 합류에 맞춰 `CLAUDE.md` 포인터 추가, 3에이전트 협업 규칙 동기화, 오래된 기준 커밋 표기(`41641a3` → `85ab1ec`) 정정.
- **수정**:
  - `CLAUDE.md`: `@AGENTS.md` 참조 포인터, `CC-YYYYMMDD-NN` 예약 형식, Windows 네이티브 Claude Code 실행 메모 추가(규칙 원문은 `AGENTS.md` 한 벌만 유지).
  - `AGENTS.md`: 머리말 및 7절을 `Codex · Antigravity · Claude Code` 3인 협업 기준으로 갱신(`AG-`/`CDX-`/`CC-YYYYMMDD-NN` 접두사, `CLAUDE.md` 충돌 지점 포함, UTF-8 24,000 bytes 이하 유지).
  - `docs/agent_collaboration.md`: 3인 협업·worktree 예시·`CLAUDE.md` 포인터·Windows 네이티브 실행 안내 및 `2026-11-20 최신 기준` 절 추가(10-26·10-24 역사 기록 보존).
  - `PROGRESS.md`, `docs/antigravity_handoff.md`: 머리말·처음 읽는 순서의 기준 커밋을 실제 `HEAD` `85ab1ec`(2026-11-08 `캡스톤디자인전시회.ver`)으로 정정.
- **검증**: `AGENTS.md` UTF-8 바이트 크기 24,000 bytes 이하 및 수정 문서 대상 `git diff --check` 0 경고 확인. 코드·씬·자산·서버 변경 없음. (예약 해제.)

## 2026-11-20 — 신규 유닛 카드 `불사조`(`Phoenix`) 추가 (AG-20261120-01)

- **요청**: 중립 레어 유닛 `불사조`(`Phoenix`, 골드 6, 야수, 30/20, 근거리/마법, 물방/마방 0/0, 이동 가능, `비행`, Lv.3/6/9/13 ATK +1 및 나머지 HP +1, 드래프트·보상 On, `1턴에 1번, 사망 시 부활한다.`) 추가.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/PhoenixRules.cs` (+`.meta`), `OccupantState.cs`: `LastPhoenixRevivalTurnNumber` 및 `TryTriggerPhoenixRevival(int turnNumber)` 구현 — 1턴에 1회 사망 시 제자리에서 기본+강화 반영 능력치(`OriginalAttack`/`OriginalMaxHp`/`OriginalPhysicalDefense`/`OriginalMagicDefense`)로 부활하고 임시 버프·상태이상(스턴·빙결·낙진·환술·무적 등)을 초기화. `EffectsSuppressed`(망각·방전·봉인) 상태거나 같은 턴에 이미 부활한 경우 부활 불가.
  - `Assets/Project333/Runtime/Application/Services/OccupantDestructionService.cs`, `AiBattleStateCopy.cs`: 사망/파괴 처리(`ResolveDefeatedOccupants`, `DestroyOccupant`, `DestroyUnsealedSummons`)에 불사조 부활 연결 및 AI 탐색 상태 키 반영.
  - `Assets/Project333/Runtime/Application/Online/BattleStateViewDto.cs`, `BattleStateViewFactory.cs`, `BattleStateViewProjector.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`: `LastPhoenixRevivalTurnNumber` 온라인 뷰/스냅샷 직렬화·복원 추가.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `CardDatabaseValidator.cs`, `StarterTen/Cards/Phoenix.asset` (+`.meta`), `StarterTenCardCatalog.asset`: `Phoenix` 정의·에셋·카탈로그(61 → 62)·검증 규칙 추가. (`Assets/Unit/Phoenix/`에 아직 `.controller`가 없어 `_boardSprite`/`_boardAnimatorController`는 추후 연결 가능하도록 미지정 상태 유지)
  - `Assets/Project333/Tests/EditMode/PhoenixTests.cs` (+`.meta`), `CardDatabaseValidatorTests.cs`, `UnitRaceTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`: Lv.5(31/24) 버프 후 부활 초기화, 같은 턴 2회 사망, 다음 턴 재부활, 망각 시 부활 불가, 파괴 효과·뷰/AI 복사 보존 및 총합(67종 / 유닛 31종 / 네이티브 62종) 검증 추가.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/unit_races.md`: 카드 집계, 상세 명세, 종족 목록 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_phoenix.xml`): `PhoenixTests`, `CardDatabaseValidatorTests`, `UnitRaceTests`, `OwnedCardsUpgradeTableDataTests`, `OwnedCardsPresentationTests` **185/185 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**.
  - 미검증: Play Mode / 실기기 전투 확인 및 `Assets/Unit/Phoenix/` 스프라이트 슬라이싱/`Phoenix.controller` 생성 후 보드 애니메이션 연결. (예약 해제.)

## 2026-11-19 — 신규 유닛 카드 `소림 장로`(`ShaolinElder`) 추가 (AG-20261119-06)

- **요청**: 무림 언커먼 유닛 `소림 장로`(`ShaolinElder`, 기 6, 인간, 20/50, 근거리/물리, 물방/마방 15/15, 이동 가능, `불굴`, Lv.3/6/9/13 ATK +1 및 나머지 HP +1, 드래프트·보상 On) 추가 및 기존 `CardArtwork/ShaolinElder.png`, `Assets/Unit/ShaolinElder/ShaolinElder.controller` 연결.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `ShaolinElder` 유닛 정의 추가 (`specialEffectText: "Endure"`, `hasEndure: true`, `races: ["Human"]`).
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/ShaolinElder.asset` (+`.meta`), `StarterTenCardCatalog.asset`: `UnitCardDefinitionAsset` 생성 및 `Idle_0` 스프라이트/`ShaolinElder.controller` 연결, 카탈로그 등록(60 → 61).
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `ValidateShaolinElder` 검증 추가.
  - `Assets/Project333/Tests/EditMode/CardDatabaseValidatorTests.cs`, `UnitRaceTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`: `ShaolinElder` 정의·종족(`Human`)·강화·총합(66종 / 유닛 30종 / 네이티브 61종) 테스트 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/unit_races.md`: 카드 집계, 상세 명세, 종족 목록 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드 **0 오류** 및 `Project333.AiChecks.csproj` Release 빌드 **0 오류** (참고: `AiChecks` 전체 실행 중 `TimedBombChecks`에서 기존 실패 발생).
  - 격리 Unity EditMode(`C:\After333Validation`, `editmode_shaolinelder.xml`): `CardDatabaseValidatorTests`, `UnitRaceTests`, `OwnedCardsUpgradeTableDataTests`, `OwnedCardsPresentationTests` **179/179 PASS** (`failed=0, skipped=0`, ExitCode 0).
  - `git diff --check` 수정 파일 대상 **0 경고**.
  - 미검증: Play Mode / 실기기 전투에서 `ShaolinElder.controller` 실제 보드 애니메이션 재생 확인 필요. (예약 해제.)

## 2026-11-19 — `점혈`(`AcupointSeal`) 효과 문구 및 특수효과 툴팁 `기절 → 스턴` 정정 (AG-20261119-05)

- **요청**: `점혈` 효과의 `'기절'` 및 롱프레스 창 특수효과 툴팁 제목을 `'스턴'`으로 정정.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/AcupointSealRules.cs`, `cards.json`, `AcupointSeal.asset`: `effectText` / `EffectDescription`을 `"선택한 유닛 또는 마스터에게 2턴동안 스턴 부여"`로 정정.
  - `Assets/Project333/Runtime/Presentation/Battle/OccupantSpecialEffectTooltipCatalog.cs`, `Tests/EditMode/OccupantSpecialEffectTooltipCatalogTests.cs`: `AcupointSeal` 롱프레스 툴팁 제목 `"기절" → "스턴"` 정정.
  - `docs/card_catalog.md`, `docs/card_details.md`, `docs/special_effects.md`, `docs/card_authoring_checklist.md`: `점혈` 효과·툴팁 표기 `"기절" → "스턴"` 동기화.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드 **0 오류** 및 `Project333.AiChecks.dll --stun-freeze-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `acupoint_stun_wording_editmode.xml`): `CardDatabaseValidatorTests`, `OccupantSpecialEffectTooltipCatalogTests`, `StunFreezeStatusEffectTests` **157/157 PASS** (ExitCode 0). (예약 해제.)

## 2026-11-19 — `섬광탄`(`Flashbang`) 상대 전장 중앙 VFX 재생 구현 (AG-20261119-04)

- **요청**: `섬광탄` 카드 사용 시 상대 전장 중앙에 첨부한 섬광탄 VFX 애니메이션(6프레임) 재생.
- **수정**:
  - `Assets/Project333/Resources/Project333/Presentation/Flashbang/FlashbangSheet.png` (+`.meta`): 첨부 이미지(1024×170, 투명 배경, 6프레임)를 `Resources` 경로에 등록.
  - `Assets/Project333/Runtime/Presentation/Battle/FlashbangVfx.cs` (+`.meta`) & `SangunClawSlashVfx.cs`: `SangunClawSlashVfx.GetFrames(path, frameCount)`를 재사용해 6프레임(`10fps`, `0.6초`) 섬광탄 VFX를 상대 전장(`AITileViews` 또는 `PlayerTileViews`) 중앙에 재생.
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: 로컬 플레이어 시전, 로컬 AI 시전, 온라인 `SpellCast` 연출(`ResolveDamageSpellEffectId`, `GetSpellEffectDuration`, `PlayImpactAnimationSequence`) 및 초기화 `Cancel()`에 `FlashbangVfx` 연결.
  - `Assets/Project333/Tests/EditMode/StunFreezeStatusEffectTests.cs`: `FlashbangVfx.ImpactFrames` 6프레임 로드 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `flashbang_vfx_editmode.xml`): `StunFreezeStatusEffectTests`, `CardDatabaseValidatorTests` **134/134 PASS** (ExitCode 0).
  - 미검증: Play Mode / 실기기 전투에서 실제 시각 크기·위치 확인은 Unity 실행 및 클라이언트 재빌드 후 확인 필요. (예약 해제.)

## 2026-11-19 — 신규 마법 카드 `섬광탄`(`Flashbang`) 추가 (AG-20261119-03)

- **요청**: 과학 문명 커먼 마법 `섬광탄`(`Flashbang`, 전력 1, 상대 전장 전체 은신 해제 및 턴 종료 시까지 스턴 부여, 강화 불가, 드래프트 On·보상 Off, 롱프레스 특수효과 툴팁 `은신`·`스턴`) 추가.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/FlashbangRules.cs` (+`.meta`), `Assets/Project333/Runtime/Application/Services/SpellService.cs`: `flashbang`(`StunTurnEnds = 1`, `PowerCost = 1`) 규칙 및 `CastFlashbang` 구현(상대 전장의 비봉인 생존 유닛·건물·마스터 전체에 `RevealHiding()` 후 `ApplyStun(1)` 적용, 중첩 불가).
  - `Assets/Project333/Runtime/Presentation/Battle/BattlePlayerInputController.cs`, `BattleBootstrapper.cs`: 핸드 선택 시 상대 전장 전체 `SpellTarget` 강조 및 위로 드래그/상대 전장 타일 시전 모두 지원.
  - `Assets/Project333/Runtime/Presentation/Battle/OccupantSpecialEffectTooltipCatalog.cs`: `Flashbang` 롱프레스 미리보기 창에 `"은신"` 및 `"스턴"`(`"일반 공격·반격·액티브 발동 불가"`) 툴팁 표시.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `Assets/Project333/ScriptableObjects/StarterTen/Cards/Flashbang.asset` (+`.meta`), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`, `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`: 데이터·에셋·카탈로그(65종/네이티브 60종)·검증기·전투 로그 대상 미리보기 등록.
  - `Assets/Project333/Tests/EditMode/`: `StunFreezeStatusEffectTests.cs`, `OccupantSpecialEffectTooltipCatalogTests.cs`, `CardDatabaseValidatorTests.cs`, `OwnedCardsUpgradeTableDataTests.cs` 테스트 추가 및 수량 갱신.
  - `docs/card_catalog.md`, `docs/card_details.md`: 65종/네이티브 60종 반영 및 `섬광탄` 상세 항목 추가.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드 **0 오류** 및 `Project333.AiChecks.dll --stun-freeze-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `flashbang_editmode.xml`): `CardDatabaseValidatorTests`, `StunFreezeStatusEffectTests`, `OccupantSpecialEffectTooltipCatalogTests`, `OwnedCardsUpgradeTableDataTests` **185/185 PASS** (ExitCode 0). (예약 해제.)

## 2026-11-21 — 자원 슬롯머신 효과음 시안 제작 (AG-20261121-09)

- **요청**: 슬롯머신이 돌아갈 때 효과음과 당첨되었을 때 효과음 제작.
- **추가**: `Tools/Art/PixelStyle/Buildings/SlotMachine/generate_slot_machine_audio.py` (결정적 DSP, 44,100Hz 모노 PCM16 WAV).
  - 출력 `TempBuild/SlotMachineAudio/`:
    - `SlotMachineSpin.wav` (`0.720초`, peak `-4.50 dBFS`, 레버 당김 "철컥" + 3릴 기계식 회전음)
    - `SlotMachineSpin_Loop.wav` (`0.500초`, peak `-5.50 dBFS`, 6프레임@12fps와 일치하는 무이음새 루프 릴 회전음)
    - `SlotMachineJackpot.wav` (`0.880초`, peak `-3.80 dBFS`, 3릴 순차 고정 C5→E5→G5 + 아르페지오 차임 + 코인 짤랑거림)
- **검증**: 3개 WAV 모두 44.1kHz 모노 16-bit, 클리핑 0, DC 오프셋 ≤0.000013, 경계 무클릭(원샷 앞뒤 64샘플 0, 루프 경계차 0.00107) 확인 및 청음 점검 완료. `Assets/` 변경 없음(추후 게임 적용 시 `After333SoundEffects` 등록 필요). (예약 해제.)

## 2026-11-21 — 자원 슬롯머신(기/마나/전력) 유료 팩 스타일 애니메이션 시안 (AG-20261121-08)

- **요청**: 첨부한 기·마나·전력 3종 자원 이미지를 슬롯머신 화면 무늬로 사용하여, 평소 릴이 돌아가는 `Idle`과 각 자원 1종이 일렬로 배치되는 3종 당첨 애니메이션 제작.
- **추가**: `Tools/Art/PixelStyle/Buildings/SlotMachine/slot_machine.py`. 출력 `TempBuild/SlotMachinePixel/{Idle,Win_Qi,Win_Mana,Win_Power,BeAttacked,Death}.png`(512 셀, 6/6/6/6/2/5컷) + `_64` 원본 + `preview.png`.
- **검증**: `after333_pixel_style.py check` 6개 시트 모두 **PASS** (실패·경고 0건, ENDESGA 64 팔레트 23색, 8×8 균일 블록, 0/255 알파, 하단 여백 16px). `Assets/` 변경 없음. (예약 해제.)

## 2026-11-21 — 랜덤박스(마나/기/전력 +3) 유료 팩 스타일 스프라이트 시안 (AG-20261121-07)

- **요청**: 열리면 마나/기/전력 중 한 가지 자원을 3 얻는 랜덤박스 이미지 제작.
- **추가**: `Tools/Art/PixelStyle/Props/RandomBox/random_box.py`. 출력 `TempBuild/RandomBoxPixel/{RandomBox,Idle,Open,Open_Mana,Open_Qi,Open_Power}.png`(512 셀, 1/2/4/2/2/2컷) + `_64` 원본 + `preview.png`.
- **검증**: `after333_pixel_style.py check` 실패 0건(`RandomBox`·`Idle`·`Open_Mana`·`Open_Qi`·`Open_Power` PASS, `Open`은 빛줄기 반짝임으로 외곽선 80% 경고만 출력). `Assets/` 변경 없음. (예약 해제.)

## 2026-11-21 — 객잔(`Inn`) 드래프트·게임 보상 공개 및 네이티브/애니메이션 자산 연결 (AG-20261121-06)

- **요청**: `CardArtwork/Inn.png` 추가에 따라 객잔(`Inn`)을 덱 빌딩(드래프트)과 게임 보상에 등장하도록 변경.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `Inn`의 `includeInDraft: true`, `includeInRewards: true` 설정(강화 가능 건물이므로 `RewardCardEligibility`를 통해 런 보상 및 상점 카드팩 풀에 자동 포함).
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `ValidateInn`에서 드래프트·보상 활성(`true`) 검증으로 갱신.
  - `Assets/Building/Inn/`: 기존 PNG(`Idle.png` 4컷, `BeAttacked.png` 2컷, `Death.png` 2컷)의 `.meta` GUID를 보존한 채 512×512 Point 스프라이트 분할, `Idle.anim`(12fps 반복)·`BeAttacked.anim`·`Death.anim` 및 `Inn.controller`(`Idle`/`BeAttacked`/`Death`/`Drained`/`Run`) 생성.
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/Inn.asset` (+`.meta`) 생성(`BoardSprite = Idle_0`, `BoardAnimatorController = Inn.controller`) 및 `StarterTenCardCatalog.asset`에 1회 등록(총 66종).
  - `Assets/Project333/Tests/EditMode/InnTests.cs`, `CardDatabaseValidatorTests.cs`: 카드 아트(`CardArtwork/Inn`)·네이티브 자산·보드 Animator·카탈로그 등록 및 드래프트/보상 활성 검증 추가.
  - `docs/battle_rules.md`, `docs/card_catalog.md`, `docs/card_details.md`: 객잔 등장 상태 `On / On` 및 이미지 경로 반영.
- **검증**:
  - `Project333.PvpServer` Release 빌드 성공 (오류 0개).
  - 격리 Unity EditMode(`C:\After333Validation`, `inn_release_editmode.xml`): `InnTests`, `CardDatabaseValidatorTests`, `DraftSessionServiceTests`, `CardUpgradeRulesTests` **175/175 PASS** (`Exit=0`).
  - 미검증: 운영 서버 재배포 및 클라이언트 재빌드 후 실기기 드래프트·보상·전투 확인. (예약 해제.)

## 2026-11-21 — 객잔(`Inn`) 턴 시작 효과를 기 +1로 변경 (AG-20261121-05)

- **요청**: 객잔(`Inn`)의 턴 시작 자원 생산 효과를 골드 +1에서 기 +1로 수정.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `Inn`의 `effectText`를 `"내 턴 시작 시 기 +1"`로, `turnStartResourceGain`을 `{ "qi": 1 }`로 변경.
  - `Assets/Project333/Runtime/Domain/Cards/InnRules.cs`: `TurnStartGoldGain` → `TurnStartQiGain = 1`.
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `ValidateInn` 검증을 턴 시작 기 +1 및 `"기"` 문구 기준으로 갱신.
  - `Assets/Project333/Tests/EditMode/InnTests.cs`, `CardDatabaseValidatorTests.cs`: 기 +1 생산·억제·검증 테스트 갱신.
  - `docs/battle_rules.md`, `docs/card_catalog.md`, `docs/card_details.md`: 객잔 효과 표기·원본 JSON 블록 동기화.
- **검증**:
  - `Project333.PvpServer` Release 빌드 성공 (오류 0개).
  - 격리 Unity EditMode(`C:\After333Validation`, `inn_qi_editmode.xml`): `InnTests`, `CardDatabaseValidatorTests` **86/86 PASS** (`Exit=0`).
  - 미검증: 실서버 재배포·클라이언트 재빌드 후 온라인 전투 확인. (예약 해제.)

## 2026-11-21 — 마스터 공격·반격 시 하얀 검흔 VFX 재생 추가 (AG-20261121-04)

- **요청**: 마스터(`MasterState`, `CardId = "master"`)가 공격 및 반격할 때도 고정 크기 하얀 검흔 VFX가 재생되도록 추가.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/SangunClawSlashVfx.cs`: `using System;` 추가 및 `UsesWhiteDiagonalSlashVfx(string cardId)`에 `string.Equals(cardId, "master", StringComparison.OrdinalIgnoreCase)` 추가(`BattleBootstrapper.TryPlayClawSlashVfx`가 일반 공격·반격·`StartContactExchangeEffect` 모두 처리, `useFixedTileSize: true` 유지).
  - `Assets/Project333/Tests/EditMode/SangunTests.cs`: `"master"`, `"Master"` 대상 판정 테스트 추가.
- **검증**: 초기 실행에서 `using System;` 누락(`CS0103`) 발견 후 수정, 격리 Unity EditMode(`C:\After333Validation`, `master_slash_editmode2.xml`) 재실행에서 `SangunTests` **2/2 PASS** (`Exit=0`). 미검증: Play Mode/실기기 전투 시각 확인. (예약 해제.)

## 2026-11-21 — 청룡 대지 융기 VFX 재생 위치 버그 수정 (AG-20261121-03)

- **원인**: `GreenDragonEarthEruptionVfx.PlayEruption(TileTextView target)`가 Canvas 바깥 월드 원점(`0, 0, 0`)에 위치한 `TileTextView` 루트의 `target.transform.position`을 UI 오버레이 Canvas로 역변환(`_root.InverseTransformPoint`)해, 피격 소환물 위치가 아닌 엉뚱한 좌표에 재생되었음.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/GreenDragonEarthEruptionVfx.cs`:
    - 재생 좌표를 공통 피격 UI 기준점인 `target.GetVisualImpactWorldPosition()`으로 변경(`z = 0f`).
    - 고정 타일 크기도 `target.GetTileAnchorWorldPosition` 기준 Canvas 거리로 계산해 스케일러/부모 변환 차이를 방지.
    - `EnsureOverlay`에서 타일의 UI Canvas를 우선 참조하고 대상 타일의 루트 Canvas가 다르면 `_root`를 해당 Canvas에 재배치하도록 보강.
  - `Assets/Project333/Tests/EditMode/GreenDragonEarthEruptionVfxTests.cs`: `PlayEruption_PositionsAtVisualImpactAnchorWhenTileRootIsOutsideCanvas` 회귀 테스트 추가.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `green_dragon_vfx_editmode.xml`): `GreenDragonEarthEruptionVfxTests` **3/3 PASS** (`UnityExit=0`). 미검증: Play Mode/실기기 전투 시각 확인. (예약 해제.)

## 2026-11-21 — 근거리 유닛 7종 공격 시 하얀 검흔 VFX 고정 크기 재생 연결 (AG-20261121-02)

- **요청**: 고블린(`Goblin`), 스켈레톤(`Skeleton`), 오크 전사(`OrcWarrior`), 오크 광전사(`OrcBerserker`), 오크 족장(`OrcChieftain`), 소림 장로(`ShaolinElder`), 금광 채굴꾼(`GoldMiner`)이 소환물을 공격할 때 피격 소환물 위치에 하얀 검흔 VFX 재생. 피격 소환물 크기에 따라 VFX 크기를 조절하지 않음.
- **수정**:
  - `Assets/Project333/Resources/Project333/Presentation/Common/WhiteDiagonalSlashSheet.png` (+`.meta`): 6프레임(`3072×512`, Point/Mipmap off/Max 4096) 등록.
  - `Assets/Project333/Runtime/Presentation/Battle/SangunClawSlashVfx.cs`: `WhiteDiagonalSlashSheetResourcePath`, `WhiteDiagonalSlashDurationSeconds`(0.34초), `WhiteDiagonalSlashBaseSize`(110f), `UsesWhiteDiagonalSlashVfx(cardId)` 및 `useFixedTileSize` 옵션 추가(`target.GetTileAnchorWorldPosition` 기준 고정 타일 단위로 계산해 피격/공격 소환물 크기와 무관하게 일정 크기 유지).
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `TryPlayClawSlashVfx(...)`에 7종 근거리 유닛 분기(`useFixedTileSize: true`) 연결(일반 공격·반격·`StartContactExchangeEffect` 공통 적용).
  - `Assets/Project333/Tests/EditMode/SangunTests.cs`: `WhiteDiagonalSlashSheet` 6프레임 로드 및 7종 대상/비대상 판정 테스트 추가.
- **검증**: 격리 Unity EditMode(`C:\After333Validation`, `white_slash_editmode.xml`): `SangunTests` **2/2 PASS** (`UnityExit=0`). 미검증: Play Mode/실기기 전투 시각 확인(클라이언트 실행·재빌드 필요). (예약 해제.)

## 2026-11-21 — 대각선 하얀 검흔 VFX 픽셀 스프라이트 시안 (AG-20261121-01)

- **요청**: 검 없이 오른쪽 위에서 왼쪽 아래 대각선 궤적을 따라 하얀색 검흔이 생겼다가 사라지는 VFX 제작.
- **추가**: `Tools/Art/PixelStyle/Vfx/WhiteDiagonalSlash/white_diagonal_slash.py`. 출력 `TempBuild/WhiteDiagonalSlashVfx/WhiteDiagonalSlashSheet.png`(가로 6프레임 `3072×512`) + `_64` 원본 + `preview.png`.
- **검증**: `after333_pixel_style.py check --vfx` PASS (6프레임, ENDESGA 64 3색 `#ffffff`/`#c7cfdd`/`#92a1b9`, 8×8 균일 블록, 0/255 알파, 경계 미접촉). `Assets/` 변경 없음. (예약 해제.)

## 2026-11-19 — 양팔 저울 깃발 Idle 유료 팩 스타일 스프라이트 시안 (AG-20261119-05)

- **요청**: 첨부한 양팔 저울이 그려져 있는 깃발 Idle 모션 제작.
- **추가**: `Tools/Art/PixelStyle/Buildings/BalanceScaleBanner/balance_scale_banner.py`. 출력 `TempBuild/BalanceScaleBannerPixel/Idle.png`(512 셀, 2컷) + `_64` 원본 + `preview.png`.
- **검증**: `after333_pixel_style.py check` PASS (실패·경고 0건, ENDESGA 64 팔레트 19색, 8×8 균일 블록, 0/255 알파, 하단 여백 16px). `Assets/` 변경 없음. (예약 해제.)

## 2026-11-19 — 무림 술 호리병 큰 깃발 유료 팩 스타일 스프라이트 시안 (AG-20261119-04)

- **요청**: 큰 깃발에 무림 술 호리병이 그려져 있는 그림을 유료 팩 그림체로 제작.
- **추가**: `Tools/Art/PixelStyle/Buildings/MurimGourdBanner/murim_gourd_banner.py`. 출력 `TempBuild/MurimGourdBannerPixel/{Idle,BeAttacked,Death}.png`(512 셀, 2/2/5컷) + `_64` 원본 + `preview.png`.
- **검증**: `after333_pixel_style.py check` 3개 시트 모두 PASS (실패·경고 0건, 17–18색, 8×8 균일 블록, 0/255 알파, 하단 여백 16px). `Assets/` 변경 없음. (예약 해제.)

## 2026-11-19 — 섬광탄 폭발·번쩍임 VFX 픽셀 스프라이트 시안 (AG-20261119-03)

- **요청**: 첨부한 섬광탄 이미지를 사용해 섬광탄이 터져서 번쩍거리는 VFX 제작.
- **추가**: `Tools/Art/PixelStyle/Vfx/Flashbang/flashbang_vfx.py`, `after333_pixel_style.py check --vfx` 옵션(외곽선 없는 빛/에너지 VFX 및 중앙 배치 허용). 출력 `TempBuild/FlashbangVfx/FlashbangSheet.png`(가로 6프레임 `3072×512`) + `_64` 원본 + `preview.png`.
- **검증**: `after333_pixel_style.py check --vfx` PASS (6프레임, ENDESGA 64 팔레트 12색, 8×8 균일 블록, 0/255 알파, 경계 미접촉). `Assets/` 변경 없음. 사용자 검토 후 `Flashbang` 카드 연출 연결 여부를 확정하면 반영한다. (예약 해제.)

## 2026-11-19 — 카드 목록 및 상세 명세 문서 최신화 (AG-20261119-02)

- **요청**: 카드 목록 문서 업데이트.
- **수정**:
  - [docs/card_catalog.md](docs/card_catalog.md): `cards.json` 64종 및 `StarterTenCardCatalog.asset` 59종 기준으로 전체 현황 수량표(유닛 29·건물 7·마법 28, 무림 14, Common 25·Uncommon 14·Rare 13·Legendary 6, 드래프트 On 59/Off 5, 보상 On 45/실제 랜덤 보상 43, 강화 가능 46/불가 18) 및 특수효과 사용 현황(엘프 장궁수 `관통`→`속공`, `비행`에 청룡 추가, `유산`·`기절`·`빙결` 항목 추가) 동기화.
  - [docs/card_details.md](docs/card_details.md): 64종 전체 수량·찾아보기 색인(청룡·영물:산군·점혈 추가 및 마법 증폭진·마나쉴드·파이어월·플라즈마 쉴드 덱 빌딩 `On` 정정), 블루 드래곤(턴 종료 마주보는 열 빙결)·엘프 장궁수(`속공`·`hasRush: true`)·마법 증폭진(`includeInDraft: true`) 본문 및 JSON 블록 동기화, 누락되어 있던 62~64번 상세 절(`GreenDragon`, `Sangun`, `AcupointSeal`) 추가.
  - [docs/unit_races.md](docs/unit_races.md): 상단 요약의 JSON 유닛 수(27→29종) 및 네이티브 카탈로그 유닛 수(25→27종) 최신화.
  - [docs/special_effects.md](docs/special_effects.md): 64종 카드 및 현재 서비스/툴팁 코드 기준으로 공통 특수효과 18종 표(`관통`에서 엘프 장궁수 제거, `속공`에 엘프 장궁수 추가, `비행`에 청룡 추가), 상태이상 표 및 스턴·빙결 절(점혈 2턴 기절·`기절` 툴팁, 블루 드래곤 마주보는 열 2턴 빙결·`빙결` 툴팁), 4.3 카드 효과 비교표(블루 드래곤 빙결과 청룡 아군 회복 분리, 영물:산군 야수 오라, 점혈 추가), 6.2 데이터 필드 요약(유산·기절·빙결 반영) 최신화.
- **검증**: 64종 전체 `cards.json` 대비 `card_catalog.md` 행·능력치·드래프트/보상 여부 및 `card_details.md` 64개 JSON 블록 1:1 일치 스크립트 검증 통과, `git diff --check` 통과. (예약 해제.)

## 2026-11-19 — 독니 깨물기 VFX 픽셀 스프라이트 시안 (AG-20261119-01)

- **요청**: 독니로 깨무는 VFX를 유료 팩 픽셀 스타일 기준으로 제작.
- **추가**: `Tools/Art/PixelStyle/Vfx/PoisonFangBite/poison_fang_bite.py`. 출력 `TempBuild/PoisonFangBiteVfx/PoisonFangBiteSheet.png`(가로 6프레임 `3072×512`, 기존 `SangunClawSlashVfx` 호환 규격) + `_64` 원본 + `preview.png`.
- **검증**: `after333_pixel_style.py check` 실패 0건(6프레임, ENDESGA 64 팔레트 14색, 8×8 균일 블록, 0/255 알파, 셀 중심 `(32, 32)` 피격점 배치로 인한 하단 여백 경고 1건만 출력). `Assets/` 변경 없음. 사용자 검토 후 적용 대상 캐릭터·연출 연결 확정이 필요하다. (예약 해제.)

## 2026-11-18 — 현무 픽셀 스프라이트 시안 (AG-20261118-05)

- **요청**: '현무' 캐릭터를 유료 팩 그래픽 기준으로 제작. 카드·데이터 등록 요청은 없었다(`cards.json`에 현무 없음).
- **추가**: `Tools/Art/PixelStyle/Characters/Hyunmu/hyunmu_sprites.py`(불사조 생성기 공용 함수 재사용). 출력 `TempBuild/HyunmuPixel/{Idle,Run,Attack,BeAttacked,Death}.png`(512 셀, 2/4/4/2/5컷) + `_64` 원본 + `preview.png`.
- **검증**: `check` 실패 0건. Death는 흰 섬광 컷 때문에 외곽선 83% 경고만 나오며, 유료 팩 사망 방식과 같다. 모든 컷의 하단 여백은 16px다. `Assets/` 변경 없음. 사용자 검토 후 카드 등록·Animator 연결·종족/강화 확정이 필요하다. (예약 해제.)

## 2026-11-18 — 불사조 픽셀 스프라이트 시안 (AG-20261118-04)

- **요청**: 불사조 캐릭터를 유료 팩 그래픽 기준으로 제작. 카드·데이터 등록 요청은 없었다(`cards.json`에 불사조 없음).
- **추가**: `Tools/Art/PixelStyle/Characters/Phoenix/phoenix_sprites.py`(절차적 생성), `preview.py`. 출력 `TempBuild/PhoenixPixel/{Idle,Run,Attack,BeAttacked,Death}.png`(512 셀, 2/4/4/2/5컷) + `_64` 원본 + `preview.png`. `after333_pixel_style.py check`에 하단 여백 경고를 추가했다(유료 원본도 0px라 실패 대신 경고).
- **검증**: 5개 시트 모두 `check` 실패 0건(비행 유닛이라 Idle·Run은 하단 여백이 크다는 경고만 나옴). 프레임별 하단 여백 ≥3 아트px, 상·좌·우 경계 미접촉. `Assets/`·카드·컨트롤러 변경 없음. 사용자 검토 후 카드 등록·Animator 연결·종족/강화 확정이 필요하다. (예약 해제.)

## 2026-11-18 — 신규 스프라이트 픽셀 아트 스타일 기준·검사 도구 (AG-20261118-03)

- **결정**: 새로 만드는 유닛·건물·애니메이션 스프라이트는 구매한 유료 팩 그래픽을 따른다(원본 64×64·최근접 8배→512, ENDESGA 64, 검정 1px 외곽선, 0/255 알파, 일반 유닛 키 16–19px, Idle2/Run4/Attack4/BeAttacked2/Death5).
- **추가**: [docs/pixel_art_style_guide.md](docs/pixel_art_style_guide.md), `Tools/Art/PixelStyle/after333_pixel_style.py`(`check`/`render`/`normalize`), 예시 `Tools/Art/PixelStyle/Samples/MurimSwordsman_Idle.txt`. AGENTS 문서표·`unit_animation_authoring.md`에 링크했다. `Assets/` 변경은 없다.
- **검증**: 유료 표준 7종 Idle `check` PASS. 기존 AI 생성 Cerberus·Gwangma·RedDragon은 FAIL(반투명·수천 색 이상·8px 격자 불일치). `normalize` 시험 출력은 규격 PASS지만 얼룩이 생겨 직접 정리가 필요하다. 직접 작성한 예시는 PASS이고 고블린과 나란히 비교했다(`TempBuild/PixelStyleTrial/`). (예약 해제.)

## 2026-11-18 — `점혈`(`AcupointSeal`) 롱프레스 창 `'기절'` 특수효과 툴팁 추가 (AG-20261118-02)

- **요청**: `점혈` 카드의 롱프레스 미리보기 창에 `'기절'` 특수효과 툴팁 표시.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/OccupantSpecialEffectTooltipCatalog.cs`: `Build(CardDefinition)`에서 `AcupointSeal`(`acupoint_seal`)에 대해 `"기절"` / `"일반 공격·반격·액티브 발동 불가"` 툴팁 항목 추가.
  - `Assets/Project333/Tests/EditMode/OccupantSpecialEffectTooltipCatalogTests.cs`: `Build_AcupointSealCard_IncludesStunTooltip` 단위 테스트 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `acupoint_tooltip_editmode2.xml`): `OccupantSpecialEffectTooltipCatalogTests`, `CardPreviewTooltipLayoutTests` **36/36 PASS** (ExitCode 0). (예약 해제.)

## 2026-11-18 — `점혈`(`AcupointSeal`) 핸드 대상 표시 및 클릭/드래그 시전 불가 수정 (AG-20261118-01)

- **원인**:
  - `BattlePlayerInputController.cs`의 `CanSelectedCardTargetOccupant()`와 `CanCardUseOnTile()`에서 직접 대상 지정 `ScriptedSpell` 분기에 `AcupointSealRules.EffectId`(`"acupoint_seal"`)가 빠져 있어, 핸드에서 점혈 선택 시 대상 타일 강조와 클릭/드래그 판정이 모두 `false`가 됨.
  - `BattleBootstrapper.cs`의 `TryUsePlayerCardOnTile()`에서도 대상 지정 `ScriptedSpell` 허용 목록에 `acupoint_seal`이 누락되어, 통과하더라도 `"self-cast scripted spell"`로 거부되는 상태였음.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/BattlePlayerInputController.cs`: 공통 헬퍼 `TryEvaluateDirectTargetSpell(...)`를 추출해 `plasma_shield`, `mana_shield`, `fire_spear`, `acupoint_seal`을 `CanSelectedCardTargetOccupant`와 `CanCardUseOnTile` 양쪽에서 일관되게 판별하도록 수정.
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `TryUsePlayerCardOnTile()`의 중복 `EffectId` 나열을 공용 규칙 `SpellCardUseRules.RequiresBoardTarget(scriptedSpellDefinition)` 호출로 통합해 `AcupointSeal`을 포함한 대상 지정 마법을 모두 허용.
  - `Assets/Project333/Tests/EditMode/BattlePlayerInputControllerTests.cs`: `AcupointSeal_HighlightsLegalTargetsAndCastsOnAllyAndEnemyUnits` 추가(적·아군 유닛/마스터 `SpellTarget` 강조, 건물/적 은신/빈 타일 비강조, 적 클릭 시전 및 아군 드래그 시전 기절 검증).
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `acupoint_input_editmode4.xml`): `BattlePlayerInputControllerTests`, `StunFreezeStatusEffectTests`, `CardTargetPulseTests` **103/103 PASS** (ExitCode 0).
  - 미검증: 실서버·클라이언트 재빌드 후 Play Mode/실기기 전투 확인. (예약 해제.)

## 2026-11-17 — `웨어울프`(`Werewolf`) 공격 시 대상 위 할퀴기 VFX 재생 구현 (AG-20261117-15)

- **요청**: `Werewolf`가 `Attack` 애니메이션을 재생할 때 동시에 업로드된 일반 할퀴기 VFX가 공격 대상 소환물 위에 재생되도록 구현.
- **수정**:
  - `Assets/Project333/Resources/Project333/Presentation/Werewolf/ClawSlashSheet.png` (+`.meta`): 업로드된 할퀴기 시트(1024×170, 투명 배경, 6프레임)를 `Resources` 경로에 등록.
  - `Assets/Project333/Runtime/Presentation/Battle/SangunClawSlashVfx.cs`: 시트 경로별 프레임 캐시(`CachedFramesByPath`)와 파라미터화된 `PlayStrike(attacker, target, sheetResourcePath, durationSeconds, counterattack)` 지원으로 `Sangun`(`0.5초`)과 `Werewolf`(`0.42초`, `Werewolf/Attack.anim`과 동일 길이)가 동일 VFX 러너 공유.
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `TryPlayClawSlashVfx(...)` 헬퍼로 공격(`PlayAttackAnimation` 직후)·반격·`StartContactExchangeEffect`에서 `Sangun`과 `Werewolf` 모두 즉시 대상 타일 위에 할퀴기 VFX를 재생하도록 통합.
  - `Assets/Project333/Tests/EditMode/SangunTests.cs`: `Werewolf` `ClawSlashSheet` 6프레임 로드 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `werewolf_vfx_editmode.xml`): `SangunTests`, `WerewolfRulesTests`, `CardDatabaseValidatorTests` **91/91 PASS** (ExitCode 0).
  - 미검증: Play Mode / 실기기 전투에서 실제 시각 타이밍·배치 확인은 클라이언트 실행·재빌드 후 확인 필요. (예약 해제.)

## 2026-11-17 — `영물:산군`(`Sangun`) 공격 시 대상 위 할퀴기 VFX 재생 구현 (AG-20261117-14)

- **요청**: `Sangun`이 `Attack` 애니메이션을 재생할 때 동시에 할퀴기 VFX(`Tiger_ClawSlash_VFX_pixel-Sheet.png`)가 공격 대상 소환물 위에 재생되도록 구현.
- **수정**:
  - `Assets/Project333/Resources/Project333/Presentation/Sangun/ClawSlashSheet.png` (+`.meta`): `Assets/Unit/Sangun/Tiger_ClawSlash_VFX_pixel-Sheet.png`(3072×512, 6프레임)을 `Resources` 경로에 등록.
  - `Assets/Project333/Runtime/Presentation/Battle/SangunClawSlashVfx.cs` (+`.meta`): 6프레임(`0.5초`, `Attack.anim`과 동일 길이) 할퀴기 VFX를 공격 시작 즉시(`WindupDuration 0초`) 대상 타일의 피격 위치(`GetVisualImpactWorldPosition`) 위에 재생(공격/반격 2슬롯 지원, 공격 방향 반전, 취소/비활성화 시 정리).
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: 공격(`PlayAttackAnimation` 직후), 반격(`DefenderCardId == Sangun`), `StartContactExchangeEffect`에서 `GetSangunClawSlashVfx().PlayStrike(...)` 호출 및 초기화 시 `Cancel()` 연결.
  - `Assets/Project333/Tests/EditMode/SangunTests.cs`: `Sangun.asset`의 `BoardSprite`/`BoardAnimatorController` 연결 및 `ClawSlashSheet` 6프레임 로드 검증 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `sangun_vfx_editmode2.xml`): `SangunTests`, `CardDatabaseValidatorTests` **86/86 PASS** (ExitCode 0).
  - 미검증: Play Mode / 실기기 전투에서 실제 시각 타이밍·배치 확인은 클라이언트 실행·재빌드 후 확인 필요. (예약 해제.)

## 2026-11-17 — `마법 증폭진`(`MagicAmplificationCircle`) 드래프트 등장 및 카탈로그 등록 (AG-20261117-13)

- **요청**: `CardArtwork/MagicAmplificationCircle.png`가 추가된 `마법 증폭진`을 드래프트에 등장시키고 실제 사용 가능하도록 반영.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `MagicAmplificationCircle`의 `includeInDraft`를 `false → true`로 변경(`includeInRewards: false` 유지, 비강화 마법).
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/MagicAmplificationCircle.asset` 생성(기존 `.meta` GUID `75d4a97aa6feb3a499b86027f026201a` 유지) 및 `StarterTenCardCatalog.asset` 등록(네이티브 카탈로그 59종).
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `MagicAmplificationCircle` 검증 조건을 `IncludeInDraft == true && !IncludeInRewards`로 갱신.
  - `Assets/Project333/Tests/EditMode/MagicAmplificationCircleTests.cs`: `IncludeInDraft == true`, `IncludeInRewards == false` 단언으로 갱신; `OwnedCardsUpgradeTableDataTests.cs`: `catalog.Cards.Count` `58 → 59` 갱신.
  - `docs/card_catalog.md`: `MagicAmplificationCircle` 드래프트/보상 표기를 `Off / Off → On / Off`로 갱신.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드 **0 오류** 및 `Project333.AiChecks.dll --magic-amplification-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `magic_amp_editmode.xml`): `MagicAmplificationCircleTests`, `CardDatabaseValidatorTests`, `OwnedCardsPresentationTests` **122/123 PASS** (`EndTurn_AppliesToRedDragonThenExpiresBeforeFirewallNextTurn` 1건은 기존 테스트의 `Firewall` 4마나 대비 3마나 지급으로 실패). (예약 해제.)

## 2026-11-17 — 신규 카드 `영물:산군`(`Sangun`) 추가 (AG-20261117-12)

- **요청**: 무림 언커먼 야수 유닛 `영물:산군`(`Sangun`, 기 4, 40/40, 근거리/물리, 방어 0/0, 이동 가능, `내 야수들의 공격력+10`, 표준 강화, 드래프트·보상 On) 추가.
- **수정**:
  - `Assets/Project333/Runtime/Domain/Cards/SangunRules.cs` (+`.meta`): `Sangun` 상수, 활성 소스(`IsAlive && !EffectsSuppressed`), 야수 수혜자(`UnitRace.Beast`) 및 오라 식별 규칙 추가.
  - `Assets/Project333/Runtime/Domain/Cards/OccupantState.cs` & `BoardState.cs`: `ReconcileTribeAura` 공통 헬퍼 추출 후 `OrcChieftain`과 `Sangun` 오라(자신 포함 아군 야수 ATK +10, 중첩, 퇴장/사망/망각/봉인/소유권 이전 동기화) 함께 처리.
  - `Assets/Project333/Runtime/Presentation/Battle/OccupantStatusTooltipCatalog.cs`: `"Sangun" => "영물:산군"` 및 복수 산군 중첩(`영물:산군 ×N`) 툴팁 표시 추가.
  - `Assets/Project333/Resources/Project333/Data/cards.json`, `Assets/Project333/ScriptableObjects/StarterTen/Cards/Sangun.asset` (+`.meta`), `StarterTenCardCatalog.asset`, `CardDatabaseValidator.cs`: `Sangun` 데이터·카탈로그·검증 규칙 등록(64종/네이티브 58종).
  - `Assets/Project333/Tests/EditMode/SangunTests.cs` (+`.meta`), `UnitRaceTests.cs`, `OwnedCardsUpgradeTableDataTests.cs`, `docs/card_catalog.md`, `docs/unit_races.md`: 단위/메타/종족/카탈로그 검증 추가 및 문서 갱신.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드 **0 오류** 및 `Project333.AiChecks.dll --pve-ai-decks-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `sangun_editmode5.xml`): `SangunTests`, `CardDatabaseValidatorTests`, `UnitRaceTests`, `OrcChieftainTests` **168/168 PASS** (ExitCode 0).
  - 참고: `Assets/Unit/Sangun/`에는 스프라이트 시트(`Idle.png`, `Attack.png`, `Run.png`, `Death.png`)가 있으나 `.anim`/`.controller`는 미연결 상태이며(`_boardSprite`/`_boardAnimatorController` 미지정), 실서버 재배포·클라이언트 재빌드 필요. (예약 해제.)

## 2026-11-17 — `Werewolf` 희귀도 `Rare → Uncommon` 변경 (AG-20261117-11)

- **요청**: `웨어울프`(`Werewolf`)의 희귀도를 레어(`Rare`)에서 언커먼(`Uncommon`)으로 변경.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `Werewolf`의 `rarity`를 `"Rare"` → `"Uncommon"`으로 변경.
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/Werewolf.asset`: `_rarity: 2 → 1` (`CardRarity.Uncommon`) 변경.
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `ValidateWerewolf`의 희귀도 검사 및 오류 메시지를 `Uncommon` 기준으로 갱신.
  - `Assets/Project333/Tests/EditMode/CardDatabaseValidatorTests.cs`: `werewolfRecord.Rarity == CardRarity.Uncommon` 단언으로 갱신.
  - `Server/Project333.PvpServer/Data/pve_ai_decks.json` & `docs/pve_ai_decks.md`: `PveAiDeckCatalog`의 희귀도 쿼터(레어 9 / 언커먼 11) 유지를 위해 `Werewolf`가 포함된 8개 AI 고정 덱(`01, 02, 03, 04, 05, 07, 09, 10`)의 레어/언커먼 구성을 1:1 조정.
  - `Server/Project333.AiChecks/Program.cs`: `--pve-ai-decks-only` 단독 실행 필터 추가.
  - `docs/card_catalog.md`, `docs/card_details.md`: `Werewolf` 희귀도 표기 `Rare → Uncommon` 갱신.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드(0오류) 및 `Project333.AiChecks.dll --pve-ai-decks-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `werewolf_rarity_editmode.xml`): `CardDatabaseValidatorTests`, `OwnedCardsPresentationTests`, `WerewolfRulesTests` **114/114 PASS** (ExitCode 0). (예약 해제.)

## 2026-11-17 — 드래프트 씬 설정 메뉴 빨간색 `포기` 버튼 및 서버 권위 런 즉시 3패/보상 수령 (AG-20261117-10)

- **요청**: 드래프트 씬(`Draft_VSlice`) 톱니바퀴 설정 메뉴 최상단에 빨간색 `포기` 버튼을 배치하고, 클릭 시 확인창(`"정말 포기하시겠습니까?\n포기하시면 즉시 런 패배 처리가 되고, 보상을 수령합니다."` / `취소`·`포기`)을 거쳐 즉시 3패 처리 후 현재 승수에 따른 보상 상자 연출·수령 단계를 진행.
- **수정**:
  - `Server/Project333.PvpServer/`: `RunDtos.cs`(`AbandonRunRequest`/`AbandonRunResponse`), `RunStartService.cs`(`AbandonRunAsync` — `draft_runs` `FOR UPDATE` 잠금 후 멱등하게 `losses = 3`, `status = 'completed'`, `ended_reason = 'losses_3'` 확정), `Program.cs`(`POST /runs/abandon`).
  - `Assets/Project333/Runtime/Application/Accounts/`: `ServerRunClient.cs`(`AbandonRunAsync`), `AccountSessionState.cs`(`ApplyAbandonRunResponse`).
  - `Assets/Project333/Runtime/Presentation/Settings/GlobalSettingsMenuController.cs`: `MainButtonStack` 최상단(sibling index `0`)에 빨간색 `AbandonRunButton`(`"포기"`) 추가, `Draft_VSlice`에서 포기 가능 상태일 때만 표시, 확인창 후 `DraftSceneController.AbandonRunFromSettingsMenu()` 호출.
  - `Assets/Project333/Runtime/Presentation/Draft/DraftSceneController.cs`: `CanAbandonCurrentRun`, `AbandonRunFromSettingsMenu()`, `AbandonRunAsync()` 추가 — `/runs/abandon` 완료 후 `AccountSessionState`·`DraftRunSessionState` 반영 뒤 즉시 `ClaimRewardsFromUi()` 실행.
  - `Assets/Project333/Tests/EditMode/ClientBuildSettingsLabelTests.cs`: `AbandonRunButton` 스타일/배치 단언 추가 및 배틀(4버튼)/드래프트(4버튼) 상호 배타 레이아웃 검증.
- **검증**:
  - `dotnet build .\Server\Project333.PvpServer\Project333.PvpServer.csproj -c Release --artifacts-path .\TempBuild\AgentCheck` **0 오류**.
  - 격리 Unity EditMode(`C:\After333Validation`, `abandon_editmode3.xml`): `ClientBuildSettingsLabelTests`, `DraftSceneVisualStyleTests`, `DraftSessionServiceTests` **19/19 PASS** (ExitCode 0).
  - 미검증: 실서버 재배포/클라이언트 재빌드 및 실기기 E2E 동작 확인은 사용자 재배포·빌드 후 필요. (예약 해제.)

## 2026-11-17 — 드래프트 씬 `HeaderPanel` · 시작 화면 버튼 · `ServerWalletPanel` 배치 통일 (AG-20261117-09)

- **요청**: 드래프트 씬(`Draft_VSlice.unity`)의 `HeaderPanel`, 시작 화면 버튼 크기·배치, `ServerWalletPanel` 배치를 상점(`Shop_VSlice`)·보유카드(`OwnedCards_VSlice`) 씬과 동일하게 통일.
- **수정**:
  - `Assets/Draft_VSlice.unity`:
    - `HeaderPanel`: `m_AnchorMin.y` `0.87 → 0.875` (상점/보유카드 동일).
    - `SceneTitle`: `anchorMin (0.025, 0.25) ~ anchorMax (0.35, 0.85)` (상점 `TitleText` 동일).
    - `ReturnToStartButton`: `anchor (1, 0.5)`, `pivot (1, 0.5)`, `anchoredPosition (-130, 0)`, `sizeDelta (235, 65)` (상점/보유카드 `BackButton` 동일).
    - `DraftServerWalletPanel`: `anchoredPosition (-385, -27.5)`, `sizeDelta (360, 80)`, 투명 배경(`a: 0`)으로 `ReturnToStartButton` 왼쪽에 수직 중앙 정렬.
  - `Assets/Project333/Runtime/Presentation/Draft/DraftSceneController.cs`: 기본 `_serverWallet*` 좌표를 `HeaderPanel` 내부 오른쪽 정렬(`(1, 0.5)`, `(-385, 0)`, `360×80`, 투명 배경)로 맞추고 `ResolveHeaderPanel()` 연결 및 `AccountWalletView.ShowSession(_serverWalletText, vertical: false)`(가로형)로 통일.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `DraftHeader_20261117/editmode.xml`): `DraftSceneVisualStyleTests` **5/5 PASS** (ExitCode 0). (예약 해제.)

## 2026-11-17 — `AcupointSeal.asset` 생성 및 `StarterTenCardCatalog.asset` 등록 (AG-20261117-08)

- **원인**: `OwnedCardsSceneController`는 `StarterTenCardCatalog.asset`을 기준으로 보유 카드 목록을 표시하는데, `AcupointSeal`이 `cards.json`과 전투 로직에만 등록되고 `StarterTen/Cards/AcupointSeal.asset` 및 `StarterTenCardCatalog.asset`에는 빠져 있었음.
- **수정**:
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/AcupointSeal.asset` (+`.meta`) 생성 및 `StarterTenCardCatalog.asset`에 등록(네이티브 카탈로그 57종).
  - `Assets/Project333/Tests/EditMode/OwnedCardsUpgradeTableDataTests.cs`: `catalog.Cards.Count` 단언 `56 → 57` 갱신.
  - `docs/card_catalog.md`: 네이티브 카탈로그 수 `56종 → 57종` 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `AcupointSealCatalog_20261117/editmode.xml`): `OwnedCardsPresentationTests`, `CardDatabaseValidatorTests` **109/109 PASS** (ExitCode 0). (예약 해제.)

## 2026-11-17 — 롱프레스 창 카드 이미지(+50%) · 툴팁 창(+30%) · 툴팁 폰트(`28/21`) 확대 (AG-20261117-07)

- **요청**: 카드 및 소환물 롱프레스 창의 카드 이미지 `+50%`, 특수효과 툴팁 창 `+30%`, 툴팁 제목/본문 폰트 `28 / 21`로 확대.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/TileTextView.cs` 및 `Assets/Battle_VSlice.unity`(20개 타일 직렬화 값): `_cardPreviewSize` `440×620 → 660×930`, `_cardPreviewTooltipSize` `340×116 → 442×151`, `_cardPreviewTooltipTitleFontSize` `24 → 28`, `_cardPreviewTooltipDescriptionFontSize` `17 → 21`.
  - `Assets/Project333/Runtime/Presentation/Draft/DeckCardPreviewOverlay.cs`: 카드 크기 `384×528 → 576×792`, `preferredPanelWidth: 442f, preferredPanelHeight: 151f` 전달, 최소 툴팁 높이 `116 → 151`, 툴팁 제목/본문 폰트 `24/17 → 28/21`.
  - `Assets/Project333/Tests/EditMode/TileCardPreviewTests.cs`: 변경된 기본 카드 높이(`930f`) 및 최소 툴팁 높이(`151f`) 기준 단언 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`): `CardPreviewTooltipLayoutTests` **14/14 PASS** (ExitCode 0), `TileCardPreviewTests` **27/28 PASS** (`Show_AttachedEffectsAreBelowAndPlayerInfluencesAreAboveTheCard` 1건은 기존 미커밋 `"낙진: 양쪽 턴 시작마다..."` 문구 차이로 실패). (예약 해제.)

## 2026-11-17 — `엘프 장궁수`(`ElfLongbowScout`) 특수효과 `관통` 제거 → `속공` 추가 (AG-20261117-06)

- **요청**: `엘프 장궁수`(`ElfLongbowScout`) 카드의 특수효과에서 `관통`을 제거하고 `속공`을 추가.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `ElfLongbowScout`의 `hasPiercing: true` 제거, `hasRush: true` 추가, `specialEffectText: "속공"` 변경.
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/ElfLongbowScout.asset`: `_hasPiercing: 0`, `_canAttackOnSummon: 1`, `_specialEffectText: "속공"` 변경.
  - `Assets/Project333/Tests/EditMode/CardDatabaseValidatorTests.cs`: `CurrentCardsJson_ElfLongbowScoutIsUncommonWithRush`로 갱신(`HasPiercing == false`, `HasRush == true`, `"속공"`).
  - `Assets/Project333/Tests/EditMode/AiRedDragonHazardTests.cs`: 소환 후 첫 공격 전 레드 드래곤 화염에 사망하는 비속공 유닛 픽스처를 `Goblin`으로 갱신.
  - `docs/card_catalog.md`: `ElfLongbowScout` 특수효과 `관통 → 속공` 갱신.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드(0오류) 및 `Project333.AiChecks.dll --combat-log-previews-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `ElfLongbowScoutRush_20261117/editmode_final.xml`): `CardDatabaseValidatorTests`, `AiRedDragonHazardTests`, `AiHazardEvaluationTests`, `OwnedCardsPresentationTests` **152/152 PASS** (ExitCode 0). (예약 해제.)

## 2026-11-17 — `게임 메뉴` 모달 그래픽을 `NoticeTheme.Dialog` 스타일로 통일 (AG-20261117-05)

- **요청**: 설정(톱니바퀴) 버튼을 눌렀을 때 나오는 `게임 메뉴` 창(`게임 항복`, `설정`, `로그아웃`, `게임 종료`, `X`)의 배경·테두리·버튼·텍스트 그래픽을 첨부한 `게임 항복` 확인창(`NoticeTheme.Dialog`) 스타일로 통일.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Settings/GlobalSettingsMenuController.cs`: `ApplyMainPanelTheme()` 추가(EnsureUi·ReturnToMainMenu에서 호출)로 `NoticeTheme.Dialog(_mainPanel)`을 적용해 둥근 어두운 남색 패널/테두리(`PanelColor` + `Outline`), 통일된 어두운 남색 테두리 버튼, 흰색 `NeoDunggeunmoPro-Regular` 텍스트를 사용하도록 통일(`_mainTitleText` 36pt 및 하단 `_buildInfoText` 18pt/보조색 유지).
  - `Assets/Project333/Tests/EditMode/ClientBuildSettingsLabelTests.cs`: `MainPanel_UsesNoticeThemeDialogStyleForPanelAndButtons` 테스트 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `SettingsMenuTheme_20261117/editmode_final.xml`): `ClientBuildSettingsLabelTests` **3/3 PASS** (ExitCode 0). (예약 해제.)

## 2026-11-17 — `블루 드래곤`(`BlueDragon`) 롱프레스 두 번째 특수효과 `빙결` 툴팁 추가 (AG-20261117-04)

- **요청**: 블루 드래곤의 롱프레스 창 특수효과 툴팁에 `비행`과 함께 두 번째 특수효과 툴팁으로 `빙결` 툴팁 추가.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/OccupantSpecialEffectTooltipCatalog.cs`: `HasFlying`(`"비행"`) 바로 뒤에 `BlueDragon`일 때 `"빙결"` 특수효과 툴팁을 추가해 카드 프리뷰(`Build(definition)`)와 전장 소환물 프리뷰(`Build(definition, occupant)`) 모두 `["비행", "빙결"]` 순서로 표시되도록 구현.
  - `Assets/Project333/Tests/EditMode/OccupantSpecialEffectTooltipCatalogTests.cs`: `Build_BlueDragon_IncludesFlyingAndFreezeTooltipsInOrder` 테스트 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `BlueDragonTooltip_20261117/editmode.xml`): `OccupantSpecialEffectTooltipCatalogTests`, `StunFreezeTooltipTests` **30/30 PASS** (ExitCode 0). (예약 해제.)

## 2026-11-17 — `청룡`(`GreenDragon`) 공격 후 대상 타일 땅 융기 VFX 재생 구현 (AG-20261117-03)

- **요청**: `청룡`(`GreenDragon`) 공격 시 `Attack` 애니메이션이 끝난 후 공격 대상 소환물이 있는 타일에 첨부된 6프레임 땅 융기 VFX를 고정 크기(상대 소환물 크기 비의존)로 재생해 타격.
- **수정**:
  - `Assets/Project333/Resources/Project333/Presentation/GreenDragon/EarthEruption.png` (+`.meta`): 첨부된 `1024×170` 투명 배경 6프레임 스프라이트 시트 배치.
  - `Assets/Project333/Runtime/Presentation/Battle/GreenDragonEarthEruptionVfx.cs` (+`.meta`): 6프레임 슬라이스·대상 타일 중심 고정 크기(`BaseTileEffectSize * target.GetResponsiveTileScale()`) 재생(`TotalDuration = 0.48s`, `StrikeDelay = 0.16s`) 및 `Cancel()` 정리 구현.
  - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: `GreenDragon` 공격 시 `Attack` 애니메이션 전체 길이(`attackAnimationDuration`) 종료 후 `PlayEruption(destinationView)`를 재생하고 `StrikeDelay` 시점에 피격 리액션·대미지 팝업이 이어지도록 연결.
  - `Assets/Project333/Tests/EditMode/GreenDragonEarthEruptionVfxTests.cs` (+`.meta`): 6프레임 로드/슬라이스 및 타일 고정 크기·`Cancel()` 테스트 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `GreenDragonVfx_20261117/editmode.xml`): `GreenDragonEarthEruptionVfxTests` **2/2 PASS** (ExitCode 0). (예약 해제.)

## 2026-11-17 — `청룡`(`GreenDragon`) 덱 빌딩 · 게임 보상 등장 활성화 (AG-20261117-02)

- **요청**: `CardArtwork/GreenDragon.png` 및 `StarterTen` 애니메이터 연결 완료에 따라 `청룡`(`GreenDragon`)을 덱 빌딩(드래프트)과 랜덤 카드 보상/카드팩에 등장하도록 활성화.
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `GreenDragon`의 `includeInDraft: true`, `includeInRewards: true`로 변경(현재 덱 빌딩 57종).
  - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `ValidateGreenDragon`이 드래프트·보상 활성 상태를 검증하도록 갱신.
  - `Assets/Project333/Tests/EditMode/CardDatabaseValidatorTests.cs`: `GreenDragon`의 `IncludeInDraft`/`IncludeInRewards` 단언을 `Is.True`로 갱신.
  - `docs/card_catalog.md`, `docs/card_authoring_checklist.md`: `GreenDragon` 드래프트·보상 `On / On` 및 덱 빌딩 `57종` 반영.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드(0오류) 및 `Project333.AiChecks.dll --combat-log-previews-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `GreenDragonRelease_20261117/editmode.xml`): `CardDatabaseValidatorTests`, `DraftSessionServiceTests` **95/95 PASS** (ExitCode 0).
  - **상태**: 소스 완료 · 격리 검증 완료. 실서버(`3.39.162.215`) 재배포 및 클라이언트 빌드는 미실시. (예약 해제.)

## 2026-11-17 — `GreenDragon.asset` 생성 및 `StarterTenCardCatalog.asset` 네이티브 카탈로그 등록 (AG-20261117-01)

- **원인**: `cards.json`과 도메인/전투 로직에는 `GreenDragon`이 등록되어 있었으나 `Assets/Project333/ScriptableObjects/StarterTen/Cards/GreenDragon.asset` 및 `StarterTenCardCatalog.asset` 네이티브 등록이 누락되어 있었음.
- **수정**:
  - `Assets/Project333/ScriptableObjects/StarterTen/Cards/GreenDragon.asset` (+`.meta`) 생성 및 `StarterTenCardCatalog.asset`에 등록(총 56종).
  - `Assets/Project333/Tests/EditMode/OwnedCardsUpgradeTableDataTests.cs`: `catalog.Cards.Count` 단언 `55 → 56` 갱신.
  - `Assets/Project333/Tests/EditMode/UnitRaceTests.cs`: 네이티브 유닛 자산 수 단언 `25 → 26` 갱신.
  - `docs/card_catalog.md`: 네이티브 카탈로그 수 `55종 → 56종` 갱신.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `GreenDragonCatalog_20261117/editmode_final.xml`): `UnitRaceTests`, `CardDatabaseValidatorTests` **124/124 PASS** (ExitCode 0). 앞서 함께 실행한 `OwnedCardsUpgradeTableDataTests`는 `catalog.Cards.Count == 56` 포함 **27/28 PASS** (`EveryIneligibleSpellClearlyHasNoUpgradeRows` `Expected 16 / But was 18` 1건은 `AcupointSeal` 포함 기존 강화 불가 마법 수 차이). (예약 해제.)

## 2026-11-16 — 마스터 빙결 얼음 이펙트 크기 과대 현상 수정 (AG-20261116-02)

- **원인**: `BodyBounds.asset`에 마스터 스프라이트가 `VisualKey: "unit:Assets/Unit/Master"`로 저장되어 있으나(`Master.asset`이 `Assets/Project333/ScriptableObjects` 밖에 있어 `CardId`/`Controller.name` 키 `"Master"`가 생성되지 않음), 런타임 `ActionDebuffStatusVfx.OpaqueBounds`가 `"Master"` 키로만 조회해 매칭에 실패하고 `sprite.bounds` 전체 프레임(`0..1`)으로 폴백하면서 실제 캐릭터 영역(약 `22%×30%`) 대비 과도하게 큰 얼음이 그려짐.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/ActionDebuffStatusVfx.cs`: `OpaqueBounds`에서 `visualKey` 직접 조회 실패 시 `"unit:Assets/Unit/" + visualKey`(예: `"unit:Assets/Unit/Master"`)를 함께 조회하도록 보완.
  - `Assets/Project333/Tests/EditMode/StunFreezeVfxAssetTests.cs`: `MasterOpaqueBounds_ResolvesBakedManifestBoundsInsteadOfFullFrame` 테스트 추가.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `MasterFreezeScale_20261116/editmode.xml`): `StunFreezeVfxAssetTests` + `StunFreezeVfxPresentationTests` **13/15 PASS** (신규 마스터 경계 테스트 포함 통과; 실패 2건은 본 작업과 무관한 기존 미커밋 `BlueDragon|Idle|Idle_0` 409.6×410 크기 변경으로 인한 `BodyBounds.asset` 미갱신 건). (예약 해제.)

## 2026-11-16 — 신규 마법 카드 `점혈`(`AcupointSeal`) 추가 · 2턴 기절 · 검증 (AG-20261116-01)

- **요청**: 무림 커먼 마법 `점혈`(`AcupointSeal`) 추가(기 1, 내·상대 유닛 및 마스터 단일 대상 2턴 기절 부여, 턴 종료마다 1씩 감소해 2→1→0 해제, 중첩 불가·더 긴 기절 유지, 강화 불가, 드래프트 On·보상 Off, 기존 `CardArtwork/AcupointSeal.png` 사용).
- **수정**:
  - **카드 규칙·데이터·검증**:
    - `Assets/Project333/Runtime/Domain/Cards/AcupointSealRules.cs` (+`.meta`): `CardId = "AcupointSeal"`, `EffectId = "acupoint_seal"`, `QiCost = 1`, `StunTurnEnds = 2`, 아군·상대 `Unit`/`Master` 대상 검증(`IsLegalTarget`: 건물·사망·봉인·상대 은신 제외).
    - `Assets/Project333/Resources/Project333/Data/cards.json`: `AcupointSeal` 추가(총 63종, `damage: 0`, `damageType: "None"`, `includeInDraft: true`, `includeInRewards: false`).
    - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `SupportedScriptedEffectIds` 등록 및 `AcupointSeal` 명세 검증 추가.
  - **전투·AI·서버 로그**:
    - `Assets/Project333/Runtime/Application/Services/SpellCardUseRules.cs`, `SpellService.cs`: `AcupointSealRules.EffectId` 보드 대상 지정 및 `CastAcupointSeal`(`target.ApplyStun(2)` — 기존 `Math.Max` 비중첩 및 `EndTurnService`의 매 턴 종료 `-1` 규칙과 일치) 연결.
    - `Assets/Project333/Runtime/Application/Services/AiActionGenerator.cs`: AI의 `AcupointSeal` 적 대상(`PlayerId.Player`) 사용 후보 생성 추가.
    - `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`: `SpellCast` 전투 기록·단일 대상 프리뷰에 `AcupointSealRules.CardId` 포함.
  - **테스트·문서**:
    - `CardDatabaseValidatorTests.cs`, `StunFreezeStatusEffectTests.cs`(아군·상대 유닛/마스터 시전, `2→1→0` 턴 종료 감소, 비중첩 최대 지속시간, 건물/봉인/상대 은신 거부) 및 총 카드 수(63) 단언 테스트 5종 갱신.
    - `docs/card_catalog.md`, `docs/card_authoring_checklist.md` 갱신.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드(0오류) 및 `Project333.AiChecks.dll --combat-log-previews-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `AcupointSeal_20261116/editmode.xml`): `CardDatabaseValidatorTests`, `StunFreezeStatusEffectTests` **133/133 PASS** (ExitCode 0).
  - **상태**: 소스 완료 · 격리 검증 완료. 실서버(`3.39.162.215`) 재배포 및 클라이언트 빌드는 미실시. (예약 해제.)

## 2026-11-15 — 방전(`IsDrained`) 상태이상 유닛 전장 비주얼 밝기 낮춤 (AG-20261115-10)

- **요청**: 방전 상태이상이 걸린 유닛들의 전장 비주얼 밝기를 낮춤.
- **수정**:
  - `Assets/Project333/Runtime/Presentation/Battle/TileTextView.cs`: `ApplyDrainedVisualBrightness(bool isDrained)` 추가 및 `RefreshOccupantVisual`·`ConfigureOccupantVisualLayout`에 연결해 `occupant.IsDrained`일 때 `_occupantVisualImage.color`를 `new Color(0.55f, 0.55f, 0.55f, 1f)`로 낮추고, 해제 시 `Color.white`로 복구.
- **검증**:
  - 격리 Unity EditMode(`C:\After333Validation`, `DrainedBrightness_20261115/editmode.xml`): `StunFreezeVfxPresentationTests` **11/11 PASS** (ExitCode 0).
  - **상태**: 소스 완료 · 격리 검증 완료. (예약 해제.)

## 2026-11-15 — `블루 드래곤`(`BlueDragon`) 턴 종료 효과를 마주보는 열 빙결로 변경 (AG-20261115-09)

- **요청**: `블루 드래곤`(`BlueDragon`)의 `비행` 특수효과는 유지하고, 기존 턴 종료 아군 +33 체력 회복 효과를 삭제한 뒤 **내 턴 종료 시 마주보는 열의 상대 소환물을 빙결**시키도록 변경(`Tile_00/01 ↔ ATile_08/09`, `Tile_02/03 ↔ ATile_06/07`, `Tile_04/05 ↔ ATile_04/05`, `Tile_06/07 ↔ ATile_02/03`, `Tile_08/09 ↔ ATile_00/01`).
- **수정**:
  - `Assets/Project333/Resources/Project333/Data/cards.json`: `BlueDragon`의 `effectText`를 `"내 턴 종료 시 마주보는 열의 소환물을 빙결시킨다"`로 변경(`hasFlying: true`, `specialEffectText: "비행"` 유지).
  - `Assets/Project333/Runtime/Application/Services/EndTurnService.cs`: `ResolveBlueDragonEffect`가 `facingColumn = BoardState.ColumnCount - 1 - source.Position.Column`의 상대 전장 전열·후열(`row 0..1`) 생존 소환물에 `ApplyFreeze(2)`를 적용하도록 변경(같은 `EndTurn` 내 `ResolveActionDebuffsTurnEnd()`에서 1 차감되어 상대 턴 전체 동안 `FreezeTurnEndsRemaining == 1`로 빙결 유지 후 상대 턴 종료 시 해제; `GreenDragon`의 턴 종료 +33 회복은 유지).
  - `Assets/Project333/Tests/EditMode/EndTurnCardEffectTests.cs`: `BlueDragon` 5개 열(`0↔4`, `1↔3`, `2↔2`, `3↔1`, `4↔0`) 마주보는 열 빙결·비회복·지속시간·망각 테스트 갱신.
  - `Assets/Project333/Tests/EditMode/AiRedDragonHazardTests.cs`, `AiMovementHazardTests.cs`, `Server/Project333.AiChecks/CombatLogPreviewChecks.cs`: 기존 턴 종료 회복 전용 픽스처 카드를 `GreenDragon`으로 갱신.
  - `docs/card_catalog.md`: `BlueDragon` 효과 설명 갱신.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드(0오류) 및 `Project333.AiChecks.dll --combat-log-previews-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `BlueDragonFreeze_20261115/editmode_final.xml`): `EndTurnCardEffectTests`, `CardDatabaseValidatorTests`, `AiRedDragonHazardTests`, `AiMovementHazardTests`, `StunFreezeStatusEffectTests` **171/171 PASS** (ExitCode 0).
  - **상태**: 소스 완료 · 격리 검증 완료. 실서버(`3.39.162.215`) 재배포 및 클라이언트 빌드는 미실시. (예약 해제.)

## 2026-11-15 — 신규 유닛 카드 `청룡` (`GreenDragon`) 등록 · 턴 종료 회복 · 검증 (AG-20261115-08)

- **요청**: 무림 레전더리 유닛 `청룡`(`GreenDragon`) 추가(기 9, 드래곤 종족, 기본 ATK 33 / HP 55, 원거리/물리, DEF 0/0, 이동 가능, 비행, 블루 드래곤과 동일한 턴 종료 아군 유닛·마스터 +33 회복, Lv.3/6/9/13 ATK+1 외 HP+1, 드래프트·보상 제외).
- **수정**:
  - **카드 데이터·검증**:
    - `Assets/Project333/Resources/Project333/Data/cards.json`: `GreenDragon` 추가(총 62종, 무림·레전더리·기 9·드래곤·33/55·원거리/물리·비행·`includeInDraft: false`·`includeInRewards: false`·턴 종료 체력 +33 회복 문구).
    - `Assets/Project333/Runtime/Infrastructure/Data/CardDatabaseValidator.cs`: `ValidateGreenDragon` 추가(능력치/비용/종족/비행/드래프트·보상 제외/특수효과 검증).
  - **전투·로그·서버·튜토리얼 연동**:
    - `Assets/Project333/Runtime/Domain/Battle/BattleValuePopupEvent.cs`: `BattleValueChangeCause.GreenDragon = 14` 추가.
    - `Assets/Project333/Runtime/Application/Services/EndTurnService.cs`: `BlueDragon`과 `GreenDragon`이 공용 `ResolveDragonHealEffect`를 사용하도록 통합(건물·봉인·사망 제외 아군 +33 회복, `BattleValueChangeCause.GreenDragon` 기록).
    - `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`: 턴 종료 전투 기록 필터(`AppendValueChangeCombatLogs`)와 소스 프리뷰(`CreateValueChangeSourcePreview`)에 `GreenDragon` 추가.
    - `Assets/Project333/Runtime/Application/Tutorial/TutorialCombatLogRecorder.cs`: `BuildEffectSourcePreview`에 `GreenDragon` 추가.
    - `Assets/Project333/Runtime/Presentation/Battle/BattleCombatLogEntryFormatter.cs`: `BattleValueChangeCause.GreenDragon => "청룡 효과로"` 포맷 추가.
  - **테스트·문서**:
    - `CardDatabaseValidatorTests.cs`, `EndTurnCardEffectTests.cs`, `UnitRaceTests.cs`(28종), `BattleCombatLogEntryFormatterTests.cs` 및 총 카드 수(62)·강화 가능 수(45) 단언 테스트 5종(`ExplosiveReactiveArmourRegistrationTests`, `IronDomeRegistrationTests`, `OwnedCardsUpgradeTableDataTests`, `SummonTrapRegistrationTests`, `TrapRegistrationTests`) 갱신.
    - `docs/card_catalog.md`, `docs/card_authoring_checklist.md`, `docs/unit_races.md` 갱신.
- **검증**:
  - `Project333.PvpServer.csproj` Release 빌드(0오류) 및 `Project333.AiChecks.dll --combat-log-previews-only` **PASS**.
  - 격리 Unity EditMode(`C:\After333Validation`, `GreenDragon_20261115/editmode_final.xml`): `CardDatabaseValidatorTests`, `EndTurnCardEffectTests`, `UnitRaceTests`, `BattleCombatLogEntryFormatterTests` **163/163 PASS** (ExitCode 0).
  - **상태**: 소스 완료 · 격리 검증 완료. `Assets/PixelFantasy/PixelMonsters/BossPack1/Dragon/GreenDragon` 외 카드 일러스트/전장 애니메이터/`StarterTenCardCatalog` 등록, 실서버(`3.39.162.215`) 재배포 및 클라이언트 빌드는 미실시. (예약 해제.)

## 2026-11-15 — 트랩 설치 시 본인에게만 전투 기록 트랩명·프리뷰 및 내 마스터 롱프레스 발동 대기 트랩 툴팁 표시 (AG-20261115-07)

- **요청**: 전투 씬에서 트랩 설치 후 발동 전까지 설치한 플레이어도 어떤 트랩이 설치되어 있는지 기억에 의존해야 하는 문제를 해결하기 위해 `1 + 2-A` 조합 구현(전투 기록에 설치 트랩명·단일 프리뷰 표시 + 내 마스터 롱프레스 툴팁에 현재 발동 대기 중인 트랩 목록 표시, 상대에게는 비공개 유지).
- **수정**:
  - **서버 전투 기록·시청자 필터링**:
    - `Server/Project333.PvpServer/BattleSessions/BattleSession.Traps.cs`: `AppendTrapCombatLogs`에서 `TrapInstalled` 기록 생성 시 `beforeSnapshot.ArmedTrapRuntimeIds`와 `BattleState.ArmedTraps`를 비교해 방금 설치된 `ArmedTrapState`의 `SourceCardId` 및 마법 카드 스냅샷 `SourcePreview`를 원본 기록에 저장(`BattleEventDto` 델타 이벤트는 기존처럼 비공개 유지).
    - `Server/Project333.PvpServer/BattleSessions/BattleSession.cs`: `ServerBattleSnapshot.ArmedTrapRuntimeIds` 수집 추가, `ProjectCombatLogForViewer`에서 상대방 시점(`ToRuntimePlayerId(connection.AssignedSeatId) != projected.SourceOwnerId`)의 `TrapInstalled`는 `SourceCardId = ""`, `SourcePreview = null`로 마스킹.
  - **공용 DTO·로컬/튜토리얼 기록·포매터**:
    - `Assets/Project333/Runtime/Application/Online/BattleCombatLogEntryDto.cs`: `TrapInstalled`를 단일 카드 프리뷰 대상에 포함(`SourcePreview != null`일 때만 `HasHoldPreview == true`, 상대/빈 항목은 `false`).
    - `Assets/Project333/Runtime/Application/Tutorial/TutorialCombatLogRecorder.cs`: `_armedTrapRuntimeIds` 추적으로 `PlayerId.Player`의 `TrapInstalled`에만 `SourceCardId`·`SourcePreview`를 채우고 `PlayerId.AI` 설치는 비공개 유지.
    - `Assets/Project333/Runtime/Presentation/Battle/BattleCombatLogEntryFormatter.cs`: `SourceOwnerId == PlayerId.Player && !string.IsNullOrWhiteSpace(SourceCardId)`일 때 `"플레이어가 {트랩명}을/를 설치"`로 표시하고 상대 또는 미식별 항목은 기존 `"트랩을 설치"` 유지.
    - `Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs`: 로컬 `InstallTrapCommand` 실행 직전 `PrimeCombatLogAttack()` 및 `AddCombatLogEntry`의 `TrapInstalled` 포맷/프리뷰 캡처 연결.
  - **내 마스터 롱프레스 툴팁 (`2-A`)**:
    - `Assets/Project333/Runtime/Presentation/Battle/OccupantStatusTooltipCatalog.cs`: `BuildAttached` 오버로드에 `Func<string, CardDefinition> cardDefinitionResolver`를 추가하고, **내 마스터(`OccupantKind.Master && OwnerId == PlayerId.Player`)** 검사 시 `BattleState.ArmedTraps`의 본인 트랩을 설치 순으로 `"발동 대기: {트랩명}"` + 발동 비용/발동 조건/효과(강화 피해 반영) `OccupantTooltipKind.State` 툴팁으로 생성(상대 마스터·일반 유닛 제외).
    - `Assets/Project333/Runtime/Presentation/Battle/TileTextView.cs`: `ShowCurrentSpecialEffectTooltips`에서 `ResolveTooltipCardDefinition` 전달.
  - **테스트**: `TrapCombatLogTests.cs`, `CombatLogAttackPreviewTests.cs`, `TutorialCombatLogRecorderTests.cs`, `OccupantStatusTooltipCatalogTests.cs`, `Server/Project333.AiChecks/CombatLogPreviewChecks.cs` 업데이트/추가.
- **검증**:
  - **서버 빌드 & 오프라인 검증**: `Project333.PvpServer.csproj` Release 빌드(0오류/0경고), `Project333.AiChecks.dll --combat-log-previews-only` **PASS**.
  - **격리 Unity EditMode (`C:\After333Validation`, `TrapLogTooltip_20261115/editmode.xml`)**: `BattleCombatLogEntryFormatterTests` 26/26, `CombatLogAttackPreviewTests` 22/22, `TrapCombatLogTests` 5/5, `TrapOnlineStateTests` 10/10, `TutorialCombatLogRecorderTests` 7/7 통과; `OccupantStatusTooltipCatalogTests` 15/19 통과(신규 트랩 툴팁 테스트 통과, 기존 미커밋 `"낙진"` 문구 4건 실패), `TrapPresentationTests` 39/41 통과(기존 미커밋 트랩 입력 타깃 2건 실패).
  - **상태**: 소스 완료 · 격리 검증 완료. 실서버(`3.39.162.215`) 재배포 및 클라이언트 앱 재빌드/실기기 확인은 미실시. (예약 해제.)

## 2026-11-15 — 새 AWS Lightsail(`3.39.162.215`) 재구축 · 최신 릴리스 배포 · 운영 DB/백업 복구 (AG-20261115-06)

- **요청**: 기존 Lightsail(`3.35.103.194`) 삭제 후 AWS 무료 플랜(`2027-04-03` 만료 / 크레딧 `2027-10-03` 만료) 기간 동안 새 서울 Lightsail 인스턴스를 새로 구축해 다시 운영 연결.
- **원격 서버 구축 및 배포 (`3.39.162.215`, Ubuntu 24.04.5 LTS x86_64)**:
  - `.NET 8 ASP.NET Core Runtime`, `PostgreSQL 18.7`, `Caddy v2.11.9`, 시스템 계정 `after333` 및 디렉터리(`/etc/after333`, `/opt/after333/releases/Lightsail_20261115` → `/opt/after333/current`, `/var/log/after333/audit`, `/var/lib/after333/live-battle-results`, `/home/ubuntu/after333-upload`) 구성.
  - 암호화 보관본(`After333-ServerFiles-20261019T063129Z-f509ef8b.tar.gz.age`)에서 운영 설정(`/etc/after333/server.production.env` `0600 root`, `/etc/caddy/Caddyfile`, `after333.service`, `99-after333-production.conf`, `backup_live_database.sh` SHA-256 일치 검증 통과)을 복원하고 `PublishServer_Release.ps1` 최신 빌드(`42`개 파일)를 배포.
  - `project333_live`에 최신 암호화 백업(`After333-DB-20261115-083037-a09bd2e9.dump.age`)을 복원(`tables=34`, `migrations=25` / `0025_single_login_family`, `accounts=49`)하고 `caddy.service`(`active`) 및 `after333.service`(`active`, `static` / `Restart=no` 유지) 기동.
  - Cloudflare DNS 전환(`api`·`api-staging` → `A 3.39.162.215`, `DNS only`) 후 노트북 서버 중지(`StopLaptopServer.ps1`), Caddy Let's Encrypt 인증서 발급(`api.after333.com`, `api-staging.after333.com`) 및 `known_hosts` 새 서버 호스트 키 갱신 완료.
- **검증**:
  - `TestServerEndpoint.ps1 -BaseUrl https://api.after333.com -ExpectedRequiredClientVersion 0.1.0-dev`: `/health`, `/server/status`(`ReverseProxy / Ready=True`, `migrations=25`, `cards=61`, `ServerHeader=Kestrel`), `wss://api.after333.com/battle` 연결 통과.
  - `BackupLightsailToMybox.ps1` 1회 실측 통과(`RunId: 20261115-101747-5542108c`, `After333-DB-20261115-101747-5542108c.dump.age`, `Download / archive read / encryption round trip / drive readback: OK`, MYBOX 저장 완료).
  - 남은 권장 수동 보안 조치: Lightsail 방화벽 SSH(22)를 `Any IP`에서 본인 공인 IP(`My IP`)로 제한. (예약 해제.)

## 2026-11-15 — Lightsail → 노트북 로컬 서버·DB 이관 및 시작/종료 스크립트 구축 (AG-20261115-05)

- **요청**: 전시회 종료 후 정식 출시 전까지 AWS Lightsail 비용을 절감하기 위해, 기존 도메인(`https://api.after333.com`)을 Cloudflare Tunnel로 유지한 채 누적 Lightsail 운영 DB 데이터를 노트북 PostgreSQL로 이관하고, 노트북에서 서버를 쉽게 켜고 끄는 스크립트를 제작.
- **DB 이관 (운영 Lightsail → 노트북 로컬 PostgreSQL 18)**:
  - 기존 노트북 로컬 `project333` 사전 백업 확보: `local-pre-lightsail-restore-20261115.dump`.
  - Lightsail `project333_live` 최신 암호화 백업 획득(`RunId: 20261115-083037-a09bd2e9`, `After333-DB-20261115-083037-a09bd2e9.dump.age`, `PlaintextSha256=4FBA34786CD1C1894951539090042747BE30EC45A79048F5CAF5954A6B27DCEC`, `DriveReadbackVerified=true`, MYBOX 복제 완료) 후 복호화·해시 검증(`38,791,447` bytes) 및 노트북 `project333` DB로 `pg_restore` 완료(임시 평문 덤프 삭제 완료).
  - 복원 후 로컬 `project333` DB 확인: `tables=34`, `migrations=25`(`0025_single_login_family`), `accounts=49`.
- **추가 스크립트**:
  - `Server/Project333.PvpServer/Tools/StartLaptopServer.ps1`: `%LOCALAPPDATA%\After333\Server\DeploymentSettings-20260909.clixml`의 DPAPI 암호화 설정(`PROJECT333_DB_CONNECTION`, `PROJECT333_PUBLIC_SERVER_URL=https://api.after333.com`, Google 인증, LevelPlay 등)을 인메모리로 읽어 노트북 서버(`http://127.0.0.1:7333`)를 전경(`Ctrl+C` 종료) 또는 `-Background`(Release 빌드 → `Project333.PvpServer.exe` 실행 + 준비 대기 + 상태 파일/로그 관리)로 실행하고 `-PrintOnly` 사전 점검(PostgreSQL 연결·`Cloudflared` 서비스 상태·포트 점유) 제공. 비밀값은 CLI 인자·로그에 남기지 않음.
  - `Server/Project333.PvpServer/Tools/StopLaptopServer.ps1`: 상태 파일 및 `7333` 포트 리스너 프로세스(`Project333.PvpServer`)를 검증 후 안전 종료하고 `Cloudflared` / `postgresql-x64-18` 서비스는 유지.
- **검증**:
  - `StartLaptopServer.ps1 -PrintOnly`: DPAPI 설정·`PostgresReach=True`·`CloudflaredSvc=Running`·Google/RewardedAds 구성 확인.
  - `StartLaptopServer.ps1 -Background` → `TestServerEndpoint.ps1 -BaseUrl http://127.0.0.1:7333 -ExpectedRequiredClientVersion 0.1.0-dev`(`/health`, `/server/status` `ReverseProxy / ready=True / warnings=0`, `migrations=25`, `cards=61`, `ws://127.0.0.1:7333/battle`) → `StopLaptopServer.ps1`(`Port7333ListenersAfterStop=0`) 전체 왕복 검증 통과.
- **남은 외부 수동 절차(사용자 직접 수행)**: Cloudflare DNS `api.after333.com`을 Lightsail IP에서 기존 Cloudflare Tunnel CNAME으로 전환 후, `https://api.after333.com/server/status`가 노트북 서버에 연결되는지 확인하고 AWS Lightsail 인스턴스 삭제·고정 IP 해제 및 예약 작업(`After333-Encrypted-DB-Backup`) 로컬 DB 전환. (예약 해제.)

## 2026-11-15 — 드래그 공격 중 빨간색 포물선 화살표 애니메이션 추가 (AG-20261115-04)

- **요청**: 전투 씬(`Battle_VSlice`)에서 드래그 공격 중 출발지(공격 아군 소환물 타일)에서 목적지(현재 터치/드래그 위치)까지 포물선을 그리는 빨간색 화살표 애니메이션 표시.
- **수정**:
  - `DragAttackArrowView.cs`(및 `.meta`): `ScreenSpaceOverlay`(`sortingOrder = 4960`, `1920x1080` `ScaleWithScreenSize`, `blocksRaycasts = false`, `raycastTarget = false`) 기반의 포물선 화살표 뷰를 추가했다. 출발 타일 중심과 현재 드래그 화면 좌표를 2차 베지어 포물선(`P1` 상향 아치)으로 연결하고, 출발 링(`OriginRing`), 포물선 접선을 따라 연속 흐르는 빨간 셰브론 세그먼트 12개(`Segment_00`~`11`, `FlowCyclesPerSecond = 1.45f`), 그리고 터치 끝점에서 접선 각도와 맥동 스케일을 반영하는 빨간 화살촉(`ArrowHead`, 합법 타깃 호버 시 강조)을 매 프레임 `Time.unscaledTime` 기준으로 애니메이션한다.
  - `BattlePlayerInputController.cs`: `HandleTileDragStarted` / `HandleTileDragged` / `LateUpdate`(`RefreshActiveDragAttackArrow`)에서 `DragAttackArrowView`를 표시·갱신하고, `ClearUnitAttackDragState()` 및 `OnDestroy()`에서 즉시 숨김/정리하도록 연결했다.
  - `BattlePlayerInputControllerTests.cs`: `DragToAttack_ShowsAnimatedRedParabolicArrowFromSourceToPointer_AndHidesOnEndOrCancel` 테스트를 추가해 포물선 상향 아치, 빨간색 색상, 애니메이션 위상 진행, 레이캐스트 비차단, 드래그 취소/종료 시 숨김과 공격 실행을 검증했다.
- **검증**:
  - 격리 Unity 6000.3.12f1 EditMode `BattlePlayerInputControllerTests` + `FirewallDragPreviewTests` **67/67 통과**(`TempBuild/DragAttackArrow_20261115/editmode.xml`).
  - 대상 파일 `git diff --check` 경고 없음. (클라이언트 앱 빌드 시 반영, 서버/DB/씬 YAML 변경 없음. 예약 해제.)

## 2026-11-15 — 전투 씬(`Battle_VSlice`) 소환물 → 상대 소환물 드래그 공격 추가 (AG-20261115-03)

- **요청**: 기존 탭-탭 공격(내 소환물 타일 터치 → 상대 소환물 타일 터치)을 유지하면서, 공격하려는 내 소환물 타일을 누른 채 상대 소환물 타일로 드래그해 놓으면 공격하는 방식을 추가.
- **수정**:
  - `TileView.cs`: `DragStarted`, `Dragged`, `DragEnded`, `DragCancelled` 이벤트 및 `NotifyDragStarted` / `NotifyDragged` / `NotifyDragEnded` / `NotifyDragCancelled` 메서드 추가.
  - `TileLongPressRelay.cs`: `IBeginDragHandler`, `IDragHandler`, `IEndDragHandler` 구현(`PointerEventData.InputButton.Left`만 허용), 길게 누르기 미리보기가 열린 뒤 또는 즉시 드래그 시 미리보기를 닫고(`HidePreviewAndResetState`) 드래그 종료 시 후속 클릭 오동작을 막으며(`_suppressCurrentPressClick`), 비활성화 시 `NotifyDragCancelled()` 호출.
  - `BattlePlayerInputController.cs`:
    - `RebindViews()`/`UnbindViews()`에서 아군 타일(`PlayerTileViews`) 드래그 이벤트 구독/해제, `OnDisable()`·`ClearUnitSelection()`에서 드래그 공격 상태 정리.
    - `HandleTileDragStarted` / `HandleTileDragged` / `HandleTileDragEnded` / `HandleTileDragCancelled` 및 `HighlightDragAttackTargets` 구현: `Main` 페이즈·아군 턴·비-`IsBusy`·핸드 카드 드래그/로봇 합체 선택 모드가 아닐 때 공격 가능한 아군 소환물(`CanOccupantAttack`)에서 드래그를 시작해 공격 타일(`Selected`), 합법 적 대상(`AttackTarget`), 호버 대상(`DragHoverTarget`)을 강조하고, 점유된 상대 타일 위에서 놓으면 `TryAttackWithPlayerOccupant`로 공격 실행(비점유/아군/영역 밖 해제 시 선택·강조만 깨끗이 취소).
    - 공용 화면 좌표 타일 조회 `ResolveHoveredTileView`를 추출해 `ResolveLegalDragHoverTile`과 `ResolveLegalAttackDragTarget`·해제 대상 탐색에 재사용.
  - `BattlePlayerInputControllerTests.cs`: 기존 탭-탭 공격 유지, 드래그 타깃 강조 및 전열 차단/해제 공격 실행, 빈 적/아군/보드 밖 드래그 취소 후 후속 탭 공격, 소환후유증/건물/상대 턴/`IsBusy` 차단, `TileLongPressRelay` 좌/우클릭 구분·미리보기 해제·클릭 억제 및 후속 탭 선택 회귀 테스트 추가.
- **검증**:
  - 격리 Unity 6000.3.12f1 EditMode `BattlePlayerInputControllerTests` + `FirewallDragPreviewTests` **66/66 통과**(`TempBuild/DragAttackFix_20261115/editmode.xml`).
  - 대상 4개 파일 `git diff --check` 경고 없음. (클라이언트 앱 빌드 시 반영, 서버/DB/씬 YAML 변경 없음. 실기기·PlayMode 조작 확인은 사용자 환경 필요. 예약 해제.)

## 2026-11-15 — PvP 매칭/재접속 진입 시 `Battle_VSlice`에 `NO ACTIVE BATTLE.`·항복 버튼 없음 상태로 고립되던 버그 원인 분석 및 수정 (AG-20261115-02)

- **원인**:
  1. **직접 원인 (`OnlineBattleConnectionTester.HandleEnvelope(StateView)` / `ApplyStateView`)**: `BattleBootstrapper.StartOnlineMatchmakingBattleWithDeckCardIds`의 `Battle_VSlice` 직접 연결/재접속 경로에서 `ApplyStateView(envelope.StateView)`가 `BattleStateViewProjector.CreateLocalPerspectiveState` 등의 예외를 삼킨 뒤 `_currentProjectedBattleState == null`로 남겨 두어도, `HandleEnvelope`가 무조건 `_hasReceivedFirstStateView = true`를 설정하고 `HidePvpMatchmakingOverlay()`를 호출해 매칭 오버레이를 닫았다. 이 결과 `BattleBootstrapper.CurrentBattleState == null` 및 `HasAuthoritativeBattleState == false`가 되어 화면에는 `NO ACTIVE BATTLE.`, 자원 `0 0 0 0`, 마스터 없음, `"• 전투 기록이 없습니다."`, `END` 버튼만 보이고 `게임 메뉴`의 `게임 항복` 버튼(`CanPlayerSurrender`)도 사라졌다. 한편 서버 전투 자체는 살아 있어 이후 재접속 시 정상 플레이로 복구되었다.
  2. **수신 전 소켓 실패 및 종료 세션 재바인딩 허점**: `DrainQueuedMessages()`에서 첫 `StateView` 전 `ConnectionClosed`/`Error` 발생 시 토스트만 띄우고 `ShowPvpMatchmakingFailureIfNeeded()`를 호출하지 않아 오버레이가 무한 대기로 남을 수 있었고, `BattleBootstrapper`가 `TryAttachToBattle` 실패 후 종료 중인 `OnlineBattleSessionCoordinator`의 `OnlineBattleConnectionTester`를 같은 프레임 `FindObjectsByType`으로 재할당할 여지도 있었다. (제보 시각 `2026-11-09 09:25 KST`·빌드 `20261108-224542-5f826052`(`85ab1ec`) 기준으로는 `AG-20261110-01` 이전의 소켓/세션 정리 누락도 함께 존재했다.)
- **수정**:
  - `OnlineBattleConnectionTester.cs`: `ApplyStateView` 반환값을 `bool`로 바꾸고 `CreateLocalPerspectiveState` 실패 또는 첫 화면 표시 실패 시 `_currentProjectedBattleState`와 `_hasReceivedFirstStateView`를 오염시키지 않고 `PvpMatchmakingOverlay`를 유지한 채 실패 안내·돌아가기 버튼(`ShowPvpMatchmakingFailureIfNeeded`)을 표시하도록 수정했다. `DrainQueuedMessages()`의 초기 `ConnectionClosed`/`Error`도 `HandlePreStateTransportFailure`로 오버레이 실패 상태를 표시하도록 통일하고 `IsDisposing`/`MarkDisposing()`를 추가했다.
  - `OnlineBattleSessionCoordinator.cs`: `_isDisposing` 플래그와 `MarkAndDestroySessionObject()`를 도입해 종료/취소 즉시 `IsDisposing` 표시 및 싱글턴 해제를 수행하고 EditMode에서의 `DontDestroyOnLoad`/`Destroy` 호출을 PlayMode 가드로 보호했다.
  - `BattleBootstrapper.cs`: `StartOnlineMatchmakingBattleWithDeckCardIds`에서 `TryAttachToBattle` 실패 시 종료 세션을 정리한 뒤 새 연결 테스터를 사용하도록 하고 `AutoAssignOnlineConnectionTester`가 `IsDisposing` 테스터를 건너뛰며 `ShowOnlineToast`가 비활성 `MonoBehaviour`에서 코루틴을 시작하지 않도록 가드했다.
  - `OnlineBattleConnectionTesterTests.cs`: `StateView` 투영 실패 시 오버레이 유지·`HasAuthoritativeBattleState == false` 확인, 첫 `StateView` 전 연결 종료 시 오버레이 `"돌아가기"` 전환 확인, `DisposeEndedSession` 후 `AutoAssignOnlineConnectionTester` 건너뛰기 회귀 테스트 3건을 추가했다.
- **검증**:
  - 격리 Unity 6000.3.12f1 EditMode 5개 클래스(`OnlineBattleConnectionTesterTests`, `OnlineBattleCancellationTests`, `OnlineBattleReconnectLaunchTests`, `OnlineBattleGatewayTests`, `TutorialOnlineSessionIsolationTests`) **72/72 통과**(`TempBuild/PvpBattleEmptyStateFix_20261115/editmode.xml`).
  - 대상 4개 파일 `git diff --check` 경고 없음. (서버 파일 변경 없음. 실기기·클라이언트 앱 재빌드 확인은 사용자 환경 필요. 예약 해제.)

## 2026-11-15 — 반복 PvP 매칭 시 두 기기가 10초 넘게 매칭되지 않던 버그 원인 분석 및 수정 (AG-20261110-01)

- **원인**:
  1. **클라이언트 소켓 정리/대기 버그**: 이전 PvP 전투 종료 후 `Draft_VSlice`로 복귀할 때 `OnlineBattleSessionCoordinator`가 이전 전투 WebSocket을 닫지 않고 유지하고 있었고, 다음 매칭을 누르면 `DraftSceneController.BeginPvpMatchmakingInDraft`가 먼저 `"상대를 찾는 중입니다..."` 오버레이를 띄운 뒤 `OnlineBattleConnectionTester.ConnectForPvpMatchmaking`이 `await DisconnectAsync()`를 호출했다. 이때 `WebSocketBattleMessageSender.DisconnectAsync()`가 백그라운드 `ReceiveLoopAsync`의 `ReceiveAsync`와 겹친 상태에서 타임아웃 없는 `_socket.CloseAsync(..., CancellationToken.None)`를 호출해(특히 모바일/태블릿의 유휴·반개방 소켓에서) 무한/장시간 대기하면서 `ConnectAsync()`로 넘어가지 못하는 경우가 발생했다. 또한 `DisconnectAsync()`가 끝나기 전에 이벤트 핸들러/큐/재접속 기본값이 정리되지 않았고, 취소 후 지연 연속 실행을 막는 연결 요청 세대 가드도 없었다. (사용자가 양쪽에서 취소를 누르면 두 번째 `DisconnectAsync`가 예외로 소켓을 폐기하고 `OnlineBattleSessionCoordinator`를 `Destroy`해 다음 매칭이 즉시 성공함.)
  2. **서버 대기방 DB/메모리 불일치 경합**: 대기 취소/끊김 시 `BattleMessageReader.ReadTextAsync`가 `finally`의 DB 정리(`DisconnectBattleConnectionAsync`)보다 먼저 WebSocket Close 응답을 보내고, `ResolveMatchForQueueAsync`는 DB의 `pvp_match_connections.connection_status='active'` / `pvp_match_reservations`만 신뢰해 인메모리 `BattleSessionManager`에서 이미 닫히거나 분리된 대기 연결을 걸러내지 못했다. 그 결과 죽은 대기 연결이 DB 대기방의 `o.count`를 채우거나 상대를 빈 대기방에 배정해 두 기기가 서로 다른 `1/2` 방에 갇힐 수 있었다.
- **수정**:
  - **클라이언트**:
    - `WebSocketBattleMessageSender.cs`: `DisconnectAsync()`에서 `CancellationToken.None` 기반 `CloseAsync` 대신 `CloseOutputAsync` + 1.5초(`DisconnectCloseTimeout`) 제한 대기를 적용하고 의도적 종료 중 `ErrorReceived` 오발생을 차단했다.
    - `OnlineBattleConnectionTester.cs`: `DisconnectAsync()` 시 즉시 이벤트 핸들러를 분리·대기 큐를 비우고(`DetachSender`/`ClearQueuedTransportMessages`), 연결 요청 세대(`_connectRequestGeneration`)로 취소·재요청 후 늦은 `ConnectAsync` 진행을 막았으며, 새 연결 시작 시 `_defaultAutomaticallyReconnectDuringBattle` 복원과 `ResetPresentationStateForNewConnection()`의 좌석/큐 초기화를 추가했다.
    - `OnlineBattleSessionCoordinator.cs`·`BattleBootstrapper.cs`: 전투 종료 후 `Draft_VSlice` 복귀(`ReturnToDraftSceneAfterDelay`, `ReturnFromUnavailableOnlineBattle`) 시 기존 전투 WebSocket 연결을 정상 종료하고 `DisposeEndedSession()`으로 종료된 세션을 정리하도록 했다.
  - **서버**:
    - `BattleSession.cs`·`BattleSessionManager.cs`: `HasOpenConnectionForAccount`, `HasOpenConnectionInMatch`, `CanJoinWaitingMatchInMemory`, `SnapshotDeadWaitingConnectionsForAccount`를 추가했다.
    - `PvpMatchReservations.cs`: `PvpMatchmakingLivenessProbe`와 `PruneDeadWaitingStateAsync`, `ReleaseReservationsForConnectionAsync`를 추가해 `ResolveMatchForQueueAsync`가 DB 자문 락(`pg_advisory_xact_lock`) 안에서 인메모리상 이미 닫힌 대기 연결·예약을 먼저 정리하고 아직 시작되지 않은 라이브 대기방만 후보로 매칭하도록 했다.
    - `Program.cs`: `liveBattleConnections` 추적, `JoinMatch` 진입(`accountJoinLease` 내부) 시 계정의 닫힌 미시작 대기 연결 선제 정리, `matchmakingLivenessProbe` 전달, `ResolveMatchForQueueAsync` 예외/취소 시 `ReleaseReservationsForConnectionAsync` 보조 정리를 추가했다.
- **검증**:
  - `.NET 8` 서버 Release 빌드 오류 0.
  - `Project333.AiChecks --opening-gold-only` 통과.
  - 격리 PostgreSQL 18 + 루프백 서버 `RunIsolatedRunAuthorityChecks.ps1` **132개 항목 + 재시작/tombstone 검증 통과**(신규 `MatchmakingReservationChecks`의 stale DB 대기 연결 정리 + 2계정 3라운드 연속 취소/재매칭 실제 WebSocket 검증 포함).
  - 격리 Unity 6000.3.12f1 EditMode 5개 클래스(`OnlineBattleConnectionTesterTests`, `OnlineBattleCancellationTests`, `OnlineBattleReconnectLaunchTests`, `OnlineBattleGatewayTests`, `TutorialOnlineSessionIsolationTests`) **69/69 통과**(`TempBuild/PvpMatchmakingFix_20261115/editmode_v2.xml`, 반개방 무응답 서버 상대 1.5초 제한 `DisconnectAsync` 테스트 포함).
  - 반영 범위: 클라이언트(앱 재빌드 시 반영) + 서버(재배포 필요), DB 마이그레이션 없음. 실기기/운영 배포 확인은 미수행(사용자 환경 필요). 예약 해제.

## 2026-11-09 — 전투 씬(`Battle_VSlice`) `CombatLogText`를 아군 타일 이미지 오른쪽 및 상대 핸드 아래에 배치 (AG-20261109-05 / AG-20261109-06)

- **원인/요청**: 전투 씬(`Battle_VSlice`)에서 `CombatLogText`가 아군 타일들의 타일 이미지(`TileBackground`) 오른쪽에 놓이면서 동시에 상대 핸드(`OpponentHandPresenter`) 바로 아래에 배치되도록 조정 요청.
- **수정**:
  - `OpponentHandPresenter.cs`에 상대 핸드 카드 하단까지의 상단 기준 거리 프로퍼티(`CardBottomDistanceFromTop = _topPadding + _cardSize.y`)를 추가했다.
  - `TileTextView.cs`에 `GetTileImageRectTransform()`(`TileBackground` 우선)을 추가하고, `BoardPresenter.cs`에 아군 타일 이미지들의 가장 오른쪽 끝 월드 좌표를 계산하는 `TryGetPlayerTilesRightEdgeWorldPosition(out Vector3 rightEdgeWorldPosition)`을 추가했다.
  - `CombatLogTextView.cs`에 `ApplyRightOfPlayerTilesBelowOpponentHandLayout()`(및 런타임 `LateUpdate` 추적)을 구현해 `CombatLogScrollArea`(또는 `CombatLogText`)를 상단-좌측 피벗(`anchorMin = anchorMax = (0.5f, 1f)`, `pivot = (0f, 1f)`)으로 두고, 가로 시작점(`anchoredPosition.x`)은 아군 타일 이미지 우측 끝 + `_spacingRightOfPlayerTiles`(`20f`, 1080p 기준 `-260f`), 세로 상단(`anchoredPosition.y`)은 상대 핸드 하단 아래(`-(CardBottomDistanceFromTop + _spacingBelowOpponentHand)`, 기본 `-151.5f`)에 맞추도록 수정했다. `Assets/Battle_VSlice.unity`의 `CombatLogText`(`1357616571`)와 `CombatLogTextView`(`829115347`) 직렬화 값도 동일하게 동기화했다.
- **검증**: 격리 Unity 6000.3.12f1 EditMode `CombatLogAttackPreviewTests` **41/41 통과**(신규 `CombatLogTextViewPositionsScrollAreaRightOfPlayerTileImagesAndBelowOpponentHand` 포함, `TempBuild/CombatLogRightOfPlayerTiles_20261109/editmode.xml`). 클라이언트 앱 빌드 시 반영되며 서버/DB 변경 없음. 예약 해제.

## 2026-11-09 — 시작 화면(`GameStart_VSlice`) 게임 시작 버튼의 `'-3'`과 티켓 아이콘 사이 여백 제거 (AG-20261109-04)

- **원인/요청**: 시작 화면의 게임 시작 버튼(`"게임 시작 (-3 [티켓아이콘])"`)에서 `'-3'` 뒤의 공백과 `Label`의 `BestFit`+`HorizontalOverflow.Overflow` 조합으로 인해 텍스트 실제 렌더링 크기(`16pt`)와 측정 너비(`34pt`)가 어긋나 `'-3'`과 티켓 아이콘 사이에 큰 여백이 발생했다.
- **수정**: `GameStartSceneController.cs`에서 접두 텍스트의 끝 공백을 제거(`"게임 시작 (-3"`)하고, 티켓 아이콘 표시 중에는 `resizeTextForBestFit = false` 및 확정 `effectiveFontSize`를 앞 라벨(`TextAnchor.MiddleRight`)과 닫는 괄호 라벨(`TextAnchor.MiddleLeft`)에 직접 지정하며 `preferredWidth` 기준으로 `gapBeforeIcon = 0f`, `gapAfterIcon = 0f`에 맞춰 밀착 배치하도록 수정했다.
- **검증**: 격리 Unity 6000.3.12f1 EditMode `GameStartRewardRecoveryTests` **10/10 통과**. 클라이언트 앱 빌드 시 반영되며 서버/DB 변경 없음. 예약 해제.

## 2026-11-09 — 신규 계정 생성 시 기본 게임 티켓 3개 지급 (AG-20261109-03)

- **요청**: 새로 생성한 계정이 기본적으로 게임 티켓 3개(1런 시작 분량)를 보유한 채 생성되도록 변경.
- **수정**: `GuestAuthService.cs`(`Server/Project333.PvpServer/Auth/GuestAuthService.cs`)에 `public const int DefaultNewAccountTickets = 3;`을 정의하고, Game ID 회원가입(`RegisterGameIdAsync`)과 Google 신규 계정 생성(`AuthenticateGoogleAsync`)에서 `PROJECT333_NEW_ACCOUNT_TICKETS`의 기본값을 `0`에서 `DefaultNewAccountTickets`(`3`)으로 변경했다. `docs/meta_rules.md`와 `SingleLoginSessionChecks.cs`도 함께 갱신했다.
- **검증**: `.NET 8` 서버 Release 빌드 오류 0, 격리 PostgreSQL 18 + 루프백 서버 `RunIsolatedRunAuthorityChecks.ps1 -SingleLoginOnly` **14/14 통과**(신규 계정 기본 티켓 3개 검증 포함). 운영 반영 시 서버 재배포 필요(만약 운영 환경 파일 `/etc/after333/server.production.env`에 `PROJECT333_NEW_ACCOUNT_TICKETS=0`이 명시되어 있다면 제거 또는 `3`으로 변경), DB 마이그레이션 없음. 예약 해제.

## 2026-11-09 — 덱 빌딩 씬(`DeckBuilding_VSlice`) 현재 덱 목록 `CardName`에서 `'- '` 접두사 제거 (AG-20261109-02)

- **요청**: 덱 빌딩 씬의 현재 덱 목록 `CardName`이 `'- 1x 레드 드래곤'`처럼 표시되던 것에서 `'- '`를 제거해 `'1x 레드 드래곤'`으로 표시되도록 변경.
- **수정**: `DraftDeckListFormatter.BuildNameAndCostRows`(`Assets/Project333/Runtime/Presentation/Draft/DraftDeckListFormatter.cs`)에서 `BuildDeckListText`에 전달하던 `linePrefix`를 `"- "`에서 `string.Empty`로 변경하고, `DeckListCardHoldPreviewTests.NameCostColumns_ShowOnlyGroupedNamesAndRightAlignedCosts`의 기대값을 갱신했다.
- **검증**: 격리 Unity 6000.3.12f1 EditMode `DeckListCardHoldPreviewTests` **35/35 통과**. 클라이언트 앱 빌드 시 반영되며 서버/DB 변경 없음. 예약 해제.

## 2026-11-09 — 시작 화면(`GameStart_VSlice`) 게임 시작 버튼의 `'Tickets'` 텍스트를 게임 티켓 아이콘 이미지로 대체 (AG-20261109-01)

- **요청**: 게임 시작 씬에서 새 런을 시작할 때 표시되는 `'게임 시작 (-3 Tickets)'` 버튼 문구에서 `'Tickets'` 텍스트를 게임 티켓 아이콘 이미지(`ServerTicketIcon128`)로 대체.
- **수정**: `GameStartSceneController.cs`에서 새 런 시작 조건(`ShouldShowStartButtonTicketCost() == true`)일 때 `_startGameButtonLabel`에 `"게임 시작 (-3 "`를 표시하고, 같은 버튼 안에 `StartButtonTicketIcon`(`AccountWalletView.TicketResourcePath` = `"Project333/UI/ServerTicketIcon128"`)과 닫는 괄호 `StartButtonClosingParenLabel`(`")"`)을 인라인 중앙 정렬로 배치하도록 `RefreshStartButtonLabelPresentation`을 추가했다. 이어하기·보상 확인/수령·튜토리얼 연습(`GameStartSceneController.TutorialPractice.cs`) 상태에서는 티켓 아이콘과 닫는 괄호를 숨기고 단일 텍스트 라벨만 표시한다.
- **검증**: 격리 Unity 6000.3.12f1 EditMode `GameStartRewardRecoveryTests` **10/10 통과**(신규 `StartButtonTicketCostPresentationReplacesTicketsTextWithTicketSprite` 포함). 클라이언트 앱 빌드 시 반영되며 서버/DB 변경 없음. 예약 해제.

## 2026-11-08 — 시작 화면(`GameStart_VSlice`) `ServerSettingsPanel` 기본 비활성화 처리 (AG-20261108-05)

- **요청**: 시작 화면(`GameStart_VSlice`)에서 `ServerSettingsPanel`이 보이지 않도록 숨김 처리.
- **수정**: `GameStartSceneController.cs`에 `[SerializeField] private bool _showServerSettingsPanel;`(기본 `false`)을 추가하고 `RefreshServerSettingsPanelUi` 및 `ApplyServerSettingsPanelVisual`에서 `_showServerSettingsPanel && _useServerAccount`일 때만 활성화되도록 변경했으며, `Assets/GameStart_VSlice.unity`의 `ServerSettingsPanel` GameObject `m_IsActive: 0` 및 `_showServerSettingsPanel: 0`을 반영했다.
- **검증**: 격리 Unity 6000.3.12f1 EditMode `AccountLoginGateLayoutTests` **9/9 통과**. 클라이언트 앱 빌드 시 반영되며 서버/DB 변경 없음. 예약 해제.

## 2026-11-08 — 튜토리얼 승리 직후 두 대사에서 개방방주 대사창 화면 하단 배치 (AG-20261108-04)

- **요청**: 튜토리얼 5단계 전투 승리 직후 "잘했네! 상대 마스터를 쓰러뜨리고 승리했군."(TutorialCue.PracticeVictory)과 "실제 골드 던전이라면 승리 보상을 받겠지만, 튜토리얼에서는 계정의 골드나 전적을 바꾸지 않네."(TutorialCue.PracticeVictoryIsolation) 두 대사가 나올 때 화면 중앙의 승리 애니메이션을 가리지 않도록 개방방주 대사창을 화면 아래쪽으로 이동.
- **수정**: TutorialSceneController.BattlePractice.cs의 RefreshBattlePracticeDialogueLayout에서 현재 표시 중인 대사의 큐가 TutorialCue.PracticeVictory 또는 TutorialCue.PracticeVictoryIsolation일 때도 카드 미리보기와 동일하게 대사창((.24f, .018f) ~ (.77f, .19f))과 초상화((.155f, .008f) ~ (.235f, .18f))를 화면 하단에 배치하도록 수정.
- **검증**: 격리 Unity 6000.3.12f1 EditMode TutorialCombatBattleTests **12/12 통과**(승리 두 대사 하단 배치 검증 포함, TempBuild/TutorialVictoryDialogueLayout_20261108/editmode.xml). 클라이언트 앱 빌드 시 반영되며 서버/DB 변경 없음. 예약 해제.

## 2026-11-08 — 튜토리얼 스켈레톤 아처 빨간색 활 문양 설명 대사 추가 및 챕터 6 시작 인덱스 동기화 (AG-20261108-03)

- **요청**: 튜토리얼 5단계 무기 색깔별 데미지 설명(TutorialCue.DamageTypeColor) 다음 단계로 스켈레톤 아처 카드 미리보기 창과 빨간색 활 문양 하이라이트를 유지하면서 "스켈레톤 아처는 빨간색 활 문양이니까 원거리 공격 유닛이고, 일반 공격시 물리 데미지를 입힌다는 뜻이지." 대사를 추가.
- **수정**: TutorialSession.cs의 DamageTypeColor 대사 직후에 동일 TutorialCue.DamageTypeColor를 갖는 새 TutorialStep을 추가하고 SixthChapterStep을 108 → 109로 동기화했으며, docs/tutorial_script_ko.md도 함께 갱신했다.
- **검증**: 격리 Unity 6000.3.12f1 EditMode 3개 클래스(TutorialSessionTests 40/40, TutorialCombatBattleTests 12/12, TutorialUpgradePracticeTests 4/4) **56/56 통과**(TempBuild/TutorialArcherDamageTypeStep_20261108/editmode.xml). 클라이언트 앱 빌드 시 반영되며 서버/DB 변경 없음. 예약 해제.

## 2026-11-08 — 튜토리얼 소환물 미리보기 실습을 아군 스켈레톤 아처 전용으로 변경 (AG-20261108-02)

- **요청**: 튜토리얼 5단계 소환물 미리보기 실습(TutorialAction.PreviewOccupant)의 대사를 "소환물을 꾹 누르면 카드와 현재 상태를 자세히 볼 수 있네. 소환된 우리 스켈레톤 아처를 길게 눌러보게."로 변경하고, 초록색 하이라이트와 길게 누르기 완료 판정을 모든 소환물이 아닌 소환된 아군 스켈레톤 아처(TutorialCombatBattle.ArcherTile)에만 적용.
- **수정**: TutorialSession.cs의 대사 및 docs/tutorial_script_ko.md 갱신, TutorialSceneController.CombatPractice.cs에서 PreviewOccupant 하이라이트를 PracticeTile(TutorialCombatBattle.ArcherTile) 단독 표시로 제한, BattleBootstrapper.TutorialCombatPractice.cs의 TutorialOccupantPreviewReleased 및 OnCombatPreviewReleased에서 	ile.OwnerId == PlayerId.Player && tile.CurrentOccupant?.CardId == "SkeletonArcher"일 때만 실습이 완료되도록 수정.
- **검증**: 격리 Unity 6000.3.12f1 EditMode TutorialCombatBattleTests **12/12 통과**(신규 PreviewOccupantRequiresPlayerSkeletonArcherAndIgnoresOtherOccupants 포함, TempBuild/TutorialArcherPreview_20261108/editmode.xml). 클라이언트 앱 빌드 시 반영되며 서버/DB 변경 없음. 예약 해제.

## 2026-11-08 — 튜토리얼 불필요 대사 2줄 제거 및 챕터 시작 인덱스 동기화 (AG-20261108-01)

- **원인/요청**: 사용자 요청으로 TutorialSession.cs의 빈 문자열 대사(Line 43)와 전투 골드 자원 중복 설명("새로운 전투가 시작되면 전투 자원도 새로 시작하네.", Line 98) 2개 항목 제거.
- **수정**: TutorialSession.cs의 Steps 배열에서 해당 2줄을 제거하고, 챕터 시작 인덱스 상수(FirstChapterStep=4, SecondChapterStep=14, ThirdChapterStep=29, FourthChapterStep=44, FifthChapterStep=69, SixthChapterStep=108)를 단계를 맞추어 동기화.
- **검증**: 격리 Unity 6000.3.12f1 EditMode 4개 클래스(TutorialSessionTests 40/40, TutorialCombatBattleTests 11/11, TutorialResourceBattleTests 6/6, TutorialUpgradePracticeTests 4/4) **61/61 통과**(TempBuild/TutorialStepSync_20261108/). 클라이언트 앱 빌드 시 반영되며 서버/DB 변경 없음. 예약 해제.
## 2026-11-07 — 튜토리얼 마나의 샘(건물) 이동 시도 시 이동 불가 안내창(토스트) 표시 누락 수정 (AG-20261107-02)

- **원인**: 튜토리얼 5단계에서 전열 차단 공격 시도(`TryAttackWithPlayerOccupant`)는 `catch (Exception ex)`에서 `if (_tutorialBattleEntry) ShowCommandErrorToast(ex.Message);`를 호출해 공통 오류 안내창을 띄웠으나, 이동 처리(`TryMovePlayerOccupant`)의 `catch (Exception ex)`에는 해당 호출이 빠져 있어 건물인 마나의 샘(`ManaPond`)을 이동 시도(`TutorialAction.AttemptBuildingMove`)할 때 `MoveService.Move`의 `"이 유닛은 이동 불가능합니다."` 예외 메시지가 화면 안내창으로 표시되지 않았다.
- **수정**: `BattleBootstrapper.TryMovePlayerOccupant`의 `catch (Exception ex)` 블록에서도 `if (_tutorialBattleEntry) ShowCommandErrorToast(ex.Message);`를 호출하도록 추가하고, `BattlePlayerInputController.HandleTileClicked`에서 이동 실패 후 해당 소환물이 더 이상 행동할 수 없는 상태(`!CanOccupantAct`)가 되면 선택 강조(`ClearUnitSelection`)도 함께 해제하도록 보완했다.
- **검증**: 격리 Unity 6000.3.12f1 EditMode `TutorialCombatBattleTests` **11/11 통과**(신규 `AttemptBuildingMoveShowsCommandErrorToastAndCompletesPracticeAction` 포함, `TempBuild/TutorialBuildingMoveToast_20261107/editmode.xml`). 클라이언트 전용 연출/UI 수정이므로 사용자 앱 재빌드만 필요하며 서버 재배포·DB 마이그레이션은 불필요하다. 예약 해제.

## 2026-11-07 — 파이어볼로 원자력 발전소 파괴 시 모든 소환물에 파이어볼 애니메이션이 재생되던 버그 수정 (AG-20261107-01)

- **원인**: `BattleBootstrapper.PlaySpellEffectAnimationSequence`는 프레임 기반 마법 이펙트(`FireboltSpellEffectId = "firebolt"`)를 재생할 때 `request.SpellEffectTargets`가 비어 있으면 `request.Impacts`의 모든 타일에 마법 이펙트를 재생하도록 되어 있었다. 기존에는 단일 대상 마법인 파이어볼(`firebolt`) 사용 시 `request.SpellEffectTargets`를 채우지 않았기 때문에, 피 1인 원자력 발전소(`NuclearPowerPlant`)를 파이어볼로 파괴하면 같은 이벤트 묶음에서 발생한 원자력 발전소 파괴 광역 피해(양측 전장 모든 소환물 고정 피해 30) 대상들이 모두 `request.Impacts`에 포함되어 양측 전장의 모든 소환물에 파이어볼 애니메이션이 재생됐다.
- **수정**: `BattleBootstrapper.cs`의 온라인(`BuildOnlineImpactAnimationRequest`)과 로컬/AI(`BuildImpactAnimationRequest`, `TryPlayCardOnBoard`, `RunAiTurnSequence`) 경로에서 `SpellEffectId == FireboltSpellEffectId`일 때 파이어볼이 실제로 지정·타격한 타일(`sourceEvent.TargetCoord` 또는 `BattleValueChangeCause.Spell` 팝업 좌표)만 `request.SpellEffectTargets`에 기록하도록 수정했다. 이로써 파이어볼 애니메이션은 지정한 원자력 발전소 타일에만 재생되고, 연쇄 폭발로 피해를 입은 나머지 소환물들은 피격/사망 반응과 피해 수치만 정상 표시한다.
- **검증**: 격리 Unity 6000.3.12f1 EditMode `NuclearExplosionPresentationTests.FireboltDestroyingOwnNuclearPowerPlantTargetsOnlyThePlantForFireboltAnimation` 통과(`TempBuild/FireboltNuclearPlantFix_20261107/editmode_firebolt.xml`). 클라이언트 전용 연출 수정이므로 사용자 앱 재빌드만 필요하며 서버 재배포·DB 마이그레이션은 불필요하다. 예약 해제.

## 2026-11-03 — 전투기록 해골 아이콘(`Skull.png`) 교체 및 추천 2순위(#17 자원 획득, #18 자원 소모, #19 카드 드로우, #20 카드 생성) 길게 누르기 미리보기 (AG-20261031-05)

- **해골 아이콘(`Skull.png`) 교체**: 사용자 첨부 이미지의 바깥 체크무늬 배경을 투명 처리(32bpp RGBA)해 `Assets/Project333/Resources/Project333/UI/CombatLog/Skull.png`에 반영했으며, 기존 `.meta` GUID(`b5ff22930279cfb46a948783b7a926fa`)를 그대로 유지했다.
- **#17 자원 획득(`ResourceGained`) / #18 자원 소모(`ResourceSpent`) 단독 카드 미리보기**: 화면 중앙에 효과를 발동한 출처 카드 1장을 단독 표시(`ShowSingle`; 소환물이면 직전 스냅샷/현재 보드 스탯 및 초록/빨강/흰색 색상, 마법이면 스탯 숨김).
- **#19 효과에 의한 카드 드로우(`CardDrawn`) 및 #20 카드 생성·획득(`CardGenerated`) 방향형 미리보기 + 좌석별 비공개**:
  - `출처 카드 → RightTriangle.png → 드로우/생성된 카드들(5열 격자)` 형식으로 표시(`ShowDirected`).
  - `BattleCardDrawEvent.DrawnCardId`를 도메인/서비스에 추가하되 공유 `BattleEventDto`에는 포함하지 않고 서버 내부 `_pendingCombatLogCardDrawEvents`로만 전달하며, 모든 명령/턴 경로의 마지막에서도 `#19 CardDrawn` 기록을 생성하도록 보완해 욕망의 단지 및 유산 사망 드로우까지 모두 기록한다.
  - 서버 `BattleSession.ProjectCombatLogForViewer`가 조회 좌석(`AssignedSeatId`)과 기록 주인이 다를 때 `#19 CardDrawn`과 `#20 CardGenerated`의 대상 카드 스냅샷을 **카드 뒷면(`OpponentCardBack2`, `HasCombatStats = false`)**으로 치환하고 `TargetCardId`를 비워 전송한다(내 드로우/생성은 나에게만 실제 카드를 공개하고 상대방에게는 뒷면으로 표시, 상대방의 드로우/생성은 나에게 뒷면으로 표시하고 상대방 본인에게만 공개). 로컬/튜토리얼 `TutorialCombatLogRecorder`도 동일하게 Player 카드만 공개하고 AI 카드는 카드 뒷면으로 기록한다.
- **검증**: `.NET 8` 서버 Release 빌드 오류 0, `Project333.AiChecks --combat-log-previews-only` 통과, 격리 Unity 6000.3.12f1 EditMode 5개 클래스(`CombatLogAttackPreviewTests`, `TutorialCombatLogRecorderTests`, `BattleCombatLogEntryFormatterTests`, `JarOfGreedTests`, `LegacyTests`) **188/188 통과**(`TempBuild/CombatLogResourceDraw_20261103/editmode2.xml`). 클라이언트 앱 재빌드 및 온라인 반영 시 서버 재배포 필요, DB 마이그레이션 없음. 예약 해제. [상세](docs/combat_log_attack_preview.md#자원드로우생성-전투기록-누르기-미리보기-1720번-및-해골-아이콘-교체--2026-11-03).

## 2026-10-31 — 생화학폭탄 마법 사용(#7 SpellCast) 단일 카드 미리보기 및 카드 업그레이드 전투기록(#4 UpgradeApplied) 제거 (AG-20261031-04)

- **생화학폭탄 마법카드 사용(`#7 SpellCast`) 단일 카드 표시**: `'플레이어가 생화학폭탄 마법카드를 사용했다.'` / `'상대방이 생화학폭탄 마법카드를 사용했다.'` 문장을 길게 누르면 대상 없이 **생화학폭탄 마법카드 1장만** 중앙에 표시되도록 `BattleSession.BuildSpellTargetPreviews` 및 `TutorialCombatLogRecorder`를 수정했다(이후 턴 시작에 발생하는 `#11 Damage` 피해 기록에서는 `생화학폭탄 -> 범위 내 피해 대상 전체`를 그대로 표시).
- **카드 업그레이드 강화 적용(`#4 UpgradeApplied`) 전투기록 완전 제거**: `'강화 적용: ...에 ATK+..., HP+... 부여'` 텍스트가 전투기록에 일절 나오지 않도록 서버 생성(`BattleSession.AppendCardPlayedCombatLog`), 스냅샷 복원(`BattleSession.RestoreFromPersistenceSnapshot`), 클라이언트 수신(`OnlineBattleConnectionTester.ApplyCombatLogUpdate`), 포매터(`BattleCombatLogEntryFormatter.Format`)에서 모두 제거·무시 처리했다(직렬화 호환을 위해 `UpgradeApplied = 4` enum 숫자만 보존).
- **검증**: `.NET8` 서버 Release 빌드 오류 0, `Project333.AiChecks --combat-log-previews-only` 통과, 격리 Unity 6000.3.12f1 EditMode `BattleCombatLogEntryFormatterTests` **26/26 통과**(`TempBuild/CombatLogBiochemicalAndUpgrade_20261031/editmode.xml`). 클라이언트 앱 재빌드 및 온라인 반영 시 서버 재배포 필요, DB 마이그레이션 없음. 예약 해제.


같은 checkout에서는 쓰기 담당 한 명. worktree는 문서/미커밋 내용을 자동 공유하지 않는다. 공유 문서 갱신은 통합 담당자가 순서대로 처리한다.


## 2026-10-31 — Lightsail 운영 DB 선물함 서버 골드·티켓 지급 절차 문서화 (AG-20261031-03)

Lightsail 이전 후 기존 `ManageGifts.ps1` 기본 실행이 예전 로컬 Windows DB 설정(`DeploymentSettings-20260909.clixml` → `project333`)을 바라보던 원인과, `Project333.GiftAdmin` 루프백 보안 제약을 유지하며 **SSH 로컬 포트 포워딩(`127.0.0.1:15432 -> Lightsail 127.0.0.1:5432`) + `ManageGifts.ps1 -UseEnvironmentDatabase`**로 운영 DB(`project333_live`)에 서버 골드(`-ResourceGold`)·티켓(`-Tickets`)을 지급하는 단계별 절차(`Accounts` → `Prepare` → `Preview` → `Send`)를 [docs/gift_inbox.md](docs/gift_inbox.md#lightsail-운영-dbproject333_live-선물-지급-절차--2026-10-31-갱신)와 [docs/lightsail_operations.md](docs/lightsail_operations.md#관리자-선물함-지급-서버-골드티켓)에 정리했다. 코드·서버·DB 변경 없음. 예약 해제.

## 2026-10-31 — 전투기록 #7, #8, #9, #11, #12, #14, #41 길게 누르기 미리보기 (AG-20261031-02)

- **확정 규칙**: 하스스톤 전투기록 시각화 형식을 참고해 **#7(마법 카드 사용)**, **#11(일반 공격·반격 이외의 피해 — 대안 B)** 및 연관된 **#8(공격력 증가)**, **#9(파괴 표식 부여)**, **#12(체력 회복)**, **#14(파괴 표식에 의한 파괴)**, **#41(트랩 발동)** 전투기록 문장을 0.25초 이상 길게 누를 때 시각화한다.
  1. **비대상 마법 카드**(마정석, 마정석 꾸러미, 욕망의 단지, 초소형 발전기, 보조배터리, 영약:만년설삼, 마법 증폭진 등): 화면 중앙에 카드 1장을 표시(`ShowSingle`)하되 공격력/체력 숫자는 숨기고(`HasCombatStats = false`) 하단 소유자(`플레이어`/`상대방`)만 표시.
  2. **단일 대상 카드**(대환단, 파이어볼, 천라지망, 트랩-반응장갑/아이언돔/서먼트랩/미러필드/리턴, 환술, 마나쉴드, 플라즈마쉴드, 고독 및 단일 피해/회복): 왼쪽에 출처 카드, 중앙에 `RightTriangle.png` 아이콘, 오른쪽에 대상 카드 1장 배치(`ShowDirected`). **#40 트랩 설치(`TrapInstalled`)**는 비공개 규칙상 미리보기를 열지 않으며(`HasHoldPreview = false`), 발동되어 정체가 밝혀진 **#41 트랩 발동(`TrapTriggered`)**만 표시.
  3. **다중 대상 카드**(파이어월, 생화학폭탄, 파이어스피어, 지진, 메테오, 뉴클리어, 원자력발전소, 블루드래곤, 레드드래곤, 시한폭탄 등 2장 이상): 왼쪽에 출처 카드, 중앙에 `RightTriangle.png`, 오른쪽에 대상 카드들을 **한 줄당 5장씩(`MaxTargetColumns = 5`, 예: 17장이면 5×4 격자)** 위에서부터 채우며 배치하고 대상 수의 5장 단위(`GetTargetCardScaleForCount`)로 카드 크기를 조절.
  4. **시점 스탯·색상 및 3초 결과 아이콘**: 모든 대상 소환물 카드는 전투기록 직전(`before`) 공격력/체력을 원래 값(`OriginalAttack`/`OriginalMaxHp`)과 비교해 초록/빨강/흰색으로 표시하며, 실제로 피해를 입거나 회복하거나 처치·파괴된 대상 카드 위에는 3초 동안 피해 아이콘(`DamageBurst.png` + `-N`), 체력회복 아이콘(`HealIcon.png` + `+N`), 해골 아이콘(`Skull.png`)을 표시.
- **구현 범위**: `RightTriangle.png.meta`, `HealIcon.png.meta`, `BattleCombatLogEntryDto.cs`, `CombatLogSymbolGraphic.cs`, `CombatLogAttackPreview.cs`, `CombatLogHoldTarget.cs`, `OnlineBattleConnectionTester.cs`, `TutorialCombatLogRecorder.cs`, `BattleSession.cs`, `BattleSession.Traps.cs`, `CombatLogPreviewChecks.cs`, `CombatLogAttackPreviewTests.cs`, `docs/combat_log_catalog.md`, `docs/combat_log_attack_preview.md`.
- **검증**: `.NET8` 서버 Release 빌드 오류 0, `Project333.AiChecks --combat-log-previews-only` 통과(공격 4종 + 단일 카드 17종 + 마법/피해/회복/트랩/표식 directed 미리보기·양 좌석 관점·손패 비공개·전체 JSON 복원), 격리 Unity 6000.3.12f1 EditMode `CombatLogAttackPreviewTests` **19/19 통과**(`TempBuild/CombatLogDirectedPreview_20261031/editmode.xml`). 클라이언트 앱 재빌드 및 온라인 반영 시 서버 재배포 필요, 새 DB 마이그레이션 없음. 예약 해제. [상세](docs/combat_log_attack_preview.md#마법피해회복트랩-전투기록-누르기-미리보기-7-8-9-11-12-14-41번--2026-10-31).

## 2026-10-31 — 전투기록 피해 폭발 아이콘 교체 (AG-20261031-01)

사용자 첨부 폭발 PNG(1024×1024 RGBA)를 Assets/Project333/Resources/Project333/UI/CombatLog/DamageBurst.png에 원본 그대로 추가하고 CombatLogSymbolGraphic(Symbol.Damage)에 연결했다. 기존 166×166 영역·비율·3초 표시·사용자 폰트/씬 보존. 격리 Unity 6000.3.12f1 EditMode CombatLogAttackPreviewTests **18/18 통과**(TempBuild/CombatLogDamageIcon_20261031/editmode.xml) 및 실제 렌더 캡처 확인. 앱 재빌드 필요, 서버/DB 변경 없음. 예약 해제. [편집 위치](docs/combat_log_attack_preview.md#전투기록-아이콘-교체--2026-10-30--2026-10-31).

## 2026-10-30 — 전투기록 #2, #3, #10, #21~#34 단일 카드 길게 누르기 미리보기 (AG-20261030-02)

- **확정 규칙**: #2(유닛 소환), #3(건물 건설), #10(액티브 효과 발동), #21~#34(상태 부여·해제 14종) 총 17종 전투기록 문장을 0.25초 이상 길게 누르면 중앙((0, 20))에 단일 카드 1장과 하단 소유자(플레이어/상대방)만 표시하고 두 번째 카드·검 교차·결과 마커는 숨긴다. 원래 수치(OriginalAttack/OriginalMaxHp) 대비 높으면 초록(#56F06F), 낮으면 빨강(#FF5B5B), 같으면 흰색으로 표시하며, #2·#3은 손패 당시 수치, #10은 발동 직전(`before`) 수치, #21~#34는 상태 적용/해제 직후(`after`) 수치를 기록한다.
- **구현 범위**: BattleCombatLogEntryDto.cs, CombatLogAttackPreview.cs, CombatLogHoldTarget.cs, BattleBootstrapper.CombatHistory.cs, BattleBootstrapper.cs, TutorialCombatLogRecorder.cs, BattleSession.cs, CombatLogPreviewChecks.cs, CombatLogAttackPreviewTests.cs, docs/combat_log_catalog.md, docs/combat_log_attack_preview.md.
- **검증**: .NET8 서버 Release 빌드 오류 0, Project333.AiChecks --combat-log-previews-only 통과(공격 4종 + 단일 카드 17종·양 좌석 관점·손패 비공개·전체 JSON 복원), 격리 Unity 6000.3.12f1 EditMode 3개 클래스 **49/49 통과**(TempBuild/CombatLogSinglePreview_20261030/editmode.xml). 클라이언트 앱 재빌드 및 온라인 반영 시 서버 재배포 필요, 새 DB 마이그레이션 없음. 예약 해제. [상세](docs/combat_log_attack_preview.md#단일-카드-전투기록-미리보기-2-3-10-2134--2026-10-30).

## 2026-10-30 — CombatLogIcons_20261030

사용자 첨부 해골/교차 검 PNG를 UI/CombatLog Resources에 원본 그대로 추가하고 기존 벡터 아이콘을 대체했다. 비율 유지·기존140/166영역, 피해 문양·3초 표시·사용자 글꼴/씬 유지. 동일 뷰의 피해↔해골 전환 시 텍스처 재질 갱신을 연결했다. Unity 생성 Single Sprite 메타·최대512·알파 사용. 별도 Unity6000.3.12f1/D3D11 기존 미리보기 검사 **16/16 통과**, 임포트·렌더 캡처 확인. 세션 CombatLogIcons_20261030/{import.log,tests.xml,tests.log,Captures,verification.json}에 증거. SDK 광고·실기기·앱 빌드·운영 배포/DB 미수행. 앱 재빌드 필요, 서버/마이그레이션 불필요. 예약 해제. [편집 위치](docs/combat_log_attack_preview.md#전투기록-아이콘-교체--2026-10-30).

## 파이어월 즉시 피해·비용 변경 — 2026-10-29

- `FirewallImmediate_20261029` 소스 완료: 비용 마나4, Lv.0 마법 피해15 유지, 사용 즉시1회 + 다음2회 전역 턴 시작 피해(총3회). 즉시 피해는 `triggerCount:2`를 차감하지 않는다. 강화+1/레벨, 현재 주문력·방어·봉인·파괴·유산 처리는 기존 공유 규칙을 따른다.
- `FirewallEffectService`를 `SpellService`와 `TurnStartService`가 공유한다. 즉시 피해는 기존 SpellCast 연출에 붙이고 별도 Area 큐를 만들지 않는다. 로컬 플레이어/AI의 피해 팝업 누락을 제거하고 온라인 시전에도 RuntimeId 보호를 적용했다.
- JSON·네이티브 카드·검증기·카드 미리보기 설명을 사용자 문구로 통일했다: “5*1타일을 선택한다. 즉시 및 다음 2턴 시작 시, 선택한 타일에 마법 데미지를 입힌다.” 기존 이미지·메타 GUID·사용자 씬·다른 카드 수치는 보존했다.
- 검증: 격리 Unity6000.3.12f1/D3D11 관련 **212개 통과**. 즉시 피해/데이터/미리보기 새12 + 기존 파이어월 연출24는 최종36/36, 나머지176는 앞선 회귀 실행 통과. 기존 합성33피해 검사의 HP/기대값만 새 즉시 타격에 맞췄고 실제 카드 피해15는 유지했다. 첫 검사의 테스트 코드 컴파일 오류2개를 수정했고, 다음 실행의 잘못된 툴팁 overload1건·검증 사본 불꽃 리소스 누락14건을 바로잡아 최종36/36 통과했다. 실패 기록도 증거로 보존한다.
- .NET8 서버 컴파일 오류0(기존 nullable 경고101). 증거: 세션 `FirewallImmediate_20261029/tests2.xml`, `tests3.xml`, `server-build-final.log`, `verification.json`. 광고 SDK 없는 격리 사본의 범위이며 실기기·운영 접속·서버 배포는 별도다.
- 다음 행동: 사용자 클라이언트 재빌드 및 Lightsail 서버 재배포. 새 DB 마이그레이션 없음. 진행 예약 해제. [상세](docs/firewall_presentation.md#즉시-피해-추가--2026-10-29).

## 공격 전투기록 길게 누르기 — 2026-10-29

- `CombatLogHoldPreview_20261029` 소스 완료. 공격 문장을 약0.25초 가만히 누르면 왼쪽 공격자·오른쪽 피격자와 검 교차 아이콘을 표시하고, 손 떼기/이탈/드래그/포커스 해제 시 닫는다. 기존 ScrollRect와 씬의 SetLog 이벤트를 유지하며 실제 TMP 오브젝트에 포인터 처리를 붙였다.
- 공격 직전 실제 공격력·현재 체력과 원래 수치를 기록한다. 증가 초록/감소 빨강/동일 흰색. 피해는 양쪽 실제 공격/반격 HP 차감량, 사망은 해골로 대체, 피해0이하에는 피해 표시 없음. 결과 표시는 열 때부터3초만, 누르는 동안 카드 수치는 그대로 유지한다. 새 기록이 와도 복사한 당시 데이터가 바뀌지 않는다.
- 서버 DTO/기록/StateView/전체 JSON복원·클라이언트 관점 전환을 확장하고 로컬·튜토리얼도 같은 데이터를 기록한다. 기존33개 제한·상대 손패 숨김·판정은 유지. 구 기록은 선택 필드가 없으면 텍스트로만 읽고 과거 수치를 추측하지 않는다.
- 격리 Unity6000.3.12f1/D3D11 **62개 통과**(기존 기록46 + 최종 새15 + 일반 로컬 게이트웨이/기존 로그 콜백 통합1). 실제 렌더에서 피해→실제3.05초 대기 후 표시 제거→해골을 캡처했다. 검증 중 발견한 벡터 CanvasRenderer 누락과 만료시각 float 경계를 수정했다. 첫 캡처의 테스트 폰트 입력도 실제 기록의 NotoSansKR-Regular로 맞췄으며 사용자 폰트/이미지는 수정하지 않았다.
- .NET8 서버 컴파일 오류0/기존 nullable101. 오프라인 실제 서버 세션4시나리오에서 양쪽 공격자·사망/피해·두 관점·손패 비공개·전체 스냅샷 복원을 통과했다. 운영 서버/DB 접속·앱 빌드·실기기 확인은 하지 않았다.
- 증거: 세션 `CombatLogHoldPreview_20261029/tests4.xml`, `tests-complete.xml`, `tests-local.xml`, `server-build2.log`, `server-checks.log`, `verification.json`, `Captures/`. 다음 행동은 사용자 클라이언트 재빌드와 Lightsail 서버 재배포, 새 DB 마이그레이션 없음. SDK 광고 검증 제외. 예약 해제. [사용·구조·편집](docs/combat_log_attack_preview.md).

## 구현 완료 — 소스 기준

| 영역 | 구현 내용 | 근거 / 확인 범위 |
|---|---|---|
| 전투 규칙 | 5×2 전장, 마스터333/3, 근접·원거리, 물리·마법·고정, 방어·반격·전열 보호·상태·트랩·액티브 | [전투 규칙](docs/battle_rules.md), 공유 Domain/Services와 관련 테스트 |
| 전투 시작·턴 | 멀리건5장, 선공3/후공4골드 초기 배정, 양측 첫 턴 추가 골드 없음, 이후+3골드·매 자기 턴1드로우. 시작 순서: 준비/기본골드→직접파괴→지속피해→생존자생산/지속자원→전력소모→공장→드로우→부활/봉인→Main | BattleSetupService / TurnStartService / [멀리건](docs/mulligan_presentation.md) |
| 카드·강화 | JSON61종(유닛27/건물7/마법27), 네이티브/드래프트55종. 강화44종·최대13레벨, 비용3/6/10/20/30/33 | JSON 기본 true 포함 flags·카탈로그 재확인. [카드](docs/card_catalog.md), [제작](docs/card_authoring_checklist.md), [메타](docs/meta_rules.md) |
| 드래프트·런 | 서버 제시3장 중1장 선택,33장 덱,33승/3패 종료, 선택·중단 복구·결과 저장 | [드래프트](docs/draft_rules.md), [전투 모드](docs/battle_modes.md) |
| PvP·AI·골드 던전 | 사람 우선/20초 후AI,70초 재접속, 런당 던전3회·승리 계정골드10. 공유 규칙 기반 AI 평가·탐색 및 고정덱 | [모드](docs/battle_modes.md), [AI](docs/pve_ai.md) |
| 계정·단일 로그인 | Game ID/Google, refresh, 최신 로그인 우선·이전 세션 종료·새 기기의 원래 좌석 복귀, 강제 로그아웃 뒤 Google 버튼 복구 | [단일 로그인](docs/single_device_login.md). 0025 소스/격리 DB 검사 완료; 운영 DB 버전은 아래 구분 |
| 경제·상점 | 서버 지갑, 티켓 구매·광고 S2S, 강화·중복 요청 방지,33골드10장 카드팩·개봉 연출·자동 복구, 선물함 | [복구](docs/account_operation_retries.md), [카드팩](docs/shop_card_packs.md), [선물함](docs/gift_inbox.md), [광고](docs/rewarded_ads.md) |
| 보상 | 실제 랜덤 대상41종(includeInRewards 적용 true43종과 별개), 런 종료 상자/보상창·전체 Canvas 크기 수정 | RewardCardEligibility / [보상 UI](docs/run_reward_chest.md) |
| 튜토리얼 | 1~6단계, 이전/다음 대사 복습(실습 상태 유지), 개방 방주 대화·시각 자료·초록 포커스·필수 실습, 멀리건·전투·마법·이동교환·강화, 계정과 로컬 연습 분리 | [구현](docs/tutorial_implementation.md), [대본](docs/tutorial_script_ko.md) |
| 화면·연출 | 공통 공격력/최대HP 증가 빨강·초록·노랑, 내 덱→손패 드로우 비행·뒤집기, 임시 복제 모래시계·소멸 안내·회색 입자, 카드 미리보기/툴팁, 로그인 전체화면 입력 차단(설정 버튼 예외), 손패·이동교환 표시 수정, 승리/패배 배너, Play 전 씬 UI·멀리건5번째 슬롯 | [편집 가능 UI](docs/editable_scene_layouts.md), [결과 배너](docs/battle_outcome_presentation.md), handoff |
| 음향 | 로비/전투 BGM 교체, 이동·버튼·카드·전투 효과음, 승리/패배 MP3. 마스터/음악/효과음 분리; 신규 설치 기본값50/100/100%, 기존 저장값 유지 | [오디오](docs/audio_settings.md), [BGM](docs/background_music.md), [이동음](docs/battle_movement_audio.md) |
| 운영·복구 | 서울 Lightsail 이전, HTTPS/WSS, PostgreSQL18, 매일21시 암호화 MYBOX 백업, 운영과 분리한 실제 DB 복원·서버 파일 별도 백업·임시 평문 정리 | [운영](docs/lightsail_operations.md), [2026-10-20 상태 기록](docs/current_project_status.md). 날짜가 있는 사용자 확인 근거 |

## 날짜별 기존 검증 기록 — 이번 인계에서 게임 검사는 재실행하지 않음

| 날짜 | 범위 | 결과 / 제한 |
|---|---|---|
| 10-29 | 카드 드래그 중 접힘·손패 복귀 펼침 | 펼친 손패 드래그 시작→나머지 접힘, 끌어낸 뒤 손패로 복귀→펼침·놓으면 취소, 성공 사용→접힘 유지. 고정 시작 범위·경계 완충·중단 복원·동기 사용 뷰 제거 콜백 처리. 새9 포함 실제 Unity92/92, 앱 빌드·실기기 별도. 서버/DB 변경 없음. [상세](docs/compact_battle_hand.md#드래그-중-손패-접힘복귀-2026-10-29) |
| 10-29 | 내 손패 장수별 간격 | 2~10장250/225/200/175/150/125/100/75/50, SafeArea 가로 초과 시 간격만 축소·회전/선택/접힘 유지. 새 Inspector 설정 snapshot·기존 씬 호환. 최종31/31, 관련 기존41/43(모래시계 위치 기대값2건은 수정 전에도 동일 실패·사용자 위치 보존), 카드 렌더5장. 소스 완료·앱 빌드/실기기 별도, 서버/DB 변경 없음. [조절 방법](docs/compact_battle_hand.md#장수별-손패-간격과-화면-초과-조절-2026-10-29) |
| 10-29 | 유산 공통 특수효과 | 좀비/스켈레톤 아처/스켈레톤 사망·파괴 시 소유자1드로우, 원전 폭발 전체 물리30을 유산으로 통합. 공통 억제·반환 제외·중복 방지·덱 소진/동시 승패, JSON/4native·툴팁·문서 일치. 새24 포함 관련226검사 통과(아처 전용 자산 기준 보정), 서버 오류0/기존경고101. 앱 재빌드·서버 재배포 필요, DB변경 없음·카드 PNG인쇄 문구 보존. [규칙](docs/battle_rules.md#유산-legacy--2026-10-29) |
| 10-29 | PvP20초 뒤 AI 타이머 대기 정체 | 같은MatchId의 새 방이 옛 타이머 키에 막히는 경로 재현. 세션 객체별 타이머·종료 후 접속 재확인·일시 오류1초 재시도, DB20초/사람 우선 유지. .NET8 서버 오류0(기존경고101), 오프라인 타이머6그룹+기존 재접속10그룹·교체100회 통과. 운영 사례 원인 단정 아님·재배포/실전 확인 별도, 앱/DB 변경 불필요. [상세](docs/battle_modes.md#ai-매칭-타이머-세션-교체-경쟁-수정-2026-10-29) |
| 10-29 | 마나 쉴드 새 원본 재교체 | 추가 제공한3072×512·6컷 RGBA 원본으로 Formation.png 교체. meta/GUID·512고정크기·위치 코드·플라즈마 보존. 마나 native/연출14/14, 두 효과 UpdateLayout의 UI오프셋 편집 안내 추가. 앱 빌드/실기기 별도·서버/DB 변경 없음. [안내](docs/mana_shield_presentation.md#애니메이션-위치-직접-조절) |
| 10-29 | 쉴드 사용자 시트·고정 크기 | ManaShiled6컷/PlasmaShiled8컷 원본 연결·네이티브 재슬라이스, 소환물과 무관한512×512 UI크기·발밑 기준점. 실제 Unity28/28 및16장 렌더, PNG·GUID 보존. 사용자 카드 그림 불변. 앱 재빌드 필요·서버/DB 변경 없음. [마나](docs/mana_shield_presentation.md), [플라즈마](docs/plasma_shield_presentation.md) |
| 10-28 | 공격 방식 아이콘10행 | TileTextView의 검/활/지팡이 픽셀 도안을9×8→9×10으로 확장. 기존 모양·색·중앙 배치·점 유지, 행/열 길이와diff 정적 확인. Unity 재실행·앱 빌드 없음. [편집](docs/stat_bar_authoring.md) |
| 10-28 | AI 연출 보정 타이머 조기0 표시 | 서버 AI 연출 여유(3·7·30초 포함)를 클라이언트가 명목 길이로 잘라 먼저0/처리 중으로 표시하는 문제 수정. 실제 deadline 존중·시계 역행 보호 유지. 수정 전 새13중9실패→실제 Unity46/46. 기존 서버 수정 재배포는 사용자 확인, 이번 클라이언트는 새 앱 필요. 운영 실전 재확인 별도·서버/DB 변경 없음. [상세](docs/turn_timeout_handoff.md) |
| 10-28 | 스탯창 아이콘·숫자 중앙 정렬 | 체력/ATK 아이콘·숫자 한 줄 묶음을 고정 초록 점 영역 밖 중앙에 배치. 실제 글자 폭 반영·폭 부족 시 묶음 비율 축소, 상태별 회색 유지. 최종 실제 Unity **15/15**, 사용자 씬·크기·폰트와 점 배치 코드 보존. 앱 재빌드 필요, 서버/DB 변경 없음. [안내](docs/stat_bar_authoring.md) |
| 10-28 | 공격 잔여 초록 점·스탯창 편집 안내 | 내 Main의 생존 아군 중 공격력/횟수·상태가 허용하는 소환물에만 점 표시(마스터·공격 가능 건물 포함). 실제 Unity **32/32**(새 UI2+조건17+기존13), 별도 공유 판정17/17·런타임 컴파일오류0. 기존 씬 크기 유지, Inspector 편집 안내. 클라이언트 재빌드 필요·서버/DB 변경 없음. [상세](docs/stat_bar_authoring.md) |
| 10-28 | 욕망의 단지·허공 마법 연출 공통화 | JarOfGreed 골드1·2드로우·덱빌딩On/보상Off·강화불가, 이미지·native 등록. 공유/서버필터18/18, 서버/런타임/생성기·검사 소스 컴파일오류0. Unity초기로드 정체로 native import·Play 미완료. 서버 재배포/앱 빌드 필요, DB 변경 없음. [상세](docs/jar_of_greed.md) |
| 10-28 | 특수효과 목록 문서 | 공통17종·보유 카드·상태/전용 효과 구분, 파이어월15·트랩 허공 설치·턴 시작/낙진·복제/대환단 표시 갱신. 현재 카드60종/카탈로그 정적 대조·문서 링크/diff 확인, 게임 테스트 재실행 없음. [목록](docs/special_effects.md) |
| 10-28 | 보상 상자 개봉 효과음 | 개봉 성공 진입 시 GoldSound 1회·개별0.3·공통 효과음/마스터 적용. 실제 변경 파일 Unity DLL 참조 별도 컴파일 오류0/경고0, 경로·메타 정적 확인. Unity Play/실기기 청취·앱 빌드 미실행. 서버/DB 변경 없음. [교체 방법](docs/audio_settings.md#런-보상-상자-개봉-효과음-2026-10-28) |
| 10-21 | 단일 로그인 | 임시 PostgreSQL 집중14그룹 + 일반130 + 재시작/DB 미설정5; Unity EditMode53/PlayMode1. 운영 배포 증거와 분리 |
| 10-22 | 교체 로그인 후 Google 준비 중 | 수정 전 재현 실패 → 격리 EditMode76/PlayMode1 통과; 실제 Google 제공자·폰 재확인 별도 |
| 10-23 | Play 전 UI/멀리건 | 기존 씬 검증94, 5번째 슬롯 포함95 통과. 사용자 열려 있는 씬을 강제 저장하지 않음 |
| 10-23 | BGM/효과음 볼륨 | BGM3, 효과음·메뉴·관련 회귀16 통과; 실제 기기 청취 별도 |
| 10-23 | 마스터 기본값50% | 기존 설정/음악5 통과; 기존 PlayerPrefs 유지 |
| 10-24 | 승리/패배 음향 | 격리 Unity12/12. 사용자 파일 원본 동일, 연출 시작1회·중복 억제·볼륨·중지 검사; 클라이언트 빌드 미실행 |
| 10-24 | 상대 카드 공개 누락 | 종료 배너/복귀가 대기열을 앞서는 경로와 합체 전용 이벤트 누락 수정. 수정 전4실패 → 격리67/67 통과. 환술 기본 좌석/AI·PvP 검사 통과; 실제 기기 누락 전체 원인 단정 안 함. [상세](docs/opponent_card_reveal.md) |
| 10-24 | 덱 목록 글자 확대 | 덱 빌딩22→32pt, 드래프트 표시26→32pt. 원본/대체 목록 및 생성 기본값 일치, 기존 목록·UI 회귀40/40. 앱 빌드·실기기 확인 별도 |
| 10-24 | 승리·패배 개별 볼륨 | `_victorySoundVolume`/`_defeatSoundVolume` 분리(당시1/1; 현재 코드0.65/1), cue별 소스 재사용. 서로 다른 볼륨·승리만 음소거·공통 배율과 기존 회귀24/24 통과. 앱 반영 별도 |
| 10-24 | 튜토리얼 이전 버튼 | 다음 왼쪽 이전·방문 대사 복습, 실습 입력 잠금/복귀·주제 선택 초기화·좁은 패널 배치. 기존 튜토리얼/격리 회귀74/74(새11사례) 통과. 앱 빌드·실기기 확인 별도 |
| 10-24 | 임시 복제 표시·소멸 | 새8/8(실제 Play4 포함), 관련 전체76/78. 기존 낙진 설명 검사2개 문구 불일치 유지. 일반/임시/소멸 중 Unity 렌더 확인; 앱·서버 반영 없음. [상세](docs/compact_battle_hand.md) |
| 10-24 | 임시 복제 아이콘 교체 | 사용자 황금 모래시계 원본 PNG·투명 여백 스프라이트 영역, 손패/미리보기 공통 교체. 기존8/8 및 Unity 렌더 확인; 앱 빌드·실기기 확인 별도 |
| 10-24 | 스펠 카드 공통 사용 연출 | 초기0.58초의 대상 없는 손패 마법 푸른 조각 연출·RuntimeId별 원본 숨김. 새5+기존18=23/23 및 Unity 렌더 확인. 현재0.145초·즉시 확정은10-25 후속 행; 앱·실기기·실서버 별도. [상세](docs/hand_spell_use_presentation.md) |
| 10-24 | 스펠 사용 연출2배속 | 공통 Duration0.58→0.29초. 정규화된 진행률에 따라 분해·이동·반짝임·페이드 전체가2배속. 상수1개만 변경·비율/문서 정적 확인; Unity·실기기 재검사/앱 빌드 없음 |
| 10-26 | AI 타일 지속 피해 범위 밖 빈 타일 우선 | AI 전장에 활성 생화학폭탄·파이어월이 있고 범위 밖 빈 타일이 있으면 범위 안 유닛·건물 소환 후보를 제외(`AiActionGenerator`)하고, 턴 종료 전 범위 안 이동 가능 아군 유닛(마스터 제외)을 실제 생존/HP 이득 확인 시 안전 빈 타일로 대피(`AiDecisionService.RequiredHazardEscape`, `AiMovementPolicy`). 광마 등 광폭화 유닛이 폭탄 피해로 공격력을 올리려고 범위 안에 소환·잔류하는 문제 해결, 안전 빈 타일이 없을 때는 기존 가치 비교 허용. 격리 Unity AI EditMode 20개 클래스 **385/385 통과**(`AiHazardEscapeTests` 신규7사례 포함), `.NET8` 서버 컴파일 오류0(기존 경고101). 온라인 반영 시 서버 재배포 필요. [상세](docs/pve_ai.md#타일-지속-피해-범위-밖-빈-타일-우선-2026-10-26) |
| 10-26 | AI 환술 긴급 방어 가치 마스터 체력 고정 | `AiPositionEvaluator.HuanShuDisruptionValue`가 행동 후 `state.AI.Master.CurrentHp` 대신 의사결정 시작 시점 마스터 체력(`ownMasterExposureHp`)을 기준으로 긴급 보너스를 평가하도록 수정. 이미 환술에 걸린 고화력 적이 있을 때 AI 마스터가 방어력 높은 적에게 자해 공격해 반격으로 체력 경계(`damage * 2`)를 넘어 점수를 얻는 왜곡 제거, 실제 위기 체력에서 손패 환술 시전 보너스는 유지. 격리 Unity AI EditMode 8개 클래스 **206/206 통과**(`AiOwnMasterHpBandTests` 신규3사례 포함), `.NET8` 서버 컴파일 오류0(기존 경고101), `AiChecks` 통과. 온라인 반영 시 서버 재배포 필요. [상세](docs/pve_ai.md#환술-긴급-방어-가치의-의사결정-시작-마스터-체력-고정-2026-10-26) |
| 10-26 | 턴 시작 10단계 순서 | 준비·기본골드 후 직접파괴→낙진/시한폭탄/타일피해→생존자 자원/지속마법→유지비→공장→드로우→부활/봉인→Main. 사망 생산물의 자원 미지급. 새20사례 포함 관련330/330, 변경 전13실패 재현, .NET8 서버 컴파일 오류0(기존 null 처리 등 경고101). 시한폭탄 팝업 경계 갱신, 원본에서도 실패한 골드/비용 테스트 입력2건 보정. 운영 배포·앱 빌드 별도, DB 변경 없음. [순서](docs/battle_rules.md#turn-structure) |
| 10-26 | 공통 능력치 증가 3색 연출 | 기존 대환단 도형·0.62초 유지, 공격력 빨강/최대HP 초록/둘 다 노랑. 카드별 호출 대신 확정 상태의 BaseAttack·MaxHp 증가를 RuntimeId별 감지, 유닛·건물·마스터/양쪽·광역 동시 적용. 회복·초기/재접속 상태 제외. 공통8사례(기존3이관+신규5) 및 관련68/68·실제 3색 렌더 통과. 예시 새 카드/게임 수치·서버 변경 없음. [상세](docs/stat_increase_presentation.md) |
| 10-26 | 대환단 전용 강화 연출 — 이후 공통화 | 대환단(`Daehwandan`) 사용 성공 시 시전자(플레이어/상대방) 마스터 발밑 붉은색 원형 파동→몸 좌우 기운 상승 0.62초(`DaehwandanMasterVfx`, `sortingOrder=260 < OccupantStatBar 4950`, 비차단) 추가, 손패 푸른 조각 분해(`0.145초`) 유지, 취소·거절·빈 스냅샷 미재생. AI 행동 뒤 중복 `RefreshPresenter()` 제거 및 테스트 캡처 경로를 `Application.dataPath` 기준 상대 경로(`../Captures/Daehwandan_20261026`)로 정리 후 격리 Unity에서 `DaehwandanPresentationTests` 3/3 + `SpellCardUsePresentationTests` 10/10 = **13/13 통과**, 단계별 렌더/GIF(`TempBuild/DaehwandanVfx_20261026/`) 확인. 앱 빌드·서버 배포 없음. [상세](docs/hand_spell_use_presentation.md) |
| 10-26 | 뉴클리어 낙진 툴팁 테스트 | `CardPreviewDetailsTests`의 구 낙진 문구 기대값2건을 현재 툴팁(`양쪽 턴 시작마다 10의 고정 피해를 받는다.`) 기준으로 갱신. 격리 Unity에서 `CardPreviewDetailsTests` 15/15 및 미리보기·손패 관련8개 클래스113/113 통과(기존 임시 복제 묶음78/78 포함). 별도로 `OccupantStatusTooltipCatalogTests`의 소환물 부착 디버프 제목 구 기대값(`낙진` vs 현재 `낙진: 양쪽 턴 시작마다 10의 고정 피해를 입는다.`) 4건 불일치는 미수정 유지. [상세](docs/occupant_status_tooltips.md#뉴클리어-카드의-낙진-설명-2026-10-08) |
| 10-26 | Antigravity 최근 개발 인계 | 10-24 이후12개 변경의 최종 동작·소스/테스트 위치·기존 검증/한계·배포 구분 통합. HEAD533b0c9 및 승리 볼륨0.65 반영, 링크/경로·문서 diff 정적 검사. 게임 검사/빌드/배포/커밋 없음. [시작점](docs/antigravity_handoff.md) |
| 10-26 | 드로우 출발 좌표 캐시 | 전투 UI의 출발 좌표를 연속 드로우에 재사용, 배치/화면/Canvas/카메라 변경 시 재변환·재접속 정리 시 초기화. 관련83/83, 고정 배치100조회→전체 출발 변환1회. FPS/폰 확인·앱 빌드 별도, 서버 변경 없음. [상세](docs/hand_draw_presentation.md) |
| 10-26 | 무피해 반격 Idle 복귀 | 방어/무적으로 피해0인 반격자의 복귀 누락 수정, 공격자 사망 조기 종료 전 처리·Death 유지. 실제 재현2실패→3/3, 관련 고유41개 최종 통과. 사용자 자산 보존·앱/실전 확인 별도. [상세](docs/counterattack_presentation.md) |
| 10-25 | 드로우 출발점 갱신 | 분리 Canvas 배율 변경 시173.6px 어긋남 재현1실패→당시 실제 덱 Transform 매 프레임 재변환(현재는10-26 캐시 방식).17·19·21턴/멀리건 미재시작·마지막 덱 포함78/78 통과. 당시 실전 트리거·폰 재확인 별도, 앱 재빌드 필요. [상세](docs/hand_draw_presentation.md) |
| 10-25 | 내 덱→손패 드로우 연출 | 실제 자기 드로우만 현재 덱 위치·뒷면에서0.38초 뒤집기 이동, 연속0.07초 간격. RuntimeId별 표시/입력·멀리건/재접속 분리·정리 포함49/49 및 Unity 렌더 확인. 앱 빌드·실기기 별도, 서버/DB 변경 없음. [상세](docs/hand_draw_presentation.md) |
| 10-25 | 시간 만료 턴 전달 지연 | 감사/DB·느린 상대 소켓 이전에 이벤트·상태 전송, 다음 타이머 선예약·종료 결과 저장 유지. 실제 함수 재현6/12→16/16, 기존 시작/행동 상태 검사 통과. 운영 release 재확인·반영 시 서버 배포 필요. 이번 수정 작업에서 배포하지 않음. [상세](docs/turn_timeout_handoff.md) |
| 10-25 | 덱·상대 손패 뒷면 편집 보존 | 기존 덱6장/Root 배치·슬롯별 이미지 유지, 비어 있는 슬롯만 기본 이미지. 클릭 영역·드로우·수량/손패 정렬 유지. 수정 전3실패→관련41/41 통과(저장·Play 진입 포함). 원본 씬 재생성·앱 빌드·실기기 없음 |
| 10-25 | 트랩 위로 드래그 설치 | 마스터 지정 제거·기존0.145초 공통 연출, 일반 설치 ACK를 자기 트랩 대기에만 연결·비밀 유지. 트랩5종/취소/중복/좌석 투영 포함37/37 통과. 앱 빌드·실기기 별도, 서버 재배포 불필요 |
| 10-25 | 스펠 즉시 분해·추가2배속 | 0.145초, 지진 등 전장 효과/손패 갱신 전 확정 즉시 재생. 대기 중 놓은 위치 유지·원본 숨김·거절 복원·슬롯 신원 보존. 수정 전 재현1실패→25/25 통과. 실기기·실전 전장 효과·앱 빌드 별도 |
| 10-24 | 공통 에이전트 문서 | AGENTS 크기·파일/문서 경로·ignore 정책·Git 상태 점검. 코드/자산/서버 변경이나 게임 테스트 실행 아님 |

증거 상세는 [handoff](docs/codex_handoff.md) 최신 관련 항목. `TempBuild/` 또는 로컬 세션 산출물은 Git에 없는 경우가 있으므로 새 PC에서 증거 파일이 없다면 재검증 여부를 판단한다.

## 운영 반영·기기 확인 상태

- 확인된 운영 주소는 `https://api.after333.com`, DB `project333_live`. 사용자 확인: 운영 Android Google 로그인·AI 결과 저장·광고 티켓+1, Unity Editor Windows Google 로그인 성공. 사람 PvP·재접속·결과는 이전 **시험 서버**의 Android+Windows 검사 기록과 구분한다.
- 최신 **소스** 마이그레이션은 `0025_single_login_family.sql`. 명시적으로 출력 확인된 마지막 **운영 DB** 기록은 0024(이전 작업 당시). 사용자가 이후 실제 기기에서 로그인 교체 동작을 확인했지만, 이를 현재 운영 release/DB version 전체 확인으로 대체하지 않는다. **현재 운영 버전은 재확인 필요**이며 0025 미적용이라고 단정하지 않는다.
- 최신 클라이언트 설치 BuildId는 미확인. UI·오디오 소스 완료를 앱 설치 완료로 기록하지 않는다. 변경된 공유 서버 코드도 배포 전에는 운영 반영으로 기록하지 않는다.
- 10-19 실제21:00 백업 성공·독립 다운로드·별도 DB 복원·서버 파일 백업이 확인되었다. 일일 작업은 DB 대상이며 서버 파일 변경을 자동 포함하지 않는다. 노트북 로그인/가동·MYBOX 연결·SSH 허용이 필요하다.

## 다음 작업 우선순위

다음은 현재 증거의 빈틈에 따른 **권장 순서**다. 새 기능 확정이나 운영 변경 승인이 아니다.

| 우선순위 | 작업 / 완료 기준 | 상태 |
|---|---|---|
| P0 | 기준 커밋533b0c9 이후 자산·이번 문서 diff 검토. 병렬 구현을 시작할 때 역할/별도 branch·worktree와 공통 문서 버전 확인 | 기준 커밋 존재. 추가 커밋·push/기존 worktree 재사용은 자동 실행하지 않음 |
| P0 | 서버 release/BuildId·카드 정의·운영 migration 확인. 턴 만료 전달 수정 포함 여부와 필요 시0025/서버/클라이언트 호환 배포 계획 확인 | 확인 필요; DB를 미확인 상태에서 재적용하지 않음 |
| P1 | 사용자 최신 앱 빌드 후 Android·Windows에서 단일 로그인 교체→Google 재로그인→원래 전투 재접속, 승패/재화 중복 없음 확인 | 최신 전체 경로 실기기 재검증 필요 |
| P1 | 다양한 폰 화면에서 보상창 크기, 로그인 dim/input, 손패 드로우/배율·캐시/교환/드래그, 능력치 증가3색·다중 대상, 무피해 반격 Idle, 마스터↔엘프 장로 교환, 멀리건5장, UI 편집 결과 확인 | 소스·격리 검사 완료, 최신 기기 확인 별도 |
| P1 | 이동/승패/BGM·3종 볼륨 청취, 기존 저장값/신규 설치 기본값 확인. 튜토리얼1~6 단계 실습 완주와 로컬 상태 격리 확인 | 사용자 기기 시험 필요 |
| P1 | 구매·카드팩·강화·선물·광고 중 앱 종료/재로그인 복구를 최신 배포에서 확인. 실광고 반복 no-fill은 제공자 진단과 앱 잠금 상태를 구별 | 기능 존재; 운영 전수 확인 아님 |
| P2 | 코드/설정 배포 후 서버 파일 백업 갱신 절차 유지, 노트북21시 종료 후 보충 실행 실측. 복구키 별도 보관과 전체 호스트 복구 범위 확인 | DB 복원은 완료; 호스트 전체 복원/보충 실행은 미검증 |
| P2 | 큰 오디오/폰트 자산 증가에 대비해 Git LFS와 UnityYAMLMerge 사용 여부 결정 | 제안; 자동 도입/이력 재작성 안 함 |

**보류 유지:** 서버 부팅 자동 시작/자동 재시작, GitHub Actions, 전투 기록 자동 정리. **미확정 범위:** 랭크/MMR/시즌, 유료 결제, 제작, 개별 카드 상점, 새 로그인 제공자, Card Grader 등. 새 요청 전 임의 구현하지 않는다.

## Git 점검과 최근 인계

2026-10-26 인계 최초 조사 기준 `main`, HEAD **533b0c9** (`261026 캡디최종발표`). 직전 커밋은99b4c50이며 최근 기능 소스와 문서가 새 커밋에 포함되어 있다. 최초 status는 tracked 자산2개 수정·untracked0·staged0: `Assets/Battle_VSlice.unity`, `Assets/Thaleah_PixelFont/Materials/ThaleahFat_TTF SDF.asset`. Editor/사용자 조작으로 이후 status는 달라질 수 있다. 이번에는 이 자산들을 편집하지 않고 인계 문서만 갱신했다.

10-24의 tracked142/신규78, 당시 완료145/신규80과 AGENTS21,099bytes는 **그날의 기록**이며 현재 pending 수가 아니다. 현재 값은 `git status`로 읽는다. AGENTS는24,000bytes 이하를 유지한다. 기존 ignore 정책·커밋 분류는 [협업 안내](docs/agent_collaboration.md); 문서의 날짜별 검증은 당시 결과이며 전체 코드 검사를 재실행한 뜻이 아니다.

등록된 다른 detached worktree는 오래된 기준이다. 소유자/변경 상태를 확인하지 않고 삭제·clean·reset하거나 최신 작업 폴더로 쓰지 않는다. 이번 갱신은 문서만 통합했으며 스테이징/커밋/push, Unity 조작, 빌드/배포·운영 DB 확인은 수행하지 않았다. 최신 읽기 순서·기능별 다음 행동은 [Antigravity 인계](docs/antigravity_handoff.md)에 있다.

완료 기록 양식(새 작업은 이 아래를 계속 늘리기보다 현재 표와 관련 문서 갱신):

```text
날짜 / 작업 ID / 담당 / branch·기준 커밋:
목표와 변경 파일:
확정 결정 및 관련 규칙 문서:
검증 명령·결과·증거 위치 / 미검증 사항:
클라이언트 빌드·실기기·서버 배포·DB 적용 상태:
남은 작업 / 다음 담당자 행동 / 예약 해제:
```
