using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Draft;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Tutorial
{
    // ShowUpgradeTable/RestoreCardArtwork are retired with the level table (2026-12-02); kept so later values do not shift.
    // CC-20261218-07 retired PreviewDeck, StartBonusDungeon, the card-pack practice and the upgrade practice from the lesson.
    // Their values stay so later values do not shift; new actions are appended at the end.
    public enum TutorialAction { None, StartRun, PreviewOffer, PickCard, PreviewDeck, CompleteDeck, StartBonusDungeon, SelectMulliganCard, ConfirmMulligan, ExpandHand, SelectGoblin, SummonGoblin, SelectManaPond, SummonManaPond, EndTurn, AttemptBlockedAttack, SummonArcherAndEndTurn, RangedMasterAttack, MeleeCounterattack, EndTurnForGolem, AttackGolem, CastPracticeFireball, PreviewOccupant, MovePracticeUnit, SwapPracticeUnits, AttemptBuildingMove, FinishPracticeBattle, SelectUpgradeCard, ShowUpgradeTable, RestoreCardArtwork, UpgradePracticeCard, PurchasePracticeCardPack, SelectPracticePack, TearPracticePack, RevealPracticePackCards, RerollOffer, PreviewPond, StartBattle }
    public enum TutorialCue
    {
        Introduction, Controls, Isolation, Civilizations, Resources, Gold, Substitution, MixedDeck,
        CardKinds, Deck, Run, StartPractice, DraftOffers, LegendaryOpening, SpecialEffects,
        OfferPreview, OfferPick, RarityCommonUncommon, RarityRareUniqueLegendary, RarityRole,
        DeckList, DeckPreview, CopyLimits, LockedDeck, ManualDraftPick, DraftFivePicked, AutoDraft, DraftReady, GameModes, LobbyDeckPreview, PvpMode, RunRecord,
        BonusDungeon, BonusDungeonReward, BonusDungeonRules, BonusDungeonRemaining, Reconnect,
        BonusDungeonPractice, BattleEntry, MulliganIntro, MulliganSelection, MulliganConfirm, BattleTurns, PlayerResources, OpponentResources, TurnIncome, UniqueResources, CarryResources, GoldSeparation, PracticeGrant, HandExpand, GoblinSelection, GoblinCost, GoblinSummon, PondSelection, PondSummon, ResourceProduction, PracticeEndTurn, ResourcesReturned, DrawReturned, Battlefields, SummoningSickness, MasterObjective, MasterStats, CombatReady, CombatAttackLimit, Frontline, FrontlineRules, BlockedAttackPractice, BlockedAttackResult, RangedSummon, RangedAttackPractice, RangedCounter, MeleeCounter, MeleeCounterPractice, GolemTurn, DamageTypes, AttackTypeIcon, DamageTypeColor, GolemAttackPractice, PhysicalDefense, MagicDefense, FixedDamage, SpellPowerPractice, DamageModifiers, FireballIntro, FireballCost, FireballPower, FireballResult, OccupantPreviewPractice, PreviewStatuses, PreviewInfluences, UnitMovePractice, UnitSwap, BuildingMovePractice, BuildingMoveResult, DeckExhaustion, DrawFailureFirst, DrawFailureTiming, VictorySetup, VictoryAttack, PracticeVictory, PracticeVictoryIsolation, ShopIntro, ShopAds, ShopTickets, ShopPacks, ShopDuplicates, ShopAccountGold, CollectionIntro, CollectionEligibility, CollectionDetail, UpgradeTableFlip, UpgradeTableExplanation, UpgradeVariations, UpgradeTableReturn, UpgradePracticeIntro, UpgradePracticeCost, UpgradePracticeResult, UpgradeMaximum, UpgradeAccountIsolation, TutorialConclusion, TutorialStrategy, TutorialFarewell,
        ShopBuyPackPractice, PackOpeningIntro, PackOpeningSelectPractice, PackOpeningTearPractice, PackOpeningRevealPractice, PackOpeningComplete,
        Reroll, RerollPractice, PracticeBattleBridge, PowerConsumption, CardCost, CardStats
    }

    public sealed class TutorialStep
    {
        public TutorialStep(string dialogue, TutorialCue cue, TutorialAction requiredAction = TutorialAction.None)
        { Dialogue = dialogue; Cue = cue; RequiredAction = requiredAction; }
        public string Dialogue { get; }
        public TutorialCue Cue { get; }
        public TutorialAction RequiredAction { get; }
    }

    // An ephemeral lesson, not an account/run store. Re-entering always starts from the same state.
    // Optional detailed course. Entry is always explicit and independent of first-login state.
    public sealed class TutorialSession
    {
        public const int ChapterCount = 5;
        public const int CardChapter = 1, DeckChapter = 2, ResourceChapter = 3, CombatChapter = 4, ShopChapter = 5;
        public const int FirstChapterStep = 0;
        public const int SecondChapterStep = 10;
        public const int ThirdChapterStep = 21;
        public const int FourthChapterStep = 42;
        public const int FifthChapterStep = 71;
        public const int ResourceBattleStep = ThirdChapterStep;
        public const int ManualDraftPicks = 2;
        public const int PracticeRerollLimit = 3;
        public static readonly IReadOnlyList<string> ChapterTitles =
            Array.AsReadOnly(new[] { "카드·자원 시스템 설명", "덱 빌딩", "전투 1(전투 화면 설명, 소환, 자원생산)", "전투 2(공격과 이동, 마법 사용)", "상점과 카드 강화" });
        private static readonly TutorialStep[] Steps =
        {
            // 카드·자원 시스템 설명
            new TutorialStep("어서 오게! 나는 개방 방주라네. 누군가의 부탁을 받고 자네에게 가르침을 주러 왔지. 원래 이런 가르침에는 골드가 필요한 법이네만 자네가 마음에 드니 외상으로 해주겠네. 그럼 시작하지!", TutorialCue.Introduction),
            new TutorialStep("이 세계에는 각각 판타지 문명, 무림 문명, 과학 문명을 이룩한 세 대륙이 있네. 자네는 이 세 문명의 여러 카드들을 가지고 다른 플레이어들과 전투를 진행하네.", TutorialCue.Civilizations),
            new TutorialStep("판타지의 카드는 마나를, 무림은 기를, 과학 문명은 전력을 자원으로 사용하지. 각 대륙의 카드를 쓰려면 그에 맞는 자원이 필요하네.", TutorialCue.Resources),
            new TutorialStep("그리고 어디에서나 통하는 귀한 자원이 있으니, 바로 골드라네!", TutorialCue.Gold),
            new TutorialStep("마나나 기, 전력이 부족하면 동일한 양의 골드로 대신 지불할 수 있지. 부족한 자원 하나를 골드 하나로 바꾸는 셈이지.", TutorialCue.Substitution),
            new TutorialStep("카드의 왼쪽 상단에는 카드 사용에 필요한 비용이 적혀있네. 예를 들어 고블린은 비용이 '2마나'이니까 최소 '2마나' 또는 '1마나+1골드' 또는 '2골드'가 있어야 쓸 수 있지.", TutorialCue.CardCost),
            new TutorialStep("서로 다른 대륙의 카드를 함께 쓰는 것도 물론 가능하네. 다만, 카드를 쓸 자원을 어떻게 마련할지도 항상 함께 생각해야 하지.", TutorialCue.MixedDeck),
            new TutorialStep("카드는 크게 유닛, 건물, 마법으로 나뉘네. 카드들로 싸울 병력을 소환하고, 필요한 자원을 마련하고, 마법으로 전세를 바꾸면서 전투를 진행하지.", TutorialCue.CardKinds),
            new TutorialStep("고블린과 마나의 샘 카드(유닛·건물 카드)는 왼쪽 하단에 공격력, 오른쪽 하단에 HP가 표시되어 있네. 파이어볼 카드(마법 카드)는 왼쪽 하단에 데미지가 표시되어 있지. 파이어볼을 쓰면 대상에게 10 마법 데미지를 입히는거라네.", TutorialCue.CardStats),
            new TutorialStep("카드 효과에 굵은 글자들은 '특수효과'라네. 마나의 샘 카드는 '주문력'과 '생산'특수효과를 가지고 있지. 특수효과는 카드를 꾹 누르면 무슨 효과인지 확인할 수 있으니 마나의 샘 카드를 꾹 눌러보게.", TutorialCue.SpecialEffects, TutorialAction.PreviewPond),

            // 덱 빌딩
            new TutorialStep("새로 게임을 시작하려면 게임 티켓 3개가 필요하네. 이번에는 연습용 티켓을 준비해뒀으니 ‘게임 시작’을 눌러보게.", TutorialCue.StartPractice, TutorialAction.StartRun),
            new TutorialStep("게임을 시작하면 먼저 이번 게임에서 사용할 덱을 만들어야 하네. 랜덤으로 제시되는 3장의 카드 중 하나씩 골라 33장의 덱을 만들고, 그 덱으로 33승 또는 3패할 때까지 다른 플레이어와 전투하네.", TutorialCue.DraftOffers),
            new TutorialStep("카드의 효과에 굵게 쓰여진 글자는 특수효과라네. 특수효과를 자세히 알고 싶다면 카드를 꾹 눌러보게.", TutorialCue.OfferPreview, TutorialAction.PreviewOffer),
            new TutorialStep("카드를 선택하려면 짧게 터치하면 되네. 원하는 카드를 선택해보게.", TutorialCue.OfferPick, TutorialAction.PickCard),
            new TutorialStep("카드 아래쪽의 보석은 희귀도를 나타내네. 하얀색-커먼, 초록색-언커먼, 파란색-레어, 빨간색-유니크, 노란색-전설 순으로 희귀도가 높지. 전설은 덱에 1장만, 나머지 등급은 같은 카드를 덱에 최대 3장까지 넣을 수 있네.", TutorialCue.RarityCommonUncommon),
            new TutorialStep("고른 카드는 오른쪽의 덱 목록에 쌓이네. 목록에 있는 카드도 꾹 누르면 다시 살펴볼 수 있지.", TutorialCue.DeckList),
            new TutorialStep("제시된 카드가 마음에 들지 않으면 '리롤'을 통해 새 카드 세 장을 받을 수 있네. 리롤은 3번까지 무료로 가능해. ‘리롤’ 버튼을 눌러보게.", TutorialCue.Reroll, TutorialAction.RerollOffer),
            new TutorialStep("새로운 카드 세 장이 나왔군. 덱을 완성하면 이번 런이 끝날 때까지 바꿀 수 없으니 신중히 고르게. 한 장 더 골라보게.", TutorialCue.ManualDraftPick, TutorialAction.PickCard),
            new TutorialStep("잘했네! 연습에 필요한 나머지 31장은 내가 골라주겠네. 실제 게임에서는 자네가 끝까지 직접 선택해야 하네.", TutorialCue.AutoDraft, TutorialAction.CompleteDeck),
            new TutorialStep("덱이 완성되면 이 화면에서 덱을 확인하고 다른 플레이어와 일대일로 '전투'를 할 수 있네. 전투에서 이기면 Win이 하나, 지면 Loss가 하나 올라가지.", TutorialCue.GameModes),
            new TutorialStep("전투에서 33승 또는 3패 할 때까지 한 번의 게임을 진행하네. 이제 전투를 해보지. 전투 버튼을 눌러보게.", TutorialCue.BattleEntry, TutorialAction.StartBattle),

            // 전투 1(전투 화면 설명, 소환, 자원생산)
            new TutorialStep("전투를 시작하면 처음에 받는 카드 5장 중에서 바꾸고 싶은 카드들을 고를 수 있네.", TutorialCue.MulliganIntro),
            new TutorialStep("파이어볼 카드를 교체해보세. 표시한 파이어볼 카드를 눌러보게.", TutorialCue.MulliganSelection, TutorialAction.SelectMulliganCard),
            new TutorialStep("붉은 X와 ‘교체’가 표시되면 바꿀 카드로 선택된 것이네. 다시 누르면 취소할 수도 있지. 이제 아래의 ‘확인’을 눌러보게. 고른 카드만 새 카드로 바뀌네.", TutorialCue.MulliganConfirm, TutorialAction.ConfirmMulligan),
            new TutorialStep("전투의 목표는 상대 마스터 유닛의 체력을 0 이하로 만드는 것이네. 마스터는 양쪽 모두 체력 333, 공격력 3으로 시작하고, 직접 공격하거나 이동할 수도 있지. 반대로 자네 마스터가 쓰러지면 패배하네.", TutorialCue.MasterObjective),
            new TutorialStep("화면 왼쪽의 타일들은 자네의 전장이고, 오른쪽의 타일들은 상대의 전장이라네. 자네의 유닛과 건물은 왼쪽 전장에 소환하게 되지.", TutorialCue.Battlefields),
            new TutorialStep("왼쪽 아래에는 자네가 가진 자원이 표시되네. 마나, 기, 전력, 골드의 순서라네. 전투를 시작하면 선공 플레이어는 골드 3, 후공은 골드 4를 보유하고 시작하네. 이번엔 자네가 선공이군.", TutorialCue.PlayerResources),
            new TutorialStep("왼쪽 위엔 상대의 자원이 표시되지. 상대가 무엇을 사용할 수 있을지 짐작하는 데 도움이 되네.", TutorialCue.OpponentResources),
            new TutorialStep("전투에서는 서로 번갈아 턴을 진행하네. 내 턴이 시작되면 덱에서 카드 한 장을 뽑고, 카드를 쓰거나 유닛을 움직이고 공격할 수 있지. 첫 자기 턴에는 골드를 더 받지 않고, 그다음 자기 턴부터 기본 골드를 3씩 얻네.", TutorialCue.TurnIncome),
            new TutorialStep("마나와 기, 전력은 매 턴 저절로 늘어나지 않으니 자원을 만들어주는 카드나 효과를 마련해야 하네. 대신 남은 자원은 다음 턴에도 그대로 유지되니, 모아서 써도 되지.", TutorialCue.UniqueResources),
            new TutorialStep("이번에는 소환과 자원 생산을 바로 배울 수 있도록 연습용 마나 3과 골드 5를 더 준비해두었네. 실제 전투에서도 이렇게 많이 시작하는 것은 아니니 기억하게.", TutorialCue.PracticeGrant),
            new TutorialStep("아래쪽에 모여 있는 카드가 자네의 손패라네. 먼저 눌러서 펼쳐보게.", TutorialCue.HandExpand, TutorialAction.ExpandHand),
            new TutorialStep("손패에서 비용을 낼 수 있는 카드는 테두리가 초록색으로 빛나지. 손패의 가장 왼쪽에 있는 고블린 카드를 선택해보게.", TutorialCue.GoblinSelection, TutorialAction.SelectGoblin),
            new TutorialStep("낼 수 있는 카드를 선택하면 사용할 수 있는 타일이 밝게 깜빡이네. 고블린의 비용은 마나 2. 먼저 지금 가진 마나 3 중에서 둘을 먼저 지불하니, 마나 1과 골드 8이 남게 되지.", TutorialCue.GoblinCost),
            new TutorialStep("화면에 표시된 빈 타일을 눌러 소환해보게. 손패의 고블린 카드를 타일로 드래그해서 소환할 수도 있네.", TutorialCue.GoblinSummon, TutorialAction.SummonGoblin),
            new TutorialStep("잘했네! 유닛은 보통 소환한 턴에는 바로 공격할 수 없고, 다음 턴이 되어야 공격할 수 있네.", TutorialCue.SummoningSickness),
            new TutorialStep("이번에는 자원을 생산하는 건물을 세워보세. 손패의 ‘마나의 샘’을 선택하게.", TutorialCue.PondSelection, TutorialAction.SelectManaPond),
            new TutorialStep("초록색으로 표시한 빈 타일로 ‘마나의 샘’ 카드를 드래그해서 소환해보게. 마나의 샘의 비용은 마나 6이니까, 남은 마나 1을 먼저 쓰고 부족한 5는 골드 5로 대신 지불하네. 마나가 부족하면 부족한만큼 골드로 대신 낼 수 있는 것이지.", TutorialCue.PondSummon, TutorialAction.SummonManaPond),
            new TutorialStep("마나의 샘은 자네의 턴이 시작될 때 마나를 3씩 생산하고, 마법의 위력을 높이는 ‘주문력’도 20 올려주네. 이런 생산 시설을 마련하면 이후에 더 많은 카드를 사용할 수 있지.", TutorialCue.ResourceProduction),
            new TutorialStep("준비를 마쳤다면 ‘턴 종료’를 누르게. 누르면 상대의 턴이 진행되고, 상대의 턴이 지나면 자네의 다음 턴이 돌아오네.", TutorialCue.PracticeEndTurn, TutorialAction.EndTurn),
            new TutorialStep("자네의 턴이 돌아왔군! 기본 골드 3을 얻고, 마나의 샘에서 마나 3도 얻었네.", TutorialCue.ResourcesReturned),
            new TutorialStep("또 카드 한 장을 뽑아서 파이어볼 카드가 손패에 들어왔네. 다음은 공격과 이동, 마법을 배워보세.", TutorialCue.DrawReturned),

            // 전투 2(공격과 이동, 마법 사용)
            new TutorialStep("고블린은 지난 턴에 소환했으니 이제 공격할 수 있네. 보통 유닛은 소환한 턴에는 공격할 수 없고, ‘속공’이 있는 유닛만 소환한 턴에도 공격할 수 있지. 유닛은 내 턴에 1번 공격할 수 있네.", TutorialCue.CombatAttackLimit),
            new TutorialStep("그런데 상대 마스터 앞에 유닛이 서 있군. 이런 배치에서는 ‘전열 차단’을 알아야 하네.", TutorialCue.Frontline),
            new TutorialStep("상대의 앞칸 소환물이 전열을 차단하면, 같은 열의 뒤칸은 '근접' 공격으로 직접 공격할 수 없네.", TutorialCue.FrontlineRules),
            new TutorialStep("앞칸 하나가 뒷줄 전체를 지켜주는 것은 아니네. 바로 뒤의 같은 열만 보호하는 것이지. 소환된 내 고블린을 선택하고 상대 마스터를 터치하여 고블린으로 상대 마스터를 공격 시도해보게.", TutorialCue.BlockedAttackPractice, TutorialAction.AttemptBlockedAttack),
            new TutorialStep("‘대상은 전열의 소환물에 의해 보호받고 있습니다.’ 안내창을 보았나? 고블린은 근접 유닛이라 앞의 적을 먼저 상대해야 하네.", TutorialCue.BlockedAttackResult),
            new TutorialStep("그렇다면 이번에는 원거리 유닛을 써보세. 스켈레톤아처를 소환하고, 다음 내 턴까지 기다려보게.", TutorialCue.RangedSummon, TutorialAction.SummonArcherAndEndTurn),
            new TutorialStep("원거리 공격은 전열 차단을 무시하고 뒤쪽의 적을 공격할 수 있네. 스켈레톤아처로 다시 마스터를 공격해보게.", TutorialCue.RangedAttackPractice, TutorialAction.RangedMasterAttack),
            new TutorialStep("이렇게 원거리 공격은 근접 공격과는 달리 전열에 적이 있어도 공격이 닿네. 대신 원거리 공격 유닛은 공격받을 때 반격을 못 해.", TutorialCue.MeleeCounter),
            new TutorialStep("근접 유닛끼리 싸울 때는 반격이 일어나 공격자도 피격자의 공격력만큼 피해를 입지. 적을 쓰러뜨리는 공격이라도 자네 유닛이 반격으로 함께 쓰러질 수 있네. 고블린으로 상대 고블린을 공격해보게.", TutorialCue.MeleeCounterPractice, TutorialAction.MeleeCounterattack),
            new TutorialStep("이렇게 근접 유닛끼리의 전투는 반격이 적용되므로 두 유닛이 모두 죽을 수 있는 거지. 다음은 피해의 종류에 대해 알려주겠네. 턴을 종료해보게.", TutorialCue.GolemTurn, TutorialAction.EndTurnForGolem),
            new TutorialStep("데미지의 종류에는 물리 데미지, 마법 데미지, 고정 데미지가 있네. 그리고 물리 방어력은 입는 물리 데미지를 감소시키고, 마법 방어력은 입는 마법 데미지를 감소시키지. 고정 데미지는 모든 방어력을 무시하고 데미지를 입히는 것이네.", TutorialCue.DamageTypes),
            new TutorialStep("카드 이미지의 비용 아래쪽에 공격 방식과 피해 종류 문양이 그려져 있네. 무기의 색깔이 빨간색이면 일반 공격 시 물리 피해를, 파란색이면 마법 피해를 입히네. 가끔 보이는 흰색 무기는 방어력을 무시하는 고정 피해를 입히네.", TutorialCue.AttackTypeIcon),
            new TutorialStep("또한 무기가 검이면 근접 공격, 활이나 지팡이라면 원거리 공격 유형이라는 뜻이네.", TutorialCue.DamageTypeColor),
            new TutorialStep("스켈레톤아처는 빨간색 활 문양이니 일반 공격 시 '물리' 피해를 입히는 '원거리' 유닛이지. 스켈레톤아처로 골렘을 공격해보게.", TutorialCue.GolemAttackPractice, TutorialAction.AttackGolem),
            new TutorialStep("물리 피해는 물리 방어력으로 줄어드네. 스켈레톤아처가 골렘에게 물리 피해 10을 입혔는데, 골렘은 물리 방어력이 3이므로 7의 피해를 입은 거지. 만약 골렘에게 물리가 아닌 마법 피해 10을 입혔다면 10의 피해를 모두 입었을걸세.", TutorialCue.PhysicalDefense),
            new TutorialStep("같은 방식으로 마법 피해는 마법 방어력으로 줄어드네. 그리고 고정 피해는 물리 방어력과 마법 방어력을 모두 무시하지.", TutorialCue.MagicDefense),
            new TutorialStep("이제 마법 카드를 직접 써보세. 파이어볼은 대상에게 마법 피해 10을 입히는데, 마나의 샘이 주문력을 20 높여주어서 이번에는 30의 마법 피해를 입히지.", TutorialCue.FireballCost),
            new TutorialStep("손패의 ‘파이어볼’을 상대방 마스터에게 드래그해서 사용해보게.", TutorialCue.FireballPower, TutorialAction.CastPracticeFireball),
            new TutorialStep("잘했네! 소환물을 꾹 누르면 카드와 현재 상태를 자세히 볼 수 있네. 소환된 우리 스켈레톤아처를 꾹 눌러보게.", TutorialCue.OccupantPreviewPractice, TutorialAction.PreviewOccupant),
            new TutorialStep("카드 양옆에서는 특수효과를, 아래에서는 버프와 디버프를, 위에서는 주문력이나 전장 효과처럼 그 소환물에게 영향을 주는 효과를 확인할 수 있네.", TutorialCue.PreviewStatuses),
            new TutorialStep("유닛의 위치를 바꾸고 싶다면 유닛을 선택한 뒤 이동하고 싶은 타일을 누르면 되네. 유닛을 이동하고 싶은 타일로 드래그해도 되지. 스켈레톤아처를 표시한 자리로 옮겨보게.", TutorialCue.UnitMovePractice, TutorialAction.MovePracticeUnit),
            new TutorialStep("다른 이동 가능한 아군 유닛이 있는 타일을 선택하면, 두 유닛의 자리를 서로 바꿀 수도 있네. 스켈레톤아처와 마스터의 위치를 서로 옮겨보게.", TutorialCue.UnitSwap, TutorialAction.SwapPracticeUnits),
            new TutorialStep("잘했네. 그런데 이동할 수 없는 소환물들도 있네. 이번에는 건물인 마나의 샘을 한 번 옮겨보게.", TutorialCue.BuildingMovePractice, TutorialAction.AttemptBuildingMove),
            new TutorialStep("건물은 보통 이동할 수 없네. 그래서 처음 놓을 때부터 자리를 잘 생각해야 하지.", TutorialCue.BuildingMoveResult),
            new TutorialStep("과학 문명의 일부 소환물들은 강력한 대신 '전력 소모' 특성이 있어 내 턴이 시작될 때마다 전력을 내야 하네. 당연히 골드로 대신 내도 되지만, 그래도 못 내면 '방전'되어 무력화되고 쉽게 파괴되지.", TutorialCue.PowerConsumption),
            new TutorialStep("마지막으로, 덱이 바닥났을 때 카드를 뽑으려 할 때마다 마스터가 점점 커지는 고정 피해를 받네.", TutorialCue.DeckExhaustion),
            new TutorialStep("처음에는 3, 다음에는 6, 그다음에는 9… 뽑지 못할수록 피해가 3씩 커지지.", TutorialCue.DrawFailureFirst),
            new TutorialStep("이제 마무리 공격을 해보세. 스켈레톤아처로 상대 마스터를 공격해보게!", TutorialCue.VictoryAttack, TutorialAction.FinishPracticeBattle),
            new TutorialStep("잘했네! 상대 마스터를 쓰러뜨리고 승리했군. 자네는 이제 전투의 기초를 모두 배웠네. 축하하네.", TutorialCue.PracticeVictory),

            // 상점과 카드 강화
            new TutorialStep("전투를 마쳤으니 전투 준비를 더 단단히 하는 방법도 알아보세. 여기는 상점이라네. 게임 티켓, 카드팩, 강화 재료인 별의 조각을 살 수 있지.", TutorialCue.ShopIntro),
            new TutorialStep("카드팩은 팩 하나에서 무작위 카드 다섯 장을 얻는데, 얻은 카드는 지금 쓰는 런 덱이 아니라 카드 강화에 쓰인다네. 산 카드팩은 ‘카드팩 개봉’에서 열면 되네.", TutorialCue.ShopPacks),
            new TutorialStep("이제 보유 카드를 살펴보세. 여기에서는 가지고 있는 카드의 수와 강화 레벨을 확인하고, 카드를 강화할 수 있네.", TutorialCue.CollectionIntro),
            new TutorialStep("카드를 누르면 상세 창이 열리네. 강화에는 그 카드와 골드, ‘별의 조각’이 필요하고, 필요한 양과 오르는 능력치는 강화 버튼에 적혀 있지.", TutorialCue.CollectionDetail),
            new TutorialStep("강화는 카드마다 최대 3번까지 할 수 있네.", TutorialCue.UpgradeMaximum),
            new TutorialStep("자네는 지금까지 덱을 만들고, 자원을 모으고, 마스터를 지키며 싸우는 법을 모두 배웠네. 수고 많았네. 그럼, 이제 게임을 즐기게!", TutorialCue.TutorialConclusion),
        };

        // Offers are authored for the lesson. No random source, live draft service or account data is used.
        private static readonly IReadOnlyList<string>[] PracticeOffers =
        {
            Array.AsReadOnly(new[] { "BlueDragon", "RedDragon", "Nuclear" }),
            Array.AsReadOnly(new[] { "Goblin", "ManaPond", "firebolt" }),
            Array.AsReadOnly(new[] { "OrcBerserker", "PlasmaShield", "ManaShield" }),
        };
        // The second offer after the single practice reroll. Like the offers, it never calls the server.
        private static readonly IReadOnlyList<string> PracticeRerollOffer =
            Array.AsReadOnly(new[] { "SkeletonArcher", "ManaCannon", "GaebangBranch" });
        private static readonly string[] AutomaticPool =
        {
            "Goblin", "ManaPond", "firebolt", "SkeletonArcher", "ManaCannon", "GaebangBranch",
            "OrcBerserker", "PlasmaShield", "ManaShield", "ElfLongbowScout", "PowerPlant", "A-301", "Gwangma"
        };
        private static readonly IReadOnlyList<string> EmptyCards = Array.AsReadOnly(Array.Empty<string>());
        private DraftDeckState _deck = new DraftDeckState();
        private IReadOnlyList<string> _draftCards = EmptyCards;

        public int StepIndex { get; private set; }
        public int StepCount => Steps.Length;
        public int Chapter => StepIndex < SecondChapterStep ? CardChapter : StepIndex < ThirdChapterStep ? DeckChapter :
            StepIndex < FourthChapterStep ? ResourceChapter : StepIndex < FifthChapterStep ? CombatChapter : ShopChapter;
        public TutorialStep CurrentStep => Steps[StepIndex];
        public TutorialUpgradePractice UpgradePractice { get; private set; } = new TutorialUpgradePractice();
        public int Revision { get; private set; }
        public bool IsComplete { get; private set; }
        public bool IsExited { get; private set; }
        public int PracticeTickets { get; private set; } = 3;
        public bool TutorialRunStarted { get; private set; }
        public int ManualPickCount { get; private set; }
        public int PracticeRerollsUsed { get; private set; }
        public int PracticeRerollsRemaining => Math.Max(0, PracticeRerollLimit - PracticeRerollsUsed);
        public bool IsDraftReady => _deck.IsComplete;
        public bool PracticeBattleStarted { get; private set; }
        public bool IsCardExample => Chapter == CardChapter &&
            (CurrentStep.Cue == TutorialCue.CardKinds || CurrentStep.Cue == TutorialCue.CardStats || CurrentStep.Cue == TutorialCue.SpecialEffects);
        public bool IsDeckBuildingLesson => Chapter == DeckChapter && TutorialRunStarted && !IsDraftReady;
        public bool IsLobbyLesson => Chapter == DeckChapter && IsDraftReady;
        public bool IsBattleLesson => PracticeBattleStarted && (Chapter == ResourceChapter || Chapter == CombatChapter);
        public bool IsLegendaryOpeningOffer => TutorialRunStarted && ManualPickCount == 0 && !IsDraftReady;
        public IReadOnlyList<string> DraftCardIds => _draftCards;
        public IReadOnlyList<string> CurrentOfferCardIds => IsCardExample ? PracticeOffers[1] : !TutorialRunStarted || IsDraftReady ? EmptyCards :
            ManualPickCount == 1 && PracticeRerollsUsed > 0 ? PracticeRerollOffer :
            PracticeOffers[Math.Min(ManualPickCount, PracticeOffers.Length - 1)];
        public bool WaitingForAction => !IsComplete && !IsExited && CurrentStep.RequiredAction != TutorialAction.None;

        public bool TryAdvance()
        {
            if (IsComplete || IsExited || WaitingForAction || StepIndex >= Steps.Length - 1) return false;
            StepIndex++;
            if (StepIndex == Steps.Length - 1) IsComplete = true;
            return true;
        }

        // Preview actions are submitted by presentation only after a successful hold AND release.
        // Opening/canceling a preview and short clicks must not submit those actions.
        public bool PerformAction(TutorialAction action, int cardIndex = -1)
        {
            if (!WaitingForAction || action == TutorialAction.None || action != CurrentStep.RequiredAction) return false;
            switch (action)
            {
                case TutorialAction.StartRun:
                    if (PracticeTickets < 3 || TutorialRunStarted) return false;
                    BeginPracticeRun();
                    StepIndex++;
                    return true;
                case TutorialAction.PreviewPond:
                    if (!IsCardExample || cardIndex != 1) return false;
                    StepIndex++;
                    return true;
                case TutorialAction.StartBattle:
                    if (!IsLobbyLesson) return false;
                    PracticeBattleStarted = true;
                    StepIndex++;
                    return true;
                case TutorialAction.PreviewOffer:
                    if (cardIndex < 0 || cardIndex >= CurrentOfferCardIds.Count) return false;
                    StepIndex++;
                    return true;
                case TutorialAction.PickCard:
                    if (cardIndex < 0 || cardIndex >= CurrentOfferCardIds.Count) return false;
                    var cardId = CurrentOfferCardIds[cardIndex];
                    var rarity = PracticeRarity(cardId);
                    if (!_deck.CanAddCard(cardId, rarity)) return false;
                    _deck.AddCard(cardId, rarity);
                    ManualPickCount++;
                    RefreshDraftSnapshot();
                    StepIndex++;
                    return true;
                case TutorialAction.RerollOffer:
                    if (!TutorialRunStarted || IsDraftReady || ManualPickCount != 1 || PracticeRerollsUsed != 0) return false;
                    PracticeRerollsUsed = 1;
                    StepIndex++;
                    return true;
                case TutorialAction.CompleteDeck:
                    if (ManualPickCount != ManualDraftPicks || _deck.Count != ManualDraftPicks) return false;
                    CompletePracticeDeck();
                    StepIndex++;
                    return true;
                case TutorialAction.SelectMulliganCard:
                case TutorialAction.ConfirmMulligan:
                case TutorialAction.ExpandHand:
                case TutorialAction.SelectGoblin:
                case TutorialAction.SummonGoblin:
                case TutorialAction.SelectManaPond:
                case TutorialAction.SummonManaPond:
                case TutorialAction.EndTurn:
                case TutorialAction.AttemptBlockedAttack:
                case TutorialAction.SummonArcherAndEndTurn:
                case TutorialAction.RangedMasterAttack:
                case TutorialAction.MeleeCounterattack:
                case TutorialAction.EndTurnForGolem:
                case TutorialAction.AttackGolem:
                case TutorialAction.CastPracticeFireball:
                case TutorialAction.PreviewOccupant:
                case TutorialAction.MovePracticeUnit:
                case TutorialAction.SwapPracticeUnits:
                case TutorialAction.AttemptBuildingMove:
                case TutorialAction.FinishPracticeBattle:
                    StepIndex++;
                    return true;
                default: return false;
            }
        }

        public void Restart()
        {
            Revision++;
            UpgradePractice = new TutorialUpgradePractice();
            StepIndex = 0; PracticeTickets = 3; TutorialRunStarted = false; IsComplete = false; IsExited = false;
            ManualPickCount = 0; PracticeRerollsUsed = 0; _deck = new DraftDeckState(); _draftCards = EmptyCards;
            PracticeBattleStarted = false;
        }

        // Later chapters enter directly with their own local fixture.
        public bool SelectChapter(int chapter)
        {
            if (chapter < 1 || chapter > ChapterCount) return false;
            Restart();
            if (chapter == DeckChapter) StepIndex = SecondChapterStep;
            else if (chapter == ResourceChapter) StepIndex = ThirdChapterStep;
            else if (chapter == CombatChapter) StepIndex = FourthChapterStep;
            else if (chapter == ShopChapter) StepIndex = FifthChapterStep;
            PracticeBattleStarted = chapter == ResourceChapter || chapter == CombatChapter;
            return true;
        }

        public bool CancelMulliganSelection()
        {
            if (IsExited || CurrentStep.RequiredAction != TutorialAction.ConfirmMulligan) return false;
            StepIndex--;
            return true;
        }

        public void Skip() { IsExited = true; }

        private void CompletePracticeDeck()
        {
            // Preserve the player's choices and skip cards at the shared copy cap.
            while (!_deck.IsComplete)
                foreach (var id in AutomaticPool)
                {
                    if (_deck.IsComplete) break;
                    var rarity = PracticeRarity(id);
                    if (_deck.CanAddCard(id, rarity)) _deck.AddCard(id, rarity);
                }
            RefreshDraftSnapshot();
        }

        private void BeginPracticeRun() { PracticeTickets -= 3; TutorialRunStarted = true; }
        private void RefreshDraftSnapshot()
        {
            var cards = new string[_deck.Count];
            for (var i = 0; i < cards.Length; i++) cards[i] = _deck.CardIds[i];
            _draftCards = Array.AsReadOnly(cards);
        }
        private static CardRarity PracticeRarity(string cardId)
        {
            switch (cardId)
            {
                case "BlueDragon": case "RedDragon": case "Nuclear": return CardRarity.Legendary;
                case "ManaPond": return CardRarity.Rare;
                case "ManaCannon": case "OrcBerserker": case "ElfLongbowScout": return CardRarity.Uncommon;
                case "Gwangma": return CardRarity.Unique;
                default: return CardRarity.Common;
            }
        }
    }
}
