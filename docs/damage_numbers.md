# 전투 피해 숫자 표시

2026-11-24 사용자 결정. 구현: `TileTextView`(`QueueFloatingValuePopup`, `FormatValuePopup`, `ResolveValuePopupColor`, `EvaluateValuePopupMotion`). 검사: `DamageNumberStyleTests`.

## 모양
- 글꼴: ThaleahFat 픽셀 글꼴(`Resources/Project333/Fonts/ThaleahFat_TTF SDF`). Inspector의 `_valuePopupFont`로 다른 TMP 글꼴을 지정할 수 있으며, 크기는 `_valuePopupFontSize × _valuePopupNumberScale`(기본 28 × 1.5).
- 검은 테두리와 오른쪽 아래 그림자: 모든 숫자가 같은 공유 머티리얼(외곽선·언더레이)을 쓴다. 팝업마다 머티리얼을 새로 만들지 않는다.
- 부호: 피해 `-n`, 회복 `+n`.
- `무적` 같은 한글 표시는 기존 글꼴을 그대로 쓴다(ThaleahFat에는 한글이 없음).

## 색 (Inspector에서 조정 가능)
| 종류 | 기본 색 | 필드 |
|---|---|---|
| 물리 | 주황 | `_physicalPopupColor` |
| 마법 | 보라 | `_magicPopupColor` |
| 고정 | 밝은 회색 | `_fixedPopupColor` |
| 회복 | 초록(씬 저장값) | `_healingPopupColor` |
| 종류 정보 없음 | 기존 피해 색(씬 저장값) | `_damagePopupColor` |

피해 종류는 기존 `BattleValuePopupEvent.DamageType`을 그대로 사용하므로 서버·규칙 변경은 없다.

## 움직임 (기본 1초)
- 0~0.14초: 0.3배 → 1.35배 → 1배로 튀어나옴.
- 피해: 0.35초까지 위로 뛰었다가 이후 살짝 떨어짐. 연타로 쌓인 숫자는 좌우로 번갈아 퍼짐.
- 회복: 부드럽게 계속 떠오름.
- 처음 65%는 완전히 보이고, 이후 사라짐.

## 강약 표현 (2026-11-25)
- 크기: 피해량 5 이하 1배, 60 이상 2배, 그 사이는 비례(`ResolveValuePopupSizeMultiplier`, 2026-11-27 실제 피해 범위에 맞춰 강화; 20→1.27배, 40→1.64배). 회복도 같은 규칙.
- 치명타 표시는 서버가 `IsCritical`을 보내야 하므로 온라인 대전에서는 서버 배포 후부터 나온다.
- 치명타(은신 상태 일반 공격): 노란 숫자(`_criticalPopupColor`) + 숫자 뒤 `!`(예: `-24!`) + 크기 1.3배 추가 + 처음 0.4초 흔들림. 치명타 여부는 피해 기록의 `BattleValuePopupEvent.IsCritical`(공격 서비스가 기록, 서버 `BattleEventDto.IsCritical`로 전달)을 쓴다. 회복은 치명타가 아니다.
- 막힌 피해(2026-11-27 갱신): 실제로 줄어든 HP가 0인 피해(방어력으로 0, 봉인 보호 등, 불굴·무적 제외)는 버리지 않고 `BattleValuePopupEvent.IsBlocked`로 기록한다(서버 `BattleEventDto.IsBlocked`로 전달). 일반 공격·반격·광역 주문·단일 주문·트랩 등 모든 피해에 같은 규칙으로 회색 `0`(`_blockedPopupColor`)을 띄우며 피격음·피격 모션은 없다. 주문·효과 피해의 전투 기록에도 `0의 … 피해를 입음 (HP→HP)`으로 남는다. 서버 기록이 없는 요약형 공격 요청에서는 화면 보조 판정(`QueueBlockedHitPopups`)이 같은 0을 띄운다.

## 불굴 발동 (2026-11-27)
- 피해 기록은 "실제로 줄어든 HP"를 남기며, 기존에는 0인 기록을 무적일 때만 남겼다. 그래서 HP 1에서 불굴이 발동하면(1→1) 피해 숫자·전투 기록·피격 모션이 모두 빠졌다.
- 이제 불굴을 발동시킨 피해는 HP 변화가 0이어도 `BattleValuePopupEvent.IsEndureTriggered`로 기록한다(서버 `BattleEventDto.IsEndureTriggered`로 전달, `HasPresentationValue`로 표시 판정).
- 화면: 주황색 `불굴` 글자(HP가 줄었으면 피해 숫자도 함께) + 피격 모션(BeAttacked) + 공통 피격음.
- 전투 기록: 서버가 `EndureTriggered` 항목을 추가해 "○○의 △△ 불굴 발동"으로 표시. 온라인 대전에서는 서버 배포 후부터 나온다.
- 불굴 없이 피해가 0인 기록은 같은 날 결정으로 '막힌 피해'로 기록·표시한다(위 항목).
