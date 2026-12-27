using System;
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
using Project333.Runtime.Presentation.Localization;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class DisarmTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Disarm.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [TearDown]
        public void TearDown()
        {
            After333Localization.ResetForTests(GameLanguage.Korean);
        }

        [Test]
        public void Disarm_JsonValidatorUpgradeAndLocalization_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == DisarmRules.CardId);
            var provider = database.CreateProvider();
            var spell = (ScriptedSpellCardDefinition)provider.GetRequired(DisarmRules.CardId);

            Assert.That(spell.DisplayName, Is.EqualTo("무장 해제"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.ScriptedSpell));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(record.ChargeTileFootprint, Is.EqualTo(ChargeTileFootprint.None));
            Assert.That(spell.Cost.Gold, Is.EqualTo(2));
            Assert.That(spell.Cost.Mana + spell.Cost.Qi + spell.Cost.Power, Is.EqualTo(0));
            Assert.That(spell.EffectId, Is.EqualTo(DisarmRules.EffectId));
            Assert.That(record.EffectText, Is.EqualTo(DisarmRules.EffectDescription));
            Assert.That(record.SpecialEffectText, Is.Empty);
            Assert.That(record.Damage, Is.EqualTo(0));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.None));
            Assert.That(record.TriggerCount, Is.EqualTo(0));
            Assert.That(record.EffectAmount, Is.EqualTo(0));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);

            Assert.That(CardUpgradeRules.IsCardUpgradeable(spell), Is.False);
            Assert.That(SpellCardUseRules.RequiresBoardTarget(spell), Is.True);
            Assert.That(SpellCardUseRules.IsUntargeted(spell), Is.False);

            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            Assert.That(After333Localization.ResolveUiCardName(DisarmRules.CardId, null), Is.EqualTo("무장 해제"));
            Assert.That(After333Localization.TryGetLocalizedCardEffectPlainText(DisarmRules.CardId, GameLanguage.Korean, out var koEffect), Is.True);
            Assert.That(koEffect, Is.EqualTo("상대방의 무기를 파괴한다."));
            Assert.That(After333Localization.ResolveEffectBoxKind(DisarmRules.CardId), Is.EqualTo(CardEffectBoxKind.SpellWithoutStat));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(After333Localization.ResolveUiCardName(DisarmRules.CardId, null), Is.EqualTo("Disarm"));
            Assert.That(After333Localization.TryGetLocalizedCardEffectPlainText(DisarmRules.CardId, GameLanguage.English, out var enEffect), Is.True);
            Assert.That(enEffect, Is.EqualTo("Destroy your opponent's weapon."));
        }

        [Test]
        public void Disarm_NativeCardAssetCatalogAndArtwork_AreRegisteredAndComplete()
        {
            var cardAsset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(CardAssetPath);
            Assert.That(cardAsset, Is.Not.Null);
            Assert.That(cardAsset.CardId, Is.EqualTo(DisarmRules.CardId));
            var def = (ScriptedSpellCardDefinition)cardAsset.ToDefinition();
            Assert.That(def.DisplayName, Is.EqualTo("무장 해제"));
            Assert.That(cardAsset.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(cardAsset.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(def.Cost.Gold, Is.EqualTo(2));
            Assert.That(def.EffectId, Is.EqualTo(DisarmRules.EffectId));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == DisarmRules.CardId), Is.True);

            var cardArt = Resources.Load<Sprite>("Project333/CardArtwork/Disarm");
            Assert.That(cardArt, Is.Not.Null, "Disarm card artwork sprite must load from Resources.");
        }

        [Test]
        public void Disarm_LegalTargets_OnlyOpponentMasterWithEquippedWeapon()
        {
            var state = CreateBattleState(playerGold: 5);
            var enemyMasterPos = state.AI.Master.Position;
            var ownMasterPos = state.Player.Master.Position;

            // Unarmed opponent Master is not a legal target.
            Assert.That(DisarmRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, enemyMasterPos), Is.False);

            // Own Master even with a weapon is not a legal target.
            state.Player.Master.EquipWeapon(LightsaberRules.CardId, 25, 2, AttackType.Melee, DamageType.Physical, sciencePowerUpkeep: 1);
            Assert.That(DisarmRules.IsLegalTarget(state, PlayerId.Player, PlayerId.Player, ownMasterPos), Is.False);

            // Enemy unit and empty tile are not legal targets.
            var enemyUnit = new UnitState("enemy-goblin", "Goblin", PlayerId.AI, new TileCoord(0, 0),
                AttackType.Melee, 20, 20, true, false, 0);
            state.AIBoard.Place(enemyUnit.Position, enemyUnit);
            Assert.That(DisarmRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, new TileCoord(0, 0)), Is.False);
            Assert.That(DisarmRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, new TileCoord(1, 0)), Is.False);

            // Armed opponent Master IS a legal target.
            state.AI.Master.EquipWeapon(HolySwordRules.CardId, 33, 3, AttackType.Melee, DamageType.Fixed, grantsPurify: true);
            Assert.That(DisarmRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, enemyMasterPos), Is.True);

            // Dead opponent Master is not a legal target.
            state.AI.Master.CurrentHp = 0;
            Assert.That(DisarmRules.IsLegalTarget(state, PlayerId.Player, PlayerId.AI, enemyMasterPos), Is.False);
        }

        [Test]
        public void Disarm_CastDestroysOpponentWeapon_RestoresMasterStatsAndEmitsWeaponBrokenEvent()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerGold: 5);
            var processor = CreateProcessor(provider);

            state.AI.Master.EquipWeapon(NecronomiconRules.CardId, 24, 2, AttackType.Ranged, DamageType.Magic);
            state.Player.Master.EquipWeapon(LightsaberRules.CardId, 25, 2, AttackType.Melee, DamageType.Physical, sciencePowerUpkeep: 1);
            var disarmCard = state.Player.Hand.Add(DisarmRules.CardId);

            Assert.That(state.AI.Master.HasEquippedWeapon, Is.True);
            Assert.That(state.AI.Master.Attack, Is.EqualTo(27));
            Assert.That(state.AI.Master.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(state.AI.Master.DamageType, Is.EqualTo(DamageType.Magic));

            var goldBefore = state.Player.Resources.Gold;
            processor.Execute(state, PlayerId.Player, new CastScriptedSpellCommand(
                DisarmRules.CardId,
                PlayerId.AI,
                state.AI.Master.Position,
                disarmCard.RuntimeId));

            // Costs 2 gold and consumes Disarm from hand.
            Assert.That(state.Player.Resources.Gold, Is.EqualTo(goldBefore - 2));
            Assert.That(state.Player.Hand.Cards.Any(c => c.RuntimeId == disarmCard.RuntimeId), Is.False);

            // Opponent Master's weapon is destroyed and stats/attack type revert to Master defaults.
            Assert.That(state.AI.Master.HasEquippedWeapon, Is.False);
            Assert.That(state.AI.Master.Attack, Is.EqualTo(3));
            Assert.That(state.AI.Master.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(state.AI.Master.DamageType, Is.EqualTo(DamageType.Physical));

            // Own Master's weapon stays completely intact.
            Assert.That(state.Player.Master.HasEquippedWeapon, Is.True);
            Assert.That(state.Player.Master.EquippedWeaponCardId, Is.EqualTo(LightsaberRules.CardId));

            // WeaponBroken event is emitted with wasReplaced == false.
            var brokenEvent = state.WeaponEvents.SingleOrDefault(e =>
                e.Kind == BattleWeaponEventKind.Broken &&
                e.OwnerId == PlayerId.AI &&
                e.CardId == NecronomiconRules.CardId);
            Assert.That(brokenEvent, Is.Not.Null);
            Assert.That(brokenEvent.Durability, Is.EqualTo(0));
            Assert.That(brokenEvent.WasReplaced, Is.False);

            // Casting a second Disarm on now-unarmed opponent Master is rejected.
            var secondCard = state.Player.Hand.Add(DisarmRules.CardId);
            Assert.Throws<InvalidOperationException>(() => processor.Execute(state, PlayerId.Player, new CastScriptedSpellCommand(
                DisarmRules.CardId,
                PlayerId.AI,
                state.AI.Master.Position,
                secondCard.RuntimeId)));
        }

        [Test]
        public void Disarm_AiDecisionAndMulligan_UseDisarmAgainstArmedOpponentMasterOnly()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var state = CreateBattleState(playerGold: 0, aiGold: 4, activePlayer: PlayerId.AI);
            while (state.AI.Hand.Cards.Count > 0)
                state.AI.Hand.Remove(state.AI.Hand.Cards[0].CardId, state.AI.Hand.Cards[0].RuntimeId);
            state.AI.Hand.Add(DisarmRules.CardId);
            var planner = new AiDecisionService(provider);

            // When Player Master has no weapon, AI must not cast Disarm.
            var cmdUnarmed = planner.GetNextCommand(state);
            Assert.That(cmdUnarmed is CastScriptedSpellCommand c1 && c1.CardId == DisarmRules.CardId, Is.False);

            // When Player Master equips HolySword, AI casts Disarm targeting Player Master.
            state.Player.Master.EquipWeapon(HolySwordRules.CardId, 33, 3, AttackType.Melee, DamageType.Fixed, grantsPurify: true);
            var cmdArmed = planner.GetNextCommand(state);
            Assert.That(cmdArmed, Is.TypeOf<CastScriptedSpellCommand>());
            var castCmd = (CastScriptedSpellCommand)cmdArmed;
            Assert.That(castCmd.CardId, Is.EqualTo(DisarmRules.CardId));
            Assert.That(castCmd.TargetOwnerId, Is.EqualTo(PlayerId.Player));
            Assert.That(castCmd.TargetCoord, Is.EqualTo(state.Player.Master.Position));

            // Opening hand mulligan should treat Disarm as a reactive tech card and replace it.
            var mulligan = new AiMulliganPolicy();
            var replace = mulligan.SelectCardsToReplace(
                new[] { DisarmRules.CardId, "Goblin", "GoldMiner", "OrcWarrior", "firebolt" },
                isFirstPlayer: true,
                provider);
            Assert.That(replace, Does.Contain(DisarmRules.CardId));
        }

        private static BattleState CreateBattleState(int playerGold = 5, int aiGold = 5, PlayerId activePlayer = PlayerId.Player)
        {
            var deck = Enumerable.Repeat(DisarmRules.CardId, 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, activePlayer));
            state.RestoreRuntimeState(2, activePlayer, PhaseType.Main);
            state.Player.Resources.Add(new ResourceSet(0, 0, 0, playerGold));
            state.AI.Resources.Add(new ResourceSet(0, 0, 0, aiGold));
            return state;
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
    }
}
