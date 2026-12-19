# 33OR3 온라인 전투와 연결 설정

**2026-10-20 운영 기록 갱신:** 서울 Lightsail + Caddy + PostgreSQL18로 이전했고 공개 주소는 `https://api.after333.com`, 운영DB는 `project333_live`다. 사용자 전환 결과에서 migration24개/latest`0024_elf_elder_card_id`를 확인했다. 아래 과거 날짜의 노트북/Tunnel·DB버전·미배포 문구는 당시 기록이다. 현재 실행·백업 절차는 [Lightsail 운영](lightsail_operations.md), 확인 범위와 남은 시험은 [현재 상태](current_project_status.md)를 우선한다. 오늘 원격 재확인을 수행하지 않았다.

## Target Direction

Current online battles use account-based matchmaking, independent Gold Dungeon attempts limited to three per paid run and authenticated running-server reconnect. The older custom-room smoke-test procedures below are preserved as development history.

For the short verified LAN demo flow, see `docs/lan_pvp_demo_checklist.md`.
For production-like server setup and public-test readiness checks, see `docs/deployment_readiness_checklist.md`.
For HTTPS/WSS reverse proxy setup, see `docs/https_wss_reverse_proxy_setup.md`.

Target rules:

- PvP clients must be authenticated with a server account before entering matchmaking.
- Current public entry requires Game ID or Google authentication. Guest creation/resume and identity-link routes are disabled; older room/guest examples below are historical.
- Game ID and social login identities must attach to `auth_identities`.
- Matchmaking must associate a queued player with `account_id`, not only a temporary player token.
- The server owns matchmaking, battle seats, command validation, battle resolution, and battle results.
- The server stores language-neutral structured combat-log records as part of the reconnectable battle snapshot.
- Unity converts those structured records into localized sentences and owns the combat-log UI.
- A reconnecting client must recover its active match from account identity and server-side match-player state.
- The 2026-10-21 [single-device login](single_device_login.md) source change keeps the newest successful independent Game ID/Google login, revokes old HTTP credentials and disconnects old WebSockets with `session_replaced`. Refresh remains in the same family. The latest device can resume the account's original battle within the existing 70-second grace without the old connection ID. This change, migration 0025 and updated clients have not been deployed to production.
- The existing custom-room tester remains useful for transport and command smoke tests only.

Required future storage:

- account identities and sessions from `account_persistence_db_design.md`
- PvP match queue rows
- PvP match rows
- PvP match-player rows
- connection/reconnect state rows
- battle snapshot and command-log rows for diagnostics; live reconnect uses the current process session

Current persistence progress:

- `0006_pvp_matchmaking_schema.sql` now creates `pvp_match_queue`, `pvp_matches`, `pvp_match_players`, and `pvp_match_connections`.
- `0007_pvp_battle_snapshots.sql` now creates `pvp_battle_snapshots` and `pvp_battle_command_log`.
- `PvpMatchmakingService` records matchmaking joins, match seats, active connections, battle start, disconnect/reconnect-grace state, and match completion into those tables.
- PvP match completion is recorded from the authoritative battle result even when draft-run result metadata is missing, and completion clears reconnect deadlines plus closes persisted active match connections.
- For new account-backed PvP queue joins, `PvpMatchmakingService` now assigns the `matchId` from persisted `pvp_matches` rows before the runtime `BattleSession` is created or joined.
- `/pvp/reconnect-status` now checks persisted reconnect-grace rows and only reports a reconnect button when the persisted match row and the live in-memory battle session agree on the same reconnectable match.
- When a disconnected player reconnects successfully and no players remain disconnected, the persisted match status returns from `reconnect_grace` to `active`.
- `PvpBattlePersistenceService` records battle snapshots after battle start, accepted client commands, server AI actions, turn-timeout actions, reconnect joins, and disconnect forfeit resolution.
- `PvpBattlePersistenceService` records accepted and rejected client commands into `pvp_battle_command_log`, including the command payload, sender identity, and produced battle events when available.
- Persisted snapshots include domain state for diagnostics and isolated restore checks, not only player-facing `StateView` data. Their existence does not enable unfinished-battle revival after server restart under the current cancellation policy.
- Battle snapshots retain the latest 33 structured combat-log records. A new or reconnecting connection receives the retained history; later `StateView` messages carry sequence-numbered increments.
- User policy (2026-09-13): server interruption cancels unfinished PvP/PvE battles without recording wins, losses or draws. The existing run/deck, tickets and account resources remain unchanged.
- Before opening HTTP/WebSocket endpoints, startup replays durable completed-result journals, then cancels unfinished DB matches and clears old connections, queues and reservations. Unreadable or undeliverable result journals block startup rather than silently discarding already-finalized outcomes.
- Startup cancellation is mandatory. `PROJECT333_ENABLE_PVP_STARTUP_RECOVERY` no longer enables snapshot restoration; old launcher recovery switches are accepted for command compatibility only. `/server/status` reports `StartupRecoveryEnabled=false` and `InterruptedBattlePolicy=cancel_without_result`.
- Missing sessions are not restored from snapshots. A PvP reconnect with no current session returns `battle_cancelled` without fresh matchmaking. PvE uses `battle_reconnect_expired` when its session no longer exists. Updated clients return to the draft/run screen without synthesizing a local result; server run data remains authoritative.
- Normal client disconnect in PvP and PvE reserves the authenticated participant for 70 seconds within the running server. Existing turn deadlines and AI progression continue. On server shutdown, unfinished sessions suppress actions, AI, turn timers and pending forfeits; already-finalized results remain valid.
- Snapshot serialization remains available for diagnostic tools and format checks; its existence does not enable user battle continuation across server restarts.
- The laptop-hosted development server can now run behind Cloudflare Tunnel at `https://api.after333.com`, while ASP.NET remains bound to `http://127.0.0.1:7333`.
- `PROJECT333_PUBLIC_SERVER_URL` separates the public client endpoint from the internal listen address, and `/server/status` reports both values plus `Deployment.Mode=ReverseProxy` for this setup.
- The next practical verification step is a two-account external-network PvP smoke test through HTTPS/WSS; VPS hosting and managed PostgreSQL remain deferred until the project is closer to release.

## Battle Modes and Common Reconnect (2026-09-13)

- [battle_modes.md](./battle_modes.md) defines normal human-first matchmaking with server AI after 20 seconds and the independent Gold Dungeon, limited to three attempts per active run started with 3 tickets.
- GameMode (run/ai_challenge) and opponent type are distinct. AI fallback advances the regular run; Gold Dungeon results only settle that attempt and its separate gold reward.
- Start and draft screens use one mode-neutral reconnect label and the server's original match/admission.

## PvE/PvP Reconnect Discovery (2026-09-13)

- `GET /battle/reconnect-status` requires account authentication and returns the existing match ID, runtime/online seat, server remaining seconds, deadline, and `BattleMode` (`pve` or `pvp`). PvE discovery uses the live server session and account-bound reservation. PvP discovery still requires matching live and persisted reservations.
- The legacy `GET /pvp/reconnect-status` remains PvP-only. Old apps cannot receive a PvE match and accidentally launch its reconnect as PvP. A legacy response with no mode is interpreted as PvP by the updated DTO.
- After app restart, both start and draft/run screens query the shared endpoint and display a common reconnect action with the server's remaining time. The response also supplies GameMode and AiChallengeAttemptId. PvE reuses the returned `MatchId` and reconnect intent; it does not generate a fresh room ID or restart a local 70-second allowance.
- Join restores the original account/seat/run/deck/upgrades and rejects another account or an expired reservation. An ended or missing PvE session returns `battle_reconnect_expired`; the client does not synthesize a loss.
- Authenticated joins are serialized per account through session lookup and registration. Same-account simultaneous PvE starts cannot create two playable rooms, and active/reconnectable PvE and PvP cannot overlap for one account. Other accounts can join independently.
- A reconnect can request continuation of server AI, but each session permits only one AI orchestration loop at a time. Its lifetime belongs to the server, not the old client socket. A reconnect cannot duplicate AI planning/broadcast loops or stop AI merely by canceling the previous connection.
- Grace expiry uses the authoritative deadline and verifies the exact current reservation before applying one forfeit. A stale timeout from a replaced/reconnected socket cannot end the new connection's battle.
- Source and isolated regression verification are complete; deployment status and client installation are tracked separately in [pve_reconnect_2026-09-13.md](./pve_reconnect_2026-09-13.md). The user builds the updated app. This work adds no turn-clock pause and no battle restoration after server restart.

## 현재 구현 범위 (2026-10-01 소스 대조)

일반 전투는 계정의 현재 33장 런 덱으로 사람과 먼저 매칭하고 기본 20초 뒤 서버 AI로 전환한다. 골드 던전은 티켓 3개로 시작한 현재 런의 완성된 덱으로, 런당 최대 3회의 별도 입장 예약을 받아 바로 AI와 전투한다. 자정이나 재로그인은 횟수를 늘리지 않는다. 양쪽 모두 서버의 `BattleState`와 공통 규칙을 사용하며, 런 결과·런별 횟수·보상은 서버가 확정한다.

서버는 멀리건 선택·확정, 유닛/건물 소환, 피해/지속/특수 마법, 트랩 설치, 이동, 일반 공격, 액티브, 턴 종료와 항복을 처리한다. 새 카드·스턴/빙결·오라·방어력 버프·낙진·비밀 트랩도 공통 규칙에 포함한다. 카드 목록과 실제 규칙은 [카드 목록](card_catalog.md), [전투 규칙](battle_rules.md)을 따른다.

손패·덱 순서·상대 트랩 정체는 관전 주체별로 가린다. 트랩 설치는 상대에게 공통 트랩 이미지와 개수만 공개하고, 발동 성공 때 실제 카드를 공개한다. 자신의 알려진 트랩은 AI의 독립 모의 상태에서만 평가한다.

일반 접속 끊김은 실행 중인 서버에서 70초 동안 원래 좌석으로 복귀한다. 서버 재시작은 미완료 전투를 취소하고 확정된 결과 저널만 재처리한다. 소스에 반영된 새 규칙과 연출은 사용자 클라이언트 빌드 및 필요한 서버 업데이트와 별개로 추적한다.

## Start The Local Server

```powershell
dotnet run --project C:\Project_333\Server\Project333.PvpServer\Project333.PvpServer.csproj
```

Default endpoints:

```text
HTTP: http://127.0.0.1:7333/
Health: http://127.0.0.1:7333/health
Server Status: http://127.0.0.1:7333/server/status
WebSocket: ws://127.0.0.1:7333/battle
Sessions: http://127.0.0.1:7333/sessions
```

Use `/health` for a lightweight "is the server process alive?" check.
Use `/server/status` for a fuller development diagnostic that reports server time, version, listen URL, DB configuration/reachability, applied migration count, cards.json schema version/card count, reconnect grace seconds, startup recovery setting, verbose transport logging state, and optional client compatibility hints.
The Unity start scene also calls `/server/status` and shows a compact server line in the account info panel, for example `Server: OK  DB: OK  Cards: 18  Deploy: CHECK`.
If the server sets `PROJECT333_REQUIRED_CLIENT_VERSION` or `PROJECT333_RECOMMENDED_CLIENT_VERSION`, the Unity start scene appends `Ver: OK` or `Ver: CHECK` to that line. `PROJECT333_REQUIRED_CLIENT_VERSION` is also enforced when a client joins an online battle: the Unity WebSocket client sends `X-Project333-Client-Version`, and the server rejects `JoinMatch` with `client_version_mismatch` if the value does not exactly match the required version.
The Unity client's default development build version is defined in `Assets/Project333/Runtime/Presentation/Project333ClientBuildInfo.cs`. Change `Project333ClientBuildInfo.CurrentClientVersion` when cutting a new test build, and start the server with the same value through `-RequiredClientVersion`. Existing scene fields that still contain the old `unity-dev` value are treated as a legacy alias for the central version.
The same `/server/status` response includes a `Deployment` block. In local development it is normal for `Deployment.Status` to be `Check` because `PROJECT333_PVP_SERVER_URL` defaults to `127.0.0.1`; before public testing, review `Deployment.Warnings` and replace local-only settings with reachable server settings.

## Unity Client Server Endpoint Settings

Unity scenes still expose local default server URLs in the Inspector, but runtime network calls now go through `Project333ServerEndpointSettings`.
The legacy local Inspector value is interpreted as an environment default rather than a forced override.

Unity Editor defaults:

```text
HTTP: http://127.0.0.1:7333
Battle WebSocket: ws://127.0.0.1:7333/battle
```

Built 33OR3 player defaults:

```text
HTTP: https://api.after333.com
Battle WebSocket: wss://api.after333.com/battle
```

A custom non-local Inspector URL remains unchanged in both environments. Command-line or environment-variable overrides have the highest priority, followed by saved `ServerSettingsPanel` overrides, then the Inspector/environment default.

Runtime override keys:

```text
Project333.Server.HttpUrl
Project333.Server.BattleWebSocketUrl
```

If `Project333.Server.HttpUrl` is set, account, run, draft, reward, owned-card APIs, and the default battle WebSocket target use that server.
If `Project333.Server.BattleWebSocketUrl` is set, battle matchmaking and reconnect use that URL.
If a WebSocket override is omitted, the battle WebSocket is derived from the HTTP URL by replacing `http` with `ws`, `https` with `wss`, and appending `/battle`.

The game start scene now materializes a `ServerSettingsPanel` in the hierarchy. Use it to edit the HTTP server URL without changing code:

- `Local` stores the local development URL.
- `Test` stores the Inspector-configured test URL, usually `http://{server-pc-ip}:7333` for LAN testing.
- `Apply` saves the typed URL into PlayerPrefs and derives the battle WebSocket endpoint from it.
- `Reset` clears runtime overrides and returns to the environment default: local in the Unity Editor and `api.after333.com` in a built player.

When the saved URL changes, the Unity client clears the saved account session and reconnects against the selected server so tokens from one server are not accidentally reused against another server.

For same-PC two-client PvP testing, the built Unity player supports scoped client profiles:

```powershell
33OR3.exe -project333Profile PlayerA -project333ServerUrl http://127.0.0.1:7333
33OR3.exe -project333Profile PlayerB -project333ServerUrl http://127.0.0.1:7333
```

Each profile gets separately scoped credential-store keys for account tokens and separately scoped PlayerPrefs keys for server endpoint overrides. In the Unity Editor and current Windows development player, the credential-store implementation also uses PlayerPrefs; Android and iOS builds use their platform secure stores. Without profiles, two clients on the same Windows user share the same saved account state.

After making a Windows build, use the launcher script:

```powershell
powershell -ExecutionPolicy Bypass -File C:\Project_333\Server\Project333.PvpServer\Tools\LaunchTwoClients_Local.ps1 -ClientExePath 'C:\Path\To\33OR3.exe'
```

Before switching Unity to a LAN or external server, run the endpoint smoke test from PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File C:\Project_333\Server\Project333.PvpServer\Tools\TestServerEndpoint.ps1 -BaseUrl 'http://SERVER_PC_IP:7333'
```

The script checks `/health`, `/server/status`, and a raw WebSocket connection to `/battle`.

For a LAN test server, start the server PC with:

```powershell
powershell -ExecutionPolicy Bypass -File C:\Project_333\Server\Project333.PvpServer\Tools\RunServer_Test.ps1 -ListenUrl 'http://0.0.0.0:7333' -DatabaseConnection 'Host=127.0.0.1;Port=5432;Database=project333;Username=postgres;Password=dev_password'
```

`RunServer_Test.ps1` prints one or more `Client Server URL` lines, for example:

```text
Client Server URL: http://192.168.0.12:7333
```

Use that URL in the Unity start scene `ServerSettingsPanel`, then press `Apply`.
On another PC, verify the server before launching PvP:

```powershell
powershell -ExecutionPolicy Bypass -File C:\Project_333\Server\Project333.PvpServer\Tools\TestServerEndpoint.ps1 -BaseUrl 'http://192.168.0.12:7333'
```

If the endpoint test fails from another PC but works on the server PC, allow inbound TCP port `7333` in Windows Defender Firewall on the server PC.

## 과거 개발용 연결 테스터 절차

아래 수동 `matchId`·player token·두 테스터 예시는 초기 연결 검사 구조를 설명한다. 현재 일반 전투의 입장은 인증 계정·서버 매칭/골드 던전 예약과 완성된 런 덱을 사용한다. 이 예시만으로 현재 공개 서버에 인증 없이 입장할 수 있다고 해석하지 않는다. 최신 두 계정 경기 절차는 [공개 점검 목록](public_pvp_smoke_test_checklist.md)을 따른다.

## Create The Unity Test Object

In Unity:

```text
Tools > Project333 > Online > Create Connection Tester
```

This creates an `OnlineBattleConnectionTester` object in the active scene.
For a two-client local test, use:

```text
Tools > Project333 > Online > Create Two Local Testers
```

This creates or updates `OnlineBattleConnectionTester_PlayerA` and `OnlineBattleConnectionTester_PlayerB` with the same local match id and different player tokens.
In this one-scene smoke test, only `OnlineBattleConnectionTester_PlayerA` presents server `StateView` messages to the actual battle UI.
`OnlineBattleConnectionTester_PlayerB` still connects, receives messages, and logs ACK/StateView output, but it does not overwrite the shared `BattleScreenPresenter`.
If a `BattleBootstrapper` exists in the active scene, the same menu also configures it to send player UI actions through `OnlineBattleConnectionTester_PlayerA`.
In that mode, hand-card play, occupant movement, attacks, and end turn are sent to the server; the battle UI updates only when the server returns a new `StateView`.

## Test Connection

With the `OnlineBattleConnectionTester` object selected:

1. Enter Unity Play Mode.
2. Open the component context menu.
3. Choose `Connect`.
4. Check the Unity Console for a joined-match log.
5. Choose `Send End Turn Test Command`.
6. Check the Unity Console for ACK logs.
7. Check the server console for the received command.
8. Choose `Disconnect` when finished.

Expected server log shape:

```text
33OR3 PvP test server listening on http://127.0.0.1:7333
[match:local-test] joined connection=... seat=Player runtimeSeat=Player token=player-a connections=1
[match:local-test] joined connection=... seat=AI runtimeSeat=AI token=player-b connections=2
[match:local-test] Battle started for match local-test.
[match:local-test] command #1 EndTurn actor=player-a/Player runtimeActor=Player connection=...
[match:local-test] Ack events=TurnEnded,TurnStarted -> 2 client(s)
[match:local-test] StateView -> 2 client(s)
```

By default, the server hides raw WebSocket payloads and per-client send logs so the console focuses on match joins, battle start, commands, battle events, `StateView` broadcasts, turn timers, disconnect grace, and forfeit results.
If low-level transport debugging is needed, start the server with `PROJECT333_VERBOSE_TRANSPORT_LOGS=1`.

The Unity test client sends `JoinMatch` immediately after `Connect`.

Opponent intent (2026-12-19, CC-20261219-11): in a battle between two people, apps send presentation-only `OpponentIntent` envelopes (`Intent`: kind None/HandSelect/HandAim/UnitAim/Inspect, own revision, expected turn, hand card runtime id, source/target tiles in seat terms). They are separate from `ClientCommand` and its `Sequence`. The server relays them only to an opponent whose `JoinMatch` set `SupportsOpponentIntent` (older apps never receive the new message type), never stores, logs or answers them, and drops invalid ones quietly. It replaces the hand card with its slot index, shows a target only for a non-trap spell, accepts aims (arrows) only from the player whose Main-phase turn it is but a hand card lift from either player during Main (CC-20261219-14), accepts Inspect only on a tile that holds a summon, and allows about 10 per second per player (`BattleSession.OpponentIntent.cs`). The app sends only changes, at most one every 0.15 s. Battles against the server AI use the app-side telegraph instead (CC-20261219-08). Every server message carries `SupportsOpponentIntent=true`; an app sends intents only on a connection whose server announced it, so an older server never receives (and never rejects) them (CC-20261219-12).
The test server groups clients by `matchId`. If two Unity clients use the same `matchId`, both clients should show the joined-room message and each ACK is broadcast to every connected client in that match.

When the second client joins, the server starts a prototype battle automatically and sends a filtered `StateView` to each client.
After the active player sends `EndTurn`, the server resolves the command, advances through the next turn-start step, and sends fresh `StateView` messages to both clients.
The server currently resolves unit/building play, damage spells, persistent resource spells, scripted spells, movement, attacks, and end turn through the shared battle rules model.
The prototype deck starts with `Goblin`, `firebolt`, and `Daehwandan` so basic unit and spell commands can be tested quickly.

The Unity test component also exposes these context-menu smoke commands:

- `Send Play Goblin Test Command`
- `Send Move Goblin Test Command`
- `Send Master Attack Test Command`
- `Send Firebolt Enemy Master Test Command`
- `Send End Turn Test Command`

Use them in that order on the active local tester after both local testers have joined.
The Firebolt command targets the enemy Master at `(2,1)` and is intended to verify damage-spell command serialization, server resolution, single-target spell VFX, and damage number presentation.
Victory/Defeat, StateView end state, and Draft-scene return flow must be checked through normal lethal damage or surrender.

## Prototype Seat Assignment

The local test server assigns seats automatically when a client joins a match:

- first active connection in a match: `Player`
- second active connection in a match: `AI`
- third active connection in the same match: rejected with `match_full`

For now, `Player` and `AI` are reused as two PvP seats because the local battle model already uses those two owner ids.
The server rejects commands whose `ActorId` does not match the sender's assigned seat.
The Unity test log prefix includes `playerToken/seat`, for example:

```text
[Project333 Online Test:player-a/Player]
[Project333 Online Test:player-b/AI]
```

Expected `StateView` log shape:

```text
StateView viewer=Player turn=1 active=Player phase=Main hand=4 opponentHand=3 occupants=2 effects=0 myMasterHp=333 opponentMasterHp=333
StateView viewer=AI turn=2 active=AI phase=Main hand=4 opponentHand=4 occupants=2 effects=0 myMasterHp=333 opponentMasterHp=333
```

## Current UI Integration

The real battle scene routes player actions to the authenticated online server through `IBattleGateway`; its endpoint may be local, LAN or HTTPS/WSS.
When online input routing is enabled, the client does not mutate the local battle state directly; it waits for the server-authored `StateView` and presents that view.

### Turn-end double-click protection (2026-09-28)

OnlineBattleGateway closes gameplay submission synchronously before enqueueing EndTurn. Both EndTurn entry points use the same gate. BattleBootstrapper exposes it through IsBusy, and BattleScreenPresenter immediately disables the turn button, refreshing it as the authoritative turn changes. Local battle input also locks through the opponent turn; AI execution uses the underlying gateway and continues normally.

ClientBattleCommandMessage.ExpectedTurnNumber is nullable and stamped from the current server view; BattleSession rejects mismatches under its existing command lock before changing battle state. Legacy messages without the field are accepted for compatibility. OnlineBattleErrorDto.CommandSequence optionally identifies the rejected command, allowing only the matching pending EndTurn to unlock on command_rejected. No retry timer or buffered EndTurn is introduced. Full rollout requires the updated client and server; no database migration.

2026-10-25 턴 만료 전달 수정: 일반 자동 EndTurn은 다음 타이머를 먼저 예약하고, 기기별 이벤트→전용 StateView를 다른 기기의 전송/감사·DB 기록보다 먼저 전달한다. 전투 종료 시 최종 결과 저장 순서는 유지한다. 실제 함수 재현 수정 전6/12→최종16/16, 기존 전투 시작/행동 상태 검사 통과. 운영 반영에는 서버 업데이트 필요. [원인·검증·절차](turn_timeout_handoff.md).
