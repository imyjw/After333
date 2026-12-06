# After333 소환물 픽셀 아트 스타일 기준

작성: 2026-11-18 (Antigravity). 사용자 결정: **앞으로 새로 만드는 유닛·건물·애니메이션 스프라이트는 사용자가 구매한 유료 애니메이션 스프라이트 팩의 그래픽과 같게 만든다.** AI가 그린 고해상도 그림을 줄여 쓰는 방식이 아니다. 이 문서의 수치는 `Assets/Unit`에 들어 있는 유료 에셋의 실제 PNG에서 측정했다. 프레임 크기·하단 여백·연결 방법은 [소환물 애니메이션 편집](unit_animation_authoring.md)을 함께 따른다.

## 1. 기준 에셋

| 구분 | 경로 (`Assets/Unit/…`) | 비고 |
|---|---|---|
| **표준 기준 (원본 64px, 8배 확대)** | `GoldMiner`, `Goblin`, `Skeleton`, `Zombie`, `Master`, `Shieldbearer`, `ElfLongbowScout` | 새 작업은 이 그룹과 픽셀 크기·색·외곽선이 같아야 한다 |
| 같은 팩, 다른 배율 | `OrcChieftain`(16배), `Vampire`(10배), `Orc`·`Werewolf`·`Golem`(정수배가 아닌 배율, Golem은 약 14.6배·8색) | 그림체만 참고한다. 배율은 따라 하지 않는다 |
| 건물 기준 아님 | `ManaCannon` | 고해상도 그림이다(색 15만 개 이상, 반투명, 검정 외곽선 1%). **2026-11-20 사용자 확정: 건물도 이 그림체를 따르지 않고 위 8배 굵은 도트 기준으로 그린다** |
| 일관성이 맞지 않는 기존 생성물 | `Cerberus`, `Gwangma`, `RedDragon`, `GreenDragon`, `Sangun` 등 | 색이 수천~수십만 개이고 안티에일리어싱이 있다. 사용자가 요청할 때만 다시 그린다 |

사용자 수정본(블루드래곤·광마·개방 방주 Idle 등)은 이 기준을 이유로 자동 교체하지 않는다.

## 2. 수치 규격

| 항목 | 기준 |
|---|---|
| 원본 캔버스 | 프레임마다 **64×64 아트 픽셀**. Unity용 출력은 **최근접 보간 8배 확대 → 512×512** (아트 1픽셀 = 화면 8×8) |
| 프레임 크기 (2026-11-20 사용자 재확인) | 납품 셀은 **항상 512×512**(최대 크기). 그림은 셀을 꽉 채우지 않고 보통 **256×256px(아트 32px) 이하** 영역에 들어간다. 큰 유닛·건물만 그보다 크게 그리고, 셀을 넘지 않는다 |
| 픽셀 크기 | 같은 시트, 같은 유닛, 모든 유닛에서 **8배 하나만** 사용한다. 큰 유닛도 픽셀을 키우지 말고 아트 픽셀 수를 늘린다 |
| 일반 유닛 크기 | 키 **16–19** px, 너비 12–19 px (무기 제외). 측정값: 광부·고블린 14×16, 스켈레톤 12×16, 마스터 14×19 |
| 큰 유닛·전설 | 키 약 24–40 px, 64 px 셀 안에 무기·효과 전체가 들어가야 한다 (경계에 닿으면 안 됨) |
| 건물 | 너비 약 20–40 px, 바닥이 기준선에 닿게 한다. 외곽선·팔레트·명암 규칙은 같다 |
| 하단 여백 | **아트 2 px = 16 px** (공통 접지선). 프레임마다 다시 맞추지 않는다 |
| 알파 | 0 또는 255만 사용. 반투명·부드러운 가장자리·글로우·그림자 번짐은 쓰지 않는다 |
| 외곽선 | 실루엣 전체에 **1 px 순수 검정 `#000000`**. 눈, 팔과 몸의 경계, 입처럼 안쪽을 나누는 선도 검정 1 px |
| 팔레트 | **ENDESGA 64** (유료 팩의 색이 이 팔레트와 일치함) + 외곽선 `#000000`. 한 캐릭터는 **8–18색** |
| Import | 기존 유료 에셋과 같게: Filter **Point**, Mipmap 끔, Sprite Multiple, 512×512 분할, Pixels Per Unit 100 |
| 압축 (2026-12-03 사용자 결정, CC-20261203-10) | **Android·iOS 플랫폼 override = ASTC 6×6**(Compressor Quality 50). Default 플랫폼은 그대로 둔다. 시트 긴 변이 2048보다 크면 Max Size **4096**(비정수 축소 금지). 전투 유닛·건물 시트는 RGBA32로 두면 장당 수 MB씩 전투 메모리를 쓴다(렉 원인, CC-20261203-07) |

## 3. 그림체

- **SD 비율**: 머리가 키의 약 50–60%, 몸통 3–4줄, 다리 2줄(짧은 발 2–3 px). 오른쪽을 본다(전투 반전은 코드가 담당).
- **얼굴**: 눈은 검정 1×2 px 또는 1×1 px 두 개, 필요하면 바로 아래나 옆에 색이 있는 하이라이트 1 px(고블린은 노랑, 흡혈귀는 빨강). 입·이빨은 1–2 px로만 표현한다.
- **명암**: 재질마다 2–4단계의 평면 명암을 쓴다(어두움/기본/밝음, 필요하면 하이라이트). 등 쪽인 왼쪽과 아래가 어둡고, 머리 위·앞쪽 가장자리에 밝은 픽셀 몇 개를 둔다. 그라데이션·디더링·노이즈 질감은 쓰지 않는다.
- **세부**: 각 부위는 최소 1 px 단위로 읽혀야 한다. 장비는 상징만 남긴다(헬멧+램프, 곡괭이, 도끼처럼). 64 px 셀 안에서 1 px 미만의 세부나 다른 해상도를 섞지 않는다.
- **유료 팩 실측 색 그룹** (ENDESGA 64):
  - 초록 피부 `#134c4c` `#1e6f50` `#33984b` `#5ac54f`
  - 사람 피부 `#e69c69` `#f6ca9f` `#f9e6cf`
  - 주황·노랑 `#ed7614` `#ffa214` `#ffc825` `#ffeb57`
  - 금속·창백 `#657392` `#92a1b9` `#c7cfdd`
  - 갈색 `#5d2c28` `#8a4836`
  - 빨강 `#891e2b` `#c42430` `#ea323c`
  - 무채색 `#1b1b1b` `#3d3d3d` `#5d5d5d` `#858585` `#b4b4b4`
  - 강조색 `#0098dc` `#93388f` `#ca52c9` `#ff5000`

## 4. 애니메이션 기준 (유료 팩 실측)

| 모션 | 컷 | 속도 | 움직임 방식 |
|---|---:|---|---|
| Idle | 2 | 12fps 반복 | 발은 고정하고 상체·머리만 1 px 내린다(몸통 1줄 압축) |
| Run | 4 | 12fps 반복 | 다리를 번갈아 움직이고 몸을 1 px 위아래로 흔든다 |
| Attack | 4 (최대 5) | 12fps | 준비(뒤로 젖힘·무기 들기) → 앞으로 내밀기(무기를 4–8 px 앞으로, 몸을 숙임) → 유지 → 복귀 |
| BeAttacked | 2 | 12fps | 뒤로 1–2 px 밀리거나 젖힌다. 피 같은 효과는 외곽선 없는 빨강 픽셀 2–4개 |
| Death | 5 | 12fps | 주저앉아 납작하게 눌린 실루엣이 된다(키가 점점 줄어듦). 바닥 기준선은 유지한다 |

- 기존 `.anim`의 Samples와 Loop Time은 사용자 설정이 우선한다. 위 표는 새로 만들 때의 기본값이다.
- 모든 컷은 같은 원점을 쓴다. 프레임마다 다시 가운데 정렬하지 않는다. 앞으로 내미는 공격이나 점프는 기준선에 대한 실제 이동으로 남긴다.
- 컷 수는 유료 팩처럼 적게 유지한다. 동작은 부드러운 보간이 아니라 분명한 포즈 변화로 읽혀야 한다.
- 긴 광선·투사체·폭발은 기존처럼 연출 코드나 별도 VFX 시트가 담당한다. VFX도 8배 픽셀·ENDESGA 64·0/255 알파를 지킨다. 에너지 효과에는 외곽선을 생략할 수 있다.

## 5. 제작 절차 (에이전트용)

1. 캐릭터 설정, 크기 등급(일반/큰 유닛/건물), 필요한 모션을 확인한다. 강화·종족 같은 게임 데이터는 그림과 별개로 사용자 확인을 받는다.
2. **기본 방법 — 원본 픽셀 직접 작성**: 64 px 원본을 문자 격자 명세(`Tools/Art/PixelStyle/Samples/*.txt` 형식)로 작성한다. 그다음 `render`로 512 px 시트를 만든다. 예시는 [MurimSwordsman_Idle.txt](../Tools/Art/PixelStyle/Samples/MurimSwordsman_Idle.txt)를 참고한다.
3. 보조 방법 — 이미지 생성 초안: 생성 그림은 콘셉트 참고나 초안으로만 사용한다. `normalize`로 64 px 격자·팔레트·외곽선을 맞춘 뒤 **반드시 원본 해상도에서 직접 정리**한다. 자동 축소 결과는 얼룩지고 잘 읽히지 않으므로 그대로 납품하지 않는다(2026-11-18 Cerberus·광마 시험 결과).
4. `check`가 PASS인지 확인한다. 이어서 기준 에셋(예: `Goblin/Idle.png`)과 나란히 놓은 비교 이미지로 크기·명암·외곽선을 눈으로 대조한다.
5. 결과는 먼저 `TempBuild/` 아래에 두고 사용자 검토를 받는다. `Assets/Unit`에 반영하거나 기존 PNG를 교체하는 작업은 요청이 있을 때만 하고, `.meta`/GUID와 연결 절차는 [unit_animation_authoring.md](unit_animation_authoring.md)를 따른다.

```powershell
# 규격 검사 (여러 파일 가능, 실패하면 exit 1)
py Tools/Art/PixelStyle/after333_pixel_style.py check Assets/Unit/Goblin/Idle.png TempBuild/PixelStyleTrial/New_Idle.png
# 문자 격자 명세 → 512px 시트 (+ 64px 원본)
py Tools/Art/PixelStyle/after333_pixel_style.py render Tools/Art/PixelStyle/Samples/MurimSwordsman_Idle.txt TempBuild/PixelStyleTrial/MurimSwordsman_Idle.png --native-out TempBuild/PixelStyleTrial/MurimSwordsman_Idle_64.png
# 생성 초안 → 스타일 격자 초안 (직접 정리 필요)
py Tools/Art/PixelStyle/after333_pixel_style.py normalize draft.png TempBuild/PixelStyleTrial/Draft_Attack.png --frames 4 --height 18 --native-out TempBuild/PixelStyleTrial/Draft_Attack_64.png
```

`check` 기준: 셀 512 배수, 반투명 없음, 팔레트 밖 색 3개 이상이면 실패, 색 24개 초과면 실패, 8×8 블록 균일, 실루엣 가장자리 검정 85% 이상(60% 미만이면 실패), 셀 상·좌·우 경계에 닿지 않음. 하단 여백 16px 미만은 경고다. 유료 원본 중 광부·고블린·방패병은 하단 여백이 0–8px라 경고가 나오지만, 새 작품은 공통 16px 규격을 지킨다. 유료 표준 7종의 Idle은 실패 항목이 없다. `Master/Attack`은 무기 끝에 외곽선이 없어 경고(73%)가 나오며 허용 범위다. 비행 유닛은 공중에 떠 있으므로 하단 여백이 커도 된다는 경고가 나온다.

## 7. 제작 기록

- **불사조 (2026-11-18, 카드 미등록 캐릭터)**: 문자 격자 대신 [phoenix_sprites.py](../Tools/Art/PixelStyle/Characters/Phoenix/phoenix_sprites.py)에서 날개·꼬리 깃털 획과 몸통 타원을 매개변수(날갯짓 각도·꼬리 물결·회전)로 그린다. 그다음 부위별 검정 외곽선과 깃털 경계 음영을 자동으로 적용한다. Idle2/Run4/Attack4(부리 불꽃)/BeAttacked2/Death5(추락→재 더미→흰 섬광)를 만들며, 결과는 `TempBuild/PhoenixPixel/`에 출력한다. 전투 접지선 위 약 3–8px에 떠 있고 크기는 약 30×24px로 큰 유닛 등급이다.
- **현무 (2026-11-18, 카드 미등록 캐릭터)**: [hyunmu_sprites.py](../Tools/Art/PixelStyle/Characters/Hyunmu/hyunmu_sprites.py)가 불사조 생성기의 공용 함수를 가져와 그린다. 몸은 짙은 남색 등껍질에 금색 테두리이고, 다리·머리는 청록이며, 푸른 뱀이 등껍질을 감고 있다. Idle2(뱀 혀 날름)/Run4(엇갈린 걸음)/Attack4(뱀이 앞으로 물어뜯으며 물보라)/BeAttacked2(거북 머리 움츠림)/Death5(주저앉음→껍질 속으로 숨음→흰 섬광)를 만들며, 결과는 `TempBuild/HyunmuPixel/`에 출력한다. 크기는 약 36×30px, 하단 여백은 16px다.
- **독니 깨물기 VFX (2026-11-19)**: [poison_fang_bite.py](../Tools/Art/PixelStyle/Vfx/PoisonFangBite/poison_fang_bite.py)에서 대상 피격 중심 `(32, 32)`에 맞춘 가로 6컷 시트(`3072×512`, `SangunClawSlashVfx`와 동일 규격)를 생성한다. 컷 0–1(상하 턱과 송곳니가 독액이 맺힌 채 닫힘) → 컷 2(윗송곳니가 아랫잇몸 위로 맞물리며 외곽선 없는 흰 충격선 발생) → 컷 3(맞물린 중심에서 연두·초록·보라 독액 방울 폭발) → 컷 4–5(턱이 사라지고 독액이 흘러내리며 기포와 방울이 흩어짐)로 구성되며, 결과는 `TempBuild/PoisonFangBiteVfx/`에 출력한다.
- **섬광탄 폭발·번쩍임 VFX (2026-11-19)**: [flashbang_vfx.py](../Tools/Art/PixelStyle/Vfx/Flashbang/flashbang_vfx.py)에서 사용자가 첨부한 섬광탄 이미지를 `19×24` 아트 픽셀로 정리한 뒤 가로 6컷 시트(`3072×512`)를 생성한다. 컷 0–1(섬광탄 등장 및 레버가 들리며 노란 띠 발광) → 컷 2–3(흰색·노랑·시안 8방향 섬광 폭발과 회전 2차 번쩍임 펄스·충격파 링) → 컷 4–5(퍼지는 빛 고리와 별빛 잔상 소멸)로 구성되며, 결과는 `TempBuild/FlashbangVfx/`에 출력한다. 빛/에너지 VFX는 `check --vfx`로 검사한다.
- **무림 술 호리병 큰 깃발 (2026-11-19, 건물/오브젝트 시안)**: [murim_gourd_banner.py](../Tools/Art/PixelStyle/Buildings/MurimGourdBanner/murim_gourd_banner.py)에서 붉은·금색 테두리와 창끝 깃대가 달린 세로형 큰 천 깃발 중앙에 붉은 술 장식이 달린 술 호리병 문양을 그려 넣은 건물 스프라이트를 생성한다. Idle2(바람에 펄럭임)/BeAttacked2(뒤로 휘며 피격)/Death5(기울어 무너짐→잔해→흰 섬광)를 만들며, 결과는 `TempBuild/MurimGourdBannerPixel/`에 출력한다. 크기 약 28×55px, 하단 여백 16px다.
- **무림 문파 제자·장로 크기 (2026-11-20 사용자 결정, Claude Code)**: 사용자가 소림 1대제자·소림 장로 PNG를 **픽셀 크기만 1.5배**로 키웠다. 아트 격자는 그대로이고 **아트 1px = 화면 12px**이며, 소림 1대제자는 12×16 아트 px에 화면 144×192px이다. 다른 문파 유닛도 같은 12px 픽셀과 소림 격자 비율로 그린다. 512는 12로 나누어떨어지지 않으므로 `render` 도구(8배 고정) 대신 문파별 생성 스크립트로 512 셀에 직접 배치한다. 바닥 정렬은 현재 소림 Idle과 같게 하며, 하단 여백은 0이다. 장로는 같은 문파 1대제자보다 25% 더 크게 그리고, 문파 특징이 드러나는 무기·장신구를 더한다. 화산파 1대제자 시안 v4: [build_concept_v4.py](../Tools/Art/PixelStyle/Characters/HuashanDisciple/build_concept_v4.py)로 만들었다. 검정 무복의 심장 쪽에 중간 매화를 12px 격자용 7×6으로 다시 찍어 넣었고, 상투와 세운 검을 그렸다. 크기는 17×20 아트 px이다. 이전 시안 v1–v3(8px)은 비교용으로 남긴다.
- **양팔 저울 깃발 Idle (2026-11-19)**: [balance_scale_banner.py](../Tools/Art/PixelStyle/Buildings/BalanceScaleBanner/balance_scale_banner.py)에서 첨부한 양팔 저울(황동 기둥·저울대, 왼쪽 금원보·오른쪽 은원보)을 `21×15` 아트 픽셀 문양으로 정리해 붉은·금색 테두리 큰 깃발(`31×55` 아트 픽셀) 중앙에 배치한 Idle 2컷 시트를 생성한다. 결과는 `TempBuild/BalanceScaleBannerPixel/Idle.png`에 출력한다.
- **대각선 하얀 검흔 VFX (2026-11-21)**: [white_diagonal_slash.py](../Tools/Art/PixelStyle/Vfx/WhiteDiagonalSlash/white_diagonal_slash.py)에서 검 본체 없이 오른쪽 위→왼쪽 아래 대각선 호를 따라 하얀색 검흔이 생겼다가 얇아지며 사라지는 가로 6컷 시트(`3072×512`)를 생성한다. ENDESGA 64 흰색·은빛 3색(`#ffffff`, `#c7cfdd`, `#92a1b9`)만 사용하며 `check --vfx`로 검사한다. 결과는 `TempBuild/WhiteDiagonalSlashVfx/`에 출력한다.
- **랜덤박스 — 마나/기/전력 중 1종 +3 (2026-11-21)**: [random_box.py](../Tools/Art/PixelStyle/Props/RandomBox/random_box.py)에서 보라색 몸체·금색 테두리·뚜껑 3색 보석(마나 파랑·기 초록·전력 노랑)·앞면 `?` 문양이 그려진 랜덤박스 시트를 생성한다. 단일 닫힘 `RandomBox.png`(1컷), `Idle.png`(2컷), `Open.png`(4컷: 흔들림→틈 발광→3색 빛줄기 폭발→열림), 결과별 열림 `Open_Mana.png`·`Open_Qi.png`·`Open_Power.png`(각 2컷, 해당 자원 아이콘 3개 부유)를 `TempBuild/RandomBoxPixel/`에 출력한다. 크기 약 26×23px, 하단 여백 16px다.
- **자원 슬롯머신 — 기/마나/전력 3릴 (2026-11-21)**: [slot_machine.py](../Tools/Art/PixelStyle/Buildings/SlotMachine/slot_machine.py)에서 사용자가 첨부한 기(초록 나무 구슬)·마나(파랑 수정)·전력(검정·금색 육각 번개) 아이콘 3종을 `7×7` 릴 무늬로 넣어 빨강·금색·강철 슬롯머신 건물 스프라이트를 생성한다. `Idle.png`(6컷, 3릴 연속 스크롤), `Win_Qi.png`·`Win_Mana.png`·`Win_Power.png`(각 6컷, 레버 당김→1·2·3릴 순차 일렬 고정→해당 자원 색 경광등 잭팟 점멸), `BeAttacked.png`(2컷), `Death.png`(5컷)를 `TempBuild/SlotMachinePixel/`에 출력한다. 크기 약 38×40px, 하단 여백 16px다.

## 6. 하지 않는 것

- 고해상도 일러스트풍, 부드러운 그라데이션, 안티에일리어싱, 블러·글로우, 사실적인 비율.
- 정수가 아닌 배율이나 8배가 아닌 배율, 한 화면에 서로 다른 픽셀 크기를 섞는 것.
- 팔레트에 없는 임의의 색(`#ff0000` 같은 순색 포함). 대신 `#ea323c`/`#c42430`을 쓴다.
- 기존 사용자 수정 자산과 유료 원본 에셋을 덮어쓰는 것.
