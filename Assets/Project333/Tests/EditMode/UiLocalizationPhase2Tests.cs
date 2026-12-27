using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Project333.Editor;
using Project333.Runtime.Application.Accounts;
using Project333.Runtime.Domain.Cards;
using Project333.Runtime.Domain.Resources;
using Project333.Runtime.Infrastructure.Data;
using Project333.Runtime.Presentation.Localization;
using Project333.Runtime.Presentation.OwnedCards;
using Project333.Runtime.Presentation.PackOpening;
using Project333.Runtime.Presentation.Shop;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Project333.Tests.EditMode
{
    public sealed class UiLocalizationPhase2Tests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            After333Localization.ResetForTests();
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            }

            _created.Clear();
            After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
            After333Localization.ResetForTests();
        }

        [Test]
        public void UiCatalogs_IncludePhase2KeysWithZeroValidatorIssues()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            var summary = Project333CardLocalizationValidatorMenu.RunUiValidation(errors, warnings);

            Assert.That(errors, Is.Empty, string.Join("\n", errors));
            Assert.That(warnings, Is.Empty, string.Join("\n", warnings));
            Assert.That(summary, Is.Not.Null.And.Not.Empty);
            Assert.That(After333Localization.GetRegisteredUiKeys().Count, Is.GreaterThanOrEqualTo(470));
        }

        [Test]
        public void SurplusConversionNote_FormatsInKoreanAndEnglish()
        {
            Assert.That(After333Localization.FormatSurplusConversionNote(0, 0), Is.EqualTo(string.Empty));
            Assert.That(After333Localization.FormatSurplusConversionNote(3, 15), Is.EqualTo("완성 카드 3장 → 골드 +15"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(After333Localization.FormatSurplusConversionNote(3, 15), Is.EqualTo("3 max-level card(s) → +15 Gold"));
        }

        [Test]
        public void ShopScene_AndPackReveal_SwitchLiveBetweenKoreanAndEnglish()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Shop_VSlice.unity", OpenSceneMode.Additive);
            try
            {
                ShopSceneController controller = null;
                foreach (var rootGo in scene.GetRootGameObjects())
                {
                    controller = rootGo.GetComponentInChildren<ShopSceneController>(true);
                    if (controller != null) break;
                }
                Assert.That(controller, Is.Not.Null);
                controller.EnsureEditableHierarchy();
                controller.RefreshUiFromExternalState();

                var title = GetField<Text>(controller, "_titleText");
                var cardPackButtonLabel = GetField<Text>(controller, "_cardPackButtonLabel");
                var ticketTitle = GetField<Text>(controller, "_ticketTitleText");
                var stardustTitle = GetField<Text>(controller, "_stardustTitleText");
                var ticketDesc = GetField<Text>(controller, "_ticketDescriptionText");
                var stardustDesc = GetField<Text>(controller, "_stardustDescriptionText");
                var adRemaining = GetField<Text>(controller, "_rewardedRemainingText");
                var status = GetField<Text>(controller, "_statusText");
                Assert.That(title.text, Is.EqualTo("상점"));
                Assert.That(cardPackButtonLabel.text, Is.EqualTo("카드팩 구매"));
                Assert.That(ticketTitle.text, Is.EqualTo("게임 티켓"));
                Assert.That(stardustTitle.text, Is.EqualTo("별의 조각"));
                Assert.That(ticketDesc.text, Is.EqualTo("게임 시작에 3장 필요"));
                Assert.That(stardustDesc.text, Is.EqualTo("카드 강화에 사용되는 재료"));
                Assert.That(adRemaining.text, Is.EqualTo("오늘 남은 횟수 –/–"));
                Assert.That(status.text, Is.Empty);

                After333Localization.SetLanguage(GameLanguage.English, persist: false);
                Assert.That(title.text, Is.EqualTo("Shop"));
                Assert.That(cardPackButtonLabel.text, Is.EqualTo("Buy Pack"));
                Assert.That(ticketTitle.text, Is.EqualTo("Game Ticket"));
                Assert.That(stardustTitle.text, Is.EqualTo("Stardust"));
                Assert.That(ticketDesc.text, Is.EqualTo("3 tickets needed to start"));
                Assert.That(stardustDesc.text, Is.EqualTo("Material used to upgrade cards"));
                Assert.That(adRemaining.text, Is.EqualTo("Remaining today: –/–"));
                Assert.That(status.text, Is.Empty);

                var revealHost = CreateChildRect(controller.transform, "RevealHostLocTest");
                var reveal = ShopCardPackRevealView.Create(revealHost, () => { });
                reveal.ShowPack(new[]
                {
                    new ShopCardPackRevealItem("Goblin", "Goblin", CardRarity.Common, null)
                }, After333Localization.FormatSurplusConversionNote(2, 4));
                var revealTitle = GetField<Text>(reveal, "_title");
                Assert.That(revealTitle.text, Is.EqualTo("Card Pack"));

                After333Localization.SetLanguage(GameLanguage.Korean, persist: false);
                Assert.That(revealTitle.text, Is.EqualTo("카드팩"));
                Assert.That(title.text, Is.EqualTo("상점"));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void PackOpeningCatalog_AndScene_LocalizeLiveInEnglish()
        {
            var spec = CardPackVisualCatalog.Resolve("general_5");
            Assert.That(spec.DisplayName, Is.EqualTo("일반 카드팩"));
            Assert.That(spec.ShortLabel, Is.EqualTo("일반 팩"));
            Assert.That(CardPackVisualCatalog.RarityKorean(CardRarity.Legendary), Is.EqualTo("전설"));

            var root = Track(new GameObject("PackOpeningLocRoot", typeof(RectTransform), typeof(Canvas)));
            var controller = root.AddComponent<CardPackOpeningSceneController>();
            InvokePrivate(controller, "EnsureUiBuilt");
            var title = GetField<Text>(controller, "_titleText");
            var shelfEmpty = GetField<Text>(controller, "_shelfEmptyText");
            Assert.That(title.text, Is.EqualTo("카드팩 개봉"));
            Assert.That(shelfEmpty.text, Does.Contain("보유 중인"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(spec.DisplayName, Is.EqualTo("Standard Pack"));
            Assert.That(spec.ShortLabel, Is.EqualTo("Standard"));
            Assert.That(CardPackVisualCatalog.RarityKorean(CardRarity.Legendary), Is.EqualTo("Legendary"));
            Assert.That(title.text, Is.EqualTo("Open Packs"));
            Assert.That(shelfEmpty.text, Does.Contain("No card packs"));
        }

        [Test]
        public void OwnedCardsChrome_AndUpgradeTable_LocalizeLiveInEnglish()
        {
            var cardsJson = Resources.Load<TextAsset>("Project333/Data/cards");
            Assert.That(cardsJson, Is.Not.Null);
            var db = JsonCardDefinitionDatabase.FromJson(cardsJson.text);
            CardDefinition unit = null;
            CardDefinition spell = null;
            foreach (var rec in db.Cards)
            {
                if (rec == null) continue;
                if (string.Equals(rec.Id, "Golem", StringComparison.OrdinalIgnoreCase)) unit = rec.ToDefinition();
                else if (string.Equals(rec.Id, "firebolt", StringComparison.OrdinalIgnoreCase)) spell = rec.ToDefinition();
            }
            Assert.That(unit, Is.Not.Null);
            Assert.That(spell, Is.Not.Null);

            var koUnitTable = OwnedCardsUpgradeTableData.Build(unit);
            Assert.That(koUnitTable.Title, Is.EqualTo("레벨별 강화 증가량"));
            Assert.That(koUnitTable.ColumnHeaders[0], Is.EqualTo("레벨"));
            Assert.That(koUnitTable.ColumnHeaders[3], Is.EqualTo("효과"));
            var koSpellTable = OwnedCardsUpgradeTableData.Build(spell);
            Assert.That(koSpellTable.EffectLabel, Is.EqualTo("마법 피해"));

            var root = Track(new GameObject("OwnedCardsLocRoot", typeof(RectTransform), typeof(Canvas)));
            var header = CreateChildRect(root.transform, "HeaderPanel");
            CreateText(header, "TitleText", "보유 카드");
            CreateText(header, "AccountText", "");
            CreateButton(header, "BackButton", "시작 화면");
            CreateChildRect(root.transform, "OwnedCardsPanel");
            CreateText(root.transform, "StatusText", "");

            var controller = root.AddComponent<OwnedCardsSceneController>();
            controller.MaterializeOwnedCardsUiForEditor();

            var title = header.Find("TitleText").GetComponent<Text>();
            var filterLabel = header.Find("FilterButton/Label").GetComponent<Text>();
            var tabAll = header.Find("CivilizationTabs/Tab_All/Label").GetComponent<Text>();
            var runDeckTitle = root.transform.Find("RunDeckPanel/Title").GetComponent<Text>();
            var filterKinds = root.transform.Find("CollectionFilterPopup/Panel/KindsLabel").GetComponent<Text>();
            var copyBuyTitle = root.transform.Find("CardDetailModal/DetailPanel/CopyPurchasePopup/Box/Title").GetComponent<Text>();
            var detailClose = root.transform.Find("CardDetailModal/DetailPanel/CloseButton/Label").GetComponent<Text>();

            Assert.That(title.text, Is.EqualTo("보유 카드"));
            Assert.That(filterLabel.text, Is.EqualTo("필터"));
            Assert.That(tabAll.text, Is.EqualTo("전체"));
            Assert.That(runDeckTitle.text, Is.EqualTo("현재 런 덱"));
            Assert.That(filterKinds.text, Is.EqualTo("종류"));
            Assert.That(copyBuyTitle.text, Is.EqualTo("카드 구매"));
            Assert.That(detailClose.text, Is.EqualTo("닫기"));

            After333Localization.SetLanguage(GameLanguage.English, persist: false);
            Assert.That(title.text, Is.EqualTo("Collection"));
            Assert.That(filterLabel.text, Is.EqualTo("Filter"));
            Assert.That(tabAll.text, Is.EqualTo("All"));
            Assert.That(runDeckTitle.text, Is.EqualTo("Active Run Deck"));
            Assert.That(filterKinds.text, Is.EqualTo("Type"));
            Assert.That(copyBuyTitle.text, Is.EqualTo("Buy Cards"));
            Assert.That(detailClose.text, Is.EqualTo("Close"));

            var enUnitTable = OwnedCardsUpgradeTableData.Build(unit);
            Assert.That(enUnitTable.Title, Is.EqualTo("Upgrade Bonuses by Level"));
            Assert.That(enUnitTable.ColumnHeaders[0], Is.EqualTo("Level"));
            Assert.That(enUnitTable.ColumnHeaders[3], Is.EqualTo("Effect"));
            var enSpellTable = OwnedCardsUpgradeTableData.Build(spell);
            Assert.That(enSpellTable.EffectLabel, Is.EqualTo("Magic Damage"));
            Assert.That(enSpellTable.ColumnHeaders[3], Is.EqualTo("Magic Damage"));
        }

        private GameObject Track(GameObject go)
        {
            _created.Add(go);
            return go;
        }

        private static RectTransform CreateChildRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static Text CreateText(Transform parent, string name, string value)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.text = value;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            CreateText(go.transform, "Label", label);
            return go.GetComponent<Button>();
        }

        private static T GetField<T>(object target, string name)
        {
            var field = target.GetType().GetField(name, Hidden);
            Assert.That(field, Is.Not.Null, $"Missing field {name}");
            return (T)field.GetValue(target);
        }

        private static void InvokePrivate(object target, string name)
        {
            var method = target.GetType().GetMethod(name, Hidden);
            Assert.That(method, Is.Not.Null, $"Missing method {name}");
            method.Invoke(target, null);
        }
    }
}
