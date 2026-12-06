@AGENTS.md

## Claude Code 추가 메모

- 규칙 원문은 루트 `AGENTS.md` 한 벌만 유지한다. 이 파일에 `AGENTS.md` 내용을 중복 복사하지 않는다.
- 작업 시작 전 `PROGRESS.md`, `docs/conversation_decisions.md`, `docs/agent_collaboration.md`, `docs/antigravity_handoff.md`의 최신 관련 항목과 실제 `git status --short`, `git rev-parse --short HEAD`를 확인한다.
- `PROGRESS.md` 작업 예약표에서 담당자는 `Claude Code`, 작업 ID는 `CC-YYYYMMDD-NN` 형식을 사용한다.
- `After333`의 `dotnet build`, PowerShell 검증 스크립트, `Unity.exe -batchmode` (`C:\After333Validation`), PostgreSQL 18 격리 검사는 Windows 환경 기준이므로, Windows 네이티브 Claude Code(PowerShell CLI / VS Code 확장 등)에서 실행한다.
