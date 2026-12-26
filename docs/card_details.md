# 33OR3 카드 상세 명세

> **(이전 체계·역사) 2026-12-01 강화 체계 변경**: 최대 레벨 13 → **3**, 비용 3/33/333. 표준 Lv.1·2 HP +3, Lv.3 ATK +3; A-212·케르베로스·A-413 Lv.1·2 HP +3, Lv.3 ATK +1; 체력만 오르는 건물·정찰 드론 매 레벨 HP +3; 강화 가능 마법 매 레벨 효과 수치(피해량) +3. 2026-12-07에 이 문서의 카드별 강화 행·`Lv.3 결과`·레벨표를 이 체계와 현재 `cards.json` 기본 능력치로 다시 계산했다(`CardLevelStatRules`·`SpellUpgradeRules`·`CardUpgradeRules` 기준). 강화 비용은 [강화 규칙](meta_rules.md#card-upgrade-costs)을 따른다.

> **2026-12-11 강화 증가량 개편(CC-20261211-07)**: 이 문서의 카드별 강화 규칙과 Lv.1–3 값은 2026-12-12에 누적 +1/+2/+3 체계로 다시 계산했다(CC-20261212-03). 기준표는 [meta_rules.md](meta_rules.md#card-upgrade-costs). 날짜가 붙은 이전 수치는 역사 기록이다.

최초 작성 기준일: 2026-09-07 / 강화 규칙·공통 설명 갱신: 2026-09-12 / n연타 반격 규칙 갱신: 2026-09-13 / 종족 설정·뉴클리어·마법 증폭진 추가 갱신: 2026-09-21 / 뉴클리어 효과·강화 및 지진·메테오·오크 광전사·오크 족장·스켈레톤아처·엘프 장로 신규 카드 갱신: 2026-09-30 / 개방 방주·마나 대포·파이어스피어·플라즈마 쉴드·마나쉴드·트랩-리턴·트랩-미러 필드·트랩-반응 장갑·트랩-아이언 돔·트랩-서먼 트랩 신규 카드 갱신: 2026-10-01

최신 카드 추가 및 대조: 2026-12-08 (`cards.json` 118종, 네이티브 카탈로그 115종: 11-28~12-03 추가 12종 `유니콘`·`오크 대족장`·`오크 주술사`·`미믹`·`오우거`·`트롤`·`샐러맨더`·`프로스트`·`이그니스`·`크라켄`·`플라잉 아이`·`플라잉 아이즈` 상세 추가, 카드별 기본 능력치·비용·원본 JSON을 현재 `cards.json`과 다시 대조). 이전 대조: 2026-11-28 (106종, 11-26 이후 `무형지독`·`무림맹 총군사`·`트랩-진법`·`A-113`·`R-320`·`정찰 드론`·`기가 팩토리` 추가, `용사` 중립·레전더리·골드 3·공개 및 `화산파 장로` 기 6 반영). 강화 코드와 서버 보상 필터를 정적으로 비교했다. 아래 과거 실행 검증 기록은 그 날짜의 결과이며 이번 문서 대조가 Unity 실행·클라이언트 빌드·운영 서버 배포를 뜻하지 않는다.

반응 장갑 추가 실행 검증(2026-10-01): 분리 Unity 6000.3.12f1의 관련 17개 fixture에서 468/468 통과, 네이티브 등록 50→51 및 반복 등록·기존 자산 보존 확인. 복사 실제 서버 빌드 오류 0·기존 경고 95, `BattleSession` 12그룹 통과. 증거는 `TempBuild/ExplosiveReactiveArmour_20261001/`에 있으며 사용자 앱 빌드·설치나 운영 배포는 수행하지 않았다.

최근 밸런스(2026-10-20 소스 대조, 2026-12-08 현재 `cards.json`으로 재확인): A-212 HP30, 고블린 마나2·ATK/HP20/20, 좀비 ATK20, 레드 드래곤 ATK/HP40/40·턴 종료 마법 피해20, 소림1대제자10/40, 방패병HP40, 파이어스피어 피해30, 파이어월 피해15, 뉴클리어 전력15. 상단 기5, 개방 분타 기2, 만년설삼 기3+골드1, 마정석 꾸러미 골드6. Lv.3 결과는 해당 카드 절과 현재 강화 규칙을 따른다.

이 문서는 카드 원본 데이터, 강화 코드, 개별 전투 효과 및 과거 대화 복원 기록을 대조한 현재 설정의 스냅샷이다. 개별 카드 추가와 밸런스 변경은 아래 날짜별 확정 스펙에 반영한다.

## 1. 범위와 읽는 방법

- JSON/domain 카드 정의 118종: 판타지 39, 무림 31, 과학 문명 35, 중립 13. Unity 네이티브 `StarterTenCardCatalog` 자산은 트랩 7종을 포함해 115종으로 구분한다.
- 종류: 유닛 61, 건물 10, 마법 47(`ScriptedSpell` 36, `TrapSpell` 7, `DamageSpell` 2, `PersistentResourceSpell` 2). 마스터는 덱 카드가 아니므로 118종에서 제외한다.
- 덱 빌딩 On 115종 / Off 3종. `includeInRewards` 적용값 On 90종 / Off 28종(실제 랜덤 보상 풀은 `RewardCardEligibility`의 강화 가능 규칙 적용으로 88종; 2026-11-23부터 `TrapReturn` 예외 없음).
- 미등록 기획 1종: Card Grader. 확인되지 않은 항목은 미확정으로 남긴다.
- 기본 능력치는 Lv.0이다. 현재 HP, 버프·디버프, 부활 누적, 웨어울프 효과, 개방 방주 골드 보너스, 주문력 등 전투 중 값은 별도로 계산된다.
- On/Off는 등장 설정이지 이미지 완성도나 실기기 최종 검증 여부가 아니다.
- 일반 공격 속성과 카드 효과의 피해 속성은 별도로 설정된다. 현재 레드 드래곤은 일반 공격과 턴 종료 효과가 모두 마법 피해다.
- 아래 원문 JSON은 모든 명시된 카드 필드를 보존한다. JSON 미지정 값과 해당 카드 종류에 적용되지 않는 필드는 구분한다.

## 2. 공통 기본값과 적용 규칙

| 항목 | 현재 기준 |
|---|---|
| 자원 | 마나·기·전력·골드. 네 항목 중 생략된 비용은 0 |
| 골드 대체 | 카드 사용 시 부족한 마나·기·전력을 골드로 1:1 대체. 명시된 골드 비용은 별도로 지불 |
| 전력 소모 | 소유자 턴 시작 시 지불하며 골드 대체 가능. 전액 지불 불가 시 방전. 망각·봉인 등 세부 예외는 전투 규칙 참조 |
| 일반 공격 | 유닛은 기본 턴당 1회, 공격당 1타격. ATK 0이면 공격·반격 불가. 속공이 없으면 소환한 턴 공격 불가 |
| n연타 | 카드 이름과 관계없이 일반 공격과 적법한 근접 반격 각각 자신의 유효 n만큼 타격. 각 타격에 방어력을 적용하며 공격자·반격자의 연타 수를 서로 곱하지 않음. 망각 중 1타격, 방전·봉인·스턴·빙결은 반격 불가 |
| 건물 | 현재 등록 건물은 모두 이동·공격 불가. JSON 로더의 기본 Melee/CanMove 값이 건물의 이동·공격을 허용하는 것은 아님 |
| 생략 플래그 | hasRush/hasReplicate/hasBerserker/hasEndure/hasShielder/hasLifeSteal/hasHiding/hasFlying/hasPiercing는 false |
| 생략 상태 수치 | 방어력·유지비·주문력·초기 봉인 횟수는 0, 무적은 None |
| 등장 기본값 | includeInDraft / includeInRewards 생략 시 true |
| 실제 보상 풀 | 유효한 카드 정의 + includeInRewards=true + 강화 가능 + Master 제외 (2026-11-23 사용자 결정으로 TrapReturn 예외 제거) |
| 강화 비용 | 최대 Lv.3. 목표 Lv.1/2/3은 카드 3/10/30장·계정 골드 10/100/333·별의 조각 1/5/20(2026-12-13). 전투 골드와 계정 골드는 별개. [전체 비용표](meta_rules.md#card-upgrade-costs) |
| 일반 강화 | (2026-12-11, 누적) Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3. Lv.3 총 ATK +6 / HP +6 (마왕·용사·정찰 드론 포함) |
| 연타형 강화 | A-212·케르베로스·A-413은 Lv.1 HP +1, Lv.2 ATK +1·HP +2, Lv.3 ATK +1·HP +3. Lv.3 총 ATK +2 / HP +6 |
| 광마형 강화 | 광마는 Lv.1 ATK +1·HP +1, Lv.2 ATK +1·HP +2, Lv.3 ATK +1·HP +3. Lv.3 총 ATK +3 / HP +6 |
| 건물 강화 | 현재 건물 11종(마나의 샘·로봇 공장·개방 분타·객잔·상단·발전소·기가 팩토리·원자력 발전소·마법 증폭진·랜덤 머신·발전 위성)은 Lv.1 HP +1, Lv.2 HP +2, Lv.3 HP +3, ATK 증가 없음 (Lv.3 총 HP +6) |
| 피해 마법 강화 | 파이어볼·파이어월·시한폭탄·생화학폭탄·뉴클리어·지진·메테오·파이어스피어 등 강화 가능 마법 19종은 Lv.1 +1, Lv.2 +2, Lv.3 +3 피해·효과 수치(누적 Lv.3 총 +6; 여러 번 발동하는 마법은 회당 수치에 더함. 뉴클리어는 즉시 피해만 증가, 지진 건물 피해는 증가된 기본 피해의 3배) |
| 무기 마법 강화 | 광선검(`Lightsaber`, 2026-12-21: 25→31, 내구도 2 고정)·마검(`DemonicSword`, 2026-12-22: 44→50, 내구도 1 고정)·성검(`HolySword`, 2026-12-22: 33→39, 내구도 3 고정)·네크로노미콘(`Necronomicon`, 2026-12-23: 24→30, 내구도 2 고정)은 Lv.1 공격력 +1, Lv.2 공격력 +2, Lv.3 공격력 +3(누적 Lv.3 총 +6, 내구도 고정) |
| 소환 레벨 마법 강화 | 서리폭풍(`FrostStorm`, 2026-12-26: 소환 프로스트 레벨 0→3, 10/40→16/46)·대분화(`Supereruption`, 2026-12-26: 소환 이그니스 레벨 0→3, 45/20→51/26)은 기본 효과 수치 0에서 레벨업마다 +1 증가(Lv.1→1, Lv.2→2, Lv.3→3)하며 소환되는 유닛의 강화 레벨이 마법 카드의 강화 레벨과 연동된다 |
| 방어 버프 마법 | 플라즈마 쉴드·마나쉴드는 강화 불가. 물리·마법 방어력 부여량은 각각 +10 고정이며 랜덤 카드 보상·카드팩에서 제외 |
| 레벨 범위 예외 | 유닛/건물 능력치 계산은 3 초과를 3으로 제한. 마법 피해 계산은 0 미만 또는 3 초과 레벨의 보너스를 0으로 처리 |
| 트랩 | TrapSpell의 설치 비용 0과 별도 trapActivationCost를 구분. 조건·비용 충족 때 1회 소모하며 동일 소유자/CardId 중복 설치 불가 |
| 효과 문구와 실제 기능 | effectText/specialEffectText는 설명 데이터. 하드코딩된 효과 수치·처리 순서는 전투 코드와 함께 수정해야 함 |
| 종족 | 유닛 전용 복수 목록, 없음 허용. 망각에도 유지. [전체 지정값](unit_races.md) |
| 유효 상태 | 방전·망각·봉인·스턴·빙결 및 효과별 상호작용은 battle_rules.md와 개별 효과 코드를 따름. 스턴·빙결 체계가 있어도 기존 카드에 자동으로 부여되지는 않음 |

## 3. 카드 찾아보기

| 문명 | 카드 | 종류 | 희귀도 | 덱 빌딩 | 강화 |
|---|---|---|---|---|---|
| 판타지 | [블루 드래곤 (BlueDragon)](#card-bluedragon) | 유닛 | 레전더리 | On | 가능 |
| 판타지 | [케르베로스 (Cerberus)](#card-cerberus) | 유닛 | 레어 | On | 가능 |
| 판타지 | [엘프 장궁수 (ElfLongbowScout)](#card-elflongbowscout) | 유닛 | 언커먼 | On | 가능 |
| 판타지 | [엘프 장로 (ElfElder)](#card-elf-elder) | 유닛 | 레어 | On | 가능 |
| 판타지 | [마법 증폭진 (MagicAmplificationCircle)](#card-magicamplificationcircle) | 건물 | 커먼 | On | 가능 |
| 판타지 | [마나포션 (ManaPotion)](#card-manapotion) | 마법 / 개별 효과 | 커먼 | On | 가능 |
| 판타지 | [서리폭풍 (FrostStorm)](#card-froststorm) | 마법 / 소환 | 레어 | On | 가능 |
| 판타지 | [대분화 (Supereruption)](#card-supereruption) | 마법 / 소환 | 레어 | On | 가능 |
| 판타지 | [체력 포션 (HPPotion)](#card-hppotion) | 마법 / 개별 효과 | 커먼 | On | 가능 |
| 과학 문명 | [제트팩 (Jetpack)](#card-jetpack) | 마법 / 개별 효과 | 커먼 | On | 불가 |
| 판타지 | [마나쉴드 (ManaShield)](#card-manashield) | 마법 / 방어 버프 | 커먼 | On | 불가 |
| 판타지 | [메테오 (Meteor)](#card-meteor) | 마법 / 개별 효과 | 유니크 | On | 가능 |
| 판타지 | [파이어스피어 (FireSpear)](#card-firespear) | 마법 / 개별 효과 | 커먼 | On | 가능 |
| 판타지 | [파이어볼 (firebolt)](#card-firebolt) | 마법 / 직접 피해 | 커먼 | On | 가능 |
| 판타지 | [파이어월 (Firewall)](#card-firewall) | 마법 / 개별 효과 | 언커먼 | On | 가능 |
| 판타지 | [고블린 (Goblin)](#card-goblin) | 유닛 | 커먼 | On | 가능 |
| 판타지 | [스켈레톤 (Skeleton)](#card-skeleton) | 유닛 | 커먼 | On | 가능 |
| 판타지 | [스켈레톤아처 (SkeletonArcher)](#card-skeletonarcher) | 유닛 | 커먼 | On | 가능 |
| 판타지 | [좀비 (Zombie)](#card-zombie) | 유닛 | 커먼 | On | 가능 |
| 판타지 | [오크 전사 (OrcWarrior)](#card-orcwarrior) | 유닛 | 커먼 | On | 가능 |
| 판타지 | [오크 광전사 (OrcBerserker)](#card-orcberserker) | 유닛 | 언커먼 | On | 가능 |
| 판타지 | [오크 족장 (OrcChieftain)](#card-orcchieftain) | 유닛 | 레어 | On | 가능 |
| 판타지 | [웨어울프 (Werewolf)](#card-werewolf) | 유닛 | 언커먼 | On | 가능 |
| 판타지 | [마왕 (DemonKing)](#card-demonking) | 유닛 | 레전더리 | Off | 가능 |
| 중립 | [용사 (Hero)](#card-hero) | 유닛 | 레전더리 | On | 가능 |
| 판타지 | [골렘 (Golem)](#card-golem) | 유닛 | 커먼 | On | 가능 |
| 판타지 | [마나 대포 (ManaCannon)](#card-manacannon) | 유닛 | 언커먼 | On | 가능 |
| 판타지 | [마나의 샘 (ManaPond)](#card-manapond) | 건물 | 레어 | On | 가능 |
| 판타지 | [마나 위버 (ManaWeaver)](#card-manaweaver) | 유닛 | 언커먼 | On | 가능 |
| 판타지 | [마정석 (ManaStone)](#card-manastone) | 마법 / 개별 효과 | 커먼 | On | 불가 |
| 판타지 | [마정석 꾸러미 (ManaStoneBundle)](#card-manastonebundle) | 마법 / 개별 효과 | 언커먼 | On | 불가 |
| 판타지 | [레드 드래곤 (RedDragon)](#card-reddragon) | 유닛 | 레전더리 | On | 가능 |
| 판타지 | [뱀파이어 (Vampire)](#card-vampire) | 유닛 | 언커먼 | On | 가능 |
| 판타지 | [트랩-미러 필드 (TrapMirrorField)](#card-trapmirrorfield) | 마법 / 트랩 | 레어 | On | 불가 |
| 무림 | 트랩-반탄강기 (ReboundingQi) — 상세는 battle_rules.md `트랩-반탄강기 (ReboundingQi)` | 마법 / 트랩 | 언커먼 | On | 가능 |
| 무림 | [천라지망 (CheonraJimang)](#card-cheonrajimang) | 마법 / 개별 효과 | 레어 | On | 불가 |
| 무림 | [점혈 (AcupointSeal)](#card-acupointseal) | 마법 / 개별 효과 | 커먼 | On | 불가 |
| 무림 | [천살성 (KillingStar)](#card-killingstar) | 마법 / 개별 효과 | 언커먼 | On | 불가 |
| 무림 | [대환단 (Daehwandan)](#card-daehwandan) | 마법 / 개별 효과 | 레전더리 | On | 가능 |
| 무림 | [영약: 만년설삼 (TenThousandYearSnowGinseng)](#card-tenthousandyearsnowginseng) | 마법 / 지속 자원 | 유니크 | On | 불가 |
| 무림 | [고독 (Gu)](#card-gu) | 마법 / 개별 효과 | 유니크 | On | 불가 |
| 무림 | [환술 (HuanShu)](#card-huanshu) | 마법 / 개별 효과 | 언커먼 | On | 불가 |
| 무림 | [개방 분타 (GaebangBranch)](#card-gaebangbranch) | 건물 | 커먼 | On | 가능 |
| 무림 | [상단 (MerchantCaravan)](#card-merchantcaravan) | 건물 | 언커먼 | On | 가능 |
| 무림 | [객잔 (Inn)](#card-inn) | 건물 | 커먼 | On | 가능 |
| 무림 | [개방 방주 (GaebangChief)](#card-gaebangchief) | 유닛 | 유니크 | On | 가능 |
| 무림 | [광마 (Gwangma)](#card-gwangma) | 유닛 | 유니크 | On | 가능 |
| 무림 | [소림 1대 제자 (Shaolin_1st_Disciple)](#card-shaolin_1st_disciple) | 유닛 | 커먼 | On | 가능 |
| 무림 | [청룡 (GreenDragon)](#card-greendragon) | 유닛 | 레전더리 | On | 가능 |
| 무림 | [영물:산군 (Sangun)](#card-sangun) | 유닛 | 언커먼 | On | 가능 |
| 무림 | [소림 방장 (ShaolinAbbot)](#card-shaolinabbot) | 유닛 | 언커먼 | On | 가능 |
| 무림 | [아미 방장 (EmeiAbbot)](#card-emeiabbot) | 유닛 | 언커먼 | On | 가능 |
| 무림 | [아미 1대 제자 (Emei_1st_Disciple)](#card-emei_1st_disciple) | 유닛 | 커먼 | On | 가능 |
| 무림 | [화산파1대제자 (Huashan_1st_Disciple)](#card-huashan_1st_disciple) | 유닛 | 커먼 | On | 가능 |
| 무림 | [화산파 장로 (HuashanElder)](#card-huashanelder) | 유닛 | 언커먼 | On | 가능 |
| 무림 | [살수 (Assassin)](#card-assassin) | 유닛 | 커먼 | On | 가능 |
| 무림 | [살문주 (MasterAssassin)](#card-masterassassin) | 유닛 | 커먼 | On | 가능 |
| 무림 | [영약:공청석유 (StalactiteMilk)](#card-stalactitemilk) | 마법 / 개별 효과 | 레어 | On | 불가 |
| 무림 | [개방 거지 (GaebangBeggar)](#card-gaebangbeggar) | 유닛 | 커먼 | On | 가능 |
| 과학 문명 | [트랩-반응 장갑 (ExplosiveReactiveArmour)](#card-explosivereactivearmour) | 마법 / 트랩 | 레어 | On | 불가 |
| 과학 문명 | [트랩-아이언 돔 (IronDome)](#card-irondome) | 마법 / 트랩 | 레어 | On | 불가 |
| 과학 문명 | [플라즈마 쉴드 (PlasmaShield)](#card-plasmashield) | 마법 / 방어 버프 | 커먼 | On | 불가 |
| 과학 문명 | [뉴클리어 (Nuclear)](#card-nuclear) | 마법 / 개별 효과 | 레전더리 | On | 가능 |
| 과학 문명 | [A-111 (A-111)](#card-a-111) | 유닛 | 커먼 | On | 가능 |
| 과학 문명 | [A-212 (A-212)](#card-a-212) | 유닛 | 레어 | On | 가능 |
| 과학 문명 | [A-301 (A-301)](#card-a-301) | 유닛 | 커먼 | On | 가능 |
| 과학 문명 | [로봇 공장 (RobotFactory)](#card-robotfactory) | 건물 | 레어 | Off | 가능 |
| 과학 문명 | [발전소 (PowerPlant)](#card-powerplant) | 건물 | 커먼 | On | 가능 |
| 과학 문명 | [원자력 발전소 (NuclearPowerPlant)](#card-nuclearpowerplant) | 건물 | 레어 | On | 가능 |
| 과학 문명 | [시한폭탄 (TimedBomb)](#card-timedbomb) | 마법 / 개별 효과 | 커먼 | On | 가능 |
| 과학 문명 | [생화학폭탄 (BiochemicalBomb)](#card-biochemicalbomb) | 마법 / 개별 효과 | 언커먼 | On | 가능 |
| 과학 문명 | [초소형 발전기 (Microreactor)](#card-microreactor) | 마법 / 지속 자원 | 언커먼 | On | 불가 |
| 과학 문명 | [보조배터리 (PowerBank)](#card-powerbank) | 마법 / 개별 효과 | 커먼 | On | 불가 |
| 과학 문명 | [섬광탄 (Flashbang)](#card-flashbang) | 마법 / 개별 효과 | 커먼 | On | 불가 |
| 과학 문명 | [EMP (EMP)](#card-emp) | 마법 / 개별 효과 | 커먼 | On | 불가 |
| 과학 문명 | [공중전함 (SkyBattleship)](#card-skybattleship) | 유닛 | 유니크 | On | 가능 |
| 과학 문명 | [스텔스 폭격기 (StealthBomber)](#card-stealthbomber) | 유닛 | 언커먼 | On | 가능 |
| 과학 문명 | [A-413 (A-413)](#card-a413) | 유닛 | 커먼 | On | 가능 |
| 과학 문명 | [탱크 (Tank)](#card-tank) | 유닛 | 언커먼 | On | 가능 |
| 과학 문명 | [장갑차 (ArmoredVehicle)](#card-armoredvehicle) | 유닛 | 커먼 | On | 가능 |
| 과학 문명 | [대공포 (AntiAircraftGun)](#card-antiaircraftgun) | 유닛 | 커먼 | On | 가능 |
| 과학 문명 | [생체 강화제 (BioEnhancer)](#card-bioenhancer) | 마법 / 개별 효과 | 커먼 | On | 가능 |
| 과학 문명 | [라이프 인젝터 (LifeInjector)](#card-lifeinjector) | 마법 / 개별 효과 | 커먼 | On | 가능 |
| 과학 문명 | [나노머신 (NanoMachine)](#card-nanomachine) | 마법 / 개별 효과 | 언커먼 | On | 가능 |
| 중립 | [트랩-서먼 트랩 (SummonTrap)](#card-summontrap) | 마법 / 트랩 | 커먼 | On | 가능 |
| 중립 | [트랩-리턴 (TrapReturn)](#card-trapreturn) | 마법 / 트랩 | 레어 | On | 불가 |
| 중립 | [지진 (Earthquake)](#card-earthquake) | 마법 / 개별 효과 | 언커먼 | On | 가능 |
| 중립 | [금광 채굴꾼 (GoldMiner)](#card-goldminer) | 유닛 | 커먼 | On | 가능 |
| 중립 | [방패병 (Shieldbearer)](#card-shieldbearer) | 유닛 | 커먼 | On | 가능 |

| 중립 | [욕망의 단지 (JarOfGreed)](#card-jarofgreed) | 마법 / 즉시 드로우 | 레어 | On | 불가 |
| 중립 | [불사조 (Phoenix)](#card-phoenix) | 유닛 | 레어 | On | 가능 |
| 중립 | [랜덤 박스 (RandomBox)](#card-randombox) | 마법 / 개별 효과 | 언커먼 | On | 불가 |
| 중립 | [랜덤 머신 (RandomMachine)](#card-randommachine) | 건물 | 언커먼 | On | 가능 |
| 판타지 | [유니콘 (Unicorn)](#card-unicorn) | 유닛 | 레어 | On | 가능 |
| 판타지 | [오크 대족장 (OrcWarchief)](#card-orcwarchief) | 유닛 | 유니크 | On | 가능 |
| 판타지 | [오크 주술사 (OrcShaman)](#card-orcshaman) | 유닛 | 언커먼 | On | 가능 |
| 판타지 | [미믹 (Mimic)](#card-mimic) | 유닛 | 커먼 | On | 가능 |
| 판타지 | [오우거 (Orge)](#card-orge) | 유닛 | 커먼 | On | 가능 |
| 판타지 | [트롤 (Troll)](#card-troll) | 유닛 | 커먼 | On | 가능 |
| 판타지 | [샐러맨더 (Salamander)](#card-salamander) | 유닛 | 커먼 | On | 가능 |
| 판타지 | [프로스트 (Frost)](#card-frost) | 유닛 | 언커먼 | On | 가능 |
| 판타지 | [이그니스 (Ignis)](#card-ignis) | 유닛 | 언커먼 | On | 가능 |
| 중립 | [크라켄 (Kraken)](#card-kraken) | 유닛 | 언커먼 | On | 가능 |
| 중립 | [플라잉 아이 (FlyingEye)](#card-flyingeye) | 유닛 | 커먼 | On | 가능 |
| 중립 | [플라잉 아이즈 (FlyingEyes)](#card-flyingeyes) | 유닛 | 커먼 | On | 가능 |

## 4. 등록 카드 상세

<a id="card-a-212"></a>
### A-212 (신규)

| 항목 | 값 |
|---|---|
| 이름 / CardId | A-212 / A-212 |
| 종족 | 기계 |
| 종류 / 문명 / 희귀도 | 유닛 / 과학 문명 / 레어 |
| 비용 | 전력 4 |
| 차지 타일 / 이동 | 1×1 / 가능 |
| 공격 유형 / 데미지 속성 | 근거리 / 물리 |
| 기본 ATK / HP | 10 / 30 |
| 물리 / 마법 방어력 | 0 / 0 |
| 특수효과 | 4연타, 전력 소모:2 |
| 일반 효과 | 없음 |
| 덱 빌딩 / 랜덤 보상 | On / On |
| 강화 | 최대 Lv.3. Lv.1 HP +1, Lv.2 ATK +1·HP +2, Lv.3 ATK +1·HP +3 (2026-12-11 누적) |
| Lv.2 / Lv.3 ATK·HP | 11/33 / 12/36 |
| 소환 턴 공격 | 불가 (속공 없음) |
| 카드 이미지 | Assets/Project333/Resources/Project333/CardArtwork/A-212.png |
| 애니메이션 | Assets/Unit/A-212: Idle, Run, Attack, BeAttacked, Death. 방전은 Idle 대체 |

4연타는 일반 공격 또는 적법한 근접 반격 한 번에 4번 타격하는 효과이며, 매 타격마다 방어력을 적용한다.
로봇 공장의 생성 후보에 포함된다. 전력 소모:2는 기존 유지비 순서와 골드 대체 규칙을 따른다.
유지비를 낼 수 없으면 방전된다. 기존 봉인·망각·방전의 효과 억제 규칙을 그대로 따른다.
이번 추가로 기존 AI 고정 덱 10개를 자동 수정하지는 않는다.

**원본 카드 데이터**

```json
{
  "id": "A-212",
  "displayName": "A-212",
  "definitionType": "Unit",
  "races": [
    "Robot"
  ],
  "rarity": "Rare",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 4
  },
  "specialEffectText": "4연타\n전력 소모:2",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 10,
  "health": 30,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "isScience": true,
  "sciencePowerUpkeep": 2,
  "hitsPerAttack": 4
}
```

<a id="card-bluedragon"></a>

### 01. 블루 드래곤 (BlueDragon)

| 항목 | 내용 |
|---|---|
| 이름 | 블루 드래곤 |
| 종족 | 드래곤 |
| cardId | `BlueDragon` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 레전더리 (Legendary) |
| 사용 비용 | 마나 9 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 40 / 50 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 원거리 (Ranged) |
| 일반 공격 데미지 속성 | 마법 (Magic) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 있음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 46 / HP 56 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 내 턴 종료 시 마주보는 열의 소환물을 빙결시킨다 |
| 특수효과 문구 원문 | 비행 |
| 효과 요약 | 비행. 내 턴 종료 시 마주보는 열(내 열 `c` ↔ 상대 열 `4-c`)의 상대 소환물을 빙결시킨다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/BlueDragon.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**판정 및 구분할 사항**

내 턴 종료 시 블루 드래곤이 살아 있고 효과가 활성화된 상태면 마주보는 열(`4 - column`)의 상대 소환물(전열·후열)에 빙결을 부여한다. 기존 아군 체력 33 회복 효과는 무림 레전더리 유닛 [청룡 (`GreenDragon`)](#card-greendragon)으로 이전되었다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "BlueDragon",
  "displayName": "블루 드래곤",
  "definitionType": "Unit",
  "races": ["Dragon"],
  "rarity": "Legendary",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 9
  },
  "effectText": "내 턴 종료 시 마주보는 열의 소환물을 빙결시킨다",
  "specialEffectText": "비행",
  "attackType": "Ranged",
  "damageType": "Magic",
  "attack": 40,
  "health": 50,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasFlying": true
}
```

<a id="card-cerberus"></a>

### 02. 케르베로스 (Cerberus)

| 항목 | 내용 |
|---|---|
| 이름 | 케르베로스 |
| 종족 | 야수 |
| cardId | `Cerberus` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 레어 (Rare) |
| 사용 비용 | 마나 3 / 기 0 / 전력 0 / 골드 3 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 10 / 66 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 3회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 연타형(2026-12-11): Lv.1 HP +1, Lv.2 ATK +1·HP +2, Lv.3 ATK +1·HP +3 (누적 Lv.3 총 ATK +2 / HP +6) |
| Lv.3 결과 | ATK 12 / HP 72 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 3연타 |
| 효과 요약 | 일반 공격과 적법한 근접 반격 한 번에 각각 3회 타격한다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Cerberus.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Cerberus",
  "displayName": "케르베로스",
  "definitionType": "Unit",
  "races": [
    "Beast"
  ],
  "rarity": "Rare",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 3,
    "gold": 3
  },
  "specialEffectText": "3연타",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 10,
  "health": 66,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hitsPerAttack": 3
}
```

<a id="card-elflongbowscout"></a>

### 03. 엘프 장궁수 (ElfLongbowScout)

| 항목 | 내용 |
|---|---|
| 이름 | 엘프 장궁수 |
| 종족 | 엘프 |
| cardId | `ElfLongbowScout` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 2 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 10 / 20 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 원거리 (Ranged) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 가능: 활성 속공이 소환 후 공격 제한을 해제 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 있음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 16 / HP 26 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 속공 |
| 효과 요약 | 속공 |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/ElfLongbowScout.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**판정 및 구분할 사항**

속공은 소환한 턴의 공격 제한만 해제하며 공격 횟수를 늘리지 않는다(관통은 엘프 장로에만 있음).

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "ElfLongbowScout",
  "displayName": "엘프 장궁수",
  "definitionType": "Unit",
  "races": ["Elf"],
  "rarity": "Uncommon",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 2
  },
  "specialEffectText": "속공",
  "attackType": "Ranged",
  "damageType": "Physical",
  "attack": 10,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasRush": true
}
```

<a id="card-firebolt"></a>

### 04. 파이어볼 (firebolt)

| 항목 | 내용 |
|---|---|
| 이름 | 파이어볼 |
| cardId | `firebolt` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 마법 / 직접 피해 / `DamageSpell` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 1 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 효과 피해 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적, Lv.3 총 +6) |
| Lv.3 결과 | 효과 피해 16 (매 발동/대상 기준, 주문력·방어력 등 미반영) |
| 효과 문구 원문 | 대상 하나에게 마법 피해 10 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 선택한 합법적 대상 하나에게 마법 피해 10. 자기편과 상대편 대상 지정이 가능하다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 10 / 마법 (Magic) |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Firebolt.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**판정 및 구분할 사항**

자기편과 상대편의 합법적인 1타일 대상을 지정할 수 있다. 피해는 기본 10 + 강화 보너스(Lv.1/2/3 누적 +1/+3/+6)이며, 전투 중 주문력이 있으면 마법 피해에 추가된다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "firebolt",
  "displayName": "파이어볼",
  "definitionType": "DamageSpell",
  "rarity": "Common",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "None",
  "cost": {
    "mana": 1
  },
  "effectText": "대상 하나에게 마법 피해 10",
  "damageType": "Magic",
  "damage": 10
}
```

<a id="card-firewall"></a>

### 05. 파이어월 (Firewall)

| 항목 | 내용 |
|---|---|
| 이름 | 파이어월 |
| cardId | `Firewall` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 마법 / 개별 효과 / `ScriptedSpell` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 4 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 효과 피해 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적, Lv.3 총 +6) |
| Lv.3 결과 | 효과 피해 21 (주문력·방어력 등 미반영) |
| 효과 문구 원문 | 5*1타일을 선택한다. 즉시 및 다음 2턴 시작 시, 선택한 타일에 마법 데미지를 입힌다. |
| 특수효과 문구 원문 | 5*1타일을 선택한다. 즉시 및 다음 2턴 시작 시, 선택한 타일에 마법 데미지를 입힌다. |
| 효과 요약 | 5*1타일을 선택한다. 즉시 및 다음 2턴 시작 시, 선택한 타일에 마법 데미지를 입힌다. |
| 개별 효과 ID | `firewall` |
| 피해 마법의 기본 피해 / 속성 | 15 / 마법 (Magic) |
| triggerCount 필드 | 2 (의미는 아래 효과 설명 참조) |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | 해당 cardId와 이름이 일치하는 카드 이미지 파일 없음 (보드 스프라이트 대체 여부와 별개) |

**판정 및 구분할 사항**

한쪽 보드의 전열 또는 후열 5×1을 선택한다. 사용 즉시 한 번 및 다음 두 전역 턴 시작에 각각 한 번, 총 3회 피해를 준다. 즉시 피해는 남은 턴 시작 횟수 2회를 소모하지 않는다. 사용 시점의 강화 피해는 저장하고 주문력은 매 피해 발동 시 현재 값으로 계산한다. 여러 장은 독립적으로 중첩한다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Firewall",
  "displayName": "파이어월",
  "definitionType": "ScriptedSpell",
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "None",
  "cost": {
    "mana": 4
  },
  "effectText": "5*1타일을 선택한다. 즉시 및 다음 2턴 시작 시, 선택한 타일에 마법 데미지를 입힌다.",
  "specialEffectText": "5*1타일을 선택한다. 즉시 및 다음 2턴 시작 시, 선택한 타일에 마법 데미지를 입힌다.",
  "damageType": "Magic",
  "damage": 15,
  "effectId": "firewall",
  "triggerCount": 2
}
```

<a id="card-goblin"></a>

### 06. 고블린 (Goblin)

| 항목 | 내용 |
|---|---|
| 이름 | 고블린 |
| 종족 | 고블린 |
| cardId | `Goblin` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 2 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 20 / 20 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 26 / HP 26 (전투 중 버프·효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 별도 효과 없음. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Goblin.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Goblin",
  "displayName": "고블린",
  "definitionType": "Unit",
  "races": [
    "Goblin"
  ],
  "rarity": "Common",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 2
  },
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 20,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-skeleton"></a>

### 07. 스켈레톤 (Skeleton)

| 항목 | 내용 |
|---|---|
| 이름 | 스켈레톤 |
| 종족 | 언데드 |
| cardId | `Skeleton` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 1 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 10 / 10 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 / 유산: 없음 / 소생: 있음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 16 / HP 16 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | (없음) |
| 특수효과 문구 원문 | 소생 |
| 효과 요약 | 소생: 전투 중 1번, 사망하거나 파괴되면 같은 타일에서 HP 1로 부활한다(버프·상태이상 초기화, 그 턴 공격 불가, 사망 시 효과는 발동). 2026-11-22 유산 드로우를 소생으로 교체. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Skeleton.png` |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Skeleton",
  "displayName": "스켈레톤",
  "definitionType": "Unit",
  "races": [
    "Undead"
  ],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 1
  },
  "effectText": "",
  "specialEffectText": "소생",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 10,
  "health": 10,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-zombie"></a>

### 08. 좀비 (Zombie)

| 항목 | 내용 |
|---|---|
| 이름 | 좀비 |
| 종족 | 언데드 |
| cardId | `Zombie` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 3 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 20 / 1 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 / 유산: 없음 (2026-11-22 삭제) |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 26 / HP 7 (전투 중 버프·효과 미반영) |
| 효과 문구 원문 | 상대 유닛을 처치할 시, 20/1 좀비로 만들고 제어권을 얻는다. |
| 특수효과 문구 원문 | (없음) |
| 효과 요약 | 좀비의 일반 공격(관통·쉴더 피해 포함) 또는 반격 피해로 상대 **유닛**의 HP가 0 이하가 되면, 그 순간 감염되어 좀비 소유자의 20/1 좀비(언데드, 근거리 물리, 이동 가능, 감염 능력 보유, 강화 미적용)가 된다. 좀비 소유자 전장의 Tile_00→Tile_09 순서((0,0),(0,1),(1,0),(1,1)…(4,1)) 첫 빈 타일에 소환되며 그 턴에는 공격할 수 없다. 감염 판정 시점에 아직 치워지지 않은 사망 소환물(같은 교환에서 죽은 좀비 포함)의 타일은 비어 있지 않다. 감염된 유닛은 사망 처리 전에 전장에서 제거되므로 소생·불사조·마왕 부활과 유산 등 사망 효과가 발동하지 않는다. 빈 타일이 없으면 감염은 무효이고 피해자는 일반 사망 규칙(부활·유산 포함)을 따른다. 좀비가 같은 교환에서 죽어도 감염된다. 망각·방전·봉인 중인 좀비는 감염시키지 않으며 마스터·건물은 감염되지 않는다. 손패에서 내는 좀비 카드는 기존 표준 강화를 유지한다. 구현: `ZombieRules`, `ZombieInfectionService` (`AttackService`에서 사망 처리 전 호출). |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Zombie.png` |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Zombie",
  "displayName": "좀비",
  "definitionType": "Unit",
  "races": [
    "Undead"
  ],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 3
  },
  "effectText": "상대 유닛을 처치할 시, 20/1 좀비로 만들고 제어권을 얻는다.",
  "specialEffectText": "",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 20,
  "health": 1,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-orcwarrior"></a>

### 09. 오크 전사 (OrcWarrior)

| 항목 | 내용 |
|---|---|
| 이름 | 오크 전사 |
| 종족 | 오크 |
| cardId | `OrcWarrior` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 3 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 20 / 40 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 26 / HP 46 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 별도 효과 없음. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/OrcWarrior.png` |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "OrcWarrior",
  "displayName": "오크 전사",
  "definitionType": "Unit",
  "races": ["Orc"],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 3
  },
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 20,
  "health": 40,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-werewolf"></a>

### 10. 웨어울프 (Werewolf)

| 항목 | 내용 |
|---|---|
| 이름 | 웨어울프 |
| 종족 | 야수 |
| cardId | `Werewolf` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 3 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 10 / 30 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 있음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 16 / HP 36 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 내 필드의 다른 살아 있는 웨어울프 하나당 ATK +10 |
| 특수효과 문구 원문 | 복제 |
| 효과 요약 | 복제. 살아 있고 효과가 활성화된 동안 같은 필드의 다른 살아 있는 아군 웨어울프마다 ATK +10. 셀 때 방전·망각은 포함하고 봉인은 제외한다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Werewolf.png` |

**판정 및 구분할 사항**

효과를 받는 자신이 방전·망각·봉인이면 효과가 억제된다. 다른 웨어울프를 셀 때는 살아 있는 아군만 세며 봉인은 제외하고 방전·망각은 포함한다. 카드 강화와 전투 중 효과에 따른 추가 ATK는 구분한다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Werewolf",
  "displayName": "웨어울프",
  "definitionType": "Unit",
  "races": ["Beast"],
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 3
  },
  "effectText": "내 필드의 다른 살아 있는 웨어울프 하나당 ATK +10",
  "specialEffectText": "복제",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 10,
  "health": 30,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasReplicate": true
}
```

<a id="card-demonking"></a>

### 11. 마왕 (DemonKing)

| 항목 | 내용 |
|---|---|
| 이름 | 마왕 |
| 종족 | 없음 |
| cardId | `DemonKing` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 레전더리 (Legendary) |
| 사용 비용 | 마나 3 / 기 0 / 전력 0 / 골드 3 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 33 / 33 |
| 기본 물리 / 마법 방어력 | 3 / 3 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 마법 (Magic) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | Off |
| 랜덤 보상 설정값 | Off |
| 실제 랜덤 보상 대상 | 제외 (includeInRewards=false) |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 39 / HP 39 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 사망 시 그 타일에서 봉인된다. 사망 당시 턴 플레이어의 다음 3번째 턴 시작에 ATK/HP +33을 얻고 완전 회복하여 부활한다. 이 효과는 반복해서 발동한다. |
| 특수효과 문구 원문 | 마왕의 귀환 |
| 효과 요약 | 마왕의 귀환. 사망 시 그 타일에서 봉인되고, 사망 당시 턴 플레이어의 다음 세 번째 턴 시작에 누적 ATK/HP +33을 얻어 완전 회복 부활한다. 방전·망각 중 사망하면 영구 제거된다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | 해당 cardId와 이름이 일치하는 카드 이미지 파일 없음 (보드 스프라이트 대체 여부와 별개) |

**판정 및 구분할 사항**

봉인 카운트는 마왕 소유자가 아니라 사망 당시 턴 플레이어의 이후 턴 시작을 센다. 예: 상대 턴에 죽으면 이후 상대 턴 시작 3회를 기다린다. 부활 시 누적 ATK/최대 HP +33과 완전 회복을 적용한다. 부활한 턴에는 일반적인 소환 후 공격 제한이 다시 적용된다. 초기 sealboundOwnerTurnStarts=0은 사망 후 특수 봉인과 별개다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "DemonKing",
  "displayName": "마왕",
  "definitionType": "Unit",
  "races": [],
  "rarity": "Legendary",
  "includeInDraft": false,
  "includeInRewards": false,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 3,
    "gold": 3
  },
  "effectText": "사망 시 그 타일에서 봉인된다. 사망 당시 턴 플레이어의 다음 3번째 턴 시작에 ATK/HP +33을 얻고 완전 회복하여 부활한다. 이 효과는 반복해서 발동한다.",
  "specialEffectText": "마왕의 귀환",
  "attackType": "Melee",
  "damageType": "Magic",
  "attack": 33,
  "health": 33,
  "physicalDefense": 3,
  "magicDefense": 3,
  "canMove": true
}
```

<a id="card-hero"></a>

### 12. 용사 (Hero)

| 항목 | 내용 |
|---|---|
| 이름 | 용사 |
| 종족 | 인간 |
| cardId | `Hero` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 중립 (Neutral) |
| 희귀도 | 레전더리 (Legendary) |
| 사용 비용 | 마나 0 / 기 0 / 전력 0 / 골드 3 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 33 / 33 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 고정 (Fixed) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 가능: 속공 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 있음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | 없음 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 39 / HP 39 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 상대방 소환물을 공격해 파괴할 때마다 공격력 또는 체력+33 |
| 특수효과 문구 원문 | 속공 |
| 효과 요약 | 일반공격으로 상대 소환물을 파괴할 때마다 ATK 또는 최대/현재 HP +33. 각각 50% 확률. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | 해당 cardId와 이름이 일치하는 카드 이미지 파일 없음 (보드 스프라이트 대체 여부와 별개) |

**판정 및 구분할 사항**

속공으로 소환한 턴부터 공격한다. 내 일반공격으로 상대 유닛·건물을 파괴한 경우만 횟수마다 50% 확률로 ATK 또는 최대/현재 HP +33을 얻는다. 반격·마스터·아군·파괴 효과의 연쇄 사망은 제외하고, 동시 반격으로 사망한 용사는 부활하지 않는다. 기존 무적과 턴 종료 성장은 없다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Hero",
  "displayName": "용사",
  "definitionType": "Unit",
  "races": [
    "Human"
  ],
  "rarity": "Legendary",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Neutral",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "gold": 3
  },
  "effectText": "상대방 소환물을 공격해 파괴할 때마다 공격력 또는 체력+33",
  "specialEffectText": "속공",
  "hasRush": true,
  "attackType": "Melee",
  "damageType": "Fixed",
  "attack": 33,
  "health": 33,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-golem"></a>

### 13. 골렘 (Golem)

| 항목 | 내용 |
|---|---|
| 이름 | 골렘 |
| 종족 | 없음 |
| cardId | `Golem` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 2 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 20 / 20 |
| 기본 물리 / 마법 방어력 | 3 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 26 / HP 26 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 별도 효과 없음. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Golem.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Golem",
  "displayName": "골렘",
  "definitionType": "Unit",
  "races": [],
  "rarity": "Common",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 2
  },
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 20,
  "health": 20,
  "physicalDefense": 3,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-manapond"></a>

### 14. 마나의 샘 (ManaPond)

| 항목 | 내용 |
|---|---|
| 이름 | 마나의 샘 |
| cardId | `ManaPond` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 건물 / `Building` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 레어 (Rare) |
| 사용 비용 | 마나 6 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 0 / 20 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 (canAttack=false) |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 3 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 20 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 건물(2026-12-11): Lv.1 HP +1, Lv.2 HP +2, Lv.3 HP +3 (누적 Lv.3 총 HP +6), ATK 증가 없음 |
| Lv.3 결과 | ATK 0 / HP 26 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 생산:마나+3 |
| 특수효과 문구 원문 | 주문력 +20 |
| 효과 요약 | 소유자 턴 시작에 마나 +3. 활성 상태에서 아군 주문력 +20을 제공한다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/ManaPond.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**판정 및 구분할 사항**

2026-09-12 사용자 확정(역사 기록, 현재는 2026-12-11 건물 표 HP +1/+2/+3): 모든 강화 레벨에서 HP만 +1이며 공격력은 증가하지 않는다. 공격 불가 설정과 마나 생산량은 유지한다.

2026-09-13 사용자 확정: 비용을 마나 5로 올리고 주문력 +20을 추가했다. 주문력은 소환 직후부터 제공하며, 피해 발생 시점의 전체 아군 주문력에 합산한다. 기존 HP 전용 강화 규칙은 유지하고 주문력은 모든 레벨에서 20이다.

2026-10-05 사용자 변경: 소환 비용은 마나 6이다. 마나 생산 +3, 주문력 +20과 HP 전용 강화 규칙은 유지한다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "ManaPond",
  "displayName": "마나의 샘",
  "definitionType": "Building",
  "rarity": "Rare",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 6
  },
  "effectText": "생산:마나+3",
  "specialEffectText": "주문력 +20",
  "spellPower": 20,
  "damageType": "None",
  "attack": 0,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canAttack": false,
  "turnStartResourceGain": {
    "mana": 3
  }
}
```

<a id="card-manaweaver"></a>

### 15. 마나 위버 (ManaWeaver)

| 항목 | 내용 |
|---|---|
| 이름 | 마나 위버 |
| 종족 | 인간 |
| cardId | `ManaWeaver` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 2 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 1 / 10 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 원거리 (Ranged) |
| 일반 공격 데미지 속성 | 마법 (Magic) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 1 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 7 / HP 16 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 생산:마나+1 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 소유자 턴 시작에 마나 +1. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/ManaWeaver.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "ManaWeaver",
  "displayName": "마나 위버",
  "definitionType": "Unit",
  "races": ["Human"],
  "rarity": "Uncommon",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 2
  },
  "effectText": "생산:마나+1",
  "attackType": "Ranged",
  "damageType": "Magic",
  "attack": 1,
  "health": 10,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "turnStartResourceGain": {
    "mana": 1
  }
}
```

<a id="card-manastone"></a>

### 16. 마정석 (ManaStone)

| 항목 | 내용 |
|---|---|
| 이름 | 마정석 |
| cardId | `ManaStone` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 마법 / 개별 효과 / `ScriptedSpell` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 0 / 전력 0 / 골드 2 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | Off |
| 실제 랜덤 보상 대상 | 제외 (강화 불가) |
| 강화 가능 여부 | 불가 |
| 레벨별 강화 규칙 | 강화 불가 |
| Lv.3 결과 | 해당 없음 |
| 효과 문구 원문 | 사용 시 마나 +3 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 사용 즉시 마나 +3. |
| 개별 효과 ID | `mana_stone` |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/ManaStone.png` |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "ManaStone",
  "displayName": "마정석",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": false,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "None",
  "cost": {
    "gold": 2
  },
  "effectText": "사용 시 마나 +3",
  "damageType": "None",
  "damage": 0,
  "effectId": "mana_stone"
}
```

<a id="card-manastonebundle"></a>

### 17. 마정석 꾸러미 (ManaStoneBundle)

| 항목 | 내용 |
|---|---|
| 이름 | 마정석 꾸러미 |
| cardId | `ManaStoneBundle` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 마법 / 개별 효과 / `ScriptedSpell` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 0 / 기 0 / 전력 0 / 골드 6 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | Off |
| 실제 랜덤 보상 대상 | 제외 |
| 강화 가능 여부 | 불가 |
| 레벨별 강화 규칙 | 강화 불가 |
| Lv.3 결과 | 해당 없음 |
| 효과 문구 원문 | 사용 시 마나 +9 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 사용 즉시 마나 +9. |
| 개별 효과 ID | `mana_stone_bundle` |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/ManaStoneBundle.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "ManaStoneBundle",
  "displayName": "마정석 꾸러미",
  "definitionType": "ScriptedSpell",
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": false,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "None",
  "cost": {
    "gold": 6
  },
  "effectText": "사용 시 마나 +9",
  "damageType": "None",
  "damage": 0,
  "effectId": "mana_stone_bundle"
}
```

<a id="card-reddragon"></a>

### 18. 레드 드래곤 (RedDragon)

| 항목 | 내용 |
|---|---|
| 이름 | 레드 드래곤 |
| 종족 | 드래곤 |
| cardId | `RedDragon` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 레전더리 (Legendary) |
| 사용 비용 | 마나 10 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 40 / 40 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 마법 (Magic) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 있음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 46 / HP 46 (전투 중 버프·효과 미반영) |
| 효과 문구 원문 | 내 턴 종료 시 상대방 타일 전체에 20 마법 피해 |
| 특수효과 문구 원문 | 비행 |
| 효과 요약 | 비행. 내 턴 종료 시 상대 전장의 봉인되지 않은 모든 소환물과 마스터에게 마법 피해 33. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/RedDragon.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**판정 및 구분할 사항**

일반 공격과 턴 종료 효과는 모두 마법 피해다. 기본 효과 피해 33은 EndTurnService의 상수로 처리하며 일반 공격과 턴 종료 효과 모두 현재 주문력만큼 피해가 증가한다. 카드 강화로 이 효과 피해가 증가하지 않는다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "RedDragon",
  "displayName": "레드 드래곤",
  "definitionType": "Unit",
  "races": [
    "Dragon"
  ],
  "rarity": "Legendary",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 10
  },
  "effectText": "내 턴 종료 시 상대방 타일 전체에 20 마법 피해",
  "specialEffectText": "비행",
  "attackType": "Melee",
  "damageType": "Magic",
  "attack": 40,
  "health": 40,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasFlying": true
}
```

<a id="card-vampire"></a>

### 19. 뱀파이어 (Vampire)

| 항목 | 내용 |
|---|---|
| 이름 | 뱀파이어 |
| 종족 | 뱀파이어 |
| cardId | `Vampire` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 5 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 15 / 50 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 있음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 21 / HP 56 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 흡혈: 공격·반격 계산 후 공격한 유닛에게 실제로 입힌 피해만큼 회복한다. |
| 효과 요약 | 흡혈. 공격 또는 반격 후 살아 있으면 방어 적용 뒤 공격한 유닛·마스터의 HP를 실제로 감소시킨 만큼 회복한다(건물 제외, 환술로 공격한 아군 포함). |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Vampire.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**판정 및 구분할 사항**

흡혈은 방어 적용 후 실제로 감소한 적 HP만큼만 회복하고, 공격 또는 반격 후 자신이 살아 있을 때 발동한다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Vampire",
  "displayName": "뱀파이어",
  "definitionType": "Unit",
  "races": ["Vampire"],
  "rarity": "Uncommon",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 5
  },
  "effectText": "",
  "specialEffectText": "흡혈: 공격·반격 계산 후 공격한 유닛에게 실제로 입힌 피해만큼 회복한다.",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 15,
  "health": 50,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasLifeSteal": true
}
```

<a id="card-cheonrajimang"></a>

### 20. 천라지망 (CheonraJimang)

| 항목 | 내용 |
|---|---|
| 이름 | 천라지망 |
| cardId | `CheonraJimang` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 마법 / 개별 효과 / `ScriptedSpell` |
| 문명 | 무림 (Murim) |
| 희귀도 | 레어 (Rare) |
| 사용 비용 | 마나 0 / 기 5 / 전력 0 / 골드 0 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 제외 (강화 불가) |
| 강화 가능 여부 | 불가 |
| 레벨별 강화 규칙 | 강화 불가 |
| Lv.3 결과 | 해당 없음 |
| 효과 문구 원문 | 유닛을 하나 선택하고, 내 다음 턴 시작 시 그 유닛 파괴 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 유닛 하나를 선택하고 내 다음 턴 시작에 파괴한다. |
| 개별 효과 ID | `cheonra_jimang` |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/CheonraJimang.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "CheonraJimang",
  "displayName": "천라지망",
  "definitionType": "ScriptedSpell",
  "rarity": "Rare",
  "affiliation": "Murim",
  "chargeTileFootprint": "None",
  "cost": {
    "qi": 5
  },
  "effectText": "유닛을 하나 선택하고, 내 다음 턴 시작 시 그 유닛 파괴",
  "damageType": "None",
  "effectId": "cheonra_jimang"
}
```

<a id="card-daehwandan"></a>

### 21. 대환단 (Daehwandan)

| 항목 | 내용 |
|---|---|
| 이름 | 대환단 |
| cardId | `Daehwandan` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 마법 / 개별 효과 / `ScriptedSpell` |
| 문명 | 무림 (Murim) |
| 희귀도 | 레전더리 (Legendary) |
| 사용 비용 | 마나 0 / 기 5 / 전력 0 / 골드 0 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 (강화 가능·보상 플래그 On) |
| 강화 가능 여부 | 가능 |
| 레벨별 강화 규칙 | 효과수치 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적). 공격력 증가량 = 30 + 누적 보너스(0/1/3/6) |
| Lv.3 결과 | 효과수치 36, 내 마스터 공격력 +36 |
| 효과 문구 원문 | 사용 시 내 마스터의 공격력을 증가시킨다. |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 사용 즉시 내 마스터 공격력 +효과수치. Lv.0 30, Lv.3 36. 기 생산 없음. 중첩 가능. |
| 효과수치 (Lv.0) | 30 |
| 개별 효과 ID | `daehwandan` |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Daehwandan.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Daehwandan",
  "displayName": "대환단",
  "definitionType": "ScriptedSpell",
  "rarity": "Legendary",
  "affiliation": "Murim",
  "chargeTileFootprint": "None",
  "cost": {
    "qi": 5
  },
  "effectText": "사용 시 내 마스터의 공격력을 증가시킨다.",
  "effectAmount": 30,
  "damage": 0,
  "damageType": "None",
  "effectId": "daehwandan"
}
```

**강화 레벨별 공격력 증가량**

| 레벨 | 효과수치 / 마스터 공격력 증가량 |
|---|---|
| 0 | +30 |
| 1 | +31 |
| 2 | +33 |
| 3 | +36 |

비용 기5는 그대로다. 주문력·마법 피해 증폭을 더하지 않고 사용자의 마스터에 전투 공격력 버프를 부여한다. 이후 턴 기 생산은 등록하지 않는다.

<a id="card-tenthousandyearsnowginseng"></a>

### 22. 영약: 만년설삼 (TenThousandYearSnowGinseng)

| 항목 | 내용 |
|---|---|
| 이름 | 영약: 만년설삼 |
| cardId | `TenThousandYearSnowGinseng` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 마법 / 지속 자원 / `PersistentResourceSpell` |
| 문명 | 무림 (Murim) |
| 희귀도 | 유니크 (Unique) |
| 사용 비용 | 마나 0 / 기 3 / 전력 0 / 골드 1 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 3 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | Off |
| 실제 랜덤 보상 대상 | 제외 |
| 강화 가능 여부 | 불가 |
| 레벨별 강화 규칙 | 강화 불가 |
| Lv.3 결과 | 해당 없음 |
| 효과 문구 원문 | 다음 내 3턴 동안 생산:기+3 |
| 특수효과 문구 원문 | 지속 마법: 다음 3번의 내 턴 시작 후 종료됩니다. |
| 효과 요약 | 다음 3번의 내 턴 시작마다 기 +3. |
| 개별 효과 ID | `ten_thousand_year_snow_ginseng` |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 3 |
| 지속 종료 문구 | 다음 3번의 내 턴 시작 후 종료됩니다. |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/TenThousandYearSnowGinseng.png` |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "TenThousandYearSnowGinseng",
  "displayName": "영약: 만년설삼",
  "definitionType": "PersistentResourceSpell",
  "rarity": "Unique",
  "includeInDraft": true,
  "includeInRewards": false,
  "affiliation": "Murim",
  "chargeTileFootprint": "None",
  "cost": {
    "qi": 3,
    "gold": 1
  },
  "effectText": "다음 내 3턴 동안 생산:기+3",
  "specialEffectText": "지속 마법: 다음 3번의 내 턴 시작 후 종료됩니다.",
  "damage": 0,
  "damageType": "None",
  "effectId": "ten_thousand_year_snow_ginseng",
  "turnStartResourceGain": {
    "qi": 3
  },
  "ownerTurnStartsRemaining": 3,
  "endConditionText": "다음 3번의 내 턴 시작 후 종료됩니다."
}
```

<a id="card-gu"></a>

### 23. 고독 (Gu)

| 항목 | 내용 |
|---|---|
| 이름 | 고독 |
| cardId | `Gu` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 마법 / 개별 효과 / `ScriptedSpell` |
| 문명 | 무림 (Murim) |
| 희귀도 | 유니크 (Unique) |
| 사용 비용 | 마나 0 / 기 10 / 전력 0 / 골드 0 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | Off |
| 실제 랜덤 보상 대상 | 제외 (강화 불가) |
| 강화 가능 여부 | 불가 |
| 레벨별 강화 규칙 | 강화 불가 |
| Lv.3 결과 | 해당 없음 |
| 효과 문구 원문 | 상대방 유닛 하나를 복종시켜 현재 상태를 보존한 채 내 첫 번째 빈 타일로 가져온다. |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 상대 유닛 하나의 ATK, HP, 효과와 상태를 보존해 첫 번째 빈 아군 타일로 영구 이전한다. 이전 직후에는 일반적으로 공격할 수 없고 속공이 활성화되어 있으면 공격할 수 있다. |
| 개별 효과 ID | `gu` |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Gu.png` |

**판정 및 구분할 사항**

마스터·건물이 아닌 적 유닛 하나를 대상으로 한다. 첫 배치 가능 아군 타일을 (0,0),(0,1),(1,0),(1,1)…(4,1) 순으로 찾는다. ATK/HP·효과·버프·디버프를 보존하며, 공격은 활성 속공이 없는 한 즉시 할 수 없다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Gu",
  "displayName": "고독",
  "definitionType": "ScriptedSpell",
  "rarity": "Unique",
  "includeInDraft": true,
  "includeInRewards": false,
  "affiliation": "Murim",
  "chargeTileFootprint": "None",
  "cost": {
    "qi": 10
  },
  "effectText": "상대방 유닛 하나를 복종시켜 현재 상태를 보존한 채 내 첫 번째 빈 타일로 가져온다.",
  "damageType": "None",
  "damage": 0,
  "effectId": "gu"
}
```

<a id="card-huanshu"></a>

### 24. 환술 (HuanShu)

| 항목 | 내용 |
|---|---|
| 이름 | 환술 |
| cardId | `HuanShu` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 마법 / 개별 효과 / `ScriptedSpell` |
| 문명 | 무림 (Murim) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 0 / 기 3 / 전력 0 / 골드 0 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | Off |
| 실제 랜덤 보상 대상 | 제외 (강화 불가) |
| 강화 가능 여부 | 불가 |
| 레벨별 강화 규칙 | 강화 불가 |
| Lv.3 결과 | 해당 없음 |
| 효과 문구 원문 | 상대방 유닛 하나에게 환술을 영구적으로 부여합니다. 그 유닛이 일반 공격할 때마다 공격 대상이 무작위로 변경됩니다. |
| 특수효과 문구 원문 | 환술: 일반 공격 대상이 무작위로 변경됩니다. |
| 효과 요약 | 상대 유닛 하나에게 환술을 영구적으로 부여한다. 그 유닛이 일반 공격을 선언할 때마다 공격자 자신을 제외한 합법적 소환물·건물·마스터 중 서버가 무작위 대상을 정한다. |
| 개별 효과 ID | `huan_shu` |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/HuanShu.png` |

**판정 및 구분할 사항**

기간 제한이 없는 영구 환술이다. 공격자 자신을 제외하고 양쪽 전장의 합법적인 유닛·건물·마스터 중 무작위 일반 공격 대상을 서버가 결정한다. 기존 3턴 기획은 현재 적용하지 않는다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "HuanShu",
  "displayName": "환술",
  "definitionType": "ScriptedSpell",
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": false,
  "affiliation": "Murim",
  "chargeTileFootprint": "None",
  "cost": {
    "qi": 3
  },
  "effectText": "상대방 유닛 하나에게 환술을 영구적으로 부여합니다. 그 유닛이 일반 공격할 때마다 공격 대상이 무작위로 변경됩니다.",
  "specialEffectText": "환술: 일반 공격 대상이 무작위로 변경됩니다.",
  "damageType": "None",
  "damage": 0,
  "effectId": "huan_shu"
}
```

<a id="card-gaebangbranch"></a>

### 25. 개방 분타 (GaebangBranch)

| 항목 | 내용 |
|---|---|
| 이름 | 개방 분타 |
| cardId | `GaebangBranch` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 건물 / `Building` |
| 문명 | 무림 (Murim) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 2 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 0 / 20 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 (canAttack=false) |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 건물(2026-12-11): Lv.1 HP +1, Lv.2 HP +2, Lv.3 HP +3 (누적 Lv.3 총 HP +6), ATK 증가 없음 |
| Lv.3 결과 | ATK 0 / HP 26 (전투 중 버프·효과 미반영) |
| 효과 문구 원문 | 내 턴 종료 시 내 골드가 0이라면 카드 2장 드로우 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 내 턴 종료 시 내 골드가 0이면 카드 2장을 뽑는다. 소환한 턴에도 발동하고 여러 장이면 타일 순서대로 각각 발동한다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/GaebangBranch.png` |

**판정 및 구분할 사항**

소환한 턴 종료에도 발동한다. 여러 건물은 타일 순서대로 각각 2장을 드로우한다. 손패 초과 카드는 소멸하며 빈 덱의 드로우 실패는 매 시도마다 덱 고갈 고정 피해를 발생시킨다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "GaebangBranch",
  "displayName": "개방 분타",
  "definitionType": "Building",
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 2
  },
  "effectText": "내 턴 종료 시 내 골드가 0이라면 카드 2장 드로우",
  "damageType": "None",
  "attack": 0,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canAttack": false
}
```

<a id="card-merchantcaravan"></a>

### 26. 상단 (MerchantCaravan)

| 항목 | 내용 |
|---|---|
| 이름 | 상단 |
| cardId | `MerchantCaravan` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 건물 / `Building` |
| 문명 | 무림 (Murim) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 0 / 기 5 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 0 / 20 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 (canAttack=false) |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 3; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 건물(2026-12-11): Lv.1 HP +1, Lv.2 HP +2, Lv.3 HP +3 (누적 Lv.3 총 HP +6), ATK 증가 없음 |
| Lv.3 결과 | ATK 0 / HP 26 (전투 중 버프·효과 미반영) |
| 효과 문구 원문 | 생산:골드+3 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 소유자 턴 시작에 골드 +3. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/MerchantCaravan.png` |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "MerchantCaravan",
  "displayName": "상단",
  "definitionType": "Building",
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 5
  },
  "effectText": "생산:골드+3",
  "damageType": "None",
  "attack": 0,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canAttack": false,
  "turnStartResourceGain": {
    "gold": 3
  }
}
```

<a id="card-inn"></a>

### 27. 객잔 (Inn)

| 항목 | 내용 |
|---|---|
| 이름 | 객잔 |
| cardId | `Inn` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 건물 / `Building` |
| 문명 | 무림 (Murim) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 2 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 0 / 20 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 (canAttack=false) |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 1 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 건물(2026-12-11): Lv.1 HP +1, Lv.2 HP +2, Lv.3 HP +3 (누적 Lv.3 총 HP +6), ATK 증가 없음 |
| Lv.3 결과 | ATK 0 / HP 26 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 생산:기+1 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 소유자 턴 시작에 기 +1. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Inn.png` |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Inn",
  "displayName": "객잔",
  "definitionType": "Building",
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 2
  },
  "effectText": "생산:기+1",
  "damageType": "None",
  "attack": 0,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canAttack": false,
  "turnStartResourceGain": {
    "qi": 1
  }
}
```

<a id="card-gwangma"></a>

### 28. 광마 (Gwangma)

| 항목 | 내용 |
|---|---|
| 이름 | 광마 |
| 종족 | 인간 |
| cardId | `Gwangma` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 무림 (Murim) |
| 희귀도 | 유니크 (Unique) |
| 사용 비용 | 마나 0 / 기 8 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 30 / 60 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 2회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 있음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 광마형(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +1·HP +2, Lv.3 ATK +1·HP +3 (누적 Lv.3 총 ATK +3 / HP +6) |
| Lv.3 결과 | ATK 33 / HP 66 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 버서커,<br>2연타 |
| 효과 요약 | 버서커: 잃은 HP 1당 ATK +1. 일반 공격과 적법한 근접 반격 한 번에 각각 2회 타격한다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Gwangma.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Gwangma",
  "displayName": "광마",
  "definitionType": "Unit",
  "races": [
    "Human"
  ],
  "rarity": "Unique",
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 8
  },
  "specialEffectText": "버서커,\n2연타",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 30,
  "health": 60,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hitsPerAttack": 2,
  "hasBerserker": true
}
```

<a id="card-shaolin_1st_disciple"></a>

### 29. 소림 1대 제자 (Shaolin_1st_Disciple)

| 항목 | 내용 |
|---|---|
| 이름 | 소림 1대 제자 |
| 종족 | 인간 |
| cardId | `Shaolin_1st_Disciple` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 무림 (Murim) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 2 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 10 / 40 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 있음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 16 / HP 46 (전투 중 버프·효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 불굴 |
| 효과 요약 | 불굴: 처음 받는 치명적인 피해를 버티고 HP 1로 생존한다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Shaolin_1st_Disciple.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**판정 및 구분할 사항**

불굴은 일반 공격·반격만이 아니라 치명적인 피해에 적용하며 최초 1회 HP 1로 생존한다. 피해가 아닌 직접 파괴와 구분한다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Shaolin_1st_Disciple",
  "displayName": "소림 1대 제자",
  "definitionType": "Unit",
  "races": [
    "Human"
  ],
  "rarity": "Common",
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 2
  },
  "specialEffectText": "불굴",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 10,
  "health": 40,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasEndure": true
}
```

<a id="card-a-111"></a>

### 30. A-111 (A-111)

| 항목 | 내용 |
|---|---|
| 이름 | A-111 |
| 종족 | 기계 |
| cardId | `A-111` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 과학 문명 (ScienceCivilization) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 0 / 전력 1 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 15 / 15 (2026-12-03 13/13에서 변경) |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 가능: 속공/소환 턴 공격 허용 |
| 전력 소모 | 1 (0이면 없음) |
| isScience 플래그 | true |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 있음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 21 / HP 21 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 전력 소모:1<br>속공 |
| 효과 요약 | 전력 소모:1, 속공 |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/A-111.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "A-111",
  "displayName": "A-111",
  "definitionType": "Unit",
  "races": [
    "Robot"
  ],
  "rarity": "Common",
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 1
  },
  "specialEffectText": "전력 소모:1\n속공",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 15,
  "health": 15,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "isScience": true,
  "sciencePowerUpkeep": 1,
  "hasRush": true
}
```

<a id="card-a-301"></a>

### 31. A-301 (A-301)

| 항목 | 내용 |
|---|---|
| 이름 | A-301 |
| 종족 | 기계 |
| cardId | `A-301` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 과학 문명 (ScienceCivilization) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 0 / 전력 2 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 30 / 3 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 원거리 (Ranged) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 1 (0이면 없음) |
| isScience 플래그 | true |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 있음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 있음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 36 / HP 9 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 비행<br>전력 소모:1<br>복제 |
| 효과 요약 | 비행, 전력 소모:1, 복제 |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/A-301.png` |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "A-301",
  "displayName": "A-301",
  "definitionType": "Unit",
  "races": ["Robot"],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 2
  },
  "specialEffectText": "비행\n전력 소모:1\n복제",
  "attackType": "Ranged",
  "damageType": "Physical",
  "attack": 30,
  "health": 3,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "isScience": true,
  "sciencePowerUpkeep": 1,
  "hasFlying": true,

  "hasReplicate": true
}
```

<a id="card-robotfactory"></a>

### 33. 로봇 공장 (RobotFactory)

| 항목 | 내용 |
|---|---|
| 이름 | 로봇 공장 |
| cardId | `RobotFactory` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 건물 / `Building` |
| 문명 | 과학 문명 (ScienceCivilization) |
| 희귀도 | 레어 (Rare) |
| 사용 비용 | 마나 0 / 기 0 / 전력 1 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 0 / 50 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 (canAttack=false) |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 1 (0이면 없음) |
| isScience 플래그 | true |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | Off |
| 랜덤 보상 설정값 | Off |
| 실제 랜덤 보상 대상 | 제외 (includeInRewards=false) |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 건물(2026-12-11): Lv.1 HP +1, Lv.2 HP +2, Lv.3 HP +3 (누적 Lv.3 총 HP +6), ATK 증가 없음 |
| Lv.3 결과 | ATK 0 / HP 56 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 내 턴 시작 시 덱 빌딩에 포함되는 기계 유닛 중 하나를 무작위로 손패에 추가 |
| 특수효과 문구 원문 | 전력 소모:1 |
| 효과 요약 | 전력 소모:1. 소유자 턴 시작에 `기계 + 드래프트 On` 유닛 중 하나를 같은 확률로 손패에 생성한다. 현재 후보는 A-111, A-212, A-301, 공중전함이다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | 해당 cardId와 이름이 일치하는 카드 이미지 파일 없음 (보드 스프라이트 대체 여부와 별개) |

**판정 및 구분할 사항**

공장마다 내 턴 시작 유지비 처리 후 1회 생성한다. 후보는 races에 기계(`Robot`)가 포함되고 includeInDraft=true인 유닛이며 현재 A-111, A-212, A-301, 공중전함이다. 후보별 동일 확률, 공장 처리 순서는 (0,0),(0,1),(1,0)…(4,1)이다. 손패 초과 생성 카드는 소멸하고 덱 고갈 피해는 발생하지 않는다. 상대에게 생성 카드의 정체는 숨긴다. 건물인 공장 자체에는 종족 항목이 없다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "RobotFactory",
  "displayName": "로봇 공장",
  "definitionType": "Building",
  "rarity": "Rare",
  "includeInDraft": false,
  "includeInRewards": false,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 1
  },
  "effectText": "내 턴 시작 시 덱 빌딩에 포함되는 기계 유닛 중 하나를 무작위로 손패에 추가",
  "specialEffectText": "전력 소모:1",
  "damageType": "None",
  "attack": 0,
  "health": 50,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canAttack": false,
  "isScience": true,
  "sciencePowerUpkeep": 1
}
```

<a id="card-powerplant"></a>

### 34. 발전소 (PowerPlant)

| 항목 | 내용 |
|---|---|
| 이름 | 발전소 |
| cardId | `PowerPlant` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 건물 / `Building` |
| 문명 | 과학 문명 (ScienceCivilization) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 0 / 전력 1 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 0 / 30 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 (canAttack=false) |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | true |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 건물(2026-12-11): Lv.1 HP +1, Lv.2 HP +2, Lv.3 HP +3 (누적 Lv.3 총 HP +6), ATK 증가 없음 |
| Lv.3 결과 | ATK 0 / HP 36 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 액티브: 1턴에 1번, 골드를 1 소모해서 전력을 2 얻는다. |
| 효과 요약 | 자신의 행동 턴에 타일을 클릭하고 액티브 버튼을 눌러 사용한다. 소환한 턴부터 발전소마다 턴당 1회, 골드 1 → 전력 2. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/PowerPlant.png` |

**판정 및 구분할 사항**

자동 교환은 하지 않는다. 소환한 턴부터 자신의 Main 단계에서 골드 1을 전부 지불할 수 있을 때만 전력 2를 얻는다. 발전소마다 턴당 한 번이며 망각·방전·봉인 중에는 사용할 수 없다. 재접속해도 사용 기록은 유지된다. 이 지불은 sciencePowerUpkeep가 아니라 별도 건물 효과이므로 전력 소모와 구분한다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "PowerPlant",
  "displayName": "발전소",
  "definitionType": "Building",
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 1
  },
  "effectText": "",
  "specialEffectText": "액티브: 1턴에 1번, 골드를 1 소모해서 전력을 2 얻는다.",
  "damageType": "None",
  "attack": 0,
  "health": 30,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canAttack": false,
  "isScience": true,
  "sciencePowerUpkeep": 0
}
```

<a id="card-nuclearpowerplant"></a>

### 35. 원자력 발전소 (NuclearPowerPlant)

| 항목 | 내용 |
|---|---|
| 이름 | 원자력 발전소 |
| cardId | `NuclearPowerPlant` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 건물 / `Building` |
| 문명 | 과학 문명 (ScienceCivilization) |
| 희귀도 | 레어 (Rare) |
| 사용 비용 | 마나 0 / 기 0 / 전력 5 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 0 / 30 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 (canAttack=false) |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | true |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 3 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 / 유산: 있음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 건물(2026-12-11): Lv.1 HP +1, Lv.2 HP +2, Lv.3 HP +3 (누적 Lv.3 총 HP +6), ATK 증가 없음 |
| Lv.3 결과 | ATK 0 / HP 36 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 생산:전력+3. 유산: 전장 전체에 30의 물리 데미지를 입힌다. |
| 특수효과 문구 원문 | 유산: 전장 전체에 30의 물리 데미지를 입힌다. |
| 효과 요약 | 소유자 턴 시작 전력+3. 유산: 전장 전체에 30의 물리 데미지를 입힌다. 양쪽 소환물/마스터, 기존 방어·봉인·연쇄 규칙 유지. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/NuclearPowerPlant.png` |

**판정 및 구분할 사항**

30 물리 폭발 피해는 damage 필드가 아니라 NuclearPowerPlantRules.DestructionDamage에서 정한다. 건물 강화는 HP만 올리고 생산량·폭발 피해는 올리지 않는다. 봉인 대상은 폭발 피해를 받지 않는다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "NuclearPowerPlant",
  "displayName": "원자력 발전소",
  "definitionType": "Building",
  "rarity": "Rare",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 5
  },
  "effectText": "생산:전력+3. 유산: 전장 전체에 30의 물리 데미지를 입힌다.",
  "specialEffectText": "유산: 전장 전체에 30의 물리 데미지를 입힌다.",
  "damageType": "None",
  "attack": 0,
  "health": 30,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canAttack": false,
  "isScience": true,
  "sciencePowerUpkeep": 0,
  "turnStartResourceGain": {
    "power": 3
  }
}
```

<a id="card-timedbomb"></a>

### 36. 시한폭탄 (TimedBomb)

| 항목 | 내용 |
|---|---|
| 이름 | 시한폭탄 |
| cardId | `TimedBomb` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 마법 / 개별 효과 / `ScriptedSpell` |
| 문명 | 과학 문명 (ScienceCivilization) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 0 / 전력 3 / 골드 0 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 효과 피해 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적, Lv.3 총 +6) |
| Lv.3 결과 | 효과 피해 39 (매 발동/대상 기준, 주문력·방어력 등 미반영) |
| 효과 문구 원문 | 사용 후 세 번째 턴 시작 시 상대방 타일 전체에 33 물리 데미지 |
| 특수효과 문구 원문 | 3턴 후 발동 |
| 효과 요약 | 사용 후 세 번째 턴 시작에 상대 전장 전체에 물리 피해 33을 준다. |
| 개별 효과 ID | `timed_bomb` |
| 피해 마법의 기본 피해 / 속성 | 33 / 물리 (Physical) |
| triggerCount 필드 | 3 (의미는 아래 효과 설명 참조) |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/TimedBomb.png` |

**판정 및 구분할 사항**

사용 후 상대 턴 시작을 1회, 내 턴 시작을 2회, 다시 상대 턴 시작을 3회로 세고 세 번째에 한 번 폭발한다. triggerCount=3은 피해 3회가 아니라 발동 대기 횟수다. 물리 피해이므로 주문력은 적용하지 않는다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "TimedBomb",
  "displayName": "시한폭탄",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "cost": {
    "power": 3
  },
  "effectText": "사용 후 세 번째 턴 시작 시 상대방 타일 전체에 33 물리 데미지",
  "specialEffectText": "3턴 후 발동",
  "damageType": "Physical",
  "damage": 33,
  "effectId": "timed_bomb",
  "triggerCount": 3
}
```

<a id="card-biochemicalbomb"></a>

### 37. 생화학폭탄 (BiochemicalBomb)

| 항목 | 내용 |
|---|---|
| 이름 | 생화학폭탄 |
| cardId | `BiochemicalBomb` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 마법 / 개별 효과 / `ScriptedSpell` |
| 문명 | 과학 문명 (ScienceCivilization) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 0 / 기 0 / 전력 4 / 골드 1 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 효과 피해 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적, Lv.3 총 +6) |
| Lv.3 결과 | 고정 피해 26 (매 발동/대상 기준, 주문력·방어력 미적용; 방전·피해 방지 판정 전) |
| 효과 문구 원문 | 상대방의 선택한 4X2 타일에 다음 4번의 전역 턴 시작마다 20 고정 데미지를 입힌다. |
| 특수효과 문구 원문 | 4턴 지속 |
| 효과 요약 | 상대 전장의 왼쪽 또는 오른쪽 4x2 범위를 고정한다. 다음 전역 턴 시작부터 4회, 범위의 현재 소환물과 마스터에게 고정 피해 20을 준다(2026-12-07, 이전 25). |
| 개별 효과 ID | `biochemical_bomb` |
| 피해 마법의 기본 피해 / 속성 | 20 / 고정 (Fixed) |
| triggerCount 필드 | 4 (의미는 아래 효과 설명 참조) |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/BiochemicalBomb.png` |

**판정 및 구분할 사항**

상대 보드의 0~3열 또는 1~4열, 두 줄 전체를 선택한다. 사용 후 상대 턴 시작→내 턴 시작→상대 턴 시작→내 턴 시작, 총 4회 발동한다. 범위가 고정되므로 나중에 그 범위에 들어온 소환물도 피해 대상이다. 고정 피해이므로 물리·마법 방어력을 무시하고 주문력은 적용하지 않는다. 방전의 받는 피해 3배와 무적·불굴·봉인 판정은 유지한다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "BiochemicalBomb",
  "displayName": "생화학폭탄",
  "definitionType": "ScriptedSpell",
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "cost": {
    "power": 4,
    "gold": 1
  },
  "effectText": "상대방의 선택한 4X2 타일에 다음 4번의 전역 턴 시작마다 20 고정 데미지를 입힌다.",
  "specialEffectText": "4턴 지속",
  "damageType": "Fixed",
  "damage": 20,
  "effectId": "biochemical_bomb",
  "triggerCount": 4
}
```

<a id="card-microreactor"></a>

### 38. 초소형 발전기 (Microreactor)

| 항목 | 내용 |
|---|---|
| 이름 | 초소형 발전기 |
| cardId | `Microreactor` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 마법 / 지속 자원 / `PersistentResourceSpell` |
| 문명 | 과학 문명 (ScienceCivilization) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 0 / 기 0 / 전력 1 / 골드 0 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 1 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 제외 (강화 불가) |
| 강화 가능 여부 | 불가 |
| 레벨별 강화 규칙 | 강화 불가 |
| Lv.3 결과 | 해당 없음 |
| 효과 문구 원문 | 다음 내 3턴 동안 생산:전력+1 |
| 특수효과 문구 원문 | 지속 마법: 다음 3번의 내 턴 시작 후 종료됩니다. |
| 효과 요약 | 다음 3번의 소유자 턴 시작마다 전력 +1. |
| 개별 효과 ID | `Microreactor_Effect` |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 3 |
| 지속 종료 문구 | Expires after next three turns. |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Microreactor.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Microreactor",
  "displayName": "초소형 발전기",
  "definitionType": "PersistentResourceSpell",
  "rarity": "Uncommon",
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "cost": {
    "power": 1
  },
  "effectText": "다음 내 3턴 동안 생산:전력+1",
  "specialEffectText": "지속 마법: 다음 3번의 내 턴 시작 후 종료됩니다.",
  "damageType": "None",
  "effectId": "Microreactor_Effect",
  "turnStartResourceGain": {
    "power": 1
  },
  "ownerTurnStartsRemaining": 3,
  "endConditionText": "Expires after next three turns."
}
```

<a id="card-powerbank"></a>

### 39. 보조배터리 (PowerBank)

| 항목 | 내용 |
|---|---|
| 이름 | 보조배터리 |
| cardId | `PowerBank` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개. 실제 기기 연출 검수는 별도 |
| 종류 / 내부 정의 타입 | 마법 / 개별 효과 / `ScriptedSpell` |
| 문명 | 과학 문명 (ScienceCivilization) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 0 / 전력 0 / 골드 3 |
| 차지 타일 | 없음 / None |
| 기본 ATK / HP | 해당 없음: 마법 카드 |
| 기본 물리 / 마법 방어력 | 해당 없음 |
| 일반 공격 유형 | 일반 공격 없음 |
| 일반 공격 데미지 속성 | 해당 없음: 일반 공격 불가 |
| 일반 공격 가능 여부 | 불가 |
| 이동 가능 여부 | 불가 / 해당 없음 |
| 기본 턴당 공격 횟수 | 해당 없음 |
| 일반 공격 1회당 타격 수 | 해당 없음 |
| 소환한 턴 공격 | 해당 없음: 공격 불가 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | Off |
| 실제 랜덤 보상 대상 | 제외 (강화 불가) |
| 강화 가능 여부 | 불가 |
| 레벨별 강화 규칙 | 강화 불가 |
| Lv.3 결과 | 해당 없음 |
| 효과 문구 원문 | 사용 시 전력 +6 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 사용 즉시 전력 +6. |
| 개별 효과 ID | `power_bank` |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/PowerBank.png` |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "PowerBank",
  "displayName": "보조배터리",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": false,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "cost": {
    "gold": 3
  },
  "effectText": "사용 시 전력 +6",
  "damageType": "None",
  "damage": 0,
  "effectId": "power_bank"
}
```

<a id="card-goldminer"></a>

### 40. 금광 채굴꾼 (GoldMiner)

| 항목 | 내용 |
|---|---|
| 이름 | 금광 채굴꾼 |
| 종족 | 인간 |
| cardId | `GoldMiner` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 중립 (Neutral) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 0 / 전력 0 / 골드 2 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 3 / 15 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 1; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On (includeInDraft 생략: 기본 true) |
| 랜덤 보상 설정값 | On (includeInRewards 생략: 기본 true) |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 9 / HP 21 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 생산:골드+1 |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 소유자 턴 시작에 골드 +1. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/GoldMiner.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "GoldMiner",
  "displayName": "금광 채굴꾼",
  "definitionType": "Unit",
  "races": ["Human"],
  "rarity": "Common",
  "affiliation": "Neutral",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "gold": 2
  },
  "effectText": "생산:골드+1",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 3,
  "health": 15,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "turnStartResourceGain": {
    "gold": 1
  }
}
```

<a id="card-shieldbearer"></a>

### 41. 방패병 (Shieldbearer)

| 항목 | 내용 |
|---|---|
| 이름 | 방패병 |
| 종족 | 인간 |
| cardId | `Shieldbearer` |
| 현재 상태 | 카드 DB 등록 및 기능 구현. 이미지·출시 준비 완료 여부와는 별개 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 중립 (Neutral) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 0 / 전력 0 / 골드 2 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 0 / 40 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 현재 ATK 0으로 공격 불가. ATK 증가 시 일반 유닛 규칙 적용 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 있음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 6 / HP 46 (전투 중 버프·효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 쉴더 |
| 효과 요약 | 쉴더: 바로 뒤 아군이 받는 일반 공격과 단일 대상 마법 피해를 대신 받으며 초과 피해는 원래 대상에게 전달한다. 관통으로 뒤 아군에게 발생하는 추가 피해도 정상적인 쉴더 판정을 거친다. ATK 0이므로 현재 일반 공격과 반격은 할 수 없다. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Shieldbearer.png` (파일 존재만 확인; 완성·연출 검수 판정 아님) |

**판정 및 구분할 사항**

ATK=0이어서 현재 일반 공격·반격은 불가능하지만 이동 가능 유닛이다. 후열에 대한 관통 추가 피해도 쉴더가 대신 받으며, 매 피해마다 쉴더 방어력→남은 HP 초과분→보호 대상 방어력 순으로 처리한다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "Shieldbearer",
  "displayName": "방패병",
  "definitionType": "Unit",
  "races": [
    "Human"
  ],
  "rarity": "Common",
  "affiliation": "Neutral",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "gold": 2
  },
  "specialEffectText": "쉴더",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 0,
  "health": 40,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasShielder": true
}
```


<a id="card-nuclear"></a>
### 43. 뉴클리어 (Nuclear)

| 항목 | 설정 |
|---|---|
| 종류 / 희귀도 / 문명 | ScriptedSpell / Legendary / ScienceCivilization |
| 비용 / 차지 타일 | 전력 15 / None |
| 효과 | (사용 즉시) 상대방 전장 전체에 고정 데미지 100을 입힌다. 사용 당시 상대 전장에 있는 유닛(마스터 포함)에 영구 낙진 +1중첩. 양쪽 턴 시작마다 중첩당 고정 피해 10. |
| 즉시 피해 대상·판정 | 적 마스터·유닛·건물. 광역 고정 피해이므로 방어력·주문력·쉴더 미적용; 무적·불굴·봉인·방전 및 사망 연쇄는 기존 피해 규칙 적용 |
| 낙진 | 사용 당시 상대 전장에 있는 유닛(마스터 포함)에 영구 부여. 건물은 중첩 부여와 낙진 피해에서 제외. 양쪽 턴 시작마다 중첩당 고정 피해 10. 망각으로 제거 불가, 고독으로 가져와도 유지 |
| 강화 | 가능. 즉시 효과수치 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적); Lv.0 100 / Lv.1 101 / Lv.2 103 / Lv.3 106. 낙진 중첩·중첩당 피해는 불변 |
| 덱 빌딩 / 랜덤 보상 | 모두 포함 (On / On), 첫 레전더리 선택 및 기존 보상 확률 적용 |
| 능력치 / 종족 | 마법이므로 해당 없음 |
| 이미지 | 사용자 제작 `Assets/Project333/Resources/Project333/CardArtwork/Nuclear.png`, 원래 PNG/메타데이터 보존 |

카드 자산: `Assets/Project333/ScriptableObjects/StarterTen/Cards/Nuclear.asset`, `StarterTenCardCatalog`에 등록. 카드 이미지·출현 설정만 변경하며 즉시 피해·강화·영구 낙진 규칙은 유지한다.

세부 판정·전투 상태 보존: [뉴클리어와 낙진](nuclear_fallout.md).

원본 JSON:

```json
{
  "id": "Nuclear",
  "displayName": "뉴클리어",
  "definitionType": "ScriptedSpell",
  "rarity": "Legendary",
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": true,
  "cost": {
    "power": 15
  },
  "effectId": "nuclear",
  "damage": 100,
  "effectText": "(사용 즉시) 상대방 전장 전체에 고정 데미지 100을 입힌다. 사용 당시 상대 전장에 있는 유닛(마스터 포함)에 영구 낙진 +1중첩. 양쪽 턴 시작마다 중첩당 고정 피해 10.",
  "specialEffectText": "낙진: 양쪽 턴 시작마다 중첩당 고정 피해 10을 받는다.",
  "damageType": "Fixed"
}
```


<a id="card-magicamplificationcircle"></a>
### 44. 마법 증폭진 (MagicAmplificationCircle)

| 항목 | 설정 |
|---|---|
| 종류 / 문명 / 희귀도 | 건물 Building / Fantasy / Common (2026-11-22 마법→건물 전환, 이름·CardId·에셋 GUID 유지) |
| 비용 / 차지 타일 | 마나 2 / 1x1 |
| 능력치 | ATK 0 / HP 10 / 물리 방어력 0 / 마법 방어력 0, 일반 공격 불가, 이동 불가 |
| 특수효과 | 주문력+10 (`spellPower: 10`, `specialEffectText: "주문력+10"`). 활성 상태인 동안 소유자의 모든 마법 피해에 +10, 여러 개면 합산. 방전·망각·봉인 시 기여 0 |
| 강화 | 가능, HP Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적, Lv.3 HP 16), ATK 증가 없음 |
| 덱 빌딩 / 랜덤 보상 | On / On |
| 보드 그림 | 전용 보드 스프라이트 없음 → 카드 아트로 대체 표시 |
| 이미지 | `Assets/Project333/Resources/Project333/CardArtwork/MagicAmplificationCircle.png` |

[상세 판정과 이력](magic_amplification_circle.md).

원본 JSON:

```json
{
  "id": "MagicAmplificationCircle",
  "displayName": "마법 증폭진",
  "definitionType": "Building",
  "rarity": "Common",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "includeInDraft": true,
  "includeInRewards": true,
  "cost": {
    "mana": 2
  },
  "specialEffectText": "주문력+10",
  "spellPower": 10,
  "damageType": "None",
  "attack": 0,
  "health": 10,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canAttack": false
}
```

<a id="card-earthquake"></a>
### 45. 지진 (Earthquake)

| 항목 | 설정 |
|---|---|
| 종류 / 희귀도 / 문명 | ScriptedSpell / Uncommon / Neutral |
| 비용 / 차지 타일 | 골드 3 / None |
| 효과 문구 원문 | 상대 전장 전체에 물리 데미지 10을 입힌다. 건물에는 3배의 데미지를 입힌다. |
| 효과·대상 | 대상 지정 없이 즉시 상대 전장의 현재 유닛·건물·마스터에게 각 1회 물리 피해. 아군은 직접 피해 제외; 빈 적 타일에도 균열 연출 표시 |
| 피해 판정 | 유닛·마스터 10+강화 보너스(Lv.1/2/3 누적 +1/+3/+6). 건물은 3×(10+강화 보너스)를 물리 방어 전에 계산. 주문력·쉴더·은신 회피·비행 감산 미적용; 봉인·무적·불굴·방전·사망 연쇄는 기존 규칙 적용 |
| 강화 | 가능. 기본 물리 피해 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적). 골드 비용과 건물 3배 계수는 불변 |
| Lv.0 / Lv.1 / Lv.2 / Lv.3 | 유닛·마스터 10/11/13/16, 건물 30/33/39/48(방어·상태 적용 전) |
| 사용 / 지속 | 내 행동 턴에 성공한 사용에서 비용·정확한 손패 카드 1장을 소비하고 버림패로 이동. 지속 효과 생성 없음 |
| 덱 빌딩 / 랜덤 보상 | On / On, 기존 언커먼 제시·보상 규칙 적용 |
| 능력치 / 종족 | 마법이므로 해당 없음 |
| 이미지 | 사용자 제작 `Assets/Project333/Resources/Project333/CardArtwork/Earthquake.png` 및 `.meta` 보존 |
| 카드 자산 | `Assets/Project333/ScriptableObjects/StarterTen/Cards/Earthquake.asset`, `StarterTenCardCatalog` 등록 |
| 보드 연출·음원 | 적 10타일 균열, 1.15초 연출·0.85초 작은 화면 흔들림, 조용한 1.08초 rumble/gain 0.30. [편집·제작 자료](earthquake_presentation.md) |

Lv.3에서 물리 방어 4인 건물은 방어 후 44 피해를 받는다. 건물 계수를 방어 적용 후에 곱하지 않는다. 지진의 모든 피해를 먼저 적용하고 사망 제거·연쇄 폭발·마스터 결과를 처리한다.

원본 JSON:

```json
{
    "id":  "Earthquake",
    "displayName":  "지진",
    "definitionType":  "ScriptedSpell",
    "rarity":  "Uncommon",
    "affiliation":  "Neutral",
    "chargeTileFootprint":  "None",
    "cost":  {
                 "gold":  3
             },
    "effectText":  "상대 전장 전체에 물리 데미지 10을 입힌다. 건물에는 3배의 데미지를 입힌다.",
    "specialEffectText":  "",
    "includeInDraft":  true,
    "includeInRewards":  true,
    "effectId":  "earthquake",
    "damage":  10,
    "damageType":  "Physical"
}
```


<a id="card-meteor"></a>
### 46. 메테오 (Meteor)

| 항목 | 설정 |
|---|---|
| 종류 / 희귀도 / 문명 | ScriptedSpell / Unique / Fantasy; 2026-09-30 사용자 판타지 소속 및 후속 유니크 변경 확정 |
| 비용 / 차지 타일 | 마나 7 / None; 부족한 마나는 기존 골드 1:1 대체 규칙 적용 |
| 효과 문구 원문 | 상대 전장 전체에 마법 데미지 40을 입힌다. |
| 효과·대상 | 대상 지정 없이 즉시 상대 전장의 현재 유닛·건물·마스터에게 각 1회 마법 피해. 아군 직접 피해 제외, 지속 효과 없음 |
| 피해 판정 | 40+강화 보너스(Lv.1/2/3 누적 +1/+3/+6)에 현재 아군 주문력을 대상마다 한 번 더한 뒤 마법 방어·보호 적용. 건물 배수·쉴더 대리피격·은신 회피·비행 감산 없음. 봉인·무적·불굴·방전·부활·사망 연쇄는 기존 규칙 적용 |
| 강화 | 가능. 기본 마법 피해 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적). 마나 비용 고정 |
| Lv.0 / Lv.1 / Lv.2 / Lv.3 | 기본 피해 40/41/43/46; 주문력·방어·보호 적용 전 |
| 사용 / 처리 순서 | 내 행동 턴에 성공한 사용에서 비용·정확한 손패 카드 1장을 소비하고 버림패로 이동. 모든 직접 피해 패킷 적용 후 사망 제거·부활·연쇄 폭발·마스터 결과 처리 |
| 덱 빌딩 / 랜덤 보상 | On / On, 기존 유니크 제시·보상 규칙 적용 |
| 능력치 / 종족 | 마법이므로 해당 없음 |
| 이미지 | 사용자 제작 `Assets/Project333/Resources/Project333/CardArtwork/Meteor.png` 바이트 보존; 기존에 없던 metadata는 네이티브 Unity API 생성 |
| 카드 자산 | `Assets/Project333/ScriptableObjects/StarterTen/Cards/Meteor.asset`, `StarterTenCardCatalog` 등록 |
| 보드 연출·음원 | 적 전장 중심으로 거대 운석 하강 0.65초→폭발/tail 1.15초, 전체 1.80초. Incoming 0.65초/Impact 1초 quiet WAV 각각 gain 0.30. [편집·제작 자료](meteor_presentation.md) |

Lv.3과 주문력 20일 때 각 대상의 incoming 피해는 66이다. 마법 방어 4라면 다른 보호 적용 전 62이며 건물도 같은 계산을 사용한다. 화면 연출은 서버/공유 판정을 재계산하지 않는다.

원본 JSON:

```json
{
    "id":  "Meteor",
    "displayName":  "메테오",
    "definitionType":  "ScriptedSpell",
    "rarity":  "Unique",
    "affiliation":  "Fantasy",
    "chargeTileFootprint":  "None",
    "cost":  {
                 "mana":  7
             },
    "effectText":  "상대 전장 전체에 마법 데미지 40을 입힌다.",
    "specialEffectText":  "",
    "includeInDraft":  true,
    "includeInRewards":  true,
    "effectId":  "meteor",
    "damage":  40,
    "damageType":  "Magic"
}
```

<a id="card-orcberserker"></a>
### 47. 오크 광전사 (OrcBerserker)

| 항목 | 내용 |
|---|---|
| 이름 | 오크 광전사 |
| 종족 | 오크 |
| cardId | `OrcBerserker` |
| 현재 상태 | 사용자 규칙 확정 및 JSON/네이티브 카드 등록. 실행 검증·실제 기기 검수는 별도 결과로 기록 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 언커먼 (Uncommon) |
| 사용 비용 | 마나 5 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 30 / 50 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 있음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 36 / HP 56 (버서커 등 전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 버서커 |
| 효과 요약 | 별도 카드 효과 없음. 버서커로 잃은 HP 1당 현재 ATK +1; 회복하면 감소하고 방전·망각·봉인 중에는 억제 |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/OrcBerserker.png` |
| 카드 자산 | `Assets/Project333/ScriptableObjects/StarterTen/Cards/OrcBerserker.asset`, `StarterTenCardCatalog` 등록 |
| 보드 Animator | 기존 `Assets/Unit/Orc/OrcWarrior.controller` 공유. 기존 오크 전사 애니메이션은 수정하지 않음 |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
    "id":  "OrcBerserker",
    "displayName":  "오크 광전사",
    "definitionType":  "Unit",
    "races":  [
                  "Orc"
              ],
    "rarity":  "Uncommon",
    "includeInDraft":  true,
    "includeInRewards":  true,
    "affiliation":  "Fantasy",
    "chargeTileFootprint":  "OneByOne",
    "cost":  {
                 "mana":  5
             },
    "effectText":  "",
    "specialEffectText":  "버서커",
    "attackType":  "Melee",
    "damageType":  "Physical",
    "attack":  30,
    "health":  50,
    "physicalDefense":  0,
    "magicDefense":  0,
    "canMove":  true,
    "hasBerserker":  true
}
```

Lv.3에서 최대 HP 56, 현재 HP 36이라면 손실 HP 20으로 버서커 적용 ATK는 56이다. 회복하거나 효과가 억제되면 공용 버서커 규칙으로 다시 계산하며 공격력을 영구 누적하지 않는다.

| 강화 레벨 | 기본 ATK | 기본 HP |
|---|---:|---:|
| 0 | 30 | 50 |
| 1 | 31 | 51 |
| 2 | 33 | 53 |
| 3 | 36 | 56 |

<a id="card-orcchieftain"></a>
### 48. 오크 족장 (OrcChieftain)

| 항목 | 내용 |
|---|---|
| 이름 | 오크 족장 |
| 종족 | 오크 |
| cardId | `OrcChieftain` |
| 현재 상태 | 사용자 규칙과 JSON/네이티브 카드 등록 확인. 실행 검증·실제 기기 검수는 별도 결과로 기록 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 레어 (Rare) |
| 사용 비용 | 마나 7 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 50 / 70 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 근거리 (Melee) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | 기본 ATK 56 / HP 76. 자기 오라 1개 적용 시 66 / 86, 다른 전투 효과 미반영 |
| 효과 문구 원문 | 내 전장의 현재·이후 오크 유닛(자신 포함)에게 공격력 +10, 최대·현재 체력 +10. 이 오크 족장이 전장을 떠나면 해당 버프가 사라집니다. 중첩 가능. |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 내 전장의 현재·이후 오크 유닛과 자신에게 족장별 ATK/최대·현재 HP +10. 여러 족장 중첩, 해당 족장 퇴장 때 각 −10, HP≤0 연쇄 사망 가능 |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지·보드 연결 | 현재 사용자 CardArtwork/OrcChieftain.png를 CardArtworkLibrary가 우선 사용한다. 전용 PNG가 없을 때만 기존 CardArtwork/OrcWarrior.png alias를 사용한다. 네이티브 카드의 보드 Animator는 전용 Assets/Unit/OrcChieftain/OrcChieftain.controller에 연결되어 있다. 오크 광전사의 OrcWarrior.controller 공유와 구분한다 |
| 네이티브 카드 경로 | Assets/Project333/ScriptableObjects/StarterTen/Cards/OrcChieftain.asset. StarterTenCardCatalog에 1회 등록 |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
    "id":  "OrcChieftain",
    "displayName":  "오크 족장",
    "definitionType":  "Unit",
    "races":  [
                  "Orc"
              ],
    "rarity":  "Rare",
    "includeInDraft":  true,
    "includeInRewards":  true,
    "affiliation":  "Fantasy",
    "chargeTileFootprint":  "OneByOne",
    "cost":  {
                 "mana":  7
             },
    "effectText":  "내 전장의 현재·이후 오크 유닛(자신 포함)에게 공격력 +10, 최대·현재 체력 +10. 이 오크 족장이 전장을 떠나면 해당 버프가 사라집니다. 중첩 가능.",
    "specialEffectText":  "",
    "attackType":  "Melee",
    "damageType":  "Physical",
    "attack":  50,
    "health":  70,
    "physicalDefense":  0,
    "magicDefense":  0,
    "canMove":  true
}
```

오라는 카드/강화 기본 능력치와 분리한다. Lv.3 기본 56/76에 자기 오라 1개를 더하면 66/86이다. 한 source의 HP 기여를 제거할 때 최대 HP와 현재 HP를 각각 10씩 내리므로, 예를 들어 오라 적용 중 현재 HP 8인 수신자는 해당 source 퇴장 시 HP −2가 되어 기존 사망 처리 대상으로 이어진다.

방전·망각·봉인 중인 족장은 오라를 내보내지 않는다. 수신자 방전은 기존 버프 수신과 동일하고, 수신자 봉인은 새 오라 부여를 막는다. 수신자 망각 적용은 기존 ATK/최대 HP baseline reset와 현재 HP clamp를 그대로 사용하며 오라 source별 통상 현재 HP −10 제거와 구분한다. 지워진 기존 source는 tombstone으로 기억해 즉시 다시 부여하지 않고, 새 족장 source는 망각 이후에도 일반 버프로 부여할 수 있다. 이미 지워진 source가 나중에 퇴장해도 이 기여를 중복 차감하지 않는다.

봉인된 수신자는 새 source 버프를 받지 않는다. 이미 받은 기여는 해당 source가 유효한 동안 유지하지만 source 파괴·퇴장·효과 억제 시에는 봉인 중이라도 그 기여의 ATK/최대·현재 HP 10을 즉시 회수한다. 봉인 해제 후에는 현재 유효한 source 중 아직 받지 않은 기여를 정상 적용하며 망각의 기존 source tombstone 규칙도 유지한다. 족장 자신이 봉인되면 자신의 source 기여를 전부 회수하고, 다른 유효한 족장에서 이미 받은 기여는 유지한다.

| 강화 레벨 | 기본 ATK | 기본 HP | 자기오라 ATK | 자기오라 HP |
|---|---:|---:|---:|---:|
| 0 | 50 | 70 | 60 | 80 |
| 1 | 51 | 71 | 61 | 81 |
| 2 | 53 | 73 | 63 | 83 |
| 3 | 56 | 76 | 66 | 86 |

<a id="card-skeletonarcher"></a>

### 49. 스켈레톤아처 (SkeletonArcher)

| 항목 | 내용 |
|---|---|
| 이름 | 스켈레톤아처 |
| 종족 | 언데드 |
| cardId | `SkeletonArcher` |
| 현재 상태 | 사용자 규칙과 JSON/네이티브 카드 등록 확인. 실행 검증·실제 기기 검수는 별도 결과로 기록 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 1 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 10 / 3 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 원거리 (Ranged) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 불가: 기본 소환 후 공격 제한 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 없음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 없음 / 유산: 없음 / 소생: 있음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 16 / HP 9 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | (없음) |
| 특수효과 문구 원문 | 소생 |
| 효과 요약 | 소생: 전투 중 1번, 사망하거나 파괴되면 같은 타일에서 HP 1로 부활한다(버프·상태이상 초기화, 그 턴 공격 불가, 사망 시 효과는 발동). 2026-11-22 유산 드로우를 소생으로 교체. |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지·보드 연결 | 전용 SkeletonArcher.png가 있으면 우선 사용하고, 없으면 CardArtworkLibrary에서 기존 CardArtwork/Skeleton.png alias를 사용한다. 기존 Assets/Unit/Skeleton/Idle.png Idle_0 및 Skeleton.controller 공유; 새 그림·애니메이션·음원 없음 |
| 네이티브 카드 경로 | Assets/Project333/ScriptableObjects/StarterTen/Cards/SkeletonArcher.asset. StarterTenCardCatalog에 1회 등록 |

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
  "id": "SkeletonArcher",
  "displayName": "스켈레톤아처",
  "definitionType": "Unit",
  "races": [
    "Undead"
  ],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 1
  },
  "effectText": "",
  "specialEffectText": "소생",
  "attackType": "Ranged",
  "damageType": "Physical",
  "attack": 10,
  "health": 3,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

원거리 공격은 기존 대상 지정·피해·반격 규칙을 적용하며, 별도 관통·주문력·소환 효과를 추가하지 않는다. 강화는 공격력과 HP만 증가하고 마나 비용·방어력·언데드 종족·기본 특수효과 없음은 유지한다.

| 강화 레벨 | ATK | HP |
|---|---:|---:|
| 0 | 10 | 3 |
| 1 | 11 | 4 |
| 2 | 13 | 6 |
| 3 | 16 | 9 |

<a id="card-elf-elder"></a>

### 50. 엘프 장로 (ElfElder)

| 항목 | 내용 |
|---|---|
| 이름 | 엘프 장로 |
| 종족 | 엘프 |
| cardId | `ElfElder` |
| 현재 상태 | 사용자 규칙과 JSON/네이티브 카드 등록 확인. 실행 검증·실제 기기 검수는 별도 결과로 기록 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 | 판타지 (Fantasy) |
| 희귀도 | 레어 (Rare) |
| 사용 비용 | 마나 5 / 기 0 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 30 / 25 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 | 원거리 (Ranged) |
| 일반 공격 데미지 속성 | 물리 (Physical) |
| 일반 공격 가능 여부 | 가능. 턴·상태 등 일반 조건을 충족해야 함 |
| 이동 가능 여부 | 가능 |
| 기본 턴당 공격 횟수 | 1회 (공격 가능한 상태 기준) |
| 일반 공격 1회당 타격 수 | 1회 |
| 소환한 턴 공격 | 가능: 활성 속공이 소환 후 공격 제한을 해제하며 ATK·상태·공격 횟수·대상 조건은 유지 |
| 전력 소모 | 0 (0이면 없음) |
| isScience 플래그 | false (생략 기본값 포함; 문명 이름과 구분) |
| 기본 내 턴 시작 자원 생산 필드 | 마나 0 / 기 0 / 전력 0 / 골드 0; 개별 스크립트 효과는 아래 설명 참조 |
| 초기 특수효과 플래그 | 속공: 있음 / 복제: 없음 / 버서커: 없음 / 불굴: 없음 / 쉴더: 없음 / 흡혈: 없음 / 은신: 없음 / 비행: 없음 / 관통: 있음 |
| 초기 주문력 | 0 |
| 소환 직후 봉인 횟수 | 0 (마왕 사망 후 봉인은 별도 처리) |
| 초기 무적 설정 | None / 횟수 0 |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | On |
| 실제 랜덤 보상 대상 | 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 결과 | ATK 36 / HP 31 (전투 중 추가 효과 미반영) |
| 효과 문구 원문 | 없음 / 빈 문자열 |
| 특수효과 문구 원문 | 관통<br>속공 (JSON 줄바꿈으로 구분) |
| 효과 요약 | 카드 효과 없음. 관통과 속공의 기존 규칙을 적용 |
| 개별 효과 ID | 없음 (cardId 기반 코드 처리 여부는 아래 설명 참조) |
| 피해 마법의 기본 피해 / 속성 | 해당 없음. 유닛·건물 효과의 피해는 효과 설명 참조 |
| triggerCount 필드 | 미지정 / 해당 없음 |
| ownerTurnStartsRemaining 필드 | 미지정 / 해당 없음 |
| 지속 종료 문구 | 미지정. 개별 효과는 효과 설명의 종료 조건 참조 |
| 카드 이미지·보드 연결 | 현재 전용 CardArtwork/ElfElder.png와 Assets/Unit/ElfElder/Idle.png·ElfElder.controller를 사용한다. 사용자가 교체한 그림·애니메이션 및 GUID는 보존한다. 전용 카드 그림이 없을 때만 ElfLongbowScout.png를 대체 사용한다. |
| 네이티브 카드 경로 | Assets/Project333/ScriptableObjects/StarterTen/Cards/ElfElder.asset. StarterTenCardCatalog에 1회 등록 |

**판정 및 구분할 사항**

전열 공격 시 같은 열 후열, 후열 공격 시 같은 열 전열에 동일 타격 ATK·물리 속성으로 관통 피해를 준다. 관통 추가 피해로 별도 반격은 발생하지 않고 쉴더 피해 전환은 적용한다.

**원본 카드 데이터: 설정된 모든 필드**

아래 JSON은 작성 시점의 해당 카드 레코드 전체다. 생략 필드는 공통 기본값을 따르며, 문구만 고쳐도 전투 코드의 상수가 자동 변경되는 것은 아니다.

```json
{
    "id":  "ElfElder",
    "displayName":  "엘프 장로",
    "definitionType":  "Unit",
    "races":  [
                  "Elf"
              ],
    "rarity":  "Rare",
    "includeInDraft":  true,
    "includeInRewards":  true,
    "affiliation":  "Fantasy",
    "chargeTileFootprint":  "OneByOne",
    "cost":  {
                 "mana":  5
             },
    "effectText":  "",
    "specialEffectText":  "관통\n속공",
    "attackType":  "Ranged",
    "damageType":  "Physical",
    "attack":  30,
    "health":  25,
    "physicalDefense":  0,
    "magicDefense":  0,
    "canMove":  true,
    "hasPiercing":  true,
    "hasRush":  true
}
```

CardId는 사용자 변경(2026-10-09)에 따라 공백 없는 `ElfElder`로 통일한다. 데이터·서버·리소스·네이티브 자산은 같은 ID를 사용한다. 기존 DB 저장 ID는 마이그레이션 0024로 변환한다. 속공은 소환한 턴의 공격 제한만 없애며 공격 횟수를 늘리지 않는다. 관통·방전·망각·봉인·쉴더 및 원거리 반격 여부는 기존 공용 판정을 적용한다.

강화는 ATK와 HP만 증가한다. 마나 비용·방어력·엘프 종족·관통·속공은 강화로 변하지 않는다.

| 강화 레벨 | ATK | HP |
|---|---:|---:|
| 0 | 30 | 25 |
| 1 | 31 | 26 |
| 2 | 33 | 28 |
| 3 | 36 | 31 |

<a id="card-gaebangchief"></a>
### 51. 개방 방주 (GaebangChief)

| 항목 | 내용 |
|---|---|
| 이름 | 개방 방주 |
| 종족 | 인간 (Human) |
| cardId | `GaebangChief` |
| 현재 상태 | 사용자 카드·효과·강화 규칙 확정. 실행 검증과 실제 기기 검수 결과는 별도로 기록 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 / 희귀도 | 무림 (Murim) / 유니크 (Unique) |
| 사용 비용 | 마나 0 / 기 7 / 전력 0 / 골드 0 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 10 / 60 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 / 데미지 속성 | 근거리 (Melee) / 물리 (Physical) |
| 일반 공격 가능 여부 / 이동 가능 여부 | 가능 / 가능. 턴·상태·대상 등 일반 조건을 적용 |
| 기본 턴당 공격 횟수 / 일반 공격 1회당 타격 수 | 1회 / 1회 |
| 소환한 턴 공격 | 불가. 기본 속공 없음 |
| 전력 소모 / isScience | 0 / false |
| 기본 내 턴 시작 자원 생산 | 마나 0 / 기 0 / 전력 0 / 골드 0 |
| 초기 특수효과 플래그 | 속공·복제·버서커·불굴·쉴더·흡혈·은신·비행·관통 모두 없음 |
| 초기 주문력 / 소환 직후 봉인 / 무적 | 0 / 0 / None |
| 덱 빌딩 / 랜덤 보상 설정 / 실제 랜덤 보상 | On / On / 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 카드 표시 수치 | 기본 ATK 16 / HP 66. 현재 골드에 따른 전투 ATK는 별도 계산 |
| 효과 문구 원문 | 현재 소유한 골드 1당 공격력 +10. 골드가 변하면 즉시 반영되며 골드를 소모하지 않습니다. |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 살아 있고 효과가 활성화된 동안 현재 소유자의 전투 골드 ×10을 현재 ATK에 더함. 골드 미소모 |
| 개별 효과 ID | 없음. CardId 기반 동적 ATK 규칙이며 고유 특수효과 플래그를 추가하지 않음 |
| 카드 이미지 | `Assets/Project333/Resources/Project333/CardArtwork/GaebangChief.png`. 사용자 제공 원본 전체를 그대로 복사하며 기존 카드 그림은 보존 |
| 네이티브 카드 경로 | `Assets/Project333/ScriptableObjects/StarterTen/Cards/GaebangChief.asset`; StarterTenCardCatalog에 1회 등록 |
| 보드 Animator | `Assets/Unit/GaebangChief/GaebangChief.controller`. Idle·Attack·Run·Death 각 8컷 제작, 컷마다 512×512px와 하단 약 16px 접지 여백. 여섯 상태 연결은 제작·임포트 기록에서 확인 |
| 공격음 | `Project333/Units/GaebangChief/Audio/CoinPunch`. 잔잔한 주먹 바람·은은한 금화 소리 0.44초, mono PCM16/44.1kHz, 초기 gain 0.55. 피해 소리는 기존 공통 UnitHit 사용 |

**판정 및 구분할 사항**

현재 전투 ATK는 저장된 `BaseAttack`과 현재 소유자의 전투 골드 ×10 보너스를 구분해 계산한다. 카드·강화 화면에는 골드 보너스를 넣지 않는다. Lv.0은 기본 10/60, Lv.3은 기본 16/66이며 골드 3을 보유한 활성 유닛의 전투 ATK는 각각 40과 46이다. 계정 Resource Gold는 이 효과의 자원이 아니다.

골드 획득·소비·비용 지불 직후 현재 잔액을 즉시 읽으며 효과 자체는 골드를 소모하지 않는다. 기 등 부족한 비용을 골드로 대신 지불하면 실제 지불을 끝낸 뒤 남은 골드로 보너스를 계산한다. 고독으로 소유자가 바뀌면 새 현재 소유자의 골드를 즉시 사용하며 이전 소유자의 골드 보너스를 저장·이전하지 않는다.

사망·방전·망각·봉인 중에는 이 동적 골드 보너스가 0이다. 인간 종족은 유지한다. 일반 공격과 적법한 근접 반격의 ATK에 같은 계산을 사용하며, 기존 공격 행동에서 ATK를 확정하는 시점과 피해·반격·쉴더 규칙은 유지한다. 전투 뷰·재접속은 기본 ATK와 표시용 현재 ATK를 구분하여 보너스를 중복 저장하거나 재적용하지 않는다.

**원본 카드 데이터: 설정된 모든 필드**

```json
    {
      "id": "GaebangChief",
      "displayName": "개방 방주",
      "definitionType": "Unit",
      "rarity": "Unique",
      "affiliation": "Murim",
      "chargeTileFootprint": "OneByOne",
      "cost": { "qi": 7 },
      "effectText": "현재 소유한 골드 1당 공격력 +10. 골드가 변하면 즉시 반영되며 골드를 소모하지 않습니다.",
      "specialEffectText": "",
      "includeInDraft": true,
      "includeInRewards": true,
      "attackType": "Melee",
      "damageType": "Physical",
      "attack": 10,
      "health": 60,
      "physicalDefense": 0,
      "magicDefense": 0,
      "canMove": true,
      "races": ["Human"],
      "isScience": false,
      "sciencePowerUpkeep": 0
    }
```

| 강화 레벨 | 기본 ATK | 기본 HP | 골드 3 보유 시 전투 ATK |
|---|---:|---:|---:|
| 0 | 10 | 60 | 40 |
| 1 | 11 | 61 | 41 |
| 2 | 13 | 63 | 43 |
| 3 | 16 | 66 | 46 |

강화로 기 비용·방어·이동·인간 종족·골드당 ATK +10 계수는 바뀌지 않는다.

<a id="card-manacannon"></a>
### 52. 마나 대포 (ManaCannon)

| 항목 | 내용 |
|---|---|
| 이름 | 마나 대포 |
| 종족 | 없음 / `races: []` |
| cardId | `ManaCannon` |
| 현재 상태 | 사용자 카드·효과·강화 규칙 확정. 네이티브 등록과 실행·기기 검증 결과는 각각 구분 |
| 종류 / 내부 정의 타입 | 유닛 / `Unit` |
| 문명 / 희귀도 | 판타지 (Fantasy) / 언커먼 (Uncommon) |
| 사용 비용 | 마나 2 / 기 0 / 전력 0 / 골드 0 |
| 공격 행동 비용 | 적법한 일반 공격 1회마다 마나 1. 부족한 마나 1은 골드 1로 대체 |
| 차지 타일 | 1×1 / OneByOne |
| 기본 ATK / HP | 40 / 10 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 / 데미지 속성 | 원거리 (Ranged) / 마법 (Magic) |
| 일반 공격 가능 여부 / 이동 가능 여부 | 가능 / 가능. 턴·상태·대상·공격 비용 조건을 모두 적용 |
| 기본 턴당 공격 횟수 / 일반 공격 1회당 타격 수 | 1회 / 1회 |
| 소환한 턴 공격 | 불가. 기본 속공 없음 |
| 전력 소모 / isScience | 0 / false |
| 기본 내 턴 시작 자원 생산 | 마나 0 / 기 0 / 전력 0 / 골드 0 |
| 초기 특수효과 플래그 | 속공·복제·버서커·불굴·쉴더·흡혈·은신·비행·관통 모두 없음 |
| 초기 주문력 / 소환 직후 봉인 / 무적 | 0 / 0 / None |
| 덱 빌딩 / 랜덤 보상 설정 / 실제 랜덤 보상 | On / On / 포함 |
| 강화 가능 여부 | 가능 / 최대 Lv.3 |
| 레벨별 강화 규칙 | 표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) |
| Lv.3 카드 표시 수치 | 기본 ATK 46 / HP 16 |
| 효과 문구 원문 | 공격할 때마다 마나 1 소모. 부족한 마나는 골드로 대신 지불할 수 있습니다. |
| 특수효과 문구 원문 | 없음 / 빈 문자열 |
| 효과 요약 | 현재 소유자의 자원에서 공격 행동당 한 번 지불. 검증 실패 시 미차감, 망각 중에는 비용 효과 억제 |
| 개별 효과 ID | 없음. CardId 기반 공격 비용 규칙이며 고유 특수효과 플래그를 추가하지 않음 |
| 카드 이미지 경로 | `Assets/Project333/Resources/Project333/CardArtwork/ManaCannon.png` |
| 네이티브 카드 경로 | `Assets/Project333/ScriptableObjects/StarterTen/Cards/ManaCannon.asset`. 카탈로그 등록 확인. 트랩-리턴·트랩-미러 필드를 포함한 현재 카탈로그 54종. 실행 검증 결과는 별도 기록 |
| 보드 Animator 경로 | `Assets/Unit/ManaCannon/ManaCannon.controller`. PNG → 클립 → 컨트롤러 → 카드의 기존 연결을 사용하며 실제 분할·모션·임포트 결과는 별도 제작 기록에서 확인 |
| 공격·마나 폭발음 | `Project333/Units/ManaCannon/Audio/ManaShot`(0.400초)·`Project333/Units/ManaCannon/Audio/ManaExplosion`(0.350초). 발사 0.300초/Attack 10fps frame 3에 맞춘 quiet mono PCM16/44.1kHz, 제안 gain 0.45/0.40. 기존 공통 UnitHit는 유지 |

**판정 및 구분할 사항**

소환 비용 마나 2와 공격 행동 비용 마나 1은 별개다. 일반 공격의 턴·공격자·남은 공격 횟수·상태·선언 대상·환술 후 확정 대상 검증을 모두 마친 뒤 현재 소유자의 자원에서 공격 행동당 한 번 차감한다. 마나를 우선 사용하며 마나가 없으면 골드 1로 대신 지불한다. 마나·골드 모두 부족하거나 공격이 유효하지 않으면 자원과 남은 공격 횟수를 소비하지 않는다.

환술 대상 변경·쉴더 피해 이전·피해 대상 수는 이미 지불한 공격 비용을 다시 부과하지 않는다. 보호·무적·방어로 실제 피해가 0이 되더라도 유효한 공격 행동은 비용을 지불한다. 별도로 공격을 한 번 더 선언하면 그 행동의 비용은 다시 확인한다. 기본 원거리 유닛이므로 일반 반격은 하지 않는다.

망각은 이 카드의 공격 비용 효과를 억제한다. 나머지 일반 공격 가능 조건을 만족한다면 마나·골드 지불 없이 공격할 수 있으며 원거리·마법·이동·강화 기준 수치와 종족 없음은 유지한다. 방전·봉인·소환 턴 공격 제한은 기존 규칙을 따른다. 고독으로 이전되면 새 현재 소유자의 자원을 사용한다. 카드 공격 비용은 계정 Resource Gold가 아닌 전투 자원이다.

원거리 마법 피해는 기존 현재 주문력·마법 방어·쉴더·보호 규칙을 적용한다. 새 폭발 VFX와 효과음은 공격 피해·지불·타겟 판정에 영향을 주지 않는다. 망각·고독·재접속·AI 등 실행 검증 완료 여부는 실제 실행 기록에서 따로 확인한다.

**원본 카드 데이터: 설정된 모든 필드**

```json
    {
      "id": "ManaCannon",
      "displayName": "마나 대포",
      "definitionType": "Unit",
      "races": [],
      "rarity": "Uncommon",
      "affiliation": "Fantasy",
      "includeInDraft": true,
      "includeInRewards": true,
      "chargeTileFootprint": "OneByOne",
      "cost": { "mana": 2 },
      "effectText": "공격할 때마다 마나 1 소모. 부족한 마나는 골드로 대신 지불할 수 있습니다.",
      "specialEffectText": "",
      "attackType": "Ranged",
      "damageType": "Magic",
      "attack": 40,
      "health": 10,
      "physicalDefense": 0,
      "magicDefense": 0,
      "canMove": true
    }
```

| 강화 레벨 | 기본 ATK | 기본 HP | 일반 공격 행동 비용 |
|---|---:|---:|---|
| 0 | 40 | 10 | 마나 1 (부족 시 골드 1), 망각 중 미부과 |
| 1 | 41 | 11 | 마나 1 (부족 시 골드 1), 망각 중 미부과 |
| 2 | 43 | 13 | 마나 1 (부족 시 골드 1), 망각 중 미부과 |
| 3 | 46 | 16 | 마나 1 (부족 시 골드 1), 망각 중 미부과 |

강화로 소환 마나 2·공격 마나 1·골드 1:1 대체·방어·이동·종족 없음은 바뀌지 않는다.

<a id="card-firespear"></a>

### 53. 파이어스피어 (FireSpear)

| 항목 | 설정 |
|---|---|
| 이름 / CardId | 파이어스피어 / `FireSpear` |
| 종류 / 효과 ID | 즉시 마법 / `ScriptedSpell`, `fire_spear` |
| 소속 / 희귀도 | 판타지 / 커먼 |
| 비용 | 마나 3 |
| 사용 대상 | 살아 있는 아군 또는 적 유닛·건물·마스터 |
| 적용 범위 | 선택한 대상 전장의 같은 열 앞·뒤 2칸 |
| 직접 선택 불가 | 빈 칸·봉인된 대상·은신한 적. 은신한 아군은 선택 가능 |
| 피해 / 발동 | 기본 마법 피해 30 / 즉시 각 소환물에 1회 |
| 주문력 / 방어 | 시전자 현재 주문력을 한 번 읽어 각 대상에 추가 후 마법 방어 적용 |
| 특수효과 / 차지 타일 | 없음 / None. 유닛의 hasPiercing와 별도인 마법 범위 규칙 |
| 덱 빌딩 / 랜덤 보상 | 등장 / 등장 |
| 강화 | 피해 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적), Lv.3 기본 피해 36 |
| 카드 그림 | `Assets/Project333/Resources/Project333/CardArtwork/FireSpear.png` |
| 네이티브 카드 | `Assets/Project333/ScriptableObjects/StarterTen/Cards/FireSpear.asset` |
| 관통 VFX | `Project333/SpellEffects/FireSpear/FlameSpear`, 512px 8컷 |

같은 열 반대 칸은 별도로 지정하지 않는 광역 피해다. 은신·쉴더 이전·비행 반감은 적용하지 않고 봉인·무적·불굴·방전·피해 후 파괴 및 부활은 기존 규칙을 따른다. 다른 열과 반대편 전장에는 직접 피해를 주지 않는다. 비용과 손패 카드는 한 번만 소비한다. UI는 게이트웨이가 확정한 결과를 표시한다.

| 레벨 | 주문력·방어 적용 전 기본 피해 |
|---:|---:|
| 0 | 30 |
| 1 | 33 |
| 2 | 36 |
| 3 | 39 |

원본 데이터:

```json
{
  "id": "FireSpear",
  "displayName": "파이어스피어",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "affiliation": "Fantasy",
  "includeInDraft": true,
  "includeInRewards": true,
  "chargeTileFootprint": "None",
  "cost": {
    "mana": 3
  },
  "effectText": "선택한 대상이 속한 전장의 같은 열 소환물 모두에게 마법 데미지를 입힌다.",
  "specialEffectText": "",
  "effectId": "fire_spear",
  "damage": 30,
  "damageType": "Magic"
}
```

<a id="card-plasmashield"></a>
### 54. 플라즈마 쉴드 (PlasmaShield)

| 항목 | 현재 값 |
|---|---|
| 이름 / CardId | 플라즈마 쉴드 / `PlasmaShield` |
| 종류 / 소속 / 희귀도 | 마법 ScriptedSpell / 과학문명 / 커먼 |
| 비용 | 전력 1. 부족한 전력은 기존 규칙대로 골드 1로 대체 가능 |
| 효과 | 선택한 유닛(마스터 제외) 또는 건물의 물리 방어력 +10 |
| 사용 대상 / 범위 | 살아 있는 내·상대 유닛(마스터 제외) 또는 건물 / 단일 대상 |
| 발동 / 지속 / 중첩 | 즉시 / 턴·횟수 제한 없는 능력치 버프 / 중첩 가능 |
| 피해 / 주문력 | 피해 없음. 주문력·마법 증폭진·방어에 따른 증가량 변화 없음 |
| 특수효과 / 종족 | 없음 / 마법은 종족 항목 없음 |
| 강화 | 불가능. 부여 물리 방어력 +10 고정 |
| 덱 빌딩 / 랜덤 보상 | On / Off |
| 그래픽 | 대상에게 투명한 푸른 육각형 보호막 형성·빛남·소멸을 한 번 재생. 버프가 남아 있어도 보호막은 계속 표시하지 않음 |
| 카드 그림 | `Assets/Project333/Resources/Project333/CardArtwork/PlasmaShield.png`. 사용자 첫 첨부 그림 전체 비율 유지 |
| VFX / 네이티브 카드 | `Project333/SpellEffects/PlasmaShield/Formation` / `Assets/Project333/ScriptableObjects/StarterTen/Cards/PlasmaShield.asset` |

빈 칸·사망·봉인·마스터·은신한 적은 직접 지정할 수 없다. 은신한 아군은 지정할 수 있고 버프만으로 은신은 해제되지 않는다. 방전 중에도 증가량을 저장하지만 방전의 실효 방어력 0 규칙은 유지되며 해제 뒤 원래 방어력과 합산된다. 망각은 이미 적용된 버프를 지우고, 망각 이후 새 버프는 정상 적용된다. 고독으로 소유권이 이전되어도 증가량과 출처를 유지한다. HP·공격력·마법 방어력·이동·액티브는 바꾸지 않는다. 시전 실패 시 비용·손패·버프를 소비/변경하지 않는다.

강화 불가 카드이므로 시전 1회 부여 물리 방어력은 +10으로 고정한다. 기존 저장 레벨이 있어도 새 시전의 부여량은 증가하지 않는다.

원본 데이터:

```json
{
    "id":  "PlasmaShield",
    "displayName":  "플라즈마 쉴드",
    "definitionType":  "ScriptedSpell",
    "rarity":  "Common",
    "affiliation":  "ScienceCivilization",
    "includeInDraft":  true,
    "includeInRewards":  false,
    "chargeTileFootprint":  "None",
    "cost":  {
                 "power":  1
             },
    "effectText":  "선택한 유닛(마스터 제외) 또는 건물의 물리 방어력을 영구적으로 10 증가시킨다. 중첩 가능.",
    "specialEffectText":  "",
    "effectId":  "plasma_shield",
    "effectAmount":  10,
    "damage":  0,
    "damageType":  "None"
}
```


<a id="card-manashield"></a>
### 55. 마나쉴드 (ManaShield)

| 항목 | 현재 값 |
|---|---|
| 이름 / CardId | 마나쉴드 / `ManaShield` |
| 종류 / 소속 / 희귀도 | 마법 ScriptedSpell / 판타지 / 커먼 |
| 비용 | 마나 1. 부족한 마나는 기존 규칙대로 골드 1로 대체 가능 |
| 효과 | 선택한 유닛(마스터 제외) 또는 건물의 마법 방어력 +10 |
| 사용 대상 / 범위 | 살아 있는 내·상대 유닛(마스터 제외) 또는 건물 / 단일 대상 |
| 발동 / 지속 / 중첩 | 즉시 / 턴·횟수 제한 없는 능력치 버프 / 중첩 가능 |
| 피해 / 주문력 | 피해 없음(`damage: 0`, `damageType: "None"`). 주문력·마법 증폭진·피해 방지는 부여량을 바꾸지 않음 |
| 효과 수치 | `effectAmount: 10`. 피해 필드와 별개로 마법 방어력 부여량을 저장 |
| 특수효과 / 종족 | 없음 / 마법은 종족 항목 없음 |
| 강화 | 불가능. 부여 마법 방어력 +10 고정 |
| 덱 빌딩 / 랜덤 보상 | On / Off |
| 그래픽 | 육각형 무늬 없이 매끄럽고 투명한 푸른 마나 구체를 대상 주변에 한 번 형성·빛남·소멸시킨 뒤 숨김. 약 0.817초, 화면 Image 최대 알파 0.28. 원본 알파와 구체의 가로·세로 비율 유지 |
| 카드 그림 | `Assets/Project333/Resources/Project333/CardArtwork/ManaShield.png` |
| VFX / 네이티브 카드 | `Project333/SpellEffects/ManaShield/Formation` / `Assets/Project333/ScriptableObjects/StarterTen/Cards/ManaShield.asset` |

빈 칸·사망·봉인·마스터·은신한 적은 직접 지정할 수 없다. 은신한 아군은 지정할 수 있고 버프만으로 은신은 해제되지 않는다. 마법 방어력만 증가하며 HP·공격력·물리 방어력·이동·액티브를 바꾸지 않는다. 플라즈마 쉴드의 물리 방어력 증가와 독립적으로 중첩된다. 예를 들어 플라즈마 쉴드 +10과 마나쉴드 +10을 적용하면 각각 물리 방어력 +10, 마법 방어력 +10이다.

기존 `CombatStatBuffState`에 `ManaShield` 출처와 실제 `MagicDefenseBonus`를 저장한다. 방전 중에도 증가량을 저장하지만 방전의 실효 방어력 0 규칙은 유지되며 해제 뒤 원래 마법 방어력과 합산된다. 망각은 이미 적용된 버프를 지우고, 망각 이후 새 버프는 정상 적용된다. 고독으로 소유권이 이전되거나 AI 복사·온라인 스냅샷을 복원해도 증가량과 출처를 유지한다. 기존 사망·부활 정리 규칙을 따른다. 시전 실패 시 비용·손패·버프를 소비/변경하지 않는다.

보호 구체는 성공한 시전의 연출이고 영구 버프가 남아 있어도 계속 표시하지 않는다. 상태 복원은 구체를 다시 재생하지 않는다. 피해·피격 애니메이션·효과음은 발생시키지 않는다. [연출과 자산](mana_shield_presentation.md).

강화 불가 카드이므로 시전 1회 부여 마법 방어력은 +10으로 고정한다. 기존 저장 레벨이 있어도 새 시전의 부여량은 증가하지 않는다.

원본 데이터:

```json
{
  "id": "ManaShield",
  "displayName": "마나쉴드",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "affiliation": "Fantasy",
  "includeInDraft": true,
  "includeInRewards": false,
  "chargeTileFootprint": "None",
  "cost": {
    "mana": 1
  },
  "effectText": "선택한 유닛(마스터 제외) 또는 건물의 마법 방어력을 영구적으로 10 증가시킨다. 중첩 가능.",
  "specialEffectText": "",
  "effectId": "mana_shield",
  "effectAmount": 10,
  "damage": 0,
  "damageType": "None"
}
```

<a id="card-trapreturn"></a>
### 56. 트랩-리턴 (TrapReturn)

| 항목 | 현재 값 |
|---|---|
| 이름 / CardId | 트랩-리턴 / `TrapReturn` |
| 종류 / 소속 / 희귀도 | 마법 TrapSpell / 중립 / 레어 |
| 설치 비용 / 발동 비용 | 설치 무료 / 발동 때 전투 골드 3(2026-12-19, 이전 4). 계정 Resource Gold와 별개 |
| 효과 / 특수효과 | 일반 효과 문구 없음 / 트랩 |
| 특수효과 문구 | 트랩: 골드-3. 상대방 유닛이 내 마스터 공격 시, 그 유닛을 패로 되돌린다.(마스터 제외) |
| 설치 입력 | 내 Main 행동 턴, 살아 있는 내 마스터 필요. 손패에서 위로 드래그해 허공에 놓아 설치하며 마스터·타일 지정 없음. 설치 확정 시 공통 푸른 조각 연출 |
| 발동 조건 / 효과 | `EnemyUnitAttacksMaster` / `ReturnAttackerToHand` |
| 대상 | 상대의 적법한 일반 공격자 중 일반 유닛. 마스터·건물 공격자는 제외 |
| 발동 시점 | 환술 최종 대상·공격 비용 처리 후, 쉴더·HP 피해·연타·관통·반격 전 |
| 피해 속성 | `damage: 0`, `damageType: "Magic"` 메타데이터. 실제 피해·주문력·방어력 계산 없음 |
| 지속 / 소모 / 중복 | 조건·비용 충족 때 1회 소모해 버림. 같은 소유자의 동일 CardId는 동시에 하나만 설치 |
| 강화 / Lv.1–3 | 강화 불가 / 증가량 없음. 설치·발동 비용과 반환 효과 불변 |
| 덱 빌딩 / 랜덤 보상 | On / Off. 2026-11-23 사용자 결정으로 강화 불가 카드 보상 제외의 기존 예외를 없앰 |
| 종족 / 차지 타일 | 마법은 종족 항목 없음 / None, 필드 타일 미점유 |
| 설치 중 공개 | 소유자에게만 상세, 상대에게 개수만 공개. 마스터 금색 ?; 2개 이상 Xn |
| 중앙 카드 공개 | 상대 설치는 숨김 그림 + “트랩”, 실제 발동은 양쪽에 진짜 카드. 비차단 FIFO 3초/대기열2초 |
| 그림 / 네이티브 카드 | `Project333/CardArtwork/TrapReturn` / `Assets/Project333/ScriptableObjects/StarterTen/TrapReturn.asset` |
| 숨김 그림 | 사용자 물음표 원본을 유지한 `Project333/CardArtwork/TrapHidden`. 마스터에는 작은 원본 축소 대신 읽기 쉬운 금색 ? 글자 사용 |

발동 골드가 3 미만이어도 무료로 설치할 수 있다. 설치 순서대로 검사하며 조건이 맞지 않거나 발동 비용을 낼 수 없는 트랩은 유지한다. 처음으로 발동 가능한 트랩 하나만 비용을 내고 소모한다. 중복 설치 거절은 손패·자원을 변경하지 않는다.

발동하면 공격자를 현재 소유자의 손패에 같은 CardId의 새 일반 카드로 되돌리고 공격 행동 전체를 취소한다. 새 런타임 ID를 부여하고 전장 HP·버프·상태·임시 복제 할인을 보존하지 않는다. 다음 소환은 현재 카드/소유자의 기본·강화 규칙을 사용한다. 손패가 가득 차면 카드를 추가하지 않고 소실시키지만 트랩 소모·골드 지불·전장 제거·공격 취소는 그대로 처리한다.

반환 자체는 사망/파괴가 아니므로 처치 보상·사망 효과·마왕 부활·죽음 모션을 발생시키지 않는다. 원래 공격의 피해·연타·관통·반격·흡혈·피격 효과음도 발생시키지 않는다. 퇴장에 따른 기존 오라 정리 등은 유지한다. 마나 대포 등 적법한 공격 행동의 비용은 리턴 판정 전에 내며, 공격 검증 실패는 트랩 발동을 만들지 않는다.

상대 설치 이벤트에는 비밀 카드 ID·레벨·런타임 ID·포착한 비용·조건·효과가 없다. 발동 이벤트만 실제 카드와 반환 대상을 공개한다. 재접속은 자신의 트랩 상세와 상대 개수만 복원하고 과거 중앙 연출을 재생하지 않는다. [전투 규칙](battle_rules.md#trap-return).

원본 데이터:

```json
{
  "id": "TrapReturn",
  "displayName": "트랩-리턴",
  "definitionType": "TrapSpell",
  "rarity": "Rare",
  "affiliation": "Neutral",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": false,
  "cost": {
    "mana": 0,
    "qi": 0,
    "power": 0,
    "gold": 0
  },
  "effectText": "",
  "specialEffectText": "트랩: 골드-4. 상대방 유닛이 내 마스터 공격 시, 그 유닛을 패로 되돌린다.(마스터 제외)",
  "damage": 0,
  "damageType": "Magic",
  "hasTrap": true,
  "trapTrigger": "EnemyUnitAttacksMaster",
  "trapEffect": "ReturnAttackerToHand",
  "trapActivationCost": {
    "mana": 0,
    "qi": 0,
    "power": 0,
    "gold": 3
  }
}
```

<a id="card-trapmirrorfield"></a>

### 57. 트랩-미러 필드 (TrapMirrorField)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 트랩-미러 필드 / `TrapMirrorField` |
| 종류 / 소속 / 희귀도 | 마법 `TrapSpell` / 판타지 `Fantasy` / 레어 `Rare` |
| 설치 / 발동 비용 | 설치 무료 / 발동 마나 2, 부족한 마나는 골드로 1:1 대체 |
| 덱 빌딩 / 랜덤 보상 | On / Off |
| 강화 | 불가. Lv.1–3 증가량 없음, 공격자 현재 ATK를 사용 |
| 설치 입력 | 살아 있는 내 마스터 필요. 손패에서 위로 드래그해 허공에 놓아 설치. 마스터·타일 지정 없음 |
| 발동 대상 | 상대 유닛·마스터가 내 유닛·마스터를 공격할 때. 건물 제외 |
| 효과 | 공격 전체 취소 후 공격자의 현재 ATK를 기본값으로 본인에게 Magic 피해. 내 현재 주문력 및 대상의 마법 방어·피해 보호 적용 |
| 수명 / 중복 | 조건과 발동 비용 충족 시 한 번 소모해 버림. 기본 만료 없음, 같은 소유자의 동일 CardId 동시 설치 불가 |
| 특수효과 | 트랩. 설치 순서·비용 부족 시 유지·상대 비공개·성공 발동 시 실제 이미지 공개 |
| 그림 | `Assets/Project333/Resources/Project333/CardArtwork/TrapMirrorField.png`. 투명한 1254×1254 거울·반사 광선 일러스트, native FullRect |
| 네이티브 카드 | `Assets/Project333/ScriptableObjects/StarterTen/TrapMirrorField.asset`. 현재 54종 카탈로그에 1회 등록 |
| 판정 상세 | [전투 규칙](battle_rules.md#trapmirrorfield). 반사는 명시된 공격자 본인에게 직접 적용하며 다른 단일 마법 규칙은 유지 |

**원본 카드 데이터: 설정된 모든 필드**

```json
{
    "id":  "TrapMirrorField",
    "displayName":  "트랩-미러 필드",
    "definitionType":  "TrapSpell",
    "rarity":  "Rare",
    "affiliation":  "Fantasy",
    "chargeTileFootprint":  "None",
    "includeInDraft":  true,
    "includeInRewards":  false,
    "cost":  {
                 "mana":  0,
                 "qi":  0,
                 "power":  0,
                 "gold":  0
             },
    "effectText":  "",
    "specialEffectText":  "트랩: 마나-2. 상대방 유닛이 내 유닛을 공격 시, 공격을 취소하고 그 유닛에게 해당 유닛의 공격력만큼 마법 데미지를 입힌다.",
    "damage":  0,
    "damageType":  "Magic",
    "hasTrap":  true,
    "trapTrigger":  "EnemyUnitAttacksUnit",
    "trapEffect":  "ReflectAttackerAttackAsMagic",
    "trapActivationCost":  {
                               "mana":  2,
                               "qi":  0,
                               "power":  0,
                               "gold":  0
                           }
}
```

<a id="card-explosivereactivearmour"></a>

### 58. 트랩-반응 장갑 (ExplosiveReactiveArmour)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 트랩-반응 장갑 / `ExplosiveReactiveArmour` |
| 종류 / 소속 / 희귀도 | 마법 `TrapSpell` / 과학문명 `ScienceCivilization` / 레어 `Rare` |
| 설치 / 발동 비용 | 설치 무료 / 발동 전력 4. 전력을 먼저 쓰고 부족분은 골드로 1:1 대체 |
| 덱 빌딩 / 랜덤 보상 | On / Off |
| 강화 | 불가. Lv.1–3 증가량 및 효과 수치 없음 |
| 설치 입력 | 살아 있는 내 마스터 필요. 손패에서 위로 드래그해 허공에 놓아 설치. 발동 비용이 없어도 설치 가능 |
| 발동 조건 | 상대 일반 근거리 유닛(`AttackType.Melee`)이 내 마스터를 적법하게 근접 공격할 때. 원거리 유닛·마스터·건물 공격자 제외, 환술의 실제 최종 대상 기준. 거리·피해 속성이 아닌 공격 방식으로 판정 |
| 효과 | 피해·쉴더·연타·관통·반격 전에 승인된 공격을 취소하고 공격자를 직접 파괴. 피해 방어·무적·불굴로 막지 않으며 정상 사망·오라 연쇄·마왕 부활·승패 처리 적용 |
| 공격 비용 | 승인된 공격 1회와 이미 낸 명시 공격 비용은 반환하지 않음 |
| 수명 / 중복 | 조건·비용 충족 시 1회 소모, 기본 만료 없음. 비용 부족 시 유지하며 다음 설치 트랩 검사. 같은 소유자의 동일 CardId 동시 설치 불가 |
| 표시 | 설치 시 상대에게 물음표 공통 카드·마스터 ?/Xn만 공개. 성공 발동 시 양쪽 화면 중앙에 실제 카드 이미지 표시. 배리어·폭발과 실제 공격자 사망 연출 표시 |
| 카드 그림 | `Assets/Project333/Resources/Project333/CardArtwork/ExplosiveReactiveArmour.png`. 1254×1254 투명 그림: 금색 팔각형 에너지 배리어에 탄환이 닿으며 배리어 쪽으로 폭발 |
| 네이티브 카드 | `Assets/Project333/ScriptableObjects/StarterTen/ExplosiveReactiveArmour.asset`. 54종 카탈로그에 1회 등록, FullRect·Point 그림 연결 |
| 판정 상세 | [전투 규칙](battle_rules.md#explosivereactivearmour). 별도 피해 패킷·가짜 피해 수치·피격음 없음. 위 전력4·근접 전용 정의는 신규 설치에 적용하며, 수정 전 설치·복원된 트랩은 설치 당시 포착한 조건·비용을 유지 |

**원본 카드 데이터: 설정된 모든 필드**

```json
{
    "id":  "ExplosiveReactiveArmour",
    "displayName":  "트랩-반응 장갑",
    "definitionType":  "TrapSpell",
    "rarity":  "Rare",
    "affiliation":  "ScienceCivilization",
    "chargeTileFootprint":  "None",
    "includeInDraft":  true,
    "includeInRewards":  false,
    "cost":  {
                 "mana":  0,
                 "qi":  0,
                 "power":  0,
                 "gold":  0
             },
    "effectText":  "",
    "specialEffectText":  "트랩: 전력-4. 상대방 유닛이 내 마스터를 근접 공격 시, 그 공격을 취소하고 그 유닛을 파괴한다.(마스터 제외)",
    "damage":  0,
    "damageType":  "None",
    "hasTrap":  true,
    "trapTrigger":  "EnemyMeleeUnitAttacksMaster",
    "trapEffect":  "DestroyAttacker",
    "trapActivationCost":  {
                               "mana":  0,
                               "qi":  0,
                               "power":  4,
                               "gold":  0
                           }
}
```

<a id="card-irondome"></a>

### 59. 트랩-아이언 돔 (IronDome)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 트랩-아이언 돔 / `IronDome` |
| 종류 / 소속 / 희귀도 | 마법 `TrapSpell` / 과학문명 `ScienceCivilization` / 레어 `Rare` |
| 특수효과 문구 | 트랩: 전력-4. 상대방 원거리 유닛이 내 마스터 공격 시, 그 공격을 취소하고 그 유닛을 파괴한다.(마스터 제외) |
| 설치 / 발동 비용 | 설치 무료 / 발동 전력 4. 전력을 먼저 쓰고 부족분은 전투 골드로 1:1 대체 |
| 덱 빌딩 / 랜덤 보상 | On / Off |
| 강화 | 불가. Lv.1–3 증가량 및 효과 수치 없음 |
| 설치 입력 | 살아 있는 내 마스터 필요. 손패에서 위로 드래그해 허공에 놓아 설치. 발동 비용이 없어도 설치 가능 |
| 발동 조건 | 상대 일반 원거리 유닛(`AttackType.Ranged`)의 적법한 일반 공격에서 실제 최종 대상이 내 실제 마스터일 때. 근거리 유닛·마스터·건물 공격자 제외, 환술의 실제 최종 대상 기준. 타일 거리·비행·피해 속성으로 판정하지 않음 |
| 효과 | 피해·쉴더·연타·관통·반격 전에 승인된 공격 전체 취소 및 공격자 직접 파괴. 방어·무적·불굴로 막지 않으며 공통 사망·오라 연쇄·유언·부활·승패 처리 적용 |
| 공격 비용 | 승인된 공격 1회와 이미 낸 명시 공격 비용은 반환하지 않음 |
| 수명 / 중복 | 조건·비용 충족 시 1회 소모, 기본 만료 없음. 비용 부족 시 유지하며 다음 설치 트랩 검사. 같은 소유자의 동일 CardId 동시 설치 불가 |
| 표시 | 설치 시 상대에게 공통 물음표 카드와 마스터 ?/Xn만 공개. 성공 발동 때 실제 카드 공개 후 설치자 마스터에서 공격자까지 0.5초 직선 미사일 발사. 공격자 위치에서 시한폭탄 폭발 16컷을 재사용하며 폭발 최대 확장 시 실제 Death 재생. 부활 대기는 영구 사망으로 표시하지 않음. 추가 음원 없음. [연출 안내](iron_dome.md) |
| 카드 그림 | `Assets/Project333/Resources/Project333/CardArtwork/IronDome.png`. 날아오는 미사일을 요격 미사일이 맞혀 공중에서 폭파하는 장면 |
| 네이티브 카드 | `Assets/Project333/ScriptableObjects/StarterTen/IronDome.asset`. 54종 카탈로그에 1회 등록, FullRect·Point 그림 연결 |
| 타입화된 조건 / 효과 | `EnemyRangedUnitAttacksMaster`(4) / `DestroyAttacker`(3), 실제 피해 수치 없음 (`damage: 0`, `damageType: "None"`) |
| 판정 상세 | [전투 규칙](battle_rules.md#irondome), [카드·그림·등록 안내](iron_dome.md). 설치 당시 조건·비용·효과를 보존하며 상대 정체를 모의 실행에서 읽지 않음 |

**원본 카드 데이터: 설정된 모든 필드**

```json
{
  "id": "IronDome",
  "displayName": "트랩-아이언 돔",
  "definitionType": "TrapSpell",
  "rarity": "Rare",
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": false,
  "cost": { "mana": 0, "qi": 0, "power": 0, "gold": 0 },
  "effectText": "",
  "specialEffectText": "트랩: 전력-4. 상대방 원거리 유닛이 내 마스터 공격 시, 그 공격을 취소하고 그 유닛을 파괴한다.(마스터 제외)",
  "damage": 0,
  "damageType": "None",
  "hasTrap": true,
  "trapTrigger": "EnemyRangedUnitAttacksMaster",
  "trapEffect": "DestroyAttacker",
  "trapActivationCost": { "mana": 0, "qi": 0, "power": 4, "gold": 0 }
}
```

<a id="card-summontrap"></a>

### 60. 트랩-서먼 트랩 (SummonTrap)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 트랩-서먼 트랩 / `SummonTrap` |
| 종류 / 소속 / 희귀도 | 마법 `TrapSpell` / 중립 `Neutral` / 커먼 `Common` |
| 특수효과 문구 | 트랩: 골드-1. 상대방이 유닛을 소환하면 그 유닛에게 물리 데미지 20을 입힌다. |
| 설치 / 발동 비용 | 설치 무료 / 성공 발동 시 전투 골드 1. 계정 Resource Gold와 별개 |
| 덱 빌딩 / 랜덤 보상 | On / On |
| 강화 | 가능. 물리 피해 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적); Lv.0 20, Lv.3 26. 설치·발동 비용은 불변 |
| 설치 입력 | 살아 있는 내 마스터 필요. 손패에서 위로 드래그해 허공에 놓아 설치. 발동 골드가 부족해도 설치 가능 |
| 발동 조건 | 상대 일반 유닛의 성공한 손패 소환(`PlayUnitCard`). 마스터·건물 제외. 실패한 소환, 이동·고독·패 반환·부활은 조건이 아님 |
| 발동 순서 | 손패·소환 비용·정상 배치·강화·속공·오라·낙진·무적 등 기존 소환 초기화 완료 뒤 판정. 이후 해당 소환물에 직접 피해를 주며 정상 소환을 취소하거나 이미 낸 비용/손패를 복구하지 않음 |
| 효과 | 설치 때 포착한 `20 + 강화 보너스(Lv.1/2/3 누적 +1/+3/+6)`의 직접 Physical 피해. 물리 방어·무적·봉인 보호·불굴·방전 3배·실제 HP 감소 시 은신 해제·정상 사망/오라 철회/연쇄/마왕 부활 처리 적용 |
| 피해 예외 | 주문력·마법 방어·비행 반감·일반공격 치명타·연타·흡혈·쉴더 이전 없음. 최종 피해 0이어도 비용 지불·1회 소모·실제 카드 공개는 발생 |
| 수명 / 중복 | 기본 만료 없음. 골드가 부족하면 유지하고 다음 설치 트랩을 검사. 한 소환에 조건·비용을 충족하는 최초 트랩 한 장만 발동. 같은 소유자의 동일 CardId 동시 설치 불가 |
| 비공개 / 복원 | 설치 시 상대에게 공통 물음표 카드와 마스터 ?/Xn만 공개. 소유자에게만 CardId·조건·비용·포착 피해·레벨·순서를 복원하며, 실제 발동 때 양쪽에 진짜 카드 공개. 재접속은 과거 연출을 재생하지 않음 |
| 카드 그림 / 네이티브 카드 | `Assets/Project333/Resources/Project333/CardArtwork/SummonTrap.png` / `Assets/Project333/ScriptableObjects/StarterTen/SummonTrap.asset`. 네이티브 카탈로그에 1회 등록 |
| 타입화된 조건 / 효과 | `EnemyUnitSummoned`(5) / `DamageSummonedUnitPhysical`(4), `damage: 20`, `damageType: "Physical"`. 설치 상태 `ArmedTrapState.EffectAmount`에 강화 반영 피해 저장 |
| 상세 규칙 | [공통 트랩/개별 판정](battle_rules.md#summontrap), [특수효과](special_effects.md#summontrap) |

**강화 레벨별 증가량**

| 레벨 | 해당 레벨의 증가 | 누적 물리 피해 |
|---|---|---:|
| Lv.0 | 기본값 | 20 |
| Lv.1 | 피해 +1 | 21 |
| Lv.2 | 피해 +2 | 23 |
| Lv.3 | 피해 +3 | 26 |

**원본 카드 데이터: 설정된 모든 필드**

```json
{
    "id":  "SummonTrap",
    "displayName":  "트랩-서먼 트랩",
    "definitionType":  "TrapSpell",
    "rarity":  "Common",
    "affiliation":  "Neutral",
    "chargeTileFootprint":  "None",
    "includeInDraft":  true,
    "includeInRewards":  true,
    "cost":  {
                 "mana":  0,
                 "qi":  0,
                 "power":  0,
                 "gold":  0
             },
    "effectText":  "",
    "specialEffectText":  "트랩: 골드-1. 상대방이 유닛을 소환하면 그 유닛에게 물리 데미지 20을 입힌다.",
    "damage":  20,
    "damageType":  "Physical",
    "hasTrap":  true,
    "trapTrigger":  "EnemyUnitSummoned",
    "trapEffect":  "DamageSummonedUnitPhysical",
    "trapActivationCost":  {
                               "mana":  0,
                               "qi":  0,
                               "power":  0,
                               "gold":  1
                           }
}
```

<a id="card-jarofgreed"></a>
### 61. 욕망의 단지 (JarOfGreed)

| 항목 | 내용 |
|---|---|
| 종류 / 문명 / 희귀도 | 마법 / 중립 / 레어 |
| 비용 | 골드 1 |
| 효과 | 사용 즉시 카드 3장 드로우 (2026-12-07, 이전 2장) |
| 특수효과 | 없음. 공통 키워드가 아닌 즉시 드로우 카드 효과 |
| 덱 빌딩 / 랜덤 보상 / 강화 | On / Off / 불가 |
| 시전 | 허공으로 위쪽 드래그, 타일 대상 없음, 공통 푸른 조각 사용 연출 |
| 손패/덱 예외 | 카드 소비 뒤 드로우, 초과 카드 소멸·덱 소진 피해·전투 종료 시 중단은 공통 규칙 |
| 자산 | `Cards/JarOfGreed.asset`, `CardArtwork/JarOfGreed.png` |

[최신 결정·편집 위치·검증 범위](jar_of_greed.md). 최초 덱 빌딩 제외 요청은 후속 포함 요청으로 대체되었다.

```json
{
  "id": "JarOfGreed",
  "displayName": "욕망의 단지",
  "definitionType": "ScriptedSpell",
  "rarity": "Rare",
  "affiliation": "Neutral",
  "chargeTileFootprint": "None",
  "cost": {
    "gold": 1
  },
  "effectText": "사용 즉시 카드 3장 드로우",
  "specialEffectText": "",
  "includeInDraft": true,
  "includeInRewards": false,
  "effectId": "jar_of_greed",
  "damage": 0,
  "damageType": "None",
  "effectAmount": 3
}
```

<a id="card-greendragon"></a>
### 62. 청룡 (GreenDragon)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 청룡 / `GreenDragon` |
| 종족 | 드래곤 (`Dragon`) |
| 종류 / 문명 / 희귀도 | 유닛 `Unit` / 무림 `Murim` / 레전더리 `Legendary` |
| 사용 비용 | 기 9 |
| 차지 타일 / 이동 | 1×1 / 가능 |
| 기본 ATK / HP | 33 / 55 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 / 데미지 속성 | 원거리 `Ranged` / 물리 `Physical` |
| 특수효과 | 비행 |
| 효과 | 내 턴 종료 시 내 전장의 건물을 제외한 생존 아군 유닛과 마스터의 체력을 33 회복한다. (봉인된 대상 제외) |
| 덱 빌딩 / 랜덤 보상 | On / On |
| 강화 | 가능 (표준(2026-12-11): ATK·HP +1/+2/+3 누적; Lv.3 39/61, 회복량 33은 불변) |
| 자산 | `Cards/GreenDragon.asset`, `CardArtwork/GreenDragon.png`, `Assets/Unit/GreenDragon/GreenDragon.controller` |

```json
{
  "id": "GreenDragon",
  "displayName": "청룡",
  "definitionType": "Unit",
  "races": [
    "Dragon"
  ],
  "rarity": "Legendary",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 9
  },
  "effectText": "내 턴 종료 시 내 타일들 위의 유닛들의 체력 +33 회복",
  "specialEffectText": "비행",
  "attackType": "Ranged",
  "damageType": "Physical",
  "attack": 33,
  "health": 55,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasFlying": true
}
```

<a id="card-sangun"></a>
### 63. 영물:산군 (Sangun)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 영물:산군 / `Sangun` |
| 종족 | 야수 (`Beast`) |
| 종류 / 문명 / 희귀도 | 유닛 `Unit` / 무림 `Murim` / 언커먼 `Uncommon` |
| 사용 비용 | 기 4 |
| 차지 타일 / 이동 | 1×1 / 가능 |
| 기본 ATK / HP | 30 / 30 |
| 기본 물리 / 마법 방어력 | 0 / 0 |
| 일반 공격 유형 / 데미지 속성 | 근거리 `Melee` / 물리 `Physical` |
| 특수효과 | 없음 |
| 효과 | 살아 있고 효과가 활성화된 동안 내 전장의 야수(`Beast`) 종족 유닛들의 공격력 +10 (자신 포함, 여러 산군 중첩 가능; 사망·방전·망각·봉인 중 비활성) |
| 덱 빌딩 / 랜덤 보상 | On / On |
| 강화 | 가능 (표준(2026-12-11): ATK·HP +1/+2/+3 누적; Lv.3 기본 36/36, 자기 오라 포함 시 ATK 46) |
| 자산 | `Cards/Sangun.asset`, `CardArtwork/Sangun.png`, `Assets/Unit/Sangun/Sangun.controller`, 할퀴기 VFX `Presentation/Sangun/ClawSlashSheet.png` |

```json
{
  "id": "Sangun",
  "displayName": "영물:산군",
  "definitionType": "Unit",
  "races": [
    "Beast"
  ],
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 4
  },
  "effectText": "내 야수들의 공격력+10",
  "specialEffectText": "",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 30,
  "health": 30,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-acupointseal"></a>
### 64. 점혈 (AcupointSeal)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 점혈 / `AcupointSeal` |
| 종류 / 문명 / 희귀도 | 마법 `ScriptedSpell` (`acupoint_seal`) / 무림 `Murim` / 커먼 `Common` |
| 사용 비용 | 기 1 |
| 사용 대상 | 살아 있는 아군 또는 상대 유닛·마스터 (건물·빈 칸·봉인된 대상·은신한 적 제외) |
| 효과 | 선택한 유닛 또는 마스터에게 2턴 동안 스턴 부여 (일반 공격·반격·액티브 발동 불가; 턴 종료마다 1씩 감소, 중첩 불가·더 긴 스턴 유지) |
| 피해 / 특수효과 | 피해 없음 (`damage: 0`, `damageType: "None"`) / 롱프레스 미리보기 툴팁에 `스턴` 표시 |
| 덱 빌딩 / 랜덤 보상 / 강화 | On / Off / 불가 |
| 자산 | `Cards/AcupointSeal.asset`, `CardArtwork/AcupointSeal.png` |

```json
{
  "id": "AcupointSeal",
  "displayName": "점혈",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": false,
  "affiliation": "Murim",
  "chargeTileFootprint": "None",
  "cost": {
    "qi": 1
  },
  "effectText": "선택한 유닛 또는 마스터에게 2턴동안 스턴 부여",
  "damage": 0,
  "damageType": "None",
  "effectId": "acupoint_seal"
}
```

<a id="card-flashbang"></a>

### 65. 섬광탄 (Flashbang)

| 항목 | 내용 |
|---|---|
| 이름 | 섬광탄 |
| 종족 | 해당 없음 |
| cardId | `Flashbang` |
| 현재 상태 | 카드 이미지 연결 및 덱 빌딩 공개 |
| 종류 / 내부 정의 타입 | 마법 / `ScriptedSpell` |
| 문명 | 과학 문명 (ScienceCivilization) |
| 희귀도 | 커먼 (Common) |
| 사용 비용 | 마나 0 / 기 0 / 전력 1 / 골드 0 |
| 차지 타일 | None |
| 덱 빌딩 등장 | On |
| 랜덤 보상 설정값 | Off |
| 실제 랜덤 보상 대상 | 제외 |
| 강화 가능 여부 | 불가 |
| 효과 문구 원문 | 상대 전장 전체의 은신을 해제하고, 턴이 끝날 때까지 스턴을 부여한다. |
| 개별 효과 ID | `flashbang` |
| 피해 마법의 기본 피해 / 속성 | 피해 없음 (`0` / `None`) |
| 롱프레스 특수효과 툴팁 | `은신`, `스턴` |
| 카드 이미지 파일 | `Assets/Project333/Resources/Project333/CardArtwork/Flashbang.png` |

**원본 카드 데이터: 설정된 모든 필드**

```json
{
  "id": "Flashbang",
  "displayName": "섬광탄",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": false,
  "cost": {
    "power": 1
  },
  "effectId": "flashbang",
  "effectText": "상대 전장 전체의 은신을 해제하고, 턴이 끝날 때까지 스턴을 부여한다.",
  "specialEffectText": "",
  "damage": 0,
  "damageType": "None"
}
```

<a id="card-shaolinabbot"></a>
### 66. 소림 방장 (ShaolinAbbot)

- 변경: 2026-11-22 소림 장로(`ShaolinElder`)에서 이름·CardId 변경, 방어력 15/15 → 20/0.

- 기본 분류: 무림 · 유닛 · 언커먼 · 종족 인간(`Human`) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 기 6
- 능력치(Lv.0): 공격력 20 / 체력 50 / 물리 방어력 20 / 마법 방어력 0
- 전투 성향: 근거리(`Melee`) · 물리 피해(`Physical`) · 이동 가능
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 기본 26/56)
- 특수효과: 불굴(`hasEndure: true`) — 처음 받는 치명적인 피해를 버티고 HP 1로 생존한다.
- 효과 문구: 없음 (`effectText: ""`, `specialEffectText: "불굴"`)
- 아트/프리젠테이션: `CardArtwork/ShaolinAbbot.png`, 보드 애니메이션 `Assets/Unit/ShaolinElder/ShaolinElder.controller`

```json
{
  "id": "ShaolinAbbot",
  "displayName": "소림 방장",
  "definitionType": "Unit",
  "races": [
    "Human"
  ],
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 6
  },
  "effectText": "",
  "specialEffectText": "불굴",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 20,
  "health": 50,
  "physicalDefense": 20,
  "magicDefense": 0,
  "canMove": true,
  "hasEndure": true
}
```

<a id="card-phoenix"></a>
### 67. 불사조 (Phoenix)

- 기본 분류: 중립 · 유닛 · 레어 · 종족 야수(`Beast`) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 골드 6
- 능력치(Lv.0): 공격력 30 / 체력 20 / 물리 방어력 0 / 마법 방어력 0
- 전투 성향: 근거리(`Melee`) · 마법 피해(`Magic`) · 이동 가능
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 기본 36/26)
- 특수효과: 비행(`hasFlying: true`, `specialEffectText: "비행"`)
- 효과: `1턴에 1번, 사망 시 부활한다.` — 한 턴에 처음 사망(체력 0 이하 또는 파괴 효과)할 때 죽은 타일에서 기본+강화 반영 능력치로 즉시 부활하며 임시 버프와 상태이상을 초기화한다. 같은 턴에 다시 사망하면 부활하지 않고 제거되며, 다음 턴에는 다시 1회 부활할 수 있다. 망각·방전·봉인 등으로 효과가 무효화된 상태에서는 부활하지 않는다.
- 아트: `CardArtwork/Phoenix.png`

```json
{
  "id": "Phoenix",
  "displayName": "불사조",
  "definitionType": "Unit",
  "rarity": "Rare",
  "affiliation": "Neutral",
  "chargeTileFootprint": "OneByOne",
  "includeInDraft": true,
  "includeInRewards": true,
  "races": [
    "Beast"
  ],
  "cost": {
    "gold": 6
  },
  "effectText": "1턴에 1번, 사망 시 부활한다.",
  "specialEffectText": "비행",
  "attack": 30,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "attackType": "Melee",
  "damageType": "Magic",
  "canMove": true,
  "hasFlying": true
}
```

<a id="card-killingstar"></a>
### 68. 천살성 (KillingStar)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 천살성 / `KillingStar` |
| 종류 / 문명 / 희귀도 | 마법 `ScriptedSpell` (`killing_star`) / 무림 `Murim` / 언커먼 `Uncommon` |
| 사용 비용 | 기 4 |
| 사용 대상 | 버서커가 없는 살아 있는 아군 또는 상대 유닛 (마스터 제외. 2026-11-30 사용자 결정) (건물·빈 칸·봉인된 대상·은신한 적·기본 버서커 보유·천살성으로 이미 버서커를 받은 대상 제외) |
| 효과 | 선택한 대상에게 버서커 부여. 기준 HP는 부여 당시 현재 HP이며, 이후 `max(0, 기준 HP - 현재 HP)`만큼 ATK 증가. 예: Lv.2 소림 방장(최대 HP 53)이 HP 40일 때 사용하면 40에서 HP 1 감소당 ATK +1이며, 40을 넘게 회복하면 증가량 0 |
| 지속 / 해제 | 영구. 망각이 걸리면 부여된 버서커를 제거하고(기본 버서커는 유지·무효화), 불사조·마왕 부활 시 초기화한다. 방전·망각 등 효과 무효화 중에는 ATK 증가 없음. 소유권 이전·이동·재접속 시 기준 HP 유지 |
| 피해 / 특수효과 | 피해 없음 (`damage: 0`, `damageType: "None"`) / 카드 롱프레스 툴팁과 부여된 소환물의 특수효과 툴팁에 `버서커` 표시 |
| 덱 빌딩 / 랜덤 보상 / 강화 | On / Off / 불가 |
| 자산 | `Cards/KillingStar.asset`, `CardArtwork/KillingStar.png` |

```json
{
  "id": "KillingStar",
  "displayName": "천살성",
  "definitionType": "ScriptedSpell",
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": false,
  "affiliation": "Murim",
  "chargeTileFootprint": "None",
  "cost": {
    "qi": 4
  },
  "effectText": "선택한 유닛(마스터 제외)에게 버서커 특성을 부여한다.(기준 HP:부여 당시 HP)",
  "damage": 0,
  "damageType": "None",
  "effectId": "killing_star"
}
```

<a id="card-huashan_1st_disciple"></a>
### 69. 화산파1대제자 (Huashan_1st_Disciple)

- 기본 분류: 무림 · 유닛 · 커먼 · 종족 인간(`Human`) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 기 3
- 능력치(Lv.0): 공격력 15 / 체력 20 (2026-12-19, 이전 ATK 20) / 물리 방어력 0 / 마법 방어력 0
- 전투 성향: 근거리(`Melee`) · 물리 피해(`Physical`) · 이동 가능
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 기본 21/26)
- 특수효과: 관통(`hasPiercing: true`, `specialEffectText: "관통"`) — 일반공격 시 대상과 같은 열의 모두에게 피해
- 효과: 없음
- 아트: `CardArtwork/Huashan_1st_Disciple.png`. 보드 스프라이트·Animator는 아직 미연결(`Tools/Art/PixelStyle/Characters/HuashanDisciple/` 시안 검토 중)

```json
{
  "id": "Huashan_1st_Disciple",
  "displayName": "화산파1대제자",
  "definitionType": "Unit",
  "races": ["Human"],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": { "qi": 3 },
  "effectText": "",
  "specialEffectText": "관통",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 15,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasPiercing": true
}
```

<a id="card-huashanelder"></a>
### 70. 화산파 장로 (HuashanElder)

- 기본 분류: 무림 · 유닛 · 언커먼 · 종족 인간(`Human`) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 기 6
- 능력치(Lv.0): 공격력 30 / 체력 30 (2026-12-19, 이전 HP 40) / 물리 방어력 0 / 마법 방어력 0
- 전투 성향: 근거리(`Melee`) · 물리 피해(`Physical`) · 이동 가능
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 기본 36/36)
- 특수효과: 관통(`hasPiercing: true`), 속공(`hasRush: true`, `specialEffectText: "관통\n속공"`)
- 효과 문구: 없음 (`effectText: ""`)

```json
{
  "id": "HuashanElder",
  "displayName": "화산파 장로",
  "definitionType": "Unit",
  "rarity": "Uncommon",
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "includeInDraft": true,
  "includeInRewards": true,
  "races": [
    "Human"
  ],
  "cost": {
    "qi": 6
  },
  "effectText": "",
  "specialEffectText": "관통\n속공",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 30,
  "health": 30,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasRush": true,
  "hasPiercing": true
}
```

<a id="card-assassin"></a>
### 71. 살수 (Assassin)

- 기본 분류: 무림 · 유닛 · 커먼 · 종족 인간(`Human`) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 기 4
- 능력치(Lv.0): 공격력 25 / 체력 10 / 물리 방어력 0 / 마법 방어력 0
- 전투 성향: 근거리(`Melee`) · 물리 피해(`Physical`) · 이동 가능
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 기본 31/16)
- 특수효과: 출정(`specialEffectText: "출정"`, 2026-12-20 고유 은신 제거 `hasHiding: false`)
- 효과: `출정: 선택한 유닛에게 10 물리 데미지를 입힌다. 다른 유닛을 처치 시 은신한다.` — 손패에서 직접 소환할 때 아군·상대 유닛/마스터 1기(건물·은신·봉인·자신 제외, 합법 대상 없으면 대상 없이 소환)에게 물리 피해 10을 입힌다(출정 피해는 강화 불변). 일반 공격 또는 출정 피해로 다른 유닛을 처치하고 살아남으면 은신 상태에 돌입한다(건물·마스터 처치·반격 처치·효과 억제 제외).
- 아트: `CardArtworkBlank/Assassin.png` (동적 텍스트 합성)

```json
{
  "id": "Assassin",
  "displayName": "살수",
  "definitionType": "Unit",
  "rarity": "Common",
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "includeInDraft": true,
  "includeInRewards": true,
  "races": [
    "Human"
  ],
  "cost": {
    "qi": 4
  },
  "effectText": "출정: 선택한 유닛에게 10 물리 데미지를 입힌다. 다른 유닛을 처치 시 은신한다.",
  "specialEffectText": "출정",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 25,
  "health": 10,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-masterassassin"></a>
### 72. 살문주 (MasterAssassin)

- 기본 분류: 무림 · 유닛 · 커먼 · 종족 인간(`Human`) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 기 7
- 능력치(Lv.0): 공격력 35 / 체력 20 / 물리 방어력 0 / 마법 방어력 0
- 전투 성향: 근거리(`Melee`) · 물리 피해(`Physical`) · 이동 가능
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 기본 41/26)
- 특수효과: 출정(`specialEffectText: "출정"`, 2026-12-20 고유 은신 제거 `hasHiding: false`)
- 효과: `출정: 선택한 유닛에게 30 물리 데미지를 입힌다. 다른 유닛을 처치 시 1 골드를 얻고 은신한다.` — 손패에서 직접 소환할 때 아군·상대 유닛/마스터 1기(건물·은신·봉인·자신 제외, 합법 대상 없으면 대상 없이 소환)에게 물리 피해 30을 입힌다(출정 피해는 강화 불변). 일반 공격 또는 출정 피해로 다른 유닛을 처치하면 소유자가 전투 골드 +1을 획득하고(동시 반격 사망 포함), 살아남으면 은신 상태에 돌입한다(건물·마스터 처치·반격 처치·효과 억제 제외).
- 아트: `CardArtworkBlank/MasterAssassin.png` (동적 텍스트 합성)

```json
{
  "id": "MasterAssassin",
  "displayName": "살문주",
  "definitionType": "Unit",
  "rarity": "Common",
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "includeInDraft": true,
  "includeInRewards": true,
  "races": [
    "Human"
  ],
  "cost": {
    "qi": 7
  },
  "effectText": "출정: 선택한 유닛에게 30 물리 데미지를 입힌다. 다른 유닛을 처치 시 1 골드를 얻고 은신한다.",
  "specialEffectText": "출정",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 35,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-stalactitemilk"></a>
### 73. 영약:공청석유 (StalactiteMilk)

- 기본 분류: 무림 · 마법(`ScriptedSpell`) · 레어 · 덱 빌딩 On · 랜덤 카드 보상 Off · 강화 불가 · 네이티브 카탈로그 포함
- 비용: 기 5
- 대상: 아군·상대 단일 유닛(마스터·건물·봉인 제외, 상대 은신 제외)
- 효과: `선택한 유닛(마스터 제외)의 체력을 완전히 회복하고, 모든 상태이상을 해제한다.`
- 해제 대상 상태이상: 스턴(`IsStunned`), 빙결(`IsFrozen`), 환술(`IsUnderHuanShu`), 낙진(`FalloutStacks`), 방전(`IsDrained`), 망각(`IsErasure`), 천라지망 지연 파괴(`cheonra_jimang`)
- 아트: `CardArtwork/StalactiteMilk.png`

```json
{
  "id": "StalactiteMilk",
  "displayName": "영약:공청석유",
  "definitionType": "ScriptedSpell",
  "rarity": "Rare",
  "affiliation": "Murim",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": false,
  "cost": {
    "qi": 5
  },
  "effectId": "stalactite_milk",
  "effectText": "선택한 유닛(마스터 제외)의 체력을 완전히 회복하고, 모든 상태이상을 해제한다.",
  "specialEffectText": "",
  "damage": 0,
  "damageType": "None"
}
```

<a id="card-gaebangbeggar"></a>
### 74. 개방 거지 (GaebangBeggar)

- 기본 분류: 무림 · 유닛(`Unit`) · 커먼 · 종족 `Human`(인간) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 기 2
- 능력치: 공격력 10 / HP 5 / 물리 방어 0 / 마법 방어 0 / 근거리 · 물리 / 이동 가능
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 최종 16/11)
- 효과: `상대 마스터에게 피해를 입힐 시 골드+1` (실제 피해 > 0일 때 소유자에게 전투 골드 +1; 일반 공격·반격·쉴더 초과 피해 포함, 망각·방전·봉인 및 환술로 인한 아군 마스터 타격 제외)
- 보드 스프라이트 / Animator: `Assets/Unit/GaebangBeggar/` (`Idle`/`Run`/`Attack`/`Death`/`BeAttacked`, `GaebangBeggar.controller`)

```json
{
  "id": "GaebangBeggar",
  "displayName": "개방 거지",
  "definitionType": "Unit",
  "races": [
    "Human"
  ],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 2
  },
  "effectText": "상대 마스터에게 피해를 입힐 시 골드+1",
  "specialEffectText": "",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 10,
  "health": 5,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-emp"></a>
### 75. EMP (EMP)

- 기본 분류: 과학 문명 · 마법(`ScriptedSpell`) · 커먼 · 덱 빌딩 On · 랜덤 카드 보상 Off · 네이티브 카탈로그 포함
- 비용: 전력 1
- 대상 / 범위 / 시점: 비지정(허공 드래그 사용) · 상대 전장 전체(전력 소모 > 0인 살아 있는 유닛·건물, 마스터·봉인·소멸 제외) · 즉시
- 강화: 불가
- 효과: `상대 전장의 전력을 소모하는 모든 소환물들을 방전시킨다.` (`effectId: "emp"`). 롱프레스 특수효과 툴팁에 `방전` 설명을 함께 표시한다.
- 카드 이미지 / 시전 VFX: `Assets/Project333/Resources/Project333/CardArtwork/EMP.png`, 상대 전장 중앙 8프레임 폭발 VFX `Assets/Project333/Resources/Project333/Presentation/Emp/EmpExplosionSheet.png` (`EmpVfx`)

```json
{
  "id": "EMP",
  "displayName": "EMP",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": false,
  "cost": {
    "power": 1
  },
  "effectId": "emp",
  "effectText": "상대 전장의 전력을 소모하는 모든 소환물들을 방전시킨다.",
  "specialEffectText": "",
  "damage": 0,
  "damageType": "None"
}
```

<a id="card-skybattleship"></a>
### 76. 공중전함 (SkyBattleship)

- 기본 분류: 과학 문명 · 유닛(`Unit`) · 유니크 · 종족 `Robot`(기계) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 전력 10
- 능력치: 공격력 100 / HP 90 / 물리 방어 0 / 마법 방어 0 / 원거리 · 물리 / 이동 가능
- 특수효과: 비행, 전력 소모:3 (`hasFlying: true`, `isScience: true`, `sciencePowerUpkeep: 3`)
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 최종 106/96)
- 카드 이미지 / 보드 스프라이트: `CardArtwork/SkyBattleship.png`, `Assets/Unit/SkyBattleship/`

```json
{
  "id": "SkyBattleship",
  "displayName": "공중전함",
  "definitionType": "Unit",
  "races": [
    "Robot"
  ],
  "rarity": "Unique",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 10
  },
  "effectText": "",
  "specialEffectText": "비행\n전력 소모:3",
  "attackType": "Ranged",
  "damageType": "Physical",
  "attack": 100,
  "health": 90,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "isScience": true,
  "sciencePowerUpkeep": 3,
  "hasFlying": true
}
```

<a id="card-stealthbomber"></a>
### 85. 스텔스 폭격기 (StealthBomber)

- 기본 분류: 과학 문명 · 유닛(`Unit`) · 언커먼 · 종족 `Robot`(기계) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함 (2026-11-23 사용자 확정)
- 비용: 전력 4
- 능력치: 공격력 40 / HP 4 / 물리 방어 0 / 마법 방어 0 / 원거리 · 물리 / 이동 가능
- 효과: `건물을 공격하면 다시 은신한다.` 일반 공격의 실제 대상(환술 반영)이 건물이면 공격·반격·사망 처리 후 살아 있고 방전·망각·봉인이 아닐 때 다시 은신한다. 건물 파괴 여부와 무관, 유닛·마스터 대상과 트랩으로 취소된 공격은 제외. [규칙](battle_rules.md)
- 특수효과: 은신, 비행, 전력 소모:1 (2026-12-19, 이전 2) (`hasHiding: true`, `hasFlying: true`, `isScience: true`, `sciencePowerUpkeep: 1`)
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 최종 46/10)
- 보드 스프라이트: `Assets/Unit/StealthBomber/`(Idle 4·Attack 5·BeAttacked 2·Death 6컷, 12fps, `StealthBomber.controller`). 공격 시 폭탄창에서 미사일을 떨어뜨리고 미사일 VFX(`StealthBomberMissile`)가 목표로 날아가 폭발한다.
- 카드 이미지: `Assets/Project333/Resources/Project333/CardArtwork/StealthBomber.png`

```json
{
  "id": "StealthBomber",
  "displayName": "스텔스 폭격기",
  "definitionType": "Unit",
  "races": [
    "Robot"
  ],
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 4
  },
  "effectText": "건물을 공격하면 다시 은신한다.",
  "specialEffectText": "은신\n비행\n전력 소모:1",
  "attackType": "Ranged",
  "damageType": "Physical",
  "attack": 40,
  "health": 4,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "isScience": true,
  "sciencePowerUpkeep": 2,
  "hasHiding": true,
  "hasFlying": true
}
```

<a id="card-a413"></a>
### 86. A-413 (A-413)

- 기본 분류: 과학 문명 · 유닛(`Unit`) · 커먼 · 종족 `Robot`(기계) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함 (2026-11-23 사용자 확정)
- 비용: 전력 5 (2026-11-24 전력 6에서 변경)
- 능력치: 공격력 10 / HP 10 / 물리 방어 0 / 마법 방어 0 / 원거리 · 물리 / 이동 가능
- 효과: 없음
- 특수효과: 3연타, 전력 소모:1 (`hitsPerAttack: 3`, `isScience: true`, `sciencePowerUpkeep: 1`)
- 강화: 가능 (연타형(2026-12-11): Lv.1 HP +1, Lv.2 ATK +1·HP +2, Lv.3 ATK +1·HP +3 (누적 Lv.3 총 ATK +2 / HP +6); Lv.3 최종 12/16)
- 보드 스프라이트: `Assets/Unit/A-413/`(군용 로봇개; Idle 4·Attack 5·BeAttacked 2·Death 6컷, 12fps, `A-413.controller`). Death는 사용자 수정본(마지막 2컷 연기 구름). 공격 시 등 위 소총 총구 화염(Attack 1~3컷)과 함께 연타 수×2발의 예광탄 VFX(`A413BulletBurst`, `Resources/Project333/Units/A-413/Bullet`·`Impact`)가 대상에 날아가 불꽃을 낸다. 공격 효과음 `Resources/Project333/Units/A-413/Audio/RifleBurst.wav`(`Tools/Audio/A413RifleBurst`로 합성, 사용자 선택: 첫 총성 1/12초, 6발 1/24초 간격, 탄피 소리 없음) — 3연타의 6발이 각 총성에 맞춰 발사된다.
- 카드 이미지: `Assets/Project333/Resources/Project333/CardArtwork/A-413.png`

```json
{
  "id": "A-413",
  "displayName": "A-413",
  "definitionType": "Unit",
  "races": [
    "Robot"
  ],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 5
  },
  "specialEffectText": "3연타\n전력 소모:1",
  "attackType": "Ranged",
  "damageType": "Physical",
  "attack": 10,
  "health": 10,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "isScience": true,
  "sciencePowerUpkeep": 1,
  "hitsPerAttack": 3
}
```

<a id="card-tank"></a>
### 87. 탱크 (Tank)

- 기본 분류: 과학 문명 · 유닛(`Unit`) · 언커먼 · 종족 `Robot`(기계) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함 (2026-11-24 사용자 확정)
- 비용: 전력 8
- 능력치: 공격력 60 / HP 60 / 물리 방어 10 / 마법 방어 0 / 원거리 · 물리 / 이동 가능
- 효과: 없음
- 특수효과: 전력 소모:2 (`isScience: true`, `sciencePowerUpkeep: 2`)
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 최종 66/66)
- 보드 스프라이트: `Assets/Unit/Tank/`(현대 전차; Idle 4·Attack 5·BeAttacked 2·Death 8컷, 12fps, `Tank.controller`). Death는 사용자 수정본(8컷, 마지막 2컷 연기 구름). 공격 시 Attack 1프레임의 포구 화염과 함께 포탄 VFX(`TankShell`, `Resources/Project333/Units/Tank/Shell`·`Explosion`)가 대상으로 날아가 폭발한다. 발사음 `Resources/Project333/Units/Tank/Audio/CannonFire.wav`(`Tools/Audio/TankCannon` 합성, Attack 시작 시 재생·포성은 1/12초 발사 프레임, 볼륨 0.5). 착탄 소리는 공통 UnitHit만 사용.
- 카드 이미지: `CardArtwork/Tank.png`(사용자 제공)

```json
{
  "id": "Tank",
  "displayName": "탱크",
  "definitionType": "Unit",
  "races": [
    "Robot"
  ],
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 8
  },
  "specialEffectText": "전력 소모:2",
  "attackType": "Ranged",
  "damageType": "Physical",
  "attack": 60,
  "health": 60,
  "physicalDefense": 10,
  "magicDefense": 0,
  "canMove": true,
  "isScience": true,
  "sciencePowerUpkeep": 2
}
```

<a id="card-armoredvehicle"></a>
### 88. 장갑차 (ArmoredVehicle)

- 기본 분류: 과학 문명 · 유닛(`Unit`) · 커먼 · 종족 `Robot`(기계) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함 (2026-11-24 사용자 확정)
- 비용: 전력 3
- 능력치: 공격력 15 / HP 25 / 물리 방어 20 / 마법 방어 0 / 근거리 · 물리 / 이동 가능
- 효과: 없음
- 특수효과: 전력 소모:1 (`isScience: true`, `sciencePowerUpkeep: 1`)
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 최종 21/31)
- 보드 스프라이트: `Assets/Unit/ArmoredVehicle/`(차륜형 장갑차; Idle 4·Run 4·Attack 6·BeAttacked 2·Death 7컷, 12fps, `ArmoredVehicle.controller` — Assassin과 같은 5상태). 사용자 수정본(Attack 6컷, Death 7컷, BeAttacked 사용자 제작). 공용 근접 이동 중 Run, 접촉 후 Attack(준비 → 돌진 → 충각판 충돌 섬광·파편 → 반동 → 정지).
- 카드 이미지: `CardArtwork/ArmoredVehicle.png`(사용자 제공)

```json
{
  "id": "ArmoredVehicle",
  "displayName": "장갑차",
  "definitionType": "Unit",
  "races": [
    "Robot"
  ],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 3
  },
  "specialEffectText": "전력 소모:1",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 15,
  "health": 25,
  "physicalDefense": 20,
  "magicDefense": 0,
  "canMove": true,
  "isScience": true,
  "sciencePowerUpkeep": 1
}
```

<a id="card-antiaircraftgun"></a>
### 89. 대공포 (AntiAircraftGun)

- 기본 분류: 과학 문명 · 유닛(`Unit`) · 커먼 · 종족 `Robot`(기계) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함 (2026-11-25 사용자 확정)
- 비용: 전력 3
- 능력치: 공격력 20 / HP 30 / 물리 방어 0 / 마법 방어 0 / 원거리 · 물리 / 이동 불가
- 효과: `비행 소환물을 공격할 때 3배의 데미지를 입힌다.` 일반 공격의 원래 대상이 활성 비행이면 최종 피해(방어·비행 반감 후, 치명타 전) ×3. 쉴더가 막으면 쉴더가 3배 묶음을 받음. 대공포가 방전·망각·봉인이면 무효. [규칙](battle_rules.md)
- 특수효과: 이동 불가 (`canMove: false`; 전력 소모 없음, `isScience: false`)
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 최종 26/36)
- 보드 스프라이트: `Assets/Unit/AntiAircraftGun/`(대구경 대공포; Idle 8·Attack 5·BeAttacked 2·Death 7컷, 12fps, `AntiAircraftGun.controller`). Idle·Death는 사용자 수정본, BeAttacked는 사용자 제작. 공격 시 Attack 1프레임 포구 화염과 함께 포탄 VFX(`AntiAircraftGunShell`, `Resources/Project333/Units/AntiAircraftGun/Shell`·`FlakBurst`)가 거의 일직선(최고 0.08칸만 떠오름)으로 대상까지 날아가 대공 폭발.
- 카드 이미지: `CardArtwork/AntiAircraftGun.png`(사용자 제공)

```json
{
  "id": "AntiAircraftGun",
  "displayName": "대공포",
  "definitionType": "Unit",
  "races": [
    "Robot"
  ],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "power": 3
  },
  "effectText": "비행 소환물을 공격할 때 3배의 데미지를 입힌다.",
  "specialEffectText": "이동 불가",
  "attackType": "Ranged",
  "damageType": "Physical",
  "attack": 20,
  "health": 30,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": false
}
```

<a id="card-bioenhancer"></a>
### 77. 생체 강화제 (BioEnhancer)

- 기본 분류: 과학 문명 · 마법(`ScriptedSpell`) · 커먼 · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 전력 3
- 대상 / 범위 / 시점: 내 유닛·상대 유닛(마스터·건물·봉인·적 은신 제외) · 단일 대상 · 즉시
- 강화: 가능 (효과 수치 Lv.1 +1, Lv.2 +2, Lv.3 +3 누적(2026-12-11); Lv.0 +10 → Lv.3 +16)
- 효과: `선택한 유닛(마스터 제외)의 공격력을 증가시킨다.` (`effectId: "bio_enhancer"`, `effectAmount: 10`). 중첩 가능하며 망각(`Erasure`) 시 기존 공격력 버프가 제거된다.
- 카드 이미지: `Assets/Project333/Resources/Project333/CardArtwork/BioEnhancer.png`

```json
{
  "id": "BioEnhancer",
  "displayName": "생체 강화제",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": true,
  "cost": {
    "power": 3
  },
  "effectId": "bio_enhancer",
  "effectText": "선택한 유닛(마스터 제외)의 공격력을 증가시킨다.",
  "specialEffectText": "",
  "effectAmount": 10,
  "damage": 0,
  "damageType": "None"
}
```

<a id="card-lifeinjector"></a>
### 78. 라이프 인젝터 (LifeInjector)

- 기본 분류: 과학 문명 · 마법(`ScriptedSpell`) · 커먼 · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 전력 3
- 대상 / 범위 / 시점: 내 유닛·상대 유닛(마스터 포함, 건물·봉인·적 은신 제외) · 단일 대상 · 즉시
- 강화: 가능 (효과 수치 Lv.1 +1, Lv.2 +2, Lv.3 +3 누적(2026-12-11); Lv.0 +10 → Lv.3 +16)
- 효과: `선택한 유닛의 최대 체력을 증가시킨다.` (`effectId: "life_injector"`, `effectAmount: 10`). 최대 체력과 현재 체력을 함께 증가시키며 중첩 가능하다. 망각(`Erasure`) 시 최대 체력 버프가 제거되고 현재 체력은 최대 체력 이하로 조정된다.
- 카드 이미지: `Assets/Project333/Resources/Project333/CardArtwork/LifeInjector.png`

```json
{
  "id": "LifeInjector",
  "displayName": "라이프 인젝터",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": true,
  "cost": {
    "power": 3
  },
  "effectId": "life_injector",
  "effectText": "선택한 유닛의 최대 체력을 증가시킨다.",
  "specialEffectText": "",
  "effectAmount": 10,
  "damage": 0,
  "damageType": "None"
}
```

<a id="card-nanomachine"></a>
### 79. 나노머신 (NanoMachine)

- 기본 분류: 과학 문명 · 마법(`ScriptedSpell`) · 언커먼 · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 전력 3
- 대상 / 범위 / 시점: 내 유닛·상대 유닛(마스터·건물·봉인·적 은신 제외) · 단일 대상 · 대상 유닛 소유자의 턴 종료 시마다 체력 회복
- 강화: 가능 (효과 수치 Lv.1 +1, Lv.2 +2, Lv.3 +3 누적(2026-12-11); Lv.0 +10 → Lv.3 +16)
- 효과: `선택한 유닛(마스터 제외)은 내 턴 종료 시 체력을 회복한다.` (`effectId: "nano_machine"`, `effectAmount: 10`). 중첩 가능하며(`NanoMachineHealAmount` 누적), 방전·봉인 중에는 억제되고 망각(`Erasure`) 또는 부활 시 영구 제거된다.
- 카드 이미지: `Assets/Project333/Resources/Project333/CardArtwork/NanoMachine.png`

```json
{
  "id": "NanoMachine",
  "displayName": "나노머신",
  "definitionType": "ScriptedSpell",
  "rarity": "Uncommon",
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": true,
  "cost": {
    "power": 3
  },
  "effectId": "nano_machine",
  "effectText": "선택한 유닛(마스터 제외)은 내 턴 종료 시 체력을 회복한다.",
  "specialEffectText": "",
  "effectAmount": 10,
  "damage": 0,
  "damageType": "None"
}
```

<a id="card-manapotion"></a>
### 80. 마나포션 (ManaPotion)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 마나포션 / `ManaPotion` |
| 종류 / 문명 / 희귀도 | 마법 `ScriptedSpell` (`mana_potion`) / 판타지 `Fantasy` / 커먼 `Common` |
| 사용 비용 | 마나 1 |
| 사용 대상 | 대상 없음 (손패에서 바로 사용) |
| 효과 | 시전자에게 턴이 끝날 때까지 주문력 +효과수치. 효과수치는 기본 10 + 강화 보너스(Lv.1/2/3 누적 +1/+3/+6, Lv.3 16). 여러 장 사용하면 각 장의 수치를 더해 중첩한다. 소환물 상태와 무관한 플레이어 단위 효과이며 내 턴 종료 효과(레드 드래곤 등)까지 적용되고 다음 턴 시작 전에 사라진다 |
| 저장 | 지속 효과 `PersistentEffectState.SpellPowerBonus`에 사용 당시 강화 수치를 저장(화면 갱신 DTO·서버 스냅샷·AI 복사본 포함, 기본값 0으로 구 스냅샷 호환) |
| 툴팁 | 손패·소환물 영향 툴팁에 `마나포션: 주문력 +N` |
| 강화 | 가능, 효과수치 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적; 보유 카드 강화표 라벨 `주문력 증가량`) |
| 덱 빌딩 / 랜덤 보상 | On / On |
| 자산 | `Cards/ManaPotion.asset`, `CardArtwork/ManaPotion.png` |

```json
{
  "id": "ManaPotion",
  "displayName": "마나포션",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": true,
  "cost": {
    "mana": 1
  },
  "effectText": "턴이 끝날 때까지 주문력+10",
  "effectAmount": 10,
  "damage": 0,
  "damageType": "None",
  "effectId": "mana_potion"
}
```

<a id="card-hppotion"></a>
### 81. 체력 포션 (HPPotion)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 체력 포션 / `HPPotion` |
| 종류 / 문명 / 희귀도 | 마법 `ScriptedSpell` (`hp_potion`) / 판타지 `Fantasy` / 커먼 `Common` |
| 사용 비용 | 마나 3 (2026-11-23 마나 1에서 변경) |
| 사용 대상 | 살아 있는 아군 또는 상대 유닛·마스터 단일 대상 (건물·빈 칸·봉인된 대상·은신한 적 제외) |
| 효과 | 즉시 대상의 HP를 효과수치만큼 회복. 효과수치는 기본 20 + 강화 보너스(Lv.1/2/3 누적 +1/+3/+6, Lv.3 26; 기본값 2026-11-23 10에서 변경). 최대 HP를 넘지 않으며 HP가 가득 찬 대상에게도 사용할 수 있다(회복 0). 회복 수치 팝업과 전투 로그(`체력 포션 효과로 … HP 회복`) 기록 |
| AI | 자기 유닛·마스터 중 HP가 깎인 대상에만 사용 |
| 강화 | 가능, 효과수치 Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적; 보유 카드 강화표 라벨 `체력 회복량`) |
| 덱 빌딩 / 랜덤 보상 | On / On |
| 자산 | `Cards/HPPotion.asset`, `CardArtwork/HPPotion.png` |

```json
{
  "id": "HPPotion",
  "displayName": "체력 포션",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": true,
  "cost": {
    "mana": 3
  },
  "effectText": "선택한 유닛의 체력을 회복한다.",
  "effectAmount": 20,
  "damage": 0,
  "damageType": "None",
  "effectId": "hp_potion"
}
```

<a id="card-jetpack"></a>
### 82. 제트팩 (Jetpack)

| 항목 | 내용 |
|---|---|
| 이름 / CardId | 제트팩 / `Jetpack` |
| 종류 / 문명 / 희귀도 | 마법 `ScriptedSpell` (`jetpack`) / 과학 문명 `ScienceCivilization` / 커먼 `Common` |
| 사용 비용 | 전력 4 (2026-12-19, 이전 5) |
| 사용 대상 | 비행이 없는 살아 있는 아군 또는 상대 유닛 단일 대상 (마스터·건물·빈 칸·봉인된 대상·은신한 적·이미 비행인 유닛 제외) |
| 효과 | 즉시 대상에게 비행 부여(비행 없는 근접 유닛의 일반 공격 피해 절반, 전열 차단 무시·전열 차단 안 함). 중첩 불가 |
| 지속 / 해제 | 영구. 망각, 불사조·마왕 부활 시 부여된 비행만 제거(기본 비행은 유지·무효화). 이동·소유권 이전·재접속 시 유지 (`HasGrantedFlying` 저장) |
| 툴팁 | 카드 롱프레스와 부여된 유닛의 특수효과 툴팁에 `비행` |
| 덱 빌딩 / 랜덤 보상 / 강화 | On / Off / 불가 |
| 자산 | `Cards/Jetpack.asset`, `CardArtwork/Jetpack.png` |

```json
{
  "id": "Jetpack",
  "displayName": "제트팩",
  "definitionType": "ScriptedSpell",
  "rarity": "Common",
  "affiliation": "ScienceCivilization",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": false,
  "cost": {
    "power": 4
  },
  "effectText": "선택한 유닛(마스터 제외)에게 비행을 부여한다.",
  "damage": 0,
  "damageType": "None",
  "effectId": "jetpack"
}
```

<a id="card-emei_1st_disciple"></a>
### 83. 아미 1대 제자 (Emei_1st_Disciple)

- 기본 분류: 무림 · 유닛 · 커먼 · 종족 인간(`Human`) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 기 1
- 능력치(Lv.0): 공격력 10 / 체력 10 / 물리 방어력 0 / 마법 방어력 0
- 전투 성향: 근거리(`Melee`) · 마법 피해(`Magic`, 주문력 적용) · 이동 가능
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 기본 16/16)
- 특수효과: 불굴(`hasEndure: true`, `specialEffectText: "불굴"`) — 처음 받는 치명적인 피해를 버티고 HP 1로 생존한다.
- 효과: 없음
- 아트: `CardArtwork/Emei_1st_Disciple.png`. 보드 스프라이트·Animator는 아직 미연결(카드 아트로 대체 표시)

```json
{
  "id": "Emei_1st_Disciple",
  "displayName": "아미 1대 제자",
  "definitionType": "Unit",
  "races": [
    "Human"
  ],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 1
  },
  "effectText": "",
  "specialEffectText": "불굴",
  "attackType": "Melee",
  "damageType": "Magic",
  "attack": 10,
  "health": 10,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasEndure": true
}
```

<a id="card-emeiabbot"></a>
### 84. 아미 방장 (EmeiAbbot)

- 기본 분류: 무림 · 유닛 · 언커먼 · 종족 인간(`Human`) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 기 5 (2026-12-03 기 6에서 변경)
- 능력치(Lv.0): 공격력 20 / 체력 50 / 물리 방어력 0 / 마법 방어력 20
- 전투 성향: 근거리(`Melee`) · 마법 피해(`Magic`, 주문력 적용) · 이동 가능
- 강화: 가능 (표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 기본 26/56)
- 특수효과: 불굴(`hasEndure: true`, `specialEffectText: "불굴"`) — 처음 받는 치명적인 피해를 버티고 HP 1로 생존한다.
- 효과: 없음
- 아트: `CardArtwork/EmeiAbbot.png`. 보드 스프라이트·Animator는 아직 미연결(카드 아트로 대체 표시)

```json
{
  "id": "EmeiAbbot",
  "displayName": "아미 방장",
  "definitionType": "Unit",
  "races": [
    "Human"
  ],
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Murim",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "qi": 5
  },
  "effectText": "",
  "specialEffectText": "불굴",
  "attackType": "Melee",
  "damageType": "Magic",
  "attack": 20,
  "health": 50,
  "physicalDefense": 0,
  "magicDefense": 20,
  "canMove": true,
  "hasEndure": true
}
```

<a id="card-randombox"></a>
### 랜덤 박스 (RandomBox)

| 항목 | 값 |
|---|---|
| 이름 / CardId | 랜덤 박스 / RandomBox |
| 종족 | - (마법) |
| 종류 / 문명 / 희귀도 | 마법 (`ScriptedSpell`) / 중립 / 언커먼 |
| 비용 | 무료 (FREE) |
| 대상 / 발동 시점 | 대상 없음 / 즉시 |
| 효과 문구 | `마나,기,전력 중 하나를 3 얻는다.` |
| 확률·판정 | 마나 33% (`0..32`), 기 33% (`33..65`), 전력 34% (`66..99`). 서버 권위 추첨 후 `SpellCast.EffectId` 결과 토큰(`random_box:mana` / `random_box:qi` / `random_box:power`)으로 동기화 |
| 연출 | 화면 중앙에서 `Idle` → `Open` → 당첨 자원에 따라 `Open_Mana` / `Open_Qi` / `Open_Power` 순차 재생 (`RandomBoxVfx`) |
| 덱 빌딩 / 랜덤 보상 | On / Off |
| 강화 | 불가 |
| 아트 / 자산 | `CardArtwork/RandomBox.png`, `StarterTen/Cards/RandomBox.asset`, `Presentation/RandomBox/{Idle,Open,Open_Mana,Open_Qi,Open_Power}.png` |

```json
{
  "id": "RandomBox",
  "displayName": "랜덤 박스",
  "definitionType": "ScriptedSpell",
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": false,
  "affiliation": "Neutral",
  "chargeTileFootprint": "None",
  "cost": {},
  "effectText": "마나,기,전력 중 하나를 3 얻는다.",
  "specialEffectText": "",
  "effectId": "random_box",
  "effectAmount": 3,
  "damage": 0,
  "damageType": "None"
}
```

<a id="card-randommachine"></a>
### 랜덤 머신 (RandomMachine)

| 항목 | 값 |
|---|---|
| 이름 / CardId | 랜덤 머신 / RandomMachine |
| 종족 | - (건물) |
| 종류 / 문명 / 희귀도 | 건물 (`Building`) / 중립 / 언커먼 |
| 비용 | 골드 3 |
| 능력치 (Lv.0) | ATK 0 / HP 20 / 물리 DEF 0 / 마법 DEF 0 (공격 불가, 이동 불가, 1×1) |
| 효과 문구 | `생산:마나3 또는 기3 또는 전력3` |
| 확률·판정 | 소유자 턴 시작 시 살아 있고 효과 미억제(망각·방전·봉인 제외)면 마나 33% (`0..32`), 기 33% (`33..65`), 전력 34% (`66..99`) 확률로 해당 자원 3 생산(`BattleResourceChangeEvent` 및 `BattleAreaSpellEffectEvent` 토큰 `random_machine:mana|qi|power` 기록) |
| 연출 | `Assets/Building/RandomMachine/RandomMachine.controller` (`Idle`, `BeAttacked`, `Death`, `Win_Mana`, `Win_Qi`, `Win_Power`). 턴 시작 당첨 시 해당 `Win_*` 애니메이션(1.0초) 재생 완료 후 자원 반영 및 `Idle` 복귀 |
| 특수효과 툴팁 | `생산` (내 턴 시작 시, 자원을 획득한다.). 획득 자원이 `turnStartResourceGain`이 아니라 `RandomMachineRules` 스크립트라 2026-12-09부터 `OccupantSpecialEffectTooltipCatalog`가 CardId로 따로 표시 |
| 덱 빌딩 / 랜덤 보상 | On / On |
| 강화 | 가능, HP Lv.1 +1, Lv.2 +2, Lv.3 +3 (2026-12-11 누적; Lv.3: ATK 0 / HP 26) |
| 아트 / 자산 | `CardArtwork/RandomMachine.png`, `StarterTen/Cards/RandomMachine.asset`, `Assets/Building/RandomMachine/` |

```json
{
  "id": "RandomMachine",
  "displayName": "랜덤 머신",
  "definitionType": "Building",
  "rarity": "Uncommon",
  "affiliation": "Neutral",
  "chargeTileFootprint": "OneByOne",
  "includeInDraft": true,
  "includeInRewards": true,
  "cost": {
    "gold": 3
  },
  "effectText": "생산:마나3 또는 기3 또는 전력3",
  "specialEffectText": "",
  "damageType": "None",
  "attack": 0,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canAttack": false
}
```

## 5. 미등록 기획 카드: Card Grader

| 항목 | 확인된 내용 |
|---|---|
| 현재 상태 | 과거 대화 복원 기록에 기획만 존재. 현재 cards.json 및 해당 이름의 카드 구현 없음 |
| 이름 | Card Grader. 한국어 정식 이름 미확정 |
| cardId | 미확정. 이름을 근거로 임의로 CardGrader라고 확정하지 않음 |
| 종류 / 문명 / 희귀도 | 모두 미확정 |
| 비용 | 마나·기·전력·골드 모두 미확정 |
| ATK / HP | 미확정 |
| 물리 / 마법 방어력 | 미확정 |
| 차지 타일 | 미확정 |
| 일반 공격 유형 / 데미지 속성 | 미확정 |
| 이동 / 공격 횟수 / 타격 수 / 소환 턴 공격 | 미확정 |
| 특수효과 / 유지비 / 자원 생산 | 미확정 |
| 확인된 효과 | 소환 시 최대 손패 +1 |
| 발동 시점 | 소환 시로 기획 |
| 지속 시간 / 퇴장 시 원복 여부 / 중첩 | 미확정 |
| 덱 빌딩 등장 | 현재 미등록이므로 등장하지 않음. 향후 On/Off 정책 미확정 |
| 랜덤 보상 등장 | 현재 미등록이므로 등장하지 않음. 향후 On/Off 정책 미확정 |
| 강화 가능 여부 / 성장 규칙 | 미확정 |
| 이미지 / 보드 연출 준비 | 확인된 자료 없음 |
| 근거 | conversation_recovery_before_2026-07-17_0939_ko.md의 손패 시스템 작업 이력 |

이 기획은 원문 대화 녹취가 아니라 복원 문서에서 확인했다. 누락된 과거 대화 전체를 확보했다고 단정하지 않으며, 비어 있는 항목을 임의로 결정하지 않는다. 원자력 발전소·생화학폭탄·마왕·용사 등은 현재 구현되어 있으므로 기획 전용 목록에 중복 기재하지 않는다.

## 6. 확인 및 관리 시 주의

- 이 문서는 읽기용 명세다. 여기만 수정해도 실제 카드가 변경되지는 않는다.
- 실제 수정은 cards.json에서 시작하며, 개별 효과가 코드 상수를 사용하면 해당 Rules/Service도 함께 바꿔야 한다.
- 카드 이미지가 있더라도 제작 완료나 보드 Animator 연결 완료를 뜻하지 않는다. 그래픽에 그려진 문구가 현재 데이터와 다를 수도 있다.
- 카드 이미지 파일명이 `Firebolt.png`여도 원본 cardId는 `firebolt`다. 기존 ID의 대소문자와 철자를 함부로 변경하지 않는다.
- 2026-12-11 사용자 확정: 마나의 샘은 HP +1/+2/+3(ATK 없음)이다. 케르베로스는 Lv.1 HP +1, Lv.2 ATK +1·HP +2, Lv.3 ATK +1·HP +3이다.
- 천라지망·초소형 발전기의 보상 플래그 기본값은 On이지만 강화 불가이므로 최종 보상 풀은 Off다. 대환단은 강화 가능으로 변경되어 최종 보상 풀 On이다. 트랩-리턴의 비강화 보상 예외는 2026-11-23에 없어져 보상 Off다.
- 주문력은 마나의 샘(+20)에 적용되어 있다. 특수효과 제공 수치와 전투 중 아군 합계를 구분한다.
- 상세 상호작용의 최종 기준은 전투 규칙과 구현 코드다. 문구 변경과 기능 변경을 동일하게 취급하지 않는다.

## 7. 확인한 원본

- [카드 원본 JSON](../Assets/Project333/Resources/Project333/Data/cards.json)
- [카드 JSON 기본값과 정의 변환](../Assets/Project333/Runtime/Infrastructure/Data/JsonCardDefinitionDatabase.cs)
- [강화 가능 여부와 비용](../Assets/Project333/Runtime/Infrastructure/Data/CardUpgradeRules.cs)
- [유닛·건물 레벨별 능력치](../Assets/Project333/Runtime/Infrastructure/Data/CardLevelStatRules.cs)
- [마법 피해 강화](../Assets/Project333/Runtime/Infrastructure/Data/CardLevelSpellRules.cs)
- [랜덤 보상 필터](../Server/Project333.PvpServer/Runs/RunStartService.cs)
- [턴 시작 처리](../Assets/Project333/Runtime/Application/Services/TurnStartService.cs)
- [턴 종료 처리](../Assets/Project333/Runtime/Application/Services/EndTurnService.cs)
- [마법 처리](../Assets/Project333/Runtime/Application/Services/SpellService.cs)
- [공격과 쉴더·관통 처리](../Assets/Project333/Runtime/Application/Services/AttackService.cs)
- [사망·부활·폭발 처리](../Assets/Project333/Runtime/Application/Services/OccupantDestructionService.cs)
- [로봇 공장](../Assets/Project333/Runtime/Application/Services/RobotFactoryService.cs)
- [전투 규칙](battle_rules.md)
- [전체 카드 요약](card_catalog.md)
- [카드 제작 절차](card_authoring_checklist.md)
- [과거 대화 복원 기록](conversation_recovery_before_2026-07-17_0939_ko.md)


## 2026-10-29 유산 추가

좀비·스켈레톤·스켈레톤 아처는 유산1드로우, 원자력 발전소의 기존 파괴 폭발은 유산으로 표기한다. 기존 비용·능력치·종족·강화·드래프트/보상 여부는 유지한다. [공통 판정](battle_rules.md#유산-legacy--2026-10-29).

## 2026-11-23 ~ 2026-11-26 추가 카드 상세 (7종)

### 벽곡단 (`FastingPill`)
- 기본 분류: 무림 · 마법(`ScriptedSpell`, `fasting_pill`) · 커먼 · 덱 빌딩 On · 랜덤 카드 보상 On
- 비용: 기 1 / 강화: 가능(회복량 Lv.1 +1, Lv.2 +2, Lv.3 +3 누적: Lv.0 10 → Lv.3 16)
- 효과: `선택한 유닛의 체력을 회복한다.` (아군·상대 단일 유닛/마스터, 봉인·적 은신 제외, 최대 체력 초과 없음)

### 비급:흡성대법 (`StarAbsorbingTome`)
- 기본 분류: 무림 · 마법(`ScriptedSpell`, `star_absorbing_tome`) · 레어 · 덱 빌딩 On · 랜덤 카드 보상 Off
- 비용: 유닛 기 4 / 마스터 기 8 / 강화: 불가
- 효과: `선택한 유닛에게 흡혈을 부여한다. 마스터에게 사용할 경우 기8을 소모한다.` (중첩 불가, 망각·부활 초기화 시 제거, 롱프레스 `흡혈` 툴팁 표시)

### 폐관수련 (`ClosedDoorTraining`)
- 기본 분류: 무림 · 마법(`ScriptedSpell`, `closed_door_training`) · 커먼 · 덱 빌딩 On · 랜덤 카드 보상 Off
- 비용: 기 3 / 강화: 불가
- 효과: `7턴동안 내 마스터가 행동(공격,반격,이동) 불가능 되고, 생산:기+2` (전역 7턴 종료 지속, 진행 중 재사용 불가)

### A-112 (`A-112`)
- 기본 분류: 과학 문명 · 유닛(`Unit`) · 커먼 · 종족 `Robot`(기계) · 덱 빌딩 On · 랜덤 카드 보상 On
- 비용: 전력 4 / 능력치: 60 / 30 / 방어 0 / 0 / 근거리 · 물리 / 이동 가능
- 특수효과: `전력 소모:1` (`isScience: true`, `sciencePowerUpkeep: 1`) / 강화: 표준(2026-12-11 누적, Lv.3 66 / 36)

### 알라의 요술봉 (`RPG`)
- 기본 분류: 과학 문명 · 마법(`DamageSpell`) · 커먼 · 덱 빌딩 On · 랜덤 카드 보상 On
- 비용: 전력 4 / 피해: 물리 40 / 강화: 가능(피해 Lv.1 +1, Lv.2 +2, Lv.3 +3 누적: Lv.0 40 → Lv.3 46)
- 효과: `선택한 소환물에게 물리 데미지를 입힌다.` (내/상대 단일 유닛·건물·마스터 대상)

### 빙결 수류탄 (`CryoGrenade`)
- 기본 분류: 과학 문명 · 마법(`ScriptedSpell`, `cryo_grenade`) · 커먼 · 덱 빌딩 On · 랜덤 카드 보상 Off
- 비용: 전력 1 / 강화: 불가
- 효과: `2×2타일을 선택한다. 선택한 타일에 2턴동안 빙결을 부여한다.` (양쪽 전장 2×2 타일 선택, 전역 2턴 종료 지속, 비중첩·더 긴 잔여 턴 유지, 롱프레스 `빙결` 툴팁, 2×2 중앙 `CryoGrenadeVfx`)

### 백린 수류탄 (`WhitePhosphorusGrenade`)
- 기본 분류: 과학 문명 · 마법(`ScriptedSpell`, `white_phosphorus_grenade`) · 커먼 · 덱 빌딩 On · 랜덤 카드 보상 On
- 비용: 전력 3 / 피해: 물리 20 / 강화: 가능(피해 Lv.1 +1, Lv.2 +2, Lv.3 +3 누적: Lv.0 20 → Lv.3 26)
- 효과: `2×2타일을 선택한다. 선택한 타일에 10턴 동안 턴 종료 시 물리 데미지를 입힌다.` (양쪽 전장 2×2 타일 선택, 전역 10턴 종료마다 발동·중첩 가능, 시전 시 2×2 중앙 `WhitePhosphorusGrenadeVfx` 및 매 턴 종료 발동 시 선택 2×2 타일 `RedDragonEndTurnFlamesVfx`)

### 무형지독 (`FormlessPoision`)
- 기본 분류: 무림 · 마법(`ScriptedSpell`, `formless_poision`) · 유니크 · 덱 빌딩 On · 랜덤 카드 보상 Off
- 비용: 기 7 / 강화: 불가
- 효과: `선택한 유닛(마스터 제외)을 파괴한다.` (아군·상대 단일 유닛 즉시 파괴, 마스터·건물·봉인·적 은신 제외)
- 카드 이미지: `Assets/Project333/Resources/Project333/CardArtwork/FormlessPoision.png`

### 무림맹 총군사 (`MurimGrandStrategist`)
- 기본 분류: 무림 · 유닛(`Unit`) · 레어 · 종족 `Human`(인간) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 기 8 (2026-11-30 기 7 → 8) / 능력치: ATK 3 / HP 20 / 방어 0/0 / 근거리 · 물리 / 이동 가능
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6); Lv.3 기본 9/26, 자기 오라 적용 시 29/26)
- 효과: `내 유닛들(마스터 포함)의 공격력+20` (생존 및 효과 미억제 동안 아군 전장의 모든 유닛·자기 자신·내 마스터에게 출처별 중첩 ATK +20, 건물 제외(2026-11-30 마스터 포함으로 변경), 퇴장·사망·망각·방전·봉인 시 해당 출처 제거)
- 보드 스프라이트 / Animator: `Assets/Unit/MurimGrandStrategist/` (`Idle`/`Run`/`Attack`/`Death`/`BeAttacked`, `MurimGrandStrategist.controller`)

### 트랩-진법 (`IllusionArray`)
- 기본 분류: 무림 · 마법(`TrapSpell`) · 언커먼 · 덱 빌딩 On · 랜덤 카드 보상 Off · 네이티브 카탈로그 포함
- 설치 비용: 무료 / 발동 비용: 기 4(부족분 전투 골드 1:1 대체) / 강화: 불가 / 중첩: 불가(동일 CardId 동시 1장)
- 특수효과: `트랩:상대 유닛이 공격 시 그 공격을 취소시키고 무작위 상대방 소환물을 공격하게 한다.`
- 발동 조건·처리: 내가 발동 비용을 지불할 수 있고 상대 유닛(마스터 포함)이 내 소환물(유닛·마스터·건물)을 공격할 때, 상대 전장에 공격자 본인을 제외한 살아 있고 영향 가능한 소환물이 1기 이상 있으면 발동해 원래 공격을 취소하고 그중 1기를 무작위 공격한다. 일반 전투 규칙(근거리 반격·연타·관통·쉴더·비행 반감·은신 치명타·처치·마스터 패배)을 그대로 적용한다.

## 2026-11-28 추가 카드 상세 (4종)

### A-113 (`A-113`)
- 기본 분류: 과학 문명 · 유닛(`Unit`) · 커먼 · 종족 `Robot`(기계) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 전력 5 / 능력치: ATK 40 / HP 30 / 방어 0/0 / 근거리 · 물리 / 이동 가능
- 특수효과: `관통, 전력소모:1` (`hasPiercing: true`, `isScience: true`, `sciencePowerUpkeep: 1`) / 강화: 표준(2026-12-11 누적 ATK·HP +1/+2/+3 → Lv.3 46/36)
- 보드 스프라이트 / Animator / VFX: `Assets/Unit/A-113/` (`Idle`/`Run`/`Attack`/`Death`/`BeAttacked`, `A-113.controller`), 관통/단일 화염포 VFX(`A113FlamethrowerVfx`)

### R-320 (`R-320`)
- 기본 분류: 과학 문명 · 유닛(`Unit`) · 커먼 · 종족 `Robot`(기계) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 전력 4(2026-12-06, 이전 3) / 능력치: ATK 3 / HP 10(2026-12-06, 이전 20) / 방어 0/0 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 특수효과: `액티브: 1턴에 1번, 같은 열의 기계 종족의 체력을 20 회복한다` / 강화: 표준(2026-12-11 누적 ATK·HP +1/+2/+3 → Lv.3 9/16; 회복량 20 고정)
- 발동·연출: 자신의 Main 턴에 같은 열 반대 행에 생존·효과 적용 가능한 아군 `Robot` 유닛이 있을 때 발동(2026-12-06부터 자원 소모 없음, 자원 변동 기록 없음). `R-320`이 대상 기계 유닛 왼쪽으로 이동해 `Repair` 애니메이션을 재생하고 HP를 20 회복한 뒤 원래 타일로 복귀한다.
- 보드 스프라이트 / Animator: `Assets/Unit/R-320/` (`Idle`/`Run`/`Attack`/`BeAttacked`/`Death`/`Repair`, `R-320.controller`). 카드 일러스트 `CardArtwork/R-320.png`에는 이전 비용 3·`전력 1 소모` 문구가 인쇄돼 있어 사용자 교체 필요(2026-12-06).

### 정찰 드론 (`ScoutDrone`)
- 기본 분류: 과학 문명 · 유닛(`Unit`) · 커먼 · 종족 `Robot`(기계) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 전력 2 / 능력치: ATK 10 / HP 10 / 방어 0/0 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 효과: `내 턴 시작 시 드로우+1` (생존·비망각·비봉인 상태의 정찰 드론마다 턴 시작 시 추가 드로우 1장, 비차단 `Scan` 애니메이션 재생)
- 특수효과: `비행` (2026-12-03 추가, `hasFlying: true`. 비행이 없는 근접 유닛의 일반 공격 피해 절반, 전열 차단 무시·차단 안 함)
- 강화: 가능(2026-12-11부터 표준 ATK·HP +1/+2/+3 누적 → Lv.3 16/16; 이전 체력 전용)
- 보드 스프라이트 / Animator: `Assets/Unit/ScoutDrone/` (`Idle`/`Run`/`Attack`/`BeAttacked`/`Death`/`Scan`, `ScoutDrone.controller`)

### 기가 팩토리 (`GigaFactory`)
- 기본 분류: 과학 문명 · 건물(`Building`) · 레어 · 종족 없음(건물) · 덱 빌딩 On · 랜덤 카드 보상 On · 네이티브 카탈로그 포함
- 비용: 전력 3 / 능력치: ATK 0 / HP 20 / 방어 0/0 / 일반 공격 불가 / 이동 불가 / 전력 소모 없음
- 특수효과: `액티브: 1턴에 1번, 내 전장의 기계족 유닛을 선택한다. 선택한 유닛 카드를 얻는다.`
- 강화: 가능(건물 HP Lv.1 +1, Lv.2 +2, Lv.3 +3 누적 → Lv.3 0/26)
- 발동 조건·처리: 자신의 Main 턴에 내 전장의 생존·효과 적용 가능한 `Robot` 유닛이 1기 이상 있어야 대상 선택에 진입하며, 없으면 거절된다(2026-12-07부터 자원 소모 없음, 이전 전력 1). 선택한 기계 유닛의 `CardId`를 손패에 복사한다(전장 버프 제외, 본인 강화 레벨만 적용).
- 보드 스프라이트 / Animator: `Assets/Building/GigaFactory/` (`Idle`/`BeAttacked`/`Death`, `GigaFactory.controller`), 카드 이미지 `Assets/Project333/Resources/Project333/CardArtwork/GigaFactory.png`

## 2026-11-28~12-03 추가 카드 상세 (12종)

2026-12-08에 `cards.json`과 각 카드 Rules 코드 기준으로 추가했다. 강화는 모두 표준(2026-12-11 누적 ATK·HP +1/+2/+3)이다.

<a id="card-unicorn"></a>
### 유니콘 (`Unicorn`)
- 기본 분류: 판타지 · 유닛(`Unit`) · 레어 · 종족 `Beast`(야수) · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-11-28
- 비용: 마나 4 / 능력치: ATK 20 / HP 30 / 방어 0/0 / 근거리 · 마법 / 이동 가능 / 전력 소모 없음
- 특수효과: 관통(`hasPiercing: true`). 마법 속성 근거리 공격이며 관통 판정은 [특수효과 상세](special_effects.md)의 공통 규칙을 따른다.
- 효과: 없음
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 26/36)
- 자산: `CardArtwork/Unicorn.png`, `Assets/Unit/Unicorn/`

```json
{
  "id": "Unicorn",
  "displayName": "유니콘",
  "definitionType": "Unit",
  "races": [
    "Beast"
  ],
  "rarity": "Rare",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 4
  },
  "effectText": "",
  "specialEffectText": "관통",
  "attackType": "Melee",
  "damageType": "Magic",
  "attack": 20,
  "health": 30,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true,
  "hasPiercing": true,
  "isScience": false,
  "sciencePowerUpkeep": 0
}
```

<a id="card-orcwarchief"></a>
### 오크 대족장 (`OrcWarchief`)
- 기본 분류: 판타지 · 유닛(`Unit`) · 유니크 · 종족 `Orc`(오크) · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-11-28
- 비용: 마나 8 / 능력치: ATK 60 / HP 70 / 방어 10/10 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 특수효과: 불굴(`hasEndure: true`, 특수효과 문구 `불굴`, 2026-12-02 한글 표기).
- 효과: `내 전장의 모든 오크족들의 공격력+30` — 살아 있고 효과가 억제되지 않은(망각·방전·봉인 아님) 오크 대족장마다 같은 전장의 오크(`Orc`) 종족 유닛(자신 포함)에 출처별 ATK +30을 중첩 부여한다. 출처가 사망·퇴장·억제되면 그 출처의 +30만 제거한다. 봉인된 오크는 새 오라를 받지 않는다. 처리: `OrcWarchiefRules`, `BoardState` 종족 오라 정리(`ReconcileOrcWarchiefAuras`).
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 66/76)
- 자산: `CardArtwork/OrcWarchief.png`, `Assets/Unit/OrcWarchief/`

```json
{
  "id": "OrcWarchief",
  "displayName": "오크 대족장",
  "definitionType": "Unit",
  "races": [
    "Orc"
  ],
  "rarity": "Unique",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 8
  },
  "effectText": "내 전장의 모든 오크족들의 공격력+30",
  "specialEffectText": "불굴",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 60,
  "health": 70,
  "physicalDefense": 10,
  "magicDefense": 10,
  "canMove": true,
  "hasEndure": true
}
```

<a id="card-orcshaman"></a>
### 오크 주술사 (`OrcShaman`)
- 기본 분류: 판타지 · 유닛(`Unit`) · 언커먼 · 종족 `Orc`(오크) · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-11-28
- 비용: 마나 4 / 능력치: ATK 20 / HP 20 / 방어 0/10 / 원거리 · 마법 / 이동 가능 / 전력 소모 없음
- 특수효과: 없음
- 효과: `내 전장의 오크족들의 체력+10` — 살아 있고 효과가 억제되지 않은 오크 주술사마다 같은 전장의 오크 종족 유닛(자신 포함)에 출처별 최대·현재 HP +10을 중첩 부여한다. 출처가 사라지면 그 출처의 최대·현재 HP +10을 함께 되돌린다. 봉인된 오크는 새 오라를 받지 않는다. 처리: `OrcShamanRules`, `ReconcileOrcShamanAuras`.
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 26/26)
- 자산: `CardArtwork/OrcShaman.png`, `Assets/Unit/OrcShaman/`

```json
{
  "id": "OrcShaman",
  "displayName": "오크 주술사",
  "definitionType": "Unit",
  "races": [
    "Orc"
  ],
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 4
  },
  "effectText": "내 전장의 오크족들의 체력+10",
  "specialEffectText": "",
  "attackType": "Ranged",
  "damageType": "Magic",
  "attack": 20,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 10,
  "canMove": true
}
```

<a id="card-mimic"></a>
### 미믹 (`Mimic`)
- 기본 분류: 판타지 · 유닛(`Unit`) · 커먼 · 종족 없음 · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-11-28
- 비용: 마나 1 / 능력치: ATK 30 / HP 30 / 방어 0/0 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 특수효과: 없음
- 효과: `파괴될 시, 상대에게 골드+1` — 미믹이 사망·파괴되면 상대가 전투 골드 1을 얻는다(`BattleResourceChangeEvent`). 사망 효과 묶음(유산과 같은 처리 순서)에서 처리하며, 망각·방전·봉인으로 효과가 억제된 미믹은 지급하지 않는다. 처리: `MimicRules`, `OccupantDestructionService`.
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 36/36)
- 자산: `CardArtwork/Mimic.png`, `Assets/Unit/Mimic/`

```json
{
  "id": "Mimic",
  "displayName": "미믹",
  "definitionType": "Unit",
  "races": [],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 1
  },
  "effectText": "파괴될 시, 상대에게 골드+1",
  "specialEffectText": "",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 30,
  "health": 30,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-orge"></a>
### 오우거 (`Orge`)
- 기본 분류: 판타지 · 유닛(`Unit`) · 커먼 · 종족 없음 · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-11-28
- 비용: 마나 4 / 능력치: ATK 30 / HP 50 / 방어 0/0 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 특수효과: 없음
- 효과: 없음. CardId 철자는 데이터 그대로 `Orge`를 유지한다.
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 36/56)
- 자산: `CardArtwork/Orge.png`, `Assets/Unit/Orge/`

```json
{
  "id": "Orge",
  "displayName": "오우거",
  "definitionType": "Unit",
  "races": [],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 4
  },
  "effectText": "",
  "specialEffectText": "",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 30,
  "health": 50,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-troll"></a>
### 트롤 (`Troll`)
- 기본 분류: 판타지 · 유닛(`Unit`) · 커먼 · 종족 없음 · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-11-28
- 비용: 마나 6 / 능력치: ATK 40 / HP 60 / 방어 10/0 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 특수효과: 없음
- 효과: 없음
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 46/66)
- 자산: `CardArtwork/Troll.png`, `Assets/Unit/Troll/`

```json
{
  "id": "Troll",
  "displayName": "트롤",
  "definitionType": "Unit",
  "races": [],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 6
  },
  "effectText": "",
  "specialEffectText": "",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 40,
  "health": 60,
  "physicalDefense": 10,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-salamander"></a>
### 샐러맨더 (`Salamander`)
- 기본 분류: 판타지 · 유닛(`Unit`) · 커먼 · 종족 `Beast`(야수) · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-11-28
- 비용: 마나 3 / 능력치: ATK 30 / HP 30 / 방어 0/0 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 특수효과: 없음
- 효과: 없음
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 36/36)
- 자산: `CardArtwork/Salamander.png`, `Assets/Unit/Salamander/`

```json
{
  "id": "Salamander",
  "displayName": "샐러맨더",
  "definitionType": "Unit",
  "races": [
    "Beast"
  ],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 3
  },
  "effectText": "",
  "specialEffectText": "",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 30,
  "health": 30,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-frost"></a>
### 프로스트 (`Frost`)
- 기본 분류: 판타지 · 유닛(`Unit`) · 언커먼 · 종족 `Elemental`(정령) · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-11-30
- 비용: 마나 3 / 능력치: ATK 10 / HP 40 / 방어 0/0 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 특수효과: 없음
- 효과: `상대에게 피해를 입힌 후, 2턴 동안 빙결시킨다.` — 일반 공격과 반격으로 실제 HP 피해(>0)를 입힌 각 대상(유닛·건물·마스터, 쉴더·초과분·관통 수령자 포함)에 빙결을 전역 턴 종료 2회 부여한다(`FrostRules.FreezeTurnEnds = 2`; 기존 빙결 규칙대로 중첩 시 큰 값 유지, 봉인 대상 제외). 처리: `AttackService.ResolveAttackHit` → `FrostRules.ApplyOnHitFreeze`. [전투 규칙](battle_rules.md)
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 16/46)
- 자산: `CardArtwork/Frost.png`, `Assets/Unit/Frost/`

```json
{
  "id": "Frost",
  "displayName": "프로스트",
  "definitionType": "Unit",
  "races": [
    "Elemental"
  ],
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 3
  },
  "effectText": "상대에게 피해를 입힌 후, 2턴 동안 빙결시킨다.",
  "specialEffectText": "",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 10,
  "health": 40,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-ignis"></a>
### 이그니스 (`Ignis`)
- 기본 분류: 판타지 · 유닛(`Unit`) · 언커먼 · 종족 `Elemental`(정령) · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-11-30
- 비용: 마나 3 / 능력치: ATK 45 / HP 20 / 방어 0/0 / 근거리 · 마법 / 이동 가능 / 전력 소모 없음
- 특수효과: 없음
- 효과: 없음
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 51/26)
- 자산: `CardArtwork/Ignis.png`, `Assets/Unit/Ignis/`

```json
{
  "id": "Ignis",
  "displayName": "이그니스",
  "definitionType": "Unit",
  "races": [
    "Elemental"
  ],
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Fantasy",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "mana": 3
  },
  "effectText": "",
  "specialEffectText": "",
  "attackType": "Melee",
  "damageType": "Magic",
  "attack": 45,
  "health": 20,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-kraken"></a>
### 크라켄 (`Kraken`)
- 기본 분류: 중립 · 유닛(`Unit`) · 언커먼 · 종족 `Beast`(야수) · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-12-01
- 비용: 골드 4 / 능력치: ATK 40 / HP 50 / 방어 0/0 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 특수효과: 없음
- 효과: 없음. 공격 시 분리된 하얀 공격 이펙트(`AttackEffect.png`)를 별도 VFX로 재생한다.
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 46/56)
- 자산: `CardArtwork/Kraken.png`, `Assets/Unit/Kraken/`

```json
{
  "id": "Kraken",
  "displayName": "크라켄",
  "definitionType": "Unit",
  "races": [
    "Beast"
  ],
  "rarity": "Uncommon",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Neutral",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "gold": 4
  },
  "effectText": "",
  "specialEffectText": "",
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 40,
  "health": 50,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-flyingeye"></a>
### 플라잉 아이 (`FlyingEye`)
- 기본 분류: 중립 · 유닛(`Unit`) · 커먼 · 종족 없음 · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-12-02, 능력치 2026-12-03 10/10 → 12/12
- 비용: 골드 2 / 능력치: ATK 12 / HP 12 / 방어 0/0 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 특수효과: 비행(`hasFlying: true`, 특수효과 문구 `비행`).
- 효과: `내 턴 시작 시 카드 1장 드로우` — 정찰 드론과 같은 턴 시작 추가 드로우(`TurnStartService`, 기본 드로우 뒤). 망각·방전·봉인 중에는 발동하지 않는다. 처리: `FlyingEyeRules`.
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 18/18)
- 자산: `CardArtwork/FlyingEye.png`, `Assets/Unit/FlyingEye/`

```json
{
  "id": "FlyingEye",
  "displayName": "플라잉 아이",
  "definitionType": "Unit",
  "races": [],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Neutral",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "gold": 2
  },
  "effectText": "내 턴 시작 시 카드 1장 드로우",
  "specialEffectText": "비행",
  "hasFlying": true,
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 12,
  "health": 12,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-flyingeyes"></a>
### 플라잉 아이즈 (`FlyingEyes`)
- 기본 분류: 중립 · 유닛(`Unit`) · 커먼 · 종족 없음 · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-12-02, 능력치 2026-12-03 30/30 → 35/35
- 비용: 골드 4 / 능력치: ATK 35 / HP 35 / 방어 0/0 / 근거리 · 물리 / 이동 가능 / 전력 소모 없음
- 특수효과: 비행(`hasFlying: true`, 특수효과 문구 `비행`).
- 효과: `내 턴 시작 시 카드 2장 드로우` — 플라잉 아이와 같은 경로로 2장을 추가 드로우한다. 처리: `FlyingEyesRules`.
- 강화: 가능(표준(2026-12-11): Lv.1 ATK +1·HP +1, Lv.2 ATK +2·HP +2, Lv.3 ATK +3·HP +3 (누적 Lv.3 총 ATK +6 / HP +6) → Lv.3 41/41)
- 자산: `CardArtwork/FlyingEyes.png`, `Assets/Unit/FlyingEyes/`

```json
{
  "id": "FlyingEyes",
  "displayName": "플라잉 아이즈",
  "definitionType": "Unit",
  "races": [],
  "rarity": "Common",
  "includeInDraft": true,
  "includeInRewards": true,
  "affiliation": "Neutral",
  "chargeTileFootprint": "OneByOne",
  "cost": {
    "gold": 4
  },
  "effectText": "내 턴 시작 시 카드 2장 드로우",
  "specialEffectText": "비행",
  "hasFlying": true,
  "attackType": "Melee",
  "damageType": "Physical",
  "attack": 35,
  "health": 35,
  "physicalDefense": 0,
  "magicDefense": 0,
  "canMove": true
}
```

<a id="card-froststorm"></a>
### 서리폭풍 (`FrostStorm`)
- 기본 분류: 판타지 · 마법(`ScriptedSpell`) · 레어 · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-12-26
- 비용: 마나 8(부족 시 전투 골드 1:1 대체) / 사용 대상: 대상 없음(위로 드래그 즉시 사용) / 피해 없음 / 효과 수치: 0
- 효과: `프로스트를 3마리 소환한다.` — 내 전장의 빈 타일(1칸 이상일 때 사용 가능, 0칸 불가)에 전열 우선(`row 0` 0→4열 → `row 1` 0→4열)으로 프로스트(`Frost`)를 최대 3마리 소환한다. 마법 효과 소환이므로 상대의 `트랩-서먼 트랩`은 발동하지 않는다. 처리: `FrostStormRules`, `SpellService.CastFrostStorm`.
- 강화: 가능(레벨업마다 효과 수치(=소환되는 프로스트들의 강화 레벨) +1 → Lv.0 `0` [10/40], Lv.1 `1` [11/41], Lv.2 `2` [13/43], Lv.3 `3` [16/46]; 소유한 `Frost` 카드 레벨과 무관하게 서리폭풍 강화 레벨을 따름)
- 자산: `Cards/FrostStorm.asset`, `CardArtwork/FrostStorm.png`

```json
{
  "id": "FrostStorm",
  "displayName": "서리폭풍",
  "definitionType": "ScriptedSpell",
  "rarity": "Rare",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": true,
  "cost": {
    "mana": 8
  },
  "effectText": "프로스트를 3마리 소환한다.",
  "effectAmount": 0,
  "damage": 0,
  "damageType": "None",
  "effectId": "frost_storm"
}
```

<a id="card-supereruption"></a>
### 대분화 (`Supereruption`)
- 기본 분류: 판타지 · 마법(`ScriptedSpell`) · 레어 · 덱 빌딩 On · 랜덤 카드 보상 On · 사용자 확정 2026-12-26
- 비용: 마나 8(부족 시 전투 골드 1:1 대체) / 사용 대상: 대상 없음(위로 드래그 즉시 사용) / 피해 없음 / 효과 수치: 0
- 효과: `이그니스를 3마리 소환한다.` — 내 전장의 빈 타일(1칸 이상일 때 사용 가능, 0칸 불가)에 전열 우선(`row 0` 0→4열 → `row 1` 0→4열)으로 이그니스(`Ignis`)를 최대 3마리 소환한다. 마법 효과 소환이므로 상대의 `트랩-서먼 트랩`은 발동하지 않는다. 처리: `SupereruptionRules`, `SpellService.CastFrontRowUnitSummonSpell`.
- 강화: 가능(레벨업마다 효과 수치(=소환되는 이그니스들의 강화 레벨) +1 → Lv.0 `0` [45/20], Lv.1 `1` [46/21], Lv.2 `2` [48/23], Lv.3 `3` [51/26]; 소유한 `Ignis` 카드 레벨과 무관하게 대분화 강화 레벨을 따름)
- 자산: `Cards/Supereruption.asset`, `CardArtwork/Supereruption.png`

```json
{
  "id": "Supereruption",
  "displayName": "대분화",
  "definitionType": "ScriptedSpell",
  "rarity": "Rare",
  "affiliation": "Fantasy",
  "chargeTileFootprint": "None",
  "includeInDraft": true,
  "includeInRewards": true,
  "cost": {
    "mana": 8
  },
  "effectText": "이그니스를 3마리 소환한다.",
  "effectAmount": 0,
  "damage": 0,
  "damageType": "None",
  "effectId": "supereruption"
}
```
