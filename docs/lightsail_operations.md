# Lightsail 운영과 백업

갱신: 2026-11-15 (새 서울 Lightsail `3.39.162.215` 재구축 반영). 10월 15–19일 원본 운영 안내 및 2026-11-15 재구축(`AG-20261115-06`) 결과를 기준으로 정리한 문서다. [현재 확인 범위](current_project_status.md)를 함께 본다.

> 2027-01-01 KST · [운영 적용 결과](security_operations.md)를 우선한다. 운영 DB 백업 예약 복구와 실제 격리 복원, 호스트 내부 포트 차단, DB 역할 분리, ASP.NET Core 10.0.16 배포를 완료했다. 클라우드 방화벽과 Play Integrity 실기기 확인을 마치고 게임 서비스 자동 시작·복구를 적용했다.

## 연결 구조

```text
클라이언트 HTTPS/WSS → api.after333.com (DNS only → 3.39.162.215)
  → 서울 Lightsail의 Caddy :443 (HTTP :80은 인증/리다이렉트)
  → ASP.NET Core8 http://127.0.0.1:7333 (/opt/after333/current)
  → PostgreSQL18 localhost:5432 / project333_live
```

이전 Lightsail(`3.35.103.194`)은 삭제되었으며 현재 운영 인스턴스는 `3.39.162.215`(Ubuntu 24.04.5 LTS x86_64, 초기 릴리스 `/opt/after333/releases/Lightsail_20261115` → `/opt/after333/current`)다.

Cloudflare Tunnel을 실행하던 Windows PowerShell은 이전 운영 방식이다. Cloudflare에서 DNS를 관리하는 것과 HTTP 트래픽이 Cloudflare 프록시를 지나는 것은 별개다. 운영 DNS에 프록시를 다시 켜거나 이전 터널을 켜면 현재 검증한 직접 경로와 달라진다. 시험용 `api-staging.after333.com`을 운영URL 대신 쓰지 않는다.

## 서버 시작·종료·재시작

Lightsail의 Ubuntu SSH 터미널에서 실행한다. Windows PowerShell의 서버 실행 스크립트를 그대로 붙여 넣지 않는다.

```bash
# 시작
sudo systemctl start after333.service
# 종료
sudo systemctl stop after333.service
# 재시작 — 진행 중 전투에 영향을 주므로 점검 때 수행
sudo systemctl restart after333.service
# 읽기 전용 상태 확인
systemctl is-active after333.service
systemctl is-active caddy.service
```

확인한 배치에서 unit은 `/etc/systemd/system/after333.service`, 운영 drop-in은 `/etc/systemd/system/after333.service.d/99-after333-production.conf`, 운영 환경 파일은 `/etc/after333/server.production.env`다. Windows에서 매번 입력하던 DB/Google/LevelPlay 값은 이 보호된 서버 환경 파일을 systemd가 읽어 전달한다. root 소유0600을 유지하고 내용을 채팅·Git·일반 로그로 출력하지 않는다. `/etc/after333/server.env`는 이전 시험 설정이며 운영 파일과 혼동하지 않는다.

unit/drop-in을 수정한 경우 `sudo systemctl daemon-reload` 후 재시작한다. 환경 파일의 값만 바꾸면 재시작으로 새 프로세스에 반영된다. 서버 실행 파일/카드 JSON을 로컬에서만 바꿔도 서버의 현재 릴리스가 자동 갱신되는 것은 아니다. 기존 릴리스 게시·업로드·검증 절차를 따른다.

### 부팅 자동 시작과 장애 복구 (2027-01-01 KST)

운영 원본은 [서버 도구의 systemd 디렉터리](../Server/Project333.PvpServer/Tools/systemd)에서 관리한다. `after333.service`는 부팅 시 기존 PostgreSQL 18 클러스터와 내부 포트 보호 서비스가 정상 시작된 후 실행된다. 응용 프로그램 배포 폴더 밖에 설치해 릴리스를 교체해도 유지한다.

- `after333.service.d/zzzz-recovery.conf`가 [Restart=always](https://www.freedesktop.org/software/systemd/man/latest/systemd.service.html)와 10초 대기를 적용한다. 프로세스가 예기치 않게 정상 코드로 종료돼도 다시 시작한다. 종료·배포는 `systemctl stop after333.service`로 수행한다. 직접 중지한 서비스는 꺼진 상태를 유지하고 다음 부팅에 다시 켜진다.
- [시작 제한](https://www.freedesktop.org/software/systemd/man/latest/systemd.unit.html)은 수동 시작을 포함해 10분 동안 최대 5회다. 초과 시 자동 재시도를 멈춘다. 원인을 해결한 다음 `sudo systemctl reset-failed after333.service`, `sudo systemctl start after333.service` 순으로 복구한다.
- `after333-health.timer`가 부팅 2분 뒤부터 직전 검사 종료 약 45초 후에 다시 검사한다. `after333-health.service`는 로컬 `127.0.0.1:7333/health`에 5초 제한으로 접속한다. 동일한 서비스 실행 중 30초 간격으로 세 번 연속 연결 실패·시간 초과·빈 응답·수신 실패가 발생하면 [try-restart](https://www.freedesktop.org/software/systemd/man/latest/systemctl.html)를 요청한다. 관리 작업이 이미 대기 중이면 교체하지 않는다. HTTP 오류 응답도 응답으로 취급한다.
- 점검 중 복구 검사만 잠시 중단하려면 `sudo systemctl stop after333-health.timer after333-health.service`를 실행한다. 재개는 `sudo systemctl start after333-health.timer`로 한다. 게임 프로세스만 중지한 경우에는 검사기가 다시 켜지 않는다.
- 계정·카드·거래 상태를 수정하거나 중단된 전투를 다시 재생하지 않는다. 인스턴스 전원 복구, DB 자체 수리, 외부 HTTPS 장애, 패키지 업데이트 후 OS 자동 재부팅은 적용 범위 밖이다. 게임 프로세스가 중단되면 진행 중 전투는 기존 취소 정책을 따른다.

```bash
systemctl is-enabled after333.service after333-health.timer
systemctl show after333.service -p ActiveState -p Restart -p NRestarts -p Result
systemctl list-timers after333-health.timer
systemctl show after333-health.service -p Result -p ExecMainExitTimestamp
sudo journalctl -u after333-health.service -u after333.service --since '15 min ago' --no-pager
```

설치 위치는 `/etc/systemd/system/` 아래의 동일한 상대 경로 3개(소유자 root, 0644)와 `after333-health.sh`를 복사한 `/usr/local/sbin/after333-health`(root, 0755)다. 설치 시 셸 파일은 LF를 유지한다. `systemd-analyze verify`와 `systemctl daemon-reload` 후 게임과 타이머를 enable하고 타이머를 시작한다. 운영 설정을 되돌릴 때는 새 타이머와 검사 서비스만 중지하고 타이머와 게임의 부팅 등록을 disable한다. 게임은 정지하지 않는다. 위 네 파일만 분리한 뒤 daemon-reload하고 이전 정책과 실제 게임 상태를 확인한다.

### 우분투 자동 보안 업데이트와 게임 서버 (2026-12-09, `CC-20261209-03`, 사용자 적용)

- **사건:** 2026-12-09 15:01 KST(06:01 UTC) `unattended-upgrades`가 `libc6`·`libicu78`·커널 등을 갱신했다. `needrestart`가 15:02:57에 `after333.service`를 정상 종료했다가 다시 켰다(15:03~15:04 사이 3회). 그 결과 진행 중이던 골드 던전이 "Battle canceled because the server is shutting down."으로 무승패 취소됐다. 서버 동작 자체는 규칙대로였다.
- **적용 1:** `/etc/needrestart/conf.d/after333.conf`에 `$nrconf{override_rc}->{qr(^after333\.service$)} = 0;`을 넣었다. 이제 라이브러리가 갱신돼도 게임 서버를 자동 재시작하지 않는다. 새 라이브러리는 다음 배포나 수동 재시작 때 반영된다. 배포가 오래 없으면 한가한 시간에 수동으로 재시작한다.
- **적용 2:** `/etc/systemd/system/apt-daily-upgrade.timer.d/override.conf`에서 `OnCalendar=*-*-* 19:00 UTC`, `RandomizedDelaySec=20m`으로 바꿨다. 자동 업데이트가 매일 KST 04:00~04:20에 실행된다. 목록만 내려받는 `apt-daily.timer`는 기본값을 유지한다.
- **확인:** `systemctl list-timers apt-daily-upgrade.timer`의 NEXT가 `19:18 UTC`로 나왔다. `needrestart -r l -b`에는 `after333`가 나오지 않았다.
- **주의:** 커널 업데이트는 재부팅해야 적용된다. 계획된 재부팅 전에는 진행 중인 게임과 백업을 확인한다. 재부팅 후에는 자동 시작 결과, HTTPS·WSS·DB, 복구 타이머를 확인한다.

## 공개 엔드포인트 점검

Windows에서 프로젝트의 기존 도구로 HTTPS·상태·WebSocket을 검사할 수 있다.

```powershell
& 'C:\Project_333\Server\Project333.PvpServer\Tools\TestServerEndpoint.ps1' `
  -BaseUrl 'https://api.after333.com' `
  -ExpectedRequiredClientVersion '0.1.0-dev' `
  -TimeoutSeconds 15
```

`0.1.0-dev`는 이전 시점에 확인한 요구 버전이다. 향후 운영 호환 정책을 변경하면 그 값으로 검사한다. 운영DB/migration 정보의 전체 원문을 공개하지 말고 도구의 안전한 요약을 사용한다. HTTPS 실패 시 인증서 오류를 무시하거나 운영 도메인을 staging으로 바꿔 우회하지 않는다. Caddy/서버 상태와 DNS·인증서 발급 상태를 구분해 확인한다.

2026-12-31에는 UFW 비활성만 확인했다. Lightsail 콘솔의 IPv4·IPv6 규칙은 재확인이 필요하다. 이전 구성에서 방화벽은80/443 공개,22는 본인 공인IP/32와 필요한 Lightsail 브라우저SSH 허용을 사용했다.7333과5432에 외부 허용 규칙을 만들지 않는다. 공인IP가 바뀌면 SSH 백업도 시간 초과할 수 있다.

## 백업 확인

> **2027-01-01** · 21시 예약 복구 완료. 새 운영 백업을 수동 생성해 격리 복원 검증 후 등록된 작업으로 한 건 더 생성했다. 아래 검사기로 다음 정기 실행 결과를 확인한다.

```powershell
& .\Server\Project333.PvpServer\Tools\Test-LightsailBackupHealth.ps1
```

Windows 작업 이름은 `After333-Encrypted-DB-Backup`, 시간은 매일21시KST다.

```powershell
Get-ScheduledTaskInfo -TaskName 'After333-Encrypted-DB-Backup' |
  Select-Object LastRunTime, NextRunTime, LastTaskResult
```

종료 코드0만 보지 않고 최근 실행 시각과 새 백업 RunId·완료 시각·`CopiedToMyboxDrive`·검증 플래그를 함께 본다. 기존 외부 도구 `GetLightsailScheduledBackupStatus.ps1`은 이전 패키지 해시만 인식한다. 현행 점검에는 위 명령을 사용한다. 이 도구와 이전/복원 도구는 기존 세션 시각화의 `LightsailMigration_20261013`에 있고 Git 저장소의 Tools에 설치된 것으로 가정하지 않는다. 예약 실행용 보호된 패키지는 `%LOCALAPPDATA%\After333\Server\CloudBackup\Lightsail` 아래에 있다. 로컬 settings/작업XML/비밀키 내용을 공유하지 않는다.

실제 예약 관측 중에는 작업 수동 실행으로 기존 결과를 덮어쓰지 않는다. 예약 대상이 Lightsail 전용임을 확인하고 승인된 수동 백업에만 다음 명령을 사용한다.

```powershell
Start-ScheduledTask -TaskName 'After333-Encrypted-DB-Backup'
```

노트북이 꺼져 있으면 그 순간 백업하지 못한다. `StartWhenAvailable` 설정은 다음 실행 가능한 시점의 보충 시도이며, 로그인·MYBOX 연결·SSH/IP 허용·네트워크 조건이 여전히 필요하다. 지연/재시도/실패 가능성을 구분한다. 정해진21시 실행은2026-10-19에 확인했지만 전원 종료 후 보충 실행은 별도로 실측하지 않았다.

DB 일일 백업과 서버 외부 파일 수동 백업은 별개다.57개 파일의 기존 암호화 백업·웹 독립 다운로드 확인은 전체 호스트 복원이나 TLS/역할 비밀번호 백업을 뜻하지 않는다. 키를 덤프와 함께 공유하지 않고 PC 밖 보관을 유지한다. [MYBOX 상세](mybox_database_backup.md), [격리 복원 확인](postgres_restore_runbook.md).

## 관리자 선물함 지급 (서버 골드·티켓)

Lightsail 이전 이후에는 예전 Windows 로컬 `DeploymentSettings-20260909.clixml`(`project333` 로컬 DB) 대신, SSH 로컬 포트 포워딩(`127.0.0.1:15432 -> Lightsail 127.0.0.1:5432`)과 `ManageGifts.ps1 -UseEnvironmentDatabase` 옵션을 함께 사용해 운영 DB(`project333_live`)에 지급한다.
`5432` 포트를 외부에 개방하지 않으며, 상세 명령어와 단계별 절차는 [관리자 선물함 문서](gift_inbox.md#lightsail-운영-dbproject333_live-선물-지급-절차--2026-10-31-갱신)를 따른다.

## 시작 화면 공지·점검 예고 (2026-12-08, `CC-20261208-08`, 서버 배포 전)

이 기능이 들어간 서버를 배포한 뒤부터 쓸 수 있다. 서버는 `/server/status`를 받을 때마다 공지 파일을 확인하고(파일이 바뀐 경우만 다시 읽음), 내용이 있으면 `Notice`로 내려준다. **서버 재시작은 필요 없다.**

- 파일 위치: 환경변수 `PROJECT333_NOTICE_FILE`의 경로, 없으면 서버 실행 폴더(ContentRoot)의 `server_notice.json`.
- 형식(UTF-8): `{ "Message": "12월 10일 02:00~04:00 서버 점검이 있습니다.", "EndsAtUtc": "2026-12-09T19:00:00Z" }`. `Message`는 최대 200자 일반 텍스트. `EndsAtUtc`(선택)가 지나면 서버·앱 모두 표시하지 않는다.
- 공지를 내리려면 파일을 지우거나 `Message`를 비운다. JSON이 잘못되면 공지가 없는 것으로 처리한다.
- 앱은 시작 화면 위쪽 가운데 띠로 보여 주고(로그인 창 위에도 보임, X로 이번 실행 동안 숨김), 마지막 공지를 기기에 기억한다. 점검으로 서버를 멈춘 동안에는 '서버에 연결할 수 없습니다' 화면에 기억한 공지를 함께 보여 주므로, **점검 전에 미리 공지 파일을 올려 두고 앱이 한 번 받아 가게 한다.**

## 약관 버전·주소 환경변수 (2026-12-09, `CC-20261209-02`, `Lightsail_20261209_121920`에 배포됨)

`PROJECT333_TERMS_VERSION`, `PROJECT333_PRIVACY_VERSION`(기본 `2026-12-09`), `PROJECT333_TERMS_URL`, `PROJECT333_PRIVACY_URL`, `PROJECT333_ACCOUNT_DELETION_URL`(기본 after333.com 페이지). 약관·방침 본문을 바꾸면 버전을 올리고 재시작하면 모든 계정이 다음 시작 화면에서 다시 동의한다. 마이그레이션 `0028`(동의 기록·계정 삭제)은 서버 시작 시 자동 적용된다. 절차: [약관·계정 삭제](legal_consent_and_account_deletion.md).

닉네임(2026-12-10, CC-20261210-01, `Lightsail_20261210_202407`에 배포됨 — 2026-12-10 20:31 KST 0029 적용 확인): 마이그레이션 `0029`(플레이어 코드 발급, 미설정 계정 이름을 `모험가`로 교체)는 서버 시작 시 자동 적용된다. `PROJECT333_REQUIRE_NICKNAME=true`는 닉네임 없는 계정의 런·골드 던전 시작을 서버에서 거부한다 — **닉네임 창이 들어간 새 앱을 배포한 뒤에** 환경 파일에 넣고 재시작한다(기본 꺼짐). 부적절한 닉네임 초기화 SQL: [닉네임](account_nickname.md).

덱 빌딩 리롤(2026-12-12, CC-20261212-01, `Lightsail_20261212_004534`에 배포됨 — 사용자 보고, 재배포 안내 4M·5M 사용): 마이그레이션 `0030_draft_offer_rerolls`(`draft_runs.draft_rerolls_used` 열 추가 + `draft_run_rerolls` 표 생성, 기존 데이터 변경 없음)는 서버 시작 시 자동 적용된다. 재배포 안내 4번이 `Migration files differ: STOP before deployment`로 멈추면 [재배포 안내](lightsail_redeploy.md)의 4M·5M에 새 마이그레이션 이름 `0030_draft_offer_rerolls`를 넣어 진행한다(기존 0001~0029 불변·0030만 추가 검사, 서버 중지 후 운영 DB 상태 확인·백업, 전환·시작, 적용 확인). 리롤 버튼은 새 앱에만 있으므로 서버를 먼저 배포해도 구버전 앱에는 영향이 없다(응답에 필드만 추가). 새 앱이 구버전 서버에 붙으면 버튼은 `리롤 0/3` 비활성으로 보인다.

## 배포·장애·원복

**재배포 명령 전체는 [재배포 안내](lightsail_redeploy.md)** (사용자 PC의 `바탕 화면\서버재배포.txt`와 같은 내용, 2026-12-12 저장소에 복사). 새 SQL 마이그레이션이 든 릴리스는 4번 검사가 `AssertionError: Migration files differ: STOP before deployment`로 항상 멈춘다 — 설계상 정상이며, 이때 4번·5번 대신 4M(기존 SQL 불변·입력한 새 마이그레이션만 추가 검사)·5M(서버 중지 → 운영 DB 마이그레이션 상태 확인 → 서버 디스크 백업·검증 → 전환·시작 → 적용 확인)을 쓴다. 업로드 폴더는 그대로 다시 쓴다.

새 Lightsail(`3.39.162.215`)도 기존과 동일한 `/opt/after333/releases/<ReleaseName>` → `/opt/after333/current` 심볼릭 링크, `/home/ubuntu/after333-upload`, `after333.service`, `LightsailDefaultKey-ap-northeast-2.pem` 구조로 구축되어 있어 **기존 6단계 재배포·원복 절차를 그대로 사용할 수 있다**. 다만 인스턴스 재구축으로 호스트 키가 바뀌었으므로 다음 2가지를 먼저 확인한다.

1. **`known_hosts` 갱신 (최초 1회)**: `api.after333.com`에 대해 이전 인스턴스의 호스트 키가 남아 있으면 `ssh` / `scp`가 `REMOTE HOST IDENTIFICATION HAS CHANGED` 오류로 차단된다. Windows PowerShell에서 아래 명령으로 이전 키를 제거한 뒤 새 호스트 키를 등록한다.
   ```powershell
   ssh-keygen -R api.after333.com
   ```
   (`3.39.162.215` 직접 접속은 `LightsailDefaultKey-ap-northeast-2.pem` 인증이 확인되어 있다.)
2. **재배포 전 운영 DB 백업**: 현재 Windows 예약 작업 `After333-Encrypted-DB-Backup`은 `BackupPostgresToMybox.ps1`을 가리키고 있으므로, 운영 Lightsail(`project333_live`)을 즉시 백업할 때는 기존 `LightsailMigration_20261013\BackupLightsailToMybox.ps1` 및 `GetLightsailScheduledBackupStatus.ps1`을 사용한다(예약 작업도 필요 시 Lightsail용 래퍼로 맞춘다).

유효한 최신 백업과 릴리스·outbox를 보존한 후 변경한다. 서버 중단으로 미완료 전투는 무승패 취소하며, 이미 확정된 결과는 내구성 저널에서 멱등 반영된다. 예전 노트북 서버와 Lightsail이 각자 다른 DB로 동시에 쓰지 않도록 한다. 전환 뒤 새 데이터가 생긴 상태에서는 DNS만 옛 노트북으로 되돌리지 않는다. 최신DB와 outbox를 보존·검증해 역이관하는 별도 복구 절차가 필요하다. 오늘 이 절차를 실행한 것은 아니다.
