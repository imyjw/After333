# 33OR3 서버 보안 5~6단계

## 2027-01-02 KST 보안 후속 1~5단계 운영 적용 (CDX-20270102-02)

- main `16e45fb7` 선별 푸시. 커밋 사본에서 잠금 Release 게시, 게시본 격리 검사 193개와 재시작·무DB 검사 통과. 별도 작업 중인 카드와 튜토리얼은 제외했다. 게시본 전송 해시를 대조했고 개행·BOM을 제외한 카드·AI 데이터와 SQL 39개가 같아 운영 파일 바이트를 유지했다. DB 스키마 변경 없음.
- 전환 직전 전투·던전 대기 0건, 02:08:11 KST `/opt/after333/current`를 `/opt/after333/releases/security-16e45fb7`로 교체하고 after333 재시작. 이전 대상은 `/opt/after333/releases/Lightsail_20270101_013132`. 보호된 `/var/backups/after333/cdx-16e45fb7/` 아래 before.dump는 pg_restore 목록 및 전체 읽기 성공. 이번 덤프의 별도 복원 실습은 하지 않았다.
- Caddy 2.11.9 기존 스테이징 503과 gzip 유지, 설정 검증·루프백 가짜 오류 로그 검사 후 reload. 같은 백업 디렉터리의 original은 변경 전, single은 최종 설정이다. 앱의 nosniff를 우선하고 누락 시에만 프록시가 채운다. 외부 HTTPS 200, DB 정상, 보안 헤더 4종, WSS KeepAlive 수신. 02:09 KST 두 서비스 active, 자동 재시작과 기동 이후 치명 오류 표식 0건.
- 장애 복원은 진행 중 전투를 확인하고 이전 릴리스 링크로 원자 전환한 후 서비스 재시작, 필요 시 original을 검증하고 Caddy 설정 복원·reload, HTTPS와 WSS 재확인 순서다. DB와 결과 저널은 보존한다. 실제 Android Release·SDK 광고·Windows 실기기는 별도 검증한다.

## 2027-01-01 KST 운영 적용 결과 · CDX-20270101-01

**이 절의 실측 결과를 아래 12월 31일 사전 점검보다 우선한다.** 06:16 기준 `Lightsail_20270101_013132` 운영 중. BuildId `20261231T163132706Z-95f85c94fce34c049db3f9b0ff918f85`. 커밋 전 보안 소스로 01:31에 준비한 57개 파일의 릴리스를 사용했다. 기존 운영 카드 129종 및 SQL 39개 파일이 이전 릴리스와 일치한다. 후속 Gemini 카드 변경은 포함하지 않았다.

### 운영 DB 백업과 실제 복원

- 이전 노트북 대상 작업 정의와 변경 전 증거는 보호된 설치 패키지에 보관했다. 등록된 21시 KST 예약 `After333-Encrypted-DB-Backup`을 현재 운영 주소와 기존 SSH 호스트 검증·기존 age 수신자를 쓰는 Lightsail 전용으로 교체했다. 매일 로그인된 Windows 세션과 MYBOX 드라이브, 네트워크, SSH 허용이 필요하다.
- 수동 실행 `20261231-161941-547d38d6`의 원본 크기 257,072,635바이트. MYBOX 드라이브에서 다시 읽은 암호문과 복호화한 덤프가 각각 해시와 일치했다. 신규 비밀번호와 루프백 전용 임시 PostgreSQL 18에서 단일 트랜잭션으로 실제 복원했다. Windows 시작 명령의 대기 문제로 동일 시험 DB 클러스터에 별도 프로세스로 복원했다. public 표 38, migration 39 및 최신 버전, 유효 인덱스 114, 계정·지갑·골드·티켓·거래·영수증·런·선물·개봉·보유카드 11개 집계의 결합 지문이 당시 운영 조회와 일치했다. 모든 행의 완전 동일성이나 MYBOX 웹 독립 다운로드까지 검증한 것은 아니다. 임시 클러스터를 정지하고 시험 폴더와 로컬 평문을 정리했다. 원격 원본은 기존 백업 도구의 보호된 디렉터리에 유지된다. 디스크 여유와 보존 주기를 확인한다.
- 예약 설치 도구의 원래 결과에는 등록 후 비교 실패가 남아 있다. 사용자 이름과 SID 표현 차이 및 단일 실행 주체의 생략된 Context를 검증하고 이 두 값만 정규화한 뒤 예정 정의와 의미상 일치함을 재확인했다. 이후 등록된 작업을 한 번 실행해 새 RunId `20261231-162717-635823df`, 01:30:09 완료, TaskResult 0, Ready, Healthy=True 및 로컬 평문 정리를 확인했다. 다음 예약은 1월 1일 21시이며 그 시각의 자동 트리거 자체는 미관측이다. 실행 ID는 UTC 기준이다.
- 현행 검사기는 저장소의 `Test-LightsailBackupHealth.ps1`이다. 과거 외부 검사기는 옛 호스트를 사용한 버전의 해시를 기대한다. 이 PC의 새 소스는 `%LOCALAPPDATA%\After333\Server\CloudBackup\BackupSource-CDX270101`에 있다. 예전 설치 스크립트를 그대로 다시 실행하지 않는다.

### 서버 접근과 DB 역할

- Lightsail 호스트의 nftables `inet after333_guard`와 `after333-backend-guard.service`가 루프백 외부에서 들어오는 IPv4·IPv6 TCP 5432·7333을 차단한다. 웹·SSH 규칙은 유지했다. 이 설정은 AWS 콘솔의 [Lightsail 방화벽](https://docs.aws.amazon.com/lightsail/latest/userguide/understanding-firewall-and-port-mappings-in-amazon-lightsail.html)과 별개다. 클라우드 규칙과 SSH 허용 출처는 아래 15:44 KST 후속 확인을 참조한다. 게임 서버 자동 시작·복구는 같은 날 아래 후속 작업에서 적용했다.
- 운영 OS 계정과 동일한 이름의 기존 DB 소유자 역할로 자동 접속되지 않도록 로컬 소유자 접속에 SCRAM을 요구한다. 게임 전용 `after333_runtime`은 [PostgreSQL peer](https://www.postgresql.org/docs/18/auth-peer.html) 매핑으로 운영 DB에 연결한다. 스키마 변경·소유자 역할 상속·migration 및 강화 가격표 쓰기·원장 삭제 권한을 부여하지 않았다. 삭제는 코드에서 쓰는 6개 표로 한정했다. 이전 TCP 설정은 root 전용 파일에 유지한다. 기존 설정이나 역할의 암호는 출력하지 않는다.
- 시스템 서비스는 `zz-runtime-cdx270101.conf`에서 보호된 `/etc/after333/runtime-db.env`와 .NET 10 실행 경로를 적용한다. 로그에서 DDL 없는 39개 버전 검증, 실제 로컬 소켓의 서비스 역할 연결, 기동·권한 오류 0과 재시작 0을 확인했다. **새 SQL을 배포할 때 기존 5M 자동 전환을 그대로 쓰지 않는다.** 백업과 점검 시간 확보 후 별도 소유자 프로세스로 migration과 새 표 권한을 적용하고 검증한 다음 전환한다. 이 PC의 배포 도우미에는 조기 중단을 넣었다.
- Ubuntu 26.04.1에서 ASP.NET Core 10.0.16은 `/usr/lib/dotnet/dotnet`, 기존 8.0.34는 `/usr/share/dotnet/dotnet`에 있다. 호스트 전체 재부팅은 하지 않았다. 구 릴리스 `Lightsail_20261231_011523`와 연결 설정을 보존했다. 이 전환만을 위한 복귀 절차는 서버의 root 전용 `/var/backups/after333/CDX270101-permissions/switch-security.sh`에 있다. 서비스가 현재 위 신규 릴리스와 동일하고 DB 변경이 없을 때만 사용자 승인 후 유휴 여부를 확인해 rollback을 사용한다. 복귀 실행은 시험하지 않았다. 로컬 Git 제외 스크립트에도 이 릴리스의 경로를 반영했다.
- 실전환 직전 세션 및 연결 0, 운영 설정 사전 검사 통과. HTTPS 상태·DB·카드·배포 상태와 WSS 연결 통과. 기존 요구 버전 `0.1.0-dev` 유지. 요청 제한과 이상 행동 관찰 활성, Play Integrity 서버 관찰은 비활성이다. 실사용자 계정의 거래를 발생시키는 시험은 수행하지 않았다.

### Android 및 검증 범위

- 보안 역할 회귀 184/184, 합성 복원 비교 153개, 예약 검사 모의 8/8, Unity 격리 22파일 동기화와 EditMode 74/74 통과. `TempBuild/CDX270101` 아래에 검증 로그와 XML을 저장했다.
- 기본 Android 빌드에 Integrity 1.7.0을 포함한다. UnitySendMessage 수신 함수를 보존한다. Java 17, Unity Gradle 8.13, AGP 8.10.0, SDK 및 Build Tools 36으로 로그인·광고 의존성을 포함한 독립 Android 라이브러리의 Release AAR 빌드 통과. 검증용 AAR은 앱에 재삽입하지 않는다. 전체 Unity 앱 서명·설치나 실기기 토큰 판정은 별도다.
- [Play Integrity 검증 절차](server_security.md#play-integrity-운영-관찰-활성화-절차)에 따라 게임용 Google Cloud 프로젝트 번호·API 사용 상태·서버 전용 자격 증명을 확인한다. Google Play 배포 시 [Play Console 연동](https://developer.android.com/google/play/integrity/setup)도 확인한다. 비밀키는 채팅·Git·APK로 보내지 않는다.

### 2027-01-01 후속 실기기 검증 · CDX-20270101-02

**10:56 KST부터 위 배포 시점의 비활성 기록을 대체한다.**

- USB 승인 기기 1대에서 Play 스토어·Google Play 서비스 설치를 확인했다. 기존 12월 29일 APK는 로컬 서명 검증과 설치본 SHA-256 대조 통과, SDK·Java 브리지·Unity 콜백 미포함. 새 Android APK 빌드와 설치는 사용자가 진행한다.
- 사용자가 Play Integrity API 사용 버튼을 누르고 Google Cloud에서 프로젝트 번호를 확인했다. 기존 OAuth 설정 두 곳의 숫자 부분과 일치한다. 서버에서 Google API 공개 메타데이터 요청은 HTTP 200이었다.
- 사용자 승인으로 운영 서버의 `/etc/after333-play-integrity`에 root 전용 키를 새로 생성했다. [Google 공개 키 등록 절차](https://docs.cloud.google.com/iam/docs/keys-upload)에 맞춰 공개 X.509 인증서만 `TempBuild/After333-PlayIntegrity-PUBLIC.pem`에 복사하고 SHA-256 일치를 확인했다. 파일을 다시 가져올 때는 서버의 `public.pem`만 사용한다.
- 10:56 KST에 Google에 등록된 키 ID와 공개 키를 대조하고 운영과 같은 서비스 권한으로 `--check-security` 통과. 운영 빌드에서는 `/sessions`가 비공개(404)라 첫 시도는 변경 전에 멈췄다. DB 대전·연결·대기열·미만료 예약·AI 도전 활성 건수와 TCP 7333 연결 수가 모두 0인 시점에 기존 서버 빌드를 유지하고 관찰 모드만 켰다.
- `after333.service.d/zzz-play-integrity-cdx270101.conf`가 `/etc/after333-play-integrity/observe.env`와 `LoadCredential`로 root 전용 `account.json`을 전달한다. `/server/status` HTTPS에서 `google_play_integrity_standard`, `observe_only`, 프로젝트 번호 일치, 카드·DB 정상, 재시작 반복 0 확인. 문제 발생 시 이 드롭인만 분리하고 무접속 확인 후 daemon-reload 및 서비스 재시작, `AppIntegrity.Enabled=false`와 DB·카드 상태를 확인한다.
- 사용자가 만든 10:54 Android Release APK는 서명 검사 통과. ARM64 IL2CPP, DEX 클래스 13개(게임 브리지, SDK, Google Tasks 및 UnityPlayer), IL2CPP 메타데이터의 콜백 수신 타입과 두 메서드 이름을 확인했다.
- 10:58 KST 휴대폰 설치본과 위 APK 해시 일치, 실행 중 해당 프로세스의 최근 Unity/Android 예외 0건. 사용자가 직접 게임 시작 후 덱 빌딩 진입. 운영에 `app_integrity_observed` 1건, `verified_unrecognized_or_sideload` 확인. Google 디코딩·요청 해시·시각 및 패키지 검사 통과, 기기 `MEETS_DEVICE_INTEGRITY`, 앱 `UNRECOGNIZED_VERSION`, 라이선스 `UNEVALUATED`. 직접 설치본에서 관찰된 결과이며 Play 배포본의 `PLAY_RECOGNIZED`와 라이선스는 미검증이다. 추가 차단 정책은 적용하지 않았다.
- 서버 원본·실행 중 자격 증명·임시 파일의 키 일치를 대조한 후 서버의 중복 생성용 임시 개인 키만 제거했다. 원본은 서버 root 전용 파일에 남아 있다. Play Console 등록과 Cloud 연결은 미확인이다.
- 공개 인증서 만료는 **2027-04-01 10:50:34 KST**다. 3월 중 새 키 등록과 실제 토큰 검증을 먼저 마친 후 기존 키를 정리한다. 자동 교체는 설정하지 않았다.

### 2027-01-01 15:44 KST 클라우드 방화벽 확인 · CDX-20270101-03

- Chrome의 서울 리전 `After333` 네트워킹 화면에서 운영 도메인의 주소와 일치하는 인스턴스를 확인했다. IPv4와 IPv6 전체 공개는 HTTP 80·HTTPS 443뿐이다. SSH 22는 관리 PC의 단일 IPv4 주소(/32)와 Lightsail 브라우저 SSH로 제한돼 있다. IPv6 SSH, TCP 5432·7333 또는 이를 포함하는 다른 허용 규칙은 없었다. 이미 원하는 상태여서 설정은 변경하지 않았다.
- 이 PC에서 호스트 키를 확인한 새 SSH 연결을 열어 서버가 보는 출발지와 허용 주소가 같은지 대조했다. 네트워크 변경 후 관리 PC의 공인 IP가 바뀌면 백업 SSH도 끊길 수 있다. [Lightsail 방화벽](https://docs.aws.amazon.com/lightsail/latest/userguide/understanding-firewall-and-port-mappings-in-amazon-lightsail.html)에서 새 관리 주소와 브라우저 SSH를 확인하고 새 연결과 백업 상태를 다시 검증한다.
- 호스트 방화벽·게임·PostgreSQL 정상, DB 런타임 역할과 마이그레이션 39건, 외부 HTTPS·WSS 연결 및 Google 관찰 모드를 재확인했다. 백업 검사기 결과는 `Healthy=True`, 예약 작업은 `Ready`, 직전 결과 0. 21시 예약 시각 자동 실행은 아직 확인 전이다.
- 콘솔 권고 두 건 중 PHP는 설치 패키지 0개다. 실행 중인 Ubuntu 26.04 AWS 커널 `7.0.0-1017.18`은 [Ubuntu의 해당 보안 공지](https://ubuntu.com/security/CVE-2026-98432)에 명시된 수정 버전이다. 별도 업데이트로 커널 `7.0.0-1021.22` 등이 설치돼 재부팅이 대기 중이다. 이 점검 당시에는 재부팅하지 않았다. 같은 날 19:25 KST 자동 시작 검증에서 새 커널을 적용했다.

### 2027-01-01 부팅 자동 시작과 장애 복구 · CDX-20270101-04

- 이전의 수동 시작·재시작 보류를 사용자 요청으로 해제했다. [운영 지침](lightsail_operations.md)과 [설정 원본](../Server/Project333.PvpServer/Tools/systemd)을 참조한다. 배포된 게임 빌드·DB 스키마·로그인 자격 증명·자동 업데이트 정책은 유지했다.
- 운영에서 게임·타이머 부팅 등록, PostgreSQL과 포트 보호 서비스의 시작 순서, 프로세스 종료 10초 후 재시작, 10분에 시작 최대 5회, 로컬 무응답 3회 연속 시 복구를 적용했다. 설치 전후 프로세스가 동일했다. 설정 4개는 서버와 로컬의 SHA-256이 일치했다. systemd 검증은 성공했고 별도 OS 구성인 `system-xfs_scrub.slice`에서 지원 종료된 CPUAccounting 경고 1건이 있었다.
- 격리한 임시 systemd 서비스에서 오류 종료 42 후 자동 재시작, 5회 연속 실패 시 시작 제한(이 시험만 대기 간격 단축), 30초 간격 로컬 연결 실패 3회 후 같은 서비스만 재시작, 수동 stop 유지 확인. 시험 서비스와 게임의 네트워크를 분리했다. 운영 게임 프로세스에 장애를 주입하지 않았다.
- 사용자가 승인한 운영 인스턴스 재부팅 직전 전투·연결·대기열·유효 예약·AI 도전·7333 연결과 백업 실행이 모두 0이었다. **19:25:35 KST 재부팅 요청 → 19:25:53 내부 포트 보호 → 19:25:56 DB 및 게임 자동 시작 → 19:26:00 외부 HTTPS·카드·DB 정상 확인**. WSS, 런타임 DB 역할과 마이그레이션 39개, Play Integrity 관찰 설정과 자격 증명 마운트, 백업 상태 검사도 통과했다. 커널 `7.0.0-1021.22-aws`로 부팅했고 재부팅 대기 표시는 해소됐다.
- 19:27:51 KST 첫 타이머 검사 성공, 게임 PID 유지와 재시작 0회 확인. 운영 장애를 고의로 유발하지 않았고 실제 대전도 실행하지 않았다. 기존 `logrotate.service` 실패는 `logrotate --debug`에서 `cloud-init-base`의 중복 등록으로 재확인했다. 자동 복구 작업 당시에는 로그 순환 설정을 유지했다.

### 2027-01-01 19:30 KST cloud-init 로그 순환 중복 해소 · CDX-20270101-05

- 같은 규칙을 등록한 두 파일의 SHA-256과 내용이 일치했다. dpkg에서 `obsolete`로 표시한 `/etc/logrotate.d/cloud-init`만 root 전용 `/var/backups/after333/CDX270101-logrotate/cloud-init`으로 이동했다. 현재 패키지의 `/etc/logrotate.d/cloud-init-base`와 1MB 기준·6개 보관 정책을 유지했다. 복원 시 두 규칙을 동시에 활성화하지 않는다.
- 전체 `sudo logrotate --debug /etc/logrotate.conf` 종료 0, 오류 0. cloud-init 로그 2개는 각각 한 번만 포함됐다. 로그와 순환 상태 파일의 inode·크기·수정 시각이 유지됐고 게임 PID도 동일했다. 타이머 활성, 다음 예약은 1월 2일 09:37 KST 기준이다. 강제 순환이나 정기 실행 결과 검증은 하지 않았다.

## 과거 기록 · 최초 점검 당시

2026-12-31~2027-01-01 KST · CDX-20261231-07 · main 25efa9b2 이후 작업 트리. [1~4단계 설정과 검증](server_security.md)과 함께 사용한다. 운영에서는 읽기 전용으로 확인했다. 배포·서비스 제어·권한 변경·예약 변경·실DB 백업 및 복원은 실행하지 않았다.

## 12월 31일 최초 점검에서 확인한 사항

1. **운영 DB 백업을 확인할 때까지 새 릴리스 전환과 권한 변경을 보류한다.** 12월 31일 21시 작업 종료 코드는 0이었으나 실제 실행 파일은 노트북 전용 `BackupPostgresToMybox.ps1`과 바이트가 같았다. 이 파일은 로컬 `project333`만 허용한다. 해당 결과는 21:00:16 KST에 갱신됐다. `project333_live` 전용 최근 결과와 개별 결과가 일치한 마지막 시각은 **11월 15일 19:18:14 KST**다. 다른 백업이 존재하는지, MYBOX 서버에 업로드가 완료됐는지는 불명이다.
2. 게임·Caddy·PostgreSQL 서비스는 실행 중이었다. ASP.NET Core는 **8.0.34**만 확인됐다. 신규 릴리스의 10.x 런타임과 롤백용 기존 런타임을 함께 확인하고, 새 릴리스의 보호된 환경에서 `--check-security`를 먼저 실행한다. 이 검사는 설정 구문을 확인한다. DB 접속이나 Google 자격 증명의 유효성은 검증하지 않는다.
3. UFW는 비활성이다. **외부 접근 허용 여부는 미확인**이다. [Lightsail 방화벽 문서](https://docs.aws.amazon.com/lightsail/latest/userguide/understanding-firewall-and-port-mappings-in-amazon-lightsail.html)를 따라 IPv4와 IPv6 규칙을 각각 확인한다. HTTP/HTTPS는 Caddy를 통해 제공하고 SSH는 관리 IP와 필요한 관리 경로로 한정한다. DB·게임 내부 포트와 이를 포함하는 범위 허용을 점검한다. 관리 콘솔 복구 경로와 두 번째 접속을 확보한 뒤 별도 승인으로 변경한다.
4. 서비스 사용자 `after333`, 설정 파일 root 0600, 감사·전투 결과 폴더 after333 0750, PostgreSQL 로컬 수신, migration 39개 및 최신 `0039_account_onboarding` 일치를 확인했다. `Restart=no` 유지. systemd의 `PrivateTmp`, `ProtectSystem`, `NoNewPrivileges`는 꺼져 있었다. 추후 별도 사본에서 쓰기 경로·인증서·로그·결과 재전송을 확인한 뒤 적용을 결정한다.
5. 점검 당시 활성 앱 DB 세션은 없었다. 기본 postgres를 제외하고 이 DB에 연결하고 migration 표를 읽을 수 있는 로그인 역할 1개를 확인했다. 관리자 속성은 없으나 public 테이블을 소유하며 스키마 생성과 migration 표 수정 권한이 있다. **실제 서버 로그인 역할과 일치하는지**는 배포 담당자가 보호된 환경에서 확인해야 한다.

## 예약 백업과 복구

프로젝트 루트의 PowerShell 7에서 아래를 실행한다. 첫 명령은 합성 자료만 사용한다. 두 번째 명령은 로컬의 예약 메타데이터와 결과 파일만 읽고 실패 시 오류로 종료한다.

```powershell
& .\Server\Project333.RunAuthorityChecks\TestBackupHealth.ps1
& .\Server\Project333.PvpServer\Tools\Test-LightsailBackupHealth.ps1
```

- 예약 대상, 다음 실행, 종료 코드, 최근 26시간, 작업과 시작 시각 차이 10분 이내, 대상 DB, 패키지 식별값, 개별 기록과 일치 여부, 원본·다운로드·아카이브·암호화 왕복·드라이브 재읽기·평문 정리를 확인한다. 26시간과 10분은 매일 21시 예약에 둔 경고 기준이다. 인증 정보·원본 인수와 덤프는 출력하지 않는다. 패키지 교체 시 신뢰된 새 버전의 해시와 경로를 검토한다.
- 현재 경고는 `unexpected_task_action`, `stale_or_invalid_time`, `task_result_time_mismatch`다. 기존 예약을 수동 실행하면 노트북 DB가 다시 백업된다. 운영 백업으로 간주하지 않는다.
- 사용자 승인 후 기존 작업 정의와 결과를 비공개로 보존한다. [운영 절차](lightsail_operations.md)의 보호된 Lightsail 전용 패키지와 키·대상·MYBOX 연결을 운영자가 확인한다. 새 운영 백업 한 건의 원본 일치와 암호화 검증을 먼저 확보하고 해당 증거를 사용해 전용 예약을 복구한다. 다음 21시 예약의 **새 실행 ID**를 확인한다. 실패하면 정상 기록을 덮어쓰지 말고 원인을 구분한다.
- [복구 절차](postgres_restore_runbook.md)에 따라 MYBOX에서 독립적으로 내려받은 승인된 백업의 해시·출처를 대조한다. 네트워크를 차단한 별도 PostgreSQL에서 복원하고 백업 시점 migration·계정/재화/영수증 집계와 결과 재처리를 비교한다. 복원 목표 시점, 소요 시간, 복호화 파일 정리 여부를 남긴다. [pg_restore 주의 사항](https://www.postgresql.org/docs/18/app-pgrestore.html)에 따라 출처 불명 덤프는 실행하지 않는다.
- DB와 별도로 설정·서버 파일·미반영 전투 결과의 복구 가능성을 확인하고, 키는 백업과 분리한다. 새 백업의 독립 복원이 끝날 때까지 기존 세대를 보존한다. 보존 만료나 자료 삭제는 운영자가 별도로 승인한다.

## DB 역할을 분리하는 순서

기존 자동 적용 방식은 유지했다. 새 환경 변수 `PROJECT333_DB_SCHEMA_MODE`는 미설정 또는 `auto`일 때 기존처럼 동작한다. 값 오류는 기동 전에 거부한다.

1. 백업 검증 후 별도 복제 환경에서 먼저 연습한다. 전용 마이그레이션 계정과 서비스 계정을 분리한다. 서비스 계정에 소유권과 소유자 역할 상속, 관리자·복제·역할 생성·DB 생성·RLS 우회 권한을 부여하지 않는다. PUBLIC을 통한 간접 권한까지 [PostgreSQL 권한 문서](https://www.postgresql.org/docs/18/ddl-priv.html)에 따라 점검한다.
2. 스키마 변경이 필요할 때만 서비스와 분리한 프로세스에 마이그레이션용 연결과 명시적 `auto`를 제공한다. 해당 릴리스 폴더에서 `dotnet Project333.PvpServer.dll --migrate-only`를 실행하면 기존 마이그레이션 적용 후 HTTP 수신과 전투 결과 재처리 전에 종료한다. 운영 DB를 변경하는 명령이므로 승인된 점검 시간에만 실행한다. 서비스 환경에 이 계정의 암호를 남기지 않는다.
3. 서비스에는 CONNECT, public USAGE, migration 표 SELECT, 게임 표별 필요한 읽기·쓰기와 시퀀스 사용 권한만 준다. 새 SQL이 추가될 때 필요한 권한도 검토한다. 격리 검사의 테스트 역할은 게임 표에 일괄 DML을 부여한 기능 검증용이다. 실서비스의 표별 권한은 별도 검토한다.
4. 일반 계정과 `verify`로 실행하면 DDL 없이 패키지와 DB의 전체 migration 버전 집합을 대조한다. 누락·추가·조회 실패 시 기동을 중단한다. 버전 대조와 SQL 파일 해시 비교는 별개다. **기존 5M 자동 전환은 서버가 직접 SQL을 적용한다고 가정한다.** verify로 전환한 뒤 신규 SQL이 있는 배포에는 기존 5M을 그대로 쓰지 않는다. 별도 적용과 버전 검사를 먼저 설계한다.
5. 전환 후 로그인·런 시작·구매·보상·재접속과 결과 재처리를 확인한다. 실패하면 쓰기를 중지하고 배포 직전 상태와 변경 이력을 보존한다. DB와 호환되는 이전 릴리스만 복귀 대상으로 검토한다. 롤백 목적으로 migration 이력을 지우지 않는다.

## 관리 도구와 사고 대응

- 이 PC의 `DeployServer_Lightsail.ps1`, `LightsailRemoteDeploy.sh`는 로컬 Git 제외 파일이다. SSH/SCP에 등록된 호스트 확인과 지정 키를 강제하고, 선택한 `-CheckBackup`이 실패하면 진행을 중단한다. 전환·롤백 직전 릴리스의 runtimeconfig와 설치 런타임을 확인한다. 운영 저널 원문은 전송하지 않는다. 다른 PC와 수동 명령에는 자동 전파되지 않는다.
- 선물 등 관리 작업은 기존 로컬 도구에서 대상 환경과 계정을 확인하고 Prepare, Preview 결과를 대조한 뒤 승인된 Send만 실행한다. 실제 발송, 공개 관리자 API, 자동 제재는 이번 작업에 포함하지 않았다.
- 이상 행동 관찰 로그의 기본 보관은 30일이다. 접근을 담당자로 제한하고 용량·기록 누락·검증 대기열 포화를 확인한다. 별도의 전투 기록 자동 삭제는 추가하지 않았다.
- 사고 의심 시 시각·빌드·영향 범위와 익명화한 근거를 보존한다. 로그인, 재화 원장, 지급 영수증, 미반영 결과를 대조한다. 토큰·키·계정 원문을 공유하지 않는다. 노출된 자격 증명의 폐기와 교체, 일시적 쓰기 제한, 복구, 재개는 운영자 승인과 검증을 거친다. 관찰 신호 단독으로 제재하지 않는다.

## 격리 검증 재현

```powershell
$server = '.\TempBuild\CDX3107\server'
dotnet build .\Server\Project333.PvpServer\Project333.PvpServer.csproj -c Release --artifacts-path .\TempBuild\CDX3107\artifacts -o $server
if ($LASTEXITCODE) { throw 'Build failed' }
& .\Server\Project333.RunAuthorityChecks\RunIsolatedRunAuthorityChecks.ps1 -ServerOutput $server -CheckBackupRestore
```

이 검사는 자체 생성한 로컬 PostgreSQL 18 클러스터와 합성 데이터만 받는다. 제한된 런타임 역할로 게임을 진행하고 서버 중지 후 별도 DB에 복원한다. 모든 public 표의 행 수·정렬된 내용 요약, 시퀀스 값, 인덱스 정의와 버전 집계를 비교한다. 생성한 테스트 결과와 덤프는 실행별 임시 폴더에 남는다. 운영 백업의 복구 가능성을 입증하는 검사는 별개다.

## CDX-20261231-07 실행 결과

- Release 서버 빌드 오류 0, 기존 경고 129. 잠금 게시와 NuGet 감사 통과. 설정 검사 11가지에서 정상·거부 결과를 확인했다. 3단계 합성 7그룹, 4단계 5그룹에 과부하와 오류 문자열 비기록 검사를 포함했다.
- 기본 서버와 권한 분리 서버 각각 184/184 통과. 프로세스 재시작·영수증 재처리·무DB 410 통과. 복원 전후 153개 비교 레코드 일치, 복원 사본에 미래 버전을 추가한 뒤 기동 거부를 확인했다.
- PowerShell 7 백업 상태 모의 검사 8건 통과. Windows PowerShell 5.1 직접 파일 실행은 이 PC의 실행 정책에 의해 차단됐다. 정책을 변경하지 않았다. 배포 도구 PowerShell·Bash 구문 및 합성 런타임 목록 4건 통과. 실서비스 전환은 시험하지 않았다.
- 상점·재시도·광고 모의 검사 25+9+15그룹, Unity 격리 사본 동기화 22개와 EditMode 74/74 통과. Android Java 브리지 컴파일 성공. 공식 1.7.0 AAR에서 공개 메서드와 minSdk 24를 대조했다. 전체 Android Gradle 빌드, 실기기, Google 검증 호출, 실제 광고는 확인하지 않았다. 1~2단계에서 기록한 전체 AI 검사의 기존 실패는 이번 범위 밖이다.
- 결과는 로컬 `TempBuild/CDX3107/`의 `security.log`, `full.log`, `default.log`, `publish.log`, `edit_12f5696267714b4d83b3d813ce71e096.xml`에 있다.
