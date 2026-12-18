# 닉네임과 플레이어 코드 (CC-20261210-01)

## 사용자 결정 (2026-12-10)

- 모든 유저는 첫 로그인 직후 닉네임을 정해야 게임을 시작할 수 있다. 기존 유저도 전부 다음 접속 때 닉네임 창이 떠서 정해야 한다.
- 닉네임은 **중복 허용**. 계정 구별은 닉네임과 별도인 **고유 플레이어 코드**(바뀌지 않음)로 한다.
- 규칙: **2~10자, 한글 완성형·영문·숫자만**(띄어쓰기·특수문자·이모지·자모만 불가), 금칙어 차단.
- 변경: 설정 메뉴에서 **30일에 한 번, 무료**. 유료 변경권 없음(유료 결제 보류).
- 표시 위치(1차): 시작 화면 계정 패널(닉네임 + 작은 플레이어 코드), 로그인 완료 문구, 설정 메뉴. **전투 화면 상대 닉네임 표시는 2차로 보류**(서버 AI 대체 시 표시 방식도 그때 결정).
- 서버 차단(런·골드 던전 시작 거부)은 환경변수로 두고 **새 앱 배포 후 켠다**.

## 규칙 원본

`Assets/Project333/Runtime/Application/Accounts/NicknameRules.cs` 한 파일을 앱과 서버가 같이 쓴다(서버 csproj가 링크). 앱은 입력 즉시 안내, 서버가 최종 검사.

- 길이 2~10(앞뒤 공백 제거 후), 문자 `가-힣`·`A-Z`·`a-z`·`0-9`.
- 금칙어: 운영 사칭(운영자·관리자·개발자·공식·33OR3·After333(이전 이름)·Team333 등), 욕설·비하(한/영). 대소문자 무시, 글자 사이 숫자 무시(`시1발`, `Fu1ck`). 짧은 예약어(`GM`, `admin`, `운영`, `관리`, 임시 이름 `모험가`)는 **이름 전체가 같을 때만** 차단. 금칙어를 추가하려면 이 파일을 고쳐 서버 배포 + 앱 빌드(앱만 늦으면 서버가 거부하고 앱이 사유를 표시).
- 플레이어 코드: 8자, `ABCDEFGHJKMNPQRSTUVWXYZ23456789`(0/O/1/I/L 제외), 화면 표기 `#ABCD2345`.

## 서버

- 마이그레이션 `0029_account_nicknames.sql`:
  - `accounts.nickname_set_at`(null = 닉네임을 정해야 함), `nickname_changed_at`(30일 제한 기준), `player_code`(not null, unique, 기본값 함수 `project333_new_player_code()`로 새 계정 자동 발급).
  - 기존 계정 전부 코드 발급, 닉네임 미설정 계정의 `display_name`을 `모험가`로 바꿈(예전 Google 로그인이 넣은 Google 이름 = 실명일 수 있는 값 제거). 탈퇴 계정은 `탈퇴한 사용자` 유지.
- 새 Google 계정은 Google 이름 대신 `모험가`로 만든다(`GuestAuthService.CreateGoogleAccountAsync`). Google 이름은 `auth_identities.external_profile`에만 남는다(처리방침의 로그인 항목).
- `accounts.display_name` = 닉네임. 기존 `/me`·로그인 응답의 `Account.DisplayName`이 그대로 닉네임이 된다.
- API (`Auth/GuestAuthService.Nickname.cs`, `Program.cs`):
  - `GET /account/profile` → `{Nickname, NicknameRequired, PlayerCode, NicknameChangeAvailableAtUtc, NicknameChangeCooldownDays, NicknameEnforced}`. 미설정이면 `Nickname`은 빈 문자열, 30일 안이면 `NicknameChangeAvailableAtUtc`에 가능 시각.
  - `POST /account/nickname {Nickname}` → 같은 응답. 첫 설정(또는 운영자 초기화 후)은 언제나 허용, 이후 변경은 30일 제한.
  - 오류: `invalid_nickname`(400), `nickname_not_allowed`(400), `nickname_unchanged`(400), `nickname_change_cooldown`(409), `nickname_required`(409).
  - 감사 로그 `account.nickname.changed`(플레이어 코드, 이전/새 닉네임, 첫 설정 여부, 접속 주소).
- 서버 차단: `PROJECT333_REQUIRE_NICKNAME=true`이면 닉네임 미설정 계정의 `POST /runs/start`·`POST /ai-challenge/start`를 `nickname_required`(409)로 거부. **기본 꺼짐** — 지금 배포된 앱에는 닉네임 창이 없으므로 새 앱을 배포한 뒤 켠다. 진행 중인 런의 이어하기·전투 재접속은 막지 않는다.
- 운영 선물 도구(`ManageGifts.ps1 -Mode Accounts -Search`)는 플레이어 코드(`#` 있어도 됨)로도 검색하고 결과에 `PlayerCode`를 보여준다.

## 앱

- 순서: Google 로그인 → 약관 동의(필요 시) → **닉네임 창** → 메인. 계정 새로고침 때 `GET /account/profile`(이 앱 실행 중 한 번 확인된 계정은 다시 묻지 않음). 확인 실패(구서버 404·네트워크)는 막지 않고 다음 새로고침에서 다시 확인.
- 닉네임 창(`Presentation/NicknameSetupView.cs`, 로그인 창과 같은 층 29995·같은 디자인): 입력칸(최대 10자)·글자 수·규칙 안내·`추천`(무작위 닉네임)·`확인`. `확인` → 규칙 검사 → "'닉네임'(으)로 정할까요? 정한 뒤 30일 동안 바꿀 수 없습니다." → `이 닉네임으로 정하기`/`다시 입력`. 필수 모드에는 닫기 없음(설정 메뉴의 로그아웃·계정 삭제는 사용 가능). 서버 거부 사유는 붉은 글씨. Android에서 입력 중에는 창을 키보드 위로 올린다.
- 미설정 동안 게임 시작·상점·보유 카드 비활성, 전투 자동 복귀도 설정 뒤로 미룸(2026-12-12 재접속 버튼 제거), 상태 문구 "게임을 시작하려면 닉네임을 정해주세요.", 계정 패널 "닉네임 미설정".
- 계정 패널 첫 줄: `닉네임 #CODE`(코드는 70% 크기·흐린 색, 이 패널만 rich text 사용).
- 설정 메뉴(시작 화면·로그인·닉네임 설정 후): `닉네임 변경` → 30일 안이면 "닉네임 #CODE / YYYY-MM-DD HH:mm 이후에 바꿀 수 있습니다", 아니면 메뉴를 닫고 닉네임 창을 변경 모드(현재 닉네임·코드 표시, `취소` 있음)로 연다. 시작 화면 메뉴 버튼이 5개가 되면 버튼 높이 62·간격 12로 줄여 빌드 표시와 겹치지 않게 한다.
- 로그인 완료 문구: 닉네임이 있으면 `Google 로그인 완료: 닉네임`, 없으면 `Google 로그인 완료. 게임을 시작하려면 닉네임을 정해주세요.`

## 운영자 닉네임 초기화 (부적절한 닉네임)

Lightsail에서 운영 DB에 접속해(절차: [Lightsail 운영](lightsail_operations.md)) 플레이어 코드로 초기화한다. 대상은 다음 접속 때 30일 제한 없이 다시 정해야 한다. 실행 전 코드를 다시 확인한다.

```sql
update accounts
   set nickname_set_at = null, display_name = '모험가', updated_at = now()
 where player_code = 'ABCD2345' and account_status = 'active';
```

## 검증 (2026-12-10)

- 서버 빌드 오류 0. 격리 DB `RunIsolatedRunAuthorityChecks.ps1 -AccountNicknameOnly` 7개 그룹 PASS(신규 코드/필수 상태, 규칙·금칙어, 저장·중복 허용·DTO, 같은 이름·30일 제한·30일 후 변경, 운영자 초기화, 서버 차단 설정, 선물 도구 코드 검색).
- 기존 계정이 있는 임시 DB에 0001~0029 순서 적용: 실명 → `모험가`, 탈퇴 계정 유지, 코드 전부 유일·형식 일치, 새 행 자동 발급 확인.
- 격리 Unity EditMode 14개 클래스 167/167 PASS, 전체 격리 DB 회귀 143 checks + 서버 재시작 복구 PASS. 실제 Google 로그인·실기기·Play 화면·운영 배포는 미확인.

## 프로필 창 (2026-12-10, CC-20261210-02)

시작 화면 계정 패널을 누르면 프로필 창(`Presentation/AccountProfileView.cs`, `GameStartSceneController.Profile.cs`)이 열린다. 닉네임, `#플레이어 코드`와 그 오른쪽 복사 아이콘(누르면 `#ABCD2345`를 클립보드에 복사하고 "플레이어 코드를 복사했습니다." 표시), 현재 런을 보여 준다. 로그인·약관 동의·닉네임 설정이 끝난 뒤에만 열리고, X·바깥 탭·Android 뒤로가기로 닫힌다. 창과 패널 버튼은 런타임에만 만들어 씬 파일을 바꾸지 않는다.
