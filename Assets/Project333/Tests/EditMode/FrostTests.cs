using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.Cards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // 프로스트 (user-confirmed 2026-11-30): Fantasy Uncommon Elemental unit, mana 3, 10/40, melee physical.
    // After dealing actual damage by attack or counterattack, the damaged occupant is frozen for 2 turn ends.
    public sealed class FrostTests
    {
        private const string CardId = FrostRules.CardId;
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/Frost.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void Frost_MatchesConfirmedMetadataUpgradeAndBoardAssets()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));

            var record = database.Cards.Single(c => c.Id == CardId);
            Assert.That(record.DisplayName, Is.EqualTo("프로스트"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Fantasy));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Mana, Is.EqualTo(3));
            Assert.That(record.Cost.Qi + record.Cost.Power + record.Cost.Gold, Is.Zero);
            Assert.That(record.Attack, Is.EqualTo(10));
            Assert.That(record.Health, Is.EqualTo(40));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Melee));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.CanMove, Is.True);
            Assert.That(record.EffectText, Is.EqualTo("상대에게 피해를 입힌 후, 2턴 동안 빙결시킨다."));
            Assert.That(record.SpecialEffectText, Is.Empty);
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Elemental }));

            var definition = database.CreateProvider().GetRequired(CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(6), "Lv.3 ATK +6 (1+2+3, user 2026-12-11)");
            Assert.That(lv3.HpBonus, Is.EqualTo(6), "Lv.3 HP +6 (1+2+3)");

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(CardId));
            var native = (UnitCardDefinition)asset.ToDefinition();
            Assert.That(native.DisplayName, Is.EqualTo("프로스트"));
            Assert.That(native.Attack, Is.EqualTo(10));
            Assert.That(native.Health, Is.EqualTo(40));
            Assert.That(native.Cost.Mana, Is.EqualTo(3));
            Assert.That(native.Races, Is.EqualTo(new[] { UnitRace.Elemental }));

            var serialized = new SerializedObject(asset);
            var boardSprite = ((CardDefinitionAsset)serialized.targetObject).BoardSprite as Sprite;
            Assert.That(boardSprite, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(boardSprite), Is.EqualTo("Assets/Unit/Frost/Idle.png"));
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.name, Is.EqualTo("Frost"));
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { "Attack", "BeAttacked", "Death", "Idle", "Run" }));
            AssertClip(controller, "Idle", 4);
            AssertClip(controller, "Run", 6);
            AssertClip(controller, "Attack", 6);
            AssertClip(controller, "BeAttacked", 2);
            AssertClip(controller, "Death", 7);

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == CardId), Is.EqualTo(1));
            CardArtworkLibrary.ClearCacheForTests();
            try
            {
                Assert.That(CardArtworkLibrary.TryGetArtwork(CardId, out var art), Is.True);
                Assert.That(art, Is.Not.Null);
            }
            finally { CardArtworkLibrary.ClearCacheForTests(); }
        }

        [Test]
        public void AttackEffectLoadsFourFramesFromAttackFrameThree_AndLongPressShowsFreeze()
        {
            // User 2026-12-01: board clips play at 1x again; the split-off white slash plays as its own VFX.
            Assert.That(FrostPresentationAssets.CardId, Is.EqualTo(CardId));
            var spec = FrostPresentationAssets.AttackEffect;
            Assert.That(SplitAttackEffectVfx.TryGetSpec(CardId, out var registered), Is.True);
            Assert.That(registered, Is.SameAs(spec));
            SplitAttackEffectVfx.ClearCacheForTests();
            try
            {
                var frames = SplitAttackEffectVfx.GetFrames(spec);
                Assert.That(frames.Count, Is.EqualTo(spec.FrameCount));
                Assert.That(frames.Count, Is.EqualTo(4));
                for (var i = 0; i < frames.Count; i++)
                {
                    Assert.That(frames[i].name, Is.EqualTo("AttackEffect_" + i));
                    Assert.That(frames[i].rect.size, Is.EqualTo(new Vector2(512f, 512f)));
                }
            }
            finally { SplitAttackEffectVfx.ClearCacheForTests(); }

            Assert.That(spec.WindupDuration, Is.EqualTo(2f / 12f).Within(0.0001f));
            Assert.That(spec.WindupDuration + spec.EffectDuration,
                Is.EqualTo(0.5f).Within(0.0001f), "The slash ends with Frost's 6-frame Attack clip.");
            Assert.That(spec.GetCenterOffsetFraction(1f), Is.EqualTo(new Vector2(0.25f, 0f)));
            Assert.That(spec.GetCenterOffsetFraction(-1f), Is.EqualTo(new Vector2(-0.25f, 0f)));
            var unit = Unit("frost-preview", CardId, PlayerId.Player, new TileCoord(0, 0), 10, 40);
            Assert.That(OccupantSpecialEffectTooltipCatalog.Build(null, unit).Select(entry => entry.Title), Does.Contain("빙결"));
        }

        [Test]
        public void AttackFreezesTheDamagedUnitForTwoTurnEnds()
        {
            var state = State();
            var frost = Frost(state, new TileCoord(0, 0));
            var target = Unit("target", "Goblin", PlayerId.AI, new TileCoord(0, 0), 0, 100);
            state.AIBoard.Place(target.Position, target);

            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.Player, frost.Position, target.Position);

            Assert.That(target.CurrentHp, Is.EqualTo(90));
            Assert.That(target.FreezeTurnEndsRemaining, Is.EqualTo(FrostRules.FreezeTurnEnds));
            Assert.That(FrostRules.FreezeTurnEnds, Is.EqualTo(2));
        }

        [Test]
        public void CounterattackDamageAlsoFreezesTheAttacker()
        {
            var state = State();
            state.SetActivePlayer(PlayerId.AI);
            var frost = Frost(state, new TileCoord(0, 0));
            var attacker = Unit("attacker", "Goblin", PlayerId.AI, new TileCoord(0, 0), 5, 100);
            Ready(attacker);
            state.AIBoard.Place(attacker.Position, attacker);

            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.AI, attacker.Position, frost.Position);

            Assert.That(attacker.CurrentHp, Is.EqualTo(90), "Frost counterattacked for 10.");
            Assert.That(attacker.FreezeTurnEndsRemaining, Is.EqualTo(2));
        }

        [Test]
        public void BlockedHitOrSuppressedFrostDoesNotFreeze()
        {
            var state = State();
            var frost = Frost(state, new TileCoord(0, 0));
            var armoured = Unit("armoured", "Goblin", PlayerId.AI, new TileCoord(0, 0), 0, 100, physicalDefense: 50);
            state.AIBoard.Place(armoured.Position, armoured);
            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.Player, frost.Position, armoured.Position);
            Assert.That(armoured.CurrentHp, Is.EqualTo(100));
            Assert.That(armoured.FreezeTurnEndsRemaining, Is.Zero, "A fully blocked hit deals no damage and does not freeze.");

            var second = State();
            var erased = Frost(second, new TileCoord(1, 0));
            erased.ApplyErasure();
            var target = Unit("target", "Goblin", PlayerId.AI, new TileCoord(1, 0), 0, 100);
            second.AIBoard.Place(target.Position, target);
            new AttackService(new TargetingService(), _ => 0).Attack(second, PlayerId.Player, erased.Position, target.Position);
            Assert.That(target.CurrentHp, Is.EqualTo(90));
            Assert.That(target.FreezeTurnEndsRemaining, Is.Zero, "망각 suppresses Frost's effect.");
        }

        [Test]
        public void MastersAndBuildingsAreFrozenToo()
        {
            var state = State();
            var frost = Frost(state, new TileCoord(2, 0));
            new AttackService(new TargetingService(), _ => 0).Attack(state, PlayerId.Player, frost.Position, state.AI.Master.Position);
            Assert.That(state.AI.Master.FreezeTurnEndsRemaining, Is.EqualTo(2));

            var second = State();
            var frost2 = Frost(second, new TileCoord(0, 0));
            var building = new BuildingState("pond", "ManaPond", PlayerId.AI, new TileCoord(0, 0), false, 0, 50);
            second.AIBoard.Place(building.Position, building);
            new AttackService(new TargetingService(), _ => 0).Attack(second, PlayerId.Player, frost2.Position, building.Position);
            Assert.That(building.CurrentHp, Is.EqualTo(40));
            Assert.That(building.FreezeTurnEndsRemaining, Is.EqualTo(2));
        }

        private static void AssertClip(RuntimeAnimatorController controller, string name, int frames)
        {
            var clip = controller.animationClips.Single(c => c.name == name);
            Assert.That(clip.length, Is.EqualTo(frames / 12f).Within(.01f), name);
            var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip).Single(b => b.propertyName == "m_Sprite");
            var sprites = AnimationUtility.GetObjectReferenceCurve(clip, binding).Select(k => k.value as Sprite).ToArray();
            Assert.That(sprites.All(sprite => sprite != null &&
                AssetDatabase.GetAssetPath(sprite) == "Assets/Unit/Frost/" + name + ".png"), Is.True, name);
        }

        private static UnitState Frost(BattleState state, TileCoord coord)
        {
            var frost = Unit("frost", CardId, PlayerId.Player, coord, FrostRules.BaseAttack, FrostRules.BaseHealth,
                races: new[] { UnitRace.Elemental });
            Ready(frost);
            state.PlayerBoard.Place(coord, frost);
            return frost;
        }

        private static UnitState Unit(string id, string cardId, PlayerId owner, TileCoord coord, int attack, int hp,
            int physicalDefense = 0, UnitRace[] races = null) =>
            new UnitState(id, cardId, owner, coord, AttackType.Melee, attack, hp, true, false, 0,
                physicalDefense: physicalDefense, races: races);

        private static void Ready(OccupantState occupant)
        {
            occupant.HasSummoningSickness = false;
            occupant.RemainingAttacksThisTurn = 1;
        }

        private static BattleState State()
        {
            var deck = Enumerable.Range(0, 10).Select(i => "deck-" + i).ToArray();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.SetPhase(PhaseType.Main);
            return state;
        }
    }
}
