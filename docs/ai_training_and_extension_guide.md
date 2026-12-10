# After333 AI 고도화 총정리 및 신규 카드 추가·재학습 가이드

최종 갱신: **2026-12-08 KST** (기준 모델: **Gen 29**, 패키지 F Residual+BCE+LearnedMulligan `184/44/48`차원, 수정 42덱 + 3계층 혼합 드래프트 55/25/20, 누적 자가대국 **46,000판**).  
이 문서는 지금까지 수행한 AI 전면 개편(Phase 1 → Phase 2 → 패키지 A·B·C·D → 1.5단계 핫픽스 → 2단계 패키지 E)의 최종 구조와 실전 교훈을 정리하고, **향후 신규 카드가 대량 추가되었을 때 AI 전술 연동 → 덱 갱신 → 실유저 익명 드래프트 덱 추출 → 신경망 재학습 → 검증·승격까지 그대로 반복할 수 있도록 만든 실무 런북**이다.

세부 날짜별 검증 이력은 [pve_ai.md](pve_ai.md), 고정 42덱 구성은 [pve_ai_decks.md](pve_ai_decks.md)를 참고한다.

---

## 1. 현재 AI 아키텍처 한눈에 보기 (Gen 29 기준)

```mermaid
flowchart TD
    A["전투 시작: AiMulliganPolicy + Mulligan MLP<br/>(48->48->1, 32개 부분집합 + 잔여 28장 덱 분포 전수 평가)"] --> B["매 결정 시작: AiBattleStateCopy<br/>(상대 손패·덱·트랩 완전 은닉, 공개 무덤 유지)"]
    B --> C{"턴 플랜 캐시 일치?<br/>(PositionKey + Hand/Active GUID)"}
    C -- "Hit (~42%, ~0.15ms)" --> Z["캐시된 다음 명령 즉시 실행"]
    C -- "Miss" --> D["1단계: AiLethalSolver<br/>(Depth 8 반복심화, 24ms/20% 격리 예산)"]
    D -- "킬각 발견" --> Z2["킬각 첫 명령 실행 + 잔여 캐시"]
    D -- "미발견" --> E["2단계: Beam Search (Depth 5 x Beam 6)<br/>잔여 예산 기준 Depth 비율 + Depth 1 최소 1확장 보장<br/>Policy Prior (44->48->1) + DiverseBeam + 전역 Transposition"]
    E --> F["상태 평가 (Hybrid)<br/>AiPositionEvaluator (시한폭탄 연쇄·공개 문명 위협·트랩 유보) +<br/>Value MLP (184->128->128 Res0.5->1, x160)"]
    F --> G["3단계: 2-Ply 상대 응수 (Top-6, EndTurn 공정 선평가)<br/>AiOpponentReplyEvaluator (폭 2 미니 빔)<br/>보드 킬(-500k) + 블런더(w=0.40) + Reply Value(x65)"]
    G --> H["최적 첫 명령 반환 + 완성 턴 캐시<br/>(종료 직전 장판 탈출 확인 · 같은 턴 장판 재진입 차단)"]
```

### 핵심 구성 파일

| 영역 | 파일 경로 | 역할 |
| --- | --- | --- |
| **탐색·캐시·옵션** | `Assets/Project333/Runtime/Application/Services/AiDecisionService.cs` | `AiSearchOptions`, Depth 5×Beam 6 탐색, Depth≥2 `DiverseBeam`, 전역 Transposition, 턴 플랜 캐시, Policy 정렬, 자가대국 온도 스케줄 |
| **후보 생성·시퀀싱** | `Assets/Project333/Runtime/Application/Services/AiActionGenerator.cs` | 공격/소환/마법/트랩/액티브/이동 생성, `SelectStrategicPlacementTiles` 타일 압축, `ComputeAttackPriority` 정확 피해·2타 정렬, 시퀀싱 우선순위 |
| **상태 평가** | `Assets/Project333/Runtime/Application/Services/AiPositionEvaluator.cs` | 마스터 HP 구간, 생산자/원거리/후열 보호, `KnownOwnTrapValue`, `EvaluateExtendedCardTraits`, 장판+이동불가, `BigFinisherReadinessValue`, 공개 광역 분산 |
| **이동 정책** | `Assets/Project333/Runtime/Application/Services/AiMovementPolicy.cs` | 후열 보호 이동, 장판 강제 탈출, `PowerSatellite` 유지비 면제 진입, `BlueDragon` 조준, `R-320` 수리 정렬, 마스터 전열 차단 |
| **킬각 탐색** | `Assets/Project333/Runtime/Application/Services/AiLethalSolver.cs` | Depth 8 반복심화 확정 킬(직공·마법·파괴 연쇄·`CryoGrenade`/`EMP` 전열 무력화·`Flashbang`·자원 램프·손패 `RedDragon`) |
| **2-Ply 상대 응수** | `Assets/Project333/Runtime/Application/Services/AiOpponentReplyEvaluator.cs` | 폭 2 미니 빔 공개 보드 응수, 합동 점사 킬각 탐지, 불굴/불사조 2타 셋업, 상대 `BlueDragon` 조준 이동 예측 |
| **시뮬레이터·은닉** | `Assets/Project333/Runtime/Application/Services/AiBattleSimulation.cs`, `AiBattleStateCopy.cs` | 공통 전투 규칙 독립 복사본 실행, 확정 행동 1-샘플 고속화, 상대 비공개 영역 마스킹, `PositionKey` |
| **멀리건·강화 정책** | `Assets/Project333/Runtime/Application/Services/AiMulliganPolicy.cs`, `AiUpgradeLevelPolicy.cs` | 오프닝 5장 교체(커브·콤보·전력·필러/생산자 균형), 골드 던전 플레이어 덱 평균 강화 레벨 내림(Lv.0~3) / 일반 전투 플레이어 덱 평균 + 5승마다 +0.125(최대 +0.75) 목표 평균을 Lv.0~3 비율 분배 |
| **신경망 특징·추론** | `Assets/Project333/Runtime/Application/Services/AiStateFeatureExtractor.cs`, `AiNeuralValueModel.cs` | 무할당 `184`차원 상태·`44`차원 상황 조건부 행동 특징, 순수 C# 9.0 Residual+LeakyReLU 추론기(`88/112/136/176/184`·`16/28/44` 하위호환) |
| **학습된 모델 자산** | `Assets/Project333/Resources/Project333/Data/ai_value_model.json` | 클라이언트(Unity Resources) + 서버(`Data/ai_value_model.json` 빌드 자동 복사) 공용 모델(현 **Gen 29**, 393.8 KB, `184/44/48`차원) |
| **서버 동시성·덱** | `Server/Project333.PvpServer/BattleSessions/AiConcurrencyGate.cs`, `Data/pve_ai_decks.json` | 부하별 3단계 예산(Normal `140ms/160/65`, Moderate `80ms/130/50`, Peak `45ms/95/0`), 고정 42덱 |
| **자가대국 트레이너** | `Server/Project333.AiTrainer/{Program,SelfPlayGameRunner,NeuralMlpTrainer,DraftDeckPool}.cs` | 3계층 혼합 드래프트(55/25/20, `--player-decks`) + League Self-Play, 턴 종료 전용 2배 대칭 증강, 탐색 증류 대조 정책, Residual+BCE AdamW, Early Stopping |
| **오프라인 검증기** | `Server/Project333.AiChecks/{Program,AiOverhaulBenchmarkChecks,PveAiDeckChecks}.cs` | `--ai-benchmark-only`(240판), `--mulligan-ab-only`(200판 학습형 vs 휴리스틱 멀리건 단독 A/B), `--deck-balance-only`(504판), `--loss-audit`(228판), `--replay-losses`(Suite A~D 156판), `--real-meta-audit`(336판 42덱 순위 vs 실유저 18덱), `--pve-ai-decks-only`, `--opening-gold-only` |

---

## 2. 지금까지의 AI 고도화 진화 이력 (Gen 0 → Gen 29)

| 단계 | 작업 ID | 핵심 개선 내용 | 주요 실측 지표 |
| --- | --- | --- | --- |
| **구 3-Beam (Baseline)** | 2026-09 | Depth 3 × Beam 5, 2-샘플, 킬각 솔버/멀리건/2-Ply/신경망 없음 | 기준선 (턴당 ~30~44ms) |
| **Phase 1 전면 개편** | `AG-20261206-01` | 1-샘플 고속화, Depth-8 킬각 솔버, 2-Ply 보드킬 방어, 오프닝 멀리건, 모드별 AI Lv.1~3, `AiConcurrencyGate` | vs 구 AI **53.0%** (신규 60.0%), 턴당 39.4ms |
| **Phase 2 신경망 (Gen 3→4)** | `AG-20261207-02`, `06` | `88→96→48→1` Value + `16→24→1` Policy, 42덱 6,000판 자가대국, Dropout/WeightDecay | vs 구 AI **59.5%** (아레나 64%), `valAcc 75.6%`, `valMSE 0.3159` |
| **1단계·전술·발전위성 (Gen 9)** | `AG-20261208-01~05` | `112→128→64→1`, 장판+이동불가, 전술 이동(`BlueDragon`/`R-320`/마스터 차단), 시퀀싱, `PowerSatellite` 조건부 시너지, 8,000판 재학습 | vs 구 AI **61.7%** (아레나 67%), vs Phase-1 **60.8%**, `valMSE 0.2672`, 턴당 45~51ms |
| **패키지 A (탐색·2-Ply·캐시)** | `AG-20261208-06` | 2-Ply 블런더 가드 활성화(`w=0.40`, 은신 2배 정확 피해), 전략 타일 압축 + Depth 5, 턴 캐시 정상화(`~3%→37.4%`), 킬각(`Cryo`/`EMP`/`RedDragon`), 거시 평가 | vs 구 AI **64.2%** (신규 70.8%), vs Phase-1 **65.0%**, 턴당 **25.9~30.3ms**(-41%), 504판 `StdDev 11.3%` |
| **패키지 B (Gen 13 · 136/28)** | `AG-20261208-07` | 턴 종료 전용+2배 대칭 증강, 탐색 증류 대조 `28→32→1` Policy, 136차원 카드 정체성 + LeakyReLU 0.05 + Early Stopping, 8,000판, 블렌드 `160/65` | vs Gen 9 **55.0%**, vs Phase-1 **71.7%** (역대 최고), 캐시 **41.0%**, median **0.13ms**, `policySignAcc 72.7%` |
| **패키지 C (감사·2-Beam·기계)** | `AG-20261208-08` | 로봇 합체 AI 전면 제거, `--loss-audit` 도입, Depth≥2 `DiverseBeam` + 전역 Transposition, **2-Beam 상대 응수**, `PowerPlant` `-6.0` 버그 교정 + 과학 브리지 + `SummonTrap` 유보 + 공개 광역 분산 + 콤보 멀리건 | Audit vs Legacy **56.7%→64.2%**(+7.5%p), 기계 **38.0%→42.6%**(+4.6%p), `ppUnused -78%`, 504판 `StdDev 11.1%` |
| **패키지 D (Gen 18 · Phase-3)** | `AG-20261208-09` | **176차원 공간 열 대치 특징** + **44차원 상황 조건부 Policy(`44→48→1`)** + **Residual Skip(`128→128[Res 0.5]`) + BCE 손실** + **League Self-Play(70/20/10)** + 턴별 온도 스케줄, 8,000판 | **`valAcc 77.4%`**(+1.7%p), **`policySignAcc 74.2~74.7%`**(+1.5%p), vs 강화 Phase-1 **69.2%**, Audit vs Legacy **65.8%**, vs Legacy `140/55` **66.7%**(아레나 **75.0%**), **6테마 `43.5%~54.2%`(격차 10.7%p, 기계 43.5%)** |
| **1단계 기보 분석 & 1.5단계 핫픽스** | `AG-20261208-10`, `11` | `--replay-losses` 포렌식 분석기 도입; 킬각 vs Depth 1 기아 절벽 해소, 2-Ply `EndTurn` 공정 선평가, 같은 턴 장판 재진입 차단, `TimedBomb`+`NuclearPowerPlant` 연쇄 예측, 트랩 유보·후반 램프 감가 | Suite A **60%→75%**, Suite B **60%→72.5%**, Audit Cohort 1 **70.0%**(+4.2%p), `TRAP_UNAFFORDABLE` -72.9%, `EMPTY_TURN_STARVED` **0건** |
| **2단계 패키지 E (Gen 23 · 184/44)** | `AG-20261208-12` | **184차원 공개 위협 특징(`[176..183]`)** + 상대 공개 문명(`Gu`/`Nuclear`/`Meteor`) 방어 가드 + **3계층 혼합 드래프트 자가대국(고정 42덱 55% · 실확률 시뮬레이션 드래프트 25% · 실유저 익명 12/4+ 5승+ 18덱 20%)**, 8,000판, 정적 vs 동적 블렌드 A/B (`160/65 dyn=OFF` 승) | **`policySignAcc 75.0%`**(역대 최고), `valAcc 76.9%`(다문명 혼합 분포), **vs Gen 18 54.0%(54-46)**, **vs 구 AI 66.7%(Suite A 77.5% 역대 최고)**, **vs 핫픽스 Phase-1 66.7%(+10.0%p)**, 캐시 **42.1%** |
| **Suite D 전술/멀리건 4건 개선** | `AG-20261208-13` | `--real-meta-audit` 추가; 드로우 엔진 최우선 제거, `Red/Blue/GreenDragon`·`Meteor` 실비용 교정 + 무림 `Qi` 피니셔 조건부 절약, `Turn>=17`/`만년설삼` 램프 감가, 오프닝 반응형 트랩 멀리건 교체 | **vs 구 AI 72.5%**(구 42덱 역대 최고), Suite B **75.0%**, 기계 **35.2%→42.6%**, `LateRamp(T16+)` **-41%** |
| **수정 42덱 4차 + Gen 28 (44,400판)** | `AG-20261208-14` | 사용자 편집 42덱(39덱 드로우·커브 보강) 반영 + 전술 수정 4건 상태에서 3계층 혼합(55/25/20) **8,000판 League 재학습(Gen 24→28, `32.6분`)**, 정적 `160/65 dyn=OFF` 유지 | **`valMSE 0.2661` · `valAcc 77.7%`**(역대 최고), **Audit Cohort 1 73.3%**(역대 최고, +9.1%p), **vs 구 AI 69.2%**(카탈로그 68.1%), **vs Phase-1 카탈로그 70.8%**, **Suite D 30.6%→44.4%**, 턴당 **31~40ms** |
| **3단계 패키지 F (Gen 29 · 184/44/48)** | `AG-20261208-15` | **학습형 멀리건 MLP(`48→48→1`, 32개 부분집합 + 잔여 28장 덱 분포 전수 평가)** + 전열 노출 마스터 후퇴/스왑 + 다음 턴 확정 킬각 피니셔 `+45~55` 유보 + `Turn>=22` 램프 하한 `0.15`, 8,000판 공동 학습 + Gen 28 풀버퍼 가치·정책망 결합 | **비대칭 440판 `69.8%`(역대 최고)**, **구 AI 280판 `72.9%`(역대 최고)**, **Cohort 1 `74.2%`(89-31 역대 최고)**, **Suite A `75.0%`·Suite C `70.0%`**, **분기 멀리건 `52.0%`**, **42덱 `StdDev 13.0%`(기계 40.3%)**, **실유저 336판 `32.7%`**, 캐시 **42.4%** |

---

## 3. 향후 신규 카드 대량 추가 시 AI 연동 체크리스트

새 카드가 추가되었을 때, **기본 공격·체력·방어력·기존 키워드(비행·은신·관통·속공·불굴·흡혈·쉴더·버서커·다단타격·복제·단순 자원 생산)는 공통 전투 규칙을 시뮬레이션하므로 AI가 자동으로 인식**한다.  
반면 아래 **7가지 유형의 신규 메커니즘**은 반드시 해당 지점을 함께 점검·연동해야 AI가 제 성능을 발휘한다.

### 3-1. 신규 카드 유형별 수정 지점 매트릭스

| 신규 카드 유형 | 필수 확인·수정 파일 | 구체적 작업 내용 |
| --- | --- | --- |
| **1. 새 Scripted Spell** (대상 지정/광역/버프/디버프/드로우/램프) | `AiActionGenerator.cs` (`AddScript`), `AiMulliganPolicy.cs`, `AiLethalSolver.cs`, `AiStateFeatureExtractor.cs` | 대상 합법성·우선순위 분기 추가(미추가 시 무대상 `else`로 떨어지거나 타겟 주문이 누락됨). 1턴 무효 주문이면 `ReactiveTurnOneEffects`에 등록. 킬각 기여(피해/전열 무력화/자원 가속) 시 `AiLethalSolver`에 추가 |
| **2. 새 액티브 효과 유닛/건물** | `ActiveEffectService.cs`, `AiActionGenerator.cs` (`Generate`, `GeneratePublicBoardActions`), `AiDecisionService.cs` | 대상 필요 여부와 무의미한 발동 차단 조건 등록. 자원을 만드는 액티브는 `103` 선행 우선순위 검토. 새로 소환된 같은 턴 액티브는 `CacheCommandSequence`의 `OccupantRuntimeId` 루트 검증으로 자동 보호됨 |
| **3. 새 타일 지속 장판 / 이동 불가 상태** | `AiPositionEvaluator.cs` (`IsPositionalTileHazard`, `EffectHitsCoord`), `AiMovementPolicy.cs` (`IsAiTileHazard`, `IsHazardEscapeCandidate`), `AiBattleSimulation.cs` (`HasOpponentTurnEndDamageRisk`) | 범위 밖 빈 타일 소환 금지·턴 종료 전 강제 탈출·장판 위 이동 불가 확정 피해(`0.48` 계수) 연동. 상대 턴 종료에 피해가 터지면 `HasOpponentTurnEndDamageRisk`에 등록 |
| **4. 새 위치/배치 시너지** (인접·같은 열·마주보는 열) | `AiActionGenerator.cs` (`SelectStrategicPlacementTiles`), `AiMovementPolicy.cs`, `AiPositionEvaluator.cs` (`EvaluateExtendedCardTraits`) | `SelectStrategicPlacementTiles`에서 시너지 타일이 동치 타일로 압축되어 잘리지 않게 `distinct = true` 조건 추가! 필요 시 이동 후보(`AiMovementPolicy`)와 배치 보너스 추가 |
| **5. 새 트랩** | `AiPositionEvaluator.cs` (`KnownOwnTrapValue`), `AiTrapTests.cs` | AI 자신이 장착한 트랩의 발동 자원 유보 가치 추가. **상대 트랩 정체·비용은 절대 참조 금지** (`HiddenTrapCount` 공개 개수만 사용) |
| **6. 새 고유지비 / 자원 변환 / 오라·종족 엔진** | `AiPositionEvaluator.cs` (`EvaluateExtendedCardTraits`, `BigFinisherReadinessValue`), `AiMulliganPolicy.cs` | 종족 오라·드로우 엔진·파괴 연쇄·고비용 피니셔(8코 이상)를 `EvaluateExtendedCardTraits`와 `BigFinisherReadinessValue`에 등록. 고유지비 유닛은 오프닝 멀리건 전력 공급원 가드 확인 |
| **7. 새 핵심 보스/아키타입 카드** (신경망 특징 확장 시) | `AiStateFeatureExtractor.cs`, `AiNeuralValueModel.cs`, `AiNeuralModelTests.cs` | 기존 핵심 슬롯에 합류시키거나(예: `[112..135]` 아키타입 그룹에 ID 추가 — **차원 변경 없이 즉시 재학습 가능!**), 완전히 새로운 축이면 인덱스 끝(`[176..]` 또는 행동 `[44..]`)에 추가 |

### 3-2. 실전에서 확인된 6가지 치명적 함정 (반드시 피할 것)

1. **`IsResourceProducer`에 비생산 시너지 카드를 넣지 않는다**  
   - `PowerSatellite`를 `IsResourceProducer`에 넣었을 때 빈 전장에 과다 설치하고 마스터를 전열로 빼는 부작용으로 기계 승률이 `38.9%`까지 추락했다. 직접 자원을 생산하지 않는 시너지 건물은 반드시 `EvaluateExtendedCardTraits`에서 조건부(첫 장 적정가 + 중복 급감 + 실제 면제/시너지 대상 기준 1회 가산)로 평가한다.
2. **자원 변환 액티브의 "자가 처벌"을 경계한다**  
   - `PowerPlant`의 `Gold > 0 ? 7 : 1`처럼 마지막 자원을 소비해 액티브를 쓰자마자 보드 평가가 `-6.0` 깎이면 AI가 액티브를 영구 포기한다(`ppUnused/g` 9배 악화 원인). 턴당 액티브 평가에는 `LastActiveEffectTurnNumber >= state.TurnNumber - 1`로 당턴 사용을 인정한다.
3. **`EvaluateForPlanning`에서 살아있는 `state.AI.Master.CurrentHp`를 직접 읽지 않는다**  
   - `AiOwnMasterHpBandTests`는 `ownMasterExposureHp`를 고정한 채 `AI.Master.CurrentHp`가 변해도 `EvaluateForPlanning`이 `1e-6` 이내로 불변할 것을 검증한다. 후반 감가 등 마스터 HP 의존 항은 반드시 고정된 `ownMasterExposureHp`를 사용하고, `ProducerHpValue`(`0.45`)는 스케일하지 않는다.
4. **기존 정확 수치 테스트(`AiTrapTests`, `AiOwnMasterHpBandTests`)의 조건을 존중한다**  
   - `AiTrapTests`는 `Player.Hand.Count == 0` 조건에서 `Return`/`Mirror`/`IronDome`/`ERA` 효용이 정확히 `8`/`28`일 것과 `InstallTrapCommand`의 손패 순서 유지를 검증한다. 신규 보너스는 `Player.Hand.Count >= 1` 조건이나 신규 트리거 분기(`EnemyUnitSummoned`)로 격리한다.
5. **신경망 특징 인덱스는 절대 중간 수정·삭제하지 않고 끝에만 추가(Append)한다**  
   - 기존 모델(`Gen 4/9/13/18`)을 `--warm-start`·`--league`·`--compare-prev`로 계속 비교·활용하려면 `[0..175]` 및 행동 `[0..43]` 인덱스를 비트 단위로 보존하고, 새 차원 상수를 `AiStateFeatureExtractor`와 `AiNeuralValueModel.FromJson` 허용 목록에 추가한다.
   - 추가 직후 `AiNeuralModelTests.FeatureExtractor_IsBoundedAndStrictlyInvariantToHiddenOpponentHandAndDeck`로 `[-1, +1]` 범위와 비공개 정보 완전 불변성을 먼저 통과시킨다.
6. **드래프트 비활성 카드는 AI 후보·덱에서 제외 유지**  
   - 로봇 합체(`RobotFusion`)는 2026-12-08 AI 행동 제거(AG-20261208-08) 뒤 같은 날 카드 자체가 삭제됐다(CC-20261208-03). 드래프트 비활성 카드는 AI 덱·후보에 편입하지 않는다.

---

## 4. 신규 카드 대량 추가 후 고정 AI 덱 갱신 절차

1. **[docs/pve_ai_deck_drafts.md](pve_ai_deck_drafts.md) 편집**: 새 카드를 반영해 덱 목록을 갱신한다(덱당 정확히 **33장**, 전설 최대 **1장**, 동일 비전설 최대 **3장**, `cards.json` 유효 ID만 사용).
2. **서버·문서 JSON 동기화**:
   - `Server/Project333.PvpServer/Data/pve_ai_decks.json`
   - `docs/pve_ai_deck_drafts.json`
   - `docs/pve_ai_decks.md` (덱 수/고유 카드 수/밸런스 요약)
3. **덱 유효성 즉시 확인**:
   ```powershell
   dotnet build .\Server\Project333.AiChecks\Project333.AiChecks.csproj -c Release -o .\TempBuild\AgentAiChecks --nologo
   dotnet .\TempBuild\AgentAiChecks\Project333.AiChecks.dll --pve-ai-decks-only
   ```
4. **재학습 전 진단 (`--loss-audit` & `--deck-balance-only`)**:
   - **반드시 신경망 재학습 전에** 먼저 504판 밸런스와 228판 패배 감사를 돌려본다!
   - 새 카드의 전술 버그(미사용 액티브, 방전 폭주, 트랩 불발, 특정 덱 15% 이하 추락)는 신경망으로 덮는 것보다 **코드 전술을 먼저 고친 뒤 재학습**해야 훨씬 빠르고 강해진다.

---

## 5. 신경망 재학습 전체 런북 (Step-by-Step)

신규 카드가 소수(1~5장) 추가된 경우 기존 `176/44` 차원을 유지한 채 `[112..135]` 아키타입 ID만 보강하고 바로 재학습할 수 있다. 대규모 확장(15~30장+, 신규 키워드/자원 체계 등)이라면 특징을 확장한 뒤 아래 절차를 따른다.

### Step 1. 현재 정식 모델 백업 (리그 풀 & 비교 기준 보존)

```powershell
Set-Location 'C:\Project_333'
Copy-Item '.\Assets\Project333\Resources\Project333\Data\ai_value_model.json' `
          '.\TempBuild\prev_ai_value_model_gen18.json' -Force
```

> 기존 백업(`prev_ai_value_model_gen4.json`, `gen9.json`, `gen13.json`, `gen18.json`)을 `--league` 풀에 남겨 두면 재학습 시 과거 스타일에 대한 망각(forgetting)을 막을 수 있다.

### Step 2. 3개 `.NET 8` 프로젝트 Release 빌드 & Unity 사전 검증

```powershell
dotnet build .\Server\Project333.PvpServer\Project333.PvpServer.csproj -c Release --artifacts-path .\TempBuild\AgentCheck --nologo
if ($LASTEXITCODE -ne 0) { throw 'PvpServer build failed.' }
dotnet build .\Server\Project333.AiChecks\Project333.AiChecks.csproj -c Release -o .\TempBuild\AgentAiChecks --nologo
if ($LASTEXITCODE -ne 0) { throw 'AiChecks build failed.' }
dotnet build .\Server\Project333.AiTrainer\Project333.AiTrainer.csproj -c Release -o .\TempBuild\AgentAiTrainer --nologo
if ($LASTEXITCODE -ne 0) { throw 'AiTrainer build failed.' }
```

특징 차원이나 모델 코드를 수정했다면, 재학습에 30분을 쓰기 전에 반드시 검증 사본(`C:\After333Validation`)에 수정 파일을 동기화하고 `AiNeuralModelTests`를 먼저 통과시킨다(약 30초).

### Step 1-B. (선택·권장) 운영 DB에서 익명 실유저 완성 33장 드래프트 덱 추출

고정 42덱 과적합을 해소하고 실제 인간 플레이어 메타(다문명 고효율 주문·드로우·램프 조합)에 AI를 적응시키려면, **신규 카드 추가 직후의 기준 날짜(`YYYY-MM-DD`, KST)** 이후 완성된 `wins >= 5` 33장 덱을 **읽기 전용 익명 JSON**으로 추출해 `TempBuild/`(Git 추적 제외)에 저장한다. **계정 ID·UUID·닉네임·로그 등 PII는 절대 포함하지 않는다.**

```powershell
# 운영 Lightsail에서 읽기 전용 SELECT만 실행 — 결과는 로컬 TempBuild/에만 저장(절대 커밋 금지)
$cutoffKst = '2026-12-04'  # 최신 대규모 카드 추가 이후 날짜로 교체
$minWins   = 5
$sql = @"
SELECT json_build_object(
  'cutoffKstDate', '$cutoffKst',
  'minWins', $minWins,
  'decks', COALESCE(json_agg(row_to_json(t) ORDER BY t.wins DESC), '[]'::json)
)
FROM (
  SELECT r.wins, r.deck_cards_json::json AS "cardIds"
  FROM runs r
  WHERE r.deck_completed = true
    AND r.wins >= $minWins
    AND (r.created_at AT TIME ZONE 'Asia/Seoul')::date >= DATE '$cutoffKst'
    AND jsonb_array_length(r.deck_cards_json::jsonb) = 33
) t;
"@
$sql | ssh after333-lightsail "sudo -u postgres psql -d project333_live -t -A -v ON_ERROR_STOP=1 -f -" |
    Out-File -Encoding utf8NoBOM ".\TempBuild\player_draft_decks_$($cutoffKst -replace '-','').json"
```

- `DraftDeckPool`은 로드 시 현행 `cards.json` 기준으로 **33장·`IncludeInDraft == true`·전설 ≤1·동일 비전설 ≤3·삭제 카드(`RobotFusion` 등) 배제**를 전수 검증하고 동일 덱을 중복 제거한 뒤, `weight = 1 + wins / 10` 가중치로 **20%** 비율로 자가대국에 투입한다(나머지 **55%** 고정 42덱 + **25%** `DraftRarityWeights` `66/20/10/4%` 3지선다 시뮬레이션 드래프트).

### Step 3. League Self-Play 재학습 실행 (`Project333.AiTrainer`)

```powershell
dotnet .\TempBuild\AgentAiTrainer\Project333.AiTrainer.dll `
  --generations 5 `
  --games-per-gen 1600 `
  --workers 10 `
  --arena-pairs 50 `
  --warm-start .\TempBuild\prev_ai_value_model_gen23.json `
  --league ".\TempBuild\prev_ai_value_model_gen18.json;.\TempBuild\prev_ai_value_model_gen13.json;.\TempBuild\prev_ai_value_model_gen9.json" `
  --player-decks .\TempBuild\player_draft_decks_20261204.json `
  --compare-prev .\TempBuild\prev_ai_value_model_gen23.json `
  --output .\TempBuild\candidate_ai_value_model_next.json
```

#### 권장 학습 규모 가이드

| 상황 | 권장 설정 | 예상 소요 (10 workers) | 비고 |
| --- | --- | --- | --- |
| **빠른 실험 / 소폭 덱 조정** | `--generations 3 --games-per-gen 1200 --arena-pairs 40` | ~12~15분 | 3,600판 |
| **표준 재학습 (신규 카드 10~30장)** | `--generations 5 --games-per-gen 1600 --arena-pairs 50` | ~25~30분 | 8,000판 (Gen 9/13/18 표준) |
| **대규모 확장 / 아키텍처 변경** | `--generations 6 --games-per-gen 2000 --arena-pairs 60` | ~40~45분 | 12,000판 (`MaxReplayValues` 450k+ 권장) |

> **트레이너 내부 핵심 장치 (이미 구현 완료)**:
> - **B1**: `ResolveTurnStart()` 직후 턴 종료 전용 샘플링 + 2배 대칭 시점 증강(`projected`/`postReplyState` 100% 정렬)
> - **B2/D1**: 챔피언 시트에서 선택 1건(`+0.90/+0.30`) vs 합법 미선택 최대 3건(`-0.85/-0.60`) 대조 정책 학습(`44→48→1`)
> - **D2**: Value `176→128→128[Res 0.5]→1` LeakyReLU(0.05) + BCE 손실 + `GameId % 10 == 0` 90/10 누수 방지 검증 + Early Stopping
> - **D3**: League Self-Play(현 챔피언 70% · 과거 풀 20% · Phase-1 10%) + 42덱 균등 층화 매칭 + 턴별 탐험 온도 감쇠(`1.4×→1.0×→0.45×`)

### Step 4. 승격 판정 및 블렌드 가중치 캘리브레이션

후보 모델을 바로 덮어쓰지 않고 아래 기준으로 검증한다.

1. **학습 품질 확인**:
   - `valSignAcc`: 기존(`77.4%`) 유지 또는 상승, `valMSE` 안정(`~0.27` 이하), `policySignAcc`: `73%+` 유지 또는 상승.
   - 아레나 게이트에서 새 세대가 기존 챔피언 대비 `>= 50%`로 승격되고, Phase-1 대비 `65%+` 유지.
2. **독립 240판 벤치마크 블렌드 A/B 확인 (중요!)**:
   - 학습 손실(MSE vs BCE)이나 특징 차원이 바뀌면 신경망 출력 분포의 날카로움(calibration scale)이 달라지므로, **아레나 스윕 100판 결과만 맹신하지 말고** 독립 240판 벤치마크(`--ai-benchmark-only`)에서 `vw/rw` 2~3개 조합(예: `140/55`, `150/60`, `160/65`)을 실측 비교한다.
   - 판단 기준: **vs 구 3-Beam 120판 + vs 강화 Phase-1 120판 합산 240판 최고점** 및 턴당 평균 CPU `<= 40ms`.
   - 최종 확정된 블렌드는 `AiDecisionService.cs` (`CreatePhaseTwoNeural`)와 `AiConcurrencyGate.cs` (`Normal`/`Moderate`/`Peak`) 양쪽에 함께 반영한다.

### Step 5. 정식 승격 및 검증 사본 동기화

```powershell
Copy-Item '.\TempBuild\candidate_ai_value_model_next.json' `
          '.\Assets\Project333\Resources\Project333\Data\ai_value_model.json' -Force
Copy-Item '.\Assets\Project333\Resources\Project333\Data\ai_value_model.json' `
          'C:\After333Validation\Assets\Project333\Resources\Project333\Data\ai_value_model.json' -Force
```

---

## 6. 표준 검증 게이트 (승격·배포 전 필수 절차)

### 6-1. Unity EditMode 검증 (별도 검증 사본 `C:\After333Validation`)

수정된 `Assets/Project333/...` 파일과 최신 `ai_value_model.json` / `cards.json`을 `C:\After333Validation`에 복사한 뒤 `Start-Process -Wait -PassThru`로 실행한다(직접 `& $unity` 호출은 GUI 프로세스가 즉시 리턴되어 XML 생성 전에 끝날 수 있음).

```powershell
$unity = 'C:\Users\youndonghyeok\Documents\makegame\6000.3.12f1\Editor\Unity.exe'
$validationProject = 'C:\After333Validation'
$xmlPath = Join-Path $validationProject 'TestResults\editmode_ai_retrain.xml'
$logPath = Join-Path $validationProject 'TestResults\editmode_ai_retrain.log'
Remove-Item $xmlPath,$logPath -Force -ErrorAction SilentlyContinue
$p = Start-Process -FilePath $unity -ArgumentList @(
    '-batchmode',
    '-projectPath', $validationProject,
    '-runTests',
    '-testPlatform', 'EditMode',
    '-testFilter', 'Project333.Tests.EditMode.Ai;Project333.Tests.EditMode.CardDatabaseValidatorTests',
    '-testResults', $xmlPath,
    '-logFile', $logPath
) -Wait -PassThru
[xml]$doc = Get-Content $xmlPath
$run = $doc.'test-run'
Write-Host "EXIT=$($p.ExitCode) total=$($run.total) passed=$($run.passed) failed=$($run.failed) result=$($run.result)"
```

### 6-2. 오프라인 `.NET` AI 종합 검사 5종

```powershell
dotnet build .\Server\Project333.AiChecks\Project333.AiChecks.csproj -c Release -o .\TempBuild\AgentAiChecks --nologo
if ($LASTEXITCODE -ne 0) { throw 'AiChecks build failed.' }

dotnet .\TempBuild\AgentAiChecks\Project333.AiChecks.dll --opening-gold-only
dotnet .\TempBuild\AgentAiChecks\Project333.AiChecks.dll --pve-ai-decks-only
dotnet .\TempBuild\AgentAiChecks\Project333.AiChecks.dll --loss-audit
dotnet .\TempBuild\AgentAiChecks\Project333.AiChecks.dll --ai-benchmark-only
dotnet .\TempBuild\AgentAiChecks\Project333.AiChecks.dll --deck-balance-only
git diff --check
```

- **합격선**:
  - 불법 명령 **0건**, 상태 오염 **0건**, `git diff --check` 경고 **0건**, 모든 신규 파일 `.meta` 완비.
  - `--loss-audit`: `ppUnused/g`, `drain/g`, `trapUnAff/g`, `repWaste/g`, `emptyT1-3` 이상 급증 없음.
  - `--deck-balance-only`: 특정 테마/덱이 AI 버그로 20% 미만 추락하거나 80% 이상 독주하지 않는지 확인.

### 6-3. 운영 배포 & 클라이언트 반영 참고

- **서버 온라인 AI만 갱신할 때** (신규 카드 없이 덱·AI 로직·모델만 변경): `Server/Project333.PvpServer` publish 시 `Data/cards.json`, `Data/pve_ai_decks.json`, `Data/ai_value_model.json`이 자동 복사된다. 격리 DB 통합 테스트(`RunIsolatedRunAuthorityChecks.ps1`) 통과 후 Lightsail 배포·재시작([lightsail_operations.md](lightsail_operations.md)).
- **신규 카드가 함께 추가되었을 때**: 서버 재배포와 **클라이언트 전체 빌드(Android/Windows, `Scripts Only Build` 금지)**가 모두 필요하다(로컬 오프라인 AI 모델도 `Resources/Project333/Data/ai_value_model.json`으로 앱에 포함).

---

## 7. 향후 카드 200종+ 대규모 확장 시 고려할 다음 단계

현재 구조(`176/44` Residual+BCE, ~365 KB, 턴당 ~25~36ms)는 카드 ~180종 규모까지 그대로 확장 가능하다. 카드 풀이 200종 이상으로 크게 늘거나 신규 자원·규칙 축이 추가되면 아래 확장을 검토한다.

1. **학습형 멀리건 헤드 (`Mulligan MLP`)**: 자가대국 데이터에서 선공/후공 오프닝 5장별 실제 승률 기여도를 학습해 정적 `AiMulliganPolicy`를 보완.
2. **유닛별 슬롯 임베딩 / Set-Attention 경량화**: 보드 10타일 각각의 핵심 스탯 벡터(10 × ~14차원)를 공유 투영층으로 인코딩하면 카드 종류가 수백 종으로 늘어도 개별 `CardId` 하드코딩 없이 일반화 가능.
3. **2-Ply 상대 응수 덱 아키타입 추론 (공개 버린 패·전장 기반)**: 상대 비공개 손패는 절대 보지 않되, 이미 공개된 상대 전장·무덤의 문명/카드로 광역기 위험 가중치를 정교화.
4. **자가대국 버퍼 확장**: 덱 수가 60개 이상으로 늘어나면 `MaxReplayValues`/`MaxReplayActions`를 500k+로 늘리고 세대당 `2,000+`판으로 확장.
