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
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    public sealed class WhitePhosphorusGrenadeTests
    {
        private const string CardsJsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string CardAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/WhitePhosphorusGrenade.asset";
        private const string CatalogAssetPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void WhitePhosphorusGrenade_JsonAssetCatalogUpgradeAndVfx_MatchConfirmedSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == WhitePhosphorusGrenadeRules.CardId);
            var provider = database.CreateProvider();
            var spell = (ScriptedSpellCardDefinition)provider.GetRequired(WhitePhosphorusGrenadeRules.CardId);

            Assert.That(spell.DisplayName, Is.EqualTo("백린 수류탄"));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(spell.Cost.Power, Is.EqualTo(3));
            Assert.That(spell.Cost.Mana + spell.Cost.Qi + spell.Cost.Gold, Is.EqualTo(0));
            Assert.That(spell.EffectId, Is.EqualTo(WhitePhosphorusGrenadeRules.EffectId));
            Assert.That(spell.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(spell.Damage, Is.EqualTo(20));
            Assert.That(spell.TriggerCount, Is.EqualTo(10));
            Assert.That(record.EffectText, Is.EqualTo("2×2타일을 선택한다. 선택한 타일에 10턴 동안 턴 종료 시 물리 데미지를 입힌다."));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(spell), Is.True);
            Assert.That(SpellCardUseRules.IsUntargeted(spell), Is.False);

            for (var lv = 0; lv <= CardUpgradeRules.MaxLevel; lv++)
            {
                Assert.That(CardStatDisplay.TryCreate(spell, lv, out var stats, spellPower: 20), Is.True);
                Assert.That(stats.Attack, Is.EqualTo(20 + lv * (lv + 1) / 2)); // User 2026-12-11: +1/+2/+3 per level, summed.
                Assert.That(stats.IsSpellPowerAmplified, Is.False);
            }

            var upgradeTable = OwnedCardsUpgradeTableData.Build(spell);
            Assert.That(upgradeTable.IsUpgradeable, Is.True);
            Assert.That(upgradeTable.EffectLabel, Is.EqualTo("물리 피해"));
            Assert.That(upgradeTable.Rows.Count, Is.EqualTo(CardUpgradeRules.MaxLevel));

            var asset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(CardAssetPath);
            Assert.That(asset, Is.Not.Null);
            var native = (ScriptedSpellCardDefinition)asset.ToDefinition();
            Assert.That(native.CardId, Is.EqualTo(WhitePhosphorusGrenadeRules.CardId));
            Assert.That(native.EffectId, Is.EqualTo(WhitePhosphorusGrenadeRules.EffectId));
            Assert.That(native.Damage, Is.EqualTo(20));
            Assert.That(native.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(native.TriggerCount, Is.EqualTo(10));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogAssetPath);
            Assert.That(catalog.Cards.Any(c => c != null && c.CardId == WhitePhosphorusGrenadeRules.CardId), Is.True);
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/WhitePhosphorusGrenade"), Is.Not.Null);

            var vfxTex = Resources.Load<Texture2D>(WhitePhosphorusGrenadeVfx.SheetResourcePath);
            Assert.That(vfxTex, Is.Not.Null);
            Assert.That(vfxTex.width, Is.EqualTo(4096));
            Assert.That(vfxTex.height, Is.EqualTo(512));
            var vfxFrames = WhitePhosphorusGrenadeVfx.ImpactFrames;
            Assert.That(vfxFrames, Is.Not.Null);
            Assert.That(vfxFrames.Count, Is.EqualTo(WhitePhosphorusGrenadeVfx.FrameCount));
            foreach (var frame in vfxFrames)
            {
                Assert.That(frame.rect.width, Is.EqualTo(512f));
                Assert.That(frame.rect.height, Is.EqualTo(512f));
            }

            var tileFlameTex = Resources.Load<Texture2D>(WhitePhosphorusTileFlameVfx.SheetResourcePath);
            Assert.That(tileFlameTex, Is.Not.Null);
            Assert.That(tileFlameTex.width, Is.EqualTo(3072));
            Assert.That(tileFlameTex.height, Is.EqualTo(512));
            var tileFlameFrames = WhitePhosphorusTileFlameVfx.FlameFrames;
            Assert.That(tileFlameFrames, Is.Not.Null);
            Assert.That(tileFlameFrames.Count, Is.EqualTo(WhitePhosphorusTileFlameVfx.FrameCount));
            foreach (var frame in tileFlameFrames)
            {
                Assert.That(frame.rect.width, Is.EqualTo(512f));
                Assert.That(frame.rect.height, Is.EqualTo(512f));
            }
        }

        [Test]
        public void TileFlameVfx_TracksActive2x2TilesStackingAndExpiry()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var deck = Enumerable.Range(0, 20).Select(i => "Card-" + i).ToList();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.Player.Resources.Spend(state.Player.Resources.Clone());
            state.Player.Resources.Add(new ResourceSet(0, 0, 10, 0));

            var insideTileGo = new GameObject("InsideTile", typeof(RectTransform), typeof(TileView));
            var outsideTileGo = new GameObject("OutsideTile", typeof(RectTransform), typeof(TileView));
            var ownBoardTileGo = new GameObject("OwnBoardTile", typeof(RectTransform), typeof(TileView));
            try
            {
                var insideTile = insideTileGo.GetComponent<TileView>();
                var outsideTile = outsideTileGo.GetComponent<TileView>();
                var ownBoardTile = ownBoardTileGo.GetComponent<TileView>();
                insideTile.Configure(PlayerId.AI, 2, 1);
                outsideTile.Configure(PlayerId.AI, 3, 1);
                ownBoardTile.Configure(PlayerId.Player, 2, 1);

                Assert.That(WhitePhosphorusTileFlameVfx.CountAt(state, insideTile, out _), Is.EqualTo(0));

                var spellService = new SpellService(provider);
                var c1 = state.Player.Hand.Add(WhitePhosphorusGrenadeRules.CardId);
                spellService.CastScriptedSpell(state, PlayerId.Player, WhitePhosphorusGrenadeRules.CardId, PlayerId.AI, new TileCoord(1, 0), c1.RuntimeId);

                Assert.That(WhitePhosphorusTileFlameVfx.CountAt(state, insideTile, out var triggers1), Is.EqualTo(1));
                Assert.That(triggers1, Is.EqualTo(10));
                Assert.That(WhitePhosphorusTileFlameVfx.CountAt(state, outsideTile, out _), Is.EqualTo(0));
                Assert.That(WhitePhosphorusTileFlameVfx.CountAt(state, ownBoardTile, out _), Is.EqualTo(0));

                var c2 = state.Player.Hand.Add(WhitePhosphorusGrenadeRules.CardId);
                spellService.CastScriptedSpell(state, PlayerId.Player, WhitePhosphorusGrenadeRules.CardId, PlayerId.AI, new TileCoord(1, 0), c2.RuntimeId);
                Assert.That(WhitePhosphorusTileFlameVfx.CountAt(state, insideTile, out var triggers2), Is.EqualTo(2));
                Assert.That(triggers2, Is.EqualTo(20));

                var endTurn = new EndTurnService();
                for (var i = 0; i < 10; i++)
                {
                    state.AI.Master.CurrentHp = 333;
                    state.RestoreRuntimeState(state.TurnNumber + 1, i % 2 == 0 ? PlayerId.Player : PlayerId.AI, PhaseType.Main);
                    endTurn.EndTurn(state);
                }

                Assert.That(WhitePhosphorusTileFlameVfx.CountAt(state, insideTile, out var triggersAfter), Is.EqualTo(0));
                Assert.That(triggersAfter, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(insideTileGo);
                Object.DestroyImmediate(outsideTileGo);
                Object.DestroyImmediate(ownBoardTileGo);
            }
        }

        [Test]
        public void Cast_TriggersAtBothPlayersTurnEndsForTenGlobalTurnsStacksAndRecords2x2BurnAreaEvent()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(CardsJsonPath)).CreateProvider();
            var deck = Enumerable.Range(0, 20).Select(i => "Card-" + i).ToList();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.Player.Resources.Spend(state.Player.Resources.Clone());
            state.Player.Resources.Add(new ResourceSet(0, 0, 10, 0));

            // AI Master is at (2, 1). Place armored unit at (1, 0), building at (1, 1), outside unit at (3, 0).
            var armoredUnit = new UnitState("u1", "ArmoredVehicle", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 15, 200, true, false, 0, physicalDefense: 5);
            var building = new BuildingState("b1", "PowerPlant", PlayerId.AI, new TileCoord(1, 1), false, 0, 200);
            var outsideUnit = new UnitState("u2", "Goblin", PlayerId.AI, new TileCoord(3, 0),
                AttackType.Melee, 20, 100, true, false, 0);
            state.AIBoard.Place(armoredUnit.Position, armoredUnit);
            state.AIBoard.Place(building.Position, building);
            state.AIBoard.Place(outsideUnit.Position, outsideUnit);

            var levelProvider = new FixedLevelProvider(1); // Lv.1 -> 21 Physical damage (+1/+2/+3 summed, user 2026-12-11)
            var spellService = new SpellService(provider, levelProvider);

            // Cast first White Phosphorus Grenade on AI columns 1..2 (rows 0..1) -> no immediate damage on cast.
            var c1 = state.Player.Hand.Add(WhitePhosphorusGrenadeRules.CardId);
            spellService.CastScriptedSpell(state, PlayerId.Player, WhitePhosphorusGrenadeRules.CardId, PlayerId.AI, new TileCoord(1, 0), c1.RuntimeId);
            Assert.That(state.Player.Resources.Power, Is.EqualTo(7));
            Assert.That(armoredUnit.CurrentHp, Is.EqualTo(200));
            Assert.That(building.CurrentHp, Is.EqualTo(200));
            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(333));

            // Influence tooltip appears on occupants inside the 2x2 zone.
            var influences = OccupantStatusTooltipCatalog.BuildInfluences(null, armoredUnit, state);
            Assert.That(influences.Any(t => t.Title.Contains("백린 수류탄")), Is.True);

            // Stack a second grenade on the same 2x2 zone at Lv.0 (20 Physical damage).
            levelProvider.Level = 0;
            var c2 = state.Player.Hand.Add(WhitePhosphorusGrenadeRules.CardId);
            spellService.CastScriptedSpell(state, PlayerId.Player, WhitePhosphorusGrenadeRules.CardId, PlayerId.AI, new TileCoord(1, 0), c2.RuntimeId);
            Assert.That(state.Player.Resources.Power, Is.EqualTo(4));

            var endTurn = new EndTurnService();

            // Global turn end #1 (Player's turn end): both grenades fire!
            // armoredUnit (def 5): (21-5) + (20-5) = 16 + 15 = 31 -> 169 HP
            // building (def 0): 21 + 20 = 41 -> 159 HP
            // AI Master (def 0): 21 + 20 = 41 -> 292 HP
            // outsideUnit: untouched -> 100 HP
            endTurn.EndTurn(state);
            Assert.That(armoredUnit.CurrentHp, Is.EqualTo(169));
            Assert.That(building.CurrentHp, Is.EqualTo(159));
            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(292));
            Assert.That(outsideUnit.CurrentHp, Is.EqualTo(100));

            var burnEvents = state.AreaSpellEffectEvents.Where(e => e.EffectId == WhitePhosphorusGrenadeRules.TurnEndBurnEffectId).ToList();
            Assert.That(burnEvents.Count, Is.EqualTo(2), "Stacked grenades each emit a 2x2 burn area event.");
            Assert.That(burnEvents[0].TargetOwnerId, Is.EqualTo(PlayerId.AI));
            Assert.That(burnEvents[0].TargetCoords.Count, Is.EqualTo(4));
            Assert.That(burnEvents[0].TargetCoords, Is.EquivalentTo(new[]
            {
                new TileCoord(1, 0), new TileCoord(2, 0), new TileCoord(1, 1), new TileCoord(2, 1)
            }));

            // Global turn end #2 (AI's turn end): triggers again!
            state.RestoreRuntimeState(state.TurnNumber, PlayerId.AI, PhaseType.Main);
            endTurn.EndTurn(state);
            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(251));
            Assert.That(state.PersistentEffects.Where(e => e.EffectId == WhitePhosphorusGrenadeRules.EffectId).All(e => e.RemainingTriggers == 8), Is.True);

            // Advance remaining 8 global turn ends (keep Master alive to verify exact 10-turn expiry).
            for (var turnEndIndex = 3; turnEndIndex <= 10; turnEndIndex++)
            {
                state.AI.Master.CurrentHp = 333;
                state.RestoreRuntimeState(state.TurnNumber, turnEndIndex % 2 == 1 ? PlayerId.Player : PlayerId.AI, PhaseType.Main);
                endTurn.EndTurn(state);
            }

            Assert.That(state.PersistentEffects.Where(e => e.EffectId == WhitePhosphorusGrenadeRules.EffectId).All(e => e.IsExpired && e.RemainingTriggers == 0), Is.True);

            // Global turn end #11: expired, no further damage or burn events.
            state.AI.Master.CurrentHp = 333;
            state.RestoreRuntimeState(state.TurnNumber, PlayerId.Player, PhaseType.Main);
            endTurn.EndTurn(state);
            Assert.That(state.AI.Master.CurrentHp, Is.EqualTo(333));
            Assert.That(state.AreaSpellEffectEvents.Any(e => e.EffectId == WhitePhosphorusGrenadeRules.TurnEndBurnEffectId), Is.False);
        }

        private sealed class FixedLevelProvider : ICardUpgradeLevelProvider
        {
            public int Level { get; set; }
            public FixedLevelProvider(int level) => Level = level;
            public int GetUpgradeLevel(PlayerId playerId, string cardId) => Level;
        }
    }
}
