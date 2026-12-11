using System.Reflection;
using NUnit.Framework;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Cards;
using UnityEditor;
using UnityEngine;

namespace Project333.Tests.EditMode
{
    // CC-20261211-02: the card catalog stays loaded after its first use so scene changes through the
    // start screen or shop do not reload every unit animation sheet.
    public sealed class CardCatalogResidencyTests
    {
        private const string CatalogPath = "Assets/Project333/ScriptableObjects/StarterTen/StarterTenCardCatalog.asset";

        [SetUp]
        public void SetUp() => Reset();

        [TearDown]
        public void TearDown() => Reset();

        [Test]
        public void Retain_KeepsEachCatalogOnce_AndIgnoresNull()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CardDefinitionCatalogAsset>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            var other = ScriptableObject.CreateInstance<CardDefinitionCatalogAsset>();
            try
            {
                CardCatalogResidency.Retain(null);
                Assert.That(CardCatalogResidency.RetainedCount, Is.Zero);
                CardCatalogResidency.Retain(catalog);
                CardCatalogResidency.Retain(catalog);
                Assert.That(CardCatalogResidency.RetainedCount, Is.EqualTo(1));
                Assert.That(CardCatalogResidency.IsRetained(catalog), Is.True);
                CardCatalogResidency.Retain(other);
                Assert.That(CardCatalogResidency.RetainedCount, Is.EqualTo(2), "A second catalog (tutorial practice) does not evict the first.");
            }
            finally
            {
                Object.DestroyImmediate(other);
            }
        }

        [TestCase("Assets/Project333/Runtime/Presentation/Draft/DraftSceneController.cs")]
        [TestCase("Assets/Project333/Runtime/Presentation/OwnedCards/OwnedCardsSceneController.cs")]
        [TestCase("Assets/Project333/Runtime/Presentation/Battle/BattleBootstrapper.cs")]
        [TestCase("Assets/Project333/Runtime/Presentation/Tutorial/TutorialSceneController.cs")]
        public void EveryCatalogScene_RetainsItsCatalogOnAwake(string path)
        {
            var source = System.IO.File.ReadAllText(path);
            Assert.That(source, Does.Contain("CardCatalogResidency.Retain("),
                "Scenes that reference the card catalog keep it resident (otherwise the start screen unloads it).");
        }

        private static void Reset() =>
            typeof(CardCatalogResidency).GetMethod("ResetForDomainReloadOff", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, null);
    }
}
