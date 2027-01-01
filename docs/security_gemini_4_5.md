# Gemini 작업 요청 — 33OR3 보안 후속 4~5단계

C:\Project_333에서 보안 감사 후속 작업 4단계와 5단계를 순서대로 구현하고 검증해줘. 이전 보안 1~6단계와 별개인 후속 작업이야. Codex의 이번 1~3단계는 로컬 변경 상태야. 정식 매치와 던전 검증, 런 포기 차단, 결과 저널 격리, 상대에게 보내는 메시지의 정보 제한을 유지해줘.

## 작업 전

- 루트 AGENTS.md와 PROGRESS.md 상단 예약표, docs/server_security.md의 후속 보강, docs/agent_collaboration.md를 읽어줘. git branch --show-current, git log -n 5 --oneline, git status --short를 확인하고 AG 작업 ID로 범위를 예약해줘. 동시 쓰기나 기존 변경 덮어쓰기를 피하고 예전 프로토타입은 건드리지 마.
- 단계별로 수정·검증·기록해줘. 커밋, push, 운영 서버 접속·변경·배포·재시작, 실제 광고 호출, 계정·서명 키 변경, 앱 빌드·설치는 하지 마. 운영 인증 정보와 개인 식별자를 출력하거나 문서화하지 마.
- 공개 이름은 33OR3, 내부 ID와 도메인은 유지해줘. Play Integrity는 관찰 모드를 유지하고 차단 정책·서버 운영체제·백업은 이번 범위에서 제외해줘.

## 4단계 — 릴리스 클라이언트와 공개 상태 응답 (V-03, V-09)

1. Project333ServerEndpointSettings와 실제 HTTP·WebSocket 연결 경로를 추적해줘. Release는 https://api.after333.com과 wss://api.after333.com/battle만 사용해줘. PlayerPrefs에 남은 값, 명령행, 환경 변수, 개발 패널, 씬 설정으로 바뀌지 않게 해줘. 인증 정보를 붙이기 전에 대상과 리다이렉트 정책도 확인해줘. 개발용 설정은 Editor 또는 Development Build에서만 유지해줘.
2. [Unity의 DevelopmentOnly 설정](https://docs.unity3d.com/cn/6000.0/ScriptReference/InsecureHttpOption.DevelopmentOnly.html)과 [Android 네트워크 보안 설정](https://developer.android.com/privacy-and-security/security-config)을 확인해줘. Release에서 평문 통신을 차단하고 Android allowBackup=false를 명시해줘. 기존 매니페스트 병합과 개발 환경의 로컬 연결을 보존해줘. Android Release R8 적용 시 UnitySendMessage, Java 리플렉션, Google 로그인, Integrity, LevelPlay, 보안 저장소 JNI 브리지에 필요한 keep 규칙을 확인해줘. 기존 SDK 파일 삭제 금지. 실제 빌드가 필요한 확인은 미검증으로 분리해줘.
3. AccountCredentialStore의 Windows Standalone 인증 정보는 현재 Windows 사용자에 묶인 DPAPI로 보호해줘. 기존 평문은 암호화 저장과 재읽기에 성공한 뒤에만 제거하고 실패 시 새 평문 저장 금지. 손상·로그아웃·계정 전환·재로그인을 검증해줘. Android Keystore, iOS Keychain, Editor 테스트 데이터는 유지해줘.
4. /server/status에서 클라이언트 버전 확인, 점검, Integrity와 운영 점검 도구에 필요한 계약을 확인한 후 불필요한 내부 진단 정보만 제거해줘. 릴리스·개발 분기, 주소 무시, 자격 증명 이관과 실패, 상태 응답 호환성 자동 검사를 추가해줘.

## 5단계 — 보상 광고와 WebSocket 입구 보호 (V-05, V-06)

1. Program.cs와 Ads/RewardedAdService.cs의 LevelPlay 콜백 전용 요청량·동시 처리 제한을 적용해줘. 정상 광고 사업자의 공유 IP와 재시도를 수용하고, 과다 요청은 비싼 처리 전에 제한해줘. 실패 로그는 원인별로 집계하고 서명·토큰·사용자 ID·쿼리·원문은 앱과 프록시 모두에서 숨겨줘.
2. [Unity LevelPlay 공식 콜백 규격](https://docs.unity.com/en-us/grow/levelplay/platform/settings/server-to-server-callback)에 맞춰 서명에 포함되는 필드와 별도의 앱·배치·시도 검증을 구분해줘. 서버의 광고 시도, 계정, 보상, 이벤트를 대조해줘. timestamp의 의미·단위·재시도 시 변동 여부를 확인한 뒤 미래 시각, 만료, 허용 오차를 처리해줘. 공식 재시도는 첫 24시간 20회, 이후 7일간 하루 1회야. 수신 시각만으로 정상 지연분을 일괄 거부하지 마. 이미 지급한 건은 재지급 없이 정상 응답을 유지해줘. 확인 불가능한 경계 조건은 기록하고 정상 지급 정책을 임의로 바꾸지 마.
3. /battle은 업그레이드 전 전역·IP별 미인증 연결 상한을 적용해줘. 정상 인증·실패·취소·예외·연결 중단 모두 슬롯을 정확히 한 번 반환하고 기존 인증 후 계정 제한은 유지해줘. KeepAlive로 최초 인증 시한이 연장되지 않게 해줘. [ASP.NET Core 프록시 지침](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0)에 맞춰 신뢰할 프록시와 전달 홉을 한정해줘.
4. Caddy는 저장소 안의 예시·점검·롤백 문서만 작성해줘. 전달 IP, 콜백 쿼리 로그 제거, HTTPS 헤더, WebSocket 업그레이드를 다뤄줘. HSTS 확대 및 플러그인 필요 기능은 적용 조건을 명시해줘.
5. 격리 서버에서 정상·중복·동시·지연·만료 광고, 잘못된 서명과 과다 요청, 로그 마스킹, 소켓 한도·해제·시한·재접속을 자동 검사해줘. 실제 외부 광고 계정이나 공개 서버에 요청하지 마.

## 완료 기준

- dotnet build는 별도 TempBuild 하위 --artifacts-path 사용. 새 출력으로 Server/Project333.RunAuthorityChecks/RunIsolatedRunAuthorityChecks.ps1 -ServerOutput <새 서버 출력 디렉터리>를 실행해줘. Unity는 C:\After333Validation에 필요한 변경과 .meta만 동기화하고 관련 EditMode를 실행해줘. 사용자 Unity Editor는 실행·저장하지 마.
- git diff --check, .meta, 변경 범위를 검토하고 PROGRESS.md에 소스 완료 / 격리 검증 / 실기기·운영 미검증을 구분해 기록하고 예약을 해제해줘. 마지막에 수정 파일, 통과·실패 수, 남은 위험, 사용자 빌드 확인 항목, Codex가 다시 볼 부분을 짧게 알려줘.
