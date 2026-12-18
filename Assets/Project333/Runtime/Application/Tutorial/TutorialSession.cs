using System;
using System.Collections.Generic;
using Project333.Runtime.Domain.Draft;
using Project333.Runtime.Infrastructure.Data;

namespace Project333.Runtime.Application.Tutorial
{
    // ShowUpgradeTable/RestoreCardArtwork are retired with the level table (2026-12-02); kept so later values do not shift.
    // CC-20261218-07 retired PreviewDeck, StartBonusDungeon, the card-pack practice and the upgrade practice from the lesson.
    // Their values stay so later values do not shift; new actions are appended at the end.
    public enum TutorialAction { None, StartRun, PreviewOffer, PickCard, PreviewDeck, CompleteDeck, StartBonusDungeon, SelectMulliganCard, ConfirmMulligan, ExpandHand, SelectGoblin, SummonGoblin, SelectManaPond, SummonManaPond, EndTurn, AttemptBlockedAttack, SummonArcherAndEndTurn, RangedMasterAttack, MeleeCounterattack, EndTurnForGolem, AttackGolem, CastPracticeFireball, PreviewOccupant, MovePracticeUnit, SwapPracticeUnits, AttemptBuildingMove, FinishPracticeBattle, SelectUpgradeCard, ShowUpgradeTable, RestoreCardArtwork, UpgradePracticeCard, PurchasePracticeCardPack, SelectPracticePack, TearPracticePack, RevealPracticePackCards, RerollOffer }
    public enum TutorialCue
    {
        Introduction, Controls, Isolation, Civilizations, Resources, Gold, Substitution, MixedDeck,
        CardKinds, Deck, Run, StartPractice, DraftOffers, LegendaryOpening, SpecialEffects,
        OfferPreview, OfferPick, RarityCommonUncommon, RarityRareUniqueLegendary, RarityRole,
        DeckList, DeckPreview, CopyLimits, LockedDeck, ManualDraftPick, DraftFivePicked, AutoDraft, DraftReady, GameModes, LobbyDeckPreview, PvpMode, RunRecord,
        BonusDungeon, BonusDungeonReward, BonusDungeonRules, BonusDungeonRemaining, Reconnect,
        BonusDungeonPractice, BattleEntry, MulliganIntro, MulliganSelection, MulliganConfirm, BattleTurns, PlayerResources, OpponentResources, TurnIncome, UniqueResources, CarryResources, GoldSeparation, PracticeGrant, HandExpand, GoblinSelection, GoblinCost, GoblinSummon, PondSelection, PondSummon, ResourceProduction, PracticeEndTurn, ResourcesReturned, DrawReturned, Battlefields, SummoningSickness, MasterObjective, MasterStats, CombatReady, CombatAttackLimit, Frontline, FrontlineRules, BlockedAttackPractice, BlockedAttackResult, RangedSummon, RangedAttackPractice, RangedCounter, MeleeCounter, MeleeCounterPractice, GolemTurn, DamageTypes, AttackTypeIcon, DamageTypeColor, GolemAttackPractice, PhysicalDefense, MagicDefense, FixedDamage, SpellPowerPractice, DamageModifiers, FireballIntro, FireballCost, FireballPower, FireballResult, OccupantPreviewPractice, PreviewStatuses, PreviewInfluences, UnitMovePractice, UnitSwap, BuildingMovePractice, BuildingMoveResult, DeckExhaustion, DrawFailureFirst, DrawFailureTiming, VictorySetup, VictoryAttack, PracticeVictory, PracticeVictoryIsolation, ShopIntro, ShopAds, ShopTickets, ShopPacks, ShopDuplicates, ShopAccountGold, CollectionIntro, CollectionEligibility, CollectionDetail, UpgradeTableFlip, UpgradeTableExplanation, UpgradeVariations, UpgradeTableReturn, UpgradePracticeIntro, UpgradePracticeCost, UpgradePracticeResult, UpgradeMaximum, UpgradeAccountIsolation, TutorialConclusion, TutorialStrategy, TutorialFarewell,
        ShopBuyPackPractice, PackOpeningIntro, PackOpeningSelectPractice, PackOpeningTearPractice, PackOpeningRevealPractice, PackOpeningComplete,
        Reroll, RerollPractice, PracticeBattleBridge, PowerConsumption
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
    // CC-20261218-07: four topics. 1 starts with the introduction, so the selection has no separate "from the start".
    public sealed class TutorialSession
    {
        public const int ChapterCount = 4;
        public const int DeckChapter = 1, ResourceChapter = 2, CombatChapter = 3, ShopChapter = 4;
        public const int FirstChapterStep = 2;
        public const int SecondChapterStep = 14;
        public const int ThirdChapterStep = 46;
        public const int FourthChapterStep = 76;
        // The resource topic explains on the start scene, then the practice battle begins with the mulligan.
        public const int ResourceBattleStep = 21;
        public const int ManualDraftPicks = 2;
        public const int PracticeRerollLimit = 3;
        public static readonly IReadOnlyList<string> ChapterTitles =
            Array.AsReadOnly(new[] { "게임 흐름과 덱 빌딩", "자원 시스템", "전투 시스템", "상점과 카드 강화" });
        private static readonly TutorialStep[] Steps =
        {
            // Introduction (chapter 0; part of topic 1)
            new TutorialStep("어서 오게! 나는 개방 방주라네. 자네에게 이 세계에서 살아남는 법을 알려주러 왔지. 원래 이런 가르침에는 골드가 필요한 법이지만… 이번에는 특별히 공짜로 해주겠네.", TutorialCue.Introduction),
            new TutorialStep("가르침이 필요없다면, 왼쪽 상단 ‘스킵’을 누르면 바로 튜토리얼을 끝낼 수 있네. 튜토리얼에서는 티켓과 골드를 써도 실제 계정에는 아무 변화가 없으니 안심하게. 그럼, 시작해볼까?", TutorialCue.Controls),
            // 1. Game flow and deck building
            new TutorialStep("자네는 제시되는 카드 중에서 하나씩 골라 33장으로 된 덱을 만들고, 그 덱으로 33승을 달성하거나 3패를 기록할 때까지 도전하네. 이 한 차례의 도전을 ‘런’이라고 부르지.", TutorialCue.Run),
            new TutorialStep("새로운 런을 시작하려면 게임 티켓 3개가 필요하네. 이번에는 연습용 티켓을 준비해두었으니, ‘게임 시작’을 눌러보게.", TutorialCue.StartPractice, TutorialAction.StartRun),
            new TutorialStep("덱 빌딩 단계에서는 매번 카드 세 장이 제시되고, 그중 한 장을 선택하네. 33번의 선택 중 첫 선택은 레전더리 카드를 고르는 선택이라네.", TutorialCue.DraftOffers),
            new TutorialStep("굵게 쓰여진 글자는 특수효과라네. 자세히 알고 싶다면 카드를 꾹 눌러보게. 손을 떼면 미리보기가 닫히네.", TutorialCue.OfferPreview, TutorialAction.PreviewOffer),
            new TutorialStep("선택하려면 짧게 누르면 되네. 살펴보는 것과 고르는 것은 다른 동작이라는 점을 기억하게. 원하는 카드를 선택해보게.", TutorialCue.OfferPick, TutorialAction.PickCard),
            new TutorialStep("카드 아래쪽의 보석은 희귀도를 나타내네. 하얀색-커먼, 초록색-언커먼, 파란색-레어, 빨간색-유니크, 노란색-레전더리 순으로 희귀도가 높지. 레전더리는 덱에 한 장만, 나머지는 같은 카드를 세 장까지 넣을 수 있네.", TutorialCue.RarityCommonUncommon),
            new TutorialStep("고른 카드는 오른쪽의 덱 목록에 쌓이네. 목록에 있는 카드도 꾹 누르면 다시 살펴볼 수 있지.", TutorialCue.DeckList),
            new TutorialStep("제시된 카드가 마음에 들지 않으면 '리롤'을 통해 새 카드 세 장을 받을 수 있네. 리롤은 3번까지 무료로 가능해.", TutorialCue.Reroll),
            new TutorialStep("표시한 ‘리롤’ 버튼을 눌러보게.", TutorialCue.RerollPractice, TutorialAction.RerollOffer),
            new TutorialStep("새 카드 세 장이 나왔군. 덱을 완성하면 이번 런이 끝날 때까지 바꿀 수 없으니 신중히 고르게. 한 장 더 골라보게.", TutorialCue.ManualDraftPick, TutorialAction.PickCard),
            new TutorialStep("잘했네! 연습에 필요한 나머지 31장은 내가 골라주겠네. 실제 게임에서는 자네가 끝까지 직접 선택해야 하네.", TutorialCue.AutoDraft, TutorialAction.CompleteDeck),
            new TutorialStep("덱이 완성되면 이 화면에서 덱을 확인하고 전투에 나가네. ‘전투’는 다른 플레이어와 일대일로 겨루는 모드이고, 이기면 Win이 하나, 지면 Loss가 하나 올라가지.", TutorialCue.GameModes),
            // 2. Resources (start-scene illustrations, then the first practice battle turns)
            new TutorialStep("이 세계에는 각각 판타지 문명, 무림 문명, 과학 문명을 이룩한 세 대륙이 있네.", TutorialCue.Civilizations),
            new TutorialStep("판타지는 마나를, 무림은 기를, 과학 문명은 전력을 자원으로 사용하지. 각 대륙의 카드를 쓰려면 그에 맞는 자원이 필요하네.", TutorialCue.Resources),
            new TutorialStep("그리고 어디에서나 통하는 자원이 있으니…… 바로 골드라네!", TutorialCue.Gold),
            new TutorialStep("마나나 기, 전력이 부족하면 골드로 대신 지불할 수 있지. 부족한 자원 하나를 골드 하나로 바꾸는 셈이네.", TutorialCue.Substitution),
            new TutorialStep("서로 다른 대륙의 카드를 함께 쓰는 것도 가능하네. 다만, 카드를 쓸 자원을 어떻게 마련할지 함께 생각해야 하지.", TutorialCue.MixedDeck),
            new TutorialStep("카드는 크게 유닛, 건물, 마법으로 나뉘네. 카드들로 싸울 병력을 소환하고, 필요한 자원을 마련하고, 마법으로 전세를 바꾸면서 전투를 진행하지.", TutorialCue.CardKinds),
            new TutorialStep("이제 연습 전투에서 자원을 직접 써 보세.", TutorialCue.PracticeBattleBridge),
            new TutorialStep("전투를 시작하기 전에는 처음 받은 카드 다섯 장 중에서 바꾸고 싶은 카드를 고를 수 있네. 이것을 ‘멀리건’이라고 하지.", TutorialCue.MulliganIntro),
            new TutorialStep("파이어볼 카드를 교체해보세. 표시한 파이어볼 카드를 눌러보게.", TutorialCue.MulliganSelection, TutorialAction.SelectMulliganCard),
            new TutorialStep("붉은 X와 ‘교체’가 표시되면 바꿀 카드로 선택된 것이네. 다시 누르면 취소할 수도 있지. 이제 아래의 ‘확인’을 눌러보게. 고른 카드만 새 카드로 바뀌네.", TutorialCue.MulliganConfirm, TutorialAction.ConfirmMulligan),
            new TutorialStep("전투의 목표는 상대 마스터 유닛의 체력을 0 이하로 만드는 것이네. 반대로 자네 마스터가 쓰러지면 패배하지.", TutorialCue.MasterObjective),
            new TutorialStep("화면 왼쪽의 타일들은 자네의 전장이고, 오른쪽의 타일들은 상대의 전장이라네. 자네의 유닛과 건물은 왼쪽 전장에 소환하게 되지.", TutorialCue.Battlefields),
            new TutorialStep("마스터 유닛은 양쪽 모두 체력 333, 공격력 3으로 시작하네. 마스터도 직접 공격하거나 이동할 수 있으니, 가만히 서 있는 장식은 아니라네.", TutorialCue.MasterStats),
            new TutorialStep("전투에서는 서로 번갈아 턴을 진행하네. 내 턴에 카드를 사용하고, 유닛을 움직이고, 공격할 수 있지.", TutorialCue.BattleTurns),
            new TutorialStep("왼쪽 아래에는 자네가 가진 자원이 표시되네. 마나, 기, 전력, 골드의 순서라네. 전투를 시작하면 선공 플레이어는 3골드, 후공은 4골드를 보유하고 시작하네. 이번엔 자네가 선공이군.", TutorialCue.PlayerResources),
            new TutorialStep("왼쪽 위엔 상대의 자원이 표시되지. 상대가 무엇을 사용할 수 있을지 짐작하는 데 도움이 되네.", TutorialCue.OpponentResources),
            new TutorialStep("내 턴이 시작되면 덱에서 카드 한 장을 뽑네. 양쪽 모두 첫 턴에는 골드를 추가로 받지 않으니 선공은 골드 3, 후공은 4로 시작하지. 그다음 자기 턴부터는 기본 골드를 3씩 얻네.", TutorialCue.TurnIncome),
            new TutorialStep("마나와 기, 전력은 기본적으로 매 턴 저절로 늘어나지 않네. 자원을 만들어주는 카드나 효과를 마련해야 하지.", TutorialCue.UniqueResources),
            new TutorialStep("남은 자원은 다음 턴에도 유지되네. 당장 전부 쓰지 않고, 모아서 사용해도 된다는 말이지.", TutorialCue.CarryResources),
            new TutorialStep("여기서 헷갈릴 수 있는 것이 있는데, 전투에서 쓰는 '골드 자원'과 상점·강화에 쓰는 '게임 재화 골드'는 서로 별개라네. 전투에서 골드를 쓴다고 계정의 골드가 줄어들지는 않지.", TutorialCue.GoldSeparation),
            new TutorialStep("이번에는 소환과 자원 생산을 바로 배울 수 있도록 연습용 마나 3과 골드 5를 더 준비해두었네. 실제 전투에서도 이렇게 많이 시작하는 것은 아니니 기억하게.", TutorialCue.PracticeGrant),
            new TutorialStep("아래쪽에 모여 있는 카드가 자네의 손패라네. 먼저 눌러서 펼쳐보게.", TutorialCue.HandExpand, TutorialAction.ExpandHand),
            new TutorialStep("카드의 왼쪽 상단에 쓰여있는 것이 그 카드의 비용이네. 비용을 낼 수 있는 카드는 손패에서 테두리가 초록색으로 빛나지. 고블린 카드를 선택해보게. ", TutorialCue.GoblinSelection, TutorialAction.SelectGoblin),
            new TutorialStep("낼 수 있는 카드를 선택하면 사용할 수 있는 타일이 밝게 깜빡이네. 고블린의 비용은 마나 2. 먼저 지금 가진 마나 3 중에서 둘을 먼저 지불하니, 마나 1과 골드 8이 남게 되지.", TutorialCue.GoblinCost),
            new TutorialStep("화면에 표시된 빈 타일을 눌러 소환해보게. 핸드의 고블린 카드를 타일로 드래그해서 소환할 수도 있네.", TutorialCue.GoblinSummon, TutorialAction.SummonGoblin),
            new TutorialStep("잘했네. 유닛은 기본적으로 소환된 턴에는 바로 공격할 수 없네. 다만, 예외적으로 ‘속공’ 특수효과가 있으면 소환된 턴에도 즉시 공격할 수 있네.", TutorialCue.SummoningSickness),
            new TutorialStep("이번에는 자원을 생산하는 건물을 세워보세. 핸드의‘마나의 샘’을 선택하게.", TutorialCue.PondSelection, TutorialAction.SelectManaPond),
            new TutorialStep("초록색으로 표시한 빈 타일로 ‘마나의 샘’카드를 드래그해서 소환해보게. 비용은 마나 6이지만, 남은 마나 1을 먼저 쓰고 부족한 5는 골드 5로 대신 지불하네. 마나가 부족하면 골드로 대신 낼 수 있는 것이지.", TutorialCue.PondSummon, TutorialAction.SummonManaPond),
            new TutorialStep("마나의 샘은 자네의 턴이 시작될 때 마나를 3씩 생산하네. 이런 생산 시설을 마련하면 이후에 더 많은 카드를 사용할 수 있지.", TutorialCue.ResourceProduction),
            new TutorialStep("준비를 마쳤다면 ‘턴 종료’를 누르게. 누르면 상대의 턴이 진행되고, 상대의 턴이 지나면 자네의 다음 턴이 돌아오네.", TutorialCue.PracticeEndTurn, TutorialAction.EndTurn),
            new TutorialStep("자네의 턴이 돌아왔군! 기본 골드 3을 얻고, 마나의 샘에서 마나 3도 얻었네.", TutorialCue.ResourcesReturned),
            new TutorialStep("또 카드 한 장을 드로우해서 파이어볼 카드가 핸드에 들어왔네. 다음은 공격과 이동, 마법을 배워보세.", TutorialCue.DrawReturned),
            // 3. Combat (same practice battle; direct entry stages the authored state)
            new TutorialStep("고블린은 지난 턴에 소환했으니 이제 공격할 수 있네. 보통 유닛은 소환한 턴에는 공격할 수 없고, ‘속공’이 있는 유닛만 소환한 턴에도 공격할 수 있지. 유닛은 내 턴에 1번 공격할 수 있네.", TutorialCue.CombatAttackLimit),
            new TutorialStep("그런데 상대 마스터 앞에 유닛이 서 있군. 이런 배치에서는 ‘전열 차단’을 알아야 하네.", TutorialCue.Frontline),
            new TutorialStep("상대방의 앞칸의 소환물이 전열을 차단하면, 같은 열의 뒤칸은 근접 공격으로 직접 공격할 수 없네.", TutorialCue.FrontlineRules),
            new TutorialStep("앞칸 하나가 뒷줄 전체를 지켜주는 것은 아니네. 바로 뒤의 같은 열만 보호하는 것이지. 소환된 내 고블린을 선택하고 상대 마스터를 터치하여 고블린으로 상대 마스터를 공격 시도해보게.", TutorialCue.BlockedAttackPractice, TutorialAction.AttemptBlockedAttack),
            new TutorialStep("'대상은 전열의 소환물에 의해 보호받고 있습니다.'안내창을 보았나? 고블린은 근접 유닛이라 앞의 적을 먼저 상대해야 하네.", TutorialCue.BlockedAttackResult),
            new TutorialStep("이번에는 원거리 유닛을 써보세. 스켈레톤아처를 소환하고, 다음 내 턴까지 기다려보게.", TutorialCue.RangedSummon, TutorialAction.SummonArcherAndEndTurn),
            new TutorialStep("원거리 공격은 전열 차단을 무시하고 뒤쪽의 적을 공격할 수 있네. 스켈레톤 아처로 다시 마스터를 공격해보게.", TutorialCue.RangedAttackPractice, TutorialAction.RangedMasterAttack),
            new TutorialStep("이렇게 원거리 공격은 마스터 앞에 적이 있어도 닿네. 대신 원거리 공격에는 반격이 없고, 근접 유닛끼리 싸울 때만 반격이 일어나 공격자도 피격자의 공격력만큼 피해를 입지.", TutorialCue.MeleeCounter),
            new TutorialStep("두 유닛의 피해가 함께 적용되므로, 적을 쓰러뜨리는 공격이라도 자네 유닛이 반격으로 함께 쓰러질 수 있네. 고블린으로 상대 고블린을 공격해보게.", TutorialCue.MeleeCounterPractice, TutorialAction.MeleeCounterattack),
            new TutorialStep("이렇게 근접 유닛끼리의 전투는 반격이 적용되므로 두 유닛이 모두 죽을 수 있는 거지. 다음은 데미지의 속성에 대해 알려주겠네. 턴을 종료해보게.", TutorialCue.GolemTurn, TutorialAction.EndTurnForGolem),
            new TutorialStep("공격 방식과 피해 종류는 따로 살펴봐야 하네. 근접이라고 반드시 물리 피해인 것도, 원거리라고 반드시 마법 피해인 것도 아니지.", TutorialCue.DamageTypes),
            new TutorialStep("카드 이미지의 비용 부분의 아래쪽에 공격 방식과 데미지 속성 문양이 그려져있네. 검이면 근접 공격, 활이나 지팡이라면 원거리 공격 유형이라네.", TutorialCue.AttackTypeIcon),
            new TutorialStep("또한 무기의 색깔이 빨간색이면 일반 공격 시 물리 데미지를, 파란색이면 마법 데미지를 입히네. 가끔 무기의 색깔이 흰색인 경우가 있는데, 그런 카드는 방어력을 무시하는 고정 데미지를 입히네.", TutorialCue.DamageTypeColor),
            new TutorialStep("스켈레톤 아처는 빨간색 활 문양이니 일반 공격 시 물리 데미지를 입히는 원거리 유닛이지. 스켈레톤 아처로 골렘을 공격해보게.", TutorialCue.GolemAttackPractice, TutorialAction.AttackGolem),
            new TutorialStep("물리 피해는 물리 방어력으로 줄어드네. 스켈레톤 아처가 골렘에게 물리 피해 10을 입혔는데, 골렘은 물리 방어력이 3이므로 7의 피해를 입은거지.", TutorialCue.PhysicalDefense),
            new TutorialStep("마법 피해는 마법 방어력으로 줄어들고, 고정 피해는 물리 방어력과 마법 방어력을 모두 무시하네. 다만, 무적 같은 별도의 보호 효과까지 무조건 무시하는 것은 아니지.", TutorialCue.MagicDefense),
            new TutorialStep("이제 스펠 카드도 직접 써보세. 파이어볼은 대상에게 마법 데미지 10을 입히는데, 마나의 샘이 주문력을 20 높여주니 이번에는 30의 마법 데미지를 입히지.", TutorialCue.FireballCost),
            new TutorialStep("핸드의 ‘파이어볼’을 상대방 마스터에게 드래그해서 사용해보게.", TutorialCue.FireballPower, TutorialAction.CastPracticeFireball),
            new TutorialStep("잘했네! 소환물을 꾹 누르면 카드와 현재 상태를 자세히 볼 수 있네. 스펠 카드도 꾹 누르면 적용 중인 주문력을 볼 수 있지. 소환된 우리 스켈레톤 아처를 길게 눌러보게.", TutorialCue.OccupantPreviewPractice, TutorialAction.PreviewOccupant),
            new TutorialStep("카드 양옆에서는 특수효과를, 아래에서는 버프와 디버프를, 위에서는 주문력이나 전장 효과처럼 그 소환물에게 영향을 주는 효과를 확인할 수 있네.", TutorialCue.PreviewStatuses),
            new TutorialStep("유닛의 위치를 바꾸고 싶다면 유닛을 선택한 뒤 이동하고 싶은 타일을 누르면 되네. 스켈레톤 아처를 표시한 자리로 옮겨보게.", TutorialCue.UnitMovePractice, TutorialAction.MovePracticeUnit),
            new TutorialStep("다른 이동 가능한 아군 유닛이 있는 타일을 선택하면, 두 유닛의 자리를 서로 바꿀 수도 있네. 스켈레톤 아처와 마스터의 위치를 서로 옮겨보게. ", TutorialCue.UnitSwap, TutorialAction.SwapPracticeUnits),
            new TutorialStep("잘했네. 그런데 이동할 수 없는 소환물들도 있네. 이번에는 건물인 마나의 샘을 한 번 옮겨보게.", TutorialCue.BuildingMovePractice, TutorialAction.AttemptBuildingMove),
            new TutorialStep("건물은 보통 이동할 수 없네. 처음 놓을 때부터 자리를 잘 생각해야 한다는 뜻이지.", TutorialCue.BuildingMoveResult),
            new TutorialStep("과학 문명의 일부 소환물들은 강력한 대신 '전력 소모' 특성이 있어 내 턴이 시작될 때마다 전력을 내야 하네. 당연히 골드로 대신 내도 되지만, 그래도 못 내면 '방전'되어 무력화되고 받는 피해가 세 배가 되지.", TutorialCue.PowerConsumption),
            new TutorialStep("마지막으로 덱이 바닥났을 때를 알아두게. 덱이 빈 뒤 카드를 뽑으려 할 때마다 마스터가 고정 피해를 받네.", TutorialCue.DeckExhaustion),
            new TutorialStep("처음에는 3, 다음에는 6, 그다음에는 9… 뽑지 못할수록 피해가 3씩 커지지.", TutorialCue.DrawFailureFirst),
            new TutorialStep("이제 마지막 공격을 해보세. 연습을 빨리 마칠 수 있도록 상대 마스터의 체력을 낮춰두었네.", TutorialCue.VictorySetup),
            new TutorialStep("스켈레톤아처로 상대 마스터를 공격해보게!", TutorialCue.VictoryAttack, TutorialAction.FinishPracticeBattle),
            new TutorialStep("잘했네! 상대 마스터를 쓰러뜨리고 승리했군. 실제 전투라면 승리가 기록되겠지만, 튜토리얼에서는 계정의 골드나 전적을 바꾸지 않네.", TutorialCue.PracticeVictory),
            // 4. Shop and card upgrades (explanation over the real scenes; no purchase, pack or upgrade practice)
            new TutorialStep("전투를 마쳤으니 전투 준비를 더 단단히 하는 방법도 알아보세. 여기는 상점이라네. 게임 티켓은 광고를 끝까지 보고 무료로 얻거나 골드로 살 수 있네.", TutorialCue.ShopIntro),
            new TutorialStep("카드팩도 골드로 살 수 있지. 팩 하나에서 무작위 카드 다섯 장을 얻는데, 얻은 카드는 지금 쓰는 런 덱이 아니라 카드 강화에 쓰인다네. 산 카드팩은 ‘카드팩 개봉’에서 열면 되네.", TutorialCue.ShopPacks),
            new TutorialStep("이제 보유 카드를 살펴보세. 여기에서는 가지고 있는 카드의 수와 강화 레벨을 확인하고, 카드를 강화할 수 있네.", TutorialCue.CollectionIntro),
            new TutorialStep("카드를 누르면 상세 창이 열리네. 강화에는 그 카드와 골드, ‘별의 조각’이 필요하고, 필요한 양과 오르는 능력치는 Level Up 버튼에 적혀 있지.", TutorialCue.CollectionDetail),
            new TutorialStep("강화는 최대 Lv.3까지 할 수 있네. 별의 조각은 상점에서 사거나 요일 던전과 런 보상으로 얻을 수 있지.", TutorialCue.UpgradeMaximum),
            new TutorialStep("이제 덱을 만들고, 자원을 모으고, 마스터를 지키며 싸우는 법을 배웠네. 자원과 배치, 공격할 순서까지 잘 생각하게. 그럼, 자네의 도전을 응원하겠네!", TutorialCue.TutorialConclusion),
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
        public int Chapter => StepIndex < FirstChapterStep ? 0 : StepIndex < SecondChapterStep ? DeckChapter :
            StepIndex < ThirdChapterStep ? ResourceChapter : StepIndex < FourthChapterStep ? CombatChapter : ShopChapter;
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
        public bool IsDeckBuildingLesson => Chapter == DeckChapter && TutorialRunStarted && !IsDraftReady;
        public bool IsLobbyLesson => Chapter == DeckChapter && IsDraftReady;
        public bool IsBattleLesson => PracticeBattleStarted && (Chapter == ResourceChapter || Chapter == CombatChapter);
        public bool IsLegendaryOpeningOffer => TutorialRunStarted && ManualPickCount == 0 && !IsDraftReady;
        public IReadOnlyList<string> DraftCardIds => _draftCards;
        public IReadOnlyList<string> CurrentOfferCardIds => !TutorialRunStarted || IsDraftReady ? EmptyCards :
            ManualPickCount == 1 && PracticeRerollsUsed > 0 ? PracticeRerollOffer :
            PracticeOffers[Math.Min(ManualPickCount, PracticeOffers.Length - 1)];
        public bool WaitingForAction => !IsComplete && !IsExited && CurrentStep.RequiredAction != TutorialAction.None;

        public bool TryAdvance()
        {
            if (IsComplete || IsExited || WaitingForAction || StepIndex >= Steps.Length - 1) return false;
            StepIndex++;
            if (StepIndex == ResourceBattleStep) PracticeBattleStarted = true;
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

        // 1 restarts from the introduction. 2..4 start that topic from its fixed local state and continue to the end.
        public bool SelectChapter(int chapter)
        {
            if (chapter < 1 || chapter > ChapterCount) return false;
            Restart();
            if (chapter == ResourceChapter) StepIndex = SecondChapterStep;
            else if (chapter == CombatChapter) { StepIndex = ThirdChapterStep; PracticeBattleStarted = true; }
            else if (chapter == ShopChapter) StepIndex = FourthChapterStep;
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
