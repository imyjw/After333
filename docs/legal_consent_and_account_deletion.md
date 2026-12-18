# 약관 동의 · 만 14세 확인 · 계정 삭제 · 공개 웹 페이지

2026-12-09 `CC-20261209-02`. 상태: **소스 완료 · 격리 검증 완료 · 운영 서버 배포 완료(`Lightsail_20261209_121920`, 12:21 KST, 마이그레이션 0028) · 웹 페이지 미게시 · 앱 재빌드 필요 · 실기기 미확인**.

## 사용자 결정 (2026-12-09)

- 로그인 창에 이용 약관·개인정보 처리방침 동의 체크(글자 링크)와 **만 14세 이상 확인** 체크를 둔다. 둘 다 필수.
- 동의 기록은 **처음부터 서버 DB에 저장**한다.
- 약관 링크는 **after333.com 웹 페이지를 브라우저로 연다**(앱에 본문을 넣지 않음, 웹이 유일한 원본).
- 웹 페이지는 **Cloudflare Pages**로 after333.com에 게시한다. 본문은 에이전트가 초안을 만들고 사용자가 검토·수정한다(법률 자문 아님).
- 계정 삭제는 설정 메뉴에서 **두 번 확인 후 즉시 삭제**(유예 기간 없음). 웹은 안내 페이지 + 문의 이메일.
- 설정 메뉴의 앱 버전·문의 링크는 계속 출시 직전 보류(약관 링크는 로그인 창에서 처리).

## 서버

- 마이그레이션 `0028_account_consents_and_deletion.sql`: `account_consents`(계정·약관 버전·방침 버전·만 14세 확인·출처 `google_login|consent_prompt`·클라이언트 버전·동의 시각, 이력 보존), `accounts.deleted_at`.
- 현재 버전·주소(`Auth/LegalDocumentSettings.cs`): 환경변수 `PROJECT333_TERMS_VERSION`, `PROJECT333_PRIVACY_VERSION`(기본 `2026-12-09`), `PROJECT333_TERMS_URL`, `PROJECT333_PRIVACY_URL`, `PROJECT333_ACCOUNT_DELETION_URL`(기본 `https://after333.com/terms|privacy|account-deletion`). `/server/status`의 `Legal`로 공개.
- `POST /auth/google`: 요청의 `Consent`가 현재 버전·만 14세 확인을 모두 만족하면 같은 로그인 트랜잭션에서 기록. 오래되거나 빠진 동의는 기록하지 않음(앱이 이어서 동의를 받음). **동의 없는 로그인을 서버가 거부하지는 않는다**(구버전 앱 호환).
- `GET /account/consent`, `POST /account/consent`: 현재 동의 상태 조회/기록. 버전 불일치·만 14세 미확인은 `invalid_consent`(400).
- `POST /account/delete` `{Confirmation:"DELETE"}`: 진행 중 전투(`waiting|active|reconnect_grace`)가 있으면 `battle_in_progress`(409). 성공 시 지갑·보유 카드·카드팩을 ledger(`admin_adjustment`, `source_table='account_deletion'`)와 함께 비우고, 진행 중 런은 `abandoned`, 매칭 대기는 취소, `auth_identities`(Google 연결)·`auth_sessions`(IP·User-Agent, refresh 토큰 연쇄 삭제) 삭제, 연결 이벤트 metadata 비움, 계정은 `display_name='탈퇴한 사용자'`·`account_status='deleted'`·`deleted_at`. 전투·경제 기록과 동의 이력은 익명 계정 참조로 남김. 같은 Google 계정의 다음 로그인은 새 계정.
- 감사 로그: `account.consent.recorded`, `account.deleted`.

## 앱

- 로그인 창(`AccountLoginGateView`): 배경을 덜 가리고(어둡기 0.55) 로고 아래(패널 860×430, y −170)에 배치, 픽셀 패널·글꼴. `[체크] 이용 약관 및 개인정보 처리방침에 동의합니다. (필수)`(밑줄 글자 = 링크) · `[체크] 만 14세 이상입니다. (필수)`(줄 전체를 눌러도 체크) · 흰색 Google 버튼(`Google 계정으로 로그인`, 공식 G 로고 있으면 표시) · 상태 문구(오류는 붉은색). 두 체크 전에는 버튼이 흐리게 보이고 누르면 안내. 로그인/처리 중에는 `로그인 중...`.
- 이미 로그인된 계정이 현재 버전에 동의하지 않았으면(예전 계정, 버전 올림) 같은 창이 **약관 동의 모드**(`동의하고 계속하기`)로 메뉴를 막는다. 서버 확인 실패(구서버 404·네트워크)는 막지 않고 다음 갱신에서 다시 확인.
- Android 자동 Google 로그인은 이 기기가 현재 버전에 동의한 뒤에만 시도(동의 전 계정 생성 방지). 기기 동의 기록은 `LocalConsentStore`(체크박스 미리 체크용), 원본은 서버.
- 설정 메뉴(시작 화면·로그인 상태): `계정 삭제` → 확인 2회 → 서버 삭제. 성공 시 로컬 세션 삭제, **자동 Google 로그인 억제**, 기기 동의 기록 삭제.
- 링크 주소는 `/server/status`의 `Legal` 값(https만 허용), 없으면 기본값(`LegalDocuments`).

## Google 공식 G 로고 (사용자 작업)

Google 로그인 버튼 디자인 규칙에 따라 공식 'G' 로고를 써야 한다. Google Identity의 **Sign in with Google branding guidelines** 페이지에서 공식 로고 파일을 내려받아 `Assets/Project333/Resources/Project333/UI/GoogleG.png`(Texture Type: Sprite)로 넣으면 버튼 왼쪽에 자동 표시된다. 파일이 없으면 글자만 표시한다. 로고를 직접 그리거나 변형하지 않는다.
- 2026-12-09: 사용자가 파일(1120×1145, 투명 배경)을 넣었다. 기본 Texture로 들어와 `Resources.Load<Sprite>`가 비어 있었으므로 `.meta`를 Sprite(Single)·Alpha Is Transparency·Mipmap 끔·Clamp·최대 256으로 바꿨다(GUID 유지). Unity 화면 표시는 미확인.

## 웹 페이지 (`Web/after333.com/`)

| 파일 | 주소 |
|---|---|
| `index.html` | https://after333.com/ |
| `terms/index.html` | https://after333.com/terms |
| `privacy/index.html` | https://after333.com/privacy |
| `account-deletion/index.html` | https://after333.com/account-deletion |
| `assets/style.css`, `_headers` | 공통 스타일, 보안 헤더 |

2026-12-10: 처리방침 수집 항목에 닉네임·플레이어 코드(다른 이용자에게 보일 수 있음)를 추가하고, Google 계정 이름은 게임 화면에 표시하지 않는다고 명시했다(게시 전이라 버전 유지, [닉네임](account_nickname.md)).

**자리표시자는 2026-12-09 사용자 값으로 채움**: 운영자 Team333, 개인정보 보호책임자 윤재원, 문의 supportafter333@gmail.com, 시행일 2026-12-09, 백업 보관 30일, 웹 삭제 요청 처리 7일 이내. 방침에 백업 30일 보관을 적었으므로 실제 백업도 30일 지난 것은 삭제해야 한다(현재 MYBOX/서버 백업에 자동 삭제 없음). 처리방침의 위탁·국외 이전 표(Cloudflare·Google·Unity LevelPlay·AWS 서울·NAVER MYBOX)와 광고 항목은 실제 사용 SDK와 맞는지 다시 확인한다. 초안은 코드에서 확인한 처리 항목(Google 고유 ID·이메일·이름·사진 주소·언어, 게임 데이터, IP·User-Agent·앱 버전, 감사 로그 기본 30일)으로 작성했다.

### Cloudflare Pages 게시 순서 (사용자 작업, 대시보드 로그인 필요)

1. Cloudflare 대시보드 → **Workers & Pages** → **Create** → **Pages** → **Upload assets**(직접 업로드).
2. 프로젝트 이름 예: `after333-site` → `Web/after333.com` 폴더 내용을 업로드 → Deploy. 임시 주소 `https://after333-site.pages.dev`에서 페이지 확인.
3. 프로젝트 → **Custom domains** → `after333.com`(원하면 `www.after333.com`도) 추가. DNS가 Cloudflare에 있으므로 레코드가 자동 생성된다. **기존 `api.after333.com` 레코드는 건드리지 않는다.** 루트 도메인에 이미 다른 레코드가 있으면 확인 후 진행.
4. 이후 수정은 같은 프로젝트에 새 배포로 업로드(또는 GitHub 저장소 연결 후 `Web/after333.com`을 출력 폴더로 지정).
5. Google Play Console: 개인정보 처리방침 URL `https://after333.com/privacy`, 데이터 보안의 계정 삭제 URL `https://after333.com/account-deletion`.

2026-12-18(`CC-20261218-03`): 게임 이름 변경으로 네 페이지 원본의 서비스 이름을 **33OR3**으로 바꿨다(주소·문의 메일·버전 날짜는 그대로). 같은 날 확인한 공개 페이지(https://after333.com)는 이미 게시돼 있고(버전 2026-12-09) 아직 이전 이름이다. 사용자 결정(같은 날): 서비스 이름만 바뀌었으므로 **버전 2026-12-09를 유지**한다(재동의 없음, 서버 환경변수·재시작 불필요). 바뀐 원본을 Cloudflare Pages에 다시 올리기만 하면 된다.

### 약관·방침을 고칠 때

내용을 바꾸면 웹 페이지의 버전 날짜를 올리고, 서버 환경변수 `PROJECT333_TERMS_VERSION`/`PROJECT333_PRIVACY_VERSION`을 같은 값으로 바꾼 뒤 서버를 재시작한다. 그러면 다음 시작 화면에서 모든 계정이 다시 동의한다. 앱 기본값(`LegalDocuments.Default*Version`)은 다음 앱 업데이트 때 맞춘다(서버 값이 우선).

## 배포 순서와 확인

- 서버는 2026-12-09 12:21 KST 배포 완료(마이그레이션 0028, 새 API, `/server/status` `Legal`). 남은 순서: 웹 페이지 게시 → 앱 빌드. 웹 페이지 게시 전에는 앱의 약관 링크가 열리지 않는다.
- 검증: 격리 DB `RunIsolatedRunAuthorityChecks.ps1 -AccountLegalOnly` 4개 그룹 PASS, 서버 빌드 오류 0, 격리 Unity EditMode 관련 13개 클래스 175/175 PASS. 실제 Google 로그인·실기기·운영 배포·웹 게시는 미확인.
