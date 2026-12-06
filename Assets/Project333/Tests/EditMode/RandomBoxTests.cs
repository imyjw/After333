using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Domain.Battle;
using Project333.Runtime.Domain.Board;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Effects;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Battle;
using Project333.Runtime.Presentation.OwnedCards;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class RandomBoxTests
    {
        private const string JsonPath = "Assets/Project333/Resources/Project333/Data/cards.json";
        private const string AssetPath = "Assets/Project333/ScriptableObjects/StarterTen/Cards/RandomBox.asset";
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [Test]
        public void CanonicalDefinitionAndNativeAssetMatchRandomBoxSpec()
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.True, string.Join(Environment.NewLine, validation.Errors));

            var record = database.Cards.Single(card => card.Id == RandomBoxRules.CardId);
            Assert.That(record.DisplayName, Is.EqualTo(RandomBoxRules.DisplayName));
            Assert.That(record.DefinitionType, Is.EqualTo(JsonCardDefinitionKind.ScriptedSpell));
            Assert.That(record.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(record.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(record.IncludeInDraft, Is.True);
            Assert.That(record.IncludeInRewards, Is.False);
            Assert.That(record.EffectId, Is.EqualTo(RandomBoxRules.EffectId));
            Assert.That(record.EffectText, Is.EqualTo(RandomBoxRules.EffectDescription));
            Assert.That(record.EffectAmount, Is.EqualTo(RandomBoxRules.ResourceGainAmount));
            Assert.That(record.Damage, Is.Zero);
            Assert.That(record.DamageType, Is.EqualTo(DamageType.None));
            Assert.That(new[] { record.Cost.Mana, record.Cost.Qi, record.Cost.Power, record.Cost.Gold },
                Is.EqualTo(new[] { 0, 0, 0, 0 }));

            var definition = (ScriptedSpellCardDefinition)database.CreateProvider().GetRequired(RandomBoxRules.CardId);
            Assert.That(SpellCardUseRules.IsUntargeted(definition), Is.True);
            Assert.That(SpellCardUseRules.RequiresBoardTarget(definition), Is.False);
            Assert.That(CardUpgradeRules.IsCardUpgradeable(definition), Is.False);

            var upgradeTable = OwnedCardsUpgradeTableData.Build(definition);
            Assert.That(upgradeTable.IsUpgradeable, Is.False);
            Assert.That(upgradeTable.EmptyMessage, Is.EqualTo("강화 불가"));
            Assert.That(upgradeTable.Rows, Is.Empty);

            var nativeAsset = AssetDatabase.LoadAssetAtPath<ScriptedSpellCardDefinitionAsset>(AssetPath);
            Assert.That(nativeAsset, Is.Not.Null);
            Assert.That(nativeAsset.CardId, Is.EqualTo(RandomBoxRules.CardId));
            Assert.That(nativeAsset.DisplayName, Is.EqualTo(RandomBoxRules.DisplayName));
            Assert.That(nativeAsset.Affiliation, Is.EqualTo(CardAffiliation.Neutral));
            Assert.That(nativeAsset.Rarity, Is.EqualTo(CardRarity.Uncommon));
            Assert.That(nativeAsset.EffectText, Is.EqualTo(RandomBoxRules.EffectDescription));
            var nativeDef = (ScriptedSpellCardDefinition)nativeAsset.ToDefinition();
            Assert.That(nativeDef.EffectId, Is.EqualTo(RandomBoxRules.EffectId));
            Assert.That(nativeDef.EffectAmount, Is.EqualTo(RandomBoxRules.ResourceGainAmount));
            Assert.That(new[] { nativeDef.Cost.Mana, nativeDef.Cost.Qi, nativeDef.Cost.Power, nativeDef.Cost.Gold },
                Is.EqualTo(new[] { 0, 0, 0, 0 }));

            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Cards.Single(card => card.CardId == RandomBoxRules.CardId), Is.SameAs(nativeAsset));
            Assert.That(Resources.Load<Sprite>("Project333/CardArtwork/RandomBox"), Is.Not.Null);
        }

        [TestCase("cost")]
        [TestCase("rewards")]
        [TestCase("draft")]
        [TestCase("affiliation")]
        [TestCase("rarity")]
        [TestCase("amount")]
        public void ValidatorRejectsDriftedRandomBoxRecord(string mutation)
        {
            var database = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath));
            var record = database.Cards.Single(card => card.Id == RandomBoxRules.CardId);
            switch (mutation)
            {
                case "cost": record.Cost.Gold = 1; break;
                case "rewards": record.IncludeInRewards = true; break;
                case "draft": record.IncludeInDraft = false; break;
                case "affiliation": record.Affiliation = CardAffiliation.Fantasy; break;
                case "rarity": record.Rarity = CardRarity.Common; break;
                case "amount": record.EffectAmount = 2; break;
                default: throw new InvalidOperationException("Unknown mutation.");
            }

            var validation = CardDatabaseValidator.Validate(database);
            Assert.That(validation.IsValid, Is.False);
            Assert.That(validation.Errors.Any(error => error.Contains(RandomBoxRules.CardId)), Is.True);
        }

        [Test]
        public void ExactProbabilityDistributionGrants33Mana33Qi34PowerWithFreeCostAndResourceLog()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath)).CreateProvider();
            var manaCount = 0;
            var qiCount = 0;
            var powerCount = 0;

            for (var roll = 0; roll < RandomBoxRules.TotalWeight; roll++)
            {
                var capturedRoll = roll;
                var state = CreateZeroResourceMainBattle();
                var handCard = state.Player.Hand.Add(RandomBoxRules.CardId);
                var spellService = new SpellService(provider, null, (min, max) =>
                {
                    Assert.That(min, Is.EqualTo(0));
                    Assert.That(max, Is.EqualTo(RandomBoxRules.TotalWeight));
                    return capturedRoll;
                });

                spellService.CastScriptedSpell(state, PlayerId.Player, RandomBoxRules.CardId, handCard.RuntimeId);

                Assert.That(state.Player.Hand.Cards.Any(card => card.RuntimeId == handCard.RuntimeId), Is.False);
                Assert.That(state.Player.Resources.Gold, Is.Zero);
                Assert.That(state.ResourceChangeEvents.Count, Is.EqualTo(1));
                Assert.That(state.ResourceChangeEvents[0].OwnerId, Is.EqualTo(PlayerId.Player));
                Assert.That(state.ResourceChangeEvents[0].SourceCardId, Is.EqualTo(RandomBoxRules.CardId));

                var expectedOutcome = RandomBoxRules.ResolveOutcome(roll);
                var recordedOutcome = RandomBoxRules.ResolveOutcomeFromResourceGain(state.ResourceChangeEvents[0].Gained);
                Assert.That(recordedOutcome, Is.EqualTo(expectedOutcome));

                switch (expectedOutcome)
                {
                    case RandomBoxOutcome.Mana:
                        manaCount++;
                        Assert.That(new[] { state.Player.Resources.Mana, state.Player.Resources.Qi, state.Player.Resources.Power },
                            Is.EqualTo(new[] { 3, 0, 0 }));
                        break;
                    case RandomBoxOutcome.Qi:
                        qiCount++;
                        Assert.That(new[] { state.Player.Resources.Mana, state.Player.Resources.Qi, state.Player.Resources.Power },
                            Is.EqualTo(new[] { 0, 3, 0 }));
                        break;
                    case RandomBoxOutcome.Power:
                        powerCount++;
                        Assert.That(new[] { state.Player.Resources.Mana, state.Player.Resources.Qi, state.Player.Resources.Power },
                            Is.EqualTo(new[] { 0, 0, 3 }));
                        break;
                    default:
                        Assert.Fail("Unexpected RandomBox outcome: " + expectedOutcome);
                        break;
                }
            }

            Assert.That(manaCount, Is.EqualTo(33));
            Assert.That(qiCount, Is.EqualTo(33));
            Assert.That(powerCount, Is.EqualTo(34));
        }

        [Test]
        public void TargetedCastIsRejectedAndOutcomeTokensRoundTrip()
        {
            var provider = JsonCardDefinitionDatabase.FromJson(File.ReadAllText(JsonPath)).CreateProvider();
            var state = CreateZeroResourceMainBattle();
            var handCard = state.Player.Hand.Add(RandomBoxRules.CardId);
            var spellService = new SpellService(provider, null, (_, __) => 0);

            Assert.Throws<InvalidOperationException>(() =>
                spellService.CastScriptedSpell(
                    state,
                    PlayerId.Player,
                    RandomBoxRules.CardId,
                    PlayerId.Player,
                    new TileCoord(2, 1),
                    handCard.RuntimeId));

            Assert.That(RandomBoxRules.ParseOutcomeToken(RandomBoxRules.ToOutcomeToken(RandomBoxOutcome.Mana)), Is.EqualTo(RandomBoxOutcome.Mana));
            Assert.That(RandomBoxRules.ParseOutcomeToken(RandomBoxRules.ToOutcomeToken(RandomBoxOutcome.Qi)), Is.EqualTo(RandomBoxOutcome.Qi));
            Assert.That(RandomBoxRules.ParseOutcomeToken(RandomBoxRules.ToOutcomeToken(RandomBoxOutcome.Power)), Is.EqualTo(RandomBoxOutcome.Power));
            Assert.That(RandomBoxRules.ParseOutcomeToken(null), Is.EqualTo(RandomBoxOutcome.None));
            Assert.That(RandomBoxRules.ParseOutcomeToken(string.Empty), Is.EqualTo(RandomBoxOutcome.None));
            Assert.That(RandomBoxRules.ParseOutcomeToken("unknown"), Is.EqualTo(RandomBoxOutcome.None));
        }

        [Test]
        public void PresentationSheetsFramePhasesAndCenteredOverlayWorkCleanly()
        {
            AssertSheet(RandomBoxVfx.IdleFrames, RandomBoxVfx.IdleFrameCount);
            AssertSheet(RandomBoxVfx.OpenFrames, RandomBoxVfx.OpenFrameCount);
            AssertSheet(RandomBoxVfx.OpenManaFrames, RandomBoxVfx.OutcomeFrameCount);
            AssertSheet(RandomBoxVfx.OpenQiFrames, RandomBoxVfx.OutcomeFrameCount);
            AssertSheet(RandomBoxVfx.OpenPowerFrames, RandomBoxVfx.OutcomeFrameCount);

            Assert.That(RandomBoxVfx.ResolveFrame(0.00f, RandomBoxOutcome.Mana, out var p0, out var f0), Is.True);
            Assert.That(p0, Is.EqualTo(RandomBoxAnimationPhase.Idle));
            Assert.That(f0, Is.EqualTo(0));

            Assert.That(RandomBoxVfx.ResolveFrame(0.16f, RandomBoxOutcome.Mana, out var p1, out var f1), Is.True);
            Assert.That(p1, Is.EqualTo(RandomBoxAnimationPhase.Idle));
            Assert.That(f1, Is.EqualTo(1));

            Assert.That(RandomBoxVfx.ResolveFrame(RandomBoxVfx.IdleDurationSeconds + 0.01f, RandomBoxOutcome.Qi, out var p2, out var f2), Is.True);
            Assert.That(p2, Is.EqualTo(RandomBoxAnimationPhase.Open));
            Assert.That(f2, Is.EqualTo(0));

            Assert.That(RandomBoxVfx.ResolveFrame(RandomBoxVfx.IdleDurationSeconds + 0.40f, RandomBoxOutcome.Qi, out var p3, out var f3), Is.True);
            Assert.That(p3, Is.EqualTo(RandomBoxAnimationPhase.Open));
            Assert.That(f3, Is.EqualTo(3));

            Assert.That(RandomBoxVfx.ResolveFrame(RandomBoxVfx.IdleDurationSeconds + RandomBoxVfx.OpenDurationSeconds + 0.01f, RandomBoxOutcome.Power, out var p4, out var f4), Is.True);
            Assert.That(p4, Is.EqualTo(RandomBoxAnimationPhase.Outcome));
            Assert.That(f4, Is.EqualTo(0));

            Assert.That(RandomBoxVfx.ResolveFrame(RandomBoxVfx.IdleDurationSeconds + RandomBoxVfx.OpenDurationSeconds + 0.25f, RandomBoxOutcome.Power, out var p5, out var f5), Is.True);
            Assert.That(p5, Is.EqualTo(RandomBoxAnimationPhase.Outcome));
            Assert.That(f5, Is.EqualTo(1));

            Assert.That(RandomBoxVfx.ResolveFrame(RandomBoxVfx.DurationSeconds, RandomBoxOutcome.Power, out var pEnd, out _), Is.False);
            Assert.That(pEnd, Is.EqualTo(RandomBoxAnimationPhase.None));

            var canvasObject = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            var hostObject = new GameObject("TestRandomBoxHost", typeof(RandomBoxVfx));
            try
            {
                var canvasRect = canvasObject.GetComponent<RectTransform>();
                canvasRect.sizeDelta = new Vector2(1920f, 1080f);
                hostObject.transform.SetParent(canvasObject.transform, false);
                var vfx = hostObject.GetComponent<RandomBoxVfx>();

                Assert.That(vfx.Play(null, RandomBoxOutcome.None), Is.EqualTo(0f));
                Assert.That(vfx.IsPlaying, Is.False);

                var duration = vfx.Play(null, RandomBoxOutcome.Qi);
                Assert.That(duration, Is.EqualTo(RandomBoxVfx.DurationSeconds));
                Assert.That(vfx.IsPlaying, Is.True);
                Assert.That(vfx.ActiveOutcome, Is.EqualTo(RandomBoxOutcome.Qi));
                Assert.That(vfx.OverlayRoot, Is.Not.Null);
                Assert.That(vfx.OverlayRoot.gameObject.activeSelf, Is.True);
                Assert.That(vfx.OverlayRoot.GetComponent<Canvas>().sortingOrder, Is.EqualTo(RandomBoxVfx.OverlaySortingOrder));
                Assert.That(vfx.OverlayRoot.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
                Assert.That(vfx.BoxImage.rectTransform.anchoredPosition, Is.EqualTo(Vector2.zero));
                Assert.That(vfx.BoxImage.sprite, Is.SameAs(RandomBoxVfx.IdleFrames[0]));

                vfx.Cancel();
                Assert.That(vfx.IsPlaying, Is.False);
                Assert.That(vfx.OverlayRoot.gameObject.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(hostObject);
                Object.DestroyImmediate(canvasObject);
            }

            var resolveMethod = typeof(BattleBootstrapper).GetMethod(
                "ResolveDamageSpellEffectId",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(resolveMethod, Is.Not.Null);
            Assert.That(resolveMethod.Invoke(null, new object[] { RandomBoxRules.CardId }), Is.EqualTo(RandomBoxRules.EffectId));

            var bootstrapperObject = new GameObject("TestBootstrapper", typeof(BattleBootstrapper));
            try
            {
                var durationMethod = typeof(BattleBootstrapper).GetMethod(
                    "GetSpellEffectDuration",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(durationMethod, Is.Not.Null);
                Assert.That(
                    durationMethod.Invoke(bootstrapperObject.GetComponent<BattleBootstrapper>(), new object[] { RandomBoxRules.EffectId }),
                    Is.EqualTo(RandomBoxVfx.DurationSeconds));
            }
            finally
            {
                Object.DestroyImmediate(bootstrapperObject);
            }
        }

        private static BattleState CreateZeroResourceMainBattle()
        {
            var deck = Enumerable.Range(0, 20).Select(index => "Card-" + index).ToList();
            var state = new BattleSetupService().CreateInitialState(
                new BattleSetupRequest(deck, deck, PlayerId.Player));
            new MulliganService().PassMulligan(state, PlayerId.Player);
            state.RestoreRuntimeState(1, PlayerId.Player, PhaseType.Main);
            state.Player.Resources.Spend(state.Player.Resources.Clone());
            state.ClearResourceChangeEvents();
            return state;
        }

        private static void AssertSheet(System.Collections.Generic.IReadOnlyList<Sprite> frames, int expectedCount)
        {
            Assert.That(frames, Is.Not.Null);
            Assert.That(frames.Count, Is.EqualTo(expectedCount));
            foreach (var frame in frames)
            {
                Assert.That(frame, Is.Not.Null);
                Assert.That(frame.rect.width, Is.EqualTo(512f));
                Assert.That(frame.rect.height, Is.EqualTo(512f));
            }
        }
    }
}
