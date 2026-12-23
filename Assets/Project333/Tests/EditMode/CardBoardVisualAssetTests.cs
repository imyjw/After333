using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Infrastructure.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Project333.Tests.EditMode
{
    // CC-20261211-03: card assets carry rules data only; battle visuals live in
    // Resources/Project333/BoardVisuals/<CardId>.asset and load by card id when needed.
    public sealed class CardBoardVisualAssetTests
    {
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";
        private const string MasterCardPath = "Assets/Project333/Resources/Project333/SpecialCards/MasterCard.asset";
        private readonly List<Object> _temporary = new List<Object>();

        [SetUp]
        public void SetUp() => CardBoardVisualLibrary.ResetForTests();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _temporary) if (item != null) Object.DestroyImmediate(item);
            _temporary.Clear();
            CardBoardVisualLibrary.ResetForTests();
        }

        [Test]
        public void SavedCardAssets_DoNotReferenceBoardVisualsDirectly()
        {
            var direct = Project333.Editor.Project333CardBoardVisualMigration.FindCardAssets()
                .Where(card => card.HasDirectBoardVisuals)
                .Select(card => card.CardId)
                .ToList();
            Assert.That(direct, Is.Empty,
                "These card assets reference sheets directly, which makes every catalog scene load them: " + string.Join(", ", direct));
        }

        [Test]
        public void EveryUnitAndBuildingCard_HasItsBoardVisualAsset()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            var missing = catalog.Cards
                .Where(card => card is UnitCardDefinitionAsset || card is BuildingCardDefinitionAsset)
                .Where(card => CardBoardVisualAsset.EditorLoad(card.CardId) is var visual && (visual == null || !visual.HasVisual))
                .Select(card => card.CardId)
                .ToList();
            Assert.That(missing, Is.Empty, "Unit/building cards without BoardVisuals asset: " + string.Join(", ", missing));

            var master = AssetDatabase.LoadAssetAtPath<CardDefinitionAsset>(MasterCardPath);
            Assert.That(master, Is.Not.Null);
            Assert.That(CardBoardVisualAsset.EditorLoad(master.CardId)?.HasVisual, Is.True, "master");
        }

        [Test]
        public void EveryBoardVisualAsset_IsNamedForAnExistingCard()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            var knownIds = new HashSet<string>(catalog.Cards.Where(card => card != null).Select(card => card.CardId)) { "master" };
            foreach (var weapon in catalog.Cards.OfType<WeaponSpellCardDefinitionAsset>())
            {
                var visualKey = WeaponRules.GetMasterWeaponVisualKey(weapon.MasterWeaponVisualId);
                if (!string.IsNullOrWhiteSpace(visualKey)) knownIds.Add(visualKey);
            }
            var problems = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:CardBoardVisualAsset", new[] { CardBoardVisualAsset.AssetFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var visual = AssetDatabase.LoadAssetAtPath<CardBoardVisualAsset>(path);
                var fileName = Path.GetFileNameWithoutExtension(path);
                if (visual.CardId != fileName) problems.Add($"{path}: card id '{visual.CardId}'");
                else if (!knownIds.Contains(visual.CardId)) problems.Add($"{path}: no such card");
                else if (!visual.HasVisual) problems.Add($"{path}: empty");
            }

            Assert.That(problems, Is.Empty, string.Join("; ", problems));
        }

        [Test]
        public void SavedCard_ResolvesItsVisualThroughTheLibrary()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            var card = catalog.Cards.First(item => item is UnitCardDefinitionAsset);
            var visual = CardBoardVisualAsset.EditorLoad(card.CardId);
            Assert.That(visual, Is.Not.Null);

            Assert.That(card.TryGetLoadedBoardVisuals(out _, out _), Is.False, "nothing is loaded before it is asked for");
            Assert.That(card.BoardAnimatorController, Is.SameAs(visual.BoardAnimatorController));
            Assert.That(card.BoardSprite, Is.SameAs(visual.BoardSprite));
            Assert.That(card.TryGetLoadedBoardVisuals(out var sprite, out var controller), Is.True);
            Assert.That(sprite, Is.SameAs(visual.BoardSprite));
            Assert.That(controller, Is.SameAs(visual.BoardAnimatorController));
        }

        [Test]
        public void InMemoryCard_KeepsVisualsOnTheCard()
        {
            var card = ScriptableObject.CreateInstance<UnitCardDefinitionAsset>();
            _temporary.Add(card);
            card.ConfigureBaseForTests("test-board-visual-card", "Test", new ResourceSetData());
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero);
            _temporary.Add(sprite);

            card.ConfigureBoardVisualsForTests(sprite, null);

            Assert.That(card.HasDirectBoardVisuals, Is.True);
            Assert.That(card.BoardSprite, Is.SameAs(sprite));
            Assert.That(card.TryGetLoadedBoardVisuals(out var loaded, out _), Is.True);
            Assert.That(loaded, Is.SameAs(sprite));
            Assert.That(CardBoardVisualAsset.EditorLoad("test-board-visual-card"), Is.Null);
        }

        [UnityTest]
        public IEnumerator RequestLoad_ReportsCardsWithoutVisuals()
        {
            CardBoardVisualAsset received = null;
            var calls = 0;
            CardBoardVisualLibrary.RequestLoad("AcupointSeal", visual => { received = visual; calls++; });
            CardBoardVisualLibrary.RequestLoad("AcupointSeal", visual => calls++);
            var deadline = EditorApplication.timeSinceStartup + 10;
            while (calls < 2 && EditorApplication.timeSinceStartup < deadline) yield return null;

            Assert.That(calls, Is.EqualTo(2), "both waiting callers are answered once");
            Assert.That(received, Is.Null);
            Assert.That(CardBoardVisualLibrary.IsKnownMissing("AcupointSeal"), Is.True);
            var spell = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath).Cards.First(card => card.CardId == "AcupointSeal");
            Assert.That(spell.TryGetLoadedBoardVisuals(out var sprite, out var controller), Is.True, "known to have none: use the card picture");
            Assert.That(sprite, Is.Null);
            Assert.That(controller, Is.Null);
        }

        [UnityTest]
        public IEnumerator RequestLoad_LoadsAUnitVisualInTheBackground()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            var card = catalog.Cards.First(item => item is UnitCardDefinitionAsset);
            CardBoardVisualAsset received = null;
            var done = false;
            CardBoardVisualLibrary.RequestLoad(card.CardId, visual => { received = visual; done = true; });
            var deadline = EditorApplication.timeSinceStartup + 10;
            while (!done && EditorApplication.timeSinceStartup < deadline) yield return null;

            Assert.That(done, Is.True);
            Assert.That(received, Is.Not.Null);
            Assert.That(received.CardId, Is.EqualTo(card.CardId));
            Assert.That(CardBoardVisualLibrary.TryGetLoaded(card.CardId, out var loaded), Is.True);
            Assert.That(loaded, Is.SameAs(received));
        }
    }
}
