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
    public sealed class AntiAircraftGunTests
    {
        private const string DataPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/AntiAircraftGun.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void AntiAircraftGun_MatchesConfirmedMetadataUpgradeAndBoardAssets()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join("\n", validation.Errors));
            var record = database.Cards.Single(c => c.Id == AntiAircraftGunRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo("대공포"));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.Unit));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.ScienceCivilization));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.True);
            Assert.That(record.Cost.Power, Is.EqualTo(3));
            Assert.That(record.Attack, Is.EqualTo(20));
            Assert.That(record.Health, Is.EqualTo(30));
            Assert.That(record.AttackType, Is.EqualTo(AttackType.Ranged));
            Assert.That(record.DamageType, Is.EqualTo(DamageType.Physical));
            Assert.That(record.PhysicalDefense, Is.EqualTo(0));
            Assert.That(record.MagicDefense, Is.EqualTo(0));
            Assert.That(record.CanMove, Is.False);
            Assert.That(record.IsScience, Is.False);
            Assert.That(record.SciencePowerUpkeep, Is.EqualTo(0));
            Assert.That(record.EffectText, Is.EqualTo("비행 소환물을 공격할 때 3배의 데미지를 입힌다."));
            Assert.That(record.SpecialEffectText, Is.EqualTo("이동 불가"));
            Assert.That(record.Races, Is.EqualTo(new[] { UnitRace.Robot }));

            var definition = database.CreateProvider().GetRequired(AntiAircraftGunRules.CardId);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.True);
            var lv3 = CardLevelStatRules.CalculateBonus(AntiAircraftGunRules.CardId, 3);
            Assert.That(lv3.AttackBonus, Is.EqualTo(6), "Lv.3 ATK +6 (1+2+3, user 2026-12-11)");
            Assert.That(lv3.HpBonus, Is.EqualTo(6), "Lv.3 HP +6 (1+2+3)");

            var asset = AssetDatabase.LoadAssetAtPath<UnitCardDefinitionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null);
            Assert.That(asset.CardId, Is.EqualTo(AntiAircraftGunRules.CardId));
            var serialized = new SerializedObject(asset);
            Assert.That(((CardDefinitionAsset)serialized.targetObject).BoardSprite, Is.Not.Null);
            Assert.That(serialized.FindProperty("_canMove").boolValue, Is.False);
            var controller = ((CardDefinitionAsset)serialized.targetObject).BoardAnimatorController as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            var clips = controller.animationClips.Select(c => c.name).OrderBy(n => n).ToArray();
            Assert.That(clips, Is.EqualTo(new[] { "Attack", "BeAttacked", "Death", "Idle" }));
            Assert.That(controller.animationClips.Single(c => c.name == "Attack").length, Is.EqualTo(5f / 12f).Within(.01f),
                "The shell leaves the muzzle on Attack frame 1 of 5 at 12 fps.");
            Assert.That(controller.animationClips.Single(c => c.name == "Idle").length, Is.EqualTo(8f / 12f).Within(.01f));
            Assert.That(controller.animationClips.Single(c => c.name == "Death").length, Is.EqualTo(7f / 12f).Within(.01f));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog.Cards.Count(card => card != null && card.CardId == AntiAircraftGunRules.CardId), Is.EqualTo(1));
            Assert.That(AntiAircraftGunPresentationAssets.CardId, Is.EqualTo(AntiAircraftGunRules.CardId));
        }

        [Test]
        public void AntiAircraftGun_DealsTripleDamageToAFlyingTarget()
        {
            var state = CreateBattleState(out var provider);
            var gun = SummonReadyGun(state, provider);
            var flier = PlaceEnemyFlier(state);
            Assert.That(flier.HasActiveFlying, Is.True);

            new AttackService().Attack(state, PlayerId.Player, new TileCoord(2, 0), new TileCoord(1, 0));

            Assert.That(flier.CurrentHp, Is.EqualTo(80 - 3 * 20));
            Assert.That(gun.IsAlive, Is.True);
        }

        [Test]
        public void AntiAircraftGun_DealsNormalDamageToAGroundTarget()
        {
            var state = CreateBattleState(out var provider);
            SummonReadyGun(state, provider);
            var target = new UnitState("enemy-golem", "Golem", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Melee, 0, 300, true, false, 0, races: new UnitRace[0]);
            state.AIBoard.Place(new TileCoord(1, 0), target);

            new AttackService().Attack(state, PlayerId.Player, new TileCoord(2, 0), new TileCoord(1, 0));

            Assert.That(target.CurrentHp, Is.EqualTo(300 - 20));
        }

        [Test]
        public void AntiAircraftGun_LosesTheBonusWhileErased()
        {
            var state = CreateBattleState(out var provider);
            var gun = SummonReadyGun(state, provider);
            gun.ApplyErasure();
            var flier = PlaceEnemyFlier(state);

            new AttackService().Attack(state, PlayerId.Player, new TileCoord(2, 0), new TileCoord(1, 0));

            Assert.That(flier.CurrentHp, Is.EqualTo(80 - 20));
            Assert.That(DamageResolutionRules.GetTargetDamageMultiplier(gun, flier), Is.EqualTo(1));
        }

        private static UnitState PlaceEnemyFlier(BattleState state)
        {
            // Enemy flier (SkyBattleship-like 100/80, DEF 0/0) placed directly: it is the player's turn.
            var flier = new UnitState("enemy-flier", "SkyBattleship", PlayerId.AI, new TileCoord(1, 0),
                AttackType.Ranged, 100, 80, true, false, 0, races: new[] { UnitRace.Robot }, hasFlying: true);
            state.AIBoard.Place(new TileCoord(1, 0), flier);
            return flier;
        }

        private static UnitState SummonReadyGun(BattleState state, ICardDefinitionProvider provider)
        {
            state.Player.Resources.Add(new ResourceSet(0, 0, 10, 0));
            state.Player.Hand.Add(AntiAircraftGunRules.CardId);
            var gun = new PlayCardService(provider).PlayUnitCard(state, PlayerId.Player, AntiAircraftGunRules.CardId, new TileCoord(2, 0));
            gun.HasSummoningSickness = false;
            gun.WasSummonedThisTurn = false;
            gun.RemainingAttacksThisTurn = 1;
            return gun;
        }

        private static BattleState CreateBattleState(out ICardDefinitionProvider provider)
        {
            provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(DataPath)).CreateProvider();
            var deck = Enumerable.Repeat(AntiAircraftGunRules.CardId, 33).ToList();
            var state = new BattleSetupService().CreateInitialState(new BattleSetupRequest(deck, deck, PlayerId.Player));
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            return state;
        }
    }
}
