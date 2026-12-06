using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Online;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using UnityEditor;

namespace Project333.Tests.EditMode
{
    public sealed class LegacyTests
    {
        // 2026-11-22: Zombie's draw Legacy was replaced by 좀비 감염 and the Skeletons' by 소생, so no
        // current card draws on death. The DrawCards kind stays supported without a registered card.
        [TestCase("Zombie")] [TestCase("Skeleton")] [TestCase("SkeletonArcher")]
        public void FormerDrawLegacyCards_NoLongerHaveLegacy(string id)
        {
            Assert.That(LegacyRules.HasLegacy(id), Is.False);
            var state = State(); var unit = Add(state, id, PlayerId.Player, 0);
            OccupantDestructionService.DestroyOccupant(state, PlayerId.Player, unit);
            Assert.That(state.CardDrawEvents, Is.Empty);
        }

        [TestCase("erasure")] [TestCase("drained")] [TestCase("sealed")]
        public void SuppressedLegacy_IsInactive(string suppression)
        {
            var state = State();
            var plant = new BuildingState("plant", "NuclearPowerPlant", PlayerId.AI, new TileCoord(0, 0), false, 0, 30);
            state.AIBoard.Place(plant.Position, plant);
            if (suppression == "erasure") plant.ApplyErasure();
            else if (suppression == "drained") plant.IsDrained = true;
            else plant.EnterSealbound(2);
            Assert.That(OccupantDestructionService.HasActiveLegacyEffect(plant), Is.False);
        }

        [TestCase("NuclearPowerPlant")]
        public void JsonNativeAndPreview_ExposeOneLegacyWithExactGenericTooltip(string id)
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText("Assets/Project333/Resources/Project333/Data/cards.json"));
            var definition = database.CreateProvider().GetRequired(id);
            var native = AssetDatabase.LoadAssetAtPath<CardDefinitionAsset>("Assets/Project333/ScriptableObjects/StarterTen/Cards/" + id + ".asset");
            Assert.That(native, Is.Not.Null);
            Assert.That(native.ToDefinition().HasLegacy && definition.HasLegacy, Is.True);
            var record = database.Cards.Single(x => x.Id == id);
            Assert.That(native.EffectText, Is.EqualTo(record.EffectText));
            Assert.That(native.SpecialEffectText, Is.EqualTo(record.SpecialEffectText));
            var entries = OccupantSpecialEffectTooltipCatalog.Build(definition);
            var legacy = entries.Single(x => x.Title == "유산");
            Assert.That(legacy.Description, Is.EqualTo("사망/파괴 시 효과를 발동한다."));
        }

        private static UnitState Add(BattleState state, string card, PlayerId owner, int column)
        {
            var unit = new UnitState(Guid.NewGuid().ToString("N"), card, owner, new TileCoord(column, 0),
                AttackType.Melee, 3, 10, true, false, 0);
            state.GetBoard(owner).Place(unit.Position, unit);
            return unit;
        }
        private static BattleState State()
        {
            var deck = Enumerable.Range(0, 33).Select(x => "draw-" + x).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.ClearCardDrawEvents();
            return state;
        }
    }
}
