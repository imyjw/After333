using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class MayhemTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Mayhem.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [TearDown]
        public void TearDown()
        {
            After333Localization.ResetForTests(GameLanguage.Korean);
        }

        [UnityTearDown]
        public IEnumerator LeavePlayModeAfterFailure()
        {
            if (UnityEngine.Application.isPlaying) yield return new ExitPlayMode();
        }

        [Test]
        public void Mayhem_JsonValidatorUpgradeUntargetedAndLocalization_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == MayhemRules.CardId);
            var provider = database.CreateProvider();
            var spell = (ScriptedSpellCardDefinition)provider.GetRequired(MayhemRules.CardId);

            Assert.That(spell.DisplayName, Is.EqualTo("아수라장"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.ScriptedSpell));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(record.ChargeTileFootprint, Is.EqualTo(ChargeTileFootprint.None));
            Assert.That(spell.Cost.Gold, Is.EqualTo(4));
            Assert.That(spell.Cost.Mana + spell.Cost.Qi + spell.Cost.Power, Is.EqualTo(0));
            Assert.That(spell.EffectId, Is.EqualTo(MayhemRules.EffectId));
            Assert.That(record.EffectText, Is.EqualTo(MayhemRules.EffectDescription));
            Assert.That(record.SpecialEffectText, Is.Empty);
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);

            Assert.That(CardUpgradeRules.IsCardUpgradeable(spell), Is.False);
            Assert.That(SpellCardUseRules.RequiresBoardTarget(spell), Is.False);
            Assert.That(SpellCardUseRules.IsUntargeted(spell), Is.True);

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(After333Localization.ResolveUiCardName(MayhemRules.CardId, null), Is.EqualTo("아수라장"));
            Assert.That(After333Localization.TryGetLocalizedCardEffectPlainText(MayhemRules.CardId, GameLanguage.Korean, out var koEffect), Is.True);
            Assert.That(koEffect, Is.EqualTo("전장의 모든 유닛들이 무작위 소환물을 공격한다."));
            Assert.That(After333Localization.ResolveEffectBoxKind(MayhemRules.CardId), Is.EqualTo(CardEffectBoxKind.SpellWithoutStat));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(After333Localization.ResolveUiCardName(MayhemRules.CardId, null), Is.EqualTo("Mayhem"));
            Assert.That(After333Localization.TryGetLocalizedCardEffectPlainText(MayhemRules.CardId, GameLanguage.English, out var enEffect), Is.True);
            Assert.That(enEffect, Is.EqualTo("All units on the battlefield attack a random summon."));
        }

        [Test]
        public void Mayhem_NativeAssetCatalogAndArtwork_AreRegistered()
        {
            var cardAsset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(CardAssetPath);
            Assert.That(cardAsset, Is.Not.Null);
            Assert.That(cardAsset.CardId, Is.EqualTo(MayhemRules.CardId));
            var def = (ScriptedSpellCardDefinition)cardAsset.ToDefinition();
            Assert.That(def.DisplayName, Is.EqualTo("아수라장"));
            Assert.That(cardAsset.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(cardAsset.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(def.Cost.Gold, Is.EqualTo(4));
            Assert.That(def.EffectId, Is.EqualTo(MayhemRules.EffectId));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == MayhemRules.CardId), Is.True);

            var art = Resources.Load<Sprite>("Project333/CardArtwork/Mayhem");
            Assert.That(art, Is.Not.Null);
        }

        [Test]
        public void Mayhem_MastersAndUnitsParticipate_IgnoresSicknessAttacksAndManaCannonCost_SkipsCannotAttackAndZeroAtk()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            // Opening first-seat gold is 3; adding 1 yields exactly 4 gold -> 0 gold & 0 mana left after casting Mayhem.
            var state = CreateBattleState(playerGold: 1);

            // Sick & already-attacked ManaCannon (0 mana/gold available -> still attacks without paying cost!).
            var cannon = new UnitState("p-cannon", ManaCannonRules.CardId, PlayerId.Player, new TileCoord(0, 0),
                AttackType.Ranged, 40, 20, true, false, 0, damageType: DamageType.Magic);
            cannon.HasSummoningSickness = true;
            cannon.RemainingAttacksThisTurn = 0;
            state.PlayerBoard.Place(cannon.Position, cannon);

            // Stunned, Frozen, Drained, Sealbound, and 0-ATK units MUST all be skipped.
            var stunned = new UnitState("p-stun", "Goblin", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, 20, 40, true, false, 0);
            stunned.ApplyStun(2);
            state.PlayerBoard.Place(stunned.Position, stunned);

            var frozen = new UnitState("p-freeze", "Goblin", PlayerId.Player, new TileCoord(2, 0), AttackType.Melee, 20, 40, true, false, 0);
            frozen.ApplyFreeze(2);
            state.PlayerBoard.Place(frozen.Position, frozen);

            var drained = new UnitState("p-drain", "Goblin", PlayerId.Player, new TileCoord(3, 0), AttackType.Melee, 20, 40, true, false, 0);
            drained.IsDrained = true;
            state.PlayerBoard.Place(drained.Position, drained);

            var zeroAtk = new UnitState("p-zero", "Shieldbearer", PlayerId.Player, new TileCoord(4, 0), AttackType.Melee, 0, 40, true, false, 0, hasShielder: true);
            state.PlayerBoard.Place(zeroAtk.Position, zeroAtk);

            // Building (cannot participate as attacker, CAN be targeted).
            var building = new BuildingState("ai-pond", "ManaPond", PlayerId.AI, new TileCoord(0, 0), canAttack: false, attack: 0, maxHp: 30);
            state.AIBoard.Place(building.Position, building);

            // Player Master has RemainingAttacksThisTurn = 1 -> must remain 1 after Mayhem!
            state.Player.Master.RemainingAttacksThisTurn = 1;

            // Deterministic selector: Fisher-Yates identity (max - 1) and target index 0.
            var processor = CreateProcessor(provider, (min, max) => max - 1);
            var card = state.Player.Hand.Add(MayhemRules.CardId);
            processor.Execute(state, PlayerId.Player, new CastScriptedSpellCommand(MayhemRules.CardId, card.RuntimeId));

            // Only eligible attackers: cannon, Player Master, AI Master (3 total). None of stunned/frozen/drained/zeroAtk/building attacked.
            var attackerIds = state.ForcedAttackSteps.Select(s => s.AttackerRuntimeId).ToList();
            Assert.That(attackerIds, Is.EquivalentTo(new[] { "p-cannon", state.Player.Master.RuntimeId, state.AI.Master.RuntimeId }));
            Assert.That(state.Player.Master.RemainingAttacksThisTurn, Is.EqualTo(1), "Mayhem must not consume RemainingAttacksThisTurn.");
            Assert.That(cannon.RemainingAttacksThisTurn, Is.EqualTo(0));
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(0), "Only Mayhem's 4 gold spent; ManaCannon paid 0.");
            Assert.That(state.Player.Resources.Mana, Is.EqualTo(0));
        }

        [Test]
        public void Mayhem_TargetsIncludeBuildings_ExcludesOpponentHidingUntilRevealed_AndExcludesSealbound()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerGold: 10);

            // Stun both Masters so only our controlled units participate as attackers; add a Sealbound unit to verify Sealbound exclusion.
            state.Player.Master.ApplyStun(2);
            state.AI.Master.ApplyStun(2);

            var sealedUnit = new UnitState("ai-sealed", "Goblin", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, 10, 40, true, false, 0);
            sealedUnit.EnterSealbound(2);
            state.AIBoard.Place(sealedUnit.Position, sealedUnit);

            // AI has a Hiding Assassin (25/50) and a Building (ManaPond 0/60).
            var aiHidden = new UnitState("ai-hidden", "Assassin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 25, 50, true, false, 0, hasHiding: true);
            state.AIBoard.Place(aiHidden.Position, aiHidden);

            var aiBuilding = new BuildingState("ai-building", "ManaPond", PlayerId.AI, new TileCoord(1, 0), canAttack: false, attack: 0, maxHp: 60);
            state.AIBoard.Place(aiBuilding.Position, aiBuilding);

            // Player has a non-hiding Goblin (10/100).
            var playerGoblin = new UnitState("p-goblin", "Goblin", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 100, true, false, 0);
            state.PlayerBoard.Place(playerGoblin.Position, playerGoblin);

            // Initially, Player Goblin can target Player Master, AI Master, and aiBuilding — EXCLUDING aiHidden (opponent Hiding) and ai-sealed (Sealbound)!
            var initialTargetsForPlayer = new List<OccupantState>();
            MayhemRules.CollectRandomTargets(state, playerGoblin, initialTargetsForPlayer);
            Assert.That(initialTargetsForPlayer.Select(t => t.RuntimeId),
                Is.EquivalentTo(new[] { state.Player.Master.RuntimeId, state.AI.Master.RuntimeId, "ai-building" }));

            // Initial participants (PlayerBoard then AIBoard): [p-goblin (0), p-master (1), ai-hidden (2), ai-sealed (3), ai-master (4)].
            // After Fisher-Yates (i=4..1) with rolls [4, 3, 2, 1] -> identity order; use roll sequence to place ai-hidden first, then p-goblin!
            // Specifically: swap(4,4), swap(3,3), swap(2,0) -> [ai-hidden, p-master, p-goblin, ai-sealed, ai-master], swap(1,1) -> stays!
            // Step 1 (ai-hidden attacks): targets = [p-goblin (0), p-master (1), ai-building (2), ai-master (3)] -> pick 0 (p-goblin)!
            //   ai-hidden deals 25*2 = 50 critical damage to p-goblin (100->50), counterattack deals 10 to ai-hidden (50->40), AND ai-hidden REVEALS Hiding!
            // Step 2 (p-master): stunned -> skipped!
            // Step 3 (p-goblin attacks): targets now = [p-master (0), ai-hidden (1, newly revealed!), ai-building (2), ai-master (3)] -> pick 1 (ai-hidden)!
            // Step 4 (ai-sealed): sealbound -> skipped! Step 5 (ai-master): stunned -> skipped!
            var rolls = new Queue<int>(new[] { 4, 3, 0, 1, 0, 1 });
            var processor = CreateProcessor(provider, (min, max) => rolls.Count > 0 ? Math.Min(rolls.Dequeue(), max - 1) : 0);
            var card = state.Player.Hand.Add(MayhemRules.CardId);
            processor.Execute(state, PlayerId.Player, new CastScriptedSpellCommand(MayhemRules.CardId, card.RuntimeId));

            Assert.That(state.ForcedAttackSteps.Count, Is.EqualTo(2));
            Assert.That(state.ForcedAttackSteps[0].AttackerRuntimeId, Is.EqualTo("ai-hidden"));
            Assert.That(state.ForcedAttackSteps[0].DeclaredTargetRuntimeId, Is.EqualTo("p-goblin"));
            Assert.That(aiHidden.IsHiding, Is.False);
            Assert.That(state.ForcedAttackSteps[1].AttackerRuntimeId, Is.EqualTo("p-goblin"));
            Assert.That(state.ForcedAttackSteps[1].DeclaredTargetRuntimeId, Is.EqualTo("ai-hidden"),
                "Once the Hiding unit attacked and broke stealth, the next Mayhem attacker must be able to target it.");
            // p-goblin took 50 crit + 25 counter = 75 damage (100 -> 25 HP).
            Assert.That(playerGoblin.CurrentHp, Is.EqualTo(25));
            // ai-hidden took 10 counter + 10 direct = 20 damage (50 -> 30 HP).
            Assert.That(aiHidden.CurrentHp, Is.EqualTo(30));
        }

        [Test]
        public void Mayhem_SkipsDeadUnits_DoesNotAttackWithNewlyInfectedZombie_AndStopsOnMasterDeath()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();

            // Subcase A: Dead unit skipped & newly spawned Zombie does NOT get an extra Mayhem attack.
            var stateA = CreateBattleState(playerGold: 10);
            stateA.Player.Master.ApplyStun(2);
            stateA.AI.Master.ApplyStun(2);

            var zombie = new UnitState("p-zombie", "Zombie", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 30, 50, true, false, 0);
            var victim = new UnitState("ai-victim", "Goblin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 10, 10, true, false, 0);
            stateA.PlayerBoard.Place(zombie.Position, zombie);
            stateA.AIBoard.Place(victim.Position, victim);

            // Initial participants: [p-zombie (0), p-master (1), ai-victim (2), ai-master (3)].
            // Identity shuffle (3,2,1); zombie targets [p-master (0), ai-victim (1), ai-master (2)] -> pick 1 (ai-victim)!
            var rollsA = new Queue<int>(new[] { 3, 2, 1, 1 });
            CreateProcessor(provider, (min, max) => rollsA.Count > 0 ? Math.Min(rollsA.Dequeue(), max - 1) : 0)
                .Execute(stateA, PlayerId.Player, new CastScriptedSpellCommand(MayhemRules.CardId, stateA.Player.Hand.Add(MayhemRules.CardId).RuntimeId));

            // Zombie killed victim and turned it into a new friendly Zombie; only 1 forced attack occurred!
            Assert.That(stateA.ForcedAttackSteps.Count, Is.EqualTo(1));
            Assert.That(stateA.ForcedAttackSteps[0].AttackerRuntimeId, Is.EqualTo("p-zombie"));

            // Subcase B: Master dies on step 1 -> battle ends immediately and remaining attackers do NOT attack.
            var stateB = CreateBattleState(playerGold: 10);
            stateB.AI.Master.CurrentHp = 10;
            var hitter1 = new UnitState("p-hitter1", "OrcWarrior", PlayerId.Player, new TileCoord(0, 0), AttackType.Ranged, 30, 50, true, false, 0);
            var hitter2 = new UnitState("p-hitter2", "OrcWarrior", PlayerId.Player, new TileCoord(1, 0), AttackType.Ranged, 30, 50, true, false, 0);
            stateB.PlayerBoard.Place(hitter1.Position, hitter1);
            stateB.PlayerBoard.Place(hitter2.Position, hitter2);

            // Initial participants: [p-hitter1, p-hitter2, p-master, ai-master]. Keep order (identity shuffle) and pick AI Master (last target).
            var processorB = CreateProcessor(provider, (min, max) => max - 1);
            processorB.Execute(stateB, PlayerId.Player, new CastScriptedSpellCommand(MayhemRules.CardId, stateB.Player.Hand.Add(MayhemRules.CardId).RuntimeId));

            Assert.That(stateB.IsEnded, Is.True);
            Assert.That(stateB.Result.Winner, Is.EqualTo(PlayerId.Player));
            Assert.That(stateB.ForcedAttackSteps.Count, Is.EqualTo(1), "Remaining attackers must stop immediately after Master death.");
        }

        [Test]
        public void Mayhem_ConsumesMasterWeaponDurability_AndNeverTriggersAttackTraps()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerGold: 10);

            // Equip AI Master with 1-durability DemonicSword and install ExplosiveReactiveArmour + TrapReturn on AI.
            state.AI.Master.EquipWeapon(DemonicSwordRules.CardId, 44, 1, AttackType.Melee, DamageType.Physical, grantsLifeSteal: true);
            state.AI.Resources.Add(new ResourceSet(gold: 10, mana: 0, qi: 0, power: 10));
            state.SetActivePlayer(PlayerId.AI);
            var trap1 = state.AI.Hand.Add(ExplosiveReactiveArmourCardRules.CardId);
            var trap2 = state.AI.Hand.Add(TrapReturnCardRules.CardId);
            var trapService = new TrapService(provider);
            trapService.Install(state, PlayerId.AI, ExplosiveReactiveArmourCardRules.CardId, trap1.RuntimeId);
            trapService.Install(state, PlayerId.AI, TrapReturnCardRules.CardId, trap2.RuntimeId);
            state.ClearTrapEvents();
            state.SetActivePlayer(PlayerId.Player);

            // Place melee Player unit that will hit AI Master; neither attack trap may trigger!
            var pUnit = new UnitState("p-melee", "OrcWarrior", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 20, 100, true, false, 0);
            state.PlayerBoard.Place(pUnit.Position, pUnit);

            // Identity shuffle + pick last candidate (AI Master for pUnit).
            var processor = CreateProcessor(provider, (min, max) => max - 1);
            var card = state.Player.Hand.Add(MayhemRules.CardId);
            processor.Execute(state, PlayerId.Player, new CastScriptedSpellCommand(MayhemRules.CardId, card.RuntimeId));

            Assert.That(state.TrapEvents, Is.Empty, "Attack reaction traps must NOT trigger during Mayhem.");
            Assert.That(state.ArmedTraps.Count, Is.EqualTo(2), "Both traps must remain armed and unconsumed.");
            Assert.That(state.AI.Master.HasEquippedWeapon, Is.False, "AI Master's 1-durability weapon must break from attack/counterattack.");
            Assert.That(state.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Broken && e.OwnerId == PlayerId.AI), Is.True);
        }

        [Test]
        public void Mayhem_ShielderAttackingAllyDirectlyBehindDoesNotSelfShield_AndCanCastGuardsEmptyTargetCase()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerGold: 10);
            state.Player.Master.ApplyStun(2);
            state.AI.Master.ApplyStun(2);

            // No eligible attackers at all -> MayhemRules.CanCast must be false!
            Assert.That(MayhemRules.CanCast(state), Is.False);

            // Buffed Shielder at (0,0) directly in front of ally Goblin at (0,1).
            var shielder = new UnitState("p-shielder", "Shieldbearer", PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 15, 50, true, false, 0, hasShielder: true);
            var backAlly = new UnitState("p-back", "Goblin", PlayerId.Player, new TileCoord(0, 1),
                AttackType.Melee, 5, 40, true, false, 0);
            state.PlayerBoard.Place(shielder.Position, shielder);
            state.PlayerBoard.Place(backAlly.Position, backAlly);
            Assert.That(MayhemRules.CanCast(state), Is.True);

            // Initial participants: [p-shielder (0), p-back (1), p-master (2), ai-master (3)].
            // Identity shuffle (3,2,1).
            // Step 1 (p-shielder): targets = [p-back (0), p-master (1), ai-master (2)] -> pick 0 (p-back)!
            // Step 2 (p-back): targets = [p-shielder (0), p-master (1), ai-master (2)] -> pick 0 (p-shielder)!
            var rolls = new Queue<int>(new[] { 3, 2, 1, 0, 0 });
            CreateProcessor(provider, (min, max) => rolls.Count > 0 ? Math.Min(rolls.Dequeue(), max - 1) : 0)
                .Execute(state, PlayerId.Player, new CastScriptedSpellCommand(MayhemRules.CardId, state.Player.Hand.Add(MayhemRules.CardId).RuntimeId));

            // Step 1: shielder hits backAlly (40 -> 25), backAlly counterattacks shielder (50 -> 45).
            // Step 2: backAlly hits shielder (45 -> 40), shielder counterattacks backAlly (25 -> 10).
            Assert.That(backAlly.CurrentHp, Is.EqualTo(10));
            Assert.That(shielder.CurrentHp, Is.EqualTo(40));
        }

        [Test]
        public void Mayhem_OnlineEvents_SplitIntoSequentialPerAttackerGroups_AndPreserveShielderAndFriendlyFireTargets()
        {
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;

            var battleEvents = new List<BattleEventDto>
            {
                new BattleEventDto
                {
                    EventType = BattleEventType.SpellCast,
                    CardId = MayhemRules.CardId,
                    SourceOwnerId = PlayerId.Player
                },
                // Step 0: Friendly-fire Player(0,0) -> Player(2,0), with counterattack damage targeting attacker listed first.
                new BattleEventDto
                {
                    EventType = BattleEventType.AttackStarted,
                    EffectId = MayhemRules.EffectId,
                    SourceOwnerId = PlayerId.Player,
                    SourceCoord = new TileCoordDto { Column = 0, Row = 0 },
                    TargetOwnerId = PlayerId.Player,
                    TargetCoord = new TileCoordDto { Column = 2, Row = 0 },
                    SourceRuntimeId = "p-att-0",
                    SourceCardId = "OrcWarrior",
                    TargetRuntimeId = "p-def-0",
                    TargetCardId = "Goblin",
                    AttackType = AttackType.Melee,
                    DamageType = DamageType.Physical
                },
                new BattleEventDto
                {
                    EventType = BattleEventType.DamageApplied,
                    SourceOwnerId = PlayerId.Player,
                    TargetOwnerId = PlayerId.Player,
                    TargetCoord = new TileCoordDto { Column = 0, Row = 0 },
                    RuntimeId = "p-att-0",
                    Amount = 5,
                    HpBefore = 30,
                    HpAfter = 25,
                    ValueCause = BattleValueChangeCause.Counterattack
                },
                new BattleEventDto
                {
                    EventType = BattleEventType.DamageApplied,
                    SourceOwnerId = PlayerId.Player,
                    TargetOwnerId = PlayerId.Player,
                    TargetCoord = new TileCoordDto { Column = 2, Row = 0 },
                    RuntimeId = "p-def-0",
                    Amount = 10,
                    HpBefore = 20,
                    HpAfter = 10,
                    ValueCause = BattleValueChangeCause.NormalAttack
                },
                // Step 1: AI(1,0) -> Player(3,1) intercepted by Shielder at Player(3,0) via TargetCoords.
                new BattleEventDto
                {
                    EventType = BattleEventType.AttackStarted,
                    EffectId = MayhemRules.EffectId,
                    SourceOwnerId = PlayerId.AI,
                    SourceCoord = new TileCoordDto { Column = 1, Row = 0 },
                    TargetOwnerId = PlayerId.Player,
                    TargetCoord = new TileCoordDto { Column = 3, Row = 1 },
                    TargetCoords = new List<TileCoordDto> { new TileCoordDto { Column = 3, Row = 0 } },
                    SourceRuntimeId = "ai-att-1",
                    SourceCardId = "Goblin",
                    TargetRuntimeId = "p-back",
                    TargetCardId = "SkeletonArcher",
                    AttackType = AttackType.Melee,
                    DamageType = DamageType.Physical
                },
                new BattleEventDto
                {
                    EventType = BattleEventType.DamageApplied,
                    SourceOwnerId = PlayerId.AI,
                    TargetOwnerId = PlayerId.Player,
                    TargetCoord = new TileCoordDto { Column = 3, Row = 0 },
                    RuntimeId = "p-shielder",
                    Amount = 8,
                    HpBefore = 40,
                    HpAfter = 32,
                    ValueCause = BattleValueChangeCause.NormalAttack
                }
            };

            var buildGroups = typeof(BattleBootstrapper).GetMethod("BuildOnlineAnimationGroups", HiddenStatic);
            Assert.IsNotNull(buildGroups);
            var groups = (IReadOnlyList<IReadOnlyList<BattleEventDto>>)buildGroups.Invoke(null, new object[] { battleEvents, null });
            Assert.That(groups.Count, Is.EqualTo(3), "SpellCast + 2 distinct AttackStarted steps must stay separate.");
            Assert.That(groups[0][0].EventType, Is.EqualTo(BattleEventType.SpellCast));
            Assert.That(groups[1][0].EventType, Is.EqualTo(BattleEventType.AttackStarted));
            Assert.That(groups[2][0].EventType, Is.EqualTo(BattleEventType.AttackStarted));

            var host = new GameObject("MayhemOnlineGroupTestHost");
            host.SetActive(false);
            try
            {
                var bootstrapper = host.AddComponent<BattleBootstrapper>();
                var buildRequest = typeof(BattleBootstrapper).GetMethod("BuildOnlineAttackAnimationRequest", Hidden);
                Assert.IsNotNull(buildRequest);

                var req0 = buildRequest.Invoke(bootstrapper, new object[] { groups[1][0], groups[1] });
                Assert.IsNotNull(req0);
                var reqType = req0.GetType();
                Assert.That((TileCoord)reqType.GetProperty("TravelTargetCoord").GetValue(req0),
                    Is.EqualTo(new TileCoord(2, 0)),
                    "Friendly-fire counterattack damage on the attacker must NOT hijack TravelTargetCoord.");
                Assert.That((bool)reqType.GetProperty("DefenderCounterattacked").GetValue(req0), Is.True);
                Assert.That((bool)reqType.GetProperty("ProjectDeferredHpOnImpact").GetValue(req0), Is.True);

                var req1 = buildRequest.Invoke(bootstrapper, new object[] { groups[2][0], groups[2] });
                Assert.IsNotNull(req1);
                Assert.That((TileCoord)reqType.GetProperty("TravelTargetCoord").GetValue(req1),
                    Is.EqualTo(new TileCoord(3, 0)),
                    "Shielder redirect carried in AttackStarted.TargetCoords must drive TravelTargetCoord.");
                Assert.That((bool)reqType.GetProperty("ProjectDeferredHpOnImpact").GetValue(req1), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [UnityTest]
        public IEnumerator Mayhem_OnlineAnimationGroups_PlayAttackersStrictlySequentially_AndHoldPendingUntilComplete()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();
            yield return RunOnlineMayhemSequentialPlayback();
            yield return new ExitPlayMode();
        }

        private static IEnumerator RunOnlineMayhemSequentialPlayback()
        {
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

            var fixture = new GameObject("MayhemSequentialFixture");
            try
            {
                var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                canvasGo.transform.SetParent(fixture.transform, false);
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;

                TileTextView MakeTile(PlayerId owner, TileCoord coord, Vector2 pos, OccupantState occupant)
                {
                    var go = new GameObject($"Tile_{owner}_{coord.Column}_{coord.Row}", typeof(RectTransform), typeof(Image), typeof(TileView), typeof(TileTextView));
                    go.transform.SetParent(canvasGo.transform, false);
                    var rt = (RectTransform)go.transform;
                    rt.sizeDelta = new Vector2(120f, 120f);
                    rt.anchoredPosition = pos;
                    var tv = go.GetComponent<TileView>();
                    tv.Configure(owner, coord.Column, coord.Row);
                    tv.Present(occupant);
                    var ttv = go.GetComponent<TileTextView>();
                    ttv.SetTile(tv.Title, tv.Content, true);
                    return ttv;
                }

                var att1Occ = new UnitState("p-att-1", "OrcWarrior", PlayerId.Player, new TileCoord(0, 0), AttackType.Melee, 10, 40, true, false, 0);
                var att2Occ = new UnitState("p-att-2", "Goblin", PlayerId.Player, new TileCoord(1, 0), AttackType.Melee, 8, 30, true, false, 0);
                var defOcc = new UnitState("ai-def-1", "OrcWarrior", PlayerId.AI, new TileCoord(0, 0), AttackType.Melee, 10, 100, true, false, 0);

                var att1View = MakeTile(PlayerId.Player, att1Occ.Position, new Vector2(-300f, 0f), att1Occ);
                var att2View = MakeTile(PlayerId.Player, att2Occ.Position, new Vector2(-150f, 0f), att2Occ);
                var defView = MakeTile(PlayerId.AI, defOcc.Position, new Vector2(250f, 0f), defOcc);

                var hostGo = new GameObject("MayhemSequentialHost");
                hostGo.transform.SetParent(fixture.transform, false);
                hostGo.SetActive(false);
                var bootstrapper = hostGo.AddComponent<BattleBootstrapper>();
                var screen = hostGo.AddComponent<BattleScreenPresenter>();
                var board = hostGo.AddComponent<BoardPresenter>();
                typeof(BattleBootstrapper).GetField("_battleScreenPresenter", Hidden).SetValue(bootstrapper, screen);
                typeof(BattleScreenPresenter).GetField("_boardPresenter", Hidden).SetValue(screen, board);
                typeof(BoardPresenter).GetField("_playerTileViews", Hidden).SetValue(board, new[] { att1View.GetComponent<TileView>(), att2View.GetComponent<TileView>() });
                typeof(BoardPresenter).GetField("_aiTileViews", Hidden).SetValue(board, new[] { defView.GetComponent<TileView>() });
                typeof(BattleBootstrapper).GetField("_attackRunDuration", Hidden).SetValue(bootstrapper, 0.12f);
                typeof(BattleBootstrapper).GetField("_attackImpactDelay", Hidden).SetValue(bootstrapper, 0.06f);
                typeof(BattleBootstrapper).GetField("_attackReactionDuration", Hidden).SetValue(bootstrapper, 0.06f);
                typeof(BattleBootstrapper).GetField("_valuePopupCascadeDelay", Hidden).SetValue(bootstrapper, 0.02f);

                Canvas.ForceUpdateCanvases();
                yield return null;

                var att1Origin = att1View.GetVisualWorldPosition();
                var att2Origin = att2View.GetVisualWorldPosition();

                var events = new List<BattleEventDto>
                {
                    new BattleEventDto { EventType = BattleEventType.SpellCast, CardId = MayhemRules.CardId, SourceOwnerId = PlayerId.Player },
                    new BattleEventDto
                    {
                        EventType = BattleEventType.AttackStarted,
                        EffectId = MayhemRules.EffectId,
                        SourceOwnerId = PlayerId.Player,
                        SourceCoord = new TileCoordDto { Column = 0, Row = 0 },
                        TargetOwnerId = PlayerId.AI,
                        TargetCoord = new TileCoordDto { Column = 0, Row = 0 },
                        SourceRuntimeId = att1Occ.RuntimeId,
                        SourceCardId = att1Occ.CardId,
                        TargetRuntimeId = defOcc.RuntimeId,
                        TargetCardId = defOcc.CardId,
                        AttackType = AttackType.Melee,
                        DamageType = DamageType.Physical
                    },
                    new BattleEventDto
                    {
                        EventType = BattleEventType.DamageApplied,
                        SourceOwnerId = PlayerId.Player,
                        TargetOwnerId = PlayerId.AI,
                        TargetCoord = new TileCoordDto { Column = 0, Row = 0 },
                        RuntimeId = defOcc.RuntimeId,
                        Amount = 10,
                        HpBefore = 100,
                        HpAfter = 90,
                        ValueCause = BattleValueChangeCause.NormalAttack
                    },
                    new BattleEventDto
                    {
                        EventType = BattleEventType.AttackStarted,
                        EffectId = MayhemRules.EffectId,
                        SourceOwnerId = PlayerId.Player,
                        SourceCoord = new TileCoordDto { Column = 1, Row = 0 },
                        TargetOwnerId = PlayerId.AI,
                        TargetCoord = new TileCoordDto { Column = 0, Row = 0 },
                        SourceRuntimeId = att2Occ.RuntimeId,
                        SourceCardId = att2Occ.CardId,
                        TargetRuntimeId = defOcc.RuntimeId,
                        TargetCardId = defOcc.CardId,
                        AttackType = AttackType.Melee,
                        DamageType = DamageType.Physical
                    },
                    new BattleEventDto
                    {
                        EventType = BattleEventType.DamageApplied,
                        SourceOwnerId = PlayerId.Player,
                        TargetOwnerId = PlayerId.AI,
                        TargetCoord = new TileCoordDto { Column = 0, Row = 0 },
                        RuntimeId = defOcc.RuntimeId,
                        Amount = 8,
                        HpBefore = 90,
                        HpAfter = 82,
                        ValueCause = BattleValueChangeCause.NormalAttack
                    }
                };

                const BindingFlags HiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;
                var groups = (IReadOnlyList<IReadOnlyList<BattleEventDto>>)typeof(BattleBootstrapper)
                    .GetMethod("BuildOnlineAnimationGroups", HiddenStatic)
                    .Invoke(null, new object[] { events, null });
                var innerSeq = (IEnumerator)typeof(BattleBootstrapper)
                    .GetMethod("PlayOnlineBattleEventAnimationGroups", Hidden)
                    .Invoke(bootstrapper, new object[] { groups });
                var trackedSeq = (IEnumerator)typeof(BattleBootstrapper)
                    .GetMethod("TrackOnlineMayhemSequence", Hidden)
                    .Invoke(bootstrapper, new object[] { innerSeq });

                var runner = fixture.AddComponent<MayhemCoroutineRunner>();
                var done = false;
                runner.StartCoroutine(RunUntilDone(trackedSeq, () => done = true));
                Assert.That(bootstrapper.IsMayhemOnlinePresentationPending, Is.True,
                    "IsMayhemOnlinePresentationPending must activate immediately when Mayhem playback starts.");
                Assert.That(bootstrapper.IsBusy, Is.True);

                var att1Moved = false;
                var att2Moved = false;
                var bothMovedSimultaneously = false;
                var att2MovedBeforeAtt1Returned = false;
                var att1ReturnedAfterMoving = false;
                var deadline = Time.realtimeSinceStartup + 8f;
                while (!done && Time.realtimeSinceStartup < deadline)
                {
                    var d1 = Vector3.Distance(att1View.GetVisualWorldPosition(), att1Origin);
                    var d2 = Vector3.Distance(att2View.GetVisualWorldPosition(), att2Origin);
                    var m1 = d1 > 1f;
                    var m2 = d2 > 1f;
                    if (m1) att1Moved = true;
                    if (att1Moved && !m1) att1ReturnedAfterMoving = true;
                    if (m2)
                    {
                        att2Moved = true;
                        if (!att1ReturnedAfterMoving) att2MovedBeforeAtt1Returned = true;
                    }
                    if (m1 && m2) bothMovedSimultaneously = true;
                    yield return null;
                }

                Assert.That(done, Is.True, "Sequential Mayhem playback must complete cleanly.");
                Assert.That(bootstrapper.IsMayhemOnlinePresentationPending, Is.False, "Pending flag must clear after final attacker.");
                Assert.That(att1Moved, Is.True, "First attacker must travel toward its target.");
                Assert.That(att2Moved, Is.True, "Second attacker must travel toward its target.");
                Assert.That(bothMovedSimultaneously, Is.False, "Attackers must move strictly one at a time, never simultaneously.");
                Assert.That(att2MovedBeforeAtt1Returned, Is.False, "Second attacker must not start moving until the first attacker finishes.");
                Assert.That(Vector3.Distance(att1View.GetVisualWorldPosition(), att1Origin), Is.LessThan(0.5f));
                Assert.That(Vector3.Distance(att2View.GetVisualWorldPosition(), att2Origin), Is.LessThan(0.5f));
            }
            finally
            {
                Object.DestroyImmediate(fixture);
            }
        }

        private static IEnumerator RunUntilDone(IEnumerator routine, Action onComplete)
        {
            yield return routine;
            onComplete?.Invoke();
        }

        private sealed class MayhemCoroutineRunner : MonoBehaviour { }

        private static BattleState CreateBattleState(int playerGold)
        {
            var deck = Enumerable.Repeat("Goblin", 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.Player.Resources.Add(new ResourceSet(gold: playerGold, mana: 0, qi: 0, power: 0));
            return state;
        }

        private static BattleCommandProcessor CreateProcessor(
            ICardDefinitionProvider provider,
            Func<int, int, int> randomRange = null)
        {
            return new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider, ZeroCardUpgradeLevelProvider.Instance, randomRange),
                new MoveService(),
                new AttackService(new TargetingService()),
                new EndTurnService());
        }
    }
}
