using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Application.Services;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Draft;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Project333.Tests.EditMode
{
    public sealed class DraftCardRarityAuraTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (var i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void TryGetRarityAuraPalette_MapsRareBlue_UniqueRed_LegendaryGold_AndDisablesLowerRarities()
        {
            Assert.That(DraftCardRarityAuraView.TryGetRarityAuraPalette(CardRarity.Common, out _, out _, out _), Is.False);
            Assert.That(DraftCardRarityAuraView.TryGetRarityAuraPalette(CardRarity.Uncommon, out _, out _, out _), Is.False);

            Assert.That(DraftCardRarityAuraView.TryGetRarityAuraPalette(CardRarity.Rare, out var rareColor, out _, out _), Is.True);
            Assert.That(rareColor.b, Is.GreaterThan(rareColor.r));
            Assert.That(rareColor.b, Is.GreaterThan(rareColor.g));

            Assert.That(DraftCardRarityAuraView.TryGetRarityAuraPalette(CardRarity.Unique, out var uniqueColor, out _, out _), Is.True);
            Assert.That(uniqueColor.r, Is.GreaterThan(uniqueColor.g));
            Assert.That(uniqueColor.r, Is.GreaterThan(uniqueColor.b));

            Assert.That(DraftCardRarityAuraView.TryGetRarityAuraPalette(CardRarity.Legendary, out var legendaryColor, out _, out _), Is.True);
            Assert.That(legendaryColor.r, Is.GreaterThan(legendaryColor.b));
            Assert.That(legendaryColor.g, Is.GreaterThan(legendaryColor.b));
        }

        [Test]
        public void DraftOverlayPresenter_ShowOffer_ActivatesRarityAurasAndSimultaneousEntranceWithoutFoilShimmer()
        {
            var presenter = CreatePresenter(out var canvasGo);
            var rareCard = CreateCardAsset("test_rare", CardRarity.Rare);
            var uniqueCard = CreateCardAsset("test_unique", CardRarity.Unique);
            var legendaryCard = CreateCardAsset("test_legendary", CardRarity.Legendary);
            var commonCard = CreateCardAsset("test_common", CardRarity.Common);
            var uncommonCard = CreateCardAsset("test_uncommon", CardRarity.Uncommon);

            presenter.ShowOffer(
                new DraftOffer(new[] { rareCard, uniqueCard, legendaryCard }, 1, true),
                new List<string>());

            var auras = canvasGo.GetComponentsInChildren<DraftCardRarityAuraView>(true);
            Assert.That(auras.Length, Is.EqualTo(3));

            // All 3 cards enter simultaneously.
            foreach (var aura in auras)
            {
                Assert.That(aura.IsPlayingEntrance, Is.True);
            }

            // Legendary opening bursts activate behind all 3 offered cards (each with 12 rays + central bloom).
            var effects = canvasGo.GetComponentInChildren<DraftSceneEffectsController>(true);
            Assert.That(effects, Is.Not.Null);
            Assert.That(effects.IsLegendaryOpeningActive, Is.True);
            Assert.That(effects.ActiveLegendaryOpeningBurstCount, Is.EqualTo(3));
            var backLayer = canvasGo.transform.Find("DraftOverlayRoot/DraftBackEffectsLayer") as RectTransform;
            Assert.That(backLayer, Is.Not.Null);
            for (var burstIndex = 0; burstIndex < 3; burstIndex++)
            {
                var burstRoot = backLayer.Find("LegendaryOpeningBurst_" + burstIndex) as RectTransform;
                Assert.That(burstRoot, Is.Not.Null);
                Assert.That(burstRoot.gameObject.activeSelf, Is.True);
                Assert.That(burstRoot.Find("Bloom"), Is.Not.Null);
                Assert.That(burstRoot.GetComponentsInChildren<Image>(true).Length, Is.EqualTo(13));
                AssertAllNonRaycast(burstRoot);
            }
            effects.AdvanceEffects(0.85f);
            Assert.That(effects.IsLegendaryOpeningActive, Is.False);
            Assert.That(effects.ActiveLegendaryOpeningBurstCount, Is.EqualTo(0));

            // Rarity aura mapping.
            Assert.That(auras[0].HasAura, Is.True);
            Assert.That(auras[0].ActiveRarity, Is.EqualTo(CardRarity.Rare));
            Assert.That(auras[0].ActiveAuraColor.b, Is.GreaterThan(auras[0].ActiveAuraColor.r));

            Assert.That(auras[1].HasAura, Is.True);
            Assert.That(auras[1].ActiveRarity, Is.EqualTo(CardRarity.Unique));
            Assert.That(auras[1].ActiveAuraColor.r, Is.GreaterThan(auras[1].ActiveAuraColor.b));

            Assert.That(auras[2].HasAura, Is.True);
            Assert.That(auras[2].ActiveRarity, Is.EqualTo(CardRarity.Legendary));
            Assert.That(auras[2].ActiveAuraColor.r, Is.GreaterThan(auras[2].ActiveAuraColor.b));
            Assert.That(auras[2].ActiveAuraColor.g, Is.GreaterThan(auras[2].ActiveAuraColor.b));

            // Advance entrance & verify no foil shimmer or orbiting sparks exist in Draft.
            foreach (var aura in auras)
            {
                aura.AdvanceAnimation(0.35f);
                Assert.That(aura.IsPlayingEntrance, Is.False);
                Assert.That(aura.transform.Find("RarityAuraFront"), Is.Null);
                Assert.That(aura.transform.Find("RarityFoilMask"), Is.Null);
                AssertAllNonRaycast(aura.BackRoot);
                AssertAllNonRaycast(aura.PickFlashRoot);
            }

            // Hover / press focus scales card cleanly.
            auras[2].OnPointerEnter(new PointerEventData(null));
            auras[2].AdvanceAnimation(0.25f);
            Assert.That(auras[2].IsHovered, Is.True);
            Assert.That(auras[2].CurrentFocusScale, Is.GreaterThan(1.01f));
            auras[2].OnPointerExit(new PointerEventData(null));
            auras[2].AdvanceAnimation(0.35f);
            Assert.That(auras[2].IsHovered, Is.False);

            // Refreshing with Common / Uncommon / Rare deactivates lower rarities.
            presenter.ShowOffer(
                new DraftOffer(new[] { commonCard, uncommonCard, rareCard }, 2, false),
                new List<string> { "test_legendary" });

            Assert.That(auras[0].HasAura, Is.False);
            Assert.That(auras[1].HasAura, Is.False);
            Assert.That(auras[2].HasAura, Is.True);
            Assert.That(auras[2].ActiveRarity, Is.EqualTo(CardRarity.Rare));
        }

        [Test]
        public void DraftOverlayPresenter_PickAndDeckCompleteCelebration_TriggerTrailPulseAndBurst()
        {
            var presenter = CreatePresenter(out var canvasGo);
            var rareCard = CreateCardAsset("pick_rare", CardRarity.Rare);
            var uniqueCard = CreateCardAsset("pick_unique", CardRarity.Unique);
            var legendaryCard = CreateCardAsset("pick_legendary", CardRarity.Legendary);

            presenter.ShowOffer(
                new DraftOffer(new[] { rareCard, uniqueCard, legendaryCard }, 1, false),
                new List<string>());

            var buttons = canvasGo.GetComponentsInChildren<Button>(true);
            Button firstOptionButton = null;
            foreach (var button in buttons)
            {
                if (button.name.StartsWith("DraftOption_"))
                {
                    firstOptionButton = button;
                    break;
                }
            }

            Assert.That(firstOptionButton, Is.Not.Null);
            firstOptionButton.onClick.Invoke();

            var auras = canvasGo.GetComponentsInChildren<DraftCardRarityAuraView>(true);
            var effects = canvasGo.GetComponentInChildren<DraftSceneEffectsController>(true);
            Assert.That(auras[0].IsPickFlashActive, Is.True);
            Assert.That(auras[1].IsDimmed, Is.True);
            Assert.That(auras[2].IsDimmed, Is.True);
            Assert.That(effects, Is.Not.Null);
            Assert.That(effects.ActiveTrailCount, Is.EqualTo(1));

            // Advancing past trail duration triggers the deck absorption pulse.
            effects.AdvanceEffects(0.4f);
            Assert.That(effects.ActiveTrailCount, Is.EqualTo(0));
            Assert.That(effects.IsDeckPulseActive, Is.True);

            // 33/33 completion celebration activates burst and pulse.
            var fullDeck = new List<string>();
            for (var i = 0; i < 33; i++) fullDeck.Add("pick_rare");
            presenter.PlayDeckCompleteCelebration(fullDeck);

            Assert.That(effects.IsDeckCelebrationActive, Is.True);
            Assert.That(effects.IsDeckPulseActive, Is.True);
            effects.AdvanceEffects(0.8f);
            Assert.That(effects.IsDeckCelebrationActive, Is.False);
        }

        [Test]
        public void DeckBuildingDeckPanelIsWiderAndFillsTheContentBand()
        {
            var presenter = CreatePresenter(out var canvasGo);
            ((RectTransform)canvasGo.transform).sizeDelta = new Vector2(1920f, 1080f);
            presenter.ShowOffer(new DraftOffer(new[] { CreateCardAsset("a", CardRarity.Common), CreateCardAsset("b", CardRarity.Rare), CreateCardAsset("c", CardRarity.Common) }, 2, false),
                new List<string> { "a" });
            typeof(DraftOverlayPresenter).GetMethod("RefreshResponsiveOptionLayout", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(presenter, new object[] { true });
            var root = (RectTransform)typeof(DraftOverlayPresenter).GetField("_rootRectTransform", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(presenter);
            var panel = presenter.TutorialDeckPanelRect;
            Assert.That(panel, Is.Not.Null);
            var scale = Mathf.Min(root.rect.width / 1920f, root.rect.height / 1080f);
            Assert.That(panel.rect.width, Is.EqualTo(Mathf.Min(DraftOverlayPresenter.DeckPanelMinimumReferenceWidth * scale, root.rect.width * .4f)).Within(.5f),
                "User 2026-12-02: wider deck panel (was 384).");
            Assert.That(panel.rect.height, Is.EqualTo(root.rect.height - (140f + 24f) * scale).Within(.5f),
                "User 2026-12-02: the deck panel fills the band between the top and bottom insets (was 700).");
            Assert.That(panel.anchoredPosition.y, Is.EqualTo((24f - 140f) * .5f * scale).Within(.5f));
        }

        [Test]
        public void DraftOverlayPresenter_ShowOffer_SameOfferDoesNotReplayEntranceOrLegendaryBurst()
        {
            var presenter = CreatePresenter(out var canvasGo);
            var legendA = CreateCardAsset("legend_a", CardRarity.Legendary);
            var legendB = CreateCardAsset("legend_b", CardRarity.Legendary);
            var legendC = CreateCardAsset("legend_c", CardRarity.Legendary);
            var commonA = CreateCardAsset("common_a", CardRarity.Common);
            var rareB = CreateCardAsset("rare_b", CardRarity.Rare);
            var uniqueC = CreateCardAsset("unique_c", CardRarity.Unique);

            var openingOffer = new DraftOffer(new[] { legendA, legendB, legendC }, 1, true);
            presenter.ShowOffer(openingOffer, new List<string>());

            var auras = canvasGo.GetComponentsInChildren<DraftCardRarityAuraView>(true);
            var effects = canvasGo.GetComponentInChildren<DraftSceneEffectsController>(true);
            Assert.That(auras.Length, Is.EqualTo(3));
            Assert.That(effects, Is.Not.Null);
            Assert.That(effects.IsLegendaryOpeningActive, Is.True);

            // Finish the initial entrance and legendary burst animations.
            foreach (var aura in auras) aura.AdvanceAnimation(0.5f);
            effects.AdvanceEffects(1.0f);
            Assert.That(auras.All(a => !a.IsPlayingEntrance), Is.True);
            Assert.That(effects.IsLegendaryOpeningActive, Is.False);

            // Re-showing the exact same offer (e.g. advancing tutorial dialogue) must NOT replay entrance or burst.
            presenter.ShowOffer(new DraftOffer(new[] { legendA, legendB, legendC }, 1, true), new List<string>());
            Assert.That(auras.All(a => !a.IsPlayingEntrance), Is.True, "Same offer must not replay card entrance.");
            Assert.That(effects.IsLegendaryOpeningActive, Is.False, "Same offer must not replay legendary burst.");

            // Showing a new offer (next pick) MUST play entrance again.
            presenter.ShowOffer(new DraftOffer(new[] { commonA, rareB, uniqueC }, 2, false), new List<string> { "legend_a" });
            Assert.That(auras.All(a => a.IsPlayingEntrance), Is.True, "New offer must play card entrance.");
        }

        private DraftOverlayPresenter CreatePresenter(out GameObject canvasGo)
        {
            canvasGo = Track(new GameObject("DraftAuraTestCanvas", typeof(RectTransform), typeof(Canvas)));
            var presenter = canvasGo.AddComponent<DraftOverlayPresenter>();
            typeof(DraftOverlayPresenter)
                .GetField("_targetCanvas", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(presenter, canvasGo.GetComponent<Canvas>());
            return presenter;
        }

        private static void AssertAllNonRaycast(RectTransform root)
        {
            if (root == null) return;
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                Assert.That(img.raycastTarget, Is.False);
            }
        }

        private CardDefinitionAsset CreateCardAsset(string cardId, CardRarity rarity)
        {
            var asset = Track(ScriptableObject.CreateInstance<UnitCardDefinitionAsset>());
            var type = typeof(CardDefinitionAsset);
            type.GetField("_cardId", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(asset, cardId);
            type.GetField("_displayName", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(asset, cardId);
            type.GetField("_rarity", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(asset, rarity);
            return asset;
        }

        private T Track<T>(T obj) where T : Object
        {
            _createdObjects.Add(obj);
            return obj;
        }
    }
}
