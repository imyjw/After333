# After333 Lightsail 재시작·재배포

> 저장소 사본(2026-12-12, CC-20261212-02): 사용자 PC `바탕 화면\서버재배포.txt`와 같은 내용이다. 한쪽을 고치면 다른 쪽도 맞춘다. 새 SQL 마이그레이션이 든 릴리스는 "새 DB 마이그레이션이 있을 때"의 4M·5M을 쓴다.

2026-10-21 작성. 기존 이전 도구와 현재 프로젝트 소스를 확인한 안내다. 이 문서를 작성하면서 운영 서버에 접속하거나 배포·재시작하지 않았다.

## 재시작만 할 때

Lightsail 콘솔에서 해당 인스턴스의 **SSH 연결**을 열고 Ubuntu 터미널에서 실행한다.

```bash
sudo systemctl restart after333.service
systemctl is-active after333.service
```

`active`이면 프로세스가 실행 중이다. 아래 6번의 외부 접속 점검도 통과해야 공개 접속을 확인한 것이다. 종료는 `sudo systemctl stop after333.service`, 시작은 `sudo systemctl start after333.service`다.

DB·Google·광고 설정은 `/etc/after333/server.production.env`에서 읽으므로 예전처럼 비밀번호를 매번 입력하지 않는다. 이 파일의 내용을 출력하거나 교체하지 않는다. unit/drop-in을 편집한 경우에만 `sudo systemctl daemon-reload` 후 재시작한다.

**재시작은 Lightsail에 이미 있는 파일을 다시 실행한다. Windows에서 수정한 코드가 자동으로 업로드되지는 않는다.**

## 코드 수정 후 재배포할 때

흐름은 `Windows에서 게시 → 새 폴더 업로드 → 파일 검증·설치 → 실행 경로 전환 → 시작 → 접속 점검`이다. 모든 작업이 성공하기 전에는 다음 단계로 넘어가지 않는다.

아래 1~6번은 새 DB 마이그레이션이 없는 배포용이다. 4번은 새 릴리스의 마이그레이션 파일이 기존 릴리스와 완전히 같을 때만 통과한다. SQL 파일이 추가된 릴리스(예: 0029, 0030)는 4번에서 `Migration files differ: STOP before deployment`로 멈추며, 그때는 아래 **"새 DB 마이그레이션이 있을 때"의 4M·5M**으로 진행한다. 서버는 시작할 때 미적용 SQL을 실행하므로 파일 차이를 무시하고 진행하지 않는다.

### 1. 준비

- 플레이 중인 사람이 없는 시간에 진행한다. 서버 중단으로 끝나지 않은 전투는 무승패 취소된다.
- 최근 DB 자동 백업이 정상 완료됐는지 확인한다. 새 백업을 원하면 **Windows PowerShell**에서 아래 명령을 실행한다. MYBOX가 연결돼 있고 SSH 접속이 가능해야 한다.

```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force
Start-ScheduledTask -TaskName 'After333-Encrypted-DB-Backup'
```

첫 줄은 현재 PowerShell 창에서만 스크립트 실행을 허용한다. 창을 닫으면 해제된다. 백업 시작 명령은 백업 완료를 기다리지 않는다. 다음 읽기 전용 도구를 실행해 새 실행 시각·RunId와 `CopiedToMyboxDrive`, 검증 플래그를 확인한다. 아직 이전 결과라면 잠시 후 상태만 다시 확인하며, 백업 시작 명령을 반복하지 않는다.

```powershell
& 'C:\Users\youndonghyeok\.codex\visualizations\2026\09\09\01a08439-297d-79c0-a9dc-a0153e47e32b\LightsailMigration_20261013\GetLightsailScheduledBackupStatus.ps1'
```

### 2. Windows에서 새 서버 파일 만들기
59line의   -Notes ''에 주제를 써넣는다.
**Windows PowerShell**에서 실행한다. 아래 3번까지 같은 창을 유지한다. 아직 운영 서버를 끄지 않는다.

```powershell
Set-Location 'C:\Project_333'
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force
$ErrorActionPreference = 'Stop'
$env:Path = 'C:\Program Files\dotnet;' + $env:Path

$releaseName = 'Lightsail_' + (Get-Date -Format 'yyyyMMdd_HHmmss')
$releaseDirectory = Join-Path 'C:\Project_333\Builds\Server\Releases' $releaseName

& .\Server\Project333.PvpServer\Tools\PublishServer_Release.ps1 `
  -OutputPath $releaseDirectory `
  -Configuration Release `
  -ClientVersion '0.1.0-dev' `
  -Notes '산군,마법증폭진추가'

$manifestPath = Join-Path $releaseDirectory 'project333_server_publish_manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    throw '게시가 완료되지 않았습니다. 업로드하지 마세요.'
}
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$manifestSha = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash
Write-Host "Release folder: $releaseName"
Write-Host "BuildId: $($manifest.BuildId)"
Write-Host "Manifest SHA256: $manifestSha"
```

`Publish complete`와 마지막 세 줄을 확인한다. **Release folder와 Manifest SHA256을 따로 메모한다.** 경고가 아니라 빌드 오류가 나면 중단한다. `0.1.0-dev`는 현재까지 확인한 클라이언트 요구 버전이며, 버전 정책을 변경한 경우에는 그에 맞춰야 한다.

프로젝트 전체의 현재 서버 코드를 게시한다. `Notes`는 기록용이며, 특정 수정만 골라서 빌드하는 기능이 아니다.

### 3. Windows에서 Lightsail로 업로드

**같은 Windows PowerShell**에서 실행한다.

```powershell
$lightsailKey = Join-Path $env:USERPROFILE 'Downloads\LightsailDefaultKey-ap-northeast-2.pem'
if (-not (Test-Path -LiteralPath $lightsailKey -PathType Leaf)) {
    throw 'SSH 개인키 파일 경로를 확인해주세요.'
}

& ssh -i $lightsailKey ubuntu@api.after333.com `
  'mkdir -p /home/ubuntu/after333-upload'
if ($LASTEXITCODE -ne 0) { throw 'SSH 접속에 실패했습니다.' }

& scp -i $lightsailKey -r $releaseDirectory `
  'ubuntu@api.after333.com:/home/ubuntu/after333-upload/'
if ($LASTEXITCODE -ne 0) { throw '업로드에 실패했습니다. 다음 단계로 넘어가지 마세요.' }

Write-Host "UPLOAD COMPLETE: $releaseName"
Write-Host "Manifest SHA256: $manifestSha"
```

SSH 시간 초과가 나면 노트북의 현재 공인 IP가 Lightsail의 22번 허용 대상인지 확인한다. 7333·5432를 외부에 열어서 해결하지 않는다. 개인키·비밀번호를 공유하지 않는다.

### 4. Ubuntu에서 업로드 검증 후 새 릴리스 설치

**Lightsail의 Ubuntu SSH 터미널**에서 아래 블록 전체를 붙여 넣는다. 처음 두 입력에는 2번에서 메모한 실제 값을 넣는다. 예시 이름을 그대로 입력하지 않는다.

성공해도 아직 기존 실행 경로와 프로세스는 바뀌지 않는다.

```bash
read -r -p 'Release folder: ' releaseName
read -r -p 'Manifest SHA256: ' manifestSha
sudo bash -s -- "$releaseName" "$manifestSha" <<'BASH'
set -euo pipefail
name=$1
expected_hash=$2
[[ "$name" =~ ^Lightsail_[0-9]{8}_[0-9]{6}$ ]]
src="/home/ubuntu/after333-upload/$name"
dst="/opt/after333/releases/$name"
test -d "$src"
test ! -L "$src"
test ! -e "$dst"
test ! -L "$dst"
test -L /opt/after333/current

python3 - "$src" "$expected_hash" <<'PY'
import hashlib, json, re, sys
from pathlib import Path, PurePosixPath

src = Path(sys.argv[1])
expected = sys.argv[2].strip().lower()
assert re.fullmatch(r'[0-9a-f]{64}', expected), 'Invalid manifest SHA256'
assert not any(p.is_symlink() for p in src.rglob('*')), 'Upload contains links'
manifest_path = src / 'project333_server_publish_manifest.json'
assert hashlib.sha256(manifest_path.read_bytes()).hexdigest() == expected, 'Manifest hash differs'
m = json.loads(manifest_path.read_text(encoding='utf-8-sig'))
assert m['SchemaVersion'] == 2 and m['PublishExitCode'] == 0
seen = set()
for row in m['PublishedFiles']:
    rel = row['RelativePath']
    parts = PurePosixPath(rel)
    assert not parts.is_absolute() and '..' not in parts.parts and '\\' not in rel
    assert rel not in seen, 'Duplicate manifest path'
    seen.add(rel)
    p = src / rel
    assert p.is_file() and p.stat().st_size == row['Length'], 'Missing file or size differs: ' + rel
    assert hashlib.sha256(p.read_bytes()).hexdigest() == row['Sha256'].lower(), 'File hash differs: ' + rel
actual = {p.relative_to(src).as_posix() for p in src.rglob('*') if p.is_file()}
assert actual == seen | {'project333_server_publish_manifest.json'}, 'Unexpected files'
for required in ('Project333.PvpServer.dll', 'Project333.PvpServer.deps.json',
                 'Project333.PvpServer.runtimeconfig.json', 'Data/cards.json', 'Data/pve_ai_decks.json'):
    assert required in seen, 'Required file missing: ' + required
old = Path('/opt/after333/current').resolve(strict=True)
assert old.parent == Path('/opt/after333/releases'), 'Unexpected current release'
def migrations(root):
    return {p.name: hashlib.sha256(p.read_bytes()).hexdigest()
            for p in (root / 'Persistence/Migrations').glob('*.sql')}
assert migrations(src) and migrations(src) == migrations(old), 'Migration files differ: STOP before deployment'
print('BuildId:', m['BuildId'])
print('Verified files:', len(seen))
print('Migration files unchanged: OK')
PY

cp -a -- "$src" "$dst"
chown -R root:after333 "$dst"
find "$dst" -type d -exec chmod 0750 {} +
find "$dst" -type f -exec chmod 0640 {} +
sudo -u after333 test -r "$dst/Project333.PvpServer.dll"
printf 'RELEASE PREPARED: %s\n' "$dst"
BASH
```

`RELEASE PREPARED`까지 나와야 다음 단계로 넘어간다. 중간에 실패하면 현재 서버는 계속 이전 릴리스를 사용한다. 오류를 무시하고 5번을 실행하지 않는다. `AssertionError: Migration files differ: STOP before deployment`가 나왔다면 새 마이그레이션이 있는 릴리스다 — 아래 4M·5M을 사용한다.

### 5. Ubuntu에서 실행 경로 전환 후 시작

이 단계에서 잠시 접속이 끊긴다. **Ubuntu SSH 터미널**에서 실행한다. 다시 동일한 Release folder를 입력한다.

```bash
read -r -p 'Release folder: ' releaseName
sudo bash -s -- "$releaseName" <<'BASH'
set -euo pipefail
name=$1
[[ "$name" =~ ^Lightsail_[0-9]{8}_[0-9]{6}$ ]]
new="/opt/after333/releases/$name"
test -d "$new"
test ! -L "$new"
test -L /opt/after333/current
sudo -u after333 test -r "$new/Project333.PvpServer.dll"
old=$(readlink -e /opt/after333/current)
[[ "$old" == /opt/after333/releases/* && "$old" != "$new" ]]
previous="/opt/after333/previous-$name"
pending="/opt/after333/.current-$name"
test ! -e "$previous"
test ! -L "$previous"
test ! -e "$pending"
test ! -L "$pending"
ln -s -- "$old" "$previous"
ln -s -- "$new" "$pending"
printf 'Previous release retained: %s\n' "$old"
printf 'Rollback link: %s\n' "$previous"
systemctl stop after333.service
mv -Tf -- "$pending" /opt/after333/current
systemctl start after333.service
systemctl is-active after333.service
printf 'Current release: '
readlink -e /opt/after333/current
BASH
```

`active`와 새 릴리스 경로를 확인한다. 중간에 실패하면 반복 실행으로 덮어쓰지 말고 오류와 출력된 경로를 보존한다. 현재 DB·환경 파일·전투 결과 outbox는 이 명령이 교체하지 않는다. DB를 예전 백업으로 복원하지 않는다.

### 6. Windows에서 공개 접속 확인

서버 시작 후 잠시 기다린 뒤 **Windows PowerShell**에서 실행한다.

```powershell
& 'C:\Project_333\Server\Project333.PvpServer\Tools\TestServerEndpoint.ps1' `
  -BaseUrl 'https://api.after333.com' `
  -ExpectedRequiredClientVersion '0.1.0-dev' `
  -TimeoutSeconds 15
```

`Server endpoint smoke test passed.`를 확인한다. 앱에서 로그인과 짧은 AI 전투도 확인한다. `Deployment.Status=Ok` 자체는 새 BuildId 확인 기능이 아니므로, 4번의 BuildId와 5번의 새 실행 경로 확인을 함께 사용한다.

AI 서버 판단 수정 자체는 이 서버 배포로 반영된다. 카드 표시·승패 배너 같은 클라이언트 화면 수정은 별도로 새 앱을 빌드·설치해야 한다.

## 새 DB 마이그레이션이 있을 때 (4번에서 `Migration files differ` 오류가 날 때)

2026-12-12 추가(CC-20261212-01). 위 4번 검사는 **SQL 파일이 하나라도 추가되면** `AssertionError: Migration files differ: STOP before deployment`로 멈춘다(0029·0030처럼 마이그레이션이 새로 생긴 릴리스는 항상 여기서 멈춘다). 이때 4번은 아무것도 설치하지 않았으므로 현재 서버는 그대로 돌고 있다. 업로드한 폴더도 그대로 쓰면 되므로 2·3번을 다시 하지 않는다.

이 경우 4번·5번 대신 아래 **4M·5M**을 실행하고, 그다음 6번을 그대로 한다.

- 4M은 기존 SQL 파일 내용이 한 글자도 바뀌지 않았고, **입력한 새 마이그레이션만** 추가됐는지 검사한다. 기존 파일이 바뀌었거나 다른 파일이 추가됐으면 멈춘다 — 이때는 배포하지 말고 확인을 요청한다.
- 5M은 서버를 멈춘 뒤 운영 DB가 기존 릴리스와 같은 마이그레이션까지 적용된 상태인지 확인하고, 서버 디스크에 DB 백업을 새로 만들어 검증한 다음 새 릴리스로 전환·시작한다. 새 서버가 시작하면서 새 마이그레이션을 자동 적용한다.
- 새 마이그레이션 이름은 배포 안내(PROGRESS·`docs/lightsail_operations.md`)에서 확인한다. 예: 2026-12-12 리롤 배포는 `0030_draft_offer_rerolls`. 여러 개면 쉼표로 구분한다(`0030_a,0031_b`). `.sql`은 붙이지 않는다.
- 1번의 MYBOX 백업도 먼저 해 둔다(5M의 서버 디스크 백업은 그것을 대체하지 않는다).

### 4M. Ubuntu에서 업로드 검증(새 마이그레이션 허용) 후 새 릴리스 설치

**Lightsail의 Ubuntu SSH 터미널**에 블록 전체를 붙여 넣는다. 세 번 묻는다: Release folder, Manifest SHA256(2번에서 메모한 값), 새 마이그레이션 이름.

```bash
read -r -p 'Release folder: ' releaseName
read -r -p 'Manifest SHA256: ' manifestSha
read -r -p 'New migrations (comma separated, no .sql): ' newMigrations
sudo bash -s -- "$releaseName" "$manifestSha" "$newMigrations" <<'BASH'
set -euo pipefail
name=$1
expected_hash=$2
new_migrations=$3
[[ "$name" =~ ^Lightsail_[0-9]{8}_[0-9]{6}$ ]]
src="/home/ubuntu/after333-upload/$name"
dst="/opt/after333/releases/$name"
test -d "$src"
test ! -L "$src"
test ! -e "$dst"
test ! -L "$dst"
test -L /opt/after333/current

python3 - "$src" "$expected_hash" "$new_migrations" <<'PY'
import hashlib, json, re, sys
from pathlib import Path, PurePosixPath

src = Path(sys.argv[1])
expected = sys.argv[2].strip().lower()
wanted = {n.strip().removesuffix('.sql') + '.sql' for n in sys.argv[3].split(',') if n.strip()}
assert wanted, 'Enter at least one new migration name'
assert all(re.fullmatch(r'[0-9]{4}_[a-z0-9_]+\.sql', n) for n in wanted), 'Invalid migration name'
assert re.fullmatch(r'[0-9a-f]{64}', expected), 'Invalid manifest SHA256'
assert not any(p.is_symlink() for p in src.rglob('*')), 'Upload contains links'
manifest_path = src / 'project333_server_publish_manifest.json'
assert hashlib.sha256(manifest_path.read_bytes()).hexdigest() == expected, 'Manifest hash differs'
m = json.loads(manifest_path.read_text(encoding='utf-8-sig'))
assert m['SchemaVersion'] == 2 and m['PublishExitCode'] == 0
seen = set()
for row in m['PublishedFiles']:
    rel = row['RelativePath']
    parts = PurePosixPath(rel)
    assert not parts.is_absolute() and '..' not in parts.parts and '\\' not in rel
    assert rel not in seen, 'Duplicate manifest path'
    seen.add(rel)
    p = src / rel
    assert p.is_file() and p.stat().st_size == row['Length'], 'Missing file or size differs: ' + rel
    assert hashlib.sha256(p.read_bytes()).hexdigest() == row['Sha256'].lower(), 'File hash differs: ' + rel
actual = {p.relative_to(src).as_posix() for p in src.rglob('*') if p.is_file()}
assert actual == seen | {'project333_server_publish_manifest.json'}, 'Unexpected files'
for required in ('Project333.PvpServer.dll', 'Project333.PvpServer.deps.json',
                 'Project333.PvpServer.runtimeconfig.json', 'Data/cards.json', 'Data/pve_ai_decks.json'):
    assert required in seen, 'Required file missing: ' + required
old = Path('/opt/after333/current').resolve(strict=True)
assert old.parent == Path('/opt/after333/releases'), 'Unexpected current release'
def migrations(root):
    return {p.name: hashlib.sha256(p.read_bytes()).hexdigest()
            for p in (root / 'Persistence/Migrations').glob('*.sql')}
old_sql = migrations(old)
new_sql = migrations(src)
assert old_sql and new_sql, 'Migration folder missing'
assert set(old_sql) <= set(new_sql), 'An old migration was removed: STOP'
changed = sorted(n for n, digest in old_sql.items() if new_sql[n] != digest)
assert not changed, 'Existing migration changed: STOP ' + ', '.join(changed)
added = set(new_sql) - set(old_sql)
assert added == wanted, 'Added migrations differ from the ones entered: STOP added=' + ', '.join(sorted(added))
assert min(added) > max(old_sql), 'A new migration is not after the latest existing one: STOP'
print('BuildId:', m['BuildId'])
print('Verified files:', len(seen))
print('Existing', len(old_sql), 'migration files unchanged (latest ' + max(old_sql) + ')')
print('New migrations to apply at start:', ', '.join(sorted(added)))
PY

cp -a -- "$src" "$dst"
chown -R root:after333 "$dst"
find "$dst" -type d -exec chmod 0750 {} +
find "$dst" -type f -exec chmod 0640 {} +
sudo -u after333 test -r "$dst/Project333.PvpServer.dll"
printf 'RELEASE PREPARED: %s\n' "$dst"
BASH
```

`Existing N migration files unchanged`, `New migrations to apply at start: …`, `RELEASE PREPARED`까지 나와야 5M으로 넘어간다. 실패하면 현재 서버는 계속 이전 릴리스를 사용한다.

### 5M. Ubuntu에서 서버 중지 → 운영 DB 상태 확인·백업 → 전환·시작

이 단계에서 잠시 접속이 끊긴다. **Ubuntu SSH 터미널**에서 실행하고 같은 Release folder를 입력한다.

```bash
read -r -p 'Release folder: ' releaseName
sudo bash -s -- "$releaseName" <<'BASH'
set -euo pipefail
name=$1
[[ "$name" =~ ^Lightsail_[0-9]{8}_[0-9]{6}$ ]]
new="/opt/after333/releases/$name"
test -d "$new"
test ! -L "$new"
test -L /opt/after333/current
sudo -u after333 test -r "$new/Project333.PvpServer.dll"
old=$(readlink -e /opt/after333/current)
[[ "$old" == /opt/after333/releases/* && "$old" != "$new" ]]
previous="/opt/after333/previous-$name"
pending="/opt/after333/.current-$name"
test ! -e "$previous"
test ! -L "$previous"
test ! -e "$pending"
test ! -L "$pending"

# What the running release already applied: its migration count and latest name.
# (Temporary files, no line continuations or process substitution: these broke when pasted.)
mig_old=$(mktemp)
mig_new=$(mktemp)
find "$old/Persistence/Migrations" -maxdepth 1 -name '*.sql' -printf '%f\n' | LC_ALL=C sort > "$mig_old"
find "$new/Persistence/Migrations" -maxdepth 1 -name '*.sql' -printf '%f\n' | LC_ALL=C sort > "$mig_new"
old_count=$(wc -l < "$mig_old")
old_latest=$(tail -n 1 "$mig_old")
old_latest=${old_latest%.sql}
new_list=$(LC_ALL=C comm -13 "$mig_old" "$mig_new")
rm -f -- "$mig_old" "$mig_new"
test -n "$new_list"
printf 'Live DB must be at: %s|%s\n' "$old_count" "$old_latest"
printf 'Will apply at start:\n%s\n' "$new_list"

ln -s -- "$old" "$previous"
ln -s -- "$new" "$pending"
printf 'Previous release retained: %s\n' "$old"
printf 'Rollback link: %s\n' "$previous"
systemctl stop after333.service

# The LIVE database must be exactly where the old release left it.
schema_state=$(sudo -u postgres /usr/lib/postgresql/18/bin/psql -X --no-password -p 5432 -d project333_live -At -v ON_ERROR_STOP=1 -c "SELECT count(*)::text || '|' || max(version) FROM schema_migrations;")
[[ "$schema_state" == "$old_count|$old_latest" ]] || {
  printf 'Unexpected live schema; server remains STOPPED: %s\n' "$schema_state" >&2
  exit 1
}

# Fresh backup while the app is stopped; configuration and the result outbox are not changed.
umask 077
test ! -L /var/backups/after333
install -d -m 0700 -o root -g root /var/backups/after333
backup=$(mktemp -d "/var/backups/after333/PreMigration_$(date -u +%Y%m%dT%H%M%SZ)_XXXXXX")
printf '%s\n' "$old" > "$backup/previous-release.txt"
printf '%s\n' "$new" > "$backup/new-release.txt"
printf '%s\n' "$new_list" > "$backup/new-migrations.txt"
timeout 600 sudo -u postgres /usr/lib/postgresql/18/bin/pg_dump --host=/var/run/postgresql --port=5432 --username=postgres --dbname=project333_live --no-password --format=custom --lock-wait-timeout=10s > "$backup/project333_live.dump" 2> "$backup/private.log"
test -s "$backup/project333_live.dump"
timeout 180 /usr/lib/postgresql/18/bin/pg_restore --file=/dev/null "$backup/project333_live.dump" 2>> "$backup/private.log"
sha256sum "$backup/project333_live.dump" > "$backup/dump.sha256"
printf 'PRE-MIGRATION DB BACKUP VERIFIED: %s\n' "$backup"
cat "$backup/dump.sha256"

mv -Tf -- "$pending" /opt/after333/current
systemctl start after333.service
sleep 15
systemctl is-active after333.service
printf 'Current release: '
readlink -e /opt/after333/current
journalctl -u after333.service --since '-2 min' --no-pager | grep -E 'Applying migration|Unhandled|Exception|fail' | tail -20 || true
sudo -u postgres /usr/lib/postgresql/18/bin/psql -X --no-password -p 5432 -d project333_live -At -c "SELECT 'schema now: ' || count(*)::text || '|' || max(version) FROM schema_migrations;"
BASH
```

확인할 것: `Live DB must be at: …`, `PRE-MIGRATION DB BACKUP VERIFIED`, `active`, 새 릴리스 경로, `[db] Applying migration <새 이름>...` 줄, 마지막 `schema now:`가 기존 개수+새 개수와 새 마이그레이션 이름이다(예: 0030 배포면 `schema now: 30|0030_draft_offer_rerolls`).

- `Unexpected live schema; server remains STOPPED`가 나오면 서버가 멈춘 상태다. 운영 DB가 예상과 다르다는 뜻이므로 블록을 다시 실행하지 말고 출력 전체를 보존해 확인을 요청한다. 임시로 기존 서버를 다시 켜려면 `sudo systemctl start after333.service`(아직 전환 전이므로 기존 릴리스가 실행된다). 단 이 경우 `/opt/after333/previous-<Release folder>`와 `.current-<Release folder>` 링크가 남아 같은 이름으로 5M을 다시 실행할 수 없으니, 확인 후 지운다.
- `active`가 아니거나 Exception이 보이면 오류·백업 경로·이전 릴리스 경로를 보존한다. 새 마이그레이션은 이미 적용됐을 수 있으므로 DB를 백업으로 덮어쓰지 않는다. 0030처럼 **열·표만 추가하는** 마이그레이션은 아래 "기존 릴리스로 되돌리기"로 코드만 이전 릴리스로 돌려도 이전 서버가 정상 동작한다(추가된 열·표는 무시). 기존 데이터를 바꾸는 마이그레이션(예: 0029 닉네임 이름 교체)은 코드 원복으로 데이터가 돌아오지 않는다.

그다음 6번 공개 접속 확인을 그대로 한다.

## 문제가 있을 때 기존 릴리스로 되돌리기

이 절차처럼 DB 마이그레이션 파일을 바꾸지 않은 코드 배포용 원복이다. 임의의 DB 변경까지 되돌리는 절차가 아니다. 기존 릴리스 폴더를 지우지 않았어야 한다.

**Ubuntu SSH 터미널**에서, 방금 배포한 Release folder를 입력한다.

```bash
read -r -p '실패한 배포의 Release folder: ' releaseName
sudo bash -s -- "$releaseName" <<'BASH'
set -euo pipefail
name=$1
[[ "$name" =~ ^Lightsail_[0-9]{8}_[0-9]{6}$ ]]
previous="/opt/after333/previous-$name"
test -L "$previous"
old=$(readlink -e "$previous")
[[ "$old" == /opt/after333/releases/* ]]
sudo -u after333 test -r "$old/Project333.PvpServer.dll"
test -L /opt/after333/current
pending="/opt/after333/.rollback-$name"
test ! -e "$pending"
test ! -L "$pending"
ln -s -- "$old" "$pending"
systemctl stop after333.service
mv -Tf -- "$pending" /opt/after333/current
systemctl start after333.service
systemctl is-active after333.service
printf 'Restored release: '
readlink -e /opt/after333/current
BASH
```

그다음 6번 공개 접속 점검을 다시 수행한다. 운영 주소는 `https://api.after333.com`을 유지하며 예전 노트북 터널 서버를 켜지 않는다.

## 안내의 범위

이 안내는 확인된 `/opt/after333/current`·`after333.service` 설치 구조용이다. 예전 서버 파일 수동 백업 도구 중에는 최초 릴리스 경로를 고정해서 검증하는 것이 있어, 새 릴리스 배포 뒤에는 도구의 대상 경로를 갱신해야 할 수 있다. 매일 DB 백업과는 별개다.

이 문서의 명령은 실제 운영 서버에서 실행하지 않았다. 기존 프로젝트 도구와 설치 기록을 대조했고 명령 구문을 검사했으며, 새 빌드·파일 전송·운영 접속·원복 성공은 사용자가 실행한 결과로 확인해야 한다.
