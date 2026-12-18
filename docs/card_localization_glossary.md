# 33OR3 카드 다국어 용어집 및 작성 규약

갱신: 2026-12-15. 모든 116종 카드의 한/영(및 향후 다언어) 텍스트 일관성을 유지하기 위한 기준 문서다.

---

## 1. 파일 구조 및 등록 절차

- **언어별 카드 텍스트**:
  - `Assets/Project333/Resources/Project333/Localization/cards_ko.json`
  - `Assets/Project333/Resources/Project333/Localization/cards_en.json`
  - 추후 언어 확장 시 `cards_ja.json` 등 언어 코드 파일 1개만 추가한다.
- **글자 없는 단일 베이스 카드 이미지 (2026-12-15 5단계 전환 완료)**:
  - `Assets/Project333/Resources/Project333/CardArtwork/<CanonicalCardId>.png` (`768×1024`, 3:4, RGBA PNG, Sprite `FullRect`)
  - **Android `Resources.Load`는 파일명 대소문자를 구분**하므로 파일명은 반드시 `cards.json`의 정확한 `id` 철자와 일치시킨다(예: `firebolt.png`).
  - 인라인 아이콘 아틀라스: `Assets/Project333/Resources/Project333/Localization/CardResourceIconsAtlas.png` (`768×128`, 6아이콘: `gold`, `mana`, `qi`, `power`, `pdef`, `mdef`).
  - 카드 앞면 외 비다국어 특수 자산 3종(`OpponentCardBack.png`, `OpponentCardBack2.png`, `TrapHidden.png`)만 `CardArtwork/`에 그대로 유지한다.
- **일괄 투입 도구**:
  1. 글자 없는 원본 이미지(`.png`/`.jpg`)를 `Tools/Localization/Inbox/`(git 제외)에 넣는다(기존 `CardArtwork` 파일명이나 한글 카드명도 자동 매칭).
  2. `py Tools/Localization/ImportBlankCards.py` 실행 → `CardArtwork/<CanonicalCardId>.png`(`768×1024`) 변환 + 기존 `.meta` GUID 보존(신규 카드는 `.meta` 생성) + 문명별 진행 현황 출력.
  3. Unity 메뉴 **Tools > Project333 > Localization > Validate Card Localization**으로 누락·태그 오류·대소문자 불일치·아틀라스 존재 여부 검사.

---

## 2. 인라인 아이콘 토큰 & 리치 텍스트 규약

| 토큰 | 렌더링 | 권장 숫자 색상 (`<color>`) |
|---|---|---|
| `{gold}` | 골드 아이콘 | `#C87810` |
| `{mana}` | 마나 아이콘 | `#5B1BFF` |
| `{qi}` | 기 아이콘 | `#117A1C` |
| `{power}` | 전력 아이콘 | `#E02008` |
| `{pdef}` | 물리 방어력 방패 아이콘 | 기본 먹색(볼드) |
| `{mdef}` | 마법 방어력 방패 아이콘 | 기본 먹색(볼드) |

- 문장 속 핵심 키워드 강조 및 순수 특수효과 카드 전체 강조는 반드시 명시적 `<b>키워드</b>` 태그를 사용한다(예: `<b>속공</b>`, `<b>Rush</b>`, `<b>3연타</b>`, `<b>Triple Strike</b>`). 글자 수 기반 자동 Bold는 사용하지 않는다.
- 효과 폰트 상한 비율(카드 높이 대비): `≤8자 6.6%`, `9~22자 5.4%`, `≥23자 5.4%`.
- 트랩 카드 제목은 하이픈 양옆 띄어쓰기 없이 표기: 한국어 `트랩-이름`, 영어 **`Trap-Name`** (예: `Trap-Reactive Armor`, `Trap-Illusion Array`).
- 효과 박스 유형(`UnitOrBuilding` / `SpellWithStat` / `SpellWithoutStat`)은 `cards.json` + `CardStatDisplay.TryCreate`로 자동 판정되며, 예외가 필요할 때만 JSON 항목에 `"effectBox": "unit_building" | "spell_stat" | "spell_plain"`을 지정한다.

---

## 3. 유닛 종족 10종 공식 표기 (`UnitRace`)

| Enum (`cards.json`) | 한국어 (`ko`) | 영어 (`en`) |
|---|---|---|
| `Robot` | 기계 | Machine |
| `Goblin` | 고블린 | Goblin |
| `Human` | 인간 | Human |
| `Dragon` | 드래곤 | Dragon |
| `Vampire` | 뱀파이어 | Vampire |
| `Undead` | 언데드 | Undead |
| `Orc` | 오크 | Orc |
| `Beast` | 야수 | Beast |
| `Elf` | 엘프 | Elf |
| `Elemental` | 정령 | Elemental |

---

## 4. 핵심 전투 용어·키워드 공식 표기

| 한국어 | 영어 (`en`) | 비고 |
|---|---|---|
| 속공 | Rush | 소환한 턴 즉시 공격 가능 |
| 비행 | Flying | |
| 관통 | Piercing | |
| 은신 | Stealth | |
| 쉴더 | Shielder | |
| 2연타 / 3연타 | Double Strike / Triple Strike | |
| 불굴 | Indomitable | |
| 버서커 | Berserker | |
| 망각 | Oblivion | `Erasure` 표기 금지(코드 내부 이름만 유지) |
| 반격 | Counterattack | |
| 트랩 | Trap | 본문 선두 `<b>Trap:</b>` |
| 생산 | Produce | 본문 선두 `<b>Produce:</b>` |
| 마나/기/전력 소모: N | Mana / Qi / Power Upkeep: N | 턴 시작 유지비 |
| 물리 / 마법 / 고정 데미지 | physical / magic / fixed damage | |
| 소환물 | summon | 유닛+건물 통칭 |
| 유닛 / 건물 / 마스터 | unit / building / Master | |
| 전열 / 후열 | front row / back row | |
| 공격력 / 체력(HP) | ATK / HP | |
| 물리 방어력 / 마법 방어력 | Physical DEF / Magic DEF | |

---

## 5. 무림 카드 31종 영문 이름 기준 (`CardId` 기반)

사용자 방침에 따라 무림 카드 영문 이름은 기존 `CardId`를 기본으로 하되, `FormlessPoision`의 철자 오타만 `Formless Poison`으로 교정하고 `Trap-` 접두사·띄어쓰기만 정돈한다.

| # | `CardId` | 한국어 | 영문 표시명 (`en`) | 비고 |
|---|---|---|---|---|
| 1 | `FastingPill` | 벽곡단 | Fasting Pill | |
| 2 | `StarAbsorbingTome` | 비급:흡성대법 | Star-Absorbing Tome | |
| 3 | `GreenDragon` | 청룡 | Green Dragon | |
| 4 | `AcupointSeal` | 점혈 | Acupoint Seal | |
| 5 | `KillingStar` | 천살성 | Killing Star | 완료 |
| 6 | `CheonraJimang` | 천라지망 | Cheonra Jimang | 무림 고유 음차 |
| 7 | `Daehwandan` | 대환단 | Daehwandan | 무림 고유 음차 |
| 8 | `TenThousandYearSnowGinseng` | 영약: 만년설삼 | 10,000-Year Snow Ginseng | 1줄 가독성 축약 |
| 9 | `ClosedDoorTraining` | 폐관수련 | Closed-Door Training | |
| 10 | `Gu` | 고독 | Gu | 무림 고유 음차 |
| 11 | `HuanShu` | 환술 | Huan Shu | 무림 고유 음차 |
| 12 | `GaebangBranch` | 개방 분타 | Gaebang Branch | 무림 고유 음차 |
| 13 | `MerchantCaravan` | 상단 | Merchant Caravan | |
| 14 | `Inn` | 객잔 | Inn | |
| 15 | `GaebangChief` | 개방 방주 | Gaebang Chief | 무림 고유 음차 |
| 16 | `Gwangma` | 광마 | Gwangma | 무림 고유 음차 |
| 17 | `Shaolin_1st_Disciple` | 소림 1대 제자 | Shaolin 1st Disciple | |
| 18 | `Emei_1st_Disciple` | 아미 1대 제자 | Emei 1st Disciple | |
| 19 | `EmeiAbbot` | 아미 방장 | Emei Abbot | |
| 20 | `Huashan_1st_Disciple` | 화산파1대제자 | Huashan 1st Disciple | |
| 21 | `HuashanElder` | 화산파 장로 | Huashan Elder | |
| 22 | `Assassin` | 살수 | Assassin | |
| 23 | `MasterAssassin` | 살문주 | Master Assassin | |
| 24 | `ReboundingQi` | 트랩-반탄강기 | Trap-Rebounding Qi | 트랩 접두 통일 |
| 25 | `Sangun` | 영물:산군 | Sangun | 무림 고유 음차 |
| 26 | `ShaolinAbbot` | 소림 방장 | Shaolin Abbot | |
| 27 | `StalactiteMilk` | 영약:공청석유 | Stalactite Milk | |
| 28 | `GaebangBeggar` | 개방 거지 | Gaebang Beggar | 무림 고유 음차 |
| 29 | `FormlessPoision` | 무형지독 | Formless Poison | `CardId` 오타 보정 |
| 30 | `MurimGrandStrategist` | 무림맹 총군사 | Murim Grand Strategist | |
| 31 | `IllusionArray` | 트랩-진법 | Trap-Illusion Array | 완료 |
