using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Commands;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.Settings;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class AcidSlimeTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/AcidSlime.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string ControllerPath = "Assets/Unit/AcidSlime/AcidSlime.controller";

        [TearDown]
        public void TearDown()
        {
            After333Localization.ResetForTests(GameLanguage.Korean);
        }

        [Test]
        public void AcidSlime_JsonValidatorUpgradeAndLocalization_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == AcidSlimeRules.CardId);
            var provider = database.CreateProvider();
            var unit = (UnitCardDefinition)provider.GetRequired(AcidSlimeRules.CardId);

            Assert.That(unit.DisplayName, Is.EqualTo("산성 슬라임"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(unit.Cost.Mana, Is.EqualTo(3));
            Assert.That(unit.Cost.Qi + unit.Cost.Power + unit.Cost.Gold, Is.EqualTo(0));
            Assert.That(unit.Attack, Is.EqualTo(10));
            Assert.That(unit.Health, Is.EqualTo(10));
            Assert.That(unit.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(unit.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(unit.PhysicalDefense, Is.EqualTo(0));
            Assert.That(unit.MagicDefense, Is.EqualTo(0));
            Assert.That(unit.CanMove, Is.True);
            Assert.That(unit.Races, Is.Empty);
            Assert.That(record.Races, Is.Empty);
            Assert.That(record.EffectText, Is.EqualTo(AcidSlimeRules.EffectText));
            Assert.That(record.SpecialEffectText, Is.EqualTo(AcidSlimeRules.SpecialEffectText));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);

            Assert.That(unit.HasDeploy, Is.True);
            Assert.That(DeployRules.GetEffectKind(AcidSlimeRules.CardId), Is.EqualTo(DeployEffectKind.DestroyOpponentWeapon));
            Assert.That(DeployRules.RequiresTargetSelection(AcidSlimeRules.CardId), Is.False);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(unit), Is.True);

            Assert.That(CardLevelStatRules.CalculateBonus(AcidSlimeRules.CardId, 1), Is.EqualTo(new CardLevelStatBonus(1, 1)));
            Assert.That(CardLevelStatRules.CalculateBonus(AcidSlimeRules.CardId, 2), Is.EqualTo(new CardLevelStatBonus(3, 3)));
            Assert.That(CardLevelStatRules.CalculateBonus(AcidSlimeRules.CardId, 3), Is.EqualTo(new CardLevelStatBonus(6, 6)));
            Assert.That(CardLevelStatRules.ApplyAttackBonus(AcidSlimeRules.CardId, unit.Attack, 3), Is.EqualTo(16));
            Assert.That(CardLevelStatRules.ApplyHpBonus(AcidSlimeRules.CardId, unit.Health, 3), Is.EqualTo(16));

            // Localization & Deploy tooltip
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(After333Localization.ResolveUiCardName(AcidSlimeRules.CardId, null), Is.EqualTo("산성 슬라임"));
            Assert.That(After333Localization.TryGetLocalizedCardEffectPlainText(AcidSlimeRules.CardId, GameLanguage.Korean, out var koEffect), Is.True);
            Assert.That(koEffect, Does.Contain("출정").And.Contain("무기"));

            var dummyUnit = new UnitState("rt-acid", AcidSlimeRules.CardId, PlayerId.Player, new TileCoord(0, 0),
                AttackType.Melee, 10, 10, true, false, 0);
            var tooltipsKo = OccupantSpecialEffectTooltipCatalog.Build(unit, dummyUnit);
            Assert.That(tooltipsKo.Any(t => t.Title == DeployRules.TooltipTitleKo), Is.True);

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(After333Localization.ResolveUiCardName(AcidSlimeRules.CardId, null), Is.EqualTo("Acid Slime"));
            Assert.That(After333Localization.TryGetLocalizedCardEffectPlainText(AcidSlimeRules.CardId, GameLanguage.English, out var enEffect), Is.True);
            Assert.That(enEffect, Does.Contain("Deploy").And.Contain("weapon"));
            var tooltipsEn = OccupantSpecialEffectTooltipCatalog.Build(unit, dummyUnit);
            Assert.That(tooltipsEn.Any(t => t.Title == DeployRules.TooltipTitleEn), Is.True);
        }

        [Test]
        public void AcidSlime_NativeCardAssetBoardVisualAndController_AreRegisteredAndComplete()
        {
            var cardAsset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(CardAssetPath);
            Assert.That(cardAsset, Is.Not.Null);
            Assert.That(cardAsset.CardId, Is.EqualTo(AcidSlimeRules.CardId));
            Assert.That(cardAsset.HasDirectBoardVisuals, Is.False, "Board visuals must live in Resources/Project333/BoardVisuals/AcidSlime.asset.");
            Assert.That(cardAsset.ToDefinition().Cost.Mana, Is.EqualTo(3));
            Assert.That(((UnitCardDefinition)cardAsset.ToDefinition()).Races, Is.Empty);
            Assert.That(cardAsset.BoardSprite, Is.Not.Null);
            Assert.That(cardAsset.BoardAnimatorController, Is.Not.Null);

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == AcidSlimeRules.CardId), Is.True);

            var cardArt = Resources.Load<Sprite>("Project333/CardArtwork/AcidSlime");
            Assert.That(cardArt, Is.Not.Null);

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Assert.That(controller, Is.Not.Null);
            Assert.That(cardAsset.BoardAnimatorController, Is.SameAs(controller));

            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            foreach (var stateName in new[] { "Idle", "Run", "Attack", "BeAttacked", "Death" })
            {
                Assert.That(states.ContainsKey(stateName), Is.True, $"Missing state '{stateName}'");
                var clip = states[stateName].motion as AnimationClip;
                Assert.That(clip, Is.Not.Null, $"Missing clip for '{stateName}'");
                Assert.That(clip.isLooping, Is.EqualTo(stateName == "Idle" || stateName == "Run"), $"Loop mismatch for '{stateName}'");
            }
        }

        [Test]
        public void AcidSlime_DeployDestroysOpponentMasterWeapon_AndPreservesOwnMasterWeapon()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerMana: 10);
            var processor = CreateProcessor(provider);

            // Equip opponent Master with HolySword (Fixed +33, durability 3) and own Master with Lightsaber.
            state.AI.Master.EquipWeapon(HolySwordRules.CardId, 33, 3, AttackType.Melee, DamageType.Fixed, grantsPurify: true);
            state.Player.Master.EquipWeapon(LightsaberRules.CardId, 25, 2, AttackType.Melee, DamageType.Fixed, sciencePowerUpkeep: 1);
            Assert.That(state.AI.Master.HasEquippedWeapon, Is.True);
            Assert.That(state.AI.Master.Attack, Is.EqualTo(36));
            Assert.That(state.AI.Master.DamageType, Is.EqualTo(DamageType.Fixed));

            state.Player.Hand.Add(AcidSlimeRules.CardId);
            processor.Execute(state, PlayerId.Player, new PlayUnitCardCommand(AcidSlimeRules.CardId, new TileCoord(1, 0)));

            // Opponent weapon is destroyed and Master reverts to base Physical ATK 3.
            Assert.That(state.AI.Master.HasEquippedWeapon, Is.False);
            Assert.That(state.AI.Master.Attack, Is.EqualTo(3));
            Assert.That(state.AI.Master.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(state.AI.Master.DamageType, Is.EqualTo(DamageType.Physical));

            // WeaponBroken event recorded for opponent Master.
            Assert.That(state.WeaponEvents.Count, Is.EqualTo(1));
            var ev = state.WeaponEvents[0];
            Assert.That(ev.Kind, Is.EqualTo(BattleWeaponEventKind.Broken));
            Assert.That(ev.OwnerId, Is.EqualTo(PlayerId.AI));
            Assert.That(ev.CardId, Is.EqualTo(HolySwordRules.CardId));
            Assert.That(ev.Durability, Is.EqualTo(0));
            Assert.That(ev.WasReplaced, Is.False);

            // Own Master weapon is completely untouched, and AcidSlime is on board.
            Assert.That(state.Player.Master.HasEquippedWeapon, Is.True);
            Assert.That(state.Player.Master.EquippedWeaponCardId, Is.EqualTo(LightsaberRules.CardId));
            var summoned = state.PlayerBoard.GetOccupant(new TileCoord(1, 0));
            Assert.That(summoned, Is.Not.Null);
            Assert.That(summoned.CardId, Is.EqualTo(AcidSlimeRules.CardId));
        }

        [Test]
        public void AcidSlime_DeployWithNoOpponentWeapon_SummonsCleanlyWithoutWeaponEvent()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerMana: 10);
            var processor = CreateProcessor(provider);

            state.Player.Hand.Add(AcidSlimeRules.CardId);
            processor.Execute(state, PlayerId.Player, new PlayUnitCardCommand(AcidSlimeRules.CardId, new TileCoord(0, 0)));

            Assert.That(state.AI.Master.HasEquippedWeapon, Is.False);
            Assert.That(state.WeaponEvents, Is.Empty);
            Assert.That(state.PlayerBoard.GetOccupant(new TileCoord(0, 0))?.CardId, Is.EqualTo(AcidSlimeRules.CardId));
        }

        [Test]
        public void AcidSlime_RespectsDeployOrdering_SummonTrapRunsAfterDeploy_AndSuppressedOrNonHandDoesNotTrigger()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var processor = CreateProcessor(provider);

            // Case 1: SummonTrap (4-3 trap) runs AFTER Deploy (4-2) -> AcidSlime dies to trap, but opponent weapon IS destroyed!
            var stateSummonTrap = CreateBattleState(playerMana: 10);
            stateSummonTrap.AI.Resources.Add(new ResourceSet(0, 0, 0, 10));
            stateSummonTrap.AI.Master.EquipWeapon(DemonicSwordRules.CardId, 44, 1, AttackType.Melee, DamageType.Physical, grantsLifeSteal: true);
            InstallTrap(stateSummonTrap, provider, PlayerId.AI, SummonTrapCardRules.CardId);
            stateSummonTrap.SetActivePlayer(PlayerId.Player);
            stateSummonTrap.Player.Hand.Add(AcidSlimeRules.CardId);

            processor.Execute(stateSummonTrap, PlayerId.Player, new PlayUnitCardCommand(AcidSlimeRules.CardId, new TileCoord(1, 0)));

            Assert.That(stateSummonTrap.PlayerBoard.GetOccupant(new TileCoord(1, 0)), Is.Null, "SummonTrap kills 10 HP AcidSlime.");
            Assert.That(stateSummonTrap.AI.Master.HasEquippedWeapon, Is.False, "Deploy (4-2) must destroy opponent weapon before SummonTrap (4-3).");
            Assert.That(stateSummonTrap.WeaponEvents.Count, Is.EqualTo(1));
            Assert.That(stateSummonTrap.WeaponEvents[0].Kind, Is.EqualTo(BattleWeaponEventKind.Broken));

            // Case 2: Suppressed AcidSlime (e.g. Erasure) calling DeployEffectService.Resolve does NOT break opponent weapon.
            var stateSuppressed = CreateBattleState(playerMana: 10);
            stateSuppressed.AI.Master.EquipWeapon(HolySwordRules.CardId, 33, 3, AttackType.Melee, DamageType.Fixed, grantsPurify: true);
            var suppressedSlime = new UnitState("rt-suppressed", AcidSlimeRules.CardId, PlayerId.Player, new TileCoord(1, 0),
                AttackType.Melee, 10, 10, true, false, 0);
            suppressedSlime.ApplyErasure();
            stateSuppressed.PlayerBoard.Place(suppressedSlime.Position, suppressedSlime);

            DeployEffectService.Resolve(stateSuppressed, suppressedSlime, false, default, default);

            Assert.That(stateSuppressed.AI.Master.HasEquippedWeapon, Is.True, "Suppressed AcidSlime must not destroy opponent weapon.");
            Assert.That(stateSuppressed.WeaponEvents, Is.Empty);
        }

        private static void InstallTrap(BattleState state, ICardDefinitionProvider provider, PlayerId owner, string trapCardId)
        {
            state.SetActivePlayer(owner);
            var handCard = state.GetPlayer(owner).Hand.Add(trapCardId);
            new TrapService(provider).Install(state, owner, trapCardId, handCard.RuntimeId);
            state.ClearTrapEvents();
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

        private static BattleState CreateBattleState(int playerMana)
        {
            var deck = Enumerable.Repeat(AcidSlimeRules.CardId, 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.Player.Resources.Add(new ResourceSet(playerMana, 0, 0, 0));
            return state;
        }
    }
}
