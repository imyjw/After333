using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.OwnedCards;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class WeaponSystemTests
    {
        private const string TestSwordId = "TestMagicSword";
        private const string TestBowId = "TestRangedBow";
        private const string TestStaffId = "TestMagicStaff";

        [UnityTearDown]
        public IEnumerator TearDownPlayMode()
        {
            After333Localization.SetLanguage(GameLanguage.Korean);
            if (UnityEngine.Application.isPlaying)
            {
                yield return new ExitPlayMode();
            }
        }

        [Test]
        public void JsonDatabase_AndValidator_AcceptValidWeaponSpell_AndRejectInvalidMetadata()
        {
            const string validJson = @"{
                ""schemaVersion"": 1,
                ""cards"": [
                    {
                        ""id"": ""TestMagicSword"",
                        ""displayName"": ""테스트 마검"",
                        ""definitionType"": ""WeaponSpell"",
                        ""rarity"": ""Rare"",
                        ""includeInDraft"": false,
                        ""includeInRewards"": false,
                        ""affiliation"": ""Fantasy"",
                        ""chargeTileFootprint"": ""None"",
                        ""effectText"": ""내 마스터에게 장착한다."",
                        ""specialEffectText"": ""무기"",
                        ""cost"": { ""mana"": 2, ""qi"": 0, ""power"": 0, ""gold"": 0 },
                        ""hasWeapon"": true,
                        ""attackType"": ""Melee"",
                        ""damageType"": ""Magic"",
                        ""attack"": 20,
                        ""durability"": 2
                    }
                ]
            }";

            var validation = CardDatabaseValidator.ValidateJson(validJson);
            var cardErrors = validation.Errors.Where(e => !e.StartsWith("Draft pool requires", StringComparison.Ordinal)).ToList();
            Assert.That(cardErrors, Is.Empty, string.Join("; ", cardErrors));

            var definitions = JsonCardDefinitionDatabase.FromJson(validJson).ToDefinitions();
            Assert.That(definitions.Count, Is.EqualTo(1));
            var weapon = definitions[0] as WeaponSpellCardDefinition;
            Assert.That(weapon, Is.Not.Null);
            Assert.That(weapon.CardType, Is.EqualTo(CardType.Spell));
            Assert.That(weapon.HasWeapon, Is.True);
            Assert.That(weapon.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(weapon.DamageType, Is.EqualTo(DamageType.Magic));
            Assert.That(weapon.Attack, Is.EqualTo(20));
            Assert.That(weapon.Durability, Is.EqualTo(2));
            Assert.That(SpellCardUseRules.IsUntargeted(weapon), Is.False);

            // CardStatDisplay matches Unit/Building 2-stat layout (bottom-left ATK, bottom-right Durability).
            Assert.That(CardStatDisplay.TryCreate(weapon, 0, out var stats), Is.True);
            Assert.That(stats.Attack, Is.EqualTo(20));
            Assert.That(stats.Hp, Is.EqualTo(2));
            Assert.That(stats.HasHp, Is.True);
            Assert.That(CardStatDisplay.TryGetSpellBadge(weapon, 0, 0, out _, out _), Is.False);

            // Invalid weapon: zero durability and missing keyword in specialEffectText.
            const string invalidJson = @"{
                ""schemaVersion"": 1,
                ""cards"": [
                    {
                        ""id"": ""BadWeapon"",
                        ""displayName"": ""잘못된 무기"",
                        ""definitionType"": ""WeaponSpell"",
                        ""rarity"": ""Common"",
                        ""affiliation"": ""Neutral"",
                        ""chargeTileFootprint"": ""None"",
                        ""effectText"": """",
                        ""specialEffectText"": """",
                        ""cost"": { ""gold"": 1 },
                        ""hasWeapon"": true,
                        ""attackType"": ""Melee"",
                        ""damageType"": ""Physical"",
                        ""attack"": 10,
                        ""durability"": 0
                    }
                ]
            }";

            var invalidResult = CardDatabaseValidator.ValidateJson(invalidJson);
            Assert.That(invalidResult.IsValid, Is.False);
            Assert.That(invalidResult.Errors.Any(e => e.Contains("positive durability")), Is.True);
            Assert.That(invalidResult.Errors.Any(e => e.Contains("special-effect text")), Is.True);
        }

        [Test]
        public void Equip_Replace_DurabilityOnAttackAndCounterattack_AndRestoreOnBreak()
        {
            var sword = CreateWeapon(TestSwordId, "테스트 마검", AttackType.Melee, DamageType.Magic, attack: 20, durability: 2, goldCost: 1);
            var bow = CreateWeapon(TestBowId, "테스트 활", AttackType.Ranged, DamageType.Physical, attack: 15, durability: 2, goldCost: 1);
            var provider = new InMemoryCardDefinitionProvider(new CardDefinition[] { sword, bow });
            var processor = CreateProcessor(provider);
            var battle = CreateMainPhaseBattle();

            battle.Player.Resources.Add(new ResourceSet(0, 0, 0, 5));
            battle.Player.Hand.Add(TestSwordId);
            battle.Player.Hand.Add(TestBowId);

            // Existing non-weapon Master attack buff must be preserved across equip, replace, and break.
            battle.Player.Master.ApplyCombatStatBuff(DaehwandanCardRules.CardId, attackBonus: 10);
            Assert.That(battle.Player.Master.Attack, Is.EqualTo(13));

            var enemyUnit = new UnitState(
                "enemy-u1", "Goblin", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, attack: 10, maxHp: 100, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            enemyUnit.HasSummoningSickness = false;
            battle.AIBoard.Place(enemyUnit.Position, enemyUnit);

            // Reject targeting opponent Master or own unit.
            Assert.Throws<InvalidOperationException>(() =>
                processor.Execute(battle, PlayerId.Player,
                    new CastWeaponSpellCommand(TestSwordId, PlayerId.AI, battle.AI.Master.Position)));

            // Equip sword onto own Master.
            processor.Execute(battle, PlayerId.Player,
                new CastWeaponSpellCommand(TestSwordId, PlayerId.Player, battle.Player.Master.Position));
            Assert.That(battle.Player.Master.HasEquippedWeapon, Is.True);
            Assert.That(battle.Player.Master.Attack, Is.EqualTo(33)); // 3 base + 10 buff + 20 weapon
            Assert.That(battle.Player.Master.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(battle.Player.Master.DamageType, Is.EqualTo(DamageType.Magic));
            Assert.That(battle.Player.Master.EquippedWeaponDurability, Is.EqualTo(2));

            // Attack enemy unit -> deals 33 Magic damage, durability 2 -> 1.
            processor.Execute(battle, PlayerId.Player,
                new AttackCommand(battle.Player.Master.Position, enemyUnit.Position));
            Assert.That(enemyUnit.CurrentHp, Is.EqualTo(67));
            Assert.That(battle.Player.Master.EquippedWeaponDurability, Is.EqualTo(1));
            Assert.That(battle.Player.Master.HasEquippedWeapon, Is.True);

            // End turn so AI melee unit attacks Player Master -> Player Master counterattacks -> durability 1 -> 0 -> breaks!
            battle.SetActivePlayer(PlayerId.AI);
            battle.SetPhase(PhaseType.Main);
            enemyUnit.RemainingAttacksThisTurn = 1;
            processor.Execute(battle, PlayerId.AI,
                new AttackCommand(enemyUnit.Position, battle.Player.Master.Position));

            Assert.That(enemyUnit.CurrentHp, Is.EqualTo(34)); // took 33 Magic counterattack
            Assert.That(battle.Player.Master.HasEquippedWeapon, Is.False);
            Assert.That(battle.Player.Master.EquippedWeaponDurability, Is.EqualTo(0));
            Assert.That(battle.Player.Master.Attack, Is.EqualTo(13)); // 3 base + 10 Daehwandan preserved!
            Assert.That(battle.Player.Master.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(battle.Player.Master.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(battle.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Broken && e.CardId == TestSwordId && !e.WasReplaced), Is.True);

            // Now equip bow, then replace it immediately with another sword -> bow breaks (WasReplaced=true), sword active.
            battle.SetActivePlayer(PlayerId.Player);
            battle.SetPhase(PhaseType.Main);
            battle.Player.Hand.Add(TestSwordId);
            processor.Execute(battle, PlayerId.Player,
                new CastWeaponSpellCommand(TestBowId, PlayerId.Player, battle.Player.Master.Position));
            Assert.That(battle.Player.Master.EquippedWeaponCardId, Is.EqualTo(TestBowId));
            Assert.That(battle.Player.Master.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(battle.Player.Master.Attack, Is.EqualTo(28)); // 13 + 15

            processor.Execute(battle, PlayerId.Player,
                new CastWeaponSpellCommand(TestSwordId, PlayerId.Player, battle.Player.Master.Position));
            Assert.That(battle.Player.Master.EquippedWeaponCardId, Is.EqualTo(TestSwordId));
            Assert.That(battle.Player.Master.Attack, Is.EqualTo(33)); // no stacking!
            Assert.That(battle.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Broken && e.CardId == TestBowId && e.WasReplaced), Is.True);
            Assert.That(battle.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Equipped && e.CardId == TestSwordId && e.WasReplaced), Is.True);
        }

        [Test]
        public void RangedWeapon_BypassesFrontRow_DoesNotCounterattack_AndPreservesDurabilityWhenAttacked()
        {
            var bow = CreateWeapon(TestBowId, "테스트 활", AttackType.Ranged, DamageType.Physical, attack: 17, durability: 2, goldCost: 1);
            var provider = new InMemoryCardDefinitionProvider(new CardDefinition[] { bow });
            var processor = CreateProcessor(provider);
            var battle = CreateMainPhaseBattle();

            battle.Player.Resources.Add(new ResourceSet(0, 0, 0, 3));
            battle.Player.Hand.Add(TestBowId);

            // Enemy front-row blocker protects enemy Master from Melee attacks.
            var blocker = new UnitState(
                "enemy-blocker", "OrcWarrior", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, attack: 10, maxHp: 50, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            blocker.HasSummoningSickness = false;
            battle.AIBoard.Place(blocker.Position, blocker);

            // Equip ranged bow -> Master can attack enemy back-row Master directly past the blocker.
            processor.Execute(battle, PlayerId.Player,
                new CastWeaponSpellCommand(TestBowId, PlayerId.Player, battle.Player.Master.Position));

            var targeting = new TargetingService();
            Assert.That(targeting.CanTarget(battle, PlayerId.Player, battle.Player.Master.Position, battle.AI.Master.Position), Is.True);

            processor.Execute(battle, PlayerId.Player,
                new AttackCommand(battle.Player.Master.Position, battle.AI.Master.Position));
            Assert.That(battle.AI.Master.CurrentHp, Is.EqualTo(333 - 20)); // 3 + 17
            Assert.That(battle.Player.Master.EquippedWeaponDurability, Is.EqualTo(1));

            // Enemy melee attacks Player Master holding ranged bow -> no counterattack, durability stays 1!
            battle.SetActivePlayer(PlayerId.AI);
            battle.SetPhase(PhaseType.Main);
            blocker.RemainingAttacksThisTurn = 1;
            processor.Execute(battle, PlayerId.AI,
                new AttackCommand(blocker.Position, battle.Player.Master.Position));
            Assert.That(blocker.CurrentHp, Is.EqualTo(50), "Ranged Master must not counterattack.");
            Assert.That(battle.Player.Master.EquippedWeaponDurability, Is.EqualTo(1), "No counterattack means no durability consumed.");
        }

        [Test]
        public void Durability_ConsumesOnZeroDamageInvincibleHit_NotOnTrapCancelledAttack_AndSurvivesSilence()
        {
            var staff = CreateWeapon(TestStaffId, "테스트 지팡이", AttackType.Ranged, DamageType.Magic, attack: 25, durability: 3, goldCost: 1);
            var rebound = new TrapSpellCardDefinition(
                ReboundingQiCardRules.CardId,
                ReboundingQiCardRules.DisplayName,
                new ResourceSet(0, 1, 0, 0),
                TrapTriggerType.EnemyUnitAttacksUnit,
                TrapEffectType.CancelAttackAndDamageAttackerPhysical,
                damage: 10);
            var provider = new InMemoryCardDefinitionProvider(new CardDefinition[] { staff, rebound });
            var processor = CreateProcessor(provider);
            var battle = CreateMainPhaseBattle();

            battle.Player.Resources.Add(new ResourceSet(0, 0, 0, 3));
            battle.Player.Hand.Add(TestStaffId);
            battle.Player.Master.ApplyCombatStatBuff(DaehwandanCardRules.CardId, attackBonus: 10);

            processor.Execute(battle, PlayerId.Player,
                new CastWeaponSpellCommand(TestStaffId, PlayerId.Player, battle.Player.Master.Position));

            // 1. Silence (Erasure) clears Daehwandan buff (+10) but keeps equipped weapon intact (user decision A1).
            battle.Player.Master.ApplyErasure();
            Assert.That(battle.Player.Master.IsErasure, Is.True);
            Assert.That(battle.Player.Master.HasEquippedWeapon, Is.True);
            Assert.That(battle.Player.Master.Attack, Is.EqualTo(28)); // 3 base + 25 weapon (buff erased)
            Assert.That(battle.Player.Master.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(battle.Player.Master.DamageType, Is.EqualTo(DamageType.Magic));
            Assert.That(battle.Player.Master.EquippedWeaponDurability, Is.EqualTo(3));

            // 2. Trap cancels Master's attack -> durability does NOT decrease (user decision A2).
            battle.AI.Resources.Add(new ResourceSet(0, 2, 0, 0));
            battle.ArmedTraps.Add(new ArmedTrapState(
                "trap-1", PlayerId.AI, ReboundingQiCardRules.CardId,
                TrapTriggerType.EnemyUnitAttacksUnit, TrapEffectType.CancelAttackAndDamageAttackerPhysical,
                new ResourceSet(0, 1, 0, 0), installedTurn: 1, effectAmount: 10));

            processor.Execute(battle, PlayerId.Player,
                new AttackCommand(battle.Player.Master.Position, battle.AI.Master.Position));
            Assert.That(battle.LastAttackResolution.WasCancelledByTrap, Is.True);
            Assert.That(battle.Player.Master.EquippedWeaponDurability, Is.EqualTo(3),
                "Trap-canceled attack must not consume weapon durability.");

            // 3. Executed attack against an Invincible enemy (0 damage) DOES consume 1 durability (user decision A2).
            battle.Player.Master.RemainingAttacksThisTurn = 1;
            battle.AI.Master.AddInvincibleEffect(InvincibleDurationType.Always);
            processor.Execute(battle, PlayerId.Player,
                new AttackCommand(battle.Player.Master.Position, battle.AI.Master.Position));
            Assert.That(battle.AI.Master.CurrentHp, Is.EqualTo(333));
            Assert.That(battle.Player.Master.EquippedWeaponDurability, Is.EqualTo(2),
                "Executed attack must consume durability even when final damage is 0.");
        }

        [Test]
        public void OnlineViewFactoryAndProjector_RoundTripEquippedWeapon()
        {
            var battle = CreateMainPhaseBattle();
            battle.Player.Master.EquipWeapon(TestStaffId, 22, 3, AttackType.Ranged, DamageType.Magic);
            battle.Player.Master.TryConsumeWeaponDurability(out _); // 2/3
            battle.AI.Master.EquipWeapon(TestSwordId, 18, 2, AttackType.Melee, DamageType.Fixed);

            var factory = new BattleStateViewFactory();
            var view = factory.CreateForPlayer(battle, "match-wpn", PlayerId.Player);
            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(view);

            Assert.That(projected.Player.Master.HasEquippedWeapon, Is.True);
            Assert.That(projected.Player.Master.EquippedWeaponCardId, Is.EqualTo(TestStaffId));
            Assert.That(projected.Player.Master.EquippedWeaponAttackBonus, Is.EqualTo(22));
            Assert.That(projected.Player.Master.EquippedWeaponDurability, Is.EqualTo(2));
            Assert.That(projected.Player.Master.EquippedWeaponMaxDurability, Is.EqualTo(3));
            Assert.That(projected.Player.Master.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(projected.Player.Master.DamageType, Is.EqualTo(DamageType.Magic));
            Assert.That(projected.Player.Master.Attack, Is.EqualTo(25));

            Assert.That(projected.AI.Master.HasEquippedWeapon, Is.True);
            Assert.That(projected.AI.Master.EquippedWeaponCardId, Is.EqualTo(TestSwordId));
            Assert.That(projected.AI.Master.EquippedWeaponDurability, Is.EqualTo(2));
            Assert.That(projected.AI.Master.DamageType, Is.EqualTo(DamageType.Fixed));
            Assert.That(projected.AI.Master.Attack, Is.EqualTo(21));
        }

        [Test]
        public void AiActionGenerator_AndLethalSolver_EquipRangedWeaponToFinishProtectedMaster()
        {
            var bow = CreateWeapon(TestBowId, "테스트 활", AttackType.Ranged, DamageType.Physical, attack: 30, durability: 2, goldCost: 1);
            var provider = new InMemoryCardDefinitionProvider(new CardDefinition[] { bow });
            var battle = CreateMainPhaseBattle();
            battle.SetActivePlayer(PlayerId.AI);
            battle.AI.Resources.Add(new ResourceSet(0, 0, 0, 2));
            battle.AI.Hand.Add(TestBowId);
            battle.Player.Master.CurrentHp = 30;

            // Player has a front-row blocker so AI Master (base ATK 3 Melee) cannot reach Player Master without equipping the ranged bow.
            var blocker = new UnitState(
                "p-blocker", "OrcWarrior", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, attack: 10, maxHp: 80, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            battle.PlayerBoard.Place(blocker.Position, blocker);

            var aiDecision = new AiDecisionService(provider, ZeroCardUpgradeLevelProvider.Instance);
            var candidates = aiDecision.GenerateCandidateFirstCommands(battle);
            Assert.That(candidates.Any(c => c is CastWeaponSpellCommand), Is.True);

            var firstCommand = aiDecision.GetNextCommand(battle);
            Assert.That(firstCommand, Is.TypeOf<CastWeaponSpellCommand>());
            var processor = CreateProcessor(provider);
            processor.Execute(battle, PlayerId.AI, firstCommand);
            var secondCommand = aiDecision.GetNextCommand(battle);
            Assert.That(secondCommand, Is.TypeOf<AttackCommand>());
            processor.Execute(battle, PlayerId.AI, secondCommand);
            Assert.That(battle.Player.Master.CurrentHp, Is.LessThanOrEqualTo(0),
                "AI should equip the ranged weapon to bypass the blocker and finish Player Master.");
        }

        [Test]
        public void Tooltips_OwnedDetail_Formatter_AndCombatLog_SupportWeaponInKoreanAndEnglish()
        {
            var weapon = CreateWeapon(TestSwordId, "테스트 마검", AttackType.Melee, DamageType.Magic, attack: 20, durability: 2, goldCost: 1);

            // Korean tooltip exact match
            After333Localization.SetLanguage(GameLanguage.Korean);
            var koTooltips = OccupantSpecialEffectTooltipCatalog.Build(weapon);
            Assert.That(koTooltips.Any(t => t.Title == "무기" && t.Description == WeaponRules.TooltipDescriptionKo), Is.True);
            Assert.That(OwnedCardEffectTextFormatter.Format("무기. 공격력 +20"), Does.Contain("<color=#8CF0FF>무기</color>"));

            var koDetail = OwnedCardDetailModel.Build(
                weapon, "테스트 마검", CardRarity.Rare, CardAffiliation.Fantasy, "내 마스터에게 장착", "무기", 1, 0, 100, 10);
            Assert.That(koDetail.TypeLabel, Is.EqualTo("마법 · 무기"));
            Assert.That(koDetail.StatCells.Any(c => c.Label == "공격력" && c.Value == "20"), Is.True);
            Assert.That(koDetail.StatCells.Any(c => c.Label == "내구도" && c.Value == "2"), Is.True);

            var battle = CreateMainPhaseBattle();
            battle.Player.Master.EquipWeapon(TestSwordId, 20, 2, AttackType.Melee, DamageType.Magic);
            var koStatus = OccupantStatusTooltipCatalog.BuildAttached(
                null, battle.Player.Master, battle, id => id == TestSwordId ? weapon : null);
            Assert.That(koStatus.Any(s => s.Title.Contains("무기(테스트 마검)") && s.Title.Contains("+20") && s.Title.Contains("2/2")), Is.True);

            var equippedEntry = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.WeaponEquipped,
                SourceOwnerId = PlayerId.Player,
                TargetOwnerId = PlayerId.Player,
                SourceCardId = TestSwordId,
                TargetCardId = "Master",
                AttackBonus = 20,
                Amount = 2
            };
            var brokenEntry = new BattleCombatLogEntryDto
            {
                EntryType = BattleCombatLogEntryType.WeaponBroken,
                SourceOwnerId = PlayerId.Player,
                TargetOwnerId = PlayerId.Player,
                SourceCardId = TestSwordId,
                TargetCardId = "Master"
            };
            var koBrokenLine = BattleCombatLogEntryFormatter.Format(brokenEntry, id => id == TestSwordId ? "테스트 마검" : id);
            Assert.That(BattleCombatLogEntryFormatter.Format(equippedEntry, id => id == TestSwordId ? "테스트 마검" : id),
                Does.Contain("테스트 마검").And.Contain("+20").And.Contain("2"));
            Assert.That(koBrokenLine, Does.Contain("테스트 마검").And.Contain("파괴"));
            var koRow = CombatLogCompactRowModel.BuildRow(brokenEntry, null, koBrokenLine, 1, id => id == TestSwordId ? "테스트 마검" : id);
            Assert.That(koRow.BadgeText, Is.EqualTo("무기 파괴"));

            // English checks
            After333Localization.SetLanguage(GameLanguage.English);
            var enTooltips = OccupantSpecialEffectTooltipCatalog.Build(weapon);
            Assert.That(enTooltips.Any(t => t.Title == "Weapon" && t.Description == WeaponRules.TooltipDescriptionEn), Is.True);
            Assert.That(OwnedCardEffectTextFormatter.Format("Weapon. +20 ATK"), Does.Contain("<color=#8CF0FF>Weapon</color>"));
            var enDetail = OwnedCardDetailModel.Build(
                weapon, "Test Magic Sword", CardRarity.Rare, CardAffiliation.Fantasy, "Equip to Master", "Weapon", 1, 0, 100, 10);
            Assert.That(enDetail.TypeLabel, Is.EqualTo("Spell · Weapon"));
            var enBrokenLine = BattleCombatLogEntryFormatter.Format(brokenEntry, id => id == TestSwordId ? "Test Magic Sword" : id);
            var enRow = CombatLogCompactRowModel.BuildRow(brokenEntry, null, enBrokenLine, 1, id => id == TestSwordId ? "Test Magic Sword" : id);
            Assert.That(enRow.BadgeText, Is.EqualTo("Weapon Broken"));
        }

        [Test]
        public void Lightsaber_ReleasedDataAssetLocalizationAndVisuals_AreValid()
        {
            var jsonAsset = Resources.Load<TextAsset>("Project333/Data/cards");
            Assert.That(jsonAsset, Is.Not.Null);
            var database = JsonCardDefinitionDatabase.FromJson(jsonAsset.text);
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.SingleOrDefault(c => c.Id == LightsaberRules.CardId);
            Assert.That(record, Is.Not.Null);
            Assert.That(record.DisplayName, Is.EqualTo("광선검"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.WeaponSpell));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.SciencePowerUpkeep, Is.EqualTo(1));

            var def = record.ToDefinition() as WeaponSpellCardDefinition;
            Assert.That(def, Is.Not.Null);
            Assert.That(def.SciencePowerUpkeep, Is.EqualTo(1));
            Assert.That(CardUpgradeRules.IsCardUpgradeable(def), Is.True);

            // Upgrade schedule: Lv.0 25, Lv.1 26 (+1), Lv.2 28 (+2), Lv.3 31 (+3); Durability stays 2.
            int[] expectedAttacks = { 25, 26, 28, 31 };
            for (var level = 0; level <= CardUpgradeRules.MaxLevel; level++)
            {
                Assert.That(CardStatDisplay.TryCreate(def, level, out var stats), Is.True);
                Assert.That(stats.Attack, Is.EqualTo(expectedAttacks[level]), $"Lv.{level} ATK");
                Assert.That(stats.Hp, Is.EqualTo(2), $"Lv.{level} Durability");
            }

            After333Localization.SetLanguage(GameLanguage.Korean);
            var table = OwnedCardsUpgradeTableData.Build(def);
            Assert.That(table.IsUpgradeable, Is.True);
            Assert.That(table.Rows.Select(r => r.AttackIncrease).ToArray(), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(table.Rows.Select(r => r.HpIncrease).ToArray(), Is.EqualTo(new[] { 0, 0, 0 }));

            var detailLv3 = OwnedCardDetailModel.Build(
                def, record.DisplayName, record.Rarity, record.Affiliation,
                record.EffectText, record.SpecialEffectText, 3, 3, 100, 10);
            Assert.That(detailLv3.StatCells.Any(c => c.Label == "공격력" && c.BaseValue == 25 && c.Value == "31"), Is.True);

            // Card artwork, Master weapon board visual, and localization entries exist.
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/Lightsaber"), Is.Not.Null);
            var masterVisual = Resources.Load<CardBoardVisualAsset>("Project333/BoardVisuals/MasterWeapon_Lightsaber");
            Assert.That(masterVisual, Is.Not.Null);
            Assert.That(masterVisual.BoardSprite, Is.Not.Null);
            Assert.That(masterVisual.BoardAnimatorController, Is.Not.Null);

            Assert.That(After333Localization.TryGetCardFaceText(LightsaberRules.CardId, GameLanguage.Korean, out var koFace), Is.True);
            Assert.That(koFace.Name, Is.EqualTo("광선검"));
            Assert.That(koFace.Effect, Is.EqualTo("<b>무기, 전력 소모:1</b>"));

            Assert.That(After333Localization.TryGetCardFaceText(LightsaberRules.CardId, GameLanguage.English, out var enFace), Is.True);
            Assert.That(enFace.Name, Is.EqualTo("Lightsaber"));
            Assert.That(enFace.Effect, Is.EqualTo("<b>Weapon, Power Upkeep: 1</b>"));

            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == LightsaberRules.CardId), Is.True);
        }

        [Test]
        public void Lightsaber_UpgradedCast_PowerUpkeep_UnpaidBreak_PowerSatelliteExempt_AndTooltips()
        {
            var lightsaber = new WeaponSpellCardDefinition(
                LightsaberRules.CardId,
                LightsaberRules.DisplayName,
                new ResourceSet(0, 0, LightsaberRules.PowerCost, 0),
                AttackType.Melee,
                DamageType.Physical,
                LightsaberRules.BaseAttack,
                LightsaberRules.BaseDurability,
                hasReplicate: false,
                masterWeaponVisualId: LightsaberRules.MasterWeaponVisualId,
                sciencePowerUpkeep: LightsaberRules.PowerUpkeep);
            var provider = new InMemoryCardDefinitionProvider(new CardDefinition[] { lightsaber });
            var upgrades = new InMemoryCardUpgradeLevelProvider();
            upgrades.SetUpgradeLevel(PlayerId.Player, LightsaberRules.CardId, 3);
            var processor = new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider, upgrades),
                new MoveService(),
                new AttackService(),
                new EndTurnService());
            var turnStart = new TurnStartService(provider);

            // 1. Casting Lv.3 Lightsaber grants +31 ATK (Master 34), Durability 2, Power Upkeep 1.
            var battle = CreateMainPhaseBattle();
            battle.Player.Resources.Add(new ResourceSet(0, 0, 3, 0)); // Power 3 -> 2 for cast, 1 left for upkeep
            battle.Player.Hand.Add(LightsaberRules.CardId);
            processor.Execute(battle, PlayerId.Player,
                new CastWeaponSpellCommand(LightsaberRules.CardId, PlayerId.Player, battle.Player.Master.Position));
            Assert.That(battle.Player.Master.Attack, Is.EqualTo(34)); // 3 + 31
            Assert.That(battle.Player.Master.EquippedWeaponSciencePowerUpkeep, Is.EqualTo(1));
            Assert.That(battle.Player.Resources.Power, Is.EqualTo(1));

            // Online DTO round-trips EquippedWeaponSciencePowerUpkeep.
            var view = new BattleStateViewFactory().CreateForPlayer(battle, "match-saber", PlayerId.Player);
            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(view);
            Assert.That(projected.Player.Master.EquippedWeaponSciencePowerUpkeep, Is.EqualTo(1));

            // 2. Turn start with 1 Power -> pays 1 Power, weapon stays equipped, Master not drained.
            battle.SetPhase(PhaseType.TurnStart);
            turnStart.ResolveTurnStart(battle);
            Assert.That(battle.Player.Resources.Power, Is.EqualTo(0));
            Assert.That(battle.Player.Master.HasEquippedWeapon, Is.True);
            Assert.That(battle.Player.Master.IsDrained, Is.False);
            Assert.That(battle.ResourceChangeEvents.Any(e => e.SourceCardId == LightsaberRules.CardId && e.Spent.Power == 1), Is.True);

            // 3. Turn start with 0 Power & 0 Gold, adjacent to active PowerSatellite -> exempt, weapon stays equipped!
            var satellite = new BuildingState(
                "sat-1", PowerSatelliteRules.CardId, PlayerId.Player, new TileCoord(2, 0),
                canAttack: false, attack: 0, maxHp: PowerSatelliteRules.BaseHealth);
            battle.PlayerBoard.Place(satellite.Position, satellite);
            battle.SetPhase(PhaseType.TurnStart);
            turnStart.ResolveTurnStart(battle);
            Assert.That(battle.Player.Master.HasEquippedWeapon, Is.True);
            Assert.That(battle.Player.Master.IsDrained, Is.False);

            // 4. Remove PowerSatellite, Silence Master, 0 Power & 0 Gold -> upkeep still runs & breaks weapon, Master NOT drained!
            battle.PlayerBoard.Remove(satellite.Position);
            battle.Player.Master.ApplyErasure();
            Assert.That(battle.Player.Master.HasEquippedWeapon, Is.True);
            battle.SetPhase(PhaseType.TurnStart);
            turnStart.ResolveTurnStart(battle);
            Assert.That(battle.Player.Master.HasEquippedWeapon, Is.False);
            Assert.That(battle.Player.Master.Attack, Is.EqualTo(3));
            Assert.That(battle.Player.Master.IsDrained, Is.False, "Unpaid weapon upkeep breaks the weapon without draining Master.");
            Assert.That(battle.WeaponEvents.Any(e => e.Kind == BattleWeaponEventKind.Broken && e.CardId == LightsaberRules.CardId && !e.WasReplaced), Is.True);

            // 5. Tooltips on card & equipped Master (KO & EN): Weapon + Weapon Power Upkeep, NO Drained tooltip.
            battle.Player.Master.EquipWeapon(LightsaberRules.CardId, 31, 2, AttackType.Melee, DamageType.Physical, sciencePowerUpkeep: 1);
            After333Localization.SetLanguage(GameLanguage.Korean);
            var koCardTips = OccupantSpecialEffectTooltipCatalog.Build(lightsaber);
            Assert.That(koCardTips.Any(t => t.Title == "무기"), Is.True);
            Assert.That(koCardTips.Any(t => t.Title == "전력소모: 1" && t.Description.Contains("무기가 파괴")), Is.True);
            Assert.That(koCardTips.Any(t => t.Title == "방전"), Is.False);
            var koMasterTips = OccupantSpecialEffectTooltipCatalog.Build(null, battle.Player.Master);
            Assert.That(koMasterTips.Any(t => t.Title == "전력소모: 1" && t.Description.Contains("무기가 파괴")), Is.True);
            var koStatus = OccupantStatusTooltipCatalog.BuildAttached(
                null, battle.Player.Master, battle, id => id == LightsaberRules.CardId ? lightsaber : null);
            Assert.That(koStatus.Any(s => s.Title.Contains("전력 소모:1")), Is.True);

            After333Localization.SetLanguage(GameLanguage.English);
            var enCardTips = OccupantSpecialEffectTooltipCatalog.Build(lightsaber);
            Assert.That(enCardTips.Any(t => t.Title == "Weapon"), Is.True);
            Assert.That(enCardTips.Any(t => t.Title == "Power Upkeep: 1" && t.Description.Contains("weapon is destroyed")), Is.True);
            Assert.That(enCardTips.Any(t => t.Title == "Drained"), Is.False);
        }

        [Test]
        public void Purify_SilencesUndeadBeforeDamage_OnNormalAttack_Counterattack_AndPiercing_NotNonUndeadOrTrapCancel()
        {
            var holySword = new WeaponSpellCardDefinition(
                HolySwordRules.CardId,
                HolySwordRules.DisplayName,
                new ResourceSet(HolySwordRules.ManaCost, 0, 0, 0),
                AttackType.Melee,
                DamageType.Fixed,
                HolySwordRules.BaseAttack,
                HolySwordRules.BaseDurability,
                masterWeaponVisualId: HolySwordRules.MasterWeaponVisualId,
                hasPurify: true);
            var rebound = new TrapSpellCardDefinition(
                ReboundingQiCardRules.CardId,
                ReboundingQiCardRules.DisplayName,
                new ResourceSet(0, 1, 0, 0),
                TrapTriggerType.EnemyUnitAttacksUnit,
                TrapEffectType.CancelAttackAndDamageAttackerPhysical,
                damage: 10);
            var provider = new InMemoryCardDefinitionProvider(new CardDefinition[] { holySword, rebound });
            var upgrades = new InMemoryCardUpgradeLevelProvider();
            upgrades.SetUpgradeLevel(PlayerId.Player, HolySwordRules.CardId, 3); // 33 + 6 = 39
            var processor = new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider, upgrades),
                new MoveService(),
                new AttackService(),
                new EndTurnService());

            // 1. Equip Lv.3 HolySword (39 Fixed, Durability 3, Purify) -> attacks Skeleton (Undead, Revive) -> silenced BEFORE damage -> dies without reviving!
            var battle = CreateMainPhaseBattle();
            battle.Player.Resources.Add(new ResourceSet(5, 0, 0, 0));
            battle.Player.Hand.Add(HolySwordRules.CardId);
            processor.Execute(battle, PlayerId.Player,
                new CastWeaponSpellCommand(HolySwordRules.CardId, PlayerId.Player, battle.Player.Master.Position));
            Assert.That(battle.Player.Master.Attack, Is.EqualTo(42)); // 3 + 39
            Assert.That(battle.Player.Master.DamageType, Is.EqualTo(DamageType.Fixed));
            Assert.That(battle.Player.Master.HasActivePurify, Is.True);

            var skeleton = new UnitState(
                "ai-skel", "Skeleton", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, attack: 10, maxHp: 10, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                races: new[] { UnitRace.Undead }, hasEndure: true);
            skeleton.ApplyCombatStatBuff(BioEnhancerRules.CardId, attackBonus: 10); // buffed to 20 ATK
            battle.AIBoard.Place(skeleton.Position, skeleton);

            processor.Execute(battle, PlayerId.Player,
                new AttackCommand(battle.Player.Master.Position, skeleton.Position));
            Assert.That(skeleton.IsErasure, Is.True, "Purify must silence Undead target before damage.");
            Assert.That(skeleton.IsAlive, Is.False, "Silenced Skeleton loses Endure & Revive and dies immediately.");
            Assert.That(battle.AIBoard.GetOccupant(new TileCoord(2, 0)), Is.Null, "Skeleton must not revive after Purify.");
            Assert.That(battle.Player.Master.CurrentHp, Is.EqualTo(333 - 10), "Silenced Skeleton loses +10 ATK buff before counterattacking.");

            // 2. Counterattack Purify: Enemy Skeleton (Undead, Revive) melee-attacks Player Master holding HolySword -> silenced & dies without reviving!
            var skelAttacker = new UnitState(
                "ai-skel-2", "Skeleton", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, attack: 10, maxHp: 10, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                races: new[] { UnitRace.Undead }, hasEndure: true);
            skelAttacker.HasSummoningSickness = false;
            skelAttacker.RemainingAttacksThisTurn = 1;
            battle.AIBoard.Place(skelAttacker.Position, skelAttacker);

            battle.SetActivePlayer(PlayerId.AI);
            battle.SetPhase(PhaseType.Main);
            processor.Execute(battle, PlayerId.AI,
                new AttackCommand(skelAttacker.Position, battle.Player.Master.Position));
            Assert.That(skelAttacker.IsErasure, Is.True, "Counterattack with Purify must silence attacking Undead.");
            Assert.That(battle.AIBoard.GetOccupant(new TileCoord(1, 0)), Is.Null, "Attacking Skeleton must not revive after Purify counterattack.");

            // 3. Non-Undead target (OrcWarrior with Endure) is NOT silenced by Purify.
            var orc = new UnitState(
                "ai-orc", "OrcWarrior", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, attack: 10, maxHp: 20, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                races: new[] { UnitRace.Orc }, hasEndure: true);
            battle.AIBoard.Place(orc.Position, orc);
            battle.SetActivePlayer(PlayerId.Player);
            battle.SetPhase(PhaseType.Main);
            battle.Player.Master.RemainingAttacksThisTurn = 1;
            processor.Execute(battle, PlayerId.Player,
                new AttackCommand(battle.Player.Master.Position, orc.Position));
            Assert.That(orc.IsErasure, Is.False, "Purify must not silence non-Undead units.");
            Assert.That(orc.CurrentHp, Is.EqualTo(1), "Non-Undead Endure remains active.");

            // 4. Piercing Purify: Unit with Purify + Piercing hits front Orc -> pierces rear Skeleton (Undead, Endure/Revive) -> rear Skeleton silenced & dies!
            var battle2 = CreateMainPhaseBattle();
            var paladin = new UnitState(
                "p-paladin", "TestPaladin", PlayerId.Player, new TileCoord(2, 0),
                AttackType.Melee, attack: 30, maxHp: 50, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                hasPiercing: true, hasPurify: true);
            paladin.HasSummoningSickness = false;
            paladin.RemainingAttacksThisTurn = 1;
            battle2.PlayerBoard.Place(paladin.Position, paladin);

            var frontOrc = new UnitState(
                "ai-front", "OrcWarrior", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, attack: 5, maxHp: 50, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                races: new[] { UnitRace.Orc });
            var rearSkel = new UnitState(
                "ai-rear-skel", "Skeleton", PlayerId.AI, new TileCoord(1, 1),
                AttackType.Melee, attack: 10, maxHp: 10, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                races: new[] { UnitRace.Undead }, hasEndure: true);
            battle2.AIBoard.Place(frontOrc.Position, frontOrc);
            battle2.AIBoard.Place(rearSkel.Position, rearSkel);

            processor.Execute(battle2, PlayerId.Player, new AttackCommand(paladin.Position, frontOrc.Position));
            Assert.That(frontOrc.IsErasure, Is.False);
            Assert.That(rearSkel.IsErasure, Is.True, "Piercing hit with Purify must silence rear Undead before damage.");
            Assert.That(battle2.AIBoard.GetOccupant(new TileCoord(1, 1)), Is.Null, "Rear Skeleton must not revive after Piercing Purify.");

            // 5. Trap-cancelled attack must NOT trigger Purify on Undead target.
            var battle3 = CreateMainPhaseBattle();
            battle3.Player.Master.EquipWeapon(HolySwordRules.CardId, 33, 3, AttackType.Melee, DamageType.Fixed, grantsPurify: true);
            var trapSkel = new UnitState(
                "ai-trap-skel", "Skeleton", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, attack: 10, maxHp: 10, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                races: new[] { UnitRace.Undead });
            battle3.AIBoard.Place(trapSkel.Position, trapSkel);
            battle3.AI.Resources.Add(new ResourceSet(0, 2, 0, 0));
            battle3.ArmedTraps.Add(new ArmedTrapState(
                "trap-rb", PlayerId.AI, ReboundingQiCardRules.CardId,
                TrapTriggerType.EnemyUnitAttacksUnit, TrapEffectType.CancelAttackAndDamageAttackerPhysical,
                new ResourceSet(0, 1, 0, 0), installedTurn: 1, effectAmount: 10));
            processor.Execute(battle3, PlayerId.Player,
                new AttackCommand(battle3.Player.Master.Position, trapSkel.Position));
            Assert.That(battle3.LastAttackResolution.WasCancelledByTrap, Is.True);
            Assert.That(trapSkel.IsErasure, Is.False, "Trap-cancelled attack must not trigger Purify.");
        }

        [Test]
        public void DemonicSword_AndHolySword_WeaponTraits_Upgrades_Tooltips_AndOnlineDtoRoundTrip()
        {
            var demonicSword = new WeaponSpellCardDefinition(
                DemonicSwordRules.CardId,
                DemonicSwordRules.DisplayName,
                new ResourceSet(DemonicSwordRules.ManaCost, 0, 0, 0),
                AttackType.Melee,
                DamageType.Physical,
                DemonicSwordRules.BaseAttack,
                DemonicSwordRules.BaseDurability,
                masterWeaponVisualId: DemonicSwordRules.MasterWeaponVisualId,
                hasLifeSteal: true);
            var holySword = new WeaponSpellCardDefinition(
                HolySwordRules.CardId,
                HolySwordRules.DisplayName,
                new ResourceSet(HolySwordRules.ManaCost, 0, 0, 0),
                AttackType.Melee,
                DamageType.Fixed,
                HolySwordRules.BaseAttack,
                HolySwordRules.BaseDurability,
                masterWeaponVisualId: HolySwordRules.MasterWeaponVisualId,
                hasPurify: true);

            // Upgrade rules: DemonicSword 44 -> 45/47/50 (Durability 1); HolySword 33 -> 34/36/39 (Durability 3).
            Assert.That(CardUpgradeRules.IsCardUpgradeable(demonicSword), Is.True);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(holySword), Is.True);
            Assert.That(CardStatDisplay.TryCreate(demonicSword, 3, out var demLv3), Is.True);
            Assert.That(demLv3.Attack, Is.EqualTo(50));
            Assert.That(demLv3.Hp, Is.EqualTo(1));
            Assert.That(CardStatDisplay.TryCreate(holySword, 3, out var holLv3), Is.True);
            Assert.That(holLv3.Attack, Is.EqualTo(39));
            Assert.That(holLv3.Hp, Is.EqualTo(3));

            // DemonicSword Lv.3 (50 ATK, Durability 1, Lifesteal): heals Master BEFORE breaking on the 1st attack!
            var provider = new InMemoryCardDefinitionProvider(new CardDefinition[] { demonicSword, holySword });
            var upgrades = new InMemoryCardUpgradeLevelProvider();
            upgrades.SetUpgradeLevel(PlayerId.Player, DemonicSwordRules.CardId, 3);
            var processor = new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider, upgrades),
                new MoveService(),
                new AttackService(),
                new EndTurnService());

            var battle = CreateMainPhaseBattle();
            battle.Player.Resources.Add(new ResourceSet(10, 0, 0, 0));
            battle.Player.Master.CurrentHp = 200;
            battle.Player.Hand.Add(DemonicSwordRules.CardId);
            battle.Player.Hand.Add(HolySwordRules.CardId);
            var target = new UnitState(
                "ai-ogre", "Orge", PlayerId.AI, new TileCoord(2, 0),
                AttackType.Melee, attack: 10, maxHp: 100, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            battle.AIBoard.Place(target.Position, target);

            processor.Execute(battle, PlayerId.Player,
                new CastWeaponSpellCommand(DemonicSwordRules.CardId, PlayerId.Player, battle.Player.Master.Position));
            Assert.That(battle.Player.Master.HasActiveLifeSteal, Is.True);

            // Online DTO round-trip for weapon Lifesteal & Purify + Unit Purify
            var dtoView = new BattleStateViewFactory().CreateForPlayer(battle, "match-dem", PlayerId.Player);
            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(dtoView);
            Assert.That(projected.Player.Master.HasWeaponLifeSteal, Is.True);
            Assert.That(projected.Player.Master.HasWeaponPurify, Is.False);

            // Attack with DemonicSword: deals 53 (3 + 50), takes 10 counterattack (200 - 10 = 190), heals +53 -> 243, then weapon breaks!
            processor.Execute(battle, PlayerId.Player,
                new AttackCommand(battle.Player.Master.Position, target.Position));
            Assert.That(battle.Player.Master.CurrentHp, Is.EqualTo(243), "DemonicSword Lifesteal must heal Master before weapon breaks at 0 durability.");
            Assert.That(battle.Player.Master.HasEquippedWeapon, Is.False);
            Assert.That(battle.Player.Master.HasActiveLifeSteal, Is.False);

            // Tooltips (KO & EN): Purify bolds 침묵/Silences AND pairs Silence tooltip right after Purify!
            After333Localization.SetLanguage(GameLanguage.Korean);
            var koDemTips = OccupantSpecialEffectTooltipCatalog.Build(demonicSword);
            Assert.That(koDemTips.Select(t => t.Title).ToArray(), Is.EqualTo(new[] { "무기", "흡혈" }));
            var koHolTips = OccupantSpecialEffectTooltipCatalog.Build(holySword);
            Assert.That(koHolTips.Select(t => t.Title).ToArray(), Is.EqualTo(new[] { "무기", "정화", "침묵" }));
            Assert.That(koHolTips[1].Description, Does.Contain("<b>침묵</b>"));
            Assert.That(OwnedCardEffectTextFormatter.Format("무기, 정화"), Does.Contain("<color=#8CF0FF>정화</color>"));

            battle.Player.Master.EquipWeapon(HolySwordRules.CardId, 33, 3, AttackType.Melee, DamageType.Fixed, grantsPurify: true);
            var koMasterTips = OccupantSpecialEffectTooltipCatalog.Build(null, battle.Player.Master);
            Assert.That(koMasterTips.Select(t => t.Title).ToArray(), Is.EqualTo(new[] { "무기", "정화", "침묵" }));
            var koStatus = OccupantStatusTooltipCatalog.BuildAttached(
                null, battle.Player.Master, battle, id => id == HolySwordRules.CardId ? holySword : null);
            Assert.That(koStatus.Any(s => s.Title.Contains("정화")), Is.True);

            After333Localization.SetLanguage(GameLanguage.English);
            var enHolTips = OccupantSpecialEffectTooltipCatalog.Build(holySword);
            Assert.That(enHolTips.Select(t => t.Title).ToArray(), Is.EqualTo(new[] { "Weapon", "Purify", "Silence" }));
            Assert.That(enHolTips[1].Description, Does.Contain("<b>Silences</b>"));
            Assert.That(OwnedCardEffectTextFormatter.Format("Weapon, Purify"), Does.Contain("<color=#8CF0FF>Purify</color>"));

            // Released data, artwork, catalog, localization, and Master weapon board visuals exist for both DemonicSword and HolySword.
            var jsonAsset = Resources.Load<TextAsset>("Project333/Data/cards");
            var database = JsonCardDefinitionDatabase.FromJson(jsonAsset.text);
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            foreach (var cardId in new[] { DemonicSwordRules.CardId, HolySwordRules.CardId })
            {
                Assert.That(database.Cards.Any(c => c.Id == cardId), Is.True, cardId);
                Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/" + cardId), Is.Not.Null, cardId);
                var visual = Resources.Load<CardBoardVisualAsset>("Project333/BoardVisuals/MasterWeapon_" + cardId);
                Assert.That(visual, Is.Not.Null, cardId);
                Assert.That(visual.BoardSprite, Is.Not.Null, cardId);
                Assert.That(visual.BoardAnimatorController, Is.Not.Null, cardId);
                Assert.That(catalog.Cards.Any(c => c != null && c.CardId == cardId), Is.True, cardId);
            }
            Assert.That(database.Cards.Single(c => c.Id == DemonicSwordRules.CardId).Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(catalog.Cards.Single(c => c != null && c.CardId == DemonicSwordRules.CardId).Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(database.Cards.Single(c => c.Id == HolySwordRules.CardId).Rarity, Is.EqualTo(CardRarity.Unique));
            Assert.That(catalog.Cards.Single(c => c != null && c.CardId == HolySwordRules.CardId).Rarity, Is.EqualTo(CardRarity.Unique));
            Assert.That(After333Localization.TryGetCardFaceText(DemonicSwordRules.CardId, GameLanguage.Korean, out var demKo), Is.True);
            Assert.That(demKo.Name, Is.EqualTo("마검"));
            Assert.That(demKo.Effect, Is.EqualTo("<b>무기, 흡혈</b>"));
            Assert.That(After333Localization.TryGetCardFaceText(HolySwordRules.CardId, GameLanguage.English, out var holEn), Is.True);
            Assert.That(holEn.Name, Is.EqualTo("Holy Sword"));
            Assert.That(holEn.Effect, Is.EqualTo("<b>Weapon, Purify</b>"));
        }

        [UnityTest]
        public IEnumerator MasterStatBar_ShowsYellowDurabilityLeftOfAttackIcon_AndHidesOnBreak()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            var root = new GameObject("WeaponStatBarFixture");
            root.SetActive(false);
            var ownRoot = new GameObject("PlayerBoardRoot");
            ownRoot.transform.SetParent(root.transform);
            var enemyRoot = new GameObject("AIBoardRoot");
            enemyRoot.transform.SetParent(root.transform);

            var shell = new GameObject("MasterTile");
            shell.transform.SetParent(ownRoot.transform);
            var tileView = shell.AddComponent<TileView>();
            tileView.Configure(PlayerId.Player, 2, 1);
            var tileTextView = shell.AddComponent<TileTextView>();
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            canvas.transform.SetParent(shell.transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var text = new GameObject("TileText", typeof(RectTransform), typeof(TextMeshProUGUI));
            text.transform.SetParent(canvas.transform, false);
            SetPrivateField(tileTextView, "_tileView", tileView);
            SetPrivateField(tileTextView, "_text", text.GetComponent<TMP_Text>());
            SetPrivateField(tileTextView, "_showHuanShuStatusIcon", false);
            var changed = (TileView.TileChangedEvent)typeof(TileView)
                .GetField("_onTileChanged", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(tileView);
            changed.AddListener(tileTextView.SetTile);

            var board = root.AddComponent<BoardPresenter>();
            SetPrivateField(board, "_playerBoardRoot", ownRoot.transform);
            SetPrivateField(board, "_aiBoardRoot", enemyRoot.transform);
            SetPrivateField(board, "_useResponsiveLayout", false);
            root.SetActive(true);

            var battle = CreateMainPhaseBattle();
            var master = battle.Player.Master;
            // BoardPresenter configures a single child tile to (0, 0); place Master at (0, 0) for this fixture.
            battle.PlayerBoard.Move(master.Position, new TileCoord(0, 0));

            try
            {
                board.Present(battle);
                yield return PlayerLoopFrames.Next();

                var barRect = GetPrivateField<RectTransform>(tileTextView, "_occupantStatRoot");
                var authoredWidth = GetPrivateField<Vector2>(tileTextView, "_occupantStatBarSize").x;
                var attackIcon = GetPrivateField<Image>(tileTextView, "_occupantStatAttackTypeImage");
                Assert.That(tileTextView.IsWeaponDurabilityVisible, Is.False);
                Assert.That(barRect.sizeDelta.x, Is.EqualTo(authoredWidth));

                // Equip Ranged Magic weapon with durability 3 -> yellow "3" left of attack-type icon!
                master.EquipWeapon(TestStaffId, 20, 3, AttackType.Ranged, DamageType.Magic);
                board.Present(battle);
                yield return PlayerLoopFrames.Next();

                Assert.That(tileTextView.IsWeaponDurabilityVisible, Is.True);
                Assert.That(tileTextView.WeaponDurabilityDisplayedText, Is.EqualTo("3"));
                Assert.That(tileTextView.WeaponDurabilityColor, Is.EqualTo(TileTextView.WeaponDurabilityTextColor));
                Assert.That(tileTextView.WeaponDurabilityRect.parent, Is.SameAs(barRect));
                Assert.That((tileTextView.WeaponDurabilityRect.gameObject.hideFlags & HideFlags.DontSave) != 0, Is.True);
                Assert.That(tileTextView.WeaponDurabilityRect.anchoredPosition.x,
                    Is.LessThan(attackIcon.rectTransform.anchoredPosition.x),
                    "Weapon durability must sit to the left of the attack-type icon.");

                // Silence keeps durability visible and bright yellow (user decision A1).
                master.ApplyErasure();
                board.Present(battle);
                yield return PlayerLoopFrames.Next();
                Assert.That(tileTextView.IsWeaponDurabilityVisible, Is.True);
                Assert.That(tileTextView.WeaponDurabilityColor, Is.EqualTo(TileTextView.WeaponDurabilityTextColor));

                // Break weapon -> durability hides and stat bar returns to authored width.
                master.TryConsumeWeaponDurability(out _);
                master.TryConsumeWeaponDurability(out _);
                master.TryConsumeWeaponDurability(out _);
                Assert.That(master.HasEquippedWeapon, Is.False);
                board.Present(battle);
                yield return PlayerLoopFrames.Next();

                Assert.That(tileTextView.IsWeaponDurabilityVisible, Is.False);
                Assert.That(barRect.sizeDelta.x, Is.EqualTo(authoredWidth));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static WeaponSpellCardDefinition CreateWeapon(
            string cardId,
            string displayName,
            AttackType attackType,
            DamageType damageType,
            int attack,
            int durability,
            int goldCost)
        {
            return new WeaponSpellCardDefinition(
                cardId,
                displayName,
                new ResourceSet(0, 0, 0, goldCost),
                attackType,
                damageType,
                attack,
                durability);
        }

        private static BattleCommandProcessor CreateProcessor(ICardDefinitionProvider provider)
        {
            return new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider),
                new MoveService(),
                new AttackService(),
                new EndTurnService());
        }

        private static BattleState CreateMainPhaseBattle()
        {
            var playerBoard = new BoardState();
            var aiBoard = new BoardState();
            var playerMaster = new MasterState("player-master", PlayerId.Player, new TileCoord(2, 1), 3, 333);
            var aiMaster = new MasterState("ai-master", PlayerId.AI, new TileCoord(2, 1), 3, 333);
            playerBoard.Place(playerMaster.Position, playerMaster);
            aiBoard.Place(aiMaster.Position, aiMaster);
            var player = new PlayerState(PlayerId.Player, new ResourceSet(), new DeckState(Array.Empty<string>()), new HandState(), new DiscardState(), playerMaster);
            var ai = new PlayerState(PlayerId.AI, new ResourceSet(), new DeckState(Array.Empty<string>()), new HandState(), new DiscardState(), aiMaster);
            var battle = new BattleState(player, ai, playerBoard, aiBoard);
            battle.StartNextTurn(PlayerId.Player);
            battle.SetPhase(PhaseType.Main);
            return battle;
        }

        [Test]
        public void HolySword_MasterAttackAndCounterattack_UseHeroHolySlashVfxInsteadOfCommonSlash()
        {
            // 1. Routing rules: Hero always uses HeroHolySlash; Master uses it ONLY when HolySword is equipped.
            Assert.That(SangunClawSlashVfx.UsesHeroHolySlashVfx(HeroRules.CardId), Is.True);
            Assert.That(SangunClawSlashVfx.UsesHeroHolySlashVfx("Master", HolySwordRules.CardId), Is.True);
            Assert.That(SangunClawSlashVfx.UsesHeroHolySlashVfx("master", HolySwordRules.CardId), Is.True);
            Assert.That(SangunClawSlashVfx.UsesHeroHolySlashVfx("Master", null), Is.False);
            Assert.That(SangunClawSlashVfx.UsesHeroHolySlashVfx("Master", LightsaberRules.CardId), Is.False);
            Assert.That(SangunClawSlashVfx.UsesHeroHolySlashVfx("Master", DemonicSwordRules.CardId), Is.False);
            Assert.That(SangunClawSlashVfx.UsesHeroHolySlashVfx("Goblin", HolySwordRules.CardId), Is.False);
            Assert.That(SangunClawSlashVfx.UsesWhiteDiagonalSlashVfx("Master"), Is.True);

            // 2. Snapshot & AttackAnimationRequest preserve HolySword even when Durability 1 -> 0 breaks on that strike (both attack & counterattack).
            var captureMethod = typeof(BattleBootstrapper).GetMethod("CaptureBattleSnapshot", BindingFlags.Static | BindingFlags.NonPublic);
            var buildRequestMethod = typeof(BattleBootstrapper).GetMethod("BuildAttackAnimationRequest", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(captureMethod, Is.Not.Null);
            Assert.That(buildRequestMethod, Is.Not.Null);

            var battle = CreateMainPhaseBattle();
            battle.Player.Master.EquipWeapon(HolySwordRules.CardId, 33, 1, AttackType.Melee, DamageType.Fixed, grantsPurify: true);
            battle.AI.Master.EquipWeapon(HolySwordRules.CardId, 33, 1, AttackType.Melee, DamageType.Fixed, grantsPurify: true);

            var beforeSnapshot = captureMethod.Invoke(null, new object[] { battle });
            var attackService = new AttackService();
            var shielderInfo = ShielderService.ResolveForNormalAttack(
                battle.AIBoard,
                battle.AI.Master.Position,
                battle.Player.Master);

            attackService.Attack(battle, PlayerId.Player, battle.Player.Master.Position, battle.AI.Master.Position);
            Assert.That(battle.Player.Master.HasEquippedWeapon, Is.False, "Attacker HolySword broke at durability 0.");
            Assert.That(battle.AI.Master.HasEquippedWeapon, Is.False, "Counterattacking Master HolySword broke at durability 0.");

            var afterSnapshot = captureMethod.Invoke(null, new object[] { battle });
            var request = buildRequestMethod.Invoke(null, new object[]
            {
                beforeSnapshot,
                afterSnapshot,
                PlayerId.Player,
                battle.Player.Master.Position,
                PlayerId.AI,
                battle.AI.Master.Position,
                shielderInfo,
                false,
                true,
                battle.ValuePopupEvents,
            });
            Assert.That(request, Is.Not.Null);

            var attackerWeapon = (string)request.GetType().GetProperty("AttackerEquippedWeaponCardId").GetValue(request);
            var defenderWeapon = (string)request.GetType().GetProperty("DefenderEquippedWeaponCardId").GetValue(request);
            Assert.That(attackerWeapon, Is.EqualTo(HolySwordRules.CardId), "Attack VFX must still see HolySword on its final durability strike.");
            Assert.That(defenderWeapon, Is.EqualTo(HolySwordRules.CardId), "Counterattack VFX must still see HolySword on its final durability counterattack.");
        }

        [Test]
        public void DemonicSword_MasterAttackAndCounterattack_UseDemonicSwordSlashVfxAndLoadsSixFrames()
        {
            // 1. Asset & slicing check (6 square frames, 3072x512).
            var sheet = Resources.Load<Texture2D>(SangunClawSlashVfx.DemonicSwordSlashSheetResourcePath);
            Assert.That(sheet, Is.Not.Null, "DemonicSwordSlashSheet.png should load from Resources.");
            Assert.That(sheet.width, Is.EqualTo(3072));
            Assert.That(sheet.height, Is.EqualTo(512));
            var frames = SangunClawSlashVfx.GetFrames(SangunClawSlashVfx.DemonicSwordSlashSheetResourcePath);
            Assert.That(frames, Is.Not.Null);
            Assert.That(frames.Count, Is.EqualTo(SangunClawSlashVfx.FrameCount));
            Assert.That(SangunClawSlashVfx.DemonicSwordSlashDurationSeconds, Is.GreaterThan(0f));
            Assert.That(SangunClawSlashVfx.DemonicSwordSlashBaseSize, Is.GreaterThan(0f));

            // 2. Routing rules: Master uses DemonicSwordSlash ONLY when DemonicSword is equipped.
            Assert.That(SangunClawSlashVfx.UsesDemonicSwordSlashVfx("Master", DemonicSwordRules.CardId), Is.True);
            Assert.That(SangunClawSlashVfx.UsesDemonicSwordSlashVfx("master", DemonicSwordRules.CardId), Is.True);
            Assert.That(SangunClawSlashVfx.UsesDemonicSwordSlashVfx("Master", null), Is.False);
            Assert.That(SangunClawSlashVfx.UsesDemonicSwordSlashVfx("Master", HolySwordRules.CardId), Is.False);
            Assert.That(SangunClawSlashVfx.UsesDemonicSwordSlashVfx("Master", LightsaberRules.CardId), Is.False);
            Assert.That(SangunClawSlashVfx.UsesDemonicSwordSlashVfx(HeroRules.CardId, DemonicSwordRules.CardId), Is.False);
            Assert.That(SangunClawSlashVfx.UsesDemonicSwordSlashVfx("Goblin", DemonicSwordRules.CardId), Is.False);
        }

        [Test]
        public void Lightsaber_MasterAttackAndCounterattack_UseLightsaberSlashVfxAndLoadsSixFrames()
        {
            // 1. Asset & slicing check (6 square frames, 3072x512).
            var sheet = Resources.Load<Texture2D>(SangunClawSlashVfx.LightsaberSlashSheetResourcePath);
            Assert.That(sheet, Is.Not.Null, "LightsaberSlashSheet.png should load from Resources.");
            Assert.That(sheet.width, Is.EqualTo(3072));
            Assert.That(sheet.height, Is.EqualTo(512));
            var frames = SangunClawSlashVfx.GetFrames(SangunClawSlashVfx.LightsaberSlashSheetResourcePath);
            Assert.That(frames, Is.Not.Null);
            Assert.That(frames.Count, Is.EqualTo(SangunClawSlashVfx.FrameCount));
            Assert.That(SangunClawSlashVfx.LightsaberSlashDurationSeconds, Is.GreaterThan(0f));
            Assert.That(SangunClawSlashVfx.LightsaberSlashBaseSize, Is.GreaterThan(0f));

            // 2. Routing rules: Master uses LightsaberSlash ONLY when Lightsaber is equipped.
            Assert.That(SangunClawSlashVfx.UsesLightsaberSlashVfx("Master", LightsaberRules.CardId), Is.True);
            Assert.That(SangunClawSlashVfx.UsesLightsaberSlashVfx("master", LightsaberRules.CardId), Is.True);
            Assert.That(SangunClawSlashVfx.UsesLightsaberSlashVfx("Master", null), Is.False);
            Assert.That(SangunClawSlashVfx.UsesLightsaberSlashVfx("Master", HolySwordRules.CardId), Is.False);
            Assert.That(SangunClawSlashVfx.UsesLightsaberSlashVfx("Master", DemonicSwordRules.CardId), Is.False);
            Assert.That(SangunClawSlashVfx.UsesLightsaberSlashVfx(HeroRules.CardId, LightsaberRules.CardId), Is.False);
            Assert.That(SangunClawSlashVfx.UsesLightsaberSlashVfx("Goblin", LightsaberRules.CardId), Is.False);
        }

        [Test]
        public void Necronomicon_DeployGrantRevive_Upgrades_Tooltips_OnlineDto_AndDarkOrbVfx()
        {
            var necronomicon = new WeaponSpellCardDefinition(
                NecronomiconRules.CardId,
                NecronomiconRules.DisplayName,
                new ResourceSet(NecronomiconRules.ManaCost, 0, 0, 0),
                AttackType.Ranged,
                DamageType.Magic,
                NecronomiconRules.BaseAttack,
                NecronomiconRules.BaseDurability,
                masterWeaponVisualId: NecronomiconRules.MasterWeaponVisualId);

            // 1. Upgrade schedule: 24 -> 25 / 27 / 30 cumulative, Durability 2 fixed.
            Assert.That(CardUpgradeRules.IsCardUpgradeable(necronomicon), Is.True);
            Assert.That(CardStatDisplay.TryCreate(necronomicon, 1, out var lv1), Is.True);
            Assert.That(lv1.Attack, Is.EqualTo(25));
            Assert.That(lv1.Hp, Is.EqualTo(2));
            Assert.That(CardStatDisplay.TryCreate(necronomicon, 3, out var lv3), Is.True);
            Assert.That(lv3.Attack, Is.EqualTo(30));
            Assert.That(lv3.Hp, Is.EqualTo(2));

            var provider = new InMemoryCardDefinitionProvider(new CardDefinition[] { necronomicon });
            var upgrades = new InMemoryCardUpgradeLevelProvider();
            upgrades.SetUpgradeLevel(PlayerId.Player, NecronomiconRules.CardId, 3);
            var processor = new BattleCommandProcessor(
                new PlayCardService(provider),
                new SpellService(provider, upgrades),
                new MoveService(),
                new AttackService(),
                new EndTurnService());

            // 2. No legal units on either board -> equipping Necronomicon without a Deploy target is allowed!
            var emptyBattle = CreateMainPhaseBattle();
            emptyBattle.Player.Resources.Add(new ResourceSet(10, 0, 0, 0));
            emptyBattle.Player.Hand.Add(NecronomiconRules.CardId);
            processor.Execute(emptyBattle, PlayerId.Player,
                new CastWeaponSpellCommand(NecronomiconRules.CardId, PlayerId.Player, emptyBattle.Player.Master.Position));
            Assert.That(emptyBattle.Player.Master.EquippedWeaponCardId, Is.EqualTo(NecronomiconRules.CardId));
            Assert.That(emptyBattle.Player.Master.Attack, Is.EqualTo(33)); // 3 + 30
            Assert.That(emptyBattle.Player.Master.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(emptyBattle.Player.Master.DamageType, Is.EqualTo(DamageType.Magic));

            // 3. Target legality + granting Revive + reviving once + re-granting to an already-revived Skeleton.
            var battle = CreateMainPhaseBattle();
            battle.Player.Resources.Add(new ResourceSet(20, 0, 0, 0));
            battle.Player.Hand.Add(NecronomiconRules.CardId);
            battle.Player.Hand.Add(NecronomiconRules.CardId);

            var friendlyGoblin = new UnitState(
                "p-goblin", "Goblin", PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, attack: 10, maxHp: 10, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            var friendlyHidden = new UnitState(
                "p-hidden", "StealthBomber", PlayerId.Player, new TileCoord(0, 1),
                AttackType.Ranged, attack: 10, maxHp: 10, canMove: true, isScience: false, sciencePowerUpkeep: 0, hasHiding: true);
            var friendlySkeleton = new UnitState(
                "p-skel", "Skeleton", PlayerId.Player, new TileCoord(3, 0),
                AttackType.Melee, attack: 10, maxHp: 10, canMove: true, isScience: false, sciencePowerUpkeep: 0,
                races: new[] { UnitRace.Undead });
            var friendlyBuilding = new BuildingState(
                "p-inn", "Inn", PlayerId.Player, new TileCoord(4, 1),
                canAttack: false, attack: 0, maxHp: 20, sciencePowerUpkeep: 0);
            var enemyOgre = new UnitState(
                "ai-ogre", "Orge", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, attack: 30, maxHp: 50, canMove: true, isScience: false, sciencePowerUpkeep: 0);
            var enemyHidden = new UnitState(
                "ai-hidden", "StealthBomber", PlayerId.AI, new TileCoord(0, 1),
                AttackType.Ranged, attack: 10, maxHp: 10, canMove: true, isScience: false, sciencePowerUpkeep: 0, hasHiding: true);

            battle.PlayerBoard.Place(friendlyGoblin.Position, friendlyGoblin);
            battle.PlayerBoard.Place(friendlyHidden.Position, friendlyHidden);
            battle.PlayerBoard.Place(friendlySkeleton.Position, friendlySkeleton);
            battle.PlayerBoard.Place(friendlyBuilding.Position, friendlyBuilding);
            battle.AIBoard.Place(enemyOgre.Position, enemyOgre);
            battle.AIBoard.Place(enemyHidden.Position, enemyHidden);

            Assert.That(DeployRules.IsLegalTarget(battle, PlayerId.Player, NecronomiconRules.CardId, PlayerId.Player, friendlyGoblin.Position), Is.True);
            Assert.That(DeployRules.IsLegalTarget(battle, PlayerId.Player, NecronomiconRules.CardId, PlayerId.Player, friendlyHidden.Position), Is.True, "Friendly hiding unit is legal.");
            Assert.That(DeployRules.IsLegalTarget(battle, PlayerId.Player, NecronomiconRules.CardId, PlayerId.AI, enemyOgre.Position), Is.True, "Enemy visible unit is legal.");
            Assert.That(DeployRules.IsLegalTarget(battle, PlayerId.Player, NecronomiconRules.CardId, PlayerId.AI, enemyHidden.Position), Is.False, "Enemy hiding unit is excluded.");
            Assert.That(DeployRules.IsLegalTarget(battle, PlayerId.Player, NecronomiconRules.CardId, PlayerId.Player, friendlySkeleton.Position), Is.False, "Active unspent Revive Skeleton is excluded.");
            Assert.That(DeployRules.IsLegalTarget(battle, PlayerId.Player, NecronomiconRules.CardId, PlayerId.Player, battle.Player.Master.Position), Is.False, "Master is excluded.");
            Assert.That(DeployRules.IsLegalTarget(battle, PlayerId.Player, NecronomiconRules.CardId, PlayerId.Player, friendlyBuilding.Position), Is.False, "Building is excluded.");

            // Legal targets exist -> omitting Deploy target must be rejected!
            Assert.Throws<InvalidOperationException>(() =>
                processor.Execute(battle, PlayerId.Player,
                    new CastWeaponSpellCommand(NecronomiconRules.CardId, PlayerId.Player, battle.Player.Master.Position)));

            // Cast Necronomicon targeting friendlyGoblin -> grants Revive!
            processor.Execute(battle, PlayerId.Player,
                new CastWeaponSpellCommand(
                    NecronomiconRules.CardId,
                    PlayerId.Player,
                    battle.Player.Master.Position,
                    hasDeployTarget: true,
                    deployTargetOwnerId: PlayerId.Player,
                    deployTargetCoord: friendlyGoblin.Position));
            Assert.That(friendlyGoblin.HasGrantedRevive, Is.True);
            Assert.That(friendlyGoblin.HasRevive, Is.True);
            Assert.That(friendlyGoblin.ReviveUsed, Is.False);

            // Online DTO round-trip preserves HasGrantedRevive!
            var dtoView = new BattleStateViewFactory().CreateForPlayer(battle, "match-necro", PlayerId.Player);
            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(dtoView);
            var projectedGoblin = projected.PlayerBoard.GetOccupant(friendlyGoblin.Position);
            Assert.That(projectedGoblin.HasGrantedRevive, Is.True);
            Assert.That(projectedGoblin.HasRevive, Is.True);

            // Goblin dies in combat -> revives at HP 1, consuming granted Revive; 2nd death destroys it permanently.
            friendlyGoblin.HasSummoningSickness = false;
            processor.Execute(battle, PlayerId.Player, new AttackCommand(friendlyGoblin.Position, enemyOgre.Position));
            Assert.That(friendlyGoblin.IsAlive, Is.True);
            Assert.That(friendlyGoblin.CurrentHp, Is.EqualTo(1));
            Assert.That(friendlyGoblin.ReviveUsed, Is.True);
            Assert.That(friendlyGoblin.HasGrantedRevive, Is.False);

            // Skeleton dies once and revives (ReviveUsed == true) -> now eligible for Necronomicon re-grant!
            friendlySkeleton.HasSummoningSickness = false;
            processor.Execute(battle, PlayerId.Player, new AttackCommand(friendlySkeleton.Position, enemyOgre.Position));
            Assert.That(friendlySkeleton.IsAlive, Is.True);
            Assert.That(friendlySkeleton.CurrentHp, Is.EqualTo(1));
            Assert.That(friendlySkeleton.ReviveUsed, Is.True);
            Assert.That(DeployRules.IsLegalTarget(battle, PlayerId.Player, NecronomiconRules.CardId, PlayerId.Player, friendlySkeleton.Position), Is.True, "Already-revived Skeleton can be re-granted Revive.");

            processor.Execute(battle, PlayerId.Player,
                new CastWeaponSpellCommand(
                    NecronomiconRules.CardId,
                    PlayerId.Player,
                    battle.Player.Master.Position,
                    hasDeployTarget: true,
                    deployTargetOwnerId: PlayerId.Player,
                    deployTargetCoord: friendlySkeleton.Position));
            Assert.That(friendlySkeleton.HasGrantedRevive, Is.True);
            Assert.That(friendlySkeleton.ReviveUsed, Is.False);

            // Purify (HolySword) attacking Undead with granted Revive silences & strips granted Revive before damage!
            battle.AI.Master.EquipWeapon(HolySwordRules.CardId, 33, 3, AttackType.Melee, DamageType.Fixed, grantsPurify: true);
            battle.StartNextTurn(PlayerId.AI);
            battle.SetPhase(PhaseType.Main);
            processor.Execute(battle, PlayerId.AI, new AttackCommand(battle.AI.Master.Position, friendlySkeleton.Position));
            Assert.That(battle.PlayerBoard.GetOccupant(friendlySkeleton.Position), Is.Null, "Purify must silence and prevent granted Revive on Undead.");

            // 4. Tooltips (KO & EN): Necronomicon shows Weapon + Deploy + Revive; unit with granted Revive shows Revive!
            After333Localization.SetLanguage(GameLanguage.Korean);
            var koCardTips = OccupantSpecialEffectTooltipCatalog.Build(necronomicon);
            Assert.That(koCardTips.Select(t => t.Title).ToArray(), Is.EqualTo(new[] { "무기", "출정", "소생" }));
            friendlyGoblin.GrantRevive();
            var koUnitTips = OccupantSpecialEffectTooltipCatalog.Build(null, friendlyGoblin);
            Assert.That(koUnitTips.Any(t => t.Title == "소생"), Is.True);

            After333Localization.SetLanguage(GameLanguage.English);
            var enCardTips = OccupantSpecialEffectTooltipCatalog.Build(necronomicon);
            Assert.That(enCardTips.Select(t => t.Title).ToArray(), Is.EqualTo(new[] { "Weapon", "Deploy", "Revive" }));

            // 5. Released data, artwork, catalog, Master weapon visuals, localization, and DarkOrb VFX sheets!
            var jsonAsset = Resources.Load<TextAsset>("Project333/Data/cards");
            var database = JsonCardDefinitionDatabase.FromJson(jsonAsset.text);
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));
            var record = database.Cards.Single(c => c.Id == NecronomiconRules.CardId);
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Magic));
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/Necronomicon"), Is.Not.Null);
            var visual = Resources.Load<CardBoardVisualAsset>("Project333/BoardVisuals/MasterWeapon_Necronomicon");
            Assert.That(visual, Is.Not.Null);
            Assert.That(visual.BoardSprite, Is.Not.Null);
            Assert.That(visual.BoardAnimatorController, Is.Not.Null);
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(
                "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset");
            Assert.That(catalog.Cards.Single(c => c != null && c.CardId == NecronomiconRules.CardId).Rarity, Is.EqualTo(CardRarity.Rare));

            Assert.That(NecronomiconPresentationAssets.IsNecronomiconAttack("Master", NecronomiconRules.CardId), Is.True);
            Assert.That(NecronomiconPresentationAssets.IsNecronomiconAttack("Master", HolySwordRules.CardId), Is.False);
            Assert.That(NecronomiconPresentationAssets.OrbFrames, Is.Not.Null);
            Assert.That(NecronomiconPresentationAssets.OrbFrames.Count, Is.EqualTo(NecronomiconPresentationAssets.OrbFrameCount));
            Assert.That(NecronomiconPresentationAssets.BurstFrames, Is.Not.Null);
            Assert.That(NecronomiconPresentationAssets.BurstFrames.Count, Is.EqualTo(NecronomiconPresentationAssets.BurstFrameCount));

            Assert.That(After333Localization.TryGetCardFaceText(NecronomiconRules.CardId, GameLanguage.Korean, out var koFace), Is.True);
            Assert.That(koFace.Name, Is.EqualTo("네크로노미콘"));
            Assert.That(koFace.Effect, Does.Contain("<b>소생</b>"));
            Assert.That(After333Localization.TryGetCardFaceText(NecronomiconRules.CardId, GameLanguage.English, out var enFace), Is.True);
            Assert.That(enFace.Name, Is.EqualTo("Necronomicon"));
            Assert.That(enFace.Effect, Does.Contain("<b>Revive</b>"));

            // 6. Purple Revive-grant aura VFX (Revive_0..Revive_9) loads & OccupantStatIncreaseVfx detects HasGrantedRevive transition!
            var reviveAuraFrames = StatIncreaseQiGraphic.GetFrames(OccupantStatIncreaseKind.Revive);
            Assert.That(reviveAuraFrames.Count, Is.EqualTo(StatIncreaseQiGraphic.FrameCount));
            Assert.That(reviveAuraFrames[0].name, Is.EqualTo("Revive_0"));
        }

        [UnityTest]
        public IEnumerator Necronomicon_GrantRevive_PlaysPurpleAuraVfxOnChosenUnit()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            var root = new GameObject("NecroAuraFixture", typeof(RectTransform), typeof(Canvas));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1920f, 1080f);
            var boardPresenter = root.AddComponent<BoardPresenter>();
            var vfx = root.AddComponent<OccupantStatIncreaseVfx>();

            var tileGo = new GameObject("PlayerTile_10", typeof(RectTransform));
            tileGo.transform.SetParent(root.transform, false);
            var tileView = tileGo.AddComponent<TileView>();
            tileView.Configure(PlayerId.Player, 1, 0);
            var tileTextView = tileGo.AddComponent<TileTextView>();
            SetPrivateField(tileTextView, "_tileView", tileView);
            var imgGo = new GameObject("OccupantVisual", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(tileGo.transform, false);
            var img = imgGo.GetComponent<Image>();
            img.rectTransform.sizeDelta = new Vector2(128f, 128f);
            img.sprite = StatIncreaseQiGraphic.GetFrames(OccupantStatIncreaseKind.Revive)[0];
            SetPrivateField(tileTextView, "_occupantVisualRoot", img.rectTransform);
            SetPrivateField(tileTextView, "_occupantVisualImage", img);
            SetPrivateField(boardPresenter, "_playerTileViews", new[] { tileView });
            SetPrivateField(boardPresenter, "_aiTileViews", Array.Empty<TileView>());

            try
            {
                var battle = CreateMainPhaseBattle();
                var goblin = new UnitState(
                    "p-goblin-aura", "Goblin", PlayerId.Player, new TileCoord(1, 0),
                    AttackType.Melee, attack: 10, maxHp: 10, canMove: true, isScience: false, sciencePowerUpkeep: 0);
                battle.PlayerBoard.Place(goblin.Position, goblin);
                tileView.Present(goblin);
                SetPrivateField(tileTextView, "_lastVisualRuntimeId", goblin.RuntimeId);

                // Baseline observe: no aura yet.
                Assert.That(vfx.Observe(battle, boardPresenter), Is.False);
                Assert.That(vfx.IsPlayingFor(PlayerId.Player, goblin.RuntimeId), Is.False);

                // Necronomicon grants Revive -> purple aura plays on chosen unit without firing attack-increase sound!
                goblin.GrantRevive();
                Assert.That(vfx.Observe(battle, boardPresenter), Is.False);
                Assert.That(vfx.IsPlayingFor(PlayerId.Player, goblin.RuntimeId), Is.True);
                Assert.That(vfx.GetIncreaseKind(PlayerId.Player, goblin.RuntimeId), Is.EqualTo(OccupantStatIncreaseKind.Revive));

                // After reviving (ReviveUsed == true, HasGrantedRevive == false) -> re-granting triggers purple aura again!
                vfx.Cancel();
                Assert.That(goblin.TryTriggerRevive(), Is.True);
                Assert.That(vfx.Observe(battle, boardPresenter), Is.False);
                Assert.That(vfx.IsPlayingFor(PlayerId.Player, goblin.RuntimeId), Is.False);

                goblin.GrantRevive();
                Assert.That(vfx.Observe(battle, boardPresenter), Is.False);
                Assert.That(vfx.IsPlayingFor(PlayerId.Player, goblin.RuntimeId), Is.True);
                Assert.That(vfx.GetIncreaseKind(PlayerId.Player, goblin.RuntimeId), Is.EqualTo(OccupantStatIncreaseKind.Revive));
            }
            finally
            {
                UnityEngine.Object.Destroy(root);
            }
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }
    }
}
