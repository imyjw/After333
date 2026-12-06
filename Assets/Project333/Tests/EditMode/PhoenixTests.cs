using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class PhoenixTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Phoenix.asset";

        private sealed class FixedUpgradeLevelProvider : ICardUpgradeLevelProvider
        {
            private readonly int _level;
            public FixedUpgradeLevelProvider(int level) => _level = level;
            public int GetUpgradeLevel(PlayerId playerId, string cardId) => _level;
        }

        [Test]
        public void Phoenix_MatchesConfirmedMetadataUpgradeAndArtwork()
        {
            var jsonDatabase = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var record = jsonDatabase.Cards.Single(c => c.Id == PhoenixRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("불사조"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Gold, Is.EqualTo(6));
            Assert.That(record.Attack, Is.EqualTo(30));
            Assert.That(record.Health, Is.EqualTo(20));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Magic));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.HasFlying, Is.True);
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Beast }));

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(PhoenixRules.CardId));
            Assert.That(Resources.Load<Texture2D>("Project333/CardArtwork/Phoenix"), Is.Not.Null);

            var definition = jsonDatabase.CreateProvider().GetRequired(PhoenixRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv2 = CardLevelStatRules.CalculateBonus(PhoenixRules.CardId, 2);
            Assert.That(lv2.AttackBonus, Is.EqualTo(0));
            Assert.That(lv2.HpBonus, Is.EqualTo(6));
            var lv3 = CardLevelStatRules.CalculateBonus(PhoenixRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(3));
            Assert.That(lv3.HpBonus, Is.EqualTo(6));
        }

        [Test]
        public void Phoenix_RevivesOncePerTurnWithUpgradedBaselineStats_IgnoringTemporaryBuffs()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            state.Player.Resources.Add(new ResourceSet(0, 0, 0, 10));
            state.Player.Hand.Add(PhoenixRules.CardId);

            var coord = new TileCoord(1, 0);
            var playService = new PlayCardService(provider, new SummonService(), new FixedUpgradeLevelProvider(3));
            var phoenix = playService.PlayUnitCard(state, PlayerId.Player, PhoenixRules.CardId, coord);
            Assert.That(phoenix, Is.Not.Null);
            // Lv.3 Phoenix (standard 2026-12-01): 30 + 3 = 33 ATK, 20 + 6 = 26 HP.
            Assert.That(phoenix.Attack, Is.EqualTo(33));
            Assert.That(phoenix.MaxHp, Is.EqualTo(26));
            Assert.That(phoenix.CurrentHp, Is.EqualTo(26));
            Assert.That(phoenix.HasActiveFlying, Is.True);

            // Buff Phoenix (+10 ATK / +10 HP) and apply status debuffs before first death.
            phoenix.ApplyCombatStatBuff("TestBuff", 10, 10);
            phoenix.ApplyStun(2);
            Assert.That(phoenix.Attack, Is.EqualTo(43));
            Assert.That(phoenix.MaxHp, Is.EqualTo(36));

            // 1st lethal damage on turn 1 -> revives in place at Lv.3 baseline (33/26), clearing buffs & stun.
            phoenix.CurrentHp = 0;
            OccupantDestructionService.ResolveDefeatedOccupants(state);

            var revived = state.PlayerBoard.GetOccupant(coord);
            Assert.That(revived, Is.SameAs(phoenix));
            Assert.That(revived.IsAlive, Is.True);
            Assert.That(revived.Attack, Is.EqualTo(33));
            Assert.That(revived.MaxHp, Is.EqualTo(26));
            Assert.That(revived.CurrentHp, Is.EqualTo(26));
            Assert.That(revived.IsStunned, Is.False);
            Assert.That(revived.LastPhoenixRevivalTurnNumber, Is.EqualTo(state.TurnNumber));

            // 2nd lethal damage on the SAME turn -> dies permanently.
            phoenix.CurrentHp = 0;
            OccupantDestructionService.ResolveDefeatedOccupants(state);
            Assert.That(state.PlayerBoard.GetOccupant(coord), Is.Null);
        }

        [Test]
        public void Phoenix_CanReviveAgainOnTheNextTurn()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            state.Player.Resources.Add(new ResourceSet(0, 0, 0, 10));
            state.Player.Hand.Add(PhoenixRules.CardId);

            var coord = new TileCoord(2, 0);
            var phoenix = new PlayCardService(provider).PlayUnitCard(state, PlayerId.Player, PhoenixRules.CardId, coord);
            var firstTurn = state.TurnNumber;

            // Die once on turn 1 -> revives.
            phoenix.CurrentHp = 0;
            OccupantDestructionService.ResolveDefeatedOccupants(state);
            Assert.That(state.PlayerBoard.GetOccupant(coord), Is.SameAs(phoenix));
            Assert.That(phoenix.CurrentHp, Is.EqualTo(20));
            Assert.That(phoenix.LastPhoenixRevivalTurnNumber, Is.EqualTo(firstTurn));

            // Advance to next turn -> Phoenix can revive once again.
            state.RestoreRuntimeState(firstTurn + 1, PlayerId.AI, PhaseType.Main);
            Assert.That(state.TurnNumber, Is.EqualTo(firstTurn + 1));

            phoenix.CurrentHp = 0;
            OccupantDestructionService.ResolveDefeatedOccupants(state);
            Assert.That(state.PlayerBoard.GetOccupant(coord), Is.SameAs(phoenix));
            Assert.That(phoenix.CurrentHp, Is.EqualTo(20));
            Assert.That(phoenix.LastPhoenixRevivalTurnNumber, Is.EqualTo(firstTurn + 1));
        }

        [Test]
        public void Phoenix_DoesNotReviveWhenEffectsAreSuppressedByErasure()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            state.Player.Resources.Add(new ResourceSet(0, 0, 0, 10));
            state.Player.Hand.Add(PhoenixRules.CardId);

            var coord = new TileCoord(0, 0);
            var phoenix = new PlayCardService(provider).PlayUnitCard(state, PlayerId.Player, PhoenixRules.CardId, coord);
            phoenix.ApplyErasure();
            Assert.That(phoenix.EffectsSuppressed, Is.True);

            phoenix.CurrentHp = 0;
            OccupantDestructionService.ResolveDefeatedOccupants(state);
            Assert.That(state.PlayerBoard.GetOccupant(coord), Is.Null);
        }

        [Test]
        public void Phoenix_RevivesFromExplicitDestroyOncePerTurn_AndPreservesStateInViewAndAiCopy()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var state = CreateBattleState();
            state.Player.Resources.Add(new ResourceSet(0, 0, 0, 10));
            state.Player.Hand.Add(PhoenixRules.CardId);

            var coord = new TileCoord(3, 0);
            var phoenix = new PlayCardService(provider).PlayUnitCard(state, PlayerId.Player, PhoenixRules.CardId, coord);

            // Explicit destruction (e.g. CheonraJimang) triggers once-per-turn revival.
            OccupantDestructionService.DestroyOccupant(state, PlayerId.Player, phoenix);
            Assert.That(state.PlayerBoard.GetOccupant(coord), Is.SameAs(phoenix));
            Assert.That(phoenix.LastPhoenixRevivalTurnNumber, Is.EqualTo(state.TurnNumber));

            // View factory + projector preserves LastPhoenixRevivalTurnNumber.
            var view = new BattleStateViewFactory().CreateForPlayer(state, "match-phoenix", PlayerId.Player);
            var projected = BattleStateViewProjector.CreateLocalPerspectiveState(view);
            var projectedPhoenix = projected.PlayerBoard.GetOccupant(coord);
            Assert.That(projectedPhoenix, Is.Not.Null);
            Assert.That(projectedPhoenix.LastPhoenixRevivalTurnNumber, Is.EqualTo(state.TurnNumber));

            // AI copy preserves LastPhoenixRevivalTurnNumber.
            var aiCopy = AiBattleStateCopy.Create(state);
            var aiPhoenix = aiCopy.PlayerBoard.GetOccupant(coord);
            Assert.That(aiPhoenix, Is.Not.Null);
            Assert.That(aiPhoenix.LastPhoenixRevivalTurnNumber, Is.EqualTo(state.TurnNumber));

            // Second explicit destruction on the same turn removes Phoenix permanently.
            OccupantDestructionService.DestroyOccupant(state, PlayerId.Player, phoenix);
            Assert.That(state.PlayerBoard.GetOccupant(coord), Is.Null);
        }

        private static BattleState CreateBattleState()
        {
            var deck = Enumerable.Repeat(PhoenixRules.CardId, 33).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
