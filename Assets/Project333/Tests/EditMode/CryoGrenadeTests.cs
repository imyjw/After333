using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class CryoGrenadeTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/CryoGrenade.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void CryoGrenade_JsonAssetCatalogTooltipAndRules_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == CryoGrenadeRules.CardId);
            var provider = database.CreateProvider();
            var spell = (ScriptedSpellCardDefinition)provider.GetRequired(CryoGrenadeRules.CardId);

            Assert.That(spell.DisplayName, Is.EqualTo("빙결 수류탄"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(spell.Cost.Power, Is.EqualTo(1));
            Assert.That(spell.Cost.Mana + spell.Cost.Qi + spell.Cost.Gold, Is.EqualTo(0));
            Assert.That(spell.EffectId, Is.EqualTo(CryoGrenadeRules.EffectId));
            Assert.That(record.EffectText, Is.EqualTo("2×2타일을 선택한다. 선택한 타일에 2턴동안 빙결을 부여한다."));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(spell), Is.False);
            Assert.That(SpellCardUseRules.IsUntargeted(spell), Is.False);

            var tooltips = OccupantSpecialEffectTooltipCatalog.Build(spell);
            Assert.That(tooltips.Select(t => t.Title), Is.EqualTo(new[] { "빙결" }));

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(CardAssetPath);
            Assert.That(asset, Is.Not.Null);
            var native = (ScriptedSpellCardDefinition)asset.ToDefinition();
            Assert.That(native.CardId, Is.EqualTo(CryoGrenadeRules.CardId));
            Assert.That(native.EffectId, Is.EqualTo(CryoGrenadeRules.EffectId));
            Assert.That(native.Cost.Power, Is.EqualTo(1));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == CryoGrenadeRules.CardId), Is.True);
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/CryoGrenade"), Is.Not.Null);

            Assert.That(CryoGrenadeRules.ResolveStartColumnFromHoveredColumn(0), Is.EqualTo(0));
            Assert.That(CryoGrenadeRules.ResolveStartColumnFromHoveredColumn(1), Is.EqualTo(1));
            Assert.That(CryoGrenadeRules.ResolveStartColumnFromHoveredColumn(2), Is.EqualTo(2));
            Assert.That(CryoGrenadeRules.ResolveStartColumnFromHoveredColumn(3), Is.EqualTo(3));
            Assert.That(CryoGrenadeRules.ResolveStartColumnFromHoveredColumn(4), Is.EqualTo(3));

            var vfxTex = Resources.Load<Texture2D>(CryoGrenadeVfx.SheetResourcePath);
            Assert.That(vfxTex, Is.Not.Null);
            Assert.That(vfxTex.width, Is.EqualTo(4096));
            Assert.That(vfxTex.height, Is.EqualTo(512));
            var vfxFrames = CryoGrenadeVfx.ImpactFrames;
            Assert.That(vfxFrames, Is.Not.Null);
            Assert.That(vfxFrames.Count, Is.EqualTo(CryoGrenadeVfx.FrameCount));
            foreach (var frame in vfxFrames)
            {
                Assert.That(frame.rect.width, Is.EqualTo(512f));
                Assert.That(frame.rect.height, Is.EqualTo(512f));
            }
        }

        [Test]
        public void Cast_FreezesUnitsBuildingsAndMasterIn2x2AreaWithoutStackingAndExpiresAfterTwoTurnEnds()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var deck = Enumerable.Range(0, 20).Select(i => "Card-" + i).ToList();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.Player.Resources.Spend(state.Player.Resources.Clone());
            state.Player.Resources.Add(new ResourceSet(0, 0, 5, 0));

            // AI board: Master is at (2, 1). Place unit at (1, 0), hidden unit at (2, 0), building at (1, 1),
            // outside unit at (0, 0) and (3, 0), sealbound unit at (2, 0) tested separately.
            var frontLeft = new UnitState("u1", "Goblin", PlayerId.AI, new TileCoord(1, 0), AttackType.Melee, 20, 20, true, false, 0);
            var frontHidden = new UnitState("u2", "Assassin", PlayerId.AI, new TileCoord(2, 0), AttackType.Melee, 25, 10, true, false, 0, hasHiding: true);
            var rearBuilding = new BuildingState("b1", "PowerPlant", PlayerId.AI, new TileCoord(1, 1), false, 0, 30);
            var outsideUnit = new UnitState("u3", "Goblin", PlayerId.AI, new TileCoord(3, 0), AttackType.Melee, 20, 20, true, false, 0);
            state.AIBoard.Place(frontLeft.Position, frontLeft);
            state.AIBoard.Place(frontHidden.Position, frontHidden);
            state.AIBoard.Place(rearBuilding.Position, rearBuilding);
            state.AIBoard.Place(outsideUnit.Position, outsideUnit);

            // Pre-existing longer freeze (3) should NOT be overwritten by 2; shorter (1) should extend to 2.
            frontLeft.ApplyFreeze(3);
            rearBuilding.ApplyFreeze(1);

            var service = new SpellService(provider);
            var c1 = state.Player.Hand.Add(CryoGrenadeRules.CardId);
            // Target 2x2 starting at column 1 -> columns 1 and 2, rows 0 and 1.
            service.CastScriptedSpell(state, PlayerId.Player, CryoGrenadeRules.CardId, PlayerId.AI, new TileCoord(1, 0), c1.RuntimeId);

            Assert.That(state.Player.Resources.Power, Is.EqualTo(4));
            Assert.That(frontLeft.FreezeTurnEndsRemaining, Is.EqualTo(3), "Longer existing freeze must be kept.");
            Assert.That(frontHidden.FreezeTurnEndsRemaining, Is.EqualTo(2), "Tile AoE freezes hidden enemy in area.");
            Assert.That(rearBuilding.FreezeTurnEndsRemaining, Is.EqualTo(2), "Shorter existing freeze upgrades to 2.");
            Assert.That(state.AI.Master.FreezeTurnEndsRemaining, Is.EqualTo(2), "Master inside 2x2 is frozen.");
            Assert.That(outsideUnit.FreezeTurnEndsRemaining, Is.EqualTo(0), "Outside 2x2 stays unfrozen.");

            // Can also target own board (including empty 2x2 area).
            var c2 = state.Player.Hand.Add(CryoGrenadeRules.CardId);
            service.CastScriptedSpell(state, PlayerId.Player, CryoGrenadeRules.CardId, PlayerId.Player, new TileCoord(0, 0), c2.RuntimeId);
            Assert.That(state.Player.Resources.Power, Is.EqualTo(3));

            // Turn end 1 -> 2 becomes 1; Turn end 2 -> 1 becomes 0 (unfrozen).
            var endTurnService = new EndTurnService();
            endTurnService.EndTurn(state);
            Assert.That(state.AI.Master.FreezeTurnEndsRemaining, Is.EqualTo(1));
            Assert.That(state.AI.Master.IsFrozen, Is.True);
            state.RestoreRuntimeState(state.TurnNumber, PlayerId.AI, PhaseType.Main);
            endTurnService.EndTurn(state);
            Assert.That(state.AI.Master.FreezeTurnEndsRemaining, Is.EqualTo(0));
            Assert.That(state.AI.Master.IsFrozen, Is.False);
            Assert.That(frontLeft.FreezeTurnEndsRemaining, Is.EqualTo(1));
        }
    }
}
